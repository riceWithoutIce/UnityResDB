#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

// Query/codec controls inject only observation snapshots. The published fixture is built by the
// ordinary worker upstream; production capture/application controls are a separate evidence class.
internal static class Task189FreshQueryControls
{
    internal static async Task<int> RunAsync(string publication,ExternalQueryWireIdentity identity,
        string coveredGuid,string evidenceRoot,CancellationToken token)
    {
        Directory.CreateDirectory(evidenceRoot);
        var cases=new List<string>();
        void Need(bool value,string label){if(!value)throw new InvalidDataException("task189_query_"+label);cases.Add(label);}
        const string id="77777777-7777-4777-8777-777777777777";
        using var reader=FormalResourceBaseQuerySession.OpenActive(publication,identity.ProjectId,identity.InstanceId,identity.ConfigHash,token);
        var generation=reader.Generation;
        FormalBaseObservationSnapshot Snapshot(string state="fresh",string reason="caught_up",long observed=0,long applied=0,
            string key="stable",bool online=true,string? appliedGeneration=null)=>new(state,reason,
                "11111111-1111-4111-8111-111111111111","22222222-2222-4222-8222-222222222222",
                "33333333-3333-4333-8333-333333333333",observed,applied,appliedGeneration??generation,new string('a',64),key,online);
        var snapshot=Snapshot();var captureCount=0;var changeAfterRead=false;
        FormalBaseObservationSnapshot Capture(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();captureCount++;
            return changeAfterRead&&captureCount%2==0?snapshot with { StableKey="changed" }:snapshot;
        }
        await using var dispatcher=new FormalBaseQueryDispatcher(identity,publication,
            new(ObserveFreshness:Capture));
        await using var broker=new ExternalQueryPipeBroker(identity,dispatcher);
        var client=new FormalBaseQueryPipeClient(identity);
        foreach(var operation in new[]{"status","get_base","search_base","base_dependencies","base_references"})
        {
            var response=operation is "status" or "get_base"
                ?await client.CallObservedAsync(operation,operation=="status"?null:coveredGuid,true,token:token)
                :await client.CallObservedPageAsync(operation,query:operation=="search_base"?"Assets/":null,
                    guid:operation=="search_base"?null:coveredGuid,limit:1,requireFresh:true,token:token);
            var result=operation is "status" or "get_base"
                ?ProjectServiceRuntime.ReadFormalBaseObservedResponse(response.Bytes,response.RequestId,operation,
                    identity.ProjectId,identity.InstanceId,identity.ConfigHash,operation=="status"?null:coveredGuid,true)
                :ProjectServiceRuntime.ReadFormalBaseObservedPageResponse(response.Bytes,response.RequestId,operation,
                    identity.ProjectId,identity.InstanceId,identity.ConfigHash,query:operation=="search_base"?"Assets/":null,
                    guid:operation=="search_base"?null:coveredGuid,limit:1,requireFresh:true);
            Need(result.GetProperty("freshness").GetProperty("state").GetString()=="fresh","five-ops-"+operation);
            File.WriteAllBytes(Path.Combine(evidenceRoot,operation+"-fresh.json"),response.Bytes);
        }
        var request=new FormalBaseWireRequest(id,identity,"get_base",true,coveredGuid,null,null,4);
        async Task<FormalBaseQueryEnvelope> Call(bool fresh=true)=>FormalBaseQueryCodec.Decode(
            await dispatcher.ExecuteAsync(request with { RequireFresh=fresh },token),new(token));
        snapshot=Snapshot("pending","changes_pending",2,1,"pending");
        Need((await Call()).Error?.Code=="freshness_required","pending-rejects-fresh");
        Need((await Call(false)).Result is FormalBaseWireObserved { Freshness.State:"pending" },"pending-readable");
        snapshot=Snapshot(online:false);
        Need((await Call()).Error?.Code=="freshness_required","offline-rejects-fresh");
        snapshot=Snapshot(appliedGeneration:"44444444-4444-4444-8444-444444444444");
        Need((await Call()).Error?.Code=="freshness_required","wrong-generation-rejects");
        snapshot=Snapshot();changeAfterRead=true;captureCount=0;
        Need((await Call()).Error?.Code=="freshness_required","a-b-change-rejects");
        captureCount=0;
        Need((await Call(false)).Result is FormalBaseWireObserved { Freshness.Reason:"query_state_changed" },"a-b-change-readable");
        changeAfterRead=false;
        foreach(var version in new[]{2,3})
        {
            var legacy=version==2?request with { Version=2 }:request with { Version=3,Operation="base_dependencies",Page=new(null,null,coveredGuid,1,null) };
            var result=FormalBaseQueryCodec.Decode(await dispatcher.ExecuteAsync(legacy,token),new(token));
            Need(result.Error?.Code=="freshness_required"&&result.Schema==(version==2?FormalBaseQueryCodec.Schema:FormalBaseQueryCodec.PageSchema),"legacy-fresh-rejection-v"+version);
        }
        await using(var unobserved=new FormalBaseQueryDispatcher(identity,publication))
        {
            var result=FormalBaseQueryCodec.Decode(await unobserved.ExecuteAsync(request with { RequireFresh=false },token),new(token));
            Need(result.Result is FormalBaseWireObserved { Freshness.State:"not_observed" },"no-observer-unobserved");
        }
        var good=await dispatcher.ExecuteAsync(request,token);
        foreach(var label in new[]{"unknown-wrapper","unknown-proof","missing-proof","duplicate-proof","wrong-data-generation","bad-watermark","overflow-watermark","false-fresh","wrong-basis","old-envelope"})
        {
            var changed=JsonNode.Parse(good)!.AsObject();
            switch(label)
            {
                case "unknown-wrapper":changed["result"]!["extra"]=1;break;
                case "unknown-proof":changed["result"]!["freshness"]!["extra"]=1;break;
                case "missing-proof":changed["result"]!.AsObject().Remove("freshness");break;
                case "wrong-data-generation":changed["result"]!["freshness"]!["selected_generation"]="44444444-4444-4444-8444-444444444444";break;
                case "bad-watermark":changed["result"]!["freshness"]!["applied_watermark"]=-1;break;
                case "overflow-watermark":changed["result"]!["freshness"]!["observed_watermark"]=100001;changed["result"]!["freshness"]!["applied_watermark"]=100001;break;
                case "false-fresh":changed["result"]!["freshness"]!["observed_watermark"]=1;break;
                case "wrong-basis":changed["result"]!["freshness"]!["basis"]="filesystem";break;
                case "old-envelope":changed["schema"]=FormalBaseQueryCodec.Schema;break;
            }
            var bytes=Encoding.UTF8.GetBytes(changed.ToJsonString());
            if(label=="duplicate-proof")bytes=Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes).Replace("\"basis\":\"unity_import_callbacks\"","\"basis\":\"unity_import_callbacks\",\"basis\":\"unity_import_callbacks\"",StringComparison.Ordinal));
            var rejected=false;
            try{_=FormalBaseQueryCodec.Decode(bytes,new(token));}
            catch(Exception e)when(e is InvalidDataException or JsonException or InvalidOperationException or KeyNotFoundException){rejected=true;}
            Need(rejected,"strict-"+label);
        }
        var canonical=FormalBaseQueryWireProtocol.Canonical(JsonSerializer.SerializeToElement(new{
            schema=FormalBaseQueryWireProtocol.ObservedRequestSchema,request_id=id,project_id=identity.ProjectId,
            instance_id=identity.InstanceId,config_hash=identity.ConfigHash,operation="status",require_fresh=true,requests=Array.Empty<object>()}));
        Need(FormalBaseQueryWireProtocol.Admit(canonical).Request is { Version:4,Operation:"status" },"v4-admission");
        File.WriteAllText(Path.Combine(evidenceRoot,"query-controls.json"),JsonSerializer.Serialize(new{
            schema="task189-query-controls-v1",evidence_class="actual-pipe-with-injected-observation-snapshots",cases},new JsonSerializerOptions{WriteIndented=true}));
        return cases.Count;
    }
}
#endif
