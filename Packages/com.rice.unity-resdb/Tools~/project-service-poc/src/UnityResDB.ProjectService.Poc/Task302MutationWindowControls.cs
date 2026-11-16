#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using RiceWithoutIce.UnityResDB.Editor;
using J = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal;

namespace Rice.UnityResDB.ProjectService;

internal static class Task302MutationWindowControls
{
    internal static int Run(ProjectServicePaths paths)
    {
        var root = paths.CreateCaseRoot("task302-mutation-window");
        var cases = new List<string>();
        const string Target = "Assets/SmokeMaterial.mat";
        var guid = new string('c', 32);
        var empty = Array.Empty<string>();
        void Need(bool value, string name)
        {
            if (!value) throw new InvalidDataException("task302_mutation_window_" + name);
            cases.Add(name);
        }
        void Reject(Action action, string name)
        {
            try { action(); }
            catch (InvalidDataException) { cases.Add(name); return; }
            throw new InvalidDataException("task302_mutation_window_accept_" + name);
        }
        static void Set(object value, string field, object data) => value.GetType()
            .GetField(field, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(value, data);
        void Age(J journal) => Set(journal, "lastProducerActivity", Stopwatch.GetTimestamp() - 6 * Stopwatch.Frequency);
        void AgeStore(FormalBaseObservationStore store) => Set(store, "lastAdvance", Stopwatch.GetTimestamp() - 6 * Stopwatch.Frequency);
        (J Journal, string Epoch, FormalBaseObservationStore Store) Fixture(string name)
        {
            var project = Path.Combine(root, name, "project");
            foreach (var folder in new[] { "Assets", "Packages", "ProjectSettings" })
                Directory.CreateDirectory(Path.Combine(project, folder));
            var fixture = ProjectServicePaths.Production(project);
            var journal = new J(fixture.GeneratedRoot, Guid.NewGuid().ToString("D"), new string('a', 64), new string('b', 64));
            using var process = Process.GetCurrentProcess();
            var producer = journal.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
                new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
            var epoch = J.S(producer, "producer_epoch");
            journal.Heartbeat(epoch); journal.Heartbeat(epoch);
            var store = new FormalBaseObservationStore(fixture, journal.ProjectId, journal.InstanceId, journal.ConfigHash);
            store.CaptureSnapshot(); journal.Heartbeat(epoch);
            Need(store.CaptureSnapshot().Online, name + "_healthy");
            return (journal, epoch, store);
        }
        string Arm(J journal, string epoch, TimeSpan? duration = null) => journal.OpenMutationWindow(
            epoch, J.S(journal.ReadProducer(), "editor_session_id"), guid, Target, "Material", duration ?? TimeSpan.FromSeconds(30));
        IDictionary<string, object> Window(J journal) => journal.ReadMutationWindow(journal.ReadProducer())!;
        long Append(J journal, string epoch, Func<string, string>? resolver = null) => journal.Append(
            epoch, new[] { Target }, empty, empty, empty, resolver ?? (_ => guid));
        void ChangeWindow(J journal, Action<IDictionary<string, object>> change)
        {
            var producer = journal.ReadProducer(); var window = Window(journal); change(window);
            journal.Save(journal.EpochPath(J.S(producer, "queue_epoch"), "mutation-window.json"), window, true);
        }

        var good = Fixture("stale"); Arm(good.Journal, good.Epoch);
        Need(good.Store.CaptureSnapshot().Reason == "mutation_in_progress", "open_window_not_fresh");
        Age(good.Journal); AgeStore(good.Store);
        Need(good.Store.CaptureSnapshot().Reason == "mutation_in_progress", "admitted_window_bridges_agent_delay");
        Need(Append(good.Journal, good.Epoch) == 1, "stale_target_guid_append_once");
        Need(J.S(Window(good.Journal), "state") == "consumed", "consumed_record");
        var completed = good.Store.CaptureSnapshot();
        Need(completed.Online && completed.Reason == "baseline_required", "service_accepts_exact_commit_not_freshness");
        Age(good.Journal);
        Reject(() => Append(good.Journal, good.Epoch), "second_stale_append_rejected");
        good.Journal.Heartbeat(good.Epoch);
        Need(J.S(good.Journal.ReadProducer(), "state") == "gap", "failure_latched_gap");

        var fresh = Fixture("fresh"); Arm(fresh.Journal, fresh.Epoch);
        Need(Append(fresh.Journal, fresh.Epoch) == 1 && J.S(Window(fresh.Journal), "state") == "consumed", "fresh_callback_also_consumes");
        var noWindow = Fixture("no-window"); Age(noWindow.Journal);
        Reject(() => Append(noWindow.Journal, noWindow.Epoch), "ordinary_stale_unchanged");
        var staleArm = Fixture("stale-arm"); Age(staleArm.Journal);
        Reject(() => Arm(staleArm.Journal, staleArm.Epoch), "arm_does_not_restore_stale");
        var bounds = Fixture("bounds");
        Reject(() => Arm(bounds.Journal, bounds.Epoch, TimeSpan.FromSeconds(31)), "duration_over_30_rejected");
        Reject(() => Arm(bounds.Journal, bounds.Epoch, TimeSpan.Zero), "zero_duration_rejected");
        Arm(bounds.Journal, bounds.Epoch);
        Reject(() => Arm(bounds.Journal, bounds.Epoch), "no_implicit_renewal");

        // Equal tick frequencies do not make the old Mono-relative protocol safe.
        var legacyWindow = Fixture("legacy-clock-window"); Arm(legacyWindow.Journal, legacyWindow.Epoch);
        ChangeWindow(legacyWindow.Journal, window => window["schema"] = "resdb-formal-mutation-window-v1");
        Reject(() => Window(legacyWindow.Journal), "legacy_clock_window_rejected");
        var legacyAdmission = Fixture("legacy-clock-admission"); Arm(legacyAdmission.Journal, legacyAdmission.Epoch);
        legacyAdmission.Store.CaptureSnapshot();
        var legacyProducer = legacyAdmission.Journal.ReadProducer();
        var oldAdmission = legacyAdmission.Journal.ReadMutationAdmission(legacyProducer);
        oldAdmission["schema"] = "resdb-formal-mutation-admission-v1";
        legacyAdmission.Journal.Save(legacyAdmission.Journal.MutationAdmissionPath(legacyProducer), oldAdmission, true);
        Reject(() => legacyAdmission.Journal.ReadMutationAdmission(legacyProducer), "legacy_clock_admission_rejected");
        var legacyActionFixture = Fixture("legacy-clock-action"); Arm(legacyActionFixture.Journal, legacyActionFixture.Epoch);
        legacyActionFixture.Store.CaptureSnapshot();
        var actionProducer = legacyActionFixture.Journal.ReadProducer();
        var actionAdmission = legacyActionFixture.Journal.ReadMutationAdmission(actionProducer);
        var legacyActionId = J.S(actionAdmission, "token");
        var legacyAction = legacyActionFixture.Journal.BeginMutationAction(actionProducer, actionAdmission,
            legacyActionId, new string('d', 64), "_Value", UnityResDBMutationClock.Timestamp());
        Need(legacyActionFixture.Journal.ReadMutationAction(actionProducer, legacyActionId) != null, "current_clock_action_readable");
        legacyAction["schema"] = "resdb-formal-mutation-action-v1";
        legacyActionFixture.Journal.Save(legacyActionFixture.Journal.MutationActionPath(actionProducer, legacyActionId), legacyAction, true);
        Reject(() => legacyActionFixture.Journal.ReadMutationAction(actionProducer, legacyActionId), "legacy_clock_action_rejected");

        // The real upgrade retains an entire v1 epoch, including open actions.
        // Rejection alone must not make startup and explicit recovery impossible.
        foreach (var legacy in new[] { legacyWindow, legacyAdmission, legacyActionFixture })
        {
            var previous = legacy.Journal.ReadProducer();
            var windowPath = legacy.Journal.EpochPath(J.S(previous, "queue_epoch"), "mutation-window.json");
            var rawWindow = UnityResDBJson.RequireObject(UnityResDBJson.Parse(File.ReadAllBytes(windowPath)), "legacy fixture");
            rawWindow["schema"] = "resdb-formal-mutation-window-v1";
            legacy.Journal.Save(windowPath, rawWindow, true);
            var epochRoot = Path.GetDirectoryName(windowPath)!;
            var retained = Directory.GetFiles(epochRoot, "*", SearchOption.AllDirectories)
                .ToDictionary(file => file, File.ReadAllBytes);
            using var owner = Process.GetCurrentProcess();
            var next = legacy.Journal.StartProducer(Guid.NewGuid().ToString("D"), owner.Id,
                new DateTimeOffset(owner.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
            Need(J.S(next, "producer_epoch") != legacy.Epoch && J.S(next, "state") == "starting" &&
                legacy.Journal.ReadMutationWindow(next) == null, "legacy_restart_new_empty_epoch");
            Need(retained.All(pair => File.ReadAllBytes(pair.Key).SequenceEqual(pair.Value)), "legacy_epoch_bytes_retained");
            var retirement = legacy.Journal.Read(Path.Combine(epochRoot, "mutation-protocol-retirement.json"),
                "resdb-formal-mutation-retirement-v1", J.MaximumControlBytes, "state", "reason", "window_sha256", "retired_utc");
            Need(J.S(retirement, "state") == "retired" && J.S(retirement, "reason") == "clock_protocol_superseded" &&
                J.S(retirement, "window_sha256") == J.Hash(rawWindow), "legacy_retirement_bound_to_original");
            Reject(() => legacy.Journal.Heartbeat(legacy.Epoch), "legacy_epoch_cannot_advance_new_producer");
        }

        foreach (var kind in new[] { "guid", "resolver", "mixed", "delete", "move", "target", "type" })
        {
            var f = Fixture(kind); Arm(f.Journal, f.Epoch); Age(f.Journal);
            Reject(() =>
            {
                if (kind == "guid") Append(f.Journal, f.Epoch, _ => new string('d', 32));
                else if (kind == "resolver") f.Journal.Append(f.Epoch, new[] { Target }, empty, empty, empty);
                else if (kind == "mixed") f.Journal.Append(f.Epoch, new[] { Target, "Assets/Other.mat" }, empty, empty, empty, _ => guid);
                else if (kind == "delete") f.Journal.Append(f.Epoch, empty, new[] { Target }, empty, empty, _ => guid);
                else if (kind == "move") f.Journal.Append(f.Epoch, empty, empty, new[] { "Assets/New.mat" }, new[] { Target }, _ => guid);
                else if (kind == "target") f.Journal.Append(f.Epoch, new[] { "Assets/Other.mat" }, empty, empty, empty, _ => guid);
                else { ChangeWindow(f.Journal, w => w["resource_type"] = "Animation"); Append(f.Journal, f.Epoch); }
            }, kind + "_rejected");
            if (kind != "type") Need(J.S(Window(f.Journal), "state") == "failed", kind + "_terminal_owned");
        }
        var expiry = Fixture("expiry"); Arm(expiry.Journal, expiry.Epoch, TimeSpan.FromMilliseconds(1));
        Thread.Sleep(10);
        Reject(() => Append(expiry.Journal, expiry.Epoch), "expired_rejected_even_fresh");
        Need(J.S(Window(expiry.Journal), "state") == "expired", "expiry_terminal");
        var monotonic = Fixture("monotonic"); Arm(monotonic.Journal, monotonic.Epoch);
        ChangeWindow(monotonic.Journal, w => {
            w["opened_monotonic"] = Stopwatch.GetTimestamp() - 31 * Stopwatch.Frequency;
            w["expires_monotonic"] = Stopwatch.GetTimestamp() - Stopwatch.Frequency;
        });
        Reject(() => Append(monotonic.Journal, monotonic.Epoch), "utc_future_cannot_override_monotonic_expiry");

        var late = Fixture("late-observer"); Arm(late.Journal, late.Epoch); AgeStore(late.Store);
        Need(late.Store.CaptureSnapshot().Reason == "observation_gap", "late_service_cannot_admit_window");
        Append(late.Journal, late.Epoch);
        Need(late.Store.CaptureSnapshot().Reason == "observation_gap", "latched_service_gap_not_recovered");
        var noAdmission = Fixture("unseen-arm"); Arm(noAdmission.Journal, noAdmission.Epoch); AgeStore(noAdmission.Store);
        Append(noAdmission.Journal, noAdmission.Epoch);
        Need(noAdmission.Store.CaptureSnapshot().Reason == "observation_gap", "unseen_consumed_window_cannot_restore");
        var closed = Fixture("close"); Arm(closed.Journal, closed.Epoch); closed.Journal.Heartbeat(closed.Epoch, "closing");
        Need(J.S(Window(closed.Journal), "state") == "failed", "close_retires_open_window");
        var tickGap = Fixture("tick-gap"); Arm(tickGap.Journal, tickGap.Epoch); Age(tickGap.Journal);
        tickGap.Journal.Heartbeat(tickGap.Epoch);
        Need(J.S(tickGap.Journal.ReadProducer(), "state") == "gap", "normal_late_tick_still_gaps");
        Reject(() => Append(tickGap.Journal, tickGap.Epoch), "window_cannot_restore_gap");

        var unrelated = Fixture("unrelated"); Arm(unrelated.Journal, unrelated.Epoch);
        Need(unrelated.Journal.Append(unrelated.Epoch, new[] { "Assets/Other.mat" }, empty, empty, empty) == 1,
            "ordinary_unrelated_fresh_callback_allowed");
        Age(unrelated.Journal);
        Reject(() => Append(unrelated.Journal, unrelated.Epoch), "unrelated_head_cannot_use_window");
        var crash = Fixture("crash"); Arm(crash.Journal, crash.Epoch);
        var replacement = new J(crash.Journal.Root[..crash.Journal.Root.IndexOf(Path.Combine("control", "formal-base-observation-v1"), StringComparison.Ordinal)],
            crash.Journal.ProjectId, crash.Journal.InstanceId, crash.Journal.ConfigHash);
        Reject(() => Append(replacement, crash.Epoch), "reconstructed_journal_cannot_reuse_token");

        var failure = Fixture("write-failure"); Arm(failure.Journal, failure.Epoch);
        using (var held = new FileStream(Path.Combine(failure.Journal.Root, "producer.json"),
            FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            try { Append(failure.Journal, failure.Epoch); throw new InvalidDataException("write_should_fail"); }
            catch (IOException) { cases.Add("queue_write_failure_rejected"); }
            catch (UnauthorizedAccessException) { cases.Add("queue_write_failure_rejected"); }
        }
        Need(J.N(failure.Journal.ReadProducer(), "head_sequence") == 0 && J.S(Window(failure.Journal), "state") == "failed",
            "failed_commit_no_success_and_no_open_token");

        foreach (var field in new[] { "project_id", "instance_id", "config_hash", "producer_epoch", "queue_epoch", "editor_session_id", "editor_process_id" })
        {
            var f = Fixture("identity-" + field); Arm(f.Journal, f.Epoch);
            ChangeWindow(f.Journal, w => w[field] = field == "editor_process_id" ? (object)1L :
                field == "instance_id" || field == "config_hash" ? new string('d', 64) : Guid.NewGuid().ToString("D"));
            Reject(() => Append(f.Journal, f.Epoch), field + "_mismatch_rejected");
        }

        // Real Capture normalization and ImportCapture resolver plumbing are linked
        // into this executable; no Unity stub or live AssetDatabase is involved.
        foreach (var mismatch in new[] { false, true })
        {
            var project = Path.Combine(root, "capture-meta-" + mismatch, "project");
            foreach (var folder in new[] { "Assets", "Packages", "ProjectSettings" })
                Directory.CreateDirectory(Path.Combine(project, folder));
            var control = new UnityResDBExternalControlPaths(project);
            var config = UnityResDBExternalProjectConfiguration.CreateFormal(
                Guid.NewGuid().ToString("D"), new string('a', 64), new string('b', 64),
                new[] { "Assets" }, empty, "2022.3.62f3", DateTime.UtcNow, true);
            UnityResDBFormalObservationCapture.Tick(control, config);
            UnityResDBFormalObservationCapture.Tick(control, config);
            UnityResDBFormalObservationCapture.OpenMutationWindow(control, config, guid, Target, "Material", TimeSpan.FromSeconds(30));
            var calls = 0;
            long Record() => UnityResDBFormalObservationCapture.Record(control, config,
                new[] { Target + ".meta" }, empty, empty, empty, path => {
                    Need(path == Target, "meta_normalized_before_guid_" + mismatch);
                    calls++; return mismatch ? new string('d', 32) : guid;
                });
            if (mismatch) Reject(() => Record(), "meta_cannot_skip_guid_check");
            else Need(Record() == 1, "normalized_meta_commits_once");
            Need(calls == 1, "resolver_invoked_once_" + mismatch);
            UnityResDBFormalObservationCapture.Suspend(control.ResDbRoot);
        }

        var report = Path.Combine(root, "result.json");
        File.WriteAllText(report, JsonSerializer.Serialize(new {
            status = "PASS", cases, evidence_class = "isolated_producer_and_service_mutation_window",
            maximum_window_seconds = J.MaximumMutationWindowSeconds, no_live_unity = true
        }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("TASK302_MUTATION_WINDOW_PASS " + cases.Count + " " + report);
        return 0;
    }
}
#endif
