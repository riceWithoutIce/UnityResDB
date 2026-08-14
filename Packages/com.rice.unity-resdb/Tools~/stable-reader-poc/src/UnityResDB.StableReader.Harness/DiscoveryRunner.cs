namespace Rice.UnityResDB.StableReader;

internal sealed class DiscoveryRunner
{
    private const string SuiteRevision = "stable-reader-v1-discovery-1";

    public async Task<int> RunAsync(PocOptions options)
    {
        var assemblyBoundary = AssemblyBoundaryContract.Validate();
        var startedUtc = DateTimeOffset.UtcNow;
        var layout = PocLayout.Create(options);
        var environment = EnvironmentSnapshot.Capture(options.ProjectRoot);
        var coordinator = new MetaFirstCoordinator(
            new StableFileReader(),
            new MetaYamlAdapter(),
            options.QuietWindowMilliseconds,
            options.MaxRetries);
        var corpus = new FixtureCorpus(options, layout, coordinator);
        var fixtures = await corpus.RunAsync().ConfigureAwait(false);
        var manifestSha256 = DiscoveryReportWriter.WriteManifest(layout, corpus.Manifest);
        var differences = fixtures
            .Where(value => !value.Passed)
            .Select(value => value.Name + ": " + value.Difference)
            .ToArray();
        var anomalies = differences.Select(value => new DiscoveryAnomaly(
            "critical",
            "correctness_gate_failed",
            value,
            value.Split(':', 2)[0])).ToArray();
        var decision = differences.Length == 0
            ? "continue_to_unity_yaml_provider"
            : "stop_hard_gate_failure";
        var report = new DiscoveryReport(
            "unity-resdb-stable-reader-discovery-v1",
            SuiteRevision,
            options.RunId,
            startedUtc,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("STABLE_READER_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("STABLE_READER_SOURCE_STATE") ?? "unknown",
            manifestSha256,
            corpus.Manifest.Count,
            corpus.Manifest.Sum(value => value.Bytes),
            StableFileReader.BufferSize,
            options.QuietWindowMilliseconds,
            options.MaxRetries,
            false,
            false,
            decision,
            environment,
            fixtures,
            differences,
            anomalies,
            "This discovery is limited to synthetic fixture copies below the selected project's Library/ResDB. It does not scan Assets or Packages, start Unity, call AssetDatabase, write SQLite, publish a ResDB generation, modify source assets or metadata, or approve numeric production budgets.");
        DiscoveryReportWriter.Write(layout, report);

        Console.WriteLine(
            $"Stable Reader assembly boundary: {assemblyBoundary.RuntimeAssemblyName} " +
            $"({assemblyBoundary.RuntimeTypeCount} types) + " +
            $"{assemblyBoundary.HarnessAssemblyName} ({assemblyBoundary.HarnessTypeCount} types)");
        Console.WriteLine($"Stable Reader fixtures: {fixtures.Count(value => value.Passed)}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine($"Report JSON: {Path.Combine(layout.ReportRunRoot, "report.json")}");
        Console.WriteLine($"Report Markdown: {Path.Combine(layout.ReportRunRoot, "report.md")}");
        return differences.Length == 0 ? 0 : 1;
    }
}
