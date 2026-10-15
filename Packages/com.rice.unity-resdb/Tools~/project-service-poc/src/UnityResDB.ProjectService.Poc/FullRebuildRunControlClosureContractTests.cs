using System.Diagnostics;
using System.Text;

namespace Rice.UnityResDB.ProjectService;

internal static class FullRebuildRunControlClosureContractTests
{
    public const int ExpectedFixtureCount = 10;

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var cases = new (string Name, Action Run)[]
        {
            ("explicit_budget_command_contract", () => ExplicitBudgetCommandContract(paths)),
            ("performance_targets_are_not_stop_lines", PerformanceTargetsAreNotStopLines),
            ("recovery_counts_downtime_from_claim", RecoveryCountsDowntimeFromClaim),
            ("monotonic_expiry_requests_cooperative_cancel", MonotonicExpiryRequestsCooperativeCancel),
            ("handoff_persists_budget_without_raw_ticks", () => HandoffPersistsBudgetWithoutRawTicks(paths)),
            ("bounded_failure_diagnostics", () => BoundedFailureDiagnostics(paths)),
            ("failed_and_cancelled_progress_is_retained", () => FailedAndCancelledProgressIsRetained(paths)),
            ("metric_units_and_overlap_are_explicit", MetricUnitsAndOverlapAreExplicit)
        };
        var results = new List<ContractFixtureResult>(ExpectedFixtureCount);
        foreach (var fixture in cases)
        {
            var result = RunOne(fixture.Name, fixture.Run);
            results.Add(result);
            if (!result.Passed)
                return results;
        }

