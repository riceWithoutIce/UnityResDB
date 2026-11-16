#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RiceWithoutIce.UnityResDB.Editor
{
    // A prepared record grants no authority until project.json is the exact target.
    // Its archive is immutable; the old epoch and Base are never rewritten.
    internal sealed class UnityResDBScopeHandover : IDisposable
    {
        private readonly string root, archive;
        private readonly IDictionary<string, object> receipt;
        private IDisposable held;
        internal byte[] SourceBytes => Convert.FromBase64String(S(receipt, "source_record"));
        internal byte[] TargetBytes => Convert.FromBase64String(S(receipt, "target_record"));
        internal byte[] ActiveBytes => Convert.FromBase64String(S(receipt, "active_pointer"));
        internal string SourceConfigHash => ConfigHash(Parse(SourceBytes));
        internal string ArchivePath => archive;
        private static string S(IDictionary<string, object> v, string k) => UnityResDBJson.RequireString(v, k, "scope handover");
        private static IDictionary<string, object> Parse(byte[] b) => UnityResDBJson.RequireObject(UnityResDBJson.Parse(b), "scope handover");
        private static string Hash(byte[] b) => UnityResDBJson.Sha256Hex(b);
        private string PathOf(string relative) => UnityResDBAtomicFile.RequireUnder(root, Path.Combine(root, relative), "scope handover");
        private byte[] Read(string path)
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(path, root, "scope handover");
            using (var stream = new FileStream(UnityResDBAtomicFile.GetFileSystemPath(path), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            {
                if (stream.Length <= 0 || stream.Length > 1024 * 1024) throw new InvalidDataException("scope_handover_size");
                var bytes = new byte[(int)stream.Length]; var offset = 0;
                while (offset < bytes.Length) { var n = stream.Read(bytes, offset, bytes.Length - offset); if (n == 0) throw new EndOfStreamException(); offset += n; }
                return bytes;
            }
        }
        private UnityResDBScopeHandover(string root, IDictionary<string, object> receipt)
        {
            this.root = Path.GetFullPath(root); this.receipt = receipt;
            archive = PathOf(Path.Combine("control", "external-v1", "scope-transition-history", Hash(SourceBytes), Hash(TargetBytes)));
        }
        internal static string ConfigHash(IDictionary<string, object> record)
        {
            var projection = record.Where(p => p.Key != "capture_enabled" && p.Key != "initialized_utc")
                .ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
            projection["config_schema"] = "resdb-index-configuration-v2";
            return Hash(UnityResDBJson.Serialize(projection, appendLf: true));
        }
        private static void RequireScopeOnly(byte[] sourceBytes, byte[] targetBytes)
        {
            var source = Parse(sourceBytes); var target = Parse(targetBytes);
            var members = new[] { "capture_enabled", "config_schema", "excludes", "initialized_utc", "instance_id", "instance_rule_version", "limits_profile", "package_version", "project_id", "providers", "roots", "settings_hash", "unity_version" };
            UnityResDBJson.RequireExactMembers(source, "scope source", members);
            UnityResDBJson.RequireExactMembers(target, "scope target", members);
            if (!sourceBytes.SequenceEqual(UnityResDBJson.Serialize(source, true)) || !targetBytes.SequenceEqual(UnityResDBJson.Serialize(target, true)) ||
                S(source, "config_schema") != "resdb-project-config-v2" || S(target, "config_schema") != S(source, "config_schema"))
                throw new InvalidDataException("scope_handover_record");
            foreach (var member in members.Except(new[] { "roots", "excludes", "settings_hash" }))
                if (!UnityResDBJson.Serialize(source[member]).SequenceEqual(UnityResDBJson.Serialize(target[member])))
                    throw new InvalidDataException("scope_handover_identity");
            if (UnityResDBJson.Serialize(source["roots"]).SequenceEqual(UnityResDBJson.Serialize(target["roots"])) &&
                UnityResDBJson.Serialize(source["excludes"]).SequenceEqual(UnityResDBJson.Serialize(target["excludes"])))
                throw new InvalidDataException("scope_handover_unchanged");
        }
        internal static UnityResDBScopeHandover Prepare(string root, byte[] sourceBytes, byte[] targetBytes)
        {
            RequireScopeOnly(sourceBytes, targetBytes);
            var source = Parse(sourceBytes);
            var journal = new UnityResDBFormalObservationJournal(root, S(source, "project_id"), S(source, "instance_id"), ConfigHash(source));
            var held = journal.Lock();
            try
            {
                var active = Path.Combine(root, "service", "external-v1", "runtime", "worker", "index", "active-generation.json");
                var producerPath = Path.Combine(journal.Root, "producer.json");
                byte[] producer = null;
                if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(producerPath)))
                {
                    var p = journal.ReadProducer(); journal.ValidateHead(p);
                    producer = journal.ReadBytes(producerPath);
                }
                var receipt = UnityResDBJson.Object(
                    UnityResDBJson.Member("schema", "resdb-scope-handover-v1"),
                    UnityResDBJson.Member("source_record", Convert.ToBase64String(sourceBytes)),
                    UnityResDBJson.Member("target_record", Convert.ToBase64String(targetBytes)),
                    UnityResDBJson.Member("active_pointer", Convert.ToBase64String(journal.ReadBytes(active))),
                    UnityResDBJson.Member("producer_before", producer == null ? "" : Convert.ToBase64String(producer)));
                return new UnityResDBScopeHandover(root, receipt) { held = held };
            }
            catch { held.Dispose(); throw; }
        }
        internal void Preserve()
        {
            var bytes = UnityResDBJson.Serialize(receipt, true);
            UnityResDBAtomicFile.WriteNew(root, Path.Combine(archive, "handover.json"), bytes);
            var pointer = PathOf(Path.Combine("control", "external-v1", "scope-handover.json"));
            if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(pointer))) UnityResDBAtomicFile.Replace(root, pointer, bytes);
            else UnityResDBAtomicFile.WriteNew(root, pointer, bytes);
        }
        internal static UnityResDBScopeHandover Load(string root, byte[] currentBytes)
        {
            var pointer = Path.Combine(root, "control", "external-v1", "scope-handover.json");
            if (!File.Exists(UnityResDBAtomicFile.GetFileSystemPath(pointer))) return null;
            var probe = new UnityResDBScopeHandover(root, UnityResDBJson.Object(
                UnityResDBJson.Member("source_record", Convert.ToBase64String(currentBytes)), UnityResDBJson.Member("target_record", Convert.ToBase64String(currentBytes))));
            var bytes = probe.Read(pointer); var r = Parse(bytes);
            UnityResDBJson.RequireExactMembers(r, "scope handover", "schema", "source_record", "target_record", "active_pointer", "producer_before");
            if (S(r, "schema") != "resdb-scope-handover-v1" || !bytes.SequenceEqual(UnityResDBJson.Serialize(r, true))) throw new InvalidDataException("scope_handover_record");
            var result = new UnityResDBScopeHandover(root, r);
            if (!result.TargetBytes.SequenceEqual(currentBytes)) return null; // A prepared but uncommitted transition grants nothing.
            RequireScopeOnly(result.SourceBytes, result.TargetBytes);
            if (!result.Read(Path.Combine(result.archive, "handover.json")).SequenceEqual(bytes)) throw new InvalidDataException("scope_handover_archive");
            var manifest = Parse(result.Read(Path.Combine(result.archive, "manifest.json")));
            if (S(manifest, "schema") != "resdb-scope-transition-backup-v1" || S(manifest, "source_record_sha256") != Hash(result.SourceBytes) ||
                S(manifest, "target_record_sha256") != Hash(currentBytes)) throw new InvalidDataException("scope_handover_archive");
            var oldBinding = result.Read(Path.Combine(root, "control", "external-v1", "binding-history", Hash(result.SourceBytes) + ".project.json"));
            if (!oldBinding.SequenceEqual(result.SourceBytes)) throw new InvalidDataException("scope_handover_source");
            return result;
        }
        internal bool MatchesActive(byte[] active) => active.SequenceEqual(ActiveBytes);
        internal void RetireProducer()
        {
            var old = S(receipt, "producer_before");
            if (old.Length == 0) return;
            var before = Convert.FromBase64String(old);
            var active = PathOf(Path.Combine("control", "formal-base-observation-v1", "producer.json"));
            var retired = Path.Combine(archive, "producer.retired.json");
            if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(retired)))
            {
                if (!Read(retired).SequenceEqual(before)) throw new InvalidDataException("scope_handover_producer_archive");
                return;
            }
            if (!Read(active).SequenceEqual(before)) throw new InvalidDataException("scope_handover_producer_drift");
            UnityResDBAtomicFile.MoveFile(root, active, retired);
        }
        internal static void RetireCommittedProducer(string root, byte[] currentBytes)
        {
            var handover = Load(root, currentBytes); if (handover == null) return;
            var current = Parse(currentBytes);
            var journal = new UnityResDBFormalObservationJournal(root, S(current, "project_id"), S(current, "instance_id"), ConfigHash(current));
            using (journal.Lock()) handover.RetireProducer();
        }
        public void Dispose() { held?.Dispose(); held = null; }
    }
}
