#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;
using J = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal;
using R = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationRecovery;
using U = RiceWithoutIce.UnityResDB.Editor.UnityResDBJson;
using C = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationCapture;
using E = RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.ProjectService;

// Shared production protocol and real observation store, with generated files and injected clocks.
internal static class Task189ObservationRecoveryControls
{
    private sealed class Fixture
    {
        internal readonly string Project, Session = Guid.NewGuid().ToString("D"), Launch = Guid.NewGuid().ToString("D");
        internal readonly ProjectServicePaths Paths;
        internal readonly J Journal;
        internal readonly R Recovery;
        internal readonly FormalBaseObservationStore Observer;
        internal readonly long Pid, StartTicks, StartMs;
        internal readonly string OldEpoch, OldQueue;
        internal DateTimeOffset Utc = DateTimeOffset.UtcNow;
        internal long Clock = 1000;
        internal int Commits;
        internal Fixture(string root, string name, bool gap = true)
        {
            Project = Path.Combine(root, name, "project");
            foreach (var folder in new[] { "Assets/Observed", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(Project, folder));
            Paths = new(Project, "recovery-fixture");
            Journal = new(Paths.GeneratedRoot, Guid.NewGuid().ToString("D"), new string('a', 64), new string('b', 64));
            using var process = Process.GetCurrentProcess(); Pid = process.Id; StartTicks = process.StartTime.ToUniversalTime().Ticks;
            StartMs = new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds();
            var producer = Journal.StartProducer(Session, Pid, StartMs); OldEpoch = J.S(producer, "producer_epoch"); OldQueue = J.S(producer, "queue_epoch");
            Observer = new(Paths, Journal.ProjectId, Journal.InstanceId, Journal.ConfigHash);
            Journal.Heartbeat(OldEpoch); Observer.CaptureSnapshot(); Journal.Heartbeat(OldEpoch); Observer.CaptureSnapshot();
            Journal.Append(OldEpoch, new[] { "Assets/Observed/original.mat" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
            if (gap) { Journal.Heartbeat(OldEpoch, "gap"); Observer.CaptureSnapshot(); }
            Recovery = NewRecovery();
            Journal.Save(OwnerPath, new Dictionary<string, object> {
                ["schema"] = "project-service-owner-v1", ["projectId"] = Journal.ProjectId, ["instanceId"] = Journal.InstanceId,
                ["processId"] = Pid, ["processStartUtcTicks"] = StartTicks, ["launchId"] = Launch, ["leaseState"] = "active"
            }, false);
        }
        internal string OwnerPath => Path.Combine(Paths.GeneratedRoot, "service", "external-v1", "service-owner.json");
        internal R NewRecovery() => new(Journal, () => Utc, () => Clock, 1000);
        internal string Enqueue() => Recovery.Enqueue(OldEpoch);
        internal bool Service(bool idle = true) => Recovery.ServiceStep(Launch, Pid, StartTicks, idle, Online);
        internal bool Online(string epoch, string queue)
        {
            var state = Observer.CaptureSnapshot();
            return state.Online && state.Reason == "baseline_required" && state.ProducerEpoch == epoch && state.QueueEpoch == queue;
        }
        internal IDictionary<string, object> Commit(IDictionary<string, object> old)
        {
            Commits++;
            if (J.S(old, "producer_epoch") != OldEpoch) throw new InvalidDataException("unexpected_old_producer");
            return Journal.StartProducer(Session, Pid, StartMs);
        }
        internal bool Editor(Func<IDictionary<string, object>, IDictionary<string, object>>? commit = null)
            => Recovery.EditorStep(Session, Pid, StartMs, commit ?? Commit);
        internal IDictionary<string, object> Result() => Recovery.ObserveResult() ?? throw new InvalidDataException("recovery_result_missing");
        internal IDictionary<string, object> Load(string path) => U.RequireObject(U.Parse(Journal.ReadBytes(path)), "fixture");
        internal void Mutate(string path, Action<IDictionary<string, object>> mutate)
        { var value = Load(path); mutate(value); Journal.Save(path, value, true); }
        internal string Epoch => J.S(Journal.ReadProducer(), "producer_epoch");
        internal void EstablishNewOnline()
        {
            Observer.CaptureSnapshot(); Journal.Heartbeat(Epoch); Observer.CaptureSnapshot();
            Journal.Heartbeat(Epoch); Observer.CaptureSnapshot();
        }
        internal void Expire(bool wall = true, bool monotonic = true)
        { if (wall) Utc += TimeSpan.FromMilliseconds(R.BudgetMilliseconds); if (monotonic) Clock += R.BudgetMilliseconds; }
    }

    internal static int RunReserved(ProjectServicePaths paths)
    {
        var root = paths.CreateCaseRoot("task363-recovery"); var count = 0;
        void Need(bool value) { if (!value) throw new InvalidDataException("reserved_recovery_oracle"); count++; }
        void Reject(Action action) { try { action(); } catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { count++; return; } throw new InvalidDataException("reserved_recovery_expected_refusal"); }
        var f = new Fixture(root, "terminal"); var id = Guid.NewGuid().ToString("D");
        var request = f.Recovery.PrepareReservedRequest(id, f.OldEpoch);
        Reject(() => f.Recovery.ObserveReserved(request));
        Need(f.Recovery.SubmitReserved(request));
        Need(!f.NewRecovery().SubmitReserved(request));
        Need(f.Recovery.ObserveReserved(request) == null);
        f.Service(idle: false);
        Need(J.S(f.Recovery.ObserveReserved(request)!, "outcome") == "rejected");
        File.Delete(f.Recovery.AckPath);
        Need(J.S(f.NewRecovery().ObserveReserved(request)!, "command_id") == id);
        Need(!f.NewRecovery().SubmitReserved(request) && !File.Exists(f.Recovery.RequestPath));
        var drift = new Dictionary<string, object>(request); drift["deadline_unix_ms"] = J.N(request, "deadline_unix_ms") + 1;
        Reject(() => f.Recovery.SubmitReserved(drift));
        var crash = new Fixture(root, "crash"); var r = crash.Recovery.PrepareReservedRequest(Guid.NewGuid().ToString("D"), crash.OldEpoch);
        Reject(() => crash.Recovery.SubmitReserved(r, () => throw new IOException("injected_before_slot")));
        Need(!File.Exists(crash.Recovery.RequestPath));
        Need(!crash.NewRecovery().SubmitReserved(r) && !File.Exists(crash.Recovery.RequestPath));
        Need(crash.NewRecovery().ObserveReserved(r) == null);
        Console.WriteLine("Reserved recovery controls: " + count);
        return 0;
    }

    internal static int Run(ProjectServicePaths paths) => RunAsync(paths).GetAwaiter().GetResult();
    private static async Task<int> RunAsync(ProjectServicePaths paths)
    {
        var root = paths.CreateCaseRoot("task189-observation-recovery"); var cases = new List<string>();
        void Need(bool value, string name)
        { if (!value) throw new InvalidDataException("observation_recovery_" + name); if (cases.Contains(name)) throw new InvalidDataException("duplicate_case:" + name); cases.Add(name); }
        void Reject(Action action, string name)
        {
            try { action(); }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
            { Need(true, name); return; }
            throw new InvalidDataException("observation_recovery_unexpected_accept:" + name);
        }
        static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        static Dictionary<string, string> Preserve(Fixture f) => Directory.GetFiles(f.Journal.EpochPath(f.OldQueue, ""), "*", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(f.Paths.GeneratedRoot, "service", "external-v1"), "formal-observation-gap-*.json"))
            .ToDictionary(path => path, Hash, StringComparer.Ordinal);
        void Outcome(Fixture f, string outcome, string reason, string name)
        { var result = f.Result(); Need(J.S(result, "outcome") == outcome && J.S(result, "reason") == reason, name); }

        var success = new Fixture(root, "normal"); var preserved = Preserve(success);
        var oldProducer = File.ReadAllBytes(Path.Combine(success.Journal.Root, "producer.json"));
        var id = success.Enqueue(); var request = File.ReadAllBytes(success.Recovery.RequestPath);
        Need(success.StartTicks > 9007199254740991L, "real_process_ticks_exceed_json_safe_integer_range");
        Need(File.ReadAllBytes(success.Recovery.Job(id, "request.json")).SequenceEqual(request), "request_history_exact");
        Reject(() => success.Enqueue(), "duplicate_pending_request_rejected");
        Need(success.Service() && !File.Exists(success.Recovery.RequestPath) && File.Exists(success.Recovery.ClaimPath), "service_claims_and_blocks_scheduling");
        Need(success.Commits == 0 && success.Epoch == success.OldEpoch, "service_grant_does_not_mutate_editor");
        Need(success.Editor() && success.Commits == 1, "editor_commit_once");
        var newProducer = success.Journal.ReadProducer(); var newEpoch = success.Epoch; var newQueue = J.S(newProducer, "queue_epoch");
        Need(newEpoch != success.OldEpoch && newQueue != success.OldQueue && J.S(newProducer, "state") == "starting" && J.N(newProducer, "head_sequence") == 0, "new_epoch_starting_zero");
        Need(File.ReadAllBytes(success.Recovery.Job(id, "old-producer.json")).SequenceEqual(oldProducer), "old_producer_exactly_archived");
        Need(!success.Editor() && success.Commits == 1 && success.Epoch == newEpoch, "repeated_editor_poll_no_commit");
        Need(success.Observer.CaptureSnapshot().Reason == "producer_unavailable", "starting_not_online");
        success.Journal.Append(newEpoch, new[] { "Assets/Observed/during-startup.mat" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
        Need(J.N(success.Journal.ReadProducer(), "head_sequence") == 1, "starting_callback_persisted");
        Need(success.Service() && !File.Exists(success.Recovery.AckPath), "starting_blocks_until_online");
        success.EstablishNewOnline();
        Need(success.Service(), "online_completion_still_blocks_same_scheduling_pass");
        Outcome(success, "baseline_required", "observation_reestablished_full_required", "success_explicitly_requires_full");
        Need(!File.Exists(success.Journal.EpochPath(newQueue, "applied.json")), "recovery_does_not_copy_applied");
        Need(!success.Service() && !File.Exists(success.Recovery.ClaimPath), "terminal_releases_next_scheduling_pass");
        Need(preserved.All(pair => Hash(pair.Key) == pair.Value), "old_epoch_and_diagnostics_preserved");
        var terminalHash = Hash(success.Recovery.Job(id, "result.json"));
        File.WriteAllBytes(success.Recovery.RequestPath, request);
        Need(success.Service() && success.Epoch == newEpoch && success.Commits == 1, "replayed_request_no_second_epoch");
        Need(Hash(success.Recovery.Job(id, "result.json")) == terminalHash, "replay_preserves_original_terminal");

        var history = new Fixture(root, "historical-ack"); history.Enqueue(); history.Service(false);
        var priorAck = File.ReadAllBytes(history.Recovery.AckPath); var priorEpoch = history.Epoch;
        var currentJournal = new J(history.Paths.GeneratedRoot, history.Journal.ProjectId, history.Journal.InstanceId, new string('c', 64));
        var currentProducer = currentJournal.StartProducer(history.Session, history.Pid, history.StartMs);
        var currentEpoch = J.S(currentProducer, "producer_epoch"); currentJournal.Heartbeat(currentEpoch); currentJournal.Heartbeat(currentEpoch);
        var currentRecovery = new R(currentJournal);
        var currentProducerBytes = File.ReadAllBytes(Path.Combine(currentJournal.Root, "producer.json"));
        Need(J.S(currentRecovery.ObserveResult(), "config_hash") == history.Journal.ConfigHash && File.ReadAllBytes(currentRecovery.AckPath).SequenceEqual(priorAck), "historical_config_ack_readonly_display");
        Need(File.ReadAllBytes(Path.Combine(currentJournal.Root, "producer.json")).SequenceEqual(currentProducerBytes) && !File.Exists(currentRecovery.RequestPath), "historical_ack_display_no_producer_or_control_mutation");
        Reject(() => currentRecovery.Enqueue(priorEpoch), "historical_ack_does_not_authorize_old_epoch");
        foreach (var mutation in new[] { "noncanonical", "project", "instance", "unknown", "outcome", "newpair" })
        {
            File.WriteAllBytes(currentRecovery.AckPath, priorAck);
            if (mutation == "noncanonical") File.AppendAllText(currentRecovery.AckPath, "\n");
            else history.Mutate(currentRecovery.AckPath, value => {
                if (mutation == "project") value["project_id"] = Guid.NewGuid().ToString("D");
                else if (mutation == "instance") value["instance_id"] = new string('d', 64);
                else if (mutation == "unknown") value["unknown"] = true;
                else if (mutation == "outcome") value["outcome"] = "fresh";
                else value["new_producer_epoch"] = Guid.NewGuid().ToString("D");
            });
            Reject(() => currentRecovery.ObserveResult(), "historical_ack_rejects_" + mutation);
        }
        File.WriteAllBytes(currentRecovery.AckPath, priorAck);
        var historyNext = currentRecovery.Enqueue(currentEpoch);
        Need(currentRecovery.ServiceStep(history.Launch, history.Pid, history.StartTicks, false, (_, _) => false), "new_binding_busy_terminal_blocks_pass");
        Need(File.ReadAllBytes(currentRecovery.Job(historyNext, "previous-ack.json")).SequenceEqual(priorAck), "new_terminal_archives_previous_config_ack_exactly");
        Need(J.S(currentRecovery.ObserveResult(), "config_hash") == currentJournal.ConfigHash && J.S(currentRecovery.ObserveResult(), "command_id") == historyNext, "new_terminal_ack_uses_current_binding");

        var queued = new Fixture(root, "queued-after-grant"); queued.Enqueue(); queued.Service();
        var queuedPath = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(queued.Recovery.RequestPath))!, "requests", "index.request.json");
        File.WriteAllText(queuedPath, "generated queued index\n"); var queuedBytes = File.ReadAllBytes(queuedPath);
        Need(queued.Service() && queued.Epoch == queued.OldEpoch && File.ReadAllBytes(queuedPath).SequenceEqual(queuedBytes), "index_queued_after_grant_waits_unchanged");
        queued.Editor(); queued.EstablishNewOnline();
        Need(queued.Service() && File.ReadAllBytes(queuedPath).SequenceEqual(queuedBytes), "index_still_waits_during_recovery_completion_pass");
        Need(!queued.Service() && File.ReadAllBytes(queuedPath).SequenceEqual(queuedBytes), "index_released_only_next_scheduling_pass");

        var locked = new Fixture(root, "held-coordinator-lock"); var lockedId = locked.Enqueue(); locked.Service();
        var lockPath = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(locked.Recovery.RequestPath))!, "observation-recovery.lock");
        using (var held = new FileStream(lockPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var elapsed = Stopwatch.StartNew();
            Need(locked.Service() && elapsed.ElapsedMilliseconds >= 250, "held_lock_blocks_service_without_fatal");
            Need(!locked.Editor() && locked.Commits == 0 && !File.Exists(locked.Recovery.Job(lockedId, "editor-attempt.json")), "held_lock_editor_skips_without_attempt_or_commit");
            Need(!locked.NewRecovery().RevokePriorGrant(), "held_lock_startup_revoke_defers_without_fatal");
        }
        Need(locked.Editor() && locked.Commits == 1, "released_lock_allows_single_editor_commit");
        locked.EstablishNewOnline(); locked.Service();
        Outcome(locked, "baseline_required", "observation_reestablished_full_required", "released_lock_recovery_completes");
        var invalidLock = new Fixture(root, "invalid-lock-path"); invalidLock.Enqueue();
        var invalidLockPath = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(invalidLock.Recovery.RequestPath))!, "observation-recovery.lock");
        File.Delete(invalidLockPath); Directory.CreateDirectory(invalidLockPath);
        Reject(() => invalidLock.Service(), "invalid_lock_path_remains_fatal");

