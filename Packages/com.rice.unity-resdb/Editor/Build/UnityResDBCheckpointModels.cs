using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBBuildEpoch : IEquatable<UnityResDBBuildEpoch>
    {
        public const int CheckpointSchemaVersion = 2;
        public const int KernelVersion = 2;
        public const string PackageVersion = "0.2.0";

        public UnityResDBBuildEpoch(
            string projectId,
            string instanceId,
            string settingsHash,
            string unityVersion,
            string packageVersion,
            int kernelVersion,
            int checkpointSchemaVersion,
            uint artifactDependencyVersion,
            uint artifactProcessedVersion)
        {
            ProjectId = projectId;
            InstanceId = instanceId;
            SettingsHash = settingsHash;
            UnityVersion = unityVersion;
            PackageVersionValue = packageVersion;
            KernelVersionValue = kernelVersion;
            CheckpointSchemaVersionValue = checkpointSchemaVersion;
            ArtifactDependencyVersion = artifactDependencyVersion;
            ArtifactProcessedVersion = artifactProcessedVersion;
        }

        public string ProjectId { get; }

        public string InstanceId { get; }

        public string SettingsHash { get; }

        public string UnityVersion { get; }

        public string PackageVersionValue { get; }

        public int KernelVersionValue { get; }

        public int CheckpointSchemaVersionValue { get; }

        public uint ArtifactDependencyVersion { get; }

        public uint ArtifactProcessedVersion { get; }

        public bool Equals(UnityResDBBuildEpoch other)
        {
            return other != null &&
                string.Equals(ProjectId, other.ProjectId, StringComparison.Ordinal) &&
                string.Equals(InstanceId, other.InstanceId, StringComparison.Ordinal) &&
                string.Equals(SettingsHash, other.SettingsHash, StringComparison.Ordinal) &&
                string.Equals(UnityVersion, other.UnityVersion, StringComparison.Ordinal) &&
                string.Equals(PackageVersionValue, other.PackageVersionValue, StringComparison.Ordinal) &&
                KernelVersionValue == other.KernelVersionValue &&
                CheckpointSchemaVersionValue == other.CheckpointSchemaVersionValue &&
                ArtifactDependencyVersion == other.ArtifactDependencyVersion &&
                ArtifactProcessedVersion == other.ArtifactProcessedVersion;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as UnityResDBBuildEpoch);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = StringComparer.Ordinal.GetHashCode(ProjectId ?? string.Empty);
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(InstanceId ?? string.Empty);
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(SettingsHash ?? string.Empty);
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(UnityVersion ?? string.Empty);
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(PackageVersionValue ?? string.Empty);
                hash = (hash * 397) ^ KernelVersionValue;
                hash = (hash * 397) ^ CheckpointSchemaVersionValue;
                hash = (hash * 397) ^ (int)ArtifactDependencyVersion;
                hash = (hash * 397) ^ (int)ArtifactProcessedVersion;
                return hash;
            }
        }

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("artifact_dependency_version", (long)ArtifactDependencyVersion),
                UnityResDBJson.Member("artifact_processed_version", (long)ArtifactProcessedVersion),
                UnityResDBJson.Member("checkpoint_schema_version", CheckpointSchemaVersionValue),
                UnityResDBJson.Member("instance_id", InstanceId),
                UnityResDBJson.Member("kernel_version", KernelVersionValue),
                UnityResDBJson.Member("package_version", PackageVersionValue),
                UnityResDBJson.Member("project_id", ProjectId),
                UnityResDBJson.Member("settings_hash", SettingsHash),
                UnityResDBJson.Member("unity_version", UnityVersion));
        }

        public static UnityResDBBuildEpoch Parse(object value)
        {
            const string context = "checkpoint.build_epoch";
            var root = UnityResDBJson.RequireObject(value, context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "artifact_dependency_version",
                "artifact_processed_version",
                "checkpoint_schema_version",
                "instance_id",
                "kernel_version",
                "package_version",
                "project_id",
                "settings_hash",
                "unity_version");
            return new UnityResDBBuildEpoch(
                UnityResDBJson.RequireString(root, "project_id", context),
                RequireSha256(root, "instance_id", context),
                RequireSha256(root, "settings_hash", context),
                RequireNonEmpty(root, "unity_version", context),
                RequireNonEmpty(root, "package_version", context),
                RequireInt32(root, "kernel_version", context, minimum: 1),
                RequireInt32(root, "checkpoint_schema_version", context, minimum: 1),
                RequireUInt32(root, "artifact_dependency_version", context),
                RequireUInt32(root, "artifact_processed_version", context));
        }

        private static string RequireNonEmpty(
            IDictionary<string, object> value,
            string name,
            string context)
        {
            var result = UnityResDBJson.RequireString(value, name, context);
            if (string.IsNullOrEmpty(result))
            {
                throw new InvalidDataException(context + "." + name + " must not be empty.");
            }

            return result;
        }

        internal static string RequireSha256(
            IDictionary<string, object> value,
            string name,
            string context,
            bool allowEmpty = false)
        {
            var result = UnityResDBJson.RequireString(value, name, context);
            if (allowEmpty && result.Length == 0)
            {
                return result;
            }

            if (result.Length != 64 || result.Any(character =>
                (character < '0' || character > '9') &&
                (character < 'a' || character > 'f')))
            {
                throw new InvalidDataException(context + "." + name + " must be lowercase SHA-256 hex.");
            }

            return result;
        }

        internal static int RequireInt32(
            IDictionary<string, object> value,
            string name,
            string context,
            int minimum = 0)
        {
            var result = UnityResDBJson.RequireInteger(value, name, context);
            if (result < minimum || result > int.MaxValue)
            {
                throw new InvalidDataException(context + "." + name + " is outside the supported range.");
            }

            return (int)result;
        }

        private static uint RequireUInt32(
            IDictionary<string, object> value,
            string name,
            string context)
        {
            var result = UnityResDBJson.RequireInteger(value, name, context);
            if (result < 0 || result > uint.MaxValue)
            {
                throw new InvalidDataException(context + "." + name + " is outside UInt32 range.");
            }

            return (uint)result;
        }
    }

    internal enum UnityResDBCheckpointEventKind
    {
        CandidateSeen,
        RootDone,
        MetadataDone,
        EdgeObserved,
        DependencyDone,
        DependencyReset,
        PhaseDone
    }

    internal sealed class UnityResDBCheckpointRecord
    {
        private UnityResDBCheckpointRecord(UnityResDBCheckpointEventKind kind)
        {
            Kind = kind;
        }

        public UnityResDBCheckpointEventKind Kind { get; }

        public string Guid { get; private set; }

        public string Path { get; private set; }

        public int CompletedCount { get; private set; }

        public UnityResDBAssetRecord Asset { get; private set; }

        public UnityResDBDependencyEdge Edge { get; private set; }

        public UnityResDBSnapshotPhase Phase { get; private set; }

        public static UnityResDBCheckpointRecord CandidateSeen(UnityResDBCandidate candidate)
        {
            return new UnityResDBCheckpointRecord(UnityResDBCheckpointEventKind.CandidateSeen)
            {
                Guid = candidate.Guid,
                Path = candidate.Path
            };
        }

        public static UnityResDBCheckpointRecord RootDone(int completedRootCount)
        {
            return new UnityResDBCheckpointRecord(UnityResDBCheckpointEventKind.RootDone)
            {
                CompletedCount = completedRootCount
            };
        }

        public static UnityResDBCheckpointRecord MetadataDone(string guid, UnityResDBAssetRecord asset)
        {
            return new UnityResDBCheckpointRecord(UnityResDBCheckpointEventKind.MetadataDone)
            {
                Guid = guid,
                Asset = asset
            };
        }

        public static UnityResDBCheckpointRecord EdgeObserved(UnityResDBDependencyEdge edge)
        {
            return new UnityResDBCheckpointRecord(UnityResDBCheckpointEventKind.EdgeObserved)
            {
                Edge = edge
            };
        }

        public static UnityResDBCheckpointRecord DependencyDone(string sourceGuid, int completedSourceCount)
        {
            return new UnityResDBCheckpointRecord(UnityResDBCheckpointEventKind.DependencyDone)
            {
                Guid = sourceGuid,
                CompletedCount = completedSourceCount
            };
        }

        public static UnityResDBCheckpointRecord DependencyReset(string sourceGuid)
        {
            return new UnityResDBCheckpointRecord(UnityResDBCheckpointEventKind.DependencyReset)
            {
                Guid = sourceGuid
            };
        }

        public static UnityResDBCheckpointRecord PhaseDone(UnityResDBSnapshotPhase phase)
        {
            return new UnityResDBCheckpointRecord(UnityResDBCheckpointEventKind.PhaseDone)
            {
                Phase = phase
            };
        }

        public IDictionary<string, object> ToJsonObject()
        {
            switch (Kind)
            {
                case UnityResDBCheckpointEventKind.CandidateSeen:
                    return UnityResDBJson.Object(
                        UnityResDBJson.Member("event", "candidate_seen"),
                        UnityResDBJson.Member("guid", Guid),
                        UnityResDBJson.Member("path", Path));
                case UnityResDBCheckpointEventKind.RootDone:
                    return UnityResDBJson.Object(
                        UnityResDBJson.Member("completed_root_count", CompletedCount),
                        UnityResDBJson.Member("event", "root_done"));
                case UnityResDBCheckpointEventKind.MetadataDone:
                    return UnityResDBJson.Object(
                        UnityResDBJson.Member("asset", Asset == null ? null : Asset.ToJsonObject()),
                        UnityResDBJson.Member("event", "metadata_done"),
                        UnityResDBJson.Member("guid", Guid));
                case UnityResDBCheckpointEventKind.EdgeObserved:
                    return UnityResDBJson.Object(
                        UnityResDBJson.Member("event", "edge_observed"),
                        UnityResDBJson.Member("relation_kind", Edge.RelationKind),
                        UnityResDBJson.Member("source_guid", Edge.SourceGuid),
                        UnityResDBJson.Member("target_guid", Edge.TargetGuid));
                case UnityResDBCheckpointEventKind.DependencyDone:
                    return UnityResDBJson.Object(
                        UnityResDBJson.Member("completed_source_count", CompletedCount),
                        UnityResDBJson.Member("event", "dependency_done"),
                        UnityResDBJson.Member("source_guid", Guid));
                case UnityResDBCheckpointEventKind.DependencyReset:
                    return UnityResDBJson.Object(
                        UnityResDBJson.Member("event", "dependency_reset"),
                        UnityResDBJson.Member("source_guid", Guid));
                case UnityResDBCheckpointEventKind.PhaseDone:
                    return UnityResDBJson.Object(
                        UnityResDBJson.Member("event", "phase_done"),
                        UnityResDBJson.Member("phase", PhaseToString(Phase)));
                default:
                    throw new InvalidOperationException("Unknown checkpoint event kind: " + Kind + ".");
            }
        }

        public static UnityResDBCheckpointRecord Parse(object value)
        {
            const string context = "checkpoint record";
            var root = UnityResDBJson.RequireObject(value, context);
            var eventName = UnityResDBJson.RequireString(root, "event", context);
            switch (eventName)
            {
                case "candidate_seen":
                    UnityResDBJson.RequireExactMembers(root, context, "event", "guid", "path");
                    return CandidateSeen(new UnityResDBCandidate(
                        UnityResDBJson.RequireString(root, "guid", context),
                        UnityResDBJson.RequireString(root, "path", context)));
                case "root_done":
                    UnityResDBJson.RequireExactMembers(root, context, "completed_root_count", "event");
                    return RootDone(UnityResDBBuildEpoch.RequireInt32(
                        root, "completed_root_count", context, minimum: 1));
                case "metadata_done":
                    UnityResDBJson.RequireExactMembers(root, context, "asset", "event", "guid");
                    var assetValue = UnityResDBJson.RequireMember(root, "asset", context);
                    return MetadataDone(
                        UnityResDBJson.RequireString(root, "guid", context),
                        assetValue == null ? null : ParseAsset(assetValue));
                case "edge_observed":
                    UnityResDBJson.RequireExactMembers(
                        root, context, "event", "relation_kind", "source_guid", "target_guid");
                    if (!string.Equals(
                        UnityResDBJson.RequireString(root, "relation_kind", context),
                        "asset_database_direct",
                        StringComparison.Ordinal))
                    {
                        throw new InvalidDataException("Checkpoint edge relation_kind is invalid.");
                    }

                    return EdgeObserved(new UnityResDBDependencyEdge(
                        UnityResDBJson.RequireString(root, "source_guid", context),
                        UnityResDBJson.RequireString(root, "target_guid", context)));
                case "dependency_done":
                    UnityResDBJson.RequireExactMembers(
                        root, context, "completed_source_count", "event", "source_guid");
                    return DependencyDone(
                        UnityResDBJson.RequireString(root, "source_guid", context),
                        UnityResDBBuildEpoch.RequireInt32(
                            root, "completed_source_count", context, minimum: 1));
                case "dependency_reset":
                    UnityResDBJson.RequireExactMembers(root, context, "event", "source_guid");
                    return DependencyReset(UnityResDBJson.RequireString(root, "source_guid", context));
                case "phase_done":
                    UnityResDBJson.RequireExactMembers(root, context, "event", "phase");
                    return PhaseDone(ParsePhase(UnityResDBJson.RequireString(root, "phase", context)));
                default:
                    throw new InvalidDataException("Unknown checkpoint event: " + eventName + ".");
            }
        }

        internal static string PhaseToString(UnityResDBSnapshotPhase phase)
        {
            switch (phase)
            {
                case UnityResDBSnapshotPhase.Enumerating: return "enumerating";
                case UnityResDBSnapshotPhase.Metadata: return "metadata";
                case UnityResDBSnapshotPhase.Dependencies: return "dependencies";
                case UnityResDBSnapshotPhase.Validating: return "validating";
                case UnityResDBSnapshotPhase.Complete: return "complete";
                case UnityResDBSnapshotPhase.Failed: return "failed";
                default: throw new InvalidDataException("Unknown snapshot phase: " + phase + ".");
            }
        }

        internal static UnityResDBSnapshotPhase ParsePhase(string value)
        {
            switch (value)
            {
                case "enumerating": return UnityResDBSnapshotPhase.Enumerating;
                case "metadata": return UnityResDBSnapshotPhase.Metadata;
                case "dependencies": return UnityResDBSnapshotPhase.Dependencies;
                case "validating": return UnityResDBSnapshotPhase.Validating;
                case "complete": return UnityResDBSnapshotPhase.Complete;
                case "failed": return UnityResDBSnapshotPhase.Failed;
                default: throw new InvalidDataException("Unknown checkpoint phase: " + value + ".");
            }
        }

        private static UnityResDBAssetRecord ParseAsset(object value)
        {
            const string context = "checkpoint record.asset";
            var root = UnityResDBJson.RequireObject(value, context);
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
            if (!string.Equals(
                UnityResDBJson.RequireString(root, "record_type", context),
                "asset",
                StringComparison.Ordinal) ||
                !string.Equals(
                    UnityResDBJson.RequireString(root, "state", context),
                    "present",
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException("Checkpoint asset record type or state is invalid.");
            }

            return new UnityResDBAssetRecord(
                UnityResDBJson.RequireString(root, "guid", context),
                UnityResDBJson.RequireString(root, "path", context),
                UnityResDBJson.RequireString(root, "normalized_path", context),
                UnityResDBJson.RequireString(root, "name", context),
                UnityResDBJson.RequireString(root, "extension", context),
                UnityResDBJson.RequireString(root, "main_type", context),
                UnityResDBJson.RequireString(root, "importer_type", context),
                UnityResDBJson.RequireStringArray(root, "labels", context));
        }
    }

    internal sealed class UnityResDBSnapshotProgressBuffer : IUnityResDBSnapshotProgressSink
    {
        private readonly List<UnityResDBCheckpointRecord> records =
            new List<UnityResDBCheckpointRecord>();

        public int Count => records.Count;

        public bool HasPhaseChange => records.Any(record =>
            record.Kind == UnityResDBCheckpointEventKind.PhaseDone);

        public string LastError { get; private set; }

        public int Mark()
        {
            return records.Count;
        }

        public void Rollback(int mark)
        {
            if (mark < 0 || mark > records.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(mark));
            }

            if (mark < records.Count)
            {
                records.RemoveRange(mark, records.Count - mark);
            }
        }

        public IReadOnlyList<UnityResDBCheckpointRecord> Snapshot()
        {
            return records.ToArray();
        }

        public void RemovePrefix(int count)
        {
            if (count < 0 || count > records.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            records.RemoveRange(0, count);
        }

        public void CandidateObserved(UnityResDBCandidate candidate)
        {
            Capture(() => records.Add(UnityResDBCheckpointRecord.CandidateSeen(candidate)));
        }

        public void RootCompleted(int completedRootCount)
        {
            Capture(() => records.Add(UnityResDBCheckpointRecord.RootDone(completedRootCount)));
        }

        public void AssetCandidateCompleted(string guid, UnityResDBAssetRecord record)
        {
            Capture(() => records.Add(UnityResDBCheckpointRecord.MetadataDone(guid, record)));
        }

        public void EdgeObserved(UnityResDBDependencyEdge edge)
        {
            Capture(() => records.Add(UnityResDBCheckpointRecord.EdgeObserved(edge)));
        }

        public void DependencySourceCompleted(string sourceGuid, int completedSourceCount)
        {
            Capture(() => records.Add(UnityResDBCheckpointRecord.DependencyDone(
                sourceGuid,
                completedSourceCount)));
        }

        public void PhaseChanged(UnityResDBSnapshotPhase phase)
        {
            Capture(() => records.Add(UnityResDBCheckpointRecord.PhaseDone(phase)));
        }

        private void Capture(Action action)
        {
            if (LastError != null)
            {
                return;
            }

            try
            {
                action();
            }
            catch (Exception exception)
            {
                LastError = exception.ToString();
            }
        }
    }

    internal sealed class UnityResDBCheckpointReplayState
    {
        private string lastCompletedCandidateGuid;

        public UnityResDBCheckpointReplayState()
        {
            Phase = UnityResDBSnapshotPhase.Enumerating;
            CandidatesByGuid = new SortedDictionary<string, UnityResDBCandidate>(StringComparer.Ordinal);
            CompletedCandidateGuids = new HashSet<string>(StringComparer.Ordinal);
            Assets = new List<UnityResDBAssetRecord>();
            AssetsByGuid = new Dictionary<string, UnityResDBAssetRecord>(StringComparer.Ordinal);
            Edges = new List<UnityResDBDependencyEdge>();
            PendingEdges = new List<UnityResDBDependencyEdge>();
        }

        private UnityResDBCheckpointReplayState(UnityResDBCheckpointReplayState source)
        {
            Phase = source.Phase;
            CompletedRootCount = source.CompletedRootCount;
            CandidatesByGuid = new SortedDictionary<string, UnityResDBCandidate>(
                source.CandidatesByGuid,
                StringComparer.Ordinal);
            CompletedCandidateGuids = new HashSet<string>(
                source.CompletedCandidateGuids,
                StringComparer.Ordinal);
            Assets = new List<UnityResDBAssetRecord>(source.Assets);
            AssetsByGuid = new Dictionary<string, UnityResDBAssetRecord>(
                source.AssetsByGuid,
                StringComparer.Ordinal);
            CompletedDependencySourceCount = source.CompletedDependencySourceCount;
            Edges = new List<UnityResDBDependencyEdge>(source.Edges);
            PendingDependencySourceGuid = source.PendingDependencySourceGuid;
            PendingEdges = new List<UnityResDBDependencyEdge>(source.PendingEdges);
            lastCompletedCandidateGuid = source.lastCompletedCandidateGuid;
        }

        public UnityResDBSnapshotPhase Phase { get; private set; }

        public int CompletedRootCount { get; private set; }

        public SortedDictionary<string, UnityResDBCandidate> CandidatesByGuid { get; }

        public HashSet<string> CompletedCandidateGuids { get; }

        public List<UnityResDBAssetRecord> Assets { get; }

        public Dictionary<string, UnityResDBAssetRecord> AssetsByGuid { get; }

        public int CompletedDependencySourceCount { get; private set; }

        public List<UnityResDBDependencyEdge> Edges { get; }

        public string PendingDependencySourceGuid { get; private set; }

        public List<UnityResDBDependencyEdge> PendingEdges { get; }

        public UnityResDBCheckpointReplayState Clone()
        {
            return new UnityResDBCheckpointReplayState(this);
        }

        public void ApplyTransaction(
            IReadOnlyList<UnityResDBCheckpointRecord> records,
            UnityResDBSettings settings,
            Action validateAndCommit)
        {
            if (records == null)
            {
                throw new ArgumentNullException(nameof(records));
            }

            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (validateAndCommit == null)
            {
                throw new ArgumentNullException(nameof(validateAndCommit));
            }

            var originalPhase = Phase;
            var originalCompletedRootCount = CompletedRootCount;
            var originalCompletedDependencySourceCount = CompletedDependencySourceCount;
            var originalAssetCount = Assets.Count;
            var originalEdgeCount = Edges.Count;
            var originalPendingSource = PendingDependencySourceGuid;
            var originalPendingEdges = new List<UnityResDBDependencyEdge>(PendingEdges);
            var originalLastCompletedCandidateGuid = lastCompletedCandidateGuid;
            var appliedRecords = new List<UnityResDBCheckpointRecord>(records.Count);
            try
            {
                foreach (var record in records)
                {
                    Apply(record, settings);
                    appliedRecords.Add(record);
                }

                validateAndCommit();
            }
            catch
            {
                for (var index = appliedRecords.Count - 1; index >= 0; index--)
                {
                    var record = appliedRecords[index];
                    if (record.Kind == UnityResDBCheckpointEventKind.CandidateSeen)
                    {
                        CandidatesByGuid.Remove(record.Guid);
                    }
                    else if (record.Kind == UnityResDBCheckpointEventKind.MetadataDone)
                    {
                        CompletedCandidateGuids.Remove(record.Guid);
                    }
                }

                while (Assets.Count > originalAssetCount)
                {
                    var asset = Assets[Assets.Count - 1];
                    AssetsByGuid.Remove(asset.Guid);
                    Assets.RemoveAt(Assets.Count - 1);
                }

                if (Edges.Count > originalEdgeCount)
                {
                    Edges.RemoveRange(originalEdgeCount, Edges.Count - originalEdgeCount);
                }

                PendingEdges.Clear();
                PendingEdges.AddRange(originalPendingEdges);
                PendingDependencySourceGuid = originalPendingSource;
                Phase = originalPhase;
                CompletedRootCount = originalCompletedRootCount;
                CompletedDependencySourceCount = originalCompletedDependencySourceCount;
                lastCompletedCandidateGuid = originalLastCompletedCandidateGuid;
                throw;
            }
        }

        public void Apply(UnityResDBCheckpointRecord record, UnityResDBSettings settings)
        {
            switch (record.Kind)
            {
                case UnityResDBCheckpointEventKind.CandidateSeen:
                    ApplyCandidate(record, settings);
                    break;
                case UnityResDBCheckpointEventKind.RootDone:
                    ApplyRootDone(record, settings);
                    break;
                case UnityResDBCheckpointEventKind.MetadataDone:
                    ApplyMetadataDone(record);
                    break;
                case UnityResDBCheckpointEventKind.EdgeObserved:
                    ApplyEdge(record);
                    break;
                case UnityResDBCheckpointEventKind.DependencyDone:
                    ApplyDependencyDone(record);
                    break;
                case UnityResDBCheckpointEventKind.DependencyReset:
                    ApplyDependencyReset(record);
                    break;
                case UnityResDBCheckpointEventKind.PhaseDone:
                    ApplyPhase(record, settings);
                    break;
                default:
                    throw new InvalidDataException("Unsupported checkpoint event kind.");
            }
        }

        public UnityResDBSnapshotResumeState CreateResumeState()
        {
            return new UnityResDBSnapshotResumeState(
                Phase,
                CompletedRootCount,
                CandidatesByGuid,
                CompletedCandidateGuids,
                Assets,
                CompletedDependencySourceCount,
                Edges);
        }

        public IDictionary<string, object> CreateSummaryObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("asset_count", Assets.Count),
                UnityResDBJson.Member("candidate_count", CandidatesByGuid.Count),
                UnityResDBJson.Member("completed_candidate_count", CompletedCandidateGuids.Count),
                UnityResDBJson.Member("completed_dependency_source_count", CompletedDependencySourceCount),
                UnityResDBJson.Member("completed_root_count", CompletedRootCount),
                UnityResDBJson.Member("edge_count", Edges.Count),
                UnityResDBJson.Member("pending_edge_count", PendingEdges.Count),
                UnityResDBJson.Member("phase", UnityResDBCheckpointRecord.PhaseToString(Phase)));
        }

        public void ValidateSummary(object value)
        {
            const string context = "checkpoint.state";
            var root = UnityResDBJson.RequireObject(value, context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "asset_count",
                "candidate_count",
                "completed_candidate_count",
                "completed_dependency_source_count",
                "completed_root_count",
                "edge_count",
                "pending_edge_count",
                "phase");
            RequireEqual(root, "asset_count", Assets.Count, context);
            RequireEqual(root, "candidate_count", CandidatesByGuid.Count, context);
            RequireEqual(root, "completed_candidate_count", CompletedCandidateGuids.Count, context);
            RequireEqual(
                root,
                "completed_dependency_source_count",
                CompletedDependencySourceCount,
                context);
            RequireEqual(root, "completed_root_count", CompletedRootCount, context);
            RequireEqual(root, "edge_count", Edges.Count, context);
            RequireEqual(root, "pending_edge_count", PendingEdges.Count, context);
            if (UnityResDBCheckpointRecord.ParsePhase(
                UnityResDBJson.RequireString(root, "phase", context)) != Phase)
            {
                throw new InvalidDataException("Checkpoint state phase does not match replayed records.");
            }
        }

        private void ApplyCandidate(UnityResDBCheckpointRecord record, UnityResDBSettings settings)
        {
            RequirePhase(UnityResDBSnapshotPhase.Enumerating, record.Kind);
            if (!UnityResDBSettings.IsUnityGuid(record.Guid) ||
                string.IsNullOrEmpty(record.Path) ||
                !settings.ContainsPath(record.Path) ||
                CandidatesByGuid.ContainsKey(record.Guid))
            {
                throw new InvalidDataException("candidate_seen is invalid or duplicated.");
            }

            CandidatesByGuid.Add(record.Guid, new UnityResDBCandidate(record.Guid, record.Path));
        }

        private void ApplyRootDone(UnityResDBCheckpointRecord record, UnityResDBSettings settings)
        {
            RequirePhase(UnityResDBSnapshotPhase.Enumerating, record.Kind);
            if (record.CompletedCount != CompletedRootCount + 1 ||
                record.CompletedCount > settings.Roots.Count)
            {
                throw new InvalidDataException("root_done high-water is invalid.");
            }

            CompletedRootCount = record.CompletedCount;
        }

        private void ApplyMetadataDone(UnityResDBCheckpointRecord record)
        {
            RequirePhase(UnityResDBSnapshotPhase.Metadata, record.Kind);
            if (!CandidatesByGuid.TryGetValue(record.Guid, out var candidate) ||
                CompletedCandidateGuids.Contains(record.Guid) ||
                (lastCompletedCandidateGuid != null &&
                    string.CompareOrdinal(lastCompletedCandidateGuid, record.Guid) >= 0))
            {
                throw new InvalidDataException("metadata_done is invalid, duplicated, or unordered.");
            }

            if (record.Asset != null)
            {
                if (!string.Equals(record.Asset.Guid, record.Guid, StringComparison.Ordinal) ||
                    !string.Equals(record.Asset.Path, candidate.Path, StringComparison.Ordinal) ||
                    AssetsByGuid.ContainsKey(record.Asset.Guid))
                {
                    throw new InvalidDataException("metadata_done asset does not match its candidate.");
                }

                AssetsByGuid.Add(record.Asset.Guid, record.Asset);
                Assets.Add(record.Asset);
            }

            CompletedCandidateGuids.Add(record.Guid);
            lastCompletedCandidateGuid = record.Guid;
        }

        private void ApplyEdge(UnityResDBCheckpointRecord record)
        {
            RequirePhase(UnityResDBSnapshotPhase.Dependencies, record.Kind);
            var expectedSource = GetExpectedDependencySource();
            var edge = record.Edge;
            if (edge == null ||
                !string.Equals(edge.SourceGuid, expectedSource, StringComparison.Ordinal) ||
                !AssetsByGuid.ContainsKey(edge.TargetGuid) ||
                string.Equals(edge.SourceGuid, edge.TargetGuid, StringComparison.Ordinal) ||
                (PendingEdges.Count > 0 && CompareEdges(PendingEdges[PendingEdges.Count - 1], edge) >= 0))
            {
                throw new InvalidDataException("edge_observed is invalid, duplicated, or unordered.");
            }

            if (PendingDependencySourceGuid == null)
            {
                PendingDependencySourceGuid = expectedSource;
            }

            PendingEdges.Add(edge);
        }

        private void ApplyDependencyDone(UnityResDBCheckpointRecord record)
        {
            RequirePhase(UnityResDBSnapshotPhase.Dependencies, record.Kind);
            var expectedSource = GetExpectedDependencySource();
            if (!string.Equals(record.Guid, expectedSource, StringComparison.Ordinal) ||
                record.CompletedCount != CompletedDependencySourceCount + 1 ||
                (PendingDependencySourceGuid != null &&
                    !string.Equals(PendingDependencySourceGuid, expectedSource, StringComparison.Ordinal)))
            {
                throw new InvalidDataException("dependency_done high-water is invalid.");
            }

            Edges.AddRange(PendingEdges);
            PendingEdges.Clear();
            PendingDependencySourceGuid = null;
            CompletedDependencySourceCount = record.CompletedCount;
        }

        private void ApplyDependencyReset(UnityResDBCheckpointRecord record)
        {
            RequirePhase(UnityResDBSnapshotPhase.Dependencies, record.Kind);
            if (PendingEdges.Count == 0 ||
                !string.Equals(record.Guid, PendingDependencySourceGuid, StringComparison.Ordinal) ||
                !string.Equals(record.Guid, GetExpectedDependencySource(), StringComparison.Ordinal))
            {
                throw new InvalidDataException("dependency_reset does not match pending edge progress.");
            }

            PendingEdges.Clear();
            PendingDependencySourceGuid = null;
        }

        private void ApplyPhase(UnityResDBCheckpointRecord record, UnityResDBSettings settings)
        {
            switch (record.Phase)
            {
                case UnityResDBSnapshotPhase.Metadata:
                    if (Phase != UnityResDBSnapshotPhase.Enumerating ||
                        CompletedRootCount != settings.Roots.Count)
                    {
                        throw new InvalidDataException("Metadata phase began before enumeration completed.");
                    }

                    break;
                case UnityResDBSnapshotPhase.Dependencies:
                    if (Phase != UnityResDBSnapshotPhase.Metadata ||
                        CompletedCandidateGuids.Count != CandidatesByGuid.Count)
                    {
                        throw new InvalidDataException("Dependencies phase began before metadata completed.");
                    }

                    break;
                case UnityResDBSnapshotPhase.Validating:
                    if (Phase != UnityResDBSnapshotPhase.Dependencies ||
                        CompletedDependencySourceCount != Assets.Count ||
                        PendingEdges.Count != 0)
                    {
                        throw new InvalidDataException("Validating phase began before dependencies completed.");
                    }

                    break;
                case UnityResDBSnapshotPhase.Complete:
                    if (Phase != UnityResDBSnapshotPhase.Validating)
                    {
                        throw new InvalidDataException("Complete phase began before validation.");
                    }

                    break;
                default:
                    throw new InvalidDataException("Checkpoint cannot transition to " + record.Phase + ".");
            }

            Phase = record.Phase;
        }

        private string GetExpectedDependencySource()
        {
            if (CompletedDependencySourceCount < 0 ||
                CompletedDependencySourceCount >= Assets.Count)
            {
                throw new InvalidDataException("Dependency progress exceeds the asset list.");
            }

            return Assets[CompletedDependencySourceCount].Guid;
        }

        private void RequirePhase(
            UnityResDBSnapshotPhase expected,
            UnityResDBCheckpointEventKind eventKind)
        {
            if (Phase != expected)
            {
                throw new InvalidDataException(
                    eventKind + " is not valid during checkpoint phase " + Phase + ".");
            }
        }

        private static int CompareEdges(UnityResDBDependencyEdge left, UnityResDBDependencyEdge right)
        {
            var source = string.CompareOrdinal(left.SourceGuid, right.SourceGuid);
            return source != 0
                ? source
                : string.CompareOrdinal(left.TargetGuid, right.TargetGuid);
        }

        private static void RequireEqual(
            IDictionary<string, object> value,
            string name,
            int expected,
            string context)
        {
            if (UnityResDBBuildEpoch.RequireInt32(value, name, context) != expected)
            {
                throw new InvalidDataException(
                    context + "." + name + " does not match replayed records.");
            }
        }
    }
}
