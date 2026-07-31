using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBStagedSnapshotKernel : IDisposable
    {
        private readonly IUnityResDBAssetDatabase database;
        private readonly IUnityResDBAssetPathEnumerator pathEnumerator;
        private readonly UnityResDBBuildPolicy policy;
        private readonly IUnityResDBSnapshotProgressSink progressSink;
        private readonly UnityResDBResourceGuard resourceGuard;
        private readonly UnityResDBSettings settings;
        private readonly UnityResDBStagedBuildStateStore store;

        private readonly List<UnityResDBCandidate> candidateBuffer =
            new List<UnityResDBCandidate>();
        private readonly List<UnityResDBPathIdentity> pathBuffer =
            new List<UnityResDBPathIdentity>();
        private readonly List<string> dependencyTargetBuffer = new List<string>();

        private UnityResDBStagedBuildState state;
        private UnityResDBStagedSnapshot result;
        private IEnumerator<string> rootFileEnumerator;
        private StreamReader candidateReader;
        private FileStream assetSegmentStream;
        private string assetSegmentTempPath;
        private StreamReader dependencyAssetReader;
        private UnityResDBGuidIndex guidIndex;
        private FileStream edgeSegmentStream;
        private string edgeSegmentTempPath;
        private string[] dependencyPaths;
        private int dependencyPathIndex;
        private UnityResDBAssetRecord dependencySource;
        private int dependencyTargetRunCount;
        private string dependencyTargetWorkRoot;
        private string pendingMetadataGuid;
        private string pendingDependencySourceGuid;
        private int metadataCandidatesInSegment;
        private long candidateBufferBytes;
        private long assetSegmentBytes;
        private int assetSegmentAssetCount;
        private long edgeSegmentBytes;
        private long edgeSegmentEdgeCount;
        private int edgeSegmentSourceCount;
        private long dependencyTargetBufferBytes;
        private long lastResourceCheckUnit = -1;

        public UnityResDBStagedSnapshotKernel(
            UnityResDBSettings settings,
            string generation,
            IUnityResDBSnapshotProgressSink progressSink,
            string resDbRootOverride = null)
            : this(
                settings,
                generation,
                new UnityResDBAssetDatabase(),
                new UnityResDBAssetPathEnumerator(settings),
                progressSink,
                UnityResDBBuildPolicy.Load(settings.ProjectRoot),
                null,
                resDbRootOverride)
        {
        }

        internal UnityResDBStagedSnapshotKernel(
            UnityResDBSettings settings,
            string generation,
            IUnityResDBAssetDatabase database,
            IUnityResDBAssetPathEnumerator pathEnumerator,
            IUnityResDBSnapshotProgressSink progressSink,
            UnityResDBBuildPolicy policy,
            IUnityResDBResourceTelemetry telemetry,
            string resDbRootOverride = null)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.settings.RequireBoundedProducerProtocol();
            this.database = database ?? throw new ArgumentNullException(nameof(database));
            this.pathEnumerator = pathEnumerator ?? throw new ArgumentNullException(nameof(pathEnumerator));
            this.progressSink = progressSink ?? throw new ArgumentNullException(nameof(progressSink));
            this.policy = policy ?? throw new ArgumentNullException(nameof(policy));
            store = new UnityResDBStagedBuildStateStore(
                settings,
                generation,
                resDbRootOverride);
            resourceGuard = new UnityResDBResourceGuard(
                settings.ProjectRoot,
                store.ResDbRoot,
                policy,
                telemetry);
            state = store.LoadOrCreate();
            RecoverStagingShape();
            RestorePhase();
        }

        public UnityResDBSnapshotPhase Phase { get; private set; }

        public bool IsComplete => Phase == UnityResDBSnapshotPhase.Complete;

        public bool IsFailed => Phase == UnityResDBSnapshotPhase.Failed;

        public bool IsResourceLimited { get; private set; }

        public string LastError { get; private set; }

        public long ProcessedUnitCount { get; private set; }

        public bool Step(TimeSpan budget, int maxOperations)
        {
            if (budget < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(budget));
            }

            if (maxOperations <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxOperations));
            }

            if (IsComplete || IsFailed || IsResourceLimited)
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
                while (!IsComplete && !IsFailed && !IsResourceLimited &&
                    operations < maxOperations && stopwatch.Elapsed < budget);
            }
            catch (UnityResDBResourceLimitException exception)
            {
                LastError = exception.Message;
                IsResourceLimited = true;
                DisposeTransient(deleteTemporary: true);
            }
            catch (Exception exception)
            {
                LastError = exception.ToString();
                Phase = UnityResDBSnapshotPhase.Failed;
                DisposeTransient(deleteTemporary: true);
            }

            return IsComplete;
        }

        public UnityResDBStagedSnapshot GetResult()
        {
            if (!IsComplete)
            {
                throw new InvalidOperationException("Staged snapshot build is not complete.");
            }

            if (result == null)
            {
                result = CreateResultFromPayloads();
            }

            return result;
        }

        public void Dispose()
        {
            DisposeTransient(deleteTemporary: true);
        }

        private void ProcessOneUnit()
        {
            switch (state.Phase)
            {
                case UnityResDBStagedBuildPhases.Enumerating:
                    EnumerateOneFileOrAdvance();
                    return;
                case UnityResDBStagedBuildPhases.CandidatesReady:
                case UnityResDBStagedBuildPhases.Metadata:
                    ReadOneMetadataCandidateOrAdvance();
                    return;
                case UnityResDBStagedBuildPhases.AssetsReady:
                case UnityResDBStagedBuildPhases.Dependencies:
                    ReadOneDependencyUnitOrAdvance();
                    return;
                case UnityResDBStagedBuildPhases.Complete:
                    ChangePhase(UnityResDBSnapshotPhase.Complete);
                    return;
                default:
                    throw new InvalidOperationException("Staged snapshot phase cannot advance.");
            }
        }

        private void EnumerateOneFileOrAdvance()
        {
            if (rootFileEnumerator == null)
            {
                if (state.CompletedRootCount >= settings.Roots.Count)
                {
                    FlushCandidateRun();
                    CheckResource("enumerating", "candidate_merge.before", force: true);
                    MergeCandidates();
                    CheckResource("enumerating", "candidate_merge.after", force: true);
                    state = state.With(phase: UnityResDBStagedBuildPhases.CandidatesReady);
                    store.Save(state);
                    ChangePhase(UnityResDBSnapshotPhase.Metadata);
                    return;
                }

                rootFileEnumerator = pathEnumerator
                    .EnumerateFiles(settings.Roots[state.CompletedRootCount])
                    .GetEnumerator();
            }

            if (!rootFileEnumerator.MoveNext())
            {
                rootFileEnumerator.Dispose();
                rootFileEnumerator = null;
                FlushCandidateRun();
                state = state.With(completedRootCount: state.CompletedRootCount + 1);
                store.Save(state);
                progressSink.RootCompleted(state.CompletedRootCount);
                return;
            }

            var path = NormalizePath(rootFileEnumerator.Current);
            if (string.IsNullOrEmpty(path) || !settings.ContainsPath(path))
            {
                return;
            }

            CheckResource("enumerating", "AssetPathToGUID.before");
            var guid = (database.AssetPathToGuid(path) ?? string.Empty).ToLowerInvariant();
            CheckResource("enumerating", "AssetPathToGUID.after");
            if (string.IsNullOrEmpty(guid))
            {
                return;
            }

            if (!UnityResDBSettings.IsUnityGuid(guid))
            {
                throw new InvalidDataException("AssetDatabase returned an invalid candidate GUID.");
            }

            var candidate = new UnityResDBCandidate(guid, path);
            candidateBuffer.Add(candidate);
            candidateBufferBytes = checked(
                candidateBufferBytes +
                UnityResDBJson.Serialize(candidate.ToJsonObject(), appendLf: true).LongLength);
            if (candidateBuffer.Count >= policy.RunRecordLimit ||
                candidateBufferBytes >= policy.RunByteLimit)
            {
                FlushCandidateRun();
            }
        }

        private void FlushCandidateRun()
        {
            if (candidateBuffer.Count == 0)
            {
                return;
            }

            var directory = GetCandidateRunDirectory();
            Directory.CreateDirectory(directory);
            var path = Path.Combine(
                directory,
                UnityResDBStagedPayload.FormatSegmentName(state.CandidateRunCount));
            UnityResDBExternalRuns.WriteSortedRun(
                store.ResDbRoot,
                path,
                candidateBuffer,
                UnityResDBExternalRuns.CandidateCodec);
            state = state.With(candidateRunCount: state.CandidateRunCount + 1);
            store.Save(state);
            candidateBuffer.Clear();
            candidateBufferBytes = 0;
        }

        private void MergeCandidates()
        {
            var finalPath = GetMergedCandidatePath();
            if (File.Exists(finalPath))
            {
                File.Delete(finalPath);
            }

            var inputs = UnityResDBStagedPayload.GetCommittedSegments(
                GetCandidateRunDirectory(),
                state.CandidateRunCount);
            UnityResDBExternalRuns.MergeBounded(
                store.ResDbRoot,
                inputs,
                Path.Combine(store.StagingRoot, "candidates", "merge"),
                finalPath,
                policy.MergeFanIn,
                UnityResDBExternalRuns.CandidateCodec);
        }

        private void ReadOneMetadataCandidateOrAdvance()
        {
            if (state.Phase == UnityResDBStagedBuildPhases.CandidatesReady)
            {
                state = state.With(phase: UnityResDBStagedBuildPhases.Metadata);
                store.Save(state);
                ChangePhase(UnityResDBSnapshotPhase.Metadata);
            }

            if (candidateReader == null)
            {
                candidateReader = OpenReader(GetMergedCandidatePath());
            }

            var line = candidateReader.ReadLine();
            if (line == null)
            {
                CommitAssetSegment(forceProgress: true);
                candidateReader.Dispose();
                candidateReader = null;
                CheckResource("metadata", "asset_finalize.before", force: true);
                FinalizeAssets();
                CheckResource("metadata", "asset_finalize.after", force: true);
                state = state.With(phase: UnityResDBStagedBuildPhases.AssetsReady);
                store.Save(state);
                ChangePhase(UnityResDBSnapshotPhase.Dependencies);
                return;
            }

            var candidate = UnityResDBCandidate.Parse(Encoding.UTF8.GetBytes(line + "\n"));
            if (state.LastMetadataGuid != null &&
                string.CompareOrdinal(candidate.Guid, state.LastMetadataGuid) <= 0)
            {
                return;
            }

            var record = ReadAssetRecord(candidate);
            pendingMetadataGuid = candidate.Guid;
            metadataCandidatesInSegment++;
            if (record != null)
            {
                EnsureAssetSegmentWriter();
                var bytes = UnityResDBJson.Serialize(record.ToJsonObject(), appendLf: true);
                assetSegmentStream.Write(bytes, 0, bytes.Length);
                assetSegmentBytes = checked(assetSegmentBytes + bytes.LongLength);
                assetSegmentAssetCount++;
                pathBuffer.Add(new UnityResDBPathIdentity(record.Path, record.Guid));
            }

            if (metadataCandidatesInSegment >= policy.RunRecordLimit ||
                assetSegmentBytes >= policy.RunByteLimit)
            {
                CommitAssetSegment(forceProgress: true);
            }
        }

        private UnityResDBAssetRecord ReadAssetRecord(UnityResDBCandidate candidate)
        {
            CheckResource("metadata", "GUIDToAssetPath.before");
            var path = NormalizePath(database.GuidToAssetPath(candidate.Guid));
            CheckResource("metadata", "GUIDToAssetPath.after");
            if (string.IsNullOrEmpty(path) || !settings.ContainsPath(path))
            {
                return null;
            }

            CheckResource("metadata", "IsValidFolder.before");
            var isFolder = database.IsValidFolder(path);
            CheckResource("metadata", "IsValidFolder.after");
            if (isFolder)
            {
                return null;
            }

            CheckResource("metadata", "GetMainAssetTypeAtPath.before");
            var mainType = database.GetMainAssetTypeAtPath(path);
            CheckResource("metadata", "GetMainAssetTypeAtPath.after");
            if (mainType == null)
            {
                return null;
            }

            CheckResource("metadata", "GetImporterType.before");
            var importerType = database.GetImporterType(path);
            CheckResource("metadata", "GetImporterType.after");
            if (importerType == null)
            {
                throw new InvalidDataException("AssetDatabase returned no importer for " + path + ".");
            }

            var mainTypeId = UnityResDBSettings.GetTypeId(mainType);
            var importerTypeId = UnityResDBSettings.GetTypeId(importerType);
            if (!settings.TryClassifyNode(path, mainTypeId, importerTypeId, out var role))
            {
                return null;
            }

            CheckResource("metadata", "AssetPathToGUID.before");
            var actualGuid = (database.AssetPathToGuid(path) ?? string.Empty).ToLowerInvariant();
            CheckResource("metadata", "AssetPathToGUID.after");
            if (!string.Equals(actualGuid, candidate.Guid, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Asset identity changed while reading " + path + ".");
            }

            var name = Path.GetFileNameWithoutExtension(path).Normalize(NormalizationForm.FormC);
            var labels = Array.Empty<string>();

            return new UnityResDBAssetRecord(
                candidate.Guid,
                path,
                path.ToLowerInvariant().Normalize(NormalizationForm.FormC),
                name,
                Path.GetExtension(path).ToLowerInvariant(),
                mainTypeId,
                importerTypeId,
                labels,
                role,
                settings.ProtocolSchemaVersion);
        }

        private void EnsureAssetSegmentWriter()
        {
            if (assetSegmentStream != null)
            {
                return;
            }

            var finalPath = GetAssetSegmentPath(state.AssetSegmentCount);
            assetSegmentTempPath = UnityResDBStagedPayload.CreateTempPath(
                store.ResDbRoot,
                finalPath,
                "asset staging segment");
            assetSegmentStream = UnityResDBStagedPayload.OpenWrite(assetSegmentTempPath);
        }

        private void CommitAssetSegment(bool forceProgress)
        {
            if (assetSegmentStream != null)
            {
                assetSegmentStream.Flush(flushToDisk: true);
                assetSegmentStream.Dispose();
                assetSegmentStream = null;
                var segmentIndex = state.AssetSegmentCount;
                UnityResDBAtomicFile.MoveFile(
                    store.ResDbRoot,
                    assetSegmentTempPath,
                    GetAssetSegmentPath(segmentIndex));
                assetSegmentTempPath = null;
                UnityResDBExternalRuns.WriteSortedRun(
                    store.ResDbRoot,
                    GetPathRunPath(segmentIndex),
                    pathBuffer,
                    UnityResDBExternalRuns.PathCodec);
                state = state.With(
                    assetSegmentCount: segmentIndex + 1,
                    assetCount: state.AssetCount + assetSegmentAssetCount,
                    resourceCount: state.ResourceCount + CountResourcesInSegment(segmentIndex));
            }

            if (forceProgress && pendingMetadataGuid != null)
            {
                state = state.With(
                    lastMetadataGuid: pendingMetadataGuid,
                    replaceLastMetadataGuid: true);
                store.Save(state);
            }

            pathBuffer.Clear();
            assetSegmentBytes = 0;
            assetSegmentAssetCount = 0;
            metadataCandidatesInSegment = 0;
            pendingMetadataGuid = null;
        }

        private long CountResourcesInSegment(int segmentIndex)
        {
            long count = 0;
            using (var reader = OpenReader(GetAssetSegmentPath(segmentIndex)))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    var asset = UnityResDBAssetRecord.ParseCanonical(
                        Encoding.UTF8.GetBytes(line + "\n"),
                        settings.ProtocolSchemaVersion);
                    if (asset.NodeRole == UnityResDBAssetNodeRole.Resource)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private void FinalizeAssets()
        {
            var mergedPaths = Path.Combine(store.StagingRoot, "paths", "merged.jsonl");
            if (File.Exists(mergedPaths))
            {
                File.Delete(mergedPaths);
            }

            var pathRuns = UnityResDBStagedPayload.GetCommittedSegments(
                GetPathRunDirectory(),
                state.AssetSegmentCount);
            UnityResDBExternalRuns.MergeBounded(
                store.ResDbRoot,
                pathRuns,
                Path.Combine(store.StagingRoot, "paths", "merge"),
                mergedPaths,
                policy.MergeFanIn,
                UnityResDBExternalRuns.PathCodec);

            var assetsPath = GetPayloadPath(UnityResDBPayloadDescriptor.AssetsFileName);
            var guidIndexPath = GetGuidIndexPath();
            DeleteIfExists(assetsPath);
            DeleteIfExists(guidIndexPath);
            var descriptor = UnityResDBStagedPayload.Concatenate(
                store.ResDbRoot,
                UnityResDBStagedPayload.GetCommittedSegments(
                    GetAssetSegmentDirectory(),
                    state.AssetSegmentCount),
                assetsPath,
                UnityResDBPayloadDescriptor.AssetsFileName,
                bytes => UnityResDBStagedPayload.CreateGuidIndexRecord(
                    UnityResDBAssetRecord.ParseCanonical(bytes, settings.ProtocolSchemaVersion)),
                guidIndexPath);
            if (descriptor.RecordCount != state.AssetCount)
            {
                throw new InvalidDataException("Staged asset count changed during finalization.");
            }
        }

        private void ReadOneDependencyUnitOrAdvance()
        {
            if (state.Phase == UnityResDBStagedBuildPhases.AssetsReady)
            {
                state = state.With(phase: UnityResDBStagedBuildPhases.Dependencies);
                store.Save(state);
                ChangePhase(UnityResDBSnapshotPhase.Dependencies);
            }

            if (dependencySource == null)
            {
                if (dependencyAssetReader == null)
                {
                    dependencyAssetReader = OpenReader(
                        GetPayloadPath(UnityResDBPayloadDescriptor.AssetsFileName));
                    guidIndex = new UnityResDBGuidIndex(GetGuidIndexPath());
                }

                var line = dependencyAssetReader.ReadLine();
                if (line == null)
                {
                    CommitEdgeSegment(forceProgress: true);
                    dependencyAssetReader.Dispose();
                    dependencyAssetReader = null;
                    guidIndex.Dispose();
                    guidIndex = null;
                    CheckResource("dependencies", "edge_finalize.before", force: true);
                    FinalizeEdges();
                    CheckResource("dependencies", "edge_finalize.after", force: true);
                    CheckResource("dependencies", "result_validation.before", force: true);
                    result = CreateResultFromPayloads();
                    CheckResource("dependencies", "result_validation.after", force: true);
                    state = state.With(phase: UnityResDBStagedBuildPhases.Complete);
                    store.Save(state);
                    ChangePhase(UnityResDBSnapshotPhase.Complete);
                    return;
                }

                var asset = UnityResDBAssetRecord.ParseCanonical(
                    Encoding.UTF8.GetBytes(line + "\n"),
                    settings.ProtocolSchemaVersion);
                if (asset.NodeRole != UnityResDBAssetNodeRole.Resource ||
                    state.LastDependencySourceGuid != null &&
                    string.CompareOrdinal(asset.Guid, state.LastDependencySourceGuid) <= 0)
                {
                    return;
                }

                dependencySource = asset;
                CheckResource("dependencies", "GetDependencies.before", force: true);
                dependencyPaths = database.GetDependencies(asset.Path) ?? Array.Empty<string>();
                CheckResource("dependencies", "GetDependencies.after", force: true);
                ValidateDependencyArray(dependencyPaths);
                dependencyPathIndex = 0;
                dependencyTargetRunCount = 0;
                dependencyTargetWorkRoot = Path.Combine(
                    store.StagingRoot,
                    "dependency-targets",
                    asset.Guid);
                if (Directory.Exists(dependencyTargetWorkRoot))
                {
                    Directory.Delete(dependencyTargetWorkRoot, recursive: true);
                }

                return;
            }

            if (dependencyPathIndex < dependencyPaths.Length)
            {
                var dependencyPath = NormalizePath(dependencyPaths[dependencyPathIndex++]);
                if (string.IsNullOrEmpty(dependencyPath) ||
                    string.Equals(dependencyPath, dependencySource.Path, StringComparison.Ordinal))
                {
                    return;
                }

                CheckResource("dependencies", "AssetPathToGUID.before");
                var targetGuid = (database.AssetPathToGuid(dependencyPath) ?? string.Empty)
                    .ToLowerInvariant();
                CheckResource("dependencies", "AssetPathToGUID.after");
                if (!UnityResDBSettings.IsUnityGuid(targetGuid) ||
                    string.Equals(targetGuid, dependencySource.Guid, StringComparison.Ordinal) ||
                    !guidIndex.TryGetRole(targetGuid, out _))
                {
                    return;
                }

                dependencyTargetBuffer.Add(targetGuid);
                dependencyTargetBufferBytes = checked(
                    dependencyTargetBufferBytes + targetGuid.Length + 1L);
                if (dependencyTargetBuffer.Count >= policy.DependencyRecordLimit ||
                    dependencyTargetBufferBytes >= policy.DependencyByteLimit)
                {
                    FlushDependencyTargetRun();
                }

                return;
            }

            CompleteDependencySource();
        }

        private void ValidateDependencyArray(string[] paths)
        {
            var maximumCount = checked(policy.DependencyRecordLimit * policy.MergeFanIn);
            long bytes = 0;
            foreach (var path in paths)
            {
                bytes = checked(bytes + (path == null ? 0 : path.Length * 2L));
            }

            if (paths.Length > maximumCount || bytes > policy.DependencyByteLimit * policy.MergeFanIn)
            {
                resourceGuard.Stop(
                    "dependency_array_limit",
                    "dependencies",
                    "GetDependencies.result");
            }
        }

        private void FlushDependencyTargetRun()
        {
            if (dependencyTargetBuffer.Count == 0)
            {
                return;
            }

            Directory.CreateDirectory(dependencyTargetWorkRoot);
            var path = Path.Combine(
                dependencyTargetWorkRoot,
                UnityResDBStagedPayload.FormatSegmentName(dependencyTargetRunCount));
            UnityResDBExternalRuns.WriteSortedRun(
                store.ResDbRoot,
                path,
                dependencyTargetBuffer,
                UnityResDBExternalRuns.GuidCodec);
            dependencyTargetRunCount++;
            dependencyTargetBuffer.Clear();
            dependencyTargetBufferBytes = 0;
        }

        private void CompleteDependencySource()
        {
            StreamReader mergedReader = null;
            try
            {
                if (dependencyTargetRunCount == 0)
                {
                    dependencyTargetBuffer.Sort(StringComparer.Ordinal);
                    string previous = null;
                    foreach (var target in dependencyTargetBuffer)
                    {
                        if (string.Equals(previous, target, StringComparison.Ordinal))
                        {
                            continue;
                        }

                        WriteDependencyEdge(target);
                        previous = target;
                    }
                }
                else
                {
                    FlushDependencyTargetRun();
                    var mergedPath = Path.Combine(dependencyTargetWorkRoot, "merged.txt");
                    CheckResource(
                        "dependencies",
                        "dependency_target_merge.before",
                        force: true);
                    UnityResDBExternalRuns.MergeBounded(
                        store.ResDbRoot,
                        UnityResDBStagedPayload.GetCommittedSegments(
                            dependencyTargetWorkRoot,
                            dependencyTargetRunCount),
                        Path.Combine(dependencyTargetWorkRoot, "merge"),
                        mergedPath,
                        policy.MergeFanIn,
                        UnityResDBExternalRuns.GuidCodec);
                    CheckResource(
                        "dependencies",
                        "dependency_target_merge.after",
                        force: true);
                    mergedReader = OpenReader(mergedPath);
                    foreach (var target in ReadLines(mergedReader))
                    {
                        WriteDependencyEdge(target);
                    }
                }
            }
            finally
            {
                mergedReader?.Dispose();
                dependencyTargetBuffer.Clear();
                dependencyTargetBufferBytes = 0;
            }

            if (Directory.Exists(dependencyTargetWorkRoot))
            {
                Directory.Delete(dependencyTargetWorkRoot, recursive: true);
            }

            pendingDependencySourceGuid = dependencySource.Guid;
            edgeSegmentSourceCount++;
            dependencySource = null;
            dependencyPaths = null;
            dependencyPathIndex = 0;
            dependencyTargetRunCount = 0;
            dependencyTargetWorkRoot = null;
            if (edgeSegmentSourceCount >= policy.RunRecordLimit ||
                edgeSegmentBytes >= policy.RunByteLimit)
            {
                CommitEdgeSegment(forceProgress: true);
            }
        }

        private void WriteDependencyEdge(string targetGuid)
        {
            EnsureEdgeSegmentWriter();
            var edge = new UnityResDBDependencyEdge(dependencySource.Guid, targetGuid);
            var bytes = UnityResDBJson.Serialize(edge.ToJsonObject(), appendLf: true);
            edgeSegmentStream.Write(bytes, 0, bytes.Length);
            edgeSegmentBytes = checked(edgeSegmentBytes + bytes.LongLength);
            edgeSegmentEdgeCount++;
        }

        private void EnsureEdgeSegmentWriter()
        {
            if (edgeSegmentStream != null)
            {
                return;
            }

            edgeSegmentTempPath = UnityResDBStagedPayload.CreateTempPath(
                store.ResDbRoot,
                GetEdgeSegmentPath(state.EdgeSegmentCount),
                "edge staging segment");
            edgeSegmentStream = UnityResDBStagedPayload.OpenWrite(edgeSegmentTempPath);
        }

        private void CommitEdgeSegment(bool forceProgress)
        {
            if (edgeSegmentStream != null)
            {
                edgeSegmentStream.Flush(flushToDisk: true);
                edgeSegmentStream.Dispose();
                edgeSegmentStream = null;
                var segmentIndex = state.EdgeSegmentCount;
                UnityResDBAtomicFile.MoveFile(
                    store.ResDbRoot,
                    edgeSegmentTempPath,
                    GetEdgeSegmentPath(segmentIndex));
                edgeSegmentTempPath = null;
                state = state.With(
                    edgeSegmentCount: segmentIndex + 1,
                    edgeCount: state.EdgeCount + edgeSegmentEdgeCount);
            }

            if (forceProgress && pendingDependencySourceGuid != null)
            {
                state = state.With(
                    lastDependencySourceGuid: pendingDependencySourceGuid,
                    replaceLastDependencySourceGuid: true);
                store.Save(state);
            }

            edgeSegmentBytes = 0;
            edgeSegmentEdgeCount = 0;
            edgeSegmentSourceCount = 0;
            pendingDependencySourceGuid = null;
        }

        private void FinalizeEdges()
        {
            var edgesPath = GetPayloadPath(UnityResDBPayloadDescriptor.EdgesFileName);
            DeleteIfExists(edgesPath);
            var descriptor = UnityResDBStagedPayload.Concatenate(
                store.ResDbRoot,
                UnityResDBStagedPayload.GetCommittedSegments(
                    GetEdgeSegmentDirectory(),
                    state.EdgeSegmentCount),
                edgesPath,
                UnityResDBPayloadDescriptor.EdgesFileName);
            if (descriptor.RecordCount != state.EdgeCount)
            {
                throw new InvalidDataException("Staged edge count changed during finalization.");
            }
        }

        private UnityResDBStagedSnapshot CreateResultFromPayloads()
        {
            var assetsPath = GetPayloadPath(UnityResDBPayloadDescriptor.AssetsFileName);
            var edgesPath = GetPayloadPath(UnityResDBPayloadDescriptor.EdgesFileName);
            var assets = UnityResDBStagedPayload.Describe(
                assetsPath,
                UnityResDBPayloadDescriptor.AssetsFileName);
            var edges = UnityResDBStagedPayload.Describe(
                edgesPath,
                UnityResDBPayloadDescriptor.EdgesFileName);
            if (assets.RecordCount != state.AssetCount || edges.RecordCount != state.EdgeCount)
            {
                throw new InvalidDataException("Staged payload counts changed after completion.");
            }

            return new UnityResDBStagedSnapshot(
                settings,
                store.Generation,
                store.StagingRoot,
                assetsPath,
                edgesPath,
                assets,
                edges);
        }

        private void RestorePhase()
        {
            switch (state.Phase)
            {
                case UnityResDBStagedBuildPhases.Enumerating:
                    Phase = UnityResDBSnapshotPhase.Enumerating;
                    break;
                case UnityResDBStagedBuildPhases.CandidatesReady:
                case UnityResDBStagedBuildPhases.Metadata:
                    Phase = UnityResDBSnapshotPhase.Metadata;
                    break;
                case UnityResDBStagedBuildPhases.AssetsReady:
                case UnityResDBStagedBuildPhases.Dependencies:
                    Phase = UnityResDBSnapshotPhase.Dependencies;
                    break;
                case UnityResDBStagedBuildPhases.Complete:
                    Phase = UnityResDBSnapshotPhase.Complete;
                    break;
                default:
                    throw new InvalidDataException("Staged build phase cannot be restored.");
            }
        }

        private void RecoverStagingShape()
        {
            UnityResDBStagedPayload.DeleteOrphanSegments(
                GetCandidateRunDirectory(),
                state.CandidateRunCount);
            UnityResDBStagedPayload.DeleteOrphanSegments(
                GetAssetSegmentDirectory(),
                state.AssetSegmentCount);
            UnityResDBStagedPayload.DeleteOrphanSegments(
                GetPathRunDirectory(),
                state.AssetSegmentCount);
            UnityResDBStagedPayload.DeleteOrphanSegments(
                GetEdgeSegmentDirectory(),
                state.EdgeSegmentCount);
            DeleteTemporaryFiles(store.StagingRoot);

            if (state.Phase == UnityResDBStagedBuildPhases.Enumerating)
            {
                DeleteIfExists(GetMergedCandidatePath());
            }

            if (state.Phase == UnityResDBStagedBuildPhases.CandidatesReady ||
                state.Phase == UnityResDBStagedBuildPhases.Metadata)
            {
                DeleteIfExists(GetPayloadPath(UnityResDBPayloadDescriptor.AssetsFileName));
                DeleteIfExists(GetGuidIndexPath());
            }

            if (state.Phase != UnityResDBStagedBuildPhases.Complete)
            {
                DeleteIfExists(GetPayloadPath(UnityResDBPayloadDescriptor.EdgesFileName));
            }
        }

        private void ChangePhase(UnityResDBSnapshotPhase phase)
        {
            Phase = phase;
            progressSink.PhaseChanged(phase);
        }

        private void CheckResource(string phase, string operation, bool force = false)
        {
            if (!force && lastResourceCheckUnit >= 0 &&
                ProcessedUnitCount - lastResourceCheckUnit < policy.MaintenanceAssetInterval)
            {
                return;
            }

            resourceGuard.Check(phase, operation);
            lastResourceCheckUnit = ProcessedUnitCount;
        }

        private string GetCandidateRunDirectory()
        {
            return Path.Combine(store.StagingRoot, "candidates", "runs");
        }

        private string GetMergedCandidatePath()
        {
            return Path.Combine(store.StagingRoot, "candidates", "merged.jsonl");
        }

        private string GetAssetSegmentDirectory()
        {
            return Path.Combine(store.StagingRoot, "assets", "segments");
        }

        private string GetAssetSegmentPath(int index)
        {
            return Path.Combine(
                GetAssetSegmentDirectory(),
                UnityResDBStagedPayload.FormatSegmentName(index));
        }

        private string GetPathRunDirectory()
        {
            return Path.Combine(store.StagingRoot, "paths", "runs");
        }

        private string GetPathRunPath(int index)
        {
            return Path.Combine(
                GetPathRunDirectory(),
                UnityResDBStagedPayload.FormatSegmentName(index));
        }

        private string GetEdgeSegmentDirectory()
        {
            return Path.Combine(store.StagingRoot, "edges", "segments");
        }

        private string GetEdgeSegmentPath(int index)
        {
            return Path.Combine(
                GetEdgeSegmentDirectory(),
                UnityResDBStagedPayload.FormatSegmentName(index));
        }

        private string GetPayloadPath(string fileName)
        {
            return Path.Combine(store.StagingRoot, "payload", fileName);
        }

        private string GetGuidIndexPath()
        {
            return Path.Combine(store.StagingRoot, "assets", "guid-index.bin");
        }

        private static StreamReader OpenReader(string path)
        {
            return new StreamReader(
                new FileStream(
                    path,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    65536,
                    FileOptions.SequentialScan),
                new UTF8Encoding(false, true),
                false,
                65536);
        }

        private static IEnumerable<string> ReadLines(StreamReader reader)
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                yield return line;
            }
        }

        private static string NormalizePath(string path)
        {
            return string.IsNullOrEmpty(path)
                ? string.Empty
                : path.Replace('\\', '/').Normalize(NormalizationForm.FormC);
        }

        private static void DeleteIfExists(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private static void DeleteTemporaryFiles(string root)
        {
            if (!Directory.Exists(root))
            {
                return;
            }

            foreach (var path in Directory.EnumerateFiles(root, ".tmp-*", SearchOption.AllDirectories))
            {
                File.Delete(path);
            }
        }

        private void DisposeTransient(bool deleteTemporary)
        {
            rootFileEnumerator?.Dispose();
            rootFileEnumerator = null;
            candidateReader?.Dispose();
            candidateReader = null;
            dependencyAssetReader?.Dispose();
            dependencyAssetReader = null;
            guidIndex?.Dispose();
            guidIndex = null;
            assetSegmentStream?.Dispose();
            assetSegmentStream = null;
            edgeSegmentStream?.Dispose();
            edgeSegmentStream = null;
            candidateBuffer.Clear();
            candidateBufferBytes = 0;
            pathBuffer.Clear();
            dependencyTargetBuffer.Clear();
            dependencyTargetBufferBytes = 0;
            dependencyPaths = null;
            dependencyPathIndex = 0;
            dependencySource = null;
            dependencyTargetRunCount = 0;
            dependencyTargetWorkRoot = null;
            if (deleteTemporary)
            {
                DeleteIfExists(assetSegmentTempPath);
                DeleteIfExists(edgeSegmentTempPath);
            }

            assetSegmentTempPath = null;
            edgeSegmentTempPath = null;
        }
    }
}
