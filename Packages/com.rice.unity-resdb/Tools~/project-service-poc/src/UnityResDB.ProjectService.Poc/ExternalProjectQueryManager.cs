using System.Diagnostics;
using System.Text.Json;
using Aggregator = Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ExternalQueryManagerOptions(
    int MaximumQueuedCalls,
    TimeSpan QueueWaitBudget,
    TimeSpan ActiveDatabaseBudget,
    TimeSpan ArtificialDispatchDelay)
{
    public static ExternalQueryManagerOptions Default { get; } = new(
        32,
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(10),
        TimeSpan.Zero);

    public void Validate()
    {
        if (MaximumQueuedCalls < 1 || QueueWaitBudget <= TimeSpan.Zero ||
            ActiveDatabaseBudget <= TimeSpan.Zero || ArtificialDispatchDelay < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ExternalQueryManagerOptions),
                "External Query Manager limits must be positive and bounded.");
        }
    }
}

internal sealed record ExternalQueryManagerMetrics(
    int ProcessId,
    long AdmittedCalls,
    long CompletedCalls,
    long BusyRejections,
    long CancelledCalls,
    long BudgetExceededCalls,
    long FullValidationCount,
    long SessionOpenCount,
    int QueueDepth,
    int QueueHighWaterMark,
    int ActiveDatabaseCalls,
    int MaximumActiveDatabaseCalls,
    int ActiveConnections,
    int MaximumActiveConnections);

internal sealed record ExternalGenerationObservation(
    Aggregator.GenerationControlDocument? Active,
    string? UnavailableReason);

internal interface IExternalGenerationQueryBackend
{
    ExternalGenerationObservation Observe();

    ExternalGenerationQuerySession Open(
        Aggregator.GenerationControlDocument active,
        CancellationToken cancellationToken);
}

internal sealed class PublishedExternalGenerationQueryBackend : IExternalGenerationQueryBackend
{
    private readonly ExternalQueryWireIdentity identity;
    private readonly Aggregator.ImmutableGenerationPublisher publisher;

    public PublishedExternalGenerationQueryBackend(
        ExternalQueryWireIdentity identity,
        string ownedRoot,
        string publicationRoot)
    {
        this.identity = (identity ?? throw new ArgumentNullException(nameof(identity))).Validate();
        publisher = new Aggregator.ImmutableGenerationPublisher(ownedRoot, publicationRoot);
    }

    public ExternalGenerationObservation Observe()
    {
        try
        {
            var active = publisher.ObserveActiveControl();
            return new ExternalGenerationObservation(
                active,
                active == null ? "active_generation_missing" : null);
        }
        catch (Exception error) when (IsExpectedReadFailure(error))
        {
            return new ExternalGenerationObservation(null, "active_generation_invalid");
        }
    }

    public ExternalGenerationQuerySession Open(
        Aggregator.GenerationControlDocument active,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(active);
        var published = publisher.ReadActiveForQuery(cancellationToken) ??
            throw new InvalidDataException("Active external generation disappeared.");
        var metaCoverage = published.ControlSchema ==
            Aggregator.GenerationControlDocument.MetaCoverageActiveSchema;
        var actual = new Aggregator.GenerationControlDocument(
            published.ControlSchema,
            published.Generation,
            Aggregator.GenerationControlDocument.ExpectedDatabaseFile,
            published.StagingSchema,
            Aggregator.AggregatorDatabase.FactSchema,
            published.CoverageSchema,
            published.CandidateStatus,
            published.LogicalContentSha256,
            published.DatabaseSha256,
            published.DatabaseBytes,
            metaCoverage ? published.ConflictedMetaSkippedCount : null,
            metaCoverage ? published.ConflictedMetaPaths : null,
            metaCoverage ? published.ConflictedMetaPathsTruncated : null,
            metaCoverage ? published.MetaProjectionOverflowSkippedCount : null,
            metaCoverage ? published.MetaProjectionOverflowPaths : null,
            metaCoverage ? published.MetaProjectionOverflowPathsTruncated : null);
        if (!Aggregator.GenerationControlDocument.HasSameContent(actual, active))
        {
            throw new InvalidDataException("Active external generation changed during validation.");
        }

        return ExternalGenerationQuerySession.Open(identity, published, cancellationToken);
    }

    internal static bool IsExpectedReadFailure(Exception error)
    {
        return error is ArgumentException or
            Aggregator.AggregatorContractException or
            Aggregator.PublicationContractException or
            InvalidDataException or
            InvalidOperationException or
            IOException or
            Microsoft.Data.Sqlite.SqliteException or
            UnauthorizedAccessException;
    }
}

