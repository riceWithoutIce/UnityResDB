using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4IntegrityReductionContractReport(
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
    IReadOnlyList<DocumentRangeV4IntegrityReductionReceipt> Receipts,
    string Scope);

internal static class DocumentRangeV4IntegrityReductionContractReportWriter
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
        DocumentRangeV4IntegrityReductionContractReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-v4-integrity-reduction-report.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-v4-integrity-reduction-report.md"),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
    }

    private static string BuildMarkdown(
        DocumentRangeV4IntegrityReductionContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Document-Range v4 Integrity and Reduction Report");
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
        builder.AppendLine("- Unity, representative source, or publication: `false`");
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
        builder.AppendLine("## Transaction receipts");
        builder.AppendLine();
        builder.AppendLine(
            "| Decision | Error | Ranges | Documents | Lines | Facts | Diagnostics | " +
            "Source reads | Amplification | Spill attempt/reserve/write/replay | Commit | Ownership |");
        builder.AppendLine(
            "| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- | " +
            "--- | ---: |");
        foreach (var receipt in report.Receipts)
        {
            builder.AppendLine(
                $"| `{Escape(receipt.Decision)}` | " +
                $"`{Escape(receipt.ErrorCode ?? string.Empty)}` | " +
                $"{receipt.FinalRangeCount} | " +
                $"{receipt.Integrity.DocumentCount} | " +
                $"{receipt.Integrity.PhysicalLineCount} | " +
                $"{receipt.ReducedFactCount} | " +
                $"{receipt.ReducedDiagnosticCount} | " +
                $"{receipt.ReadAccounting.TotalLogicalSourceReadBytes} | " +
                $"{receipt.ReadAccounting.LogicalSourceReadAmplification:F3} | " +
                $"{receipt.ReadAccounting.SpillAttemptedReservationBytes}/" +
                $"{receipt.ReadAccounting.SpillReservedBytes}/" +
                $"{receipt.ReadAccounting.SpillWriteLogicalBytes}/" +
                $"{receipt.ReadAccounting.SpillReplayLogicalBytes} | " +
                $"{receipt.CommittedFactCount} | " +
                $"{receipt.Admission.TerminalOwnership.TotalOutstanding +
                    receipt.ReductionResources.Outstanding} |");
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
