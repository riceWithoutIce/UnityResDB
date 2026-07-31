using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar;

internal static class SqliteRuntime
{
    private static readonly object Sync = new();
    private static bool initialized;

    public static void Initialize()
    {
        lock (Sync)
        {
            if (initialized)
            {
                return;
            }

            SQLitePCL.Batteries_V2.Init();
            initialized = true;
        }
    }
}

internal sealed record SqliteGraphCounts(long AssetCount, long EdgeCount);

internal static class SqliteIndex
{
    public const int ApplicationId = 0x52534442;
    public const int IndexSchemaVersion = 3;

    private const string SchemaSql = """
        PRAGMA application_id = 0x52534442;
        PRAGMA user_version = 3;

        CREATE TABLE index_metadata (
          singleton INTEGER PRIMARY KEY CHECK (singleton = 1),
          index_schema_version INTEGER NOT NULL CHECK (index_schema_version = 3),
          protocol_schema_version INTEGER NOT NULL CHECK (protocol_schema_version IN (1, 2)),
          producer_version TEXT NOT NULL,
          consumer_version TEXT NOT NULL,
          project_id TEXT NOT NULL,
          instance_id TEXT NOT NULL,
          settings_hash TEXT NOT NULL,
          generation TEXT NOT NULL,
          created_utc TEXT NOT NULL,
          applied_sequence INTEGER NOT NULL CHECK (applied_sequence >= 0),
          snapshot_manifest_sha256 TEXT NOT NULL,
          applied_head_manifest_sha256 TEXT NOT NULL,
          coverage_jcs BLOB NOT NULL,
          assets_payload_sha256 TEXT NOT NULL,
          assets_payload_byte_count INTEGER NOT NULL CHECK (assets_payload_byte_count >= 0),
          assets_payload_record_count INTEGER NOT NULL CHECK (assets_payload_record_count >= 0),
          edges_payload_sha256 TEXT NOT NULL,
          edges_payload_byte_count INTEGER NOT NULL CHECK (edges_payload_byte_count >= 0),
          edges_payload_record_count INTEGER NOT NULL CHECK (edges_payload_record_count >= 0),
          materialized_assets_sha256 TEXT NOT NULL,
          materialized_assets_byte_count INTEGER NOT NULL CHECK (materialized_assets_byte_count >= 0),
          materialized_edges_sha256 TEXT NOT NULL,
          materialized_edges_byte_count INTEGER NOT NULL CHECK (materialized_edges_byte_count >= 0),
          asset_count INTEGER NOT NULL CHECK (asset_count >= 0),
          edge_count INTEGER NOT NULL CHECK (edge_count >= 0),
          CHECK (applied_sequence > 0 OR applied_head_manifest_sha256 = snapshot_manifest_sha256)
        ) STRICT;

        CREATE TABLE assets (
          guid TEXT PRIMARY KEY
            CHECK (length(guid) = 32 AND guid NOT GLOB '*[^0-9a-f]*'),
          path TEXT NOT NULL UNIQUE COLLATE RESDB_ORDINAL_V1,
          normalized_path TEXT NOT NULL COLLATE RESDB_ORDINAL_V1,
          name TEXT NOT NULL,
          normalized_name TEXT NOT NULL COLLATE RESDB_ORDINAL_V1,
          extension TEXT NOT NULL,
          main_type TEXT NOT NULL,
          importer_type TEXT NOT NULL
        ) STRICT, WITHOUT ROWID;

        CREATE TABLE asset_labels (
          asset_guid TEXT NOT NULL REFERENCES assets(guid) ON DELETE CASCADE,
          label_ordinal INTEGER NOT NULL CHECK (label_ordinal >= 0),
          label TEXT NOT NULL CHECK (length(label) > 0),
          PRIMARY KEY (asset_guid, label_ordinal),
          UNIQUE (asset_guid, label)
        ) STRICT, WITHOUT ROWID;

        CREATE TABLE dependency_edges (
          source_guid TEXT NOT NULL REFERENCES assets(guid),
          target_guid TEXT NOT NULL REFERENCES assets(guid),
          PRIMARY KEY (source_guid, target_guid),
          CHECK (source_guid <> target_guid)
        ) STRICT, WITHOUT ROWID;

        CREATE INDEX ix_assets_stable_order
        ON assets (
          normalized_path COLLATE RESDB_ORDINAL_V1,
          path COLLATE RESDB_ORDINAL_V1,
          guid
        );

        CREATE INDEX ix_edges_target_source
        ON dependency_edges(target_guid, source_guid);
        """;

    private static readonly string PreviousSchemaSql = SchemaSql
        .Replace("PRAGMA user_version = 3;", "PRAGMA user_version = 2;", StringComparison.Ordinal)
        .Replace(
            "index_schema_version INTEGER NOT NULL CHECK (index_schema_version = 3)",
            "index_schema_version INTEGER NOT NULL CHECK (index_schema_version = 2)",
            StringComparison.Ordinal)
        .Replace(
            "protocol_schema_version INTEGER NOT NULL CHECK (protocol_schema_version IN (1, 2))",
            "protocol_schema_version INTEGER NOT NULL CHECK (protocol_schema_version = 1)",
            StringComparison.Ordinal);

    private const string LegacySchemaSql = """
        PRAGMA application_id = 0x52534442;
        PRAGMA user_version = 1;

        CREATE TABLE index_metadata (
          singleton INTEGER PRIMARY KEY CHECK (singleton = 1),
          index_schema_version INTEGER NOT NULL CHECK (index_schema_version = 1),
          protocol_schema_version INTEGER NOT NULL CHECK (protocol_schema_version = 1),
          producer_version TEXT NOT NULL,
          consumer_version TEXT NOT NULL,
          project_id TEXT NOT NULL,
          instance_id TEXT NOT NULL,
          settings_hash TEXT NOT NULL,
          generation TEXT NOT NULL,
          created_utc TEXT NOT NULL,
          applied_sequence INTEGER NOT NULL CHECK (applied_sequence = 0),
          snapshot_manifest_sha256 TEXT NOT NULL,
          applied_head_manifest_sha256 TEXT NOT NULL,
          coverage_jcs BLOB NOT NULL,
          assets_payload_sha256 TEXT NOT NULL,
          assets_payload_byte_count INTEGER NOT NULL CHECK (assets_payload_byte_count >= 0),
          edges_payload_sha256 TEXT NOT NULL,
          edges_payload_byte_count INTEGER NOT NULL CHECK (edges_payload_byte_count >= 0),
          asset_count INTEGER NOT NULL CHECK (asset_count >= 0),
          edge_count INTEGER NOT NULL CHECK (edge_count >= 0),
          CHECK (applied_head_manifest_sha256 = snapshot_manifest_sha256)
        ) STRICT;

        CREATE TABLE assets (
          guid TEXT PRIMARY KEY
            CHECK (length(guid) = 32 AND guid NOT GLOB '*[^0-9a-f]*'),
          path TEXT NOT NULL UNIQUE COLLATE RESDB_ORDINAL_V1,
          normalized_path TEXT NOT NULL COLLATE RESDB_ORDINAL_V1,
          name TEXT NOT NULL,
          normalized_name TEXT NOT NULL COLLATE RESDB_ORDINAL_V1,
          extension TEXT NOT NULL,
          main_type TEXT NOT NULL,
          importer_type TEXT NOT NULL
        ) STRICT, WITHOUT ROWID;

        CREATE TABLE asset_labels (
          asset_guid TEXT NOT NULL REFERENCES assets(guid) ON DELETE CASCADE,
          label_ordinal INTEGER NOT NULL CHECK (label_ordinal >= 0),
          label TEXT NOT NULL CHECK (length(label) > 0),
          PRIMARY KEY (asset_guid, label_ordinal),
          UNIQUE (asset_guid, label)
        ) STRICT, WITHOUT ROWID;

        CREATE TABLE dependency_edges (
          source_guid TEXT NOT NULL REFERENCES assets(guid),
          target_guid TEXT NOT NULL REFERENCES assets(guid),
          PRIMARY KEY (source_guid, target_guid),
          CHECK (source_guid <> target_guid)
        ) STRICT, WITHOUT ROWID;

        CREATE INDEX ix_assets_stable_order
        ON assets (
          normalized_path COLLATE RESDB_ORDINAL_V1,
          path COLLATE RESDB_ORDINAL_V1,
          guid
        );

        CREATE INDEX ix_edges_target_source
        ON dependency_edges(target_guid, source_guid);
        """;