internal sealed class ExternalProjectQueryManager : IDisposable, IAsyncDisposable
{
    private readonly object sync = new();
    private readonly ExternalQueryWireIdentity identity;
    private readonly IExternalGenerationQueryBackend backend;
    private readonly IExternalQueryFreshnessSource freshnessSource;
    private readonly ExternalQueryManagerOptions options;
    private readonly LinkedList<WorkItem> queue = new();
    private readonly SemaphoreSlim queueSignal = new(0);
    private readonly CancellationTokenSource stopping = new();
    private readonly Task worker;
    private ExternalGenerationQuerySession? session;
    private Aggregator.GenerationControlDocument? sessionRevision;
    private bool disposed;
    private long admittedCalls;
    private long completedCalls;
    private long busyRejections;
    private long cancelledCalls;
    private long budgetExceededCalls;
    private long fullValidationCount;
    private long sessionOpenCount;
    private int queueDepth;
    private int queueHighWaterMark;
    private int activeDatabaseCalls;
    private int maximumActiveDatabaseCalls;
    private int activeConnections;
    private int maximumActiveConnections;

    public ExternalProjectQueryManager(
        ExternalQueryWireIdentity identity,
        string ownedRoot,
        string publicationRoot,
        IExternalQueryFreshnessSource freshnessSource,
        ExternalQueryManagerOptions? options = null)
        : this(
            identity,
            new PublishedExternalGenerationQueryBackend(identity, ownedRoot, publicationRoot),
            freshnessSource,
            options ?? ExternalQueryManagerOptions.Default)
    {
    }

    internal ExternalProjectQueryManager(
        ExternalQueryWireIdentity identity,
        IExternalGenerationQueryBackend backend,
        IExternalQueryFreshnessSource freshnessSource,
        ExternalQueryManagerOptions options)
    {
        this.identity = (identity ?? throw new ArgumentNullException(nameof(identity))).Validate();
        this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
        this.freshnessSource = freshnessSource ?? throw new ArgumentNullException(
            nameof(freshnessSource));
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        options.Validate();
        worker = Task.Run(WorkerLoopAsync);
    }

    public Task<JsonElement> ExecuteAsync(
        ExternalQueryWireRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Identity != identity)
        {
            return Task.FromException<JsonElement>(new ExternalQueryException(
                ExternalQueryErrorCodes.InvalidArguments,
                "Query request does not match the active project service."));
        }

