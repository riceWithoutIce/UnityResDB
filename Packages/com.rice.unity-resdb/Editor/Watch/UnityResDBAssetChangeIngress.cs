#nullable disable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal enum UnityResDBChangeIngressFaultPoint
    {
        AfterDirtyFence,
        AfterBatchCommit,
        AfterFinalCountUpdate
    }

    internal sealed class UnityResDBChangeIngressResult
    {
        private UnityResDBChangeIngressResult(
            UnityResDBCaptureOutcome outcome,
            string reason,
            long? observationSequence,
            bool ignored,
            UnityResDBCommittedChangeBatch committedBatch,
            long pendingCount)
        {
            Outcome = outcome;
            Reason = reason;
            ObservationSequence = observationSequence;
            Ignored = ignored;
            CommittedBatch = committedBatch;
            PendingCount = pendingCount;
        }

        public bool Ignored { get; }

        public UnityResDBCaptureOutcome Outcome { get; }

        public string Reason { get; }

        public long? ObservationSequence { get; }

        public UnityResDBCommittedChangeBatch CommittedBatch { get; }

        public long PendingCount { get; }

        public static UnityResDBChangeIngressResult CreateIgnored()
        {
            return new UnityResDBChangeIngressResult(
                UnityResDBCaptureOutcome.Ignored,
                "legacy_no_change",
                null,
                true,
                null,
                0);
        }

        public static UnityResDBChangeIngressResult CreateCommitted(
            UnityResDBCommittedChangeBatch batch,
            long pendingCount)
        {
            return new UnityResDBChangeIngressResult(
                UnityResDBCaptureOutcome.Recorded,
                "legacy_change_batch_recorded",
                null,
                false,
                batch,
                pendingCount);
        }

        public static UnityResDBChangeIngressResult CreateBulkInvalidation(long pendingCount)
        {
            return new UnityResDBChangeIngressResult(
                UnityResDBCaptureOutcome.Recorded,
                "legacy_bulk_invalidation_recorded",
                null,
                false,
                null,
                pendingCount);
        }

        public static UnityResDBChangeIngressResult CreateRecorded(long sequence)
        {
            if (sequence <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sequence));
            }
            return new UnityResDBChangeIngressResult(
                UnityResDBCaptureOutcome.Recorded,
                "observation_committed",
                sequence,
                false,
                null,
                0);
        }

        public static UnityResDBChangeIngressResult CreateFormalIgnored(string reason)
        {
            return new UnityResDBChangeIngressResult(
                UnityResDBCaptureOutcome.Ignored,
                reason,
                null,
                true,
                null,
                0);
        }

        public static UnityResDBChangeIngressResult CreateNotEnabled(string reason)
        {
            return new UnityResDBChangeIngressResult(
                UnityResDBCaptureOutcome.NotEnabled,
                reason,
                null,
                false,
                null,
                0);
        }

        public static UnityResDBChangeIngressResult CreateFailed(string reason)
        {
            return new UnityResDBChangeIngressResult(
                UnityResDBCaptureOutcome.Failed,
                reason,
                null,
                false,
                null,
                0);
        }
    }

    internal sealed class UnityResDBAssetChangeIngress
    {
        public const int BulkEventThreshold = 1024;

        private readonly Action<UnityResDBChangeIngressFaultPoint> faultInjector;
        private readonly Func<Guid> guidFactory;
        private readonly Action pendingNotifier;
        private readonly UnityResDBChangeQueueStore queueStore;
        private readonly string importQueueRootOverride;
        private readonly UnityResDBSettings settings;
        private readonly UnityResDBProducerStateStore stateStore;

        public UnityResDBAssetChangeIngress(
            UnityResDBSettings settings,
            string resDbRootOverride = null,
            Func<Guid> guidFactory = null,
            Action<UnityResDBChangeIngressFaultPoint> faultInjector = null,
            Action pendingNotifier = null)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.guidFactory = guidFactory ?? Guid.NewGuid;
            this.faultInjector = faultInjector;
            this.pendingNotifier = pendingNotifier ??
                (settings.ProtocolSchemaVersion == UnityResDBProtocol.ReferenceTargetSchemaVersion
                    ? (Action)UnityResDBProjectServiceSupervisor.NotifyImportObservation
                    : UnityResDBEditorBootstrap.NotifyPendingChanges);
            queueStore = new UnityResDBChangeQueueStore(settings, resDbRootOverride);
            importQueueRootOverride = resDbRootOverride;
            stateStore = new UnityResDBProducerStateStore(settings, queueStore.ResDbRoot);
        }

        public UnityResDBChangeIngressResult Record(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths,
            Func<string, string> mutationWindowGuidResolver = null)
        {
            if (settings.ProtocolSchemaVersion == UnityResDBProtocol.ReferenceTargetSchemaVersion)
            {
                return RecordImportObservation(
                    importedAssets, deletedAssets, movedAssets, movedFromAssetPaths,
                    mutationWindowGuidResolver);
            }
            if (!stateStore.TryLoadExisting(out var previous) || previous.Active == null)
            {
                return UnityResDBChangeIngressResult.CreateIgnored();
            }

            var reasons = new HashSet<string>(StringComparer.Ordinal);
            var imported = CollectPaths(importedAssets, reasons);
            var deleted = CollectPaths(deletedAssets, reasons);
            var moved = CollectMoves(movedAssets, movedFromAssetPaths, reasons);
            var candidateEventCount = (long)imported.Count + deleted.Count + moved.Count;
            if (candidateEventCount == 0 && reasons.Count == 0)
            {
                return UnityResDBChangeIngressResult.CreateIgnored();
            }

            IReadOnlyList<UnityResDBCommittedChangeBatch> pending;
            try
            {
                pending = queueStore.LoadPending();
            }
            catch
            {
                stateStore.WriteDirtyFence(previous);
                Inject(UnityResDBChangeIngressFaultPoint.AfterDirtyFence);
                pendingNotifier();
                throw;
            }

            if (pending.Any(item => item.Batch.RequiresBulkReconcile))
            {
                pendingNotifier();
                return UnityResDBChangeIngressResult.CreateIgnored();
            }

            if (previous.PendingCount != pending.Count)
            {
                reasons.Add(UnityResDBChangeReconcileReasons.PendingCountMismatch);
            }

            if (!string.Equals(previous.SettingsHash, settings.SettingsHash, StringComparison.Ordinal))
            {
                reasons.Add(UnityResDBChangeReconcileReasons.SettingsChanged);
            }

            if (!string.Equals(
                previous.Active.SettingsHash,
                settings.SettingsHash,
                StringComparison.Ordinal))
            {
                reasons.Add(UnityResDBChangeReconcileReasons.BaseActiveMismatch);
            }

            var cumulativeEventCount = candidateEventCount;
            foreach (var existing in pending)
            {
                var batch = existing.Batch;
                if (!string.Equals(
                        batch.ProducerVersion,
                        UnityResDBBuildEpoch.PackageVersion,
                        StringComparison.Ordinal))
                {
                    reasons.Add(UnityResDBChangeReconcileReasons.PendingBatchInvalid);
                }

                if (!string.Equals(batch.SettingsHash, settings.SettingsHash, StringComparison.Ordinal))
                {
                    reasons.Add(UnityResDBChangeReconcileReasons.SettingsChanged);
                }

                if (!Equals(batch.BaseActive, previous.Active))
                {
                    reasons.Add(UnityResDBChangeReconcileReasons.BaseActiveMismatch);
                }

                if (cumulativeEventCount >
                    UnityResDBProtocol.MaxSafeInteger - batch.EventCount)
                {
                    reasons.Add(UnityResDBChangeReconcileReasons.CounterOverflow);
                    cumulativeEventCount = UnityResDBProtocol.MaxSafeInteger;
                }
                else
                {
                    cumulativeEventCount += batch.EventCount;
                }
            }

            if (cumulativeEventCount > BulkEventThreshold)
            {
                reasons.Add(UnityResDBChangeReconcileReasons.EventThresholdExceeded);
            }

            var batchId = guidFactory().ToString("D").ToLowerInvariant();
            var candidate = new UnityResDBChangeBatch(
                UnityResDBBuildEpoch.PackageVersion,
                batchId,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                previous.Active,
                imported,
                deleted,
                moved,
                reasons);

            var fenced = stateStore.WriteDirtyFence(previous);
            try
            {
                Inject(UnityResDBChangeIngressFaultPoint.AfterDirtyFence);
                var committed = queueStore.Commit(candidate);
                Inject(UnityResDBChangeIngressFaultPoint.AfterBatchCommit);
                var exactPendingCount = queueStore.CountPendingBatches();
                stateStore.WritePending(fenced, exactPendingCount);
                Inject(UnityResDBChangeIngressFaultPoint.AfterFinalCountUpdate);
                pendingNotifier();
                return UnityResDBChangeIngressResult.CreateCommitted(committed, exactPendingCount);
            }
            catch
            {
                pendingNotifier();
                throw;
            }
        }

        private UnityResDBChangeIngressResult RecordImportObservation(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths,
            Func<string, string> mutationWindowGuidResolver)
        {
            var result = UnityResDBFormalImportCapture.Record(
                new UnityResDBFormalCaptureBinding(
                    settings.ProjectRoot,
                    settings.ProjectId,
                    settings.InstanceId,
                    settings.SettingsHash,
                    settings.Roots,
                    settings.Excludes),
                importedAssets,
                deletedAssets,
                movedAssets,
                movedFromAssetPaths,
                importQueueRootOverride,
                pendingNotifier,
                mutationWindowGuidResolver);
            switch (result.Outcome)
            {
                case UnityResDBCaptureOutcome.Recorded:
                    return UnityResDBChangeIngressResult.CreateRecorded(
                        result.ObservationSequence.Value);
                case UnityResDBCaptureOutcome.Ignored:
                    return UnityResDBChangeIngressResult.CreateFormalIgnored(result.Reason);
                case UnityResDBCaptureOutcome.NotEnabled:
                    return UnityResDBChangeIngressResult.CreateNotEnabled(result.Reason);
                default:
                    return UnityResDBChangeIngressResult.CreateFailed(result.Reason);
            }
        }

        private UnityResDBChangeIngressResult RecordBulkInvalidation(
            UnityResDBProducerState previous,
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (!HasBulkRelevantObservation(
                importedAssets,
                deletedAssets,
                movedAssets,
                movedFromAssetPaths))
            {
                return UnityResDBChangeIngressResult.CreateIgnored();
            }

            var fenced = stateStore.WriteBulkDirtyFence(previous);
            Inject(UnityResDBChangeIngressFaultPoint.AfterDirtyFence);
            pendingNotifier();
            return UnityResDBChangeIngressResult.CreateBulkInvalidation(fenced.PendingCount);
        }

        private bool HasBulkRelevantObservation(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (importedAssets == null || deletedAssets == null || movedAssets == null ||
                movedFromAssetPaths == null || movedAssets.Length != movedFromAssetPaths.Length)
            {
                return true;
            }

            if (ContainsBulkRelevantPath(importedAssets) ||
                ContainsBulkRelevantPath(deletedAssets))
            {
                return true;
            }

            for (var index = 0; index < movedAssets.Length; index++)
            {
                if (IsBulkRelevantPath(movedAssets[index]) ||
                    IsBulkRelevantPath(movedFromAssetPaths[index]))
                {
                    return true;
                }
            }

            return false;
        }

        private bool ContainsBulkRelevantPath(string[] paths)
        {
            for (var index = 0; index < paths.Length; index++)
            {
                if (IsBulkRelevantPath(paths[index]))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsBulkRelevantPath(string path)
        {
            try
            {
                var canonical = UnityResDBChangeMove.RequireCanonicalPath(
                    path,
                    "asset change path");
                return settings.MayAffectIndexPath(canonical);
            }
            catch (Exception exception) when (
                exception is ArgumentException || exception is InvalidDataException)
            {
                return true;
            }
        }

        private List<string> CollectPaths(string[] paths, ISet<string> reasons)
        {
            if (paths == null)
            {
                reasons.Add(UnityResDBChangeReconcileReasons.InvalidCallbackPath);
                return new List<string>();
            }

            var result = new HashSet<string>(StringComparer.Ordinal);
            foreach (var path in paths)
            {
                if (!TryRequireCanonicalPath(path, reasons, out var canonical) ||
                    !MayAffectIndexPath(canonical, reasons))
                {
                    continue;
                }

                result.Add(canonical);
                ObservePossibleDirectory(canonical, reasons);
            }

            return result.OrderBy(value => value, StringComparer.Ordinal).ToList();
        }

        private List<UnityResDBChangeMove> CollectMoves(
            string[] movedAssets,
            string[] movedFromAssetPaths,
            ISet<string> reasons)
        {
            if (movedAssets == null || movedFromAssetPaths == null ||
                movedAssets.Length != movedFromAssetPaths.Length)
            {
                reasons.Add(UnityResDBChangeReconcileReasons.MoveArrayLengthMismatch);
            }

            var count = Math.Min(movedAssets?.Length ?? 0, movedFromAssetPaths?.Length ?? 0);
            var result = new HashSet<UnityResDBChangeMove>();
            for (var index = 0; index < count; index++)
            {
                if (!TryRequireCanonicalPath(
                        movedFromAssetPaths[index],
                        reasons,
                        out var fromPath) ||
                    !TryRequireCanonicalPath(movedAssets[index], reasons, out var toPath))
                {
                    continue;
                }

                var fromAffects = MayAffectIndexPath(fromPath, reasons);
                var toAffects = MayAffectIndexPath(toPath, reasons);
                if (!fromAffects && !toAffects)
                {
                    continue;
                }

                if (string.Equals(fromPath, toPath, StringComparison.Ordinal))
                {
                    reasons.Add(UnityResDBChangeReconcileReasons.InvalidCallbackPath);
                    continue;
                }

                result.Add(new UnityResDBChangeMove(fromPath, toPath));
                ObservePossibleDirectory(fromPath, reasons);
                ObservePossibleDirectory(toPath, reasons);
            }

            var ordered = result.ToList();
            ordered.Sort(UnityResDBChangeMove.Compare);
            return ordered;
        }

        private bool MayAffectIndexPath(string path, ISet<string> reasons)
        {
            try
            {
                return settings.MayAffectIndexPath(path);
            }
            catch (Exception exception) when (
                exception is ArgumentException || exception is InvalidDataException)
            {
                reasons.Add(UnityResDBChangeReconcileReasons.InvalidCallbackPath);
                return false;
            }
        }

        private static bool TryRequireCanonicalPath(
            string path,
            ISet<string> reasons,
            out string canonical)
        {
            try
            {
                canonical = UnityResDBChangeMove.RequireCanonicalPath(
                    path,
                    "asset change path");
                return true;
            }
            catch (Exception exception) when (
                exception is ArgumentException || exception is InvalidDataException)
            {
                reasons.Add(UnityResDBChangeReconcileReasons.InvalidCallbackPath);
                canonical = null;
                return false;
            }
        }

        private static void ObservePossibleDirectory(string path, ISet<string> reasons)
        {
            if (string.IsNullOrEmpty(Path.GetExtension(path)))
            {
                reasons.Add(UnityResDBChangeReconcileReasons.DirectoryPathObserved);
            }
        }

        private void Inject(UnityResDBChangeIngressFaultPoint point)
        {
            faultInjector?.Invoke(point);
        }
    }

}
