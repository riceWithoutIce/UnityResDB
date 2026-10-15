using System.Diagnostics;
using System.Text;
using Aggregator = Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;
#if RESDB_PROVIDER_VALIDATION_HARNESS
using EditorControlStore = RiceWithoutIce.UnityResDB.Editor.UnityResDBExternalControlStore;

namespace Rice.UnityResDB.ProjectService;

internal sealed record CandidateCostOverheadEvidence(
    long EnabledElapsedMicroseconds,
    long DisabledElapsedMicroseconds,
    long EnabledCurrentThreadAllocatedBytes,
    long DisabledCurrentThreadAllocatedBytes,
    double ElapsedRatio,
    double AllocationRatio,
    string Uncertainty);

internal static class CandidateCostDiagnosticsContractTests
{
    public static CandidateCostOverheadEvidence? LastOverheadEvidence { get; private set; }

    public static IReadOnlyList<ContractFixtureResult> RunFocused(
        ProjectServicePaths paths,
        Action<string, string>? fixtureObservation = null,
        bool stopOnFirstFailure = false)
    {
        ArgumentNullException.ThrowIfNull(paths);
        LastOverheadEvidence = null;
        PrepareV2Configuration(paths);
        var cases = new (string Name, Action Test)[]
        {
            ("candidate_cost_production_mixed_routes_publish_bound_receipt",
                () => ProductionMixedRoutesPublishBoundReceipt(paths)),
            ("candidate_cost_production_failure_publishes_partial_terminal",
                () => ProductionFailurePublishesPartialTerminal(paths)),
            ("candidate_cost_production_cancellation_preserves_partial_counters",
                () => ProductionCancellationPreservesPartialCounters(paths)),
            ("candidate_cost_pre_session_terminals_preserve_unmeasured_metrics",
                () => PreSessionTerminalsPreserveUnmeasuredMetrics(paths)),
            ("candidate_cost_readback_rejects_digest_canonical_and_size_drift",
                () => ReadbackRejectsDigestCanonicalAndSizeDrift(paths)),
            ("candidate_cost_nested_timing_semantics_are_explicit",
                (Action)NestedTimingSemanticsAreExplicit),
            ("candidate_cost_enabled_disabled_same_workload_records_overhead",
                () => EnabledDisabledSameWorkloadRecordsOverhead(paths))
#if RESDB_PROVIDER_VALIDATION_HARNESS
            ,
            ("candidate_cost_editor_optional_read_missing_and_disappearing",
                () => EditorOptionalReadMissingAndDisappearing(paths)),
            ("candidate_cost_editor_malformed_and_containment_fail_closed",
                () => EditorMalformedAndContainmentFailClosed(paths))
#endif
        };
        var results = new List<ContractFixtureResult>(11);
        foreach (var testCase in cases)
        {
            fixtureObservation?.Invoke(testCase.Name, "starting");
            var result = RunOne(testCase.Name, testCase.Test);
            results.Add(result);
            fixtureObservation?.Invoke(testCase.Name, result.Passed ? "passed" : "failed");
            if (stopOnFirstFailure && !result.Passed)
                return results;
        }
        results.AddRange(IndexJobPhaseTimingContractTests.RunCandidateCostAdjacent(
            paths, fixtureObservation, stopOnFirstFailure));
        return results;
    }

