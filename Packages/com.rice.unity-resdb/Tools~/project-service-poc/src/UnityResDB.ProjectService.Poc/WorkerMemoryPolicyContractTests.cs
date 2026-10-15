#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text;

namespace Rice.UnityResDB.ProjectService;

internal static class WorkerMemoryPolicyContractTests
{
    public const int ExpectedFixtureCount = 22;
    private const long MiB = 1024 * 1024;
    private static ProductionExecutionProfileSnapshot Profile => ProductionExecutionProfileRegistry.Package
        .Resolve("development_validation", 2).CreateSnapshot(0);

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        var cases = new (string Name, Action Run)[]
        {
            ("immutable_v1_hashes_candidate_inactive", () => Profiles(paths)),
            ("launch_floor_cap_safe_integer", Arithmetic),
            ("zero_budget_no_upward_clamp", () => GuardCase((g, p) =>
                Require(Failure(g) == "resource_memory_budget_insufficient", "Zero budget was raised."), launch: 0)),
            ("initial_whole_process_insufficient", () => GuardCase((g, p) =>
                Require(Failure(g) == "resource_memory_budget_insufficient" && g.MemorySummary!.InitialWorkingSetBytes == 101,
                    "Initial baseline was treated as extra allocation allowance."), launch: 400, workingSet: 101)),
            ("warning_threshold_and_once", Warning),
            ("single_low_sample_recovers_at_equality", Recovery),
            ("sustained_exact_3000_monotonic", Sustained),
            ("disjoint_low_intervals_never_accumulate", Disjoint),
            ("working_set_independent_fixed_launch_ceiling", WorkingSet),
            ("worker_probe_unreadable_explicit", () => GuardCase((g, p) => {
                p.Readable = false; Tick(g, p, 250, 0); Require(Failure(g) == "resource_memory_probe", "Probe failure was ignored."); })),
            ("service_probe_unreadable_explicit", () => {
                var probe = new Probe { Readable = false };
                Throws("resource_memory_probe", () => Budget(probe)); Require(probe.AvailableReads == 1, "Service retried the launch probe."); }),
            ("independent_binding_forgery_rejected", Binding),
            ("bounded_numeric_absent_zero_invalid_evidence", Evidence),
            ("actual_worker_sustained_prior_active_abort_status", () => ActualWorker(paths, "sustain", "resource_available_memory", seed: true)),
            ("actual_worker_initial_refusal_before_source_read", () => ActualWorker(paths, "initial", "resource_memory_budget_insufficient")),
            ("actual_worker_transient_recovery_success", () => ActualWorker(paths, "transient", null)),
            ("actual_worker_probe_and_secondary_diagnostic_failure", () => ActualWorker(paths, "probe", "resource_memory_probe", diagnosticFailure: true)),
            ("actual_service_launch_and_worker_warning_success", () => ActualService(paths)),
            ("ordinary_v4_success_normal_lifecycle_timing", () => OrdinaryConsumer(paths, false, false)),
            ("ordinary_v4_success_recovery_lifecycle_timing", () => OrdinaryConsumer(paths, false, true)),
            ("ordinary_memory_failure_normal_numeric_status", () => OrdinaryConsumer(paths, true, false)),
            ("ordinary_memory_failure_recovery_numeric_status", () => OrdinaryConsumer(paths, true, true))
        };
        var results = new List<ContractFixtureResult>();
        foreach (var (name, run) in cases)
        {
            var watch = Stopwatch.StartNew();
            try { run(); results.Add(new(name, true, watch.ElapsedTicks * 1_000_000 / Stopwatch.Frequency, null)); }
            catch (Exception exception)
            {
                results.Add(new(name, false, watch.ElapsedTicks * 1_000_000 / Stopwatch.Frequency, exception.ToString()));
                break;
            }
        }
        return results;
    }

    private static void Profiles(ProjectServicePaths paths)
    {
        var registry = ProductionExecutionProfileRegistry.Package;
        Require(registry.Resolve("acceptance_pending", 1).ComputeConfigurationSha256() ==
            "7aa849f1f125fed55f10cd03f96c08c4c3908bc66933eb16f565db9774319043", "Bootstrap v1 changed.");
        Require(registry.Resolve("development_validation", 1).ComputeConfigurationSha256() ==
            "f3ba4c90ae76950ec804ae4f40a74d0c661a69f62f6ef51689b3090eebc0a9b9", "Development v1 changed.");
        Require(new ProductionExecutionProfileStore(paths).ObserveActive().ProfileId == "acceptance_pending" &&
            Profile.MemoryPolicy == WorkerMemoryPolicy.Candidate, "Registration activated the candidate.");
        Console.WriteLine("Memory candidate profile sha256=" + Profile.ConfigurationSha256);
    }

    private static WorkerMemoryBudget Budget(Probe probe) => WorkerMemoryBudget.Capture(Profile,
        "memory-fixture", "00000000-0000-4000-8000-000000000094",
        "00000000-0000-4000-8000-000000000095", new string('a', 64), probe)!;

    private static void Arithmetic()
    {
        foreach (var (available, expected) in new[] {
            (0L, 0L), (3L, 0L), (7L, 1L), (2147483647L, 536870911L),
            (8589934592L, 2147483648L), (ProductionExecutionProfileDocument.MaximumSafeInteger, 2147483648L) })
        {
            var probe = new Probe { Available = available };
            var budget = Budget(probe);
            Require(budget.EffectiveWorkingSetBytes == expected && probe.AvailableReads == 1,
                "Launch arithmetic/cap/sample count differs.");
        }
        Throws("resource_memory_probe", () => Budget(new Probe { Available = -1 }));
    }

    private static void GuardCase(Action<IndexWorkerResourceGuard, Probe> action,
        long launch = 4 * 1024 * MiB, long workingSet = 100)
    {
        var probe = new Probe { Available = launch, WorkingSetBytes = workingSet };
        var budget = Budget(probe);
        var initialLaunchReads = probe.AvailableReads;
        using var guard = new IndexWorkerResourceGuard(Profile.Limits, "G:/generated-memory-fixture/candidate.sqlite",
            CancellationToken.None, memoryBudget: budget, memoryProbe: probe, memoryClock: probe,
            timerFactory: probe);
        action(guard, probe);
        Require(guard.MemorySummary!.Budget == budget && initialLaunchReads == 1,
            "Worker recomputed or changed the pinned budget.");
        guard.MemorySummary.Validate();
    }

    private static string? Failure(IndexWorkerResourceGuard guard) => guard.TryGetFailure(out var failure) ? failure.Code : null;
    private static void Tick(IndexWorkerResourceGuard guard, Probe probe, long milliseconds, long available,
        long? workingSet = null)
    {
        probe.Milliseconds = milliseconds; probe.Available = available;
        if (workingSet != null) probe.WorkingSetBytes = workingSet.Value;
        guard.SampleMemoryCheckpoint();
    }

    private static void Warning() => GuardCase((g, p) => {
        Tick(g, p, 250, 512 * MiB); Require(g.MemorySummary!.FirstWarningAvailableBytes == null, "Equality warned.");
        Tick(g, p, 500, 512 * MiB - 1); Tick(g, p, 750, 300 * MiB);
        Require(Failure(g) == null && g.MemorySummary!.FirstWarningAvailableBytes == 512 * MiB - 1 &&
            g.MemorySummary.FirstWarningMilliseconds == 500 && g.MemorySummary.LowIntervalFirstMilliseconds == null,
            "Warning failed the run or was replaced."); });

    private static void Recovery() => GuardCase((g, p) => {
        Tick(g, p, 250, 256 * MiB - 1); Tick(g, p, 500, 256 * MiB);
        Tick(g, p, 5000, 512 * MiB);
        var value = g.MemorySummary!;
        Require(Failure(g) == null && value.RecoveryAvailableBytes == 256 * MiB &&
            value.LowIntervalDurationMilliseconds == 250, "Single low sample did not recover at equality."); });

    private static void Sustained() => GuardCase((g, p) => {
        Tick(g, p, 250, 256 * MiB - 1); Tick(g, p, 3249, 128 * MiB);
        Require(Failure(g) == null, "Pressure stopped before 3000ms.");
        Tick(g, p, 3250, 200 * MiB);
        var value = g.MemorySummary!;
        Require(Failure(g) == "resource_available_memory" && g.CancellationToken.IsCancellationRequested &&
            value.LowIntervalDurationMilliseconds == 3000 && value.StopAvailableBytes == 200 * MiB &&
            value.LowIntervalMinimumAvailableBytes == 128 * MiB && value.WorkingSetAtStopBytes == 100,
            "Exact sustained pressure trigger or cooperative cancellation differs."); });

    private static void Disjoint() => GuardCase((g, p) => {
        Tick(g, p, 250, 128 * MiB); Tick(g, p, 2250, 256 * MiB);
        Tick(g, p, 2500, 200 * MiB); Tick(g, p, 4500, 128 * MiB);
        Require(Failure(g) == null && g.MemorySummary!.LowIntervalFirstMilliseconds == 2500 &&
            g.MemorySummary.LowIntervalDurationMilliseconds == 2000 && g.MemorySummary.RecoveryAvailableBytes == null,
            "Disjoint low periods were accumulated.");
        Tick(g, p, 5500, 128 * MiB); Require(Failure(g) == "resource_available_memory", "Second interval did not mature."); });

    private static void WorkingSet() => GuardCase((g, p) => {
        var ceiling = g.MemorySummary!.Budget.EffectiveWorkingSetBytes;
        Tick(g, p, 250, 64 * 1024 * MiB, ceiling);
        Require(Failure(g) == null, "Working Set equality failed.");
        Tick(g, p, 500, 64 * 1024 * MiB, ceiling + 1);
        Require(Failure(g) == "resource_working_set" && g.MemorySummary!.Budget.EffectiveWorkingSetBytes == ceiling,
            "Live memory expanded the ceiling or conflated Worker/system pressure."); });

    private static void Binding()
    {
        var budget = Budget(new Probe());
        foreach (var forged in new[] { budget with { EffectiveWorkingSetBytes = budget.EffectiveWorkingSetBytes + 1 },
            budget with { LaunchAvailablePhysicalBytes = -1 }, budget with { WorkerLaunchId = Guid.NewGuid().ToString("D") },
            budget with { JobId = "other-job" }, budget with { Generation = Guid.NewGuid().ToString("D") },
            budget with { RequestBindingIdentity = new string('b', 64) }, budget with { ConfigurationSha256 = new string('0', 64) },
            budget with { ActivationEpoch = 1 }, budget with { Policy = WorkerMemoryPolicy.Candidate with { SustainedLowMilliseconds = 2999 } } })
            Throws("worker_memory_binding_invalid", () => forged.Validate(Profile, budget.JobId,
                budget.WorkerLaunchId, budget.Generation, budget.RequestBindingIdentity));
        Throws("worker_memory_binding_invalid", () =>
            budget.Validate(Profile with { MemoryPolicy = null }, budget.JobId, budget.WorkerLaunchId,
                budget.Generation, budget.RequestBindingIdentity));
    }

    private static void Evidence() => GuardCase((g, p) => {
        var initial = g.MemorySummary!;
        Require(initial.FirstWarningAvailableBytes == null && initial.LowIntervalDurationMilliseconds == null,
            "Absent observations became zero.");
        Tick(g, p, 250, 0); Tick(g, p, 3250, 0);
        var stopped = g.MemorySummary!;
        Require(stopped.StopAvailableBytes == 0 && stopped.LowIntervalMinimumAvailableBytes == 0 &&
            ProductionExecutionProfileProtocol.SerializeCanonical(stopped).Length <= 4096 &&
            stopped.Describe().Contains("stop_available_bytes=0", StringComparison.Ordinal), "Zero/size/display evidence differs.");
        Throws("worker_memory_binding_invalid", () => (stopped with { LowIntervalDurationMilliseconds = 2999 }).Validate());
        Throws("worker_memory_binding_invalid", () => (stopped with { FirstWarningMilliseconds = null }).Validate());
        Throws("worker_memory_binding_invalid", () => (stopped with { StopAvailableBytes = -1 }).Validate());
        Throws("worker_memory_binding_invalid", () => (stopped with { Budget = stopped.Budget with { EffectiveWorkingSetBytes = long.MaxValue } }).Validate());
    });

    private static void ActualWorker(ProjectServicePaths parent, string name, string? expectedReason,
        bool seed = false, bool diagnosticFailure = false)
    {
        using var harness = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "m-" + name);
        if (seed)
        {
            var baseline = harness.WriteHandoff(Guid.NewGuid().ToString("D"),
                SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity, SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
            var baselinePaths = new SourceEpochWorkerPaths(harness.Paths, baseline.JobId);
            var initial = new FastFullRebuildCoordinator(harness.Paths, harness.Publisher)
                .RunAsync(baselinePaths.HandoffPath).GetAwaiter().GetResult();
            Require(initial.Published, "Generated prior active generation did not publish.");
        }
        var activeBefore = harness.Publisher.ReadActive()?.Generation ?? "";
        var id = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(id, activeBefore.Length == 0 ? null : activeBefore);
        var probe = new Probe { Available = 4 * 1024 * MiB, WorkingSetBytes = 100 };
        var handoff = harness.WriteHandoff(id, SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity, Profile, probe);
        Require(probe.AvailableReads == 1, "Launch sampled more than once.");
        harness.RecordLaunch(adapter, id, handoff);
        var workerPaths = new SourceEpochWorkerPaths(harness.Paths, handoff.JobId);
        if (name == "initial") probe.WorkingSetBytes = handoff.MemoryBudget!.EffectiveWorkingSetBytes + 1;
        if (diagnosticFailure) Directory.CreateDirectory(workerPaths.CostDiagnosticsPath);
        var observer = new MemoryObserver(probe, name);
        var exit = FastFullRebuildWorkerProcess.RunAsync(harness.Paths, workerPaths.HandoffPath,
            probe, probe, probe, observer).GetAwaiter().GetResult();
        Require(exit == (expectedReason == null ? 0 : 1), "Actual Worker entry did not return its declared success/failure exit.");
        var result = IndexWorkerProtocol.ReadFastResult(harness.Paths, workerPaths.ResultPath, handoff);
        Require(result.MemorySummary != null && result.MemorySummary.Budget == handoff.MemoryBudget &&
            result.Schema == FastFullRebuildWorkerResult.MemorySchema &&
            result.Published == (expectedReason == null), "Actual terminal lost policy, budget, or outcome.");
        var summary = result.MemorySummary!;
        Console.WriteLine("Actual memory terminal " + name + ": reason=" + result.Reason +
            "; classification=" + result.FailureAttribution?.Initiating?.Classification +
            "; candidate_removed=" + !Directory.Exists(workerPaths.CandidateRoot) + "; " +
            Encoding.UTF8.GetString(ProductionExecutionProfileProtocol.SerializeCanonical(summary)));
        if (expectedReason != null)
        {
            Require(result.Reason == expectedReason && result.FailureAttribution?.Initiating?.Classification == "resource_failure" &&
                result.ActiveGenerationBefore == activeBefore && result.ActiveGenerationAfter == activeBefore &&
                harness.Publisher.ReadActive()?.Generation == (activeBefore.Length == 0 ? null : activeBefore) &&
                !Directory.Exists(workerPaths.CandidateRoot), "Actual failure lost initiating reason, prior generation, or abort cleanup.");
            if (name == "sustain") Require(summary.LowIntervalDurationMilliseconds == 3000 &&
                summary.StopAvailableBytes == 128 * MiB, "Actual sustained trigger evidence differs.");
            if (name == "initial") Require(observer.SourceBoundaryCount == 0 && result.ProcessedRecords == 0 &&
                result.IdentityCount == 0, "Initialization pressure accessed sources.");
            if (diagnosticFailure) Require(result.FailureAttribution!.Secondary.Any(x => x.Code == "candidate_cost_diagnostics_failed"),
                "Secondary diagnostic failure replaced memory reason.");
        }
        else Require(summary.RecoveryAvailableBytes == 256 * MiB &&
            summary.FirstWarningAvailableBytes == 128 * MiB, "Actual transient recovery was lost.");
        adapter.CompleteActiveFastIndex(result);
        Require(harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)?.Disposition ==
            (result.Published ? "published" : "failed"), "Service terminal acknowledgement differs.");
        if (!result.Published) Require(adapter.Snapshot().LastError.Contains(summary.Describe(), StringComparison.Ordinal),
            "Service/display-facing LastError lost exact numeric memory evidence.");
        Throws("worker_memory_binding_invalid", () => (result with { MemorySummary = summary with {
            Budget = summary.Budget with { JobId = "forged-job" } } }).Validate(handoff));
        Require(probe.TimerDisposed, "Actual memory guard timer was not released.");
    }

    private static void ActualService(ProjectServicePaths parent)
    {
        using var harness = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "m-service");
        var store = new ProductionExecutionProfileStore(harness.Paths);
        var idleCoordinator = new ProjectServiceCoordinator(initialized: true, hasCompleteActiveIndex: true);
        Require(idleCoordinator.TryStart(ServiceStartOrigin.EditorOpened), "Generated Service idle admission failed.");
        store.Activate(idleCoordinator.Snapshot(), "development_validation", 2);
        var id = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(id);
        var result = harness.RunProductionV2(adapter, id);
        var workerPaths = new SourceEpochWorkerPaths(harness.Paths, "job-" + Guid.Parse(id).ToString("N"));
        var handoff = IndexWorkerProtocol.ReadFastHandoff(harness.Paths, workerPaths.HandoffPath).Handoff;
        Require(result.Published && result.MemorySummary != null && result.MemorySummary.Budget == handoff.MemoryBudget &&
            handoff.ExecutionProfile.ProfileVersion == 2, "Actual Service launch/child did not share its pinned memory budget.");
        adapter.CompleteActiveFastIndex(result);
        Require(harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)?.Disposition == "published",
            "Memory policy changed success acknowledgement.");
        // Exercise an actual warning-only production session with deterministic probe, while keeping success complete.
        var next = Guid.NewGuid().ToString("D");
        var launch = new Probe { Available = 4 * 1024 * MiB };
        var nextHandoff = harness.WriteHandoff(next, SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity, Profile, launch);
        launch.Available = 300 * MiB;
        var nextPaths = new SourceEpochWorkerPaths(harness.Paths, nextHandoff.JobId);
        var run = new FastFullRebuildCoordinator(harness.Paths, harness.Publisher,
            memoryProbe: launch, memoryClock: launch, memoryTimerFactory: launch)
            .RunAsync(nextPaths.HandoffPath).GetAwaiter().GetResult();
        Require(run.Published && run.MemorySummary!.FirstWarningAvailableBytes == 300 * MiB &&
            run.MemorySummary.LowIntervalFirstMilliseconds == null, "Warning-only run failed or became incomplete.");
    }

    private static void OrdinaryConsumer(ProjectServicePaths parent, bool fail, bool recover)
    {
        using var harness = new FullRebuildV2ActivationContractTests.ActivationHarness(parent,
            "m-ordinary-" + (fail ? "fail" : "success") + (recover ? "-recover" : "-normal"));
        var idle = new ProjectServiceCoordinator(initialized: true, hasCompleteActiveIndex: true);
        Require(idle.TryStart(ServiceStartOrigin.EditorOpened), "Ordinary fixture idle admission failed.");
        var profileStore = new ProductionExecutionProfileStore(harness.Paths);
        profileStore.Activate(idle.Snapshot(), "development_validation", 2);
        var profile = profileStore.ObserveActive();
        var commandId = Guid.NewGuid().ToString("D");
        var command = new ExternalEditorCommand(ExternalControlProtocol.CommandAuthority, "full_index", commandId,
            ExternalControlProtocol.CommandSchema, harness.Configuration.ConfigurationHash,
            ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow), harness.Configuration.InstanceId,
            harness.Configuration.PackageVersion, harness.Configuration.ProjectId, 0);
        ExternalControlProtocol.WriteCanonical(harness.Store.Paths,
            harness.Store.Paths.GetRequestPath(ExternalCommandSlot.Index), command, replace: false);
        var adapter = harness.CreateAdapter();
        Require(adapter.ProcessOnce(), "Ordinary fixture command admission failed.");
        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var paths = new IndexWorkerPaths(harness.Paths, jobId);
        var roots = ProductionSourceRootResolver.Resolve(harness.ProjectRoot, harness.Configuration);
        var plan = new ManifestReconcilePlan(ManifestReconcileMode.Full, new[] { ManifestReconcileReason.ManualFull },
            Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
        var manifest = ReconcileManifestStore.Publish(harness.Paths, Path.Combine(harness.Paths.ManifestJobsRoot, jobId),
            new ManifestScopeDescriptor(harness.Configuration.ConfigurationHash, roots.Select(x => x.Scope).ToArray()),
            ProductionManifestScanner.Enumerate(roots, new ProductionExcludeMatcher(harness.Configuration.Excludes),
                CancellationToken.None, continueOnInvalidMeta: true),
            new ManifestStoreOptions(new ExternalSortOptions(2048, 8, 256 * 1024)));
        var receipt = new IndexWorkerManifestReceipt(IndexWorkerManifestReceipt.ExpectedSchema,
            ManifestInvariant.ComputeScopeHash(manifest.Descriptor.Scope), ManifestReconcilePlanner.ComputePlanHash(plan),
            IndexWorkerProtocol.ComputeSha256(manifest.DescriptorPath), manifest.Descriptor.RecordCount,
            manifest.Descriptor.IndexedRecordCount, true, null);
        var probe = new Probe();
        var request = new IndexWorkerRequest(IndexWorkerRequest.MemorySchema, jobId, Guid.NewGuid().ToString("D"),
            manifest.DescriptorPath, plan, receipt, roots.Select(x => x.Binding).ToArray(),
            new IndexWorkerAttemptSettingsStore(harness.Paths).LoadOrDefault(harness.Configuration.ProjectId),
            profile, RequireCompleteCandidate: true) { WorkerLaunchId = Guid.NewGuid().ToString("D") };
        request = request with { MemoryBudget = WorkerMemoryBudget.Capture(profile, jobId, request.WorkerLaunchId,
            request.Generation, receipt.PlanHash, probe) };
        Require(probe.AvailableReads == 1, "Ordinary fixture launch sample was repeated.");
        IndexWorkerProtocol.WriteRequest(harness.Paths, request);
        var serviceTiming = adapter.GetActiveJobTiming(commandId)
            ?? throw new InvalidOperationException("Ordinary fixture did not create Service timing session.");
        serviceTiming.EnterManifestBuild();
        serviceTiming.EnterWorkerLaunchHandoff();
        using (var process = Process.GetCurrentProcess())
            adapter.RecordWorkerLaunched(commandId, new IndexWorkerLaunchObservation(request.WorkerLaunchId,
                process.Id, process.StartTime.ToUniversalTime().Ticks));
        if (fail) probe.WorkingSetBytes = request.MemoryBudget!.EffectiveWorkingSetBytes + 1;
        var exit = IndexWorkerProcess.RunAsync(harness.Paths, paths.RequestPath, probe, probe, probe, probe)
            .GetAwaiter().GetResult();
        Require(exit == 0, "Ordinary Worker did not converge a terminal result.");
        var result = IndexWorkerProtocol.ReadResult(harness.Paths, paths.ResultPath);
        Require(result.Schema == IndexWorkerResult.MemorySchema && result.MemorySummary?.Budget == request.MemoryBudget &&
            result.Published == !fail && result.State == (fail ? IndexWorkerTerminalState.Failed : IndexWorkerTerminalState.Published),
            "Ordinary actual Worker lost v4 budget/schema/outcome.");
        var resultHash = IndexWorkerProtocol.ComputeSha256(paths.ResultPath);
        var timingStore = new IndexJobTimingStore(harness.Paths, jobId);
        var workerTiming = timingStore.ReadWorker();
        Require(workerTiming?.ResultSchema == result.Schema && workerTiming.ResultSha256 == resultHash &&
            workerTiming.RequestSha256 == IndexWorkerProtocol.ComputeSha256(paths.RequestPath) &&
            workerTiming.WorkerLaunchId == request.WorkerLaunchId, "Ordinary Worker timing lost the actual envelope binding.");
        if (recover)
        {
            var recovered = ProductionIndexJob.ReadRecoveredResult(harness.Paths, harness.Configuration, commandId);
            // Converge the durable recovery path with its already admitted timing
            // session so the real Service timing consumer is observed as well.
            Require(adapter.TryRecoverTerminalIndex(recovered), "Ordinary terminal recovery was not consumed.");
        }
        else ProductionProjectServiceHost.CompleteIndex(adapter, harness.Publisher, result);
        var lifecycle = new IndexLifecycleReceiptStore(harness.Paths, jobId).Read(harness.Configuration);
        var ack = harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration);
        var timing = timingStore.ReadService();
        Require(lifecycle?.Stage == "terminal" && lifecycle.ResultSchema == result.Schema &&
            lifecycle.ResultSha256 == resultHash && lifecycle.WorkerLaunchId == request.WorkerLaunchId &&
            lifecycle.AckSha256 == IndexLifecycleReceiptStore.Hash(ack!.ToCanonicalBytes()) &&
            timing?.ResultSchema == result.Schema && timing.ResultSha256 == resultHash &&
            timing.WorkerTimingStatus == IndexJobPhaseTimingContract.WorkerTimingValid &&
            timing.WorkerTimingInvalidReason.Length == 0 &&
            timing.LifecycleSha256 == IndexWorkerProtocol.ComputeSha256(paths.LifecycleReceiptPath),
            "Ordinary normal/recovery lifecycle or Service timing rejected the actual v4 result.");
        if (fail)
        {
            var numeric = result.MemorySummary!.Describe();
            var status = ExternalControlProtocol.ReadCanonical<ExternalServiceStatusV3>(harness.Store.Paths,
                harness.Store.Paths.ServiceStatusPath, "ordinary memory Service UI status",
                value => value.Validate(harness.Configuration));
            Require(result.FailureCode == "resource_memory_budget_insufficient" &&
                ack?.Disposition == "failed" && ack.ErrorCode == result.FailureCode &&
                ack.ErrorMessage.Contains(numeric, StringComparison.Ordinal) &&
                adapter.Snapshot().LastError.Contains(numeric, StringComparison.Ordinal) &&
                status?.LastError.Contains(numeric, StringComparison.Ordinal) == true &&
                result.ActiveGenerationBefore == result.ActiveGenerationAfter && !Directory.Exists(paths.JobStagingRoot),
                "Ordinary normal/recovery failure projection lost numeric evidence, initiating reason, or cleanup.");
        }
        else Require(ack?.Disposition == "published" && adapter.Snapshot().LastError.Length == 0,
            "Ordinary v4 success gained a failure projection.");
        Require(IndexWorkerProtocol.ComputeSha256(paths.ResultPath) == resultHash && probe.TimerDisposed,
            "Ordinary convergence changed terminal evidence or retained the guard timer.");
    }

    private static void Throws(string expected, Action action)
    {
        try { action(); }
        catch (ProjectServiceContractException exception) { Require(exception.Code == expected, "Wrong explicit binding reason: " + exception.Code); return; }
        catch (IndexWorkerContractException exception) { Require(exception.Code == expected, "Wrong explicit memory reason: " + exception.Code); return; }
        throw new FixtureAssertionFailure("Invalid memory evidence was accepted: " + expected);
    }
    private static void Require(bool condition, string message) { if (!condition) throw new FixtureAssertionFailure(message); }
    private sealed class FixtureAssertionFailure(string message) : Exception(message);

    private sealed class Probe : IWorkerMemoryProbe, IIndexJobMonotonicClock, IIndexWorkerHeartbeatTimerFactory
    {
        public long Available = 4 * 1024 * MiB;
        public long WorkingSetBytes { get; set; } = 100;
        public bool Readable = true;
        public int AvailableReads;
        public long Milliseconds;
        public bool TimerDisposed;
        public Action? TimerTick;
        public bool TryAvailablePhysicalBytes(out long bytes) { AvailableReads++; bytes = Available; return Readable; }
        public long Frequency => 1000;
        public long GetTimestamp() => Milliseconds;
        public IDisposable CreatePeriodicTimer(Action tick, int intervalMilliseconds)
        { Require(intervalMilliseconds == 250, "Sampling interval changed."); TimerTick = tick; return new Release(this); }
        private sealed class Release(Probe owner) : IDisposable { public void Dispose() { owner.TimerDisposed = true; owner.TimerTick = null; } }
    }
    private sealed class MemoryObserver(Probe probe, string name) : ISourceEpochProductionObserver
    {
        public int SourceBoundaryCount;
        private bool sampled;
        public void Observe(SourceEpochProductionObservation observation)
        {
            if (observation.Phase is SourceEpochProductionPhases.InventoryCapture or SourceEpochProductionPhases.ManifestScan)
                SourceBoundaryCount++;
            if (sampled || observation.Phase != SourceEpochProductionPhases.RouteStarting) return;
            sampled = true;
            probe.Milliseconds = 250; probe.Available = 128 * MiB; probe.TimerTick!();
            if (name == "transient") { probe.Milliseconds = 500; probe.Available = 256 * MiB; probe.TimerTick!(); }
            else if (name == "probe") { probe.Milliseconds = 500; probe.Readable = false; probe.TimerTick!(); }
            else { probe.Milliseconds = 3250; probe.TimerTick!(); }
        }
    }
}
#endif
