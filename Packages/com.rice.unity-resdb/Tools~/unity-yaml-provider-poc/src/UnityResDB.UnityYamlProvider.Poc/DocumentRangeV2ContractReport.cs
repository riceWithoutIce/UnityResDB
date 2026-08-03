using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV2AttemptObservation(
    string Fixture,
    int WorkerCount,
    string Status,
    string? FailureCode,
    string? FailureMessage,
    int? FailureDocumentOrdinal,
    long? FailureByteOffset,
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
    IReadOnlyList<DocumentRangeV2SessionState> StateHistory,
    DocumentRangeV2TimingReceipt Timing,
    SessionResourceReceipt Resources);

internal sealed record DocumentRangeV2ContractReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string ConfigurationIdentity,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    DocumentRangeV2Limits LockedLimits,
    IReadOnlyList<int> WorkerMatrix,
    string Decision,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    IReadOnlyList<DocumentRangeV2AttemptObservation> Attempts,
    string Scope);

internal static class DocumentRangeV2ContractReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = CreateOptions();

    public static void Write(string reportRoot, DocumentRangeV2ContractReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-v2-report.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-v2-report.md"),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
    }

    private static string BuildMarkdown(DocumentRangeV2ContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Size-Targeted Document-Range v2 Contract Report");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine($"- Configuration: `{report.ConfigurationIdentity}`");
        builder.AppendLine(
            $"- Fixtures: `{report.Fixtures.Count(value => value.Passed)}/{report.Fixtures.Count}`");
        builder.AppendLine($"- Worker matrix: `{string.Join('/', report.WorkerMatrix)}`");
        builder.AppendLine($"- Locked deadline: `{report.LockedLimits.FileDeadline.TotalSeconds:F0} seconds`");
        builder.AppendLine($"- Locked target range: `{FormatMiB(report.LockedLimits.TargetRangeBytes)} MiB`");
        builder.AppendLine($"- Locked search radius: `{FormatMiB(report.LockedLimits.BoundarySearchRadiusBytes)} MiB`");
        builder.AppendLine($"- Locked Working Set: `{FormatMiB(report.LockedLimits.MaximumWorkingSetBytes)} MiB`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine("- Production integration approved: `false`");
        builder.AppendLine("- Maximum-Scene adjudication executed: `false`");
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
        builder.AppendLine("| Fixture | Workers | Status | Failure | Failure detail | Docs/ranges | Facts provisional/committed | Spill MiB | Elapsed ms | First parser/integrity EOF ms | Peak running/queue | Leases |");
        builder.AppendLine("| --- | ---: | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |");
        foreach (var attempt in report.Attempts)
        {
            builder.AppendLine(
                $"| `{Escape(attempt.Fixture)}` | {attempt.WorkerCount} | `{attempt.Status}` | " +
                $"`{Escape(attempt.FailureCode ?? string.Empty)}` | " +
                $"{Escape(attempt.FailureMessage ?? string.Empty)} | " +
                $"{attempt.DocumentCount}/{attempt.RangeCount} | " +
                $"{attempt.ProvisionalFactCount}/{attempt.CommittedFactCount} | " +
                $"{FormatMiB(attempt.SpilledBytes)} | {attempt.ElapsedMilliseconds} | " +
                $"{attempt.Timing.FirstParserStartMilliseconds}/" +
                $"{attempt.Timing.IntegrityEofMilliseconds} | " +
                $"{attempt.Timing.PeakRunningRanges}/{attempt.Timing.PeakQueueDepth} | " +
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
