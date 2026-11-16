#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Rice.UnityResDB.QueryTransport;
using E = RiceWithoutIce.UnityResDB.Editor;
using J = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal;

namespace Rice.UnityResDB.ProjectService;

// Generated project only. The host and its workers run in the ordinary production DLL;
// this harness supplies the Editor session/callback producer, never a Unity process.
internal static class Task189HostLifecycleControls
{
    internal static int Run(ProjectServicePaths paths) => RunAsync(paths).GetAwaiter().GetResult();

    private static void Need(bool value, string label)
    {
        if (!value) throw new InvalidDataException("task189_host_" + label);
    }

    private static async Task<int> RunAsync(ProjectServicePaths paths)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(240));
        await using var fixture = new Fixture(paths, deadline.Token);
        try
        {
            await fixture.ExecuteAsync().ConfigureAwait(false);
            fixture.SaveReceipt("PASS", null);
            return 0;
        }
        catch (Exception exception)
        {
            fixture.SaveReceipt("FAIL", exception.ToString());
            throw;
        }
    }

    private sealed class OwnedHost(Process process, long startTicks, Task<string> stdout, Task<string> stderr, int ordinal)
    {
        internal readonly Process Process = process;
        internal readonly int Id = process.Id;
        internal readonly long StartTicks = startTicks;
        internal readonly Task<string> Stdout = stdout;
        internal readonly Task<string> Stderr = stderr;
        internal readonly int Ordinal = ordinal;
        internal bool Saved;
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private const string Scope = "Assets/Observed";
        private const string LogicalPath = Scope + "/sample.mat";
        private const string ResourceGuid = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string UnityVersion = "2022.3.47f1";
        private readonly string root, project, ordinary, source, workerControls;
        private readonly ProjectServicePaths production;
        private readonly ExternalControlStore store;
        private readonly ExternalProjectConfiguration configuration;
        private readonly E.UnityResDBExternalControlStore editorStore;
        private readonly FormalBaseObservationStore observation;
        private readonly FormalBaseQueryPipeClient client;
        private readonly J journal;
        private readonly object producerLock = new();
        private readonly CancellationToken token;
        private readonly CancellationTokenSource heartbeatStop;
        private readonly Task heartbeat;
        private readonly List<OwnedHost> hosts = new();
        private readonly List<string> checks = new();
        private readonly List<object> calls = new();
        private readonly List<object> processEvidence = new();
        private readonly string sessionId = Guid.NewGuid().ToString("D");
        private readonly int editorPid;
        private readonly long editorStartUnixMs;
        private readonly long started = Stopwatch.GetTimestamp();
        private string producerEpoch;
        private long sessionSequence;
        private int queryCount;
        private OwnedHost? active;
        private Exception? heartbeatFailure;
        private bool closing;

        internal Fixture(ProjectServicePaths parent, CancellationToken token)
        {
            this.token = token;
            root = Path.Combine(parent.RunRoot, "task189-host-lifecycle");
            parent.AssertOwned(root);
            Need(!Directory.Exists(root), "fresh_evidence_root_required");
            Directory.CreateDirectory(root);
            project = Path.Combine(root, "generated-project");
            foreach (var path in new[] { Scope, "Packages", "ProjectSettings" })
                Directory.CreateDirectory(Path.Combine(project, path));
            ordinary = Path.GetFullPath(Environment.GetEnvironmentVariable("RESDB_TASK189_PRODUCTION_DLL")
                ?? throw new InvalidDataException("ordinary_host_missing"));
            Need(File.Exists(ordinary), "ordinary_dll_exists");
            var settingsBytes = E.UnityResDBProjectBindingSettings.CreateAdoptionBytes(
                Guid.NewGuid().ToString("D"), new[] { Scope }, Array.Empty<string>());
            File.WriteAllBytes(Path.Combine(project, "ProjectSettings", "UnityResDBSettings.json"), settingsBytes);
            var settings = E.UnityResDBProjectBindingSettings.Parse(project, settingsBytes);
            var editorPaths = new E.UnityResDBExternalControlPaths(project);
            var editorConfiguration = E.UnityResDBExternalProjectConfiguration.CreateFormal(
                settings.ProjectId, settings.InstanceId, settings.SettingsHash, settings.Roots,
                settings.Excludes, UnityVersion, DateTime.UtcNow, captureEnabled: true);
            new E.UnityResDBProjectBindingTransition(editorPaths).Commit(null, editorConfiguration);
            production = ProjectServicePaths.Production(project);
            store = new ExternalControlStore(production);
            configuration = store.ReadFormalConfiguration();
            editorStore = new E.UnityResDBExternalControlStore(project);
            var idle = new ProjectServiceCoordinator(initialized: true, hasCompleteActiveIndex: true);
            Need(idle.TryStart(ServiceStartOrigin.EditorOpened), "profile_idle");
            var activation = new ProductionExecutionProfileStore(production).Activate(idle.Snapshot(),
                ProductionExecutionProfileRegistry.FormalBaseProfileId,
                1);
            Need(activation.Disposition == "activated", "profile_activated");
            Save("profile-activation.json", activation);
            source = Path.Combine(project, LogicalPath);
            Source('b');
            File.WriteAllText(source + ".meta", "fileFormatVersion: 2\nguid: " + ResourceGuid + "\n", new UTF8Encoding(false));
            workerControls = new IndexWorkerPaths(production, "probe").ControlRoot;
            journal = new J(production.GeneratedRoot, configuration.ProjectId,
                configuration.InstanceId, configuration.ConfigurationHash);
            using var self = Process.GetCurrentProcess();
            editorPid = self.Id;
            editorStartUnixMs = new DateTimeOffset(self.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds();
            producerEpoch = J.S(journal.StartProducer(sessionId, editorPid, editorStartUnixMs), "producer_epoch");
            WriteSession("open");
            observation = new FormalBaseObservationStore(production, configuration);
            client = new FormalBaseQueryPipeClient(new(configuration.ProjectId,
                configuration.InstanceId, configuration.ConfigurationHash));
            heartbeatStop = CancellationTokenSource.CreateLinkedTokenSource(token);
            heartbeat = Task.Run(async () =>
            {
                try
                {
                    while (true)
                    {
                        lock (producerLock) journal.Heartbeat(producerEpoch, closing ? "closing" : "observing");
                        await Task.Delay(150, heartbeatStop.Token).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException) when (heartbeatStop.IsCancellationRequested) { }
                catch (Exception exception) { heartbeatFailure = exception; }
            }, CancellationToken.None);
            Save("fixture.json", new { schema = "task189-generated-host-fixture-v1", project,
                configuration.ProjectId, configuration.InstanceId, configuration.ConfigurationHash,
                ordinary_dll = ordinary, ordinary_sha256 = Hash(ordinary), editor_pid = editorPid,
                editor_start_unix_ms = editorStartUnixMs, session_id = sessionId,
                producer_epoch = producerEpoch, scope = Scope,
                evidence_class = "ordinary-production-host-with-generated-editor-producer" });
        }

        private void Save(string name, object value) => File.WriteAllText(Path.Combine(root, name),
            JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
        private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        private void Source(char target) => File.WriteAllText(source,
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n" +
            "  m_Name: GeneratedHost\n  m_Shader: {fileID: 4800000, guid: " + new string(target, 32) + ", type: 3}\n",
            new UTF8Encoding(false));

        private void WriteSession(string state)
        {
            var session = new ExternalEditorSession(configuration.ConfigurationHash, editorPid,
                editorStartUnixMs, configuration.InstanceId, configuration.PackageVersion,
                configuration.ProjectId, ++sessionSequence, sessionId,
                ExternalControlProtocol.EditorSessionSchema, state,
                ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow));
            session.Validate(configuration);
            ExternalControlProtocol.WriteCanonical(store.Paths, store.Paths.EditorSessionPath, session,
                replace: File.Exists(store.Paths.EditorSessionPath));
        }

        private string? Generation()
        {
            var path = Path.Combine(production.PublicationRoot, "active-generation.json");
            if (!File.Exists(path)) return null;
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            using var json = JsonDocument.Parse(stream);
            return json.RootElement.GetProperty("generation").GetString();
        }

        private string[] Requests()
        {
            var files = Directory.Exists(workerControls)
                ? Directory.GetFiles(workerControls, "*.request.json") : Array.Empty<string>();
            Need(files.Length <= 12, "worker_bound");
            return files.OrderBy(x => x, StringComparer.Ordinal).ToArray();
        }

        private string[] Results() => Directory.Exists(workerControls)
            ? Directory.GetFiles(workerControls, "*.result.json").OrderBy(x => x, StringComparer.Ordinal).ToArray()
            : Array.Empty<string>();

        private void CheckLive()
        {
            token.ThrowIfCancellationRequested();
            if (heartbeatFailure != null) throw new InvalidDataException("generated_producer_failed", heartbeatFailure);
            Need(active != null && !active.Process.HasExited, "host_alive");
            _ = Requests();
        }

        private async Task Wait(string label, Func<bool> condition, int milliseconds = 35000)
        {
            var begin = Stopwatch.GetTimestamp();
            var sharingConflicts = 0;
            while (true)
            {
                CheckLive();
                try { if (condition()) return; }
                catch (IOException exception) when ((exception.HResult & 0xFFFF) is 32 or 33 && ++sharingConflicts <= 20)
                {
                    // Only file polling tolerates the evidenced Windows replacement race.
                    // Pipe calls, malformed bytes and assertions are never retried.
                    Save("poll-sharing-" + label + ".json", new { label, count = sharingConflicts, exception.HResult });
                }
                Need(Stopwatch.GetElapsedTime(begin).TotalMilliseconds < milliseconds, "wait_" + label);
                await Task.Delay(50, token).ConfigureAwait(false);
            }
        }

        private async Task Stable(string label, int requests, string? generation, int milliseconds = 900)
        {
            var begin = Stopwatch.GetTimestamp();
            do
            {
                CheckLive();
                Need(Requests().Length == requests && Generation() == generation, label);
                await Task.Delay(75, token).ConfigureAwait(false);
            } while (Stopwatch.GetElapsedTime(begin).TotalMilliseconds < milliseconds);
            checks.Add(label);
        }

        private async Task Start(bool recover)
        {
            Need(hosts.Count < 3 && active == null, "host_bound");
            var dotnet = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH");
            if (string.IsNullOrWhiteSpace(dotnet)) dotnet = "dotnet";
            var info = new ProcessStartInfo(dotnet)
            {
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = project,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            info.ArgumentList.Add(ordinary);
            info.ArgumentList.Add("service");
            info.ArgumentList.Add("--project-root");
            info.ArgumentList.Add(project);
            if (recover) info.ArgumentList.Add("--recover-published-command");
            info.ArgumentList.Add("--formal-base");
            var process = Process.Start(info) ?? throw new InvalidDataException("host_start_failed");
            var host = new OwnedHost(process, process.StartTime.ToUniversalTime().Ticks,
                process.StandardOutput.ReadToEndAsync(), process.StandardError.ReadToEndAsync(), hosts.Count + 1);
            hosts.Add(host);
            active = host;
            Save("host-" + host.Ordinal + "-start.json", new { host.Id, host.StartTicks, recover,
                command = info.ArgumentList.ToArray(), executable = dotnet, started_utc = DateTimeOffset.UtcNow });
            await Wait("host_owner", () =>
            {
                var owner = ProjectServiceLease.ReadOwner(store.Paths.ServiceStateRoot);
                return owner is { LeaseState: "active" } && owner.ProcessId == host.Id &&
                    owner.ProcessStartUtcTicks == host.StartTicks && File.Exists(store.Paths.ServiceStatusPath);
            }, 12000).ConfigureAwait(false);
            await Wait("producer_online", () => observation.CaptureSnapshot(token).Online, 5000).ConfigureAwait(false);
            // The owner/status are file readiness. One fixed grace allows broker startup;
            // actual pipe calls below never retry or substitute direct dispatcher calls.
            await Task.Delay(300, token).ConfigureAwait(false);
        }

        private async Task<FormalBaseWireObserved> Query(string label, bool fresh, string operation = "get_base")
        {
            CheckLive();
            Need(++queryCount <= 24, "query_bound");
            var response = await client.CallObservedAsync(operation,
                operation == "status" ? null : ResourceGuid, fresh, token: token).ConfigureAwait(false);
            File.WriteAllBytes(Path.Combine(root, label + ".response.json"), response.Bytes);
            var decoded = FormalBaseQueryCodec.Decode(response.Bytes, new(token));
            Need(decoded.RequestId == response.RequestId && decoded.Ok && decoded.Result is FormalBaseWireObserved,
                "query_" + label);
            var observed = (FormalBaseWireObserved)decoded.Result!;
            calls.Add(new { label, operation, require_fresh = fresh, response.RequestId,
                state = observed.Freshness.State, reason = observed.Freshness.Reason });
            return observed;
        }

        private async Task RejectFresh(string label)
        {
            CheckLive();
            Need(++queryCount <= 24, "query_bound");
            var response = await client.CallObservedAsync("get_base", ResourceGuid, true, token: token).ConfigureAwait(false);
            File.WriteAllBytes(Path.Combine(root, label + ".response.json"), response.Bytes);
            var decoded = FormalBaseQueryCodec.Decode(response.Bytes, new(token));
            Need(decoded.RequestId == response.RequestId && !decoded.Ok && decoded.Error?.Code == "freshness_required",
                "query_" + label);
            calls.Add(new { label, operation = "get_base", require_fresh = true, response.RequestId,
                error = decoded.Error!.Code });
        }

        private async Task RunControl(E.UnityResDBExternalCommandKind kind)
        {
            var command = editorStore.Enqueue(kind, UnityVersion, DateTime.UtcNow);
            await Wait("run_control_ack", () => store.ReadAck(ExternalCommandSlot.RunControl, configuration)
                is { Disposition: "completed" } ack && ack.CommandId == command.CommandId &&
                store.ReadStatusV3(configuration) is { } status &&
                status.Paused == (kind == E.UnityResDBExternalCommandKind.Pause), 5000).ConfigureAwait(false);
            Save(kind + "-ack-" + command.CommandId + ".json", store.ReadAck(ExternalCommandSlot.RunControl, configuration)!);
        }

        private async Task ExplicitFull(string label, int expectedWorkers)
        {
            var command = editorStore.Enqueue(E.UnityResDBExternalCommandKind.FastFullRebuild,
                UnityVersion, DateTime.UtcNow, stopBudgetMilliseconds: 30000);
            Save(label + ".command.json", new { command.CommandId, command.Kind, command.StopBudgetMilliseconds });
            await Wait(label, () => store.ReadAck(ExternalCommandSlot.Index, configuration)
                is { Disposition: "published" } ack && ack.CommandId == command.CommandId &&
                observation.CaptureSnapshot(token).State == "fresh").ConfigureAwait(false);
            Need(Requests().Length == expectedWorkers, label + "_one_worker");
            var resultPath = new IndexWorkerPaths(production, "job-" + Guid.Parse(command.CommandId).ToString("N")).ResultPath;
            Need(File.Exists(resultPath) && IndexWorkerProtocol.ReadResult(production, resultPath).Published, label + "_published");
            Save(label + ".ack.json", store.ReadAck(ExternalCommandSlot.Index, configuration)!);
        }

        private void Append()
        {
            lock (producerLock)
                journal.Append(producerEpoch, new[] { LogicalPath }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
        }

        private async Task Fresh(string label, char target, long watermark)
        {
            var result = await Query(label, true).ConfigureAwait(false);
            Need(result.Freshness is { State: "fresh", Basis: "unity_import_callbacks" } &&
                result.Freshness.ObservedWatermark == watermark && result.Freshness.AppliedWatermark == watermark &&
                result.Freshness.AppliedGeneration == Generation() &&
                result.Data is FormalBaseWireResource resource && resource.Generation == Generation() &&
                resource.Identity.SourceHash == Hash(source) && resource.Coverage.WatermarkState == "not_observed" &&
                resource.Facts.Length == 1 && resource.Facts[0].TargetGuid == new string(target, 32), label);
            checks.Add(label);
        }

        internal async Task ExecuteAsync()
        {
            await Start(false).ConfigureAwait(false);
            await Wait("initial_baseline", () => observation.CaptureSnapshot(token).Reason == "baseline_required", 5000).ConfigureAwait(false);
            await Stable("no_automatic_first_baseline", 0, null).ConfigureAwait(false);
            var initial = await Query("01-no-base-status", false, "status").ConfigureAwait(false);
            Need(initial.Data is FormalBaseWireStatus { Available: false } &&
                initial.Freshness.Reason == "baseline_required", "initial_status_unavailable");
            await ExplicitFull("02-explicit-baseline", 1).ConfigureAwait(false);
            await Fresh("03-baseline-fresh", 'b', 0).ConfigureAwait(false);
            var baseline = Generation();

            await RunControl(E.UnityResDBExternalCommandKind.Pause).ConfigureAwait(false);
            lock (producerLock) { Source('c'); Append(); Source('d'); Append(); }
            await Wait("paused_pending", () => observation.CaptureSnapshot(token) is { State: "pending", ObservedWatermark: 2 }, 5000).ConfigureAwait(false);
            await Stable("pause_keeps_two_callbacks_pending", 1, baseline).ConfigureAwait(false);
            var paused = await Query("04-paused-stored-base", false).ConfigureAwait(false);
            Need(paused.Freshness.State == "pending" && paused.Data is FormalBaseWireResource { Generation: var pausedGeneration } &&
                pausedGeneration == baseline, "paused_reads_previous_generation");
            await RejectFresh("05-paused-rejects-fresh").ConfigureAwait(false);
            await RunControl(E.UnityResDBExternalCommandKind.Resume).ConfigureAwait(false);
            await Wait("coalesced_full", () => Generation() != baseline && observation.CaptureSnapshot(token)
                is { State: "fresh", AppliedWatermark: 2 }).ConfigureAwait(false);
            Need(Requests().Length == 2 && Results().Length == 2, "two_callbacks_one_automatic_full");
            await Fresh("06-resume-coalesced-fresh", 'd', 2).ConfigureAwait(false);
            checks.Add("pause_resume_coalesces_two_callbacks_into_one_full");

            var previous = Generation();
            var priorResults = Results().ToHashSet(StringComparer.Ordinal);
            lock (producerLock)
            {
                File.WriteAllText(source, "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n  broken: [\n", new UTF8Encoding(false));
                Append();
            }
            await Wait("bad_source_terminal", () => Results().Except(priorResults, StringComparer.Ordinal).Any()).ConfigureAwait(false);
            var failedPath = Results().Except(priorResults, StringComparer.Ordinal).Single();
            var failed = IndexWorkerProtocol.ReadResult(production, failedPath);
            Need(!failed.Published && failed.FailureCode == "formal_base_provider_invalid" &&
                Generation() == previous, "bad_yaml_preserves_published_generation");
            await Stable("same_failed_head_not_retried", 3, previous, 1200).ConfigureAwait(false);
            var pending = await Query("07-failed-stored-base", false).ConfigureAwait(false);
            Need(pending.Freshness is { State: "pending", ObservedWatermark: 3, AppliedWatermark: 2 } &&
                pending.Data is FormalBaseWireResource { Generation: var storedGeneration } && storedGeneration == previous,
                "failed_generation_readable_pending");
            await RejectFresh("08-failed-rejects-fresh").ConfigureAwait(false);
            lock (producerLock) { Source('e'); Append(); }
            await Wait("new_head_retries", () => Generation() != previous && observation.CaptureSnapshot(token)
                is { State: "fresh", AppliedWatermark: 4 }).ConfigureAwait(false);
            Need(Requests().Length == 4, "one_retry_for_new_head");
            await Fresh("09-repaired-new-head-fresh", 'e', 4).ConfigureAwait(false);
            checks.Add("failed_head_suppressed_new_callback_retries");

            previous = Generation();
            var oldEpoch = producerEpoch;
            lock (producerLock)
            {
                producerEpoch = J.S(journal.StartProducer(sessionId, editorPid, editorStartUnixMs), "producer_epoch");
                Append();
            }
            Need(oldEpoch != producerEpoch, "new_producer_epoch");
            await Wait("new_epoch_requires_full", () => observation.CaptureSnapshot(token)
                is { Online: true, Reason: "baseline_required" }, 5000).ConfigureAwait(false);
            await Stable("new_epoch_no_automatic_baseline", 4, previous).ConfigureAwait(false);
            var newEpoch = await Query("10-new-epoch-stored-base", false).ConfigureAwait(false);
            Need(newEpoch.Freshness.Reason == "baseline_required" && newEpoch.Data is FormalBaseWireResource
                { Generation: var epochGeneration } && epochGeneration == previous, "new_epoch_old_base_readable");
            await RejectFresh("11-new-epoch-rejects-fresh").ConfigureAwait(false);
            await ExplicitFull("12-new-epoch-explicit-full", 5).ConfigureAwait(false);
            await Fresh("13-new-epoch-baseline-fresh", 'e', 1).ConfigureAwait(false);
            checks.Add("new_epoch_requires_explicit_full_even_with_callback");

            await Close().ConfigureAwait(false);
            checks.Add("normal_closing_exits_and_releases_lease");
            Need(Requests().Length == 5 && Results().Length == 5 && hosts.Count == 1, "final_process_worker_bounds");
            Need(!File.Exists(store.Paths.GetRequestPath(ExternalCommandSlot.Index)) &&
                !File.Exists(store.Paths.GetClaimPath(ExternalCommandSlot.Index)), "no_pending_index_command");
            ValidateActualWorkers();
            CaptureWorkerEvidence();
        }

        private async Task Close()
        {
            var host = active ?? throw new InvalidDataException("host_not_running");
            lock (producerLock) { closing = true; journal.Heartbeat(producerEpoch, "closing"); }
            WriteSession("closing");
            using var close = CancellationTokenSource.CreateLinkedTokenSource(token);
            close.CancelAfter(10000);
            await host.Process.WaitForExitAsync(close.Token).ConfigureAwait(false);
            Need(host.Process.ExitCode == 0, "normal_exit_zero");
            var owner = ProjectServiceLease.ReadOwner(store.Paths.ServiceStateRoot);
            Need(owner is { LeaseState: "stopped" } && owner.ProcessId == host.Id &&
                owner.ProcessStartUtcTicks == host.StartTicks, "normal_exit_releases_owned_lease");
            await SaveHost(host, "normal_closing").ConfigureAwait(false);
            active = null;
        }

        private async Task SaveHost(OwnedHost host, string disposition)
        {
            if (host.Saved) return;
            var stdout = await host.Stdout.ConfigureAwait(false);
            var stderr = await host.Stderr.ConfigureAwait(false);
            Need(Encoding.UTF8.GetByteCount(stdout) <= 32 * 1024 * 1024 &&
                Encoding.UTF8.GetByteCount(stderr) <= 32 * 1024 * 1024, "host_log_byte_bound");
            File.WriteAllText(Path.Combine(root, "host-" + host.Ordinal + ".stdout.log"), stdout);
            File.WriteAllText(Path.Combine(root, "host-" + host.Ordinal + ".stderr.log"), stderr);
            var owner = ProjectServiceLease.ReadOwner(store.Paths.ServiceStateRoot);
            var evidence = new { host.Id, host.StartTicks, host.Ordinal, disposition,
                exit_code = host.Process.HasExited ? (int?)host.Process.ExitCode : null, owner };
            processEvidence.Add(evidence);
            Save("host-" + host.Ordinal + "-exit.json", evidence);
            host.Saved = true;
        }

        private void CaptureWorkerEvidence()
        {
            if (!Directory.Exists(workerControls)) return;
            var evidence = Path.Combine(root, "worker-evidence");
            Directory.CreateDirectory(evidence);
            var files = Directory.GetFiles(workerControls);
            Need(files.Length <= 512, "worker_evidence_file_bound");
            long total = 0;
            foreach (var file in files)
            {
                var length = new FileInfo(file).Length;
                total = checked(total + length);
                Need(length <= 8 * 1024 * 1024 && total <= 32 * 1024 * 1024, "worker_evidence_byte_bound");
                File.Copy(file, Path.Combine(evidence, Path.GetFileName(file)), overwrite: true);
            }
        }

        private void ValidateActualWorkers()
        {
            var evidence = new List<object>();
            var origins = new List<string>();
            foreach (var requestPath in Requests())
            {
                var request = IndexWorkerProtocol.ReadRequest(production, requestPath);
                var worker = new IndexWorkerPaths(production, request.JobId);
                var status = IndexWorkerProtocol.ReadStatus(production, worker.StatusPath);
                var result = IndexWorkerProtocol.ReadResult(production, worker.ResultPath);
                var lifecycle = new IndexLifecycleReceiptStore(production, request.JobId).Read(configuration);
                Need(request.Plan.Mode == ManifestReconcileMode.Full && request.FormalBase != null &&
                    request.ExecutionProfile.ProfileId == ProductionExecutionProfileRegistry.FormalBaseProfileId &&
                    status.JobId == request.JobId && status.LaunchId == request.WorkerLaunchId &&
                    result.JobId == request.JobId && lifecycle is { Stage: "terminal" } &&
                    lifecycle.WorkerLaunchId == request.WorkerLaunchId &&
                    lifecycle.WorkerProcessId == status.ProcessId &&
                    lifecycle.WorkerProcessStartUtcTicks == status.ProcessStartUtcTicks &&
                    lifecycle.SuccessfulLaunchCount == 1 && lifecycle.MaximumConcurrentWorkers == 1 &&
                    lifecycle.ResultSchema == IndexWorkerResult.FormalSchema &&
                    lifecycle.ResultSha256 == Hash(worker.ResultPath),
                    "worker_request_status_lifecycle_identity");
                var alive = false;
                try
                {
                    using var candidate = Process.GetProcessById(status.ProcessId);
                    alive = !candidate.HasExited && candidate.StartTime.ToUniversalTime().Ticks == status.ProcessStartUtcTicks;
                }
                catch (ArgumentException) { }
                Need(!alive, "worker_identity_exited");
                origins.Add(lifecycle!.Origin);
                evidence.Add(new { request.JobId, request.WorkerLaunchId, plan = request.Plan.Mode.ToString(),
                    status.ProcessId, status.ProcessStartUtcTicks, worker_exited = !alive,
                    origin = lifecycle.Origin, result.Published, result.FailureCode });
            }
            Need(origins.Count(x => x == "internal") == 3 && origins.Count(x => x == "external") == 2,
                "three_internal_full_two_explicit_full");
            Save("actual-workers.json", evidence);
            checks.Add("five_actual_worker_identities_exited_with_full_plans_and_expected_origins");
        }

        internal void SaveReceipt(string status, string? failure)
        {
            Save("receipt.json", new { schema = "task189-generated-host-lifecycle-v1", status, failure,
                source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                ordinary_dll_sha256 = Hash(ordinary), elapsed_ms = Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                run_id = Path.GetFileName(Path.GetDirectoryName(root)),
                actual_workers = Requests().Length, host_launches = hosts.Count,
                worker_requests = Requests().Length, worker_results = Results().Length,
                v4_pipe_calls = queryCount, checks, calls, process_evidence = processEvidence,
                real_project_operations = 0, real_unity_processes = 0,
                observation_basis = "generated_calls_to_actual_unity_callback_journal",
                crash_recovery_claimed = false });
        }

        public async ValueTask DisposeAsync()
        {
            // Clean up only process objects started above. Start time is rechecked
            // before a fallback kill so PID reuse can never target another process.
            try
            {
                if (active is { } host && !host.Process.HasExited)
                {
                    try
                    {
                        lock (producerLock) { closing = true; journal.Heartbeat(producerEpoch, "closing"); }
                        WriteSession("closing");
                    }
                    catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
                    {
                        Save("cleanup-closing-error.json", new { failure = exception.ToString() });
                    }
                    using var grace = new CancellationTokenSource(TimeSpan.FromSeconds(6));
                    try { await host.Process.WaitForExitAsync(grace.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException)
                    {
                        using var owned = Process.GetProcessById(host.Id);
                        Need(owned.StartTime.ToUniversalTime().Ticks == host.StartTicks, "cleanup_process_identity");
                        owned.Kill(entireProcessTree: true);
                        using var killed = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                        await host.Process.WaitForExitAsync(killed.Token).ConfigureAwait(false);
                    }
                    await SaveHost(host, "failure_cleanup").ConfigureAwait(false);
                    active = null;
                }
                foreach (var stoppedHost in hosts)
                    if (stoppedHost.Process.HasExited) await SaveHost(stoppedHost, "already_exited").ConfigureAwait(false);
                CaptureWorkerEvidence();
            }
            finally
            {
                heartbeatStop.Cancel();
                await heartbeat.ConfigureAwait(false);
                heartbeatStop.Dispose();
                foreach (var ownedHost in hosts) ownedHost.Process.Dispose();
            }
        }
    }
}
#endif
