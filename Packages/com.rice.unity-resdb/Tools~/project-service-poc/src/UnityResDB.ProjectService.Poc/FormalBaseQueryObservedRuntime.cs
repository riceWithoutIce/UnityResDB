using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

public static partial class ProjectServiceRuntime
{
    public static JsonElement ReadFormalBaseObservedResponse(byte[] bytes,string requestId,
        string operation,string project,string instance,string config,string? guid=null,bool requireFresh=false)
    {
        var observed=ReadObserved(bytes,requestId,requireFresh);
        var legacy=FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.Success(requestId,observed.Data),new());
        _=ReadFormalBaseResponse(legacy,requestId,operation,project,instance,config,guid);
        return Result(bytes);
    }

    public static JsonElement ReadFormalBaseObservedPageResponse(byte[] bytes,string requestId,
        string operation,string project,string instance,string config,string? query=null,
        string? resourceType=null,string? guid=null,int limit=50,string? cursor=null,bool requireFresh=false)
    {
        var observed=ReadObserved(bytes,requestId,requireFresh);
        if(observed.Data is not FormalBaseWirePage page)throw new InvalidDataException("formal_base_observed_page_payload");
        var legacy=FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.SuccessPage(requestId,page),new());
        _=ReadFormalBasePageResponse(legacy,requestId,operation,project,instance,config,query,resourceType,guid,limit,cursor);
        return Result(bytes);
    }

    private static FormalBaseWireObserved ReadObserved(byte[] bytes,string requestId,bool requireFresh)
    {
        var envelope=FormalBaseQueryCodec.Decode(bytes,new());
        if(envelope.Schema!=FormalBaseQueryCodec.ObservedSchema||envelope.RequestId!=requestId)
            throw new InvalidDataException("formal_base_observed_response_request_mismatch");
        if(!envelope.Ok)throw new FormalBaseRemoteException(envelope.Error!.Code,envelope.Error.Message);
        if(envelope.Result is not FormalBaseWireObserved result||requireFresh&&result.Freshness.State!="fresh")
            throw new InvalidDataException("formal_base_observed_response_proof");
        return result;
    }

    private static JsonElement Result(byte[] bytes)
    {
        using var document=JsonDocument.Parse(bytes);
        return document.RootElement.GetProperty("result").Clone();
    }
}
