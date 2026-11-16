#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using J = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal;

namespace Rice.UnityResDB.ProjectService;

internal static class Task189ObservationControls
{
    internal static int Run(ProjectServicePaths paths)
    {
        var root = paths.CreateCaseRoot("task189-observation");
        var cases = new List<string>();
        void Need(bool value, string name) { if (!value) throw new InvalidDataException("task189_observation_" + name); cases.Add(name); }
        void Reject(Action action, string name)
        { try { action(); } catch (InvalidDataException) { cases.Add(name); return; } throw new InvalidDataException("task189_observation_accept_" + name); }
        var project = Path.Combine(root, "project");
        foreach (var folder in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(project, folder));
        var fixturePaths = ProjectServicePaths.Production(project);
        var projectId = Guid.NewGuid().ToString("D"); var instance = new string('a', 64); var config = new string('b', 64);
        var journal = new J(fixturePaths.GeneratedRoot, projectId, instance, config);
        var observer = new FormalBaseObservationStore(fixturePaths, projectId, instance, config);
        Need(observer.CaptureSnapshot().State == "not_observed", "missing_is_not_observed");
        using var process = Process.GetCurrentProcess();
        var producer = journal.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
            new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
        var epoch = J.S(producer, "producer_epoch"); var queue = J.S(producer, "queue_epoch");
        void AgeJournal() => typeof(J).GetField("lastProducerActivity", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(journal,
            Stopwatch.GetTimestamp() - 11 * Stopwatch.Frequency);
        void AgeObserver() => typeof(FormalBaseObservationStore).GetField("lastAdvance", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(observer,
            Stopwatch.GetTimestamp() - 11 * Stopwatch.Frequency);
        Need(J.S(producer, "state") == "starting" && observer.CaptureSnapshot().Reason == "producer_unavailable", "startup_not_online");
        Reject(() => observer.EstablishFence("job-" + Guid.NewGuid().ToString("N"), null), "startup_cannot_fence");
        AgeJournal(); AgeObserver();
        Need(journal.Append(epoch, new[] { "Assets/startup.mat" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()) == 1,
            "delayed_startup_callback_persisted");
        journal.Heartbeat(epoch);
        Need(J.S(journal.ReadProducer(), "state") == "starting" && observer.CaptureSnapshot().Reason == "producer_unavailable", "late_first_tick_not_gap_or_online");
        AgeJournal(); AgeObserver(); journal.Heartbeat(epoch);
        Need(J.S(journal.ReadProducer(), "state") == "starting" && observer.CaptureSnapshot().Reason == "producer_unavailable", "late_startup_tick_restarts_handshake");
        journal.Append(epoch, Array.Empty<string>(), new[] { "Assets/startup.mat" }, Array.Empty<string>(), Array.Empty<string>());
        AgeObserver(); journal.Heartbeat(epoch);
        Need(J.S(journal.ReadProducer(), "state") == "observing" && observer.CaptureSnapshot().Reason == "baseline_required", "timely_pair_activates_after_long_startup");
        var startupFence = observer.EstablishFence("job-" + Guid.NewGuid().ToString("N"), null);
        Need(startupFence.HighWatermark == 2 && J.N(journal.ValidateHead(journal.ReadProducer()), "high_watermark") == 2 &&
            File.Exists(journal.ObservationPath(queue, 1)) && File.Exists(journal.ObservationPath(queue, 2)), "activation_preserves_startup_chain_and_epoch");
        var startupEpoch = epoch;
        producer = journal.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
            new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
        epoch = J.S(producer, "producer_epoch"); queue = J.S(producer, "queue_epoch");
        Need(epoch != startupEpoch, "new_producer_starts_new_epoch");
        Need(observer.CaptureSnapshot().Reason == "producer_unavailable", "first_heartbeat_not_online");
        journal.Heartbeat(epoch);
        Need(observer.CaptureSnapshot().Reason == "producer_unavailable", "single_tick_not_online");
        journal.Heartbeat(epoch);
        Need(observer.CaptureSnapshot().Reason == "baseline_required", "zero_requires_baseline");
        var job = "job-" + Guid.NewGuid().ToString("N"); var fence = observer.EstablishFence(job, null);
        Need(fence.HighWatermark == 0 && observer.ReadFence(job) == fence, "fence_zero_roundtrip");
        Need(journal.Append(epoch, new[] { "Assets/a.mat" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()) == 1,
            "observation_commit");
        Need(observer.CaptureSnapshot().Reason == "baseline_required", "append_advances_heartbeat_without_gap");
        var head = journal.ValidateHead(journal.ReadProducer()); Need(J.N(head, "high_watermark") == 1, "head_chain_valid");
        var bytes = journal.ReadBytes(journal.ObservationPath(queue, 1), J.MaximumObservationBytes);
        Need(bytes.Length < J.MaximumObservationBytes && fence.HighWatermark == 0, "new_event_not_consumed_by_fence");
        Reject(() => journal.Append(epoch, new[] { "Assets/../bad" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()), "bad_path_rejected");
        Reject(() => journal.Append(epoch, new[] { "Assets/a.mat" }, Array.Empty<string>(), new[] { "Assets/a.mat" }, Array.Empty<string>()), "move_pair_rejected");
        var newer = journal.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
            new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
        var nextEpoch = J.S(newer, "producer_epoch");
        Need(observer.CaptureSnapshot().Reason == "producer_unavailable", "new_epoch_requires_heartbeat");
        journal.Heartbeat(nextEpoch); observer.CaptureSnapshot();
        journal.Heartbeat(nextEpoch);
        Need(observer.CaptureSnapshot().Reason == "baseline_required" && File.Exists(journal.EpochPath(queue, "head.json")), "new_epoch_keeps_old_evidence");
        // Controlled monotonic-clock fault injection, without wall-clock sleeps.
        typeof(J).GetField("lastProducerActivity", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(journal,
            Stopwatch.GetTimestamp() - 6 * Stopwatch.Frequency);
        journal.Heartbeat(nextEpoch);
        Need(J.S(journal.ReadProducer(), "state") == "gap" && observer.CaptureSnapshot().Reason == "observation_gap", "producer_pause_latches_gap");
        journal.Heartbeat(nextEpoch);
        Need(J.S(journal.ReadProducer(), "state") == "gap", "gap_cannot_resume_same_epoch");
        var freshProducer = journal.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
            new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
        var finalEpoch = J.S(freshProducer, "producer_epoch"); observer.CaptureSnapshot(); journal.Heartbeat(finalEpoch); observer.CaptureSnapshot(); journal.Heartbeat(finalEpoch); observer.CaptureSnapshot();
        typeof(FormalBaseObservationStore).GetField("lastAdvance", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(observer,
            Stopwatch.GetTimestamp() - 6 * Stopwatch.Frequency);
        journal.Heartbeat(finalEpoch);
        Need(observer.CaptureSnapshot().Reason == "observation_gap", "service_expiry_rejects_resumed_heartbeat");
        journal.Heartbeat(finalEpoch);
        Need(observer.CaptureSnapshot().Reason == "observation_gap", "service_expiry_stays_latched");
        var finalQueue = J.S(freshProducer, "queue_epoch");
        var orphan = journal.ObservationPath(finalQueue, 1); Directory.CreateDirectory(Path.GetDirectoryName(orphan)!); File.WriteAllBytes(orphan, bytes);
        Need(observer.CaptureSnapshot().State == "unavailable", "orphan_unavailable");
        Reject(() => journal.ValidateHead(journal.ReadProducer()), "orphan_not_empty");
        var failedStartup = journal.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
            new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
        var failedEpoch = J.S(failedStartup, "producer_epoch"); journal.Heartbeat(failedEpoch, "gap");
        journal.Heartbeat(failedEpoch); journal.Heartbeat(failedEpoch);
        Need(J.S(journal.ReadProducer(), "state") == "gap" && observer.CaptureSnapshot().Reason == "observation_gap", "startup_explicit_failure_stays_gap");
        Reject(() => journal.Append(failedEpoch, new[] { "Assets/b.mat" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()), "startup_failure_cannot_append");
        var runtimeProducer = journal.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
            new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
        var runtimeEpoch = J.S(runtimeProducer, "producer_epoch");
        journal.Heartbeat(runtimeEpoch); journal.Heartbeat(runtimeEpoch); AgeJournal();
        Reject(() => journal.Append(runtimeEpoch, new[] { "Assets/late.mat" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()), "late_runtime_callback_rejected");
        journal.Heartbeat(runtimeEpoch); journal.Heartbeat(runtimeEpoch);
        Need(J.S(journal.ReadProducer(), "state") == "gap" && J.N(journal.ReadProducer(), "head_sequence") == 0,
            "late_runtime_callback_cannot_clear_gap_or_commit");
        var report = Path.Combine(root, "result.json");
        File.WriteAllText(report, JsonSerializer.Serialize(new { status = "PASS", cases, evidence_class = "generated_observation_core" }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("TASK189_OBSERVATION_PASS " + cases.Count + " " + report);
        return 0;
    }
}
#endif
