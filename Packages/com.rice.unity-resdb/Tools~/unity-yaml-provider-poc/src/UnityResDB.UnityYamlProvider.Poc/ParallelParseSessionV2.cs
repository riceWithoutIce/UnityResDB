using System.Buffers;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.Win32.SafeHandles;
using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class ParallelParseSessionV2
{
    private static readonly SemaphoreSlim SessionAdmission = new(1, 1);
    private readonly SessionResourceLedger resources = new();
    private readonly DocumentRangeV2StateTracker states = new();
    private long peakWorkingSetBytes;
    private long spilledBytes;

    public async Task<DocumentRangeV2ParseResult> ExecuteAsync(
        DocumentRangeV2ParseRequest request,
        CancellationToken cancellationToken)
    {
        var started = System.Diagnostics.Stopwatch.StartNew();
        request = (request ?? throw new ArgumentNullException(nameof(request))).Validate();
        var telemetry = new DocumentRangeV2Telemetry(started);
        ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, telemetry);
        using var deadlineCancellation = new CancellationTokenSource(request.Limits.FileDeadline);
        using var sessionCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            deadlineCancellation.Token);
        resources.Acquire("cancellation_source", 2);
        resources.Acquire("cancellation_registration", 2);

        var admitted = false;
        FileStream? source = null;
        FileStream? meta = null;
        DocumentRangeV2ParseResult? result = null;
        try
        {
            admitted = await SessionAdmission.WaitAsync(0, sessionCancellation.Token)
                .ConfigureAwait(false);
            if (!admitted)
            {
                states.Transition(DocumentRangeV2SessionState.Failed);
                result = BuildFailure(
                    request,
                    started,
                    telemetry,
                    null,
                    "parallel_session_busy",
                    "Another document-range v2 session owns the process admission lease.");
            }
            else
            {
                resources.Acquire("session_lease");
                source = OpenReadHandle(request.SourcePath, randomAccess: true);
                resources.Acquire("source_handle");
                meta = OpenReadHandle(request.MetaPath, randomAccess: false);
                resources.Acquire("meta_handle");
                result = await ExecuteOpenedAsync(
                    source,
                    meta,
                    request,
                    started,
                    telemetry,
                    sessionCancellation,
                    deadlineCancellation.Token,
                    cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException exception)
        {
            var code = CancellationCode(
                cancellationToken,
                deadlineCancellation.Token,
                internalCancellation: sessionCancellation.IsCancellationRequested,
                fallback: "cancelled");
            states.TryTerminal(
                string.Equals(code, "cancelled", StringComparison.Ordinal)
                    ? DocumentRangeV2SessionState.Cancelled
                    : DocumentRangeV2SessionState.Failed);
            result = BuildFailure(
                request,
                started,
                telemetry,
                null,
                code,
                exception.Message);
        }
        catch (DocumentRangeV2Exception exception)
        {
            states.TryTerminal(
                string.Equals(exception.Code, "cancelled", StringComparison.Ordinal)
                    ? DocumentRangeV2SessionState.Cancelled
                    : DocumentRangeV2SessionState.Failed);
            result = BuildFailure(
                request,
                started,
                telemetry,
                null,
                exception.Code,
                exception.Message,
                exception.DocumentOrdinal,
                exception.ByteOffset);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or Win32Exception)
        {
            states.TryTerminal(DocumentRangeV2SessionState.Failed);
            result = BuildFailure(
                request,
                started,
                telemetry,
                null,
                "io_error",
                exception.Message);
        }
        finally
        {
            if (meta != null)
            {
                meta.Dispose();
                resources.Release("meta_handle");
            }
            if (source != null)
            {
                source.Dispose();
                resources.Release("source_handle");
            }
            if (admitted)
            {
                resources.Release("session_lease");
                SessionAdmission.Release();
            }
            resources.Release("cancellation_registration", 2);
            resources.Release("cancellation_source", 2);
            telemetry.FinalDrainCompleted();
            states.TryDisposed();
        }

        return result! with
        {
            ElapsedMilliseconds = started.ElapsedMilliseconds,
            PeakWorkingSetBytes = Interlocked.Read(ref peakWorkingSetBytes),
            StateHistory = states.Snapshot(),
            Timing = telemetry.Snapshot(result!.Timing.ProbeBytesRead),
            Resources = resources.Snapshot()
        };
    }

    private async Task<DocumentRangeV2ParseResult> ExecuteOpenedAsync(
        FileStream source,
        FileStream meta,
        DocumentRangeV2ParseRequest request,
        System.Diagnostics.Stopwatch started,
        DocumentRangeV2Telemetry telemetry,
        CancellationTokenSource sessionCancellation,
        CancellationToken deadlineToken,
        CancellationToken callerCancellation)
    {
        var sourceIdentity = CaptureLockedIdentity(
            source,
            request.SourcePath,
            request.ExpectedLength,
            request.ExpectedLastWriteTimeUtcTicks,
            "source");
        var metaIdentity = CaptureLockedIdentity(
            meta,
            request.MetaPath,
            request.ExpectedMetaLength,
            request.ExpectedMetaLastWriteTimeUtcTicks,
            "meta");
        resources.Acquire("source_identity_lease");
        resources.Acquire("meta_identity_lease");
        DocumentRangeV2Plan? plan = null;
        V2RangeAggregateObservation[] observations = Array.Empty<V2RangeAggregateObservation>();
        var channelsAcquired = false;
        try
        {
            VerifyFileHash(
                meta.SafeFileHandle,
                request.ExpectedMetaLength,
                request.ExpectedMetaSha256,
                request.Limits.ReadBufferBytes,
                "meta",
                sessionCancellation.Token);
            plan = UnityYamlSizeTargetedRangePlanner.Create(
                source.SafeFileHandle,
                request.ExpectedLength,
                request.Limits,
                resources,
                () => ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, telemetry),
                sessionCancellation.Token);
            telemetry.PlanningCompletedMilliseconds = started.ElapsedMilliseconds;
            states.Transition(DocumentRangeV2SessionState.Planned);
            request.Hooks?.AfterPlanned?.Invoke(plan);
            sessionCancellation.Token.ThrowIfCancellationRequested();

            observations = plan.Ranges.Select(range => new V2RangeAggregateObservation(
                request.SpillRoot,
                range.RangeIndex,
                request.Limits.MaximumRetainedFactsPerRange,
                resources)).ToArray();
            var rangeQueue = Channel.CreateBounded<DocumentRangeV2RunnableRange>(
                new BoundedChannelOptions(request.Limits.WorkerCount)
                {
                    FullMode = BoundedChannelFullMode.Wait,
                    SingleReader = false,
                    SingleWriter = true,
                    AllowSynchronousContinuations = false
                });
            var aggregateQueue = Channel.CreateBounded<V2AggregateMessage>(
                new BoundedChannelOptions(checked(request.Limits.WorkerCount * 2))
                {
                    FullMode = BoundedChannelFullMode.Wait,
                    SingleReader = true,
                    SingleWriter = false,
                    AllowSynchronousContinuations = false
                });
            resources.Acquire("range_queue");
            resources.Acquire("aggregate_queue");
            channelsAcquired = true;
            resources.Acquire("coordinator");
            resources.Acquire("staging_lease");

            var failures = new ConcurrentQueue<V2Failure>();
            var workerResults = new ConcurrentDictionary<int, V2RangeWorkerResult>();
            Exception? aggregationFailure = null;
            resources.Acquire("aggregator_task");
            var aggregatorTask = Task.Run(async () =>
            {
                try
                {
                    aggregationFailure = await DrainAggregateQueueAsync(
                        aggregateQueue.Reader,
                        observations,
                        request.Limits,
                        sessionCancellation,
                        failures,
                        telemetry).ConfigureAwait(false);
                }
                finally
                {
                    resources.Release("aggregator_task");
                }
            });

            var workers = new Task[request.Limits.WorkerCount];
            resources.Acquire("worker_task", workers.Length);
            for (var workerIndex = 0; workerIndex < workers.Length; workerIndex++)
            {
                workers[workerIndex] = Task.Run(async () =>
                {
                    try
                    {
                        await RunWorkerAsync(
                            source.SafeFileHandle,
                            request,
                            rangeQueue.Reader,
                            aggregateQueue.Writer,
                            workerResults,
                            failures,
                            telemetry,
                            started,
                            sessionCancellation,
                            deadlineToken,
                            callerCancellation).ConfigureAwait(false);
                    }
                    finally
                    {
                        resources.Release("worker_task");
                    }
                });
            }

            DocumentRangeV2IntegrityResult? integrity = null;
            resources.Acquire("integrity_task");
            var integrityTask = Task.Run(async () =>
            {
                try
                {
                    integrity = await ProgressiveUnityYamlIntegrityScanner.ScanAsync(
                        source.SafeFileHandle,
                        request,
                        plan,
                        async runnable =>
                        {
                            await rangeQueue.Writer.WriteAsync(
                                runnable,
                                sessionCancellation.Token).ConfigureAwait(false);
                            telemetry.CoordinatePublished(
                                runnable.Plan.RangeIndex,
                                runnable.Plan.StartByteOffset,
                                runnable.CoordinateBase.DocumentOrdinal,
                                runnable.CoordinateBase.PhysicalLine);
                            request.Hooks?.OnCoordinatePublished?.Invoke(
                                runnable.CoordinateBase with
                                {
                                    PublishedMilliseconds = started.ElapsedMilliseconds
                                });
                        },
                        resources,
                        () => ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, telemetry),
                        started,
                        sessionCancellation.Token).ConfigureAwait(false);
                    telemetry.IntegrityCompleted(integrity.BytesRead);
                }
                catch (Exception exception)
                {
                    var failure = ToFailure(
                        exception,
                        V2FailurePhase.Integrity,
                        callerCancellation,
                        deadlineToken,
                        sessionCancellation.IsCancellationRequested);
                    if (!string.Equals(failure.Code, "sibling_cancelled", StringComparison.Ordinal))
                    {
                        failures.Enqueue(failure);
                    }
                    sessionCancellation.Cancel();
                }
                finally
                {
                    rangeQueue.Writer.TryComplete();
                    resources.Release("integrity_task");
                }
            });

            states.Transition(DocumentRangeV2SessionState.Running);
            await integrityTask.ConfigureAwait(false);
            await Task.WhenAll(workers).ConfigureAwait(false);
            aggregateQueue.Writer.TryComplete();
            await aggregatorTask.ConfigureAwait(false);
            telemetry.AggregationCompleted();
            states.Transition(DocumentRangeV2SessionState.Draining);

            var receipts = BuildReceipts(plan, workerResults, observations);
            var provisionalFactCount = observations.Sum(value => value.FactCount);
            var diagnosticCount = observations.Sum(value => value.DiagnosticCount);
            if (aggregationFailure != null && failures.IsEmpty)
            {
                failures.Enqueue(ToFailure(
                    aggregationFailure,
                    V2FailurePhase.Aggregation,
                    callerCancellation,
                    deadlineToken,
                    sessionCancellation.IsCancellationRequested));
            }
            if (integrity == null || workerResults.Count != plan.Ranges.Count ||
                workerResults.Values.Any(value => !value.Success))
            {
                if (failures.IsEmpty)
                {
                    failures.Enqueue(new V2Failure(
                        V2FailurePhase.Coordinator,
                        "incomplete_session",
                        "The scanner or fixed worker pool did not reach complete terminal state.",
                        null,
                        null,
                        int.MaxValue));
                }
            }

            if (!failures.IsEmpty)
            {
                var primary = SelectPrimaryFailure(failures);
                var cancelled = string.Equals(primary.Code, "cancelled", StringComparison.Ordinal);
                states.Transition(
                    cancelled
                        ? DocumentRangeV2SessionState.Cancelled
                        : DocumentRangeV2SessionState.Failed);
                return BuildTerminalResult(
                    request,
                    started,
                    telemetry,
                    plan,
                    integrity,
                    receipts,
                    provisionalFactCount,
                    diagnosticCount,
                    success: false,
                    primary,
                    null,
                    null,
                    Array.Empty<NormalizedReferenceFact>());
            }

            try
            {
                ValidateSuccessfulReceipts(plan, integrity!, receipts, workerResults);
                using var globalFacts = new CanonicalItemDigest();
                using var globalDiagnostics = new CanonicalItemDigest();
                var retainedFacts = new List<NormalizedReferenceFact>();
                foreach (var observation in observations.OrderBy(value => value.RangeIndex))
                {
                    ReplayItemDigests(
                        observation.FactSpillPath,
                        globalFacts,
                        sessionCancellation.Token);
                    ReplayItemDigests(
                        observation.DiagnosticSpillPath,
                        globalDiagnostics,
                        sessionCancellation.Token);
                    foreach (var fact in observation.RetainedFacts)
                    {
                        retainedFacts.Add(fact);
                    }
                    ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, telemetry);
                }

                if (request.Hooks?.BeforeCommitAsync != null)
                {
                    await request.Hooks.BeforeCommitAsync(resources, sessionCancellation.Token)
                        .ConfigureAwait(false);
                    sessionCancellation.Token.ThrowIfCancellationRequested();
                }
                ValidateFinalIdentity(source, request.SourcePath, sourceIdentity, "source");
                ValidateFinalIdentity(meta, request.MetaPath, metaIdentity, "meta");
                VerifyFileHash(
                    meta.SafeFileHandle,
                    request.ExpectedMetaLength,
                    request.ExpectedMetaSha256,
                    request.Limits.ReadBufferBytes,
                    "meta",
                    sessionCancellation.Token);
                ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, telemetry);
                states.Transition(DocumentRangeV2SessionState.Completed);
                return BuildTerminalResult(
                    request,
                    started,
                    telemetry,
                    plan,
                    integrity,
                    receipts,
                    provisionalFactCount,
                    diagnosticCount,
                    success: true,
                    null,
                    globalFacts.Complete(),
                    globalDiagnostics.Complete(),
                    retainedFacts);
            }
            catch (Exception exception)
            {
                var failure = ToFailure(
                    exception,
                    V2FailurePhase.Coordinator,
                    callerCancellation,
                    deadlineToken,
                    sessionCancellation.IsCancellationRequested);
                var cancelled = string.Equals(failure.Code, "cancelled", StringComparison.Ordinal);
                states.Transition(
                    cancelled
                        ? DocumentRangeV2SessionState.Cancelled
                        : DocumentRangeV2SessionState.Failed);
                return BuildTerminalResult(
                    request,
                    started,
                    telemetry,
                    plan,
                    integrity,
                    receipts,
                    provisionalFactCount,
                    diagnosticCount,
                    success: false,
                    failure,
                    null,
                    null,
                    Array.Empty<NormalizedReferenceFact>());
            }
        }
        catch (OperationCanceledException exception)
        {
            var code = CancellationCode(
                callerCancellation,
                deadlineToken,
                internalCancellation: sessionCancellation.IsCancellationRequested,
                fallback: "cancelled");
            throw new DocumentRangeV2Exception(code, exception.Message, innerException: exception);
        }
        finally
        {
            Exception? cleanupFailure = null;
            foreach (var observation in observations)
            {
                try
                {
                    observation.Dispose();
                }
                catch (Exception exception)
                {
                    cleanupFailure ??= exception;
                }
            }
            if (channelsAcquired)
            {
                resources.Release("staging_lease");
                resources.Release("coordinator");
                resources.Release("aggregate_queue");
                resources.Release("range_queue");
            }
            resources.Release("meta_identity_lease");
            resources.Release("source_identity_lease");
            if (cleanupFailure != null)
            {
                throw cleanupFailure;
            }
        }
    }

    private async Task RunWorkerAsync(
        SafeFileHandle sourceHandle,
        DocumentRangeV2ParseRequest request,
        ChannelReader<DocumentRangeV2RunnableRange> reader,
        ChannelWriter<V2AggregateMessage> aggregateWriter,
        ConcurrentDictionary<int, V2RangeWorkerResult> results,
        ConcurrentQueue<V2Failure> failures,
        DocumentRangeV2Telemetry telemetry,
        System.Diagnostics.Stopwatch stopwatch,
        CancellationTokenSource sessionCancellation,
        CancellationToken deadlineToken,
        CancellationToken callerCancellation)
    {
        try
        {
            await foreach (var range in reader.ReadAllAsync(sessionCancellation.Token))
            {
                telemetry.RangeStarted();
                request.Hooks?.OnRangeStarted?.Invoke(range.Plan);
                var result = await RunRangeAsync(
                    sourceHandle,
                    request,
                    range,
                    aggregateWriter,
                    stopwatch,
                    sessionCancellation,
                    deadlineToken,
                    callerCancellation).ConfigureAwait(false);
                telemetry.RangeCompleted(result.BytesConsumed);
                if (!results.TryAdd(range.Plan.RangeIndex, result))
                {
                    throw new DocumentRangeV2Exception(
                        "duplicate_range_terminal",
                        "A logical range reached terminal state more than once.",
                        range.CoordinateBase.DocumentOrdinal,
                        range.Plan.StartByteOffset);
                }
                if (!result.Success)
                {
                    var failure = new V2Failure(
                        V2FailurePhase.Range,
                        result.FailureCode ?? "range_failure",
                        result.FailureMessage ?? "A range worker failed.",
                        result.FailureDocumentOrdinal,
                        result.FailureByteOffset,
                        range.Plan.RangeIndex);
                    if (!string.Equals(failure.Code, "sibling_cancelled", StringComparison.Ordinal))
                    {
                        failures.Enqueue(failure);
                    }
                    sessionCancellation.Cancel();
                    return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            var code = CancellationCode(
                callerCancellation,
                deadlineToken,
                internalCancellation: sessionCancellation.IsCancellationRequested,
                fallback: "cancelled");
            if (!string.Equals(code, "sibling_cancelled", StringComparison.Ordinal))
            {
                failures.Enqueue(new V2Failure(
                    V2FailurePhase.Range,
                    code,
                    "A fixed worker was cancelled.",
                    null,
                    null,
                    int.MaxValue));
            }
        }
        catch (Exception exception)
        {
            failures.Enqueue(ToFailure(
                exception,
                V2FailurePhase.Range,
                callerCancellation,
                deadlineToken,
                sessionCancellation.IsCancellationRequested));
            sessionCancellation.Cancel();
        }
    }

    private async Task<V2RangeWorkerResult> RunRangeAsync(
        SafeFileHandle sourceHandle,
        DocumentRangeV2ParseRequest request,
        DocumentRangeV2RunnableRange range,
        ChannelWriter<V2AggregateMessage> writer,
        System.Diagnostics.Stopwatch stopwatch,
        CancellationTokenSource sessionCancellation,
        CancellationToken deadlineToken,
        CancellationToken callerCancellation)
    {
        var startedMilliseconds = stopwatch.ElapsedMilliseconds;
        var validator = new ProviderAttemptLifecycleValidator(request.Limits.FactBatchLimits);
        ProviderAttemptTerminal? terminal = null;
        var factCount = 0;
        var diagnosticCount = 0;
        var maximumFactDocument = -1;
        DocumentRangeV2Stream? rangeStream = null;
        TextReader? textReader = null;
        resources.Acquire("view");
        resources.Acquire("range_buffer");
        resources.Acquire("parser_provider");
        try
        {
            var injectedFailure = request.Hooks?.CreateRangeFailure?.Invoke(range.Plan);
            if (injectedFailure != null)
            {
                throw injectedFailure;
            }
            var created = DocumentRangeV2ReaderFactory.Create(
                sourceHandle,
                range,
                request.Limits.ReadBufferBytes,
                (currentRange, bytesRead) =>
                {
                    ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, null);
                    request.Hooks?.OnRangeBytesRead?.Invoke(currentRange, bytesRead);
                },
                sessionCancellation.Token);
            textReader = created.Reader;
            rangeStream = created.Stream;
            var provider = new UnityYamlReferenceProvider();

            void AcceptMessage(ProviderFileMessage message)
            {
                terminal = validator.Accept(message) ?? terminal;
                if (message is not FactBatchProduced produced)
                {
                    return;
                }
                foreach (var fact in produced.Batch.Facts)
                {
                    var document = fact.Evidence.SourceDocument ??
                        throw new DocumentRangeV2Exception(
                            "missing_document_coordinate",
                            "A v2 range fact has no source document coordinate.");
                    if (document.DocumentIndex < range.CoordinateBase.DocumentOrdinal)
                    {
                        throw new DocumentRangeV2Exception(
                            "range_coordinate_escape",
                            "A v2 range fact precedes its published document base.",
                            document.DocumentIndex,
                            range.Plan.StartByteOffset);
                    }
                    maximumFactDocument = Math.Max(maximumFactDocument, document.DocumentIndex);
                }

                resources.Acquire("fact_batch");
                try
                {
                    writer.WriteAsync(
                        new V2RangeFactMessage(range.Plan.RangeIndex, produced.Batch),
                        sessionCancellation.Token).AsTask().GetAwaiter().GetResult();
                }
                catch
                {
                    resources.Release("fact_batch");
                    throw;
                }
                factCount = checked(factCount + produced.Batch.Facts.Count);
            }

            void AcceptDiagnostic(ReferenceDiagnostic diagnostic)
            {
                writer.WriteAsync(
                    new V2RangeDiagnosticMessage(range.Plan.RangeIndex, diagnostic),
                    sessionCancellation.Token).AsTask().GetAwaiter().GetResult();
                diagnosticCount++;
            }

            var providerResult = provider.Execute(
                textReader,
                $"document-range-v2-{range.Plan.RangeIndex}",
                request.LogicalPath,
                request.SourceGuid,
                request.Limits.FactBatchLimits,
                AcceptMessage,
                AcceptDiagnostic,
                sessionCancellation.Token,
                created.Map);
            if (!providerResult.Success || terminal is not { CanCommit: true })
            {
                var failureCode = CancellationCode(
                    callerCancellation,
                    deadlineToken,
                    sessionCancellation.IsCancellationRequested,
                    providerResult.FailureCode ?? terminal?.FailureCode ?? "provider_failure");
                return V2RangeWorkerResult.Failed(
                    range,
                    rangeStream.BytesRead,
                    failureCode,
                    providerResult.FailureMessage ?? "The v2 range Provider failed.",
                    factCount,
                    diagnosticCount,
                    startedMilliseconds,
                    stopwatch.ElapsedMilliseconds);
            }
            if (rangeStream.BytesRead != range.Plan.Length)
            {
                return V2RangeWorkerResult.Failed(
                    range,
                    rangeStream.BytesRead,
                    "incomplete_range_read",
                    "The v2 Parser did not consume its complete assigned byte interval.",
                    factCount,
                    diagnosticCount,
                    startedMilliseconds,
                    stopwatch.ElapsedMilliseconds);
            }
            var localDocumentCount = providerResult.SyntaxSummary?.DocumentCount ?? 0;
            var documentEndExclusive = checked(
                range.CoordinateBase.DocumentOrdinal + localDocumentCount);
            if (localDocumentCount < 1 || maximumFactDocument >= documentEndExclusive)
            {
                return V2RangeWorkerResult.Failed(
                    range,
                    rangeStream.BytesRead,
                    "range_coordinate_escape",
                    "The v2 Parser result escapes its half-open document interval.",
                    factCount,
                    diagnosticCount,
                    startedMilliseconds,
                    stopwatch.ElapsedMilliseconds);
            }

            return V2RangeWorkerResult.Passed(
                range,
                rangeStream.BytesRead,
                localDocumentCount,
                factCount,
                diagnosticCount,
                startedMilliseconds,
                stopwatch.ElapsedMilliseconds);
        }
        catch (OperationCanceledException exception)
        {
            return V2RangeWorkerResult.Failed(
                range,
                rangeStream?.BytesRead ?? 0,
                CancellationCode(
                    callerCancellation,
                    deadlineToken,
                    sessionCancellation.IsCancellationRequested,
                    "cancelled"),
                exception.Message,
                factCount,
                diagnosticCount,
                startedMilliseconds,
                stopwatch.ElapsedMilliseconds);
        }
        catch (DocumentRangeV2Exception exception)
        {
            return V2RangeWorkerResult.Failed(
                range,
                rangeStream?.BytesRead ?? 0,
                exception.Code,
                exception.Message,
                factCount,
                diagnosticCount,
                startedMilliseconds,
                stopwatch.ElapsedMilliseconds,
                exception.DocumentOrdinal,
                exception.ByteOffset);
        }
        catch (Exception exception)
        {
            return V2RangeWorkerResult.Failed(
                range,
                rangeStream?.BytesRead ?? 0,
                "range_failure",
                exception.Message,
                factCount,
                diagnosticCount,
                startedMilliseconds,
                stopwatch.ElapsedMilliseconds);
        }
        finally
        {
            textReader?.Dispose();
            rangeStream?.Dispose();
            resources.Release("parser_provider");
            resources.Release("range_buffer");
            resources.Release("view");
        }
    }

    private async Task<Exception?> DrainAggregateQueueAsync(
        ChannelReader<V2AggregateMessage> reader,
        IReadOnlyList<V2RangeAggregateObservation> observations,
        DocumentRangeV2Limits limits,
        CancellationTokenSource sessionCancellation,
        ConcurrentQueue<V2Failure> failures,
        DocumentRangeV2Telemetry telemetry)
    {
        Exception? rootFailure = null;
        await foreach (var message in reader.ReadAllAsync())
        {
            if (rootFailure != null)
            {
                DiscardAggregateMessage(message);
                continue;
            }
            try
            {
                var observation = observations[message.RangeIndex];
                switch (message)
                {
                    case V2RangeFactMessage factMessage:
                        try
                        {
                            foreach (var fact in factMessage.Batch.Facts)
                            {
                                var bytes = ProviderFactJson.SerializeFact(fact);
                                observation.AppendFact(
                                    bytes,
                                    fact,
                                    count => ReserveSpillBytes(limits.MaximumSpillBytes, count));
                            }
                        }
                        finally
                        {
                            resources.Release("fact_batch");
                        }
                        break;
                    case V2RangeDiagnosticMessage diagnosticMessage:
                        observation.AppendDiagnostic(
                            JsonSerializer.SerializeToUtf8Bytes(
                                diagnosticMessage.Diagnostic,
                                ProviderFactJson.Options),
                            count => ReserveSpillBytes(limits.MaximumSpillBytes, count));
                        break;
                    default:
                        throw new DocumentRangeV2Exception(
                            "unknown_range_message",
                            "The v2 Aggregator received an unknown message.");
                }
                ObserveWorkingSet(limits.MaximumWorkingSetBytes, telemetry);
            }
            catch (Exception exception)
            {
                rootFailure = exception;
                failures.Enqueue(ToFailure(
                    exception,
                    V2FailurePhase.Aggregation,
                    default,
                    default,
                    internalCancellation: false));
                sessionCancellation.Cancel();
            }
        }
        foreach (var observation in observations)
        {
            observation.CompleteWrites();
        }
        return rootFailure;
    }

    private void DiscardAggregateMessage(V2AggregateMessage message)
    {
        if (message is V2RangeFactMessage)
        {
            resources.Release("fact_batch");
        }
    }

    private static IReadOnlyList<DocumentRangeV2RangeReceipt> BuildReceipts(
        DocumentRangeV2Plan plan,
        IReadOnlyDictionary<int, V2RangeWorkerResult> workerResults,
        IReadOnlyList<V2RangeAggregateObservation> observations)
    {
        var receipts = new List<DocumentRangeV2RangeReceipt>(workerResults.Count);
        foreach (var range in plan.Ranges)
        {
            if (!workerResults.TryGetValue(range.RangeIndex, out var result))
            {
                continue;
            }
            var observation = observations[range.RangeIndex];
            receipts.Add(new DocumentRangeV2RangeReceipt(
                range.RangeIndex,
                range.StartByteOffset,
                range.EndByteOffsetExclusive,
                result.Range.CoordinateBase.DocumentOrdinal,
                checked(result.Range.CoordinateBase.DocumentOrdinal + result.LocalDocumentCount),
                result.BytesConsumed,
                result.Success ? "success" : "failed",
                result.FailureCode,
                observation.FactCount,
                observation.DiagnosticCount,
                observation.Facts.Complete(),
                observation.Diagnostics.Complete(),
                result.Range.CoordinateBase.PublishedMilliseconds,
                result.StartedMilliseconds,
                result.CompletedMilliseconds));
        }
        return receipts;
    }

    private static void ValidateSuccessfulReceipts(
        DocumentRangeV2Plan plan,
        DocumentRangeV2IntegrityResult integrity,
        IReadOnlyList<DocumentRangeV2RangeReceipt> receipts,
        IReadOnlyDictionary<int, V2RangeWorkerResult> workerResults)
    {
        if (receipts.Count != plan.Ranges.Count)
        {
            throw new DocumentRangeV2Exception(
                "range_receipt_mismatch",
                "A successful v2 session lacks a terminal range receipt.");
        }
        var nextByte = 0L;
        var nextDocument = 0;
        foreach (var receipt in receipts.OrderBy(value => value.RangeIndex))
        {
            var worker = workerResults[receipt.RangeIndex];
            if (!worker.Success || receipt.StartByteOffset != nextByte ||
                receipt.DocumentStartOrdinal != nextDocument ||
                receipt.DocumentEndOrdinalExclusive <= receipt.DocumentStartOrdinal ||
                receipt.BytesConsumed != receipt.EndByteOffsetExclusive - receipt.StartByteOffset ||
                worker.FactCount != receipt.FactCount ||
                worker.DiagnosticCount != receipt.DiagnosticCount)
            {
                throw new DocumentRangeV2Exception(
                    "range_receipt_mismatch",
                    "Range receipts contain a byte, document, count, or terminal mismatch.",
                    receipt.DocumentStartOrdinal,
                    receipt.StartByteOffset);
            }
            nextByte = receipt.EndByteOffsetExclusive;
            nextDocument = receipt.DocumentEndOrdinalExclusive;
        }
        if (nextByte != integrity.SourceLength || nextDocument != integrity.DocumentCount)
        {
            throw new DocumentRangeV2Exception(
                "range_receipt_mismatch",
                "Range receipts do not cover the scanner's complete source and document count.");
        }
    }

    private DocumentRangeV2ParseResult BuildTerminalResult(
        DocumentRangeV2ParseRequest request,
        System.Diagnostics.Stopwatch started,
        DocumentRangeV2Telemetry telemetry,
        DocumentRangeV2Plan plan,
        DocumentRangeV2IntegrityResult? integrity,
        IReadOnlyList<DocumentRangeV2RangeReceipt> receipts,
        int provisionalFactCount,
        int diagnosticCount,
        bool success,
        V2Failure? failure,
        string? factDigest,
        string? diagnosticDigest,
        IReadOnlyList<NormalizedReferenceFact> retainedFacts)
    {
        return new DocumentRangeV2ParseResult(
            success,
            success ? "success" : failure?.Code == "cancelled" ? "cancelled" : "failed",
            failure?.Code,
            failure?.Message,
            failure?.DocumentOrdinal,
            failure?.ByteOffset,
            request.Limits.WorkerCount,
            plan.SourceLength,
            integrity?.Sha256,
            integrity?.DocumentCount ?? 0,
            plan.Ranges.Count,
            provisionalFactCount,
            success ? provisionalFactCount : 0,
            diagnosticCount,
            Interlocked.Read(ref spilledBytes),
            factDigest,
            diagnosticDigest,
            started.ElapsedMilliseconds,
            Interlocked.Read(ref peakWorkingSetBytes),
            states.Snapshot(),
            receipts,
            success ? retainedFacts : Array.Empty<NormalizedReferenceFact>(),
            telemetry.Snapshot(plan.ProbeBytesRead),
            resources.Snapshot());
    }

    private DocumentRangeV2ParseResult BuildFailure(
        DocumentRangeV2ParseRequest request,
        System.Diagnostics.Stopwatch started,
        DocumentRangeV2Telemetry telemetry,
        DocumentRangeV2Plan? plan,
        string code,
        string message,
        int? documentOrdinal = null,
        long? byteOffset = null)
    {
        return new DocumentRangeV2ParseResult(
            false,
            string.Equals(code, "cancelled", StringComparison.Ordinal) ? "cancelled" : "failed",
            code,
            message,
            documentOrdinal,
            byteOffset,
            request.Limits.WorkerCount,
            request.ExpectedLength,
            null,
            0,
            plan?.Ranges.Count ?? 0,
            0,
            0,
            0,
            Interlocked.Read(ref spilledBytes),
            null,
            null,
            started.ElapsedMilliseconds,
            Interlocked.Read(ref peakWorkingSetBytes),
            states.Snapshot(),
            Array.Empty<DocumentRangeV2RangeReceipt>(),
            Array.Empty<NormalizedReferenceFact>(),
            telemetry.Snapshot(plan?.ProbeBytesRead ?? 0),
            resources.Snapshot());
    }

    private LockedFileIdentity CaptureLockedIdentity(
        FileStream stream,
        string path,
        long expectedLength,
        long expectedLastWriteTimeUtcTicks,
        string kind)
    {
        FileSignature handle;
        FileSignature currentPath;
        try
        {
            handle = WindowsFileIdentity.CaptureHandle(stream.SafeFileHandle);
            currentPath = WindowsFileIdentity.CapturePath(path);
        }
        catch (WeakIdentityUnavailableException exception)
        {
            throw new DocumentRangeV2Exception(
                "strong_identity_required",
                $"Document-range v2 requires a strong {kind} identity.",
                innerException: exception);
        }
        if (handle.Strength != FileIdentityStrength.Strong ||
            currentPath.Strength != FileIdentityStrength.Strong ||
            !handle.EquivalentTo(currentPath))
        {
            throw new DocumentRangeV2Exception(
                "changed_during_read",
                $"The opened {kind} handle does not match its current path identity.");
        }
        if (handle.DeletePending || handle.Length != expectedLength ||
            handle.LastWriteTimeUtcTicks != expectedLastWriteTimeUtcTicks)
        {
            throw new DocumentRangeV2Exception(
                "locked_identity_mismatch",
                $"The opened {kind} differs from locked length, timestamp, or delete state.");
        }
        return new LockedFileIdentity(handle, currentPath);
    }

    private void ValidateFinalIdentity(
        FileStream stream,
        string path,
        LockedFileIdentity before,
        string kind)
    {
        FileSignature handleAfter;
        FileSignature pathAfter;
        try
        {
            handleAfter = WindowsFileIdentity.CaptureHandle(stream.SafeFileHandle);
            pathAfter = WindowsFileIdentity.CapturePath(path);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or Win32Exception or
                WeakIdentityUnavailableException)
        {
            throw new DocumentRangeV2Exception(
                "changed_during_read",
                $"The {kind} identity could not be revalidated.",
                innerException: exception);
        }
        if (!before.Handle.EquivalentTo(handleAfter) ||
            !before.Path.EquivalentTo(pathAfter) ||
            !handleAfter.EquivalentTo(pathAfter) || handleAfter.DeletePending)
        {
            throw new DocumentRangeV2Exception(
                "changed_during_read",
                $"The {kind} handle or current path changed during document-range v2 parsing.");
        }
    }

    private void VerifyFileHash(
        SafeFileHandle handle,
        long expectedLength,
        string expectedSha256,
        int readBufferBytes,
        string kind,
        CancellationToken cancellationToken)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(readBufferBytes);
        resources.Acquire(kind + "_hash_cursor");
        resources.Acquire(kind + "_hash_buffer");
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var offset = 0L;
            while (offset < expectedLength)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var requested = (int)Math.Min(buffer.Length, expectedLength - offset);
                var count = RandomAccess.Read(handle, buffer.AsSpan(0, requested), offset);
                if (count == 0)
                {
                    throw new DocumentRangeV2Exception(
                        "incomplete_" + kind + "_read",
                        $"The {kind} hash reached EOF before its locked length.",
                        byteOffset: offset);
                }
                hash.AppendData(buffer, 0, count);
                offset = checked(offset + count);
            }
            if (RandomAccess.Read(handle, buffer.AsSpan(0, 1), offset) != 0)
            {
                throw new DocumentRangeV2Exception(
                    "locked_" + kind + "_length_mismatch",
                    $"The {kind} contains bytes beyond its locked length.");
            }
            var actual = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
            if (!string.Equals(actual, expectedSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new DocumentRangeV2Exception(
                    "locked_" + kind + "_hash_mismatch",
                    $"The {kind} SHA-256 differs from locked evidence.");
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
            resources.Release(kind + "_hash_buffer");
            resources.Release(kind + "_hash_cursor");
        }
    }

    private void ReplayItemDigests(
        string? path,
        CanonicalItemDigest destination,
        CancellationToken cancellationToken)
    {
        if (path == null)
        {
            return;
        }
        const int replayBufferBytes = 256 * 1024;
        var buffer = new byte[replayBufferBytes];
        resources.Acquire("replay_buffer");
        resources.Acquire("spill_handle");
        try
        {
            using var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                replayBufferBytes,
                FileOptions.SequentialScan);
            var carry = 0;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var count = stream.Read(buffer, carry, buffer.Length - carry);
                if (count == 0)
                {
                    if (carry != 0)
                    {
                        throw new DocumentRangeV2Exception(
                            "spill_corrupt",
                            "A v2 canonical spill ended with a partial item digest.");
                    }
                    break;
                }
                var available = checked(carry + count);
                var completeBytes = available -
                    (available % CanonicalItemDigest.ItemDigestBytes);
                for (var offset = 0;
                    offset < completeBytes;
                    offset += CanonicalItemDigest.ItemDigestBytes)
                {
                    destination.AppendDigest(buffer.AsSpan(
                        offset,
                        CanonicalItemDigest.ItemDigestBytes));
                }
                carry = available - completeBytes;
                if (carry != 0)
                {
                    buffer.AsSpan(completeBytes, carry).CopyTo(buffer);
                }
            }
        }
        finally
        {
            resources.Release("spill_handle");
            resources.Release("replay_buffer");
        }
    }

    private void ReserveSpillBytes(long maximum, int count)
    {
        while (true)
        {
            var current = Interlocked.Read(ref spilledBytes);
            if (current > maximum - count)
            {
                throw new DocumentRangeV2Exception(
                    "spill_limit",
                    "Canonical v2 spills exceeded the shared hard limit.");
            }
            if (Interlocked.CompareExchange(
                ref spilledBytes,
                checked(current + count),
                current) == current)
            {
                return;
            }
        }
    }

    private void ObserveWorkingSet(
        long maximum,
        DocumentRangeV2Telemetry? telemetry)
    {
        var value = DocumentRangeProcessMetrics.SampleWorkingSet();
        long current;
        do
        {
            current = Interlocked.Read(ref peakWorkingSetBytes);
            if (value <= current)
            {
                break;
            }
        }
        while (Interlocked.CompareExchange(ref peakWorkingSetBytes, value, current) != current);
        telemetry?.ObserveManagedHeap();
        if (value > maximum)
        {
            throw new DocumentRangeV2Exception(
                "working_set_limit",
                "The document-range v2 session exceeded its shared Working Set guard.");
        }
    }

    private static FileStream OpenReadHandle(string path, bool randomAccess)
    {
        return new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            bufferSize: 1,
            randomAccess ? FileOptions.RandomAccess : FileOptions.SequentialScan);
    }

    private static string CancellationCode(
        CancellationToken callerCancellation,
        CancellationToken deadlineCancellation,
        bool internalCancellation,
        string fallback)
    {
        if (callerCancellation.IsCancellationRequested)
        {
            return "cancelled";
        }
        if (deadlineCancellation.IsCancellationRequested)
        {
            return "file_timeout";
        }
        if (internalCancellation && string.Equals(fallback, "cancelled", StringComparison.Ordinal))
        {
            return "sibling_cancelled";
        }
        return fallback;
    }

    private static V2Failure ToFailure(
        Exception exception,
        V2FailurePhase phase,
        CancellationToken callerCancellation,
        CancellationToken deadlineCancellation,
        bool internalCancellation)
    {
        if (exception is DocumentRangeV2Exception v2)
        {
            return new V2Failure(
                phase,
                v2.Code,
                v2.Message,
                v2.DocumentOrdinal,
                v2.ByteOffset,
                int.MaxValue);
        }
        if (exception is OperationCanceledException)
        {
            return new V2Failure(
                phase,
                CancellationCode(
                    callerCancellation,
                    deadlineCancellation,
                    internalCancellation,
                    "cancelled"),
                exception.Message,
                null,
                null,
                int.MaxValue);
        }
        return new V2Failure(
            phase,
            "unexpected_" + phase.ToString().ToLowerInvariant() + "_failure",
            exception.Message,
            null,
            null,
            int.MaxValue);
    }

    private static V2Failure SelectPrimaryFailure(IEnumerable<V2Failure> failures)
    {
        var values = failures.ToArray();
        var roots = values.Where(value => !string.Equals(
            value.Code,
            "sibling_cancelled",
            StringComparison.Ordinal)).ToArray();
        return (roots.Length == 0 ? values : roots)
            .OrderBy(value => value.Phase)
            .ThenBy(value => value.DocumentOrdinal ?? int.MaxValue)
            .ThenBy(value => value.ByteOffset ?? long.MaxValue)
            .ThenBy(value => value.RangeIndex)
            .First();
    }

    private sealed record LockedFileIdentity(FileSignature Handle, FileSignature Path);

    private enum V2FailurePhase
    {
        Integrity,
        Range,
        Aggregation,
        Coordinator
    }

    private sealed record V2Failure(
        V2FailurePhase Phase,
        string Code,
        string Message,
        int? DocumentOrdinal,
        long? ByteOffset,
        int RangeIndex);

    private abstract record V2AggregateMessage(int RangeIndex);

    private sealed record V2RangeFactMessage(int RangeIndex, FactBatch Batch)
        : V2AggregateMessage(RangeIndex);

    private sealed record V2RangeDiagnosticMessage(
        int RangeIndex,
        ReferenceDiagnostic Diagnostic)
        : V2AggregateMessage(RangeIndex);

    private sealed record V2RangeWorkerResult(
        DocumentRangeV2RunnableRange Range,
        bool Success,
        long BytesConsumed,
        int LocalDocumentCount,
        string? FailureCode,
        string? FailureMessage,
        int? FailureDocumentOrdinal,
        long? FailureByteOffset,
        int FactCount,
        int DiagnosticCount,
        long StartedMilliseconds,
        long CompletedMilliseconds)
    {
        public static V2RangeWorkerResult Passed(
            DocumentRangeV2RunnableRange range,
            long bytesConsumed,
            int localDocumentCount,
            int factCount,
            int diagnosticCount,
            long startedMilliseconds,
            long completedMilliseconds)
        {
            return new V2RangeWorkerResult(
                range,
                true,
                bytesConsumed,
                localDocumentCount,
                null,
                null,
                null,
                null,
                factCount,
                diagnosticCount,
                startedMilliseconds,
                completedMilliseconds);
        }

        public static V2RangeWorkerResult Failed(
            DocumentRangeV2RunnableRange range,
            long bytesConsumed,
            string code,
            string message,
            int factCount,
            int diagnosticCount,
            long startedMilliseconds,
            long completedMilliseconds,
            int? documentOrdinal = null,
            long? byteOffset = null)
        {
            return new V2RangeWorkerResult(
                range,
                false,
                bytesConsumed,
                0,
                code,
                message,
                documentOrdinal ?? range.CoordinateBase.DocumentOrdinal,
                byteOffset ?? range.Plan.StartByteOffset,
                factCount,
                diagnosticCount,
                startedMilliseconds,
                completedMilliseconds);
        }
    }
}

