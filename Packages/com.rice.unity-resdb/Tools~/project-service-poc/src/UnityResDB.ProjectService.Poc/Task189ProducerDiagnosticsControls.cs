#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using J = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal;
using D = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalProducerDiagnostics;
using C = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationCapture;
using E = RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.ProjectService;

// Actual portable diagnostic/journal sources; generated files and injected time are not Unity evidence.
internal static class Task189ProducerDiagnosticsControls
{
    internal static int Run(ProjectServicePaths paths)
    {
        var root = paths.CreateCaseRoot("task189-producer-diagnostics");
        var checks = new List<string>();
        void Need(bool value, string name) { if (!value) throw new InvalidDataException("producer_diagnostic_" + name); checks.Add(name); }
        (J Journal, IDictionary<string, object> Producer, string Epoch, string File) Fixture(string name)
        {
            var resdb = Path.Combine(root, name, "Library", "ResDB");
            var journal = new J(resdb, Guid.NewGuid().ToString("D"), new string('a', 64), new string('b', 64));
            using var process = Process.GetCurrentProcess();
            var producer = journal.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
                new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
            var epoch = J.S(producer, "producer_epoch");
            return (journal, producer, epoch, Path.Combine(journal.Root, "producer-diagnostic-" + epoch + ".json"));
        }
        JsonElement Read(string path)
        {
            var raw = File.ReadAllBytes(path); Need(raw.Length <= 65536, "bounded_" + checks.Count);
            using var document = JsonDocument.Parse(raw); var v = document.RootElement.Clone();
            Need(v.GetProperty("schema").GetString() == "resdb-formal-producer-diagnostic-v1" &&
                v.GetProperty("first_record").GetBoolean() && v.GetProperty("threshold_ms").GetInt64() == 5000,
                "schema_" + checks.Count);
            var millisecondFields = v.EnumerateObject().Where(p => p.Name.EndsWith("_ms", StringComparison.Ordinal) && p.Value.ValueKind != JsonValueKind.Null)
                .Concat(v.GetProperty("stages").EnumerateObject().SelectMany(stage => stage.Value.EnumerateObject())
                    .Where(p => p.Name.EndsWith("_ms", StringComparison.Ordinal) && p.Value.ValueKind != JsonValueKind.Null));
            Need(millisecondFields.All(p => p.Value.TryGetInt64(out var n) && n >= 0), "serialized_milliseconds_are_nonnegative_integers_" + checks.Count);
            return v;
        }
        static string Resdb(J journal) => Path.GetDirectoryName(Path.GetDirectoryName(journal.Root))!;
        static void Saved(D d, long seq, string state = "observing") => d.Stage("heartbeat_saved:" + state + ":" + seq);

        // No identity means no claim about a current epoch, including exception paths.
        long time = 1000;
        var unbound = new D(() => time, 1000); unbound.Update(); unbound.BeginTick(Path.Combine(root, "unbound", "Library", "ResDB"));
        unbound.Outcome("configuration_unavailable"); unbound.Complete(new IOException("fixture"));
        Need(!Directory.Exists(Path.Combine(root, "unbound")), "unbound_no_file_or_directory");

        var normal = Fixture("normal"); var d = new D(() => time, 1000);
        d.Update(); d.BeginTick(Resdb(normal.Journal)); d.Bind(normal.Journal, normal.Producer);
        Saved(d, 1, "starting"); d.Outcome("heartbeat_complete"); d.Complete();
        time += 9000; d.Update(); d.BeginTick(Resdb(normal.Journal)); Saved(d, 2, "starting"); d.Outcome("heartbeat_complete"); d.Complete();
        Need(!File.Exists(normal.File), "starting_delay_not_runtime_timeout");
        time += 1000; d.Update(); d.BeginTick(Resdb(normal.Journal)); Saved(d, 3); d.Outcome("heartbeat_complete"); d.Complete();
        for (var i = 0; i < 4; i++) { time += 100; d.Update(); }
        time += 600; d.Update(); d.BeginTick(Resdb(normal.Journal)); Saved(d, 4); d.Outcome("heartbeat_complete"); d.Complete();
        Need(!File.Exists(normal.File), "normal_and_throttled_updates_no_disk_diagnostic");

        // Callback did not arrive for six seconds. An injected clock isolates accounting, not Editor scheduling.
        time += 6100; d.Update(); d.BeginTick(Resdb(normal.Journal));
        d.Stage("configuration_enter"); time += 4; d.Stage("configuration_complete");
        d.Stage("capture_sync_enter"); time += 2; d.Stage("capture_sync_complete");
        Saved(d, 5, "gap"); d.Outcome("heartbeat_complete"); d.Complete();
        Need(File.Exists(normal.File), "late_update_records_once");
        var late = Read(normal.File);
        Need(late.GetProperty("since_previous_update_ms").GetDouble() == 6100 &&
            late.GetProperty("since_previous_due_tick_ms").GetDouble() == 6100 &&
            late.GetProperty("since_previous_successful_heartbeat_ms").GetDouble() == 6100, "late_update_distinct_intervals");
        Need(late.GetProperty("tick_duration_ms").GetDouble() == 6 &&
            late.GetProperty("stages").GetProperty("capture_sync").GetProperty("duration_ms").GetDouble() == 2,
            "late_update_not_internal_slow_path");
        Need(late.GetProperty("producer_epoch").GetString() == normal.Epoch &&
            late.GetProperty("project_id").GetString() == normal.Journal.ProjectId &&
            late.GetProperty("current_producer_state").GetString() == "gap", "bound_real_entry_identity");
        Need(late.GetProperty("previous_tick_outcome").GetString() == "heartbeat_complete" &&
            late.GetProperty("previous_tick_last_stage").GetString() == "heartbeat_saved:observing:4" &&
            late.GetProperty("previous_tick_producer_state").GetString() == "observing" &&
            late.GetProperty("previous_tick_duration_ms").GetDouble() == 0 &&
            !late.GetProperty("entry_bound_in_tick").GetBoolean(), "previous_tick_fields_exact_and_current_binding_explicit");
        var original = File.ReadAllBytes(normal.File);
        time += 7000; d.Update(); d.BeginTick(Resdb(normal.Journal)); d.Outcome("other_failure"); d.Complete();
        Need(original.SequenceEqual(File.ReadAllBytes(normal.File)), "same_instance_first_record_immutable");
        var other = new D(() => time, 1000); other.Update(); other.BeginTick(Resdb(normal.Journal)); other.Bind(normal.Journal, normal.Producer);
        other.Complete(new IOException("second_instance"));
        Need(original.SequenceEqual(File.ReadAllBytes(normal.File)), "new_instance_does_not_replace_first_record");

        // A long due Tick despite frequent callbacks differs from the callback scheduling gap.
        var slow = Fixture("slow-stages"); var sd = new D(() => time, 1000);
        sd.Update(); sd.BeginTick(Resdb(slow.Journal)); sd.Bind(slow.Journal, slow.Producer); Saved(sd, 1); sd.Outcome("heartbeat_complete"); sd.Complete();
        // The first Bind invalidates a pre-epoch callback timestamp. Seed this epoch's
        // callback baseline so the next update interval is measured within one epoch.
        sd.Update();
        time += 1000; sd.Update(); sd.BeginTick(Resdb(slow.Journal));
        sd.Stage("capture_sync_enter"); time += 1100; sd.Stage("capture_sync_complete");
        sd.Stage("journal_lock_enter"); time += 300; sd.Stage("journal_lock_complete");
        sd.Stage("producer_read_enter"); time += 20; sd.Stage("producer_read_complete");
        sd.Stage("head_validation_enter"); time += 4000; sd.Stage("head_validation_complete");
        sd.Stage("head_save_enter"); time += 30; sd.Stage("head_save_complete");
        sd.Stage("producer_save_enter"); time += 50; sd.Stage("producer_save_complete");
        Saved(sd, 2, "gap"); sd.Outcome("heartbeat_complete"); sd.Complete();
        var slowValue = Read(slow.File); var stages = slowValue.GetProperty("stages");
        Need(slowValue.GetProperty("since_previous_update_ms").GetDouble() == 1000 &&
            slowValue.GetProperty("tick_duration_ms").GetDouble() == 5500, "slow_internal_tick_distinct_from_update_gap");
        foreach (var pair in new[] { ("capture_sync", 1100), ("journal_lock", 300), ("producer_read", 20),
            ("head_validation", 4000), ("head_save", 30), ("producer_save", 50) })
            Need(stages.GetProperty(pair.Item1).GetProperty("entered").GetBoolean() &&
                stages.GetProperty(pair.Item1).GetProperty("completed").GetBoolean() &&
                stages.GetProperty(pair.Item1).GetProperty("duration_ms").GetDouble() == pair.Item2, "stage_timing_" + pair.Item1);

        var outcomes = new[] { "configuration_unavailable", "configuration_not_formal", "project_mismatch",
            "capture_disabled", "binding_mismatch", "entry_failed" };
        foreach (var outcome in outcomes)
        {
            var f = Fixture(outcome); var diag = new D(() => time, 1000);
            diag.Update(); diag.BeginTick(Resdb(f.Journal)); diag.Bind(f.Journal, f.Producer); Saved(diag, 1); diag.Outcome("heartbeat_complete"); diag.Complete();
            time += 1000; diag.Update(); diag.BeginTick(Resdb(f.Journal)); diag.Stage("configuration_enter"); diag.Outcome(outcome); diag.Complete();
            var v = Read(f.File);
            Need(v.GetProperty("outcome").GetString() == outcome && !v.GetProperty("heartbeat_saved_in_tick").GetBoolean() &&
                v.GetProperty("current_producer_state").ValueKind == JsonValueKind.Null &&
                v.GetProperty("capture_entry_reused").ValueKind == JsonValueKind.Null, "outcome_not_fake_success_" + outcome);
            Need(!v.GetProperty("stages").GetProperty("configuration").GetProperty("completed").GetBoolean() &&
                v.GetProperty("stages").GetProperty("configuration").GetProperty("duration_ms").ValueKind == JsonValueKind.Null,
                "unfinished_stage_null_" + outcome);
        }

        var exceptional = Fixture("original-exception"); var ed = new D(() => time, 1000);
        ed.Update(); ed.BeginTick(Resdb(exceptional.Journal)); ed.Bind(exceptional.Journal, exceptional.Producer);
        var error = new InvalidDataException("business-error"); ed.Outcome("exception"); ed.Complete(error);
        Need(Read(exceptional.File).GetProperty("exception_type").GetString() == typeof(InvalidDataException).FullName, "exception_type_preserved");

        // Diagnostic cannot make the unchanged journal trace throw or change lease behavior.
        var traced = Fixture("journal-trace"); var events = new List<string>();
        traced.Journal.Heartbeat(traced.Epoch, trace: events.Add);
        traced.Journal.Heartbeat(traced.Epoch, trace: events.Add);
        Need(J.S(traced.Journal.ReadProducer(), "state") == "observing", "actual_trace_startup_same_state");
        foreach (var phase in new[] { "journal_lock", "producer_read", "head_validation", "producer_save" })
            Need(events.Contains(phase + "_enter") && events.Contains(phase + "_complete"), "actual_journal_trace_" + phase);
        var seq = J.N(traced.Journal.ReadProducer(), "heartbeat_sequence");
        traced.Journal.Heartbeat(traced.Epoch, trace: _ => throw new IOException("diagnostic-hook-failure"));
        Need(J.N(traced.Journal.ReadProducer(), "heartbeat_sequence") == seq + 1 &&
            J.S(traced.Journal.ReadProducer(), "state") == "observing", "throwing_hook_business_unchanged");
        traced.Journal.Heartbeat(traced.Epoch);
        Need(J.N(traced.Journal.ReadProducer(), "heartbeat_sequence") == seq + 2, "default_hook_path_still_works");
        events.Clear(); typeof(J).GetField("lastProducerActivity", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(traced.Journal,
            Stopwatch.GetTimestamp() - 6 * Stopwatch.Frequency);
        traced.Journal.Heartbeat(traced.Epoch, trace: events.Add);
        Need(J.S(traced.Journal.ReadProducer(), "state") == "gap" && events.Contains("head_save_enter") && events.Contains("head_save_complete"),
            "actual_gap_preserves_threshold_and_head_save");
        Need(events.Any(x => x.StartsWith("heartbeat_saved:gap:", StringComparison.Ordinal)), "actual_saved_state_only_after_save");

        // Real journal lock failure with helper: stage completion must remain null and original exception must escape.
        var locked = Fixture("actual-lock-failure"); var ld = new D(() => time, 1000);
        ld.Update(); ld.BeginTick(Resdb(locked.Journal)); ld.Bind(locked.Journal, locked.Producer); ld.Outcome("exception");
        Exception? caught = null;
        using (var held = new FileStream(Path.Combine(locked.Journal.Root, "queue.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        {
            try { locked.Journal.Heartbeat(locked.Epoch, trace: ld.Stage); }
            catch (IOException e) { caught = e; }
        }
        ld.Complete(caught);
        Need(caught is IOException, "original_lock_exception_not_suppressed");
        var lockStage = Read(locked.File).GetProperty("stages").GetProperty("journal_lock");
        Need(lockStage.GetProperty("entered").GetBoolean() && !lockStage.GetProperty("completed").GetBoolean() &&
            lockStage.GetProperty("duration_ms").ValueKind == JsonValueKind.Null, "real_unfinished_lock_stage_null");

        // Bind new epoch after an old online gap: old clocks/outcomes cannot be claimed for it.
        var epochChange = Fixture("epoch-change"); var cd = new D(() => time, 1000);
        cd.Update(); cd.BeginTick(Resdb(epochChange.Journal)); cd.Bind(epochChange.Journal, epochChange.Producer); Saved(cd, 1); cd.Outcome("heartbeat_complete"); cd.Complete();
        using var currentProcess = Process.GetCurrentProcess();
        var nextProducer = epochChange.Journal.StartProducer(Guid.NewGuid().ToString("D"), currentProcess.Id,
            new DateTimeOffset(currentProcess.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
        time += 7000; cd.Update(); cd.BeginTick(Resdb(epochChange.Journal)); cd.Bind(epochChange.Journal, nextProducer); Saved(cd, 1, "starting"); cd.Outcome("heartbeat_complete"); cd.Complete();
        var nextFile = Path.Combine(epochChange.Journal.Root, "producer-diagnostic-" + J.S(nextProducer, "producer_epoch") + ".json");
        Need(!File.Exists(nextFile), "new_epoch_does_not_inherit_online_gap");
        time += 1000; cd.Update(); cd.BeginTick(Resdb(epochChange.Journal)); Saved(cd, 2); cd.Outcome("heartbeat_complete"); cd.Complete();
        time += 6001; cd.Update(); cd.BeginTick(Resdb(epochChange.Journal)); Saved(cd, 3, "gap"); cd.Outcome("heartbeat_complete"); cd.Complete();
        Need(Read(nextFile).GetProperty("producer_epoch").GetString() == J.S(nextProducer, "producer_epoch"), "new_epoch_diagnostic_identity");
        var thirdProducer = epochChange.Journal.StartProducer(Guid.NewGuid().ToString("D"), currentProcess.Id,
            new DateTimeOffset(currentProcess.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
        time += 7000; cd.Update(); cd.BeginTick(Resdb(epochChange.Journal)); cd.Bind(epochChange.Journal, thirdProducer);
        cd.Outcome("exception"); cd.Complete(error);
        var reset = Read(Path.Combine(epochChange.Journal.Root, "producer-diagnostic-" + J.S(thirdProducer, "producer_epoch") + ".json"));
        Need(new[] { "previous_tick_outcome", "previous_tick_last_stage", "previous_tick_producer_state", "previous_tick_duration_ms",
                "since_previous_update_ms", "since_previous_due_tick_ms", "since_previous_successful_heartbeat_ms", "current_producer_state" }
            .All(name => reset.GetProperty(name).ValueKind == JsonValueKind.Null) &&
            reset.GetProperty("entry_bound_in_tick").GetBoolean() && !reset.GetProperty("online_at_tick_start").GetBoolean(),
            "epoch_change_clears_previous_tick_and_interval_fields");

        // Actual Capture source integration. These generated projects never start Unity or a Service.
        (E.UnityResDBExternalControlPaths Paths, E.UnityResDBExternalProjectConfiguration Configuration, J Journal) CaptureFixture(string name)
        {
            var project = Path.Combine(root, name);
            Directory.CreateDirectory(Path.Combine(project, "Assets", "Generated"));
            Directory.CreateDirectory(Path.Combine(project, "Packages"));
            Directory.CreateDirectory(Path.Combine(project, "ProjectSettings"));
            var controlPaths = new E.UnityResDBExternalControlPaths(project);
            var configuration = E.UnityResDBExternalProjectConfiguration.CreateFormal(Guid.NewGuid().ToString("D"),
                new string('c', 64), new string('d', 64), new[] { "Assets/Generated" }, Array.Empty<string>(),
                "2022.3.47f1", DateTime.UtcNow, captureEnabled: true);
            return (controlPaths, configuration, new J(controlPaths.ResDbRoot, configuration.ProjectId,
                configuration.InstanceId, configuration.ConfigurationHash));
        }
        var capture = CaptureFixture("actual-capture"); var captureDiagnostic = new D();
        captureDiagnostic.Update(); captureDiagnostic.BeginTick(capture.Paths.ResDbRoot);
        C.Tick(capture.Paths, capture.Configuration, captureDiagnostic); captureDiagnostic.Complete();
        var captureProducer = capture.Journal.ReadProducer();
        var captureEpoch = J.S(captureProducer, "producer_epoch");
        var captureFile = Path.Combine(capture.Journal.Root, "producer-diagnostic-" + captureEpoch + ".json");
        Need(J.S(captureProducer, "state") == "starting" && J.N(captureProducer, "heartbeat_sequence") == 1 &&
            !File.Exists(captureFile), "actual_capture_first_starting_tick_has_no_diagnostic");
        Need((bool?)typeof(D).GetField("captureEntryReused", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(captureDiagnostic) == false,
            "actual_capture_first_get_records_new_entry_without_forcing_diagnostic");
        Exception? recordFailure = null;
        try { C.Record(capture.Paths, capture.Configuration, null!, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()); }
        catch (InvalidDataException e) { recordFailure = e; }
        Need(recordFailure?.Message == "formal_capture_unavailable", "actual_capture_record_marks_entry_failed_with_original_error");
        var failedSequence = J.N(capture.Journal.ReadProducer(), "heartbeat_sequence");
        // Hold the actual Capture.Sync monitor until Tick has entered its timed wait.
        // The short wait is real Stopwatch evidence of the lock stage, not Editor scheduling evidence.
        var captureSync = typeof(C).GetField("Sync", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        var enteredStages = (bool[])typeof(D).GetField("entered", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(captureDiagnostic)!;
        Exception? syncFailure = null;
        captureDiagnostic.Update(); captureDiagnostic.BeginTick(capture.Paths.ResDbRoot);
        var tickThread = new Thread(() => {
            try { C.Tick(capture.Paths, capture.Configuration, captureDiagnostic); }
            catch (Exception e) { syncFailure = e; }
        }) { IsBackground = true };
        var syncEntered = false;
        Monitor.Enter(captureSync);
        try
        {
            tickThread.Start();
            syncEntered = SpinWait.SpinUntil(() => Volatile.Read(ref enteredStages[2]), TimeSpan.FromSeconds(5));
            if (syncEntered) Thread.Sleep(120);
        }
        finally { Monitor.Exit(captureSync); }
        var tickJoined = tickThread.Join(TimeSpan.FromSeconds(5));
        Need(syncEntered && tickJoined && syncFailure == null, "actual_capture_sync_wait_completes_without_exception");
        captureDiagnostic.Complete();
        var captured = Read(captureFile); var capturedStages = captured.GetProperty("stages");
        Need(captured.GetProperty("outcome").GetString() == "entry_failed" && captured.GetProperty("entry_bound_in_tick").GetBoolean() &&
            captured.GetProperty("producer_epoch").GetString() == captureEpoch &&
            !captured.GetProperty("heartbeat_saved_in_tick").GetBoolean() &&
            captured.GetProperty("current_producer_state").ValueKind == JsonValueKind.Null &&
            !capturedStages.GetProperty("journal_lock").GetProperty("entered").GetBoolean() &&
            J.N(capture.Journal.ReadProducer(), "heartbeat_sequence") == failedSequence,
            "actual_capture_failed_entry_binds_identity_without_retrying_journal");
        Need(captured.GetProperty("capture_entry_reused").GetBoolean(), "actual_capture_later_get_records_reused_entry");
        Need(capturedStages.GetProperty("capture_sync").GetProperty("completed").GetBoolean() &&
            capturedStages.GetProperty("capture_sync").GetProperty("duration_ms").GetDouble() >= 100 &&
            capturedStages.GetProperty("capture_get").GetProperty("entered").GetBoolean() &&
            capturedStages.GetProperty("capture_get").GetProperty("completed").GetBoolean() &&
            captured.GetProperty("previous_tick_outcome").GetString() == "heartbeat_complete" &&
            captured.GetProperty("previous_tick_producer_state").GetString() == "starting",
            "actual_capture_sync_wait_and_get_have_distinct_completed_timings");

        var captureLocked = CaptureFixture("actual-capture-lock-failure"); var captureLockDiagnostic = new D();
        captureLockDiagnostic.Update(); captureLockDiagnostic.BeginTick(captureLocked.Paths.ResDbRoot);
        C.Tick(captureLocked.Paths, captureLocked.Configuration, captureLockDiagnostic); captureLockDiagnostic.Complete();
        Exception? captureLockError = null;
        captureLockDiagnostic.Update(); captureLockDiagnostic.BeginTick(captureLocked.Paths.ResDbRoot);
        using (var held = new FileStream(Path.Combine(captureLocked.Journal.Root, "queue.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            try { C.Tick(captureLocked.Paths, captureLocked.Configuration, captureLockDiagnostic); }
            catch (IOException e) { captureLockError = e; }
        }
        captureLockDiagnostic.Outcome("exception"); captureLockDiagnostic.Complete(captureLockError);
        var captureLockProducer = captureLocked.Journal.ReadProducer();
        var captureLockValue = Read(Path.Combine(captureLocked.Journal.Root,
            "producer-diagnostic-" + J.S(captureLockProducer, "producer_epoch") + ".json"));
        Need(captureLockError is IOException && captureLockError.StackTrace!.Contains(nameof(C.Tick), StringComparison.Ordinal) &&
            captureLockValue.GetProperty("exception_type").GetString() == captureLockError.GetType().FullName &&
            captureLockValue.GetProperty("exception_hresult").GetInt32() == captureLockError.HResult &&
            J.N(captureLockProducer, "heartbeat_sequence") == 1 &&
            !captureLockValue.GetProperty("stages").GetProperty("journal_lock").GetProperty("completed").GetBoolean(),
            "actual_capture_rethrows_original_ioexception_and_diagnostic_does_not_save_heartbeat");

        var failure = Fixture("write-failure"); var fd = new D(() => time, 1000);
        fd.Update(); fd.BeginTick(Resdb(failure.Journal)); fd.Bind(failure.Journal, failure.Producer); Saved(fd, 1); fd.Outcome("heartbeat_complete"); fd.Complete();
        Directory.CreateDirectory(failure.File);
        time += 6001; fd.Update(); fd.BeginTick(Resdb(failure.Journal)); fd.Outcome("binding_mismatch"); fd.Complete(error);
        Need(Directory.Exists(failure.File) && !File.Exists(failure.File), "write_failure_does_not_escape_or_replace_target");

        File.WriteAllText(Path.Combine(root, "result.json"), JsonSerializer.Serialize(new {
            status = "PASS", passed = checks.Count, cases = checks,
            source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256 = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(typeof(Program).Assembly.Location))),
            timing = "Injected monotonic clock for accounting; actual Capture/Get/failed-entry/Sync monitor wait and Journal file/lock/default/throwing-hook controls. Short Sync contention uses actual Stopwatch. Not Unity scheduling evidence.",
            target_accesses = 0, live_tools = 0
        }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("TASK189_PRODUCER_DIAGNOSTICS_PASS " + checks.Count);
        return 0;
    }
}
#endif
