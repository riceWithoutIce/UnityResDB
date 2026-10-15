#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text;

namespace Rice.UnityResDB.ProjectService;

internal static class MemoryIncidentEvidenceContractTests
{
    public const int ExpectedFixtureCount = 13;
    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        var cases = new (string Name, Action Test)[]
        {
            ("rate_2s_ring32_baseline_latest_extrema", () => Bounded(paths)),
            ("nullable_errors_clock_fault_nonfatal", () => Faults(paths)),
            ("system_commit_pages_units_invalid_overflow", Counters),
            ("exact_pid_start_reuse_exit_missing", Identity),
            ("first_cancel_separate_domains_concurrent", Cancellation),
            ("actual_service_success_reader_bindings", () => Service(paths, "success")),
            ("actual_service_cancel_preserves_terminal", () => Service(paths, "cancel")),
            ("actual_service_probe_failure_nonfatal", () => Service(paths, "probe")),
            ("actual_service_output_failure_nonfatal", () => Service(paths, "output")),
            ("actual_worker_guard_source_prior_active_cleanup", () => Worker(paths)),
            ("actual_control_user_cancel_first", () => Control(paths, false)),
            ("actual_control_editor_close_first", () => Control(paths, true)),
            ("actual_worker_budget_source_cleanup", () => Budget(paths))
        };
        var result = new List<ContractFixtureResult>();
        foreach (var (name, test) in cases)
        {
            var watch = Stopwatch.StartNew();
            try { test(); result.Add(new(name, true, watch.ElapsedTicks * 1_000_000 / Stopwatch.Frequency, null)); }
            catch (Exception e) { result.Add(new(name, false, watch.ElapsedTicks * 1_000_000 / Stopwatch.Frequency, e.ToString())); break; }
        }
        return result;
    }
    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }
    private sealed class Probe : IMemoryIncidentProbe, IIndexJobMonotonicClock
    {
        public long Now;
        public bool Throw, ClockThrow;
        public long Frequency => 1000;
        public long GetTimestamp() => ClockThrow ? throw new IOException("clock fixture") : Now;
        public ProcessMemoryObservation Process(BoundMemoryProcess? identity) => Throw ? throw new IOException("probe fixture") :
            identity == null ? new(null, null, "not_bound") : new(100 + Now, 200 + Now, "none");
        public SystemMemoryObservation System() => Throw ? throw new IOException("probe fixture") :
            new(100000 - Now, 2 + Now, 200000, 199998 - Now, "none");
    }
    private static MemoryIncidentCollector Collector(Probe p)
    {
        var c = new MemoryIncidentCollector(new("unity", 1, 1, "unix_ms"), new("service", 2, 2, "utc_ticks"), "fixture", p, p);
        c.BindWorker(new(Guid.NewGuid().ToString("D"), 3, 3)); return c;
    }
    private static void Bounded(ProjectServicePaths paths)
    {
        using var h = new FullRebuildV2ActivationContractTests.ActivationHarness(paths, "incident-bounded");
        var handoff = h.WriteHandoff(Guid.NewGuid().ToString("D"), SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        var p = new Probe(); var c = Collector(p); c.Sample("admission_prelaunch");
        p.Now = 1999; c.Sample(); Require(c.Capture(handoff, "", "", null, null).SampleCount == 1, "Sampled below 2 seconds.");
        for (var i = 1; i <= 40; i++) { p.Now = i * 2000; c.Sample(); }
        c.Sample();
        var r = c.Capture(handoff, new string('a', 64), new string('b', 64), null, null);
        Require(r.SampleCount == 41 && r.Recent.Count == 32 && r.Recent[0].Milliseconds == 18000 &&
            r.Baseline!.Milliseconds == 0 && r.Latest!.Milliseconds == 80000 &&
            r.Extrema.WorkerPrivatePeak == 80200 && r.Extrema.AvailablePhysicalMinimum == 20000 &&
            r.Extrema.RemainingCommitMinimum == 119998, "Ring, baseline, latest or run extrema lost.");
        var bytes = ExternalControlProtocol.SerializeCanonical(r);
        Require(bytes.Length <= 32768, "Canonical record oversized.");
        var oversized = r with { EditorSessionId = new string('x', 32769) };
        Require(!MemoryIncidentEvidenceStore.TryPublish(h.Paths, new(h.Paths, handoff.JobId), oversized), "Oversized output was accepted.");
        Console.WriteLine($"MEMORY_INCIDENT_BOUND|bytes={bytes.Length}|samples={r.SampleCount}|ring={r.Recent.Count}|sha256={ExternalControlProtocol.ComputeSha256(bytes)}");
    }
    private static void Faults(ProjectServicePaths paths)
    {
        using var h = new FullRebuildV2ActivationContractTests.ActivationHarness(paths, "incident-fault");
        var handoff = h.WriteHandoff(Guid.NewGuid().ToString("D"), SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        var p = new Probe { Throw = true }; var c = Collector(p); c.Sample("admission_prelaunch");
        var r = c.Capture(handoff, "", "", null, null);
        Require(r.Status == "partial" && r.UnavailableCount == 1 && r.Baseline!.System.CommitUsedBytes == null &&
            r.Baseline.Worker.PrivateBytes == null && r.Baseline.Worker.Unavailable == "probe_error", "Missing evidence became zero or complete.");
        p.Throw = false; p.Now = 2000; c.Sample(); p.Now = 1; c.Sample();
        r = c.Capture(handoff, "", "", null, null); Require(r.SampleCount == 2 && r.PartialReason == "clock_or_probe_error", "Clock regression fabricated a sample.");
        p.ClockThrow = true; c.Sample();
        new FirstObservedCancellation("fault", p).Observe("user_cancel", "test");
    }
    private static void Counters()
    {
        var r = WindowsMemoryIncidentProbe.FromPages(10, 20, 40, 4096);
        Require(r.AvailablePhysicalBytes == 40960 && r.CommitUsedBytes == 81920 && r.CommitLimitBytes == 163840 &&
            r.RemainingCommitBytes == 81920, "GetPerformanceInfo pages were treated as bytes.");
        Require(WindowsMemoryIncidentProbe.FromPages(1, 5, 4, 4096).CommitUsedBytes == null &&
            WindowsMemoryIncidentProbe.FromPages(ulong.MaxValue, 1, 2, 4096).AvailablePhysicalBytes == null &&
            WindowsMemoryIncidentProbe.FromPages(1, 1, 2, 0).Unavailable == "invalid_counters", "Invalid counters were inferred.");
    }
    private static void Identity()
    {
        using var process = Process.GetCurrentProcess();
        var p = WindowsMemoryIncidentProbe.Instance;
        var identity = new BoundMemoryProcess("service", process.Id, process.StartTime.ToUniversalTime().Ticks, "utc_ticks");
        Require(p.Process(identity).PrivateBytes > 0 && p.Process(identity).WorkingSetBytes > 0, "Exact process probe unavailable.");
        var reused = p.Process(identity with { StartIdentity = identity.StartIdentity + 1 });
        Require(reused.Unavailable == "identity_mismatch" && reused.WorkingSetBytes == null, "Reused identity sampled.");
        Require(p.Process(null).WorkingSetBytes == null && p.Process(identity with { Pid = int.MaxValue }).PrivateBytes == null,
            "Unbound/exited identity became zero.");
    }
    private static void Cancellation()
    {
        var p = new Probe(); var service = new FirstObservedCancellation("service:fixture", p);
        p.Now = 10; service.Observe("user_cancel", "cancel_command");
        p.Now = 20; service.Observe("service_shutdown", "shutdown");
        var worker = new FirstObservedCancellation("worker:fixture", p); p.Now = 21;
        worker.Observe("resource_guard:resource_working_set", "inventory");
        Require(service.Capture() == new ObservedCancellation("user_cancel", "service:fixture", 10, "cancel_command") &&
            worker.Capture()!.Milliseconds == 1 && worker.Capture()!.Domain != service.Capture()!.Domain, "Later source overwrote first or domains merged.");
        var simultaneous = new FirstObservedCancellation("service:simultaneous", p);
        Parallel.Invoke(() => simultaneous.Observe("user_cancel", "cancel_command"), () => simultaneous.Observe("service_shutdown", "shutdown"));
        var first = simultaneous.Capture(); simultaneous.Observe("run_budget_expired", "wait");
        Require(first == simultaneous.Capture() && first!.Source is "user_cancel" or "service_shutdown", "Simultaneous observations invented an ordering.");
    }
    private static void Service(ProjectServicePaths paths, string mode)
    {
        using var h = new FullRebuildV2ActivationContractTests.ActivationHarness(paths, "incident-service-" + mode);
        var id = Guid.NewGuid().ToString("D"); var adapter = h.AdmitV2(id);
        using var cancellation = new CancellationTokenSource();
        var first = new FirstObservedCancellation("service:fixture");
        var probe = mode == "probe" ? new Probe { Throw = true } : null;
        var wrote = false;
        var result = ProductionFastFullRebuildJob.RunAsync(h.Paths, h.Configuration, id,
            typeof(ProjectServiceRuntime).Assembly.Location, cancellation.Token,
            observation => {
                adapter.RecordWorkerLaunched(id, observation);
                if (mode == "cancel") { first.Observe("user_cancel", "cancel_command"); cancellation.Cancel(); }
                if (mode == "output") Directory.CreateDirectory(MemoryIncidentEvidenceStore.PathFor(new(h.Paths, "job-" + Guid.Parse(id).ToString("N"))));
            }, () => adapter.RecordDuplicateWorkerLaunchRejected(id), adapter.GetActiveJobTiming(id),
            deferLargeYaml: true, commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity,
            cancellationEvidence: first, incidentProbe: probe, incidentPublicationObserver: success => wrote = success).GetAwaiter().GetResult();
        var p = new SourceEpochWorkerPaths(h.Paths, result.JobId);
        var handoff = IndexWorkerProtocol.ReadFastHandoff(h.Paths, p.HandoffPath).Handoff;
        Require(result.Published == (mode != "cancel") && result.ActiveGenerationAfter == (result.Published ? result.Generation : result.ActiveGenerationBefore), "Diagnostics changed build/publication.");
        if (mode != "output")
        {
            Require(wrote, "Service collector failed to publish.");
            var record = MemoryIncidentEvidenceStore.Read(h.Paths, p, handoff);
            Require(record.Baseline!.Boundary == "admission_prelaunch" && record.Latest!.Boundary == "terminal_postexit" &&
                record.Worker!.Pid > 0 && record.Service.Pid == Environment.ProcessId &&
                record.ResultSha256 == IndexWorkerProtocol.ComputeSha256(p.ResultPath), "Actual collector/reader lost bindings or boundaries.");
            if (mode == "cancel") Require(record.ServiceCancellation!.Source == "user_cancel" && record.WorkerCancellation!.Source == "service_signal_observed", "Actual cancellation sources lost.");
            if (mode == "probe") Require(record.Status == "partial" && record.UnavailableCount > 0, "Probe failure claimed complete evidence.");
            var forged = handoff with { WorkerLaunchId = Guid.NewGuid().ToString("D") };
            var rejected = false; try { MemoryIncidentEvidenceStore.Read(h.Paths, p, forged); } catch { rejected = true; }
            Require(rejected, "Reader accepted mismatched launch.");
            Console.WriteLine($"MEMORY_INCIDENT_SERVICE|mode={mode}|bytes={new FileInfo(MemoryIncidentEvidenceStore.PathFor(p)).Length}|sha256={IndexWorkerProtocol.ComputeSha256(MemoryIncidentEvidenceStore.PathFor(p))}|published={result.Published}|status={record.Status}");
        }
        else Require(!wrote && MemoryIncidentEvidenceStore.Availability(h.Paths, p, handoff) == "unavailable", "Output failure reported complete evidence.");
        adapter.CompleteActiveFastIndex(result);
        Require(h.Store.ReadAck(ExternalCommandSlot.Index, h.Configuration)!.Disposition == (result.Published ? "published" : "cancelled"), "Terminal consumer changed outcome.");
        Require(!Directory.Exists(p.CandidateRoot), "Actual staging cleanup incomplete.");
    }
    private static void Worker(ProjectServicePaths paths)
    {
        using var h = new FullRebuildV2ActivationContractTests.ActivationHarness(paths, "incident-guard");
        var id = Guid.NewGuid().ToString("D"); var adapter = h.AdmitV2(id);
        var profile = ProductionExecutionProfileRegistry.Package.Resolve("development_validation", 2).CreateSnapshot(0);
        var probe = new GuardProbe();
        var handoff = h.WriteHandoff(id, SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity, profile, probe);
        h.RecordLaunch(adapter, id, handoff);
        var p = new SourceEpochWorkerPaths(h.Paths, handoff.JobId);
        Require(FastFullRebuildWorkerProcess.RunAsync(h.Paths, p.HandoffPath, probe).GetAwaiter().GetResult() == 1, "Guard fixture did not fail.");
        var result = IndexWorkerProtocol.ReadFastResult(h.Paths, p.ResultPath, handoff);
        Require(result.Reason == "resource_memory_budget_insufficient" && result.FirstObservedCancellation!.Source == "resource_guard:resource_memory_budget_insufficient" &&
            result.FailureAttribution!.Initiating!.Classification == "resource_failure" && !result.Published &&
            result.ActiveGenerationBefore == result.ActiveGenerationAfter && !Directory.Exists(p.CandidateRoot), "Guard attribution masked initiating error or cleanup.");
        adapter.CompleteActiveFastIndex(result);
    }
    private sealed class GuardProbe : IWorkerMemoryProbe
    { public bool TryAvailablePhysicalBytes(out long bytes) { bytes = 400; return true; } public long WorkingSetBytes => 101; }
    private static void Control(ProjectServicePaths paths, bool editorClose)
    {
        using var h = new FullRebuildV2ActivationContractTests.ActivationHarness(paths, "incident-control-" + editorClose);
        var id = Guid.NewGuid().ToString("D"); var adapter = h.AdmitV2(id);
        var first = new FirstObservedCancellation("service:control"); adapter.CancellationObserved = first.Observe;
        if (editorClose)
        {
            using var editorProcess = Process.GetCurrentProcess();
            var session = new ExternalEditorSession(
                h.Configuration.ConfigurationHash,
                editorProcess.Id,
                new DateTimeOffset(editorProcess.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds(),
                h.Configuration.InstanceId,
                h.Configuration.PackageVersion,
                h.Configuration.ProjectId,
                0,
                Guid.NewGuid().ToString("D"),
                ExternalControlProtocol.EditorSessionSchema,
                "closing",
                ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow));
            ExternalControlProtocol.WriteCanonical(h.Store.Paths, h.Store.Paths.EditorSessionPath, session, replace: false);
        }
        else
        {
            var command = new ExternalEditorCommand(ExternalControlProtocol.CommandAuthority, "cancel", Guid.NewGuid().ToString("D"),
                ExternalControlProtocol.CommandSchema, h.Configuration.ConfigurationHash, ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow),
                h.Configuration.InstanceId, h.Configuration.PackageVersion, h.Configuration.ProjectId, 0);
            ExternalControlProtocol.WriteCanonical(h.Store.Paths, h.Store.Paths.GetRequestPath(ExternalCommandSlot.Cancel), command, replace: false);
        }
        Require(adapter.ProcessOnce() && adapter.Snapshot().Service.CancellationRequested &&
            first.Capture()!.Source == (editorClose ? "editor_close_observed" : "user_cancel"), "Production control source was guessed or unavailable.");
        first.Observe("unknown", "linked"); Require(first.Capture()!.Source != "unknown", "Linked token replaced direct source.");
    }
    private static void Budget(ProjectServicePaths paths)
    {
        using var h = new FullRebuildV2ActivationContractTests.ActivationHarness(paths, "incident-budget");
        var id = Guid.NewGuid().ToString("D"); var adapter = h.AdmitV2(id);
        var handoff = h.WriteHandoff(id, SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity,
            runBudget: FullRebuildRunBudget.Create(1, ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow.AddSeconds(-2))));
        var p = new SourceEpochWorkerPaths(h.Paths, handoff.JobId);
        h.RecordLaunch(adapter, id, handoff);
        var exit = FastFullRebuildWorkerProcess.RunAsync(h.Paths, p.HandoffPath).GetAwaiter().GetResult();
        var result = IndexWorkerProtocol.ReadFastResult(h.Paths, p.ResultPath, handoff);
        Require(exit == 2 && result.Reason == "stop_budget_expired" && result.FirstObservedCancellation!.Source == "run_budget_expired" &&
            result.ActiveGenerationBefore == result.ActiveGenerationAfter && !Directory.Exists(p.CandidateRoot), "Actual Worker budget attribution or outcome changed.");
        adapter.CompleteActiveFastIndex(result);
    }
}
#endif
