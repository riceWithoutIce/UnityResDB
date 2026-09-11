using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using Aggregator = Rice.UnityResDB.FactAggregator;
using YamlProvider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal sealed record IndexWorkerIntegrationObservation(
    int WorkerProcesses,
    int MaximumConcurrentWorkers,
    int MaximumParserConcurrency,
    int AggregatorWriterLoopCount,
    int AggregatorWriterConnectionCount,
    int AggregatorQueueHighWater,
    long AggregatorBackpressureWaitCount,
    long AggregatorTransactionCount,
    long AggregatorCommitCount,
    long OrdinaryProviderAttemptCount,
    long OrdinaryProviderExecutionMicroseconds,
    long OrdinaryProviderSourceReadMicroseconds,
    long OrdinaryProviderBridgePublicationMicroseconds,
    long ManifestRecordCount,
    long IdentityCount,
    long FactCount,
    long HeartbeatSequence,
    int RecoveredStagingCount,
    bool OldReaderPinned,
    bool HardPressurePreservedActive,
    bool CancellationPreservedActive,
    bool ManifestMismatchPreservedActive,
    bool SourceEscapeRejected,
    long PeakWorkingSetBytes);

internal sealed record IndexWorkerContractExecution(
    IReadOnlyList<ContractFixtureResult> Fixtures,
    IndexWorkerIntegrationObservation Observation);

internal static partial class IndexWorkerContractTests
{
    private static readonly ManifestStoreOptions ManifestOptions = new(
        new ExternalSortOptions(64, 4, 256 * 1024));

    public static IndexWorkerContractExecution Run(ProjectServicePaths paths)
    {
        var context = new IndexWorkerContractContext(paths);
        var fixtures = new (string Name, Func<IndexWorkerContractContext, Task> Run)[]
        {
            ("attempt_settings_handoff_separates_configuration_identities", AttemptSettingsIdentitiesAsync),
            ("attempt_settings_handoff_rejects_settings_drift", AttemptSettingsDriftAsync),
            ("attempt_settings_handoff_rejects_effective_profile_drift", EffectiveProfileDriftAsync),
            ("attempt_settings_store_missing_uses_reviewed_default", MissingAttemptSettingsAsync),
            ("attempt_settings_store_reads_editor_canonical_fixture", EditorCanonicalAttemptSettingsAsync),
            ("attempt_settings_store_rejects_schema_drift", AttemptSettingsSchemaDriftAsync),
            ("attempt_settings_store_rejects_foreign_project", ForeignAttemptSettingsAsync),
            ("attempt_settings_store_pins_loaded_epoch", AttemptSettingsPinningAsync),
            ("v4_modes_threshold_and_provider_keep_ordinary_route", V4OrdinaryRoutingAsync),
            ("v4_admitted_success_emits_one_atomic_attempt", V4AdmittedSuccessAsync),
            ("v4_planning_failure_records_fail_closed_receipt", V4PlanningFailureAsync),
            ("v4_session_failure_rolls_back_without_fallback", V4SessionFailureAsync),
            ("v4_summary_is_bounded_and_order_independent", V4SummaryBoundedAsync),
            ("runtime_performance_metrics_are_monotonic", RuntimePerformanceMetricsAreMonotonicAsync),
            ("result_v3_version_boundary_is_strict", ResultV3VersionBoundaryIsStrictAsync),
            ("status_observers_allow_atomic_heartbeat_replace", StatusObserversAllowReplaceAsync),
            ("heartbeat_coalesces_durable_publication", HeartbeatCoalescesDurablePublicationAsync),
            ("worker_manifest_reader_provider_aggregator_publication", FirstPublicationAsync),
            ("execution_profile_snapshot_rejects_hash_drift", ExecutionProfileHashDriftAsync),
            ("replacement_keeps_old_reader_pinned", ReplacementKeepsOldReaderPinnedAsync),
            ("one_worker_launch_gate_and_cancellation", OneWorkerLaunchGateAndCancellationAsync),
            ("failed_result_preserves_partial_metrics", FailedResultPreservesPartialMetricsAsync),
            ("hard_pressure_rolls_back_and_preserves_active", HardPressurePreservesActiveAsync),
            ("single_source_pressure_preserves_active", SingleSourcePressurePreservesActiveAsync),
            ("candidate_database_pressure_preserves_active", CandidateDatabasePressurePreservesActiveAsync),
            ("launch_disk_gate_prevents_worker_start", LaunchDiskGatePreventsWorkerStartAsync),
            ("periodic_guard_samples_memory_disk_and_working_set", PeriodicGuardSamplesResourcesAsync),
            ("cpu_and_cancellation_windows_are_exact", CpuAndCancellationWindowsAreExactAsync),
            ("scene_file_timeout_publishes_valid_degraded", SceneFileTimeoutPublishesDegradedAsync),
            ("timed_out_scene_commits_zero_facts", TimedOutSceneCommitsZeroFactsAsync),
            ("non_scene_file_timeout_preserves_active", NonSceneFileTimeoutPreservesActiveAsync),
            ("non_timeout_scene_failure_preserves_active", NonTimeoutSceneFailurePreservesActiveAsync),
            ("invalid_utf8_yaml_remains_fail_closed", InvalidUtf8YamlPreservesActiveAsync),
            ("meta_provider_failure_preserves_active", MetaProviderFailurePreservesActiveAsync),
            ("manifest_receipt_mismatch_fails_closed", ManifestReceiptMismatchAsync),
            ("source_binding_escape_fails_closed", SourceBindingEscapeAsync),
            ("v4_external_worker_publishes_one_atomic_generation", V4ExternalWorkerPublicationAsync),
            ("owned_staging_recovery_preserves_foreign_directory", StagingRecoveryAsync)
        };
        var results = fixtures
            .Select(value => RunOneAsync(context, value.Name, value.Run)
                .GetAwaiter()
                .GetResult())
            .ToArray();
        context.Dispose();
        return new IndexWorkerContractExecution(
            results,
            context.Observation ?? new IndexWorkerIntegrationObservation(
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                false, false, false, false, false, 0));
    }

    private static Task ExecutionProfileHashDriftAsync(IndexWorkerContractContext context)
    {
        var request = context.CreateRequest(
            "worker-profile-drift",
            context.Manifest!,
            context.DefaultLimits());
        request = request with
        {
            ExecutionProfile = request.ExecutionProfile with
            {
                ConfigurationSha256 = new string('0', 64)
            }
        };
        var exception = RequireThrows<ProjectServiceContractException>(
            () => request.Validate(context.Paths));
        Require(exception.Code == "production_profile_hash_mismatch" &&
            !File.Exists(new IndexWorkerPaths(context.Paths, request.JobId).RequestPath),
            "A drifted execution profile crossed request validation.");
        return Task.CompletedTask;
    }

    private static Task AttemptSettingsIdentitiesAsync(IndexWorkerContractContext context)
    {
        var handoff = context.CreateAttemptSettings();
        handoff.Validate();
        Require(
            handoff.SettingsConfigurationHash != handoff.EffectiveProfileConfigurationHash &&
            handoff.SettingsConfigurationHash ==
                "6f5182b860360271a987bfe30be702353fdf407bc785361aec927bf2dff7b5c0" &&
            handoff.SettingsProfileEpoch == 0 &&
            handoff.TargetRangeBytes == handoff.EffectiveProfile.TargetRangeBytes &&
            handoff.ParallelActivationThresholdBytes ==
                handoff.EffectiveProfile.ProviderProfiles.Single()
                    .ParallelActivationThresholdBytes,
            "Attempt settings conflated the user-settings and effective-profile identities.");
        var provenanceDrift = handoff with
        {
            SettingsSource = IndexWorkerAttemptSettingsHandoff.ProjectOverrideSource
        };
        Require(
            RequireThrows<IndexWorkerContractException>(provenanceDrift.Validate).Code ==
                "index_worker_attempt_settings_invalid",
            "Attempt settings accepted provenance that did not match the pinned values.");
        return Task.CompletedTask;
    }

    private static Task AttemptSettingsDriftAsync(IndexWorkerContractContext context)
    {
        var handoff = context.CreateAttemptSettings();
        var drifted = handoff with
        {
            TargetRangeBytes = handoff.TargetRangeBytes +
                IndexWorkerAttemptSettingsHandoff.BytesPerMebibyte
        };
        var exception = RequireThrows<IndexWorkerContractException>(drifted.Validate);
        Require(
            exception.Code == "index_worker_attempt_settings_invalid" &&
            handoff.TargetRangeBytes == 128L *
                IndexWorkerAttemptSettingsHandoff.BytesPerMebibyte,
            "Attempt settings drift did not fail closed while preserving the pinned snapshot.");
        return Task.CompletedTask;
    }

    private static Task EffectiveProfileDriftAsync(IndexWorkerContractContext context)
    {
        var handoff = context.CreateAttemptSettings();
        var drifted = handoff with
        {
            EffectiveProfileConfigurationHash = new string('b', 64)
        };
        var exception = RequireThrows<IndexWorkerContractException>(drifted.Validate);
        Require(
            exception.Code == "index_worker_attempt_settings_invalid" &&
            handoff.EffectiveProfileConfigurationHash != new string('b', 64),
            "Effective profile drift did not fail closed while preserving its independent hash.");
        return Task.CompletedTask;
    }

    private static Task MissingAttemptSettingsAsync(IndexWorkerContractContext context)
    {
        var controlRoot = context.Paths.CreateCaseRoot("attempt-settings-missing");
        var store = new IndexWorkerAttemptSettingsStore(context.Paths, controlRoot);
        var handoff = store.LoadOrDefault(IndexWorkerContractContext.ProjectId);
        Require(
            handoff.SettingsSource == IndexWorkerAttemptSettingsHandoff.ReviewedDefaultSource &&
            handoff.Mode == IndexWorkerAttemptSettingsHandoff.AutomaticMode &&
            handoff.SettingsProfileEpoch == 0 &&
            !File.Exists(store.SettingsPath),
            "Missing parallel settings did not remain a non-writing reviewed default.");
        return Task.CompletedTask;
    }

    private static Task EditorCanonicalAttemptSettingsAsync(IndexWorkerContractContext context)
    {
        const string hash =
            "6f5182b860360271a987bfe30be702353fdf407bc785361aec927bf2dff7b5c0";
        var controlRoot = context.Paths.CreateCaseRoot("attempt-settings-editor-canonical");
        var store = new IndexWorkerAttemptSettingsStore(context.Paths, controlRoot);
        var json =
            "{\"configuration_hash\":\"" + hash +
            "\",\"deadline_milliseconds\":300000,\"last_apply\":{" +
            "\"accepted\":true,\"active_epoch_after\":0," +
            "\"active_epoch_before\":0,\"applied_utc\":\"1970-01-01T00:00:00Z\"," +
            "\"candidate_configuration_hash\":\"" + hash +
            "\",\"changed\":false,\"decision\":\"unchanged\"," +
            "\"error_code\":\"\",\"error_message\":\"\"}," +
            "\"mode\":\"automatic\"," +
            "\"parallel_activation_threshold_bytes\":268435456," +
            "\"profile_epoch\":0," +
            "\"project_id\":\"" + IndexWorkerContractContext.ProjectId +
            "\",\"settings_schema\":\"" +
            IndexWorkerAttemptSettingsHandoff.ExpectedSettingsSchema +
            "\",\"source\":\"reviewed_default\"," +
            "\"target_range_bytes\":134217728}\n";
        File.WriteAllBytes(store.SettingsPath, Encoding.UTF8.GetBytes(json));

        var handoff = store.LoadOrDefault(IndexWorkerContractContext.ProjectId);
        Require(
            handoff.SettingsConfigurationHash == hash &&
            handoff.SettingsProfileEpoch == 0 &&
            handoff.TargetRangeBytes ==
                IndexWorkerAttemptSettingsHandoff.PreviewTargetRangeBytes,
            "The Worker could not consume the Editor's canonical settings bytes.");
        return Task.CompletedTask;
    }

    private static Task AttemptSettingsSchemaDriftAsync(IndexWorkerContractContext context)
    {
        var controlRoot = context.Paths.CreateCaseRoot("attempt-settings-schema-drift");
        var drifted = IndexWorkerParallelSettingsDocument.CreateDefault(
            IndexWorkerContractContext.ProjectId) with
        {
            SettingsSchema = "unity-yaml-document-range-v4-user-settings-schema/v2"
        };
        context.WriteParallelSettings(controlRoot, drifted, replace: false);
        var store = new IndexWorkerAttemptSettingsStore(context.Paths, controlRoot);
        var exception = RequireThrows<IndexWorkerContractException>(() =>
            store.LoadOrDefault(IndexWorkerContractContext.ProjectId));
        Require(
            exception.Code == "index_worker_attempt_settings_invalid",
            "A drifted parallel settings schema did not fail closed.");
        return Task.CompletedTask;
    }

    private static Task ForeignAttemptSettingsAsync(IndexWorkerContractContext context)
    {
        var controlRoot = context.Paths.CreateCaseRoot("attempt-settings-foreign");
        context.WriteParallelSettings(
            controlRoot,
            IndexWorkerParallelSettingsDocument.CreateDefault(
                "84224f24-e03a-42ed-9705-d236456575ca"),
            replace: false);
        var store = new IndexWorkerAttemptSettingsStore(context.Paths, controlRoot);
        var exception = RequireThrows<IndexWorkerContractException>(() =>
            store.LoadOrDefault(IndexWorkerContractContext.ProjectId));
        Require(
            exception.Code == "index_worker_attempt_settings_invalid",
            "Foreign parallel settings did not fail closed before request construction.");
        return Task.CompletedTask;
    }

