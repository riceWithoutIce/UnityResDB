using System.Text.Json;
using Microsoft.Data.Sqlite;
using Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal sealed partial class FormalResourceBaseQuerySession : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly ResourceBaseStorageProfile profile;
    private readonly string generation;
    private readonly string projectId;
    private readonly string instanceId;
    private readonly string configHash;
    private readonly long maxRows;
    private bool disposed;
    internal string Generation => generation;
    internal string BuildEpoch { get; private set; } = "";
#if RESDB_PROVIDER_VALIDATION_HARNESS
    internal int OpenHeaderRowsRead { get; private set; }
    internal ReadObservation? LastReadObservation { get; private set; }

    internal sealed class ReadObservation(string generation, string resourceGuid)
    {
        public string Generation { get; } = generation;
        public string ResourceGuid { get; } = resourceGuid;
        public int IdentityRowsRead { get; internal set; }
        public int ResultRowsRead { get; internal set; }
        public int FactRowsRead { get; internal set; }
        public int DiagnosticRowsRead { get; internal set; }
        public int DeferredRowsRead { get; internal set; }
        public int FactsMaterialized { get; internal set; }
        public int DiagnosticsMaterialized { get; internal set; }
        public int DeferredMaterialized { get; internal set; }
    }
#endif

    private FormalResourceBaseQuerySession(SqliteConnection connection, ResourceBaseStorageProfile profile,
        string generation, string projectId, string instanceId, string configHash, long maxRows)
    {
        this.connection = connection; this.profile = profile; this.generation = generation;
        this.projectId = projectId; this.instanceId = instanceId; this.configHash = configHash; this.maxRows = maxRows;
    }

    internal static FormalResourceBaseQuerySession OpenActive(string publicationRoot, string projectId,
        string instanceId, string configHash, CancellationToken token = default, long maxRows = 4096, FormalBaseQueryBudget? budget = null)
    {
        token.ThrowIfCancellationRequested();budget?.Check("open");
        var activePath = Path.Combine(publicationRoot, "active-generation.json");
        if (!File.Exists(activePath)) throw new InvalidDataException("formal_base_active_missing");
        using var doc = ReadControl(activePath); var root = doc.RootElement;
        if (root.GetProperty("schema").GetString() != ResourceBaseStorageProfile.Formal.ActiveSchema || root.GetProperty("schema_version").GetInt32() != 1 || root.GetProperty("staging_schema").GetString() != ResourceBaseStorageProfile.Formal.StagingSchema || root.GetProperty("coverage_schema").GetString() != ResourceBaseStorageProfile.Formal.CoverageSchema || root.GetProperty("scope_kind").GetString() != ResourceBaseStorageProfile.Formal.ScopeKind)
            throw new InvalidDataException("formal_base_active_schema_invalid");
        var generation = root.GetProperty("generation").GetString()!;
        ImmutableGenerationPublisher.RequireBaseGeneration(generation);
        var dir = Path.Combine(publicationRoot, "generations", generation); var dbPath = Path.Combine(dir, "resdb.sqlite");
        PublicationPath.RequireNoReparsePoints(dbPath, Path.GetFullPath(publicationRoot), "formal Base database");
        if (!File.Exists(dbPath) || !File.Exists(Path.Combine(dir, "generation.json"))) throw new InvalidDataException("formal_base_generation_missing");
        if (root.GetProperty("database_file").GetString() != "resdb.sqlite" || HashDatabase(dbPath, token, budget) != root.GetProperty("database_sha256").GetString() || new FileInfo(dbPath).Length != root.GetProperty("database_bytes").GetInt64())
            throw new InvalidDataException("formal_base_active_hash_invalid");
        using var manifest = ReadControl(Path.Combine(dir, "generation.json")); var m = manifest.RootElement;
        if (m.GetProperty("schema").GetString() != ResourceBaseStorageProfile.Formal.ManifestSchema || m.GetProperty("logical_content_sha256").GetString() != root.GetProperty("logical_content_sha256").GetString())
            throw new InvalidDataException("formal_base_manifest_invalid");
        foreach (var field in new[] { "schema_version", "generation", "database_file", "database_sha256", "database_bytes", "staging_schema", "coverage_schema", "scope_kind" })
            if (m.GetProperty(field).GetRawText() != root.GetProperty(field).GetRawText()) throw new InvalidDataException("formal_base_manifest_invalid");
        using (var validated = FormalBaseSnapshotStore.OpenReadOnly(dbPath, token))
            if ((budget==null?validated.ValidateForPublication():validated.ValidateForQuery(budget.Check)) != root.GetProperty("logical_content_sha256").GetString()) throw new InvalidDataException("formal_base_logical_hash_invalid");
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = dbPath, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString()); connection.Open();
        try
        {
            using var interrupt=FormalBaseSnapshotStore.RegisterQueryInterrupt(connection,token);
            token.ThrowIfCancellationRequested();
            using var header = connection.CreateCommand(); header.CommandText = "SELECT schema_version,payload_schema,project_id,instance_id,config_hash,candidate_status,logical_content_sha256,scope_kind,build_epoch FROM formal_base_snapshot WHERE singleton=1"; using var hr = header.ExecuteReader();
            var headerRead = hr.Read();
            if (!headerRead || hr.GetInt32(0) != 1 || hr.GetString(1) != ResourceBaseStorageProfile.Formal.PayloadSchema || hr.GetString(2) != projectId || hr.GetString(3) != instanceId || hr.GetString(4) != configHash || hr.GetString(5) != "valid_complete" || hr.GetString(7) != ResourceBaseStorageProfile.Formal.ScopeKind || hr.GetString(6) != root.GetProperty("logical_content_sha256").GetString()) throw new InvalidDataException("formal_base_schema_or_identity_invalid");
            var session = new FormalResourceBaseQuerySession(connection, ResourceBaseStorageProfile.Formal, generation, projectId, instanceId, configHash, maxRows);
            session.BuildEpoch = hr.GetString(8);
#if RESDB_PROVIDER_VALIDATION_HARNESS
            session.OpenHeaderRowsRead = headerRead ? 1 : 0;
#endif
            return session;
        }
        catch { connection.Dispose(); throw; }
    }

    internal FormalBaseCoverage ReadCoverage(CancellationToken token = default)
    {
        using var interrupt=FormalBaseSnapshotStore.RegisterQueryInterrupt(connection,token);
        token.ThrowIfCancellationRequested(); using var c = connection.CreateCommand(); c.CommandText = "SELECT resource_types,roots,exclusions,roots_hash,exclusions_hash,expected_hash,expected_count,complete_count,excluded_other_type_count,watermark_state FROM formal_base_coverage"; using var r = c.ExecuteReader(); if (!r.Read()) throw new InvalidDataException("formal_base_coverage_missing");
        return new(r.GetString(0).Split('|'), r.GetString(1).Split('|', StringSplitOptions.RemoveEmptyEntries), r.GetString(2).Split('|', StringSplitOptions.RemoveEmptyEntries), r.GetString(3), r.GetString(4), r.GetString(5), r.GetInt32(6), r.GetInt32(7), r.GetInt32(8), r.GetString(9));
    }

    internal FormalBaseResource GetBase(string guid, FormalBaseIdentity? expectedIdentity = null, CancellationToken token = default, FormalBaseQueryBudget? budget = null)
    {
        ObjectDisposedException.ThrowIf(disposed, this); token.ThrowIfCancellationRequested();
        using var interrupt=FormalBaseSnapshotStore.RegisterQueryInterrupt(connection,token);
        if(budget!=null)Preflight(guid,budget);
#if RESDB_PROVIDER_VALIDATION_HARNESS
        var observation = new ReadObservation(generation, guid);
        LastReadObservation = observation;
#endif
        using var identity = connection.CreateCommand(); identity.CommandText = "SELECT resource_guid,logical_path,source_hash,build_epoch,strategy_version,base_schema_version,enrichment_schema_version,resource_type FROM formal_base_expected WHERE resource_guid=$g"; identity.Parameters.AddWithValue("$g", guid);
        using var row = identity.ExecuteReader(); if (!row.Read()) throw new KeyNotFoundException("resource_not_in_scope");
#if RESDB_PROVIDER_VALIDATION_HARNESS
        observation.IdentityRowsRead++;
#endif
        var value = new FormalBaseIdentity(row.GetString(0), row.GetString(1), row.GetString(2), row.GetString(3), row.GetString(4), row.GetString(5), row.GetString(6), row.GetString(7));
        if (expectedIdentity != null && value != expectedIdentity) throw new InvalidDataException("resource_identity_mismatch");
        using var result = connection.CreateCommand(); result.CommandText = "SELECT status,can_commit FROM formal_base_results WHERE resource_guid=$g"; result.Parameters.AddWithValue("$g", guid); using var rr=result.ExecuteReader(); if(!rr.Read() || rr.GetInt32(1)!=1 || rr.GetString(0)!="Complete") throw new InvalidDataException("formal_base_result_invalid");
        var baseResult = new FormalBaseResult(value, rr.GetString(0), rr.GetInt32(1) != 0);
#if RESDB_PROVIDER_VALIDATION_HARNESS
        observation.ResultRowsRead++;
#endif
        var facts = new List<FormalBaseFact>(); using var fact = connection.CreateCommand(); fact.CommandText = "SELECT resource_guid,ordinal,target_guid,relation,target_state,source_path,provider,document_index,document_class_id,document_anchor,document_stripped,field_path,source_line,source_column,target_file_id,serialized_type FROM formal_base_facts WHERE resource_guid=$g ORDER BY ordinal"; fact.Parameters.AddWithValue("$g", guid); using var fr=fact.ExecuteReader(); while (fr.Read())
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            observation.FactRowsRead++;
#endif
            if(facts.Count>=maxRows)throw new InvalidDataException("formal_base_result_too_large");facts.Add(new(fr.GetString(0),fr.GetInt32(1),fr.GetString(2),fr.GetString(3),fr.GetString(4),fr.GetString(5),fr.GetString(6),NInt(fr,7),NLong(fr,8),NLong(fr,9),NBool(fr,10),fr.GetString(11),fr.GetInt64(12),fr.GetInt64(13),NLong(fr,14),NInt(fr,15)));
#if RESDB_PROVIDER_VALIDATION_HARNESS
            observation.FactsMaterialized++;
#endif
            token.ThrowIfCancellationRequested();
            budget?.Materialized();
        }
        var diagnostics = new List<FormalBaseDiagnostic>(); using var diagnostic = connection.CreateCommand(); diagnostic.CommandText = "SELECT resource_guid,ordinal,code,relation,source_path,document_index,document_class_id,document_anchor,document_stripped,field_path,line,column,raw_guid,raw_file_id,raw_serialized_type FROM formal_base_diagnostics WHERE resource_guid=$g ORDER BY ordinal"; diagnostic.Parameters.AddWithValue("$g", guid); using var dr=diagnostic.ExecuteReader(); while (dr.Read())
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            observation.DiagnosticRowsRead++;
#endif
            if(facts.Count+diagnostics.Count>=maxRows)throw new InvalidDataException("formal_base_result_too_large");diagnostics.Add(new(dr.GetString(0),dr.GetInt32(1),dr.GetString(2),dr.GetString(3),dr.GetString(4),dr.GetInt32(5),dr.GetInt64(6),dr.GetInt64(7),dr.GetInt64(8)!=0,dr.GetString(9),NLong(dr,10),NLong(dr,11),NStr(dr,12),NStr(dr,13),NStr(dr,14)));
