using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ContractFixtureResult(
    string Name,
    bool Passed,
    long ElapsedMicroseconds,
    string? Difference);

internal sealed record LifecycleObservation(
    int AutomaticSignals,
    int TailBatchCount,
    int WorkerStarts,
    int MaximumConcurrentWorkers,
    bool DirtyPreservedAfterDrain);

internal sealed record LeaseObservation(
    bool ContentionRejected,
    long HeartbeatSequence,
    bool CleanRestartAccepted,
    bool StaleOwnerRecovered,
    bool SamePidWasInsufficient);

internal sealed record McpBoundaryObservation(
    long QueryObservations,
    long RejectedIndexRequests,
    int WorkerStartsBefore,
    int WorkerStartsAfter,
    bool ActiveJobUnchanged);

internal sealed record ContractResourceObservation(
    long ElapsedMilliseconds,
    long ManagedBytes,
    long WorkingSetBytes,
    long PrivateBytes,
    long GcAvailableMemoryBytes);

internal sealed record ProjectServiceContractReport(
    string RunId,
    string BaseCommit,
    string SourceState,
    string ContractVersion,
    DateTimeOffset CompletedUtc,
    IReadOnlyList<ContractFixtureResult> Fixtures,
    LifecycleObservation Lifecycle,
    LeaseObservation Lease,
    McpBoundaryObservation McpBoundary,
    WatcherAggregationObservation WatcherAggregation,
    ManifestReconcileObservation ManifestReconcile,
    IndexWorkerIntegrationObservation IndexWorker,
    ExternalControlObservation ExternalControl,
    ExternalQueryIntegrationObservation ExternalQuery,
    ContractResourceObservation Resources)
{
    public int PassedCount => Fixtures.Count(value => value.Passed);

    public bool Passed => PassedCount == Fixtures.Count &&
        ManifestReconcile.AnomalyClassification == "none";
}

internal static class ContractTestSuite
{
    private static readonly (string Name, Action<ContractTestContext> Run)[] Fixtures =
    {
        ("explicit_bootstrap_and_first_full", ExplicitBootstrapAndFirstFull),
        ("mcp_cannot_start_or_wait_for_worker", McpCannotStartOrWaitForWorker),
        ("one_worker_and_bounded_tail", OneWorkerAndBoundedTail),
        ("idle_exit_and_busy_drain", IdleExitAndBusyDrain),
        ("exclusive_service_lease_and_heartbeat", ExclusiveServiceLeaseAndHeartbeat),
        ("stale_owner_uses_process_start_identity", StaleOwnerUsesProcessStartIdentity),
        ("owner_identity_mismatch_fails_closed", OwnerIdentityMismatchFailsClosed),
        ("invalid_owner_descriptor_fails_closed", InvalidOwnerDescriptorFailsClosed),
        ("project_local_path_confinement", ProjectLocalPathConfinement)
    };

    public static ProjectServiceContractReport Run(
        ProjectServicePaths paths,
        string runId,
        string baseCommit,
        string sourceState)
    {
        var suiteStopwatch = Stopwatch.StartNew();
        var context = new ContractTestContext(paths);
        var lifecycleResults = Fixtures
            .Select(value => RunOne(context, value.Name, value.Run))
            .ToArray();
        var watcher = WatcherContractTests.Run(paths);
        var manifest = ManifestReconcileContractTests.Run(paths);
        var indexWorker = IndexWorkerContractTests.Run(paths);
        var externalControl = ExternalControlContractTests.Run(paths);
        var externalQuery = ExternalQueryContractTests.Run(paths);
        var productionHost = ProductionHostContractTests.Run(paths);
        var representativeEntry = RepresentativeProjectEntryContractTests.Run(paths);
        var representativeDataset = RepresentativeDatasetManifestContractTests.Run(paths);
        var representativeComposition =
            RepresentativeProjectEntryCompositionContractTests.Run(paths);
        var productionProfiles = ProductionExecutionProfileContractTests.Run(paths);
        var productionProfileActivation =
            ProductionExecutionProfileActivationContractTests.Run(paths);
        var results = lifecycleResults
            .Concat(watcher.Fixtures)
            .Concat(manifest.Fixtures)
            .Concat(indexWorker.Fixtures)
            .Concat(externalControl.Fixtures)
            .Concat(externalQuery.Fixtures)
            .Concat(productionHost)
            .Concat(representativeEntry)
            .Concat(representativeDataset)
            .Concat(representativeComposition)
            .Concat(productionProfiles)
            .Concat(productionProfileActivation)
            .ToArray();
        suiteStopwatch.Stop();
        var process = Process.GetCurrentProcess();
        process.Refresh();
        return new ProjectServiceContractReport(
            runId,
            baseCommit,
            sourceState,
            "project-service-lifecycle-v1+watcher-aggregation-v1+manifest-reconcile-v1+" +
            "index-worker-control-v1+index-worker-attempt-settings-v1+" +
            "index-lifecycle-receipt-v1+" +
            "project-service-control-adapter-v1+" +
            "project-query-manager-v1+project-service-host-v1+" +
            "representative-project-entry-v1+representative-dataset-manifest-v1+" +
            "representative-project-entry-composition-v1+production-execution-profile-v1+" +
            "production-execution-profile-activation-command-v1",
            DateTimeOffset.UtcNow,
            results,
            context.Lifecycle ?? new LifecycleObservation(0, 0, 0, 0, false),
            context.Lease ?? new LeaseObservation(false, 0, false, false, false),
            context.McpBoundary ?? new McpBoundaryObservation(0, 0, 0, 0, false),
            watcher.Observation,
            manifest.Observation,
            indexWorker.Observation,
            externalControl.Observation,
            externalQuery.Observation,
            new ContractResourceObservation(
                suiteStopwatch.ElapsedMilliseconds,
                GC.GetTotalMemory(forceFullCollection: false),
                process.WorkingSet64,
                process.PrivateMemorySize64,
                GC.GetGCMemoryInfo().TotalAvailableMemoryBytes));
    }

