using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Aggregator = Rice.UnityResDB.FactAggregator;
using StableReader = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal static class SourceEpochWorkerGateContractTests
{
    private static readonly (string Name, Action<ProjectServicePaths> Run)[] Fixtures =
    {
        ("fast_handoff_is_strict_canonical_and_v3_remains_distinct",
            FastHandoffIsStrictCanonicalAndV3RemainsDistinct),
        ("worker_orders_watcher_inventory_manifest_and_provisional_candidate",
            WorkerOrdersWatcherInventoryManifestAndProvisionalCandidate),
        ("mixed_routes_converge_and_publish_once_with_zero_content_inventory",
            MixedRoutesConvergeAndPublishOnceWithZeroContentInventory),
        ("dirty_create_change_delete_rename_and_reclassification_are_path_scoped",
            DirtyChangesArePathScoped),
        ("path_replacement_is_atomic_and_removes_stale_contributions",
            PathReplacementIsAtomicAndRemovesStaleContributions),
        ("proof_and_reread_receipt_are_mandatory_publication_inputs",
            ProofAndRereadReceiptAreMandatory),
        ("watcher_binding_route_deadline_and_cancellation_fail_closed",
            KernelFailuresPreservePriorActive),
        ("prepublication_failure_and_postcommit_recovery_close_exactly",
            FailureAndRecoveryCloseExactly),
        ("receipt_is_bounded_sanitized_and_measurement_remains_unavailable",
            ReceiptIsBoundedAndSanitized)
    };

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return Fixtures.Select(value => RunOne(paths, value.Name, value.Run)).ToArray();
    }

    private static ContractFixtureResult RunOne(
        ProjectServicePaths paths,
        string name,
        Action<ProjectServicePaths> run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            run(paths);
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

    private static void FastHandoffIsStrictCanonicalAndV3RemainsDistinct(
        ProjectServicePaths paths)
    {
        using var fixture = new WorkerFixture(paths, "strict-handoff");
        var evidence = fixture.ReadHandoff();
        Require(
            evidence.Handoff.Schema == SourceEpochWorkerFastHandoff.ExpectedSchema &&
            evidence.Handoff.CommandIdentity ==
                SourceEpochWorkerFastHandoff.ExpectedCommandIdentity &&
            !File.Exists(new IndexWorkerPaths(paths, evidence.Handoff.JobId).RequestPath),
            "Fast handoff reused the v3 request path or identity.");

        var original = File.ReadAllBytes(fixture.WorkerPaths.HandoffPath);
        File.WriteAllBytes(
            fixture.WorkerPaths.HandoffPath,
            original[..^1].Concat(Encoding.UTF8.GetBytes(" \n")).ToArray());
        RequireThrows<ProjectServiceContractException>(
            () => _ = fixture.Run(),
            "index_worker_control_noncanonical");
        Require(fixture.Factory.CreateCount == 0, "Noncanonical handoff reached Worker setup.");
        File.WriteAllBytes(fixture.WorkerPaths.HandoffPath, original);

        var json = Encoding.UTF8.GetString(original).TrimEnd('\n');
        File.WriteAllText(
            fixture.WorkerPaths.HandoffPath,
            json[..^1] + ",\"unknown\":true}\n",
            new UTF8Encoding(false));
        RequireThrows<ProjectServiceContractException>(
            () => _ = fixture.Run(),
            "index_worker_control_json_invalid");
        Require(fixture.Factory.CreateCount == 0, "Unknown handoff member reached Worker setup.");
        File.WriteAllBytes(fixture.WorkerPaths.HandoffPath, original);

        var missingRequiredNode = JsonNode.Parse(json) as JsonObject ??
            throw new InvalidOperationException("Fast handoff must be a JSON object.");
        Require(missingRequiredNode.TryGetPropertyValue(
                "require_complete_candidate", out var requiredValue) &&
            requiredValue?.GetValue<bool>() == true,
            "Required Fast handoff member was not found or changed value.");
        Require(missingRequiredNode.Remove("require_complete_candidate"),
            "Required Fast handoff member could not be removed.");
        var missingRequired = missingRequiredNode.ToJsonString();
        File.WriteAllText(
            fixture.WorkerPaths.HandoffPath,
            missingRequired + "\n",
            new UTF8Encoding(false));
        RequireThrows<ProjectServiceContractException>(
            () => _ = fixture.Run(),
            "index_worker_control_json_invalid");
        Require(fixture.Factory.CreateCount == 0, "Missing handoff member reached Worker setup.");
        File.WriteAllBytes(fixture.WorkerPaths.HandoffPath, original);

        var before = new DirectoryInfo(fixture.ProjectRoot).EnumerateFileSystemInfos(
            "*",
            SearchOption.AllDirectories).Count();
        _ = SourceEpochWorkerFastHandoff.Create(
            paths,
            "job-construction-only",
            Guid.NewGuid().ToString("D"),
            Guid.NewGuid().ToString("D"),
            fixture.ProjectId,
            fixture.ConfigurationSha256,
            new[] { fixture.SourceRootBinding },
            Array.Empty<string>(),
            SourceEpochPathComparison.OrdinalIgnoreCase,
            fixture.AttemptSettings,
            fixture.ExecutionProfile,
            quietWindowMilliseconds: 10,
            roundDeadlineMilliseconds: 100);
        var after = new DirectoryInfo(fixture.ProjectRoot).EnumerateFileSystemInfos(
            "*",
            SearchOption.AllDirectories).Count();
        Require(before == after, "Fast handoff construction enumerated or changed the source tree.");
    }

    private static void WorkerOrdersWatcherInventoryManifestAndProvisionalCandidate(
        ProjectServicePaths paths)
    {
        using var fixture = new WorkerFixture(paths, "ordering");
        fixture.SetEntries(Entry("Assets/First.cs", "code_target", 1));
        var result = fixture.Run();
        Require(result.Published, "Quiet Fast Worker did not publish.");
        Require(
            fixture.Order.SequenceEqual(new[]
            {
                "validated_handoff",
                "watcher_active",
                "initial_inventory",
                "worker_manifest_scan",
                "provisional_candidate",
                "candidate_completed",
                "receipt_reread",
                "publication"
            }) && fixture.Session.Manifest is { Descriptor.RecordCount: 1 } manifest &&
            manifest.Descriptor.Scope.SettingsHash == fixture.Handoff.ScopeSha256 &&
            fixture.Session.Watcher.Disposed &&
            !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            "Fast Worker ownership ordering changed: " + string.Join(",", fixture.Order));
    }

    private static void MixedRoutesConvergeAndPublishOnceWithZeroContentInventory(
        ProjectServicePaths paths)
    {
        using var fixture = new WorkerFixture(paths, "mixed-routes");
        fixture.SetEntries(
            Entry("Assets/Code.cs", "code_target", 10),
            Entry("Assets/Data.asset", "yaml_candidate", 11),
            Entry("Assets/Binary.bin", "opaque", 12));
        var result = fixture.Run();
        Require(
            result.Published && result.Epoch is
            {
                SourceInventoryContentBytesRead: 0,
                MetaInventoryContentBytesRead: 0
            } &&
            fixture.PublicationCount == 1 &&
            fixture.Session.Manifest is { Descriptor.RecordCount: 3 } &&
            fixture.InitialOwners.OrderBy(value => value, StringComparer.Ordinal).SequenceEqual(
                new[] { "route/code_target", "route/opaque", "route/yaml_candidate" }),
            "Mixed Fast routes did not converge through their existing owners.");
    }

    private static void DirtyChangesArePathScoped(ProjectServicePaths paths)
    {
        using var fixture = new WorkerFixture(paths, "dirty-paths");
        fixture.SetEntries(
            Entry("Assets/Changed.asset", "yaml_candidate", 20),
            Entry("Assets/Deleted.cs", "code_target", 21),
            Entry("Assets/Old.bin", "opaque", 22),
            Entry("Assets/Stable.cs", "code_target", 23));
        fixture.OnInitialBuild = current =>
        {
            fixture.SetEntries(
                Entry("Assets/Changed.asset", "opaque", 24),
                Entry("Assets/New.asset", "yaml_candidate", 25),
                Entry("Assets/Renamed.bin", "opaque", 26),
                Entry("Assets/Stable.cs", "code_target", 23));
            current.Emit(SourceEpochWatcherEventKind.Changed, "Assets/Changed.asset");
            current.Emit(SourceEpochWatcherEventKind.Deleted, "Assets/Deleted.cs");
            current.Emit(SourceEpochWatcherEventKind.Created, "Assets/New.asset");
            current.Emit(
                SourceEpochWatcherEventKind.Renamed,
                "Assets/Renamed.bin",
                "Assets/Old.bin");
        };
        var result = fixture.Run();
        var expected = new[]
        {
            "Assets/Changed.asset:route/opaque",
            "Assets/Deleted.cs:route/code_target",
            "Assets/New.asset:route/yaml_candidate",
            "Assets/Old.bin:route/opaque",
            "Assets/Renamed.bin:route/opaque"
        };
        Require(
            result.Published &&
            fixture.Dispatches.Select(value => value.LogicalPath + ":" + value.Owner)
                .SequenceEqual(expected) &&
            fixture.Dispatches.All(value => value.LogicalPath != "Assets/Stable.cs"),
            "Dirty work escaped its frozen path owner or rebuilt a stable path.");
    }

    private static void PathReplacementIsAtomicAndRemovesStaleContributions(
        ProjectServicePaths paths)
    {
        using var fixture = new WorkerFixture(paths, "path-replacement");
        var old = Entry("Assets/Replace.asset", "yaml_candidate", 30);
        fixture.SetEntries(old);
        fixture.OnInitialBuild = watcher =>
        {
            fixture.SetEntries(Entry("Assets/Replace.asset", "opaque", 31));
            watcher.Emit(SourceEpochWatcherEventKind.Changed, "Assets/Replace.asset");
        };
        var result = fixture.Run();
        var database = Aggregator.AggregatorDatabase.Inspect(result.Publication!.DatabasePath);
        Require(
            database.AssetCount == 1 && database.EvidenceCount == 0 && database.EdgeCount == 0 &&
            database.AttemptCount == 0 && database.ProvisionalFactCount == 0 &&
            database.Assets.Single().Guid == GuidFor(31) &&
            database.Assets.Single().SourcePath == "Assets/Replace.asset" &&
            fixture.Session.PublishedFactCount == 1 &&
            fixture.Candidate!.Metrics.WriterConnectionCount == 1 &&
            fixture.Candidate.Metrics.MaximumConcurrentWriterOperations == 1,
            "Atomic path replacement retained a stale identity, attempt, Fact, edge, or Evidence.");
    }

    private static void ProofAndRereadReceiptAreMandatory(ProjectServicePaths paths)
    {
        using var missing = new WorkerFixture(paths, "missing-proof");
        missing.SetEntries(Entry("Assets/A.cs", "code_target", 40));
        missing.Session.CompletionRejectsProof = true;
        var noProof = missing.Run();
        Require(
            !noProof.Published && noProof.ActiveGenerationAfter == noProof.ActiveGenerationBefore,
            "Candidate completion without the exact convergence proof published.");

        using var missingReceipt = new WorkerFixture(paths, "missing-receipt");
        missingReceipt.SetEntries(Entry("Assets/A.cs", "code_target", 401));
        missingReceipt.Observer.BeforePublishAction = File.Delete;
        var missingReceiptResult = missingReceipt.Run();
        Require(!missingReceiptResult.Published, "Missing reread receipt authorized publication.");

        using var malformed = new WorkerFixture(paths, "malformed-receipt");
        malformed.SetEntries(Entry("Assets/A.cs", "code_target", 41));
        malformed.Observer.BeforePublishAction = path => File.WriteAllText(
            path,
            "{}\n",
            new UTF8Encoding(false));
        var malformedResult = malformed.Run();
        Require(
            !malformedResult.Published && malformedResult.Reason != SourceEpochReason.None,
            "Malformed reread receipt authorized publication.");

        using var replaced = new WorkerFixture(paths, "replaced-receipt");
        replaced.SetEntries(Entry("Assets/A.cs", "code_target", 42));
        replaced.Observer.BeforePublishAction = path =>
        {
            var receipt = IndexWorkerProtocol.ReadSourceEpochWorkerReceipt(
                paths,
                path,
                replaced.Handoff,
                replaced.HandoffSha256).Receipt;
            var replacement = receipt with { QuietWaitMicroseconds = receipt.QuietWaitMicroseconds + 1 };
            File.Delete(path);
            IndexWorkerProtocol.WriteSourceEpochWorkerReceipt(
                paths,
                path,
                replacement,
                replaced.Handoff,
                replaced.HandoffSha256);
        };
        var replacedResult = replaced.Run();
        Require(!replacedResult.Published, "Replaced Source Epoch receipt authorized publication.");
    }

    private static void KernelFailuresPreservePriorActive(ProjectServicePaths paths)
    {
        foreach (var scenario in new[]
        {
            "watcher_error", "watcher_overflow", "binding_drift", "route_failure",
            "manifest_failure", "inventory_failure", "non_convergent", "deadline",
            "invalid_candidate", "cancelled"
        })
        {
            using var fixture = new WorkerFixture(paths, "failure-" + scenario);
            fixture.SeedPriorGeneration();
            fixture.SetEntries(Entry("Assets/A.cs", "code_target", 50));
            fixture.ConfigureFailure(scenario);
            var before = fixture.Publisher.ReadActive()!.Generation;
            var result = fixture.Run();
            var after = fixture.Publisher.ReadActive()!.Generation;
            var expectedReason = scenario switch
            {
                "watcher_error" => SourceEpochReason.WatcherError,
                "watcher_overflow" => SourceEpochReason.WatcherOverflow,
                "binding_drift" => SourceEpochReason.ScopeOrConfigurationDrift,
                "route_failure" or "manifest_failure" => SourceEpochReason.RouteFailure,
                "inventory_failure" => SourceEpochReason.InventoryFailure,
                "non_convergent" => SourceEpochReason.NonConvergent,
                "deadline" => SourceEpochReason.Deadline,
                "invalid_candidate" => "source_epoch_candidate_invalid",
                "cancelled" => SourceEpochReason.Cancelled,
                _ => throw new ArgumentOutOfRangeException(nameof(scenario))
            };
            Require(
                !result.Published && before == after &&
                result.Reason == expectedReason &&
                fixture.Session.CandidateState == SourceEpochWorkerCandidateState.Aborted &&
                fixture.Session.Watcher.Disposed &&
                !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
                scenario + " did not preserve the prior active generation and abort owned state.");
        }
    }

    private static void FailureAndRecoveryCloseExactly(ProjectServicePaths paths)
    {
        using var precommit = new WorkerFixture(paths, "precommit-failure");
        precommit.SeedPriorGeneration();
        precommit.SetEntries(Entry("Assets/A.cs", "code_target", 60));
        precommit.Observer.BeforePublishAction = _ => throw new ProjectServiceContractException(
            "injected_before_publication",
            "Injected before publication.");
        var oldGeneration = precommit.Publisher.ReadActive()!.Generation;
        var failed = precommit.Run();
        Require(
            !failed.Published && precommit.Publisher.ReadActive()!.Generation == oldGeneration,
            "Pre-publication failure changed the active generation.");

        using var postcommit = new WorkerFixture(paths, "postcommit-recovery");
        postcommit.SetEntries(Entry("Assets/A.cs", "code_target", 61));
        postcommit.Observer.AfterCommitAction = _ =>
            throw new IOException("Injected interruption after Fast generation commit.");
        RequireThrows<IOException>(
            () => _ = postcommit.Run());
        postcommit.Observer.AfterCommitAction = null;
        var recovered = postcommit.Run();
        Require(
            recovered.Published && recovered.Recovered && postcommit.Factory.CreateCount == 1,
            "Post-commit recovery relaunched work or failed exact evidence closure.");

        var bytes = File.ReadAllBytes(postcommit.WorkerPaths.HandoffPath);
        try
        {
            File.Delete(postcommit.WorkerPaths.HandoffPath);
            var altered = postcommit.Handoff with { Generation = Guid.NewGuid().ToString("D") };
            IndexWorkerProtocol.WriteFastHandoff(
                paths,
                postcommit.WorkerPaths.HandoffPath,
                altered);
            RequireThrows<ProjectServiceContractException>(
                () => _ = postcommit.Run(),
                "source_epoch_worker_receipt_invalid");
        }
        finally
        {
            File.WriteAllBytes(postcommit.WorkerPaths.HandoffPath, bytes);
        }
    }

    private static void ReceiptIsBoundedAndSanitized(ProjectServicePaths paths)
    {
        using var fixture = new WorkerFixture(paths, "receipt-shape");
        fixture.SetEntries(Entry("Assets/A.cs", "code_target", 70));
        var result = fixture.Run();
        var bytes = File.ReadAllBytes(fixture.WorkerPaths.ReceiptPath);
        var text = Encoding.UTF8.GetString(bytes);
        Require(
            result.Published && bytes.Length <= 16 * 1024 && bytes[^1] == (byte)'\n' &&
            !text.Contains(fixture.ProjectRoot, StringComparison.OrdinalIgnoreCase) &&
            !text.Contains("Assets/A.cs", StringComparison.Ordinal) &&
            !text.Contains(Environment.MachineName, StringComparison.OrdinalIgnoreCase) &&
            !text.Contains("process", StringComparison.OrdinalIgnoreCase) &&
            result.Epoch!.SourceInventoryContentBytesRead == 0 &&
            result.Epoch.MetaInventoryContentBytesRead == 0,
            "Source Epoch receipt leaked identity/content detail or exceeded its bound.");

        var groups = new RebuildMeasurementCollector();
        Require(
            groups.Snapshot().Single(value => value.Name == "epoch_convergence").Status ==
                RebuildMeasurementContract.Unavailable,
            "TASK-028 prematurely relabeled production epoch_convergence measurement.");
    }

    private static SourceEpochInventoryEntry Entry(string path, string classification, int seed)
    {
        return new SourceEpochInventoryEntry(
            path,
            classification,
            SourcePresent: true,
            Signature(seed),
            MetaPresent: true,
            Signature(seed + 10_000));
    }

    private static StableReader.FileSignature Signature(int seed)
    {
        return new StableReader.FileSignature(
            StableReader.FileIdentityStrength.Strong,
            (ulong)(seed + 1),
            seed.ToString("x32", System.Globalization.CultureInfo.InvariantCulture),
            seed + 100,
            638_700_000_000_000_000 + seed,
            638_700_000_100_000_000 + seed,
            638_700_000_200_000_000 + seed,
            DeletePending: false);
    }

    private static string GuidFor(int seed)
    {
        return seed.ToString("x32", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string Sha(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static TException RequireThrows<TException>(
        Action action,
        string? expectedCode = null)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException exception)
        {
            if (expectedCode != null)
            {
                var code = exception switch
                {
                    ProjectServiceContractException value => value.Code,
                    _ => null
                };
                Require(code == expectedCode, $"Expected {expectedCode}, got {code}.");
            }

            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }

    private static long ToMicroseconds(Stopwatch stopwatch)
    {
        return (long)Math.Round(
            stopwatch.ElapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private sealed class WorkerFixture : IDisposable
    {
        private readonly ProjectServicePaths paths;
        private readonly string caseRoot;

        public WorkerFixture(ProjectServicePaths paths, string name)
        {
            this.paths = paths;
            caseRoot = paths.CreateCaseRoot("source-epoch-worker-" + name);
            ProjectRoot = Path.Combine(caseRoot, "synthetic-source");
            Directory.CreateDirectory(ProjectRoot);
            SourceRootBinding = new IndexWorkerSourceRoot(
                "Assets",
                ProjectRoot,
                ManifestRootKind.Assets,
                Sha("root:" + name),
                SyntheticFixture: true);
            ProjectId = Guid.NewGuid().ToString("D");
            ConfigurationSha256 = Sha("configuration:" + name);
            var limits = new IndexWorkerLimits(
                ParserConcurrency: 2,
                AggregatorChannelCapacity: 4,
                MaximumOpenAttempts: 4,
                MaximumFactCountPerBatch: 16,
                MaximumFactBytesPerBatch: 64 * 1024,
                MaximumTargetCatalogEntriesPerBatch: 16,
                MaximumTargetCatalogBytesPerBatch: 64 * 1024,
                MaximumInputBytes: 64 * 1024 * 1024,
                MaximumSourceBytes: 64 * 1024 * 1024,
                MaximumWorkingSetBytes: 1024L * 1024 * 1024,
                MinimumAvailableMemoryBytes: 0,
                MaximumWorkerCpuMilliCores: 0,
                CpuSampleWindowMilliseconds: 30_000,
                MinimumLaunchDiskBytes: 0,
                MinimumAvailableDiskBytes: 0,
                MaximumCandidateDatabaseBytes: 1024L * 1024 * 1024,
                FullBuildTargetMilliseconds: 60_000,
                MaximumElapsedMilliseconds: 120_000,
                YamlFileTimeoutMilliseconds: 0,
                HeartbeatIntervalMilliseconds: 50,
                CancellationGraceMilliseconds: 5_000,
                ArtificialFileDelayMilliseconds: 0);
            ExecutionProfile = ProductionExecutionProfileSnapshot.CreatePoc(limits);
            AttemptSettings = IndexWorkerPreviewProfileComposer.Compose(
                IndexWorkerParallelSettingsDocument.CreateDefault(ProjectId));
            Handoff = SourceEpochWorkerFastHandoff.Create(
                paths,
                "job-" + Sha(name)[..24],
                Guid.NewGuid().ToString("D"),
                Guid.NewGuid().ToString("D"),
                ProjectId,
                ConfigurationSha256,
                new[] { SourceRootBinding },
                Array.Empty<string>(),
                SourceEpochPathComparison.OrdinalIgnoreCase,
                AttemptSettings,
                ExecutionProfile,
                quietWindowMilliseconds: 10,
                roundDeadlineMilliseconds: 100);
            WorkerPaths = new SourceEpochWorkerPaths(paths, Handoff.JobId);
            Directory.CreateDirectory(Path.GetDirectoryName(WorkerPaths.HandoffPath)!);
            IndexWorkerProtocol.WriteFastHandoff(paths, WorkerPaths.HandoffPath, Handoff);
            HandoffSha256 = IndexWorkerProtocol.ComputeSha256(WorkerPaths.HandoffPath);
            Session = new TestSession(this);
            Factory = new TestSessionFactory(Session, Order);
            Observer = new TestPublicationObserver(Order);
            Publisher = new Aggregator.ImmutableGenerationPublisher(
                paths.RunRoot,
                paths.PublicationRoot);
        }

        public string ProjectRoot { get; }

        public ProjectServicePaths Paths => paths;

        public string ProjectId { get; }

        public string ConfigurationSha256 { get; }

        public IndexWorkerSourceRoot SourceRootBinding { get; }

        public IndexWorkerAttemptSettingsHandoff AttemptSettings { get; }

        public ProductionExecutionProfileSnapshot ExecutionProfile { get; }

        public SourceEpochWorkerFastHandoff Handoff { get; private set; }

        public SourceEpochWorkerPaths WorkerPaths { get; }

        public string HandoffSha256 { get; }

        public TestSession Session { get; }

        public TestSessionFactory Factory { get; }

        public TestPublicationObserver Observer { get; }

        public Aggregator.ImmutableGenerationPublisher Publisher { get; }

        public List<string> Order { get; } = new();

        public List<string> InitialOwners => Session.Routes.InitialOwners;

        public List<SourceEpochRouteDispatch> Dispatches => Session.Routes.Dispatches;

        public int PublicationCount => Observer.PublicationCount;

        public Aggregator.AggregatorRunResult? Candidate => Session.Candidate;

        public Action<TestWatcher>? OnInitialBuild
        {
            set => Session.Routes.OnInitialBuild = value;
        }

        public (SourceEpochWorkerFastHandoff Handoff, string Sha256) ReadHandoff()
        {
            return IndexWorkerProtocol.ReadFastHandoff(paths, WorkerPaths.HandoffPath);
        }

        public void SetEntries(params SourceEpochInventoryEntry[] entries)
        {
            Session.Inventory.Current = entries;
            SyncSyntheticSourceTree(entries);
        }

        public SourceEpochWorkerGateResult Run()
        {
            return new SourceEpochWorkerGate(paths, Factory, Publisher, Observer)
                .RunAsync(WorkerPaths.HandoffPath, Session.WorkerCancellation.Token)
                .GetAwaiter().GetResult();
        }

        public void SeedPriorGeneration()
        {
            var priorDatabase = Path.Combine(caseRoot, "prior", "resdb.sqlite");
            var candidate = CreateCandidate(priorDatabase, Entry("Assets/Prior.cs", "code_target", 999));
            Publisher.Publish(candidate, Guid.NewGuid().ToString("D"));
        }

        public void ConfigureFailure(string scenario)
        {
            switch (scenario)
            {
                case "watcher_error":
                    Session.Watcher.Fault = SourceEpochWatcherFault.Error;
                    break;
                case "watcher_overflow":
                    Session.Watcher.Fault = SourceEpochWatcherFault.Overflow;
                    break;
                case "binding_drift":
                    Session.Routes.OnInitialBuild = _ => Session.Binding.Current =
                        Session.Binding.Current with { ConfigurationHash = Sha("drift") };
                    break;
                case "route_failure":
                    Session.Routes.OnInitialBuild = watcher =>
                    {
                        SetEntries(Entry("Assets/A.cs", "code_target", 51));
                        watcher.Emit(SourceEpochWatcherEventKind.Changed, "Assets/A.cs");
                    };
                    Session.Routes.ThrowOnDispatch = true;
                    break;
                case "manifest_failure":
                    Session.Routes.ThrowOnInitialBuild = true;
                    break;
                case "inventory_failure":
                    Session.Inventory.ThrowOnCapture = true;
                    break;
                case "non_convergent":
                    Session.Inventory.OnCapture = call => new[]
                    {
                        Entry("Assets/A.cs", "code_target", call == 1 ? 50 : 49 + call)
                    };
                    break;
                case "deadline":
                    Session.Scheduler.AdvancePerWaitTicks = TimeSpan.FromSeconds(1).Ticks;
                    break;
                case "invalid_candidate":
                    Session.ForceInvalidCandidate = true;
                    break;
                case "cancelled":
                    Session.Routes.OnInitialBuild = _ => Session.WorkerCancellation.Cancel();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(scenario));
            }
        }

        public void Dispose()
        {
            Session.WorkerCancellation.Dispose();
        }

        private Aggregator.AggregatorRunResult CreateCandidate(
            string databasePath,
            params SourceEpochInventoryEntry[] entries)
        {
            return TestCandidateBuilder.Build(databasePath, entries);
        }

        private void SyncSyntheticSourceTree(IReadOnlyList<SourceEpochInventoryEntry> entries)
        {
            foreach (var existing in Directory.EnumerateFiles(
                         ProjectRoot,
                         "*",
                         SearchOption.AllDirectories))
            {
                File.Delete(existing);
            }

            foreach (var entry in entries)
            {
                const string logicalRoot = "Assets/";
                Require(
                    entry.LogicalPath.StartsWith(logicalRoot, StringComparison.Ordinal),
                    "Synthetic Fast source escaped its logical root.");
                var relative = entry.LogicalPath[logicalRoot.Length..]
                    .Replace('/', Path.DirectorySeparatorChar);
                var sourcePath = Path.GetFullPath(Path.Combine(ProjectRoot, relative));
                Require(
                    sourcePath.StartsWith(
                        ProjectRoot + Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase),
                    "Synthetic Fast source escaped its physical root.");
                Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
                var source = entry.ClassificationKey switch
                {
                    "yaml_candidate" => Encoding.UTF8.GetBytes(
                        "%YAML 1.1\n--- !u!114 &1\nMonoBehaviour:\n  m_Name: Generated\n"),
                    "code_target" => Encoding.UTF8.GetBytes("// generated validation source\n"),
                    _ => new byte[] { 0, 1, 2, 3, 4 }
                };
                File.WriteAllBytes(sourcePath, source);
                var seed = checked((int)entry.SourceIdentity!.VolumeSerialNumber!.Value - 1);
                File.WriteAllText(
                    sourcePath + ".meta",
                    $"fileFormatVersion: 2\nguid: {GuidFor(seed)}\n",
                    new UTF8Encoding(false));
            }
        }
    }

    private sealed class TestSessionFactory : ISourceEpochWorkerSessionFactory
    {
        private readonly TestSession session;
        private readonly List<string> order;

        public TestSessionFactory(TestSession session, List<string> order)
        {
            this.session = session;
            this.order = order;
        }

        public int CreateCount { get; private set; }

        public ValueTask<ISourceEpochWorkerSession> CreateAsync(
            ProjectServicePaths paths,
            SourceEpochWorkerPaths workerPaths,
            SourceEpochWorkerFastHandoff handoff,
            string handoffSha256,
            CancellationToken cancellationToken)
        {
            _ = paths;
            _ = handoffSha256;
            cancellationToken.ThrowIfCancellationRequested();
            handoff.Validate(paths);
            CreateCount++;
            order.Add("validated_handoff");
            session.Initialize(workerPaths, handoff);
            return ValueTask.FromResult<ISourceEpochWorkerSession>(session);
        }
    }

    private sealed class TestSession : ISourceEpochWorkerSession
    {
        private readonly WorkerFixture fixture;
        private SourceEpochWorkerFastHandoff? handoff;
        private SourceEpochWorkerPaths? workerPaths;
        private Aggregator.AggregatorLimits? aggregatorLimits;
        private bool disposed;
        private bool publicationCommitted;

        public TestSession(WorkerFixture fixture)
        {
            this.fixture = fixture;
            Binding = new TestBindingProbe(fixture.Handoff.CreateBindingInput());
            Inventory = new TestInventory(fixture.Order);
            Scheduler = new TestScheduler();
            Watcher = new TestWatcher(fixture.Order, Scheduler);
            Routes = new TestRoutes(fixture, Watcher, this);
        }

        public CancellationTokenSource WorkerCancellation { get; } = new();

        public TestBindingProbe Binding { get; }

        ISourceEpochBindingProbe ISourceEpochWorkerSession.BindingProbe => Binding;

        public TestInventory Inventory { get; }

        ISourceEpochInventory ISourceEpochWorkerSession.Inventory => Inventory;

        public TestWatcher Watcher { get; }

        ISourceEpochWatcherObservation ISourceEpochWorkerSession.Watcher => Watcher;

        public TestRoutes Routes { get; }

        ISourceEpochRouteExecutor ISourceEpochWorkerSession.Routes => Routes;

        public TestScheduler Scheduler { get; }

        ISourceEpochScheduler ISourceEpochWorkerSession.Scheduler => Scheduler;

        public bool CompletionRejectsProof { get; set; }

        public bool ForceInvalidCandidate { get; set; }

        public SourceEpochWorkerCandidateState CandidateState { get; private set; } =
            SourceEpochWorkerCandidateState.Provisional;

        public Aggregator.AggregatorRunResult? Candidate { get; private set; }

        public ReconcileManifestSnapshot? Manifest { get; set; }

        public int PublishedFactCount { get; private set; }

        private Aggregator.SingleWriterFactAggregator? aggregator;

        public void Initialize(
            SourceEpochWorkerPaths workerPaths,
            SourceEpochWorkerFastHandoff fastHandoff)
        {
            handoff = fastHandoff;
            this.workerPaths = workerPaths;
            aggregatorLimits = new Aggregator.AggregatorLimits(
                fastHandoff.ExecutionProfile.Limits.AggregatorChannelCapacity,
                fastHandoff.ExecutionProfile.Limits.MaximumOpenAttempts,
                new Aggregator.FactBatchLimits(
                    fastHandoff.ExecutionProfile.Limits.MaximumFactCountPerBatch,
                    fastHandoff.ExecutionProfile.Limits.MaximumFactBytesPerBatch),
                new Aggregator.TargetCatalogBatchLimits(
                    fastHandoff.ExecutionProfile.Limits.MaximumTargetCatalogEntriesPerBatch,
                    fastHandoff.ExecutionProfile.Limits.MaximumTargetCatalogBytesPerBatch));
        }

        public async ValueTask ApplyInitialManifestAsync(CancellationToken cancellationToken)
        {
            if (aggregator != null || workerPaths == null || aggregatorLimits == null)
            {
                throw new InvalidOperationException(
                    "Fast Worker provisional candidate initialization is invalid.");
            }

            aggregator = new Aggregator.SingleWriterFactAggregator(
                workerPaths.CandidateDatabasePath,
                aggregatorLimits,
                cancellationToken: WorkerCancellation.Token);
            foreach (var entry in Inventory.Current.OrderBy(
                         value => value.LogicalPath,
                         StringComparer.Ordinal))
            {
                await PublishEntryAsync(entry, replacement: false, cancellationToken)
                    .ConfigureAwait(false);
            }
        }

        public async ValueTask ApplyDispatchAsync(
            SourceEpochRouteDispatch dispatch,
            CancellationToken cancellationToken)
        {
            var entry = Inventory.Current.FirstOrDefault(value =>
                string.Equals(value.LogicalPath, dispatch.LogicalPath, StringComparison.Ordinal));
            if (entry == null)
            {
                await RequireAggregator().PublishAsync(
                    new Aggregator.AssetContributionRemoved(dispatch.LogicalPath),
                    cancellationToken).ConfigureAwait(false);
                return;
            }

            await PublishEntryAsync(entry, replacement: true, cancellationToken)
                .ConfigureAwait(false);
        }

        public async ValueTask<Aggregator.AggregatorRunResult> CompleteCandidateAsync(
            SourceEpochConvergenceProof proof,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (CompletionRejectsProof || proof.BindingIdentity != handoff!.BindingIdentity)
            {
                throw new ProjectServiceContractException(
                    "source_epoch_candidate_proof_mismatch",
                    "Candidate completion rejected the convergence proof.");
            }

            await RequireAggregator().PublishAsync(
                new Aggregator.CandidateCatalogCompleted(
                    Inventory.Current.Count,
                    TargetCatalogBatchCount: 0,
                    TargetCatalogEntryCount: 0,
                    SerializedTargetCatalogBytes: 0),
                cancellationToken).ConfigureAwait(false);
            var completed = await RequireAggregator().CompleteAsync().ConfigureAwait(false);
            if (ForceInvalidCandidate)
            {
                completed = completed with
                {
                    Database = completed.Database with { CandidateStatus = "valid_degraded" }
                };
            }
            Candidate = completed;
            CandidateState = SourceEpochWorkerCandidateState.Completed;
            fixture.Order.Add("candidate_completed");
            return completed;
        }

        public async ValueTask DisposeAsync()
        {
            if (!disposed)
            {
                disposed = true;
                try
                {
                    if (aggregator != null)
                    {
                        await aggregator.DisposeAsync().ConfigureAwait(false);
                    }
                }
                finally
                {
                    Watcher.Dispose();
                }
            }
        }

        public void MarkPublicationCommitted()
        {
            if (CandidateState != SourceEpochWorkerCandidateState.Completed)
            {
                throw new InvalidOperationException(
                    "A Fast Worker candidate cannot publish before completion.");
            }

            publicationCommitted = true;
        }

        public void AbortCandidate()
        {
            if (!publicationCommitted)
            {
                CandidateState = SourceEpochWorkerCandidateState.Aborted;
            }
        }

        private async ValueTask PublishEntryAsync(
            SourceEpochInventoryEntry entry,
            bool replacement,
            CancellationToken cancellationToken)
        {
            var identity = CreateIdentity(entry);
            if (entry.ClassificationKey == "yaml_candidate")
            {
                var provisional = new Aggregator.ProvisionalAssetIdentityInput(
                    identity.Guid,
                    identity.SourcePath,
                    identity.ResourceClass,
                    identity.NodeKind,
                    identity.OutgoingCoverage,
                    identity.MetaSha256,
                    identity.SourceLength);
                await RequireAggregator().PublishAsync(
                    replacement
                        ? new Aggregator.ProvisionalAssetIdentityReplaced(provisional)
                        : new Aggregator.ProvisionalAssetIdentityAccepted(provisional),
                    cancellationToken).ConfigureAwait(false);
                await RequireAggregator().PublishAsync(
                    new Aggregator.AssetIdentityFinalized(identity),
                    cancellationToken).ConfigureAwait(false);
                var attemptId = "fast-yaml-" + identity.Guid;
                await RequireAggregator().PublishAsync(
                    new Aggregator.ProviderFileStarted(
                        attemptId,
                        identity.SourcePath,
                        identity.Guid,
                        "unity_yaml_v1",
                        "single_stream_v1"),
                    cancellationToken).ConfigureAwait(false);
                var targetGuid = GuidFor(checked(
                    (int)entry.SourceIdentity!.VolumeSerialNumber!.Value + 100_000));
                var fact = new Aggregator.ReferenceFactInput(
                    identity.Guid,
                    targetGuid,
                    Aggregator.ReferenceRelation.SerializedReference,
                    new Aggregator.ReferenceEvidenceInput(
                        identity.SourcePath,
                        "unity_yaml_v1",
                        new Aggregator.SourceDocumentIdentity(0, 114, 1, Stripped: false),
                        "m_Target",
                        SourceLine: 1,
                        SourceColumn: 1,
                        TargetFileId: null,
                        SerializedType: null,
                        MetaFirst: null));
                var batch = Aggregator.FactBatchInput.Create(0, new[] { fact });
                await RequireAggregator().PublishAsync(
                    new Aggregator.FactBatchProduced(attemptId, identity.SourcePath, batch),
                    cancellationToken).ConfigureAwait(false);
                PublishedFactCount++;
                await RequireAggregator().PublishAsync(
                    new Aggregator.ProviderFileCompleted(
                        attemptId,
                        identity.SourcePath,
                        BatchCount: 1,
                        FactCount: 1,
                        SerializedFactBytes: batch.SerializedByteCount,
                        Aggregator.ProviderAttemptEvidence.Empty),
                    cancellationToken).ConfigureAwait(false);
                return;
            }

            await RequireAggregator().PublishAsync(
                replacement
                    ? new Aggregator.AssetIdentityReplaced(identity)
                    : new Aggregator.AssetIdentityAccepted(identity),
                cancellationToken).ConfigureAwait(false);
        }

        private static Aggregator.AssetIdentityInput CreateIdentity(
            SourceEpochInventoryEntry entry)
        {
            var sourceIdentity = entry.SourceIdentity ?? throw new InvalidOperationException(
                "Generated Source Epoch entry is missing its source identity.");
            var metaIdentity = entry.MetaIdentity ?? throw new InvalidOperationException(
                "Generated Source Epoch entry is missing its meta identity.");
            var volumeSerialNumber = sourceIdentity.VolumeSerialNumber ??
                throw new InvalidOperationException(
                    "Generated Source Epoch source identity is not strong.");
            var guid = GuidFor(checked((int)volumeSerialNumber - 1));
            var sourceDigest = StableReader.StrongIdentityEvidence.ComputeDigest(
                sourceIdentity);
            var metaDigest = StableReader.StrongIdentityEvidence.ComputeDigest(
                metaIdentity);
            var (node, coverage) = entry.ClassificationKey switch
            {
                "yaml_candidate" => (
                    Aggregator.AssetNodeKind.Structured,
                    Aggregator.OutgoingCoverageKind.Structured),
                "code_target" => (
                    Aggregator.AssetNodeKind.IdentityOnly,
                    Aggregator.OutgoingCoverageKind.IdentityOnly),
                _ => (
                    Aggregator.AssetNodeKind.Opaque,
                    Aggregator.OutgoingCoverageKind.Opaque)
            };
            return new Aggregator.AssetIdentityInput(
                guid,
                entry.LogicalPath,
                entry.ClassificationKey,
                node,
                coverage,
                metaDigest,
                sourceDigest,
                Aggregator.SourceEvidenceKinds.StrongIdentityV1,
                sourceDigest,
                entry.SourceIdentity.Length);
        }

        private Aggregator.SingleWriterFactAggregator RequireAggregator()
        {
            return aggregator ?? throw new InvalidOperationException(
                "Fast Worker provisional Aggregator was not initialized.");
        }
    }

    private sealed class TestBindingProbe : ISourceEpochBindingProbe
    {
        public TestBindingProbe(SourceEpochBindingInput current)
        {
            Current = current;
        }

        public SourceEpochBindingInput Current { get; set; }

        public SourceEpochBindingInput Capture() => Current;
    }

    private sealed class TestInventory : ISourceEpochInventory
    {
        private readonly List<string> order;

        public TestInventory(List<string> order)
        {
            this.order = order;
        }

        public IReadOnlyList<SourceEpochInventoryEntry> Current { get; set; } =
            Array.Empty<SourceEpochInventoryEntry>();

        public int CaptureCount { get; private set; }

        public bool ThrowOnCapture { get; set; }

        public Func<int, IReadOnlyList<SourceEpochInventoryEntry>>? OnCapture { get; set; }

        public ValueTask<SourceEpochInventoryCapture> CaptureAsync(
            SourceEpochFrozenBinding binding,
            CancellationToken cancellationToken)
        {
            _ = binding;
            cancellationToken.ThrowIfCancellationRequested();
            if (ThrowOnCapture)
            {
                throw new IOException("Injected zero-content Inventory failure.");
            }

            CaptureCount++;
            if (OnCapture != null)
            {
                Current = OnCapture(CaptureCount);
            }
            if (CaptureCount == 1)
            {
                order.Add("initial_inventory");
            }

            return ValueTask.FromResult(new SourceEpochInventoryCapture(
                Current,
                SourceContentBytesRead: 0,
                MetaContentBytesRead: 0));
        }
    }

    private sealed class TestWatcher : ISourceEpochWatcherObservation
    {
        private readonly List<string> order;
        private readonly TestScheduler scheduler;
        private readonly List<SourceEpochWatcherEvent> events = new();
        private bool sealedWatcher;

        public TestWatcher(List<string> order, TestScheduler scheduler)
        {
            this.order = order;
            this.scheduler = scheduler;
        }

        public SourceEpochWatcherFault Fault { get; set; }

        public bool Disposed { get; private set; }

        public void Start()
        {
            if (sealedWatcher)
            {
                throw new InvalidOperationException("Watcher was already sealed.");
            }

            order.Add("watcher_active");
        }

        public void Dispose()
        {
            Disposed = true;
        }

        public void Emit(
            SourceEpochWatcherEventKind kind,
            string logicalPath,
            string? previousLogicalPath = null)
        {
            events.Add(new SourceEpochWatcherEvent(
                events.Count + 1,
                scheduler.NowTicks,
                kind,
                logicalPath,
                previousLogicalPath));
        }

        public SourceEpochWatcherRead ReadSince(long afterSequence) => CreateRead(afterSequence);

        public SourceEpochWatcherSeal TrySeal(long expectedHighWatermark)
        {
            var read = CreateRead(expectedHighWatermark);
            sealedWatcher = Fault == SourceEpochWatcherFault.None &&
                read.HighWatermark == expectedHighWatermark;
            return new SourceEpochWatcherSeal(sealedWatcher, read);
        }

        private SourceEpochWatcherRead CreateRead(long afterSequence)
        {
            var selected = events.Where(value => value.Sequence > afterSequence).ToArray();
            return new SourceEpochWatcherRead(
                events.Count,
                events.Count,
                selected.Length == 0 ? null : selected[^1].ObservedTicks,
                Fault,
                selected);
        }
    }

    private sealed class TestRoutes : ISourceEpochRouteExecutor
    {
        private readonly WorkerFixture fixture;
        private readonly TestWatcher watcher;
        private readonly TestSession session;

        public TestRoutes(
            WorkerFixture fixture,
            TestWatcher watcher,
            TestSession session)
        {
            this.fixture = fixture;
            this.watcher = watcher;
            this.session = session;
        }

        public Action<TestWatcher>? OnInitialBuild { get; set; }

        public bool ThrowOnInitialBuild { get; set; }

        public bool ThrowOnDispatch { get; set; }

        public List<string> InitialOwners { get; } = new();

        public List<SourceEpochRouteDispatch> Dispatches { get; } = new();

        public async ValueTask BuildInitialCandidateAsync(
            SourceEpochFrozenBinding binding,
            CancellationToken cancellationToken)
        {
            _ = binding;
            cancellationToken.ThrowIfCancellationRequested();
            fixture.Order.Add("worker_manifest_scan");
            if (ThrowOnInitialBuild)
            {
                throw new IOException("Injected Worker Manifest failure.");
            }

            var roots = fixture.Handoff.SourceRoots.Select(value => new ProductionSourceRoot(
                new ManifestRootStamp(value.LogicalRoot, value.Kind, value.ResolutionToken),
                value)).ToArray();
            var records = ProductionManifestScanner.Enumerate(
                    roots,
                    new ProductionExcludeMatcher(fixture.Handoff.Excludes),
                    cancellationToken)
                .ToArray();
            foreach (var expected in fixture.Session.Inventory.Current)
            {
                var actual = records.SingleOrDefault(value =>
                    string.Equals(value.LogicalPath, expected.LogicalPath, StringComparison.Ordinal));
                var expectedSeed = checked(
                    (int)expected.SourceIdentity!.VolumeSerialNumber!.Value - 1);
                Require(
                    actual is
                    {
                        State: ManifestRecordState.Indexed
                    } && actual.Guid == GuidFor(expectedSeed) &&
                    actual.ResourceClass == expected.ClassificationKey,
                    "Production Manifest scan did not match the frozen synthetic source.");
            }

            Require(
                records.Length == fixture.Session.Inventory.Current.Count,
                "Production Manifest scan returned an unexpected record set.");
            fixture.Session.Manifest = ReconcileManifestStore.Publish(
                fixture.Paths,
                fixture.WorkerPaths.ManifestRoot,
                new ManifestScopeDescriptor(
                    fixture.Handoff.ScopeSha256,
                    roots.Select(value => value.Scope).ToArray()),
                records,
                new ManifestStoreOptions(new ExternalSortOptions(
                    MaximumChunkRecords: 32,
                    MaximumMergeFanIn: 4,
                    MaximumRecordBytes: 64 * 1024)));
            InitialOwners.AddRange(records.Select(value =>
                ResolveOwner(value.LogicalPath, value.ResourceClass).Owner));
            Require(
                !File.Exists(fixture.WorkerPaths.CandidateDatabasePath),
                "Fast Worker candidate was created before Watcher, Inventory, and Manifest ordering closed.");
            fixture.Order.Add("provisional_candidate");
            await session.ApplyInitialManifestAsync(cancellationToken).ConfigureAwait(false);
            OnInitialBuild?.Invoke(watcher);
        }

        public SourceEpochRouteSelection ResolveOwner(
            string logicalPath,
            string? knownClassificationKey)
        {
            var classification = knownClassificationKey ??
                fixture.Session.Inventory.Current
                    .FirstOrDefault(value => value.LogicalPath == logicalPath)
                    ?.ClassificationKey;
            if (classification == null)
            {
                throw new ProjectServiceContractException(
                    "source_epoch_route_unowned",
                    "A dirty path has no frozen route owner.");
            }
            return new SourceEpochRouteSelection(
                classification,
                "route/" + classification,
                SourceEpochWorkerFastHandoff.ExpectedClassificationPolicyIdentity);
        }

        public async ValueTask DispatchAsync(
            SourceEpochRouteDispatch dispatch,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ThrowOnDispatch)
            {
                throw new IOException("Injected route failure.");
            }

            Dispatches.Add(dispatch);
            await session.ApplyDispatchAsync(dispatch, cancellationToken).ConfigureAwait(false);
        }
    }

    private sealed class TestScheduler : ISourceEpochScheduler
    {
        public long NowTicks { get; private set; }

        public long AdvancePerWaitTicks { get; set; }

        public ValueTask WaitUntilAsync(long dueTicks, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            NowTicks = Math.Max(dueTicks, checked(NowTicks + AdvancePerWaitTicks));
            return ValueTask.CompletedTask;
        }
    }

    private sealed class TestPublicationObserver : ISourceEpochWorkerPublicationObserver
    {
        private readonly List<string> order;

        public TestPublicationObserver(List<string> order)
        {
            this.order = order;
        }

        public Action<string>? BeforePublishAction { get; set; }

        public Action<Aggregator.PublishedGeneration>? AfterCommitAction { get; set; }

        public int PublicationCount { get; private set; }

        public void BeforePublish(string receiptPath, string receiptSha256)
        {
            _ = receiptSha256;
            order.Add("receipt_reread");
            BeforePublishAction?.Invoke(receiptPath);
        }

        public void AfterCommit(Aggregator.PublishedGeneration published)
        {
            PublicationCount++;
            order.Add("publication");
            AfterCommitAction?.Invoke(published);
        }
    }

    private static class TestCandidateBuilder
    {
        public static Aggregator.AggregatorRunResult Build(
            string databasePath,
            IReadOnlyList<SourceEpochInventoryEntry> entries)
        {
            var limits = new Aggregator.AggregatorLimits(
                ChannelCapacity: 4,
                MaximumOpenAttempts: 4,
                new Aggregator.FactBatchLimits(16, 64 * 1024),
                new Aggregator.TargetCatalogBatchLimits(16, 64 * 1024));
            return BuildAsync(databasePath, entries, limits).GetAwaiter().GetResult();
        }

        private static async Task<Aggregator.AggregatorRunResult> BuildAsync(
            string databasePath,
            IReadOnlyList<SourceEpochInventoryEntry> entries,
            Aggregator.AggregatorLimits limits)
        {
            await using var aggregator = new Aggregator.SingleWriterFactAggregator(
                databasePath,
                limits);
            foreach (var entry in entries.OrderBy(value => value.LogicalPath, StringComparer.Ordinal))
            {
                var sourceIdentity = entry.SourceIdentity ?? throw new InvalidOperationException(
                    "Generated baseline entry is missing its source identity.");
                var metaIdentity = entry.MetaIdentity ?? throw new InvalidOperationException(
                    "Generated baseline entry is missing its meta identity.");
                var volumeSerialNumber = sourceIdentity.VolumeSerialNumber ??
                    throw new InvalidOperationException(
                        "Generated baseline source identity is not strong.");
                var guid = GuidFor(checked((int)volumeSerialNumber - 1));
                var sourceDigest = StableReader.StrongIdentityEvidence.ComputeDigest(
                    sourceIdentity);
                var metaDigest = StableReader.StrongIdentityEvidence.ComputeDigest(
                    metaIdentity);
                var (node, coverage) = entry.ClassificationKey switch
                {
                    "yaml_candidate" => (
                        Aggregator.AssetNodeKind.Structured,
                        Aggregator.OutgoingCoverageKind.Structured),
                    "code_target" => (
                        Aggregator.AssetNodeKind.IdentityOnly,
                        Aggregator.OutgoingCoverageKind.IdentityOnly),
                    _ => (
                        Aggregator.AssetNodeKind.Opaque,
                        Aggregator.OutgoingCoverageKind.Opaque)
                };
                await aggregator.PublishAsync(new Aggregator.AssetIdentityAccepted(
                    new Aggregator.AssetIdentityInput(
                        guid,
                        entry.LogicalPath,
                        entry.ClassificationKey,
                        node,
                        coverage,
                        metaDigest,
                        sourceDigest,
                        Aggregator.SourceEvidenceKinds.StrongIdentityV1,
                        sourceDigest,
                        entry.SourceIdentity.Length))).ConfigureAwait(false);
            }

            await aggregator.PublishAsync(new Aggregator.CandidateCatalogCompleted(
                entries.Count,
                TargetCatalogBatchCount: 0,
                TargetCatalogEntryCount: 0,
                SerializedTargetCatalogBytes: 0)).ConfigureAwait(false);
            return await aggregator.CompleteAsync().ConfigureAwait(false);
        }
    }
}
