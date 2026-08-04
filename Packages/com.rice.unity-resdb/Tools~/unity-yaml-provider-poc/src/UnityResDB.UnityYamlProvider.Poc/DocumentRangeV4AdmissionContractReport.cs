using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4AdmissionContractReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string CapabilityRegistryVersion,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    int MaximumPrefixProbeBytes,
    string Decision,
    IReadOnlyList<DocumentRangeV4ProviderCapability> CapabilityMatrix,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    IReadOnlyList<DocumentRangeV4AdmissionReceipt> Receipts,
    string Scope);

internal static class DocumentRangeV4AdmissionContractReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public static void Write(
        string reportRoot,
        DocumentRangeV4AdmissionContractReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-v4-admission-report.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-v4-admission-report.md"),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = true
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }

    private static string BuildMarkdown(DocumentRangeV4AdmissionContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Document-Range v4 Provider Admission Report");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine(
            $"- Capability registry: `{report.CapabilityRegistryVersion}`");
        builder.AppendLine(
            $"- Maximum prefix probe: `{report.MaximumPrefixProbeBytes}` bytes");
        builder.AppendLine(
            $"- Fixtures: `{report.Fixtures.Count(value => value.Passed)}/" +
            $"{report.Fixtures.Count}`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine("- Parser, source attempt, or fallback executed: `false`");
        builder.AppendLine();
        builder.AppendLine("## Capability matrix");
        builder.AppendLine();
        builder.AppendLine("| Provider kind | Ordinary route key | State | May admit | ");
        builder.AppendLine("| --- | --- | --- | --- | ");
        foreach (var capability in report.CapabilityMatrix)
        {
            builder.AppendLine(
                $"| `{Escape(capability.ProviderKind)}` | " +
                $"`{Escape(capability.RouteKey)}` | " +
                $"`{Escape(capability.CapabilityState)}` | " +
                $"`{Lower(capability.MayAdmit)}` | ");
        }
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
            "| Decision | Reason | Provider | Capability | Ordinary route | " +
            "Admitted | Identity S/M/P | Source/threshold bytes | Prefix reason/bytes | " +
            "Parser/source/fallback |");
        builder.AppendLine(
            "| --- | --- | --- | --- | --- | --- | --- | ---: | --- | ---: |");
        foreach (var receipt in report.Receipts)
        {
            builder.AppendLine(
                $"| `{Escape(receipt.Decision)}` | `{Escape(receipt.ReasonCode)}` | " +
                $"`{Escape(receipt.ProviderKind)}` | " +
                $"`{Escape(receipt.CapabilityState)}` | " +
                $"`{Lower(receipt.OrdinaryRouteSelected)}` | " +
                $"`{Lower(receipt.ParallelAttemptAdmitted)}` | " +
                $"{Lower(receipt.SourceIdentitySucceeded)}/" +
                $"{Lower(receipt.MetaIdentitySucceeded)}/" +
                $"{Lower(receipt.PairIdentitySucceeded)} | " +
                $"{Number(receipt.StableSourceLength)}/{Number(receipt.ActivationThresholdBytes)} | " +
                $"`{Escape(receipt.PrefixClassificationReasonCode ?? string.Empty)}`/" +
                $"{receipt.PrefixBytesExamined} | " +
                $"{receipt.ParserStartCount}/{receipt.SourceAttemptCount}/" +
                $"{receipt.FallbackCount} |");
        }
        builder.AppendLine();
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.Scope);
        return builder.ToString();
    }

    private static string Number(long? value)
    {
        return value?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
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
