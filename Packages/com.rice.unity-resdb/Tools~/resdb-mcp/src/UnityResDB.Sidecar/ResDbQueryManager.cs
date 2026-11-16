using System.Diagnostics;

namespace Rice.UnityResDB.Sidecar;

internal static class ResDbMcpErrorCodes
{
    public const string InvalidArguments = "invalid_arguments";
    public const string InvalidCursor = "invalid_cursor";
    public const string FreshnessRequired = "freshness_required";
    public const string AssetNotFound = "asset_not_found";
    public const string QueryUnavailable = "query_unavailable";
    public const string ServerBusy = "server_busy";
    public const string QueryBudgetExceeded = "query_budget_exceeded";
    public const string QueryFailed = "query_failed";
}

internal sealed class ResDbMcpErrorException : Exception
{
    public ResDbMcpErrorException(string code, string publicMessage)
        : base(publicMessage)
    {
        Code = code;
        PublicMessage = publicMessage;
    }

    public string Code { get; }

    public string PublicMessage { get; }
}

internal sealed record ResDbQueryManagerOptions(
    int MaxQueuedCalls,
    TimeSpan QueueWaitBudget,
    TimeSpan ActiveDatabaseBudget)
{
    public static ResDbQueryManagerOptions Default { get; } = new(
        32,
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(10));

    public void Validate()
    {
        if (MaxQueuedCalls < 1 ||
            QueueWaitBudget <= TimeSpan.Zero ||
            ActiveDatabaseBudget <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ResDbQueryManagerOptions),
                "Query manager limits must be positive.");
        }
    }
}

internal sealed record ResDbQueryManagerMetrics(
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
    int MaxActiveDatabaseCalls,
    int ActiveConnections,
    int MaxActiveConnections);

internal sealed record ResDbStatusQueryObservation(
    ResDbConsumerStatus Consumer,
    ResDbQueryStatus Query);

internal sealed record ResDbRevisionObservation(
    ResDbConsumerStatus Consumer,
    ConsumerActive? Active,
    string? UnavailableReason);

internal interface IResDbQueryBackend
{
    ResDbRevisionObservation Observe();

    ReadQuerySession Open(
        ConsumerActive active,
        CancellationToken cancellationToken);
}

internal sealed class ProjectResDbQueryBackend : IResDbQueryBackend
{
    private readonly ProjectContext project;
    private readonly ConsumerStateStore stateStore;

    public ProjectResDbQueryBackend(ProjectContext project)
    {
        this.project = project ?? throw new ArgumentNullException(nameof(project));
        stateStore = new ConsumerStateStore(project);
    }

    public ResDbRevisionObservation Observe()
    {
        try
        {
            var state = stateStore.Read();
            if (state == null)
            {
                return new ResDbRevisionObservation(
                    ResDbConsumerStatus.Missing(),
                    null,
                    ResDbQueryUnavailableReasons.ConsumerStateMissing);
            }

            state.ValidateOwner(project, GenerationBuilder.ConsumerVersion);
            var consumer = ResDbConsumerStatus.Valid(state);
            if (state.Active == null)
            {
                return new ResDbRevisionObservation(
                    consumer,
                    null,
                    ResDbQueryUnavailableReasons.ConsumerStateWithoutActive);
            }

            if (string.Equals(state.Phase, "unavailable", StringComparison.Ordinal))
            {
                return new ResDbRevisionObservation(
                    consumer,
                    null,
                    ResDbQueryUnavailableReasons.ActiveRevisionInvalid);
            }

            return new ResDbRevisionObservation(consumer, state.Active, null);
        }
        catch (Exception error) when (IsExpectedReadFailure(error))
        {
            return new ResDbRevisionObservation(
                ResDbConsumerStatus.Invalid(),
                null,
                ResDbQueryUnavailableReasons.ConsumerStateInvalid);
        }
    }

    public ReadQuerySession Open(
        ConsumerActive active,
        CancellationToken cancellationToken)
    {
        return ReadQuerySession.OpenActive(
            project,
            active,
            ReadQueryFreshness.ProducerAvailabilityUnknown(),
            cancellationToken);
    }

    internal static bool IsExpectedReadFailure(Exception error)
    {
        return error is ArgumentException or
            InvalidDataException or
            InvalidOperationException or
            IOException or
            Microsoft.Data.Sqlite.SqliteException or
            UnauthorizedAccessException;
    }
}

