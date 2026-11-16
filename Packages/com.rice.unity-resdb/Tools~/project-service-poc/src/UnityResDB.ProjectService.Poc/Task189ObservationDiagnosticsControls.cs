#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using J = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal;

namespace Rice.UnityResDB.ProjectService;

// Generated fixture only. These controls verify first-latch diagnostics without touching a live Unity project.
internal static class Task189ObservationDiagnosticsControls
{
    internal static int Run(ProjectServicePaths paths)
    {
        var root = paths.CreateCaseRoot("task189-observation-diagnostics");
        var cases = new List<string>();
        void Need(bool value, string name)
        {
            if (!value) throw new InvalidDataException("task189_observation_diagnostic_" + name);
            cases.Add(name);
        }

        (ProjectServicePaths Paths, J Journal, FormalBaseObservationStore Store, string Epoch) Fixture(string name)
        {
            var project = Path.Combine(root, name, "project");
            foreach (var folder in new[] { "Assets", "Packages", "ProjectSettings" })
                Directory.CreateDirectory(Path.Combine(project, folder));
            var fixturePaths = ProjectServicePaths.Production(project);
            var journal = new J(fixturePaths.GeneratedRoot, Guid.NewGuid().ToString("D"), new string('a', 64), new string('b', 64));
            using var process = Process.GetCurrentProcess();
            var producer = journal.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
                new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
            return (fixturePaths, journal, new FormalBaseObservationStore(fixturePaths, journal.ProjectId, journal.InstanceId, journal.ConfigHash),
                J.S(producer, "producer_epoch"));
        }

        var diagnostics = new List<string>();
        (string Path, JsonElement Value) ReadDiagnostic(ProjectServicePaths fixturePaths, string epoch)
        {
            var path = Path.Combine(fixturePaths.PocRoot, "formal-observation-gap-" + epoch + ".json");
            fixturePaths.AssertOwned(path);
            Need(File.Exists(path), "diagnostic_exists_" + epoch[..8]);
            using var document = JsonDocument.Parse(File.ReadAllBytes(path));
            var value = document.RootElement;
            Need(value.EnumerateObject().Select(p => p.Name).Order().SequenceEqual(new[] {
                "schema", "first_latch", "recorded_utc", "stage", "reason", "path", "exception_type",
                "exception_hresult", "exception_message", "producer_epoch", "queue_epoch", "editor_session_id", "heartbeat_sequence", "capture_context" }.Order()), "diagnostic_shape_" + epoch[..8]);
            Need(value.GetProperty("schema").GetString() == "resdb-formal-base-gap-diagnostic-v2" &&
                value.GetProperty("first_latch").GetBoolean() && value.GetProperty("producer_epoch").GetString() == epoch &&
                DateTimeOffset.TryParseExact(value.GetProperty("recorded_utc").GetString(), "O", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out _), "diagnostic_identity_time_" + epoch[..8]);
            var context = value.GetProperty("capture_context");
            Need(context.EnumerateObject().Select(p => p.Name).Order().SequenceEqual(new[] {
                "heartbeat_branch", "threshold_ms", "service_process_id", "service_process_start_utc", "capture_requested_utc",
                "producer_read_in_capture", "previous_producer_epoch", "previous_heartbeat_sequence", "previous_producer_state",
                "current_producer_state", "current_producer_updated_utc", "heartbeat_sequence_delta", "since_previous_advance_ms",
                "since_previous_capture_started_ms", "since_previous_capture_completed_ms", "sync_wait_ms", "journal_lock_wait_ms",
                "capture_to_check_ms", "after_lock_to_check_ms" }.Order()), "capture_context_shape_" + epoch[..8]);
            using var process = Process.GetCurrentProcess();
            Need(context.GetProperty("service_process_id").GetInt32() == process.Id &&
                DateTimeOffset.Parse(context.GetProperty("service_process_start_utc").GetString()!, System.Globalization.CultureInfo.InvariantCulture).UtcDateTime == process.StartTime.ToUniversalTime() &&
                DateTimeOffset.Parse(context.GetProperty("capture_requested_utc").GetString()!, System.Globalization.CultureInfo.InvariantCulture) <=
                    DateTimeOffset.Parse(value.GetProperty("recorded_utc").GetString()!, System.Globalization.CultureInfo.InvariantCulture), "capture_process_identity_" + epoch[..8]);
            Need(context.GetProperty("threshold_ms").GetInt32() == 5000 &&
                context.GetProperty("sync_wait_ms").GetDouble() >= 0 && context.GetProperty("capture_to_check_ms").GetDouble() >= 0,
                "capture_timing_nonnegative_" + epoch[..8]);
            if (!diagnostics.Contains(path)) diagnostics.Add(path);
            return (path, value.Clone());
        }

        var missing = Fixture("missing-producer");
        Need(missing.Store.CaptureSnapshot().Reason == "producer_unavailable", "missing_seed");
        File.Delete(Path.Combine(missing.Journal.Root, "producer.json"));
        Need(missing.Store.CaptureSnapshot().Reason == "observation_gap", "missing_latches");
        var missingDiagnostic = ReadDiagnostic(missing.Paths, missing.Epoch).Value;
        Need(missingDiagnostic.GetProperty("stage").GetString() == "producer_presence", "missing_stage");
        Need(missingDiagnostic.GetProperty("reason").GetString() == "producer_file_missing", "missing_reason");
        Need(missingDiagnostic.GetProperty("path").GetString()!.EndsWith("producer.json", StringComparison.Ordinal), "missing_path");
        Need(missingDiagnostic.GetProperty("exception_type").ValueKind == JsonValueKind.Null, "missing_exception_is_null");
        var missingContext = missingDiagnostic.GetProperty("capture_context");
        Need(!missingContext.GetProperty("producer_read_in_capture").GetBoolean() &&
            missingContext.GetProperty("current_producer_state").ValueKind == JsonValueKind.Null &&
            missingContext.GetProperty("heartbeat_sequence_delta").ValueKind == JsonValueKind.Null, "missing_no_stale_current_context");

        var lockCase = Fixture("journal-lock");
        lockCase.Journal.Heartbeat(lockCase.Epoch);
        Need(lockCase.Store.CaptureSnapshot().Reason == "producer_unavailable", "lock_seed");
        lockCase.Journal.Heartbeat(lockCase.Epoch);
        Need(lockCase.Store.CaptureSnapshot().Online, "lock_online");
        var lockPath = Path.Combine(lockCase.Journal.Root, "queue.lock");
        using (var held = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        {
            var busy = lockCase.Store.CaptureSnapshot();
            Need(busy.Reason == "producer_unavailable" && !busy.Online, "lock_busy_is_unavailable");
            Need(!File.Exists(Path.Combine(lockCase.Paths.PocRoot, "formal-observation-gap-" + lockCase.Epoch + ".json")), "lock_busy_not_gap");
            typeof(FormalBaseObservationStore).GetField("lastAdvance", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(
                lockCase.Store, Stopwatch.GetTimestamp() - 6 * Stopwatch.Frequency);
            Need(lockCase.Store.CaptureSnapshot().Reason == "observation_gap", "lock_expired_lease_latches");
        }
        var lockDiagnostic = ReadDiagnostic(lockCase.Paths, lockCase.Epoch).Value;
        Need(lockDiagnostic.GetProperty("stage").GetString() == "journal_lock", "lock_stage");
        Need(lockDiagnostic.GetProperty("reason").GetString() == "journal_lock_lease_expired", "lock_expiry_reason");
        Need(lockDiagnostic.GetProperty("path").GetString() == lockPath, "lock_path");
        Need(lockDiagnostic.GetProperty("exception_type").GetString()!.Contains("IOException", StringComparison.Ordinal), "lock_exception_type");
        Need(lockDiagnostic.GetProperty("exception_hresult").GetInt32() == unchecked((int)0x80070020), "lock_sharing_violation_hresult");
        var lockContext = lockDiagnostic.GetProperty("capture_context");
        Need(!lockContext.GetProperty("producer_read_in_capture").GetBoolean() &&
            lockContext.GetProperty("after_lock_to_check_ms").ValueKind == JsonValueKind.Null &&
            lockContext.GetProperty("journal_lock_wait_ms").GetDouble() >= 250, "lock_wait_recorded_without_acquired_lock");

        var malformed = Fixture("malformed-producer");
        Need(malformed.Store.CaptureSnapshot().Reason == "producer_unavailable", "malformed_seed");
        File.WriteAllText(Path.Combine(malformed.Journal.Root, "producer.json"), "{broken");
        Need(malformed.Store.CaptureSnapshot().Reason == "observation_gap", "malformed_latches");
        var malformedDiagnostic = ReadDiagnostic(malformed.Paths, malformed.Epoch).Value;
        Need(malformedDiagnostic.GetProperty("stage").GetString() == "producer_read", "malformed_stage");
        Need(malformedDiagnostic.GetProperty("path").GetString() == Path.Combine(malformed.Journal.Root, "producer.json"), "malformed_path");
        // The journal deliberately normalizes malformed producer payloads to the
        // domain-level InvalidDataException before the observation store latches
        // the gap. Verify that exposed exception type rather than an internal
        // parser implementation detail.
        Need(malformedDiagnostic.GetProperty("exception_type").GetString()!.Contains("InvalidDataException", StringComparison.Ordinal), "malformed_exception_type");

        var timeout = Fixture("heartbeat-timeout");
        timeout.Journal.Heartbeat(timeout.Epoch);
        Need(timeout.Store.CaptureSnapshot().Reason == "producer_unavailable", "timeout_starting");
        timeout.Journal.Heartbeat(timeout.Epoch);
        Need(timeout.Store.CaptureSnapshot().Reason == "baseline_required", "timeout_online");
        typeof(FormalBaseObservationStore).GetField("lastAdvance", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(
            timeout.Store, Stopwatch.GetTimestamp() - 6 * Stopwatch.Frequency);
        Need(timeout.Store.CaptureSnapshot().Reason == "observation_gap", "timeout_latches");
        var timeoutRecord = ReadDiagnostic(timeout.Paths, timeout.Epoch);
        var timeoutDiagnostic = timeoutRecord.Value;
        Need(timeoutDiagnostic.GetProperty("stage").GetString() == "heartbeat_interval", "timeout_stage");
        Need(timeoutDiagnostic.GetProperty("reason").GetString() == "heartbeat_interval_exceeded", "timeout_reason");
        var timeoutContext = timeoutDiagnostic.GetProperty("capture_context");
        Need(timeoutContext.GetProperty("heartbeat_branch").GetString() == "heartbeat_not_advanced_expired" &&
            timeoutContext.GetProperty("heartbeat_sequence_delta").GetInt64() == 0, "unchanged_heartbeat_branch");
        Need(timeoutContext.GetProperty("previous_heartbeat_sequence").GetInt64() == timeoutDiagnostic.GetProperty("heartbeat_sequence").GetInt64() &&
            timeoutContext.GetProperty("previous_producer_epoch").GetString() == timeout.Epoch &&
            timeoutContext.GetProperty("previous_producer_state").GetString() == "observing" &&
            timeoutContext.GetProperty("current_producer_state").GetString() == "observing", "unchanged_heartbeat_before_after_context");
        Need(timeoutContext.GetProperty("since_previous_advance_ms").GetDouble() >= 6000 &&
            timeoutContext.GetProperty("since_previous_capture_started_ms").GetDouble() >= 0 &&
            timeoutContext.GetProperty("since_previous_capture_completed_ms").GetDouble() >= 0, "unchanged_heartbeat_elapsed_context");

        // Real elapsed time, actual journal writes. The producer stays timely while
        // this observer intentionally takes no snapshots for more than five seconds.
        var delayed = Fixture("observer-delayed-producer-timely");
        delayed.Journal.Heartbeat(delayed.Epoch); delayed.Store.CaptureSnapshot();
        delayed.Journal.Heartbeat(delayed.Epoch);
        Need(delayed.Store.CaptureSnapshot().Reason == "baseline_required", "delayed_observer_online");
        var previous = delayed.Journal.ReadProducer();
        for (var index = 0; index < 6; index++) { Thread.Sleep(1050); delayed.Journal.Heartbeat(delayed.Epoch); }
        var current = delayed.Journal.ReadProducer();
        Need(J.S(current, "state") == "observing" && J.N(current, "continuity_revision") == 1 &&
            J.N(current, "heartbeat_sequence") - J.N(previous, "heartbeat_sequence") == 6, "producer_timely_during_observer_delay");
        Need(delayed.Store.CaptureSnapshot().Reason == "observation_gap", "observer_delay_keeps_rejection");
        var delayedRecord = ReadDiagnostic(delayed.Paths, delayed.Epoch);
        var delayedContext = delayedRecord.Value.GetProperty("capture_context");
        Need(delayedRecord.Value.GetProperty("stage").GetString() == "heartbeat_interval" &&
            delayedRecord.Value.GetProperty("reason").GetString() == "heartbeat_interval_exceeded" &&
            delayedContext.GetProperty("heartbeat_branch").GetString() == "heartbeat_advance_expired", "advanced_heartbeat_branch");
        Need(delayedContext.GetProperty("previous_heartbeat_sequence").GetInt64() == J.N(previous, "heartbeat_sequence") &&
            delayedRecord.Value.GetProperty("heartbeat_sequence").GetInt64() == J.N(current, "heartbeat_sequence") &&
            delayedContext.GetProperty("heartbeat_sequence_delta").GetInt64() == 6, "advanced_heartbeat_before_after_sequences");
        Need(delayedContext.GetProperty("since_previous_advance_ms").GetDouble() > 5000 &&
            delayedContext.GetProperty("since_previous_capture_completed_ms").GetDouble() > 5000 &&
            delayedContext.GetProperty("since_previous_capture_started_ms").GetDouble() > 5000, "delayed_observer_intervals_recorded");
        Need(delayedContext.GetProperty("current_producer_state").GetString() == "observing" &&
            delayedContext.GetProperty("current_producer_updated_utc").GetString() == J.S(current, "updated_utc") &&
            delayedContext.GetProperty("producer_read_in_capture").GetBoolean() &&
            delayedContext.GetProperty("after_lock_to_check_ms").GetDouble() >= 0 &&
            delayedContext.GetProperty("journal_lock_wait_ms").GetDouble() >= 0, "advanced_heartbeat_producer_and_lock_context");
        var delayedBytes = File.ReadAllBytes(delayedRecord.Path);
        delayed.Journal.Heartbeat(delayed.Epoch);
        Need(delayed.Store.CaptureSnapshot().Reason == "observation_gap" &&
            delayedBytes.SequenceEqual(File.ReadAllBytes(delayedRecord.Path)), "advanced_branch_first_record_and_latch_preserved");

        var firstPath = timeoutRecord.Path;
        var firstBytes = File.ReadAllBytes(firstPath);
        Need(timeout.Store.CaptureSnapshot().Reason == "observation_gap", "same_epoch_remains_rejected");
        Need(firstBytes.SequenceEqual(File.ReadAllBytes(firstPath)), "first_latch_not_overwritten");
        var producer = timeout.Journal.ReadProducer();
        Need(timeoutDiagnostic.GetProperty("queue_epoch").GetString() == J.S(producer, "queue_epoch") &&
            timeoutDiagnostic.GetProperty("editor_session_id").GetString() == J.S(producer, "editor_session_id") &&
            timeoutDiagnostic.GetProperty("heartbeat_sequence").GetInt64() == J.N(producer, "heartbeat_sequence"), "producer_identity_preserved");

        using var process = Process.GetCurrentProcess();
        var nextProducer = timeout.Journal.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
            new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
        var nextEpoch = J.S(nextProducer, "producer_epoch");
        Need(timeout.Store.CaptureSnapshot().Reason == "producer_unavailable", "new_epoch_keeps_original_admission");
        timeout.Journal.Heartbeat(nextEpoch, "gap");
        Need(timeout.Store.CaptureSnapshot().Reason == "observation_gap", "explicit_producer_gap_rejected");
        var nextDiagnostic = ReadDiagnostic(timeout.Paths, nextEpoch).Value;
        Need(nextDiagnostic.GetProperty("stage").GetString() == "producer_state" &&
            nextDiagnostic.GetProperty("reason").GetString() == "producer_state_gap" &&
            firstBytes.SequenceEqual(File.ReadAllBytes(firstPath)), "new_epoch_records_separately");
        Need(nextDiagnostic.GetProperty("capture_context").GetProperty("heartbeat_branch").ValueKind == JsonValueKind.Null &&
            nextDiagnostic.GetProperty("capture_context").GetProperty("current_producer_state").GetString() == "gap",
            "producer_gap_not_mislabeled_heartbeat_expiry");
        var unreadProducer = timeout.Journal.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
            new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
        var unreadEpoch = J.S(unreadProducer, "producer_epoch");
        timeout.Journal.Heartbeat(unreadEpoch, "gap");
        Need(timeout.Store.CaptureSnapshot().Reason == "observation_gap", "new_epoch_first_read_gap_rejected");
        var unreadDiagnostic = ReadDiagnostic(timeout.Paths, unreadEpoch).Value.GetProperty("capture_context");
        Need(unreadDiagnostic.GetProperty("previous_producer_epoch").GetString() == nextEpoch &&
            unreadDiagnostic.GetProperty("heartbeat_sequence_delta").ValueKind == JsonValueKind.Null &&
            unreadDiagnostic.GetProperty("since_previous_advance_ms").ValueKind == JsonValueKind.Null,
            "cross_epoch_does_not_invent_sequence_or_advance_interval");

        var blocked = Fixture("diagnostic-write-failure");
        blocked.Store.CaptureSnapshot();
        var blockedPath = Path.Combine(blocked.Paths.PocRoot, "formal-observation-gap-" + blocked.Epoch + ".json");
        Directory.CreateDirectory(blockedPath);
        File.Delete(Path.Combine(blocked.Journal.Root, "producer.json"));
        Need(blocked.Store.CaptureSnapshot().Reason == "observation_gap", "diagnostic_write_failure_does_not_mask_gap");

        var replacement = Fixture("concurrent-replacement");
        replacement.Journal.Heartbeat(replacement.Epoch); replacement.Store.CaptureSnapshot();
        replacement.Journal.Heartbeat(replacement.Epoch); replacement.Store.CaptureSnapshot();
        // Both threads use the real journal lock and File.Replace path. No fake
        // filesystem, waived exceptions or retries are used by this control.
        using (var barrier = new Barrier(2))
        {
            var writer = Task.Run(() => {
                for (var index = 0; index < 12; index++) {
                    if (!barrier.SignalAndWait(TimeSpan.FromSeconds(3))) throw new TimeoutException("replacement_barrier");
                    replacement.Journal.Heartbeat(replacement.Epoch);
                }
            });
            var remainedOnline = true;
            try {
                for (var index = 0; index < 12; index++) {
                    if (!barrier.SignalAndWait(TimeSpan.FromSeconds(3))) throw new TimeoutException("replacement_barrier");
                    remainedOnline &= replacement.Store.CaptureSnapshot().Reason == "baseline_required";
                }
            } finally { writer.GetAwaiter().GetResult(); }
            Need(remainedOnline && !Directory.Exists(replacement.Paths.PocRoot), "concurrent_atomic_replace_no_gap");
        }

        var report = Path.Combine(root, "result.json");
        File.WriteAllText(report, JsonSerializer.Serialize(new
        {
            status = "PASS",
            passed = cases.Count,
            cases,
            source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256 = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(typeof(Program).Assembly.Location))),
            diagnostics = diagnostics.Select(p => Path.GetRelativePath(root, p)).ToArray(),
            evidence_class = "generated_observation_first_latch_diagnostics",
            target_accesses = 0,
            live_tools = 0,
            target_product_changes = 0
        }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("TASK189_OBSERVATION_DIAGNOSTICS_PASS " + cases.Count + " " + report);
        return 0;
    }
}
#endif