    private sealed record StoredMetadata(
        SnapshotManifest SnapshotManifest,
        PayloadDescriptor MaterializedAssets,
        PayloadDescriptor MaterializedEdges);

    private sealed record GraphDescriptors(
        PayloadDescriptor Assets,
        PayloadDescriptor Edges);

    public static void Create(
        string databasePath,
        ValidatedSnapshot snapshot,
        string consumerVersion)
    {
        RequireSafeDatabasePath(snapshot.Project, databasePath, "SQLite staging database");
        if (File.Exists(databasePath))
        {
            throw new IOException("SQLite staging database already exists: " + databasePath);
        }

        var parent = Path.GetDirectoryName(databasePath) ?? throw new InvalidDataException(
            "SQLite database path has no parent directory.");
        Directory.CreateDirectory(parent);
        var snapshotDescriptors = DescribeBaseSnapshot(snapshot);
        SqliteRuntime.Initialize();
        using (var connection = Open(databasePath, SqliteOpenMode.ReadWriteCreate))
        {
            ExecuteNonQuery(
                connection,
                "PRAGMA foreign_keys=ON;" +
                "PRAGMA journal_mode=DELETE;" +
                "PRAGMA synchronous=FULL;" +
                "PRAGMA temp_store=FILE;");
            ExecuteNonQuery(connection, SchemaSql);
            using var transaction = connection.BeginTransaction();
            InsertAssets(connection, transaction, snapshot);
            InsertEdges(connection, transaction, snapshot);
            InsertMetadata(
                connection,
                transaction,
                snapshot,
                snapshotDescriptors,
                consumerVersion);
            transaction.Commit();
        }

        RequireSafeDatabasePath(snapshot.Project, databasePath, "SQLite staging database");
        FlushFile(databasePath);
        RequireNoTransientFiles(databasePath);
        ValidateMaterialized(
            databasePath,
            snapshot,
            new ConsumerActive(
                snapshot.Manifest.Generation,
                snapshot.Manifest.SettingsHash,
                snapshot.ManifestSha256,
                0,
                snapshot.ManifestSha256),
            snapshotDescriptors,
            consumerVersion);
    }

    public static SqliteGraphCounts Validate(
        string databasePath,
        ValidatedSnapshot snapshot,
        string consumerVersion)
    {
        var expectedGraph = snapshot.Active.ProducedSequence == 0
            ? DescribeBaseSnapshot(snapshot)
            : null;
        return ValidateMaterialized(
            databasePath,
            snapshot,
            ConsumerActive.FromSnapshot(snapshot),
            expectedGraph,
            consumerVersion);
    }

    public static void ApplyDeltas(
        string databasePath,
        ValidatedSnapshot snapshot,
        long fromSequence,
        string consumerVersion)
    {
        if (fromSequence < 0 || fromSequence > snapshot.Active.ProducedSequence)
        {
            throw new ArgumentOutOfRangeException(nameof(fromSequence));
        }

        if (fromSequence == snapshot.Active.ProducedSequence)
        {
            Validate(databasePath, snapshot, consumerVersion);
            return;
        }

        var sourceActive = new ConsumerActive(
            snapshot.Manifest.Generation,
            snapshot.Manifest.SettingsHash,
            snapshot.ManifestSha256,
            fromSequence,
            snapshot.GetHeadManifestSha256(fromSequence));
        ValidateMaterialized(
            databasePath,
            snapshot,
            sourceActive,
            fromSequence == 0 ? DescribeBaseSnapshot(snapshot) : null,
            consumerVersion);

        RequireSafeDatabasePath(snapshot.Project, databasePath, "SQLite delta staging database");
        SqliteRuntime.Initialize();
        using (var connection = Open(databasePath, SqliteOpenMode.ReadWrite))
        {
            ExecuteNonQuery(
                connection,
                "PRAGMA foreign_keys=ON;" +
                "PRAGMA journal_mode=DELETE;" +
                "PRAGMA synchronous=FULL;" +
                "PRAGMA temp_store=FILE;");
            using var transaction = connection.BeginTransaction();
            ValidatedDelta? finalDelta = null;
            foreach (var delta in snapshot.Deltas.Where(candidate =>
                candidate.Manifest.ToSequence > fromSequence))
            {
                ApplyDelta(connection, transaction, delta);
                finalDelta = delta;
            }

            if (finalDelta == null)
            {
                throw new InvalidDataException(
                    "Producer delta chain did not advance the requested source sequence.");
            }

            var materialized = DescribeDatabaseGraph(
                connection,
                transaction,
                snapshot.Manifest.Coverage);
            UpdateAppliedMetadata(
                connection,
                transaction,
                finalDelta,
                materialized);
            transaction.Commit();
        }

        FlushFile(databasePath);
        RequireNoTransientFiles(databasePath);
        Validate(databasePath, snapshot, consumerVersion);
    }

    private static SqliteGraphCounts ValidateMaterialized(
        string databasePath,
        ValidatedSnapshot snapshot,
        ConsumerActive expectedActive,
        GraphDescriptors? expectedGraph,
        string consumerVersion)
    {
        RequireSafeDatabasePath(snapshot.Project, databasePath, "SQLite generation database");
        RequireNoTransientFiles(databasePath);
        SqliteRuntime.Initialize();
        using var connection = Open(databasePath, SqliteOpenMode.ReadOnly);
        ExecuteNonQuery(connection, "PRAGMA query_only=ON; PRAGMA foreign_keys=ON;");
        ValidatePragmasAndSchema(connection, allowLegacy: false);
        ValidateIntegrity(connection);
        var metadata = ValidateMetadata(
            connection,
            snapshot,
            expectedActive,
            expectedGraph,
            consumerVersion);
        ValidateCounts(
            connection,
            metadata.MaterializedAssets.RecordCount,
            metadata.MaterializedEdges.RecordCount);
        ValidateAssetContent(
            connection,
            metadata.MaterializedAssets,
            metadata.SnapshotManifest.Coverage);
        ValidateEdgeContent(
            connection,
            metadata.MaterializedEdges,
            metadata.SnapshotManifest.Coverage);
        return new SqliteGraphCounts(
            metadata.MaterializedAssets.RecordCount,
            metadata.MaterializedEdges.RecordCount);
    }

