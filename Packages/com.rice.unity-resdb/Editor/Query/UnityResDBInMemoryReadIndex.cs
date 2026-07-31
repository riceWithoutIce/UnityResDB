using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBInMemoryReadIndex : IUnityResDBReadIndex
    {
        private readonly List<UnityResDBAssetRecord> assets;
        private readonly Dictionary<string, UnityResDBAssetRecord> assetsByGuid;
        private readonly Dictionary<string, List<string>> dependenciesByGuid;
        private readonly Dictionary<string, List<string>> referencesByGuid;
        private readonly Dictionary<string, string> searchableNamesByGuid;

        private UnityResDBInMemoryReadIndex(
            UnityResDBQueryContext context,
            IReadOnlyList<UnityResDBAssetRecord> sourceAssets,
            IReadOnlyList<UnityResDBDependencyEdge> sourceEdges)
        {
            Context = context ?? throw new ArgumentNullException(nameof(context));
            if (sourceAssets == null)
            {
                throw new ArgumentNullException(nameof(sourceAssets));
            }

            if (sourceEdges == null)
            {
                throw new ArgumentNullException(nameof(sourceEdges));
            }

            assets = new List<UnityResDBAssetRecord>(sourceAssets.Count);
            assetsByGuid = new Dictionary<string, UnityResDBAssetRecord>(StringComparer.Ordinal);
            dependenciesByGuid = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            referencesByGuid = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            searchableNamesByGuid = new Dictionary<string, string>(StringComparer.Ordinal);
            var paths = new HashSet<string>(StringComparer.Ordinal);

            foreach (var asset in sourceAssets)
            {
                ValidateAsset(asset);
                if (!assetsByGuid.TryAdd(asset.Guid, asset))
                {
                    throw new InvalidDataException("Query snapshot contains duplicate asset GUID: " + asset.Guid + ".");
                }

                if (!paths.Add(asset.Path))
                {
                    throw new InvalidDataException("Query snapshot contains duplicate asset path: " + asset.Path + ".");
                }

                assets.Add(asset);
                dependenciesByGuid.Add(asset.Guid, new List<string>());
                referencesByGuid.Add(asset.Guid, new List<string>());
                searchableNamesByGuid.Add(asset.Guid, NormalizeSearchText(asset.Name));
            }

            var edgeKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var edge in sourceEdges)
            {
                if (edge == null)
                {
                    throw new InvalidDataException("Query snapshot contains a null dependency edge.");
                }

                if (!UnityResDBSettings.IsUnityGuid(edge.SourceGuid) ||
                    !UnityResDBSettings.IsUnityGuid(edge.TargetGuid))
                {
                    throw new InvalidDataException(
                        "Query snapshot contains a dependency edge with an invalid GUID.");
                }

                if (!assetsByGuid.ContainsKey(edge.SourceGuid) ||
                    !assetsByGuid.ContainsKey(edge.TargetGuid))
                {
                    throw new InvalidDataException(
                        "Query snapshot contains a dependency edge with an unknown endpoint.");
                }

                if (string.Equals(edge.SourceGuid, edge.TargetGuid, StringComparison.Ordinal))
                {
                    throw new InvalidDataException("Query snapshot contains a self dependency edge.");
                }

                var edgeKey = edge.SourceGuid + "\0" + edge.TargetGuid;
                if (!edgeKeys.Add(edgeKey))
                {
                    throw new InvalidDataException("Query snapshot contains a duplicate dependency edge.");
                }

                dependenciesByGuid[edge.SourceGuid].Add(edge.TargetGuid);
                referencesByGuid[edge.TargetGuid].Add(edge.SourceGuid);
            }

            assets.Sort(CompareAssets);
            foreach (var adjacent in dependenciesByGuid.Values)
            {
                adjacent.Sort(StringComparer.Ordinal);
            }

            foreach (var adjacent in referencesByGuid.Values)
            {
                adjacent.Sort(StringComparer.Ordinal);
            }
        }

        public UnityResDBQueryContext Context { get; }

        public static UnityResDBInMemoryReadIndex FromSnapshot(
            UnityResDBSnapshot snapshot,
            string generation)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            return new UnityResDBInMemoryReadIndex(
                UnityResDBQueryContext.FromSettings(snapshot.Settings, generation, 0),
                snapshot.Assets,
                snapshot.DependencyEdges);
        }

        public static UnityResDBInMemoryReadIndex FromPublishedSnapshot(
            UnityResDBPublishedSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            return new UnityResDBInMemoryReadIndex(
                UnityResDBQueryContext.FromManifest(snapshot.Manifest, snapshot.Sequence),
                snapshot.Assets,
                snapshot.DependencyEdges);
        }

        public UnityResDBQueryPage<UnityResDBAssetRecord> Search(
            string query,
            int offset = 0,
            int limit = UnityResDBQueryLimits.DefaultPageSize)
        {
            UnityResDBQueryLimits.ValidatePage(offset, limit);
            var normalizedQuery = UnityResDBQueryInput.NormalizeSearchQuery(query);

            var matches = new List<UnityResDBAssetRecord>();
            foreach (var asset in assets)
            {
                if (asset.NormalizedPath.IndexOf(normalizedQuery, StringComparison.Ordinal) >= 0 ||
                    searchableNamesByGuid[asset.Guid].IndexOf(normalizedQuery, StringComparison.Ordinal) >= 0)
                {
                    matches.Add(asset);
                }
            }

            return Slice(matches, offset, limit);
        }

        public UnityResDBGetResult Get(string guid)
        {
            UnityResDBQueryInput.RequireGuid(guid);
            assetsByGuid.TryGetValue(guid, out var asset);
            return new UnityResDBGetResult(Context, asset);
        }

        public UnityResDBQueryPage<UnityResDBGraphResult> Dependencies(
            string guid,
            int maxDepth = 1,
            int offset = 0,
            int limit = UnityResDBQueryLimits.DefaultPageSize)
        {
            return Traverse(guid, maxDepth, offset, limit, dependenciesByGuid);
        }

        public UnityResDBQueryPage<UnityResDBGraphResult> References(
            string guid,
            int maxDepth = 1,
            int offset = 0,
            int limit = UnityResDBQueryLimits.DefaultPageSize)
        {
            return Traverse(guid, maxDepth, offset, limit, referencesByGuid);
        }

        private UnityResDBQueryPage<UnityResDBGraphResult> Traverse(
            string guid,
            int maxDepth,
            int offset,
            int limit,
            IDictionary<string, List<string>> adjacency)
        {
            UnityResDBQueryInput.RequireGuid(guid);
            UnityResDBQueryLimits.ValidateDepth(maxDepth);
            UnityResDBQueryLimits.ValidatePage(offset, limit);
            if (!assetsByGuid.ContainsKey(guid))
            {
                throw new KeyNotFoundException("Asset is not present in this query session: " + guid + ".");
            }

            var depths = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { guid, 0 }
            };
            var pending = new Queue<string>();
            pending.Enqueue(guid);
            while (pending.Count > 0)
            {
                var currentGuid = pending.Dequeue();
                var currentDepth = depths[currentGuid];
                if (currentDepth >= maxDepth)
                {
                    continue;
                }

                foreach (var adjacentGuid in adjacency[currentGuid])
                {
                    if (depths.ContainsKey(adjacentGuid))
                    {
                        continue;
                    }

                    depths.Add(adjacentGuid, currentDepth + 1);
                    pending.Enqueue(adjacentGuid);
                }
            }

            var results = new List<UnityResDBGraphResult>(depths.Count - 1);
            foreach (var pair in depths)
            {
                if (!string.Equals(pair.Key, guid, StringComparison.Ordinal))
                {
                    results.Add(new UnityResDBGraphResult(assetsByGuid[pair.Key], pair.Value));
                }
            }

            results.Sort(CompareGraphResults);
            return Slice(results, offset, limit);
        }

        private UnityResDBQueryPage<T> Slice<T>(IList<T> sortedItems, int offset, int limit)
        {
            var available = Math.Max(0, sortedItems.Count - offset);
            var count = Math.Min(limit, available);
            var pageItems = new List<T>(count);
            for (var index = 0; index < count; index++)
            {
                pageItems.Add(sortedItems[offset + index]);
            }

            var consumed = offset + count;
            var nextOffset = consumed < sortedItems.Count ? (int?)consumed : null;
            return new UnityResDBQueryPage<T>(Context, pageItems, offset, limit, nextOffset);
        }

        private static void ValidateAsset(UnityResDBAssetRecord asset)
        {
            if (asset == null)
            {
                throw new InvalidDataException("Query snapshot contains a null asset record.");
            }

            if (!UnityResDBSettings.IsUnityGuid(asset.Guid))
            {
                throw new InvalidDataException("Query snapshot contains an invalid asset GUID.");
            }

            UnityResDBProtocol.RequireAssetPath(asset.Path, "query.asset.path");
            var expectedNormalizedPath = asset.Path
                .Normalize(NormalizationForm.FormC)
                .ToLowerInvariant();
            if (!string.Equals(asset.NormalizedPath, expectedNormalizedPath, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Query snapshot asset normalized_path does not match its path: " + asset.Guid + ".");
            }

            if (asset.Name == null)
            {
                throw new InvalidDataException("Query snapshot asset name must not be null.");
            }
        }

        private static string NormalizeSearchText(string value)
        {
            return value == null
                ? string.Empty
                : value.Normalize(NormalizationForm.FormC).ToLowerInvariant();
        }

        private static int CompareAssets(UnityResDBAssetRecord left, UnityResDBAssetRecord right)
        {
            var normalizedPath = string.CompareOrdinal(left.NormalizedPath, right.NormalizedPath);
            if (normalizedPath != 0)
            {
                return normalizedPath;
            }

            var path = string.CompareOrdinal(left.Path, right.Path);
            return path != 0 ? path : string.CompareOrdinal(left.Guid, right.Guid);
        }

        private static int CompareGraphResults(UnityResDBGraphResult left, UnityResDBGraphResult right)
        {
            var depth = left.Depth.CompareTo(right.Depth);
            return depth != 0 ? depth : CompareAssets(left.Asset, right.Asset);
        }
    }
}
