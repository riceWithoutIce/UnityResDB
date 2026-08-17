using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4SceneProfileV2ScaledPlanningReceipt(
    string WorkloadId,
    long SourceBytes,
    long TargetRangeBytes,
    long BoundaryWindowBytes,
    long SmallTailBytes,
    bool Success,
    string? ErrorCode,
    int FinalRangeCount,
    long LogicalProbeBytes,
    long UniqueProbeBytes,
    int WorkerStartCount,
    int ParserStartCount,
    int FallbackCount);

internal sealed record DocumentRangeV4SceneProfileV2CalibrationContractReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string MatrixIdentity,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    int StructuralLaneLimit,
    int ContractScaleDivisor,
    string Decision,
    bool RepresentativeSourceExecuted,
    bool UnityExecuted,
    bool ProfileCandidateEmitted,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    IReadOnlyList<DocumentRangeV4SceneProfileV2ScaledPlanningReceipt> PlanningReceipts,
    string Scope);

internal static class DocumentRangeV4SceneProfileV2CalibrationContractReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public static void Write(
        string reportRoot,
        DocumentRangeV4SceneProfileV2CalibrationContractReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-v4-scene-profile-v2-contract.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-v4-scene-profile-v2-contract.md"),
            Markdown(report),
            new UTF8Encoding(false, true));
    }

    private static string Markdown(
        DocumentRangeV4SceneProfileV2CalibrationContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Document-Range v4 Scene Profile v2 Matrix Contract");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Matrix: `{report.MatrixIdentity}`");
        builder.AppendLine($"- Fixtures: `{report.Fixtures.Count(value => value.Passed)}/{report.Fixtures.Count}`");
        builder.AppendLine($"- Scaled planning cells: `{report.PlanningReceipts.Count}`");
        builder.AppendLine($"- Contract scale divisor: `{report.ContractScaleDivisor}`");
        builder.AppendLine("- Representative source executed: `false`");
        builder.AppendLine("- Unity executed: `false`");
        builder.AppendLine("- Profile candidate emitted: `false`");
        builder.AppendLine();
        builder.AppendLine("## Fixtures");
        builder.AppendLine();
        foreach (var fixture in report.Fixtures)
        {
            builder.AppendLine(
                $"- `{fixture.Name}`: `{(fixture.Passed ? "pass" : "fail")}` " +
                $"({fixture.ElapsedMicroseconds.ToString(CultureInfo.InvariantCulture)} us)");
        }
        builder.AppendLine();
        builder.AppendLine("## Scaled planning summary");
        builder.AppendLine();
        builder.AppendLine("| Workload | Cells | Passed | Plan failures | Maximum ranges |");
        builder.AppendLine("| --- | ---: | ---: | ---: | ---: |");
        foreach (var group in report.PlanningReceipts
            .GroupBy(value => value.WorkloadId, StringComparer.Ordinal)
            .OrderBy(value => value.Key, StringComparer.Ordinal))
        {
            builder.AppendLine(
                $"| `{group.Key}` | {group.Count()} | {group.Count(value => value.Success)} | " +
                $"{group.Count(value => !value.Success)} | " +
                $"{group.Max(value => value.FinalRangeCount)} |");
        }
        builder.AppendLine();
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.Scope);
        return builder.ToString();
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
}