    public static void ValidateActive(
        string databasePath,
        ProjectContext project,
        ConsumerActive active,
        string consumerVersion)
    {
        using var connection = OpenValidatedActive(
            databasePath,
            project,
            active,
            consumerVersion,
            out _);
    }

    public static bool IsCurrentSchema(string databasePath, ProjectContext project)
    {
        RequireSafeDatabasePath(project, databasePath, "SQLite schema probe database");
        RequireNoTransientFiles(databasePath);
        SqliteRuntime.Initialize();
        using var connection = Open(databasePath, SqliteOpenMode.ReadOnly);
        return Convert.ToInt64(ExecuteScalar(connection, "PRAGMA application_id;")) ==
                ApplicationId &&
            Convert.ToInt64(ExecuteScalar(connection, "PRAGMA user_version;")) ==
                IndexSchemaVersion;
    }

    public static SqliteConnection OpenValidatedActive(
        string databasePath,
        ProjectContext project,
        ConsumerActive active,
        string consumerVersion,
        out SnapshotManifest storedManifest,
        CancellationToken cancellationToken = default)
    {
        return OpenValidatedActive(
            databasePath,
            project,
            active,
            consumerVersion,
            out storedManifest,
            out _,
            cancellationToken);
    }

    public static SqliteConnection OpenValidatedActive(
        string databasePath,
        ProjectContext project,
        ConsumerActive active,
        string consumerVersion,
        out SnapshotManifest storedManifest,
        out bool fullValidationPerformed,
        CancellationToken cancellationToken = default)
    {
        fullValidationPerformed = false;
        cancellationToken.ThrowIfCancellationRequested();
        RequireSafeDatabasePath(project, databasePath, "active SQLite generation database");
        RequireNoTransientFiles(databasePath);
        SqliteRuntime.Initialize();
        var connection = Open(databasePath, SqliteOpenMode.ReadOnly);
        try
        {
            ExecuteNonQuery(
                connection,
                "PRAGMA query_only=ON;" +
                "PRAGMA foreign_keys=ON;" +
                "PRAGMA temp_store=FILE;" +
                "PRAGMA cache_size=-8192;");
            var schemaVersion = ValidatePragmasAndSchema(connection, allowLegacy: true);
            cancellationToken.ThrowIfCancellationRequested();
            var metadata = schemaVersion == 1
                ? ReadAndValidateLegacyActiveMetadata(
                    connection,
                    project,
                    active,
                    consumerVersion)
                : ReadAndValidateActiveMetadata(
                    connection,
                    project,
                    active,
                    consumerVersion,
                    schemaVersion);
            storedManifest = metadata.SnapshotManifest;
            fullValidationPerformed = true;
            ValidateIntegrity(connection, cancellationToken);
            ValidateCounts(
                connection,
                metadata.MaterializedAssets.RecordCount,
                metadata.MaterializedEdges.RecordCount,
                cancellationToken);
            ValidateAssetContent(
                connection,
                metadata.MaterializedAssets,
                metadata.SnapshotManifest.Coverage,
                cancellationToken);
            ValidateEdgeContent(
                connection,
                metadata.MaterializedEdges,
                metadata.SnapshotManifest.Coverage,
                cancellationToken);

            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static StoredMetadata ReadAndValidateActiveMetadata(
        SqliteConnection connection,
        ProjectContext project,
        ConsumerActive active,
        string consumerVersion,
        int indexSchemaVersion)
    {
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT index_schema_version, protocol_schema_version,
                       producer_version, consumer_version, project_id, instance_id,
                       settings_hash, generation, created_utc, applied_sequence,
                       snapshot_manifest_sha256, applied_head_manifest_sha256,
                       coverage_jcs, assets_payload_sha256, assets_payload_byte_count,
                       assets_payload_record_count,
                       edges_payload_sha256, edges_payload_byte_count,
                       edges_payload_record_count,
                       materialized_assets_sha256, materialized_assets_byte_count,
                       materialized_edges_sha256, materialized_edges_byte_count,
                       asset_count, edge_count
                FROM index_metadata
                WHERE singleton = 1;
                """;
            using var reader = command.ExecuteReader();
            if (!reader.Read())
            {
                throw new InvalidDataException("SQLite index metadata row is missing.");
            }

            var coverageBytes = (byte[])reader.GetValue(12);
            var coverage = CoverageContract.ParseManifest(UnityResDBJson.Parse(coverageBytes));
            if (!coverageBytes.SequenceEqual(coverage.ToCanonicalBytes()))
            {
                throw new InvalidDataException("SQLite coverage metadata is not canonical JCS.");
            }

            var assets = new PayloadDescriptor(
                "assets.jsonl",
                RequireSafeStoredInteger(reader.GetInt64(15), "SQLite snapshot asset count"),
                RequireSafeStoredInteger(reader.GetInt64(14), "SQLite assets byte count"),
                reader.GetString(13));
            var edges = new PayloadDescriptor(
                "edges.jsonl",
                RequireSafeStoredInteger(reader.GetInt64(18), "SQLite snapshot edge count"),
                RequireSafeStoredInteger(reader.GetInt64(17), "SQLite edges byte count"),
                reader.GetString(16));
            var materializedAssets = new PayloadDescriptor(
                "assets.jsonl",
                RequireSafeStoredInteger(reader.GetInt64(23), "SQLite asset count"),
                RequireSafeStoredInteger(
                    reader.GetInt64(20),
                    "SQLite materialized assets byte count"),
                reader.GetString(19));
            var materializedEdges = new PayloadDescriptor(
                "edges.jsonl",
                RequireSafeStoredInteger(reader.GetInt64(24), "SQLite edge count"),
                RequireSafeStoredInteger(
                    reader.GetInt64(22),
                    "SQLite materialized edges byte count"),
                reader.GetString(21));
            var candidateManifest = new SnapshotManifest(
                reader.GetString(2),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6),
                coverage,
                reader.GetString(7),
                reader.GetString(8),
                assets,
                edges);
            var reconstructedManifestBytes = UnityResDBJson.Serialize(
                candidateManifest.ToJsonObject(),
                appendLf: true);
            var storedManifest = SnapshotManifest.ParseCanonical(reconstructedManifestBytes);
            var reconstructedManifestSha256 = UnityResDBJson.Sha256Hex(
                reconstructedManifestBytes);

            if (reader.GetInt64(0) != indexSchemaVersion ||
                reader.GetInt64(1) != coverage.ProtocolSchemaVersion ||
                coverage.ProtocolSchemaVersion != project.Settings.ProtocolSchemaVersion ||
                !string.Equals(reader.GetString(3), consumerVersion, StringComparison.Ordinal) ||
                !string.Equals(storedManifest.ProjectId, project.Settings.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(storedManifest.InstanceId, project.Settings.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(storedManifest.SettingsHash, active.SettingsHash, StringComparison.Ordinal) ||
                !string.Equals(storedManifest.Generation, active.Generation, StringComparison.Ordinal) ||
                reader.GetInt64(9) != active.AppliedSequence ||
                !string.Equals(reader.GetString(10), active.SnapshotManifestSha256, StringComparison.Ordinal) ||
                !string.Equals(reader.GetString(11), active.AppliedHeadManifestSha256, StringComparison.Ordinal) ||
                !string.Equals(
                    reconstructedManifestSha256,
                    active.SnapshotManifestSha256,
                    StringComparison.Ordinal) ||
                reader.Read())
            {
                throw new InvalidDataException(
                    "Consumer active pointer does not match its immutable SQLite generation.");
            }

            return new StoredMetadata(
                storedManifest,
                materializedAssets,
                materializedEdges);
        }
    }

    private static StoredMetadata ReadAndValidateLegacyActiveMetadata(
        SqliteConnection connection,
        ProjectContext project,
        ConsumerActive active,
        string consumerVersion)
    {
        if (active.AppliedSequence != 0 || !string.Equals(
            active.AppliedHeadManifestSha256,
            active.SnapshotManifestSha256,
            StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "Legacy SQLite schema can only represent a sequence-zero consumer active.");
        }

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT index_schema_version, protocol_schema_version,
                   producer_version, consumer_version, project_id, instance_id,
                   settings_hash, generation, created_utc, applied_sequence,
                   snapshot_manifest_sha256, applied_head_manifest_sha256,
                   coverage_jcs, assets_payload_sha256, assets_payload_byte_count,
                   edges_payload_sha256, edges_payload_byte_count, asset_count, edge_count
            FROM index_metadata
            WHERE singleton = 1;
            """;
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidDataException("Legacy SQLite index metadata row is missing.");
        }

        var coverageBytes = (byte[])reader.GetValue(12);
        var coverage = CoverageContract.ParseManifest(UnityResDBJson.Parse(coverageBytes));
        if (!coverageBytes.SequenceEqual(coverage.ToCanonicalBytes()))
        {
            throw new InvalidDataException("Legacy SQLite coverage is not canonical JCS.");
        }

        var assets = new PayloadDescriptor(
            "assets.jsonl",
            RequireSafeStoredInteger(reader.GetInt64(17), "legacy SQLite asset count"),
            RequireSafeStoredInteger(reader.GetInt64(14), "legacy SQLite assets byte count"),
            reader.GetString(13));
        var edges = new PayloadDescriptor(
            "edges.jsonl",
            RequireSafeStoredInteger(reader.GetInt64(18), "legacy SQLite edge count"),
            RequireSafeStoredInteger(reader.GetInt64(16), "legacy SQLite edges byte count"),
            reader.GetString(15));
        var candidateManifest = new SnapshotManifest(
            reader.GetString(2),
            reader.GetString(4),
            reader.GetString(5),
            reader.GetString(6),
            coverage,
            reader.GetString(7),
            reader.GetString(8),
            assets,
            edges);
        var manifestBytes = UnityResDBJson.Serialize(
            candidateManifest.ToJsonObject(),
            appendLf: true);
        var manifest = SnapshotManifest.ParseCanonical(manifestBytes);
        if (reader.GetInt64(0) != 1 || reader.GetInt64(1) != 1 ||
            !string.Equals(reader.GetString(3), consumerVersion, StringComparison.Ordinal) ||
            !string.Equals(manifest.ProjectId, project.Settings.ProjectId, StringComparison.Ordinal) ||
            !string.Equals(manifest.InstanceId, project.Settings.InstanceId, StringComparison.Ordinal) ||
            !string.Equals(manifest.SettingsHash, active.SettingsHash, StringComparison.Ordinal) ||
            !string.Equals(manifest.Generation, active.Generation, StringComparison.Ordinal) ||
            reader.GetInt64(9) != 0 ||
            !string.Equals(reader.GetString(10), active.SnapshotManifestSha256, StringComparison.Ordinal) ||
            !string.Equals(reader.GetString(11), active.AppliedHeadManifestSha256, StringComparison.Ordinal) ||
            !string.Equals(
                UnityResDBJson.Sha256Hex(manifestBytes),
                active.SnapshotManifestSha256,
                StringComparison.Ordinal) ||
            reader.Read())
        {
            throw new InvalidDataException(
                "Legacy consumer active pointer does not match its SQLite generation.");
        }

        return new StoredMetadata(manifest, assets, edges);
    }

    private static SqliteConnection Open(string path, SqliteOpenMode mode)
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = UnityResDBAtomicFile.GetFileSystemPath(path),
            Mode = mode,
            Cache = SqliteCacheMode.Private,
            Pooling = false
        };
        var connection = new SqliteConnection(builder.ConnectionString);
        connection.CreateCollation(
            "RESDB_ORDINAL_V1",
            (left, right) => string.CompareOrdinal(left, right));
        connection.Open();
        return connection;
    }

    private static void InsertAssets(
        SqliteConnection connection,
        SqliteTransaction transaction,
        ValidatedSnapshot snapshot)
    {
        using var assetCommand = connection.CreateCommand();
        assetCommand.Transaction = transaction;
        assetCommand.CommandText = """
            INSERT INTO assets (
              guid, path, normalized_path, name, normalized_name,
              extension, main_type, importer_type
            ) VALUES (
              $guid, $path, $normalized_path, $name, $normalized_name,
              $extension, $main_type, $importer_type
            );
            """;
        var guid = assetCommand.Parameters.Add("$guid", SqliteType.Text);
        var path = assetCommand.Parameters.Add("$path", SqliteType.Text);
        var normalizedPath = assetCommand.Parameters.Add("$normalized_path", SqliteType.Text);
        var name = assetCommand.Parameters.Add("$name", SqliteType.Text);
        var normalizedName = assetCommand.Parameters.Add("$normalized_name", SqliteType.Text);
        var extension = assetCommand.Parameters.Add("$extension", SqliteType.Text);
        var mainType = assetCommand.Parameters.Add("$main_type", SqliteType.Text);
        var importerType = assetCommand.Parameters.Add("$importer_type", SqliteType.Text);

        using var labelCommand = connection.CreateCommand();
        labelCommand.Transaction = transaction;
        labelCommand.CommandText = """
            INSERT INTO asset_labels (asset_guid, label_ordinal, label)
            VALUES ($asset_guid, $label_ordinal, $label);
            """;
        var labelGuid = labelCommand.Parameters.Add("$asset_guid", SqliteType.Text);
        var labelOrdinal = labelCommand.Parameters.Add("$label_ordinal", SqliteType.Integer);
        var label = labelCommand.Parameters.Add("$label", SqliteType.Text);

        snapshot.ForEachAsset(asset =>
        {
            guid.Value = asset.Guid;
            path.Value = asset.Path;
            normalizedPath.Value = asset.NormalizedPath;
            name.Value = asset.Name;
            normalizedName.Value = asset.NormalizedName;
            extension.Value = asset.Extension;
            mainType.Value = asset.MainType;
            importerType.Value = asset.ImporterType;
            RequireOneSnapshotRow(assetCommand, "asset insert");
            for (var index = 0; index < asset.Labels.Count; index++)
            {
                labelGuid.Value = asset.Guid;
                labelOrdinal.Value = index;
                label.Value = asset.Labels[index];
                RequireOneSnapshotRow(labelCommand, "asset label insert");
            }
        });
    }

    private static void InsertEdges(
        SqliteConnection connection,
        SqliteTransaction transaction,
        ValidatedSnapshot snapshot)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO dependency_edges (source_guid, target_guid)
            VALUES ($source_guid, $target_guid);
            """;
        var source = command.Parameters.Add("$source_guid", SqliteType.Text);
        var target = command.Parameters.Add("$target_guid", SqliteType.Text);
        snapshot.ForEachEdge(edge =>
        {
            source.Value = edge.SourceGuid;
            target.Value = edge.TargetGuid;
            RequireOneSnapshotRow(command, "dependency edge insert");
        });
    }

    private static void InsertMetadata(
        SqliteConnection connection,
        SqliteTransaction transaction,
        ValidatedSnapshot snapshot,
        GraphDescriptors materialized,
        string consumerVersion)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO index_metadata (
              singleton, index_schema_version, protocol_schema_version,
              producer_version, consumer_version, project_id, instance_id,
              settings_hash, generation, created_utc, applied_sequence,
              snapshot_manifest_sha256, applied_head_manifest_sha256,
              coverage_jcs, assets_payload_sha256, assets_payload_byte_count,
              assets_payload_record_count,
              edges_payload_sha256, edges_payload_byte_count,
              edges_payload_record_count,
              materialized_assets_sha256, materialized_assets_byte_count,
              materialized_edges_sha256, materialized_edges_byte_count,
              asset_count, edge_count
            ) VALUES (
              1, 3, $protocol_schema_version,
              $producer_version, $consumer_version, $project_id, $instance_id,
              $settings_hash, $generation, $created_utc, 0,
              $snapshot_manifest_sha256, $snapshot_manifest_sha256,
              $coverage_jcs, $assets_payload_sha256, $assets_payload_byte_count,
              $assets_payload_record_count,
              $edges_payload_sha256, $edges_payload_byte_count,
              $edges_payload_record_count,
              $materialized_assets_sha256, $materialized_assets_byte_count,
              $materialized_edges_sha256, $materialized_edges_byte_count,
              $asset_count, $edge_count
            );
            """;
        var manifest = snapshot.Manifest;
        command.Parameters.AddWithValue(
            "$protocol_schema_version",
            manifest.ProtocolSchemaVersion);
        command.Parameters.AddWithValue("$producer_version", manifest.ProducerVersion);
        command.Parameters.AddWithValue("$consumer_version", consumerVersion);
        command.Parameters.AddWithValue("$project_id", manifest.ProjectId);
        command.Parameters.AddWithValue("$instance_id", manifest.InstanceId);
        command.Parameters.AddWithValue("$settings_hash", manifest.SettingsHash);
        command.Parameters.AddWithValue("$generation", manifest.Generation);
        command.Parameters.AddWithValue("$created_utc", manifest.CreatedUtc);
        command.Parameters.AddWithValue("$snapshot_manifest_sha256", snapshot.ManifestSha256);
        command.Parameters.Add("$coverage_jcs", SqliteType.Blob).Value =
            manifest.Coverage.ToCanonicalBytes();
        command.Parameters.AddWithValue("$assets_payload_sha256", manifest.Assets.Sha256);
        command.Parameters.AddWithValue("$assets_payload_byte_count", manifest.Assets.ByteCount);
        command.Parameters.AddWithValue(
            "$assets_payload_record_count",
            manifest.Assets.RecordCount);
        command.Parameters.AddWithValue("$edges_payload_sha256", manifest.DependencyEdges.Sha256);
        command.Parameters.AddWithValue(
            "$edges_payload_byte_count",
            manifest.DependencyEdges.ByteCount);
        command.Parameters.AddWithValue(
            "$edges_payload_record_count",
            manifest.DependencyEdges.RecordCount);
        command.Parameters.AddWithValue(
            "$materialized_assets_sha256",
            materialized.Assets.Sha256);
        command.Parameters.AddWithValue(
            "$materialized_assets_byte_count",
            materialized.Assets.ByteCount);
        command.Parameters.AddWithValue(
            "$materialized_edges_sha256",
            materialized.Edges.Sha256);
        command.Parameters.AddWithValue(
            "$materialized_edges_byte_count",
            materialized.Edges.ByteCount);
        command.Parameters.AddWithValue("$asset_count", materialized.Assets.RecordCount);
        command.Parameters.AddWithValue("$edge_count", materialized.Edges.RecordCount);
        RequireOneRow(command.ExecuteNonQuery(), "index metadata insert");
    }

    private static void ApplyDelta(
        SqliteConnection connection,
        SqliteTransaction transaction,
        ValidatedDelta delta)
    {
        using (var lookup = connection.CreateCommand())
        {
            lookup.Transaction = transaction;
            lookup.CommandText = "SELECT path FROM assets WHERE guid = $guid;";
            var guid = lookup.Parameters.Add("$guid", SqliteType.Text);
            delta.ForEachOperation(operation =>
            {
                guid.Value = operation.AffectedGuid;
                var value = lookup.ExecuteScalar();
                var path = value == null || value is DBNull ? null : Convert.ToString(value);
                switch (operation)
                {
                    case PutAssetOperation put when
                        (path == null && put.PreviousPath != null) ||
                        (path != null && !string.Equals(
                            path,
                            put.PreviousPath,
                            StringComparison.Ordinal)):
                        throw new InvalidDataException(
                            "SQLite put_asset previous_path precondition failed.");
                    case DeleteAssetOperation delete when path == null ||
                        !string.Equals(path, delete.PreviousPath, StringComparison.Ordinal):
                        throw new InvalidDataException(
                            "SQLite delete_asset previous_path precondition failed.");
                }
            });
        }

        using (var deleteOutgoing = connection.CreateCommand())
        using (var deleteIncoming = connection.CreateCommand())
        using (var deleteAsset = connection.CreateCommand())
        using (var stagePath = connection.CreateCommand())
        {
            deleteOutgoing.Transaction = transaction;
            deleteOutgoing.CommandText =
                "DELETE FROM dependency_edges WHERE source_guid = $guid;";
            var outgoingGuid = deleteOutgoing.Parameters.Add("$guid", SqliteType.Text);
            deleteIncoming.Transaction = transaction;
            deleteIncoming.CommandText =
                "DELETE FROM dependency_edges WHERE target_guid = $guid;";
            var incomingGuid = deleteIncoming.Parameters.Add("$guid", SqliteType.Text);
            deleteAsset.Transaction = transaction;
            deleteAsset.CommandText = "DELETE FROM assets WHERE guid = $guid;";
            var assetGuid = deleteAsset.Parameters.Add("$guid", SqliteType.Text);
            stagePath.Transaction = transaction;
            stagePath.CommandText = """
                UPDATE assets
                SET path = $path, normalized_path = $path
                WHERE guid = $guid;
                """;
            var path = stagePath.Parameters.Add("$path", SqliteType.Text);
            var stagedGuid = stagePath.Parameters.Add("$guid", SqliteType.Text);
            delta.ForEachOperation(operation =>
            {
                outgoingGuid.Value = operation.AffectedGuid;
                deleteOutgoing.ExecuteNonQuery();
                switch (operation)
                {
                    case DeleteAssetOperation delete:
                        incomingGuid.Value = delete.Guid;
                        deleteIncoming.ExecuteNonQuery();
                        assetGuid.Value = delete.Guid;
                        RequireOneRow(deleteAsset.ExecuteNonQuery(), "delete_asset");
                        break;
                    case PutAssetOperation put when put.PreviousPath != null:
                        path.Value = "Library/ResDB/sqlite-apply/" + put.Asset.Guid;
                        stagedGuid.Value = put.Asset.Guid;
                        RequireOneDeltaRow(stagePath, "put_asset path staging");
                        break;
                }
            });
        }

        delta.ForEachOperation(operation =>
        {
            if (operation is not PutAssetOperation put)
            {
                return;
            }

            UpsertAsset(
                connection,
                transaction,
                put.Asset,
                put.PreviousPath != null);
            ReplaceLabels(connection, transaction, put.Asset);
        });

        using (var insertEdge = connection.CreateCommand())
        {
            insertEdge.Transaction = transaction;
            insertEdge.CommandText = """
                INSERT INTO dependency_edges (source_guid, target_guid)
                VALUES ($source_guid, $target_guid);
                """;
            var source = insertEdge.Parameters.Add("$source_guid", SqliteType.Text);
            var target = insertEdge.Parameters.Add("$target_guid", SqliteType.Text);
            delta.ForEachOperation(operation =>
            {
                if (operation is not PutAssetOperation put)
                {
                    return;
                }

                foreach (var targetGuid in put.DirectDependencyGuids)
                {
                    source.Value = put.Asset.Guid;
                    target.Value = targetGuid;
                    RequireOneDeltaRow(insertEdge, "put_asset dependency insert");
                }
            });
        }
    }

    private static void UpsertAsset(
        SqliteConnection connection,
        SqliteTransaction transaction,
        AssetRecord asset,
        bool exists)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = exists
            ? """
                UPDATE assets
                SET path = $path,
                    normalized_path = $normalized_path,
                    name = $name,
                    normalized_name = $normalized_name,
                    extension = $extension,
                    main_type = $main_type,
                    importer_type = $importer_type
                WHERE guid = $guid;
                """
            : """
                INSERT INTO assets (
                  guid, path, normalized_path, name, normalized_name,
                  extension, main_type, importer_type
                ) VALUES (
                  $guid, $path, $normalized_path, $name, $normalized_name,
                  $extension, $main_type, $importer_type
                );
                """;
        command.Parameters.AddWithValue("$guid", asset.Guid);
        command.Parameters.AddWithValue("$path", asset.Path);
        command.Parameters.AddWithValue("$normalized_path", asset.NormalizedPath);
        command.Parameters.AddWithValue("$name", asset.Name);
        command.Parameters.AddWithValue("$normalized_name", asset.NormalizedName);
        command.Parameters.AddWithValue("$extension", asset.Extension);
        command.Parameters.AddWithValue("$main_type", asset.MainType);
        command.Parameters.AddWithValue("$importer_type", asset.ImporterType);
        RequireOneDeltaRow(command, "put_asset upsert");
    }

    private static void ReplaceLabels(
        SqliteConnection connection,
        SqliteTransaction transaction,
        AssetRecord asset)
    {
        using (var delete = connection.CreateCommand())
        {
            delete.Transaction = transaction;
            delete.CommandText = "DELETE FROM asset_labels WHERE asset_guid = $guid;";
            delete.Parameters.AddWithValue("$guid", asset.Guid);
            delete.ExecuteNonQuery();
        }

        using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = """
            INSERT INTO asset_labels (asset_guid, label_ordinal, label)
            VALUES ($guid, $ordinal, $label);
            """;
        var guid = insert.Parameters.Add("$guid", SqliteType.Text);
        var ordinal = insert.Parameters.Add("$ordinal", SqliteType.Integer);
        var label = insert.Parameters.Add("$label", SqliteType.Text);
        for (var index = 0; index < asset.Labels.Count; index++)
        {
            guid.Value = asset.Guid;
            ordinal.Value = index;
            label.Value = asset.Labels[index];
            RequireOneDeltaRow(insert, "put_asset label insert");
        }
    }

    private static void UpdateAppliedMetadata(
        SqliteConnection connection,
        SqliteTransaction transaction,
        ValidatedDelta delta,
        GraphDescriptors materialized)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE index_metadata
            SET applied_sequence = $sequence,
                applied_head_manifest_sha256 = $head,
                materialized_assets_sha256 = $assets_sha,
                materialized_assets_byte_count = $assets_bytes,
                materialized_edges_sha256 = $edges_sha,
                materialized_edges_byte_count = $edges_bytes,
                asset_count = $asset_count,
                edge_count = $edge_count
            WHERE singleton = 1;
            """;
        command.Parameters.AddWithValue("$sequence", delta.Manifest.ToSequence);
        command.Parameters.AddWithValue("$head", delta.ManifestSha256);
        command.Parameters.AddWithValue("$assets_sha", materialized.Assets.Sha256);
        command.Parameters.AddWithValue("$assets_bytes", materialized.Assets.ByteCount);
        command.Parameters.AddWithValue("$edges_sha", materialized.Edges.Sha256);
        command.Parameters.AddWithValue("$edges_bytes", materialized.Edges.ByteCount);
        command.Parameters.AddWithValue("$asset_count", materialized.Assets.RecordCount);
        command.Parameters.AddWithValue("$edge_count", materialized.Edges.RecordCount);
        RequireOneRow(command.ExecuteNonQuery(), "delta metadata update");
    }

    private static int ValidatePragmasAndSchema(
        SqliteConnection connection,
        bool allowLegacy)
    {
        var userVersion = checked((int)Convert.ToInt64(
            ExecuteScalar(connection, "PRAGMA user_version;")));
        if (Convert.ToInt64(ExecuteScalar(connection, "PRAGMA application_id;")) != ApplicationId ||
            userVersion != IndexSchemaVersion &&
            (!allowLegacy || userVersion is not (1 or 2)))
        {
            throw new InvalidDataException("SQLite application_id or user_version is invalid.");
        }

        var actual = ReadSchemaObjects(connection);
        using var expectedConnection = new SqliteConnection(
            "Data Source=:memory:;Mode=Memory;Cache=Private;Pooling=False");
        expectedConnection.CreateCollation(
            "RESDB_ORDINAL_V1",
            (left, right) => string.CompareOrdinal(left, right));
        expectedConnection.Open();
        ExecuteNonQuery(
            expectedConnection,
            userVersion switch
            {
                1 => LegacySchemaSql,
                2 => PreviousSchemaSql,
                _ => SchemaSql
            });
        var expected = ReadSchemaObjects(expectedConnection);
        if (actual.Count != expected.Count || expected.Any(pair =>
                !actual.TryGetValue(pair.Key, out var sql) ||
                !string.Equals(sql, pair.Value, StringComparison.Ordinal)))
        {
            throw new InvalidDataException("SQLite index schema does not match the fixed contract.");
        }

        return userVersion;
    }

    private static IReadOnlyDictionary<string, string> ReadSchemaObjects(
        SqliteConnection connection)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT type, name, sql
            FROM sqlite_schema
            WHERE name NOT LIKE 'sqlite_%'
            ORDER BY type, name;
            """;
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var key = reader.GetString(0) + ":" + reader.GetString(1);
            if (reader.IsDBNull(2) || !result.TryAdd(key, reader.GetString(2)))
            {
                throw new InvalidDataException("SQLite index contains an invalid schema object.");
            }
        }

        return result;
    }

    private static void ValidateIntegrity(
        SqliteConnection connection,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(
                Convert.ToString(ExecuteScalar(
                    connection,
                    "PRAGMA integrity_check;",
                    cancellationToken)),
                "ok",
                StringComparison.Ordinal))
        {
            throw new InvalidDataException("SQLite integrity_check failed.");
        }

        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_key_check;";
        using var cancellation = RegisterCancellation(command, cancellationToken);
        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            throw new InvalidDataException("SQLite foreign_key_check failed.");
        }
    }

    private static StoredMetadata ValidateMetadata(
        SqliteConnection connection,
        ValidatedSnapshot snapshot,
        ConsumerActive expectedActive,
        GraphDescriptors? expectedGraph,
        string consumerVersion)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT index_schema_version, protocol_schema_version,
                   producer_version, consumer_version, project_id, instance_id,
                   settings_hash, generation, created_utc, applied_sequence,
                   snapshot_manifest_sha256, applied_head_manifest_sha256,
                   coverage_jcs, assets_payload_sha256, assets_payload_byte_count,
                   assets_payload_record_count,
                   edges_payload_sha256, edges_payload_byte_count,
                   edges_payload_record_count,
                   materialized_assets_sha256, materialized_assets_byte_count,
                   materialized_edges_sha256, materialized_edges_byte_count,
                   asset_count, edge_count
            FROM index_metadata
            WHERE singleton = 1;
            """;
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidDataException("SQLite index metadata row is missing.");
        }

        var manifest = snapshot.Manifest;
        var coverage = (byte[])reader.GetValue(12);
        var materializedAssets = new PayloadDescriptor(
            "assets.jsonl",
            RequireSafeStoredInteger(reader.GetInt64(23), "SQLite materialized asset count"),
            RequireSafeStoredInteger(reader.GetInt64(20), "SQLite materialized assets byte count"),
            UnityResDBProtocol.RequireSha256(
                reader.GetString(19),
                "SQLite materialized assets SHA-256"));
        var materializedEdges = new PayloadDescriptor(
            "edges.jsonl",
            RequireSafeStoredInteger(reader.GetInt64(24), "SQLite materialized edge count"),
            RequireSafeStoredInteger(reader.GetInt64(22), "SQLite materialized edges byte count"),
            UnityResDBProtocol.RequireSha256(
                reader.GetString(21),
                "SQLite materialized edges SHA-256"));
        if (reader.GetInt64(0) != IndexSchemaVersion ||
            reader.GetInt64(1) != manifest.ProtocolSchemaVersion ||
            !string.Equals(reader.GetString(2), manifest.ProducerVersion, StringComparison.Ordinal) ||
            !string.Equals(reader.GetString(3), consumerVersion, StringComparison.Ordinal) ||
            !string.Equals(reader.GetString(4), manifest.ProjectId, StringComparison.Ordinal) ||
            !string.Equals(reader.GetString(5), manifest.InstanceId, StringComparison.Ordinal) ||
            !string.Equals(reader.GetString(6), manifest.SettingsHash, StringComparison.Ordinal) ||
            !string.Equals(reader.GetString(7), manifest.Generation, StringComparison.Ordinal) ||
            !string.Equals(reader.GetString(8), manifest.CreatedUtc, StringComparison.Ordinal) ||
            reader.GetInt64(9) != expectedActive.AppliedSequence ||
            !string.Equals(reader.GetString(10), snapshot.ManifestSha256, StringComparison.Ordinal) ||
            !string.Equals(
                reader.GetString(11),
                expectedActive.AppliedHeadManifestSha256,
                StringComparison.Ordinal) ||
            !coverage.SequenceEqual(manifest.Coverage.ToCanonicalBytes()) ||
            !string.Equals(reader.GetString(13), manifest.Assets.Sha256, StringComparison.Ordinal) ||
            reader.GetInt64(14) != manifest.Assets.ByteCount ||
            reader.GetInt64(15) != manifest.Assets.RecordCount ||
            !string.Equals(reader.GetString(16), manifest.DependencyEdges.Sha256, StringComparison.Ordinal) ||
            reader.GetInt64(17) != manifest.DependencyEdges.ByteCount ||
            reader.GetInt64(18) != manifest.DependencyEdges.RecordCount ||
            expectedGraph != null &&
            (!materializedAssets.Equals(expectedGraph.Assets) ||
                !materializedEdges.Equals(expectedGraph.Edges)) ||
            reader.Read())
        {
            throw new InvalidDataException("SQLite index metadata does not match its source snapshot.");
        }

        return new StoredMetadata(manifest, materializedAssets, materializedEdges);
    }

    private static void ValidateCounts(
        SqliteConnection connection,
        long expectedAssets,
        long expectedEdges,
        CancellationToken cancellationToken = default)
    {
        var assets = Convert.ToInt64(ExecuteScalar(
            connection,
            "SELECT count(*) FROM assets;",
            cancellationToken));
        var edges = Convert.ToInt64(
            ExecuteScalar(
                connection,
                "SELECT count(*) FROM dependency_edges;",
                cancellationToken));
        if (assets != expectedAssets || edges != expectedEdges)
        {
            throw new InvalidDataException("SQLite asset or edge count does not match its manifest.");
        }
    }

    private static void ValidateAssetContent(
        SqliteConnection connection,
        PayloadDescriptor descriptor,
        CoverageContract coverage,
        CancellationToken cancellationToken = default)
    {
        var actual = DescribeAssetContent(
            connection,
            coverage,
            cancellationToken: cancellationToken);
        if (!actual.Equals(descriptor))
        {
            throw new InvalidDataException(
                "SQLite assets content does not reproduce the source payload descriptor.");
        }
    }

    private static PayloadDescriptor DescribeAssetContent(
        SqliteConnection connection,
        CoverageContract coverage,
        SqliteTransaction? transaction = null,
        CancellationToken cancellationToken = default)
    {
        using var hash = new JsonlHash();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT a.guid, a.path, a.normalized_path, a.name, a.normalized_name,
                   a.extension, a.main_type, a.importer_type,
                   l.label_ordinal, l.label
            FROM assets AS a
            LEFT JOIN asset_labels AS l ON l.asset_guid = a.guid
            ORDER BY a.guid, l.label_ordinal;
            """;
        using var cancellation = RegisterCancellation(command, cancellationToken);
        using var reader = command.ExecuteReader();
        string? currentGuid = null;
        string? currentPath = null;
        string? currentNormalizedPath = null;
        string? currentName = null;
        string? currentNormalizedName = null;
        string? currentExtension = null;
        string? currentMainType = null;
        string? currentImporterType = null;
        var currentLabels = new List<string>();

        void AppendCurrentAsset()
        {
            if (currentGuid == null)
            {
                return;
            }

            if (currentPath == null || currentNormalizedPath == null || currentName == null ||
                currentNormalizedName == null || currentExtension == null ||
                currentMainType == null || currentImporterType == null)
            {
                throw new InvalidDataException("SQLite asset row contains null canonical fields.");
            }

            if (!string.Equals(
                    currentName.Normalize(NormalizationForm.FormC).ToLowerInvariant(),
                    currentNormalizedName,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException("SQLite normalized_name does not match name.");
            }

            hash.Append(AssetRecord.FromStored(
                currentGuid,
                currentPath,
                currentNormalizedPath,
                currentName,
                currentNormalizedName,
                currentExtension,
                currentMainType,
                currentImporterType,
                currentLabels.ToArray(),
                coverage).ToJsonObject());
        }

        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var guid = reader.GetString(0);
            if (!string.Equals(guid, currentGuid, StringComparison.Ordinal))
            {
                AppendCurrentAsset();
                currentGuid = guid;
                currentPath = reader.GetString(1);
                currentNormalizedPath = reader.GetString(2);
                currentName = reader.GetString(3);
                currentNormalizedName = reader.GetString(4);
                currentExtension = reader.GetString(5);
                currentMainType = reader.GetString(6);
                currentImporterType = reader.GetString(7);
                currentLabels.Clear();
            }

            var ordinalIsNull = reader.IsDBNull(8);
            var labelIsNull = reader.IsDBNull(9);
            if (ordinalIsNull != labelIsNull)
            {
                throw new InvalidDataException("SQLite asset label row is partially null.");
            }

            if (!ordinalIsNull)
            {
                if (reader.GetInt64(8) != currentLabels.Count)
                {
                    throw new InvalidDataException(
                        "SQLite asset label ordinals are not contiguous from zero.");
                }

                currentLabels.Add(reader.GetString(9));
            }
        }

        AppendCurrentAsset();
        return hash.Complete("assets.jsonl");
    }

    private static void ValidateEdgeContent(
        SqliteConnection connection,
        PayloadDescriptor descriptor,
        CoverageContract coverage,
        CancellationToken cancellationToken = default)
    {
        var actual = DescribeEdgeContent(
            connection,
            coverage,
            cancellationToken: cancellationToken);
        if (!actual.Equals(descriptor))
        {
            throw new InvalidDataException(
                "SQLite dependency edges content does not reproduce the source payload descriptor.");
        }
    }

    private static PayloadDescriptor DescribeEdgeContent(
        SqliteConnection connection,
        CoverageContract coverage,
        SqliteTransaction? transaction = null,
        CancellationToken cancellationToken = default)
    {
        using var hash = new JsonlHash();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT edges.source_guid, edges.target_guid,
                   source.path, source.main_type, source.importer_type
            FROM dependency_edges AS edges
            JOIN assets AS source ON source.guid = edges.source_guid
            ORDER BY edges.source_guid, edges.target_guid;
            """;
        using var cancellation = RegisterCancellation(command, cancellationToken);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (coverage.ProtocolSchemaVersion ==
                    UnityResDBProtocol.ReferenceTargetSchemaVersion &&
                coverage.IsReferenceTarget(
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4)))
            {
                throw new InvalidDataException(
                    "Reference-target assets cannot have outgoing dependency edges.");
            }

            hash.Append(new DependencyEdge(reader.GetString(0), reader.GetString(1)).ToJsonObject());
        }

        return hash.Complete("edges.jsonl");
    }

    private static GraphDescriptors DescribeDatabaseGraph(
        SqliteConnection connection,
        SqliteTransaction transaction,
        CoverageContract coverage)
    {
        return new GraphDescriptors(
            DescribeAssetContent(connection, coverage, transaction),
            DescribeEdgeContent(connection, coverage, transaction));
    }

    private static GraphDescriptors DescribeBaseSnapshot(ValidatedSnapshot snapshot)
    {
        return new GraphDescriptors(
            snapshot.Manifest.Assets,
            snapshot.Manifest.DependencyEdges);
    }

    private static object ExecuteScalar(SqliteConnection connection, string sql)
    {
        return ExecuteScalar(connection, sql, CancellationToken.None);
    }

    private static object ExecuteScalar(
        SqliteConnection connection,
        string sql,
        CancellationToken cancellationToken)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var cancellation = RegisterCancellation(command, cancellationToken);
        return command.ExecuteScalar() ?? throw new InvalidDataException(
            "SQLite scalar query returned null: " + sql);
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

    private static void ExecuteNonQuery(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static void RequireOneRow(int affected, string operation)
    {
        if (affected != 1)
        {
            throw new InvalidDataException(operation + " affected " + affected + " rows.");
        }
    }

    private static void RequireOneSnapshotRow(SqliteCommand command, string operation)
    {
        try
        {
            RequireOneRow(command.ExecuteNonQuery(), operation);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new InvalidDataException(
                "Snapshot violates SQLite uniqueness, foreign-key, or graph constraints during " +
                operation + ".",
                exception);
        }
    }

    private static void RequireOneDeltaRow(SqliteCommand command, string operation)
    {
        try
        {
            RequireOneRow(command.ExecuteNonQuery(), operation);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new InvalidDataException(
                "Delta violates SQLite uniqueness, foreign-key, or graph constraints during " +
                operation + ".",
                exception);
        }
    }

    private static long RequireSafeStoredInteger(long value, string description)
    {
        if (value < 0 || value > UnityResDBProtocol.MaxSafeInteger)
        {
            throw new InvalidDataException(description + " is outside the protocol safe-integer range.");
        }

        return value;
    }

    private static void RequireSafeDatabasePath(
        ProjectContext project,
        string databasePath,
        string description)
    {
        var safePath = UnityResDBAtomicFile.RequireUnder(
            project.ResDbRoot,
            databasePath,
            description);
        UnityResDBAtomicFile.RequireNoReparsePointsBelow(
            safePath,
            project.ProjectRoot,
            description);
    }

    private static void FlushFile(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.ReadWrite,
            FileShare.None,
            4096,
            FileOptions.WriteThrough);
        stream.Flush(flushToDisk: true);
    }

    private static void RequireNoTransientFiles(string databasePath)
    {
        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException("SQLite database is missing.", databasePath);
        }

        foreach (var suffix in new[] { "-wal", "-shm", "-journal" })
        {
            if (File.Exists(databasePath + suffix))
            {
                throw new InvalidDataException(
                    "SQLite generation contains transient file: " + databasePath + suffix);
            }
        }
    }

    private sealed class JsonlHash : IDisposable
    {
        private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        private long byteCount;
        private long recordCount;
        private bool completed;

        public void Append(IDictionary<string, object> value)
        {
            if (completed)
            {
                throw new InvalidOperationException("JSONL hash is already complete.");
            }

            var bytes = UnityResDBJson.Serialize(value, appendLf: true);
            hash.AppendData(bytes);
            byteCount = checked(byteCount + bytes.LongLength);
            recordCount++;
        }

        public void Validate(PayloadDescriptor descriptor, string description)
        {
            var actual = Complete(descriptor.FileName);
            if (!actual.Equals(descriptor))
            {
                throw new InvalidDataException(
                    description + " content does not reproduce the source payload descriptor.");
            }
        }

        public PayloadDescriptor Complete(string fileName)
        {
            if (completed)
            {
                throw new InvalidOperationException("JSONL hash is already complete.");
            }

            completed = true;
            return new PayloadDescriptor(
                fileName,
                recordCount,
                byteCount,
                Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant());
        }

        public void Dispose()
        {
            hash.Dispose();
        }
    }
}
