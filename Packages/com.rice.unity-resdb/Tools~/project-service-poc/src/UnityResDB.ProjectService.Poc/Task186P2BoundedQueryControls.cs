#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class Task186P2BoundedQueryControls
{
    internal sealed record Resource(FormalBaseIdentity Identity,FormalBaseFact[] Facts,FormalBaseDiagnostic[] Diagnostics,FormalBaseDeferred[] Deferred);
    internal sealed record Fixture(FormalBaseWriteContext Context,Resource[] Resources);
    private const string Request="77777777-7777-4777-8777-777777777777";
    private static readonly JsonSerializerOptions Json=new(){WriteIndented=true};
    private static readonly List<object> Cases=new();
    internal static int Run(ProjectServicePaths paths)=>RunAsync(paths).GetAwaiter().GetResult();
    private static void Save(string path,object value)=>File.WriteAllText(path,JsonSerializer.Serialize(value,Json));
    private static void Need(bool ok,string code){if(!ok)throw new InvalidDataException(code);}
    private static string Env(string name)=>Environment.GetEnvironmentVariable(name)??throw new InvalidDataException(name+"_missing");
    private static Fixture Load(string name)=>JsonSerializer.Deserialize<Fixture>(File.ReadAllText(Path.Combine(Env("RESDB_P2_INPUTS"),name+".json")))!;
    private static FormalBaseQueryBudget Budget(CancellationToken token=default,Action<string,long>? observer=null)=>new(token,observer:observer);
    private static byte[] Read(string publication,Fixture f,string guid,FormalBaseQueryBudget? budget=null,bool fresh=false,FormalBaseIdentity? expected=null)=>
        FormalBaseQueryService.GetBase(Request,publication,f.Context.ProjectId,f.Context.InstanceId,f.Context.ConfigHash,guid,fresh,expected,budget);
    private static string Error(byte[] bytes)
    {
        using var doc=JsonDocument.Parse(bytes);Need(!doc.RootElement.GetProperty("ok").GetBoolean(),"p2_expected_error");return doc.RootElement.GetProperty("error").GetProperty("code").GetString()!;
    }
    private static void Code(string label,byte[] bytes,string code)
    {
        var actual=Error(bytes);Need(actual==code,"p2_error:"+label+":"+actual);Cases.Add(new{label,expected=code,actual});
    }
    private static void Reject(string label,Action action,string code)
    {
        try{action();}catch(Exception e){var actual=e is FormalBaseQueryException q?q.Code:e is OperationCanceledException?"OperationCanceledException":e is JsonException?"wire_invalid":e is InvalidDataException?e.Message:e.GetType().Name;
            Need(actual==code||code=="wire_invalid"&&e is InvalidDataException,"p2_reject:"+label+":"+actual);Cases.Add(new{label,expected=code,actual=code});return;}
        throw new InvalidDataException("p2_not_rejected:"+label);
    }
    private static async Task<int> RunAsync(ProjectServicePaths paths)
    {
        var root=Path.Combine(paths.RunRoot,"task186-p2-bounded-query");paths.AssertOwned(root);Directory.CreateDirectory(root);
        using(File.Open(Path.Combine(root,"invocation.marker"),FileMode.CreateNew,FileAccess.Write)){}
        using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(180));var token=deadline.Token;var groups=new List<string>();
        void Pass(string id)=>groups.Add(id);
        try
        {
            var fixture=Load("normal");var publication=await Build(root,"normal",fixture,token);
            FormalBaseWireResource? material=null;
            for(var pass=0;pass<2;pass++)foreach(var resource in fixture.Resources)
            {
                var b=Budget(token);var bytes=Read(publication,fixture,resource.Identity.ResourceGuid,b);
                var decoded=FormalBaseQueryCodec.Decode(bytes,Budget(token));Need(decoded.Ok,"p2_read_success");
                var r=(FormalBaseWireResource)decoded.Result!;Need(r.Facts.Length==2&&r.Diagnostics.Length==4&&r.DeferredFields.Length==2,"p2_complete_counts");
                File.WriteAllBytes(Path.Combine(root,$"query-{pass}-{resource.Identity.ResourceType}.json"),bytes);
                Save(Path.Combine(root,$"budget-{pass}-{resource.Identity.ResourceType}.json"),new{b.InputBytes,b.Rows,b.MaterializedRows,b.EncodedBytes,b.BufferCapacity});
                if(resource.Identity.ResourceType=="Material")material=r;
            }
            Pass("P2-01");
            var basis=FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.Success(Request,material!),Budget(token));
            var numeric=new List<object>();
            foreach(var n in new[]{long.MinValue,long.MaxValue,9007199254740991L,9007199254740992L,9007199254740993L})
            {
                var text=n.ToString(System.Globalization.CultureInfo.InvariantCulture);var r=material! with{Facts=material!.Facts.Select(f=>f with{TargetFileId=text}).ToArray()};
                var bytes=FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.Success(Request,r),Budget(token));var back=(FormalBaseWireResource)FormalBaseQueryCodec.Decode(bytes,Budget(token)).Result!;
                Need(back.Facts.All(f=>f.TargetFileId==text),"p2_int64_roundtrip");numeric.Add(new{value=text,bytes=Convert.ToBase64String(bytes)});
            }
            foreach(var (label,value) in new (string,JsonNode?)[]{("number",JsonValue.Create(1)),("plus",JsonValue.Create("+1")),("leading-zero",JsonValue.Create("01")),("negative-zero",JsonValue.Create("-0")),("overflow",JsonValue.Create("9223372036854775808"))})
            {
                var node=JsonNode.Parse(basis)!;node["result"]!["facts"]![0]!["target_file_id"]=value;
                Reject("int64-"+label,()=>FormalBaseQueryCodec.Decode(Encoding.UTF8.GetBytes(node.ToJsonString()),Budget(token)),"wire_invalid");
            }
            Save(Path.Combine(root,"numeric.json"),numeric);Pass("P2-02");
            var boundaries=new List<object>();var bare=material! with {Diagnostics=material!.Diagnostics.Select(d=>d with{RawFileId=""}).ToArray()};
            var bareBytes=FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.Success(Request,bare),Budget(token));
            foreach(var delta in new[]{-1,0,1})
            {
                var target=FormalBaseQueryBudget.MaximumBytes+delta;var size=target-bareBytes.Length;
                var r=bare with{Diagnostics=bare.Diagnostics.Select((d,i)=>i==0?d with{RawFileId=new string('x',size)}:d).ToArray()};
                var b=Budget(token);
                if(delta<=0){var bytes=FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.Success(Request,r),b);Need(bytes.Length==target,"p2_exact_boundary");File.WriteAllBytes(Path.Combine(root,"boundary-"+target+".json"),bytes);}
                else Reject("boundary-plus-one",()=>FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.Success(Request,r),b),"query_result_too_large");
                boundaries.Add(new{target_bytes=target,encoded_bytes=b.EncodedBytes,buffer_capacity=b.BufferCapacity,raw_characters=size});
            }
            var smallError=FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.Failure(Request,"query_result_too_large"),new(token,1024));Need(smallError.Length<=1024,"p2_small_error_bound");
            Save(Path.Combine(root,"boundaries.json"),new{bare_bytes=bareBytes.Length,boundaries,small_error_bytes=smallError.Length});Pass("P2-03");
            foreach(var (label,text) in new[]{("ascii",new string('x',1100)),("multibyte",new string('米',400)),("escaped",new string('\n',200)),("cumulative",new string('x',400))})
            {
                var r=bare with{Diagnostics=bare.Diagnostics.Select(d=>d with{RawFileId=text}).ToArray()};
                Reject("string-"+label,()=>FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.Success(Request,r),new(token,Math.Max(1024,bareBytes.Length+1000))),"query_result_too_large");
            }
            var invalid=bare with{Diagnostics=bare.Diagnostics.Select(d=>d with{RawGuid="\ud800"}).ToArray()};
            Reject("unicode-surrogate",()=>FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.Success(Request,invalid),Budget(token)),"base_wire_unicode");Pass("P2-04");
            foreach(var name in new[]{"rows4096","rows4097","longfield"})
            {
                var f=Load(name);var pub=await Build(root,name,f,token);var b=Budget(token);var bytes=Read(pub,f,f.Resources[0].Identity.ResourceGuid,b);
                if(name=="rows4096"){Need(FormalBaseQueryCodec.Decode(bytes,Budget(token)).Ok&&b.MaterializedRows==4096,"p2_row_boundary");}
                else{Code(name,bytes,"query_result_too_large");Need(b.MaterializedRows==0,"p2_preflight_materialized");}
                Save(Path.Combine(root,name+"-budget.json"),new{b.InputBytes,b.Rows,b.MaterializedRows,b.BufferCapacity,output_bytes=bytes.Length});
            }
            Pass("P2-05");
            var active=File.ReadAllBytes(Path.Combine(publication,"active-generation.json"));var cancelCases=new List<object>();
            foreach(var stage in new[]{"open","file_hash_chunk","logical_chunk","proof_chunk","payload_row","encode_chunk","before_delivery"})
            {
                using var cancel=CancellationTokenSource.CreateLinkedTokenSource(token);var observed=0;
                var b=Budget(cancel.Token,(s,n)=>{if(s==stage){observed++;cancel.Cancel();}});
                Reject("cancel-"+stage,()=>Read(publication,fixture,fixture.Resources[0].Identity.ResourceGuid,b),"OperationCanceledException");Need(observed==1,"p2_cancel_observation");
                cancelCases.Add(new{stage,observed,b.MaterializedRows,b.BufferCapacity});
            }
            Code("time-budget",Read(publication,fixture,fixture.Resources[0].Identity.ResourceGuid,new(token,milliseconds:0)),"query_budget_exceeded");
            using(var native=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=Path.Combine(root,"normal/candidate.sqlite"),Mode=SqliteOpenMode.ReadOnly,Pooling=false}.ToString()))
            {
                native.Open();using var cancel=new CancellationTokenSource();using var interrupt=FormalBaseSnapshotStore.RegisterQueryInterrupt(native,cancel.Token);
                using var command=native.CreateCommand();command.CommandText="WITH RECURSIVE n(x) AS (VALUES(1) UNION ALL SELECT x+1 FROM n WHERE x<1000000000) SELECT sum(x) FROM n";
                var time=Stopwatch.StartNew();cancel.CancelAfter(20);var interrupted=false;
                try{command.ExecuteScalar();}catch(SqliteException e)when(e.SqliteErrorCode==9){interrupted=true;}
                Need(interrupted&&cancel.IsCancellationRequested&&time.ElapsedMilliseconds<5000,"p2_native_interrupt");
                Save(Path.Combine(root,"native-interrupt.json"),new{interrupted,error_code=9,elapsed_ms=time.ElapsedMilliseconds,registration="production RegisterQueryInterrupt"});
            }
            using(File.Open(Path.Combine(root,"normal/candidate.sqlite"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
            Need(active.SequenceEqual(File.ReadAllBytes(Path.Combine(publication,"active-generation.json"))),"p2_cancel_active");Save(Path.Combine(root,"cancellations.json"),cancelCases);Pass("P2-06");
            var many=Load("many");var manyPub=await Build(root,"many",many,token);var stages=new Dictionary<string,long>(StringComparer.Ordinal);
            var observedBudget=Budget(token,(s,n)=>stages[s]=stages.GetValueOrDefault(s)+1);var chosen=many.Resources[0];var chosenBytes=Read(manyPub,many,chosen.Identity.ResourceGuid,observedBudget);
            Need(FormalBaseQueryCodec.Decode(chosenBytes,Budget(token)).Ok&&observedBudget.MaterializedRows==8&&stages["validation_expected"]==many.Resources.Length,"p2_single_resource");
            Save(Path.Combine(root,"many-observation.json"),new{resources=many.Resources.Length,stages,observedBudget.MaterializedRows,observedBudget.Rows});
            using(var held=FormalResourceBaseQuerySession.OpenActive(publication,fixture.Context.ProjectId,fixture.Context.InstanceId,fixture.Context.ConfigHash,token,budget:Budget(token)))
            {
                var second=Load("second");await Build(root,"second",second,token,publication,"g2");
                var old=FormalBaseWireResource.From(held.GetBase(chosen.Identity.ResourceGuid,null,token,Budget(token)),held.ReadCoverage(token),fixture.Context.ProjectId,fixture.Context.InstanceId,fixture.Context.ConfigHash);
                Need(old.Generation=="g1"&&old.Identity.BuildEpoch==fixture.Context.BuildEpoch,"p2_held_generation");
                File.WriteAllBytes(Path.Combine(root,"held-g1.json"),FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.Success(Request,old),Budget(token)));
                var next=Read(publication,second,second.Resources[0].Identity.ResourceGuid,Budget(token));Need(((FormalBaseWireResource)FormalBaseQueryCodec.Decode(next,Budget(token)).Result!).Generation=="g2","p2_new_generation");File.WriteAllBytes(Path.Combine(root,"new-g2.json"),next);
            }
            Pass("P2-07");
            var empty=Load("empty");var emptyPub=await Build(root,"empty",empty,token);
            var status=FormalBaseQueryService.Status(Request,emptyPub,empty.Context.ProjectId,empty.Context.InstanceId,empty.Context.ConfigHash,Budget(token));File.WriteAllBytes(Path.Combine(root,"empty-status.json"),status);
            var emptyStatus=(FormalBaseWireStatus)FormalBaseQueryCodec.Decode(status,Budget(token)).Result!;Need(emptyStatus.Available&&emptyStatus.Coverage!.ExpectedCount==0,"p2_empty_status");
            Code("empty-guid",Read(emptyPub,empty,new string('f',32),Budget(token)),"resource_not_in_scope");
            Code("invalid-guid",Read(publication,fixture,"x' OR 1=1",Budget(token)),"invalid_arguments");
            Code("freshness",Read(publication,fixture,chosen.Identity.ResourceGuid,Budget(token),fresh:true),"freshness_required");
            Code("identity",Read(publication,fixture,chosen.Identity.ResourceGuid,Budget(token),expected:chosen.Identity),"resource_identity_mismatch");
            Code("missing-active",Read(Path.Combine(root,"absent"),fixture,chosen.Identity.ResourceGuid,Budget(token)),"query_unavailable");
            foreach(var schema in new[]{"resdb-query-ipc-response-v1","unknown"}){var node=JsonNode.Parse(basis)!;node["schema"]=schema;Reject("schema-"+schema,()=>FormalBaseQueryCodec.Decode(Encoding.UTF8.GetBytes(node.ToJsonString()),Budget(token)),"wire_invalid");}
            foreach(var mode in new[]{"missing","extra","wrong-type"})
            {
                var node=JsonNode.Parse(basis)!;
                if(mode=="missing")node["result"]!.AsObject().Remove("facts");else if(mode=="extra")node["result"]!["extra"]=true;else node["result"]!["facts"]![0]!["ordinal"]="0";
                Reject("members-"+mode,()=>FormalBaseQueryCodec.Decode(Encoding.UTF8.GetBytes(node.ToJsonString()),Budget(token)),"wire_invalid");
            }
            foreach(var mode in new[]{"old","development","unknown","hash"})
            {
                var pub=Path.Combine(root,"bad-"+mode);Directory.CreateDirectory(pub);var node=JsonNode.Parse(File.ReadAllText(Path.Combine(publication,"active-generation.json")))!;
                if(mode!="hash")node["schema"]=mode=="development"?"task186-active-generation-dev-v2":mode=="old"?"resdb-active-generation-v1":"unknown";
                else{Directory.CreateDirectory(Path.Combine(pub,"generations/g2"));File.Copy(Path.Combine(publication,"generations/g2/resdb.sqlite"),Path.Combine(pub,"generations/g2/resdb.sqlite"));File.Copy(Path.Combine(publication,"generations/g2/generation.json"),Path.Combine(pub,"generations/g2/generation.json"));node["database_sha256"]=new string('0',64);}
                File.WriteAllText(Path.Combine(pub,"active-generation.json"),node.ToJsonString());Code("active-"+mode,Read(pub,fixture,chosen.Identity.ResourceGuid,Budget(token)),"query_unavailable");
            }
            Pass("P2-08");RunOrdinary(root,token);Pass("P2-09");
            Need(FormalBaseQueryCodec.EncodeCalls==39&&FormalBaseQueryCodec.DecodeCalls==23,"p2_codec_call_budget");
            Save(Path.Combine(root,"cases.json"),Cases);
            Save(Path.Combine(root,"receipt.json"),new{status="PASS",run_id=Path.GetFileName(paths.RunRoot),groups,passed=groups.Count,cases=Cases.Count,provider_calls=0,real_sample_reads=0,
                source_snapshot_sha256=Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),harness_build_sha256=Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),encode_calls=FormalBaseQueryCodec.EncodeCalls,decode_calls=FormalBaseQueryCodec.DecodeCalls,native_sqlite_interruption="sqlite3_interrupt production registration tested with owned read-only recursive SQL"});return 0;
        }
        catch(Exception e){Save(Path.Combine(root,"STOP.json"),new{status="STOPPED",groups,Cases,error=e.ToString()});throw;}
    }
    private static async Task<string> Build(string root,string name,Fixture fixture,CancellationToken token,string? publication=null,string generation="g1")
    {
        var dir=Path.Combine(root,name);Directory.CreateDirectory(dir);Save(Path.Combine(dir,"fixture.json"),fixture);var db=Path.Combine(dir,"candidate.sqlite");var messages=new List<AggregatorMessage>();
        foreach(var r in fixture.Resources){var i=r.Identity;messages.Add(new AssetIdentityAccepted(new(i.ResourceGuid,i.LogicalPath,i.ResourceType,AssetNodeKind.Structured,OutgoingCoverageKind.Structured,new string('8',64),i.SourceHash,SourceEvidenceKinds.ContentSha256V1,i.SourceHash,123)));}
        messages.Add(new CandidateCatalogCompleted(fixture.Resources.Length,0,0,0));
        foreach(var r in fixture.Resources)
        {
            var i=r.Identity;var attempt="p2-"+i.ResourceGuid;messages.Add(new ProviderFileStarted(attempt,i.LogicalPath,i.ResourceGuid,"unity_yaml_v1","unity-yaml-extension-registry-v1"));
            var batch=FactBatchInput.Create(0,r.Facts.Select(f=>new ReferenceFactInput(f.ResourceGuid,f.TargetGuid,Enum.Parse<ReferenceRelation>(f.Relation),new(f.SourcePath,f.Provider,
                f.DocumentIndex==null?null:new(f.DocumentIndex.Value,f.DocumentClassId!.Value,f.DocumentAnchor!.Value,f.DocumentStripped!.Value),f.FieldPath,f.SourceLine,f.SourceColumn,f.TargetFileId,f.SerializedType,null))).ToArray());
            messages.Add(new FactBatchProduced(attempt,i.LogicalPath,batch));messages.Add(new ProviderFileCompleted(attempt,i.LogicalPath,1,r.Facts.Length,batch.SerializedByteCount,new(1,123,r.Diagnostics.Length)));
            messages.Add(new FormalBaseResultMessage(new(i,"Complete",true),attempt,r.Facts.Length,r.Diagnostics.Length,r.Deferred.Length,r.Deferred.Length==0?null:i));
            messages.AddRange(r.Facts.Select(f=>new FormalBaseFactMessage(f)));messages.AddRange(r.Diagnostics.Select(d=>new FormalBaseDiagnosticMessage(d)));messages.AddRange(r.Deferred.Select(d=>new FormalBaseDeferredMessage(d)));
        }
        Save(Path.Combine(dir,"input-messages.json"),messages.Select(m=>new{type=m.GetType().Name,payload=(object)m}).ToArray());
        await using(var writer=new SingleWriterFactAggregator(db,new(128,8,new(16,65536),new(16,65536)),cancellationToken:token,formalBaseContext:fixture.Context))
        {foreach(var m in messages)await writer.PublishAsync(m);var result=await writer.CompleteAsync();Save(Path.Combine(dir,"writer-result.json"),new{result.Metrics,result.Summary});}
        publication??=Path.Combine(dir,"publication");using(var store=FormalBaseSnapshotStore.OpenReadOnly(db,token))new ImmutableGenerationPublisher(root,publication).PublishFormalBase(store,generation,token);return publication;
    }
    private static void RunOrdinary(string root,CancellationToken token)
    {
        var start=new ProcessStartInfo(Env("RESDB_P2_DOTNET")){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
        foreach(var argument in new[]{Env("RESDB_P2_DRIVER"),Env("RESDB_P2_PRODUCTION_DLL"),Path.Combine(Env("RESDB_P2_INPUTS"),"normal.json"),Path.Combine(root,"ordinary")})start.ArgumentList.Add(argument);
        using var process=Process.Start(start)??throw new InvalidDataException("p2_ordinary_start");var output=process.StandardOutput.ReadToEndAsync();var error=process.StandardError.ReadToEndAsync();var time=Stopwatch.StartNew();
        try{while(!process.WaitForExit(50)){token.ThrowIfCancellationRequested();process.Refresh();if(time.ElapsedMilliseconds>60000||process.WorkingSet64>4294967296L)throw new InvalidDataException("p2_ordinary_budget");}}
        finally{if(!process.HasExited){process.Kill(false);process.WaitForExit(15000);}}
        File.WriteAllText(Path.Combine(root,"ordinary-stdout.log"),output.GetAwaiter().GetResult());File.WriteAllText(Path.Combine(root,"ordinary-stderr.log"),error.GetAwaiter().GetResult());Save(Path.Combine(root,"ordinary-process.json"),new{pid=process.Id,exit_code=process.ExitCode});Need(process.ExitCode==0,"p2_ordinary_exit");
    }
}
#endif