        var stale = new Fixture(root, "stale");
        Reject(() => stale.Recovery.Enqueue(Guid.NewGuid().ToString("D")), "enqueue_stale_epoch_rejected");
        Need(!File.Exists(stale.Recovery.RequestPath), "stale_enqueue_no_request");
        var changed = new Fixture(root, "changed"); changed.Enqueue(); changed.Journal.StartProducer(changed.Session, changed.Pid, changed.StartMs);
        Need(changed.Service(), "changed_producer_stops_request_pass"); Outcome(changed, "rejected", "producer_changed", "changed_epoch_rejected");
        var busy = new Fixture(root, "busy"); var busyId = busy.Enqueue(); Need(busy.Service(false), "active_worker_blocks_recovery");
        Outcome(busy, "rejected", "service_busy", "busy_terminal_rejected");
        Need(!File.Exists(busy.Recovery.Job(busyId, "grant.json")) && busy.Epoch == busy.OldEpoch, "busy_no_grant_or_rotation");
        foreach (var slot in new[] { "requests", "claims" })
        {
            var pending = new Fixture(root, "pending-" + slot); var pendingId = pending.Enqueue();
            var path = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(pending.Recovery.RequestPath))!, slot, "index." + (slot == "requests" ? "request" : "claim") + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.WriteAllText(path, "generated competing control\n");
            Need(pending.Service(), "competing_" + slot + "_blocks_pass"); Outcome(pending, "rejected", "service_busy", "competing_" + slot + "_rejected");
            Need(!File.Exists(pending.Recovery.Job(pendingId, "grant.json")) && pending.Commits == 0, "competing_" + slot + "_no_grant");
        }

        foreach (var mutation in new[] { "unknown", "schema", "config", "deadline", "duplicate", "noncanonical" })
        {
            var malformed = new Fixture(root, "malformed-" + mutation); var malformedId = malformed.Enqueue(); var path = malformed.Recovery.RequestPath;
            if (mutation == "duplicate")
            {
                var raw = File.ReadAllText(path); File.WriteAllText(path, raw.Insert(1, "\"command_id\":\"" + malformedId + "\","));
            }
            else if (mutation == "noncanonical") File.AppendAllText(path, "\n");
            else malformed.Mutate(path, value => {
                if (mutation == "unknown") value["unknown"] = true;
                else if (mutation == "schema") value["schema"] = "resdb-formal-observation-recovery-request-v999";
                else if (mutation == "config") value["config_hash"] = new string('c', 64);
                else value["deadline_unix_ms"] = J.N(value, "created_unix_ms") + 1;
            });
            Reject(() => malformed.Service(), "strict_request_" + mutation + "_rejected");
            Need(!File.Exists(malformed.Recovery.Job(malformedId, "grant.json")) && malformed.Commits == 0, "strict_request_" + mutation + "_no_grant");
        }
        var drift = new Fixture(root, "request-history-drift"); var driftId = drift.Enqueue();
        drift.Mutate(drift.Recovery.Job(driftId, "request.json"), value => value["created_unix_ms"] = J.N(value, "created_unix_ms") + 1);
        Reject(() => drift.Service(), "request_history_drift_rejected");

        var expired = new Fixture(root, "expired-request"); var expiredId = expired.Enqueue(); expired.Expire();
        Need(expired.Service(), "expired_request_blocks_pass"); Outcome(expired, "rejected", "request_expired", "expired_request_rejected");
        Need(!File.Exists(expired.Recovery.Job(expiredId, "grant.json")), "expired_request_no_grant");
        var backwards = new Fixture(root, "backwards-wall-clock"); backwards.Enqueue(); backwards.Utc -= TimeSpan.FromMilliseconds(1); backwards.Service();
        Outcome(backwards, "rejected", "request_expired", "backwards_clock_does_not_extend_request");
        foreach (var wall in new[] { true, false })
        {
            var timeout = new Fixture(root, "timeout-" + wall); timeout.Enqueue(); timeout.Service(); timeout.Expire(wall, !wall);
            Need(timeout.Service(), "timeout_blocks_final_pass_" + wall); Outcome(timeout, "failed", "recovery_timeout", "timeout_terminal_" + wall);
            Need(!timeout.Editor() && timeout.Commits == 0 && timeout.Epoch == timeout.OldEpoch, "timeout_cannot_late_commit_" + wall);
        }
        var wrongSession = new Fixture(root, "wrong-editor-session"); wrongSession.Enqueue(); wrongSession.Service();
        Need(!wrongSession.Recovery.EditorStep(Guid.NewGuid().ToString("D"), wrongSession.Pid, wrongSession.StartMs, wrongSession.Commit) && wrongSession.Commits == 0, "wrong_editor_session_rejected");
        var wrongOwner = new Fixture(root, "wrong-service-owner"); wrongOwner.Enqueue(); wrongOwner.Service();
        wrongOwner.Mutate(wrongOwner.OwnerPath, value => value["launchId"] = Guid.NewGuid().ToString("D"));
        Need(!wrongOwner.Editor() && wrongOwner.Commits == 0, "changed_service_owner_rejects_editor_commit");
        var wrongStart = new Fixture(root, "wrong-service-start"); wrongStart.Enqueue(); wrongStart.Service();
        wrongStart.Mutate(wrongStart.OwnerPath, value => value["processStartUtcTicks"] = wrongStart.StartTicks + 10000);
        Need(!wrongStart.Editor() && wrongStart.Commits == 0, "wrong_service_process_start_rejected");
        var grantDrift = new Fixture(root, "grant-drift"); var grantId = grantDrift.Enqueue(); grantDrift.Service();
        grantDrift.Mutate(grantDrift.Recovery.Job(grantId, "grant.json"), value => value["request_sha256"] = new string('e', 64));
        Reject(() => grantDrift.Editor(), "grant_hash_drift_rejected"); Need(grantDrift.Commits == 0, "grant_hash_drift_no_commit");

        var restarted = new Fixture(root, "service-restart"); restarted.Enqueue(); restarted.Service();
        restarted.NewRecovery().RevokePriorGrant(); Outcome(restarted, "failed", "service_restarted", "restart_revokes_old_grant");
        Need(!restarted.Editor() && restarted.Commits == 0 && !restarted.Recovery.ServiceStep(Guid.NewGuid().ToString("D"), restarted.Pid, restarted.StartTicks, true, restarted.Online), "restart_prevents_late_editor_and_releases_barrier");
        var lostState = new Fixture(root, "service-instance-lost"); lostState.Enqueue(); lostState.Service();
        Need(lostState.NewRecovery().ServiceStep(lostState.Launch, lostState.Pid, lostState.StartTicks, true, lostState.Online), "lost_runtime_state_blocks_pass");
        Outcome(lostState, "failed", "service_restarted", "new_service_object_does_not_regrant");

        var partial = new Fixture(root, "partial-editor-write"); var partialId = partial.Enqueue(); partial.Service();
        Reject(() => partial.Editor(old => { partial.Commit(old); throw new IOException("generated failure after new producer save"); }), "partial_commit_failure_retained");
        var partialEpoch = partial.Epoch;
        Need(File.Exists(partial.Recovery.Job(partialId, "editor-attempt.json")) && !File.Exists(partial.Recovery.Job(partialId, "editor-result.json")), "attempt_persisted_before_partial_commit");
        Need(!partial.Editor() && partial.Commits == 1 && partial.Epoch == partialEpoch, "partial_commit_never_retried");
        partial.Service(); Outcome(partial, "failed", "editor_commit_incomplete", "partial_commit_finishes_failed");
        Need(partial.Observer.CaptureSnapshot().State == "unavailable", "partial_commit_cannot_recover_freshness");
        var beforeWrite = new Fixture(root, "attempt-write-failure"); var beforeWriteId = beforeWrite.Enqueue(); beforeWrite.Service();
        Directory.CreateDirectory(beforeWrite.Recovery.Job(beforeWriteId, "editor-attempt.json"));
        Reject(() => beforeWrite.Editor(), "attempt_write_failure_rejected_before_commit");
        Need(beforeWrite.Commits == 0 && beforeWrite.Epoch == beforeWrite.OldEpoch, "attempt_write_failure_preserves_producer");
        beforeWrite.Expire(); beforeWrite.Service(); Outcome(beforeWrite, "failed", "recovery_timeout", "attempt_write_failure_expires_without_commit");

        var reGap = new Fixture(root, "regap-after-switch"); reGap.Enqueue(); reGap.Service(); reGap.Editor();
        reGap.Journal.Heartbeat(reGap.Epoch, "gap"); reGap.Service(); Outcome(reGap, "failed", "new_producer_unavailable", "new_epoch_gap_fails_recovery");
        Need(reGap.Observer.CaptureSnapshot().Reason == "observation_gap", "new_epoch_gap_remains_unavailable");

        VerifyCaptureWrapper(root, cases);

        var actualWorkers = await VerifyPublishedBaselineAsync(root, paths.ProjectRoot, cases).ConfigureAwait(false);
        var report = new {
            schema = "task189-observation-recovery-controls-v1", status = "PASS", run_id = Path.GetFileName(paths.RunRoot),
            source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            passed = cases.Count, cases, actual_workers = actualWorkers, target_accesses = 0, live_tools = 0,
            unity_launches = 0, evidence_class = "GENERATED_RECOVERY_AND_ORDINARY_WORKERS_NOT_UNITY_RUNTIME"
        };
        File.WriteAllText(Path.Combine(root, "result.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("TASK189_OBSERVATION_RECOVERY_PASS " + cases.Count + " workers=" + actualWorkers);
        return 0;
    }

    private static void VerifyCaptureWrapper(string root, List<string> cases)
    {
        void Need(bool value, string name)
        { if (!value) throw new InvalidDataException("capture_recovery_" + name); if (cases.Contains(name)) throw new InvalidDataException("duplicate_case:" + name); cases.Add(name); }
        foreach (var partial in new[] { false, true })
        {
            var project = Path.Combine(root, partial ? "capture-partial" : "capture-success");
            foreach (var folder in new[] { "Assets/Generated", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(project, folder));
            var paths = new E.UnityResDBExternalControlPaths(project);
            var config = E.UnityResDBExternalProjectConfiguration.CreateFormal(Guid.NewGuid().ToString("D"), new string('c', 64), new string('d', 64),
                new[] { "Assets/Generated" }, Array.Empty<string>(), "2022.3.47f1", DateTime.UtcNow, captureEnabled: true);
            var journal = new J(paths.ResDbRoot, config.ProjectId, config.InstanceId, config.ConfigurationHash);
            C.Tick(paths, config); C.Tick(paths, config);
            var old = journal.ReadProducer(); var oldEpoch = J.S(old, "producer_epoch"); var oldQueue = J.S(old, "queue_epoch");
            try { C.Record(paths, config, null!, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()); }
            catch (InvalidDataException) { }
            Need(J.S(journal.ReadProducer(), "state") == "gap", "capture_wrapper_initial_gap_" + partial);
            var oldHead = HashBytes(journal.ReadBytes(journal.EpochPath(oldQueue, "head.json")));
            var recovery = new R(journal); var command = C.RequestRecovery(paths, config, oldEpoch);
            using var process = Process.GetCurrentProcess(); var launch = Guid.NewGuid().ToString("D"); var ticks = process.StartTime.ToUniversalTime().Ticks;
            journal.Save(Path.Combine(paths.ResDbRoot, "service", "external-v1", "service-owner.json"), new Dictionary<string, object> {
                ["schema"] = "project-service-owner-v1", ["projectId"] = config.ProjectId, ["instanceId"] = config.InstanceId,
                ["processId"] = process.Id, ["processStartUtcTicks"] = ticks, ["launchId"] = launch, ["leaseState"] = "active"
            }, false);
            var observer = new FormalBaseObservationStore(new ProjectServicePaths(project, "capture-fixture"), config.ProjectId, config.InstanceId, config.ConfigurationHash);
            bool Online(string epoch, string queue) { var state = observer.CaptureSnapshot(); return state.Online && state.Reason == "baseline_required" && state.ProducerEpoch == epoch && state.QueueEpoch == queue; }
            Need(recovery.ServiceStep(launch, process.Id, ticks, true, Online), "capture_wrapper_service_grant_" + partial);
            if (partial) Directory.CreateDirectory(recovery.Job(command, "editor-result.json"));
            Exception? error = null; try { C.PollRecovery(paths, config); } catch (Exception e) { error = e; }
            var next = journal.ReadProducer(); var epoch = J.S(next, "producer_epoch");
            Need(epoch != oldEpoch && J.S(next, "queue_epoch") != oldQueue, "capture_wrapper_rotates_epoch_once_" + partial);
            if (partial)
            {
                Need(error is IOException or UnauthorizedAccessException && J.S(next, "state") == "gap", "capture_partial_write_latches_new_entry_failed");
                C.Tick(paths, config); C.PollRecovery(paths, config); C.Tick(paths, config);
                Need(J.S(journal.ReadProducer(), "producer_epoch") == epoch && J.S(journal.ReadProducer(), "state") == "gap", "capture_partial_no_implicit_rotation_on_following_ticks");
                recovery.ServiceStep(launch, process.Id, ticks, true, Online);
                Need(J.S(recovery.ObserveResult(), "reason") == "editor_commit_incomplete", "capture_partial_service_terminal_failure");
            }
            else
            {
                Need(error == null && J.S(next, "state") == "starting" && J.N(next, "head_sequence") == 0, "capture_wrapper_starts_zero_without_freshness");
                observer.CaptureSnapshot(); C.Tick(paths, config); observer.CaptureSnapshot(); C.Tick(paths, config); observer.CaptureSnapshot();
                recovery.ServiceStep(launch, process.Id, ticks, true, Online);
                Need(J.S(recovery.ObserveResult(), "outcome") == "baseline_required" && observer.CaptureSnapshot().Reason == "baseline_required", "capture_wrapper_actual_online_requires_full");
                C.PollRecovery(paths, config); C.Tick(paths, config);
                Need(J.S(journal.ReadProducer(), "producer_epoch") == epoch, "capture_wrapper_repeated_poll_reuses_new_entry");
            }
            Need(HashBytes(journal.ReadBytes(journal.EpochPath(oldQueue, "head.json"))) == oldHead, "capture_wrapper_preserves_old_head_" + partial);
        }
        static string HashBytes(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    }

    private static async Task<int> VerifyPublishedBaselineAsync(string root, string syntheticProjectRoot, List<string> cases)
    {
        void Need(bool value, string label) { if (!value) throw new InvalidDataException("recovery_actual_" + label); if (cases.Contains(label)) throw new InvalidDataException("duplicate_case:" + label); cases.Add(label); }
        // CreateProcess requires a short, ordinary working-directory path on Windows.
        // The complete generated project is copied into the bounded exported case tree below.
        var f = new Fixture(Path.Combine(syntheticProjectRoot, "j-worker"), "ordinary"); const string scope = "Assets/Observed";
        const string guid = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        var source = Path.Combine(f.Project, scope, "sample.mat");
        File.WriteAllText(source, "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n  m_Name: Generated\n  m_Shader: {fileID: 4800000, guid: " + new string('b', 32) + ", type: 3}\n", new UTF8Encoding(false));
        File.WriteAllText(source + ".meta", "fileFormatVersion: 2\nguid: " + guid + "\n", new UTF8Encoding(false));
        // The setup's old callback is evidence only; new epoch Full enumerates the actual generated scope.
        f.Enqueue(); f.Service(); f.Editor(); f.EstablishNewOnline(); f.Service();
        Need(J.S(f.Result(), "outcome") == "baseline_required" && f.Observer.CaptureSnapshot().Reason == "baseline_required", "actual_recovery_online_not_fresh_without_full");
        var epoch = f.Epoch;
        using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(240));
        using var beating = CancellationTokenSource.CreateLinkedTokenSource(budget.Token);
        var heartbeat = Task.Run(async () => {
            try { while (true) { f.Journal.Heartbeat(epoch); await Task.Delay(200, beating.Token).ConfigureAwait(false); } }
            catch (OperationCanceledException) when (beating.IsCancellationRequested) { }
        });
        var workerDll = Environment.GetEnvironmentVariable("RESDB_TASK189_PRODUCTION_DLL") ?? throw new InvalidDataException("recovery_ordinary_worker_missing");
        var publication = new IndexWorkerPaths(f.Paths, "probe").PublicationRoot; var count = 0;
        string? Current()
        {
            var active = Path.Combine(publication, "active-generation.json");
            if (!File.Exists(active)) return null;
            using var document = JsonDocument.Parse(File.ReadAllBytes(active)); return document.RootElement.GetProperty("generation").GetString();
        }
        void Append() => f.Journal.Append(epoch, new[] { scope + "/sample.mat" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
        async Task<IndexWorkerResult> Build(bool tail = false, bool gap = false)
        {
            var job = "recovery-full-" + (++count).ToString("D2"); if (count > 3) throw new InvalidDataException("recovery_worker_bound");
            f.Observer.EstablishFence(job, Current()); if (tail) Append(); if (gap) f.Journal.Heartbeat(epoch, "gap");
            var roots = ProductionSourceRootResolver.Resolve(f.Project, new[] { scope });
            var plan = new ManifestReconcilePlan(ManifestReconcileMode.Full, new[] { ManifestReconcileReason.ManualFull }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
            var manifest = ReconcileManifestStore.Publish(f.Paths, Path.Combine(f.Paths.ManifestJobsRoot, job), new(f.Journal.ConfigHash, roots.Select(r => r.Scope).ToArray()),
                ProductionManifestScanner.Enumerate(roots, new ProductionExcludeMatcher(Array.Empty<string>()), budget.Token, continueOnInvalidMeta: true), new(new ExternalSortOptions(16, 4, 262144)));
            var receipt = new IndexWorkerManifestReceipt(IndexWorkerManifestReceipt.ExpectedSchema, ManifestInvariant.ComputeScopeHash(manifest.Descriptor.Scope), ManifestReconcilePlanner.ComputePlanHash(plan),
                IndexWorkerProtocol.ComputeSha256(manifest.DescriptorPath), manifest.Descriptor.RecordCount, manifest.Descriptor.IndexedRecordCount, true, null);
            var limits = new IndexWorkerLimits(1, 16, 4, 1, 65536, 16, 65536, 67108864, 33554432, 1073741824, 0, 0, 30000, 1073741824, 1073741824, 1073741824, 60000, 60000, 0, 50, 5000, 0);
            var request = new IndexWorkerRequest(IndexWorkerRequest.FormalSchema, job, Guid.NewGuid().ToString("D"), manifest.DescriptorPath, plan, receipt, roots.Select(r => r.Binding).ToArray(),
                IndexWorkerPreviewProfileComposer.Compose(IndexWorkerParallelSettingsDocument.CreateDefault(f.Journal.ProjectId)), ProductionExecutionProfileSnapshot.CreatePoc(limits), true)
            { WorkerLaunchId = IndexWorkerProtocol.DeriveValidationLaunchId(job), FormalBase = new(f.Journal.ProjectId, f.Journal.InstanceId, f.Journal.ConfigHash, Guid.NewGuid().ToString("D"),
                new[] { "Material", "Animation" }, new[] { scope }, Array.Empty<string>(), receipt.DescriptorSha256, receipt.ScopeHash) };
            var before = Current(); var result = await new IndexWorkerLauncher(f.Paths, workerDll).ExecuteAsync(request, budget.Token).ConfigureAwait(false);
            var evidence = Path.Combine(root, "ordinary-worker-results"); Directory.CreateDirectory(evidence);
            File.WriteAllText(Path.Combine(evidence, job + ".request.json"), JsonSerializer.Serialize(request));
            File.WriteAllText(Path.Combine(evidence, job + ".result.json"), JsonSerializer.Serialize(result));
            if (gap) Need(!result.Published && Current() == before, "gap_after_fence_prevents_publication");
            else { Need(result.Published && Current() == request.Generation, "ordinary_publication_" + count); f.Observer.ConfirmPublished(job, budget.Token); }
            return result;
        }
        try
        {
            var baseline = await Build().ConfigureAwait(false); var state = f.Observer.CaptureSnapshot();
            Need(state.State == "fresh" && state.Reason == "caught_up" && state.ObservedWatermark == 0 && state.AppliedWatermark == 0 && state.AppliedGeneration == baseline.Generation,
                "new_epoch_full_confirms_zero_baseline");
            await using var dispatcher = new FormalBaseQueryDispatcher(new(f.Journal.ProjectId, f.Journal.InstanceId, f.Journal.ConfigHash), publication, observation: f.Observer);
            var query = new FormalBaseWireRequest(Guid.NewGuid().ToString("D"), new(f.Journal.ProjectId, f.Journal.InstanceId, f.Journal.ConfigHash), "get_base", true, guid, null) { Version = 4 };
            var response = FormalBaseQueryCodec.Decode(await dispatcher.ExecuteAsync(query, budget.Token), new(budget.Token));
            Need(response.Ok && response.Result is FormalBaseWireObserved { Freshness.State: "fresh" }, "recovered_baseline_actual_v4_fresh_query");
            Append(); await Build(tail: true).ConfigureAwait(false); state = f.Observer.CaptureSnapshot();
            Need(state.State == "pending" && state.ObservedWatermark == 2 && state.AppliedWatermark == 1, "recovered_full_preserves_h_after_tail");
            await Build(gap: true).ConfigureAwait(false);
            Need(f.Observer.CaptureSnapshot().Reason == "observation_gap", "gap_during_recovered_build_stays_unavailable");
            f.Journal.Heartbeat(epoch);
            Need(f.Observer.CaptureSnapshot().Reason == "observation_gap", "same_epoch_resume_does_not_clear_gap_after_full");
            using var stored = FormalResourceBaseQuerySession.OpenActive(publication, f.Journal.ProjectId, f.Journal.InstanceId, f.Journal.ConfigHash, budget.Token);
            Need(stored.GetBase(guid, token: budget.Token).Identity.ResourceGuid == guid, "old_published_base_readable_after_new_gap");
            return count;
        }
        finally
        {
            beating.Cancel(); await heartbeat.ConfigureAwait(false);
            var files = Directory.GetFiles(f.Project, "*", SearchOption.AllDirectories);
            if (files.Length > 4096) throw new InvalidDataException("recovery_worker_evidence_file_bound");
            long total = 0;
            foreach (var file in files)
            {
                var size = new FileInfo(file).Length; total = checked(total + size);
                if (size > 33554432 || total > 134217728) throw new InvalidDataException("recovery_worker_evidence_byte_bound");
                var destination = Path.Combine(root, "ordinary-worker-project", Path.GetRelativePath(f.Project, file));
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!); File.Copy(file, destination, false);
            }
        }
    }
}
#endif
