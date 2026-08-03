using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeAttemptObservation(
    string Fixture,
    int LaneCount,
    string Status,
    string? FailureCode,
    int DocumentCount,
    int RangeCount,
    int ProvisionalFactCount,
    int CommittedFactCount,
    int DiagnosticCount,
    long SpilledBytes,
    string? FactEvidenceSha256,
    string? DiagnosticSha256,
    long ElapsedMilliseconds,
    long PeakWorkingSetBytes,
    bool ResourcesBalanced,
    int OutstandingResources,
    SessionResourceReceipt Resources);

internal sealed record DocumentRangeContractReport(
    string Schema,
    string SuiteRevision,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    int SharedDeadlineSeconds,
    IReadOnlyList<int> LaneMatrix,
    int MaximumDominantDocumentPercent,
    long MaximumWorkingSetBytes,
    string Decision,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    IReadOnlyList<DocumentRangeAttemptObservation> Attempts,
    string Scope);

internal static class DocumentRangeContractReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = CreateOptions();

    public static void Write(string reportRoot, DocumentRangeContractReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-report.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-report.md"),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
    }

    private static string BuildMarkdown(DocumentRangeContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Document-Range Parallelism Contract Report");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Fixtures: `{report.Fixtures.Count(value => value.Passed)}/{report.Fixtures.Count}`");
        builder.AppendLine($"- Lane matrix: `{string.Join('/', report.LaneMatrix)}`");
        builder.AppendLine($"- Shared deadline: `{report.SharedDeadlineSeconds} seconds`");
        builder.AppendLine($"- Dominant-document guard: `{report.MaximumDominantDocumentPercent}%`");
        builder.AppendLine($"- Working Set guard: `{FormatMiB(report.MaximumWorkingSetBytes)} MiB`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine("- Production integration approved: `false`");
        builder.AppendLine();
        builder.AppendLine("## Fixtures");
        builder.AppendLine();
        builder.AppendLine("| Fixture | Result | Elapsed us | Difference |");
        builder.AppendLine("| --- | --- | ---: | --- |");
        foreach (var fixture in report.Fixtures)
        {
            builder.AppendLine(
                $"| `{Escape(fixture.Name)}` | `{(fixture.Passed ? "pass" : "fail")}` | " +
                $"{fixture.ElapsedMicroseconds} | {Escape(fixture.Difference ?? string.Empty)} |");
        }
        builder.AppendLine();
        builder.AppendLine("## Attempts");
        builder.AppendLine();
        builder.AppendLine("| Fixture | Lanes | Status | Failure | Documents/ranges | Facts provisional/committed | Diagnostics | Spill MiB | Elapsed ms | Peak WS MiB | Leases |");
        builder.AppendLine("| --- | ---: | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |");
        foreach (var attempt in report.Attempts)
        {
            builder.AppendLine(
                $"| `{Escape(attempt.Fixture)}` | {attempt.LaneCount} | `{attempt.Status}` | " +
                $"`{Escape(attempt.FailureCode ?? string.Empty)}` | " +
                $"{attempt.DocumentCount}/{attempt.RangeCount} | " +
                $"{attempt.ProvisionalFactCount}/{attempt.CommittedFactCount} | " +
                $"{attempt.DiagnosticCount} | {FormatMiB(attempt.SpilledBytes)} | " +
                $"{attempt.ElapsedMilliseconds} | " +
                $"{FormatMiB(attempt.PeakWorkingSetBytes)} | " +
                $"`{(attempt.ResourcesBalanced ? "balanced" : "outstanding:" + attempt.OutstandingResources)}` |");
        }
        builder.AppendLine();
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.Scope);
        return builder.ToString();
    }

    private static string FormatMiB(long bytes)
    {
        return (bytes / 1024d / 1024d).ToString("F2", CultureInfo.InvariantCulture);
    }

    private static string Escape(string value)
    {
        return value.Replace("|", "\\|", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);
    }

    private static JsonSerializerOptions CreateOptions()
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
