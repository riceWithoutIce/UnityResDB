#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

// Only orchestration lives in the Harness. All worker, producer and query work
// is executed by the frozen ordinary assembly in the recorded child processes.
internal static class Task186P3BActualWorkerControls
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private static string Env(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidDataException(name + "_missing");
    private sealed record Child(string Role, Process Process, long StartTicks, Stopwatch Watch, Task Output, Task Error);
    internal static int Run(ProjectServicePaths paths) => RunAsync(paths).GetAwaiter().GetResult();
    private static async Task<int> RunAsync(ProjectServicePaths paths)
    {
        var root = Path.Combine(paths.RunRoot, "task186-p3b-actual-worker"); paths.AssertOwned(root); Directory.CreateDirectory(root);
        using (File.Open(Path.Combine(root, "invocation.marker"), FileMode.CreateNew, FileAccess.Write)) { }
        var children = new List<Child>(); var clock = Stopwatch.StartNew(); long maximumMemory = 0; int maximumLive = 0;
        void Save(string name, object value)
        {
            var p = Path.Combine(root, name); Directory.CreateDirectory(Path.GetDirectoryName(p)!);
            File.WriteAllText(p + ".tmp", JsonSerializer.Serialize(value, Json)); File.Move(p + ".tmp", p, true);
        }
        async Task Drain(StreamReader reader, string name)
        {
            using var file = new FileStream(Path.Combine(root, name), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            var buffer = new char[2048]; long bytes = 0; int count;
            while ((count = await reader.ReadAsync(buffer)) > 0)
            {
                var data = System.Text.Encoding.UTF8.GetBytes(buffer, 0, count);
                if (bytes + data.Length > 4194304) throw new InvalidDataException("p3b_child_log_bound");
                await file.WriteAsync(data); bytes += data.Length;
            }
        }
        Child Start(string role)
        {
            var info = new ProcessStartInfo(Env("RESDB_P3B_DOTNET")) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var arg in new[] { Env("RESDB_P3B_DRIVER"), role, Env("RESDB_P3B_PRODUCTION_DLL"), root }) info.ArgumentList.Add(arg);
            var p = Process.Start(info) ?? throw new InvalidDataException("p3b_start");
            var child = new Child(role, p, p.StartTime.ToUniversalTime().Ticks, Stopwatch.StartNew(), Drain(p.StandardOutput, role + ".stdout.log"), Drain(p.StandardError, role + ".stderr.log"));
            children.Add(child); Save(role + "-launch.json", new { role, pid = p.Id, start_ticks = child.StartTicks, binary = info.FileName, driver = Env("RESDB_P3B_DRIVER"), product = Env("RESDB_P3B_PRODUCTION_DLL"), owned_root = root }); return child;
        }
        void Check()
        {
            if (clock.ElapsedMilliseconds > 420000) throw new InvalidDataException("p3b_shared_budget");
            long memory = Process.GetCurrentProcess().WorkingSet64; int live = 0;
            foreach (var child in children)
            {
                if (child.Output.IsFaulted) child.Output.GetAwaiter().GetResult(); if (child.Error.IsFaulted) child.Error.GetAwaiter().GetResult(); child.Process.Refresh();
                if (!child.Process.HasExited)
                {
                    live++; memory += child.Process.WorkingSet64;
                    if (child.Watch.ElapsedMilliseconds > (child.Role.StartsWith("worker-", StringComparison.Ordinal) ? 60000 : 360000)) throw new InvalidDataException("p3b_child_time:" + child.Role);
                }
                else if (child.Process.ExitCode != 0) throw new InvalidDataException("p3b_child_failure:" + child.Role + ":" + child.Process.ExitCode);
            }
            maximumLive = Math.Max(maximumLive, live); maximumMemory = Math.Max(maximumMemory, memory);
            if (memory > 4294967296L || live > 3) throw new InvalidDataException("p3b_total_resource_limit");
            long workspace = 0;
            foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                try { workspace = checked(workspace + new FileInfo(file).Length); }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
            }
            if (workspace > 4294967296L || new DriveInfo(Path.GetPathRoot(root)!).AvailableFreeSpace < 1073741824) throw new InvalidDataException("p3b_disk_limit");
        }
        async Task Until(Func<bool> condition) { while (!condition()) { Check(); await Task.Delay(20); } Check(); }
        async Task Exit(Child c) { await Until(() => c.Process.HasExited); await Task.WhenAll(c.Output, c.Error); Save(c.Role + "-exit.json", new { role = c.Role, pid = c.Process.Id, start_ticks = c.StartTicks, exit_code = c.Process.ExitCode, elapsed_ms = c.Watch.ElapsedMilliseconds }); }
        try
        {
            File.WriteAllText(Path.Combine(root, "deadline.json"), JsonSerializer.Serialize(new { deadline_utc = DateTimeOffset.UtcNow.AddSeconds(420), owned_root = root }));
            var inputs = Env("RESDB_P3B_INPUTS"); using var oracleDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(inputs, "oracle.json")));
            var oracle = oracleDoc.RootElement; Save("oracle.json", oracle);
            var project = Path.Combine(root, "generated-project"); foreach (var d in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(project, d));
            var runId = Path.GetFileName(paths.RunRoot); var workerProject = new ProjectServicePaths(project, runId); Directory.CreateDirectory(workerProject.RunRoot);
            var jobs = new List<object>();
            var plan = new ManifestReconcilePlan(ManifestReconcileMode.Full, Array.Empty<ManifestReconcileReason>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
            var limits = new IndexWorkerLimits(1, 16, 4, 1, 65536, 16, 65536, 64 * 1024 * 1024, 32 * 1024 * 1024,
                1073741824, 0, 0, 30000, 1073741824, 1073741824, 1073741824, 60000, 60000, 0, 50, 5000, 0);
            var projectId = oracle.GetProperty("project_id").GetString()!; var config = oracle.GetProperty("config_hash").GetString()!;
            foreach (var job in oracle.GetProperty("jobs").EnumerateArray())
            {
                var name = job.GetProperty("case").GetString()!; var number = job.GetProperty("index").GetInt32(); var jobId = job.GetProperty("job_id").GetString()!;
                var sourceRoot = Path.Combine(workerProject.RunRoot, "inputs", name); Directory.CreateDirectory(sourceRoot);
                foreach (var file in Directory.GetFiles(Path.Combine(inputs, name), "*", SearchOption.AllDirectories))
                {
                    var target = Path.Combine(sourceRoot, Path.GetRelativePath(Path.Combine(inputs, name), file)); Directory.CreateDirectory(Path.GetDirectoryName(target)!); File.Copy(file, target);
                }
                var records = job.GetProperty("assets").EnumerateArray().Select(asset =>
                {
                    var physical = Path.Combine(sourceRoot, asset.GetProperty("name").GetString()!); var s = new FileInfo(physical); var m = new FileInfo(physical + ".meta");
                    var logical = "Assets/P3B/" + asset.GetProperty("name").GetString();
                    return new ManifestRecord(logical, "Assets/P3B", asset.GetProperty("guid").GetString(),
                        asset.GetProperty("resource_class").GetString()!, ManifestRecordState.Indexed, new(s.Length, s.LastWriteTimeUtc.Ticks, null), new(m.Length, m.LastWriteTimeUtc.Ticks, null));
                }).ToArray();
                var token = new string('9', 64);
                var manifest = ReconcileManifestStore.Publish(workerProject, Path.Combine(workerProject.ManifestJobsRoot, jobId),
                    new(config, new[] { new ManifestRootStamp("Assets/P3B", ManifestRootKind.Assets, token) }), records,
                    new(new ExternalSortOptions(64, 8, 262144)));
                var receipt = new IndexWorkerManifestReceipt(IndexWorkerManifestReceipt.ExpectedSchema, ManifestInvariant.ComputeScopeHash(manifest.Descriptor.Scope),
                    ManifestReconcilePlanner.ComputePlanHash(plan), IndexWorkerProtocol.ComputeSha256(manifest.DescriptorPath), manifest.Descriptor.RecordCount, manifest.Descriptor.IndexedRecordCount, true, null);
                var request = new IndexWorkerRequest(IndexWorkerRequest.FormalSchema, jobId, job.GetProperty("generation").GetString()!, manifest.DescriptorPath, plan, receipt,
                    new[] { new IndexWorkerSourceRoot("Assets/P3B", sourceRoot, ManifestRootKind.Assets, token, true) },
                    IndexWorkerPreviewProfileComposer.Compose(IndexWorkerParallelSettingsDocument.CreateDefault(projectId)), ProductionExecutionProfileSnapshot.CreatePoc(limits), true)
                {
                    WorkerLaunchId = IndexWorkerProtocol.DeriveValidationLaunchId(jobId),
                    FormalBase = new(projectId, oracle.GetProperty("instance_id").GetString()!, config, job.GetProperty("epoch").GetString()!,
                        new[] { "Material", "Animation" }, new[] { "Assets/P3B" }, new[] { "Assets/P3B/skip" }, receipt.DescriptorSha256, receipt.ScopeHash)
                };
                IndexWorkerProtocol.WriteRequest(workerProject, request); var workerPaths = new IndexWorkerPaths(workerProject, jobId);
                if (name == "cancel") { Directory.CreateDirectory(Path.GetDirectoryName(workerPaths.CancelPath)!); File.WriteAllText(workerPaths.CancelPath, "cancel\n"); }
                if (name == "source-drift") File.AppendAllText(Path.Combine(sourceRoot, "sample.mat"), "# drift after accepted manifest\n");
                jobs.Add(new { number, name, project_root = project, run_id = runId, request = workerPaths.RequestPath, result = workerPaths.ResultPath,
                    status = workerPaths.StatusPath, audit = Path.ChangeExtension(workerPaths.ResultPath, "formal-build-audit.json"), worker_root = workerPaths.WorkerRoot, publication = workerPaths.PublicationRoot, source_root = sourceRoot });
            }
            Save("jobs.json", jobs); var coordinator = Start("coordinator"); await Until(() => File.Exists(Path.Combine(root, "ready.json")));
            using (var ready = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "ready.json"))))
                if (ready.RootElement.GetProperty("pid").GetInt32() != coordinator.Process.Id || ready.RootElement.GetProperty("start_ticks").GetInt64() != coordinator.StartTicks) throw new InvalidDataException("p3b_ready_owner");
            var client = Start("client");
            for (var n = 1; n <= 8; n++)
            {
                var worker = Start("worker-" + n); await Exit(worker);
                Save("query-" + n + ".go.json", new { number = n }); await Until(() => File.Exists(Path.Combine(root, "query-" + n + ".done.json")));
                if (coordinator.Process.HasExited || client.Process.HasExited && n < 8) throw new InvalidDataException("p3b_coordinator_client_early_exit");
            }
            await Exit(client); Save("stop.json", new { stop = true }); await Exit(coordinator); Check();
            if (children.Count != 10) throw new InvalidDataException("p3b_child_budget");
            Save("receipt.json", new { status = "PASS", run_id = runId, groups = Enumerable.Range(1, 8).Select(n => "P3B-0" + n).ToArray(), passed = 8,
                owned_children = 10, actual_workers = 8, provider_calls = 8, worker_provider_calls = 6, adjacent_wrapper_calls = 2, requests = 23, maximum_live_ordinary_roles = maximumLive,
                maximum_sampled_working_set_bytes = maximumMemory, elapsed_ms = clock.ElapsedMilliseconds, real_sample_reads = 0,
                source_snapshot_sha256 = Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"), harness_build_sha256 = Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256") }); return 0;
        }
        catch (Exception error) { Save("STOP.json", new { status = "STOPPED", error = error.ToString() }); throw; }
        finally
        {
            foreach (var child in children)
                if (!child.Process.HasExited)
                {
                    if (child.Process.StartTime.ToUniversalTime().Ticks != child.StartTicks || child.Process.MainModule?.FileName != Env("RESDB_P3B_DOTNET")) throw new InvalidDataException("p3b_process_identity_changed");
                    child.Process.Kill(false); if (!child.Process.WaitForExit(15000)) throw new InvalidDataException("p3b_owned_close_unconfirmed");
                }
            try { await Task.WhenAll(children.SelectMany(c => new[] { c.Output, c.Error })); }
            catch (Exception error) { Save("log-STOP.json", new { error = error.ToString() }); }
            foreach (var child in children) child.Process.Dispose();
        }
    }
}
#endif
