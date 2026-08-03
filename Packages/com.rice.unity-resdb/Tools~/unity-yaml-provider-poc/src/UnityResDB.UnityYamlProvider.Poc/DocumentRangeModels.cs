using System.Diagnostics;

namespace Rice.UnityResDB.UnityYamlProvider;

internal enum ParallelParseSessionState
{
    Created,
    BoundaryIndexed,
    Running,
    Draining,
    Completed,
    Failed,
    Cancelled,
    Disposed
}

internal sealed record UnityYamlDocumentBoundary(
    int Ordinal,
    long StartByteOffset,
    long EndByteOffsetExclusive,
    long StartPhysicalLine,
    long ClassId,
    long Anchor,
    bool Stripped)
{
    public long Length => checked(EndByteOffsetExclusive - StartByteOffset);
}

internal sealed record UnityYamlBoundaryIndex(
    long SourceLength,
    string Sha256,
    int BomBytes,
    long PreambleEndByteOffset,
    IReadOnlyList<UnityYamlDocumentBoundary> Documents);

internal sealed record UnityYamlDocumentRange(
    int RangeIndex,
    long StartByteOffset,
    long EndByteOffsetExclusive,
    int FirstDocumentOrdinal,
    int DocumentCount,
    long FirstDocumentPhysicalLine,
    bool RequiresDirectivePrefix)
{
    public long Length => checked(EndByteOffsetExclusive - StartByteOffset);

    public int LastDocumentOrdinal => checked(FirstDocumentOrdinal + DocumentCount - 1);
}

internal sealed record DocumentRangeParallelismLimits(
    int LaneCount,
    TimeSpan FileDeadline,
    long MaximumSourceBytes,
    int MaximumDocumentCount,
    long MaximumBoundaryIndexBytes,
    long MaximumSpillBytes,
    int ReadBufferBytes,
    int MaximumRetainedFacts,
    long MaximumWorkingSetBytes,
    int MaximumDominantDocumentPercent,
    FactBatchLimits FactBatchLimits)
{
    public const int MaximumLaneCount = 4;
    public const int BoundaryIndexBytesPerDocument = 64;

    public DocumentRangeParallelismLimits Validate()
    {
        if (LaneCount is not (1 or 2 or 4))
        {
            throw new ArgumentOutOfRangeException(
                nameof(LaneCount),
                "Document-range lane count must be exactly 1, 2, or 4.");
        }
        if (FileDeadline <= TimeSpan.Zero || FileDeadline > TimeSpan.FromSeconds(120))
        {
            throw new ArgumentOutOfRangeException(
                nameof(FileDeadline),
                "The document-range POC deadline must be positive and at most 120 seconds.");
        }
        if (MaximumSourceBytes < 1 || MaximumDocumentCount < 1 ||
            MaximumBoundaryIndexBytes < BoundaryIndexBytesPerDocument ||
            MaximumSpillBytes < CanonicalItemDigest.ItemDigestBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumSourceBytes),
                "Source, document, and boundary-index limits must be positive.");
        }
        if (ReadBufferBytes is < 4096 or > 1024 * 1024)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ReadBufferBytes),
                "The read buffer must be between 4 KiB and 1 MiB.");
        }
        if (MaximumRetainedFacts < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaximumRetainedFacts));
        }
        if (MaximumWorkingSetBytes < 64L * 1024 * 1024)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumWorkingSetBytes),
                "The Working Set guard must be at least 64 MiB.");
        }
        if (MaximumDominantDocumentPercent is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumDominantDocumentPercent));
        }

        FactBatchLimits.Validate();
        return this;
    }
}

