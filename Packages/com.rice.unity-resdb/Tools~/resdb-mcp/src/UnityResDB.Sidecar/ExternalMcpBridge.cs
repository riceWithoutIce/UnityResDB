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
        if (configuration.InstanceId !=
            UnityResDBExternalControlProtocol.ComputeInstanceId(fullRoot, configuration.ProjectId))
        {
            throw new InvalidDataException(
                "External ResDB project configuration belongs to another checkout.");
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
    private readonly ExternalQueryPipeClient client;

    public ExternalMcpBridgeClient(ExternalMcpBridgeProject project)
    {
        ArgumentNullException.ThrowIfNull(project);
        client = new ExternalQueryPipeClient(project.Identity);
    }

    public Task<JsonElement> StatusAsync(CancellationToken cancellationToken)
    {
        return InvokeAsync(
            ExternalQueryOperations.Status,
            ExternalQueryWireProtocol.SerializeToElement(Array.Empty<object>()),
            requireFresh: false,
            cancellationToken);
    }

    public Task<JsonElement> QueryAsync<T>(
        string operation,
        IReadOnlyList<T> requests,
        bool requireFresh,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(requests);
        return InvokeAsync(
            operation,
            ExternalQueryWireProtocol.SerializeToElement(requests),
            requireFresh,
            cancellationToken);
    }

    public void Dispose()
    {
        client.Dispose();
    }

    private async Task<JsonElement> InvokeAsync(
        string operation,
        JsonElement requests,
        bool requireFresh,
        CancellationToken cancellationToken)
    {
        try
        {
            return await client.CallAsync(
                operation,
                requests,
                requireFresh,
                cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ExternalQueryRemoteException error)
        {
            throw new ResDbMcpErrorException(error.Code, error.PublicMessage);
        }
        catch (Exception error) when (error is
            IOException or TimeoutException or UnauthorizedAccessException)
        {
            throw new ResDbMcpErrorException(
                ResDbMcpErrorCodes.QueryUnavailable,
                "The project Query Manager is unavailable.");
        }
        catch (Exception error) when (error is ArgumentException or InvalidDataException)
        {
            throw new ResDbMcpErrorException(
                ResDbMcpErrorCodes.QueryFailed,
                "The query bridge received an invalid project-service response.");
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
        Name = "res_search",
        Title = "Search Unity resources",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true)]
    [Description(
        "Forwards one bounded Search batch to the fixed project's shared Query Manager.")]
    public Task<JsonElement> Search(
        [Description(
            "One through 16 search requests in input order; their page limits must total at most 200.")]
        IReadOnlyList<ResDbSearchRequest> requests,
        [Description("Reject non-fresh data when true; never wait for a new generation.")]
        bool require_fresh = false,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(() => bridge.QueryAsync(
            ExternalQueryOperations.Search,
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
        "Forwards up to 128 exact GUIDs as one set-oriented batch to the shared Query Manager.")]
    public Task<JsonElement> Get(
        [Description("One through 128 exact GUID requests in input order.")]
        IReadOnlyList<ResDbGetRequest> requests,
        [Description("Reject non-fresh data when true; never wait for a new generation.")]
        bool require_fresh = false,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(() => bridge.QueryAsync(
            ExternalQueryOperations.Get,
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
        "Forwards one bounded outgoing-reference batch to the shared Query Manager.")]
    public Task<JsonElement> Dependencies(
        [Description(
            "One through eight dependency requests in input order; their page limits must total at most 200.")]
        IReadOnlyList<ResDbGraphRequest> requests,
        [Description("Reject non-fresh data when true; never wait for a new generation.")]
        bool require_fresh = false,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(() => bridge.QueryAsync(
            ExternalQueryOperations.Dependencies,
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
        "Forwards one bounded incoming-reference batch to the shared Query Manager.")]
    public Task<JsonElement> References(
        [Description(
            "One through eight reverse-reference requests in input order; their page limits must total at most 200.")]
        IReadOnlyList<ResDbGraphRequest> requests,
        [Description("Reject non-fresh data when true; never wait for a new generation.")]
        bool require_fresh = false,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(() => bridge.QueryAsync(
            ExternalQueryOperations.References,
            requests,
            require_fresh,
            cancellationToken));
    }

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
