#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;
using J = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal;

namespace Rice.UnityResDB.ProjectService;

// Real Windows FileShare.None acquisition and the production Store/observed-query
// paths. All projects and SQLite inputs are generated underneath the owned run.
internal static class Task327LockContentionControls
{
    internal static int Run(ProjectServicePaths paths)
    {
        var root = paths.CreateCaseRoot("task327-lock-contention");
        var cases = new List<string>();
        void Need(bool value, string label)
        { if (!value) throw new InvalidDataException("task327_" + label); cases.Add(label); }
        object? Get(object value, string name) => value.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(value);
        void Age(FormalBaseObservationStore store) => typeof(FormalBaseObservationStore).GetField("lastAdvance", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(store, Stopwatch.GetTimestamp() - 6 * Stopwatch.Frequency);
        (ProjectServicePaths Paths, J Journal, FormalBaseObservationStore Store, string Epoch) Fixture(string name, bool online = true)
        {
            var project = Path.Combine(root, name, "project");
            foreach (var folder in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(project, folder));
            var p = ProjectServicePaths.Production(project);
            var j = new J(p.GeneratedRoot, Guid.NewGuid().ToString("D"), new string('a', 64), new string('b', 64));
            using var process = Process.GetCurrentProcess();
            var producer = j.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
                new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
            var epoch = J.S(producer, "producer_epoch");
            var store = new FormalBaseObservationStore(p, j.ProjectId, j.InstanceId, j.ConfigHash);
            if (online) { j.Heartbeat(epoch); store.CaptureSnapshot(); j.Heartbeat(epoch); Need(store.CaptureSnapshot().Online, name + "_online"); }
            return (p, j, store, epoch);
        }
        FileStream Hold(J j) => new(Path.Combine(j.Root, "queue.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        string Gap(ProjectServicePaths p, string epoch) => Path.Combine(p.PocRoot, "formal-observation-gap-" + epoch + ".json");
        FormalBaseObservationSnapshot Busy(J j, FormalBaseObservationStore store)
        { using var held = Hold(j); return store.CaptureSnapshot(); }

        var normal = Fixture("short-contention");
        var advance = Get(normal.Store, "lastAdvance"); var heartbeat = Get(normal.Store, "heartbeat");
        var elapsed = Stopwatch.StartNew(); var busy = Busy(normal.Journal, normal.Store);
        Need(elapsed.ElapsedMilliseconds >= 250 && busy is { State: "unavailable", Reason: "producer_unavailable", Online: false }, "real_acquisition_timeout_unavailable");
        Need(Equals(advance, Get(normal.Store, "lastAdvance")) && Equals(heartbeat, Get(normal.Store, "heartbeat")), "busy_never_renews_lease");
        Need(!File.Exists(Gap(normal.Paths, normal.Epoch)), "short_contention_does_not_latch");
        var busyPath = Path.Combine(normal.Paths.PocRoot, "formal-observation-lock-contention-" + normal.Epoch + ".json");
        var busyBytes = File.ReadAllBytes(busyPath);
        using (var diagnostic = JsonDocument.Parse(busyBytes))
        {
            var d = diagnostic.RootElement;
            Need(d.GetProperty("schema").GetString() == "resdb-formal-base-lock-contention-diagnostic-v1" &&
                d.GetProperty("exception_hresult").GetInt32() == unchecked((int)0x80070020) &&
                d.GetProperty("capture_context").GetProperty("journal_lock_wait_ms").GetDouble() >= 250,
                "first_busy_diagnostic_attributable");
        }
        Busy(normal.Journal, normal.Store);
        Need(busyBytes.SequenceEqual(File.ReadAllBytes(busyPath)), "first_busy_diagnostic_bounded_immutable");
        normal.Journal.Heartbeat(normal.Epoch);
        Need(normal.Store.CaptureSnapshot() is { Online: true, Reason: "baseline_required" }, "release_full_reread_online");

        var cold = Fixture("cold", false);
        var coldBusy = Busy(cold.Journal, cold.Store);
        Need(!coldBusy.Online && Get(cold.Store, "observedProducer") == null && (long)Get(cold.Store, "lastAdvance")! == 0, "cold_busy_no_online_or_lease");
        Need(cold.Store.CaptureSnapshot() is { Online: false, Reason: "producer_unavailable" }, "cold_release_still_requires_admission");
        var startingAdvance = Get(cold.Store, "lastAdvance");
        Need(Busy(cold.Journal, cold.Store).Online == false && Equals(startingAdvance, Get(cold.Store, "lastAdvance")), "starting_busy_no_renewal");

        var expiry = Fixture("persistent-contention");
        using (var held = Hold(expiry.Journal))
        {
            var timer = Stopwatch.StartNew();
            FormalBaseObservationSnapshot current;
            do { current = expiry.Store.CaptureSnapshot(); } while (current.Reason != "observation_gap" && timer.Elapsed < TimeSpan.FromSeconds(7));
            Need(timer.Elapsed.TotalSeconds > 5 && current.Reason == "observation_gap", "real_persistent_lock_crosses_five_second_fence");
        }
        var firstGap = File.ReadAllBytes(Gap(expiry.Paths, expiry.Epoch));
        Need(Busy(expiry.Journal, expiry.Store).Reason == "observation_gap" && firstGap.SequenceEqual(File.ReadAllBytes(Gap(expiry.Paths, expiry.Epoch))), "old_gap_never_cleared_by_busy");
        var late = Fixture("late-new-heartbeat"); Age(late.Store);
        Need(Busy(late.Journal, late.Store).Reason == "observation_gap", "aged_lease_busy_latches");
        late.Journal.Heartbeat(late.Epoch);
        Need(late.Store.CaptureSnapshot().Reason == "observation_gap", "new_heartbeat_cannot_renew_latched_epoch");

        var cancelled = Fixture("cancellation");
        using (var held = Hold(cancelled.Journal))
        using (var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(30)))
        {
            var stopped = false;
            try { cancelled.Store.CaptureSnapshot(cancel.Token); } catch (OperationCanceledException) { stopped = true; }
            Need(stopped && !File.Exists(Gap(cancelled.Paths, cancelled.Epoch)), "cancel_during_acquisition_propagates_without_gap");
        }
        var broken = Fixture("invalid-head-after-busy"); Busy(broken.Journal, broken.Store);
        var producer = broken.Journal.ReadProducer();
        File.WriteAllText(broken.Journal.EpochPath(J.S(producer, "queue_epoch"), "head.json"), "{broken");
        Need(broken.Store.CaptureSnapshot().Reason == "observation_gap", "release_revalidates_chain");
        var denied = Fixture("other-acquisition-error");
        File.Delete(Path.Combine(denied.Journal.Root, "queue.lock")); Directory.CreateDirectory(Path.Combine(denied.Journal.Root, "queue.lock"));
        Need(denied.Store.CaptureSnapshot().Reason == "observation_gap", "other_acquisition_io_remains_gap");

        var window = Fixture("admitted-window");
        window.Journal.OpenMutationWindow(window.Epoch, J.S(window.Journal.ReadProducer(), "editor_session_id"), new string('c', 32), "Assets/a.mat", "Material", TimeSpan.FromSeconds(30));
        Need(window.Store.CaptureSnapshot().Reason == "mutation_in_progress", "window_previously_admitted"); Age(window.Store);
        Need(Busy(window.Journal, window.Store) is { Reason: "producer_unavailable", Online: false } && !File.Exists(Gap(window.Paths, window.Epoch)), "busy_keeps_only_existing_window_exception");
        Need(window.Store.CaptureSnapshot().Reason == "mutation_in_progress", "window_revalidated_after_busy");
        using (window.Journal.Lock()) window.Journal.RetireMutationAttempt(window.Journal.ReadProducer(), "failed", "generated_control_retirement");

        // A valid empty publication makes a positive fresh status possible. Only
        // the healthy half is injected; the busy half is an actual Store capture.
        var query = Fixture("query-before-after");
        var generation = Guid.NewGuid().ToString("D");
        var publication = BuildEmpty(root, query.Journal, generation);
        var identity = new ExternalQueryWireIdentity(query.Journal.ProjectId, query.Journal.InstanceId, query.Journal.ConfigHash);
        var healthy = new FormalBaseObservationSnapshot("fresh", "caught_up", Guid.NewGuid().ToString("D"), query.Epoch,
            J.S(query.Journal.ReadProducer(), "queue_epoch"), 0, 0, generation, new string('c', 64), "healthy", true);
        var request = new FormalBaseWireRequest(Guid.NewGuid().ToString("D"), identity, "status", true, null, null, null, 4);
        FormalBaseQueryEnvelope Call(bool requireFresh, int busySide)
        {
            var n = 0;
            return FormalBaseQueryCodec.Decode(FormalBaseQueryObservedService.Execute(request with { RequireFresh = requireFresh }, publication,
                _ => ++n == busySide ? Busy(query.Journal, query.Store) : healthy, new(CancellationToken.None)), new(CancellationToken.None));
        }
        Need(Call(true, 0).Result is FormalBaseWireObserved { Freshness.State: "fresh" }, "positive_query_fixture_fresh");
        foreach (var side in new[] { 1, 2 })
        {
            Need(Call(true, side).Error?.Code == "freshness_required", "actual_busy_side_" + side + "_rejects_require_fresh");
            Need(Call(false, side).Result is FormalBaseWireObserved { Freshness.State: "unavailable" }, "actual_busy_side_" + side + "_nonfresh_unavailable");
        }
        Need(!File.Exists(Gap(query.Paths, query.Epoch)), "query_busy_never_latched_short_contention");
        var report = Path.Combine(root, "result.json");
        File.WriteAllText(report, JsonSerializer.Serialize(new { status = "PASS", cases, evidence_class = "generated_actual_windows_lock_store_and_query", target_accesses = 0,
            source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256 = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(typeof(Program).Assembly.Location))) }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("TASK327_LOCK_CONTENTION_PASS " + cases.Count + " " + report);
        return 0;
    }

    private static string BuildEmpty(string root, J journal, string generation)
    {
        var dir = Path.Combine(root, "empty-publication"); Directory.CreateDirectory(dir); var db = Path.Combine(dir, "candidate.sqlite");
        var empty = Array.Empty<string>(); var scope = new[] { "Assets" };
        var coverage = new FormalBaseCoverage(new[] { "Material", "Animation" }, scope, empty,
            FormalBaseCoverage.HashStrings(scope, "formal-roots-v1"), FormalBaseCoverage.HashStrings(empty, "formal-exclusions-v1"),
            FormalBaseCoverage.HashStrings(empty, "formal-expected-v1"), 0, 0, 0, "not_observed");
        var context = new FormalBaseWriteContext(journal.ProjectId, journal.InstanceId, journal.ConfigHash, Guid.NewGuid().ToString("D"), coverage, Array.Empty<FormalBaseIdentity>());
        async Task Write()
        {
            await using var writer = new SingleWriterFactAggregator(db, new(128, 8, new(16, 65536), new(16, 65536)), formalBaseContext: context);
            await writer.PublishAsync(new CandidateCatalogCompleted(0, 0, 0, 0)); await writer.CompleteAsync();
        }
        Write().GetAwaiter().GetResult();
        var publication = Path.Combine(dir, "publication");
        using var store = FormalBaseSnapshotStore.OpenReadOnly(db);
        new ImmutableGenerationPublisher(root, publication).PublishFormalBase(store, generation);
        return publication;
    }
}
#endif
