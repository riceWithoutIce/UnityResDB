#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

// The harness prepares deterministic inputs; an ordinary Sidecar process owns
// the entire v5 worker, producer, writer and publication execution.
internal static class FormalBaseZeroDeferredContractTests
{
    private const string ProjectId = "11111111-1111-4111-8111-111111111111";
    private static readonly string Instance = new('2', 64), Config = new('3', 64);
    private const string Epoch = "44444444-4444-4444-8444-444444444444";
    private const string Scope = "Assets/ZeroDeferred";
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    internal static int Run(ProjectServicePaths paths) => RunAsync(paths).GetAwaiter().GetResult();

    private static async Task<int> RunAsync(ProjectServicePaths paths)
    {
        paths.AssertOwned(paths.RunRoot);
        if (Directory.Exists(paths.RunRoot)) throw new IOException("zero_deferred_attempt_occupied");
        Directory.CreateDirectory(paths.RunRoot);
        var passed = new List<string>();
        void Save(string name, object value) => File.WriteAllText(Path.Combine(paths.RunRoot, name), JsonSerializer.Serialize(value, Json) + "\n");
        try
        {
            var worker = Path.GetFullPath(Environment.GetEnvironmentVariable("RESDB_ZERO_DEFERRED_WORKER")
                ?? throw new InvalidDataException("RESDB_ZERO_DEFERRED_WORKER_missing"));
            Require(File.Exists(worker) && Path.GetFileName(worker) == "UnityResDB.Sidecar.exe", "ordinary_worker_missing");
            Require(!Directory.EnumerateFiles(Path.GetDirectoryName(worker)!, "*Harness*.dll").Any(), "ordinary_runtime_contains_harness");
            var binaryHashes = new[] { worker, Path.Combine(Path.GetDirectoryName(worker)!, "UnityResDB.ProjectService.Poc.dll"),
                Path.Combine(Path.GetDirectoryName(worker)!, "UnityResDB.FactAggregator.Poc.dll") }
                .ToDictionary(p => p, Hash);
            Save("ordinary-binaries.json", binaryHashes);
            // Keep the native SQLite filename below the Windows path limit;
            // the outer evidence RunId remains independent and fully recorded.
            var project = Path.Combine(paths.GeneratedRoot, "zd", "z-" + Guid.NewGuid().ToString("N")[..8]);
            if (Directory.Exists(project)) throw new IOException("generated_project_occupied");
            foreach (var directory in new[] { "Assets/ZeroDeferred", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(project, directory));
            var sourceRoot = Path.Combine(project, Scope);
            var samples = new[] {
                new Sample("a-empty.anim", new string('a',32), "Animation", Animation(), 0,4,0),
                new Sample("b-no-deferred.mat", new string('b',32), "Material", Material(false), 1,3,0),
                new Sample("c-deferred.mat", new string('c',32), "Material", Material(true), 1,3,2) };
            foreach (var sample in samples)
            {
                File.WriteAllText(Path.Combine(sourceRoot, sample.Name), sample.Source, new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(sourceRoot, sample.Name + ".meta"), "fileFormatVersion: 2\nguid: " + sample.Guid + "\n", new UTF8Encoding(false));
            }
            const string runId = "worker";
            var generated = new ProjectServicePaths(project, runId);
            var jobId = "job-" + Guid.NewGuid().ToString("N");
            var generation = Guid.NewGuid().ToString("D");
            var plan = new ManifestReconcilePlan(ManifestReconcileMode.Full, Array.Empty<ManifestReconcileReason>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
            var records = samples.Select(sample => {
                var source = new FileInfo(Path.Combine(sourceRoot, sample.Name)); var meta = new FileInfo(source.FullName + ".meta");
                return new ManifestRecord(Scope + "/" + sample.Name, Scope, sample.Guid, "yaml_candidate", ManifestRecordState.Indexed,
                    new(source.Length, source.LastWriteTimeUtc.Ticks, null), new(meta.Length, meta.LastWriteTimeUtc.Ticks, null));
            }).ToArray();
            var resolution = new string('9', 64);
            var manifest = ReconcileManifestStore.Publish(generated, Path.Combine(generated.ManifestJobsRoot, jobId),
                new(Config, new[] { new ManifestRootStamp(Scope, ManifestRootKind.Assets, resolution) }), records,
                new(new ExternalSortOptions(64, 8, 262144)));
            var receipt = new IndexWorkerManifestReceipt(IndexWorkerManifestReceipt.ExpectedSchema, ManifestInvariant.ComputeScopeHash(manifest.Descriptor.Scope),
                ManifestReconcilePlanner.ComputePlanHash(plan), IndexWorkerProtocol.ComputeSha256(manifest.DescriptorPath), 3, 3, true, null);
            var limits = new IndexWorkerLimits(1, 16, 4, 512, 524288, 16, 65536, 64 * 1024 * 1024, 32 * 1024 * 1024,
                1073741824, 0, 0, 30000, 0, 0, 1073741824, 60000, 60000, 0, 50, 5000, 0);
            var request = new IndexWorkerRequest(IndexWorkerRequest.FormalSchema, jobId, generation, manifest.DescriptorPath, plan, receipt,
                new[] { new IndexWorkerSourceRoot(Scope, sourceRoot, ManifestRootKind.Assets, resolution, false) },
                IndexWorkerPreviewProfileComposer.Compose(IndexWorkerParallelSettingsDocument.CreateDefault(ProjectId)), ProductionExecutionProfileSnapshot.CreatePoc(limits), true)
            {
                WorkerLaunchId = Guid.NewGuid().ToString("D"),
                FormalBase = new(ProjectId, Instance, Config, Epoch, new[] { "Material", "Animation" }, new[] { Scope }, Array.Empty<string>(), receipt.DescriptorSha256, receipt.ScopeHash)
            };
            IndexWorkerProtocol.WriteRequest(generated, request);
            var workerPaths = new IndexWorkerPaths(generated, jobId);
            Save("oracle.json", new { ProjectId, Instance, Config, Epoch, Scope, generation, generated_project = project, worker_run_id = runId, samples });
            var arguments = new[] { "worker", "--project-root", project, "--mode", "poc", "--run-id", runId, "--request", workerPaths.RequestPath };
            var info = new ProcessStartInfo(worker) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = paths.RunRoot };
            foreach (var argument in arguments) info.ArgumentList.Add(argument);
            using var process = Process.Start(info) ?? throw new InvalidDataException("ordinary_worker_start_failed");
            var startTicks = process.StartTime.ToUniversalTime().Ticks; var clock = Stopwatch.StartNew();
            var outputs = Task.WhenAll(Drain(process.StandardOutput, Path.Combine(paths.RunRoot, "worker-stdout.log")), Drain(process.StandardError, Path.Combine(paths.RunRoot, "worker-stderr.log")));
            var killed = false;
            try
            {
                while (!process.WaitForExit(50))
                {
                    if (outputs.IsFaulted) await outputs;
                    process.Refresh();
                    if (clock.ElapsedMilliseconds > 30000 || process.WorkingSet64 > 2147483648)
                        throw new InvalidDataException("ordinary_worker_control_budget");
                }
            }
            finally
            {
                if (!process.HasExited)
                {
                    Require(process.StartTime.ToUniversalTime().Ticks == startTicks && process.MainModule?.FileName == worker, "owned_worker_identity_changed");
                    process.Kill(false); killed = true;
                    if (!process.WaitForExit(5000)) throw new InvalidDataException("owned_worker_exit_unconfirmed");
                }
                await outputs;
                Save("worker-process.json", new { pid = process.Id, start_ticks = startTicks, executable = worker, arguments,
                    exit_code = process.ExitCode, elapsed_ms = clock.ElapsedMilliseconds, killed, ordinary_runtime = true, target_writes = 0 });
            }
            var result = IndexWorkerProtocol.ReadResult(generated, workerPaths.ResultPath);
            File.Copy(workerPaths.ResultPath, Path.Combine(paths.RunRoot, "worker-result.json"));
            Require(process.ExitCode == 0 && result.Published && result.State == IndexWorkerTerminalState.Published && result.FormalBase != null,
                "ordinary_worker_not_published:" + result.FailureCode + ":" + result.FailureMessage);
            Require(result.MaximumParserConcurrency == 1 && result.AggregatorWriterConnectionCount == 1 && result.AggregatorWriterLoopCount == 1,
                "ordinary_worker_ownership_changed");
            Require(result.FormalBase!.Coverage?.ExpectedCount == 3 && result.FormalBase.Coverage.CompleteCount == 3, "formal_coverage_not_complete");
            using (var session = FormalResourceBaseQuerySession.OpenActive(workerPaths.PublicationRoot, ProjectId, Instance, Config))
            {
                Require(session.Generation == generation && session.BuildEpoch == Epoch, "published_generation_identity_drift");
                foreach (var sample in samples)
                {
                    var value = session.GetBase(sample.Guid);
                    Require(value.Result.Status == "Complete" && value.Result.CanCommit && value.Identity.ResourceType == sample.Type &&
                        value.Identity.SourceHash == Hash(Path.Combine(sourceRoot, sample.Name)) && value.Facts.Count == sample.Facts &&
                        value.Diagnostics.Count == sample.Diagnostics && value.Deferred.Count == sample.Deferred, "published_payload_differs:" + sample.Name);
                    if (sample.Deferred > 0)
                        Require(value.Deferred.Select(d => d.FieldPath).SequenceEqual(new[] {
                            "document[0]/object[21:2100000]/Material.m_SavedProperties.m_Floats",
                            "document[0]/object[21:2100000]/Material.m_SavedProperties.m_Colors" }), "deferred_fields_changed");
                    Save(sample.Name + ".query.json", value); passed.Add(sample.Name);
                }
            }
            using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Path.Combine(workerPaths.PublicationRoot, "generations", generation, "resdb.sqlite"), Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString()))
            {
                connection.Open(); using var command = connection.CreateCommand(); command.CommandText = "PRAGMA user_version";
                Require(Convert.ToInt64(command.ExecuteScalar()) == 5, "native_schema_changed");
                command.CommandText = "SELECT schema_version FROM formal_base_snapshot WHERE singleton=1";
                Require(Convert.ToInt64(command.ExecuteScalar()) == 1, "formal_schema_changed");
            }
            AssertDescriptorGuard(paths.RunRoot); passed.Add("storage_rejects_spurious_or_missing_descriptor");
            foreach (var pair in binaryHashes) Require(Hash(pair.Key) == pair.Value, "ordinary_binary_drift");
            Save("receipt.json", new { status = "PASS", controls = passed, passed = 4, ordinary_workers = 1, generated_resources = 3,
                scope = Scope, target_writes = 0, unity_launches = 0, service_launches = 0, real_sample_reads = 0, native_version = 5, formal_version = 1 });
            Console.WriteLine("Formal zero-deferred controls: 4/4 (one ordinary worker, three generated resources)"); return 0;
        }
        catch (Exception error)
        {
            Save("STOP.json", new { status = "FAILURE_STOP", controls_passed = passed, error = error.ToString(), target_writes = 0, service_launches = 0, unity_launches = 0 });
            Console.Error.WriteLine(error); return 1;
        }
    }

    private sealed record Sample(string Name, string Guid, string Type, string Source, int Facts, int Diagnostics, int Deferred);
    private static void AssertDescriptorGuard(string root)
    {
        using var store = new FormalBaseSnapshotStore(Path.Combine(root, "guard.sqlite"), ResourceBaseStorageProfile.Formal, ProjectId, Instance, Config, Epoch);
        var identity = new FormalBaseIdentity(new string('e',32), Scope + "/guard.mat", new string('f',64), Epoch, "material-base-v1", "resdb-base-facts-v1", "resdb-enrichment-facts-v1", "Material");
        store.AddExpected(identity);
        foreach (var message in new[] {
            new FormalBaseResultMessage(new(identity, "Complete", true), "zero-spurious", 0, 0, 0, identity),
            new FormalBaseResultMessage(new(identity, "Complete", true), "deferred-missing", 0, 0, 1, null),
            new FormalBaseResultMessage(new(identity, "Complete", true), "deferred-wrong", 0, 0, 1, identity with { SourceHash = new string('0',64) }) })
        {
            try { store.AddCompletion(message); throw new InvalidOperationException("descriptor_guard_was_bypassed"); }
            catch (InvalidDataException exception) when (exception.Message == "formal_base_completion_identity_or_descriptor") { }
        }
    }
    private static async Task Drain(StreamReader reader, string path)
    {
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        var buffer = new char[2048]; var total = 0; int count;
        while ((count = await reader.ReadAsync(buffer)) > 0)
        {
            var bytes = Encoding.UTF8.GetBytes(buffer, 0, count); total += bytes.Length;
            if (total > 4194304) throw new InvalidDataException("worker_control_log_budget");
            await file.WriteAsync(bytes);
        }
    }
    private static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(); }
    private static void Require(bool value, string message) { if (!value) throw new InvalidDataException(message); }
    private static string Header(string kind, string classId, string anchor) => "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!" + classId + " &" + anchor + "\n" + kind + ":\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n";
    private static string Animation() => Header("AnimationClip", "74", "7400000") + "  m_Name: Empty\n  m_PPtrCurves: []\n  m_FloatCurves: []\n  m_AnimationClipSettings:\n    m_AdditiveReferencePoseClip: {fileID: 0}\n  m_Events: []\n";
    private static string Material(bool deferred) => Header("Material", "21", "2100000") + "  m_Name: Material\n  m_Shader: {fileID: 4800000, guid: dddddddddddddddddddddddddddddddd, type: 3}\n  m_SavedProperties:\n    m_TexEnvs: []\n" +
        (deferred ? "    m_Floats:\n    - _Cutoff: 0.5\n    m_Colors:\n    - _Color: {r: 1, g: 1, b: 1, a: 1}\n" : "");
}
#endif
