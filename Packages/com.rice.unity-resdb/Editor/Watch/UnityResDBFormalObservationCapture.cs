#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal static class UnityResDBFormalObservationCapture
    {
        private static readonly object Sync = new object();
        private static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        private static readonly string SessionId = Guid.NewGuid().ToString("D");
        // Read only: never Get(), start/heartbeat a producer, or touch journal files.
        internal static bool TryGetReadinessIdentity(string resDbRoot, string configHash,
            out string captureSession, out string producerEpoch, out string queueEpoch)
        {
            lock (Sync)
            {
                captureSession = producerEpoch = queueEpoch = "";
                if (!Entries.TryGetValue(resDbRoot, out var entry) || entry.Failed || entry.ConfigHash != configHash) return false;
                captureSession = UnityResDBFormalObservationJournal.S(entry.ProducerIdentity, "editor_session_id");
                producerEpoch = entry.ProducerEpoch;
                queueEpoch = UnityResDBFormalObservationJournal.S(entry.ProducerIdentity, "queue_epoch");
                return true;
            }
        }
        private sealed class Entry
        {
            internal UnityResDBFormalObservationJournal Journal;
            internal string ConfigHash, ProducerEpoch;
            internal IDictionary<string, object> ProducerIdentity;
            internal bool Failed;
        }

        private static Entry Get(UnityResDBExternalControlPaths paths, UnityResDBExternalProjectConfiguration configuration,
            UnityResDBFormalProducerDiagnostics diagnostics = null)
        {
            if (!configuration.IsFormalBinding) throw new InvalidDataException("formal_capture_binding_required");
            Entry entry;
            if (Entries.TryGetValue(paths.ResDbRoot, out entry) && entry.ConfigHash == configuration.ConfigurationHash)
            { diagnostics?.CaptureEntryReused(true); return entry; }
            diagnostics?.CaptureEntryReused(false);
            UnityResDBScopeHandover.RetireCommittedProducer(paths.ResDbRoot, configuration.ToCanonicalBytes());
            if (entry != null) { try { entry.Journal.Heartbeat(entry.ProducerEpoch, "closing"); } catch { } }
            var journal = new UnityResDBFormalObservationJournal(paths.ResDbRoot, configuration.ProjectId, configuration.InstanceId, configuration.ConfigurationHash);
            using (var process = Process.GetCurrentProcess())
            {
                var p = journal.StartProducer(SessionId, process.Id,
                    new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
                entry = new Entry { Journal = journal, ConfigHash = configuration.ConfigurationHash,
                    ProducerEpoch = UnityResDBFormalObservationJournal.S(p, "producer_epoch"), ProducerIdentity = p };
            }
            Entries[paths.ResDbRoot] = entry; return entry;
        }

        internal static long Record(UnityResDBExternalControlPaths paths, UnityResDBExternalProjectConfiguration configuration,
            string[] imported, string[] deleted, string[] movedTo, string[] movedFrom,
            Func<string, string> mutationWindowGuidResolver = null)
        {
            lock (Sync)
            {
                var entry = Get(paths, configuration);
                try
                {
                    if (entry.Failed || imported == null || deleted == null || movedTo == null || movedFrom == null || movedTo.Length != movedFrom.Length ||
                        (long)imported.Length + deleted.Length + movedTo.Length > 4096) throw new InvalidDataException("formal_capture_unavailable");
                    var exclusions = new UnityResDBCoverageExclusionMatcher(configuration.Excludes);
                    Func<string, string> normalize = value =>
                    {
                        UnityResDBFormalObservationJournal.Logical(value);
                        return value.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) ? value.Substring(0, value.Length - 5) : value;
                    };
                    Func<string, bool> relevant = value => configuration.Roots.Any(r => value == r || value.StartsWith(r + "/", StringComparison.OrdinalIgnoreCase)) && !exclusions.IsExcluded(value);
                    var imports = imported.Select(normalize).Where(relevant).ToList();
                    var deletes = deleted.Select(normalize).Where(relevant).ToList();
                    var to = new List<string>(); var from = new List<string>();
                    for (var i = 0; i < movedTo.Length; i++)
                    {
                        var a = normalize(movedFrom[i]); var b = normalize(movedTo[i]);
                        if (relevant(a) || relevant(b)) { from.Add(a); to.Add(b); }
                    }
                    return entry.Journal.Append(entry.ProducerEpoch, imports.ToArray(), deletes.ToArray(), to.ToArray(), from.ToArray(),
                        mutationWindowGuidResolver);
                }
                catch
                {
                    entry.Failed = true;
                    try { entry.Journal.Heartbeat(entry.ProducerEpoch, "gap"); } catch { }
                    throw;
                }
            }
        }

        internal static string OpenMutationWindow(
            UnityResDBExternalControlPaths paths,
            UnityResDBExternalProjectConfiguration configuration,
            string resourceGuid,
            string logicalPath,
            string resourceType,
            TimeSpan duration)
        {
            if (paths == null) throw new ArgumentNullException(nameof(paths));
            if (configuration == null) throw new ArgumentNullException(nameof(configuration));
            if (!configuration.IsFormalBinding || configuration.CaptureEnabled != true)
                throw new InvalidDataException("formal_mutation_window_capture_disabled");
            lock (Sync)
            {
                var entry = Get(paths, configuration);
                if (entry.Failed) throw new InvalidDataException("formal_mutation_window_unavailable");
                return entry.Journal.OpenMutationWindow(
                    entry.ProducerEpoch,
                    UnityResDBFormalObservationJournal.S(entry.ProducerIdentity, "editor_session_id"),
                    resourceGuid,
                    logicalPath,
                    resourceType,
                    duration);
            }
        }

        internal static void Tick(UnityResDBExternalControlPaths paths, UnityResDBExternalProjectConfiguration configuration,
            UnityResDBFormalProducerDiagnostics diagnostics = null)
        {
            diagnostics?.Stage("capture_sync_enter");
            lock (Sync)
            {
                diagnostics?.Stage("capture_sync_complete");
                diagnostics?.Stage("capture_get_enter");
                var entry = Get(paths, configuration, diagnostics);
                diagnostics?.Bind(entry.Journal, entry.ProducerIdentity);
                diagnostics?.Stage("capture_get_complete");
                if (entry.Failed) { diagnostics?.Outcome("entry_failed"); return; }
                try
                {
                    entry.Journal.Heartbeat(entry.ProducerEpoch, "observing", diagnostics == null ? (Action<string>)null : diagnostics.Stage);
                    diagnostics?.Outcome("heartbeat_complete");
                }
                catch { entry.Failed = true; try { entry.Journal.Heartbeat(entry.ProducerEpoch, "gap"); } catch { } throw; }
            }
        }

        internal static void CloseAll()
        {
            lock (Sync) foreach (var entry in Entries.Values)
            { entry.Failed = true; try { entry.Journal.Heartbeat(entry.ProducerEpoch, "closing"); } catch { } }
        }

        internal static string RequestRecovery(UnityResDBExternalControlPaths paths,
            UnityResDBExternalProjectConfiguration configuration, string expectedEpoch)
        {
            lock (Sync)
            {
                if (!configuration.IsFormalBinding || configuration.CaptureEnabled != true ||
                    !Entries.TryGetValue(paths.ResDbRoot, out var entry) || entry.ConfigHash != configuration.ConfigurationHash)
                    throw new InvalidDataException("formal_recovery_capture_unavailable");
                var p = entry.Journal.ReadProducer();
                if (UnityResDBFormalObservationJournal.S(p, "producer_epoch") != entry.ProducerEpoch)
                    throw new InvalidDataException("formal_recovery_entry_changed");
                return new UnityResDBFormalObservationRecovery(entry.Journal).Enqueue(expectedEpoch);
            }
        }

        // Driven by Editor updates, independently of whether Project Control is open.
        internal static void PollRecovery(UnityResDBExternalControlPaths paths,
            UnityResDBExternalProjectConfiguration configuration)
        {
            lock (Sync)
            {
                if (!Entries.TryGetValue(paths.ResDbRoot, out var entry) || entry.ConfigHash != configuration.ConfigurationHash) return;
                try
                {
                    using (var process = Process.GetCurrentProcess())
                    {
                        var start = new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds();
                        new UnityResDBFormalObservationRecovery(entry.Journal).EditorStep(SessionId, process.Id, start, old =>
                        {
                            if (entry.ProducerEpoch != UnityResDBFormalObservationJournal.S(old, "producer_epoch"))
                                throw new InvalidDataException("formal_recovery_entry_changed");
                            // Keep a failed placeholder until StartProducer commits. Get/Tick must not retry it.
                            entry.Failed = true;
                            var journal = new UnityResDBFormalObservationJournal(paths.ResDbRoot,
                                configuration.ProjectId, configuration.InstanceId, configuration.ConfigurationHash);
                            var next = journal.StartProducer(SessionId, process.Id, start);
                            Entries[paths.ResDbRoot] = new Entry { Journal = journal, ConfigHash = configuration.ConfigurationHash,
                                ProducerEpoch = UnityResDBFormalObservationJournal.S(next, "producer_epoch"), ProducerIdentity = next };
                            return next;
                        });
                    }
                }
                catch
                {
                    // Includes a failure after producer replacement but before editor-result persistence.
                    if (Entries.TryGetValue(paths.ResDbRoot, out var current))
                    { current.Failed = true; try { current.Journal.Heartbeat(current.ProducerEpoch, "gap"); } catch { } }
                    throw;
                }
            }
        }

        internal static void Suspend(string resDbRoot)
        {
            lock (Sync)
            {
                if (!Entries.TryGetValue(resDbRoot, out var entry)) return;
                entry.Failed = true;
                try { entry.Journal.Heartbeat(entry.ProducerEpoch, "gap"); } catch { }
                // Resuming capture starts a new epoch and therefore requires a new explicit Full baseline.
                Entries.Remove(resDbRoot);
            }
        }
    }
}
