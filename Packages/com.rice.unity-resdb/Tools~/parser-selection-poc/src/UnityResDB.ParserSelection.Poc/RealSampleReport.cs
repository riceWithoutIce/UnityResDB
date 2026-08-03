using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.ParserSelection;

internal sealed record RealSampleFileDigest(
    long Bytes,
    string Sha256,
    DateTimeOffset LastWriteUtc);

internal sealed record RealSampleScreening(
    string Status,
    string? FailureCode,
    int? EventCount,
    int? DocumentCount,
    int? MaxScalarChars,
    int? GuidTokenCount,
    double? GuidTokensPerMiB);

internal sealed record RealSampleEntry(
    string LogicalPath,
    string Extension,
    string ResourceClass,
    string? MetaGuid,
    IReadOnlyList<string> SelectionReasons,
    RealSampleFileDigest Source,
    RealSampleFileDigest Meta,
    RealSampleScreening? Screening);

internal sealed record RealSampleClassDistribution(
    string ResourceClass,
    long SourceFileCount,
    long SourceBytes);

internal sealed record RealSampleNamedCount(
    string Name,
    int Count);

internal sealed record RealSampleManifest(
    string Schema,
    string RunId,
    DateTimeOffset CreatedUtc,
    string SourceProjectName,
    string LogicalRoot,
    int MaximumSamples,
    long MaximumYamlScanBytes,
    int ScreeningCandidatesPerYamlClass,
    long EnumeratedSourceFileCount,
    long PairedMetaFileCount,
    long MissingMetaFileCount,
    long EnumeratedSourceBytes,
    IReadOnlyList<RealSampleClassDistribution> ResourceClasses,
    IReadOnlyList<RealSampleEntry> Entries,
    string StabilityState,
    string Scope);

internal sealed record RealSampleReport(
    string Schema,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset FinishedUtc,
    string BaseCommit,
    string SourceState,
    string DatasetManifestSha256,
    int SelectedFileCount,
    long SelectedSourceBytes,
    long SelectedMetaBytes,
    int ScreeningPoolCount,
    int ScreeningPassedCount,
    int ScreeningFailedCount,
    int ScreeningSkippedCount,
    IReadOnlyList<RealSampleClassDistribution> SelectedResourceClasses,
    IReadOnlyList<RealSampleNamedCount> SelectionReasons,
    IReadOnlyList<RealSampleNamedCount> ScreeningFailures,
    string Decision,
    string Scope);

internal sealed record RealSampleVerificationMismatch(
    string LogicalPath,
    string Input,
    string Code);

internal sealed record RealSampleVerification(
    string Schema,
    string RunId,
    DateTimeOffset VerifiedUtc,
    string DatasetManifestSha256,
    int EntryCount,
    int VerifiedEntryCount,
    int MismatchCount,
    bool Passed,
    IReadOnlyList<RealSampleVerificationMismatch> Mismatches,
    string Scope);

internal sealed record RealSampleParserRun(
    int SampleOrdinal,
    string SampleId,
    string ResourceClass,
    long InputBytes,
    string Candidate,
    int MeasurementOrder,
    string WorkerStatus,
    int? ExitCode,
    long WallMicroseconds,
    long ExternalPeakWorkingSetBytes,
    long ExternalPeakPrivateBytes,
    ulong ExternalProcessReadBytes,
    ulong ExternalProcessWriteBytes,
    bool? ParserSuccess,
    string? FailureCode,
    long? ParserElapsedMicroseconds,
    long? CpuMicroseconds,
    long? ManagedAllocatedBytes,
    long? PeakManagedHeapBytes,
    long? PeakObservedLohBytes,
    int? Gen0Collections,
    int? Gen1Collections,
    int? Gen2Collections,
    long? RetainedScalarUtf16PayloadBytes,
    int? EventCount,
    int? DocumentCount,
    int? MaxDepth,
    int? MaxScalarChars,
    string? EventSha256);

internal sealed record RealSampleParserComparison(
    int SampleOrdinal,
    string SampleId,
    string ResourceClass,
    long InputBytes,
    string Result);

