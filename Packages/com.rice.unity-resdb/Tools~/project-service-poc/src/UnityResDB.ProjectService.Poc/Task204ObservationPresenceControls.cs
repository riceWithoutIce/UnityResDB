#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using J = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal;

namespace Rice.UnityResDB.ProjectService;

internal static class Task204ObservationPresenceControls
{
    internal static int Run(ProjectServicePaths paths)
    {
        var root = paths.CreateCaseRoot("task204-presence");
        var cases = new List<string>();
        void Need(bool value, string name)
        { if (!value) throw new InvalidDataException("task204_" + name); cases.Add(name); }
        (ProjectServicePaths Paths, J Journal, FormalBaseObservationStore Observer, string Epoch) Fixture(string name)
        {
            var project = Path.Combine(root, name);
            foreach (var folder in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(project, folder));
            var fp = ProjectServicePaths.Production(project);
            var journal = new J(fp.GeneratedRoot, Guid.NewGuid().ToString("D"), new string('a', 64), new string('b', 64));
            using var process = Process.GetCurrentProcess();
            var producer = journal.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
                new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
            var epoch = J.S(producer, "producer_epoch");
            var observer = new FormalBaseObservationStore(fp, journal.ProjectId, journal.InstanceId, journal.ConfigHash);
            observer.CaptureSnapshot(); journal.Heartbeat(epoch); observer.CaptureSnapshot(); journal.Heartbeat(epoch);
            return (fp, journal, observer, epoch);
        }

        // Deterministic scheduling control, NOT a reproduction of File.Replace.
        // Temporarily move the fixture producer while holding the real journal lock.
        // Old observer decides missing without waiting; fixed observer must wait for restoration.
        var scheduling = Fixture("scheduling");
        Need(scheduling.Observer.CaptureSnapshot().Reason == "baseline_required", "seed_online");
        var producerPath = Path.Combine(scheduling.Journal.Root, "producer.json");
        var staged = Path.Combine(scheduling.Journal.Root, "owned-scheduling-producer.json");
        var lockRequested = typeof(FormalBaseObservationStore).GetField("diagnosticLockRequested", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var previousLockRequest = lockRequested.GetValue(scheduling.Observer);
        Task<FormalBaseObservationSnapshot>? capture = null;
        bool premature = false, requested = false;
        using (scheduling.Journal.Lock())
        {
            File.Move(producerPath, staged);
            try
            {
                capture = Task.Run(() => scheduling.Observer.CaptureSnapshot());
                var timer = Stopwatch.StartNew();
                while (timer.ElapsedMilliseconds < 100 && !capture.IsCompleted)
                {
                    var currentRequest = lockRequested.GetValue(scheduling.Observer);
                    if (currentRequest != null && !currentRequest.Equals(previousLockRequest)) { requested = true; break; }
                    Thread.Sleep(1);
                }
                premature = capture.IsCompleted;
            }
            finally { File.Move(staged, producerPath); }
        }
        var scheduled = capture!.GetAwaiter().GetResult();
        Need(!premature && requested && scheduled.Reason == "baseline_required", "presence_waits_for_writer_lock");
        using (scheduling.Journal.Lock()) Need(true, "scheduled_capture_releases_lock");

        var missing = Fixture("missing");
        Need(missing.Observer.CaptureSnapshot().Online, "missing_seed_online");
        var missingPath = Path.Combine(missing.Journal.Root, "producer.json");
        var producerBytes = File.ReadAllBytes(missingPath);
        using (missing.Journal.Lock()) File.Delete(missingPath);
        Need(missing.Observer.CaptureSnapshot().Reason == "observation_gap", "genuine_missing_latches");
        using (missing.Journal.Lock()) File.WriteAllBytes(missingPath, producerBytes);
        missing.Journal.Heartbeat(missing.Epoch);
        Need(missing.Observer.CaptureSnapshot().Reason == "observation_gap", "same_epoch_return_cannot_clear");
        using var current = Process.GetCurrentProcess();
        var fresh = missing.Journal.StartProducer(Guid.NewGuid().ToString("D"), current.Id,
            new DateTimeOffset(current.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
        var freshEpoch = J.S(fresh, "producer_epoch");
        Need(missing.Observer.CaptureSnapshot().Reason == "producer_unavailable", "new_epoch_requires_handshake");
        missing.Journal.Heartbeat(freshEpoch); missing.Observer.CaptureSnapshot(); missing.Journal.Heartbeat(freshEpoch);
        Need(missing.Observer.CaptureSnapshot().Reason == "baseline_required", "explicit_new_epoch_requires_baseline");

        foreach (var folder in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(root, "cold", folder));
        var coldPaths = ProjectServicePaths.Production(Path.Combine(root, "cold"));
        var cold = new FormalBaseObservationStore(coldPaths, Guid.NewGuid().ToString("D"), new string('a',64), new string('b',64));
        Need(cold.CaptureSnapshot().State == "not_observed" && !Directory.Exists(Path.Combine(coldPaths.GeneratedRoot, "control", "formal-base-observation-v1")), "cold_no_state_created");
        using (var canceled = new CancellationTokenSource())
        {
            canceled.Cancel();
            try { cold.CaptureSnapshot(canceled.Token); throw new InvalidDataException("cancellation_not_propagated"); }
            catch (OperationCanceledException) { Need(true, "pre_cancellation_propagates_without_state"); }
        }
        var cancellation = Fixture("cancel_after_wait");
        using (var canceled = new CancellationTokenSource())
        {
            Task<FormalBaseObservationSnapshot> waiting;
            using (cancellation.Journal.Lock())
            {
                waiting = Task.Run(() => cancellation.Observer.CaptureSnapshot(canceled.Token));
                Need(SpinWait.SpinUntil(() => lockRequested.GetValue(cancellation.Observer) != null, 100), "cancel_wait_started");
                canceled.Cancel();
            }
            try { waiting.GetAwaiter().GetResult(); throw new InvalidDataException("wait_cancellation_not_propagated"); }
            catch (OperationCanceledException) { Need(true, "post_lock_cancellation_propagates"); }
        }
        using (cancellation.Journal.Lock()) Need(true, "canceled_capture_releases_lock");
        Need(cancellation.Observer.CaptureSnapshot().Reason == "baseline_required", "canceled_capture_does_not_latch_gap");

        foreach (var name in new[] { "foreign_producer", "foreign_head", "malformed_head" })
        {
            var fixture = Fixture(name);
            fixture.Observer.CaptureSnapshot();
            using (fixture.Journal.Lock())
            {
                if (name == "foreign_producer")
                { var value = fixture.Journal.ReadProducer(); value["project_id"] = Guid.NewGuid().ToString("D"); fixture.Journal.Save(Path.Combine(fixture.Journal.Root,"producer.json"), value, true); }
                else
                {
                    var producer = fixture.Journal.ReadProducer();
                    var path = fixture.Journal.EpochPath(J.S(producer,"queue_epoch"),"head.json");
                    if (name == "malformed_head") File.WriteAllText(path,"{bad");
                    else { var head=fixture.Journal.ValidateHead(producer); head["editor_session_id"]=Guid.NewGuid().ToString("D"); fixture.Journal.Save(path,head,true); }
                }
            }
            Need(fixture.Observer.CaptureSnapshot().Reason == "observation_gap", name + "_rejects");
            using (fixture.Journal.Lock()) Need(true, name + "_releases_lock");
        }
        // Natural configuration 2: real heartbeat writer, one real observer, two seconds.
        var concurrent = Fixture("natural_observer");
        long writes = 0, captures = 0, gaps = 0;
        Exception? writerError = null;
        using var stop = new CancellationTokenSource();
        var writer = new Thread(() =>
        {
            try { while (!stop.IsCancellationRequested) { concurrent.Journal.Heartbeat(concurrent.Epoch); Interlocked.Increment(ref writes); Thread.Sleep(1); } }
            catch (Exception error) { writerError = error; }
        });
        var elapsed = Stopwatch.StartNew();
        writer.Start();
        try
        {
            while (elapsed.ElapsedMilliseconds < 2000)
            {
                if (concurrent.Observer.CaptureSnapshot().Reason != "baseline_required") gaps++;
                captures++;
                Thread.Sleep(1);
            }
        }
        finally { stop.Cancel(); writer.Join(); elapsed.Stop(); }
        Need(writerError == null && writes > 0 && captures > 0 && gaps == 0, "real_writer_observer_contention_no_gap");
        using (concurrent.Journal.Lock()) Need(true, "contention_threads_joined_and_lock_released");
        var report = Path.Combine(root, "result.json");
        File.WriteAllText(report, JsonSerializer.Serialize(new { status = "PASS", cases, evidence_class = "isolated_real_observer_with_explicit_scheduling_injection", owned_tasks_completed = true,
            natural_configuration_2 = new { writes, captures, gaps, elapsed_seconds = elapsed.Elapsed.TotalSeconds, writer_pacing_ms = 1, observer_pacing_ms = 1, writer_error = writerError?.ToString() } }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("TASK204_PRESENCE_PASS " + cases.Count + " " + report);
        return 0;
    }
}
#endif
