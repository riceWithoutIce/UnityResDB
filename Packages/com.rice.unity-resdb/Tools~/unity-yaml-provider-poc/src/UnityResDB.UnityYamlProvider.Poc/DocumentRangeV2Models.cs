using System.Diagnostics;

namespace Rice.UnityResDB.UnityYamlProvider;

internal enum DocumentRangeV2SessionState
{
    Created,
    Planned,
    Running,
    Draining,
    Completed,
    Failed,
    Cancelled,
    Disposed
}

internal sealed record DocumentRangeV2Limits(
    int WorkerCount,
    TimeSpan FileDeadline,
    long ActivationThresholdBytes,
    long TargetRangeBytes,
    long BoundarySearchRadiusBytes,
    long SmallTailBytes,
    long MaximumMergedRangeBytes,
    int MaximumLogicalRanges,
    long MaximumSourceBytes,
    int MaximumDocumentCount,
    long MaximumSpillBytes,
    int ReadBufferBytes,
    int MaximumRetainedFactsPerRange,
    long MaximumWorkingSetBytes,
    FactBatchLimits FactBatchLimits)
{
    public const int MaximumWorkers = 4;

    public static DocumentRangeV2Limits Locked(int workerCount = MaximumWorkers)
    {
        return new DocumentRangeV2Limits(
            workerCount,
            TimeSpan.FromSeconds(120),
            ActivationThresholdBytes: 256L * 1024 * 1024,
            TargetRangeBytes: 128L * 1024 * 1024,
            BoundarySearchRadiusBytes: 16L * 1024 * 1024,
            SmallTailBytes: 64L * 1024 * 1024,
            MaximumMergedRangeBytes: 192L * 1024 * 1024,
            MaximumLogicalRanges: 32,
            MaximumSourceBytes: 2047L * 1024 * 1024,
            MaximumDocumentCount: 4_000_000,
            MaximumSpillBytes: 1024L * 1024 * 1024,
            ReadBufferBytes: 64 * 1024,
            MaximumRetainedFactsPerRange: 0,
            MaximumWorkingSetBytes: 1024L * 1024 * 1024,
            new FactBatchLimits(64, 1024 * 1024));
    }

    public DocumentRangeV2Limits Validate()
    {
        if (WorkerCount is not (1 or 2 or 4))
        {
            throw new ArgumentOutOfRangeException(
                nameof(WorkerCount),
                "Document-range v2 worker count must be exactly 1, 2, or 4.");
        }
        if (FileDeadline <= TimeSpan.Zero || FileDeadline > TimeSpan.FromSeconds(120))
        {
            throw new ArgumentOutOfRangeException(
                nameof(FileDeadline),
                "The document-range v2 deadline must be positive and at most 120 seconds.");
        }
        if (ActivationThresholdBytes < 1 || TargetRangeBytes < 1 ||
            BoundarySearchRadiusBytes < 1 || SmallTailBytes < 1 ||
            MaximumMergedRangeBytes < 1 || MaximumSourceBytes < ActivationThresholdBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ActivationThresholdBytes),
                "Document-range v2 byte limits must be positive and ordered.");
        }
        if (BoundarySearchRadiusBytes >= TargetRangeBytes ||
            SmallTailBytes > TargetRangeBytes ||
            MaximumMergedRangeBytes < TargetRangeBytes ||
            MaximumMergedRangeBytes > checked(TargetRangeBytes + SmallTailBytes))
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumMergedRangeBytes),
                "Target, search, tail, and merged-range limits are inconsistent.");
        }
        if (MaximumLogicalRanges is < 2 or > 1024 || MaximumDocumentCount < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumLogicalRanges),
                "Logical-range and document-count limits must be bounded and positive.");
        }
        if (MaximumSpillBytes < CanonicalItemDigest.ItemDigestBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(MaximumSpillBytes));
        }
        if (ReadBufferBytes is < 4096 or > 1024 * 1024)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ReadBufferBytes),
                "The read buffer must be between 4 KiB and 1 MiB.");
        }
        if (MaximumRetainedFactsPerRange < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaximumRetainedFactsPerRange));
        }
        if (MaximumWorkingSetBytes < 64L * 1024 * 1024)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumWorkingSetBytes),
                "The Working Set guard must be at least 64 MiB.");
        }

        FactBatchLimits.Validate();
        return this;
    }
}