    private static Task AttemptSettingsPinningAsync(IndexWorkerContractContext context)
    {
        var controlRoot = context.Paths.CreateCaseRoot("attempt-settings-pinning");
        var firstDocument = IndexWorkerParallelSettingsDocument.CreateDefault(
            IndexWorkerContractContext.ProjectId);
        context.WriteParallelSettings(controlRoot, firstDocument, replace: false);
        var store = new IndexWorkerAttemptSettingsStore(context.Paths, controlRoot);
        var pinned = store.LoadOrDefault(IndexWorkerContractContext.ProjectId);

        var target = 160L * IndexWorkerAttemptSettingsHandoff.BytesPerMebibyte;
        var replacementHash = IndexWorkerAttemptSettingsHandoff.ComputeSettingsConfigurationHash(
            IndexWorkerContractContext.ProjectId,
            IndexWorkerAttemptSettingsHandoff.AutomaticMode,
            firstDocument.ParallelActivationThresholdBytes,
            target,
            firstDocument.DeadlineMilliseconds);
        var replacement = firstDocument with
        {
            ConfigurationHash = replacementHash,
            LastApply = new IndexWorkerParallelSettingsApplyReceipt(
                Accepted: true,
                ActiveEpochAfter: 1,
                ActiveEpochBefore: 0,
                AppliedUtc: "2026-08-07T00:00:00Z",
                CandidateConfigurationHash: replacementHash,
                Changed: true,
                Decision: "promoted",
                ErrorCode: string.Empty,
                ErrorMessage: string.Empty),
            ProfileEpoch = 1,
            Source = IndexWorkerAttemptSettingsHandoff.ProjectOverrideSource,
            TargetRangeBytes = target
        };
        context.WriteParallelSettings(controlRoot, replacement, replace: true);
        var next = store.LoadOrDefault(IndexWorkerContractContext.ProjectId);

        Require(
            pinned.SettingsProfileEpoch == 0 &&
            pinned.TargetRangeBytes ==
                IndexWorkerAttemptSettingsHandoff.PreviewTargetRangeBytes &&
            next.SettingsProfileEpoch == 1 &&
            next.TargetRangeBytes == target &&
            pinned.SettingsConfigurationHash != next.SettingsConfigurationHash &&
            pinned.EffectiveProfileConfigurationHash !=
                next.EffectiveProfileConfigurationHash,
            "A later settings promotion mutated an already pinned attempt snapshot.");
        return Task.CompletedTask;
    }

    private static async Task V4OrdinaryRoutingAsync(IndexWorkerContractContext context)
    {
        var fixture = CreateV4GeneratedFixture(context, "v4-ordinary-routing", withCuts: true);
        using var gate = new SemaphoreSlim(1, 1);
        var executor = new IndexWorkerDocumentRangeV4Executor(gate);
        var active = CreateGeneratedV4Profile(activationThresholdBytes: 1, profileEpoch: 7);
        var off = await executor.ExecuteAsync(
            CreateV4ExecutionRequest(
                context,
                fixture,
                "v4-mode-off",
                fixture.LogicalPath,
                CreateGeneratedV4Settings(active, IndexWorkerAttemptSettingsHandoff.OffMode)),
            CancellationToken.None).ConfigureAwait(false);
        var manual = await executor.ExecuteAsync(
            CreateV4ExecutionRequest(
                context,
                fixture,
                "v4-mode-manual",
                fixture.LogicalPath,
                CreateGeneratedV4Settings(
                    active,
                    IndexWorkerAttemptSettingsHandoff.ManualOnlyMode)),
            CancellationToken.None).ConfigureAwait(false);
        var belowProfile = CreateGeneratedV4Profile(
            fixture.SourceLength + 1,
            profileEpoch: 8);
        var below = await executor.ExecuteAsync(
            CreateV4ExecutionRequest(
                context,
                fixture,
                "v4-below-threshold",
                fixture.LogicalPath,
                CreateGeneratedV4Settings(
                    belowProfile,
                    IndexWorkerAttemptSettingsHandoff.AutomaticMode)),
            CancellationToken.None).ConfigureAwait(false);
        var unsupported = await executor.ExecuteAsync(
            CreateV4ExecutionRequest(
                context,
                fixture,
                "v4-prefab-disabled",
                "Assets/Generated/Route.prefab",
                CreateGeneratedV4Settings(
                    active,
                    IndexWorkerAttemptSettingsHandoff.AutomaticMode)),
            CancellationToken.None).ConfigureAwait(false);

        Require(
            new[] { off, manual, below, unsupported }.All(value =>
                value.OrdinaryRouteSelected &&
                !value.ParallelAttemptAdmitted &&
                value.ParserFallbackCount == 0 &&
                value.Planning == null &&
                value.Execution == null) &&
            off.ReasonCode == IndexWorkerV4RoutingCodes.ModeOff &&
            manual.ReasonCode == IndexWorkerV4RoutingCodes.ModeManualOnly &&
            below.ReasonCode ==
                YamlProvider.DocumentRangeV4AdmissionReasons.BelowActivationThreshold &&
            unsupported.ReasonCode ==
                YamlProvider.DocumentRangeV4AdmissionReasons.ProviderCapabilityDenied &&
            below.Admission is { ParserStartCount: 0, SourceAttemptCount: 0 } &&
            unsupported.Admission is { ParserStartCount: 0, SourceAttemptCount: 0 },
            "A disabled, below-threshold, or unsupported v4 route started parallel work.");
        RequireV4FixtureUnchanged(fixture);
    }

    private static async Task V4AdmittedSuccessAsync(IndexWorkerContractContext context)
    {
        const string jobId = "v4-admitted-success";
        var fixture = CreateV4GeneratedFixture(context, jobId, withCuts: true);
        var active = CreateGeneratedV4Profile(activationThresholdBytes: 1, profileEpoch: 7);
        var settings = CreateGeneratedV4Settings(
            active,
            IndexWorkerAttemptSettingsHandoff.AutomaticMode);
        using var gate = new SemaphoreSlim(1, 1);
        var route = await new IndexWorkerDocumentRangeV4Executor(gate).ExecuteAsync(
            CreateV4ExecutionRequest(
                context,
                fixture,
                jobId,
                fixture.LogicalPath,
                settings),
            CancellationToken.None).ConfigureAwait(false);
        var execution = route.Execution ?? throw new InvalidOperationException(
            "The admitted generated route returned no integrity/reduction result.");
        Require(
            route.Success && route.ParallelAttemptAdmitted &&
            !route.OrdinaryRouteSelected && route.ParserFallbackCount == 0 &&
            route.Admission is
            {
                ConfigurationHash: not null,
                ProfileEpoch: 7,
                ParserFallbackAllowed: false
            } &&
            route.Planning is
            {
                Success: true,
                FinalRangeCount: 3,
                WorkerCount: 3,
                ParserCount: 3,
                ProfileEpoch: 7
            } &&
            execution.Receipt.Success &&
            execution.Receipt.Parity.Complete &&
            execution.Receipt.AllOrZeroCommit &&
            execution.Receipt.CommittedFactCount == execution.Facts.Count &&
            execution.Receipt.Integrity.Sha256 == fixture.SourceSha256 &&
            execution.Receipt.Admission.StartedParserCount == 3 &&
            execution.Receipt.Admission.FallbackCount == 0 &&
            execution.Receipt.Admission.TerminalOwnership.Balanced,
            "The admitted generated route did not complete three independent ranges atomically.");

        var messages = new List<YamlProvider.ProviderFileMessage>();
        var lifecycle = new YamlProvider.ProviderAttemptLifecycleValidator(
            new YamlProvider.FactBatchLimits(2, 64 * 1024));
        YamlProvider.ProviderAttemptTerminal? terminal = null;
        var aggregatorReceipt = IndexWorkerV4ProviderAttemptEmitter.Complete(
            "v4-atomic-attempt",
            fixture.LogicalPath,
            fixture.SourceGuid,
            execution.Facts,
            new YamlProvider.FactBatchLimits(2, 64 * 1024),
            new Aggregator.ProviderAttemptEvidence(
                route.ElapsedMilliseconds,
                route.V4LogicalSourceReadBytes,
                execution.Diagnostics.Count),
            (message, evidence) =>
            {
                Require(
                    (message is YamlProvider.FileCompleted) == (evidence != null),
                    "v4 terminal evidence crossed the Provider boundary at the wrong phase.");
                messages.Add(message);
                terminal = lifecycle.Accept(message) ?? terminal;
            });
        Require(
            terminal is { CanCommit: true } &&
            aggregatorReceipt.State == "completed" &&
            aggregatorReceipt.FactCount == execution.Facts.Count &&
            messages.Count(value => value is YamlProvider.FileStarted) == 1 &&
            messages.Count(value => value is YamlProvider.FileCompleted) == 1 &&
            messages.All(value => value.AttemptId == "v4-atomic-attempt"),
            "Reduced v4 Facts leaked worker-local attempts instead of one atomic attempt.");

        var paths = new IndexWorkerPaths(context.Paths, jobId);
        var store = new IndexWorkerV4ReceiptStore(context.Paths, paths, settings);
        store.PrepareForRun();
        store.RecordDecision(fixture.LogicalPath, fixture.SourceGuid, route);
        var receipt = CreateGeneratedV4AttemptReceipt(
            jobId,
            fixture,
            settings,
            route,
            aggregatorReceipt);
        store.RecordAttempt(receipt);
        var summary = store.Snapshot();
        var receiptFiles = Directory.GetFiles(paths.V4AttemptReceiptRoot, "*.receipt.json");
        var receiptBytes = File.ReadAllBytes(receiptFiles.Single());
        Require(
            summary.Complete && summary.RoutingDecisionCount == 1 &&
            summary.ParallelAdmittedCount == 1 &&
            summary.ParallelCompletedCount == 1 &&
            summary.DetailedReceiptCount == 1 &&
            summary.ParserFallbackCount == 0 &&
            receiptBytes.Length <= IndexWorkerV4ReceiptStore.MaximumAttemptReceiptBytes &&
            Encoding.UTF8.GetString(receiptBytes).Contains(
                settings.SettingsConfigurationHash,
                StringComparison.Ordinal) &&
            Encoding.UTF8.GetString(receiptBytes).Contains(
                settings.EffectiveProfileConfigurationHash,
                StringComparison.Ordinal),
            "The admitted attempt did not persist one bounded provenance-complete receipt.");
        RequireV4FixtureUnchanged(fixture);
    }

    private static async Task V4PlanningFailureAsync(IndexWorkerContractContext context)
    {
        const string jobId = "v4-planning-failure";
        var fixture = CreateV4GeneratedFixture(context, jobId, withCuts: false);
        var active = CreateGeneratedV4Profile(activationThresholdBytes: 1, profileEpoch: 9);
        var settings = CreateGeneratedV4Settings(
            active,
            IndexWorkerAttemptSettingsHandoff.AutomaticMode);
        using var gate = new SemaphoreSlim(1, 1);
        var route = await new IndexWorkerDocumentRangeV4Executor(gate).ExecuteAsync(
            CreateV4ExecutionRequest(
                context,
                fixture,
                jobId,
                fixture.LogicalPath,
                settings),
            CancellationToken.None).ConfigureAwait(false);
        Require(
            route.ParallelAttemptAdmitted && !route.Success &&
            !route.OrdinaryRouteSelected && route.ParserFallbackCount == 0 &&
            route.FailureCode == YamlProvider.DocumentRangeV4PlanningCodes.PlanFailed &&
            route.Planning is
            {
                Success: false,
                WorkerStartCount: 0,
                ParserStartCount: 0,
                FallbackCount: 0
            } &&
            route.Execution == null,
            "A planning failure did not remain fail-closed before Parser start.");

        var lifecycle = new YamlProvider.ProviderAttemptLifecycleValidator(
            new YamlProvider.FactBatchLimits(2, 64 * 1024));
        YamlProvider.ProviderAttemptTerminal? terminal = null;
        var aggregatorReceipt = IndexWorkerV4ProviderAttemptEmitter.Fail(
            "v4-planning-failed-attempt",
            fixture.LogicalPath,
            fixture.SourceGuid,
            route.FailureCode!,
            route.FailureMessage!,
            cancelled: false,
            new YamlProvider.FactBatchLimits(2, 64 * 1024),
            new Aggregator.ProviderAttemptEvidence(
                route.ElapsedMilliseconds,
                route.V4LogicalSourceReadBytes,
                DiagnosticCount: 0),
            (message, _) => terminal = lifecycle.Accept(message) ?? terminal);
        var paths = new IndexWorkerPaths(context.Paths, jobId);
        var store = new IndexWorkerV4ReceiptStore(context.Paths, paths, settings);
        store.PrepareForRun();
        store.RecordDecision(fixture.LogicalPath, fixture.SourceGuid, route);
        store.RecordAttempt(CreateGeneratedV4AttemptReceipt(
            jobId,
            fixture,
            settings,
            route,
            aggregatorReceipt));
        var summary = store.Snapshot();
        Require(
            terminal is { CanCommit: false } &&
            summary.Complete && summary.ParallelFailedCount == 1 &&
            summary.ParallelCompletedCount == 0 &&
            summary.ParserFallbackCount == 0,
            "The planning failure did not produce one bounded terminal failure receipt.");
        RequireV4FixtureUnchanged(fixture);
    }

    private static async Task V4SessionFailureAsync(IndexWorkerContractContext context)
    {
        var fixture = CreateV4GeneratedFixture(
            context,
            "v4-session-failure",
            withCuts: true);
        var active = CreateGeneratedV4Profile(activationThresholdBytes: 1, profileEpoch: 11);
        var settings = CreateGeneratedV4Settings(
            active,
            IndexWorkerAttemptSettingsHandoff.AutomaticMode);
        using var gate = new SemaphoreSlim(1, 1);
        var request = CreateV4ExecutionRequest(
            context,
            fixture,
            "v4-session-failure",
            fixture.LogicalPath,
            settings) with
        {
            CapacityFault = new YamlProvider.DocumentRangeV4CapacityFaultInjection(
                YamlProvider.DocumentRangeV4CapacityFaultPoint.WorkerExecution,
                WorkerIndex: 0)
        };
        var route = await new IndexWorkerDocumentRangeV4Executor(gate).ExecuteAsync(
            request,
            CancellationToken.None).ConfigureAwait(false);
        var receipt = route.Execution?.Receipt ?? throw new InvalidOperationException(
            "The session-failure fixture returned no execution receipt.");
        Require(
            route.ParallelAttemptAdmitted && !route.Success &&
            !route.OrdinaryRouteSelected && route.ParserFallbackCount == 0 &&
            route.FailureCode == YamlProvider.DocumentRangeV4CapacityCodes.WorkerExecutionFailed &&
            !receipt.Success && receipt.CommittedFactCount == 0 &&
            receipt.AllOrZeroCommit && !receipt.ProvisionalResultDiscarded &&
            receipt.Admission.Rollback.Completed &&
            receipt.Admission.FallbackCount == 0 &&
            receipt.Admission.TerminalOwnership.Balanced &&
            receipt.Admission.LifecycleValid,
            "A v4 execution failure did not fully roll back without Parser fallback.");
        RequireV4FixtureUnchanged(fixture);
    }

