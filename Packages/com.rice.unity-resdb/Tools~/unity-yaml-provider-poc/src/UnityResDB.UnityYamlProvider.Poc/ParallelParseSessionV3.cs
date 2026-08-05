using System.Buffers;
using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;
using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class ParallelParseSessionV3
{
    private static readonly SemaphoreSlim SessionAdmission = new(1, 1);
    private readonly SessionResourceLedger coordinatorResources = new();
    private readonly DocumentRangeV3StateTracker states = new();
    private long peakWorkingSetBytes;

    public async Task<DocumentRangeV3ParseResult> ExecuteAsync(
        DocumentRangeV3ParseRequest request,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        request = (request ?? throw new ArgumentNullException(nameof(request))).Validate();
        var telemetry = new DocumentRangeV3Telemetry(stopwatch);
        ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, telemetry);
        using var deadlineCancellation = new CancellationTokenSource(request.Limits.FileDeadline);
        using var sessionCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            deadlineCancellation.Token);
        coordinatorResources.Acquire("cancellation_source", 2);
        coordinatorResources.Acquire("cancellation_registration", 2);

        var admitted = false;
        FileStream? source = null;
        FileStream? meta = null;
        DocumentRangeV2Plan? plan = null;
        DocumentRangeV2IntegrityResult? integrity = null;
        var coordinates = Array.Empty<DocumentRangeV2CoordinateBase?>();
        var workers = new List<DocumentRangeV3WorkerExecution>();
        var workerTasks = new List<Task>();
        Task<DocumentRangeV3IntegrityExecution>? integrityTask = null;
        var workerTaskLeaseCount = 0;
        var integrityTaskLeaseAcquired = false;
        var childTasksDrained = false;
        DocumentRangeV3ParseResult? result = null;
        try
        {
            admitted = await SessionAdmission.WaitAsync(0, sessionCancellation.Token)
                .ConfigureAwait(false);
            if (!admitted)
            {
                throw new DocumentRangeV3Exception(
                    "parallel_session_busy",
                    "Another document-range v3 session owns the process admission lease.");
            }

            coordinatorResources.Acquire("session_lease");
            coordinatorResources.Acquire("coordinator");
            coordinatorResources.Acquire("staging_lease");
            source = OpenReadHandle(request.SourcePath, randomAccess: true);
            coordinatorResources.Acquire("coordinator_source_handle");
            meta = OpenReadHandle(request.MetaPath, randomAccess: false);
            coordinatorResources.Acquire("coordinator_meta_handle");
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
            coordinatorResources.Acquire("source_identity_lease");
            coordinatorResources.Acquire("meta_identity_lease");
            try
            {
                VerifyFileHash(
                    meta.SafeFileHandle,
                    request.ExpectedMetaLength,
                    request.ExpectedMetaSha256,
                    request.Limits.ReadBufferBytes,
                    "meta",
                    coordinatorResources,
                    sessionCancellation.Token);
                plan = UnityYamlSizeTargetedRangePlanner.Create(
                    source.SafeFileHandle,
                    request.ExpectedLength,
                    request.Limits.ToPlannerLimits(request.CompletionMeasurement),
                    coordinatorResources,
                    () => ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, telemetry),
                    sessionCancellation.Token);
                telemetry.PlanningCompleted(plan.ProbeBytesRead);
                request.Hooks?.AfterPlanned?.Invoke(plan);
                states.Transition(DocumentRangeV3SessionState.Planned);

                var worklists = BuildWorklists(plan, request.Limits.WorkerCount);
                foreach (var worklist in worklists)
                {
                    request.Hooks?.OnWorklistAssigned?.Invoke(
                        worklist.WorkerIndex,
                        worklist.Ranges);
                }
                coordinates = new DocumentRangeV2CoordinateBase?[plan.Ranges.Count];

                var integrityProgress = 0L;
                var lastIntegrityWorkingSetSample = 0L;
                var integrityRequest = request.ToIntegrityRequest() with
                {
                    Hooks = new DocumentRangeV2Hooks(
                        OnIntegrityBytesRead: bytes =>
                        {
                            Interlocked.Exchange(ref integrityProgress, bytes);
                            request.Hooks?.OnIntegrityBytesRead?.Invoke(bytes);
                        })
                };
                coordinatorResources.Acquire("integrity_task");
                integrityTaskLeaseAcquired = true;
                integrityTask = RunIntegrityAsync(
                    source.SafeFileHandle,
                    integrityRequest,
                    plan,
                    coordinates,
                    coordinatorResources,
                    telemetry,
                    stopwatch,
                    sessionCancellation,
                    deadlineCancellation.Token,
                    cancellationToken,
                    request.Hooks?.OnIntegrityCoordinate,
                    () =>
                    {
                        var progress = Interlocked.Read(ref integrityProgress);
                        if (progress - Interlocked.Read(ref lastIntegrityWorkingSetSample) <
                            16L * 1024 * 1024)
                        {
                            return;
                        }
                        Interlocked.Exchange(ref lastIntegrityWorkingSetSample, progress);
                        ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, telemetry);
                    });

                for (var index = 0; index < worklists.Count; index++)
                {
                    var worklist = worklists[index];
                    var budget = WorkerSpillBudget(
                        request.Limits.MaximumSpillBytes,
                        worklists.Count,
                        index);
                    var execution = new DocumentRangeV3WorkerExecution(worklist, budget);
                    workers.Add(execution);
                    var workerTask = Task.Factory.StartNew(
                        () => RunWorker(
                            execution,
                            request,
                            sourceIdentity,
                            stopwatch,
                            telemetry,
                            sessionCancellation,
                            deadlineCancellation.Token,
                            cancellationToken),
                        CancellationToken.None,
                        TaskCreationOptions.LongRunning,
                        TaskScheduler.Default);
                    workerTasks.Add(workerTask);
                    coordinatorResources.Acquire("worker_task");
                    workerTaskLeaseCount++;
                }

                states.Transition(DocumentRangeV3SessionState.Running);
                await Task.WhenAll(workerTasks).ConfigureAwait(false);
                var integrityExecution = await integrityTask.ConfigureAwait(false);
                childTasksDrained = true;
                coordinatorResources.Release("worker_task", workerTaskLeaseCount);
                workerTaskLeaseCount = 0;
                coordinatorResources.Release("integrity_task");
                integrityTaskLeaseAcquired = false;
                integrity = integrityExecution.Result;
                telemetry.JoinCompleted();
                states.Transition(DocumentRangeV3SessionState.Joined);

                var failure = SelectPrimaryFailure(
                    workers,
                    integrityExecution.Failure,
                    cancellationToken,
                    deadlineCancellation.Token);
                if (failure != null)
                {
                    states.Transition(
                        string.Equals(failure.Code, "cancelled", StringComparison.Ordinal)
                            ? DocumentRangeV3SessionState.Cancelled
                            : DocumentRangeV3SessionState.Failed);
                    result = BuildTerminalResult(
                        request,
                        plan,
                        integrity,
                        coordinates,
                        workers,
                        stopwatch,
                        telemetry,
                        success: false,
                        failure,
                        null);
                }
                else
                {
                    states.Transition(DocumentRangeV3SessionState.Reducing);
                    var reduction = Reduce(
                        request,
                        plan,
                        integrity ?? throw new DocumentRangeV3Exception(
                            "integrity_missing",
                            "The independent integrity lane did not return a terminal receipt."),
                        coordinates,
                        workers,
                        sessionCancellation.Token,
                        telemetry);

                    if (request.Hooks?.BeforeCommitAsync != null)
                    {
                        await request.Hooks.BeforeCommitAsync(
                            coordinatorResources,
                            sessionCancellation.Token).ConfigureAwait(false);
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
                        coordinatorResources,
                        sessionCancellation.Token);
                    ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, telemetry);
                    telemetry.ReductionCompleted();
                    result = BuildTerminalResult(
                        request,
                        plan,
                        integrity,
                        coordinates,
                        workers,
                        stopwatch,
                        telemetry,
                        success: true,
                        null,
                        reduction);
                }
            }
            finally
            {
                coordinatorResources.Release("meta_identity_lease");
                coordinatorResources.Release("source_identity_lease");
            }
        }
        catch (Exception exception)
        {
            sessionCancellation.Cancel();
            if (!childTasksDrained)
            {
                await DrainChildTasksAsync(workerTasks, integrityTask).ConfigureAwait(false);
                childTasksDrained = true;
                if (integrityTask is { Status: TaskStatus.RanToCompletion })
                {
                    integrity = integrityTask.Result.Result;
                }
                if (workerTaskLeaseCount > 0)
                {
                    coordinatorResources.Release("worker_task", workerTaskLeaseCount);
                    workerTaskLeaseCount = 0;
                }
                if (integrityTaskLeaseAcquired)
                {
                    coordinatorResources.Release("integrity_task");
                    integrityTaskLeaseAcquired = false;
                }
            }
            var failure = ToFailure(
                exception,
                DocumentRangeV3FailurePhase.Coordinator,
                cancellationToken,
                deadlineCancellation.Token,
                sessionCancellation.IsCancellationRequested);
            states.TryTerminal(
                string.Equals(failure.Code, "cancelled", StringComparison.Ordinal)
                    ? DocumentRangeV3SessionState.Cancelled
                    : DocumentRangeV3SessionState.Failed);
            result = BuildTerminalResult(
                request,
                plan,
                integrity,
                coordinates,
                workers,
                stopwatch,
                telemetry,
                success: false,
                failure,
                null);
        }
        finally
        {
            if (!childTasksDrained)
            {
                sessionCancellation.Cancel();
                await DrainChildTasksAsync(workerTasks, integrityTask).ConfigureAwait(false);
                childTasksDrained = true;
                if (workerTaskLeaseCount > 0)
                {
                    coordinatorResources.Release("worker_task", workerTaskLeaseCount);
                    workerTaskLeaseCount = 0;
                }
                if (integrityTaskLeaseAcquired)
                {
                    coordinatorResources.Release("integrity_task");
                    integrityTaskLeaseAcquired = false;
                }
            }
            foreach (var worker in workers)
            {
                worker.DisposeArtifacts();
            }
            if (meta != null)
            {
                meta.Dispose();
                coordinatorResources.Release("coordinator_meta_handle");
            }
            if (source != null)
            {
                source.Dispose();
                coordinatorResources.Release("coordinator_source_handle");
            }
            if (admitted)
            {
                coordinatorResources.Release("staging_lease");
                coordinatorResources.Release("coordinator");
                coordinatorResources.Release("session_lease");
                SessionAdmission.Release();
            }
            coordinatorResources.Release("cancellation_registration", 2);
            coordinatorResources.Release("cancellation_source", 2);
            var cleanupFailure = workers.FirstOrDefault(value => !value.Success);
            if (result is { Success: true } && cleanupFailure == null)
            {
                states.Transition(DocumentRangeV3SessionState.Completed);
            }
            else if (result is { Success: true })
            {
                states.TryTerminal(DocumentRangeV3SessionState.Failed);
                result = result with
                {
                    Success = false,
                    Status = "failed",
                    FailureCode = cleanupFailure?.FailureCode ?? "resource_cleanup_failure",
                    FailureMessage = cleanupFailure?.FailureMessage ??
                        "A v3 worker failed during final resource cleanup.",
                    CommittedFactCount = 0,
                    FactEvidenceSha256 = null,
                    DiagnosticSha256 = null,
                    RetainedFacts = Array.Empty<NormalizedReferenceFact>(),
                    RetainedDiagnostics = Array.Empty<ReferenceDiagnostic>()
                };
            }
            telemetry.FinalDrainCompleted();
            states.TryDisposed();
        }

        var workerReceipts = workers.Select(value => value.ToReceipt()).ToArray();
        var allResources = MergeResources(
            new[] { coordinatorResources.Snapshot() }
                .Concat(workerReceipts.Select(value => value.Resources)));
        return result! with
        {
            ElapsedMilliseconds = stopwatch.ElapsedMilliseconds,
            PeakWorkingSetBytes = Interlocked.Read(ref peakWorkingSetBytes),
            StateHistory = states.Snapshot(),
            WorkerReceipts = workerReceipts,
            Timing = telemetry.Snapshot(plan?.ProbeBytesRead ?? 0, workerReceipts),
            Resources = allResources
        };
    }

    private async Task<DocumentRangeV3IntegrityExecution> RunIntegrityAsync(
        SafeFileHandle sourceHandle,
        DocumentRangeV2ParseRequest request,
        DocumentRangeV2Plan plan,
        DocumentRangeV2CoordinateBase?[] coordinates,
        SessionResourceLedger resources,
        DocumentRangeV3Telemetry telemetry,
        Stopwatch stopwatch,
        CancellationTokenSource sessionCancellation,
        CancellationToken deadlineToken,
        CancellationToken callerCancellation,
        Action<DocumentRangeV2CoordinateBase>? coordinatePublished,
        Action observeWorkingSet)
    {
        telemetry.IntegrityStarted();
        try
        {
            var result = await ProgressiveUnityYamlIntegrityScanner.ScanAsync(
                sourceHandle,
                request,
                plan,
                runnable =>
                {
                    coordinates[runnable.Plan.RangeIndex] = runnable.CoordinateBase;
                    telemetry.CoordinatePublished(runnable.CoordinateBase);
                    coordinatePublished?.Invoke(runnable.CoordinateBase);
                    return ValueTask.CompletedTask;
                },
                resources,
                observeWorkingSet,
                stopwatch,
                sessionCancellation.Token).ConfigureAwait(false);
            telemetry.IntegrityCompleted(result.BytesRead);
            return new DocumentRangeV3IntegrityExecution(result, null);
        }
        catch (Exception exception)
        {
            var failure = ToFailure(
                exception,
                DocumentRangeV3FailurePhase.Integrity,
                callerCancellation,
                deadlineToken,
                sessionCancellation.IsCancellationRequested);
            sessionCancellation.Cancel();
            return new DocumentRangeV3IntegrityExecution(null, failure);
        }
    }

    private void RunWorker(
        DocumentRangeV3WorkerExecution execution,
        DocumentRangeV3ParseRequest request,
        DocumentRangeV3LockedIdentity coordinatorIdentity,
        Stopwatch stopwatch,
        DocumentRangeV3Telemetry telemetry,
        CancellationTokenSource sessionCancellation,
        CancellationToken deadlineToken,
        CancellationToken callerCancellation)
    {
        var worklist = execution.Worklist;
        execution.Start(stopwatch.ElapsedMilliseconds, Environment.CurrentManagedThreadId);
        execution.Resources.Acquire("worker_thread");
        FileStream? source = null;
        var identityLeaseAcquired = false;
        var telemetryStarted = false;
        try
        {
            telemetry.WorkerStarted();
            telemetryStarted = true;
            request.Hooks?.OnWorkerStarted?.Invoke(
                worklist.WorkerIndex,
                execution.ManagedThreadId);
            source = OpenReadHandle(request.SourcePath, randomAccess: true);
            execution.Resources.Acquire("worker_source_handle");
            var identity = CaptureLockedIdentity(
                source,
                request.SourcePath,
                request.ExpectedLength,
                request.ExpectedLastWriteTimeUtcTicks,
                "worker source");
            execution.Resources.Acquire("worker_source_identity_lease");
            identityLeaseAcquired = true;
            if (!identity.Handle.EquivalentTo(coordinatorIdentity.Handle))
            {
                throw new DocumentRangeV3Exception(
                    "worker_source_identity_mismatch",
                    "A worker source handle differs from the coordinator identity.");
            }

            var budget = new DocumentRangeV3WorkerSpillBudget(execution.MaximumSpillBytes);
            foreach (var range in worklist.Ranges)
            {
                sessionCancellation.Token.ThrowIfCancellationRequested();
                request.Hooks?.BeforeRangeParse?.Invoke(worklist.WorkerIndex, range);
                var injected = request.Hooks?.CreateRangeFailure?.Invoke(
                    worklist.WorkerIndex,
                    range);
                if (injected != null)
                {
                    throw injected;
                }

                var artifact = new DocumentRangeV3RangeArtifact(
                    worklist.WorkerIndex,
                    range,
                    Path.Combine(request.SpillRoot, $"worker-{worklist.WorkerIndex:D2}"),
                    request.Limits,
                    execution.Resources,
                    budget,
                    stopwatch.ElapsedMilliseconds);
                execution.Artifacts.Add(artifact);
                RunRange(
                    artifact,
                    source.SafeFileHandle,
                    request,
                    execution.Resources,
                    stopwatch,
                    sessionCancellation.Token,
                    telemetry);
                if (!artifact.Success)
                {
                    if (string.Equals(
                        artifact.FailureCode,
                        "cancelled",
                        StringComparison.Ordinal))
                    {
                        throw new OperationCanceledException(sessionCancellation.Token);
                    }
                    throw new DocumentRangeV3Exception(
                        artifact.FailureCode ?? "range_failure",
                        artifact.FailureMessage ?? "An isolated v3 range failed.",
                        range.RangeIndex);
                }
            }

            ValidateFinalIdentity(source, request.SourcePath, identity, "worker source");
            execution.Resources.Release("worker_source_identity_lease");
            identityLeaseAcquired = false;
            execution.MarkSuccess(stopwatch.ElapsedMilliseconds);
        }
        catch (Exception exception)
        {
            var failure = ToFailure(
                exception,
                DocumentRangeV3FailurePhase.Worker,
                callerCancellation,
                deadlineToken,
                sessionCancellation.IsCancellationRequested,
                worklist.WorkerIndex);
            execution.MarkFailure(
                failure.Code,
                failure.Message,
                stopwatch.ElapsedMilliseconds);
            sessionCancellation.Cancel();
        }
        finally
        {
            if (identityLeaseAcquired)
            {
                execution.Resources.Release("worker_source_identity_lease");
            }
            if (source != null)
            {
                source.Dispose();
                execution.Resources.Release("worker_source_handle");
            }
            execution.Resources.Release("worker_thread");
            if (telemetryStarted)
            {
                telemetry.WorkerCompleted();
            }
            try
            {
                request.Hooks?.OnWorkerCompleted?.Invoke(worklist.WorkerIndex);
            }
            catch (Exception exception)
            {
                if (execution.Success)
                {
                    execution.MarkFailure(
                        "worker_observer_failure",
                        exception.Message,
                        stopwatch.ElapsedMilliseconds);
                    sessionCancellation.Cancel();
                }
            }
        }
    }

    private static async Task DrainChildTasksAsync(
        IReadOnlyCollection<Task> workerTasks,
        Task<DocumentRangeV3IntegrityExecution>? integrityTask)
    {
        if (workerTasks.Count > 0)
        {
            try
            {
                await Task.WhenAll(workerTasks).ConfigureAwait(false);
            }
            catch
            {
            }
        }
        if (integrityTask != null)
        {
            try
            {
                await integrityTask.ConfigureAwait(false);
            }
            catch
            {
            }
        }
    }

    private void RunRange(
        DocumentRangeV3RangeArtifact artifact,
        SafeFileHandle sourceHandle,
        DocumentRangeV3ParseRequest request,
        SessionResourceLedger resources,
        Stopwatch stopwatch,
        CancellationToken cancellationToken,
        DocumentRangeV3Telemetry telemetry)
    {
        var range = artifact.Range;
        DocumentRangeV2Stream? rangeStream = null;
        TextReader? textReader = null;
        var parserStarted = false;
        resources.Acquire("range_view");
        resources.Acquire("range_buffer");
        resources.Acquire("parser_provider");
        try
        {
            var localRange = new DocumentRangeV2RunnableRange(
                range,
                new DocumentRangeV2CoordinateBase(
                    range.RangeIndex,
                    range.StartByteOffset,
                    0,
                    1,
                    artifact.StartedMilliseconds));
            var lastWorkingSetSample = 0L;
            var created = DocumentRangeV2ReaderFactory.Create(
                sourceHandle,
                localRange,
                request.Limits.ReadBufferBytes,
                (currentRange, bytesRead) =>
                {
                    request.Hooks?.OnRangeBytesRead?.Invoke(currentRange, bytesRead);
                    if (bytesRead - lastWorkingSetSample >= 16L * 1024 * 1024)
                    {
                        lastWorkingSetSample = bytesRead;
                        ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, telemetry);
                    }
                },
                cancellationToken);
            textReader = created.Reader;
            rangeStream = created.Stream;
            var validator = new ProviderAttemptLifecycleValidator(request.Limits.FactBatchLimits);
            ProviderAttemptTerminal? terminal = null;

            void AcceptMessage(ProviderFileMessage message)
            {
                terminal = validator.Accept(message) ?? terminal;
                if (message is FactBatchProduced produced)
                {
                    foreach (var fact in produced.Batch.Facts)
                    {
                        artifact.AcceptFact(fact);
                    }
                }
            }

            telemetry.ParserStarted();
            parserStarted = true;
            var providerResult = new UnityYamlReferenceProvider().Execute(
                textReader,
                $"document-range-v3-{range.RangeIndex}",
                request.LogicalPath,
                request.SourceGuid,
                request.Limits.FactBatchLimits,
                AcceptMessage,
                artifact.AcceptDiagnostic,
                cancellationToken,
                created.Map);
            if (!providerResult.Success || terminal is not { CanCommit: true })
            {
                artifact.Fail(
                    providerResult.FailureCode ?? terminal?.FailureCode ?? "provider_failure",
                    providerResult.FailureMessage ?? "The isolated v3 Parser failed.",
                    rangeStream.BytesRead,
                    stopwatch.ElapsedMilliseconds);
                return;
            }
            if (rangeStream.BytesRead != range.Length)
            {
                artifact.Fail(
                    "incomplete_range_read",
                    "The isolated v3 Parser did not consume its complete assigned byte interval.",
                    rangeStream.BytesRead,
                    stopwatch.ElapsedMilliseconds);
                return;
            }
            var localDocumentCount = providerResult.SyntaxSummary?.DocumentCount ?? 0;
            if (localDocumentCount < 1 || artifact.MaximumLocalFactDocument >= localDocumentCount ||
                artifact.MaximumLocalDiagnosticDocument >= localDocumentCount)
            {
                artifact.Fail(
                    "local_coordinate_escape",
                    "An isolated v3 result escaped its local half-open document interval.",
                    rangeStream.BytesRead,
                    stopwatch.ElapsedMilliseconds);
                return;
            }
            ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, telemetry);
            artifact.Pass(
                localDocumentCount,
                rangeStream.BytesRead,
                stopwatch.ElapsedMilliseconds);
        }
        catch (OperationCanceledException exception)
        {
            artifact.Fail(
                "cancelled",
                exception.Message,
                rangeStream?.BytesRead ?? 0,
                stopwatch.ElapsedMilliseconds);
        }
        catch (DocumentRangeV3Exception exception)
        {
            artifact.Fail(
                exception.Code,
                exception.Message,
                rangeStream?.BytesRead ?? 0,
                stopwatch.ElapsedMilliseconds);
        }
        catch (DocumentRangeV2Exception exception)
        {
            artifact.Fail(
                exception.Code,
                exception.Message,
                rangeStream?.BytesRead ?? 0,
                stopwatch.ElapsedMilliseconds);
        }
        catch (Exception exception)
        {
            artifact.Fail(
                "range_failure",
                exception.Message,
                rangeStream?.BytesRead ?? 0,
                stopwatch.ElapsedMilliseconds);
        }
        finally
        {
            if (parserStarted)
            {
                telemetry.ParserCompleted();
            }
            textReader?.Dispose();
            rangeStream?.Dispose();
            resources.Release("parser_provider");
            resources.Release("range_buffer");
            resources.Release("range_view");
        }
    }

    private DocumentRangeV3Reduction Reduce(
        DocumentRangeV3ParseRequest request,
        DocumentRangeV2Plan plan,
        DocumentRangeV2IntegrityResult integrity,
        IReadOnlyList<DocumentRangeV2CoordinateBase?> coordinates,
        IReadOnlyList<DocumentRangeV3WorkerExecution> workers,
        CancellationToken cancellationToken,
        DocumentRangeV3Telemetry telemetry)
    {
        if (integrity.SourceLength != plan.SourceLength ||
            !string.Equals(integrity.Sha256, request.ExpectedSha256, StringComparison.OrdinalIgnoreCase) ||
            integrity.BytesRead != request.ExpectedLength)
        {
            throw new DocumentRangeV3Exception(
                "integrity_mismatch",
                "The independent integrity lane differs from locked source evidence.");
        }
        if (coordinates.Count != plan.Ranges.Count || coordinates.Any(value => value == null))
        {
            throw new DocumentRangeV3Exception(
                "coordinate_coverage_missing",
                "The independent integrity lane did not validate every range coordinate.");
        }

        var artifacts = workers.SelectMany(value => value.Artifacts)
            .OrderBy(value => value.Range.RangeIndex)
            .ToArray();
        if (artifacts.Length != plan.Ranges.Count || artifacts.Any(value => !value.Success) ||
            artifacts.Select(value => value.Range.RangeIndex).Distinct().Count() != plan.Ranges.Count)
        {
            throw new DocumentRangeV3Exception(
                "range_terminal_coverage",
                "Every planned v3 range must have exactly one successful local terminal.");
        }

        using var globalFacts = new CanonicalItemDigest();
        using var globalDiagnostics = new CanonicalItemDigest();
        var retainedFacts = new List<NormalizedReferenceFact>();
        var retainedDiagnostics = new List<ReferenceDiagnostic>();
        var receipts = new List<DocumentRangeV3RangeReceipt>(artifacts.Length);
        var cumulativeDocuments = 0;
        foreach (var artifact in artifacts)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var coordinate = coordinates[artifact.Range.RangeIndex]!;
            if (coordinate.RangeIndex != artifact.Range.RangeIndex ||
                coordinate.StartByteOffset != artifact.Range.StartByteOffset ||
                coordinate.DocumentOrdinal != cumulativeDocuments)
            {
                throw new DocumentRangeV3Exception(
                    "coordinate_rebase_mismatch",
                    "A local v3 range does not match its independent global coordinate base.",
                    artifact.Range.RangeIndex);
            }

            var replayedFacts = ReplayLocalDigests(
                artifact.FactSpillPath,
                coordinatorResources,
                cancellationToken);
            var replayedDiagnostics = ReplayLocalDigests(
                artifact.DiagnosticSpillPath,
                coordinatorResources,
                cancellationToken);
            if (replayedFacts.Count != artifact.FactCount ||
                replayedDiagnostics.Count != artifact.DiagnosticCount ||
                !string.Equals(
                    replayedFacts.Sha256,
                    artifact.LocalFactEvidenceSha256,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    replayedDiagnostics.Sha256,
                    artifact.LocalDiagnosticSha256,
                    StringComparison.Ordinal))
            {
                throw new DocumentRangeV3Exception(
                    "local_spill_receipt_mismatch",
                    "A worker-local v3 spill differs from its terminal receipt.",
                    artifact.Range.RangeIndex);
            }

            globalFacts.Append(JsonSerializer.SerializeToUtf8Bytes(
                new DocumentRangeV3EvidenceEnvelope(
                    artifact.Range.RangeIndex,
                    artifact.Range.StartByteOffset,
                    artifact.Range.EndByteOffsetExclusive,
                    coordinate.DocumentOrdinal,
                    coordinate.PhysicalLine,
                    artifact.LocalDocumentCount,
                    artifact.FactCount,
                    artifact.LocalFactEvidenceSha256!),
                ProviderFactJson.Options));
            globalDiagnostics.Append(JsonSerializer.SerializeToUtf8Bytes(
                new DocumentRangeV3EvidenceEnvelope(
                    artifact.Range.RangeIndex,
                    artifact.Range.StartByteOffset,
                    artifact.Range.EndByteOffsetExclusive,
                    coordinate.DocumentOrdinal,
                    coordinate.PhysicalLine,
                    artifact.LocalDocumentCount,
                    artifact.DiagnosticCount,
                    artifact.LocalDiagnosticSha256!),
                ProviderFactJson.Options));

            retainedFacts.AddRange(artifact.RetainedFacts.Select(value =>
                Rebase(value, coordinate)));
            retainedDiagnostics.AddRange(artifact.RetainedDiagnostics.Select(value =>
                Rebase(value, coordinate)));
            receipts.Add(artifact.ToReceipt(coordinate));
            cumulativeDocuments = checked(cumulativeDocuments + artifact.LocalDocumentCount);
            ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, telemetry);
        }
        if (cumulativeDocuments != integrity.DocumentCount)
        {
            throw new DocumentRangeV3Exception(
                "document_coverage_mismatch",
                "Worker-local document totals differ from the independent integrity scan.");
        }

        return new DocumentRangeV3Reduction(
            receipts,
            retainedFacts,
            retainedDiagnostics,
            globalFacts.Complete(),
            globalDiagnostics.Complete());
    }

    private static NormalizedReferenceFact Rebase(
        NormalizedReferenceFact value,
        DocumentRangeV2CoordinateBase coordinate)
    {
        var document = value.Evidence.SourceDocument ?? throw new DocumentRangeV3Exception(
            "missing_local_document",
            "A retained v3 fact has no local document identity.");
        var evidence = value.Evidence with
        {
            SourceDocument = document with
            {
                DocumentIndex = checked(document.DocumentIndex + coordinate.DocumentOrdinal)
            },
            SourceLine = checked(value.Evidence.SourceLine + coordinate.PhysicalLine - 1)
        };
        return new NormalizedReferenceFact(
            value.SourceGuid,
            value.TargetGuid,
            value.Relation,
            evidence);
    }

    private static ReferenceDiagnostic Rebase(
        ReferenceDiagnostic value,
        DocumentRangeV2CoordinateBase coordinate)
    {
        return value with
        {
            SourceDocument = value.SourceDocument with
            {
                DocumentIndex = checked(
                    value.SourceDocument.DocumentIndex + coordinate.DocumentOrdinal)
            },
            SourceLine = checked(value.SourceLine + coordinate.PhysicalLine - 1)
        };
    }

    private static DocumentRangeV3ReplayReceipt ReplayLocalDigests(
        string? path,
        SessionResourceLedger resources,
        CancellationToken cancellationToken)
    {
        using var digest = new CanonicalItemDigest();
        if (path == null)
        {
            return new DocumentRangeV3ReplayReceipt(0, digest.Complete());
        }

        const int bufferBytes = 256 * 1024;
        var buffer = ArrayPool<byte>.Shared.Rent(bufferBytes);
        resources.Acquire("reduce_replay_buffer");
        resources.Acquire("reduce_spill_handle");
        var count = 0;
        try
        {
            using var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferBytes,
                FileOptions.SequentialScan);
            var carry = 0;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var read = stream.Read(buffer, carry, buffer.Length - carry);
                if (read == 0)
                {
                    if (carry != 0)
                    {
                        throw new DocumentRangeV3Exception(
                            "local_spill_corrupt",
                            "A worker-local v3 spill ended with a partial item digest.");
                    }
                    break;
                }
                var available = checked(carry + read);
                var completeBytes = available -
                    (available % CanonicalItemDigest.ItemDigestBytes);
                for (var offset = 0;
                    offset < completeBytes;
                    offset += CanonicalItemDigest.ItemDigestBytes)
                {
                    digest.AppendDigest(buffer.AsSpan(
                        offset,
                        CanonicalItemDigest.ItemDigestBytes));
                    count++;
                }
                carry = available - completeBytes;
                if (carry != 0)
                {
                    buffer.AsSpan(completeBytes, carry).CopyTo(buffer);
                }
            }
            return new DocumentRangeV3ReplayReceipt(count, digest.Complete());
        }
        finally
        {
            resources.Release("reduce_spill_handle");
            resources.Release("reduce_replay_buffer");
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private DocumentRangeV3ParseResult BuildTerminalResult(
        DocumentRangeV3ParseRequest request,
        DocumentRangeV2Plan? plan,
        DocumentRangeV2IntegrityResult? integrity,
        IReadOnlyList<DocumentRangeV2CoordinateBase?> coordinates,
        IReadOnlyList<DocumentRangeV3WorkerExecution> workers,
        Stopwatch stopwatch,
        DocumentRangeV3Telemetry telemetry,
        bool success,
        DocumentRangeV3Failure? failure,
        DocumentRangeV3Reduction? reduction)
    {
        var artifacts = workers.SelectMany(value => value.Artifacts).ToArray();
        var receipts = reduction?.RangeReceipts ?? artifacts
            .OrderBy(value => value.Range.RangeIndex)
            .Select(value => value.ToReceipt(
                value.Range.RangeIndex < coordinates.Count
                    ? coordinates[value.Range.RangeIndex]
                    : null))
            .ToArray();
        var facts = artifacts.Sum(value => value.FactCount);
        var diagnostics = artifacts.Sum(value => value.DiagnosticCount);
        return new DocumentRangeV3ParseResult(
            success,
            success
                ? "success"
                : string.Equals(failure?.Code, "cancelled", StringComparison.Ordinal)
                    ? "cancelled"
                    : "failed",
            failure?.Code,
            failure?.Message,
            request.Limits.WorkerCount,
            request.ExpectedLength,
            integrity?.Sha256,
            integrity?.DocumentCount ?? artifacts.Sum(value => value.LocalDocumentCount),
            plan?.Ranges.Count ?? 0,
            facts,
            success ? facts : 0,
            diagnostics,
            artifacts.Sum(value => value.SpilledBytes),
            success ? reduction?.FactEvidenceSha256 : null,
            success ? reduction?.DiagnosticSha256 : null,
            stopwatch.ElapsedMilliseconds,
            Interlocked.Read(ref peakWorkingSetBytes),
            states.Snapshot(),
            workers.Select(value => value.ToReceipt()).ToArray(),
            receipts,
            success ? reduction?.RetainedFacts ?? Array.Empty<NormalizedReferenceFact>() :
                Array.Empty<NormalizedReferenceFact>(),
            success ? reduction?.RetainedDiagnostics ?? Array.Empty<ReferenceDiagnostic>() :
                Array.Empty<ReferenceDiagnostic>(),
            telemetry.Snapshot(plan?.ProbeBytesRead ?? 0, workers.Select(value =>
                value.ToReceipt()).ToArray()),
            coordinatorResources.Snapshot());
    }

    private static IReadOnlyList<DocumentRangeV3WorklistPlan> BuildWorklists(
        DocumentRangeV2Plan plan,
        int workerCount)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (workerCount < 1 || plan.Ranges.Count < workerCount)
        {
            throw new DocumentRangeV3Exception(
                "insufficient_ranges_for_workers",
                "Document-range v3 requires at least one preassigned range per worker.");
        }

        var result = new List<DocumentRangeV3WorklistPlan>(workerCount);
        var nextRange = 0;
        var remainingBytes = plan.SourceLength;
        for (var worker = 0; worker < workerCount; worker++)
        {
            var remainingWorkers = workerCount - worker;
            var targetBytes = (remainingBytes + remainingWorkers - 1) / remainingWorkers;
            var ranges = new List<DocumentRangeV2PlannedRange>();
            var assigned = 0L;
            while (nextRange < plan.Ranges.Count)
            {
                var rangesAfter = plan.Ranges.Count - (nextRange + 1);
                var workersAfter = remainingWorkers - 1;
                if (ranges.Count > 0 && assigned >= targetBytes && rangesAfter >= workersAfter)
                {
                    break;
                }
                if (rangesAfter < workersAfter)
                {
                    break;
                }
                var range = plan.Ranges[nextRange++];
                ranges.Add(range);
                assigned = checked(assigned + range.Length);
            }
            if (ranges.Count == 0 && nextRange < plan.Ranges.Count)
            {
                var range = plan.Ranges[nextRange++];
                ranges.Add(range);
                assigned = range.Length;
            }
            result.Add(new DocumentRangeV3WorklistPlan(
                worker,
                Array.AsReadOnly(ranges.ToArray())));
            remainingBytes = checked(remainingBytes - assigned);
        }
        if (nextRange != plan.Ranges.Count || result.Any(value => value.Ranges.Count == 0))
        {
            throw new DocumentRangeV3Exception(
                "worklist_coverage_mismatch",
                "The deterministic v3 distributor did not assign every range exactly once.");
        }
        return result.ToArray();
    }

    private static long WorkerSpillBudget(long maximum, int workerCount, int workerIndex)
    {
        var baseValue = maximum / workerCount;
        var remainder = maximum % workerCount;
        return checked(baseValue + (workerIndex < remainder ? 1 : 0));
    }

    private static DocumentRangeV3Failure? SelectPrimaryFailure(
        IReadOnlyList<DocumentRangeV3WorkerExecution> workers,
        DocumentRangeV3Failure? integrityFailure,
        CancellationToken callerCancellation,
        CancellationToken deadlineCancellation)
    {
        var failures = workers.Where(value => !value.Success)
            .Select(value => new DocumentRangeV3Failure(
                DocumentRangeV3FailurePhase.Worker,
                value.FailureCode ?? "worker_failure",
                value.FailureMessage ?? "An isolated v3 worker failed.",
                value.Worklist.WorkerIndex))
            .Concat(integrityFailure == null
                ? Array.Empty<DocumentRangeV3Failure>()
                : new[] { integrityFailure })
            .ToArray();
        var roots = failures.Where(value => !string.Equals(
            value.Code,
            "sibling_cancelled",
            StringComparison.Ordinal)).ToArray();
        if (roots.Length > 0)
        {
            return roots.OrderBy(value => value.Phase)
                .ThenBy(value => value.WorkerIndex ?? int.MaxValue)
                .First();
        }
        if (callerCancellation.IsCancellationRequested)
        {
            return new DocumentRangeV3Failure(
                DocumentRangeV3FailurePhase.Coordinator,
                "cancelled",
                "The v3 session was cancelled by its caller.",
                null);
        }
        if (deadlineCancellation.IsCancellationRequested)
        {
            return new DocumentRangeV3Failure(
                DocumentRangeV3FailurePhase.Coordinator,
                "file_timeout",
                "The shared v3 deadline expired.",
                null);
        }
        return failures.FirstOrDefault();
    }

    private static DocumentRangeV3Failure ToFailure(
        Exception exception,
        DocumentRangeV3FailurePhase phase,
        CancellationToken callerCancellation,
        CancellationToken deadlineCancellation,
        bool internalCancellation,
        int? workerIndex = null)
    {
        if (exception is DocumentRangeV3Exception v3)
        {
            return new DocumentRangeV3Failure(
                phase,
                v3.Code,
                v3.Message,
                workerIndex ?? v3.RangeIndex);
        }
        if (exception is DocumentRangeV2Exception v2)
        {
            return new DocumentRangeV3Failure(phase, v2.Code, v2.Message, workerIndex);
        }
        if (exception is OperationCanceledException)
        {
            var code = callerCancellation.IsCancellationRequested
                ? "cancelled"
                : deadlineCancellation.IsCancellationRequested
                    ? "file_timeout"
                    : internalCancellation
                        ? "sibling_cancelled"
                        : "cancelled";
            return new DocumentRangeV3Failure(phase, code, exception.Message, workerIndex);
        }
        if (exception is IOException or UnauthorizedAccessException or Win32Exception)
        {
            return new DocumentRangeV3Failure(phase, "io_error", exception.Message, workerIndex);
        }
        return new DocumentRangeV3Failure(
            phase,
            "unexpected_" + phase.ToString().ToLowerInvariant() + "_failure",
            exception.Message,
            workerIndex);
    }

    private static DocumentRangeV3LockedIdentity CaptureLockedIdentity(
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
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or Win32Exception or
                WeakIdentityUnavailableException)
        {
            throw new DocumentRangeV3Exception(
                "strong_identity_required",
                $"Document-range v3 requires a strong {kind} identity.",
                innerException: exception);
        }
        if (handle.Strength != FileIdentityStrength.Strong ||
            currentPath.Strength != FileIdentityStrength.Strong ||
            !handle.EquivalentTo(currentPath))
        {
            throw new DocumentRangeV3Exception(
                "changed_during_read",
                $"The opened {kind} handle does not match its current path identity.");
        }
        if (handle.DeletePending || handle.Length != expectedLength ||
            handle.LastWriteTimeUtcTicks != expectedLastWriteTimeUtcTicks)
        {
            throw new DocumentRangeV3Exception(
                "locked_identity_mismatch",
                $"The opened {kind} differs from locked length, timestamp, or delete state.");
        }
        return new DocumentRangeV3LockedIdentity(handle, currentPath);
    }

    private static void ValidateFinalIdentity(
        FileStream stream,
        string path,
        DocumentRangeV3LockedIdentity before,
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
            throw new DocumentRangeV3Exception(
                "changed_during_read",
                $"The {kind} identity could not be revalidated.",
                innerException: exception);
        }
        if (!before.Handle.EquivalentTo(handleAfter) ||
            !before.Path.EquivalentTo(pathAfter) ||
            !handleAfter.EquivalentTo(pathAfter) || handleAfter.DeletePending)
        {
            throw new DocumentRangeV3Exception(
                "changed_during_read",
                $"The {kind} handle or current path changed during document-range v3 parsing.");
        }
    }

    private static void VerifyFileHash(
        SafeFileHandle handle,
        long expectedLength,
        string expectedSha256,
        int readBufferBytes,
        string kind,
        SessionResourceLedger resources,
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
                    throw new DocumentRangeV3Exception(
                        "incomplete_" + kind + "_read",
                        $"The {kind} hash reached EOF before its locked length.");
                }
                hash.AppendData(buffer, 0, count);
                offset = checked(offset + count);
            }
            if (RandomAccess.Read(handle, buffer.AsSpan(0, 1), offset) != 0)
            {
                throw new DocumentRangeV3Exception(
                    "locked_" + kind + "_length_mismatch",
                    $"The {kind} contains bytes beyond its locked length.");
            }
            var actual = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
            if (!string.Equals(actual, expectedSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new DocumentRangeV3Exception(
                    "locked_" + kind + "_hash_mismatch",
                    $"The {kind} SHA-256 differs from locked evidence.");
            }
        }
        finally
        {
            resources.Release(kind + "_hash_buffer");
            resources.Release(kind + "_hash_cursor");
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private void ObserveWorkingSet(long maximum, DocumentRangeV3Telemetry telemetry)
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
        telemetry.ObserveManagedHeap();
        if (value > maximum)
        {
            throw new DocumentRangeV3Exception(
                "working_set_limit",
                "The document-range v3 session exceeded its shared Working Set guard.");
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

    private static SessionResourceReceipt MergeResources(
        IEnumerable<SessionResourceReceipt> receipts)
    {
        return new SessionResourceReceipt(receipts
            .SelectMany(value => value.Resources)
            .GroupBy(value => value.Name, StringComparer.Ordinal)
            .OrderBy(value => value.Key, StringComparer.Ordinal)
            .Select(value => new SessionResourceCount(
                value.Key,
                value.Sum(item => item.Acquired),
                value.Sum(item => item.Released)))
            .ToArray());
    }
}

internal sealed class DocumentRangeV3RangeArtifact : IDisposable
{
    private readonly DocumentRangeV3LocalDigestBatcher facts;
    private readonly DocumentRangeV3LocalDigestBatcher diagnostics;
    private readonly int maximumRetainedFacts;
    private readonly int maximumRetainedDiagnostics;
    private bool terminal;

    public DocumentRangeV3RangeArtifact(
        int workerIndex,
        DocumentRangeV2PlannedRange range,
        string workerRoot,
        DocumentRangeV3Limits limits,
        SessionResourceLedger resources,
        DocumentRangeV3WorkerSpillBudget budget,
        long startedMilliseconds)
    {
        WorkerIndex = workerIndex;
        Range = range;
        StartedMilliseconds = startedMilliseconds;
        maximumRetainedFacts = limits.MaximumRetainedFactsPerRange;
        maximumRetainedDiagnostics = limits.MaximumRetainedDiagnosticsPerRange;
        Directory.CreateDirectory(workerRoot);
        facts = new DocumentRangeV3LocalDigestBatcher(
            Path.Combine(workerRoot, $"range-{range.RangeIndex:D3}.v3.facts.bin"),
            "fact",
            limits.LocalBatchTargetBytes,
            limits.MaximumLocalBatchItems,
            resources,
            budget);
        diagnostics = new DocumentRangeV3LocalDigestBatcher(
            Path.Combine(workerRoot, $"range-{range.RangeIndex:D3}.v3.diagnostics.bin"),
            "diagnostic",
            limits.LocalBatchTargetBytes,
            limits.MaximumLocalBatchItems,
            resources,
            budget);
    }

    public int WorkerIndex { get; }

    public DocumentRangeV2PlannedRange Range { get; }

    public long StartedMilliseconds { get; }

    public long CompletedMilliseconds { get; private set; }

    public bool Success { get; private set; }

    public string? FailureCode { get; private set; }

    public string? FailureMessage { get; private set; }

    public long BytesConsumed { get; private set; }

    public int LocalDocumentCount { get; private set; }

    public int FactCount => facts.ItemCount;

    public int DiagnosticCount => diagnostics.ItemCount;

    public int MaximumLocalFactDocument { get; private set; } = -1;

    public int MaximumLocalDiagnosticDocument { get; private set; } = -1;

    public string? FactSpillPath => facts.SpillPath;

    public string? DiagnosticSpillPath => diagnostics.SpillPath;

    public string? LocalFactEvidenceSha256 => facts.Sha256;

    public string? LocalDiagnosticSha256 => diagnostics.Sha256;

    public int FactBatchCount => facts.BatchCount;

    public int DiagnosticBatchCount => diagnostics.BatchCount;

    public int MaximumFactBatchBytes => facts.MaximumSerializedBatchBytes;

    public int MaximumDiagnosticBatchBytes => diagnostics.MaximumSerializedBatchBytes;

    public long SpilledBytes => checked(facts.SpilledBytes + diagnostics.SpilledBytes);

    public List<NormalizedReferenceFact> RetainedFacts { get; } = new();

    public List<ReferenceDiagnostic> RetainedDiagnostics { get; } = new();

    public void AcceptFact(NormalizedReferenceFact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);
        var document = fact.Evidence.SourceDocument ?? throw new DocumentRangeV3Exception(
            "missing_local_document",
            "An isolated v3 fact has no local document identity.",
            Range.RangeIndex);
        if (document.DocumentIndex < 0)
        {
            throw new DocumentRangeV3Exception(
                "local_coordinate_escape",
                "An isolated v3 fact has a negative local document coordinate.",
                Range.RangeIndex);
        }
        MaximumLocalFactDocument = Math.Max(MaximumLocalFactDocument, document.DocumentIndex);
        if (RetainedFacts.Count < maximumRetainedFacts)
        {
            RetainedFacts.Add(fact);
        }
        facts.Add(ProviderFactJson.SerializeFact(fact));
    }

    public void AcceptDiagnostic(ReferenceDiagnostic diagnostic)
    {
        ArgumentNullException.ThrowIfNull(diagnostic);
        if (diagnostic.SourceDocument.DocumentIndex < 0)
        {
            throw new DocumentRangeV3Exception(
                "local_coordinate_escape",
                "An isolated v3 diagnostic has a negative local document coordinate.",
                Range.RangeIndex);
        }
        MaximumLocalDiagnosticDocument = Math.Max(
            MaximumLocalDiagnosticDocument,
            diagnostic.SourceDocument.DocumentIndex);
        if (RetainedDiagnostics.Count < maximumRetainedDiagnostics)
        {
            RetainedDiagnostics.Add(diagnostic);
        }
        diagnostics.Add(JsonSerializer.SerializeToUtf8Bytes(
            diagnostic,
            ProviderFactJson.Options));
    }

    public DocumentRangeV3RangeArtifact Pass(
        int localDocumentCount,
        long bytesConsumed,
        long completedMilliseconds)
    {
        LocalDocumentCount = localDocumentCount;
        BytesConsumed = bytesConsumed;
        CompletedMilliseconds = completedMilliseconds;
        Complete();
        Success = true;
        return this;
    }

    public DocumentRangeV3RangeArtifact Fail(
        string code,
        string message,
        long bytesConsumed,
        long completedMilliseconds)
    {
        Success = false;
        FailureCode = code;
        FailureMessage = message;
        BytesConsumed = bytesConsumed;
        CompletedMilliseconds = completedMilliseconds;
        Complete();
        return this;
    }

    public DocumentRangeV3RangeReceipt ToReceipt(DocumentRangeV2CoordinateBase? coordinate)
    {
        var startDocument = coordinate?.DocumentOrdinal ?? 0;
        return new DocumentRangeV3RangeReceipt(
            WorkerIndex,
            Range.RangeIndex,
            Range.StartByteOffset,
            Range.EndByteOffsetExclusive,
            LocalDocumentCount,
            startDocument,
            checked(startDocument + LocalDocumentCount),
            coordinate?.PhysicalLine ?? 0,
            BytesConsumed,
            Success ? "success" : "failed",
            FailureCode,
            FactCount,
            DiagnosticCount,
            FactBatchCount,
            DiagnosticBatchCount,
            MaximumFactBatchBytes,
            MaximumDiagnosticBatchBytes,
            LocalFactEvidenceSha256,
            LocalDiagnosticSha256,
            SpilledBytes,
            StartedMilliseconds,
            CompletedMilliseconds);
    }

    public void Dispose()
    {
        Exception? failure = null;
        try
        {
            diagnostics.Dispose();
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        try
        {
            facts.Dispose();
        }
        catch (Exception exception)
        {
            failure ??= exception;
        }
        if (failure != null)
        {
            throw new DocumentRangeV3Exception(
                "spill_cleanup_failure",
                "A worker-local v3 spill could not be finalized and removed.",
                Range.RangeIndex,
                failure);
        }
    }

    private void Complete()
    {
        if (terminal)
        {
            return;
        }
        facts.Complete();
        diagnostics.Complete();
        terminal = true;
    }
}

internal sealed class DocumentRangeV3LocalDigestBatcher : IDisposable
{
    private readonly string path;
    private readonly string kind;
    private readonly int targetBytes;
    private readonly int maximumItems;
    private readonly SessionResourceLedger resources;
    private readonly DocumentRangeV3WorkerSpillBudget budget;
    private readonly List<byte[]> values = new();
    private readonly CanonicalItemDigest digest = new();
    private FileStream? stream;
    private int serializedBytes;
    private bool completed;

    public DocumentRangeV3LocalDigestBatcher(
        string path,
        string kind,
        int targetBytes,
        int maximumItems,
        SessionResourceLedger resources,
        DocumentRangeV3WorkerSpillBudget budget)
    {
        this.path = path;
        this.kind = kind;
        this.targetBytes = targetBytes;
        this.maximumItems = maximumItems;
        this.resources = resources;
        this.budget = budget;
    }

    public string? SpillPath { get; private set; }

    public int ItemCount { get; private set; }

    public int BatchCount { get; private set; }

    public int MaximumSerializedBatchBytes { get; private set; }

    public long SpilledBytes { get; private set; }

    public string? Sha256 { get; private set; }

    public void Add(byte[] value)
    {
        ArgumentNullException.ThrowIfNull(value);
        ObjectDisposedException.ThrowIf(completed, this);
        if (values.Count > 0 &&
            (serializedBytes > targetBytes - value.Length || values.Count >= maximumItems))
        {
            Flush();
        }
        values.Add(value);
        serializedBytes = checked(serializedBytes + value.Length);
        if (values.Count >= maximumItems || serializedBytes >= targetBytes)
        {
            Flush();
        }
    }

    public void Complete()
    {
        if (completed)
        {
            return;
        }
        try
        {
            Flush();
            Sha256 = digest.Complete();
            completed = true;
        }
        finally
        {
            Close();
        }
    }

    public void Dispose()
    {
        Exception? failure = null;
        try
        {
            if (!completed)
            {
                Complete();
            }
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        try
        {
            Close();
        }
        catch (Exception exception)
        {
            failure ??= exception;
        }
        digest.Dispose();
        if (SpillPath != null)
        {
            try
            {
                File.Delete(SpillPath);
                resources.Release("worker_spill_file");
                SpillPath = null;
            }
            catch (Exception exception)
            {
                failure ??= exception;
            }
        }
        if (failure != null)
        {
            throw failure;
        }
    }

    private void Flush()
    {
        if (values.Count == 0)
        {
            return;
        }
        var digestBytes = new byte[checked(values.Count * CanonicalItemDigest.ItemDigestBytes)];
        resources.Acquire("local_" + kind + "_batch_buffer");
        try
        {
            for (var index = 0; index < values.Count; index++)
            {
                var destination = digestBytes.AsSpan(
                    index * CanonicalItemDigest.ItemDigestBytes,
                    CanonicalItemDigest.ItemDigestBytes);
                _ = SHA256.HashData(values[index], destination);
                digest.AppendDigest(destination);
            }
            budget.Reserve(digestBytes.Length);
            EnsureStream().Write(digestBytes);
            ItemCount = checked(ItemCount + values.Count);
            BatchCount++;
            MaximumSerializedBatchBytes = Math.Max(
                MaximumSerializedBatchBytes,
                serializedBytes);
            SpilledBytes = checked(SpilledBytes + digestBytes.Length);
        }
        finally
        {
            values.Clear();
            serializedBytes = 0;
            resources.Release("local_" + kind + "_batch_buffer");
        }
    }

    private FileStream EnsureStream()
    {
        if (stream != null)
        {
            return stream;
        }
        stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.Read,
            64 * 1024,
            FileOptions.SequentialScan);
        resources.Acquire("worker_spill_handle");
        SpillPath = path;
        resources.Acquire("worker_spill_file");
        return stream;
    }

    private void Close()
    {
        if (stream == null)
        {
            return;
        }
        stream.Dispose();
        stream = null;
        resources.Release("worker_spill_handle");
    }
}

internal sealed class DocumentRangeV3WorkerSpillBudget
{
    private readonly long maximumBytes;
    private long reservedBytes;

    public DocumentRangeV3WorkerSpillBudget(long maximumBytes)
    {
        if (maximumBytes < CanonicalItemDigest.ItemDigestBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumBytes));
        }
        this.maximumBytes = maximumBytes;
    }

    public void Reserve(int bytes)
    {
        if (bytes < 0 || reservedBytes > maximumBytes - bytes)
        {
            throw new DocumentRangeV3Exception(
                "worker_spill_limit",
                "An isolated v3 worker exceeded its preassigned spill budget.");
        }
        reservedBytes = checked(reservedBytes + bytes);
    }
}

