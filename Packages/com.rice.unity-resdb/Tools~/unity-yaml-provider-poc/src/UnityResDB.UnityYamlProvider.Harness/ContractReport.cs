using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record ContractReport(
    string Schema,
    string SuiteRevision,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    string RegistryVersion,
    string ParserCandidate,
    IReadOnlyList<string> UnityYamlExtensions,
    string Decision,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    GoldenDiscoveryResult GoldenDiscovery,
    string Scope);

internal static class ContractReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public static void Write(string reportRunRoot, ContractReport report)
    {
        var jsonPath = Path.Combine(reportRunRoot, "report.json");
        var markdownPath = Path.Combine(reportRunRoot, "report.md");
        File.WriteAllBytes(jsonPath, JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(markdownPath, BuildMarkdown(report), new UTF8Encoding(false, true));
    }

    private static string BuildMarkdown(ContractReport report)
    {
        var passed = report.Fixtures.Count(value => value.Passed);
        var goldenPassed = report.GoldenDiscovery.Fixtures.Count(value => value.Passed);
        var reversePassed = report.GoldenDiscovery.ReverseQueries.Count(value => value.Passed);
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Provider Contract Report");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Contract fixtures: `{passed}/{report.Fixtures.Count}`");
        builder.AppendLine(
            $"- Golden fixtures: `{goldenPassed}/{report.GoldenDiscovery.Fixtures.Count}`");
        builder.AppendLine(
            $"- Reverse queries: `{reversePassed}/{report.GoldenDiscovery.ReverseQueries.Count}`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine($"- Registry: `{report.RegistryVersion}`");
        builder.AppendLine($"- Parser candidate: `YamlDotNet {report.ParserCandidate}`");
        builder.AppendLine("- Unity YAML extensions: `" +
            string.Join("`, `", report.UnityYamlExtensions) + "`");
        builder.AppendLine(
            $"- Golden corpus: `{report.GoldenDiscovery.CorpusRoot}` / " +
            $"{report.GoldenDiscovery.DatasetFileCount} files / " +
            $"{FormatMiB(report.GoldenDiscovery.DatasetBytes)} MiB");
        builder.AppendLine(
            $"- Golden manifest: `{report.GoldenDiscovery.ManifestPath}` / " +
            $"`{report.GoldenDiscovery.ManifestSha256}`");
        builder.AppendLine("- Numeric budgets locked: `false`");
        builder.AppendLine("- Production integration approved: `false`");
        builder.AppendLine();
        builder.AppendLine("## Contract Fixtures");
        builder.AppendLine();
        builder.AppendLine("| Fixture | Result | Elapsed us | Difference |");
        builder.AppendLine("| --- | --- | ---: | --- |");
        foreach (var fixture in report.Fixtures)
        {
            builder.AppendLine(
                $"| `{fixture.Name}` | `{(fixture.Passed ? "pass" : "fail")}` | " +
                $"{fixture.ElapsedMicroseconds} | {Escape(fixture.Difference ?? string.Empty)} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Golden Fixtures");
        builder.AppendLine();
        builder.AppendLine(
            "Batch counts describe provisional transport. Only committed facts participate in reverse queries.");
        builder.AppendLine();
        builder.AppendLine(
            "| Fixture | Extension/class | Terminal expected/actual | Result | Facts provider/produced/committed | Batches | Diagnostics | Difference |");
        builder.AppendLine(
            "| --- | --- | --- | --- | ---: | ---: | ---: | --- |");
        foreach (var fixture in report.GoldenDiscovery.Fixtures)
        {
            builder.AppendLine(
                $"| `{Escape(fixture.Name)}` | `{Escape(fixture.SourcePath)}` / " +
                $"`{Escape(fixture.ResourceClass)}` | `{fixture.ExpectedTerminal}` / " +
                $"`{fixture.ActualTerminal}` | `{(fixture.Passed ? "pass" : "fail")}` | " +
                $"{fixture.ProviderFactCount}/{fixture.ProducedFactCount}/" +
                $"{fixture.CommittedFactCount} | {fixture.ProducedBatchCount} | " +
                $"{fixture.DiagnosticCount} | {Escape(fixture.Difference ?? string.Empty)} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Reverse Queries");
        builder.AppendLine();
        builder.AppendLine("| Query | Target GUID | Expected sources | Actual sources | Result |");
        builder.AppendLine("| --- | --- | --- | --- | --- |");
        foreach (var query in report.GoldenDiscovery.ReverseQueries)
        {
            builder.AppendLine(
                $"| `{Escape(query.Name)}` | `{query.TargetGuid}` | " +
                $"{Escape(string.Join(", ", query.ExpectedSourcePaths))} | " +
                $"{Escape(string.Join(", ", query.ActualSourcePaths))} | " +
                $"`{(query.Passed ? "pass" : "fail")}` |");
        }

        builder.AppendLine();
        builder.AppendLine("## CPU And Memory Discovery");
        builder.AppendLine();
        builder.AppendLine(
            "Working Set peak is the process lifetime counter; private peak is sampled at fixture boundaries. Advisory anomaly thresholds are pre-warning signals, not locked acceptance budgets.");
        builder.AppendLine();
        builder.AppendLine(
            "| Fixture | Input KiB | Wall ms | CPU ms | Allocated MiB | GC 0/1/2 | WS before/peak/after MiB | Private before/observed peak/after MiB | Retained depth/scalars |");
        builder.AppendLine(
            "| --- | ---: | ---: | ---: | ---: | --- | --- | --- | --- |");
        foreach (var fixture in report.GoldenDiscovery.Fixtures)
        {
            var value = fixture.Measurement;
            builder.AppendLine(
                $"| `{Escape(fixture.Name)}` | {FormatKiB(fixture.InputBytes)} | " +
                $"{FormatMilliseconds(value.ElapsedMicroseconds)} | " +
                $"{FormatMilliseconds(value.CpuMicroseconds)} | " +
                $"{FormatMiB(value.ManagedAllocatedBytes)} | " +
                $"{value.Gen0Collections}/{value.Gen1Collections}/{value.Gen2Collections} | " +
                $"{FormatTriplet(value.WorkingSetBeforeBytes, value.ProcessPeakWorkingSetBytes, value.WorkingSetAfterBytes)} | " +
                $"{FormatTriplet(value.PrivateBytesBefore, value.ObservedPeakPrivateBytes, value.PrivateBytesAfter)} | " +
                $"{fixture.MaximumRetainedContainerDepth}/" +
                $"{fixture.MaximumRetainedReferenceScalars} |");
        }

        var total = report.GoldenDiscovery.TotalMeasurement;
        builder.AppendLine();
        builder.AppendLine(
            $"Total Golden parse/query measurement: wall `{FormatMilliseconds(total.ElapsedMicroseconds)}` ms, " +
            $"CPU `{FormatMilliseconds(total.CpuMicroseconds)}` ms, allocated " +
            $"`{FormatMiB(total.ManagedAllocatedBytes)}` MiB, WS " +
            $"`{FormatTriplet(total.WorkingSetBeforeBytes, total.ProcessPeakWorkingSetBytes, total.WorkingSetAfterBytes)}` MiB, private " +
            $"`{FormatTriplet(total.PrivateBytesBefore, total.ObservedPeakPrivateBytes, total.PrivateBytesAfter)}` MiB.");

        builder.AppendLine();
        builder.AppendLine("## Batch And Failure Summary");
        builder.AppendLine();
        builder.AppendLine($"- Normalized committed facts: `{report.GoldenDiscovery.NormalizedFactCount}`");
        builder.AppendLine($"- Deduplicated asset edges: `{report.GoldenDiscovery.DeduplicatedEdgeCount}`");
        builder.AppendLine($"- Produced FactBatch count: `{report.GoldenDiscovery.ProducedBatchCount}`");
        builder.AppendLine($"- Rolled-back FactBatch count: `{report.GoldenDiscovery.RolledBackBatchCount}`");
        builder.AppendLine($"- Rolled-back provisional facts: `{report.GoldenDiscovery.RolledBackFactCount}`");
        foreach (var failure in report.GoldenDiscovery.FailureTaxonomy)
        {
            builder.AppendLine($"- Failure `{failure.Code}`: `{failure.Count}`");
        }

        builder.AppendLine();
        builder.AppendLine("## Anomalies");
        builder.AppendLine();
        if (report.GoldenDiscovery.Anomalies.Count == 0)
        {
            builder.AppendLine("No correctness or advisory anomalies were classified.");
        }
        else
        {
            builder.AppendLine("| Level | Code | Fixture | Message |");
            builder.AppendLine("| --- | --- | --- | --- |");
            foreach (var anomaly in report.GoldenDiscovery.Anomalies)
            {
                builder.AppendLine(
                    $"| `{Escape(anomaly.Level)}` | `{Escape(anomaly.Code)}` | " +
                    $"`{Escape(anomaly.Fixture ?? string.Empty)}` | " +
                    $"{Escape(anomaly.Message)} |");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Environment");
        builder.AppendLine();
        builder.AppendLine(
            $"- OS: `{report.GoldenDiscovery.Environment.OsDescription}` / " +
            $"`{report.GoldenDiscovery.Environment.OsArchitecture}`");
        builder.AppendLine(
            $"- Runtime: `{report.GoldenDiscovery.Environment.FrameworkDescription}` / " +
            $"`{report.GoldenDiscovery.Environment.ProcessArchitecture}`");
        builder.AppendLine(
            $"- Processors: `{report.GoldenDiscovery.Environment.ProcessorCount}`");
        builder.AppendLine(
            $"- GC available memory: `{FormatMiB(report.GoldenDiscovery.Environment.TotalAvailableGcMemoryBytes)}` MiB");
        builder.AppendLine(
            $"- Project drive available: `{FormatMiB(report.GoldenDiscovery.Environment.ProjectDriveAvailableBytes)}` MiB");
        builder.AppendLine(
            $"- Filesystem cache state: `{report.GoldenDiscovery.Environment.FilesystemCacheState}`");

        builder.AppendLine();
        builder.AppendLine("## Scope");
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

    private static string FormatMilliseconds(long microseconds)
    {
        return (microseconds / 1000d).ToString("F3", CultureInfo.InvariantCulture);
    }

    private static string FormatMiB(long bytes)
    {
        return (bytes / 1024d / 1024d).ToString("F3", CultureInfo.InvariantCulture);
    }

    private static string FormatKiB(long bytes)
    {
        return (bytes / 1024d).ToString("F2", CultureInfo.InvariantCulture);
    }

    private static string FormatTriplet(long before, long peak, long after)
    {
        return $"{FormatMiB(before)}/{FormatMiB(peak)}/{FormatMiB(after)}";
    }
}
