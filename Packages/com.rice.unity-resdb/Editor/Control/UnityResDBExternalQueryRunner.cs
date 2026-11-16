#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RiceWithoutIce.UnityResDB.Editor
{
    // Pure adapter: owns no database, provider, report writer or legacy fallback.
    internal static class UnityResDBFormalBaseQueryRunner
    {
        public static async Task<bool> ProbeReadinessAsync(string projectRoot,
            UnityResDBExternalProjectConfiguration configuration, CancellationToken token,
            IUnityResDBExternalQueryTransport transport = null)
        {
            var response = await Start(projectRoot, configuration, null, false, token, transport)
                .ConfigureAwait(false);
            var root = Obj(UnityResDBJson.Parse(Encoding.UTF8.GetBytes(response)));
            return UnityResDBJson.RequireBoolean(Obj(Obj(root["result"])["data"]), "available", "Base");
        }

        public static Task<string> Start(string projectRoot,
            UnityResDBExternalProjectConfiguration configuration, string guid,
            bool requireFresh, CancellationToken token,
            IUnityResDBExternalQueryTransport transport = null)
        {
            if (configuration == null || !configuration.IsFormalBinding ||
                !configuration.MatchesProject(projectRoot, configuration.UnityVersion))
                throw new InvalidDataException("formal_base_binding_invalid");
            var operation = guid == null ? "status" : "get_base";
            if (operation == "get_base" && (guid.Length != 32 || guid.Any(c =>
                    !(c >= '0' && c <= '9') && !(c >= 'a' && c <= 'f'))))
                throw new InvalidDataException("invalid_arguments: one lowercase GUID is required.");
            var id = Guid.NewGuid().ToString("D");
            var requests = new List<object>();
            if (operation == "get_base") requests.Add(UnityResDBJson.Object(UnityResDBJson.Member("guid", guid)));
            var request = UnityResDBJson.Serialize(UnityResDBJson.Object(
                UnityResDBJson.Member("schema", "resdb-query-ipc-request-v4"),
                UnityResDBJson.Member("request_id", id),
                UnityResDBJson.Member("operation", operation),
                UnityResDBJson.Member("requests", requests),
                UnityResDBJson.Member("require_fresh", requireFresh),
                UnityResDBJson.Member("project_id", configuration.ProjectId),
                UnityResDBJson.Member("instance_id", configuration.InstanceId),
                UnityResDBJson.Member("config_hash", configuration.ConfigurationHash)));
            return Execute(configuration, operation, guid, id, request,
                transport ?? new UnityResDBNamedPipeQueryTransport(), token, requireFresh);
        }

        public static Task<string> StartPage(string projectRoot,
            UnityResDBExternalProjectConfiguration configuration, string operation, string query,
            string resourceType, string guid, int limit, string cursor, bool requireFresh,
            CancellationToken token, IUnityResDBExternalQueryTransport transport = null,
            string expectedGeneration = null)
        {
            if (configuration == null || !configuration.IsFormalBinding ||
                !configuration.MatchesProject(projectRoot, configuration.UnityVersion))
                throw new InvalidDataException("formal_base_binding_invalid");
            RequirePageArguments(operation, query, resourceType, guid, limit, cursor);
            var id = Guid.NewGuid().ToString("D");
            var member = operation == "search_base"
                ? UnityResDBJson.Object(UnityResDBJson.Member("query", query),
                    UnityResDBJson.Member("resource_type", resourceType),
                    UnityResDBJson.Member("limit", limit), UnityResDBJson.Member("cursor", cursor))
                : UnityResDBJson.Object(UnityResDBJson.Member("guid", guid),
                    UnityResDBJson.Member("limit", limit), UnityResDBJson.Member("cursor", cursor));
            var request = UnityResDBJson.Serialize(UnityResDBJson.Object(
                UnityResDBJson.Member("schema", "resdb-query-ipc-request-v4"),
                UnityResDBJson.Member("request_id", id), UnityResDBJson.Member("operation", operation),
                UnityResDBJson.Member("requests", new object[] { member }),
                UnityResDBJson.Member("require_fresh", requireFresh),
                UnityResDBJson.Member("project_id", configuration.ProjectId),
                UnityResDBJson.Member("instance_id", configuration.InstanceId),
                UnityResDBJson.Member("config_hash", configuration.ConfigurationHash)));
            return ExecutePage(configuration, operation, query, resourceType, guid, limit, id,
                request, transport ?? new UnityResDBNamedPipeQueryTransport(), token, expectedGeneration, requireFresh);
        }

        private static async Task<string> ExecutePage(UnityResDBExternalProjectConfiguration configuration,
            string operation, string query, string resourceType, string guid, int limit, string id,
            byte[] request, IUnityResDBExternalQueryTransport transport, CancellationToken token,
            string expectedGeneration, bool requireFresh)
        {
            using (var budget = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                budget.CancelAfter(15000);
                var bytes = await transport.RoundTripAsync("unity-resdb-v1-" + configuration.InstanceId,
                    request, budget.Token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                ValidateObservedPageResponse(bytes, id, operation, configuration.ProjectId, configuration.InstanceId,
                    configuration.ConfigurationHash, query, resourceType, guid, limit, expectedGeneration, requireFresh);
                return new UTF8Encoding(false, true).GetString(bytes);
            }
        }

        internal static void RequirePageArguments(string operation, string query, string resourceType,
            string guid, int limit, string cursor)
        {
            RequirePageArgument(limit >= 1 && limit <= 200 && (cursor == null ||
                cursor.Length > 0 && cursor.Length <= 4096 && cursor.All(c =>
                    c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-' || c == '_')));
            if (operation == "search_base")
                RequirePageArgument(query != null && query.Length <= 512 && !string.IsNullOrWhiteSpace(query) &&
                    query.IndexOf('\0') < 0 && ValidUnicode(query) && guid == null &&
                    (resourceType == null || resourceType == "Material" || resourceType == "Animation"));
            else RequirePageArgument((operation == "base_dependencies" || operation == "base_references") &&
                query == null && resourceType == null && Hex(guid, 32));
        }

        private static void RequirePageArgument(bool valid)
        {
            if (!valid) throw new InvalidDataException("invalid_arguments: The Base page query arguments are invalid.");
        }

        public static void ValidatePageResponse(byte[] bytes, string request, string operation,
            string project, string instance, string config, string query, string resourceType,
            string guid, int limit, string expectedGeneration = null)
        {
            RequirePageArguments(operation, query, resourceType, guid, limit, null);
            if (bytes == null || bytes.Length < 2 || bytes.Length > 8 * 1024 * 1024)
                throw new InvalidDataException("formal_base_response_size");
            var root = Obj(UnityResDBJson.Parse(bytes));
            Exact(root, "error", "ok", "request_id", "result", "schema");
            Require(Text(root, "schema") == "resdb-query-ipc-response-v3" && Text(root, "request_id") == request);
            if (!UnityResDBJson.RequireBoolean(root, "ok", "Base"))
            {
                var error = Obj(root["error"]); Exact(error, "code", "message");
                var code = Text(error, "code");
                Require(root["result"] == null && new[] { "query_unavailable", "resource_not_in_scope",
                    "freshness_required", "query_result_too_large", "query_budget_exceeded", "invalid_arguments",
                    "invalid_cursor", "generation_changed", "server_busy", "queue_timeout", "query_failed",
                    "operation_retired" }.Contains(code));
                throw new InvalidDataException(code + ": " + Text(error, "message"));
            }
            Require(root["error"] == null);
            var value = Obj(root["result"]);
            Exact(value, "schema", "operation", "mode", "publication_state", "generation", "project_id", "instance_id",
                "config_hash", "coverage", "view", "query", "resource_type", "guid", "limit", "items", "returned_count",
                "has_more", "next_cursor", "target_in_base", "watermark_state");
            Require(Text(value, "schema") == "resdb-resource-base-page-v1" && Text(value, "operation") == operation &&
                Text(value, "mode") == "BaseOnly" && Text(value, "project_id") == project &&
                Text(value, "instance_id") == instance && Text(value, "config_hash") == config &&
                Text(value, "view") == "stored_base_facts" && Text(value, "watermark_state") == "not_observed" &&
                Equals(value["query"], query) && Equals(value["resource_type"], resourceType) && Equals(value["guid"], guid) &&
                UnityResDBJson.RequireInteger(value, "limit", "Base") == limit);
            Generation(value); Coverage(Obj(value["coverage"]));
            if (expectedGeneration != null && Text(value, "generation") != expectedGeneration)
                throw new InvalidDataException("generation_changed: The selected generation changed.");
            var rows = UnityResDBJson.RequireArray(value["items"], "Base");
            var more = UnityResDBJson.RequireBoolean(value, "has_more", "Base");
            Require(rows.Count <= limit && UnityResDBJson.RequireInteger(value, "returned_count", "Base") == rows.Count &&
                (more ? rows.Count == limit && value["next_cursor"] is string : value["next_cursor"] == null));
            if (more) RequirePageArguments(operation, query, resourceType, guid, limit, Text(value, "next_cursor"));
            Require(operation == "search_base" ? value["target_in_base"] == null : value["target_in_base"] is bool);
            if (operation == "base_dependencies") Require((bool)value["target_in_base"]);
            string previousPath = null, previousGuid = null;
            long previousOrdinal = -1;
            foreach (var item in rows)
            {
                var row = Obj(item); Exact(row, "identity", "fact");
                var identity = Obj(row["identity"]); var sourceGuid = Text(identity, "resource_guid");
                Identity(identity, sourceGuid);
                var path = Text(identity, "logical_path");
                Require(Logical(path));
                foreach (var field in new[] { "strategy_version", "base_schema_version", "enrichment_schema_version" })
                    Require(!string.IsNullOrWhiteSpace(Text(identity, field)));
                if (operation == "search_base")
                {
                    Require(row["fact"] == null && path.IndexOf(query, StringComparison.Ordinal) >= 0 &&
                        (resourceType == null || Text(identity, "resource_type") == resourceType));
                    if (previousPath != null) Require(Binary(previousPath, path) < 0 ||
                        Binary(previousPath, path) == 0 && Binary(previousGuid, sourceGuid) < 0);
                }
                else
                {
                    var fact = Obj(row["fact"]); ValidatePageFact(fact, sourceGuid, path);
                    var ordinal = UnityResDBJson.RequireInteger(fact, "ordinal", "Base");
                    Require(operation == "base_dependencies" ? sourceGuid == guid : Text(fact, "target_guid") == guid);
                    if (previousGuid != null) Require(operation == "base_dependencies"
                        ? ordinal > previousOrdinal
                        : Binary(previousGuid, sourceGuid) < 0 || previousGuid == sourceGuid && ordinal > previousOrdinal);
                    previousOrdinal = ordinal;
                }
                previousGuid = sourceGuid; previousPath = path;
            }
        }

        private static void ValidatePageFact(IDictionary<string, object> row, string guid, string path)
        {
            Exact(row, "resource_guid", "ordinal", "target_guid", "relation", "target_state", "source_path", "provider",
                "source_document", "field_path", "source_line", "source_column", "target_file_id", "serialized_type");
            Require(Text(row, "resource_guid") == guid && Text(row, "source_path") == path && Hex(Text(row, "target_guid"), 32) &&
                UnityResDBJson.RequireInteger(row, "ordinal", "Base") >= 0);
            foreach (var field in new[] { "relation", "target_state", "provider", "field_path" })
                Require(!string.IsNullOrWhiteSpace(Text(row, field)));
            Decimal(row["source_line"], false); Decimal(row["source_column"], false); Decimal(row["target_file_id"], true);
            Require(long.Parse((string)row["source_line"], CultureInfo.InvariantCulture) >= 0 &&
                long.Parse((string)row["source_column"], CultureInfo.InvariantCulture) >= 0);
            if (row["serialized_type"] != null)
            {
                var n = UnityResDBJson.RequireInteger(row, "serialized_type", "Base");
                Require(n >= int.MinValue && n <= int.MaxValue);
            }
            if (row["source_document"] == null) return;
            var doc = Obj(row["source_document"]); Exact(doc, "document_index", "class_id", "anchor", "stripped");
            if (doc["document_index"] != null)
            {
                var index = UnityResDBJson.RequireInteger(doc, "document_index", "Base");
                Require(index >= 0 && index <= int.MaxValue);
            }
            Decimal(doc["class_id"], true); Decimal(doc["anchor"], true);
            Require(doc["stripped"] == null || doc["stripped"] is bool);
        }

        private static bool ValidUnicode(string value)
        {
            for (var i = 0; i < value.Length; i++)
                if (char.IsSurrogate(value[i]) && (!char.IsHighSurrogate(value[i]) || ++i >= value.Length || !char.IsLowSurrogate(value[i])))
                    return false;
            return true;
        }
        private static bool Logical(string path) => !string.IsNullOrWhiteSpace(path) && ValidUnicode(path) &&
            path.IndexOf('\0') < 0 && path.IndexOf('\\') < 0 && !path.StartsWith("/", StringComparison.Ordinal) &&
            path.Split('/').All(p => p.Length > 0 && p != "." && p != "..");
        private static int Binary(string first, string second)
        {
            var a = Encoding.UTF8.GetBytes(first); var b = Encoding.UTF8.GetBytes(second);
            for (var i = 0; i < Math.Min(a.Length, b.Length); i++) if (a[i] != b[i]) return a[i].CompareTo(b[i]);
            return a.Length.CompareTo(b.Length);
        }

        private static async Task<string> Execute(UnityResDBExternalProjectConfiguration configuration,
            string operation, string guid, string id, byte[] request,
            IUnityResDBExternalQueryTransport transport, CancellationToken token, bool requireFresh)
        {
            using (var budget = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                budget.CancelAfter(15000);
                var bytes = await transport.RoundTripAsync("unity-resdb-v1-" + configuration.InstanceId,
                    request, budget.Token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                ValidateObservedResponse(bytes, id, operation, configuration.ProjectId,
                    configuration.InstanceId, configuration.ConfigurationHash, guid, requireFresh);
                return new UTF8Encoding(false, true).GetString(bytes);
            }
        }

        public static void ValidateResponse(byte[] bytes, string request, string operation,
            string project, string instance, string config, string guid)
        {
            if (bytes == null || bytes.Length < 2 || bytes.Length > 8 * 1024 * 1024)
                throw new InvalidDataException("formal_base_response_size");
            var root = Obj(UnityResDBJson.Parse(bytes));
            Exact(root, "error", "ok", "request_id", "result", "schema");
            Require(Text(root, "schema") == "resdb-query-ipc-response-v2" && Text(root, "request_id") == request);
            if (!UnityResDBJson.RequireBoolean(root, "ok", "Base"))
            {
                var error = Obj(root["error"]); Exact(error, "code", "message");
                var code = Text(error, "code");
                Require(root["result"] == null && new[] { "query_unavailable", "resource_not_in_scope",
                    "resource_identity_mismatch", "freshness_required", "query_result_too_large",
                    "query_budget_exceeded", "invalid_arguments", "server_busy", "queue_timeout",
                    "operation_retired", "query_failed" }.Contains(code));
                throw new InvalidDataException(code + ": " + Text(error, "message"));
            }
            Require(root["error"] == null);
            var value = Obj(root["result"]);
            Require(Text(value, "project_id") == project && Text(value, "instance_id") == instance &&
                Text(value, "config_hash") == config && Text(value, "mode") == "BaseOnly");
            if (operation == "status")
            {
                Exact(value, "schema", "mode", "project_id", "instance_id", "config_hash", "available",
                    "reason", "supported_resource_types", "publication_state", "generation", "coverage", "watermark_state");
                Require(Text(value, "schema") == "resdb-resource-base-status-v1" &&
                    Text(value, "watermark_state") == "not_observed" &&
                    UnityResDBJson.RequireStringArray(value, "supported_resource_types", "Base").SequenceEqual(new[] { "Material", "Animation" }));
                if (UnityResDBJson.RequireBoolean(value, "available", "Base"))
                {
                    Generation(value); Coverage(Obj(value["coverage"]));
                    Require(Text(value, "reason") == "base_available");
                }
                else Require(value["coverage"] == null && value["generation"] == null &&
                    Text(value, "publication_state") == "unavailable" &&
                    new[] { "no_published_base", "incompatible_published_base", "invalid_published_base", "scope_baseline_required" }.Contains(Text(value, "reason")));
                return;
            }
            Exact(value, "schema", "mode", "publication_state", "generation", "project_id", "instance_id", "config_hash",
                "coverage", "identity", "status", "reason", "facts", "diagnostics", "deferred_fields", "descriptor_identity", "enrichment_job_created");
            Require(operation == "get_base" && Text(value, "schema") == "resdb-resource-base-query-v1" &&
                Text(value, "status") == "Complete" && Text(value, "reason") == "base_complete" &&
                !UnityResDBJson.RequireBoolean(value, "enrichment_job_created", "Base"));
            Generation(value); Coverage(Obj(value["coverage"]));
            var identity = Obj(value["identity"]); Identity(identity, guid);
            var total = 0;
            foreach (var field in new[] { "facts", "diagnostics", "deferred_fields" })
            {
                var rows = UnityResDBJson.RequireArray(value[field], field); total += rows.Count;
                for (var i = 0; i < rows.Count; i++)
                {
                    var row = Obj(rows[i]);
                    Require(Text(row, "resource_guid") == guid && UnityResDBJson.RequireInteger(row, "ordinal", field) == i);
                    if (field == "facts")
                    {
                        Exact(row, "resource_guid", "ordinal", "target_guid", "relation", "target_state", "source_path", "provider",
                            "source_document", "field_path", "source_line", "source_column", "target_file_id", "serialized_type");
                        Decimal(row["source_line"], false); Decimal(row["source_column"], false); Decimal(row["target_file_id"], true);
                    }
                    else if (field == "diagnostics")
                    {
                        Exact(row, "resource_guid", "ordinal", "code", "relation", "source_path", "source_document", "field_path",
                            "line", "column", "raw_guid", "raw_file_id", "raw_serialized_type");
                        Decimal(row["line"], true); Decimal(row["column"], true);
                    }
                    else Exact(row, "resource_guid", "ordinal", "field_path");
                    if (field != "deferred_fields" && row["source_document"] != null)
                    {
                        var doc = Obj(row["source_document"]); Exact(doc, "document_index", "class_id", "anchor", "stripped");
                        Decimal(doc["class_id"], field == "facts"); Decimal(doc["anchor"], field == "facts");
                    }
                }
            }
            Require(total <= 4096);
            var deferred = UnityResDBJson.RequireArray(value["deferred_fields"], "Base");
            Require((deferred.Count == 0) == (value["descriptor_identity"] == null));
            if (deferred.Count != 0)
            {
                var descriptor = Obj(value["descriptor_identity"]); Identity(descriptor, guid);
                Require(identity.All(p => descriptor.ContainsKey(p.Key) && Equals(p.Value, descriptor[p.Key])));
            }
        }

        // v4 keeps the original payload strict and validates the independent live proof.
        // The original v2/v3 validators remain available for their explicit protocol controls.
        public static void ValidateObservedResponse(byte[] bytes, string request, string operation,
            string project, string instance, string config, string guid, bool requireFresh = false)
        {
            var root = ObservedEnvelope(bytes, request);
            var legacy = LegacyEnvelope(root, "resdb-query-ipc-response-v2");
            ValidateResponse(legacy, request, operation, project, instance, config, guid);
            ValidateFreshness(Obj(Obj(root["result"])["freshness"]),
                Obj(Obj(root["result"])["data"]), project, instance, config, requireFresh);
        }

        public static void ValidateObservedPageResponse(byte[] bytes, string request, string operation,
            string project, string instance, string config, string query, string resourceType,
            string guid, int limit, string expectedGeneration = null, bool requireFresh = false)
        {
            var root = ObservedEnvelope(bytes, request);
            var legacy = LegacyEnvelope(root, "resdb-query-ipc-response-v3");
            ValidatePageResponse(legacy, request, operation, project, instance, config,
                query, resourceType, guid, limit, expectedGeneration);
            ValidateFreshness(Obj(Obj(root["result"])["freshness"]),
                Obj(Obj(root["result"])["data"]), project, instance, config, requireFresh);
        }

        private static IDictionary<string, object> ObservedEnvelope(byte[] bytes, string request)
        {
            if (bytes == null || bytes.Length < 2 || bytes.Length > 8 * 1024 * 1024)
                throw new InvalidDataException("formal_base_response_size");
            var root = Obj(UnityResDBJson.Parse(bytes));
            Exact(root, "error", "ok", "request_id", "result", "schema");
            Require(Text(root, "schema") == "resdb-query-ipc-response-v4" && Text(root, "request_id") == request);
            if (UnityResDBJson.RequireBoolean(root, "ok", "Base"))
            {
                Require(root["error"] == null);
                var result = Obj(root["result"]);
                Exact(result, "schema", "data", "freshness");
                Require(Text(result, "schema") == "resdb-resource-base-observed-v1");
                Obj(result["data"]); Obj(result["freshness"]);
            }
            return root;
        }

        private static byte[] LegacyEnvelope(IDictionary<string, object> root, string schema)
        {
            return UnityResDBJson.Serialize(UnityResDBJson.Object(
                UnityResDBJson.Member("schema", schema),
                UnityResDBJson.Member("request_id", root["request_id"]),
                UnityResDBJson.Member("ok", root["ok"]),
                UnityResDBJson.Member("error", root["error"]),
                UnityResDBJson.Member("result", (bool)root["ok"] ? Obj(root["result"])["data"] : root["result"])));
        }

        private static void ValidateFreshness(IDictionary<string, object> proof, IDictionary<string, object> data,
            string project, string instance, string config, bool requireFresh)
        {
            Exact(proof, "schema", "basis", "state", "reason", "project_id", "instance_id", "config_hash",
                "selected_generation", "producer_session_id", "producer_epoch", "queue_epoch",
                "observed_watermark", "applied_watermark", "applied_generation", "applied_receipt_sha256");
            Require(Text(proof, "schema") == "resdb-formal-base-freshness-v1" &&
                Text(proof, "basis") == "unity_import_callbacks" && Text(proof, "project_id") == project &&
                Text(proof, "instance_id") == instance && Text(proof, "config_hash") == config &&
                Equals(proof["selected_generation"], data["generation"]));
            var state = Text(proof, "state"); var reason = Text(proof, "reason");
            var producerFields = new[] { "producer_session_id", "producer_epoch", "queue_epoch" };
            var appliedFields = new[] { "observed_watermark", "applied_watermark", "applied_generation", "applied_receipt_sha256" };
            if (state == "fresh" || state == "pending")
            {
                foreach (var key in producerFields) UnityResDBProtocol.RequireUuidV4(Text(proof, key), key);
                UnityResDBProtocol.RequireUuidV4(Text(proof, "applied_generation"), "applied_generation");
                Require(proof["selected_generation"] != null &&
                    Equals(proof["selected_generation"], proof["applied_generation"]) && Hex(Text(proof, "applied_receipt_sha256"), 64));
                var observed = UnityResDBJson.RequireInteger(proof, "observed_watermark", "Base");
                var applied = UnityResDBJson.RequireInteger(proof, "applied_watermark", "Base");
                Require(applied >= 0 && observed <= 100000 && applied <= observed &&
                    (state == "fresh" ? reason == "caught_up" && observed == applied : reason == "changes_pending" && applied < observed));
            }
            else if (state == "unavailable" && reason == "baseline_required")
            {
                foreach (var key in producerFields) UnityResDBProtocol.RequireUuidV4(Text(proof, key), key);
                Require(appliedFields.All(key => proof[key] == null));
            }
            else
            {
                Require(state == "not_observed" && reason == "not_observed" || state == "unavailable" &&
                    new[] { "producer_unavailable", "observation_gap", "applied_binding_invalid", "query_state_changed" }.Contains(reason));
                Require(producerFields.Concat(appliedFields).All(key => proof[key] == null));
            }
            Require(!requireFresh || state == "fresh");
        }

        private static void Coverage(IDictionary<string, object> c)
        {
            Exact(c, "resource_types", "roots", "exclusions", "roots_hash", "exclusions_hash", "expected_hash",
                "expected_count", "complete_count", "excluded_other_type_count", "watermark_state");
            Require(UnityResDBJson.RequireStringArray(c, "resource_types", "Base").SequenceEqual(new[] { "Material", "Animation" }) &&
                Text(c, "watermark_state") == "not_observed");
            var count = UnityResDBJson.RequireInteger(c, "expected_count", "Base");
            Require(count >= 0 && count == UnityResDBJson.RequireInteger(c, "complete_count", "Base") &&
                UnityResDBJson.RequireInteger(c, "excluded_other_type_count", "Base") >= 0);
            foreach (var key in new[] { "roots_hash", "exclusions_hash", "expected_hash" }) Require(Hex(Text(c, key), 64));
            UnityResDBJson.RequireStringArray(c, "roots", "Base"); UnityResDBJson.RequireStringArray(c, "exclusions", "Base");
        }
        private static void Identity(IDictionary<string, object> i, string guid)
        {
            Exact(i, "resource_guid", "logical_path", "source_hash", "build_epoch", "strategy_version",
                "base_schema_version", "enrichment_schema_version", "resource_type");
            Require(Text(i, "resource_guid") == guid && Hex(guid, 32) && Hex(Text(i, "source_hash"), 64));
            UnityResDBProtocol.RequireUuidV4(Text(i, "build_epoch"), "build_epoch");
            Require(new[] { "Material", "Animation" }.Contains(Text(i, "resource_type")));
        }
        private static bool Hex(string s, int n) => s != null && s.Length == n && s.All(c =>
            c >= '0' && c <= '9' || c >= 'a' && c <= 'f');
        private static void Generation(IDictionary<string, object> v)
        {
            UnityResDBProtocol.RequireUuidV4(Text(v, "generation"), "generation");
            Require(Text(v, "publication_state") == "published");
        }
        private static void Decimal(object value, bool nullable)
        {
            if (value == null && nullable) return;
            var text = value as string;
            Require(text != null && long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var _));
            Require(long.Parse(text, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) == text);
        }
        private static IDictionary<string, object> Obj(object v) => UnityResDBJson.RequireObject(v, "Base");
        private static string Text(IDictionary<string, object> v, string key) => UnityResDBJson.RequireString(v, key, "Base");
        private static void Exact(IDictionary<string, object> v, params string[] keys) => UnityResDBJson.RequireExactMembers(v, "Base", keys);
        private static void Require(bool v) { if (!v) throw new InvalidDataException("formal_base_response_invalid"); }
    }
}