internal sealed class DocumentRangeV3WorkerExecution
{
    public DocumentRangeV3WorkerExecution(
        DocumentRangeV3WorklistPlan worklist,
        long maximumSpillBytes)
    {
        Worklist = worklist;
        MaximumSpillBytes = maximumSpillBytes;
    }

    public DocumentRangeV3WorklistPlan Worklist { get; }

    public long MaximumSpillBytes { get; }

    public long StartedMilliseconds { get; private set; }

    public long CompletedMilliseconds { get; private set; }

    public int ManagedThreadId { get; private set; }

    public bool Success { get; private set; }

    public string? FailureCode { get; private set; }

    public string? FailureMessage { get; private set; }

    public SessionResourceLedger Resources { get; } = new();

    public List<DocumentRangeV3RangeArtifact> Artifacts { get; } = new();

    public void Start(long startedMilliseconds, int managedThreadId)
    {
        if (ManagedThreadId != 0)
        {
            throw new InvalidOperationException("A v3 worker execution started more than once.");
        }
        StartedMilliseconds = startedMilliseconds;
        ManagedThreadId = managedThreadId;
    }

    public void MarkSuccess(long completedMilliseconds)
    {
        Success = true;
        CompletedMilliseconds = completedMilliseconds;
    }

    public void MarkFailure(string code, string message, long completedMilliseconds)
    {
        Success = false;
        FailureCode = code;
        FailureMessage = message;
        CompletedMilliseconds = completedMilliseconds;
    }

