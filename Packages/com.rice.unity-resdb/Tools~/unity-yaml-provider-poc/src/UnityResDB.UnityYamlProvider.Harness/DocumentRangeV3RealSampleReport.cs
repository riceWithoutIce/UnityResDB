using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV3RealSampleReport(
    string Schema,
    string ContractIdentity,
    string ConfigurationIdentity,
    string SuiteRevision,
    string ExecutionKind,
    bool MaximumSceneExecuted,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset FinishedUtc,
    string BaseCommit,
    string SourceState,
    string SourceProjectName,
    string LogicalPath,
    int ManifestEntryCount,
    int EligibleSceneCount,
    string DatasetManifestSha256,
    string DatasetVerificationSha256,
    string ComparisonAddendumSha256,
    LockedFileDigest ExpectedSource,
    LockedFileDigest ExpectedMeta,
    string ExpectedMetaGuid,
    DocumentRangeV3Limits LockedLimits,
    bool MetaLockMatchedBefore,
    bool MetaGuidMatchedBefore,
    bool MetaSealRevalidatedBeforeCommit,
    long TotalAttemptElapsedMilliseconds,
    double ProcessCpuMilliseconds,
    long PeakWorkingSetBytes,
    string Status,
    string? FailureCode,
    string? FailureMessage,
    IReadOnlyList<string> GateFailures,
    DocumentRangeV3ParseResult? ParseResult,
    string Decision,
    string Scope);