        return Enqueue(token => ExecuteCore(request, token), cancellationToken);
    }

    public ExternalQueryManagerMetrics CaptureMetrics()
    {
        return new ExternalQueryManagerMetrics(
            Environment.ProcessId,
            Interlocked.Read(ref admittedCalls),
            Interlocked.Read(ref completedCalls),
            Interlocked.Read(ref busyRejections),
            Interlocked.Read(ref cancelledCalls),
            Interlocked.Read(ref budgetExceededCalls),
            Interlocked.Read(ref fullValidationCount),
            Interlocked.Read(ref sessionOpenCount),
            Volatile.Read(ref queueDepth),
            Volatile.Read(ref queueHighWaterMark),
            Volatile.Read(ref activeDatabaseCalls),
            Volatile.Read(ref maximumActiveDatabaseCalls),
            Volatile.Read(ref activeConnections),
            Volatile.Read(ref maximumActiveConnections));
    }

    public async ValueTask DisposeAsync()
    {
        List<WorkItem> abandoned;
        lock (sync)
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            abandoned = queue.ToList();
            queue.Clear();
            Volatile.Write(ref queueDepth, 0);
            foreach (var item in abandoned)
            {
                item.Node = null;
            }
        }

        foreach (var item in abandoned)
        {
            item.DisposeQueueWait();
            item.Completion.TrySetException(
                new ObjectDisposedException(nameof(ExternalProjectQueryManager)));
        }

        stopping.Cancel();
        queueSignal.Release();
        try
        {
            await worker.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
        }

        DropSession();
        stopping.Dispose();
        queueSignal.Dispose();
    }

    public void Dispose()
    {
        DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    private JsonElement ExecuteCore(
        ExternalQueryWireRequest request,
        CancellationToken cancellationToken)
    {
        if (options.ArtificialDispatchDelay > TimeSpan.Zero)
        {
            Task.Delay(options.ArtificialDispatchDelay, cancellationToken)
                .GetAwaiter()
                .GetResult();
        }

        var observation = backend.Observe();
        var freshness = freshnessSource.Observe().Validate();
        if (request.Operation == ExternalQueryOperations.Status && observation.Active == null)
        {
            DropSession();
            return ExternalQueryDispatcher.StatusUnavailable(
                identity,
                freshness,
                observation.UnavailableReason ?? "active_generation_invalid",
                CaptureMetrics());
        }

        if (observation.Active == null)
        {
            DropSession();
            throw QueryUnavailable();
        }

        if (request.RequireFresh && !freshness.IsFresh)
        {
            throw new ExternalQueryException(
                ExternalQueryErrorCodes.FreshnessRequired,
                "The selected query revision is not fresh.");
        }

        var selected = SelectSession(cancellationToken, observation);
        if (selected == null)
        {
            throw QueryUnavailable();
        }

        return ExternalQueryDispatcher.Execute(
            selected,
            freshness,
            request,
            CaptureMetrics(),
            cancellationToken);
    }

    private Task<JsonElement> Enqueue(
        Func<CancellationToken, JsonElement> action,
        CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<JsonElement>(cancellationToken);
        }

        var item = new WorkItem(action, cancellationToken);
        lock (sync)
        {
            if (disposed)
            {
                return Task.FromException<JsonElement>(
                    new ObjectDisposedException(nameof(ExternalProjectQueryManager)));
            }

            if (queue.Count >= options.MaximumQueuedCalls)
            {
                Interlocked.Increment(ref busyRejections);
                return Task.FromException<JsonElement>(ServerBusy());
            }

            item.Node = queue.AddLast(item);
            Volatile.Write(ref queueDepth, queue.Count);
            UpdateMaximum(ref queueHighWaterMark, queue.Count);
            item.QueueTimer = new Timer(
                static state =>
                {
                    var callback = (QueueCallback)state!;
                    callback.Manager.ExpireQueued(callback.Item);
                },
                new QueueCallback(this, item),
                options.QueueWaitBudget,
                Timeout.InfiniteTimeSpan);
            item.CancellationRegistration = cancellationToken.Register(
                static state =>
                {
                    var callback = (QueueCallback)state!;
                    callback.Manager.CancelQueued(callback.Item);
                },
                new QueueCallback(this, item));
            Interlocked.Increment(ref admittedCalls);
        }

        queueSignal.Release();
        return item.Completion.Task;
    }

    private async Task WorkerLoopAsync()
    {
        while (!stopping.IsCancellationRequested)
        {
            await queueSignal.WaitAsync(stopping.Token).ConfigureAwait(false);
            WorkItem? item = null;
            lock (sync)
            {
                if (queue.First != null)
                {
                    item = queue.First.Value;
                    queue.RemoveFirst();
                    item.Node = null;
                    Volatile.Write(ref queueDepth, queue.Count);
                }
            }

            if (item == null)
            {
                continue;
            }

            item.DisposeQueueWait();
            Execute(item);
        }
    }

    private void Execute(WorkItem item)
    {
        if (item.CallerToken.IsCancellationRequested)
        {
            Interlocked.Increment(ref cancelledCalls);
            item.Completion.TrySetCanceled(item.CallerToken);
            item.DisposeCancellation();
            return;
        }

        using var budget = CancellationTokenSource.CreateLinkedTokenSource(
            stopping.Token,
            item.CallerToken);
        budget.CancelAfter(options.ActiveDatabaseBudget);
        var active = Interlocked.Increment(ref activeDatabaseCalls);
        UpdateMaximum(ref maximumActiveDatabaseCalls, active);
        try
        {
            var result = item.Action(budget.Token);
            if (item.CallerToken.IsCancellationRequested)
            {
                throw new OperationCanceledException(item.CallerToken);
            }

            if (budget.IsCancellationRequested)
            {
                throw QueryBudgetExceeded();
            }

            item.Completion.TrySetResult(result);
            Interlocked.Increment(ref completedCalls);
        }
        catch (OperationCanceledException) when (item.CallerToken.IsCancellationRequested)
        {
            Interlocked.Increment(ref cancelledCalls);
            item.Completion.TrySetCanceled(item.CallerToken);
        }
        catch (OperationCanceledException) when (
            budget.IsCancellationRequested && !stopping.IsCancellationRequested)
        {
            Interlocked.Increment(ref budgetExceededCalls);
            item.Completion.TrySetException(QueryBudgetExceeded());
        }
        catch (ExternalQueryException error)
        {
            if (error.Code == ExternalQueryErrorCodes.QueryBudgetExceeded)
            {
                Interlocked.Increment(ref budgetExceededCalls);
            }

            item.Completion.TrySetException(error);
        }
        catch (Exception error) when (PublishedExternalGenerationQueryBackend.IsExpectedReadFailure(error))
        {
            item.Completion.TrySetException(new ExternalQueryException(
                ExternalQueryErrorCodes.QueryFailed,
                "The query could not be completed.",
                error));
        }
        catch (Exception error)
        {
            item.Completion.TrySetException(error);
        }
        finally
        {
            Interlocked.Decrement(ref activeDatabaseCalls);
            item.DisposeCancellation();
        }
    }

    private ExternalGenerationQuerySession? SelectSession(
        CancellationToken cancellationToken,
        ExternalGenerationObservation initialObservation)
    {
        var observation = initialObservation;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (observation.Active == null)
            {
                DropSession();
                return null;
            }

            if (session != null && sessionRevision != null &&
                Aggregator.GenerationControlDocument.HasSameContent(
                    sessionRevision, observation.Active))
            {
                return session;
            }

            DropSession();
            ExternalGenerationQuerySession? candidate = null;
            try
            {
                candidate = backend.Open(observation.Active, cancellationToken);
                Interlocked.Increment(ref fullValidationCount);
                Interlocked.Increment(ref sessionOpenCount);
                var current = backend.Observe();
                if (current.Active == null)
                {
                    candidate.Dispose();
                    return null;
                }

                if (!Aggregator.GenerationControlDocument.HasSameContent(
                        current.Active, observation.Active))
                {
                    candidate.Dispose();
                    observation = current;
                    continue;
                }

                session = candidate;
                sessionRevision = current.Active;
                candidate = null;
                var connections = Interlocked.Increment(ref activeConnections);
                UpdateMaximum(ref maximumActiveConnections, connections);
                return session;
            }
            catch (OperationCanceledException)
            {
                candidate?.Dispose();
                throw;
            }
            catch (Exception error) when (
                PublishedExternalGenerationQueryBackend.IsExpectedReadFailure(error))
            {
                candidate?.Dispose();
                DropSession();
                return null;
            }
        }
    }

    private void DropSession()
    {
        if (session != null)
        {
            session.Dispose();
            session = null;
            sessionRevision = null;
            Interlocked.Decrement(ref activeConnections);
        }
    }

    private void ExpireQueued(WorkItem item)
    {
        if (!RemoveQueued(item))
        {
            return;
        }

        Interlocked.Increment(ref busyRejections);
        item.Completion.TrySetException(ServerBusy());
        item.DisposeCancellation();
    }

    private void CancelQueued(WorkItem item)
    {
        if (!RemoveQueued(item))
        {
            return;
        }

        Interlocked.Increment(ref cancelledCalls);
        item.Completion.TrySetCanceled(item.CallerToken);
        item.DisposeQueueWait();
    }

    private bool RemoveQueued(WorkItem item)
    {
        lock (sync)
        {
            if (item.Node?.List != queue)
            {
                return false;
            }

            queue.Remove(item.Node);
            item.Node = null;
            Volatile.Write(ref queueDepth, queue.Count);
            return true;
        }
    }

    private static void UpdateMaximum(ref int target, int value)
    {
        while (true)
        {
            var current = Volatile.Read(ref target);
            if (value <= current || Interlocked.CompareExchange(ref target, value, current) == current)
            {
                return;
            }
        }
    }

    private static ExternalQueryException QueryUnavailable()
    {
        return new ExternalQueryException(
            ExternalQueryErrorCodes.QueryUnavailable,
            "No validated external query generation is available.");
    }

    private static ExternalQueryException ServerBusy()
    {
        return new ExternalQueryException(
            ExternalQueryErrorCodes.ServerBusy,
            "The project Query Manager queue is full or its wait budget expired.");
    }

    private static ExternalQueryException QueryBudgetExceeded()
    {
        return new ExternalQueryException(
            ExternalQueryErrorCodes.QueryBudgetExceeded,
            "The query exceeded its bounded database work budget.");
    }

    private sealed class WorkItem
    {
        private Timer? queueTimer;

        public WorkItem(
            Func<CancellationToken, JsonElement> action,
            CancellationToken callerToken)
        {
            Action = action;
            CallerToken = callerToken;
            Completion = new TaskCompletionSource<JsonElement>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        }

        public Func<CancellationToken, JsonElement> Action { get; }

        public CancellationToken CallerToken { get; }

        public TaskCompletionSource<JsonElement> Completion { get; }

        public LinkedListNode<WorkItem>? Node { get; set; }

        public Timer? QueueTimer
        {
            set => queueTimer = value;
        }

        public CancellationTokenRegistration CancellationRegistration { get; set; }

        public void DisposeQueueWait()
        {
            Interlocked.Exchange(ref queueTimer, null)?.Dispose();
        }

        public void DisposeCancellation()
        {
            CancellationRegistration.Dispose();
        }
    }

    private sealed record QueueCallback(ExternalProjectQueryManager Manager, WorkItem Item);
}

