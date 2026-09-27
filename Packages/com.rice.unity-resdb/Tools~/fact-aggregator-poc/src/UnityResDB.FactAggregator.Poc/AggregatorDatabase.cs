using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace Rice.UnityResDB.FactAggregator;

internal sealed record StoredAssetState(
    string Guid,
    string SourcePath,
    string MetaSha256,
    string SourceSha256,
    string? SourceEvidenceKind,
    string? SourceEvidenceDigest,
    long? SourceLength,
    string? FactMetaSha256,
    string? FactSourceSha256,
    string Validity,
    string Completeness,
    string Freshness,
    string? LastFailureCode);

internal sealed record StoredEvidence(
    string SourceGuid,
    string TargetGuid,
    string Relation,
    string TargetState,
    string SourcePath,
    string Provider,
    int? DocumentIndex,
    long? DocumentClassId,
    long? DocumentAnchor,
    bool? DocumentStripped,
    string FieldPath,
    long SourceLine,
    long SourceColumn,
    long? TargetFileId,
    int? SerializedType,
    string? MetaFirstType,
    string? MetaFirstAssembly,
    string? MetaFirstName);

internal sealed record StoredEdge(
    string SourceGuid,
    string TargetGuid,
    string Relation);

internal sealed record StoredFileAttempt(
    string SourceGuid,
    string SourcePath,
    string AttemptClass,
    string Provider,
    string RegistryVersion,
    string State,
    int ProvisionalBatchCount,
    int ProvisionalFactCount,
    long ProvisionalSerializedFactBytes,
    int CommittedFactCount,
    string? FailureCode,
    string? FailureMessage,
    long ElapsedMilliseconds,
    long SourceBytesRead,
    int DiagnosticCount);

internal sealed record StagingDatabaseSnapshot(
    string SchemaIdentity,
    int SchemaVersion,
    string CandidateStatus,
    string? BaselineLogicalContentSha256,
    long BaselineAssetCount,
    long RemovedBaselineAssetCount,
    long RetainedLastKnownGoodAssetCount,
    long RetainedLastKnownGoodEvidenceCount,
    long AssetCount,
    long TargetCatalogCount,
    long AttemptCount,
    long CompletedAttemptCount,
    long FailedAttemptCount,
    long CancelledAttemptCount,
    long ProvisionalFactCount,
    long EvidenceCount,
    long EdgeCount,
    string LogicalContentSha256,
    long DatabaseBytes,
    long WalBytes,
    long JournalBytes,
    IReadOnlyList<StoredAssetState> Assets,
    IReadOnlyList<StoredFileAttempt> Attempts,
    IReadOnlyList<StoredEvidence> Evidence,
    IReadOnlyList<StoredEdge> Edges,
    IReadOnlyList<string> IntegrityResults)
{
    public string CoverageSchema { get; init; } = AggregatorDatabase.CoverageSchema;
}

internal sealed record PublishedDatabaseQuerySnapshot(
    string SchemaIdentity,
    int SchemaVersion,
    string CandidateStatus,
    long AssetCount,
    long EvidenceCount,
    long EdgeCount)
{
    public string CoverageSchema { get; init; } = AggregatorDatabase.CoverageSchema;
}

internal sealed record AssetContributionMutation(
    IReadOnlyList<string> RemovedGuids,
    bool Inserted);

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

internal sealed class AggregatorDatabase : IDisposable
{
    public const int ApplicationId = 0x52534442;
    public const int SchemaVersion = 5;
    public const string SchemaIdentity = "external-fact-staging-v5";
    public const int LegacySchemaVersion = 4;
    public const string LegacySchemaIdentity = "external-fact-staging-v4";
    public const string FactSchema = "normalized-reference-v2";
    public const string CoverageSchema = "external-source-coverage-v1";
    public const int ScopedSchemaVersion = 6;
    public const string ScopedSchemaIdentity = "external-fact-staging-v6";
    public const string ScopedCoverageSchema = "full_rebuild_coverage_v1";
    public const string DeferredLargeYamlReason = "large_yaml_policy_disabled";
    public const string TempStoreMode = "file";
    public const int PageCacheKiB = 8192;
    public const long MemoryMapBytes = 0;

    private const string SchemaSql = """
        PRAGMA application_id = 0x52534442;
        PRAGMA user_version = 5;

        CREATE TABLE staging_metadata (
          singleton INTEGER PRIMARY KEY CHECK (singleton = 1),
          schema_identity TEXT NOT NULL CHECK (schema_identity = 'external-fact-staging-v5'),
          fact_schema TEXT NOT NULL CHECK (fact_schema = 'normalized-reference-v2'),
          coverage_schema TEXT NOT NULL CHECK (coverage_schema = 'external-source-coverage-v1'),
          state TEXT NOT NULL CHECK (state IN ('building', 'validated')),
          candidate_status TEXT NOT NULL
            CHECK (candidate_status IN ('pending', 'valid_complete', 'valid_degraded')),
          baseline_logical_sha256 TEXT
            CHECK (baseline_logical_sha256 IS NULL OR (
              length(baseline_logical_sha256) = 64 AND
              baseline_logical_sha256 NOT GLOB '*[^0-9a-f]*')),
          baseline_asset_count INTEGER NOT NULL CHECK (baseline_asset_count >= 0),
          removed_baseline_asset_count INTEGER NOT NULL
            CHECK (removed_baseline_asset_count >= 0)
        ) STRICT;

        CREATE TABLE assets (
          guid TEXT PRIMARY KEY
            CHECK (length(guid) = 32 AND guid NOT GLOB '*[^0-9a-f]*'),
          source_path TEXT NOT NULL UNIQUE,
          resource_class TEXT NOT NULL,
          node_kind TEXT NOT NULL CHECK (node_kind IN ('structured', 'identity_only', 'opaque')),
          outgoing_coverage TEXT NOT NULL
            CHECK (outgoing_coverage IN ('structured', 'identity_only', 'opaque', 'meta_only')),
          meta_sha256 TEXT NOT NULL
            CHECK (length(meta_sha256) = 64 AND meta_sha256 NOT GLOB '*[^0-9a-f]*'),
          source_sha256 TEXT NOT NULL
            CHECK (length(source_sha256) = 64 AND source_sha256 NOT GLOB '*[^0-9a-f]*'),
          source_evidence_kind TEXT NOT NULL
            CHECK (source_evidence_kind IN ('content_sha256_v1', 'strong_identity_v1')),
          source_evidence_digest TEXT NOT NULL
            CHECK (length(source_evidence_digest) = 64 AND
              source_evidence_digest NOT GLOB '*[^0-9a-f]*'),
          source_length INTEGER NOT NULL CHECK (source_length >= 0),
          fact_meta_sha256 TEXT
            CHECK (fact_meta_sha256 IS NULL OR (
              length(fact_meta_sha256) = 64 AND fact_meta_sha256 NOT GLOB '*[^0-9a-f]*')),
          fact_source_sha256 TEXT
            CHECK (fact_source_sha256 IS NULL OR (
              length(fact_source_sha256) = 64 AND fact_source_sha256 NOT GLOB '*[^0-9a-f]*')),
          validity TEXT NOT NULL CHECK (validity IN ('valid', 'invalid')),
          completeness TEXT NOT NULL CHECK (completeness IN ('pending', 'complete', 'unknown')),
          freshness TEXT NOT NULL CHECK (freshness IN ('candidate', 'stale')),
          last_failure_code TEXT,
          CHECK ((fact_meta_sha256 IS NULL) = (fact_source_sha256 IS NULL)),
          CHECK (source_evidence_digest = source_sha256)
        ) STRICT, WITHOUT ROWID;

        CREATE TABLE target_catalog (
          guid TEXT PRIMARY KEY
            CHECK (length(guid) = 32 AND guid NOT GLOB '*[^0-9a-f]*'),
          target_state TEXT NOT NULL
            CHECK (target_state IN ('excluded_target', 'package_unavailable'))
        ) STRICT, WITHOUT ROWID;

        CREATE TABLE file_attempts (
          attempt_id TEXT PRIMARY KEY,
          source_guid TEXT NOT NULL REFERENCES assets(guid) ON DELETE CASCADE,
          source_path TEXT NOT NULL,
          attempt_class TEXT NOT NULL,
          provider TEXT NOT NULL,
          registry_version TEXT NOT NULL,
          state TEXT NOT NULL CHECK (state IN ('started', 'completed', 'failed', 'cancelled')),
          provisional_batch_count INTEGER NOT NULL CHECK (provisional_batch_count >= 0),
          provisional_fact_count INTEGER NOT NULL CHECK (provisional_fact_count >= 0),
          provisional_serialized_fact_bytes INTEGER NOT NULL
            CHECK (provisional_serialized_fact_bytes >= 0),
          committed_fact_count INTEGER NOT NULL CHECK (committed_fact_count >= 0),
          failure_code TEXT,
          failure_message TEXT,
          elapsed_milliseconds INTEGER NOT NULL CHECK (elapsed_milliseconds >= 0),
          source_bytes_read INTEGER NOT NULL CHECK (source_bytes_read >= 0),
          diagnostic_count INTEGER NOT NULL CHECK (diagnostic_count >= 0),
          UNIQUE (source_guid, provider)
        ) STRICT, WITHOUT ROWID;

        CREATE TABLE provisional_reference_facts (
          attempt_id TEXT NOT NULL REFERENCES file_attempts(attempt_id) ON DELETE CASCADE,
          batch_sequence INTEGER NOT NULL CHECK (batch_sequence >= 0),
          fact_ordinal INTEGER NOT NULL CHECK (fact_ordinal >= 0),
          source_guid TEXT NOT NULL,
          target_guid TEXT NOT NULL,
          relation TEXT NOT NULL,
          target_state TEXT NOT NULL CHECK (target_state = 'unresolved'),
          source_path TEXT NOT NULL,
          provider TEXT NOT NULL,
          document_index INTEGER,
          document_class_id INTEGER,
          document_anchor INTEGER,
          document_stripped INTEGER CHECK (document_stripped IN (0, 1)),
          field_path TEXT NOT NULL,
          source_line INTEGER NOT NULL CHECK (source_line >= 1),
          source_column INTEGER NOT NULL CHECK (source_column >= 1),
          target_file_id INTEGER,
          serialized_type INTEGER,
          meta_first_type TEXT,
          meta_first_assembly TEXT,
          meta_first_name TEXT,
          PRIMARY KEY (attempt_id, batch_sequence, fact_ordinal),
          CHECK ((document_index IS NULL) = (document_class_id IS NULL)),
          CHECK ((document_index IS NULL) = (document_anchor IS NULL)),
          CHECK ((document_index IS NULL) = (document_stripped IS NULL))
        ) STRICT, WITHOUT ROWID;

        CREATE TABLE reference_evidence (
          evidence_id INTEGER PRIMARY KEY,
          source_guid TEXT NOT NULL REFERENCES assets(guid) ON DELETE CASCADE,
          target_guid TEXT NOT NULL,
          relation TEXT NOT NULL,
          target_state TEXT NOT NULL CHECK (target_state IN (
            'unresolved', 'project_target', 'external_builtin', 'missing_target',
            'excluded_target', 'package_unavailable')),
          source_path TEXT NOT NULL,
          provider TEXT NOT NULL,
          document_index INTEGER,
          document_class_id INTEGER,
          document_anchor INTEGER,
          document_stripped INTEGER CHECK (document_stripped IN (0, 1)),
          field_path TEXT NOT NULL,
          source_line INTEGER NOT NULL CHECK (source_line >= 1),
          source_column INTEGER NOT NULL CHECK (source_column >= 1),
          target_file_id INTEGER,
          serialized_type INTEGER,
          meta_first_type TEXT,
          meta_first_assembly TEXT,
          meta_first_name TEXT,
          CHECK ((document_index IS NULL) = (document_class_id IS NULL)),
          CHECK ((document_index IS NULL) = (document_anchor IS NULL)),
          CHECK ((document_index IS NULL) = (document_stripped IS NULL))
        ) STRICT;

        CREATE TABLE reference_edges (
          source_guid TEXT NOT NULL REFERENCES assets(guid) ON DELETE CASCADE,
          target_guid TEXT NOT NULL,
          relation TEXT NOT NULL,
          PRIMARY KEY (source_guid, target_guid, relation)
        ) STRICT, WITHOUT ROWID;

        CREATE INDEX ix_reference_evidence_source_provider
          ON reference_evidence(source_guid, provider);
        CREATE INDEX ix_reference_evidence_target_source
          ON reference_evidence(target_guid, source_guid, relation);
        CREATE INDEX ix_reference_edges_target_source
          ON reference_edges(target_guid, source_guid, relation);
        """;

