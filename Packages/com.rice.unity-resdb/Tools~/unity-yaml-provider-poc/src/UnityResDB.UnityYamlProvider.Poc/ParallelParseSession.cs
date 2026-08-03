using System.ComponentModel;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Channels;
using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class ParallelParseSession
{
    private const int FactChannelCapacity = 2;
    private static readonly SemaphoreSlim SessionAdmission = new(1, 1);

    private readonly SessionResourceLedger resources = new();
    private readonly SessionStateTracker states = new();
    private long peakWorkingSetBytes;
    private long spilledBytes;

    public async Task<DocumentRangeParseResult> ExecuteAsync(
        DocumentRangeParseRequest request,
        CancellationToken cancellationToken)
    {
        request = (request ?? throw new ArgumentNullException(nameof(request))).Validate();
        var started = System.Diagnostics.Stopwatch.StartNew();
        ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes);
        var admitted = await SessionAdmission.WaitAsync(0, cancellationToken)
            .ConfigureAwait(false);
        if (!admitted)
        {
            states.Transition(ParallelParseSessionState.Failed);
            states.Transition(ParallelParseSessionState.Disposed);
            return BuildFailure(
                request,
                started,
                "parallel_session_busy",
                "Another document-range session already owns the process admission lease.");
        }

        resources.Acquire("session_lease");
        FileStream? source = null;
        DocumentRangeParseResult? result = null;
        try
        {
            source = new FileStream(
                request.SourcePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                bufferSize: 1,
                FileOptions.RandomAccess);
            resources.Acquire("source_handle");
            result = await ExecuteOpenedAsync(source, request, started, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException exception)
        {
            var code = cancellationToken.IsCancellationRequested ? "cancelled" : "file_timeout";
            states.TryTerminal(
                cancellationToken.IsCancellationRequested
                    ? ParallelParseSessionState.Cancelled
                    : ParallelParseSessionState.Failed);
            result = BuildFailure(request, started, code, exception.Message);
        }
        catch (DocumentRangePocException exception)
        {
            states.TryTerminal(
                string.Equals(exception.Code, "cancelled", StringComparison.Ordinal)
                    ? ParallelParseSessionState.Cancelled
                    : ParallelParseSessionState.Failed);
            result = BuildFailure(
                request,
                started,
                exception.Code,
                exception.Message,
                exception.DocumentOrdinal,
                exception.ByteOffset);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or Win32Exception)
        {
            states.TryTerminal(ParallelParseSessionState.Failed);
            result = BuildFailure(request, started, "io_error", exception.Message);
        }
        finally
        {
            if (source != null)
            {
                source.Dispose();
                resources.Release("source_handle");
            }
            resources.Release("session_lease");
            SessionAdmission.Release();
            states.TryDisposed();
        }

        return result! with
        {
            ElapsedMilliseconds = started.ElapsedMilliseconds,
            PeakWorkingSetBytes = Interlocked.Read(ref peakWorkingSetBytes),
            StateHistory = states.Snapshot(),
            Resources = resources.Snapshot()
        };
    }

    private async Task<DocumentRangeParseResult> ExecuteOpenedAsync(
        FileStream source,
        DocumentRangeParseRequest request,
        System.Diagnostics.Stopwatch started,
        CancellationToken callerCancellation)
    {
        FileSignature handleBefore;
        FileSignature pathBefore;
        try
        {
            handleBefore = WindowsFileIdentity.CaptureHandle(source.SafeFileHandle);
            pathBefore = WindowsFileIdentity.CapturePath(request.SourcePath);
        }
        catch (WeakIdentityUnavailableException exception)
        {
            throw new DocumentRangePocException(
                "strong_identity_required",
                "Document-range parallelism requires a strong source identity.",
                innerException: exception);
        }

        if (handleBefore.Strength != FileIdentityStrength.Strong ||
            pathBefore.Strength != FileIdentityStrength.Strong ||
            !handleBefore.EquivalentTo(pathBefore))
        {
            throw new DocumentRangePocException(
                "changed_during_read",
                "The opened source handle does not match the current path identity.");
        }
        if (handleBefore.DeletePending || handleBefore.Length != request.ExpectedLength ||
            handleBefore.LastWriteTimeUtcTicks != request.ExpectedLastWriteTimeUtcTicks)
        {
            throw new DocumentRangePocException(
                "locked_identity_mismatch",
                "The opened source length, timestamp, or delete state differs from locked evidence.");
        }
        using var deadlineCancellation = new CancellationTokenSource(request.Limits.FileDeadline);
        using var sessionCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            callerCancellation,
            deadlineCancellation.Token);
        resources.Acquire("cancellation_source", 2);
        resources.Acquire("cancellation_registration", 2);
        var boundaryIndexAcquired = false;
        resources.Acquire("source_identity_lease");
        try
        {
            var index = UnityYamlBoundaryIndexer.Build(
                source.SafeFileHandle,
                request,
                resources,
                value => ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, value),
                sessionCancellation.Token);
            resources.Acquire("boundary_index");
            boundaryIndexAcquired = true;
            states.Transition(ParallelParseSessionState.BoundaryIndexed);
            request.Hooks?.AfterBoundaryIndexed?.Invoke(index);
            sessionCancellation.Token.ThrowIfCancellationRequested();

            var ranges = UnityYamlDocumentRangePartitioner.Create(index, request.Limits);
            states.Transition(ParallelParseSessionState.Running);
            var channels = ranges.Select(_ => Channel.CreateBounded<RangeMessage>(
                new BoundedChannelOptions(FactChannelCapacity)
                {
                    FullMode = BoundedChannelFullMode.Wait,
                    SingleReader = true,
                    SingleWriter = true,
                    AllowSynchronousContinuations = false
                })).ToArray();
            resources.Acquire("channel", channels.Length);
            var rangeObservations = ranges.Select(range =>
                new RangeAggregateObservation(
                    request.SpillRoot,
                    range.RangeIndex,
                    request.Limits.MaximumRetainedFacts,
                    resources)).ToArray();
            var coordinatorTasks = new Task[channels.Length];
            for (var indexValue = 0; indexValue < channels.Length; indexValue++)
            {
                var channel = channels[indexValue];
                var observation = rangeObservations[indexValue];
                resources.Acquire("coordinator_task");
                coordinatorTasks[indexValue] = Task.Run(async () =>
                {
                    try
                    {
                        await DrainRangeAsync(channel.Reader, observation, request.Limits)
                            .ConfigureAwait(false);
                    }
                    catch
                    {
                        sessionCancellation.Cancel();
                        throw;
                    }
                    finally
                    {
                        resources.Release("coordinator_task");
                    }
                });
            }

            var tasks = new Task<RangeLaneResult>[ranges.Count];
            for (var indexValue = 0; indexValue < ranges.Count; indexValue++)
            {
                var range = ranges[indexValue];
                var channel = channels[indexValue];
                resources.Acquire("task");
                tasks[indexValue] = Task.Run(() =>
                {
                    try
                    {
                        return RunLane(
                            source.SafeFileHandle,
                            request,
                            range,
                            channel.Writer,
                            sessionCancellation,
                            deadlineCancellation.Token,
                            callerCancellation);
                    }
                    finally
                    {
                        channel.Writer.TryComplete();
                        resources.Release("task");
                    }
                });
            }

            using var globalFacts = new CanonicalItemDigest();
            using var globalDiagnostics = new CanonicalItemDigest();
            var retainedFacts = new List<NormalizedReferenceFact>(
                request.Limits.MaximumRetainedFacts);
            resources.Acquire("coordinator");
            resources.Acquire("staging_lease");
            try
            {
                try
                {
                    await Task.WhenAll(coordinatorTasks).ConfigureAwait(false);
                }
                catch
                {
                    sessionCancellation.Cancel();
                    throw;
                }
                finally
                {
                    try
                    {
                        await Task.WhenAll(tasks).ConfigureAwait(false);
                    }
                    finally
                    {
                        DrainUnconsumedMessages(channels);
                        resources.Release("channel", channels.Length);
                    }
                }

                states.Transition(ParallelParseSessionState.Draining);
                var laneResults = tasks.Select(value => value.Result).ToArray();
                var receipts = BuildReceipts(ranges, laneResults, rangeObservations);
                ValidateReceipts(index, receipts);
                var provisionalFactCount = rangeObservations.Sum(value => value.FactCount);
                var diagnosticCount = rangeObservations.Sum(value => value.DiagnosticCount);
                if (laneResults.Sum(value => value.FactCount) != provisionalFactCount ||
                    laneResults.Sum(value => value.DiagnosticCount) != diagnosticCount)
                {
                    throw new DocumentRangePocException(
                        "range_aggregation_mismatch",
                        "Lane terminal counts differ from the bounded Aggregator stream.");
                }

                var failures = laneResults.Where(value => !value.Success).ToArray();
                if (failures.Length != 0)
                {
                    var primary = SelectPrimaryFailure(failures);
                    var cancelled = string.Equals(primary.FailureCode, "cancelled", StringComparison.Ordinal);
                    states.Transition(
                        cancelled
                            ? ParallelParseSessionState.Cancelled
                            : ParallelParseSessionState.Failed);
                    return new DocumentRangeParseResult(
                        false,
                        cancelled ? "cancelled" : "failed",
                        primary.FailureCode,
                        primary.FailureMessage,
                        primary.FailureDocumentOrdinal,
                        primary.FailureByteOffset,
                        request.Limits.LaneCount,
                        index.SourceLength,
                        index.Sha256,
                        index.Documents.Count,
                        ranges.Count,
                        provisionalFactCount,
                        0,
                        diagnosticCount,
                        Interlocked.Read(ref spilledBytes),
                        null,
                        null,
                        started.ElapsedMilliseconds,
                        Interlocked.Read(ref peakWorkingSetBytes),
                        states.Snapshot(),
                        receipts,
                        Array.Empty<NormalizedReferenceFact>(),
                        resources.Snapshot());
                }

                foreach (var observation in rangeObservations.OrderBy(
                    value => value.RangeIndex))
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
                        if (retainedFacts.Count >= request.Limits.MaximumRetainedFacts)
                        {
                            break;
                        }
                        retainedFacts.Add(fact);
                    }
                    ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes);
                    sessionCancellation.Token.ThrowIfCancellationRequested();
                }

                if (request.Hooks?.BeforeCommitAsync != null)
                {
                    await request.Hooks.BeforeCommitAsync(resources, sessionCancellation.Token)
                        .ConfigureAwait(false);
                    sessionCancellation.Token.ThrowIfCancellationRequested();
                }
                ValidateFinalIdentity(source, request.SourcePath, handleBefore, pathBefore);
                ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes);
                states.Transition(ParallelParseSessionState.Completed);
                return new DocumentRangeParseResult(
                    true,
                    "success",
                    null,
                    null,
                    null,
                    null,
                    request.Limits.LaneCount,
                    index.SourceLength,
                    index.Sha256,
                    index.Documents.Count,
                    ranges.Count,
                    provisionalFactCount,
                    provisionalFactCount,
                    diagnosticCount,
                    Interlocked.Read(ref spilledBytes),
                    globalFacts.Complete(),
                    globalDiagnostics.Complete(),
                    started.ElapsedMilliseconds,
                    Interlocked.Read(ref peakWorkingSetBytes),
                    states.Snapshot(),
                    receipts,
                    retainedFacts,
                    resources.Snapshot());
            }
            finally
            {
                Exception? cleanupFailure = null;
                foreach (var observation in rangeObservations)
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
                resources.Release("staging_lease");
                resources.Release("coordinator");
                if (cleanupFailure != null)
                {
                    throw cleanupFailure;
                }
            }
        }
        catch (OperationCanceledException exception)
        {
            var code = CancellationCode(
                callerCancellation,
                deadlineCancellation.Token,
                internalCancellation: sessionCancellation.IsCancellationRequested,
                fallback: "cancelled");
            throw new DocumentRangePocException(code, exception.Message, innerException: exception);
        }
        finally
        {
            if (boundaryIndexAcquired)
            {
                resources.Release("boundary_index");
            }
            resources.Release("cancellation_registration", 2);
            resources.Release("cancellation_source", 2);
            resources.Release("source_identity_lease");
        }
    }

    private RangeLaneResult RunLane(
        Microsoft.Win32.SafeHandles.SafeFileHandle sourceHandle,
        DocumentRangeParseRequest request,
        UnityYamlDocumentRange range,
        ChannelWriter<RangeMessage> writer,
        CancellationTokenSource sessionCancellation,
        CancellationToken deadlineToken,
        CancellationToken callerCancellation)
    {
        var validator = new ProviderAttemptLifecycleValidator(request.Limits.FactBatchLimits);
        ProviderAttemptTerminal? terminal = null;
        var factCount = 0;
        var diagnosticCount = 0;
        RandomAccessRangeStream? rangeStream = null;
        TextReader? reader = null;
        resources.Acquire("view");
        resources.Acquire("buffer");
        resources.Acquire("parser_provider");
        try
        {
            var injectedFailure = request.Hooks?.CreateRangeFailure?.Invoke(range);
            if (injectedFailure != null)
            {
                throw injectedFailure;
            }

            var created = DocumentRangeReaderFactory.Create(
                sourceHandle,
                range,
                request.Limits.ReadBufferBytes,
                (currentRange, bytesRead) =>
                {
                    ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes);
                    request.Hooks?.OnRangeBytesRead?.Invoke(currentRange, bytesRead);
                },
                sessionCancellation.Token);
            reader = created.Reader;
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
                        throw new DocumentRangePocException(
                            "missing_document_coordinate",
                            "A range fact has no source document coordinate.");
                    if (document.DocumentIndex < range.FirstDocumentOrdinal ||
                        document.DocumentIndex > range.LastDocumentOrdinal)
                    {
                        throw new DocumentRangePocException(
                            "range_coordinate_escape",
                            "A range fact escaped its assigned global document interval.",
                            document.DocumentIndex,
                            range.StartByteOffset);
                    }
                }

                resources.Acquire("fact_batch");
                try
                {
                    writer.WriteAsync(
                        new RangeFactMessage(produced.Batch),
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
                    new RangeDiagnosticMessage(diagnostic),
                    sessionCancellation.Token).AsTask().GetAwaiter().GetResult();
                diagnosticCount++;
            }

            var providerResult = provider.Execute(
                reader,
                $"document-range-{range.RangeIndex}",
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
                sessionCancellation.Cancel();
                return RangeLaneResult.Failed(
                    range,
                    rangeStream.BytesRead,
                    failureCode,
                    providerResult.FailureMessage ?? "The range Provider failed.",
                    factCount,
                    diagnosticCount);
            }
            if (rangeStream.BytesRead != range.Length)
            {
                sessionCancellation.Cancel();
                return RangeLaneResult.Failed(
                    range,
                    rangeStream.BytesRead,
                    "incomplete_range_read",
                    "The range Parser did not consume its complete assigned byte interval.",
                    factCount,
                    diagnosticCount);
            }

            return RangeLaneResult.Passed(
                range,
                rangeStream.BytesRead,
                factCount,
                diagnosticCount);
        }
        catch (OperationCanceledException exception)
        {
            var code = CancellationCode(
                callerCancellation,
                deadlineToken,
                sessionCancellation.IsCancellationRequested,
                "cancelled");
            return RangeLaneResult.Failed(
                range,
                rangeStream?.BytesRead ?? 0,
                code,
                exception.Message,
                factCount,
                diagnosticCount);
        }
        catch (DocumentRangePocException exception)
        {
            sessionCancellation.Cancel();
            return RangeLaneResult.Failed(
                range,
                rangeStream?.BytesRead ?? 0,
                exception.Code,
                exception.Message,
                factCount,
                diagnosticCount,
                exception.DocumentOrdinal,
                exception.ByteOffset);
        }
        catch (Exception exception)
        {
            sessionCancellation.Cancel();
            return RangeLaneResult.Failed(
                range,
                rangeStream?.BytesRead ?? 0,
                "range_failure",
                exception.Message,
                factCount,
                diagnosticCount);
        }
        finally
        {
            reader?.Dispose();
            rangeStream?.Dispose();
            resources.Release("parser_provider");
            resources.Release("buffer");
            resources.Release("view");
        }
    }

    private void DrainUnconsumedMessages(IReadOnlyList<Channel<RangeMessage>> channels)
    {
        foreach (var channel in channels)
        {
            while (channel.Reader.TryRead(out var message))
            {
                if (message is RangeFactMessage)
                {
                    resources.Release("fact_batch");
                }
            }
        }
    }

    private async Task DrainRangeAsync(
        ChannelReader<RangeMessage> reader,
        RangeAggregateObservation observation,
        DocumentRangeParallelismLimits limits)
    {
        var itemDigest = new byte[CanonicalItemDigest.ItemDigestBytes];
        using var spill = new RangeSpillWriter(observation, resources);
        await foreach (var message in reader.ReadAllAsync())
        {
            switch (message)
            {
                case RangeFactMessage factMessage:
                    try
                    {
                        foreach (var fact in factMessage.Batch.Facts)
                        {
                            var bytes = ProviderFactJson.SerializeFact(fact);
                            _ = SHA256.HashData(bytes, itemDigest);
                            ReserveSpillBytes(limits.MaximumSpillBytes, itemDigest.Length);
                            spill.WriteFactDigest(itemDigest);
                            observation.Facts.AppendDigest(itemDigest);
                            observation.FactCount++;
                            if (observation.RetainedFacts.Count <
                                observation.MaximumRetainedFacts)
                            {
                                observation.RetainedFacts.Add(fact);
                            }
                        }
                    }
                    finally
                    {
                        resources.Release("fact_batch");
                    }
                    break;
                case RangeDiagnosticMessage diagnosticMessage:
                    var diagnosticBytes = JsonSerializer.SerializeToUtf8Bytes(
                        diagnosticMessage.Diagnostic,
                        ProviderFactJson.Options);
                    _ = SHA256.HashData(diagnosticBytes, itemDigest);
                    ReserveSpillBytes(limits.MaximumSpillBytes, itemDigest.Length);
                    spill.WriteDiagnosticDigest(itemDigest);
                    observation.Diagnostics.AppendDigest(itemDigest);
                    observation.DiagnosticCount++;
                    break;
                default:
                    throw new DocumentRangePocException(
                        "unknown_range_message",
                        "A range coordinator received an unknown message.");
            }
            ObserveWorkingSet(limits.MaximumWorkingSetBytes);
        }
        spill.Complete();
    }

    private void ReplayItemDigests(
        string path,
        CanonicalItemDigest destination,
        CancellationToken cancellationToken)
    {
        const int replayBufferBytes = 256 * 1024;
        var buffer = new byte[replayBufferBytes];
        resources.Acquire("buffer");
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
                        throw new DocumentRangePocException(
                            "spill_corrupt",
                            "A canonical digest spill ended with a partial item hash.");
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
            resources.Release("buffer");
        }
    }

    private void ReserveSpillBytes(long maximum, int count)
    {
        while (true)
        {
            var current = Interlocked.Read(ref spilledBytes);
            if (current > maximum - count)
            {
                throw new DocumentRangePocException(
                    "spill_limit",
                    "Canonical digest spills exceeded the shared hard limit.");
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

    private static IReadOnlyList<DocumentRangeReceipt> BuildReceipts(
        IReadOnlyList<UnityYamlDocumentRange> ranges,
        IReadOnlyList<RangeLaneResult> lanes,
        IReadOnlyList<RangeAggregateObservation> observations)
    {
        var receipts = new DocumentRangeReceipt[ranges.Count];
        for (var index = 0; index < ranges.Count; index++)
        {
            var range = ranges[index];
            var lane = lanes[index];
            var observation = observations[index];
            receipts[index] = new DocumentRangeReceipt(
                range.RangeIndex,
                range.StartByteOffset,
                range.EndByteOffsetExclusive,
                range.FirstDocumentOrdinal,
                range.LastDocumentOrdinal,
                lane.BytesConsumed,
                lane.Success ? "success" : "failed",
                lane.FailureCode,
                observation.FactCount,
                observation.DiagnosticCount,
                observation.Facts.Complete(),
                observation.Diagnostics.Complete());
        }
        return receipts;
    }

    private static void ValidateReceipts(
        UnityYamlBoundaryIndex index,
        IReadOnlyList<DocumentRangeReceipt> receipts)
    {
        var nextByte = 0L;
        var nextDocument = 0;
        foreach (var receipt in receipts)
        {
            if (receipt.StartByteOffset != nextByte ||
                receipt.FirstDocumentOrdinal != nextDocument ||
                receipt.LastDocumentOrdinal < receipt.FirstDocumentOrdinal)
            {
                throw new DocumentRangePocException(
                    "range_receipt_mismatch",
                    "Range receipts contain a byte or document gap or overlap.");
            }
            nextByte = receipt.EndByteOffsetExclusive;
            nextDocument = checked(receipt.LastDocumentOrdinal + 1);
        }
        if (nextByte != index.SourceLength || nextDocument != index.Documents.Count)
        {
            throw new DocumentRangePocException(
                "range_receipt_mismatch",
                "Range receipts do not cover the complete source and document index.");
        }
    }

    private static RangeLaneResult SelectPrimaryFailure(IReadOnlyList<RangeLaneResult> failures)
    {
        var roots = failures
            .Where(value => !string.Equals(
                value.FailureCode,
                "sibling_cancelled",
                StringComparison.Ordinal))
            .ToArray();
        return (roots.Length == 0 ? failures : roots)
            .OrderBy(value => value.FailureDocumentOrdinal ?? int.MinValue)
            .ThenBy(value => value.FailureByteOffset ?? 0)
            .ThenBy(value => value.Range.RangeIndex)
            .First();
    }

    private static void ValidateFinalIdentity(
        FileStream source,
        string path,
        FileSignature handleBefore,
        FileSignature pathBefore)
    {
        FileSignature handleAfter;
        FileSignature pathAfter;
        try
        {
            handleAfter = WindowsFileIdentity.CaptureHandle(source.SafeFileHandle);
            pathAfter = WindowsFileIdentity.CapturePath(path);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or Win32Exception or
                WeakIdentityUnavailableException)
        {
            throw new DocumentRangePocException(
                "changed_during_read",
                "The source identity could not be revalidated after range parsing.",
                innerException: exception);
        }

        if (!handleBefore.EquivalentTo(handleAfter) ||
            !pathBefore.EquivalentTo(pathAfter) ||
            !handleAfter.EquivalentTo(pathAfter) || handleAfter.DeletePending)
        {
            throw new DocumentRangePocException(
                "changed_during_read",
                "The source handle or current path changed during range parsing.");
        }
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

    private void ObserveWorkingSet(long maximum, long? sample = null)
    {
        var value = sample ?? DocumentRangeProcessMetrics.SampleWorkingSet();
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

        if (value > maximum)
        {
            throw new DocumentRangePocException(
                "working_set_limit",
                "The document-range session exceeded its shared Working Set guard.");
        }
    }

    private DocumentRangeParseResult BuildFailure(
        DocumentRangeParseRequest request,
        System.Diagnostics.Stopwatch started,
        string code,
        string message,
        int? documentOrdinal = null,
        long? byteOffset = null)
    {
        return new DocumentRangeParseResult(
            false,
            string.Equals(code, "cancelled", StringComparison.Ordinal) ? "cancelled" : "failed",
            code,
            message,
            documentOrdinal,
            byteOffset,
            request.Limits.LaneCount,
            request.ExpectedLength,
            null,
            0,
            0,
            0,
            0,
            0,
            Interlocked.Read(ref spilledBytes),
            null,
            null,
            started.ElapsedMilliseconds,
            Interlocked.Read(ref peakWorkingSetBytes),
            states.Snapshot(),
            Array.Empty<DocumentRangeReceipt>(),
            Array.Empty<NormalizedReferenceFact>(),
            resources.Snapshot());
    }

    private abstract record RangeMessage;

    private sealed record RangeFactMessage(FactBatch Batch) : RangeMessage;

    private sealed record RangeDiagnosticMessage(ReferenceDiagnostic Diagnostic) : RangeMessage;

    private sealed record RangeLaneResult(
        UnityYamlDocumentRange Range,
        bool Success,
        long BytesConsumed,
        string? FailureCode,
        string? FailureMessage,
        int? FailureDocumentOrdinal,
        long? FailureByteOffset,
        int FactCount,
        int DiagnosticCount)
    {
        public static RangeLaneResult Passed(
            UnityYamlDocumentRange range,
            long bytesConsumed,
            int factCount,
            int diagnosticCount)
        {
            return new RangeLaneResult(
                range,
                true,
                bytesConsumed,
                null,
                null,
                null,
                null,
                factCount,
                diagnosticCount);
        }

        public static RangeLaneResult Failed(
            UnityYamlDocumentRange range,
            long bytesConsumed,
            string code,
            string message,
            int factCount,
            int diagnosticCount,
            int? documentOrdinal = null,
            long? byteOffset = null)
        {
            return new RangeLaneResult(
                range,
                false,
                bytesConsumed,
                code,
                message,
                documentOrdinal ?? range.FirstDocumentOrdinal,
                byteOffset ?? range.StartByteOffset,
                factCount,
                diagnosticCount);
        }
    }

    private sealed class RangeAggregateObservation : IDisposable
    {
        private readonly SessionResourceLedger resources;
        private readonly List<string> createdFiles = new(2);
        private bool disposed;

        public RangeAggregateObservation(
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
            RangeIndex = rangeIndex;
            MaximumRetainedFacts = maximumRetainedFacts;
            FactSpillPath = Path.Combine(spillRoot, $"range-{rangeIndex:D3}.facts.bin");
            DiagnosticSpillPath = Path.Combine(
                spillRoot,
                $"range-{rangeIndex:D3}.diagnostics.bin");
        }

        public int RangeIndex { get; }

        public int MaximumRetainedFacts { get; }

        public string FactSpillPath { get; }

        public string DiagnosticSpillPath { get; }

        public CanonicalItemDigest Facts { get; } = new();

        public CanonicalItemDigest Diagnostics { get; } = new();

        public List<NormalizedReferenceFact> RetainedFacts { get; } = new();

        public int FactCount { get; set; }

        public int DiagnosticCount { get; set; }

        public void RegisterFile(string path)
        {
            if (disposed || createdFiles.Contains(path, StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "A canonical digest spill file was registered more than once.");
            }
            createdFiles.Add(path);
            resources.Acquire("spill_file");
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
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
                throw new DocumentRangePocException(
                    "spill_cleanup_failed",
                    "A canonical digest spill could not be removed.",
                    innerException: cleanupFailure);
            }
        }
    }

    private sealed class RangeSpillWriter : IDisposable
    {
        private readonly RangeAggregateObservation observation;
        private readonly SessionResourceLedger resources;
        private FileStream? facts;
        private FileStream? diagnostics;
        private bool disposed;

        public RangeSpillWriter(
            RangeAggregateObservation observation,
            SessionResourceLedger resources)
        {
            this.observation = observation ??
                throw new ArgumentNullException(nameof(observation));
            this.resources = resources ?? throw new ArgumentNullException(nameof(resources));
            try
            {
                facts = Open(observation.FactSpillPath);
                diagnostics = Open(observation.DiagnosticSpillPath);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void WriteFactDigest(ReadOnlySpan<byte> digest)
        {
            ValidateDigest(digest);
            facts!.Write(digest);
        }

        public void WriteDiagnosticDigest(ReadOnlySpan<byte> digest)
        {
            ValidateDigest(digest);
            diagnostics!.Write(digest);
        }

        public void Complete()
        {
            facts!.Flush();
            diagnostics!.Flush();
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            Close(ref diagnostics);
            Close(ref facts);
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
                observation.RegisterFile(path);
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

        private static void ValidateDigest(ReadOnlySpan<byte> digest)
        {
            if (digest.Length != CanonicalItemDigest.ItemDigestBytes)
            {
                throw new ArgumentException("Canonical item hash length is invalid.");
            }
        }
    }
}

internal sealed class CanonicalItemDigest : IDisposable
{
    public const int ItemDigestBytes = 32;

    private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private bool completed;
    private string? value;

    public void Append(ReadOnlySpan<byte> item)
    {
        ObjectDisposedException.ThrowIf(completed, this);
        Span<byte> itemDigest = stackalloc byte[ItemDigestBytes];
        _ = SHA256.HashData(item, itemDigest);
        AppendDigest(itemDigest);
    }

    public void AppendDigest(ReadOnlySpan<byte> itemDigest)
    {
        ObjectDisposedException.ThrowIf(completed, this);
        if (itemDigest.Length != ItemDigestBytes)
        {
            throw new ArgumentException("Canonical item hash length is invalid.");
        }
        hash.AppendData(itemDigest);
    }

    public string Complete()
    {
        if (!completed)
        {
            value = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
            completed = true;
            hash.Dispose();
        }
        return value!;
    }

    public void Dispose()
    {
        if (!completed)
        {
            completed = true;
            hash.Dispose();
        }
    }
}

internal sealed class SessionResourceLedger
{
    private readonly object gate = new();
    private readonly Dictionary<string, MutableResourceCount> values =
        new(StringComparer.Ordinal);

    public void Acquire(string name, int count = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (count < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }
        lock (gate)
        {
            var value = Get(name);
            value.Acquired = checked(value.Acquired + count);
        }
    }

    public void Release(string name, int count = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (count < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }
        lock (gate)
        {
            var value = Get(name);
            if (value.Released + count > value.Acquired)
            {
                throw new InvalidOperationException($"Resource '{name}' was released too many times.");
            }
            value.Released = checked(value.Released + count);
        }
    }

    public SessionResourceReceipt Snapshot()
    {
        lock (gate)
        {
            return new SessionResourceReceipt(values
                .OrderBy(value => value.Key, StringComparer.Ordinal)
                .Select(value => new SessionResourceCount(
                    value.Key,
                    value.Value.Acquired,
                    value.Value.Released))
                .ToArray());
        }
    }

    private MutableResourceCount Get(string name)
    {
        if (!values.TryGetValue(name, out var value))
        {
            value = new MutableResourceCount();
            values.Add(name, value);
        }
        return value;
    }

    private sealed class MutableResourceCount
    {
        public int Acquired { get; set; }

        public int Released { get; set; }
    }
}

internal sealed class SessionStateTracker
{
    private readonly object gate = new();
    private readonly List<ParallelParseSessionState> history =
        new() { ParallelParseSessionState.Created };

    public void Transition(ParallelParseSessionState state)
    {
        lock (gate)
        {
            var current = history[^1];
            if (!Allowed(current, state))
            {
                throw new InvalidOperationException(
                    $"Invalid ParallelParseSession transition: {current} -> {state}.");
            }
            history.Add(state);
        }
    }

    public void TryTerminal(ParallelParseSessionState state)
    {
        lock (gate)
        {
            var current = history[^1];
            if (current is ParallelParseSessionState.Completed or
                ParallelParseSessionState.Failed or
                ParallelParseSessionState.Cancelled or
                ParallelParseSessionState.Disposed)
            {
                return;
            }
            if (!Allowed(current, state))
            {
                throw new InvalidOperationException(
                    $"Invalid ParallelParseSession terminal transition: {current} -> {state}.");
            }
            history.Add(state);
        }
    }

    public void TryDisposed()
    {
        lock (gate)
        {
            if (history[^1] == ParallelParseSessionState.Disposed)
            {
                return;
            }
            if (history[^1] is not (
                ParallelParseSessionState.Completed or
                ParallelParseSessionState.Failed or
                ParallelParseSessionState.Cancelled))
            {
                history.Add(ParallelParseSessionState.Failed);
            }
            history.Add(ParallelParseSessionState.Disposed);
        }
    }

    public IReadOnlyList<ParallelParseSessionState> Snapshot()
    {
        lock (gate)
        {
            return history.ToArray();
        }
    }

    private static bool Allowed(
        ParallelParseSessionState current,
        ParallelParseSessionState next)
    {
        return (current, next) switch
        {
            (ParallelParseSessionState.Created, ParallelParseSessionState.BoundaryIndexed) => true,
            (ParallelParseSessionState.Created, ParallelParseSessionState.Failed) => true,
            (ParallelParseSessionState.Created, ParallelParseSessionState.Cancelled) => true,
            (ParallelParseSessionState.BoundaryIndexed, ParallelParseSessionState.Running) => true,
            (ParallelParseSessionState.BoundaryIndexed, ParallelParseSessionState.Failed) => true,
            (ParallelParseSessionState.BoundaryIndexed, ParallelParseSessionState.Cancelled) => true,
            (ParallelParseSessionState.Running, ParallelParseSessionState.Draining) => true,
            (ParallelParseSessionState.Running, ParallelParseSessionState.Failed) => true,
            (ParallelParseSessionState.Running, ParallelParseSessionState.Cancelled) => true,
            (ParallelParseSessionState.Draining, ParallelParseSessionState.Completed) => true,
            (ParallelParseSessionState.Draining, ParallelParseSessionState.Failed) => true,
            (ParallelParseSessionState.Draining, ParallelParseSessionState.Cancelled) => true,
            (ParallelParseSessionState.Completed, ParallelParseSessionState.Disposed) => true,
            (ParallelParseSessionState.Failed, ParallelParseSessionState.Disposed) => true,
            (ParallelParseSessionState.Cancelled, ParallelParseSessionState.Disposed) => true,
            _ => false
        };
    }
}