internal static class ExternalQueryDispatcher
{
    private const int MaximumPagedResultBudget = 200;

    public static JsonElement Execute(
        ExternalGenerationQuerySession session,
        ExternalQueryFreshness freshness,
        ExternalQueryWireRequest request,
        ExternalQueryManagerMetrics metrics,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(freshness);
        ArgumentNullException.ThrowIfNull(request);
        return request.Operation switch
        {
            ExternalQueryOperations.Status => Status(session, freshness, metrics),
            ExternalQueryOperations.Search => Search(session, freshness, request, cancellationToken),
            ExternalQueryOperations.Get => Get(session, freshness, request, cancellationToken),
            ExternalQueryOperations.Dependencies => Graph(
                session,
                freshness,
                request,
                references: false,
                cancellationToken),
            ExternalQueryOperations.References => Graph(
                session,
                freshness,
                request,
                references: true,
                cancellationToken),
            _ => throw InvalidArguments()
        };
    }

    public static JsonElement StatusUnavailable(
        ExternalQueryWireIdentity identity,
        ExternalQueryFreshness freshness,
        string reason,
        ExternalQueryManagerMetrics metrics)
    {
        return ExternalQueryWireProtocol.SerializeToElement(new
        {
            query_schema_version = 1,
            project_id = identity.ProjectId,
            instance_id = identity.InstanceId,
            config_hash = identity.ConfigHash,
            available = false,
            generation = (string?)null,
            candidate_status = (string?)null,
            analysis_complete = false,
            freshness = freshness.Value,
            freshness_reasons = freshness.Reasons,
            unavailable_reason = reason,
            query_manager = metrics
        });
    }

