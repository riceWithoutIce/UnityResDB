using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Rice.UnityResDB.Sidecar;

internal static class ResDbMcpServer
{
    public const string ServerName = "unity-resdb";

    public static async Task RunAsync(
        string projectRoot,
        CancellationToken cancellationToken = default)
    {
        var project = ProjectContext.Load(projectRoot);
        using var projectLease = ResDbProjectProcessLease.Acquire(project);
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = typeof(ResDbMcpServer).Assembly.GetName().Name,
            Args = Array.Empty<string>(),
            DisableDefaults = true
        });
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole(options =>
        {
            options.LogToStandardErrorThreshold = LogLevel.Trace;
        });
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Services.AddSingleton(project);
        builder.Services.AddSingleton<ResDbQueryManager>();
        builder.Services.AddSingleton<ResDbStatusService>();
        builder.Services.AddSingleton<ResDbMcpQueryService>();
        builder.Services
            .AddMcpServer(options =>
            {
                options.ServerInfo = new()
                {
                    Name = ServerName,
                    Version = GenerationBuilder.ConsumerVersion
                };
            })
            .WithStdioServerTransport()
            .WithTools<ResDbMcpTools>()
            .WithRequestFilters(filters =>
            {
                filters.AddCallToolFilter(next => async (request, token) =>
                {
                    var parameters = request.Params;
                    if (parameters != null &&
                        ResDbMcpArgumentValidator.IsKnownTool(parameters.Name) &&
                        !ResDbMcpArgumentValidator.IsValid(parameters))
                    {
                        return ResDbMcpArgumentValidator.CreateInvalidArgumentsResult();
                    }

                    return await next(request, token).ConfigureAwait(false);
                });
            });

        await builder.Build().RunAsync(cancellationToken).ConfigureAwait(false);
    }
}

internal static class ResDbMcpArgumentValidator
{
    private const string InvalidArgumentsMessage =
        "invalid_arguments: Arguments do not match the bounded query contract.";

    public static bool IsKnownTool(string? toolName)
    {
        return toolName is
            "resdb_status" or
            "res_search" or
            "res_get" or
            "res_dependencies" or
            "res_references";
    }

    public static bool IsValid(CallToolRequestParams parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var arguments = parameters.Arguments;
        if (parameters.Name == "resdb_status")
        {
            return arguments == null || arguments.Count == 0;
        }

        if (arguments == null ||
            !arguments.TryGetValue("requests", out var requests) ||
            requests.ValueKind != JsonValueKind.Array ||
            arguments.Keys.Any(key => key is not ("requests" or "require_fresh")))
        {
            return false;
        }

        if (arguments.TryGetValue("require_fresh", out var requireFresh) &&
            requireFresh.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return false;
        }

        return parameters.Name switch
        {
            "res_search" => ValidateRequests(
                requests,
                ResDbMcpQueryLimits.MaxSearchRequests,
                ValidateSearchRequest),
            "res_get" => ValidateRequests(
                requests,
                ResDbMcpQueryLimits.MaxGetRequests,
                ValidateGetRequest),
            "res_dependencies" or "res_references" => ValidateRequests(
                requests,
                ResDbMcpQueryLimits.MaxGraphRequests,
                ValidateGraphRequest),
            _ => true
        };
    }

    public static CallToolResult CreateInvalidArgumentsResult()
    {
        return new CallToolResult
        {
            IsError = true,
            Content =
            [
                new TextContentBlock
                {
                    Text = InvalidArgumentsMessage
                }
            ]
        };
    }

    private static bool ValidateRequests(
        JsonElement requests,
        int maximumCount,
        Func<JsonElement, bool> validateRequest)
    {
        var count = requests.GetArrayLength();
        if (count < 1 || count > maximumCount)
        {
            return false;
        }

        foreach (var request in requests.EnumerateArray())
        {
            if (request.ValueKind != JsonValueKind.Object || !validateRequest(request))
            {
                return false;
            }
        }

        return true;
    }

    private static bool ValidateSearchRequest(JsonElement request)
    {
        var seen = 0;
        foreach (var property in request.EnumerateObject())
        {
            var bit = property.Name switch
            {
                "query" => 1,
                "limit" => 2,
                "cursor" => 4,
                _ => 0
            };
            if (bit == 0 || (seen & bit) != 0)
            {
                return false;
            }

            seen |= bit;
            if (property.Name == "query" && property.Value.ValueKind != JsonValueKind.String ||
                property.Name == "limit" && !IsInt32(property.Value) ||
                property.Name == "cursor" && !IsNullableString(property.Value))
            {
                return false;
            }
        }

        return (seen & 1) != 0;
    }

