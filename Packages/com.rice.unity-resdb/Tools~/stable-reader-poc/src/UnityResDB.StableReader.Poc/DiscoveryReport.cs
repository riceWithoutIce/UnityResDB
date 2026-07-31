using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.StableReader;

internal sealed record EnvironmentSnapshot(
    string OsDescription,
    string OsArchitecture,
    string ProcessArchitecture,
    string FrameworkDescription,
    int ProcessorCount,
    long TotalAvailableGcMemoryBytes,
    ulong? TotalPhysicalMemoryBytes,
    ulong? AvailablePhysicalMemoryBytes,
    long ProjectDriveAvailableBytes,
    string ProjectDriveFormat,
    string YamlDotNetAssemblyVersion,
    string YamlDotNetInformationalVersion,
    string PocAssemblySha256,
    string FilesystemCacheState)
{
    public static EnvironmentSnapshot Capture(string projectRoot)
    {
        var candidate = MetaYamlAdapter.CaptureCandidateAssembly();
        var assemblyPath = typeof(EnvironmentSnapshot).Assembly.Location;
        if (string.IsNullOrWhiteSpace(assemblyPath))
        {
            throw new InvalidOperationException("Current managed assembly path is unavailable.");
        }

        using var stream = File.OpenRead(assemblyPath);
        var assemblyHash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        var driveRoot = Path.GetPathRoot(projectRoot) ?? throw new InvalidOperationException(
            "Project root has no drive root.");
        var drive = new DriveInfo(driveRoot);
        var memory = SystemMemory.TryCapture(out var physical) ? physical : null;
        return new EnvironmentSnapshot(
            RuntimeInformation.OSDescription,
            RuntimeInformation.OSArchitecture.ToString(),
            RuntimeInformation.ProcessArchitecture.ToString(),
            RuntimeInformation.FrameworkDescription,
            Environment.ProcessorCount,
            GC.GetGCMemoryInfo().TotalAvailableMemoryBytes,
            memory?.TotalPhysical,
            memory?.AvailablePhysical,
            drive.AvailableFreeSpace,
            drive.DriveFormat,
            candidate.AssemblyVersion,
            candidate.InformationalVersion,
            assemblyHash,
            "unknown");
    }
}

internal sealed record PhysicalMemory(ulong TotalPhysical, ulong AvailablePhysical);

internal sealed record DiscoveryAnomaly(
    string Level,
    string Code,
    string Message,
    string? Fixture);

