#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static partial class StartupPrefixDiagnosticsContractTests
{
    private static void ResourceSamples(ProjectServicePaths parent)
    {
        using var opt = new OptIn(true);
        using var fixture = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "resource-samples");
        using var diagnostics = Create(fixture, Handoff(fixture));
        var input = new CollectionInput(fixture.Paths, "resource-samples"); input.Add("One.cs", 1);
        var record = input.Scan(input.Capture(), null).Single();
        var expected = Enumerable.Range(0, 12).Concat(Enumerable.Range(28, 12))
            .Select(i => $"Assets/Sample{i:D2}.asset").Order(StringComparer.Ordinal).ToArray();
        var processed = 0;
        // Complete in reverse path order. Slowest and largest sets are disjoint.
        for (var i = 39; i >= 0; i--)
        {
            var work = diagnostics.BeginTraversalRoute(record with { LogicalPath = $"Assets/Sample{i:D2}.asset" },
                IndexWorkerProductionRouteOwners.OrdinaryYaml)!;
            work.SourceBytes = i + 1; work.ExecutionMicroseconds = 100 - i; work.ElapsedTicks = 1000;
            work.ParserEventCount = 20; work.ScalarCount = 8; work.ProjectedEventCount = 20;
            diagnostics.FinishTraversalRoute(work, true);
            diagnostics.CommitTraversalProgress(++processed, 43, work);
        }
        var failed = diagnostics.BeginTraversalRoute(record with { LogicalPath = "Assets/Failed.asset" },
            IndexWorkerProductionRouteOwners.OrdinaryYaml)!;
        failed.ExecutionMicroseconds = long.MaxValue;
        diagnostics.FinishTraversalRoute(failed, false);
        var uncommitted = diagnostics.BeginTraversalRoute(record with { LogicalPath = "Assets/Uncommitted.asset" },
            IndexWorkerProductionRouteOwners.OrdinaryYaml)!;
        uncommitted.SourceBytes = long.MaxValue;
        diagnostics.FinishTraversalRoute(uncommitted, true);
        var inflight = diagnostics.BeginTraversalRoute(record with { LogicalPath = "Assets/Inflight.asset" },
            IndexWorkerProductionRouteOwners.OrdinaryYaml)!;
        var snapshot = diagnostics.Snapshot(SourceEpochOutcome.Cancelled, "bounded-test", processed, 43);
        Require(!snapshot.SnapshotInvalid() && snapshot.ResourceSamples.Count == 24 &&
            snapshot.ResourceSamples.Select(v => v.LogicalPath).Order(StringComparer.Ordinal).SequenceEqual(expected),
            "Top resource sets grew, lost ranking or included failed/inflight/uncommitted work.");
        Require((snapshot with { ResourceSamples = snapshot.ResourceSamples.Concat(snapshot.ResourceSamples.Take(1)).ToArray() }).SnapshotInvalid() &&
            (snapshot with { Schema = "resdb-startup-prefix-diagnostics-v1" }).SnapshotInvalid(),
            "Invalid sample capacity or old schema was admitted as v2.");
        diagnostics.FinishTraversalRoute(inflight, false);

        using var ties = Create(fixture, Handoff(fixture));
        for (var i = 19; i >= 0; i--)
        {
            var work = ties.BeginTraversalRoute(record with { LogicalPath = $"Assets/Tie{i:D2}.asset" },
                IndexWorkerProductionRouteOwners.OrdinaryYaml)!;
            work.SourceBytes = 1; work.ExecutionMicroseconds = 1;
            ties.FinishTraversalRoute(work, true);
            ties.CommitTraversalProgress(20 - i, 20, work);
        }
        var tieSamples = ties.Snapshot(SourceEpochOutcome.Converged, "", 20, 20).ResourceSamples;
        Require(tieSamples.Select(v => v.LogicalPath).SequenceEqual(
            Enumerable.Range(0, 12).Select(i => $"Assets/Tie{i:D2}.asset")),
            "Equal-ranked samples depended on concurrent completion order or union was not deduplicated.");
    }

    private static void ProviderAttribution()
    {
        const string header = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &21\nMaterial:\n";
        const string reference = "{fileID: 21, guid: 11111111111111111111111111111111, type: 2}";
        var sparse = header + "  m_SavedProperties:\n    m_Colors:\n      data: " + reference +
            "\n      data: [1, 2, 3]\n    m_Floats: [1, 2]\n    m_Ints: [1]\n  actual: " + reference + "\n";
        foreach (var yaml in new[] { sparse, header + "  a: " + reference + "\n  b: " + reference + "\n",
            header + "  a: 1\n  a: 2\n", header + "  a: {fileID: [1], guid: abc}\n" })
        {
            var off = Execute(yaml, false, CancellationToken.None);
            var on = Execute(yaml, true, CancellationToken.None);
            Require(off.Output == on.Output && off.Run.Diagnostics == null && on.Run.Diagnostics is { ParserEventCount: > 0 },
                "Opt-in attribution changed Provider Facts, diagnostics, failure or terminal messages.");
        }
        var result = Execute(sparse, true, CancellationToken.None).Run;
        var counters = result.Diagnostics!;
        var parserSummary = new Provider.YamlDotNetUnitySyntaxParser().Parse(
            new StringReader(sparse), null, CancellationToken.None).Summary!;
        Require(result.Success && result.FactCount == 1 && counters.ReferenceCandidateFieldCount == 3 &&
            counters.ParserEventCount == parserSummary.EventCount && counters.ScalarCount == parserSummary.ScalarCount &&
            counters.ProjectedEventCount + counters.SuppressedEventCount == counters.ParserEventCount &&
            counters.SuppressedEventCount > 0 && counters.DocumentCount == 1 && counters.ClassIds.SequenceEqual(new long[] { 21 }),
            "Parser counters counted a second traversal, suppressed reference, or lost validated class identity.");
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        var cancelOff = Execute(sparse, false, cancelled.Token);
        var cancelOn = Execute(sparse, true, cancelled.Token);
        Require(cancelOff.Output == cancelOn.Output && !cancelOn.Run.Success && cancelOn.Run.FailureCode == "cancelled",
            "Diagnostic counter changed cancellation failure/terminal semantics.");
        var documents = new StringBuilder("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
        for (var i = 1; i <= 12; i++) documents.Append($"--- !u!{i} &{i}\nGameObject:\n  m_Name: Sample\n");
        var many = Execute(documents.ToString(), true, CancellationToken.None).Run;
        Require(many.Success && many.Diagnostics is { DocumentCount: 12, ClassIds.Count: 8, ClassIdsTruncated: true },
            "Per-resource class identities were unbounded or truncation was hidden.");

        static (Provider.UnityYamlProviderRunResult Run, string Output) Execute(string yaml, bool enabled, CancellationToken token)
        {
            var messages = new List<Provider.ProviderFileMessage>();
            var errors = new List<Provider.ReferenceDiagnostic>();
            var provider = enabled ? new Provider.UnityYamlReferenceProvider(new Provider.UnityYamlProviderDiagnostics())
                : new Provider.UnityYamlReferenceProvider();
            var run = provider.Execute(new StringReader(yaml), "attribution", "Assets/Attribution.mat",
                "22222222222222222222222222222222", new(128, 1_000_000), messages.Add, errors.Add, token);
            return (run, JsonSerializer.Serialize(new
            {
                Run = run with { Diagnostics = null },
                Messages = messages.Select(m => new { Type = m.GetType().Name, Value = JsonSerializer.SerializeToElement(m, m.GetType()) }),
                Errors = errors
            }));
        }
    }

    private static void ResourceCostBoundaries()
    {
        var work = new StartupRouteWork();
        // Deliberately disable aggregate measurement. Resource attribution must
        // still work, without deriving deltas from concurrent global counters.
        long tick = 0;
        var phases = new OrdinaryYamlPhaseMeasurement(new(false), () => tick, work);
        using (phases.BeginProviderCore())
        {
            tick = 10;
            using (phases.BeginBridgePublication()) tick = 30;
            tick = 80;
        }
        using (phases.BeginIdentityMetaFinalization()) tick = 100;
        Require(work.ProviderCoreTicks == 60 && work.BridgePublicationTicks == 20 && work.IdentityMetaFinalizationTicks == 20,
            "Resource cost boundaries mixed nested Bridge time or required aggregate measurement.");
        var off = new OrdinaryYamlPhaseMeasurement(new(false), () => throw new Exception("unexpected clock"));
        using (off.BeginProviderCore()) { }
        var metrics = new IndexWorkerRuntimeMetrics { DiagnosticRouteWork = new AsyncLocal<StartupRouteWork?>() };
        metrics.DiagnosticRouteWork.Value = work;
        metrics.RecordOrdinaryProviderSourceRead(101, 7);
        Require(work.ReadBytes == 101 && work.SourceReadMicroseconds == 7,
            "Source read timing did not remain bound to the current route.");
    }
}
#endif
