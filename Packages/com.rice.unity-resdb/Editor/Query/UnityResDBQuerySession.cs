using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal static class UnityResDBProducerAvailability
    {
        public const string Online = "online";
        public const string Offline = "offline";
        public const string Unknown = "unknown";

        public static string Validate(string value)
        {
            if (value != Online && value != Offline && value != Unknown)
            {
                throw new ArgumentException(
                    "Producer availability must be online, offline, or unknown.",
                    nameof(value));
            }

            return value;
        }
    }

    internal static class UnityResDBQueryFreshnessValues
    {
        public const string Fresh = "fresh";
        public const string Building = "building";
        public const string Lagging = "lagging";
        public const string OfflineSnapshot = "offline_snapshot";
    }

    internal static class UnityResDBQueryFreshnessReasons
    {
        private static readonly string[] OrderedValues =
        {
            ProducerOffline,
            ProducerAvailabilityUnknown,
            ProducerBuilding,
            ProducerReconciling,
            ProducerStateChanged,
            SettingsMismatch,
            ProducerDirty,
            PendingChanges,
            ProducerFailed
        };

        public const string ProducerOffline = "producer_offline";
        public const string ProducerAvailabilityUnknown = "producer_availability_unknown";
        public const string ProducerBuilding = "producer_building";
        public const string ProducerReconciling = "producer_reconciling";
        public const string ProducerStateChanged = "producer_state_changed";
        public const string SettingsMismatch = "settings_mismatch";
        public const string ProducerDirty = "producer_dirty";
        public const string PendingChanges = "pending_changes";
        public const string ProducerFailed = "producer_failed";

        public static void ValidateOrdered(IList<string> reasons)
        {
            var previousOrder = -1;
            foreach (var reason in reasons)
            {
                var order = Array.IndexOf(OrderedValues, reason);
                if (order < 0 || order <= previousOrder)
                {
                    throw new InvalidDataException(
                        "Freshness reasons must be known, duplicate-free, and protocol ordered.");
                }

                previousOrder = order;
            }
        }
    }

    internal static class UnityResDBQueryOperations
    {
        public const string Search = "search";
        public const string Get = "get";
        public const string Dependencies = "dependencies";
        public const string References = "references";

        public static string ValidateCursorOperation(string value)
        {
            if (value != Search && value != Dependencies && value != References)
            {
                throw new InvalidDataException("Unsupported paged query operation: " + value + ".");
            }

            return value;
        }
    }

    internal sealed class UnityResDBQueryFreshness
    {
        public UnityResDBQueryFreshness(string value, IList<string> reasons)
        {
            if (value != UnityResDBQueryFreshnessValues.Fresh &&
                value != UnityResDBQueryFreshnessValues.Building &&
                value != UnityResDBQueryFreshnessValues.Lagging &&
                value != UnityResDBQueryFreshnessValues.OfflineSnapshot)
            {
                throw new ArgumentException("Unsupported query freshness: " + value + ".", nameof(value));
            }

            if (reasons == null)
            {
                throw new ArgumentNullException(nameof(reasons));
            }

            if (value == UnityResDBQueryFreshnessValues.Fresh && reasons.Count != 0)
            {
                throw new InvalidDataException("Fresh query state cannot contain freshness reasons.");
            }

            if (value != UnityResDBQueryFreshnessValues.Fresh && reasons.Count == 0)
            {
                throw new InvalidDataException("Non-fresh query state requires a freshness reason.");
            }

            UnityResDBQueryFreshnessReasons.ValidateOrdered(reasons);

            Value = value;
            Reasons = new ReadOnlyCollection<string>(new List<string>(reasons));
        }

        public string Value { get; }

        public IReadOnlyList<string> Reasons { get; }

        public bool IsFresh => Value == UnityResDBQueryFreshnessValues.Fresh;

        public static UnityResDBQueryFreshness Fresh()
        {
            return new UnityResDBQueryFreshness(
                UnityResDBQueryFreshnessValues.Fresh,
                Array.Empty<string>());
        }
    }

    internal sealed class UnityResDBFreshnessRequiredException : InvalidOperationException
    {
        public UnityResDBFreshnessRequiredException(UnityResDBQueryFreshness freshness)
            : base("Query requires fresh data, but the selected generation is " +
                   (freshness == null ? "unknown" : freshness.Value) + ".")
        {
            Freshness = freshness ?? throw new ArgumentNullException(nameof(freshness));
        }

        public UnityResDBQueryFreshness Freshness { get; }
    }

    internal sealed class UnityResDBInvalidCursorException : ArgumentException
    {
        public UnityResDBInvalidCursorException(string message)
            : base(message, "cursor")
        {
        }

        public UnityResDBInvalidCursorException(string message, Exception innerException)
            : base(message, "cursor", innerException)
        {
        }
    }

    internal sealed class UnityResDBQueryResponse<T>
    {
        public UnityResDBQueryResponse(
            UnityResDBQueryContext context,
            UnityResDBQueryFreshness freshness,
            IEnumerable<T> items,
            string nextCursor)
        {
            Context = context ?? throw new ArgumentNullException(nameof(context));
            var observedFreshness = freshness ?? throw new ArgumentNullException(nameof(freshness));
            Freshness = observedFreshness.Value;
            FreshnessReasons = new ReadOnlyCollection<string>(
                new List<string>(observedFreshness.Reasons));
            Items = new ReadOnlyCollection<T>(new List<T>(
                items ?? throw new ArgumentNullException(nameof(items))));
            NextCursor = nextCursor;
        }

        public UnityResDBQueryContext Context { get; }

        public string ProjectId => Context.ProjectId;

        public string InstanceId => Context.InstanceId;

        public string SettingsHash => Context.SettingsHash;

        public string Generation => Context.Generation;

        public long Sequence => Context.Sequence;

        public UnityResDBCoverage Coverage => Context.Coverage;

        public string Freshness { get; }

        public IReadOnlyList<string> FreshnessReasons { get; }

        public IReadOnlyList<T> Items { get; }

        public string NextCursor { get; }

        public bool Truncated => NextCursor != null;
    }

    internal static class UnityResDBQueryFreshnessEvaluator
    {
        public static UnityResDBQueryFreshness Evaluate(
            UnityResDBSettings settings,
            UnityResDBQueryContext context,
            UnityResDBProducerState producerState,
            bool producerStateStable,
            string producerAvailability)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (producerState == null)
            {
                throw new ArgumentNullException(nameof(producerState));
            }

            producerAvailability = UnityResDBProducerAvailability.Validate(producerAvailability);
            ValidateSelectedIdentity(settings, context, producerState);

            var reasons = new List<string>();
            if (producerAvailability == UnityResDBProducerAvailability.Offline)
            {
                reasons.Add(UnityResDBQueryFreshnessReasons.ProducerOffline);
            }
            else if (producerAvailability == UnityResDBProducerAvailability.Unknown)
            {
                reasons.Add(UnityResDBQueryFreshnessReasons.ProducerAvailabilityUnknown);
            }

            if (producerState.Phase == UnityResDBProducerPhases.Building)
            {
                reasons.Add(UnityResDBQueryFreshnessReasons.ProducerBuilding);
            }
            else if (producerState.Phase == UnityResDBProducerPhases.Reconciling)
            {
                reasons.Add(UnityResDBQueryFreshnessReasons.ProducerReconciling);
            }

            if (!producerStateStable)
            {
                reasons.Add(UnityResDBQueryFreshnessReasons.ProducerStateChanged);
            }

            if (!string.Equals(settings.SettingsHash, context.SettingsHash, StringComparison.Ordinal) ||
                !string.Equals(producerState.SettingsHash, context.SettingsHash, StringComparison.Ordinal) ||
                !string.Equals(settings.SettingsHash, producerState.SettingsHash, StringComparison.Ordinal))
            {
                reasons.Add(UnityResDBQueryFreshnessReasons.SettingsMismatch);
            }

            if (producerState.Dirty)
            {
                reasons.Add(UnityResDBQueryFreshnessReasons.ProducerDirty);
            }

            if (producerState.PendingCount > 0)
            {
                reasons.Add(UnityResDBQueryFreshnessReasons.PendingChanges);
            }

            if (producerState.Phase == UnityResDBProducerPhases.Failed)
            {
                reasons.Add(UnityResDBQueryFreshnessReasons.ProducerFailed);
            }

            string value;
            if (producerAvailability != UnityResDBProducerAvailability.Online)
            {
                value = UnityResDBQueryFreshnessValues.OfflineSnapshot;
            }
            else if (producerState.Phase == UnityResDBProducerPhases.Building ||
                     producerState.Phase == UnityResDBProducerPhases.Reconciling)
            {
                value = UnityResDBQueryFreshnessValues.Building;
            }
            else if (reasons.Count > 0 || producerState.Phase != UnityResDBProducerPhases.Ready)
            {
                value = UnityResDBQueryFreshnessValues.Lagging;
            }
            else
            {
                value = UnityResDBQueryFreshnessValues.Fresh;
            }

            return new UnityResDBQueryFreshness(value, reasons);
        }

        private static void ValidateSelectedIdentity(
            UnityResDBSettings settings,
            UnityResDBQueryContext context,
            UnityResDBProducerState producerState)
        {
            var active = producerState.Active;
            if (active == null)
            {
                throw new InvalidDataException(
                    "A published query session requires a non-null producer active pointer.");
            }

            if (!string.Equals(settings.ProjectId, context.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(settings.InstanceId, context.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(producerState.ProjectId, context.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(producerState.InstanceId, context.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(active.Generation, context.Generation, StringComparison.Ordinal) ||
                !string.Equals(active.SettingsHash, context.SettingsHash, StringComparison.Ordinal) ||
                active.ProducedSequence != context.Sequence)
            {
                throw new InvalidDataException(
                    "Producer state and query context do not describe the same active generation.");
            }
        }
    }

    internal static class UnityResDBQueryRequestIdentity
    {
        public static string ForSearch(string normalizedQuery)
        {
            return Hash(UnityResDBJson.Object(
                UnityResDBJson.Member("operation", UnityResDBQueryOperations.Search),
                UnityResDBJson.Member("query", normalizedQuery)));
        }

        public static string ForGraph(string operation, string guid, int maxDepth)
        {
            UnityResDBQueryOperations.ValidateCursorOperation(operation);
            if (operation == UnityResDBQueryOperations.Search)
            {
                throw new InvalidDataException("Search does not use a graph request identity.");
            }

            return Hash(UnityResDBJson.Object(
                UnityResDBJson.Member("guid", guid),
                UnityResDBJson.Member("max_depth", maxDepth),
                UnityResDBJson.Member("operation", operation)));
        }

        private static string Hash(IDictionary<string, object> value)
        {
            return UnityResDBJson.Sha256Hex(UnityResDBJson.Serialize(value));
        }
    }

    internal static class UnityResDBQueryCursorCodec
    {
        private const int CursorSchemaVersion = 1;
        private const int MaxCursorLength = 2048;

        public static string Create(
            UnityResDBQueryContext context,
            string operation,
            string requestHash,
            int offset)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            operation = UnityResDBQueryOperations.ValidateCursorOperation(operation);
            requestHash = UnityResDBProtocol.RequireSha256(requestHash, nameof(requestHash));
            if (offset < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(offset));
            }

            var payload = UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member("cursor_schema_version", CursorSchemaVersion),
                    UnityResDBJson.Member("operation", operation),
                    UnityResDBJson.Member("project_id", context.ProjectId),
                    UnityResDBJson.Member("instance_id", context.InstanceId),
                    UnityResDBJson.Member("settings_hash", context.SettingsHash),
                    UnityResDBJson.Member("generation", context.Generation),
                    UnityResDBJson.Member("sequence", context.Sequence),
                    UnityResDBJson.Member("request_hash", requestHash),
                    UnityResDBJson.Member("offset", offset)),
                appendLf: true);
            return Base64UrlEncode(payload) + "." + UnityResDBJson.Sha256Hex(payload);
        }

        public static int ReadOffset(
            string cursor,
            UnityResDBQueryContext context,
            string operation,
            string requestHash)
        {
            try
            {
                if (context == null)
                {
                    throw new ArgumentNullException(nameof(context));
                }

                operation = UnityResDBQueryOperations.ValidateCursorOperation(operation);
                requestHash = UnityResDBProtocol.RequireSha256(requestHash, nameof(requestHash));
                if (string.IsNullOrEmpty(cursor) || cursor.Length > MaxCursorLength)
                {
                    throw new InvalidDataException("Cursor is empty or exceeds the size limit.");
                }

                var separator = cursor.IndexOf('.');
                if (separator <= 0 || separator != cursor.LastIndexOf('.') ||
                    separator == cursor.Length - 1)
                {
                    throw new InvalidDataException("Cursor must contain one payload checksum separator.");
                }

                var encodedPayload = cursor.Substring(0, separator);
                var checksum = UnityResDBProtocol.RequireSha256(
                    cursor.Substring(separator + 1),
                    "query cursor checksum");
                var payload = Base64UrlDecode(encodedPayload);
                if (!string.Equals(
                    UnityResDBJson.Sha256Hex(payload),
                    checksum,
                    StringComparison.Ordinal))
                {
                    throw new InvalidDataException("Cursor checksum does not match its payload.");
                }

                var root = UnityResDBProtocol.ParseCanonicalObject(payload, "query cursor");
                UnityResDBJson.RequireExactMembers(
                    root,
                    "query cursor",
                    "cursor_schema_version",
                    "generation",
                    "instance_id",
                    "offset",
                    "operation",
                    "project_id",
                    "request_hash",
                    "sequence",
                    "settings_hash");
                UnityResDBProtocol.RequireConstant(
                    root,
                    "cursor_schema_version",
                    CursorSchemaVersion,
                    "query cursor");

                var actualOperation = UnityResDBJson.RequireString(
                    root, "operation", "query cursor");
                UnityResDBQueryOperations.ValidateCursorOperation(actualOperation);
                var actualProjectId = UnityResDBProtocol.RequireUuidV4(
                    root, "project_id", "query cursor");
                var actualInstanceId = UnityResDBProtocol.RequireSha256(
                    root, "instance_id", "query cursor");
                var actualSettingsHash = UnityResDBProtocol.RequireSha256(
                    root, "settings_hash", "query cursor");
                var actualGeneration = UnityResDBProtocol.RequireUuidV4(
                    root, "generation", "query cursor");
                var actualSequence = UnityResDBProtocol.RequireSafeInteger(
                    root, "sequence", "query cursor");
                var actualRequestHash = UnityResDBProtocol.RequireSha256(
                    root, "request_hash", "query cursor");
                var offset = UnityResDBProtocol.RequireSafeInteger(
                    root, "offset", "query cursor");

                if (!string.Equals(actualOperation, operation, StringComparison.Ordinal) ||
                    !string.Equals(actualProjectId, context.ProjectId, StringComparison.Ordinal) ||
                    !string.Equals(actualInstanceId, context.InstanceId, StringComparison.Ordinal) ||
                    !string.Equals(actualSettingsHash, context.SettingsHash, StringComparison.Ordinal) ||
                    !string.Equals(actualGeneration, context.Generation, StringComparison.Ordinal) ||
                    actualSequence != context.Sequence ||
                    !string.Equals(actualRequestHash, requestHash, StringComparison.Ordinal))
                {
                    throw new InvalidDataException(
                        "Cursor does not belong to this query operation and generation.");
                }

                if (offset < 1 || offset > int.MaxValue)
                {
                    throw new InvalidDataException("Cursor offset is outside the supported range.");
                }

                return (int)offset;
            }
            catch (UnityResDBInvalidCursorException)
            {
                throw;
            }
            catch (Exception exception) when (
                exception is ArgumentException ||
                exception is FormatException ||
                exception is InvalidDataException ||
                exception is OverflowException)
            {
                throw new UnityResDBInvalidCursorException(
                    "Cursor is malformed or does not match this query.",
                    exception);
            }
        }

        private static string Base64UrlEncode(byte[] value)
        {
            return Convert.ToBase64String(value)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }

        private static byte[] Base64UrlDecode(string value)
        {
            if (value.Length == 0 || value.Any(character =>
                !((character >= 'A' && character <= 'Z') ||
                  (character >= 'a' && character <= 'z') ||
                  (character >= '0' && character <= '9') ||
                  character == '-' || character == '_')))
            {
                throw new InvalidDataException("Cursor payload is not canonical base64url.");
            }

            var remainder = value.Length % 4;
            if (remainder == 1)
            {
                throw new InvalidDataException("Cursor payload has invalid base64url length.");
            }

            var base64 = value.Replace('-', '+').Replace('_', '/');
            if (remainder > 0)
            {
                base64 = base64.PadRight(base64.Length + (4 - remainder), '=');
            }

            var decoded = Convert.FromBase64String(base64);
            if (!string.Equals(Base64UrlEncode(decoded), value, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Cursor payload is not canonical base64url.");
            }

            return decoded;
        }
    }

    internal sealed class UnityResDBQuerySession
    {
        private readonly IUnityResDBReadIndex index;
        private readonly UnityResDBQueryContext context;

        public UnityResDBQuerySession(
            IUnityResDBReadIndex index,
            UnityResDBQueryFreshness freshness)
        {
            this.index = index ?? throw new ArgumentNullException(nameof(index));
            context = index.Context ?? throw new ArgumentException(
                "Read index must expose a query context.",
                nameof(index));
            Freshness = freshness ?? throw new ArgumentNullException(nameof(freshness));
        }

        public UnityResDBQueryContext Context => context;

        public UnityResDBQueryFreshness Freshness { get; }

        public static UnityResDBQuerySession OpenPublished(
            UnityResDBSettings settings,
            string producerAvailability,
            string resDbRootOverride = null,
            Func<string, byte[]> producerStateReader = null)
        {
            var snapshot = new UnityResDBPublishedSnapshotReader(
                settings,
                resDbRootOverride,
                producerStateReader).ReadActive();
            var readIndex = UnityResDBInMemoryReadIndex.FromPublishedSnapshot(snapshot);
            var freshness = UnityResDBQueryFreshnessEvaluator.Evaluate(
                settings,
                readIndex.Context,
                snapshot.ProducerState,
                snapshot.ProducerStateStable,
                producerAvailability);
            return new UnityResDBQuerySession(readIndex, freshness);
        }

        public UnityResDBQueryResponse<UnityResDBAssetRecord> Search(
            string query,
            int limit = UnityResDBQueryLimits.DefaultPageSize,
            string cursor = null,
            bool requireFresh = false)
        {
            UnityResDBQueryLimits.ValidatePage(0, limit);
            var normalizedQuery = UnityResDBQueryInput.NormalizeSearchQuery(query);
            var requestHash = UnityResDBQueryRequestIdentity.ForSearch(normalizedQuery);
            var offset = ReadOffset(cursor, UnityResDBQueryOperations.Search, requestHash);
            RequireFreshIfRequested(requireFresh);
            var page = index.Search(normalizedQuery, offset, limit);
            return CreatePagedResponse(page, UnityResDBQueryOperations.Search, requestHash);
        }

        public UnityResDBQueryResponse<UnityResDBAssetRecord> Get(
            string guid,
            bool requireFresh = false)
        {
            UnityResDBQueryInput.RequireGuid(guid);
            RequireFreshIfRequested(requireFresh);
            var result = index.Get(guid);
            RequireSessionContext(result.Context);
            var items = result.Found
                ? new[] { result.Asset }
                : Array.Empty<UnityResDBAssetRecord>();
            return new UnityResDBQueryResponse<UnityResDBAssetRecord>(
                Context,
                Freshness,
                items,
                null);
        }

        public UnityResDBQueryResponse<UnityResDBGraphResult> Dependencies(
            string guid,
            int maxDepth = 1,
            int limit = UnityResDBQueryLimits.DefaultPageSize,
            string cursor = null,
            bool requireFresh = false)
        {
            return Graph(
                UnityResDBQueryOperations.Dependencies,
                guid,
                maxDepth,
                limit,
                cursor,
                requireFresh);
        }

        public UnityResDBQueryResponse<UnityResDBGraphResult> References(
            string guid,
            int maxDepth = 1,
            int limit = UnityResDBQueryLimits.DefaultPageSize,
            string cursor = null,
            bool requireFresh = false)
        {
            return Graph(
                UnityResDBQueryOperations.References,
                guid,
                maxDepth,
                limit,
                cursor,
                requireFresh);
        }

        private UnityResDBQueryResponse<UnityResDBGraphResult> Graph(
            string operation,
            string guid,
            int maxDepth,
            int limit,
            string cursor,
            bool requireFresh)
        {
            UnityResDBQueryInput.RequireGuid(guid);
            UnityResDBQueryLimits.ValidateDepth(maxDepth);
            UnityResDBQueryLimits.ValidatePage(0, limit);
            var requestHash = UnityResDBQueryRequestIdentity.ForGraph(
                operation,
                guid,
                maxDepth);
            var offset = ReadOffset(cursor, operation, requestHash);
            RequireFreshIfRequested(requireFresh);
            var page = operation == UnityResDBQueryOperations.Dependencies
                ? index.Dependencies(guid, maxDepth, offset, limit)
                : index.References(guid, maxDepth, offset, limit);
            return CreatePagedResponse(page, operation, requestHash);
        }

        private UnityResDBQueryResponse<T> CreatePagedResponse<T>(
            UnityResDBQueryPage<T> page,
            string operation,
            string requestHash)
        {
            RequireSessionContext(page.Context);
            var nextCursor = page.NextOffset.HasValue
                ? UnityResDBQueryCursorCodec.Create(
                    Context,
                    operation,
                    requestHash,
                    page.NextOffset.Value)
                : null;
            return new UnityResDBQueryResponse<T>(
                Context,
                Freshness,
                page.Items,
                nextCursor);
        }

        private void RequireSessionContext(UnityResDBQueryContext returnedContext)
        {
            if (returnedContext == null ||
                !string.Equals(returnedContext.ProjectId, Context.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(returnedContext.InstanceId, Context.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(returnedContext.SettingsHash, Context.SettingsHash, StringComparison.Ordinal) ||
                !string.Equals(returnedContext.Generation, Context.Generation, StringComparison.Ordinal) ||
                returnedContext.Sequence != Context.Sequence)
            {
                throw new InvalidDataException(
                    "Read index returned a query context outside this session boundary.");
            }
        }

        private int ReadOffset(string cursor, string operation, string requestHash)
        {
            return cursor == null
                ? 0
                : UnityResDBQueryCursorCodec.ReadOffset(
                    cursor,
                    Context,
                    operation,
                    requestHash);
        }

        private void RequireFreshIfRequested(bool requireFresh)
        {
            if (requireFresh && !Freshness.IsFresh)
            {
                throw new UnityResDBFreshnessRequiredException(Freshness);
            }
        }
    }
}