    private static ContractFixtureResult RunOne(
        ContractTestContext context,
        string name,
        Action<ContractTestContext> run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            run(context);
            stopwatch.Stop();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch.ElapsedTicks), null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void ExplicitBootstrapAndFirstFull(ContractTestContext context)
    {
        var service = new ProjectServiceCoordinator();
        Require(!service.TryStart(ServiceStartOrigin.EditorOpened),
            "Editor open started an uninitialized service.");
        Require(!service.InitializeProject(ServiceStartOrigin.McpQuery),
            "MCP initialized the project.");
        Require(service.InitializeProject(ServiceStartOrigin.UnityWindow),
            "Unity Window did not initialize the project.");
        Require(!service.TryStart(ServiceStartOrigin.EditorOpened),
            "Editor open started maintenance before the first complete index.");
        Require(service.TryStart(ServiceStartOrigin.UnityWindow),
            "Unity Window could not start the initialized service.");
        Require(
            service.RequestIndex(
                IndexJobKind.FirstFull,
                IndexRequestOrigin.AutomaticMaintenance) == IndexRequestDisposition.Rejected,
            "Automatic maintenance started the first full index.");
        Require(
            service.RequestIndex(
                IndexJobKind.FirstFull,
                IndexRequestOrigin.UnityWindow) == IndexRequestDisposition.Started,
            "Unity Window could not start the first full index.");
        Require(
            service.RequestIndex(
                IndexJobKind.Incremental,
                IndexRequestOrigin.AutomaticMaintenance) ==
            IndexRequestDisposition.CoalescedTail,
            "A change during the first full index was not retained as one tail.");
        service.CompleteActiveJob(success: true, publishedCompleteActiveIndex: true);
        var ready = service.Snapshot();
        Require(
            ready.HasCompleteActiveIndex &&
            ready.Phase == ServicePhase.Idle &&
            ready.TailPending,
            "Successful first full did not establish an idle active index.");
        Require(service.StartTailJob(), "First-full tail did not become one follow-up job.");
        service.CompleteActiveJob(success: true, publishedCompleteActiveIndex: false);
        service.EditorClosed();
        Require(service.Snapshot().Phase == ServicePhase.Stopped,
            "Idle Editor close did not stop the service.");
        Require(service.TryStart(ServiceStartOrigin.EditorOpened),
            "Editor open did not start maintenance after the first complete index.");

        var failedFirstFull = new ProjectServiceCoordinator();
        Require(failedFirstFull.InitializeProject(ServiceStartOrigin.UnityWindow),
            "Failed-first-full fixture did not initialize.");
        Require(failedFirstFull.TryStart(ServiceStartOrigin.UnityWindow),
            "Failed-first-full fixture did not start from the Window.");
        Require(
            failedFirstFull.RequestIndex(
                IndexJobKind.FirstFull,
                IndexRequestOrigin.UnityWindow) == IndexRequestDisposition.Started,
            "Failed-first-full fixture did not start its job.");
        failedFirstFull.CompleteActiveJob(
            success: false,
            publishedCompleteActiveIndex: false);
        failedFirstFull.EditorClosed();
        Require(!failedFirstFull.TryStart(ServiceStartOrigin.EditorOpened),
            "A failed first full enabled automatic Editor maintenance.");
    }

