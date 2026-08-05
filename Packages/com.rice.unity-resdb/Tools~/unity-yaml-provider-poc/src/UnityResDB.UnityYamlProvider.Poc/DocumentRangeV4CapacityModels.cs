using System.Diagnostics;
using Microsoft.Win32.SafeHandles;
using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.UnityYamlProvider;

internal static class DocumentRangeV4CapacityCodes
{
    public const string SessionBusy = "parallel_session_busy";
    public const string CapacityExceeded = "parallel_capacity_exceeded";
    public const string ResourceAdmissionFailed = "parallel_resource_admission_failed";
    public const string WorkerStartFailed = "parallel_worker_start_failed";
    public const string AdmissionInvariantViolation =
        "parallel_admission_invariant_violation";
    public const string StartGateViolation = "parallel_start_gate_violation";
    public const string PlanIdentityChanged = "parallel_plan_identity_changed";
    public const string WorkerExecutionFailed = "parallel_worker_execution_failed";
    public const string SpillCapacityExceeded =
        "parallel_spill_capacity_exceeded";
    public const string IntegrityExecutionFailed = "parallel_integrity_execution_failed";
    public const string ReductionFailed = "parallel_reduction_failed";
    public const string RollbackIncomplete = "rollback_incomplete";
    public const string Cancelled = "cancelled";
    public const string FileTimeout = "file_timeout";
    public const string SiblingCancelled = "sibling_cancelled";
}

internal enum DocumentRangeV4LifecycleState
{
    Created,
    Planned,
    CapacityChecked,
    ResourcesReserved,
    WorkersReady,
    StartGateReleased,
    Running,
    Joined,
    Reducing,
    Committed,
    Rollback,
    Disposed
}

internal static class DocumentRangeV4LifecycleStateCodec
{
    public static string ToContractValue(this DocumentRangeV4LifecycleState state)
    {
        return state switch
        {
            DocumentRangeV4LifecycleState.Created => "created",
            DocumentRangeV4LifecycleState.Planned => "planned",
            DocumentRangeV4LifecycleState.CapacityChecked => "capacity_checked",
            DocumentRangeV4LifecycleState.ResourcesReserved => "resources_reserved",
            DocumentRangeV4LifecycleState.WorkersReady => "workers_ready",
            DocumentRangeV4LifecycleState.StartGateReleased => "start_gate_released",
            DocumentRangeV4LifecycleState.Running => "running",
            DocumentRangeV4LifecycleState.Joined => "joined",
            DocumentRangeV4LifecycleState.Reducing => "reducing",
            DocumentRangeV4LifecycleState.Committed => "committed",
            DocumentRangeV4LifecycleState.Rollback => "rollback",
            DocumentRangeV4LifecycleState.Disposed => "disposed",
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
        };
    }
}

internal enum DocumentRangeV4CapacityFaultPoint
{
    None,
    BeforeBudgetReservation,
    AfterBudgetReservation,
    SessionStorage,
    CoordinatorState,
    WorkerContext,
    WorkerSourceHandle,
    WorkerRangeReader,
    WorkerParser,
    WorkerProvider,
    WorkerBuffer,
    WorkerLocalBatch,
    WorkerSpillLedger,
    WorkerLocalResult,
    WorkerCancellationRegistration,
    WorkerTerminalReceipt,
    WorkerTask,
    WorkerReadiness,
    IntegrityContext,
    IntegritySourceHandle,
    IntegrityBuffer,
    IntegrityCancellationRegistration,
    IntegrityTerminalReceipt,
    IntegrityTask,
    IntegrityReadiness,
    BeforeStartGateRelease,
    AdmissionInvariantViolation,
    StartGateViolation,
    WorkerExecution,
    IntegrityExecution,
    CancellationAfterStart,
    DeadlineAfterStart,
    PlanIdentityChanged,
    Reduction,
    RollbackCleanup
}

internal sealed record DocumentRangeV4CapacityFaultInjection(
    DocumentRangeV4CapacityFaultPoint Point,
    int? WorkerIndex = null)
{
    public bool Matches(DocumentRangeV4CapacityFaultPoint point, int? workerIndex = null)
    {
        return Point == point &&
            (WorkerIndex == null || WorkerIndex == workerIndex);
    }
}

