#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.ProjectService;

internal static partial class ProjectBindingAdmissionContractTests
{
    public static int RunScopeLifecycle(ProjectServicePaths parent)
    {
        var results = new List<ContractFixtureResult>();
        void Check(string name, Action test) => results.Add(RunOne(name, test));
        foreach (var test in new[] { "wrong_owner", "wrong_config", "wrong_runtime", "expired", "future", "busy", "pending", "worker_lock", "cancel", "terminal", "duplicate", "accepted" })
            Check("scope_stop_" + test, () => StopAdmission(test));
        Check("scope_published_operation_preserves_base", () => ScopeOperation("success"));
        Check("scope_pointer_drift_refused", () => ScopeOperation("drift"));
        Check("scope_commit_lock_refused", () => ScopeOperation("lock"));
        Check("scope_cancel_no_apply", () => ScopeOperation("cancel"));
        Check("scope_reload_never_replays", () => StopAdmission("reload"));
        Check("scope_actual_child_exit_and_resume", ChildExit);
        File.WriteAllText(Path.Combine(parent.RunRoot, "scope-lifecycle-results.json"), JsonSerializer.Serialize(results));
        Console.WriteLine($"Scope lifecycle controls: {results.Count(x => x.Passed)}/{results.Count}");
        return results.All(x => x.Passed) ? 0 : 1;

        void StopAdmission(string scenario)
        {
            var f = BindingFixture.Create(parent, "stop-" + scenario);
            using var lease = ProjectServiceLease.Acquire(f.ServicePaths, f.ServiceStore.Paths.ServiceStateRoot,
                f.EditorConfiguration.ProjectId, f.EditorConfiguration.InstanceId, DateTimeOffset.UtcNow);
            var protocol = new UnityResDBScopeServiceStop(f.EditorPaths.ResDbRoot);
            using var process = Process.GetCurrentProcess();
            var now = DateTime.UtcNow;
            var request = StopRequest(f, lease.Descriptor, process, now);
            if (scenario == "wrong_owner") request["owner_launch_id"] = Guid.NewGuid().ToString("D");
            if (scenario == "wrong_config") request["config_hash"] = new string('a', 64);
            if (scenario == "wrong_runtime") request["runtime_sha256"] = new string('a', 64);
            if (scenario == "expired") { request["created_ticks"] = now.AddSeconds(-31).Ticks; request["deadline_ticks"] = now.AddSeconds(-1).Ticks; }
            if (scenario == "future") { request["created_ticks"] = now.AddSeconds(1).Ticks; request["deadline_ticks"] = now.AddSeconds(31).Ticks; }
            if (scenario == "pending") { Directory.CreateDirectory(f.EditorPaths.RequestsRoot); File.WriteAllText(Path.Combine(f.EditorPaths.RequestsRoot, "unknown.json"), "{}"); }
            FileStream? held = null;
            if (scenario == "worker_lock")
            {
                var path = Path.Combine(f.ServiceStore.Paths.ServiceStateRoot, "runtime", "worker", "index-worker.lock");
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                held = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            try
            {
                protocol.Publish(request);
                if (scenario == "cancel") protocol.Record(request, "cancel", "cancelled", "test cancel");
                if (scenario == "terminal") protocol.Record(request, "outcome", "not_committed", "test terminal");
                if (scenario == "reload")
                {
                    protocol.RecoverInterrupted();
                    Require(protocol.Result(request, "cancel") == "cancelled" && protocol.Result(request, "outcome") == "interrupted", "Reload did not terminalize ownership.");
                }
                var accepted = ScopeServiceStopAdmission.TryAccept(f.ServiceStore, f.ServiceConfiguration, lease, scenario != "busy", now);
                Require(accepted == (scenario == "accepted" || scenario == "duplicate"), "Wrong stop admission disposition: " + scenario);
                if (scenario == "duplicate")
                    Require(!ScopeServiceStopAdmission.TryAccept(f.ServiceStore, f.ServiceConfiguration, lease, true, now), "Duplicate stop replayed.");
                Require(lease.Descriptor.LeaseState == "active", "Admission test altered lease without host exit.");
            }
            finally { held?.Dispose(); }
        }

        void ScopeOperation(string scenario)
        {
            var fixture = TransitionFixture.Create(parent, "operation-" + scenario, formalScope: true);
            var f = fixture.Binding;
            var activePath = Path.Combine(f.ServicePaths.PublicationRoot, "active-generation.json");
            var active = Encoding.UTF8.GetBytes("{\"schema\":\"resdb-base-active-generation-v1\",\"generation\":\"" + fixture.ParentGeneration + "\"}\n");
            File.WriteAllBytes(activePath, active);
            var store = new UnityResDBExternalControlStore(f.Root);
            var preview = store.PreviewPublishedScopeReplacement(BindingFixture.UnityVersion);
            var before = File.ReadAllBytes(f.EditorPaths.ConfigurationPath);
            using var process = Process.GetCurrentProcess();
            var operation = new UnityResDBScopeReplacementOperation(store, preview, BindingFixture.UnityVersion, process.MainModule!.FileName!);
            operation.Begin();
            FileStream? held = null;
            if (scenario == "drift") File.AppendAllText(activePath, " ");
            if (scenario == "lock")
                held = new FileStream(Path.Combine(f.ServiceStore.Paths.ServiceStateRoot, "service.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            try
            {
                if (scenario == "cancel") operation.Cancel(); else operation.Tick();
                Require(!operation.SuppressesLaunch && operation.AwaitingReadiness, "Operation did not release suppression to readiness.");
                Require(operation.BindingCommitted == (scenario == "success"), "Incorrect commit disposition.");
                if (scenario == "success") Require(File.ReadAllBytes(activePath).SequenceEqual(active), "Published Base lost.");
                else Require(File.ReadAllBytes(f.EditorPaths.ConfigurationPath).SequenceEqual(before) && operation.Error != null, "Refusal lost old binding or hid error.");
                operation.FinishReadiness(false, "focused injected readiness refusal");
                Require(operation.Terminal && operation.Error!.Contains("readiness failed"), "Restart failure hidden.");
            }
            finally { held?.Dispose(); }
        }

        void ChildExit()
        {
            var f = BindingFixture.Create(parent, "actual-child", roots: new[] { "Assets/Missing" });
            f.WriteEditorSession("open", 0, Guid.NewGuid().ToString("D"));
            using var process = Process.GetCurrentProcess();
            var host = process.MainModule!.FileName!;
            Process Start()
            {
                var info = new ProcessStartInfo(host) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true };
                if (Path.GetFileNameWithoutExtension(host).Equals("dotnet", StringComparison.OrdinalIgnoreCase)) info.ArgumentList.Add(typeof(Program).Assembly.Location);
                info.ArgumentList.Add("task314-idle-host"); info.ArgumentList.Add(f.Root);
                return Process.Start(info)!;
            }
            void WaitOwner(Process child)
            {
                var clock = Stopwatch.StartNew();
                while (clock.Elapsed < TimeSpan.FromSeconds(15))
                {
                    if (child.HasExited) throw new InvalidOperationException("Child exited early: " + child.StandardError.ReadToEnd());
                    var owner = ProjectServiceLease.ReadOwner(f.ServiceStore.Paths.ServiceStateRoot);
                    if (owner?.ProcessId == child.Id && owner.LeaseState == "active") return;
                    Thread.Sleep(30);
                }
                throw new TimeoutException("Owned fixture Service owner did not appear.");
            }
            using var child = Start();
            UnityResDBScopeReplacementOperation? operation = null;
            try
            {
                WaitOwner(child);
                File.WriteAllBytes(Path.Combine(f.Root, "ProjectSettings", "UnityResDBSettings.json"),
                    UnityResDBProjectBindingSettings.CreateAdoptionBytes(f.EditorConfiguration.ProjectId, new[] { "Assets/Narrow" }, Array.Empty<string>()));
                var store = new UnityResDBExternalControlStore(f.Root);
                operation = new UnityResDBScopeReplacementOperation(store, store.PreviewScopeTransition(BindingFixture.UnityVersion), BindingFixture.UnityVersion, host);
                operation.Begin();
                var clock = Stopwatch.StartNew();
                while (operation.SuppressesLaunch && clock.Elapsed < TimeSpan.FromSeconds(20)) { operation.Tick(); Thread.Sleep(30); }
                Require(child.WaitForExit(3000) && child.ExitCode == 0 && operation.BindingCommitted && operation.Error == null,
                    "Actual child graceful stop/commit failed: " + operation.Error + "; " + (child.HasExited ? child.StandardError.ReadToEnd() : "still running"));
                UnityResDBScopeServiceStop.RequireIdleFiles(f.EditorPaths.ResDbRoot, true);
                using var resumed = Start();
                try
                {
                    WaitOwner(resumed);
                    var config = f.ServiceStore.ReadFormalConfiguration();
                    Require(config.Roots.SequenceEqual(new[] { "Assets/Narrow" }), "Resume did not read resulting binding.");
                    var identity = new QueryTransport.ExternalQueryWireIdentity(config.ProjectId, config.InstanceId, config.ConfigurationHash);
                    _ = WaitForStatusAsync(identity, new TaskCompletionSource<int>().Task).GetAwaiter().GetResult();
                    operation.FinishReadiness(true, null);
                    Require(operation.Terminal && operation.Error == null, "Successful readiness not terminal.");
                }
                finally { StopFixture(resumed); }
            }
            finally { operation?.Cancel(); StopFixture(child); }

            void StopFixture(Process owned)
            {
                if (owned.HasExited) return;
                var config = f.ServiceStore.ReadConfiguration();
                var owner = ProjectServiceLease.ReadOwner(f.ServiceStore.Paths.ServiceStateRoot)!;
                if (owner.ProcessId != owned.Id) throw new InvalidOperationException("Fixture cleanup owner changed.");
                var protocol = new UnityResDBScopeServiceStop(f.EditorPaths.ResDbRoot);
                var old = protocol.Read(protocol.ActivePath);
                if (old != null && protocol.Result(old, "outcome") == null) protocol.Record(old, "outcome", "not_committed", "Fixture cleanup after primary failure.");
                var request = StopRequest(f, owner, process, DateTime.UtcNow);
                request["config_hash"] = config.ConfigurationHash; request["binding_sha256"] = config.RecordSha256;
                protocol.Publish(request);
                if (!owned.WaitForExit(5000)) throw new InvalidOperationException("Owned fixture refused graceful cleanup; no kill used.");
                protocol.Record(request, "outcome", "fixture_stopped", "Fixture cleanup observed exit.");
            }
        }
    }

    private static IDictionary<string, object> StopRequest(BindingFixture f, ServiceOwnerDescriptor owner, Process editor, DateTime now)
    {
        var executable = editor.MainModule!.FileName!;
        return UnityResDBJson.RequireObject(UnityResDBJson.Parse(UnityResDBJson.Serialize(UnityResDBJson.OrderedObject(
            UnityResDBJson.Member("schema", "resdb-scope-service-stop-request-v1"),
            UnityResDBJson.Member("operation_id", Guid.NewGuid().ToString("D")),
            UnityResDBJson.Member("project_id", f.EditorConfiguration.ProjectId), UnityResDBJson.Member("instance_id", f.EditorConfiguration.InstanceId),
            UnityResDBJson.Member("config_hash", f.EditorConfiguration.ConfigurationHash), UnityResDBJson.Member("binding_sha256", f.EditorConfiguration.RecordSha256),
            UnityResDBJson.Member("owner_launch_id", owner.LaunchId), UnityResDBJson.Member("owner_pid", owner.ProcessId),
            UnityResDBJson.Member("owner_start_ticks", owner.ProcessStartUtcTicks), UnityResDBJson.Member("runtime_path", executable),
            UnityResDBJson.Member("runtime_sha256", UnityResDBJson.Sha256Hex(File.ReadAllBytes(executable))),
            UnityResDBJson.Member("editor_pid", editor.Id), UnityResDBJson.Member("editor_start_ticks", editor.StartTime.ToUniversalTime().Ticks),
            UnityResDBJson.Member("created_ticks", now.Ticks), UnityResDBJson.Member("deadline_ticks", now.AddSeconds(30).Ticks)))), "test request");
    }
}
#endif