internal static class DocumentRangeV3RealSampleReportWriter
{
    public static void Write(
        DocumentRangeV3RealSampleLayout layout,
        DocumentRangeV3RealSampleReport report)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(report);
        var fileStem = GetFileStem(report);
        var jsonPath = layout.AssertOwnedPath(Path.Combine(
            layout.ReportRunRoot,
            fileStem + ".json"));
        var markdownPath = layout.AssertOwnedPath(Path.Combine(
            layout.ReportRunRoot,
            fileStem + ".md"));
        RealSampleAdjudicationReportWriter.WriteNewFile(
            jsonPath,
            JsonSerializer.SerializeToUtf8Bytes(
                report,
                RealSampleAdjudicationReportWriter.JsonOptions));
        RealSampleAdjudicationReportWriter.WriteNewFile(
            markdownPath,
            new UTF8Encoding(false, true).GetBytes(BuildMarkdown(report)));
    }

    public static string GetJsonFileName(DocumentRangeV3RealSampleReport report)
    {
        return GetFileStem(report) + ".json";
    }

    private static string GetFileStem(DocumentRangeV3RealSampleReport report)
    {
        return report.ExecutionKind.Contains(
            "completion_measurement",
            StringComparison.Ordinal)
                ? "document-range-v3-completion-baseline"
                : "document-range-v3-real-sample";
    }

    private static string BuildMarkdown(DocumentRangeV3RealSampleReport report)
    {
        var result = report.ParseResult;
        var timing = result?.Timing;
        var completionMeasurement = report.ExecutionKind.Contains(
            "completion_measurement",
            StringComparison.Ordinal);
        var builder = new StringBuilder();
        builder.AppendLine(completionMeasurement
            ? "# Unity YAML Document-Range v3 Four-Parser Completion Baseline"
            : "# Unity YAML Isolated Document-Range v3 Real-Sample Adjudication");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Execution: `{report.ExecutionKind}`");
        builder.AppendLine($"- Maximum Scene executed: `{report.MaximumSceneExecuted}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Status: `{report.Status}`");
        builder.AppendLine($"- Failure: `{Escape(report.FailureCode ?? string.Empty)}`");
        builder.AppendLine($"- Failure detail: {Escape(report.FailureMessage ?? string.Empty)}");
        builder.AppendLine($"- Source: `{Escape(report.LogicalPath)}`");
        builder.AppendLine(
            $"- Eligible Scenes: `{report.EligibleSceneCount}/{report.ManifestEntryCount}`");
        builder.AppendLine($"- Workers: `{report.LockedLimits.WorkerCount}`");
        builder.AppendLine(
            $"- Target/search/tail/merged: `{FormatMiB(report.LockedLimits.TargetRangeBytes)}` / " +
            $"`{FormatMiB(report.LockedLimits.BoundarySearchRadiusBytes)}` / " +
            $"`{FormatMiB(report.LockedLimits.SmallTailBytes)}` / " +
            $"`{FormatMiB(report.LockedLimits.MaximumMergedRangeBytes)} MiB`");
        builder.AppendLine(
            $"- Shared deadline: `{report.LockedLimits.FileDeadline.TotalSeconds:F0} seconds`");
        builder.AppendLine(
            $"- Total attempt elapsed: `{report.TotalAttemptElapsedMilliseconds} ms`");
        builder.AppendLine(
            $"- Process CPU: `{report.ProcessCpuMilliseconds:F3} ms`");
        builder.AppendLine(
            $"- Peak Working Set: `{FormatMiB(report.PeakWorkingSetBytes)} MiB` / " +
            $"`{FormatMiB(report.LockedLimits.MaximumWorkingSetBytes)} MiB`");
        builder.AppendLine(
            $"- Documents/ranges: `{result?.DocumentCount ?? 0}/{result?.RangeCount ?? 0}`");
        builder.AppendLine(
            $"- Facts provisional/committed: " +
            $"`{result?.ProvisionalFactCount ?? 0}/{result?.CommittedFactCount ?? 0}`");
        builder.AppendLine($"- Diagnostics: `{result?.DiagnosticCount ?? 0}`");
        builder.AppendLine(
            $"- First worker start/integrity EOF: " +
            $"`{timing?.FirstWorkerStartMilliseconds ?? 0}/" +
            $"{timing?.IntegrityEofMilliseconds ?? 0} ms`");
        builder.AppendLine(
            $"- Concurrent workers/Parsers: " +
            $"`{timing?.MaximumConcurrentWorkers ?? 0}/" +
            $"{timing?.MaximumConcurrentParsers ?? 0}`");
        builder.AppendLine(
            $"- Dedicated worker threads: `{timing?.DedicatedWorkerThreadCount ?? 0}`");
        builder.AppendLine(
            $"- Four-worker/Parser overlap: " +
            $"`{timing?.FourWorkerOverlapMilliseconds ?? 0}/" +
            $"{timing?.FourParserOverlapMilliseconds ?? 0} ms`");
        builder.AppendLine(
            $"- Peer/shared-queue wait: " +
            $"`{timing?.PeerWaitMilliseconds ?? 0}/" +
            $"{timing?.SharedQueueWaitMilliseconds ?? 0} ms`");
        builder.AppendLine(
            $"- Probe/integrity/Parser bytes: " +
            $"`{timing?.ProbeBytesRead ?? 0}/" +
            $"{timing?.IntegrityBytesRead ?? 0}/" +
            $"{timing?.ParserBytesRead ?? 0}`");
        builder.AppendLine(
            $"- Spill: `{FormatMiB(result?.SpilledBytes ?? 0)} MiB` / " +
            $"`{FormatMiB(report.LockedLimits.MaximumSpillBytes)} MiB`");
        builder.AppendLine(
            $"- Resources: " +
            $"`{(result?.Resources.Balanced == true ? "balanced" : "not-balanced")}`");
        builder.AppendLine(
            $"- Meta stable before commit: `{report.MetaSealRevalidatedBeforeCommit}`");
        builder.AppendLine();
        builder.AppendLine(completionMeasurement
            ? "## Completion gates"
            : "## Acceptance gates");
        builder.AppendLine();
        if (report.GateFailures.Count == 0)
        {
            builder.AppendLine(completionMeasurement
                ? "All bounded measurement gates passed."
                : "All locked gates passed.");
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
        builder.AppendLine(
            $"- Dataset verification SHA-256: `{report.DatasetVerificationSha256}`");
        builder.AppendLine(
            $"- Comparison addendum SHA-256: `{report.ComparisonAddendumSha256}`");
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
