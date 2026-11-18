#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using J = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal;

namespace RiceWithoutIce.UnityResDB.Editor
{
    // Shared by Editor and Service. Only the owning Service grants the scheduling barrier.
    internal sealed class UnityResDBFormalObservationRecovery
    {
        internal const long BudgetMilliseconds = 30000;
        private const string Prefix = "resdb-formal-observation-recovery-";
        private readonly J journal;
        private readonly string control, history;
        private readonly Func<DateTimeOffset> utc;
        private readonly Func<long> clock;
        private readonly long frequency;
        private string activeCommand;
        private long activeSince;
        private long busySince;
        private bool hasBusy;
        private sealed class RecoveryBusyException : IOException { }
        internal string RequestPath => Path.Combine(control, "requests", "observation-recovery.request.json");
        internal string ClaimPath => Path.Combine(control, "claims", "observation-recovery.claim.json");
        internal string AckPath => Path.Combine(control, "acks", "observation-recovery.ack.json");

        internal UnityResDBFormalObservationRecovery(J journal, Func<DateTimeOffset> utc = null,
            Func<long> clock = null, long frequency = 0)
        {
            this.journal = journal;
            control = Path.Combine(Path.GetDirectoryName(journal.Root), "external-v1");
            history = Path.Combine(journal.Root, "recovery");
            this.utc = utc ?? (() => DateTimeOffset.UtcNow);
            this.clock = clock ?? (() => Stopwatch.GetTimestamp());
            this.frequency = frequency > 0 ? frequency : Stopwatch.Frequency;
        }

        private IDisposable Lock()
        {
            journal.Safe(control); Directory.CreateDirectory(control);
            var path = Path.Combine(control, "observation-recovery.lock"); journal.Safe(path);
            var timer = Stopwatch.StartNew();
            while (true)
            {
                try { return new FileStream(UnityResDBAtomicFile.GetFileSystemPath(path), FileMode.OpenOrCreate,
                    FileAccess.ReadWrite, FileShare.None); }
                catch (IOException e) when ((e.HResult & 0xffff) == 32 || (e.HResult & 0xffff) == 33)
                { if (timer.ElapsedMilliseconds >= 250) throw new RecoveryBusyException(); Thread.Sleep(5); }
            }
        }

        internal string Enqueue(string expectedEpoch)
        {
            using (Lock())
            {
                if (File.Exists(RequestPath) || File.Exists(ClaimPath)) throw Error("recovery_pending");
                var p = ReadProducer();
                if (J.S(p, "producer_epoch") != J.Uuid(expectedEpoch) ||
                    (J.S(p, "state") != "gap" && J.S(p, "state") != "observing")) throw Error("recovery_stale_epoch");
                var id = Guid.NewGuid().ToString("D"); var now = utc().ToUnixTimeMilliseconds();
                var r = Bound("request", p, id);
                r["editor_process_id"] = J.N(p, "editor_process_id");
                r["editor_process_start_unix_ms"] = J.N(p, "editor_process_start_unix_ms");
                r["created_unix_ms"] = now; r["deadline_unix_ms"] = checked(now + BudgetMilliseconds);
                journal.Save(Job(id, "request.json"), r, false);
                journal.Save(RequestPath, r, false); return id;
            }
        }

        // Preparation is read-only. Caller durably owns the exact returned request before SubmitReserved.
        internal IDictionary<string, object> PrepareReservedRequest(string commandId, string expectedEpoch)
        {
            UnityResDBReservedSubmission.PathFor(control, commandId, "attempt");
            var p = ReadProducer();
            if (J.S(p, "producer_epoch") != J.Uuid(expectedEpoch) ||
                (J.S(p, "state") != "gap" && J.S(p, "state") != "observing")) throw Error("recovery_stale_epoch");
            var r = Bound("request", p, commandId); var now = utc().ToUnixTimeMilliseconds();
            r["editor_process_id"] = J.N(p, "editor_process_id");
            r["editor_process_start_unix_ms"] = J.N(p, "editor_process_start_unix_ms");
            r["created_unix_ms"] = now; r["deadline_unix_ms"] = checked(now + BudgetMilliseconds);
            return r;
        }