internal sealed record RealSampleParserComparisonReport(
    string Schema,
    string RunId,
    string AttemptId,
    DateTimeOffset StartedUtc,
    DateTimeOffset FinishedUtc,
    string BaseCommit,
    string SourceState,
    string DatasetManifestSha256,
    int YamlSampleCount,
    long YamlSampleBytes,
    int WorkerTimeoutSeconds,
    long WorkerPrivateMemorySafetyBytes,
    int ChallengerSuccessCount,
    int ComparableMatchCount,
    int BaselineBoundaryCount,
    int DifferenceCount,
    int StabilityFailureCount,
    int SharedSceneTimeoutCount,
    bool EvaluationCompleted,
    bool ProductionIntegrationApproved,
    string Decision,
    IReadOnlyList<RealSampleParserComparison> Comparisons,
    IReadOnlyList<RealSampleParserRun> Runs,
    string Scope);

internal static class RealSampleReportWriter
{
    private const string ManifestFileName = "real-sample-manifest.json";
    private const int MaximumManifestBytes = 4 * 1024 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public static string ManifestPath(RealSampleLayout layout)
    {
        return layout.AssertOwnedPath(Path.Combine(layout.ReportRunRoot, ManifestFileName));
    }

    public static string WriteManifest(RealSampleLayout layout, RealSampleManifest manifest)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(manifest, JsonOptions);
        WriteNewFile(ManifestPath(layout), bytes);
        return Sha256(bytes);
    }

    public static (RealSampleManifest Manifest, string Sha256) ReadManifest(
        RealSampleLayout layout,
        string manifestPath)
    {
        var expectedPath = ManifestPath(layout);
        var actualPath = layout.AssertOwnedPath(manifestPath);
        if (!string.Equals(expectedPath, actualPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Manifest must be the selected run manifest: {expectedPath}");
        }

        var manifestInfo = new FileInfo(actualPath);
        if (!manifestInfo.Exists || manifestInfo.Length > MaximumManifestBytes)
        {
            throw new InvalidOperationException(
                $"Real-sample manifest is missing or exceeds {MaximumManifestBytes} bytes.");
        }
        var bytes = File.ReadAllBytes(actualPath);
        var manifest = JsonSerializer.Deserialize<RealSampleManifest>(bytes, JsonOptions) ??
            throw new InvalidOperationException("Real-sample manifest deserialized to null.");
        return (manifest, Sha256(bytes));
    }

    public static void WriteReport(RealSampleLayout layout, RealSampleReport report)
    {
        var jsonPath = layout.AssertOwnedPath(Path.Combine(
            layout.ReportRunRoot,
            "real-sample-report.json"));
        var markdownPath = layout.AssertOwnedPath(Path.Combine(
            layout.ReportRunRoot,
            "real-sample-report.md"));
        WriteNewFile(jsonPath, JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        WriteNewFile(markdownPath, new UTF8Encoding(false, true).GetBytes(BuildMarkdown(report)));
    }

    public static void WriteVerification(
        RealSampleLayout layout,
        RealSampleVerification verification)
    {
        var jsonPath = layout.AssertOwnedPath(Path.Combine(
            layout.ReportRunRoot,
            "real-sample-verification.json"));
        var markdownPath = layout.AssertOwnedPath(Path.Combine(
            layout.ReportRunRoot,
            "real-sample-verification.md"));
        WriteNewFile(
            jsonPath,
            JsonSerializer.SerializeToUtf8Bytes(verification, JsonOptions));
        WriteNewFile(
            markdownPath,
            new UTF8Encoding(false, true).GetBytes(BuildVerificationMarkdown(verification)));
    }

    public static void WriteParserComparison(
        RealSampleLayout layout,
        string attemptRoot,
        RealSampleParserComparisonReport comparison)
    {
        var jsonPath = layout.AssertOwnedPath(Path.Combine(
            attemptRoot,
            "real-sample-parser-comparison.json"));
        var markdownPath = layout.AssertOwnedPath(Path.Combine(
            attemptRoot,
            "real-sample-parser-comparison.md"));
        WriteNewFile(
            jsonPath,
            JsonSerializer.SerializeToUtf8Bytes(comparison, JsonOptions));
        WriteNewFile(
            markdownPath,
            new UTF8Encoding(false, true).GetBytes(BuildParserComparisonMarkdown(comparison)));
    }

    private static string BuildMarkdown(RealSampleReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity ResDB Real-Sample Discovery");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine($"- Dataset manifest SHA-256: `{report.DatasetManifestSha256}`");
        builder.AppendLine($"- Selected: {report.SelectedFileCount} source/meta pairs / {FormatMiB(report.SelectedSourceBytes)} MiB source / {FormatMiB(report.SelectedMetaBytes)} MiB meta");
        builder.AppendLine($"- Screening: {report.ScreeningPassedCount} passed / {report.ScreeningFailedCount} failed / {report.ScreeningSkippedCount} skipped from {report.ScreeningPoolCount} candidates");
        builder.AppendLine("- Hash stability: captured, pending an independent full-manifest verification");
        builder.AppendLine();
        builder.AppendLine("This discovery locks a bounded read-only sample. It does not approve a whole-project build, production activation, Parser integration, or numeric acceptance budgets.");
        builder.AppendLine();
        AppendClassTable(builder, report.SelectedResourceClasses);
        AppendCountTable(builder, "Selection reasons", "Reason", report.SelectionReasons);
        AppendCountTable(builder, "Parser screening failures", "Failure", report.ScreeningFailures);
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.Scope);
        return builder.ToString();
    }

    private static string BuildParserComparisonMarkdown(RealSampleParserComparisonReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity ResDB Real-Sample Parser Comparison");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Attempt: `{report.AttemptId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine($"- Dataset manifest SHA-256: `{report.DatasetManifestSha256}`");
        builder.AppendLine($"- YAML sample: {report.YamlSampleCount} files / {FormatMiB(report.YamlSampleBytes)} MiB");
        builder.AppendLine($"- Worker boundary: {report.WorkerTimeoutSeconds} seconds / {FormatMiB(report.WorkerPrivateMemorySafetyBytes)} MiB private-memory safety limit");
        builder.AppendLine($"- Challenger success: {report.ChallengerSuccessCount}/{report.YamlSampleCount}");
        builder.AppendLine($"- Comparable exact matches: {report.ComparableMatchCount}");
        builder.AppendLine($"- Baseline boundary cases: {report.BaselineBoundaryCount}");
        builder.AppendLine($"- Differences: {report.DifferenceCount}");
        builder.AppendLine($"- Stability failures: {report.StabilityFailureCount}");
        builder.AppendLine($"- Shared scene timeout boundaries: {report.SharedSceneTimeoutCount}");
        builder.AppendLine($"- Evaluation completed: {(report.EvaluationCompleted ? "yes" : "no")}");
        builder.AppendLine("- Production integration approved: no");

        builder.AppendLine();
        builder.AppendLine("## Sample outcomes");
        builder.AppendLine();
        builder.AppendLine("| Sample | Class | Input MiB | Result |");
        builder.AppendLine("| --- | --- | ---: | --- |");
        foreach (var value in report.Comparisons)
        {
            builder.AppendLine(
                $"| `{Escape(value.SampleId)}` | {Escape(value.ResourceClass)} | {FormatMiB(value.InputBytes)} | `{Escape(value.Result)}` |");
        }

        builder.AppendLine();
        builder.AppendLine("## Worker telemetry");
        builder.AppendLine();
        builder.AppendLine("| Order | Sample | Candidate | Status | Parser result | Wall ms | Parser ms | Peak WS MiB | Peak private MiB | Allocated MiB | Retained Scalar MiB | GC 0/1/2 | Read MiB | Write MiB |");
        builder.AppendLine("| ---: | --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | --- | ---: | ---: |");
        foreach (var value in report.Runs.OrderBy(item => item.MeasurementOrder))
        {
            builder.AppendLine(
                $"| {value.MeasurementOrder} | `{Escape(value.SampleId)}` | `{Escape(value.Candidate)}` | `{Escape(value.WorkerStatus)}` | `{Escape(value.ParserSuccess == true ? "success" : value.FailureCode ?? "unavailable")}` | {FormatMilliseconds(value.WallMicroseconds)} | {FormatOptionalMilliseconds(value.ParserElapsedMicroseconds)} | {FormatMiB(value.ExternalPeakWorkingSetBytes)} | {FormatMiB(value.ExternalPeakPrivateBytes)} | {FormatOptionalMiB(value.ManagedAllocatedBytes)} | {FormatOptionalMiB(value.RetainedScalarUtf16PayloadBytes)} | {FormatOptionalGc(value)} | {FormatMiB(value.ExternalProcessReadBytes)} | {FormatMiB(value.ExternalProcessWriteBytes)} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.Scope);
        return builder.ToString();
    }

    private static string BuildVerificationMarkdown(RealSampleVerification verification)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity ResDB Real-Sample Verification");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{verification.RunId}`");
        builder.AppendLine($"- Dataset manifest SHA-256: `{verification.DatasetManifestSha256}`");
        builder.AppendLine($"- Result: `{(verification.Passed ? "pass" : "fail")}`");
        builder.AppendLine($"- Verified entries: {verification.VerifiedEntryCount}/{verification.EntryCount}");
        builder.AppendLine($"- Mismatches: {verification.MismatchCount}");
        builder.AppendLine();
        var mismatchCounts = verification.Mismatches
            .GroupBy(value => value.Input + ":" + value.Code, StringComparer.Ordinal)
            .Select(value => new RealSampleNamedCount(value.Key, value.Count()))
            .OrderBy(value => value.Name, StringComparer.Ordinal)
            .ToArray();
        AppendCountTable(builder, "Mismatch classes", "Class", mismatchCounts);
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(verification.Scope);
        return builder.ToString();
    }

    private static void AppendClassTable(
        StringBuilder builder,
        IReadOnlyList<RealSampleClassDistribution> values)
    {
        builder.AppendLine("## Selected resource classes");
        builder.AppendLine();
        builder.AppendLine("| Resource class | Files | Source MiB |");
        builder.AppendLine("| --- | ---: | ---: |");
        foreach (var value in values)
        {
            builder.AppendLine(
                $"| `{Escape(value.ResourceClass)}` | {value.SourceFileCount} | {FormatMiB(value.SourceBytes)} |");
        }
        builder.AppendLine();
    }

    private static void AppendCountTable(
        StringBuilder builder,
        string heading,
        string nameHeading,
        IReadOnlyList<RealSampleNamedCount> values)
    {
        builder.AppendLine($"## {heading}");
        builder.AppendLine();
        if (values.Count == 0)
        {
            builder.AppendLine("None.");
            builder.AppendLine();
            return;
        }
        builder.AppendLine($"| {nameHeading} | Count |");
        builder.AppendLine("| --- | ---: |");
        foreach (var value in values)
        {
            builder.AppendLine($"| `{Escape(value.Name)}` | {value.Count} |");
        }
        builder.AppendLine();
    }

    private static string Sha256(byte[] bytes)
    {
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    private static void WriteNewFile(string path, byte[] bytes)
    {
        using var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private static string Escape(string value)
    {
        return value.Replace("|", "\\|", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);
    }

    private static string FormatMiB(long bytes)
    {
        return (bytes / 1024d / 1024d).ToString("F2", CultureInfo.InvariantCulture);
    }

    private static string FormatMiB(ulong bytes)
    {
        return (bytes / 1024d / 1024d).ToString("F2", CultureInfo.InvariantCulture);
    }

    private static string FormatOptionalMiB(long? bytes)
    {
        return bytes.HasValue ? FormatMiB(bytes.Value) : "n/a";
    }

    private static string FormatMilliseconds(long microseconds)
    {
        return (microseconds / 1000d).ToString("F3", CultureInfo.InvariantCulture);
    }

    private static string FormatOptionalMilliseconds(long? microseconds)
    {
        return microseconds.HasValue ? FormatMilliseconds(microseconds.Value) : "n/a";
    }

    private static string FormatOptionalGc(RealSampleParserRun value)
    {
        return value.Gen0Collections.HasValue &&
            value.Gen1Collections.HasValue &&
            value.Gen2Collections.HasValue
            ? $"{value.Gen0Collections}/{value.Gen1Collections}/{value.Gen2Collections}"
            : "n/a";
    }
}