    private static JsonElement Status(
        ExternalGenerationQuerySession session,
        ExternalQueryFreshness freshness,
        ExternalQueryManagerMetrics metrics)
    {
        var context = session.Context;
        if (context.QuerySchemaVersion == 3)
        {
            RequireV3Freshness(freshness);
            return ExternalQueryWireProtocol.SerializeToElement(new
            {
                query_schema_version = context.QuerySchemaVersion,
                project_id = context.ProjectId,
                instance_id = context.InstanceId,
                config_hash = context.ConfigHash,
                available = true,
                generation = context.Generation,
                candidate_status = context.CandidateStatus,
                coverage_policy = context.CoveragePolicyIdentity,
                analysis_complete = context.AnalysisComplete,
                incomplete_reasons = context.IncompleteReasons,
                freshness = freshness.Value,
                freshness_reasons = freshness.Reasons,
                unity_update_state = freshness.UnityUpdateState,
                conflicted_meta_skipped_count = context.ConflictedMetaSkippedCount,
                conflicted_meta_paths = context.ConflictedMetaPaths,
                conflicted_meta_paths_truncated = context.ConflictedMetaPathsTruncated,
                meta_projection_overflow_skipped_count = context.MetaProjectionOverflowSkippedCount,
                meta_projection_overflow_paths = context.MetaProjectionOverflowPaths,
                meta_projection_overflow_paths_truncated = context.MetaProjectionOverflowPathsTruncated,
                unity_observed_watermark = freshness.UnityObservedWatermark,
                unity_applied_watermark = freshness.UnityAppliedWatermark,
                unavailable_reason = (string?)null,
                asset_count = context.AssetCount,
                evidence_count = context.EvidenceCount,
                edge_count = context.EdgeCount,
                query_manager = metrics
            });
        }

        if (context.QuerySchemaVersion == 2)
        {
            return ExternalQueryWireProtocol.SerializeToElement(new
            {
                query_schema_version = context.QuerySchemaVersion,
                project_id = context.ProjectId,
                instance_id = context.InstanceId,
                config_hash = context.ConfigHash,
                available = true,
                generation = context.Generation,
                candidate_status = context.CandidateStatus,
                coverage_policy = context.CoveragePolicyIdentity,
                analysis_complete = context.AnalysisComplete,
                incomplete_reasons = context.IncompleteReasons,
                freshness = freshness.Value,
                freshness_reasons = freshness.Reasons,
                unavailable_reason = (string?)null,
                asset_count = context.AssetCount,
                evidence_count = context.EvidenceCount,
                edge_count = context.EdgeCount,
                query_manager = metrics
            });
        }

        return ExternalQueryWireProtocol.SerializeToElement(new
        {
            query_schema_version = context.QuerySchemaVersion,
            project_id = context.ProjectId,
            instance_id = context.InstanceId,
            config_hash = context.ConfigHash,
            available = true,
            generation = context.Generation,
            candidate_status = context.CandidateStatus,
            analysis_complete = context.AnalysisComplete,
            freshness = freshness.Value,
            freshness_reasons = freshness.Reasons,
            unavailable_reason = (string?)null,
            asset_count = context.AssetCount,
            evidence_count = context.EvidenceCount,
            edge_count = context.EdgeCount,
            query_manager = metrics
        });
    }

