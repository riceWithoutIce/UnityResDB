using System;
using System.IO;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal interface IUnityResDBProducerStateStore
    {
        bool TryLoadExisting(out UnityResDBProducerState state);

        UnityResDBProducerState LoadOrCreate();

        UnityResDBProducerState WriteDirtyFence(UnityResDBProducerState previous);

        UnityResDBProducerState WritePending(
            UnityResDBProducerState previous,
            long pendingCount);

        UnityResDBProducerState WriteBuilding(
            UnityResDBProducerState previous,
            string generation);

        UnityResDBProducerState WriteFailed(
            UnityResDBProducerState previous,
            string generation,
            string error);

        UnityResDBProducerState WriteResourceLimit(
            UnityResDBProducerState previous,
            string generation,
            string error);
    }

    internal sealed class UnityResDBProducerStateStore : IUnityResDBProducerStateStore
    {
        private readonly UnityResDBSettings settings;

        public UnityResDBProducerStateStore(
            UnityResDBSettings settings,
            string resDbRootOverride = null)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(settings.ProjectRoot);
            ResDbRoot = resDbRootOverride == null
                ? defaultRoot
                : UnityResDBAtomicFile.RequireUnderOrEqual(
                    defaultRoot,
                    resDbRootOverride,
                    "ResDB test override");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                ResDbRoot,
                settings.ProjectRoot,
                "ResDB state root");
            StatePath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ResDbRoot, "state", "producer-state.json"),
                "producer state");
        }

        public string ResDbRoot { get; }

        public string StatePath { get; }

        public bool TryLoadExisting(out UnityResDBProducerState state)
        {
            RequireSafeStatePath();
            if (!File.Exists(StatePath))
            {
                state = null;
                return false;
            }

            state = LoadExisting();
            return true;
        }

        public UnityResDBProducerState LoadOrCreate()
        {
            RequireSafeStatePath();
            if (File.Exists(StatePath))
            {
                return LoadExisting();
            }

            var initial = UnityResDBProducerState.CreateInitial(settings);
            try
            {
                UnityResDBAtomicFile.WriteNew(ResDbRoot, StatePath, initial.ToCanonicalBytes());
                return initial;
            }
            catch (IOException) when (File.Exists(StatePath))
            {
                return LoadExisting();
            }
        }

        public UnityResDBProducerState WriteDirtyFence(UnityResDBProducerState previous)
        {
            ValidatePrevious(previous);
            if (previous.PendingCount >= UnityResDBProtocol.MaxSafeInteger)
            {
                throw new InvalidDataException(
                    "Producer pending_count cannot reserve another observed change.");
            }

            return Replace(
                previous,
                CreatePendingState(previous, previous.PendingCount + 1));
        }

        public UnityResDBProducerState WriteBulkDirtyFence(UnityResDBProducerState previous)
        {
            ValidatePrevious(previous);
            if (settings.ProtocolSchemaVersion != UnityResDBProtocol.ReferenceTargetSchemaVersion)
            {
                throw new InvalidOperationException(
                    "A coalesced bulk dirty fence requires protocol v2 producer state.");
            }

            if (previous.Dirty && previous.PendingCount == 1)
            {
                return previous;
            }

            return Replace(previous, CreatePendingState(previous, 1));
        }

        public UnityResDBProducerState WritePending(
            UnityResDBProducerState previous,
            long pendingCount)
        {
            ValidatePrevious(previous);
            if (!previous.Dirty)
            {
                throw new InvalidOperationException(
                    "Producer pending_count can only be updated behind a dirty fence.");
            }

            if (pendingCount <= 0 || pendingCount > UnityResDBProtocol.MaxSafeInteger)
            {
                throw new ArgumentOutOfRangeException(nameof(pendingCount));
            }

            return Replace(previous, CreatePendingState(previous, pendingCount));
        }

        public UnityResDBProducerState WriteBuilding(
            UnityResDBProducerState previous,
            string generation)
        {
            ValidatePrevious(previous);
            var next = new UnityResDBProducerState(
                settings.ProtocolSchemaVersion,
                UnityResDBBuildEpoch.PackageVersion,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                UnityResDBProducerPhases.Building,
                previous.Dirty,
                previous.PendingCount,
                previous.Active,
                generation,
                null);
            return Replace(previous, next);
        }

        public UnityResDBProducerState WriteFailed(
            UnityResDBProducerState previous,
            string generation,
            string error)
        {
            ValidatePrevious(previous);
            var stagingGeneration = previous.Active != null && string.Equals(
                previous.Active.Generation,
                generation,
                StringComparison.Ordinal)
                ? null
                : generation;
            var next = new UnityResDBProducerState(
                settings.ProtocolSchemaVersion,
                UnityResDBBuildEpoch.PackageVersion,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                UnityResDBProducerPhases.Failed,
                previous.Dirty,
                previous.PendingCount,
                previous.Active,
                stagingGeneration,
                NormalizeError(error));
            return Replace(previous, next);
        }

        public UnityResDBProducerState WriteResourceLimit(
            UnityResDBProducerState previous,
            string generation,
            string error)
        {
            ValidatePrevious(previous);
            var stagingGeneration = previous.Active != null && string.Equals(
                previous.Active.Generation,
                generation,
                StringComparison.Ordinal)
                ? null
                : generation;
            var next = new UnityResDBProducerState(
                settings.ProtocolSchemaVersion,
                UnityResDBBuildEpoch.PackageVersion,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                UnityResDBProducerPhases.ResourceLimit,
                previous.Dirty,
                previous.PendingCount,
                previous.Active,
                stagingGeneration,
                NormalizeError(error));
            return Replace(previous, next);
        }

        public UnityResDBProducerState WriteReady(
            UnityResDBProducerState previous,
            string generation,
            string snapshotManifestSha256)
        {
            return WriteReady(
                previous,
                UnityResDBProducerActive.ForSnapshot(
                    generation,
                    settings.SettingsHash,
                    snapshotManifestSha256));
        }

        public UnityResDBProducerState WriteReady(
            UnityResDBProducerState previous,
            UnityResDBProducerActive newActive)
        {
            ValidatePrevious(previous);
            if (newActive == null)
            {
                throw new ArgumentNullException(nameof(newActive));
            }

            if (previous.Dirty || previous.PendingCount != 0)
            {
                throw new InvalidOperationException(
                    "A clean ready producer cannot be published while observed changes are pending.");
            }

            if (!string.Equals(newActive.SettingsHash, settings.SettingsHash, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Published active settings_hash does not match the current target settings.");
            }

            if (previous.StagingGeneration != null && !string.Equals(
                previous.StagingGeneration,
                newActive.Generation,
                StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Published generation does not match producer staging_generation.");
            }

            var next = new UnityResDBProducerState(
                settings.ProtocolSchemaVersion,
                UnityResDBBuildEpoch.PackageVersion,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                UnityResDBProducerPhases.Ready,
                false,
                0,
                newActive,
                null,
                null);
            return Replace(previous, next);
        }

        public UnityResDBProducerState WriteBulkReady(
            UnityResDBProducerState previous,
            UnityResDBProducerActive replacementActive)
        {
            ValidatePrevious(previous);
            if (replacementActive == null)
            {
                throw new ArgumentNullException(nameof(replacementActive));
            }

            if (!previous.Dirty ||
                !string.Equals(
                    previous.Phase,
                    UnityResDBProducerPhases.Building,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    previous.StagingGeneration,
                    replacementActive.Generation,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Bulk publication requires the matching dirty building state.");
            }

            if (replacementActive.ProducedSequence != 0 ||
                !string.Equals(
                    replacementActive.HeadManifestSha256,
                    replacementActive.SnapshotManifestSha256,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    replacementActive.SettingsHash,
                    settings.SettingsHash,
                    StringComparison.Ordinal) ||
                (previous.Active != null && string.Equals(
                    previous.Active.Generation,
                    replacementActive.Generation,
                    StringComparison.Ordinal)))
            {
                throw new InvalidDataException(
                    "Bulk publication must commit a new sequence-zero generation for current settings.");
            }

            var next = new UnityResDBProducerState(
                settings.ProtocolSchemaVersion,
                UnityResDBBuildEpoch.PackageVersion,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                UnityResDBProducerPhases.Ready,
                false,
                0,
                replacementActive,
                null,
                null);
            return Replace(previous, next);
        }

        public UnityResDBProducerState WriteReconciling(UnityResDBProducerState previous)
        {
            ValidatePrevious(previous);
            if (previous.Active == null || !previous.Dirty || previous.PendingCount <= 0)
            {
                throw new InvalidOperationException(
                    "Incremental reconciliation requires a dirty active graph and pending work.");
            }

            if (previous.StagingGeneration != null)
            {
                throw new InvalidOperationException(
                    "Incremental reconciliation cannot run while a replacement snapshot is staging.");
            }

            if (string.Equals(
                previous.Phase,
                UnityResDBProducerPhases.Reconciling,
                StringComparison.Ordinal))
            {
                return previous;
            }

            var next = new UnityResDBProducerState(
                settings.ProtocolSchemaVersion,
                UnityResDBBuildEpoch.PackageVersion,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                UnityResDBProducerPhases.Reconciling,
                true,
                previous.PendingCount,
                previous.Active,
                null,
                null);
            return Replace(previous, next);
        }

        public UnityResDBProducerState WritePublishedDelta(
            UnityResDBProducerState previous,
            UnityResDBProducerActive newActive)
        {
            ValidatePrevious(previous);
            if (newActive == null)
            {
                throw new ArgumentNullException(nameof(newActive));
            }

            if (previous.Active == null || !previous.Dirty || previous.PendingCount <= 0 ||
                !string.Equals(
                    previous.Phase,
                    UnityResDBProducerPhases.Reconciling,
                    StringComparison.Ordinal) ||
                previous.StagingGeneration != null)
            {
                throw new InvalidOperationException(
                    "A delta can only advance a sealed reconciling producer state.");
            }

            if (!string.Equals(
                    newActive.Generation,
                    previous.Active.Generation,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    newActive.SettingsHash,
                    previous.Active.SettingsHash,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    newActive.SnapshotManifestSha256,
                    previous.Active.SnapshotManifestSha256,
                    StringComparison.Ordinal) ||
                newActive.ProducedSequence != previous.Active.ProducedSequence + 1 ||
                string.Equals(
                    newActive.HeadManifestSha256,
                    previous.Active.HeadManifestSha256,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Published delta active pointer does not extend the current head by one sequence.");
            }

            var next = new UnityResDBProducerState(
                settings.ProtocolSchemaVersion,
                UnityResDBBuildEpoch.PackageVersion,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                UnityResDBProducerPhases.Reconciling,
                true,
                previous.PendingCount,
                newActive,
                null,
                null);
            return Replace(previous, next);
        }

        public UnityResDBProducerState WriteAcknowledged(
            UnityResDBProducerState previous,
            long remainingPendingCount)
        {
            ValidatePrevious(previous);
            if (!previous.Dirty ||
                !string.Equals(
                    previous.Phase,
                    UnityResDBProducerPhases.Reconciling,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Only a dirty reconciling producer can acknowledge incremental work.");
            }

            if (remainingPendingCount < 0 ||
                remainingPendingCount > previous.PendingCount)
            {
                throw new ArgumentOutOfRangeException(nameof(remainingPendingCount));
            }

            var clean = remainingPendingCount == 0;
            var next = new UnityResDBProducerState(
                settings.ProtocolSchemaVersion,
                UnityResDBBuildEpoch.PackageVersion,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                clean ? UnityResDBProducerPhases.Ready : UnityResDBProducerPhases.Reconciling,
                !clean,
                remainingPendingCount,
                previous.Active,
                null,
                null);
            return Replace(previous, next);
        }

        private UnityResDBProducerState CreatePendingState(
            UnityResDBProducerState previous,
            long pendingCount)
        {
            var phase = previous.Phase;
            if (phase == UnityResDBProducerPhases.Ready && previous.Active != null &&
                !string.Equals(
                    previous.Active.SettingsHash,
                    settings.SettingsHash,
                    StringComparison.Ordinal))
            {
                phase = UnityResDBProducerPhases.Reconciling;
            }

            return new UnityResDBProducerState(
                settings.ProtocolSchemaVersion,
                UnityResDBBuildEpoch.PackageVersion,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                phase,
                true,
                pendingCount,
                previous.Active,
                previous.StagingGeneration,
                previous.LastError);
        }

        private UnityResDBProducerState Replace(
            UnityResDBProducerState previous,
            UnityResDBProducerState next)
        {
            RequireSafeStatePath();
            if (!File.Exists(StatePath))
            {
                throw new FileNotFoundException(
                    "Producer state disappeared before atomic replacement.",
                    StatePath);
            }

            var persisted = LoadExisting();
            if (!persisted.Equals(previous))
            {
                throw new InvalidOperationException(
                    "Producer state changed after it was loaded; refusing a stale replacement.");
            }

            UnityResDBAtomicFile.Replace(ResDbRoot, StatePath, next.ToCanonicalBytes());
            return next;
        }

        private UnityResDBProducerState LoadExisting()
        {
            RequireSafeStatePath();
            var state = UnityResDBProducerState.ParseCanonical(File.ReadAllBytes(StatePath));
            ValidatePrevious(state);
            return state;
        }

        private void ValidatePrevious(UnityResDBProducerState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (!string.Equals(state.ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(state.InstanceId, settings.InstanceId, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Producer state protocol owner or project identity is incompatible.");
            }
        }

        private void RequireSafeStatePath()
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                StatePath,
                settings.ProjectRoot,
                "producer state");
        }

        private static string NormalizeError(string error)
        {
            if (string.IsNullOrEmpty(error))
            {
                throw new ArgumentException("Failure error is required.", nameof(error));
            }

            error = error.Normalize(NormalizationForm.FormC);
            if (error.Length <= UnityResDBProtocol.MaxErrorLength)
            {
                return error;
            }

            var length = UnityResDBProtocol.MaxErrorLength;
            if (char.IsHighSurrogate(error[length - 1]) &&
                length < error.Length && char.IsLowSurrogate(error[length]))
            {
                length--;
            }

            return error.Substring(0, length);
        }
    }
}
