using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal static class UnityResDBQueryLimits
    {
        public const int DefaultPageSize = 50;
        public const int MaxPageSize = 200;
        public const int MaxDepth = 32;

        public static void ValidatePage(int offset, int limit)
        {
            if (offset < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(offset), "Query offset must be non-negative.");
            }

            if (limit < 1 || limit > MaxPageSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(limit),
                    "Query limit must be between 1 and " + MaxPageSize + ".");
            }
        }

        public static void ValidateDepth(int maxDepth)
        {
            if (maxDepth < 1 || maxDepth > MaxDepth)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxDepth),
                    "Query max_depth must be between 1 and " + MaxDepth + ".");
            }
        }
    }

    internal static class UnityResDBQueryInput
    {
        public static string NormalizeSearchQuery(string value)
        {
            var normalized = value == null
                ? string.Empty
                : value.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant();
            if (normalized.Length == 0)
            {
                throw new ArgumentException(
                    "Search query must not be empty or whitespace.",
                    nameof(value));
            }

            return normalized;
        }

        public static string RequireGuid(string value)
        {
            if (!UnityResDBSettings.IsUnityGuid(value))
            {
                throw new ArgumentException(
                    "Asset GUID must be exactly 32 lowercase hexadecimal characters.",
                    nameof(value));
            }

            return value;
        }
    }

    internal sealed class UnityResDBQueryContext
    {
        private UnityResDBQueryContext(
            string projectId,
            string instanceId,
            string settingsHash,
            string generation,
            long sequence,
            UnityResDBCoverage coverage)
        {
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, "query.project_id");
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, "query.instance_id");
            SettingsHash = UnityResDBProtocol.RequireSha256(settingsHash, "query.settings_hash");
            Generation = UnityResDBProtocol.RequireUuidV4(generation, "query.generation");
            if (sequence < 0 || sequence > UnityResDBProtocol.MaxSafeInteger)
            {
                throw new InvalidDataException("query.sequence is outside the protocol safe-integer range.");
            }

            Coverage = coverage ?? throw new ArgumentNullException(nameof(coverage));
            if (!string.Equals(Coverage.ComputeSettingsHash(), SettingsHash, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Query coverage does not reproduce query.settings_hash.");
            }

            Sequence = sequence;
        }

        public string ProjectId { get; }

        public string InstanceId { get; }

        public string SettingsHash { get; }

        public string Generation { get; }

        public long Sequence { get; }

        public UnityResDBCoverage Coverage { get; }

        public static UnityResDBQueryContext FromSettings(
            UnityResDBSettings settings,
            string generation,
            long sequence)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return new UnityResDBQueryContext(
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                generation,
                sequence,
                UnityResDBCoverage.FromSettings(settings));
        }

        public static UnityResDBQueryContext FromManifest(UnityResDBSnapshotManifest manifest)
        {
            return FromManifest(manifest, 0);
        }

        public static UnityResDBQueryContext FromManifest(
            UnityResDBSnapshotManifest manifest,
            long sequence)
        {
            if (manifest == null)
            {
                throw new ArgumentNullException(nameof(manifest));
            }

            return new UnityResDBQueryContext(
                manifest.ProjectId,
                manifest.InstanceId,
                manifest.SettingsHash,
                manifest.Generation,
                sequence,
                manifest.Coverage);
        }
    }

    internal sealed class UnityResDBQueryPage<T>
    {
        public UnityResDBQueryPage(
            UnityResDBQueryContext context,
            IList<T> items,
            int offset,
            int limit,
            int? nextOffset)
        {
            Context = context ?? throw new ArgumentNullException(nameof(context));
            Items = new ReadOnlyCollection<T>(new List<T>(
                items ?? throw new ArgumentNullException(nameof(items))));
            Offset = offset;
            Limit = limit;
            NextOffset = nextOffset;
        }

        public UnityResDBQueryContext Context { get; }

        public IReadOnlyList<T> Items { get; }

        public int Offset { get; }

        public int Limit { get; }

        public int? NextOffset { get; }

        public bool HasMore => NextOffset.HasValue;
    }

    internal sealed class UnityResDBGetResult
    {
        public UnityResDBGetResult(
            UnityResDBQueryContext context,
            UnityResDBAssetRecord asset)
        {
            Context = context ?? throw new ArgumentNullException(nameof(context));
            Asset = asset;
        }

        public UnityResDBQueryContext Context { get; }

        public UnityResDBAssetRecord Asset { get; }

        public bool Found => Asset != null;
    }

    internal sealed class UnityResDBGraphResult
    {
        public UnityResDBGraphResult(UnityResDBAssetRecord asset, int depth)
        {
            Asset = asset ?? throw new ArgumentNullException(nameof(asset));
            if (depth < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(depth));
            }

            Depth = depth;
        }

        public UnityResDBAssetRecord Asset { get; }

        public int Depth { get; }
    }

    internal interface IUnityResDBReadIndex
    {
        UnityResDBQueryContext Context { get; }

        UnityResDBQueryPage<UnityResDBAssetRecord> Search(
            string query,
            int offset = 0,
            int limit = UnityResDBQueryLimits.DefaultPageSize);

        UnityResDBGetResult Get(string guid);

        UnityResDBQueryPage<UnityResDBGraphResult> Dependencies(
            string guid,
            int maxDepth = 1,
            int offset = 0,
            int limit = UnityResDBQueryLimits.DefaultPageSize);

        UnityResDBQueryPage<UnityResDBGraphResult> References(
            string guid,
            int maxDepth = 1,
            int offset = 0,
            int limit = UnityResDBQueryLimits.DefaultPageSize);
    }
}