    private static ContractFixtureResult RunOne(string name, Action test)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            test();
            return new ContractFixtureResult(name, true,
                ElapsedMicroseconds(started), null);
        }
        catch (Exception exception)
        {
            return new ContractFixtureResult(name, false,
                ElapsedMicroseconds(started), exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void ProductionMixedRoutesPublishBoundReceipt(ProjectServicePaths paths)
    {
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "candidate-cost-mixed",
            NullSourceEpochProductionObserver.Instance,
            deferLargeYaml: true,
            requireCompleteCandidate: true,
            commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        var targetGuid = GuidFor(900);
        fixture.AddIdentityOnly("Assets/Identity.cs", GuidFor(1));
        fixture.AddOrdinaryYaml("Assets/Ordinary.asset", GuidFor(2), targetGuid);
        fixture.AddLargeYaml("Assets/Deferred.unity", GuidFor(3), targetGuid);

        var run = fixture.RunFullRebuild();
        var terminalDiagnostic = TerminalDiagnostic(run);
        var active = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The mixed production workload did not publish an active generation; " +
            terminalDiagnostic);
        var database = Aggregator.AggregatorDatabase.Inspect(active.DatabasePath);
        var identity = new ExternalQueryWireIdentity(
            fixture.Handoff.ProjectId,
            fixture.Handoff.ProjectIdentity,
            fixture.Handoff.ConfigurationSha256).Validate();
        using var query = ExternalGenerationQuerySession.Open(
            identity, active, CancellationToken.None);
        var deferredAsset = query.Search("Deferred.unity").Items.SingleOrDefault();
        Require(run.Outcome == SourceEpochOutcome.Converged && run.Published &&
                run.CandidateStatus == "valid_complete" &&
                fixture.Handoff.Schema == SourceEpochWorkerFastHandoff.MetaCoverageSchema &&
                fixture.Handoff.CommandIdentity ==
                    SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity &&
                fixture.Handoff.ResultIdentity ==
                    SourceEpochWorkerFastHandoff.MetaCoverageResultIdentity &&
                fixture.Handoff.CoveragePolicyIdentity ==
                    SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity &&
                fixture.Handoff.RequireCompleteCandidate && fixture.Handoff.DeferLargeYaml &&
                active.CandidateStatus == "valid_complete" &&
                active.CoverageSchema == Aggregator.AggregatorDatabase.MetaCoverageSchema &&
                active.ControlSchema == Aggregator.GenerationControlDocument.MetaCoverageActiveSchema &&
                database.CandidateStatus == "valid_complete" &&
                database.SchemaIdentity == Aggregator.AggregatorDatabase.MetaCoverageSchemaIdentity &&
                database.CoverageSchema == Aggregator.AggregatorDatabase.MetaCoverageSchema,
            "The actual mixed production route/session workload lost its official scoped " +
            "coverage or valid_complete publication contract; " + terminalDiagnostic +
            $"; handoff_schema={fixture.Handoff.Schema}; " +
            $"command_identity={fixture.Handoff.CommandIdentity}; " +
            $"coverage_policy={fixture.Handoff.CoveragePolicyIdentity ?? "<null>"}; " +
            $"active_status={active.CandidateStatus}; active_coverage={active.CoverageSchema}; " +
            $"database_status={database.CandidateStatus}; " +
            $"database_coverage={database.CoverageSchema}.");
        Require(deferredAsset is
                {
                    Guid: var deferredGuid,
                    Path: "Assets/Deferred.unity",
                    ResourceClass: "yaml_candidate",
                    Completeness: "unknown",
                    LastFailureCode: SourceEpochWorkerFastHandoff.DeferredLargeYamlReason
                } && deferredGuid == GuidFor(3) &&
                deferredAsset.OutgoingCoverage is "opaque" or "meta_only" &&
                query.Context.QuerySchemaVersion == 3 &&
                query.Context.CoveragePolicyIdentity ==
                    SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity &&
                !query.Context.AnalysisComplete &&
                query.Context.IncompleteReasons.SequenceEqual(new[]
                {
                    SourceEpochWorkerFastHandoff.DeferredLargeYamlReason
                }, StringComparer.Ordinal) &&
                !query.IsGraphAnalysisComplete(
                    ExternalQueryOperations.References, targetGuid, 1) &&
                query.GraphIncompleteReasons(
                        ExternalQueryOperations.References, targetGuid, 1)
                    .SequenceEqual(new[]
                    {
                        SourceEpochWorkerFastHandoff.DeferredLargeYamlReason
                    }, StringComparer.Ordinal),
            "The deferred large-YAML identity or relation incompleteness was concealed; " +
            terminalDiagnostic +
            $"; query_schema={query.Context.QuerySchemaVersion}; " +
            $"analysis_complete={query.Context.AnalysisComplete}; " +
            $"incomplete_reasons=[{string.Join(",", query.Context.IncompleteReasons)}].");
        var mixedMetrics = run.WorkerMetrics ?? throw new InvalidOperationException(
            "The mixed production workload did not retain Worker metrics.");
        RequireRoute(mixedMetrics.Routes,
            IndexWorkerProductionRouteOwners.IdentityOnly, minimumCount: 1);
        RequireRoute(mixedMetrics.Routes,
            IndexWorkerProductionRouteOwners.OrdinaryYaml, minimumCount: 1);
        var deferred = RequireRoute(mixedMetrics.Routes,
            IndexWorkerProductionRouteOwners.DeferredLargeYaml, minimumCount: 1);
        Require(deferred.SourceBytes is >=
                IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes,
            "The deferred route did not retain the actual source-byte denominator.");
        var workerReceipt = IndexWorkerProtocol.ReadSourceEpochWorkerReceipt(
            paths,
            fixture.WorkerPaths.ReceiptPath,
            fixture.Handoff,
            IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.HandoffPath)).Receipt;
        Require(workerReceipt.Schema == SourceEpochWorkerReceipt.MetaCoverageSchema,
            "The formal v2 workload did not retain its v3 Worker receipt.");

        using var terminalFixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "candidate-cost-success-terminal",
            NullSourceEpochProductionObserver.Instance,
            deferLargeYaml: true,
            commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        terminalFixture.AddIdentityOnly("Assets/Identity.cs", GuidFor(4));
        terminalFixture.AddOrdinaryYaml("Assets/Ordinary.asset", GuidFor(5), targetGuid);
        var terminalRun = terminalFixture.RunFullRebuild();
        Require(terminalRun.Outcome == SourceEpochOutcome.Converged && terminalRun.Published &&
                terminalRun.CandidateStatus == "valid_complete",
            "The complete production workload did not reach success terminal publication; " +
            TerminalDiagnostic(terminalRun));
        var receipt = PublishAndRead(paths, terminalFixture, terminalRun);
        Require(receipt.TerminalOutcome == SourceEpochOutcome.Converged &&
                receipt.TerminalReason == terminalRun.Reason && !receipt.Partial &&
                receipt.ResultSchema == FastFullRebuildWorkerResult.MetaCoverageSchema,
            "The converged production terminal receipt lost its outcome or reason; " +
            TerminalDiagnostic(terminalRun) + "; " + ReceiptTerminalDiagnostic(receipt));
        Require(receipt.ResultSha256 ==
                IndexWorkerProtocol.ComputeSha256(terminalFixture.WorkerPaths.ResultPath),
            "The diagnostics receipt does not bind the immutable Worker result.");
        Require(receipt.ReceiptBytes == File.ReadAllBytes(
                terminalFixture.WorkerPaths.CostDiagnosticsPath).Length &&
                receipt.ReceiptBytes <= CandidateCostDiagnosticsReceipt.MaximumBytes,
            "The canonical diagnostics byte bound is not self-consistent.");
        RequireRoute(receipt, IndexWorkerProductionRouteOwners.IdentityOnly, minimumCount: 1);
        RequireRoute(receipt, IndexWorkerProductionRouteOwners.OrdinaryYaml, minimumCount: 1);
        Require(receipt.Routes.Count == 4 && receipt.Operations.Count == 14,
            "The production diagnostics aggregates are not fixed-size.");
        Require(receipt.Operations.Single(value => value.Name == "capacity_wait")
                .Measurement == "measured",
            "The production terminal path discarded capacity telemetry.");
        foreach (var name in new[]
                 {
                     "aggregator_transaction", "aggregator_commit",
                     "aggregator_drain_wait", "aggregator_queue_wait",
                     "path_stability_correctness"
                 })
        {
            RequireMeasuredOperation(receipt, name);
        }
    }

    private static void ProductionFailurePublishesPartialTerminal(ProjectServicePaths paths)
    {
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "candidate-cost-failure",
            new ThrowOnRouteStartingObserver(),
            deferLargeYaml: true,
            commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        fixture.AddIdentityOnly("Assets/Failure.cs", GuidFor(10));
        var run = fixture.RunFullRebuild();
        Require(run.Outcome == SourceEpochOutcome.Failed,
            "The injected production route failure did not reach the failed terminal path; " +
            TerminalDiagnostic(run));

        var receipt = PublishAndRead(paths, fixture, run);
        Require(receipt.TerminalOutcome == SourceEpochOutcome.Failed && receipt.Partial &&
                receipt.TerminalReason == run.Reason,
            "The failed terminal receipt did not preserve the initiating reason and partial state; " +
            TerminalDiagnostic(run) + "; " + ReceiptTerminalDiagnostic(receipt));
        RequireMeasuredOperation(receipt, "aggregator_transaction");
        RequireMeasuredOperation(receipt, "aggregator_commit");
    }

    private static void ProductionCancellationPreservesPartialCounters(ProjectServicePaths paths)
    {
        using var cancellation = new CancellationTokenSource();
        var observer = new CancelAfterProgressObserver(cancellation);
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "candidate-cost-cancel",
            observer,
            deferLargeYaml: true,
            commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        fixture.AddIdentityOnly("Assets/First.cs", GuidFor(20));
        fixture.AddIdentityOnly("Assets/Second.cs", GuidFor(21));
        var run = fixture.RunFullRebuild(cancellationToken: cancellation.Token);
        Require(run.Outcome == SourceEpochOutcome.Cancelled,
            "The actual production workload did not reach its cancellation terminal; " +
            TerminalDiagnostic(run));

        var receipt = PublishAndRead(paths, fixture, run);
        var identity = receipt.Routes.Single(value =>
            value.Owner == IndexWorkerProductionRouteOwners.IdentityOnly);
        Require(receipt.TerminalOutcome == SourceEpochOutcome.Cancelled && receipt.Partial &&
                receipt.TerminalReason == run.Reason,
            "The cancellation receipt lost its terminal reason or partial state; " +
            TerminalDiagnostic(run) + "; " + ReceiptTerminalDiagnostic(receipt));
        Require(identity.Count is > 0 && identity.CompletedCount is > 0 &&
                receipt.CandidateBuildElapsedTicks > 0,
            "The cancellation receipt did not preserve completed partial route counters and live time.");
        RequireMeasuredOperation(receipt, "aggregator_queue_wait");
    }

    private static void PreSessionTerminalsPreserveUnmeasuredMetrics(
        ProjectServicePaths paths)
    {
        using (var failed = CreateV2Fixture(
                   paths, "candidate-cost-pre-session-failure",
                   NullSourceEpochProductionObserver.Instance))
        {
            var handoffBytes = File.ReadAllBytes(failed.WorkerPaths.HandoffPath);
            File.WriteAllText(
                failed.WorkerPaths.HandoffPath,
                "{}\n",
                new UTF8Encoding(false, true));
            var run = failed.RunFullRebuild();
            File.WriteAllBytes(failed.WorkerPaths.HandoffPath, handoffBytes);
            Require(run.Outcome == SourceEpochOutcome.Failed &&
                    run.Reason == "index_worker_control_json_invalid" &&
                    run.WorkerMetrics == null && run.Session.FactoryCreateCount == 0 &&
                    !run.Session.SessionCreated,
                "The pre-session admission failure lost its exact terminal or created a session; " +
                TerminalDiagnostic(run));
            var receipt = PublishAndRead(paths, failed, run);
            Require(receipt.TerminalOutcome == SourceEpochOutcome.Failed &&
                    receipt.TerminalReason == "index_worker_control_json_invalid",
                "The pre-session failure receipt replaced its authoritative terminal; " +
                ReceiptTerminalDiagnostic(receipt));
            RequireWorkerMetricsUnmeasured(receipt);
        }

        using (var cancelled = CreateV2Fixture(
                   paths, "candidate-cost-pre-session-cancellation",
                   NullSourceEpochProductionObserver.Instance))
        using (var cancellation = new CancellationTokenSource())
        {
            cancellation.Cancel();
            var run = cancelled.RunFullRebuild(cancellationToken: cancellation.Token);
            Require(run.Outcome == SourceEpochOutcome.Cancelled &&
                    run.Reason == SourceEpochReason.Cancelled &&
                    run.WorkerMetrics == null && run.Session.FactoryCreateCount == 0 &&
                    !run.Session.SessionCreated,
                "The pre-session cancellation lost its exact terminal or created a session; " +
                TerminalDiagnostic(run));
            var receipt = PublishAndRead(paths, cancelled, run);
            Require(receipt.TerminalOutcome == SourceEpochOutcome.Cancelled &&
                    receipt.TerminalReason == SourceEpochReason.Cancelled,
                "The pre-session cancellation receipt replaced its authoritative terminal; " +
                ReceiptTerminalDiagnostic(receipt));
            RequireWorkerMetricsUnmeasured(receipt);
        }
    }

    private static void ReadbackRejectsDigestCanonicalAndSizeDrift(ProjectServicePaths paths)
    {
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "candidate-cost-readback",
            NullSourceEpochProductionObserver.Instance,
            deferLargeYaml: true,
            commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        fixture.AddIdentityOnly("Assets/Readback.cs", GuidFor(30));
        var run = fixture.RunFullRebuild();
        var receipt = PublishAndRead(paths, fixture, run);
        var resultBytes = File.ReadAllBytes(fixture.WorkerPaths.ResultPath);
        var receiptBytes = File.ReadAllBytes(fixture.WorkerPaths.CostDiagnosticsPath);

        Require(!CandidateCostDiagnosticsStore.TryPublish(
                paths,
                fixture.WorkerPaths.CostDiagnosticsPath,
                receipt with
                {
                    TerminalReason = new string('x',
                        CandidateCostDiagnosticsReceipt.MaximumBytes)
                },
                fixture.Handoff),
            "A diagnostics receipt larger than the explicit maximum was publishable.");

        File.AppendAllText(fixture.WorkerPaths.ResultPath, " ", Encoding.UTF8);
        RequireThrows(() => CandidateCostDiagnosticsStore.Read(
            paths, fixture.WorkerPaths.CostDiagnosticsPath, fixture.Handoff),
            "A changed Worker result digest was accepted.");
        File.WriteAllBytes(fixture.WorkerPaths.ResultPath, resultBytes);

        File.WriteAllBytes(
            fixture.WorkerPaths.CostDiagnosticsPath,
            receiptBytes.Concat(new byte[] { (byte)' ' }).ToArray());
        RequireThrows(() => CandidateCostDiagnosticsStore.Read(
            paths, fixture.WorkerPaths.CostDiagnosticsPath, fixture.Handoff),
            "A noncanonical diagnostics receipt was accepted.");

        File.WriteAllBytes(
            fixture.WorkerPaths.CostDiagnosticsPath,
            Enumerable.Repeat((byte)' ', CandidateCostDiagnosticsReceipt.MaximumBytes + 1)
                .ToArray());
        RequireThrows(() => CandidateCostDiagnosticsStore.Read(
            paths, fixture.WorkerPaths.CostDiagnosticsPath, fixture.Handoff),
            "An oversized diagnostics receipt was accepted.");
    }

    private static void NestedTimingSemanticsAreExplicit()
    {
        var metrics = new IndexWorkerRuntimeMetrics();
        metrics.BeginCandidateBuild();
        using (var route = metrics.BeginRoute(
                   IndexWorkerProductionRouteOwners.IdentityOnly, 0, 4))
        {
            Thread.SpinWait(10_000);
            route.Complete();
        }
        metrics.CompleteCandidateBuild();
        var snapshot = metrics.Capture();
        Require(snapshot.CandidateBuildElapsedTicks > 0 &&
                snapshot.CandidateBuildInclusiveMicroseconds >= 0,
            "Candidate build did not retain monotonic tick and microsecond units.");
        Require(CandidateCostDiagnosticsReceipt.InclusiveNestedTimingSemantics ==
                "inclusive_nested_routes_and_operations_must_not_be_summed",
            "Nested inclusive intervals do not explicitly prohibit summation.");

        var disabled = new IndexWorkerRuntimeMetrics(collectionEnabled: false);
        using (var route = disabled.BeginRoute(
                   IndexWorkerProductionRouteOwners.IdentityOnly, 10, 4))
        {
            route.Complete();
        }
        var disabledSnapshot = disabled.Capture();
        Require(disabledSnapshot.Routes.Count == 0 &&
                disabledSnapshot.CandidateBuildElapsedTicks == 0,
            "Disabled collection fabricated zero-valued measured routes.");
    }

    private static void EnabledDisabledSameWorkloadRecordsOverhead(ProjectServicePaths paths)
    {
        var enabled = MeasureGeneratedWorkload(paths, "enabled", collectionEnabled: true);
        var disabled = MeasureGeneratedWorkload(paths, "disabled", collectionEnabled: false);
        Require(enabled.Run.Outcome == disabled.Run.Outcome &&
                enabled.Run.WorkerMetrics?.ProcessedRecordCount ==
                    disabled.Run.WorkerMetrics?.ProcessedRecordCount &&
                enabled.Run.WorkerMetrics?.IdentityCount ==
                    disabled.Run.WorkerMetrics?.IdentityCount &&
                enabled.Run.WorkerMetrics?.Aggregator.FactCount ==
                    disabled.Run.WorkerMetrics?.Aggregator.FactCount,
            "The enabled and disabled generated workloads changed product behavior.");
        Require(enabled.Run.WorkerMetrics?.CollectionEnabled == true &&
                disabled.Run.WorkerMetrics?.CollectionEnabled == false &&
                disabled.Run.WorkerMetrics?.Routes.Count == 0,
            "The collection control did not isolate candidate-cost instrumentation.");

        LastOverheadEvidence = new CandidateCostOverheadEvidence(
            enabled.ElapsedMicroseconds,
            disabled.ElapsedMicroseconds,
            enabled.CurrentThreadAllocatedBytes,
            disabled.CurrentThreadAllocatedBytes,
            Ratio(enabled.ElapsedMicroseconds, disabled.ElapsedMicroseconds),
            Ratio(enabled.CurrentThreadAllocatedBytes, disabled.CurrentThreadAllocatedBytes),
            "single_generated_sample_ordered_enabled_then_disabled_current_thread_allocations_only_no_threshold");
    }

