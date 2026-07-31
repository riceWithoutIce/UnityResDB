using System;
using System.Collections.Generic;
using System.IO;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBStagedSnapshot
    {
        public UnityResDBStagedSnapshot(
            UnityResDBSettings settings,
            string generation,
            string stagingRoot,
            string assetsPath,
            string edgesPath,
            UnityResDBPayloadDescriptor assets,
            UnityResDBPayloadDescriptor edges)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Generation = UnityResDBProtocol.RequireUuidV4(generation, nameof(generation));
            var resDbRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(settings.ProjectRoot);
            StagingRoot = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                stagingRoot,
                "producer staging generation");
            AssetsPath = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                assetsPath,
                "staged assets payload");
            EdgesPath = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                edgesPath,
                "staged edges payload");
            Assets = assets ?? throw new ArgumentNullException(nameof(assets));
            DependencyEdges = edges ?? throw new ArgumentNullException(nameof(edges));
            if (!string.Equals(
                    Assets.FileName,
                    UnityResDBPayloadDescriptor.AssetsFileName,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    DependencyEdges.FileName,
                    UnityResDBPayloadDescriptor.EdgesFileName,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException("Staged payload descriptors use unexpected file names.");
            }
        }

        public UnityResDBSettings Settings { get; }

        public string Generation { get; }

        public string StagingRoot { get; }

        public string AssetsPath { get; }

        public string EdgesPath { get; }

        public UnityResDBPayloadDescriptor Assets { get; }

        public UnityResDBPayloadDescriptor DependencyEdges { get; }
    }

    internal static class UnityResDBStagedBuildPhases
    {
        public const string Enumerating = "enumerating";
        public const string CandidatesReady = "candidates_ready";
        public const string Metadata = "metadata";
        public const string AssetsReady = "assets_ready";
        public const string Dependencies = "dependencies";
        public const string Complete = "complete";

        public static string Validate(string value)
        {
            if (value != Enumerating && value != CandidatesReady && value != Metadata &&
                value != AssetsReady && value != Dependencies && value != Complete)
            {
                throw new InvalidDataException("Unsupported staged build phase: " + value + ".");
            }

            return value;
        }
    }

    internal sealed class UnityResDBStagedBuildState
    {
        public const int SchemaVersion = 1;

        public UnityResDBStagedBuildState(
            string projectId,
            string instanceId,
            string settingsHash,
            string generation,
            string phase,
            int completedRootCount,
            int candidateRunCount,
            int assetSegmentCount,
            int edgeSegmentCount,
            string lastMetadataGuid,
            string lastDependencySourceGuid,
            long assetCount,
            long resourceCount,
            long edgeCount)
        {
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            SettingsHash = UnityResDBProtocol.RequireSha256(settingsHash, nameof(settingsHash));
            Generation = UnityResDBProtocol.RequireUuidV4(generation, nameof(generation));
            Phase = UnityResDBStagedBuildPhases.Validate(phase);
            CompletedRootCount = RequireNonNegative(completedRootCount, nameof(completedRootCount));
            CandidateRunCount = RequireNonNegative(candidateRunCount, nameof(candidateRunCount));
            AssetSegmentCount = RequireNonNegative(assetSegmentCount, nameof(assetSegmentCount));
            EdgeSegmentCount = RequireNonNegative(edgeSegmentCount, nameof(edgeSegmentCount));
            LastMetadataGuid = RequireOptionalGuid(lastMetadataGuid, nameof(lastMetadataGuid));
            LastDependencySourceGuid = RequireOptionalGuid(
                lastDependencySourceGuid,
                nameof(lastDependencySourceGuid));
            AssetCount = RequireNonNegative(assetCount, nameof(assetCount));
            ResourceCount = RequireNonNegative(resourceCount, nameof(resourceCount));
            EdgeCount = RequireNonNegative(edgeCount, nameof(edgeCount));
            if (ResourceCount > AssetCount)
            {
                throw new InvalidDataException("Staged resource count exceeds asset count.");
            }
        }

        public string ProjectId { get; }

        public string InstanceId { get; }

        public string SettingsHash { get; }

        public string Generation { get; }

        public string Phase { get; }

        public int CompletedRootCount { get; }

        public int CandidateRunCount { get; }

        public int AssetSegmentCount { get; }

        public int EdgeSegmentCount { get; }

        public string LastMetadataGuid { get; }

        public string LastDependencySourceGuid { get; }

        public long AssetCount { get; }

        public long ResourceCount { get; }

        public long EdgeCount { get; }

        public static UnityResDBStagedBuildState Create(
            UnityResDBSettings settings,
            string generation)
        {
            return new UnityResDBStagedBuildState(
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                generation,
                UnityResDBStagedBuildPhases.Enumerating,
                0,
                0,
                0,
                0,
                null,
                null,
                0,
                0,
                0);
        }

        public UnityResDBStagedBuildState With(
            string phase = null,
            int? completedRootCount = null,
            int? candidateRunCount = null,
            int? assetSegmentCount = null,
            int? edgeSegmentCount = null,
            string lastMetadataGuid = null,
            bool replaceLastMetadataGuid = false,
            string lastDependencySourceGuid = null,
            bool replaceLastDependencySourceGuid = false,
            long? assetCount = null,
            long? resourceCount = null,
            long? edgeCount = null)
        {
            return new UnityResDBStagedBuildState(
                ProjectId,
                InstanceId,
                SettingsHash,
                Generation,
                phase ?? Phase,
                completedRootCount ?? CompletedRootCount,
                candidateRunCount ?? CandidateRunCount,
                assetSegmentCount ?? AssetSegmentCount,
                edgeSegmentCount ?? EdgeSegmentCount,
                replaceLastMetadataGuid ? lastMetadataGuid : LastMetadataGuid,
                replaceLastDependencySourceGuid
                    ? lastDependencySourceGuid
                    : LastDependencySourceGuid,
                assetCount ?? AssetCount,
                resourceCount ?? ResourceCount,
                edgeCount ?? EdgeCount);
        }

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("asset_count", AssetCount),
                UnityResDBJson.Member("asset_segment_count", AssetSegmentCount),
                UnityResDBJson.Member("candidate_run_count", CandidateRunCount),
                UnityResDBJson.Member("completed_root_count", CompletedRootCount),
                UnityResDBJson.Member("edge_count", EdgeCount),
                UnityResDBJson.Member("edge_segment_count", EdgeSegmentCount),
                UnityResDBJson.Member("generation", Generation),
                UnityResDBJson.Member("instance_id", InstanceId),
                UnityResDBJson.Member("last_dependency_source_guid", LastDependencySourceGuid),
                UnityResDBJson.Member("last_metadata_guid", LastMetadataGuid),
                UnityResDBJson.Member("phase", Phase),
                UnityResDBJson.Member("project_id", ProjectId),
                UnityResDBJson.Member("resource_count", ResourceCount),
                UnityResDBJson.Member("settings_hash", SettingsHash),
                UnityResDBJson.Member("staging_schema_version", SchemaVersion));
        }

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(ToJsonObject(), appendLf: true);
        }

        public static UnityResDBStagedBuildState Parse(byte[] bytes)
        {
            var root = UnityResDBProtocol.ParseCanonicalObject(bytes, "staged_build_state");
            UnityResDBJson.RequireExactMembers(
                root,
                "staged_build_state",
                "asset_count",
                "asset_segment_count",
                "candidate_run_count",
                "completed_root_count",
                "edge_count",
                "edge_segment_count",
                "generation",
                "instance_id",
                "last_dependency_source_guid",
                "last_metadata_guid",
                "phase",
                "project_id",
                "resource_count",
                "settings_hash",
                "staging_schema_version");
            UnityResDBProtocol.RequireConstant(
                root,
                "staging_schema_version",
                SchemaVersion,
                "staged_build_state");
            return new UnityResDBStagedBuildState(
                UnityResDBJson.RequireString(root, "project_id", "staged_build_state"),
                UnityResDBJson.RequireString(root, "instance_id", "staged_build_state"),
                UnityResDBJson.RequireString(root, "settings_hash", "staged_build_state"),
                UnityResDBJson.RequireString(root, "generation", "staged_build_state"),
                UnityResDBJson.RequireString(root, "phase", "staged_build_state"),
                RequireInt32(root, "completed_root_count"),
                RequireInt32(root, "candidate_run_count"),
                RequireInt32(root, "asset_segment_count"),
                RequireInt32(root, "edge_segment_count"),
                RequireOptionalString(root, "last_metadata_guid"),
                RequireOptionalString(root, "last_dependency_source_guid"),
                UnityResDBJson.RequireInteger(root, "asset_count", "staged_build_state"),
                UnityResDBJson.RequireInteger(root, "resource_count", "staged_build_state"),
                UnityResDBJson.RequireInteger(root, "edge_count", "staged_build_state"));
        }

        public void ValidateFor(UnityResDBSettings settings, string generation)
        {
            if (!string.Equals(ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(InstanceId, settings.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(SettingsHash, settings.SettingsHash, StringComparison.Ordinal) ||
                !string.Equals(Generation, generation, StringComparison.Ordinal) ||
                CompletedRootCount > settings.Roots.Count)
            {
                throw new InvalidDataException("Staged build state identity or coverage is incompatible.");
            }
        }

        private static int RequireInt32(IDictionary<string, object> root, string member)
        {
            var value = UnityResDBJson.RequireInteger(root, member, "staged_build_state");
            if (value < 0 || value > int.MaxValue)
            {
                throw new InvalidDataException("staged_build_state." + member + " is invalid.");
            }

            return (int)value;
        }

        private static string RequireOptionalString(
            IDictionary<string, object> root,
            string member)
        {
            var value = UnityResDBJson.RequireMember(root, member, "staged_build_state");
            if (value == null)
            {
                return null;
            }

            if (!(value is string result))
            {
                throw new InvalidDataException("staged_build_state." + member + " must be string or null.");
            }

            return result;
        }

        private static int RequireNonNegative(int value, string name)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(name);
            }

            return value;
        }

        private static long RequireNonNegative(long value, string name)
        {
            if (value < 0 || value > UnityResDBProtocol.MaxSafeInteger)
            {
                throw new ArgumentOutOfRangeException(name);
            }

            return value;
        }

        private static string RequireOptionalGuid(string value, string name)
        {
            if (value != null && !UnityResDBSettings.IsUnityGuid(value))
            {
                throw new ArgumentException("Optional staged GUID is invalid.", name);
            }

            return value;
        }
    }

    internal sealed class UnityResDBStagedBuildStateStore
    {
        private readonly string projectRoot;
        private readonly string resDbRoot;

        public UnityResDBStagedBuildStateStore(
            UnityResDBSettings settings,
            string generation,
            string resDbRootOverride = null)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Generation = UnityResDBProtocol.RequireUuidV4(generation, nameof(generation));
            projectRoot = settings.ProjectRoot;
            var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(projectRoot);
            resDbRoot = resDbRootOverride == null
                ? defaultRoot
                : UnityResDBAtomicFile.RequireUnderOrEqual(
                    defaultRoot,
                    resDbRootOverride,
                    "ResDB test override");
            StagingRoot = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(resDbRoot, "staging", "producer", Generation),
                "producer staging generation");
            StatePath = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(StagingRoot, "build-state.json"),
                "producer staging state");
        }

        public UnityResDBSettings Settings { get; }

        public string Generation { get; }

        public string ResDbRoot => resDbRoot;

        public string StagingRoot { get; }

        public string StatePath { get; }

        public UnityResDBStagedBuildState LoadOrCreate()
        {
            RequireSafe();
            if (File.Exists(StatePath))
            {
                var state = UnityResDBStagedBuildState.Parse(File.ReadAllBytes(StatePath));
                state.ValidateFor(Settings, Generation);
                return state;
            }

            Directory.CreateDirectory(StagingRoot);
            RequireSafe();
            var initial = UnityResDBStagedBuildState.Create(Settings, Generation);
            UnityResDBAtomicFile.WriteNew(resDbRoot, StatePath, initial.ToCanonicalBytes());
            return initial;
        }

        public void Save(UnityResDBStagedBuildState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            state.ValidateFor(Settings, Generation);
            RequireSafe();
            if (!File.Exists(StatePath))
            {
                throw new FileNotFoundException("Producer staging state disappeared.", StatePath);
            }

            UnityResDBAtomicFile.Replace(resDbRoot, StatePath, state.ToCanonicalBytes());
        }

        private void RequireSafe()
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                StagingRoot,
                projectRoot,
                "producer staging generation");
        }
    }
}