    private static JsonElement Search(
        ExternalGenerationQuerySession session,
        ExternalQueryFreshness freshness,
        ExternalQueryWireRequest request,
        CancellationToken cancellationToken)
    {
        var members = request.Requests.EnumerateArray()
            .Select(ParseSearch)
            .ToArray();
        ValidateBatch(members.Length, 16);
        ValidateTotalLimit(members.Select(member => member.Limit));
        if (members.Select(member => (member.Query, member.Cursor))
            .Distinct()
            .Count() != members.Length)
        {
            throw InvalidArguments();
        }

        foreach (var member in members)
        {
            var requestHash = ExternalQueryCursor.HashRequest(new
            {
                operation = ExternalQueryOperations.Search,
                query = member.Query
            });
            _ = ExternalQueryCursor.ReadOffset(
                member.Cursor,
                session.Context,
                ExternalQueryOperations.Search,
                requestHash);
        }

        var results = new object[members.Length];
        for (var index = 0; index < members.Length; index++)
        {
            var member = members[index];
            var page = session.Search(
                member.Query,
                member.Limit,
                member.Cursor,
                cancellationToken);
            var covered = session.Context.QuerySchemaVersion == 3
                ? session.Context.PolicyExclusionReasons.Count == 0
                : session.Context.QuerySchemaVersion == 2 ? true : (bool?)null;
            results[index] = Success(
                index,
                page.Items,
                page.NextCursor,
                covered,
                covered == false
                    ? session.Context.PolicyExclusionReasons
                    : null);
        }

        return Envelope(session.Context, freshness, results);
    }

    private static JsonElement Get(
        ExternalGenerationQuerySession session,
        ExternalQueryFreshness freshness,
        ExternalQueryWireRequest request,
        CancellationToken cancellationToken)
    {
        var members = request.Requests.EnumerateArray().Select(ParseGet).ToArray();
        ValidateBatch(members.Length, 128);
        if (members.Distinct(StringComparer.Ordinal).Count() != members.Length)
        {
            throw InvalidArguments();
        }

        var assets = session.GetMany(members, cancellationToken);
        var results = new object[members.Length];
        for (var index = 0; index < members.Length; index++)
        {
            var covered = session.Context.QuerySchemaVersion == 3
                ? assets[index] != null || session.Context.PolicyExclusionReasons.Count == 0
                : session.Context.QuerySchemaVersion == 2 ? true : (bool?)null;
            results[index] = Success(
                index,
                assets[index] == null
                    ? Array.Empty<ExternalQueryAsset>()
                    : new[] { assets[index]! },
                nextCursor: null,
                analysisComplete: covered,
                incompleteReasons: covered == false
                    ? session.Context.PolicyExclusionReasons
                    : null);
        }

        return Envelope(session.Context, freshness, results);
    }