    private static async Task V4SummaryBoundedAsync(IndexWorkerContractContext context)
    {
        var fixture = CreateV4GeneratedFixture(
            context,
            "v4-summary-bounded",
            withCuts: true);
        var active = CreateGeneratedV4Profile(
            fixture.SourceLength + 1,
            profileEpoch: 13);
        var settings = CreateGeneratedV4Settings(
            active,
            IndexWorkerAttemptSettingsHandoff.AutomaticMode);
        using var gate = new SemaphoreSlim(1, 1);
        var ordinary = await new IndexWorkerDocumentRangeV4Executor(gate).ExecuteAsync(
            CreateV4ExecutionRequest(
                context,
                fixture,
                "v4-summary-probe",
                fixture.LogicalPath,
                settings),
            CancellationToken.None).ConfigureAwait(false);
        const int decisionCount = 2000;
        var first = new IndexWorkerV4ReceiptStore(
            context.Paths,
            new IndexWorkerPaths(context.Paths, "v4-summary-forward"),
            settings);
        var second = new IndexWorkerV4ReceiptStore(
            context.Paths,
            new IndexWorkerPaths(context.Paths, "v4-summary-reverse"),
            settings);
        first.PrepareForRun();
        second.PrepareForRun();
        for (var index = 0; index < decisionCount; index++)
        {
            first.RecordDecision(
                $"Assets/Generated/Scene{index:D4}.unity",
                fixture.SourceGuid,
                ordinary);
        }
        for (var index = decisionCount - 1; index >= 0; index--)
        {
            second.RecordDecision(
                $"Assets/Generated/Scene{index:D4}.unity",
                fixture.SourceGuid,
                ordinary);
        }

        var forward = first.Snapshot();
        var reverse = second.Snapshot();
        Require(
            forward.Complete && reverse.Complete &&
            forward.RoutingDecisionCount == decisionCount &&
            forward.OrdinaryRouteCount == decisionCount &&
            forward.DetailedReceiptCount == 0 &&
            forward.DecisionCounts.Count == 1 &&
            forward.DecisionSetSha256 == reverse.DecisionSetSha256 &&
            IndexWorkerV4ReceiptStore.SerializeSummary(forward).Length < 4096 &&
            !Directory.Exists(new IndexWorkerPaths(
                context.Paths,
                "v4-summary-forward").V4AttemptReceiptRoot),
            "The v4 routing summary grew with manifest size or depended on execution order.");
        RequireV4FixtureUnchanged(fixture);
    }

    private static async Task StatusObserversAllowReplaceAsync(
        IndexWorkerContractContext context)
    {
        var statusPath = new IndexWorkerPaths(
            context.Paths,
            "worker-status-sharing").StatusPath;
        var status = new IndexWorkerStatus(
            IndexWorkerStatus.ExpectedSchema,
            "worker-status-sharing",
            "c9eb7512-fcf6-475f-b526-b69714828d75",
            Environment.ProcessId,
            DateTime.UtcNow.Ticks,
            "building_candidate",
            HeartbeatSequence: 1,
            DateTimeOffset.Parse("2026-08-07T00:00:00Z"),
            ProcessedRecords: 0,
            TotalRecords: 1,
            CancellationRequested: false);
        IndexWorkerProtocol.WriteStatus(context.Paths, statusPath, status);

        using var stop = new CancellationTokenSource();
        var successfulReads = 0;
        var readers = Enumerable.Range(0, 4)
            .Select(_ => Task.Run(() =>
            {
                while (!stop.IsCancellationRequested)
                {
                    try
                    {
                        IndexWorkerProtocol.ReadStatus(context.Paths, statusPath);
                        Interlocked.Increment(ref successfulReads);
                    }
                    catch (ProjectServiceContractException)
                    {
                    }
                    catch (IOException)
                    {
                    }
                }
            }))
            .ToArray();

        try
        {
            for (var sequence = 2; sequence <= 129; sequence++)
            {
                IndexWorkerProtocol.WriteStatus(
                    context.Paths,
                    statusPath,
                    status with { HeartbeatSequence = sequence });
            }
        }
        finally
        {
            stop.Cancel();
            await Task.WhenAll(readers).ConfigureAwait(false);
        }

        Task blockedReplacement;
        using (var observer = new FileStream(
            statusPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite))
        {
            using var started = new ManualResetEventSlim();
            blockedReplacement = Task.Run(() =>
            {
                started.Set();
                IndexWorkerProtocol.WriteStatus(
                    context.Paths,
                    statusPath,
                    status with { HeartbeatSequence = 130 });
            });
            Require(
                started.Wait(TimeSpan.FromSeconds(5)),
                "The incompatible status observer fixture did not start its replacement attempt.");
            await Task.Delay(TimeSpan.FromMilliseconds(50)).ConfigureAwait(false);
        }
        await blockedReplacement.ConfigureAwait(false);

        var final = IndexWorkerProtocol.ReadStatus(context.Paths, statusPath);
        Require(
            final.HeartbeatSequence == 130 &&
            Volatile.Read(ref successfulReads) > 0,
            "Status observation blocked atomic heartbeat replacement or lost the terminal value.");
    }

    private static Task HeartbeatCoalescesDurablePublicationAsync(
        IndexWorkerContractContext context)
    {
        var timerFactory = new ManualIndexWorkerHeartbeatTimerFactory();
        var published = new List<IndexWorkerStatus>();
        var timestamp = DateTimeOffset.Parse("2026-08-11T00:00:00Z");
        using var phasePublicationEntered = new ManualResetEventSlim();
        using var releasePhasePublication = new ManualResetEventSlim();
        var heartbeat = new IndexWorkerHeartbeat(
            context.Paths,
            new IndexWorkerPaths(context.Paths, "heartbeat-coalescing").StatusPath,
            "heartbeat-coalescing",
            totalRecords: 64,
            intervalMilliseconds: 50,
            durablePublisher: status =>
            {
                if (status.Phase == "building_candidate" && !status.CancellationRequested)
                {
                    phasePublicationEntered.Set();
                    if (!releasePhasePublication.Wait(TimeSpan.FromSeconds(5)))
                    {
                        throw new TimeoutException(
                            "The controlled phase publication was not released.");
                    }
                }

                published.Add(status);
            },
            timerFactory: timerFactory,
            utcNow: () =>
            {
                timestamp = timestamp.AddSeconds(1);
                return timestamp;
            });
        try
        {
            for (var processed = 1; processed <= 32; processed++)
            {
                heartbeat.Update("starting", processed, cancelled: false);
            }

            heartbeat.Update("starting", 8, cancelled: false);
            var beforeTick = heartbeat.CaptureMetrics();
            Require(
                published.Count == 1 &&
                beforeTick.Sequence == 1 &&
                beforeTick.DurableWriteCount == 1 &&
                beforeTick.UpdateCount == 33 &&
                beforeTick.ProcessedRecords == 32,
                "Same-phase progress updates performed durable heartbeat writes.");

            timerFactory.Pulse();
            var phasePublication = Task.Run(() =>
                heartbeat.Update("building_candidate", 33, cancelled: false));
            try
            {
                Require(
                    phasePublicationEntered.Wait(TimeSpan.FromSeconds(5)),
                    "The controlled phase publication did not start.");
                timerFactory.Pulse();
                Require(
                    published.Count == 2,
                    "A periodic tick queued a duplicate write behind a phase publication.");
            }
            finally
            {
                releasePhasePublication.Set();
            }

            phasePublication.GetAwaiter().GetResult();
            heartbeat.Update("building_candidate", 40, cancelled: false);
            heartbeat.MarkCancellationRequested();
            heartbeat.MarkCancellationRequested();
            heartbeat.Update("cancelled", 39, cancelled: true);

            var terminal = heartbeat.CaptureMetrics();
            Require(
                published.Count == 5 &&
                terminal.Sequence == 5 &&
                terminal.DurableWriteCount == 5 &&
                terminal.UpdateCount == 36 &&
                terminal.ProcessedRecords == 40,
                "Periodic, phase, cancellation, or terminal publication was lost or duplicated.");
            Require(
                published.Select(value => value.HeartbeatSequence)
                    .SequenceEqual(Enumerable.Range(1, 5).Select(value => (long)value)) &&
                published.Select(value => value.ProcessedRecords)
                    .SequenceEqual(new long[] { 0, 32, 33, 40, 40 }) &&
                published[0].Phase == "starting" &&
                published[1].Phase == "starting" &&
                published[2].Phase == "building_candidate" &&
                published[3].CancellationRequested &&
                published[4].Phase == "cancelled" &&
                published[4].CancellationRequested,
                "Durable heartbeat snapshots were not strictly monotonic state publications.");
        }
        finally
        {
            heartbeat.Dispose();
        }

        timerFactory.Pulse();
        Require(published.Count == 5, "A disposed heartbeat published another snapshot.");
        return Task.CompletedTask;
    }

    private static Task RuntimePerformanceMetricsAreMonotonicAsync(
        IndexWorkerContractContext context)
    {
        _ = context;
        var metrics = new IndexWorkerRuntimeMetrics();
        var snapshots = new List<IndexWorkerRuntimeMetricsSnapshot> { metrics.Capture() };

        metrics.RecordOrdinaryProviderAttemptStarted();
        snapshots.Add(metrics.Capture());
        metrics.RecordOrdinaryProviderSourceRead(bytes: 11, microseconds: 3);
        metrics.RecordOrdinaryProviderBridgePublication(microseconds: 2);
        metrics.RecordOrdinaryProviderExecution(microseconds: 9);
        snapshots.Add(metrics.Capture());
        metrics.RecordOrdinaryProviderAttemptStarted();
        metrics.RecordOrdinaryProviderSourceRead(bytes: 13, microseconds: 4);
        metrics.RecordOrdinaryProviderBridgePublication(microseconds: 3);
        metrics.RecordOrdinaryProviderExecution(microseconds: 12);
        snapshots.Add(metrics.Capture());

        for (var index = 1; index < snapshots.Count; index++)
        {
            var before = snapshots[index - 1];
            var after = snapshots[index];
            Require(
                after.OrdinaryProviderAttemptCount >= before.OrdinaryProviderAttemptCount &&
                after.OrdinaryProviderSourceReadBytes >= before.OrdinaryProviderSourceReadBytes &&
                after.OrdinaryProviderSourceReadMicroseconds >=
                    before.OrdinaryProviderSourceReadMicroseconds &&
                after.OrdinaryProviderExecutionMicroseconds >=
                    before.OrdinaryProviderExecutionMicroseconds &&
                after.OrdinaryProviderBridgePublicationMicroseconds >=
                    before.OrdinaryProviderBridgePublicationMicroseconds,
                "Ordinary Provider running performance observations regressed.");
        }

        var completed = snapshots[^1];
        var performance = completed.ToPerformance(new IndexWorkerHeartbeatMetrics(0, 0, 0, 0, 0));
        performance.Validate();
        Require(
            performance.OrdinaryProviderAttemptCount == 2 &&
            performance.OrdinaryProviderSourceReadBytes == 24 &&
            performance.OrdinaryProviderSourceReadMicroseconds == 7 &&
            performance.OrdinaryProviderExecutionMicroseconds == 21 &&
            performance.OrdinaryProviderBridgePublicationMicroseconds == 5,
            "Ordinary Provider performance totals did not preserve deterministic partial attempts.");
        return Task.CompletedTask;
    }

    private static Task ResultV3VersionBoundaryIsStrictAsync(
        IndexWorkerContractContext context)
    {
        var paths = new IndexWorkerPaths(context.Paths, "result-codec");
        var result = ProductionIndexJob.Failed(
            "synthetic_failure",
            "Synthetic terminal result for codec validation.",
            cancelled: false) with
        {
            JobId = "result-codec",
            ProviderAttemptCount = 1,
            HeartbeatSequence = 2,
            Performance = IndexWorkerPerformanceMetrics.Empty() with
            {
                StableReaderSourceReadBytes = 17,
                OrdinaryProviderSourceReadBytes = 5,
                OrdinaryProviderSourceReadMicroseconds = 2,
                OrdinaryProviderAttemptCount = 1,
                OrdinaryProviderExecutionMicroseconds = 11,
                OrdinaryProviderBridgePublicationMicroseconds = 3,
                AggregatorWriterOperationCount = 3,
                AggregatorTransactionCount = 2,
                AggregatorCommitCount = 2,
                HeartbeatUpdateCount = 1,
                HeartbeatDurableWriteCount = 2
            }
        };
        IndexWorkerProtocol.WriteResult(context.Paths, paths.ResultPath, result);
        var decoded = IndexWorkerProtocol.ReadResult(context.Paths, paths.ResultPath);
        Require(
            decoded.Schema == IndexWorkerResult.ExpectedSchema &&
            decoded.FailureCode == result.FailureCode &&
            decoded.ProcessedRecordCount == result.ProcessedRecordCount &&
            decoded.Performance == result.Performance,
            "Result-v3 codec changed an existing field or lost required performance metrics.");

        var heartbeatMismatch = RequireThrows<ProjectServiceContractException>(
            () => (result with { HeartbeatSequence = 1 }).Validate());
        Require(
            heartbeatMismatch.Code == "index_worker_result_invalid",
            "Result-v3 accepted a heartbeat sequence that was not a durable publication count.");

        var legacy = JsonNode.Parse(File.ReadAllText(paths.ResultPath, Encoding.UTF8))?.AsObject()
            ?? throw new InvalidOperationException("Result-v3 codec fixture was not a JSON object.");
        legacy["schema"] = IndexWorkerResult.PreviousSchema;
        legacy.Remove("performance");
        var legacyPath = new IndexWorkerPaths(context.Paths, "result-v2-legacy").ResultPath;
        File.WriteAllText(
            legacyPath,
            legacy.ToJsonString() + "\n",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true));
        var legacyFailure = RequireThrows<ProjectServiceContractException>(
            () => IndexWorkerProtocol.ReadResult(context.Paths, legacyPath));
        Require(
            legacyFailure.Code == "index_worker_control_noncanonical",
            "A historical result-v2 payload was silently reinterpreted as result-v3.");