internal sealed record DocumentRangeParseRequest(
    string SourcePath,
    string LogicalPath,
    string OutputProjectRoot,
    string SpillRoot,
    string SourceGuid,
    long ExpectedLength,
    string ExpectedSha256,
    long ExpectedLastWriteTimeUtcTicks,
    DocumentRangeParallelismLimits Limits,
    DocumentRangePocHooks? Hooks = null)
{
    public DocumentRangeParseRequest Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(SourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(LogicalPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(OutputProjectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(SpillRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(SourceGuid);
        if (!Path.IsPathFullyQualified(SourcePath))
        {
            throw new ArgumentException("The document-range source path must be absolute.");
        }
        if (!Path.IsPathFullyQualified(OutputProjectRoot) ||
            !Path.IsPathFullyQualified(SpillRoot))
        {
            throw new ArgumentException(
                "The output project and spill root must use absolute paths.");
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
                "Document-range spills must remain below output Library/ResDB.");
        }
        RealSampleArguments.AssertNoReparsePoint(outputRoot, spillPath);
        Directory.CreateDirectory(spillPath);
        RealSampleArguments.AssertNoReparsePoint(outputRoot, spillPath);
        if (Path.IsPathFullyQualified(LogicalPath))
        {
            throw new ArgumentException("The document-range logical path must be project-relative.");
        }
        if (!string.Equals(Path.GetExtension(LogicalPath), ".unity", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Document-range parallelism v1 admits only Unity Scenes.");
        }
        if (ExpectedLength < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(ExpectedLength));
        }
        if (ExpectedSha256.Length != 64 || ExpectedSha256.Any(value => !Uri.IsHexDigit(value)))
        {
            throw new ArgumentException(
                "ExpectedSha256 must contain exactly 64 hexadecimal characters.");
        }
        if (ExpectedLastWriteTimeUtcTicks < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ExpectedLastWriteTimeUtcTicks));
        }

        _ = UnityGuid.NormalizeNonZero(SourceGuid, nameof(SourceGuid));
        Limits.Validate();
        if (ExpectedLength > Limits.MaximumSourceBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ExpectedLength),
                "The locked source exceeds the document-range POC input limit.");
        }
        return this;
    }
}

internal sealed record DocumentRangePocHooks(
    Action<UnityYamlBoundaryIndex>? AfterBoundaryIndexed = null,
    Func<UnityYamlDocumentRange, Exception?>? CreateRangeFailure = null,
    Action<UnityYamlDocumentRange, long>? OnRangeBytesRead = null,
    Func<SessionResourceLedger, CancellationToken, Task>? BeforeCommitAsync = null);

internal sealed record DocumentRangeReceipt(
    int RangeIndex,
    long StartByteOffset,
    long EndByteOffsetExclusive,
    int FirstDocumentOrdinal,
    int LastDocumentOrdinal,
    long BytesConsumed,
    string Status,
    string? FailureCode,
    int FactCount,
    int DiagnosticCount,
    string? FactEvidenceSha256,
    string? DiagnosticSha256);

internal sealed record SessionResourceCount(
    string Name,
    int Acquired,
    int Released)
{
    public bool Balanced => Acquired == Released;
}

internal sealed record SessionResourceReceipt(IReadOnlyList<SessionResourceCount> Resources)
{
    public bool Balanced => Resources.All(value => value.Balanced);

    public int Outstanding => Resources.Sum(value => value.Acquired - value.Released);
}

internal sealed record DocumentRangeParseResult(
    bool Success,
    string Status,
    string? FailureCode,
    string? FailureMessage,
    int? FailureDocumentOrdinal,
    long? FailureByteOffset,
    int LaneCount,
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
    IReadOnlyList<ParallelParseSessionState> StateHistory,
    IReadOnlyList<DocumentRangeReceipt> RangeReceipts,
    IReadOnlyList<NormalizedReferenceFact> RetainedFacts,
    SessionResourceReceipt Resources);

internal sealed class DocumentRangePocException : Exception
{
    public DocumentRangePocException(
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

internal sealed record UnityYamlCoordinateMap(int DocumentIndexOffset, long SourceLineOffset)
{
    public UnityYamlSyntaxEvent Transform(UnityYamlSyntaxEvent value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var documentIndex = value.DocumentIndex < 0
            ? value.DocumentIndex
            : checked(value.DocumentIndex + DocumentIndexOffset);
        var envelope = value.Envelope == null
            ? null
            : value.Envelope with
            {
                SourceLine = checked(value.Envelope.SourceLine + SourceLineOffset)
            };
        return value with
        {
            DocumentIndex = documentIndex,
            StartLine = checked(value.StartLine + SourceLineOffset),
            EndLine = checked(value.EndLine + SourceLineOffset),
            Envelope = envelope
        };
    }
}

internal static class DocumentRangeProcessMetrics
{
    public static long SampleWorkingSet()
    {
        using var process = Process.GetCurrentProcess();
        return process.WorkingSet64;
    }
}
