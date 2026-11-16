#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace RiceWithoutIce.UnityResDB.Editor
{
    // Unity Mono can normalize Stopwatch timestamps to its own process start.
    // On Windows, persist raw host-wide QPC ticks in the mutation protocol.
    internal static class UnityResDBMutationClock
    {
        private static readonly bool Windows = Path.DirectorySeparatorChar == '\\';
        internal static long Frequency => Windows ? WindowsClock.Frequency : Stopwatch.Frequency;

        private static class WindowsClock
        {
            internal static readonly long Frequency = ReadFrequency();

            private static long ReadFrequency()
            {
                if (!QueryPerformanceFrequency(out var value) || value <= 0)
                    throw new InvalidOperationException("mutation_clock_frequency_unavailable");
                return value;
            }
        }

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryPerformanceCounter(out long value);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryPerformanceFrequency(out long value);

        internal static long Timestamp()
        {
            if (!Windows) return Stopwatch.GetTimestamp();
            if (!QueryPerformanceCounter(out var value) || value <= 0)
                throw new InvalidOperationException("mutation_clock_timestamp_unavailable");
            return value;
        }

        internal static bool IsRecent(long ended, long now, int seconds) =>
            ended > 0 && ended <= now && (now - ended) / (double)Frequency <= seconds;
    }

    // Portable producer journal; the Service links this exact source, not a second serializer.
    internal sealed class UnityResDBFormalObservationJournal
    {
        internal const long MaximumSequence = 100000;
        internal const int MaximumControlBytes = 65536;
        internal const int MaximumObservationBytes = 262144;
        internal const int MaximumMutationWindowSeconds = 30;
        // v1 records contain runtime-relative ticks and cannot be reused.
        internal const string MutationWindowSchema = "resdb-formal-mutation-window-v2";
        internal const string MutationAdmissionSchema = "resdb-formal-mutation-admission-v2";
        internal const string MutationActionSchema = "resdb-formal-mutation-action-v2";
        internal static readonly string EmptyChain = new string('0', 64);
        private readonly string resDbRoot;
        internal readonly string Root;
        internal readonly string ProjectId, InstanceId, ConfigHash;
        private long lastProducerActivity;
        private bool continuityLost;
        private string armedMutationWindowToken;

        internal UnityResDBFormalObservationJournal(string root, string projectId, string instanceId, string configHash)
        {
            resDbRoot = Path.GetFullPath(root);
            ProjectId = Uuid(projectId); InstanceId = Digest(instanceId); ConfigHash = Digest(configHash);
            Root = UnityResDBAtomicFile.RequireUnder(resDbRoot,
                Path.Combine(resDbRoot, "control", "formal-base-observation-v1"), "formal observation");
        }

        internal IDisposable Lock()
        {
            Safe(Root); Directory.CreateDirectory(UnityResDBAtomicFile.GetFileSystemPath(Root));
            var path = Path.Combine(Root, "queue.lock"); Safe(path);
            var timer = Stopwatch.StartNew();
            while (true)
            {
                try { return new FileStream(UnityResDBAtomicFile.GetFileSystemPath(path), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
                catch (IOException) { if (timer.ElapsedMilliseconds >= 250) throw; Thread.Sleep(5); }
            }
        }

        internal IDictionary<string, object> StartProducer(string sessionId, long pid, long startUnixMs)
        {
            Uuid(sessionId); if (pid <= 0 || startUnixMs <= 0) throw Invalid();
            using (Lock())
            {
                if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(Path.Combine(Root, "producer.json"))))
                    RetirePreviousMutationProtocol(ReadProducer());
                var epoch = Guid.NewGuid().ToString("D");
                var producer = Bound("resdb-formal-base-producer-v1", epoch, Guid.NewGuid().ToString("D"), sessionId);
                producer["editor_process_id"] = pid; producer["editor_process_start_unix_ms"] = startUnixMs;
                producer["heartbeat_sequence"] = 0L; producer["state"] = "starting";
                producer["updated_utc"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                producer["head_sequence"] = 0L; producer["continuity_revision"] = 0L;
                var head = Bound("resdb-formal-base-head-v1", epoch, S(producer, "producer_epoch"), sessionId);
                head["high_watermark"] = 0L; head["chain_sha256"] = EmptyChain; head["continuity_revision"] = 0L;
                Save(EpochPath(epoch, "head.json"), head, false);
                Save(Path.Combine(Root, "producer.json"), producer, true);
                lastProducerActivity = 0; continuityLost = false; armedMutationWindowToken = null;
                return producer;
            }
        }

        // Legacy ticks are never interpreted or migrated. Preserve the complete old
        // epoch under its existing owner and record retirement before replacing it.
        private void RetirePreviousMutationProtocol(IDictionary<string, object> producer)
        {
            var path = MutationWindowPath(producer);
            if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(path)))
            {
                var bytes = ReadBytes(path);
                var window = UnityResDBJson.RequireObject(UnityResDBJson.Parse(bytes), "mutation window retirement");
                if (S(window, "schema") == "resdb-formal-mutation-window-v1")
                {
                    SameProducer(producer, window); Uuid(S(window, "token"));
                    if (!bytes.SequenceEqual(Bytes(window))) throw Invalid();
                    var receiptPath = EpochPath(S(producer, "queue_epoch"), "mutation-protocol-retirement.json");
                    var digest = Hash(window);
                    if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(receiptPath)))
                    {
                        var prior = Read(receiptPath, "resdb-formal-mutation-retirement-v1", MaximumControlBytes,
                            "state", "reason", "window_sha256", "retired_utc");
                        SameProducer(producer, prior);
                        if (S(prior, "state") != "retired" || S(prior, "reason") != "clock_protocol_superseded" ||
                            S(prior, "window_sha256") != digest) throw Invalid();
                    }
                    else
                    {
                        var receipt = Bound("resdb-formal-mutation-retirement-v1", S(producer, "queue_epoch"),
                            S(producer, "producer_epoch"), S(producer, "editor_session_id"));
                        receipt["state"] = "retired"; receipt["reason"] = "clock_protocol_superseded";
                        receipt["window_sha256"] = digest;
                        receipt["retired_utc"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                        Save(receiptPath, receipt, false);
                    }
                    return;
                }
            }
            RetireMutationAttempt(producer, "failed", "producer_epoch_retired");
        }

        internal void Heartbeat(string producerEpoch, string state = "observing", Action<string> trace = null)
        {
            if (state != "observing" && state != "gap" && state != "closing") throw Invalid();
            Trace(trace, "journal_lock_enter");
            using (Lock())
            {
                Trace(trace, "journal_lock_complete");
                Trace(trace, "producer_read_enter");
                var p = ReadProducer();
                Trace(trace, "producer_read_complete");
                if (S(p, "producer_epoch") != Uuid(producerEpoch)) throw Invalid();
                var priorState = S(p, "state");
                var now = Stopwatch.GetTimestamp();
                var timely = lastProducerActivity != 0 && (now - lastProducerActivity) / (double)Stopwatch.Frequency <= 5;
                // Startup callbacks may precede Editor updates. Require two timely ticks before
                // claiming continuity; a late startup tick restarts this handshake, not a lease.
                if (priorState == "starting" && state == "observing") state = timely ? "observing" : "starting";
                else if (priorState == "observing" && !timely) continuityLost = true;
                if (continuityLost && state != "closing") state = "gap";
                if (S(p, "state") == "gap" && state != "closing") state = "gap";
                var window = ReadMutationWindow(p);
                if (window != null && S(window, "state") == "open" &&
                    (state == "gap" || state == "closing" || !IsMutationWindowTimely(window)))
                    FinishMutationWindow(p, window, state == "observing" ? "expired" : "failed", "producer_" + state);
                Trace(trace, "head_validation_enter");
                var head = ValidateHead(p);
                Trace(trace, "head_validation_complete");
                if (S(p, "state") != state)
                {
                    head["continuity_revision"] = checked(N(head, "continuity_revision") + 1);
                    Trace(trace, "head_save_enter");
                    Save(EpochPath(S(p, "queue_epoch"), "head.json"), head, true);
                    Trace(trace, "head_save_complete");
                }
                p["state"] = state;
                p["heartbeat_sequence"] = checked(N(p, "heartbeat_sequence") + 1);
                p["updated_utc"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                p["head_sequence"] = N(head, "high_watermark");
                p["continuity_revision"] = N(head, "continuity_revision");
                Trace(trace, "producer_save_enter");
                Save(Path.Combine(Root, "producer.json"), p, true);
                lastProducerActivity = Stopwatch.GetTimestamp();
                Trace(trace, "producer_save_complete");
                if (trace != null) Trace(trace, "heartbeat_saved:" + state + ":" + N(p, "heartbeat_sequence").ToString(CultureInfo.InvariantCulture));
            }
        }

        private static void Trace(Action<string> trace, string stage)
        { if (trace != null) { try { trace(stage); } catch { } } }

        internal long Append(string producerEpoch, string[] imported, string[] deleted, string[] movedTo, string[] movedFrom,
            Func<string, string> mutationWindowGuidResolver = null)
        {
            if (imported == null || deleted == null || movedTo == null || movedFrom == null ||
                movedTo.Length != movedFrom.Length || (long)imported.Length + deleted.Length + movedTo.Length > 4096) throw Invalid();
            var imports = CanonicalPaths(imported); var deletes = CanonicalPaths(deleted);
            var moves = new SortedDictionary<string, object>(StringComparer.Ordinal);
            for (var i = 0; i < movedTo.Length; i++)
            {
                var from = Logical(movedFrom[i]); var to = Logical(movedTo[i]); if (from == to) throw Invalid();
                var move = new Dictionary<string, object> { ["from_path"] = from, ["to_path"] = to };
                moves.Add(from + "\n" + to, move);
            }
            if (imports.Length + deletes.Length + moves.Count == 0) return 0;
            using (Lock())
            {
                var p = ReadProducer();
                var state = S(p, "state");
                var stale = state == "observing" && !ProducerActivityTimely();
                var mutationWindow = MatchMutationWindow(p, imports, deletes, movedTo, movedFrom,
                    stale, mutationWindowGuidResolver);
                if (continuityLost || (state != "starting" && state != "observing") || stale && mutationWindow == null)
                { continuityLost = true; throw Invalid(); }
                if (S(p, "producer_epoch") != Uuid(producerEpoch) || (state != "starting" && state != "observing")) throw Invalid();
                var head = ValidateHead(p); var high = N(head, "high_watermark");
                if (high >= MaximumSequence) throw Invalid();
                var observation = Bound("resdb-formal-base-observation-v1", S(p, "queue_epoch"), producerEpoch, S(p, "editor_session_id"));
                observation["sequence"] = high + 1;
                observation["imported"] = imports.Cast<object>().ToArray(); observation["deleted"] = deletes.Cast<object>().ToArray();
                observation["moved"] = moves.Values.ToArray();
                var bytes = Bytes(observation); if (bytes.Length > MaximumObservationBytes) throw Invalid();
                var path = ObservationPath(S(p, "queue_epoch"), high + 1);
                // Reserve before any queue write. A crash or a failed commit leaves a terminal,
                // attributable record, never an open token which another append could reuse.
                if (mutationWindow != null)
                {
                    mutationWindow["observation_sequence"] = high + 1;
                    continuityLost = true;
                    FinishMutationWindow(p, mutationWindow, "failed", "append_not_committed", retire: false);
                }
                SaveBytes(path, bytes, false);
                head["high_watermark"] = high + 1;
                head["chain_sha256"] = Chain(S(head, "chain_sha256"), bytes);
                Save(EpochPath(S(p, "queue_epoch"), "head.json"), head, true);
                p["head_sequence"] = high + 1;
                p["heartbeat_sequence"] = checked(N(p, "heartbeat_sequence") + 1);
                p["updated_utc"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                Save(Path.Combine(Root, "producer.json"), p, true);
                if (mutationWindow != null)
                {
                    FinishMutationWindow(p, mutationWindow, "consumed", "target_callback_committed");
                    lastProducerActivity = Stopwatch.GetTimestamp();
                    continuityLost = false;
                }
                return high + 1;
            }
        }

        internal string OpenMutationWindow(
            string producerEpoch, string editorSessionId, string resourceGuid,
            string logicalPath, string resourceType, TimeSpan duration)
        {
            if (duration <= TimeSpan.Zero || duration > TimeSpan.FromSeconds(MaximumMutationWindowSeconds))
                throw Invalid();
            RequireGuid(resourceGuid); RequireMutationTarget(logicalPath, resourceType);
            using (Lock())
            {
                var producer = ReadProducer();
                if (S(producer, "producer_epoch") != Uuid(producerEpoch) ||
                    S(producer, "editor_session_id") != Uuid(editorSessionId) ||
                    S(producer, "state") != "observing" || continuityLost || !ProducerActivityTimely())
                    throw new InvalidDataException("mutation_window_producer_not_live");
                RequireCurrentProducerProcess(producer);
                var head = ValidateHead(producer);
                var existing = ReadMutationWindow(producer);
                if (existing != null && S(existing, "state") == "open")
                    throw new InvalidDataException("mutation_window_already_open");
                var token = Guid.NewGuid().ToString("D");
                var opened = DateTimeOffset.UtcNow;
                var ticks = UnityResDBMutationClock.Timestamp();
                var window = Bound(MutationWindowSchema, S(producer, "queue_epoch"), producerEpoch, editorSessionId);
                window["token"] = token; window["owner"] = "editor-ai"; window["resource_guid"] = resourceGuid;
                window["logical_path"] = logicalPath; window["resource_type"] = resourceType;
                window["opened_utc"] = opened.ToString("O", CultureInfo.InvariantCulture);
                window["expires_utc"] = opened.Add(duration).ToString("O", CultureInfo.InvariantCulture);
                window["opened_monotonic"] = ticks;
                window["expires_monotonic"] = checked(ticks + (long)(duration.TotalSeconds * UnityResDBMutationClock.Frequency));
                window["clock_frequency"] = UnityResDBMutationClock.Frequency;
                window["editor_process_id"] = N(producer, "editor_process_id");
                window["editor_process_start_unix_ms"] = N(producer, "editor_process_start_unix_ms");
                window["opened_heartbeat_sequence"] = N(producer, "heartbeat_sequence");
                window["opened_head_sequence"] = N(head, "high_watermark");
                window["observation_sequence"] = 0L;
                window["state"] = "open"; window["reason"] = "explicit_target_edit";
                window["consumed_utc"] = null; window["ended_monotonic"] = 0L;
                Save(MutationWindowPath(producer), window, existing != null);
                armedMutationWindowToken = token;
                return token;
            }
        }

        private bool ProducerActivityTimely()
        {
            var now = Stopwatch.GetTimestamp();
            return lastProducerActivity != 0 && now >= lastProducerActivity &&
                (now - lastProducerActivity) / (double)Stopwatch.Frequency <= 5;
        }

        private static void RequireCurrentProducerProcess(IDictionary<string, object> producer)
        {
            using (var process = Process.GetCurrentProcess())
            {
                if (N(producer, "editor_process_id") != process.Id ||
                    N(producer, "editor_process_start_unix_ms") !=
                    new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds())
                    throw new InvalidDataException("mutation_window_process_mismatch");
            }
        }

        // Called with the queue lock held, after Capture normalized .meta callbacks.
        private IDictionary<string, object> MatchMutationWindow(
            IDictionary<string, object> producer, string[] imported, string[] deleted,
            string[] movedTo, string[] movedFrom, bool stale, Func<string, string> guidResolver)
        {
            var window = ReadMutationWindow(producer);
            if (window == null || S(window, "state") != "open") return null;
            var target = S(window, "logical_path");
            var containsTarget = imported.Concat(deleted).Concat(movedTo).Concat(movedFrom)
                .Contains(target, StringComparer.Ordinal);
            if (!containsTarget && !stale) return null; // ordinary unrelated fresh callback
            try
            {
                if (S(window, "token") != armedMutationWindowToken || !IsMutationWindowTimely(window))
                    throw new InvalidDataException("mutation_window_expired_or_unowned");
                RequireCurrentProducerProcess(producer);
                if (imported.Length != 1 || imported[0] != target || deleted.Length != 0 ||
                    movedTo.Length != 0 || movedFrom.Length != 0 ||
                    N(producer, "head_sequence") != N(window, "opened_head_sequence"))
                    throw new InvalidDataException("mutation_window_target_batch_mismatch");
                if (guidResolver == null || guidResolver(target) != S(window, "resource_guid"))
                    throw new InvalidDataException("mutation_window_guid_mismatch");
                return window;
            }
            catch (Exception error)
            {
                continuityLost = true;
                try { FinishMutationWindow(producer, window, IsMutationWindowTimely(window) ? "failed" : "expired", error.Message); }
                catch (Exception cleanup) { error.Data["mutation_window_terminal_failure"] = cleanup.ToString(); }
                throw;
            }
        }

        private void FinishMutationWindow(IDictionary<string, object> producer,
            IDictionary<string, object> window, string state, string reason, bool retire = true)
        {
            armedMutationWindowToken = null;
            if (state == "consumed" && !IsMutationWindowTimely(window)) throw Invalid();
            window["state"] = state; window["reason"] = reason;
            window["consumed_utc"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            window["ended_monotonic"] = UnityResDBMutationClock.Timestamp();
            Save(MutationWindowPath(producer), window, true);
            if (state != "consumed" && retire) RetireMutationAttempt(producer, state, reason);
        }

        // Shared with the Service. It must hold the queue lock and independently admit
        // an open window while its ordinary producer lease is still healthy.
        internal IDictionary<string, object> ReadMutationWindow(IDictionary<string, object> producer)
        {
            var path = MutationWindowPath(producer); Safe(path);
            if (!File.Exists(UnityResDBAtomicFile.GetFileSystemPath(path))) return null;
            var value = Read(path, MutationWindowSchema, MaximumControlBytes,
                "token", "owner", "resource_guid", "logical_path", "resource_type", "opened_utc", "expires_utc", "state", "consumed_utc",
                "opened_monotonic", "expires_monotonic", "clock_frequency", "editor_process_id", "editor_process_start_unix_ms",
                "opened_heartbeat_sequence", "opened_head_sequence", "observation_sequence", "ended_monotonic", "reason");
            SameProducer(producer, value); Uuid(S(value, "token"));
            if (S(value, "owner") != "editor-ai") throw Invalid();
            RequireGuid(S(value, "resource_guid"));
            RequireMutationTarget(S(value, "logical_path"), S(value, "resource_type"));
            var opened = N(value, "opened_monotonic"); var expires = N(value, "expires_monotonic");
            if (N(value, "clock_frequency") != UnityResDBMutationClock.Frequency || opened == 0 || expires <= opened ||
                (expires - opened) / (double)UnityResDBMutationClock.Frequency > MaximumMutationWindowSeconds ||
                N(value, "editor_process_id") != N(producer, "editor_process_id") ||
                N(value, "editor_process_start_unix_ms") != N(producer, "editor_process_start_unix_ms") ||
                N(value, "opened_heartbeat_sequence") > N(producer, "heartbeat_sequence") ||
                N(value, "opened_head_sequence") > N(producer, "head_sequence") ||
                !DateTimeOffset.TryParseExact(S(value, "opened_utc"), "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out var openedUtc) ||
                !DateTimeOffset.TryParseExact(S(value, "expires_utc"), "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out var expiresUtc) ||
                expiresUtc <= openedUtc || (expiresUtc - openedUtc).TotalSeconds > MaximumMutationWindowSeconds) throw Invalid();
            var state = S(value, "state");
            if (state != "open" && state != "consumed" && state != "expired" && state != "failed") throw Invalid();
            var ended = N(value, "ended_monotonic");
            if (state == "open" && (ended != 0 || value["consumed_utc"] != null || N(value, "observation_sequence") != 0)) throw Invalid();
            if (state != "open" && (ended < opened ||
                !DateTimeOffset.TryParseExact(S(value, "consumed_utc"), "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))) throw Invalid();
            if (state == "consumed" && (ended >= expires || N(value, "observation_sequence") != N(value, "opened_head_sequence") + 1 ||
                S(value, "reason") != "target_callback_committed")) throw Invalid();
            return value;
        }

        internal static bool IsMutationWindowTimely(IDictionary<string, object> window)
        {
            var now = UnityResDBMutationClock.Timestamp();
            return now >= N(window, "opened_monotonic") && now < N(window, "expires_monotonic") &&
                DateTimeOffset.ParseExact(S(window, "expires_utc"), "O", CultureInfo.InvariantCulture) > DateTimeOffset.UtcNow;
        }

        // Stable digest of the arm contract. Terminal fields are deliberately excluded so
        // the Service and the Editor can bind the same arm before and after the callback.
        internal static string MutationWindowArmDigest(IDictionary<string, object> window)
        {
            var value = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (var pair in window)
                if (!new[] { "state", "reason", "observation_sequence", "consumed_utc", "ended_monotonic" }.Contains(pair.Key))
                    value[pair.Key] = pair.Value;
            return Hash(value);
        }

        internal string MutationAdmissionPath(IDictionary<string, object> producer)
            => EpochPath(S(producer, "queue_epoch"), Path.Combine("mutation-admissions",
                Uuid(S(ReadMutationWindow(producer), "token")) + ".json"));

        internal string MutationActionPath(IDictionary<string, object> producer, string actionId)
        {
            Uuid(actionId);
            return EpochPath(S(producer, "queue_epoch"), Path.Combine("mutation-actions", actionId + ".json"));
        }

        // Called by the Service while the established queue lock is held. A durable
        // admission is the only proof an Editor adapter may use for an AI edit.
        internal IDictionary<string, object> AdmitMutationWindow(IDictionary<string, object> producer,
            IDictionary<string, object> window)
        {
            if (S(window, "state") != "open" || !IsMutationWindowTimely(window)) throw Invalid();
            var path = MutationAdmissionPath(producer);
            if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(path)))
            {
                var existing = ReadMutationAdmission(producer);
                if (S(existing, "state") == "admitted" &&
                    S(existing, "arm_sha256") == MutationWindowArmDigest(window)) return existing;
                throw Invalid();
            }
            using (var process = Process.GetCurrentProcess())
            {
                var now = UnityResDBMutationClock.Timestamp();
                if (now >= N(window, "expires_monotonic")) throw Invalid();
                var admission = Bound(MutationAdmissionSchema, S(producer, "queue_epoch"),
                    S(producer, "producer_epoch"), S(producer, "editor_session_id"));
                admission["token"] = S(window, "token"); admission["owner"] = S(window, "owner");
                admission["arm_sha256"] = MutationWindowArmDigest(window);
                admission["resource_guid"] = S(window, "resource_guid");
                admission["logical_path"] = S(window, "logical_path"); admission["resource_type"] = S(window, "resource_type");
                admission["opened_head_sequence"] = N(window, "opened_head_sequence");
                admission["opened_heartbeat_sequence"] = N(window, "opened_heartbeat_sequence");
                admission["editor_process_id"] = N(window, "editor_process_id");
                admission["editor_process_start_unix_ms"] = N(window, "editor_process_start_unix_ms");
                admission["service_process_id"] = (long)process.Id;
                admission["service_process_start_unix_ms"] = new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds();
                admission["admitted_utc"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                admission["expires_utc"] = S(window, "expires_utc"); admission["admitted_monotonic"] = now;
                admission["expires_monotonic"] = N(window, "expires_monotonic");
                admission["state"] = "admitted"; admission["reason"] = "service_healthy_window_admitted";
                admission["terminal_utc"] = ""; admission["terminal_monotonic"] = 0L;
                Save(path, admission, false); return admission;
            }
        }

        internal IDictionary<string, object> ReadMutationAdmission(IDictionary<string, object> producer)
        {
            var path = MutationAdmissionPath(producer); Safe(path);
            var value = Read(path, MutationAdmissionSchema, MaximumControlBytes,
                "token", "owner", "arm_sha256", "resource_guid", "logical_path", "resource_type",
                "opened_head_sequence", "opened_heartbeat_sequence", "editor_process_id", "editor_process_start_unix_ms",
                "service_process_id", "service_process_start_unix_ms", "admitted_utc", "expires_utc", "admitted_monotonic",
                "expires_monotonic", "state", "reason", "terminal_utc", "terminal_monotonic");
            SameProducer(producer, value);
            Uuid(S(value, "token")); Digest(S(value, "arm_sha256")); RequireGuid(S(value, "resource_guid"));
            RequireMutationTarget(S(value, "logical_path"), S(value, "resource_type"));
            if (S(value, "owner") != "editor-ai" || N(value, "editor_process_id") <= 0 || N(value, "service_process_id") <= 0 ||
                N(value, "opened_head_sequence") > MaximumSequence || N(value, "opened_heartbeat_sequence") > MaximumSequence ||
                N(value, "expires_monotonic") <= N(value, "admitted_monotonic") ||
                !DateTimeOffset.TryParseExact(S(value, "admitted_utc"), "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) ||
                !DateTimeOffset.TryParseExact(S(value, "expires_utc"), "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) throw Invalid();
            var state = S(value, "state");
            if (state != "admitted" && state != "consumed" && state != "failed" && state != "expired") throw Invalid();
            if (state == "admitted" && (S(value, "terminal_utc") != "" || N(value, "terminal_monotonic") != 0)) throw Invalid();
            if (state != "admitted" && (N(value, "terminal_monotonic") < N(value, "admitted_monotonic") ||
                !DateTimeOffset.TryParseExact(S(value, "terminal_utc"), "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))) throw Invalid();
            return value;
        }

        internal static void RequireMutationAdmission(IDictionary<string, object> producer,
            IDictionary<string, object> window, IDictionary<string, object> admission,
            string expectedToken, string expectedArmSha256, bool requireOpen)
        {
            if (producer == null || window == null || admission == null) throw Invalid();
            SameProducer(producer, admission);
            SameProducer(producer, window);
            if (S(admission, "state") != "admitted" || S(admission, "token") != expectedToken ||
                S(window, "token") != expectedToken || S(admission, "arm_sha256") != expectedArmSha256 ||
                S(admission, "arm_sha256") != MutationWindowArmDigest(window) || S(admission, "owner") != "editor-ai" ||
                S(admission, "resource_guid") != S(window, "resource_guid") ||
                S(admission, "logical_path") != S(window, "logical_path") ||
                S(admission, "resource_type") != S(window, "resource_type") ||
                S(producer, "state") != "observing" ||
                N(producer, "head_sequence") != N(window, "opened_head_sequence") ||
                N(admission, "editor_process_id") != N(producer, "editor_process_id") ||
                N(admission, "editor_process_start_unix_ms") != N(producer, "editor_process_start_unix_ms") ||
                (requireOpen && (S(window, "state") != "open" || !IsMutationWindowTimely(window)))) throw Invalid();
        }

        internal void FinishMutationAdmission(IDictionary<string, object> producer, IDictionary<string, object> window,
            string state, string reason)
        {
            if (state != "consumed" && state != "failed" && state != "expired") throw Invalid();
            var admission = ReadMutationAdmission(producer);
            if (S(admission, "arm_sha256") != MutationWindowArmDigest(window) || S(admission, "token") != S(window, "token")) throw Invalid();
            if (S(admission, "state") != "admitted") return;
            admission["state"] = state; admission["reason"] = reason;
            admission["terminal_utc"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            admission["terminal_monotonic"] = UnityResDBMutationClock.Timestamp();
            Save(MutationAdmissionPath(producer), admission, true);
        }

        internal IDictionary<string, object> BeginMutationAction(IDictionary<string, object> producer,
            IDictionary<string, object> admission, string actionId, string expectedSourceSha256, string property,
            long startedMonotonic)
        {
            Digest(expectedSourceSha256); Uuid(actionId); if (string.IsNullOrWhiteSpace(property) || property.Length > 200) throw Invalid();
            var window = ReadMutationWindow(producer);
            var currentAdmission = ReadMutationAdmission(producer);
            RequireMutationAdmission(producer, window, currentAdmission, S(admission, "token"), S(admission, "arm_sha256"), true);
            if (Hash(currentAdmission) != Hash(admission) || actionId != S(admission, "token") ||
                startedMonotonic < N(admission, "admitted_monotonic") || startedMonotonic >= N(admission, "expires_monotonic")) throw Invalid();
            var action = Bound(MutationActionSchema, S(producer, "queue_epoch"), S(producer, "producer_epoch"), S(producer, "editor_session_id"));
            action["action_id"] = actionId; action["token"] = S(admission, "token"); action["arm_sha256"] = S(admission, "arm_sha256");
            action["owner"] = S(admission, "owner"); action["resource_guid"] = S(admission, "resource_guid");
            action["logical_path"] = S(admission, "logical_path"); action["resource_type"] = S(admission, "resource_type");
            action["property"] = property; action["expected_source_sha256"] = expectedSourceSha256; action["started_monotonic"] = startedMonotonic;
            action["expires_utc"] = S(admission, "expires_utc"); action["expires_monotonic"] = N(admission, "expires_monotonic");
            action["state"] = "started"; action["reason"] = "adapter_edit_started"; action["terminal_utc"] = ""; action["terminal_monotonic"] = 0L;
            Save(MutationActionPath(producer, actionId), action, false); return action;
        }

        internal void FinishMutationAction(IDictionary<string, object> producer, IDictionary<string, object> action,
            string state, string reason)
        {
            if (state != "completed" && state != "failed") throw Invalid();
            SameProducer(producer, action);
            var path = MutationActionPath(producer, S(action, "action_id"));
            var current = ReadMutationAction(producer, S(action, "action_id"));
            if (S(current, "state") != "started" || Hash(current) != Hash(action)) throw Invalid();
            action["state"] = state; action["reason"] = reason; action["terminal_utc"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            action["terminal_monotonic"] = UnityResDBMutationClock.Timestamp(); Save(path, action, true);
        }

        internal IDictionary<string, object> ReadMutationAction(IDictionary<string, object> producer, string actionId)
        {
            var value = Read(MutationActionPath(producer, actionId), MutationActionSchema, MaximumControlBytes,
                "action_id", "token", "arm_sha256", "owner", "resource_guid", "logical_path", "resource_type",
                "property", "expected_source_sha256", "started_monotonic", "expires_utc", "expires_monotonic",
                "state", "reason", "terminal_utc", "terminal_monotonic");
            SameProducer(producer, value);
            if (S(value, "action_id") != Uuid(actionId) || S(value, "token") != actionId || S(value, "owner") != "editor-ai") throw Invalid();
            return value;
        }

        // Called under the queue lock. An abandoned action has a persistent owner,
        // original epoch and deadline, and is terminalized on close/gap/expiry.
        internal void RetireMutationAttempt(IDictionary<string, object> producer, string state, string reason)
        {
            var window = ReadMutationWindow(producer);
            if (window == null || !File.Exists(UnityResDBAtomicFile.GetFileSystemPath(MutationAdmissionPath(producer)))) return;
            var admission = ReadMutationAdmission(producer);
            if (S(admission, "state") == "admitted") FinishMutationAdmission(producer, window, state, reason);
            var actionPath = MutationActionPath(producer, S(admission, "token"));
            if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(actionPath)))
            {
                var action = ReadMutationAction(producer, S(admission, "token"));
                if (S(action, "state") == "started") FinishMutationAction(producer, action, "failed", reason);
            }
        }

        private string MutationWindowPath(IDictionary<string, object> producer)
            => EpochPath(S(producer, "queue_epoch"), "mutation-window.json");

        private static void RequireMutationTarget(string path, string type)
        {
            Logical(path); RequireResourceType(type);
            if (!path.EndsWith(type == "Material" ? ".mat" : ".anim", StringComparison.OrdinalIgnoreCase)) throw Invalid();
        }

        private static string RequireGuid(string value)
        {
            if (value == null || value.Length != 32 || value.Any(c =>
                    !((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')))) throw Invalid();
            return value;
        }

        private static string RequireResourceType(string value)
        {
            if (value != "Material" && value != "Animation") throw Invalid();
            return value;
        }

        internal IDictionary<string, object> ReadProducer()
        {
            var p = Read(Path.Combine(Root, "producer.json"), "resdb-formal-base-producer-v1", MaximumControlBytes,
                "editor_process_id", "editor_process_start_unix_ms", "heartbeat_sequence", "state", "updated_utc", "head_sequence", "continuity_revision");
            if (N(p, "editor_process_id") <= 0 || N(p, "editor_process_start_unix_ms") <= 0 ||
                !new[] { "starting", "observing", "gap", "closing" }.Contains(S(p, "state")) ||
                !DateTimeOffset.TryParseExact(S(p, "updated_utc"), "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) throw Invalid();
            N(p, "heartbeat_sequence"); N(p, "head_sequence"); N(p, "continuity_revision");
            return p;
        }

        internal IDictionary<string, object> ValidateHead(IDictionary<string, object> producer, Action check = null)
        {
            var epoch = S(producer, "queue_epoch");
            var h = Read(EpochPath(epoch, "head.json"), "resdb-formal-base-head-v1", MaximumControlBytes,
                "high_watermark", "chain_sha256", "continuity_revision");
            SameProducer(producer, h); var high = N(h, "high_watermark");
            if (high > MaximumSequence || N(h, "continuity_revision") != N(producer, "continuity_revision") ||
                high != N(producer, "head_sequence")) throw Invalid();
            var chain = EmptyChain;
            for (long i = 1; i <= high; i++)
            {
                check?.Invoke();
                var path = ObservationPath(epoch, i);
                check?.Invoke(); var observation = Read(path, "resdb-formal-base-observation-v1", MaximumObservationBytes,
                    "sequence", "imported", "deleted", "moved");
                SameProducer(producer, observation);
                if (N(observation, "sequence") != i) throw Invalid();
                ValidateObservation(observation);
                chain = Chain(chain, Bytes(observation));
            }
            if (chain != Digest(S(h, "chain_sha256"))) throw Invalid();
            var observations = EpochPath(epoch, "observations");
            if (Directory.Exists(observations) && Directory.EnumerateFileSystemEntries(observations).Any(f =>
            {
                check?.Invoke(); return !long.TryParse(Path.GetFileNameWithoutExtension(f), NumberStyles.None, CultureInfo.InvariantCulture, out var seq) ||
                    seq < 1 || seq > high || Path.GetFileName(f) != seq.ToString("D20", CultureInfo.InvariantCulture) + ".json";
            })) throw Invalid();
            return h;
        }

        private static void ValidateObservation(IDictionary<string, object> v)
        {
            var imported = UnityResDBJson.RequireStringArray(v, "imported", "observation");
            var deleted = UnityResDBJson.RequireStringArray(v, "deleted", "observation");
            var moved = UnityResDBJson.RequireArray(v["moved"], "moved");
            if (imported.Length + deleted.Length + moved.Count > 4096 ||
                !imported.SequenceEqual(CanonicalPaths(imported)) || !deleted.SequenceEqual(CanonicalPaths(deleted))) throw Invalid();
            var previous = "";
            foreach (var item in moved)
            {
                var move = UnityResDBJson.RequireObject(item, "move");
                UnityResDBJson.RequireExactMembers(move, "move", "from_path", "to_path");
                var from = Logical(S(move, "from_path")); var to = Logical(S(move, "to_path"));
                var key = from + "\n" + to;
                if (from == to || StringComparer.Ordinal.Compare(previous, key) >= 0) throw Invalid();
                previous = key;
            }
        }

        internal IDictionary<string, object> Bound(string schema, string queueEpoch, string producerEpoch, string sessionId)
            => new Dictionary<string, object>(StringComparer.Ordinal) { ["schema"] = schema, ["project_id"] = ProjectId,
                ["instance_id"] = InstanceId, ["config_hash"] = ConfigHash, ["queue_epoch"] = Uuid(queueEpoch),
                ["producer_epoch"] = Uuid(producerEpoch), ["editor_session_id"] = Uuid(sessionId) };

        internal IDictionary<string, object> Read(string path, string schema, int limit, params string[] fields)
        {
            var bytes = ReadBytes(path, limit); var v = UnityResDBJson.RequireObject(UnityResDBJson.Parse(bytes), schema);
            UnityResDBJson.RequireExactMembers(v, schema, new[] { "schema", "project_id", "instance_id", "config_hash",
                "queue_epoch", "producer_epoch", "editor_session_id" }.Concat(fields).ToArray());
            if (!bytes.SequenceEqual(Bytes(v)) || S(v, "schema") != schema || S(v, "project_id") != ProjectId ||
                S(v, "instance_id") != InstanceId || S(v, "config_hash") != ConfigHash) throw Invalid();
            Uuid(S(v, "queue_epoch")); Uuid(S(v, "producer_epoch")); Uuid(S(v, "editor_session_id"));
            return v;
        }

        internal byte[] ReadBytes(string path, int limit = MaximumControlBytes, Action check = null)
        {
            Safe(path); using (var stream = new FileStream(UnityResDBAtomicFile.GetFileSystemPath(path), FileMode.Open,
                FileAccess.Read, FileShare.Read | FileShare.Delete))
            {
                if (stream.Length <= 0 || stream.Length > limit) throw Invalid();
                var bytes = new byte[(int)stream.Length]; var offset = 0;
                while (offset < bytes.Length) { check?.Invoke(); var n = stream.Read(bytes, offset, Math.Min(4096, bytes.Length - offset)); if (n == 0) throw Invalid(); offset += n; }
                if (stream.ReadByte() != -1) throw Invalid(); return bytes;
            }
        }

        internal void Save(string path, IDictionary<string, object> value, bool replace) => SaveBytes(path, Bytes(value), replace);
        private void SaveBytes(string path, byte[] bytes, bool replace)
        {
            Safe(path); Directory.CreateDirectory(UnityResDBAtomicFile.GetFileSystemPath(Path.GetDirectoryName(path)));
            if (replace && File.Exists(UnityResDBAtomicFile.GetFileSystemPath(path))) UnityResDBAtomicFile.Replace(resDbRoot, path, bytes);
            else UnityResDBAtomicFile.WriteNew(resDbRoot, path, bytes);
        }
        internal string EpochPath(string epoch, string file) => Path.Combine(Root, "epochs", Uuid(epoch), file);
        internal string ObservationPath(string epoch, long sequence) => EpochPath(epoch,
            Path.Combine("observations", sequence.ToString("D20", CultureInfo.InvariantCulture) + ".json"));
        internal void Safe(string path) => UnityResDBAtomicFile.RequireNoReparsePointsBelow(
            UnityResDBAtomicFile.RequireUnder(resDbRoot, path, "formal observation"), resDbRoot, "formal observation");
        internal static byte[] Bytes(IDictionary<string, object> value) => UnityResDBJson.Serialize(value, true);
        internal static string Hash(IDictionary<string, object> value) => UnityResDBJson.Sha256Hex(Bytes(value));
        internal static string Chain(string previous, byte[] bytes) => UnityResDBJson.Sha256Hex(
            Encoding.UTF8.GetBytes(Digest(previous) + ":" + UnityResDBJson.Sha256Hex(bytes)));
        internal static string S(IDictionary<string, object> v, string key) => UnityResDBJson.RequireString(v, key, "formal observation");
        internal static long N(IDictionary<string, object> v, string key)
        {
            var n = UnityResDBJson.RequireInteger(v, key, "formal observation");
            if (n < 0 || n > 9007199254740991L) throw Invalid(); return n;
        }
        internal static string Uuid(string value)
        {
            if (!Guid.TryParseExact(value, "D", out var id) || id.ToString("D") != value || value[14] != '4' ||
                "89ab".IndexOf(value[19]) < 0) throw Invalid(); return value;
        }
        internal static string Digest(string value)
        {
            if (value == null || value.Length != 64 || value.Any(c => !(c >= '0' && c <= '9' || c >= 'a' && c <= 'f'))) throw Invalid();
            return value;
        }
        internal static void SameProducer(IDictionary<string, object> a, IDictionary<string, object> b)
        {
            foreach (var key in new[] { "project_id", "instance_id", "config_hash", "queue_epoch", "producer_epoch", "editor_session_id" })
                if (S(a, key) != S(b, key)) throw Invalid();
        }
        internal static string Logical(string path)
        {
            if (string.IsNullOrEmpty(path) || path != path.Normalize(NormalizationForm.FormC) || path.Contains('\\') ||
                !(path.StartsWith("Assets/", StringComparison.Ordinal) || path.StartsWith("Packages/", StringComparison.Ordinal)) || path.Split('/').Any(s => s == "" || s == "." || s == "..") ||
                path.Contains(':') || path.Length > 4096 || path.Any(char.IsControl)) throw Invalid(); return path;
        }
        private static string[] CanonicalPaths(IEnumerable<string> values) => values.Select(Logical).Distinct(StringComparer.Ordinal).OrderBy(p => p, StringComparer.Ordinal).ToArray();
        internal static InvalidDataException Invalid() => new InvalidDataException("formal_base_observation_invalid");
    }
}