    public void DisposeArtifacts()
    {
        Exception? failure = null;
        foreach (var artifact in Artifacts)
        {
            try
            {
                artifact.Dispose();
            }
            catch (Exception exception)
            {
                failure ??= exception;
            }
        }
        if (failure != null && Success)
        {
            MarkFailure(
                "resource_cleanup_failure",
                failure.Message,
                CompletedMilliseconds);
        }
    }

    public DocumentRangeV3WorkerReceipt ToReceipt()
    {
        return new DocumentRangeV3WorkerReceipt(
            Worklist.WorkerIndex,
            ManagedThreadId,
            Worklist.Ranges.Select(value => value.RangeIndex).ToArray(),
            Worklist.AssignedBytes,
            StartedMilliseconds,
            CompletedMilliseconds,
            Artifacts.Sum(value => value.BytesConsumed),
            Artifacts.Sum(value => value.FactCount),
            Artifacts.Sum(value => value.DiagnosticCount),
            Artifacts.Sum(value => value.FactBatchCount),
            Artifacts.Sum(value => value.DiagnosticBatchCount),
            Artifacts.Sum(value => value.SpilledBytes),
            PeerWaitMilliseconds: 0,
            SharedQueueWaitMilliseconds: 0,
            Success ? "success" : "failed",
            FailureCode,
            Resources.Snapshot());
    }
}

