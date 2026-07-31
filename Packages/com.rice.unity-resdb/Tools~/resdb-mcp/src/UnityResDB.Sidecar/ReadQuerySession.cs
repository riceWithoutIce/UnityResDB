using System.Collections.ObjectModel;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar;

internal static class ReadQueryFreshnessValues
{
    public const string Fresh = "fresh";
    public const string Building = "building";
    public const string Lagging = "lagging";
    public const string OfflineSnapshot = "offline_snapshot";
}

internal static class ReadQueryFreshnessReasons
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

internal static class ReadQueryOperations
{
    public const string Search = "search";
    public const string Get = "get";
    public const string Dependencies = "dependencies";
    public const string References = "references";

    public static string ValidatePaged(string value)
    {
        if (value != Search && value != Dependencies && value != References)
        {
            throw new InvalidDataException(
                "Unsupported paged query operation: " + value + ".");
        }

        return value;
    }
}

internal sealed class ReadQueryFreshness
{
    public ReadQueryFreshness(string value, IList<string> reasons)
    {
        if (value != ReadQueryFreshnessValues.Fresh &&
            value != ReadQueryFreshnessValues.Building &&
            value != ReadQueryFreshnessValues.Lagging &&
            value != ReadQueryFreshnessValues.OfflineSnapshot)
        {
            throw new ArgumentException(
                "Unsupported query freshness: " + value + ".",
                nameof(value));
        }

        ArgumentNullException.ThrowIfNull(reasons);
        if (value == ReadQueryFreshnessValues.Fresh && reasons.Count != 0)
        {
            throw new InvalidDataException(
                "Fresh query state cannot contain freshness reasons.");
        }

        if (value != ReadQueryFreshnessValues.Fresh && reasons.Count == 0)
        {
            throw new InvalidDataException(
                "Non-fresh query state requires a freshness reason.");
        }

        ReadQueryFreshnessReasons.ValidateOrdered(reasons);
        Value = value;
        Reasons = new ReadOnlyCollection<string>(new List<string>(reasons));
    }

    public string Value { get; }

    public IReadOnlyList<string> Reasons { get; }

    public bool IsFresh => Value == ReadQueryFreshnessValues.Fresh;

    public static ReadQueryFreshness Fresh()
    {
        return new ReadQueryFreshness(
            ReadQueryFreshnessValues.Fresh,
            Array.Empty<string>());
    }

    public static ReadQueryFreshness ProducerAvailabilityUnknown()
    {
        return new ReadQueryFreshness(
            ReadQueryFreshnessValues.OfflineSnapshot,
            new[] { ReadQueryFreshnessReasons.ProducerAvailabilityUnknown });
    }
}

internal sealed class ReadFreshnessRequiredException : InvalidOperationException
{
    public ReadFreshnessRequiredException(ReadQueryFreshness freshness)
        : base("Query requires fresh data, but the selected generation is " +
               (freshness == null ? "unknown" : freshness.Value) + ".")
    {
        Freshness = freshness ?? throw new ArgumentNullException(nameof(freshness));
    }

    public ReadQueryFreshness Freshness { get; }
}

internal sealed class ReadInvalidCursorException : ArgumentException
{
    public ReadInvalidCursorException(string message, Exception innerException)
        : base(message, "cursor", innerException)
    {
    }
}

internal sealed class ReadQueryResponse<T>
{
    public ReadQueryResponse(
        ReadQueryContext context,
        ReadQueryFreshness freshness,
        IEnumerable<T> items,
        string? nextCursor)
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

    public ReadQueryContext Context { get; }

    public string ProjectId => Context.ProjectId;

    public string InstanceId => Context.InstanceId;

    public string SettingsHash => Context.SettingsHash;

    public string Generation => Context.Generation;

    public long Sequence => Context.Sequence;

    public CoverageContract Coverage => Context.Coverage;

    public string Freshness { get; }

    public IReadOnlyList<string> FreshnessReasons { get; }

    public IReadOnlyList<T> Items { get; }

    public string? NextCursor { get; }

    public bool Truncated => NextCursor != null;
}

