using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBInterruptedCommitRecovery
    {
        private readonly string resDbRoot;
        private readonly UnityResDBChangeQueueStore queueStore;
        private readonly UnityResDBSettings settings;
        private readonly UnityResDBProducerStateStore stateStore;

        public UnityResDBInterruptedCommitRecovery(
            UnityResDBSettings settings,
            UnityResDBChangeQueueStore queueStore,
            UnityResDBProducerStateStore stateStore)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.queueStore = queueStore ?? throw new ArgumentNullException(nameof(queueStore));
            this.stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
            resDbRoot = stateStore.ResDbRoot;
            if (!string.Equals(resDbRoot, queueStore.ResDbRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    "Interrupted commit recovery stores must share one project-local ResDB root.");
            }
        }

        public bool TryRecover(
            UnityResDBProducerState state,
            out UnityResDBProducerState recovered)
        {
            recovered = state ?? throw new ArgumentNullException(nameof(state));
            if (!state.Dirty || state.Active == null || state.Active.ProducedSequence <= 0 ||
                !string.Equals(
                    state.Phase,
                    UnityResDBProducerPhases.Reconciling,
                    StringComparison.Ordinal) ||
                state.StagingGeneration != null)
            {
                return false;
            }

            var pending = queueStore.LoadPending();
            var acknowledged = queueStore.LoadAcknowledged(state.Active);
            var previousActive = ReadAndValidatePreviousActive(state);
            if (acknowledged.Any(batch => !Equals(batch.Batch.BaseActive, previousActive)))
            {
                throw new InvalidDataException(
                    "Interrupted delta acknowledgement contains a batch from another base head.");
            }

            var interrupted = new List<UnityResDBCommittedChangeBatch>(acknowledged);
            foreach (var batch in pending)
            {
                if (Equals(batch.Batch.BaseActive, previousActive))
                {
                    interrupted.Add(batch);
                }
                else if (!Equals(batch.Batch.BaseActive, state.Active))
                {
                    throw new InvalidDataException(
                        "Pending queue spans an active head unrelated to the interrupted delta.");
                }
            }

            if (interrupted.Count == 0)
            {
                return false;
            }

            var unique = interrupted
                .GroupBy(BatchKey, StringComparer.Ordinal)
                .Select(group =>
                {
                    if (group.Count() != 1)
                    {
                        throw new InvalidDataException(
                            "Interrupted delta evidence duplicates one selected batch.");
                    }

                    return group.Single();
                })
                .OrderBy(BatchKey, StringComparer.Ordinal)
                .ToArray();
            var totalEvidenceCount = checked((long)pending.Count + acknowledged.Count);
            var hasCurrentHeadBatch = pending.Any(batch =>
                Equals(batch.Batch.BaseActive, state.Active));
            var ingressRecountedAfterPartialAcknowledgement =
                acknowledged.Count > 0 &&
                hasCurrentHeadBatch &&
                state.PendingCount == pending.Count;
            if (state.PendingCount != totalEvidenceCount &&
                !ingressRecountedAfterPartialAcknowledgement)
            {
                throw new InvalidDataException(
                    "Producer pending_count does not match pending plus interrupted acknowledgement evidence.");
            }

            new UnityResDBPublishedSnapshotReader(settings, resDbRoot).ReadActive();
            var remaining = queueStore.RecoverAcknowledgement(unique, state.Active);
            recovered = stateStore.WriteAcknowledged(state, remaining);
            return true;
        }

        private UnityResDBProducerActive ReadAndValidatePreviousActive(
            UnityResDBProducerState state)
        {
            var active = state.Active;
            var directory = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(
                    resDbRoot,
                    "export",
                    "deltas",
                    active.Generation,
                    active.ProducedSequence.ToString(CultureInfo.InvariantCulture)),
                "interrupted active delta");
            var manifestPath = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(directory, "manifest.json"),
                "interrupted active delta manifest");
            var operationsPath = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(directory, UnityResDBPayloadDescriptor.OperationsFileName),
                "interrupted active delta operations");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                directory,
                settings.ProjectRoot,
                "interrupted active delta");
            var manifestBytes = File.ReadAllBytes(
                UnityResDBAtomicFile.GetFileSystemPath(manifestPath));
            if (!string.Equals(
                UnityResDBJson.Sha256Hex(manifestBytes),
                active.HeadManifestSha256,
                StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Interrupted active delta manifest does not match producer head.");
            }

            var manifest = UnityResDBDeltaManifest.ParseCanonical(manifestBytes);
            var previous = new UnityResDBProducerActive(
                active.Generation,
                active.SettingsHash,
                active.SnapshotManifestSha256,
                active.ProducedSequence - 1,
                manifest.PreviousManifestSha256);
            manifest.ValidateFor(settings, previous);
            var operationsBytes = File.ReadAllBytes(
                UnityResDBAtomicFile.GetFileSystemPath(operationsPath));
            if (operationsBytes.LongLength != manifest.Operations.ByteCount ||
                !string.Equals(
                    UnityResDBJson.Sha256Hex(operationsBytes),
                    manifest.Operations.Sha256,
                    StringComparison.Ordinal) ||
                UnityResDBDelta.ParseCanonical(
                    operationsBytes,
                    UnityResDBCoverage.FromSettings(settings)).Operations.Count !=
                manifest.Operations.RecordCount)
            {
                throw new InvalidDataException(
                    "Interrupted active delta operations do not match their manifest.");
            }

            return previous;
        }

        private static string BatchKey(UnityResDBCommittedChangeBatch batch)
        {
            return batch.Batch.BatchId + "|" + batch.Sha256 + "|" +
                Path.GetFileName(batch.Path);
        }
    }
}
