#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace RiceWithoutIce.UnityResDB.Editor
{
    // Evidence only. No lease state, periodic writes, background work or Unity API.
    internal sealed class UnityResDBFormalProducerDiagnostics
    {
        private static readonly string[] Names = { "configuration", "binding", "capture_sync", "capture_get",
            "journal_lock", "producer_read", "head_validation", "head_save", "producer_save" };
        private readonly Func<long> clock;
        private readonly long frequency;
        private readonly long[] starts = new long[Names.Length], ends = new long[Names.Length];
        private readonly bool[] entered = new bool[Names.Length], completed = new bool[Names.Length];
        private long lastUpdate, lastDue, lastSuccess, tickStart;
        private bool hasUpdate, hasDue, hasSuccess, online, onlineAtStart, attempted, inTick, saved, entryBound;
        private double? updateInterval, dueInterval, successInterval;
        private string root, outcome, lastStage, currentState;
        private string previousOutcome, previousStage, previousState;
        private double? previousDuration;
        private IDictionary<string, object> identity;
        private long? sequence;
        private bool? captureEntryReused;
        private string requestedUtc;

        internal UnityResDBFormalProducerDiagnostics(Func<long> timestamp = null, long frequency = 0)
        { clock = timestamp ?? (() => Stopwatch.GetTimestamp()); this.frequency = frequency > 0 ? frequency : Stopwatch.Frequency; }

        internal void Update()
        {
            try { var now = clock(); updateInterval = hasUpdate ? Milliseconds(lastUpdate, now) : (double?)null; lastUpdate = now; hasUpdate = true; }
            catch { }
        }

        internal void BeginTick(string resDbRoot)
        {
            try
            {
                var newRoot = Path.GetFullPath(resDbRoot);
                if (root != null && !string.Equals(root, newRoot, StringComparison.OrdinalIgnoreCase))
                {
                    identity = null; online = hasSuccess = hasDue = hasUpdate = attempted = false;
                    previousOutcome = previousStage = previousState = null; previousDuration = null;
                }
                root = newRoot; var now = clock(); tickStart = now;
                dueInterval = hasDue ? Milliseconds(lastDue, now) : (double?)null;
                successInterval = hasSuccess ? Milliseconds(lastSuccess, now) : (double?)null;
                lastDue = now; hasDue = true; inTick = true; saved = false; entryBound = false; captureEntryReused = null; onlineAtStart = online;
                outcome = "in_progress"; lastStage = "tick_enter"; currentState = null;
                requestedUtc = DateTimeOffset.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
                Array.Clear(entered, 0, entered.Length); Array.Clear(completed, 0, completed.Length);
            }
            catch { inTick = false; }
        }

        internal void Bind(UnityResDBFormalObservationJournal journal, IDictionary<string, object> producer)
        {
            try
            {
                var epoch = UnityResDBFormalObservationJournal.S(producer, "producer_epoch");
                if (identity != null && (string)identity["producer_epoch"] == epoch) { entryBound = true; return; }
                var value = journal.Bound("resdb-formal-producer-diagnostic-v1",
                    UnityResDBFormalObservationJournal.S(producer, "queue_epoch"), epoch,
                    UnityResDBFormalObservationJournal.S(producer, "editor_session_id"));
                value["editor_process_id"] = UnityResDBFormalObservationJournal.N(producer, "editor_process_id");
                value["editor_process_start_unix_ms"] = UnityResDBFormalObservationJournal.N(producer, "editor_process_start_unix_ms");
                // Bind only the actual entry. Never splice a new config into an old epoch.
                identity = value; entryBound = true; root = Path.GetDirectoryName(Path.GetDirectoryName(journal.Root));
                sequence = UnityResDBFormalObservationJournal.N(producer, "heartbeat_sequence");
                online = onlineAtStart = hasSuccess = attempted = false;
                updateInterval = dueInterval = successInterval = null;
                hasUpdate = false; lastDue = tickStart; hasDue = inTick;
                previousOutcome = previousStage = previousState = null; previousDuration = null;
            }
            catch { }
        }

        internal void Stage(string stage)
        {
            try
            {
                if (!inTick) return;
                lastStage = stage;
                if (stage.StartsWith("heartbeat_saved:", StringComparison.Ordinal))
                {
                    var parts = stage.Split(':');
                    currentState = parts[1]; sequence = long.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
                    lastSuccess = clock(); hasSuccess = true; saved = true;
                    if (currentState == "observing") online = true;
                    return;
                }
                for (var i = 0; i < Names.Length; i++)
                {
                    if (stage == Names[i] + "_enter") { starts[i] = clock(); entered[i] = true; return; }
                    if (stage == Names[i] + "_complete") { ends[i] = clock(); completed[i] = entered[i]; return; }
                }
            }
            catch { }
        }

        internal void Outcome(string value) { try { outcome = value; } catch { } }
        internal void CaptureEntryReused(bool value) { try { captureEntryReused = value; } catch { } }

        internal void Complete(Exception error = null)
        {
            try
            {
                if (!inTick) return;
                inTick = false; var now = clock(); var elapsed = Milliseconds(tickStart, now);
                var anomalous = error != null || outcome == "entry_failed" || onlineAtStart &&
                    (outcome != "heartbeat_complete" || currentState == "gap" || elapsed > 5000 ||
                     updateInterval > 5000 || dueInterval > 5000 || successInterval > 5000);
                var priorOutcome = previousOutcome; var priorStage = previousStage;
                var priorState = previousState; var priorDuration = previousDuration;
                previousOutcome = outcome; previousStage = lastStage; previousState = currentState; previousDuration = elapsed;
                if (!anomalous || identity == null || attempted) return;
                attempted = true;
                var stages = new Dictionary<string, object>(StringComparer.Ordinal);
                for (var i = 0; i < Names.Length; i++) stages[Names[i]] = new Dictionary<string, object> {
                    ["entered"] = entered[i], ["completed"] = completed[i],
                    ["started_after_tick_ms"] = entered[i] ? OutputMilliseconds(Milliseconds(tickStart, starts[i])) : null,
                    ["duration_ms"] = completed[i] ? OutputMilliseconds(Milliseconds(starts[i], ends[i])) : null };
                var record = new Dictionary<string, object>(identity, StringComparer.Ordinal) {
                    ["identity_basis"] = "last_bound_capture_entry", ["entry_bound_in_tick"] = entryBound, ["first_record"] = true,
                    ["capture_entry_reused"] = captureEntryReused,
                    ["requested_utc"] = requestedUtc, ["recorded_utc"] = DateTimeOffset.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
                    ["threshold_ms"] = 5000L, ["outcome"] = outcome, ["last_stage"] = lastStage,
                    ["previous_tick_outcome"] = priorOutcome, ["previous_tick_last_stage"] = priorStage,
                    ["previous_tick_producer_state"] = priorState, ["previous_tick_duration_ms"] = OutputMilliseconds(priorDuration),
                    ["online_at_tick_start"] = onlineAtStart, ["heartbeat_saved_in_tick"] = saved,
                    ["current_producer_state"] = currentState, ["last_known_heartbeat_sequence"] = sequence,
                    ["since_previous_update_ms"] = OutputMilliseconds(updateInterval), ["since_previous_due_tick_ms"] = OutputMilliseconds(dueInterval),
                    ["since_previous_successful_heartbeat_ms"] = OutputMilliseconds(successInterval), ["tick_duration_ms"] = OutputMilliseconds(elapsed),
                    ["exception_type"] = error == null ? null : error.GetType().FullName,
                    ["exception_hresult"] = error == null ? null : (object)error.HResult, ["stages"] = stages };
                var bytes = UnityResDBFormalObservationJournal.Bytes(record);
                if (bytes.Length > 65536) return;
                var path = UnityResDBAtomicFile.RequireUnder(root, Path.Combine(root, "control", "formal-base-observation-v1",
                    "producer-diagnostic-" + (string)identity["producer_epoch"] + ".json"), "producer diagnostic");
                UnityResDBAtomicFile.RequireNoReparsePointsBelow(path, root, "producer diagnostic");
                Directory.CreateDirectory(UnityResDBAtomicFile.GetFileSystemPath(Path.GetDirectoryName(path)));
                UnityResDBAtomicFile.WriteNew(root, path, bytes);
            }
            catch { /* A failed evidence write must not replace a business result or exception. */ }
        }

        private double Milliseconds(long from, long to) => (to - from) * 1000.0 / frequency;
        // The shared canonical JSON writer accepts integer numbers only. Keep precise internal
        // threshold arithmetic, and export completed measurements as nonnegative whole ms.
        private static object OutputMilliseconds(double? value)
            => value.HasValue ? (object)checked((long)Math.Floor(Math.Max(0, value.Value))) : null;
    }
}