internal static class ReadQueryRequestIdentity
{
    public static string ForSearch(string normalizedQuery)
    {
        return Hash(UnityResDBJson.Object(
            UnityResDBJson.Member("operation", ReadQueryOperations.Search),
            UnityResDBJson.Member("query", normalizedQuery)));
    }

    public static string ForGraph(string operation, string guid, int maxDepth)
    {
        ReadQueryOperations.ValidatePaged(operation);
        if (operation == ReadQueryOperations.Search)
        {
            throw new InvalidDataException(
                "Search does not use a graph request identity.");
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

internal static class ReadQueryCursorCodec
{
    private const int CursorSchemaVersion = 1;
    private const int MaxCursorLength = 2048;

    public static string Create(
        ReadQueryContext context,
        string operation,
        string requestHash,
        int offset)
    {
        ArgumentNullException.ThrowIfNull(context);
        operation = ReadQueryOperations.ValidatePaged(operation);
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
        ReadQueryContext context,
        string operation,
        string requestHash)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(context);
            operation = ReadQueryOperations.ValidatePaged(operation);
            requestHash = UnityResDBProtocol.RequireSha256(requestHash, nameof(requestHash));
            if (string.IsNullOrEmpty(cursor) || cursor.Length > MaxCursorLength)
            {
                throw new InvalidDataException(
                    "Cursor is empty or exceeds the size limit.");
            }

            var separator = cursor.IndexOf('.');
            if (separator <= 0 || separator != cursor.LastIndexOf('.') ||
                separator == cursor.Length - 1)
            {
                throw new InvalidDataException(
                    "Cursor must contain one payload checksum separator.");
            }

            var encodedPayload = cursor[..separator];
            var checksum = UnityResDBProtocol.RequireSha256(
                cursor[(separator + 1)..],
                "query cursor checksum");
            var payload = Base64UrlDecode(encodedPayload);
            if (!string.Equals(
                    UnityResDBJson.Sha256Hex(payload),
                    checksum,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Cursor checksum does not match its payload.");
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
                root,
                "operation",
                "query cursor");
            ReadQueryOperations.ValidatePaged(actualOperation);
            var actualProjectId = UnityResDBProtocol.RequireUuidV4(
                root,
                "project_id",
                "query cursor");
            var actualInstanceId = UnityResDBProtocol.RequireSha256(
                root,
                "instance_id",
                "query cursor");
            var actualSettingsHash = UnityResDBProtocol.RequireSha256(
                root,
                "settings_hash",
                "query cursor");
            var actualGeneration = UnityResDBProtocol.RequireUuidV4(
                root,
                "generation",
                "query cursor");
            var actualSequence = UnityResDBProtocol.RequireSafeInteger(
                root,
                "sequence",
                "query cursor");
            var actualRequestHash = UnityResDBProtocol.RequireSha256(
                root,
                "request_hash",
                "query cursor");
            var offset = UnityResDBProtocol.RequireSafeInteger(
                root,
                "offset",
                "query cursor");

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
                throw new InvalidDataException(
                    "Cursor offset is outside the supported range.");
            }

            return (int)offset;
        }
        catch (ReadInvalidCursorException)
        {
            throw;
        }
        catch (Exception error) when (
            error is ArgumentException ||
            error is FormatException ||
            error is InvalidDataException ||
            error is OverflowException)
        {
            throw new ReadInvalidCursorException(
                "Cursor is malformed or does not match this query.",
                error);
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
            throw new InvalidDataException(
                "Cursor payload is not canonical base64url.");
        }

        var remainder = value.Length % 4;
        if (remainder == 1)
        {
            throw new InvalidDataException(
                "Cursor payload has invalid base64url length.");
        }

        var base64 = value.Replace('-', '+').Replace('_', '/');
        if (remainder > 0)
        {
            base64 = base64.PadRight(base64.Length + (4 - remainder), '=');
        }

        var decoded = Convert.FromBase64String(base64);
        if (!string.Equals(Base64UrlEncode(decoded), value, StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "Cursor payload is not canonical base64url.");
        }

        return decoded;
    }
}

internal sealed class ReadQuerySession : IDisposable
{
    private readonly IReadIndex index;
    private bool disposed;

