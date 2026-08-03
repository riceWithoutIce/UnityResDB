using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV3RealSampleContractObservation(
    string Fixture,
    string Status,
    string Decision,
    string LogicalPath,
    bool MaximumSceneExecuted,
    int DocumentCount,
    int RangeCount,
    int ProvisionalFactCount,
    int CommittedFactCount,
    int WorkerReceiptCount,
    int DedicatedWorkerThreadCount,
    int MaximumConcurrentWorkers,
    int MaximumConcurrentParsers,
    long PeerWaitMilliseconds,
    long SharedQueueWaitMilliseconds,
    bool ResourcesBalanced,
    int OutstandingResources,
    bool SourceUnchanged,
    bool MetaUnchanged,
    int RemainingSpillFileCount,
    IReadOnlyList<string> GateFailures);

internal sealed record DocumentRangeV3RealSampleContractReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    string Decision,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    IReadOnlyList<DocumentRangeV3RealSampleContractObservation> Attempts,
    string Scope);

internal static class DocumentRangeV3RealSampleContractReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = CreateOptions();

    public static void Write(
        string reportRoot,
        DocumentRangeV3RealSampleContractReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-v3-real-sample-contract.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-v3-real-sample-contract.md"),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
    }

    private static string BuildMarkdown(DocumentRangeV3RealSampleContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Isolated Document-Range v3 Real-Sample Entry Contract");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine(
            $"- Fixtures: `{report.Fixtures.Count(value => value.Passed)}/" +
            $"{report.Fixtures.Count}`");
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
        builder.AppendLine("## Synthetic attempts");
        builder.AppendLine();
        builder.AppendLine("| Fixture | Status | Decision | Docs/ranges | Facts provisional/committed | Workers/threads | Concurrent workers/Parsers | Peer/queue wait ms | Resources | Source/meta unchanged | Spill files | Gates |");
        builder.AppendLine("| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | --- | --- | ---: | --- |");
        foreach (var attempt in report.Attempts)
        {
            builder.AppendLine(
                $"| `{Escape(attempt.Fixture)}` | `{attempt.Status}` | " +
                $"`{Escape(attempt.Decision)}` | {attempt.DocumentCount}/{attempt.RangeCount} | " +
                $"{attempt.ProvisionalFactCount}/{attempt.CommittedFactCount} | " +
                $"{attempt.WorkerReceiptCount}/{attempt.DedicatedWorkerThreadCount} | " +
                $"{attempt.MaximumConcurrentWorkers}/{attempt.MaximumConcurrentParsers} | " +
                $"{attempt.PeerWaitMilliseconds}/{attempt.SharedQueueWaitMilliseconds} | " +
                $"`{(attempt.ResourcesBalanced ? "balanced" : "outstanding:" + attempt.OutstandingResources)}` | " +
                $"{attempt.SourceUnchanged}/{attempt.MetaUnchanged} | " +
                $"{attempt.RemainingSpillFileCount} | " +
                $"{Escape(string.Join(',', attempt.GateFailures))} |");
        }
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
