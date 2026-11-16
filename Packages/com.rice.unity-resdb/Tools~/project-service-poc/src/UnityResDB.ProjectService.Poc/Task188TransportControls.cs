#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

internal static class Task188TransportControls
{
    internal static async Task<int> RunAsync(string publication, ExternalQueryWireIdentity identity,
        string coveredGuid, string evidenceRoot, CancellationToken token)
    {
        var cases = new List<string>();
        void Need(bool value, string label)
        {
            if (!value) throw new InvalidDataException("task188_transport_" + label);
            cases.Add(label);
        }
        const string requestId = "77777777-7777-4777-8777-777777777777";
        JsonObject Request(string operation, JsonObject member, string schema = FormalBaseQueryWireProtocol.PageRequestSchema) => new()
        {
            ["schema"] = schema, ["request_id"] = requestId, ["project_id"] = identity.ProjectId,
            ["instance_id"] = identity.InstanceId, ["config_hash"] = identity.ConfigHash,
            ["operation"] = operation, ["require_fresh"] = false, ["requests"] = new JsonArray(member)
        };
        byte[] Canonical(JsonNode node) => FormalBaseQueryWireProtocol.Canonical(JsonSerializer.SerializeToElement(node));
        JsonObject SearchMember() => new() { ["query"] = "Assets/", ["resource_type"] = null, ["limit"] = 1, ["cursor"] = null };
        var search = Request("search_base", SearchMember());
        var admitted = FormalBaseQueryWireProtocol.Admit(Canonical(search));
        Need(admitted.Request?.Version == 3 && admitted.Request.Page?.Limit == 1 && admitted.Version == 3, "v3_admitted");
        foreach (var label in new[] { "unknown", "missing", "limit-zero", "limit-string", "bad-type", "empty-query", "unknown-operation" })
        {
            var changed = (JsonObject)search.DeepClone();
            var member = changed["requests"]![0]!;
            switch (label)
            {
                case "unknown": member["extra"] = 1; break;
                case "missing": member.AsObject().Remove("query"); break;
                case "limit-zero": member["limit"] = 0; break;
                case "limit-string": member["limit"] = "1"; break;
                case "bad-type": member["resource_type"] = "Texture"; break;
                case "empty-query": member["query"] = " "; break;
                case "unknown-operation": changed["operation"] = "search"; break;
            }
            var rejected = FormalBaseQueryWireProtocol.Admit(Canonical(changed));
            Need(rejected.Request == null && !rejected.Close && rejected.Version == 3, "admission-" + label);
        }
        var wrongVersion = (JsonObject)search.DeepClone(); wrongVersion["schema"] = FormalBaseQueryWireProtocol.RequestSchema;
        var oldPage = FormalBaseQueryWireProtocol.Admit(Canonical(wrongVersion));
        Need(oldPage.Request?.Version == 2, "v2-page-dispatch-rejection-pending");
        await using var dispatcher = new FormalBaseQueryDispatcher(identity, publication);
        await using var broker = new ExternalQueryPipeBroker(identity, dispatcher);
        var client = new FormalBaseQueryPipeClient(identity);
        var malformed = (JsonObject)search.DeepClone();
        malformed["requests"]![0]!["unexpected"] = true;
        using (var raw = new NamedPipeClientStream(".", broker.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous,
                   System.Security.Principal.TokenImpersonationLevel.Identification))
        {
            await raw.ConnectAsync(2000, token);
            await ExternalQueryWireProtocol.WriteFrameAsync(raw, Canonical(malformed), ExternalQueryWireProtocol.MaximumRequestBytes, token);
            var rejectedBytes = await ExternalQueryWireProtocol.ReadFrameAsync(raw, ExternalQueryWireProtocol.MaximumResponseBytes, token)
                ?? throw new InvalidDataException("task188_transport_malformed_no_response");
            var rejection = FormalBaseQueryCodec.Decode(rejectedBytes, new(token));
            Need(rejection.Schema == FormalBaseQueryCodec.PageSchema && rejection.RequestId == requestId &&
                !rejection.Ok && rejection.Error?.Code == "invalid_arguments", "malformed-v3-pipe-error-schema");
            File.WriteAllBytes(Path.Combine(evidenceRoot, "transport-malformed-v3.json"), rejectedBytes);
        }
        var first = await client.CallPageAsync("search_base", query: "Assets/", limit: 1, token: token);
        var firstPayload = ProjectServiceRuntime.ReadFormalBasePageResponse(first.Bytes, first.RequestId,
            "search_base", identity.ProjectId, identity.InstanceId, identity.ConfigHash, query: "Assets/", limit: 1);
        File.WriteAllBytes(Path.Combine(evidenceRoot, "transport-search-first.json"), first.Bytes);
        Need(firstPayload.GetProperty("returned_count").GetInt32() == 1, "v3-search-public-reader");
        var next = firstPayload.GetProperty("next_cursor");
        if (next.ValueKind != JsonValueKind.Null)
        {
            var second = await client.CallPageAsync("search_base", query: "Assets/", limit: 1, cursor: next.GetString(), token: token);
            _ = ProjectServiceRuntime.ReadFormalBasePageResponse(second.Bytes, second.RequestId,
                "search_base", identity.ProjectId, identity.InstanceId, identity.ConfigHash, query: "Assets/", limit: 1, cursor: next.GetString());
            File.WriteAllBytes(Path.Combine(evidenceRoot, "transport-search-second.json"), second.Bytes);
            Need(true, "v3-search-continuation-public-reader");
        }
        foreach (var operation in new[] { "base_dependencies", "base_references" })
        {
            var response = await client.CallPageAsync(operation, guid: coveredGuid, limit: 2, token: token);
            _ = ProjectServiceRuntime.ReadFormalBasePageResponse(response.Bytes, response.RequestId, operation,
                identity.ProjectId, identity.InstanceId, identity.ConfigHash, guid: coveredGuid, limit: 2);
            File.WriteAllBytes(Path.Combine(evidenceRoot, "transport-" + operation + ".json"), response.Bytes);
            Need(true, operation + "-public-reader");
        }
        foreach (var operation in new[] { "status", "get_base" })
        {
            var response = await client.CallAsync(operation, operation == "status" ? null : coveredGuid, token: token);
            _ = ProjectServiceRuntime.ReadFormalBaseResponse(response.Bytes, response.RequestId, operation,
                identity.ProjectId, identity.InstanceId, identity.ConfigHash, operation == "status" ? null : coveredGuid);
            Need(true, "v2-" + operation + "-regression");
        }
        var v2Rejected = FormalBaseQueryCodec.Decode(await dispatcher.ExecuteAsync(oldPage.Request!, token), new(token));
        Need(v2Rejected.Schema == FormalBaseQueryCodec.Schema && v2Rejected.Error?.Code == "invalid_arguments", "v2-page-operation-rejected");
        var retired = new FormalBaseWireRequest(requestId, identity, "dependencies", false, coveredGuid, null);
        Need(FormalBaseQueryCodec.Decode(await dispatcher.ExecuteAsync(retired, token), new(token)).Error?.Code == "operation_retired", "legacy-retired");
        var fresh = await client.CallPageAsync("search_base", query: "Assets/", requireFresh: true, token: token);
        var freshEnvelope = FormalBaseQueryCodec.Decode(fresh.Bytes, new(token));
        Need(freshEnvelope.Schema == FormalBaseQueryCodec.PageSchema && freshEnvelope.Error?.Code == "freshness_required", "v3-freshness-rejected");
        foreach (var label in new[] { "schema", "operation", "project", "query", "limit", "item-query", "cursor-key" })
        {
            var changed = JsonNode.Parse(first.Bytes)!;
            switch (label)
            {
                case "schema": changed["schema"] = FormalBaseQueryCodec.Schema; break;
                case "operation": changed["result"]!["operation"] = "base_references"; break;
                case "project": changed["result"]!["project_id"] = "99999999-9999-4999-8999-999999999999"; break;
                case "query": changed["result"]!["query"] = "Elsewhere/"; break;
                case "limit": changed["result"]!["limit"] = 2; break;
                case "item-query": changed["result"]!["items"]![0]!["identity"]!["logical_path"] = "Other/x.mat"; break;
                case "cursor-key":
                    if (next.ValueKind == JsonValueKind.Null) continue;
                    var bad = FormalBasePageCursor.Decode(next.GetString()!) with { LastPath = "Other/x.mat" };
                    changed["result"]!["next_cursor"] = bad.Encode(); break;
            }
            var rejected = false;
            try { _ = ProjectServiceRuntime.ReadFormalBasePageResponse(Encoding.UTF8.GetBytes(changed.ToJsonString()), first.RequestId,
                "search_base", identity.ProjectId, identity.InstanceId, identity.ConfigHash, query: "Assets/", limit: 1); }
            catch (Exception e) when (e is InvalidDataException or FormalBaseQueryException or JsonException) { rejected = true; }
            Need(rejected, "response-reject-" + label);
        }
        Need(dispatcher.CaptureMetrics().ActiveMaximum == 1 && !broker.LegacyManagerAttached && broker.LegacyDispatches == 0, "shared-dispatcher-no-legacy");
        File.WriteAllText(Path.Combine(evidenceRoot, "transport-controls.json"), JsonSerializer.Serialize(new
        { status = "PASS", count = cases.Count, cases, metrics = dispatcher.CaptureMetrics(), broker = broker.CaptureMetrics(), real_target_access = false }, new JsonSerializerOptions { WriteIndented = true }));
        return cases.Count;
    }
}
#endif