        internal bool SubmitReserved(IDictionary<string, object> request, Action beforeSlot = null)
        {
            var id = J.Uuid(J.S(request, "command_id"));
            var bytes = J.Bytes(request);
            var record = UnityResDBReservedSubmission.PathFor(control, id, "attempt");
            using (Lock())
            {
                // Record binds every byte, including original times and producer identity.
                return UnityResDBReservedSubmission.Submit(Path.GetDirectoryName(Path.GetDirectoryName(journal.Root)),
                    record, RequestPath, bytes, () =>
                    {
                        journal.Save(Job(id, "request.json"), request, false);
                        var validated = ReadRequest(Job(id, "request.json"));
                        if (J.Hash(validated) != J.Hash(request)) throw Error("recovery_request_drift");
                        if (File.Exists(ClaimPath)) throw Error("recovery_pending");
                        var producer = ReadProducer();
                        if (!SameProducer(request, producer) || !Timely(request) ||
                            (J.S(producer, "state") != "gap" && J.S(producer, "state") != "observing")) throw Error("recovery_stale_epoch");
                        beforeSlot?.Invoke();
                    });
            }
        }

        // null means UNKNOWN or still pending, never unsent. Terminal is historical only.
        internal IDictionary<string, object> ObserveReserved(IDictionary<string, object> request)
        {
            var id = J.Uuid(J.S(request, "command_id"));
            UnityResDBReservedSubmission.Require(Path.GetDirectoryName(Path.GetDirectoryName(journal.Root)),
                UnityResDBReservedSubmission.PathFor(control, id, "attempt"), J.Bytes(request));
            RequireRequestCopy(request);
            var path = Job(id, "result.json"); journal.Safe(path);
            if (!File.Exists(path)) return null;
            var result = ReadResult(path); SameOperation(request, result); return result;
        }

        // Must run immediately after acquiring the Service lease, before publication recovery.
        internal bool RevokePriorGrant()
        {
            try { using (Lock())
            {
                if (File.Exists(ClaimPath)) Finish(ReadRequest(ClaimPath), "failed", "service_restarted", null);
                return true;
            } }
            catch (RecoveryBusyException) { return false; }
        }

