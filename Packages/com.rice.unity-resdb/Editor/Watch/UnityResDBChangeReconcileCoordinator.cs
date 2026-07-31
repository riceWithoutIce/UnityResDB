using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal enum UnityResDBChangeCoordinatorState
    {
        Dormant,
        WaitingForIdle,
        LoadingActiveGraph,
        ReadingFinalFacts,
        Publishing,
        PausedBusy,
        PausedManual,
        Complete,
        BulkRequired,
        Failed
    }

    internal enum UnityResDBChangeCommitFaultPoint
    {
        BeforeProducerStateCommit,
        BeforeQueueAcknowledge,
        BeforeCleanStateCommit
    }

    internal sealed class UnityResDBChangeReconcileCoordinator : IDisposable
    {
        private const int DefaultIdleUpdateCount = 2;
        private const int DefaultMaxOperationsPerTick = 16;
        private const double DefaultQuietSeconds = 0.5d;

        private readonly IUnityResDBAssetDatabase database;
        private readonly IUnityResDBEditorEnvironment environment;
        private readonly Action<UnityResDBChangeCommitFaultPoint> faultInjector;
        private readonly Func<Task<UnityResDBPublishedSnapshot>> graphLoader;
        private readonly int idleUpdateCount;
        private readonly int maxOperationsPerTick;
        private readonly Func<long> observationRevision;
        private readonly Func<string, UnityResDBSettings> settingsLoader;
        private readonly Func<UnityResDBDelta, UnityResDBProducerActive, UnityResDBPublishedDelta>
            publishDelta;
        private readonly double quietSeconds;
        private readonly UnityResDBChangeQueueStore queueStore;
        private readonly UnityResDBSettings settings;
        private readonly UnityResDBProducerStateStore stateStore;
        private readonly TimeSpan stepBudget;

        private UnityResDBBuildEpoch attemptEpoch;
        private long attemptObservationRevision;
        private UnityResDBProducerState baselineState;
        private bool disposed;
        private Task<UnityResDBPublishedSnapshot> graphLoadTask;
        private bool manualPause;
        private IReadOnlyList<UnityResDBCommittedChangeBatch> selectedBatches;
        private UnityResDBIncrementalReconcileSession session;
        private bool quietStarted;
        private bool quietSatisfied;
        private double quietSince;
        private int quietUpdateCount;

        public UnityResDBChangeReconcileCoordinator(
            UnityResDBSettings settings,
            IUnityResDBEditorEnvironment environment,
            Func<long> observationRevision,
            string resDbRootOverride = null)
            : this(
                settings,
                environment,
                observationRevision,
                new UnityResDBAssetDatabase(),
                new UnityResDBChangeQueueStore(settings, resDbRootOverride),
                new UnityResDBProducerStateStore(settings, resDbRootOverride),
                TimeSpan.FromMilliseconds(2),
                DefaultMaxOperationsPerTick,
                DefaultIdleUpdateCount,
                DefaultQuietSeconds,
                () => Task.Run(() => new UnityResDBPublishedSnapshotReader(
                    settings,
                    resDbRootOverride).ReadActive()),
                (delta, active) => new UnityResDBDeltaPublisher(
                    settings,
                    resDbRootOverride).RecoverOrPublish(delta, active),
                null)
        {
        }

        internal UnityResDBChangeReconcileCoordinator(
            UnityResDBSettings settings,
            IUnityResDBEditorEnvironment environment,
            Func<long> observationRevision,
            IUnityResDBAssetDatabase database,
            UnityResDBChangeQueueStore queueStore,
            UnityResDBProducerStateStore stateStore,
            TimeSpan stepBudget,
            int maxOperationsPerTick,
            int idleUpdateCount,
            double quietSeconds,
            Func<Task<UnityResDBPublishedSnapshot>> graphLoader,
            Func<UnityResDBDelta, UnityResDBProducerActive, UnityResDBPublishedDelta> publishDelta,
            Action<UnityResDBChangeCommitFaultPoint> faultInjector,
            Func<string, UnityResDBSettings> settingsLoader = null)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.environment = environment ?? throw new ArgumentNullException(nameof(environment));
            this.observationRevision = observationRevision ??
                throw new ArgumentNullException(nameof(observationRevision));
            this.database = database ?? throw new ArgumentNullException(nameof(database));
            this.queueStore = queueStore ?? throw new ArgumentNullException(nameof(queueStore));
            this.stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
            this.graphLoader = graphLoader ?? throw new ArgumentNullException(nameof(graphLoader));
            this.publishDelta = publishDelta ?? throw new ArgumentNullException(nameof(publishDelta));
            this.faultInjector = faultInjector;
            this.settingsLoader = settingsLoader ?? UnityResDBSettings.Load;
            if (stepBudget < TimeSpan.Zero || maxOperationsPerTick <= 0 ||
                idleUpdateCount <= 0 || quietSeconds < 0d)
            {
                throw new ArgumentOutOfRangeException(
                    "Reconcile coordinator budgets must be non-negative and bounded.");
            }

            this.stepBudget = stepBudget;
            this.maxOperationsPerTick = maxOperationsPerTick;
            this.idleUpdateCount = idleUpdateCount;
            this.quietSeconds = quietSeconds;
            State = UnityResDBChangeCoordinatorState.Dormant;
        }

        public UnityResDBChangeCoordinatorState State { get; private set; }

        public string LastError { get; private set; }

        public long ProcessedUnitCount => session?.ProcessedUnitCount ?? 0;

        public int SelectedBatchCount => selectedBatches?.Count ?? 0;

        public long SelectedEventCount => selectedBatches == null
            ? 0
            : selectedBatches.Sum(batch => batch.Batch.EventCount);

        public UnityResDBIncrementalReconcilePhase? ReconcilePhase => session?.Phase;

        public void Start()
        {
            ThrowIfDisposed();
            LastError = null;
            State = UnityResDBChangeCoordinatorState.WaitingForIdle;
            ResetQuietWindow();
        }

        public void NotifyObservationChanged()
        {
            if (disposed || State == UnityResDBChangeCoordinatorState.Complete ||
                State == UnityResDBChangeCoordinatorState.BulkRequired ||
                State == UnityResDBChangeCoordinatorState.Failed)
            {
                return;
            }

            ResetAttemptAfterReadCompletes();
            State = UnityResDBChangeCoordinatorState.WaitingForIdle;
            ResetQuietWindow();
        }

        public bool Pause()
        {
            if (disposed || manualPause ||
                State == UnityResDBChangeCoordinatorState.Complete ||
                State == UnityResDBChangeCoordinatorState.BulkRequired ||
                State == UnityResDBChangeCoordinatorState.Failed)
            {
                return false;
            }

            manualPause = true;
            State = UnityResDBChangeCoordinatorState.PausedManual;
            ResetQuietWindow();
            return true;
        }

        public bool Resume()
        {
            if (disposed || !manualPause || State == UnityResDBChangeCoordinatorState.Failed)
            {
                return false;
            }

            manualPause = false;
            State = UnityResDBChangeCoordinatorState.WaitingForIdle;
            ResetQuietWindow();
            return true;
        }

        public void Tick()
        {
            ThrowIfDisposed();
            if (State == UnityResDBChangeCoordinatorState.Dormant ||
                State == UnityResDBChangeCoordinatorState.Complete ||
                State == UnityResDBChangeCoordinatorState.BulkRequired ||
                State == UnityResDBChangeCoordinatorState.Failed)
            {
                return;
            }

            if (manualPause)
            {
                State = UnityResDBChangeCoordinatorState.PausedManual;
                ResetQuietWindow();
                return;
            }

            if (IsEditorBusy())
            {
                State = UnityResDBChangeCoordinatorState.PausedBusy;
                ResetQuietWindow();
                return;
            }

            if (!AdvanceQuietWindow())
            {
                State = UnityResDBChangeCoordinatorState.WaitingForIdle;
                return;
            }

            try
            {
                if (graphLoadTask == null && session == null)
                {
                    BeginAttempt();
                    return;
                }

                if (graphLoadTask != null)
                {
                    PollGraphLoad();
                    return;
                }

                StepSession();
            }
            catch (Exception exception)
            {
                Fail("Incremental reconciliation failed.", exception);
            }
        }

        public void Dispose()
        {
            disposed = true;
            session = null;
            selectedBatches = null;
            baselineState = null;
            attemptEpoch = null;
        }

        private void BeginAttempt()
        {
            var state = stateStore.LoadOrCreate();
            if (settings.ProtocolSchemaVersion == UnityResDBProtocol.ReferenceTargetSchemaVersion &&
                (state.Dirty || state.PendingCount != 0))
            {
                State = UnityResDBChangeCoordinatorState.BulkRequired;
                LastError =
                    "Protocol v2 routes pending changes through the bounded authoritative builder.";
                return;
            }

            IReadOnlyList<UnityResDBCommittedChangeBatch> pending;
            try
            {
                var recovery = new UnityResDBInterruptedCommitRecovery(
                    settings,
                    queueStore,
                    stateStore);
                if (recovery.TryRecover(state, out var recovered))
                {
                    state = recovered;
                }

                pending = queueStore.LoadPending();
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is InvalidOperationException ||
                exception is OverflowException)
            {
                State = UnityResDBChangeCoordinatorState.BulkRequired;
                LastError = "Interrupted or invalid queue state requires bulk reconciliation." +
                    Environment.NewLine + exception;
                return;
            }

            if (!state.Dirty && state.PendingCount == 0 && pending.Count == 0)
            {
                State = UnityResDBChangeCoordinatorState.Complete;
                return;
            }

            if (pending.Count == 0 || state.PendingCount != pending.Count ||
                state.Active == null || !state.Dirty || state.StagingGeneration != null ||
                !string.Equals(state.SettingsHash, settings.SettingsHash, StringComparison.Ordinal) ||
                !string.Equals(
                    state.Active.SettingsHash,
                    settings.SettingsHash,
                    StringComparison.Ordinal))
            {
                State = UnityResDBChangeCoordinatorState.BulkRequired;
                LastError = "Pending queue/state mismatch requires Phase 3 8C bulk recovery.";
                return;
            }

            foreach (var committed in pending)
            {
                var batch = committed.Batch;
                if (batch.RequiresBulkReconcile ||
                    !string.Equals(
                        batch.ProducerVersion,
                        UnityResDBBuildEpoch.PackageVersion,
                        StringComparison.Ordinal) ||
                    !string.Equals(batch.SettingsHash, settings.SettingsHash, StringComparison.Ordinal) ||
                    !Equals(batch.BaseActive, state.Active))
                {
                    State = UnityResDBChangeCoordinatorState.BulkRequired;
                    LastError = "Pending batches require Phase 3 8C bulk reconciliation.";
                    return;
                }
            }

            selectedBatches = pending;
            baselineState = stateStore.WriteReconciling(state);
            attemptObservationRevision = observationRevision();
            attemptEpoch = environment.CaptureEpoch(settings);
            graphLoadTask = graphLoader();
            if (graphLoadTask == null)
            {
                throw new InvalidDataException("Active graph loader returned no task.");
            }

            State = UnityResDBChangeCoordinatorState.LoadingActiveGraph;
        }

        private void PollGraphLoad()
        {
            State = UnityResDBChangeCoordinatorState.LoadingActiveGraph;
            if (!graphLoadTask.IsCompleted)
            {
                return;
            }

            if (graphLoadTask.IsCanceled)
            {
                RestartAttempt();
                return;
            }

            if (graphLoadTask.IsFaulted)
            {
                throw graphLoadTask.Exception?.GetBaseException() ??
                    new InvalidDataException("Active graph load failed without an exception.");
            }

            var published = graphLoadTask.Result;
            graphLoadTask = null;
            if (observationRevision() != attemptObservationRevision ||
                !environment.CaptureEpoch(settings).Equals(attemptEpoch) ||
                !published.ProducerStateStable ||
                !published.ProducerState.Equals(baselineState))
            {
                RestartAttempt();
                return;
            }

            session = new UnityResDBIncrementalReconcileSession(
                settings,
                database,
                published,
                selectedBatches);
            State = UnityResDBChangeCoordinatorState.ReadingFinalFacts;
        }

        private void StepSession()
        {
            if (observationRevision() != attemptObservationRevision)
            {
                RestartAttempt();
                return;
            }

            var before = environment.CaptureEpoch(settings);
            if (!before.Equals(attemptEpoch))
            {
                RestartAttempt();
                return;
            }

            State = UnityResDBChangeCoordinatorState.ReadingFinalFacts;
            session.Step(stepBudget, maxOperationsPerTick);
            var after = environment.CaptureEpoch(settings);
            if (!after.Equals(before) || !after.Equals(attemptEpoch))
            {
                RestartAttempt();
                return;
            }

            if (session.IsFailed)
            {
                throw new InvalidDataException(session.LastError);
            }

            if (!session.IsComplete)
            {
                return;
            }

            Commit();
        }

        private void Commit()
        {
            State = UnityResDBChangeCoordinatorState.Publishing;
            var currentSettings = settingsLoader(settings.ProjectRoot);
            if (!string.Equals(currentSettings.ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(currentSettings.InstanceId, settings.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(currentSettings.SettingsHash, settings.SettingsHash, StringComparison.Ordinal) ||
                observationRevision() != attemptObservationRevision ||
                !environment.CaptureEpoch(settings).Equals(attemptEpoch) ||
                !stateStore.LoadOrCreate().Equals(baselineState) ||
                !SameBatchSet(queueStore.LoadPending(), selectedBatches))
            {
                RestartAttempt();
                return;
            }

            var published = publishDelta(session.Delta, baselineState.Active);
            faultInjector?.Invoke(UnityResDBChangeCommitFaultPoint.BeforeProducerStateCommit);
            var publishedState = stateStore.WritePublishedDelta(baselineState, published.Active);
            faultInjector?.Invoke(UnityResDBChangeCommitFaultPoint.BeforeQueueAcknowledge);
            queueStore.AcknowledgeAll(selectedBatches, published.Active);
            faultInjector?.Invoke(UnityResDBChangeCommitFaultPoint.BeforeCleanStateCommit);
            stateStore.WriteAcknowledged(publishedState, 0);
            State = UnityResDBChangeCoordinatorState.Complete;
        }

        private void RestartAttempt()
        {
            if (graphLoadTask != null && !graphLoadTask.IsCompleted)
            {
                ResetAttemptAfterReadCompletes();
                return;
            }

            graphLoadTask = null;
            session = null;
            selectedBatches = null;
            baselineState = null;
            attemptEpoch = null;
            State = UnityResDBChangeCoordinatorState.WaitingForIdle;
            ResetQuietWindow();
        }

        private void ResetAttemptAfterReadCompletes()
        {
            session = null;
            selectedBatches = null;
            baselineState = null;
            attemptEpoch = null;
        }

        private void Fail(string message, Exception exception)
        {
            LastError = message + Environment.NewLine + exception;
            State = UnityResDBChangeCoordinatorState.Failed;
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

        private static bool SameBatchSet(
            IReadOnlyList<UnityResDBCommittedChangeBatch> left,
            IReadOnlyList<UnityResDBCommittedChangeBatch> right)
        {
            if (left == null || right == null || left.Count != right.Count)
            {
                return false;
            }

            return left
                .Select(BatchKey)
                .OrderBy(value => value, StringComparer.Ordinal)
                .SequenceEqual(
                    right.Select(BatchKey).OrderBy(value => value, StringComparer.Ordinal),
                    StringComparer.Ordinal);
        }

        private static string BatchKey(UnityResDBCommittedChangeBatch batch)
        {
            return batch.Batch.BatchId + "|" + batch.Sha256 + "|" +
                Path.GetFileName(batch.Path);
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(UnityResDBChangeReconcileCoordinator));
            }
        }
    }
}