internal sealed class DocumentRangeV3Telemetry
{
    private readonly object gate = new();
    private readonly Stopwatch stopwatch;
    private readonly List<DocumentRangeV2CoordinateBase> coordinates = new();
    private long planningCompletedMilliseconds;
    private long integrityEofMilliseconds;
    private long joinCompletedMilliseconds;
    private long reductionCompletedMilliseconds;
    private long finalDrainMilliseconds;
    private long integrityBytesRead;
    private long peakManagedHeapBytes;
    private int runningWorkers;
    private int maximumConcurrentWorkers;
    private int runningParsers;
    private int maximumConcurrentParsers;
    private long fourParserWindowStartMillisecondsPlusOne;
    private long fourParserOverlapMilliseconds;

    public DocumentRangeV3Telemetry(Stopwatch stopwatch)
    {
        this.stopwatch = stopwatch;
    }

    public void PlanningCompleted(long probeBytesRead)
    {
        _ = probeBytesRead;
        planningCompletedMilliseconds = stopwatch.ElapsedMilliseconds;
    }

    public void IntegrityStarted()
    {
    }

    public void CoordinatePublished(DocumentRangeV2CoordinateBase coordinate)
    {
        lock (gate)
        {
            coordinates.Add(coordinate with
            {
                PublishedMilliseconds = stopwatch.ElapsedMilliseconds
            });
        }
    }

