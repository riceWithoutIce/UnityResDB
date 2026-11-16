using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Rice.UnityResDB.FactAggregator;

internal sealed record ResourceBaseStorageProfile(
    string Name,
    int SchemaVersion,
    string StagingSchema,
    string CoverageSchema,
    string PayloadSchema,
    string ActiveSchema,
    string ManifestSchema,
    string QuerySchema,
    string ScopeKind)
{
    internal static ResourceBaseStorageProfile Formal { get; } = new(
        "formal", 1, "resdb-resource-base-v1", "resdb-resource-scope-v1",
        "resdb-base-payload-v1", "resdb-base-active-generation-v1",
        "resdb-base-generation-manifest-v1", "resdb-resource-base-query-v1",
        "configured_resource_types");

#if RESDB_PROVIDER_VALIDATION_HARNESS
    internal static ResourceBaseStorageProfile Development { get; } = new(
        "development", 18602, "task186-resource-base-dev-v2", "task186-resource-scope-dev-v2",
        "task186-base-payload-dev-v2", "task186-active-generation-dev-v2",
        "task186-generation-manifest-dev-v2", "task186-base-query-dev-v2",
        "isolated_validation");
#endif

    internal bool IsFormal => Name == Formal.Name;
}

internal sealed record FormalBaseIdentity(
    string ResourceGuid, string LogicalPath, string SourceHash, string BuildEpoch,
    string StrategyVersion, string BaseSchemaVersion, string EnrichmentSchemaVersion,
    string ResourceType)
{
    internal FormalBaseIdentity Validate()
    {
        if (!Guid.TryParseExact(ResourceGuid, "N", out _) || ResourceGuid.Length != 32 ||
            string.IsNullOrWhiteSpace(LogicalPath) || string.IsNullOrWhiteSpace(SourceHash) ||
            string.IsNullOrWhiteSpace(BuildEpoch) || string.IsNullOrWhiteSpace(StrategyVersion) ||
            string.IsNullOrWhiteSpace(BaseSchemaVersion) || string.IsNullOrWhiteSpace(EnrichmentSchemaVersion) ||
            ResourceType is not ("Material" or "Animation"))
            throw new InvalidDataException("formal_base_identity_invalid");
        return this;
    }
}

internal sealed record FormalBaseFact(
    string ResourceGuid, int Ordinal, string TargetGuid, string Relation, string TargetState,
    string SourcePath, string Provider, int? DocumentIndex, long? DocumentClassId,
    long? DocumentAnchor, bool? DocumentStripped, string FieldPath, long SourceLine,
    long SourceColumn, long? TargetFileId, int? SerializedType);

internal sealed record FormalBaseDiagnostic(
    string ResourceGuid, int Ordinal, string Code, string Relation, string SourcePath,
    int DocumentIndex, long DocumentClassId, long DocumentAnchor, bool DocumentStripped,
    string FieldPath, long? Line, long? Column, string? RawGuid, string? RawFileId,
    string? RawSerializedType);

internal sealed record FormalBaseDeferred(string ResourceGuid, int Ordinal, string FieldPath);

internal sealed record FormalBaseResult(FormalBaseIdentity Identity, string Status, bool CanCommit);