        // True means the entire command/maintenance/worker scheduling pass must be skipped.
        internal bool ServiceStep(string launchId, long pid, long startTicks, bool idle,
            Func<string, string, bool> newEpochOnline)
        {
            try { using (Lock())
            {
                hasBusy = false;
                if (!File.Exists(ClaimPath))
                {
                    activeCommand = null;
                    if (!File.Exists(RequestPath)) return false;
                    journal.Safe(ClaimPath); Directory.CreateDirectory(Path.GetDirectoryName(ClaimPath));
                    File.Move(RequestPath, ClaimPath);
                    var request = ReadRequest(ClaimPath); var id = J.S(request, "command_id");
                    RequireRequestCopy(request);
                    if (File.Exists(Job(id, "result.json"))) { Retire(request); return true; }
                    if (!idle || OtherControlsPending()) { Finish(request, "rejected", "service_busy", null); return true; }
                    if (!Timely(request)) { Finish(request, "rejected", "request_expired", null); return true; }
                    IDictionary<string, object> p;
                    if (!ReadServiceProducer(request, null, out p)) return true;
                    if (!SameProducer(request, p) || !EditorProcessMatches(request) ||
                        (J.S(p, "state") != "gap" && J.S(p, "state") != "observing"))
                    { Finish(request, "rejected", "producer_changed", null); return true; }
                    var g = Bound("grant", request, id);
                    g["request_sha256"] = J.Hash(request); g["service_launch_id"] = J.Uuid(launchId);
                    g["service_process_id"] = Positive(pid); g["service_process_start_utc_ticks"] = Positive(startTicks);
                    g["deadline_unix_ms"] = J.N(request, "deadline_unix_ms");
                    journal.Save(Job(id, "grant.json"), g, false);
                    activeCommand = id; activeSince = clock(); return true;
                }
                var r = ReadRequest(ClaimPath); var command = J.S(r, "command_id"); RequireRequestCopy(r);
                if (File.Exists(Job(command, "result.json"))) { Retire(r); activeCommand = null; return true; }
                if (activeCommand != command) { Finish(r, "failed", "service_restarted", null); return true; }
                var grant = ReadGrant(r);
                if (J.S(grant, "service_launch_id") != launchId || J.N(grant, "service_process_id") != pid ||
                    Ticks(grant, "service_process_start_utc_ticks") != startTicks)
                { Finish(r, "failed", "service_owner_changed", null); return true; }
                if (!Timely(r) || (clock() - activeSince) / (double)frequency * 1000 >= BudgetMilliseconds)
                { Finish(r, "failed", "recovery_timeout", null); return true; }
                var donePath = Job(command, "editor-result.json");
                if (File.Exists(donePath))
                {
                    var done = ReadEditorResult(r, grant); IDictionary<string, object> p;
                    if (!ReadServiceProducer(r, done, out p)) return true;
                    if (!NewProducerMatches(r, done, p) || !EditorProcessMatches(r) ||
                        (J.S(p, "state") != "starting" && J.S(p, "state") != "observing"))
                    { Finish(r, "failed", "new_producer_unavailable", done); return true; }
                    if (newEpochOnline(J.S(done, "new_producer_epoch"), J.S(done, "new_queue_epoch")))
                        Finish(r, "baseline_required", "observation_reestablished_full_required", done);
                }
                else if (File.Exists(Job(command, "editor-attempt.json")))
                    Finish(r, "failed", "editor_commit_incomplete", null);
                return true;
            } }
            catch (RecoveryBusyException)
            {
                if (!hasBusy) { busySince = clock(); hasBusy = true; }
                if ((clock() - (activeCommand == null ? busySince : activeSince)) / (double)frequency * 1000 >= BudgetMilliseconds)
                    throw new TimeoutException("formal_recovery_coordinator_busy_timeout");
                return true;
            }
        }

        internal bool EditorStep(string sessionId, long editorPid, long editorStartMs,
            Func<IDictionary<string, object>, IDictionary<string, object>> commit)
        {
            try { using (Lock())
            {
                if (!File.Exists(ClaimPath)) return false;
                var r = ReadRequest(ClaimPath); var id = J.S(r, "command_id"); RequireRequestCopy(r);
                if (File.Exists(Job(id, "result.json")) || !File.Exists(Job(id, "grant.json")) ||
                    File.Exists(Job(id, "editor-attempt.json"))) return false;
                var grant = ReadGrant(r);
                if (!Timely(r) || J.S(r, "editor_session_id") != sessionId ||
                    J.N(r, "editor_process_id") != editorPid || J.N(r, "editor_process_start_unix_ms") != editorStartMs ||
                    !ServiceProcessMatches(grant)) return false;
                IDictionary<string, object> p;
                try { p = ReadProducer(); }
                catch (IOException error) when (ProducerContention(error)) { return false; }
                if (!SameProducer(r, p)) return false;
                // Persist consumption before any producer write. A partial commit is never retried.
                var attempt = Bound("attempt", r, id); attempt["grant_sha256"] = J.Hash(grant);
                journal.Save(Job(id, "editor-attempt.json"), attempt, false);
                journal.Save(Job(id, "old-producer.json"), p, false);
                var next = commit(p);
                var done = Bound("editor-result", r, id); done["grant_sha256"] = J.Hash(grant);
                done["new_producer_epoch"] = J.S(next, "producer_epoch");
                done["new_queue_epoch"] = J.S(next, "queue_epoch");
                if (!NewProducerMatches(r, done, next) || J.S(next, "state") != "starting") throw Error("recovery_new_identity");
                journal.Save(Job(id, "editor-result.json"), done, false); return true;
            } }
            catch (RecoveryBusyException) { return false; }
        }