#if RESDB_PROVIDER_VALIDATION_HARNESS
    private static void EditorOptionalReadMissingAndDisappearing(ProjectServicePaths paths)
    {
        var store = new EditorControlStore(paths.ProjectRoot);
        var statusPath = store.Paths.ServiceStatusPath;
        Directory.CreateDirectory(Path.GetDirectoryName(statusPath)!);
        File.Delete(statusPath);
        Require(!store.TryReadStatus(out var missing, out var missingError) &&
                missing == null && missingError == null,
            "A missing real Editor status file was not reported as unavailable.");

        File.WriteAllText(statusPath, "{}", new UTF8Encoding(false, true));
        EditorControlStore.OptionalReadAfterExistsForValidation = path => File.Delete(path);
        try
        {
            Require(!store.TryReadStatus(out var disappeared, out var disappearedError) &&
                    disappeared == null && disappearedError == null,
                "A real Editor status file disappearing after existence was not controlled.");
        }
        finally
        {
            EditorControlStore.OptionalReadAfterExistsForValidation = null;
            File.Delete(statusPath);
        }
    }

    private static void EditorMalformedAndContainmentFailClosed(ProjectServicePaths paths)
    {
        var store = new EditorControlStore(paths.ProjectRoot);
        var statusPath = store.Paths.ServiceStatusPath;
        Directory.CreateDirectory(Path.GetDirectoryName(statusPath)!);
        File.WriteAllText(statusPath, "{}", new UTF8Encoding(false, true));
        try
        {
            Require(!store.TryReadStatus(out var malformed, out var malformedError) &&
                    malformed == null && !string.IsNullOrWhiteSpace(malformedError),
                "Malformed real Editor status content did not fail closed.");
        }
        finally
        {
            File.Delete(statusPath);
        }

        var escaped = Path.Combine(paths.ProjectRoot, "outside-resdb");
        RequireThrows(() => _ = new EditorControlStore(paths.ProjectRoot, escaped),
            "An Editor control root outside Library/ResDB passed containment.");
    }
