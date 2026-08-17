using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record LockedFileDigest(
    long Bytes,
    string Sha256,
    DateTimeOffset LastWriteUtc);

internal sealed record ParserSelectionManifestEntry(
    string LogicalPath,
    string Extension,
    string ResourceClass,
    string? MetaGuid,
    LockedFileDigest Source,
    LockedFileDigest Meta);

internal sealed record ParserSelectionManifest(
    string Schema,
    string RunId,
    string SourceProjectName,
    int MaximumSamples,
    IReadOnlyList<ParserSelectionManifestEntry> Entries,
    string StabilityState);

internal sealed record ParserSelectionVerification(
    string Schema,
    string RunId,
    string DatasetManifestSha256,
    int EntryCount,
    int VerifiedEntryCount,
    int MismatchCount,
    bool Passed);

internal sealed record ComparisonTargetRequest(
    string LogicalPath,
    string HistoricalGuid);

internal sealed record ComparisonSampleRequest(
    string LogicalPath,
    ReferenceRelation ExpectedRelation,
    long? ExpectedTargetFileId,
    long? HistoricalLine,
    long? HistoricalColumn);

internal sealed record ComparisonRequest(
    string Schema,
    string HistoricalReportVersion,
    string HistoricalReportSha256,
    int HistoricalUniqueSourceCount,
    ComparisonTargetRequest Target,
    IReadOnlyList<ComparisonSampleRequest> Samples);

internal sealed record LockedAssetPair(
    string LogicalPath,
    string MetaGuid,
    LockedFileDigest Source,
    LockedFileDigest Meta);

internal sealed record LockedComparisonSample(
    LockedAssetPair Pair,
    ReferenceRelation ExpectedRelation,
    long? ExpectedTargetFileId,
    long? HistoricalLine,
    long? HistoricalColumn);

internal sealed record ComparisonAddendum(
    string Schema,
    string RunId,
    DateTimeOffset CreatedUtc,
    string SourceProjectName,
    string ComparisonRequestSha256,
    string HistoricalReportVersion,
    string HistoricalReportSha256,
    int HistoricalUniqueSourceCount,
    LockedAssetPair Target,
    IReadOnlyList<LockedComparisonSample> Samples,
    string StabilityState,
    string Scope);

internal sealed record AdjudicationNamedCount(string Name, int Count);

internal sealed record AdjudicationEvidence(
    string TargetGuid,
    ReferenceRelation Relation,
    string FieldPath,
    long SourceLine,
    long SourceColumn,
    long? TargetFileId,
    int? SerializedType,
    SourceDocumentIdentity? SourceDocument);

internal sealed record AdjudicationFileResult(
    string LogicalPath,
    string SelectionSource,
    string ResourceClass,
    string ProcessingLane,
    string Status,
    string? FailureCode,
    string? FailureMessage,
    bool SourceLockMatched,
    bool MetaLockMatched,
    bool MetaGuidMatched,
    int Attempts,
    long ElapsedMilliseconds,
    long LockedInputBytes,
    long ReadHashBytes,
    double ReadHashAmplification,
    long PeakWorkingSetBytes,
    int OccurrenceCount,
    int ProvisionalFactCount,
    int CommittedFactCount,
    int DiagnosticCount,
    int BatchCount,
    IReadOnlyList<AdjudicationNamedCount> Relations,
    int EvidenceCount,
    int EvidenceOmittedCount,
    IReadOnlyList<AdjudicationEvidence> Evidence);

internal sealed record ComparisonAdjudication(
    string LogicalPath,
    string Status,
    ReferenceRelation ExpectedRelation,
    long? ExpectedTargetFileId,
    long? HistoricalLine,
    long? HistoricalColumn,
    int MatchingFactCount,
    IReadOnlyList<AdjudicationEvidence> MatchingEvidence,
    string? DifferenceCode);

internal sealed record RealSampleAdjudicationReport(
    string Schema,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset FinishedUtc,
    string BaseCommit,
    string SourceState,
    string SourceProjectName,
    string DatasetManifestSha256,
    string DatasetVerificationSha256,
    string ComparisonAddendumSha256,
    int ManifestEntryCount,
    int EligibleManifestEntryCount,
    int ComparisonSampleCount,
    int CandidateFileCount,
    int ProcessedFileCount,
    int SuccessfulFileCount,
    int FailedFileCount,
    int CommittedFactCount,
    int DiagnosticCount,
    long ElapsedMilliseconds,
    long PeakWorkingSetBytes,
    long PeakPrivateBytes,
    long MaximumWorkingSetBytes,
    int MaximumSourceBytes,
    int LargeSourceBytes,
    int PerFileTimeoutSeconds,
    int StageTimeoutSeconds,
    IReadOnlyList<AdjudicationNamedCount> Relations,
    IReadOnlyList<AdjudicationNamedCount> Failures,
    IReadOnlyList<AdjudicationFileResult> Files,
    IReadOnlyList<ComparisonAdjudication> Comparisons,
    string Decision,
    string Scope);

internal static class RealSampleAdjudicationReportWriter
{
    private const int MaximumInputJsonBytes = 4 * 1024 * 1024;

    public static JsonSerializerOptions JsonOptions { get; } = CreateJsonOptions();