        internal IDictionary<string, object> ObserveResult()
        {
            if (!File.Exists(AckPath)) return null;
            var value = UnityResDBJson.RequireObject(UnityResDBJson.Parse(journal.ReadBytes(AckPath)), "recovery result");
            // A scope transition may leave a valid prior-config receipt. It is display history only;
            // requests, grants and commits always use this journal's current configuration.
            if (J.S(value, "project_id") != journal.ProjectId || J.S(value, "instance_id") != journal.InstanceId)
                throw Error("recovery_result_owner");
            var reader = new J(Path.GetDirectoryName(Path.GetDirectoryName(journal.Root)),
                journal.ProjectId, journal.InstanceId, J.S(value, "config_hash"));
            return ReadResult(AckPath, reader);
        }

        private IDictionary<string, object> ReadProducer()
        {
            // Lock order is recovery coordinator -> journal. Release the non-reentrant
            // journal lock before commit/online callbacks, which acquire it themselves.
            using (journal.Lock()) return journal.ReadProducer();
        }

        private static bool ProducerContention(IOException error)
            => (error.HResult & 0xffff) == 32 || (error.HResult & 0xffff) == 33;

        private bool ReadServiceProducer(IDictionary<string, object> request,
            IDictionary<string, object> done, out IDictionary<string, object> producer)
        {
            try { producer = ReadProducer(); return true; }
            catch (IOException error) when (ProducerContention(error))
            {
                producer = null;
                try { Finish(request, "failed", "new_producer_unavailable", done); }
                catch (Exception terminalError)
                {
                    // A failed receipt/retirement remains owned by this operation;
                    // preserve both errors rather than replacing the initiating read.
                    throw new AggregateException("formal_recovery_producer_unavailable_terminal_incomplete:" +
                        J.S(request, "command_id"), error, terminalError);
                }
                return false;
            }
        }

        private IDictionary<string, object> ReadResult(string path, J reader = null)
        {
            var r = (reader ?? journal).Read(path, Prefix + "result-v1", J.MaximumControlBytes,
                "command_id", "outcome", "reason", "new_producer_epoch", "new_queue_epoch");
            J.Uuid(J.S(r, "command_id"));
            var outcome = J.S(r, "outcome"); var reason = J.S(r, "reason");
            if (!new[] { "failed", "rejected", "baseline_required" }.Contains(outcome) ||
                !new[] { "service_restarted", "service_busy", "request_expired", "producer_changed", "service_owner_changed",
                    "recovery_timeout", "new_producer_unavailable", "editor_commit_incomplete",
                    "observation_reestablished_full_required" }.Contains(reason)) throw Error("recovery_result");
            var hasNew = r["new_producer_epoch"] != null;
            if (hasNew != (r["new_queue_epoch"] != null) || outcome == "baseline_required" && (!hasNew ||
                reason != "observation_reestablished_full_required")) throw Error("recovery_result_identity");
            if (hasNew && (J.Uuid(J.S(r, "new_producer_epoch")) == J.S(r, "producer_epoch") ||
                J.Uuid(J.S(r, "new_queue_epoch")) == J.S(r, "queue_epoch"))) throw Error("recovery_result_identity");
            return r;
        }

        private IDictionary<string, object> ReadRequest(string path)
        {
            var r = journal.Read(path, Prefix + "request-v1", J.MaximumControlBytes,
                "command_id", "editor_process_id", "editor_process_start_unix_ms", "created_unix_ms", "deadline_unix_ms");
            J.Uuid(J.S(r, "command_id")); Positive(J.N(r, "editor_process_id")); Positive(J.N(r, "editor_process_start_unix_ms"));
            if (J.N(r, "deadline_unix_ms") - J.N(r, "created_unix_ms") != BudgetMilliseconds) throw Error("recovery_deadline");
            return r;
        }