internal sealed class DocumentRangeV2Stream : Stream
{
    private readonly SafeFileHandle handle;
    private readonly DocumentRangeV2PlannedRange range;
    private readonly int maximumReadBytes;
    private readonly Action<DocumentRangeV2PlannedRange, long>? progress;
    private readonly CancellationToken cancellationToken;
    private long position;
    private long newlineCount;
    private bool disposed;

    public DocumentRangeV2Stream(
        SafeFileHandle handle,
        DocumentRangeV2PlannedRange range,
        int maximumReadBytes,
        Action<DocumentRangeV2PlannedRange, long>? progress,
        CancellationToken cancellationToken)
    {
        this.handle = handle ?? throw new ArgumentNullException(nameof(handle));
        this.range = range ?? throw new ArgumentNullException(nameof(range));
        if (maximumReadBytes < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumReadBytes));
        }
        this.maximumReadBytes = maximumReadBytes;
        this.progress = progress;
        this.cancellationToken = cancellationToken;
    }

    public long BytesRead => position;

    public long NewlineCount => newlineCount;

    public override bool CanRead => !disposed;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => range.Length;

    public override long Position
    {
        get => position;
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        return Read(buffer.AsSpan(offset, count));
    }

    public override int Read(Span<byte> buffer)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var remaining = range.Length - position;
        if (remaining == 0)
        {
            return 0;
        }
        var requested = (int)Math.Min(
            Math.Min((long)buffer.Length, remaining),
            maximumReadBytes);
        var count = RandomAccess.Read(
            handle,
            buffer[..requested],
            checked(range.StartByteOffset + position));
        if (count == 0)
        {
            throw new EndOfStreamException(
                "A v2 range reached EOF before its assigned boundary.");
        }
        for (var index = 0; index < count; index++)
        {
            if (buffer[index] == (byte)'\n')
            {
                newlineCount++;
            }
        }
        position = checked(position + count);
        progress?.Invoke(range, position);
        cancellationToken.ThrowIfCancellationRequested();
        return count;
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) =>
        throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        disposed = true;
        base.Dispose(disposing);
    }
}

