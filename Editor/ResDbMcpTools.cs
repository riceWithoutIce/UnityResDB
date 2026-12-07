using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace RiceWithoutIce.ResDb
{
    /// <summary>SDK adapter only. The owner supplies a bounded dispatcher; this class never accesses Unity.</summary>
    internal sealed class ResDbMcpTools
    {
        private readonly Func<string, ResDbQueryRequest, CancellationToken, Task<ResDbQueryResponse>> dispatch;
        private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            MaxDepth = 32
        };
        private static readonly JsonElement Catalog = BuildCatalog();

        public ResDbMcpTools(Func<ResDbQueryRequest, CancellationToken, Task<ResDbQueryResponse>> dispatch)
        {
            if (dispatch == null) throw new ArgumentNullException(nameof(dispatch));
            this.dispatch = (id, request, cancellation) => dispatch(request, cancellation);
        }

        public ResDbMcpTools(Func<string, ResDbQueryRequest, CancellationToken, Task<ResDbQueryResponse>> dispatch)
        { this.dispatch = dispatch ?? throw new ArgumentNullException(nameof(dispatch)); }

        public McpServerHandlers CreateHandlers() => new McpServerHandlers
        {
            ListToolsHandler = (context, cancellation) =>
            {
                cancellation.ThrowIfCancellationRequested();
                ValidateList(context.JsonRpcRequest.Params);
                // A fresh DTO prevents a client's tool metadata edits from changing another client's catalog.
                return new ValueTask<ListToolsResult>(JsonSerializer.Deserialize<ListToolsResult>(Catalog.GetRawText()));
            },
            CallToolHandler = (context, cancellation) => new ValueTask<CallToolResult>(CallAsync(context.JsonRpcRequest.Params,
                cancellation, JsonSerializer.Serialize(context.JsonRpcRequest.Id)))
        };

        internal async Task<CallToolResult> CallAsync(JsonNode parameters, CancellationToken cancellation, string requestId = null)
        {
            ResDbQueryRequest request = ParseCall(parameters);
            cancellation.ThrowIfCancellationRequested();
            ResDbQueryResponse response;
            try
            {
                response = await dispatch(requestId, request, cancellation).ConfigureAwait(false);
                if (response == null) throw new InvalidOperationException("No query response.");
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { throw; }
            catch (ResDbScheduleException ex)
            {
                throw new McpProtocolException(ex.Code, (McpErrorCode)(-32000));
            }
            catch (Exception)
            {
                // Do not allow a dispatcher/IO exception to reach SDK error serialization with machine paths.
                throw new McpProtocolException("ResDB query dispatch failed.", McpErrorCode.InternalError);
            }
            string text = JsonSerializer.Serialize(response, Json);
            // Both structuredContent and its text copy are present on the wire. Bound the complete tool result.
            if (Encoding.UTF8.GetByteCount(text) > 128 * 1024)
                throw new McpProtocolException("response_too_large", (McpErrorCode)(-32000));
            using (var buffer = new System.IO.MemoryStream())
            {
                using (var writer = new Utf8JsonWriter(buffer))
                using (var content = JsonDocument.Parse(text))
                {
                    writer.WriteStartObject();
                    writer.WriteBoolean("isError", !response.Ok);
                    writer.WritePropertyName("structuredContent");
                    content.RootElement.WriteTo(writer);
                    writer.WriteStartArray("content");
                    writer.WriteStartObject(); writer.WriteString("type", "text"); writer.WriteString("text", text); writer.WriteEndObject();
                    writer.WriteEndArray(); writer.WriteEndObject();
                }
                // Protocol DTOs can contain C# 11 required-member constructors; keep source compatible with C# 9.
                if (buffer.Length > 256 * 1024) throw new McpProtocolException("response_too_large", (McpErrorCode)(-32000));
                return JsonSerializer.Deserialize<CallToolResult>(Encoding.UTF8.GetString(buffer.ToArray()));
            }
        }

        internal static ResDbQueryRequest ParseCall(JsonNode parameters)
        {
            JsonElement p = Element(parameters);
            if (p.ValueKind != JsonValueKind.Object) throw Invalid();
            Unique(p, 0);
            foreach (JsonProperty field in p.EnumerateObject())
            {
                if (field.Name == "name") { if (field.Value.ValueKind != JsonValueKind.String) throw Invalid(); }
                else if (field.Name == "arguments" || field.Name == "_meta") { if (field.Value.ValueKind != JsonValueKind.Object) throw Invalid(); }
                else throw Invalid();
            }
            if (!p.TryGetProperty("name", out JsonElement name)) throw Invalid();
            string tool = name.GetString();
            ResDbQueryOperation operation;
            switch (tool)
            {
                case "resdb_status": operation = ResDbQueryOperation.Status; break;
                case "resdb_search": operation = ResDbQueryOperation.Search; break;
                case "resdb_get_asset": operation = ResDbQueryOperation.GetAsset; break;
                case "resdb_get_relations": operation = ResDbQueryOperation.GetRelations; break;
                default: throw new McpProtocolException("Unknown ResDB tool.", McpErrorCode.InvalidParams);
            }
            var request = new ResDbQueryRequest { Operation = operation };
            if (!p.TryGetProperty("arguments", out JsonElement arguments)) return request;
            bool paged = operation == ResDbQueryOperation.Search || operation == ResDbQueryOperation.GetRelations;
            bool located = operation == ResDbQueryOperation.GetAsset || operation == ResDbQueryOperation.GetRelations;
            foreach (JsonProperty field in arguments.EnumerateObject())
            {
                switch (field.Name)
                {
                    case "text" when paged: request.Text = String(field.Value, 256); break;
                    case "types" when paged:
                        if (field.Value.ValueKind != JsonValueKind.Array || field.Value.GetArrayLength() > 32) throw Invalid();
                        var types = new List<string>();
                        foreach (JsonElement type in field.Value.EnumerateArray()) types.Add(String(type, 64));
                        request.Types = types.ToArray(); break;
                    case "offset" when paged: request.Offset = Integer(field.Value); break;
                    case "limit" when paged: request.Limit = Integer(field.Value); break;
                    case "guid" when located: request.Guid = String(field.Value, 32); break;
                    case "path" when located: request.Path = String(field.Value, 1024); break;
                    case "view_id" when operation != ResDbQueryOperation.Status: request.ViewId = String(field.Value, 64); break;
                    case "direction" when operation == ResDbQueryOperation.GetRelations: request.Direction = String(field.Value, 32); break;
                    case "sort" when operation == ResDbQueryOperation.Search: request.Sort = String(field.Value, 32); break;
                    case "descending" when operation == ResDbQueryOperation.Search:
                        if (field.Value.ValueKind != JsonValueKind.True && field.Value.ValueKind != JsonValueKind.False) throw Invalid();
                        request.Descending = field.Value.GetBoolean(); break;
                    default: throw Invalid();
                }
            }
            return request;
        }

        private static void ValidateList(JsonNode parameters)
        {
            if (parameters == null) return;
            JsonElement p = Element(parameters);
            if (p.ValueKind != JsonValueKind.Object) throw Invalid();
            Unique(p, 0);
            foreach (JsonProperty field in p.EnumerateObject())
                if (field.Name != "_meta" || field.Value.ValueKind != JsonValueKind.Object) throw Invalid();
            // The complete four-tool catalog fits one page; cursors are never issued or accepted.
        }

        private static void Unique(JsonElement element, int depth)
        {
            if (depth > 32) throw Invalid();
            if (element.ValueKind == JsonValueKind.Object)
            {
                var names = new HashSet<string>(StringComparer.Ordinal);
                foreach (JsonProperty field in element.EnumerateObject())
                {
                    if (!names.Add(field.Name)) throw Invalid();
                    Unique(field.Value, depth + 1);
                }
            }
            else if (element.ValueKind == JsonValueKind.Array)
                foreach (JsonElement item in element.EnumerateArray()) Unique(item, depth + 1);
        }

        private static string String(JsonElement value, int maximum)
        {
            if (value.ValueKind != JsonValueKind.String) throw Invalid();
            string text = value.GetString();
            if (text.Length > maximum) throw Invalid();
            return text;
        }

        private static int Integer(JsonElement value)
        {
            if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out int number)) throw Invalid();
            return number;
        }

        private static McpProtocolException Invalid() => new McpProtocolException("Invalid ResDB tool parameters.", McpErrorCode.InvalidParams);

        private static JsonElement Element(JsonNode node)
        {
            if (node == null) throw Invalid();
            using (JsonDocument document = JsonDocument.Parse(node.ToJsonString())) return document.RootElement.Clone();
        }

        /// <summary>Must run on the raw HTTP body before the MCP SDK materializes JsonNode parameters.</summary>
        internal static bool ValidateRawJson(string json, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(json)) { error = "empty_json"; return false; }
            if (json.Length > 32768 || Encoding.UTF8.GetByteCount(json) > 32768) { error = "input_too_large"; return false; }
            try
            {
                var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json), true,
                    new JsonReaderState(new JsonReaderOptions { MaxDepth = 32 }));
                var objects = new Stack<HashSet<string>>();
                if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject) { error = "invalid_json"; return false; }
                objects.Push(new HashSet<string>(StringComparer.Ordinal));
                while (reader.Read())
                {
                    if (reader.TokenType == JsonTokenType.StartObject) objects.Push(new HashSet<string>(StringComparer.Ordinal));
                    else if (reader.TokenType == JsonTokenType.PropertyName)
                    {
                        if (objects.Count == 0 || !objects.Peek().Add(reader.GetString())) { error = "duplicate_property"; return false; }
                    }
                    else if (reader.TokenType == JsonTokenType.EndObject)
                    {
                        if (objects.Count == 0) { error = "invalid_json"; return false; }
                        objects.Pop();
                    }
                }
                if (objects.Count != 0) { error = "invalid_json"; return false; }
                return true;
            }
            catch (JsonException) { error = "invalid_json"; return false; }
        }

        private static Dictionary<string, object> Object(params object[] entries)
        {
            var result = new Dictionary<string, object>();
            for (int i = 0; i < entries.Length; i += 2) result.Add((string)entries[i], entries[i + 1]);
            return result;
        }

        private static object TextSchema(int maximum) => Object("type", "string", "maxLength", maximum);
        private static object Nullable(string type) => Object("type", new[] { type, "null" });
        private static object Record(Dictionary<string, object> properties, params string[] required) =>
            Object("type", "object", "properties", properties, "required", required, "additionalProperties", false);

        private static JsonElement BuildCatalog()
        {
            var statusFields = Object("project_id", TextSchema(128), "service_instance_id", TextSchema(128),
                "view_id", Nullable("string"), "has_index", Object("type", "boolean"), "can_query", Object("type", "boolean"),
                "index_state", Object("type", "string", "enum", new[] { "service_unavailable", "not_observed", "index_missing", "index_incompatible", "index_unavailable", "updating", "update_pending", "needs_rebuild", "update_failed", "ready" }),
                "updating", Object("type", "boolean"), "incremental_pending", Object("type", "boolean"),
                "needs_rebuild", Object("type", "boolean"), "has_error", Object("type", "boolean"),
                "updated_utc", Nullable("string"), "asset_count", Nullable("integer"), "dependency_count", Nullable("integer"));
            var assetFields = Object("guid", TextSchema(32), "path", TextSchema(1024), "name", Nullable("string"),
                "type", Nullable("string"), "in_scope", Object("type", "boolean"),
                "direct_dependency_count", Nullable("integer"), "referenced_by_count", Nullable("integer"));
            var responseFields = Object("ok", Object("type", "boolean"), "error_code", Nullable("string"),
                "status", Record(statusFields, new List<string>(statusFields.Keys).ToArray()),
                "assets", Object("type", "array", "maxItems", 100, "items", Record(assetFields, new List<string>(assetFields.Keys).ToArray())),
                "total", Nullable("integer"), "next_offset", Nullable("integer"), "unresolved_reference_count", Nullable("integer"),
                "relation_direction", Nullable("string"), "coverage", Object("type", "string", "const", "indexed_file_direct_relations"));
            object output = Record(responseFields, new List<string>(responseFields.Keys).ToArray());
            var tools = new List<object>();
            foreach (ResDbQueryOperation operation in Enum.GetValues(typeof(ResDbQueryOperation)))
            {
                var properties = new Dictionary<string, object>();
                bool located = operation == ResDbQueryOperation.GetAsset || operation == ResDbQueryOperation.GetRelations;
                bool paged = operation == ResDbQueryOperation.Search || operation == ResDbQueryOperation.GetRelations;
                if (located)
                {
                    properties.Add("guid", TextSchema(32)); properties.Add("path", TextSchema(1024));
                }
                if (operation != ResDbQueryOperation.Status) properties.Add("view_id", TextSchema(64));
                if (paged)
                {
                    properties.Add("text", TextSchema(256));
                    properties.Add("types", Object("type", "array", "maxItems", 32, "items", TextSchema(64)));
                    properties.Add("offset", Object("type", "integer", "minimum", 0, "maximum", int.MaxValue, "default", 0));
                    properties.Add("limit", Object("type", "integer", "minimum", 1, "maximum", 100, "default", 25));
                }
                if (operation == ResDbQueryOperation.Search)
                {
                    properties.Add("sort", Object("type", "string", "enum", new[] { "name", "type", "direct_dependencies", "referenced_by" }, "default", "name"));
                    properties.Add("descending", Object("type", "boolean", "default", false));
                }
                if (operation == ResDbQueryOperation.GetRelations)
                    properties.Add("direction", Object("type", "string", "enum", new[] { "dependencies", "referenced_by" }));
                var input = (Dictionary<string, object>)Record(properties,
                    operation == ResDbQueryOperation.GetRelations ? new[] { "direction" } : Array.Empty<string>());
                if (located) input.Add("oneOf", new[] { Object("required", new[] { "guid" }), Object("required", new[] { "path" }) });
                string name, description;
                switch (operation)
                {
                    case ResDbQueryOperation.Status: name = "resdb_status"; description = "Read current project/service and committed-index state. Does not build or repair an index."; break;
                    case ResDbQueryOperation.Search: name = "resdb_search"; description = "Search indexed names/paths with SQLite LIKE (% and _ wildcards); types are exact extensions without dots. Repeat filters/sort and returned view_id on later pages. Includes read-only package targets."; break;
                    case ResDbQueryOperation.GetAsset: name = "resdb_get_asset"; description = "Locate one indexed resource by GUID or exact project-relative path, with resolved relation counts and unresolved-reference count. Unknown outgoing package counts are null."; break;
                    default: name = "resdb_get_relations"; description = "Read resolved file-level direct dependencies or referenced_by, not transitive or complete Unity semantic references. Package outgoing queries are out of scope. Unresolved counts are unfiltered and separate from total."; break;
                }
                tools.Add(Object("name", name, "description", description, "inputSchema", input, "outputSchema", output,
                    "annotations", Object("readOnlyHint", true, "destructiveHint", false, "idempotentHint", true, "openWorldHint", false)));
            }
            using (var document = JsonDocument.Parse(JsonSerializer.Serialize(Object("tools", tools)))) return document.RootElement.Clone();
        }
    }
}
