using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4SceneProfileV3ReplacementContractReport(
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
    DocumentRangeV4ReplacementFormulaInputs FormulaInputs,
    double WorkloadWarmWallRatioLimit,
    double StageGeometricMeanWarmWallRatioLimit,
    string Decision,
    bool RepresentativeSourceExecuted,
    bool UnityExecuted,
    bool ProfileCandidateEmitted,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    string Scope);

internal static class DocumentRangeV4SceneProfileV3ReplacementContractReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public static void Write(
        string reportRoot,
        DocumentRangeV4SceneProfileV3ReplacementContractReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-v4-scene-profile-v3-contract.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-v4-scene-profile-v3-contract.md"),
            Markdown(report),
            new UTF8Encoding(false, true));
    }

    private static string Markdown(
        DocumentRangeV4SceneProfileV3ReplacementContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine(
            "# Unity YAML Document-Range v4 Scene Profile v3 Replacement Contract");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine($"- Matrix: `{report.MatrixIdentity}`");
        builder.AppendLine(
            $"- Fixtures: `{report.Fixtures.Count(value => value.Passed)}/" +
            $"{report.Fixtures.Count}`");
        builder.AppendLine($"- Structural lanes: `{report.StructuralLaneLimit}`");
        builder.AppendLine(
            $"- Spill headroom: `{report.FormulaInputs.SpillHeadroomNumerator}/" +
            $"{report.FormulaInputs.SpillHeadroomDenominator}`");
        builder.AppendLine(
            $"- Per-lane spill rounding: `" +
            $"{report.FormulaInputs.PerLaneSpillRoundingQuantumBytes} bytes`");
        builder.AppendLine(
            $"- Engine maximum deadline: `" +
            $"{report.FormulaInputs.EngineMaximumDeadlineMilliseconds} ms`");
        builder.AppendLine(
            $"- Workload warm wall ratio limit: `" +
            $"{report.WorkloadWarmWallRatioLimit.ToString("F3", CultureInfo.InvariantCulture)}`");
        builder.AppendLine(
            $"- Stage geometric mean ratio limit: `" +
            $"{report.StageGeometricMeanWarmWallRatioLimit.ToString("F3", CultureInfo.InvariantCulture)}`");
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
