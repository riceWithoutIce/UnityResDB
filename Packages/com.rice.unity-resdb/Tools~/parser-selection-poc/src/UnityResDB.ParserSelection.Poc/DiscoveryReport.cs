using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.ParserSelection;

internal sealed record SelectionGate(
    string Gate,
    string Result,
    string Evidence);

internal sealed record AnomalyRecord(
    string Level,
    string Code,
    string Message,
    string? Input);

internal sealed record ParserCandidateDescription(
    string Role,
    string Name,
    string Version,
    int MaximumRetainedScalarCharacters);

internal sealed record DiscoveryReport(
    string Schema,
    string SuiteRevision,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset FinishedUtc,
    IReadOnlyList<ParserCandidateDescription> Candidates,
    string TargetFramework,
    string RuntimeIdentifier,
    string BaseCommit,
    string SourceState,
    string DatasetManifestSha256,
    int DatasetFileCount,
    long DatasetBytes,
    bool NumericBudgetsLocked,
    bool ProductionIntegrationApproved,
    string DiscoveryDecision,
    EnvironmentSnapshot Environment,
    IReadOnlyList<SelectionGate> TechnologyGates,
    IReadOnlyList<FixtureDifferentialResult> CorrectnessFixtures,
    IReadOnlyList<ParseMeasurement> LargeScalarMeasurements,
    IReadOnlyList<ParseMeasurement> CancellationMeasurements,
    IReadOnlyList<AnomalyRecord> Anomalies,
    IReadOnlyList<string> CorrectnessDifferences,
    string ReportScope);

