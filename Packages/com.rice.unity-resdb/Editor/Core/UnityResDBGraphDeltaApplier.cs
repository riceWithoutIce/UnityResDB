using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBGraph
    {
        public UnityResDBGraph(
            IList<UnityResDBAssetRecord> assets,
            IList<UnityResDBDependencyEdge> dependencyEdges)
        {
            Assets = new ReadOnlyCollection<UnityResDBAssetRecord>(
                new List<UnityResDBAssetRecord>(
                    assets ?? throw new ArgumentNullException(nameof(assets))));
            DependencyEdges = new ReadOnlyCollection<UnityResDBDependencyEdge>(
                new List<UnityResDBDependencyEdge>(
                    dependencyEdges ?? throw new ArgumentNullException(nameof(dependencyEdges))));
        }

        public IReadOnlyList<UnityResDBAssetRecord> Assets { get; }

        public IReadOnlyList<UnityResDBDependencyEdge> DependencyEdges { get; }
    }

    internal static class UnityResDBProtocolRecordCodec
    {
        public static UnityResDBAssetRecord ParseAsset(
            IDictionary<string, object> root,
            string context,
            UnityResDBCoverage coverage)
        {
            if (coverage == null)
            {
                throw new ArgumentNullException(nameof(coverage));
            }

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

        public static UnityResDBDependencyEdge ParseEdge(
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

        public static void ValidateAsset(
            UnityResDBAssetRecord asset,
            UnityResDBCoverage coverage,
            string context)
        {
            if (asset == null)
            {
                throw new InvalidDataException(context + " is null.");
            }

            var parsed = ParseAsset(asset.ToJsonObject(), context, coverage);
            if (!UnityResDBJson.Serialize(parsed.ToJsonObject())
                .SequenceEqual(UnityResDBJson.Serialize(asset.ToJsonObject())))
            {
                throw new InvalidDataException(context + " is not canonical.");
            }
        }

        public static void ValidateGraph(
            IList<UnityResDBAssetRecord> assets,
            IList<UnityResDBDependencyEdge> edges,
            UnityResDBCoverage coverage)
        {
            if (assets == null)
            {
                throw new ArgumentNullException(nameof(assets));
            }

            if (edges == null)
            {
                throw new ArgumentNullException(nameof(edges));
            }

            var guids = new HashSet<string>(StringComparer.Ordinal);
            var paths = new HashSet<string>(StringComparer.Ordinal);
            string previousGuid = null;
            foreach (var asset in assets)
            {
                ValidateAsset(asset, coverage, "graph asset");
                if ((previousGuid != null && string.CompareOrdinal(previousGuid, asset.Guid) >= 0) ||
                    !guids.Add(asset.Guid) ||
                    !paths.Add(asset.Path))
                {
                    throw new InvalidDataException(
                        "Graph assets are not strictly GUID-ordered with unique paths.");
                }

                previousGuid = asset.Guid;
            }

            UnityResDBDependencyEdge previousEdge = null;
            foreach (var edge in edges)
            {
                if (edge == null ||
                    !guids.Contains(edge.SourceGuid) ||
                    !guids.Contains(edge.TargetGuid) ||
                    string.Equals(edge.SourceGuid, edge.TargetGuid, StringComparison.Ordinal) ||
                    !string.Equals(
                        edge.RelationKind,
                        "asset_database_direct",
                        StringComparison.Ordinal) ||
                    (previousEdge != null && CompareEdges(previousEdge, edge) >= 0))
                {
                    throw new InvalidDataException(
                        "Graph dependency edges are invalid, dangling, self-referential, or unordered.");
                }

                previousEdge = edge;
            }
        }

        public static int CompareEdges(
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

        public static bool AssetEquals(
            UnityResDBAssetRecord left,
            UnityResDBAssetRecord right)
        {
            return ReferenceEquals(left, right) ||
                (left != null && right != null &&
                    UnityResDBJson.Serialize(left.ToJsonObject())
                        .SequenceEqual(UnityResDBJson.Serialize(right.ToJsonObject())));
        }
    }

    internal static class UnityResDBGraphDeltaApplier
    {
        public static UnityResDBGraph Apply(
            IReadOnlyList<UnityResDBAssetRecord> baseAssets,
            IReadOnlyList<UnityResDBDependencyEdge> baseEdges,
            UnityResDBDelta delta,
            UnityResDBCoverage coverage)
        {
            if (baseAssets == null)
            {
                throw new ArgumentNullException(nameof(baseAssets));
            }

            if (baseEdges == null)
            {
                throw new ArgumentNullException(nameof(baseEdges));
            }

            if (delta == null)
            {
                throw new ArgumentNullException(nameof(delta));
            }

            if (coverage == null)
            {
                throw new ArgumentNullException(nameof(coverage));
            }

            var baseAssetList = baseAssets.ToList();
            var baseEdgeList = baseEdges.ToList();
            UnityResDBProtocolRecordCodec.ValidateGraph(baseAssetList, baseEdgeList, coverage);
            var baseByGuid = baseAssetList.ToDictionary(asset => asset.Guid, StringComparer.Ordinal);

            foreach (var operation in delta.Operations)
            {
                if (operation is UnityResDBPutAssetOperation put)
                {
                    UnityResDBProtocolRecordCodec.ValidateAsset(
                        put.Asset,
                        coverage,
                        "put_asset.asset");
                    var exists = baseByGuid.TryGetValue(put.AffectedGuid, out var previous);
                    if (put.PreviousPath == null)
                    {
                        if (exists)
                        {
                            throw new InvalidDataException(
                                "put_asset previous_path=null requires an absent base GUID.");
                        }
                    }
                    else if (!exists || !string.Equals(
                        previous.Path,
                        put.PreviousPath,
                        StringComparison.Ordinal))
                    {
                        throw new InvalidDataException(
                            "put_asset previous_path does not match the unchanged base graph.");
                    }
                }
                else if (operation is UnityResDBDeleteAssetOperation delete)
                {
                    if (!baseByGuid.TryGetValue(delete.Guid, out var previous) ||
                        !string.Equals(
                            previous.Path,
                            delete.PreviousPath,
                            StringComparison.Ordinal))
                    {
                        throw new InvalidDataException(
                            "delete_asset does not match the unchanged base graph.");
                    }
                }
                else
                {
                    throw new InvalidDataException("Unsupported delta operation type.");
                }
            }

            var finalByGuid = new Dictionary<string, UnityResDBAssetRecord>(
                baseByGuid,
                StringComparer.Ordinal);
            var deletedGuids = new HashSet<string>(StringComparer.Ordinal);
            var putByGuid = new Dictionary<string, UnityResDBPutAssetOperation>(StringComparer.Ordinal);
            foreach (var operation in delta.Operations)
            {
                if (operation is UnityResDBDeleteAssetOperation delete)
                {
                    finalByGuid.Remove(delete.Guid);
                    deletedGuids.Add(delete.Guid);
                }
                else
                {
                    var put = (UnityResDBPutAssetOperation)operation;
                    finalByGuid[put.AffectedGuid] = put.Asset;
                    putByGuid.Add(put.AffectedGuid, put);
                }
            }

            var finalAssets = finalByGuid.Values
                .OrderBy(asset => asset.Guid, StringComparer.Ordinal)
                .ToList();
            var finalPaths = new HashSet<string>(StringComparer.Ordinal);
            foreach (var asset in finalAssets)
            {
                if (!finalPaths.Add(asset.Path))
                {
                    throw new InvalidDataException(
                        "Delta final graph contains duplicate exact asset paths.");
                }
            }

            var finalEdges = baseEdgeList
                .Where(edge =>
                    !deletedGuids.Contains(edge.SourceGuid) &&
                    !deletedGuids.Contains(edge.TargetGuid) &&
                    !putByGuid.ContainsKey(edge.SourceGuid))
                .ToList();
            foreach (var put in putByGuid.Values)
            {
                foreach (var targetGuid in put.DirectDependencyGuids)
                {
                    if (!finalByGuid.ContainsKey(targetGuid))
                    {
                        throw new InvalidDataException(
                            "put_asset contains a dependency absent from the final graph.");
                    }

                    finalEdges.Add(new UnityResDBDependencyEdge(put.AffectedGuid, targetGuid));
                }
            }

            finalEdges.Sort(UnityResDBProtocolRecordCodec.CompareEdges);
            UnityResDBProtocolRecordCodec.ValidateGraph(finalAssets, finalEdges, coverage);
            return new UnityResDBGraph(finalAssets, finalEdges);
        }
    }
}