    public void IntegrityCompleted(long bytesRead)
    {
        integrityBytesRead = bytesRead;
        integrityEofMilliseconds = stopwatch.ElapsedMilliseconds;
    }

    public void WorkerStarted()
    {
        var value = Interlocked.Increment(ref runningWorkers);
        int current;
        do
        {
            current = Volatile.Read(ref maximumConcurrentWorkers);
            if (value <= current)
            {
                break;
            }
        }
        while (Interlocked.CompareExchange(ref maximumConcurrentWorkers, value, current) != current);
    }

    public void WorkerCompleted()
    {
        Interlocked.Decrement(ref runningWorkers);
    }

    public void ParserStarted()
    {
        var value = Interlocked.Increment(ref runningParsers);
        int current;
        do
        {
            current = Volatile.Read(ref maximumConcurrentParsers);
            if (value <= current)
            {
                break;
            }
        }
        while (Interlocked.CompareExchange(
            ref maximumConcurrentParsers,
            value,
            current) != current);
        if (value == DocumentRangeV3Limits.MaximumWorkers)
        {
            _ = Interlocked.CompareExchange(
                ref fourParserWindowStartMillisecondsPlusOne,
                stopwatch.ElapsedMilliseconds + 1,
                0);
        }
    }

    public void ParserCompleted()
    {
        if (Volatile.Read(ref runningParsers) == DocumentRangeV3Limits.MaximumWorkers)
        {
            var startedPlusOne = Interlocked.Exchange(
                ref fourParserWindowStartMillisecondsPlusOne,
                0);
            if (startedPlusOne != 0)
            {
                Interlocked.Add(
                    ref fourParserOverlapMilliseconds,
                    Math.Max(0, stopwatch.ElapsedMilliseconds - (startedPlusOne - 1)));
            }
        }
        Interlocked.Decrement(ref runningParsers);
    }

