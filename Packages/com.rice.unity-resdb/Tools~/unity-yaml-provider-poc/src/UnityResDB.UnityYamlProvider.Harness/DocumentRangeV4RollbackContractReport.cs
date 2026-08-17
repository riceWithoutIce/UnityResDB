using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4RollbackContractReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string CapabilityRegistryVersion,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    string Decision,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    IReadOnlyList<DocumentRangeV4CapacityAdmissionReceipt> Receipts,
    string Scope);

internal static class DocumentRangeV4RollbackContractReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower)
        }
    };

    public static void Write(
        string reportRoot,
        DocumentRangeV4RollbackContractReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-v4-rollback-report.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-v4-rollback-report.md"),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
    }

    private static string BuildMarkdown(DocumentRangeV4RollbackContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Document-Range v4 Rollback Report");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine(
            $"- Capability registry: `{report.CapabilityRegistryVersion}`");
        builder.AppendLine(
            $"- Fixtures: `{report.Fixtures.Count(value => value.Passed)}/" +
            $"{report.Fixtures.Count}`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine("- Unity, AssetDatabase, representative source, or publish: `false`");
        builder.AppendLine();
        builder.AppendLine("## Fixtures");
        builder.AppendLine();
        builder.AppendLine("| Fixture | Result | Elapsed us | Difference |");
        builder.AppendLine("| --- | --- | ---: | --- |");
        foreach (var fixture in report.Fixtures)
        {
            builder.AppendLine(
                $"| `{Escape(fixture.Name)}` | " +
                $"`{(fixture.Passed ? "pass" : "fail")}` | " +
                $"{fixture.ElapsedMicroseconds} | " +
                $"{Escape(fixture.Difference ?? string.Empty)} |");
        }
        builder.AppendLine();
        builder.AppendLine("## Lifecycle receipts");
        builder.AppendLine();
        builder.AppendLine(
            "| Decision | Primary | Secondary | Lifecycle | Rollback | " +
            "Commit | Terminal ownership |");
        builder.AppendLine("| --- | --- | ---: | --- | --- | --- | ---: |");
        foreach (var receipt in report.Receipts)
        {
            builder.AppendLine(
                $"| `{Escape(receipt.Decision)}` | " +
                $"`{Escape(receipt.PrimaryFailure?.Code ?? string.Empty)}` | " +
                $"{receipt.SecondaryFailures.Count} | " +
                $"`{Escape(string.Join(" -> ", receipt.StateHistory))}` | " +
                $"`{receipt.Rollback.Result}` | " +
                $"`{receipt.Commit.Disposition}` | " +
                $"{receipt.TerminalOwnership.TotalOutstanding} |");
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
}
