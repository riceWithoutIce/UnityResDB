namespace Rice.UnityResDB.ProjectService;

internal enum ServicePhase
{
    Stopped,
    Idle,
    Running,
    Draining
}

internal enum ServiceStartOrigin
{
    UnityWindow,
    EditorOpened,
    McpQuery
}

internal enum IndexRequestOrigin
{
    UnityWindow,
    AutomaticMaintenance,
    McpQuery
}

internal enum IndexJobKind
{
    FirstFull,
    ManualFull,
    Incremental,
    TailReconcile
}

internal enum IndexRequestDisposition
{
    Started,
    CoalescedTail,
    Rejected
}

internal sealed record ProjectServiceSnapshot(
    bool Initialized,
    bool HasCompleteActiveIndex,
    ServicePhase Phase,
    bool Paused,
    bool CancellationRequested,
    string? ActiveJobId,
    IndexJobKind? ActiveJobKind,
    bool TailPending,
    bool DirtyAfterDrain,
    int WorkerStarts,
    int ActiveWorkers,
    int MaximumConcurrentWorkers,
    long TailSignals,
    int TailBatchCount,
    long RejectedIndexRequests,
    long McpQueryObservations);

internal sealed class ProjectServiceCoordinator
{
    private bool initialized;
    private bool hasCompleteActiveIndex;
    private ServicePhase phase = ServicePhase.Stopped;
    private bool paused;
    private bool cancellationRequested;
    private string? activeJobId;
    private IndexJobKind? activeJobKind;
    private bool tailPending;
    private bool dirtyAfterDrain;
    private int workerStarts;
    private int activeWorkers;
    private int maximumConcurrentWorkers;
    private long tailSignals;
    private int tailBatchCount;
    private long rejectedIndexRequests;
    private long mcpQueryObservations;

    public ProjectServiceCoordinator(
        bool initialized = false,
        bool hasCompleteActiveIndex = false)
    {
        if (hasCompleteActiveIndex && !initialized)
        {
            throw new ArgumentException(
                "A complete active index requires an initialized project.",
                nameof(hasCompleteActiveIndex));
        }

        this.initialized = initialized;
        this.hasCompleteActiveIndex = hasCompleteActiveIndex;
    }

    public bool InitializeProject(ServiceStartOrigin origin)
    {
        if (origin != ServiceStartOrigin.UnityWindow)
        {
            return false;
        }

        initialized = true;
        return true;
    }

    public bool TryStart(ServiceStartOrigin origin)
    {
        if (origin == ServiceStartOrigin.McpQuery)
        {
            mcpQueryObservations++;
            return false;
        }

        if (phase != ServicePhase.Stopped)
        {
            return true;
        }

        if (!initialized ||
            (origin == ServiceStartOrigin.EditorOpened && !hasCompleteActiveIndex))
        {
            return false;
        }

        phase = ServicePhase.Idle;
        return true;
    }

    public bool ObserveMcpQuery()
    {
        mcpQueryObservations++;
        return hasCompleteActiveIndex;
    }

    public IndexRequestDisposition RequestIndex(
        IndexJobKind kind,
        IndexRequestOrigin origin)
    {
        if (origin == IndexRequestOrigin.McpQuery)
        {
            mcpQueryObservations++;
            rejectedIndexRequests++;
            return IndexRequestDisposition.Rejected;
        }

        if (phase == ServicePhase.Draining)
        {
            if (origin == IndexRequestOrigin.AutomaticMaintenance &&
                kind == IndexJobKind.Incremental)
            {
                RecordTailSignal();
                dirtyAfterDrain = true;
            }

            rejectedIndexRequests++;
            return IndexRequestDisposition.Rejected;
        }

        if (phase == ServicePhase.Stopped)
        {
            rejectedIndexRequests++;
            return IndexRequestDisposition.Rejected;
        }

        if (phase == ServicePhase.Running)
        {
            if (origin == IndexRequestOrigin.AutomaticMaintenance &&
                kind == IndexJobKind.Incremental)
            {
                RecordTailSignal();
                return IndexRequestDisposition.CoalescedTail;
            }

            rejectedIndexRequests++;
            return IndexRequestDisposition.Rejected;
        }

        if (paused)
        {
            rejectedIndexRequests++;
            return IndexRequestDisposition.Rejected;
        }

        if (!CanStart(kind, origin))
        {
            rejectedIndexRequests++;
            return IndexRequestDisposition.Rejected;
        }

        StartWorker(kind);
        return IndexRequestDisposition.Started;
    }

