using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

internal static class FormalBaseQueryObservedService
{
    private sealed record Observation(FormalBaseObservationSnapshot? Snapshot, string? ActiveHash,
        string? ActiveGeneration, bool Stable);

    internal static byte[] Execute(FormalBaseWireRequest request, string publication,
        Func<CancellationToken,FormalBaseObservationSnapshot>? capture, FormalBaseQueryBudget budget)
    {
        using var activity=CancellationTokenSource.CreateLinkedTokenSource(budget.Token);
        activity.CancelAfter(Math.Max(1,budget.RemainingMilliseconds));
        try
        {
            budget.Check("observed_before");
            var before=Capture(publication,capture,budget);
            var identity=request.Identity;
            FormalResourceBaseQuerySession? session=null;
            IFormalBaseQueryPayload data;
            try
            {
                try
                {
                    session=FormalResourceBaseQuerySession.OpenActive(publication,identity.ProjectId,
                        identity.InstanceId,identity.ConfigHash,activity.Token,budget:budget);
                }
                catch(Exception e) when(request.Operation=="status" && e is InvalidDataException or IOException or JsonException or SqliteException)
                {
                    if(e is SqliteException { SqliteErrorCode:9 })throw new FormalBaseQueryException("query_budget_exceeded");
                    var reason=FormalBaseScopeHandover.IsRetained(publication,identity.ProjectId,identity.InstanceId,identity.ConfigHash,activity.Token)?"scope_baseline_required":
                        e is InvalidDataException { Message:"formal_base_active_missing" }?"no_published_base":
                        e is InvalidDataException invalid&&invalid.Message.Contains("schema",StringComparison.Ordinal)?"incompatible_published_base":"invalid_published_base";
                    data=new FormalBaseWireStatus("resdb-resource-base-status-v1","BaseOnly",identity.ProjectId,
                        identity.InstanceId,identity.ConfigHash,false,reason,new[]{"Material","Animation"},"unavailable",null,null,"not_observed");
                    return Finish(data,null);
                }
                if(request.Operation=="status")
                    data=new FormalBaseWireStatus("resdb-resource-base-status-v1","BaseOnly",identity.ProjectId,
                        identity.InstanceId,identity.ConfigHash,true,"base_available",new[]{"Material","Animation"},"published",
                        session.Generation,FormalBaseWireCoverage.From(session.ReadCoverage(activity.Token)),"not_observed");
                else if(request.Operation=="get_base")
                {
                    var expected=request.ExpectedIdentity is {} e?new FormalBaseIdentity(e.ResourceGuid,e.LogicalPath,e.SourceHash,
                        e.BuildEpoch,e.StrategyVersion,e.BaseSchemaVersion,e.EnrichmentSchemaVersion,e.ResourceType):null;
                    if(expected!=null)
                    {
                        try { expected.Validate();FormalBaseValidation.RequireRunIdentity(identity.ProjectId,identity.InstanceId,identity.ConfigHash,expected.BuildEpoch); }
                        catch(InvalidDataException) { throw new FormalBaseQueryException("invalid_arguments"); }
                    }
                    data=FormalBaseWireResource.From(session.GetBase(request.Guid!,expected,activity.Token,budget),
                        session.ReadCoverage(activity.Token),identity.ProjectId,identity.InstanceId,identity.ConfigHash);
                }
                else
                {
                    var page=request.Page!;
                    data=session.QueryPage(request.Operation,page.Query,page.ResourceType,page.Guid,page.Limit,page.Cursor,activity.Token,budget);
                }
                return Finish(data,session.Generation);
            }
            finally { session?.Dispose(); }

            byte[] Finish(IFormalBaseQueryPayload data,string? generation)
            {
                budget.Check("observed_after");
                var after=Capture(publication,capture,budget);
                var proof=Proof(identity,generation,before,after,data is FormalBaseWireStatus { Reason:"scope_baseline_required" });
                if(request.RequireFresh && proof.State!="fresh")throw new FormalBaseQueryException("freshness_required");
                return FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.SuccessObserved(request.RequestId,
                    new("resdb-resource-base-observed-v1",data,proof)),budget);
            }
        }
        catch(OperationCanceledException)when(!budget.Token.IsCancellationRequested){return Error("query_budget_exceeded");}
        catch(OperationCanceledException){throw;}
        catch(SqliteException e)when(e.SqliteErrorCode==9){budget.Token.ThrowIfCancellationRequested();return Error("query_budget_exceeded");}
        catch(FormalBaseQueryException e){return Error(e.Code);}
        catch(KeyNotFoundException e)when(e.Message=="resource_not_in_scope"){return Error("resource_not_in_scope");}
        catch(InvalidDataException e)when(e.Message=="resource_identity_mismatch"){return Error("resource_identity_mismatch");}
        catch(Exception e)when(e is InvalidDataException or SqliteException or IOException or JsonException){return Error("query_unavailable");}

