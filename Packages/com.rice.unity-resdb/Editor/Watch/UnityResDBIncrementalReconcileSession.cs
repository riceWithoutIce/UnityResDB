using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal enum UnityResDBIncrementalReconcilePhase
    {
        ReadingFinalFacts,
        PreparingDependencyScan,
        ReadingDependencies,
        BuildingDelta,
        Complete,
        Failed
    }

    internal sealed class UnityResDBFinalAssetObservation
    {
        public UnityResDBFinalAssetObservation(
            string path,
            string guid,
            UnityResDBAssetRecord asset)
        {
            Path = path ?? throw new ArgumentNullException(nameof(path));
            Guid = guid;
            Asset = asset;
            if (Asset != null && !string.Equals(Asset.Guid, Guid, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Final asset observation GUID does not match its included Asset record.");
            }
        }

        public string Path { get; }

        public string Guid { get; }

        public UnityResDBAssetRecord Asset { get; }

        public bool Exists => Guid != null;

        public bool IsIncluded => Asset != null;
    }

    internal sealed class UnityResDBAssetFactReader
    {
        private readonly IUnityResDBAssetDatabase database;
        private readonly UnityResDBSettings settings;

        public UnityResDBAssetFactReader(
            UnityResDBSettings settings,
            IUnityResDBAssetDatabase database)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public UnityResDBFinalAssetObservation Read(string path)
        {
            path = NormalizePath(path);
            UnityResDBProtocol.RequireAssetPath(path, "final asset path");
            var guidValue = database.AssetPathToGuid(path);
            var guid = string.IsNullOrEmpty(guidValue)
                ? null
                : guidValue.ToLowerInvariant();
            if (guid != null && !UnityResDBSettings.IsUnityGuid(guid))
            {
                throw new InvalidDataException(
                    "AssetDatabase returned an invalid GUID for " + path + ".");
            }

            if (guid == null)
            {
                return new UnityResDBFinalAssetObservation(path, null, null);
            }

            var resolvedPath = NormalizePath(database.GuidToAssetPath(guid));
            if (!string.Equals(path, resolvedPath, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "AssetDatabase GUID/path round trip changed for " + path + ".");
            }

            if (database.IsValidFolder(path))
            {
                throw new InvalidDataException(
                    "Directory observations require bulk reconciliation: " + path + ".");
            }

            if (!settings.MayAffectIndexPath(path))
            {
                return new UnityResDBFinalAssetObservation(path, guid, null);
            }

            var mainType = database.GetMainAssetTypeAtPath(path);
            if (mainType == null)
            {
                throw new InvalidDataException(
                    "AssetDatabase returned no main type for existing asset " + path + ".");
            }

            var importerType = database.GetImporterType(path);
            if (importerType == null)
            {
                throw new InvalidDataException(
                    "AssetDatabase returned no importer type for " + path + ".");
            }

            var mainTypeId = UnityResDBSettings.GetTypeId(mainType);
            var importerTypeId = UnityResDBSettings.GetTypeId(importerType);
            if (!settings.Includes(path, mainTypeId, importerTypeId))
            {
                return new UnityResDBFinalAssetObservation(path, guid, null);
            }

            var mainAsset = database.LoadMainAssetAtPath(path);
            if (mainAsset == null)
            {
                throw new InvalidDataException(
                    "AssetDatabase returned no main asset for " + path + ".");
            }

            var labels = (database.GetLabels(mainAsset) ?? Array.Empty<string>())
                .Select(value => value == null
                    ? null
                    : value.Normalize(NormalizationForm.FormC))
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            if (labels.Any(string.IsNullOrEmpty) ||
                labels.Distinct(StringComparer.Ordinal).Count() != labels.Length)
            {
                throw new InvalidDataException(
                    "Asset labels are empty or duplicated for " + path + ".");
            }

            var asset = new UnityResDBAssetRecord(
                guid,
                path,
                path.ToLowerInvariant(),
                (mainAsset.name ?? string.Empty).Normalize(NormalizationForm.FormC),
                Path.GetExtension(path).ToLowerInvariant(),
                mainTypeId,
                importerTypeId,
                labels);
            UnityResDBProtocolRecordCodec.ValidateAsset(
                asset,
                UnityResDBCoverage.FromSettings(settings),
                "final asset");
            return new UnityResDBFinalAssetObservation(path, guid, asset);
        }

        public IReadOnlyList<string> ReadDependencyGuids(
            UnityResDBAssetRecord source,
            IReadOnlyDictionary<string, UnityResDBAssetRecord> finalAssetsByPath)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (finalAssetsByPath == null)
            {
                throw new ArgumentNullException(nameof(finalAssetsByPath));
            }

            var actualGuid = (database.AssetPathToGuid(source.Path) ?? string.Empty)
                .ToLowerInvariant();
            if (!string.Equals(actualGuid, source.Guid, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Asset identity changed before dependency extraction for " + source.Path + ".");
            }

            var dependencies = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var rawPath in database.GetDependencies(source.Path) ?? Array.Empty<string>())
            {
                var dependencyPath = NormalizePath(rawPath);
                if (string.Equals(dependencyPath, source.Path, StringComparison.Ordinal) ||
                    !finalAssetsByPath.TryGetValue(dependencyPath, out var target))
                {
                    continue;
                }

                if (string.Equals(source.Guid, target.Guid, StringComparison.Ordinal))
                {
                    throw new InvalidDataException(
                        "AssetDatabase returned a self dependency for " + source.Path + ".");
                }

                dependencies.Add(target.Guid);
            }

            return dependencies.ToArray();
        }

        private static string NormalizePath(string path)
        {
            return string.IsNullOrEmpty(path)
                ? string.Empty
                : path.Replace('\\', '/').Normalize(NormalizationForm.FormC);
        }
    }

    internal sealed class UnityResDBIncrementalReconcileSession
    {
        private readonly Dictionary<string, UnityResDBAssetRecord> baseByGuid;
        private readonly Dictionary<string, UnityResDBAssetRecord> baseByPath;
        private readonly Dictionary<string, SortedSet<string>> baseDependenciesByGuid;
        private readonly IReadOnlyList<UnityResDBCommittedChangeBatch> batches;
        private readonly UnityResDBCoverage coverage;
        private readonly UnityResDBAssetFactReader factReader;
        private readonly List<string> candidatePaths;
        private readonly Dictionary<string, UnityResDBFinalAssetObservation> observationsByPath;
        private readonly Dictionary<string, IReadOnlyList<string>> finalDependenciesByGuid;
        private readonly UnityResDBPublishedSnapshot publishedBase;

        private HashSet<string> affectedGuids;
        private List<UnityResDBAssetRecord> dependencySources;
        private Dictionary<string, UnityResDBAssetRecord> finalByGuid;
        private Dictionary<string, UnityResDBAssetRecord> finalByPath;
        private int pathIndex;
        private int sourceIndex;

        public UnityResDBIncrementalReconcileSession(
            UnityResDBSettings settings,
            IUnityResDBAssetDatabase database,
            UnityResDBPublishedSnapshot publishedBase,
            IReadOnlyList<UnityResDBCommittedChangeBatch> batches)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            this.publishedBase = publishedBase ??
                throw new ArgumentNullException(nameof(publishedBase));
            this.batches = batches ?? throw new ArgumentNullException(nameof(batches));
            if (batches.Count == 0)
            {
                throw new InvalidOperationException(
                    "Incremental reconcile requires at least one pending batch.");
            }

            coverage = UnityResDBCoverage.FromSettings(settings);
            factReader = new UnityResDBAssetFactReader(settings, database);
            baseByGuid = publishedBase.Assets.ToDictionary(
                asset => asset.Guid,
                StringComparer.Ordinal);
            baseByPath = publishedBase.Assets.ToDictionary(
                asset => asset.Path,
                StringComparer.Ordinal);
            baseDependenciesByGuid = publishedBase.Assets.ToDictionary(
                asset => asset.Guid,
                _ => new SortedSet<string>(StringComparer.Ordinal),
                StringComparer.Ordinal);
            foreach (var edge in publishedBase.DependencyEdges)
            {
                baseDependenciesByGuid[edge.SourceGuid].Add(edge.TargetGuid);
            }

            candidatePaths = CollectCandidatePaths(batches);
            observationsByPath = new Dictionary<string, UnityResDBFinalAssetObservation>(
                StringComparer.Ordinal);
            finalDependenciesByGuid = new Dictionary<string, IReadOnlyList<string>>(
                StringComparer.Ordinal);
            Phase = UnityResDBIncrementalReconcilePhase.ReadingFinalFacts;
        }

        public UnityResDBIncrementalReconcilePhase Phase { get; private set; }

        public bool IsComplete => Phase == UnityResDBIncrementalReconcilePhase.Complete;

        public bool IsFailed => Phase == UnityResDBIncrementalReconcilePhase.Failed;

        public string LastError { get; private set; }

        public long ProcessedUnitCount { get; private set; }

        public UnityResDBDelta Delta { get; private set; }

        public UnityResDBGraph FinalGraph { get; private set; }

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

            if (IsComplete || IsFailed)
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
                while (!IsComplete && !IsFailed && operations < maxOperations &&
                    stopwatch.Elapsed < budget);
            }
            catch (Exception exception)
            {
                LastError = exception.ToString();
                Phase = UnityResDBIncrementalReconcilePhase.Failed;
            }

            return IsComplete;
        }

        private void ProcessOneUnit()
        {
            switch (Phase)
            {
                case UnityResDBIncrementalReconcilePhase.ReadingFinalFacts:
                    ReadOneFinalFactOrAdvance();
                    return;
                case UnityResDBIncrementalReconcilePhase.PreparingDependencyScan:
                    PrepareDependencyScan();
                    return;
                case UnityResDBIncrementalReconcilePhase.ReadingDependencies:
                    ReadOneDependencySetOrAdvance();
                    return;
                case UnityResDBIncrementalReconcilePhase.BuildingDelta:
                    BuildDelta();
                    return;
                default:
                    throw new InvalidOperationException(
                        "Incremental reconcile phase cannot advance: " + Phase + ".");
            }
        }

        private void ReadOneFinalFactOrAdvance()
        {
            if (pathIndex >= candidatePaths.Count)
            {
                Phase = UnityResDBIncrementalReconcilePhase.PreparingDependencyScan;
                return;
            }

            var path = candidatePaths[pathIndex++];
            observationsByPath.Add(path, factReader.Read(path));
        }

        private void PrepareDependencyScan()
        {
            affectedGuids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var path in candidatePaths)
            {
                if (baseByPath.TryGetValue(path, out var baseAsset))
                {
                    affectedGuids.Add(baseAsset.Guid);
                }

                var observation = observationsByPath[path];
                if (observation.Guid != null)
                {
                    affectedGuids.Add(observation.Guid);
                }
            }

            var includedByGuid = new Dictionary<string, UnityResDBAssetRecord>(StringComparer.Ordinal);
            foreach (var observation in observationsByPath.Values)
            {
                if (!observation.IsIncluded)
                {
                    continue;
                }

                if (!includedByGuid.TryAdd(observation.Guid, observation.Asset))
                {
                    throw new InvalidDataException(
                        "Final AssetDatabase facts expose one GUID at multiple candidate paths.");
                }
            }

            finalByGuid = new Dictionary<string, UnityResDBAssetRecord>(
                baseByGuid,
                StringComparer.Ordinal);
            foreach (var guid in affectedGuids)
            {
                finalByGuid.Remove(guid);
            }

            foreach (var pair in includedByGuid)
            {
                finalByGuid.Add(pair.Key, pair.Value);
            }

            finalByPath = new Dictionary<string, UnityResDBAssetRecord>(StringComparer.Ordinal);
            foreach (var asset in finalByGuid.Values)
            {
                if (!finalByPath.TryAdd(asset.Path, asset))
                {
                    throw new InvalidDataException(
                        "Final AssetDatabase facts produce duplicate exact asset paths.");
                }
            }

            var hasNewGuid = includedByGuid.Keys.Any(guid => !baseByGuid.ContainsKey(guid));
            dependencySources = (hasNewGuid
                    ? finalByGuid.Values
                    : finalByGuid.Values.Where(asset => affectedGuids.Contains(asset.Guid)))
                .OrderBy(asset => asset.Guid, StringComparer.Ordinal)
                .ToList();
            sourceIndex = 0;
            Phase = UnityResDBIncrementalReconcilePhase.ReadingDependencies;
        }

        private void ReadOneDependencySetOrAdvance()
        {
            if (sourceIndex >= dependencySources.Count)
            {
                Phase = UnityResDBIncrementalReconcilePhase.BuildingDelta;
                return;
            }

            var source = dependencySources[sourceIndex++];
            finalDependenciesByGuid.Add(
                source.Guid,
                factReader.ReadDependencyGuids(source, finalByPath));
        }

        private void BuildDelta()
        {
            var operations = new List<IUnityResDBDeltaOperation>();
            foreach (var guid in affectedGuids.OrderBy(value => value, StringComparer.Ordinal))
            {
                var hasBase = baseByGuid.TryGetValue(guid, out var baseAsset);
                var hasFinal = finalByGuid.TryGetValue(guid, out var finalAsset);
                if (hasBase && !hasFinal)
                {
                    operations.Add(new UnityResDBDeleteAssetOperation(
                        guid,
                        baseAsset.Path,
                        DetermineDeleteReason(guid, baseAsset.Path)));
                    continue;
                }

                if (!hasFinal)
                {
                    continue;
                }

                var finalDependencies = finalDependenciesByGuid[guid];
                var baseDependencies = hasBase
                    ? baseDependenciesByGuid[guid]
                    : new SortedSet<string>(StringComparer.Ordinal);
                if (!hasBase ||
                    !UnityResDBProtocolRecordCodec.AssetEquals(baseAsset, finalAsset) ||
                    !baseDependencies.SetEquals(finalDependencies))
                {
                    operations.Add(new UnityResDBPutAssetOperation(
                        hasBase ? baseAsset.Path : null,
                        finalAsset,
                        finalDependencies));
                }
            }

            foreach (var source in dependencySources)
            {
                if (affectedGuids.Contains(source.Guid) ||
                    !baseByGuid.TryGetValue(source.Guid, out var baseAsset))
                {
                    continue;
                }

                var finalDependencies = finalDependenciesByGuid[source.Guid];
                if (!baseDependenciesByGuid[source.Guid].SetEquals(finalDependencies))
                {
                    operations.Add(new UnityResDBPutAssetOperation(
                        baseAsset.Path,
                        source,
                        finalDependencies));
                }
            }

            Delta = new UnityResDBDelta(operations);
            FinalGraph = UnityResDBGraphDeltaApplier.Apply(
                publishedBase.Assets,
                publishedBase.DependencyEdges,
                Delta,
                coverage);
            Phase = UnityResDBIncrementalReconcilePhase.Complete;
        }

        private string DetermineDeleteReason(string guid, string previousPath)
        {
            if (observationsByPath.TryGetValue(previousPath, out var replacement) &&
                replacement.IsIncluded &&
                !string.Equals(replacement.Guid, guid, StringComparison.Ordinal))
            {
                return UnityResDBDeleteReasons.GuidReplaced;
            }

            if (observationsByPath.Values.Any(observation =>
                observation.Exists &&
                !observation.IsIncluded &&
                string.Equals(observation.Guid, guid, StringComparison.Ordinal)))
            {
                return UnityResDBDeleteReasons.OutOfScope;
            }

            return UnityResDBDeleteReasons.Deleted;
        }

        private static List<string> CollectCandidatePaths(
            IEnumerable<UnityResDBCommittedChangeBatch> batches)
        {
            var paths = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var committed in batches)
            {
                if (committed?.Batch == null)
                {
                    throw new InvalidDataException("Pending change batch is null.");
                }

                foreach (var path in committed.Batch.Imported)
                {
                    paths.Add(path);
                }

                foreach (var path in committed.Batch.Deleted)
                {
                    paths.Add(path);
                }

                foreach (var move in committed.Batch.Moved)
                {
                    paths.Add(move.FromPath);
                    paths.Add(move.ToPath);
                }
            }

            return paths.ToList();
        }
    }
}
