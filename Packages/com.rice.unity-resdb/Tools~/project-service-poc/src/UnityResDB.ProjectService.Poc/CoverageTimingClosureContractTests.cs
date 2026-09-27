using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class CoverageTimingClosureContractTests
{
    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var fixtures = new List<ContractFixtureResult>();
        fixtures.AddRange(FullRebuildV1ContractTests.RunFocused(paths));
        fixtures.AddRange(IndexJobPhaseTimingContractTests.RunFocused(paths));
        fixtures.Add(RunOne(
            "automatic_scoped_coverage_transitions_retain_policy",
            () => AutomaticScopedCoverageTransitionsRetainPolicy(paths)));
        return fixtures;
    }

    private static ContractFixtureResult RunOne(string name, Action action)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            action();
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                true,
                stopwatch.ElapsedTicks * 1_000_000L / System.Diagnostics.Stopwatch.Frequency,
                null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                stopwatch.ElapsedTicks * 1_000_000L / System.Diagnostics.Stopwatch.Frequency,
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void AutomaticScopedCoverageTransitionsRetainPolicy(
        ProjectServicePaths paths)
    {
        var firstObserver = new RecordingObserver();
        using var first = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "coverage-transition-first",
            firstObserver,
            deferLargeYaml: true,
            commandIdentity: SourceEpochWorkerFastHandoff.CanonicalCommandIdentity);
        first.AddIdentityOnly("Assets/Generated.cs", GuidFor(1));
        first.AddOrdinaryYaml("Assets/Generated.asset", GuidFor(2), GuidFor(1));
        first.AddLargeYaml("Assets/Generated.unity", GuidFor(3), GuidFor(1));
        var firstRun = first.RunFullRebuild(firstObserver);
        Require(firstRun.Published &&
            first.Handoff.CommandIdentity == SourceEpochWorkerFastHandoff.CanonicalCommandIdentity &&
            first.Handoff.CoveragePolicyIdentity ==
                SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity,
            "The canonical scoped transition did not publish its policy identity.");
        var firstActive = first.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The first scoped transition has no active generation.");
        Require(firstActive.CoverageSchema == Aggregator.AggregatorDatabase.ScopedCoverageSchema,
            "The first scoped transition downgraded its coverage schema.");
        Require(firstObserver.RouteOwners.Contains(IndexWorkerProductionRouteOwners.DeferredLargeYaml) &&
                !firstObserver.RouteOwners.Contains(IndexWorkerProductionRouteOwners.LargeYamlV4),
            "The deferred large YAML crossed the full rebuild provider route.");

        var secondObserver = new RecordingObserver();
        using var second = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "coverage-transition-second",
            secondObserver,
            deferLargeYaml: true,
            commandIdentity: SourceEpochWorkerFastHandoff.CanonicalCommandIdentity);
        second.AddIdentityOnly("Assets/Generated.cs", GuidFor(1));
        second.AddOrdinaryYaml("Assets/Generated.asset", GuidFor(2), GuidFor(1));
        second.AddLargeYaml("Assets/Generated.unity", GuidFor(3), GuidFor(1));
        var secondRun = second.RunFullRebuild(secondObserver);
        var secondActive = second.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The second scoped transition has no active generation.");
        Require(secondRun.Published &&
            secondActive.CoverageSchema == Aggregator.AggregatorDatabase.ScopedCoverageSchema &&
            secondActive.Generation != firstActive.Generation,
            "Automatic maintenance transition replaced the active policy with an older schema.");

        var clock = new DeterministicClock();
        var timer = IndexJobPhaseTimer.TryStart(
            IndexJobPhaseTimingContract.WorkerPhases,
            clock) ?? throw new InvalidOperationException(
                "The deterministic Fast Worker phase timer did not start.");
        var boundaries = new FastWorkerPhaseBoundaries(timer);
        var production = new RecordingObserver();
        using var timingFixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "coverage-timing-boundaries",
            production,
            commandIdentity: SourceEpochWorkerFastHandoff.CanonicalCommandIdentity,
            deferLargeYaml: true);
        timingFixture.AddIdentityOnly("Assets/Timing.cs", GuidFor(11));
        var timingRun = timingFixture.RunFullRebuild(
            new FastWorkerProductionPhaseObserver(production, boundaries),
            new FastWorkerPublicationPhaseObserver(boundaries),
            clock: clock);
        Require(timingRun.Published,
            "The deterministic production timing fixture did not publish.");
        boundaries.EnterTerminalWriteCleanup();
        var snapshot = timer.Stop() ?? throw new InvalidOperationException(
            "The deterministic Fast Worker phase timer did not stop.");
        Require(snapshot.Phases.All(value => value.Entered && value.Completed) &&
                snapshot.TotalDurationTicks == snapshot.Phases.Sum(value => value.DurationTicks),
            "Fast Worker timing did not record every Coordinator boundary exactly once.");
    }

    private static string GuidFor(int value) =>
        value.ToString("x8") + new string('a', 24);

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class RecordingObserver : ISourceEpochProductionObserver
    {
        public List<string> RouteOwners { get; } = new();

        public void Observe(SourceEpochProductionObservation observation)
        {
            if (observation.Phase == SourceEpochProductionPhases.RouteCompleted &&
                observation.RouteOwner != null)
            {
                RouteOwners.Add(observation.RouteOwner);
            }
        }
    }

    private sealed class DeterministicClock : IIndexJobMonotonicClock
    {
        public long Frequency => 1_000_000;

        public long GetTimestamp() => 0;
    }
}