    private static void McpCannotStartOrWaitForWorker(ContractTestContext context)
    {
        var unavailable = new ProjectServiceCoordinator();
        Require(!unavailable.TryStart(ServiceStartOrigin.McpQuery),
            "MCP started an unavailable service.");
        Require(!unavailable.ObserveMcpQuery(),
            "MCP reported an active index before initialization.");
        Require(
            unavailable.RequestIndex(
                IndexJobKind.FirstFull,
                IndexRequestOrigin.McpQuery) == IndexRequestDisposition.Rejected,
            "MCP submitted the first full index.");
        var unavailableSnapshot = unavailable.Snapshot();
        Require(
            unavailableSnapshot.Phase == ServicePhase.Stopped &&
            unavailableSnapshot.WorkerStarts == 0,
            "MCP observation mutated unavailable service lifecycle.");

        var running = new ProjectServiceCoordinator(initialized: true, hasCompleteActiveIndex: true);
        Require(running.TryStart(ServiceStartOrigin.EditorOpened),
            "Ready service did not start for the MCP boundary fixture.");
        Require(
            running.RequestIndex(
                IndexJobKind.Incremental,
                IndexRequestOrigin.AutomaticMaintenance) == IndexRequestDisposition.Started,
            "Automatic incremental did not start.");
        var before = running.Snapshot();
        Require(running.ObserveMcpQuery(), "MCP could not observe the complete active index.");
        Require(
            running.RequestIndex(
                IndexJobKind.ManualFull,
                IndexRequestOrigin.McpQuery) == IndexRequestDisposition.Rejected,
            "MCP submitted index work while a worker was active.");
        var after = running.Snapshot();
        Require(
            after.ActiveJobId == before.ActiveJobId &&
            after.WorkerStarts == before.WorkerStarts &&
            after.ActiveWorkers == 1,
            "MCP observation changed or waited for the active worker.");
        running.CompleteActiveJob(success: true, publishedCompleteActiveIndex: false);
        context.McpBoundary = new McpBoundaryObservation(
            after.McpQueryObservations,
            after.RejectedIndexRequests,
            before.WorkerStarts,
            after.WorkerStarts,
            after.ActiveJobId == before.ActiveJobId);
    }

    private static void OneWorkerAndBoundedTail(ContractTestContext context)
    {
        const int automaticSignals = 10_000;
        var service = new ProjectServiceCoordinator(initialized: true, hasCompleteActiveIndex: true);
        Require(service.TryStart(ServiceStartOrigin.EditorOpened),
            "Ready service did not start.");
        Require(
            service.RequestIndex(
                IndexJobKind.Incremental,
                IndexRequestOrigin.AutomaticMaintenance) == IndexRequestDisposition.Started,
            "Initial automatic job did not start.");
        for (var index = 0; index < automaticSignals; index++)
        {
            Require(
                service.RequestIndex(
                    IndexJobKind.Incremental,
                    IndexRequestOrigin.AutomaticMaintenance) ==
                IndexRequestDisposition.CoalescedTail,
                "A change during the active job did not coalesce into the tail.");
        }

        var pressured = service.Snapshot();
        Require(
            pressured.ActiveWorkers == 1 &&
            pressured.MaximumConcurrentWorkers == 1 &&
            pressured.WorkerStarts == 1 &&
            pressured.TailPending &&
            pressured.TailBatchCount == 1 &&
            pressured.TailSignals == automaticSignals,
            "Automatic changes expanded worker or tail ownership.");
        service.CompleteActiveJob(success: true, publishedCompleteActiveIndex: false);
        Require(service.StartTailJob(), "The one bounded tail job did not start after drain.");
        var tailRunning = service.Snapshot();
        Require(
            tailRunning.WorkerStarts == 2 &&
            tailRunning.ActiveWorkers == 1 &&
            tailRunning.MaximumConcurrentWorkers == 1 &&
            !tailRunning.TailPending,
            "Tail dispatch violated the single-worker boundary.");
        service.CompleteActiveJob(success: true, publishedCompleteActiveIndex: false);
        context.Lifecycle = new LifecycleObservation(
            automaticSignals,
            pressured.TailBatchCount,
            tailRunning.WorkerStarts,
            tailRunning.MaximumConcurrentWorkers,
            DirtyPreservedAfterDrain: false);
    }