    private static JsonElement Graph(
        ExternalGenerationQuerySession session,
        ExternalQueryFreshness freshness,
        ExternalQueryWireRequest request,
        bool references,
        CancellationToken cancellationToken)
    {
        var operation = references
            ? ExternalQueryOperations.References
            : ExternalQueryOperations.Dependencies;
        var members = request.Requests.EnumerateArray().Select(ParseGraph).ToArray();
        ValidateBatch(members.Length, 8);
        ValidateTotalLimit(members.Select(member => member.Limit));
        if (members.Select(member => (member.Guid, member.MaxDepth, member.Cursor))
            .Distinct()
            .Count() != members.Length)
        {
            throw InvalidArguments();
        }

        foreach (var member in members)
        {
            var requestHash = ExternalQueryCursor.HashRequest(new
            {
                operation,
                guid = member.Guid,
                max_depth = member.MaxDepth
            });
            _ = ExternalQueryCursor.ReadOffset(
                member.Cursor,
                session.Context,
                operation,
                requestHash);
        }

        var results = new object[members.Length];
        for (var index = 0; index < members.Length; index++)
        {
            var member = members[index];
            try
            {
                var page = references
                    ? session.References(
                        member.Guid,
                        member.MaxDepth,
                        member.Limit,
                        member.Cursor,
                        cancellationToken)
                    : session.Dependencies(
                        member.Guid,
                        member.MaxDepth,
                        member.Limit,
                        member.Cursor,
                        cancellationToken);
                results[index] = Success(
                    index,
                    page.Items,
                    page.NextCursor,
                    session.Context.QuerySchemaVersion is 2 or 3
                        ? session.IsGraphAnalysisComplete(operation, member.Guid, member.MaxDepth)
                        : null,
                    session.Context.QuerySchemaVersion == 3
                        ? session.GraphIncompleteReasons(operation, member.Guid, member.MaxDepth)
                        : null);
            }
            catch (KeyNotFoundException)
            {
                if (session.Context.QuerySchemaVersion is 2 or 3)
                {
                    var covered = session.Context.QuerySchemaVersion == 2 ||
                        session.Context.PolicyExclusionReasons.Count == 0;
                    results[index] = new
                    {
                        request_index = index,
                        items = Array.Empty<object>(),
                        next_cursor = (string?)null,
                        truncated = false,
                        analysis_complete = covered,
                        incomplete_reasons = covered
                            ? Array.Empty<string>()
                            : session.Context.PolicyExclusionReasons,
                        error = new
                        {
                            code = ExternalQueryErrorCodes.AssetNotFound,
                            message = "The graph root is not present in the selected generation."
                        }
                    };
                }
                else
                {
                    results[index] = new
                    {
                        request_index = index,
                        items = Array.Empty<object>(),
                        next_cursor = (string?)null,
                        truncated = false,
                        error = new
                        {
                            code = ExternalQueryErrorCodes.AssetNotFound,
                            message = "The graph root is not present in the selected generation."
                        }
                    };
                }
            }
        }

        return Envelope(session.Context, freshness, results);
    }

    private static JsonElement Envelope(
        ExternalQueryContext context,
        ExternalQueryFreshness freshness,
        IReadOnlyList<object> results)
    {
        if (context.QuerySchemaVersion == 3)
        {
            RequireV3Freshness(freshness);
            return ExternalQueryWireProtocol.SerializeToElement(new
            {
                query_schema_version = context.QuerySchemaVersion,
                project_id = context.ProjectId,
                instance_id = context.InstanceId,
                config_hash = context.ConfigHash,
                generation = context.Generation,
                candidate_status = context.CandidateStatus,
                coverage_policy = context.CoveragePolicyIdentity,
                analysis_complete = context.AnalysisComplete,
                freshness = freshness.Value,
                freshness_reasons = freshness.Reasons,
                unity_update_state = freshness.UnityUpdateState,
                unity_observed_watermark = freshness.UnityObservedWatermark,
                unity_applied_watermark = freshness.UnityAppliedWatermark,
                results,
                conflicted_meta_skipped_count = context.ConflictedMetaSkippedCount,
                conflicted_meta_paths = context.ConflictedMetaPaths,
                conflicted_meta_paths_truncated = context.ConflictedMetaPathsTruncated,
                meta_projection_overflow_skipped_count = context.MetaProjectionOverflowSkippedCount,
                meta_projection_overflow_paths = context.MetaProjectionOverflowPaths,
                meta_projection_overflow_paths_truncated = context.MetaProjectionOverflowPathsTruncated
            });
        }

        if (context.QuerySchemaVersion == 2)
        {
            return ExternalQueryWireProtocol.SerializeToElement(new
            {
                query_schema_version = context.QuerySchemaVersion,
                project_id = context.ProjectId,
                instance_id = context.InstanceId,
                config_hash = context.ConfigHash,
                generation = context.Generation,
                candidate_status = context.CandidateStatus,
                coverage_policy = context.CoveragePolicyIdentity,
                analysis_complete = context.AnalysisComplete,
                freshness = freshness.Value,
                freshness_reasons = freshness.Reasons,
                results
            });
        }

        return ExternalQueryWireProtocol.SerializeToElement(new
        {
            query_schema_version = context.QuerySchemaVersion,
            project_id = context.ProjectId,
            instance_id = context.InstanceId,
            config_hash = context.ConfigHash,
            generation = context.Generation,
            candidate_status = context.CandidateStatus,
            analysis_complete = context.AnalysisComplete,
            freshness = freshness.Value,
            freshness_reasons = freshness.Reasons,
            results
        });
    }