internal static class DiscoveryReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true
    };

    public static string WriteManifest(
        PocLayout layout,
        IReadOnlyList<FixtureManifestEntry> entries)
    {
        var ordered = entries.OrderBy(value => value.RelativePath, StringComparer.Ordinal).ToArray();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(ordered, JsonOptions);
        var path = layout.AssertOwnedPath(Path.Combine(layout.ReportRunRoot, "dataset-manifest.json"));
        File.WriteAllBytes(path, bytes);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    public static void Write(PocLayout layout, DiscoveryReport report)
    {
        var jsonPath = layout.AssertOwnedPath(Path.Combine(layout.ReportRunRoot, "report.json"));
        var markdownPath = layout.AssertOwnedPath(Path.Combine(layout.ReportRunRoot, "report.md"));
        File.WriteAllBytes(jsonPath, JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(markdownPath, BuildMarkdown(report), new UTF8Encoding(false, true));
    }

    private static string BuildMarkdown(DiscoveryReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity ResDB Parser Selection Discovery");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine("- Candidates: " + string.Join(
            "; ",
            report.Candidates.Select(value =>
                $"`{value.Role}={value.Name} {value.Version}`")));
        builder.AppendLine($"- Decision: `{report.DiscoveryDecision}`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine($"- Dataset: {report.DatasetFileCount} files / {FormatMiB(report.DatasetBytes)} MiB / `{report.DatasetManifestSha256}`");
        builder.AppendLine("- Numeric budgets locked: no");
        builder.AppendLine("- Production integration approved: no");
        builder.AppendLine();
        builder.AppendLine(
            "This is a bounded challenger run. It can permit the already locked read-only representative sample or stop before that sample; it cannot approve production integration before reviewed numeric budgets and locked acceptance runs.");
        builder.AppendLine();
        builder.AppendLine("## Technology gates");
        builder.AppendLine();
        builder.AppendLine("| Gate | Result | Evidence |");
        builder.AppendLine("| --- | --- | --- |");
        foreach (var gate in report.TechnologyGates)
        {
            builder.AppendLine($"| {Escape(gate.Gate)} | {Escape(gate.Result)} | {Escape(gate.Evidence)} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Correctness fixtures");
        builder.AppendLine();
        builder.AppendLine("| Fixture | Baseline | Challenger | Event SHA-256 | Result | Difference |");
        builder.AppendLine("| --- | --- | --- | --- | --- | --- |");
        foreach (var fixture in report.CorrectnessFixtures)
        {
            builder.AppendLine(
                $"| `{Escape(fixture.Name)}` | `{Escape(fixture.Baseline.ActualOutcome)}` | `{Escape(fixture.Challenger.ActualOutcome)}` | `{Escape(fixture.Baseline.EventSha256 ?? "n/a")}` / `{Escape(fixture.Challenger.EventSha256 ?? "n/a")}` | {(fixture.Passed ? "pass" : "fail")} | {Escape(fixture.Difference ?? string.Empty)} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Large Scalar measurements");
        builder.AppendLine();
        builder.AppendLine(
            "`Retained Scalar UTF-16 MiB` is the candidate-declared upper bound for the largest generated Scalar payload retained at once; object and hash-state overhead are excluded. `LOH snapshot MiB` is sampled from after-GC generation data and can under-report transient large objects. Candidate order alternates by input to expose order bias; the filesystem cache state is not controlled.");
        builder.AppendLine();
        builder.AppendLine("| Order | Candidate | Input | Style | MiB | Result | Wall ms | MiB/s | Peak WS MiB | Peak private MiB | Allocated MiB | Retained Scalar UTF-16 MiB | LOH snapshot MiB | Drain WS MiB | Read MiB | Write MiB |");
        builder.AppendLine("| ---: | --- | --- | --- | ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
        foreach (var value in report.LargeScalarMeasurements)
        {
            builder.AppendLine(
                $"| {value.MeasurementOrder} | `{Escape(value.Candidate)}` | `{Escape(value.Name)}` | {Escape(value.Style)} | {value.RequestedMiB} | {(value.Success ? "pass" : Escape(value.FailureCode ?? "fail"))} | {FormatMilliseconds(value.ElapsedMicroseconds)} | {value.ThroughputMiBPerSecond.ToString("F2", CultureInfo.InvariantCulture)} | {FormatMiB(value.PeakWorkingSetBytes)} | {FormatMiB(value.PeakPrivateBytes)} | {FormatMiB(value.ManagedAllocatedBytes)} | {FormatMiB(value.RetainedScalarUtf16PayloadBytes)} | {FormatMiB(value.PeakObservedLohBytes)} | {FormatMiB(Math.Max(0L, value.PeakWorkingSetBytes - value.WorkingSetAfterDrainBytes))} | {FormatMiB(value.ProcessReadBytes)} | {FormatMiB(value.ProcessWriteBytes)} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Cancellation probe");
        builder.AppendLine();
        if (report.CancellationMeasurements.Count == 0)
        {
            builder.AppendLine("Skipped after a correctness hard-gate failure.");
        }
        else
        {
            builder.AppendLine("| Order | Candidate | Input | Requested | Observed | Result | Latency ms | Retained Scalar UTF-16 MiB |");
            builder.AppendLine("| ---: | --- | --- | --- | --- | --- | ---: | ---: |");
            foreach (var cancellation in report.CancellationMeasurements)
            {
                builder.AppendLine(
                    $"| {cancellation.MeasurementOrder} | `{Escape(cancellation.Candidate)}` | `{Escape(cancellation.Name)}` | {cancellation.CancellationRequested} | {cancellation.CancellationObserved} | `{Escape(cancellation.FailureCode ?? "success")}` | {(cancellation.CancellationLatencyMicroseconds.HasValue ? FormatMilliseconds(cancellation.CancellationLatencyMicroseconds.Value) : "n/a")} | {FormatMiB(cancellation.RetainedScalarUtf16PayloadBytes)} |");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## CPU, GC, and drain details");
        builder.AppendLine();
        builder.AppendLine("| Candidate | Input | CPU ms | GC 0/1/2 | WS before/peak/after MiB | Private before/peak/after MiB | Managed before/peak/after MiB | LOH snapshot before/peak/after MiB |");
        builder.AppendLine("| --- | --- | ---: | --- | --- | --- | --- | --- |");
        IEnumerable<ParseMeasurement> resourceMeasurements = report.LargeScalarMeasurements;
        resourceMeasurements = resourceMeasurements.Concat(report.CancellationMeasurements);
        foreach (var value in resourceMeasurements)
        {
            builder.AppendLine(
                $"| `{Escape(value.Candidate)}` | `{Escape(value.Name)}` | {FormatMilliseconds(value.CpuMicroseconds)} | {value.Gen0Collections}/{value.Gen1Collections}/{value.Gen2Collections} | {FormatTriplet(value.WorkingSetBeforeBytes, value.PeakWorkingSetBytes, value.WorkingSetAfterDrainBytes)} | {FormatTriplet(value.PrivateBytesBefore, value.PeakPrivateBytes, value.PrivateBytesAfterDrain)} | {FormatTriplet(value.ManagedHeapBeforeBytes, value.PeakManagedHeapBytes, value.ManagedHeapAfterDrainBytes)} | {FormatTriplet(value.LohBeforeBytes, value.PeakObservedLohBytes, value.LohAfterDrainBytes)} |");
        }
        builder.AppendLine();
        builder.AppendLine("## Environment");
        builder.AppendLine();
        builder.AppendLine($"- OS: `{report.Environment.OsDescription}` / `{report.Environment.OsArchitecture}`");
        builder.AppendLine($"- Runtime: `{report.Environment.FrameworkDescription}` / `{report.Environment.ProcessArchitecture}`");
        builder.AppendLine($"- Processors: `{report.Environment.ProcessorCount}`");
        builder.AppendLine($"- Available physical memory at start: `{FormatOptionalMiB(report.Environment.AvailablePhysicalMemoryBytes)}` MiB");
        builder.AppendLine($"- Project drive available: `{FormatMiB(report.Environment.ProjectDriveAvailableBytes)}` MiB");
        builder.AppendLine($"- POC managed assembly SHA-256: `{report.Environment.PocAssemblySha256}`");
        builder.AppendLine($"- Filesystem cache: `{report.Environment.FilesystemCacheState}`");

        builder.AppendLine();
        builder.AppendLine("## Anomalies");
        builder.AppendLine();
        if (report.Anomalies.Count == 0)
        {
            builder.AppendLine("No anomalies were classified.");
        }
        else
        {
            builder.AppendLine("| Level | Code | Input | Message |");
            builder.AppendLine("| --- | --- | --- | --- |");
            foreach (var anomaly in report.Anomalies)
            {
                builder.AppendLine($"| {Escape(anomaly.Level)} | `{Escape(anomaly.Code)}` | `{Escape(anomaly.Input ?? string.Empty)}` | {Escape(anomaly.Message)} |");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.ReportScope);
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
        return (bytes / 1024d / 1024d).ToString("F2", CultureInfo.InvariantCulture);
    }

    private static string FormatMiB(ulong bytes)
    {
        return (bytes / 1024d / 1024d).ToString("F2", CultureInfo.InvariantCulture);
    }

    private static string FormatTriplet(long before, long peak, long after)
    {
        return $"{FormatMiB(before)}/{FormatMiB(peak)}/{FormatMiB(after)}";
    }

    private static string FormatOptionalMiB(ulong? bytes)
    {
        return bytes.HasValue ? FormatMiB(bytes.Value) : "unknown";
    }
}
