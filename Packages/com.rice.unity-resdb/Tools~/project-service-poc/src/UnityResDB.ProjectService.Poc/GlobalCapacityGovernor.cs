using System.Diagnostics;

namespace Rice.UnityResDB.ProjectService;

internal enum GlobalCapacityResource
{
    MetadataIo,
    ContentStream,
    Parser,
    Memory
}

internal enum GlobalCapacityLane
{
    IdentityOnly,
    OrdinarySourceHeavy,
    LargeYamlV4
}

internal enum GlobalCapacityAcquireOutcome
{
    Granted,
    Rejected,
    Cancelled,
    TimedOut,
    RolledBack
}

internal sealed record GlobalCapacityLimits(
    int MetadataIoCapacity,
    int ContentStreamCapacity,
    int ParserCapacity,
    int MemoryCapacity)
{
    public void Validate()
    {
        if (MetadataIoCapacity is < 1 or > 1_000_000 ||
            ContentStreamCapacity is < 1 or > 1_000_000 ||
            ParserCapacity is < 1 or > 1_000_000 ||
            MemoryCapacity is < 1 or > 1_000_000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MetadataIoCapacity),
                "Global capacity limits must be positive and bounded.");
        }
    }

    public static GlobalCapacityLimits From(IndexWorkerLimits limits, bool ordinaryV2 = false)
    {
        ArgumentNullException.ThrowIfNull(limits);
        limits.Validate();
        return new GlobalCapacityLimits(
            // Metadata can overlap a single source-heavy route with identity-only work.
            MetadataIoCapacity: 2,
            ContentStreamCapacity: ordinaryV2 ? OrdinaryRouteScheduling.Width(limits) : 1,
            ParserCapacity: limits.ParserConcurrency,
            MemoryCapacity: Math.Max(1, limits.MaximumOpenAttempts));
    }
}

internal sealed record GlobalCapacityRequest(
    int MetadataIo,
    int ContentStream,
    int Parser,
    int Memory,
    GlobalCapacityLane Lane)
{
    public static GlobalCapacityRequest IdentityOnly() => new(
        MetadataIo: 1,
        ContentStream: 0,
        Parser: 0,
        Memory: 1,
        GlobalCapacityLane.IdentityOnly);

    public static GlobalCapacityRequest OrdinaryYaml() => new(
        MetadataIo: 1,
        ContentStream: 1,
        Parser: 1,
        Memory: 1,
        GlobalCapacityLane.OrdinarySourceHeavy);

    public static GlobalCapacityRequest LargeYamlV4() => new(
        MetadataIo: 1,
        ContentStream: 1,
        Parser: 1,
        Memory: 1,
        GlobalCapacityLane.LargeYamlV4);

    public static GlobalCapacityRequest ForRouteOwner(string owner) => owner switch
    {
        IndexWorkerProductionRouteOwners.IdentityOnly => IdentityOnly(),
        IndexWorkerProductionRouteOwners.OrdinaryYaml => OrdinaryYaml(),
        IndexWorkerProductionRouteOwners.LargeYamlV4 => LargeYamlV4(),
        IndexWorkerProductionRouteOwners.DeferredLargeYaml => IdentityOnly(),
        _ => throw new ArgumentException(
            "The production route owner is not a supported capacity lane.",
            nameof(owner))
    };

    public void Validate(GlobalCapacityLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        limits.Validate();
        if (MetadataIo < 0 || ContentStream < 0 || Parser < 0 || Memory < 0 ||
            MetadataIo > 1_000_000 || ContentStream > 1_000_000 ||
            Parser > 1_000_000 || Memory > 1_000_000 ||
            MetadataIo + ContentStream + Parser + Memory == 0 ||
            Lane is not (GlobalCapacityLane.IdentityOnly or
                GlobalCapacityLane.OrdinarySourceHeavy or GlobalCapacityLane.LargeYamlV4))
        {
            throw new ArgumentOutOfRangeException(
                nameof(MetadataIo),
                "A global capacity request is outside its bounded envelope.");
        }
    }

    public int Amount(GlobalCapacityResource resource) => resource switch
    {
        GlobalCapacityResource.MetadataIo => MetadataIo,
        GlobalCapacityResource.ContentStream => ContentStream,
        GlobalCapacityResource.Parser => Parser,
        GlobalCapacityResource.Memory => Memory,
        _ => throw new ArgumentOutOfRangeException(nameof(resource))
    };
}