        foreach (var result in ExternalControlContractTests.RunRebuildRunControlFocused(paths))
        {
            results.Add(result);
            if (!result.Passed)
                break;
        }
        return results;
    }

    private static void ExplicitBudgetCommandContract(ProjectServicePaths parent)
    {
        using var harness = new FullRebuildV2ActivationContractTests.ActivationHarness(
            parent,
            "run-budget-command");
        var configuration = harness.Configuration;
        var valid = new ExternalEditorCommand(
            ExternalControlProtocol.CommandAuthority,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            Guid.NewGuid().ToString("D"),
            ExternalControlProtocol.CommandSchema,
            configuration.ConfigurationHash,
            "2026-10-09T00:00:00Z",
            configuration.InstanceId,
            configuration.PackageVersion,
            configuration.ProjectId,
            750_000);
        valid.Validate(configuration);
        var canonical = Encoding.UTF8.GetString(valid.ToCanonicalBytes());
        Require(canonical.Contains("\"stop_budget_milliseconds\":750000", StringComparison.Ordinal),
            "The explicit 750000ms fixture was not canonical command evidence.");

        RequireThrows<ProjectServiceContractException>(
            () => (valid with { StopBudgetMilliseconds = 0 }).Validate(configuration),
            "A Full Rebuild without an explicit budget was admitted.");
        RequireThrows<ProjectServiceContractException>(
            () => (valid with { StopBudgetMilliseconds = -1 }).Validate(configuration),
            "A negative Full Rebuild budget was admitted.");
        RequireThrows<ProjectServiceContractException>(
            () => (valid with { Command = "incremental_index" }).Validate(configuration),
            "A non-Full-Rebuild command carried a stop budget.");
    }

    private static void PerformanceTargetsAreNotStopLines()
    {
        var admission = new DateTimeOffset(2026, 10, 9, 0, 0, 0, TimeSpan.Zero);
        var budget = FullRebuildRunBudget.Create(750_000, ExternalControlProtocol.FormatUtc(admission));
        Require(FullRebuildRunBudget.PerformanceAcceptanceTargetMilliseconds == 600_000 &&
                FullRebuildRunBudget.LaterOptimizationTargetMilliseconds == 300_000 &&
                budget.RemainingMilliseconds(admission.AddMilliseconds(300_000)) == 450_000 &&
                budget.RemainingMilliseconds(admission.AddMilliseconds(600_000)) == 150_000,
            "A performance target was treated as a cancellation boundary.");
    }

    private static void RecoveryCountsDowntimeFromClaim()
    {
        var admission = new DateTimeOffset(2026, 10, 9, 1, 0, 0, TimeSpan.Zero);
        var budget = FullRebuildRunBudget.Create(750_000, ExternalControlProtocol.FormatUtc(admission));
        var afterServiceDowntime = budget.RemainingMilliseconds(admission.AddMilliseconds(425_125));
        var recoveredAgain = budget.RemainingMilliseconds(admission.AddMilliseconds(700_000));
        Require(budget.AdmissionUtc == ExternalControlProtocol.FormatUtc(admission) &&
                budget.DeadlineUnixMilliseconds == admission.AddMilliseconds(750_000)
                    .ToUnixTimeMilliseconds() &&
                afterServiceDowntime == 324_875 && recoveredAgain == 50_000,
            "Recovery reset the claim-origin deadline or excluded Service downtime.");
    }

    private static void MonotonicExpiryRequestsCooperativeCancel()
    {
        var admission = new DateTimeOffset(2026, 10, 9, 2, 0, 0, TimeSpan.Zero);
        var budget = FullRebuildRunBudget.Create(750_000, ExternalControlProtocol.FormatUtc(admission));
        var clock = new FakeMonotonicClock(1_000, 1_000);
        var running = new FullRebuildMonotonicBudget(
            budget,
            admission.AddMilliseconds(100_000),
            clock);
        clock.Timestamp += 649_999;
        Require(running.RemainingMilliseconds == 1 && !running.IsExpired,
            "The process-local budget expired before its remaining duration.");
        clock.Timestamp++;
        var deadline = new IndexWorkerCancellationDeadline(1_000);
        Require(running.IsExpired && deadline.Observe(
                    cancellationRequested: false,
                    elapsedLimitReached: true,
                    elapsedMilliseconds: 650_000) &&
                !deadline.IsExpired(650_999) && deadline.IsExpired(651_000),
            "Budget expiry did not initiate cooperative cancellation before bounded cleanup.");
    }

    private static void HandoffPersistsBudgetWithoutRawTicks(ProjectServicePaths parent)
    {
        using var harness = new FullRebuildV2ActivationContractTests.ActivationHarness(
            parent,
            "run-budget-handoff");
        var commandId = Guid.NewGuid().ToString("D");
        var original = harness.WriteHandoff(
            commandId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        var admission = new DateTimeOffset(2026, 10, 9, 3, 0, 0, TimeSpan.Zero);
        var handoff = original with
        {
            RunBudget = FullRebuildRunBudget.Create(
                750_000,
                ExternalControlProtocol.FormatUtc(admission))
        };
        handoff.Validate(harness.Paths);
        var canonical = Encoding.UTF8.GetString(ExternalControlProtocol.SerializeCanonical(handoff));
        Require(canonical.Contains("\"stop_budget_milliseconds\":750000", StringComparison.Ordinal) &&
                canonical.Contains("\"admission_utc\":\"2026-10-09T03:00:00Z\"", StringComparison.Ordinal) &&
                canonical.Contains("\"deadline_unix_milliseconds\"", StringComparison.Ordinal) &&
                !canonical.Contains("monotonic", StringComparison.OrdinalIgnoreCase) &&
                !canonical.Contains("stopwatch", StringComparison.OrdinalIgnoreCase),
            "The handoff omitted recovery budget evidence or persisted process-local clock state.");
    }

    private static void BoundedFailureDiagnostics(ProjectServicePaths paths)
    {
        Exception failure;
        try
        {
            ThrowInjectedLaunchFailure();
            throw new InvalidOperationException("The injected failure did not throw.");
        }
        catch (Exception exception)
        {
            failure = new InvalidOperationException("launcher wrapper", exception);
        }
        var handoffPath = Path.Combine(paths.RunRoot, "diagnostics", "handoff.json");
        var diagnostic = ProductionFastFullRebuildJob.CaptureLaunchDiagnostic(
            "process_start",
            failure,
            paths,
            typeof(ProjectServiceRuntime).Assembly.Location,
            handoffPath);
        Require(diagnostic.Operation == "fast_worker_launcher.process_start" &&
                diagnostic.OwnedRelativePath.Length is > 0 and <= 512 &&
                !diagnostic.OwnedRelativePath.Contains(paths.ProjectRoot, StringComparison.OrdinalIgnoreCase) &&
                diagnostic.ExceptionChain.Contains("UnauthorizedAccessException", StringComparison.Ordinal) &&
                diagnostic.Stack.Length is > 0 and <= 4096 &&
                diagnostic.ExceptionType.Contains("UnauthorizedAccessException", StringComparison.Ordinal),
            "Launch diagnostics lost bounded operation/path/exception/stack context.");
    }

    private static void FailedAndCancelledProgressIsRetained(ProjectServicePaths parent)
    {
        using var harness = new FullRebuildV2ActivationContractTests.ActivationHarness(
            parent,
            "run-progress-retention");
        var handoff = harness.WriteHandoff(
            Guid.NewGuid().ToString("D"),
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        var workerPaths = new IndexWorkerPaths(harness.Paths, handoff.JobId);
        Directory.CreateDirectory(workerPaths.ControlRoot);
        IndexWorkerProtocol.WriteStatus(
            harness.Paths,
            workerPaths.StatusPath,
            new IndexWorkerStatus(
                IndexWorkerStatus.ExpectedSchema,
                handoff.JobId,
                handoff.WorkerLaunchId,
                Environment.ProcessId,
                DateTime.UtcNow.Ticks,
                "building_candidate",
                7,
                DateTimeOffset.UtcNow,
                133_634,
                150_000,
                false));
        var failed = ProductionFastFullRebuildJob.ReadLastWorkerProgress(harness.Paths, handoff);
        var cancelled = new FastFullRebuildProgressObserver();
        cancelled.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.Progress,
            ProcessedRecords: 42,
            TotalRecords: 100));
        cancelled.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.AggregatorStarted,
            ProcessedRecords: 42,
            TotalRecords: 100));
        var cancelledSnapshot = cancelled.Capture();
        Require(failed == (133_634, 150_000) &&
                cancelledSnapshot.ProcessedRecords == 42 &&
                cancelledSnapshot.TotalRecords == 100,
            "Failed or cancelled progress counters were reset or reinterpreted as throughput.");
    }

    private static void MetricUnitsAndOverlapAreExplicit()
    {
        var metrics = new IndexWorkerPerformanceMetrics(
            StableReaderSourceReadBytes: 8_192,
            StableReaderSourceReadMicroseconds: 700,
            StableReaderMetaReadBytes: 1_024,
            StableReaderMetaReadMicroseconds: 100,
            OrdinaryProviderSourceReadBytes: 8_192,
            OrdinaryProviderSourceReadMicroseconds: 700,
            OrdinaryProviderAttemptCount: 1,
            OrdinaryProviderExecutionMicroseconds: 1_000,
            OrdinaryProviderBridgePublicationMicroseconds: 300,
            AggregatorWriterOperationCount: 4,
            AggregatorWriterOperationMicroseconds: 500,
            AggregatorTransactionCount: 1,
            AggregatorCommitCount: 1,
            HeartbeatUpdateCount: 2,
            HeartbeatDurableWriteCount: 1,
            HeartbeatDurableWriteMicroseconds: 50);
        metrics.Validate();

        var clock = new FakeMonotonicClock(1_000, 0);
        var timer = IndexJobPhaseTimer.TryStart(new[] { "capture", "build", "terminal" }, clock)
            ?? throw new InvalidOperationException("The deterministic timing clock was rejected.");
        clock.Timestamp = 10;
        timer.MoveTo("build");
        clock.Timestamp = 30;
        timer.EnterTerminal(completedCurrentPhase: false);
        clock.Timestamp = 35;
        var timing = timer.Stop() ?? throw new InvalidOperationException(
            "The deterministic phase timing snapshot was not retained.");
        Require(timing.ClockFrequencyHz == 1_000 && timing.TotalDurationTicks == 35 &&
                timing.TotalDurationTicks == timing.Phases.Sum(value => value.DurationTicks) &&
                metrics.OrdinaryProviderSourceReadMicroseconds <=
                    metrics.OrdinaryProviderExecutionMicroseconds &&
                metrics.OrdinaryProviderBridgePublicationMicroseconds <=
                    metrics.OrdinaryProviderExecutionMicroseconds,
            "Metric units or nested overlap semantics became additive or ambiguous.");
    }

    private static void ThrowInjectedLaunchFailure() =>
        throw new UnauthorizedAccessException("Injected diagnostic; historical denied cause unknown.");

    private static ContractFixtureResult RunOne(string name, Action action)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            action();
            return new ContractFixtureResult(
                name,
                true,
                stopwatch.ElapsedTicks * 1_000_000L / Stopwatch.Frequency,
                null);
        }
        catch (Exception exception)
        {
            return new ContractFixtureResult(
                name,
                false,
                stopwatch.ElapsedTicks * 1_000_000L / Stopwatch.Frequency,
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void RequireThrows<TException>(Action action, string message)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }
        throw new InvalidOperationException(message);
    }

    private sealed class FakeMonotonicClock : IIndexJobMonotonicClock
    {
        public FakeMonotonicClock(long frequency, long timestamp)
        {
            Frequency = frequency;
            Timestamp = timestamp;
        }

        public long Frequency { get; }
        public long Timestamp { get; set; }
        public long GetTimestamp() => Timestamp;
    }
}