    private static bool ValidateGetRequest(JsonElement request)
    {
        var seenGuid = false;
        foreach (var property in request.EnumerateObject())
        {
            if (property.Name != "guid" ||
                seenGuid ||
                property.Value.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            seenGuid = true;
        }

        return seenGuid;
    }

    private static bool ValidateGraphRequest(JsonElement request)
    {
        var seen = 0;
        foreach (var property in request.EnumerateObject())
        {
            var bit = property.Name switch
            {
                "guid" => 1,
                "max_depth" => 2,
                "limit" => 4,
                "cursor" => 8,
                _ => 0
            };
            if (bit == 0 || (seen & bit) != 0)
            {
                return false;
            }

            seen |= bit;
            if (property.Name == "guid" && property.Value.ValueKind != JsonValueKind.String ||
                property.Name == "max_depth" && !IsInt32(property.Value) ||
                property.Name == "limit" && !IsInt32(property.Value) ||
                property.Name == "cursor" && !IsNullableString(property.Value))
            {
                return false;
            }
        }

        return (seen & 1) != 0;
    }

    private static bool IsInt32(JsonElement value)
    {
        return value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out _);
    }

    private static bool IsNullableString(JsonElement value)
    {
        return value.ValueKind is JsonValueKind.String or JsonValueKind.Null;
    }
}

[McpServerToolType]
internal sealed class ResDbMcpTools
{
    private readonly ResDbStatusService statusService;
    private readonly ResDbMcpQueryService queryService;
    private readonly ILogger<ResDbMcpTools> logger;

    public ResDbMcpTools(
        ResDbStatusService statusService,
        ResDbMcpQueryService queryService,
        ILogger<ResDbMcpTools> logger)
    {
        this.statusService = statusService ?? throw new ArgumentNullException(
            nameof(statusService));
        this.queryService = queryService ?? throw new ArgumentNullException(
            nameof(queryService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [McpServerTool(
        Name = "resdb_status",
        Title = "Unity ResDB status",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true)]
    [Description(
        "Reports the fixed Unity project's ResDB producer, consumer, coverage, " +
        "queryability, generation, sequence, and conservative freshness state. " +
        "This tool performs no build, reconcile, file mutation, or project switch.")]
    public Task<ResDbStatusResponse> GetStatus(
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(() => statusService.ReadAsync(cancellationToken));
    }

    [McpServerTool(
        Name = "res_search",
        Title = "Search Unity resources",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true)]
    [Description(
        "Searches the fixed project's validated resource index with one explicit bounded batch. " +
        "Results are stable, paged, generation-bound, and read-only.")]
    public Task<ResDbQueryBatchResponse<ResDbAssetItem>> Search(
        [Description("One through 16 search requests in input order.")]
        IReadOnlyList<ResDbSearchRequest> requests,
        [Description("Reject non-fresh offline or lagging data when true.")]
        bool require_fresh = false,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(() => queryService.SearchAsync(
            requests,
            require_fresh,
            cancellationToken));
    }

    [McpServerTool(
        Name = "res_get",
        Title = "Get Unity resources",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true)]
    [Description(
        "Gets up to 128 exact Unity resource GUIDs from one validated generation using one " +
        "set-oriented read-only lookup.")]
    public Task<ResDbQueryBatchResponse<ResDbAssetItem>> Get(
        [Description("One through 128 exact GUID requests in input order.")]
        IReadOnlyList<ResDbGetRequest> requests,
        [Description("Reject non-fresh offline or lagging data when true.")]
        bool require_fresh = false,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(() => queryService.GetAsync(
            requests,
            require_fresh,
            cancellationToken));
    }

    [McpServerTool(
        Name = "res_dependencies",
        Title = "Find Unity resource dependencies",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true)]
    [Description(
        "Traverses outgoing Unity resource dependency edges for one explicit bounded batch. " +
        "Each item includes its shortest depth.")]
    public Task<ResDbQueryBatchResponse<ResDbGraphItem>> Dependencies(
        [Description("One through eight dependency requests in input order.")]
        IReadOnlyList<ResDbGraphRequest> requests,
        [Description("Reject non-fresh offline or lagging data when true.")]
        bool require_fresh = false,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(() => queryService.DependenciesAsync(
            requests,
            require_fresh,
            cancellationToken));
    }

    [McpServerTool(
        Name = "res_references",
        Title = "Find Unity resource references",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true)]
    [Description(
        "Traverses incoming Unity resource dependency edges for one explicit bounded batch. " +
        "Each item includes its shortest depth.")]
    public Task<ResDbQueryBatchResponse<ResDbGraphItem>> References(
        [Description("One through eight reverse-reference requests in input order.")]
        IReadOnlyList<ResDbGraphRequest> requests,
        [Description("Reject non-fresh offline or lagging data when true.")]
        bool require_fresh = false,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(() => queryService.ReferencesAsync(
            requests,
            require_fresh,
            cancellationToken));
    }

    private async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ResDbMcpErrorException error)
        {
            throw new McpException(error.Code + ": " + error.PublicMessage);
        }
        catch (Exception error)
        {
            logger.LogError(
                "ResDB MCP tool failed with exception type {ExceptionType}.",
                error.GetType().Name);
            throw new McpException(
                ResDbMcpErrorCodes.QueryFailed + ": The query could not be completed.");
        }
    }
}
