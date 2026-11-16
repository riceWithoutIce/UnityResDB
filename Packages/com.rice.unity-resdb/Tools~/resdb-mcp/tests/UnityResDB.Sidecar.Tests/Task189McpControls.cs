using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Rice.UnityResDB.QueryTransport;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar.Tests;

// Real stdio SDK and bridge over an explicitly fake read-only pipe responder.
// TASK-189 validates all five tools and every successful v4 wrapper field.
// Formal database query semantics are covered separately by core controls.
internal static class Task189McpControls
{
    internal static int Run(string evidence, string sidecar)
    {
        if (Directory.Exists(evidence)) throw new IOException("task189_attempt_exists");
        Directory.CreateDirectory(evidence);
        try { RunAsync(evidence, sidecar).GetAwaiter().GetResult(); return 0; }
        catch (Exception error)
        {
            File.WriteAllText(Path.Combine(evidence, "STOP.json"), JsonSerializer.Serialize(new { status = "STOP", error = error.ToString() }));
            Console.Error.WriteLine(error); return 1;
        }
    }

    private static async Task RunAsync(string evidence, string sidecar)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        var token = timeout.Token;
        var root = Path.Combine(evidence, "generated-project");
        foreach (var name in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(root, name));
        var settingsPath = Path.Combine(root, "ProjectSettings", "UnityResDBSettings.json");
        File.WriteAllBytes(settingsPath, UnityResDBProjectBindingSettings.CreateDefaultAdoptionBytes(Guid.NewGuid().ToString("D")));
        var settings = UnityResDBProjectBindingSettings.Load(root);
        var configuration = UnityResDBExternalProjectConfiguration.CreateFormal(settings.ProjectId, settings.InstanceId,
            settings.SettingsHash, settings.Roots, settings.Excludes, "2022.3.47f1", DateTime.UtcNow, false);
        var configPath = Path.Combine(root, "Library", "ResDB", "control", "external-v1", "project.json");
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        File.WriteAllBytes(configPath, configuration.ToCanonicalBytes());
        var identity = new ExternalQueryWireIdentity(configuration.ProjectId, configuration.InstanceId, configuration.ConfigurationHash);
        var errors = new ConcurrentQueue<string>(); var operations = new ConcurrentQueue<string>();
        var expectedPayloads = new ConcurrentQueue<string>();
        using var responderStop = CancellationTokenSource.CreateLinkedTokenSource(token);
        var responder = Task.Run(async () =>
        {
            while (!responderStop.IsCancellationRequested)
            {
                await using var pipe = new NamedPipeServerStream(ExternalQueryWireProtocol.GetPipeName(identity.InstanceId),
                    PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(responderStop.Token);
                var bytes = await ExternalQueryWireProtocol.ReadFrameAsync(pipe, ExternalQueryWireProtocol.MaximumRequestBytes, responderStop.Token)
                    ?? throw new InvalidDataException("task189_empty_pipe_request");
                var admission = FormalBaseQueryWireProtocol.Admit(bytes);
                var request = admission.Request ?? throw new InvalidDataException("task189_bad_bridge_request");
                Need(request.Identity == identity && request.Version == 4, "bridge_identity_version");
                operations.Enqueue(request.Operation);
                var generation = "11111111-1111-4111-8111-111111111111";
                var coverage = new { resource_types = new[] { "Material", "Animation" }, roots = new[] { "Assets" }, exclusions = Array.Empty<string>(),
                    roots_hash = new string('a', 64), exclusions_hash = new string('b', 64), expected_hash = new string('c', 64),
                    expected_count = 1, complete_count = 1, excluded_other_type_count = 0, watermark_state = "not_observed" };
                object data;
                if (request.Operation == "status") data = new { schema = "resdb-resource-base-status-v1", mode = "BaseOnly",
                    publication_state = "published", generation, project_id = identity.ProjectId, instance_id = identity.InstanceId,
                    config_hash = identity.ConfigHash, coverage, available = true, reason = "base_available",
                    supported_resource_types = new[] { "Material", "Animation" }, watermark_state = "not_observed" };
                else if (request.Operation == "get_base") data = new { schema = "resdb-resource-base-query-v1", mode = "BaseOnly",
                    publication_state = "published", generation, project_id = identity.ProjectId, instance_id = identity.InstanceId,
                    config_hash = identity.ConfigHash, coverage, status = "Complete", reason = "base_complete",
                    identity = new { resource_guid = request.Guid, logical_path = "Assets/Hero.mat", source_hash = new string('a', 64),
                        build_epoch = generation, strategy_version = "material-base-v1", base_schema_version = "resdb-base-facts-v1",
                        enrichment_schema_version = "resdb-enrichment-facts-v1", resource_type = "Material" },
                    facts = Array.Empty<object>(), diagnostics = Array.Empty<object>(), deferred_fields = Array.Empty<object>(),
                    descriptor_identity = (object?)null, enrichment_job_created = false };
                else
                {
                    var options = request.Page!;
                    data = new { schema = "resdb-resource-base-page-v1", operation = request.Operation, mode = "BaseOnly",
                        publication_state = "published", generation, project_id = identity.ProjectId, instance_id = identity.InstanceId,
                        config_hash = identity.ConfigHash, coverage, view = "stored_base_facts", query = options.Query,
                        resource_type = options.ResourceType, guid = options.Guid, limit = options.Limit,
                        items = Array.Empty<object>(), returned_count = 0, has_more = false, next_cursor = (string?)null,
                        target_in_base = request.Operation == "search_base" ? (bool?)null : request.Operation == "base_dependencies",
                        watermark_state = "not_observed" };
                }
                var result = new { schema = "resdb-resource-base-observed-v1", data,
                    freshness = new { schema = "resdb-formal-base-freshness-v1", basis = "unity_import_callbacks",
                        state = "not_observed", reason = "not_observed", project_id = identity.ProjectId,
                        instance_id = identity.InstanceId, config_hash = identity.ConfigHash, selected_generation = generation,
                        producer_session_id = (string?)null, producer_epoch = (string?)null, queue_epoch = (string?)null,
                        observed_watermark = (long?)null, applied_watermark = (long?)null,
                        applied_generation = (string?)null, applied_receipt_sha256 = (string?)null } };
                var response = request.RequireFresh
                    ? JsonSerializer.SerializeToUtf8Bytes(new { schema = "resdb-query-ipc-response-v4", request_id = request.RequestId, ok = false,
                        error = new { code = "freshness_required", message = "Base freshness is not observed." }, result = (object?)null })
                    : JsonSerializer.SerializeToUtf8Bytes(new { schema = "resdb-query-ipc-response-v4", request_id = request.RequestId,
                        ok = true, error = (object?)null, result });
                if (!request.RequireFresh) expectedPayloads.Enqueue(JsonSerializer.Serialize(result));
                if (request.Page?.Query is "bad-proof" or "old-version")
                {
                    var changed = System.Text.Json.Nodes.JsonNode.Parse(response)!;
                    if (request.Page.Query == "bad-proof") changed["result"]!["freshness"]!["observed_watermark"] = 0;
                    else changed["schema"] = "resdb-query-ipc-response-v3";
                    response = JsonSerializer.SerializeToUtf8Bytes(changed);
                    expectedPayloads.TryDequeue(out _);
                }
                await ExternalQueryWireProtocol.WriteFrameAsync(pipe, response, ExternalQueryWireProtocol.MaximumResponseBytes, responderStop.Token);
            }
        }, token);
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "task189-generated-mcp", Command = sidecar, Arguments = ["mcp-bridge", "--project-root", root],
            WorkingDirectory = Path.GetDirectoryName(sidecar), StandardErrorLines = errors.Enqueue,
            ShutdownTimeout = TimeSpan.FromSeconds(5)
        });
        var client = await McpClient.CreateAsync(transport, cancellationToken: token);
        var calls = new List<object>();
        try
        {
            var tools = await client.ListToolsAsync(cancellationToken: token);
            Need(tools.Select(t => t.Name).Order(StringComparer.Ordinal).SequenceEqual(new[]
                { "res_base_dependencies", "res_base_references", "res_get_base", "res_search_base", "resdb_status" }), "catalog");
            Need(tools.All(t => t.ProtocolTool.Annotations?.ReadOnlyHint == true && t.ProtocolTool.Annotations?.DestructiveHint == false), "annotations");
            foreach (var name in new[] { "resdb_status", "res_get_base", "res_search_base", "res_base_dependencies", "res_base_references" })
            {
                var args = name == "resdb_status" ? new Dictionary<string, object?>()
                    : name == "res_search_base" ? new Dictionary<string, object?> { ["query"] = "%_雪" }
                    : new Dictionary<string, object?> { ["guid"] = new string('1', 32) };
                var response = await client.CallToolAsync(name, args, cancellationToken: token);
                Need(response.IsError != true, "tool_success:" + name);
                var text = response.Content.OfType<TextContentBlock>().Single().Text;
                Need(expectedPayloads.TryDequeue(out var expected) && System.Text.Json.Nodes.JsonNode.DeepEquals(
                    System.Text.Json.Nodes.JsonNode.Parse(text), System.Text.Json.Nodes.JsonNode.Parse(expected!)), "complete_wrapper_preserved:" + name);
                calls.Add(new { name, arguments = args, response });
            }
            var accepted = operations.Count;
            foreach (var bad in new Dictionary<string, object?>[]
            {
                new() { ["query"] = "" }, new() { ["query"] = "x", ["limit"] = "2" },
                new() { ["query"] = "x", ["limit"] = 201 }, new() { ["query"] = "x", ["resource_type"] = "Texture" },
                new() { ["query"] = "x", ["unknown"] = true }, new() { ["query"] = "x", ["require_fresh"] = "false" }
            })
            {
                var response = await client.CallToolAsync("res_search_base", bad, cancellationToken: token);
                Need(response.IsError == true && string.Join("", response.Content.OfType<TextContentBlock>().Select(x => x.Text)).Contains("invalid_arguments", StringComparison.Ordinal), "invalid_arguments_filter");
                calls.Add(new { name = "res_search_base", arguments = bad, response });
            }
            Need(operations.Count == accepted, "invalid_arguments_reached_pipe");
            var fresh = await client.CallToolAsync("res_base_references", new Dictionary<string, object?>
                { ["guid"] = new string('f', 32), ["require_fresh"] = true }, cancellationToken: token);
            Need(fresh.IsError == true && fresh.Content.OfType<TextContentBlock>().Single().Text ==
                "An error occurred invoking 'res_base_references': freshness_required: Base freshness is not observed.", "v4_error_delivery");
            calls.Add(new { name = "res_base_references", arguments = new { require_fresh = true }, response = fresh });
            foreach (var query in new[] { "bad-proof", "old-version" })
            {
                var response = await client.CallToolAsync("res_search_base", new Dictionary<string, object?> { ["query"] = query }, cancellationToken: token);
                Need(response.IsError == true && response.Content.OfType<TextContentBlock>().Single().Text.Contains("invalid_arguments", StringComparison.Ordinal),
                    "strict_invalid_response:" + query);
                calls.Add(new { name = "res_search_base", arguments = new { query }, response });
            }
            Need(calls.Count == 14 && operations.Count == 8, "bounded_call_budget");
            File.WriteAllText(Path.Combine(evidence, "calls.json"), JsonSerializer.Serialize(calls, new JsonSerializerOptions { WriteIndented = true }));
            File.WriteAllText(Path.Combine(evidence, "result.json"), JsonSerializer.Serialize(new
            {
                status = "GENERATED_STDIO_MCP_CONTROLS_PASS", tools = tools.Select(t => t.Name).ToArray(),
                tool_calls = calls.Count, valid_tool_calls = 5, invalid_arguments_rejections = 6, invalid_response_rejections = 2,
                pipe_calls = operations.Count, operations = operations.ToArray(), target_reads = 0, target_writes = 0,
                evidence_class = "real SDK stdio and product bridge over fake pipe responses; not formal DB or real-project acceptance"
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        finally
        {
            await client.DisposeAsync();
            responderStop.Cancel();
            try { await responder; } catch (OperationCanceledException) when (responderStop.IsCancellationRequested) { }
            File.WriteAllLines(Path.Combine(evidence, "stderr.log"), errors);
        }
    }

    private static void Need(bool value, string code) { if (!value) throw new InvalidDataException("task189_mcp_" + code); }
}
