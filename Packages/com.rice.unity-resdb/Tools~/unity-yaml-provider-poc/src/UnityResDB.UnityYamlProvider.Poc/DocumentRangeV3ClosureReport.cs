using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV3ClosurePhaseTiming(
    long PlanningMilliseconds,
    long ParserMilliseconds,
    long JoinMilliseconds,
    long ReductionMilliseconds,
    long DrainMilliseconds,
    long IntegrityEofMilliseconds,
    double ProcessCpuMilliseconds);

internal sealed record DocumentRangeV3ClosureAttempt(
    int AttemptNumber,
    DocumentRangeV3ClosurePhaseTiming Phases,
    int RemainingSpillFileCount,
    bool SourceUnchanged,
    bool MetaUnchanged,
    IReadOnlyList<string> GateFailures,
    DocumentRangeV3ParseResult Result);

internal sealed record DocumentRangeV3ClosureReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string ConfigurationIdentity,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    bool MaximumSceneExecuted,
    int AttemptCount,
    int ExpectedRangeCount,
    IReadOnlyList<int> ExpectedWorklistRangeCounts,
    long GeneratedSourceBytes,
    string GeneratedSourceSha256,
    string GeneratedMetaSha256,
    DocumentRangeV3Limits Limits,
    string Decision,
    IReadOnlyList<string> CrossRunGateFailures,
    IReadOnlyList<DocumentRangeV3ClosureAttempt> Attempts,
    string Scope);

internal static class DocumentRangeV3ClosureReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = CreateOptions();

    public static void Write(string reportRoot, DocumentRangeV3ClosureReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-v3-four-worker-closure.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-v3-four-worker-closure.md"),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
    }

    private static string BuildMarkdown(DocumentRangeV3ClosureReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Document-Range v3 Four-Worker Closure Benchmark");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine($"- Configuration: `{report.ConfigurationIdentity}`");
        builder.AppendLine($"- Attempts: `{report.AttemptCount}`");
        builder.AppendLine($"- Expected ranges: `{report.ExpectedRangeCount}`");
        builder.AppendLine(
            $"- Expected worklists: `{string.Join('/', report.ExpectedWorklistRangeCounts)}`");
        builder.AppendLine(
            $"- Generated source: `{FormatMiB(report.GeneratedSourceBytes)} MiB`");
        builder.AppendLine(
            $"- Target range: `{FormatMiB(report.Limits.TargetRangeBytes)} MiB`");
        builder.AppendLine(
            $"- Deadline: `{report.Limits.FileDeadline.TotalSeconds:F0} seconds`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine("- Maximum-Scene adjudication executed: `false`");
        builder.AppendLine("- Fifth Parser executed: `false`");
        builder.AppendLine();
        builder.AppendLine("## Attempts");
        builder.AppendLine();
        builder.AppendLine("| Attempt | Status | Ranges | Worklists | Planning ms | Parser ms | Join ms | Reduction ms | Drain ms | CPU ms | Spill MiB | Peak WS MiB | Workers/Parsers | Wait peer/queue ms | Leases | Remaining spills | Gates |");
        builder.AppendLine("| ---: | --- | ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- | ---: | --- |");
        foreach (var attempt in report.Attempts)
        {
            var result = attempt.Result;
            var worklists = result.WorkerReceipts
                .OrderBy(value => value.WorkerIndex)
                .Select(value => value.AssignedRangeIndices.Count);
            builder.AppendLine(
                $"| {attempt.AttemptNumber} | `{result.Status}` | {result.RangeCount} | " +
                $"`{string.Join('/', worklists)}` | {attempt.Phases.PlanningMilliseconds} | " +
                $"{attempt.Phases.ParserMilliseconds} | {attempt.Phases.JoinMilliseconds} | " +
                $"{attempt.Phases.ReductionMilliseconds} | {attempt.Phases.DrainMilliseconds} | " +
                $"{attempt.Phases.ProcessCpuMilliseconds.ToString("F0", CultureInfo.InvariantCulture)} | " +
                $"{FormatMiB(result.SpilledBytes)} | {FormatMiB(result.PeakWorkingSetBytes)} | " +
                $"{result.Timing.MaximumConcurrentWorkers}/" +
                $"{result.Timing.MaximumConcurrentParsers} | " +
                $"{result.Timing.PeerWaitMilliseconds}/" +
                $"{result.Timing.SharedQueueWaitMilliseconds} | " +
                $"`{(result.Resources.Balanced ? "balanced" : "outstanding:" + result.Resources.Outstanding)}` | " +
                $"{attempt.RemainingSpillFileCount} | " +
                $"{Escape(string.Join(',', attempt.GateFailures))} |");
        }
        builder.AppendLine();
        builder.AppendLine("## Cross-run gates");
        builder.AppendLine();
        if (report.CrossRunGateFailures.Count == 0)
        {
            builder.AppendLine("All cross-run gates passed.");
        }
        else
        {
            foreach (var failure in report.CrossRunGateFailures)
            {
                builder.AppendLine($"- `{Escape(failure)}`");
            }
        }
        builder.AppendLine();
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.Scope);
        return builder.ToString();
    }

    private static string FormatMiB(long bytes)
    {
        return (bytes / 1024d / 1024d).ToString("F2", CultureInfo.InvariantCulture);
    }

    private static string Escape(string value)
    {
        return value.Replace("|", "\\|", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = true
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }
}
