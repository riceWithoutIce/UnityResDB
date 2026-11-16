#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Security.Cryptography;
using System.Text.Json;
using Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ResourceBaseQueryResult(
    string QuerySchema,
    string ScopeKind,
    string Generation,
    ResourceBaseIdentity Identity,
    string Status,
    string Reason,
    IReadOnlyList<ResourceBaseFact> Facts,
    IReadOnlyList<ResourceBaseDiagnostic> Diagnostics,
    IReadOnlyList<ResourceBaseDeferredField> DeferredFields,
    ResourceBaseIdentity? DescriptorIdentity = null);

internal sealed class ResourceBaseSnapshotPublisher
{
    private readonly string root;
    private readonly string activePath;
    private readonly ImmutableGenerationPublisher immutablePublisher;
    public ResourceBaseSnapshotPublisher(string root, IPublicationFailureInjector? failureInjector = null)
    {
        this.root=Path.GetFullPath(root); Directory.CreateDirectory(this.root); activePath=Path.Combine(this.root,"active-generation.json"); immutablePublisher=new ImmutableGenerationPublisher(Path.GetDirectoryName(this.root)!, this.root, failureInjector);
    }
    public string Publish(ResourceBaseSnapshotStore store,string generation, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(generation);
        if (generation.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            generation.Contains(Path.DirectorySeparatorChar) || generation.Contains(Path.AltDirectorySeparatorChar) ||
            generation is "." or "..")
            throw new ArgumentException("resource_base_generation_invalid", nameof(generation));
        return immutablePublisher.PublishBase(store, generation, cancellationToken);
    }
    public ResourceBaseQuerySession? OpenActive(string projectId,string instanceId,string configHash)
    {
        if(!File.Exists(activePath)) return null;
        using var doc=JsonDocument.Parse(File.ReadAllText(activePath)); var o=doc.RootElement;
        if(o.GetProperty("schema").GetString()!=ResourceBaseSchema.ActiveSchema) throw new InvalidDataException("resource_base_active_schema_invalid");
        var generation=o.GetProperty("generation").GetString()!;
        if (generation.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || generation.Contains(Path.DirectorySeparatorChar) || generation.Contains(Path.AltDirectorySeparatorChar) || generation is "." or "..") throw new InvalidDataException("resource_base_active_generation_invalid");
        var dir=Path.Combine(root,"generations",generation); var db=Path.Combine(dir,"resdb.sqlite"); var manifestPath=Path.Combine(dir,"generation.json");
        if(!File.Exists(db)||!File.Exists(manifestPath)) throw new InvalidDataException("resource_base_active_generation_missing");
        var markerPath=Path.Combine(dir,".unity-resdb-publication-v1"); if(!File.Exists(markerPath)||File.ReadAllText(markerPath)!= "unity-resdb-external-generation-v1\n") throw new InvalidDataException("resource_base_active_marker_invalid");
        using var manifestDoc=JsonDocument.Parse(File.ReadAllText(manifestPath)); var m=manifestDoc.RootElement;
        if(o.GetProperty("schema_version").GetInt32()!=ResourceBaseSchema.UserVersion || o.GetProperty("staging_schema").GetString()!=ResourceBaseSchema.StagingSchema || o.GetProperty("coverage_schema").GetString()!=ResourceBaseSchema.CoverageSchema ||
           m.GetProperty("schema").GetString()!=ResourceBaseSchema.ManifestSchema || m.GetProperty("generation").GetString()!=generation ||
           m.GetProperty("schema_version").GetInt32()!=ResourceBaseSchema.UserVersion ||
           m.GetProperty("database_file").GetString()!="resdb.sqlite" || m.GetProperty("database_sha256").GetString()!=o.GetProperty("database_sha256").GetString() ||
           m.GetProperty("logical_content_sha256").GetString()!=o.GetProperty("logical_content_sha256").GetString() ||
           m.GetProperty("scope_kind").GetString()!=ResourceBaseSchema.ScopeKind)
            throw new InvalidDataException("resource_base_manifest_invalid");
        var bytes=new FileInfo(db).Length;
        if(bytes!=o.GetProperty("database_bytes").GetInt64()||bytes!=m.GetProperty("database_bytes").GetInt64()||Hash(db)!=o.GetProperty("database_sha256").GetString()) throw new InvalidDataException("resource_base_active_hash_invalid");
        var session=ResourceBaseQuerySession.Open(db,generation,projectId,instanceId,configHash);
        if(session.SnapshotLogicalContentSha256!=o.GetProperty("logical_content_sha256").GetString()) { session.Dispose(); throw new InvalidDataException("resource_base_active_logical_hash_invalid"); }
        return session;
    }
    private static string Hash(string path){using var s=File.OpenRead(path);return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant();}
}

internal sealed class ResourceBaseQuerySession : IDisposable
{
    private readonly ResourceBaseSnapshotStore store;
    private readonly ResourceBaseSnapshot snapshot;
    private readonly string generation;
    private ResourceBaseQuerySession(ResourceBaseSnapshotStore store,ResourceBaseSnapshot snapshot,string generation){this.store=store;this.snapshot=snapshot;this.generation=generation;}
    internal string SnapshotLogicalContentSha256 => snapshot.LogicalContentSha256;
    internal static ResourceBaseQuerySession Open(string path,string generation,string projectId,string instanceId,string configHash){var store=ResourceBaseSnapshotStore.OpenReadOnly(path);try{using(var probe=store.DatabaseConnection.CreateCommand()){probe.CommandText="SELECT count(*) FROM sqlite_master WHERE type='table' AND name='resource_base_snapshot';";if(Convert.ToInt32(probe.ExecuteScalar())!=1)throw new InvalidDataException("resource_base_schema_version_unsupported");}var snapshot=store.ReadSnapshot(projectId,instanceId,configHash);return new(store,snapshot,generation);}catch{store.Dispose();throw;}}
    public ResourceBaseQueryResult GetBase(string resourceGuid,ResourceBaseIdentity expected)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceGuid); var identity = (expected ?? throw new ArgumentNullException(nameof(expected))).Validate(); var result=snapshot.Results.FirstOrDefault(x=>x.Identity.ResourceGuid==resourceGuid)??throw new KeyNotFoundException("resource_not_in_scope"); if(!Same(result.Identity,identity)) throw new InvalidDataException("resource_identity_mismatch"); return new(ResourceBaseSchema.QuerySchema, snapshot.ScopeKind,generation,result.Identity,result.Status,result.Reason,snapshot.Facts.Where(x=>x.ResourceGuid==resourceGuid).OrderBy(x=>x.Ordinal).ToArray(),snapshot.Diagnostics.Where(x=>x.ResourceGuid==resourceGuid).OrderBy(x=>x.Ordinal).ToArray(),snapshot.DeferredFields.Where(x=>x.ResourceGuid==resourceGuid).OrderBy(x=>x.Ordinal).ToArray(),result.DescriptorIdentity);
    }
    private static bool Same(ResourceBaseIdentity a,ResourceBaseIdentity b)=>a==b;
    public void Dispose()=>store.Dispose();
}
#endif
