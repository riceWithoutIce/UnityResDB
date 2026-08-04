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
    public const string StartGateViolation = "parallel_start_gate_violation";
    public const string WorkerExecutionFailed = "parallel_worker_execution_failed";
    public const string Cancelled = "cancelled";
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
    BeforeStartGateRelease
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

internal interface IDocumentRangeV4CapacityResourceProbe
{
    long ObserveWorkingSetBytes();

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
    Action? OnStartGateReleased = null);

internal sealed record DocumentRangeV4CapacityRequest(
    DocumentRangeV4Plan Plan,
    DocumentRangeV4ActiveProfile ActiveProfile,
    string SourcePath,
    FileSignature LockedSourceHandleIdentity,
    string OutputProjectRoot,
    string SessionId,
    DocumentRangeV4CapacityHooks? Hooks = null,
    DocumentRangeV4CapacityFaultInjection? FaultInjection = null);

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

internal sealed class DocumentRangeV4SpillLedger
{
    private long reservedBytes;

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
        while (true)
        {
            var current = Interlocked.Read(ref reservedBytes);
            var next = checked(current + bytes);
            if (next > MaximumBytes)
            {
                throw new IOException("The worker-local spill reservation is exhausted.");
            }
            if (Interlocked.CompareExchange(ref reservedBytes, next, current) == current)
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
    SessionResourceReceipt Resources);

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
