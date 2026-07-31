namespace Rice.UnityResDB.FactAggregator;

internal static class Program
{
    private const string SuiteRevision = "fact-aggregator-contract-v1-slice-5";

    public static async Task<int> Main(string[] args)
    {
        try
        {
            var options = PocOptions.Parse(args);
            var startedUtc = DateTimeOffset.UtcNow;
            var fixtureRunRoot = options.CreateFixtureRunRoot();
            options.ConfigureFixtureRuntimeEnvironment(fixtureRunRoot);
            var suite = await ContractTestSuite.RunAsync(fixtureRunRoot).ConfigureAwait(false);
            var decision = suite.Passed
                ? "ready_for_fact_aggregator_slice_review"
                : "stop_fact_aggregator_contract_failure";
            var report = new ContractReport(
                "unity-resdb-fact-aggregator-contract-v1",
                SuiteRevision,
                options.RunId,
                startedUtc,
                DateTimeOffset.UtcNow,
                Environment.GetEnvironmentVariable("FACT_AGGREGATOR_RESDB_COMMIT") ?? "unknown",
                Environment.GetEnvironmentVariable("FACT_AGGREGATOR_SOURCE_STATE") ?? "unknown",
                decision,
                AggregatorDatabase.SchemaIdentity,
                AggregatorDatabase.FactSchema,
                AggregatorDatabase.CoverageSchema,
                AggregatorDatabase.TempStoreMode,
                AggregatorDatabase.PageCacheKiB,
                AggregatorDatabase.MemoryMapBytes,
                new[]
                {
                    new PinnedDependency("YamlDotNet", "18.1.0"),
                    new PinnedDependency("Microsoft.Data.Sqlite", "10.0.10"),
                    new PinnedDependency("SQLitePCLRaw.bundle_e_sqlite3", "2.1.12")
                },
                suite,
                "This isolated POC validates one bounded in-process channel, one Aggregator reader, one SQLite writer connection, a sealed complete identity/catalog view, provisional FactBatch staging, completed-attempt evidence promotion, asset-edge deduplication, generation-final target-state resolution, and last-known-good restoration through at most one generation-scoped read-only baseline connection. Current and fact-source hashes remain distinct; existing failures become stale, new or replacement GUID failures keep identity-only unknown coverage, absent baseline identities lose old source outgoing facts, and moved GUID evidence is rebound to its current logical path. It also validates failed/cancelled provisional rollback, logical-content determinism, baseline immutability, and fail-closed lifecycle errors. The reviewed Unity YAML Golden Provider now crosses an attempt-scoped bridge into the same bounded channel; its four required reverse queries are reconstructed from committed SQLite, and incompatible staging or coverage versions are rejected until a deterministic full rebuild succeeds. Finally, the POC publishes fully revalidated SQLite candidates beneath an isolated publication root, commits one atomic active-generation pointer, preserves pinned old readers, and recovers all injected pre-switch crash windows without deleting immutable generations. It does not call Unity or AssetDatabase, scan real Assets or Packages, wire parsing/publication into the Package runtime, expose MCP, modify source assets or metadata, update Unity Package manifests, touch VCS files, reclaim generations, or change the com.rice.unity-resdb Package version.");
            var reportRunRoot = options.CreateReportRunRoot();
            ContractReportWriter.Write(reportRunRoot, report);

            var passed = suite.Fixtures.Count(value => value.Passed);
            Console.WriteLine($"Fact Aggregator contract fixtures: {passed}/{suite.Fixtures.Count}");
            Console.WriteLine($"Successful SQLite runs: {suite.Runs.Count}");
            Console.WriteLine(
                $"Anomalies hard/advisory/total: " +
                $"{suite.AnomalySummary.HardFailureCount}/" +
                $"{suite.AnomalySummary.AdvisoryWarningCount}/" +
                $"{suite.AnomalySummary.TotalCount}");
            Console.WriteLine($"Decision: {decision}");
            Console.WriteLine($"Report JSON: {Path.Combine(reportRunRoot, "report.json")}");
            Console.WriteLine($"Report Markdown: {Path.Combine(reportRunRoot, "report.md")}");
            return suite.Passed ? 0 : 1;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.ToString());
            return 2;
        }
    }
}
