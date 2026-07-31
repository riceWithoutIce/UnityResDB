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
}