        var missingMetric = JsonNode.Parse(File.ReadAllText(paths.ResultPath, Encoding.UTF8))?.AsObject()
            ?? throw new InvalidOperationException("Result-v3 missing-metric fixture was invalid.");
        missingMetric["performance"]!.AsObject()
            .Remove("ordinary_provider_execution_microseconds");
        var missingMetricPath = new IndexWorkerPaths(
            context.Paths,
            "result-v3-missing-metric").ResultPath;
        File.WriteAllText(
            missingMetricPath,
            missingMetric.ToJsonString() + "\n",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true));
        var missingMetricFailure = RequireThrows<ProjectServiceContractException>(
            () => IndexWorkerProtocol.ReadResult(context.Paths, missingMetricPath));
        Require(
            missingMetricFailure.Code == "index_worker_control_noncanonical",
            "Result-v3 accepted a missing required ordinary Provider metric.");

        var overlapFailure = RequireThrows<ProjectServiceContractException>(() =>
            (result with
            {
                Performance = result.Performance with
                {
                    OrdinaryProviderExecutionMicroseconds = 4
                }
            }).Validate());
        Require(
            overlapFailure.Code == "index_worker_performance_invalid",
            "Result-v3 accepted source-read plus bridge time above Provider execution time.");

        var attemptBoundaryFailure = RequireThrows<ProjectServiceContractException>(() =>
            (result with { ProviderAttemptCount = 0 }).Validate());
        Require(
            attemptBoundaryFailure.Code == "index_worker_result_invalid",
            "Result-v3 accepted more ordinary attempts than all Provider attempts.");

        var unknown = JsonNode.Parse(File.ReadAllText(paths.ResultPath, Encoding.UTF8))?.AsObject()
            ?? throw new InvalidOperationException("Result-v3 unknown-member fixture was invalid.");
        unknown["unexpected_metric"] = 1;
        var unknownPath = new IndexWorkerPaths(context.Paths, "result-v3-unknown").ResultPath;
        File.WriteAllText(
            unknownPath,
            unknown.ToJsonString() + "\n",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true));
        var unknownFailure = RequireThrows<ProjectServiceContractException>(
            () => IndexWorkerProtocol.ReadResult(context.Paths, unknownPath));
        Require(
            unknownFailure.Code == "index_worker_control_json_invalid",
            "Result-v3 accepted an unknown member.");
        return Task.CompletedTask;
    }

    private static async Task FirstPublicationAsync(IndexWorkerContractContext context)
    {
        context.InitializeCorpus();
        context.Manifest = context.PublishManifest("manifest-first");
        var request = context.CreateRequest(
            "worker-first",
            context.Manifest,
            context.DefaultLimits());
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        Require(
            result.Published &&
            result.State == IndexWorkerTerminalState.Published &&
            result.CandidateStatus == "valid_complete" &&
            result.ManifestRecordCount == context.Manifest.Descriptor.RecordCount &&
            result.ProcessedRecordCount == context.Manifest.Descriptor.RecordCount &&
            result.IdentityCount == context.Manifest.Descriptor.IndexedRecordCount &&
            result.ProviderAttemptCount >= 8 &&
            result.FactCount >= 8 &&
            result.MaximumParserConcurrency is >= 1 and <= 2 &&
            result.AggregatorWriterLoopCount == 1 &&
            result.AggregatorWriterConnectionCount == 1 &&
            result.AggregatorQueueHighWater <= 2 &&
            result.HeartbeatSequence >= 4 &&
            result.Performance.StableReaderSourceReadBytes == 0 &&
            result.Performance.StableReaderMetaReadBytes > 0 &&
            result.Performance.OrdinaryProviderSourceReadBytes > 0 &&
            result.Performance.OrdinaryProviderAttemptCount > 0 &&
            result.Performance.OrdinaryProviderAttemptCount <= result.ProviderAttemptCount &&
            result.Performance.OrdinaryProviderExecutionMicroseconds >=
                result.Performance.OrdinaryProviderSourceReadMicroseconds +
                result.Performance.OrdinaryProviderBridgePublicationMicroseconds &&
            result.Performance.AggregatorWriterOperationCount > 0 &&
            result.Performance.AggregatorWriterOperationMicroseconds >= 0 &&
            result.Performance.AggregatorTransactionCount > 0 &&
            result.Performance.AggregatorCommitCount ==
                result.Performance.AggregatorTransactionCount &&
            result.Performance.HeartbeatUpdateCount > 0 &&
            result.Performance.HeartbeatDurableWriteCount == result.HeartbeatSequence,
            "First external Worker publication did not preserve the bounded pipeline contract.");
        var publisher = context.CreatePublisher();
        var active = publisher.ReadActive() ?? throw new InvalidOperationException(
            "First Worker did not publish an active generation.");
        Require(active.Generation == request.Generation,
            "First Worker active generation identity changed.");
        var inspected = Aggregator.AggregatorDatabase.Inspect(active.DatabasePath);
        Require(
            inspected.AssetCount == result.IdentityCount &&
            inspected.ProvisionalFactCount == 0 &&
            inspected.IntegrityResults.SequenceEqual(new[] { "ok" }),
            "First Worker published an invalid or provisional SQLite generation.");
        context.Active = active;
        context.FirstResult = result;
        context.WorkerProcesses++;
    }

    private static async Task ReplacementKeepsOldReaderPinnedAsync(
        IndexWorkerContractContext context)
    {
        var oldActive = context.Active ?? throw new InvalidOperationException(
            "Replacement fixture requires the first active generation.");
        context.PinnedReader = OpenPinnedReader(oldActive.DatabasePath);
        var oldCount = ReadAssetCount(context.PinnedReader);
        context.AppendMaterialComment();
        context.Manifest = context.PublishManifest("manifest-replacement");
        var request = context.CreateRequest(
            "worker-replacement",
            context.Manifest,
            context.DefaultLimits());
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var active = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Replacement Worker removed the active generation.");
        var pinnedCountAfterSwitch = ReadAssetCount(context.PinnedReader);
        Require(
            result.Published &&
            result.ActiveGenerationBefore == oldActive.Generation &&
            result.ActiveGenerationAfter == request.Generation &&
            active.Generation == request.Generation &&
            active.Generation != oldActive.Generation &&
            oldCount == pinnedCountAfterSwitch &&
            File.Exists(oldActive.DatabasePath),
            "Replacement publication did not keep the old read-only generation pinned.");
        context.OldReaderPinned = true;
        context.Active = active;
        context.ReplacementResult = result;
        context.WorkerProcesses++;
    }

    private static async Task OneWorkerLaunchGateAndCancellationAsync(
        IndexWorkerContractContext context)
    {
        var active = context.Active ?? throw new InvalidOperationException(
            "Cancellation fixture requires an active generation.");
        var slowRequest = context.CreateRequest(
            "worker-cancel",
            context.Manifest!,
            context.DefaultLimits() with { ArtificialFileDelayMilliseconds = 250 });
        using var cancellation = new CancellationTokenSource();
        var running = context.Launcher.ExecuteAsync(slowRequest, cancellation.Token);
        await WaitForPhaseAsync(
            context.Paths,
            new IndexWorkerPaths(context.Paths, slowRequest.JobId).StatusPath,
            "building_candidate",
            TimeSpan.FromSeconds(10)).ConfigureAwait(false);
        await WaitForProcessedRecordsAsync(
            context.Paths,
            new IndexWorkerPaths(context.Paths, slowRequest.JobId).StatusPath,
            minimumProcessedRecords: 1,
            TimeSpan.FromSeconds(10)).ConfigureAwait(false);
        var secondRequest = context.CreateRequest(
            "worker-overlap",
            context.Manifest!,
            context.DefaultLimits());
        var exception = await RequireThrowsAsync<IndexWorkerContractException>(
            () => context.Launcher.ExecuteAsync(secondRequest)).ConfigureAwait(false);
        Require(exception.Code == "index_worker_launch_locked",
            "Concurrent Worker launch used the wrong failure classification.");
        cancellation.Cancel();
        var cancelled = await running.ConfigureAwait(false);
        var after = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Cancellation removed the active generation.");
        Require(
            cancelled.State == IndexWorkerTerminalState.Cancelled &&
            !cancelled.Published &&
            cancelled.FailureCode == "cancelled" &&
            cancelled.ActiveGenerationBefore == active.Generation &&
            cancelled.ActiveGenerationAfter == active.Generation &&
            cancelled.ProcessedRecordCount > 0 &&
            cancelled.ProcessedRecordCount < cancelled.ManifestRecordCount &&
            cancelled.IdentityCount >= cancelled.ProcessedRecordCount &&
            cancelled.MaximumParserConcurrency > 0 &&
            cancelled.AggregatorWriterLoopCount == 1 &&
            cancelled.AggregatorWriterConnectionCount == 1 &&
            cancelled.AggregatorQueueHighWater > 0 &&
            cancelled.Performance.StableReaderSourceReadBytes == 0 &&
            cancelled.Performance.StableReaderMetaReadBytes > 0 &&
            cancelled.Performance.OrdinaryProviderAttemptCount > 0 &&
            cancelled.Performance.OrdinaryProviderAttemptCount <= cancelled.ProviderAttemptCount &&
            cancelled.Performance.OrdinaryProviderExecutionMicroseconds >=
                cancelled.Performance.OrdinaryProviderSourceReadMicroseconds +
                cancelled.Performance.OrdinaryProviderBridgePublicationMicroseconds &&
            cancelled.Performance.AggregatorWriterOperationCount >= cancelled.IdentityCount &&
            cancelled.Performance.HeartbeatUpdateCount > 0 &&
            cancelled.Performance.HeartbeatDurableWriteCount == cancelled.HeartbeatSequence &&
            after.Generation == active.Generation,
            "Cancellation exposed a candidate or changed the active generation.");
        context.CancellationPreserved = true;
        context.MaximumConcurrentWorkers = 1;
        context.WorkerProcesses++;
    }

    private static async Task HardPressurePreservesActiveAsync(
        IndexWorkerContractContext context)
    {
        var active = context.Active ?? throw new InvalidOperationException(
            "Pressure fixture requires an active generation.");
        var request = context.CreateRequest(
            "worker-pressure",
            context.Manifest!,
            context.DefaultLimits() with
            {
                MaximumInputBytes = 1,
                MaximumSourceBytes = 1
            });
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var after = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Hard pressure removed the active generation.");
        Require(
            !result.Published &&
            result.State == IndexWorkerTerminalState.Failed &&
            result.FailureCode == "resource_input_bytes" &&
            result.ActiveGenerationBefore == active.Generation &&
            result.ActiveGenerationAfter == active.Generation &&
            after.Generation == active.Generation,
            "Hard pressure did not roll back before active publication.");
        context.HardPressurePreserved = true;
        context.WorkerProcesses++;
    }

    private static async Task SingleSourcePressurePreservesActiveAsync(
        IndexWorkerContractContext context)
    {
        var active = context.Active ?? throw new InvalidOperationException(
            "Single-source pressure fixture requires an active generation.");
        var request = context.CreateRequest(
            "worker-source-pressure",
            context.Manifest!,
            context.DefaultLimits() with { MaximumSourceBytes = 1 });
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var after = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Single-source pressure removed the active generation.");
        Require(
            !result.Published &&
            result.State == IndexWorkerTerminalState.Failed &&
            result.FailureCode == "resource_source_bytes" &&
            result.ActiveGenerationBefore == active.Generation &&
            result.ActiveGenerationAfter == active.Generation &&
            after.Generation == active.Generation,
            "Single-source pressure did not fail before publication.");
        context.WorkerProcesses++;
    }

    private static async Task CandidateDatabasePressurePreservesActiveAsync(
        IndexWorkerContractContext context)
    {
        var active = context.Active ?? throw new InvalidOperationException(
            "Candidate database pressure fixture requires an active generation.");
        var request = context.CreateRequest(
            "worker-database-pressure",
            context.Manifest!,
            context.DefaultLimits() with { MaximumCandidateDatabaseBytes = 1 });
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var workerStatus = IndexWorkerProtocol.ReadStatus(
            context.Paths,
            new IndexWorkerPaths(context.Paths, request.JobId).StatusPath);
        var after = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Candidate database pressure removed the active generation.");
        Require(
            !result.Published &&
            result.State == IndexWorkerTerminalState.Failed &&
            result.FailureCode == "resource_candidate_database" &&
            result.ActiveGenerationBefore == active.Generation &&
            result.ActiveGenerationAfter == active.Generation &&
            workerStatus.CancellationRequested &&
            after.Generation == active.Generation,
            "Candidate database pressure did not signal cancellation before publication.");
        context.WorkerProcesses++;
    }

    private static async Task LaunchDiskGatePreventsWorkerStartAsync(
        IndexWorkerContractContext context)
    {
        var active = context.Active ?? throw new InvalidOperationException(
            "Launch disk fixture requires an active generation.");
        var request = context.CreateRequest(
            "worker-launch-disk",
            context.Manifest!,
            context.DefaultLimits() with { MinimumLaunchDiskBytes = long.MaxValue });
        var paths = new IndexWorkerPaths(context.Paths, request.JobId);
        var exception = await RequireThrowsAsync<IndexWorkerContractException>(
            () => context.Launcher.ExecuteAsync(request)).ConfigureAwait(false);
        var after = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Launch disk refusal removed the active generation.");
        Require(
            exception.Code == "resource_launch_disk" &&
            !File.Exists(paths.RequestPath) &&
            !File.Exists(paths.ResultPath) &&
            after.Generation == active.Generation,
            "Launch disk pressure started or persisted Worker control state.");
    }

    private static Task PeriodicGuardSamplesResourcesAsync(IndexWorkerContractContext context)
    {
        var candidatePath = new IndexWorkerPaths(
            context.Paths,
            "worker-resource-samples").CandidateDatabasePath;
        using (var workingSet = new IndexWorkerResourceGuard(
            context.DefaultLimits() with { MaximumWorkingSetBytes = 1 },
            candidatePath,
            CancellationToken.None))
        {
            Require(
                workingSet.TryGetFailure(out var failure) &&
                failure.Code == "resource_working_set",
                "Periodic guard did not enforce the Worker Working Set ceiling.");
        }

        using (var memory = new IndexWorkerResourceGuard(
            context.DefaultLimits() with
            {
                MaximumWorkingSetBytes = long.MaxValue,
                MinimumAvailableMemoryBytes = long.MaxValue
            },
            candidatePath,
            CancellationToken.None))
        {
            Require(
                memory.TryGetFailure(out var failure) &&
                failure.Code == "resource_available_memory",
                "Periodic guard did not enforce the protected memory reserve.");
        }

        using (var disk = new IndexWorkerResourceGuard(
            context.DefaultLimits() with
            {
                MaximumWorkingSetBytes = long.MaxValue,
                MinimumAvailableDiskBytes = long.MaxValue
            },
            candidatePath,
            CancellationToken.None))
        {
            Require(
                disk.TryGetFailure(out var failure) &&
                failure.Code == "resource_available_disk",
                "Periodic guard did not enforce the protected disk reserve.");
        }

        return Task.CompletedTask;
    }

    private static Task CpuAndCancellationWindowsAreExactAsync(
        IndexWorkerContractContext context)
    {
        _ = context;
        var atLimit = new IndexWorkerCpuWindow(30_000, 2_500);
        Require(!atLimit.Observe(0, TimeSpan.Zero),
            "CPU window failed before a complete observation period.");
        Require(!atLimit.Observe(29_999, TimeSpan.FromMilliseconds(75_000)),
            "CPU window failed on a partial observation period.");
        Require(!atLimit.Observe(30_000, TimeSpan.FromMilliseconds(75_000)),
            "CPU window rejected the exact 2.5-core boundary.");

        var exceeded = new IndexWorkerCpuWindow(30_000, 2_500);
        Require(!exceeded.Observe(0, TimeSpan.Zero),
            "CPU pressure fixture failed at its baseline.");
        Require(exceeded.Observe(30_000, TimeSpan.FromMilliseconds(75_001)),
            "CPU window did not reject sustained usage above 2.5 cores.");

        var early = new IndexWorkerCancellationDeadline(15_000);
        Require(
            early.Observe(cancellationRequested: true, elapsedLimitReached: false, 125) &&
            early.SignalledAtMilliseconds == 125 &&
            !early.IsExpired(15_124) &&
            early.IsExpired(15_125) &&
            !early.Observe(cancellationRequested: true, elapsedLimitReached: true, 15_125),
            "Early cancellation did not receive one independent 15-second grace period.");
        var elapsed = new IndexWorkerCancellationDeadline(15_000);
        Require(
            elapsed.Observe(cancellationRequested: false, elapsedLimitReached: true, 900_000) &&
            !elapsed.IsExpired(914_999) &&
            elapsed.IsExpired(915_000),
            "Elapsed cancellation did not receive the locked 15-second grace period.");
        return Task.CompletedTask;
    }

    private static async Task SceneFileTimeoutPublishesDegradedAsync(
        IndexWorkerContractContext context)
    {
        const string logicalPath = "Assets/Timeout/slow-scene.unity";
        context.AddStandaloneAsset(
            logicalPath,
            "a1000000000000000000000000000001",
            "yaml_candidate",
            "--- !u!1 &1\nGameObject:\n  m_Name: SlowScene\n");
        var manifest = context.PublishManifest(
            "manifest-scene-timeout",
            new[] { logicalPath });
        var request = context.CreateRequest(
            "worker-scene-timeout",
            manifest,
            context.DefaultLimits() with { YamlFileTimeoutMilliseconds = 25 });
        request = EnableSyntheticYamlTimeout(request, delayMilliseconds: 250);
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var active = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Scene timeout did not publish an active degraded generation.");
        var inspected = Aggregator.AggregatorDatabase.Inspect(active.DatabasePath);
        var attempt = inspected.Attempts.Single(value => value.SourcePath == logicalPath);
        Require(
            result.Published &&
            result.State == IndexWorkerTerminalState.Published &&
            result.CandidateStatus == "valid_degraded" &&
            active.Generation == request.Generation &&
            inspected.CandidateStatus == "valid_degraded" &&
            inspected.ProvisionalFactCount == 0 &&
            attempt.AttemptClass == "unity_yaml_scene" &&
            attempt.Provider == "unity_yaml_v1" &&
            attempt.State == "cancelled" &&
            attempt.FailureCode == "file_timeout" &&
            attempt.ElapsedMilliseconds > 0 &&
            attempt.SourceBytesRead == new FileInfo(
                context.GetAssetPhysicalPath(logicalPath)).Length &&
            attempt.DiagnosticCount == 0 &&
            attempt.CommittedFactCount == 0 &&
            result.Performance.OrdinaryProviderAttemptCount == 1 &&
            result.Performance.OrdinaryProviderExecutionMicroseconds > 0 &&
            result.Performance.OrdinaryProviderExecutionMicroseconds >=
                result.Performance.OrdinaryProviderSourceReadMicroseconds +
                result.Performance.OrdinaryProviderBridgePublicationMicroseconds,
            "Scene file timeout did not publish only the allowlisted degraded evidence.");
        context.SceneTimeoutActive = active;
        context.Active = active;
        context.WorkerProcesses++;
    }

    private static Task TimedOutSceneCommitsZeroFactsAsync(
        IndexWorkerContractContext context)
    {
        const string logicalPath = "Assets/Timeout/slow-scene.unity";
        var active = context.SceneTimeoutActive ?? throw new InvalidOperationException(
            "Zero-commit fixture requires the degraded scene generation.");
        var inspected = Aggregator.AggregatorDatabase.Inspect(active.DatabasePath);
        var attempt = inspected.Attempts.Single(value => value.SourcePath == logicalPath);
        Require(
            attempt.ProvisionalFactCount == 0 &&
            attempt.CommittedFactCount == 0 &&
            inspected.ProvisionalFactCount == 0 &&
            inspected.Evidence.All(value => value.SourcePath != logicalPath),
            "Timed-out scene retained provisional or committed Facts.");
        return Task.CompletedTask;
    }

    private static async Task NonSceneFileTimeoutPreservesActiveAsync(
        IndexWorkerContractContext context)
    {
        const string logicalPath = "Assets/Timeout/slow-prefab.prefab";
        var active = context.SceneTimeoutActive ?? throw new InvalidOperationException(
            "Non-scene timeout fixture requires an active generation.");
        context.AddStandaloneAsset(
            logicalPath,
            "a2000000000000000000000000000002",
            "yaml_candidate",
            "--- !u!1 &1\nGameObject:\n  m_Name: SlowPrefab\n");
        var manifest = context.PublishManifest(
            "manifest-prefab-timeout",
            new[] { logicalPath });
        var request = context.CreateRequest(
            "worker-prefab-timeout",
            manifest,
            context.DefaultLimits() with { YamlFileTimeoutMilliseconds = 25 });
        request = EnableSyntheticYamlTimeout(request, delayMilliseconds: 250);
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var after = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Non-scene timeout removed the active generation.");
        Require(
            !result.Published &&
            result.State == IndexWorkerTerminalState.Failed &&
            result.FailureCode == "unity_yaml_file_timeout" &&
            result.ActiveGenerationBefore == active.Generation &&
            result.ActiveGenerationAfter == active.Generation &&
            after.Generation == active.Generation,
            "Non-scene file timeout did not fail closed and preserve the active generation.");
        context.WorkerProcesses++;
    }

    private static async Task NonTimeoutSceneFailurePreservesActiveAsync(
        IndexWorkerContractContext context)
    {
        const string logicalPath = "Assets/Timeout/invalid-scene.unity";
        var active = context.SceneTimeoutActive ?? throw new InvalidOperationException(
            "Scene failure fixture requires an active generation.");
        context.AddStandaloneAsset(
            logicalPath,
            "a3000000000000000000000000000003",
            "yaml_candidate",
            "--- !u!1 &1\nGameObject:\n  m_Name: [unterminated\n");
        var manifest = context.PublishManifest(
            "manifest-invalid-scene",
            new[] { logicalPath });
        var request = context.CreateRequest(
            "worker-invalid-scene",
            manifest,
            context.DefaultLimits() with { YamlFileTimeoutMilliseconds = 5_000 }) with
        {
            RequireCompleteCandidate = false
        };
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var after = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Non-timeout scene failure removed the active generation.");
        Require(
            !result.Published &&
            result.State == IndexWorkerTerminalState.Failed &&
            result.FailureCode == "unity_yaml_yaml_syntax_error" &&
            result.ActiveGenerationBefore == active.Generation &&
            result.ActiveGenerationAfter == active.Generation &&
            after.Generation == active.Generation,
            "Non-timeout scene failure did not fail closed and preserve the active generation.");
        context.WorkerProcesses++;
    }

    private static async Task MetaProviderFailurePreservesActiveAsync(
        IndexWorkerContractContext context)
    {
        const string logicalPath = "Assets/Timeout/meta-limit.fbx";
        var active = context.SceneTimeoutActive ?? throw new InvalidOperationException(
            "Meta Provider failure fixture requires an active generation.");
        context.AddMetaLimitAsset(
            logicalPath,
            "a4000000000000000000000000000004",
            "a5000000000000000000000000000005");
        var manifest = context.PublishManifest(
            "manifest-meta-limit",
            new[] { logicalPath });
        var request = context.CreateRequest(
            "worker-meta-limit",
            manifest,
            context.DefaultLimits() with { MaximumFactBytesPerBatch = 1024 });
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var after = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Meta Provider failure removed the active generation.");
        Require(
            !result.Published &&
            result.State == IndexWorkerTerminalState.Failed &&
            result.FailureCode == "meta_yaml_meta_fact_limit" &&
            result.ActiveGenerationBefore == active.Generation &&
            result.ActiveGenerationAfter == active.Generation &&
            after.Generation == active.Generation,
            "Meta Provider failure did not fail closed and preserve the active generation.");
        context.WorkerProcesses++;
    }

    private static IndexWorkerRequest EnableSyntheticYamlTimeout(
        IndexWorkerRequest request,
        int delayMilliseconds,
        bool allowDegraded = true)
    {
        return request with
        {
            SourceRoots = request.SourceRoots
                .Select(value => value with
                {
                    SyntheticYamlReadDelayMilliseconds = delayMilliseconds
                })
                .ToArray(),
            RequireCompleteCandidate = allowDegraded
                ? false
                : request.RequireCompleteCandidate
        };
    }

    private static async Task ManifestReceiptMismatchAsync(
        IndexWorkerContractContext context)
    {
        var active = context.Active ?? throw new InvalidOperationException(
            "Manifest mismatch fixture requires an active generation.");
        var request = context.CreateRequest(
            "worker-bad-receipt",
            context.Manifest!,
            context.DefaultLimits());
        request = request with
        {
            ManifestReceipt = request.ManifestReceipt with
            {
                DescriptorSha256 = new string('a', 64)
            }
        };
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var after = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Manifest mismatch removed the active generation.");
        Require(
            !result.Published &&
            result.FailureCode == "manifest_receipt_mismatch" &&
            result.ActiveGenerationBefore == active.Generation &&
            result.ActiveGenerationAfter == active.Generation &&
            after.Generation == active.Generation,
            "Manifest receipt mismatch did not fail closed before publication.");
        context.ManifestMismatchPreserved = true;
        context.WorkerProcesses++;
    }

    private static async Task SourceBindingEscapeAsync(IndexWorkerContractContext context)
    {
        var active = context.Active ?? throw new InvalidOperationException(
            "Source escape fixture requires an active generation.");
        var request = context.CreateRequest(
            "worker-source-escape",
            context.Manifest!,
            context.DefaultLimits());
        var outside = Directory.GetParent(context.Paths.ProjectRoot)?.FullName
            ?? Path.GetPathRoot(context.Paths.ProjectRoot)
            ?? throw new InvalidOperationException("Cannot construct outside-project fixture.");
        request = request with
        {
            SourceRoots = request.SourceRoots
                .Select(value => value with { PhysicalRoot = outside })
                .ToArray()
        };
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var after = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Source escape removed the active generation.");
        Require(
            !result.Published &&
            result.FailureCode == "source_root_outside_project" &&
            result.ActiveGenerationBefore == active.Generation &&
            result.ActiveGenerationAfter == active.Generation &&
            after.Generation == active.Generation,
            "Outside-project source binding was not rejected before source reads.");
        context.SourceEscapeRejected = true;
        context.WorkerProcesses++;
    }

    private static async Task FailedResultPreservesPartialMetricsAsync(
        IndexWorkerContractContext context)
    {
#if !RESDB_PROVIDER_VALIDATION_HARNESS
        throw new InvalidOperationException(
            "Provider Golden validation requires the validation harness build.");
#else
        var active = context.Active ?? throw new InvalidOperationException(
            "Partial failure fixture requires an active generation.");
        var valid = YamlProvider.GoldenCorpusDefinitions.Fixtures.First(value =>
            value.ExpectedTerminal == YamlProvider.GoldenTerminalOutcome.Completed &&
            value.ExpectedFacts.Count != 0);
        const string invalidPath = "Assets/Metrics/zz-invalid.prefab";
        context.AddStandaloneAsset(
            invalidPath,
            "a2000000000000000000000000000001",
            "yaml_candidate",
            new byte[] { 0x2d, 0x2d, 0x2d, 0x20, 0xc3, 0x28, 0x0a });
        var manifest = context.PublishManifest(
            "manifest-partial-metrics-failure",
            new[] { valid.SourcePath, invalidPath });
        var request = context.CreateRequest(
            "worker-partial-metrics-failure",
            manifest,
            context.DefaultLimits() with { ParserConcurrency = 1 });
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var after = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Partial failure removed the active generation.");
        Require(
            result.State == IndexWorkerTerminalState.Failed && !result.Published &&
            result.FailureCode == "unity_yaml_invalid_utf8" &&
            result.ProcessedRecordCount == 1 && result.IdentityCount == 2 &&
            result.ProviderAttemptCount == 2 &&
            result.FactCount >= valid.ExpectedFacts.Count &&
            result.MaximumParserConcurrency == 1 &&
            result.AggregatorWriterLoopCount == 1 &&
            result.AggregatorWriterConnectionCount == 1 &&
            result.AggregatorQueueHighWater > 0 &&
            result.Performance.StableReaderSourceReadBytes == 0 &&
            result.Performance.StableReaderMetaReadBytes > 0 &&
            result.Performance.OrdinaryProviderSourceReadBytes > 0 &&
            result.Performance.OrdinaryProviderAttemptCount == result.ProviderAttemptCount &&
            result.Performance.OrdinaryProviderExecutionMicroseconds > 0 &&
            result.Performance.OrdinaryProviderExecutionMicroseconds >=
                result.Performance.OrdinaryProviderSourceReadMicroseconds +
                result.Performance.OrdinaryProviderBridgePublicationMicroseconds &&
            result.Performance.AggregatorWriterOperationCount >= result.IdentityCount &&
            result.Performance.AggregatorTransactionCount > 0 &&
            result.Performance.AggregatorCommitCount ==
                result.Performance.AggregatorTransactionCount &&
            result.Performance.HeartbeatUpdateCount > 0 &&
            result.Performance.HeartbeatDurableWriteCount == result.HeartbeatSequence &&
            result.ActiveGenerationBefore == active.Generation &&
            result.ActiveGenerationAfter == active.Generation &&
            after.Generation == active.Generation,
            "Failed result replaced observed partial metrics or changed the active generation.");
        context.WorkerProcesses++;
#endif
    }

    private static async Task InvalidUtf8YamlPreservesActiveAsync(
        IndexWorkerContractContext context)
    {
        const string logicalPath = "Assets/Invalid/invalid-utf8.asset";
        var active = context.Active ?? throw new InvalidOperationException(
            "Invalid UTF-8 fixture requires an active generation.");
        var prefix = Encoding.UTF8.GetBytes(
            "%YAML 1.1\n--- !u!114 &1\nMonoBehaviour:\n  m_Name: ");
        var content = new byte[prefix.Length + 2];
        prefix.CopyTo(content, 0);
        content[^2] = 0xff;
        content[^1] = (byte)'\n';
        context.AddStandaloneAsset(
            logicalPath,
            "a3500000000000000000000000000003",
            "yaml_candidate",
            content);
        var manifest = context.PublishManifest(
            "manifest-invalid-utf8",
            new[] { logicalPath });
        var request = context.CreateRequest(
            "worker-invalid-utf8",
            manifest,
            context.DefaultLimits());
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var after = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Invalid UTF-8 failure removed the active generation.");
        Require(
            !result.Published &&
            result.State == IndexWorkerTerminalState.Failed &&
            result.FailureCode == "unity_yaml_invalid_utf8" &&
            result.ActiveGenerationBefore == active.Generation &&
            result.ActiveGenerationAfter == active.Generation &&
            after.Generation == active.Generation,
            "Invalid UTF-8 YAML did not fail closed and preserve the active generation.");
        context.WorkerProcesses++;
    }

    private static async Task V4ExternalWorkerPublicationAsync(
        IndexWorkerContractContext context)
    {
        const string sceneGuid = "33333333333333333333333333333333";
        const string targetGuid = "44444444444444444444444444444444";
        const string scenePath = "Assets/Generated/V4Publication.unity";
        using var v4Context = new IndexWorkerContractContext(
            context.Paths,
            "index-worker-v4-publication");
        v4Context.AddStandaloneAsset(
            "Assets/Generated/V4Target.png",
            targetGuid,
            "opaque",
            "generated target payload\n");
        var fixture = v4Context.AddGeneratedV4PublicationScene(
            scenePath,
            sceneGuid,
            targetGuid);
        Aggregator.PublishedGeneration? active = null;

        try
        {
            var manifest = v4Context.PublishManifest("manifest-v4-publication");
            var request = v4Context.CreateRequest(
                "worker-v4-publication",
                manifest,
                v4Context.DefaultLimits() with
                {
                    MaximumInputBytes = 300L *
                        IndexWorkerAttemptSettingsHandoff.BytesPerMebibyte,
                    MaximumSourceBytes =
                        IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes,
                    MaximumWorkingSetBytes = 2L * 1024 *
                        IndexWorkerAttemptSettingsHandoff.BytesPerMebibyte,
                    FullBuildTargetMilliseconds = 180_000,
                    MaximumElapsedMilliseconds = 300_000
                });
            var result = await v4Context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
            var summary = result.DocumentRangeV4;
            var workerPaths = new IndexWorkerPaths(context.Paths, request.JobId);
            var receiptFiles = Directory.GetFiles(
                workerPaths.V4AttemptReceiptRoot,
                "*.receipt.json",
                SearchOption.TopDirectoryOnly);
            Require(
                result.Published && result.State == IndexWorkerTerminalState.Published &&
                result.CandidateStatus == "valid_complete" &&
                result.ManifestRecordCount == 2 && result.IdentityCount == 2 &&
                result.ProviderAttemptCount == 1 && result.FactCount == 2 &&
                summary.SettingsPinned && summary.Complete &&
                summary.RoutingDecisionCount == 1 && summary.OrdinaryRouteCount == 0 &&
                summary.ParallelAdmittedCount == 1 &&
                summary.ParallelCompletedCount == 1 && summary.ParallelFailedCount == 0 &&
                summary.ParserFallbackCount == 0 && summary.DetailedReceiptCount == 1 &&
                summary.ReceiptWriteFailureCount == 0 &&
                summary.DecisionCounts.Count == 1 &&
                summary.DecisionCounts[0] == new IndexWorkerV4DecisionCount(
                    IndexWorkerV4RoutingCodes.ParallelCompleted,
                    Count: 1) &&
                receiptFiles.Length == 1,
                "The external v4 Worker did not publish one complete result-v3 generation.");

            var receiptInfo = new FileInfo(receiptFiles[0]);
            using var receiptDocument = JsonDocument.Parse(
                File.ReadAllBytes(receiptInfo.FullName));
            var receipt = receiptDocument.RootElement;
            var planning = receipt.GetProperty("planning");
            var execution = receipt.GetProperty("execution");
            var executionAdmission = execution.GetProperty("admission");
            var aggregator = receipt.GetProperty("aggregator");
            Require(
                receiptInfo.Length <= IndexWorkerV4ReceiptStore.MaximumAttemptReceiptBytes &&
                receipt.GetProperty("schema").GetString() ==
                    IndexWorkerV4AttemptReceipt.ExpectedSchema &&
                receipt.GetProperty("job_id").GetString() == request.JobId &&
                receipt.GetProperty("logical_path").GetString() == scenePath &&
                receipt.GetProperty("source_guid").GetString() == sceneGuid &&
                receipt.GetProperty("source_identity_sha256").GetString() ==
                    fixture.SourceSha256 &&
                receipt.GetProperty("meta_identity_sha256").GetString() ==
                    fixture.MetaSha256 &&
                receipt.GetProperty("identity_read_bytes").GetInt64() >=
                    fixture.SourceLength + fixture.MetaLength &&
                receipt.GetProperty("terminal_decision").GetString() ==
                    IndexWorkerV4RoutingCodes.ParallelCompleted &&
                receipt.GetProperty("failure_code").ValueKind == JsonValueKind.Null &&
                receipt.GetProperty("parser_fallback_count").GetInt32() == 0 &&
                planning.GetProperty("success").GetBoolean() &&
                planning.GetProperty("final_range_count").GetInt32() == 2 &&
                planning.GetProperty("worker_count").GetInt32() == 2 &&
                planning.GetProperty("parser_count").GetInt32() == 2 &&
                execution.GetProperty("success").GetBoolean() &&
                execution.GetProperty("integrity").GetProperty("sha256").GetString() ==
                    fixture.SourceSha256 &&
                execution.GetProperty("parity").GetProperty("complete").GetBoolean() &&
                execution.GetProperty("committed_fact_count").GetInt32() == 2 &&
                execution.GetProperty("all_or_zero_commit").GetBoolean() &&
                executionAdmission.GetProperty("maximum_concurrent_parser_lanes")
                    .GetInt32() == 2 &&
                executionAdmission.GetProperty("fallback_count").GetInt32() == 0 &&
                executionAdmission.GetProperty("terminal_ownership")
                    .GetProperty("balanced").GetBoolean() &&
                aggregator.GetProperty("state").GetString() == "completed" &&
                aggregator.GetProperty("fact_count").GetInt32() == 2,
                "The external v4 receipt lost planning, identity, atomicity, or cleanup evidence.");

            var sourceInfo = new FileInfo(fixture.SourcePath);
            var metaInfo = new FileInfo(fixture.MetaPath);
            Require(
                sourceInfo.Length == fixture.SourceLength &&
                metaInfo.Length == fixture.MetaLength &&
                sourceInfo.LastWriteTimeUtc.Ticks == fixture.SourceLastWriteUtcTicks &&
                metaInfo.LastWriteTimeUtc.Ticks == fixture.MetaLastWriteUtcTicks,
                "The external v4 Worker changed the generated source or meta file.");
            active = v4Context.CreatePublisher().ReadActive();
            Require(
                active != null && active.Generation == request.Generation &&
                result.ActiveGenerationAfter == request.Generation,
                "The external v4 Worker result and active generation pointer diverged.");
            context.WorkerProcesses++;
        }
        finally
        {
            v4Context.DeleteGeneratedFixture(fixture);
        }

        Require(
            !File.Exists(fixture.SourcePath) && !File.Exists(fixture.MetaPath),
            "The generated v4 source pair remained open or was not released after Worker exit.");
        var inspected = Aggregator.AggregatorDatabase.Inspect(active!.DatabasePath);
        var attempt = inspected.Attempts.Single();
        Require(
            inspected.CandidateStatus == "valid_complete" &&
            inspected.AssetCount == 2 && inspected.AttemptCount == 1 &&
            inspected.CompletedAttemptCount == 1 && inspected.FailedAttemptCount == 0 &&
            inspected.CancelledAttemptCount == 0 && inspected.ProvisionalFactCount == 0 &&
            inspected.EvidenceCount == 2 && inspected.EdgeCount == 1 &&
            inspected.IntegrityResults.SequenceEqual(new[] { "ok" }) &&
            attempt.Provider == "unity_yaml_v1" && attempt.State == "completed" &&
            attempt.CommittedFactCount == 2,
            "The immutable generation did not retain one complete atomic v4 Provider attempt.");
    }

    private static async Task StagingRecoveryAsync(IndexWorkerContractContext context)
    {
        var workerPaths = new IndexWorkerPaths(context.Paths, "worker-recovery");
        var abandoned = Path.Combine(workerPaths.StagingRoot, "abandoned-owned");
        var foreign = Path.Combine(workerPaths.StagingRoot, "foreign-unmarked");
        context.Paths.AssertOwned(abandoned);
        context.Paths.AssertOwned(foreign);
        Directory.CreateDirectory(abandoned);
        Directory.CreateDirectory(foreign);
        File.WriteAllText(
            Path.Combine(abandoned, ".resdb-index-worker-staging-v1"),
            "resdb-index-worker-staging-v1\n",
            Encoding.ASCII);
        File.WriteAllText(Path.Combine(foreign, "keep.txt"), "foreign\n", Encoding.ASCII);
        var request = context.CreateRequest(
            "worker-recovery",
            context.Manifest!,
            context.DefaultLimits());
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        Require(
            result.Published &&
            result.RecoveredStagingCount == 1 &&
            !Directory.Exists(abandoned) &&
            Directory.Exists(foreign) &&
            File.Exists(Path.Combine(foreign, "keep.txt")),
            "Crash recovery did not delete only owned abandoned staging.");
        context.RecoveredStagingCount = result.RecoveredStagingCount;
        context.Active = context.CreatePublisher().ReadActive();
        context.RecoveryResult = result;
        context.WorkerProcesses++;
        var observedPerformance = new[]
            {
                context.FirstResult,
                context.ReplacementResult,
                context.RecoveryResult
            }
            .Where(value => value != null)
            .Select(value => value!.Performance)
            .ToArray();
        context.Observation = new IndexWorkerIntegrationObservation(
            context.WorkerProcesses,
            context.MaximumConcurrentWorkers,
            Math.Max(
                context.FirstResult?.MaximumParserConcurrency ?? 0,
                Math.Max(
                    context.ReplacementResult?.MaximumParserConcurrency ?? 0,
                    result.MaximumParserConcurrency)),
            result.AggregatorWriterLoopCount,
            result.AggregatorWriterConnectionCount,
            Math.Max(
                context.FirstResult?.AggregatorQueueHighWater ?? 0,
                Math.Max(
                    context.ReplacementResult?.AggregatorQueueHighWater ?? 0,
                    result.AggregatorQueueHighWater)),
            checked(
                (context.FirstResult?.AggregatorBackpressureWaitCount ?? 0) +
                (context.ReplacementResult?.AggregatorBackpressureWaitCount ?? 0) +
                result.AggregatorBackpressureWaitCount),
            observedPerformance.Sum(value => value.AggregatorTransactionCount),
            observedPerformance.Sum(value => value.AggregatorCommitCount),
            observedPerformance.Sum(value => value.OrdinaryProviderAttemptCount),
            observedPerformance.Sum(value => value.OrdinaryProviderExecutionMicroseconds),
            observedPerformance.Sum(value => value.OrdinaryProviderSourceReadMicroseconds),
            observedPerformance.Sum(value => value.OrdinaryProviderBridgePublicationMicroseconds),
            result.ManifestRecordCount,
            result.IdentityCount,
            result.FactCount,
            Math.Max(
                context.FirstResult?.HeartbeatSequence ?? 0,
                Math.Max(
                    context.ReplacementResult?.HeartbeatSequence ?? 0,
                    result.HeartbeatSequence)),
            context.RecoveredStagingCount,
            context.OldReaderPinned,
            context.HardPressurePreserved,
            context.CancellationPreserved,
            context.ManifestMismatchPreserved,
            context.SourceEscapeRejected,
            Math.Max(
                context.FirstResult?.PeakWorkingSetBytes ?? 0,
                Math.Max(
                    context.ReplacementResult?.PeakWorkingSetBytes ?? 0,
                    result.PeakWorkingSetBytes)));
    }

    private static IndexWorkerV4ExecutionRequest CreateV4ExecutionRequest(
        IndexWorkerContractContext context,
        V4GeneratedFixture fixture,
        string jobId,
        string logicalPath,
        IndexWorkerV4PinnedSettings settings)
    {
        return new IndexWorkerV4ExecutionRequest(
            jobId,
            logicalPath,
            fixture.SourcePath,
            fixture.SourceGuid,
            fixture.SourceSha256,
            fixture.MetaSha256,
            fixture.SourceIdentity,
            fixture.MetaIdentity,
            context.Paths.ProjectRoot,
            jobId,
            HashV4Token("generated-v4-engine-v1"),
            settings,
            new V4GeneratedResourceProbe(),
            CapacityFault: null);
    }

    private static IndexWorkerV4PinnedSettings CreateGeneratedV4Settings(
        YamlProvider.DocumentRangeV4ActiveProfile active,
        string mode)
    {
        var settings = new IndexWorkerV4PinnedSettings(
            IndexWorkerAttemptSettingsHandoff.ProjectOverrideSource,
            mode,
            HashV4Token(
                "generated-v4-settings:" + mode + ":" +
                active.ProfileEpoch.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                ":" + active.ConfigurationHash),
            active.ProfileEpoch,
            active.ConfigurationHash,
            active);
        settings.Validate();
        return settings;
    }

    private static YamlProvider.DocumentRangeV4ActiveProfile CreateGeneratedV4Profile(
        long activationThresholdBytes,
        long profileEpoch)
    {
        var candidate = new YamlProvider.DocumentRangeV4ProfileCandidate(
            YamlProvider.DocumentRangeV4ProfileCodec.ProfileSchema,
            YamlProvider.DocumentRangeV4ProfileCodec.ContractIdentity,
            "generated-index-worker-v4-route",
            ProfileVersion: 1,
            Enabled: true,
            TargetRangeBytes: 4_096,
            BoundarySearchBeforeBytes: 512,
            BoundarySearchAfterBytes: 512,
            SmallTailBytes: 512,
            MaximumMergedRangeBytes: 4_608,
            DeadlineMilliseconds: 30_000,
            MaximumProcessWorkingSetBytes: 64L * 1024 * 1024,
            MaximumSessionSpillBytes: 16L * 1024 * 1024,
            WorkerBatchTargetBytes: 1_024,
            WorkerBatchItemLimit: 64,
            PerLaneMemoryReservationBytes: 4L * 1024 * 1024,
            CoordinatorMemoryReservationBytes: 2L * 1024 * 1024,
            IntegrityMemoryReservationBytes: 2L * 1024 * 1024,
            ReductionMemoryReservationBytes: 2L * 1024 * 1024,
            new[]
            {
                new YamlProvider.DocumentRangeV4ProviderProfile(
                    YamlProvider.DocumentRangeV4ProviderKinds.Scene,
                    Enabled: true,
                    activationThresholdBytes)
            });
        var validated = YamlProvider.DocumentRangeV4ProfileCodec.Validate(candidate);
        return new YamlProvider.DocumentRangeV4ActiveProfile(
            validated.Profile,
            validated.ConfigurationHash,
            profileEpoch,
            validated.CanonicalJson);
    }

    private static IndexWorkerV4AttemptReceipt CreateGeneratedV4AttemptReceipt(
        string jobId,
        V4GeneratedFixture fixture,
        IndexWorkerV4PinnedSettings settings,
        IndexWorkerV4RouteResult route,
        IndexWorkerV4AggregatorAttemptReceipt aggregatorReceipt)
    {
        return new IndexWorkerV4AttemptReceipt(
            IndexWorkerV4AttemptReceipt.ExpectedSchema,
            jobId,
            fixture.LogicalPath,
            fixture.SourceGuid,
            settings.SettingsSource,
            settings.Mode,
            settings.SettingsConfigurationHash,
            settings.SettingsProfileEpoch,
            settings.EffectiveProfileConfigurationHash,
            fixture.SourceSha256,
            fixture.MetaSha256,
            IndexWorkerDocumentRangeV4Executor.ComputeIdentityPairHash(
                fixture.SourceSha256,
                fixture.MetaSha256),
            checked(fixture.SourceLength + fixture.MetaLength),
            route.FailureCode ?? IndexWorkerV4RoutingCodes.ParallelCompleted,
            route.FailureCode,
            route.FailureMessage,
            route.ParserFallbackCount,
            route.Admission ?? throw new InvalidOperationException(
                "The generated v4 receipt has no admission receipt."),
            route.Planning,
            route.Execution?.Receipt,
            aggregatorReceipt);
    }

    private static V4GeneratedFixture CreateV4GeneratedFixture(
        IndexWorkerContractContext context,
        string name,
        bool withCuts)
    {
        const int sourceLength = 10_000;
        const string sourceGuid = "11111111111111111111111111111111";
        const string targetGuid = "22222222222222222222222222222222";
        var root = context.Paths.CreateCaseRoot(name);
        var sourcePath = Path.Combine(root, "generated-source.unity");
        var metaPath = sourcePath + ".meta";
        context.Paths.AssertOwned(sourcePath);
        context.Paths.AssertOwned(metaPath);
        var prefix = Encoding.UTF8.GetBytes(
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
        var starts = withCuts
            ? new[] { (long)prefix.Length, 4_096L, 8_192L }
            : new[] { (long)prefix.Length };
        using (var stream = new MemoryStream(sourceLength))
        {
            stream.Write(prefix);
            for (var index = 0; index < starts.Length; index++)
            {
                Require(stream.Position == starts[index],
                    "A generated v4 document did not start at its requested offset.");
                var document = Encoding.UTF8.GetBytes(
                    $"--- !u!1 &{index + 1}\nGameObject:\n" +
                    $"  m_Name: Generated{index}\n" +
                    "  m_Target: {fileID: 2100000, guid: " + targetGuid +
                    ", type: 2}\n");
                stream.Write(document);
                var next = index + 1 < starts.Length ? starts[index + 1] : sourceLength;
                PadGeneratedV4Source(stream, next);
            }
            File.WriteAllBytes(sourcePath, stream.ToArray());
        }
        File.WriteAllText(
            metaPath,
            "fileFormatVersion: 2\nguid: " + sourceGuid +
            "\nNativeFormatImporter:\n  externalObjects: {}\n",
            new UTF8Encoding(false, true));
        var sourceInfo = new FileInfo(sourcePath);
        var metaInfo = new FileInfo(metaPath);
        return new V4GeneratedFixture(
            "Assets/Generated/" + name + ".unity",
            sourcePath,
            metaPath,
            sourceGuid,
            sourceInfo.Length,
            metaInfo.Length,
            sourceInfo.LastWriteTimeUtc.Ticks,
            metaInfo.LastWriteTimeUtc.Ticks,
            IndexWorkerProtocol.ComputeSha256(sourcePath),
            IndexWorkerProtocol.ComputeSha256(metaPath),
            StableReader.WindowsFileIdentity.CapturePath(sourcePath),
            StableReader.WindowsFileIdentity.CapturePath(metaPath));
    }

    private static void PadGeneratedV4Source(Stream stream, long targetPosition)
    {
        var remaining = checked(targetPosition - stream.Position);
        Require(remaining >= 0, "A generated v4 document exceeded its range.");
        if (remaining == 0)
        {
            return;
        }
        if (remaining == 1)
        {
            stream.WriteByte((byte)'\n');
            return;
        }

        var padding = new byte[checked((int)remaining)];
        padding[0] = (byte)'#';
        Array.Fill(padding, (byte)'x', 1, padding.Length - 2);
        padding[^1] = (byte)'\n';
        stream.Write(padding);
    }

    private static void RequireV4FixtureUnchanged(V4GeneratedFixture fixture)
    {
        var source = new FileInfo(fixture.SourcePath);
        var meta = new FileInfo(fixture.MetaPath);
        Require(
            source.Length == fixture.SourceLength &&
            meta.Length == fixture.MetaLength &&
            source.LastWriteTimeUtc.Ticks == fixture.SourceLastWriteUtcTicks &&
            meta.LastWriteTimeUtc.Ticks == fixture.MetaLastWriteUtcTicks &&
            IndexWorkerProtocol.ComputeSha256(fixture.SourcePath) == fixture.SourceSha256 &&
            IndexWorkerProtocol.ComputeSha256(fixture.MetaPath) == fixture.MetaSha256,
            "The generated v4 source or meta file was modified by a route attempt.");
    }

    private static string HashV4Token(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();
    }

    private sealed record V4GeneratedFixture(
        string LogicalPath,
        string SourcePath,
        string MetaPath,
        string SourceGuid,
        long SourceLength,
        long MetaLength,
        long SourceLastWriteUtcTicks,
        long MetaLastWriteUtcTicks,
        string SourceSha256,
        string MetaSha256,
        StableReader.FileSignature SourceIdentity,
        StableReader.FileSignature MetaIdentity);

    private sealed class V4GeneratedResourceProbe :
        YamlProvider.IDocumentRangeV4CapacityResourceProbe
    {
        public long ObserveWorkingSetBytes() => 1024 * 1024;

        public long ObserveAvailableProcessMemoryBytes() => 1024L * 1024 * 1024;

        public long ObserveAvailableStorageBytes(string generatedStorageRoot) =>
            1024L * 1024 * 1024;
    }

    private sealed class ManualIndexWorkerHeartbeatTimerFactory :
        IIndexWorkerHeartbeatTimerFactory,
        IDisposable
    {
        private Action? tick;
        private bool disposed;

        public IDisposable CreatePeriodicTimer(Action callback, int intervalMilliseconds)
        {
            ArgumentNullException.ThrowIfNull(callback);
            if (tick != null || intervalMilliseconds <= 0)
            {
                throw new InvalidOperationException("The manual heartbeat timer is invalid.");
            }

            tick = callback;
            return this;
        }

        public void Pulse()
        {
            if (!disposed)
            {
                (tick ?? throw new InvalidOperationException(
                    "The manual heartbeat timer has not started."))();
            }
        }

        public void Dispose()
        {
            disposed = true;
        }
    }

    private static async Task<ContractFixtureResult> RunOneAsync(
        IndexWorkerContractContext context,
        string name,
        Func<IndexWorkerContractContext, Task> run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await run(context).ConfigureAwait(false);
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                true,
                ToMicroseconds(stopwatch.ElapsedTicks),
                null);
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

    private static SqliteConnection OpenPinnedReader(string path)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
            Cache = SqliteCacheMode.Private,
            Pooling = false
        }.ToString());
        connection.Open();
        using var begin = connection.CreateCommand();
        begin.CommandText = "BEGIN;";
        begin.ExecuteNonQuery();
        return connection;
    }

    private static long ReadAssetCount(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT count(*) FROM assets;";
        return Convert.ToInt64(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private static async Task WaitForPhaseAsync(
        ProjectServicePaths paths,
        string statusPath,
        string phase,
        TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < timeout)
        {
            if (File.Exists(statusPath))
            {
                try
                {
                    var status = IndexWorkerProtocol.ReadStatus(paths, statusPath);
                    if (status.Phase == phase)
                    {
                        return;
                    }
                }
                catch (ProjectServiceContractException)
                {
                }
                catch (IOException)
                {
                }
            }

            await Task.Delay(25).ConfigureAwait(false);
        }

        throw new TimeoutException("Index Worker did not reach phase: " + phase);
    }

    private static async Task WaitForProcessedRecordsAsync(
        ProjectServicePaths paths,
        string statusPath,
        long minimumProcessedRecords,
        TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < timeout)
        {
            try
            {
                if (File.Exists(statusPath) &&
                    IndexWorkerProtocol.ReadStatus(paths, statusPath).ProcessedRecords >=
                        minimumProcessedRecords)
                {
                    return;
                }
            }
            catch (ProjectServiceContractException)
            {
            }
            catch (IOException)
            {
            }

            await Task.Delay(25).ConfigureAwait(false);
        }

        throw new TimeoutException("Index Worker did not publish partial record progress.");
    }

    private static async Task<TException> RequireThrowsAsync<TException>(Func<Task> action)
        where TException : Exception
    {
        try
        {
            await action().ConfigureAwait(false);
        }
        catch (TException exception)
        {
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }

    private static TException RequireThrows<TException>(Action action)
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

        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return (long)Math.Round(
            elapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private sealed class IndexWorkerContractContext : IDisposable
    {
        public const string ProjectId = "420f8e7b-358b-4a26-a3cd-5d6cd4ff3d47";

        private readonly string caseRoot;
        private readonly string sourceRoot;
        private readonly ManifestScopeDescriptor scope;
        private readonly ManifestReconcilePlan plan;
        private readonly List<CorpusAsset> assets = new();

        public IndexWorkerContractContext(
            ProjectServicePaths paths,
            string caseName = "index-worker-integration")
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(caseName);
            Paths = paths;
            caseRoot = paths.CreateCaseRoot(caseName);
            sourceRoot = Path.Combine(caseRoot, "source-root");
            paths.AssertOwned(sourceRoot);
            Directory.CreateDirectory(sourceRoot);
            var resolution = Hash("synthetic-assets-root-v1");
            scope = new ManifestScopeDescriptor(
                Hash("index-worker-settings-v1"),
                new[] { new ManifestRootStamp("Assets", ManifestRootKind.Assets, resolution) });
            plan = new ManifestReconcilePlan(
                ManifestReconcileMode.Full,
                new[] { ManifestReconcileReason.ManualFull },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());
            SourceBinding = new IndexWorkerSourceRoot(
                "Assets",
                sourceRoot,
                ManifestRootKind.Assets,
                resolution,
                SyntheticFixture: true);
            Launcher = new IndexWorkerLauncher(paths, typeof(Program).Assembly.Location);
        }

        public ProjectServicePaths Paths { get; }

        public IndexWorkerLauncher Launcher { get; }

        public IndexWorkerSourceRoot SourceBinding { get; }

        public ReconcileManifestSnapshot? Manifest { get; set; }

        public Aggregator.PublishedGeneration? Active { get; set; }

        public Aggregator.PublishedGeneration? SceneTimeoutActive { get; set; }

        public SqliteConnection? PinnedReader { get; set; }

        public IndexWorkerResult? FirstResult { get; set; }

        public IndexWorkerResult? ReplacementResult { get; set; }

        public IndexWorkerResult? RecoveryResult { get; set; }

        public int WorkerProcesses { get; set; }

        public int MaximumConcurrentWorkers { get; set; }

        public bool OldReaderPinned { get; set; }

        public bool HardPressurePreserved { get; set; }

        public bool CancellationPreserved { get; set; }

        public bool ManifestMismatchPreserved { get; set; }

        public bool SourceEscapeRejected { get; set; }

        public int RecoveredStagingCount { get; set; }

        public IndexWorkerIntegrationObservation? Observation { get; set; }

        public void InitializeCorpus()
        {
#if !RESDB_PROVIDER_VALIDATION_HARNESS
            throw new InvalidOperationException(
                "Provider Golden validation requires the validation harness build.");
#else
            YamlProvider.GoldenCorpusDefinitions.Validate();
            foreach (var target in YamlProvider.GoldenCorpusDefinitions.Targets)
            {
                AddAsset(
                    target.LogicalPath,
                    target.Guid,
                    target.ResourceClass,
                    target.Content,
                    externalTarget: target.Guid == YamlProvider.GoldenCorpusDefinitions.AuxiliaryOpaqueGuid
                        ? YamlProvider.GoldenCorpusDefinitions.MaterialGuid
                        : null);
            }

            foreach (var fixture in YamlProvider.GoldenCorpusDefinitions.Fixtures.Where(value =>
                value.ExpectedTerminal == YamlProvider.GoldenTerminalOutcome.Completed))
            {
                AddAsset(
                    fixture.SourcePath,
                    fixture.SourceGuid,
                    fixture.ResourceClass,
                    Encoding.UTF8.GetBytes(fixture.Content),
                    externalTarget: null);
            }
#endif
        }

        public ReconcileManifestSnapshot PublishManifest(string name)
        {
            return PublishManifest(name, assets.Select(value => value.LogicalPath).ToArray());
        }

        public ReconcileManifestSnapshot PublishManifest(
            string name,
            IReadOnlyCollection<string> logicalPaths)
        {
            var selected = logicalPaths.ToHashSet(StringComparer.Ordinal);
            if (selected.Count == 0 || selected.Count != logicalPaths.Count)
            {
                throw new InvalidOperationException(
                    "Synthetic Worker manifests require unique selected logical paths.");
            }

            var records = assets
                .Where(value => selected.Contains(value.LogicalPath))
                .ToArray();
            if (records.Length != selected.Count)
            {
                throw new InvalidOperationException(
                    "Synthetic Worker manifest selection references an unknown asset.");
            }

            var root = Path.Combine(caseRoot, "manifests", name);
            Paths.AssertOwned(root);
            return ReconcileManifestStore.Publish(
                Paths,
                root,
                scope,
                records.Select(CreateRecord),
                ManifestOptions);
        }

        public void AddStandaloneAsset(
            string logicalPath,
            string guid,
            string resourceClass,
            string content)
        {
            AddAsset(
                logicalPath,
                guid,
                resourceClass,
                Encoding.UTF8.GetBytes(content),
                externalTarget: null);
        }

        public void AddStandaloneAsset(
            string logicalPath,
            string guid,
            string resourceClass,
            byte[] content)
        {
            AddAsset(logicalPath, guid, resourceClass, content, externalTarget: null);
        }

        public string GetAssetPhysicalPath(string logicalPath)
        {
            return assets.Single(value => value.LogicalPath == logicalPath).PhysicalPath;
        }

        public V4GeneratedFixture AddGeneratedV4PublicationScene(
            string logicalPath,
            string guid,
            string targetGuid)
        {
            if (!logicalPath.StartsWith("Assets/", StringComparison.Ordinal) ||
                !logicalPath.EndsWith(".unity", StringComparison.Ordinal) ||
                !IndexWorkerProtocol.IsLowerHex(guid, 32) ||
                !IndexWorkerProtocol.IsLowerHex(targetGuid, 32))
            {
                throw new InvalidOperationException(
                    "The generated v4 publication fixture identity is invalid.");
            }

            var relative = logicalPath["Assets/".Length..]
                .Replace('/', Path.DirectorySeparatorChar);
            var physical = Path.Combine(sourceRoot, relative);
            var metaPath = physical + ".meta";
            Paths.AssertOwned(physical);
            Paths.AssertOwned(metaPath);
            Directory.CreateDirectory(Path.GetDirectoryName(physical) ?? sourceRoot);
            if (File.Exists(physical) || File.Exists(metaPath))
            {
                throw new InvalidOperationException(
                    "The generated v4 publication fixture already exists.");
            }

            var sourceLength =
                IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes;
            var cut = IndexWorkerAttemptSettingsHandoff.PreviewTargetRangeBytes;
            string sourceSha256;
            using (var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            using (var stream = new FileStream(
                physical,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                1024 * 1024,
                FileOptions.SequentialScan))
            {
                WriteHashed(
                    stream,
                    hash,
                    Encoding.UTF8.GetBytes(
                        "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n"));
                WriteGeneratedV4PublicationDocument(
                    stream,
                    hash,
                    fileId: 1,
                    name: "GeneratedFirst",
                    targetGuid);
                PadGeneratedV4PublicationSource(stream, hash, cut);
                WriteGeneratedV4PublicationDocument(
                    stream,
                    hash,
                    fileId: 2,
                    name: "GeneratedSecond",
                    targetGuid);
                PadGeneratedV4PublicationSource(stream, hash, sourceLength);
                stream.Flush(flushToDisk: true);
                sourceSha256 = Convert.ToHexString(hash.GetHashAndReset())
                    .ToLowerInvariant();
            }

            File.WriteAllText(
                metaPath,
                "fileFormatVersion: 2\nguid: " + guid +
                "\nNativeFormatImporter:\n  externalObjects: {}\n",
                new UTF8Encoding(false, true));
            var sourceInfo = new FileInfo(physical);
            var metaInfo = new FileInfo(metaPath);
            if (sourceInfo.Length != sourceLength)
            {
                throw new InvalidOperationException(
                    "The generated v4 publication fixture has the wrong source length.");
            }

            assets.Add(new CorpusAsset(logicalPath, physical, guid, "yaml_candidate"));
            return new V4GeneratedFixture(
                logicalPath,
                physical,
                metaPath,
                guid,
                sourceInfo.Length,
                metaInfo.Length,
                sourceInfo.LastWriteTimeUtc.Ticks,
                metaInfo.LastWriteTimeUtc.Ticks,
                sourceSha256,
                IndexWorkerProtocol.ComputeSha256(metaPath),
                StableReader.WindowsFileIdentity.CapturePath(physical),
                StableReader.WindowsFileIdentity.CapturePath(metaPath));
        }

        public void DeleteGeneratedFixture(V4GeneratedFixture fixture)
        {
            ArgumentNullException.ThrowIfNull(fixture);
            RequireGeneratedSourcePath(fixture.SourcePath);
            RequireGeneratedSourcePath(fixture.MetaPath);
            File.Delete(fixture.SourcePath);
            File.Delete(fixture.MetaPath);
            assets.RemoveAll(value => string.Equals(
                value.PhysicalPath,
                fixture.SourcePath,
                StringComparison.OrdinalIgnoreCase));
        }

        public void AddMetaLimitAsset(
            string logicalPath,
            string guid,
            string externalTarget)
        {
            AddAsset(
                logicalPath,
                guid,
                "opaque",
                Encoding.ASCII.GetBytes("synthetic opaque payload\n"),
                externalTarget);
            var asset = assets.Single(value => value.LogicalPath == logicalPath);
            var meta =
                $"fileFormatVersion: 2\nguid: {guid}\nNativeFormatImporter:\n" +
                "  externalObjects:\n  - first:\n" +
                "      type: UnityEngine:Material\n" +
                "      assembly: UnityEngine.CoreModule\n" +
                "      name: " + new string('x', 4096) + "\n" +
                $"    second: {{fileID: 2100000, guid: {externalTarget}, type: 2}}\n";
            File.WriteAllText(asset.PhysicalPath + ".meta", meta, new UTF8Encoding(false));
        }

        public IndexWorkerRequest CreateRequest(
            string jobId,
            ReconcileManifestSnapshot manifest,
            IndexWorkerLimits limits,
            string? workerLaunchId = null)
        {
            return new IndexWorkerRequest(
                IndexWorkerRequest.ExpectedSchema,
                jobId,
                Guid.NewGuid().ToString("D"),
                manifest.DescriptorPath,
                plan,
                new IndexWorkerManifestReceipt(
                    IndexWorkerManifestReceipt.ExpectedSchema,
                    ManifestInvariant.ComputeScopeHash(manifest.Descriptor.Scope),
                    ManifestReconcilePlanner.ComputePlanHash(plan),
                    IndexWorkerProtocol.ComputeSha256(manifest.DescriptorPath),
                    manifest.Descriptor.RecordCount,
                    manifest.Descriptor.IndexedRecordCount,
                    Complete: true,
                    Failure: null),
                new[] { SourceBinding },
                CreateAttemptSettings(),
                ProductionExecutionProfileSnapshot.CreatePoc(limits),
                RequireCompleteCandidate: true)
            {
                WorkerLaunchId = workerLaunchId ?? CreateValidationWorkerLaunchId(jobId)
            };
        }

        private static string CreateValidationWorkerLaunchId(string jobId)
        {
            var digest = SHA256.HashData(
                Encoding.UTF8.GetBytes("validation-worker-launch-v4\0" + jobId));
            var bytes = digest[..16];
            bytes[6] = (byte)((bytes[6] & 0x0f) | 0x40);
            bytes[8] = (byte)((bytes[8] & 0x3f) | 0x80);
            var hex = Convert.ToHexString(bytes).ToLowerInvariant();
            return $"{hex[..8]}-{hex[8..12]}-{hex[12..16]}-" +
                $"{hex[16..20]}-{hex[20..]}";
        }

        public IndexWorkerAttemptSettingsHandoff CreateAttemptSettings()
        {
            return IndexWorkerPreviewProfileComposer.Compose(
                IndexWorkerParallelSettingsDocument.CreateDefault(ProjectId));
        }

        public void WriteParallelSettings(
            string controlRoot,
            IndexWorkerParallelSettingsDocument settings,
            bool replace)
        {
            var controlPaths = new ExternalControlPaths(Paths, controlRoot);
            ExternalControlProtocol.WriteCanonical(
                controlPaths,
                controlPaths.ParallelSettingsPath,
                settings,
                replace);
        }

        public IndexWorkerLimits DefaultLimits()
        {
            return new IndexWorkerLimits(
                ParserConcurrency: 2,
                AggregatorChannelCapacity: 2,
                MaximumOpenAttempts: 2,
                MaximumFactCountPerBatch: 1,
                MaximumFactBytesPerBatch: 64 * 1024,
                MaximumTargetCatalogEntriesPerBatch: 16,
                MaximumTargetCatalogBytesPerBatch: 64 * 1024,
                MaximumInputBytes: 64 * 1024 * 1024,
                MaximumSourceBytes: 64 * 1024 * 1024,
                MaximumWorkingSetBytes: 1024L * 1024 * 1024,
                MinimumAvailableMemoryBytes: 0,
                MaximumWorkerCpuMilliCores: 0,
                CpuSampleWindowMilliseconds: 30_000,
                MinimumLaunchDiskBytes: 0,
                MinimumAvailableDiskBytes: 0,
                MaximumCandidateDatabaseBytes: 1024L * 1024 * 1024,
                FullBuildTargetMilliseconds: 60_000,
                MaximumElapsedMilliseconds: 120_000,
                YamlFileTimeoutMilliseconds: 0,
                HeartbeatIntervalMilliseconds: 50,
                CancellationGraceMilliseconds: 5_000,
                ArtificialFileDelayMilliseconds: 0);
        }

        public Aggregator.ImmutableGenerationPublisher CreatePublisher()
        {
            var paths = new IndexWorkerPaths(Paths, "publisher-view");
            return new Aggregator.ImmutableGenerationPublisher(
                Paths.RunRoot,
                paths.PublicationRoot);
        }

        public void AppendMaterialComment()
        {
#if !RESDB_PROVIDER_VALIDATION_HARNESS
            throw new InvalidOperationException(
                "Provider Golden validation requires the validation harness build.");
#else
            var material = assets.Single(value =>
                value.Guid == YamlProvider.GoldenCorpusDefinitions.MaterialGuid);
            File.AppendAllText(
                material.PhysicalPath,
                "\n# replacement generation\n",
                new UTF8Encoding(false));
#endif
        }

        public void Dispose()
        {
            if (PinnedReader != null)
            {
                using var rollback = PinnedReader.CreateCommand();
                rollback.CommandText = "ROLLBACK;";
                rollback.ExecuteNonQuery();
                PinnedReader.Dispose();
            }
        }

        private void AddAsset(
            string logicalPath,
            string guid,
            string resourceClass,
            byte[] content,
            string? externalTarget)
        {
            var relative = logicalPath["Assets/".Length..]
                .Replace('/', Path.DirectorySeparatorChar);
            var physical = Path.Combine(sourceRoot, relative);
            Paths.AssertOwned(physical);
            Directory.CreateDirectory(Path.GetDirectoryName(physical) ?? sourceRoot);
            File.WriteAllBytes(physical, content);
            var meta = externalTarget == null
                ? $"fileFormatVersion: 2\nguid: {guid}\nNativeFormatImporter:\n  externalObjects: {{}}\n"
                : $$"""
                fileFormatVersion: 2
                guid: {{guid}}
                NativeFormatImporter:
                  externalObjects:
                  - first:
                      type: UnityEngine:Material
                      assembly: UnityEngine.CoreModule
                      name: RecoveryMaterial
                    second: {fileID: 2100000, guid: {{externalTarget}}, type: 2}

                """;
            File.WriteAllText(physical + ".meta", meta, new UTF8Encoding(false));
            assets.Add(new CorpusAsset(logicalPath, physical, guid, resourceClass));
        }

        private void RequireGeneratedSourcePath(string path)
        {
            Paths.AssertOwned(path);
            var relative = Path.GetRelativePath(sourceRoot, path);
            if (Path.IsPathFullyQualified(relative) || relative == ".." ||
                relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "The generated v4 fixture path escaped its synthetic source root.");
            }
        }

        private static void WriteGeneratedV4PublicationDocument(
            FileStream stream,
            IncrementalHash hash,
            long fileId,
            string name,
            string targetGuid)
        {
            WriteHashed(
                stream,
                hash,
                Encoding.UTF8.GetBytes(
                    $"--- !u!1 &{fileId}\nGameObject:\n" +
                    $"  m_Name: {name}\n" +
                    "  m_Target: {fileID: 2100000, guid: " + targetGuid +
                    ", type: 2}\n"));
        }

        private static void PadGeneratedV4PublicationSource(
            FileStream stream,
            IncrementalHash hash,
            long targetPosition)
        {
            var remaining = checked(targetPosition - stream.Position);
            if (remaining < 0)
            {
                throw new InvalidOperationException(
                    "A generated v4 publication document crossed its fixed boundary.");
            }

            var buffer = new byte[64 * 1024];
            Array.Fill(buffer, (byte)'x');
            while (remaining != 0)
            {
                var count = checked((int)Math.Min(buffer.Length, remaining));
                if (count == 1)
                {
                    buffer[0] = (byte)'\n';
                }
                else
                {
                    buffer[0] = (byte)'#';
                    buffer[count - 1] = (byte)'\n';
                }
                WriteHashed(stream, hash, buffer.AsSpan(0, count));
                remaining -= count;
            }
        }

        private static void WriteHashed(
            FileStream stream,
            IncrementalHash hash,
            ReadOnlySpan<byte> bytes)
        {
            stream.Write(bytes);
            hash.AppendData(bytes);
        }

        private static ManifestRecord CreateRecord(CorpusAsset asset)
        {
            return new ManifestRecord(
                asset.LogicalPath,
                "Assets",
                asset.Guid,
                asset.ResourceClass,
                ManifestRecordState.Indexed,
                Fingerprint(asset.PhysicalPath),
                Fingerprint(asset.PhysicalPath + ".meta"));
        }

        private static ManifestFileFingerprint Fingerprint(string path)
        {
            var info = new FileInfo(path);
            return new ManifestFileFingerprint(
                info.Length,
                info.LastWriteTimeUtc.Ticks,
                StableFileIdentity: null);
        }

        private static string Hash(string value)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))
                .ToLowerInvariant();
        }

        private sealed record CorpusAsset(
            string LogicalPath,
            string PhysicalPath,
            string Guid,
            string ResourceClass);
    }
}
