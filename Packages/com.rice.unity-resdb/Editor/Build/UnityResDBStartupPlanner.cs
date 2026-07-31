using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal enum UnityResDBStartupAction
    {
        Wait,
        Disabled,
        Dormant,
        Paused,
        PendingChanges,
        ResourceLimited,
        CleanupCompleted,
        RestoreCheckpoint,
        StartNew
    }

    internal sealed class UnityResDBStartupPlan
    {
        public UnityResDBStartupPlan(
            UnityResDBStartupAction action,
            UnityResDBSettings settings = null,
            UnityResDBCheckpointStore checkpointStore = null,
            UnityResDBProducerStateStore producerStateStore = null,
            bool isActivated = false,
            string activationError = null,
            string completedGeneration = null,
            bool continueAfterCleanup = false)
        {
            Action = action;
            Settings = settings;
            CheckpointStore = checkpointStore;
            ProducerStateStore = producerStateStore;
            IsActivated = isActivated;
            ActivationError = activationError;
            CompletedGeneration = completedGeneration == null
                ? null
                : UnityResDBProtocol.RequireUuidV4(
                    completedGeneration,
                    nameof(completedGeneration));
            ContinueAfterCleanup = continueAfterCleanup;
        }

        public UnityResDBStartupAction Action { get; }

        public UnityResDBSettings Settings { get; }

        public UnityResDBCheckpointStore CheckpointStore { get; }

        public UnityResDBProducerStateStore ProducerStateStore { get; }

        public bool IsActivated { get; }

        public string ActivationError { get; }

        public string CompletedGeneration { get; }

        public bool ContinueAfterCleanup { get; }
    }

    internal sealed class UnityResDBStartupPlanner
    {
        private readonly string checkpointRootOverride;
        private readonly UnityResDBActivationStore activationStore;
        private readonly UnityResDBRunControlStore runControlStore;
        private readonly Func<string, bool> fileExists;
        private readonly string projectRoot;
        private readonly string resDbRootOverride;
        private readonly Func<string, UnityResDBSettings> settingsLoader;
        private readonly string unityVersion;

        public UnityResDBStartupPlanner(string projectRoot)
            : this(
                projectRoot,
                null,
                null,
                File.Exists,
                UnityResDBSettings.Load,
                null,
                Application.unityVersion,
                null)
        {
        }

        internal UnityResDBStartupPlanner(
            string projectRoot,
            string checkpointRootOverride,
            string resDbRootOverride,
            Func<string, bool> fileExists,
            Func<string, UnityResDBSettings> settingsLoader,
            UnityResDBActivationStore activationStore = null,
            string unityVersion = null,
            UnityResDBRunControlStore runControlStore = null)
        {
            this.projectRoot = string.IsNullOrWhiteSpace(projectRoot)
                ? throw new ArgumentException("Project root is required.", nameof(projectRoot))
                : Path.GetFullPath(projectRoot);
            this.checkpointRootOverride = checkpointRootOverride;
            this.resDbRootOverride = resDbRootOverride;
            this.fileExists = fileExists ?? throw new ArgumentNullException(nameof(fileExists));
            this.settingsLoader = settingsLoader ?? throw new ArgumentNullException(nameof(settingsLoader));
            this.activationStore = activationStore ??
                new UnityResDBActivationStore(this.projectRoot, resDbRootOverride);
            this.runControlStore = runControlStore ??
                new UnityResDBRunControlStore(this.projectRoot, resDbRootOverride);
            this.unityVersion = string.IsNullOrEmpty(unityVersion)
                ? Application.unityVersion
                : unityVersion;
        }

        public UnityResDBStartupPlan Evaluate(bool isBusy, bool isImportWorker)
        {
            if (isImportWorker)
            {
                return new UnityResDBStartupPlan(UnityResDBStartupAction.Disabled);
            }

            if (isBusy)
            {
                return new UnityResDBStartupPlan(UnityResDBStartupAction.Wait);
            }

            var settingsPath = Path.Combine(
                projectRoot,
                "ProjectSettings",
                "UnityResDBSettings.json");
            if (!fileExists(settingsPath))
            {
                return new UnityResDBStartupPlan(UnityResDBStartupAction.Dormant);
            }

            if (!activationStore.HasActivationFile)
            {
                return new UnityResDBStartupPlan(UnityResDBStartupAction.Dormant);
            }

            var settings = settingsLoader(projectRoot);
            if (!activationStore.TryValidate(settings, unityVersion, out var activationError))
            {
                return new UnityResDBStartupPlan(
                    UnityResDBStartupAction.Dormant,
                    settings,
                    isActivated: false,
                    activationError: activationError);
            }

            try
            {
                settings.RequireBoundedProducerProtocol();
            }
            catch (InvalidDataException exception)
            {
                return new UnityResDBStartupPlan(
                    UnityResDBStartupAction.Dormant,
                    settings,
                    isActivated: false,
                    activationError: exception.Message);
            }

            if (runControlStore.HasPauseFile)
            {
                runControlStore.TryValidate(settings, unityVersion, out var pauseError);
                return new UnityResDBStartupPlan(
                    UnityResDBStartupAction.Paused,
                    settings,
                    isActivated: true,
                    activationError: pauseError);
            }

            var checkpointStore = new UnityResDBCheckpointStore(settings, checkpointRootOverride);
            var producerStateStore = new UnityResDBProducerStateStore(settings, resDbRootOverride);
            var hasProducerState = producerStateStore.TryLoadExisting(out var state);
            if (hasProducerState && string.Equals(
                state.Phase,
                UnityResDBProducerPhases.ResourceLimit,
                StringComparison.Ordinal))
            {
                return new UnityResDBStartupPlan(
                    UnityResDBStartupAction.ResourceLimited,
                    settings,
                    checkpointStore,
                    producerStateStore,
                    isActivated: true,
                    activationError: state.LastError);
            }

            if (hasProducerState && checkpointStore.HasCheckpointData &&
                IsCurrentReadyActive(
                    settings,
                    producerStateStore.ResDbRoot,
                    state,
                    allowPending: true))
            {
                return new UnityResDBStartupPlan(
                    UnityResDBStartupAction.CleanupCompleted,
                    settings,
                    checkpointStore,
                    producerStateStore,
                    isActivated: true,
                    completedGeneration: state.Active.Generation,
                    continueAfterCleanup: state.Dirty || state.PendingCount != 0);
            }

            if (hasProducerState && (state.Dirty || state.PendingCount != 0))
            {
                return new UnityResDBStartupPlan(
                    UnityResDBStartupAction.PendingChanges,
                    settings,
                    checkpointStore,
                    producerStateStore,
                    isActivated: true);
            }

            if (hasProducerState &&
                IsCurrentReadyActive(settings, producerStateStore.ResDbRoot, state))
            {
                return new UnityResDBStartupPlan(
                    UnityResDBStartupAction.Dormant,
                    settings,
                    checkpointStore,
                    producerStateStore,
                    isActivated: true);
            }

            if (checkpointStore.HasCheckpointData)
            {
                return new UnityResDBStartupPlan(
                    UnityResDBStartupAction.RestoreCheckpoint,
                    settings,
                    checkpointStore,
                    producerStateStore,
                    isActivated: true);
            }

            return new UnityResDBStartupPlan(
                UnityResDBStartupAction.StartNew,
                settings,
                checkpointStore,
                producerStateStore,
                isActivated: true);
        }

        private static bool IsCurrentReadyActive(
            UnityResDBSettings settings,
            string resDbRoot,
            UnityResDBProducerState state,
            bool allowPending = false)
        {
            if (state == null || state.Active == null ||
                !string.Equals(state.Phase, UnityResDBProducerPhases.Ready, StringComparison.Ordinal) ||
                !allowPending && (state.Dirty || state.PendingCount != 0) ||
                state.StagingGeneration != null ||
                state.LastError != null ||
                !string.Equals(
                    state.ProducerVersion,
                    UnityResDBBuildEpoch.PackageVersion,
                    StringComparison.Ordinal) ||
                !string.Equals(state.SettingsHash, settings.SettingsHash, StringComparison.Ordinal) ||
                !string.Equals(state.Active.SettingsHash, settings.SettingsHash, StringComparison.Ordinal))
            {
                return false;
            }

            var generationDirectory = Path.Combine(
                resDbRoot,
                "export",
                "snapshots",
                state.Active.Generation);
            var manifestPath = Path.Combine(generationDirectory, "manifest.json");
            UnityResDBAtomicFile.RequireUnder(resDbRoot, manifestPath, "active snapshot manifest");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                manifestPath,
                resDbRoot,
                "active snapshot manifest");
            if (!File.Exists(manifestPath))
            {
                return false;
            }

            byte[] manifestBytes;
            try
            {
                manifestBytes = File.ReadAllBytes(manifestPath);
            }
            catch (FileNotFoundException)
            {
                return false;
            }
            catch (DirectoryNotFoundException)
            {
                return false;
            }

            if (!string.Equals(
                UnityResDBJson.Sha256Hex(manifestBytes),
                state.Active.SnapshotManifestSha256,
                StringComparison.Ordinal))
            {
                return false;
            }

            UnityResDBSnapshotManifest manifest;
            try
            {
                manifest = UnityResDBSnapshotManifest.ParseCanonical(manifestBytes);
                manifest.ValidateFor(settings);
            }
            catch (Exception exception) when (
                exception is InvalidDataException ||
                exception is DecoderFallbackException ||
                exception is OverflowException)
            {
                return false;
            }

            if (!string.Equals(
                    manifest.ProducerVersion,
                    UnityResDBBuildEpoch.PackageVersion,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    manifest.Generation,
                    state.Active.Generation,
                    StringComparison.Ordinal))
            {
                return false;
            }

            return PayloadExistsWithExpectedLength(
                    resDbRoot,
                    generationDirectory,
                    manifest.Assets) &&
                PayloadExistsWithExpectedLength(
                    resDbRoot,
                    generationDirectory,
                    manifest.DependencyEdges) &&
                DeltaChainExistsWithExpectedLengths(
                    settings,
                    resDbRoot,
                    state.Active,
                    manifest);
        }

        private static bool DeltaChainExistsWithExpectedLengths(
            UnityResDBSettings settings,
            string resDbRoot,
            UnityResDBProducerActive active,
            UnityResDBSnapshotManifest snapshot)
        {
            var previousHead = active.SnapshotManifestSha256;
            for (long sequence = 1; sequence <= active.ProducedSequence; sequence++)
            {
                var directory = Path.Combine(
                    resDbRoot,
                    "export",
                    "deltas",
                    active.Generation,
                    sequence.ToString(CultureInfo.InvariantCulture));
                var manifestPath = Path.Combine(directory, "manifest.json");
                UnityResDBAtomicFile.RequireUnder(
                    resDbRoot,
                    manifestPath,
                    "active delta manifest");
                UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                    manifestPath,
                    resDbRoot,
                    "active delta manifest");
                if (!File.Exists(manifestPath))
                {
                    return false;
                }

                byte[] bytes;
                UnityResDBDeltaManifest manifest;
                try
                {
                    bytes = File.ReadAllBytes(manifestPath);
                    manifest = UnityResDBDeltaManifest.ParseCanonical(bytes);
                }
                catch (Exception exception) when (
                    exception is IOException ||
                    exception is UnauthorizedAccessException ||
                    exception is InvalidDataException ||
                    exception is DecoderFallbackException ||
                    exception is OverflowException)
                {
                    return false;
                }

                if (!string.Equals(manifest.ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                    !string.Equals(manifest.InstanceId, settings.InstanceId, StringComparison.Ordinal) ||
                    !string.Equals(manifest.SettingsHash, active.SettingsHash, StringComparison.Ordinal) ||
                    !string.Equals(manifest.Generation, active.Generation, StringComparison.Ordinal) ||
                    !string.Equals(
                        manifest.ProducerVersion,
                        UnityResDBBuildEpoch.PackageVersion,
                        StringComparison.Ordinal) ||
                    manifest.FromSequence != sequence - 1 ||
                    manifest.ToSequence != sequence ||
                    !string.Equals(
                        manifest.PreviousManifestSha256,
                        previousHead,
                        StringComparison.Ordinal) ||
                    !UnityResDBJson.Serialize(manifest.Coverage.ToJsonObject()).SequenceEqual(
                        UnityResDBJson.Serialize(snapshot.Coverage.ToJsonObject())) ||
                    !PayloadExistsWithExpectedLength(
                        resDbRoot,
                        directory,
                        manifest.Operations))
                {
                    return false;
                }

                previousHead = UnityResDBJson.Sha256Hex(bytes);
            }

            return string.Equals(
                previousHead,
                active.HeadManifestSha256,
                StringComparison.Ordinal);
        }

        private static bool PayloadExistsWithExpectedLength(
            string resDbRoot,
            string generationDirectory,
            UnityResDBPayloadDescriptor descriptor)
        {
            var path = Path.Combine(generationDirectory, descriptor.FileName);
            UnityResDBAtomicFile.RequireUnder(resDbRoot, path, "active snapshot payload");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                path,
                resDbRoot,
                "active snapshot payload");
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                return new FileInfo(path).Length == descriptor.ByteCount;
            }
            catch (FileNotFoundException)
            {
                return false;
            }
            catch (DirectoryNotFoundException)
            {
                return false;
            }
        }
    }
}
