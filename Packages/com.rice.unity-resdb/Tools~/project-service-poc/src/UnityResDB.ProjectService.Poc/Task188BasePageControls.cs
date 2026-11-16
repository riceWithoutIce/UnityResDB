#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

internal static class Task188BasePageControls
{
    private const string Project = "11111111-1111-4111-8111-111111111111";
    private const string Epoch = "44444444-4444-4444-8444-444444444444";
    private const string Request = "77777777-7777-4777-8777-777777777777";
    private static readonly string Config = new('3',64);
    private const string Scope = "Assets/Pages";
    internal sealed record Resource(FormalBaseIdentity Identity,FormalBaseFact[] Facts);
    internal static int Run(ProjectServicePaths paths) => RunAsync(paths).GetAwaiter().GetResult();

    private static async Task<int> RunAsync(ProjectServicePaths paths)
    {
        var root=Path.Combine(paths.RunRoot,"task188-base-pages");paths.AssertOwned(root);Directory.CreateDirectory(root);
        using(File.Open(Path.Combine(root,"invocation.marker"),FileMode.CreateNew,FileAccess.Write)){}
        var groups=new List<string>();var cases=new List<object>();
        void Save(string name,object value)=>File.WriteAllText(Path.Combine(root,name),JsonSerializer.Serialize(value,new JsonSerializerOptions{WriteIndented=true})+"\n");
        void Need(bool ok,string code){if(!ok)throw new InvalidDataException(code);}
        void Reject(string label,Action action)
        {try{action();}catch(Exception e)when(e is InvalidDataException or FormalBaseQueryException or JsonException){cases.Add(new{label,rejected=true});return;}throw new InvalidDataException("not_rejected:"+label);}
        try
        {
            using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(180));var token=deadline.Token;
            var instance=FormalBaseCoverage.HashText("task188-"+Path.GetFileName(paths.RunRoot));
            var pathsInOrder=new[]{"A_%'材质.mat","a-low.mat","empty.anim","é.mat","\U00010000.mat","\uE000.mat"};
            var resources=pathsInOrder.Select((name,index)=>
            {
                var guid=(index+1).ToString("x32");var kind=name.EndsWith("anim",StringComparison.Ordinal)?"Animation":"Material";
                var identity=new FormalBaseIdentity(guid,Scope+"/"+name,new string('a',64),Epoch,kind=="Material"?"material-base-v1":"animation-base-v1","resdb-base-facts-v1","resdb-enrichment-facts-v1",kind);
                var target=new string('f',32);
                var facts=index<2?Enumerable.Range(0,index==0?4:1).Select(n=>new FormalBaseFact(guid,n,n==2?guid:n==3?"0000000000000000f000000000000000":target,"SerializedReference","unresolved",identity.LogicalPath,"unity_yaml_v1",0,21,2100000,false,"Material.slot["+n+"]",10+n,20,long.MaxValue-n,3)).ToArray():Array.Empty<FormalBaseFact>();
                return new Resource(identity,facts);
            }).ToArray();
            var publication=await Build(root,"g1",resources,instance,token);
            byte[] Call(string op,string? query=null,string? type=null,string? guid=null,int limit=50,string? cursor=null,bool fresh=false,FormalBaseQueryBudget? budget=null)=>
                FormalBasePageQueryService.Execute(Request,publication,Project,instance,Config,op,query,type,guid,limit,cursor,fresh,budget??new(token));
            FormalBaseWirePage Page(byte[] bytes)=>(FormalBaseWirePage)FormalBaseQueryCodec.Decode(bytes,new(token)).Result!;
            void Code(string label,byte[] bytes,string expected)
            {var value=FormalBaseQueryCodec.Decode(bytes,new(token));Need(!value.Ok&&value.Schema==FormalBaseQueryCodec.PageSchema&&value.Error!.Code==expected,"error:"+label);cases.Add(new{label,expected});}
            var pages=new List<FormalBaseWirePage>();string? cursor=null;
            do{var p=Page(Call("search_base",Scope,limit:2,cursor:cursor));pages.Add(p);cursor=p.NextCursor;}while(cursor!=null);
            var expectedOrder=resources.OrderBy(r=>Encoding.UTF8.GetBytes(r.Identity.LogicalPath),ByteOrder.Instance).Select(r=>r.Identity.ResourceGuid).ToArray();
            Need(pages.SelectMany(p=>p.Items).Select(i=>i.Identity.ResourceGuid).SequenceEqual(expectedOrder),"search_binary_keyset");
            Need(pages.All(p=>p.Items.All(i=>i.Fact==null)&&p.TargetInBase==null&&p.View=="stored_base_facts"),"search_shape");
            Need(Page(Call("search_base","_%'")).Items.Single().Identity==FormalBaseWireIdentity.From(resources[0].Identity),"literal_characters");
            Need(Page(Call("search_base","A_")).ReturnedCount==1&&Page(Call("search_base","a_")).ReturnedCount==0,"case_sensitive");
            Need(Page(Call("search_base",Scope,"Animation")).Items.Single().Identity.ResourceType=="Animation","type_filter");
            Need(Page(Call("search_base","no-match")).Items.Length==0,"empty_search");
            Save("search-pages.json",pages);groups.Add("search_literal_type_binary_keyset");
            var first=pages[0];Need(first.HasMore&&first.NextCursor!=null,"search_has_more");
            foreach(var bad in new[]{"",new string('a',4097),"%%%",first.NextCursor+"="})Code("bad_cursor",Call("search_base",Scope,limit:2,cursor:bad),"invalid_cursor");
            Code("query_change",Call("search_base","Pages",limit:2,cursor:first.NextCursor),"invalid_cursor");
            Code("limit_change",Call("search_base",Scope,limit:3,cursor:first.NextCursor),"invalid_cursor");
            Code("operation_change",Call("base_references",guid:new string('f',32),limit:2,cursor:first.NextCursor),"invalid_cursor");
            var decoded=FormalBasePageCursor.Decode(first.NextCursor!);
            string CursorBytes(string text)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(text)).TrimEnd('=').Replace('+','-').Replace('/','_');
            var rawCursor=JsonSerializer.SerializeToNode(decoded,new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.SnakeCaseLower})!.ToJsonString();
            Code("cursor_duplicate",Call("search_base",Scope,limit:2,cursor:CursorBytes(rawCursor.Replace("{","{\"version\":1,",StringComparison.Ordinal))),"invalid_cursor");
            var missingCursor=JsonNode.Parse(rawCursor)!.AsObject();missingCursor.Remove("last_guid");
            Code("cursor_missing",Call("search_base",Scope,limit:2,cursor:CursorBytes(missingCursor.ToJsonString())),"invalid_cursor");
            var extraCursor=JsonNode.Parse(rawCursor)!.AsObject();extraCursor["extra"]=1;
            Code("cursor_extra",Call("search_base",Scope,limit:2,cursor:CursorBytes(extraCursor.ToJsonString())),"invalid_cursor");
            Code("project_change",Call("search_base",Scope,limit:2,cursor:(decoded with{ProjectId="99999999-9999-4999-8999-999999999999"}).Encode()),"invalid_cursor");
            Code("generation_change",Call("search_base",Scope,limit:2,cursor:(decoded with{Generation="g2"}).Encode()),"generation_changed");
            foreach(var q in new[]{"", " ", "\0", new string('x',513),"\ud800"})Code("query_invalid",Call("search_base",q),"invalid_arguments");
            Code("type_invalid",Call("search_base",Scope,"Texture"),"invalid_arguments");Code("limit_invalid",Call("search_base",Scope,limit:201),"invalid_arguments");
            Code("freshness",Call("search_base",Scope,fresh:true),"freshness_required");groups.Add("cursor_context_and_arguments");
            var source=resources[0].Identity.ResourceGuid;
            var d1=Page(Call("base_dependencies",guid:source,limit:2));var d2=Page(Call("base_dependencies",guid:source,limit:2,cursor:d1.NextCursor));
            Need(d1.HasMore&&!d2.HasMore&&d1.Items.Concat(d2.Items).Select(i=>i.Fact!.Ordinal).SequenceEqual(new[]{0,1,2,3}),"dependencies_paging");
            Need(d1.Items.Concat(d2.Items).All(i=>i.Fact!.TargetState=="unresolved"&&i.Fact.SourcePath==i.Identity.LogicalPath),"facts_preserved");
            Need(Page(Call("base_dependencies",guid:resources[2].Identity.ResourceGuid)).ReturnedCount==0,"empty_dependencies");
            Code("outside_outgoing",Call("base_dependencies",guid:new string('f',32)),"resource_not_in_scope");
            var incoming=new List<FormalBaseWirePageItem>();cursor=null;
            do{var p=Page(Call("base_references",guid:new string('f',32),limit:1,cursor:cursor));Need(p.TargetInBase==false,"outside_incoming_allowed");incoming.AddRange(p.Items);cursor=p.NextCursor;}while(cursor!=null);
            Need(incoming.Count==3&&incoming.Select(i=>i.Identity.ResourceGuid+":"+i.Fact!.Ordinal).Distinct().Count()==3,"incoming_multiplicity");
            Need(Page(Call("base_references",guid:source)).Items.Single().Fact!.Ordinal==2,"internal_reference");
            var builtin=Page(Call("base_references",guid:"0000000000000000f000000000000000"));
            Need(builtin.TargetInBase==false&&builtin.Items.Single().Fact is {Ordinal:3,TargetState:"unresolved"},"builtin_reference_raw");
            Need(Page(Call("base_references",guid:new string('e',32))).ReturnedCount==0,"empty_outside_incoming");
            Save("dependencies-pages.json",new[]{d1,d2});Save("incoming-items.json",incoming);groups.Add("one_hop_raw_fact_multiplicity");
            var good=Call("search_base",Scope,limit:2);
            foreach(var mutate in new Action<JsonNode>[] { n=>n["schema"]="resdb-query-ipc-response-v2",n=>n["result"]!["returned_count"]=0,n=>n["result"]!["items"]![0]!["fact"]=JsonNode.Parse("{}") })
            {var node=JsonNode.Parse(good)!;mutate(node);Reject("response_mutation",()=>FormalBaseQueryCodec.Decode(Encoding.UTF8.GetBytes(node.ToJsonString()),new(token)));}
            var terminalSearch=Call("search_base",Scope);var terminalDependencies=Call("base_dependencies",guid:source);var terminalReferences=Call("base_references",guid:new string('f',32));
            foreach(var (label,bytes,left,right) in new[]{("search_terminal_binary_order",terminalSearch,4,5),("dependencies_terminal_ordinal_order",terminalDependencies,0,1),("references_terminal_ordinal_order",terminalReferences,0,1),("references_terminal_guid_order",terminalReferences,1,2)})
            {
                var terminal=Page(bytes);Need(!terminal.HasMore&&terminal.NextCursor==null&&terminal.Items.Length>right,"terminal_order_fixture:"+label);
                var node=JsonNode.Parse(bytes)!;var items=node["result"]!["items"]!.AsArray();var moved=items[left]!.DeepClone();items[left]=items[right]!.DeepClone();items[right]=moved;
                var rejected=false;try{FormalBaseQueryCodec.Decode(Encoding.UTF8.GetBytes(node.ToJsonString()),new(token));}catch(InvalidDataException error)when(error.Message=="base_wire_page_order"){rejected=true;}
                Need(rejected,"not_rejected:"+label);cases.Add(new{label,expected="base_wire_page_order"});
            }
            var longPage=Page(good);longPage=longPage with{Items=longPage.Items.Select(i=>i with{Identity=i.Identity with{LogicalPath=Scope+"/"+new string('x',3000)}}).ToArray(),HasMore=false,NextCursor=null};
            Reject("encoded_byte_budget",()=>FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.SuccessPage(Request,longPage),new(token,1024)));
            Code("time",Call("search_base",Scope,budget:new(token,milliseconds:0)),"query_budget_exceeded");
            using(var cancelled=new CancellationTokenSource()){cancelled.Cancel();var seen=false;try{Call("search_base",Scope,budget:new(cancelled.Token));}catch(OperationCanceledException){seen=true;}Need(seen,"caller_cancel");}
            foreach(var stage in new[]{"open","file_hash_chunk","logical_chunk","payload_row","encode_chunk"})
            {using var cancel=new CancellationTokenSource();var seen=0;var b=new FormalBaseQueryBudget(cancel.Token,observer:(s,_)=>{if(s==stage){seen++;cancel.Cancel();}});var stopped=false;try{Call("search_base",Scope,budget:b);}catch(OperationCanceledException){stopped=true;}Need(stopped&&seen==1,"cancel:"+stage);}
            groups.Add("codec_budget_cancel");
            var status=FormalBaseQueryCodec.Decode(FormalBaseQueryService.Status(Request,publication,Project,instance,Config,new(token)),new(token));
            Need(status.Schema==FormalBaseQueryCodec.Schema&&status.Result is FormalBaseWireStatus {Available:true},"v2_status_regression");
            var old=FormalBaseQueryCodec.Decode(FormalBaseQueryService.GetBase(Request,publication,Project,instance,Config,source,budget:new(token)),new(token));
            Need(old.Schema==FormalBaseQueryCodec.Schema&&old.Result is FormalBaseWireResource {Facts.Length:4},"v2_get_regression");groups.Add("v2_regression");
            Directory.CreateDirectory(Path.Combine(root,"transport"));
            var transportChecks=await Task188TransportControls.RunAsync(publication,new(Project,instance,Config),source,Path.Combine(root,"transport"),token);
            groups.Add("generated_transport_roundtrip");
            Save("receipt.json",new{status="PASS",run_id=Path.GetFileName(paths.RunRoot),source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),groups,cases,transport_checks=transportChecks,publication,project=Project,instance,config=Config,generated_resources=resources.Length,target_reads=0,target_writes=0,real_sample_reads=0});
            Console.WriteLine("TASK-188 Base pages: "+groups.Count+" groups PASS");return 0;
        }
        catch(Exception error){Save("STOP.json",new{status="STOP",groups,cases,error=error.ToString()});throw;}
    }

    private static async Task<string> Build(string root,string generation,Resource[] resources,string instance,CancellationToken token)
    {
        var dir=Path.Combine(root,"generated");Directory.CreateDirectory(dir);var db=Path.Combine(dir,"candidate.sqlite");
        var coverage=new FormalBaseCoverage(new[]{"Material","Animation"},new[]{Scope},Array.Empty<string>(),FormalBaseCoverage.HashStrings(new[]{Scope},"formal-roots-v1"),FormalBaseCoverage.HashStrings(Array.Empty<string>(),"formal-exclusions-v1"),
            FormalBaseCoverage.HashStrings(resources.OrderBy(r=>r.Identity.ResourceGuid,StringComparer.Ordinal).Select(r=>string.Join("|",r.Identity.ResourceGuid,r.Identity.LogicalPath,r.Identity.SourceHash,r.Identity.BuildEpoch,r.Identity.StrategyVersion,r.Identity.BaseSchemaVersion,r.Identity.EnrichmentSchemaVersion,r.Identity.ResourceType)),"formal-expected-v1"),resources.Length,resources.Length,0,"not_observed");
        var context=new FormalBaseWriteContext(Project,instance,Config,Epoch,coverage,resources.Select(r=>r.Identity).ToArray());
        var messages=new List<AggregatorMessage>();
        foreach(var r in resources){var i=r.Identity;messages.Add(new AssetIdentityAccepted(new(i.ResourceGuid,i.LogicalPath,i.ResourceType,AssetNodeKind.Structured,OutgoingCoverageKind.Structured,new string('8',64),i.SourceHash,SourceEvidenceKinds.ContentSha256V1,i.SourceHash,123)));}
        messages.Add(new CandidateCatalogCompleted(resources.Length,0,0,0));
        foreach(var r in resources)
        {
            var i=r.Identity;var attempt="page-"+i.ResourceGuid;messages.Add(new ProviderFileStarted(attempt,i.LogicalPath,i.ResourceGuid,"unity_yaml_v1","unity-yaml-extension-registry-v1"));
            var batchCount=0;var batchBytes=0;
            if(r.Facts.Length>0)
            {
                var batch=FactBatchInput.Create(0,r.Facts.Select(f=>new ReferenceFactInput(f.ResourceGuid,f.TargetGuid,ReferenceRelation.SerializedReference,new(f.SourcePath,f.Provider,new(f.DocumentIndex!.Value,f.DocumentClassId!.Value,f.DocumentAnchor!.Value,f.DocumentStripped!.Value),f.FieldPath,f.SourceLine,f.SourceColumn,f.TargetFileId,f.SerializedType,null))).ToArray());
                messages.Add(new FactBatchProduced(attempt,i.LogicalPath,batch));batchCount=1;batchBytes=batch.SerializedByteCount;
            }
            messages.Add(new ProviderFileCompleted(attempt,i.LogicalPath,batchCount,r.Facts.Length,batchBytes,new(1,123,0)));
            messages.Add(new FormalBaseResultMessage(new(i,"Complete",true),attempt,r.Facts.Length,0,0,null));messages.AddRange(r.Facts.Select(f=>new FormalBaseFactMessage(f)));
        }
        await using(var writer=new SingleWriterFactAggregator(db,new(128,8,new(16,65536),new(16,65536)),cancellationToken:token,formalBaseContext:context))
        {foreach(var message in messages)await writer.PublishAsync(message);await writer.CompleteAsync();}
        var publication=Path.Combine(dir,"publication");using(var store=FormalBaseSnapshotStore.OpenReadOnly(db,token))new ImmutableGenerationPublisher(root,publication).PublishFormalBase(store,generation,token);
        return publication;
    }

    private sealed class ByteOrder:IComparer<byte[]>
    {
        internal static ByteOrder Instance {get;}=new();
        public int Compare(byte[]? left,byte[]? right)=>left!.AsSpan().SequenceCompareTo(right!);
    }
}
#endif
