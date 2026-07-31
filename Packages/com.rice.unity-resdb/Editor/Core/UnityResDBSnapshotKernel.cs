using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal interface IUnityResDBAssetDatabase
    {
        string[] FindAssets(string root);

        string GuidToAssetPath(string guid);

        bool IsValidFolder(string path);

        Type GetMainAssetTypeAtPath(string path);

        Type GetImporterType(string path);

        string AssetPathToGuid(string path);

        UnityEngine.Object LoadMainAssetAtPath(string path);

        string[] GetLabels(UnityEngine.Object asset);

        string[] GetDependencies(string path);
    }

    internal sealed class UnityResDBAssetDatabase : IUnityResDBAssetDatabase
    {
        public string[] FindAssets(string root)
        {
            return AssetDatabase.FindAssets(string.Empty, new[] { root });
        }

        public string GuidToAssetPath(string guid)
        {
            return AssetDatabase.GUIDToAssetPath(guid);
        }

        public bool IsValidFolder(string path)
        {
            return AssetDatabase.IsValidFolder(path);
        }

        public Type GetMainAssetTypeAtPath(string path)
        {
            return AssetDatabase.GetMainAssetTypeAtPath(path);
        }

        public Type GetImporterType(string path)
        {
            return AssetDatabase.GetImporterType(path);
        }

        public string AssetPathToGuid(string path)
        {
            return AssetDatabase.AssetPathToGUID(path);
        }

        public UnityEngine.Object LoadMainAssetAtPath(string path)
        {
            return AssetDatabase.LoadMainAssetAtPath(path);
        }

        public string[] GetLabels(UnityEngine.Object asset)
        {
            return AssetDatabase.GetLabels(asset);
        }

        public string[] GetDependencies(string path)
        {
            return AssetDatabase.GetDependencies(path, false);
        }
    }

    internal interface IUnityResDBSnapshotProgressSink
    {
        void CandidateObserved(UnityResDBCandidate candidate);

        void RootCompleted(int completedRootCount);

        void AssetCandidateCompleted(string guid, UnityResDBAssetRecord record);

        void EdgeObserved(UnityResDBDependencyEdge edge);

        void DependencySourceCompleted(string sourceGuid, int completedSourceCount);

        void PhaseChanged(UnityResDBSnapshotPhase phase);
    }

    internal sealed class UnityResDBNullProgressSink : IUnityResDBSnapshotProgressSink
    {
        public static readonly UnityResDBNullProgressSink Instance = new UnityResDBNullProgressSink();

        private UnityResDBNullProgressSink()
        {
        }

        public void CandidateObserved(UnityResDBCandidate candidate)
        {
        }

        public void RootCompleted(int completedRootCount)
        {
        }

        public void AssetCandidateCompleted(string guid, UnityResDBAssetRecord record)
        {
        }

        public void EdgeObserved(UnityResDBDependencyEdge edge)
        {
        }

        public void DependencySourceCompleted(string sourceGuid, int completedSourceCount)
        {
        }

        public void PhaseChanged(UnityResDBSnapshotPhase phase)
        {
        }
    }

    internal sealed class UnityResDBCandidate
    {
        public UnityResDBCandidate(string guid, string path)
        {
            Guid = guid;
            Path = path;
        }

        public string Guid { get; }

        public string Path { get; }

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("guid", Guid),
                UnityResDBJson.Member("path", Path));
        }

        public static UnityResDBCandidate Parse(byte[] bytes)
        {
            var root = UnityResDBProtocol.ParseCanonicalObject(bytes, "staged_candidate");
            UnityResDBJson.RequireExactMembers(root, "staged_candidate", "guid", "path");
            var guid = UnityResDBJson.RequireString(root, "guid", "staged_candidate");
            var path = UnityResDBJson.RequireString(root, "path", "staged_candidate");
            if (!UnityResDBSettings.IsUnityGuid(guid))
            {
                throw new InvalidDataException("staged_candidate.guid is invalid.");
            }

            UnityResDBProtocol.RequireAssetPath(path, "staged_candidate.path");
            return new UnityResDBCandidate(guid, path);
        }
    }

    internal sealed class UnityResDBSnapshotResumeState
    {
        public UnityResDBSnapshotResumeState(
            UnityResDBSnapshotPhase phase,
            int completedRootCount,
            SortedDictionary<string, UnityResDBCandidate> candidatesByGuid,
            HashSet<string> completedCandidateGuids,
            List<UnityResDBAssetRecord> assets,
            int completedDependencySourceCount,
            List<UnityResDBDependencyEdge> edges)
        {
            Phase = phase;
            CompletedRootCount = completedRootCount;
            CandidatesByGuid = candidatesByGuid ??
                new SortedDictionary<string, UnityResDBCandidate>(StringComparer.Ordinal);
            CompletedCandidateGuids = completedCandidateGuids ??
                new HashSet<string>(StringComparer.Ordinal);
            Assets = assets ?? new List<UnityResDBAssetRecord>();
            CompletedDependencySourceCount = completedDependencySourceCount;
            Edges = edges ?? new List<UnityResDBDependencyEdge>();
        }

        public UnityResDBSnapshotPhase Phase { get; }

        public int CompletedRootCount { get; }

        public SortedDictionary<string, UnityResDBCandidate> CandidatesByGuid { get; }

        public HashSet<string> CompletedCandidateGuids { get; }

        public List<UnityResDBAssetRecord> Assets { get; }

        public int CompletedDependencySourceCount { get; }

        public List<UnityResDBDependencyEdge> Edges { get; }
    }

    internal enum UnityResDBSnapshotPhase
    {
        Enumerating,
        Metadata,
        Dependencies,
        Validating,
        Complete,
        Failed
    }

    internal sealed class UnityResDBSnapshotKernel
    {
        private Dictionary<string, UnityResDBAssetRecord> assetsByGuid;
        private Dictionary<string, UnityResDBAssetRecord> assetsByPath;
        private List<UnityResDBAssetRecord> assets;
        private SortedDictionary<string, UnityResDBCandidate> candidatesByGuid;
        private HashSet<string> completedCandidateGuids;
        private readonly IUnityResDBAssetDatabase database;
        private List<UnityResDBDependencyEdge> edges;
        private readonly IUnityResDBSnapshotProgressSink progressSink;
        private readonly UnityResDBSettings settings;

        private IEnumerator<UnityResDBCandidate> candidateEnumerator;
        private UnityResDBCandidate currentCandidate;
        private UnityEngine.Object currentMainAsset;
        private Type currentImporterType;
        private string[] currentLabels;
        private Type currentMainType;
        private string currentPath;
        private MetadataStage metadataStage;
        private string[] dependencyPaths;
        private int dependencyPathIndex;
        private UnityResDBAssetRecord dependencySource;
        private IEnumerator<string> dependencyTargetEnumerator;
        private SortedSet<string> dependencyTargetGuids;
        private int dependencyIndex;
        private string[] rootGuids;
        private int rootGuidIndex;
        private int rootIndex;
        private int validationAssetIndex;
        private int validationEdgeIndex;
        private bool validationEdgesStarted;

        private enum MetadataStage
        {
            Begin,
            ResolvePath,
            CheckFolder,
            ReadMainType,
            ReadImporterType,
            ApplyCoverage,
            VerifyGuid,
            LoadMainAsset,
            ReadLabels,
            Commit
        }

        public UnityResDBSnapshotKernel(UnityResDBSettings settings)
            : this(
                settings,
                new UnityResDBAssetDatabase(),
                UnityResDBNullProgressSink.Instance,
                null)
        {
        }

        internal UnityResDBSnapshotKernel(
            UnityResDBSettings settings,
            IUnityResDBAssetDatabase database)
            : this(settings, database, UnityResDBNullProgressSink.Instance, null)
        {
        }

        internal UnityResDBSnapshotKernel(
            UnityResDBSettings settings,
            IUnityResDBAssetDatabase database,
            IUnityResDBSnapshotProgressSink progressSink,
            UnityResDBSnapshotResumeState resumeState)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.database = database ?? throw new ArgumentNullException(nameof(database));
            this.progressSink = progressSink ?? throw new ArgumentNullException(nameof(progressSink));
            if (resumeState == null)
            {
                assetsByGuid = new Dictionary<string, UnityResDBAssetRecord>(StringComparer.Ordinal);
                assetsByPath = new Dictionary<string, UnityResDBAssetRecord>(StringComparer.Ordinal);
                assets = new List<UnityResDBAssetRecord>();
                candidatesByGuid = new SortedDictionary<string, UnityResDBCandidate>(StringComparer.Ordinal);
                completedCandidateGuids = new HashSet<string>(StringComparer.Ordinal);
                edges = new List<UnityResDBDependencyEdge>();
                Phase = UnityResDBSnapshotPhase.Enumerating;
            }
            else
            {
                Restore(resumeState);
            }
        }

        public UnityResDBSnapshotPhase Phase { get; private set; }

        public bool IsPaused { get; private set; }

        public bool IsComplete => Phase == UnityResDBSnapshotPhase.Complete;

        public string LastError { get; private set; }

        public long ProcessedUnitCount { get; private set; }

        public void Pause()
        {
            IsPaused = true;
        }

        public void Resume()
        {
            IsPaused = false;
        }

        public bool Step(TimeSpan budget, int maxOperations = int.MaxValue)
        {
            if (budget < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(budget));
            }

            if (maxOperations <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxOperations));
            }

            if (IsPaused || Phase == UnityResDBSnapshotPhase.Complete ||
                Phase == UnityResDBSnapshotPhase.Failed)
            {
                return IsComplete;
            }

            var stopwatch = Stopwatch.StartNew();
            var operations = 0;
            try
            {
                do
                {
                    ProcessOneUnit();
                    ProcessedUnitCount++;
                    operations++;
                }
                while (Phase != UnityResDBSnapshotPhase.Complete &&
                    Phase != UnityResDBSnapshotPhase.Failed &&
                    operations < maxOperations &&
                    stopwatch.Elapsed < budget);
            }
            catch (Exception exception)
            {
                LastError = exception.ToString();
                Phase = UnityResDBSnapshotPhase.Failed;
            }

            return IsComplete;
        }

        public UnityResDBSnapshot GetResult()
        {
            if (Phase == UnityResDBSnapshotPhase.Failed)
            {
                throw new InvalidOperationException("Snapshot build failed: " + LastError);
            }

            if (!IsComplete)
            {
                throw new InvalidOperationException("Snapshot build has not completed.");
            }

            return new UnityResDBSnapshot(settings, assets, edges);
        }

        private void Restore(UnityResDBSnapshotResumeState state)
        {
            if (state.CompletedRootCount < 0 || state.CompletedRootCount > settings.Roots.Count)
            {
                throw new InvalidDataException("Checkpoint completed root count is invalid.");
            }

            candidatesByGuid = new SortedDictionary<string, UnityResDBCandidate>(StringComparer.Ordinal);
            foreach (var pair in state.CandidatesByGuid)
            {
                var candidate = pair.Value;
                if (candidate == null ||
                    !string.Equals(pair.Key, candidate.Guid, StringComparison.Ordinal) ||
                    !UnityResDBSettings.IsUnityGuid(candidate.Guid) ||
                    string.IsNullOrEmpty(candidate.Path) ||
                    !settings.ContainsPath(candidate.Path))
                {
                    throw new InvalidDataException("Checkpoint candidate is invalid.");
                }

                candidatesByGuid.Add(candidate.Guid, new UnityResDBCandidate(candidate.Guid, candidate.Path));
            }

            completedCandidateGuids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var guid in state.CompletedCandidateGuids)
            {
                if (!candidatesByGuid.ContainsKey(guid) || !completedCandidateGuids.Add(guid))
                {
                    throw new InvalidDataException("Checkpoint completed candidate is invalid.");
                }
            }

            assets = new List<UnityResDBAssetRecord>(state.Assets.Count);
            assetsByGuid = new Dictionary<string, UnityResDBAssetRecord>(StringComparer.Ordinal);
            assetsByPath = new Dictionary<string, UnityResDBAssetRecord>(StringComparer.Ordinal);
            foreach (var asset in state.Assets)
            {
                if (asset == null ||
                    !completedCandidateGuids.Contains(asset.Guid) ||
                    !candidatesByGuid.TryGetValue(asset.Guid, out var candidate) ||
                    !string.Equals(candidate.Path, asset.Path, StringComparison.Ordinal) ||
                    !assetsByGuid.TryAdd(asset.Guid, asset) ||
                    !assetsByPath.TryAdd(asset.Path, asset))
                {
                    throw new InvalidDataException("Checkpoint asset record is invalid or duplicated.");
                }

                assets.Add(asset);
            }

            edges = new List<UnityResDBDependencyEdge>(state.Edges);
            rootIndex = state.CompletedRootCount;
            dependencyIndex = state.CompletedDependencySourceCount;
            ValidateRestoredAssets();
            switch (state.Phase)
            {
                case UnityResDBSnapshotPhase.Enumerating:
                    RequireResumeProgress(
                        rootsMustBeComplete: false,
                        metadataMustBeComplete: false,
                        dependenciesMustBeComplete: false);
                    if (completedCandidateGuids.Count != 0 || assets.Count != 0 ||
                        state.CompletedDependencySourceCount != 0 || edges.Count != 0)
                    {
                        throw new InvalidDataException(
                            "Enumerating checkpoint contains progress from a later phase.");
                    }

                    Phase = UnityResDBSnapshotPhase.Enumerating;
                    break;
                case UnityResDBSnapshotPhase.Metadata:
                    RequireResumeProgress(
                        rootsMustBeComplete: true,
                        metadataMustBeComplete: false,
                        dependenciesMustBeComplete: false);
                    candidateEnumerator = candidatesByGuid.Values
                        .Where(candidate => !completedCandidateGuids.Contains(candidate.Guid))
                        .GetEnumerator();
                    Phase = UnityResDBSnapshotPhase.Metadata;
                    break;
                case UnityResDBSnapshotPhase.Dependencies:
                    RequireResumeProgress(
                        rootsMustBeComplete: true,
                        metadataMustBeComplete: true,
                        dependenciesMustBeComplete: false);
                    candidatesByGuid = null;
                    Phase = UnityResDBSnapshotPhase.Dependencies;
                    break;
                case UnityResDBSnapshotPhase.Validating:
                    RequireResumeProgress(
                        rootsMustBeComplete: true,
                        metadataMustBeComplete: true,
                        dependenciesMustBeComplete: true);
                    candidatesByGuid = null;
                    dependencyIndex = assets.Count;
                    Phase = UnityResDBSnapshotPhase.Validating;
                    break;
                case UnityResDBSnapshotPhase.Complete:
                    RequireResumeProgress(
                        rootsMustBeComplete: true,
                        metadataMustBeComplete: true,
                        dependenciesMustBeComplete: true);
                    candidatesByGuid = null;
                    dependencyIndex = assets.Count;
                    Phase = UnityResDBSnapshotPhase.Complete;
                    break;
                default:
                    throw new InvalidDataException(
                        "Checkpoint cannot resume kernel phase " + state.Phase + ".");
            }

            ValidateCommittedEdges(state.CompletedDependencySourceCount);
        }

        private void RequireResumeProgress(
            bool rootsMustBeComplete,
            bool metadataMustBeComplete,
            bool dependenciesMustBeComplete)
        {
            if (rootsMustBeComplete && rootIndex != settings.Roots.Count)
            {
                throw new InvalidDataException("Checkpoint phase requires every coverage root to be complete.");
            }

            if (metadataMustBeComplete && completedCandidateGuids.Count != candidatesByGuid.Count)
            {
                throw new InvalidDataException("Checkpoint phase requires metadata for every candidate.");
            }

            if (completedCandidateGuids.Count < assets.Count)
            {
                throw new InvalidDataException("Checkpoint has more assets than completed candidates.");
            }

            if (dependencyIndex < 0 || dependencyIndex > assets.Count)
            {
                throw new InvalidDataException("Checkpoint completed dependency source count is invalid.");
            }

            if (dependenciesMustBeComplete && dependencyIndex != assets.Count)
            {
                throw new InvalidDataException("Checkpoint phase requires every dependency source to be complete.");
            }
        }

        private void ValidateCommittedEdges(int completedDependencySourceCount)
        {
            var completedSources = new HashSet<string>(
                assets.Take(completedDependencySourceCount).Select(asset => asset.Guid),
                StringComparer.Ordinal);
            for (var index = 0; index < edges.Count; index++)
            {
                var edge = edges[index];
                if (edge == null ||
                    !completedSources.Contains(edge.SourceGuid) ||
                    !assetsByGuid.ContainsKey(edge.TargetGuid) ||
                    string.Equals(edge.SourceGuid, edge.TargetGuid, StringComparison.Ordinal) ||
                    (index > 0 && CompareEdges(edges[index - 1], edge) >= 0))
                {
                    throw new InvalidDataException("Checkpoint dependency edge is invalid or unordered.");
                }
            }
        }

        private void ValidateRestoredAssets()
        {
            for (var index = 0; index < assets.Count; index++)
            {
                var asset = assets[index];
                if ((index > 0 && string.CompareOrdinal(assets[index - 1].Guid, asset.Guid) >= 0) ||
                    !string.Equals(
                        asset.NormalizedPath,
                        asset.Path.Normalize(NormalizationForm.FormC).ToLowerInvariant(),
                        StringComparison.Ordinal) ||
                    !string.Equals(
                        asset.Extension,
                        Path.GetExtension(asset.Path).ToLowerInvariant(),
                        StringComparison.Ordinal))
                {
                    throw new InvalidDataException("Checkpoint asset graph is invalid or unordered.");
                }
            }
        }

        private void ProcessOneUnit()
        {
            switch (Phase)
            {
                case UnityResDBSnapshotPhase.Enumerating:
                    EnumerateOneRootOrFinalize();
                    break;
                case UnityResDBSnapshotPhase.Metadata:
                    ReadOneAssetOrAdvance();
                    break;
                case UnityResDBSnapshotPhase.Dependencies:
                    ReadOneDependencySetOrAdvance();
                    break;
                case UnityResDBSnapshotPhase.Validating:
                    ValidateOneRecordOrComplete();
                    break;
                default:
                    throw new InvalidOperationException("Snapshot phase cannot be stepped: " + Phase);
            }
        }

        private void EnumerateOneRootOrFinalize()
        {
            if (rootGuids != null && rootGuidIndex < rootGuids.Length)
            {
                var guid = rootGuids[rootGuidIndex++];
                if (guid == null)
                {
                    throw new InvalidDataException("AssetDatabase returned an invalid asset GUID.");
                }

                var normalizedGuid = guid.ToLowerInvariant();
                if (!UnityResDBSettings.IsUnityGuid(normalizedGuid))
                {
                    throw new InvalidDataException("AssetDatabase returned an invalid asset GUID.");
                }

                var path = NormalizePath(database.GuidToAssetPath(normalizedGuid));
                if (string.IsNullOrEmpty(path) || !settings.ContainsPath(path))
                {
                    return;
                }

                var candidate = new UnityResDBCandidate(normalizedGuid, path);
                if (candidatesByGuid.TryGetValue(normalizedGuid, out var previous))
                {
                    if (!string.Equals(previous.Path, path, StringComparison.Ordinal))
                    {
                        throw new InvalidDataException(
                            "AssetDatabase returned one GUID for multiple paths: " + normalizedGuid);
                    }

                    return;
                }

                candidatesByGuid.Add(normalizedGuid, candidate);
                progressSink.CandidateObserved(candidate);
                return;
            }

            if (rootGuids != null)
            {
                rootGuids = null;
                rootGuidIndex = 0;
                progressSink.RootCompleted(rootIndex);
                return;
            }

            if (rootIndex < settings.Roots.Count)
            {
                rootGuids = database.FindAssets(settings.Roots[rootIndex++]) ?? Array.Empty<string>();
                return;
            }

            candidateEnumerator = candidatesByGuid.Values.GetEnumerator();
            ChangePhase(UnityResDBSnapshotPhase.Metadata);
        }

        private void ReadOneAssetOrAdvance()
        {
            if (metadataStage == MetadataStage.Begin)
            {
                if (!candidateEnumerator.MoveNext())
                {
                    candidateEnumerator.Dispose();
                    candidateEnumerator = null;
                    candidatesByGuid = null;
                    ChangePhase(UnityResDBSnapshotPhase.Dependencies);
                    return;
                }

                currentCandidate = candidateEnumerator.Current;
                metadataStage = MetadataStage.ResolvePath;
                return;
            }

            if (metadataStage == MetadataStage.ResolvePath)
            {
                currentPath = NormalizePath(database.GuidToAssetPath(currentCandidate.Guid));
                if (string.IsNullOrEmpty(currentPath) || !settings.ContainsPath(currentPath))
                {
                    FinishCurrentCandidate(null);
                    return;
                }

                metadataStage = MetadataStage.CheckFolder;
                return;
            }

            if (metadataStage == MetadataStage.CheckFolder)
            {
                if (database.IsValidFolder(currentPath))
                {
                    FinishCurrentCandidate(null);
                    return;
                }

                metadataStage = MetadataStage.ReadMainType;
                return;
            }

            if (metadataStage == MetadataStage.ReadMainType)
            {
                currentMainType = database.GetMainAssetTypeAtPath(currentPath);
                if (currentMainType == null)
                {
                    FinishCurrentCandidate(null);
                    return;
                }

                metadataStage = MetadataStage.ReadImporterType;
                return;
            }

            if (metadataStage == MetadataStage.ReadImporterType)
            {
                currentImporterType = database.GetImporterType(currentPath);
                if (currentImporterType == null)
                {
                    throw new InvalidDataException(
                        "AssetDatabase returned no importer type for " + currentPath + ".");
                }

                metadataStage = MetadataStage.ApplyCoverage;
                return;
            }

            if (metadataStage == MetadataStage.ApplyCoverage)
            {
                var mainTypeId = UnityResDBSettings.GetTypeId(currentMainType);
                var importerTypeId = UnityResDBSettings.GetTypeId(currentImporterType);
                if (!settings.Includes(currentPath, mainTypeId, importerTypeId))
                {
                    FinishCurrentCandidate(null);
                    return;
                }

                metadataStage = MetadataStage.VerifyGuid;
                return;
            }

            if (metadataStage == MetadataStage.VerifyGuid)
            {
                var actualGuid = database.AssetPathToGuid(currentPath).ToLowerInvariant();
                if (!string.Equals(actualGuid, currentCandidate.Guid, StringComparison.Ordinal))
                {
                    throw new InvalidDataException(
                        "Asset identity changed while reading " + currentPath + ".");
                }

                metadataStage = MetadataStage.LoadMainAsset;
                return;
            }

            if (metadataStage == MetadataStage.LoadMainAsset)
            {
                currentMainAsset = database.LoadMainAssetAtPath(currentPath);
                if (currentMainAsset == null)
                {
                    throw new InvalidDataException(
                        "AssetDatabase returned no main asset for " + currentPath + ".");
                }

                metadataStage = MetadataStage.ReadLabels;
                return;
            }

            if (metadataStage == MetadataStage.ReadLabels)
            {
                currentLabels = database.GetLabels(currentMainAsset) ?? Array.Empty<string>();
                metadataStage = MetadataStage.Commit;
                return;
            }

            var labels = currentLabels
                .Select(label => label.Normalize(NormalizationForm.FormC))
                .OrderBy(label => label, StringComparer.Ordinal)
                .ToArray();
            if (labels.Any(string.IsNullOrEmpty) ||
                labels.Distinct(StringComparer.Ordinal).Count() != labels.Length)
            {
                throw new InvalidDataException(
                    "Asset labels are empty or duplicated for " + currentPath + ".");
            }

            var mainTypeIdForRecord = UnityResDBSettings.GetTypeId(currentMainType);
            var importerTypeIdForRecord = UnityResDBSettings.GetTypeId(currentImporterType);
            var record = new UnityResDBAssetRecord(
                currentCandidate.Guid,
                currentPath,
                currentPath.ToLowerInvariant(),
                currentMainAsset.name.Normalize(NormalizationForm.FormC),
                Path.GetExtension(currentPath).ToLowerInvariant(),
                mainTypeIdForRecord,
                importerTypeIdForRecord,
                labels);
            if (assetsByGuid.ContainsKey(record.Guid))
            {
                throw new InvalidDataException("Duplicate asset GUID: " + record.Guid);
            }

            if (assetsByPath.ContainsKey(record.Path))
            {
                throw new InvalidDataException("Duplicate asset path: " + record.Path);
            }

            assetsByGuid.Add(record.Guid, record);
            assetsByPath.Add(record.Path, record);
            assets.Add(record);
            FinishCurrentCandidate(record);
        }

        private void FinishCurrentCandidate(UnityResDBAssetRecord record)
        {
            if (!completedCandidateGuids.Add(currentCandidate.Guid))
            {
                throw new InvalidDataException(
                    "Asset candidate completed more than once: " + currentCandidate.Guid + ".");
            }

            progressSink.AssetCandidateCompleted(currentCandidate.Guid, record);
            currentCandidate = null;
            currentPath = null;
            currentMainType = null;
            currentImporterType = null;
            currentMainAsset = null;
            currentLabels = null;
            metadataStage = MetadataStage.Begin;
        }

        private void ReadOneDependencySetOrAdvance()
        {
            if (dependencySource == null)
            {
                if (dependencyIndex >= assets.Count)
                {
                    ChangePhase(UnityResDBSnapshotPhase.Validating);
                    return;
                }

                dependencySource = assets[dependencyIndex];
                dependencyTargetGuids = new SortedSet<string>(StringComparer.Ordinal);
                dependencyPaths = database.GetDependencies(dependencySource.Path) ?? Array.Empty<string>();
                dependencyPathIndex = 0;
                return;
            }

            if (dependencyPathIndex < dependencyPaths.Length)
            {
                var dependencyPath = NormalizePath(dependencyPaths[dependencyPathIndex++]);
                if (string.Equals(dependencyPath, dependencySource.Path, StringComparison.Ordinal) ||
                    !assetsByPath.TryGetValue(dependencyPath, out var target))
                {
                    return;
                }

                if (string.Equals(dependencySource.Guid, target.Guid, StringComparison.Ordinal))
                {
                    throw new InvalidDataException(
                        "Self dependency edge for " + dependencySource.Path + ".");
                }

                dependencyTargetGuids.Add(target.Guid);
                return;
            }

            if (dependencyTargetEnumerator == null)
            {
                dependencyTargetEnumerator = dependencyTargetGuids.GetEnumerator();
                return;
            }

            if (dependencyTargetEnumerator.MoveNext())
            {
                var edge = new UnityResDBDependencyEdge(
                    dependencySource.Guid,
                    dependencyTargetEnumerator.Current);
                edges.Add(edge);
                progressSink.EdgeObserved(edge);
                return;
            }

            dependencyTargetEnumerator.Dispose();
            dependencyTargetEnumerator = null;
            dependencyIndex++;
            progressSink.DependencySourceCompleted(dependencySource.Guid, dependencyIndex);
            dependencySource = null;
            dependencyTargetGuids = null;
            dependencyPaths = null;
            dependencyPathIndex = 0;
        }

        private void ValidateOneRecordOrComplete()
        {
            if (!validationEdgesStarted)
            {
                if (validationAssetIndex < assets.Count)
                {
                    var asset = assets[validationAssetIndex];
                    if (validationAssetIndex > 0 &&
                        string.CompareOrdinal(assets[validationAssetIndex - 1].Guid, asset.Guid) >= 0)
                    {
                        throw new InvalidDataException("Snapshot assets are not strictly ordered by GUID.");
                    }

                    if (!string.Equals(
                        asset.NormalizedPath,
                        asset.Path.Normalize(NormalizationForm.FormC).ToLowerInvariant(),
                        StringComparison.Ordinal))
                    {
                        throw new InvalidDataException("Asset normalized_path mismatch for " + asset.Path + ".");
                    }

                    if (!string.Equals(
                        asset.Extension,
                        Path.GetExtension(asset.Path).ToLowerInvariant(),
                        StringComparison.Ordinal))
                    {
                        throw new InvalidDataException("Asset extension mismatch for " + asset.Path + ".");
                    }

                    validationAssetIndex++;
                    return;
                }

                validationEdgesStarted = true;
            }

            if (validationEdgeIndex < edges.Count)
            {
                var edge = edges[validationEdgeIndex];
                if (!assetsByGuid.ContainsKey(edge.SourceGuid) || !assetsByGuid.ContainsKey(edge.TargetGuid))
                {
                    throw new InvalidDataException("Snapshot contains a dangling dependency edge.");
                }

                if (validationEdgeIndex > 0 && CompareEdges(edges[validationEdgeIndex - 1], edge) >= 0)
                {
                    throw new InvalidDataException("Snapshot dependency edges are not strictly ordered.");
                }

                validationEdgeIndex++;
                return;
            }

            ChangePhase(UnityResDBSnapshotPhase.Complete);
        }

        private void ChangePhase(UnityResDBSnapshotPhase phase)
        {
            Phase = phase;
            progressSink.PhaseChanged(phase);
        }

        private static int CompareEdges(UnityResDBDependencyEdge left, UnityResDBDependencyEdge right)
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

        private static string NormalizePath(string path)
        {
            return string.IsNullOrEmpty(path)
                ? string.Empty
                : path.Replace('\\', '/').Normalize(NormalizationForm.FormC);
        }

    }

    internal sealed class UnityResDBSnapshot
    {
        public UnityResDBSnapshot(
            UnityResDBSettings settings,
            IList<UnityResDBAssetRecord> assets,
            IList<UnityResDBDependencyEdge> dependencyEdges)
        {
            Settings = settings;
            Assets = new ReadOnlyCollection<UnityResDBAssetRecord>(assets);
            DependencyEdges = new ReadOnlyCollection<UnityResDBDependencyEdge>(dependencyEdges);
        }

        public UnityResDBSettings Settings { get; }

        public IReadOnlyList<UnityResDBAssetRecord> Assets { get; }

        public IReadOnlyList<UnityResDBDependencyEdge> DependencyEdges { get; }
    }

    internal sealed class UnityResDBAssetRecord
    {
        public UnityResDBAssetRecord(
            string guid,
            string path,
            string normalizedPath,
            string name,
            string extension,
            string mainType,
            string importerType,
            string[] labels)
            : this(
                guid,
                path,
                normalizedPath,
                name,
                extension,
                mainType,
                importerType,
                labels,
                UnityResDBAssetNodeRole.Resource,
                UnityResDBProtocol.LegacySchemaVersion)
        {
        }

        public UnityResDBAssetRecord(
            string guid,
            string path,
            string normalizedPath,
            string name,
            string extension,
            string mainType,
            string importerType,
            string[] labels,
            UnityResDBAssetNodeRole nodeRole,
            int protocolSchemaVersion)
        {
            if (protocolSchemaVersion != UnityResDBProtocol.LegacySchemaVersion &&
                protocolSchemaVersion != UnityResDBProtocol.ReferenceTargetSchemaVersion)
            {
                throw new ArgumentOutOfRangeException(nameof(protocolSchemaVersion));
            }

            if (protocolSchemaVersion == UnityResDBProtocol.LegacySchemaVersion &&
                nodeRole != UnityResDBAssetNodeRole.Resource)
            {
                throw new InvalidDataException("Protocol v1 cannot represent reference-target nodes.");
            }

            if (nodeRole == UnityResDBAssetNodeRole.ReferenceTarget && labels.Length != 0)
            {
                throw new InvalidDataException("Reference-target nodes cannot contain labels.");
            }

            Guid = guid;
            Path = path;
            NormalizedPath = normalizedPath;
            Name = name;
            Extension = extension;
            MainType = mainType;
            ImporterType = importerType;
            Labels = new ReadOnlyCollection<string>(labels.ToArray());
            NodeRole = nodeRole;
            ProtocolSchemaVersion = protocolSchemaVersion;
        }

        public string RecordType => "asset";

        public string Guid { get; }

        public string Path { get; }

        public string NormalizedPath { get; }

        public string Name { get; }

        public string Extension { get; }

        public string MainType { get; }

        public string ImporterType { get; }

        public IReadOnlyList<string> Labels { get; }

        public UnityResDBAssetNodeRole NodeRole { get; }

        public int ProtocolSchemaVersion { get; }

        public string State => "present";

        public IDictionary<string, object> ToJsonObject()
        {
            var result = UnityResDBJson.Object(
                UnityResDBJson.Member("record_type", RecordType),
                UnityResDBJson.Member("guid", Guid),
                UnityResDBJson.Member("path", Path),
                UnityResDBJson.Member("normalized_path", NormalizedPath),
                UnityResDBJson.Member("name", Name),
                UnityResDBJson.Member("extension", Extension),
                UnityResDBJson.Member("main_type", MainType),
                UnityResDBJson.Member("importer_type", ImporterType),
                UnityResDBJson.Member("labels", UnityResDBJson.Array(Labels)),
                UnityResDBJson.Member("state", State));
            if (ProtocolSchemaVersion == UnityResDBProtocol.ReferenceTargetSchemaVersion)
            {
                result.Add(
                    "node_role",
                    NodeRole == UnityResDBAssetNodeRole.Resource
                        ? "resource"
                        : "reference_target");
            }

            return result;
        }

        public static UnityResDBAssetRecord ParseCanonical(byte[] bytes, int protocolSchemaVersion)
        {
            var root = UnityResDBProtocol.ParseCanonicalObject(bytes, "staged_asset");
            if (protocolSchemaVersion == UnityResDBProtocol.LegacySchemaVersion)
            {
                UnityResDBJson.RequireExactMembers(
                    root,
                    "staged_asset",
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
            }
            else if (protocolSchemaVersion == UnityResDBProtocol.ReferenceTargetSchemaVersion)
            {
                UnityResDBJson.RequireExactMembers(
                    root,
                    "staged_asset",
                    "extension",
                    "guid",
                    "importer_type",
                    "labels",
                    "main_type",
                    "name",
                    "node_role",
                    "normalized_path",
                    "path",
                    "record_type",
                    "state");
            }
            else
            {
                throw new InvalidDataException("Unsupported staged asset protocol version.");
            }

            UnityResDBProtocol.RequireConstant(root, "record_type", "asset", "staged_asset");
            UnityResDBProtocol.RequireConstant(root, "state", "present", "staged_asset");
            var guid = UnityResDBJson.RequireString(root, "guid", "staged_asset");
            var path = UnityResDBJson.RequireString(root, "path", "staged_asset");
            var normalizedPath = UnityResDBJson.RequireString(
                root,
                "normalized_path",
                "staged_asset");
            var name = UnityResDBJson.RequireString(root, "name", "staged_asset");
            var extension = UnityResDBJson.RequireString(root, "extension", "staged_asset");
            var mainType = UnityResDBJson.RequireString(root, "main_type", "staged_asset");
            var importerType = UnityResDBJson.RequireString(root, "importer_type", "staged_asset");
            var labels = UnityResDBJson.RequireStringArray(root, "labels", "staged_asset");
            var role = UnityResDBAssetNodeRole.Resource;
            if (protocolSchemaVersion == UnityResDBProtocol.ReferenceTargetSchemaVersion)
            {
                var value = UnityResDBJson.RequireString(root, "node_role", "staged_asset");
                if (value == "reference_target")
                {
                    role = UnityResDBAssetNodeRole.ReferenceTarget;
                }
                else if (value != "resource")
                {
                    throw new InvalidDataException("staged_asset.node_role is invalid.");
                }
            }

            if (!UnityResDBSettings.IsUnityGuid(guid))
            {
                throw new InvalidDataException("staged_asset.guid is invalid.");
            }

            UnityResDBProtocol.RequireAssetPath(path, "staged_asset.path");
            UnityResDBProtocol.RequireTypeId(mainType, "staged_asset.main_type");
            UnityResDBProtocol.RequireTypeId(importerType, "staged_asset.importer_type");
            return new UnityResDBAssetRecord(
                guid,
                path,
                normalizedPath,
                name,
                extension,
                mainType,
                importerType,
                labels,
                role,
                protocolSchemaVersion);
        }
    }

    internal sealed class UnityResDBDependencyEdge
    {
        public UnityResDBDependencyEdge(string sourceGuid, string targetGuid)
        {
            SourceGuid = sourceGuid;
            TargetGuid = targetGuid;
        }

        public string RecordType => "dependency_edge";

        public string SourceGuid { get; }

        public string TargetGuid { get; }

        public string RelationKind => "asset_database_direct";

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("record_type", RecordType),
                UnityResDBJson.Member("source_guid", SourceGuid),
                UnityResDBJson.Member("target_guid", TargetGuid),
                UnityResDBJson.Member("relation_kind", RelationKind));
        }
    }
}
