using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;

namespace Rice.UnityResDB.Sidecar;

internal static class ResDbMcpQueryLimits
{
    public const int MaxSearchRequests = 16;
    public const int MaxGetRequests = 128;
    public const int MaxGraphRequests = 8;
    public const int MaxSearchQueryLength = 512;
    public const int MaxCursorLength = 2048;
    public const int MaxPagedResultBudget = 200;
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed class ResDbSearchRequest
{
    [JsonPropertyName("query")]
    [Description("Non-empty ordinal substring query, at most 512 UTF-16 code units after normalization.")]
    public string? Query { get; init; }

    [JsonPropertyName("limit")]
    [Description(
        "Page size from 1 through 200. Defaults to 50; the sum across the batch must not exceed 200.")]
    public int Limit { get; init; } = ReadQueryLimits.DefaultPageSize;

    [JsonPropertyName("cursor")]
    [Description("Opaque continuation cursor from a previous res_search result, or null.")]
    public string? Cursor { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed class ResDbGetRequest
{
    [JsonPropertyName("guid")]
    [Description("Exact lowercase 32-character Unity GUID.")]
    public string? Guid { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed class ResDbGraphRequest
{
    [JsonPropertyName("guid")]
    [Description("Exact lowercase 32-character Unity GUID.")]
    public string? Guid { get; init; }

    [JsonPropertyName("max_depth")]
    [Description("Maximum traversal depth from 1 through 32. Defaults to 1.")]
    public int MaxDepth { get; init; } = 1;

    [JsonPropertyName("limit")]
    [Description(
        "Page size from 1 through 200. Defaults to 50; the sum across the batch must not exceed 200.")]
    public int Limit { get; init; } = ReadQueryLimits.DefaultPageSize;

    [JsonPropertyName("cursor")]
    [Description("Opaque continuation cursor from a previous result for the same graph request, or null.")]
    public string? Cursor { get; init; }
}

internal sealed record ResDbAssetItem
{
    private ResDbAssetItem(AssetRecord asset)
    {
        RecordType = "asset";
        Guid = asset.Guid;
        Path = asset.Path;
        NormalizedPath = asset.NormalizedPath;
        Name = asset.Name;
        Extension = asset.Extension;
        MainType = asset.MainType;
        ImporterType = asset.ImporterType;
        Labels = Array.AsReadOnly(asset.Labels.ToArray());
        NodeRole = asset.ProtocolSchemaVersion == 2
            ? asset.NodeRole == AssetNodeRole.Resource
                ? "resource"
                : "reference_target"
            : null;
        State = "present";
    }

    [JsonPropertyName("record_type")]
    public string RecordType { get; }

    [JsonPropertyName("guid")]
    public string Guid { get; }

    [JsonPropertyName("path")]
    public string Path { get; }

    [JsonPropertyName("normalized_path")]
    public string NormalizedPath { get; }

    [JsonPropertyName("name")]
    public string Name { get; }

    [JsonPropertyName("extension")]
    public string Extension { get; }

    [JsonPropertyName("main_type")]
    public string MainType { get; }

    [JsonPropertyName("importer_type")]
    public string ImporterType { get; }

    [JsonPropertyName("labels")]
    public IReadOnlyList<string> Labels { get; }

    [JsonPropertyName("node_role")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? NodeRole { get; }

    [JsonPropertyName("state")]
    public string State { get; }

    public static ResDbAssetItem From(AssetRecord asset)
    {
        return new ResDbAssetItem(
            asset ?? throw new ArgumentNullException(nameof(asset)));
    }
}

internal sealed record ResDbGraphItem
{
    public ResDbGraphItem(ReadGraphResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        Asset = ResDbAssetItem.From(result.Asset);
        Depth = result.Depth;
    }

    [JsonPropertyName("asset")]
    public ResDbAssetItem Asset { get; }

    [JsonPropertyName("depth")]
    public int Depth { get; }
}

internal sealed record ResDbMemberError
{
    public ResDbMemberError(string code, string message)
    {
        Code = code;
        Message = message;
    }

    [JsonPropertyName("code")]
    public string Code { get; }

    [JsonPropertyName("message")]
    public string Message { get; }
}

internal sealed record ResDbBatchResult<T>
{
    private ResDbBatchResult(
        int requestIndex,
        IEnumerable<T> items,
        string? nextCursor,
        ResDbMemberError? error)
    {
        RequestIndex = requestIndex;
        Items = new ReadOnlyCollection<T>(new List<T>(items));
        NextCursor = nextCursor;
        Error = error;
    }

    [JsonPropertyName("request_index")]
    public int RequestIndex { get; }

    [JsonPropertyName("items")]
    public IReadOnlyList<T> Items { get; }

    [JsonPropertyName("next_cursor")]
    public string? NextCursor { get; }

    [JsonPropertyName("truncated")]
    public bool Truncated => NextCursor != null;

    [JsonPropertyName("error")]
    public ResDbMemberError? Error { get; }

    public static ResDbBatchResult<T> Success(
        int requestIndex,
        IEnumerable<T> items,
        string? nextCursor = null)
    {
        return new ResDbBatchResult<T>(requestIndex, items, nextCursor, null);
    }

    public static ResDbBatchResult<T> AssetNotFound(int requestIndex)
    {
        return new ResDbBatchResult<T>(
            requestIndex,
            Array.Empty<T>(),
            null,
            new ResDbMemberError(
                ResDbMcpErrorCodes.AssetNotFound,
                "Asset was not found in the selected generation."));
    }
}

internal sealed record ResDbQueryBatchResponse<T>
{
    public ResDbQueryBatchResponse(
        ReadQueryContext context,
        ReadQueryFreshness freshness,
        IEnumerable<ResDbBatchResult<T>> results)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(freshness);
        QuerySchemaVersion = 1;
        ProjectId = context.ProjectId;
        InstanceId = context.InstanceId;
        SettingsHash = context.SettingsHash;
        Generation = context.Generation;
        Sequence = context.Sequence;
        Coverage = ResDbCoverageStatus.From(context.Coverage);
        Freshness = freshness.Value;
        FreshnessReasons = Array.AsReadOnly(freshness.Reasons.ToArray());
        Results = new ReadOnlyCollection<ResDbBatchResult<T>>(
            new List<ResDbBatchResult<T>>(results));
    }

    [JsonPropertyName("query_schema_version")]
    public int QuerySchemaVersion { get; }

    [JsonPropertyName("project_id")]
    public string ProjectId { get; }

    [JsonPropertyName("instance_id")]
    public string InstanceId { get; }

    [JsonPropertyName("settings_hash")]
    public string SettingsHash { get; }

    [JsonPropertyName("generation")]
    public string Generation { get; }

    [JsonPropertyName("sequence")]
    public long Sequence { get; }

    [JsonPropertyName("coverage")]
    public ResDbCoverageStatus Coverage { get; }

    [JsonPropertyName("freshness")]
    public string Freshness { get; }

    [JsonPropertyName("freshness_reasons")]
    public IReadOnlyList<string> FreshnessReasons { get; }

    [JsonPropertyName("results")]
    public IReadOnlyList<ResDbBatchResult<T>> Results { get; }
}

internal sealed class ResDbMcpQueryService
{
    private readonly ResDbQueryManager manager;

    public ResDbMcpQueryService(ResDbQueryManager manager)
    {
        this.manager = manager ?? throw new ArgumentNullException(nameof(manager));
    }

    public Task<ResDbQueryBatchResponse<ResDbAssetItem>> SearchAsync(
        IReadOnlyList<ResDbSearchRequest>? requests,
        bool requireFresh,
        CancellationToken cancellationToken)
    {
        return MapExpectedErrorsAsync(async () =>
        {
            var validated = ValidateSearchRequests(requests);
            return await manager.QueryAsync(
                (session, token) =>
                {
                    session.RequireFresh(requireFresh);
                    foreach (var request in validated)
                    {
                        session.ValidateSearchRequest(
                            request.Query!,
                            request.Limit,
                            request.Cursor,
                            requireFresh: false);
                    }

                    var results = new ResDbBatchResult<ResDbAssetItem>[validated.Count];
                    for (var index = 0; index < validated.Count; index++)
                    {
                        var request = validated[index];
                        var response = session.Search(
                            request.Query!,
                            request.Limit,
                            request.Cursor,
                            requireFresh: false,
                            token);
                        results[index] = ResDbBatchResult<ResDbAssetItem>.Success(
                            index,
                            response.Items.Select(ResDbAssetItem.From),
                            response.NextCursor);
                    }

                    return new ResDbQueryBatchResponse<ResDbAssetItem>(
                        session.Context,
                        session.Freshness,
                        results);
                },
                cancellationToken).ConfigureAwait(false);
        });
    }

    public Task<ResDbQueryBatchResponse<ResDbAssetItem>> GetAsync(
        IReadOnlyList<ResDbGetRequest>? requests,
        bool requireFresh,
        CancellationToken cancellationToken)
    {
        return MapExpectedErrorsAsync(async () =>
        {
            var validated = ValidateGetRequests(requests);
            return await manager.QueryAsync(
                (session, token) =>
                {
                    var responses = session.GetMany(
                        validated.Select(request => request.Guid!).ToArray(),
                        requireFresh,
                        token);
                    var results = new ResDbBatchResult<ResDbAssetItem>[responses.Count];
                    for (var index = 0; index < responses.Count; index++)
                    {
                        results[index] = ResDbBatchResult<ResDbAssetItem>.Success(
                            index,
                            responses[index].Items.Select(ResDbAssetItem.From));
                    }

                    return new ResDbQueryBatchResponse<ResDbAssetItem>(
                        session.Context,
                        session.Freshness,
                        results);
                },
                cancellationToken).ConfigureAwait(false);
        });
    }

    public Task<ResDbQueryBatchResponse<ResDbGraphItem>> DependenciesAsync(
        IReadOnlyList<ResDbGraphRequest>? requests,
        bool requireFresh,
        CancellationToken cancellationToken)
    {
        return GraphAsync(
            ReadQueryOperations.Dependencies,
            requests,
            requireFresh,
            cancellationToken);
    }

    public Task<ResDbQueryBatchResponse<ResDbGraphItem>> ReferencesAsync(
        IReadOnlyList<ResDbGraphRequest>? requests,
        bool requireFresh,
        CancellationToken cancellationToken)
    {
        return GraphAsync(
            ReadQueryOperations.References,
            requests,
            requireFresh,
            cancellationToken);
    }

    private Task<ResDbQueryBatchResponse<ResDbGraphItem>> GraphAsync(
        string operation,
        IReadOnlyList<ResDbGraphRequest>? requests,
        bool requireFresh,
        CancellationToken cancellationToken)
    {
        return MapExpectedErrorsAsync(async () =>
        {
            var validated = ValidateGraphRequests(requests);
            return await manager.QueryAsync(
                (session, token) =>
                {
                    session.RequireFresh(requireFresh);
                    foreach (var request in validated)
                    {
                        session.ValidateGraphRequest(
                            operation,
                            request.Guid!,
                            request.MaxDepth,
                            request.Limit,
                            request.Cursor,
                            requireFresh: false);
                    }

                    var results = new ResDbBatchResult<ResDbGraphItem>[validated.Count];
                    for (var index = 0; index < validated.Count; index++)
                    {
                        var request = validated[index];
                        try
                        {
                            var response = operation == ReadQueryOperations.Dependencies
                                ? session.Dependencies(
                                    request.Guid!,
                                    request.MaxDepth,
                                    request.Limit,
                                    request.Cursor,
                                    requireFresh: false,
                                    token)
                                : session.References(
                                    request.Guid!,
                                    request.MaxDepth,
                                    request.Limit,
                                    request.Cursor,
                                    requireFresh: false,
                                    token);
                            results[index] = ResDbBatchResult<ResDbGraphItem>.Success(
                                index,
                                response.Items.Select(item => new ResDbGraphItem(item)),
                                response.NextCursor);
                        }
                        catch (KeyNotFoundException)
                        {
                            results[index] = ResDbBatchResult<ResDbGraphItem>.AssetNotFound(index);
                        }
                    }

                    return new ResDbQueryBatchResponse<ResDbGraphItem>(
                        session.Context,
                        session.Freshness,
                        results);
                },
                cancellationToken).ConfigureAwait(false);
        });
    }

    private static IReadOnlyList<ResDbSearchRequest> ValidateSearchRequests(
        IReadOnlyList<ResDbSearchRequest>? requests)
    {
        ValidateBatchCount(requests, ResDbMcpQueryLimits.MaxSearchRequests, "Search");
        var duplicates = new HashSet<(string Query, string? Cursor)>();
        var totalLimit = 0;
        foreach (var request in requests!)
        {
            if (request == null)
            {
                throw InvalidArguments();
            }

            var normalized = ReadQueryInput.NormalizeSearchQuery(request.Query);
            if (normalized.Length > ResDbMcpQueryLimits.MaxSearchQueryLength)
            {
                throw InvalidArguments();
            }

            ReadQueryLimits.ValidatePage(0, request.Limit);
            ValidateCursorLength(request.Cursor);
            totalLimit = checked(totalLimit + request.Limit);
            if (totalLimit > ResDbMcpQueryLimits.MaxPagedResultBudget ||
                !duplicates.Add((normalized, request.Cursor)))
            {
                throw InvalidArguments();
            }
        }

        return requests;
    }

    private static IReadOnlyList<ResDbGetRequest> ValidateGetRequests(
        IReadOnlyList<ResDbGetRequest>? requests)
    {
        ValidateBatchCount(requests, ResDbMcpQueryLimits.MaxGetRequests, "Get");
        var duplicates = new HashSet<string>(StringComparer.Ordinal);
        foreach (var request in requests!)
        {
            if (request == null)
            {
                throw InvalidArguments();
            }

            var guid = ReadQueryInput.RequireGuid(request.Guid);
            if (!duplicates.Add(guid))
            {
                throw InvalidArguments();
            }
        }

        return requests;
    }

    private static IReadOnlyList<ResDbGraphRequest> ValidateGraphRequests(
        IReadOnlyList<ResDbGraphRequest>? requests)
    {
        ValidateBatchCount(requests, ResDbMcpQueryLimits.MaxGraphRequests, "Graph");
        var duplicates = new HashSet<(string Guid, int Depth, string? Cursor)>();
        var totalLimit = 0;
        foreach (var request in requests!)
        {
            if (request == null)
            {
                throw InvalidArguments();
            }

            var guid = ReadQueryInput.RequireGuid(request.Guid);
            ReadQueryLimits.ValidateDepth(request.MaxDepth);
            ReadQueryLimits.ValidatePage(0, request.Limit);
            ValidateCursorLength(request.Cursor);
            totalLimit = checked(totalLimit + request.Limit);
            if (totalLimit > ResDbMcpQueryLimits.MaxPagedResultBudget ||
                !duplicates.Add((guid, request.MaxDepth, request.Cursor)))
            {
                throw InvalidArguments();
            }
        }

        return requests;
    }

    private static void ValidateBatchCount<T>(
        IReadOnlyList<T>? requests,
        int maximum,
        string operation)
    {
        if (requests == null || requests.Count < 1 || requests.Count > maximum)
        {
            throw new ArgumentException(
                operation + " batch must contain between 1 and " + maximum + " requests.",
                nameof(requests));
        }
    }

    private static void ValidateCursorLength(string? cursor)
    {
        if (cursor != null && cursor.Length > ResDbMcpQueryLimits.MaxCursorLength)
        {
            throw new ResDbMcpErrorException(
                ResDbMcpErrorCodes.InvalidCursor,
                "Cursor is malformed or does not match the selected query revision.");
        }
    }

    private static async Task<T> MapExpectedErrorsAsync<T>(Func<Task<T>> action)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ResDbMcpErrorException)
        {
            throw;
        }
        catch (ReadInvalidCursorException)
        {
            throw new ResDbMcpErrorException(
                ResDbMcpErrorCodes.InvalidCursor,
                "Cursor is malformed or does not match the selected query revision.");
        }
        catch (ReadFreshnessRequiredException)
        {
            throw new ResDbMcpErrorException(
                ResDbMcpErrorCodes.FreshnessRequired,
                "The selected query revision is not fresh.");
        }
        catch (Exception error) when (error is ArgumentException or OverflowException or JsonException)
        {
            throw InvalidArguments();
        }
        catch (Exception error) when (error is
            InvalidDataException or
            InvalidOperationException or
            IOException or
            SqliteException or
            UnauthorizedAccessException)
        {
            throw new ResDbMcpErrorException(
                ResDbMcpErrorCodes.QueryFailed,
                "The query could not be completed.");
        }
    }

    private static ResDbMcpErrorException InvalidArguments()
    {
        return new ResDbMcpErrorException(
            ResDbMcpErrorCodes.InvalidArguments,
            "Arguments do not match the bounded query contract.");
    }
}