internal enum DocumentRangeV4FailureKind
{
    Initiating,
    Cancellation,
    Cleanup
}

internal sealed record DocumentRangeV4FailureReceipt(
    long Sequence,
    string Code,
    string Message,
    string Origin,
    string LifecycleState,
    DocumentRangeV4FailureKind Kind);

internal sealed record DocumentRangeV4RollbackReceipt(
    bool Attempted,
    bool Completed,
    string Result,
    bool StartGateClosedBeforeRelease,
    bool CancellationSignalled,
    bool AllCreatedTasksJoined,
    bool ProvisionalReductionDiscarded,
    bool StagingDiscarded,
    bool GeneratedArtifactsRemoved,
    bool ActiveGenerationPreserved,
    int CommittedFactCount,
    int CleanupErrorCount,
    int OutstandingOwnershipCount);

internal sealed record DocumentRangeV4CommitReceipt(
    bool Attempted,
    bool Completed,
    string Disposition,
    int CommittedFactCount,
    bool ActiveGenerationPreserved);

internal sealed record DocumentRangeV4TerminalOwnershipReceipt(
    int OutstandingCoordinatorResources,
    int OutstandingWorkerResources,
    int OutstandingIntegrityResources,
    int OutstandingHandles,
    int OutstandingParsers,
    int OutstandingTasks,
    int OutstandingBuffers,
    int OutstandingRegistrations,
    int OutstandingStagingEntries,
    int OutstandingSpillFiles,
    int OutstandingGeneratedArtifacts,
    int TotalOutstanding,
    bool Balanced);

internal interface IDocumentRangeV4CapacityResourceProbe
{
    long ObserveWorkingSetBytes();

    long ObserveAvailableProcessMemoryBytes();

    long ObserveAvailableStorageBytes(string generatedStorageRoot);
}

internal sealed class DocumentRangeV4SystemCapacityResourceProbe :
    IDocumentRangeV4CapacityResourceProbe
{
    public long ObserveWorkingSetBytes()
    {
        using var process = Process.GetCurrentProcess();
        process.Refresh();
        return process.WorkingSet64;
    }

    public long ObserveAvailableProcessMemoryBytes()
    {
        return GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
    }

    public long ObserveAvailableStorageBytes(string generatedStorageRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(generatedStorageRoot);
        var root = Path.GetPathRoot(Path.GetFullPath(generatedStorageRoot));
        if (string.IsNullOrEmpty(root))
        {
            throw new IOException("Generated storage has no rooted volume.");
        }
        return new DriveInfo(root).AvailableFreeSpace;
    }
}

internal sealed record DocumentRangeV4CapacityHooks(
    Action<DocumentRangeV4WorkerOwnershipSnapshot>? OnWorkerReady = null,
    Action<DocumentRangeV4WorkerLane, CancellationToken>? RunParser = null,
    Action<DocumentRangeV4IntegrityLane, CancellationToken>? RunIntegrity = null,
    Action? OnStartGateReleased = null,
    Action<CancellationToken>? RunReduction = null,
    Action? OnCommit = null);

internal sealed record DocumentRangeV4CapacityRequest(
    DocumentRangeV4Plan Plan,
    DocumentRangeV4ActiveProfile ActiveProfile,
    string SourcePath,
    FileSignature LockedSourceHandleIdentity,
    string OutputProjectRoot,
    string SessionId,
    DocumentRangeV4CapacityHooks? Hooks = null,
    DocumentRangeV4CapacityFaultInjection? FaultInjection = null,
    IReadOnlyList<DocumentRangeV4CapacityFaultInjection>? FaultInjections = null);

internal sealed record DocumentRangeV4CapacityBudgetReceipt(
    long PerLaneReservationBytes,
    long LaneReservationBytes,
    long CoordinatorReservationBytes,
    long IntegrityReservationBytes,
    long ReductionReservationBytes,
    long SharedReservationBytes,
    long TotalLogicalReservationBytes,
    long ObservedWorkingSetBytes,
    long ProjectedWorkingSetBytes,
    long MaximumProcessWorkingSetBytes,
    long AvailableProcessMemoryBytes,
    long ReservedSessionSpillBytes,
    long AvailableGeneratedStorageBytes,
    int WorkerBufferBytes,
    int IntegrityBufferBytes);