internal static class DocumentRangeV2ReaderFactory
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static (TextReader Reader, DocumentRangeV2Stream Stream, UnityYamlCoordinateMap Map)
        Create(
            SafeFileHandle handle,
            DocumentRangeV2RunnableRange range,
            int readBufferBytes,
            Action<DocumentRangeV2PlannedRange, long>? progress,
            CancellationToken cancellationToken)
    {
        var stream = new DocumentRangeV2Stream(
            handle,
            range.Plan,
            readBufferBytes,
            progress,
            cancellationToken);
        try
        {
            var reader = new StreamReader(
                stream,
                StrictUtf8,
                detectEncodingFromByteOrderMarks: range.Plan.RangeIndex == 0,
                bufferSize: readBufferBytes,
                leaveOpen: true);
            if (!range.Plan.RequiresDirectivePrefix)
            {
                return (reader, stream, new UnityYamlCoordinateMap(0, 0));
            }
            var prefixed = new PrefixTextReader(DocumentRangeReaderFactory.DirectivePrefix, reader);
            var lineOffset = checked(range.CoordinateBase.PhysicalLine - 3);
            return (
                prefixed,
                stream,
                new UnityYamlCoordinateMap(range.CoordinateBase.DocumentOrdinal, lineOffset));
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
}

internal sealed class V2RangeAggregateObservation : IDisposable
{
    private readonly SessionResourceLedger resources;
    private readonly int maximumRetainedFacts;
    private readonly string factSpillPath;
    private readonly string diagnosticSpillPath;
    private readonly List<string> createdFiles = new(2);
    private FileStream? factSpill;
    private FileStream? diagnosticSpill;
    private bool disposed;

    public V2RangeAggregateObservation(
        string spillRoot,
        int rangeIndex,
        int maximumRetainedFacts,
        SessionResourceLedger resources)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(spillRoot);
        if (rangeIndex < 0 || maximumRetainedFacts < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rangeIndex));
        }
        this.resources = resources ?? throw new ArgumentNullException(nameof(resources));
        this.maximumRetainedFacts = maximumRetainedFacts;
        RangeIndex = rangeIndex;
        factSpillPath = Path.Combine(spillRoot, $"range-{rangeIndex:D3}.v2.facts.bin");
        diagnosticSpillPath = Path.Combine(
            spillRoot,
            $"range-{rangeIndex:D3}.v2.diagnostics.bin");
    }

    public int RangeIndex { get; }

    public string? FactSpillPath { get; private set; }

    public string? DiagnosticSpillPath { get; private set; }

    public CanonicalItemDigest Facts { get; } = new();

    public CanonicalItemDigest Diagnostics { get; } = new();

    public List<NormalizedReferenceFact> RetainedFacts { get; } = new();

    public int FactCount { get; private set; }

    public int DiagnosticCount { get; private set; }

    public void AppendFact(
        ReadOnlySpan<byte> value,
        NormalizedReferenceFact fact,
        Action<int> reserve)
    {
        Span<byte> digest = stackalloc byte[CanonicalItemDigest.ItemDigestBytes];
        _ = SHA256.HashData(value, digest);
        reserve(digest.Length);
        if (factSpill == null)
        {
            factSpill = Open(factSpillPath);
            FactSpillPath = factSpillPath;
        }
        factSpill.Write(digest);
        Facts.AppendDigest(digest);
        FactCount++;
        if (RetainedFacts.Count < maximumRetainedFacts)
        {
            RetainedFacts.Add(fact);
        }
    }

    public void AppendDiagnostic(ReadOnlySpan<byte> value, Action<int> reserve)
    {
        Span<byte> digest = stackalloc byte[CanonicalItemDigest.ItemDigestBytes];
        _ = SHA256.HashData(value, digest);
        reserve(digest.Length);
        if (diagnosticSpill == null)
        {
            diagnosticSpill = Open(diagnosticSpillPath);
            DiagnosticSpillPath = diagnosticSpillPath;
        }
        diagnosticSpill.Write(digest);
        Diagnostics.AppendDigest(digest);
        DiagnosticCount++;
    }

    public void CompleteWrites()
    {
        Close(ref diagnosticSpill);
        Close(ref factSpill);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        Close(ref diagnosticSpill);
        Close(ref factSpill);
        Facts.Dispose();
        Diagnostics.Dispose();
        Exception? cleanupFailure = null;
        foreach (var path in createdFiles)
        {
            try
            {
                File.Delete(path);
                resources.Release("spill_file");
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException)
            {
                cleanupFailure ??= exception;
            }
        }
        if (cleanupFailure != null)
        {
            throw new DocumentRangeV2Exception(
                "spill_cleanup_failed",
                "A v2 canonical spill could not be removed.",
                innerException: cleanupFailure);
        }
    }

    private FileStream Open(string path)
    {
        var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.Read,
            64 * 1024,
            FileOptions.SequentialScan);
        resources.Acquire("spill_handle");
        try
        {
            createdFiles.Add(path);
            resources.Acquire("spill_file");
            return stream;
        }
        catch
        {
            stream.Dispose();
            resources.Release("spill_handle");
            throw;
        }
    }

    private void Close(ref FileStream? stream)
    {
        if (stream == null)
        {
            return;
        }
        stream.Dispose();
        stream = null;
        resources.Release("spill_handle");
    }
}
