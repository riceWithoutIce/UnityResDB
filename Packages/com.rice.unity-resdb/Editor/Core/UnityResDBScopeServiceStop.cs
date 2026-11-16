#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace RiceWithoutIce.UnityResDB.Editor
{
    // Dedicated, expiring lifecycle request. It is not an Index/cancel command and
    // never clears a command slot. All results are tied to one immutable operation.
    internal sealed class UnityResDBScopeServiceStop
    {
        public const int BudgetSeconds = 30;
        private readonly string root;
        public readonly string DirectoryPath;
        public string ActivePath => Path.Combine(DirectoryPath, "active.json");

        public UnityResDBScopeServiceStop(string resDbRoot)
        {
            root = Path.GetFullPath(resDbRoot);
            DirectoryPath = Path.Combine(root, "control", "external-v1", "scope-service-stop");
        }

        public string OperationPath(string id, string kind)
        {
            UnityResDBProtocol.RequireUuidV4(id, "scope operation");
            if (kind != "cancel" && kind != "service" && kind != "outcome")
                throw new ArgumentException("Unknown lifecycle record kind.");
            return Path.Combine(DirectoryPath, id + "." + kind + ".json");
        }

        public IDictionary<string, object> Read(string path)
        {
            Safe(path);
            if (!File.Exists(UnityResDBAtomicFile.GetFileSystemPath(path))) return null;
            byte[] bytes;
            using (var stream = new FileStream(UnityResDBAtomicFile.GetFileSystemPath(path),
                FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                if (stream.Length < 2 || stream.Length > 64 * 1024)
                    throw new InvalidDataException("Invalid scope lifecycle record size.");
                bytes = new byte[(int)stream.Length];
                var offset = 0;
                while (offset < bytes.Length)
                {
                    var count = stream.Read(bytes, offset, bytes.Length - offset);
                    if (count == 0) throw new EndOfStreamException();
                    offset += count;
                }
            }
            return UnityResDBJson.RequireObject(UnityResDBJson.Parse(bytes), "scope lifecycle record");
        }

        public void Publish(IDictionary<string, object> request)
        {
            ValidateRequest(request);
            var prior = Read(ActivePath);
            if (prior != null)
            {
                ValidateRequest(prior);
                if (Read(OperationPath(Text(prior, "operation_id"), "outcome")) == null)
                    throw new InvalidOperationException("A scope lifecycle operation requires explicit recovery.");
            }
            Write(ActivePath, request, prior != null);
        }

        public void Record(IDictionary<string, object> request, string kind, string state, string message)
        {
            var id = Text(request, "operation_id");
            var path = OperationPath(id, kind);
            var existing = Read(path);
            if (existing != null)
            {
                RequireResult(existing, request);
                return; // Immutable terminal/acceptance records, never replayed.
            }
            Write(path, UnityResDBJson.RequireObject(UnityResDBJson.Parse(UnityResDBJson.Serialize(UnityResDBJson.OrderedObject(
                UnityResDBJson.Member("schema", "resdb-scope-service-stop-result-v1"),
                UnityResDBJson.Member("operation_id", id),
                UnityResDBJson.Member("request_sha256", Digest(request)),
                UnityResDBJson.Member("state", state),
                UnityResDBJson.Member("message", message ?? string.Empty)))), "scope result"), false);
        }

        public string Result(IDictionary<string, object> request, string kind)
        {
            var value = Read(OperationPath(Text(request, "operation_id"), kind));
            if (value == null) return null;
            RequireResult(value, request);
            return Text(value, "state");
        }

        public void RecoverInterrupted()
        {
            var request = Read(ActivePath);
            if (request == null) return;
            ValidateRequest(request);
            if (Result(request, "outcome") != null) return;
            var pid = Number(request, "editor_pid");
            var start = Number(request, "editor_start_ticks");
            using (var current = Process.GetCurrentProcess())
            {
                if (pid != current.Id && ProcessMatches(pid, start))
                    throw new InvalidOperationException("Another Editor owns the scope lifecycle operation.");
            }
            Record(request, "cancel", "cancelled", "Editor reload/exit interrupted the operation; apply is never replayed.");
            Record(request, "outcome", "interrupted", "Inspect the authoritative binding; normal supervision is restored. No apply replay.");
        }

        public static void ValidateRequest(IDictionary<string, object> value)
        {
            UnityResDBJson.RequireExactMembers(value, "scope stop request", "schema", "operation_id",
                "project_id", "instance_id", "config_hash", "binding_sha256", "owner_launch_id",
                "owner_pid", "owner_start_ticks", "runtime_path", "runtime_sha256", "editor_pid",
                "editor_start_ticks", "created_ticks", "deadline_ticks");
            if (Text(value, "schema") != "resdb-scope-service-stop-request-v1")
                throw new InvalidDataException("Unknown scope stop schema.");
            UnityResDBProtocol.RequireUuidV4(Text(value, "operation_id"), "operation id");
            UnityResDBProtocol.RequireUuidV4(Text(value, "project_id"), "project id");
            UnityResDBProtocol.RequireUuidV4(Text(value, "owner_launch_id"), "owner launch id");
            foreach (var key in new[] { "instance_id", "config_hash", "binding_sha256", "runtime_sha256" })
                UnityResDBProtocol.RequireSha256(Text(value, key), key);
            foreach (var key in new[] { "owner_pid", "owner_start_ticks", "editor_pid", "editor_start_ticks", "created_ticks", "deadline_ticks" })
                if (Number(value, key) <= 0) throw new InvalidDataException("Invalid scope stop identity/time.");
            if (Number(value, "owner_pid") > int.MaxValue || Number(value, "editor_pid") > int.MaxValue ||
                Number(value, "deadline_ticks") - Number(value, "created_ticks") != TimeSpan.FromSeconds(BudgetSeconds).Ticks ||
                !Path.IsPathRooted(Text(value, "runtime_path")))
                throw new InvalidDataException("Invalid scope stop bounds.");
        }

        public static bool ProcessMatches(long pid, long ticks)
        {
            try
            {
                using (var process = Process.GetProcessById(checked((int)pid)))
                    return !process.HasExited && process.StartTime.ToUniversalTime().Ticks == ticks;
            }
            catch (ArgumentException) { return false; }
        }

        public static string Text(IDictionary<string, object> value, string name) =>
            UnityResDBJson.RequireString(value, name, "scope lifecycle");
        public static long Number(IDictionary<string, object> value, string name) =>
            UnityResDBJson.RequireInteger(value, name, "scope lifecycle");
        public static string Digest(IDictionary<string, object> value) =>
            UnityResDBJson.Sha256Hex(UnityResDBJson.Serialize(value, appendLf: true));

        private static void RequireResult(IDictionary<string, object> result, IDictionary<string, object> request)
        {
            UnityResDBJson.RequireExactMembers(result, "scope lifecycle result", "schema", "operation_id", "request_sha256", "state", "message");
            if (Text(result, "schema") != "resdb-scope-service-stop-result-v1" ||
                Text(result, "operation_id") != Text(request, "operation_id") || Text(result, "request_sha256") != Digest(request))
                throw new InvalidDataException("Scope lifecycle result belongs to another request.");
        }

        private void Safe(string path)
        {
            UnityResDBAtomicFile.RequireUnder(root, path, "scope lifecycle path");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(path, root, "scope lifecycle path");
        }

        private void Write(string path, IDictionary<string, object> value, bool replace)
        {
            Safe(path);
            var bytes = UnityResDBJson.Serialize(value, appendLf: true);
            if (replace) UnityResDBAtomicFile.Replace(root, path, bytes);
            else UnityResDBAtomicFile.WriteNew(root, path, bytes);
        }

        // Probe only. The transition later holds these leases throughout commit.
        public static void RequireIdleFiles(string resDbRoot, bool includeService)
        {
            var control = Path.Combine(resDbRoot, "control", "external-v1");
            foreach (var name in new[] { "requests", "claims" })
            {
                var directory = Path.Combine(control, name);
                UnityResDBAtomicFile.RequireNoReparsePointsBelow(directory, resDbRoot, "scope control directory");
                if (Directory.Exists(directory) && Directory.EnumerateFileSystemEntries(directory).Any())
                    throw new InvalidOperationException("Scope replacement refuses pending or claimed commands.");
            }
            var service = Path.Combine(resDbRoot, "service", "external-v1");
            var locks = new List<string> {
                Path.Combine(control, "binding-transition.lock"),
                Path.Combine(control, "observation-recovery.lock"),
                Path.Combine(service, "runtime", "worker", "index-worker-launch.lock"),
                Path.Combine(service, "runtime", "worker", "index-worker.lock"),
                Path.Combine(service, "runtime", "incremental-v2", "incremental.lock") };
            if (includeService) locks.Add(Path.Combine(service, "service.lock"));
            foreach (var path in locks)
            {
                UnityResDBAtomicFile.RequireNoReparsePointsBelow(path, resDbRoot, "scope ownership lock");
                if (File.Exists(path)) using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
            }
        }
    }
}