    public ReadQuerySession(IReadIndex index, ReadQueryFreshness freshness)
    {
        this.index = index ?? throw new ArgumentNullException(nameof(index));
        Context = index.Context ?? throw new ArgumentException(
            "Read index must expose a query context.",
            nameof(index));
        Freshness = freshness ?? throw new ArgumentNullException(nameof(freshness));
    }

    public ReadQueryContext Context { get; }

    public ReadQueryFreshness Freshness { get; }

    public bool FullValidationPerformed => index.FullValidationPerformed;

    public static ReadQuerySession OpenActive(
        string projectRoot,
        ReadQueryFreshness? freshness = null,
        CancellationToken cancellationToken = default)
    {
        var index = SqliteReadIndex.OpenActive(projectRoot, cancellationToken);
        return Create(index, freshness);
    }

    internal static ReadQuerySession OpenActive(
        ProjectContext project,
        ConsumerActive active,
        ReadQueryFreshness? freshness = null,
        CancellationToken cancellationToken = default)
    {
        var index = SqliteReadIndex.OpenActive(project, active, cancellationToken);
        return Create(index, freshness);
    }

    private static ReadQuerySession Create(
        SqliteReadIndex index,
        ReadQueryFreshness? freshness)
    {
        try
        {
            return new ReadQuerySession(
                index,
                freshness ?? ReadQueryFreshness.ProducerAvailabilityUnknown());
        }
        catch
        {
            index.Dispose();
            throw;
        }
    }

    public ReadQueryResponse<AssetRecord> Search(
        string query,
        int limit = ReadQueryLimits.DefaultPageSize,
        string? cursor = null,
        bool requireFresh = false,
        CancellationToken cancellationToken = default)
    {
        RequireNotDisposed();
        var request = ValidateSearchRequest(query, limit, cursor, requireFresh);
        var page = index.Search(
            request.NormalizedQuery,
            request.Offset,
            limit,
            cancellationToken);
        return CreatePagedResponse(
            page,
            ReadQueryOperations.Search,
            request.RequestHash);
    }

    public ReadQueryResponse<AssetRecord> Get(
        string guid,
        bool requireFresh = false,
        CancellationToken cancellationToken = default)
    {
        RequireNotDisposed();
        ReadQueryInput.RequireGuid(guid);
        RequireFreshIfRequested(requireFresh);
        var result = index.Get(guid, cancellationToken);
        RequireSessionContext(result.Context);
        var items = result.Found
            ? new[] { result.Asset! }
            : Array.Empty<AssetRecord>();
        return new ReadQueryResponse<AssetRecord>(
            Context,
            Freshness,
            items,
            null);
    }

    public IReadOnlyList<ReadQueryResponse<AssetRecord>> GetMany(
        IReadOnlyList<string> guids,
        bool requireFresh = false,
        CancellationToken cancellationToken = default)
    {
        RequireNotDisposed();
        ArgumentNullException.ThrowIfNull(guids);
        if (guids.Count == 0)
        {
            throw new ArgumentException("Get batch must not be empty.", nameof(guids));
        }

        foreach (var guid in guids)
        {
            ReadQueryInput.RequireGuid(guid);
        }

        RequireFreshIfRequested(requireFresh);
        var results = index.GetMany(guids, cancellationToken);
        if (results.Count != guids.Count)
        {
            throw new InvalidDataException(
                "Read index returned a Get batch with the wrong result count.");
        }

        var responses = new ReadQueryResponse<AssetRecord>[results.Count];
        for (var index = 0; index < results.Count; index++)
        {
            var result = results[index];
            RequireSessionContext(result.Context);
            var items = result.Found
                ? new[] { result.Asset! }
                : Array.Empty<AssetRecord>();
            responses[index] = new ReadQueryResponse<AssetRecord>(
                Context,
                Freshness,
                items,
                null);
        }

        return Array.AsReadOnly(responses);
    }

    public ReadQueryResponse<ReadGraphResult> Dependencies(
        string guid,
        int maxDepth = 1,
        int limit = ReadQueryLimits.DefaultPageSize,
        string? cursor = null,
        bool requireFresh = false,
        CancellationToken cancellationToken = default)
    {
        return Graph(
            ReadQueryOperations.Dependencies,
            guid,
            maxDepth,
            limit,
            cursor,
            requireFresh,
            cancellationToken);
    }

