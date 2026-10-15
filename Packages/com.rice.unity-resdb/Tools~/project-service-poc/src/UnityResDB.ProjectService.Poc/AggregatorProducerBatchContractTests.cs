using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Aggregator = Rice.UnityResDB.FactAggregator;
using StableReader = Rice.UnityResDB.StableReader;
using Microsoft.Data.Sqlite;
using RiceWithoutIce.UnityResDB.Editor;

#if RESDB_PROVIDER_VALIDATION_HARNESS
namespace Rice.UnityResDB.ProjectService;

internal sealed record AggregatorProducerBatchSample(
    string Label,
    bool Grouped,
    string LogicalContentSha256,
    long AssetCount,
    long EdgeCount,
    long IdentityRouteCount,
    long OrdinaryRouteCount,
    long CandidateBuildInclusiveMicroseconds,
    long EndToEndInclusiveMicroseconds,
    long ProviderExecutionInclusiveMicroseconds,
    long ProviderBridgePublicationInclusiveMicroseconds,
    long BackpressureWaitCount,
    long BackpressureWaitInclusiveMicroseconds,
    long DrainWaitCount,
    long DrainWaitInclusiveMicroseconds,
    long WriterInclusiveMicroseconds,
    long TransactionCount,
    long TransactionInclusiveMicroseconds,
    long CommitCount,
    long CommitInclusiveMicroseconds,
    Aggregator.AggregatorBatchMetrics Batches,
    Aggregator.AggregatorProducerBatchMetrics Producer,
    Aggregator.AggregatorResourceMeasurement Resources,
    AggregatorProducerCriticalPathSample CriticalPath);

internal sealed record AggregatorProducerBatchEvidence(
    IReadOnlyList<AggregatorProducerBatchSample> Samples,
    double CommitImprovementPercent,
    double CandidateImprovementPercent,
    double PairOneCandidateImprovementPercent,
    double PairTwoCandidateImprovementPercent,
    string MeasurementLimitations,
    string AdoptionRecommendation);

internal sealed record AggregatorProducerCostAttributionReport(
    string Schema,
    string RepositoryIdentity,
    string RunId,
    string SourceSnapshotSha256,
    string Status,
    string PartialReason,
    int ExpectedSampleCount,
    int CompletedSampleCount,
    IReadOnlyList<AggregatorProducerBatchSample> Samples,
    AggregatorProducerCostAttributionAggregate? Aggregate,
    AggregatorProducerCriticalPathAggregate? CriticalPath);

internal sealed record AggregatorProducerCostAttributionAggregate(
    double CommitImprovementPercent,
    double CandidateImprovementPercent,
    double PairOneCandidateImprovementPercent,
    double PairTwoCandidateImprovementPercent,
    string MeasurementLimitations,
    string AdoptionRecommendation);

internal sealed record AggregatorProducerCostAttributionBinding(
    string RepositoryIdentity,
    string SourceSnapshotSha256);

internal sealed record AggregatorProducerCriticalPathInterval(
    string Owner,
    string Name,
    string Measurement,
    long? StartMicroseconds,
    long? EndMicroseconds,
    long? DurationMicroseconds,
    long? Count,
    string CandidateRelationship,
    string Reason);

internal sealed record AggregatorProducerBlockingObservation(
    string Owner,
    string Name,
    string Measurement,
    long Count,
    long DurationMicroseconds,
    string Outcome,
    string CausalAttribution);

internal sealed record AggregatorProducerCriticalPathSample(
    string Label,
    bool Grouped,
    long CandidateWallMicroseconds,
    IReadOnlyList<AggregatorProducerCriticalPathInterval> Intervals,
    IReadOnlyList<AggregatorProducerBlockingObservation> Blocking,
    string ObservedConclusion,
    string MissingObservation);

internal sealed record AggregatorProducerCriticalPathAggregate(
    string CriticalPathConclusion,
    string ObservationBoundary,
    string Recommendation);

internal sealed record AggregatorProducerCriticalPathReport(
    string Schema,
    string RepositoryIdentity,
    string RunId,
    string SourceSnapshotSha256,
    string Status,
    string PartialReason,
    int ExpectedSampleCount,
    int CompletedSampleCount,
    IReadOnlyList<AggregatorProducerCriticalPathSample> Samples,
    AggregatorProducerCriticalPathAggregate? Aggregate);

internal sealed record TailBarrierPredicateObservation(
    string Name,
    long Expected,
    long Actual,
    bool Passed);

internal sealed record TailBarrierAttributionEvidence(
    IReadOnlyList<TailBarrierPredicateObservation> Predicates,
    string InputMessageOrder,
    string ProducerBatchOrder,
    string AggregatorSemantics,
    string FirstMismatch);

internal sealed record ProducerMetricsClosureEvidence(
    long AssetCount,
    long CatalogCompletionCount,
    long LifecycleCommitCount,
    long CommittedWriterBatchCount,
    long PublishedProducerBatchCount,
    long PublishedLogicalMessageCount);

