#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace Rice.UnityResDB.ProjectService;
internal static class PairedPathObservationScreening
{
    internal const string Schema="unity-resdb-paired-path-observation-v1";
    internal static bool ShareAncestors { get; private set; }
    private static readonly (int Depth,int Count)[] Groups={(2,32),(2,256),(8,32),(8,256),(16,32),(16,256)};
    private static readonly AsyncLocal<Observation?> Active=new();
    internal sealed class Observation
    {
        public long R { get; set; } public long P { get; set; }
        public int FileExists { get; set; } public int DirectoryExists { get; set; } public int Attributes { get; set; }
        public int Depth { get; set; } public string Physical { get; set; }="";
    }
    internal static Func<string,bool>? FileProbe;
    internal static Func<string,bool>? DirectoryProbe;
    internal static Func<string,FileAttributes>? AttributeProbe;
    internal static bool FileExists(string p) { if(Active.Value is {} o)o.FileExists++; return FileProbe?.Invoke(p) ?? WorkerInputPreparationAttribution.FileExists(p); }
    internal static bool DirectoryExists(string p) { if(Active.Value is {} o)o.DirectoryExists++; return DirectoryProbe?.Invoke(p) ?? WorkerInputPreparationAttribution.DirectoryExists(p); }
    internal static FileAttributes Attributes(string p) { if(Active.Value is {} o)o.Attributes++; return AttributeProbe?.Invoke(p) ?? WorkerInputPreparationAttribution.Attributes(p); }
    internal static IDisposable Measure(Observation o) { Active.Value=o; return new Reset(); }
    private sealed class Reset:IDisposable { public void Dispose()=>Active.Value=null; }
    private static void ResetProbes() { FileProbe=null; DirectoryProbe=null; AttributeProbe=null; Active.Value=null; }
    private static void Require(bool ok,string code)=>WorkerInputPreparationAttribution.Require(ok,code);
    private static string Env(string key)=>Environment.GetEnvironmentVariable(key) ?? throw new InvalidOperationException("task167_env:"+key);
    private static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string HashFile(string p)=>WorkerInputPreparationAttribution.HashFile(p);
    private static readonly UTF8Encoding Utf8=new(false,true);
    private const string Body="%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &1\nMonoBehaviour:\n  m_Name: PairedPath\n  link: {fileID: 21, guid: 16700000000000000000000000900000, type: 2}\n";
    private static string Meta(string guid)=>"fileFormatVersion: 2\nguid: "+guid+"\n";
    private sealed record Item(WorkerInputPreparationAttribution.Input Expected,ManifestRecord Record,string Physical);
    private sealed record Mechanism(string Name,bool Passed,string Evidence);
    private static ProductionSourceRoot Root(string p)=>new(new("Assets",ManifestRootKind.Assets,new string('b',64)),new("Assets",p,ManifestRootKind.Assets,new string('b',64),SyntheticFixture:true));
    private static IndexWorkerSourceResolver Resolver(ProjectServicePaths paths,ProductionSourceRoot root)
    {
        var descriptor=new ReconcileManifestDescriptor(ManifestInvariant.Schema,new(new string('a',64),new[]{root.Scope}),0,0,0,new string('a',64),0,new string('a',64),new(0,0,0,0));
        return new(paths,new ReconcileManifestSnapshot(paths.RunRoot,"","","",descriptor),new[]{root.Binding});
    }
    private static WorkerInputPreparationAttribution.Input Spec(string logical,int n)
    {
        var guid="167"+n.ToString("x29"); var b=Utf8.GetBytes(Body);var m=Utf8.GetBytes(Meta(guid));
        return new(logical,guid,Hash(b),Hash(m),b.Length,m.Length);
    }
    private static Item Make(ProductionSourceRoot root,WorkerInputPreparationAttribution.Input spec,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();var p=Path.Combine(root.Binding.PhysicalRoot,spec.Logical[7..].Replace('/',Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);File.WriteAllBytes(p,Utf8.GetBytes(Body));File.WriteAllBytes(p+".meta",Utf8.GetBytes(Meta(spec.Guid)));
        var r=ProductionManifestScanner.ObservePath(new[]{root},new(Array.Empty<string>()),spec.Logical,token,excludeMissingAndConflictedMeta:true);
        Require(r?.State==ManifestRecordState.Indexed && r.MetaProjection!=null && r.Guid==spec.Guid && r.MetaProjection.Sha256==spec.MetaHash && r.MetaProjection.StrongIdentitySha256!=null,"task167_projection");
        return new(spec,r!,p);
    }
    private static int Depth(ProjectServicePaths paths,string p)=>Path.GetRelativePath(paths.ProjectRoot,Path.GetDirectoryName(p)!).Split(new[]{Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar},StringSplitOptions.RemoveEmptyEntries).Length;
    private static Observation One(ProjectServicePaths paths,IndexWorkerSourceResolver resolver,Item item,bool share,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();ShareAncestors=share;
        var o=new Observation{Physical=item.Physical,Depth=Depth(paths,item.Physical)};
        IndexWorkerProcess.PairedPrepareComplete(resolver,item.Record,item.Expected,o,token).GetAwaiter().GetResult();
        var d=o.Depth;
        Require(o.FileExists==(share?d+2:2*(d+1)) && o.DirectoryExists==(share?d:2*d) && o.Attributes==(share?d+2:2*(d+1)),"task167_actual_counts");
        using(var s=File.Open(item.Physical,FileMode.Open,FileAccess.Read,FileShare.None))Require(s.Length==item.Expected.SourceBytes,"task167_source_closed");
        using(var m=File.Open(item.Physical+".meta",FileMode.Open,FileAccess.Read,FileShare.None))Require(m.Length==item.Expected.MetaBytes,"task167_meta_closed");
        Require(o.R>0 && o.P>0,"task167_timestamps");return o;
    }
    private static string Failure(Action action)
    {
        try { action(); } catch(IndexWorkerContractException e) { return e.Code; } catch(Exception e) { return e.GetType().FullName!; }
        throw new InvalidOperationException("task167_expected_failure_missing");
    }
    private static object Distribution(IEnumerable<long> v) { var a=v.Order().ToArray(); return new{count=a.Length,sum_ticks=a.Sum(),min_ticks=a[0],median_ticks=a[a.Length/2],p95_ticks=a[(int)Math.Ceiling(a.Length*.95)-1],max_ticks=a[^1]}; }
    private static void Write(string root,string name,object value)=>WorkerInputPreparationAttribution.Write(root,name,value);
    internal static int Run(ProjectServicePaths paths)
    {
        var evidence=Path.GetFullPath(Env("RESDB_PAIRED_PATH_EVIDENCE"));var runId=Path.GetFileName(paths.RunRoot);
        var source=Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256");var harness=Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256");var production=Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256");
        using var deadline=new CancellationTokenSource(TimeSpan.FromMilliseconds(Math.Max(1,long.Parse(Env("RESDB_PAIRED_PATH_REMAINING_MS"))-10000)));var token=deadline.Token;
        var specs=new List<WorkerInputPreparationAttribution.Input>();for(var g=0;g<6;g++)for(var i=0;i<Groups[g].Count;i++)specs.Add(Spec($"Assets/g{g}/"+string.Concat(Enumerable.Repeat("d/",Groups[g].Depth))+$"r{i:D4}.asset",g*1000+i+1));
        var inputHash=Hash(JsonSerializer.SerializeToUtf8Bytes(specs));
        var recipe=new{schema=Schema+"-recipe",run_id=runId,groups=Groups.Select((v,i)=>new{group=i,depth=v.Depth,count=v.Count}),files=specs,input_sha256=inputHash,body=Body,guid_recipe="167+ordinal:x29, ordinal=group*1000+file+1",order=new[]{"A1","B1","B2","A2"},warmup_rounds=1,measured_rounds=3};
        var recipeHash=Hash(JsonSerializer.SerializeToUtf8Bytes(recipe));
        var results=new List<Mechanism>();var cells=new List<object>();var observations=new List<long[]>();var measured=0;var warmups=0;var warmupCells=0;long mainStart=0,mainEnd=0;string? failure=null;
        void SaveMechanisms()=>Write(evidence,"mechanisms.json",new{schema=Schema+"-mechanisms",run_id=runId,source_snapshot_sha256=source,recipe_sha256=recipeHash,input_sha256=inputHash,results,real_os_permission="UNVERIFIED: no OS permission modification attempted; injected exceptions are functional evidence only"});
        void Save(bool complete)=>Write(evidence,"comparison.json",new{schema=Schema,complete,run_id=runId,source_snapshot_sha256=source,harness_build_sha256=harness,production_build_sha256=production,recipe_sha256=recipeHash,input_sha256=inputHash,mechanism_count=results.Count(v=>v.Passed),measured_cells=cells.Count,warmup_cells=warmupCells,measured_attempts=measured,warmup_attempts=warmups,cells,observations,observation_columns=new[]{"group","repetition","slot","resource_index","R_ticks","P_ticks","actual_common_ancestor_depth","file_exists","directory_exists","attributes"},main_started_stopwatch_ticks=mainStart,main_last_measurement_stopwatch_ticks=mainEnd,stopwatch_frequency=Stopwatch.Frequency,failure,claim="Generated warm serial preparation only; no production/parallel/Full Rebuild performance claim",timing="R resolves; P includes actual prepare, completion and disposal. Disjoint; R+P is combined. Object construction/exclusive reopen outside R/P. Counters and AsyncLocal scope included; no subtraction."});
        void Check(string name,Action action,string fact){action();results.Add(new(name,true,fact));SaveMechanisms();Console.WriteLine("TASK167_MECHANISM|"+name+"|PASS");}
        try
        {
            Require(runId=="task167-20261026-c" && Directory.Exists(evidence),"task167_binding");Write(evidence,"recipe.json",recipe);
            var definition=JsonSerializer.Deserialize<JsonElement>(File.ReadAllBytes(Path.Combine(evidence,"source-inputs.json")));
            Require(definition.GetProperty("source_snapshot_sha256").GetString()==source && HashFile(typeof(Program).Assembly.Location)==harness && HashFile(Path.Combine(evidence,"recipe.json"))==recipeHash,"task167_source_recipe_build");
            var root=Root(Path.Combine(paths.CreateCaseRoot("task167-mechanisms"),"Assets"));Directory.CreateDirectory(root.Binding.PhysicalRoot);var resolver=Resolver(paths,root);
            Item Fresh(int n)=>Make(root,Spec($"Assets/m{n}.asset",900000+n),token);
            var good=Fresh(0);Observation? a=null,b=null;
            Check("stable_ab",()=>{a=One(paths,resolver,good,false,token);b=One(paths,resolver,good,true,token);},"Same manifest/source/meta; actual real prepare and identity completion independently checked");
            Check("missing_source_meta",()=>{
                foreach(var meta in new[]{false,true}){
                    var item=Fresh(meta?1:2);var p=item.Physical+(meta?".meta":"");File.Delete(p);string? first=null;
                    foreach(var share in new[]{false,true}){
                        ShareAncestors=share;var o=new Observation();using(Measure(o))Require(resolver.Resolve(item.Record).SourcePath==item.Physical,"task167_missing_resolve");
                        var d=Depth(paths,item.Physical);Require(o.Attributes==(share?d+1:2*d+1),"task167_missing_exists_gate");
                        var code=Failure(()=>IndexWorkerProcess.PairedPrepareComplete(resolver,item.Record,item.Expected,new(){Physical=item.Physical},token).GetAwaiter().GetResult());
                        if(first==null)first=code;else Require(code==first,"task167_missing_failure_owner");
                    }
                }
            },"Deleted source/meta: resolver skips absent leaf attributes; identical actual downstream failure codes");
            Check("leaf_reparse",()=>{
                foreach(var meta in new[]{false,true})foreach(var share in new[]{false,true}){
                    var p=good.Physical+(meta?".meta":"");ShareAncestors=share;
                    AttributeProbe=x=>x==p?FileAttributes.ReparsePoint:File.GetAttributes(x);
                    try{Require(Failure(()=>resolver.Resolve(good.Record))=="source_reparse_boundary","task167_reparse_code");}finally{ResetProbes();}
                }
            },"Injected leaf attributes at reached real predicate; source/meta both structured reparse refusal");
            Check("root_escape",()=>{
                foreach(var share in new[]{false,true}){ShareAncestors=share;Require(Failure(()=>resolver.Resolve(good.Record with{LogicalPath="Assets/../escape.asset"}))=="source_path_escape","task167_escape");}
            },"Physical-root escape rejected before observation in both candidates");
            Check("exception_short_circuit",()=>{
                foreach(var share in new[]{false,true}){
                    ShareAncestors=share;var directoryLeafCalls=0;
                    DirectoryProbe=p=>{if(p==good.Physical)directoryLeafCalls++;return Directory.Exists(p);};
                    AttributeProbe=p=>p==good.Physical?throw new UnauthorizedAccessException("task167 controlled"):File.GetAttributes(p);
                    try{Require(Failure(()=>resolver.Resolve(good.Record))==typeof(UnauthorizedAccessException).FullName && directoryLeafCalls==0,"task167_short_circuit_exception");}finally{ResetProbes();}
                }
            },"Existing file bypasses Directory.Exists; injected GetAttributes UnauthorizedAccessException propagates unmodified; real OS permission UNVERIFIED");
            Check("actual_api_counts",()=>{Require(a!=null && b!=null && a.Depth==b.Depth && a.FileExists==2*(a.Depth+1) && b.FileExists==b.Depth+2 && a.DirectoryExists==2*a.Depth && b.DirectoryExists==b.Depth && a.Attributes==2*(a.Depth+1) && b.Attributes==b.Depth+2,"task167_independent_counts");},"Actual reached API counts vs independently computed physical ancestry, not requested added depth");
            Check("downstream_integrity_disposal",()=>{
                foreach(var share in new[]{false,true}){
                    var item=Fresh(share?3:4);var wrong=item with{Record=item.Record with{SourceFingerprint=item.Record.SourceFingerprint! with{Length=item.Expected.SourceBytes+1}}};ShareAncestors=share;
                    Require(Failure(()=>IndexWorkerProcess.PairedPrepareComplete(resolver,wrong.Record,wrong.Expected,new(){Physical=wrong.Physical},token).GetAwaiter().GetResult())=="manifest_source_drift","task167_length_guard");
                    One(paths,resolver,item,share,token);
                }
            },"Real expected-length drift refused; normal A/B strong meta identity, hashes, length, source completion, disposal and exclusive reopen checked");
            ResetProbes();Require(specs.Count==864 && specs.All(v=>v.SourceBytes<=4096 && v.MetaBytes<=4096) && specs.Sum(v=>(long)v.SourceBytes+v.MetaBytes)<=8*1024*1024,"task167_input_cap");
            mainStart=Stopwatch.GetTimestamp();var main=Root(Path.Combine(paths.CreateCaseRoot("task167-main"),"Assets"));Directory.CreateDirectory(main.Binding.PhysicalRoot);var mainResolver=Resolver(paths,main);
            for(var g=0;g<6;g++){
                var group=Groups[g];var items=specs.Where(v=>v.Logical.StartsWith($"Assets/g{g}/",StringComparison.Ordinal)).Select(v=>Make(main,v,token)).ToArray();
                for(var rep=0;rep<=3;rep++)for(var slot=0;slot<4;slot++){
                    var share=slot==1||slot==2;var current=new List<Observation>();var clock=Stopwatch.GetTimestamp();
                    for(var i=0;i<items.Length;i++){var o=One(paths,mainResolver,items[i],share,token);if(rep==0)warmups++;else{current.Add(o);measured++;observations.Add(new long[]{g,rep,slot,i,o.R,o.P,o.Depth,o.FileExists,o.DirectoryExists,o.Attributes});}}
                    var wall=Stopwatch.GetTimestamp()-clock;if(rep==0){warmupCells++;continue;}
                    cells.Add(new{group=g,depth=group.Depth,count=group.Count,repetition=rep,slot,variant=share?"B":"A",wall_ticks=wall,R=Distribution(current.Select(o=>o.R)),P=Distribution(current.Select(o=>o.P)),combined=Distribution(current.Select(o=>o.R+o.P))});
                    Console.WriteLine($"TASK167_CELL|{g}|{rep}|{slot}|PASS");
                }
                Save(false);
            }
            Require(cells.Count==72 && warmupCells==24 && measured==10368 && warmups==3456,"task167_final_counts");mainEnd=Stopwatch.GetTimestamp();token.ThrowIfCancellationRequested();Save(true);Console.WriteLine("TASK167_COMPLETE|72|10368|3456");return 0;
        }
        catch(Exception e){failure=e.ToString();mainEnd=mainStart==0?0:Stopwatch.GetTimestamp();SaveMechanisms();Save(false);Console.Error.WriteLine(e);return 1;}
        finally{ResetProbes();ShareAncestors=false;}
    }
}
#endif
