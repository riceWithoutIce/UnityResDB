namespace Rice.UnityResDB.ProjectService;

internal static class FormalBasePageQueryService
{
    internal static byte[] Execute(string requestId, string publication, string project, string instance,
        string config, string operation, string? query, string? resourceType, string? guid, int limit,
        string? cursor, bool requireFresh, FormalBaseQueryBudget? budget = null)
    {
        budget ??= new();
        try
        {
            budget.Check("request");
            if (requireFresh) throw new FormalBaseQueryException("freshness_required");
            if (operation is not ("search_base" or "base_dependencies" or "base_references"))
                throw new FormalBaseQueryException("invalid_arguments");
            if (limit is < 1 or > 200) throw new FormalBaseQueryException("invalid_arguments");
            using var activity = CancellationTokenSource.CreateLinkedTokenSource(budget.Token);
            activity.CancelAfter(Math.Max(1, budget.RemainingMilliseconds));
            using var session = FormalResourceBaseQuerySession.OpenActive(publication, project, instance, config, activity.Token, budget: budget);
            var page = session.QueryPage(operation, query, resourceType, guid, limit, cursor, activity.Token, budget);
            return FormalBaseQueryCodec.EncodePage(FormalBaseQueryCodec.SuccessPage(requestId, page), budget);
        }
        catch (OperationCanceledException) when (!budget.Token.IsCancellationRequested)
        { return Error(requestId, "query_budget_exceeded", budget); }
        catch (OperationCanceledException) { throw; }
        catch (KeyNotFoundException e) when (e.Message == "resource_not_in_scope")
        { return Error(requestId, "resource_not_in_scope", budget); }
        catch (FormalBaseQueryException e)
        { return Error(requestId, e.Code, budget); }
        catch (InvalidDataException)
        { return Error(requestId, "query_unavailable", budget); }
        catch (Microsoft.Data.Sqlite.SqliteException e) when (e.SqliteErrorCode == 9)
        { budget.Token.ThrowIfCancellationRequested(); return Error(requestId, "query_budget_exceeded", budget); }
        catch (Exception e) when (e is IOException or Microsoft.Data.Sqlite.SqliteException or System.Text.Json.JsonException)
        { return Error(requestId, "query_unavailable", budget); }
    }

    private static byte[] Error(string request, string code, FormalBaseQueryBudget original)
    {
        original.Token.ThrowIfCancellationRequested();
        return FormalBaseQueryCodec.EncodePage(FormalBaseQueryCodec.FailurePage(request, code), new(original.Token, original.ByteLimit));
    }
}