internal sealed class AggregatorProducerCriticalPathCapture :
    ISourceEpochProductionObserver,
    ISourceEpochWorkerPublicationObserver,
    IDisposable
{
    private readonly Stopwatch stopwatch = Stopwatch.StartNew();
    private readonly object sync = new();
    private readonly Dictionary<string, (string Owner, long Start)> routes =
        new(StringComparer.Ordinal);
    private readonly List<(string Owner, long Start, long End)> completedRoutes = new();
    private long? candidateStart;
    private long? candidateEnd;
    private long? publicationStart;
    private long? publicationEnd;

    public void Observe(SourceEpochProductionObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        var now = ElapsedMicroseconds(stopwatch);
        lock (sync)
        {
            switch (observation.Phase)
            {
                case SourceEpochProductionPhases.AggregatorStarted:
                    candidateStart ??= now;
                    break;
                case SourceEpochProductionPhases.AggregatorCompleted:
                    candidateEnd ??= now;
                    break;
                case SourceEpochProductionPhases.RouteStarting:
                    if (!string.IsNullOrWhiteSpace(observation.LogicalPath) &&
                        !string.IsNullOrWhiteSpace(observation.RouteOwner))
                    {
                        routes[observation.LogicalPath] =
                            (observation.RouteOwner, now);
                    }
                    break;
                case SourceEpochProductionPhases.RouteCompleted:
                    if (!string.IsNullOrWhiteSpace(observation.LogicalPath) &&
                        routes.Remove(observation.LogicalPath, out var route))
                    {
                        completedRoutes.Add((route.Owner, route.Start, now));
                    }
                    break;
            }
        }
    }

    public void BeforePublish(string receiptPath, string receiptSha256)
    {
        _ = receiptPath;
        _ = receiptSha256;
        lock (sync)
        {
            publicationStart ??= ElapsedMicroseconds(stopwatch);
        }
    }

    public void AfterCommit(Aggregator.PublishedGeneration published)
    {
        _ = published;
        lock (sync)
        {
            publicationEnd ??= ElapsedMicroseconds(stopwatch);
        }
    }

    public AggregatorProducerCriticalPathSample Capture(
        string label,
        bool grouped,
        AggregatorProducerBatchSample sample)
    {
        lock (sync)
        {
            var candidate = candidateStart.HasValue && candidateEnd.HasValue
                ? (Start: candidateStart.Value, End: candidateEnd.Value)
                : ((long Start, long End)?)null;
            var intervals = new List<AggregatorProducerCriticalPathInterval>();
            if (candidate.HasValue)
            {
                intervals.Add(new AggregatorProducerCriticalPathInterval(
                    "candidate", "candidate_build", "observed",
                    candidate.Value.Start, candidate.Value.End,
                    candidate.Value.End - candidate.Value.Start, 1,
                    "candidate_envelope", "AggregatorStarted to AggregatorCompleted observer envelope."));
            }
            else
            {
                intervals.Add(new AggregatorProducerCriticalPathInterval(
                    "candidate", "candidate_build", "unavailable",
                    null, null, null, null, "unavailable",
                    "Candidate interval boundaries were not exposed by the observer."));
            }

            foreach (var owner in completedRoutes.Select(value => value.Owner).Distinct(StringComparer.Ordinal))
            {
                var ranges = Merge(completedRoutes
                    .Where(value => string.Equals(value.Owner, owner, StringComparison.Ordinal))
                    .Select(value => (value.Start, value.End)));
                var first = ranges[0];
                var last = ranges[^1];
                var overlap = candidate.HasValue
                    ? Duration(Intersect(ranges, new[] { (candidate.Value.Start, candidate.Value.End) }))
                    : (long?)null;
                intervals.Add(new AggregatorProducerCriticalPathInterval(
                    owner, "route_production", "observed",
                    first.Start, last.End, Duration(ranges), completedRoutes.Count(value =>
                        string.Equals(value.Owner, owner, StringComparison.Ordinal)),
                    overlap.HasValue ? (overlap.Value > 0 ? "overlaps_candidate" : "outside_candidate") : "unavailable",
                    "Route start/complete observer envelopes are unioned per owner; concurrent route time is not summed."));
            }

            AddOptionalInterval(intervals, "publication", "publication", publicationStart,
                publicationEnd, candidate, "BeforePublish to AfterCommit observer envelope.");
            AddUnavailable(intervals, "writer", "writer_dequeue_start_finish",
                sample.WriterInclusiveMicroseconds,
                "Writer dequeue/start/finish boundaries are not exposed by the Harness observer.");
            AddUnavailable(intervals, "transaction", "transaction_commit",
                sample.TransactionInclusiveMicroseconds,
                "Transaction and commit boundary timestamps are not exposed by the Harness observer.");
            AddUnavailable(intervals, "drain", "drain_wait",
                sample.DrainWaitInclusiveMicroseconds,
                "Drain wait count/duration is aggregated without an interval boundary observer.");

            var blocking = new List<AggregatorProducerBlockingObservation>
            {
                new("producer_queue", "backpressure_wait", "count_duration_only",
                    sample.BackpressureWaitCount, sample.BackpressureWaitInclusiveMicroseconds,
                    sample.BackpressureWaitCount > 0 ? "observed_wait_count" : "none_observed",
                    "Queue wait count/duration does not establish a critical-path interval or cause."),
                new("writer", "drain_wait", "count_duration_only",
                    sample.DrainWaitCount, sample.DrainWaitInclusiveMicroseconds,
                    sample.DrainWaitCount > 0 ? "observed_wait_count" : "none_observed",
                    "Drain wait count/duration does not establish a critical-path interval or cause.")
            };
            var conclusion = candidate.HasValue && completedRoutes.Count != 0
                ? "observed_route_candidate_overlap_without_blocking_signal"
                : "missing_observation_prevents_critical_path_decision";
            return new AggregatorProducerCriticalPathSample(
                label, grouped, sample.CandidateBuildInclusiveMicroseconds,
                intervals, blocking, conclusion,
                "Writer dequeue/start/finish, transaction/commit and drain boundaries are unavailable; aggregate durations are retained but not treated as causal intervals.");
        }
    }

    public void Dispose() => stopwatch.Stop();

    private static void AddUnavailable(
        List<AggregatorProducerCriticalPathInterval> intervals,
        string owner,
        string name,
        long duration,
        string reason) => intervals.Add(new AggregatorProducerCriticalPathInterval(
            owner, name, "unavailable", null, null, duration, null,
            "unavailable", reason));

    private static void AddOptionalInterval(
        List<AggregatorProducerCriticalPathInterval> intervals,
        string owner,
        string name,
        long? start,
        long? end,
        (long Start, long End)? candidate,
        string reason)
    {
        var observed = start.HasValue && end.HasValue;
        var overlap = observed && candidate.HasValue
            ? Duration(Intersect(new[] { (start!.Value, end!.Value) },
                new[] { (candidate.Value.Start, candidate.Value.End) }))
            : (long?)null;
        intervals.Add(new AggregatorProducerCriticalPathInterval(
            owner, name, observed ? "observed" : "unavailable", start, end,
            observed ? end - start : null, observed ? 1 : null,
            overlap.HasValue ? (overlap.Value > 0 ? "overlaps_candidate" : "outside_candidate") : "unavailable",
            observed ? reason : "Publication boundaries were not exposed by the observer."));
    }

    private static IReadOnlyList<(long Start, long End)> Merge(
        IEnumerable<(long Start, long End)> values)
    {
        var ordered = values.Where(value => value.End >= value.Start)
            .OrderBy(value => value.Start).ThenBy(value => value.End).ToArray();
        if (ordered.Length == 0) return Array.Empty<(long Start, long End)>();
        var merged = new List<(long Start, long End)> { ordered[0] };
        foreach (var next in ordered.Skip(1))
        {
            var current = merged[^1];
            if (next.Start <= current.End)
                merged[^1] = (current.Start, Math.Max(current.End, next.End));
            else
                merged.Add(next);
        }
        return merged;
    }

    private static IReadOnlyList<(long Start, long End)> Intersect(
        IReadOnlyList<(long Start, long End)> first,
        IReadOnlyList<(long Start, long End)> second)
    {
        var result = new List<(long Start, long End)>();
        foreach (var left in first)
            foreach (var right in second)
            {
                var start = Math.Max(left.Start, right.Start);
                var end = Math.Min(left.End, right.End);
                if (end > start) result.Add((start, end));
            }
        return Merge(result);
    }

    private static long Duration(IEnumerable<(long Start, long End)> values) =>
        values.Sum(value => value.End - value.Start);

    private static long ElapsedMicroseconds(Stopwatch stopwatch) => (long)Math.Round(
        stopwatch.ElapsedTicks * 1_000_000d / Stopwatch.Frequency,
        MidpointRounding.AwayFromZero);
}

internal sealed class AggregatorProducerAttributionProductionObserver :
    ISourceEpochProductionObserver
{
    private readonly AggregatorProducerCriticalPathCapture attribution;
    private readonly ISourceEpochProductionObserver diagnostics;

    public AggregatorProducerAttributionProductionObserver(
        AggregatorProducerCriticalPathCapture attribution,
        ISourceEpochProductionObserver diagnostics)
    {
        this.attribution = attribution;
        this.diagnostics = diagnostics;
    }

    public void Observe(SourceEpochProductionObservation observation)
    {
        attribution.Observe(observation);
        diagnostics.Observe(observation);
    }
}

internal sealed class AggregatorProducerAttributionPublicationObserver :
    ISourceEpochWorkerPublicationObserver
{
    private readonly AggregatorProducerCriticalPathCapture attribution;
    private readonly ISourceEpochWorkerPublicationObserver diagnostics;

    public AggregatorProducerAttributionPublicationObserver(
        AggregatorProducerCriticalPathCapture attribution,
        ISourceEpochWorkerPublicationObserver diagnostics)
    {
        this.attribution = attribution;
        this.diagnostics = diagnostics;
    }

    public void BeforePublish(string receiptPath, string receiptSha256)
    {
        attribution.BeforePublish(receiptPath, receiptSha256);
        diagnostics.BeforePublish(receiptPath, receiptSha256);
    }

    public void AfterCommit(Aggregator.PublishedGeneration published)
    {
        attribution.AfterCommit(published);
        diagnostics.AfterCommit(published);
    }
}