internal sealed record FormalBaseCoverage(
    string[] ResourceTypes, string[] Roots, string[] Exclusions,
    string RootsHash, string ExclusionsHash, string ExpectedHash,
    int ExpectedCount, int CompleteCount, int ExcludedOtherTypeCount,
    string WatermarkState)
{
    internal FormalBaseCoverage Validate(ResourceBaseStorageProfile profile)
    {
        if (ResourceTypes.Length != 2 || !ResourceTypes.SequenceEqual(new[] { "Material", "Animation" }) ||
            Roots.Any(root => !IsLogicalRoot(root)) || Exclusions.Any(root => !IsLogicalRoot(root)) ||
            ExpectedCount < 0 || CompleteCount < 0 || CompleteCount > ExpectedCount ||
            ExcludedOtherTypeCount < 0 || WatermarkState != "not_observed" ||
            !IsSha(RootsHash) || !IsSha(ExclusionsHash) || !IsSha(ExpectedHash))
            throw new InvalidDataException("formal_base_coverage_invalid");
        if (profile.IsFormal && CompleteCount != ExpectedCount)
            throw new InvalidDataException("formal_base_coverage_incomplete");
        return this;
    }

    internal static string HashStrings(IEnumerable<string> values, string domain) =>
        HashText(domain + "\n" + string.Join("\n", values));
    internal static bool IsLogicalRoot(string value) => !string.IsNullOrWhiteSpace(value) && value.Replace('\\','/').Trim('/') == value.Replace('\\','/') && !value.StartsWith('/') && !value.Contains("//", StringComparison.Ordinal) && value.Split('/').All(part => part.Length != 0 && part is not "." and not "..");
    internal static string HashText(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    internal static bool IsSha(string value) => value.Length == 64 && value.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');
}

internal sealed record FormalBaseResource(
    ResourceBaseStorageProfile Profile, string Generation, FormalBaseIdentity Identity,
    FormalBaseResult Result, IReadOnlyList<FormalBaseFact> Facts,
    IReadOnlyList<FormalBaseDiagnostic> Diagnostics, IReadOnlyList<FormalBaseDeferred> Deferred);

internal sealed record FormalBaseWriteContext(string ProjectId, string InstanceId, string ConfigHash,
    string BuildEpoch, FormalBaseCoverage Coverage, FormalBaseIdentity[] Expected)
{
    internal FormalBaseWriteContext Freeze()
    {
        FormalBaseValidation.RequireRunIdentity(ProjectId, InstanceId, ConfigHash, BuildEpoch);
        var frozen = this with { Expected = Expected.ToArray(), Coverage = Coverage with {
            ResourceTypes = Coverage.ResourceTypes.ToArray(), Roots = Coverage.Roots.ToArray(), Exclusions = Coverage.Exclusions.ToArray() } };
        frozen.Coverage.Validate(ResourceBaseStorageProfile.Formal);
        var expected = frozen.Expected;
        if (expected.Select(e => e.ResourceGuid).Distinct(StringComparer.Ordinal).Count() != expected.Length ||
            expected.Select(e => e.LogicalPath).Distinct(StringComparer.Ordinal).Count() != expected.Length)
            throw new InvalidDataException("formal_base_expected_duplicate");
        foreach (var value in expected)
        {
            value.Validate();
            if (value.ResourceGuid != value.ResourceGuid.ToLowerInvariant() || !FormalBaseCoverage.IsSha(value.SourceHash) ||
                value.BuildEpoch != BuildEpoch || !FormalBaseCoverage.IsLogicalRoot(value.LogicalPath) ||
                !value.LogicalPath.EndsWith(value.ResourceType == "Material" ? ".mat" : ".anim", StringComparison.Ordinal) ||
                value.StrategyVersion != value.ResourceType.ToLowerInvariant() + "-base-v1" ||
                value.BaseSchemaVersion != "resdb-base-facts-v1" || value.EnrichmentSchemaVersion != "resdb-enrichment-facts-v1" ||
                !frozen.Coverage.Roots.Any(root => value.LogicalPath.StartsWith(root + "/", StringComparison.Ordinal)) ||
                frozen.Coverage.Exclusions.Any(root => value.LogicalPath == root || value.LogicalPath.StartsWith(root + "/", StringComparison.Ordinal)))
                throw new InvalidDataException("formal_base_expected_identity_or_scope");
        }
        if (frozen.Coverage.ExpectedCount != expected.Length || frozen.Coverage.CompleteCount != expected.Length ||
            frozen.Coverage.RootsHash != FormalBaseCoverage.HashStrings(frozen.Coverage.Roots, "formal-roots-v1") ||
            frozen.Coverage.ExclusionsHash != FormalBaseCoverage.HashStrings(frozen.Coverage.Exclusions, "formal-exclusions-v1") ||
            frozen.Coverage.ExpectedHash != FormalBaseCoverage.HashStrings(expected.OrderBy(e => e.ResourceGuid, StringComparer.Ordinal)
                .Select(e => string.Join("|", e.ResourceGuid, e.LogicalPath, e.SourceHash, e.BuildEpoch, e.StrategyVersion,
                    e.BaseSchemaVersion, e.EnrichmentSchemaVersion, e.ResourceType)), "formal-expected-v1"))
            throw new InvalidDataException("formal_base_context_coverage");
        return frozen;
    }
}

internal sealed record FormalBaseResultMessage(FormalBaseResult Value, string AttemptId, int FactCount,
    int DiagnosticCount, int DeferredCount, FormalBaseIdentity? DescriptorIdentity, bool EnrichmentJobCreated = false) : AggregatorMessage;
internal sealed record FormalBaseFactMessage(FormalBaseFact Value) : AggregatorMessage;
internal sealed record FormalBaseDiagnosticMessage(FormalBaseDiagnostic Value) : AggregatorMessage;
internal sealed record FormalBaseDeferredMessage(FormalBaseDeferred Value) : AggregatorMessage;

internal static class FormalBaseValidation
{
    internal static void RequireRunIdentity(string project, string instance, string config, string epoch)
    {
        static bool Uuid(string value) => Guid.TryParseExact(value, "D", out var guid) && guid.Version == 4 && guid.ToString("D") == value;
        if (!Uuid(project) || !Uuid(epoch) || !FormalBaseCoverage.IsSha(instance) || !FormalBaseCoverage.IsSha(config))
            throw new InvalidDataException("formal_base_run_identity");
    }

    internal static string HashFacts(IEnumerable<FormalBaseFact> facts)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Append(object? value)
        {
            hash.AppendData(new[] { value == null ? (byte)0 : value is string ? (byte)1 : (byte)2 });
            var text = value is bool flag ? (flag ? "1" : "0") : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "";
            var bytes = Encoding.UTF8.GetBytes(text); hash.AppendData(BitConverter.GetBytes(bytes.Length)); hash.AppendData(bytes);
        }
        Append("resdb-formal-original-facts-v1");
        foreach (var f in facts)
        {
            Append("fact"); Append(f.ResourceGuid); Append(f.Ordinal); Append(f.TargetGuid); Append(f.Relation); Append(f.TargetState);
            Append(f.SourcePath); Append(f.Provider); Append(f.DocumentIndex); Append(f.DocumentClassId); Append(f.DocumentAnchor);
            Append(f.DocumentStripped); Append(f.FieldPath); Append(f.SourceLine); Append(f.SourceColumn); Append(f.TargetFileId); Append(f.SerializedType);
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    internal static FormalBaseFact FactAt(SqliteDataReader r)
    {
        int? I(int i) => r.IsDBNull(i) ? null : r.GetInt32(i);
        long? L(int i) => r.IsDBNull(i) ? null : r.GetInt64(i);
        return new(r.GetString(0), r.GetInt32(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5), r.GetString(6),
            I(7), L(8), L(9), r.IsDBNull(10) ? null : r.GetInt64(10) != 0, r.GetString(11), r.GetInt64(12), r.GetInt64(13), L(14), I(15));
    }

    internal static void Validate(SqliteConnection connection, SqliteTransaction? transaction, CancellationToken token, bool requireProof)
    {
        SqliteCommand Command(string sql)
        {
            token.ThrowIfCancellationRequested(); var c = connection.CreateCommand(); c.Transaction = transaction; c.CommandText = sql; return c;
        }
        long Scalar(string sql) { using var c = Command(sql); return Convert.ToInt64(c.ExecuteScalar()); }
        if (Scalar("PRAGMA user_version") != 5) throw new InvalidDataException("formal_base_native_version");
        using (var header = Command("SELECT project_id,instance_id,config_hash,build_epoch,schema_version,payload_schema,scope_kind FROM formal_base_snapshot WHERE singleton=1"))
        using (var h = header.ExecuteReader())
        {
            if (!h.Read() || h.GetInt32(4) != 1 || h.GetString(5) != ResourceBaseStorageProfile.Formal.PayloadSchema ||
                h.GetString(6) != ResourceBaseStorageProfile.Formal.ScopeKind) throw new InvalidDataException("formal_base_header_invalid");
            RequireRunIdentity(h.GetString(0), h.GetString(1), h.GetString(2), h.GetString(3));
        }
        if (Scalar("SELECT count(*) FROM formal_base_expected") != Scalar("SELECT count(*) FROM formal_base_results") ||
            Scalar("SELECT count(*) FROM formal_base_results r LEFT JOIN formal_base_expected e USING(resource_guid) WHERE e.resource_guid IS NULL OR r.status<>'Complete' OR r.can_commit<>1") != 0)
            throw new InvalidDataException("formal_base_result_not_valid_complete");
        foreach (var table in new[] { "formal_base_facts", "formal_base_diagnostics", "formal_base_deferred" })
        {
            if (Scalar("SELECT count(*) FROM " + table + " d LEFT JOIN formal_base_expected e USING(resource_guid) WHERE e.resource_guid IS NULL OR d.ordinal<0") != 0 ||
                Scalar("SELECT count(*) FROM (SELECT resource_guid FROM " + table + " GROUP BY resource_guid HAVING min(ordinal)<>0 OR max(ordinal)<>count(*)-1)") != 0)
                throw new InvalidDataException("formal_base_detail_scope_or_ordinal");
        }
        if (Scalar("SELECT count(*) FROM formal_base_deferred GROUP BY resource_guid,field_path HAVING count(*)>1 LIMIT 1") != 0)
            throw new InvalidDataException("formal_base_deferred_duplicate");
        foreach (var table in new[] { "formal_base_facts", "formal_base_diagnostics" })
            if (Scalar("SELECT count(*) FROM " + table + " d JOIN formal_base_expected e USING(resource_guid) WHERE d.source_path<>e.logical_path") != 0)
                throw new InvalidDataException("formal_base_detail_identity");
        if (!requireProof) return;
        if (Scalar("SELECT count(*) FROM sqlite_master WHERE type='table' AND name IN ('assets','file_attempts','staging_metadata')") != 3)
            throw new InvalidDataException("formal_base_writer_proof_required");
        var expected = new List<(string Guid, string Path, string Hash)>();
        using (var c = Command("SELECT resource_guid,logical_path,source_hash FROM formal_base_expected ORDER BY resource_guid"))
        using (var r = c.ExecuteReader()) while (r.Read()) { token.ThrowIfCancellationRequested(); expected.Add((r.GetString(0), r.GetString(1), r.GetString(2))); }
        foreach (var e in expected)
        {
            using var proof = Command("SELECT f.attempt_id,f.source_path,f.provider,f.state,f.committed_fact_count,f.diagnostic_count,a.source_sha256,p.fact_sha256,f.provisional_fact_count FROM file_attempts f JOIN assets a ON a.guid=f.source_guid LEFT JOIN formal_base_attempt_proofs p ON p.attempt_id=f.attempt_id WHERE f.source_guid=$g");
            proof.Parameters.AddWithValue("$g", e.Guid);
            string digest; string provider; long factCount; long diagnosticCount;
            using (var r = proof.ExecuteReader())
            {
                if (!r.Read() || r.GetString(1) != e.Path || r.GetString(3) != "completed" || r.GetString(6) != e.Hash || r.IsDBNull(7))
                    throw new InvalidDataException("formal_base_attempt_missing_or_incomplete");
                provider = r.GetString(2); factCount = r.GetInt64(4); diagnosticCount = r.GetInt64(5); digest = r.GetString(7);
                if (factCount != r.GetInt64(8) || r.Read()) throw new InvalidDataException("formal_base_attempt_not_unique");
            }
            using var facts = Command("SELECT * FROM formal_base_facts WHERE resource_guid=$g ORDER BY ordinal"); facts.Parameters.AddWithValue("$g", e.Guid);
            using (var r = facts.ExecuteReader())
            {
                long count = 0;
                IEnumerable<FormalBaseFact> Rows()
                {
                    while (r.Read()) { token.ThrowIfCancellationRequested(); var f = FactAt(r); count++; if (f.Provider != provider) throw new InvalidDataException("formal_base_fact_provider"); yield return f; }
                }
                if (HashFacts(Rows()) != digest || count != factCount) throw new InvalidDataException("formal_base_attempt_facts_mismatch");
            }
            using var diagnostics = Command("SELECT count(*) FROM formal_base_diagnostics WHERE resource_guid=$g"); diagnostics.Parameters.AddWithValue("$g", e.Guid);
            if (Convert.ToInt64(diagnostics.ExecuteScalar()) != diagnosticCount) throw new InvalidDataException("formal_base_attempt_diagnostic_count");
        }
        if (Scalar("SELECT count(*) FROM formal_base_attempt_proofs") != expected.Count)
            throw new InvalidDataException("formal_base_proof_count");
    }
}

internal sealed class FormalBaseSnapshotStore : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly ResourceBaseStorageProfile profile;
    private bool completed;
    private readonly bool ownsConnection = true;
    private readonly Func<SqliteTransaction?>? transactionAccessor;
    private readonly CancellationToken token;
    private readonly Dictionary<string, FormalBaseResultMessage> completions = new(StringComparer.Ordinal);
    internal string DatabasePath { get; }
    internal ResourceBaseStorageProfile Profile => profile;

    internal FormalBaseSnapshotStore(string path, ResourceBaseStorageProfile profile,
        string projectId, string instanceId, string configHash, string buildEpoch)
    {
        this.profile = profile ?? throw new ArgumentNullException(nameof(profile));
        DatabasePath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
        if (File.Exists(DatabasePath)) throw new IOException("formal_base_database_exists");
        connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = DatabasePath, Mode = SqliteOpenMode.ReadWriteCreate, Pooling = false }.ToString());
        connection.Open();
        Exec("PRAGMA user_version=5; PRAGMA journal_mode=DELETE; PRAGMA synchronous=FULL;");
        Initialize(projectId, instanceId, configHash, buildEpoch);
    }

    private FormalBaseSnapshotStore(SqliteConnection connection, string path, Func<SqliteTransaction?>? transactionAccessor,
        CancellationToken token, bool ownsConnection)
    {
        this.connection = connection; DatabasePath = path; profile = ResourceBaseStorageProfile.Formal;
        this.transactionAccessor = transactionAccessor; this.token = token; this.ownsConnection = ownsConnection;
    }

    internal static FormalBaseSnapshotStore Attach(SqliteConnection connection, string path,
        FormalBaseWriteContext context, Func<SqliteTransaction?> transactionAccessor, CancellationToken token)
    {
        var store = new FormalBaseSnapshotStore(connection, path, transactionAccessor, token, false);
        store.Initialize(context.ProjectId, context.InstanceId, context.ConfigHash, context.BuildEpoch);
        store.SetCoverage(context.Coverage);
        foreach (var expected in context.Expected) store.AddExpected(expected);
        return store;
    }

    internal static FormalBaseSnapshotStore OpenReadOnly(string path, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested(); SqliteRuntime.Initialize();
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        connection.Open();
        return new FormalBaseSnapshotStore(connection, Path.GetFullPath(path), null, token, true) { completed = true };
    }

    private void Initialize(string projectId, string instanceId, string configHash, string buildEpoch)
    {
        Exec("""
            CREATE TABLE formal_base_snapshot(singleton INTEGER PRIMARY KEY CHECK(singleton=1), schema_version INTEGER NOT NULL, payload_schema TEXT NOT NULL, project_id TEXT NOT NULL, instance_id TEXT NOT NULL, config_hash TEXT NOT NULL, build_epoch TEXT NOT NULL, candidate_status TEXT NOT NULL, logical_content_sha256 TEXT, scope_kind TEXT NOT NULL);
            CREATE TABLE formal_base_coverage(singleton INTEGER PRIMARY KEY CHECK(singleton=1), resource_types TEXT NOT NULL, roots TEXT NOT NULL, exclusions TEXT NOT NULL, roots_hash TEXT NOT NULL, exclusions_hash TEXT NOT NULL, expected_hash TEXT NOT NULL, expected_count INTEGER NOT NULL, complete_count INTEGER NOT NULL, excluded_other_type_count INTEGER NOT NULL, watermark_state TEXT NOT NULL);
            CREATE TABLE formal_base_expected(resource_guid TEXT PRIMARY KEY, logical_path TEXT NOT NULL UNIQUE, source_hash TEXT NOT NULL, build_epoch TEXT NOT NULL, strategy_version TEXT NOT NULL, base_schema_version TEXT NOT NULL, enrichment_schema_version TEXT NOT NULL, resource_type TEXT NOT NULL);
            CREATE TABLE formal_base_results(resource_guid TEXT PRIMARY KEY, status TEXT NOT NULL, can_commit INTEGER NOT NULL CHECK(can_commit IN(0,1)));
            CREATE TABLE formal_base_facts(resource_guid TEXT NOT NULL, ordinal INTEGER NOT NULL, target_guid TEXT NOT NULL, relation TEXT NOT NULL, target_state TEXT NOT NULL, source_path TEXT NOT NULL, provider TEXT NOT NULL, document_index INTEGER, document_class_id INTEGER, document_anchor INTEGER, document_stripped INTEGER, field_path TEXT NOT NULL, source_line INTEGER NOT NULL, source_column INTEGER NOT NULL, target_file_id INTEGER, serialized_type INTEGER, PRIMARY KEY(resource_guid,ordinal));
            CREATE TABLE formal_base_diagnostics(resource_guid TEXT NOT NULL, ordinal INTEGER NOT NULL, code TEXT NOT NULL, relation TEXT NOT NULL, source_path TEXT NOT NULL, document_index INTEGER NOT NULL, document_class_id INTEGER NOT NULL, document_anchor INTEGER NOT NULL, document_stripped INTEGER NOT NULL, field_path TEXT NOT NULL, line INTEGER, column INTEGER, raw_guid TEXT, raw_file_id TEXT, raw_serialized_type TEXT, PRIMARY KEY(resource_guid,ordinal));
            CREATE TABLE formal_base_deferred(resource_guid TEXT NOT NULL, ordinal INTEGER NOT NULL, field_path TEXT NOT NULL, PRIMARY KEY(resource_guid,ordinal));
            CREATE TABLE formal_base_attempt_proofs(attempt_id TEXT PRIMARY KEY, fact_sha256 TEXT NOT NULL);
            """);
        Exec("INSERT INTO formal_base_snapshot VALUES(1,$v,$p,$project,$instance,$config,$epoch,'building',NULL,$scope);", new() { ["$v"] = profile.SchemaVersion, ["$p"] = profile.PayloadSchema, ["$project"] = projectId, ["$instance"] = instanceId, ["$config"] = configHash, ["$epoch"] = buildEpoch, ["$scope"] = profile.ScopeKind });
    }

    internal void SetCoverage(FormalBaseCoverage coverage)
    {
        EnsureOpen(); coverage.Validate(profile);
        Exec("INSERT INTO formal_base_coverage VALUES(1,$types,$roots,$exclusions,$rh,$eh,$xh,$expected,$complete,$excluded,$watermark);", new() { ["$types"] = string.Join("|", coverage.ResourceTypes), ["$roots"] = string.Join("|", coverage.Roots), ["$exclusions"] = string.Join("|", coverage.Exclusions), ["$rh"] = coverage.RootsHash, ["$eh"] = coverage.ExclusionsHash, ["$xh"] = coverage.ExpectedHash, ["$expected"] = coverage.ExpectedCount, ["$complete"] = coverage.CompleteCount, ["$excluded"] = coverage.ExcludedOtherTypeCount, ["$watermark"] = coverage.WatermarkState });
    }
    internal void AddCompletion(FormalBaseResultMessage message)
    {
        EnsureOpen();
        var identity = message.Value.Identity;
        var expected = ReadExpected().SingleOrDefault(e => e.ResourceGuid == identity.ResourceGuid);
        if (expected != identity || message.FactCount < 0 || message.DiagnosticCount < 0 || message.DeferredCount < 0 ||
            message.EnrichmentJobCreated || string.IsNullOrWhiteSpace(message.AttemptId) ||
            (message.DeferredCount > 0 ? message.DescriptorIdentity != identity : message.DescriptorIdentity != null))
            throw new InvalidDataException("formal_base_completion_identity_or_descriptor");
        if (!completions.TryAdd(identity.ResourceGuid, message)) throw new InvalidDataException("formal_base_duplicate_completion");
        using var c = Command(); c.CommandText = "SELECT count(*) FROM file_attempts WHERE attempt_id=$a AND source_guid=$g AND state='completed'";
        c.Parameters.AddWithValue("$a", message.AttemptId); c.Parameters.AddWithValue("$g", identity.ResourceGuid);
        if (Convert.ToInt64(c.ExecuteScalar()) != 1) throw new InvalidDataException("formal_base_completion_attempt");
        AddResult(message.Value);
    }

    internal void CaptureCompletedAttempt(ProviderFileStarted started, ProviderFileCompleted terminal, SqliteTransaction transaction)
    {
        using var expected = Command(); expected.Transaction = transaction;
        expected.CommandText = "SELECT count(*) FROM formal_base_expected WHERE resource_guid=$g"; expected.Parameters.AddWithValue("$g", started.SourceGuid);
        if (Convert.ToInt64(expected.ExecuteScalar()) == 0) return;
        using var c = Command(); c.Transaction = transaction;
        c.CommandText = "SELECT source_guid,row_number() OVER(ORDER BY batch_sequence,fact_ordinal)-1,target_guid,relation,target_state,source_path,provider,document_index,document_class_id,document_anchor,document_stripped,field_path,source_line,source_column,target_file_id,serialized_type FROM provisional_reference_facts WHERE attempt_id=$a ORDER BY batch_sequence,fact_ordinal";
        c.Parameters.AddWithValue("$a", started.AttemptId);
        int count = 0; string digest;
        using (var r = c.ExecuteReader())
        {
            IEnumerable<FormalBaseFact> Rows()
            {
                while (r.Read())
                {
                    token.ThrowIfCancellationRequested(); var f = FormalBaseValidation.FactAt(r); count++;
                    var relation = Enum.GetValues<ReferenceRelation>().Single(v => JsonNamingPolicy.SnakeCaseLower.ConvertName(v.ToString()) == f.Relation);
                    yield return f with { Relation = relation.ToString() };
                }
            }
            digest = FormalBaseValidation.HashFacts(Rows());
        }
        if (count != terminal.FactCount) throw new InvalidDataException("formal_base_proof_fact_count");
        using var insert = Command(); insert.Transaction = transaction; insert.CommandText = "INSERT INTO formal_base_attempt_proofs VALUES($a,$h)";
        insert.Parameters.AddWithValue("$a", started.AttemptId); insert.Parameters.AddWithValue("$h", digest); insert.ExecuteNonQuery();
    }

    internal string ValidateForPublication()
    {
        using var c = Command(); c.CommandText = "SELECT count(*) FROM sqlite_master WHERE name='staging_metadata' AND type='table'";
        var writer = Convert.ToInt64(c.ExecuteScalar()) == 1;
#if !RESDB_PROVIDER_VALIDATION_HARNESS
        if (!writer) throw new InvalidDataException("formal_base_writer_proof_required");
#endif
        if (!profile.IsFormal || ReadHeader("candidate_status") != "valid_complete") throw new InvalidDataException("formal_base_candidate_not_complete");
        if (writer)
        {
            FormalBaseValidation.Validate(connection, transactionAccessor?.Invoke(), token, requireProof: true);
            _ = new FormalBaseWriteContext(ReadHeader("project_id"), ReadHeader("instance_id"), ReadHeader("config_hash"), ReadHeader("build_epoch"), ReadCoverage(), ReadExpected()).Freeze();
            var graph = AggregatorDatabase.Inspect(DatabasePath);
            if (graph.CandidateStatus != "valid_complete") throw new InvalidDataException("formal_base_graph_not_complete");
        }
        var hash = ComputeHash();
        if (hash != ReadHeader("logical_content_sha256")) throw new InvalidDataException("formal_base_logical_hash_invalid");
        return hash;
    }

    // Query admission retains formal integrity/proof checks without creating a
    // detailed graph snapshot or a collection of all expected resources.
    internal string ValidateForQuery(Action<string,long> progress)
    {
        using var interrupt=RegisterQueryInterrupt(connection,token);
        long Scalar(string sql){using var c=Command();c.CommandText=sql;var n=Convert.ToInt64(c.ExecuteScalar());progress("validation_sql",n);return n;}
        foreach(var table in new[]{"formal_base_snapshot","formal_base_coverage","formal_base_expected","file_attempts"})
        {
            using var info=Command();info.CommandText="PRAGMA table_info("+table+")";using var columns=info.ExecuteReader();var names=new List<string>();
            while(columns.Read())if(columns.GetString(2).Equals("TEXT",StringComparison.OrdinalIgnoreCase))names.Add(columns.GetString(1));
            foreach(var name in names)if(Scalar("SELECT coalesce(max(length(CAST(\""+name+"\" AS BLOB))),0) FROM "+table)>65536)throw new InvalidDataException("formal_base_control_too_large");
        }
        FormalBaseValidation.Validate(connection,null,token,requireProof:false);
        if(ReadHeader("candidate_status")!="valid_complete"||Scalar("SELECT count(*) FROM staging_metadata WHERE state='validated' AND candidate_status='valid_complete'")!=1)
            throw new InvalidDataException("formal_base_candidate_not_complete");
        if(Scalar("SELECT count(*) FROM pragma_integrity_check WHERE integrity_check<>'ok'")!=0)throw new InvalidDataException("formal_base_integrity");
        var project=ReadHeader("project_id");var instance=ReadHeader("instance_id");var config=ReadHeader("config_hash");var epoch=ReadHeader("build_epoch");
        var coverage=ReadCoverage().Validate(profile);using var expectedHash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        expectedHash.AppendData(Encoding.UTF8.GetBytes("formal-expected-v1\n"));long expectedCount=0;
        using(var expected=Command())
        {
            expected.CommandText="SELECT * FROM formal_base_expected ORDER BY resource_guid";using var r=expected.ExecuteReader();
            while(r.Read())
            {
                progress("validation_expected",expectedCount);
                var identity=new FormalBaseIdentity(r.GetString(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetString(4),r.GetString(5),r.GetString(6),r.GetString(7));
                var line=string.Join("|",identity.ResourceGuid,identity.LogicalPath,identity.SourceHash,identity.BuildEpoch,identity.StrategyVersion,identity.BaseSchemaVersion,identity.EnrichmentSchemaVersion,identity.ResourceType);
                var one=coverage with {ExpectedCount=1,CompleteCount=1,ExpectedHash=FormalBaseCoverage.HashStrings(new[]{line},"formal-expected-v1")};
                _=new FormalBaseWriteContext(project,instance,config,epoch,one,new[]{identity}).Freeze();
                if(expectedCount++>0)expectedHash.AppendData(new byte[]{10});expectedHash.AppendData(Encoding.UTF8.GetBytes(line));
                using var proof=Command();proof.CommandText="SELECT f.attempt_id,f.source_path,f.provider,f.state,f.committed_fact_count,f.diagnostic_count,a.source_sha256,p.fact_sha256,f.provisional_fact_count FROM file_attempts f JOIN assets a ON a.guid=f.source_guid LEFT JOIN formal_base_attempt_proofs p ON p.attempt_id=f.attempt_id WHERE f.source_guid=$g";proof.Parameters.AddWithValue("$g",identity.ResourceGuid);
                string digest,provider;long factCount,diagnosticCount;
                using(var pr=proof.ExecuteReader())
                {
                    if(!pr.Read()||pr.GetString(1)!=identity.LogicalPath||pr.GetString(3)!="completed"||pr.GetString(6)!=identity.SourceHash||pr.IsDBNull(7))throw new InvalidDataException("formal_base_attempt_missing_or_incomplete");
                    digest=pr.GetString(7);provider=pr.GetString(2);factCount=pr.GetInt64(4);diagnosticCount=pr.GetInt64(5);
                    if(pr.GetInt64(8)!=factCount||pr.Read())throw new InvalidDataException("formal_base_attempt_not_unique");
                }
                using var count=Command();count.CommandText="SELECT count(*) FROM formal_base_facts WHERE resource_guid=$g AND provider<>$p";count.Parameters.AddWithValue("$g",identity.ResourceGuid);count.Parameters.AddWithValue("$p",provider);
                if(Convert.ToInt64(count.ExecuteScalar())!=0)throw new InvalidDataException("formal_base_fact_provider");
                var (actual,counted)=StreamFactHash(identity.ResourceGuid,progress);
                if(actual!=digest||counted!=factCount)throw new InvalidDataException("formal_base_attempt_facts_mismatch");
                count.CommandText="SELECT count(*) FROM formal_base_diagnostics WHERE resource_guid=$g";count.Parameters.RemoveAt("$p");
                if(Convert.ToInt64(count.ExecuteScalar())!=diagnosticCount)throw new InvalidDataException("formal_base_attempt_diagnostic_count");
            }
        }
        if(expectedCount!=coverage.ExpectedCount||coverage.ExpectedHash!=Convert.ToHexString(expectedHash.GetHashAndReset()).ToLowerInvariant()||Scalar("SELECT count(*) FROM formal_base_attempt_proofs")!=expectedCount)
            throw new InvalidDataException("formal_base_context_coverage");
        // Freeze also validates the rules for a valid empty coverage.
        if(expectedCount==0)_=new FormalBaseWriteContext(project,instance,config,epoch,coverage,Array.Empty<FormalBaseIdentity>()).Freeze();
        var hash=ComputeStreamingHash(progress);
        if(hash!=ReadHeader("logical_content_sha256"))throw new InvalidDataException("formal_base_logical_hash_invalid");
        return hash;
    }
    internal static CancellationTokenRegistration RegisterQueryInterrupt(SqliteConnection connection,CancellationToken cancellationToken)
    {
        var handle=connection.Handle ?? throw new InvalidOperationException("formal_base_connection_closed");
        return cancellationToken.Register(()=>SQLitePCL.raw.sqlite3_interrupt(handle));
    }

    private static void AppendBlob(IncrementalHash hash,SqliteDataReader reader,int column,byte[] buffer,Action<string,long> progress,bool typed,byte tag)
    {
        if(typed)hash.AppendData(new[]{reader.IsDBNull(column)?(byte)0:tag});
        if(reader.IsDBNull(column))
        {
            var nil=typed?Array.Empty<byte>():Encoding.UTF8.GetBytes("<NULL>");hash.AppendData(BitConverter.GetBytes(nil.Length));hash.AppendData(nil);return;
        }
        var blob=SQLitePCL.raw.sqlite3_column_blob(reader.Handle,column);hash.AppendData(BitConverter.GetBytes(blob.Length));
        for(var offset=0;offset<blob.Length;)
        {
            progress(typed?"proof_chunk":"logical_chunk",offset);var n=Math.Min(buffer.Length,blob.Length-offset);
            blob.Slice(offset,n).CopyTo(buffer);hash.AppendData(buffer,0,n);offset+=n;
        }
    }
    private (string Hash,long Count) StreamFactHash(string guid,Action<string,long> progress)
    {
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);var buffer=new byte[8192];
        void Text(string text){var bytes=Encoding.UTF8.GetBytes(text);hash.AppendData(new byte[]{1});hash.AppendData(BitConverter.GetBytes(bytes.Length));hash.AppendData(bytes);}
        Text("resdb-formal-original-facts-v1");
        var columns=new[]{"resource_guid","ordinal","target_guid","relation","target_state","source_path","provider","document_index","document_class_id","document_anchor","document_stripped","field_path","source_line","source_column","target_file_id","serialized_type"};
        using var c=Command();c.CommandText="SELECT "+string.Join(",",columns.Select(n=>"CAST("+n+" AS BLOB)"))+" FROM formal_base_facts WHERE resource_guid=$g ORDER BY ordinal";c.Parameters.AddWithValue("$g",guid);using var r=c.ExecuteReader();long count=0;
        while(r.Read()){progress("proof_row",count++);Text("fact");for(var i=0;i<columns.Length;i++)AppendBlob(hash,r,i,buffer,progress,true,(byte)(i is 0 or 2 or 3 or 4 or 5 or 6 or 11?1:2));}
        return(Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant(),count);
    }
    private string ComputeStreamingHash(Action<string,long> progress)
    {
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);var buffer=new byte[8192];
        foreach(var (table,order) in new[]{("formal_base_snapshot",""),("formal_base_coverage",""),("formal_base_expected","resource_guid"),("formal_base_results","resource_guid"),("formal_base_facts","resource_guid,ordinal"),("formal_base_diagnostics","resource_guid,ordinal"),("formal_base_deferred","resource_guid,ordinal"),("formal_base_attempt_proofs","attempt_id")})
        {
            var names=new List<string>();
            if(table=="formal_base_snapshot")names.AddRange(new[]{"schema_version","payload_schema","project_id","instance_id","config_hash","build_epoch","candidate_status","scope_kind"});
            else{using var info=Command();info.CommandText="PRAGMA table_info("+table+")";using var columns=info.ExecuteReader();while(columns.Read())names.Add(columns.GetString(1));}
            using var c=Command();c.CommandText="SELECT "+string.Join(",",names.Select(n=>"CAST(\""+n+"\" AS BLOB)"))+" FROM "+table+(order.Length==0?"":" ORDER BY "+order);
            using var r=c.ExecuteReader();while(r.Read()){progress("logical_row",r.FieldCount);for(var i=0;i<r.FieldCount;i++)AppendBlob(hash,r,i,buffer,progress,false,0);}
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }
    internal void AddExpected(FormalBaseIdentity value) { EnsureOpen(); value.Validate(); Exec("INSERT INTO formal_base_expected VALUES($g,$p,$s,$e,$v,$b,$n,$t);", Params(value)); }
    internal void AddResult(FormalBaseResult value) { EnsureOpen(); value.Identity.Validate(); Exec("INSERT INTO formal_base_results VALUES($g,$s,$c);", new() { ["$g"] = value.Identity.ResourceGuid, ["$s"] = value.Status, ["$c"] = value.CanCommit ? 1 : 0 }); }
    internal void AddFact(FormalBaseFact value) { EnsureOpen(); Exec("INSERT INTO formal_base_facts VALUES($g,$o,$t,$r,$s,$p,$v,$i,$c,$a,$z,$f,$l,$q,$u,$y);", new() { ["$g"] = value.ResourceGuid, ["$o"] = value.Ordinal, ["$t"] = value.TargetGuid, ["$r"] = value.Relation, ["$s"] = value.TargetState, ["$p"] = value.SourcePath, ["$v"] = value.Provider, ["$i"] = value.DocumentIndex, ["$c"] = value.DocumentClassId, ["$a"] = value.DocumentAnchor, ["$z"] = value.DocumentStripped, ["$f"] = value.FieldPath, ["$l"] = value.SourceLine, ["$q"] = value.SourceColumn, ["$u"] = value.TargetFileId, ["$y"] = value.SerializedType }); }
    internal void AddDiagnostic(FormalBaseDiagnostic value) { EnsureOpen(); Exec("INSERT INTO formal_base_diagnostics VALUES($g,$o,$c,$r,$p,$i,$a,$b,$z,$f,$l,$q,$u,$v,$s);", new() { ["$g"] = value.ResourceGuid, ["$o"] = value.Ordinal, ["$c"] = value.Code, ["$r"] = value.Relation, ["$p"] = value.SourcePath, ["$i"] = value.DocumentIndex, ["$a"] = value.DocumentClassId, ["$b"] = value.DocumentAnchor, ["$z"] = value.DocumentStripped ? 1 : 0, ["$f"] = value.FieldPath, ["$l"] = value.Line, ["$q"] = value.Column, ["$u"] = value.RawGuid, ["$v"] = value.RawFileId, ["$s"] = value.RawSerializedType }); }
    internal void AddDeferred(FormalBaseDeferred value) { EnsureOpen(); Exec("INSERT INTO formal_base_deferred VALUES($g,$o,$f);", new() { ["$g"] = value.ResourceGuid, ["$o"] = value.Ordinal, ["$f"] = value.FieldPath }); }
    internal void AddAttemptProof(string attemptId, string factHash) { EnsureOpen(); Exec("INSERT INTO formal_base_attempt_proofs VALUES($a,$h);", new() { ["$a"] = attemptId, ["$h"] = factHash }); }

    internal string Complete()
    {
        EnsureOpen();
        if (!ownsConnection)
        {
            FormalBaseValidation.Validate(connection, transactionAccessor?.Invoke(), token, requireProof: true);
            foreach (var resourceExpected in ReadExpected())
            {
                if (!completions.TryGetValue(resourceExpected.ResourceGuid, out var value)) throw new InvalidDataException("formal_base_completion_missing");
                foreach (var pair in new[] { ("formal_base_facts", value.FactCount), ("formal_base_diagnostics", value.DiagnosticCount), ("formal_base_deferred", value.DeferredCount) })
                {
                    using var query = Command(); query.CommandText = "SELECT count(*) FROM " + pair.Item1 + " WHERE resource_guid=$g";
                    query.Parameters.AddWithValue("$g", resourceExpected.ResourceGuid);
                    if (Convert.ToInt64(query.ExecuteScalar()) != pair.Item2) throw new InvalidDataException("formal_base_completion_count_mismatch");
                }
            }
        }
        using var count = Command(); count.CommandText = "SELECT count(*) FROM formal_base_expected"; var expected = Convert.ToInt32(count.ExecuteScalar());
        count.CommandText = "SELECT count(*) FROM formal_base_results"; var results = Convert.ToInt32(count.ExecuteScalar());
        if (expected != results) throw new InvalidDataException("formal_base_result_count_mismatch");
        count.CommandText = "SELECT count(*) FROM formal_base_results WHERE status <> 'Complete' OR can_commit <> 1";
        if (Convert.ToInt32(count.ExecuteScalar()) != 0) throw new InvalidDataException("formal_base_result_not_valid_complete");
        using var coverage = Command(); coverage.CommandText = "SELECT resource_types,roots,exclusions,roots_hash,exclusions_hash,expected_hash,expected_count,complete_count FROM formal_base_coverage WHERE singleton=1"; using var cr = coverage.ExecuteReader(); if (!cr.Read()) throw new InvalidDataException("formal_base_coverage_missing"); if (cr.GetInt32(6) != expected || cr.GetInt32(7) != expected) throw new InvalidDataException("formal_base_coverage_count_mismatch"); if (FormalBaseCoverage.HashStrings(cr.GetString(1).Split('|'), "formal-roots-v1") != cr.GetString(3) || FormalBaseCoverage.HashStrings(cr.GetString(2).Split('|', StringSplitOptions.RemoveEmptyEntries), "formal-exclusions-v1") != cr.GetString(4)) throw new InvalidDataException("formal_base_coverage_rules_hash_invalid"); using var expectedRows = Command(); expectedRows.CommandText = "SELECT resource_guid,logical_path,source_hash,build_epoch,strategy_version,base_schema_version,enrichment_schema_version,resource_type FROM formal_base_expected ORDER BY resource_guid"; using var er = expectedRows.ExecuteReader(); var expectedLines = new List<string>(); while(er.Read()) expectedLines.Add(string.Join("|", Enumerable.Range(0,er.FieldCount).Select(i=>er.GetString(i)))); if (FormalBaseCoverage.HashStrings(expectedLines, "formal-expected-v1") != cr.GetString(5)) throw new InvalidDataException("formal_base_expected_hash_invalid");
        Exec("UPDATE formal_base_snapshot SET candidate_status='valid_complete';");
        var hash = ComputeHash(); Exec("UPDATE formal_base_snapshot SET logical_content_sha256=$h;", new() { ["$h"] = hash }); completed = true; return hash;
    }
    internal string ComputeHash()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Query(string sql) { using var cmd = Command(); cmd.CommandText = sql; using var reader = cmd.ExecuteReader(); while (reader.Read()) for (var i = 0; i < reader.FieldCount; i++) { token.ThrowIfCancellationRequested(); var value = reader.IsDBNull(i) ? "<NULL>" : Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture)!; var bytes = Encoding.UTF8.GetBytes(value); hash.AppendData(BitConverter.GetBytes(bytes.Length)); hash.AppendData(bytes); } }
        // Exclude the stored digest so writing it does not change the logical hash.
        Query("SELECT schema_version,payload_schema,project_id,instance_id,config_hash,build_epoch,candidate_status,scope_kind FROM formal_base_snapshot"); Query("SELECT * FROM formal_base_coverage"); Query("SELECT * FROM formal_base_expected ORDER BY resource_guid"); Query("SELECT * FROM formal_base_results ORDER BY resource_guid"); Query("SELECT * FROM formal_base_facts ORDER BY resource_guid,ordinal"); Query("SELECT * FROM formal_base_diagnostics ORDER BY resource_guid,ordinal"); Query("SELECT * FROM formal_base_deferred ORDER BY resource_guid,ordinal"); Query("SELECT * FROM formal_base_attempt_proofs ORDER BY attempt_id"); return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }
    internal string ReadHeader(string name) { using var c = Command(); c.CommandText = "SELECT " + name + " FROM formal_base_snapshot WHERE singleton=1"; return (string)c.ExecuteScalar()!; }
    internal FormalBaseCoverage ReadCoverage() { using var c = Command(); c.CommandText = "SELECT resource_types,roots,exclusions,roots_hash,exclusions_hash,expected_hash,expected_count,complete_count,excluded_other_type_count,watermark_state FROM formal_base_coverage"; using var r=c.ExecuteReader(); if(!r.Read()) throw new InvalidDataException("formal_base_coverage_missing"); return new(r.GetString(0).Split('|'),r.GetString(1).Split('|',StringSplitOptions.RemoveEmptyEntries),r.GetString(2).Split('|',StringSplitOptions.RemoveEmptyEntries),r.GetString(3),r.GetString(4),r.GetString(5),r.GetInt32(6),r.GetInt32(7),r.GetInt32(8),r.GetString(9)); }
    internal FormalBaseIdentity[] ReadExpected() { using var c=Command();c.CommandText="SELECT resource_guid,logical_path,source_hash,build_epoch,strategy_version,base_schema_version,enrichment_schema_version,resource_type FROM formal_base_expected ORDER BY resource_guid";using var r=c.ExecuteReader();var a=new List<FormalBaseIdentity>();while(r.Read())a.Add(new(r.GetString(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetString(4),r.GetString(5),r.GetString(6),r.GetString(7)));return a.ToArray(); }
    private static Dictionary<string,object?> Params(FormalBaseIdentity v)=>new(){["$g"]=v.ResourceGuid,["$p"]=v.LogicalPath,["$s"]=v.SourceHash,["$e"]=v.BuildEpoch,["$v"]=v.StrategyVersion,["$b"]=v.BaseSchemaVersion,["$n"]=v.EnrichmentSchemaVersion,["$t"]=v.ResourceType};
    private void EnsureOpen(){if(completed)throw new InvalidOperationException("formal_base_store_completed");}
    private void Exec(string sql, Dictionary<string,object?>? values=null){using var c=Command();c.CommandText=sql;if(values!=null)foreach(var p in values)c.Parameters.AddWithValue(p.Key,p.Value??DBNull.Value);c.ExecuteNonQuery();}
    private SqliteCommand Command() { token.ThrowIfCancellationRequested(); var command = connection.CreateCommand(); command.Transaction = transactionAccessor?.Invoke(); return command; }
    public void Dispose() { if (ownsConnection) connection.Dispose(); }
}

internal sealed class FormalBasePublisher
{
    internal static string Publish(FormalBaseSnapshotStore store, string publicationRoot, string generation)
    {
        var owned = Path.GetDirectoryName(Path.GetFullPath(publicationRoot))!;
        return new ImmutableGenerationPublisher(owned, publicationRoot).PublishFormalBase(store, generation);
    }
    internal static string HashFile(string path, CancellationToken token = default)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashDataAsync(stream, token).GetAwaiter().GetResult()).ToLowerInvariant();
    }
}