internal sealed record GlobalCapacityTelemetrySnapshot(
    long RequestedCount,
    long GrantedCount,
    long WaitedCount,
    long RejectedCount,
    long CancelledCount,
    long TimedOutCount,
    long AcquiredCancellationCount,
    long ReleasedCount,
    long RolledBackCount,
    long TotalWaitMicroseconds,
    int CurrentMetadataIo,
    int CurrentContentStream,
    int CurrentParser,
    int CurrentMemory,
    int PeakMetadataIo,
    int PeakContentStream,
    int PeakParser,
    int PeakMemory,
    int ActiveLeaseCount,
    int WaitingCount,
    string LastTerminalReason)
{
    public bool Balanced =>
        CurrentMetadataIo == 0 && CurrentContentStream == 0 &&
        CurrentParser == 0 && CurrentMemory == 0 && ActiveLeaseCount == 0;

    public bool InternallyConsistent =>
        RequestedCount >= 0 && GrantedCount >= 0 && WaitedCount >= 0 &&
        RejectedCount >= 0 && CancelledCount >= 0 && TimedOutCount >= 0 &&
        AcquiredCancellationCount >= 0 && ReleasedCount >= 0 &&
        RolledBackCount >= 0 && TotalWaitMicroseconds >= 0 &&
        CurrentMetadataIo >= 0 && CurrentContentStream >= 0 &&
        CurrentParser >= 0 && CurrentMemory >= 0 && ActiveLeaseCount >= 0 &&
        WaitingCount >= 0 && PeakMetadataIo >= CurrentMetadataIo &&
        PeakContentStream >= CurrentContentStream && PeakParser >= CurrentParser &&
        PeakMemory >= CurrentMemory && WaitedCount >= WaitingCount &&
        AcquiredCancellationCount <= GrantedCount &&
        GrantedCount == ReleasedCount + ActiveLeaseCount &&
        RequestedCount == GrantedCount + RejectedCount + CancelledCount +
            TimedOutCount + RolledBackCount + WaitingCount &&
        !string.IsNullOrWhiteSpace(LastTerminalReason);
}

internal sealed record GlobalCapacityAcquireResult(
    GlobalCapacityAcquireOutcome Outcome,
    string Reason,
    GlobalCapacityLease? Lease,
    long WaitMicroseconds)
{
    public bool IsGranted => Outcome == GlobalCapacityAcquireOutcome.Granted && Lease != null;
}

internal interface IGlobalCapacityFaultInjector
{
    bool FailAfterAcquire(GlobalCapacityResource resource);
}

/// <summary>
/// Process-local, all-or-nothing reservation authority for Fast Worker routes.
/// All state transitions occur under one lock; the fixed dimension order makes
/// acquisition deterministic and prevents a partially held lease from waiting.
/// </summary>
internal sealed class GlobalCapacityGovernor : IDisposable
{
    public const string GrantedReason = "capacity_granted";
    public const string RejectedReason = "capacity_rejected";
    public const string CancelledReason = "capacity_wait_cancelled";
    public const string TimeoutReason = "capacity_wait_timeout";
    public const string PartialAcquireFailureReason = "capacity_partial_acquire_failed";
    public const string DisposedReason = "capacity_governor_disposed";

    private static readonly GlobalCapacityResource[] AcquireOrder =
    {
        GlobalCapacityResource.MetadataIo,
        GlobalCapacityResource.ContentStream,
        GlobalCapacityResource.Parser,
        GlobalCapacityResource.Memory
    };