internal sealed record DocumentRangeV2ParseRequest(
    string SourcePath,
    string MetaPath,
    string LogicalPath,
    string OutputProjectRoot,
    string SpillRoot,
    string SourceGuid,
    long ExpectedLength,
    string ExpectedSha256,
    long ExpectedLastWriteTimeUtcTicks,
    long ExpectedMetaLength,
    string ExpectedMetaSha256,
    long ExpectedMetaLastWriteTimeUtcTicks,
    DocumentRangeV2Limits Limits,
    DocumentRangeV2Hooks? Hooks = null)
{
    public DocumentRangeV2ParseRequest Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(SourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(MetaPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(LogicalPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(OutputProjectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(SpillRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(SourceGuid);
        if (!Path.IsPathFullyQualified(SourcePath) || !Path.IsPathFullyQualified(MetaPath) ||
            !Path.IsPathFullyQualified(OutputProjectRoot) || !Path.IsPathFullyQualified(SpillRoot))
        {
            throw new ArgumentException("Document-range v2 physical paths must be absolute.");
        }
        if (!string.Equals(
            Path.GetFullPath(MetaPath),
            Path.GetFullPath(SourcePath + ".meta"),
            StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("MetaPath must identify the source sidecar .meta file.");
        }
        if (Path.IsPathFullyQualified(LogicalPath) ||
            !string.Equals(Path.GetExtension(LogicalPath), ".unity", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Document-range parallelism v2 admits only project-relative Unity Scene paths.");
        }
        if (ExpectedLength < 1 || ExpectedMetaLength < 1 ||
            ExpectedLastWriteTimeUtcTicks < 0 || ExpectedMetaLastWriteTimeUtcTicks < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ExpectedLength),
                "Locked source and meta evidence must be positive.");
        }
        ValidateSha256(ExpectedSha256, nameof(ExpectedSha256));
        ValidateSha256(ExpectedMetaSha256, nameof(ExpectedMetaSha256));
        _ = UnityGuid.NormalizeNonZero(SourceGuid, nameof(SourceGuid));
        Limits.Validate();
        if (ExpectedLength > Limits.MaximumSourceBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ExpectedLength),
                "The locked source exceeds the document-range v2 input limit.");
        }

        var outputRoot = Path.GetFullPath(OutputProjectRoot).TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
        var generatedRoot = Path.GetFullPath(Path.Combine(outputRoot, "Library", "ResDB"));
        var spillPath = Path.GetFullPath(SpillRoot);
        if (!spillPath.StartsWith(
            generatedRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Document-range v2 spills must remain below output Library/ResDB.");
        }
        RealSampleArguments.AssertNoReparsePoint(outputRoot, spillPath);
        Directory.CreateDirectory(spillPath);
        RealSampleArguments.AssertNoReparsePoint(outputRoot, spillPath);
        return this;
    }

    private static void ValidateSha256(string value, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Length != 64 || value.Any(character => !Uri.IsHexDigit(character)))
        {
            throw new ArgumentException(
                "A locked SHA-256 must contain exactly 64 hexadecimal characters.",
                name);
        }
    }
}

internal sealed record DocumentRangeV2Hooks(
    Action<DocumentRangeV2Plan>? AfterPlanned = null,
    Action<DocumentRangeV2CoordinateBase>? OnCoordinatePublished = null,
    Action<DocumentRangeV2PlannedRange>? OnRangeStarted = null,
    Action<DocumentRangeV2PlannedRange, long>? OnRangeBytesRead = null,
    Action<long>? OnIntegrityBytesRead = null,
    Func<DocumentRangeV2PlannedRange, Exception?>? CreateRangeFailure = null,
    Func<SessionResourceLedger, CancellationToken, Task>? BeforeCommitAsync = null);

internal sealed record DocumentRangeV2PlannedRange(
    int RangeIndex,
    long StartByteOffset,
    long EndByteOffsetExclusive,
    bool RequiresDirectivePrefix)
{
    public long Length => checked(EndByteOffsetExclusive - StartByteOffset);
}

internal sealed record DocumentRangeV2CutReceipt(
    int RangeIndex,
    long NominalByteOffset,
    long SearchStartByteOffset,
    long SearchEndByteOffsetInclusive,
    long SelectedByteOffset,
    long ProbeBytesRead,
    bool Applied);

internal sealed record DocumentRangeV2Plan(
    long SourceLength,
    long ProbeBytesRead,
    IReadOnlyList<DocumentRangeV2CutReceipt> Cuts,
    IReadOnlyList<DocumentRangeV2PlannedRange> Ranges);

internal sealed record DocumentRangeV2CoordinateBase(
    int RangeIndex,
    long StartByteOffset,
    int DocumentOrdinal,
    long PhysicalLine,
    long PublishedMilliseconds);

internal sealed record DocumentRangeV2RunnableRange(
    DocumentRangeV2PlannedRange Plan,
    DocumentRangeV2CoordinateBase CoordinateBase);

internal sealed record DocumentRangeV2RangeReceipt(
    int RangeIndex,
    long StartByteOffset,
    long EndByteOffsetExclusive,
    int DocumentStartOrdinal,
    int DocumentEndOrdinalExclusive,
    long BytesConsumed,
    string Status,
    string? FailureCode,
    int FactCount,
    int DiagnosticCount,
    string? FactEvidenceSha256,
    string? DiagnosticSha256,
    long QueuedMilliseconds,
    long StartedMilliseconds,
    long CompletedMilliseconds);

internal sealed record DocumentRangeV2TimingReceipt(
    long PlanningCompletedMilliseconds,
    long FirstParserStartMilliseconds,
    long IntegrityEofMilliseconds,
    long AggregationCompletedMilliseconds,
    long FinalDrainMilliseconds,
    long ProbeBytesRead,
    long IntegrityBytesRead,
    long ParserBytesRead,
    int PeakRunningRanges,
    int PeakQueueDepth,
    long PeakManagedHeapBytes,
    IReadOnlyList<DocumentRangeV2CoordinateBase> CoordinateBases);

internal sealed record DocumentRangeV2ParseResult(
    bool Success,
    string Status,
    string? FailureCode,
    string? FailureMessage,
    int? FailureDocumentOrdinal,
    long? FailureByteOffset,
    int WorkerCount,
    long SourceLength,
    string? SourceSha256,
    int DocumentCount,
    int RangeCount,
    int ProvisionalFactCount,
    int CommittedFactCount,
    int DiagnosticCount,
    long SpilledBytes,
    string? FactEvidenceSha256,
    string? DiagnosticSha256,
    long ElapsedMilliseconds,
    long PeakWorkingSetBytes,
    IReadOnlyList<DocumentRangeV2SessionState> StateHistory,
    IReadOnlyList<DocumentRangeV2RangeReceipt> RangeReceipts,
    IReadOnlyList<NormalizedReferenceFact> RetainedFacts,
    DocumentRangeV2TimingReceipt Timing,
    SessionResourceReceipt Resources);

internal sealed class DocumentRangeV2Exception : Exception
{
    public DocumentRangeV2Exception(
        string code,
        string message,
        int? documentOrdinal = null,
        long? byteOffset = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        Code = code;
        DocumentOrdinal = documentOrdinal;
        ByteOffset = byteOffset;
    }

    public string Code { get; }

    public int? DocumentOrdinal { get; }

    public long? ByteOffset { get; }
}

internal sealed class DocumentRangeV2Telemetry
{
    private readonly object gate = new();
    private readonly Stopwatch stopwatch;
    private readonly List<DocumentRangeV2CoordinateBase> coordinateBases = new();
    private long firstParserStartMilliseconds = -1;
    private long integrityEofMilliseconds = -1;
    private long aggregationCompletedMilliseconds = -1;
    private long finalDrainMilliseconds = -1;
    private long parserBytesRead;
    private long peakManagedHeapBytes;
    private int runningRanges;
    private int peakRunningRanges;
    private int queuedRanges;
    private int peakQueueDepth;

    public DocumentRangeV2Telemetry(Stopwatch stopwatch)
    {
        this.stopwatch = stopwatch ?? throw new ArgumentNullException(nameof(stopwatch));
    }

    public long PlanningCompletedMilliseconds { get; set; }

    public long IntegrityBytesRead { get; set; }

    public void CoordinatePublished(
        int rangeIndex,
        long startByteOffset,
        int documentOrdinal,
        long physicalLine)
    {
        var value = new DocumentRangeV2CoordinateBase(
            rangeIndex,
            startByteOffset,
            documentOrdinal,
            physicalLine,
            stopwatch.ElapsedMilliseconds);
        lock (gate)
        {
            coordinateBases.Add(value);
            queuedRanges++;
            peakQueueDepth = Math.Max(peakQueueDepth, queuedRanges);
        }
    }

    public void RangeStarted()
    {
        lock (gate)
        {
            queuedRanges = Math.Max(0, queuedRanges - 1);
            runningRanges++;
            peakRunningRanges = Math.Max(peakRunningRanges, runningRanges);
            if (firstParserStartMilliseconds < 0)
            {
                firstParserStartMilliseconds = stopwatch.ElapsedMilliseconds;
            }
        }
    }

    public void RangeCompleted(long bytesRead)
    {
        lock (gate)
        {
            runningRanges--;
            parserBytesRead = checked(parserBytesRead + bytesRead);
        }
    }

    public void IntegrityCompleted(long bytesRead)
    {
        lock (gate)
        {
            IntegrityBytesRead = bytesRead;
            integrityEofMilliseconds = stopwatch.ElapsedMilliseconds;
        }
    }

    public void AggregationCompleted()
    {
        lock (gate)
        {
            aggregationCompletedMilliseconds = stopwatch.ElapsedMilliseconds;
        }
    }

    public void FinalDrainCompleted()
    {
        lock (gate)
        {
            finalDrainMilliseconds = stopwatch.ElapsedMilliseconds;
        }
    }

    public void ObserveManagedHeap()
    {
        var bytes = GC.GetTotalMemory(forceFullCollection: false);
        lock (gate)
        {
            peakManagedHeapBytes = Math.Max(peakManagedHeapBytes, bytes);
        }
    }

    public DocumentRangeV2TimingReceipt Snapshot(long probeBytesRead)
    {
        lock (gate)
        {
            return new DocumentRangeV2TimingReceipt(
                PlanningCompletedMilliseconds,
                Math.Max(0, firstParserStartMilliseconds),
                Math.Max(0, integrityEofMilliseconds),
                Math.Max(0, aggregationCompletedMilliseconds),
                Math.Max(0, finalDrainMilliseconds),
                probeBytesRead,
                IntegrityBytesRead,
                parserBytesRead,
                peakRunningRanges,
                peakQueueDepth,
                peakManagedHeapBytes,
                coordinateBases.OrderBy(value => value.RangeIndex).ToArray());
        }
    }
}

internal sealed class DocumentRangeV2StateTracker
{
    private readonly object gate = new();
    private readonly List<DocumentRangeV2SessionState> history =
        new() { DocumentRangeV2SessionState.Created };

    public void Transition(DocumentRangeV2SessionState state)
    {
        lock (gate)
        {
            var current = history[^1];
            if (!Allowed(current, state))
            {
                throw new InvalidOperationException(
                    $"Invalid document-range v2 transition: {current} -> {state}.");
            }
            history.Add(state);
        }
    }

    public void TryTerminal(DocumentRangeV2SessionState state)
    {
        lock (gate)
        {
            var current = history[^1];
            if (current is DocumentRangeV2SessionState.Completed or
                DocumentRangeV2SessionState.Failed or
                DocumentRangeV2SessionState.Cancelled or
                DocumentRangeV2SessionState.Disposed)
            {
                return;
            }
            if (!Allowed(current, state))
            {
                throw new InvalidOperationException(
                    $"Invalid document-range v2 terminal transition: {current} -> {state}.");
            }
            history.Add(state);
        }
    }

    public void TryDisposed()
    {
        lock (gate)
        {
            if (history[^1] == DocumentRangeV2SessionState.Disposed)
            {
                return;
            }
            if (history[^1] is not (
                DocumentRangeV2SessionState.Completed or
                DocumentRangeV2SessionState.Failed or
                DocumentRangeV2SessionState.Cancelled))
            {
                history.Add(DocumentRangeV2SessionState.Failed);
            }
            history.Add(DocumentRangeV2SessionState.Disposed);
        }
    }

    public IReadOnlyList<DocumentRangeV2SessionState> Snapshot()
    {
        lock (gate)
        {
            return history.ToArray();
        }
    }

    private static bool Allowed(
        DocumentRangeV2SessionState current,
        DocumentRangeV2SessionState next)
    {
        return (current, next) switch
        {
            (DocumentRangeV2SessionState.Created, DocumentRangeV2SessionState.Planned) => true,
            (DocumentRangeV2SessionState.Created, DocumentRangeV2SessionState.Failed) => true,
            (DocumentRangeV2SessionState.Created, DocumentRangeV2SessionState.Cancelled) => true,
            (DocumentRangeV2SessionState.Planned, DocumentRangeV2SessionState.Running) => true,
            (DocumentRangeV2SessionState.Planned, DocumentRangeV2SessionState.Failed) => true,
            (DocumentRangeV2SessionState.Planned, DocumentRangeV2SessionState.Cancelled) => true,
            (DocumentRangeV2SessionState.Running, DocumentRangeV2SessionState.Draining) => true,
            (DocumentRangeV2SessionState.Running, DocumentRangeV2SessionState.Failed) => true,
            (DocumentRangeV2SessionState.Running, DocumentRangeV2SessionState.Cancelled) => true,
            (DocumentRangeV2SessionState.Draining, DocumentRangeV2SessionState.Completed) => true,
            (DocumentRangeV2SessionState.Draining, DocumentRangeV2SessionState.Failed) => true,
            (DocumentRangeV2SessionState.Draining, DocumentRangeV2SessionState.Cancelled) => true,
            (DocumentRangeV2SessionState.Completed, DocumentRangeV2SessionState.Disposed) => true,
            (DocumentRangeV2SessionState.Failed, DocumentRangeV2SessionState.Disposed) => true,
            (DocumentRangeV2SessionState.Cancelled, DocumentRangeV2SessionState.Disposed) => true,
            _ => false
        };
    }
}