    public bool StartTailJob()
    {
        if (phase != ServicePhase.Idle ||
            paused ||
            !hasCompleteActiveIndex ||
            !tailPending)
        {
            return false;
        }

        tailPending = false;
        StartWorker(IndexJobKind.TailReconcile);
        return true;
    }

    public void AdoptRecoveredJob(IndexJobKind kind, string jobId)
    {
        if (phase != ServicePhase.Stopped && phase != ServicePhase.Idle)
        {
            throw new InvalidOperationException("A recovered Index Worker requires an idle service.");
        }

        if (activeWorkers != 0 || string.IsNullOrWhiteSpace(jobId))
        {
            throw new InvalidOperationException("Recovered Index Worker ownership is inconsistent.");
        }

        activeWorkers = 1;
        maximumConcurrentWorkers = Math.Max(maximumConcurrentWorkers, activeWorkers);
        cancellationRequested = false;
        activeJobId = jobId;
        activeJobKind = kind;
        phase = ServicePhase.Running;
    }

    public void CompleteActiveJob(bool success, bool publishedCompleteActiveIndex)
    {
        if (phase != ServicePhase.Running && phase != ServicePhase.Draining)
        {
            throw new InvalidOperationException("No active Index Worker can complete.");
        }

        if (activeWorkers != 1 || activeJobId == null || activeJobKind == null)
        {
            throw new InvalidOperationException("Index Worker ownership is inconsistent.");
        }

        if (success &&
            publishedCompleteActiveIndex &&
            activeJobKind == IndexJobKind.FirstFull)
        {
            hasCompleteActiveIndex = true;
        }

        activeWorkers = 0;
        cancellationRequested = false;
        activeJobId = null;
        activeJobKind = null;
        if (phase == ServicePhase.Draining)
        {
            dirtyAfterDrain |= tailPending;
            phase = ServicePhase.Stopped;
        }
        else
        {
            phase = ServicePhase.Idle;
        }
    }

    public void EditorClosed()
    {
        if (phase == ServicePhase.Idle)
        {
            dirtyAfterDrain |= tailPending;
            phase = ServicePhase.Stopped;
        }
        else if (phase == ServicePhase.Running)
        {
            phase = ServicePhase.Draining;
        }
    }

    public void SetPaused(bool value)
    {
        paused = value;
    }

    public bool RequestCancellation()
    {
        if (activeWorkers != 1 ||
            (phase != ServicePhase.Running && phase != ServicePhase.Draining))
        {
            return false;
        }

        cancellationRequested = true;
        return true;
    }

    public ProjectServiceSnapshot Snapshot()
    {
        return new ProjectServiceSnapshot(
            initialized,
            hasCompleteActiveIndex,
            phase,
            paused,
            cancellationRequested,
            activeJobId,
            activeJobKind,
            tailPending,
            dirtyAfterDrain,
            workerStarts,
            activeWorkers,
            maximumConcurrentWorkers,
            tailSignals,
            tailBatchCount,
            rejectedIndexRequests,
            mcpQueryObservations);
    }

    private bool CanStart(IndexJobKind kind, IndexRequestOrigin origin)
    {
        return kind switch
        {
            IndexJobKind.FirstFull =>
                initialized &&
                !hasCompleteActiveIndex &&
                origin == IndexRequestOrigin.UnityWindow,
            IndexJobKind.ManualFull =>
                hasCompleteActiveIndex && origin == IndexRequestOrigin.UnityWindow,
            IndexJobKind.Incremental =>
                hasCompleteActiveIndex &&
                (origin == IndexRequestOrigin.AutomaticMaintenance ||
                 origin == IndexRequestOrigin.UnityWindow),
            IndexJobKind.TailReconcile => false,
            _ => false
        };
    }

    private void StartWorker(IndexJobKind kind)
    {
        if (activeWorkers != 0)
        {
            throw new InvalidOperationException("Only one Index Worker may be active.");
        }

        workerStarts++;
        activeWorkers = 1;
        cancellationRequested = false;
        maximumConcurrentWorkers = Math.Max(maximumConcurrentWorkers, activeWorkers);
        activeJobId = $"job-{workerStarts:D8}";
        activeJobKind = kind;
        phase = ServicePhase.Running;
    }

    private void RecordTailSignal()
    {
        tailSignals = checked(tailSignals + 1);
        if (!tailPending)
        {
            tailPending = true;
            tailBatchCount = checked(tailBatchCount + 1);
        }
    }
}
