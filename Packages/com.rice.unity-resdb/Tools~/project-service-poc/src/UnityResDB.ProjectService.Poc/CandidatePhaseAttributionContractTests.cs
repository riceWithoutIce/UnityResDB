#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class CandidatePhaseAttributionContractTests
{
    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        CandidateCostDiagnosticsContractTests.PrepareV2Configuration(paths);
        var cases = new (string Name, Action Test)[]
        {
            ("phase_local_ticks_exclude_only_own_bridge_and_record_throwing_finalization", LocalBoundaries),
            ("phase_bridge_wait_preserves_incomplete_failure_and_cancellation", BridgeWait),
            ("phase_production_ordinary_routes_publish_bound_v2_fixed_receipt", () => Production(paths)),
            ("phase_production_cancellation_retains_partial_and_no_publication", () => Cancelled(paths)),
            ("phase_production_failure_retains_reason_and_no_publication", () => Failed(paths)),
            ("phase_diagnostic_failure_preserves_result_and_bounded_codec", () => DiagnosticFailure(paths))
        };
        var results = new List<ContractFixtureResult>();
        foreach (var item in cases)
        {
            var started = Stopwatch.GetTimestamp();
            try
            {
                item.Test();
                results.Add(new(item.Name, true, Elapsed(started), null));
            }
            catch (Exception error)
            {
                results.Add(new(item.Name, false, Elapsed(started), error.ToString().ReplaceLineEndings(" ")));
                break;
            }
        }
        return results;
    }

    private static void LocalBoundaries()
    {
        var totals = new CandidatePhaseAttributionMetrics(true);
        long clock = 0;
        var first = new OrdinaryYamlPhaseMeasurement(totals, () => clock);
        var concurrent = new OrdinaryYamlPhaseMeasurement(totals, () => clock);
        using (first.BeginProviderCore())
        {
            clock = 20;
            using (first.BeginBridgePublication()) { clock = 50; }
            using (concurrent.BeginBridgePublication()) { clock = 60; }
            clock = 100;
        }
        var initiating = new IOException("initiating-finalization-failure");
        try
        {
            using var finalization = first.BeginIdentityMetaFinalization();
            clock = 120;
            throw initiating;
        }
        catch (IOException error) { Require(ReferenceEquals(error, initiating), "Timing replaced failure."); }
        var captured = totals.Capture();
        captured.Validate(Stopwatch.Frequency, true);
        Require(captured.Phases[0].StopwatchTicks == 70 && captured.Phases[0].Count == 1 &&
            captured.Phases[1].StopwatchTicks == 40 && captured.Phases[1].Count == 2 &&
            captured.Phases[3].StopwatchTicks == 20 && captured.Phases[3].Count == 1,
            "Phase intervals included another parser's bridge, lost partial work, or double-converted ticks.");
        var disabled = new CandidatePhaseAttributionMetrics(false);
        using (new OrdinaryYamlPhaseMeasurement(disabled,
            () => throw new IOException("disabled clock must not run")).BeginProviderCore()) { }
        disabled.Capture().Validate(Stopwatch.Frequency, false);
    }

    private static void BridgeWait()
    {
        foreach (var cancel in new[] { false, true })
        {
            var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var measurement = new Aggregator.ProviderBridgeWaitMeasurement();
            var error = new IOException("initiating-bridge-failure");
            var waiting = Task.Run(() => measurement.GetResult(new ValueTask(pending.Task)));
            Require(SpinWait.SpinUntil(() => measurement.Count == 1, 5_000),
                "Bridge did not enter the deterministic pending wait.");
            if (cancel) pending.SetCanceled(); else pending.SetException(error);
            try
            {
                waiting.GetAwaiter().GetResult();
                throw new InvalidOperationException("Bridge swallowed terminal failure.");
            }
            catch (IOException actual) { Require(!cancel && ReferenceEquals(actual, error), "Bridge replaced failure."); }
            catch (OperationCanceledException) { Require(cancel, "Bridge replaced failure with cancellation."); }
            Require(measurement.Count == 1 && measurement.StopwatchTicks > 0,
                "Incomplete failed/cancelled bridge wait was not observed.");
        }
        var synchronous = new Aggregator.ProviderBridgeWaitMeasurement();
        synchronous.GetResult(ValueTask.CompletedTask);
        Require(synchronous.Count == 0 && synchronous.StopwatchTicks == 0,
            "Completed publication fabricated synchronous wait.");
    }

    private static void Production(ProjectServicePaths paths)
    {
        using var fixture = Create(paths, "phase-production");
        fixture.AddOrdinaryYaml("Assets/One.asset", GuidFor(1), GuidFor(900));
        fixture.AddOrdinaryYaml("Assets/Two.asset", GuidFor(2), GuidFor(901));
        var run = fixture.RunFullRebuild();
        Require(run.Outcome == SourceEpochOutcome.Converged && run.Published,
            "Generated production workload failed: " + run.Reason);
        var receipt = CandidateCostDiagnosticsContractTests.PublishAndRead(paths, fixture, run);
        Require(receipt.Schema == CandidateCostDiagnosticsReceipt.ExpectedSchema && !receipt.Partial &&
            receipt.Routes.Count == 4 && receipt.Operations.Count == 14 &&
            receipt.PhaseAttribution.Phases[0].Count == 2 &&
            receipt.PhaseAttribution.Phases[1].Count >= 6 &&
            receipt.PhaseAttribution.Phases[3].Count == 2,
            "Production ordinary route did not populate distinct phase scopes.");
        Require(receipt.ResultSha256 == IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.ResultPath) &&
            receipt.ReceiptBytes == File.ReadAllBytes(fixture.WorkerPaths.CostDiagnosticsPath).Length &&
            receipt.ReceiptBytes <= CandidateCostDiagnosticsReceipt.MaximumBytes,
            "v2 diagnostic codec lost canonical result binding or byte bound.");
        receipt.PhaseAttribution.Validate(Stopwatch.Frequency, true);
        // The Worker codec encodes enums as snake_case strings. The previous
        // ExternalControl codec used integers for ResultMode, so sizing and
        // strict read-back disagreed with the bytes actually written.
        Require(CandidateCostDiagnosticsStore.TryPublish(paths, fixture.WorkerPaths.CostDiagnosticsPath,
            receipt, fixture.Handoff), "Canonical candidate-cost publication was not idempotent.");
        foreach (var mode in new[] { Aggregator.AggregatorResultMode.Detailed, Aggregator.AggregatorResultMode.Summary })
        {
            var copy = receipt with { ValidationBreakdown = receipt.ValidationBreakdown! with { ResultMode = mode } };
            for (var i = 0; i < 4; i++) copy = copy with
                { ReceiptBytes = IndexWorkerProtocol.SerializeCandidateCostDiagnostics(copy).Length };
            var path = fixture.WorkerPaths.CostDiagnosticsPath + "." + mode;
            Require(CandidateCostDiagnosticsStore.TryPublish(paths, path, copy, fixture.Handoff),
                "Enum-bearing candidate-cost receipt did not publish.");
            var decoded = CandidateCostDiagnosticsStore.Read(paths, path, fixture.Handoff);
            Require(decoded.ValidationBreakdown?.ResultMode == mode && decoded.ReceiptBytes == File.ReadAllBytes(path).Length &&
                Encoding.UTF8.GetString(File.ReadAllBytes(path)).Contains("\"result_mode\":\"" + mode.ToString().ToLowerInvariant() + "\""),
                "Candidate-cost enum bytes/size did not round-trip through the Worker codec.");
            File.AppendAllText(path, " ");
            try { _ = CandidateCostDiagnosticsStore.Read(paths, path, fixture.Handoff); throw new InvalidOperationException("Tampered diagnostics passed strict canonical read."); }
            catch (ProjectServiceContractException) { }
        }
    }

    private static void Cancelled(ProjectServicePaths paths)
    {
        using var cancellation = new CancellationTokenSource();
        using var fixture = Create(paths, "phase-cancel", new CancelOnProgress(cancellation));
        fixture.AddOrdinaryYaml("Assets/One.asset", GuidFor(10), GuidFor(900));
        fixture.AddOrdinaryYaml("Assets/Two.asset", GuidFor(11), GuidFor(901));
        var activeBefore = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "Cancellation fixture lost the preceding successful publication baseline.");
        var run = fixture.RunFullRebuild(cancellationToken: cancellation.Token);
        Require(run.Outcome == SourceEpochOutcome.Cancelled,
            $"Cancellation outcome changed: outcome={run.Outcome}; reason={run.Reason}.");
        Require(run.Reason == SourceEpochReason.Cancelled,
            $"Cancellation reason changed: reason={run.Reason}.");
        Require(!run.Published, $"Cancellation published: published={run.Published}; reason={run.Reason}.");
        RequireActiveUnchanged(fixture.Publisher, activeBefore, "Cancellation");
        var receipt = CandidateCostDiagnosticsContractTests.PublishAndRead(paths, fixture, run);
        Require(receipt.Partial, $"Cancelled receipt lost partial state: partial={receipt.Partial}.");
        Require(receipt.TerminalOutcome == run.Outcome && receipt.TerminalReason == run.Reason,
            $"Cancelled receipt changed terminal: outcome={receipt.TerminalOutcome}; reason={receipt.TerminalReason}; " +
            $"expected_outcome={run.Outcome}; expected_reason={run.Reason}.");
        Require(receipt.PhaseAttribution.Phases[0].Count > 0,
            $"Cancelled provider phase lost partial work: count={receipt.PhaseAttribution.Phases[0].Count}.");
        Require(!Directory.Exists(fixture.WorkerPaths.CandidateRoot), "Cancelled candidate cleanup was lost.");
    }

    private static void Failed(ProjectServicePaths paths)
    {
        using var fixture = Create(paths, "phase-failure");
        fixture.AddOrdinaryYaml("Assets/Broken.asset", GuidFor(20), GuidFor(900));
        File.WriteAllText(Path.Combine(fixture.SourceRoot, "Broken.asset"),
            "%YAML 1.1\n--- !u!114 &1\nMonoBehaviour:\n  bad: [unterminated\n", new UTF8Encoding(false));
        var activeBefore = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "Failure fixture lost the preceding successful publication baseline.");
        var run = fixture.RunFullRebuild();
        Require(run.Outcome == SourceEpochOutcome.Failed,
            $"Broken generated YAML changed failure outcome: outcome={run.Outcome}; reason={run.Reason}.");
        Require(!run.Published, $"Failed YAML published: published={run.Published}; reason={run.Reason}.");
        RequireActiveUnchanged(fixture.Publisher, activeBefore, "Failure");
        var receipt = CandidateCostDiagnosticsContractTests.PublishAndRead(paths, fixture, run);
        Require(receipt.Partial, $"Failed receipt lost partial state: partial={receipt.Partial}.");
        Require(receipt.TerminalOutcome == run.Outcome && receipt.TerminalReason == run.Reason,
            $"Failed receipt changed terminal: outcome={receipt.TerminalOutcome}; reason={receipt.TerminalReason}; " +
            $"expected_outcome={run.Outcome}; expected_reason={run.Reason}.");
        Require(receipt.PhaseAttribution.Phases[0].Count == 1,
            $"Failed provider phase lost attempt count: count={receipt.PhaseAttribution.Phases[0].Count}.");
        Require(!Directory.Exists(fixture.WorkerPaths.CandidateRoot), "Failed candidate cleanup was lost.");
    }

    private static void RequireActiveUnchanged(Aggregator.ImmutableGenerationPublisher publisher,
        Aggregator.PublishedGeneration activeBefore, string scenario)
    {
        // ReadActive validates the pointer, manifest and actual database against their content digests.
        var activeAfter = publisher.ReadActive();
        Require(activeAfter?.Generation == activeBefore.Generation,
            $"{scenario} changed active generation: before={activeBefore.Generation}; after={activeAfter?.Generation ?? "<null>"}.");
        Require(activeAfter?.LogicalContentSha256 == activeBefore.LogicalContentSha256,
            $"{scenario} changed active logical content: before={activeBefore.LogicalContentSha256}; after={activeAfter?.LogicalContentSha256 ?? "<null>"}.");
        Require(activeAfter?.DatabaseSha256 == activeBefore.DatabaseSha256 &&
            activeAfter?.DatabaseBytes == activeBefore.DatabaseBytes,
            $"{scenario} changed active database: before_sha256={activeBefore.DatabaseSha256}; " +
            $"after_sha256={activeAfter?.DatabaseSha256 ?? "<null>"}; before_bytes={activeBefore.DatabaseBytes}; " +
            $"after_bytes={activeAfter?.DatabaseBytes}.");
    }

    private static void DiagnosticFailure(ProjectServicePaths paths)
    {
        using var fixture = Create(paths, "phase-diagnostic-failure");
        fixture.AddOrdinaryYaml("Assets/One.asset", GuidFor(30), GuidFor(900));
        var run = fixture.RunFullRebuild();
        var receipt = CandidateCostDiagnosticsContractTests.PublishAndRead(paths, fixture, run);
        var resultHash = IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.ResultPath);
        var active = fixture.Publisher.ReadActive();
        var invalid = receipt with { PhaseAttribution = receipt.PhaseAttribution with
            { TimingSemantics = new string('x', CandidateCostDiagnosticsReceipt.MaximumBytes) } };
        Require(!CandidateCostDiagnosticsStore.TryPublish(paths, fixture.WorkerPaths.CostDiagnosticsPath,
            invalid, fixture.Handoff), "Invalid/oversize phase diagnostic became publishable.");
        var directoryAsFile = paths.CreateCaseRoot("phase-diagnostic-directory-as-file");
        Directory.CreateDirectory(directoryAsFile);
        Require(!CandidateCostDiagnosticsStore.TryPublish(paths, directoryAsFile, receipt, fixture.Handoff),
            "Diagnostic ownership failure was not isolated.");
        Require(resultHash == IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.ResultPath) &&
            fixture.Publisher.ReadActive()?.Generation == active?.Generation && run.Published,
            "Diagnostic serialization/publication failure changed result or active generation.");
    }

    private static FastRouteIntegrationContractTests.ProductionFixture Create(ProjectServicePaths paths,
        string name, ISourceEpochProductionObserver? observer = null) => new(paths, name,
        observer ?? NullSourceEpochProductionObserver.Instance, deferLargeYaml: true,
        commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
        coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
    private static string GuidFor(int value) => value.ToString("x32");
    private static long Elapsed(long start) => CandidatePhaseAttribution.ToMicroseconds(
        Stopwatch.GetTimestamp() - start, Stopwatch.Frequency);
    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }
    private sealed class CancelOnProgress(CancellationTokenSource cancellation) : ISourceEpochProductionObserver
    {
        public void Observe(SourceEpochProductionObservation observation)
        {
            if (observation.Phase == SourceEpochProductionPhases.Progress && observation.ProcessedRecords >= 1)
                cancellation.Cancel();
        }
    }
}
#endif
