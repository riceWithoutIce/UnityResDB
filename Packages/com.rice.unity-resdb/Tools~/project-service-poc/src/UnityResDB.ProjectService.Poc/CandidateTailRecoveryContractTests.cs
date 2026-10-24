#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class CandidateTailRecoveryContractTests
{
    internal static void DurablePhaseAndAck(ProjectServicePaths parent)
    {
        using var fixture = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "tail-status");
        var handoff = Handoff(fixture);
        var statusPath = new IndexWorkerPaths(fixture.Paths, handoff.JobId).StatusPath;
        using var process = Process.GetCurrentProcess();
        long sequence = 0;
        var activeWriters = 0;
        var overlap = false;
        var progress = new FastFullRebuildProgressObserver(value =>
        {
            if (Interlocked.Increment(ref activeWriters) != 1) overlap = true;
            try
            {
                IndexWorkerProtocol.WriteStatus(fixture.Paths, statusPath, new(
                    IndexWorkerStatus.ExpectedSchema, handoff.JobId, handoff.WorkerLaunchId,
                    process.Id, process.StartTime.ToUniversalTime().Ticks, value.Phase,
                    ++sequence, DateTimeOffset.UtcNow, value.ProcessedRecords, value.TotalRecords,
                    value.CancellationObservedUtc != null)
                {
                    CancellationObservedUtc = value.CancellationObservedUtc,
                    CancellationObservedPhase = value.CancellationObservedPhase
                });
            }
            finally { Interlocked.Decrement(ref activeWriters); }
        });
        foreach (var phase in new[] { SourceEpochProductionPhases.CandidateFinalization,
            SourceEpochProductionPhases.CandidateValidation, SourceEpochProductionPhases.CandidateValidationCompleted,
            SourceEpochProductionPhases.CandidateDispose, SourceEpochProductionPhases.CandidateDisposeCompleted,
            SourceEpochProductionPhases.CandidateOwnership, SourceEpochProductionPhases.CandidateReceipt,
            SourceEpochProductionPhases.CandidatePublication })
        {
            progress.Observe(phase);
            Require(IndexWorkerProtocol.ReadStatus(fixture.Paths, statusPath).Phase == phase,
                "A phase boundary did not reach durable status before returning.");
        }
        Require(!File.ReadAllText(statusPath).Contains("cancellation_observed_", StringComparison.Ordinal),
            "An unacknowledged status changed its legacy optional shape.");
        progress.Observe(SourceEpochProductionPhases.CandidateValidation);
        progress.AcknowledgeCancellation();
        var ack = IndexWorkerProtocol.ReadStatus(fixture.Paths, statusPath);
        Require(ack.Phase == SourceEpochProductionPhases.CandidateValidation && ack.CancellationRequested &&
            ack.CancellationObservedUtc != null && ack.CancellationObservedPhase == ack.Phase,
            "Cancellation erased execution phase or failed to persist observation time/phase.");
        Parallel.Invoke(() => { for (var i = 0; i < 8; i++) progress.PublishHeartbeat(); },
            () => { for (var i = 0; i < 8; i++) progress.Observe(SourceEpochProductionPhases.CandidateDispose); });
        progress.AcknowledgeCancellation();
        var latest = IndexWorkerProtocol.ReadStatus(fixture.Paths, statusPath);
        Require(!overlap && !progress.StatusWriteFailed && latest.HeartbeatSequence == sequence &&
            latest.Phase == SourceEpochProductionPhases.CandidateDispose &&
            latest.CancellationObservedUtc == ack.CancellationObservedUtc &&
            latest.CancellationObservedPhase == ack.Phase, "Status writers raced or changed the first acknowledgement.");
        var failed = new FastFullRebuildProgressObserver(_ => throw new IOException("diagnostic failure"));
        failed.Observe(SourceEpochProductionPhases.CandidateValidation);
        failed.AcknowledgeCancellation();
        Require(failed.StatusWriteFailed && failed.Capture().Phase == SourceEpochProductionPhases.CandidateValidation,
            "Diagnostic failure replaced execution phase.");
    }

    internal static void ValidationFollowsDrain(ProjectServicePaths parent)
    {
        foreach (var cancel in new[] { false, true })
        {
            var root = parent.CreateCaseRoot("tail-validation-" + cancel);
            using var cancellation = new CancellationTokenSource();
            var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var phases = new List<bool>();
            Aggregator.SingleWriterFactAggregator? writer = null;
            writer = new Aggregator.SingleWriterFactAggregator(Path.Combine(root, "candidate.sqlite"),
                new Aggregator.AggregatorLimits(8, 4, new(4, 4096), new(4, 4096)),
                cancellationToken: cancellation.Token, writerStartGate: start.Task,
                candidateValidationObserver: complete =>
                {
                    Require(writer!.CaptureMetrics().ProcessedMessageCount == 1,
                        "Validation was announced before the writer drained the catalog barrier.");
                    phases.Add(complete);
                    if (!complete && cancel) cancellation.Cancel();
                });
            try
            {
                writer.PublishAsync(new Aggregator.CandidateCatalogCompleted(0, 0, 0, 0)).AsTask().GetAwaiter().GetResult();
                var completion = writer.CompleteAsync();
                Require(phases.Count == 0 && !completion.IsCompleted, "Drain was mislabeled as validation.");
                start.SetResult();
                try { completion.GetAwaiter().GetResult(); Require(!cancel, "Cancelled validation completed."); }
                catch (OperationCanceledException) { Require(cancel, "Successful validation cancelled."); }
                Require(phases.SequenceEqual(cancel ? new[] { false } : new[] { false, true }),
                    "Validation completion was fabricated or lost.");
            }
            finally { start.TrySetResult(); writer.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
        }
    }

    internal static void OwnedRecoveryGuards(ProjectServicePaths parent)
    {
        using var child = Process.Start(new ProcessStartInfo("cmd.exe")
        {
            Arguments = "/d /c exit 0", UseShellExecute = false, CreateNoWindow = true
        }) ?? throw new InvalidOperationException("Generated exit-proof helper did not start.");
        var childId = child.Id;
        var childStart = child.StartTime.ToUniversalTime().Ticks;
        Require(child.WaitForExit(5000), "Generated exit-proof helper did not exit.");
        using var current = Process.GetCurrentProcess();
        foreach (var scenario in new[] { "missing", "live", "identity", "lock", "receipt", "result", "ownership", "active-drift", "safe" })
        {
            using var fixture = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "tail-clean-" + scenario);
            var handoff = Handoff(fixture);
            var worker = new SourceEpochWorkerPaths(fixture.Paths, handoff.JobId);
            var storage = new SourceEpochWorkerCandidateStorage();
            storage.Prepare(fixture.Paths, worker);
            var other = new SourceEpochWorkerPaths(fixture.Paths, "job-other");
            storage.Prepare(fixture.Paths, other);
            var identity = scenario == "missing" ? null : new IndexWorkerLaunchObservation(
                scenario == "identity" ? Guid.NewGuid().ToString("D") : handoff.WorkerLaunchId,
                scenario == "live" ? current.Id : childId,
                scenario == "live" ? current.StartTime.ToUniversalTime().Ticks : childStart);
            var lockPath = new IndexWorkerPaths(fixture.Paths, handoff.JobId).WorkerLockPath;
            Directory.CreateDirectory(Path.GetDirectoryName(lockPath)!);
            using var locked = scenario == "lock"
                ? new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None) : null;
            if (scenario == "receipt") File.WriteAllText(worker.ReceiptPath, "retained receipt evidence");
            if (scenario == "result") File.WriteAllText(worker.ResultPath, "retained terminal evidence");
            if (scenario == "ownership") File.WriteAllText(worker.CandidateMarkerPath, "not-owned");
            var secondary = new List<FullRebuildFailureDetail>();
            ProductionFastFullRebuildJob.TryCleanupOwnedCandidateAfterWorkerExit(fixture.Paths, worker,
                scenario == "active-drift" ? Guid.NewGuid().ToString("D") : "", handoff, identity, secondary);
            Require(Directory.Exists(worker.CandidateRoot) == (scenario != "safe") &&
                Directory.Exists(other.CandidateRoot), "Recovery removed unsafe or unrelated staging: " + scenario);
            Require(scenario == "safe" ? secondary.Count == 0 : secondary.Count > 0,
                "Recovery lost its preservation reason: " + scenario);
            Require(File.Exists(worker.ResultPath + ".cleanup.json"), "Cleanup evidence was not retained.");
        }
    }

    internal static void TailFailureAttribution()
    {
        Require(FastFullRebuildStageNames.FromWorkerPhase("candidate_validation") == FastFullRebuildStageNames.IntegrityReduction &&
            FastFullRebuildStageNames.FromWorkerPhase("candidate_finalization") == FastFullRebuildStageNames.IntegrityReduction &&
            FastFullRebuildStageNames.FromWorkerPhase("candidate_dispose") == FastFullRebuildStageNames.CleanupRecovery &&
            FastFullRebuildStageNames.FromWorkerPhase("candidate_receipt") == FastFullRebuildStageNames.AggregatorSqlitePublication &&
            FastFullRebuildStageNames.FromWorkerPhase(null) == FastFullRebuildStageNames.AdmissionIdentity,
            "Tail failure attribution fabricated admission or publication stage.");
    }

    private static SourceEpochWorkerFastHandoff Handoff(FullRebuildV2ActivationContractTests.ActivationHarness fixture) =>
        fixture.WriteHandoff(Guid.NewGuid().ToString("D"), SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }
}
#endif
