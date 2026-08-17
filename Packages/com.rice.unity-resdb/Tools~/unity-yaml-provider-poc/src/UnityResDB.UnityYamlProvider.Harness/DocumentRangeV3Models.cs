namespace Rice.UnityResDB.UnityYamlProvider;

internal enum DocumentRangeV3SessionState
{
    Created,
    Planned,
    Running,
    Joined,
    Reducing,
    Completed,
    Failed,
    Cancelled,
    Disposed
}

internal sealed record DocumentRangeV3Limits(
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
    int MaximumRetainedDiagnosticsPerRange,
    long MaximumWorkingSetBytes,
    int LocalBatchTargetBytes,
    int MaximumLocalBatchItems,
    FactBatchLimits FactBatchLimits)
{
    public const int MaximumWorkers = 4;
    public const int LockedDeadlineSeconds = 120;
    public const int CompletionMeasurementDeadlineSeconds = 600;

    public static DocumentRangeV3Limits Locked(int workerCount = MaximumWorkers)
    {
        // TODO(document-range-v3): Move the deadline into a reviewed profile
        // configuration without changing the immutable 120-second identity.
        return new DocumentRangeV3Limits(
            workerCount,
            TimeSpan.FromSeconds(LockedDeadlineSeconds),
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
            MaximumRetainedDiagnosticsPerRange: 0,
            MaximumWorkingSetBytes: 1024L * 1024 * 1024,
            LocalBatchTargetBytes: 256 * 1024,
            MaximumLocalBatchItems: 4096,
            new FactBatchLimits(64, 1024 * 1024));
    }

    public static DocumentRangeV3Limits CompletionMeasurement()
    {
        return Locked() with
        {
            FileDeadline = TimeSpan.FromSeconds(CompletionMeasurementDeadlineSeconds)
        };
    }

    public DocumentRangeV3Limits Validate()
    {
        return ValidateCore(TimeSpan.FromSeconds(LockedDeadlineSeconds));
    }

    public DocumentRangeV3Limits ValidateCompletionMeasurement()
    {
        return ValidateCore(TimeSpan.FromSeconds(CompletionMeasurementDeadlineSeconds));
    }

    private DocumentRangeV3Limits ValidateCore(TimeSpan maximumDeadline)
    {
        if (WorkerCount is not (1 or MaximumWorkers))
        {
            throw new ArgumentOutOfRangeException(
                nameof(WorkerCount),
                "Document-range v3 admits only the single-worker baseline or four workers.");
        }
        if (FileDeadline <= TimeSpan.Zero || FileDeadline > maximumDeadline)
        {
            throw new ArgumentOutOfRangeException(
                nameof(FileDeadline),
                $"The document-range v3 deadline must be positive and at most " +
                $"{maximumDeadline.TotalSeconds:F0} seconds.");
        }
        if (ActivationThresholdBytes < 1 || TargetRangeBytes < 1 ||
            BoundarySearchRadiusBytes < 1 || SmallTailBytes < 1 ||
            MaximumMergedRangeBytes < 1 || MaximumSourceBytes < ActivationThresholdBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ActivationThresholdBytes),
                "Document-range v3 byte limits must be positive and ordered.");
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
        if (MaximumLogicalRanges is < MaximumWorkers or > 1024 ||
            MaximumDocumentCount < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumLogicalRanges),
                "Logical-range and document-count limits must be bounded and positive.");
        }
        if (MaximumSpillBytes < CanonicalItemDigest.ItemDigestBytes * MaximumWorkers)
        {
            throw new ArgumentOutOfRangeException(nameof(MaximumSpillBytes));
        }
        if (ReadBufferBytes is < 4096 or > 1024 * 1024)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ReadBufferBytes),
                "The read buffer must be between 4 KiB and 1 MiB.");
        }
        if (MaximumRetainedFactsPerRange < 0 || MaximumRetainedDiagnosticsPerRange < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumRetainedFactsPerRange),
                "Retained evidence limits cannot be negative.");
        }
        if (MaximumWorkingSetBytes < 64L * 1024 * 1024)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumWorkingSetBytes),
                "The Working Set guard must be at least 64 MiB.");
        }
        if (LocalBatchTargetBytes is < 4096 or > 4 * 1024 * 1024 ||
            MaximumLocalBatchItems is < 1 or > 65_536)
        {
            throw new ArgumentOutOfRangeException(
                nameof(LocalBatchTargetBytes),
                "Local worker batches must use bounded byte and item limits.");
        }

        FactBatchLimits.Validate();
        return this;
    }

    public DocumentRangeV2Limits ToPlannerLimits(bool completionMeasurement = false)
    {
        if (completionMeasurement)
        {
            ValidateCompletionMeasurement();
        }
        else
        {
            Validate();
        }

        // The v2 planner DTO retains its frozen validation ceiling. V3 owns the
        // complete-session deadline and supplies the actual cancellation token.
        var plannerDeadline = TimeSpan.FromTicks(Math.Min(
            FileDeadline.Ticks,
            TimeSpan.FromSeconds(LockedDeadlineSeconds).Ticks));
        return new DocumentRangeV2Limits(
            WorkerCount,
            plannerDeadline,
            ActivationThresholdBytes,
            TargetRangeBytes,
            BoundarySearchRadiusBytes,
            SmallTailBytes,
            MaximumMergedRangeBytes,
            MaximumLogicalRanges,
            MaximumSourceBytes,
            MaximumDocumentCount,
            MaximumSpillBytes,
            ReadBufferBytes,
            MaximumRetainedFactsPerRange,
            MaximumWorkingSetBytes,
            FactBatchLimits);
    }
}