internal sealed class ResDbQueryManager : IDisposable, IAsyncDisposable
{
    private readonly object sync = new();
    private readonly IResDbQueryBackend backend;
    private readonly ResDbQueryManagerOptions options;
    private readonly LinkedList<WorkItem> queue = new();
    private readonly SemaphoreSlim queueSignal = new(0);
    private readonly CancellationTokenSource stopping = new();
    private readonly Task worker;
    private ReadQuerySession? session;
    private ConsumerActive? sessionRevision;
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
    private int maxActiveDatabaseCalls;
    private int activeConnections;
    private int maxActiveConnections;

    public ResDbQueryManager(ProjectContext project)
        : this(RetiredBackend(project), ResDbQueryManagerOptions.Default)
    {
    }

    private static IResDbQueryBackend RetiredBackend(ProjectContext project)
    {
        ArgumentNullException.ThrowIfNull(project);
        throw new ResDbMcpErrorException("operation_retired", "The independent query owner is retired; use the published Base bridge.");
    }

    internal ResDbQueryManager(
        IResDbQueryBackend backend,
        ResDbQueryManagerOptions options)
    {
        this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        options.Validate();
        worker = Task.Run(WorkerLoopAsync);
    }

    public Task<T> QueryAsync<T>(
        Func<ReadQuerySession, CancellationToken, T> query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        return Enqueue(
            token =>
            {
                var observation = backend.Observe();
                if (observation.Active == null)
                {
                    DropSession();
                    throw QueryUnavailable();
                }

                var selection = SelectSession(token, observation);
                if (selection.Session == null)
                {
                    throw QueryUnavailable();
                }

                return query(selection.Session, token);
            },
            cancellationToken);
    }

    public Task<ResDbStatusQueryObservation> ObserveStatusAsync(
        CancellationToken cancellationToken = default)
    {
        return Enqueue(
            token =>
            {
                var observation = backend.Observe();
                if (observation.Active == null)
                {
                    DropSession();
                    return new ResDbStatusQueryObservation(
                        observation.Consumer,
                        ResDbQueryStatus.Unavailable(
                            observation.UnavailableReason ??
                            ResDbQueryUnavailableReasons.ActiveRevisionInvalid));
                }

                var selection = SelectSession(token, observation);
                var query = selection.Session == null
                    ? ResDbQueryStatus.Unavailable(
                        selection.Observation.UnavailableReason ??
                        ResDbQueryUnavailableReasons.ActiveRevisionInvalid)
                    : ResDbQueryStatus.FromSession(selection.Session);
                return new ResDbStatusQueryObservation(
                    selection.Observation.Consumer,
                    query);
            },
            cancellationToken);
    }

