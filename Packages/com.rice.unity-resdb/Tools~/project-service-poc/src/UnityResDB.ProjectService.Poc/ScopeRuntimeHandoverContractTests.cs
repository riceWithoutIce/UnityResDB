#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Rice.UnityResDB.QueryTransport;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.ProjectService;

internal static partial class ProjectBindingAdmissionContractTests
{
    internal static int RunScopeHandover(ProjectServicePaths parent)
    {
        Directory.CreateDirectory(parent.RunRoot);
        var results = new List<ContractFixtureResult>();
        results.Add(RunOne("scope_actual_production_formal_host_two_full_handover", () => Actual().GetAwaiter().GetResult()));
        foreach (var scenario in new[] { "wrong_producer", "precommit_failure", "postcommit_failure", "producer_lock" })
            results.Add(RunOne("scope_handover_" + scenario, () => Negative(scenario)));
        File.WriteAllText(Path.Combine(parent.RunRoot, "scope-handover-results.json"), JsonSerializer.Serialize(results));
        Console.WriteLine($"Scope runtime handover: {results.Count(r => r.Passed)}/{results.Count}");
        return results.All(r => r.Passed) ? 0 : 1;

        void Negative(string scenario)
        {
            var f = BindingFixture.Create(parent, "handover-" + scenario);
            var journal = new UnityResDBFormalObservationJournal(f.EditorPaths.ResDbRoot, f.EditorConfiguration.ProjectId,
                f.EditorConfiguration.InstanceId, f.EditorConfiguration.ConfigurationHash);
            using var self = Process.GetCurrentProcess();
            var p = journal.StartProducer(Guid.NewGuid().ToString("D"), self.Id, new DateTimeOffset(self.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
            journal.Heartbeat(UnityResDBFormalObservationJournal.S(p, "producer_epoch"), "observing");
            if (scenario == "postcommit_failure") UnityResDBFormalObservationCapture.Tick(f.EditorPaths, f.EditorConfiguration);
            var producerPath = Path.Combine(journal.Root, "producer.json");
            if (scenario == "wrong_producer")
            {
                var v = journal.ReadProducer(); v["config_hash"] = new string('a', 64); journal.Save(producerPath, v, true);
            }
            var producer = File.ReadAllBytes(producerPath);
            var active = Path.Combine(f.ServicePaths.PublicationRoot, "active-generation.json");
            Directory.CreateDirectory(Path.GetDirectoryName(active)!);
            File.WriteAllText(active, "{\"schema\":\"resdb-base-active-generation-v1\",\"generation\":\"" + Guid.NewGuid().ToString("D") + "\"}\n");
            var activeBytes = File.ReadAllBytes(active);
            File.WriteAllBytes(Path.Combine(f.Root, "ProjectSettings", "UnityResDBSettings.json"), UnityResDBProjectBindingSettings.CreateAdoptionBytes(
                f.EditorConfiguration.ProjectId, new[] { "Assets/Narrow" }, Array.Empty<string>()));
            var store = new UnityResDBExternalControlStore(f.Root);
            var preview = store.PreviewPublishedScopeReplacement(BindingFixture.UnityVersion);
            IDisposable? locked = scenario == "producer_lock" ? journal.Lock() : null;
            try
            {
                var failure = ObserveFailure(() => new UnityResDBProjectBindingTransition(f.EditorPaths).CompletePublishedScopeReplacement(
                    f.EditorConfiguration.ToCanonicalBytes(), preview.Target, point =>
                    {
                        if (scenario == "precommit_failure" && point == UnityResDBProjectBindingTransitionPoint.BeforeActiveCommit ||
                            scenario == "postcommit_failure" && point == UnityResDBProjectBindingTransitionPoint.AfterActiveCommit)
                            throw new InvalidOperationException("focused_scope_failure");
                    }), scenario);
                Require(failure != null && File.ReadAllBytes(active).SequenceEqual(activeBytes) && File.ReadAllBytes(producerPath).SequenceEqual(producer), "Failed handover lost old bytes.");
            }
            finally { locked?.Dispose(); }
            var current = File.ReadAllBytes(f.EditorPaths.ConfigurationPath);
            Require(current.SequenceEqual(scenario == "postcommit_failure" ? preview.Target.ToCanonicalBytes() : f.EditorConfiguration.ToCanonicalBytes()), "Wrong commit boundary.");
            if (scenario == "postcommit_failure")
            {
                var next = UnityResDBExternalProjectConfiguration.ParseCanonical(current);
                UnityResDBFormalObservationCapture.Tick(f.EditorPaths, next);
                var handover = UnityResDBScopeHandover.Load(f.EditorPaths.ResDbRoot, current)!;
                Require(File.ReadAllBytes(Path.Combine(handover.ArchivePath, "producer.retired.json")).SequenceEqual(producer), "Retired producer changed.");
                var newJournal = new UnityResDBFormalObservationJournal(f.EditorPaths.ResDbRoot, next.ProjectId, next.InstanceId, next.ConfigurationHash);
                Require(UnityResDBFormalObservationJournal.S(newJournal.ReadProducer(), "config_hash") == next.ConfigurationHash, "Committed capture failed new config.");
            }
            using (journal.Lock()) { }
        }

        async Task Actual()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(180)); var token = timeout.Token;
            var f = BindingFixture.Create(parent, "formal-handover");
            var evidence = Path.Combine(f.Root, "handover-evidence"); Directory.CreateDirectory(evidence);
            var ordinary = Environment.GetEnvironmentVariable("RESDB_TASK318_PRODUCTION_DLL") ?? throw new InvalidDataException("production_host_required");
            var materialGuid = new string('a', 32); var source = Path.Combine(f.Root, "Assets", "Narrow", "sample.mat");
            Directory.CreateDirectory(Path.GetDirectoryName(source)!);
            File.WriteAllText(source, "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n  m_Name: Scope\n  m_Shader: {fileID: 4800000, guid: " + new string('b', 32) + ", type: 3}\n", new UTF8Encoding(false));
            File.WriteAllText(source + ".meta", "fileFormatVersion: 2\nguid: " + materialGuid + "\n", new UTF8Encoding(false));
            var configuration = f.ServiceStore.ReadFormalConfiguration();
            var editorConfiguration = f.EditorConfiguration;
            var editorStore = new UnityResDBExternalControlStore(f.Root);
            using var self = Process.GetCurrentProcess();
            var session = Guid.NewGuid().ToString("D"); long sequence = 0;
            var sync = new object(); var stopHeartbeat = new CancellationTokenSource(); Exception? heartbeatFailure = null;
            Process? live = null; var hosts = new List<(Process Process, Task<string> Out, Task<string> Error)>();
            void Session(string state)
            {
                var value = new ExternalEditorSession(configuration.ConfigurationHash, self.Id,
                    new DateTimeOffset(self.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds(), configuration.InstanceId,
                    configuration.PackageVersion, configuration.ProjectId, ++sequence, session,
                    ExternalControlProtocol.EditorSessionSchema, state, ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow));
                ExternalControlProtocol.WriteCanonical(f.ServiceStore.Paths, f.ServiceStore.Paths.EditorSessionPath, value,
                    replace: File.Exists(f.ServiceStore.Paths.EditorSessionPath));
            }
            var heartbeat = Task.Run(async () =>
            {
                try
                {
                    while (!stopHeartbeat.IsCancellationRequested)
                    {
                        lock (sync) { UnityResDBFormalObservationCapture.Tick(f.EditorPaths, editorConfiguration); Session("open"); }
                        await Task.Delay(120, stopHeartbeat.Token);
                    }
                }
                catch (OperationCanceledException) when (stopHeartbeat.IsCancellationRequested) { }
                catch (Exception e) { heartbeatFailure = e; }
            });
            async Task Wait(string label, Func<bool> condition, int ms = 30000)
            {
                var clock = Stopwatch.StartNew();
                while (true)
                {
                    token.ThrowIfCancellationRequested();
                    if (heartbeatFailure != null) throw new InvalidDataException("fixture_heartbeat", heartbeatFailure);
                    if (live?.HasExited == true) throw new InvalidDataException("formal_host_early_exit: " + await hosts.Last().Error);
                    try { if (condition()) return; }
                    catch (IOException e) when ((e.HResult & 0xffff) is 32 or 33) { }
                    if (clock.ElapsedMilliseconds > ms) throw new TimeoutException("scope_fixture_" + label);
                    await Task.Delay(40, token);
                }
            }
            async Task Start()
            {
                var info = new ProcessStartInfo("C:/Program Files/dotnet/dotnet.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                foreach (var arg in new[] { ordinary, "service", "--project-root", f.Root, "--formal-base" }) info.ArgumentList.Add(arg);
                live = Process.Start(info)!; hosts.Add((live, live.StandardOutput.ReadToEndAsync(), live.StandardError.ReadToEndAsync()));
                await Wait("owner", () => ProjectServiceLease.ReadOwner(f.ServiceStore.Paths.ServiceStateRoot) is { LeaseState: "active" } o && o.ProcessId == live.Id, 10000);
                await Wait("ready", () => f.ServiceStore.ReadStatusV3(configuration) != null, 10000);
                await Task.Delay(300, token);
            }
            async Task Activate()
            {
                var target = UnityResDBProductionExecutionProfileRegistry.Profiles.Single(p => p.Target.ProfileId == "formal_base").Target;
                var request = editorStore.EnqueueProductionExecutionProfileActivation(target, BindingFixture.UnityVersion, DateTime.UtcNow);
                await Wait("profile", () => editorStore.TryReadProfileActivationAck(out var ack, out _) && ack.CommandId == request.CommandId && ack.Disposition == "activated");
            }
            async Task Full(string label)
            {
                var command = editorStore.Enqueue(UnityResDBExternalCommandKind.FastFullRebuild, BindingFixture.UnityVersion, DateTime.UtcNow, stopBudgetMilliseconds: 120000);
                await Wait(label, () => f.ServiceStore.ReadAck(ExternalCommandSlot.Index, configuration) is { Disposition: "published" } a && a.CommandId == command.CommandId, 60000);
                var observer = new FormalBaseObservationStore(f.ServicePaths, configuration);
                await Wait(label + "_fresh", () => observer.CaptureSnapshot(token).Online, 5000);
            }
            FormalBaseQueryPipeClient Client(ExternalProjectConfiguration c) => new(new(c.ProjectId, c.InstanceId, c.ConfigurationHash));
            async Task<FormalBaseQueryEnvelope> Query(string label, string operation, bool fresh = false)
            {
                var response = operation == "search_base" ? await Client(configuration).CallObservedPageAsync(operation, query: "Assets/", token: token) :
                    await Client(configuration).CallObservedAsync(operation, operation == "get_base" ? materialGuid : null, fresh, token: token);
                File.WriteAllBytes(Path.Combine(evidence, label + ".json"), response.Bytes);
                return FormalBaseQueryCodec.Decode(response.Bytes, new(token));
            }
            try
            {
                await Start(); await Activate(); await Full("old_full");
                var old = await Query("01-old-current", "get_base");
                Require(old.Ok && old.Result is FormalBaseWireObserved { Data: FormalBaseWireResource }, "Old Base query failed.");
                using var oldReader = FormalResourceBaseQuerySession.OpenActive(f.ServicePaths.PublicationRoot, configuration.ProjectId, configuration.InstanceId, configuration.ConfigurationHash);
                var oldResource = oldReader.GetBase(materialGuid); var oldGeneration = oldReader.Generation;
                var oldDatabase = Path.Combine(f.ServicePaths.PublicationRoot, "generations", oldGeneration, "resdb.sqlite");
                var oldDatabaseBytes = File.ReadAllBytes(oldDatabase);
                var pointer = Path.Combine(f.ServicePaths.PublicationRoot, "active-generation.json"); var oldPointer = File.ReadAllBytes(pointer);
                var producer = Path.Combine(f.EditorPaths.ResDbRoot, "control", "formal-base-observation-v1", "producer.json");
                byte[] oldProducer;
                Dictionary<string, string> oldEpochFiles;
                UnityResDBScopeReplacementOperation operation;
                lock (sync)
                {
                    oldProducer = File.ReadAllBytes(producer);
                    var oldJournal = new UnityResDBFormalObservationJournal(f.EditorPaths.ResDbRoot, configuration.ProjectId, configuration.InstanceId, configuration.ConfigurationHash);
                    var epochPath = oldJournal.EpochPath(UnityResDBFormalObservationJournal.S(oldJournal.ReadProducer(), "queue_epoch"), "head.json");
                    oldEpochFiles = Directory.GetFiles(Path.GetDirectoryName(epochPath)!, "*", SearchOption.AllDirectories)
                        .ToDictionary(path => path, path => UnityResDBJson.Sha256Hex(File.ReadAllBytes(path)));
                    File.WriteAllBytes(Path.Combine(f.Root, "ProjectSettings", "UnityResDBSettings.json"), UnityResDBProjectBindingSettings.CreateAdoptionBytes(
                        editorConfiguration.ProjectId, new[] { "Assets/Narrow" }, Array.Empty<string>()));
                    operation = new UnityResDBScopeReplacementOperation(editorStore,
                        editorStore.PreviewPublishedScopeReplacement(BindingFixture.UnityVersion), BindingFixture.UnityVersion, self.MainModule!.FileName!);
                    operation.Begin();
                    var clock = Stopwatch.StartNew();
                    while (operation.SuppressesLaunch && clock.ElapsedMilliseconds < 15000) { operation.Tick(); Thread.Sleep(25); }
                    Require(operation.BindingCommitted && operation.Error == null && live!.WaitForExit(3000) && live.ExitCode == 0, "Formal host graceful stop/commit: " + operation.Error);
                    live = null;
                    configuration = f.ServiceStore.ReadFormalConfiguration();
                    editorConfiguration = UnityResDBExternalProjectConfiguration.ParseCanonical(File.ReadAllBytes(f.EditorPaths.ConfigurationPath));
                    UnityResDBFormalObservationCapture.Tick(f.EditorPaths, editorConfiguration); Session("open");
                }
                Require(File.ReadAllBytes(pointer).SequenceEqual(oldPointer) && File.ReadAllBytes(oldDatabase).SequenceEqual(oldDatabaseBytes), "Old Base modified during handover.");
                var handover = UnityResDBScopeHandover.Load(f.EditorPaths.ResDbRoot, editorConfiguration.ToCanonicalBytes())!;
                Require(File.ReadAllBytes(Path.Combine(handover.ArchivePath, "producer.retired.json")).SequenceEqual(oldProducer), "Old producer not exactly retired.");
                Require(!File.ReadAllBytes(producer).SequenceEqual(oldProducer), "New producer missing.");
                await Start(); operation.FinishReadiness(true, null);
                var observer = new FormalBaseObservationStore(f.ServicePaths, configuration);
                await Wait("baseline_required", () => observer.CaptureSnapshot(token) is { Online: true, Reason: "baseline_required" }, 5000);
                var baseline = await Query("02-new-scope-status", "status");
                Require(baseline.Ok && baseline.Result is FormalBaseWireObserved { Data: FormalBaseWireStatus { Available: false, Reason: "scope_baseline_required" }, Freshness.Reason: "baseline_required" }, "Retained scope status not baseline-required.");
                foreach (var op in new[] { "get_base", "search_base" })
                {
                    var refused = await Query("03-refuse-old-" + op, op); Require(!refused.Ok && refused.Error?.Code == "query_unavailable", "Old Base silently served.");
                }
                var retainedBefore = File.ReadAllBytes(pointer);
                File.AppendAllText(pointer, " ");
                var drift = ObserveFailure(() => ProductionProjectServiceHost.ObserveFormalGeneration(f.ServicePaths, configuration, token), "retained pointer drift");
                Require(drift != null, "Retained pointer drift admitted."); File.WriteAllBytes(pointer, retainedBefore);
                var receiptPath = Path.Combine(handover.ArchivePath, "handover.json"); var receiptBytes = File.ReadAllBytes(receiptPath);
                File.AppendAllText(receiptPath, " ");
                Require(ObserveFailure(() => ProductionProjectServiceHost.ObserveFormalGeneration(f.ServicePaths, configuration, token), "receipt drift") != null, "Receipt drift admitted.");
                File.WriteAllBytes(receiptPath, receiptBytes);
                var foreign = configuration with { ProjectId = Guid.NewGuid().ToString("D") };
                Require(ObserveFailure(() => FormalBaseScopeHandover.IsRetained(f.ServicePaths.PublicationRoot, foreign.ProjectId, foreign.InstanceId, foreign.ConfigurationHash), "foreign retained identity") != null, "Foreign retained identity admitted.");
                await Activate(); await Full("new_full");
                var current = await Query("04-new-current", "get_base", true);
                Require(current.Ok && current.Result is FormalBaseWireObserved { Data: FormalBaseWireResource resource } &&
                    resource.Generation != oldGeneration && resource.Coverage.Roots.SequenceEqual(new[] { "Assets/Narrow" }), "New Full failed scope coverage.");
                Require(oldReader.GetBase(materialGuid).Identity == oldResource.Identity && File.ReadAllBytes(oldDatabase).SequenceEqual(oldDatabaseBytes), "Old reader/generation changed.");
                var currentStatus = await Query("05-new-status", "status"); Require(currentStatus.Ok, "New status failed.");
                var currentPage = await Query("06-new-search", "search_base"); Require(currentPage.Ok, "New search failed.");
                var retiredProducer = File.ReadAllBytes(Path.Combine(handover.ArchivePath, "producer.retired.json"));
                Require(retiredProducer.SequenceEqual(oldProducer), "Old producer changed after new Full.");
                Require(oldEpochFiles.All(pair => File.Exists(pair.Key) && UnityResDBJson.Sha256Hex(File.ReadAllBytes(pair.Key)) == pair.Value), "Old epoch evidence changed.");
                File.AppendAllText(receiptPath, " ");
                Require(ProductionProjectServiceHost.ObserveFormalGeneration(f.ServicePaths, configuration, token) != null, "Valid current Base depended on old handover.");
                File.WriteAllBytes(receiptPath, receiptBytes);
                File.WriteAllText(Path.Combine(evidence, "summary.json"), JsonSerializer.Serialize(new { status = "PASS", ordinary, host_launches = hosts.Count,
                    old_generation = oldGeneration, new_generation = ProductionProjectServiceHost.ObserveFormalGeneration(f.ServicePaths, configuration, token),
                    old_reader_retained = true, old_producer_sha256 = UnityResDBJson.Sha256Hex(oldProducer), old_database_sha256 = UnityResDBJson.Sha256Hex(oldDatabaseBytes),
                    baseline_required_before_explicit_full = true, explicit_fulls = 2, native_unity = false, real_target = false }));
            }
            catch (Exception exception)
            {
                File.WriteAllText(Path.Combine(evidence, "failure.txt"), exception.ToString());
                throw;
            }
            finally
            {
                stopHeartbeat.Cancel(); await heartbeat; stopHeartbeat.Dispose();
                if (live is { HasExited: false }) { lock (sync) Session("closing"); using var close = new CancellationTokenSource(TimeSpan.FromSeconds(8)); await live.WaitForExitAsync(close.Token); Require(live.ExitCode == 0, "Cleanup exit failed."); }
                foreach (var host in hosts)
                {
                    if (host.Process.HasExited)
                    {
                        var n = hosts.IndexOf(host) + 1;
                        File.WriteAllText(Path.Combine(evidence, "host-" + n + ".stdout.log"), await host.Out);
                        File.WriteAllText(Path.Combine(evidence, "host-" + n + ".stderr.log"), await host.Error);
                    }
                    host.Process.Dispose();
                }
                UnityResDBScopeServiceStop.RequireIdleFiles(f.EditorPaths.ResDbRoot, true);
            }
        }
    }
}
#endif