        private IDictionary<string, object> ReadGrant(IDictionary<string, object> r)
        {
            var g = journal.Read(Job(J.S(r, "command_id"), "grant.json"), Prefix + "grant-v1", J.MaximumControlBytes,
                "command_id", "request_sha256", "service_launch_id", "service_process_id", "service_process_start_utc_ticks", "deadline_unix_ms");
            SameOperation(r, g); J.Uuid(J.S(g, "service_launch_id"));
            Positive(J.N(g, "service_process_id")); Ticks(g, "service_process_start_utc_ticks");
            if (J.S(g, "request_sha256") != J.Hash(r) || J.N(g, "deadline_unix_ms") != J.N(r, "deadline_unix_ms")) throw Error("recovery_grant");
            return g;
        }

        private IDictionary<string, object> ReadEditorResult(IDictionary<string, object> r, IDictionary<string, object> grant)
        {
            var done = journal.Read(Job(J.S(r, "command_id"), "editor-result.json"), Prefix + "editor-result-v1", J.MaximumControlBytes,
                "command_id", "grant_sha256", "new_producer_epoch", "new_queue_epoch");
            SameOperation(r, done);
            if (J.S(done, "grant_sha256") != J.Hash(grant)) throw Error("recovery_editor_result");
            return done;
        }

        private void Finish(IDictionary<string, object> r, string outcome, string reason, IDictionary<string, object> done)
        {
            var result = Bound("result", r, J.S(r, "command_id"));
            result["outcome"] = outcome; result["reason"] = reason;
            result["new_producer_epoch"] = done == null ? null : (object)J.S(done, "new_producer_epoch");
            result["new_queue_epoch"] = done == null ? null : (object)J.S(done, "new_queue_epoch");
            var path = Job(J.S(r, "command_id"), "result.json");
            if (!File.Exists(path)) journal.Save(path, result, false);
            Retire(r); activeCommand = null;
        }

        private void Retire(IDictionary<string, object> r)
        {
            var path = Job(J.S(r, "command_id"), "result.json");
            // Preserve exact immutable terminal bytes; repair only this operation's ack/claim tail.
            var result = ReadResult(path);
            SameOperation(r, result);
            if (File.Exists(AckPath))
            {
                var previous = ObserveResult();
                if (J.S(previous, "command_id") == J.S(result, "command_id"))
                { if (J.Hash(previous) != J.Hash(result)) throw Error("recovery_ack_drift"); }
                else
                {
                    var archive = Job(J.S(r, "command_id"), "previous-ack.json");
                    if (!File.Exists(archive)) journal.Save(archive, previous, false);
                    else if (!journal.ReadBytes(archive).SequenceEqual(J.Bytes(previous))) throw Error("recovery_previous_ack_drift");
                }
            }
            journal.Save(AckPath, result, true);
            RequireRequestCopy(r); journal.Safe(ClaimPath); File.Delete(ClaimPath);
        }

        private void RequireRequestCopy(IDictionary<string, object> r)
        {
            if (J.Hash(ReadRequest(Job(J.S(r, "command_id"), "request.json"))) != J.Hash(r)) throw Error("recovery_request_drift");
        }

        private bool OtherControlsPending()
        {
            foreach (var folder in new[] { Path.Combine(control, "requests"), Path.Combine(control, "claims") })
            {
                journal.Safe(folder);
                if (Directory.Exists(folder) && Directory.EnumerateFiles(folder).Any(p => p != ClaimPath)) return true;
            }
            return false;
        }

        private bool Timely(IDictionary<string, object> r)
        { var now = utc().ToUnixTimeMilliseconds(); return now >= J.N(r, "created_unix_ms") && now < J.N(r, "deadline_unix_ms"); }

