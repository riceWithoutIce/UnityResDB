using System.Diagnostics;
using System.Text;
using Aggregator = Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

internal static class FullRebuildDiagnosticsContractTests
{
    public const int ExpectedFixtureCount = 6;

    public static readonly IReadOnlyList<string> FixtureNames = new[]
    {
        "v2_production_worker_timing_roundtrip",
        "timing_identity_uses_canonical_handoff_and_result",
        "timing_faults_preserve_terminal_outcomes",
        "timing_survives_owned_staging_cleanup",
        "status_counters_use_documented_units",
        "legacy_diagnostics_remain_compatible"
    };

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        using var suite = new DiagnosticsSuite(paths);
        var cases = new Action[]
        {
            suite.ProductionWorkerTimingRoundtrip,
            suite.TimingIdentityUsesCanonicalHandoffAndResult,
            suite.TimingFaultsPreserveTerminalOutcomes,
            suite.TimingSurvivesOwnedStagingCleanup,
            suite.StatusCountersUseDocumentedUnits,
            suite.LegacyDiagnosticsRemainCompatible
        };
        var results = new List<ContractFixtureResult>(ExpectedFixtureCount);
        for (var index = 0; index < cases.Length; index++)
        {
            var result = RunOne(FixtureNames[index], cases[index]);
            results.Add(result);
            if (!result.Passed)
            {
                break;
            }
        }
        return results;
    }

    private sealed class DiagnosticsSuite : IDisposable
    {
        private readonly FullRebuildV2ActivationContractTests.ActivationHarness harness;
        private readonly string commandId = Guid.NewGuid().ToString("D");
        private ExternalProjectServiceAdapter? adapter;
        private FastFullRebuildWorkerResult? result;
        private SourceEpochWorkerFastHandoff? handoff;
        private SourceEpochWorkerPaths? workerPaths;
        private bool serviceCompleted;

        public DiagnosticsSuite(ProjectServicePaths paths)
        {
            harness = new FullRebuildV2ActivationContractTests.ActivationHarness(
                paths,
                "diagnostics");
            harness.AddDuplicateEvidenceProjectionInput();
        }

        public void ProductionWorkerTimingRoundtrip()
        {
            EnsureProductionResult();
            var currentHandoff = RequireValue(handoff, "The production handoff is missing.");
            var currentResult = RequireValue(result, "The production result is missing.");
            var paths = RequireValue(workerPaths, "The production Worker paths are missing.");
            var store = new IndexJobTimingStore(harness.Paths, currentHandoff.JobId);
            var receipt = store.ReadWorker() ?? throw new InvalidOperationException(
                "The production v2 Worker did not publish its phase receipt.");
            receipt.Validate();
            Require(receipt.RequestSchema == SourceEpochWorkerFastHandoff.MetaCoverageSchema &&
                    receipt.ResultSchema == FastFullRebuildWorkerResult.MetaCoverageSchema &&
                    receipt.RequestSha256 == IndexWorkerProtocol.ComputeSha256(paths.HandoffPath) &&
                    receipt.ResultSha256 == IndexWorkerProtocol.ComputeSha256(paths.ResultPath) &&
                    receipt.WorkerLaunchId == currentHandoff.WorkerLaunchId &&
                    receipt.TerminalOutcome == "published" &&
                    receipt.PublishedGeneration == currentResult.Generation &&
                    receipt.Phases.Select(value => value.Name).SequenceEqual(
                        IndexJobPhaseTimingContract.WorkerPhases,
                        StringComparer.Ordinal) &&
                    receipt.Phases.All(value => value.Entered && value.Completed) &&
                    receipt.TotalDurationTicks == receipt.Phases.Sum(value => value.DurationTicks),
                "The production v2 timing receipt lost canonical v3 identity or exact phase partition.");
        }

        public void TimingIdentityUsesCanonicalHandoffAndResult()
        {
            EnsureServiceCompletion();
            var currentHandoff = RequireValue(handoff, "The production handoff is missing.");
            var currentResult = RequireValue(result, "The production result is missing.");
            var paths = RequireValue(workerPaths, "The production Worker paths are missing.");
            var timingStore = new IndexJobTimingStore(harness.Paths, currentHandoff.JobId);
            var service = timingStore.ReadService() ?? throw new InvalidOperationException(
                "The Service did not publish its timing receipt.");
            service.Validate();
            Require(service.WorkerTimingStatus == IndexJobPhaseTimingContract.WorkerTimingValid &&
                    service.WorkerTimingSchema == IndexJobPhaseTimingContract.WorkerSchema &&
                    service.WorkerTimingSha256 == IndexWorkerProtocol.ComputeSha256(
                        timingStore.WorkerPath) &&
                    service.WorkerTimingInvalidReason.Length == 0 &&
                    service.ResultSchema == FastFullRebuildWorkerResult.MetaCoverageSchema &&
                    service.ResultSha256 == IndexWorkerProtocol.ComputeSha256(paths.ResultPath),
                "The Service did not accept the canonical v3 handoff/result-bound Worker timing.");

            var lifecycle = harness.ReadLifecycle(commandId) ?? throw new InvalidOperationException(
                "The production lifecycle receipt is missing.");
            var mismatch = IndexJobPhaseTimingDiagnostics.ObserveWorkerTiming(
                timingStore,
                lifecycle,
                currentResult.Schema,
                new string('0', 64),
                "published",
                currentResult.Generation);
            Require(mismatch.Status == IndexJobPhaseTimingContract.WorkerTimingInvalid &&
                    mismatch.InvalidReason ==
                        IndexJobPhaseTimingContract.WorkerTimingIdentityMismatch,
                "A changed canonical result digest did not invalidate the timing observation.");
        }

        public void TimingFaultsPreserveTerminalOutcomes()
        {
            EnsureProductionResult();
            var activeBefore = harness.Publisher.ReadActive()?.Generation ?? "";
            foreach (var outcome in new[]
                     {
                         SourceEpochOutcome.Converged,
                         SourceEpochOutcome.Failed,
                         SourceEpochOutcome.Cancelled
                     })
            {
                var syntheticCommandId = Guid.NewGuid().ToString("D");
                var syntheticHandoff = harness.WriteHandoff(
                    syntheticCommandId,
                    SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
                    SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
                var syntheticPaths = new SourceEpochWorkerPaths(
                    harness.Paths,
                    syntheticHandoff.JobId);
                var syntheticResult = CreateTerminalResult(
                    syntheticHandoff,
                    syntheticPaths,
                    outcome,
                    activeBefore);
                IndexWorkerProtocol.WriteFastResult(
                    harness.Paths,
                    syntheticPaths.ResultPath,
                    syntheticResult,
                    syntheticHandoff);
                var resultHashBefore = IndexWorkerProtocol.ComputeSha256(
                    syntheticPaths.ResultPath);
                var timingStore = new IndexJobTimingStore(
                    harness.Paths,
                    syntheticHandoff.JobId);
                Directory.CreateDirectory(timingStore.WorkerPath);
                var published = FastFullRebuildWorkerProcess.TryPublishWorkerTiming(
                    harness.Paths,
                    syntheticHandoff,
                    syntheticResult,
                    CompleteWorkerTiming());
                Require(!published &&
                        resultHashBefore == IndexWorkerProtocol.ComputeSha256(
                            syntheticPaths.ResultPath) &&
                        (harness.Publisher.ReadActive()?.Generation ?? "") == activeBefore,
                    $"A {outcome} timing write fault changed the terminal result or active generation.");
            }
        }

        public void TimingSurvivesOwnedStagingCleanup()
        {
            EnsureProductionResult();
            var currentHandoff = RequireValue(handoff, "The production handoff is missing.");
            var sourceEpochPaths = RequireValue(
                workerPaths,
                "The production Worker paths are missing.");
            var timingStore = new IndexJobTimingStore(harness.Paths, currentHandoff.JobId);
            var standardWorkerPaths = new IndexWorkerPaths(
                harness.Paths,
                currentHandoff.JobId);
            Require(!Directory.Exists(sourceEpochPaths.CandidateRoot) &&
                    File.Exists(timingStore.WorkerPath) &&
                    Path.GetDirectoryName(timingStore.WorkerPath) ==
                        standardWorkerPaths.ControlRoot &&
                    !timingStore.WorkerPath.StartsWith(
                        sourceEpochPaths.CandidateRoot + Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase),
                "Owned candidate cleanup removed or owned the durable Worker timing receipt.");
        }

        public void StatusCountersUseDocumentedUnits()
        {
            EnsureServiceCompletion();
            var active = harness.Publisher.ReadActiveForQuery() ??
                throw new InvalidOperationException("The generated active generation is missing.");
            using var query = ExternalGenerationQuerySession.Open(
                new ExternalQueryWireIdentity(
                    harness.Configuration.ProjectId,
                    harness.Configuration.InstanceId,
                    harness.Configuration.ConfigurationHash),
                active,
                CancellationToken.None);
            Require(query.Context.EvidenceCount > query.Context.EdgeCount &&
                    query.Context.EvidenceCount == RequireValue(
                        result,
                        "The production result is missing.").FactCount,
                "Generated duplicate evidence did not project to fewer distinct relation edges.");

            var statusSource = new ProductionExternalServiceStatusV2Source(
                harness.Publisher,
                new FullRebuildImportQueueV2(harness.Paths, harness.Configuration));
            var statusAdapter = new ExternalProjectServiceAdapter(
                harness.Store,
                active.Generation,
                statusV2Source: statusSource);
            Require(statusAdapter.ProcessOnce(),
                "The generated project status projection did not complete.");
            var status = harness.Store.ReadStatusV2(harness.Configuration) ??
                throw new InvalidOperationException("The generated v2 project status is missing.");
            Require(status.ActiveGeneration == query.Context.Generation &&
                    status.AssetCount == query.Context.AssetCount &&
                    status.EdgeCount == query.Context.EdgeCount &&
                    status.EdgeCount < query.Context.EvidenceCount,
                "Project status did not project distinct relation edges for the same generation.");
        }

        public void LegacyDiagnosticsRemainCompatible()
        {
            foreach (var coverage in new string?[]
                     {
                         null,
                         SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity
                     })
            {
                var commandId = Guid.NewGuid().ToString("D");
                var command = coverage == null
                    ? SourceEpochWorkerFastHandoff.ExpectedCommandIdentity
                    : SourceEpochWorkerFastHandoff.CanonicalCommandIdentity;
                var legacyHandoff = harness.WriteHandoff(commandId, command, coverage);
                var legacyPaths = new SourceEpochWorkerPaths(harness.Paths, legacyHandoff.JobId);
                var legacyResult = CreateTerminalResult(
                    legacyHandoff,
                    legacyPaths,
                    SourceEpochOutcome.Failed,
                    harness.Publisher.ReadActive()?.Generation ?? "");
                IndexWorkerProtocol.WriteFastResult(
                    harness.Paths,
                    legacyPaths.ResultPath,
                    legacyResult,
                    legacyHandoff);
                Require(FastFullRebuildWorkerProcess.TryPublishWorkerTiming(
                            harness.Paths,
                            legacyHandoff,
                            legacyResult,
                            CompleteWorkerTiming()),
                    "A legacy timing receipt could not be published.");
                var receipt = new IndexJobTimingStore(harness.Paths, legacyHandoff.JobId)
                    .ReadWorker() ?? throw new InvalidOperationException(
                        "A legacy timing receipt is missing.");
                receipt.Validate();
                Require(receipt.RequestSchema == legacyHandoff.Schema &&
                        receipt.ResultSchema == legacyResult.Schema &&
                        receipt.TerminalOutcome == "failed",
                    "A legacy timing identity changed while adding v3 diagnostics.");
            }
        }

        public void Dispose() => harness.Dispose();

        private void EnsureProductionResult()
        {
            if (result != null)
            {
                return;
            }

            adapter = harness.AdmitV2(commandId);
            result = harness.RunProductionV2(adapter, commandId);
            Require(result.Published && result.Outcome == SourceEpochOutcome.Converged,
                "The generated production v2 Worker did not publish.");
            workerPaths = new SourceEpochWorkerPaths(harness.Paths, result.JobId);
            handoff = IndexWorkerProtocol.ReadFastHandoff(
                harness.Paths,
                workerPaths.HandoffPath).Handoff;
        }

        private void EnsureServiceCompletion()
        {
            EnsureProductionResult();
            if (serviceCompleted)
            {
                return;
            }

            RequireValue(adapter, "The production adapter is missing.")
                .CompleteActiveFastIndex(RequireValue(result, "The production result is missing."));
            serviceCompleted = true;
        }

        private static FastFullRebuildWorkerResult CreateTerminalResult(
            SourceEpochWorkerFastHandoff handoff,
            SourceEpochWorkerPaths paths,
            string outcome,
            string activeBefore)
        {
            var published = outcome == SourceEpochOutcome.Converged;
            return new FastFullRebuildWorkerResult(
                Schema: FastFullRebuildWorkerResult.SchemaFor(handoff),
                CommandIdentity: handoff.CommandIdentity,
                ProfileIdentity: handoff.ProfileIdentity,
                ResultIdentity: handoff.ResultIdentity,
                JobId: handoff.JobId,
                WorkerLaunchId: handoff.WorkerLaunchId,
                Generation: handoff.Generation,
                Outcome: outcome,
                Reason: published
                    ? SourceEpochReason.None
                    : outcome == SourceEpochOutcome.Cancelled
                        ? SourceEpochReason.Cancelled
                        : SourceEpochReason.RouteFailure,
                Published: published,
                Recovered: false,
                ActiveGenerationBefore: activeBefore,
                ActiveGenerationAfter: published ? handoff.Generation : activeBefore,
                CandidateStatus: published ? "valid_complete" : "",
                HandoffSha256: IndexWorkerProtocol.ComputeSha256(paths.HandoffPath),
                ReceiptSha256: published ? new string('1', 64) : "",
                ProcessedRecords: 1,
                TotalRecords: 1,
                IdentityCount: 1,
                FactCount: 1,
                DatabaseBytes: published ? 1 : 0,
                ElapsedMilliseconds: 1,
                PeakWorkingSetBytes: 1,
                CoveragePolicyIdentity: handoff.CoveragePolicyIdentity,
                ConflictedMetaSkippedCount: published &&
                    handoff.CoveragePolicyIdentity ==
                        SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity ? 0 : null,
                ConflictedMetaPaths: published &&
                    handoff.CoveragePolicyIdentity ==
                        SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity
                            ? Array.Empty<string>()
                            : null,
                ConflictedMetaPathsTruncated: published &&
                    handoff.CoveragePolicyIdentity ==
                        SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity ? false : null);
        }

        private static IndexJobTimingSnapshot CompleteWorkerTiming()
        {
            var timer = IndexJobPhaseTimer.TryStart(IndexJobPhaseTimingContract.WorkerPhases) ??
                throw new InvalidOperationException("The generated Worker timer did not start.");
            for (var index = 1;
                 index < IndexJobPhaseTimingContract.WorkerPhases.Length - 1;
                 index++)
            {
                timer.MoveTo(IndexJobPhaseTimingContract.WorkerPhases[index]);
            }
            timer.EnterTerminal(completedCurrentPhase: true);
            return timer.Stop() ?? throw new InvalidOperationException(
                "The generated Worker timing partition did not complete.");
        }
    }

    private static ContractFixtureResult RunOne(string name, Action action)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            action();
            return new ContractFixtureResult(
                name,
                true,
                stopwatch.ElapsedTicks * 1_000_000L / Stopwatch.Frequency,
                null);
        }
        catch (Exception exception)
        {
            return new ContractFixtureResult(
                name,
                false,
                stopwatch.ElapsedTicks * 1_000_000L / Stopwatch.Frequency,
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static T RequireValue<T>(T? value, string message) where T : class =>
        value ?? throw new InvalidOperationException(message);

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