    private readonly object sync = new();
    private readonly Queue<Waiter> waiters = new();
    private readonly HashSet<GlobalCapacityLease> activeLeases = new();
    private readonly GlobalCapacityLimits limits;
    private readonly TimeSpan defaultMaximumWait;
    private readonly IGlobalCapacityFaultInjector? faultInjector;
    private readonly Action? waiterEnqueued;
    private readonly Func<long> getTimestamp;
    private TaskCompletionSource<bool> changed = NewSignal();
    private long requestedCount;
    private long grantedCount;
    private long waitedCount;
    private long rejectedCount;
    private long cancelledCount;
    private long timedOutCount;
    private long acquiredCancellationCount;
    private long releasedCount;
    private long rolledBackCount;
    private long totalWaitMicroseconds;
    private int currentMetadataIo;
    private int currentContentStream;
    private int currentParser;
    private int currentMemory;
    private int peakMetadataIo;
    private int peakContentStream;
    private int peakParser;
    private int peakMemory;
    private int ordinaryLaneCount;
    private int largeLaneCount;
    private bool disposed;
    private string lastTerminalReason = "none";

    public GlobalCapacityGovernor(
        GlobalCapacityLimits limits,
        TimeSpan? defaultMaximumWait = null,
        IGlobalCapacityFaultInjector? faultInjector = null,
        Action? waiterEnqueued = null,
        Func<long>? timestampProvider = null)
    {
        this.limits = limits ?? throw new ArgumentNullException(nameof(limits));
        this.limits.Validate();
        this.defaultMaximumWait = ValidateWaitBudget(
            defaultMaximumWait ?? TimeSpan.FromSeconds(30));
        this.faultInjector = faultInjector;
        this.waiterEnqueued = waiterEnqueued;
        getTimestamp = timestampProvider ?? new Func<long>(Stopwatch.GetTimestamp);
    }

    public static GlobalCapacityGovernor ForWorker(IndexWorkerLimits limits, bool ordinaryV2 = false)
    {
        return new GlobalCapacityGovernor(GlobalCapacityLimits.From(limits, ordinaryV2));
    }

    internal GlobalCapacityLimits Limits => limits;

    internal int WaitingCount
    {
        get
        {
            lock (sync)
            {
                return CountActiveWaitersNoLock();
            }
        }
    }

