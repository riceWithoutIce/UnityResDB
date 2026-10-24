#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class FullRebuildFailureAttributionContractTests
{
    public const int ExpectedFixtureCount = 19;
    private const string Secret = "PRIVATE_RESOURCE_BODY_";

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        var cases = new (string Name, Action Run)[]
        {
            ("tail_durable_boundaries_ack_and_serialized_heartbeat", () => CandidateTailRecoveryContractTests.DurablePhaseAndAck(paths)),
            ("tail_validation_follows_writer_drain", () => CandidateTailRecoveryContractTests.ValidationFollowsDrain(paths)),
            ("tail_cleanup_requires_exit_identity_lock_and_publication_guards", () => CandidateTailRecoveryContractTests.OwnedRecoveryGuards(paths)),
            ("tail_failure_stage_preserved", CandidateTailRecoveryContractTests.TailFailureAttribution),
            ("io_failure_coordinator_worker_codec_service_ack", () => FailureChain(paths, "io", new IOException(Secret), "io_failure")),
            ("data_invalid_coordinator_worker_codec_service_ack", () => FailureChain(paths, "data", new InvalidDataException(Secret), "data_invalid")),
            ("resource_failure_coordinator_worker_codec_service_ack", () => FailureChain(paths, "resource", new IndexWorkerContractException("resource_input_bytes", Secret), "resource_failure")),
            ("route_failure_coordinator_worker_codec_service_ack", () => FailureChain(paths, "route", new ProjectServiceContractException("source_epoch_route_unowned", Secret), "route_failure")),
            ("publication_failure_coordinator_worker_codec_service_ack", () => PublicationFailure(paths, afterCommit: false)),
            ("cancelled_coordinator_worker_codec_service_ack", () => FailureChain(paths, "cancel", new OperationCanceledException(Secret), "cancelled", cancel: true)),
            ("timeout_coordinator_worker_codec_service_ack", () => FailureChain(paths, "timeout", new TimeoutException(Secret), "timeout")),
            ("unknown_exception_remains_unclassified", () => FailureChain(paths, "unknown", new InvalidOperationException(Secret), "unclassified_failure")),
            ("cleanup_failure_preserves_initiating_reason", () => FailureChain(paths, "cleanup", new IOException(Secret), "io_failure", cleanupFailure: true)),
            ("diagnostic_failure_preserves_initiating_reason", () => FailureChain(paths, "diagnostic", new IOException(Secret), "io_failure", diagnosticFailure: true)),
            ("bounded_summary_codec_rejects_raw_body", () => BoundedSummary(paths)),
            ("concurrent_exception_context_is_not_last_path", ConcurrentContext),
            ("stop_budget_timeout_is_distinct_from_cancel", () => BudgetTimeout(paths)),
            ("post_commit_failure_keeps_active_generation_for_recovery", () => PublicationFailure(paths, afterCommit: true)),
            ("success_has_no_initiating_failure", () => SuccessfulRun(paths))
        };
        var results = new List<ContractFixtureResult>();
        foreach (var (name, run) in cases)
        {
            var watch = Stopwatch.StartNew();
            try { run(); results.Add(new(name, true, watch.ElapsedTicks * 1_000_000 / Stopwatch.Frequency, null)); }
            catch (Exception exception)
            {
                Console.Error.WriteLine("Failure attribution execution diagnostic " + name + ": " + exception);
                results.Add(new(name, false, watch.ElapsedTicks * 1_000_000 / Stopwatch.Frequency,
                    exception is FixtureAssertionFailure ? exception.Message : "fixture_execution_failure"));
                break;
            }
        }
        return results;
    }

    private static void FailureChain(ProjectServicePaths parent, string name, Exception failure,
        string classification, bool cancel = false, bool cleanupFailure = false,
        bool diagnosticFailure = false)
    {
        using var harness = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "fa-" + name);
        var commandId = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(commandId);
        var handoff = harness.WriteHandoff(commandId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(adapter, commandId, handoff);
        using var cancellation = new CancellationTokenSource();
        var observer = new ThrowingRouteObserver(failure, cancel ? cancellation : null);
        var workerPaths = new SourceEpochWorkerPaths(harness.Paths, handoff.JobId);
        var coordinator = new FastFullRebuildCoordinator(harness.Paths, harness.Publisher,
            observer, candidateStorage: cleanupFailure ? new FailingDeleteStorage() : null);
        var run = coordinator.RunAsync(workerPaths.HandoffPath, cancellation.Token).GetAwaiter().GetResult();
        Require(!run.Published && run.ReceiptSha256 == null &&
            run.ActiveLogicalContentBefore == run.ActiveLogicalContentAfter &&
            harness.Publisher.ReadActive() == null, "Pre-publication failure changed active state or proof.");
        var expectedReason = cancel ? SourceEpochReason.Cancelled : failure switch
        {
            ProjectServiceContractException value => value.Code,
            IndexWorkerContractException value => value.Code,
            IOException or InvalidDataException => "source_epoch_worker_failure",
            _ => "fast_full_rebuild_failure"
        };
        Require(run.Reason == expectedReason, "Initiating reason changed during attribution.");
        var detail = run.FailureAttribution?.Initiating;
        Require(detail != null && detail.Classification == classification && detail.Code == run.Reason &&
            detail.Stage == FastFullRebuildStageNames.ParsingProvider &&
            detail.LogicalPath == "Assets/Baseline.cs" &&
            detail.Route == IndexWorkerProductionRouteOwners.IdentityOnly,
            "Real coordinator route context was missing or misclassified.");
        if (cleanupFailure)
            Require(run.Cleanup?.CandidateCleanupFailureCode == "source_epoch_candidate_cleanup_failed" &&
                run.FailureAttribution!.Secondary.Any(x => x.Code == "source_epoch_candidate_cleanup_failed"),
                "Cleanup error replaced or disappeared behind the initiating failure.");
        else
            Require(!Directory.Exists(workerPaths.CandidateRoot), "Owned candidate was not cleaned.");
        var result = ResultFromRun(harness, handoff, run);
        if (diagnosticFailure)
        {
            Directory.CreateDirectory(workerPaths.CostDiagnosticsPath);
            var success = FastFullRebuildWorkerProcess.WriteTerminalResultAndCandidateDiagnostics(
                harness.Paths, handoff, result, run.WorkerMetrics, run.Capacity);
            Require(!success, "Injected diagnostic failure unexpectedly succeeded.");
        }
        else IndexWorkerProtocol.WriteFastResult(harness.Paths, workerPaths.ResultPath, result, handoff);
        var read = IndexWorkerProtocol.ReadFastResult(harness.Paths, workerPaths.ResultPath, handoff);
        var secondRead = IndexWorkerProtocol.ReadFastResult(harness.Paths, workerPaths.ResultPath, handoff);
        Require(IndexWorkerProtocol.FastResultContentEquals(read, secondRead) &&
            read.FailureAttribution?.Initiating == detail && read.Reason == run.Reason,
            "Worker canonical codec lost the initiating attribution.");
        if (diagnosticFailure)
            Require(read.FailureAttribution!.Secondary.Any(x => x.Code == "candidate_cost_diagnostics_failed"),
                "Secondary diagnostic failure was not retained.");
        adapter.CompleteActiveFastIndex(read);
        var ack = harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration);
        var lifecycle = harness.ReadLifecycle(commandId);
        Require(ack?.Disposition == (cancel ? "cancelled" : "failed") &&
            lifecycle?.ResultSha256 == IndexWorkerProtocol.ComputeSha256(workerPaths.ResultPath),
            "Service acknowledgement did not bind the actual Worker result.");
        if (!cancel)
            Require(adapter.Snapshot().LastError.Contains(classification, StringComparison.Ordinal),
                "Service status did not consume the safe failure classification.");
        Require(!Encoding.UTF8.GetString(ExternalControlProtocol.SerializeCanonical(read)).Contains(Secret),
            "Failure evidence copied arbitrary exception text.");
    }

    private static FastFullRebuildWorkerResult ResultFromRun(
        FullRebuildV2ActivationContractTests.ActivationHarness harness,
        SourceEpochWorkerFastHandoff handoff, FastFullRebuildRunResult run)
    {
        var active = harness.Publisher.ReadActive();
        var metrics = run.WorkerMetrics;
        var result = new FastFullRebuildWorkerResult(FastFullRebuildWorkerResult.SchemaFor(handoff),
            handoff.CommandIdentity, handoff.ProfileIdentity, handoff.ResultIdentity, handoff.JobId,
            handoff.WorkerLaunchId, handoff.Generation, run.Outcome, run.Reason,
            run.Published, run.Recovered, "", active?.Generation ?? "",
            run.Published ? run.CandidateStatus ?? "" : "", run.HandoffSha256!,
            run.Published ? run.ReceiptSha256! : "", metrics?.ProcessedRecordCount ?? 0,
            metrics?.ProcessedRecordCount ?? 0, metrics?.IdentityCount ?? 0,
            metrics?.Aggregator.FactCount ?? 0, active?.DatabaseBytes ?? 0, 0, 0,
            handoff.CoveragePolicyIdentity,
            run.Published ? active?.ConflictedMetaSkippedCount : null,
            run.Published ? active?.ConflictedMetaPaths : null,
            run.Published ? active?.ConflictedMetaPathsTruncated : null,
            MetaProjectionOverflowSkippedCount: run.Published ? active?.MetaProjectionOverflowSkippedCount : null,
            MetaProjectionOverflowPaths: run.Published ? active?.MetaProjectionOverflowPaths : null,
            MetaProjectionOverflowPathsTruncated: run.Published ? active?.MetaProjectionOverflowPathsTruncated : null);
        return FastFullRebuildWorkerProcess.WithRunFailureAttribution(result, run, handoff);
    }

    private static void PublicationFailure(ProjectServicePaths parent, bool afterCommit)
    {
        using var harness = new FullRebuildV2ActivationContractTests.ActivationHarness(parent,
            afterCommit ? "fa-post" : "fa-pub");
        var id = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(id);
        var handoff = harness.WriteHandoff(id, SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(adapter, id, handoff);
        var paths = new SourceEpochWorkerPaths(harness.Paths, handoff.JobId);
        var run = new FastFullRebuildCoordinator(harness.Paths, harness.Publisher,
            publicationObserver: new ThrowingPublicationObserver(afterCommit))
            .RunAsync(paths.HandoffPath).GetAwaiter().GetResult();
        Require(run.FailureAttribution?.Initiating?.Classification == "publication_failure" &&
            run.FailureAttribution.Initiating.Stage == FastFullRebuildStageNames.AggregatorSqlitePublication,
            "Publication failure lost its independent stage/classification.");
        if (afterCommit)
        {
            Require(harness.Publisher.ReadActive()?.Generation == handoff.Generation &&
                run.ActiveLogicalContentAfter != run.ActiveLogicalContentBefore &&
                !run.Published && run.ReceiptSha256 == null,
                "Post-commit failure rolled back active generation or invented terminal success.");
            var recovered = new FastFullRebuildCoordinator(harness.Paths, harness.Publisher)
                .RunAsync(paths.HandoffPath).GetAwaiter().GetResult();
            Require(recovered.Published && recovered.Recovered && recovered.Reason == "",
                "Published-but-unclosed work did not use existing receipt recovery.");
            return;
        }
        Require(!run.Published && harness.Publisher.ReadActive() == null && run.ReceiptSha256 == null,
            "Failed publication produced success proof.");
        var result = ResultFromRun(harness, handoff, run);
        IndexWorkerProtocol.WriteFastResult(harness.Paths, paths.ResultPath, result, handoff);
        adapter.CompleteActiveFastIndex(IndexWorkerProtocol.ReadFastResult(harness.Paths, paths.ResultPath, handoff));
        Require(harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)?.Disposition == "failed",
            "Publication failure was acknowledged as success.");
    }

    private static void SuccessfulRun(ProjectServicePaths parent)
    {
        using var harness = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "fa-ok");
        var id = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(id);
        var handoff = harness.WriteHandoff(id, SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(adapter, id, handoff);
        var paths = new SourceEpochWorkerPaths(harness.Paths, handoff.JobId);
        var run = new FastFullRebuildCoordinator(harness.Paths, harness.Publisher)
            .RunAsync(paths.HandoffPath).GetAwaiter().GetResult();
        Require(run.Published && run.FailureAttribution == null, "Success acquired a failure attribution.");
        var result = ResultFromRun(harness, handoff, run);
        IndexWorkerProtocol.WriteFastResult(harness.Paths, paths.ResultPath, result, handoff);
        adapter.CompleteActiveFastIndex(IndexWorkerProtocol.ReadFastResult(harness.Paths, paths.ResultPath, handoff));
        Require(harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)?.Disposition == "published",
            "Success semantics changed.");
    }

    private static void BudgetTimeout(ProjectServicePaths parent)
    {
        using var harness = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "fa-budget");
        var id = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(id);
        var handoff = harness.WriteHandoff(id, SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(adapter, id, handoff);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var paths = new SourceEpochWorkerPaths(harness.Paths, handoff.JobId);
        var run = new FastFullRebuildCoordinator(harness.Paths, harness.Publisher)
            .RunAsync(paths.HandoffPath, cancellation.Token).GetAwaiter().GetResult();
        var result = FastFullRebuildWorkerProcess.WithRunFailureAttribution(
            ResultFromRun(harness, handoff, run) with { Reason = "stop_budget_expired" }, run, handoff);
        IndexWorkerProtocol.WriteFastResult(harness.Paths, paths.ResultPath, result, handoff);
        var read = IndexWorkerProtocol.ReadFastResult(harness.Paths, paths.ResultPath, handoff);
        Require(read.FailureAttribution?.Initiating?.Classification == "timeout" &&
            !read.Published && read.ReceiptSha256 == "", "Budget cancellation was classified as user cancellation.");
        adapter.CompleteActiveFastIndex(read);
        Require(harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)?.Disposition == "cancelled",
            "Timeout diagnostics changed the existing cancelled terminal behavior.");
    }

    private static void BoundedSummary(ProjectServicePaths paths)
    {
        var detail = FullRebuildFailureDiagnostics.Capture(
            new IOException(Secret + new string('x', 16_384)), "io_failure",
            FastFullRebuildStageNames.ParsingProvider, "secret-route", "C:/private/body");
        Require(detail.Summary.Length <= 128 && detail.LogicalPath == null && detail.Route == null,
            "Unsafe context was retained or summary was unbounded.");
        var evidence = FullRebuildFailureDiagnostics.Create(detail, Array.Empty<FullRebuildFailureDetail>(), null)!;
        evidence.Validate();
        try
        {
            (evidence with { Initiating = detail with { Summary = Secret } }).Validate();
            throw new FixtureAssertionFailure("Raw body was accepted by the diagnostic contract.");
        }
        catch (ProjectServiceContractException) { }
        Require(FullRebuildFailureDiagnostics.Capture(new AggregateException(new IOException(Secret)),
            "unknown", FastFullRebuildStageNames.ParsingProvider).Classification == "unclassified_failure",
            "Concurrent aggregate exceptions guessed a single root cause.");
    }

    private static void ConcurrentContext()
    {
        var first = new IOException(Secret);
        var second = new TimeoutException(Secret);
        Parallel.Invoke(
            () => FullRebuildFailureDiagnostics.Attach(first, FastFullRebuildStageNames.ParsingProvider,
                IndexWorkerProductionRouteOwners.OrdinaryYaml, "Assets/First.prefab"),
            () => FullRebuildFailureDiagnostics.Attach(second, FastFullRebuildStageNames.ParsingProvider,
                IndexWorkerProductionRouteOwners.LargeYamlV4, "Assets/Second.prefab"));
        var a = FullRebuildFailureDiagnostics.Capture(first, "a", FastFullRebuildStageNames.AdmissionIdentity);
        var b = FullRebuildFailureDiagnostics.Capture(second, "b", FastFullRebuildStageNames.AdmissionIdentity);
        Require(a.LogicalPath == "Assets/First.prefab" && b.LogicalPath == "Assets/Second.prefab" &&
            a.Classification == "io_failure" && b.Classification == "timeout",
            "Concurrent exceptions reused a global last-path context.");
        Require(FullRebuildFailureDiagnostics.Capture(new AggregateException(first, second), "aggregate",
            FastFullRebuildStageNames.ParsingProvider).LogicalPath == null,
            "Aggregate failure invented one parser's path.");
    }

    private sealed class ThrowingRouteObserver : ISourceEpochProductionObserver
    {
        private readonly Exception failure;
        private readonly CancellationTokenSource? cancellation;
        public ThrowingRouteObserver(Exception failure, CancellationTokenSource? cancellation)
        { this.failure = failure; this.cancellation = cancellation; }
        public void Observe(SourceEpochProductionObservation value)
        {
            if (value.Phase != SourceEpochProductionPhases.RouteStarting) return;
            cancellation?.Cancel();
            throw failure;
        }
    }

    private sealed class ThrowingPublicationObserver : ISourceEpochWorkerPublicationObserver
    {
        private readonly bool after;
        public ThrowingPublicationObserver(bool after) => this.after = after;
        public void BeforePublish(string path, string hash)
        { if (!after) throw new Aggregator.PublicationContractException("fixture_publication_failure", Secret); }
        public void AfterCommit(Aggregator.PublishedGeneration generation)
        { if (after) throw new Aggregator.PublicationContractException("fixture_post_commit_failure", Secret); }
    }

    private sealed class FailingDeleteStorage : ISourceEpochWorkerCandidateStorage
    {
        private readonly SourceEpochWorkerCandidateStorage inner = new();
        public void Prepare(ProjectServicePaths paths, SourceEpochWorkerPaths worker) => inner.Prepare(paths, worker);
        public void VerifyOwnership(ProjectServicePaths paths, SourceEpochWorkerPaths worker) => inner.VerifyOwnership(paths, worker);
        public void DeleteOwned(ProjectServicePaths paths, SourceEpochWorkerPaths worker) => throw new IOException(Secret);
    }

    private static void Require(bool condition, string message)
    { if (!condition) throw new FixtureAssertionFailure(message); }

    private sealed class FixtureAssertionFailure : Exception
    { public FixtureAssertionFailure(string message) : base(message) { } }
}
#endif
