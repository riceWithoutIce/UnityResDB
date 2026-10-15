#if RESDB_PROVIDER_VALIDATION_HARNESS

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using QueryTransport = Rice.UnityResDB.QueryTransport;
using EditorAtomicFile = RiceWithoutIce.UnityResDB.Editor.UnityResDBAtomicFile;
using EditorConfiguration = RiceWithoutIce.UnityResDB.Editor.UnityResDBExternalProjectConfiguration;
using EditorControlPaths = RiceWithoutIce.UnityResDB.Editor.UnityResDBExternalControlPaths;
using EditorControlProtocol = RiceWithoutIce.UnityResDB.Editor.UnityResDBExternalControlProtocol;
using EditorFormalBinding = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalCaptureBinding;
using EditorFormalCapture = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalImportCapture;
using EditorImportQueueConfiguration = RiceWithoutIce.UnityResDB.Editor.UnityResDBImportQueueV2Configuration;
using EditorImportQueue = RiceWithoutIce.UnityResDB.Editor.UnityResDBImportQueueV2;
using EditorSettings = RiceWithoutIce.UnityResDB.Editor.UnityResDBProjectBindingSettings;
using EditorTransition = RiceWithoutIce.UnityResDB.Editor.UnityResDBProjectBindingTransition;
using EditorTransitionPoint = RiceWithoutIce.UnityResDB.Editor.UnityResDBProjectBindingTransitionPoint;
using EditorControlStore = RiceWithoutIce.UnityResDB.Editor.UnityResDBExternalControlStore;
using EditorParallelSettings = RiceWithoutIce.UnityResDB.Editor.UnityResDBParallelSettingsSnapshot;
using EditorParallelSettingsStore = RiceWithoutIce.UnityResDB.Editor.UnityResDBParallelSettingsStore;
using EditorProfileActiveBinding = RiceWithoutIce.UnityResDB.Editor.UnityResDBProductionExecutionProfileActiveBinding;
using EditorProfileAck = RiceWithoutIce.UnityResDB.Editor.UnityResDBProductionExecutionProfileActivationAck;
using EditorProfileRegistry = RiceWithoutIce.UnityResDB.Editor.UnityResDBProductionExecutionProfileRegistry;
using EditorProfileStore = RiceWithoutIce.UnityResDB.Editor.UnityResDBProductionExecutionProfileStore;
using EditorServiceStatus = RiceWithoutIce.UnityResDB.Editor.UnityResDBExternalServiceStatus;
using EditorSession = RiceWithoutIce.UnityResDB.Editor.UnityResDBExternalEditorSession;
using EditorCommandSlot = RiceWithoutIce.UnityResDB.Editor.UnityResDBExternalCommandSlot;
using ReadinessAttempt = RiceWithoutIce.UnityResDB.Editor.UnityResDBServiceReadinessAttempt;
using EditorServiceCommandOptions = RiceWithoutIce.UnityResDB.Editor.UnityResDBServiceCommandOptions;
using EditorServiceChildProcess = RiceWithoutIce.UnityResDB.Editor.UnityResDBServiceChildProcess;
using EditorLaunchDecision = RiceWithoutIce.UnityResDB.Editor.UnityResDBServiceLaunchDecision;
using EditorLaunchDisposition = RiceWithoutIce.UnityResDB.Editor.UnityResDBServiceLaunchDisposition;
using CaptureOutcome = RiceWithoutIce.UnityResDB.Editor.UnityResDBCaptureOutcome;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class ProjectBindingAdmissionContractTests
{
    public const int ExpectedFixtureCount = 22;

    private static readonly JsonSerializerOptions TransitionEvidenceOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        return new[]
        {
            RunOne("initialize_uses_authoritative_identity_without_index", () =>
                InitializeUsesAuthoritativeIdentityWithoutIndex(parent)),
            RunOne("binding_is_idempotent_across_restart_and_copy", () =>
                BindingIsIdempotentAcrossRestartAndCopy(parent)),
            RunOne("record_digest_and_compatibility_fingerprint_are_distinct", () =>
                RecordDigestAndCompatibilityFingerprintAreDistinct(parent)),
            RunOne("enablement_invalidates_admission_snapshot", () =>
                EnablementInvalidatesAdmissionSnapshot(parent)),
            RunOne("service_readiness_and_retry_reuse_one_owner", () =>
                ServiceReadinessAndRetryReuseOneOwner(parent)),
            RunOne("readiness_faults_preserve_adoption_and_data", () =>
                ReadinessFaultsPreserveAdoptionAndData(parent)),
            RunOne("formal_capture_has_four_outcomes_without_legacy_activation", () =>
                FormalCaptureHasFourOutcomesWithoutLegacyActivation(parent)),
            RunOne("capture_survives_pause_stop_and_missing_baseline", () =>
                CaptureSurvivesPauseStopAndMissingBaseline(parent)),
            RunOne("invalid_binding_and_queue_faults_fail_closed", () =>
                InvalidBindingAndQueueFaultsFailClosed(parent)),
            RunOne("explicit_transition_resets_development_queue_and_preserves_commit_boundary", () =>
                ExplicitTransitionResetsDevelopmentQueueAndPreservesCommitBoundary(parent)),
            RunOne("identity_transition_retires_owned_auxiliary_state", () =>
                IdentityTransitionRetiresOwnedAuxiliaryState(parent)),
            RunOne("committed_target_completion_preserves_target_work_and_preferences", () =>
                CommittedTargetCompletionPreservesTargetWorkAndPreferences(parent)),
            RunOne("matching_initialize_is_idempotent_and_foreign_auxiliary_refuses", () =>
                MatchingInitializeIsIdempotentAndForeignAuxiliaryRefuses(parent)),
            RunOne("post_commit_auxiliary_failure_recovers_without_second_queue_reset", () =>
                PostCommitAuxiliaryFailureRecoversWithoutSecondQueueReset(parent)),
            RunOne("command_slot_transition_retires_prior_acks_and_refuses_foreign", () =>
                CommandSlotTransitionRetiresPriorAcksAndRefusesForeign(parent)),
            RunOne("service_status_rejects_old_baseline_for_unpublished_current_command", () =>
                ServiceStatusRejectsOldBaselineForUnpublishedCurrentCommand(parent)),
            RunOne("published_claim_terminal_recovery_retires_prior_ack_without_worker_launch", () =>
                PublishedClaimTerminalRecoveryRetiresPriorAckWithoutWorkerLaunch(parent)),
            RunOne("ordinary_host_restart_preserves_published_recovery_projection", () =>
                OrdinaryHostRestartPreservesPublishedRecoveryProjection(parent)),
            RunOne("service_command_options_are_shared_strict_and_reach_sidecar", () =>
                ServiceCommandOptionsAreSharedStrictAndReachSidecar(parent)),
            RunOne("supervision_stops_recovery_retry_and_retains_actual_stderr", () =>
                SupervisionStopsRecoveryRetryAndRetainsActualStderr(parent)),
            RunOne("same_copy_clients_share_the_production_query_manager", () =>
                SameCopyClientsShareTheProductionQueryManager(parent)),
            RunOne("different_copy_and_old_binding_requests_do_not_cross_route", () =>
                DifferentCopyAndOldBindingRequestsDoNotCrossRoute(parent))
        };
    }

    private static void CommandSlotTransitionRetiresPriorAcksAndRefusesForeign(
        ProjectServicePaths parent)
    {
        var fixture = TransitionFixture.Create(parent, "transition-command-acks");
        fixture.WriteSourceCommandAcks();
        var expected = fixture.ReadLiveCommandAckBytes();
        fixture.Commit();
        var committed = fixture.Binding.ServiceStore.ReadFormalConfiguration();
        Require(committed.ProjectId == fixture.Binding.EditorConfiguration.ProjectId &&
                committed.InstanceId == fixture.Binding.EditorConfiguration.InstanceId &&
                committed.ConfigurationHash ==
                    fixture.Binding.EditorConfiguration.ConfigurationHash &&
                fixture.HasDiscardedCommandAcksWithDiagnostics(expected),
            "Known-prior command acknowledgements were not discarded with attributable diagnostics.");

        var foreign = TransitionFixture.Create(parent, "transition-command-ack-foreign");
        foreign.WriteForeignCommandAck();
        var before = File.ReadAllBytes(
            foreign.Binding.EditorPaths.GetAckPath(EditorCommandSlot.Index));
        var failure = ObserveFailure(
            () => foreign.Commit(),
            "Foreign command acknowledgement transition");
        Require(failure is InvalidDataException &&
                failure.Message ==
                    "External Index acknowledgement has unknown or foreign project ownership." &&
                File.ReadAllBytes(
                    foreign.Binding.EditorPaths.GetAckPath(EditorCommandSlot.Index))
                    .SequenceEqual(before),
            "Foreign command acknowledgement was not refused without mutation.");
    }

    private static void ServiceStatusRejectsOldBaselineForUnpublishedCurrentCommand(
        ProjectServicePaths parent)
    {
        using var harness = new FullRebuildV2ActivationContractTests.ActivationHarness(
            parent,
            "task071-status-attribution",
            InitializeFormalBinding);
        var baselineCommandId = Guid.NewGuid().ToString("D");
        var baselineAdapter = harness.AdmitV2(baselineCommandId);
        var baseline = harness.RunProductionV2(baselineAdapter, baselineCommandId);
        baselineAdapter.CompleteActiveFastIndex(baseline);
        Require(baseline.Published,
            "TASK-071 status attribution fixture did not publish baseline A.");

        var currentCommandId = Guid.NewGuid().ToString("D");
        _ = harness.AdmitV2(currentCommandId, baseline.Generation);
        var statusBytes = File.ReadAllBytes(harness.Store.Paths.ServiceStatusPath);
        var editorStatus = EditorServiceStatus.ParseCanonical(statusBytes);
        Require(editorStatus.ToCanonicalBytes().SequenceEqual(statusBytes) &&
                editorStatus.StatusSchema == EditorControlProtocol.StatusSchemaV3 &&
                editorStatus.ActiveGeneration == baseline.Generation &&
                editorStatus.CommandId == currentCommandId &&
                editorStatus.CommandPublication == "unproven" &&
                editorStatus.CommandCompletion == "pending" &&
                editorStatus.CommandGeneration == "" &&
                !editorStatus.HasPublishedCommandCompletionFailure &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Old baseline A was misattributed as publication of current command B.");
    }

    private static void PublishedClaimTerminalRecoveryRetiresPriorAckWithoutWorkerLaunch(
        ProjectServicePaths parent)
    {
        using var harness = new FullRebuildV2ActivationContractTests.ActivationHarness(
            parent,
            "task071-published-recovery",
            InitializeFormalBinding);
        var prior = CreatePriorConfiguration(harness.ProjectRoot, harness.Configuration);
        WritePriorBindingAndAck(harness.Store, prior);
        var oldAckBytes = File.ReadAllBytes(
            harness.Store.Paths.GetAckPath(ExternalCommandSlot.Index));
        var commandId = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(commandId);
        var result = harness.RunProductionV2(adapter, commandId);
        Require(result.Published, "TASK-071 recovery fixture did not publish its generation.");
        var originalFailure = ObserveFailure(
            () => adapter.CompleteActiveFastIndex(result),
            "Old acknowledgement must fail ordinary completion");
        Require(originalFailure is ProjectServiceContractException contract &&
                contract.Code == "external_command_ack_project_mismatch" &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Ordinary completion did not preserve the published claim and initiating error.");

        var contradictionAdapter = new ExternalProjectServiceAdapter(
            harness.Store,
            result.Generation,
            allowKnownPriorAckRetirement: true);
        var contradiction = ObserveFailure(
            () => contradictionAdapter.TryRecoverTerminalFastIndex(
                result with { Generation = Guid.NewGuid().ToString("D") }),
            "Contradictory published recovery evidence");
        Require(contradiction is ProjectServiceContractException mismatch &&
                mismatch.Code == "external_index_recovery_identity_mismatch" &&
                File.ReadAllBytes(harness.Store.Paths.GetAckPath(ExternalCommandSlot.Index))
                    .SequenceEqual(oldAckBytes) &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Contradictory publication evidence weakened identity checks or changed state.");

        var discardedFaultObserved = false;
        var claimRetirementFaultObserved = false;
        var interruptedStore = new ExternalControlStore(
            harness.Paths,
            atomicReplace: null,
            retirementFaultInjector: point =>
            {
                if (point == ExternalCommandRetirementPoint.AfterPriorAckDiscarded &&
                    !discardedFaultObserved)
                {
                    discardedFaultObserved = true;
                    throw new IOException("task071_after_prior_ack_discarded");
                }
                if (point == ExternalCommandRetirementPoint.BeforeClaimRetired &&
                    !claimRetirementFaultObserved)
                {
                    claimRetirementFaultObserved = true;
                    throw new IOException("task071_after_terminal_before_claim_retired");
                }
            });
        var interruptedAdapter = new ExternalProjectServiceAdapter(
            interruptedStore,
            result.Generation,
            allowKnownPriorAckRetirement: true);
        var interruption = ObserveFailure(
            () => interruptedAdapter.TryRecoverTerminalFastIndex(result),
            "Interrupted acknowledgement retirement");
        var diagnosticPath = Directory.EnumerateFiles(
            Path.Combine(harness.Store.Paths.CommandHistoryRoot, "index"))
            .Single();
        var diagnosticBytes = File.ReadAllBytes(diagnosticPath);
        var diagnostic = RiceWithoutIce.UnityResDB.Editor
            .UnityResDBCommandAckRetirementDiagnostic.ParseCanonical(diagnosticBytes);
        var interruptedStatus = EditorServiceStatus.ParseCanonical(
            File.ReadAllBytes(harness.Store.Paths.ServiceStatusPath));
        Require(interruption is IOException &&
                interruption.Message == "task071_after_prior_ack_discarded" &&
                diagnostic.AcknowledgementSha256 ==
                    Convert.ToHexString(SHA256.HashData(oldAckBytes)).ToLowerInvariant() &&
                diagnostic.Description.Contains(diagnostic.CommandId, StringComparison.Ordinal) &&
                !diagnosticBytes.SequenceEqual(oldAckBytes) &&
                !File.Exists(harness.Store.Paths.GetAckPath(ExternalCommandSlot.Index)) &&
                !Directory.EnumerateFiles(
                    Path.Combine(harness.Store.Paths.CommandHistoryRoot, "index"),
                    "*.ack.json").Any() &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
                interruptedStatus.HasPublishedCommandCompletionFailure &&
                interruptedStatus.LastError.Contains(
                    "task071_after_prior_ack_discarded",
                    StringComparison.Ordinal),
            "Interrupted discard lost attribution, original error, pending recovery, or claim.");

        var lifecycleInterruption = ObserveFailure(
            () => interruptedAdapter.TryRecoverTerminalFastIndex(result),
            "Interrupted terminal lifecycle and claim retirement");
        var terminalLifecycle = new IndexLifecycleReceiptStore(
            harness.Paths,
            result.JobId).Read(harness.Configuration);
        var terminalPendingStatus = EditorServiceStatus.ParseCanonical(
            File.ReadAllBytes(harness.Store.Paths.ServiceStatusPath));
        Require(lifecycleInterruption is IOException &&
                lifecycleInterruption.Message ==
                    "task071_after_terminal_before_claim_retired" &&
                terminalLifecycle?.Stage == "terminal" &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
                terminalPendingStatus.CommandId == commandId &&
                terminalPendingStatus.CommandPublication == "published" &&
                terminalPendingStatus.CommandCompletion == "pending" &&
                terminalPendingStatus.HasPublishedCommandCompletionFailure &&
                terminalPendingStatus.LastError.Contains(
                    "task071_after_terminal_before_claim_retired",
                    StringComparison.Ordinal),
            "Terminal lifecycle interruption exposed premature completion or lost recovery state.");

        var recovery = new ExternalProjectServiceAdapter(
            harness.Store,
            result.Generation,
            allowKnownPriorAckRetirement: true);
        Require(recovery.TryRecoverTerminalFastIndex(result),
            "Explicit terminal recovery did not complete the published claim.");
        var ack = harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration);
        var lifecycle = new IndexLifecycleReceiptStore(
            harness.Paths,
            result.JobId).Read(harness.Configuration);
        var active = harness.Publisher.ObserveActiveControl();
        var snapshot = recovery.Snapshot();
        Require(ack?.CommandId == commandId && ack.Disposition == "published" &&
                lifecycle?.Stage == "terminal" && lifecycle.SuccessfulLaunchCount == 1 &&
                lifecycle.MaximumConcurrentWorkers == 1 &&
                active?.Generation == result.Generation &&
                !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
                snapshot.Service.Phase == ServicePhase.Idle &&
                snapshot.ActiveIndexCommandId == null &&
                diagnostic.Description.Contains(diagnostic.CommandId, StringComparison.Ordinal) &&
                EditorServiceStatus.ParseCanonical(
                    File.ReadAllBytes(harness.Store.Paths.ServiceStatusPath)) is var completed &&
                completed.CommandId == commandId &&
                completed.CommandPublication == "published" &&
                completed.CommandCompletion == "completed" &&
                !completed.HasPublishedCommandCompletionFailure,
            "Explicit recovery changed publication, duplicated launch, or failed terminal cleanup.");
    }

    private static void OrdinaryHostRestartPreservesPublishedRecoveryProjection(
        ProjectServicePaths parent)
    {
        using var harness = new FullRebuildV2ActivationContractTests.ActivationHarness(
            parent,
            "task071-restart-projection",
            InitializeFormalBinding);
        var productionPaths = ProjectServicePaths.Production(harness.ProjectRoot);
        var productionStore = new ExternalControlStore(productionPaths);
        var productionPublisher = new Rice.UnityResDB.FactAggregator.ImmutableGenerationPublisher(
            productionPaths.RunRoot,
            productionPaths.PublicationRoot);
        var prior = CreatePriorConfiguration(harness.ProjectRoot, harness.Configuration);
        WritePriorBindingAndAck(productionStore, prior);
        var oldAckBytes = File.ReadAllBytes(
            productionStore.Paths.GetAckPath(ExternalCommandSlot.Index));
        var commandId = Guid.NewGuid().ToString("D");
        harness.WriteCommand(
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            commandId);
        var adapter = new ExternalProjectServiceAdapter(productionStore);
        Require(adapter.ProcessOnce(),
            "The restart projection command was not admitted on production paths.");
        var admitted = adapter.Snapshot();
        Require(admitted.ActiveIndexCommandId == commandId &&
                admitted.ActiveIndexCommand ==
                    SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity &&
                admitted.Service.ActiveWorkers == 1,
            "The production-path adapter did not own the restart projection command.");
        var result = ProductionFastFullRebuildJob.RunAsync(
                productionPaths,
                harness.Configuration,
                commandId,
                typeof(ProjectServiceRuntime).Assembly.Location,
                CancellationToken.None,
                observation => adapter.RecordWorkerLaunched(commandId, observation),
                () => adapter.RecordDuplicateWorkerLaunchRejected(commandId),
                adapter.GetActiveJobTiming(commandId),
                deferLargeYaml: true,
                requireCompleteCandidate: true,
                commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
                coveragePolicyIdentity:
                    SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity)
            .GetAwaiter()
            .GetResult();
        var originalFailure = ObserveFailure(
            () => adapter.CompleteActiveFastIndex(result),
            "Restart projection setup completion");
        var activeBefore = productionPublisher.ReadActive() ??
            throw new InvalidOperationException("Restart projection fixture has no active generation.");
        var fastPaths = new SourceEpochWorkerPaths(productionPaths, result.JobId);
        var resultBytes = File.ReadAllBytes(fastPaths.ResultPath);
        var missingResultPath = fastPaths.ResultPath + ".d2-missing";
        File.Move(fastPaths.ResultPath, missingResultPath);
        var missingFailure = RunOrdinaryRestart(harness.ProjectRoot);
        var missingStatus = ReadEditorStatusShared(
            productionStore,
            harness.Configuration);
        File.Move(missingResultPath, fastPaths.ResultPath);
        Require(missingFailure is ProjectServiceContractException missingContract &&
                missingContract.Code == "external_command_ack_project_mismatch" &&
                missingStatus.CommandId == commandId &&
                missingStatus.CommandPublication == "unproven" &&
                missingStatus.CommandCompletion == "pending" &&
                missingStatus.CommandGeneration == "" &&
                !missingStatus.HasPublishedCommandCompletionFailure,
            "Missing result evidence falsely attributed publication across ordinary restart.");

        File.WriteAllBytes(
            fastPaths.ResultPath,
            ExternalControlProtocol.SerializeCanonical(
                result with { ReceiptSha256 = new string('0', 64) }));
        var contradictoryFailure = RunOrdinaryRestart(harness.ProjectRoot);
        var contradictoryStatus = ReadEditorStatusShared(
            productionStore,
            harness.Configuration);
        File.WriteAllBytes(fastPaths.ResultPath, resultBytes);
        var contradictoryContract = contradictoryFailure as ProjectServiceContractException;
        var contradictoryDiagnostic =
            "actual_type=" + contradictoryFailure.GetType().Name +
            ", actual_code=" + (contradictoryContract?.Code ?? "<none>") +
            ", actual_message=" + BoundDiagnostic(contradictoryFailure.Message) +
            ", command_id=" + contradictoryStatus.CommandId +
            ", publication=" + contradictoryStatus.CommandPublication +
            ", completion=" + contradictoryStatus.CommandCompletion +
            ", generation=" + contradictoryStatus.CommandGeneration +
            ", ui_recovery=" +
                contradictoryStatus.HasPublishedCommandCompletionFailure.ToString();
        Require(contradictoryFailure is ProjectServiceContractException,
            "Contradictory result evidence did not fail with a Project Service contract error. " +
            contradictoryDiagnostic);
        Require(contradictoryContract!.Code == "index_worker_recovery_configuration_mismatch",
            "Contradictory receipt digest returned an unexpected recovery error code. " +
            contradictoryDiagnostic);
        Require(contradictoryStatus.CommandId == commandId,
            "Contradictory result evidence lost the current command identity. " +
            contradictoryDiagnostic);
        Require(contradictoryStatus.CommandPublication == "unproven",
            "Contradictory result evidence falsely attributed current-command publication. " +
            contradictoryDiagnostic);
        Require(contradictoryStatus.CommandCompletion == "pending",
            "Contradictory result evidence falsely completed the current command. " +
            contradictoryDiagnostic);
        Require(!contradictoryStatus.HasPublishedCommandCompletionFailure,
            "Contradictory result evidence exposed unsupported published-command recovery. " +
            contradictoryDiagnostic);

        var restartFailure = RunOrdinaryRestart(harness.ProjectRoot);
        var restartStatus = ReadEditorStatusShared(
            productionStore,
            harness.Configuration);
        var lifecycleBeforeRecovery = new IndexLifecycleReceiptStore(
            productionPaths,
            result.JobId).Read(harness.Configuration);
        var activeAfterRestart = productionPublisher.ReadActive();
        Require(originalFailure is ProjectServiceContractException originalContract &&
                originalContract.Code == "external_command_ack_project_mismatch" &&
                restartFailure is ProjectServiceContractException restartContract &&
                restartContract.Code == originalContract.Code &&
                restartStatus.CommandId == commandId &&
                restartStatus.CommandPublication == "published" &&
                restartStatus.CommandCompletion == "pending" &&
                restartStatus.CommandGeneration == result.Generation &&
                restartStatus.HasPublishedCommandCompletionFailure &&
                restartStatus.LastError.Contains(originalContract.Code, StringComparison.Ordinal) &&
                File.Exists(productionStore.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
                File.ReadAllBytes(productionStore.Paths.GetAckPath(ExternalCommandSlot.Index))
                    .SequenceEqual(oldAckBytes) &&
                lifecycleBeforeRecovery is { } beforeRecoveryLifecycle &&
                beforeRecoveryLifecycle.Stage == "worker_launched" &&
                beforeRecoveryLifecycle.SuccessfulLaunchCount == 1 &&
                beforeRecoveryLifecycle.MaximumConcurrentWorkers == 1 &&
                activeAfterRestart is { } afterRestart &&
                afterRestart.Generation == activeBefore.Generation &&
                afterRestart.DatabaseSha256 == activeBefore.DatabaseSha256,
            "Ordinary restart lost published recovery, changed data, retired state, or launched work.");

        var recoveryHost = EditorServiceChildProcess.Start(
            RequireProductionSidecarPath(),
            EditorServiceCommandOptions.Create(
                harness.ProjectRoot,
                recoverPublishedCommand: true),
            harness.ProjectRoot);
        try
        {
            WaitForPublishedRecovery(
                productionStore,
                harness.Configuration,
                commandId,
                recoveryHost);
        }
        finally
        {
            TerminateOwnedSidecar(recoveryHost);
            recoveryHost.Dispose();
        }

        var recoveredAck = productionStore.ReadAck(
            ExternalCommandSlot.Index,
            harness.Configuration);
        var recoveredLifecycle = new IndexLifecycleReceiptStore(
            productionPaths,
            result.JobId).Read(harness.Configuration);
        var activeAfterRecovery = productionPublisher.ReadActive();
        var completedStatus = ReadEditorStatusShared(
            productionStore,
            harness.Configuration);
        var recoveryDiagnostic =
            "ack_command=" + (recoveredAck?.CommandId ?? "<null>") +
            ", ack_disposition=" + (recoveredAck?.Disposition ?? "<null>") +
            ", lifecycle_stage=" + (recoveredLifecycle?.Stage ?? "<null>") +
            ", successful_launches=" +
                (recoveredLifecycle?.SuccessfulLaunchCount.ToString() ?? "<null>") +
            ", maximum_concurrency=" +
                (recoveredLifecycle?.MaximumConcurrentWorkers.ToString() ?? "<null>") +
            ", claim_exists=" +
                File.Exists(productionStore.Paths.GetClaimPath(ExternalCommandSlot.Index)) +
            ", active_generation=" + (activeAfterRecovery?.Generation ?? "<null>") +
            ", status_command=" + completedStatus.CommandId +
            ", status_publication=" + completedStatus.CommandPublication +
            ", status_completion=" + completedStatus.CommandCompletion +
            ", status_error=" + BoundDiagnostic(completedStatus.LastError);
        Require(recoveredAck?.CommandId == commandId &&
                recoveredAck.Disposition == "published" &&
                recoveredLifecycle is { } terminalLifecycle &&
                terminalLifecycle.Stage == "terminal" &&
                terminalLifecycle.SuccessfulLaunchCount == 1 &&
                terminalLifecycle.MaximumConcurrentWorkers == 1 &&
                !File.Exists(productionStore.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
                activeAfterRecovery is { } afterRecovery &&
                afterRecovery.Generation == activeBefore.Generation &&
                afterRecovery.DatabaseSha256 == activeBefore.DatabaseSha256 &&
                completedStatus.CommandId == commandId &&
                completedStatus.CommandPublication == "published" &&
                completedStatus.CommandCompletion == "completed" &&
                !completedStatus.HasPublishedCommandCompletionFailure,
            "Explicit recovery changed publication, duplicated Worker launch, or stayed incomplete. " +
            recoveryDiagnostic);
    }

    private static Exception RunOrdinaryRestart(string projectRoot)
    {
        return ObserveFailure(
            () => ProductionProjectServiceHost.RunAsync(
                    projectRoot,
                    CancellationToken.None,
                    recoverPublishedCommand: false)
                .GetAwaiter().GetResult(),
            "Ordinary production host restart");
    }

    private static void WaitForPublishedRecovery(
        ExternalControlStore store,
        ExternalProjectConfiguration configuration,
        string commandId,
        EditorServiceChildProcess host)
    {
        var watch = Stopwatch.StartNew();
        while (watch.Elapsed < TimeSpan.FromSeconds(5))
        {
            ThrowIfSidecarTerminated(host);
            if (!File.Exists(store.Paths.GetClaimPath(ExternalCommandSlot.Index)))
            {
                var ack = store.ReadAck(
                    ExternalCommandSlot.Index,
                    configuration);
                var status = ReadEditorStatusShared(store, configuration);
                if (ack?.CommandId == commandId && ack.Disposition == "published" &&
                    status.CommandId == commandId &&
                    status.CommandPublication == "published" &&
                    status.CommandCompletion == "completed")
                {
                    return;
                }
            }
            Thread.Sleep(25);
        }

        ThrowIfSidecarTerminated(host);
        throw new TimeoutException("Explicit published-command recovery did not converge.");
    }

    private static EditorServiceStatus ReadEditorStatusShared(
        ExternalControlStore store,
        ExternalProjectConfiguration configuration)
    {
        var productionStatus = store.ReadStatusV3(configuration) ??
            throw new InvalidDataException("External Project Service v3 status is missing.");
        return EditorServiceStatus.ParseCanonical(
            ExternalControlProtocol.SerializeCanonical(productionStatus));
    }

    private static void ServiceCommandOptionsAreSharedStrictAndReachSidecar(
        ProjectServicePaths parent)
    {
        var expected = EditorServiceCommandOptions.Create(
            parent.ProjectRoot,
            recoverPublishedCommand: true);
        var parsed = EditorServiceCommandOptions.Parse(new[]
        {
            EditorServiceCommandOptions.ProjectRootOption,
            parent.ProjectRoot,
            EditorServiceCommandOptions.RecoverPublishedCommandOption
        });
        var commandLine = expected.ToCommandLine();
        Require(parsed.ProjectRoot == Path.GetFullPath(parent.ProjectRoot) &&
                parsed.RecoverPublishedCommand &&
                commandLine.StartsWith("service --project-root \"", StringComparison.Ordinal) &&
                commandLine.EndsWith(
                    "\" --recover-published-command",
                    StringComparison.Ordinal),
            "The shared Editor/Sidecar/Service command contract changed its recovery meaning. " +
            "actual_command_line=" + commandLine);

        var invalidArguments = new[]
        {
            Array.Empty<string>(),
            new[] { EditorServiceCommandOptions.RecoverPublishedCommandOption },
            new[] { EditorServiceCommandOptions.ProjectRootOption, parent.ProjectRoot, "value" },
            new[]
            {
                EditorServiceCommandOptions.ProjectRootOption,
                parent.ProjectRoot,
                EditorServiceCommandOptions.ProjectRootOption,
                parent.ProjectRoot
            },
            new[] { "--unknown", parent.ProjectRoot }
        };
        foreach (var invalid in invalidArguments)
        {
            var failure = ObserveFailure(
                () => EditorServiceCommandOptions.Parse(invalid),
                "Invalid shared service command options");
            Require(failure is ArgumentException,
                "Malformed, duplicate, or unknown service options were accepted. " +
                "actual_type=" + failure.GetType().Name +
                ", actual_message=" + BoundDiagnostic(failure.Message));
        }

        Require(File.Exists(RequireProductionSidecarPath()),
            "The actual production Sidecar executable was not supplied to the Harness.");
    }

    private static void SupervisionStopsRecoveryRetryAndRetainsActualStderr(
        ProjectServicePaths parent)
    {
        var disposition = new EditorLaunchDisposition();
        Require(disposition.Evaluate(
                publishedRecoveryRequired: true,
                ownerActive: false,
                launchedChildActive: false,
                ordinaryStartEligible: true,
                readinessRequested: true) == EditorLaunchDecision.WaitingForRecovery,
            "Published/pending state admitted an ordinary automatic or Retry launch.");

        disposition.RequestRecovery();
        Require(disposition.Evaluate(
                publishedRecoveryRequired: true,
                ownerActive: true,
                launchedChildActive: false,
                ordinaryStartEligible: true,
                readinessRequested: true) == EditorLaunchDecision.WaitingForOwnerBeforeRecovery &&
                disposition.RecoveryRequested,
            "Recovery intent was lost or a second owner was admitted during ordinary startup.");
        Require(disposition.Evaluate(
                publishedRecoveryRequired: true,
                ownerActive: false,
                launchedChildActive: false,
                ordinaryStartEligible: true,
                readinessRequested: true) == EditorLaunchDecision.LaunchRecovery,
            "The queued explicit recovery did not receive its one launch admission.");
        disposition.MarkRecoveryLaunchStarted();
        disposition.RecordRecoveryFailure("task073-explicit-recovery-failure");
        Require(disposition.Evaluate(
                publishedRecoveryRequired: true,
                ownerActive: false,
                launchedChildActive: false,
                ordinaryStartEligible: true,
                readinessRequested: true) == EditorLaunchDecision.RecoveryFailed &&
                disposition.Evaluate(
                    publishedRecoveryRequired: true,
                    ownerActive: false,
                    launchedChildActive: false,
                    ordinaryStartEligible: true,
                    readinessRequested: true) == EditorLaunchDecision.RecoveryFailed &&
                disposition.RecoveryFailure == "task073-explicit-recovery-failure",
            "Failed explicit recovery did not stay stopped with its initiating cause.");
        disposition.RequestRecovery();
        Require(disposition.Evaluate(
                publishedRecoveryRequired: true,
                ownerActive: false,
                launchedChildActive: false,
                ordinaryStartEligible: true,
                readinessRequested: true) == EditorLaunchDecision.LaunchRecovery,
            "A later explicit recovery request did not rearm one attempt.");

        var healthy = new EditorLaunchDisposition();
        Require(healthy.Evaluate(
                publishedRecoveryRequired: false,
                ownerActive: true,
                launchedChildActive: false,
                ordinaryStartEligible: true,
                readinessRequested: true) == EditorLaunchDecision.ReuseOwner,
            "Healthy matching owner reuse regressed.");

        var failingProject = parent.ProjectRoot;
        using var child = EditorServiceChildProcess.Start(
            RequireProductionSidecarPath(),
            EditorServiceCommandOptions.Create(
                failingProject,
                recoverPublishedCommand: false),
            failingProject);
        var completion = WaitForSidecarCompletion(child, TimeSpan.FromSeconds(10));
        var stderrBytes = Encoding.UTF8.GetByteCount(completion.StandardError);
        Require(completion.ExitCode != 0 &&
                stderrBytes > 0 &&
                stderrBytes <= EditorServiceChildProcess.MaximumStandardErrorBytes &&
                completion.Diagnostic.Contains(
                    "launch PID " + child.ProcessId,
                    StringComparison.Ordinal) &&
                completion.Diagnostic.Contains(
                    "exited with code " + completion.ExitCode,
                    StringComparison.Ordinal) &&
                completion.Diagnostic.Contains(
                    completion.StandardError.Trim(),
                    StringComparison.Ordinal),
            "Supervisor production helper did not retain bounded actual child stderr/exit. " +
            "actual_exit=" + completion.ExitCode +
            ", actual_stderr_bytes=" + stderrBytes +
            ", actual_diagnostic=" + BoundDiagnostic(completion.Diagnostic));
    }

    private static string RequireProductionSidecarPath()
    {
        var path = Environment.GetEnvironmentVariable(
            "UNITY_RESDB_PRODUCTION_SIDECAR_PATH");
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            throw new InvalidOperationException(
                "Actual production Sidecar executable path is missing: " + (path ?? "<null>"));
        }
        return Path.GetFullPath(path);
    }

    private static void ThrowIfSidecarTerminated(EditorServiceChildProcess child)
    {
        if (child.TryObserveCompletion(out var completion))
        {
            throw new InvalidOperationException(
                "Actual production Sidecar terminated before recovery converged. " +
                completion.Diagnostic);
        }
    }

    private static RiceWithoutIce.UnityResDB.Editor.UnityResDBServiceChildCompletion
        WaitForSidecarCompletion(EditorServiceChildProcess child, TimeSpan timeout)
    {
        var watch = Stopwatch.StartNew();
        while (watch.Elapsed < timeout)
        {
            if (child.TryObserveCompletion(out var completion))
            {
                return completion;
            }
            Thread.Sleep(25);
        }
        throw new TimeoutException(
            "Actual production Sidecar child did not exit within the bounded wait. pid=" +
            child.ProcessId);
    }

    private static void TerminateOwnedSidecar(EditorServiceChildProcess child)
    {
        if (!child.IsRunning)
        {
            _ = WaitForSidecarCompletion(child, TimeSpan.FromSeconds(5));
            return;
        }

        using var process = Process.GetProcessById(child.ProcessId);
        Require(process.StartTime.ToUniversalTime().Ticks == child.ProcessStartUtcTicks,
            "Owned Sidecar PID identity changed before bounded cleanup.");
        process.Kill(entireProcessTree: true);
        Require(process.WaitForExit(5000),
            "Owned production Sidecar child did not exit after bounded cleanup.");
        _ = WaitForSidecarCompletion(child, TimeSpan.FromSeconds(5));
    }

    private static ExternalProjectConfiguration CreatePriorConfiguration(
        string projectRoot,
        ExternalProjectConfiguration target)
    {
        var projectId = Guid.NewGuid().ToString("D");
        return new ExternalProjectConfiguration(
            ExternalControlProtocol.ConfigurationSchema,
            target.Excludes,
            ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow.AddMinutes(-5)),
            ExternalControlProtocol.ComputeBindingInstanceId(projectRoot, projectId),
            target.LimitsProfile,
            target.PackageVersion,
            projectId,
            target.Providers,
            target.Roots,
            target.UnityVersion,
            target.CaptureEnabled,
            target.InstanceRuleVersion,
            target.SettingsHash);
    }

    private static void InitializeFormalBinding(string projectRoot)
    {
        var projectId = Guid.NewGuid().ToString("D");
        var settingsBytes = EditorSettings.CreateAdoptionBytes(
            projectId,
            new[] { "Assets" },
            Array.Empty<string>());
        File.WriteAllBytes(
            Path.Combine(projectRoot, "ProjectSettings", "UnityResDBSettings.json"),
            settingsBytes);
        var settings = EditorSettings.Parse(projectRoot, settingsBytes);
        var configuration = EditorConfiguration.CreateFormal(
            settings.ProjectId,
            settings.InstanceId,
            settings.SettingsHash,
            settings.Roots,
            settings.Excludes,
            BindingFixture.UnityVersion,
            DateTime.UtcNow,
            captureEnabled: true);
        _ = new EditorTransition(new EditorControlPaths(projectRoot)).Commit(
            null,
            configuration);
    }

    private static void WritePriorBindingAndAck(
        ExternalControlStore store,
        ExternalProjectConfiguration prior)
    {
        Directory.CreateDirectory(store.Paths.BindingHistoryRoot);
        ExternalControlProtocol.WriteCanonical(
            store.Paths,
            Path.Combine(
                store.Paths.BindingHistoryRoot,
                prior.RecordSha256 + ".project.json"),
            prior,
            replace: false);
        var ack = new ExternalCommandAck(
            ExternalControlProtocol.AckSchema,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            Guid.NewGuid().ToString("D"),
            ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow.AddMinutes(-1)),
            prior.ConfigurationHash,
            "published",
            "",
            "",
            prior.InstanceId,
            prior.PackageVersion,
            prior.ProjectId);
        ExternalControlProtocol.WriteCanonical(
            store.Paths,
            store.Paths.GetAckPath(ExternalCommandSlot.Index),
            ack,
            replace: false);
    }

    private static void InitializeUsesAuthoritativeIdentityWithoutIndex(
        ProjectServicePaths parent)
    {
        var fixture = BindingFixture.Create(parent, "initialize");
        Require(fixture.EditorConfiguration.ProjectId == fixture.Settings.ProjectId &&
                fixture.EditorConfiguration.InstanceId == fixture.Settings.InstanceId &&
                fixture.EditorConfiguration.SettingsHash == fixture.Settings.SettingsHash &&
                fixture.ServiceConfiguration.ProjectId == fixture.Settings.ProjectId &&
                fixture.ServiceConfiguration.InstanceId == fixture.Settings.InstanceId &&
                fixture.ServiceConfiguration.ConfigurationHash ==
                    fixture.EditorConfiguration.ConfigurationHash,
            "Formal adoption did not use the authoritative settings identity.");
        Require(!Directory.Exists(fixture.ServiceStore.Paths.RequestsRoot) ||
                !Directory.EnumerateFileSystemEntries(
                    fixture.ServiceStore.Paths.RequestsRoot).Any(),
            "Formal adoption created an implicit index request.");
        var publisher = new Aggregator.ImmutableGenerationPublisher(
            fixture.ServicePaths.RunRoot,
            fixture.ServicePaths.PublicationRoot);
        Require(publisher.ObserveActiveControl() == null &&
                !Directory.Exists(fixture.ServicePaths.ManifestJobsRoot),
            "Formal adoption scanned or published an index baseline.");
    }

    private static void BindingIsIdempotentAcrossRestartAndCopy(
        ProjectServicePaths parent)
    {
        var fixture = BindingFixture.Create(parent, "idempotent");
        var before = File.ReadAllBytes(fixture.EditorPaths.ConfigurationPath);
        var reopenedSettings = EditorSettings.Load(fixture.Root);
        var reopened = new ExternalControlStore(
            ProjectServicePaths.Production(fixture.Root)).ReadFormalConfiguration();
        var after = File.ReadAllBytes(fixture.EditorPaths.ConfigurationPath);
        Require(before.SequenceEqual(after) &&
                reopenedSettings.ProjectId == fixture.Settings.ProjectId &&
                reopenedSettings.InstanceId == fixture.Settings.InstanceId &&
                reopened.ConfigurationHash == fixture.ServiceConfiguration.ConfigurationHash,
            "Restart admission rotated or rewrote a matching binding.");

        var copy = BindingFixture.Create(
            parent,
            "copy",
            projectId: fixture.Settings.ProjectId);
        Require(copy.Settings.ProjectId == fixture.Settings.ProjectId &&
                copy.Settings.SettingsHash == fixture.Settings.SettingsHash &&
                copy.Settings.InstanceId != fixture.Settings.InstanceId &&
                copy.Settings.InstanceId ==
                    EditorControlProtocol.ComputeBindingInstanceId(
                        copy.Root,
                        copy.Settings.ProjectId),
            "Directory-copy identity was not deterministic and isolated.");
    }

    private static void RecordDigestAndCompatibilityFingerprintAreDistinct(
        ProjectServicePaths parent)
    {
        var fixture = BindingFixture.Create(parent, "digests");
        var later = EditorConfiguration.CreateFormal(
            fixture.Settings.ProjectId,
            fixture.Settings.InstanceId,
            fixture.Settings.SettingsHash,
            fixture.Settings.Roots,
            fixture.Settings.Excludes,
            BindingFixture.UnityVersion,
            DateTime.UtcNow.AddMinutes(1),
            captureEnabled: true);
        var disabled = fixture.EditorConfiguration.WithCaptureEnabled(false);
        Require(fixture.EditorConfiguration.RecordSha256 !=
                    fixture.EditorConfiguration.ConfigurationHash &&
                later.ConfigurationHash == fixture.EditorConfiguration.ConfigurationHash &&
                later.RecordSha256 != fixture.EditorConfiguration.RecordSha256 &&
                disabled.ConfigurationHash == fixture.EditorConfiguration.ConfigurationHash &&
                disabled.RecordSha256 != fixture.EditorConfiguration.RecordSha256 &&
                Encoding.UTF8.GetString(
                    fixture.EditorConfiguration.ToCompatibilityProjectionBytes())
                    .Contains("resdb-index-configuration-v2", StringComparison.Ordinal),
            "Whole-record integrity and compatibility fingerprints were conflated.");
    }

    private static void EnablementInvalidatesAdmissionSnapshot(ProjectServicePaths parent)
    {
        var fixture = BindingFixture.Create(parent, "enablement");
        EditorFormalCapture.ClearForTests();
        var first = fixture.Capture("Assets/First.prefab");
        var originalHash = fixture.EditorConfiguration.ConfigurationHash;
        var currentBytes = File.ReadAllBytes(fixture.EditorPaths.ConfigurationPath);
        var disabled = fixture.EditorConfiguration.WithCaptureEnabled(false);
        _ = new EditorTransition(fixture.EditorPaths).Commit(currentBytes, disabled);
        var rejected = fixture.Capture("Assets/Disabled.prefab");
        var disabledBytes = File.ReadAllBytes(fixture.EditorPaths.ConfigurationPath);
        var enabled = disabled.WithCaptureEnabled(true);
        _ = new EditorTransition(fixture.EditorPaths).Commit(disabledBytes, enabled);
        var resumed = fixture.Capture("Assets/Resumed.prefab");
        Require(first.Outcome == CaptureOutcome.Recorded &&
                first.ObservationSequence == 1 &&
                rejected.Outcome == CaptureOutcome.NotEnabled &&
                rejected.Reason == "capture_disabled" &&
                resumed.Outcome == CaptureOutcome.Recorded &&
                resumed.ObservationSequence == 2 &&
                disabled.ConfigurationHash == originalHash &&
                enabled.ConfigurationHash == originalHash,
            "Capture admission cache ignored an actual-record enablement change.");
    }

    private static void ServiceReadinessAndRetryReuseOneOwner(ProjectServicePaths parent)
    {
        var attempt = new ReadinessAttempt();
        attempt.Admit(100d);
        Require(attempt.TryMarkLaunch() && !attempt.TryMarkLaunch() &&
                !attempt.IsExpired(129.999d) && attempt.IsExpired(130d),
            "Readiness did not enforce one launch and a 30-second monotonic deadline.");
        attempt.Reset();
        attempt.Admit(200d);
        Require(attempt.TryMarkLaunch() && !attempt.IsExpired(229.999d),
            "Explicit Retry did not create one fresh bounded attempt.");

        var fixture = BindingFixture.Create(
            parent,
            "readiness-owner",
            roots: new[] { "Assets/Missing" });
        var editorSessionId = Guid.NewGuid().ToString("D");
        fixture.WriteEditorSession("open", sequence: 0, sessionId: editorSessionId);
        using var cancellation = new CancellationTokenSource();
        var host = ProductionProjectServiceHost.RunAsync(fixture.Root, cancellation.Token);
        try
        {
            var first = WaitForStatusAsync(fixture.Identity, host).GetAwaiter().GetResult();
            var second = WaitForStatusAsync(fixture.Identity, host).GetAwaiter().GetResult();
            Require(!first.GetProperty("available").GetBoolean() &&
                    ReadManagerProcessId(first) == ReadManagerProcessId(second),
                "Readiness retry did not reuse the matching no-baseline Service owner.");
            Require(!host.IsCompleted &&
                    !Directory.Exists(Path.Combine(fixture.Root, "Assets", "Missing")) &&
                    !Directory.Exists(fixture.ServicePaths.ManifestJobsRoot),
                "No-baseline readiness ended its host, resolved source roots, or started a Worker.");

            var contentionRejected = false;
            var faultReportedPromptly = false;
            using var duplicateCancellation = new CancellationTokenSource(
                TimeSpan.FromSeconds(1));
            var duplicateHost = ProductionProjectServiceHost.RunAsync(
                fixture.Root,
                duplicateCancellation.Token);
            var diagnosticWatch = Stopwatch.StartNew();
            try
            {
                _ = WaitForStatusAsync(fixture.Identity, duplicateHost)
                    .GetAwaiter().GetResult();
            }
            catch (InvalidOperationException exception)
            {
                contentionRejected = exception.InnerException is
                    ProjectServiceContractException contract &&
                    contract.Code == "service_lease_unavailable";
                faultReportedPromptly = contentionRejected &&
                    exception.Message.Contains(
                        "faulted before Query Manager readiness",
                        StringComparison.Ordinal) &&
                    diagnosticWatch.Elapsed < TimeSpan.FromSeconds(1);
            }
            finally
            {
                duplicateCancellation.Cancel();
                if (!duplicateHost.IsCompleted)
                {
                    _ = WaitForHostExit(duplicateHost, "duplicate readiness owner cleanup");
                }
            }
            Require(contentionRejected && faultReportedPromptly,
                "A readiness retry admitted a duplicate owner or hid its prompt host fault.");

            fixture.WriteEditorSession("closing", sequence: 1, sessionId: editorSessionId);
            Require(WaitForHostExit(host, "explicit Editor close") == 0,
                "The readiness Service did not stop cleanly after Editor close.");
        }
        finally
        {
            if (!host.IsCompleted)
            {
                cancellation.Cancel();
                Require(WaitForHostExit(host, "readiness owner cleanup") == 0,
                    "The readiness Service did not stop cleanly.");
            }
        }

        var completionWatch = Stopwatch.StartNew();
        var completionReportedPromptly = false;
        try
        {
            _ = WaitForStatusAsync(fixture.Identity, host).GetAwaiter().GetResult();
        }
        catch (InvalidOperationException exception)
        {
            completionReportedPromptly = exception.Message.Contains(
                    "completed before Query Manager readiness with exit code 0",
                    StringComparison.Ordinal) &&
                completionWatch.Elapsed < TimeSpan.FromSeconds(1);
        }
        var releasedOwner = ProjectServiceLease.ReadOwner(
            fixture.ServiceStore.Paths.ServiceStateRoot);
        Require(completionReportedPromptly &&
                releasedOwner?.LeaseState == "stopped" &&
                IsUnavailable(fixture.Identity),
            "Editor close did not promptly expose host completion or release broker/lease.");
        Require(!Directory.Exists(fixture.ServicePaths.ManifestJobsRoot),
            "No-baseline readiness resolved source roots or started a Worker.");
    }

    private static void ReadinessFaultsPreserveAdoptionAndData(ProjectServicePaths parent)
    {
        var fixture = BindingFixture.Create(parent, "readiness-fault");
        var recorded = fixture.Capture("Assets/BeforeFault.prefab");
        Require(recorded.ObservationSequence == 1,
            "Readiness-fault fixture did not commit its durable observation.");
        var configurationBefore = File.ReadAllBytes(fixture.EditorPaths.ConfigurationPath);
        var observationPath = fixture.ObservationPath(1);
        var observationBefore = File.ReadAllBytes(observationPath);

        using var cancellation = new CancellationTokenSource();
        var host = ProductionProjectServiceHost.RunAsync(fixture.Root, cancellation.Token);
        try
        {
            var status = WaitForStatusAsync(fixture.Identity, host).GetAwaiter().GetResult();
            Require(!status.GetProperty("available").GetBoolean() && !host.IsCompleted,
                "Readiness fault setup did not retain a live no-baseline host.");
            var wrongIdentity = new QueryTransport.ExternalQueryWireIdentity(
                fixture.Identity.ProjectId,
                fixture.Identity.InstanceId,
                new string('0', 64));
            var rejected = false;
            using (var client = new QueryTransport.ExternalQueryPipeClient(
                wrongIdentity,
                1000))
            {
                try
                {
                    _ = client.CallAsync(
                            QueryTransport.ExternalQueryOperations.Status,
                            EmptyRequests(),
                            cancellationToken: CancellationToken.None)
                        .GetAwaiter().GetResult();
                }
                catch (QueryTransport.ExternalQueryRemoteException exception)
                {
                    rejected = exception.Code == ExternalQueryErrorCodes.InvalidArguments;
                }
            }
            Require(rejected,
                "A query-transport binding fault was not exposed to readiness.");
        }
        finally
        {
            cancellation.Cancel();
            Require(WaitForHostExit(host, "readiness cancellation") == 0,
                "Readiness cancellation did not stop the production host cleanly.");
        }

        var releasedOwner = ProjectServiceLease.ReadOwner(
            fixture.ServiceStore.Paths.ServiceStateRoot);
        Require(configurationBefore.SequenceEqual(
                    File.ReadAllBytes(fixture.EditorPaths.ConfigurationPath)) &&
                observationBefore.SequenceEqual(File.ReadAllBytes(observationPath)) &&
                EditorConfiguration.ParseCanonical(configurationBefore).CaptureEnabled == true &&
                releasedOwner?.LeaseState == "stopped" &&
                IsUnavailable(fixture.Identity) &&
                !Directory.Exists(fixture.ServicePaths.ManifestJobsRoot),
            "Readiness failure rolled back adoption, capture enablement, or queue data.");
    }

    private static void FormalCaptureHasFourOutcomesWithoutLegacyActivation(
        ProjectServicePaths parent)
    {
        EditorFormalCapture.ClearForTests();
        var absent = BindingFixture.Create(parent, "capture-absent", commit: false);
        var notEnabled = absent.Capture("Assets/Absent.prefab");
        var valid = BindingFixture.Create(parent, "capture-valid");
        var ignored = valid.Capture("Packages/outside.asset");
        var recorded = valid.Capture("Assets/Recorded.prefab");
        var corrupt = BindingFixture.Create(parent, "capture-corrupt");
        File.WriteAllText(
            corrupt.EditorPaths.ConfigurationPath,
            "{\"corrupt\":true}\n",
            new UTF8Encoding(false));
        var failed = corrupt.Capture("Assets/Failed.prefab");

        Require(notEnabled.Outcome == CaptureOutcome.NotEnabled &&
                notEnabled.Reason == "project_not_initialized" &&
                ignored.Outcome == CaptureOutcome.Ignored &&
                !ignored.ObservationSequence.HasValue &&
                recorded.Outcome == CaptureOutcome.Recorded &&
                recorded.ObservationSequence == 1 &&
                failed.Outcome == CaptureOutcome.Failed &&
                !failed.ObservationSequence.HasValue,
            "Formal capture did not preserve its four distinct outcomes.");
        foreach (var fixture in new[] { absent, valid, corrupt })
        {
            Require(!File.Exists(Path.Combine(
                    fixture.EditorPaths.ResDbRoot,
                    "control",
                    "producer-activation.json")),
                "Formal capture created or consumed the legacy activation marker.");
        }
    }

    private static void CaptureSurvivesPauseStopAndMissingBaseline(
        ProjectServicePaths parent)
    {
        var fixture = BindingFixture.Create(parent, "capture-policy");
        WriteServiceStatus(fixture, paused: true, serviceState: "idle", replace: false);
        var paused = fixture.Capture("Assets/WhilePaused.prefab");
        WriteServiceStatus(fixture, paused: false, serviceState: "stopped", replace: true);
        var stopped = fixture.Capture("Assets/WhileStopped.prefab");
        var publisher = new Aggregator.ImmutableGenerationPublisher(
            fixture.ServicePaths.RunRoot,
            fixture.ServicePaths.PublicationRoot);
        Require(paused.ObservationSequence == 1 &&
                stopped.ObservationSequence == 2 &&
                publisher.ObserveActiveControl() == null,
            "Pause, Stop, or a missing baseline discarded enabled observations.");
    }

    private static void InvalidBindingAndQueueFaultsFailClosed(ProjectServicePaths parent)
    {
        EditorFormalCapture.ClearForTests();
        var invalid = BindingFixture.Create(parent, "invalid-binding");
        var original = File.ReadAllBytes(invalid.EditorPaths.ConfigurationPath);
        Directory.CreateDirectory(invalid.EditorPaths.RequestsRoot);
        File.WriteAllText(
            Path.Combine(invalid.EditorPaths.RequestsRoot, "blocking.request"),
            "owned\n",
            new UTF8Encoding(false));
        var refused = false;
        try
        {
            _ = new EditorTransition(invalid.EditorPaths).Commit(
                original,
                invalid.EditorConfiguration.WithCaptureEnabled(false));
        }
        catch (InvalidOperationException)
        {
            refused = true;
        }
        Require(refused && original.SequenceEqual(
                    File.ReadAllBytes(invalid.EditorPaths.ConfigurationPath)),
            "In-flight control state did not fail the binding transition closed.");

        var queue = BindingFixture.Create(parent, "invalid-queue");
        var first = queue.Capture("Assets/One.prefab");
        File.WriteAllText(
            queue.QueueHeadPath,
            "{\"corrupt\":true}\n",
            new UTF8Encoding(false));
        var failed = queue.Capture("Assets/Two.prefab");
        Require(first.ObservationSequence == 1 &&
                failed.Outcome == CaptureOutcome.Failed &&
                !failed.ObservationSequence.HasValue &&
                Directory.EnumerateFiles(
                    Path.GetDirectoryName(queue.ObservationPath(1))!,
                    "*.json",
                    SearchOption.TopDirectoryOnly).Count() == 1,
            "Queue corruption was reported as disabled, ignored, or recorded.");
    }

    private static void ExplicitTransitionResetsDevelopmentQueueAndPreservesCommitBoundary(
        ProjectServicePaths parent)
    {
        TransitionRefusesActiveAndUnknownState(parent);
        TransitionPreservesStateBeforeDestructiveReset(parent);
        TransitionFaultsQuarantinePartialReset(parent);
        TransitionCommitsUsableProductionQueue(parent);
    }

    private static void IdentityTransitionRetiresOwnedAuxiliaryState(
        ProjectServicePaths parent)
    {
        var fixture = TransitionFixture.Create(parent, "transition-auxiliary");
        fixture.WriteSourceAuxiliaryState();
        var result = new EditorTransition(fixture.Binding.EditorPaths).Complete(
            fixture.SourceBytes,
            fixture.Binding.EditorConfiguration);
        Require(result.BindingCommitted && result.AuxiliaryStateChanged &&
                result.AuxiliaryStateComplete &&
                fixture.HasTargetBindingActive() &&
                fixture.HasExactSourceHistory() &&
                fixture.HasRetiredAuxiliaryState() &&
                fixture.PreservedNonResetState() &&
                fixture.HasNoImplicitWork(),
            "Identity adoption did not commit the target and retire owned auxiliary state coherently.");
    }

    private static void CommittedTargetCompletionPreservesTargetWorkAndPreferences(
        ProjectServicePaths parent)
    {
        var fixture = TransitionFixture.Create(parent, "transition-completion");
        fixture.WriteSourceAuxiliaryState();
        var failure = fixture.CommitWithFault(
            EditorTransitionPoint.BeforeAuxiliaryRetirement,
            "injected_before_auxiliary_retirement");
        Require(failure is InvalidOperationException &&
                failure.Message == "injected_before_auxiliary_retirement" &&
                fixture.HasTargetBindingActive(),
            "The committed-target fixture did not preserve its initiating failure.");

        var sequence = fixture.AppendTarget("Assets/TargetRecovery.prefab");
        var observationPath = fixture.Binding.ObservationPath(sequence);
        var observationBytes = File.ReadAllBytes(observationPath);
        var targetSettingsBytes = fixture.WriteTargetParallelDefaults();
        var store = new EditorControlStore(
            fixture.Binding.Root,
            fixture.Binding.EditorPaths.ResDbRoot);
        var result = store.InitializeDefaultWithOutcome(
            BindingFixture.UnityVersion,
            DateTime.UtcNow);
        Require(!result.BindingCommitted && result.AuxiliaryStateChanged &&
                result.AuxiliaryStateComplete &&
                File.ReadAllBytes(observationPath).SequenceEqual(observationBytes) &&
                File.ReadAllBytes(fixture.ParallelSettingsPath)
                    .SequenceEqual(targetSettingsBytes) &&
                fixture.HasRetiredAuxiliaryState() &&
                fixture.HasNoImplicitWork(),
            "Explicit committed-target completion reset target work or valid preferences.");
    }

    private static void MatchingInitializeIsIdempotentAndForeignAuxiliaryRefuses(
        ProjectServicePaths parent)
    {
        var healthy = BindingFixture.Create(parent, "matching-initialize");
        var store = new EditorControlStore(
            healthy.Root,
            healthy.EditorPaths.ResDbRoot);
        var configurationBytes = File.ReadAllBytes(healthy.EditorPaths.ConfigurationPath);
        var first = store.InitializeDefaultWithOutcome(
            BindingFixture.UnityVersion,
            DateTime.UtcNow);
        var second = store.InitializeDefaultWithOutcome(
            BindingFixture.UnityVersion,
            DateTime.UtcNow.AddSeconds(1));
        Require(!first.BindingCommitted && !first.AuxiliaryStateChanged &&
                !second.BindingCommitted && !second.AuxiliaryStateChanged &&
                File.ReadAllBytes(healthy.EditorPaths.ConfigurationPath)
                    .SequenceEqual(configurationBytes),
            "Healthy matching Initialize rewrote binding or auxiliary state.");

        var foreign = BindingFixture.Create(parent, "foreign-auxiliary");
        var parallelStore = new EditorParallelSettingsStore(
            foreign.Root,
            foreign.EditorPaths.ResDbRoot);
        Directory.CreateDirectory(Path.GetDirectoryName(parallelStore.SettingsPath)!);
        var foreignBytes = EditorParallelSettings.CreateDefault(
            Guid.NewGuid().ToString("D")).ToCanonicalBytes();
        File.WriteAllBytes(parallelStore.SettingsPath, foreignBytes);
        var foreignConfiguration = File.ReadAllBytes(
            foreign.EditorPaths.ConfigurationPath);
        var refused = ObserveFailure(
            () => new EditorControlStore(
                    foreign.Root,
                    foreign.EditorPaths.ResDbRoot)
                .InitializeDefaultWithOutcome(
                    BindingFixture.UnityVersion,
                    DateTime.UtcNow),
            "Foreign auxiliary completion");
        Require(refused is InvalidDataException &&
                refused.Message ==
                    "Parallel settings have unknown or foreign project ownership." &&
                File.ReadAllBytes(parallelStore.SettingsPath)
                    .SequenceEqual(foreignBytes) &&
                File.ReadAllBytes(foreign.EditorPaths.ConfigurationPath)
                    .SequenceEqual(foreignConfiguration),
            "Foreign auxiliary ownership was changed or admitted.");
    }

    private static void PostCommitAuxiliaryFailureRecoversWithoutSecondQueueReset(
        ProjectServicePaths parent)
    {
        var fixture = TransitionFixture.Create(parent, "transition-post-commit");
        fixture.WriteSourceAuxiliaryState();
        var failure = fixture.CommitWithFault(
            EditorTransitionPoint.AfterProfileActiveRetired,
            "injected_after_profile_active_retired");
        Require(failure is InvalidOperationException &&
                failure.Message == "injected_after_profile_active_retired" &&
                fixture.HasTargetBindingActive() &&
                !File.Exists(fixture.ProfileActivePath) &&
                File.Exists(fixture.Binding.EditorPaths.ProfileActivationAckPath) &&
                File.Exists(fixture.ProfileRetirementPath),
            "Post-commit auxiliary failure lost its initiating reason or binding fact.");
        var sequence = fixture.AppendTarget("Assets/AfterCommit.prefab");
        var observationPath = fixture.Binding.ObservationPath(sequence);
        var observationBytes = File.ReadAllBytes(observationPath);
        var targetSettingsBytes = fixture.WriteTargetParallelDefaults();
        var store = new EditorControlStore(
            fixture.Binding.Root,
            fixture.Binding.EditorPaths.ResDbRoot);
        var completion = store.InitializeDefaultWithOutcome(
            BindingFixture.UnityVersion,
            DateTime.UtcNow);
        var repeated = store.InitializeDefaultWithOutcome(
            BindingFixture.UnityVersion,
            DateTime.UtcNow.AddSeconds(1));
        Require(!completion.BindingCommitted && completion.AuxiliaryStateChanged &&
                !repeated.BindingCommitted && !repeated.AuxiliaryStateChanged &&
                File.ReadAllBytes(observationPath).SequenceEqual(observationBytes) &&
                File.ReadAllBytes(fixture.ParallelSettingsPath)
                    .SequenceEqual(targetSettingsBytes) &&
                fixture.HasRetiredAuxiliaryState(),
            "Post-commit completion repeated destructive queue work or was not idempotent.");

        var activeOnly = TransitionFixture.Create(
            parent,
            "transition-active-without-intent");
        activeOnly.WriteSourceAuxiliaryState();
        var activeBytes = File.ReadAllBytes(activeOnly.ProfileActivePath);
        File.Delete(activeOnly.Binding.EditorPaths.ProfileActivationAckPath);
        var activeOnlyFailure = ObserveFailure(
            () => activeOnly.Commit(),
            "Unattributed active-profile residual");
        Require(activeOnlyFailure is InvalidDataException &&
                activeOnlyFailure.Message ==
                    "The active Build Profile has no attributable activation acknowledgement." &&
                activeOnly.HasSourceBindingActive() &&
                File.ReadAllBytes(activeOnly.ProfileActivePath)
                    .SequenceEqual(activeBytes) &&
                !File.Exists(activeOnly.ProfileRetirementPath),
            "An active-only profile residual without an owned intent was retired.");

        var ackOnly = TransitionFixture.Create(
            parent,
            "transition-ack-without-intent");
        ackOnly.WriteSourceAuxiliaryState();
        var ackBytes = File.ReadAllBytes(
            ackOnly.Binding.EditorPaths.ProfileActivationAckPath);
        File.Delete(ackOnly.ProfileActivePath);
        var ackOnlyFailure = ObserveFailure(
            () => ackOnly.Commit(),
            "Unattributed profile-ack residual");
        Require(ackOnlyFailure is InvalidDataException &&
                ackOnlyFailure.Message ==
                    "The active Build Profile and activation acknowledgement are inconsistent." &&
                ackOnly.HasSourceBindingActive() &&
                File.ReadAllBytes(
                    ackOnly.Binding.EditorPaths.ProfileActivationAckPath)
                    .SequenceEqual(ackBytes) &&
                !File.Exists(ackOnly.ProfileRetirementPath),
            "An acknowledgement-only profile residual without an owned intent was retired.");
    }

    private static void TransitionRefusesActiveAndUnknownState(ProjectServicePaths parent)
    {
        var queueLocked = TransitionFixture.Create(parent, "transition-queue-lock");
        var queueSnapshot = queueLocked.CaptureResetState();
        Exception queueLockFailure;
        using (queueLocked.OpenQueueLock())
        {
            queueLockFailure = ObserveFailure(
                () => queueLocked.Commit(),
                "Queue-lock transition");
        }
        Require(queueLockFailure is InvalidOperationException &&
                queueLockFailure.Message ==
                    "An import queue reader or writer is active; development reset refused." &&
                queueLocked.MatchesResetState(queueSnapshot),
            "An active queue owner did not refuse the reset before changing state.");

        var applicationLocked = TransitionFixture.Create(
            parent, "transition-application-lock");
        var applicationSnapshot = applicationLocked.CaptureResetState();
        Exception applicationLockFailure;
        using (applicationLocked.OpenApplicationLock())
        {
            applicationLockFailure = ObserveFailure(
                () => applicationLocked.Commit(),
                "Application-lock transition");
        }
        Require(applicationLockFailure is InvalidOperationException &&
                applicationLockFailure.Message ==
                    "An incremental application writer is active; binding transition is not quiescent." &&
                applicationLocked.MatchesResetState(applicationSnapshot),
            "An active application owner did not refuse the reset before changing state.");

        var unknownQueue = TransitionFixture.Create(parent, "transition-unknown-queue");
        var unknownQueueBytes = Encoding.UTF8.GetBytes("foreign queue state\n");
        var unknownQueuePath = Path.Combine(unknownQueue.QueueRoot, "foreign.bin");
        File.WriteAllBytes(unknownQueuePath, unknownQueueBytes);
        var unknownQueueSnapshot = unknownQueue.CaptureResetState();
        var unknownQueueFailure = ObserveFailure(
            () => unknownQueue.Commit(),
            "Unknown-queue transition");
        Require(unknownQueueFailure is InvalidDataException &&
                unknownQueueFailure.Message ==
                    "The v2 import queue contains unknown reset state." &&
                unknownQueue.MatchesResetState(unknownQueueSnapshot) &&
                File.ReadAllBytes(unknownQueuePath).SequenceEqual(unknownQueueBytes),
            "Unknown queue ownership was changed or accepted by the reset.");

        var unknownObservation = TransitionFixture.Create(
            parent, "transition-unknown-observation");
        var unknownObservationBytes = Encoding.UTF8.GetBytes(
            "foreign observation state\n");
        var unknownObservationPath = Path.Combine(
            unknownObservation.QueueRoot,
            "observations",
            "foreign.json");
        File.WriteAllBytes(unknownObservationPath, unknownObservationBytes);
        var unknownObservationFailure = ObserveFailure(
            () => unknownObservation.Commit(),
            "Unknown-observation transition");
        Require(unknownObservationFailure is InvalidDataException &&
                unknownObservationFailure.Message ==
                    "The v2 import queue has an uncommitted observation.",
            "Unknown observation ownership was admitted or reported the wrong initiating error.");
        Require(unknownObservation.HasSourceBindingActive() &&
                File.ReadAllBytes(unknownObservationPath)
                    .SequenceEqual(unknownObservationBytes) &&
                unknownObservation.HasApplicationEvidence() &&
                unknownObservation.PreservedNonResetState(),
            "Unknown observation refusal changed protected transition state.");

        var unknownApplication = TransitionFixture.Create(
            parent, "transition-unknown-application");
        var unknownApplicationBytes = Encoding.UTF8.GetBytes("foreign application state\n");
        var unknownApplicationPath = Path.Combine(
            unknownApplication.ApplicationRoot, "foreign.bin");
        File.WriteAllBytes(unknownApplicationPath, unknownApplicationBytes);
        var unknownApplicationSnapshot = unknownApplication.CaptureResetState();
        var unknownApplicationFailure = ObserveFailure(
            () => unknownApplication.Commit(),
            "Unknown-application transition");
        Require(unknownApplicationFailure is InvalidDataException &&
                unknownApplicationFailure.Message ==
                    "The incremental application root contains unknown reset state." &&
                unknownApplication.MatchesResetState(unknownApplicationSnapshot) &&
                File.ReadAllBytes(unknownApplicationPath)
                    .SequenceEqual(unknownApplicationBytes),
            "Unknown application ownership was changed or accepted by the reset.");

        var wrongQueueType = TransitionFixture.Create(
            parent, "transition-wrong-queue-type");
        File.Delete(wrongQueueType.FencePath);
        Directory.Delete(wrongQueueType.FencesRoot, recursive: false);
        var wrongQueueTypeBytes = Encoding.UTF8.GetBytes("not a fence directory\n");
        File.WriteAllBytes(wrongQueueType.FencesRoot, wrongQueueTypeBytes);
        var wrongQueueTypeFailure = ObserveFailure(
            () => wrongQueueType.Commit(),
            "Wrong queue-layout transition");
        Require(wrongQueueTypeFailure is InvalidDataException &&
                wrongQueueTypeFailure.Message ==
                    "The v2 import queue reset layout has an unexpected entry type." &&
                wrongQueueType.HasSourceBindingActive() &&
                File.ReadAllBytes(wrongQueueType.FencesRoot)
                    .SequenceEqual(wrongQueueTypeBytes) &&
                wrongQueueType.HasApplicationEvidence() &&
                wrongQueueType.PreservedNonResetState(),
            "A known queue name with an unknown entry type was reset or accepted.");

        var wrongApplicationType = TransitionFixture.Create(
            parent, "transition-wrong-application-type");
        File.Delete(wrongApplicationType.ApplicationOutcomePath);
        Directory.Delete(wrongApplicationType.ApplicationOutcomesRoot, recursive: false);
        var wrongApplicationTypeBytes = Encoding.UTF8.GetBytes(
            "not an outcome directory\n");
        File.WriteAllBytes(
            wrongApplicationType.ApplicationOutcomesRoot,
            wrongApplicationTypeBytes);
        var wrongApplicationTypeFailure = ObserveFailure(
            () => wrongApplicationType.Commit(),
            "Wrong application-layout transition");
        Require(wrongApplicationTypeFailure is InvalidDataException &&
                wrongApplicationTypeFailure.Message ==
                    "The incremental application reset layout has an unexpected entry type." &&
                wrongApplicationType.HasSourceBindingActive() &&
                File.ReadAllBytes(wrongApplicationType.ApplicationOutcomesRoot)
                    .SequenceEqual(wrongApplicationTypeBytes) &&
                File.Exists(wrongApplicationType.ApplicationIntentPath) &&
                wrongApplicationType.PreservedNonResetState(),
            "A known application name with an unknown entry type was reset or accepted.");
    }

    private static void TransitionPreservesStateBeforeDestructiveReset(
        ProjectServicePaths parent)
    {
        var fixture = TransitionFixture.Create(parent, "transition-before-reset");
        var snapshot = fixture.CaptureResetState();
        var failure = fixture.CommitWithFault(
            EditorTransitionPoint.BeforeDestructiveReset,
            "injected_before_destructive_reset");
        Require(failure is InvalidOperationException &&
                failure.Message == "injected_before_destructive_reset" &&
                fixture.MatchesResetState(snapshot) &&
                fixture.HasNoSourceHistory() &&
                fixture.PreservedNonResetState(),
            "A pre-destructive transition failure changed owned state.");
    }

    private static void TransitionFaultsQuarantinePartialReset(ProjectServicePaths parent)
    {
        var afterQueue = TransitionFixture.Create(parent, "transition-after-queue");
        var afterQueueFailure = afterQueue.CommitWithFault(
            EditorTransitionPoint.AfterQueueReset,
            "injected_after_queue_reset");
        Require(afterQueueFailure is InvalidOperationException &&
                afterQueueFailure.Message == "injected_after_queue_reset" &&
                afterQueue.HasSourceBindingActive() &&
                afterQueue.HasPreparedTargetQueue() &&
                afterQueue.HasApplicationEvidence() &&
                afterQueue.HasExactSourceHistory() &&
                afterQueue.PreservedNonResetState(),
            "A queue-reset fault lost its initiating error or exposed a false commit.");

        foreach (var point in new[]
        {
            EditorTransitionPoint.AfterResetPrepared,
            EditorTransitionPoint.BeforeActiveCommit
        })
        {
            var fixture = TransitionFixture.Create(
                parent, "transition-commit-fault-" + point.ToString().ToLowerInvariant());
            var message = "injected_" + point.ToString().ToLowerInvariant();
            var failure = fixture.CommitWithFault(point, message);
            var targetWriterFailure = ObserveFailure(
                () => fixture.AppendTarget("Assets/TargetDuringFault.prefab"),
                "Target writer during commit fault");
            var sourceWriterFailure = ObserveFailure(
                () => fixture.AppendSource("Assets/SourceDuringFault.prefab"),
                "Source writer during commit fault");
            Require(failure is InvalidOperationException && failure.Message == message &&
                    fixture.HasSourceBindingActive() &&
                    fixture.HasPreparedTargetQueue() &&
                    !fixture.HasApplicationEvidence() &&
                    targetWriterFailure is InvalidDataException &&
                    sourceWriterFailure is InvalidDataException &&
                    fixture.HasExactSourceHistory() &&
                    fixture.PreservedNonResetState(),
                "A prepared reset fault was consumed as current or changed preserved state.");
        }
    }

    private static void TransitionCommitsUsableProductionQueue(ProjectServicePaths parent)
    {
        var fixture = TransitionFixture.Create(parent, "transition-success");
        var postCommitFailure = fixture.CommitWithFault(
            EditorTransitionPoint.AfterActiveCommit,
            "injected_readiness_failure");
        Require(postCommitFailure is InvalidOperationException &&
                postCommitFailure.Message == "injected_readiness_failure" &&
                fixture.HasTargetBindingActive() &&
                fixture.HasNoQueueHead() &&
                !fixture.HasApplicationEvidence() &&
                fixture.HasExactSourceHistory() &&
                fixture.PreservedNonResetState(),
            "A post-commit readiness failure rolled back adoption or retained old progress.");

        var targetConfiguration = fixture.Binding.ServiceStore.ReadFormalConfiguration();
        var targetQueue = new FullRebuildImportQueueV2(
            fixture.Binding.ServicePaths, targetConfiguration);
        var missingHeadState = targetQueue.ObserveUpdateState();
        var missingHeadFailure = ObserveFailure(
            () => { _ = targetQueue.ReadPending(); },
            "Missing-head Service read");
        var publisher = new Aggregator.ImmutableGenerationPublisher(
            fixture.Binding.ServicePaths.RunRoot,
            fixture.Binding.ServicePaths.PublicationRoot);
        var targetSink = new ProductionImportQueueIncrementalSinkV2(
            fixture.Binding.ServicePaths,
            targetConfiguration,
            publisher);
        var baselineFailure = ObserveFailure(
            () => targetQueue.DrainAfterPublicationAsync(
                    publisher, targetSink, CancellationToken.None)
                .GetAwaiter().GetResult(),
            "Missing-baseline queue drain");
        Require(missingHeadState.Value == ImportQueueUpdateStateV2.Unavailable &&
                missingHeadState.ObservedWatermark == null &&
                missingHeadState.AppliedWatermark == null &&
                missingHeadFailure is ProjectServiceContractException &&
                missingHeadFailure.Message == "The v2 import queue head is unavailable." &&
                baselineFailure is ProjectServiceContractException &&
                baselineFailure.Message ==
                    "A v2 baseline must be durable before queue drain.",
            "Reset completion reported caught-up state without a head or baseline.");

        var staleWriterFailure = ObserveFailure(
            () => fixture.AppendSource("Assets/StaleWriter.prefab"),
            "Stale source writer");
        var staleReader = new FullRebuildImportQueueV2(
            fixture.Binding.ServicePaths,
            fixture.SourceServiceConfiguration);
        var staleReaderFailure = ObserveFailure(
            () => { _ = staleReader.ReadPending(); },
            "Stale Service reader");
        var staleSink = new ProductionImportQueueIncrementalSinkV2(
            fixture.Binding.ServicePaths,
            fixture.SourceServiceConfiguration,
            publisher);
        var staleSinkFailure = ObserveFailure(
            () => staleSink.AcceptAsync(
                    fixture.SourceObservation,
                    fixture.SourceObservationSha256,
                    fixture.ParentGeneration,
                    CancellationToken.None)
                .GetAwaiter().GetResult(),
            "Stale application writer");
        Require(staleWriterFailure is InvalidDataException &&
                staleReaderFailure is ProjectServiceContractException &&
                staleSinkFailure is ProjectServiceContractException contract &&
                contract.Code == "incremental_binding_changed" &&
                fixture.HasNoQueueHead() &&
                !fixture.HasApplicationEvidence(),
            "A stale producer or consumer recreated old binding progress.");

        EditorFormalCapture.ClearForTests();
        var first = fixture.Binding.Capture("Assets/AfterTransition.prefab");
        var firstPending = targetQueue.ReadPending();
        Require(first.Outcome == CaptureOutcome.Recorded &&
                first.ObservationSequence == 1 &&
                firstPending.Count == 1 &&
                firstPending[0].Observation.Sequence == 1 &&
                firstPending[0].Observation.ProjectId == targetConfiguration.ProjectId &&
                firstPending[0].Observation.InstanceId == targetConfiguration.InstanceId &&
                firstPending[0].Observation.ConfigHash ==
                    targetConfiguration.ConfigurationHash &&
                firstPending[0].Observation.Imported
                    .SequenceEqual(new[] { "Assets/AfterTransition.prefab" }) &&
                fixture.QueueProgressDirectoriesContainNoFiles() &&
                !fixture.HasApplicationEvidence(),
            "Production capture/read did not restart at target-owned sequence one.");

        var enabledBytes = File.ReadAllBytes(
            fixture.Binding.EditorPaths.ConfigurationPath);
        var disabled = fixture.Binding.EditorConfiguration.WithCaptureEnabled(false);
        _ = new EditorTransition(fixture.Binding.EditorPaths).Commit(enabledBytes, disabled);
        var disabledCapture = fixture.Binding.Capture("Assets/WhileDisabled.prefab");
        var disabledBytes = File.ReadAllBytes(
            fixture.Binding.EditorPaths.ConfigurationPath);
        var reenabled = disabled.WithCaptureEnabled(true);
        _ = new EditorTransition(fixture.Binding.EditorPaths).Commit(disabledBytes, reenabled);
        var second = fixture.Binding.Capture("Assets/AfterReenable.prefab");
        var retained = targetQueue.ReadPending();
        Require(disabledCapture.Outcome == CaptureOutcome.NotEnabled &&
                disabledCapture.Reason == "capture_disabled" &&
                second.Outcome == CaptureOutcome.Recorded &&
                second.ObservationSequence == 2 &&
                retained.Select(value => value.Observation.Sequence)
                    .SequenceEqual(new long[] { 1, 2 }) &&
                fixture.HasExactSourceHistory() &&
                fixture.PreservedNonResetState() &&
                fixture.HasNoImplicitWork(),
            "Matching enablement changed queue progress, preserved state, or started indexing.");

        var staleTransitionFailure = ObserveFailure(
            () => new EditorTransition(fixture.Binding.EditorPaths).Commit(
                fixture.SourceBytes,
                fixture.Binding.EditorConfiguration.WithCaptureEnabled(false)),
            "Stale source transition");
        Require(staleTransitionFailure is InvalidOperationException &&
                staleTransitionFailure.Message ==
                    "The active project binding changed before transition admission." &&
                targetQueue.ReadPending().Select(value => value.Observation.Sequence)
                    .SequenceEqual(new long[] { 1, 2 }),
            "A stale transition replaced the target binding or reset retained progress.");
    }

    private static Exception ObserveFailure(Action action, string description)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            return exception;
        }
        throw new InvalidOperationException(description + " unexpectedly succeeded.");
    }

    private static string BoundDiagnostic(string value)
    {
        var normalized = value.Replace('\r', ' ').Replace('\n', ' ');
        return normalized.Length <= 512 ? normalized : normalized[..512];
    }

    private static void SameCopyClientsShareTheProductionQueryManager(
        ProjectServicePaths parent)
    {
        var fixture = BindingFixture.Create(parent, "same-copy-clients");
        var freshness = new FixedExternalQueryFreshnessSource(
            ExternalQueryFreshness.Offline());
        using var manager = new ExternalProjectQueryManager(
            fixture.Identity,
            fixture.ServicePaths.RunRoot,
            fixture.ServicePaths.PublicationRoot,
            freshness);
        using var broker = new ExternalQueryPipeBroker(
            fixture.Identity,
            manager,
            listenerCount: 4);
        var tasks = Enumerable.Range(0, 4)
            .Select(_ => WaitForStatusAsync(fixture.Identity))
            .ToArray();
        Task.WaitAll(tasks);
        var processIds = tasks.Select(task => ReadManagerProcessId(task.Result))
            .Distinct().ToArray();
        Require(processIds.Length == 1 && processIds[0] == Environment.ProcessId &&
                manager.CaptureMetrics().AdmittedCalls >= 4,
            "Same-copy clients did not share one production Query Manager.");
    }

    private static void DifferentCopyAndOldBindingRequestsDoNotCrossRoute(
        ProjectServicePaths parent)
    {
        var fixture = BindingFixture.Create(parent, "route-source");
        var copy = BindingFixture.Create(
            parent,
            "route-copy",
            projectId: fixture.Settings.ProjectId);
        var freshness = new FixedExternalQueryFreshnessSource(
            ExternalQueryFreshness.Offline());
        using var manager = new ExternalProjectQueryManager(
            fixture.Identity,
            fixture.ServicePaths.RunRoot,
            fixture.ServicePaths.PublicationRoot,
            freshness);
        using var broker = new ExternalQueryPipeBroker(
            fixture.Identity,
            manager,
            listenerCount: 2);
        var admitted = WaitForStatusAsync(fixture.Identity).GetAwaiter().GetResult();
        var oldInstance = ExternalControlProtocol.ComputeInstanceId(
            fixture.Root,
            fixture.Settings.ProjectId);
        var oldIdentity = new QueryTransport.ExternalQueryWireIdentity(
            fixture.Settings.ProjectId,
            oldInstance,
            new string('1', 64));
        Require(!admitted.GetProperty("available").GetBoolean() &&
                copy.Identity.InstanceId != fixture.Identity.InstanceId &&
                oldInstance != fixture.Identity.InstanceId &&
                QueryTransport.ExternalQueryWireProtocol.GetPipeName(copy.Identity.InstanceId) !=
                    QueryTransport.ExternalQueryWireProtocol.GetPipeName(
                        fixture.Identity.InstanceId) &&
                QueryTransport.ExternalQueryWireProtocol.GetPipeName(oldIdentity.InstanceId) !=
                    QueryTransport.ExternalQueryWireProtocol.GetPipeName(
                        fixture.Identity.InstanceId) &&
                IsUnavailable(copy.Identity) && IsUnavailable(oldIdentity),
            "A copied checkout or legacy binding crossed into the active query route.");
    }

    private static void WriteServiceStatus(
        BindingFixture fixture,
        bool paused,
        string serviceState,
        bool replace)
    {
        var configuration = fixture.ServiceConfiguration;
        var status = new ExternalServiceStatus(
            "",
            0,
            configuration.ConfigurationHash,
            0,
            0,
            false,
            0,
            0,
            false,
            configuration.InstanceId,
            "",
            configuration.PackageVersion,
            paused,
            0,
            configuration.ProjectId,
            serviceState,
            ExternalControlProtocol.StatusSchema,
            0,
            ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow),
            "none",
            0);
        status.Validate(configuration);
        ExternalControlProtocol.WriteCanonical(
            fixture.ServiceStore.Paths,
            fixture.ServiceStore.Paths.ServiceStatusPath,
            status,
            replace);
    }

    private static async Task<JsonElement> WaitForStatusAsync(
        QueryTransport.ExternalQueryWireIdentity identity,
        Task<int>? host = null)
    {
        var watch = Stopwatch.StartNew();
        Exception? last = null;
        using var client = new QueryTransport.ExternalQueryPipeClient(identity, 150);
        while (watch.Elapsed < TimeSpan.FromSeconds(5))
        {
            ThrowIfHostTerminated(host);
            try
            {
                return await client.CallAsync(
                    QueryTransport.ExternalQueryOperations.Status,
                    EmptyRequests(),
                    cancellationToken: CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception exception) when (
                exception is IOException or TimeoutException)
            {
                last = exception;
                ThrowIfHostTerminated(host);
                await Task.Delay(25).ConfigureAwait(false);
            }
        }
        ThrowIfHostTerminated(host);
        throw new TimeoutException(
            "The production Query Manager did not become reachable.",
            last);
    }

    private static void ThrowIfHostTerminated(Task<int>? host)
    {
        if (host == null || !host.IsCompleted)
        {
            return;
        }
        if (host.IsFaulted)
        {
            var reason = host.Exception?.GetBaseException() ??
                new InvalidOperationException("The production host fault had no reason.");
            throw new InvalidOperationException(
                "The production host faulted before Query Manager readiness: " +
                reason.GetType().Name + ": " + reason.Message,
                reason);
        }
        if (host.IsCanceled)
        {
            throw new InvalidOperationException(
                "The production host was cancelled before Query Manager readiness.");
        }

        var exitCode = host.GetAwaiter().GetResult();
        throw new InvalidOperationException(
            "The production host completed before Query Manager readiness with exit code " +
            exitCode + ".");
    }

    private static int WaitForHostExit(Task<int> host, string boundary)
    {
        var completed = Task.WhenAny(host, Task.Delay(TimeSpan.FromSeconds(3)))
            .GetAwaiter().GetResult();
        if (!ReferenceEquals(completed, host))
        {
            throw new TimeoutException(
                "The production host did not exit after " + boundary + ".");
        }
        return host.GetAwaiter().GetResult();
    }

    private static bool IsUnavailable(QueryTransport.ExternalQueryWireIdentity identity)
    {
        using var client = new QueryTransport.ExternalQueryPipeClient(identity, 100);
        try
        {
            _ = client.CallAsync(
                    QueryTransport.ExternalQueryOperations.Status,
                    EmptyRequests(),
                    cancellationToken: CancellationToken.None)
                .GetAwaiter().GetResult();
            return false;
        }
        catch (Exception exception) when (
            exception is IOException or TimeoutException)
        {
            return true;
        }
    }

    private static JsonElement EmptyRequests() =>
        QueryTransport.ExternalQueryWireProtocol.SerializeToElement(Array.Empty<object>());

    private static int ReadManagerProcessId(JsonElement status) =>
        status.GetProperty("query_manager").GetProperty("process_id").GetInt32();

    private static ContractFixtureResult RunOne(string name, Action action)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            action();
            watch.Stop();
            return new ContractFixtureResult(
                name,
                true,
                ToMicroseconds(watch.ElapsedTicks),
                null);
        }
        catch (Exception exception)
        {
            watch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(watch.ElapsedTicks),
                exception.GetType().Name + ": " + exception.Message);
        }
    }

    private static long ToMicroseconds(long ticks) => checked(
        ticks * 1_000_000L / Stopwatch.Frequency);

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static byte[] SerializeTransitionEvidence<T>(T value)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(value, TransitionEvidenceOptions);
        var bytes = new byte[json.Length + 1];
        json.CopyTo(bytes, 0);
        bytes[^1] = (byte)'\n';
        return bytes;
    }

    private static T DeserializeTransitionEvidence<T>(byte[] bytes)
    {
        if (bytes.Length < 2 || bytes[^1] != (byte)'\n')
        {
            throw new InvalidDataException(
                "Transition fixture evidence lacks its canonical terminator.");
        }
        var value = JsonSerializer.Deserialize<T>(
            bytes.AsSpan(0, bytes.Length - 1),
            TransitionEvidenceOptions);
        if (value == null)
        {
            throw new InvalidDataException("Transition fixture evidence is malformed.");
        }
        return value;
    }

    private static string HashTransitionEvidence(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static void WriteNewTransitionEvidence<T>(string path, T value)
    {
        var directory = Path.GetDirectoryName(path) ??
            throw new InvalidDataException("Transition fixture evidence has no parent.");
        Directory.CreateDirectory(directory);
        using var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            4096,
            FileOptions.WriteThrough);
        var bytes = SerializeTransitionEvidence(value);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private sealed class TransitionFixture
    {
        private readonly byte[] settingsBytes;
        private readonly byte[] publicationSentinelBytes;
        private readonly byte[] workerSentinelBytes;

        private TransitionFixture(
            BindingFixture binding,
            EditorConfiguration source,
            byte[] sourceBytes,
            ExternalProjectConfiguration sourceServiceConfiguration,
            EditorImportQueue sourceQueue,
            ImportObservationV2 sourceObservation,
            string sourceObservationSha256,
            string parentGeneration,
            string successorGeneration,
            string queueRoot,
            string headPath,
            string observationPath,
            string fencePath,
            string acknowledgementPath,
            string applicationRoot,
            string applicationIntentPath,
            string applicationOutcomePath,
            string historyPath,
            string settingsPath,
            byte[] settingsBytes,
            string publicationSentinelPath,
            byte[] publicationSentinelBytes,
            string workerSentinelPath,
            byte[] workerSentinelBytes)
        {
            Binding = binding;
            Source = source;
            SourceBytes = sourceBytes;
            SourceServiceConfiguration = sourceServiceConfiguration;
            SourceQueue = sourceQueue;
            SourceObservation = sourceObservation;
            SourceObservationSha256 = sourceObservationSha256;
            ParentGeneration = parentGeneration;
            SuccessorGeneration = successorGeneration;
            QueueRoot = queueRoot;
            HeadPath = headPath;
            ObservationPath = observationPath;
            FencePath = fencePath;
            AcknowledgementPath = acknowledgementPath;
            ApplicationRoot = applicationRoot;
            ApplicationIntentPath = applicationIntentPath;
            ApplicationOutcomePath = applicationOutcomePath;
            HistoryPath = historyPath;
            SettingsPath = settingsPath;
            this.settingsBytes = settingsBytes;
            PublicationSentinelPath = publicationSentinelPath;
            this.publicationSentinelBytes = publicationSentinelBytes;
            WorkerSentinelPath = workerSentinelPath;
            this.workerSentinelBytes = workerSentinelBytes;
        }

        public BindingFixture Binding { get; }
        public EditorConfiguration Source { get; }
        public byte[] SourceBytes { get; }
        public ExternalProjectConfiguration SourceServiceConfiguration { get; }
        public EditorImportQueue SourceQueue { get; }
        public ImportObservationV2 SourceObservation { get; }
        public string SourceObservationSha256 { get; }
        public string ParentGeneration { get; }
        public string SuccessorGeneration { get; }
        public string QueueRoot { get; }
        public string HeadPath { get; }
        public string ObservationPath { get; }
        public string FencePath { get; }
        public string AcknowledgementPath { get; }
        public string ApplicationRoot { get; }
        public string ApplicationIntentPath { get; }
        public string ApplicationOutcomePath { get; }
        public string HistoryPath { get; }
        public string SettingsPath { get; }
        public string PublicationSentinelPath { get; }
        public string WorkerSentinelPath { get; }

        public string QueueLockPath => Path.Combine(QueueRoot, "queue.lock");
        public string ApplicationLockPath => Path.Combine(
            ApplicationRoot, "incremental.lock");
        public string FencesRoot => Path.Combine(QueueRoot, "fences");
        public string AcknowledgementsRoot => Path.Combine(
            QueueRoot, "acknowledgements");
        public string ApplicationIntentsRoot => Path.Combine(
            ApplicationRoot, "intents");
        public string ApplicationOutcomesRoot => Path.Combine(
            ApplicationRoot, "outcomes");
        public string ParallelSettingsPath => new EditorParallelSettingsStore(
            Binding.Root,
            Binding.EditorPaths.ResDbRoot).SettingsPath;
        public string ProfileActivePath => new EditorProfileStore(
            Binding.Root,
            Binding.EditorPaths.ResDbRoot).ActivePath;
        public string ProfileRetirementPath => Path.Combine(
            Binding.EditorPaths.ControlRoot,
            "profile-retirement.json");
        public string ServiceOwnerPath => Path.Combine(
            Binding.EditorPaths.ResDbRoot,
            "service",
            "external-v1",
            "service-owner.json");

        public void WriteSourceAuxiliaryState()
        {
            var parallelBytes = EditorParallelSettings.CreateDefault(
                Source.ProjectId).ToCanonicalBytes();
            WriteNewFixtureFile(ParallelSettingsPath, parallelBytes);

            var profile = EditorProfileRegistry.Profiles[1].CreateIdentity(7);
            WriteNewFixtureFile(
                ProfileActivePath,
                new EditorProfileActiveBinding(profile).ToCanonicalBytes());
            var ack = new EditorProfileAck(
                profile,
                Guid.NewGuid().ToString("D"),
                RiceWithoutIce.UnityResDB.Editor.UnityResDBProtocol.FormatCreatedUtc(
                    DateTime.UtcNow),
                Source.ConfigurationHash,
                "activated",
                string.Empty,
                string.Empty,
                Source.InstanceId,
                Source.PackageVersion,
                Source.ProjectId,
                profile.Target);
            WriteNewFixtureFile(
                Binding.EditorPaths.ProfileActivationAckPath,
                ack.ToCanonicalBytes());

            var status = new EditorServiceStatus(
                Source.ProjectId,
                Source.InstanceId,
                Source.ConfigurationHash,
                Source.PackageVersion,
                "stopped",
                "none",
                string.Empty,
                false,
                false,
                false,
                0, 0, 0, 0, 0, 0, 0, 0,
                string.Empty,
                RiceWithoutIce.UnityResDB.Editor.UnityResDBProtocol.FormatCreatedUtc(
                    DateTime.UtcNow));
            WriteNewFixtureFile(
                Binding.EditorPaths.ServiceStatusPath,
                status.ToCanonicalBytes());
            var session = new EditorSession(
                Source.ConfigurationHash,
                1,
                1,
                Source.InstanceId,
                Source.PackageVersion,
                Source.ProjectId,
                1,
                Guid.NewGuid().ToString("D"),
                "closing",
                RiceWithoutIce.UnityResDB.Editor.UnityResDBProtocol.FormatCreatedUtc(
                    DateTime.UtcNow));
            WriteNewFixtureFile(
                Binding.EditorPaths.EditorSessionPath,
                session.ToCanonicalBytes());
            var ownerBytes = JsonSerializer.SerializeToUtf8Bytes(new
            {
                schema = "project-service-owner-v1",
                projectId = Source.ProjectId,
                instanceId = Source.InstanceId,
                processId = 1,
                processStartUtcTicks = 1L,
                launchId = Guid.NewGuid().ToString("D"),
                heartbeatUtc = DateTimeOffset.UtcNow,
                heartbeatSequence = 0L,
                leaseState = "stopped"
            }).Concat(new[] { (byte)'\n' }).ToArray();
            WriteNewFixtureFile(ServiceOwnerPath, ownerBytes);
        }

        public void WriteSourceCommandAcks()
        {
            foreach (ExternalCommandSlot slot in Enum.GetValues(typeof(ExternalCommandSlot)))
            {
                var command = slot switch
                {
                    ExternalCommandSlot.Index =>
                        SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
                    ExternalCommandSlot.RunControl => "pause",
                    ExternalCommandSlot.Cancel => "cancel",
                    _ => throw new ArgumentOutOfRangeException(nameof(slot))
                };
                var ack = new ExternalCommandAck(
                    ExternalControlProtocol.AckSchema,
                    command,
                    Guid.NewGuid().ToString("D"),
                    ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow.AddMinutes(-1)),
                    SourceServiceConfiguration.ConfigurationHash,
                    slot == ExternalCommandSlot.Index ? "published" : "completed",
                    "",
                    "",
                    SourceServiceConfiguration.InstanceId,
                    SourceServiceConfiguration.PackageVersion,
                    SourceServiceConfiguration.ProjectId);
                WriteNewFixtureFile(
                    Binding.EditorPaths.GetAckPath((EditorCommandSlot)(int)slot),
                    ack.ToCanonicalBytes());
            }
        }

        public IReadOnlyDictionary<EditorCommandSlot, byte[]> ReadLiveCommandAckBytes()
        {
            return Enum.GetValues(typeof(EditorCommandSlot))
                .Cast<EditorCommandSlot>()
                .ToDictionary(
                    slot => slot,
                    slot => File.ReadAllBytes(Binding.EditorPaths.GetAckPath(slot)));
        }

        public bool HasDiscardedCommandAcksWithDiagnostics(
            IReadOnlyDictionary<EditorCommandSlot, byte[]> expected)
        {
            foreach (var pair in expected)
            {
                var live = Binding.EditorPaths.GetAckPath(pair.Key);
                var digest = HashTransitionEvidence(pair.Value);
                var diagnosticPath = Path.Combine(
                    Binding.EditorPaths.ControlRoot,
                    "command-history",
                    pair.Key.ToString().ToLowerInvariant(),
                    digest + ".retired.json");
                var legacyArchive = Path.Combine(
                    Path.GetDirectoryName(diagnosticPath)!,
                    digest + ".ack.json");
                if (File.Exists(live) || File.Exists(legacyArchive) ||
                    !File.Exists(diagnosticPath))
                {
                    return false;
                }
                var diagnostic = RiceWithoutIce.UnityResDB.Editor
                    .UnityResDBCommandAckRetirementDiagnostic.ParseCanonical(
                        File.ReadAllBytes(diagnosticPath));
                if (diagnostic.AcknowledgementSha256 != digest ||
                    !diagnostic.Description.Contains(
                        diagnostic.CommandId,
                        StringComparison.Ordinal))
                {
                    return false;
                }
            }
            return true;
        }

        public void WriteForeignCommandAck()
        {
            var projectId = Guid.NewGuid().ToString("D");
            var ack = new ExternalCommandAck(
                ExternalControlProtocol.AckSchema,
                SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
                Guid.NewGuid().ToString("D"),
                ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow),
                SourceServiceConfiguration.ConfigurationHash,
                "published",
                "",
                "",
                ExternalControlProtocol.ComputeInstanceId(Binding.Root, projectId),
                SourceServiceConfiguration.PackageVersion,
                projectId);
            WriteNewFixtureFile(
                Binding.EditorPaths.GetAckPath(EditorCommandSlot.Index),
                ack.ToCanonicalBytes());
        }

        public byte[] WriteTargetParallelDefaults()
        {
            var bytes = EditorParallelSettings.CreateDefault(
                Binding.EditorConfiguration.ProjectId).ToCanonicalBytes();
            File.WriteAllBytes(ParallelSettingsPath, bytes);
            return bytes;
        }

        public bool HasRetiredAuxiliaryState()
        {
            var parallel = new EditorParallelSettingsStore(
                Binding.Root,
                Binding.EditorPaths.ResDbRoot).LoadOrThrow(
                    Binding.EditorConfiguration.ProjectId);
            var profile = new EditorProfileStore(
                Binding.Root,
                Binding.EditorPaths.ResDbRoot).ObserveActive();
            return parallel.ProjectId == Binding.EditorConfiguration.ProjectId &&
                parallel.Source ==
                    RiceWithoutIce.UnityResDB.Editor.UnityResDBParallelSettingsContract
                        .ReviewedDefaultSource &&
                profile.ProfileId == EditorProfileRegistry.BootstrapProfileId &&
                profile.ProfileVersion == EditorProfileRegistry.BootstrapProfileVersion &&
                profile.ActivationEpoch == 0 &&
                !File.Exists(ProfileActivePath) &&
                !File.Exists(ProfileRetirementPath) &&
                !File.Exists(Binding.EditorPaths.ProfileActivationAckPath) &&
                !File.Exists(Binding.EditorPaths.ServiceStatusPath) &&
                !File.Exists(Binding.EditorPaths.EditorSessionPath) &&
                !File.Exists(ServiceOwnerPath);
        }

        public static TransitionFixture Create(ProjectServicePaths parent, string name)
        {
            var binding = BindingFixture.Create(parent, name, commit: false);
            var source = EditorConfiguration.CreateDefault(
                binding.Root,
                BindingFixture.UnityVersion,
                DateTime.UtcNow.AddMinutes(-5));
            var sourceBytes = source.ToCanonicalBytes();
            EditorAtomicFile.WriteNew(
                binding.EditorPaths.ResDbRoot,
                binding.EditorPaths.ConfigurationPath,
                sourceBytes);
            var sourceQueue = new EditorImportQueue(new EditorImportQueueConfiguration(
                binding.Root,
                binding.EditorPaths.ResDbRoot,
                source.ProjectId,
                source.InstanceId,
                source.ConfigurationHash,
                source.Roots,
                source.Excludes));
            Require(sourceQueue.Append(
                    new[] { "Assets/Legacy.prefab" },
                    Array.Empty<string>(),
                    Array.Empty<string>(),
                    Array.Empty<string>()) == 1,
                "Legacy-owned transition queue fixture was not committed.");

            var queueRoot = Path.Combine(
                binding.EditorPaths.ResDbRoot, "control", "import-queue-v2");
            var headPath = Path.Combine(queueRoot, "head.json");
            var observationPath = binding.ObservationPath(1);
            var observationBytes = File.ReadAllBytes(observationPath);
            var observation = DeserializeTransitionEvidence<ImportObservationV2>(
                observationBytes);
            var observationSha256 = HashTransitionEvidence(observationBytes);
            var headSha256 = HashTransitionEvidence(File.ReadAllBytes(headPath));
            var jobId = "legacy-" + Guid.NewGuid().ToString("N")[..12];
            var parentGeneration = Guid.NewGuid().ToString("D");
            var successorGeneration = Guid.NewGuid().ToString("D");

            var fencePath = Path.Combine(queueRoot, "fences", jobId + ".json");
            WriteNewTransitionEvidence(
                fencePath,
                new ImportQueueFenceV2(
                    FullRebuildImportQueueV2.FenceSchema,
                    jobId,
                    source.ProjectId,
                    source.InstanceId,
                    source.ConfigurationHash,
                    1,
                    headSha256));
            var acknowledgementPath = Path.Combine(
                queueRoot,
                "acknowledgements",
                "00000000000000000001.json");
            var oldOutcome = new ImportQueueDurableSuccessorOutcomeV3(
                FullRebuildImportQueueV2.SuccessorOutcomeSchema,
                1,
                observationSha256,
                parentGeneration,
                successorGeneration,
                "accepted");
            WriteNewTransitionEvidence(acknowledgementPath, oldOutcome);

            var applicationRoot = Path.Combine(
                binding.ServicePaths.RunRoot, "incremental-v2");
            var applicationIntentPath = Path.Combine(
                applicationRoot, "intents", "00000000000000000001.json");
            WriteNewTransitionEvidence(
                applicationIntentPath,
                new ImportQueueIncrementalIntentV1(
                    ProductionImportQueueIncrementalSinkV2.IntentSchema,
                    source.ProjectId,
                    source.InstanceId,
                    source.ConfigurationHash,
                    1,
                    observationSha256,
                    parentGeneration,
                    successorGeneration,
                    jobId));
            var applicationOutcomePath = Path.Combine(
                applicationRoot, "outcomes", "00000000000000000001.json");
            WriteNewTransitionEvidence(applicationOutcomePath, oldOutcome);

            var settingsPath = Path.Combine(
                binding.Root, "ProjectSettings", "UnityResDBSettings.json");
            var settingsBytes = File.ReadAllBytes(settingsPath);
            var publicationSentinelPath = Path.Combine(
                binding.ServicePaths.PublicationRoot,
                "transition-preserved.fixture");
            var publicationSentinelBytes = Encoding.UTF8.GetBytes(
                "published generation sentinel\n");
            Directory.CreateDirectory(
                Path.GetDirectoryName(publicationSentinelPath) ??
                throw new InvalidDataException("Publication sentinel has no parent."));
            File.WriteAllBytes(publicationSentinelPath, publicationSentinelBytes);
            var workerSentinelPath = Path.Combine(
                binding.ServicePaths.RunRoot,
                "worker",
                "transition-worker-preserved.fixture");
            var workerSentinelBytes = Encoding.UTF8.GetBytes(
                "worker evidence sentinel\n");
            Directory.CreateDirectory(
                Path.GetDirectoryName(workerSentinelPath) ??
                throw new InvalidDataException("Worker sentinel has no parent."));
            File.WriteAllBytes(workerSentinelPath, workerSentinelBytes);

            var historyPath = Path.Combine(
                binding.EditorPaths.ControlRoot,
                "binding-history",
                source.RecordSha256 + ".project.json");
            var sourceServiceConfiguration = binding.ServiceStore.ReadConfiguration();
            return new TransitionFixture(
                binding,
                source,
                sourceBytes,
                sourceServiceConfiguration,
                sourceQueue,
                observation,
                observationSha256,
                parentGeneration,
                successorGeneration,
                queueRoot,
                headPath,
                observationPath,
                fencePath,
                acknowledgementPath,
                applicationRoot,
                applicationIntentPath,
                applicationOutcomePath,
                historyPath,
                settingsPath,
                settingsBytes,
                publicationSentinelPath,
                publicationSentinelBytes,
                workerSentinelPath,
                workerSentinelBytes);
        }

        public void Commit()
        {
            _ = new EditorTransition(Binding.EditorPaths).Commit(
                SourceBytes,
                Binding.EditorConfiguration);
        }

        public Exception CommitWithFault(EditorTransitionPoint point, string message)
        {
            return ObserveFailure(
                () => new EditorTransition(Binding.EditorPaths).Commit(
                    SourceBytes,
                    Binding.EditorConfiguration,
                    current =>
                    {
                        if (current == point)
                        {
                            throw new InvalidOperationException(message);
                        }
                    }),
                "Injected " + point + " transition");
        }

        public long AppendSource(string path)
        {
            return SourceQueue.Append(
                new[] { path },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());
        }

        public long AppendTarget(string path)
        {
            var targetQueue = new EditorImportQueue(new EditorImportQueueConfiguration(
                Binding.Root,
                Binding.EditorPaths.ResDbRoot,
                Binding.EditorConfiguration.ProjectId,
                Binding.EditorConfiguration.InstanceId,
                Binding.EditorConfiguration.ConfigurationHash,
                Binding.EditorConfiguration.Roots,
                Binding.EditorConfiguration.Excludes));
            return targetQueue.Append(
                new[] { path },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());
        }

        public FileStream OpenQueueLock() => OpenExclusive(QueueLockPath);

        public FileStream OpenApplicationLock() => OpenExclusive(ApplicationLockPath);

        public IReadOnlyDictionary<string, byte[]> CaptureResetState()
        {
            return new[]
            {
                Binding.EditorPaths.ConfigurationPath,
                HeadPath,
                ObservationPath,
                FencePath,
                AcknowledgementPath,
                ApplicationIntentPath,
                ApplicationOutcomePath,
                SettingsPath,
                PublicationSentinelPath,
                WorkerSentinelPath
            }.ToDictionary(
                path => path,
                File.ReadAllBytes,
                StringComparer.OrdinalIgnoreCase);
        }

        public bool MatchesResetState(IReadOnlyDictionary<string, byte[]> snapshot)
        {
            return snapshot.All(pair =>
                File.Exists(pair.Key) &&
                File.ReadAllBytes(pair.Key).SequenceEqual(pair.Value));
        }

        public bool HasSourceBindingActive()
        {
            return File.ReadAllBytes(Binding.EditorPaths.ConfigurationPath)
                .SequenceEqual(SourceBytes);
        }

        public bool HasTargetBindingActive()
        {
            return File.ReadAllBytes(Binding.EditorPaths.ConfigurationPath)
                .SequenceEqual(Binding.EditorConfiguration.ToCanonicalBytes());
        }

        public bool HasPreparedTargetQueue()
        {
            var expected = SerializeTransitionEvidence(new ImportQueueHeadV2(
                FullRebuildImportQueueV2.HeadSchema,
                Binding.EditorConfiguration.ProjectId,
                Binding.EditorConfiguration.InstanceId,
                Binding.EditorConfiguration.ConfigurationHash,
                0));
            return File.Exists(HeadPath) &&
                File.ReadAllBytes(HeadPath).SequenceEqual(expected) &&
                !File.Exists(ObservationPath) &&
                !File.Exists(FencePath) &&
                !File.Exists(AcknowledgementPath);
        }

        public bool HasNoQueueHead() => !File.Exists(HeadPath);

        public bool HasApplicationEvidence()
        {
            return File.Exists(ApplicationIntentPath) ||
                File.Exists(ApplicationOutcomePath);
        }

        public bool HasExactSourceHistory()
        {
            return File.Exists(HistoryPath) &&
                File.ReadAllBytes(HistoryPath).SequenceEqual(SourceBytes);
        }

        public bool HasNoSourceHistory() => !File.Exists(HistoryPath);

        public bool PreservedNonResetState()
        {
            return File.ReadAllBytes(SettingsPath).SequenceEqual(settingsBytes) &&
                File.ReadAllBytes(PublicationSentinelPath)
                    .SequenceEqual(publicationSentinelBytes) &&
                File.ReadAllBytes(WorkerSentinelPath).SequenceEqual(workerSentinelBytes);
        }

        public bool QueueProgressDirectoriesContainNoFiles()
        {
            return ContainsNoFiles(FencesRoot) && ContainsNoFiles(AcknowledgementsRoot);
        }

        public bool HasNoImplicitWork()
        {
            return ContainsNoEntries(Binding.EditorPaths.RequestsRoot) &&
                ContainsNoEntries(Binding.EditorPaths.ClaimsRoot) &&
                ContainsNoEntries(Binding.ServicePaths.ManifestJobsRoot);
        }

        private static FileStream OpenExclusive(string path)
        {
            var directory = Path.GetDirectoryName(path) ??
                throw new InvalidDataException("Transition fixture lock has no parent.");
            Directory.CreateDirectory(directory);
            return new FileStream(
                path,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None);
        }

        private static void WriteNewFixtureFile(string path, byte[] bytes)
        {
            var directory = Path.GetDirectoryName(path) ??
                throw new InvalidDataException("Auxiliary fixture path has no parent.");
            Directory.CreateDirectory(directory);
            using var stream = new FileStream(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                4096,
                FileOptions.WriteThrough);
            stream.Write(bytes);
            stream.Flush(flushToDisk: true);
        }

        private static bool ContainsNoFiles(string path)
        {
            return !Directory.Exists(path) || !Directory.EnumerateFiles(path).Any();
        }

        private static bool ContainsNoEntries(string path)
        {
            return !Directory.Exists(path) ||
                !Directory.EnumerateFileSystemEntries(path).Any();
        }
    }

    private sealed class BindingFixture
    {
        public const string UnityVersion = "2022.3.47f1";

        private BindingFixture(
            string root,
            EditorSettings settings,
            EditorControlPaths editorPaths,
            EditorConfiguration editorConfiguration,
            ProjectServicePaths servicePaths,
            ExternalControlStore serviceStore,
            ExternalProjectConfiguration? serviceConfiguration)
        {
            Root = root;
            Settings = settings;
            EditorPaths = editorPaths;
            EditorConfiguration = editorConfiguration;
            ServicePaths = servicePaths;
            ServiceStore = serviceStore;
            ServiceConfiguration = serviceConfiguration!;
            Identity = new QueryTransport.ExternalQueryWireIdentity(
                editorConfiguration.ProjectId,
                editorConfiguration.InstanceId,
                editorConfiguration.ConfigurationHash);
            FormalBinding = new EditorFormalBinding(
                root,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                settings.Roots,
                settings.Excludes);
        }

        public string Root { get; }
        public EditorSettings Settings { get; }
        public EditorControlPaths EditorPaths { get; }
        public EditorConfiguration EditorConfiguration { get; }
        public ProjectServicePaths ServicePaths { get; }
        public ExternalControlStore ServiceStore { get; }
        public ExternalProjectConfiguration ServiceConfiguration { get; }
        public QueryTransport.ExternalQueryWireIdentity Identity { get; }
        public EditorFormalBinding FormalBinding { get; }

        public string QueueHeadPath => Path.Combine(
            EditorPaths.ResDbRoot,
            "control",
            "import-queue-v2",
            "head.json");

        public string ObservationPath(long sequence) => Path.Combine(
            EditorPaths.ResDbRoot,
            "control",
            "import-queue-v2",
            "observations",
            sequence.ToString("D20") + ".json");

        public RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalCaptureResult Capture(
            string importedPath)
        {
            return EditorFormalCapture.Record(
                FormalBinding,
                new[] { importedPath },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>(),
                EditorPaths.ResDbRoot);
        }

        public void WriteEditorSession(string state, long sequence, string sessionId)
        {
            using var process = Process.GetCurrentProcess();
            var session = new ExternalEditorSession(
                ServiceConfiguration.ConfigurationHash,
                Environment.ProcessId,
                new DateTimeOffset(process.StartTime.ToUniversalTime())
                    .ToUnixTimeMilliseconds(),
                ServiceConfiguration.InstanceId,
                ServiceConfiguration.PackageVersion,
                ServiceConfiguration.ProjectId,
                sequence,
                sessionId,
                ExternalControlProtocol.EditorSessionSchema,
                state,
                ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow));
            session.Validate(ServiceConfiguration);
            ExternalControlProtocol.WriteCanonical(
                ServiceStore.Paths,
                ServiceStore.Paths.EditorSessionPath,
                session,
                replace: File.Exists(ServiceStore.Paths.EditorSessionPath));
        }

        public static BindingFixture Create(
            ProjectServicePaths parent,
            string name,
            bool captureEnabled = true,
            IEnumerable<string>? roots = null,
            IEnumerable<string>? excludes = null,
            bool commit = true,
            string? projectId = null)
        {
            var root = parent.CreateCaseRoot(
                "project-binding-" + name + "-" + Guid.NewGuid().ToString("N")[..8]);
            foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
            {
                Directory.CreateDirectory(Path.Combine(root, directory));
            }
            projectId ??= Guid.NewGuid().ToString("D");
            var settingsBytes = EditorSettings.CreateAdoptionBytes(
                projectId,
                roots ?? new[] { "Assets" },
                excludes ?? Array.Empty<string>());
            File.WriteAllBytes(
                Path.Combine(root, "ProjectSettings", "UnityResDBSettings.json"),
                settingsBytes);
            var settings = EditorSettings.Parse(root, settingsBytes);
            var editorPaths = new EditorControlPaths(root);
            var editorConfiguration = EditorConfiguration.CreateFormal(
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                settings.Roots,
                settings.Excludes,
                UnityVersion,
                DateTime.UtcNow,
                captureEnabled);
            if (commit)
            {
                _ = new EditorTransition(editorPaths).Commit(
                    null,
                    editorConfiguration);
            }
            var servicePaths = ProjectServicePaths.Production(root);
            var serviceStore = new ExternalControlStore(servicePaths);
            var serviceConfiguration = commit
                ? serviceStore.ReadFormalConfiguration()
                : null;
            return new BindingFixture(
                root,
                settings,
                editorPaths,
                editorConfiguration,
                servicePaths,
                serviceStore,
                serviceConfiguration);
        }
    }
}

#endif
