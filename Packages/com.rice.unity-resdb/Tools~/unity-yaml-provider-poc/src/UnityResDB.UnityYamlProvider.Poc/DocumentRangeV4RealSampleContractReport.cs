using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4RealSampleContractObservation(
    string Fixture,
    string Status,
    string Decision,
    string LogicalPath,
    bool MaximumSceneExecuted,
    int FinalRangeCount,
    int StartedParserCount,
    int MaximumConcurrentParserLanes,
    int CommittedFactCount,
    string? ErrorCode,
    bool TerminalOwnershipBalanced,
    int TotalOutstandingResources,
    bool SourceUnchanged,
    bool MetaUnchanged,
    int SpillFileCount,
    IReadOnlyList<string> GateFailures);

internal sealed record DocumentRangeV4RealSampleContractReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string ProfileId,
    int ProfileVersion,
    string ConfigurationHash,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset FinishedUtc,
    string BaseCommit,
    string SourceState,
    string Decision,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    IReadOnlyList<DocumentRangeV4RealSampleContractObservation> Attempts,
    string Scope);

internal static class DocumentRangeV4RealSampleContractReportWriter
{
    public static void Write(string reportRoot, DocumentRangeV4RealSampleContractReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        RealSampleAdjudicationReportWriter.WriteNewFile(
            Path.Combine(reportRoot, "document-range-v4-real-sample-contract.json"),
            JsonSerializer.SerializeToUtf8Bytes(
                report,
                RealSampleAdjudicationReportWriter.JsonOptions));
        RealSampleAdjudicationReportWriter.WriteNewFile(
            Path.Combine(reportRoot, "document-range-v4-real-sample-contract.md"),
            new UTF8Encoding(false, true).GetBytes(BuildMarkdown(report)));
    }

    private static string BuildMarkdown(DocumentRangeV4RealSampleContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Document-Range v4 Real-Sample Entry Contract");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine(
            $"- Profile: `{report.ProfileId}` v{report.ProfileVersion} " +
            $"(`{report.ConfigurationHash}`)");
        builder.AppendLine(
            $"- Fixtures: `{report.Fixtures.Count(value => value.Passed)}/" +
            $"{report.Fixtures.Count}`");
        builder.AppendLine("- Maximum Scene executed: `False`");
        builder.AppendLine();
        builder.AppendLine("## Fixtures");
        builder.AppendLine();
        foreach (var fixture in report.Fixtures)
        {
            builder.AppendLine(
                $"- `{fixture.Name}`: `{(fixture.Passed ? "passed" : "failed")}` " +
                $"({fixture.ElapsedMicroseconds} us)");
        }
        builder.AppendLine();
        builder.AppendLine("## Generated attempts");
        builder.AppendLine();
        foreach (var attempt in report.Attempts)
        {
            builder.AppendLine(
                $"- `{attempt.Fixture}`: status `{attempt.Status}`, ranges " +
                $"`{attempt.FinalRangeCount}`, Parsers `{attempt.StartedParserCount}`, " +
                $"committed Facts `{attempt.CommittedFactCount}`, resources " +
                $"`{(attempt.TerminalOwnershipBalanced ? "balanced" : "not-balanced")}`, " +
                $"spill files `{attempt.SpillFileCount}`");
        }
        builder.AppendLine();
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.Scope);
        return builder.ToString();
    }
}
