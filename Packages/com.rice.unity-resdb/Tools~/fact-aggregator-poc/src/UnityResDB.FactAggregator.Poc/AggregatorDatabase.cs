using System.Diagnostics;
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

internal sealed record DegradationAssetState(
    string SourcePath,
    string Completeness,
    string Freshness);

internal sealed record DegradationAttemptState(
    string SourcePath,
    string AttemptClass,
    string Provider,
    string State,
    string? FailureCode,
    string? FailureMessage,
    long ElapsedMilliseconds,
    int CommittedFactCount);

/// <summary>
/// Immutable production projection for the candidate degradation admission policy.
/// Detailed evidence and asset/attempt fields remain on <see cref="StagingDatabaseSnapshot"/>.
/// </summary>
internal sealed class DegradationView
{
    private DegradationView(
        string candidateStatus,
        long provisionalFactCount,
        IEnumerable<DegradationAssetState> assets,
        IEnumerable<DegradationAttemptState> attempts)
    {
        CandidateStatus = candidateStatus ?? throw new ArgumentNullException(nameof(candidateStatus));
        ProvisionalFactCount = provisionalFactCount;
        Assets = Array.AsReadOnly((assets ?? throw new ArgumentNullException(nameof(assets))).ToArray());
        Attempts = Array.AsReadOnly((attempts ?? throw new ArgumentNullException(nameof(attempts))).ToArray());
    }

    public string CandidateStatus { get; }

    public long ProvisionalFactCount { get; }

    public IReadOnlyList<DegradationAssetState> Assets { get; }

    public IReadOnlyList<DegradationAttemptState> Attempts { get; }

    public static DegradationView FromSnapshot(StagingDatabaseSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.Assets == null || snapshot.Attempts == null ||
            snapshot.Assets.Any(value => value == null) || snapshot.Attempts.Any(value => value == null))
            throw InvalidProjection();
        return Create(snapshot.CandidateStatus, snapshot.ProvisionalFactCount,
            snapshot.AssetCount, snapshot.AttemptCount, snapshot.CompletedAttemptCount,
            snapshot.FailedAttemptCount, snapshot.CancelledAttemptCount,
            snapshot.Assets.Select(value => new DegradationAssetState(
                value.SourcePath, value.Completeness, value.Freshness)),
            snapshot.Attempts.Select(value => new DegradationAttemptState(
                value.SourcePath, value.AttemptClass, value.Provider, value.State,
                value.FailureCode, value.FailureMessage, value.ElapsedMilliseconds,
                value.CommittedFactCount)));
    }

    internal static DegradationView Create(string candidateStatus, long provisionalFactCount,
        long assetCount, long attemptCount, long completedAttemptCount, long failedAttemptCount,
        long cancelledAttemptCount, IEnumerable<DegradationAssetState> assets,
        IEnumerable<DegradationAttemptState> attempts)
    {
        // Own every row before checking it, so neither adapter borrows mutable lists.
        if (assets == null || attempts == null || candidateStatus is not ("valid_complete" or "valid_degraded"))
            throw InvalidProjection();
        var view = new DegradationView(candidateStatus, provisionalFactCount, assets, attempts);
        if (assetCount != view.Assets.Count || attemptCount != view.Attempts.Count ||
            provisionalFactCount < 0 || candidateStatus is not ("valid_complete" or "valid_degraded") ||
            view.Assets.Any(value => value == null || string.IsNullOrWhiteSpace(value.SourcePath) ||
                value.Completeness is not ("pending" or "complete" or "unknown") ||
                value.Freshness is not ("candidate" or "stale")) ||
            view.Attempts.Any(value => value == null || string.IsNullOrWhiteSpace(value.SourcePath) ||
                value.State is not ("started" or "completed" or "failed" or "cancelled")) ||
            completedAttemptCount != view.Attempts.Count(value => value.State == "completed") ||
            failedAttemptCount != view.Attempts.Count(value => value.State == "failed") ||
            cancelledAttemptCount != view.Attempts.Count(value => value.State == "cancelled"))
            throw InvalidProjection();
        return view;
    }

    private static AggregatorContractException InvalidProjection() => new(
        "candidate_degradation_projection_invalid",
        "The current snapshot cannot supply a complete degradation projection.");
}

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
    public int ConflictedMetaSkippedCount { get; init; }
    public IReadOnlyList<string> ConflictedMetaPaths { get; init; } = Array.Empty<string>();
    public bool ConflictedMetaPathsTruncated { get; init; }
    public int MetaProjectionOverflowSkippedCount { get; init; }
    public IReadOnlyList<string> MetaProjectionOverflowPaths { get; init; } = Array.Empty<string>();
    public bool MetaProjectionOverflowPathsTruncated { get; init; }

    public DegradationView CreateDegradationView()
    {
        return DegradationView.FromSnapshot(this);
    }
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
    public int ConflictedMetaSkippedCount { get; init; }
    public int MetaProjectionOverflowSkippedCount { get; init; }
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

