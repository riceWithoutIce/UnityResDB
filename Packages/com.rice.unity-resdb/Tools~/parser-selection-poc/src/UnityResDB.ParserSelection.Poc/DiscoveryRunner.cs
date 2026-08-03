namespace Rice.UnityResDB.ParserSelection;

internal sealed class DiscoveryRunner
{
    private const string SuiteRevision = "parser-selection-v1-discovery-2";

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

        var largeMeasurements = new List<ParseMeasurement>();
        var cancellationMeasurements = new List<ParseMeasurement>();
        if (correctnessPassed)
        {
            var largeInputs = corpus.CreateLargeScalarInputs(options.LargeScalarMiB);
            var cancellationInput = corpus.CreateCancellationInput(options.CancellationScalarMiB);
            IYamlEventAdapter[] candidates = { adapter, challenger };
            var measurementOrder = 0;
            for (var inputIndex = 0; inputIndex < largeInputs.Count; inputIndex++)
            {
                var orderedCandidates = inputIndex % 2 == 0
                    ? candidates
                    : candidates.Reverse().ToArray();
                foreach (var candidate in orderedCandidates)
                {
                    largeMeasurements.Add(new ParserMeasurementRunner(candidate).Measure(
                        largeInputs[inputIndex],
                        ++measurementOrder));
                }
            }
            foreach (var candidate in candidates.Reverse())
            {
                cancellationMeasurements.Add(new ParserMeasurementRunner(candidate).Measure(
                    cancellationInput,
                    ++measurementOrder,
                    TimeSpan.FromMilliseconds(10d)));
            }
            differences.AddRange(largeMeasurements
                .Where(value => !value.Success)
                .Select(value => value.Candidate + "/" + value.Name + ": " + value.FailureCode));
            foreach (var group in largeMeasurements.GroupBy(value => value.Name, StringComparer.Ordinal))
            {
                var values = group.ToArray();
                if (values.Length != candidates.Length ||
                    values.Any(value => !value.Success) ||
                    values.Select(value => value.EventSha256).Distinct(StringComparer.Ordinal).Count() != 1)
                {
                    differences.Add(group.Key + ": candidate large-Scalar event summaries differ.");
                }
            }
            differences.AddRange(cancellationMeasurements
                .Where(value => !value.CancellationObserved)
                .Select(value => value.Candidate + "/" + value.Name +
                    ": cancellation was not observed at the bounded character checkpoint."));
            if (cancellationMeasurements.Count != candidates.Length)
            {
                differences.Add("Cancellation measurements did not cover every candidate.");
            }
        }

        var manifestHash = DiscoveryReportWriter.WriteManifest(layout, corpus.Manifest);
        var anomalies = ClassifyAnomalies(
            environment,
            largeMeasurements,
            cancellationMeasurements,
            differences);
        var decision = differences.Count == 0
            ? "continue_to_locked_representative_sample"
            : "stop_before_representative_sample";
        var report = new DiscoveryReport(
            "parser-challenger-discovery-v2",
            SuiteRevision,
            options.RunId,
            startedUtc,
            DateTimeOffset.UtcNow,
            new[]
            {
                new ParserCandidateDescription(
                    "baseline",
                    adapter.CandidateName,
                    "18.1.0",
                    adapter.MaximumRetainedScalarCharacters),
                new ParserCandidateDescription(
                    "challenger",
                    challenger.CandidateName,
                    SuiteRevision,
                    challenger.MaximumRetainedScalarCharacters)
            },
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
            differential,
            largeMeasurements,
            cancellationMeasurements,
            anomalies,
            differences,
            "Parser-only generated fixtures under project Library/ResDB. No Unity, AssetDatabase, representative project data, SQLite, MCP, project resources, Package manifests, VCS metadata, user NuGet configuration, or production Worker state was read or modified by the POC runtime. Passing this synthetic comparison only permits a read-only run against the already locked representative sample; it does not approve production integration or replacement.");
        DiscoveryReportWriter.Write(layout, report);

        Console.WriteLine($"decision={decision}");
        Console.WriteLine($"fixture_pass={correctness.Count(value => value.Passed)}/{correctness.Length}");
        Console.WriteLine(
            $"strict_fixture_pass={challengerCorrectness.Count(value => value.Passed)}/" +
            $"{challengerCorrectness.Length}");
        Console.WriteLine(!correctnessPassed
            ? "large_scalar_pass=skipped"
            : $"large_scalar_pass={largeMeasurements.Count(value => value.Success)}/{largeMeasurements.Count}");
        Console.WriteLine(cancellationMeasurements.Count == 0
            ? "cancellation_observed=skipped"
            : "cancellation_observed=" + string.Join(
                ",",
                cancellationMeasurements.Select(value =>
                    value.Candidate + ":" + value.CancellationObserved)));
        Console.WriteLine($"report={Path.Combine(layout.ReportRunRoot, "report.md")}");
        return differences.Count == 0 ? 0 : 3;
    }

    private static IReadOnlyList<SelectionGate> CreateTechnologyGates(PocLayout layout)
    {
        return new[]
        {
            new SelectionGate("Target environment support", "pass", ".NET 10 win-x64 external process"),
            new SelectionGate("Official distribution or build path", "pass", "Listed NuGet YamlDotNet 18.1.0 baseline plus an in-tree no-dependency strict challenger"),
            new SelectionGate("Scoped generated data", "pass", layout.PocRoot + " and " + layout.ReportsRoot),
            new SelectionGate("Explicit ignore and isolation", "pass", "Selected Unity project's rooted Library ignore boundary"),
            new SelectionGate("Security and runtime side effects", "pass", "Restore-only NuGet access; runtime has no network or credential capability"),
            new SelectionGate("Repeatable setup and removal", "pass", "Locked restore, deterministic run ID, exact-path cleanup scripts"),
            new SelectionGate("Clear integration boundary", "pass", "Both candidates implement the ResDB-owned event adapter; YamlDotNet types remain inside YamlDotNetEventAdapter"),
            new SelectionGate("Advantage over current baseline", "defer", "Correctness and multidimensional resource evidence require budget review")
        };
    }

    private static IReadOnlyList<AnomalyRecord> ClassifyAnomalies(
        EnvironmentSnapshot environment,
        IReadOnlyList<ParseMeasurement> large,
        IReadOnlyList<ParseMeasurement> cancellation,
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

        foreach (var value in large.Where(item => item.RetainedScalarUtf16PayloadBytes >= 170_000))
        {
            anomalies.Add(new AnomalyRecord(
                "warning",
                "candidate_materializes_large_scalar",
                value.Candidate + " retains a large Scalar payload. Its UTF-16 payload boundary, process allocation, peak memory, after-GC LOH snapshots, and drain values require reviewed budget comparison.",
                value.Candidate + "/" + value.Name));
        }

        foreach (var value in cancellation.Where(item =>
                     item.CancellationObserved && item.CancellationLatencyMicroseconds.HasValue))
        {
            anomalies.Add(new AnomalyRecord(
                "outlier",
                "candidate_cancellation_event_boundary",
                value.Candidate + " observed cancellation after its candidate-specific checkpoint; the measured latency must be reviewed before budgets are locked.",
                value.Candidate + "/" + value.Name));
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