#if RESDB_PROVIDER_VALIDATION_HARNESS
            observation.DiagnosticsMaterialized++;
#endif
            token.ThrowIfCancellationRequested();
            budget?.Materialized();
        }
        var deferred = new List<FormalBaseDeferred>(); using var defer = connection.CreateCommand(); defer.CommandText = "SELECT resource_guid,ordinal,field_path FROM formal_base_deferred WHERE resource_guid=$g ORDER BY ordinal"; defer.Parameters.AddWithValue("$g", guid); using var der=defer.ExecuteReader(); while (der.Read())
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            observation.DeferredRowsRead++;
#endif
            if(facts.Count+diagnostics.Count+deferred.Count>=maxRows)throw new InvalidDataException("formal_base_result_too_large");deferred.Add(new(der.GetString(0),der.GetInt32(1),der.GetString(2)));
#if RESDB_PROVIDER_VALIDATION_HARNESS
            observation.DeferredMaterialized++;
#endif
            token.ThrowIfCancellationRequested();
            budget?.Materialized();
        }
        return new(profile, generation, value, baseResult, facts, diagnostics, deferred);
    }

    private static JsonDocument ReadControl(string path)
    {
        if (new FileInfo(path).Length > ImmutableGenerationPublisher.MaximumControlBytes) throw new InvalidDataException("formal_base_control_too_large");
        return JsonDocument.Parse(File.ReadAllBytes(path));
    }
    private void Preflight(string guid,FormalBaseQueryBudget budget)
    {
        foreach(var (table,where,detail) in new[]{("formal_base_coverage","",false),("formal_base_expected"," WHERE resource_guid=$g",false),
            ("formal_base_facts"," WHERE resource_guid=$g ORDER BY ordinal",true),("formal_base_diagnostics"," WHERE resource_guid=$g ORDER BY ordinal",true),("formal_base_deferred"," WHERE resource_guid=$g ORDER BY ordinal",true)})
        {
            var columns=new List<string>();using(var info=connection.CreateCommand()){info.CommandText="PRAGMA table_info("+table+")";using var r=info.ExecuteReader();while(r.Read())columns.Add(r.GetString(1));}
            using var command=connection.CreateCommand();command.CommandText="SELECT "+string.Join(",",columns.Select(n=>"coalesce(length(CAST(\""+n+"\" AS BLOB)),0)"))+" FROM "+table+where;
            if(where.Length!=0)command.Parameters.AddWithValue("$g",guid);using var reader=command.ExecuteReader();
            while(reader.Read()){long length=0;for(var i=0;i<reader.FieldCount;i++)length=checked(length+reader.GetInt64(i));budget.Reserve(length,detail);}
        }
    }
    private static string HashDatabase(string path,CancellationToken token,FormalBaseQueryBudget? budget)
    {
        if(budget==null)return FormalBasePublisher.HashFile(path,token);
        using var stream=File.OpenRead(path);using var hash=System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        var buffer=new byte[8192];int count;while((count=stream.Read(buffer,0,buffer.Length))!=0){budget.Check("file_hash_chunk",stream.Position);hash.AppendData(buffer,0,count);}
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }
    private static int? NInt(SqliteDataReader r,int i)=>r.IsDBNull(i)?null:r.GetInt32(i); private static long? NLong(SqliteDataReader r,int i)=>r.IsDBNull(i)?null:r.GetInt64(i); private static bool? NBool(SqliteDataReader r,int i)=>r.IsDBNull(i)?null:r.GetInt64(i)!=0; private static string? NStr(SqliteDataReader r,int i)=>r.IsDBNull(i)?null:r.GetString(i);
    public void Dispose(){if(!disposed){disposed=true;connection.Dispose();}}
}
