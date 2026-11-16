using Microsoft.Data.Sqlite;
using Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

internal sealed partial class FormalResourceBaseQuerySession
{
    internal FormalBaseWirePage QueryPage(string operation, string? query, string? resourceType,
        string? guid, int limit, string? cursorText, CancellationToken token, FormalBaseQueryBudget budget)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        token.ThrowIfCancellationRequested();
        if (limit is < 1 or > 200 || operation is not ("search_base" or "base_dependencies" or "base_references"))
            throw new FormalBaseQueryException("invalid_arguments");
        var search = operation == "search_base";
        if (search ? string.IsNullOrWhiteSpace(query) || query.Length > 512 || query.Contains('\0') ||
                     resourceType is not (null or "Material" or "Animation") || guid != null :
                     query != null || resourceType != null || !FormalBaseQueryWireProtocol.Hex(guid, 32))
            throw new FormalBaseQueryException("invalid_arguments");
        if (query != null) FormalBasePageCursor.RequireUnicode(query);
        FormalBasePageCursor? cursor = cursorText == null ? null : FormalBasePageCursor.Decode(cursorText);
        if (cursor != null)
        {
            if (cursor.Operation != operation || cursor.ProjectId != projectId || cursor.InstanceId != instanceId ||
                cursor.ConfigHash != configHash || cursor.Query != query || cursor.ResourceType != resourceType ||
                cursor.Guid != guid || cursor.Limit != limit)
                throw new FormalBaseQueryException("invalid_cursor");
            if (cursor.Generation != generation) throw new FormalBaseQueryException("generation_changed");
            if (search ? cursor.LastPath == null || !FormalBaseQueryWireProtocol.Hex(cursor.LastGuid, 32) || cursor.LastOrdinal != null :
                !FormalBaseQueryWireProtocol.Hex(cursor.LastGuid, 32) || cursor.LastOrdinal is null or < 0 || cursor.LastPath != null)
                throw new FormalBaseQueryException("invalid_cursor");
            if (operation == "base_dependencies" && cursor.LastGuid != guid)
                throw new FormalBaseQueryException("invalid_cursor");
        }
        using var interrupt = FormalBaseSnapshotStore.RegisterQueryInterrupt(connection, token);
        bool? targetInBase = null;
        if (!search)
        {
            using var root = connection.CreateCommand();
            root.CommandText = "SELECT 1 FROM formal_base_expected WHERE resource_guid=$g";
            root.Parameters.AddWithValue("$g", guid);
            targetInBase = root.ExecuteScalar() != null;
            if (operation == "base_dependencies" && targetInBase != true)
                throw new KeyNotFoundException("resource_not_in_scope");
        }
        var identityColumns = new[] { "e.resource_guid", "e.logical_path", "e.source_hash", "e.build_epoch",
            "e.strategy_version", "e.base_schema_version", "e.enrichment_schema_version", "e.resource_type" };
        var factColumns = new[] { "f.resource_guid", "f.ordinal", "f.target_guid", "f.relation", "f.target_state", "f.source_path",
            "f.provider", "f.document_index", "f.document_class_id", "f.document_anchor", "f.document_stripped", "f.field_path",
            "f.source_line", "f.source_column", "f.target_file_id", "f.serialized_type" };
        var columns = search ? identityColumns : identityColumns.Concat(factColumns).ToArray();
        var table = "formal_base_expected e JOIN formal_base_results r ON r.resource_guid=e.resource_guid";
        var where = "r.status='Complete' AND r.can_commit=1";
        string order;
        if (search)
        {
            where += " AND instr(e.logical_path,$query)>0 AND ($type IS NULL OR e.resource_type=$type)";
            if (cursor != null) where += " AND (e.logical_path COLLATE BINARY>$path OR (e.logical_path COLLATE BINARY=$path AND e.resource_guid COLLATE BINARY>$lastGuid))";
            order = "e.logical_path COLLATE BINARY,e.resource_guid COLLATE BINARY";
        }
        else
        {
            table += " JOIN formal_base_facts f ON f.resource_guid=e.resource_guid";
            where += operation == "base_dependencies" ? " AND f.resource_guid=$guid" : " AND f.target_guid=$guid";
            if (cursor != null) where += " AND (f.resource_guid COLLATE BINARY>$lastGuid OR (f.resource_guid COLLATE BINARY=$lastGuid AND f.ordinal>$ordinal))";
            order = "f.resource_guid COLLATE BINARY,f.ordinal";
        }
        var selection = " FROM " + table + " WHERE " + where + " ORDER BY " + order + " LIMIT $fetch";
        SqliteCommand Prepare(string select)
        {
            var command = connection.CreateCommand();
            command.CommandText = "SELECT " + select + selection;
            command.Parameters.AddWithValue("$fetch", limit + 1);
            if (search)
            {
                command.Parameters.AddWithValue("$query", query);
                command.Parameters.AddWithValue("$type", (object?)resourceType ?? DBNull.Value);
                if (cursor != null) command.Parameters.AddWithValue("$path", cursor.LastPath);
            }
            else command.Parameters.AddWithValue("$guid", guid);
            if (cursor != null)
            {
                command.Parameters.AddWithValue("$lastGuid", cursor.LastGuid);
                if (!search) command.Parameters.AddWithValue("$ordinal", cursor.LastOrdinal);
            }
            return command;
        }
        // Fetch only lengths before allocating payload strings. The same bounded
        // selection is used for materialization in this immutable generation.
        using (var sizing = Prepare(string.Join(",", columns.Select(c => "coalesce(length(CAST(" + c + " AS BLOB)),0)"))))
        using (var sizes = sizing.ExecuteReader())
            while (sizes.Read())
            {
                token.ThrowIfCancellationRequested();
                long bytes = 0;
                for (var i = 0; i < sizes.FieldCount; i++) bytes = checked(bytes + sizes.GetInt64(i));
                budget.Reserve(bytes, true);
            }
        var items = new List<FormalBaseWirePageItem>();
        using (var command = Prepare(string.Join(",", columns)))
        using (var rows = command.ExecuteReader())
            while (rows.Read())
            {
                token.ThrowIfCancellationRequested();
                budget.Materialized();
                var identity = new FormalBaseWireIdentity(rows.GetString(0), rows.GetString(1), rows.GetString(2), rows.GetString(3),
                    rows.GetString(4), rows.GetString(5), rows.GetString(6), rows.GetString(7));
                FormalBaseWireFact? fact = null;
                if (!search)
                {
                    var document = rows.IsDBNull(15) && rows.IsDBNull(16) && rows.IsDBNull(17) && rows.IsDBNull(18) ? null :
                        new FormalBaseWireDocument(NInt(rows, 15), Number(NLong(rows, 16)), Number(NLong(rows, 17)), NBool(rows, 18));
                    fact = new(rows.GetString(8), rows.GetInt32(9), rows.GetString(10), rows.GetString(11), rows.GetString(12),
                        rows.GetString(13), rows.GetString(14), document, rows.GetString(19), Number(rows.GetInt64(20))!,
                        Number(rows.GetInt64(21))!, Number(NLong(rows, 22)), NInt(rows, 23));
                }
                items.Add(new(identity, fact));
            }
        var more = items.Count > limit;
        if (more) items.RemoveAt(items.Count - 1);
        string? next = null;
        if (more)
        {
            var last = items[^1];
            next = new FormalBasePageCursor(FormalBasePageCursor.CurrentVersion, operation, projectId, instanceId, configHash,
                generation, query, resourceType, guid, limit, FormalBasePageCursor.Sort,
                search ? last.Identity.LogicalPath : null, last.Identity.ResourceGuid, last.Fact?.Ordinal).Encode();
        }
        return new("resdb-resource-base-page-v1", operation, "BaseOnly", "published", generation, projectId, instanceId, configHash,
            FormalBaseWireCoverage.From(ReadCoverage(token)), "stored_base_facts", query, resourceType, guid, limit,
            items.ToArray(), items.Count, more, next, targetInBase, "not_observed");
    }

    private static string? Number(long? value) => value?.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