internal sealed class DocumentRangeV4RangeReaderLease
{
    public DocumentRangeV4RangeReaderLease(
        DocumentRangeV4PlannedRange range,
        SafeFileHandle sourceHandle,
        byte[] buffer)
    {
        Range = range ?? throw new ArgumentNullException(nameof(range));
        SourceHandle = sourceHandle ?? throw new ArgumentNullException(nameof(sourceHandle));
        Buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
    }

    public DocumentRangeV4PlannedRange Range { get; }

    public SafeFileHandle SourceHandle { get; }

    public byte[] Buffer { get; }
}

internal sealed class DocumentRangeV4LocalBatchOwner
{
    private readonly List<byte[]> batches = new();

    public IReadOnlyList<byte[]> Batches => batches;

    public void Add(byte[] batch)
    {
        batches.Add(batch ?? throw new ArgumentNullException(nameof(batch)));
    }

    public void Clear()
    {
        batches.Clear();
    }
}

internal sealed record DocumentRangeV4LocalResultOwner(int WorkerIndex);

internal sealed record DocumentRangeV4TerminalReceiptSlot(int WorkerIndex);

internal sealed record DocumentRangeV4SpillReceipt(
    long BudgetBytes,
    long AttemptedReservationBytes,
    long ReservedBytes,
    long WrittenBytes,
    long AttemptedItemCount,
    long ReservedItemCount,
    long WrittenItemCount,
    long FailedReservationCount,
    bool Exhausted)
{
    public static DocumentRangeV4SpillReceipt Empty { get; } = new(
        BudgetBytes: 0,
        AttemptedReservationBytes: 0,
        ReservedBytes: 0,
        WrittenBytes: 0,
        AttemptedItemCount: 0,
        ReservedItemCount: 0,
        WrittenItemCount: 0,
        FailedReservationCount: 0,
        Exhausted: false);
}

internal static class DocumentRangeV4SpillPartition
{
    public static long BudgetForLane(long totalBytes, int laneCount, int laneIndex)
    {
        if (totalBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalBytes));
        }
        if (laneCount <= 0 || laneIndex < 0 || laneIndex >= laneCount)
        {
            throw new ArgumentOutOfRangeException(
                laneCount <= 0 ? nameof(laneCount) : nameof(laneIndex));
        }

        var quotient = totalBytes / laneCount;
        var remainder = totalBytes % laneCount;
        return checked(quotient + (laneIndex < remainder ? 1 : 0));
    }
}

internal sealed class DocumentRangeV4SpillLedger
{
    private long attemptedReservationBytes;
    private long reservedBytes;
    private long writtenBytes;
    private long attemptedItemCount;
    private long reservedItemCount;
    private long writtenItemCount;
    private long failedReservationCount;
    private int exhausted;

    public DocumentRangeV4SpillLedger(long maximumBytes, string directoryPath)
    {
        if (maximumBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumBytes));
        }
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);
        MaximumBytes = maximumBytes;
        DirectoryPath = directoryPath;
    }

    public long MaximumBytes { get; }

    public string DirectoryPath { get; }

    public long ReservedBytes => Interlocked.Read(ref reservedBytes);

    public void Reserve(long bytes)
    {
        if (bytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bytes));
        }
        Interlocked.Increment(ref attemptedItemCount);
        AddChecked(ref attemptedReservationBytes, bytes);
        while (true)
        {
            var current = Interlocked.Read(ref reservedBytes);
            var next = checked(current + bytes);
            if (next > MaximumBytes)
            {
                Interlocked.Increment(ref failedReservationCount);
                Volatile.Write(ref exhausted, 1);
                throw new ProviderContractException(
                    DocumentRangeV4CapacityCodes.SpillCapacityExceeded,
                    "The worker-local spill reservation exceeds its capacity.");
            }
            if (Interlocked.CompareExchange(ref reservedBytes, next, current) == current)
            {
                Interlocked.Increment(ref reservedItemCount);
                return;
            }
        }
    }

    public void RecordWritten(long bytes)
    {
        if (bytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bytes));
        }
        AddChecked(ref writtenBytes, bytes);
        Interlocked.Increment(ref writtenItemCount);
    }

    public DocumentRangeV4SpillReceipt Snapshot()
    {
        return new DocumentRangeV4SpillReceipt(
            MaximumBytes,
            Interlocked.Read(ref attemptedReservationBytes),
            Interlocked.Read(ref reservedBytes),
            Interlocked.Read(ref writtenBytes),
            Interlocked.Read(ref attemptedItemCount),
            Interlocked.Read(ref reservedItemCount),
            Interlocked.Read(ref writtenItemCount),
            Interlocked.Read(ref failedReservationCount),
            Volatile.Read(ref exhausted) != 0);
    }

    private static void AddChecked(ref long destination, long value)
    {
        while (true)
        {
            var current = Interlocked.Read(ref destination);
            var next = checked(current + value);
            if (Interlocked.CompareExchange(ref destination, next, current) == current)
            {
                return;
            }
        }
    }
}