    public void JoinCompleted()
    {
        joinCompletedMilliseconds = stopwatch.ElapsedMilliseconds;
    }

    public void ReductionCompleted()
    {
        reductionCompletedMilliseconds = stopwatch.ElapsedMilliseconds;
    }

    public void FinalDrainCompleted()
    {
        finalDrainMilliseconds = stopwatch.ElapsedMilliseconds;
    }

    public void ObserveManagedHeap()
    {
        var value = GC.GetTotalMemory(forceFullCollection: false);
        long current;
        do
        {
            current = Interlocked.Read(ref peakManagedHeapBytes);
            if (value <= current)
            {
                return;
            }
        }
        while (Interlocked.CompareExchange(ref peakManagedHeapBytes, value, current) != current);
    }

    public DocumentRangeV3TimingReceipt Snapshot(
        long probeBytesRead,
        IReadOnlyList<DocumentRangeV3WorkerReceipt> workers)
    {
        var active = workers.Where(value => value.AssignedRangeIndices.Count > 0).ToArray();
        var firstStart = active.Length == 0 ? 0 : active.Min(value => value.StartedMilliseconds);
        var lastCompleted = active.Length == 0 ? 0 : active.Max(value => value.CompletedMilliseconds);
        var overlap = active.Length < DocumentRangeV3Limits.MaximumWorkers
            ? 0
            : Math.Max(
                0,
                active.Min(value => value.CompletedMilliseconds) -
                    active.Max(value => value.StartedMilliseconds));
        DocumentRangeV2CoordinateBase[] coordinateSnapshot;
        lock (gate)
        {
            coordinateSnapshot = coordinates.OrderBy(value => value.RangeIndex).ToArray();
        }
        return new DocumentRangeV3TimingReceipt(
            planningCompletedMilliseconds,
            firstStart,
            lastCompleted,
            integrityEofMilliseconds,
            joinCompletedMilliseconds,
            reductionCompletedMilliseconds,
            finalDrainMilliseconds,
            probeBytesRead,
            integrityBytesRead,
            workers.Sum(value => value.ParserBytesRead),
            Volatile.Read(ref maximumConcurrentWorkers),
            Volatile.Read(ref maximumConcurrentParsers),
            overlap,
            Interlocked.Read(ref fourParserOverlapMilliseconds),
            active.Select(value => value.ManagedThreadId).Distinct().Count(),
            workers.Sum(value => value.PeerWaitMilliseconds),
            workers.Sum(value => value.SharedQueueWaitMilliseconds),
            Interlocked.Read(ref peakManagedHeapBytes),
            coordinateSnapshot);
    }
}

