namespace Rice.UnityResDB.ParserSelection;

internal sealed class DiscoveryRunner
{
    private const string SuiteRevision = "parser-selection-v1-discovery-1";

    public int Run(PocOptions options)
    {
        var startedUtc = DateTimeOffset.UtcNow;
        var layout = PocLayout.Create(options);
        var environment = EnvironmentSnapshot.Capture(options.ProjectRoot);
        var adapter = new YamlDotNetEventAdapter();
        var challenger = new StrictUnityYamlEventAdapter();
        var corpus = new FixtureCorpus(layout);
        var differential = corpus.RunDifferentialFixtures(adapter, challenger);
        var correctness = differential.Select(value => value.Baseline).ToArray();
        var challengerCorrectness = differential.Select(value => value.Challenger).ToArray();
        var differences = correctness
            .Where(value => !value.Passed)
            .Select(value => value.Name + ": " + value.Difference)
            .ToList();
        differences.AddRange(differential
            .Where(value => !value.Passed)
            .Select(value => value.Name + " differential: " + value.Difference));
        var correctnessPassed = differences.Count == 0;

        ParseMeasurement[] largeMeasurements = Array.Empty<ParseMeasurement>();
        ParseMeasurement? cancellationMeasurement = null;
        if (correctnessPassed)
        {
            var largeInputs = corpus.CreateLargeScalarInputs(options.LargeScalarMiB);
            var cancellationInput = corpus.CreateCancellationInput(options.CancellationScalarMiB);
            var measurementRunner = new ParserMeasurementRunner(adapter);
            largeMeasurements = largeInputs
                .Select(value => measurementRunner.Measure(value))
                .ToArray();
            cancellationMeasurement = measurementRunner.Measure(
                cancellationInput,
                TimeSpan.FromMilliseconds(10d));
            differences.AddRange(largeMeasurements
                .Where(value => !value.Success)
                .Select(value => value.Name + ": " + value.FailureCode));
            if (!cancellationMeasurement.CancellationObserved)
            {
                differences.Add(
                    cancellationMeasurement.Name + ": cancellation was not observed at the event boundary.");
            }
        }

        var manifestHash = DiscoveryReportWriter.WriteManifest(layout, corpus.Manifest);
        var anomalies = ClassifyAnomalies(
            environment,
            largeMeasurements,
            cancellationMeasurement,
            differences);
        var decision = differences.Count == 0
            ? "continue_managed_baseline"
            : "trigger_strict_unity_parser_challenger";
        var report = new DiscoveryReport(
            "parser-selection-discovery-v1",
            SuiteRevision,
            options.RunId,
            startedUtc,
            DateTimeOffset.UtcNow,
            "YamlDotNet",
            "18.1.0",
            "net10.0",
            "win-x64",
            Environment.GetEnvironmentVariable("PARSER_SELECTION_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("PARSER_SELECTION_SOURCE_STATE") ?? "unknown",
            manifestHash,
            corpus.Manifest.Count,
            corpus.Manifest.Sum(value => value.Bytes),
            NumericBudgetsLocked: false,
            ProductionIntegrationApproved: false,
            decision,
            environment,
            CreateTechnologyGates(layout),
            correctness,
            largeMeasurements,
            cancellationMeasurement,
            anomalies,
            differences,
            "Parser-only generated fixtures under project Library/ResDB. No Unity, AssetDatabase, representative project data, SQLite, MCP, project resources, Package manifests, VCS metadata, user NuGet configuration, or production Worker state was read or modified by the POC runtime.");
        DiscoveryReportWriter.Write(layout, report);

        Console.WriteLine($"decision={decision}");
        Console.WriteLine($"fixture_pass={correctness.Count(value => value.Passed)}/{correctness.Length}");
        Console.WriteLine(
            $"strict_fixture_pass={challengerCorrectness.Count(value => value.Passed)}/" +
            $"{challengerCorrectness.Length}");
        Console.WriteLine(!correctnessPassed
            ? "large_scalar_pass=skipped"
            : $"large_scalar_pass={largeMeasurements.Count(value => value.Success)}/{largeMeasurements.Length}");
        Console.WriteLine(cancellationMeasurement == null
            ? "cancellation_observed=skipped"
            : $"cancellation_observed={cancellationMeasurement.CancellationObserved}");
        Console.WriteLine($"report={Path.Combine(layout.ReportRunRoot, "report.md")}");
        return differences.Count == 0 ? 0 : 3;
    }

    private static IReadOnlyList<SelectionGate> CreateTechnologyGates(PocLayout layout)
    {
        return new[]
        {
            new SelectionGate("Target environment support", "pass", ".NET 10 win-x64 external process"),
            new SelectionGate("Official distribution or build path", "pass", "Listed NuGet YamlDotNet 18.1.0 with locked restore"),
            new SelectionGate("Scoped generated data", "pass", layout.PocRoot + " and " + layout.ReportsRoot),
            new SelectionGate("Explicit ignore and isolation", "pass", "Selected Unity project's rooted Library ignore boundary"),
            new SelectionGate("Security and runtime side effects", "pass", "Restore-only NuGet access; runtime has no network or credential capability"),
            new SelectionGate("Repeatable setup and removal", "pass", "Locked restore, deterministic run ID, exact-path cleanup scripts"),
            new SelectionGate("Clear integration boundary", "pass", "YamlDotNet types remain inside YamlDotNetEventAdapter"),
            new SelectionGate("Advantage over current baseline", "defer", "Correctness and multidimensional resource evidence require budget review")
        };
    }

    private static IReadOnlyList<AnomalyRecord> ClassifyAnomalies(
        EnvironmentSnapshot environment,
        IReadOnlyList<ParseMeasurement> large,
        ParseMeasurement? cancellation,
        IReadOnlyList<string> differences)
    {
        var anomalies = new List<AnomalyRecord>();
        foreach (var difference in differences)
        {
            anomalies.Add(new AnomalyRecord(
                "critical",
                "correctness_or_cancellation_gate",
                difference,
                null));
        }

        foreach (var value in large.Where(item => item.MaxScalarChars >= 85_000))
        {
            anomalies.Add(new AnomalyRecord(
                "warning",
                "candidate_materializes_large_scalar",
                "YamlDotNet exposes the complete Scalar string. Its UTF-16 payload lower bound, process allocation, peak memory, after-GC LOH snapshots, and drain values require reviewed budget comparison.",
                value.Name));
        }

        if (cancellation?.CancellationObserved == true &&
            cancellation.CancellationLatencyMicroseconds.HasValue)
        {
            anomalies.Add(new AnomalyRecord(
                "outlier",
                "candidate_cancellation_event_boundary",
                "Cancellation is observed only after YamlDotNet MoveNext returns; the measured latency must be reviewed before budgets are locked.",
                cancellation.Name));
        }

        if (environment.AvailablePhysicalMemoryBytes.HasValue &&
            environment.AvailablePhysicalMemoryBytes.Value < 4UL * 1024UL * 1024UL * 1024UL)
        {
            anomalies.Add(new AnomalyRecord(
                "warning",
                "low_environment_headroom",
                "Available physical memory was below 4 GiB at discovery start; resource results may not represent a clean machine baseline.",
                null));
        }
        return anomalies;
    }
}
