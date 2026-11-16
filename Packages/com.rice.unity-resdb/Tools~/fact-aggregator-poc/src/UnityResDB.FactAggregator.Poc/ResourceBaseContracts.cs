#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace Rice.UnityResDB.FactAggregator;

internal static class ResourceBaseSchema
{
    public const int UserVersion = 18602;
    public const string StagingSchema = "task186-resource-base-dev-v2";
    public const string CoverageSchema = "task186-resource-scope-dev-v2";
    public const string PayloadSchema = "task186-base-payload-dev-v2";
    public const string ActiveSchema = "task186-active-generation-dev-v2";
    public const string ManifestSchema = "task186-generation-manifest-dev-v2";
    public const string QuerySchema = "task186-base-query-dev-v2";
    public const string ScopeKind = "isolated_validation";
}

// Development snapshot binding; deliberately absent from production builds.
internal sealed record ResourceBaseRunIdentity(string ProjectId, string InstanceId, string ConfigHash, string BuildEpoch)
{
    public static ResourceBaseRunIdentity Generated { get; } = new(
        "task186-generated-project", "task186-generated-instance",
        "0000000000000000000000000000000000000000000000000000000000000000", "task186-build-epoch");

    public ResourceBaseRunIdentity Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ProjectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(InstanceId);
        AggregatorValue.RequireSha256(ConfigHash, nameof(ConfigHash));
        ArgumentException.ThrowIfNullOrWhiteSpace(BuildEpoch);
        return this;
    }
}