internal sealed record DocumentRangeV4WorkerOwnershipSnapshot(
    int WorkerIndex,
    DocumentRangeV4PlannedRange Range,
    object SourceStreamOwner,
    object SourceHandleOwner,
    object RangeReaderOwner,
    object ParserOwner,
    object ProviderOwner,
    object BufferOwner,
    object LocalBatchOwner,
    object SpillLedgerOwner,
    object ResultOwner,
    object CancellationOwner,
    object TerminalReceiptOwner,
    object ResourceLedgerOwner);

internal sealed class DocumentRangeV4WorkerLane
{
    internal DocumentRangeV4WorkerLane(
        int workerIndex,
        DocumentRangeV4PlannedRange range,
        SafeFileHandle sourceHandle,
        DocumentRangeV4RangeReaderLease rangeReader,
        YamlDotNetUnitySyntaxParser parser,
        UnityYamlReferenceProvider provider,
        byte[] buffer,
        DocumentRangeV4LocalBatchOwner localBatch,
        DocumentRangeV4SpillLedger spillLedger,
        DocumentRangeV4LocalResultOwner resultOwner,
        SessionResourceLedger resources)
    {
        WorkerIndex = workerIndex;
        Range = range;
        SourceHandle = sourceHandle;
        RangeReader = rangeReader;
        Parser = parser;
        Provider = provider;
        Buffer = buffer;
        LocalBatch = localBatch;
        SpillLedger = spillLedger;
        ResultOwner = resultOwner;
        Resources = resources;
    }

    public int WorkerIndex { get; }

    public DocumentRangeV4PlannedRange Range { get; }

    public SafeFileHandle SourceHandle { get; }

    public DocumentRangeV4RangeReaderLease RangeReader { get; }

    public YamlDotNetUnitySyntaxParser Parser { get; }

    public UnityYamlReferenceProvider Provider { get; }

    public byte[] Buffer { get; }

    public DocumentRangeV4LocalBatchOwner LocalBatch { get; }

    public DocumentRangeV4SpillLedger SpillLedger { get; }

    public DocumentRangeV4LocalResultOwner ResultOwner { get; }

    public SessionResourceLedger Resources { get; }
}

internal sealed class DocumentRangeV4IntegrityLane
{
    internal DocumentRangeV4IntegrityLane(
        SafeFileHandle sourceHandle,
        byte[] buffer,
        SessionResourceLedger resources)
    {
        SourceHandle = sourceHandle;
        Buffer = buffer;
        Resources = resources;
    }

    public SafeFileHandle SourceHandle { get; }

    public byte[] Buffer { get; }

    public SessionResourceLedger Resources { get; }
}

internal sealed record DocumentRangeV4CapacityWorkerReceipt(
    int WorkerIndex,
    long StartByteOffset,
    long EndByteOffsetExclusive,
    bool Ready,
    bool ParserStarted,
    bool Completed,
    bool Cancelled,
    bool Failed,
    bool Joined,
    bool Disposed,
    int ManagedThreadId,
    string SourceHandleOwnerId,
    string RangeReaderOwnerId,
    string ParserOwnerId,
    string ProviderOwnerId,
    string BufferOwnerId,
    string LocalBatchOwnerId,
    string SpillLedgerOwnerId,
    string ResultOwnerId,
    string ResourceLedgerOwnerId,
    int PeerWaitCount,
    int SharedQueueCount,
    DocumentRangeV4SpillReceipt Spill,
    SessionResourceReceipt Resources);

