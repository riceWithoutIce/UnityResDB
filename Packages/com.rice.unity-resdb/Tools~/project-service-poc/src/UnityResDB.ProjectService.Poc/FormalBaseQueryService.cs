using System.Text.Json;
using Microsoft.Data.Sqlite;
using Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class FormalBaseQueryService
{
    internal static byte[] GetBase(string requestId,string publication,string project,string instance,string config,string guid,
        bool requireFresh=false,FormalBaseIdentity? expected=null,FormalBaseQueryBudget? budget=null)
    {
        budget??=new();
        using var activity=CancellationTokenSource.CreateLinkedTokenSource(budget.Token);activity.CancelAfter(budget.RemainingMilliseconds);
        try
        {
            budget.Check("request");
            if(guid.Length!=32||!Guid.TryParseExact(guid,"N",out var parsed)||parsed.ToString("N")!=guid)throw new FormalBaseQueryException("invalid_arguments");
            if(expected!=null)
            {
                try{expected.Validate();FormalBaseValidation.RequireRunIdentity(project,instance,config,expected.BuildEpoch);
                    if(!FormalBaseCoverage.IsSha(expected.SourceHash)||expected.ResourceGuid.ToLowerInvariant()!=expected.ResourceGuid)throw new InvalidDataException();}
                catch(InvalidDataException){throw new FormalBaseQueryException("invalid_arguments");}
            }
            if(requireFresh)throw new FormalBaseQueryException("freshness_required");
            using var session=FormalResourceBaseQuerySession.OpenActive(publication,project,instance,config,activity.Token,budget:budget);
            var resource=session.GetBase(guid,expected,activity.Token,budget);var coverage=session.ReadCoverage(activity.Token);
            var response=FormalBaseWireResource.From(resource,coverage,project,instance,config);
            return FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.Success(requestId,response),budget);
        }
        catch(OperationCanceledException)when(!budget.Token.IsCancellationRequested){return Error(requestId,"query_budget_exceeded",budget);}
        catch(OperationCanceledException){throw;}
        catch(SqliteException e)when(e.SqliteErrorCode==9){budget.Token.ThrowIfCancellationRequested();return Error(requestId,"query_budget_exceeded",budget);}
        catch(FormalBaseQueryException e){return Error(requestId,e.Code,budget);}
        catch(KeyNotFoundException e)when(e.Message=="resource_not_in_scope"){return Error(requestId,"resource_not_in_scope",budget);}
        catch(InvalidDataException e)when(e.Message=="resource_identity_mismatch"){return Error(requestId,"resource_identity_mismatch",budget);}
        catch(Exception e)when(e is InvalidDataException or SqliteException or IOException or JsonException){return Error(requestId,"query_unavailable",budget);}
    }
    internal static byte[] Status(string requestId,string publication,string project,string instance,string config,FormalBaseQueryBudget? budget=null)
    {
        budget??=new();string? generation=null;FormalBaseWireCoverage? coverage=null;var reason="base_available";
        using var activity=CancellationTokenSource.CreateLinkedTokenSource(budget.Token);activity.CancelAfter(budget.RemainingMilliseconds);
        try
        {
            budget.Check("request");using var session=FormalResourceBaseQuerySession.OpenActive(publication,project,instance,config,activity.Token,budget:budget);
            generation=session.Generation;coverage=FormalBaseWireCoverage.From(session.ReadCoverage(activity.Token));
        }
        catch(OperationCanceledException)when(!budget.Token.IsCancellationRequested){return Error(requestId,"query_budget_exceeded",budget);}
        catch(OperationCanceledException){throw;}
        catch(SqliteException e)when(e.SqliteErrorCode==9){budget.Token.ThrowIfCancellationRequested();return Error(requestId,"query_budget_exceeded",budget);}
        catch(FormalBaseQueryException e){return Error(requestId,e.Code,budget);}
        catch(Exception e)when(e is InvalidDataException or SqliteException or IOException or JsonException)
        {
            reason=FormalBaseScopeHandover.IsRetained(publication,project,instance,config,activity.Token)?"scope_baseline_required":
                e is InvalidDataException d&&d.Message=="formal_base_active_missing"?"no_published_base":
                e is InvalidDataException x&&x.Message.Contains("schema",StringComparison.Ordinal)?"incompatible_published_base":"invalid_published_base";
        }
        var available=coverage!=null;
        try{return FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.Success(requestId,new FormalBaseWireStatus("resdb-resource-base-status-v1","BaseOnly",project,instance,config,available,reason,
            new[]{"Material","Animation"},available?"published":"unavailable",generation,coverage,"not_observed")),budget);}
        catch(FormalBaseQueryException e){return Error(requestId,e.Code,budget);}
    }
    private static byte[] Error(string request,string code,FormalBaseQueryBudget original)
    {
        original.Token.ThrowIfCancellationRequested();
        // Error delivery has a fixed small shape and does not resume expired work.
        return FormalBaseQueryCodec.Encode(FormalBaseQueryCodec.Failure(request,code),new(original.Token,original.ByteLimit));
    }
}
