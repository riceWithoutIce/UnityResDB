#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace RiceWithoutIce.UnityResDB.Editor
{
    // One Editor-owned operation. No Task runs Apply across a domain reload;
    // supervisor Poll is the only owner of Tick and its relaunch suppression.
    internal sealed class UnityResDBScopeReplacementOperation
    {
        private readonly UnityResDBExternalControlStore store;
        private readonly UnityResDBProjectBindingScopePreview preview;
        private readonly string unityVersion;
        private readonly string runtimePath;
        private readonly UnityResDBScopeServiceStop protocol;
        private IDictionary<string, object> request;
        private bool applyStarted;
        private long deadline;
        public bool SuppressesLaunch { get; private set; } = true;
        public bool AwaitingReadiness { get; private set; }
        public bool Terminal { get; private set; }
        public bool BindingCommitted { get; private set; }
        public string State { get; private set; } = "Admitting scope replacement";
        public string Error { get; private set; }
        public string OperationId { get; } = Guid.NewGuid().ToString("D");

        public UnityResDBScopeReplacementOperation(UnityResDBExternalControlStore store,
            UnityResDBProjectBindingScopePreview preview, string unityVersion, string runtimePath)
        {
            this.store = store; this.preview = preview; this.unityVersion = unityVersion;
            this.runtimePath = runtimePath;
            protocol = new UnityResDBScopeServiceStop(store.Paths.ResDbRoot);
        }

        public void Begin()
        {
            Revalidate();
            UnityResDBScopeServiceStop.RequireIdleFiles(store.Paths.ResDbRoot, false);
            var ownerPath = UnityResDBProjectRuntime.GetServiceOwnerPath(store.Paths.ProjectRoot);
            var owner = UnityResDBOwnerSnapshot.With(ownerPath, () => protocol.Read(ownerPath));
            if (owner == null)
            {
                UnityResDBScopeServiceStop.RequireIdleFiles(store.Paths.ResDbRoot, true);
                State = "Service absent; scope commit pending";
                return;
            }
            UnityResDBJson.RequireExactMembers(owner, "scope service owner", "schema", "projectId", "instanceId", "processId",
                "processStartUtcTicks", "launchId", "heartbeatUtc", "heartbeatSequence", "leaseState");
            if (UnityResDBScopeServiceStop.Text(owner, "schema") != "project-service-owner-v1" ||
                UnityResDBScopeServiceStop.Text(owner, "projectId") != preview.Source.ProjectId ||
                UnityResDBScopeServiceStop.Text(owner, "instanceId") != preview.Source.InstanceId)
                throw new InvalidDataException("Scope Service owner identity mismatch.");
            UnityResDBProtocol.RequireUuidV4(UnityResDBScopeServiceStop.Text(owner, "launchId"), "service launch");
            var ownerLease = UnityResDBScopeServiceStop.Text(owner, "leaseState");
            if (ownerLease != "active" && ownerLease != "stopped") throw new InvalidDataException("Invalid owner lease state.");
            var pid = UnityResDBScopeServiceStop.Number(owner, "processId");
            var ticks = UnityResDBScopeServiceStop.Number(owner, "processStartUtcTicks");
            if (pid <= 0 || pid > int.MaxValue || ticks <= 0 || ticks > DateTime.MaxValue.Ticks)
                throw new InvalidDataException("Invalid owner process identity.");
            if (!DateTimeOffset.TryParse(UnityResDBScopeServiceStop.Text(owner, "heartbeatUtc"),
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var heartbeat) ||
                heartbeat.Offset != TimeSpan.Zero || UnityResDBScopeServiceStop.Number(owner, "heartbeatSequence") < 0)
                throw new InvalidDataException("Service owner heartbeat is invalid.");
            var alive = UnityResDBScopeServiceStop.ProcessMatches(pid, ticks);
            if (ownerLease == "stopped" && alive)
                throw new InvalidOperationException("Service lease stopped but process exit is not yet observed; preview again after exit.");
            if (!alive)
            {
                UnityResDBScopeServiceStop.RequireIdleFiles(store.Paths.ResDbRoot, true);
                State = "Service exited; scope commit pending";
                return;
            }
            using (var ownerProcess = Process.GetProcessById((int)pid))
                if (!string.Equals(Path.GetFullPath(ownerProcess.MainModule?.FileName ?? string.Empty),
                    Path.GetFullPath(runtimePath), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Service owner is not the admitted runtime executable.");
            if ((DateTimeOffset.UtcNow - heartbeat).TotalSeconds > 5 || heartbeat > DateTimeOffset.UtcNow)
                throw new InvalidDataException("Service owner heartbeat is stale or invalid.");
            using (var process = Process.GetCurrentProcess())
            {
                var now = DateTime.UtcNow.Ticks;
                deadline = now + TimeSpan.FromSeconds(UnityResDBScopeServiceStop.BudgetSeconds).Ticks;
                request = UnityResDBJson.RequireObject(UnityResDBJson.Parse(UnityResDBJson.Serialize(UnityResDBJson.OrderedObject(
                    UnityResDBJson.Member("schema", "resdb-scope-service-stop-request-v1"),
                    UnityResDBJson.Member("operation_id", OperationId),
                    UnityResDBJson.Member("project_id", preview.Source.ProjectId),
                    UnityResDBJson.Member("instance_id", preview.Source.InstanceId),
                    UnityResDBJson.Member("config_hash", preview.Source.ConfigurationHash),
                    UnityResDBJson.Member("binding_sha256", preview.Source.RecordSha256),
                    UnityResDBJson.Member("owner_launch_id", UnityResDBScopeServiceStop.Text(owner, "launchId")),
                    UnityResDBJson.Member("owner_pid", pid), UnityResDBJson.Member("owner_start_ticks", ticks),
                    UnityResDBJson.Member("runtime_path", runtimePath),
                    UnityResDBJson.Member("runtime_sha256", UnityResDBJson.Sha256Hex(File.ReadAllBytes(runtimePath))),
                    UnityResDBJson.Member("editor_pid", process.Id),
                    UnityResDBJson.Member("editor_start_ticks", process.StartTime.ToUniversalTime().Ticks),
                    UnityResDBJson.Member("created_ticks", now), UnityResDBJson.Member("deadline_ticks", deadline)))), "scope request");
            }
            protocol.Publish(request);
            State = "Waiting for admitted idle Service to exit gracefully";
        }

        public void Tick()
        {
            if (Terminal || AwaitingReadiness) return;
            try
            {
                if (request != null)
                {
                    if (DateTime.UtcNow.Ticks >= deadline) throw new TimeoutException("Service graceful exit exceeded 30 seconds; no scope apply.");
                    if (protocol.Result(request, "cancel") != null) throw new OperationCanceledException();
                    var accepted = protocol.Result(request, "service");
                    if (accepted == "refused") throw new InvalidOperationException("Service refused scope shutdown; inspect the owned service result.");
                    var current = UnityResDBOwnerSnapshot.With(UnityResDBProjectRuntime.GetServiceOwnerPath(store.Paths.ProjectRoot),
                        () => protocol.Read(UnityResDBProjectRuntime.GetServiceOwnerPath(store.Paths.ProjectRoot)));
                    if (current == null || UnityResDBScopeServiceStop.Text(current, "launchId") != UnityResDBScopeServiceStop.Text(request, "owner_launch_id") ||
                        UnityResDBScopeServiceStop.Number(current, "processId") != UnityResDBScopeServiceStop.Number(request, "owner_pid") ||
                        UnityResDBScopeServiceStop.Number(current, "processStartUtcTicks") != UnityResDBScopeServiceStop.Number(request, "owner_start_ticks"))
                        throw new InvalidOperationException("Service owner replaced during scope shutdown.");
                    if (UnityResDBScopeServiceStop.ProcessMatches(UnityResDBScopeServiceStop.Number(request, "owner_pid"),
                        UnityResDBScopeServiceStop.Number(request, "owner_start_ticks"))) return;
                    if (accepted != "stop_accepted") throw new InvalidOperationException("Service exited without its owned graceful shutdown acceptance.");
                }
                UnityResDBScopeServiceStop.RequireIdleFiles(store.Paths.ResDbRoot, true);
                Revalidate();
                applyStarted = true;
                var result = preview.RequiresNewFullBaseline
                    ? store.ApplyPublishedScopeReplacement(unityVersion, preview.Source.RecordSha256,
                        preview.Target.RecordSha256, preview.PublishedPointerSha256)
                    : store.ApplyScopeTransition(unityVersion, preview.Source.RecordSha256, preview.Target.RecordSha256);
                BindingCommitted = result.BindingCommitted;
                Resume("Scope committed; restoring Service readiness. Reactivate Build Profile, then run a new Full explicitly.");
            }
            catch (Exception error) { Fail(error); }
        }

        public void Cancel()
        {
            if (Terminal || AwaitingReadiness) return;
            Fail(new OperationCanceledException("Scope operation cancelled; no apply replay."));
        }

        private void Fail(Exception error)
        {
            Error = error.GetType().Name + ": " + error.Message;
            if (applyStarted)
            {
                try
                {
                    if (!store.TryReadConfiguration(out var actual, out var readError) || actual == null)
                        Error += "; authoritative binding unavailable: " + readError;
                    else
                    {
                        BindingCommitted = actual.RecordSha256 == preview.Target.RecordSha256;
                        Error += BindingCommitted ? "; binding committed; inspect remaining auxiliary recovery before profile/Full" :
                            actual.RecordSha256 == preview.Source.RecordSha256 ? "; prior binding retained" : "; binding differs from both reviewed records";
                    }
                }
                catch (Exception read) { Error += "; binding inspection: " + read.Message; }
            }
            try { if (request != null) protocol.Record(request, "cancel", "cancelled", Error); }
            catch (Exception cleanup) { Error += "; cancel record: " + cleanup.Message; }
            Resume("Scope operation stopped; restoring ordinary supervision.");
        }

        private void Resume(string message)
        {
            SuppressesLaunch = false;
            AwaitingReadiness = true;
            State = message;
            try { if (request != null) protocol.Record(request, "outcome", BindingCommitted ? "committed" : "not_committed", Error ?? message); }
            catch (Exception cleanup) { Error = (Error ?? "Scope apply completed") + "; terminal record: " + cleanup.Message; }
        }

        public void FinishReadiness(bool ready, string error)
        {
            if (!AwaitingReadiness) return;
            AwaitingReadiness = false; Terminal = true;
            if (!ready) Error = (Error == null ? string.Empty : Error + "; ") + "Service readiness failed: " + error;
            State = (BindingCommitted ? "Scope committed" : "Scope not committed") + (ready ? "; Service ready" : "; Service restart/readiness failed") +
                (BindingCommitted ? "; explicit profile reactivation and Full required" : string.Empty);
        }

        private void Revalidate()
        {
            var current = preview.RequiresNewFullBaseline ? store.PreviewPublishedScopeReplacement(unityVersion) : store.PreviewScopeTransition(unityVersion);
            if (current.Source.RecordSha256 != preview.Source.RecordSha256 || current.Target.RecordSha256 != preview.Target.RecordSha256 ||
                current.PublishedPointerSha256 != preview.PublishedPointerSha256)
                throw new InvalidOperationException("Reviewed scope receipt changed; preview again.");
        }
    }
}
