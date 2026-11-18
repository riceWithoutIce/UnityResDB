#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RiceWithoutIce.UnityResDB.Editor
{
    // Optional scheduling evidence only. Never a status/freshness or downtime authority.
    internal sealed class UnityResDBEditorReadiness
    {
        internal const string Schema = "resdb-editor-readiness-v1";
        internal static readonly string[] BindingKeys = { "project_id", "instance_id", "config_hash", "package_version", "session_id", "editor_process_id", "editor_process_start_unix_ms", "capture_session_id", "producer_epoch", "queue_epoch" };
        private static readonly string[] Keys = BindingKeys.Concat(new[] { "schema", "sequence", "activity_revision", "producer_mono_ms", "producer_utc_ms", "lifecycle", "compiling", "importing", "playing", "testing", "test_provider", "capture" }).ToArray();
        private readonly IDictionary<string, object> values;
        internal UnityResDBEditorReadiness(IDictionary<string, object> input)
        {
            values = new Dictionary<string, object>(input, StringComparer.Ordinal);
            UnityResDBJson.RequireExactMembers(values, Schema, Keys);
            if (S("schema") != Schema) throw new InvalidDataException("readiness_schema");
            UnityResDBProtocol.RequireUuidV4(S("project_id"), "project_id");
            UnityResDBProtocol.RequireSha256(S("instance_id"), "instance_id");
            UnityResDBProtocol.RequireSha256(S("config_hash"), "config_hash");
            UnityResDBProtocol.RequireVersion(S("package_version"), "package_version");
            UnityResDBProtocol.RequireUuidV4(S("session_id"), "session_id");
            foreach (var key in new[] { "editor_process_id", "editor_process_start_unix_ms", "sequence", "activity_revision", "producer_mono_ms", "producer_utc_ms" })
                if (N(key) < 0 || N(key) > 9007199254740991L) throw new InvalidDataException("readiness_count");
            if (N("editor_process_id") == 0 || N("editor_process_start_unix_ms") == 0) throw new InvalidDataException("readiness_process");
            if (!new[] { "running", "reload", "closing" }.Contains(S("lifecycle"))) throw new InvalidDataException("readiness_lifecycle");
            foreach (var key in new[] { "compiling", "importing", "playing", "testing", "capture" })
                if (!new[] { "idle", "busy", "unknown" }.Contains(S(key))) throw new InvalidDataException("readiness_state");
            if (!new[] { "unavailable", "trusted" }.Contains(S("test_provider")) || (S("test_provider") == "unavailable" && S("testing") != "unknown"))
                throw new InvalidDataException("readiness_test_capability");
            foreach (var key in new[] { "capture_session_id", "producer_epoch", "queue_epoch" })
                if (S(key) != "") UnityResDBProtocol.RequireUuidV4(S(key), key);
            if (S("capture") == "idle" && new[] { "capture_session_id", "producer_epoch", "queue_epoch" }.Any(k => S(k) == ""))
                throw new InvalidDataException("readiness_capture_binding");
        }
        internal string S(string key) => UnityResDBJson.RequireString(values, key, Schema);
        internal long N(string key) => UnityResDBJson.RequireInteger(values, key, Schema);
        internal byte[] Bytes() => UnityResDBJson.Serialize(values, true);
        internal bool Matches(UnityResDBEditorReadiness expected) => BindingKeys.All(k => Equals(values[k], expected.values[k]));
        internal bool Idle => S("lifecycle") == "running" && S("test_provider") == "trusted" && new[] { "compiling", "importing", "playing", "testing", "capture" }.All(k => S(k) == "idle");
        internal static string PathFor(string projectRoot)
        {
            var root = UnityResDBAtomicFile.GetDefaultResDbRoot(projectRoot);
            var path = UnityResDBAtomicFile.RequireUnder(root, Path.Combine(root, "control", "editor-readiness-v1", "report.json"), "readiness");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(path, root, "readiness");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(path, Path.GetFullPath(projectRoot), "readiness project path");
            return path;
        }
        internal static UnityResDBEditorReadiness Read(string projectRoot)
        {
            var path = PathFor(projectRoot);
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (stream.Length > 8192) throw new InvalidDataException("readiness_size");
                var bytes = new byte[checked((int)stream.Length)];
                var offset = 0;
                while (offset < bytes.Length) { var n = stream.Read(bytes, offset, bytes.Length - offset); if (n == 0) throw new EndOfStreamException(); offset += n; }
                return new UnityResDBEditorReadiness(UnityResDBJson.RequireObject(UnityResDBJson.Parse(bytes), Schema));
            }
        }
    }

    // One tracker per explicitly expected identity. Caller supplies monotonic milliseconds,
    // never wall time. No IO writes, commands, or automatic scheduling are performed.
    internal sealed class UnityResDBEditorReadinessGate
    {
        private readonly long ttl, stability;
        private readonly UnityResDBEditorReadiness expected;
        private long lastReader = -1, lastProgress = -1, stableSince = -1, sequence = -1, producerMono = -1, producerUtc = -1;
        private bool stopped;
        private byte[] lastBytes;
        private long activityRevision = -1;
        internal UnityResDBEditorReadinessGate(UnityResDBEditorReadiness expectedIdentity, long ttlMilliseconds, long stableMilliseconds)
        {
            if (expectedIdentity == null || ttlMilliseconds < 1 || ttlMilliseconds > 5000 || stableMilliseconds < 1 || stableMilliseconds > 60000) throw new ArgumentException("readiness_budget");
            expected = expectedIdentity; ttl = ttlMilliseconds; stability = stableMilliseconds;
        }
        internal bool Read(string projectRoot, long readerMonotonicMs)
        {
            try { return Observe(UnityResDBEditorReadiness.Read(projectRoot), readerMonotonicMs); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is InvalidDataException)
            { stableSince = -1; return false; }
        }
        internal bool Observe(UnityResDBEditorReadiness report, long now)
        {
            if (stopped) return false;
            if (now < 0 || (lastReader >= 0 && now < lastReader)) { stopped = true; stableSince = -1; return false; }
            lastReader = now;
            if (report == null || !report.Matches(expected)) { stableSince = -1; return false; }
            // A future-dated artifact is contradictory evidence, never a TTL extension.
            // Wall time is used only for this rejection; elapsed eligibility uses now.
            if (report.N("producer_utc_ms") > DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 2000) { stableSince = -1; return false; }
            if (report.S("lifecycle") != "running") { stopped = true; stableSince = -1; return false; }
            var next = report.N("sequence"); var mono = report.N("producer_mono_ms"); var utc = report.N("producer_utc_ms");
            if (next == sequence && lastBytes != null && lastBytes.SequenceEqual(report.Bytes()))
            {
                // A faster reader may see identical bytes. They grant nothing and do
                // not refresh TTL or contribute progress, but need not erase stability.
                if (now - lastProgress > ttl) stableSince = -1;
                return false;
            }
            if (next <= sequence) { stableSince = -1; return false; }
            var activity = report.N("activity_revision");
            if (activity < activityRevision) { stableSince = -1; return false; }
            var activityChanged = activityRevision >= 0 && activity != activityRevision;
            var expired = lastProgress < 0 || now - lastProgress > ttl;
            var clockChanged = producerMono >= 0 && (mono <= producerMono || utc <= producerUtc || Math.Abs((utc - producerUtc) - (mono - producerMono)) > 2000);
            sequence = next; producerMono = mono; producerUtc = utc; lastProgress = now; lastBytes = report.Bytes(); activityRevision = activity;
            if (expired || clockChanged || activityChanged || !report.Idle) { stableSince = report.Idle && !clockChanged ? now : -1; return false; }
            if (stableSince < 0) stableSince = now;
            return now - stableSince >= stability;
        }
    }
}