    private static void RequireV3Freshness(ExternalQueryFreshness freshness)
    {
        if (freshness.UnityUpdateState == null)
        {
            throw new InvalidDataException(
                "Query schema 3 requires explicit Unity update state.");
        }

        _ = freshness.Validate();
    }

    private static object Success<T>(
        int requestIndex,
        IReadOnlyList<T> items,
        string? nextCursor,
        bool? analysisComplete = null,
        IReadOnlyList<string>? incompleteReasons = null)
    {
        if (analysisComplete.HasValue)
        {
            return new
            {
                request_index = requestIndex,
                items,
                next_cursor = nextCursor,
                truncated = nextCursor != null,
                analysis_complete = analysisComplete.Value,
                incomplete_reasons = analysisComplete.Value
                    ? Array.Empty<string>()
                    : incompleteReasons ??
                        new[] { SourceEpochWorkerFastHandoff.DeferredLargeYamlReason },
                error = (object?)null
            };
        }

        return new
        {
            request_index = requestIndex,
            items,
            next_cursor = nextCursor,
            truncated = nextCursor != null,
            error = (object?)null
        };
    }

    private static SearchMember ParseSearch(JsonElement value)
    {
        RequireObjectMembers(value, "query", "limit", "cursor");
        var query = ExternalGenerationQuerySession.NormalizeSearch(
            RequireString(value, "query"));
        var limit = value.TryGetProperty("limit", out var limitElement)
            ? RequireInteger(limitElement)
            : 50;
        ExternalGenerationQuerySession.ValidateLimit(limit);
        return new SearchMember(query, limit, OptionalString(value, "cursor"));
    }

    private static string ParseGet(JsonElement value)
    {
        RequireObjectMembers(value, "guid");
        return ExternalGenerationQuerySession.RequireGuid(RequireString(value, "guid"));
    }

    private static GraphMember ParseGraph(JsonElement value)
    {
        RequireObjectMembers(value, "guid", "max_depth", "limit", "cursor");
        var guid = ExternalGenerationQuerySession.RequireGuid(RequireString(value, "guid"));
        var maxDepth = value.TryGetProperty("max_depth", out var depthElement)
            ? RequireInteger(depthElement)
            : 1;
        var limit = value.TryGetProperty("limit", out var limitElement)
            ? RequireInteger(limitElement)
            : 50;
        ExternalGenerationQuerySession.ValidateDepth(maxDepth);
        ExternalGenerationQuerySession.ValidateLimit(limit);
        return new GraphMember(guid, maxDepth, limit, OptionalString(value, "cursor"));
    }

    private static void ValidateBatch(int count, int maximum)
    {
        if (count < 1 || count > maximum)
        {
            throw InvalidArguments();
        }
    }

    private static void ValidateTotalLimit(IEnumerable<int> limits)
    {
        if (limits.Sum() > MaximumPagedResultBudget)
        {
            throw InvalidArguments();
        }
    }

    private static void RequireObjectMembers(JsonElement value, params string[] allowed)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            throw InvalidArguments();
        }

        var allowedSet = new HashSet<string>(allowed, StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in value.EnumerateObject())
        {
            if (!allowedSet.Contains(property.Name) || !seen.Add(property.Name))
            {
                throw InvalidArguments();
            }
        }

        if (!seen.Contains(allowed[0]))
        {
            throw InvalidArguments();
        }
    }

    private static string RequireString(JsonElement value, string name)
    {
        if (!value.TryGetProperty(name, out var member) ||
            member.ValueKind != JsonValueKind.String)
        {
            throw InvalidArguments();
        }

        return member.GetString() ?? throw InvalidArguments();
    }

    private static string? OptionalString(JsonElement value, string name)
    {
        if (!value.TryGetProperty(name, out var member) || member.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (member.ValueKind != JsonValueKind.String)
        {
            throw InvalidArguments();
        }

        var result = member.GetString();
        if (result == null || result.Length > 2048)
        {
            throw new ExternalQueryException(
                ExternalQueryErrorCodes.InvalidCursor,
                "Cursor is malformed or does not match the selected query revision.");
        }

        return result;
    }

    private static int RequireInteger(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var result))
        {
            throw InvalidArguments();
        }

        return result;
    }

    private static ExternalQueryException InvalidArguments()
    {
        return new ExternalQueryException(
            ExternalQueryErrorCodes.InvalidArguments,
            "Arguments do not match the bounded query contract.");
    }

    private sealed record SearchMember(string Query, int Limit, string? Cursor);

    private sealed record GraphMember(string Guid, int MaxDepth, int Limit, string? Cursor);
}
