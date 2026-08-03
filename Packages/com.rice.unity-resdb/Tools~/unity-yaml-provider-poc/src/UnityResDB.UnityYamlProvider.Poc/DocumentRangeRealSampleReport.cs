using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeRealSampleReport(
    string Schema,
    string ContractIdentity,
    string ConfigurationIdentity,
    string SuiteRevision,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset FinishedUtc,
    string BaseCommit,
    string SourceState,
    string SourceProjectName,
    string LogicalPath,
    string DatasetManifestSha256,
    string DatasetVerificationSha256,
    string ComparisonAddendumSha256,
    LockedFileDigest ExpectedSource,
    LockedFileDigest ExpectedMeta,
    string ExpectedMetaGuid,
    int LaneCount,
    int SharedDeadlineSeconds,
    long MaximumWorkingSetBytes,
    int MaximumDocumentCount,
    long MaximumBoundaryIndexBytes,
    long MaximumSpillBytes,
    int MaximumDominantDocumentPercent,
    bool MetaLockMatchedBefore,
    bool MetaGuidMatchedBefore,
    bool MetaSealRevalidatedBeforeCommit,
    long TotalAttemptElapsedMilliseconds,
    long PeakWorkingSetBytes,
    string Status,
    string? FailureCode,
    string? FailureMessage,
    IReadOnlyList<string> GateFailures,
    DocumentRangeParseResult? ParseResult,
    string Decision,
    string Scope);

internal static class DocumentRangeRealSampleReportWriter
{
    public static void Write(
        DocumentRangeRealSampleLayout layout,
        DocumentRangeRealSampleReport report)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(report);
        var jsonPath = layout.AssertOwnedPath(
            Path.Combine(layout.ReportRunRoot, "document-range-real-sample.json"));
        var markdownPath = layout.AssertOwnedPath(
            Path.Combine(layout.ReportRunRoot, "document-range-real-sample.md"));
        RealSampleAdjudicationReportWriter.WriteNewFile(
            jsonPath,
            JsonSerializer.SerializeToUtf8Bytes(
                report,
                RealSampleAdjudicationReportWriter.JsonOptions));
        RealSampleAdjudicationReportWriter.WriteNewFile(
            markdownPath,
            new UTF8Encoding(false, true).GetBytes(BuildMarkdown(report)));
    }

    private static string BuildMarkdown(DocumentRangeRealSampleReport report)
    {
        var result = report.ParseResult;
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Document-Range Real-Sample Adjudication");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Status: `{report.Status}`");
        builder.AppendLine($"- Failure: `{Escape(report.FailureCode ?? string.Empty)}`");
        builder.AppendLine($"- Source: `{Escape(report.LogicalPath)}`");
        builder.AppendLine($"- Lanes: `{report.LaneCount}`");
        builder.AppendLine($"- Shared deadline: `{report.SharedDeadlineSeconds} seconds`");
        builder.AppendLine($"- Total attempt elapsed: `{report.TotalAttemptElapsedMilliseconds} ms`");
        builder.AppendLine(
            $"- Peak Working Set: `{FormatMiB(report.PeakWorkingSetBytes)} MiB` / " +
            $"`{FormatMiB(report.MaximumWorkingSetBytes)} MiB`");
        builder.AppendLine($"- Documents/ranges: `{result?.DocumentCount ?? 0}/{result?.RangeCount ?? 0}`");
        builder.AppendLine(
            $"- Facts provisional/committed: " +
            $"`{result?.ProvisionalFactCount ?? 0}/{result?.CommittedFactCount ?? 0}`");
        builder.AppendLine($"- Diagnostics: `{result?.DiagnosticCount ?? 0}`");
        builder.AppendLine(
            $"- Spill: `{FormatMiB(result?.SpilledBytes ?? 0)} MiB` / " +
            $"`{FormatMiB(report.MaximumSpillBytes)} MiB`");
        builder.AppendLine(
            $"- Resources: `{(result?.Resources.Balanced == true ? "balanced" : "not-balanced")}`");
        builder.AppendLine($"- Meta stable: `{report.MetaSealRevalidatedBeforeCommit}`");
        builder.AppendLine();
        builder.AppendLine("## Acceptance gates");
        builder.AppendLine();
        if (report.GateFailures.Count == 0)
        {
            builder.AppendLine("All locked gates passed.");
        }
        else
        {
            foreach (var failure in report.GateFailures)
            {
                builder.AppendLine($"- `{Escape(failure)}`");
            }
        }
        builder.AppendLine();
        builder.AppendLine("## Input evidence");
        builder.AppendLine();
        builder.AppendLine($"- Dataset manifest SHA-256: `{report.DatasetManifestSha256}`");
        builder.AppendLine($"- Dataset verification SHA-256: `{report.DatasetVerificationSha256}`");
        builder.AppendLine($"- Comparison addendum SHA-256: `{report.ComparisonAddendumSha256}`");
        builder.AppendLine();
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.Scope);
        return builder.ToString();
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
