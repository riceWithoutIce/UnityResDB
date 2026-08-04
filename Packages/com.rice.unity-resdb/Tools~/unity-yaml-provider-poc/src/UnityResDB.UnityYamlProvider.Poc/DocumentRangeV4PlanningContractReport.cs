using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4PlanningContractReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string CapabilityRegistryVersion,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    int ProbeBufferBytes,
    int MaximumProbeOverheadBytes,
    string Decision,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    IReadOnlyList<DocumentRangeV4PlanningReceipt> Receipts,
    string Scope);

internal static class DocumentRangeV4PlanningContractReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true
    };

    public static void Write(
        string reportRoot,
        DocumentRangeV4PlanningContractReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-v4-planning-report.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-v4-planning-report.md"),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
    }

    private static string BuildMarkdown(DocumentRangeV4PlanningContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Document-Range v4 Automatic Planning Report");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine(
            $"- Capability registry: `{report.CapabilityRegistryVersion}`");
        builder.AppendLine($"- Probe buffer: `{report.ProbeBufferBytes}` bytes");
        builder.AppendLine(
            $"- Maximum fixed probe overhead: `{report.MaximumProbeOverheadBytes}` bytes");
        builder.AppendLine(
            $"- Fixtures: `{report.Fixtures.Count(value => value.Passed)}/" +
            $"{report.Fixtures.Count}`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine("- Worker, Parser, source copy, YAML fragment, or fallback: `false`");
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
        builder.AppendLine("## Planning receipts");
        builder.AppendLine();
        builder.AppendLine(
            "| Decision | Error | Source/target bytes | Estimate/final | " +
            "Workers/Parsers | Probe logical/unique/max | Plan identity |");
        builder.AppendLine("| --- | --- | ---: | ---: | ---: | ---: | --- |");
        foreach (var receipt in report.Receipts)
        {
            builder.AppendLine(
                $"| `{Escape(receipt.Decision)}` | " +
                $"`{Escape(receipt.ErrorCode ?? string.Empty)}` | " +
                $"{receipt.SourceLength}/{receipt.TargetRangeBytes} | " +
                $"{receipt.PlanningRangeEstimate}/{receipt.FinalRangeCount} | " +
                $"{receipt.WorkerCount}/{receipt.ParserCount} | " +
                $"{receipt.LogicalProbeBytes}/{receipt.UniqueProbeBytes}/" +
                $"{receipt.MaximumSingleProbeBytes} | " +
                $"`{Escape(receipt.PlanIdentity ?? string.Empty)}` |");
        }
        builder.AppendLine();
        builder.AppendLine("## Final ranges");
        builder.AppendLine();
        builder.AppendLine(
            "| Receipt | Range | Byte interval | Bytes | Directive owner | " +
            "Known document starts |");
        builder.AppendLine("| ---: | ---: | --- | ---: | --- | ---: |");
        for (var receiptIndex = 0; receiptIndex < report.Receipts.Count; receiptIndex++)
        {
            foreach (var range in report.Receipts[receiptIndex].Ranges)
            {
                builder.AppendLine(
                    $"| {receiptIndex} | {range.RangeIndex} | " +
                    $"`[{range.StartByteOffset}, {range.EndByteOffsetExclusive})` | " +
                    $"{range.Length} | `{Lower(range.OwnsDirectiveEnvelope)}` | " +
                    $"{range.KnownDocumentStartByteOffsets.Count} |");
            }
        }
        builder.AppendLine();
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.Scope);
        return builder.ToString();
    }

    private static string Lower(bool value)
    {
        return value ? "true" : "false";
    }

    private static string Escape(string value)
    {
        return value.Replace("|", "\\|", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);
    }
}