internal sealed partial class AggregatorDatabase : IDisposable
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
    public const int MetaCoverageSchemaVersion = 7;
    public const string MetaCoverageSchemaIdentity = "external-fact-staging-v7";
    public const string MetaCoverageSchema = "full_rebuild_coverage_v2";
    public const string DeferredLargeYamlReason = "large_yaml_policy_disabled";
    public const string ConflictedMetaReason = "conflicted_meta_skipped";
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

    private static readonly string MetaCoverageSchemaSql = ScopedSchemaSql
        .Replace("PRAGMA user_version = 6;", "PRAGMA user_version = 7;", StringComparison.Ordinal)
        .Replace(ScopedSchemaIdentity, MetaCoverageSchemaIdentity, StringComparison.Ordinal)
        .Replace(ScopedCoverageSchema, MetaCoverageSchema, StringComparison.Ordinal);

    private const string MetaCoverageEvidenceSql = """
        CREATE TABLE meta_coverage_summary (
          singleton INTEGER PRIMARY KEY CHECK (singleton = 1),
          conflicted_meta_skipped_count INTEGER NOT NULL CHECK (conflicted_meta_skipped_count >= 0),
          paths_truncated INTEGER NOT NULL CHECK (paths_truncated IN (0, 1))
        ) STRICT;
        INSERT INTO meta_coverage_summary(singleton, conflicted_meta_skipped_count, paths_truncated)
        VALUES (1, 0, 0);
        CREATE TABLE conflicted_meta_paths (
          source_path TEXT PRIMARY KEY,
          reason TEXT NOT NULL CHECK (reason = 'conflicted_meta_skipped')
        ) STRICT, WITHOUT ROWID;
        CREATE TABLE meta_projection_overflow_summary (
          singleton INTEGER PRIMARY KEY CHECK (singleton = 1),
          skipped_count INTEGER NOT NULL CHECK (skipped_count >= 0),
          paths_truncated INTEGER NOT NULL CHECK (paths_truncated IN (0, 1))
        ) STRICT;
        INSERT INTO meta_projection_overflow_summary(singleton, skipped_count, paths_truncated)
        VALUES (1, 0, 0);
        CREATE TABLE meta_projection_overflow_paths (
          source_path TEXT PRIMARY KEY,
          reason TEXT NOT NULL CHECK (reason = 'meta_projection_overflow')
        ) STRICT, WITHOUT ROWID;
        """;

    private readonly string databasePath;
    private readonly string coverageSchema;
    private readonly AggregatorStoragePolicy storagePolicy;
    private readonly SqliteConnection connection;
    private readonly SqliteCommand provisionalInsertCommand;
    private SqliteConnection? baselineConnection;
    private SqliteTransaction? ambientWriterTransaction;
    internal bool HasOpenWriterTransaction => ambientWriterTransaction != null;
    private long transactionCount;
    private long commitCount;
    private long transactionStopwatchTicks;
    private long commitStopwatchTicks;
    private AggregatorValidationBreakdown? validationBreakdown;
    private bool baselineAttached;
    private bool validated;
    private bool disposed;
    private bool rollbackFailed;

    public AggregatorDatabase(
        string databasePath,
        BaselineGenerationInput? baseline = null,
        string coverageSchema = CoverageSchema,
        AggregatorStoragePolicy storagePolicy = AggregatorStoragePolicy.DurableDefault
#if RESDB_PROVIDER_VALIDATION_HARNESS
        , bool inplaceResultStorage = false
#endif
        )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        var preserveBaseline = baseline?.PreserveUnchangedContributions == true;
        if (!Enum.IsDefined(storagePolicy))
            throw new ArgumentOutOfRangeException(nameof(storagePolicy));
        if (storagePolicy == AggregatorStoragePolicy.FreshFullCandidateFast &&
            (baseline != null || coverageSchema is not (ScopedCoverageSchema or MetaCoverageSchema
#if RESDB_PROVIDER_VALIDATION_HARNESS
                or ResourceBaseSchema.CoverageSchema
#endif
                )))
        {
            throw new AggregatorContractException(
                "storage_policy_invalid",
                "Fast candidate storage is only valid for an explicitly fresh Full candidate.");
        }
        if (coverageSchema is not (CoverageSchema or ScopedCoverageSchema or MetaCoverageSchema
#if RESDB_PROVIDER_VALIDATION_HARNESS
            or ResourceBaseSchema.CoverageSchema
#endif
            ) ||
            coverageSchema == ScopedCoverageSchema && baseline != null ||
            coverageSchema == MetaCoverageSchema && baseline != null && !preserveBaseline ||
            preserveBaseline && coverageSchema != MetaCoverageSchema)
        {
            throw new AggregatorContractException(
                "coverage_policy_invalid",
                "Scoped Full Rebuild coverage requires a fresh full candidate; only an " +
                "explicit v2 incremental successor may preserve unchanged contributions.");
        }

#if RESDB_PROVIDER_VALIDATION_HARNESS
        // The Base development selector is a routing marker for the harness;
        // the shared aggregator schema builder still needs the concrete v1
        // DDL branch. Normalize the local selector before schema creation so
        // it cannot fall through to the v2 metadata DDL.
        if (coverageSchema == ResourceBaseSchema.CoverageSchema)
            coverageSchema = CoverageSchema;
#endif
        this.coverageSchema = coverageSchema;
#if RESDB_PROVIDER_VALIDATION_HARNESS
        this.inplaceResultStorage = inplaceResultStorage;
        if (inplaceResultStorage && baseline != null)
            throw new AggregatorContractException("inplace_baseline_out_of_scope", "Experimental layout accepts no external baseline.");