        private bool ServiceProcessMatches(IDictionary<string, object> grant)
        {
            if (!ProcessMatches(J.N(grant, "service_process_id"), Ticks(grant, "service_process_start_utc_ticks"))) return false;
            var resdb = Path.GetDirectoryName(Path.GetDirectoryName(journal.Root));
            var path = Path.Combine(resdb, "service", "external-v1", "service-owner.json");
            var owner = UnityResDBJson.RequireObject(UnityResDBJson.Parse(UnityResDBOwnerSnapshot.With(path, () => journal.ReadBytes(path))), "service owner");
            return J.S(owner, "schema") == "project-service-owner-v1" &&
                J.S(owner, "projectId") == journal.ProjectId && J.S(owner, "instanceId") == journal.InstanceId &&
                J.N(owner, "processId") == J.N(grant, "service_process_id") &&
                Ticks(owner, "processStartUtcTicks") == Ticks(grant, "service_process_start_utc_ticks") &&
                J.S(owner, "launchId") == J.S(grant, "service_launch_id") && J.S(owner, "leaseState") == "active";
        }

        private static bool EditorProcessMatches(IDictionary<string, object> r)
            => ProcessMatches(J.N(r, "editor_process_id"), checked(J.N(r, "editor_process_start_unix_ms") * 10000 + 621355968000000000L), true);

        private static bool ProcessMatches(long pid, long ticks, bool millisecondPrecision = false)
        {
            try
            {
                using (var p = Process.GetProcessById(checked((int)pid)))
                { var actual = p.StartTime.ToUniversalTime().Ticks; return !p.HasExited &&
                    (millisecondPrecision ? actual / 10000 == ticks / 10000 : actual == ticks); }
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is System.ComponentModel.Win32Exception) { return false; }
        }

        private static bool SameProducer(IDictionary<string, object> r, IDictionary<string, object> p)
            => new[] { "project_id", "instance_id", "config_hash", "producer_epoch", "queue_epoch", "editor_session_id" }.All(k => J.S(r, k) == J.S(p, k)) &&
                J.N(r, "editor_process_id") == J.N(p, "editor_process_id") && J.N(r, "editor_process_start_unix_ms") == J.N(p, "editor_process_start_unix_ms");

        private static bool NewProducerMatches(IDictionary<string, object> r, IDictionary<string, object> done, IDictionary<string, object> p)
            => new[] { "project_id", "instance_id", "config_hash", "editor_session_id" }.All(k => J.S(r, k) == J.S(p, k)) &&
                J.N(r, "editor_process_id") == J.N(p, "editor_process_id") && J.N(r, "editor_process_start_unix_ms") == J.N(p, "editor_process_start_unix_ms") &&
                J.Uuid(J.S(done, "new_producer_epoch")) == J.S(p, "producer_epoch") && J.S(p, "producer_epoch") != J.S(r, "producer_epoch") &&
                J.Uuid(J.S(done, "new_queue_epoch")) == J.S(p, "queue_epoch") && J.S(p, "queue_epoch") != J.S(r, "queue_epoch");

        private static void SameOperation(IDictionary<string, object> r, IDictionary<string, object> v)
        { if (new[] { "project_id", "instance_id", "config_hash", "producer_epoch", "queue_epoch", "editor_session_id", "command_id" }.Any(k => J.S(r, k) != J.S(v, k))) throw Error("recovery_binding"); }

        private IDictionary<string, object> Bound(string kind, IDictionary<string, object> source, string command)
        { var v = journal.Bound(Prefix + kind + "-v1", J.S(source, "queue_epoch"), J.S(source, "producer_epoch"), J.S(source, "editor_session_id")); v["command_id"] = J.Uuid(command); return v; }
        internal string Job(string command, string name) { var p = Path.Combine(history, J.Uuid(command), name); journal.Safe(p); return p; }
        private static long Positive(long n) { if (n <= 0) throw Error("recovery_identity"); return n; }
        private static long Ticks(IDictionary<string, object> v, string key)
            => Positive(UnityResDBJson.RequireInteger(v, key, "formal recovery ticks"));
        private static InvalidDataException Error(string reason) => new InvalidDataException(reason);
    }
}