internal sealed record ResourceBaseIdentity(
    string ResourceGuid,
    string LogicalPath,
    string SourceHash,
    string BuildEpoch,
    string StrategyVersion,
    string BaseSchemaVersion,
    string EnrichmentSchemaVersion)
{
    public ResourceBaseIdentity Validate()
    {
        AggregatorValue.RequireGuid(ResourceGuid, nameof(ResourceGuid));
        AggregatorValue.RequireLogicalPath(LogicalPath, nameof(LogicalPath));
        AggregatorValue.RequireSha256(SourceHash, nameof(SourceHash));
        ArgumentException.ThrowIfNullOrWhiteSpace(BuildEpoch);
        ArgumentException.ThrowIfNullOrWhiteSpace(StrategyVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(BaseSchemaVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(EnrichmentSchemaVersion);
        return this;
    }
}

internal sealed record ResourceBaseExpected(ResourceBaseIdentity Identity);

internal sealed record ResourceBaseFact(
    string ResourceGuid,
    int Ordinal,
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

internal sealed record ResourceBaseDiagnostic(
    string ResourceGuid,
    int Ordinal,
    string Code,
    string Relation,
    string SourcePath,
    int DocumentIndex,
    long DocumentClassId,
    long DocumentAnchor,
    bool DocumentStripped,
    string FieldPath,
    long? Line,
    long? Column,
    string? RawGuid,
    string? RawFileId,
    string? RawSerializedType);

internal sealed record ResourceBaseDeferredField(string ResourceGuid, int Ordinal, string FieldPath);

internal sealed record ResourceBaseResult(
    ResourceBaseIdentity Identity,
    string Status,
    string Reason,
    bool CanCommit,
    bool EnrichmentJobCreated,
    int FactCount,
    int DiagnosticCount,
    int DeferredCount,
    ResourceBaseIdentity? DescriptorIdentity,
    string? AttemptId,
    string? AttemptState);

internal sealed record ResourceBaseSnapshot(
    int SchemaVersion,
    string ProjectId,
    string InstanceId,
    string ConfigHash,
    string BuildEpoch,
    string WatermarkState,
    string ScopeKind,
    string CandidateStatus,
    string LogicalContentSha256,
    IReadOnlyList<ResourceBaseExpected> Expected,
    IReadOnlyList<ResourceBaseResult> Results,
    IReadOnlyList<ResourceBaseFact> Facts,
    IReadOnlyList<ResourceBaseDiagnostic> Diagnostics,
    IReadOnlyList<ResourceBaseDeferredField> DeferredFields);

internal sealed class ResourceBaseSnapshotStore : IDisposable
{
    private readonly string path;
    private readonly SqliteConnection connection;
    private readonly bool ownsConnection;
    private readonly Func<SqliteTransaction?>? transactionAccessor = null;
    private bool completed;

    private ResourceBaseSnapshotStore(string existingPath)
    {
        path = Path.GetFullPath(existingPath);
        connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        connection.Open();
        ownsConnection = true;
    }

    private ResourceBaseSnapshotStore(string existingPath, bool writable)
    {
        path = Path.GetFullPath(existingPath);
        connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = writable ? SqliteOpenMode.ReadWrite : SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ToString());
        connection.Open();
        ownsConnection = true;
    }

    private ResourceBaseSnapshotStore(SqliteConnection sharedConnection, string existingPath, Func<SqliteTransaction?> transactionAccessor)
    {
        connection = sharedConnection ?? throw new ArgumentNullException(nameof(sharedConnection));
        if (connection.State != System.Data.ConnectionState.Open) throw new InvalidOperationException("resource_base_shared_connection_closed");
        path = Path.GetFullPath(existingPath);
        this.transactionAccessor = transactionAccessor ?? throw new ArgumentNullException(nameof(transactionAccessor));
        ownsConnection = false;
    }

    internal static ResourceBaseSnapshotStore OpenReadOnly(string existingPath) => new(existingPath);

    internal static ResourceBaseSnapshotStore Attach(string existingPath, string projectId, string instanceId, string configHash, string buildEpoch)
    {
        // Attach is called by the single writer before any Base messages are
        // dispatched. It must be writable while creating the development
        // tables; read-only mode is reserved for published query sessions.
        var store = new ResourceBaseSnapshotStore(existingPath, writable: true);
        store.InitializeAttached(projectId, instanceId, configHash, buildEpoch);
        return store;
    }

    internal static ResourceBaseSnapshotStore Attach(SqliteConnection sharedConnection, string existingPath, string projectId, string instanceId, string configHash, string buildEpoch, Func<SqliteTransaction?> transactionAccessor)
    {
        var store = new ResourceBaseSnapshotStore(sharedConnection, existingPath, transactionAccessor);
        store.InitializeAttached(projectId, instanceId, configHash, buildEpoch);
        return store;
    }

    public ResourceBaseSnapshotStore(string path, string projectId, string instanceId, string configHash, string buildEpoch)
    {
        this.path = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(this.path)!);
        if (File.Exists(this.path)) throw new IOException("resource_base_database_exists");
        AggregatorValue.RequireSha256(configHash, nameof(configHash));
        ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(buildEpoch);
        connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = this.path, Mode = SqliteOpenMode.ReadWriteCreate, Pooling = false }.ToString());
        connection.Open();
        ownsConnection = true;
        SQLitePCL.Batteries_V2.Init();
        Execute($"PRAGMA foreign_keys=ON; PRAGMA journal_mode=DELETE; PRAGMA synchronous=FULL;");
        InitializeTables(projectId, instanceId, configHash, buildEpoch);
    }

    private void InitializeAttached(string projectId, string instanceId, string configHash, string buildEpoch)
    {
        AggregatorValue.RequireSha256(configHash, nameof(configHash));
        InitializeTables(projectId, instanceId, configHash, buildEpoch);
    }

    private void InitializeTables(string projectId, string instanceId, string configHash, string buildEpoch)
    {
        Execute("PRAGMA foreign_keys=ON; PRAGMA synchronous=FULL;");
        Execute("""
            CREATE TABLE resource_base_snapshot(
              singleton INTEGER PRIMARY KEY CHECK(singleton=1), schema_version INTEGER NOT NULL CHECK(schema_version=18602), payload_schema TEXT NOT NULL,
              project_id TEXT NOT NULL, instance_id TEXT NOT NULL, config_hash TEXT NOT NULL,
              build_epoch TEXT NOT NULL, watermark_state TEXT NOT NULL CHECK(watermark_state='not_observed'),
              scope_kind TEXT NOT NULL CHECK(scope_kind='isolated_validation'), candidate_status TEXT NOT NULL,
              logical_content_sha256 TEXT, expected_count INTEGER NOT NULL CHECK(expected_count>=0), rejection_code TEXT);
            CREATE TABLE resource_base_expected(
              resource_guid TEXT PRIMARY KEY, logical_path TEXT NOT NULL UNIQUE, source_hash TEXT NOT NULL,
              build_epoch TEXT NOT NULL, strategy_version TEXT NOT NULL, base_schema_version TEXT NOT NULL,
              enrichment_schema_version TEXT NOT NULL);
            CREATE TABLE resource_base_results(
              resource_guid TEXT PRIMARY KEY REFERENCES resource_base_expected(resource_guid),
              logical_path TEXT NOT NULL, source_hash TEXT NOT NULL, build_epoch TEXT NOT NULL,
              strategy_version TEXT NOT NULL, base_schema_version TEXT NOT NULL, enrichment_schema_version TEXT NOT NULL,
              status TEXT NOT NULL,
              reason TEXT NOT NULL, can_commit INTEGER NOT NULL CHECK(can_commit IN(0,1)),
              enrichment_job_created INTEGER NOT NULL CHECK(enrichment_job_created IN(0,1)), fact_count INTEGER NOT NULL,
              diagnostic_count INTEGER NOT NULL, deferred_count INTEGER NOT NULL,
              descriptor_resource_guid TEXT, descriptor_logical_path TEXT, descriptor_source_hash TEXT, descriptor_build_epoch TEXT,
              descriptor_strategy_version TEXT, descriptor_base_schema_version TEXT, descriptor_enrichment_schema_version TEXT,
              attempt_id TEXT, attempt_state TEXT,
              CHECK((descriptor_resource_guid IS NULL AND descriptor_logical_path IS NULL AND descriptor_source_hash IS NULL AND
                     descriptor_build_epoch IS NULL AND descriptor_strategy_version IS NULL AND descriptor_base_schema_version IS NULL AND descriptor_enrichment_schema_version IS NULL)
                 OR (descriptor_resource_guid IS NOT NULL AND descriptor_logical_path IS NOT NULL AND descriptor_source_hash IS NOT NULL AND
                     descriptor_build_epoch IS NOT NULL AND descriptor_strategy_version IS NOT NULL AND descriptor_base_schema_version IS NOT NULL AND descriptor_enrichment_schema_version IS NOT NULL)));
            CREATE TABLE resource_base_facts(
              resource_guid TEXT NOT NULL REFERENCES resource_base_expected(resource_guid), ordinal INTEGER NOT NULL,
              target_guid TEXT NOT NULL, relation TEXT NOT NULL, target_state TEXT NOT NULL, source_path TEXT NOT NULL,
              provider TEXT NOT NULL, document_index INTEGER, document_class_id INTEGER, document_anchor INTEGER,
              document_stripped INTEGER, field_path TEXT NOT NULL, source_line INTEGER NOT NULL, source_column INTEGER NOT NULL,
              target_file_id INTEGER, serialized_type INTEGER, meta_first_type TEXT, meta_first_assembly TEXT, meta_first_name TEXT,
              PRIMARY KEY(resource_guid,ordinal));
            CREATE TABLE resource_base_diagnostics(
              resource_guid TEXT NOT NULL REFERENCES resource_base_expected(resource_guid), ordinal INTEGER NOT NULL,
              code TEXT NOT NULL, relation TEXT NOT NULL, source_path TEXT NOT NULL,
              document_index INTEGER NOT NULL CHECK(document_index>=0), document_class_id INTEGER NOT NULL,
              document_anchor INTEGER NOT NULL, document_stripped INTEGER NOT NULL CHECK(document_stripped IN(0,1)),
              field_path TEXT NOT NULL, line INTEGER, column INTEGER, raw_guid TEXT, raw_file_id TEXT, raw_serialized_type TEXT,
              PRIMARY KEY(resource_guid,ordinal));
            CREATE TABLE resource_base_deferred_fields(
              resource_guid TEXT NOT NULL REFERENCES resource_base_expected(resource_guid), ordinal INTEGER NOT NULL,
              field_path TEXT NOT NULL, PRIMARY KEY(resource_guid,ordinal), UNIQUE(resource_guid,field_path));
            CREATE TABLE resource_base_attempt_proofs(
              attempt_id TEXT PRIMARY KEY, batch_count INTEGER NOT NULL, fact_count INTEGER NOT NULL,
              fact_sha256 TEXT NOT NULL);
            INSERT INTO resource_base_snapshot(singleton,schema_version,payload_schema,project_id,instance_id,config_hash,build_epoch,watermark_state,scope_kind,candidate_status,logical_content_sha256,expected_count)
              VALUES(1,18602,'task186-base-payload-dev-v2',$project,$instance,$config,$epoch,'not_observed','isolated_validation','building',NULL,0);
            """, new Dictionary<string, object?> { ["$project"] = projectId, ["$instance"] = instanceId, ["$config"] = configHash, ["$epoch"] = buildEpoch });
    }

    public string DatabasePath => path;
    internal SqliteConnection DatabaseConnection => connection;
    public void AddExpected(ResourceBaseExpected value)
    {
        EnsureOpen(); var i = value.Identity.Validate();
        Execute("INSERT INTO resource_base_expected VALUES($g,$p,$s,$e,$v,$b,$n); UPDATE resource_base_snapshot SET expected_count=expected_count+1 WHERE singleton=1;", new() { ["$g"] = i.ResourceGuid, ["$p"] = i.LogicalPath, ["$s"] = i.SourceHash, ["$e"] = i.BuildEpoch, ["$v"] = i.StrategyVersion, ["$b"] = i.BaseSchemaVersion, ["$n"] = i.EnrichmentSchemaVersion });
    }
    public void AddResult(ResourceBaseResult value)
    {
        EnsureOpen(); var i = value.Identity.Validate();
        if (value.Status is not ("Complete" or "Incomplete" or "Invalid" or "Unsupported") || value.FactCount < 0 || value.DiagnosticCount < 0 || value.DeferredCount < 0) throw new InvalidDataException("resource_base_result_invalid");
        if (!ReadExpected().Any(expected => expected.Identity == i))
        {
            // A rejected input invalidates this candidate even if the caller
            // catches the exception and supplies another result afterwards.
            RejectCandidate("resource_base_result_identity_mismatch");
        }
        if (value.DescriptorIdentity is { } descriptor && descriptor != i)
            RejectCandidate("resource_base_descriptor_identity_mismatch");
        if (value.DescriptorIdentity is null && value.DeferredCount != 0)
            RejectCandidate("resource_base_descriptor_missing");
        if (ReadResults().Any(result => result.Identity.ResourceGuid == i.ResourceGuid))
            RejectCandidate("resource_base_duplicate_result");
        Execute("""
            INSERT INTO resource_base_results(
              resource_guid,logical_path,source_hash,build_epoch,strategy_version,base_schema_version,enrichment_schema_version,
              status,reason,can_commit,enrichment_job_created,fact_count,diagnostic_count,deferred_count,
              descriptor_resource_guid,descriptor_logical_path,descriptor_source_hash,descriptor_build_epoch,
              descriptor_strategy_version,descriptor_base_schema_version,descriptor_enrichment_schema_version,attempt_id,attempt_state)
            VALUES($g,$p,$h,$e,$v,$b,$n,$s,$r,$c,$j,$f,$d,$q,$dg,$dp,$dh,$de,$dv,$db,$dn,$a,$t);
            """, new() { ["$g"] = i.ResourceGuid, ["$p"] = i.LogicalPath, ["$h"] = i.SourceHash, ["$e"] = i.BuildEpoch,
                ["$v"] = i.StrategyVersion, ["$b"] = i.BaseSchemaVersion, ["$n"] = i.EnrichmentSchemaVersion,
                ["$s"] = value.Status, ["$r"] = value.Reason, ["$c"] = value.CanCommit ? 1 : 0, ["$j"] = value.EnrichmentJobCreated ? 1 : 0,
                ["$f"] = value.FactCount, ["$d"] = value.DiagnosticCount, ["$q"] = value.DeferredCount,
                ["$dg"] = value.DescriptorIdentity?.ResourceGuid, ["$dp"] = value.DescriptorIdentity?.LogicalPath,
                ["$dh"] = value.DescriptorIdentity?.SourceHash, ["$de"] = value.DescriptorIdentity?.BuildEpoch,
                ["$dv"] = value.DescriptorIdentity?.StrategyVersion, ["$db"] = value.DescriptorIdentity?.BaseSchemaVersion,
                ["$dn"] = value.DescriptorIdentity?.EnrichmentSchemaVersion, ["$a"] = value.AttemptId, ["$t"] = value.AttemptState });
    }
    public void AddFact(ResourceBaseFact value) { EnsureOpen(); if (value.Ordinal < 0) throw new InvalidDataException("resource_base_fact_ordinal"); Execute("INSERT INTO resource_base_facts VALUES($g,$o,$t,$r,$s,$p,$v,$i,$c,$a,$z,$f,$l,$q,$u,$y,$m,$n,$x);", FactParams(value)); }
    public void AddDiagnostic(ResourceBaseDiagnostic value)
    {
        EnsureOpen();
        if (value.Ordinal < 0) throw new InvalidDataException("resource_base_diagnostic_ordinal");
        Execute("""
            INSERT INTO resource_base_diagnostics(
              resource_guid,ordinal,code,relation,source_path,document_index,document_class_id,document_anchor,
              document_stripped,field_path,line,column,raw_guid,raw_file_id,raw_serialized_type)
            VALUES($g,$o,$c,$r,$p,$i,$a,$b,$z,$f,$l,$q,$u,$v,$s);
            """, new() { ["$g"] = value.ResourceGuid, ["$o"] = value.Ordinal, ["$c"] = value.Code,
                ["$r"] = value.Relation, ["$p"] = value.SourcePath, ["$i"] = value.DocumentIndex,
                ["$a"] = value.DocumentClassId, ["$b"] = value.DocumentAnchor, ["$z"] = value.DocumentStripped ? 1 : 0,
                ["$f"] = value.FieldPath, ["$l"] = value.Line, ["$q"] = value.Column,
                ["$u"] = value.RawGuid, ["$v"] = value.RawFileId, ["$s"] = value.RawSerializedType });
    }
    public void AddDeferredField(ResourceBaseDeferredField value) { EnsureOpen(); if (value.Ordinal < 0 || string.IsNullOrWhiteSpace(value.FieldPath)) throw new InvalidDataException("resource_base_deferred_invalid"); if (value.FieldPath == "resource-specific detailed semantics") RejectCandidate("resource_base_deferred_placeholder"); Execute("INSERT INTO resource_base_deferred_fields VALUES($g,$o,$f);", new() { ["$g"] = value.ResourceGuid, ["$o"] = value.Ordinal, ["$f"] = value.FieldPath }); }
    public ResourceBaseSnapshot Complete(string expectedProjectId, string expectedInstanceId, string expectedConfigHash)
    {
        EnsureOpen(); if (completed) throw new InvalidOperationException("resource_base_already_completed");
        if (ReadText("candidate_status") == "invalid") throw new InvalidDataException(ReadText("rejection_code"));
        var expected = ReadExpected(); var results = ReadResults();
        if (expected.Count == 0 || expected.Count != results.Count || expected.Count != Count("resource_base_results") || results.Any(r => !r.CanCommit || r.Status != "Complete")) throw new InvalidDataException("resource_base_not_valid_complete");
        try { ValidateDescriptors(results, ReadDeferred()); ValidateLifecycle(results, ReadFacts(), ReadDiagnostics()); }
        catch (InvalidDataException exception) { RejectCandidate(exception.Message); }
        if (expected.Any(e => e.Identity.BuildEpoch != ReadText("build_epoch")) ||
            results.Any(r => !expected.Any(e => e.Identity == r.Identity)) ||
            expected.Any(e => !results.Any(r => r.Identity == e.Identity)) ||
            Count("resource_base_facts") != results.Sum(r => r.FactCount) ||
            Count("resource_base_diagnostics") != results.Sum(r => r.DiagnosticCount) ||
            Count("resource_base_deferred_fields") != results.Sum(r => r.DeferredCount) ||
            !Contiguous("resource_base_facts") || !Contiguous("resource_base_diagnostics") || !Contiguous("resource_base_deferred_fields")) throw new InvalidDataException("resource_base_identity_or_ordinal_mismatch");
        // The candidate state is part of the canonical header. Transition it
        // first, then hash the final logical content; hashing the pre-transition
        // "building" header would make every reopened snapshot fail integrity.
        Execute("UPDATE resource_base_snapshot SET candidate_status='valid_complete' WHERE singleton=1;");
        Execute("UPDATE resource_base_snapshot SET logical_content_sha256=$h WHERE singleton=1;", new() { ["$h"] = ComputeHash() }); completed = true;
        return ReadSnapshot(expectedProjectId, expectedInstanceId, expectedConfigHash);
    }
    public ResourceBaseSnapshot ReadSnapshot(string expectedProjectId, string expectedInstanceId, string expectedConfigHash)
    {
        RequireCurrentSchema();
        var row = connection.CreateCommand(); row.CommandText = "SELECT schema_version,project_id,instance_id,config_hash,build_epoch,watermark_state,scope_kind,candidate_status,logical_content_sha256 FROM resource_base_snapshot WHERE singleton=1"; using var rr=row.ExecuteReader(); if(!rr.Read()) throw new InvalidDataException("resource_base_header_missing"); if(rr.GetInt32(0)!=ResourceBaseSchema.UserVersion||rr.GetString(1)!=expectedProjectId||rr.GetString(2)!=expectedInstanceId||rr.GetString(3)!=expectedConfigHash) throw new InvalidDataException("resource_base_project_identity_mismatch");
        var snapshot = new ResourceBaseSnapshot(rr.GetInt32(0),rr.GetString(1),rr.GetString(2),rr.GetString(3),rr.GetString(4),rr.GetString(5),rr.GetString(6),rr.GetString(7),rr.IsDBNull(8)?throw new InvalidDataException("resource_base_hash_missing"):rr.GetString(8),ReadExpected(),ReadResults(),ReadFacts(),ReadDiagnostics(),ReadDeferred());
        if (snapshot.SchemaVersion != ResourceBaseSchema.UserVersion || snapshot.WatermarkState != "not_observed" || snapshot.ScopeKind != ResourceBaseSchema.ScopeKind ||
            snapshot.CandidateStatus != "valid_complete" || snapshot.Expected.Count == 0 ||
            snapshot.Results.Count != snapshot.Expected.Count || snapshot.Results.Any(r => !r.CanCommit || r.Status != "Complete"))
            throw new InvalidDataException("resource_base_snapshot_state_invalid");
        if (!string.Equals(snapshot.LogicalContentSha256, ComputeHash(), StringComparison.Ordinal))
            throw new InvalidDataException("resource_base_logical_hash_invalid");
        if (snapshot.Results.Any(result => !snapshot.Expected.Any(expected => expected.Identity == result.Identity)))
            throw new InvalidDataException("resource_base_result_identity_mismatch");
        ValidateDescriptors(snapshot.Results, snapshot.DeferredFields);
        ValidateLifecycle(snapshot.Results, snapshot.Facts, snapshot.Diagnostics);
        return snapshot;
    }
    internal ResourceBaseSnapshot ReadSnapshot()
    {
        string projectId, instanceId, configHash;
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT project_id,instance_id,config_hash FROM resource_base_snapshot WHERE singleton=1;";
            using var reader = command.ExecuteReader();
            if (!reader.Read()) throw new InvalidDataException("resource_base_header_missing");
            projectId = reader.GetString(0);
            instanceId = reader.GetString(1);
            configHash = reader.GetString(2);
        }
        return ReadSnapshot(projectId, instanceId, configHash);
    }
    private void RequireCurrentSchema()
    {
        using var command = connection.CreateCommand();
        command.Transaction = transactionAccessor?.Invoke();
        command.CommandText = "SELECT schema_version,payload_schema FROM resource_base_snapshot WHERE singleton=1;";
        using var reader = command.ExecuteReader();
        if (!reader.Read()) throw new InvalidDataException("resource_base_header_missing");
        if (reader.GetInt32(0) != ResourceBaseSchema.UserVersion || reader.GetString(1) != ResourceBaseSchema.PayloadSchema)
            throw new InvalidDataException("resource_base_schema_version_unsupported");
    }
    public string ComputeHash()
    {
        RequireCurrentSchema();
        using var h=IncrementalHash.CreateHash(HashAlgorithmName.SHA256); void Q(string sql){using var c=connection.CreateCommand();c.CommandText=sql;using var r=c.ExecuteReader();while(r.Read()){for(int i=0;i<r.FieldCount;i++){var x=r.IsDBNull(i)?"<NULL>":Convert.ToString(r.GetValue(i),System.Globalization.CultureInfo.InvariantCulture)!;var b=Encoding.UTF8.GetBytes(x);h.AppendData(BitConverter.GetBytes(b.Length));h.AppendData(b);}}}
        Q("SELECT schema_version,payload_schema,project_id,instance_id,config_hash,build_epoch,watermark_state,scope_kind,candidate_status,rejection_code FROM resource_base_snapshot"); Q("SELECT * FROM resource_base_expected ORDER BY resource_guid"); Q("SELECT * FROM resource_base_results ORDER BY resource_guid"); Q("SELECT * FROM resource_base_facts ORDER BY resource_guid,ordinal"); Q("SELECT * FROM resource_base_diagnostics ORDER BY resource_guid,ordinal"); Q("SELECT * FROM resource_base_deferred_fields ORDER BY resource_guid,ordinal"); Q("SELECT attempt_id,batch_count,fact_count,fact_sha256 FROM resource_base_attempt_proofs ORDER BY attempt_id"); return Convert.ToHexString(h.GetHashAndReset()).ToLowerInvariant();
    }
    // Called only by the real successful database terminal operation, before
    // its provisional rows are deleted, using that operation's transaction.
    internal void CaptureCompletedAttempt(ProviderFileStarted started, ProviderFileCompleted terminal, SqliteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT source_guid, row_number() OVER(ORDER BY batch_sequence,fact_ordinal)-1,
              target_guid,relation,target_state,source_path,provider,document_index,document_class_id,document_anchor,
              document_stripped,field_path,source_line,source_column,target_file_id,serialized_type,
              meta_first_type,meta_first_assembly,meta_first_name
            FROM provisional_reference_facts WHERE attempt_id=$attempt ORDER BY batch_sequence,fact_ordinal
            """;
        command.Parameters.AddWithValue("$attempt", started.AttemptId);
        string digest;
        var count = 0;
        using (var reader = command.ExecuteReader())
        {
            IEnumerable<ResourceBaseFact> Rows()
            {
                while (reader.Read())
                {
                    count++;
                    var fact = FactAt(reader);
                    // The graph stores enum names in snake_case; Base uses
                    // their contract names. Only this known mapping changes.
                    var relation = Enum.GetValues<ReferenceRelation>().Single(value =>
                        System.Text.Json.JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString()) == fact.Relation);
                    yield return fact with { Relation = relation.ToString() };
                }
            }
            digest = HashFacts(Rows());
        }
        if (count != terminal.FactCount) throw new InvalidDataException("resource_base_attempt_proof_count_mismatch");
        using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText = "INSERT INTO resource_base_attempt_proofs VALUES($attempt,$batches,$facts,$hash)";
        insert.Parameters.AddWithValue("$attempt", started.AttemptId);
        insert.Parameters.AddWithValue("$batches", terminal.BatchCount);
        insert.Parameters.AddWithValue("$facts", count);
        insert.Parameters.AddWithValue("$hash", digest);
        insert.ExecuteNonQuery();
    }

    private void ValidateLifecycle(IReadOnlyList<ResourceBaseResult> results, IReadOnlyList<ResourceBaseFact> facts,
        IReadOnlyList<ResourceBaseDiagnostic> diagnostics)
    {
        using (var tables = connection.CreateCommand())
        {
            tables.Transaction = transactionAccessor?.Invoke();
            tables.CommandText = "SELECT count(*) FROM sqlite_master WHERE type='table' AND name IN ('file_attempts','assets','resource_base_attempt_proofs')";
            if ((long)tables.ExecuteScalar()! != 3) throw new InvalidDataException("resource_base_lifecycle_missing");
        }
        foreach (var result in results)
        {
            if (result.EnrichmentJobCreated) throw new InvalidDataException("resource_base_enrichment_job_forbidden");
            if (result.AttemptState != "completed") throw new InvalidDataException("resource_base_attempt_state_invalid");
            var resourceFacts = facts.Where(fact => fact.ResourceGuid == result.Identity.ResourceGuid).OrderBy(fact => fact.Ordinal).ToArray();
            var resourceDiagnostics = diagnostics.Where(diagnostic => diagnostic.ResourceGuid == result.Identity.ResourceGuid).OrderBy(diagnostic => diagnostic.Ordinal).ToArray();
            if (resourceFacts.Length != result.FactCount) throw new InvalidDataException("resource_base_fact_count_mismatch");
            if (resourceDiagnostics.Length != result.DiagnosticCount) throw new InvalidDataException("resource_base_diagnostic_count_mismatch");
            if (!resourceFacts.Select(fact => fact.Ordinal).SequenceEqual(Enumerable.Range(0, resourceFacts.Length)))
                throw new InvalidDataException("resource_base_fact_ordinal_mismatch");
            if (!resourceDiagnostics.Select(diagnostic => diagnostic.Ordinal).SequenceEqual(Enumerable.Range(0, resourceDiagnostics.Length)) ||
                resourceDiagnostics.Any(diagnostic => diagnostic.SourcePath != result.Identity.LogicalPath))
                throw new InvalidDataException("resource_base_diagnostic_identity_or_ordinal_mismatch");
            using var command = connection.CreateCommand();
            command.Transaction = transactionAccessor?.Invoke();
            command.CommandText = """
                SELECT f.source_guid,f.source_path,f.provider,f.state,f.committed_fact_count,f.diagnostic_count,
                  a.source_sha256,p.fact_count,p.batch_count,p.fact_sha256,f.provisional_batch_count,f.provisional_fact_count
                FROM file_attempts f JOIN assets a ON a.guid=f.source_guid
                LEFT JOIN resource_base_attempt_proofs p ON p.attempt_id=f.attempt_id WHERE f.attempt_id=$attempt
                """;
            command.Parameters.AddWithValue("$attempt", (object?)result.AttemptId ?? DBNull.Value);
            using var reader = command.ExecuteReader();
            if (!reader.Read()) throw new InvalidDataException("resource_base_attempt_missing");
            if (reader.GetString(0) != result.Identity.ResourceGuid || reader.GetString(1) != result.Identity.LogicalPath ||
                reader.IsDBNull(6) || reader.GetString(6) != result.Identity.SourceHash)
                throw new InvalidDataException("resource_base_attempt_identity_mismatch");
            if (reader.GetString(3) != "completed") throw new InvalidDataException("resource_base_attempt_not_completed");
            if (reader.IsDBNull(7)) throw new InvalidDataException("resource_base_attempt_proof_missing");
            if (reader.GetInt64(7) != reader.GetInt64(4) || reader.GetInt64(8) != reader.GetInt64(10) ||
                reader.GetInt64(11) != reader.GetInt64(4) || reader.GetInt64(4) != result.FactCount)
                throw new InvalidDataException("resource_base_attempt_fact_count_mismatch");
            if (reader.GetInt64(5) != result.DiagnosticCount) throw new InvalidDataException("resource_base_attempt_diagnostic_count_mismatch");
            if (resourceFacts.Any(fact => fact.SourcePath != result.Identity.LogicalPath || fact.Provider != reader.GetString(2)) ||
                HashFacts(resourceFacts) != reader.GetString(9))
                throw new InvalidDataException("resource_base_attempt_facts_mismatch");
        }
    }

    private static string HashFacts(IEnumerable<ResourceBaseFact> facts)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Append(object? value)
        {
            // NULL, strings, and integral/boolean values have distinct tags;
            // lengths frame UTF8 strings, including literal "<NULL>".
            var tag = value is null ? (byte)0 : value is string ? (byte)1 : (byte)2;
            hash.AppendData(new[] { tag });
            var text = value is bool flag ? (flag ? "1" : "0") : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "";
            var bytes = Encoding.UTF8.GetBytes(text);
            hash.AppendData(BitConverter.GetBytes(bytes.Length));
            hash.AppendData(bytes);
        }
        Append("task186-original-facts-v1");
        foreach (var fact in facts)
        {
            Append("fact"); Append(fact.ResourceGuid); Append(fact.Ordinal); Append(fact.TargetGuid); Append(fact.Relation);
            Append(fact.TargetState); Append(fact.SourcePath); Append(fact.Provider); Append(fact.DocumentIndex);
            Append(fact.DocumentClassId); Append(fact.DocumentAnchor); Append(fact.DocumentStripped); Append(fact.FieldPath);
            Append(fact.SourceLine); Append(fact.SourceColumn); Append(fact.TargetFileId); Append(fact.SerializedType);
            Append(fact.MetaFirstType); Append(fact.MetaFirstAssembly); Append(fact.MetaFirstName);
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static ResourceBaseFact FactAt(SqliteDataReader row) => new(row.GetString(0), row.GetInt32(1), row.GetString(2),
        row.GetString(3), row.GetString(4), row.GetString(5), row.GetString(6), NInt(row,7), NLong(row,8), NLong(row,9),
        NBool(row,10), row.GetString(11), row.GetInt64(12), row.GetInt64(13), NLong(row,14), NInt(row,15), NStr(row,16), NStr(row,17), NStr(row,18));
    public void Dispose(){if(ownsConnection) connection.Dispose();}
    private void RejectCandidate(string code)
    {
        Execute("UPDATE resource_base_snapshot SET candidate_status='invalid',rejection_code=$code,logical_content_sha256=NULL WHERE singleton=1;", new() { ["$code"] = code });
        throw new InvalidDataException(code);
    }
    private static void ValidateDescriptors(IReadOnlyList<ResourceBaseResult> results, IReadOnlyList<ResourceBaseDeferredField> fields)
    {
        if (fields.Any(field => field.FieldPath == "resource-specific detailed semantics"))
            throw new InvalidDataException("resource_base_deferred_placeholder");
        foreach (var result in results)
        {
            if (result.DescriptorIdentity is { } descriptor && descriptor != result.Identity)
                throw new InvalidDataException("resource_base_descriptor_identity_mismatch");
            var fieldCount = fields.Count(field => field.ResourceGuid == result.Identity.ResourceGuid);
            if (result.DescriptorIdentity is null && (result.DeferredCount != 0 || fieldCount != 0))
                throw new InvalidDataException("resource_base_descriptor_missing");
            if (fieldCount != result.DeferredCount)
                throw new InvalidDataException("resource_base_descriptor_count_mismatch");
        }
    }
    private void EnsureOpen(){if(completed) throw new InvalidOperationException("resource_base_snapshot_immutable");}
    private long Count(string table){using var c=connection.CreateCommand();c.CommandText="SELECT count(*) FROM "+table;return (long)c.ExecuteScalar()!;}
    private bool Contiguous(string table){using var c=connection.CreateCommand();c.CommandText="SELECT resource_guid,ordinal FROM "+table+" ORDER BY resource_guid,ordinal";using var r=c.ExecuteReader();string? guid=null;var expected=0;while(r.Read()){var current=r.GetString(0);var ordinal=r.GetInt32(1);if(!string.Equals(guid,current,StringComparison.Ordinal)){guid=current;expected=0;}if(ordinal!=expected)return false;expected++;}return true;}
    private string ReadText(string column){using var c=connection.CreateCommand();c.CommandText="SELECT "+column+" FROM resource_base_snapshot WHERE singleton=1";return (string)c.ExecuteScalar()!;}
    private void Execute(string sql, Dictionary<string,object?>? p=null){using var c=connection.CreateCommand();c.Transaction=transactionAccessor?.Invoke();c.CommandText=sql;if(p!=null)foreach(var x in p)c.Parameters.AddWithValue(x.Key,x.Value??DBNull.Value);c.ExecuteNonQuery();}
    private static Dictionary<string,object?> FactParams(ResourceBaseFact v)=>new(){["$g"]=v.ResourceGuid,["$o"]=v.Ordinal,["$t"]=v.TargetGuid,["$r"]=v.Relation,["$s"]=v.TargetState,["$p"]=v.SourcePath,["$v"]=v.Provider,["$i"]=v.DocumentIndex,["$c"]=v.DocumentClassId,["$a"]=v.DocumentAnchor,["$z"]=v.DocumentStripped,["$f"]=v.FieldPath,["$l"]=v.SourceLine,["$q"]=v.SourceColumn,["$u"]=v.TargetFileId,["$y"]=v.SerializedType,["$m"]=v.MetaFirstType,["$n"]=v.MetaFirstAssembly,["$x"]=v.MetaFirstName};
    private List<ResourceBaseExpected> ReadExpected(){using var c=connection.CreateCommand();c.Transaction=transactionAccessor?.Invoke();c.CommandText="SELECT resource_guid,logical_path,source_hash,build_epoch,strategy_version,base_schema_version,enrichment_schema_version FROM resource_base_expected ORDER BY resource_guid";using var r=c.ExecuteReader();var a=new List<ResourceBaseExpected>();while(r.Read())a.Add(new(new(r.GetString(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetString(4),r.GetString(5),r.GetString(6))));return a;}
    private List<ResourceBaseResult> ReadResults()
    {
        using var command = connection.CreateCommand();
        command.Transaction = transactionAccessor?.Invoke();
        command.CommandText = """
            SELECT resource_guid,logical_path,source_hash,build_epoch,strategy_version,base_schema_version,enrichment_schema_version,
              status,reason,can_commit,enrichment_job_created,fact_count,diagnostic_count,deferred_count,
              descriptor_resource_guid,descriptor_logical_path,descriptor_source_hash,descriptor_build_epoch,
              descriptor_strategy_version,descriptor_base_schema_version,descriptor_enrichment_schema_version,attempt_id,attempt_state
            FROM resource_base_results ORDER BY resource_guid
            """;
        using var reader = command.ExecuteReader();
        var results = new List<ResourceBaseResult>();
        static ResourceBaseIdentity IdentityAt(SqliteDataReader row, int offset) => new(row.GetString(offset), row.GetString(offset + 1),
            row.GetString(offset + 2), row.GetString(offset + 3), row.GetString(offset + 4), row.GetString(offset + 5), row.GetString(offset + 6));
        while (reader.Read())
            results.Add(new(IdentityAt(reader, 0), reader.GetString(7), reader.GetString(8), reader.GetInt64(9) != 0, reader.GetInt64(10) != 0,
                reader.GetInt32(11), reader.GetInt32(12), reader.GetInt32(13), reader.IsDBNull(14) ? null : IdentityAt(reader, 14), NStr(reader, 21), NStr(reader, 22)));
        return results;
    }
    private List<ResourceBaseFact> ReadFacts(){using var c=connection.CreateCommand();c.CommandText="SELECT resource_guid,ordinal,target_guid,relation,target_state,source_path,provider,document_index,document_class_id,document_anchor,document_stripped,field_path,source_line,source_column,target_file_id,serialized_type,meta_first_type,meta_first_assembly,meta_first_name FROM resource_base_facts ORDER BY resource_guid,ordinal";using var r=c.ExecuteReader();var a=new List<ResourceBaseFact>();while(r.Read())a.Add(new(r.GetString(0),r.GetInt32(1),r.GetString(2),r.GetString(3),r.GetString(4),r.GetString(5),r.GetString(6),NInt(r,7),NLong(r,8),NLong(r,9),NBool(r,10),r.GetString(11),r.GetInt64(12),r.GetInt64(13),NLong(r,14),NInt(r,15),NStr(r,16),NStr(r,17),NStr(r,18)));return a;}
    private List<ResourceBaseDiagnostic> ReadDiagnostics()
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT resource_guid,ordinal,code,relation,source_path,document_index,document_class_id,document_anchor,
              document_stripped,field_path,line,column,raw_guid,raw_file_id,raw_serialized_type
            FROM resource_base_diagnostics ORDER BY resource_guid,ordinal;
            """;
        using var reader = command.ExecuteReader();
        var values = new List<ResourceBaseDiagnostic>();
        while (reader.Read()) values.Add(new(reader.GetString(0), reader.GetInt32(1), reader.GetString(2), reader.GetString(3),
            reader.GetString(4), reader.GetInt32(5), reader.GetInt64(6), reader.GetInt64(7), reader.GetInt64(8) != 0,
            reader.GetString(9), NLong(reader, 10), NLong(reader, 11), NStr(reader, 12), NStr(reader, 13), NStr(reader, 14)));
        return values;
    }
    private List<ResourceBaseDeferredField> ReadDeferred(){using var c=connection.CreateCommand();c.CommandText="SELECT resource_guid,ordinal,field_path FROM resource_base_deferred_fields ORDER BY resource_guid,ordinal";using var r=c.ExecuteReader();var a=new List<ResourceBaseDeferredField>();while(r.Read())a.Add(new(r.GetString(0),r.GetInt32(1),r.GetString(2)));return a;}
    private static string? NStr(SqliteDataReader r,int i)=>r.IsDBNull(i)?null:r.GetString(i);
    private static int? NInt(SqliteDataReader r,int i)=>r.IsDBNull(i)?null:r.GetInt32(i);
    private static long? NLong(SqliteDataReader r,int i)=>r.IsDBNull(i)?null:r.GetInt64(i);
    private static bool? NBool(SqliteDataReader r,int i)=>r.IsDBNull(i)?null:r.GetInt64(i)!=0;
}

internal sealed record ResourceBaseExpectedMessage(ResourceBaseExpected Value) : AggregatorMessage;
internal sealed record ResourceBaseResultMessage(ResourceBaseResult Value) : AggregatorMessage;
internal sealed record ResourceBaseFactMessage(ResourceBaseFact Value) : AggregatorMessage;
internal sealed record ResourceBaseDiagnosticMessage(ResourceBaseDiagnostic Value) : AggregatorMessage;
internal sealed record ResourceBaseDeferredMessage(ResourceBaseDeferredField Value) : AggregatorMessage;
#endif