internal sealed record DiscoveryReport(
    string Schema,
    string SuiteRevision,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset FinishedUtc,
    string BaseCommit,
    string SourceState,
    string DatasetManifestSha256,
    int DatasetFileCount,
    long DatasetBytes,
    int ReadBufferBytes,
    int QuietWindowMilliseconds,
    int MaximumRetries,
    bool NumericBudgetsLocked,
    bool ProductionIntegrationApproved,
    string DiscoveryDecision,
    EnvironmentSnapshot Environment,
    IReadOnlyList<FixtureResult> Fixtures,
    IReadOnlyList<string> CorrectnessDifferences,
    IReadOnlyList<DiscoveryAnomaly> Anomalies,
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
        var passed = report.Fixtures.Count(value => value.Passed);
        var builder = new StringBuilder();
        builder.AppendLine("# Unity ResDB Stable Reader Discovery");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.DiscoveryDecision}`");
        builder.AppendLine($"- Fixtures: `{passed}/{report.Fixtures.Count}`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine($"- Dataset: `{report.DatasetFileCount}` initial files / `{FormatMiB(report.DatasetBytes)}` MiB / `{report.DatasetManifestSha256}`");
        builder.AppendLine($"- Read buffer: `{report.ReadBufferBytes / 1024}` KiB");
        builder.AppendLine($"- Quiet window: requested `{report.QuietWindowMilliseconds}` ms; actual waits are reported per fixture");
        builder.AppendLine($"- Retry bound: initial attempt + `{report.MaximumRetries}` retries");
        builder.AppendLine("- Numeric budgets locked: `false`");
        builder.AppendLine("- Production integration approved: `false`");
        builder.AppendLine();
        builder.AppendLine(
            "All successful identities remain provisional until pair validation and generation checks pass. This POC writes no SQLite database and publishes no production generation.");

        builder.AppendLine();
        builder.AppendLine("## Correctness fixtures");
        builder.AppendLine();
        builder.AppendLine("| Fixture | Expected | Actual | Result | Attempts | Candidate facts | Difference |");
        builder.AppendLine("| --- | --- | --- | --- | ---: | --- | --- |");
        foreach (var fixture in report.Fixtures)
        {
            var attempts = fixture.AssetOutcomes.Count == 0
                ? 0
                : fixture.AssetOutcomes.Max(value => value.Attempts);
            var candidates = fixture.AssetOutcomes.Count(value => value.CandidateFactsReady);
            builder.AppendLine(
                $"| `{Escape(fixture.Name)}` | `{Escape(fixture.ExpectedOutcome)}` | `{Escape(fixture.ActualOutcome)}` | {(fixture.Passed ? "pass" : "fail")} | {attempts} | {candidates} | {Escape(fixture.Difference ?? string.Empty)} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Stable-read and retry metrics");
        builder.AppendLine();
        builder.AppendLine("| Fixture | Modes | Identity evidence | Read calls meta/source/pair | Passes / complete hashes | Bytes read MiB | Actual quiet ms | Max read+hash ms | Cancel us |");
        builder.AppendLine("| --- | --- | --- | --- | --- | ---: | ---: | ---: | ---: |");
        foreach (var fixture in report.Fixtures)
        {
            var telemetry = CombineTelemetry(fixture.AssetOutcomes);
            builder.AppendLine(
                $"| `{Escape(fixture.Name)}` | `{string.Join(',', telemetry.IdentityModes)}` | `{Escape(string.Join(';', telemetry.IdentityReasons))}` | {telemetry.MetaReads}/{telemetry.SourceReads}/{telemetry.PairValidations} | {telemetry.Passes}/{telemetry.Hashes} | {FormatMiB(telemetry.BytesRead)} | {telemetry.QuietWaitMilliseconds} | {FormatMilliseconds(telemetry.MaximumHashMicroseconds)} | {(fixture.Measurement.CancellationLatencyMicroseconds?.ToString(CultureInfo.InvariantCulture) ?? string.Empty)} |");
        }

        builder.AppendLine();
        builder.AppendLine("## CPU and memory discovery");
        builder.AppendLine();
        builder.AppendLine(
            "Working-set peak is the process lifetime counter sampled during this run; private bytes are sampled at fixture boundaries. They are trend evidence, not fixture-local locked peaks or drained-memory acceptance data.");
        builder.AppendLine();
        builder.AppendLine("| Fixture | Wall ms | CPU ms | Allocated MiB | GC 0/1/2 | WS before/peak/after MiB | Private before/peak/after MiB |");
        builder.AppendLine("| --- | ---: | ---: | ---: | --- | --- | --- |");
        foreach (var fixture in report.Fixtures)
        {
            var value = fixture.Measurement;
            builder.AppendLine(
                $"| `{Escape(fixture.Name)}` | {FormatMilliseconds(value.WallMicroseconds)} | {FormatMilliseconds(value.CpuMicroseconds)} | {FormatMiB(value.ManagedAllocatedBytes)} | {value.Gen0Collections}/{value.Gen1Collections}/{value.Gen2Collections} | {FormatTriplet(value.WorkingSetBeforeBytes, value.PeakWorkingSetBytes, value.WorkingSetAfterBytes)} | {FormatTriplet(value.PrivateBytesBefore, value.PeakPrivateBytes, value.PrivateBytesAfter)} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Per-pass evidence");
        builder.AppendLine();
        builder.AppendLine("| Fixture / asset | Stage | Attempt/pass | Result | Identity | Bytes | Read+hash ms | Peak WS MiB |");
        builder.AppendLine("| --- | --- | --- | --- | --- | ---: | ---: | ---: |");
        foreach (var fixture in report.Fixtures)
        {
            foreach (var outcome in fixture.AssetOutcomes)
            {
                foreach (var pass in outcome.Telemetry.Passes)
                {
                    builder.AppendLine(
                        $"| `{Escape(fixture.Name)}` / `{Escape(outcome.Scenario)}` | {Escape(pass.Stage)} | {pass.Attempt}/{pass.Pass} | {Escape(pass.Outcome)} | {Escape(pass.IdentityMode)} | {pass.BytesRead} | {FormatMilliseconds(pass.ReadHashMicroseconds)} | {FormatMiB(pass.PeakWorkingSetBytes)} |");
                }
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Failure taxonomy and generation gates");
        builder.AppendLine();
        var taxonomy = report.Fixtures
            .SelectMany(value => value.AssetOutcomes)
            .GroupBy(value => value.Outcome, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal);
        foreach (var group in taxonomy)
        {
            builder.AppendLine($"- `{group.Key}`: {group.Count()}");
        }
        foreach (var fixture in report.Fixtures.Where(value => value.Generation != null))
        {
            var generation = fixture.Generation!;
            builder.AppendLine(
                $"- `{fixture.Name}` generation: `{generation.Status}` / `{generation.FatalCode ?? "none"}` / facts published `{generation.FactsPublished}`");
        }

        builder.AppendLine();
        builder.AppendLine("## Environment");
        builder.AppendLine();
        builder.AppendLine($"- OS: `{report.Environment.OsDescription}` / `{report.Environment.OsArchitecture}`");
        builder.AppendLine($"- Runtime: `{report.Environment.FrameworkDescription}` / `{report.Environment.ProcessArchitecture}`");
        builder.AppendLine($"- Project filesystem: `{report.Environment.ProjectDriveFormat}`");
        builder.AppendLine($"- Processors: `{report.Environment.ProcessorCount}`");
        builder.AppendLine($"- Available physical memory at start: `{FormatOptionalMiB(report.Environment.AvailablePhysicalMemoryBytes)}` MiB");
        builder.AppendLine($"- Project drive available: `{FormatMiB(report.Environment.ProjectDriveAvailableBytes)}` MiB");
        builder.AppendLine($"- YamlDotNet: `{report.Environment.YamlDotNetAssemblyVersion}` / `{report.Environment.YamlDotNetInformationalVersion}`");
        builder.AppendLine($"- POC assembly SHA-256: `{report.Environment.PocAssemblySha256}`");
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
            foreach (var anomaly in report.Anomalies)
            {
                builder.AppendLine(
                    $"- `{anomaly.Level}` `{anomaly.Code}` `{anomaly.Fixture ?? string.Empty}`: {anomaly.Message}");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.ReportScope);
        return builder.ToString();
    }

    private static CombinedTelemetry CombineTelemetry(IReadOnlyList<AssetReadOutcome> outcomes)
    {
        var passes = outcomes.SelectMany(value => value.Telemetry.Passes).ToArray();
        return new CombinedTelemetry(
            outcomes.Sum(value => value.Telemetry.MetaReadCalls),
            outcomes.Sum(value => value.Telemetry.SourceReadCalls),
            outcomes.Sum(value => value.Telemetry.PairValidationCalls),
            passes.Length,
            outcomes.Sum(value => value.Telemetry.CompleteHashPasses),
            outcomes.Sum(value => value.Telemetry.BytesRead),
            outcomes.Sum(value => value.Telemetry.QuietWaitMilliseconds),
            passes.Length == 0 ? 0 : passes.Max(value => value.ReadHashMicroseconds),
            outcomes.SelectMany(value => value.Telemetry.IdentityModes)
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToArray(),
            outcomes.SelectMany(value => value.Telemetry.IdentityReasons)
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToArray());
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

    private sealed record CombinedTelemetry(
        int MetaReads,
        int SourceReads,
        int PairValidations,
        int Passes,
        int Hashes,
        long BytesRead,
        int QuietWaitMilliseconds,
        long MaximumHashMicroseconds,
        IReadOnlyList<string> IdentityModes,
        IReadOnlyList<string> IdentityReasons);
}

internal static class SystemMemory
{
    public static bool TryCapture(out PhysicalMemory? value)
    {
        if (!OperatingSystem.IsWindows())
        {
            value = null;
            return false;
        }

        var status = new MemoryStatusEx
        {
            Length = (uint)Marshal.SizeOf<MemoryStatusEx>()
        };
        if (!GlobalMemoryStatusEx(ref status))
        {
            value = null;
            return false;
        }

        value = new PhysicalMemory(status.TotalPhysical, status.AvailablePhysical);
        return true;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }
}