    public ReadQueryResponse<ReadGraphResult> References(
        string guid,
        int maxDepth = 1,
        int limit = ReadQueryLimits.DefaultPageSize,
        string? cursor = null,
        bool requireFresh = false,
        CancellationToken cancellationToken = default)
    {
        return Graph(
            ReadQueryOperations.References,
            guid,
            maxDepth,
            limit,
            cursor,
            requireFresh,
            cancellationToken);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        index.Dispose();
    }

    private ReadQueryResponse<ReadGraphResult> Graph(
        string operation,
        string guid,
        int maxDepth,
        int limit,
        string? cursor,
        bool requireFresh,
        CancellationToken cancellationToken)
    {
        RequireNotDisposed();
        var request = ValidateGraphRequest(
            operation,
            guid,
            maxDepth,
            limit,
            cursor,
            requireFresh);
        var page = operation == ReadQueryOperations.Dependencies
            ? index.Dependencies(
                guid,
                maxDepth,
                request.Offset,
                limit,
                cancellationToken)
            : index.References(
                guid,
                maxDepth,
                request.Offset,
                limit,
                cancellationToken);
        return CreatePagedResponse(page, operation, request.RequestHash);
    }

    internal ReadSearchRequest ValidateSearchRequest(
        string query,
        int limit,
        string? cursor,
        bool requireFresh)
    {
        RequireNotDisposed();
        ReadQueryLimits.ValidatePage(0, limit);
        var normalizedQuery = ReadQueryInput.NormalizeSearchQuery(query);
        var requestHash = ReadQueryRequestIdentity.ForSearch(normalizedQuery);
        var offset = ReadOffset(cursor, ReadQueryOperations.Search, requestHash);
        RequireFreshIfRequested(requireFresh);
        return new ReadSearchRequest(normalizedQuery, requestHash, offset);
    }

    internal ReadPagedRequest ValidateGraphRequest(
        string operation,
        string guid,
        int maxDepth,
        int limit,
        string? cursor,
        bool requireFresh)
    {
        RequireNotDisposed();
        ReadQueryInput.RequireGuid(guid);
        ReadQueryLimits.ValidateDepth(maxDepth);
        ReadQueryLimits.ValidatePage(0, limit);
        var requestHash = ReadQueryRequestIdentity.ForGraph(
            operation,
            guid,
            maxDepth);
        var offset = ReadOffset(cursor, operation, requestHash);
        RequireFreshIfRequested(requireFresh);
        return new ReadPagedRequest(requestHash, offset);
    }

    internal void RequireFresh(bool requireFresh)
    {
        RequireNotDisposed();
        RequireFreshIfRequested(requireFresh);
    }

    private ReadQueryResponse<T> CreatePagedResponse<T>(
        ReadQueryPage<T> page,
        string operation,
        string requestHash)
    {
        RequireSessionContext(page.Context);
        var nextCursor = page.NextOffset.HasValue
            ? ReadQueryCursorCodec.Create(
                Context,
                operation,
                requestHash,
                page.NextOffset.Value)
            : null;
        return new ReadQueryResponse<T>(
            Context,
            Freshness,
            page.Items,
            nextCursor);
    }

    private void RequireSessionContext(ReadQueryContext returnedContext)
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

    private int ReadOffset(
        string? cursor,
        string operation,
        string requestHash)
    {
        return cursor == null
            ? 0
            : ReadQueryCursorCodec.ReadOffset(
                cursor,
                Context,
                operation,
                requestHash);
    }

    private void RequireFreshIfRequested(bool requireFresh)
    {
        if (requireFresh && !Freshness.IsFresh)
        {
            throw new ReadFreshnessRequiredException(Freshness);
        }
    }

    private void RequireNotDisposed()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
    }

    internal sealed record ReadPagedRequest(string RequestHash, int Offset);

    internal sealed record ReadSearchRequest(
        string NormalizedQuery,
        string RequestHash,
        int Offset);
}
