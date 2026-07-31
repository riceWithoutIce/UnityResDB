using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal enum UnityResDBCoordinatorState
    {
        Dormant,
        WaitingForIdle,
        Restoring,
        Running,
        PausedBusy,
        PausedManual,
        PausedResourceLimit,
        Publishing,
        Complete,
        Failed
    }

    internal interface IUnityResDBEditorEnvironment
    {
        bool IsCompiling { get; }

        bool IsUpdating { get; }

        bool IsPlayingOrWillChangePlaymode { get; }

        double TimeSinceStartup { get; }

        UnityResDBBuildEpoch CaptureEpoch(UnityResDBSettings settings);
    }

    internal sealed class UnityResDBEditorEnvironment : IUnityResDBEditorEnvironment
    {
        public bool IsCompiling => EditorApplication.isCompiling;

        public bool IsUpdating => EditorApplication.isUpdating;

        public bool IsPlayingOrWillChangePlaymode =>
            EditorApplication.isPlayingOrWillChangePlaymode;

        public double TimeSinceStartup => EditorApplication.timeSinceStartup;

        public UnityResDBBuildEpoch CaptureEpoch(UnityResDBSettings settings)
        {
            return new UnityResDBBuildEpoch(
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                Application.unityVersion,
                UnityResDBBuildEpoch.PackageVersion,
                UnityResDBBuildEpoch.KernelVersion,
                UnityResDBBuildEpoch.CheckpointSchemaVersion,
                AssetDatabase.GlobalArtifactDependencyVersion,
                AssetDatabase.GlobalArtifactProcessedVersion);
        }
    }

    internal sealed class UnityResDBSnapshotCoordinator
    {
        private const int DefaultCheckpointRecordLimit = 2048;
        private const int DefaultIdleUpdateCount = 2;
        private const int DefaultMaxOperationsPerTick = 32;
        private const double DefaultCheckpointIntervalSeconds = 5.0d;
        private const double DefaultQuietSeconds = 0.25d;

        private readonly int checkpointRecordLimit;
        private readonly double checkpointIntervalSeconds;
        private readonly Func<IUnityResDBSnapshotProgressSink, UnityResDBSnapshotResumeState,
            UnityResDBSnapshotKernel> kernelFactory;
        private readonly Func<UnityResDBSnapshot, string, IUnityResDBSnapshotPublisher> publisherFactory;
        private readonly int idleUpdateCount;
        private readonly int maxOperationsPerTick;
        private readonly IUnityResDBEditorEnvironment environment;
        private readonly IUnityResDBProducerStateStore producerStateStore;
        private readonly double quietSeconds;
        private readonly UnityResDBSettings settings;
        private readonly TimeSpan stepBudget;
        private readonly UnityResDBCheckpointStore store;
        private readonly bool useStagedKernel;
        private bool stagedBulkRecovery;
        private readonly string stagedResDbRoot;

        private UnityResDBSnapshotProgressBuffer progressBuffer;
        private UnityResDBBuildEpoch buildEpoch;
        private UnityResDBSnapshotKernel kernel;
        private UnityResDBStagedSnapshotKernel stagedKernel;
        private IUnityResDBSnapshotPublisher publisher;
        private UnityResDBCheckpointStore.RestoreSession restoreSession;
        private bool checkpointRequested;
        private bool manualPause;
        private bool restoreRequested;
        private bool quietStarted;
        private bool quietSatisfied;
        private double quietSince;
        private int quietUpdateCount;
        private double lastCheckpointTime;
        private UnityResDBSnapshotPublicationPhase? lastPublicationPhase;
        private long lastPublicationProcessedUnitCount;
        private string lifecycleGeneration;

        public UnityResDBSnapshotCoordinator(
            UnityResDBSettings settings,
            IUnityResDBEditorEnvironment environment,
            UnityResDBCheckpointStore store)
            : this(
                settings,
                environment,
                store,
                new UnityResDBProducerStateStore(settings))
        {
        }

        internal UnityResDBSnapshotCoordinator(
            UnityResDBSettings settings,
            IUnityResDBEditorEnvironment environment,
            UnityResDBCheckpointStore store,
            IUnityResDBProducerStateStore producerStateStore)
            : this(
                settings,
                environment,
                store,
                (sink, resume) => new UnityResDBSnapshotKernel(
                    settings,
                    new UnityResDBAssetDatabase(),
                    sink,
                    resume),
                TimeSpan.FromMilliseconds(2),
                DefaultMaxOperationsPerTick,
                DefaultCheckpointRecordLimit,
                DefaultCheckpointIntervalSeconds,
                DefaultIdleUpdateCount,
                DefaultQuietSeconds,
                (snapshot, generation) => new UnityResDBSnapshotPublisher(
                    settings,
                    snapshot,
                    generation),
                producerStateStore)
        {
            useStagedKernel = true;
            stagedResDbRoot = (producerStateStore as UnityResDBProducerStateStore)?.ResDbRoot;
        }

        internal static UnityResDBSnapshotCoordinator CreateBulkRecovery(
            UnityResDBSettings settings,
            IUnityResDBEditorEnvironment environment,
            UnityResDBCheckpointStore store,
            UnityResDBProducerStateStore producerStateStore)
        {
            if (producerStateStore == null)
            {
                throw new ArgumentNullException(nameof(producerStateStore));
            }

            var result = new UnityResDBSnapshotCoordinator(
                settings,
                environment,
                store,
                producerStateStore);
            result.stagedBulkRecovery = true;
            return result;
        }

        internal UnityResDBSnapshotCoordinator(
            UnityResDBSettings settings,
            IUnityResDBEditorEnvironment environment,
            UnityResDBCheckpointStore store,
            Func<IUnityResDBSnapshotProgressSink, UnityResDBSnapshotResumeState,
                UnityResDBSnapshotKernel> kernelFactory,
            TimeSpan stepBudget,
            int maxOperationsPerTick,
            int checkpointRecordLimit,
            double checkpointIntervalSeconds,
            int idleUpdateCount,
            double quietSeconds,
            Func<UnityResDBSnapshot, string, IUnityResDBSnapshotPublisher> publisherFactory,
            IUnityResDBProducerStateStore producerStateStore)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.environment = environment ?? throw new ArgumentNullException(nameof(environment));
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.kernelFactory = kernelFactory ?? throw new ArgumentNullException(nameof(kernelFactory));
            this.publisherFactory = publisherFactory ??
                throw new ArgumentNullException(nameof(publisherFactory));
            this.producerStateStore = producerStateStore ??
                throw new ArgumentNullException(nameof(producerStateStore));
            if (stepBudget < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(stepBudget));
            }

            if (maxOperationsPerTick <= 0 || checkpointRecordLimit <= 0 ||
                checkpointIntervalSeconds < 0d || idleUpdateCount <= 0 || quietSeconds < 0d)
            {
                throw new ArgumentOutOfRangeException("Coordinator budgets must be non-negative and bounded.");
            }

            this.stepBudget = stepBudget;
            this.maxOperationsPerTick = maxOperationsPerTick;
            this.checkpointRecordLimit = checkpointRecordLimit;
            this.checkpointIntervalSeconds = checkpointIntervalSeconds;
            this.idleUpdateCount = idleUpdateCount;
            this.quietSeconds = quietSeconds;
            State = UnityResDBCoordinatorState.Dormant;
        }

        public UnityResDBCoordinatorState State { get; private set; }

        public string LastError { get; private set; }

        public string LastInvalidationReason { get; private set; }

        public long ProcessedUnitCount => stagedKernel != null
            ? stagedKernel.ProcessedUnitCount
            : kernel == null ? 0 : kernel.ProcessedUnitCount;

        public UnityResDBSnapshotPhase? SnapshotPhase => stagedKernel != null
            ? stagedKernel.Phase
            : kernel == null ? (UnityResDBSnapshotPhase?)null : kernel.Phase;

        public UnityResDBSnapshotPublicationPhase? PublicationPhase => publisher == null
            ? lastPublicationPhase
            : publisher.Phase;

        public long PublicationProcessedUnitCount => publisher == null
            ? lastPublicationProcessedUnitCount
            : publisher.ProcessedUnitCount;

        public UnityResDBSnapshot GetResult()
        {
            if (State != UnityResDBCoordinatorState.Complete || kernel == null)
            {
                throw new InvalidOperationException("Snapshot coordinator has no complete result.");
            }

            return kernel.GetResult();
        }

        public bool RequestRestoreExisting()
        {
            if (State != UnityResDBCoordinatorState.Dormant || !store.HasCheckpointData)
            {
                return false;
            }

            restoreRequested = true;
            State = UnityResDBCoordinatorState.WaitingForIdle;
            ResetQuietWindow();
            return true;
        }

        public bool Start()
        {
            if (State == UnityResDBCoordinatorState.Running ||
                State == UnityResDBCoordinatorState.WaitingForIdle ||
                State == UnityResDBCoordinatorState.Restoring ||
                State == UnityResDBCoordinatorState.PausedBusy ||
                State == UnityResDBCoordinatorState.PausedManual ||
                State == UnityResDBCoordinatorState.Publishing)
            {
                return false;
            }

            ReleasePublisher(abort: true);
            LastError = null;
            LastInvalidationReason = null;
            lastPublicationPhase = null;
            lastPublicationProcessedUnitCount = 0;
            manualPause = false;
            restoreRequested = false;
            kernel = null;
            stagedKernel?.Dispose();
            stagedKernel = null;
            progressBuffer = null;
            buildEpoch = null;
            restoreSession = null;
            lifecycleGeneration = null;
            State = UnityResDBCoordinatorState.WaitingForIdle;
            ResetQuietWindow();
            return true;
        }

        public bool Pause()
        {
            if (!HasActiveWork() || manualPause)
            {
                return false;
            }

            manualPause = true;
            FlushCheckpointNow();
            try
            {
                publisher?.Flush();
            }
            catch (Exception exception)
            {
                Fail("Snapshot publication flush failed while pausing.", exception);
            }

            if (State != UnityResDBCoordinatorState.Failed)
            {
                State = UnityResDBCoordinatorState.PausedManual;
            }

            ResetQuietWindow();
            return State != UnityResDBCoordinatorState.Failed;
        }

        public bool Resume()
        {
            if (!manualPause || State == UnityResDBCoordinatorState.Failed)
            {
                return false;
            }

            manualPause = false;
            State = UnityResDBCoordinatorState.WaitingForIdle;
            ResetQuietWindow();
            return true;
        }

        public void RequestCheckpoint()
        {
            checkpointRequested = true;
        }

        public void FlushCheckpointNow()
        {
            checkpointRequested = false;
            if (progressBuffer == null || progressBuffer.Count == 0 ||
                State == UnityResDBCoordinatorState.Failed)
            {
                return;
            }

            try
            {
                var records = progressBuffer.Snapshot();
                store.Commit(records);
                progressBuffer.RemovePrefix(records.Count);
                lastCheckpointTime = environment.TimeSinceStartup;
            }
            catch (Exception exception)
            {
                Fail("Checkpoint commit failed.", exception);
            }
        }

        public void FlushForShutdown()
        {
            RequestCheckpoint();
            FlushCheckpointNow();
            try
            {
                publisher?.Flush();
            }
            catch (Exception exception)
            {
                Debug.LogError("Unity ResDB publication flush failed during shutdown.\n" + exception);
            }
            finally
            {
                ReleasePublisher(abort: false);
                stagedKernel?.Dispose();
            }
        }

        public void Tick()
        {
            if (State == UnityResDBCoordinatorState.Dormant ||
                State == UnityResDBCoordinatorState.Complete ||
                State == UnityResDBCoordinatorState.Failed ||
                State == UnityResDBCoordinatorState.PausedResourceLimit)
            {
                return;
            }

            if (checkpointRequested)
            {
                FlushCheckpointNow();
                if (State == UnityResDBCoordinatorState.Failed)
                {
                    return;
                }
            }

            if (manualPause)
            {
                State = UnityResDBCoordinatorState.PausedManual;
                ResetQuietWindow();
                return;
            }

            if (IsEditorBusy())
            {
                State = UnityResDBCoordinatorState.PausedBusy;
                ResetQuietWindow();
                return;
            }

            if (!AdvanceQuietWindow())
            {
                State = UnityResDBCoordinatorState.WaitingForIdle;
                return;
            }

            if (kernel == null && stagedKernel == null)
            {
                PrepareKernel();
                return;
            }

            if (publisher != null)
            {
                State = UnityResDBCoordinatorState.Publishing;
                StepPublisher();
                return;
            }

            State = UnityResDBCoordinatorState.Running;
            StepKernel();
        }

        private void PrepareKernel()
        {
            try
            {
                UnityResDBCheckpointRestore restored = null;
                if (restoreRequested)
                {
                    if (restoreSession == null)
                    {
                        restoreSession = store.BeginRestoreLatest();
                    }

                    if (!restoreSession.Step(stepBudget, maxRevisions: 1))
                    {
                        State = UnityResDBCoordinatorState.Restoring;
                        return;
                    }

                    restored = restoreSession.Restore;
                    restoreSession = null;
                }

                var currentEpoch = environment.CaptureEpoch(settings);
                if (restored != null)
                {
                    if (restored.Epoch.Equals(currentEpoch))
                    {
                        lifecycleGeneration = store.ActiveBuildId;
                        PruneForActiveStagedAttempt();
                    }

                    if (useStagedKernel && restored.Epoch.Equals(currentEpoch))
                    {
                        EnsureProducerBuilding(lifecycleGeneration);
                        CreateKernel(currentEpoch, null);
                        State = UnityResDBCoordinatorState.Running;
                        ClearRequests();
                        return;
                    }

                    if (restored.Epoch.Equals(currentEpoch) &&
                        restored.ReplayState.Phase == UnityResDBSnapshotPhase.Complete)
                    {
                        EnsureProducerBuilding(lifecycleGeneration);
                        CreateKernel(restored.Epoch, restored.ReplayState.CreateResumeState());
                        BeginPublishing();
                        ClearRequests();
                        return;
                    }

                    if (restored.Epoch.Equals(currentEpoch))
                    {
                        if (restored.ReplayState.PendingDependencySourceGuid != null)
                        {
                            store.Commit(new[]
                            {
                                UnityResDBCheckpointRecord.DependencyReset(
                                    restored.ReplayState.PendingDependencySourceGuid)
                            });
                        }

                        EnsureProducerBuilding(lifecycleGeneration);
                        CreateKernel(currentEpoch, store.ActiveReplayState.CreateResumeState());
                        State = UnityResDBCoordinatorState.Running;
                        ClearRequests();
                        return;
                    }

                    LastInvalidationReason = "Checkpoint build epoch changed before recovery.";
                }

                BeginNewAttempt(currentEpoch);
            }
            catch (Exception exception)
            {
                Fail("Snapshot coordinator could not prepare a build.", exception);
            }
        }

        private void BeginNewAttempt(UnityResDBBuildEpoch epoch)
        {
            store.StartNewAttempt(epoch);
            lifecycleGeneration = store.ActiveBuildId;
            store.Commit(Array.Empty<UnityResDBCheckpointRecord>());
            EnsureProducerBuilding(lifecycleGeneration);
            PruneForActiveStagedAttempt();
            CreateKernel(epoch, null);
            State = UnityResDBCoordinatorState.Running;
            ClearRequests();
        }

        private void PruneForActiveStagedAttempt()
        {
            if (!useStagedKernel)
            {
                return;
            }

            UnityResDBBuildRetention.PruneForActiveAttempt(
                settings,
                lifecycleGeneration,
                store.CheckpointRoot,
                stagedResDbRoot);
        }

        private void CreateKernel(UnityResDBBuildEpoch epoch, UnityResDBSnapshotResumeState resumeState)
        {
            progressBuffer = new UnityResDBSnapshotProgressBuffer();
            if (useStagedKernel)
            {
                stagedKernel?.Dispose();
                stagedKernel = new UnityResDBStagedSnapshotKernel(
                    settings,
                    lifecycleGeneration,
                    progressBuffer,
                    stagedResDbRoot);
                kernel = null;
            }
            else
            {
                kernel = kernelFactory(progressBuffer, resumeState);
                stagedKernel = null;
            }

            buildEpoch = epoch;
            lastCheckpointTime = environment.TimeSinceStartup;
        }

        private void StepKernel()
        {
            UnityResDBBuildEpoch before;
            try
            {
                before = environment.CaptureEpoch(settings);
            }
            catch (Exception exception)
            {
                Fail("Build epoch could not be read before a snapshot step.", exception);
                return;
            }

            if (!before.Equals(buildEpoch))
            {
                Invalidate("AssetDatabase epoch changed before a snapshot step.");
                return;
            }

            var progressMark = progressBuffer.Mark();
            if (stagedKernel != null)
            {
                stagedKernel.Step(stepBudget, maxOperationsPerTick);
            }
            else
            {
                kernel.Step(stepBudget, maxOperationsPerTick);
            }

            UnityResDBBuildEpoch after;
            try
            {
                after = environment.CaptureEpoch(settings);
            }
            catch (Exception exception)
            {
                progressBuffer.Rollback(progressMark);
                Fail("Build epoch could not be read after a snapshot step.", exception);
                return;
            }

            if (!after.Equals(before) || !after.Equals(buildEpoch))
            {
                progressBuffer.Rollback(progressMark);
                Invalidate("AssetDatabase epoch changed during a snapshot step.");
                return;
            }

            if (progressBuffer.LastError != null)
            {
                Fail("Snapshot progress could not be buffered.", new InvalidDataException(progressBuffer.LastError));
                return;
            }

            if (stagedKernel != null && stagedKernel.IsResourceLimited)
            {
                FlushCheckpointNow();
                LastError = stagedKernel.LastError;
                State = UnityResDBCoordinatorState.PausedResourceLimit;
                TryPersistProducerResourceLimit();
                return;
            }

            if (stagedKernel != null && stagedKernel.Phase == UnityResDBSnapshotPhase.Failed ||
                kernel != null && kernel.Phase == UnityResDBSnapshotPhase.Failed)
            {
                Fail(
                    "Snapshot kernel failed.",
                    new InvalidDataException(stagedKernel != null
                        ? stagedKernel.LastError
                        : kernel.LastError));
                return;
            }

            var checkpointDue = progressBuffer.Count >= checkpointRecordLimit ||
                progressBuffer.HasPhaseChange ||
                environment.TimeSinceStartup - lastCheckpointTime >= checkpointIntervalSeconds;
            if (checkpointDue)
            {
                FlushCheckpointNow();
                if (State == UnityResDBCoordinatorState.Failed)
                {
                    return;
                }
            }

            if (stagedKernel != null ? stagedKernel.IsComplete : kernel.IsComplete)
            {
                FlushCheckpointNow();
                if (State != UnityResDBCoordinatorState.Failed)
                {
                    try
                    {
                        BeginPublishing();
                    }
                    catch (Exception exception)
                    {
                        Fail("Snapshot publisher could not be created.", exception);
                    }
                }
            }
        }

        private void BeginPublishing()
        {
            if (stagedKernel == null && (kernel == null || !kernel.IsComplete) ||
                stagedKernel != null && !stagedKernel.IsComplete)
            {
                throw new InvalidOperationException("Only a complete snapshot can be published.");
            }

            if (string.IsNullOrEmpty(store.ActiveBuildId))
            {
                throw new InvalidDataException("Complete checkpoint has no persistent build id.");
            }

            ReleasePublisher(abort: false);
            lastPublicationPhase = null;
            lastPublicationProcessedUnitCount = 0;
            publisher = stagedKernel != null
                ? new UnityResDBStagedSnapshotPublisher(
                    settings,
                    stagedKernel.GetResult(),
                    store.ActiveBuildId,
                    stagedResDbRoot,
                    bulkRecovery: stagedBulkRecovery)
                : publisherFactory(kernel.GetResult(), store.ActiveBuildId);
            if (publisher == null)
            {
                throw new InvalidDataException("Snapshot publisher factory returned null.");
            }

            State = UnityResDBCoordinatorState.Publishing;
        }

        private void StepPublisher()
        {
            UnityResDBBuildEpoch before;
            try
            {
                before = environment.CaptureEpoch(settings);
            }
            catch (Exception exception)
            {
                Fail("Build epoch could not be read before a publication step.", exception);
                return;
            }

            if (!before.Equals(buildEpoch))
            {
                Invalidate("AssetDatabase epoch changed before a publication step.");
                return;
            }

            try
            {
                publisher.Step(stepBudget, maxOperationsPerTick);
            }
            catch (Exception exception)
            {
                Fail("Snapshot publication step failed.", exception);
                return;
            }

            UnityResDBBuildEpoch after;
            try
            {
                after = environment.CaptureEpoch(settings);
            }
            catch (Exception exception)
            {
                Fail("Build epoch could not be read after a publication step.", exception);
                return;
            }

            if (!after.Equals(before) || !after.Equals(buildEpoch))
            {
                Invalidate("AssetDatabase epoch changed during a publication step.");
                return;
            }

            if (publisher.IsFailed)
            {
                Fail(
                    "Snapshot publication failed.",
                    new InvalidDataException(publisher.LastError));
                return;
            }

            if (publisher.IsReadyToCommit)
            {
                try
                {
                    publisher.Commit();
                }
                catch (Exception exception)
                {
                    Fail("Snapshot publication commit failed.", exception);
                    return;
                }

                if (publisher.IsFailed)
                {
                    Fail(
                        "Snapshot publication commit failed.",
                        new InvalidDataException(publisher.LastError));
                    return;
                }
            }

            if (publisher.IsComplete)
            {
                State = UnityResDBCoordinatorState.Complete;
                ReleasePublisher(abort: false);
                if (useStagedKernel)
                {
                    try
                    {
                        UnityResDBBuildRetention.CleanupCompletedBuild(
                            settings,
                            lifecycleGeneration,
                            store.CheckpointRoot,
                            stagedResDbRoot);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogWarning(
                            "Unity ResDB published successfully, but stale build artifact cleanup failed.\n" +
                            exception);
                    }
                }
            }
        }

        private bool IsEditorBusy()
        {
            return environment.IsCompiling ||
                environment.IsUpdating ||
                environment.IsPlayingOrWillChangePlaymode;
        }

        private bool AdvanceQuietWindow()
        {
            if (quietSatisfied)
            {
                return true;
            }

            if (!quietStarted)
            {
                quietStarted = true;
                quietSince = environment.TimeSinceStartup;
                quietUpdateCount = 1;
            }
            else
            {
                quietUpdateCount++;
            }

            quietSatisfied = quietUpdateCount >= idleUpdateCount &&
                environment.TimeSinceStartup - quietSince >= quietSeconds;
            return quietSatisfied;
        }

        private void ResetQuietWindow()
        {
            quietStarted = false;
            quietSatisfied = false;
            quietSince = 0d;
            quietUpdateCount = 0;
        }

        private bool HasActiveWork()
        {
            return State == UnityResDBCoordinatorState.WaitingForIdle ||
                State == UnityResDBCoordinatorState.Restoring ||
                State == UnityResDBCoordinatorState.Running ||
                State == UnityResDBCoordinatorState.Publishing ||
                State == UnityResDBCoordinatorState.PausedBusy ||
                State == UnityResDBCoordinatorState.PausedManual ||
                State == UnityResDBCoordinatorState.PausedResourceLimit;
        }

        private void Invalidate(string reason)
        {
            LastInvalidationReason = reason;
            stagedKernel?.Dispose();
            stagedKernel = null;
            kernel = null;
            progressBuffer = null;
            buildEpoch = null;
            ReleasePublisher(abort: true);
            lastPublicationPhase = null;
            lastPublicationProcessedUnitCount = 0;
            restoreSession = null;
            restoreRequested = false;
            lifecycleGeneration = null;
            State = UnityResDBCoordinatorState.WaitingForIdle;
            ResetQuietWindow();
        }

        private void ClearRequests()
        {
            restoreRequested = false;
        }

        private void Fail(string message, Exception exception)
        {
            LastError = message + Environment.NewLine + exception;
            State = UnityResDBCoordinatorState.Failed;
            restoreRequested = false;
            checkpointRequested = false;
            restoreSession = null;
            ReleasePublisher(abort: true);
            TryPersistProducerFailure();
        }

        private void EnsureProducerBuilding(string generation)
        {
            if (string.IsNullOrEmpty(generation))
            {
                throw new InvalidDataException("Producer building state requires a generation.");
            }

            var current = producerStateStore.LoadOrCreate();
            if (current.Active != null && string.Equals(
                current.Active.Generation,
                generation,
                StringComparison.Ordinal))
            {
                return;
            }

            if (string.Equals(current.Phase, UnityResDBProducerPhases.Building, StringComparison.Ordinal) &&
                string.Equals(current.SettingsHash, settings.SettingsHash, StringComparison.Ordinal) &&
                string.Equals(current.StagingGeneration, generation, StringComparison.Ordinal) &&
                current.LastError == null)
            {
                return;
            }

            producerStateStore.WriteBuilding(current, generation);
        }

        private void TryPersistProducerFailure()
        {
            if (string.IsNullOrEmpty(lifecycleGeneration))
            {
                return;
            }

            try
            {
                var current = producerStateStore.LoadOrCreate();
                var alreadyFailedForGeneration = string.Equals(
                        current.Phase,
                        UnityResDBProducerPhases.Failed,
                        StringComparison.Ordinal) &&
                    (string.Equals(
                         current.StagingGeneration,
                         lifecycleGeneration,
                         StringComparison.Ordinal) ||
                     (current.Active != null && string.Equals(
                         current.Active.Generation,
                         lifecycleGeneration,
                         StringComparison.Ordinal)));
                if (!alreadyFailedForGeneration)
                {
                    producerStateStore.WriteFailed(current, lifecycleGeneration, LastError);
                }
            }
            catch (Exception stateException)
            {
                LastError += Environment.NewLine +
                    "Producer failure state could not be written." + Environment.NewLine +
                    stateException;
            }
        }

        private void TryPersistProducerResourceLimit()
        {
            if (string.IsNullOrEmpty(lifecycleGeneration))
            {
                return;
            }

            try
            {
                var current = producerStateStore.LoadOrCreate();
                producerStateStore.WriteResourceLimit(
                    current,
                    lifecycleGeneration,
                    LastError ?? "resource_limit");
            }
            catch (Exception stateException)
            {
                LastError += Environment.NewLine +
                    "Producer resource-limit state could not be written." + Environment.NewLine +
                    stateException;
            }
        }

        private void ReleasePublisher(bool abort)
        {
            var ownedPublisher = publisher;
            publisher = null;
            if (ownedPublisher == null)
            {
                return;
            }

            lastPublicationPhase = ownedPublisher.Phase;
            lastPublicationProcessedUnitCount = ownedPublisher.ProcessedUnitCount;
            Exception cleanupException = null;
            if (abort)
            {
                try
                {
                    ownedPublisher.Abort();
                }
                catch (Exception exception)
                {
                    cleanupException = exception;
                }
            }

            try
            {
                ownedPublisher.Dispose();
            }
            catch (Exception exception)
            {
                cleanupException = cleanupException == null
                    ? exception
                    : new AggregateException(cleanupException, exception);
            }

            if (cleanupException == null)
            {
                return;
            }

            if (State == UnityResDBCoordinatorState.Failed)
            {
                LastError += Environment.NewLine +
                    "Snapshot publisher cleanup also failed." + Environment.NewLine +
                    cleanupException;
            }
            else
            {
                Debug.LogError("Unity ResDB publisher cleanup failed.\n" + cleanupException);
            }
        }
    }
}