    public ResDbQueryManagerMetrics CaptureMetrics()
    {
        return new ResDbQueryManagerMetrics(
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
            Volatile.Read(ref maxActiveDatabaseCalls),
            Volatile.Read(ref activeConnections),
            Volatile.Read(ref maxActiveConnections));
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
            item.Completion.TrySetException(new ObjectDisposedException(nameof(ResDbQueryManager)));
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

    private Task<T> Enqueue<T>(
        Func<CancellationToken, T> action,
        CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<T>(cancellationToken);
        }

        var item = new WorkItem(
            token => action(token),
            cancellationToken,
            Stopwatch.GetTimestamp());
        lock (sync)
        {
            if (disposed)
            {
                return Task.FromException<T>(
                    new ObjectDisposedException(nameof(ResDbQueryManager)));
            }

            if (queue.Count >= options.MaxQueuedCalls)
            {
                Interlocked.Increment(ref busyRejections);
                return Task.FromException<T>(ServerBusy());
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
        return CastResult<T>(item.Completion.Task);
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
        UpdateMaximum(ref maxActiveDatabaseCalls, active);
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
        catch (ResDbMcpErrorException error)
        {
            if (error.Code == ResDbMcpErrorCodes.QueryBudgetExceeded)
            {
                Interlocked.Increment(ref budgetExceededCalls);
            }

            item.Completion.TrySetException(error);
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

    private SessionSelection SelectSession(
        CancellationToken cancellationToken,
        ResDbRevisionObservation? initialObservation = null)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var observation = initialObservation ?? backend.Observe();
            initialObservation = null;
            if (observation.Active == null)
            {
                DropSession();
                return new SessionSelection(observation, null);
            }

            if (session != null && Equals(sessionRevision, observation.Active))
            {
                return new SessionSelection(observation, session);
            }

            DropSession();
            ReadQuerySession? candidate = null;
            try
            {
                candidate = backend.Open(observation.Active, cancellationToken);
                if (candidate.FullValidationPerformed)
                {
                    Interlocked.Increment(ref fullValidationCount);
                }
                Interlocked.Increment(ref sessionOpenCount);
                var current = backend.Observe();
                if (current.Active == null)
                {
                    candidate.Dispose();
                    return new SessionSelection(current, null);
                }

                if (!Equals(current.Active, observation.Active))
                {
                    candidate.Dispose();
                    continue;
                }

                session = candidate;
                sessionRevision = current.Active;
                candidate = null;
                var connections = Interlocked.Increment(ref activeConnections);
                UpdateMaximum(ref maxActiveConnections, connections);
                return new SessionSelection(current, session);
            }
            catch (OperationCanceledException)
            {
                candidate?.Dispose();
                throw;
            }
            catch (Exception error) when (ProjectResDbQueryBackend.IsExpectedReadFailure(error))
            {
                candidate?.Dispose();
                var invalid = observation with
                {
                    UnavailableReason = ResDbQueryUnavailableReasons.ActiveRevisionInvalid
                };
                return new SessionSelection(invalid, null);
            }
        }
    }

    private void DropSession()
    {
        var current = session;
        session = null;
        sessionRevision = null;
        if (current != null)
        {
            current.Dispose();
            Interlocked.Decrement(ref activeConnections);
        }
    }

    private void CancelQueued(WorkItem item)
    {
        if (!RemoveQueued(item))
        {
            return;
        }

        Interlocked.Increment(ref cancelledCalls);
        item.DisposeQueueWait();
        item.Completion.TrySetCanceled(item.CallerToken);
        item.DisposeCancellation();
    }

    private void ExpireQueued(WorkItem item)
    {
        if (!RemoveQueued(item))
        {
            return;
        }

        Interlocked.Increment(ref busyRejections);
        item.DisposeQueueWait();
        item.Completion.TrySetException(ServerBusy());
        item.DisposeCancellation();
    }

    private bool RemoveQueued(WorkItem item)
    {
        lock (sync)
        {
            if (item.Node == null)
            {
                return false;
            }

            queue.Remove(item.Node);
            item.Node = null;
            Volatile.Write(ref queueDepth, queue.Count);
            return true;
        }
    }

    private static async Task<T> CastResult<T>(Task<object?> task)
    {
        var value = await task.ConfigureAwait(false);
        return (T)value!;
    }

    private static void UpdateMaximum(ref int target, int value)
    {
        var observed = Volatile.Read(ref target);
        while (value > observed)
        {
            var previous = Interlocked.CompareExchange(ref target, value, observed);
            if (previous == observed)
            {
                return;
            }

            observed = previous;
        }
    }

    private static ResDbMcpErrorException QueryUnavailable()
    {
        return new ResDbMcpErrorException(
            ResDbMcpErrorCodes.QueryUnavailable,
            "No complete query revision is available.");
    }

    private static ResDbMcpErrorException ServerBusy()
    {
        return new ResDbMcpErrorException(
            ResDbMcpErrorCodes.ServerBusy,
            "The query queue is full or exceeded its wait budget.");
    }

    private static ResDbMcpErrorException QueryBudgetExceeded()
    {
        return new ResDbMcpErrorException(
            ResDbMcpErrorCodes.QueryBudgetExceeded,
            "The query exceeded its active database budget.");
    }

    private sealed record SessionSelection(
        ResDbRevisionObservation Observation,
        ReadQuerySession? Session);

    private sealed record QueueCallback(
        ResDbQueryManager Manager,
        WorkItem Item);

    private sealed class WorkItem
    {
        public WorkItem(
            Func<CancellationToken, object?> action,
            CancellationToken callerToken,
            long queuedTimestamp)
        {
            Action = action;
            CallerToken = callerToken;
            QueuedTimestamp = queuedTimestamp;
            Completion = new TaskCompletionSource<object?>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        }

        public Func<CancellationToken, object?> Action { get; }

        public CancellationToken CallerToken { get; }

        public long QueuedTimestamp { get; }

        public TaskCompletionSource<object?> Completion { get; }

        public LinkedListNode<WorkItem>? Node { get; set; }

        public Timer? QueueTimer { get; set; }

        public CancellationTokenRegistration CancellationRegistration { get; set; }

        public void DisposeQueueWait()
        {
            var timer = QueueTimer;
            QueueTimer = null;
            timer?.Dispose();
        }

        public void DisposeCancellation()
        {
            CancellationRegistration.Dispose();
        }
    }
}
