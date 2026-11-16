// External host for actual immutable packaged internals; no production test route.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;

internal static class FullQueryHost
{
    const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    const string NS = "Rice.UnityResDB.ProjectService.";
    static Assembly service;
    static object paths, oldReader;
    static string project, projectId, instance, config, publication;
    static FileStream pointer;
    static object SourceClosure(string runtime, string repository)
    {
        var documents=new List<object>();
        foreach(var dll in Directory.GetFiles(runtime,"UnityResDB.*.dll"))
        {
            using(var stream=File.OpenRead(dll))
            using(var pe=new PEReader(stream))
            {
                var entry=pe.ReadDebugDirectory().Single(e=>e.Type==DebugDirectoryEntryType.EmbeddedPortablePdb);
                using(var provider=pe.ReadEmbeddedPortablePdbDebugDirectoryData(entry))
                {
                    var metadata=provider.GetMetadataReader();
                    foreach(var handle in metadata.Documents)
                    {
                        var doc=metadata.GetDocument(handle);var name=metadata.GetString(doc.Name);
                        // Generated compiler files are part of the binary; hand-authored mapped sources must match now.
                        bool generated=name.Contains("/obj/") || name.Contains("\\obj\\") || name.StartsWith("/_/.codex-artifacts/",StringComparison.Ordinal);
                        if(generated){documents.Add(new{assembly=Path.GetFileName(dll),document=name,generated=true});continue;}
                        if(!name.StartsWith("/_/Packages/com.rice.unity-resdb/",StringComparison.Ordinal)) throw new InvalidDataException("unexpected_source_document:"+name);
                        if(metadata.GetGuid(doc.HashAlgorithm)!=new Guid("8829d00f-11b8-4213-878b-770e8597ac16"))throw new InvalidDataException("source_hash_algorithm");
                        var actual=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(repository,name.Substring(3))))).ToLowerInvariant();
                        var expected=Convert.ToHexString(metadata.GetBlobBytes(doc.Hash)).ToLowerInvariant();
                        if(actual!=expected)throw new InvalidDataException("packaged_source_drift:"+name);
                        documents.Add(new{assembly=Path.GetFileName(dll),document=name,generated=false,sha256=actual});
                    }
                }
            }
        }
        if(documents.Count<100)throw new InvalidDataException("source_closure_too_small");
        return new{status="PASS",basis="actual immutable DLL embedded portable PDB SHA256 document checksums",documents};
    }
    static Type T(string name) => service.GetType(NS + name, true);
    static object Get(object o, string n) => o.GetType().GetProperty(n, F).GetValue(o);
    static object New(string name, params object[] args) => Activator.CreateInstance(T(name), F, null, args, null);
    static object Call(Type t, object o, string n, params object[] args)
    {
        var m = t.GetMethods(F).Where(m => m.Name == n).Single(m => m.GetParameters().Length >= args.Length &&
            m.GetParameters().Skip(args.Length).All(p => p.HasDefaultValue) &&
            m.GetParameters().Take(args.Length).Select((p,i) => args[i] == null || p.ParameterType.IsInstanceOfType(args[i])).All(x => x));
        var full = args.Concat(m.GetParameters().Skip(args.Length).Select(p => p.DefaultValue)).ToArray();
        return m.Invoke(o, full);
    }
    static object C(string type, string method, params object[] a) => Call(T(type), null, method, a);
    static Array Typed(string name, IEnumerable<object> values)
    { var v = values.ToArray(); var a = Array.CreateInstance(T(name), v.Length); for(int i=0;i<v.Length;i++) a.SetValue(v[i],i); return a; }
    static object Prepare(JsonElement command)
    {
        var job = command.GetProperty("job").GetString();
        var roots = C("ProductionSourceRootResolver", "Resolve", project, new[] { "Assets/Refresh" });
        var values = ((IEnumerable)roots).Cast<object>().ToArray();
        var scope = New("ManifestScopeDescriptor", config, Typed("ManifestRootStamp", values.Select(v => Get(v,"Scope"))));
        var records = C("ProductionManifestScanner", "Enumerate", roots, New("ProductionExcludeMatcher", (object)new[] { "Assets/Refresh/skip" }), CancellationToken.None, true, null, false, null, null);
        var manifest = C("ReconcileManifestStore", "Publish", paths, Path.Combine((string)Get(paths,"ManifestJobsRoot"),job), scope,
            records, New("ManifestStoreOptions",New("ExternalSortOptions",16,4,262144)),null);
        var descriptor = Get(manifest,"Descriptor"); var descriptorPath = (string)Get(manifest,"DescriptorPath");
        var mode = Enum.Parse(T("ManifestReconcileMode"),"Full");
        var reasons = Typed("ManifestReconcileReason",new[] { Enum.Parse(T("ManifestReconcileReason"),"ManualFull") });
        var plan = New("ManifestReconcilePlan",mode,reasons,Array.Empty<string>(),Array.Empty<string>(),Array.Empty<string>());
        var receipt = New("IndexWorkerManifestReceipt", "resdb-index-worker-manifest-receipt-v1", C("ManifestInvariant","ComputeScopeHash",Get(descriptor,"Scope")),
            C("ManifestReconcilePlanner","ComputePlanHash",plan), C("IndexWorkerProtocol","ComputeSha256",descriptorPath),Get(descriptor,"RecordCount"),Get(descriptor,"IndexedRecordCount"),true,null);
        var limits = New("IndexWorkerLimits",1,16,4,1,65536,16,65536,67108864L,33554432L,1073741824L,0L,0,30000,0L,0L,1073741824L,60000,60000,0,50,5000,0);
        var attempt = C("IndexWorkerPreviewProfileComposer","Compose",C("IndexWorkerParallelSettingsDocument","CreateDefault",projectId));
        var request = New("IndexWorkerRequest","resdb-index-worker-request-v5",job,command.GetProperty("generation").GetString(),descriptorPath,plan,receipt,
            Typed("IndexWorkerSourceRoot", values.Select(v => Get(v,"Binding"))),attempt,C("ProductionExecutionProfileSnapshot","CreatePoc",limits),true);
        var handoff = New("IndexWorkerFormalBaseHandoff",projectId,instance,config,command.GetProperty("epoch").GetString(),new[]{"Material","Animation"},new[]{"Assets/Refresh"},new[]{"Assets/Refresh/skip"},Get(receipt,"DescriptorSha256"),Get(receipt,"ScopeHash"));
        request.GetType().GetProperty("FormalBase").SetValue(request,handoff);
        request.GetType().GetProperty("WorkerLaunchId").SetValue(request,Guid.NewGuid().ToString("D"));
        Call(request.GetType(),request,"Validate",paths,false);
        C("IndexWorkerProtocol","WriteRequest",paths,request);
        return new { request, manifest, worker=New("IndexWorkerPaths",paths,job) };
    }
    static object Execute(JsonElement cmd)
    {
        string op=cmd.GetProperty("op").GetString();
        string Text(string key) => cmd.TryGetProperty(key,out var v) && v.ValueKind!=JsonValueKind.Null ? v.GetString() : null;
        object Budget() => New("FormalBaseQueryBudget",CancellationToken.None,8388608,4096,10000,null);
        object Decode(object bytes)
        {
            C("FormalBaseQueryCodec","Decode",bytes,Budget());
            return JsonDocument.Parse((byte[])bytes).RootElement.Clone();
        }
        switch(op)
        {
            case "prepare": return Prepare(cmd);
            case "status": return Decode(C("FormalBaseQueryService","Status",Guid.NewGuid().ToString("D"),publication,projectId,instance,config,Budget()));
            case "get": return Decode(C("FormalBaseQueryService","GetBase",Guid.NewGuid().ToString("D"),publication,projectId,instance,config,Text("guid"),false,null,Budget()));
            case "page": return Decode(C("FormalBasePageQueryService","Execute",Guid.NewGuid().ToString("D"),publication,projectId,instance,config,
                Text("operation"),Text("query"),null,Text("guid"),cmd.GetProperty("limit").GetInt32(),Text("cursor"),false,Budget()));
            case "open-reader":
                oldReader=C("FormalResourceBaseQuerySession","OpenActive",publication,projectId,instance,config,CancellationToken.None,4096L,null);
                return Get(oldReader,"Generation");
            case "old-get": return Call(oldReader.GetType(),oldReader,"GetBase",Text("guid"),null,CancellationToken.None,null);
            case "close-reader": ((IDisposable)oldReader).Dispose();oldReader=null;return true;
            case "hold-pointer": pointer=new FileStream(Path.Combine(publication,"active-generation.json"),FileMode.Open,FileAccess.Read,FileShare.Read);return true;
            case "release-pointer": pointer.Dispose();pointer=null;return true;
            case "locks-free":
                var worker=New("IndexWorkerPaths",paths,"probe");
                using(var file=new FileStream((string)Get(worker,"WorkerLockPath"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)) { }
                return true;
            default: throw new ArgumentException("unknown external host operation");
        }
    }
    public static int Main(string[] a)
    {
        try
        {
            if(a[0]=="source-closure"){Console.WriteLine(JsonSerializer.Serialize(SourceClosure(a[1],a[2])));return 0;}
            var assembly=Path.GetFullPath(a[0]);
            AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=> { var p=Path.Combine(Path.GetDirectoryName(assembly),new AssemblyName(e.Name).Name+".dll");return File.Exists(p)?Assembly.LoadFrom(p):null; };
            // Load SQLite's real bundled native provider from the immutable runtime directory.
            Environment.SetEnvironmentVariable("PATH",Path.GetDirectoryName(assembly)+Path.PathSeparator+Environment.GetEnvironmentVariable("PATH"));
            service=Assembly.LoadFrom(assembly);project=Path.GetFullPath(a[1]);projectId=a[2];instance=a[3];config=a[4];
            paths=New("ProjectServicePaths",project,"b");publication=(string)Get(paths,"PublicationRoot");
            using(var process=Process.GetCurrentProcess()) Console.WriteLine(JsonSerializer.Serialize(new {ready=true,pid=process.Id,start_utc_ticks=process.StartTime.ToUniversalTime().Ticks,assembly=service.Location,publication}));
            string line;
            while((line=Console.ReadLine())!=null)
            {
                if(line=="exit")return 0;
                try { using(var document=JsonDocument.Parse(line)) Console.WriteLine(JsonSerializer.Serialize(new {value=Execute(document.RootElement)})); }
                catch(Exception e)
                { while(e is TargetInvocationException && e.InnerException!=null)e=e.InnerException;
                    Console.WriteLine(JsonSerializer.Serialize(new {error=e.GetType().FullName,message=e.Message,code=e.GetType().GetProperty("Code",F)?.GetValue(e),detail=e.ToString()})); }
                Console.Out.Flush();
            }
            return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e);return 10;}
        finally {pointer?.Dispose();(oldReader as IDisposable)?.Dispose();}
    }
}