    private static readonly string ScopedSchemaSql = SchemaSql
        .Replace("PRAGMA user_version = 5;", "PRAGMA user_version = 6;", StringComparison.Ordinal)
        .Replace("external-fact-staging-v5", ScopedSchemaIdentity, StringComparison.Ordinal)
        .Replace("external-source-coverage-v1", ScopedCoverageSchema, StringComparison.Ordinal);

    private readonly string databasePath;
    private readonly string coverageSchema;
    private readonly SqliteConnection connection;
    private SqliteConnection? baselineConnection;
    private SqliteTransaction? ambientWriterTransaction;
    private long transactionCount;
    private long commitCount;
    private bool baselineAttached;
    private bool validated;
    private bool disposed;

    public AggregatorDatabase(
        string databasePath,
        BaselineGenerationInput? baseline = null,
        string coverageSchema = CoverageSchema)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        if (coverageSchema is not (CoverageSchema or ScopedCoverageSchema) ||
            coverageSchema == ScopedCoverageSchema && baseline != null)
        {
            throw new AggregatorContractException(
                "coverage_policy_invalid",
                "Scoped Full Rebuild coverage requires a fresh full candidate.");
        }

        this.coverageSchema = coverageSchema;
        this.databasePath = Path.GetFullPath(databasePath);
        if (File.Exists(this.databasePath))
        {
            throw new IOException("Fact Aggregator staging database already exists.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(this.databasePath) ??
            throw new InvalidOperationException("Staging database has no parent directory."));
        SqliteRuntime.Initialize();
        connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = this.databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Private,
            Pooling = false,
            DefaultTimeout = 30
        }.ToString());
        connection.Open();
        ExecuteNonQuery("PRAGMA foreign_keys=ON;");
        ExecuteNonQuery("PRAGMA journal_mode=DELETE;");
        ExecuteNonQuery("PRAGMA synchronous=FULL;");
        ExecuteNonQuery("PRAGMA temp_store=FILE;");
        ExecuteNonQuery($"PRAGMA cache_size=-{PageCacheKiB};");
        ExecuteNonQuery($"PRAGMA mmap_size={MemoryMapBytes};");
        if (ScalarLong("PRAGMA temp_store;") != 1 ||
            ScalarLong("PRAGMA cache_size;") != -PageCacheKiB ||
            ScalarLong("PRAGMA mmap_size;") != MemoryMapBytes)
        {
            throw new InvalidOperationException("SQLite bounded-memory configuration was not applied.");
        }

        ExecuteNonQuery(coverageSchema == CoverageSchema ? SchemaSql : ScopedSchemaSql);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO staging_metadata(
              singleton, schema_identity, fact_schema, coverage_schema, state,
              candidate_status, baseline_logical_sha256, baseline_asset_count,
              removed_baseline_asset_count)
            VALUES (
              1, $schema, $fact, $coverage, 'building',
              'pending', NULL, 0, 0);
            """;
        command.Parameters.AddWithValue("$schema", coverageSchema == CoverageSchema
            ? SchemaIdentity : ScopedSchemaIdentity);
        command.Parameters.AddWithValue("$fact", FactSchema);
        command.Parameters.AddWithValue("$coverage", coverageSchema);
        RequireOne(command.ExecuteNonQuery(), "insert staging metadata");
        if (baseline != null)
        {
            try
            {
                AttachBaseline(baseline);
            }
            catch
            {
                baselineConnection?.Dispose();
                connection.Dispose();
                throw;
            }
        }

        Interlocked.Exchange(ref transactionCount, 0);
        Interlocked.Exchange(ref commitCount, 0);
    }

    public string DatabasePath => databasePath;

    public int BaselineReaderConnectionCount => baselineConnection == null ? 0 : 1;

    public long TransactionCount => Interlocked.Read(ref transactionCount);

    public long CommitCount => Interlocked.Read(ref commitCount);

    public WriterBatch BeginWriterBatch()
    {
        EnsureWritable();
        if (ambientWriterTransaction != null)
        {
            throw new InvalidOperationException("An Aggregator writer batch is already active.");
        }

        var transaction = BeginWriterTransaction();
        ambientWriterTransaction = transaction;
        return new WriterBatch(this, transaction);
    }

    public void AcceptIdentity(AssetIdentityInput identity)
    {
        AcceptIdentity(identity, transaction: null);
    }

    private void AcceptIdentity(
        AssetIdentityInput identity,
        SqliteTransaction? transaction)
    {
        EnsureWritable();
        ArgumentNullException.ThrowIfNull(identity);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO assets(
              guid, source_path, resource_class, node_kind, outgoing_coverage,
              meta_sha256, source_sha256,
              source_evidence_kind, source_evidence_digest, source_length,
              fact_meta_sha256, fact_source_sha256,
              validity, completeness, freshness, last_failure_code)
            VALUES (
              $guid, $path, $class, $node, $coverage,
              $meta, $source, $evidence_kind, $evidence_digest, $source_length,
              $fact_meta, $fact_source,
              'valid', $completeness, 'candidate', NULL);
            """;
        command.Parameters.AddWithValue("$guid", identity.Guid);
        command.Parameters.AddWithValue("$path", identity.SourcePath);
        command.Parameters.AddWithValue("$class", identity.ResourceClass);
        command.Parameters.AddWithValue("$node", EnumText(identity.NodeKind));
        command.Parameters.AddWithValue("$coverage", EnumText(identity.OutgoingCoverage));
        command.Parameters.AddWithValue("$meta", identity.MetaSha256);
        command.Parameters.AddWithValue("$source", identity.SourceSha256);
        command.Parameters.AddWithValue("$evidence_kind", identity.SourceEvidenceKind);
        command.Parameters.AddWithValue("$evidence_digest", identity.SourceEvidenceDigest);
        command.Parameters.AddWithValue("$source_length", identity.SourceLength);
        var identityFactsComplete = identity.NodeKind != AssetNodeKind.Structured;
        AddNullable(command, "$fact_meta", identityFactsComplete ? identity.MetaSha256 : null);
        AddNullable(command, "$fact_source", identityFactsComplete ? identity.SourceSha256 : null);
        command.Parameters.AddWithValue(
            "$completeness",
            identityFactsComplete ? "complete" : "pending");
        if (transaction == null)
        {
            ExecuteConstrainedInCurrentBoundary(command, "insert asset identity");
        }
        else
        {
            ExecuteConstrained(command, "insert asset identity");
        }
    }

    public void AcceptProvisionalIdentity(ProvisionalAssetIdentityInput identity)
    {
        AcceptProvisionalIdentity(identity, transaction: null);
    }

    private void AcceptProvisionalIdentity(
        ProvisionalAssetIdentityInput identity,
        SqliteTransaction? transaction)
    {
        EnsureWritable();
        ArgumentNullException.ThrowIfNull(identity);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO assets(
              guid, source_path, resource_class, node_kind, outgoing_coverage,
              meta_sha256, source_sha256,
              source_evidence_kind, source_evidence_digest, source_length,
              fact_meta_sha256, fact_source_sha256,
              validity, completeness, freshness, last_failure_code)
            VALUES (
              $guid, $path, $class, $node, $coverage,
              $meta, $pending,
              'content_sha256_v1', $pending, $source_length,
              NULL, NULL,
              'valid', 'pending', 'candidate', NULL);
            """;
        command.Parameters.AddWithValue("$guid", identity.Guid);
        command.Parameters.AddWithValue("$path", identity.SourcePath);
        command.Parameters.AddWithValue("$class", identity.ResourceClass);
        command.Parameters.AddWithValue("$node", EnumText(identity.NodeKind));
        command.Parameters.AddWithValue("$coverage", EnumText(identity.OutgoingCoverage));
        command.Parameters.AddWithValue("$meta", identity.MetaSha256);
        command.Parameters.AddWithValue("$pending", new string('0', 64));
        command.Parameters.AddWithValue("$source_length", identity.SourceLength);
        if (transaction == null)
        {
            ExecuteConstrainedInCurrentBoundary(command, "insert provisional asset identity");
        }
        else
        {
            ExecuteConstrained(command, "insert provisional asset identity");
        }
    }

    public void FinalizeIdentity(AssetIdentityInput identity)
    {
        EnsureWritable();
        ArgumentNullException.ThrowIfNull(identity);
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE assets
            SET source_sha256 = $source,
                source_evidence_kind = $evidence_kind,
                source_evidence_digest = $evidence_digest,
                source_length = $source_length,
                fact_source_sha256 = CASE
                  WHEN fact_source_sha256 IS NULL THEN NULL ELSE $source END
            WHERE guid = $guid AND source_path = $path AND resource_class = $class
              AND node_kind = $node AND outgoing_coverage = $coverage
              AND meta_sha256 = $meta AND completeness = 'pending';
            """;
        command.Parameters.AddWithValue("$guid", identity.Guid);
        command.Parameters.AddWithValue("$path", identity.SourcePath);
        command.Parameters.AddWithValue("$class", identity.ResourceClass);
        command.Parameters.AddWithValue("$node", EnumText(identity.NodeKind));
        command.Parameters.AddWithValue("$coverage", EnumText(identity.OutgoingCoverage));
        command.Parameters.AddWithValue("$meta", identity.MetaSha256);
        command.Parameters.AddWithValue("$source", identity.SourceSha256);
        command.Parameters.AddWithValue("$evidence_kind", identity.SourceEvidenceKind);
        command.Parameters.AddWithValue("$evidence_digest", identity.SourceEvidenceDigest);
        command.Parameters.AddWithValue("$source_length", identity.SourceLength);
        ExecuteConstrainedInCurrentBoundary(command, "finalize asset identity");
    }

    public AssetContributionMutation ReplaceIdentity(AssetIdentityInput identity)
    {
        EnsureWritable();
        ArgumentNullException.ThrowIfNull(identity);
        using var scope = BeginOperationTransaction();
        var removed = RemoveConflictingAssetContributions(
            scope.Transaction,
            identity.SourcePath,
            identity.Guid);
        AcceptIdentity(identity, scope.Transaction);
        scope.Commit();
        return new AssetContributionMutation(removed, Inserted: true);
    }

    public AssetContributionMutation ReplaceProvisionalIdentity(
        ProvisionalAssetIdentityInput identity)
    {
        EnsureWritable();
        ArgumentNullException.ThrowIfNull(identity);
        using var scope = BeginOperationTransaction();
        var removed = RemoveConflictingAssetContributions(
            scope.Transaction,
            identity.SourcePath,
            identity.Guid);
        AcceptProvisionalIdentity(identity, scope.Transaction);
        scope.Commit();
        return new AssetContributionMutation(removed, Inserted: true);
    }

    public AssetContributionMutation RemoveAssetContribution(string sourcePath)
    {
        EnsureWritable();
        AggregatorValue.RequireLogicalPath(sourcePath, nameof(sourcePath));
        using var scope = BeginOperationTransaction();
        var removed = SelectAssetGuids(
            scope.Transaction,
            "source_path = $path",
            sourcePath,
            guid: null);
        DeleteAssets(scope.Transaction, removed);
        scope.Commit();
        return new AssetContributionMutation(removed, Inserted: false);
    }

    public void AcceptTargetCatalogBatch(TargetCatalogBatchInput batch)
    {
        EnsureWritable();
        ArgumentNullException.ThrowIfNull(batch);
        using var scope = BeginOperationTransaction();
        var transaction = scope.Transaction;
        foreach (var entry in batch.Entries)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO target_catalog(guid, target_state)
                VALUES ($guid, $state);
                """;
            command.Parameters.AddWithValue("$guid", entry.Guid);
            command.Parameters.AddWithValue("$state", EnumText(entry.Kind));
            ExecuteConstrained(command, "insert target catalog entry");
        }

        scope.Commit();
    }

    private void AttachBaseline(BaselineGenerationInput baseline)
    {
        EnsureWritable();
        ArgumentNullException.ThrowIfNull(baseline);
        if (string.Equals(
                databasePath,
                baseline.DatabasePath,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new AggregatorContractException(
                "baseline_is_candidate",
                "A replacement candidate cannot use itself as its baseline generation.");
        }

        if (!File.Exists(baseline.DatabasePath))
        {
            throw new AggregatorContractException(
                "baseline_missing",
                "The selected baseline generation database does not exist.");
        }

        SqliteConnection? readerConnection = null;
        try
        {
            readerConnection = OpenReadOnly(baseline.DatabasePath);
            var baselineSchema = RequireValidatedMetadata(
                readerConnection,
                allowLegacyV4: true);
            if (baselineSchema.SchemaVersion is LegacySchemaVersion or ScopedSchemaVersion)
            {
                throw new AggregatorContractException(
                    "source_evidence_full_rebuild_required",
                    "This generation requires a fresh full candidate before changing coverage policy.");
            }

            using (var begin = readerConnection.CreateCommand())
            {
                begin.CommandText = "BEGIN;";
                begin.ExecuteNonQuery();
            }

            var integrity = ReadSingleColumn(readerConnection, "PRAGMA integrity_check;");
            if (integrity.Count != 1 ||
                !string.Equals(integrity[0], "ok", StringComparison.Ordinal) ||
                ReadSingleColumn(readerConnection, "PRAGMA foreign_key_check;").Count != 0)
            {
                throw new AggregatorContractException(
                    "baseline_integrity_failure",
                    "The selected baseline generation failed SQLite integrity validation.");
            }

            var actualDigest = ComputeLogicalContentSha256(readerConnection);
            if (!string.Equals(
                    actualDigest,
                    baseline.LogicalContentSha256,
                    StringComparison.Ordinal))
            {
                throw new AggregatorContractException(
                    "baseline_digest_mismatch",
                    "The selected baseline generation does not match its expected logical digest.");
            }

            ExecuteNonQuery("""
                CREATE TEMP TABLE baseline_assets (
                  guid TEXT PRIMARY KEY,
                  fact_meta_sha256 TEXT,
                  fact_source_sha256 TEXT,
                  CHECK ((fact_meta_sha256 IS NULL) = (fact_source_sha256 IS NULL))
                ) STRICT, WITHOUT ROWID;
                """);
            using (var transaction = BeginWriterTransaction())
            using (var select = readerConnection.CreateCommand())
            using (var insert = connection.CreateCommand())
            {
                select.CommandText = """
                    SELECT guid, fact_meta_sha256, fact_source_sha256
                    FROM assets ORDER BY guid;
                    """;
                insert.Transaction = transaction;
                insert.CommandText = """
                    INSERT INTO temp.baseline_assets(
                      guid, fact_meta_sha256, fact_source_sha256)
                    VALUES ($guid, $meta, $source);
                    """;
                var guidParameter = insert.Parameters.Add("$guid", SqliteType.Text);
                var metaParameter = insert.Parameters.Add("$meta", SqliteType.Text);
                var sourceParameter = insert.Parameters.Add("$source", SqliteType.Text);
                using var reader = select.ExecuteReader();
                while (reader.Read())
                {
                    guidParameter.Value = reader.GetString(0);
                    metaParameter.Value = reader.IsDBNull(1) ? DBNull.Value : reader.GetString(1);
                    sourceParameter.Value = reader.IsDBNull(2) ? DBNull.Value : reader.GetString(2);
                    RequireOne(insert.ExecuteNonQuery(), "stream baseline identity");
                }

                CommitWriterTransaction(transaction);
            }

            using var update = connection.CreateCommand();
            update.CommandText = """
                UPDATE staging_metadata
                SET baseline_logical_sha256 = $digest,
                    baseline_asset_count = (SELECT count(*) FROM temp.baseline_assets)
                WHERE singleton = 1 AND state = 'building';
                """;
            update.Parameters.AddWithValue("$digest", actualDigest);
            RequireOne(update.ExecuteNonQuery(), "record baseline generation");
            baselineConnection = readerConnection;
            readerConnection = null;
            baselineAttached = true;
        }
        catch (AggregatorContractException)
        {
            throw;
        }
        catch (Exception exception) when (exception is SqliteException or InvalidDataException)
        {
            throw new AggregatorContractException(
                "baseline_attach_failure",
                "The baseline generation could not be attached read-only: " + exception.Message);
        }
        finally
        {
            readerConnection?.Dispose();
        }
    }

    public void StartAttempt(ProviderFileStarted message)
    {
        EnsureWritable();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO file_attempts(
              attempt_id, source_guid, source_path, attempt_class,
              provider, registry_version, state,
              provisional_batch_count, provisional_fact_count,
              provisional_serialized_fact_bytes, committed_fact_count,
              failure_code, failure_message, elapsed_milliseconds,
              source_bytes_read, diagnostic_count)
            SELECT $attempt, guid, source_path, $class,
                   $provider, $registry, 'started',
                   0, 0, 0, 0, NULL, NULL, 0, 0, 0
            FROM assets
            WHERE guid = $guid AND source_path = $path;
            """;
        command.Parameters.AddWithValue("$attempt", message.AttemptId);
        command.Parameters.AddWithValue("$class", ClassifyAttempt(message));
        command.Parameters.AddWithValue("$provider", message.Provider);
        command.Parameters.AddWithValue("$registry", message.RegistryVersion);
        command.Parameters.AddWithValue("$guid", message.SourceGuid);
        command.Parameters.AddWithValue("$path", message.SourcePath);
        ExecuteConstrainedInCurrentBoundary(command, "start file attempt");
    }

    public void WriteBatch(
        ProviderFileStarted started,
        FactBatchProduced message)
    {
        EnsureWritable();
        using var scope = BeginOperationTransaction();
        var transaction = scope.Transaction;
        for (var ordinal = 0; ordinal < message.Batch.Facts.Count; ordinal++)
        {
            InsertProvisional(
                transaction,
                started,
                message.Batch.Sequence,
                ordinal,
                message.Batch.Facts[ordinal]);
        }

        using var update = connection.CreateCommand();
        update.Transaction = transaction;
        update.CommandText = """
            UPDATE file_attempts
            SET provisional_batch_count = provisional_batch_count + 1,
                provisional_fact_count = provisional_fact_count + $facts,
                provisional_serialized_fact_bytes =
                  provisional_serialized_fact_bytes + $bytes
            WHERE attempt_id = $attempt AND state = 'started';
            """;
        update.Parameters.AddWithValue("$facts", message.Batch.Facts.Count);
        update.Parameters.AddWithValue("$bytes", message.Batch.SerializedByteCount);
        update.Parameters.AddWithValue("$attempt", message.AttemptId);
        RequireOne(update.ExecuteNonQuery(), "account provisional FactBatch");
        scope.Commit();
    }

    public void CompleteAttempt(
        ProviderFileStarted started,
        ProviderFileCompleted message)
    {
        EnsureWritable();
        using var scope = BeginOperationTransaction();
        var transaction = scope.Transaction;
        RequireAttemptCounts(
            transaction,
            message.AttemptId,
            message.BatchCount,
            message.FactCount,
            message.SerializedFactBytes);
        using (var deletePrevious = connection.CreateCommand())
        {
            deletePrevious.Transaction = transaction;
            deletePrevious.CommandText = """
                DELETE FROM reference_evidence
                WHERE source_guid = $source AND provider = $provider;
                """;
            deletePrevious.Parameters.AddWithValue("$source", started.SourceGuid);
            deletePrevious.Parameters.AddWithValue("$provider", started.Provider);
            deletePrevious.ExecuteNonQuery();
        }

        using (var promote = connection.CreateCommand())
        {
            promote.Transaction = transaction;
            promote.CommandText = """
                INSERT INTO reference_evidence(
                  source_guid, target_guid, relation, target_state,
                  source_path, provider,
                  document_index, document_class_id, document_anchor,
                  document_stripped, field_path, source_line, source_column,
                  target_file_id, serialized_type,
                  meta_first_type, meta_first_assembly, meta_first_name)
                SELECT source_guid, target_guid, relation, target_state,
                       source_path, provider,
                       document_index, document_class_id, document_anchor,
                       document_stripped, field_path, source_line, source_column,
                       target_file_id, serialized_type,
                       meta_first_type, meta_first_assembly, meta_first_name
                FROM provisional_reference_facts
                WHERE attempt_id = $attempt
                ORDER BY batch_sequence, fact_ordinal;
                """;
            promote.Parameters.AddWithValue("$attempt", message.AttemptId);
            if (promote.ExecuteNonQuery() != message.FactCount)
            {
                throw new AggregatorContractException(
                    "promotion_count_mismatch",
                    "Promoted evidence count differs from FileCompleted.");
            }
        }

        DeleteProvisional(transaction, message.AttemptId);
        UpdateAttemptTerminal(
            transaction,
            message.AttemptId,
            "completed",
            failureCode: null,
            failureMessage: null,
            evidence: message.Evidence,
            committedFactCount: message.FactCount);
        RebuildSourceEdges(transaction, started.SourceGuid);
        UpdateAssetCoverage(
            transaction,
            started.SourceGuid,
            "complete",
            "candidate",
            promoteCurrentHashes: true,
            failureCode: null);
        scope.Commit();
    }

    public void FailAttempt(
        ProviderFileStarted started,
        ProviderFileFailed message)
    {
        EnsureWritable();
        using var scope = BeginOperationTransaction();
        var transaction = scope.Transaction;
        RequireAttemptCounts(
            transaction,
            message.AttemptId,
            message.ProvisionalBatchCount,
            message.ProvisionalFactCount,
            expectedBytes: null);
        DeleteProvisional(transaction, message.AttemptId);
        DeleteProviderEvidence(transaction, started.SourceGuid, started.Provider);
        var restoredLastKnownGood = TryRestoreLastKnownGood(transaction, started);
        UpdateAttemptTerminal(
            transaction,
            message.AttemptId,
            message.Cancelled ? "cancelled" : "failed",
            message.FailureCode,
            message.FailureMessage,
            message.Evidence,
            committedFactCount: 0);
        RebuildSourceEdges(transaction, started.SourceGuid);
        UpdateAssetCoverage(
            transaction,
            started.SourceGuid,
            "unknown",
            restoredLastKnownGood ? "stale" : "candidate",
            promoteCurrentHashes: false,
            message.FailureCode);
        scope.Commit();
    }

    public StagingDatabaseSnapshot ValidateAndSnapshot()
    {
        EnsureWritable();
        if (ScalarLong("SELECT count(*) FROM provisional_reference_facts;") != 0 ||
            ScalarLong("SELECT count(*) FROM file_attempts WHERE state = 'started';") != 0)
        {
            throw new AggregatorContractException(
                "incomplete_staging_attempts",
                "Staging cannot validate with provisional facts or open attempts.");
        }

        if (ScalarLong("SELECT count(*) FROM assets WHERE completeness = 'pending';") != 0)
        {
            throw new AggregatorContractException(
                "candidate_identity_incomplete",
                "Every accepted structured identity requires a terminal Provider outcome.");
        }

        if (ScalarLong(
                """
                SELECT count(*) FROM assets
                WHERE (completeness = 'complete' OR freshness = 'stale')
                  AND (fact_meta_sha256 IS NULL OR fact_source_sha256 IS NULL);
                """) != 0)
        {
            throw new AggregatorContractException(
                "candidate_fact_provenance_missing",
                "Complete or stale facts require their last-known-good source hashes.");
        }

        if (ScalarLong(
                """
                SELECT count(*) FROM assets
                WHERE source_evidence_kind NOT IN ('content_sha256_v1', 'strong_identity_v1')
                   OR length(source_evidence_digest) <> 64
                   OR source_evidence_digest GLOB '*[^0-9a-f]*'
                   OR source_length < 0
                   OR source_evidence_digest <> source_sha256;
                """) != 0)
        {
            throw new AggregatorContractException(
                "source_evidence_invalid",
                "Candidate Source Evidence is missing, malformed, or contradictory.");
        }

        ResolveTargetStates();
        FinalizeCandidateState();

        var integrity = ReadSingleColumn("PRAGMA integrity_check;");
        if (integrity.Count != 1 || !string.Equals(integrity[0], "ok", StringComparison.Ordinal) ||
            ReadSingleColumn("PRAGMA foreign_key_check;").Count != 0)
        {
            throw new AggregatorContractException(
                "sqlite_integrity_failure",
                "SQLite staging integrity validation failed.");
        }

        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                UPDATE staging_metadata SET state = 'validated'
                WHERE singleton = 1 AND state = 'building';
                """;
            RequireOne(ExecuteAutocommit(command), "validate staging metadata");
        }

        using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA optimize;";
            ExecuteAutocommit(command);
        }

        validated = true;
        CloseBaselineReader();
        connection.Close();
        return Inspect(databasePath, integrity);
    }

    private void FinalizeCandidateState()
    {
        using var command = connection.CreateCommand();
        command.CommandText = coverageSchema == ScopedCoverageSchema
            ? """
                UPDATE staging_metadata
                SET candidate_status = CASE
                      WHEN EXISTS (
                        SELECT 1 FROM assets a
                        WHERE a.validity <> 'valid' OR a.freshness <> 'candidate' OR
                          (a.completeness <> 'complete' AND NOT (
                            a.completeness = 'unknown' AND
                            a.last_failure_code = 'large_yaml_policy_disabled' AND
                            a.node_kind = 'opaque' AND
                            a.outgoing_coverage IN ('opaque', 'meta_only') AND
                            a.resource_class = 'yaml_candidate' AND
                            (lower(a.source_path) GLOB '*.unity' OR
                             lower(a.source_path) GLOB '*.prefab') AND
                            a.source_length >= 268435456 AND
                            EXISTS (
                              SELECT 1 FROM file_attempts f
                              WHERE f.source_guid = a.guid AND
                                f.provider = 'unity_yaml_deferred_v1' AND
                                f.registry_version = 'large_yaml_policy_v1' AND
                                f.state = 'failed' AND
                                f.failure_code = 'large_yaml_policy_disabled' AND
                                f.provisional_fact_count = 0 AND
                                f.committed_fact_count = 0)
                          ))) OR EXISTS (
                        SELECT 1 FROM file_attempts f
                        WHERE f.state <> 'completed' AND NOT (
                          f.provider = 'unity_yaml_deferred_v1' AND
                          f.registry_version = 'large_yaml_policy_v1' AND
                          f.state = 'failed' AND
                          f.failure_code = 'large_yaml_policy_disabled' AND
                          EXISTS (SELECT 1 FROM assets a WHERE a.guid = f.source_guid AND
                            a.completeness = 'unknown' AND
                            a.last_failure_code = 'large_yaml_policy_disabled')))
                        THEN 'valid_degraded'
                      ELSE 'valid_complete'
                    END,
                    removed_baseline_asset_count = 0
                WHERE singleton = 1 AND state = 'building';
                """
            : baselineAttached
            ? """
                UPDATE staging_metadata
                SET candidate_status = CASE
                      WHEN EXISTS (
                        SELECT 1 FROM assets
                        WHERE completeness <> 'complete' OR freshness = 'stale')
                        THEN 'valid_degraded'
                      ELSE 'valid_complete'
                    END,
                    removed_baseline_asset_count = (
                      SELECT count(*) FROM temp.baseline_assets b
                      WHERE NOT EXISTS (SELECT 1 FROM assets a WHERE a.guid = b.guid))
                WHERE singleton = 1 AND state = 'building';
                """
            : """
                UPDATE staging_metadata
                SET candidate_status = CASE
                      WHEN EXISTS (
                        SELECT 1 FROM assets
                        WHERE completeness <> 'complete' OR freshness = 'stale')
                        THEN 'valid_degraded'
                      ELSE 'valid_complete'
                    END,
                    removed_baseline_asset_count = 0
                WHERE singleton = 1 AND state = 'building';
                """;
        RequireOne(ExecuteAutocommit(command), "finalize candidate state");
    }

    private void ResolveTargetStates()
    {
        if (ScalarLong(
                "SELECT count(*) FROM target_catalog c INNER JOIN assets a ON a.guid = c.guid;") != 0)
        {
            throw new AggregatorContractException(
                "target_catalog_overlap",
                "A target GUID cannot be both an accepted asset and an excluded or unavailable target.");
        }

        using var transaction = BeginWriterTransaction();
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                UPDATE reference_evidence
                SET target_state = CASE
                  WHEN target_guid IN ($builtin0, $builtin1, $builtin2)
                    THEN 'external_builtin'
                  WHEN EXISTS (SELECT 1 FROM assets a WHERE a.guid = target_guid)
                    THEN 'project_target'
                  WHEN EXISTS (SELECT 1 FROM target_catalog c WHERE c.guid = target_guid)
                    THEN (SELECT c.target_state FROM target_catalog c WHERE c.guid = target_guid)
                  ELSE 'missing_target'
                END
                WHERE target_state = 'unresolved';
                """;
            for (var index = 0; index < AggregatorValue.BuiltInGuids.Count; index++)
            {
                command.Parameters.AddWithValue(
                    "$builtin" + index.ToString(CultureInfo.InvariantCulture),
                    AggregatorValue.BuiltInGuids[index]);
            }

            command.ExecuteNonQuery();
        }

        using (var verify = connection.CreateCommand())
        {
            verify.Transaction = transaction;
            verify.CommandText =
                "SELECT count(*) FROM reference_evidence WHERE target_state = 'unresolved';";
            if (Convert.ToInt64(verify.ExecuteScalar(), CultureInfo.InvariantCulture) != 0)
            {
                throw new AggregatorContractException(
                    "unresolved_target_state",
                    "Aggregator finalization left unresolved reference evidence.");
            }
        }

        CommitWriterTransaction(transaction);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        try
        {
            ambientWriterTransaction?.Dispose();
        }
        finally
        {
            ambientWriterTransaction = null;
            try
            {
                baselineConnection?.Dispose();
            }
            finally
            {
                connection.Dispose();
            }
        }
    }

    private OperationTransactionScope BeginOperationTransaction()
    {
        return ambientWriterTransaction == null
            ? new OperationTransactionScope(this, BeginWriterTransaction(), ownsTransaction: true)
            : new OperationTransactionScope(
                this,
                ambientWriterTransaction,
                ownsTransaction: false);
    }

    private SqliteTransaction BeginWriterTransaction()
    {
        var transaction = connection.BeginTransaction();
        Interlocked.Increment(ref transactionCount);
        return transaction;
    }

    private void CommitWriterTransaction(SqliteTransaction transaction)
    {
        transaction.Commit();
        Interlocked.Increment(ref commitCount);
    }

    private void CommitWriterBatch(SqliteTransaction transaction)
    {
        if (!ReferenceEquals(ambientWriterTransaction, transaction))
        {
            throw new InvalidOperationException("Aggregator writer batch identity changed.");
        }

        CommitWriterTransaction(transaction);
        ambientWriterTransaction = null;
    }

    private void RollbackWriterBatch(SqliteTransaction transaction)
    {
        if (!ReferenceEquals(ambientWriterTransaction, transaction))
        {
            return;
        }

        try
        {
            transaction.Rollback();
        }
        finally
        {
            ambientWriterTransaction = null;
        }
    }

    private int ExecuteAutocommit(SqliteCommand command)
    {
        Interlocked.Increment(ref transactionCount);
        var affected = command.ExecuteNonQuery();
        Interlocked.Increment(ref commitCount);
        return affected;
    }

    private void ExecuteConstrainedInCurrentBoundary(
        SqliteCommand command,
        string operation)
    {
        if (ambientWriterTransaction == null)
        {
            ExecuteAutocommitConstrained(command, operation);
            return;
        }

        command.Transaction = ambientWriterTransaction;
        ExecuteConstrained(command, operation);
    }

    internal sealed class WriterBatch : IDisposable
    {
        private AggregatorDatabase? owner;
        private SqliteTransaction? transaction;

        internal WriterBatch(AggregatorDatabase owner, SqliteTransaction transaction)
        {
            this.owner = owner;
            this.transaction = transaction;
        }

        public void Commit()
        {
            var currentOwner = owner ?? throw new ObjectDisposedException(nameof(WriterBatch));
            var currentTransaction = transaction ??
                throw new ObjectDisposedException(nameof(WriterBatch));
            currentOwner.CommitWriterBatch(currentTransaction);
            transaction = null;
            owner = null;
            currentTransaction.Dispose();
        }

        public void Dispose()
        {
            if (owner == null || transaction == null)
            {
                return;
            }

            var currentOwner = owner;
            var currentTransaction = transaction;
            owner = null;
            transaction = null;
            try
            {
                currentOwner.RollbackWriterBatch(currentTransaction);
            }
            finally
            {
                currentTransaction.Dispose();
            }
        }
    }

    private sealed class OperationTransactionScope : IDisposable
    {
        private readonly AggregatorDatabase owner;
        private readonly bool ownsTransaction;
        private bool committed;

        public OperationTransactionScope(
            AggregatorDatabase owner,
            SqliteTransaction transaction,
            bool ownsTransaction)
        {
            this.owner = owner;
            Transaction = transaction;
            this.ownsTransaction = ownsTransaction;
        }

        public SqliteTransaction Transaction { get; }

        public void Commit()
        {
            if (committed)
            {
                throw new InvalidOperationException("Writer operation transaction was already committed.");
            }

            if (ownsTransaction)
            {
                owner.CommitWriterTransaction(Transaction);
            }

            committed = true;
        }

        public void Dispose()
        {
            if (ownsTransaction)
            {
                Transaction.Dispose();
            }
        }
    }

    private void CloseBaselineReader()
    {
        if (baselineConnection is not { State: System.Data.ConnectionState.Open })
        {
            return;
        }

        using var rollback = baselineConnection.CreateCommand();
        rollback.CommandText = "ROLLBACK;";
        rollback.ExecuteNonQuery();
        baselineConnection.Close();
    }

    public static StagingDatabaseSnapshot Inspect(string databasePath)
    {
        SqliteRuntime.Initialize();
        using var connection = OpenReadOnly(databasePath);
        using var integrity = connection.CreateCommand();
        integrity.CommandText = "PRAGMA integrity_check;";
        var results = new List<string>();
        using (var reader = integrity.ExecuteReader())
        {
            while (reader.Read())
            {
                results.Add(reader.GetString(0));
            }
        }

        return Inspect(databasePath, results);
    }

    public static PublishedDatabaseQuerySnapshot ValidatePublishedForQuery(
        string databasePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        cancellationToken.ThrowIfCancellationRequested();
        SqliteRuntime.Initialize();
        using var connection = OpenReadOnly(databasePath);
        var schema = RequireValidatedMetadata(connection, allowLegacyV4: true);
        RequireSingleIntegrityResult(connection, "PRAGMA integrity_check;", "ok", cancellationToken);
        RequireNoRows(connection, "PRAGMA foreign_key_check;", cancellationToken);
        using var metadata = connection.CreateCommand();
        metadata.CommandTimeout = 10;
        metadata.CommandText = """
            SELECT candidate_status,
                   (SELECT count(*) FROM assets),
                   (SELECT count(*) FROM reference_evidence),
                   (SELECT count(*) FROM reference_edges)
            FROM staging_metadata
            WHERE singleton = 1 AND state = 'validated';
            """;
        using var registration = cancellationToken.Register(
            static state => ((SqliteCommand)state!).Cancel(),
            metadata);
        using var reader = metadata.ExecuteReader();
        cancellationToken.ThrowIfCancellationRequested();
        if (!reader.Read())
        {
            throw new InvalidDataException("Published SQLite metadata is missing.");
        }

        var snapshot = new PublishedDatabaseQuerySnapshot(
            schema.SchemaIdentity,
            schema.SchemaVersion,
            reader.GetString(0),
            reader.GetInt64(1),
            reader.GetInt64(2),
            reader.GetInt64(3)) { CoverageSchema = schema.CoverageSchema };
        if (reader.Read() ||
            snapshot.CandidateStatus is not ("valid_complete" or "valid_degraded") ||
            snapshot.AssetCount < 0 || snapshot.EvidenceCount < 0 || snapshot.EdgeCount < 0)
        {
            throw new InvalidDataException("Published SQLite query metadata is invalid.");
        }

        return snapshot;
    }

    private static StagingDatabaseSnapshot Inspect(
        string databasePath,
        IReadOnlyList<string> integrityResults)
    {
        using var connection = OpenReadOnly(databasePath);
        var schema = RequireValidatedMetadata(connection, allowLegacyV4: true);
        string candidateStatus;
        string? baselineLogicalContentSha256;
        long baselineAssetCount;
        long removedBaselineAssetCount;
        using (var metadata = connection.CreateCommand())
        {
            metadata.CommandText = """
                SELECT candidate_status, baseline_logical_sha256,
                       baseline_asset_count, removed_baseline_asset_count
                FROM staging_metadata WHERE singleton = 1;
                """;
            using var reader = metadata.ExecuteReader();
            if (!reader.Read())
            {
                throw new InvalidDataException("Validated staging metadata is missing.");
            }

            candidateStatus = reader.GetString(0);
            baselineLogicalContentSha256 = NullableString(reader, 1);
            baselineAssetCount = reader.GetInt64(2);
            removedBaselineAssetCount = reader.GetInt64(3);
        }

        var assets = new List<StoredAssetState>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = schema.SchemaVersion != LegacySchemaVersion
                ? """
                    SELECT guid, source_path, meta_sha256, source_sha256,
                           source_evidence_kind, source_evidence_digest, source_length,
                           fact_meta_sha256, fact_source_sha256,
                           validity, completeness, freshness, last_failure_code
                    FROM assets
                    ORDER BY guid;
                    """
                : """
                    SELECT guid, source_path, meta_sha256, source_sha256,
                           fact_meta_sha256, fact_source_sha256,
                           validity, completeness, freshness, last_failure_code
                    FROM assets
                    ORDER BY guid;
                    """;
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (schema.SchemaVersion != LegacySchemaVersion)
                {
                    assets.Add(new StoredAssetState(
                        reader.GetString(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.GetString(3),
                        reader.GetString(4),
                        reader.GetString(5),
                        reader.GetInt64(6),
                        NullableString(reader, 7),
                        NullableString(reader, 8),
                        reader.GetString(9),
                        reader.GetString(10),
                        reader.GetString(11),
                        NullableString(reader, 12)));
                }
                else
                {
                    assets.Add(new StoredAssetState(
                        reader.GetString(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.GetString(3),
                        null,
                        null,
                        null,
                        NullableString(reader, 4),
                        NullableString(reader, 5),
                        reader.GetString(6),
                        reader.GetString(7),
                        reader.GetString(8),
                        NullableString(reader, 9)));
                }
            }
        }

        var attempts = new List<StoredFileAttempt>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT source_guid, source_path, attempt_class, provider,
                       registry_version, state, provisional_batch_count,
                       provisional_fact_count, provisional_serialized_fact_bytes,
                       committed_fact_count, failure_code, failure_message,
                       elapsed_milliseconds, source_bytes_read, diagnostic_count
                FROM file_attempts
                ORDER BY source_guid, source_path, attempt_class, provider;
                """;
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                attempts.Add(new StoredFileAttempt(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.GetInt32(6),
                    reader.GetInt32(7),
                    reader.GetInt64(8),
                    reader.GetInt32(9),
                    NullableString(reader, 10),
                    NullableString(reader, 11),
                    reader.GetInt64(12),
                    reader.GetInt64(13),
                    reader.GetInt32(14)));
            }
        }

        var evidence = new List<StoredEvidence>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT source_guid, target_guid, relation, target_state,
                       source_path, provider,
                       document_index, document_class_id, document_anchor,
                       document_stripped, field_path, source_line, source_column,
                       target_file_id, serialized_type,
                       meta_first_type, meta_first_assembly, meta_first_name
                FROM reference_evidence
                ORDER BY source_guid, target_guid, relation, target_state,
                         source_path, provider,
                         coalesce(document_index, ''), coalesce(document_class_id, ''),
                         coalesce(document_anchor, ''), coalesce(document_stripped, ''),
                         field_path, source_line, source_column,
                         coalesce(target_file_id, ''), coalesce(serialized_type, ''),
                         coalesce(meta_first_type, ''), coalesce(meta_first_assembly, ''),
                         coalesce(meta_first_name, '');
                """;
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                evidence.Add(new StoredEvidence(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    NullableInt32(reader, 6),
                    NullableInt64(reader, 7),
                    NullableInt64(reader, 8),
                    reader.IsDBNull(9) ? null : reader.GetInt64(9) != 0,
                    reader.GetString(10),
                    reader.GetInt64(11),
                    reader.GetInt64(12),
                    NullableInt64(reader, 13),
                    NullableInt32(reader, 14),
                    NullableString(reader, 15),
                    NullableString(reader, 16),
                    NullableString(reader, 17)));
            }
        }

        var edges = new List<StoredEdge>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT source_guid, target_guid, relation
                FROM reference_edges
                ORDER BY source_guid, target_guid, relation;
                """;
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                edges.Add(new StoredEdge(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2)));
            }
        }

        return new StagingDatabaseSnapshot(
            schema.SchemaIdentity,
            schema.SchemaVersion,
            candidateStatus,
            baselineLogicalContentSha256,
            baselineAssetCount,
            removedBaselineAssetCount,
            ScalarLong(connection, "SELECT count(*) FROM assets WHERE freshness = 'stale';"),
            ScalarLong(
                connection,
                """
                SELECT count(*) FROM reference_evidence e
                INNER JOIN assets a ON a.guid = e.source_guid
                WHERE a.freshness = 'stale';
                """),
            ScalarLong(connection, "SELECT count(*) FROM assets;"),
            ScalarLong(connection, "SELECT count(*) FROM target_catalog;"),
            ScalarLong(connection, "SELECT count(*) FROM file_attempts;"),
            ScalarLong(connection, "SELECT count(*) FROM file_attempts WHERE state = 'completed';"),
            ScalarLong(connection, "SELECT count(*) FROM file_attempts WHERE state = 'failed';"),
            ScalarLong(connection, "SELECT count(*) FROM file_attempts WHERE state = 'cancelled';"),
            ScalarLong(connection, "SELECT count(*) FROM provisional_reference_facts;"),
            ScalarLong(connection, "SELECT count(*) FROM reference_evidence;"),
            ScalarLong(connection, "SELECT count(*) FROM reference_edges;"),
            ComputeLogicalContentSha256(connection),
            new FileInfo(databasePath).Length,
            FileSize(databasePath + "-wal"),
            FileSize(databasePath + "-journal"),
            assets,
            attempts,
            evidence,
            edges,
            integrityResults) { CoverageSchema = schema.CoverageSchema };
    }

    private void InsertProvisional(
        SqliteTransaction transaction,
        ProviderFileStarted started,
        int batchSequence,
        int factOrdinal,
        ReferenceFactInput fact)
    {
        var document = fact.Evidence.SourceDocument;
        var meta = fact.Evidence.MetaFirst;
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO provisional_reference_facts(
              attempt_id, batch_sequence, fact_ordinal,
              source_guid, target_guid, relation, target_state,
              source_path, provider,
              document_index, document_class_id, document_anchor,
              document_stripped, field_path, source_line, source_column,
              target_file_id, serialized_type,
              meta_first_type, meta_first_assembly, meta_first_name)
            VALUES (
              $attempt, $batch, $ordinal,
              $source, $target, $relation, $state,
              $path, $provider,
              $document_index, $document_class, $document_anchor,
              $document_stripped, $field, $line, $column,
              $file_id, $serialized_type,
              $meta_type, $meta_assembly, $meta_name);
            """;
        command.Parameters.AddWithValue("$attempt", started.AttemptId);
        command.Parameters.AddWithValue("$batch", batchSequence);
        command.Parameters.AddWithValue("$ordinal", factOrdinal);
        command.Parameters.AddWithValue("$source", fact.SourceGuid);
        command.Parameters.AddWithValue("$target", fact.TargetGuid);
        command.Parameters.AddWithValue("$relation", EnumText(fact.Relation));
        command.Parameters.AddWithValue("$state", EnumText(fact.TargetState));
        command.Parameters.AddWithValue("$path", fact.Evidence.SourcePath);
        command.Parameters.AddWithValue("$provider", fact.Evidence.Provider);
        AddNullable(command, "$document_index", document?.DocumentIndex);
        AddNullable(command, "$document_class", document?.ClassId);
        AddNullable(command, "$document_anchor", document?.Anchor);
        AddNullable(command, "$document_stripped", document == null ? null : document.Stripped ? 1 : 0);
        command.Parameters.AddWithValue("$field", fact.Evidence.FieldPath);
        command.Parameters.AddWithValue("$line", fact.Evidence.SourceLine);
        command.Parameters.AddWithValue("$column", fact.Evidence.SourceColumn);
        AddNullable(command, "$file_id", fact.Evidence.TargetFileId);
        AddNullable(command, "$serialized_type", fact.Evidence.SerializedType);
        AddNullable(command, "$meta_type", meta?.Type);
        AddNullable(command, "$meta_assembly", meta?.Assembly);
        AddNullable(command, "$meta_name", meta?.Name);
        ExecuteConstrained(command, "insert provisional reference fact");
    }

    private void RequireAttemptCounts(
        SqliteTransaction transaction,
        string attemptId,
        int expectedBatches,
        int expectedFacts,
        long? expectedBytes)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT provisional_batch_count, provisional_fact_count,
                   provisional_serialized_fact_bytes
            FROM file_attempts
            WHERE attempt_id = $attempt AND state = 'started';
            """;
        command.Parameters.AddWithValue("$attempt", attemptId);
        using var reader = command.ExecuteReader();
        if (!reader.Read() || reader.GetInt64(0) != expectedBatches ||
            reader.GetInt64(1) != expectedFacts ||
            expectedBytes.HasValue && reader.GetInt64(2) != expectedBytes.Value ||
            reader.Read())
        {
            throw new AggregatorContractException(
                "terminal_count_mismatch",
                "Provider terminal counts do not match staged FactBatch rows.");
        }
    }

    private void DeleteProvisional(SqliteTransaction transaction, string attemptId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            DELETE FROM provisional_reference_facts WHERE attempt_id = $attempt;
            """;
        command.Parameters.AddWithValue("$attempt", attemptId);
        command.ExecuteNonQuery();
    }

    private void DeleteProviderEvidence(
        SqliteTransaction transaction,
        string sourceGuid,
        string provider)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            DELETE FROM reference_evidence
            WHERE source_guid = $source AND provider = $provider;
            """;
        command.Parameters.AddWithValue("$source", sourceGuid);
        command.Parameters.AddWithValue("$provider", provider);
        command.ExecuteNonQuery();
    }

    private bool TryRestoreLastKnownGood(
        SqliteTransaction transaction,
        ProviderFileStarted started)
    {
        if (!baselineAttached)
        {
            return false;
        }

        string factMetaSha256;
        string factSourceSha256;
        using (var select = connection.CreateCommand())
        {
            select.Transaction = transaction;
            select.CommandText = """
                SELECT fact_meta_sha256, fact_source_sha256
                FROM temp.baseline_assets
                WHERE guid = $guid AND fact_meta_sha256 IS NOT NULL
                  AND fact_source_sha256 IS NOT NULL;
                """;
            select.Parameters.AddWithValue("$guid", started.SourceGuid);
            using var reader = select.ExecuteReader();
            if (!reader.Read())
            {
                return false;
            }

            factMetaSha256 = reader.GetString(0);
            factSourceSha256 = reader.GetString(1);
            if (reader.Read())
            {
                throw new AggregatorContractException(
                    "baseline_duplicate_identity",
                    "The baseline generation contains duplicate asset identities.");
            }
        }

        var baselineReader = baselineConnection ?? throw new AggregatorContractException(
            "baseline_reader_missing",
            "Last-known-good restoration requires the generation baseline reader.");
        using (var selectEvidence = baselineReader.CreateCommand())
        {
            selectEvidence.CommandText = """
                SELECT target_guid, relation,
                       document_index, document_class_id, document_anchor,
                       document_stripped, field_path, source_line, source_column,
                       target_file_id, serialized_type,
                       meta_first_type, meta_first_assembly, meta_first_name
                FROM reference_evidence
                WHERE source_guid = $source AND provider = $provider
                ORDER BY evidence_id;
                """;
            selectEvidence.Parameters.AddWithValue("$source", started.SourceGuid);
            selectEvidence.Parameters.AddWithValue("$provider", started.Provider);
            using var evidenceReader = selectEvidence.ExecuteReader();
            while (evidenceReader.Read())
            {
                InsertRestoredEvidence(transaction, started, evidenceReader);
            }
        }

        using var update = connection.CreateCommand();
        update.Transaction = transaction;
        update.CommandText = """
            UPDATE assets
            SET fact_meta_sha256 = $meta, fact_source_sha256 = $source
            WHERE guid = $guid;
            """;
        update.Parameters.AddWithValue("$meta", factMetaSha256);
        update.Parameters.AddWithValue("$source", factSourceSha256);
        update.Parameters.AddWithValue("$guid", started.SourceGuid);
        RequireOne(update.ExecuteNonQuery(), "restore last-known-good fact hashes");
        return true;
    }

    private void InsertRestoredEvidence(
        SqliteTransaction transaction,
        ProviderFileStarted started,
        SqliteDataReader reader)
    {
        using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = """
            INSERT INTO reference_evidence(
              source_guid, target_guid, relation, target_state,
              source_path, provider,
              document_index, document_class_id, document_anchor,
              document_stripped, field_path, source_line, source_column,
              target_file_id, serialized_type,
              meta_first_type, meta_first_assembly, meta_first_name)
            VALUES (
              $source, $target, $relation, 'unresolved',
              $path, $provider,
              $document_index, $document_class, $document_anchor,
              $document_stripped, $field, $line, $column,
              $file_id, $serialized_type,
              $meta_type, $meta_assembly, $meta_name);
            """;
        insert.Parameters.AddWithValue("$source", started.SourceGuid);
        insert.Parameters.AddWithValue("$target", reader.GetString(0));
        insert.Parameters.AddWithValue("$relation", reader.GetString(1));
        insert.Parameters.AddWithValue("$path", started.SourcePath);
        insert.Parameters.AddWithValue("$provider", started.Provider);
        AddNullable(insert, "$document_index", NullableInt32(reader, 2));
        AddNullable(insert, "$document_class", NullableInt64(reader, 3));
        AddNullable(insert, "$document_anchor", NullableInt64(reader, 4));
        AddNullable(insert, "$document_stripped", NullableInt64(reader, 5));
        insert.Parameters.AddWithValue("$field", reader.GetString(6));
        insert.Parameters.AddWithValue("$line", reader.GetInt64(7));
        insert.Parameters.AddWithValue("$column", reader.GetInt64(8));
        AddNullable(insert, "$file_id", NullableInt64(reader, 9));
        AddNullable(insert, "$serialized_type", NullableInt32(reader, 10));
        AddNullable(insert, "$meta_type", NullableString(reader, 11));
        AddNullable(insert, "$meta_assembly", NullableString(reader, 12));
        AddNullable(insert, "$meta_name", NullableString(reader, 13));
        RequireOne(insert.ExecuteNonQuery(), "restore last-known-good evidence");
    }

    private void UpdateAttemptTerminal(
        SqliteTransaction transaction,
        string attemptId,
        string state,
        string? failureCode,
        string? failureMessage,
        ProviderAttemptEvidence? evidence,
        int committedFactCount)
    {
        var validatedEvidence = (evidence ?? ProviderAttemptEvidence.Empty).Validate();
        if (committedFactCount < 0)
        {
            throw new AggregatorContractException(
                "invalid_committed_fact_count",
                "Committed Provider fact count cannot be negative.");
        }

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE file_attempts
            SET state = $state,
                failure_code = $code,
                failure_message = $message,
                committed_fact_count = $committed,
                elapsed_milliseconds = $elapsed,
                source_bytes_read = $bytes,
                diagnostic_count = $diagnostics
            WHERE attempt_id = $attempt AND state = 'started';
            """;
        command.Parameters.AddWithValue("$state", state);
        AddNullable(command, "$code", failureCode);
        AddNullable(command, "$message", failureMessage);
        command.Parameters.AddWithValue("$committed", committedFactCount);
        command.Parameters.AddWithValue("$elapsed", validatedEvidence.ElapsedMilliseconds);
        command.Parameters.AddWithValue("$bytes", validatedEvidence.SourceBytesRead);
        command.Parameters.AddWithValue("$diagnostics", validatedEvidence.DiagnosticCount);
        command.Parameters.AddWithValue("$attempt", attemptId);
        RequireOne(command.ExecuteNonQuery(), "complete file attempt");
    }

    private static string ClassifyAttempt(ProviderFileStarted message)
    {
        if (string.Equals(message.Provider, "meta_yaml_v1", StringComparison.Ordinal))
        {
            return "meta_yaml";
        }

        if (!string.Equals(message.Provider, "unity_yaml_v1", StringComparison.Ordinal))
        {
            return "provider_other";
        }

        return Path.GetExtension(message.SourcePath).ToLowerInvariant() switch
        {
            ".prefab" => "unity_yaml_prefab",
            ".unity" => "unity_yaml_scene",
            ".mat" => "unity_yaml_material",
            ".asset" => "unity_yaml_asset",
            ".anim" => "unity_yaml_animation",
            ".controller" => "unity_yaml_controller",
            _ => "unity_yaml_unknown"
        };
    }

    private void RebuildSourceEdges(SqliteTransaction transaction, string sourceGuid)
    {
        using (var delete = connection.CreateCommand())
        {
            delete.Transaction = transaction;
            delete.CommandText = "DELETE FROM reference_edges WHERE source_guid = $source;";
            delete.Parameters.AddWithValue("$source", sourceGuid);
            delete.ExecuteNonQuery();
        }

        using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = """
            INSERT INTO reference_edges(source_guid, target_guid, relation)
            SELECT DISTINCT source_guid, target_guid, relation
            FROM reference_evidence
            WHERE source_guid = $source
            ORDER BY source_guid, target_guid, relation;
            """;
        insert.Parameters.AddWithValue("$source", sourceGuid);
        insert.ExecuteNonQuery();
    }

    private void UpdateAssetCoverage(
        SqliteTransaction transaction,
        string sourceGuid,
        string completeness,
        string freshness,
        bool promoteCurrentHashes,
        string? failureCode)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE assets
            SET validity = 'valid', completeness = $completeness,
                freshness = $freshness, last_failure_code = $failure,
                fact_meta_sha256 = CASE
                  WHEN $promote = 1 THEN meta_sha256 ELSE fact_meta_sha256 END,
                fact_source_sha256 = CASE
                  WHEN $promote = 1 THEN source_sha256 ELSE fact_source_sha256 END
            WHERE guid = $guid;
            """;
        command.Parameters.AddWithValue("$completeness", completeness);
        command.Parameters.AddWithValue("$freshness", freshness);
        command.Parameters.AddWithValue("$promote", promoteCurrentHashes ? 1 : 0);
        AddNullable(command, "$failure", failureCode);
        command.Parameters.AddWithValue("$guid", sourceGuid);
        RequireOne(command.ExecuteNonQuery(), "update asset coverage");
    }

    private void EnsureWritable()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (validated)
        {
            throw new InvalidOperationException("Validated staging is immutable.");
        }
    }

    private static SqliteConnection OpenReadOnly(string path)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
            Cache = SqliteCacheMode.Private,
            Pooling = false,
            DefaultTimeout = 30
        }.ToString());
        connection.Open();
        return connection;
    }

    private static void RequireSingleIntegrityResult(
        SqliteConnection connection,
        string sql,
        string expected,
        CancellationToken cancellationToken)
    {
        using var command = connection.CreateCommand();
        command.CommandTimeout = 10;
        command.CommandText = sql;
        using var registration = cancellationToken.Register(
            static state => ((SqliteCommand)state!).Cancel(),
            command);
        using var reader = command.ExecuteReader();
        cancellationToken.ThrowIfCancellationRequested();
        if (!reader.Read() || !string.Equals(reader.GetString(0), expected, StringComparison.Ordinal) ||
            reader.Read())
        {
            throw new InvalidDataException("Published SQLite integrity validation failed.");
        }
    }

    private static void RequireNoRows(
        SqliteConnection connection,
        string sql,
        CancellationToken cancellationToken)
    {
        using var command = connection.CreateCommand();
        command.CommandTimeout = 10;
        command.CommandText = sql;
        using var registration = cancellationToken.Register(
            static state => ((SqliteCommand)state!).Cancel(),
            command);
        using var reader = command.ExecuteReader();
        cancellationToken.ThrowIfCancellationRequested();
        if (reader.Read())
        {
            throw new InvalidDataException("Published SQLite foreign-key validation failed.");
        }
    }

    private static DatabaseSchemaDescriptor RequireValidatedMetadata(
        SqliteConnection connection,
        bool allowLegacyV4 = false)
    {
        var applicationId = ScalarLong(connection, "PRAGMA application_id;");
        var schemaVersion = checked((int)ScalarLong(connection, "PRAGMA user_version;"));
        if (applicationId != ApplicationId)
        {
            throw new InvalidDataException("SQLite staging application identity changed.");
        }

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT schema_identity, fact_schema, coverage_schema, state,
                   candidate_status
            FROM staging_metadata WHERE singleton = 1;
            """;
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidDataException("SQLite staging metadata is missing.");
        }

        var schemaIdentity = reader.GetString(0);
        var coverageSchema = reader.GetString(2);
        var candidateStatus = reader.GetString(4);
        if (!string.Equals(reader.GetString(1), FactSchema, StringComparison.Ordinal) ||
            !string.Equals(reader.GetString(3), "validated", StringComparison.Ordinal) ||
            reader.GetString(4) is not ("valid_complete" or "valid_degraded") ||
            reader.Read())
        {
            throw new InvalidDataException("SQLite staging metadata is invalid or unvalidated.");
        }
        reader.Close();

        var current = schemaVersion == SchemaVersion &&
            string.Equals(schemaIdentity, SchemaIdentity, StringComparison.Ordinal) &&
            coverageSchema == CoverageSchema;
        var scoped = schemaVersion == ScopedSchemaVersion &&
            string.Equals(schemaIdentity, ScopedSchemaIdentity, StringComparison.Ordinal) &&
            coverageSchema == ScopedCoverageSchema;
        var legacy = allowLegacyV4 && schemaVersion == LegacySchemaVersion &&
            string.Equals(schemaIdentity, LegacySchemaIdentity, StringComparison.Ordinal) &&
            coverageSchema == CoverageSchema;
        if (!current && !scoped && !legacy)
        {
            throw new InvalidDataException("SQLite staging schema identity is unsupported.");
        }

        if (scoped && candidateStatus == "valid_complete" &&
            (ScalarLong(connection, """
                SELECT count(*) FROM assets a
                WHERE a.validity <> 'valid' OR a.freshness <> 'candidate' OR
                  (a.completeness <> 'complete' AND NOT (
                    a.completeness = 'unknown' AND
                    a.last_failure_code = 'large_yaml_policy_disabled' AND
                    a.node_kind = 'opaque' AND
                    a.outgoing_coverage IN ('opaque', 'meta_only') AND
                    a.resource_class = 'yaml_candidate' AND
                    (lower(a.source_path) GLOB '*.unity' OR
                     lower(a.source_path) GLOB '*.prefab') AND
                    a.source_length >= 268435456 AND
                    EXISTS (SELECT 1 FROM file_attempts f
                      WHERE f.source_guid = a.guid AND
                        f.provider = 'unity_yaml_deferred_v1' AND
                        f.registry_version = 'large_yaml_policy_v1' AND
                        f.state = 'failed' AND
                        f.failure_code = 'large_yaml_policy_disabled' AND
                        f.provisional_fact_count = 0 AND
                        f.committed_fact_count = 0)));
                """) != 0 ||
             ScalarLong(connection, """
                SELECT count(*) FROM file_attempts f
                WHERE f.state <> 'completed' AND NOT (
                  f.provider = 'unity_yaml_deferred_v1' AND
                  f.registry_version = 'large_yaml_policy_v1' AND
                  f.state = 'failed' AND
                  f.failure_code = 'large_yaml_policy_disabled' AND
                  EXISTS (SELECT 1 FROM assets a WHERE a.guid = f.source_guid AND
                    a.completeness = 'unknown' AND
                    a.last_failure_code = 'large_yaml_policy_disabled'));
                """) != 0))
        {
            throw new InvalidDataException(
                "Scoped complete coverage contains an unproven Provider or resource state.");
        }

        if ((current || scoped) && ScalarLong(
                connection,
                """
                SELECT count(*) FROM assets
                WHERE source_evidence_kind NOT IN ('content_sha256_v1', 'strong_identity_v1')
                   OR length(source_evidence_digest) <> 64
                   OR source_evidence_digest GLOB '*[^0-9a-f]*'
                   OR source_length < 0
                   OR source_evidence_digest <> source_sha256;
                """) != 0)
        {
            throw new InvalidDataException("SQLite Source Evidence is invalid.");
        }

        return new DatabaseSchemaDescriptor(schemaIdentity, schemaVersion, coverageSchema);
    }

    private IReadOnlyList<string> RemoveConflictingAssetContributions(
        SqliteTransaction transaction,
        string sourcePath,
        string guid)
    {
        var removed = SelectAssetGuids(
            transaction,
            "source_path = $path OR guid = $guid",
            sourcePath,
            guid);
        if (removed.Count > 1)
        {
            throw new AggregatorContractException(
                "path_replacement_ambiguous",
                "A path replacement cannot merge distinct provisional asset identities.");
        }

        DeleteAssets(transaction, removed);
        return removed;
    }

    private IReadOnlyList<string> SelectAssetGuids(
        SqliteTransaction transaction,
        string predicate,
        string sourcePath,
        string? guid)
    {
        using var select = connection.CreateCommand();
        select.Transaction = transaction;
        select.CommandText = "SELECT guid FROM assets WHERE " + predicate + " ORDER BY guid;";
        select.Parameters.AddWithValue("$path", sourcePath);
        if (guid != null)
        {
            select.Parameters.AddWithValue("$guid", guid);
        }

        var removed = new List<string>();
        using var reader = select.ExecuteReader();
        while (reader.Read())
        {
            removed.Add(reader.GetString(0));
        }

        return removed;
    }

    private void DeleteAssets(
        SqliteTransaction transaction,
        IReadOnlyList<string> removedGuids)
    {
        foreach (var guid in removedGuids)
        {
            using var delete = connection.CreateCommand();
            delete.Transaction = transaction;
            delete.CommandText = "DELETE FROM assets WHERE guid = $guid;";
            delete.Parameters.AddWithValue("$guid", guid);
            RequireOne(delete.ExecuteNonQuery(), "remove provisional asset contribution");
        }
    }

    private static string ComputeLogicalContentSha256(SqliteConnection connection)
    {
        var schema = RequireValidatedMetadata(connection, allowLegacyV4: true);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        AppendValue(hash, "staging_metadata");
        if (schema.CoverageSchema == ScopedCoverageSchema)
        {
            AppendValue(hash, schema.CoverageSchema);
        }
        AppendQuery(
            connection,
            hash,
            """
            SELECT candidate_status, coalesce(baseline_logical_sha256, ''),
                   baseline_asset_count, removed_baseline_asset_count
            FROM staging_metadata WHERE singleton = 1;
            """);
        AppendValue(hash, "assets");
        AppendQuery(
            connection,
            hash,
            schema.SchemaVersion != LegacySchemaVersion
                ? """
                    SELECT guid, source_path, resource_class, node_kind, outgoing_coverage,
                           meta_sha256, source_sha256,
                           source_evidence_kind, source_evidence_digest, source_length,
                           coalesce(fact_meta_sha256, ''), coalesce(fact_source_sha256, ''),
                           validity, completeness, freshness,
                           coalesce(last_failure_code, '')
                    FROM assets ORDER BY guid;
                    """
                : """
                    SELECT guid, source_path, resource_class, node_kind, outgoing_coverage,
                           meta_sha256, source_sha256,
                           coalesce(fact_meta_sha256, ''), coalesce(fact_source_sha256, ''),
                           validity, completeness, freshness,
                           coalesce(last_failure_code, '')
                    FROM assets ORDER BY guid;
                    """);
        AppendValue(hash, "target_catalog");
        AppendQuery(
            connection,
            hash,
            """
            SELECT guid, target_state
            FROM target_catalog ORDER BY guid;
            """);
        AppendValue(hash, "file_attempts");
        AppendQuery(
            connection,
            hash,
            """
            SELECT source_guid, source_path, attempt_class, provider, registry_version,
                   state, committed_fact_count,
                   coalesce(failure_code, ''), coalesce(failure_message, '')
            FROM file_attempts
            ORDER BY source_guid, source_path, attempt_class, provider, registry_version,
                     state, committed_fact_count,
                     coalesce(failure_code, ''), coalesce(failure_message, '');
            """);
        AppendValue(hash, "reference_evidence");
        AppendQuery(
            connection,
            hash,
            """
            SELECT source_guid, target_guid, relation, target_state,
                   source_path, provider,
                   coalesce(document_index, ''), coalesce(document_class_id, ''),
                   coalesce(document_anchor, ''), coalesce(document_stripped, ''),
                   field_path, source_line, source_column,
                   coalesce(target_file_id, ''), coalesce(serialized_type, ''),
                   coalesce(meta_first_type, ''), coalesce(meta_first_assembly, ''),
                   coalesce(meta_first_name, '')
            FROM reference_evidence
            ORDER BY source_guid, target_guid, relation, target_state,
                     source_path, provider,
                     coalesce(document_index, ''), coalesce(document_class_id, ''),
                     coalesce(document_anchor, ''), coalesce(document_stripped, ''),
                     field_path, source_line, source_column,
                     coalesce(target_file_id, ''), coalesce(serialized_type, ''),
                     coalesce(meta_first_type, ''), coalesce(meta_first_assembly, ''),
                     coalesce(meta_first_name, '');
            """);
        AppendValue(hash, "reference_edges");
        AppendQuery(
            connection,
            hash,
            """
            SELECT source_guid, target_guid, relation
            FROM reference_edges ORDER BY source_guid, target_guid, relation;
            """);
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private readonly record struct DatabaseSchemaDescriptor(
        string SchemaIdentity,
        int SchemaVersion,
        string CoverageSchema);

    private static void AppendQuery(
        SqliteConnection connection,
        IncrementalHash hash,
        string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            for (var index = 0; index < reader.FieldCount; index++)
            {
                var value = Convert.ToString(
                    reader.GetValue(index),
                    CultureInfo.InvariantCulture) ?? string.Empty;
                AppendValue(hash, value);
            }
        }
    }

    private static void AppendValue(IncrementalHash hash, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        Span<byte> buffer = stackalloc byte[sizeof(int)];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(buffer, bytes.Length);
        hash.AppendData(buffer);
        hash.AppendData(bytes);
    }

    private long ScalarLong(string sql)
    {
        return ScalarLong(connection, sql);
    }

    private static long ScalarLong(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private IReadOnlyList<string> ReadSingleColumn(string sql)
    {
        return ReadSingleColumn(connection, sql);
    }

    private static IReadOnlyList<string> ReadSingleColumn(
        SqliteConnection sourceConnection,
        string sql)
    {
        using var command = sourceConnection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var result = new List<string>();
        while (reader.Read())
        {
            result.Add(reader.GetString(0));
        }

        return result;
    }

    private void ExecuteNonQuery(string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static void ExecuteConstrained(SqliteCommand command, string operation)
    {
        try
        {
            RequireOne(command.ExecuteNonQuery(), operation);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new AggregatorContractException(
                "sqlite_constraint_failure",
                $"{operation} violated a staging uniqueness or integrity constraint: " +
                exception.Message);
        }
    }

    private void ExecuteAutocommitConstrained(SqliteCommand command, string operation)
    {
        try
        {
            RequireOne(ExecuteAutocommit(command), operation);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new AggregatorContractException(
                "sqlite_constraint_failure",
                $"{operation} violated a staging uniqueness or integrity constraint: " +
                exception.Message);
        }
    }

    private static void RequireOne(int affected, string operation)
    {
        if (affected != 1)
        {
            throw new AggregatorContractException(
                "sqlite_row_count_mismatch",
                $"{operation} affected {affected} rows.");
        }
    }

    private static void AddNullable(SqliteCommand command, string name, object? value)
    {
        command.Parameters.AddWithValue(name, value ?? DBNull.Value);
    }

    private static string EnumText<TEnum>(TEnum value)
        where TEnum : struct, Enum
    {
        return System.Text.Json.JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());
    }

    private static long FileSize(string path)
    {
        return File.Exists(path) ? new FileInfo(path).Length : 0;
    }

    private static int? NullableInt32(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetInt32(ordinal);
    }

    private static long? NullableInt64(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetInt64(ordinal);
    }

    private static string? NullableString(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }
}
