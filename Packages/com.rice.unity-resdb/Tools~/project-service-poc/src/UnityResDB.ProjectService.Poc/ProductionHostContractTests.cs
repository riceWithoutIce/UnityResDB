using System.Diagnostics;
using System.Text;
using System.Text.Json;
using QueryTransport = Rice.UnityResDB.QueryTransport;
using YamlProvider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class ProductionHostContractTests
{
    public static IReadOnlyList<ContractFixtureResult> Run(ProjectServicePaths suitePaths)
    {
        var context = new ProductionHostTestContext(
            suitePaths,
            allowFocusedSyntheticCorpus: false);
        return new[]
        {
            RunOne("production_scan_publish_is_bounded", context.ScanAndPublish),
            RunOne(
                "production_host_recovers_watches_and_exits",
                context.HostRecoversWatchesAndExits)
        };
    }

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths suitePaths)
    {
        var context = new ProductionHostTestContext(
            suitePaths,
            allowFocusedSyntheticCorpus: true);
        return new[]
        {
            RunOne("production_scan_publish_is_bounded", context.ScanAndPublish),
            RunOne("production_host_recovers_watches_and_exits", context.HostRecoversWatchesAndExits)
        };
    }

    private static ContractFixtureResult RunOne(string name, Action run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            run();
            stopwatch.Stop();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch), null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static long ToMicroseconds(Stopwatch stopwatch)
    {
        return (long)Math.Round(
            stopwatch.ElapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class ProductionHostTestContext
    {
        private readonly string projectRoot;
        private readonly ProjectServicePaths paths;
        private readonly ExternalControlStore store;
        private readonly ExternalProjectConfiguration configuration;
        private readonly bool allowFocusedSyntheticCorpus;
        private readonly string editorSessionId = Guid.NewGuid().ToString("D");
        private string? activeGeneration;

        public ProductionHostTestContext(
            ProjectServicePaths suitePaths,
            bool allowFocusedSyntheticCorpus)
        {
            this.allowFocusedSyntheticCorpus = allowFocusedSyntheticCorpus;
            var caseRoot = suitePaths.CreateCaseRoot("production-host");
            projectRoot = Path.Combine(caseRoot, "UnityProject");
            Directory.CreateDirectory(Path.Combine(projectRoot, "Assets"));
            Directory.CreateDirectory(Path.Combine(projectRoot, "Packages"));
            Directory.CreateDirectory(Path.Combine(projectRoot, "ProjectSettings"));
            File.WriteAllText(
                Path.Combine(projectRoot, "Packages", "manifest.json"),
                "{\"dependencies\":{}}\n",
                new UTF8Encoding(false));
            File.WriteAllText(
                Path.Combine(projectRoot, "Packages", "packages-lock.json"),
                "{\"dependencies\":{}}\n",
                new UTF8Encoding(false));
            paths = ProjectServicePaths.Production(projectRoot);
            store = new ExternalControlStore(paths);
            var projectId = Guid.NewGuid().ToString("D");
            configuration = new ExternalProjectConfiguration(
                ExternalControlProtocol.ConfigurationSchema,
                new[] { "**/AIWork/**" },
                ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow),
                ExternalControlProtocol.ComputeInstanceId(projectRoot, projectId),
                ExternalControlProtocol.LimitsProfile,
                ExternalControlProtocol.PackageVersion,
                projectId,
                ExternalControlProtocol.RequiredProviders,
                new[] { "Assets" },
                "2022.3.47f1");
            configuration.Validate(projectRoot);
            ExternalControlProtocol.WriteCanonical(
                store.Paths,
                store.Paths.ConfigurationPath,
                configuration,
                replace: false);
            CreateCorpus();
        }

        public void ScanAndPublish()
        {
            var roots = ProductionSourceRootResolver.Resolve(projectRoot, configuration);
            var records = ProductionManifestScanner.Enumerate(
                    roots,
                    new ProductionExcludeMatcher(configuration.Excludes),
                    CancellationToken.None,
                    continueOnInvalidMeta: true)
                .ToArray();
            Require(records.All(value => !value.LogicalPath.Contains("/AIWork/", StringComparison.Ordinal)),
                "The production scanner retained an excluded AIWork resource.");
            Require(records.Single(value => value.LogicalPath == "Assets/Config.asmdef")
                    .ResourceClass == "opaque",
                "An unknown text extension crossed the reviewed Unity YAML allowlist.");
            Require(records.Single(value => value.LogicalPath == "Assets/Binary.asset") is
                { State: ManifestRecordState.Indexed, ResourceClass: "opaque" },
                "A binary native asset crossed the Unity YAML Provider boundary.");
            Require(records.Single(value =>
                        value.LogicalPath == "Assets/Golden/Targets/GoldenBehaviour.cs")
                    .ResourceClass == "code_target",
                "A MonoScript did not remain an identity-only target.");
            var invalidMeta = records.Single(value =>
                value.LogicalPath == "Assets/Broken.asset");
            Require(invalidMeta.State == ManifestRecordState.InvalidMeta &&
                invalidMeta.Guid == null &&
                invalidMeta.SourceFingerprint != null &&
                invalidMeta.MetaFingerprint != null &&
                invalidMeta.FailureCode == "yaml_syntax_error",
                "The production scan did not retain deterministic invalid-meta evidence.");

            var activated = ActivateDevelopmentExecutionProfile();

            var commandId = Guid.NewGuid().ToString("D");
            var command = new ExternalEditorCommand(
                ExternalControlProtocol.CommandAuthority,
                "full_index",
                commandId,
                ExternalControlProtocol.CommandSchema,
                configuration.ConfigurationHash,
                ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow),
                configuration.InstanceId,
                configuration.PackageVersion,
                configuration.ProjectId);
            ExternalControlProtocol.WriteCanonical(
                store.Paths,
                store.Paths.GetRequestPath(ExternalCommandSlot.Index),
                command,
                replace: false);
            var lifecycle = new IndexLifecycleReceiptStore(
                paths,
                "job-" + Guid.Parse(commandId).ToString("N"));
            _ = lifecycle.EnsureExternalRequest(
                command,
                configuration,
                IndexLifecycleServiceIdentity.Current(),
                DateTimeOffset.UtcNow,
                claimAlreadyExists: false);
            var claimed = store.TryClaim(ExternalCommandSlot.Index, configuration)
                ?? throw new InvalidOperationException("Production recovery fixture lost its claim.");
            _ = lifecycle.MarkClaimed(claimed, configuration, DateTimeOffset.UtcNow);
            var previous = command with { CommandId = Guid.NewGuid().ToString("D") };
            var previousAck = new ExternalCommandAck(
                ExternalControlProtocol.AckSchema,
                previous.Command,
                previous.CommandId,
                ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow),
                configuration.ConfigurationHash,
                "published",
                "",
                "",
                configuration.InstanceId,
                configuration.PackageVersion,
                configuration.ProjectId);
            ExternalControlProtocol.WriteCanonical(
                store.Paths,
                store.Paths.GetAckPath(ExternalCommandSlot.Index),
                previousAck,
                replace: false);

            var result = ProductionIndexJob.RunAsync(
                    paths,
                    configuration,
                    commandId,
                    IndexJobKind.FirstFull,
                    typeof(Program).Assembly.Location,
                    CancellationToken.None,
                    launchObserver: observation =>
                        lifecycle.MarkWorkerLaunched(configuration, observation))
                .GetAwaiter()
                .GetResult();
            Require(result.Published && result.State == IndexWorkerTerminalState.Published,
                "The production scan did not publish one complete immutable generation.");
            var request = IndexWorkerProtocol.ReadRequest(
                paths,
                new IndexWorkerPaths(paths, result.JobId).RequestPath);
            var resultPaths = new IndexWorkerPaths(paths, result.JobId);
            var workerTiming = new IndexJobTimingStore(paths, result.JobId).ReadWorker()
                ?? throw new InvalidOperationException(
                    "Production Worker execution did not publish phase timing.");
            Require(workerTiming.JobId == result.JobId &&
                workerTiming.WorkerLaunchId == request.WorkerLaunchId &&
                workerTiming.RequestSha256 == IndexWorkerProtocol.ComputeSha256(
                    resultPaths.RequestPath) &&
                workerTiming.ResultSha256 == IndexWorkerProtocol.ComputeSha256(
                    resultPaths.ResultPath) &&
                workerTiming.TerminalOutcome == "published" &&
                workerTiming.PublishedGeneration == result.Generation,
                "Production Worker timing was not bound to its request and result.");
            var registered = ProductionExecutionProfileRegistry.Package.Resolve(
                ProductionExecutionProfileRegistry.DevelopmentValidationProfileId,
                ProductionExecutionProfileRegistry.DevelopmentValidationProfileVersion);
            Require(request.Schema == "resdb-index-worker-request-v3" &&
                request.ExecutionProfile == activated &&
                request.ExecutionProfile.ProfileId == registered.ProfileId &&
                request.ExecutionProfile.ProfileVersion == registered.ProfileVersion &&
                request.ExecutionProfile.ConfigurationSha256 ==
                    registered.ComputeConfigurationSha256() &&
                request.ExecutionProfile.ActivationEpoch == 1 &&
                request.Limits == registered.Limits,
                "Production request did not pin the active package execution profile.");
            var recovered = ProductionIndexJob.RunAsync(
                    paths,
                    configuration,
                    commandId,
                    IndexJobKind.FirstFull,
                    Path.Combine(projectRoot, "missing-worker.exe"),
                    CancellationToken.None)
                .GetAwaiter()
                .GetResult();
            Require(
                JsonSerializer.Serialize(recovered) == JsonSerializer.Serialize(result),
                "Persisted terminal result recovery attempted to start another Worker.");
            var adapter = new ExternalProjectServiceAdapter(store, result.Generation);
            Require(
                adapter.TryRecoverTerminalIndex(
                    ProductionIndexJob.ReadRecoveredResult(paths, configuration, commandId)),
                "Persisted terminal result was not recovered through the claimed command.");
            var recoveredAck = store.ReadAck(ExternalCommandSlot.Index, configuration);
            var recoveredStatus = store.ReadStatus(configuration);
            var terminalLifecycle = lifecycle.Read(configuration)
                ?? throw new InvalidOperationException(
                    "Recovered production result has no terminal lifecycle receipt.");
            var resultPath = new IndexWorkerPaths(paths, result.JobId).ResultPath;
            Require(
                recoveredAck?.CommandId == commandId &&
                recoveredAck.Disposition == "published" &&
                recoveredStatus?.WorkerPhase == "complete" &&
                recoveredStatus.ActiveGeneration == result.Generation &&
                terminalLifecycle.Stage == "terminal" &&
                terminalLifecycle.TerminalState == "published" &&
                terminalLifecycle.ResultSchema == IndexWorkerResult.ExpectedSchema &&
                terminalLifecycle.ResultSha256 == IndexLifecycleReceiptStore.Hash(
                    File.ReadAllBytes(resultPath)) &&
                terminalLifecycle.Generation == result.Generation &&
                terminalLifecycle.AckSha256 == IndexLifecycleReceiptStore.Hash(
                    recoveredAck.ToCanonicalBytes()) &&
                terminalLifecycle.SuccessfulLaunchCount == 1 &&
                terminalLifecycle.MaximumConcurrentWorkers == 1 &&
                terminalLifecycle.ClaimRetirementEligible &&
                !File.Exists(store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
                "Recovered result did not preserve terminal lifecycle identity, converge status, and retire its claim.");
            activeGeneration = result.Generation;
        }

        public void HostRecoversWatchesAndExits()
        {
            var initialGeneration = activeGeneration ?? throw new InvalidOperationException(
                "The production host fixture has no active generation.");
            WriteEditorSession("open", sequence: 1);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var host = ProjectServiceRuntime.RunHostAsync(projectRoot, timeout.Token);
            activeGeneration = WaitForGenerationChange(initialGeneration, timeout.Token);

            File.WriteAllText(
                Path.Combine(projectRoot, "Assets", "Config.asmdef"),
                "{\"name\":\"FixtureChanged\"}\n",
                new UTF8Encoding(false));
            activeGeneration = WaitForGenerationChange(activeGeneration, timeout.Token);

            var identity = new QueryTransport.ExternalQueryWireIdentity(
                configuration.ProjectId,
                configuration.InstanceId,
                configuration.ConfigurationHash);
            using var client = new QueryTransport.ExternalQueryPipeClient(identity, 1000);
            var status = CallStatusWithRetry(client, timeout.Token);
            Require(status.GetProperty("project_id").GetString() == configuration.ProjectId &&
                status.GetProperty("generation").GetString() == activeGeneration,
                "The production broker returned a foreign or stale generation identity.");

            WriteEditorSession("closing", sequence: 2);
            Require(host.Wait(TimeSpan.FromSeconds(10)) && host.Result == 0,
                "The production host did not exit after an idle Editor close.");
            var timingRoot = Path.Combine(paths.RunRoot, "worker", "control");
            var serviceTimings = Directory.GetFiles(timingRoot, "*.job-timing.json")
                .Select(path => Path.GetFileName(path)[..^".job-timing.json".Length])
                .Select(jobId => new IndexJobTimingStore(paths, jobId).ReadService())
                .Where(receipt => receipt != null)
                .ToArray();
            Require(serviceTimings.Any(receipt =>
                    receipt!.Origin == "internal" &&
                    receipt.WorkerTimingStatus == IndexJobPhaseTimingContract.WorkerTimingValid &&
                    receipt.TerminalOutcome == "published"),
                "Production automatic maintenance did not publish nested Service timing.");
            var owner = ProjectServiceLease.ReadOwner(store.Paths.ServiceStateRoot);
            Require(owner?.LeaseState == "stopped",
                "The production host did not durably release its service lease.");
        }

        private string WaitForGenerationChange(
            string previousGeneration,
            CancellationToken cancellationToken)
        {
            var transientReadFailures = 0;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ExternalServiceStatus? status;
                try
                {
                    status = store.ReadStatus(configuration);
                    transientReadFailures = 0;
                }
                catch (ProjectServiceContractException exception) when (
                    exception.Code is "external_control_size_invalid" or
                        "external_control_changed")
                {
                    transientReadFailures++;
                    if (transientReadFailures >= 4)
                    {
                        throw;
                    }

                    Thread.Sleep(1);
                    continue;
                }
                catch (IOException exception) when (
                    (exception.HResult & 0xFFFF) is 32 or 33)
                {
                    transientReadFailures++;
                    if (transientReadFailures >= 20)
                    {
                        throw;
                    }

                    Thread.Sleep(1);
                    continue;
                }

                if (status != null &&
                    status.ServiceState == "idle" &&
                    !status.Dirty &&
                    status.ActiveGeneration.Length != 0 &&
                    status.ActiveGeneration != previousGeneration)
                {
                    return status.ActiveGeneration;
                }

                Thread.Sleep(50);
            }
        }

        private ProductionExecutionProfileSnapshot ActivateDevelopmentExecutionProfile()
        {
            var coordinator = new ProjectServiceCoordinator(
                initialized: true,
                hasCompleteActiveIndex: true);
            Require(coordinator.TryStart(ServiceStartOrigin.EditorOpened),
                "The production fixture could not enter the idle service state.");
            var result = new ProductionExecutionProfileStore(paths).Activate(
                coordinator.Snapshot(),
                ProductionExecutionProfileRegistry.DevelopmentValidationProfileId,
                ProductionExecutionProfileRegistry.DevelopmentValidationProfileVersion);
            Require(result.Disposition == "activated" &&
                result.Snapshot.ActivationEpoch == 1,
                "The production fixture did not publish the development binding.");
            return result.Snapshot;
        }

        private JsonElement CallStatusWithRetry(
            QueryTransport.ExternalQueryPipeClient client,
            CancellationToken cancellationToken)
        {
            Exception? last = null;
            for (var attempt = 0; attempt < 40; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    return client.CallAsync(
                            QueryTransport.ExternalQueryOperations.Status,
                            QueryTransport.ExternalQueryWireProtocol.SerializeToElement(
                                Array.Empty<object>()),
                            cancellationToken: cancellationToken)
                        .GetAwaiter()
                        .GetResult();
                }
                catch (Exception exception) when (
                    exception is IOException or TimeoutException or InvalidOperationException)
                {
                    last = exception;
                    Thread.Sleep(50);
                }
            }

            throw new InvalidOperationException("The production query broker did not become ready.", last);
        }

        private void WriteEditorSession(string state, long sequence)
        {
            using var process = Process.GetCurrentProcess();
            var session = new ExternalEditorSession(
                configuration.ConfigurationHash,
                Environment.ProcessId,
                new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds(),
                configuration.InstanceId,
                configuration.PackageVersion,
                configuration.ProjectId,
                sequence,
                editorSessionId,
                ExternalControlProtocol.EditorSessionSchema,
                state,
                ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow));
            session.Validate(configuration);
            ExternalControlProtocol.WriteCanonical(
                store.Paths,
                store.Paths.EditorSessionPath,
                session,
                replace: File.Exists(store.Paths.EditorSessionPath));
        }

        private void CreateCorpus()
        {
            _ = allowFocusedSyntheticCorpus;
#if !RESDB_PROVIDER_VALIDATION_HARNESS
            if (!allowFocusedSyntheticCorpus)
            {
                throw new InvalidOperationException(
                    "Provider Golden validation requires the validation harness build.");
            }

            WriteAsset(
                "Assets/Golden/Targets/GoldenBehaviour.cs",
                "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                Encoding.UTF8.GetBytes("internal sealed class GoldenBehaviour {}\n"));
            WriteAsset(
                "Assets/Golden/Basic.prefab",
                "bcbcbcbcbcbcbcbcbcbcbcbcbcbcbcbc",
                Encoding.UTF8.GetBytes(
                    "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                    "--- !u!1 &1\nGameObject:\n  m_Name: Basic\n"));
#else
            YamlProvider.GoldenCorpusDefinitions.Validate();
            foreach (var target in YamlProvider.GoldenCorpusDefinitions.Targets)
            {
                WriteAsset(target.LogicalPath, target.Guid, target.Content);
            }

            foreach (var fixture in YamlProvider.GoldenCorpusDefinitions.Fixtures.Where(value =>
                value.ExpectedTerminal == YamlProvider.GoldenTerminalOutcome.Completed))
            {
                WriteAsset(fixture.SourcePath, fixture.SourceGuid, Encoding.UTF8.GetBytes(fixture.Content));
            }
#endif
            WriteAsset(
                "Assets/Config.asmdef",
                "abababababababababababababababab",
                Encoding.UTF8.GetBytes("{\"name\":\"Fixture\"}\n"));
            WriteAsset(
                "Assets/Binary.asset",
                "acacacacacacacacacacacacacacacac",
                new byte[8 * 1024]);
            var invalid = Path.Combine(projectRoot, "Assets", "Broken.asset");
            File.WriteAllText(invalid, "broken-meta-fixture\n", new UTF8Encoding(false));
            File.WriteAllText(
                invalid + ".meta",
                "fileFormatVersion: 2\nguid: \"unterminated\n",
                new UTF8Encoding(false));
            var ignored = Path.Combine(projectRoot, "Assets", "AIWork", "Ignored.prefab");
            Directory.CreateDirectory(Path.GetDirectoryName(ignored)!);
            File.WriteAllText(ignored, "%YAML 1.1\n--- !u!1 &1\nGameObject:\n  m_Name: Ignored\n");
            File.WriteAllText(
                ignored + ".meta",
                "fileFormatVersion: 2\nguid: cdcdcdcdcdcdcdcdcdcdcdcdcdcdcdcd\nNativeFormatImporter:\n  externalObjects: {}\n");
        }

        private void WriteAsset(string logicalPath, string guid, byte[] content)
        {
            var physical = Path.Combine(
                projectRoot,
                logicalPath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(physical)!);
            File.WriteAllBytes(physical, content);
            File.WriteAllText(
                physical + ".meta",
                $"fileFormatVersion: 2\nguid: {guid}\nNativeFormatImporter:\n  externalObjects: {{}}\n",
                new UTF8Encoding(false));
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
