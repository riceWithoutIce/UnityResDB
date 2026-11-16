using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Rice.UnityResDB.QueryTransport;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar;

internal sealed record ExternalMcpBridgeProject(
    string ProjectRoot,
    ExternalQueryWireIdentity Identity)
{
    public static ExternalMcpBridgeProject Load(string projectRoot)
    {
        if (string.IsNullOrWhiteSpace(projectRoot))
        {
            throw new ArgumentException("An explicit Unity project root is required.", nameof(projectRoot));
        }

        var fullRoot = Path.GetFullPath(projectRoot).TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
        foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
        {
            if (!Directory.Exists(Path.Combine(fullRoot, directory)))
            {
                throw new InvalidDataException(
                    "Unity project root is missing required directory '" + directory + "'.");
            }
        }

        UnityResDBAtomicFile.RequireNoReparsePointsBelow(
            fullRoot,
            fullRoot,
            "Unity project root");
        var configurationPath = Path.Combine(
            UnityResDBAtomicFile.GetDefaultResDbRoot(fullRoot),
            "control",
            "external-v1",
            "project.json");
        UnityResDBAtomicFile.RequireNoReparsePointsBelow(
            configurationPath,
            fullRoot,
            "external ResDB project configuration");
        if (!File.Exists(configurationPath))
        {
            throw new FileNotFoundException(
                "External ResDB project configuration was not found.",
                configurationPath);
        }

        var configuration = UnityResDBExternalProjectConfiguration.ParseCanonical(
            UnityResDBExternalControlProtocol.ReadBoundedCanonicalFile(
                configurationPath,
                fullRoot,
                "external ResDB project configuration"));
        if (!configuration.IsFormalBinding ||
            !configuration.MatchesProject(fullRoot, configuration.UnityVersion))
        {
            throw new InvalidDataException(
                "External ResDB formal binding is unavailable for this checkout.");
        }
        var settings = UnityResDBProjectBindingSettings.Load(fullRoot);
        settings.RequireFormalProducerProtocol();
        if (!configuration.MatchesSettings(
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                settings.Roots,
                settings.Excludes))
        {
            throw new InvalidDataException(
                "External ResDB formal binding does not match authoritative settings.");
        }

        return new ExternalMcpBridgeProject(
            fullRoot,
            new ExternalQueryWireIdentity(
                configuration.ProjectId,
                configuration.InstanceId,
                configuration.ConfigurationHash).Validate());
    }
}

internal sealed class ExternalMcpBridgeClient : IDisposable
{
    private readonly ExternalMcpBridgeProject project;
    private readonly FormalBaseQueryPipeClient client;

    public ExternalMcpBridgeClient(ExternalMcpBridgeProject project)
    {
        this.project = project ?? throw new ArgumentNullException(nameof(project));
        client = new FormalBaseQueryPipeClient(project.Identity);
    }

    public Task<JsonElement> StatusAsync(CancellationToken token) => InvokeAsync("status", null, false, token);
    public Task<JsonElement> GetBaseAsync(string guid, bool requireFresh, CancellationToken token) =>
        InvokeAsync("get_base", guid, requireFresh, token);
    public Task<JsonElement> PageAsync(string operation, string? query, string? resourceType,
        string? guid, int limit, string? cursor, bool requireFresh, CancellationToken token) =>
        InvokePageAsync(operation, query, resourceType, guid, limit, cursor, requireFresh, token);

    private async Task<JsonElement> InvokePageAsync(string operation, string? query, string? resourceType,
        string? guid, int limit, string? cursor, bool requireFresh, CancellationToken token)
    {
        try
        {
            var response = await client.CallObservedPageAsync(operation, query, resourceType, guid,
                limit, cursor, requireFresh, token).ConfigureAwait(false);
            var id = project.Identity;
            return Rice.UnityResDB.ProjectService.ProjectServiceRuntime.ReadFormalBaseObservedPageResponse(
                response.Bytes, response.RequestId, operation, id.ProjectId, id.InstanceId,
                id.ConfigHash, query, resourceType, guid, limit, cursor, requireFresh);
        }
        catch (Rice.UnityResDB.ProjectService.FormalBaseRemoteException error)
        {
            throw new ResDbMcpErrorException(error.Code, error.Message);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception error) when (error is InvalidDataException or ArgumentException)
        {
            throw new ResDbMcpErrorException("invalid_arguments", "The Base query or response is invalid.");
        }
        catch (Exception error) when (error is IOException or TimeoutException or UnauthorizedAccessException)
        {
            throw new ResDbMcpErrorException("query_unavailable", "The published Base service is unavailable.");
        }
    }

