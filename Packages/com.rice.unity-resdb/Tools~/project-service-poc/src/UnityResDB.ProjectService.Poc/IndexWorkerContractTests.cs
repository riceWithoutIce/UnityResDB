using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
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

internal static class IndexWorkerContractTests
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
            ("status_observers_allow_atomic_heartbeat_replace", StatusObserversAllowReplaceAsync),
            ("worker_manifest_reader_provider_aggregator_publication", FirstPublicationAsync),
            ("replacement_keeps_old_reader_pinned", ReplacementKeepsOldReaderPinnedAsync),
            ("one_worker_launch_gate_and_cancellation", OneWorkerLaunchGateAndCancellationAsync),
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
            ("meta_provider_failure_preserves_active", MetaProviderFailurePreservesActiveAsync),
            ("manifest_receipt_mismatch_fails_closed", ManifestReceiptMismatchAsync),
            ("source_binding_escape_fails_closed", SourceBindingEscapeAsync),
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
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                false, false, false, false, false, 0));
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

        var final = IndexWorkerProtocol.ReadStatus(context.Paths, statusPath);
        Require(
            final.HeartbeatSequence == 129 &&
            Volatile.Read(ref successfulReads) > 0,
            "Status observation blocked atomic heartbeat replacement or lost the terminal value.");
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
            result.HeartbeatSequence >= 4,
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
            attempt.SourceBytesRead == 0 &&
            attempt.DiagnosticCount == 0 &&
            attempt.CommittedFactCount == 0,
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
        int delayMilliseconds)
    {
        return request with
        {
            SourceRoots = request.SourceRoots
                .Select(value => value with
                {
                    SyntheticYamlReadDelayMilliseconds = delayMilliseconds
                })
                .ToArray(),
            RequireCompleteCandidate = false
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

        public IndexWorkerContractContext(ProjectServicePaths paths)
        {
            Paths = paths;
            caseRoot = paths.CreateCaseRoot("index-worker-integration");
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
            IndexWorkerLimits limits)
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
                limits,
                RequireCompleteCandidate: true);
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
            var material = assets.Single(value =>
                value.Guid == YamlProvider.GoldenCorpusDefinitions.MaterialGuid);
            File.AppendAllText(
                material.PhysicalPath,
                "\n# replacement generation\n",
                new UTF8Encoding(false));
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
