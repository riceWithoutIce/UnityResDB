using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.FactAggregator;

internal sealed record PinnedDependency(string Name, string Version);

internal sealed record ContractReport(
    string Schema,
    string SuiteRevision,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    string Decision,
    string StagingSchema,
    string FactSchema,
    string CoverageSchema,
    string SqliteTempStore,
    int SqlitePageCacheKiB,
    long SqliteMemoryMapBytes,
    IReadOnlyList<PinnedDependency> DirectDependencies,
    ContractSuiteResult Suite,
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
        var passed = report.Suite.Fixtures.Count(value => value.Passed);
        var builder = new StringBuilder();
        builder.AppendLine("# Fact Aggregator Contract Report");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Contract fixtures: `{passed}/{report.Suite.Fixtures.Count}`");
        builder.AppendLine($"- Successful SQLite runs: `{report.Suite.Runs.Count}`");
        builder.AppendLine(
            $"- Immutable publication observations: `{report.Suite.Publications.Count}`");
        builder.AppendLine(
            $"- Provider integration observations: `{report.Suite.ProviderIntegrations.Count}`");
        builder.AppendLine(
            $"- Anomalies hard/advisory/total: " +
            $"`{report.Suite.AnomalySummary.HardFailureCount}/" +
            $"{report.Suite.AnomalySummary.AdvisoryWarningCount}/" +
            $"{report.Suite.AnomalySummary.TotalCount}`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine(
            $"- Schema: `{report.StagingSchema}` / `{report.FactSchema}` / " +
            $"`{report.CoverageSchema}`");
        builder.AppendLine(
            $"- SQLite memory bounds: temp store `{report.SqliteTempStore}`, " +
            $"page cache `{report.SqlitePageCacheKiB}` KiB, mmap " +
            $"`{report.SqliteMemoryMapBytes}` bytes");
        builder.AppendLine(
            "- Direct dependencies: " +
            string.Join(
                ", ",
                report.DirectDependencies.Select(value => $"`{value.Name} {value.Version}`")));
        builder.AppendLine("- Numeric performance budgets locked: `false`");
        builder.AppendLine(
            $"- Isolated active-generation publication contract: " +
            $"`{(report.Suite.Publications.Count > 0 && report.Suite.Passed ? "pass" : "fail")}`");
        builder.AppendLine("- Package version transition approved: `true`");

        builder.AppendLine();
        builder.AppendLine("## Contract Fixtures");
        builder.AppendLine();
        builder.AppendLine("| Fixture | Result | Elapsed us | Difference |");
        builder.AppendLine("| --- | --- | ---: | --- |");
        foreach (var fixture in report.Suite.Fixtures)
        {
            builder.AppendLine(
                $"| `{Escape(fixture.Name)}` | `{(fixture.Passed ? "pass" : "fail")}` | " +
                $"{fixture.ElapsedMicroseconds} | {Escape(fixture.Difference ?? string.Empty)} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Queue And Writer Metrics");
        builder.AppendLine();
        builder.AppendLine(
            "One run owns one bounded channel, one Aggregator reader, and one SQLite writer connection. A replacement run may additionally own one generation-scoped read-only baseline connection.");
        builder.AppendLine();
        builder.AppendLine(
            "| Scenario | Capacity/high-water | Backpressure waits | Published/processed | Catalog terminals | Max open attempts | Writer loops/connections/baseline readers/max concurrent ops | Writer operations/us | Transactions/commits |");
        builder.AppendLine("| --- | --- | ---: | --- | ---: | ---: | --- | ---: | --- |");
        foreach (var run in report.Suite.Runs)
        {
            var metrics = run.Metrics;
            builder.AppendLine(
                $"| `{Escape(run.Scenario)}` | {metrics.ChannelCapacity}/{metrics.QueueHighWater} | " +
                $"{metrics.BackpressureWaitCount} | " +
                $"{metrics.PublishedMessageCount}/{metrics.ProcessedMessageCount} | " +
                $"{metrics.CandidateCatalogCompletionCount} | " +
                $"{metrics.MaximumOpenAttempts} | " +
                $"{metrics.WriterLoopCount}/{metrics.WriterConnectionCount}/" +
                $"{metrics.BaselineReaderConnectionCount}/" +
                $"{metrics.MaximumConcurrentWriterOperations} | " +
                $"{metrics.WriterOperationCount}/{metrics.WriterOperationMicroseconds} | " +
                $"{metrics.TransactionCount}/{metrics.CommitCount} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Batch And SQLite Metrics");
        builder.AppendLine();
        builder.AppendLine(
            "FactBatch rows are provisional transport. Completed attempts publish current facts; failed existing GUIDs may recover last-known-good facts from one validated read-only baseline.");
        builder.AppendLine();
        builder.AppendLine(
            "| Scenario | Candidate | Baseline assets/removed | Retained LKG assets/evidence | Identities/catalog rows | Attempts complete/failed/cancelled | Fact batches/facts/KiB | Catalog batches/entries/KiB | Evidence/edges/provisional | DB/WAL/journal KiB | Logical SHA-256 |");
        builder.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var run in report.Suite.Runs)
        {
            var metrics = run.Metrics;
            var staging = run.Staging;
            builder.AppendLine(
                $"| `{Escape(run.Scenario)}` | `{staging.CandidateStatus}` | " +
                $"{staging.BaselineAssetCount}/{staging.RemovedBaselineAssetCount} | " +
                $"{staging.RetainedLastKnownGoodAssetCount}/" +
                $"{staging.RetainedLastKnownGoodEvidenceCount} | " +
                $"{metrics.IdentityCount}/" +
                $"{staging.TargetCatalogCount} | " +
                $"{staging.CompletedAttemptCount}/{staging.FailedAttemptCount}/" +
                $"{staging.CancelledAttemptCount} | " +
                $"{metrics.FactBatchCount}/{metrics.FactCount}/" +
                $"{FormatKiB(metrics.SerializedFactBytes)} | " +
                $"{metrics.TargetCatalogBatchCount}/{metrics.TargetCatalogEntryCount}/" +
                $"{FormatKiB(metrics.SerializedTargetCatalogBytes)} | " +
                $"{staging.EvidenceCount}/{staging.EdgeCount}/{staging.ProvisionalFactCount} | " +
                $"{FormatKiB(staging.DatabaseBytes)}/{FormatKiB(staging.WalBytes)}/" +
                $"{FormatKiB(staging.JournalBytes)} | `{staging.LogicalContentSha256}` |");
        }

        builder.AppendLine();
        builder.AppendLine("## CPU And Memory Metrics");
        builder.AppendLine();
        builder.AppendLine(
            "Working Set peak is the process lifetime counter. Private peak is the maximum sampled at Aggregator run boundaries; these synthetic fixtures do not lock production budgets.");
        builder.AppendLine();
        builder.AppendLine(
            "| Scenario | Wall/CPU ms | Allocated MiB | GC 0/1/2 | WS before/peak/after MiB | Private before/observed peak/after MiB |");
        builder.AppendLine("| --- | --- | ---: | --- | --- | --- |");
        foreach (var run in report.Suite.Runs)
        {
            var value = run.Metrics.Resources;
            builder.AppendLine(
                $"| `{Escape(run.Scenario)}` | " +
                $"{FormatMilliseconds(value.ElapsedMicroseconds)}/" +
                $"{FormatMilliseconds(value.CpuMicroseconds)} | " +
                $"{FormatMiB(value.ManagedAllocatedBytes)} | " +
                $"{value.Gen0Collections}/{value.Gen1Collections}/{value.Gen2Collections} | " +
                $"{FormatTriplet(value.WorkingSetBeforeBytes, value.ProcessPeakWorkingSetBytes, value.WorkingSetAfterBytes)} | " +
                $"{FormatTriplet(value.PrivateBytesBefore, value.ObservedPeakPrivateBytes, value.PrivateBytesAfter)} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Provider To Published SQLite");
        builder.AppendLine();
        builder.AppendLine(
            "The reviewed Unity YAML Golden corpus crosses the real Provider lifecycle bridge, the single bounded Aggregator channel, one SQLite writer, and immutable publication. Provider and Aggregator serialized-byte declarations are independently validated at their schema boundary.");
        builder.AppendLine();
        builder.AppendLine(
            "| Registry | Builds/fixtures | Complete/failed/cancelled | Identities | Batches/produced facts | Evidence/edges | Reverse queries | Backpressure waits | Provider/Aggregator KiB | Deterministic rebuild |");
        builder.AppendLine("| --- | --- | --- | ---: | --- | --- | ---: | ---: | --- | --- |");
        foreach (var integration in report.Suite.ProviderIntegrations)
        {
            builder.AppendLine(
                $"| `{Escape(integration.ProviderRegistryVersion)}` | " +
                $"{integration.BuildCount}/{integration.FixtureCount} | " +
                $"{integration.CompletedFixtureCount}/{integration.FailedFixtureCount}/" +
                $"{integration.CancelledFixtureCount} | {integration.IdentityCount} | " +
                $"{integration.FactBatchCount}/{integration.ProducedFactCount} | " +
                $"{integration.CommittedEvidenceCount}/{integration.EdgeCount} | " +
                $"{integration.ReverseQueryCount} | {integration.BackpressureWaitCount} | " +
                $"{FormatKiB(integration.ProviderSerializedFactBytes)}/" +
                $"{FormatKiB(integration.AggregatorSerializedFactBytes)} | " +
                $"`{FormatBoolean(integration.DeterministicFullRebuild)}` |");
        }

        builder.AppendLine();
        builder.AppendLine(
            "| Schema mismatch rejected | Coverage mismatch rejected | Hard pressure preserved old active | Old active preserved | Old reader pinned | Full rebuild activated |");
        builder.AppendLine("| --- | --- | --- | --- | --- | --- |");
        foreach (var integration in report.Suite.ProviderIntegrations)
        {
            builder.AppendLine(
                $"| `{FormatBoolean(integration.SchemaVersionRejected)}` | " +
                $"`{FormatBoolean(integration.CoverageVersionRejected)}` | " +
                $"`{FormatBoolean(integration.HardPressurePreserved)}` | " +
                $"`{FormatBoolean(integration.OldActivePreserved)}` | " +
                $"`{FormatBoolean(integration.OldReaderPinned)}` | " +
                $"`{FormatBoolean(integration.FullRebuildActivated)}` |");
        }

        builder.AppendLine();
        builder.AppendLine("## Immutable Generation Publication");
        builder.AppendLine();
        builder.AppendLine(
            "The publisher copies and fully validates a candidate in owned staging, atomically renames it into an immutable generation, and replaces one bounded active pointer only after final validation. Existing readers remain pinned to the old SQLite file.");
        builder.AppendLine();
        builder.AppendLine(
            "| Old/new generation | Crash windows | Tampered old active rejected | Generation collision rejected | Pointer bytes | Published DB KiB |");
        builder.AppendLine("| --- | ---: | --- | --- | ---: | ---: |");
        foreach (var publication in report.Suite.Publications)
        {
            builder.AppendLine(
                $"| `{publication.OldGeneration}` / `{publication.NewGeneration}` | " +
                $"{publication.CrashWindows.Count} | " +
                $"`{FormatBoolean(publication.TamperedOldActiveRejected)}` | " +
                $"`{FormatBoolean(publication.GenerationCollisionRejected)}` | " +
                $"{publication.ActivePointerBytes} | " +
                $"{FormatKiB(publication.PublishedDatabaseBytes)} |");
        }

        builder.AppendLine();
        builder.AppendLine(
            "| Failure point | Final generation before recovery | Old active preserved | Old reader pinned | Retry activated | Staging clean | Pointer temps clean |");
        builder.AppendLine("| --- | --- | --- | --- | --- | --- | --- |");
        foreach (var crash in report.Suite.Publications.SelectMany(value => value.CrashWindows))
        {
            builder.AppendLine(
                $"| `{Escape(crash.FailurePoint)}` | " +
                $"`{FormatBoolean(crash.FinalGenerationPresentBeforeRecovery)}` | " +
                $"`{FormatBoolean(crash.OldActivePreserved)}` | " +
                $"`{FormatBoolean(crash.OldReaderPinned)}` | " +
                $"`{FormatBoolean(crash.RecoveryActivated)}` | " +
                $"`{FormatBoolean(crash.StagingClean)}` | " +
                $"`{FormatBoolean(crash.PointerTempsClean)}` |");
        }

        builder.AppendLine();
        builder.AppendLine("## Anomalies");
        builder.AppendLine();
        if (report.Suite.Anomalies.Count == 0)
        {
            builder.AppendLine("No correctness or advisory anomalies were classified.");
        }
        else
        {
            builder.AppendLine("| Level | Code | Scenario | Message |");
            builder.AppendLine("| --- | --- | --- | --- |");
            foreach (var anomaly in report.Suite.Anomalies)
            {
                builder.AppendLine(
                    $"| `{Escape(anomaly.Level)}` | `{Escape(anomaly.Code)}` | " +
                    $"`{Escape(anomaly.Scenario ?? string.Empty)}` | " +
                    $"{Escape(anomaly.Message)} |");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Environment");
        builder.AppendLine();
        builder.AppendLine(
            $"- OS: `{report.Suite.Environment.OsDescription}` / " +
            $"`{report.Suite.Environment.OsArchitecture}`");
        builder.AppendLine(
            $"- Runtime: `{report.Suite.Environment.FrameworkDescription}` / " +
            $"`{report.Suite.Environment.ProcessArchitecture}`");
        builder.AppendLine($"- Processors: `{report.Suite.Environment.ProcessorCount}`");
        builder.AppendLine(
            $"- GC available memory: " +
            $"`{FormatMiB(report.Suite.Environment.TotalAvailableGcMemoryBytes)}` MiB");
        builder.AppendLine(
            $"- Project drive available: " +
            $"`{FormatMiB(report.Suite.Environment.ProjectDriveAvailableBytes)}` MiB");
        builder.AppendLine(
            $"- Runtime temp path: `{report.Suite.Environment.RuntimeTempPath}`");
        builder.AppendLine(
            $"- Filesystem cache state: `{report.Suite.Environment.FilesystemCacheState}`");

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

    private static string FormatBoolean(bool value)
    {
        return value ? "true" : "false";
    }
}
