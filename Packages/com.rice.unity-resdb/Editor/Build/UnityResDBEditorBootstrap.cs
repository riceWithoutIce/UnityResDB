using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    [InitializeOnLoad]
    internal static class UnityResDBEditorBootstrap
    {
        private static readonly string ProjectRoot = Path.GetFullPath(
            Path.Combine(Application.dataPath, ".."));
        private static readonly UnityResDBActivationStore ActivationStore =
            new UnityResDBActivationStore(ProjectRoot);
        private static readonly UnityResDBRunControlStore RunControlStore =
            new UnityResDBRunControlStore(ProjectRoot);

        private static UnityResDBSnapshotCoordinator coordinator;
        private static UnityResDBChangeReconcileCoordinator changeCoordinator;
        private static string bootstrapError;
        private static bool bulkRecoveryRequested;
        private static long observationRevision;
        private static bool automaticStartupPending = true;
        private static bool disabledInImportWorker;
        private static bool hasPendingChanges;
        private static bool initializationFailed;
        private static bool isActivated;
        private static bool isPaused;
        private static bool retryRequested;
        private static bool resourceLimitBlocked;
        private static bool updateSubscribed;
        private static bool workerProcessChecked;

        static UnityResDBEditorBootstrap()
        {
            if (IsImportWorkerCommandLine())
            {
                disabledInImportWorker = true;
                return;
            }

            SubscribeUpdate();
            AssemblyReloadEvents.beforeAssemblyReload += FlushForShutdown;
            EditorApplication.quitting += FlushForShutdown;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        public static UnityResDBCoordinatorState State => coordinator == null
            ? UnityResDBCoordinatorState.Dormant
            : coordinator.State;

        public static string LastError => changeCoordinator != null
            ? changeCoordinator.LastError ?? bootstrapError
            : coordinator == null ? bootstrapError : coordinator.LastError;

        public static UnityResDBChangeCoordinatorState ChangeState => changeCoordinator == null
            ? UnityResDBChangeCoordinatorState.Dormant
            : changeCoordinator.State;

        public static UnityResDBIncrementalReconcilePhase? ChangePhase =>
            changeCoordinator?.ReconcilePhase;

        public static int PendingBatchCount => changeCoordinator?.SelectedBatchCount ?? 0;

        public static long PendingEventCount => changeCoordinator?.SelectedEventCount ?? 0;

        public static string LastInvalidationReason => coordinator == null
            ? null
            : coordinator.LastInvalidationReason;

        public static long ProcessedUnitCount => changeCoordinator != null
            ? changeCoordinator.ProcessedUnitCount
            : coordinator == null ? 0 : coordinator.ProcessedUnitCount;

        public static UnityResDBSnapshotPhase? SnapshotPhase => coordinator == null
            ? (UnityResDBSnapshotPhase?)null
            : coordinator.SnapshotPhase;

        public static UnityResDBSnapshotPublicationPhase? PublicationPhase => coordinator == null
            ? (UnityResDBSnapshotPublicationPhase?)null
            : coordinator.PublicationPhase;

        public static long PublicationProcessedUnitCount => coordinator == null
            ? 0
            : coordinator.PublicationProcessedUnitCount;

        public static bool IsEditorBusy => EditorApplication.isCompiling ||
            EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode;

        public static bool CanRetry => isActivated && !isPaused &&
            (initializationFailed ||
                resourceLimitBlocked ||
                (coordinator != null &&
                    (coordinator.State == UnityResDBCoordinatorState.Failed ||
                     coordinator.State == UnityResDBCoordinatorState.PausedResourceLimit)) ||
                (changeCoordinator != null &&
                    changeCoordinator.State == UnityResDBChangeCoordinatorState.Failed));

        public static bool HasPendingChanges => hasPendingChanges;

        public static bool IsActivated => isActivated;

        public static bool IsPaused => isPaused;

        internal static bool IsImportWorkerProcess => disabledInImportWorker ||
            IsImportWorkerCommandLine();

        public static void StartBuild()
        {
            if (disabledInImportWorker || hasPendingChanges || changeCoordinator != null)
            {
                return;
            }

            if (coordinator != null && IsCoordinatorActive(coordinator.State))
            {
                return;
            }

            try
            {
                coordinator?.FlushForShutdown();
                coordinator = null;
                var settings = UnityResDBSettings.Load(ProjectRoot);
                settings.RequireBoundedProducerProtocol();
                if (RunControlStore.HasPauseFile)
                {
                    throw new InvalidOperationException(
                        "Unity ResDB is persistently paused. Use Resume before starting a build.");
                }

                var stateStore = new UnityResDBProducerStateStore(settings);
                if (stateStore.TryLoadExisting(out var state) && state.Active != null)
                {
                    stateStore.WriteDirtyFence(state);
                    hasPendingChanges = true;
                }

                ActivationStore.Activate(settings, Application.unityVersion);
                isActivated = true;
                isPaused = false;
                initializationFailed = false;
                bootstrapError = null;
                retryRequested = false;
                automaticStartupPending = true;
                SubscribeUpdate();
            }
            catch (Exception exception)
            {
                initializationFailed = true;
                bootstrapError = exception.ToString();
                Debug.LogError("Unity ResDB activation failed.\n" + exception);
                UnsubscribeUpdate();
            }
        }

        internal static void NotifyPendingChanges()
        {
            if (IsImportWorkerProcess)
            {
                return;
            }

            observationRevision = observationRevision == long.MaxValue
                ? 0
                : observationRevision + 1;
            hasPendingChanges = true;
            retryRequested = false;
            initializationFailed = false;
            bootstrapError = null;
            if (IsPersistentlyPaused(out var pauseError))
            {
                isPaused = true;
                automaticStartupPending = false;
                bootstrapError = pauseError;
                coordinator?.FlushForShutdown();
                coordinator = null;
                changeCoordinator?.Dispose();
                changeCoordinator = null;
                UnsubscribeUpdate();
                return;
            }

            isPaused = false;
            automaticStartupPending = true;
            if (coordinator != null)
            {
                coordinator.FlushForShutdown();
                coordinator = null;
            }

            changeCoordinator?.NotifyObservationChanged();

            SubscribeUpdate();
        }

        public static void RetryBuild()
        {
            if (disabledInImportWorker || !CanRetry)
            {
                return;
            }

            if (!TryValidateActivation(out var activationError))
            {
                isActivated = false;
                bootstrapError = activationError;
                UnsubscribeUpdate();
                return;
            }

            try
            {
                var settings = UnityResDBSettings.Load(ProjectRoot);
                settings.RequireBoundedProducerProtocol();
                var stateStore = new UnityResDBProducerStateStore(settings);
                if (stateStore.TryLoadExisting(out var resourceState) && string.Equals(
                    resourceState.Phase,
                    UnityResDBProducerPhases.ResourceLimit,
                    StringComparison.Ordinal))
                {
                    if (string.IsNullOrEmpty(resourceState.StagingGeneration))
                    {
                        throw new InvalidDataException(
                            "Resource-limited producer has no resumable staging generation.");
                    }

                    stateStore.WriteBuilding(resourceState, resourceState.StagingGeneration);
                    UnityResDBResourceGuard.ClearStatus(ProjectRoot);
                }

                resourceLimitBlocked = false;
                isPaused = false;
            }
            catch (Exception exception)
            {
                initializationFailed = true;
                bootstrapError = exception.ToString();
                UnsubscribeUpdate();
                return;
            }

            initializationFailed = false;
            bootstrapError = null;
            retryRequested = !hasPendingChanges;
            automaticStartupPending = hasPendingChanges;
            coordinator?.FlushForShutdown();
            coordinator = null;
            changeCoordinator?.Dispose();
            changeCoordinator = null;
            SubscribeUpdate();
        }

        public static void Deactivate()
        {
            if (disabledInImportWorker)
            {
                return;
            }

            Exception deactivationError = null;
            try
            {
                changeCoordinator?.Dispose();
                changeCoordinator = null;
                coordinator?.FlushForShutdown();
                coordinator = null;

                var settings = UnityResDBSettings.LoadWithoutAssetDatabase(ProjectRoot);
                var stateStore = new UnityResDBProducerStateStore(settings);
                if (stateStore.TryLoadExisting(out var state) && state.Active != null)
                {
                    stateStore.WriteDirtyFence(state);
                }
            }
            catch (Exception exception)
            {
                deactivationError = exception;
            }

            try
            {
                ActivationStore.Deactivate();
            }
            catch (Exception exception)
            {
                deactivationError = deactivationError == null
                    ? exception
                    : new AggregateException(deactivationError, exception);
            }

            try
            {
                RunControlStore.Resume();
            }
            catch (Exception exception)
            {
                deactivationError = deactivationError == null
                    ? exception
                    : new AggregateException(deactivationError, exception);
            }

            bulkRecoveryRequested = false;
            automaticStartupPending = false;
            hasPendingChanges = false;
            initializationFailed = false;
            isActivated = false;
            isPaused = false;
            retryRequested = false;
            resourceLimitBlocked = false;
            UnsubscribeUpdate();
            bootstrapError = deactivationError?.ToString();
            if (deactivationError != null)
            {
                Debug.LogError("Unity ResDB deactivation completed with an error.\n" + deactivationError);
            }
        }

        public static void PauseBuild()
        {
            if (disabledInImportWorker || !isActivated)
            {
                return;
            }

            try
            {
                var settings = UnityResDBSettings.LoadWithoutAssetDatabase(ProjectRoot);
                settings.RequireBoundedProducerProtocol();
                if (!ActivationStore.TryValidate(
                    settings,
                    Application.unityVersion,
                    out var activationError))
                {
                    throw new InvalidDataException(
                        activationError ?? "Unity ResDB activation is missing.");
                }

                RunControlStore.Pause(settings, Application.unityVersion);
                isPaused = true;
                automaticStartupPending = false;
                retryRequested = false;
                changeCoordinator?.Pause();
                coordinator?.Pause();
                UnsubscribeUpdate();
                bootstrapError = null;
            }
            catch (Exception exception)
            {
                bootstrapError = exception.ToString();
                Debug.LogError("Unity ResDB pause failed.\n" + exception);
            }
        }

        public static void ResumeBuild()
        {
            if (disabledInImportWorker)
            {
                return;
            }

            try
            {
                RunControlStore.Resume();
                isPaused = false;
                initializationFailed = false;
                bootstrapError = null;
            }
            catch (Exception exception)
            {
                bootstrapError = exception.ToString();
                return;
            }

            if (changeCoordinator != null)
            {
                if (changeCoordinator.Resume())
                {
                    SubscribeUpdate();
                }

                return;
            }

            if (coordinator != null && coordinator.Resume())
            {
                SubscribeUpdate();
                return;
            }

            automaticStartupPending = true;
            SubscribeUpdate();
        }

        public static void CheckpointNow()
        {
            if (coordinator == null)
            {
                return;
            }

            coordinator.RequestCheckpoint();
            coordinator.FlushCheckpointNow();
        }

        private static void OnUpdate()
        {
            if (disabledInImportWorker || initializationFailed)
            {
                UnsubscribeUpdate();
                return;
            }

            if (IsPersistentlyPaused(out var pauseError))
            {
                isPaused = true;
                automaticStartupPending = false;
                bootstrapError = pauseError;
                UnsubscribeUpdate();
                return;
            }

            isPaused = false;

            if (!workerProcessChecked)
            {
                if (IsEditorBusy)
                {
                    return;
                }

                workerProcessChecked = true;
                if (AssetDatabase.IsAssetImportWorkerProcess())
                {
                    disabledInImportWorker = true;
                    UnsubscribeUpdate();
                    return;
                }
            }

            if (changeCoordinator != null)
            {
                changeCoordinator.Tick();
                if (changeCoordinator.State == UnityResDBChangeCoordinatorState.Complete)
                {
                    changeCoordinator.Dispose();
                    changeCoordinator = null;
                    hasPendingChanges = false;
                    automaticStartupPending = false;
                    bootstrapError = null;
                    UnsubscribeUpdate();
                }
                else if (changeCoordinator.State == UnityResDBChangeCoordinatorState.BulkRequired ||
                    changeCoordinator.State == UnityResDBChangeCoordinatorState.Failed)
                {
                    bootstrapError = changeCoordinator.LastError;
                    hasPendingChanges = true;
                    if (changeCoordinator.State == UnityResDBChangeCoordinatorState.BulkRequired)
                    {
                        changeCoordinator.Dispose();
                        changeCoordinator = null;
                        bulkRecoveryRequested = true;
                        automaticStartupPending = true;
                    }
                    else
                    {
                        UnsubscribeUpdate();
                    }
                }

                return;
            }

            if (coordinator == null)
            {
                if (!retryRequested && !automaticStartupPending)
                {
                    UnsubscribeUpdate();
                    return;
                }

                if (IsEditorBusy)
                {
                    return;
                }

                try
                {
                    UnityResDBStartupPlan plan;
                    if (bulkRecoveryRequested)
                    {
                        var settings = UnityResDBSettings.Load(ProjectRoot);
                        settings.RequireBoundedProducerProtocol();
                        if (!ActivationStore.TryValidate(
                            settings,
                            Application.unityVersion,
                            out var activationError))
                        {
                            plan = new UnityResDBStartupPlan(
                                UnityResDBStartupAction.Dormant,
                                settings,
                                activationError: activationError);
                        }
                        else
                        {
                            plan = new UnityResDBStartupPlan(
                                UnityResDBStartupAction.StartNew,
                                settings,
                                new UnityResDBCheckpointStore(settings),
                                new UnityResDBProducerStateStore(settings),
                                isActivated: true);
                        }
                    }
                    else
                    {
                        plan = new UnityResDBStartupPlanner(ProjectRoot).Evaluate(
                            isBusy: false,
                            isImportWorker: false);
                    }

                    if (plan.Action == UnityResDBStartupAction.Wait)
                    {
                        return;
                    }

                    if (plan.Action == UnityResDBStartupAction.Disabled)
                    {
                        disabledInImportWorker = true;
                        UnsubscribeUpdate();
                        return;
                    }

                    isActivated = plan.IsActivated;

                    if (plan.Action == UnityResDBStartupAction.Dormant)
                    {
                        retryRequested = false;
                        automaticStartupPending = false;
                        bootstrapError = plan.ActivationError;
                        UnsubscribeUpdate();
                        return;
                    }

                    if (plan.Action == UnityResDBStartupAction.Paused)
                    {
                        retryRequested = false;
                        automaticStartupPending = false;
                        isPaused = true;
                        bootstrapError = plan.ActivationError;
                        UnsubscribeUpdate();
                        return;
                    }

                    if (plan.Action == UnityResDBStartupAction.ResourceLimited)
                    {
                        retryRequested = false;
                        automaticStartupPending = false;
                        resourceLimitBlocked = true;
                        bootstrapError = plan.ActivationError;
                        UnsubscribeUpdate();
                        return;
                    }

                    if (plan.Action == UnityResDBStartupAction.CleanupCompleted)
                    {
                        UnityResDBBuildRetention.CleanupCompletedBuild(
                            plan.Settings,
                            plan.CompletedGeneration,
                            plan.CheckpointStore.CheckpointRoot,
                            plan.ProducerStateStore.ResDbRoot);
                        retryRequested = false;
                        automaticStartupPending = plan.ContinueAfterCleanup;
                        hasPendingChanges = plan.ContinueAfterCleanup;
                        bootstrapError = null;
                        if (!plan.ContinueAfterCleanup)
                        {
                            UnsubscribeUpdate();
                        }

                        return;
                    }

                    if (plan.Action == UnityResDBStartupAction.PendingChanges)
                    {
                        retryRequested = false;
                        automaticStartupPending = false;
                        hasPendingChanges = true;
                        bootstrapError = null;
                        changeCoordinator = new UnityResDBChangeReconcileCoordinator(
                            plan.Settings,
                            new UnityResDBEditorEnvironment(),
                            () => observationRevision,
                            plan.ProducerStateStore.ResDbRoot);
                        changeCoordinator.Start();
                    }
                    else
                    {
                        coordinator = bulkRecoveryRequested
                            ? UnityResDBSnapshotCoordinator.CreateBulkRecovery(
                                plan.Settings,
                                new UnityResDBEditorEnvironment(),
                                plan.CheckpointStore,
                                plan.ProducerStateStore)
                            : new UnityResDBSnapshotCoordinator(
                                plan.Settings,
                                new UnityResDBEditorEnvironment(),
                                plan.CheckpointStore,
                                plan.ProducerStateStore);
                        if (plan.Action == UnityResDBStartupAction.RestoreCheckpoint ||
                            bulkRecoveryRequested && plan.CheckpointStore.HasCheckpointData)
                        {
                            if (!coordinator.RequestRestoreExisting())
                            {
                                throw new InvalidOperationException(
                                    "Startup planner selected checkpoint recovery without checkpoint data.");
                            }
                        }
                        else
                        {
                            coordinator.Start();
                        }

                        retryRequested = false;
                        automaticStartupPending = false;
                        hasPendingChanges = false;
                        bootstrapError = null;
                    }
                }
                catch (Exception exception)
                {
                    initializationFailed = true;
                    bootstrapError = exception.ToString();
                    Debug.LogError("Unity ResDB initialization failed.\n" + exception);
                    UnsubscribeUpdate();
                    return;
                }
            }

            if (changeCoordinator != null)
            {
                changeCoordinator.Tick();
                return;
            }

            coordinator.Tick();
            if (coordinator.State == UnityResDBCoordinatorState.Complete && bulkRecoveryRequested)
            {
                bulkRecoveryRequested = false;
                hasPendingChanges = false;
                automaticStartupPending = false;
                bootstrapError = null;
            }

            if (coordinator.State == UnityResDBCoordinatorState.Complete ||
                coordinator.State == UnityResDBCoordinatorState.Failed ||
                coordinator.State == UnityResDBCoordinatorState.PausedResourceLimit ||
                coordinator.State == UnityResDBCoordinatorState.Dormant)
            {
                resourceLimitBlocked =
                    coordinator.State == UnityResDBCoordinatorState.PausedResourceLimit;
                UnsubscribeUpdate();
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode ||
                change == PlayModeStateChange.EnteredPlayMode)
            {
                FlushForShutdown();
            }
        }

        private static void FlushForShutdown()
        {
            if (changeCoordinator != null)
            {
                changeCoordinator.Dispose();
                changeCoordinator = null;
                automaticStartupPending = hasPendingChanges;
            }

            if (coordinator == null)
            {
                return;
            }

            coordinator.FlushForShutdown();
        }

        private static bool IsImportWorkerCommandLine()
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length; index++)
            {
                var argument = arguments[index];
                if (string.Equals(argument, "-assetImportWorker", StringComparison.OrdinalIgnoreCase) ||
                    argument.StartsWith("-name=AssetImportWorker", StringComparison.OrdinalIgnoreCase) ||
                    (string.Equals(argument, "-name", StringComparison.OrdinalIgnoreCase) &&
                        index + 1 < arguments.Length &&
                        arguments[index + 1].StartsWith(
                            "AssetImportWorker",
                            StringComparison.OrdinalIgnoreCase)))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryValidateActivation(out string error)
        {
            try
            {
                var settings = UnityResDBSettings.LoadWithoutAssetDatabase(ProjectRoot);
                return ActivationStore.TryValidate(settings, Application.unityVersion, out error);
            }
            catch (Exception exception)
            {
                error = exception.ToString();
                return false;
            }
        }

        private static bool IsPersistentlyPaused(out string error)
        {
            try
            {
                error = null;
                return RunControlStore.HasPauseFile;
            }
            catch (Exception exception)
            {
                error = "Unity ResDB run control could not be validated; startup is blocked." +
                    Environment.NewLine + exception;
                return true;
            }
        }

        private static bool IsCoordinatorActive(UnityResDBCoordinatorState state)
        {
            return state == UnityResDBCoordinatorState.WaitingForIdle ||
                state == UnityResDBCoordinatorState.Restoring ||
                state == UnityResDBCoordinatorState.Running ||
                state == UnityResDBCoordinatorState.Publishing ||
                state == UnityResDBCoordinatorState.PausedBusy ||
                state == UnityResDBCoordinatorState.PausedManual;
        }

        private static void SubscribeUpdate()
        {
            if (updateSubscribed)
            {
                return;
            }

            EditorApplication.update += OnUpdate;
            updateSubscribed = true;
        }

        private static void UnsubscribeUpdate()
        {
            if (!updateSubscribed)
            {
                return;
            }

            EditorApplication.update -= OnUpdate;
            updateSubscribed = false;
        }
    }

    internal sealed class UnityResDBBuildWindow : EditorWindow
    {
        [MenuItem("Tools/Unity ResDB/Snapshot Build")]
        private static void Open()
        {
            var window = GetWindow<UnityResDBBuildWindow>();
            window.titleContent = new GUIContent("ResDB Build");
            window.minSize = new Vector2(360f, 180f);
            window.Show();
        }

        private void OnInspectorUpdate()
        {
            Repaint();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Snapshot Build", EditorStyles.boldLabel);
            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField(
                "Mode",
                UnityResDBEditorBootstrap.ChangeState == UnityResDBChangeCoordinatorState.Dormant
                    ? UnityResDBEditorBootstrap.HasPendingChanges
                        ? "Bulk reconcile"
                        : "Snapshot"
                    : "Incremental reconcile");
            EditorGUILayout.LabelField(
                "State",
                UnityResDBEditorBootstrap.IsPaused
                    ? "PausedPersistent"
                    : UnityResDBEditorBootstrap.State.ToString());
            EditorGUILayout.LabelField(
                "Activation",
                UnityResDBEditorBootstrap.IsActivated ? "Active" : "Inactive");
            EditorGUILayout.LabelField(
                "Run gate",
                UnityResDBEditorBootstrap.IsPaused ? "Paused" : "Open");
            EditorGUILayout.LabelField(
                "Phase",
                UnityResDBEditorBootstrap.SnapshotPhase?.ToString() ?? "None");
            EditorGUILayout.LabelField(
                "Publication",
                UnityResDBEditorBootstrap.PublicationPhase?.ToString() ?? "None");
            EditorGUILayout.LabelField(
                "Publication units",
                UnityResDBEditorBootstrap.PublicationProcessedUnitCount.ToString());
            EditorGUILayout.LabelField(
                "Processed units",
                UnityResDBEditorBootstrap.ProcessedUnitCount.ToString());
            if (UnityResDBEditorBootstrap.ChangeState != UnityResDBChangeCoordinatorState.Dormant)
            {
                EditorGUILayout.LabelField(
                    "Reconcile state",
                    UnityResDBEditorBootstrap.ChangeState.ToString());
                EditorGUILayout.LabelField(
                    "Reconcile phase",
                    UnityResDBEditorBootstrap.ChangePhase?.ToString() ?? "None");
                EditorGUILayout.LabelField(
                    "Pending batches",
                    UnityResDBEditorBootstrap.PendingBatchCount.ToString());
                EditorGUILayout.LabelField(
                    "Pending events",
                    UnityResDBEditorBootstrap.PendingEventCount.ToString());
            }
            EditorGUILayout.Space(8f);

            var state = UnityResDBEditorBootstrap.State;
            var changeState = UnityResDBEditorBootstrap.ChangeState;
            using (new EditorGUI.DisabledScope(
                UnityResDBEditorBootstrap.HasPendingChanges ||
                UnityResDBEditorBootstrap.IsPaused ||
                UnityResDBEditorBootstrap.IsEditorBusy ||
                state == UnityResDBCoordinatorState.Running ||
                state == UnityResDBCoordinatorState.WaitingForIdle ||
                state == UnityResDBCoordinatorState.Restoring ||
                state == UnityResDBCoordinatorState.Publishing ||
                state == UnityResDBCoordinatorState.PausedBusy ||
                state == UnityResDBCoordinatorState.PausedManual))
            {
                var retry = UnityResDBEditorBootstrap.CanRetry;
                var startLabel = retry
                    ? "Retry Snapshot"
                    : UnityResDBEditorBootstrap.IsActivated
                        ? "Rebuild Snapshot"
                        : "Activate & Start";
                if (GUILayout.Button(
                    startLabel,
                    GUILayout.Height(26f)))
                {
                    if (retry)
                    {
                        UnityResDBEditorBootstrap.RetryBuild();
                    }
                    else
                    {
                        UnityResDBEditorBootstrap.StartBuild();
                    }
                }
            }

            using (new EditorGUI.DisabledScope(!UnityResDBEditorBootstrap.IsActivated))
            {
                if (GUILayout.Button("Deactivate"))
                {
                    UnityResDBEditorBootstrap.Deactivate();
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(
                    UnityResDBEditorBootstrap.IsPaused ||
                    changeState != UnityResDBChangeCoordinatorState.WaitingForIdle &&
                    changeState != UnityResDBChangeCoordinatorState.LoadingActiveGraph &&
                    changeState != UnityResDBChangeCoordinatorState.ReadingFinalFacts &&
                    changeState != UnityResDBChangeCoordinatorState.Publishing &&
                    changeState != UnityResDBChangeCoordinatorState.PausedBusy &&
                    state != UnityResDBCoordinatorState.Running &&
                    state != UnityResDBCoordinatorState.WaitingForIdle &&
                    state != UnityResDBCoordinatorState.Restoring &&
                    state != UnityResDBCoordinatorState.Publishing &&
                    state != UnityResDBCoordinatorState.PausedBusy))
                {
                    if (GUILayout.Button("Pause"))
                    {
                        UnityResDBEditorBootstrap.PauseBuild();
                    }
                }

                using (new EditorGUI.DisabledScope(
                    !UnityResDBEditorBootstrap.IsPaused &&
                    state != UnityResDBCoordinatorState.PausedManual &&
                    changeState != UnityResDBChangeCoordinatorState.PausedManual))
                {
                    if (GUILayout.Button("Resume"))
                    {
                        UnityResDBEditorBootstrap.ResumeBuild();
                    }
                }

                using (new EditorGUI.DisabledScope(
                    changeState != UnityResDBChangeCoordinatorState.Dormant ||
                    state != UnityResDBCoordinatorState.Running &&
                    state != UnityResDBCoordinatorState.PausedBusy &&
                    state != UnityResDBCoordinatorState.PausedManual))
                {
                    if (GUILayout.Button("Checkpoint"))
                    {
                        UnityResDBEditorBootstrap.CheckpointNow();
                    }
                }
            }


            if (UnityResDBEditorBootstrap.HasPendingChanges)
            {
                EditorGUILayout.HelpBox("Pending asset changes", MessageType.Info);
            }

            if (UnityResDBEditorBootstrap.IsPaused)
            {
                EditorGUILayout.HelpBox(
                    "Producer startup is blocked by the project-local persistent pause gate.",
                    MessageType.Info);
            }

            if (!string.IsNullOrEmpty(UnityResDBEditorBootstrap.LastInvalidationReason))
            {
                EditorGUILayout.HelpBox(
                    UnityResDBEditorBootstrap.LastInvalidationReason,
                    MessageType.Warning);
            }

            if (!string.IsNullOrEmpty(UnityResDBEditorBootstrap.LastError))
            {
                EditorGUILayout.HelpBox(UnityResDBEditorBootstrap.LastError, MessageType.Error);
            }
        }
    }
}