#endif
        this.storagePolicy = storagePolicy;
        this.databasePath = Path.GetFullPath(databasePath);
        if (File.Exists(this.databasePath))
        {
            throw new IOException("Fact Aggregator staging database already exists.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(this.databasePath) ??
            throw new InvalidOperationException("Staging database has no parent directory."));
        if (preserveBaseline)
        {
            PreparePreservedBaselineCopy(
                baseline ?? throw new InvalidOperationException(
                    "A preserved baseline input is required."),
                this.databasePath);
        }
        SqliteRuntime.Initialize();
        connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = this.databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Private,
            Pooling = false,
            DefaultTimeout = 30
        }.ToString());
        try
        {
        connection.Open();
        ExecuteNonQuery("PRAGMA foreign_keys=ON;");
        ExecuteNonQuery("PRAGMA journal_mode=DELETE;");
        ExecuteNonQuery(storagePolicy == AggregatorStoragePolicy.FreshFullCandidateFast
            ? "PRAGMA synchronous=OFF;"
            : "PRAGMA synchronous=FULL;");
        var effectiveJournal = ScalarText("PRAGMA journal_mode;");
        var effectiveSync = ScalarLong("PRAGMA synchronous;");
        if (!string.Equals(effectiveJournal, "delete", StringComparison.OrdinalIgnoreCase) ||
            effectiveSync != (storagePolicy == AggregatorStoragePolicy.FreshFullCandidateFast ? 0 : 2))
        {
            throw new InvalidOperationException("SQLite candidate storage policy readback failed.");
        }
#if RESDB_PROVIDER_VALIDATION_HARNESS
        CandidateWriteCostHarnessControl.SettingsObserved.Value?.Invoke(
            effectiveJournal, checked((int)effectiveSync));
#endif
        ExecuteNonQuery("PRAGMA temp_store=FILE;");
        ExecuteNonQuery($"PRAGMA cache_size=-{PageCacheKiB};");
        ExecuteNonQuery($"PRAGMA mmap_size={MemoryMapBytes};");
        if (ScalarLong("PRAGMA temp_store;") != 1 ||
            ScalarLong("PRAGMA cache_size;") != -PageCacheKiB ||
            ScalarLong("PRAGMA mmap_size;") != MemoryMapBytes)
        {
            throw new InvalidOperationException("SQLite bounded-memory configuration was not applied.");
        }

        if (!preserveBaseline)
        {
            ExecuteNonQuery(coverageSchema switch
            {
                CoverageSchema => SchemaSql,
                ScopedCoverageSchema => ScopedSchemaSql,
                _ => MetaCoverageSchemaSql
            });
            if (coverageSchema == MetaCoverageSchema)
            {
                ExecuteNonQuery(MetaCoverageEvidenceSql);
            }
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
            command.Parameters.AddWithValue("$schema", coverageSchema switch
            {
                CoverageSchema => SchemaIdentity,
                ScopedCoverageSchema => ScopedSchemaIdentity,
                _ => MetaCoverageSchemaIdentity
            });
            command.Parameters.AddWithValue("$fact", FactSchema);
            command.Parameters.AddWithValue("$coverage", coverageSchema);
            RequireOne(command.ExecuteNonQuery(), "insert staging metadata");
        }
        else
        {
            var copied = RequireValidatedMetadata(connection, allowLegacyV4: false);
            if (copied.SchemaVersion != MetaCoverageSchemaVersion ||
                copied.SchemaIdentity != MetaCoverageSchemaIdentity ||
                copied.CoverageSchema != MetaCoverageSchema)
            {
                throw new AggregatorContractException(
                    "incremental_baseline_schema_mismatch",
                    "A v2 incremental successor requires a validated v2 baseline.");
            }
            using var reset = connection.CreateCommand();
            reset.CommandText = """
                UPDATE staging_metadata
                SET state = 'building', candidate_status = 'pending',
                    baseline_logical_sha256 = $digest,
                    baseline_asset_count = (SELECT count(*) FROM assets),
                    removed_baseline_asset_count = 0
                WHERE singleton = 1 AND state = 'validated';
                """;
            reset.Parameters.AddWithValue("$digest", baseline!.LogicalContentSha256);
            RequireOne(reset.ExecuteNonQuery(), "reopen preserved v2 baseline");
        }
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
        else if (coverageSchema is ScopedCoverageSchema or MetaCoverageSchema)
        {
            CreateBaselineAssetTable();
        }

        InitialIdentityCount = preserveBaseline
            ? ScalarLong("SELECT count(*) FROM assets;")
            : 0;

        Interlocked.Exchange(ref transactionCount, 0);
        Interlocked.Exchange(ref commitCount, 0);
        Interlocked.Exchange(ref transactionStopwatchTicks, 0);
        Interlocked.Exchange(ref commitStopwatchTicks, 0);

#if RESDB_PROVIDER_VALIDATION_HARNESS
        if (inplaceResultStorage) InitializeInplaceStorage();
#endif
        provisionalInsertCommand = connection.CreateCommand();
        provisionalInsertCommand.CommandText = """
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
#if RESDB_PROVIDER_VALIDATION_HARNESS
        if (inplaceResultStorage) provisionalInsertCommand.CommandText = InplaceInsertSql;
#endif
        foreach (var name in new[]
        {
            "$attempt", "$batch", "$ordinal", "$source", "$target", "$relation", "$state",
            "$path", "$provider", "$document_index", "$document_class", "$document_anchor",
            "$document_stripped", "$field", "$line", "$column", "$file_id",
            "$serialized_type", "$meta_type", "$meta_assembly", "$meta_name"
        })
        {
            var type = name is "$batch" or "$ordinal" or "$document_index" or
                "$document_class" or "$document_anchor" or "$document_stripped" or
                "$line" or "$column" or "$file_id" or "$serialized_type"
                    ? SqliteType.Integer : SqliteType.Text;
            provisionalInsertCommand.Parameters.Add(name, type);
        }
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public string DatabasePath => databasePath;

    public int BaselineReaderConnectionCount => baselineConnection == null ? 0 : 1;

    public long InitialIdentityCount { get; }

    public long TransactionCount => Interlocked.Read(ref transactionCount);

    public long CommitCount => Interlocked.Read(ref commitCount);

    public long TransactionMicroseconds => ToMicroseconds(
        Interlocked.Read(ref transactionStopwatchTicks));

    public long CommitMicroseconds => ToMicroseconds(
        Interlocked.Read(ref commitStopwatchTicks));

    internal AggregatorValidationBreakdown? ValidationBreakdown => validationBreakdown;

    public AggregatorStoragePolicy StoragePolicy => storagePolicy;

    public string EffectiveJournalMode => ScalarText("PRAGMA journal_mode;");

    public int EffectiveSynchronous => checked((int)ScalarLong("PRAGMA synchronous;"));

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

    private FormalBaseSnapshotStore? attachedFormalBaseStore;
    internal FormalBaseSnapshotStore AttachFormalBaseStore(FormalBaseWriteContext context, CancellationToken token) =>
        attachedFormalBaseStore = FormalBaseSnapshotStore.Attach(connection, databasePath, context, () => ambientWriterTransaction, token);

#if RESDB_PROVIDER_VALIDATION_HARNESS
    private ResourceBaseSnapshotStore? attachedResourceBaseStore;
    internal ResourceBaseSnapshotStore AttachResourceBaseStore(string projectId, string instanceId, string configHash, string buildEpoch)
    {
        return attachedResourceBaseStore = ResourceBaseSnapshotStore.Attach(
            connection,
            databasePath,
            projectId,
            instanceId,
            configHash,
            buildEpoch,
            () => ambientWriterTransaction);
    }
#endif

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

    private static void PreparePreservedBaselineCopy(
        BaselineGenerationInput baseline,
        string candidatePath)
    {
        if (!baseline.PreserveUnchangedContributions)
        {
            throw new AggregatorContractException(
                "incremental_baseline_mode_invalid",
                "A preserved v2 candidate requires explicit baseline preservation.");
        }
        if (string.Equals(
                Path.GetFullPath(candidatePath),
                baseline.DatabasePath,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new AggregatorContractException(
                "baseline_is_candidate",
                "A replacement candidate cannot use itself as its baseline generation.");
        }

        var inspected = Inspect(baseline.DatabasePath);
        if (inspected.SchemaVersion != MetaCoverageSchemaVersion ||
            inspected.SchemaIdentity != MetaCoverageSchemaIdentity ||
            inspected.CoverageSchema != MetaCoverageSchema ||
            inspected.CandidateStatus != "valid_complete" ||
            inspected.LogicalContentSha256 != baseline.LogicalContentSha256)
        {
            throw new AggregatorContractException(
                "incremental_baseline_invalid",
                "The preserved v2 baseline is incompatible, degraded, or changed.");
        }

        File.Copy(baseline.DatabasePath, candidatePath, overwrite: false);
        File.SetAttributes(candidatePath, FileAttributes.Normal);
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
            var validBaseline = baseline.PreserveUnchangedContributions
                ? coverageSchema == MetaCoverageSchema &&
                  baselineSchema.SchemaVersion == MetaCoverageSchemaVersion &&
                  baselineSchema.SchemaIdentity == MetaCoverageSchemaIdentity &&
                  baselineSchema.CoverageSchema == MetaCoverageSchema
                : coverageSchema == CoverageSchema &&
                  baselineSchema.SchemaVersion == SchemaVersion &&
                  baselineSchema.SchemaIdentity == SchemaIdentity &&
                  baselineSchema.CoverageSchema == CoverageSchema;
            if (!validBaseline)
            {
                throw new AggregatorContractException(
                    "source_evidence_full_rebuild_required",
                    "The selected baseline cannot cross or weaken its coverage policy.");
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

            CreateBaselineAssetTable();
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

    private void CreateBaselineAssetTable()
    {
        ExecuteNonQuery("""
            CREATE TEMP TABLE baseline_assets (
              guid TEXT PRIMARY KEY,
              fact_meta_sha256 TEXT,
              fact_source_sha256 TEXT,
              CHECK ((fact_meta_sha256 IS NULL) = (fact_source_sha256 IS NULL))
            ) STRICT, WITHOUT ROWID;
            """);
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
#if RESDB_PROVIDER_VALIDATION_HARNESS
        if (inplaceResultStorage) StartInplaceResult(message);
#endif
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
#if RESDB_PROVIDER_VALIDATION_HARNESS
        if (inplaceResultStorage) { CompleteInplaceResult(started, message); return; }
#endif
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

        attachedFormalBaseStore?.CaptureCompletedAttempt(started, message, transaction);
#if RESDB_PROVIDER_VALIDATION_HARNESS
        attachedResourceBaseStore?.CaptureCompletedAttempt(started, message, transaction);
#endif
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
#if RESDB_PROVIDER_VALIDATION_HARNESS
        if (inplaceResultStorage) { FailInplaceResult(started, message); return; }
#endif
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

    public void ChangeMetaPolicyExclusion(string sourcePath, string? reason)
    {
        EnsureWritable();
        AggregatorValue.RequireLogicalPath(sourcePath, nameof(sourcePath));
        if (coverageSchema != MetaCoverageSchema || sourcePath.Length > 4096 ||
            reason is not (null or ConflictedMetaReason or "meta_projection_overflow"))
            throw new AggregatorContractException("meta_coverage_evidence_invalid",
                "An exclusion mutation must use a v2 owning path and known reason.");
        using var scope = BeginOperationTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = scope.Transaction;
        command.CommandText = """
            DELETE FROM conflicted_meta_paths WHERE source_path = $path;
            DELETE FROM meta_projection_overflow_paths WHERE source_path = $path;
            """;
        command.Parameters.AddWithValue("$path", sourcePath);
        command.ExecuteNonQuery();
        if (reason != null)
        {
            command.CommandText = reason == ConflictedMetaReason
                ? "INSERT INTO conflicted_meta_paths(source_path, reason) VALUES ($path, $reason);"
                : "INSERT INTO meta_projection_overflow_paths(source_path, reason) VALUES ($path, $reason);";
            command.Parameters.AddWithValue("$reason", reason);
            RequireOne(command.ExecuteNonQuery(), "replace meta exclusion state");
        }
        scope.Commit();
    }

    public void SetMetaCoverageEvidence(MetaCoverageEvidence evidence)
    {
        EnsureWritable();
        ArgumentNullException.ThrowIfNull(evidence);
        if (coverageSchema != MetaCoverageSchema)
            throw new AggregatorContractException("meta_coverage_evidence_invalid",
                "Meta exclusions require the v2 coverage schema.");
        if (!evidence.UseStoredExclusionState)
        {
            var conflict = evidence.CompleteConflictedMetaPaths ?? evidence.ConflictedMetaPaths;
            var overflow = evidence.MetaProjectionOverflowPaths ?? Array.Empty<string>();
            if (conflict == null ||
                conflict.Count != evidence.ConflictedMetaSkippedCount ||
                !ValidBoundedEvidence(evidence.ConflictedMetaSkippedCount,
                    evidence.ConflictedMetaPaths, evidence.ConflictedMetaPathsTruncated) ||
                !evidence.ConflictedMetaPaths.SequenceEqual(conflict.Take(32), StringComparer.Ordinal) ||
                overflow.Count != evidence.MetaProjectionOverflowSkippedCount ||
                !ValidBoundedEvidence(evidence.MetaProjectionOverflowSkippedCount,
                    overflow, evidence.MetaProjectionOverflowPathsTruncated))
                throw new AggregatorContractException("meta_coverage_evidence_invalid",
                    "Summary-only exclusions cannot replace exact owning-path state.");
            using (var clear = connection.CreateCommand())
            {
                clear.Transaction = ambientWriterTransaction;
                clear.CommandText = "DELETE FROM conflicted_meta_paths; DELETE FROM meta_projection_overflow_paths;";
                clear.ExecuteNonQuery();
            }
            foreach (var path in conflict) ChangeMetaPolicyExclusion(path, ConflictedMetaReason);
            foreach (var path in overflow) ChangeMetaPolicyExclusion(path, "meta_projection_overflow");
        }
        using var scope = BeginOperationTransaction();
        using var summary = connection.CreateCommand();
        summary.Transaction = scope.Transaction;
        summary.CommandText = """
            UPDATE meta_coverage_summary SET
                conflicted_meta_skipped_count = (SELECT count(*) FROM conflicted_meta_paths),
                paths_truncated = (SELECT count(*) > 32 FROM conflicted_meta_paths)
            WHERE singleton = 1;
            UPDATE meta_projection_overflow_summary SET
                skipped_count = (SELECT count(*) FROM meta_projection_overflow_paths),
                paths_truncated = (SELECT count(*) > 32 FROM meta_projection_overflow_paths)
            WHERE singleton = 1;
            """;
        summary.ExecuteNonQuery();
        scope.Commit();
    }

    private static bool ValidBoundedEvidence(int count, IReadOnlyList<string> paths, bool truncated)
    {
        return count >= 0 && paths.Count <= 32 && paths.Count <= count &&
            truncated == (paths.Count < count) &&
            paths.Distinct(StringComparer.Ordinal).Count() == paths.Count &&
            paths.SequenceEqual(paths.OrderBy(value => value, StringComparer.Ordinal)) &&
            paths.All(value => !string.IsNullOrWhiteSpace(value) && value.Length <= 4096 && !Path.IsPathRooted(value));
    }

    public StagingDatabaseSnapshot ValidateAndSnapshot() => ValidateCandidate(AggregatorResultMode.Detailed).Detail!;

    public CandidateInspection ValidateCandidate(AggregatorResultMode mode)
    {
        EnsureWritable();
#if RESDB_PROVIDER_VALIDATION_HARNESS
        if (inplaceResultStorage) ValidateInplaceResults();
#endif
        var costs = new InspectionCostDiagnostics();
        var preflightStarted = Stopwatch.GetTimestamp();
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

        var preflightMicroseconds = ToMicroseconds(
            Stopwatch.GetTimestamp() - preflightStarted);

        var targetResolutionStarted = Stopwatch.GetTimestamp();
        ResolveTargetStates(costs);
        var targetResolutionMicroseconds = ToMicroseconds(
            Stopwatch.GetTimestamp() - targetResolutionStarted);

        var candidateFinalizationStarted = Stopwatch.GetTimestamp();
        FinalizeCandidateState();
        var candidateFinalizationMicroseconds = ToMicroseconds(
            Stopwatch.GetTimestamp() - candidateFinalizationStarted);

        var integrityStarted = Stopwatch.GetTimestamp();
        var integrity = ReadSingleColumn("PRAGMA integrity_check;");
        if (integrity.Count != 1 || !string.Equals(integrity[0], "ok", StringComparison.Ordinal) ||
            ReadSingleColumn("PRAGMA foreign_key_check;").Count != 0)
        {
            throw new AggregatorContractException(
                "sqlite_integrity_failure",
                "SQLite staging integrity validation failed.");
        }
        var integrityMicroseconds = ToMicroseconds(
            Stopwatch.GetTimestamp() - integrityStarted);

        var metadataFinalizeStarted = Stopwatch.GetTimestamp();
        using (var timing = costs.Start("validation.metadata_finalize", "validated_state_update"))
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                UPDATE staging_metadata SET state = 'validated'
                WHERE singleton = 1 AND state = 'building';
                """;
            RequireOne(ExecuteAutocommit(command), "validate staging metadata");
            timing.Complete();
        }

        using (var timing = costs.Start("validation.metadata_finalize", "pragma_optimize"))
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA optimize;";
            ExecuteAutocommit(command);
            timing.Complete();
        }

        var metadataFinalizeMicroseconds = ToMicroseconds(
            Stopwatch.GetTimestamp() - metadataFinalizeStarted);

        var closeGapStarted = Stopwatch.GetTimestamp();
        validated = true;
        CloseBaselineReader();
        provisionalInsertCommand.Dispose();
        connection.Close();
        var closeAndDisposeGapMicroseconds = ToMicroseconds(Stopwatch.GetTimestamp() - closeGapStarted);
        var inspectStarted = Stopwatch.GetTimestamp();
        var snapshot = ReadCandidate(databasePath, integrity, mode, costs,
            mode == AggregatorResultMode.Detailed ? "validation.inspect" : "validation.summary");
        var inspectMicroseconds = ToMicroseconds(Stopwatch.GetTimestamp() - inspectStarted);
        validationBreakdown = new AggregatorValidationBreakdown(
            preflightMicroseconds,
            targetResolutionMicroseconds,
            candidateFinalizationMicroseconds,
            integrityMicroseconds,
            metadataFinalizeMicroseconds,
            mode == AggregatorResultMode.Detailed ? inspectMicroseconds : null,
            costs.Snapshot(), closeAndDisposeGapMicroseconds, mode,
            mode == AggregatorResultMode.Summary ? inspectMicroseconds : null);
