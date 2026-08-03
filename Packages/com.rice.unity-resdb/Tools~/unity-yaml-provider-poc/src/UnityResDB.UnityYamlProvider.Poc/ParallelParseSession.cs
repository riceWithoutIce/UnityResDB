using System.Buffers.Binary;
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
        if (handleBefore.DeletePending || handleBefore.Length != request.ExpectedLength)
        {
            throw new DocumentRangePocException(
                "locked_length_mismatch",
                "The opened source length or delete state differs from locked evidence.");
        }

        using var deadlineCancellation = new CancellationTokenSource(request.Limits.FileDeadline);
        using var sessionCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            callerCancellation,
            deadlineCancellation.Token);
        resources.Acquire("cancellation_source", 2);
        try
        {
            var index = UnityYamlBoundaryIndexer.Build(
                source.SafeFileHandle,
                request,
                resources,
                value => ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes, value),
                sessionCancellation.Token);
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
            var rangeObservations = new RangeAggregateObservation[ranges.Count];
            try
            {
                try
                {
                    for (var rangeIndex = 0; rangeIndex < channels.Length; rangeIndex++)
                    {
                        var observation = new RangeAggregateObservation();
                        rangeObservations[rangeIndex] = observation;
                        await foreach (var message in channels[rangeIndex].Reader.ReadAllAsync())
                        {
                            switch (message)
                            {
                                case RangeFactMessage factMessage:
                                    foreach (var fact in factMessage.Batch.Facts)
                                    {
                                        var bytes = ProviderFactJson.SerializeFact(fact);
                                        globalFacts.Append(bytes);
                                        observation.Facts.Append(bytes);
                                        observation.FactCount++;
                                        if (retainedFacts.Count < request.Limits.MaximumRetainedFacts)
                                        {
                                            retainedFacts.Add(fact);
                                        }
                                    }
                                    break;
                                case RangeDiagnosticMessage diagnosticMessage:
                                    var diagnosticBytes = JsonSerializer.SerializeToUtf8Bytes(
                                        diagnosticMessage.Diagnostic,
                                        ProviderFactJson.Options);
                                    globalDiagnostics.Append(diagnosticBytes);
                                    observation.Diagnostics.Append(diagnosticBytes);
                                    observation.DiagnosticCount++;
                                    break;
                                default:
                                    throw new DocumentRangePocException(
                                        "unknown_range_message",
                                        "The range Aggregator received an unknown message.");
                            }
                            ObserveWorkingSet(request.Limits.MaximumWorkingSetBytes);
                        }
                    }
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
                        null,
                        null,
                        started.ElapsedMilliseconds,
                        Interlocked.Read(ref peakWorkingSetBytes),
                        states.Snapshot(),
                        receipts,
                        Array.Empty<NormalizedReferenceFact>(),
                        resources.Snapshot());
                }

                sessionCancellation.Token.ThrowIfCancellationRequested();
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
                foreach (var observation in rangeObservations)
                {
                    observation?.Dispose();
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
            resources.Release("cancellation_source", 2);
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

                factCount = checked(factCount + produced.Batch.Facts.Count);
                writer.WriteAsync(
                    new RangeFactMessage(produced.Batch),
                    sessionCancellation.Token).AsTask().GetAwaiter().GetResult();
            }

            void AcceptDiagnostic(ReferenceDiagnostic diagnostic)
            {
                diagnosticCount++;
                writer.WriteAsync(
                    new RangeDiagnosticMessage(diagnostic),
                    sessionCancellation.Token).AsTask().GetAwaiter().GetResult();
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
            resources.Release("buffer");
            resources.Release("view");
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
        public CanonicalItemDigest Facts { get; } = new();

        public CanonicalItemDigest Diagnostics { get; } = new();

        public int FactCount { get; set; }

        public int DiagnosticCount { get; set; }

        public void Dispose()
        {
            Facts.Dispose();
            Diagnostics.Dispose();
        }
    }
}

internal sealed class CanonicalItemDigest : IDisposable
{
    private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private bool completed;
    private string? value;

    public void Append(ReadOnlySpan<byte> item)
    {
        ObjectDisposedException.ThrowIf(completed, this);
        Span<byte> length = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(length, item.Length);
        hash.AppendData(length);
        hash.AppendData(item);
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