    public static (ComparisonRequest Request, string Sha256) ReadComparisonRequest(string path)
    {
        return ReadJson<ComparisonRequest>(path);
    }

    public static (ParserSelectionManifest Manifest, string Sha256) ReadManifest(string path)
    {
        return ReadJson<ParserSelectionManifest>(path);
    }

    public static (ComparisonAddendum Addendum, string Sha256) ReadAddendum(string path)
    {
        return ReadJson<ComparisonAddendum>(path);
    }

    public static (ParserSelectionVerification Verification, string Sha256) ReadVerification(
        string path)
    {
        return ReadJson<ParserSelectionVerification>(path);
    }

    public static string WriteAddendum(
        RealSampleAdjudicationLayout layout,
        ComparisonAddendum addendum)
    {
        var path = layout.AssertOwnedPath(
            Path.Combine(layout.ReportRunRoot, "comparison-addendum.json"));
        var bytes = JsonSerializer.SerializeToUtf8Bytes(addendum, JsonOptions);
        WriteNewFile(path, bytes);
        return path;
    }

    public static void WriteReport(
        RealSampleAdjudicationLayout layout,
        RealSampleAdjudicationReport report)
    {
        var jsonPath = layout.AssertOwnedPath(
            Path.Combine(layout.ReportRunRoot, "real-sample-adjudication.json"));
        var markdownPath = layout.AssertOwnedPath(
            Path.Combine(layout.ReportRunRoot, "real-sample-adjudication.md"));
        WriteNewFile(jsonPath, JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        WriteNewFile(
            markdownPath,
            new UTF8Encoding(false, true).GetBytes(BuildMarkdown(report)));
    }

    public static string Sha256File(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            64 * 1024,
            FileOptions.SequentialScan);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static (T Value, string Sha256) ReadJson<T>(string path)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length < 2 || info.Length > MaximumInputJsonBytes)
        {
            throw new InvalidOperationException(
                $"JSON input is missing, empty, or exceeds {MaximumInputJsonBytes} bytes.");
        }

        var bytes = File.ReadAllBytes(path);
        var value = JsonSerializer.Deserialize<T>(bytes, JsonOptions) ??
            throw new InvalidOperationException("JSON input deserialized to null.");
        return (value, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());
    }

    internal static void WriteNewFile(string path, byte[] bytes)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private static string BuildMarkdown(RealSampleAdjudicationReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Provider Real-Sample Adjudication");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Dataset manifest SHA-256: `{report.DatasetManifestSha256}`");
        builder.AppendLine($"- Dataset verification SHA-256: `{report.DatasetVerificationSha256}`");
        builder.AppendLine($"- Comparison addendum SHA-256: `{report.ComparisonAddendumSha256}`");
        builder.AppendLine($"- Processed files: {report.ProcessedFileCount}/{report.CandidateFileCount}; successful: {report.SuccessfulFileCount}");
        builder.AppendLine($"- Facts: {report.CommittedFactCount}; diagnostics: {report.DiagnosticCount}");
        builder.AppendLine($"- Historical comparisons: {report.Comparisons.Count(value => value.Status == "match")}/{report.ComparisonSampleCount}");
        builder.AppendLine($"- Elapsed: {report.ElapsedMilliseconds} ms");
        builder.AppendLine($"- Peak Working Set: {FormatMiB(report.PeakWorkingSetBytes)} MiB / guard {FormatMiB(report.MaximumWorkingSetBytes)} MiB");
        builder.AppendLine($"- Maximum source size: {FormatMiB(report.MaximumSourceBytes)} MiB");
        builder.AppendLine($"- Large-source lane threshold: {FormatMiB(report.LargeSourceBytes)} MiB");
        builder.AppendLine();
        AppendCounts(
            builder,
            "Processing lanes",
            report.Files
                .GroupBy(value => value.ProcessingLane, StringComparer.Ordinal)
                .Select(value => new AdjudicationNamedCount(value.Key, value.Count()))
                .OrderBy(value => value.Name, StringComparer.Ordinal)
                .ToArray());
        AppendCounts(builder, "Relations", report.Relations);
        AppendCounts(builder, "Failure classes", report.Failures);
        AppendCounts(
            builder,
            "Comparison outcomes",
            report.Comparisons
                .GroupBy(value => value.Status, StringComparer.Ordinal)
                .Select(value => new AdjudicationNamedCount(value.Key, value.Count()))
                .OrderBy(value => value.Name, StringComparer.Ordinal)
                .ToArray());
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.Scope);
        return builder.ToString();
    }

    private static void AppendCounts(
        StringBuilder builder,
        string title,
        IReadOnlyList<AdjudicationNamedCount> counts)
    {
        builder.AppendLine($"## {title}");
        builder.AppendLine();
        builder.AppendLine("| Name | Count |");
        builder.AppendLine("|---|---:|");
        if (counts.Count == 0)
        {
            builder.AppendLine("| none | 0 |");
        }
        else
        {
            foreach (var count in counts)
            {
                builder.AppendLine($"| `{count.Name}` | {count.Count} |");
            }
        }
        builder.AppendLine();
    }

    private static string FormatMiB(long bytes)
    {
        return (bytes / 1024d / 1024d).ToString("F2", CultureInfo.InvariantCulture);
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }
}
