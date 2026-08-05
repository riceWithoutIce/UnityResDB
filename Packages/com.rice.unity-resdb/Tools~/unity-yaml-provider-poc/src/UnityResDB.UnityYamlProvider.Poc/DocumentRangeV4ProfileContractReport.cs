using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4ProfileContractReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string ProfileSchema,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    int StructuralLaneLimit,
    int MaximumCandidateBytes,
    int MaximumProviderProfiles,
    long MaximumDeadlineMilliseconds,
    bool NumericDefaultsDefined,
    string Decision,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    IReadOnlyList<DocumentRangeV4ProfileUpdateReceipt> Updates,
    string Scope);

internal static class DocumentRangeV4ProfileContractReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true
    };

    public static void Write(string reportRoot, DocumentRangeV4ProfileContractReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-v4-profile-report.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-v4-profile-report.md"),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
    }

    private static string BuildMarkdown(DocumentRangeV4ProfileContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Document-Range v4 Profile Contract Report");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine($"- Profile schema: `{report.ProfileSchema}`");
        builder.AppendLine($"- Structural lane limit: `{report.StructuralLaneLimit}`");
        builder.AppendLine(
            $"- Engine maximum deadline: `{report.MaximumDeadlineMilliseconds} ms`");
        builder.AppendLine($"- Numeric defaults defined: `{Lower(report.NumericDefaultsDefined)}`");
        builder.AppendLine(
            $"- Fixtures: `{report.Fixtures.Count(value => value.Passed)}/" +
            $"{report.Fixtures.Count}`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine("- Provider activated: `false`");
        builder.AppendLine("- Parser or source attempt executed: `false`");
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
        builder.AppendLine("## Candidate/active updates");
        builder.AppendLine();
        builder.AppendLine(
            "| Decision | Accepted | Changed | Error | Epoch before/after | " +
            "Parser/source/fallback | Active hash after |");
        builder.AppendLine("| --- | --- | --- | --- | ---: | ---: | --- |");
        foreach (var update in report.Updates)
        {
            builder.AppendLine(
                $"| `{Escape(update.Decision)}` | `{Lower(update.Accepted)}` | " +
                $"`{Lower(update.Changed)}` | `{Escape(update.ErrorCode ?? string.Empty)}` | " +
                $"{update.ActiveEpochBefore}/{update.ActiveEpochAfter} | " +
                $"{update.ParserStartCount}/{update.SourceAttemptCount}/{update.FallbackCount} | " +
                $"`{Escape(update.ActiveConfigurationHashAfter ?? string.Empty)}` |");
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
