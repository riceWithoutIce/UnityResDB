using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBPublishedSnapshotUnavailableException : InvalidOperationException
    {
        public UnityResDBPublishedSnapshotUnavailableException(string message)
            : base(message)
        {
        }
    }

    internal sealed class UnityResDBPublishedSnapshot
    {
        public UnityResDBPublishedSnapshot(
            UnityResDBProducerState producerState,
            UnityResDBSnapshotManifest manifest,
            string manifestSha256,
            bool producerStateStable,
            IList<UnityResDBAssetRecord> assets,
            IList<UnityResDBDependencyEdge> dependencyEdges)
        {
            ProducerState = producerState ?? throw new ArgumentNullException(nameof(producerState));
            Manifest = manifest ?? throw new ArgumentNullException(nameof(manifest));
            ManifestSha256 = UnityResDBProtocol.RequireSha256(
                manifestSha256,
                nameof(manifestSha256));
            ProducerStateStable = producerStateStable;
            Assets = new ReadOnlyCollection<UnityResDBAssetRecord>(new List<UnityResDBAssetRecord>(
                assets ?? throw new ArgumentNullException(nameof(assets))));
            DependencyEdges = new ReadOnlyCollection<UnityResDBDependencyEdge>(
                new List<UnityResDBDependencyEdge>(
                    dependencyEdges ?? throw new ArgumentNullException(nameof(dependencyEdges))));
        }

        public UnityResDBProducerState ProducerState { get; }

        public UnityResDBSnapshotManifest Manifest { get; }

        public string ManifestSha256 { get; }

        public long Sequence => ProducerState.Active.ProducedSequence;

        public string HeadManifestSha256 => ProducerState.Active.HeadManifestSha256;

        public bool ProducerStateStable { get; }

        public IReadOnlyList<UnityResDBAssetRecord> Assets { get; }

        public IReadOnlyList<UnityResDBDependencyEdge> DependencyEdges { get; }
    }

    internal sealed class UnityResDBPublishedSnapshotReader
    {
        private const int StreamBufferSize = 64 * 1024;

        private readonly UnityResDBSettings settings;
        private readonly Func<string, byte[]> producerStateReader;

        public UnityResDBPublishedSnapshotReader(
            UnityResDBSettings settings,
            string resDbRootOverride = null,
            Func<string, byte[]> producerStateReader = null)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.producerStateReader = producerStateReader ?? ReadAtomicPointer;
            var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(settings.ProjectRoot);
            ResDbRoot = resDbRootOverride == null
                ? defaultRoot
                : UnityResDBAtomicFile.RequireUnderOrEqual(
                    defaultRoot,
                    resDbRootOverride,
                    "ResDB reader override");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                ResDbRoot,
                settings.ProjectRoot,
                "ResDB reader root");
            StatePath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ResDbRoot, "state", "producer-state.json"),
                "producer state");
        }

        public string ResDbRoot { get; }

        public string StatePath { get; }

        public UnityResDBPublishedSnapshot ReadActive()
        {
            RequireSafePath(StatePath, "producer state");
            if (!File.Exists(StatePath))
            {
                throw new UnityResDBPublishedSnapshotUnavailableException(
                    "No producer state exists for the selected project checkout.");
            }

            var selectedProducerStateBytes = producerStateReader(StatePath);
            var producerState = UnityResDBProducerState.ParseCanonical(selectedProducerStateBytes);
            ValidateProducerOwner(producerState);
            var active = producerState.Active;
            if (active == null)
            {
                throw new UnityResDBPublishedSnapshotUnavailableException(
                    "Producer state has no active complete snapshot.");
            }

            var generationDirectory = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ResDbRoot, "export", "snapshots", active.Generation),
                "active snapshot generation");
            RequireSafePath(generationDirectory, "active snapshot generation");
            if (!Directory.Exists(generationDirectory))
            {
                throw new InvalidDataException(
                    "Producer active references a missing snapshot generation directory.");
            }

            var manifestPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(generationDirectory, "manifest.json"),
                "active snapshot manifest");
            var manifestBytes = ReadImmutableFile(manifestPath, "active snapshot manifest");
            var manifestSha256 = UnityResDBJson.Sha256Hex(manifestBytes);
            if (!string.Equals(
                manifestSha256,
                active.SnapshotManifestSha256,
                StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Active snapshot manifest hash does not match producer state.");
            }

            var manifest = UnityResDBSnapshotManifest.ParseCanonical(manifestBytes);
            ValidateManifestIdentity(producerState, manifest);

            var assets = ReadPayload(
                generationDirectory,
                manifest.Assets,
                "snapshot assets",
                (root, context) => UnityResDBProtocolRecordCodec.ParseAsset(
                    root,
                    context,
                    manifest.Coverage));
            var edges = ReadPayload(
                generationDirectory,
                manifest.DependencyEdges,
                "snapshot dependency edges",
                UnityResDBProtocolRecordCodec.ParseEdge);
            UnityResDBProtocolRecordCodec.ValidateGraph(assets, edges, manifest.Coverage);
            var currentGraph = new UnityResDBGraph(assets, edges);
            var currentHead = manifestSha256;
            for (long sequence = 1; sequence <= active.ProducedSequence; sequence++)
            {
                currentGraph = ReadAndApplyDelta(
                    producerState,
                    manifest,
                    currentGraph,
                    sequence,
                    currentHead,
                    out currentHead);
            }

            if (!string.Equals(currentHead, active.HeadManifestSha256, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Active delta chain head does not match producer state.");
            }

            var producerStateStable = ObserveProducerStateStable(selectedProducerStateBytes);

            return new UnityResDBPublishedSnapshot(
                producerState,
                manifest,
                manifestSha256,
                producerStateStable,
                currentGraph.Assets.ToList(),
                currentGraph.DependencyEdges.ToList());
        }

        private UnityResDBGraph ReadAndApplyDelta(
            UnityResDBProducerState producerState,
            UnityResDBSnapshotManifest snapshotManifest,
            UnityResDBGraph baseGraph,
            long sequence,
            string previousHead,
            out string manifestSha256)
        {
            var active = producerState.Active;
            var directory = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(
                    ResDbRoot,
                    "export",
                    "deltas",
                    active.Generation,
                    sequence.ToString(CultureInfo.InvariantCulture)),
                "active delta sequence");
            RequireSafePath(directory, "active delta sequence");
            if (!Directory.Exists(directory))
            {
                throw new InvalidDataException(
                    "Active delta chain contains a missing sequence directory: " + sequence + ".");
            }

            var manifestPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(directory, "manifest.json"),
                "active delta manifest");
            var manifestBytes = ReadImmutableFile(manifestPath, "active delta manifest");
            manifestSha256 = UnityResDBJson.Sha256Hex(manifestBytes);
            var manifest = UnityResDBDeltaManifest.ParseCanonical(manifestBytes);
            var expectedBase = new UnityResDBProducerActive(
                active.Generation,
                active.SettingsHash,
                active.SnapshotManifestSha256,
                sequence - 1,
                previousHead);
            if (!string.Equals(manifest.ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(manifest.InstanceId, settings.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(manifest.Generation, expectedBase.Generation, StringComparison.Ordinal) ||
                !string.Equals(manifest.SettingsHash, expectedBase.SettingsHash, StringComparison.Ordinal) ||
                manifest.FromSequence != expectedBase.ProducedSequence ||
                manifest.ToSequence != expectedBase.ProducedSequence + 1 ||
                !string.Equals(
                    manifest.PreviousManifestSha256,
                    expectedBase.HeadManifestSha256,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    manifest.ProducerVersion,
                    producerState.ProducerVersion,
                    StringComparison.Ordinal) ||
                !UnityResDBJson.Serialize(manifest.Coverage.ToJsonObject()).SequenceEqual(
                    UnityResDBJson.Serialize(snapshotManifest.Coverage.ToJsonObject())))
            {
                throw new InvalidDataException(
                    "Delta identity or coverage differs from its generation snapshot.");
            }

            var operationsBytes = ReadPayloadBytes(
                directory,
                manifest.Operations,
                "delta operations");
            var delta = UnityResDBDelta.ParseCanonical(operationsBytes, snapshotManifest.Coverage);
            if (delta.Operations.Count != manifest.Operations.RecordCount)
            {
                throw new InvalidDataException(
                    "Delta operation count does not match its manifest descriptor.");
            }

            return UnityResDBGraphDeltaApplier.Apply(
                baseGraph.Assets,
                baseGraph.DependencyEdges,
                delta,
                snapshotManifest.Coverage);
        }

        private byte[] ReadPayloadBytes(
            string directory,
            UnityResDBPayloadDescriptor descriptor,
            string description)
        {
            var path = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(directory, descriptor.FileName),
                description);
            RequireSafePath(path, description);
            if (!File.Exists(path))
            {
                throw new InvalidDataException(description + " payload is missing.");
            }

            using (var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                StreamBufferSize,
                FileOptions.SequentialScan))
            {
                ValidatePayloadDescriptor(stream, descriptor, description);
                stream.Position = 0;
                using (var buffer = new MemoryStream())
                {
                    stream.CopyTo(buffer);
                    return buffer.ToArray();
                }
            }
        }

        private bool ObserveProducerStateStable(byte[] selectedProducerStateBytes)
        {
            try
            {
                RequireSafePath(StatePath, "producer state observation");
                if (!File.Exists(StatePath))
                {
                    return false;
                }

                var observed = producerStateReader(StatePath);
                return observed != null && selectedProducerStateBytes.SequenceEqual(observed);
            }
            catch (UnityResDBPublishedSnapshotUnavailableException)
            {
                return false;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            catch (InvalidDataException)
            {
                return false;
            }
        }

        private void ValidateProducerOwner(UnityResDBProducerState state)
        {
            if (!string.Equals(state.ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(state.InstanceId, settings.InstanceId, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Producer state belongs to a different project or checkout.");
            }
        }

        private void ValidateManifestIdentity(
            UnityResDBProducerState state,
            UnityResDBSnapshotManifest manifest)
        {
            var active = state.Active;
            if (!string.Equals(manifest.ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(manifest.InstanceId, settings.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(manifest.ProjectId, state.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(manifest.InstanceId, state.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(manifest.SettingsHash, active.SettingsHash, StringComparison.Ordinal) ||
                !string.Equals(manifest.Generation, active.Generation, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Active snapshot manifest identity does not match its producer pointer.");
            }
        }

        private List<T> ReadPayload<T>(
            string generationDirectory,
            UnityResDBPayloadDescriptor descriptor,
            string description,
            Func<IDictionary<string, object>, string, T> parseRecord)
        {
            if (descriptor.RecordCount > int.MaxValue)
            {
                throw new NotSupportedException(
                    description + " exceeds the in-memory reader record capacity.");
            }

            var path = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(generationDirectory, descriptor.FileName),
                description);
            RequireSafePath(path, description);
            if (!File.Exists(path))
            {
                throw new InvalidDataException(description + " payload is missing.");
            }

            using (var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                StreamBufferSize,
                FileOptions.SequentialScan))
            {
                ValidatePayloadDescriptor(stream, descriptor, description);
                stream.Position = 0;
                return ParsePayloadRecords(
                    stream,
                    (int)descriptor.RecordCount,
                    description,
                    parseRecord);
            }
        }

        private static void ValidatePayloadDescriptor(
            Stream stream,
            UnityResDBPayloadDescriptor descriptor,
            string description)
        {
            var buffer = new byte[StreamBufferSize];
            long byteCount = 0;
            long recordCount = 0;
            var lastByte = -1;
            using (var sha256 = SHA256.Create())
            {
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    sha256.TransformBlock(buffer, 0, read, null, 0);
                    byteCount = checked(byteCount + read);
                    for (var index = 0; index < read; index++)
                    {
                        if (buffer[index] == (byte)'\n')
                        {
                            recordCount++;
                        }
                    }

                    lastByte = buffer[read - 1];
                }

                sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                if (byteCount != descriptor.ByteCount ||
                    recordCount != descriptor.RecordCount ||
                    !string.Equals(ToLowerHex(sha256.Hash), descriptor.Sha256, StringComparison.Ordinal))
                {
                    throw new InvalidDataException(
                        description + " byte count, record count, or SHA-256 does not match its manifest.");
                }
            }

            if ((byteCount == 0 && descriptor.RecordCount != 0) ||
                (byteCount > 0 && lastByte != (byte)'\n'))
            {
                throw new InvalidDataException(
                    description + " must be empty or end every JSONL record with LF.");
            }
        }

        private static List<T> ParsePayloadRecords<T>(
            Stream stream,
            int expectedCount,
            string description,
            Func<IDictionary<string, object>, string, T> parseRecord)
        {
            var records = new List<T>(expectedCount);
            var buffer = new byte[StreamBufferSize];
            using (var line = new MemoryStream())
            {
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    var segmentStart = 0;
                    for (var index = 0; index < read; index++)
                    {
                        if (buffer[index] != (byte)'\n')
                        {
                            continue;
                        }

                        line.Write(buffer, segmentStart, index - segmentStart + 1);
                        if (line.Length == 1)
                        {
                            throw new InvalidDataException(description + " contains a blank JSONL line.");
                        }

                        var context = description + " record " + records.Count;
                        var root = UnityResDBProtocol.ParseCanonicalObject(line.ToArray(), context);
                        records.Add(parseRecord(root, context));
                        line.SetLength(0);
                        segmentStart = index + 1;
                    }

                    if (segmentStart < read)
                    {
                        line.Write(buffer, segmentStart, read - segmentStart);
                    }
                }

                if (line.Length != 0)
                {
                    throw new InvalidDataException(description + " has a record without a final LF.");
                }
            }

            if (records.Count != expectedCount)
            {
                throw new InvalidDataException(description + " parsed record count changed during reading.");
            }

            return records;
        }

        private static UnityResDBAssetRecord ParseAsset(
            IDictionary<string, object> root,
            string context,
            UnityResDBCoverage coverage)
        {
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "extension",
                "guid",
                "importer_type",
                "labels",
                "main_type",
                "name",
                "normalized_path",
                "path",
                "record_type",
                "state");
            UnityResDBProtocol.RequireConstant(root, "record_type", "asset", context);
            UnityResDBProtocol.RequireConstant(root, "state", "present", context);

            var guid = UnityResDBJson.RequireString(root, "guid", context);
            if (!UnityResDBSettings.IsUnityGuid(guid))
            {
                throw new InvalidDataException(context + ".guid is not a lowercase Unity GUID.");
            }

            var path = UnityResDBJson.RequireString(root, "path", context);
            UnityResDBProtocol.RequireAssetPath(path, context + ".path");
            var normalizedPath = UnityResDBJson.RequireString(root, "normalized_path", context);
            var expectedNormalizedPath = path
                .Normalize(NormalizationForm.FormC)
                .ToLowerInvariant();
            if (!string.Equals(normalizedPath, expectedNormalizedPath, StringComparison.Ordinal))
            {
                throw new InvalidDataException(context + ".normalized_path does not match path.");
            }

            var extension = UnityResDBJson.RequireString(root, "extension", context);
            var expectedExtension = Path.GetExtension(path).ToLowerInvariant();
            if (!string.Equals(extension, expectedExtension, StringComparison.Ordinal))
            {
                throw new InvalidDataException(context + ".extension does not match path.");
            }

            if (extension.Length > 0)
            {
                UnityResDBProtocol.RequireExtension(extension, context + ".extension");
            }

            var mainType = UnityResDBJson.RequireString(root, "main_type", context);
            var importerType = UnityResDBJson.RequireString(root, "importer_type", context);
            UnityResDBProtocol.RequireTypeId(mainType, context + ".main_type");
            UnityResDBProtocol.RequireTypeId(importerType, context + ".importer_type");
            if (!coverage.Includes(path, mainType, importerType))
            {
                throw new InvalidDataException(context + " is outside its manifest coverage.");
            }

            var labels = UnityResDBProtocol.RequireSortedStrings(
                root,
                "labels",
                context,
                (label, labelContext) =>
                {
                    if (label.Length == 0)
                    {
                        throw new InvalidDataException(labelContext + " must not be empty.");
                    }
                });
            return new UnityResDBAssetRecord(
                guid,
                path,
                normalizedPath,
                UnityResDBJson.RequireString(root, "name", context),
                extension,
                mainType,
                importerType,
                labels);
        }

        private static UnityResDBDependencyEdge ParseEdge(
            IDictionary<string, object> root,
            string context)
        {
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "record_type",
                "relation_kind",
                "source_guid",
                "target_guid");
            UnityResDBProtocol.RequireConstant(root, "record_type", "dependency_edge", context);
            UnityResDBProtocol.RequireConstant(
                root,
                "relation_kind",
                "asset_database_direct",
                context);
            var sourceGuid = UnityResDBJson.RequireString(root, "source_guid", context);
            var targetGuid = UnityResDBJson.RequireString(root, "target_guid", context);
            if (!UnityResDBSettings.IsUnityGuid(sourceGuid) ||
                !UnityResDBSettings.IsUnityGuid(targetGuid))
            {
                throw new InvalidDataException(context + " has an invalid endpoint GUID.");
            }

            return new UnityResDBDependencyEdge(sourceGuid, targetGuid);
        }

        private static void ValidateGraph(
            IList<UnityResDBAssetRecord> assets,
            IList<UnityResDBDependencyEdge> edges)
        {
            var guids = new HashSet<string>(StringComparer.Ordinal);
            var paths = new HashSet<string>(StringComparer.Ordinal);
            string previousGuid = null;
            foreach (var asset in assets)
            {
                if ((previousGuid != null && string.CompareOrdinal(previousGuid, asset.Guid) >= 0) ||
                    !guids.Add(asset.Guid) ||
                    !paths.Add(asset.Path))
                {
                    throw new InvalidDataException(
                        "Snapshot assets are not strictly GUID-ordered with unique paths.");
                }

                previousGuid = asset.Guid;
            }

            UnityResDBDependencyEdge previousEdge = null;
            foreach (var edge in edges)
            {
                if (!guids.Contains(edge.SourceGuid) ||
                    !guids.Contains(edge.TargetGuid) ||
                    string.Equals(edge.SourceGuid, edge.TargetGuid, StringComparison.Ordinal) ||
                    (previousEdge != null && CompareEdges(previousEdge, edge) >= 0))
                {
                    throw new InvalidDataException(
                        "Snapshot dependency edges are invalid, dangling, self-referential, or unordered.");
                }

                previousEdge = edge;
            }
        }

        private static int CompareEdges(
            UnityResDBDependencyEdge left,
            UnityResDBDependencyEdge right)
        {
            var source = string.CompareOrdinal(left.SourceGuid, right.SourceGuid);
            if (source != 0)
            {
                return source;
            }

            var target = string.CompareOrdinal(left.TargetGuid, right.TargetGuid);
            return target != 0
                ? target
                : string.CompareOrdinal(left.RelationKind, right.RelationKind);
        }

        private byte[] ReadAtomicPointer(string path)
        {
            try
            {
                using (var stream = new FileStream(
                    path,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete))
                using (var buffer = new MemoryStream())
                {
                    stream.CopyTo(buffer);
                    return buffer.ToArray();
                }
            }
            catch (FileNotFoundException)
            {
                throw new UnityResDBPublishedSnapshotUnavailableException(
                    "Producer state disappeared before it could be selected.");
            }
            catch (DirectoryNotFoundException)
            {
                throw new UnityResDBPublishedSnapshotUnavailableException(
                    "Producer state disappeared before it could be selected.");
            }
        }

        private byte[] ReadImmutableFile(string path, string description)
        {
            RequireSafePath(path, description);
            if (!File.Exists(path))
            {
                throw new InvalidDataException(description + " is missing.");
            }

            using (var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read))
            using (var buffer = new MemoryStream())
            {
                stream.CopyTo(buffer);
                return buffer.ToArray();
            }
        }

        private void RequireSafePath(string path, string description)
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                path,
                settings.ProjectRoot,
                description);
        }

        private static string ToLowerHex(byte[] bytes)
        {
            var builder = new StringBuilder(bytes.Length * 2);
            foreach (var value in bytes)
            {
                builder.Append(value.ToString("x2", CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }
    }
}