internal sealed record DocumentRangeV4CapacityIntegrityReceipt(
    bool Created,
    bool Ready,
    bool Started,
    bool Completed,
    bool Cancelled,
    bool Failed,
    bool Joined,
    bool Disposed,
    int ManagedThreadId,
    string SourceHandleOwnerId,
    string BufferOwnerId,
    string ResourceLedgerOwnerId,
    SessionResourceReceipt Resources);

internal sealed record DocumentRangeV4CapacityAdmissionReceipt(
    bool Success,
    string Decision,
    string? ErrorCode,
    string? ErrorMessage,
    string ContractIdentity,
    string CapabilityRegistryVersion,
    string ProviderKind,
    string ProfileId,
    int ProfileVersion,
    string ConfigurationHash,
    long ProfileEpoch,
    string EngineBinaryHash,
    string PlanIdentity,
    long SourceLength,
    long TargetRangeBytes,
    long PlanningRangeEstimate,
    int FinalRangeCount,
    int StructuralLaneLimit,
    DocumentRangeV4CapacityBudgetReceipt? Budget,
    bool SessionLeaseAcquired,
    bool CapacityChecked,
    bool ResourcesReserved,
    int WorkerContextCount,
    int WorkerTaskCount,
    int ReadyWorkerCount,
    int StartedParserCount,
    int CompletedWorkerCount,
    int CancelledWorkerCount,
    int FailedWorkerCount,
    int JoinedWorkerCount,
    int DisposedWorkerCount,
    int StartGateReleaseCount,
    int EarlyParserStartCount,
    int MaximumConcurrentParserLanes,
    int UniqueWorkerThreadCount,
    int UniqueSourceHandleOwnerCount,
    int UniqueRangeReaderOwnerCount,
    int UniqueParserOwnerCount,
    int UniqueProviderOwnerCount,
    int UniqueBufferOwnerCount,
    int UniqueLocalBatchOwnerCount,
    int UniqueSpillLedgerOwnerCount,
    int UniqueResultOwnerCount,
    int UniqueResourceLedgerOwnerCount,
    DocumentRangeV4CapacityIntegrityReceipt Integrity,
    int SharedDataPathQueueCount,
    int SharedDataPathAggregatorCount,
    int SharedDataPathParserCount,
    int SharedDataPathProviderCount,
    int SharedDataPathStreamCount,
    int SharedDataPathBufferCount,
    int SharedDataPathBatchCount,
    int SharedDataPathSpillCount,
    int SharedDataPathLockCount,
    int SharedDataPathSemaphoreCount,
    int PeerWaitCount,
    int LaneClampCount,
    int FallbackCount,
    int PlanMutationCount,
    int CommittedFactCount,
    bool ActiveGenerationPreserved,
    bool FreshnessFailureExposed,
    int OutstandingGeneratedArtifactCount,
    int CleanupErrorCount,
    IReadOnlyList<string> StateHistory,
    IReadOnlyList<DocumentRangeV4CapacityWorkerReceipt> Workers,
    SessionResourceReceipt Resources,
    DocumentRangeV4FailureReceipt? PrimaryFailure,
    IReadOnlyList<DocumentRangeV4FailureReceipt> SecondaryFailures,
    DocumentRangeV4RollbackReceipt Rollback,
    DocumentRangeV4CommitReceipt Commit,
    DocumentRangeV4TerminalOwnershipReceipt TerminalOwnership,
    string TerminalState,
    bool LifecycleValid);

internal sealed record DocumentRangeV4CapacityAdmissionResult(
    DocumentRangeV4CapacityAdmissionReceipt Receipt);

internal sealed class DocumentRangeV4CapacityException : Exception
{
    public DocumentRangeV4CapacityException(
        string code,
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        Code = code;
    }

    public string Code { get; }
}