    private static void IdleExitAndBusyDrain(ContractTestContext context)
    {
        var service = new ProjectServiceCoordinator(initialized: true, hasCompleteActiveIndex: true);
        Require(service.TryStart(ServiceStartOrigin.EditorOpened), "Ready service did not start.");
        service.EditorClosed();
        Require(service.Snapshot().Phase == ServicePhase.Stopped,
            "Idle service did not stop with the Editor.");

        Require(service.TryStart(ServiceStartOrigin.EditorOpened),
            "Stopped ready service did not restart.");
        Require(
            service.RequestIndex(
                IndexJobKind.Incremental,
                IndexRequestOrigin.AutomaticMaintenance) == IndexRequestDisposition.Started,
            "Incremental job did not start before draining.");
        service.EditorClosed();
        Require(service.Snapshot().Phase == ServicePhase.Draining,
            "Busy Editor close did not enter draining.");
        Require(
            service.RequestIndex(
                IndexJobKind.Incremental,
                IndexRequestOrigin.AutomaticMaintenance) == IndexRequestDisposition.Rejected,
            "Draining service accepted new index work.");
        Require(
            service.RequestIndex(
                IndexJobKind.ManualFull,
                IndexRequestOrigin.UnityWindow) == IndexRequestDisposition.Rejected,
            "Draining service accepted a manual job.");
        service.CompleteActiveJob(success: true, publishedCompleteActiveIndex: false);
        var stopped = service.Snapshot();
        Require(
            stopped.Phase == ServicePhase.Stopped &&
            stopped.ActiveWorkers == 0 &&
            stopped.DirtyAfterDrain &&
            stopped.TailPending,
            "Draining did not stop while preserving later dirtiness.");
        var lifecycle = context.Lifecycle ?? throw new InvalidOperationException(
            "Lifecycle observation must run before draining.");
        context.Lifecycle = lifecycle with
        {
            DirtyPreservedAfterDrain = stopped.DirtyAfterDrain
        };
    }

    private static void ExclusiveServiceLeaseAndHeartbeat(ContractTestContext context)
    {
        var stateRoot = context.Paths.CreateCaseRoot("exclusive-lease");
        var now = DateTimeOffset.Parse("2026-07-27T05:00:00Z");
        bool contentionRejected;
        long heartbeatSequence;
        using (var first = ProjectServiceLease.Acquire(
            context.Paths,
            stateRoot,
            "project-alpha",
            "instance-alpha",
            now))
        {
            var exception = RequireThrows<ProjectServiceContractException>(() =>
                ProjectServiceLease.Acquire(
                    context.Paths,
                    stateRoot,
                    "project-alpha",
                    "instance-alpha",
                    now.AddSeconds(1)));
            contentionRejected = exception.Code == "service_lease_unavailable";
            Require(contentionRejected, "Second service lease did not fail closed.");
            first.Heartbeat(now.AddSeconds(5));
            var persisted = ProjectServiceLease.ReadOwner(stateRoot)
                ?? throw new InvalidOperationException("Heartbeat owner descriptor was missing.");
            Require(
                persisted.ProcessId == first.Descriptor.ProcessId &&
                persisted.ProcessStartUtcTicks == first.Descriptor.ProcessStartUtcTicks &&
                persisted.LaunchId == first.Descriptor.LaunchId &&
                persisted.HeartbeatSequence == 1 &&
                persisted.HeartbeatUtc == now.AddSeconds(5),
                "Heartbeat did not preserve the complete process identity.");
            heartbeatSequence = persisted.HeartbeatSequence;
        }

        using var restarted = ProjectServiceLease.Acquire(
            context.Paths,
            stateRoot,
            "project-alpha",
            "instance-alpha",
            now.AddSeconds(10));
        Require(!restarted.RecoveredStaleOwner,
            "A clean stopped owner was classified as crash recovery.");
        context.Lease = new LeaseObservation(
            contentionRejected,
            heartbeatSequence,
            CleanRestartAccepted: true,
            StaleOwnerRecovered: false,
            SamePidWasInsufficient: false);
    }

    private static void StaleOwnerUsesProcessStartIdentity(ContractTestContext context)
    {
        var stateRoot = context.Paths.CreateCaseRoot("stale-owner");
        var process = Process.GetCurrentProcess();
        var now = DateTimeOffset.Parse("2026-07-27T06:00:00Z");
        var stale = new ServiceOwnerDescriptor(
            "project-service-owner-v1",
            "project-alpha",
            "instance-alpha",
            Environment.ProcessId,
            process.StartTime.ToUniversalTime().Ticks - 1,
            Guid.NewGuid().ToString("D"),
            now.AddMinutes(-10),
            HeartbeatSequence: 9,
            LeaseState: "active");
        ProjectServiceLease.WriteStaleOwnerForContract(context.Paths, stateRoot, stale);
        using var recovered = ProjectServiceLease.Acquire(
            context.Paths,
            stateRoot,
            "project-alpha",
            "instance-alpha",
            now);
        Require(
            recovered.RecoveredStaleOwner &&
            recovered.PreviousOwner?.ProcessId == Environment.ProcessId &&
            recovered.PreviousOwner.ProcessStartUtcTicks !=
                recovered.Descriptor.ProcessStartUtcTicks,
            "PID reuse was trusted without process start identity and lease absence.");
        var prior = context.Lease ?? throw new InvalidOperationException(
            "Lease observation must run before stale recovery.");
        context.Lease = prior with
        {
            StaleOwnerRecovered = true,
            SamePidWasInsufficient = true
        };
    }