    public void Dispose() { } // Each request owns and closes its transport.

    private async Task<JsonElement> InvokeAsync(string operation, string? guid, bool requireFresh, CancellationToken token)
    {
        try
        {
            var response = await client.CallObservedAsync(operation, guid, requireFresh, token: token).ConfigureAwait(false);
            var id = project.Identity;
            return Rice.UnityResDB.ProjectService.ProjectServiceRuntime.ReadFormalBaseObservedResponse(
                response.Bytes, response.RequestId, operation, id.ProjectId, id.InstanceId, id.ConfigHash, guid, requireFresh);
        }
        catch (Rice.UnityResDB.ProjectService.FormalBaseRemoteException error)
        {
            throw new ResDbMcpErrorException(error.Code, error.Message);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception error) when (error is InvalidDataException or ArgumentException)
        {
            throw new ResDbMcpErrorException("invalid_arguments", "The Base query or response is invalid.");
        }
        catch (Exception error) when (error is IOException or TimeoutException or UnauthorizedAccessException)
        {
            throw new ResDbMcpErrorException("query_unavailable", "The published Base service is unavailable.");
        }
    }
}

internal static class ResDbMcpBridgeServer
{
    public static async Task RunAsync(
        string projectRoot,
        CancellationToken cancellationToken = default)
    {
        var project = ExternalMcpBridgeProject.Load(projectRoot);
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = typeof(ResDbMcpBridgeServer).Assembly.GetName().Name,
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
        builder.Services.AddSingleton<ExternalMcpBridgeClient>();
        builder.Services
            .AddMcpServer(options =>
            {
                options.ServerInfo = new()
                {
                    Name = ResDbMcpServer.ServerName,
                    Version = UnityResDBExternalControlProtocol.PackageVersion
                };
            })
            .WithStdioServerTransport()
            .WithTools<ExternalResDbMcpTools>()
            .WithRequestFilters(filters =>
            {
                filters.AddCallToolFilter(next => async (request, token) =>
                {
                    var parameters = request.Params;
                    if (parameters != null && FormalBaseMcpPageArguments.IsKnown(parameters.Name))
                    {
                        if (!FormalBaseMcpPageArguments.IsValid(parameters.Name, parameters.Arguments))
                            return ResDbMcpArgumentValidator.CreateInvalidArgumentsResult();
                        return await next(request, token).ConfigureAwait(false);
                    }
                    if (parameters?.Name == "res_get_base")
                    {
                        var arguments = parameters.Arguments;
                        if (arguments == null || !arguments.TryGetValue("guid", out var guid) ||
                            guid.ValueKind != JsonValueKind.String ||
                            !FormalBaseQueryWireProtocol.Hex(guid.GetString(), 32) ||
                            arguments.Keys.Any(k => k is not ("guid" or "require_fresh")) ||
                            arguments.TryGetValue("require_fresh", out var fresh) &&
                                fresh.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                            return ResDbMcpArgumentValidator.CreateInvalidArgumentsResult();
                    }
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

[McpServerToolType]
internal sealed class ExternalResDbMcpTools
{
    private readonly ExternalMcpBridgeClient bridge;
    private readonly ILogger<ExternalResDbMcpTools> logger;

    public ExternalResDbMcpTools(
        ExternalMcpBridgeClient bridge,
        ILogger<ExternalResDbMcpTools> logger)
    {
        this.bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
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
        "Reports the fixed Unity project's external ResDB query state through its shared " +
        "Project Service. This bridge performs no build, reconcile, database open, or project switch.")]
    public Task<JsonElement> GetStatus(CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(() => bridge.StatusAsync(cancellationToken));
    }

    [McpServerTool(
        Name = "res_get_base", Title = "Get published resource Base",
        ReadOnly = true, Destructive = false, Idempotent = true,
        OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads the complete published Material or Animation Base by exact GUID, including coverage, diagnostics and deferred fields. Does not build or enrich.")]
    public Task<JsonElement> GetBase(
        [Description("One lowercase 32-character resource GUID.")] string guid,
        [Description("Require a verified live Unity callback catch-up proof when true.")] bool require_fresh = false,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(() => bridge.GetBaseAsync(guid, require_fresh, cancellationToken));
    }

    [McpServerTool(Name = "res_search_base", Title = "Search published Base resources",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Finds covered Material / Animation resources by case-sensitive literal logical-path substring. Pages one published generation; does not scan, build or enrich.")]
    public Task<JsonElement> SearchBase(
        [Description("Nonblank literal logical-path or filename fragment; at most 512 UTF-16 code units.")] string query,
        [Description("Optional exact type Material or Animation.")] string? resource_type = null,
        [Description("Page size 1 through 200.")] int limit = 50,
        [Description("Opaque next_cursor from the previous page with unchanged arguments.")] string? cursor = null,
        [Description("Require a verified live Unity callback catch-up proof when true.")] bool require_fresh = false,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(() => bridge.PageAsync("search_base", query, resource_type, null, limit, cursor, require_fresh, cancellationToken));

    [McpServerTool(Name = "res_base_dependencies", Title = "Read direct Base reference evidence",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Pages stored one-hop outgoing facts of one covered resource, preserving each field and FileID. Targets remain unresolved; this is not a recursive or fully resolved dependency graph.")]
    public Task<JsonElement> BaseDependencies(
        [Description("Covered lowercase 32-character resource GUID.")] string guid,
        [Description("Page size 1 through 200.")] int limit = 50,
        [Description("Opaque next_cursor with unchanged arguments.")] string? cursor = null,
        [Description("Require a verified live Unity callback catch-up proof when true.")] bool require_fresh = false,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(() => bridge.PageAsync("base_dependencies", null, null, guid, limit, cursor, require_fresh, cancellationToken));

    [McpServerTool(Name = "res_base_references", Title = "Read incoming Base reference evidence",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Pages facts from covered Material / Animation sources pointing to a target GUID, even outside Base. Empty results do not mean unused across the project or safe to delete.")]
    public Task<JsonElement> BaseReferences(
        [Description("Lowercase 32-character target GUID; target need not be in Base.")] string guid,
        [Description("Page size 1 through 200.")] int limit = 50,
        [Description("Opaque next_cursor with unchanged arguments.")] string? cursor = null,
        [Description("Require a verified live Unity callback catch-up proof when true.")] bool require_fresh = false,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(() => bridge.PageAsync("base_references", null, null, guid, limit, cursor, require_fresh, cancellationToken));

    private async Task<JsonElement> ExecuteAsync(Func<Task<JsonElement>> action)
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
                "External ResDB MCP bridge failed with exception type {ExceptionType}.",
                error.GetType().Name);
            throw new McpException(
                ResDbMcpErrorCodes.QueryFailed + ": The query could not be completed.");
        }
    }
}

internal static class FormalBaseMcpPageArguments
{
    internal static bool IsKnown(string name) => name is "res_search_base" or "res_base_dependencies" or "res_base_references";

    internal static bool IsValid(string name, IDictionary<string, JsonElement>? arguments)
    {
        if (!IsKnown(name) || arguments == null) return false;
        var search = name == "res_search_base";
        foreach (var item in arguments)
        {
            if (item.Key is "cursor" or "resource_type")
            {
                if (item.Key == "resource_type" && !search) return false;
                if (item.Value.ValueKind is not (JsonValueKind.String or JsonValueKind.Null)) return false;
            }
            else if (item.Key == "require_fresh")
            {
                if (item.Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return false;
            }
            else if (item.Key == "limit")
            {
                if (item.Value.ValueKind != JsonValueKind.Number ||
                    !item.Value.TryGetInt32(out var limit) || limit is < 1 or > 200) return false;
            }
            else if (item.Key != (search ? "query" : "guid")) return false;
        }
        if (!arguments.TryGetValue(search ? "query" : "guid", out var input) || input.ValueKind != JsonValueKind.String) return false;
        var value = input.GetString()!;
        if (search)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > 512 || value.Contains('\0') || !ValidUnicode(value)) return false;
            if (arguments.TryGetValue("resource_type", out var type) && type.ValueKind != JsonValueKind.Null &&
                type.GetString() is not ("Material" or "Animation")) return false;
        }
        else if (!FormalBaseQueryWireProtocol.Hex(value, 32)) return false;
        if (arguments.TryGetValue("cursor", out var cursor) && cursor.ValueKind != JsonValueKind.Null)
        {
            var text = cursor.GetString()!;
            if (text.Length is < 1 or > 4096 || text.Any(c => !(c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_'))) return false;
        }
        return true;
    }

    private static bool ValidUnicode(string value)
    {
        for (var i = 0; i < value.Length; i++)
            if (char.IsSurrogate(value[i]) && (!char.IsHighSurrogate(value[i]) ||
                i + 1 >= value.Length || !char.IsLowSurrogate(value[++i]))) return false;
        return true;
    }
}