internal sealed record DocumentRangeV3ParseRequest(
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
    DocumentRangeV3Limits Limits,
    DocumentRangeV3Hooks? Hooks = null,
    bool CompletionMeasurement = false)
{
    public DocumentRangeV3ParseRequest Validate()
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
            throw new ArgumentException("Document-range v3 physical paths must be absolute.");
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
                "Document-range v3 admits only project-relative Unity Scene paths.");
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
        if (CompletionMeasurement)
        {
            Limits.ValidateCompletionMeasurement();
        }
        else
        {
            Limits.Validate();
        }
        if (ExpectedLength > Limits.MaximumSourceBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ExpectedLength),
                "The locked source exceeds the document-range v3 input limit.");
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
                "Document-range v3 spills must remain below output Library/ResDB.");
        }
        RealSampleArguments.AssertNoReparsePoint(outputRoot, spillPath);
        Directory.CreateDirectory(spillPath);
        RealSampleArguments.AssertNoReparsePoint(outputRoot, spillPath);
        return this;
    }

    public DocumentRangeV2ParseRequest ToIntegrityRequest()
    {
        return new DocumentRangeV2ParseRequest(
            SourcePath,
            MetaPath,
            LogicalPath,
            OutputProjectRoot,
            SpillRoot,
            SourceGuid,
            ExpectedLength,
            ExpectedSha256,
            ExpectedLastWriteTimeUtcTicks,
            ExpectedMetaLength,
            ExpectedMetaSha256,
            ExpectedMetaLastWriteTimeUtcTicks,
            Limits.ToPlannerLimits(CompletionMeasurement),
            new DocumentRangeV2Hooks(
                OnIntegrityBytesRead: Hooks?.OnIntegrityBytesRead));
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

internal sealed record DocumentRangeV3Hooks(
    Action<DocumentRangeV2Plan>? AfterPlanned = null,
    Action<int, IReadOnlyList<DocumentRangeV2PlannedRange>>? OnWorklistAssigned = null,
    Action<int, int>? OnWorkerStarted = null,
    Action<int>? OnWorkerCompleted = null,
    Action<DocumentRangeV2PlannedRange, long>? OnRangeBytesRead = null,
    Action<long>? OnIntegrityBytesRead = null,
    Action<DocumentRangeV2CoordinateBase>? OnIntegrityCoordinate = null,
    Action<int, DocumentRangeV2PlannedRange>? BeforeRangeParse = null,
    Func<int, DocumentRangeV2PlannedRange, Exception?>? CreateRangeFailure = null,
    Func<SessionResourceLedger, CancellationToken, Task>? BeforeCommitAsync = null);

internal sealed record DocumentRangeV3WorklistPlan(
    int WorkerIndex,
    IReadOnlyList<DocumentRangeV2PlannedRange> Ranges)
{
    public long AssignedBytes => Ranges.Sum(value => value.Length);
}

internal sealed record DocumentRangeV3WorkerReceipt(
    int WorkerIndex,
    int ManagedThreadId,
    IReadOnlyList<int> AssignedRangeIndices,
    long AssignedBytes,
    long StartedMilliseconds,
    long CompletedMilliseconds,
    long ParserBytesRead,
    int FactCount,
    int DiagnosticCount,
    int FactBatchCount,
    int DiagnosticBatchCount,
    long SpilledBytes,
    long PeerWaitMilliseconds,
    long SharedQueueWaitMilliseconds,
    string Status,
    string? FailureCode,
    SessionResourceReceipt Resources);

internal sealed record DocumentRangeV3RangeReceipt(
    int WorkerIndex,
    int RangeIndex,
    long StartByteOffset,
    long EndByteOffsetExclusive,
    int LocalDocumentCount,
    int GlobalDocumentStartOrdinal,
    int GlobalDocumentEndOrdinalExclusive,
    long GlobalPhysicalLineStart,
    long BytesConsumed,
    string Status,
    string? FailureCode,
    int FactCount,
    int DiagnosticCount,
    int FactBatchCount,
    int DiagnosticBatchCount,
    int MaximumFactBatchBytes,
    int MaximumDiagnosticBatchBytes,
    string? LocalFactEvidenceSha256,
    string? LocalDiagnosticSha256,
    long SpilledBytes,
    long StartedMilliseconds,
    long CompletedMilliseconds);

internal sealed record DocumentRangeV3TimingReceipt(
    long PlanningCompletedMilliseconds,
    long FirstWorkerStartMilliseconds,
    long LastWorkerCompletedMilliseconds,
    long IntegrityEofMilliseconds,
    long JoinCompletedMilliseconds,
    long ReductionCompletedMilliseconds,
    long FinalDrainMilliseconds,
    long ProbeBytesRead,
    long IntegrityBytesRead,
    long ParserBytesRead,
    int MaximumConcurrentWorkers,
    int MaximumConcurrentParsers,
    long FourWorkerOverlapMilliseconds,
    long FourParserOverlapMilliseconds,
    int DedicatedWorkerThreadCount,
    long PeerWaitMilliseconds,
    long SharedQueueWaitMilliseconds,
    long PeakManagedHeapBytes,
    IReadOnlyList<DocumentRangeV2CoordinateBase> CoordinateBases);

internal sealed record DocumentRangeV3ParseResult(
    bool Success,
    string Status,
    string? FailureCode,
    string? FailureMessage,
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
    IReadOnlyList<DocumentRangeV3SessionState> StateHistory,
    IReadOnlyList<DocumentRangeV3WorkerReceipt> WorkerReceipts,
    IReadOnlyList<DocumentRangeV3RangeReceipt> RangeReceipts,
    IReadOnlyList<NormalizedReferenceFact> RetainedFacts,
    IReadOnlyList<ReferenceDiagnostic> RetainedDiagnostics,
    DocumentRangeV3TimingReceipt Timing,
    SessionResourceReceipt Resources);

internal sealed class DocumentRangeV3Exception : Exception
{
    public DocumentRangeV3Exception(
        string code,
        string message,
        int? rangeIndex = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        Code = code;
        RangeIndex = rangeIndex;
    }

    public string Code { get; }

    public int? RangeIndex { get; }
}
