#nullable disable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Globalization;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBCommittedChangeBatch
    {
        public UnityResDBCommittedChangeBatch(
            UnityResDBChangeBatch batch,
            string path,
            string sha256)
        {
            Batch = batch ?? throw new ArgumentNullException(nameof(batch));
            Path = path ?? throw new ArgumentNullException(nameof(path));
            Sha256 = UnityResDBProtocol.RequireSha256(sha256, nameof(sha256));
        }

        public UnityResDBChangeBatch Batch { get; }

        public string Path { get; }

        public string Sha256 { get; }
    }

    internal sealed class UnityResDBChangeQueueStore
    {
        private readonly UnityResDBSettings settings;

        public UnityResDBChangeQueueStore(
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
                    "ResDB watch test override");
            PendingRoot = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ResDbRoot, "watch", "pending"),
                "change queue pending root");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                PendingRoot,
                settings.ProjectRoot,
                "change queue pending root");
        }

        public string ResDbRoot { get; }

        public string PendingRoot { get; }

        public UnityResDBCommittedChangeBatch Commit(UnityResDBChangeBatch batch)
        {
            ValidateProjectOwner(batch);
            if (!string.Equals(batch.SettingsHash, settings.SettingsHash, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "New change queue batch settings do not match the selected target settings.");
            }

            var bytes = batch.ToCanonicalBytes();
            var sha256 = UnityResDBJson.Sha256Hex(bytes);
            var path = GetBatchPath(batch.BatchId, sha256);
            UnityResDBAtomicFile.WriteNew(ResDbRoot, path, bytes);
            return Load(path);
        }

        public UnityResDBCommittedChangeBatch Load(string path)
        {
            var fullPath = RequirePendingLeaf(path);
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                fullPath,
                settings.ProjectRoot,
                "change queue batch");
            var bytes = File.ReadAllBytes(UnityResDBAtomicFile.GetFileSystemPath(fullPath));
            var sha256 = UnityResDBJson.Sha256Hex(bytes);
            var batch = UnityResDBChangeBatch.ParseCanonical(bytes);
            ValidateProjectOwner(batch);
            var expectedName = GetBatchFileName(batch.BatchId, sha256);
            if (!string.Equals(Path.GetFileName(fullPath), expectedName, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Change queue batch filename does not match its batch_id and content hash.");
            }

            return new UnityResDBCommittedChangeBatch(batch, fullPath, sha256);
        }

        public IReadOnlyList<UnityResDBCommittedChangeBatch> LoadPending()
        {
            return LoadDirectory(PendingRoot, "change queue pending root");
        }

        public string AcknowledgeAll(
            IReadOnlyList<UnityResDBCommittedChangeBatch> selected,
            UnityResDBProducerActive publishedActive)
        {
            if (selected == null)
            {
                throw new ArgumentNullException(nameof(selected));
            }

            if (selected.Count == 0)
            {
                throw new InvalidOperationException(
                    "Acknowledgement requires at least one selected change batch.");
            }

            if (publishedActive == null || publishedActive.ProducedSequence <= 0)
            {
                throw new ArgumentException(
                    "Acknowledgement requires a published delta active pointer.",
                    nameof(publishedActive));
            }

            var acknowledgedParent = GetAcknowledgedParent(publishedActive);
            var acknowledgedRoot = GetAcknowledgedRoot(publishedActive);
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                acknowledgedParent,
                settings.ProjectRoot,
                "change queue acknowledged generation");

            if (Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(acknowledgedRoot)))
            {
                if (Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(PendingRoot)))
                {
                    throw new InvalidDataException(
                        "Both pending and acknowledged directories exist for one delta commit.");
                }

                RequireExactSelection(
                    LoadDirectory(acknowledgedRoot, "change queue acknowledgement"),
                    selected);
                return acknowledgedRoot;
            }

            var pending = LoadPending();
            RequireExactSelection(pending, selected);
            Directory.CreateDirectory(acknowledgedParent);
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                acknowledgedParent,
                settings.ProjectRoot,
                "change queue acknowledged generation");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                PendingRoot,
                settings.ProjectRoot,
                "change queue pending root");
            UnityResDBAtomicFile.MoveDirectory(
                ResDbRoot,
                PendingRoot,
                acknowledgedRoot);
            RequireExactSelection(
                LoadDirectory(acknowledgedRoot, "change queue acknowledgement"),
                selected);
            return acknowledgedRoot;
        }

        public IReadOnlyList<UnityResDBCommittedChangeBatch> LoadAcknowledged(
            UnityResDBProducerActive active)
        {
            if (active == null || active.ProducedSequence <= 0)
            {
                throw new ArgumentException(
                    "An acknowledged delta requires a positive active sequence.",
                    nameof(active));
            }

            return LoadDirectory(
                GetAcknowledgedRoot(active),
                "change queue acknowledgement");
        }

        public long RecoverAcknowledgement(
            IReadOnlyList<UnityResDBCommittedChangeBatch> expected,
            UnityResDBProducerActive active)
        {
            if (expected == null || expected.Count == 0)
            {
                throw new ArgumentException(
                    "Interrupted acknowledgement recovery requires selected batches.",
                    nameof(expected));
            }

            var acknowledgedRoot = GetAcknowledgedRoot(active);
            var acknowledgedParent = GetAcknowledgedParent(active);
            var acknowledged = LoadDirectory(
                acknowledgedRoot,
                "change queue acknowledgement");
            var expectedKeys = new HashSet<string>(
                expected.Select(BatchKey),
                StringComparer.Ordinal);
            foreach (var batch in acknowledged)
            {
                if (!expectedKeys.Contains(BatchKey(batch)))
                {
                    throw new InvalidDataException(
                        "Acknowledged queue contains a batch outside the interrupted commit.");
                }
            }

            var acknowledgedKeys = new HashSet<string>(
                acknowledged.Select(BatchKey),
                StringComparer.Ordinal);
            var pending = LoadPending();
            var pendingByKey = pending.ToDictionary(BatchKey, StringComparer.Ordinal);
            Directory.CreateDirectory(acknowledgedParent);
            Directory.CreateDirectory(acknowledgedRoot);
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                acknowledgedRoot,
                settings.ProjectRoot,
                "change queue acknowledgement");
            foreach (var expectedBatch in expected.OrderBy(BatchKey, StringComparer.Ordinal))
            {
                var key = BatchKey(expectedBatch);
                if (acknowledgedKeys.Contains(key))
                {
                    continue;
                }

                if (!pendingByKey.TryGetValue(key, out var pendingBatch))
                {
                    throw new InvalidDataException(
                        "Interrupted acknowledgement batch is missing from both pending and acknowledged evidence.");
                }

                var destination = UnityResDBAtomicFile.RequireUnder(
                    ResDbRoot,
                    Path.Combine(acknowledgedRoot, Path.GetFileName(pendingBatch.Path)),
                    "recovered change queue acknowledgement");
                if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(destination)))
                {
                    throw new InvalidDataException(
                        "Recovered acknowledgement destination already exists.");
                }

                UnityResDBAtomicFile.MoveFile(
                    ResDbRoot,
                    pendingBatch.Path,
                    destination);
            }

            RequireExactSelection(
                LoadDirectory(acknowledgedRoot, "change queue acknowledgement"),
                expected);
            return CountPendingBatches();
        }

        public string AcknowledgeBulk(
            UnityResDBProducerState baselineState,
            UnityResDBProducerActive replacementActive)
        {
            if (baselineState == null)
            {
                throw new ArgumentNullException(nameof(baselineState));
            }

            if (replacementActive == null || replacementActive.ProducedSequence != 0)
            {
                throw new ArgumentException(
                    "Bulk acknowledgement requires a sequence-zero replacement active.",
                    nameof(replacementActive));
            }

            if (!baselineState.Dirty ||
                !string.Equals(
                    baselineState.StagingGeneration,
                    replacementActive.Generation,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Bulk acknowledgement requires the matching dirty staging generation.");
            }

            var root = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(
                    ResDbRoot,
                    "watch",
                    "bulk-acknowledged",
                    replacementActive.Generation,
                    "0-" + replacementActive.HeadManifestSha256),
                "bulk queue acknowledgement");
            var archivedQueue = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(root, "queue"),
                "bulk archived queue");
            var receiptPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(root, "receipt.json"),
                "bulk acknowledgement receipt");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                root,
                settings.ProjectRoot,
                "bulk queue acknowledgement");
            if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(receiptPath)))
            {
                UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                    receiptPath,
                    settings.ProjectRoot,
                    "bulk acknowledgement receipt");
                var archivedDescriptor = DescribeBulkQueue(archivedQueue);
                var expectedReceiptBytes = CreateBulkReceipt(
                    baselineState,
                    replacementActive,
                    archivedDescriptor);
                var persisted = File.ReadAllBytes(
                    UnityResDBAtomicFile.GetFileSystemPath(receiptPath));
                if (!expectedReceiptBytes.SequenceEqual(persisted) ||
                    Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(PendingRoot)))
                {
                    throw new InvalidDataException(
                        "Bulk acknowledgement cannot be reused after its queue or state changed.");
                }

                RequireBulkAcknowledgementShape(root, archivedQueue, receiptPath);
                return root;
            }

            Directory.CreateDirectory(UnityResDBAtomicFile.GetFileSystemPath(root));
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                root,
                settings.ProjectRoot,
                "bulk queue acknowledgement");
            IDictionary<string, object> archivedQueueDescriptor;
            if (Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(PendingRoot)))
            {
                if (Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(archivedQueue)))
                {
                    throw new InvalidDataException(
                        "Bulk queue exists in both pending and acknowledged locations.");
                }

                UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                    PendingRoot,
                    settings.ProjectRoot,
                    "bulk pending queue");
                UnityResDBAtomicFile.MoveDirectory(
                    ResDbRoot,
                    PendingRoot,
                    archivedQueue);
                archivedQueueDescriptor = DescribeBulkQueue(archivedQueue);
            }
            else
            {
                archivedQueueDescriptor = DescribeBulkQueue(archivedQueue);
            }

            var receiptBytes = CreateBulkReceipt(
                baselineState,
                replacementActive,
                archivedQueueDescriptor);
            UnityResDBAtomicFile.WriteNew(ResDbRoot, receiptPath, receiptBytes);
            RequireBulkAcknowledgementShape(root, archivedQueue, receiptPath);
            return root;
        }

        private IReadOnlyList<UnityResDBCommittedChangeBatch> LoadDirectory(
            string root,
            string description)
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                root,
                settings.ProjectRoot,
                description);
            if (!Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(root)))
            {
                return new ReadOnlyCollection<UnityResDBCommittedChangeBatch>(
                    new List<UnityResDBCommittedChangeBatch>());
            }

            var paths = Directory.EnumerateFileSystemEntries(
                    UnityResDBAtomicFile.GetFileSystemPath(root),
                    "*",
                    SearchOption.TopDirectoryOnly)
                .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
                .ToArray();
            var batches = new List<UnityResDBCommittedChangeBatch>(paths.Length);
            var batchIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var path in paths)
            {
                var fileName = Path.GetFileName(path);
                if (Directory.Exists(path) ||
                    fileName.StartsWith(".tmp-", StringComparison.Ordinal) ||
                    !fileName.EndsWith(".json", StringComparison.Ordinal))
                {
                    throw new InvalidDataException(
                        "Change queue contains an uncommitted or unknown file: " + fileName);
                }

                var batch = LoadFromDirectory(path, root);
                if (!batchIds.Add(batch.Batch.BatchId))
                {
                    throw new InvalidDataException(
                        "Change queue contains a duplicate batch_id: " + batch.Batch.BatchId);
                }

                batches.Add(batch);
            }

            return new ReadOnlyCollection<UnityResDBCommittedChangeBatch>(batches);
        }

        private UnityResDBCommittedChangeBatch LoadFromDirectory(string path, string root)
        {
            var fullPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                path,
                "change queue batch");
            var fullRoot = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                root,
                "change queue directory");
            var comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (!string.Equals(Path.GetDirectoryName(fullPath), fullRoot, comparison))
            {
                throw new InvalidDataException(
                    "Change queue batch must be a direct child of its queue directory.");
            }

            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                fullPath,
                settings.ProjectRoot,
                "change queue batch");
            var bytes = File.ReadAllBytes(UnityResDBAtomicFile.GetFileSystemPath(fullPath));
            var sha256 = UnityResDBJson.Sha256Hex(bytes);
            var batch = UnityResDBChangeBatch.ParseCanonical(bytes);
            ValidateProjectOwner(batch);
            var expectedName = GetBatchFileName(batch.BatchId, sha256);
            if (!string.Equals(Path.GetFileName(fullPath), expectedName, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Change queue batch filename does not match its batch_id and content hash.");
            }

            return new UnityResDBCommittedChangeBatch(batch, fullPath, sha256);
        }

        private static void RequireExactSelection(
            IReadOnlyList<UnityResDBCommittedChangeBatch> actual,
            IReadOnlyList<UnityResDBCommittedChangeBatch> expected)
        {
            var actualKeys = actual
                .Select(BatchKey)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            var expectedKeys = expected
                .Select(BatchKey)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            if (!actualKeys.SequenceEqual(expectedKeys, StringComparer.Ordinal))
            {
                throw new InvalidOperationException(
                    "Pending change queue changed after reconciliation selected its batch set.");
            }
        }

        private static string BatchKey(UnityResDBCommittedChangeBatch batch)
        {
            if (batch == null)
            {
                throw new InvalidDataException("Selected change batch cannot be null.");
            }

            return batch.Batch.BatchId + "|" + batch.Sha256 + "|" +
                Path.GetFileName(batch.Path);
        }

        public long CountPendingBatches()
        {
            var count = (long)LoadPending().Count;
            if (count > UnityResDBProtocol.MaxSafeInteger)
            {
                throw new InvalidDataException(
                    "Change queue pending batch count exceeds the safe-integer range.");
            }

            return count;
        }

        public string GetBatchPath(string batchId, string sha256)
        {
            return UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(PendingRoot, GetBatchFileName(batchId, sha256)),
                "change queue batch");
        }

        public static string GetBatchFileName(string batchId, string sha256)
        {
            return UnityResDBProtocol.RequireUuidV4(batchId, nameof(batchId)) + "-" +
                UnityResDBProtocol.RequireSha256(sha256, nameof(sha256)) + ".json";
        }

        private string RequirePendingLeaf(string path)
        {
            var fullPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                path,
                "change queue batch");
            var parent = Path.GetDirectoryName(fullPath);
            var comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (!string.Equals(parent, PendingRoot, comparison))
            {
                throw new InvalidDataException(
                    "Change queue batch must be a direct child of the pending root.");
            }

            return fullPath;
        }

        private void ValidateProjectOwner(UnityResDBChangeBatch batch)
        {
            if (batch == null)
            {
                throw new ArgumentNullException(nameof(batch));
            }

            if (!string.Equals(batch.ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(batch.InstanceId, settings.InstanceId, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Change queue batch owner does not match the selected project checkout.");
            }
        }

        private string GetAcknowledgedParent(UnityResDBProducerActive active)
        {
            return UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(
                    ResDbRoot,
                    "watch",
                    "acknowledged",
                    active.Generation),
                "change queue acknowledged generation");
        }

        private string GetAcknowledgedRoot(UnityResDBProducerActive active)
        {
            var directoryName = active.ProducedSequence.ToString(
                    CultureInfo.InvariantCulture) +
                "-" + active.HeadManifestSha256;
            return UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(GetAcknowledgedParent(active), directoryName),
                "change queue acknowledgement");
        }

        private byte[] CreateBulkReceipt(
            UnityResDBProducerState baselineState,
            UnityResDBProducerActive replacementActive,
            IDictionary<string, object> archivedQueueDescriptor)
        {
            // The receipt acknowledges the immutable v1 queue transport. A v2
            // replacement is produced only by the authoritative bulk rebuild.
            return UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member(
                        "record_type",
                        "bulk_reconcile_acknowledgement"),
                    UnityResDBJson.Member(
                        "protocol_schema_version",
                        UnityResDBChangeBatch.LegacyQueueTransportProtocolSchemaVersion),
                    UnityResDBJson.Member(
                        "producer_version",
                        UnityResDBBuildEpoch.PackageVersion),
                    UnityResDBJson.Member("project_id", settings.ProjectId),
                    UnityResDBJson.Member("instance_id", settings.InstanceId),
                    UnityResDBJson.Member("settings_hash", settings.SettingsHash),
                    UnityResDBJson.Member(
                        "previous_active",
                        baselineState.Active?.ToJsonObject()),
                    UnityResDBJson.Member(
                        "previous_pending_count",
                        baselineState.PendingCount),
                    UnityResDBJson.Member(
                        "archived_queue",
                        archivedQueueDescriptor),
                    UnityResDBJson.Member(
                        "replacement_active",
                        replacementActive.ToJsonObject())),
                appendLf: true);
        }

        private IDictionary<string, object> DescribeBulkQueue(string root)
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                root,
                settings.ProjectRoot,
                "bulk archived queue");
            var entries = new List<object>();
            if (Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(root)))
            {
                foreach (var path in Directory.EnumerateFileSystemEntries(
                    UnityResDBAtomicFile.GetFileSystemPath(root),
                    "*",
                    SearchOption.TopDirectoryOnly).OrderBy(
                        path => Path.GetFileName(path),
                        StringComparer.Ordinal))
                {
                    var fileName = Path.GetFileName(path);
                    var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(path);
                    if (Directory.Exists(fileSystemPath))
                    {
                        throw new InvalidDataException(
                            "Bulk archived queue contains an unexpected directory: " + fileName);
                    }

                    UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                        path,
                        settings.ProjectRoot,
                        "bulk archived queue entry");
                    var bytes = File.ReadAllBytes(fileSystemPath);
                    entries.Add(UnityResDBJson.Object(
                        UnityResDBJson.Member("file", fileName),
                        UnityResDBJson.Member("byte_count", bytes.LongLength),
                        UnityResDBJson.Member("sha256", UnityResDBJson.Sha256Hex(bytes))));
                }
            }

            var canonicalEntries = UnityResDBJson.Serialize(entries);
            return UnityResDBJson.Object(
                UnityResDBJson.Member("entry_count", entries.Count),
                UnityResDBJson.Member(
                    "entries_sha256",
                    UnityResDBJson.Sha256Hex(canonicalEntries)));
        }

        private void RequireBulkAcknowledgementShape(
            string root,
            string archivedQueue,
            string receiptPath)
        {
            var expected = new HashSet<string>(StringComparer.Ordinal)
            {
                Path.GetFileName(receiptPath)
            };
            if (Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(archivedQueue)))
            {
                expected.Add(Path.GetFileName(archivedQueue));
            }

            var actual = Directory.EnumerateFileSystemEntries(
                    UnityResDBAtomicFile.GetFileSystemPath(root),
                    "*",
                    SearchOption.TopDirectoryOnly)
                .Select(Path.GetFileName)
                .ToHashSet(StringComparer.Ordinal);
            if (!actual.SetEquals(expected))
            {
                throw new InvalidDataException(
                    "Bulk acknowledgement contains unexpected completion evidence.");
            }
        }
    }
}