    public async ValueTask<GlobalCapacityAcquireResult> AcquireAsync(
        GlobalCapacityRequest request,
        CancellationToken cancellationToken = default,
        TimeSpan? maximumWait = null)
    {
        request.Validate(limits);
        var waitBudget = ValidateWaitBudget(maximumWait ?? defaultMaximumWait);
        Waiter waiter;
        long waitStarted;

        lock (sync)
        {
            requestedCount = checked(requestedCount + 1);
            if (disposed)
            {
                rejectedCount = checked(rejectedCount + 1);
                RecordTerminalNoLock(DisposedReason);
                return new GlobalCapacityAcquireResult(
                    GlobalCapacityAcquireOutcome.Rejected,
                    DisposedReason,
                    null,
                    0);
            }

            if (!FitsWithinLimitsNoLock(request))
            {
                rejectedCount = checked(rejectedCount + 1);
                RecordTerminalNoLock(RejectedReason);
                return new GlobalCapacityAcquireResult(
                    GlobalCapacityAcquireOutcome.Rejected,
                    RejectedReason,
                    null,
                    0);
            }

            if (cancellationToken.IsCancellationRequested)
            {
                cancelledCount = checked(cancelledCount + 1);
                RecordTerminalNoLock(CancelledReason);
                return new GlobalCapacityAcquireResult(
                    GlobalCapacityAcquireOutcome.Cancelled,
                    CancelledReason,
                    null,
                    0);
            }

            PruneCancelledWaitersNoLock();
            if (waiters.Count == 0 && CanGrantNoLock(request))
            {
                var immediate = GrantOrRollbackNoLock(request, waitMicroseconds: 0);
                immediate.Lease?.ObserveCancellation(cancellationToken);
                return immediate;
            }

            waiter = new Waiter(request);
            waiters.Enqueue(waiter);
            waitedCount = checked(waitedCount + 1);
            waitStarted = getTimestamp();
        }

        try
        {
            waiterEnqueued?.Invoke();
        }
        catch
        {
            // The callback is a bounded test observation seam only.
        }

        while (true)
        {
            Task signal;
            TimeSpan remaining;
            lock (sync)
            {
                if (disposed)
                {
                    return CompleteWaiterNoLock(
                        waiter,
                        waitStarted,
                        GlobalCapacityAcquireOutcome.Rejected,
                        DisposedReason);
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    return CompleteWaiterNoLock(
                        waiter,
                        waitStarted,
                        GlobalCapacityAcquireOutcome.Cancelled,
                        CancelledReason);
                }

                PruneCancelledWaitersNoLock();
                remaining = RemainingWaitBudget(
                    waitStarted,
                    waitBudget,
                    getTimestamp());
                if (remaining <= TimeSpan.Zero)
                {
                    return CompleteWaiterNoLock(
                        waiter,
                        waitStarted,
                        GlobalCapacityAcquireOutcome.TimedOut,
                        TimeoutReason);
                }

                if (waiters.Count != 0 && ReferenceEquals(waiters.Peek(), waiter) &&
                    CanGrantNoLock(waiter.Request))
                {
                    waiters.Dequeue();
                    var waited = ToMicroseconds(getTimestamp() - waitStarted);
                    var granted = GrantOrRollbackNoLock(waiter.Request, waited);
                    granted.Lease?.ObserveCancellation(cancellationToken);
                    return granted;
                }

                // Capture the signal while holding the same lock used by PulseNoLock.
                // A release cannot be lost between the state check and the await.
                signal = changed.Task;
            }

            try
            {
                await signal.WaitAsync(remaining, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                lock (sync)
                {
                    return CompleteWaiterNoLock(
                        waiter,
                        waitStarted,
                        GlobalCapacityAcquireOutcome.Cancelled,
                        CancelledReason);
                }
            }
            catch (TimeoutException)
            {
                lock (sync)
                {
                    return CompleteWaiterNoLock(
                        waiter,
                        waitStarted,
                        GlobalCapacityAcquireOutcome.TimedOut,
                        TimeoutReason);
                }
            }
        }
    }

    public GlobalCapacityTelemetrySnapshot CaptureTelemetry()
    {
        lock (sync)
        {
            return new GlobalCapacityTelemetrySnapshot(
                requestedCount,
                grantedCount,
                waitedCount,
                rejectedCount,
                cancelledCount,
                timedOutCount,
                acquiredCancellationCount,
                releasedCount,
                rolledBackCount,
                totalWaitMicroseconds,
                currentMetadataIo,
                currentContentStream,
                currentParser,
                currentMemory,
                peakMetadataIo,
                peakContentStream,
                peakParser,
                peakMemory,
                activeLeases.Count,
                CountActiveWaitersNoLock(),
                lastTerminalReason);
        }
    }

    public void AssertBalanced()
    {
        var snapshot = CaptureTelemetry();
        if (!snapshot.Balanced || snapshot.WaitingCount != 0 ||
            !snapshot.InternallyConsistent)
        {
            throw new InvalidOperationException(
                "Global capacity reservations were not balanced at terminal state.");
        }
    }

    internal void MarkAcquiredCancellation(GlobalCapacityLease lease)
    {
        lock (sync)
        {
            if (!activeLeases.Contains(lease) || lease.CancellationRecorded)
            {
                return;
            }

            lease.CancellationRecorded = true;
            acquiredCancellationCount = checked(acquiredCancellationCount + 1);
            RecordTerminalNoLock(CancelledReason);
        }
    }

    internal void Release(GlobalCapacityLease lease)
    {
        lock (sync)
        {
            if (!activeLeases.Remove(lease))
            {
                return;
            }

            currentMetadataIo -= lease.Request.MetadataIo;
            currentContentStream -= lease.Request.ContentStream;
            currentParser -= lease.Request.Parser;
            currentMemory -= lease.Request.Memory;
            if (lease.Request.Lane == GlobalCapacityLane.OrdinarySourceHeavy)
            {
                ordinaryLaneCount--;
            }
            else if (lease.Request.Lane == GlobalCapacityLane.LargeYamlV4)
            {
                largeLaneCount--;
            }

            releasedCount = checked(releasedCount + 1);
            RecordTerminalNoLock("capacity_released");
            PulseNoLock();
        }
    }

    public void Dispose()
    {
        lock (sync)
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            if (activeLeases.Count != 0)
            {
                RecordTerminalNoLock("capacity_dispose_with_active_leases");
            }
            else
            {
                RecordTerminalNoLock(DisposedReason);
            }

            PulseNoLock();
        }
    }