    private static void InvalidOwnerDescriptorFailsClosed(ContractTestContext context)
    {
        var stateRoot = context.Paths.CreateCaseRoot("invalid-owner");
        var ownerPath = Path.Combine(stateRoot, "service-owner.json");
        File.WriteAllText(ownerPath, "{\n", Encoding.UTF8);
        var original = File.ReadAllBytes(ownerPath);
        var exception = RequireThrows<ProjectServiceContractException>(() =>
            ProjectServiceLease.Acquire(
                context.Paths,
                stateRoot,
                "project-alpha",
                "instance-alpha",
                DateTimeOffset.UtcNow));
        Require(exception.Code == "service_owner_invalid",
            "Invalid owner descriptor used the wrong failure classification.");
        Require(File.ReadAllBytes(ownerPath).SequenceEqual(original),
            "Invalid owner descriptor was overwritten during failed acquisition.");
    }

    private static void OwnerIdentityMismatchFailsClosed(ContractTestContext context)
    {
        var stateRoot = context.Paths.CreateCaseRoot("owner-identity-mismatch");
        var foreign = new ServiceOwnerDescriptor(
            "project-service-owner-v1",
            "project-foreign",
            "instance-foreign",
            Environment.ProcessId,
            Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks,
            Guid.NewGuid().ToString("D"),
            DateTimeOffset.UtcNow,
            HeartbeatSequence: 0,
            LeaseState: "stopped");
        ProjectServiceLease.WriteStaleOwnerForContract(context.Paths, stateRoot, foreign);
        var ownerPath = Path.Combine(stateRoot, "service-owner.json");
        var original = File.ReadAllBytes(ownerPath);
        var exception = RequireThrows<ProjectServiceContractException>(() =>
            ProjectServiceLease.Acquire(
                context.Paths,
                stateRoot,
                "project-alpha",
                "instance-alpha",
                DateTimeOffset.UtcNow));
        Require(exception.Code == "service_owner_identity_mismatch",
            "Foreign owner identity used the wrong failure classification.");
        Require(File.ReadAllBytes(ownerPath).SequenceEqual(original),
            "Foreign owner descriptor was overwritten.");
    }

    private static void ProjectLocalPathConfinement(ContractTestContext context)
    {
        var escaped = Path.Combine(
            context.Paths.ProjectRoot,
            "Assets",
            "ProjectServiceMustNotWrite");
        var exception = RequireThrows<ProjectServiceContractException>(() =>
            ProjectServiceLease.Acquire(
                context.Paths,
                escaped,
                "project-alpha",
                "instance-alpha",
                DateTimeOffset.UtcNow));
        Require(exception.Code == "path_outside_project_service_ownership",
            "Escaped path used the wrong failure classification.");
        Require(!Directory.Exists(escaped),
            "Path confinement failure created a source directory.");
        context.Paths.AssertOwned(context.Paths.RunRoot);
        context.Paths.AssertOwned(context.Paths.ReportRoot, allowReport: true);
    }