internal sealed class DocumentRangeV3StateTracker
{
    private readonly object gate = new();
    private readonly List<DocumentRangeV3SessionState> history =
        new() { DocumentRangeV3SessionState.Created };

    public void Transition(DocumentRangeV3SessionState state)
    {
        lock (gate)
        {
            if (!Allowed(history[^1], state))
            {
                throw new InvalidOperationException(
                    $"Invalid document-range v3 transition: {history[^1]} -> {state}.");
            }
            history.Add(state);
        }
    }

    public void TryTerminal(DocumentRangeV3SessionState state)
    {
        lock (gate)
        {
            if (history[^1] is DocumentRangeV3SessionState.Completed or
                DocumentRangeV3SessionState.Failed or
                DocumentRangeV3SessionState.Cancelled or
                DocumentRangeV3SessionState.Disposed)
            {
                return;
            }
            if (!Allowed(history[^1], state))
            {
                history.Add(DocumentRangeV3SessionState.Failed);
                return;
            }
            history.Add(state);
        }
    }

    public void TryDisposed()
    {
        lock (gate)
        {
            if (history[^1] == DocumentRangeV3SessionState.Disposed)
            {
                return;
            }
            if (history[^1] is not (
                DocumentRangeV3SessionState.Completed or
                DocumentRangeV3SessionState.Failed or
                DocumentRangeV3SessionState.Cancelled))
            {
                history.Add(DocumentRangeV3SessionState.Failed);
            }
            history.Add(DocumentRangeV3SessionState.Disposed);
        }
    }

