using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class FastRouteIntegrationContractTests
{
    private static readonly (string Name, Action<ProjectServicePaths> Run)[] Fixtures =
    {
        ("mixed_generated_workload_uses_production_routes_and_single_writer",
            MixedGeneratedWorkloadUsesProductionRoutesAndSingleWriter),
        ("production_route_manifest_inventory_and_cancellation_fail_closed",
            ProductionFailuresRemainDistinct),
        ("cleanup_failures_preserve_initiating_terminal_result",
            CleanupFailuresPreserveInitiatingTerminalResult),
        ("unproven_success_termination_is_blocked_before_publication",
            UnprovenSuccessTerminationIsBlockedBeforePublication)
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

    private static void MixedGeneratedWorkloadUsesProductionRoutesAndSingleWriter(
        ProjectServicePaths paths)
    {
        var observer = new RecordingProductionObserver();
        using var fixture = new ProductionFixture(paths, "mixed", observer);
        var targetGuid = GuidFor(900);
        fixture.AddIdentityOnly("Assets/Generated.cs", GuidFor(1));
        fixture.AddOrdinaryYaml("Assets/Generated.asset", GuidFor(2), targetGuid);
        fixture.AddLargeYaml("Assets/Generated.unity", GuidFor(3), targetGuid);

        var result = fixture.Run();
        var session = fixture.Factory.LastSession ?? throw new InvalidOperationException(
            "The production session factory did not retain its bounded diagnostic state.");
        var completedRoutes = observer.Observations
            .Where(value => value.Phase == SourceEpochProductionPhases.RouteCompleted)
            .Select(value => value.RouteOwner)
            .ToArray();
        var identityOnlyRouteCount = completedRoutes.Count(value =>
            value == IndexWorkerProductionRouteOwners.IdentityOnly);
        var ordinaryYamlRouteCount = completedRoutes.Count(value =>
            value == IndexWorkerProductionRouteOwners.OrdinaryYaml);
        var largeYamlV4RouteCount = completedRoutes.Count(value =>
            value == IndexWorkerProductionRouteOwners.LargeYamlV4);
        var otherRouteCount = completedRoutes.Length - identityOnlyRouteCount -
            ordinaryYamlRouteCount - largeYamlV4RouteCount;
        var cleanup = result.Cleanup;
        var terminalDiagnostic = string.Join(
            ", ",
            $"gate={result.Outcome}/{result.Reason}",
            $"published={result.Published}",
            $"recovered={result.Recovered}",
            $"publication_present={result.Publication != null}",
            $"epoch={result.Epoch?.Outcome ?? "none"}/{result.Epoch?.Reason ?? "none"}",
            $"routes=identity:{identityOnlyRouteCount};ordinary:{ordinaryYamlRouteCount};large_v4:{largeYamlV4RouteCount};other:{otherRouteCount}",
            $"candidate={session.CandidateState};present:{session.Candidate != null}",
            $"cleanup=session:{cleanup?.SessionDisposeFailureCode ?? "none"};candidate:{cleanup?.CandidateCleanupFailureCode ?? "none"}");
        Require(
            result is
            {
                Outcome: SourceEpochOutcome.Converged,
                Reason: SourceEpochReason.None,
                Published: true,
                Recovered: false,
                Publication: not null,
                Epoch:
                {
                    Outcome: SourceEpochOutcome.Converged,
                    Reason: SourceEpochReason.None
                }
            },
            "The mixed production gate did not reach its required terminal state. " +
            terminalDiagnostic);
        var manifest = session.Manifest ?? throw new InvalidOperationException(
            "The production session did not publish its bounded Manifest. " +
            terminalDiagnostic);
        var candidate = session.Candidate ?? throw new InvalidOperationException(
            "The production session did not complete a candidate. " +
            terminalDiagnostic);
        var database = Aggregator.AggregatorDatabase.Inspect(
            result.Publication?.DatabasePath ?? throw new InvalidOperationException(
                "The production Fast route did not publish a database."));
        var v4Summary = session.V4Summary;
        var expectedReceiptDirectoryName = fixture.Handoff.JobId + ".v4-attempts";
        Require(
            result is
            {
                Outcome: SourceEpochOutcome.Converged,
                Reason: SourceEpochReason.None,
                Published: true,
                Recovered: false,
                Epoch.Proof: not null,
                Cleanup.SessionDisposeCompleted: true,
                Cleanup.CandidateOwnershipVerified: true,
                Cleanup.CandidateDeleteCompleted: true
            } &&
            fixture.Factory.CreateCount == 1 &&
            manifest.Descriptor.RecordCount == 3 &&
            manifest.Descriptor.IndexedRecordCount == 3 &&
            completedRoutes.Length == 3 &&
            completedRoutes.Contains(IndexWorkerProductionRouteOwners.IdentityOnly) &&
            completedRoutes.Contains(IndexWorkerProductionRouteOwners.OrdinaryYaml) &&
            completedRoutes.Contains(IndexWorkerProductionRouteOwners.LargeYamlV4) &&
            v4Summary is
            {
                RoutingDecisionCount: 2,
                OrdinaryRouteCount: 1,
                ParallelAdmittedCount: 1,
                ParallelCompletedCount: 1,
                Complete: true
            } &&
            string.Equals(
                v4Summary.ReceiptDirectoryName,
                expectedReceiptDirectoryName,
                StringComparison.Ordinal) &&
            database.AssetCount == 3 && database.AttemptCount == 2 &&
            database.CompletedAttemptCount == 2 && database.ProvisionalFactCount == 0 &&
            database.EvidenceCount >= 2 && database.EdgeCount >= 2 &&
            database.Assets.Select(value => value.SourcePath)
                .OrderBy(value => value, StringComparer.Ordinal)
                .SequenceEqual(new[]
                {
                    "Assets/Generated.asset",
                    "Assets/Generated.cs",
                    "Assets/Generated.unity"
                }) &&
            candidate.Database.CandidateStatus == "valid_complete" &&
            candidate.Metrics.FactCount >= 3 && session.Metrics.ProcessedRecordCount == 3 &&
            session.CurrentRouteCount == 3 && session.IndexedRecordCount == 3 &&
            candidate.Metrics.WriterConnectionCount == 1 &&
            candidate.Metrics.MaximumConcurrentWriterOperations == 1 &&
            session.Metrics.Aggregator.WriterConnectionCount == 1 &&
            session.IsDisposed && session.WatcherDisposed &&
            !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            "The mixed generated workload bypassed a production route, Writer, proof, or cleanup boundary.");
    }

    private static void ProductionFailuresRemainDistinct(ProjectServicePaths paths)
    {
        foreach (var scenario in new[]
        {
            "route", "manifest", "inventory", "cancelled"
        })
        {
            using var cancellation = new CancellationTokenSource();
            var observer = new RecordingProductionObserver(observation =>
            {
                if (scenario == "route" &&
                    observation.Phase == SourceEpochProductionPhases.RouteStarting)
                {
                    throw new IOException("Injected production route failure.");
                }
                if (scenario == "manifest" &&
                    observation.Phase == SourceEpochProductionPhases.ManifestScan)
                {
                    throw new IOException("Injected production Manifest failure.");
                }
                if (scenario == "inventory" &&
                    observation.Phase == SourceEpochProductionPhases.InventoryCapture)
                {
                    throw new IOException("Injected production Inventory failure.");
                }
                if (scenario == "cancelled" &&
                    observation.Phase == SourceEpochProductionPhases.ManifestScan)
                {
                    cancellation.Cancel();
                }
            });
            using var fixture = new ProductionFixture(
                paths,
                "failure-" + scenario,
                observer);
            fixture.AddIdentityOnly("Assets/Generated.cs", GuidFor(10));
            fixture.SeedPriorGeneration();
            var prior = fixture.Publisher.ReadActive()!.Generation;
            var result = fixture.Run(cancellation.Token);
            var expectedOutcome = scenario == "cancelled"
                ? SourceEpochOutcome.Cancelled
                : SourceEpochOutcome.Failed;
            var expectedReason = scenario switch
            {
                "inventory" => SourceEpochReason.InventoryFailure,
                "cancelled" => SourceEpochReason.Cancelled,
                _ => SourceEpochReason.RouteFailure
            };
            Require(
                result.Outcome == expectedOutcome && result.Reason == expectedReason &&
                !result.Published && result.ReceiptSha256 == null &&
                result.Epoch?.Proof == null &&
                fixture.Publisher.ReadActive()!.Generation == prior &&
                fixture.Factory.LastSession is
                {
                    CandidateState: SourceEpochWorkerCandidateState.Aborted,
                    IsDisposed: true,
                    WatcherDisposed: true
                } &&
                result.Cleanup is
                {
                    SessionDisposeCompleted: true,
                    CandidateOwnershipVerified: true,
                    CandidateDeleteCompleted: true
                } &&
                !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
                scenario + " did not retain its production terminal or cleanup boundary.");
        }
    }

    private static void CleanupFailuresPreserveInitiatingTerminalResult(
        ProjectServicePaths paths)
    {
        RunCleanupFailure(
            paths,
            "dispose",
            new SourceEpochWorkerCandidateStorage(),
            failDispose: true,
            cancel: false,
            expectedCleanupCode: "source_epoch_worker_dispose_failed");
        RunCleanupFailure(
            paths,
            "marker-ownership",
            new InjectingCandidateStorage(FailOwnership: true, FailDelete: false),
            failDispose: false,
            cancel: true,
            expectedCleanupCode: "source_epoch_candidate_staging_not_owned");
        RunCleanupFailure(
            paths,
            "owned-delete",
            new InjectingCandidateStorage(FailOwnership: false, FailDelete: true),
            failDispose: false,
            cancel: false,
            expectedCleanupCode: "source_epoch_candidate_cleanup_failed");
    }

    private static void RunCleanupFailure(
        ProjectServicePaths paths,
        string name,
        ISourceEpochWorkerCandidateStorage storage,
        bool failDispose,
        bool cancel,
        string expectedCleanupCode)
    {
        using var cancellation = new CancellationTokenSource();
        var observer = new RecordingProductionObserver(observation =>
        {
            if (observation.Phase == SourceEpochProductionPhases.RouteStarting)
            {
                if (cancel)
                {
                    cancellation.Cancel();
                }
                else
                {
                    throw new IOException("Injected initiating route failure.");
                }
            }
            if (failDispose &&
                observation.Phase == SourceEpochProductionPhases.SessionDisposed)
            {
                throw new IOException("Injected post-disposal failure.");
            }
        });
        using var fixture = new ProductionFixture(paths, "cleanup-" + name, observer, storage);
        fixture.AddIdentityOnly("Assets/Generated.cs", GuidFor(20));
        fixture.SeedPriorGeneration();
        var prior = fixture.Publisher.ReadActive()!.Generation;
        var result = fixture.Run(cancellation.Token);
        var expectedOutcome = cancel
            ? SourceEpochOutcome.Cancelled
            : SourceEpochOutcome.Failed;
        var expectedReason = cancel
            ? SourceEpochReason.Cancelled
            : SourceEpochReason.RouteFailure;
        var actualCleanupCode = failDispose
            ? result.Cleanup?.SessionDisposeFailureCode
            : result.Cleanup?.CandidateCleanupFailureCode;
        Require(
            result.Outcome == expectedOutcome && result.Reason == expectedReason &&
            !result.Published && result.ReceiptSha256 == null &&
            result.Epoch?.Proof == null && actualCleanupCode == expectedCleanupCode &&
            fixture.Publisher.ReadActive()!.Generation == prior &&
            fixture.Factory.LastSession is
            {
                CandidateState: SourceEpochWorkerCandidateState.Aborted,
                IsDisposed: true,
                WatcherDisposed: true
            },
            name + " cleanup replaced the initiating terminal result or leaked live state.");

        fixture.ReleaseOwnedCandidate();
        Require(
            !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            name + " fixture did not close its positively owned validation state.");
    }

    private static void UnprovenSuccessTerminationIsBlockedBeforePublication(
        ProjectServicePaths paths)
    {
        RunUnprovenSuccess(
            paths,
            "dispose",
            new RecordingProductionObserver(observation =>
            {
                if (observation.Phase == SourceEpochProductionPhases.SessionDisposed)
                {
                    throw new IOException("Injected post-disposal termination uncertainty.");
                }
            }),
            new SourceEpochWorkerCandidateStorage(),
            "source_epoch_worker_termination_unproven",
            "source_epoch_worker_dispose_failed",
            expectDisposeCompleted: false,
            expectOwnershipVerified: true);
        RunUnprovenSuccess(
            paths,
            "marker-ownership",
            new RecordingProductionObserver(),
            new InjectingCandidateStorage(FailOwnership: true, FailDelete: false),
            "source_epoch_candidate_ownership_unproven",
            "source_epoch_candidate_staging_not_owned",
            expectDisposeCompleted: true,
            expectOwnershipVerified: false);
    }

    private static void RunUnprovenSuccess(
        ProjectServicePaths paths,
        string name,
        ISourceEpochProductionObserver observer,
        ISourceEpochWorkerCandidateStorage storage,
        string expectedReason,
        string expectedCleanupCode,
        bool expectDisposeCompleted,
        bool expectOwnershipVerified)
    {
        using var fixture = new ProductionFixture(
            paths,
            "blocked-" + name,
            observer,
            storage);
        fixture.AddIdentityOnly("Assets/Generated.cs", GuidFor(30));
        fixture.SeedPriorGeneration();
        var prior = fixture.Publisher.ReadActive()!.Generation;
        var result = fixture.Run();
        var cleanup = result.Cleanup ?? throw new InvalidOperationException(
            "Blocked production completion did not expose bounded cleanup evidence.");
        var actualCleanupCode = expectDisposeCompleted
            ? cleanup.CandidateCleanupFailureCode
            : cleanup.SessionDisposeFailureCode;
        Require(
            result.Outcome == SourceEpochOutcome.Blocked &&
            result.Reason == expectedReason && !result.Published &&
            result.ReceiptSha256 == null && result.Epoch?.Proof == null &&
            cleanup.SessionDisposeAttempted &&
            cleanup.SessionDisposeCompleted == expectDisposeCompleted &&
            cleanup.CandidateOwnershipChecked &&
            cleanup.CandidateOwnershipVerified == expectOwnershipVerified &&
            cleanup.CandidateDeleteCompleted == expectOwnershipVerified &&
            actualCleanupCode == expectedCleanupCode &&
            fixture.Publisher.ReadActive()!.Generation == prior &&
            !File.Exists(fixture.WorkerPaths.ReceiptPath) &&
            fixture.Factory.LastSession is
            {
                CandidateState: SourceEpochWorkerCandidateState.Aborted,
                IsDisposed: true,
                WatcherDisposed: true
            },
            name + " uncertainty retained production publication authority.");

        fixture.ReleaseOwnedCandidate();
        Require(
            !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            name + " fixture did not close its positively owned validation state.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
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

    private static long ToMicroseconds(Stopwatch stopwatch)
    {
        return (long)Math.Round(
            stopwatch.ElapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private sealed class RecordingProductionObserver : ISourceEpochProductionObserver
    {
        private readonly Action<SourceEpochProductionObservation>? action;

        public RecordingProductionObserver(
            Action<SourceEpochProductionObservation>? action = null)
        {
            this.action = action;
        }

        public List<SourceEpochProductionObservation> Observations { get; } = new();

        public void Observe(SourceEpochProductionObservation observation)
        {
            Observations.Add(observation);
            action?.Invoke(observation);
        }
    }

    private sealed class InjectingCandidateStorage : ISourceEpochWorkerCandidateStorage
    {
        private readonly SourceEpochWorkerCandidateStorage inner = new();

        public InjectingCandidateStorage(bool FailOwnership, bool FailDelete)
        {
            this.FailOwnership = FailOwnership;
            this.FailDelete = FailDelete;
        }

        private bool FailOwnership { get; }

        private bool FailDelete { get; }

        public void Prepare(ProjectServicePaths paths, SourceEpochWorkerPaths workerPaths)
        {
            inner.Prepare(paths, workerPaths);
        }

        public void VerifyOwnership(
            ProjectServicePaths paths,
            SourceEpochWorkerPaths workerPaths)
        {
            inner.VerifyOwnership(paths, workerPaths);
            if (FailOwnership)
            {
                throw new ProjectServiceContractException(
                    "source_epoch_candidate_staging_not_owned",
                    "Injected candidate marker ownership uncertainty.");
            }
        }

        public void DeleteOwned(
            ProjectServicePaths paths,
            SourceEpochWorkerPaths workerPaths)
        {
            if (FailDelete)
            {
                throw new IOException("Injected owned candidate deletion failure.");
            }
            inner.DeleteOwned(paths, workerPaths);
        }
    }

    internal sealed class ProductionFixture : IDisposable
    {
        private readonly ProjectServicePaths paths;
        private readonly string caseRoot;
        private readonly ISourceEpochWorkerCandidateStorage storage;
        private readonly SourceEpochWorkerCandidateStorage recoveryStorage = new();
        private readonly bool ownsSourceRoot;
        private readonly ISourceEpochProductionObserver observer;
        private readonly bool diagnosticsCollectionEnabled;

        public ProductionFixture(
            ProjectServicePaths paths,
            string name,
            ISourceEpochProductionObserver observer,
            ISourceEpochWorkerCandidateStorage? storage = null,
            GlobalCapacityGovernor? capacityGovernor = null,
            bool deferLargeYaml = false,
            bool requireCompleteCandidate = true,
            Aggregator.IPublicationFailureInjector? publicationFailureInjector = null,
            string? commandIdentity = null,
            string? coveragePolicyIdentity = null,
            string? productionSourceRoot = null,
            bool diagnosticsCollectionEnabled = true,
            bool externalSourceIsSynthetic = false)
        {
            if (externalSourceIsSynthetic && productionSourceRoot == null)
            {
                throw new ArgumentException(
                    "An external synthetic source requires an explicit source root.",
                    nameof(externalSourceIsSynthetic));
            }
            this.paths = paths;
            this.storage = storage ?? new SourceEpochWorkerCandidateStorage();
            this.observer = observer ?? NullSourceEpochProductionObserver.Instance;
            this.diagnosticsCollectionEnabled = diagnosticsCollectionEnabled;
            caseRoot = paths.CreateCaseRoot("fast-route-integration-" + name);
            SourceRoot = productionSourceRoot == null
                ? Path.Combine(caseRoot, "generated-source")
                : Path.GetFullPath(productionSourceRoot).TrimEnd('\\', '/');
            ownsSourceRoot = productionSourceRoot == null;
            if (productionSourceRoot != null)
            {
                var projectRoot = Path.GetFullPath(paths.ProjectRoot).TrimEnd('\\', '/');
                if (!SourceRoot.StartsWith(
                        projectRoot + Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException(
                        "The production fixture source root escaped its generated project.");
            }
            if (externalSourceIsSynthetic)
            {
                paths.AssertOwned(SourceRoot);
            }
            Directory.CreateDirectory(SourceRoot);
            var v2Configuration = coveragePolicyIdentity ==
                SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity
                    ? new ExternalControlStore(paths).ReadConfiguration()
                    : null;
            var projectId = v2Configuration?.ProjectId ?? Guid.NewGuid().ToString("D");
            var executionProfile = paths.IsProduction
                ? ProductionIndexJob.ObserveExecutionProfile(paths)
                : ProductionExecutionProfileSnapshot.CreatePoc(CreateLimits());
#if RESDB_PROVIDER_VALIDATION_HARNESS
            if (OrdinaryRouteConcurrencyHarnessControl.Limits.Value is { } concurrencyLimits)
                executionProfile = ProductionExecutionProfileSnapshot.CreatePoc(concurrencyLimits);
#endif
            var attemptSettings = IndexWorkerPreviewProfileComposer.Compose(
                IndexWorkerParallelSettingsDocument.CreateDefault(projectId));
            var sourceBinding = new IndexWorkerSourceRoot(
                "Assets",
                SourceRoot,
                ManifestRootKind.Assets,
                Sha("source-root:" + name),
                SyntheticFixture: ownsSourceRoot || externalSourceIsSynthetic);
            var jobId = "job-" + Sha(name)[..24];
            var fenceSha256 = v2Configuration == null ? null :
                new FullRebuildImportQueueV2(paths, v2Configuration)
                    .EstablishFence(jobId).Sha256;
            Handoff = SourceEpochWorkerFastHandoff.Create(
                paths,
                jobId,
                Guid.NewGuid().ToString("D"),
                Guid.NewGuid().ToString("D"),
                projectId,
                v2Configuration?.ConfigurationHash ?? Sha("configuration:" + name),
                new[] { sourceBinding },
                Array.Empty<string>(),
                SourceEpochPathComparison.OrdinalIgnoreCase,
                attemptSettings,
                executionProfile,
                quietWindowMilliseconds: 10,
                roundDeadlineMilliseconds: 120_000,
                requireCompleteCandidate: requireCompleteCandidate,
                deferLargeYaml: deferLargeYaml,
                commandIdentity: commandIdentity,
                coveragePolicyIdentity: coveragePolicyIdentity,
                importQueueFenceSha256: fenceSha256);
            WorkerPaths = new SourceEpochWorkerPaths(paths, Handoff.JobId);
            Directory.CreateDirectory(Path.GetDirectoryName(WorkerPaths.HandoffPath)!);
            IndexWorkerProtocol.WriteFastHandoff(paths, WorkerPaths.HandoffPath, Handoff);
            Factory = new SourceEpochProductionWorkerSessionFactory(
                this.observer,
                capacityGovernor,
                diagnosticsCollectionEnabled: diagnosticsCollectionEnabled);
            Publisher = new Aggregator.ImmutableGenerationPublisher(
                paths.RunRoot,
                paths.PublicationRoot,
                publicationFailureInjector);
        }

        public string SourceRoot { get; }

        public SourceEpochWorkerFastHandoff Handoff { get; }

        public SourceEpochWorkerPaths WorkerPaths { get; }

        public SourceEpochProductionWorkerSessionFactory Factory { get; }

        public Aggregator.ImmutableGenerationPublisher Publisher { get; }

        public void AddIdentityOnly(string logicalPath, string guid)
        {
            WriteAsset(logicalPath, guid, Encoding.UTF8.GetBytes(
                "// generated validation input\n"));
        }

        public void AddOrdinaryYaml(string logicalPath, string guid, string targetGuid)
        {
            WriteAsset(
                logicalPath,
                guid,
                Encoding.UTF8.GetBytes(
                    "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                    "--- !u!114 &1\nMonoBehaviour:\n" +
                    "  m_Target: {fileID: 2100000, guid: " + targetGuid +
                    ", type: 2}\n"));
        }

        public void AddLargeYaml(string logicalPath, string guid, string targetGuid)
        {
            var sourcePath = PhysicalPath(logicalPath);
            Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
            var sourceLength =
                IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes;
            var cut = IndexWorkerAttemptSettingsHandoff.PreviewTargetRangeBytes;
            using (var stream = new FileStream(
                sourcePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                1024 * 1024,
                FileOptions.SequentialScan))
            {
                Write(stream, "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
                WriteDocument(stream, 1, "GeneratedFirst", targetGuid);
                Pad(stream, cut);
                WriteDocument(stream, 2, "GeneratedSecond", targetGuid);
                Pad(stream, sourceLength);
                stream.Flush(flushToDisk: true);
            }
            WriteMeta(sourcePath, guid);
        }

        public void AddMissingMeta(string logicalPath, byte[] content)
        {
            var sourcePath = PhysicalPath(logicalPath);
            Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
            File.WriteAllBytes(sourcePath, content);
        }

        public void AddLargeMissingMeta(string logicalPath)
        {
            var sourcePath = PhysicalPath(logicalPath);
            Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
            using var stream = new FileStream(sourcePath, FileMode.CreateNew, FileAccess.Write,
                FileShare.None);
            Write(stream, "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
            stream.SetLength(IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes);
            stream.Flush(flushToDisk: true);
        }

        public void AddConflictedMeta(
            string logicalPath,
            string leftGuid,
            string rightGuid,
            byte[] content)
        {
            AddMissingMeta(logicalPath, content);
            File.WriteAllText(
                PhysicalPath(logicalPath) + ".meta",
                "fileFormatVersion: 2\n<<<<<<< ours\nguid: " + leftGuid +
                "\n=======\nguid: " + rightGuid + "\n>>>>>>> theirs\n",
                new UTF8Encoding(false, true));
        }

        public void WriteValidMeta(string logicalPath, string guid)
        {
            WriteMeta(PhysicalPath(logicalPath), guid);
        }

        public void WriteRawMeta(string logicalPath, string content)
        {
            File.WriteAllText(
                PhysicalPath(logicalPath) + ".meta",
                content,
                new UTF8Encoding(false, true));
        }

        public void DeleteMeta(string logicalPath)
        {
            File.Delete(PhysicalPath(logicalPath) + ".meta");
        }

        public void SeedPriorGeneration()
        {
            var databasePath = Path.Combine(caseRoot, "prior", "resdb.sqlite");
            Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
            var limits = new Aggregator.AggregatorLimits(
                ChannelCapacity: 4,
                MaximumOpenAttempts: 4,
                new Aggregator.FactBatchLimits(16, 64 * 1024),
                new Aggregator.TargetCatalogBatchLimits(16, 64 * 1024));
            var candidate = CreateEmptyCandidate(databasePath, limits)
                .GetAwaiter().GetResult();
            Publisher.Publish(candidate, Guid.NewGuid().ToString("D"));
        }

        public SourceEpochWorkerGateResult Run(CancellationToken cancellationToken = default)
        {
            return new SourceEpochWorkerGate(
                    paths,
                    Factory,
                    Publisher,
                    candidateStorage: storage)
                .RunAsync(WorkerPaths.HandoffPath, cancellationToken)
                .GetAwaiter().GetResult();
        }

        public FastFullRebuildRunResult RunFullRebuild(
            ISourceEpochProductionObserver? productionObserver = null,
            ISourceEpochWorkerPublicationObserver? publicationObserver = null,
            GlobalCapacityGovernor? capacityGovernor = null,
            IIndexJobMonotonicClock? clock = null,
            CancellationToken cancellationToken = default)
        {
            LastCoordinator = new FastFullRebuildCoordinator(
                paths,
                Publisher,
                productionObserver ?? observer,
                publicationObserver,
                storage,
                capacityGovernor,
                clock: clock,
                diagnosticsCollectionEnabled: diagnosticsCollectionEnabled);
            return LastCoordinator.RunAsync(WorkerPaths.HandoffPath, cancellationToken)
                .GetAwaiter().GetResult();
        }

        public FastFullRebuildCoordinator? LastCoordinator { get; private set; }

        public void RewriteIdentityOnly(string logicalPath, int revision)
        {
            File.WriteAllText(
                PhysicalPath(logicalPath),
                "// generated validation revision " +
                revision.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " +
                new string('x', Math.Max(1, revision)) + "\n",
                new UTF8Encoding(false, true));
        }

        public void ReleaseOwnedCandidate()
        {
            if (Directory.Exists(WorkerPaths.CandidateRoot))
            {
                recoveryStorage.VerifyOwnership(paths, WorkerPaths);
                recoveryStorage.DeleteOwned(paths, WorkerPaths);
            }
        }

        public void Dispose()
        {
            ReleaseOwnedCandidate();
            if (ownsSourceRoot && Directory.Exists(SourceRoot))
            {
                Directory.Delete(SourceRoot, recursive: true);
            }
        }

        private void WriteAsset(string logicalPath, string guid, byte[] content)
        {
            var sourcePath = PhysicalPath(logicalPath);
            Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
            File.WriteAllBytes(sourcePath, content);
            WriteMeta(sourcePath, guid);
        }

        private void WriteMeta(string sourcePath, string guid)
        {
            File.WriteAllText(
                sourcePath + ".meta",
                "fileFormatVersion: 2\nguid: " + guid +
                "\nNativeFormatImporter:\n  externalObjects: {}\n",
                new UTF8Encoding(false, true));
        }

        private string PhysicalPath(string logicalPath)
        {
            const string prefix = "Assets/";
            Require(
                logicalPath.StartsWith(prefix, StringComparison.Ordinal),
                "Generated input escaped its logical root.");
            var path = Path.GetFullPath(Path.Combine(
                SourceRoot,
                logicalPath[prefix.Length..].Replace('/', Path.DirectorySeparatorChar)));
            Require(
                path.StartsWith(
                    SourceRoot + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase),
                "Generated input escaped its physical root.");
            return path;
        }

        private static IndexWorkerLimits CreateLimits()
        {
            return new IndexWorkerLimits(
                ParserConcurrency: 1,
                AggregatorChannelCapacity: 8,
                MaximumOpenAttempts: 4,
                MaximumFactCountPerBatch: 64,
                MaximumFactBytesPerBatch: 256 * 1024,
                MaximumTargetCatalogEntriesPerBatch: 16,
                MaximumTargetCatalogBytesPerBatch: 64 * 1024,
                MaximumInputBytes: 1024L * 1024 * 1024,
                MaximumSourceBytes: 512L * 1024 * 1024,
                MaximumWorkingSetBytes: 4L * 1024 * 1024 * 1024,
                MinimumAvailableMemoryBytes: 0,
                MaximumWorkerCpuMilliCores: 0,
                CpuSampleWindowMilliseconds: 30_000,
                MinimumLaunchDiskBytes: 0,
                MinimumAvailableDiskBytes: 0,
                MaximumCandidateDatabaseBytes: 1024L * 1024 * 1024,
                FullBuildTargetMilliseconds: 300_000,
                MaximumElapsedMilliseconds: 600_000,
                YamlFileTimeoutMilliseconds: 0,
                HeartbeatIntervalMilliseconds: 100,
                CancellationGraceMilliseconds: 5_000,
                ArtificialFileDelayMilliseconds: 0);
        }

        private static async Task<Aggregator.AggregatorRunResult> CreateEmptyCandidate(
            string databasePath,
            Aggregator.AggregatorLimits limits)
        {
            await using var aggregator = new Aggregator.SingleWriterFactAggregator(
                databasePath,
                limits);
            await aggregator.PublishAsync(new Aggregator.CandidateCatalogCompleted(
                IdentityCount: 0,
                TargetCatalogBatchCount: 0,
                TargetCatalogEntryCount: 0,
                SerializedTargetCatalogBytes: 0)).ConfigureAwait(false);
            return await aggregator.CompleteAsync().ConfigureAwait(false);
        }

        private static void WriteDocument(
            FileStream stream,
            long fileId,
            string name,
            string targetGuid)
        {
            Write(
                stream,
                $"--- !u!1 &{fileId}\nGameObject:\n" +
                $"  m_Name: {name}\n" +
                "  m_Target: {fileID: 2100000, guid: " + targetGuid +
                ", type: 2}\n");
        }

        private static void Pad(FileStream stream, long targetPosition)
        {
            var remaining = checked(targetPosition - stream.Position);
            if (remaining < 0)
            {
                throw new InvalidOperationException(
                    "Generated v4 input crossed its fixed boundary.");
            }

            var buffer = new byte[1024 * 1024];
            while (remaining != 0)
            {
                var count = checked((int)Math.Min(buffer.Length, remaining));
                Array.Fill(buffer, (byte)'x', 0, count);
                if (count == 1)
                {
                    buffer[0] = (byte)'\n';
                }
                else
                {
                    buffer[0] = (byte)'#';
                    buffer[count - 1] = (byte)'\n';
                }
                stream.Write(buffer, 0, count);
                remaining -= count;
            }
        }

        private static void Write(FileStream stream, string value)
        {
            stream.Write(Encoding.UTF8.GetBytes(value));
        }
    }
}
