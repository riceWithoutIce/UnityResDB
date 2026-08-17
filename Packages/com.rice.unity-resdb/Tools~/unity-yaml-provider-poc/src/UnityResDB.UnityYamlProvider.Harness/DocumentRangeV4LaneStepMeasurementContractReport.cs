using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4LaneStepMeasurementContractReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string MatrixIdentity,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    string Decision,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    bool FullMeasurementExecuted,
    bool RepresentativeSourceExecuted,
    bool UnityExecuted,
    bool ProfileCandidateEmitted,
    bool FiveParserExperimentExecuted,
    string Scope);

internal static class DocumentRangeV4LaneStepMeasurementContractReportWriter
{
    public const string JsonFileName =
        "document-range-v4-four-to-five-lane-measurement-contract.json";
    public const string MarkdownFileName =
        "document-range-v4-four-to-five-lane-measurement-contract.md";

    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public static void Write(
        string reportRoot,
        DocumentRangeV4LaneStepMeasurementContractReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, JsonFileName),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, MarkdownFileName),
            Markdown(report),
            new UTF8Encoding(false, true));
    }

    private static string Markdown(
        DocumentRangeV4LaneStepMeasurementContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine(
            "# Unity YAML Document-Range v4 Four-to-Five Lane Measurement Contract");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine($"- Matrix: `{report.MatrixIdentity}`");
        builder.AppendLine(
            $"- Fixtures: `{report.Fixtures.Count(value => value.Passed)}/" +
            $"{report.Fixtures.Count}`");
        builder.AppendLine("- Full measurement executed: `false`");
        builder.AppendLine("- Representative source executed: `false`");
        builder.AppendLine("- Unity executed: `false`");
        builder.AppendLine("- Profile candidate emitted: `false`");
        builder.AppendLine("- Five Parser experiment executed: `false`");
        builder.AppendLine();
        builder.AppendLine("## Fixtures");
        builder.AppendLine();
        foreach (var fixture in report.Fixtures)
        {
            builder.AppendLine(
                $"- `{fixture.Name}`: `{(fixture.Passed ? "pass" : "fail")}` " +
                $"({fixture.ElapsedMicroseconds.ToString(
                    CultureInfo.InvariantCulture)} us)");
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
        options.Converters.Add(
            new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }
}