    public IReadOnlyList<DocumentRangeV3SessionState> Snapshot()
    {
        lock (gate)
        {
            return history.ToArray();
        }
    }

    private static bool Allowed(
        DocumentRangeV3SessionState current,
        DocumentRangeV3SessionState next)
    {
        return (current, next) switch
        {
            (DocumentRangeV3SessionState.Created, DocumentRangeV3SessionState.Planned) => true,
            (DocumentRangeV3SessionState.Created, DocumentRangeV3SessionState.Failed) => true,
            (DocumentRangeV3SessionState.Created, DocumentRangeV3SessionState.Cancelled) => true,
            (DocumentRangeV3SessionState.Planned, DocumentRangeV3SessionState.Running) => true,
            (DocumentRangeV3SessionState.Planned, DocumentRangeV3SessionState.Failed) => true,
            (DocumentRangeV3SessionState.Planned, DocumentRangeV3SessionState.Cancelled) => true,
            (DocumentRangeV3SessionState.Running, DocumentRangeV3SessionState.Joined) => true,
            (DocumentRangeV3SessionState.Running, DocumentRangeV3SessionState.Failed) => true,
            (DocumentRangeV3SessionState.Running, DocumentRangeV3SessionState.Cancelled) => true,
            (DocumentRangeV3SessionState.Joined, DocumentRangeV3SessionState.Reducing) => true,
            (DocumentRangeV3SessionState.Joined, DocumentRangeV3SessionState.Failed) => true,
            (DocumentRangeV3SessionState.Joined, DocumentRangeV3SessionState.Cancelled) => true,
            (DocumentRangeV3SessionState.Reducing, DocumentRangeV3SessionState.Completed) => true,
            (DocumentRangeV3SessionState.Reducing, DocumentRangeV3SessionState.Failed) => true,
            (DocumentRangeV3SessionState.Reducing, DocumentRangeV3SessionState.Cancelled) => true,
            (DocumentRangeV3SessionState.Completed, DocumentRangeV3SessionState.Disposed) => true,
            (DocumentRangeV3SessionState.Failed, DocumentRangeV3SessionState.Disposed) => true,
            (DocumentRangeV3SessionState.Cancelled, DocumentRangeV3SessionState.Disposed) => true,
            _ => false
        };
    }
}

internal enum DocumentRangeV3FailurePhase
{
    Worker,
    Integrity,
    Coordinator
}

internal sealed record DocumentRangeV3Failure(
    DocumentRangeV3FailurePhase Phase,
    string Code,
    string Message,
    int? WorkerIndex);

internal sealed record DocumentRangeV3IntegrityExecution(
    DocumentRangeV2IntegrityResult? Result,
    DocumentRangeV3Failure? Failure);

internal sealed record DocumentRangeV3Reduction(
    IReadOnlyList<DocumentRangeV3RangeReceipt> RangeReceipts,
    IReadOnlyList<NormalizedReferenceFact> RetainedFacts,
    IReadOnlyList<ReferenceDiagnostic> RetainedDiagnostics,
    string FactEvidenceSha256,
    string DiagnosticSha256);

internal sealed record DocumentRangeV3EvidenceEnvelope(
    int RangeIndex,
    long StartByteOffset,
    long EndByteOffsetExclusive,
    int GlobalDocumentStartOrdinal,
    long GlobalPhysicalLineStart,
    int LocalDocumentCount,
    int ItemCount,
    string LocalEvidenceSha256);

internal sealed record DocumentRangeV3ReplayReceipt(int Count, string Sha256);

internal sealed record DocumentRangeV3LockedIdentity(
    FileSignature Handle,
    FileSignature Path);
