using System.Diagnostics;
using System.Text;
using UnityResDBProjectBindingSettings =
    RiceWithoutIce.UnityResDB.Editor.UnityResDBProjectBindingSettings;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ExternalControlObservation(
    int FixedCommandSlots,
    bool UnityCanonicalCompatible,
    bool CrashRecoveryCompleted,
    bool InvalidRequestsPreserved,
    bool FirstFullGatePassed,
    bool RunControlPassed,
    bool IdleClosePassed,
    bool BusyDrainPassed,
    bool DeadEditorDetected,
    long MaximumObservedStatusBytes);

internal sealed record ExternalControlContractExecution(
    IReadOnlyList<ContractFixtureResult> Fixtures,
    ExternalControlObservation Observation);

internal static class ExternalControlContractTests
{
    private const string ProjectId = "420f8e7b-358b-4a26-a3cd-5d6cd4ff3d47";
    private const string ForeignProjectId = "84224f24-e03a-42ed-9705-d236456575ca";
    private const string SessionId = "834784c0-c717-413a-8481-f0a0b7786b89";
    private const long EditorProcessId = 4242;
    private const long EditorProcessStartUnixMs = 1_785_146_400_000;

    public static ExternalControlContractExecution Run(ProjectServicePaths paths)
    {
        var context = new ExternalControlContractContext(paths);
        var fixtures = new (string Name, Action<ExternalControlContractContext> Run)[]
        {
            ("unity_canonical_config_and_editor_session", UnityCanonicalCompatibility),
            ("fixed_claim_ack_and_crash_recovery", FixedClaimAckAndCrashRecovery),
            ("terminal_index_recovery_matrix", TerminalIndexRecoveryMatrix),
            ("lifecycle_receipt_ordering_and_terminal_evidence", LifecycleReceiptOrderingAndTerminalEvidence),
            ("post_launch_missing_result_fails_closed", PostLaunchMissingResultFailsClosed),
            ("worker_launch_id_is_source_bound", WorkerLaunchIdIsSourceBound),
            ("lifecycle_receipt_conflicts_fail_closed", LifecycleReceiptConflictsFailClosed),
            ("lifecycle_receipt_is_canonical_bounded_and_retried", LifecycleReceiptIsCanonicalBoundedAndRetried),
            ("lifecycle_receipt_write_failure_preserves_claim", LifecycleReceiptWriteFailurePreservesClaim),
            ("internal_lifecycle_uses_canonical_absence", InternalLifecycleUsesCanonicalAbsence),
            ("atomic_replace_retry_is_bounded", AtomicReplaceRetryIsBounded),
            ("invalid_and_foreign_commands_fail_closed", InvalidAndForeignCommandsFailClosed),
            ("editor_open_first_full_and_dead_editor_gate", EditorOpenFirstFullAndDeadEditorGate),
            ("pause_resume_cancel_and_manual_incremental", PauseResumeCancelAndManualIncremental),
            ("idle_close_and_busy_draining", IdleCloseAndBusyDraining),
            ("status_is_canonical_bounded_and_project_local", StatusIsCanonicalBoundedAndProjectLocal)
        };
        var results = fixtures
            .Select(value => RunOne(context, value.Name, value.Run))
            .ToArray();
        return new ExternalControlContractExecution(
            results,
            new ExternalControlObservation(
                context.FixedCommandSlots,
                context.UnityCanonicalCompatible,
                context.CrashRecoveryCompleted,
                context.InvalidRequestsPreserved,
                context.FirstFullGatePassed,
                context.RunControlPassed,
                context.IdleClosePassed,
                context.BusyDrainPassed,
                context.DeadEditorDetected,
                context.MaximumObservedStatusBytes));
    }

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        var context = new ExternalControlContractContext(paths);
        return new[]
        {
            RunOne(context, "fixed_claim_ack_and_crash_recovery", FixedClaimAckAndCrashRecovery),
            RunOne(context, "terminal_index_recovery_matrix", TerminalIndexRecoveryMatrix),
            RunOne(context, "lifecycle_receipt_ordering_and_terminal_evidence", LifecycleReceiptOrderingAndTerminalEvidence),
            RunOne(context, "post_launch_missing_result_fails_closed", PostLaunchMissingResultFailsClosed),
            RunOne(context, "worker_launch_id_is_source_bound", WorkerLaunchIdIsSourceBound),
            RunOne(context, "lifecycle_receipt_conflicts_fail_closed", LifecycleReceiptConflictsFailClosed),
            RunOne(context, "lifecycle_receipt_is_canonical_bounded_and_retried", LifecycleReceiptIsCanonicalBoundedAndRetried),
            RunOne(context, "lifecycle_receipt_write_failure_preserves_claim", LifecycleReceiptWriteFailurePreservesClaim),
            RunOne(context, "internal_lifecycle_uses_canonical_absence", InternalLifecycleUsesCanonicalAbsence)
        };
    }

    public static IReadOnlyList<ContractFixtureResult> RunFullRebuildV1Focused(ProjectServicePaths paths)
    {
        var context = new ExternalControlContractContext(paths);
        return new[]
        {
            RunOne(context, "full_rebuild_v1_canonical_preclaim_identity", FullRebuildV1CanonicalPreclaimIdentity)
        };
    }

    public static IReadOnlyList<ContractFixtureResult> RunWorkerTerminalConvergenceFocused(
        ProjectServicePaths paths)
    {
        var context = new ExternalControlContractContext(paths);
        var fixtures = new (string Name, Action<ExternalControlContractContext> Run)[]
        {
            ("worker_live_wait_preserves_active_claim", WorkerLiveWaitPreservesActiveClaim),
            ("worker_exit_missing_result_fails_closed", WorkerExitMissingResultFailsClosed),
            ("worker_late_valid_result_converges_once", WorkerLateValidResultConvergesOnce),
            ("worker_restart_recovery_no_duplicate_launch", WorkerRestartRecoveryNoDuplicateLaunch),
            ("worker_mismatched_evidence_fails_closed", WorkerMismatchedEvidenceFailsClosed),
            ("worker_stale_evidence_fails_closed", WorkerStaleEvidenceFailsClosed)
        };
        return fixtures.Select(value => RunOne(context, value.Name, value.Run)).ToArray();
    }

    public static IReadOnlyList<ContractFixtureResult> RunWorkerLiveWaitRepairFocused(
        ProjectServicePaths paths)
    {
        var context = new ExternalControlContractContext(paths);
        return new[]
        {
            RunOne(
                context,
                "worker_live_wait_preserves_active_claim",
                WorkerLiveWaitPreservesActiveClaim)
        };
    }

    public static IReadOnlyList<ContractFixtureResult> RunFastTerminalRepairFocused(
        ProjectServicePaths paths)
    {
        var context = new ExternalControlContractContext(paths);
        var fixtures = new List<ContractFixtureResult>();
        var cases = new (string Name, Action<ExternalControlContractContext> Run)[]
        {
            ("fast_persisted_handoff_without_result_blocks_once",
                FastPersistedHandoffWithoutResultBlocksOnce),
            ("fast_prelaunch_failure_closes_claim",
                FastPrelaunchFailureClosesClaim),
            ("fast_recovery_rejects_launch_and_publication_mismatch",
                FastRecoveryRejectsLaunchAndPublicationMismatch),
            ("fast_terminal_states_and_legacy_remain_distinct",
                FastTerminalStatesAndLegacyRemainDistinct)
        };
        foreach (var fixture in cases)
        {
            var result = RunOne(context, fixture.Name, fixture.Run);
            fixtures.Add(result);
            if (!result.Passed)
            {
                break;
            }
        }
        return fixtures;
    }

    public static IReadOnlyList<ContractFixtureResult> RunRebuildRunControlFocused(
        ProjectServicePaths paths)
    {
        var context = new ExternalControlContractContext(paths);
        var fixtures = new (string Name, Action<ExternalControlContractContext> Run)[]
        {
            ("claimed_live_cancel_reuses_worker_identity", ClaimedLiveCancelReusesWorkerIdentity),
            ("terminal_published_cancel_is_rejected", TerminalPublishedCancelIsRejected)
        };
        return fixtures.Select(value => RunOne(context, value.Name, value.Run)).ToArray();
    }

    private static void ClaimedLiveCancelReusesWorkerIdentity(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("claimed-live-cancel");
        const string commandId = "6ab4701e-a464-45b2-9df8-2f120981ee01";
        harness.WriteCommand(ExternalCommandSlot.Index, "fast_full_rebuild_v1", commandId);
        var first = harness.CreateAdapter();
        Require(first.ProcessOnce(), "The Full Rebuild command was not admitted.");
        var handoff = WriteFastHandoff(harness, commandId);
        first.RecordWorkerLaunched(
            commandId,
            new IndexWorkerLaunchObservation(
                handoff.WorkerLaunchId,
                harness.WorkerProbe.ProcessId,
                harness.WorkerProbe.ProcessStartUtcTicks));
        harness.WriteWorkerStatus(
            commandId,
            handoff.WorkerLaunchId,
            harness.WorkerProbe.ProcessId,
            harness.WorkerProbe.ProcessStartUtcTicks);

        harness.WriteCommand(
            ExternalCommandSlot.Cancel,
            "cancel",
            "6ab4701e-a464-45b2-9df8-2f120981ee02");
        var recovered = harness.CreateAdapter();
        Require(recovered.ProcessOnce(), "The recovered Service did not process cancellation.");
        var lifecycle = new IndexLifecycleReceiptStore(harness.Paths, handoff.JobId)
            .Read(harness.Configuration) ?? throw new InvalidOperationException(
                "The recovered lifecycle receipt is missing.");
        var snapshot = recovered.Snapshot();
        Require(snapshot.ActiveIndexCommandId == commandId &&
                snapshot.Service.CancellationRequested &&
                snapshot.Service.ActiveWorkers == 1 &&
                lifecycle.SuccessfulLaunchCount == 1 &&
                lifecycle.WorkerLaunchId == handoff.WorkerLaunchId &&
                harness.Store.ReadAck(ExternalCommandSlot.Cancel, harness.Configuration)
                    ?.Disposition == "completed" &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Claimed live cancellation did not adopt the original Worker identity exactly once.");
    }

    private static void TerminalPublishedCancelIsRejected(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("terminal-published-cancel");
        const string commandId = "6ab4701e-a464-45b2-9df8-2f120981ee03";
        const string activeBefore = "6ab4701e-a464-45b2-9df8-2f120981ee04";
        harness.WriteCommand(ExternalCommandSlot.Index, "fast_full_rebuild_v1", commandId);
        var first = harness.CreateAdapter(activeBefore);
        Require(first.ProcessOnce(), "The published-result fixture was not admitted.");
        var handoff = WriteFastHandoff(harness, commandId);
        first.RecordWorkerLaunched(
            commandId,
            new IndexWorkerLaunchObservation(
                handoff.WorkerLaunchId,
                harness.WorkerProbe.ProcessId,
                harness.WorkerProbe.ProcessStartUtcTicks));
        var result = WriteFastPublished(harness, handoff, activeBefore);
        var resultPath = new SourceEpochWorkerPaths(harness.Paths, handoff.JobId).ResultPath;
        var resultHash = IndexWorkerProtocol.ComputeSha256(resultPath);

        harness.WriteCommand(
            ExternalCommandSlot.Cancel,
            "cancel",
            "6ab4701e-a464-45b2-9df8-2f120981ee05");
        var recovered = harness.CreateAdapter(result.Generation);
        Require(recovered.ProcessOnce(), "Terminal cancellation rejection did not complete.");
        var cancelAck = harness.Store.ReadAck(ExternalCommandSlot.Cancel, harness.Configuration);
        Require(cancelAck?.Disposition == "rejected" &&
                cancelAck.ErrorCode == "index_command_already_terminal" &&
                !recovered.Snapshot().Service.CancellationRequested &&
                recovered.Snapshot().Service.ActiveWorkers == 0 &&
                recovered.Snapshot().ActiveGeneration == result.Generation &&
                resultHash == IndexWorkerProtocol.ComputeSha256(resultPath) &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
                harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration) == null,
            "Terminal published evidence was cancelled, relaunched, retired, or changed.");
    }

    private static void FastPersistedHandoffWithoutResultBlocksOnce(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("fast-interrupted-handoff");
        const string id = "d8d94014-0ed5-4fdc-8ddd-5d62ab001001";
        harness.WriteCommand(ExternalCommandSlot.Index, "fast_full_rebuild_v1", id);
        var adapter = harness.CreateAdapter();
        Require(adapter.ProcessOnce(), "Fast command was not claimed.");
        var handoff = WriteFastHandoff(harness, id);
        var result = ProductionFastFullRebuildJob.RunAsync(
            harness.Paths, harness.Configuration, id, typeof(ProjectServiceRuntime).Assembly.Location,
            CancellationToken.None, null, null, null).GetAwaiter().GetResult();
        Require(result.Outcome == SourceEpochOutcome.Blocked && !result.Published &&
            File.Exists(new SourceEpochWorkerPaths(harness.Paths, handoff.JobId).ResultPath),
            "Interrupted handoff did not create a durable blocked result.");
        adapter.CompleteActiveFastIndex(result);
        var ack = harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration);
        var lifecycle = new IndexLifecycleReceiptStore(harness.Paths, handoff.JobId)
            .Read(harness.Configuration);
        var status = harness.Store.ReadStatusV3(harness.Configuration);
        var timing = new IndexJobTimingStore(harness.Paths, handoff.JobId).ReadService();
        Require(ack?.Disposition == "blocked" && lifecycle?.TerminalState == "blocked" &&
            status?.WorkerPhase == "blocked" && timing?.TerminalOutcome == "blocked" &&
            lifecycle.ResultSchema == FastFullRebuildWorkerResult.ExpectedSchema &&
            !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Interrupted handoff did not converge as distinct blocked evidence.");
    }

    private static void FastPrelaunchFailureClosesClaim(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("fast-prelaunch-failure");
        const string id = "d8d94014-0ed5-4fdc-8ddd-5d62ab001002";
        const string priorGeneration = "d8d94014-0ed5-4fdc-8ddd-5d62ab004002";
        harness.WriteCommand(ExternalCommandSlot.Index, "fast_full_rebuild_v1", id);
        var adapter = harness.CreateAdapter(priorGeneration);
        Require(adapter.ProcessOnce(), "Fast command was not claimed.");
        adapter.CompleteFailedFastStart(new InvalidDataException("Synthetic pre-handoff failure."));
        var ack = harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration);
        var jobId = "job-" + Guid.Parse(id).ToString("N");
        var lifecycle = new IndexLifecycleReceiptStore(harness.Paths, jobId)
            .Read(harness.Configuration);
        var status = harness.Store.ReadStatusV3(harness.Configuration);
        var timing = new IndexJobTimingStore(harness.Paths, jobId).ReadService();
        if (ack is not { } durableAck)
        {
            throw new InvalidOperationException(
                "Pre-handoff failure did not publish a durable ack.");
        }
        Require(durableAck.Disposition == "failed",
            "Pre-handoff failure ack has the wrong disposition.");
        if (lifecycle is not { } terminalLifecycle)
        {
            throw new InvalidOperationException(
                "Pre-handoff failure did not publish lifecycle evidence.");
        }
        Require(terminalLifecycle.TerminalState == "failed",
            "Pre-handoff lifecycle has the wrong terminal state.");
        Require(terminalLifecycle.ResultSchema == IndexLifecycleServiceTerminal.ExpectedSchema,
            "Pre-handoff lifecycle did not use service-terminal result evidence.");
        Require(terminalLifecycle.SuccessfulLaunchCount == 0 &&
            terminalLifecycle.WorkerLaunchId.Length == 0,
            "Pre-handoff lifecycle fabricated Worker launch evidence.");
        Require(!File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Pre-handoff failure left the active claim unretired.");
        Require(status?.ActiveGeneration == priorGeneration,
            "Pre-handoff failure did not preserve the prior active generation.");
        Require(timing?.TerminalOutcome == "failed" &&
            timing.ResultSchema == IndexLifecycleServiceTerminal.ExpectedSchema,
            "Pre-handoff failure did not preserve terminal timing identity.");
    }

    private static void FastRecoveryRejectsLaunchAndPublicationMismatch(
        ExternalControlContractContext context)
    {
        foreach (var mismatch in new[] { "launch", "publication" })
        {
            var harness = context.CreateHarness("fast-recovery-" + mismatch);
            var id = mismatch == "launch"
                ? "d8d94014-0ed5-4fdc-8ddd-5d62ab001003"
                : "d8d94014-0ed5-4fdc-8ddd-5d62ab001004";
            harness.WriteCommand(ExternalCommandSlot.Index, "fast_full_rebuild_v1", id);
            var first = harness.CreateAdapter();
            Require(first.ProcessOnce(), "Fast recovery command was not claimed.");
            if (mismatch == "launch")
            {
                first.RecordWorkerLaunched(id, new IndexWorkerLaunchObservation(
                    "d8d94014-0ed5-4fdc-8ddd-5d62ab002003",
                    harness.WorkerProbe.ProcessId,
                    harness.WorkerProbe.ProcessStartUtcTicks));
            }
            var handoff = WriteFastHandoff(harness, id);
            var after = mismatch == "publication"
                ? "d8d94014-0ed5-4fdc-8ddd-5d62ab003004"
                : "";
            var result = WriteFastTerminal(harness, handoff, SourceEpochOutcome.Blocked, after);
            var restarted = harness.CreateAdapter();
            try
            {
                restarted.TryRecoverTerminalFastIndex(result);
                throw new InvalidOperationException("Mismatched Fast recovery was accepted.");
            }
            catch (ProjectServiceContractException exception)
            {
                Require(exception.Code == (mismatch == "launch"
                        ? "index_worker_launch_identity_mismatch"
                        : "index_worker_recovery_active_mismatch"),
                    "Fast recovery rejected the wrong identity.");
            }
            Require(harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration) == null &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
                "Mismatched Fast recovery retired its claim or published an ack.");
        }
    }

    private static void FastTerminalStatesAndLegacyRemainDistinct(
        ExternalControlContractContext context)
    {
        foreach (var (name, outcome, disposition) in new[]
        {
            ("failed", SourceEpochOutcome.Failed, "failed"),
            ("cancelled", SourceEpochOutcome.Cancelled, "cancelled"),
            ("blocked", SourceEpochOutcome.Blocked, "blocked")
        })
        {
            var harness = context.CreateHarness("fast-terminal-" + name);
            var id = Guid.NewGuid().ToString("D");
            harness.WriteCommand(ExternalCommandSlot.Index, "fast_full_rebuild_v1", id);
            var adapter = harness.CreateAdapter();
            Require(adapter.ProcessOnce(), "Fast terminal command was not claimed.");
            var handoff = WriteFastHandoff(harness, id);
            var result = WriteFastTerminal(harness, handoff, outcome, "");
            adapter.CompleteActiveFastIndex(result);
            var ack = harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration);
            var lifecycle = new IndexLifecycleReceiptStore(harness.Paths, handoff.JobId)
                .Read(harness.Configuration);
            var status = harness.Store.ReadStatusV3(harness.Configuration);
            var timing = new IndexJobTimingStore(harness.Paths, handoff.JobId).ReadService();
            Require(ack?.Disposition == disposition &&
                lifecycle?.TerminalState == disposition &&
                status?.WorkerPhase == disposition &&
                timing?.TerminalOutcome == disposition,
                "Fast terminal disposition was normalized.");
        }
        WorkerLiveWaitPreservesActiveClaim(context);
    }

    private static SourceEpochWorkerFastHandoff WriteFastHandoff(
        ExternalControlHarness harness,
        string commandId)
    {
        var source = harness.Paths.CreateCaseRoot("fast-handoff-source-" + commandId);
        var handoff = SourceEpochWorkerFastHandoff.Create(
            harness.Paths,
            "job-" + Guid.Parse(commandId).ToString("N"),
            Guid.NewGuid().ToString("D"),
            Guid.NewGuid().ToString("D"),
            harness.Configuration.ProjectId,
            harness.Configuration.ConfigurationHash,
            new[] { new IndexWorkerSourceRoot(
                "Assets", source, ManifestRootKind.Assets,
                ExternalControlProtocol.ComputeSha256(System.Text.Encoding.UTF8.GetBytes(source)),
                SyntheticFixture: true) },
            Array.Empty<string>(),
            SourceEpochPathComparison.OrdinalIgnoreCase,
            IndexWorkerPreviewProfileComposer.Compose(
                IndexWorkerParallelSettingsDocument.CreateDefault(harness.Configuration.ProjectId)),
            ProductionIndexJob.ObserveExecutionProfile(harness.Paths),
            10,
            120_000);
        var fastPaths = new SourceEpochWorkerPaths(harness.Paths, handoff.JobId);
        Directory.CreateDirectory(Path.GetDirectoryName(fastPaths.HandoffPath)!);
        IndexWorkerProtocol.WriteFastHandoff(harness.Paths, fastPaths.HandoffPath, handoff);
        return handoff;
    }

    private static FastFullRebuildWorkerResult WriteFastTerminal(
        ExternalControlHarness harness,
        SourceEpochWorkerFastHandoff handoff,
        string outcome,
        string active)
    {
        var paths = new SourceEpochWorkerPaths(harness.Paths, handoff.JobId);
        var result = new FastFullRebuildWorkerResult(
            FastFullRebuildWorkerResult.ExpectedSchema,
            handoff.CommandIdentity, handoff.ProfileIdentity, handoff.ResultIdentity,
            handoff.JobId, handoff.WorkerLaunchId, handoff.Generation,
            outcome, outcome == SourceEpochOutcome.Cancelled
                ? SourceEpochReason.Cancelled : "synthetic_terminal",
            false, false, active, active, "",
            IndexWorkerProtocol.ComputeSha256(paths.HandoffPath), "",
            0, 0, 0, 0, 0, 0, 0);
        IndexWorkerProtocol.WriteFastResult(harness.Paths, paths.ResultPath, result, handoff);
        return result;
    }

    private static FastFullRebuildWorkerResult WriteFastPublished(
        ExternalControlHarness harness,
        SourceEpochWorkerFastHandoff handoff,
        string activeBefore)
    {
        var paths = new SourceEpochWorkerPaths(harness.Paths, handoff.JobId);
        var result = new FastFullRebuildWorkerResult(
            FastFullRebuildWorkerResult.ExpectedSchema,
            handoff.CommandIdentity, handoff.ProfileIdentity, handoff.ResultIdentity,
            handoff.JobId, handoff.WorkerLaunchId, handoff.Generation,
            SourceEpochOutcome.Converged, SourceEpochReason.None,
            Published: true, Recovered: false,
            activeBefore, handoff.Generation, "valid_complete",
            IndexWorkerProtocol.ComputeSha256(paths.HandoffPath), new string('a', 64),
            12, 12, 9, 6, 98_304, 1_250, 64 * 1024 * 1024);
        IndexWorkerProtocol.WriteFastResult(harness.Paths, paths.ResultPath, result, handoff);
        return result;
    }

    private static void WorkerLiveWaitPreservesActiveClaim(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("worker-live-wait");
        const string commandId = "b5e7bcf4-6dc5-4e6e-b6b1-cf48f8f1f5a1";
        const string launchId = "c6f8cd05-7ef6-4f7f-b7c2-df59f9f2f6b2";
        harness.WriteCommand(ExternalCommandSlot.Index, "full_index", commandId);
        var adapter = harness.CreateAdapter();
        Require(adapter.ProcessOnce(), "Live Worker fixture failed to admit the Index claim.");
        adapter.RecordWorkerLaunched(
            commandId,
            new IndexWorkerLaunchObservation(
                launchId,
                harness.WorkerProbe.ProcessId,
                harness.WorkerProbe.ProcessStartUtcTicks));
        harness.WriteWorkerStatus(
            commandId,
            launchId,
            harness.WorkerProbe.ProcessId,
            harness.WorkerProbe.ProcessStartUtcTicks);

        Require(adapter.ProcessOnce(), "A live Worker with fresh status was treated as failed.");
        var status = harness.Store.ReadStatusV3(harness.Configuration)
            ?? throw new InvalidOperationException("Live Worker fixture did not publish status.");
        Require(
            status.ServiceState == "running" && status.WorkerPhase == "reconciling" &&
            File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
            harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration) == null,
            "Live Worker wait did not preserve active service state and claim ownership.");
    }

    private static void WorkerExitMissingResultFailsClosed(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("worker-exit-missing-result");
        const string commandId = "c6f8cd05-7ef6-4f7f-b7c2-df59f9f2f6b2";
        const string launchId = "d709de16-8f07-4070-a8d3-ea60f0a3e7c3";
        harness.WriteCommand(ExternalCommandSlot.Index, "full_index", commandId);
        var adapter = harness.CreateAdapter();
        Require(adapter.ProcessOnce(), "Exited Worker fixture failed to admit the Index claim.");
        adapter.RecordWorkerLaunched(
            commandId,
            new IndexWorkerLaunchObservation(
                launchId,
                harness.WorkerProbe.ProcessId,
                harness.WorkerProbe.ProcessStartUtcTicks));
        harness.WriteWorkerStatus(
            commandId,
            launchId,
            harness.WorkerProbe.ProcessId,
            harness.WorkerProbe.ProcessStartUtcTicks);
        harness.WorkerProbe.Alive = false;

        Require(!adapter.ProcessOnce(), "Exited Worker without a result was not failed closed.");
        var status = harness.Store.ReadStatusV3(harness.Configuration)
            ?? throw new InvalidOperationException("Exited Worker fixture did not publish status.");
        Require(
            status.ServiceState == "failed" &&
            status.LastError.Contains("index_worker_result_missing_after_launch", StringComparison.Ordinal) &&
            File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
            harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration) == null,
            "Exited Worker failure did not preserve the recoverable claim without publication.");
    }

    private static void WorkerLateValidResultConvergesOnce(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("worker-late-valid-result");
        const string commandId = "d709de16-8f07-4070-a8d3-ea60f0a3e7c3";
        harness.WriteCommand(ExternalCommandSlot.Index, "full_index", commandId);
        var adapter = harness.CreateAdapter();
        Require(adapter.ProcessOnce(), "Late-result fixture failed to admit the Index claim.");
        var process = Process.GetCurrentProcess();
        var processStart = process.StartTime.ToUniversalTime().Ticks;
        harness.WorkerProbe.ProcessId = process.Id;
        harness.WorkerProbe.ProcessStartUtcTicks = processStart;
        adapter.RecordWorkerLaunched(
            commandId,
            new IndexWorkerLaunchObservation(commandId, process.Id, processStart));
        var generation = "e81aef27-9018-4181-a9e4-f071a1b4a8d4";
        var recovered = harness.CreateRecoveredResult(
            commandId,
            generation,
            IndexWorkerTerminalState.Failed);
        var result = recovered.Result with
        {
            Performance = recovered.Result.Performance with
            {
                HeartbeatUpdateCount = 1,
                HeartbeatDurableWriteCount = 1
            }
        };
        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var workerPaths = new IndexWorkerPaths(harness.Paths, jobId);
        IndexWorkerProtocol.WriteResult(harness.Paths, workerPaths.ResultPath, result);

        var converged = adapter.TryRecoverTerminalIndex(recovered with { Result = result });
        var convergedAgain = adapter.TryRecoverTerminalIndex(recovered with { Result = result });
        var receipt = new IndexLifecycleReceiptStore(harness.Paths, jobId)
            .Read(harness.Configuration)
            ?? throw new InvalidOperationException("Late-result fixture lost its lifecycle receipt.");
        Require(
            converged && !convergedAgain && receipt.Stage == "terminal" &&
            receipt.TerminalState == "failed" &&
            harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)?.Disposition == "failed" &&
            !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "A valid late Worker result did not converge exactly once through the terminal path.");
    }

    private static void WorkerRestartRecoveryNoDuplicateLaunch(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("worker-restart-recovery");
        const string commandId = "e81aef27-9018-4181-a9e4-f071a1b4a8d4";
        const string launchId = "f92bf038-a129-4292-aaf5-b182c2c5a9e5";
        harness.WriteCommand(ExternalCommandSlot.Index, "full_index", commandId);
        var first = harness.CreateAdapter();
        Require(first.ProcessOnce(), "Restart fixture failed to admit the Index claim.");
        first.RecordWorkerLaunched(
            commandId,
            new IndexWorkerLaunchObservation(
                launchId,
                harness.WorkerProbe.ProcessId,
                harness.WorkerProbe.ProcessStartUtcTicks));
        harness.WriteWorkerStatus(
            commandId,
            launchId,
            harness.WorkerProbe.ProcessId,
            harness.WorkerProbe.ProcessStartUtcTicks);

        var restarted = harness.CreateAdapter();
        Require(restarted.ProcessOnce(), "Restart did not recover a live Worker wait.");
        var receipt = new IndexLifecycleReceiptStore(
                harness.Paths,
                "job-" + Guid.Parse(commandId).ToString("N"))
            .Read(harness.Configuration)
            ?? throw new InvalidOperationException("Restart fixture lost its lifecycle receipt.");
        Require(
            restarted.Snapshot().ActiveIndexCommandId == commandId &&
            restarted.Snapshot().Service.ActiveWorkers == 1 &&
            receipt.SuccessfulLaunchCount == 1 && !receipt.DuplicateLaunchRejected &&
            File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
            harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration) == null,
            "Restart recovery admitted a duplicate Worker or retired the original claim.");
    }

    private static void WorkerMismatchedEvidenceFailsClosed(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("worker-mismatched-evidence");
        const string commandId = "f92bf038-a129-4292-aaf5-b182c2c5a9e5";
        const string launchId = "a03cf149-b23a-43a3-ab06-c293d3d6d0f6";
        const string wrongLaunchId = "b14df250-c34b-44b4-ac17-d304e4e7e1f7";
        harness.WriteCommand(ExternalCommandSlot.Index, "full_index", commandId);
        var adapter = harness.CreateAdapter();
        Require(adapter.ProcessOnce(), "Mismatched-evidence fixture failed to admit the claim.");
        adapter.RecordWorkerLaunched(
            commandId,
            new IndexWorkerLaunchObservation(
                launchId,
                harness.WorkerProbe.ProcessId,
                harness.WorkerProbe.ProcessStartUtcTicks));
        harness.WriteWorkerStatus(
            commandId,
            wrongLaunchId,
            harness.WorkerProbe.ProcessId,
            harness.WorkerProbe.ProcessStartUtcTicks);
        Require(!adapter.ProcessOnce(), "Mismatched Worker status was accepted as in progress.");
        Require(
            File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
            harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration) == null,
            "Mismatched Worker status changed claim ownership or published an ack.");
    }

    private static void WorkerStaleEvidenceFailsClosed(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("worker-stale-evidence");
        const string commandId = "a03cf149-b23a-43a3-ab06-c293d3d6d0f6";
        const string launchId = "c25ef361-d45c-45c5-bd28-d415e5f8e2d8";
        harness.WriteCommand(ExternalCommandSlot.Index, "full_index", commandId);
        var adapter = harness.CreateAdapter();
        Require(adapter.ProcessOnce(), "Stale-evidence fixture failed to admit the claim.");
        adapter.RecordWorkerLaunched(
            commandId,
            new IndexWorkerLaunchObservation(
                launchId,
                harness.WorkerProbe.ProcessId,
                harness.WorkerProbe.ProcessStartUtcTicks));
        harness.WriteWorkerStatus(
            commandId,
            launchId,
            harness.WorkerProbe.ProcessId,
            harness.WorkerProbe.ProcessStartUtcTicks,
            heartbeatUtc: harness.Clock.UtcNow.AddMinutes(-1));
        Require(!adapter.ProcessOnce(), "Stale Worker status was accepted as in progress.");
        Require(
            File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
            harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration) == null,
            "Stale Worker status changed claim ownership or published an ack.");
    }

    private static void UnityCanonicalCompatibility(ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("external-unity-canonical");
        var configurationBytes = File.ReadAllBytes(harness.Store.Paths.ConfigurationPath);
        Require(
            configurationBytes.AsSpan().SequenceEqual(harness.Configuration.ToCanonicalBytes()),
            "Project Service did not accept the Unity canonical configuration bytes unchanged.");

        harness.WriteSession("open", sequence: 0, SessionId);
        var session = harness.Store.ReadEditorSession(harness.Configuration)
            ?? throw new InvalidOperationException("Unity Editor session was not readable.");
        Require(
            session.EditorProcessId == EditorProcessId &&
            session.EditorProcessStartUnixMs == EditorProcessStartUnixMs &&
            session.State == "open" &&
            session.ToCanonicalBytes().AsSpan().SequenceEqual(
                File.ReadAllBytes(harness.Store.Paths.EditorSessionPath)) &&
            Encoding.UTF8.GetString(session.ToCanonicalBytes())
                .Contains("\"editor_process_start_unix_ms\"", StringComparison.Ordinal),
            "Unity Editor session was not byte-compatible with the Project Service protocol.");
        context.UnityCanonicalCompatible = true;
    }

    private static void FixedClaimAckAndCrashRecovery(ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("external-claim-ack");
        var fullId = "562db3fd-d41a-4d86-8faa-ed1423b479d5";
        harness.WriteCommand(ExternalCommandSlot.Index, "full_index", fullId);
        var claimed = harness.Store.TryClaim(ExternalCommandSlot.Index, harness.Configuration)
            ?? throw new InvalidOperationException("Index request was not claimed.");
        var claimedAgain = harness.Store.TryClaim(ExternalCommandSlot.Index, harness.Configuration)
            ?? throw new InvalidOperationException("Existing Index claim was not recovered.");
        Require(
            claimed.CommandId == fullId && claimedAgain.CommandId == fullId &&
            !File.Exists(harness.Store.Paths.GetRequestPath(ExternalCommandSlot.Index)) &&
            File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Index claim was not a single same-volume fixed-file move.");

        harness.Store.CompleteClaim(
            claimed,
            harness.Configuration,
            "published",
            harness.Clock.UtcNow);
        var indexAck = harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)
            ?? throw new InvalidOperationException("Index acknowledgement was not published.");
        Require(
            indexAck.CommandId == fullId && indexAck.Disposition == "published" &&
            !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Index acknowledgement did not replace the fixed ack and retire its claim.");

        var pauseId = "607fa5f0-6d19-4eac-b2cc-c220147b6e80";
        harness.WriteCommand(ExternalCommandSlot.RunControl, "pause", pauseId);
        var pause = harness.Store.TryClaim(
            ExternalCommandSlot.RunControl,
            harness.Configuration) ?? throw new InvalidOperationException(
                "Run-control request was not claimed.");
        harness.WriteAck(ExternalCommandSlot.RunControl, pause, "completed");
        Require(
            harness.Store.PeekCommand(
                ExternalCommandSlot.RunControl,
                harness.Configuration) == null &&
            !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.RunControl)),
            "Ack-before-claim-delete crash recovery did not retire completed work.");

        context.FixedCommandSlots = new[]
        {
            harness.Store.Paths.GetRequestPath(ExternalCommandSlot.Index),
            harness.Store.Paths.GetRequestPath(ExternalCommandSlot.RunControl),
            harness.Store.Paths.GetRequestPath(ExternalCommandSlot.Cancel)
        }.Distinct(StringComparer.OrdinalIgnoreCase).Count();
        context.CrashRecoveryCompleted = true;
    }

    private static void TerminalIndexRecoveryMatrix(ExternalControlContractContext context)
    {
        foreach (var state in new[]
        {
            IndexWorkerTerminalState.Published,
            IndexWorkerTerminalState.Failed,
            IndexWorkerTerminalState.Cancelled
        })
        {
            var harness = context.CreateHarness("external-terminal-recovery-" + state);
            var oldCommand = harness.CreateCommand(
                "full_index",
                "72fe392c-e516-4d19-8308-914ff2f490b6");
            harness.WriteAck(
                ExternalCommandSlot.Index,
                oldCommand,
                "published");
            var commandId = state switch
            {
                IndexWorkerTerminalState.Published => "14fa4f65-a036-46c7-b794-a0669832bca6",
                IndexWorkerTerminalState.Failed => "897391d4-7efd-4a43-a467-b43dfaec9d2c",
                _ => "a5573cd4-745c-496d-8bb4-4ce67b32b5a9"
            };
            harness.WriteCommand(ExternalCommandSlot.Index, "full_index", commandId);
            var command = harness.CreateCommand("full_index", commandId);
            _ = new IndexLifecycleReceiptStore(
                harness.Paths,
                "job-" + Guid.Parse(commandId).ToString("N")).EnsureExternalRequest(
                    command,
                    harness.Configuration,
                    IndexLifecycleServiceIdentity.Current(),
                    harness.Clock.UtcNow,
                    claimAlreadyExists: false);
            var claim = harness.Store.TryClaim(ExternalCommandSlot.Index, harness.Configuration)
                ?? throw new InvalidOperationException("Recovery fixture did not create a claim.");
            var generation = "556f00a3-74bd-4056-8f0d-e0e5c7b0f23d";
            var result = harness.CreateRecoveredResult(commandId, generation, state);
            if (state == IndexWorkerTerminalState.Published)
            {
                harness.ActiveGeneration = generation;
            }
            else if (state == IndexWorkerTerminalState.Cancelled)
            {
                harness.WriteAck(
                    ExternalCommandSlot.Index,
                    claim,
                    "cancelled");
            }

            var first = harness.CreateAdapter(harness.ActiveGeneration);
            if (state == IndexWorkerTerminalState.Failed)
            {
                var mismatched = result with
                {
                    Result = result.Result with
                    {
                        JobId = "job-" + Guid.NewGuid().ToString("N")
                    }
                };
                RequireThrows<ProjectServiceContractException>(
                    () => first.TryRecoverTerminalIndex(mismatched),
                    "Mismatched recovered result was accepted for the current claim.");
                Require(File.Exists(
                        harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
                    "Mismatched recovered result retired the current claim.");
            }

            first.TryRecoverTerminalIndex(result);
            var ack = harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)
                ?? throw new InvalidOperationException("Recovered result did not publish an ack.");
            var status = harness.Store.ReadStatus(harness.Configuration)
                ?? throw new InvalidOperationException("Recovered result did not publish status.");
            var expectedDisposition = state switch
            {
                IndexWorkerTerminalState.Published => "published",
                IndexWorkerTerminalState.Cancelled => "cancelled",
                _ => "failed"
            };
            Require(
                ack.CommandId == claim.CommandId && ack.Disposition == expectedDisposition &&
                (state == IndexWorkerTerminalState.Failed ||
                    (ack.ErrorCode.Length == 0 && ack.ErrorMessage.Length == 0)) &&
                status.WorkerPhase == (state switch
                {
                    IndexWorkerTerminalState.Published => "complete",
                    IndexWorkerTerminalState.Cancelled => "cancelled",
                    _ => "failed"
                }) &&
                !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
                "Terminal recovery did not converge ack, status, and claim state.");

            var restarted = harness.CreateAdapter(harness.ActiveGeneration);
            Require(!restarted.TryRecoverTerminalIndex(result),
                "Idempotent restart repeated a completed claim recovery.");
        }
    }

    private static void LifecycleReceiptOrderingAndTerminalEvidence(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("external-lifecycle-receipt");
        var commandId = "f938d9a0-9b1f-4cc5-9f70-13ac7d6f2b20";
        harness.WriteCommand(ExternalCommandSlot.Index, "full_index", commandId);
        var adapter = harness.CreateAdapter();
        Require(adapter.ProcessOnce(), "Lifecycle receipt command admission failed.");

        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var lifecycle = new IndexLifecycleReceiptStore(harness.Paths, jobId);
        var claimed = lifecycle.Read(harness.Configuration)
            ?? throw new InvalidOperationException("Claimed lifecycle receipt was not published.");
        var commandHash = IndexLifecycleReceiptStore.Hash(
            harness.CreateCommand("full_index", commandId).ToCanonicalBytes());
        Require(
            claimed.Stage == "claimed" && claimed.Origin == "external" &&
            claimed.RequestSha256 == commandHash && claimed.ClaimSha256 == commandHash &&
            claimed.SuccessfulLaunchCount == 0 && claimed.MaximumConcurrentWorkers == 0,
            "Lifecycle receipt did not durably capture the validated request and claim stages.");

        var generation = "4adf2e3a-8d14-44b7-a872-4b9aef5d0e61";
        adapter.CompleteActiveIndex("published", generation, 10, 10, 8, 4, 65_536);
        var terminal = lifecycle.Read(harness.Configuration)
            ?? throw new InvalidOperationException("Terminal lifecycle receipt was not published.");
        var ack = harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)
            ?? throw new InvalidOperationException("Terminal acknowledgement was not published.");
        Require(
            terminal.Stage == "terminal" && terminal.TerminalState == "published" &&
            terminal.ResultSchema == IndexWorkerResult.ExpectedSchema &&
            terminal.Generation == generation && terminal.ResultSha256.Length == 64 &&
            terminal.AckSha256 == IndexLifecycleReceiptStore.Hash(ack.ToCanonicalBytes()) &&
            terminal.SuccessfulLaunchCount == 1 && terminal.MaximumConcurrentWorkers == 1 &&
            terminal.ClaimRetirementEligible &&
            !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Terminal lifecycle evidence did not preserve ordering or claim retirement eligibility.");
    }

    private static void FullRebuildV1CanonicalPreclaimIdentity(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("full-rebuild-v1-canonical-preclaim");
        var commandId = "d7427f54-d026-40b6-9a7a-63e587a06653";
        harness.WriteCommand(ExternalCommandSlot.Index, "full_rebuild_v1", commandId);
        var command = harness.Store.PeekCommand(ExternalCommandSlot.Index, harness.Configuration)
            ?? throw new InvalidOperationException("Canonical Full Rebuild command was not read.");
        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var requestHash = IndexLifecycleReceiptStore.Hash(command.ToCanonicalBytes());
        Require(command.Command == "full_rebuild_v1" && command.Slot == ExternalCommandSlot.Index,
            "Canonical Full Rebuild command did not retain its external protocol identity.");

        var adapter = harness.CreateAdapter();
        Require(adapter.ProcessOnce(), "Canonical Full Rebuild command was not admitted.");
        var lifecycle = new IndexLifecycleReceiptStore(harness.Paths, jobId);
        var claimed = lifecycle.Read(harness.Configuration)
            ?? throw new InvalidOperationException("Canonical Full Rebuild claim has no lifecycle receipt.");
        Require(claimed.Stage == "claimed" && claimed.JobKind == command.Command &&
                claimed.Command == command.Command && claimed.CommandId == commandId &&
                claimed.RequestSha256 == requestHash && claimed.ClaimSha256 == requestHash &&
                claimed.SuccessfulLaunchCount == 0 &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Canonical Full Rebuild pre-claim identity was not durable before Worker launch.");

        var resultHash = IndexLifecycleReceiptStore.Hash(
            System.Text.Encoding.UTF8.GetBytes("blocked-full-rebuild-result"));
        adapter.CompleteActiveIndex(
            "blocked", null, 0, 0, 0, 0, 0,
            "capacity_blocked", "Candidate admission was blocked.",
            terminalResultSchema: FastFullRebuildWorkerResult.ScopedSchema,
            terminalResultSha256: resultHash,
            allowSyntheticLaunchEvidence: false);
        var terminal = lifecycle.Read(harness.Configuration)
            ?? throw new InvalidOperationException("Canonical Full Rebuild terminal receipt is missing.");
        var ack = harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)
            ?? throw new InvalidOperationException("Canonical Full Rebuild acknowledgement is missing.");
        var timing = new IndexJobTimingStore(harness.Paths, jobId).ReadService()
            ?? throw new InvalidOperationException("Canonical Full Rebuild Service timing is missing.");
        Require(terminal.Stage == "terminal" && terminal.TerminalState == "blocked" &&
                terminal.Command == command.Command && terminal.ResultSha256 == resultHash &&
                terminal.AckSha256 == IndexLifecycleReceiptStore.Hash(ack.ToCanonicalBytes()) &&
                ack.Command == command.Command && ack.Disposition == "blocked" &&
                timing.Command == command.Command && timing.JobKind == "FirstFull" &&
                timing.TerminalOutcome == "blocked" &&
                timing.RequestSha256 == requestHash && timing.ClaimSha256 == requestHash &&
                timing.ResultSha256 == resultHash &&
                !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Canonical Full Rebuild terminal lifecycle or timing lost its request identity.");

        var invalid = terminal with { JobKind = "full_index" };
        var error = RequireThrows<ProjectServiceContractException>(
            () => invalid.Validate(harness.Configuration),
            "Mismatched Full Rebuild lifecycle identity was accepted.");
        Require(error.Code == "index_lifecycle_receipt_invalid",
            "Mismatched Full Rebuild lifecycle identity returned the wrong failure.");

        (timing with { JobKind = "ManualFull" }).Validate();
        foreach (var compatibleCommand in new[] { "fast_full_rebuild_v1", "full_index" })
        {
            var compatible = timing with
            {
                Command = compatibleCommand,
                TerminalOutcome = "failed",
                ResultSchema = IndexLifecycleServiceTerminal.ExpectedSchema
            };
            (compatible with { JobKind = "FirstFull" }).Validate();
            (compatible with { JobKind = "ManualFull" }).Validate();
        }

        var incremental = timing with
        {
            Command = "incremental_index",
            JobKind = "Incremental",
            TerminalOutcome = "failed",
            ResultSchema = IndexLifecycleServiceTerminal.ExpectedSchema
        };
        incremental.Validate();

        var mismatch = RequireThrows<ProjectServiceContractException>(
            () => (timing with { JobKind = "Incremental" }).Validate(),
            "Canonical Full Rebuild timing accepted an incremental execution kind.");
        Require(mismatch.Code == "index_job_timing_receipt_invalid",
            "Mismatched Service timing returned the wrong failure.");
        RequireThrows<ProjectServiceContractException>(
            () => (incremental with { JobKind = "FirstFull" }).Validate(),
            "Incremental command timing accepted a full execution kind.");

        var internalTiming = incremental with
        {
            Origin = "internal",
            CommandId = "",
            Command = "",
            Authority = "",
            RequestSha256 = "",
            ClaimSha256 = "",
            AckSha256 = ""
        };
        internalTiming.Validate();
        RequireThrows<ProjectServiceContractException>(
            () => (internalTiming with { Command = "full_rebuild_v1" }).Validate(),
            "Internal Service timing accepted external command evidence.");
        Require(lifecycle.Read(harness.Configuration) == terminal &&
                harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration) == ack &&
                !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Diagnostic timing validation changed the terminal lifecycle or claim.");
    }

    private static void PostLaunchMissingResultFailsClosed(
        ExternalControlContractContext context)
    {
        var activeGeneration = "6f8a5c2d-2a3e-4ad6-90bc-0e2b1e1e2ac0";
        var harness = context.CreateHarness("post-launch-missing-result");
        var commandId = "5f3b1f19-0f0f-43e8-9c8e-9b2a4bbf9e21";
        harness.WriteCommand(ExternalCommandSlot.Index, "full_index", commandId);
        var adapter = harness.CreateAdapter(activeGeneration);
        Require(adapter.ProcessOnce(), "Missing-result fixture failed to admit the Index claim.");

        var launchId = "8f1c5e0d-9f0d-4f8b-8b4d-bb6f4a7a4e18";
        adapter.RecordWorkerLaunched(
            commandId,
            new IndexWorkerLaunchObservation(
                launchId,
                Environment.ProcessId,
                Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks));

        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var workerPaths = new IndexWorkerPaths(harness.Paths, jobId);
        if (File.Exists(workerPaths.ResultPath))
        {
            File.Delete(workerPaths.ResultPath);
        }

        Require(
            !adapter.ProcessOnce(),
            "A launched Worker without a terminal result was admitted again.");
        adapter.CompleteActiveIndex(
            "failed",
            null,
            0,
            0,
            0,
            0,
            0,
            "index_worker_result_missing_after_launch",
            "synthetic parent failure");
        var status = harness.Store.ReadStatus(harness.Configuration)
            ?? throw new InvalidOperationException("Missing-result fixture did not publish status.");
        var receipt = new IndexLifecycleReceiptStore(harness.Paths, jobId)
            .Read(harness.Configuration)
            ?? throw new InvalidOperationException("Missing-result fixture lost its lifecycle receipt.");
        Require(
            status.ServiceState == "failed" && status.WorkerPhase == "failed" &&
            status.LastError.Contains(
                "index_worker_result_missing_after_launch",
                StringComparison.Ordinal) &&
            status.ActiveGeneration == activeGeneration &&
            receipt.Stage == "worker_launched" && receipt.WorkerLaunchId == launchId &&
            File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
            harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration) == null &&
            !File.Exists(workerPaths.ResultPath),
            "Missing post-launch result did not fail closed while preserving recovery evidence.");

        var malformed = context.CreateHarness("post-launch-malformed-result");
        var malformedCommandId = "9b3a3d3c-1c6e-41a3-8ad7-9c3f8b6e0a12";
        malformed.WriteCommand(ExternalCommandSlot.Index, "full_index", malformedCommandId);
        var malformedAdapter = malformed.CreateAdapter(activeGeneration);
        Require(malformedAdapter.ProcessOnce(), "Malformed-result fixture failed to admit the Index claim.");
        malformedAdapter.RecordWorkerLaunched(
            malformedCommandId,
            new IndexWorkerLaunchObservation(
                launchId,
                Environment.ProcessId,
                Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks));
        var malformedPaths = new IndexWorkerPaths(
            malformed.Paths,
            "job-" + Guid.Parse(malformedCommandId).ToString("N"));
        Directory.CreateDirectory(malformedPaths.ControlRoot);
        File.WriteAllText(malformedPaths.ResultPath, "{}\n", new UTF8Encoding(false));
        Require(
            !malformedAdapter.ProcessOnce(),
            "A malformed post-launch result was admitted for terminal convergence.");
        var malformedStatus = malformed.Store.ReadStatus(malformed.Configuration)
            ?? throw new InvalidOperationException("Malformed-result fixture did not publish status.");
        Require(
            malformedStatus.LastError.Contains(
                "index_worker_result_missing_after_launch",
                StringComparison.Ordinal) &&
            File.Exists(malformed.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
            malformed.Store.ReadAck(ExternalCommandSlot.Index, malformed.Configuration) == null,
            "Malformed post-launch result did not preserve the recoverable claim.");

        var restarted = harness.CreateAdapter(activeGeneration);
        Require(
            !restarted.ProcessOnce(),
            "Restart admitted a second Worker after a missing post-launch result.");
        var restartedReceipt = new IndexLifecycleReceiptStore(harness.Paths, jobId)
            .Read(harness.Configuration)
            ?? throw new InvalidOperationException("Restart lost the lifecycle receipt.");
        Require(
            restartedReceipt.Stage == "worker_launched" &&
            restartedReceipt.WorkerLaunchId == launchId &&
            File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
            harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration) == null,
            "Restart changed post-launch evidence or retired the recoverable claim.");
    }

    private static void WorkerLaunchIdIsSourceBound(
        ExternalControlContractContext context)
    {
        var launchId = "4a1f5a10-fb83-4b7c-8f59-6e1f2ccf9f42";
        var statuses = new List<IndexWorkerStatus>();
        using var heartbeat = new IndexWorkerHeartbeat(
            context.Paths,
            new IndexWorkerPaths(context.Paths, "launch-id-source").StatusPath,
            "launch-id-source",
            totalRecords: 3,
            intervalMilliseconds: 60_000,
            durablePublisher: statuses.Add,
            launchId: launchId);
        heartbeat.Update("building_candidate", 1, cancelled: false);
        heartbeat.Update("completed", 3, cancelled: false);
        Require(
            statuses.Count == 3 && statuses.All(value => value.LaunchId == launchId) &&
            statuses.Select(value => value.LaunchId).Distinct(StringComparer.Ordinal).Single() == launchId,
            "Worker durable status generated or substituted a launch identity.");
    }

    private static void LifecycleReceiptConflictsFailClosed(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("external-lifecycle-conflict");
        var commandId = "e30c5e92-c4dd-4c25-a1e7-c0e7bb4f7114";
        var command = harness.CreateCommand("full_index", commandId);
        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var lifecycle = new IndexLifecycleReceiptStore(harness.Paths, jobId);
        _ = lifecycle.EnsureExternalRequest(
            command,
            harness.Configuration,
            IndexLifecycleServiceIdentity.Current(),
            harness.Clock.UtcNow,
            claimAlreadyExists: false);
        RequireThrows<ProjectServiceContractException>(
            () => lifecycle.MarkWorkerLaunched(
                harness.Configuration,
                new IndexWorkerLaunchObservation(
                    "f0c5d8de-68e7-47f6-8b1a-5a1d7d9d2f31",
                    4242,
                    1)),
            "Worker launch evidence skipped the durable claim stage.");
        var receipt = lifecycle.Read(harness.Configuration)
            ?? throw new InvalidOperationException("Conflict fixture lost its request receipt.");
        Require(
            receipt.Stage == "request_validated" && receipt.ClaimSha256.Length == 0 &&
            !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Lifecycle conflict mutated the receipt or command claim.");

        var missing = context.CreateHarness("external-lifecycle-missing-preclaim");
        var missingId = "6b9368b6-a3af-4247-9d15-209102cd2c24";
        missing.WriteCommand(ExternalCommandSlot.Index, "full_index", missingId);
        var missingClaim = missing.Store.TryClaim(
            ExternalCommandSlot.Index,
            missing.Configuration) ?? throw new InvalidOperationException(
                "Missing-receipt fixture did not create its claim.");
        RequireThrows<ProjectServiceContractException>(
            () => new IndexLifecycleReceiptStore(
                missing.Paths,
                "job-" + Guid.Parse(missingId).ToString("N")).EnsureExternalRequest(
                    missingClaim,
                    missing.Configuration,
                    IndexLifecycleServiceIdentity.Current(),
                    missing.Clock.UtcNow,
                    claimAlreadyExists: true),
            "An existing claim without pre-claim evidence was retroactively accepted.");
        Require(
            File.Exists(missing.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Missing pre-claim evidence caused the claim to be deleted.");
    }

    private static void LifecycleReceiptIsCanonicalBoundedAndRetried(
        ExternalControlContractContext context)
    {
        var atomicReplace = new ScriptedAtomicReplace(
            new IOException("sharing", unchecked((int)0x80070020)),
            new IOException("locking", unchecked((int)0x80070021)));
        var harness = context.CreateHarness("external-lifecycle-canonical-retry");
        var commandId = "27a2b405-60b5-494e-8b76-7d20f11f6a9c";
        var command = harness.CreateCommand("full_index", commandId);
        harness.WriteCommand(ExternalCommandSlot.Index, "full_index", commandId);
        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var lifecycle = new IndexLifecycleReceiptStore(
            harness.Paths,
            jobId,
            atomicReplace);
        _ = lifecycle.EnsureExternalRequest(
            command,
            harness.Configuration,
            IndexLifecycleServiceIdentity.Current(),
            harness.Clock.UtcNow,
            claimAlreadyExists: false);
        var claimed = harness.Store.TryClaim(ExternalCommandSlot.Index, harness.Configuration)
            ?? throw new InvalidOperationException("Canonical lifecycle fixture lost its claim.");
        var receipt = lifecycle.MarkClaimed(claimed, harness.Configuration, harness.Clock.UtcNow);
        var bytes = File.ReadAllBytes(lifecycle.Path);
        Require(
            atomicReplace.ReplaceCalls == 3 && atomicReplace.WaitCalls == 2 &&
            bytes.Length <= 64 * 1024 && bytes[^1] == (byte)'\n' &&
            bytes.AsSpan().SequenceEqual(ExternalControlProtocol.SerializeCanonical(receipt)) &&
            Path.GetDirectoryName(lifecycle.Path) ==
                new IndexWorkerPaths(harness.Paths, jobId).ControlRoot,
            "Lifecycle receipt did not retain canonical size, path, or retry semantics.");

        File.WriteAllBytes(lifecycle.Path, new byte[64 * 1024 + 1]);
        RequireThrows<ProjectServiceContractException>(
            () => lifecycle.Read(harness.Configuration),
            "Oversized lifecycle receipt was accepted.");
    }

    private static void LifecycleReceiptWriteFailurePreservesClaim(
        ExternalControlContractContext context)
    {
        var atomicReplace = new ScriptedAtomicReplace();
        var harness = context.CreateHarness("external-lifecycle-write-failure", atomicReplace);
        var commandId = "f945c0cc-c47e-480c-860d-41eac6c1fc5f";
        harness.WriteCommand(ExternalCommandSlot.Index, "full_index", commandId);
        var adapter = harness.CreateAdapter();
        Require(adapter.ProcessOnce(), "Lifecycle write-failure fixture was not admitted.");
        adapter.RecordWorkerLaunched(
            commandId,
            new IndexWorkerLaunchObservation(
                "21623a3f-9963-4d6c-ac21-d9009af3be5e",
                Environment.ProcessId,
                Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks));
        File.Delete(harness.Store.Paths.ServiceStatusPath);
        atomicReplace.FailNext(new IOException(
            "unrelated",
            unchecked((int)0x80070005)));
        var failure = RequireThrows<ProjectServiceContractException>(
            () => adapter.CompleteActiveIndex(
                "failed",
                null,
                1,
                2,
                0,
                0,
                0,
                "fixture_failure",
                "fixture failure"),
            "Lifecycle receipt write failure did not fail closed.");
        var lifecycle = new IndexLifecycleReceiptStore(harness.Paths, "job-" +
            Guid.Parse(commandId).ToString("N")).Read(harness.Configuration);
        Require(
            failure.Code == "index_lifecycle_receipt_write_failed" &&
            lifecycle?.Stage == "worker_launched" &&
            File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Lifecycle write failure retired the claim or changed the prior durable receipt.");
    }

    private static void InternalLifecycleUsesCanonicalAbsence(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("internal-lifecycle");
        var activeGeneration = "6ab5e31d-aa31-4c9e-af39-a50fd26c8818";
        harness.WriteSession("open", 0, SessionId);
        var adapter = harness.CreateAdapter(activeGeneration);
        Require(adapter.ProcessOnce(), "Internal lifecycle fixture did not observe Editor state.");
        Require(
            adapter.SignalAutomaticMaintenance() == IndexRequestDisposition.Started,
            "Internal lifecycle fixture did not admit automatic maintenance.");
        var jobId = adapter.Snapshot().ActiveIndexCommandId
            ?? throw new InvalidOperationException("Internal lifecycle fixture has no job ID.");
        adapter.RecordWorkerLaunched(
            jobId,
            new IndexWorkerLaunchObservation(
                "1a93b691-93f3-4ef5-9554-7836f685ee52",
                Environment.ProcessId,
                Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks));
        adapter.CompleteActiveIndex(
            "failed",
            null,
            2,
            3,
            0,
            0,
            0,
            "fixture_failure",
            "fixture failure");
        var receipt = new IndexLifecycleReceiptStore(
            harness.Paths,
            "job-" + Guid.Parse(jobId).ToString("N")).Read(harness.Configuration)
            ?? throw new InvalidOperationException("Internal lifecycle receipt is missing.");
        Require(
            receipt.Origin == "internal" && receipt.Stage == "terminal" &&
            receipt.CommandId.Length == 0 && receipt.Command.Length == 0 &&
            receipt.Authority.Length == 0 && receipt.RequestSha256.Length == 0 &&
            receipt.ClaimSha256.Length == 0 && receipt.AckSha256.Length == 0 &&
            receipt.ClaimRetirementEligible,
            "Internal lifecycle receipt forged external command evidence.");
    }

    private static void AtomicReplaceRetryIsBounded(ExternalControlContractContext context)
    {
        var statusRetry = new ScriptedAtomicReplace(
            new IOException("sharing", unchecked((int)0x80070020)),
            new IOException("locking", unchecked((int)0x80070021)));
        var harness = context.CreateHarness("external-status-replace-retry", statusRetry);
        harness.CreateAdapter().ProcessOnce();
        harness.CreateAdapter().ProcessOnce();
        Require(statusRetry.ReplaceCalls == 3 && statusRetry.WaitCalls == 2,
            "Status sharing and lock violations were not retried deterministically.");

        var ackRetry = new ScriptedAtomicReplace(
            new IOException("sharing", unchecked((int)0x80070020)),
            new IOException("locking", unchecked((int)0x80070021)));
        var ackHarness = context.CreateHarness("external-ack-replace-retry", ackRetry);
        ackHarness.WriteCommand(
            ExternalCommandSlot.Index,
            "full_index",
            "c47bb8ba-a71e-4ae0-bd7e-c7a523211b72");
        var command = ackHarness.Store.TryClaim(
            ExternalCommandSlot.Index,
            ackHarness.Configuration) ?? throw new InvalidOperationException(
                "Ack retry fixture did not create a claim.");
        ackHarness.WriteAck(
            ExternalCommandSlot.Index,
            ackHarness.CreateCommand(
                "full_index",
                "4e910239-bb93-4908-9d99-29ec6b44bfd6"),
            "published");
        ackHarness.Store.CompleteClaim(
            command,
            ackHarness.Configuration,
            "cancelled",
            ackHarness.Clock.UtcNow);
        Require(
            ackRetry.ReplaceCalls == 3 && ackRetry.WaitCalls == 2 &&
            ackHarness.Store.ReadAck(ExternalCommandSlot.Index, ackHarness.Configuration)
                ?.Disposition == "cancelled" &&
            !File.Exists(ackHarness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Ack sharing and lock violations did not recover before claim retirement.");

        var exhausted = new ScriptedAtomicReplace(
            Enumerable.Range(0, ExternalControlProtocol.MaximumAtomicReplaceAttempts)
                .Select(_ => new IOException("sharing", unchecked((int)0x80070020)))
                .ToArray());
        var exhaustedHarness = context.CreateHarness("external-replace-exhausted", exhausted);
        exhaustedHarness.CreateAdapter().ProcessOnce();
        RequireThrows<IOException>(
            () => exhaustedHarness.CreateAdapter().ProcessOnce(),
            "Exhausted sharing retries did not fail closed.");
        Require(
            exhausted.ReplaceCalls == ExternalControlProtocol.MaximumAtomicReplaceAttempts &&
            exhausted.WaitCalls == ExternalControlProtocol.MaximumAtomicReplaceAttempts - 1,
            "Sharing retry budget was not bounded exactly.");

        var denied = new ScriptedAtomicReplace(new IOException(
            "unrelated",
            unchecked((int)0x80070005)));
        var deniedHarness = context.CreateHarness("external-replace-nontarget", denied);
        deniedHarness.CreateAdapter().ProcessOnce();
        RequireThrows<IOException>(
            () => deniedHarness.CreateAdapter().ProcessOnce(),
            "A non-target I/O error was retried or suppressed.");
        Require(denied.ReplaceCalls == 1 && denied.WaitCalls == 0,
            "A non-target I/O error consumed retry budget.");
    }

    private static void InvalidAndForeignCommandsFailClosed(
        ExternalControlContractContext context)
    {
        var wrongSlot = context.CreateHarness("external-invalid-slot");
        wrongSlot.WriteCommand(
            ExternalCommandSlot.Index,
            "pause",
            "281412fd-6c88-44af-8359-3abdc2b72aa2");
        var wrongSlotPath = wrongSlot.Store.Paths.GetRequestPath(ExternalCommandSlot.Index);
        var wrongSlotBytes = File.ReadAllBytes(wrongSlotPath);
        var wrongSlotAdapter = wrongSlot.CreateAdapter();
        Require(!wrongSlotAdapter.ProcessOnce(), "Wrong-slot command was unexpectedly accepted.");
        Require(
            wrongSlotBytes.AsSpan().SequenceEqual(File.ReadAllBytes(wrongSlotPath)) &&
            !File.Exists(wrongSlot.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Wrong-slot command was moved or modified before validation completed.");

        var foreign = context.CreateHarness("external-foreign-command");
        foreign.WriteCommand(
            ExternalCommandSlot.Index,
            "full_index",
            "bdd6c359-4f9b-4cac-b22e-30ddb66337e3",
            projectId: ForeignProjectId);
        var foreignPath = foreign.Store.Paths.GetRequestPath(ExternalCommandSlot.Index);
        var foreignBytes = File.ReadAllBytes(foreignPath);
        var foreignAdapter = foreign.CreateAdapter();
        Require(!foreignAdapter.ProcessOnce(), "Foreign command was unexpectedly accepted.");
        var failedStatus = foreign.Store.ReadStatus(foreign.Configuration)
            ?? throw new InvalidOperationException("Failed command did not publish bounded status.");
        Require(
            foreignBytes.AsSpan().SequenceEqual(File.ReadAllBytes(foreignPath)) &&
            !File.Exists(foreign.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
            failedStatus.ServiceState == "failed" &&
            failedStatus.LastError.Contains(
                "external_command_project_mismatch",
                StringComparison.Ordinal),
            "Foreign command did not fail closed in its original request slot.");
        context.InvalidRequestsPreserved = true;
    }

    private static void EditorOpenFirstFullAndDeadEditorGate(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("external-first-full");
        harness.WriteSession("open", sequence: 0, SessionId);
        var adapter = harness.CreateAdapter();
        Require(adapter.ProcessOnce(), "Editor-open observation failed.");
        var before = adapter.Snapshot();
        Require(
            before.EditorOpen && !before.EditorClosing &&
            before.Service.Phase == ServicePhase.Stopped &&
            !before.Service.HasCompleteActiveIndex,
            "Editor open incorrectly bypassed the first-full visible-authority gate.");

        harness.WriteCommand(
            ExternalCommandSlot.Index,
            "full_index",
            "e4aaf2cf-8fd7-45e3-adad-0f2f37bc910b");
        Require(adapter.ProcessOnce(), "First-full command was not admitted.");
        var running = adapter.Snapshot();
        Require(
            running.Service.Phase == ServicePhase.Running &&
            running.Service.ActiveJobKind == IndexJobKind.FirstFull &&
            running.ActiveIndexCommandId != null,
            "Visible first-full command did not start exactly one first-full job.");

        var generation = "1f92dd55-2cb2-4c2e-95fe-8451eef67217";
        adapter.CompleteActiveIndex("published", generation, 10, 10, 8, 4, 65_536);
        var complete = adapter.Snapshot();
        Require(
            complete.Service.Phase == ServicePhase.Idle &&
            complete.Service.HasCompleteActiveIndex &&
            complete.ActiveGeneration == generation,
            "Published first full did not open the automatic Editor-start gate.");

        var restarted = harness.CreateAdapter(generation);
        Require(restarted.ProcessOnce(), "Post-first-index Editor restart failed.");
        Require(
            restarted.Snapshot().Service.Phase == ServicePhase.Idle,
            "Editor open did not start the post-first-index idle service.");
        harness.ProcessProbe.Alive = false;
        Require(restarted.ProcessOnce(), "Dead Editor observation failed.");
        var dead = restarted.Snapshot();
        Require(
            !dead.EditorOpen && dead.EditorClosing &&
            dead.Service.Phase == ServicePhase.Stopped,
            "PID/start-time mismatch did not stop an idle service.");
        context.FirstFullGatePassed = true;
        context.DeadEditorDetected = true;
    }

    private static void PauseResumeCancelAndManualIncremental(
        ExternalControlContractContext context)
    {
        var generation = "26241b85-aaaf-4160-9b64-cfdb1b84eea9";
        var harness = context.CreateHarness("external-run-control");
        harness.WriteSession("open", sequence: 0, SessionId);
        var adapter = harness.CreateAdapter(generation);
        Require(adapter.ProcessOnce(), "Initialized Editor session did not start idle.");

        harness.WriteCommand(
            ExternalCommandSlot.RunControl,
            "pause",
            "e8e40737-2de1-4b94-86c7-18b91a987220");
        Require(adapter.ProcessOnce() && adapter.Snapshot().Service.Paused,
            "Pause command was not acknowledged and applied.");
        harness.WriteCommand(
            ExternalCommandSlot.Index,
            "incremental_index",
            "e813ed3e-3f92-48bd-bd54-14debbd17950");
        Require(adapter.ProcessOnce(), "Paused service status update failed.");
        Require(
            File.Exists(harness.Store.Paths.GetRequestPath(ExternalCommandSlot.Index)) &&
            !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Paused service claimed new index work.");

        harness.WriteCommand(
            ExternalCommandSlot.RunControl,
            "resume",
            "bce81875-4071-4662-9c3a-9b3050011abc");
        Require(adapter.ProcessOnce(), "Resume command failed.");
        Require(
            adapter.Snapshot().Service.Phase == ServicePhase.Running &&
            adapter.Snapshot().Service.ActiveJobKind == IndexJobKind.Incremental,
            "Resume did not admit the queued manual incremental job.");
        harness.WriteCommand(
            ExternalCommandSlot.Cancel,
            "cancel",
            "fc10f9f3-dd8f-4bcf-acce-07d38c32eb49");
        Require(adapter.ProcessOnce() && adapter.Snapshot().Service.CancellationRequested,
            "Cancel command did not signal the active job.");
        adapter.CompleteActiveIndex("cancelled", null, 4, 10, 0, 0, 0);
        Require(
            adapter.Snapshot().Service.Phase == ServicePhase.Idle &&
            adapter.Snapshot().ActiveGeneration == generation &&
            harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)
                ?.Disposition == "cancelled",
            "Cancelled incremental work changed the active generation or lost its ack.");

        harness.WriteCommand(
            ExternalCommandSlot.Index,
            "incremental_index",
            "eb025652-71f5-4618-9772-b1e69a770c5f");
        Require(adapter.ProcessOnce(), "Second manual incremental command failed.");
        RequireThrows<ProjectServiceContractException>(
            () => adapter.CompleteActiveIndex("failed", null, 1, 1, 0, 0, 0),
            "Invalid failure completion mutated service state before ack validation.");
        Require(
            adapter.Snapshot().Service.Phase == ServicePhase.Running &&
            File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Invalid completion retired a live claim or active job.");
        var replacement = "738ba247-381d-4339-a71a-13664f0a495c";
        adapter.CompleteActiveIndex("published", replacement, 12, 12, 9, 6, 98_304);
        Require(
            adapter.Snapshot().ActiveGeneration == replacement &&
            harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)
                ?.Disposition == "published",
            "Manual incremental publication did not replace status and fixed ack state.");
        context.RunControlPassed = true;
    }

    private static void IdleCloseAndBusyDraining(ExternalControlContractContext context)
    {
        var generation = "5f9d9d46-5c43-49e1-898f-31d66c66b74d";
        var harness = context.CreateHarness("external-editor-close");
        harness.WriteSession("open", sequence: 0, SessionId);
        var adapter = harness.CreateAdapter(generation);
        Require(adapter.ProcessOnce(), "Open Editor did not start idle service.");
        harness.WriteSession("closing", sequence: 1, SessionId);
        Require(adapter.ProcessOnce(), "Idle Editor close failed.");
        Require(
            adapter.Snapshot().Service.Phase == ServicePhase.Stopped,
            "Idle service did not stop when the Editor closed.");
        context.IdleClosePassed = true;

        var reopenedSession = "5462a2c8-ab51-4f75-8621-44032797fd66";
        harness.WriteSession("open", sequence: 0, reopenedSession);
        Require(adapter.ProcessOnce(), "Editor reopen failed.");
        harness.WriteCommand(
            ExternalCommandSlot.Index,
            "full_index",
            "5dd8e8a8-6ddb-4281-8948-c1f41cd8db3c");
        Require(adapter.ProcessOnce(), "Manual replacement did not start.");
        harness.WriteSession("closing", sequence: 1, reopenedSession);
        Require(adapter.ProcessOnce(), "Busy Editor close failed.");
        Require(
            adapter.Snapshot().Service.Phase == ServicePhase.Draining &&
            adapter.Snapshot().ActiveIndexCommandId != null,
            "Busy service did not retain its one active job while draining.");
        var replacement = "9fe37ce9-975c-4ad3-85c7-dbe6a97e6a67";
        adapter.CompleteActiveIndex("published", replacement, 20, 20, 15, 10, 131_072);
        Require(
            adapter.Snapshot().Service.Phase == ServicePhase.Stopped &&
            adapter.Snapshot().ActiveGeneration == replacement,
            "Draining service did not stop after its bounded active job completed.");
        context.BusyDrainPassed = true;
    }

    private static void StatusIsCanonicalBoundedAndProjectLocal(
        ExternalControlContractContext context)
    {
        var generation = "e453608e-524a-4b5f-ae29-d4f31d847328";
        var harness = context.CreateHarness("external-status");
        var adapter = harness.CreateAdapter(generation);
        Require(adapter.ProcessOnce(), "Status publication failed.");
        var status = harness.Store.ReadStatus(harness.Configuration)
            ?? throw new InvalidOperationException("Status was not readable.");
        var statusBytes = File.ReadAllBytes(harness.Store.Paths.ServiceStatusPath);
        Require(
            statusBytes.Length <= ExternalControlProtocol.MaximumControlBytes &&
            statusBytes.AsSpan().SequenceEqual(status.ToCanonicalBytes()) &&
            status.ProjectId == harness.Configuration.ProjectId &&
            status.InstanceId == harness.Configuration.InstanceId &&
            status.ConfigHash == harness.Configuration.ConfigurationHash,
            "Service status was not canonical, bounded, and project-bound.");
        context.MaximumObservedStatusBytes = statusBytes.Length;

        var oversized = Enumerable.Repeat(
            (byte)'x',
            ExternalControlProtocol.MaximumControlBytes + 1).ToArray();
        harness.WriteBytes(harness.Store.Paths.ServiceStatusPath, oversized);
        RequireThrows<ProjectServiceContractException>(
            () => harness.Store.ReadStatus(harness.Configuration),
            "Oversized status was not rejected before parsing.");
        Require(
            oversized.AsSpan().SequenceEqual(
                File.ReadAllBytes(harness.Store.Paths.ServiceStatusPath)),
            "Oversized status rejection modified the observed file.");

        var outside = Path.Combine(context.Paths.ProjectRoot, "Assets", "forbidden-control");
        RequireThrows<ProjectServiceContractException>(
            () => _ = new ExternalControlPaths(context.Paths, outside),
            "External control override escaped Project Service-owned Library state.");
    }

    private static ContractFixtureResult RunOne(
        ExternalControlContractContext context,
        string name,
        Action<ExternalControlContractContext> run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            run(context);
            stopwatch.Stop();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch.ElapsedTicks), null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static T RequireThrows<T>(Action action, string message)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T exception)
        {
            return exception;
        }

        throw new InvalidOperationException(message);
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return (long)Math.Round(
            elapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private static byte[] CanonicalObject(params (string Key, string JsonValue)[] members)
    {
        var json = "{" + string.Join(",", members.Select(value =>
            JsonString(value.Key) + ":" + value.JsonValue)) + "}\n";
        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(json);
    }

    private static string JsonString(string value)
    {
        var builder = new StringBuilder(value.Length + 2);
        builder.Append('"');
        foreach (var character in value.Normalize(NormalizationForm.FormC))
        {
            switch (character)
            {
                case '"': builder.Append("\\\""); break;
                case '\\': builder.Append("\\\\"); break;
                case '\b': builder.Append("\\b"); break;
                case '\t': builder.Append("\\t"); break;
                case '\n': builder.Append("\\n"); break;
                case '\f': builder.Append("\\f"); break;
                case '\r': builder.Append("\\r"); break;
                default:
                    if (character < 0x20)
                    {
                        builder.Append("\\u");
                        builder.Append(((int)character).ToString(
                            "x4",
                            System.Globalization.CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        builder.Append(character);
                    }

                    break;
            }
        }

        builder.Append('"');
        return builder.ToString();
    }

    private sealed class ExternalControlContractContext
    {
        public ExternalControlContractContext(ProjectServicePaths paths)
        {
            Paths = paths;
        }

        public ProjectServicePaths Paths { get; }
        public int FixedCommandSlots { get; set; }
        public bool UnityCanonicalCompatible { get; set; }
        public bool CrashRecoveryCompleted { get; set; }
        public bool InvalidRequestsPreserved { get; set; }
        public bool FirstFullGatePassed { get; set; }
        public bool RunControlPassed { get; set; }
        public bool IdleClosePassed { get; set; }
        public bool BusyDrainPassed { get; set; }
        public bool DeadEditorDetected { get; set; }
        public long MaximumObservedStatusBytes { get; set; }

        public ExternalControlHarness CreateHarness(
            string name,
            IExternalControlAtomicReplace? atomicReplace = null)
        {
            var root = Path.Combine(Paths.CreateCaseRoot(name), "control");
            Paths.AssertOwned(root);
            return new ExternalControlHarness(Paths, root, atomicReplace);
        }
    }

    private sealed class ExternalControlHarness
    {
        public ExternalControlHarness(
            ProjectServicePaths paths,
            string controlRoot,
            IExternalControlAtomicReplace? atomicReplace = null)
        {
            Paths = paths;
            Store = new ExternalControlStore(paths, controlRoot, atomicReplace);
            Clock = new FixedExternalControlClock(
                new DateTimeOffset(2026, 7, 27, 10, 0, 0, TimeSpan.Zero));
            ProcessProbe = new FixedExternalEditorProcessProbe();
            WorkerProbe = new FixedExternalWorkerProcessProbe();
            var settingsPath = Path.Combine(
                paths.ProjectRoot,
                "ProjectSettings",
                "UnityResDBSettings.json");
            var settingsBytes = UnityResDBProjectBindingSettings.CreateAdoptionBytes(
                ProjectId,
                new[] { "Assets" },
                new[] { "**/AIWork/**" });
            if (File.Exists(settingsPath))
            {
                if (!File.ReadAllBytes(settingsPath).AsSpan().SequenceEqual(settingsBytes))
                {
                    throw new InvalidDataException(
                        "Synthetic project settings already contain a different binding.");
                }
            }
            else
            {
                File.WriteAllBytes(settingsPath, settingsBytes);
            }

            var settings = UnityResDBProjectBindingSettings.Load(paths.ProjectRoot);
            var configuration = new ExternalProjectConfiguration(
                ExternalControlProtocol.ConfigurationSchema,
                settings.Excludes,
                "2026-07-27T09:00:00Z",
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
            WriteBytes(Store.Paths.ConfigurationPath, configuration.ToCanonicalBytes());
            Configuration = Store.ReadConfiguration();
        }

        public ExternalControlStore Store { get; }
        public ProjectServicePaths Paths { get; }
        public ExternalProjectConfiguration Configuration { get; }
        public FixedExternalControlClock Clock { get; }
        public FixedExternalEditorProcessProbe ProcessProbe { get; }
        public FixedExternalWorkerProcessProbe WorkerProbe { get; }
        public string? ActiveGeneration { get; set; }

        public ExternalProjectServiceAdapter CreateAdapter(string? activeGeneration = null)
        {
            return new ExternalProjectServiceAdapter(
                Store,
                activeGeneration,
                Clock,
                ProcessProbe,
                WorkerProbe);
        }

        public void WriteCommand(
            ExternalCommandSlot slot,
            string command,
            string commandId,
            string? projectId = null)
        {
            var bytes = CanonicalObject(
                ("authority", JsonString(ExternalControlProtocol.CommandAuthority)),
                ("command", JsonString(command)),
                ("command_id", JsonString(commandId)),
                ("command_schema", JsonString(ExternalControlProtocol.CommandSchema)),
                ("config_hash", JsonString(Configuration.ConfigurationHash)),
                ("created_utc", JsonString("2026-07-27T10:00:00Z")),
                ("instance_id", JsonString(Configuration.InstanceId)),
                ("package_version", JsonString(Configuration.PackageVersion)),
                ("project_id", JsonString(projectId ?? Configuration.ProjectId)),
                ("stop_budget_milliseconds", IsFullRebuild(command) ? "750000" : "0"));
            WriteBytes(Store.Paths.GetRequestPath(slot), bytes);
        }

        public ExternalEditorCommand CreateCommand(string command, string commandId)
        {
            return new ExternalEditorCommand(
                ExternalControlProtocol.CommandAuthority,
                command,
                commandId,
                ExternalControlProtocol.CommandSchema,
                Configuration.ConfigurationHash,
                "2026-07-27T10:00:00Z",
                Configuration.InstanceId,
                Configuration.PackageVersion,
                Configuration.ProjectId,
                IsFullRebuild(command) ? 750_000 : 0);
        }

        private static bool IsFullRebuild(string command) =>
            command is "fast_full_rebuild_v1" or "full_rebuild_v1" or "full_rebuild_v2";

        public void WriteSession(string state, long sequence, string sessionId)
        {
            var bytes = CanonicalObject(
                ("config_hash", JsonString(Configuration.ConfigurationHash)),
                ("editor_process_id", EditorProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                ("editor_process_start_unix_ms", EditorProcessStartUnixMs.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                ("instance_id", JsonString(Configuration.InstanceId)),
                ("package_version", JsonString(Configuration.PackageVersion)),
                ("project_id", JsonString(Configuration.ProjectId)),
                ("sequence", sequence.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                ("session_id", JsonString(sessionId)),
                ("session_schema", JsonString(ExternalControlProtocol.EditorSessionSchema)),
                ("state", JsonString(state)),
                ("updated_utc", JsonString("2026-07-27T10:00:00Z")));
            WriteBytes(Store.Paths.EditorSessionPath, bytes);
        }

        public void WriteWorkerStatus(
            string commandId,
            string launchId,
            long processId,
            long processStartUtcTicks,
            string phase = "building_candidate",
            DateTimeOffset? heartbeatUtc = null)
        {
            var jobId = "job-" + Guid.Parse(commandId).ToString("N");
            var workerPaths = new IndexWorkerPaths(Paths, jobId);
            IndexWorkerProtocol.WriteStatus(
                Paths,
                workerPaths.StatusPath,
                new IndexWorkerStatus(
                    IndexWorkerStatus.ExpectedSchema,
                    jobId,
                    launchId,
                    checked((int)processId),
                    processStartUtcTicks,
                    phase,
                    1,
                    heartbeatUtc ?? Clock.UtcNow,
                    0,
                    10,
                    false));
        }

        public RecoveredIndexWorkerResult CreateRecoveredResult(
            string commandId,
            string generation,
            IndexWorkerTerminalState state)
        {
            var jobId = "job-" + Guid.Parse(commandId).ToString("N");
            var request = new IndexWorkerRequest(
                IndexWorkerRequest.ExpectedSchema,
                jobId,
                generation,
                ManifestDescriptorPath: Path.Combine(Paths.RunRoot, "recovery-placeholder.json"),
                Plan: new ManifestReconcilePlan(
                    ManifestReconcileMode.Full,
                    new[] { ManifestReconcileReason.ManualFull },
                    Array.Empty<string>(),
                    Array.Empty<string>(),
                    Array.Empty<string>()),
                ManifestReceipt: new IndexWorkerManifestReceipt(
                    IndexWorkerManifestReceipt.ExpectedSchema,
                    new string('0', 64),
                    new string('1', 64),
                    new string('2', 64),
                    10,
                    8,
                    Complete: true,
                    Failure: null),
                SourceRoots: Array.Empty<IndexWorkerSourceRoot>(),
                AttemptSettings: IndexWorkerPreviewProfileComposer.Compose(
                    IndexWorkerParallelSettingsDocument.CreateDefault(Configuration.ProjectId)),
                ExecutionProfile: ProductionExecutionProfileSnapshot.CreatePoc(
                    ProductionExecutionProfileRegistry.Package.Resolve(
                        ProductionExecutionProfileRegistry.BootstrapProfileId,
                        ProductionExecutionProfileRegistry.BootstrapProfileVersion).Limits),
                RequireCompleteCandidate: true)
            {
                WorkerLaunchId = commandId
            };
            var published = state == IndexWorkerTerminalState.Published;
            var result = new IndexWorkerResult(
                IndexWorkerResult.ExpectedSchema,
                jobId,
                generation,
                state,
                published,
                published ? null : state == IndexWorkerTerminalState.Cancelled
                    ? "cancelled"
                    : "fixture_failure",
                published ? null : "terminal fixture",
                published ? "valid_complete" : null,
                published ? null : ActiveGeneration,
                published ? generation : ActiveGeneration,
                10,
                8,
                4,
                3,
                2,
                1,
                1,
                1,
                1,
                1,
                0,
                1,
                0,
                1,
                1,
                IndexWorkerV4AttemptSummary.Unpinned(),
                IndexWorkerPerformanceMetrics.Empty());
            var persistedClaim = Store.PeekCommand(
                ExternalCommandSlot.Index,
                Configuration) ?? throw new InvalidOperationException(
                    "Recovery fixture requires a persisted Index claim.");
            var lifecycle = new IndexLifecycleReceiptStore(Paths, jobId);
            _ = lifecycle.EnsureExternalRequest(
                persistedClaim,
                Configuration,
                IndexLifecycleServiceIdentity.Current(),
                Clock.UtcNow,
                claimAlreadyExists: true);
            _ = lifecycle.MarkWorkerLaunched(
                Configuration,
                new IndexWorkerLaunchObservation(
                    commandId,
                    Environment.ProcessId,
                    Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks));
            return new RecoveredIndexWorkerResult(request, result, published ? 4096 : 0);
        }

        public void WriteAck(
            ExternalCommandSlot slot,
            ExternalEditorCommand command,
            string disposition)
        {
            var bytes = CanonicalObject(
                ("ack_schema", JsonString(ExternalControlProtocol.AckSchema)),
                ("command", JsonString(command.Command)),
                ("command_id", JsonString(command.CommandId)),
                ("completed_utc", JsonString("2026-07-27T10:00:00Z")),
                ("config_hash", JsonString(Configuration.ConfigurationHash)),
                ("disposition", JsonString(disposition)),
                ("error_code", JsonString("")),
                ("error_message", JsonString("")),
                ("instance_id", JsonString(Configuration.InstanceId)),
                ("package_version", JsonString(Configuration.PackageVersion)),
                ("project_id", JsonString(Configuration.ProjectId)));
            WriteBytes(Store.Paths.GetAckPath(slot), bytes);
        }

        public void WriteBytes(string path, byte[] bytes)
        {
            var fullPath = Store.Paths.RequireOwned(path, "external contract fixture");
            var parent = Path.GetDirectoryName(fullPath)
                ?? throw new InvalidOperationException("Fixture output has no parent.");
            Store.Paths.RequireOwned(parent, "external contract fixture directory");
            Directory.CreateDirectory(parent);
            Store.Paths.RequireOwned(parent, "external contract fixture directory");
            File.WriteAllBytes(fullPath, bytes);
        }
    }

    private sealed class FixedExternalControlClock : IExternalControlClock
    {
        public FixedExternalControlClock(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; }
    }

    private sealed class FixedExternalEditorProcessProbe : IExternalEditorProcessProbe
    {
        public bool Alive { get; set; } = true;

        public bool Matches(long processId, long processStartUnixMilliseconds)
        {
            return Alive && processId == EditorProcessId &&
                processStartUnixMilliseconds == EditorProcessStartUnixMs;
        }
    }

    private sealed class ScriptedAtomicReplace : IExternalControlAtomicReplace
    {
        private readonly Queue<IOException> failures;

        public ScriptedAtomicReplace(params IOException[] failures)
        {
            this.failures = new Queue<IOException>(failures);
        }

        public int ReplaceCalls { get; private set; }
        public int WaitCalls { get; private set; }

        public void FailNext(IOException failure)
        {
            failures.Enqueue(failure);
        }

        public void Replace(string sourcePath, string destinationPath)
        {
            ReplaceCalls++;
            if (failures.Count != 0)
            {
                throw failures.Dequeue();
            }

            File.Replace(sourcePath, destinationPath, null);
        }

        public void WaitBeforeRetry(int attempt)
        {
            WaitCalls++;
        }
    }

    private sealed class FixedExternalWorkerProcessProbe : IExternalWorkerProcessProbe
    {
        public bool Alive { get; set; } = true;

        public long ProcessId { get; set; } = 7331;

        public long ProcessStartUtcTicks { get; set; } = 638577000000000000;

        public bool Matches(long processId, long processStartUtcTicks)
        {
            return Alive && processId == ProcessId &&
                processStartUtcTicks == ProcessStartUtcTicks;
        }
    }
}
