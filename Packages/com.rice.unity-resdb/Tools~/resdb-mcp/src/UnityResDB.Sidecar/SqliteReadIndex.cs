using Microsoft.Data.Sqlite;
using System.Text;

namespace Rice.UnityResDB.Sidecar;

internal sealed class SqliteReadIndex : IReadIndex
{
    private readonly object sync = new();
    private readonly SqliteConnection connection;
    private bool disposed;

    private SqliteReadIndex(
        SqliteConnection connection,
        string databasePath,
        ReadQueryContext context,
        bool fullValidationPerformed)
    {
        this.connection = connection ?? throw new ArgumentNullException(nameof(connection));
        DatabasePath = databasePath;
        Context = context ?? throw new ArgumentNullException(nameof(context));
        FullValidationPerformed = fullValidationPerformed;
    }

    public ReadQueryContext Context { get; }

    public string DatabasePath { get; }

    public bool FullValidationPerformed { get; }

    public static SqliteReadIndex OpenActive(
        string projectRoot,
        CancellationToken cancellationToken = default)
    {
        var project = ProjectContext.Load(projectRoot);
        var state = new ConsumerStateStore(project).Read() ?? throw new InvalidOperationException(
            "No consumer state exists for the selected project checkout.");
        state.ValidateOwner(project, GenerationBuilder.ConsumerVersion);
        if (string.Equals(state.Phase, "unavailable", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Consumer state does not expose a complete query generation.");
        }

        var active = state.Active ?? throw new InvalidOperationException(
            "Consumer state has no active complete SQLite generation.");
        return OpenActive(project, active, cancellationToken);
    }

    internal static SqliteReadIndex OpenActive(
        ProjectContext project,
        ConsumerActive active,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(active);
        if (!string.Equals(
                active.SettingsHash,
                project.Settings.SettingsHash,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "Consumer active settings do not match the selected project.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var databasePath = SqliteGenerationLayout.ResolveActiveDatabasePath(project, active);
        SqliteGenerationLayout.RequireDirectoryShape(project, databasePath);
        var connection = SqliteIndex.OpenValidatedActive(
            databasePath,
            project,
            active,
            GenerationBuilder.ConsumerVersion,
            out var manifest,
            out var fullValidationPerformed,
            cancellationToken);
        try
        {
            return new SqliteReadIndex(
                connection,
                databasePath,
                ReadQueryContext.FromManifest(manifest, active.AppliedSequence),
                fullValidationPerformed);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public ReadQueryPage<AssetRecord> Search(
        string query,
        int offset = 0,
        int limit = ReadQueryLimits.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        ReadQueryLimits.ValidatePage(offset, limit);
        var normalizedQuery = ReadQueryInput.NormalizeSearchQuery(query);
        lock (sync)
        {
            RequireNotDisposed();
            using var command = connection.CreateCommand();
            PrepareCommand(command);
            command.CommandText = """
                WITH selected AS (
                  SELECT guid, path, normalized_path, name, normalized_name,
                         extension, main_type, importer_type
                  FROM assets
                  WHERE instr(normalized_path, $query) > 0
                     OR instr(normalized_name, $query) > 0
                  ORDER BY normalized_path COLLATE RESDB_ORDINAL_V1,
                           path COLLATE RESDB_ORDINAL_V1,
                           guid
                  LIMIT $fetch OFFSET $offset
                )
                SELECT selected.guid, selected.path, selected.normalized_path,
                       selected.name, selected.normalized_name, selected.extension,
                       selected.main_type, selected.importer_type,
                       NULL AS depth, labels.label_ordinal, labels.label
                FROM selected
                LEFT JOIN asset_labels AS labels
                  ON labels.asset_guid = selected.guid
                ORDER BY selected.normalized_path COLLATE RESDB_ORDINAL_V1,
                         selected.path COLLATE RESDB_ORDINAL_V1,
                         selected.guid,
                         labels.label_ordinal;
                """;
            command.Parameters.AddWithValue("$query", normalizedQuery);
            command.Parameters.AddWithValue("$fetch", limit + 1);
            command.Parameters.AddWithValue("$offset", offset);
            var rows = ReadRows(command, cancellationToken);
            return CreateAssetPage(rows, offset, limit);
        }
    }

    public ReadGetResult Get(
        string guid,
        CancellationToken cancellationToken = default)
    {
        ReadQueryInput.RequireGuid(guid);
        lock (sync)
        {
            RequireNotDisposed();
            using var command = connection.CreateCommand();
            PrepareCommand(command);
            command.CommandText = """
                SELECT assets.guid, assets.path, assets.normalized_path,
                       assets.name, assets.normalized_name, assets.extension,
                       assets.main_type, assets.importer_type,
                       NULL AS depth, labels.label_ordinal, labels.label
                FROM assets
                LEFT JOIN asset_labels AS labels
                  ON labels.asset_guid = assets.guid
                WHERE assets.guid = $guid
                ORDER BY labels.label_ordinal;
                """;
            command.Parameters.AddWithValue("$guid", guid);
            var rows = ReadRows(command, cancellationToken);
            if (rows.Count > 1)
            {
                throw new InvalidDataException(
                    "SQLite Get returned more than one Asset identity.");
            }

            return new ReadGetResult(Context, rows.Count == 0 ? null : rows[0].Asset);
        }
    }

    public IReadOnlyList<ReadGetResult> GetMany(
        IReadOnlyList<string> guids,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(guids);
        if (guids.Count is < 1 or > 128)
        {
            throw new ArgumentOutOfRangeException(
                nameof(guids),
                "Get batch must contain between 1 and 128 GUIDs.");
        }

        foreach (var guid in guids)
        {
            ReadQueryInput.RequireGuid(guid);
        }

        lock (sync)
        {
            RequireNotDisposed();
            using var command = connection.CreateCommand();
            PrepareCommand(command);
            var values = new StringBuilder();
            for (var index = 0; index < guids.Count; index++)
            {
                if (index > 0)
                {
                    values.Append(',');
                }

                var parameter = "$guid" + index;
                values.Append('(')
                    .Append(index)
                    .Append(',')
                    .Append(parameter)
                    .Append(')');
                command.Parameters.AddWithValue(parameter, guids[index]);
            }

            command.CommandText = """
                WITH requested(request_ordinal, requested_guid) AS (
                  VALUES
                """ + values + """
                )
                SELECT requested.request_ordinal, requested.requested_guid,
                       assets.guid, assets.path, assets.normalized_path,
                       assets.name, assets.normalized_name, assets.extension,
                       assets.main_type, assets.importer_type,
                       NULL AS depth, labels.label_ordinal, labels.label
                FROM requested
                LEFT JOIN assets ON assets.guid = requested.requested_guid
                LEFT JOIN asset_labels AS labels ON labels.asset_guid = assets.guid
                ORDER BY requested.request_ordinal, labels.label_ordinal;
                """;
            return ReadGetBatch(command, guids, cancellationToken);
        }
    }

    public ReadQueryPage<ReadGraphResult> Dependencies(
        string guid,
        int maxDepth = 1,
        int offset = 0,
        int limit = ReadQueryLimits.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        return Traverse(
            guid,
            maxDepth,
            offset,
            limit,
            references: false,
            cancellationToken);
    }

    public ReadQueryPage<ReadGraphResult> References(
        string guid,
        int maxDepth = 1,
        int offset = 0,
        int limit = ReadQueryLimits.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        return Traverse(
            guid,
            maxDepth,
            offset,
            limit,
            references: true,
            cancellationToken);
    }

    public void Dispose()
    {
        lock (sync)
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            connection.Dispose();
        }
    }

    private ReadQueryPage<ReadGraphResult> Traverse(
        string guid,
        int maxDepth,
        int offset,
        int limit,
        bool references,
        CancellationToken cancellationToken)
    {
        ReadQueryInput.RequireGuid(guid);
        ReadQueryLimits.ValidateDepth(maxDepth);
        ReadQueryLimits.ValidatePage(offset, limit);
        lock (sync)
        {
            RequireNotDisposed();
            RequireAssetExists(guid, cancellationToken);
            using var command = connection.CreateCommand();
            PrepareCommand(command);
            command.CommandText = references
                ? """
                    WITH RECURSIVE reachable(guid, depth) AS (
                      SELECT $guid, 0
                      UNION
                      SELECT edges.source_guid, reachable.depth + 1
                      FROM reachable
                      JOIN dependency_edges AS edges
                        ON edges.target_guid = reachable.guid
                      WHERE reachable.depth < $max_depth
                    ),
                    shortest(guid, depth) AS (
                      SELECT guid, min(depth)
                      FROM reachable
                      WHERE guid <> $guid
                      GROUP BY guid
                    ),
                    selected AS (
                      SELECT assets.guid, assets.path, assets.normalized_path,
                             assets.name, assets.normalized_name, assets.extension,
                             assets.main_type, assets.importer_type, shortest.depth
                      FROM shortest
                      JOIN assets ON assets.guid = shortest.guid
                      ORDER BY shortest.depth,
                               assets.normalized_path COLLATE RESDB_ORDINAL_V1,
                               assets.path COLLATE RESDB_ORDINAL_V1,
                               assets.guid
                      LIMIT $fetch OFFSET $offset
                    )
                    SELECT selected.guid, selected.path, selected.normalized_path,
                           selected.name, selected.normalized_name, selected.extension,
                           selected.main_type, selected.importer_type, selected.depth,
                           labels.label_ordinal, labels.label
                    FROM selected
                    LEFT JOIN asset_labels AS labels
                      ON labels.asset_guid = selected.guid
                    ORDER BY selected.depth,
                             selected.normalized_path COLLATE RESDB_ORDINAL_V1,
                             selected.path COLLATE RESDB_ORDINAL_V1,
                             selected.guid,
                             labels.label_ordinal;
                    """
                : """
                    WITH RECURSIVE reachable(guid, depth) AS (
                      SELECT $guid, 0
                      UNION
                      SELECT edges.target_guid, reachable.depth + 1
                      FROM reachable
                      JOIN dependency_edges AS edges
                        ON edges.source_guid = reachable.guid
                      WHERE reachable.depth < $max_depth
                    ),
                    shortest(guid, depth) AS (
                      SELECT guid, min(depth)
                      FROM reachable
                      WHERE guid <> $guid
                      GROUP BY guid
                    ),
                    selected AS (
                      SELECT assets.guid, assets.path, assets.normalized_path,
                             assets.name, assets.normalized_name, assets.extension,
                             assets.main_type, assets.importer_type, shortest.depth
                      FROM shortest
                      JOIN assets ON assets.guid = shortest.guid
                      ORDER BY shortest.depth,
                               assets.normalized_path COLLATE RESDB_ORDINAL_V1,
                               assets.path COLLATE RESDB_ORDINAL_V1,
                               assets.guid
                      LIMIT $fetch OFFSET $offset
                    )
                    SELECT selected.guid, selected.path, selected.normalized_path,
                           selected.name, selected.normalized_name, selected.extension,
                           selected.main_type, selected.importer_type, selected.depth,
                           labels.label_ordinal, labels.label
                    FROM selected
                    LEFT JOIN asset_labels AS labels
                      ON labels.asset_guid = selected.guid
                    ORDER BY selected.depth,
                             selected.normalized_path COLLATE RESDB_ORDINAL_V1,
                             selected.path COLLATE RESDB_ORDINAL_V1,
                             selected.guid,
                             labels.label_ordinal;
                    """;
            command.Parameters.AddWithValue("$guid", guid);
            command.Parameters.AddWithValue("$max_depth", maxDepth);
            command.Parameters.AddWithValue("$fetch", limit + 1);
            command.Parameters.AddWithValue("$offset", offset);
            return CreateGraphPage(
                ReadRows(command, cancellationToken),
                offset,
                limit);
        }
    }

    private void RequireAssetExists(
        string guid,
        CancellationToken cancellationToken)
    {
        using var command = connection.CreateCommand();
        PrepareCommand(command);
        command.CommandText = "SELECT 1 FROM assets WHERE guid = $guid;";
        command.Parameters.AddWithValue("$guid", guid);
        using var cancellation = RegisterCancellation(command, cancellationToken);
        if (command.ExecuteScalar() == null)
        {
            throw new KeyNotFoundException(
                "Asset is not present in this query session: " + guid + ".");
        }
    }

    private ReadQueryPage<AssetRecord> CreateAssetPage(
        List<MaterializedRow> rows,
        int offset,
        int limit)
    {
        var nextOffset = TrimLookahead(rows, offset, limit);
        if (rows.Any(row => row.Depth.HasValue))
        {
            throw new InvalidDataException("SQLite Asset page unexpectedly contained graph depth.");
        }

        return new ReadQueryPage<AssetRecord>(
            Context,
            rows.Select(row => row.Asset),
            offset,
            limit,
            nextOffset);
    }

    private ReadQueryPage<ReadGraphResult> CreateGraphPage(
        List<MaterializedRow> rows,
        int offset,
        int limit)
    {
        var nextOffset = TrimLookahead(rows, offset, limit);
        var items = rows.Select(row => new ReadGraphResult(
            row.Asset,
            row.Depth ?? throw new InvalidDataException(
                "SQLite graph page is missing traversal depth.")));
        return new ReadQueryPage<ReadGraphResult>(
            Context,
            items,
            offset,
            limit,
            nextOffset);
    }

    private static int? TrimLookahead(
        List<MaterializedRow> rows,
        int offset,
        int limit)
    {
        if (rows.Count <= limit)
        {
            return null;
        }

        rows.RemoveAt(rows.Count - 1);
        return checked(offset + limit);
    }

    private List<MaterializedRow> ReadRows(
        SqliteCommand command,
        CancellationToken cancellationToken)
    {
        var result = new List<MaterializedRow>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        PendingAsset? pending = null;
        using var cancellation = RegisterCancellation(command, cancellationToken);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var guid = reader.GetString(0);
            if (pending == null || !string.Equals(pending.Guid, guid, StringComparison.Ordinal))
            {
                if (pending != null)
                {
                    result.Add(pending.Materialize(Context.Coverage));
                }

                if (!seen.Add(guid))
                {
                    throw new InvalidDataException(
                        "SQLite query returned a non-contiguous duplicate Asset.");
                }

                pending = CreatePendingAsset(reader, 0);
            }
            else
            {
                pending.RequireMatchingRow(reader, 0);
            }

            AddLabel(pending, reader, 9);
        }

        if (pending != null)
        {
            result.Add(pending.Materialize(Context.Coverage));
        }

        return result;
    }

    private IReadOnlyList<ReadGetResult> ReadGetBatch(
        SqliteCommand command,
        IReadOnlyList<string> guids,
        CancellationToken cancellationToken)
    {
        var assets = new AssetRecord?[guids.Count];
        var seenOrdinals = new bool[guids.Count];
        var currentOrdinal = -1;
        PendingAsset? pending = null;
        using var cancellation = RegisterCancellation(command, cancellationToken);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var ordinal = reader.GetInt32(0);
            if (ordinal < 0 || ordinal >= guids.Count ||
                !string.Equals(reader.GetString(1), guids[ordinal], StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "SQLite Get batch returned an invalid request identity.");
            }

            if (ordinal != currentOrdinal)
            {
                if (pending != null)
                {
                    assets[currentOrdinal] = pending.Materialize(Context.Coverage).Asset;
                }

                if (seenOrdinals[ordinal])
                {
                    throw new InvalidDataException(
                        "SQLite Get batch returned a non-contiguous request ordinal.");
                }

                seenOrdinals[ordinal] = true;
                currentOrdinal = ordinal;
                pending = reader.IsDBNull(2) ? null : CreatePendingAsset(reader, 2);
            }
            else if (pending != null)
            {
                pending.RequireMatchingRow(reader, 2);
            }

            if (pending == null)
            {
                for (var column = 2; column <= 12; column++)
                {
                    if (!reader.IsDBNull(column))
                    {
                        throw new InvalidDataException(
                            "SQLite Get batch returned partial data for a missing Asset.");
                    }
                }
            }
            else
            {
                AddLabel(pending, reader, 11);
            }
        }

        if (pending != null)
        {
            assets[currentOrdinal] = pending.Materialize(Context.Coverage).Asset;
        }

        if (seenOrdinals.Any(seen => !seen))
        {
            throw new InvalidDataException(
                "SQLite Get batch omitted a request ordinal.");
        }

        return Array.AsReadOnly(assets
            .Select(asset => new ReadGetResult(Context, asset))
            .ToArray());
    }

    private static PendingAsset CreatePendingAsset(
        SqliteDataReader reader,
        int columnOffset)
    {
        return new PendingAsset(
            reader.GetString(columnOffset),
            reader.GetString(columnOffset + 1),
            reader.GetString(columnOffset + 2),
            reader.GetString(columnOffset + 3),
            reader.GetString(columnOffset + 4),
            reader.GetString(columnOffset + 5),
            reader.GetString(columnOffset + 6),
            reader.GetString(columnOffset + 7),
            reader.IsDBNull(columnOffset + 8)
                ? null
                : reader.GetInt32(columnOffset + 8));
    }

    private static void AddLabel(
        PendingAsset pending,
        SqliteDataReader reader,
        int columnOffset)
    {
        var ordinalIsNull = reader.IsDBNull(columnOffset);
        var labelIsNull = reader.IsDBNull(columnOffset + 1);
        if (ordinalIsNull != labelIsNull)
        {
            throw new InvalidDataException(
                "SQLite query returned an incomplete Asset label row.");
        }

        if (!ordinalIsNull)
        {
            pending.AddLabel(
                reader.GetInt64(columnOffset),
                reader.GetString(columnOffset + 1));
        }
    }

    private static void PrepareCommand(SqliteCommand command)
    {
        command.CommandTimeout = 10;
    }

    private static CancellationTokenRegistration RegisterCancellation(
        SqliteCommand command,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return cancellationToken.Register(
            static state => ((SqliteCommand)state!).Cancel(),
            command);
    }

    private void RequireNotDisposed()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
    }

    private sealed record MaterializedRow(AssetRecord Asset, int? Depth);

    private sealed class PendingAsset
    {
        private readonly string path;
        private readonly string normalizedPath;
        private readonly string name;
        private readonly string normalizedName;
        private readonly string extension;
        private readonly string mainType;
        private readonly string importerType;
        private readonly int? depth;
        private readonly List<string> labels = new();

        public PendingAsset(
            string guid,
            string path,
            string normalizedPath,
            string name,
            string normalizedName,
            string extension,
            string mainType,
            string importerType,
            int? depth)
        {
            Guid = guid;
            this.path = path;
            this.normalizedPath = normalizedPath;
            this.name = name;
            this.normalizedName = normalizedName;
            this.extension = extension;
            this.mainType = mainType;
            this.importerType = importerType;
            this.depth = depth;
        }

        public string Guid { get; }

        public void AddLabel(long ordinal, string label)
        {
            if (ordinal != labels.Count)
            {
                throw new InvalidDataException(
                    "SQLite query returned non-contiguous Asset label ordinals.");
            }

            labels.Add(label);
        }

        public void RequireMatchingRow(
            SqliteDataReader reader,
            int columnOffset)
        {
            var rowDepth = reader.IsDBNull(columnOffset + 8)
                ? (int?)null
                : reader.GetInt32(columnOffset + 8);
            if (!string.Equals(path, reader.GetString(columnOffset + 1), StringComparison.Ordinal) ||
                !string.Equals(normalizedPath, reader.GetString(columnOffset + 2), StringComparison.Ordinal) ||
                !string.Equals(name, reader.GetString(columnOffset + 3), StringComparison.Ordinal) ||
                !string.Equals(normalizedName, reader.GetString(columnOffset + 4), StringComparison.Ordinal) ||
                !string.Equals(extension, reader.GetString(columnOffset + 5), StringComparison.Ordinal) ||
                !string.Equals(mainType, reader.GetString(columnOffset + 6), StringComparison.Ordinal) ||
                !string.Equals(importerType, reader.GetString(columnOffset + 7), StringComparison.Ordinal) ||
                depth != rowDepth)
            {
                throw new InvalidDataException(
                    "SQLite query returned inconsistent rows for one Asset.");
            }
        }

        public MaterializedRow Materialize(CoverageContract coverage)
        {
            return new MaterializedRow(
                AssetRecord.FromStored(
                    Guid,
                    path,
                    normalizedPath,
                    name,
                    normalizedName,
                    extension,
                    mainType,
                    importerType,
                    Array.AsReadOnly(labels.ToArray()),
                    coverage),
                depth);
        }
    }
}
