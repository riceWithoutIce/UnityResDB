using System.Diagnostics;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.ProjectService;

internal static class ScopeServiceStopAdmission
{
    // Called on the Service's single coordinator loop, before starting more work.
    // True returns normally from the host: await-using listeners/readers and the
    // ProjectServiceLease unwind in their existing ownership order.
    public static bool TryAccept(ExternalControlStore store, ExternalProjectConfiguration configuration,
        ProjectServiceLease lease, bool idle, DateTime utcNow)
    {
        var protocol = new UnityResDBScopeServiceStop(store.ProjectPaths.GeneratedRoot);
        IDictionary<string, object>? request;
        try
        {
            request = protocol.Read(protocol.ActivePath);
            if (request == null) return false;
            UnityResDBScopeServiceStop.ValidateRequest(request);
            if (protocol.Result(request, "service") != null) return false;
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            // An unbindable record has no authority to stop the process. Keep
            // it for explicit inspection rather than inventing an owner/result.
            return false;
        }
        string Text(string name) => UnityResDBScopeServiceStop.Text(request, name);
        long Number(string name) => UnityResDBScopeServiceStop.Number(request, name);
        string? refusal = null;
        try
        {
            var owner = lease.Descriptor;
            var persisted = ProjectServiceLease.ReadOwner(store.Paths.ServiceStateRoot);
            var current = store.ReadConfiguration();
            if (Text("project_id") != configuration.ProjectId || Text("instance_id") != configuration.InstanceId ||
                Text("config_hash") != configuration.ConfigurationHash || Text("binding_sha256") != configuration.RecordSha256 ||
                current.RecordSha256 != configuration.RecordSha256)
                refusal = "binding_changed";
            else if (Text("owner_launch_id") != owner.LaunchId || Number("owner_pid") != owner.ProcessId ||
                Number("owner_start_ticks") != owner.ProcessStartUtcTicks || persisted == null ||
                persisted.LaunchId != owner.LaunchId || persisted.ProcessId != owner.ProcessId ||
                persisted.ProcessStartUtcTicks != owner.ProcessStartUtcTicks || persisted.LeaseState != "active")
                refusal = "owner_changed";
            else if (utcNow.Ticks < Number("created_ticks") || utcNow.Ticks >= Number("deadline_ticks"))
                refusal = "expired";
            else if (!UnityResDBScopeServiceStop.ProcessMatches(Number("editor_pid"), Number("editor_start_ticks")))
                refusal = "editor_exited";
            else if (protocol.Result(request, "cancel") != null || protocol.Result(request, "outcome") != null)
                refusal = "cancelled";
            else if (!idle) refusal = "service_busy";
            else
            {
                using var process = Process.GetCurrentProcess();
                var executable = process.MainModule?.FileName ?? throw new InvalidDataException("Unknown executable.");
                if (!string.Equals(Path.GetFullPath(Text("runtime_path")), Path.GetFullPath(executable), StringComparison.OrdinalIgnoreCase) ||
                    Text("runtime_sha256") != UnityResDBJson.Sha256Hex(File.ReadAllBytes(executable)))
                    refusal = "runtime_changed";
                else UnityResDBScopeServiceStop.RequireIdleFiles(store.ProjectPaths.GeneratedRoot, includeService: false);
            }
            if (refusal == null && (DateTime.UtcNow.Ticks >= Number("deadline_ticks") ||
                protocol.Result(request, "cancel") != null || protocol.Result(request, "outcome") != null))
                refusal = "cancelled_or_expired";
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or InvalidOperationException)
        {
            refusal = error.GetType().Name + ": " + error.Message;
        }
        protocol.Record(request, "service", refusal == null ? "stop_accepted" : "refused", refusal ?? "Graceful host exit admitted; exit and leases must still be observed.");
        return refusal == null;
    }
}
