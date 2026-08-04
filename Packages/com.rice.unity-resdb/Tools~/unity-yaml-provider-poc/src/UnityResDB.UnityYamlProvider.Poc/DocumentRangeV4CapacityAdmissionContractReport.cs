using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4CapacityAdmissionContractReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string CapabilityRegistryVersion,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    int StructuralLaneLimit,
    int WorkerBufferMaximumBytes,
    int IntegrityBufferMaximumBytes,
    string Decision,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    IReadOnlyList<DocumentRangeV4CapacityAdmissionReceipt> Receipts,
    string Scope);

internal static class DocumentRangeV4CapacityAdmissionContractReportWriter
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
        DocumentRangeV4CapacityAdmissionContractReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-v4-capacity-admission-report.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-v4-capacity-admission-report.md"),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
    }

    private static string BuildMarkdown(
        DocumentRangeV4CapacityAdmissionContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Document-Range v4 Capacity Admission Report");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine(
            $"- Capability registry: `{report.CapabilityRegistryVersion}`");
        builder.AppendLine($"- Structural lane limit: `{report.StructuralLaneLimit}`");
        builder.AppendLine(
            $"- Worker/integrity buffer maxima: " +
            $"`{report.WorkerBufferMaximumBytes}`/" +
            $"`{report.IntegrityBufferMaximumBytes}` bytes");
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
        builder.AppendLine("## Admission receipts");
        builder.AppendLine();
        builder.AppendLine(
            "| Decision | Error | Ranges | Contexts/tasks/ready | " +
            "Started/completed | Gate/early | Max overlap | " +
            "Joined/disposed | Artifacts/cleanup | Resources |");
        builder.AppendLine("| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |");
        foreach (var receipt in report.Receipts)
        {
            builder.AppendLine(
                $"| `{Escape(receipt.Decision)}` | " +
                $"`{Escape(receipt.ErrorCode ?? string.Empty)}` | " +
                $"{receipt.FinalRangeCount} | " +
                $"{receipt.WorkerContextCount}/{receipt.WorkerTaskCount}/" +
                $"{receipt.ReadyWorkerCount} | " +
                $"{receipt.StartedParserCount}/{receipt.CompletedWorkerCount} | " +
                $"{receipt.StartGateReleaseCount}/{receipt.EarlyParserStartCount} | " +
                $"{receipt.MaximumConcurrentParserLanes} | " +
                $"{receipt.JoinedWorkerCount}/{receipt.DisposedWorkerCount} | " +
                $"{receipt.OutstandingGeneratedArtifactCount}/" +
                $"{receipt.CleanupErrorCount} | " +
                $"`{(receipt.Resources.Balanced ? "balanced" : "outstanding")}` |");
        }
        builder.AppendLine();
        builder.AppendLine("## Successful ownership receipts");
        builder.AppendLine();
        builder.AppendLine(
            "| Ranges | Threads | Handles | Readers | Parsers | Providers | " +
            "Buffers | Batches | Spill ledgers | Results | Resource ledgers |");
        builder.AppendLine("| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
        foreach (var receipt in report.Receipts.Where(value => value.Success))
        {
            builder.AppendLine(
                $"| {receipt.FinalRangeCount} | {receipt.UniqueWorkerThreadCount} | " +
                $"{receipt.UniqueSourceHandleOwnerCount} | " +
                $"{receipt.UniqueRangeReaderOwnerCount} | " +
                $"{receipt.UniqueParserOwnerCount} | " +
                $"{receipt.UniqueProviderOwnerCount} | " +
                $"{receipt.UniqueBufferOwnerCount} | " +
                $"{receipt.UniqueLocalBatchOwnerCount} | " +
                $"{receipt.UniqueSpillLedgerOwnerCount} | " +
                $"{receipt.UniqueResultOwnerCount} | " +
                $"{receipt.UniqueResourceLedgerOwnerCount} |");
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
