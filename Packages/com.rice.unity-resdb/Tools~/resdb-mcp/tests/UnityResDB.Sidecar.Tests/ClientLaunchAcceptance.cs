using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar.Tests;

internal static class ClientLaunchAcceptance
{
    private static readonly string[] ExpectedTools =
    [
        "res_dependencies",
        "res_get",
        "res_references",
        "res_search",
        "resdb_status"
    ];

    public static string Run(
        string workspaceRoot,
        string projectRoot,
        string launcherPath,
        string distributionFlavor)
    {
        if (distributionFlavor is not ("online" or "offline"))
        {
            throw new ArgumentException("Distribution flavor must be online or offline.");
        }

        workspaceRoot = Path.GetFullPath(workspaceRoot);
        projectRoot = Path.GetFullPath(projectRoot);
        launcherPath = Path.GetFullPath(launcherPath);
        AssertUnityProject(projectRoot);
        AssertContained(
            Path.Combine(projectRoot, "Library", "ResDB", "runtime"),
            launcherPath,
            "Client launcher");

        var reportRoot = Path.Combine(
            projectRoot,
            "Library",
            "ResDB",
            "reports",
            "integration-c4-v1");
        Directory.CreateDirectory(reportRoot);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        var standardError = new ConcurrentQueue<string>();
        var startupTimer = Stopwatch.StartNew();
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "unity-resdb-9c-launcher-acceptance",
            Command = "powershell.exe",
            Arguments =
            [
                "-NoProfile",
                "-NonInteractive",
                "-ExecutionPolicy",
                "Bypass",
                "-File",
                launcherPath,
                "-ProjectRoot",
                projectRoot
            ],
            WorkingDirectory = workspaceRoot,
            ShutdownTimeout = TimeSpan.FromSeconds(5),
            StandardErrorLines = standardError.Enqueue
        });
        var client = McpClient.CreateAsync(transport, cancellationToken: timeout.Token)
            .GetAwaiter()
            .GetResult();
        startupTimer.Stop();

        try
        {
            var listTimer = Stopwatch.StartNew();
            var tools = client.ListToolsAsync(cancellationToken: timeout.Token)
                .GetAwaiter()
                .GetResult();
            listTimer.Stop();
            AssertEx.SequenceEqual(
                ExpectedTools,
                tools.Select(tool => tool.Name).OrderBy(name => name, StringComparer.Ordinal));
            AssertEx.True(tools.All(tool => tool.ProtocolTool.Annotations?.ReadOnlyHint == true));
            AssertEx.True(tools.All(tool => tool.ProtocolTool.Annotations?.DestructiveHint == false));
            AssertEx.True(tools.All(tool => tool.ProtocolTool.Annotations?.IdempotentHint == true));
            AssertEx.True(tools.All(tool => tool.ProtocolTool.Annotations?.OpenWorldHint == false));

            var statusTimer = Stopwatch.StartNew();
            var statusText = CallText(
                client,
                "resdb_status",
                new Dictionary<string, object?>(),
                timeout.Token,
                standardError);
            statusTimer.Stop();
            AssertNoAbsolutePath(statusText, workspaceRoot, projectRoot);
            using var status = JsonDocument.Parse(statusText);
            var statusRoot = status.RootElement;
            AssertEx.Equal(1, statusRoot.GetProperty("query_schema_version").GetInt32());
            AssertEx.True(statusRoot.GetProperty("available").GetBoolean());
            AssertEx.True(statusRoot.GetProperty("analysis_complete").GetBoolean());
            AssertEx.Equal(
                1,
                statusRoot.GetProperty("query_manager")
                    .GetProperty("active_connections")
                    .GetInt32());

            var searchTimer = Stopwatch.StartNew();
            var searchText = CallText(
                client,
                "res_search",
                new Dictionary<string, object?>
                {
                    ["requests"] = new object[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["query"] = "example",
                            ["limit"] = 5
                        }
                    }
                },
                timeout.Token,
                standardError);
            searchTimer.Stop();
            AssertNoAbsolutePath(searchText, workspaceRoot, projectRoot);
            using var search = JsonDocument.Parse(searchText);
            var searchRoot = search.RootElement;
            AssertEx.Equal(1, searchRoot.GetProperty("query_schema_version").GetInt32());
            AssertEx.Equal(
                statusRoot.GetProperty("generation").GetString(),
                searchRoot.GetProperty("generation").GetString());
            AssertEx.Equal(1, searchRoot.GetProperty("results").GetArrayLength());
            var searchItems = searchRoot.GetProperty("results")[0].GetProperty("items");
            AssertEx.True(searchItems.GetArrayLength() > 0);
            var selectedGuid = searchItems[0].GetProperty("guid").GetString();
            AssertEx.True(selectedGuid is { Length: 32 });

            var getTimer = Stopwatch.StartNew();
            var getText = CallText(
                client,
                "res_get",
                new Dictionary<string, object?>
                {
                    ["requests"] = new object[]
                    {
                        new Dictionary<string, object?> { ["guid"] = selectedGuid }
                    }
                },
                timeout.Token,
                standardError);
            getTimer.Stop();
            AssertNoAbsolutePath(getText, workspaceRoot, projectRoot);
            using var get = JsonDocument.Parse(getText);
            AssertQueryResponse(get.RootElement, statusRoot, selectedGuid, requireItem: true);

            var graphArguments = new Dictionary<string, object?>
            {
                ["requests"] = new object[]
                {
                    new Dictionary<string, object?>
                    {
                        ["guid"] = selectedGuid,
                        ["max_depth"] = 1,
                        ["limit"] = 10
                    }
                }
            };
            var dependenciesTimer = Stopwatch.StartNew();
            var dependenciesText = CallText(
                client,
                "res_dependencies",
                graphArguments,
                timeout.Token,
                standardError);
            dependenciesTimer.Stop();
            AssertNoAbsolutePath(dependenciesText, workspaceRoot, projectRoot);
            using var dependencies = JsonDocument.Parse(dependenciesText);
            AssertQueryResponse(
                dependencies.RootElement,
                statusRoot,
                selectedGuid,
                requireItem: false);

            var referencesTimer = Stopwatch.StartNew();
            var referencesText = CallText(
                client,
                "res_references",
                graphArguments,
                timeout.Token,
                standardError);
            referencesTimer.Stop();
            AssertNoAbsolutePath(referencesText, workspaceRoot, projectRoot);
            using var references = JsonDocument.Parse(referencesText);
            AssertQueryResponse(
                references.RootElement,
                statusRoot,
                selectedGuid,
                requireItem: false);

            var report = new
            {
                report_schema_version = 1,
                phase = "integration-c4-v1",
                outcome = "pass",
                generated_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                distribution_flavor = distributionFlavor,
                client = new
                {
                    name = "official-model-context-protocol-sdk",
                    version = typeof(McpClient).Assembly.GetName().Version?.ToString(),
                    transport = "stdio-via-project-launcher"
                },
                runtime = new
                {
                    server_version = UnityResDBExternalControlProtocol.PackageVersion,
                    project_id = statusRoot.GetProperty("project_id").GetString(),
                    instance_id = statusRoot.GetProperty("instance_id").GetString(),
                    generation = statusRoot.GetProperty("generation").GetString(),
                    candidate_status = statusRoot.GetProperty("candidate_status").GetString(),
                    analysis_complete = statusRoot.GetProperty("analysis_complete").GetBoolean(),
                    freshness = statusRoot.GetProperty("freshness").GetString(),
                    absolute_path_leaked = false
                },
                tools = new
                {
                    count = tools.Count,
                    names = ExpectedTools,
                    all_read_only = true,
                    all_non_destructive = true,
                    all_idempotent = true,
                    all_closed_world = true
                },
                calls = new
                {
                    called_tool_count = ExpectedTools.Length,
                    search_item_count = searchItems.GetArrayLength(),
                    startup_ms = Round(startupTimer.Elapsed.TotalMilliseconds),
                    list_tools_ms = Round(listTimer.Elapsed.TotalMilliseconds),
                    status_ms = Round(statusTimer.Elapsed.TotalMilliseconds),
                    search_ms = Round(searchTimer.Elapsed.TotalMilliseconds),
                    get_ms = Round(getTimer.Elapsed.TotalMilliseconds),
                    dependencies_ms = Round(dependenciesTimer.Elapsed.TotalMilliseconds),
                    references_ms = Round(referencesTimer.Elapsed.TotalMilliseconds)
                },
                stderr_line_count = standardError.Count
            };

            var jsonPath = Path.Combine(reportRoot, "mcp-sdk-" + distributionFlavor + ".json");
            File.WriteAllText(
                jsonPath,
                JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }) +
                Environment.NewLine,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.WriteAllText(
                Path.Combine(reportRoot, "mcp-sdk-" + distributionFlavor + ".md"),
                CreateMarkdown(
                    startupTimer.Elapsed,
                    listTimer.Elapsed,
                    statusTimer.Elapsed,
                    searchTimer.Elapsed,
                    getTimer.Elapsed,
                    dependenciesTimer.Elapsed,
                    referencesTimer.Elapsed,
                    searchItems.GetArrayLength(),
                    statusRoot),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            return jsonPath;
        }
        finally
        {
            client.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    private static string CallText(
        McpClient client,
        string name,
        IReadOnlyDictionary<string, object?> arguments,
        CancellationToken cancellationToken,
        ConcurrentQueue<string> standardError)
    {
        var result = client.CallToolAsync(name, arguments, cancellationToken: cancellationToken)
            .GetAwaiter()
            .GetResult();
        var text = string.Join(
            " | ",
            result.Content.OfType<TextContentBlock>().Select(item => item.Text));
        if (result.IsError == true)
        {
            throw new InvalidOperationException(
                "MCP " + name + " failed: " + text +
                ". stderr: " + string.Join(" | ", standardError));
        }

        return text;
    }

    private static void AssertUnityProject(string projectRoot)
    {
        foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
        {
            if (!Directory.Exists(Path.Combine(projectRoot, directory)))
            {
                throw new InvalidDataException(
                    "Client acceptance project is missing required directory: " + directory);
            }
        }
    }

    private static void AssertContained(string root, string path, string label)
    {
        var fullRoot = Path.GetFullPath(root).TrimEnd('\\', '/');
        var fullPath = Path.GetFullPath(path);
        if (!fullPath.StartsWith(
                fullRoot + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(label + " escapes project-local Library/ResDB/runtime.");
        }
    }

    private static void AssertNoAbsolutePath(string text, params string[] paths)
    {
        foreach (var path in paths)
        {
            AssertEx.False(text.Contains(path, StringComparison.OrdinalIgnoreCase));
            AssertEx.False(text.Contains(
                path.Replace("\\", "\\\\", StringComparison.Ordinal),
                StringComparison.OrdinalIgnoreCase));
        }
    }

    private static void AssertQueryResponse(
        JsonElement root,
        JsonElement statusRoot,
        string? selectedGuid,
        bool requireItem)
    {
        AssertEx.Equal(1, root.GetProperty("query_schema_version").GetInt32());
        AssertEx.Equal(
            statusRoot.GetProperty("generation").GetString(),
            root.GetProperty("generation").GetString());
        var results = root.GetProperty("results");
        AssertEx.Equal(1, results.GetArrayLength());
        if (!requireItem)
        {
            return;
        }

        var items = results[0].GetProperty("items");
        AssertEx.True(items.GetArrayLength() > 0);
        AssertEx.Equal(selectedGuid, items[0].GetProperty("guid").GetString());
    }

    private static double Round(double value)
    {
        return Math.Round(value, 3, MidpointRounding.AwayFromZero);
    }

    private static string CreateMarkdown(
        TimeSpan startup,
        TimeSpan listTools,
        TimeSpan status,
        TimeSpan search,
        TimeSpan get,
        TimeSpan dependencies,
        TimeSpan references,
        int searchItemCount,
        JsonElement statusRoot)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Integration C-4 MCP SDK acceptance");
        builder.AppendLine();
        builder.AppendLine("- Outcome: pass");
        builder.AppendLine("- Transport: project launcher -> self-contained stdio sidecar");
        builder.AppendLine("- Tools: " + string.Join(", ", ExpectedTools));
        builder.AppendLine("- Startup: " + Round(startup.TotalMilliseconds) + " ms");
        builder.AppendLine("- List tools: " + Round(listTools.TotalMilliseconds) + " ms");
        builder.AppendLine("- Status: " + Round(status.TotalMilliseconds) + " ms");
        builder.AppendLine("- Search: " + Round(search.TotalMilliseconds) + " ms");
        builder.AppendLine("- Get: " + Round(get.TotalMilliseconds) + " ms");
        builder.AppendLine("- Dependencies: " + Round(dependencies.TotalMilliseconds) + " ms");
        builder.AppendLine("- References: " + Round(references.TotalMilliseconds) + " ms");
        builder.AppendLine("- Search items: " + searchItemCount);
        builder.AppendLine("- Project ID: " + statusRoot.GetProperty("project_id").GetString());
        builder.AppendLine("- Generation: " + statusRoot.GetProperty("generation").GetString());
        builder.AppendLine("- Candidate status: " + statusRoot.GetProperty("candidate_status").GetString());
        builder.AppendLine("- Analysis complete: " + statusRoot.GetProperty("analysis_complete").GetBoolean());
        builder.AppendLine("- Freshness: " + statusRoot.GetProperty("freshness").GetString());
        builder.AppendLine("- Absolute path leaked: false");
        return builder.ToString();
    }
}
