#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Stable = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal static class WorkerInputPreparationAttribution
{
    internal const string Schema = "unity-resdb-worker-input-preparation-v1";
    internal const string Body = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &1\nMonoBehaviour:\n  m_Name: Generated166\n  link: {fileID: 21, guid: 16600000000000000000000000900000, type: 2}\n";
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static readonly AsyncLocal<Observation?> Active = new();
    internal static readonly JsonSerializerOptions Json = new() { WriteIndented = false };
    private static readonly (int Depth, int Count)[] Groups = { (2,32), (2,256), (8,32), (8,256), (16,32), (16,256) };
    internal sealed class Observation
    {
        public int ActualCommonAncestorDepth { get; set; }
        public long R { get; set; }
        public long P { get; set; }
        public long F { get; set; }
        public long M { get; set; }
        public long S { get; set; }
        public int REntries { get; set; }
        public int PEntries { get; set; }
        public int FEntries { get; set; }
        public int MEntries { get; set; }
        public int SEntries { get; set; }
        public int FileExistsCalls { get; set; }
        public int DirectoryExistsCalls { get; set; }
        public int AttributeCalls { get; set; }
        public int Fallbacks { get; set; }
        public int MetaLeaseOpenCalls { get; set; }
        public int MetaLeaseValidateCalls { get; set; }
        public long Residual => P-F-M-S;
    }
    private sealed class Scope : IDisposable
    {
        private readonly Observation? target; private readonly string name; private readonly long start;
        internal Scope(string name) { this.name=name; target=Active.Value; start=Stopwatch.GetTimestamp(); }
        public void Dispose()
        {
            if (target == null) return;
            var ticks=Stopwatch.GetTimestamp()-start;
            switch(name) {
                case "R": target.R+=ticks; target.REntries++; break;
                case "P": target.P+=ticks; target.PEntries++; break;
                case "F": target.F+=ticks; target.FEntries++; break;
                case "M": target.M+=ticks; target.MEntries++; break;
                case "S": target.S+=ticks; target.SEntries++; break;
                default: throw new InvalidOperationException("task166_unknown_scope");
            }
        }
    }
    private sealed class NoScope : IDisposable { public void Dispose() { } }
    private static readonly IDisposable EmptyScope=new NoScope();
    internal static IDisposable Measure(string name) => Active.Value==null ? EmptyScope : new Scope(name);
    internal static void NoteMetaLeaseOpen() { if (Active.Value is { } o) o.MetaLeaseOpenCalls++; }
    internal static void NoteMetaLeaseValidate() { if (Active.Value is { } o) o.MetaLeaseValidateCalls++; }
    internal static void NoteFallback() { if (Active.Value is { } o) o.Fallbacks++; }
    internal static bool FileExists(string path) { if (Active.Value is { } o) o.FileExistsCalls++; return File.Exists(path); }
    internal static bool DirectoryExists(string path) { if (Active.Value is { } o) o.DirectoryExistsCalls++; return Directory.Exists(path); }
    internal static FileAttributes Attributes(string path) { if (Active.Value is { } o) o.AttributeCalls++; return File.GetAttributes(path); }
    internal static void Set(Observation? observation) => Active.Value=observation;
    internal static void Require(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
    internal static string Env(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException("task166_missing_env:"+name);
    internal static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    internal static string HashFile(string path) { using var s=File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant(); }
    internal static string Meta(string guid) => "fileFormatVersion: 2\nguid: "+guid+"\n";
    internal sealed record Input(string Logical, string Guid, string SourceHash, string MetaHash, int SourceBytes, int MetaBytes);
    private sealed record Item(Input Expected, ManifestRecord Record, string Physical);
    private sealed record Mechanism(string Name, bool Passed, string Evidence);
    private sealed record Cell(int Group, int Depth, int Count, int Repetition, long WallTicks, object R, object P, object F, object M, object S, object Residual, long FileExistsCalls, long DirectoryExistsCalls, long AttributeCalls);
    private static object Distribution(IEnumerable<long> values)
    {
        var a=values.Order().ToArray();
        return new { count=a.Length, sum_ticks=a.Sum(), min_ticks=a.First(), median_ticks=a[a.Length/2], p95_ticks=a[(int)Math.Ceiling(a.Length*0.95)-1], max_ticks=a.Last() };
    }
    internal static void Write(string root, string name, object value)
    {
        var path=Path.Combine(root,name); var bytes=JsonSerializer.SerializeToUtf8Bytes(value,Json);
        Require(bytes.Length<=2097152,"task166_output_cap");
        File.WriteAllBytes(path+".tmp",bytes); File.Move(path+".tmp",path,true);
    }
    private static Input Spec(string logical, int ordinal)
    {
        var guid="166"+ordinal.ToString("x29"); var body=Utf8.GetBytes(Body); var meta=Utf8.GetBytes(Meta(guid));
        return new(logical,guid,Hash(body),Hash(meta),body.Length,meta.Length);
    }
    private static ProductionSourceRoot Root(string physical) => new(new("Assets",ManifestRootKind.Assets,new string('b',64)),new("Assets",physical,ManifestRootKind.Assets,new string('b',64),SyntheticFixture:true));
    private static IndexWorkerSourceResolver Resolver(ProjectServicePaths paths, ProductionSourceRoot root)
    {
        var descriptor=new ReconcileManifestDescriptor(ManifestInvariant.Schema,new(new string('a',64),new[]{root.Scope}),0,0,0,new string('a',64),0,new string('a',64),new(0,0,0,0));
        return new(paths,new ReconcileManifestSnapshot(paths.RunRoot,"","","",descriptor),new[]{root.Binding});
    }
    private static Item Generate(ProductionSourceRoot root, Input spec, CancellationToken token)
    {
        var path=Path.Combine(root.Binding.PhysicalRoot,spec.Logical[7..].Replace('/',Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path,Utf8.GetBytes(Body)); File.WriteAllBytes(path+".meta",Utf8.GetBytes(Meta(spec.Guid)));
        var record=ProductionManifestScanner.ObservePath(new[]{root},new(Array.Empty<string>()),spec.Logical,token,excludeMissingAndConflictedMeta:true);
        Require(record?.State==ManifestRecordState.Indexed && record.MetaProjection!=null && record.Guid==spec.Guid && record.MetaProjection.Sha256==spec.MetaHash && record.MetaProjection.StrongIdentitySha256!=null,"task166_scanner_projection");
        return new(spec,record!,path);
    }
    private static int Ancestors(ProjectServicePaths paths, string physical) => Path.GetRelativePath(paths.ProjectRoot,Path.GetDirectoryName(physical)!).Split(new[]{Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar},StringSplitOptions.RemoveEmptyEntries).Length;
    private static Observation One(ProjectServicePaths paths, IndexWorkerSourceResolver resolver, Item item, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var observation=IndexWorkerProcess.MeasureWorkerInputPreparation(resolver,item.Record,item.Expected,token).GetAwaiter().GetResult();
        var d=Ancestors(paths,item.Physical);
        observation.ActualCommonAncestorDepth=d;
        Require(observation.FileExistsCalls==2*(d+1) && observation.DirectoryExistsCalls==2*d && observation.AttributeCalls==2*(d+1),"task166_branch_counts");
        Require(observation.REntries==1 && observation.PEntries==1 && observation.FEntries==1 && observation.MEntries==1 && observation.SEntries==1 && observation.MetaLeaseOpenCalls==1 && observation.MetaLeaseValidateCalls==1 && observation.Fallbacks==0 && observation.R>0 && observation.F>0 && observation.M>0 && observation.S>0 && observation.Residual>=0,"task166_timing_scope");
        // An exclusive open is an observed post-disposal fact, not a caller-provided closure boolean.
        using (var source=File.Open(item.Physical,FileMode.Open,FileAccess.Read,FileShare.None)) { Require(source.Length==item.Expected.SourceBytes,"task166_closed_source"); }
        using (var meta=File.Open(item.Physical+".meta",FileMode.Open,FileAccess.Read,FileShare.None)) { Require(meta.Length==item.Expected.MetaBytes,"task166_closed_meta"); }
        return observation;
    }
    public static int Run(ProjectServicePaths paths)
    {
        var evidence=Path.GetFullPath(Env("RESDB_WORKER_INPUT_PREPARATION_EVIDENCE"));
        var runId=Path.GetFileName(paths.RunRoot); var sourceDigest=Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256");
        var harnessDigest=Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"); var productionDigest=Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256");
        var results=new List<Mechanism>(); var cells=new List<Cell>(); var observations=new List<Observation>();
        var completed=0; var warmups=0; long mainStart=0, mainEnd=0; string? failure=null;
        var ownClock=Stopwatch.StartNew();
        using var deadline=new CancellationTokenSource(TimeSpan.FromMilliseconds(Math.Max(1,long.Parse(Env("RESDB_WORKER_INPUT_PREPARATION_REMAINING_MS"))-10000)));
        var token=deadline.Token;
        var specs=new List<Input>();
        for(var g=0;g<Groups.Length;g++) for(var i=0;i<Groups[g].Count;i++) specs.Add(Spec("Assets/g"+g+"/"+string.Concat(Enumerable.Repeat("d/",Groups[g].Depth))+"r"+i.ToString("D4")+".asset",g*1000+i+1));
        var inputHash=Hash(JsonSerializer.SerializeToUtf8Bytes(specs,Json));
        var recipe=new { schema=Schema+"-recipe",run_id=runId,source_body=Body,meta_template="fileFormatVersion: 2\\nguid: {guid}\\n",guid_recipe="166 + ordinal x29; ordinal=group*1000+file+1",groups=Groups.Select((v,i)=>new{group=i,depth=v.Depth,count=v.Count}).ToArray(),warmup=1,repetitions=3,files=specs,input_sha256=inputHash,mechanism_guid_base=900001,settings_project_id="16600000-0000-4000-8000-000000000001" };
        var recipeHash=Hash(JsonSerializer.SerializeToUtf8Bytes(recipe,Json));
        void SaveMechanisms() => Write(evidence,"mechanisms.json",new { schema=Schema+"-mechanisms",run_id=runId,source_snapshot_sha256=sourceDigest,recipe_sha256=recipeHash,input_sha256=inputHash,results });
        void Save(bool complete) => Write(evidence,"attribution.json",new { schema=Schema,complete,run_id=runId,source_snapshot_sha256=sourceDigest,harness_build_sha256=harnessDigest,production_build_sha256=productionDigest,recipe_sha256=recipeHash,input_sha256=inputHash,mechanism_count=results.Count(v=>v.Passed),measured_attempts=completed,warmup_attempts=warmups,cells,observations,main_started_stopwatch_ticks=mainStart,main_last_measurement_stopwatch_ticks=mainEnd,main_to_last_measurement_seconds=mainStart==0?0:(double)((mainEnd==0?Stopwatch.GetTimestamp():mainEnd)-mainStart)/Stopwatch.Frequency,stopwatch_frequency=Stopwatch.Frequency,failure,claim="Warm generated serial inputs; no Provider/Writer, representative speedup, parallel critical path or <=600s rebuild claim",timing="R and P disjoint; F/M/S nested in P, each scope allocates one object and reads two timestamps; branch increments and timing bookkeeping included; no overhead subtraction" });
        void Check(string name, Action action, string fact) { action(); results.Add(new(name,true,fact)); SaveMechanisms(); Console.WriteLine("TASK166_MECHANISM|"+name+"|PASS"); }
        try
        {
            Require(Directory.Exists(evidence) && runId=="task166-20261026-b","task166_output_binding");
            Write(evidence,"recipe.json",recipe);
            var inputRecord=JsonSerializer.Deserialize<JsonElement>(File.ReadAllBytes(Path.Combine(evidence,"source-inputs.json")));
            Require(inputRecord.GetProperty("source_snapshot_sha256").GetString()==sourceDigest && inputRecord.GetProperty("files").GetArrayLength()>0 && HashFile(typeof(Program).Assembly.Location)==harnessDigest,"task166_source_build_binding");
            var mechanismRoot=Root(Path.Combine(paths.CreateCaseRoot("task166-mechanisms"),"Assets")); Directory.CreateDirectory(mechanismRoot.Binding.PhysicalRoot);
            var resolver=Resolver(paths,mechanismRoot);
            Item Fresh(int n) => Generate(mechanismRoot,Spec("Assets/m"+n+".asset",900001+n),token);
            var good=Fresh(0); Observation? proof=null;
            Check("projected_prepare_complete",()=>proof=One(paths,resolver,good,token),"Actual prepare+completion, independent expected GUID/source/meta hashes and exclusive source/meta reopen");
            Check("meta_projection_identity_drift",()=>{
                var item=Fresh(1); var oldTime=File.GetLastWriteTimeUtc(item.Physical+".meta");
                File.Move(item.Physical+".meta",item.Physical+".oldmeta"); File.WriteAllBytes(item.Physical+".meta",Utf8.GetBytes(Meta(item.Expected.Guid))); File.SetLastWriteTimeUtc(item.Physical+".meta",oldTime);
                var rejected=false;
                try { IndexWorkerProcess.MeasureWorkerInputPreparation(resolver,item.Record,item.Expected,token).GetAwaiter().GetResult(); }
                catch(IndexWorkerContractException error) when(error.Code=="manifest_meta_identity_drift") { rejected=true; }
                Require(rejected,"task166_meta_drift_not_rejected");
                using var closed=File.Open(item.Physical+".meta",FileMode.Open,FileAccess.Read,FileShare.None);
            },"Replaced meta preserves bytes/weak fingerprint but actual strong identity rejects; exclusive meta reopen");
            Check("source_expected_length_rejected",()=>{
                var item=Fresh(2); var rejected=false;
                var wrong=item.Record with { SourceFingerprint=item.Record.SourceFingerprint! with { Length=item.Expected.SourceBytes+1 } };
                try { IndexWorkerProcess.MeasureWorkerInputPreparation(resolver,wrong,item.Expected,token).GetAwaiter().GetResult(); }
                catch(IndexWorkerContractException error) when(error.Code=="manifest_source_drift") { rejected=true; }
                Require(rejected,"task166_length_not_rejected"); using var closed=File.Open(item.Physical,FileMode.Open,FileAccess.Read,FileShare.None);
            },"Actual entry fingerprint rejects expected length mismatch before source open; exclusive source reopen");
            Check("resolver_actual_branch_counts",()=>{Require(proof!=null,"task166_no_counts"); var d=Ancestors(paths,good.Physical); Require(proof!.FileExistsCalls==2*(d+1) && proof.DirectoryExistsCalls==2*d && proof.AttributeCalls==2*(d+1),"task166_counts_independent");},"Counters increment only at actual reached API calls; independently computed directory topology");
            Check("measurement_and_output_binding",()=>{
                Require(proof!=null && proof.REntries==1 && proof.PEntries==1 && proof.FEntries==1 && proof.MEntries==1 && proof.SEntries==1 && proof.Residual>=0,"task166_nested_boundaries");
                Require(HashFile(Path.Combine(evidence,"recipe.json"))==recipeHash,"task166_recipe_binding");
                Write(evidence,"binding-probe.json",new{run_id=runId,resolved_evidence_root=evidence,source_snapshot_sha256=sourceDigest,recipe_sha256=recipeHash});
                var binding=JsonSerializer.Deserialize<JsonElement>(File.ReadAllBytes(Path.Combine(evidence,"binding-probe.json")));
                Require(binding.GetProperty("resolved_evidence_root").GetString()==evidence && binding.GetProperty("run_id").GetString()==runId,"task166_probe_identity");
            },"Recipe file bytes, executable digest, runner source identity, full environment name, dedicated output roundtrip and nested stages checked");
            Require(specs.Count==864 && specs.Sum(v=>(long)v.SourceBytes+v.MetaBytes)<=8*1024*1024,"task166_input_cap");
            mainStart=Stopwatch.GetTimestamp();
            var mainRoot=Root(Path.Combine(paths.CreateCaseRoot("task166-main"),"Assets")); Directory.CreateDirectory(mainRoot.Binding.PhysicalRoot);
            var mainResolver=Resolver(paths,mainRoot);
            for(var g=0;g<Groups.Length;g++)
            {
                token.ThrowIfCancellationRequested(); var group=Groups[g];
                var items=specs.Where(v=>v.Logical.StartsWith("Assets/g"+g+"/",StringComparison.Ordinal)).Select(v=>Generate(mainRoot,v,token)).OrderBy(v=>v.Expected.Logical,StringComparer.Ordinal).ToArray();
                Require(items.Length==group.Count,"task166_group_count");
                for(var rep=0;rep<=3;rep++)
                {
                    var current=new List<Observation>(); var clock=Stopwatch.GetTimestamp();
                    foreach(var item in items) { var o=One(paths,mainResolver,item,token); if(rep==0) warmups++; else { current.Add(o); observations.Add(o); completed++; } }
                    var elapsed=Stopwatch.GetTimestamp()-clock;
                    if(rep==0) continue;
                    cells.Add(new(g,group.Depth,group.Count,rep,elapsed,Distribution(current.Select(v=>v.R)),Distribution(current.Select(v=>v.P)),Distribution(current.Select(v=>v.F)),Distribution(current.Select(v=>v.M)),Distribution(current.Select(v=>v.S)),Distribution(current.Select(v=>v.Residual)),current.Sum(v=>(long)v.FileExistsCalls),current.Sum(v=>(long)v.DirectoryExistsCalls),current.Sum(v=>(long)v.AttributeCalls)));
                    Save(false); Console.WriteLine($"TASK166_CELL|{g}|{rep}|{group.Count}|PASS");
                }
            }
            Require(cells.Count==18 && completed==2592 && warmups==864,"task166_final_count");
            mainEnd=Stopwatch.GetTimestamp(); Save(true);
            Require((double)(mainEnd-mainStart)/Stopwatch.Frequency<590,"task166_main_deadline");
            Console.WriteLine("TASK166_COMPLETE|18|2592|864"); return 0;
        }
        catch(Exception error)
        {
            failure=error.ToString(); mainEnd=mainStart==0?0:Stopwatch.GetTimestamp();
            SaveMechanisms(); Save(false); Console.Error.WriteLine(error); return 1;
        }
        finally { Set(null); ownClock.Stop(); }
    }
}
#endif