        byte[] Error(string code)
        {
            budget.Token.ThrowIfCancellationRequested();
            return FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.FailureObserved(request.RequestId,code),new(budget.Token,budget.ByteLimit));
        }
    }

    private static Observation Capture(string publication,Func<CancellationToken,FormalBaseObservationSnapshot>? capture,FormalBaseQueryBudget budget)
    {
        try
        {
            var first=Active(publication,budget);
            var snapshot=capture?.Invoke(budget.Token);
            var second=Active(publication,budget);
            return new(snapshot,second.Hash,second.Generation,first==second);
        }
        catch(Exception e)when(e is IOException or InvalidDataException or JsonException)
        { return new(null,null,null,false); }
    }

    private static (string? Hash,string? Generation) Active(string publication,FormalBaseQueryBudget budget)
    {
        budget.Check("observation_active");
        var path=Path.Combine(publication,"active-generation.json");
        if(!File.Exists(path))return(null,null);
        PublicationPath.RequireNoReparsePoints(path,Path.GetFullPath(publication),"formal Base active observation");
        using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete);
        if(stream.Length>ImmutableGenerationPublisher.MaximumControlBytes)throw new InvalidDataException("formal_base_control_too_large");
        var bytes=new byte[checked((int)stream.Length)];stream.ReadExactly(bytes);
        using var doc=JsonDocument.Parse(bytes);
        return(Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),doc.RootElement.GetProperty("generation").GetString());
    }

    private static FormalBaseWireFreshness Proof(ExternalQueryWireIdentity identity,string? generation,Observation a,Observation b,bool retainedBaseline)
    {
        FormalBaseWireFreshness Empty(string state,string reason)=>FormalBaseWireFreshness.Empty(identity,generation,state,reason);
        if(!a.Stable||!b.Stable||a.ActiveHash!=b.ActiveHash||a.ActiveGeneration!=b.ActiveGeneration||
            !retainedBaseline&&(a.ActiveGeneration!=generation||b.ActiveGeneration!=generation))
            return Empty("unavailable","query_state_changed");
        var before=a.Snapshot;var after=b.Snapshot;
        if(before==null&&after==null)return Empty("not_observed","not_observed");
        if(before==null||after==null||before.StableKey!=after.StableKey||before.State!=after.State||before.Reason!=after.Reason)
            return Empty("unavailable","query_state_changed");
        if(after.State=="not_observed")return Empty("not_observed","not_observed");
        if(after.State=="unavailable")
        {
            if(after.Reason=="baseline_required" && before.Online && after.Online)
                return Empty("unavailable","baseline_required") with { ProducerSessionId=after.ProducerSessionId,
                    ProducerEpoch=after.ProducerEpoch,QueueEpoch=after.QueueEpoch };
            return Empty("unavailable",after.Reason is "producer_unavailable" or "observation_gap" or "applied_binding_invalid"?after.Reason:"producer_unavailable");
        }
        if(!before.Online||!after.Online)return Empty("unavailable","producer_unavailable");
        if(generation==null||after.AppliedGeneration!=generation)return Empty("unavailable","applied_binding_invalid");
        return new("resdb-formal-base-freshness-v1","unity_import_callbacks",after.State,after.Reason,
            identity.ProjectId,identity.InstanceId,identity.ConfigHash,generation,after.ProducerSessionId,
            after.ProducerEpoch,after.QueueEpoch,after.ObservedWatermark,after.AppliedWatermark,
            after.AppliedGeneration,after.AppliedReceiptSha256);
    }
}