#if RESDB_PROVIDER_VALIDATION_HARNESS
        CandidateSummaryHarnessObserver.Completed.Value?.Invoke(mode, snapshot, validationBreakdown);
#endif
        return snapshot;
    }

    private void FinalizeCandidateState()
    {
        using var command = connection.CreateCommand();
        command.CommandText = coverageSchema is ScopedCoverageSchema or MetaCoverageSchema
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
                    removed_baseline_asset_count = (
                      SELECT count(*) FROM temp.baseline_assets b
                      WHERE NOT EXISTS (SELECT 1 FROM assets a WHERE a.guid = b.guid))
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

    private void ResolveTargetStates(InspectionCostDiagnostics costs)
    {
#if RESDB_PROVIDER_VALIDATION_HARNESS
        if (inplaceResultStorage) { ResolveInplaceTargets(costs); return; }
#endif
        using (var timing = costs.Start("validation.target_resolution", "overlap_check"))
        {
            if (ScalarLong(
                "SELECT count(*) FROM target_catalog c INNER JOIN assets a ON a.guid = c.guid;") != 0)
        {
            throw new AggregatorContractException(
                "target_catalog_overlap",
                "A target GUID cannot be both an accepted asset and an excluded or unavailable target.");
        }

            timing.Complete();
        }

        using var transaction = costs.Measure("validation.target_resolution", "transaction_begin", BeginWriterTransaction);
        using (var timing = costs.Start("validation.target_resolution", "update"))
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
            timing.Complete();
        }

        using (var timing = costs.Start("validation.target_resolution", "unresolved_verification"))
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
            timing.Complete();
        }

        costs.Measure("validation.target_resolution", "transaction_commit", () => CommitWriterTransaction(transaction));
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
                provisionalInsertCommand.Dispose();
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
        var started = Stopwatch.GetTimestamp();
        try
        {
            var transaction = connection.BeginTransaction();
            Interlocked.Increment(ref transactionCount);
            return transaction;
        }
        finally
        {
            Interlocked.Add(
                ref transactionStopwatchTicks,
                Stopwatch.GetTimestamp() - started);
        }
    }

    private void CommitWriterTransaction(SqliteTransaction transaction)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            transaction.Commit();
            Interlocked.Increment(ref commitCount);
        }
        finally
        {
            Interlocked.Add(
                ref commitStopwatchTicks,
                Stopwatch.GetTimestamp() - started);
        }
    }

    private void CommitWriterBatch(SqliteTransaction transaction)
    {
#if RESDB_PROVIDER_VALIDATION_HARNESS
        CandidateWriteCostHarnessControl.BeforeWriterBatchCommit.Value?.Invoke();
#endif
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
        catch
        {
            rollbackFailed = true;
            throw;
        }
        finally
        {
            ambientWriterTransaction = null;
        }
    }

    private int ExecuteAutocommit(SqliteCommand command)
    {
        var started = Stopwatch.GetTimestamp();
        Interlocked.Increment(ref transactionCount);
        try
        {
            var affected = command.ExecuteNonQuery();
            Interlocked.Increment(ref commitCount);
            return affected;
        }
        finally
        {
            var elapsed = Stopwatch.GetTimestamp() - started;
            Interlocked.Add(ref transactionStopwatchTicks, elapsed);
            Interlocked.Add(ref commitStopwatchTicks, elapsed);
        }
    }

    private static long ToMicroseconds(long stopwatchTicks) => Math.Max(0,
        checked(stopwatchTicks * 1_000_000L / Stopwatch.Frequency));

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
                try
                {
                    if (!committed)
                        Transaction.Rollback();
                }
                catch
                {
                    owner.rollbackFailed = true;
                    throw;
                }
                finally
                {
                    Transaction.Dispose();
                }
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

    public static StagingDatabaseSnapshot Inspect(string databasePath,
        InspectionCostDiagnostics? costs = null, string parent = "inspect")
    {
        using var total = costs?.Start(parent, "total");
        SqliteRuntime.Initialize();
        using var connection = costs == null ? OpenReadOnly(databasePath) :
            costs.Measure(parent, "integrity_connection_open", () => OpenReadOnly(databasePath));
        using var integrityTiming = costs?.Start(parent, "integrity_check");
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

        integrityTiming?.Complete();
        integrityTiming?.Dispose();
        var snapshot = Inspect(databasePath, results, costs, parent + ".snapshot");
        total?.Complete();
        return snapshot;
    }

    public static PublishedDatabaseQuerySnapshot ValidatePublishedForQuery(
        string databasePath,
        CancellationToken cancellationToken = default,
        InspectionCostDiagnostics? costs = null, string parent = "query_entry")
    {
        using var total = costs?.Start(parent, "database_validation");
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

        var conflictCount = schema.CoverageSchema == MetaCoverageSchema
            ? checked((int)ScalarLong(connection,
                "SELECT conflicted_meta_skipped_count FROM meta_coverage_summary WHERE singleton = 1;"))
            : 0;
        var overflowCount = schema.CoverageSchema == MetaCoverageSchema
            ? checked((int)ScalarLong(connection,
                "SELECT skipped_count FROM meta_projection_overflow_summary WHERE singleton = 1;"))
            : 0;
        var snapshot = new PublishedDatabaseQuerySnapshot(
            schema.SchemaIdentity,
            schema.SchemaVersion,
            reader.GetString(0),
            reader.GetInt64(1),
            reader.GetInt64(2),
            reader.GetInt64(3))
        {
            CoverageSchema = schema.CoverageSchema,
            ConflictedMetaSkippedCount = conflictCount,
            MetaProjectionOverflowSkippedCount = overflowCount
        };
        if (reader.Read() ||
            snapshot.CandidateStatus is not ("valid_complete" or "valid_degraded") ||
            snapshot.AssetCount < 0 || snapshot.EvidenceCount < 0 || snapshot.EdgeCount < 0)
        {
            throw new InvalidDataException("Published SQLite query metadata is invalid.");
        }

        total?.Complete();
        return snapshot;
    }

    private static StagingDatabaseSnapshot Inspect(
        string databasePath,
        IReadOnlyList<string> integrityResults,
        InspectionCostDiagnostics? costs = null, string parent = "inspect.snapshot")
        => ReadCandidate(databasePath, integrityResults, AggregatorResultMode.Detailed, costs, parent).Detail!;

    public static CandidateInspection InspectSummary(string databasePath,
        InspectionCostDiagnostics? costs = null, string parent = "summary")
    {
        SqliteRuntime.Initialize();
        using var connection = OpenReadOnly(databasePath);
        var integrity = ReadSingleColumn(connection, "PRAGMA integrity_check;");
        // Match explicit Inspect's integrity observation; schema/canonical validation
        // uses the shared validated read connection below, without detailed rows.
        return ReadCandidate(databasePath, integrity, AggregatorResultMode.Summary, costs, parent);
    }

    private static CandidateInspection ReadCandidate(string databasePath,
        IReadOnlyList<string> integrityResults, AggregatorResultMode mode,
        InspectionCostDiagnostics? costs, string parent)
    {
        using var total = costs?.Start(parent, "total");
        using var connection = costs == null ? OpenReadOnly(databasePath) :
            costs.Measure(parent, "connection_open", () => OpenReadOnly(databasePath));
        var schema = costs == null ? RequireValidatedMetadata(connection, allowLegacyV4: true) :
            costs.Measure(parent, "metadata_validation", () => RequireValidatedMetadata(connection, allowLegacyV4: true));
        string candidateStatus;
        string? baselineLogicalContentSha256;
        long baselineAssetCount;
        long removedBaselineAssetCount;
        using (var timing = costs?.Start(parent, "metadata_read"))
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
            timing?.Complete();
        }

        List<StoredAssetState>? assets = null;
        List<StoredFileAttempt>? attempts = null;
        List<StoredEvidence>? evidence = null;
        List<StoredEdge>? edges = null;
        var compactAssets = new List<DegradationAssetState>();
        var compactAttempts = new List<DegradationAttemptState>();
        if (mode == AggregatorResultMode.Detailed)
        {
            assets = new List<StoredAssetState>();
            using (var timing = costs?.Start(parent, "assets_materialization"))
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
                timing?.Complete();
            }

            attempts = new List<StoredFileAttempt>();
            using (var timing = costs?.Start(parent, "attempts_materialization"))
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
                timing?.Complete();
            }

            evidence = new List<StoredEvidence>();
            using (var timing = costs?.Start(parent, "evidence_materialization"))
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
                timing?.Complete();
            }

            edges = new List<StoredEdge>();
            using (var timing = costs?.Start(parent, "edges_materialization"))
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
                timing?.Complete();
            }

        }
        else
        {
            using (var timing = costs?.Start(parent, "assets_projection"))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT source_path, completeness, freshness FROM assets ORDER BY guid;";
                using var reader = command.ExecuteReader();
                while (reader.Read()) compactAssets.Add(new(reader.GetString(0), reader.GetString(1), reader.GetString(2)));
                timing?.Complete();
            }
            using (var timing = costs?.Start(parent, "attempts_projection"))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = """
                    SELECT source_path, attempt_class, provider, state, failure_code,
                           failure_message, elapsed_milliseconds, committed_fact_count
                    FROM file_attempts ORDER BY source_guid, source_path, attempt_class, provider;
                    """;
                using var reader = command.ExecuteReader();
                while (reader.Read()) compactAttempts.Add(new(reader.GetString(0), reader.GetString(1),
                    reader.GetString(2), reader.GetString(3), NullableString(reader, 4), NullableString(reader, 5),
                    reader.GetInt64(6), reader.GetInt32(7)));
                timing?.Complete();
            }
        }

        using var coverageTiming = costs?.Start(parent, "coverage_checks");
        var completeConflictPaths = schema.CoverageSchema == MetaCoverageSchema
            ? ReadSingleColumn(connection,
                "SELECT source_path FROM conflicted_meta_paths ORDER BY source_path LIMIT 32;")
            : Array.Empty<string>();
        var conflictCount = schema.CoverageSchema == MetaCoverageSchema
            ? checked((int)ScalarLong(connection,
                "SELECT conflicted_meta_skipped_count FROM meta_coverage_summary WHERE singleton = 1;"))
            : 0;
        var conflictPathsTruncated = schema.CoverageSchema == MetaCoverageSchema &&
            ScalarLong(connection,
                "SELECT paths_truncated FROM meta_coverage_summary WHERE singleton = 1;") != 0;
        if (schema.CoverageSchema == MetaCoverageSchema &&
            (ScalarLong(connection, "SELECT count(*) FROM conflicted_meta_paths;") != conflictCount ||
             conflictPathsTruncated != (conflictCount > 32)))
        {
            throw new AggregatorContractException(
                "meta_coverage_state_invalid",
                "The complete conflicted-meta state does not match its bounded summary.");
        }
        var conflictPaths = completeConflictPaths.Take(32).ToArray();
        var completeOverflowPaths = schema.CoverageSchema == MetaCoverageSchema
            ? ReadSingleColumn(connection, "SELECT source_path FROM meta_projection_overflow_paths ORDER BY source_path LIMIT 32;")
            : Array.Empty<string>();
        var overflowCount = schema.CoverageSchema == MetaCoverageSchema
            ? checked((int)ScalarLong(connection, "SELECT skipped_count FROM meta_projection_overflow_summary WHERE singleton = 1;"))
            : 0;
        var overflowTruncated = schema.CoverageSchema == MetaCoverageSchema &&
            ScalarLong(connection, "SELECT paths_truncated FROM meta_projection_overflow_summary WHERE singleton = 1;") != 0;
        if (schema.CoverageSchema == MetaCoverageSchema &&
            (ScalarLong(connection, "SELECT count(*) FROM meta_projection_overflow_paths;") != overflowCount ||
             overflowTruncated != (overflowCount > 32)))
            throw new AggregatorContractException("meta_coverage_state_invalid",
                "Projection exclusion state does not match its bounded summary.");
        coverageTiming?.Complete();
        coverageTiming?.Dispose();
        using var countersTiming = costs?.Start(parent, "counters");
        var summary = new CandidateSummary(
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
            LogicalHash(),
            new FileInfo(databasePath).Length,
            FileSize(databasePath + "-wal"),
            FileSize(databasePath + "-journal"),
            Array.AsReadOnly(integrityResults.ToArray()))
        {
            CoverageSchema = schema.CoverageSchema,
            ConflictedMetaSkippedCount = conflictCount,
            ConflictedMetaPaths = Array.AsReadOnly(conflictPaths),
            ConflictedMetaPathsTruncated = conflictPathsTruncated,
            MetaProjectionOverflowSkippedCount = overflowCount,
            MetaProjectionOverflowPaths = Array.AsReadOnly(completeOverflowPaths.Take(32).ToArray()),
            MetaProjectionOverflowPathsTruncated = overflowTruncated
        };
        var snapshot = mode == AggregatorResultMode.Detailed
            ? new CandidateInspection(summary, summary.WithDetail(assets!, attempts!, evidence!, edges!), null)
            : new CandidateInspection(summary, null, DegradationView.Create(
                summary.CandidateStatus, summary.ProvisionalFactCount, summary.AssetCount, summary.AttemptCount,
                summary.CompletedAttemptCount, summary.FailedAttemptCount, summary.CancelledAttemptCount,
                compactAssets, compactAttempts));
        total?.Complete();
        return snapshot;

        string LogicalHash()
        {
            countersTiming?.Complete();
            countersTiming?.Dispose();
            return costs == null ? ComputeLogicalContentSha256(connection) :
                costs.Measure(parent, "logical_hash", () => ComputeLogicalContentSha256(connection, costs, parent + ".logical_hash"));
        }
    }

    private void InsertProvisional(
        SqliteTransaction transaction,
        ProviderFileStarted started,
        int batchSequence,
        int factOrdinal,
        ReferenceFactInput fact)
    {
#if RESDB_PROVIDER_VALIDATION_HARNESS
        if (CandidateWriteCostHarnessControl.OriginalInsert.Value is { } original)
        {
            original(connection, transaction, started, batchSequence, factOrdinal, fact);
            return;
        }
#endif
        var document = fact.Evidence.SourceDocument;
        var meta = fact.Evidence.MetaFirst;
        var command = provisionalInsertCommand;
        command.Transaction = transaction;
        SetParameter(command, "$attempt", started.AttemptId);
        SetParameter(command, "$batch", batchSequence);
        SetParameter(command, "$ordinal", factOrdinal);
        SetParameter(command, "$source", fact.SourceGuid);
        SetParameter(command, "$target", fact.TargetGuid);
        SetParameter(command, "$relation", EnumText(fact.Relation));
        SetParameter(command, "$state", EnumText(fact.TargetState));
        SetParameter(command, "$path", fact.Evidence.SourcePath);
        SetParameter(command, "$provider", fact.Evidence.Provider);
        SetNullableParameter(command, "$document_index", document?.DocumentIndex);
        SetNullableParameter(command, "$document_class", document?.ClassId);
        SetNullableParameter(command, "$document_anchor", document?.Anchor);
        SetNullableParameter(command, "$document_stripped", document == null ? null : document.Stripped ? 1 : 0);
        SetParameter(command, "$field", fact.Evidence.FieldPath);
        SetParameter(command, "$line", fact.Evidence.SourceLine);
        SetParameter(command, "$column", fact.Evidence.SourceColumn);
        SetNullableParameter(command, "$file_id", fact.Evidence.TargetFileId);
        SetNullableParameter(command, "$serialized_type", fact.Evidence.SerializedType);
        SetNullableParameter(command, "$meta_type", meta?.Type);
        SetNullableParameter(command, "$meta_assembly", meta?.Assembly);
        SetNullableParameter(command, "$meta_name", meta?.Name);
        try
        {
            ExecuteConstrained(command, "insert provisional reference fact");
        }
        finally
        {
            command.Transaction = null;
        }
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
        if (rollbackFailed)
            throw new InvalidOperationException("A failed rollback invalidated this candidate.");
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
        if (applicationId != ApplicationId
#if RESDB_PROVIDER_VALIDATION_HARNESS
            && !IsInplaceDatabase(connection, applicationId)
#endif
            )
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
        var metaCoverage = schemaVersion == MetaCoverageSchemaVersion &&
            string.Equals(schemaIdentity, MetaCoverageSchemaIdentity, StringComparison.Ordinal) &&
            coverageSchema == MetaCoverageSchema;
        var legacy = allowLegacyV4 && schemaVersion == LegacySchemaVersion &&
            string.Equals(schemaIdentity, LegacySchemaIdentity, StringComparison.Ordinal) &&
            coverageSchema == CoverageSchema;
        if (!current && !scoped && !metaCoverage && !legacy)
        {
            throw new InvalidDataException("SQLite staging schema identity is unsupported.");
        }

        if ((scoped || metaCoverage) && candidateStatus == "valid_complete" &&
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

        if ((current || scoped || metaCoverage) && ScalarLong(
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

        if (metaCoverage)
        {
            var count = ScalarLong(connection,
                "SELECT conflicted_meta_skipped_count FROM meta_coverage_summary WHERE singleton = 1;");
            var truncated = ScalarLong(connection,
                "SELECT paths_truncated FROM meta_coverage_summary WHERE singleton = 1;") != 0;
            var paths = ScalarLong(connection, "SELECT count(*) FROM conflicted_meta_paths;");
            var overflowCount = ScalarLong(connection, "SELECT skipped_count FROM meta_projection_overflow_summary WHERE singleton = 1;");
            var overflowTruncated = ScalarLong(connection, "SELECT paths_truncated FROM meta_projection_overflow_summary WHERE singleton = 1;") != 0;
            var overflowPaths = ScalarLong(connection, "SELECT count(*) FROM meta_projection_overflow_paths;");
            if (overflowCount != overflowPaths || overflowTruncated != (overflowPaths > 32))
                throw new InvalidDataException("SQLite projection coverage evidence is invalid.");
            if (count != paths || truncated != (paths > 32))
            {
                throw new InvalidDataException("SQLite meta coverage evidence is invalid.");
            }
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

    private static string ComputeLogicalContentSha256(SqliteConnection connection,
        InspectionCostDiagnostics? costs = null, string parent = "logical_hash")
    {
        var schema = costs == null ? RequireValidatedMetadata(connection, allowLegacyV4: true) :
            costs.Measure(parent, "metadata_validation", () => RequireValidatedMetadata(connection, allowLegacyV4: true));
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var table = "staging_metadata";
        AppendValue(hash, "staging_metadata");
        if (schema.CoverageSchema is ScopedCoverageSchema or MetaCoverageSchema)
        {
            AppendValue(hash, schema.CoverageSchema);
        }
        if (schema.CoverageSchema == MetaCoverageSchema)
        {
            table = "meta_coverage_summary";
            AppendValue(hash, "meta_coverage_summary");
            TimedAppendQuery(hash: hash, connection: connection, sql: """
                SELECT conflicted_meta_skipped_count, paths_truncated
                FROM meta_coverage_summary WHERE singleton = 1;
                """);
            table = "conflicted_meta_paths";
            AppendValue(hash, "conflicted_meta_paths");
            TimedAppendQuery(hash: hash, connection: connection, sql: """
                SELECT source_path, reason FROM conflicted_meta_paths ORDER BY source_path;
                """);
            table = "meta_projection_overflow_summary";
            AppendValue(hash, "meta_projection_overflow_summary");
            TimedAppendQuery(hash: hash, connection: connection, sql: """
                SELECT skipped_count, paths_truncated FROM meta_projection_overflow_summary WHERE singleton = 1;
                """);
            table = "meta_projection_overflow_paths";
            AppendValue(hash, "meta_projection_overflow_paths");
            TimedAppendQuery(hash: hash, connection: connection, sql: """
                SELECT source_path, reason FROM meta_projection_overflow_paths ORDER BY source_path;
                """);
        }
        table = "staging_metadata";
        TimedAppendQuery(
            connection,
            hash,
            """
            SELECT candidate_status, coalesce(baseline_logical_sha256, ''),
                   baseline_asset_count, removed_baseline_asset_count
            FROM staging_metadata WHERE singleton = 1;
            """);
        table = "assets";
        AppendValue(hash, "assets");
        TimedAppendQuery(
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
        table = "target_catalog";
        AppendValue(hash, "target_catalog");
        TimedAppendQuery(
            connection,
            hash,
            """
            SELECT guid, target_state
            FROM target_catalog ORDER BY guid;
            """);
        table = "file_attempts";
        AppendValue(hash, "file_attempts");
        TimedAppendQuery(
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
        table = "reference_evidence";
        AppendValue(hash, "reference_evidence");
        TimedAppendQuery(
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
        table = "reference_edges";
        AppendValue(hash, "reference_edges");
        TimedAppendQuery(
            connection,
            hash,
            """
            SELECT source_guid, target_guid, relation
            FROM reference_edges ORDER BY source_guid, target_guid, relation;
            """);
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();

        void TimedAppendQuery(SqliteConnection connection, IncrementalHash hash, string sql)
        {
            if (costs == null) AppendQuery(connection, hash, sql);
            else costs.Measure(parent, table + "_query", () => AppendQuery(connection, hash, sql));
        }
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

    private static void SetParameter(SqliteCommand command, string name, object value)
    {
        command.Parameters[name].Value = value;
    }

    private static void SetNullableParameter(SqliteCommand command, string name, object? value)
    {
        command.Parameters[name].Value = value ?? DBNull.Value;
    }

    private string ScalarText(string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToString(command.ExecuteScalar(), CultureInfo.InvariantCulture) ??
            string.Empty;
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