#endif

    internal static CandidateCostDiagnosticsReceipt PublishAndRead(
        ProjectServicePaths paths,
        FastRouteIntegrationContractTests.ProductionFixture fixture,
        FastFullRebuildRunResult run)
    {
        var result = CreateWorkerResult(fixture, run);
        Require(FastFullRebuildWorkerProcess.WriteTerminalResultAndCandidateDiagnostics(
                paths, fixture.Handoff, result, run.WorkerMetrics, run.Capacity),
            "The production terminal writer did not publish candidate diagnostics; " +
            TerminalDiagnostic(run));
        return CandidateCostDiagnosticsStore.Read(
            paths, fixture.WorkerPaths.CostDiagnosticsPath, fixture.Handoff);
    }

    private static FastFullRebuildWorkerResult CreateWorkerResult(
        FastRouteIntegrationContractTests.ProductionFixture fixture,
        FastFullRebuildRunResult run)
    {
        var metrics = run.WorkerMetrics;
        var processed = metrics?.ProcessedRecordCount ?? 0;
        var active = fixture.Publisher.ReadActive();
        var nonPublishedActive = active?.Generation ?? "";
        return new FastFullRebuildWorkerResult(
            FastFullRebuildWorkerResult.SchemaFor(fixture.Handoff),
            fixture.Handoff.CommandIdentity,
            fixture.Handoff.ProfileIdentity,
            fixture.Handoff.ResultIdentity,
            fixture.Handoff.JobId,
            fixture.Handoff.WorkerLaunchId,
            fixture.Handoff.Generation,
            run.Outcome,
            run.Reason,
            run.Published,
            run.Recovered,
            run.Published ? "" : nonPublishedActive,
            run.Published ? fixture.Handoff.Generation : nonPublishedActive,
            run.Published ? run.CandidateStatus ?? "" : "",
            run.HandoffSha256 ?? IndexWorkerProtocol.ComputeSha256(
                fixture.WorkerPaths.HandoffPath),
            run.Published ? run.ReceiptSha256 ?? "" : "",
            processed,
            processed,
            metrics?.IdentityCount ?? 0,
            metrics?.Aggregator.FactCount ?? 0,
            run.Published ? active?.DatabaseBytes ?? 0 : 0,
            0,
            0,
            fixture.Handoff.CoveragePolicyIdentity,
            run.Published ? active?.ConflictedMetaSkippedCount : null,
            run.Published ? active?.ConflictedMetaPaths : null,
            run.Published ? active?.ConflictedMetaPathsTruncated : null,
            MetaProjectionOverflowSkippedCount: run.Published
                ? active?.MetaProjectionOverflowSkippedCount : null,
            MetaProjectionOverflowPaths: run.Published
                ? active?.MetaProjectionOverflowPaths : null,
            MetaProjectionOverflowPathsTruncated: run.Published
                ? active?.MetaProjectionOverflowPathsTruncated : null);
    }

    private static (FastFullRebuildRunResult Run, long ElapsedMicroseconds,
        long CurrentThreadAllocatedBytes) MeasureGeneratedWorkload(
            ProjectServicePaths paths,
            string name,
            bool collectionEnabled)
    {
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "candidate-cost-overhead-" + name,
            NullSourceEpochProductionObserver.Instance,
            deferLargeYaml: true,
            commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity,
            diagnosticsCollectionEnabled: collectionEnabled);
        fixture.AddIdentityOnly("Assets/Same.cs", GuidFor(40));
        fixture.AddOrdinaryYaml("Assets/Same.asset", GuidFor(41), GuidFor(940));
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        var run = fixture.RunFullRebuild();
        var elapsed = ElapsedMicroseconds(started);
        var allocated = Math.Max(0,
            GC.GetAllocatedBytesForCurrentThread() - allocatedBefore);
        return (run, elapsed, allocated);
    }

    private static CandidateCostRoute RequireRoute(
        CandidateCostDiagnosticsReceipt receipt,
        string owner,
        long minimumCount)
    {
        var route = receipt.Routes.Single(value => value.Owner == owner);
        Require(route.Measurement == "measured" && route.Count >= minimumCount &&
                route.CompletedCount >= minimumCount,
            "Production route diagnostics were missing for " + owner + ".");
        return route;
    }

    private static CandidateCostOperation RequireMeasuredOperation(
        CandidateCostDiagnosticsReceipt receipt,
        string name)
    {
        var operation = receipt.Operations.Single(value => value.Name == name);
        Require(operation.Measurement == "measured" && operation.Count is >= 0 &&
                operation.InclusiveMicroseconds is >= 0,
            "Candidate diagnostics did not preserve a measured operation for " + name + ".");
        return operation;
    }

    private static void RequireWorkerMetricsUnmeasured(
        CandidateCostDiagnosticsReceipt receipt)
    {
        Require(!receipt.CollectionEnabled && receipt.CandidateBuildElapsedTicks == 0 &&
                receipt.CandidateBuildInclusiveMicroseconds == 0 &&
                receipt.Routes.All(value => value.Measurement == "unmeasured" &&
                    value.Count == null && value.CompletedCount == null &&
                    value.SourceBytes == null && value.MetaBytes == null &&
                    value.InclusiveMicroseconds == null && value.AverageMicroseconds == null) &&
                receipt.Operations
                    .Where(value => value.Name != "capacity_wait")
                    .All(value => value.Measurement == "unmeasured" &&
                        value.Count == null && value.Bytes == null &&
                        value.InclusiveMicroseconds == null && value.AverageMicroseconds == null),
            "Unavailable Worker metrics were represented as measured zero.");
    }

    private static FastRouteIntegrationContractTests.ProductionFixture CreateV2Fixture(
        ProjectServicePaths paths,
        string name,
        ISourceEpochProductionObserver observer) => new(
            paths,
            name,
            observer,
            deferLargeYaml: true,
            commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);

    internal static void PrepareV2Configuration(ProjectServicePaths paths)
    {
        var store = new ExternalControlStore(paths);
        if (File.Exists(store.Paths.ConfigurationPath))
        {
            _ = store.ReadFormalConfiguration();
            return;
        }

        var projectId = Guid.NewGuid().ToString("D");
        var settingsBytes =
            RiceWithoutIce.UnityResDB.Editor.UnityResDBProjectBindingSettings
                .CreateDefaultAdoptionBytes(projectId);
        File.WriteAllBytes(
            Path.Combine(paths.ProjectRoot, "ProjectSettings", "UnityResDBSettings.json"),
            settingsBytes);
        var settings =
            RiceWithoutIce.UnityResDB.Editor.UnityResDBProjectBindingSettings.Parse(
                paths.ProjectRoot,
                settingsBytes);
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
            store.Paths,
            store.Paths.ConfigurationPath,
            configuration,
            replace: false);
    }

    private static CandidateCostRoute RequireRoute(
        IReadOnlyList<CandidateCostRoute> routes,
        string owner,
        long minimumCount)
    {
        var route = routes.Single(value => value.Owner == owner);
        Require(route.Measurement == "measured" && route.Count >= minimumCount &&
                route.CompletedCount >= minimumCount,
            "Production route diagnostics were missing for " + owner + ".");
        return route;
    }

    private static long ElapsedMicroseconds(long started) => checked(
        (Stopwatch.GetTimestamp() - started) * 1_000_000L / Stopwatch.Frequency);

    private static double Ratio(long numerator, long denominator) =>
        denominator == 0 ? double.PositiveInfinity : (double)numerator / denominator;

    private static string TerminalDiagnostic(FastFullRebuildRunResult run) =>
        $"actual_outcome={run.Outcome}; actual_reason={DisplayReason(run.Reason)}; " +
        $"published={run.Published}; actual_candidate_status={run.CandidateStatus ?? "<null>"}";

    private static string ReceiptTerminalDiagnostic(CandidateCostDiagnosticsReceipt receipt) =>
        $"receipt_outcome={receipt.TerminalOutcome}; " +
        $"receipt_reason={DisplayReason(receipt.TerminalReason)}; " +
        $"receipt_partial={receipt.Partial}";

    private static string DisplayReason(string? reason) => reason switch
    {
        null => "<null>",
        "" => "<empty>",
        _ => reason
    };

    private static string GuidFor(int value) => value.ToString("x32");

    private static void RequireThrows(Action action, string message)
    {
        try
        {
            action();
        }
        catch
        {
            return;
        }
        throw new InvalidOperationException(message);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class ThrowOnRouteStartingObserver : ISourceEpochProductionObserver
    {
        public void Observe(SourceEpochProductionObservation observation)
        {
            if (observation.Phase == SourceEpochProductionPhases.RouteStarting)
            {
                throw new IOException("Injected production route failure.");
            }
        }
    }

    private sealed class CancelAfterProgressObserver : ISourceEpochProductionObserver
    {
        private readonly CancellationTokenSource cancellation;

        public CancelAfterProgressObserver(CancellationTokenSource cancellation) =>
            this.cancellation = cancellation;

        public void Observe(SourceEpochProductionObservation observation)
        {
            if (observation.Phase == SourceEpochProductionPhases.Progress &&
                observation.ProcessedRecords >= 1)
            {
                cancellation.Cancel();
            }
        }
    }
}
#endif