    private static TException RequireThrows<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException exception)
        {
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return (long)Math.Round(
            elapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private sealed class ContractTestContext
    {
        public ContractTestContext(ProjectServicePaths paths)
        {
            Paths = paths;
        }

        public ProjectServicePaths Paths { get; }

        public LifecycleObservation? Lifecycle { get; set; }

        public LeaseObservation? Lease { get; set; }

        public McpBoundaryObservation? McpBoundary { get; set; }
    }
}

internal static class ContractReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) }
    };

    public static void Write(ProjectServicePaths paths, ProjectServiceContractReport report)
    {
        var jsonPath = Path.Combine(paths.ReportRoot, "report.json");
        var markdownPath = Path.Combine(paths.ReportRoot, "report.md");
        paths.AssertOwned(jsonPath, allowReport: true);
        paths.AssertOwned(markdownPath, allowReport: true);
        var json = JsonSerializer.Serialize(report, JsonOptions) + "\n";
        File.WriteAllText(jsonPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.WriteAllText(
            markdownPath,
            BuildMarkdown(report),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static string BuildMarkdown(ProjectServiceContractReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Project Service Integration Contract Report");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine(
            $"- Decision: `{(report.Passed ? "ready_for_integration_c_service_host_slice" : "stop_and_fix_project_service_contract")}`");
        builder.AppendLine($"- Contract fixtures: `{report.PassedCount}/{report.Fixtures.Count}`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine($"- Contract: `{report.ContractVersion}`");
        builder.AppendLine("- Unity or AssetDatabase started: `false`");
        builder.AppendLine("- Windows Watcher smoke started: `true`");
        builder.AppendLine("- Named-pipe Query broker started: `true`");
        builder.AppendLine("- MCP stdio started by this suite: `false`");
        builder.AppendLine("- Writes outside project Library/ResDB: `false`");
        builder.AppendLine();
        builder.AppendLine("## Contract Fixtures");
        builder.AppendLine();
        builder.AppendLine("| Fixture | Result | Elapsed us | Difference |");
        builder.AppendLine("| --- | --- | ---: | --- |");
        foreach (var fixture in report.Fixtures)
        {
            builder.AppendLine(
                $"| `{fixture.Name}` | `{(fixture.Passed ? "pass" : "fail")}` | " +
                $"{fixture.ElapsedMicroseconds} | {Escape(fixture.Difference ?? string.Empty)} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Lifecycle And Ownership");
        builder.AppendLine();
        builder.AppendLine("| Automatic signals | Tail batches | Worker starts | Max concurrent workers | Dirty after drain |");
        builder.AppendLine("| ---: | ---: | ---: | ---: | --- |");
        builder.AppendLine(
            $"| {report.Lifecycle.AutomaticSignals} | {report.Lifecycle.TailBatchCount} | " +
            $"{report.Lifecycle.WorkerStarts} | {report.Lifecycle.MaximumConcurrentWorkers} | " +
            $"`{report.Lifecycle.DirtyPreservedAfterDrain.ToString().ToLowerInvariant()}` |");
        builder.AppendLine();
        builder.AppendLine("| Lease contention rejected | Heartbeat sequence | Clean restart | Stale owner recovered | PID alone rejected |");
        builder.AppendLine("| --- | ---: | --- | --- | --- |");
        builder.AppendLine(
            $"| `{Lower(report.Lease.ContentionRejected)}` | {report.Lease.HeartbeatSequence} | " +
            $"`{Lower(report.Lease.CleanRestartAccepted)}` | " +
            $"`{Lower(report.Lease.StaleOwnerRecovered)}` | " +
            $"`{Lower(report.Lease.SamePidWasInsufficient)}` |");
        builder.AppendLine();
        builder.AppendLine("| MCP observations | Rejected index requests | Worker starts before/after | Active job unchanged |");
        builder.AppendLine("| ---: | ---: | --- | --- |");
        builder.AppendLine(
            $"| {report.McpBoundary.QueryObservations} | " +
            $"{report.McpBoundary.RejectedIndexRequests} | " +
            $"{report.McpBoundary.WorkerStartsBefore}/{report.McpBoundary.WorkerStartsAfter} | " +
            $"`{Lower(report.McpBoundary.ActiveJobUnchanged)}` |");
        builder.AppendLine();
        builder.AppendLine("## Watcher And Quiet Window");
        builder.AppendLine();
        builder.AppendLine("| Recursive watchers | Fixture directories | Concurrent signals | Max retained paths | Source/meta paired | Watcher smoke | Sticky bulk | Reset after seal |");
        builder.AppendLine("| ---: | ---: | ---: | ---: | --- | --- | --- | --- |");
        builder.AppendLine(
            $"| {report.WatcherAggregation.RecursiveWatcherCount} | " +
            $"{report.WatcherAggregation.FixtureDirectoryCount} | " +
            $"{report.WatcherAggregation.ConcurrentSignals} | " +
            $"{report.WatcherAggregation.MaximumRetainedPaths} | " +
            $"`{Lower(report.WatcherAggregation.SourceMetaPaired)}` | " +
            $"`{Lower(report.WatcherAggregation.ActualWatcherSmokeObserved)}` | " +
            $"`{Lower(report.WatcherAggregation.StickyBulkDiscardedDetails)}` | " +
            $"`{Lower(report.WatcherAggregation.QuietWindowReset)}` |");
        builder.AppendLine();
        builder.AppendLine("## Manifest Reconcile");
        builder.AppendLine();
        builder.AppendLine("| Scale records | Streamed changes | Manifest bytes | Bytes / record | Scale elapsed ms | Peak working set MiB | Max chunk records | Max merge readers | Anomaly |");
        builder.AppendLine("| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |");
        builder.AppendLine(
            $"| {report.ManifestReconcile.ScaleRecordCount} | " +
            $"{report.ManifestReconcile.ScaleChangeCount} | " +
            $"{report.ManifestReconcile.ScaleManifestBytes} | " +
            $"{report.ManifestReconcile.ScaleBytesPerRecord:F3} | " +
            $"{report.ManifestReconcile.ScaleElapsedMilliseconds} | " +
            $"{ToMiB(report.ManifestReconcile.ScalePeakWorkingSetBytes):F3} | " +
            $"{report.ManifestReconcile.MaximumSortChunkRecords} | " +
            $"{report.ManifestReconcile.MaximumMergeReaders} | " +
            $"`{report.ManifestReconcile.AnomalyClassification}` |");
        builder.AppendLine();
        builder.AppendLine("| Targeted preserve | Subtree deletion | Identity semantics | Package/scope semantics | Incomplete rejected | Duplicate GUID rejected | Corruption rejected |");
        builder.AppendLine("| --- | --- | --- | --- | --- | --- | --- |");
        builder.AppendLine(
            $"| `{Lower(report.ManifestReconcile.TargetedPreservedUnchanged)}` | " +
            $"`{Lower(report.ManifestReconcile.SubtreeDeletionStreamed)}` | " +
            $"`{Lower(report.ManifestReconcile.IdentitySemanticsPassed)}` | " +
            $"`{Lower(report.ManifestReconcile.PackageScopeSemanticsPassed)}` | " +
            $"`{Lower(report.ManifestReconcile.IncompleteObservationRejected)}` | " +
            $"`{Lower(report.ManifestReconcile.DuplicateGuidRejected)}` | " +
            $"`{Lower(report.ManifestReconcile.CorruptionRejected)}` |");
        builder.AppendLine();
        builder.AppendLine("## Index Worker Integration");
        builder.AppendLine();
        builder.AppendLine("| Child processes | Max concurrent workers | Max parser concurrency | SQLite writer loops / connections | Queue high-water | Backpressure waits | Manifest / identities / facts | Heartbeats | Recovered staging | Peak worker MiB |");
        builder.AppendLine("| ---: | ---: | ---: | --- | ---: | ---: | --- | ---: | ---: | ---: |");
        builder.AppendLine(
            $"| {report.IndexWorker.WorkerProcesses} | " +
            $"{report.IndexWorker.MaximumConcurrentWorkers} | " +
            $"{report.IndexWorker.MaximumParserConcurrency} | " +
            $"{report.IndexWorker.AggregatorWriterLoopCount}/" +
            $"{report.IndexWorker.AggregatorWriterConnectionCount} | " +
            $"{report.IndexWorker.AggregatorQueueHighWater} | " +
            $"{report.IndexWorker.AggregatorBackpressureWaitCount} | " +
            $"{report.IndexWorker.ManifestRecordCount}/" +
            $"{report.IndexWorker.IdentityCount}/" +
            $"{report.IndexWorker.FactCount} | " +
            $"{report.IndexWorker.HeartbeatSequence} | " +
            $"{report.IndexWorker.RecoveredStagingCount} | " +
            $"{ToMiB(report.IndexWorker.PeakWorkingSetBytes):F3} |");
        builder.AppendLine();
        builder.AppendLine("| SQLite transactions / commits | Ordinary Provider attempts | Provider execution / source read / bridge publication us |");
        builder.AppendLine("| --- | ---: | --- |");
        builder.AppendLine(
            $"| {report.IndexWorker.AggregatorTransactionCount}/" +
            $"{report.IndexWorker.AggregatorCommitCount} | " +
            $"{report.IndexWorker.OrdinaryProviderAttemptCount} | " +
            $"{report.IndexWorker.OrdinaryProviderExecutionMicroseconds}/" +
            $"{report.IndexWorker.OrdinaryProviderSourceReadMicroseconds}/" +
            $"{report.IndexWorker.OrdinaryProviderBridgePublicationMicroseconds} |");
        builder.AppendLine();
        builder.AppendLine("| Old reader pinned | Pressure rollback | Cancellation rollback | Receipt mismatch rollback | Source escape rejected |");
        builder.AppendLine("| --- | --- | --- | --- | --- |");
        builder.AppendLine(
            $"| `{Lower(report.IndexWorker.OldReaderPinned)}` | " +
            $"`{Lower(report.IndexWorker.HardPressurePreservedActive)}` | " +
            $"`{Lower(report.IndexWorker.CancellationPreservedActive)}` | " +
            $"`{Lower(report.IndexWorker.ManifestMismatchPreservedActive)}` | " +
            $"`{Lower(report.IndexWorker.SourceEscapeRejected)}` |");
        builder.AppendLine();
        builder.AppendLine("## External Unity Control Adapter");
        builder.AppendLine();
        builder.AppendLine("| Fixed slots | Unity canonical | Crash recovery | Invalid preserved | First-full gate | Run control | Idle close | Busy drain | Dead Editor | Status bytes |");
        builder.AppendLine("| ---: | --- | --- | --- | --- | --- | --- | --- | --- | ---: |");
        builder.AppendLine(
            $"| {report.ExternalControl.FixedCommandSlots} | " +
            $"`{Lower(report.ExternalControl.UnityCanonicalCompatible)}` | " +
            $"`{Lower(report.ExternalControl.CrashRecoveryCompleted)}` | " +
            $"`{Lower(report.ExternalControl.InvalidRequestsPreserved)}` | " +
            $"`{Lower(report.ExternalControl.FirstFullGatePassed)}` | " +
            $"`{Lower(report.ExternalControl.RunControlPassed)}` | " +
            $"`{Lower(report.ExternalControl.IdleClosePassed)}` | " +
            $"`{Lower(report.ExternalControl.BusyDrainPassed)}` | " +
            $"`{Lower(report.ExternalControl.DeadEditorDetected)}` | " +
            $"{report.ExternalControl.MaximumObservedStatusBytes} |");
        builder.AppendLine();
        builder.AppendLine("## Shared Query Manager And Pipe Bridge");
        builder.AppendLine();
        builder.AppendLine("| Tools | Pipe listeners | Accepted / max active clients | Max DB workers / connections | Queue high-water | Full validations / sessions | Batch-first | Old reader pinned | Freshness fast-fail | Foreign identity rejected | Same-user cross-integrity | Max request / response bytes |");
        builder.AppendLine("| ---: | ---: | --- | --- | ---: | --- | --- | --- | --- | --- | --- | --- |");
        builder.AppendLine(
            $"| {report.ExternalQuery.QueryTools} | " +
            $"{report.ExternalQuery.PipeListeners} | " +
            $"{report.ExternalQuery.AcceptedPipeClients}/" +
            $"{report.ExternalQuery.MaximumPipeClients} | " +
            $"{report.ExternalQuery.MaximumDatabaseWorkers}/" +
            $"{report.ExternalQuery.MaximumReadConnections} | " +
            $"{report.ExternalQuery.QueueHighWater} | " +
            $"{report.ExternalQuery.FullValidationCount}/" +
            $"{report.ExternalQuery.SessionOpenCount} | " +
            $"`{Lower(report.ExternalQuery.BatchFirst)}` | " +
            $"`{Lower(report.ExternalQuery.OldReaderPinned)}` | " +
            $"`{Lower(report.ExternalQuery.FreshnessFailedFast)}` | " +
            $"`{Lower(report.ExternalQuery.ForeignIdentityRejected)}` | " +
            $"`{Lower(report.ExternalQuery.SameUserCrossIntegrityPipeSecurity)}` | " +
            $"{report.ExternalQuery.MaximumRequestBytes}/" +
            $"{report.ExternalQuery.MaximumResponseBytes} |");
        builder.AppendLine();
        builder.AppendLine("## Process Resources");
        builder.AppendLine();
        builder.AppendLine($"- Suite elapsed: `{report.Resources.ElapsedMilliseconds}` ms");
        builder.AppendLine($"- Managed memory: `{ToMiB(report.Resources.ManagedBytes):F3}` MiB");
        builder.AppendLine($"- Working set: `{ToMiB(report.Resources.WorkingSetBytes):F3}` MiB");
        builder.AppendLine($"- Private bytes: `{ToMiB(report.Resources.PrivateBytes):F3}` MiB");
        builder.AppendLine($"- GC available memory: `{ToMiB(report.Resources.GcAvailableMemoryBytes):F3}` MiB");
        builder.AppendLine();
        builder.AppendLine("## Scope");
        builder.AppendLine();
        builder.AppendLine(
            "This isolated slice validates explicit bootstrap, post-first-index Editor start, " +
            "idle exit, busy draining, MCP/index-control separation, one active Index Worker, " +
            "one bounded tail marker, exclusive Project Service ownership, heartbeat identity, " +
            "stale-owner recovery, and project-local write confinement. It does not create a " +
            "Watcher per file or directory. It now validates a bounded recursive-root Watcher " +
            "adapter, source/meta pairing, quiet-window sealing, and sticky bulk promotion. It " +
            "also validates compact source/meta Manifest fingerprints, bounded external sorting, " +
            "targeted/subtree/full overlay, streamed identity diff, and delete, move, GUID, " +
            "Package, and scope replacement semantics. The final slice launches one real external " +
            "Index Worker child process, validates a complete Manifest receipt, performs stable " +
            "source/meta reads, streams Provider facts into one bounded Aggregator and one SQLite " +
            "writer, and atomically switches an immutable active generation while old readers " +
            "remain pinned. Cancellation, hard pressure, receipt mismatch, source escape, and " +
            "owned crash-staging recovery all preserve the prior active generation. Integration " +
            "C-2 additionally validates Unity canonical config/session input, three fixed " +
            "request/claim/ack slots, crash recovery, fail-closed foreign input, visible first-full " +
            "authority, pause/resume/cancel, manual incremental work, PID/start-identity Editor " +
            "death detection, idle stop, busy draining, and bounded canonical status. Integration " +
            "C-3 adds one project Query Manager, one validated external-generation connection, " +
            "batch-first reads, bounded queue and work budgets, replacement pinning, and a bounded " +
            "multi-client current-user named-pipe broker. It does not start Unity, AssetDatabase, " +
            "MCP stdio, or Package production maintenance.");
        return builder.ToString();
    }

    private static string Escape(string value)
    {
        return value.Replace("|", "\\|").ReplaceLineEndings(" ");
    }

    private static string Lower(bool value)
    {
        return value.ToString().ToLowerInvariant();
    }

    private static double ToMiB(long bytes)
    {
        return bytes / 1024d / 1024d;
    }
}