internal static class AggregatorProducerBatchContractTests
{
    private const string CostAttributionSchema =
        "unity-resdb-producer-cost-attribution-v1";
    private const int CostAttributionMaximumBytes = 65536;
    private const string CriticalPathAttributionSchema =
        "unity-resdb-producer-critical-path-attribution-v1";
    private const int CriticalPathAttributionMaximumBytes = 65536;
    public const int ExpectedPrimaryFixtureCount = 8;
    public const int ExpectedBehavioralFixtureCount = 7;
    public const int ExpectedComparisonFixtureCount = 1;
    public const int ExpectedTailBarrierAttributionFixtureCount = 1;
    private const int OrdinaryCount = 512;
    private const int IdentityOnlyCount = 64;
    private static readonly Aggregator.AggregatorProducerBatchSettings Grouped = new(true);
    private static readonly Aggregator.AggregatorProducerBatchSettings Baseline = new(false);
    private static readonly JsonSerializerOptions CostAttributionJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    public static AggregatorProducerBatchEvidence? LastEvidence { get; private set; }
    public static TailBarrierAttributionEvidence? LastTailBarrierAttributionEvidence
    {
        get;
        private set;
    }
    public static ProducerMetricsClosureEvidence? LastProducerMetricsClosureEvidence
    {
        get;
        private set;
    }
    public static AggregatorProducerCriticalPathAggregate? LastCriticalPathEvidence
    {
        get;
        private set;
    }

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        LastEvidence = null;
        LastCriticalPathEvidence = null;
        PrepareV2Configuration(paths);
        return RunCases(new[]
        {
            ("aggregator_producer_batch_production_routes_are_equivalent",
                (Action)(() => ProductionRoutesAreEquivalent(paths, null, null)))
        }.Concat(BehavioralCases(paths)), runId: null);
    }

    public static IReadOnlyList<ContractFixtureResult> RunBehavioralFocused(
        ProjectServicePaths paths,
        string runId)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        LastEvidence = null;
        PrepareV2Configuration(paths);
        return RunCases(BehavioralCases(paths), runId);
    }

    public static IReadOnlyList<ContractFixtureResult> RunMetricsClosureBehavioralFocused(
        ProjectServicePaths paths,
        string runId)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        LastEvidence = null;
        LastProducerMetricsClosureEvidence = null;
        PrepareV2Configuration(paths);
        return RunCases(BehavioralCases(paths, useCommittedWriterBatchMetric: true), runId);
    }

    public static IReadOnlyList<ContractFixtureResult> RunComparisonFocused(
        ProjectServicePaths paths,
        string runId)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        LastEvidence = null;
        PrepareV2Configuration(paths);
        return RunCases(new[]
        {
            ("aggregator_producer_batch_production_routes_are_equivalent",
                (Action)(() => ProductionRoutesAreEquivalent(paths, runId, null)))
        }, runId);
    }

    public static IReadOnlyList<ContractFixtureResult> RunYamlResourceCostComparisonFocused(
        ProjectServicePaths paths,
        string runId)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        PrepareV2Configuration(paths);
        var started = Stopwatch.GetTimestamp();
        try
        {
            var sharedCaseRoot = paths.CreateCaseRoot("yaml-resource-cost-source");
            var sharedSourceRoot = Path.Combine(sharedCaseRoot, "generated-source");
            var samples = new List<AggregatorProducerBatchSample>(4);
            try
            {
                void RunSample(string label, bool legacy, bool materialize)
                {
                    YamlResourceCostExperiment.LegacyCheckpointSampling = legacy;
                    StableReader.YamlResourceCostExperiment.LegacyReaderWorkingSetSampling = legacy;
                    StableReader.YamlResourceCostExperiment.LegacyCompletionBuffer = legacy;
                    try
                    {
                        samples.Add(RunProductionSample(
                            paths, label, grouped: false, sharedSourceRoot, materialize,
                            runId: null));
                    }
                    finally
                    {
                        YamlResourceCostExperiment.LegacyCheckpointSampling = false;
                        StableReader.YamlResourceCostExperiment.LegacyReaderWorkingSetSampling = false;
                        StableReader.YamlResourceCostExperiment.LegacyCompletionBuffer = false;
                    }
                }

                RunSample("pair1-original", legacy: true, materialize: true);
                RunSample("pair1-optimized", legacy: false, materialize: false);
                RunSample("pair2-optimized", legacy: false, materialize: false);
                RunSample("pair2-original", legacy: true, materialize: false);
                var digest = samples[0].LogicalContentSha256;
                Require(samples.All(value => value.LogicalContentSha256 == digest &&
                    value.AssetCount == OrdinaryCount + IdentityOnlyCount &&
                    value.EdgeCount == OrdinaryCount &&
                    value.IdentityRouteCount == IdentityOnlyCount &&
                    value.OrdinaryRouteCount == OrdinaryCount),
                    "YAML resource-cost ABBA changed canonical content or counts.");
                Console.WriteLine(
                    "YAML_RESOURCE_COST_COMPARISON|samples=4|order=original/optimized/optimized/original|" +
                    "producer_batching=disabled|resource_sampling=worker_owned|" +
                    "sampling_limit=interval_plus_scheduler_latency_no_instantaneous_peak_guarantee");
                foreach (var sample in samples)
                {
                    Console.WriteLine(
                        $"YAML_RESOURCE_COST_SAMPLE|label={sample.Label}|" +
                        $"logical_content_sha256={sample.LogicalContentSha256}|" +
                        $"assets={sample.AssetCount}|edges={sample.EdgeCount}|" +
                        $"candidate_build_inclusive_us={sample.CandidateBuildInclusiveMicroseconds}|" +
                        $"end_to_end_inclusive_us={sample.EndToEndInclusiveMicroseconds}|" +
                        $"managed_allocated_bytes={sample.Resources.ManagedAllocatedBytes}|" +
                        $"gen0={sample.Resources.Gen0Collections}|gen1={sample.Resources.Gen1Collections}|" +
                        $"gen2={sample.Resources.Gen2Collections}|" +
                        $"process_peak_working_set_bytes={sample.Resources.ProcessPeakWorkingSetBytes}");
                }
                Console.Out.Flush();
                return new[]
                {
                    new ContractFixtureResult(
                        "yaml_resource_cost_abba_comparison_preserves_canonical_results",
                        true,
                        ElapsedMicroseconds(started),
                        null)
                };
            }
            finally
            {
                if (Directory.Exists(sharedSourceRoot))
                {
                    Directory.Delete(sharedSourceRoot, recursive: true);
                }
            }
        }
        catch (Exception exception)
        {
            YamlResourceCostExperiment.LegacyCheckpointSampling = false;
            StableReader.YamlResourceCostExperiment.LegacyReaderWorkingSetSampling = false;
            StableReader.YamlResourceCostExperiment.LegacyCompletionBuffer = false;
            return new[]
            {
                new ContractFixtureResult(
                    "yaml_resource_cost_abba_comparison_preserves_canonical_results",
                    false,
                    ElapsedMicroseconds(started),
                    exception.ToString().ReplaceLineEndings(" "))
            };
        }
    }

    public static IReadOnlyList<ContractFixtureResult> RunCostAttributionComparisonFocused(
        ProjectServicePaths paths,
        string runId,
        string repositoryIdentity,
        string sourceSnapshotSha256)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        RequireSha256(repositoryIdentity, nameof(repositoryIdentity));
        RequireSha256(sourceSnapshotSha256, nameof(sourceSnapshotSha256));
        LastEvidence = null;
        PrepareV2Configuration(paths);
        var binding = new AggregatorProducerCostAttributionBinding(
            repositoryIdentity,
            sourceSnapshotSha256);
        return RunCases(new[]
        {
            ("aggregator_producer_batch_production_routes_are_equivalent",
                (Action)(() => ProductionRoutesAreEquivalent(paths, runId, binding)))
        }, runId);
    }

    public static IReadOnlyList<ContractFixtureResult> RunTailBarrierAttributionFocused(
        ProjectServicePaths paths,
        string runId)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        LastTailBarrierAttributionEvidence = null;
        PrepareV2Configuration(paths);
        return RunCases(new[]
        {
            ("aggregator_producer_batch_tail_and_barrier_attribution",
                (Action)(() => TailAndBarrierAttribution(paths, runId)))
        }, runId);
    }

    internal static void RecordClosureCase(
        string runId,
        string name,
        string status)
    {
        Console.WriteLine("AGGREGATOR_PRODUCER_CLOSURE|" + string.Join("|", new[]
        {
            "kind=case", "name=" + name, "status=" + status,
            "wait=unknown", "run_id=" + runId
        }));
        Console.Out.Flush();
    }

    private static IEnumerable<(string Name, Action Test)> BehavioralCases(
        ProjectServicePaths paths,
        bool useCommittedWriterBatchMetric = false) => new (string Name, Action Test)[]
        {
            ("aggregator_producer_batch_bounds_and_pending_are_preserved",
                () => BoundsAndPendingArePreserved(paths)),
            ("aggregator_producer_batch_capacity_backpressure_is_bounded",
                () => CapacityBackpressureIsBounded(paths)),
            ("aggregator_producer_batch_tail_and_barrier_order_are_preserved",
                () => TailAndBarrierOrderArePreserved(
                    paths, useCommittedWriterBatchMetric)),
            ("aggregator_producer_batch_cancellation_is_fail_closed",
                () => CancellationIsFailClosed(paths)),
            ("aggregator_producer_batch_writer_failure_rolls_back",
                () => WriterFailureRollsBack(paths)),
            ("aggregator_producer_batch_provider_failure_retains_reason",
                () => ProviderFailureRetainsReason(paths)),
            ("aggregator_producer_batch_writer_never_waits_in_transaction",
                () => WriterNeverWaitsInTransaction(paths))
        };

    private static IReadOnlyList<ContractFixtureResult> RunCases(
        IEnumerable<(string Name, Action Test)> cases,
        string? runId)
    {
        var results = new List<ContractFixtureResult>();
        foreach (var testCase in cases)
        {
            if (runId != null)
                RecordClosureCase(runId, testCase.Name, "starting");
            var result = RunOne(testCase.Name, testCase.Test);
            results.Add(result);
            if (runId != null)
                RecordClosureCase(runId, testCase.Name, result.Passed ? "passed" : "failed");
            if (!result.Passed)
            {
                break;
            }
        }
        return results;
    }

    private static ContractFixtureResult RunOne(string name, Action test)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            test();
            return new ContractFixtureResult(name, true, ElapsedMicroseconds(started), null);
        }
        catch (Exception exception)
        {
            return new ContractFixtureResult(name, false, ElapsedMicroseconds(started),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void ProductionRoutesAreEquivalent(
        ProjectServicePaths paths,
        string? runId,
        AggregatorProducerCostAttributionBinding? costAttribution)
    {
        Require(!Aggregator.AggregatorProducerBatchExperiment.Current.Enabled,
            "The production Aggregator producer-batch default is not disabled.");
        Require(Aggregator.AggregatorBatchFillExperiment.Current.MaximumWaitMilliseconds == 0,
            "The production Aggregator fill-window default is not zero.");
        var sharedCaseRoot = paths.CreateCaseRoot(
            "aggregator-producer-batch-production-source");
        var sharedSourceRoot = Path.Combine(sharedCaseRoot, "generated-source");
        try
        {
            var samples = new List<AggregatorProducerBatchSample>(4);
            void RetainCompletedSample(AggregatorProducerBatchSample sample)
            {
                samples.Add(sample);
                if (costAttribution != null && runId != null)
                {
                    WriteCostAttributionReport(
                        paths,
                        runId,
                        costAttribution,
                        samples,
                        aggregate: null,
                        criticalPath: null,
                        status: "partial",
                        partialReason: $"completed_prefix_{samples.Count}_of_4");
                }
            }

            RunProductionSample(paths, "pair1-baseline", false, sharedSourceRoot, true,
                runId, RetainCompletedSample);
            RunProductionSample(paths, "pair1-grouped", true, sharedSourceRoot, false,
                runId, RetainCompletedSample);
            RunProductionSample(paths, "pair2-grouped", true, sharedSourceRoot, false,
                runId, RetainCompletedSample);
            RunProductionSample(paths, "pair2-baseline", false, sharedSourceRoot, false,
                runId, RetainCompletedSample);
            var expectedDigest = samples[0].LogicalContentSha256;
            Require(samples.All(sample =>
                    sample.LogicalContentSha256 == expectedDigest &&
                    sample.AssetCount == OrdinaryCount + IdentityOnlyCount &&
                    sample.EdgeCount == OrdinaryCount &&
                    sample.IdentityRouteCount == IdentityOnlyCount &&
                    sample.OrdinaryRouteCount == OrdinaryCount),
                "Baseline and grouped production routes changed canonical content or counts.");
            Require(samples.Where(value => value.Grouped).All(value =>
                    value.Producer.Enabled &&
                    value.Batches.ConfiguredFillWindowMicroseconds == 0 &&
                    value.Batches.CollectionWaitCount == 0 &&
                    value.Producer.PeakBufferedLogicalMessageCount <=
                        value.Producer.LogicalMessageLimit &&
                    value.Producer.QueueHighWaterLogicalMessages <=
                        value.Producer.LogicalMessageLimit &&
                    value.Producer.InFlightHighWaterLogicalMessages <=
                        value.Producer.LogicalMessageLimit) &&
                samples.Where(value => !value.Grouped).All(value =>
                    !value.Producer.Enabled &&
                    value.Batches.ConfiguredFillWindowMicroseconds == 0),
                "The measured samples did not retain the scoped producer mode or bounds.");
            foreach (var sample in samples)
            {
                RequireBatchBounds(sample.Batches, 32,
                    Aggregator.AggregatorTransactionBatchPolicy.HardMaximumWorkBytes);
                Require(sample.ProviderExecutionInclusiveMicroseconds >=
                        sample.ProviderBridgePublicationInclusiveMicroseconds,
                    "Provider inclusive time was smaller than nested bridge publication time.");
            }

            var baseline = samples.Where(value => !value.Grouped).ToArray();
            var grouped = samples.Where(value => value.Grouped).ToArray();
            var commitImprovement = Improvement(
                baseline.Sum(value => value.CommitCount),
                grouped.Sum(value => value.CommitCount));
            var candidateImprovement = Improvement(
                baseline.Sum(value => value.CandidateBuildInclusiveMicroseconds),
                grouped.Sum(value => value.CandidateBuildInclusiveMicroseconds));
            var pairOneImprovement = Improvement(
                samples[0].CandidateBuildInclusiveMicroseconds,
                samples[1].CandidateBuildInclusiveMicroseconds);
            var pairTwoImprovement = Improvement(
                samples[3].CandidateBuildInclusiveMicroseconds,
                samples[2].CandidateBuildInclusiveMicroseconds);
            var recommend = grouped.Sum(value => value.CommitCount) <
                    baseline.Sum(value => value.CommitCount) &&
                pairOneImprovement > 0 && pairTwoImprovement > 0 &&
                candidateImprovement > 0;
            LastEvidence = new AggregatorProducerBatchEvidence(
                samples,
                commitImprovement,
                candidateImprovement,
                pairOneImprovement,
                pairTwoImprovement,
                "Generated immutable source only; process working-set/private-byte peaks and GC-wide allocation counters include unrelated process activity and do not measure retained batch-object memory. Candidate/end-to-end and Provider/bridge intervals are inclusive and nested. Two fixed ABBA pairs do not prove a real-project <=600-second result.",
                recommend
                    ? "adopt_producer_batching_for_separate_activation_review; commits and candidate time improved in both fixed pairs, subject to real Full Rebuild acceptance."
                    : "do_not_adopt_from_this_experiment; candidate benefit was weak, negative, or inconsistent even if commits decreased.");
            LastCriticalPathEvidence = new AggregatorProducerCriticalPathAggregate(
                samples.Any(value => value.CriticalPath.ObservedConclusion ==
                    "missing_observation_prevents_critical_path_decision")
                    ? "missing_observation_prevents_critical_path_decision"
                    : "observed_overlap_without_blocking_signal",
                "Route, candidate and publication boundaries are observed through Harness ownership observers; writer dequeue/start/finish, transaction/commit and drain boundaries are unavailable.",
                "defer_optimization_until_owned writer/transaction/drain interval boundaries are instrumented or real-project evidence is authorized.");
            if (costAttribution != null && runId != null)
            {
                WriteCostAttributionReport(
                    paths,
                    runId,
                    costAttribution,
                    samples,
                    new AggregatorProducerCostAttributionAggregate(
                        LastEvidence.CommitImprovementPercent,
                        LastEvidence.CandidateImprovementPercent,
                        LastEvidence.PairOneCandidateImprovementPercent,
                        LastEvidence.PairTwoCandidateImprovementPercent,
                        LastEvidence.MeasurementLimitations,
                        LastEvidence.AdoptionRecommendation),
                    LastCriticalPathEvidence,
                    status: "complete",
                    partialReason: "none");
            }
        }
        finally
        {
            if (Directory.Exists(sharedSourceRoot))
            {
                Directory.Delete(sharedSourceRoot, recursive: true);
            }
        }
    }

    internal static AggregatorProducerBatchSample RunProductionSample(
        ProjectServicePaths paths,
        string label,
        bool grouped,
        string sharedSourceRoot,
        bool materializeSource,
        string? runId,
        Action<AggregatorProducerBatchSample>? completedSample = null,
        Action<Aggregator.StagingDatabaseSnapshot>? databaseObserved = null)
    {
        using var recorder = runId == null ? null :
            new AggregatorTimeoutDiagnosticsContractTests.DiagnosticRecorder(runId, label);
        using var attribution = runId == null ? null :
            new AggregatorProducerCriticalPathCapture();
        recorder?.Record("manifest", "running", "sample_start;wait=unknown");
        ISourceEpochProductionObserver productionObserver = recorder == null
            ? NullSourceEpochProductionObserver.Instance
            : new AggregatorProducerAttributionProductionObserver(
                attribution!,
                new AggregatorTimeoutDiagnosticsContractTests.DiagnosticProductionObserver(recorder));
        ISourceEpochWorkerPublicationObserver publicationObserver = recorder == null
            ? NullSourceEpochWorkerPublicationObserver.Instance
            : new AggregatorProducerAttributionPublicationObserver(
                attribution!,
                new AggregatorTimeoutDiagnosticsContractTests.DiagnosticPublicationObserver(recorder));
        using var producerScope = Aggregator.AggregatorProducerBatchExperiment.Push(
            grouped ? Grouped : Baseline);
        using var fillScope = Aggregator.AggregatorBatchFillExperiment.Push(
            Aggregator.AggregatorBatchFillSettings.Default);
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "producer-batch-" + label,
            productionObserver,
            deferLargeYaml: true,
            requireCompleteCandidate: true,
            commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity,
            productionSourceRoot: sharedSourceRoot,
            externalSourceIsSynthetic: true);
        if (materializeSource)
        {
            for (var index = 0; index < OrdinaryCount; index++)
            {
                fixture.AddOrdinaryYaml(
                    $"Assets/Data/Ordinary-{index.ToString("D3", CultureInfo.InvariantCulture)}.asset",
                    GuidFor(index + 1),
                    GuidFor(((index + 17) % (OrdinaryCount + IdentityOnlyCount)) + 1));
            }
            for (var index = 0; index < IdentityOnlyCount; index++)
            {
                fixture.AddIdentityOnly(
                    $"Assets/Code/Identity-{index.ToString("D3", CultureInfo.InvariantCulture)}.cs",
                    GuidFor(OrdinaryCount + index + 1));
            }
        }

        FastFullRebuildRunResult run;
        try
        {
            run = fixture.RunFullRebuild(
                productionObserver: productionObserver,
                publicationObserver: publicationObserver);
        }
        catch (Exception exception)
        {
            recorder?.Record("failed", "failed", exception.GetType().Name);
            throw;
        }
        Require(run.Outcome == SourceEpochOutcome.Converged && run.Published &&
                run.CandidateStatus == "valid_complete",
            "The generated production workload did not converge and publish: " +
            $"label={label};outcome={run.Outcome};reason={run.Reason};published={run.Published}.");
        var active = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The generated production sample did not publish an active generation.");
        var database = Aggregator.AggregatorDatabase.Inspect(active.DatabasePath);
        databaseObserved?.Invoke(database);
        var metrics = run.WorkerMetrics ?? throw new InvalidOperationException(
            "The generated production sample did not retain Worker metrics.");
        var batches = metrics.Aggregator.BatchMetrics ?? throw new InvalidOperationException(
            "The generated production sample did not retain transaction metrics.");
        var producer = metrics.Aggregator.ProducerBatchMetrics ??
            throw new InvalidOperationException(
                "The generated production sample did not retain producer metrics.");
        var resources = metrics.Aggregator.Resources ??
            throw new InvalidOperationException(
                "The generated production sample did not retain resource observations.");
        var identity = metrics.Routes.Single(value =>
            value.Owner == IndexWorkerProductionRouteOwners.IdentityOnly);
        var ordinary = metrics.Routes.Single(value =>
            value.Owner == IndexWorkerProductionRouteOwners.OrdinaryYaml);
        Require(identity.Measurement == "measured" && ordinary.Measurement == "measured" &&
                identity.Count == IdentityOnlyCount && identity.CompletedCount == IdentityOnlyCount &&
                ordinary.Count == OrdinaryCount && ordinary.CompletedCount == OrdinaryCount,
            "The generated workload did not use the expected sequential production routes.");

        var sample = new AggregatorProducerBatchSample(
            label, grouped, database.LogicalContentSha256, database.AssetCount,
            database.EdgeCount, identity.Count ?? 0, ordinary.Count ?? 0,
            metrics.CandidateBuildInclusiveMicroseconds,
            run.Timing.TotalInclusiveMicroseconds,
            metrics.OrdinaryProviderExecutionMicroseconds,
            metrics.OrdinaryProviderBridgePublicationMicroseconds,
            metrics.Aggregator.BackpressureWaitCount,
            metrics.Aggregator.BackpressureWaitMicroseconds,
            metrics.Aggregator.DrainWaitCount,
            metrics.Aggregator.DrainWaitMicroseconds,
            metrics.Aggregator.WriterOperationMicroseconds,
            metrics.Aggregator.TransactionCount,
            metrics.Aggregator.TransactionMicroseconds,
            metrics.Aggregator.CommitCount,
            metrics.Aggregator.CommitMicroseconds,
            batches, producer, resources,
            new AggregatorProducerCriticalPathSample(
                label, grouped, metrics.CandidateBuildInclusiveMicroseconds,
                Array.Empty<AggregatorProducerCriticalPathInterval>(),
                Array.Empty<AggregatorProducerBlockingObservation>(),
                "pending", "pending"));
        if (attribution != null)
        {
            sample = sample with
            {
                CriticalPath = attribution.Capture(label, grouped, sample)
            };
        }
        Console.WriteLine(
            "Aggregator producer-batch retained sample: " +
            $"label={sample.Label};grouped={sample.Grouped};" +
            $"logical_content_sha256={sample.LogicalContentSha256};" +
            $"assets={sample.AssetCount};edges={sample.EdgeCount};" +
            $"identity_routes={sample.IdentityRouteCount};ordinary_routes={sample.OrdinaryRouteCount};" +
            $"candidate_build_inclusive_us={sample.CandidateBuildInclusiveMicroseconds};" +
            $"end_to_end_inclusive_us={sample.EndToEndInclusiveMicroseconds};" +
            $"commits={sample.CommitCount};transactions={sample.TransactionCount};" +
            $"producer_buffer_peak_messages={producer.PeakBufferedLogicalMessageCount};" +
            $"queue_peak_messages={producer.QueueHighWaterLogicalMessages};" +
            $"inflight_peak_messages={producer.InFlightHighWaterLogicalMessages};" +
            $"producer_queue_wait_count={sample.BackpressureWaitCount};" +
            $"writer_drain_wait_count={sample.DrainWaitCount};" +
            $"managed_allocated_bytes={resources.ManagedAllocatedBytes};" +
            $"process_peak_working_set_bytes={resources.ProcessPeakWorkingSetBytes};" +
            $"observed_peak_private_bytes={resources.ObservedPeakPrivateBytes}");
        Console.Out.Flush();
        recorder?.Record("completed", "completed", "sample_correctness_retained");
        completedSample?.Invoke(sample);
        return sample;
    }

    private static void WriteCostAttributionReport(
        ProjectServicePaths paths,
        string runId,
        AggregatorProducerCostAttributionBinding binding,
        IReadOnlyList<AggregatorProducerBatchSample> samples,
        AggregatorProducerCostAttributionAggregate? aggregate,
        AggregatorProducerCriticalPathAggregate? criticalPath,
        string status,
        string partialReason)
    {
        var reportPath = Path.Combine(paths.RunRoot, "producer-cost-attribution.json");
        paths.AssertOwned(reportPath);
        var report = new AggregatorProducerCostAttributionReport(
            CostAttributionSchema,
            binding.RepositoryIdentity,
            runId,
            binding.SourceSnapshotSha256,
            status,
            partialReason,
            ExpectedSampleCount: 4,
            CompletedSampleCount: samples.Count,
            Samples: samples.ToArray(),
            Aggregate: aggregate,
            CriticalPath: criticalPath);
        var serialized = JsonSerializer.SerializeToUtf8Bytes(
            report,
            CostAttributionJsonOptions);
        var bytes = new byte[serialized.Length + 1];
        serialized.CopyTo(bytes, 0);
        bytes[^1] = (byte)'\n';
        if (bytes.Length > CostAttributionMaximumBytes)
        {
            throw new InvalidOperationException(
                "Producer cost-attribution evidence exceeded its bounded size.");
        }

        if (File.Exists(reportPath))
            UnityResDBAtomicFile.Replace(paths.GeneratedRoot, reportPath, bytes);
        else
            UnityResDBAtomicFile.WriteNew(paths.GeneratedRoot, reportPath, bytes);
    }

    private static void RequireSha256(string value, string name)
    {
        if (value.Length != 64 || value.Any(character => !Uri.IsHexDigit(character)))
            throw new ArgumentException("A lowercase SHA-256 identity is required.", name);
    }

    private static void BoundsAndPendingArePreserved(ProjectServicePaths paths)
    {
        var committedSizes = new List<int>();
        var identities = Enumerable.Range(0, 65)
            .Select(index => CreateIdentity(1_000 + index,
                $"Assets/Operation-{index.ToString("D2", CultureInfo.InvariantCulture)}.asset"))
            .ToArray();
        var operationResult = ExecuteSuccessfulAggregator(
            paths,
            "operation-cap",
            identities.Select(value =>
                    (Aggregator.AggregatorMessage)new Aggregator.AssetIdentityAccepted(value))
                .Append(new Aggregator.CandidateCatalogCompleted(identities.Length, 0, 0, 0))
                .ToArray(),
            DefaultLimits(64),
            Aggregator.AggregatorTransactionBatchPolicy.Default,
            transactionBatchCommitted: committedSizes.Add);
        Require(operationResult.Database.AssetCount == identities.Length &&
                committedSizes.SequenceEqual(new[] { 32, 32, 1 }) &&
                operationResult.Metrics.BatchMetrics.OperationCountMaximum == 32 &&
                operationResult.Metrics.ProducerBatchMetrics.PeakBufferedLogicalMessageCount == 32,
            "Producer operation splitting lost order or exceeded the selected 32-operation bound.");

        var first = CatalogBatch(2_001, 0, Aggregator.TargetCatalogKind.ExcludedTarget);
        var second = CatalogBatch(2_002, 1, Aggregator.TargetCatalogKind.PackageUnavailable);
        var byteLimit = checked((long)first.SerializedByteCount + second.SerializedByteCount - 1);
        var byteResult = ExecuteSuccessfulAggregator(
            paths,
            "byte-cap",
            new Aggregator.AggregatorMessage[]
            {
                new Aggregator.TargetCatalogBatchAccepted(first),
                new Aggregator.TargetCatalogBatchAccepted(second),
                new Aggregator.CandidateCatalogCompleted(
                    0, 2, 2, first.SerializedByteCount + second.SerializedByteCount)
            },
            new Aggregator.AggregatorLimits(
                8, 1, new Aggregator.FactBatchLimits(1, 2),
                new Aggregator.TargetCatalogBatchLimits(
                    1, Math.Max(first.SerializedByteCount, second.SerializedByteCount))),
            new Aggregator.AggregatorTransactionBatchPolicy(32, byteLimit));
        Require(byteResult.Database.TargetCatalogCount == 2 &&
                byteResult.Metrics.BatchMetrics.CommittedBatchCount == 2 &&
                byteResult.Metrics.BatchMetrics.DeclaredWorkBytesSum ==
                    first.SerializedByteCount + second.SerializedByteCount,
            "Producer byte overflow lost or reordered the pending catalog message.");
        RequireBatchBounds(byteResult.Metrics.BatchMetrics, 32, byteLimit);
    }

    private static void CapacityBackpressureIsBounded(ProjectServicePaths paths)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aggregator = NewGroupedAggregator(
            DatabasePath(paths, "capacity"), DefaultLimits(4),
            writerStartGate: gate.Task);
        try
        {
            for (var index = 0; index < 4; index++)
            {
                Publish(aggregator, new Aggregator.AssetIdentityAccepted(
                    CreateIdentity(3_000 + index, $"Assets/First-{index}.asset")));
            }
            var blocked = Task.Run(() =>
            {
                for (var index = 0; index < 4; index++)
                {
                    Publish(aggregator, new Aggregator.AssetIdentityAccepted(
                        CreateIdentity(3_100 + index, $"Assets/Second-{index}.asset")));
                }
            });
            Require(SpinWait.SpinUntil(
                    () => aggregator.CurrentBackpressureWaitCount > 0,
                    TimeSpan.FromSeconds(2)),
                "A full logical-message queue did not apply producer backpressure.");
            gate.SetResult();
            Require(blocked.Wait(TimeSpan.FromSeconds(2)),
                "A producer group larger than the nominal queue allowance deadlocked.");
            Publish(aggregator, new Aggregator.CandidateCatalogCompleted(8, 0, 0, 0));
            var result = aggregator.CompleteAsync().GetAwaiter().GetResult();
            var producer = result.Metrics.ProducerBatchMetrics;
            Require(result.Database.AssetCount == 8 &&
                    producer.LogicalMessageLimit == 4 &&
                    producer.PeakBufferedLogicalMessageCount == 4 &&
                    producer.QueueHighWaterLogicalMessages <= 4 &&
                    producer.InFlightHighWaterLogicalMessages <= 4 &&
                    result.Metrics.BackpressureWaitCount > 0,
                "Producer, queue, or in-flight logical ownership exceeded capacity.");
        }
        finally
        {
            gate.TrySetResult();
            aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    private static void TailAndBarrierOrderArePreserved(
        ProjectServicePaths paths,
        bool useCommittedWriterBatchMetric)
    {
        var messages = Enumerable.Range(0, 3)
            .Select(index => (Aggregator.AggregatorMessage)new Aggregator.AssetIdentityAccepted(
                CreateIdentity(4_000 + index, $"Assets/Tail-{index}.asset")))
            .Append(new Aggregator.CandidateCatalogCompleted(3, 0, 0, 0))
            .ToArray();
        var result = ExecuteSuccessfulAggregator(
            paths, "tail-barrier", messages, DefaultLimits(8),
            Aggregator.AggregatorTransactionBatchPolicy.Default);
        var producer = result.Metrics.ProducerBatchMetrics;
        var batches = result.Metrics.BatchMetrics;
        if (useCommittedWriterBatchMetric)
        {
            LastProducerMetricsClosureEvidence = new ProducerMetricsClosureEvidence(
                result.Database.AssetCount,
                result.Metrics.CandidateCatalogCompletionCount,
                result.Metrics.CommitCount,
                batches?.CommittedBatchCount ?? -1,
                producer?.PublishedBatchCount ?? -1,
                producer?.PublishedLogicalMessageCount ?? -1);
            Console.WriteLine(
                "PRODUCER_METRICS_CLOSURE|asset_count=" + result.Database.AssetCount +
                "|catalog_completion_count=" +
                result.Metrics.CandidateCatalogCompletionCount +
                "|lifecycle_commit_count=" + result.Metrics.CommitCount +
                "|committed_writer_batch_count=" +
                (batches?.CommittedBatchCount ?? -1) +
                "|published_producer_batch_count=" +
                (producer?.PublishedBatchCount ?? -1) +
                "|published_logical_message_count=" +
                (producer?.PublishedLogicalMessageCount ?? -1));
            Console.Out.Flush();
        }
        Require(result.Database.AssetCount == 3 &&
                result.Metrics.CandidateCatalogCompletionCount == 1 &&
                (useCommittedWriterBatchMetric
                    ? batches?.CommittedBatchCount == 1
                    : result.Metrics.CommitCount == 1) &&
                producer?.PublishedBatchCount == 2 &&
                producer?.PublishedLogicalMessageCount == 4,
            "Tail flushing or the catalog barrier changed logical order.");
    }

    private static void TailAndBarrierAttribution(ProjectServicePaths paths, string runId)
    {
        var messages = Enumerable.Range(0, 3)
            .Select(index => (Aggregator.AggregatorMessage)new Aggregator.AssetIdentityAccepted(
                CreateIdentity(4_100 + index, $"Assets/Attribution-Tail-{index}.asset")))
            .Append(new Aggregator.CandidateCatalogCompleted(3, 0, 0, 0))
            .ToArray();
        var inputOrder = string.Join(",", messages.Select((message, index) =>
            $"{index + 1}:{message.GetType().Name}"));

        var result = ExecuteSuccessfulAggregator(
            paths, "tail-barrier-attribution", messages, DefaultLimits(8),
            Aggregator.AggregatorTransactionBatchPolicy.Default);
        var producer = result.Metrics.ProducerBatchMetrics;
        var observations = new[]
        {
            new TailBarrierPredicateObservation(
                "asset_count", 3, result.Database.AssetCount,
                result.Database.AssetCount == 3),
            new TailBarrierPredicateObservation(
                "catalog_completion_count", 1,
                result.Metrics.CandidateCatalogCompletionCount,
                result.Metrics.CandidateCatalogCompletionCount == 1),
            new TailBarrierPredicateObservation(
                "db_commit_count", 1, result.Metrics.CommitCount,
                result.Metrics.CommitCount == 1),
            new TailBarrierPredicateObservation(
                "producer_published_batch_count", 2,
                producer?.PublishedBatchCount ?? -1,
                producer?.PublishedBatchCount == 2),
            new TailBarrierPredicateObservation(
                "published_logical_message_count", 4,
                producer?.PublishedLogicalMessageCount ?? -1,
                producer?.PublishedLogicalMessageCount == 4)
        };
        var firstMismatch = observations.FirstOrDefault(value => !value.Passed)?.Name ?? "none";
        LastTailBarrierAttributionEvidence = new TailBarrierAttributionEvidence(
            observations,
            inputOrder,
            "unavailable; SingleWriterFactAggregator exposes aggregate producer metrics only; no per-batch/message observer is present",
            "SingleWriterFactAggregator.PublishProducerBatchAsync writes AggregatorQueuedBatch, then increments published batch/message counters; barrier messages flush the pending producer buffer before publishing as a singleton; CommitCount is incremented only after the writer transaction commits.",
            firstMismatch);

        foreach (var observation in observations)
        {
            Console.WriteLine(
                $"TAIL_BARRIER_ATTRIBUTION|predicate={observation.Name}|" +
                $"expected={observation.Expected}|actual={observation.Actual}|" +
                $"passed={observation.Passed.ToString().ToLowerInvariant()}|run_id={runId}");
        }
        Console.WriteLine(
            "TAIL_BARRIER_ATTRIBUTION|input_message_order=" + inputOrder +
            "|producer_batch_order=" + LastTailBarrierAttributionEvidence.ProducerBatchOrder +
            "|first_mismatch=" + firstMismatch + "|run_id=" + runId);
        Console.WriteLine(
            "TAIL_BARRIER_ATTRIBUTION|aggregator_semantics=" +
            LastTailBarrierAttributionEvidence.AggregatorSemantics +
            "|run_id=" + runId);
        Console.Out.Flush();

        Require(observations.All(value => value.Passed),
            "Tail/barrier attribution predicate mismatch; first_mismatch=" + firstMismatch +
            "; expected/actual values were emitted above.");
    }

    private static void CancellationIsFailClosed(ProjectServicePaths paths)
    {
        var databasePath = DatabasePath(paths, "cancelled");
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancellation = new CancellationTokenSource();
        var aggregator = NewGroupedAggregator(
            databasePath,
            DefaultLimits(2),
            cancellationToken: cancellation.Token,
            writerStartGate: gate.Task,
            batchMessageProcessed: _ => cancellation.Cancel());
        try
        {
            Publish(aggregator, new Aggregator.AssetIdentityAccepted(
                CreateIdentity(5_001, "Assets/Cancelled-1.asset")));
            Publish(aggregator, new Aggregator.AssetIdentityAccepted(
                CreateIdentity(5_002, "Assets/Cancelled-2.asset")));
            Publish(aggregator, new Aggregator.AssetIdentityAccepted(
                CreateIdentity(5_003, "Assets/Cancelled-3.asset")));
            var completion = aggregator.CompleteAsync();
            gate.SetResult();
            RequireThrows<OperationCanceledException>(
                () => completion.GetAwaiter().GetResult(),
                "Producer-buffered cancellation did not retain the cancelled outcome.");
            var metrics = aggregator.CaptureMetrics();
            Require(metrics.CommitCount == 0 &&
                    metrics.ProducerBatchMetrics is
                    {
                        PeakBufferedLogicalMessageCount: 2,
                        QueueHighWaterLogicalMessages: <= 2,
                        InFlightHighWaterLogicalMessages: 2
                    } &&
                    ScalarLong(databasePath, "SELECT count(*) FROM assets;") == 0,
                "Cancellation committed or leaked producer-buffered/queued/in-flight work.");
        }
        finally
        {
            gate.TrySetResult();
            aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    private static void WriterFailureRollsBack(ProjectServicePaths paths)
    {
        var databasePath = DatabasePath(paths, "writer-failure");
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var duplicate = CreateIdentity(6_001, "Assets/Duplicate.asset");
        var aggregator = NewGroupedAggregator(
            databasePath, DefaultLimits(8), writerStartGate: gate.Task);
        try
        {
            Publish(aggregator, new Aggregator.AssetIdentityAccepted(duplicate));
            Publish(aggregator, new Aggregator.AssetIdentityAccepted(duplicate));
            Publish(aggregator, new Aggregator.CandidateCatalogCompleted(2, 0, 0, 0));
            var completion = aggregator.CompleteAsync();
            gate.SetResult();
            var failure = RequireThrows<Aggregator.AggregatorContractException>(
                () => completion.GetAwaiter().GetResult(),
                "The initiating writer failure did not fail the grouped candidate.");
            var metrics = aggregator.CaptureMetrics();
            Require(failure.Code == "sqlite_constraint_failure" &&
                    metrics.CommitCount == 0 &&
                    ScalarLong(databasePath, "SELECT count(*) FROM assets;") == 0,
                "Writer failure was replaced, committed, or failed to roll back.");
        }
        finally
        {
            gate.TrySetResult();
            aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    private static void ProviderFailureRetainsReason(ProjectServicePaths paths)
    {
        const string sourcePath = "Assets/Provider-Failure.asset";
        const string failureCode = "provider_synthetic_failure";
        var identity = CreateIdentity(7_001, sourcePath);
        var fact = new Aggregator.ReferenceFactInput(
            identity.Guid,
            GuidFor(7_002),
            Aggregator.ReferenceRelation.SerializedReference,
            new Aggregator.ReferenceEvidenceInput(
                sourcePath, "synthetic_provider", null, "m_Target", 1, 1, 1, 2, null));
        var batch = Aggregator.FactBatchInput.Create(0, new[] { fact });
        var result = ExecuteSuccessfulAggregator(
            paths,
            "provider-failure",
            new Aggregator.AggregatorMessage[]
            {
                new Aggregator.AssetIdentityAccepted(identity),
                new Aggregator.ProviderFileStarted(
                    "attempt-provider-failure", sourcePath, identity.Guid,
                    "synthetic_provider", "synthetic_registry_v1"),
                new Aggregator.FactBatchProduced(
                    "attempt-provider-failure", sourcePath, batch),
                new Aggregator.ProviderFileFailed(
                    "attempt-provider-failure", sourcePath,
                    failureCode, "Synthetic provider failed.", false, 1, 1,
                    new Aggregator.ProviderAttemptEvidence(1, 1, 1)),
                new Aggregator.CandidateCatalogCompleted(1, 0, 0, 0)
            },
            DefaultLimits(16),
            Aggregator.AggregatorTransactionBatchPolicy.Default);
        var attempt = result.Database.Attempts.Single();
        Require(result.Database.CandidateStatus != "valid_complete" &&
                result.Database.FailedAttemptCount == 1 &&
                attempt.FailureCode == failureCode &&
                attempt.FailureMessage == "Synthetic provider failed." &&
                result.Database.ProvisionalFactCount == 0 &&
                result.Database.EdgeCount == 0,
            "Provider failure lost its initiating reason or left publishable provisional work.");
    }

    private static void WriterNeverWaitsInTransaction(ProjectServicePaths paths)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aggregator = NewGroupedAggregator(
            DatabasePath(paths, "no-writer-wait"), DefaultLimits(8),
            writerStartGate: gate.Task);
        try
        {
            Publish(aggregator, new Aggregator.AssetIdentityAccepted(
                CreateIdentity(8_001, "Assets/Buffered.asset")));
            var beforeBarrier = aggregator.CaptureMetrics();
            Require(beforeBarrier.TransactionCount == 0 &&
                    beforeBarrier.CommitCount == 0 &&
                    beforeBarrier.QueueHighWater == 0 &&
                    beforeBarrier.ProducerBatchMetrics is
                    {
                        Enabled: true,
                        PeakBufferedLogicalMessageCount: 1,
                        PublishedBatchCount: 0
                    },
                "The writer opened a transaction while producer work was incomplete.");
            Publish(aggregator, new Aggregator.CandidateCatalogCompleted(1, 0, 0, 0));
            var completion = aggregator.CompleteAsync();
            gate.SetResult();
            var result = completion.GetAwaiter().GetResult();
            Require(result.Metrics.BatchMetrics is
                    {
                        ConfiguredFillWindowMicroseconds: 0,
                        CollectionWaitCount: 0,
                        CommittedBatchCount: 1
                    } &&
                    result.Metrics.ProducerBatchMetrics.PublishedBatchCount == 2,
                "The grouped writer performed a timed fill wait or missed the completed batch.");
        }
        finally
        {
            gate.TrySetResult();
            aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    private static Aggregator.AggregatorRunResult ExecuteSuccessfulAggregator(
        ProjectServicePaths paths,
        string name,
        IReadOnlyList<Aggregator.AggregatorMessage> messages,
        Aggregator.AggregatorLimits limits,
        Aggregator.AggregatorTransactionBatchPolicy policy,
        Action<int>? transactionBatchCommitted = null)
    {
        var aggregator = NewGroupedAggregator(
            DatabasePath(paths, name), limits, policy,
            transactionBatchCommitted: transactionBatchCommitted);
        try
        {
            foreach (var message in messages)
            {
                Publish(aggregator, message);
            }
            return aggregator.CompleteAsync().GetAwaiter().GetResult();
        }
        finally
        {
            aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    private static Aggregator.SingleWriterFactAggregator NewGroupedAggregator(
        string databasePath,
        Aggregator.AggregatorLimits limits,
        Aggregator.AggregatorTransactionBatchPolicy? policy = null,
        CancellationToken cancellationToken = default,
        Task? writerStartGate = null,
        Action<int>? batchMessageProcessed = null,
        Action<int>? transactionBatchCommitted = null)
    {
        return new Aggregator.SingleWriterFactAggregator(
            databasePath,
            limits,
            cancellationToken: cancellationToken,
            transactionBatchPolicy: policy ?? Aggregator.AggregatorTransactionBatchPolicy.Default,
            writerStartGate: writerStartGate,
            batchMessageProcessed: batchMessageProcessed,
            transactionBatchCommitted: transactionBatchCommitted,
            batchFillSettings: Aggregator.AggregatorBatchFillSettings.Default,
            producerBatchSettings: Grouped);
    }

    private static void Publish(
        Aggregator.SingleWriterFactAggregator aggregator,
        Aggregator.AggregatorMessage message)
    {
        aggregator.PublishAsync(message).AsTask().GetAwaiter().GetResult();
    }

    private static Aggregator.AggregatorLimits DefaultLimits(int channelCapacity) => new(
        channelCapacity,
        MaximumOpenAttempts: 4,
        new Aggregator.FactBatchLimits(64, 256 * 1024),
        new Aggregator.TargetCatalogBatchLimits(16, 64 * 1024));

    private static Aggregator.TargetCatalogBatchInput CatalogBatch(
        int value,
        int sequence,
        Aggregator.TargetCatalogKind kind) => Aggregator.TargetCatalogBatchInput.Create(
            sequence,
            new[] { new Aggregator.TargetCatalogEntryInput(GuidFor(value), kind) });

    private static Aggregator.AssetIdentityInput CreateIdentity(int value, string path)
    {
        var digest = Sha("identity:" + value.ToString(CultureInfo.InvariantCulture));
        return new Aggregator.AssetIdentityInput(
            GuidFor(value), path, "opaque", Aggregator.AssetNodeKind.Opaque,
            Aggregator.OutgoingCoverageKind.Opaque,
            Sha("meta:" + value.ToString(CultureInfo.InvariantCulture)),
            digest, Aggregator.SourceEvidenceKinds.ContentSha256V1, digest, 1);
    }

    private static void RequireBatchBounds(
        Aggregator.AggregatorBatchMetrics metrics,
        int maximumOperations,
        long maximumWorkBytes)
    {
        var operationBuckets = metrics.OperationCountBuckets;
        var byteBuckets = metrics.DeclaredWorkByteBuckets;
        Require(metrics.CommittedBatchCount > 0 &&
                metrics.OperationCountMinimum >= 1 &&
                metrics.OperationCountMaximum <= maximumOperations &&
                metrics.DeclaredWorkBytesMinimum >= 0 &&
                metrics.DeclaredWorkBytesMaximum <= maximumWorkBytes &&
                operationBuckets.One + operationBuckets.TwoToFour +
                    operationBuckets.FiveToEight + operationBuckets.NineToSixteen +
                    operationBuckets.SeventeenToThirtyTwo +
                    operationBuckets.ThirtyThreeToSixtyFour == metrics.CommittedBatchCount &&
                byteBuckets.Zero + byteBuckets.OneToFourKiB +
                    byteBuckets.OverFourKiBToSixtyFourKiB +
                    byteBuckets.OverSixtyFourKiBToOneMiB +
                    byteBuckets.OverOneMiBToFourMiB == metrics.CommittedBatchCount,
            "Aggregator transaction distributions or bounds are inconsistent.");
    }

    private static long ScalarLong(string databasePath, string sql)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static TException RequireThrows<TException>(Action action, string message)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException exception)
        {
            return exception;
        }
        throw new InvalidOperationException(message);
    }

    private static string DatabasePath(ProjectServicePaths paths, string name)
    {
        var root = paths.CreateCaseRoot("aggregator-producer-batch-" + name);
        var databasePath = Path.Combine(root, "candidate", "resdb.sqlite");
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        return databasePath;
    }

    private static void PrepareV2Configuration(ProjectServicePaths paths)
    {
        var store = new ExternalControlStore(paths);
        if (File.Exists(store.Paths.ConfigurationPath))
        {
            _ = store.ReadFormalConfiguration();
            return;
        }
        var projectId = Guid.NewGuid().ToString("D");
        var settingsBytes = UnityResDBProjectBindingSettings.CreateDefaultAdoptionBytes(projectId);
        File.WriteAllBytes(
            Path.Combine(paths.ProjectRoot, "ProjectSettings", "UnityResDBSettings.json"),
            settingsBytes);
        var settings = UnityResDBProjectBindingSettings.Parse(paths.ProjectRoot, settingsBytes);
        var configuration = new ExternalProjectConfiguration(
            ExternalControlProtocol.ConfigurationSchema,
            settings.Excludes,
            ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow),
            settings.InstanceId,
            ExternalControlProtocol.LimitsProfile,
            ExternalControlProtocol.PackageVersion,
            settings.ProjectId,
            ExternalControlProtocol.RequiredProviders,
            settings.Roots,
            "2022.3.47f1",
            CaptureEnabled: true,
            InstanceRuleVersion: ExternalControlProtocol.InstanceRuleVersion,
            SettingsHash: settings.SettingsHash);
        Directory.CreateDirectory(Path.GetDirectoryName(store.Paths.ConfigurationPath)!);
        ExternalControlProtocol.WriteCanonical(
            store.Paths, store.Paths.ConfigurationPath, configuration, replace: false);
    }

    private static double Improvement(long baseline, long grouped) => baseline == 0
        ? 0
        : (baseline - grouped) * 100d / baseline;

    private static long ElapsedMicroseconds(long started) => checked(
        (Stopwatch.GetTimestamp() - started) * 1_000_000L / Stopwatch.Frequency);

    private static string GuidFor(int value) =>
        value.ToString("x32", CultureInfo.InvariantCulture);

    private static string Sha(string value) => Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
#endif
