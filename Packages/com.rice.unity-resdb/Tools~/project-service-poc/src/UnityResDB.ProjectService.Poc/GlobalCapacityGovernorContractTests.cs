using System.Diagnostics;

namespace Rice.UnityResDB.ProjectService;

internal static class GlobalCapacityGovernorContractTests
{
    private static readonly (string Name, Action<ProjectServicePaths> Run)[] Fixtures =
    {
        ("successful_admission_has_balanced_release", SuccessfulAdmissionHasBalancedRelease),
        ("contention_waits_in_bounded_fifo_order", ContentionWaitsInBoundedFifoOrder),
        ("waiting_cancellation_is_distinct_and_balanced", WaitingCancellationIsDistinctAndBalanced),
        ("waiting_deadline_is_distinct_and_balanced", WaitingDeadlineIsDistinctAndBalanced),
        ("expired_head_times_out_before_released_capacity_can_grant", ExpiredHeadTimesOutBeforeReleasedCapacityCanGrant),
        ("governor_dispose_wakes_waiters_fail_closed", GovernorDisposeWakesWaitersFailClosed),
        ("acquired_cancellation_is_observed_before_release", AcquiredCancellationIsObservedBeforeRelease),
        ("capacity_overflow_is_explicitly_rejected", CapacityOverflowIsExplicitlyRejected),
        ("partial_acquire_failure_rolls_back_all_dimensions", PartialAcquireFailureRollsBackAllDimensions),
        ("ordinary_and_large_lanes_are_mutually_exclusive", OrdinaryAndLargeLanesAreMutuallyExclusive),
        ("production_session_uses_shared_capacity_governor", ProductionSessionUsesSharedCapacityGovernor),
        ("capacity_failure_preserves_prior_active_generation", CapacityFailurePreservesPriorActiveGeneration)
    };

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return Fixtures.Select(value => RunOne(paths, value.Name, value.Run)).ToArray();
    }

    private static ContractFixtureResult RunOne(
        ProjectServicePaths paths,
        string name,
        Action<ProjectServicePaths> run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            run(paths);
            stopwatch.Stop();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch), null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void SuccessfulAdmissionHasBalancedRelease(ProjectServicePaths paths)
    {
        _ = paths;
        using var governor = CreateGovernor(new GlobalCapacityLimits(2, 1, 2, 2));
        var lease = Grant(governor, GlobalCapacityRequest.OrdinaryYaml());
        var held = governor.CaptureTelemetry();
        Require(
            held.GrantedCount == 1 && held.CurrentMetadataIo == 1 &&
            held.CurrentContentStream == 1 && held.CurrentParser == 1 &&
            held.CurrentMemory == 1 && held.ActiveLeaseCount == 1 &&
            held.PeakContentStream == 1,
            "A granted reservation did not account for every requested dimension.");

        lease.Dispose();
        lease.Dispose();
        governor.AssertBalanced();
        var released = governor.CaptureTelemetry();
        Require(
            released.ReleasedCount == 1 && released.RolledBackCount == 0 &&
            released.Balanced && released.InternallyConsistent,
            "Release was not idempotent or did not return all capacity.");
    }

    private static void ContentionWaitsInBoundedFifoOrder(ProjectServicePaths paths)
    {
        _ = paths;
        var waiterQueued = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        using var governor = CreateGovernor(
            new GlobalCapacityLimits(2, 1, 2, 2),
            waiterEnqueued: () => waiterQueued.TrySetResult(true));
        using var first = Grant(governor, GlobalCapacityRequest.OrdinaryYaml());
        var pending = governor.AcquireAsync(
                GlobalCapacityRequest.OrdinaryYaml(),
                CancellationToken.None,
                TimeSpan.FromSeconds(2))
            .AsTask();
        waiterQueued.Task.GetAwaiter().GetResult();
        Require(governor.WaitingCount == 1, "Contention did not enqueue one bounded waiter.");

        first.Dispose();
        var second = pending.GetAwaiter().GetResult();
        Require(
            second.IsGranted && second.WaitMicroseconds >= 0 &&
            governor.CaptureTelemetry().WaitedCount == 1,
            "A released reservation did not wake its bounded waiter.");
        second.Lease!.Dispose();
        governor.AssertBalanced();
        var snapshot = governor.CaptureTelemetry();
        Require(
            snapshot.GrantedCount == 2 && snapshot.ReleasedCount == 2 &&
            snapshot.TotalWaitMicroseconds >= 0 && snapshot.InternallyConsistent,
            "Contention telemetry was not monotonic and balanced.");
    }

    private static void WaitingCancellationIsDistinctAndBalanced(ProjectServicePaths paths)
    {
        _ = paths;
        var waiterQueued = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        using var governor = CreateGovernor(
            new GlobalCapacityLimits(2, 1, 2, 2),
            waiterEnqueued: () => waiterQueued.TrySetResult(true));
        using var held = Grant(governor, GlobalCapacityRequest.OrdinaryYaml());
        using var cancellation = new CancellationTokenSource();
        var pending = governor.AcquireAsync(
                GlobalCapacityRequest.OrdinaryYaml(),
                cancellation.Token,
                TimeSpan.FromSeconds(2))
            .AsTask();
        waiterQueued.Task.GetAwaiter().GetResult();
        cancellation.Cancel();
        var result = pending.GetAwaiter().GetResult();
        Require(
            result.Outcome == GlobalCapacityAcquireOutcome.Cancelled &&
            result.Reason == GlobalCapacityGovernor.CancelledReason &&
            result.Lease == null,
            "Waiting cancellation did not return its distinct fail-closed outcome.");
        held.Dispose();
        governor.AssertBalanced();
        var snapshot = governor.CaptureTelemetry();
        Require(
            snapshot.CancelledCount == 1 && snapshot.ReleasedCount == 1 &&
            snapshot.WaitingCount == 0 && snapshot.InternallyConsistent,
            "Cancelled wait left a waiter or reservation behind.");
    }

    private static void AcquiredCancellationIsObservedBeforeRelease(ProjectServicePaths paths)
    {
        _ = paths;
        using var governor = CreateGovernor(new GlobalCapacityLimits(2, 1, 2, 2));
        using var cancellation = new CancellationTokenSource();
        var lease = Grant(
            governor,
            GlobalCapacityRequest.IdentityOnly(),
            cancellation.Token);
        cancellation.Cancel();
        var cancelled = governor.CaptureTelemetry();
        Require(
            cancelled.AcquiredCancellationCount == 1 &&
            cancelled.CurrentMetadataIo == 1 && cancelled.CurrentMemory == 1,
            "Cancellation after acquisition was not observed without losing ownership.");
        lease.Dispose();
        governor.AssertBalanced();
    }

    private static void WaitingDeadlineIsDistinctAndBalanced(ProjectServicePaths paths)
    {
        _ = paths;
        using var governor = CreateGovernor(new GlobalCapacityLimits(2, 1, 2, 2));
        using var held = Grant(governor, GlobalCapacityRequest.OrdinaryYaml());
        var result = governor.AcquireAsync(
                GlobalCapacityRequest.OrdinaryYaml(),
                CancellationToken.None,
                TimeSpan.FromMilliseconds(50))
            .AsTask().GetAwaiter().GetResult();
        Require(
            result.Outcome == GlobalCapacityAcquireOutcome.TimedOut &&
            result.Reason == GlobalCapacityGovernor.TimeoutReason &&
            result.Lease == null,
            "A bounded capacity deadline did not return its distinct fail-closed outcome.");
        held.Dispose();
        governor.AssertBalanced();
        var snapshot = governor.CaptureTelemetry();
        Require(
            snapshot.TimedOutCount == 1 && snapshot.CancelledCount == 0 &&
            snapshot.WaitedCount == 1 && snapshot.WaitingCount == 0 &&
            snapshot.InternallyConsistent,
            "A timed-out waiter leaked capacity or was reported as cancellation.");
    }

    private static void GovernorDisposeWakesWaitersFailClosed(ProjectServicePaths paths)
    {
        _ = paths;
        var waiterQueued = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        using var governor = CreateGovernor(
            new GlobalCapacityLimits(2, 1, 2, 2),
            waiterEnqueued: () => waiterQueued.TrySetResult(true));
        using var held = Grant(governor, GlobalCapacityRequest.OrdinaryYaml());
        var pending = governor.AcquireAsync(
                GlobalCapacityRequest.OrdinaryYaml(),
                CancellationToken.None,
                TimeSpan.FromSeconds(2))
            .AsTask();
        waiterQueued.Task.GetAwaiter().GetResult();
        governor.Dispose();
        var result = pending.GetAwaiter().GetResult();
        Require(
            result.Outcome == GlobalCapacityAcquireOutcome.Rejected &&
            result.Reason == GlobalCapacityGovernor.DisposedReason &&
            result.Lease == null && governor.WaitingCount == 0,
            "Governor disposal did not wake and reject its queued waiter.");
        held.Dispose();
        governor.AssertBalanced();
    }

    private static void ExpiredHeadTimesOutBeforeReleasedCapacityCanGrant(
        ProjectServicePaths paths)
    {
        _ = paths;
        var clock = new ManualMonotonicClock();
        var waiterQueued = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        using var governor = CreateGovernor(
            new GlobalCapacityLimits(2, 1, 2, 2),
            waiterEnqueued: () => waiterQueued.TrySetResult(true),
            timestampProvider: clock.GetTimestamp);
        using var held = Grant(governor, GlobalCapacityRequest.OrdinaryYaml());
        var pending = governor.AcquireAsync(
                GlobalCapacityRequest.OrdinaryYaml(),
                CancellationToken.None,
                TimeSpan.FromSeconds(2))
            .AsTask();
        waiterQueued.Task.GetAwaiter().GetResult();

        clock.Advance(TimeSpan.FromSeconds(3));
        held.Dispose();
        var result = pending.GetAwaiter().GetResult();
        Require(
            result.Outcome == GlobalCapacityAcquireOutcome.TimedOut &&
            result.Reason == GlobalCapacityGovernor.TimeoutReason &&
            result.Lease == null,
            "A FIFO head was granted after its frozen capacity deadline elapsed.");
        governor.AssertBalanced();
        var snapshot = governor.CaptureTelemetry();
        Require(
            snapshot.RequestedCount == 2 && snapshot.GrantedCount == 1 &&
            snapshot.ReleasedCount == 1 && snapshot.TimedOutCount == 1 &&
            snapshot.WaitedCount == 1 && snapshot.WaitingCount == 0 &&
            snapshot.ActiveLeaseCount == 0 && snapshot.InternallyConsistent,
            "Deadline-before-grant did not leave balanced reservation telemetry.");
    }

    private static void CapacityOverflowIsExplicitlyRejected(ProjectServicePaths paths)
    {
        _ = paths;
        using var governor = CreateGovernor(new GlobalCapacityLimits(1, 1, 1, 1));
        var result = governor.AcquireAsync(
                new GlobalCapacityRequest(
                    MetadataIo: 2,
                    ContentStream: 0,
                    Parser: 0,
                    Memory: 1,
                    GlobalCapacityLane.IdentityOnly),
                CancellationToken.None,
                TimeSpan.FromSeconds(1))
            .GetAwaiter().GetResult();
        Require(
            result.Outcome == GlobalCapacityAcquireOutcome.Rejected &&
            result.Reason == GlobalCapacityGovernor.RejectedReason &&
            result.Lease == null,
            "A request larger than a configured dimension was not rejected explicitly.");
        governor.AssertBalanced();
        Require(
            governor.CaptureTelemetry().RejectedCount == 1,
            "Capacity rejection telemetry did not record the rejected request.");
    }

    private static void PartialAcquireFailureRollsBackAllDimensions(ProjectServicePaths paths)
    {
        _ = paths;
        using var governor = CreateGovernor(
            new GlobalCapacityLimits(2, 1, 2, 2),
            faultInjector: new FailAfterDimension(GlobalCapacityResource.ContentStream));
        var result = governor.AcquireAsync(
                GlobalCapacityRequest.OrdinaryYaml(),
                CancellationToken.None,
                TimeSpan.FromSeconds(1))
            .GetAwaiter().GetResult();
        Require(
            result.Outcome == GlobalCapacityAcquireOutcome.RolledBack &&
            result.Reason == GlobalCapacityGovernor.PartialAcquireFailureReason &&
            result.Lease == null,
            "A partial acquisition failure did not return its rollback outcome.");
        governor.AssertBalanced();
        var snapshot = governor.CaptureTelemetry();
        Require(
            snapshot.RolledBackCount == 1 && snapshot.GrantedCount == 0 &&
            snapshot.CurrentMetadataIo == 0 && snapshot.CurrentContentStream == 0 &&
            snapshot.CurrentParser == 0 && snapshot.CurrentMemory == 0 &&
            snapshot.InternallyConsistent,
            "Partial acquisition leaked one or more dimensions.");
    }

    private static void OrdinaryAndLargeLanesAreMutuallyExclusive(ProjectServicePaths paths)
    {
        _ = paths;
        var waiterQueued = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        using var governor = CreateGovernor(
            new GlobalCapacityLimits(4, 2, 2, 4),
            waiterEnqueued: () => waiterQueued.TrySetResult(true));
        using var ordinary = Grant(governor, GlobalCapacityRequest.OrdinaryYaml());
        var pending = governor.AcquireAsync(
                GlobalCapacityRequest.LargeYamlV4(),
                CancellationToken.None,
                TimeSpan.FromSeconds(2))
            .AsTask();
        waiterQueued.Task.GetAwaiter().GetResult();
        Require(
            governor.CaptureTelemetry().CurrentContentStream == 1 &&
            governor.WaitingCount == 1,
            "The large-YAML lane bypassed ordinary source-heavy exclusion.");
        ordinary.Dispose();
        var large = pending.GetAwaiter().GetResult();
        Require(large.IsGranted, "The mutually exclusive lane was not reusable after release.");
        large.Lease!.Dispose();
        governor.AssertBalanced();
    }

    private static void ProductionSessionUsesSharedCapacityGovernor(ProjectServicePaths paths)
    {
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "capacity-production",
            NullSourceEpochProductionObserver.Instance);
        var targetGuid = GuidFor(900);
        fixture.AddIdentityOnly("Assets/Generated.cs", GuidFor(1));
        fixture.AddOrdinaryYaml("Assets/Generated.asset", GuidFor(2), targetGuid);
        fixture.AddLargeYaml("Assets/Generated.unity", GuidFor(3), targetGuid);
        var result = fixture.Run();
        var session = fixture.Factory.LastSession ?? throw new InvalidOperationException(
            "The production capacity fixture did not retain its session.");
        var telemetry = fixture.Factory.CapacityGovernor.CaptureTelemetry();
        Require(
            result.Published && result.Epoch?.Proof != null &&
            session.Manifest?.Descriptor.IndexedRecordCount == 3 &&
            fixture.Factory.CreateCount == 1 && session.IsDisposed &&
            session.WatcherDisposed && !Directory.Exists(fixture.WorkerPaths.CandidateRoot) &&
            session.Metrics.Aggregator.WriterConnectionCount == 1 &&
            telemetry.GrantedCount == 3 && telemetry.ReleasedCount == 3 &&
            telemetry.RejectedCount == 0 && telemetry.RolledBackCount == 0 &&
            telemetry.Balanced && telemetry.InternallyConsistent &&
            telemetry.PeakContentStream == 1 &&
            telemetry.PeakMemory >= 1,
            "The production session did not use one balanced Governor across all routes.");
    }

    private static void CapacityFailurePreservesPriorActiveGeneration(ProjectServicePaths paths)
    {
        using var governor = CreateGovernor(
            new GlobalCapacityLimits(2, 1, 1, 4),
            faultInjector: new FailAfterDimension(GlobalCapacityResource.MetadataIo));
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "capacity-failure",
            NullSourceEpochProductionObserver.Instance,
            capacityGovernor: governor);
        fixture.AddIdentityOnly("Assets/Generated.cs", GuidFor(10));
        fixture.SeedPriorGeneration();
        var prior = fixture.Publisher.ReadActive()?.Generation ?? throw new InvalidOperationException(
            "The capacity failure fixture did not create its prior generation.");
        var result = fixture.Run();
        var telemetry = governor.CaptureTelemetry();
        Require(
            result.Outcome == SourceEpochOutcome.Failed && !result.Published &&
            result.Epoch?.Proof == null &&
            fixture.Publisher.ReadActive()?.Generation == prior &&
            telemetry.RolledBackCount == 1 && telemetry.Balanced &&
            telemetry.InternallyConsistent &&
            !Directory.Exists(fixture.WorkerPaths.CandidateRoot) &&
            fixture.Factory.LastSession is
            {
                CandidateState: SourceEpochWorkerCandidateState.Aborted,
                IsDisposed: true,
                WatcherDisposed: true
            },
            "Capacity failure published partial state or replaced the prior generation.");
    }

    private static GlobalCapacityGovernor CreateGovernor(
        GlobalCapacityLimits limits,
        IGlobalCapacityFaultInjector? faultInjector = null,
        Action? waiterEnqueued = null,
        Func<long>? timestampProvider = null)
    {
        return new GlobalCapacityGovernor(
            limits,
            defaultMaximumWait: TimeSpan.FromSeconds(2),
            faultInjector,
            waiterEnqueued,
            timestampProvider);
    }

    private static GlobalCapacityLease Grant(
        GlobalCapacityGovernor governor,
        GlobalCapacityRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = governor.AcquireAsync(
                request,
                cancellationToken,
                TimeSpan.FromSeconds(2))
            .GetAwaiter().GetResult();
        if (!result.IsGranted || result.Lease == null)
        {
            throw new InvalidOperationException(
                "The focused fixture could not obtain its expected capacity lease.");
        }

        return result.Lease;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static string GuidFor(int seed)
    {
        return seed.ToString("x32", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static long ToMicroseconds(Stopwatch stopwatch)
    {
        return (long)Math.Round(
            stopwatch.ElapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private sealed class FailAfterDimension : IGlobalCapacityFaultInjector
    {
        private readonly GlobalCapacityResource target;

        public FailAfterDimension(GlobalCapacityResource target)
        {
            this.target = target;
        }

        public bool FailAfterAcquire(GlobalCapacityResource resource) => resource == target;
    }

    private sealed class ManualMonotonicClock
    {
        private long timestamp;

        public long GetTimestamp() => Interlocked.Read(ref timestamp);

        public void Advance(TimeSpan duration)
        {
            if (duration <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(duration));
            }

            var stopwatchTicks = checked((long)Math.Ceiling(
                duration.TotalSeconds * Stopwatch.Frequency));
            Interlocked.Add(ref timestamp, stopwatchTicks);
        }
    }
}