    private GlobalCapacityAcquireResult CompleteWaiterNoLock(
        Waiter waiter,
        long waitStarted,
        GlobalCapacityAcquireOutcome outcome,
        string reason)
    {
        var waited = ToMicroseconds(getTimestamp() - waitStarted);
        if (!waiter.Cancelled)
        {
            waiter.Cancelled = true;
            switch (outcome)
            {
                case GlobalCapacityAcquireOutcome.Cancelled:
                    cancelledCount = checked(cancelledCount + 1);
                    break;
                case GlobalCapacityAcquireOutcome.TimedOut:
                    timedOutCount = checked(timedOutCount + 1);
                    break;
                case GlobalCapacityAcquireOutcome.Rejected:
                    rejectedCount = checked(rejectedCount + 1);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(outcome));
            }

            totalWaitMicroseconds = checked(totalWaitMicroseconds + waited);
            RecordTerminalNoLock(reason);
            PruneCancelledWaitersNoLock();
            PulseNoLock();
        }

        return new GlobalCapacityAcquireResult(outcome, reason, null, waited);
    }

    private GlobalCapacityAcquireResult GrantOrRollbackNoLock(
        GlobalCapacityRequest request,
        long waitMicroseconds)
    {
        var acquired = new List<(GlobalCapacityResource Resource, int Amount)>(4);
        try
        {
            foreach (var resource in AcquireOrder)
            {
                var amount = request.Amount(resource);
                if (amount == 0)
                {
                    continue;
                }

                AddReservedNoLock(resource, amount);
                acquired.Add((resource, amount));
                if (faultInjector?.FailAfterAcquire(resource) == true)
                {
                    throw new InvalidOperationException("Injected global capacity acquisition failure.");
                }
            }

            var lease = new GlobalCapacityLease(this, request);
            activeLeases.Add(lease);
            if (request.Lane == GlobalCapacityLane.OrdinarySourceHeavy)
            {
                ordinaryLaneCount++;
            }
            else if (request.Lane == GlobalCapacityLane.LargeYamlV4)
            {
                largeLaneCount++;
            }

            grantedCount = checked(grantedCount + 1);
            RecordTerminalNoLock(GrantedReason);
            UpdatePeaksNoLock();
            PulseNoLock();
            if (waitMicroseconds != 0)
            {
                totalWaitMicroseconds = checked(totalWaitMicroseconds + waitMicroseconds);
            }
            return new GlobalCapacityAcquireResult(
                GlobalCapacityAcquireOutcome.Granted,
                GrantedReason,
                lease,
                waitMicroseconds);
        }
        catch
        {
            for (var index = acquired.Count - 1; index >= 0; index--)
            {
                SubtractReservedNoLock(acquired[index].Resource, acquired[index].Amount);
            }

            rolledBackCount = checked(rolledBackCount + 1);
            RecordTerminalNoLock(PartialAcquireFailureReason);
            PulseNoLock();
            if (waitMicroseconds != 0)
            {
                totalWaitMicroseconds = checked(totalWaitMicroseconds + waitMicroseconds);
            }

            return new GlobalCapacityAcquireResult(
                GlobalCapacityAcquireOutcome.RolledBack,
                PartialAcquireFailureReason,
                null,
                waitMicroseconds);
        }
    }

    private bool FitsWithinLimitsNoLock(GlobalCapacityRequest request)
    {
        return request.MetadataIo <= limits.MetadataIoCapacity &&
            request.ContentStream <= limits.ContentStreamCapacity &&
            request.Parser <= limits.ParserCapacity &&
            request.Memory <= limits.MemoryCapacity;
    }

    private bool CanGrantNoLock(GlobalCapacityRequest request)
    {
        if (request.Lane == GlobalCapacityLane.OrdinarySourceHeavy && largeLaneCount != 0 ||
            request.Lane == GlobalCapacityLane.LargeYamlV4 && ordinaryLaneCount != 0)
        {
            return false;
        }

        return currentMetadataIo + request.MetadataIo <= limits.MetadataIoCapacity &&
            currentContentStream + request.ContentStream <= limits.ContentStreamCapacity &&
            currentParser + request.Parser <= limits.ParserCapacity &&
            currentMemory + request.Memory <= limits.MemoryCapacity;
    }

    private void AddReservedNoLock(GlobalCapacityResource resource, int amount)
    {
        switch (resource)
        {
            case GlobalCapacityResource.MetadataIo:
                currentMetadataIo = checked(currentMetadataIo + amount);
                break;
            case GlobalCapacityResource.ContentStream:
                currentContentStream = checked(currentContentStream + amount);
                break;
            case GlobalCapacityResource.Parser:
                currentParser = checked(currentParser + amount);
                break;
            case GlobalCapacityResource.Memory:
                currentMemory = checked(currentMemory + amount);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(resource));
        }

    }

    private void SubtractReservedNoLock(GlobalCapacityResource resource, int amount)
    {
        switch (resource)
        {
            case GlobalCapacityResource.MetadataIo:
                currentMetadataIo -= amount;
                break;
            case GlobalCapacityResource.ContentStream:
                currentContentStream -= amount;
                break;
            case GlobalCapacityResource.Parser:
                currentParser -= amount;
                break;
            case GlobalCapacityResource.Memory:
                currentMemory -= amount;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(resource));
        }
    }

    private void UpdatePeaksNoLock()
    {
        peakMetadataIo = Math.Max(peakMetadataIo, currentMetadataIo);
        peakContentStream = Math.Max(peakContentStream, currentContentStream);
        peakParser = Math.Max(peakParser, currentParser);
        peakMemory = Math.Max(peakMemory, currentMemory);
    }

    private void PruneCancelledWaitersNoLock()
    {
        while (waiters.Count != 0 && waiters.Peek().Cancelled)
        {
            waiters.Dequeue();
        }
    }

    private int CountActiveWaitersNoLock()
    {
        return waiters.Count(value => !value.Cancelled);
    }

    private void RecordTerminalNoLock(string reason)
    {
        lastTerminalReason = reason;
    }

    private void PulseNoLock()
    {
        var previous = changed;
        changed = NewSignal();
        previous.TrySetResult(true);
    }

    private static TaskCompletionSource<bool> NewSignal()
    {
        return new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private static TimeSpan ValidateWaitBudget(TimeSpan value)
    {
        if (value <= TimeSpan.Zero || value == Timeout.InfiniteTimeSpan ||
            value > TimeSpan.FromMinutes(5))
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                "Global capacity waits must be finite, positive, and bounded.");
        }

        return value;
    }

    private static TimeSpan RemainingWaitBudget(
        long waitStarted,
        TimeSpan waitBudget,
        long currentTimestamp)
    {
        var elapsed = currentTimestamp <= waitStarted
            ? TimeSpan.Zero
            : Stopwatch.GetElapsedTime(waitStarted, currentTimestamp);
        return elapsed >= waitBudget ? TimeSpan.Zero : waitBudget - elapsed;
    }

    private static long ToMicroseconds(long stopwatchTicks)
    {
        if (stopwatchTicks <= 0)
        {
            return 0;
        }

        return (long)Math.Round(
            stopwatchTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private sealed class Waiter
    {
        public Waiter(GlobalCapacityRequest request)
        {
            Request = request;
        }

        public GlobalCapacityRequest Request { get; }

        public bool Cancelled { get; set; }
    }
}

internal sealed class GlobalCapacityLease : IDisposable
{
    private readonly GlobalCapacityGovernor owner;
    private CancellationTokenRegistration cancellationRegistration;
    private int released;

    internal GlobalCapacityLease(
        GlobalCapacityGovernor owner,
        GlobalCapacityRequest request)
    {
        this.owner = owner;
        Request = request;
    }

    internal GlobalCapacityRequest Request { get; }

    internal bool CancellationRecorded { get; set; }

    internal void ObserveCancellation(CancellationToken cancellationToken)
    {
        if (cancellationToken.CanBeCanceled)
        {
            cancellationRegistration = cancellationToken.Register(
                static state =>
                {
                    var lease = (GlobalCapacityLease)state!;
                    lease.owner.MarkAcquiredCancellation(lease);
                },
                this);
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref released, 1) != 0)
        {
            return;
        }

        cancellationRegistration.Dispose();
        owner.Release(this);
    }
}
