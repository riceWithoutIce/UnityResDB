using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV3AttemptObservation(
    string Fixture,
    int WorkerCount,
    string Status,
    string? FailureCode,
    string? FailureMessage,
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
    bool ResourcesBalanced,
    int OutstandingResources,
    IReadOnlyList<DocumentRangeV3SessionState> StateHistory,
    IReadOnlyList<DocumentRangeV3WorkerReceipt> Workers,
    IReadOnlyList<DocumentRangeV3RangeReceipt> Ranges,
    DocumentRangeV3TimingReceipt Timing,
    SessionResourceReceipt Resources);

internal sealed record DocumentRangeV3ContractReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string ConfigurationIdentity,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    DocumentRangeV3Limits LockedLimits,
    IReadOnlyList<int> WorkerMatrix,
    string Decision,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    IReadOnlyList<DocumentRangeV3AttemptObservation> Attempts,
    string Scope);

internal static class DocumentRangeV3ContractReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = CreateOptions();

    public static void Write(string reportRoot, DocumentRangeV3ContractReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-v3-report.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-v3-report.md"),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
    }

    private static string BuildMarkdown(DocumentRangeV3ContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Isolated Document-Range v3 Contract Report");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine($"- Configuration: `{report.ConfigurationIdentity}`");
        builder.AppendLine(
            $"- Fixtures: `{report.Fixtures.Count(value => value.Passed)}/{report.Fixtures.Count}`");
        builder.AppendLine($"- Worker matrix: `{string.Join('/', report.WorkerMatrix)}`");
        builder.AppendLine(
            $"- Locked target range: `{FormatMiB(report.LockedLimits.TargetRangeBytes)} MiB`");
        builder.AppendLine(
            $"- Locked local batch target: " +
            $"`{FormatKiB(report.LockedLimits.LocalBatchTargetBytes)} KiB`");
        builder.AppendLine(
            $"- Locked deadline: `{report.LockedLimits.FileDeadline.TotalSeconds:F0} seconds`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine("- Production integration approved: `false`");
        builder.AppendLine("- Maximum-Scene adjudication executed: `false`");
        builder.AppendLine();
        builder.AppendLine("## Fixtures");
        builder.AppendLine();
        builder.AppendLine("| Fixture | Result | Elapsed us | Difference |");
        builder.AppendLine("| --- | --- | ---: | --- |");
        foreach (var fixture in report.Fixtures)
        {
            builder.AppendLine(
                $"| `{Escape(fixture.Name)}` | `{(fixture.Passed ? "pass" : "fail")}` | " +
                $"{fixture.ElapsedMicroseconds} | {Escape(fixture.Difference ?? string.Empty)} |");
        }
        builder.AppendLine();
        builder.AppendLine("## Attempts");
        builder.AppendLine();
        builder.AppendLine("| Fixture | Workers | Status | Failure | Docs/ranges | Facts provisional/committed | Diagnostics | Elapsed ms | Workers/parsers/threads | Worker/parser overlap ms | Wait peer/queue ms | Integrity EOF ms | Leases |");
        builder.AppendLine("| --- | ---: | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |");
        foreach (var attempt in report.Attempts)
        {
            builder.AppendLine(
                $"| `{Escape(attempt.Fixture)}` | {attempt.WorkerCount} | " +
                $"`{attempt.Status}` | `{Escape(attempt.FailureCode ?? string.Empty)}` | " +
                $"{attempt.DocumentCount}/{attempt.RangeCount} | " +
                $"{attempt.ProvisionalFactCount}/{attempt.CommittedFactCount} | " +
                $"{attempt.DiagnosticCount} | {attempt.ElapsedMilliseconds} | " +
                $"{attempt.Timing.MaximumConcurrentWorkers}/" +
                $"{attempt.Timing.MaximumConcurrentParsers}/" +
                $"{attempt.Timing.DedicatedWorkerThreadCount} | " +
                $"{attempt.Timing.FourWorkerOverlapMilliseconds}/" +
                $"{attempt.Timing.FourParserOverlapMilliseconds} | " +
                $"{attempt.Timing.PeerWaitMilliseconds}/" +
                $"{attempt.Timing.SharedQueueWaitMilliseconds} | " +
                $"{attempt.Timing.IntegrityEofMilliseconds} | " +
                $"`{(attempt.ResourcesBalanced ? "balanced" : "outstanding:" + attempt.OutstandingResources)}` |");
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

    private static string FormatKiB(long bytes)
    {
        return (bytes / 1024d).ToString("F0", CultureInfo.InvariantCulture);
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
