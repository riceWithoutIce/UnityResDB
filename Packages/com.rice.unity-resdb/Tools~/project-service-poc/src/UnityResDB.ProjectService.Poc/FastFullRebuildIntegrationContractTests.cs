using System.Diagnostics;
using System.Text;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class FastFullRebuildIntegrationContractTests
{
    private static readonly (string Name, Action<ProjectServicePaths> Run)[] Fixtures =
    {
        ("mixed_routes_publish_and_recover_one_source_bound_generation",
            MixedRoutesPublishAndRecoverOneSourceBoundGeneration),
        ("source_capacity_manifest_inventory_and_route_failures_close",
            SourceCapacityManifestInventoryAndRouteFailuresClose),
        ("handoff_receipt_candidate_and_publication_evidence_fail_closed",
            HandoffReceiptCandidateAndPublicationEvidenceFailClosed),
        ("termination_and_cleanup_uncertainty_preserve_the_initiating_result",
            TerminationAndCleanupUncertaintyPreserveTheInitiatingResult)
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

    private static void MixedRoutesPublishAndRecoverOneSourceBoundGeneration(
        ProjectServicePaths paths)
    {
        FastRouteIntegrationContractTests.ProductionFixture? fixtureRef = null;
        var watcherStartedBeforeInventory = false;
        var production = new RecordingProductionObserver(observation =>
        {
            if (observation.Phase == SourceEpochProductionPhases.InventoryCapture)
            {
                watcherStartedBeforeInventory |=
                    fixtureRef?.LastCoordinator?.LastSession?.WatcherStarted == true;
            }
        });
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "full-rebuild-success",
            NullSourceEpochProductionObserver.Instance);
        fixtureRef = fixture;
        var targetGuid = GuidFor(900);
        fixture.AddIdentityOnly("Assets/Generated.cs", GuidFor(1));
        fixture.AddOrdinaryYaml("Assets/Generated.asset", GuidFor(2), targetGuid);
        fixture.AddLargeYaml("Assets/Generated.unity", GuidFor(3), targetGuid);
        fixture.SeedPriorGeneration();
        var prior = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The generated integration fixture did not create its prior generation.");
        var priorReader = new PriorGenerationPublicationObserver(
            fixture.Publisher,
            prior);

        var result = fixture.RunFullRebuild(production, priorReader);
        var coordinator = fixture.LastCoordinator ?? throw new InvalidOperationException(
            "The generated integration fixture did not retain its coordinator.");
        var session = coordinator.LastSession ?? throw new InvalidOperationException(
            "The internal Fast coordinator did not create its production session.");
        var active = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The internal Fast coordinator did not publish an active generation.");
        var database = Aggregator.AggregatorDatabase.Inspect(active.DatabasePath);
        var handoffEvidence = IndexWorkerProtocol.ReadFastHandoff(
            paths,
            fixture.WorkerPaths.HandoffPath);
        var receiptEvidence = IndexWorkerProtocol.ReadSourceEpochWorkerReceipt(
            paths,
            fixture.WorkerPaths.ReceiptPath,
            handoffEvidence.Handoff,
            handoffEvidence.Sha256);
        var completedRoutes = production.Observations
            .Where(value => value.Phase == SourceEpochProductionPhases.RouteCompleted)
            .Select(value => value.RouteOwner)
            .ToArray();
        var metrics = result.WorkerMetrics ?? throw new InvalidOperationException(
            "The bounded Fast result omitted production Worker metrics.");
        var capacity = result.Capacity ?? throw new InvalidOperationException(
            "The bounded Fast result omitted Governor telemetry.");
        var epochEvidence = result.Epoch ?? throw new InvalidOperationException(
            "The bounded Fast result omitted Source Epoch evidence.");
        var expectedEvidence = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Assets/Generated.cs"] = Aggregator.SourceEvidenceKinds.StrongIdentityV1,
            ["Assets/Generated.asset"] = Aggregator.SourceEvidenceKinds.ContentSha256V1,
            ["Assets/Generated.unity"] = Aggregator.SourceEvidenceKinds.ContentSha256V1
        };
        var sourceEvidenceMatches = database.Assets.Count == expectedEvidence.Count &&
            database.Assets.All(value =>
                expectedEvidence.TryGetValue(value.SourcePath, out var expected) &&
                string.Equals(value.SourceEvidenceKind, expected, StringComparison.Ordinal) &&
                string.Equals(
                    value.SourceEvidenceDigest,
                    value.SourceSha256,
                    StringComparison.Ordinal));
        var timing = result.Timing;
        var allStagesComplete = timing.Stages.All(value =>
            value.Entered && value.Completed && value.IntervalCount > 0 &&
            value.InclusiveMicroseconds >= value.ExclusiveMicroseconds);
        var generationFiles = Directory.EnumerateFiles(active.GenerationDirectory)
            .Select(value => Path.GetFileName(value) ?? string.Empty)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();

        Require(
            result.Outcome == SourceEpochOutcome.Converged &&
            result.Reason == SourceEpochReason.None && result.Published &&
            !result.Recovered &&
            result.CommandIdentity == SourceEpochWorkerFastHandoff.ExpectedCommandIdentity &&
            result.ProfileIdentity == SourceEpochWorkerFastHandoff.ExpectedProfileIdentity &&
            result.ResultIdentity == SourceEpochWorkerFastHandoff.ExpectedResultIdentity &&
            result.HandoffSha256 == handoffEvidence.Sha256 &&
            result.ReceiptSha256 == receiptEvidence.Sha256 &&
            epochEvidence is
            {
                Outcome: SourceEpochOutcome.Converged,
                Reason: SourceEpochReason.None,
                RoundCount: >= 1 and <= 3,
                SourceInventoryContentBytesRead: 0,
                MetaInventoryContentBytesRead: 0,
                ProofSha256: not null
            } &&
            epochEvidence.ProofSha256 == receiptEvidence.Receipt.ProofSha256 &&
            result.CandidateStatus == "valid_complete" &&
            result.CandidateLogicalContentSha256 == active.LogicalContentSha256 &&
            result.CandidateDatabaseSha256 == active.DatabaseSha256 &&
            result.ActiveLogicalContentBefore == prior.LogicalContentSha256 &&
            result.ActiveLogicalContentAfter == active.LogicalContentSha256 &&
            active.Generation == fixture.Handoff.Generation &&
            active.DatabaseSha256 == IndexWorkerProtocol.ComputeSha256(active.DatabasePath) &&
            File.Exists(active.ManifestPath) && File.Exists(active.ActivePointerPath) &&
            generationFiles.SequenceEqual(new[]
            {
                ".unity-resdb-publication-v1",
                "generation.json",
                "resdb.sqlite"
            }) &&
            File.Exists(fixture.WorkerPaths.ReceiptPath) &&
            !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            "The internal coordinator did not close one matching Fast proof, receipt, candidate, and publication chain.");
        Require(
            fixture.Handoff.CommandIdentity ==
                SourceEpochWorkerFastHandoff.ExpectedCommandIdentity &&
            fixture.Handoff.CommandIdentity != "forensic_capture_v1" &&
            fixture.Handoff.Schema != IndexWorkerRequest.ExpectedSchema &&
            receiptEvidence.Receipt.Schema == SourceEpochWorkerReceipt.ExpectedSchema &&
            receiptEvidence.Receipt.HandoffSha256 == handoffEvidence.Sha256,
            "Fast, Forensic, or v3 request identities were conflated.");
        Require(
            completedRoutes.Length == 3 &&
            completedRoutes.Count(value =>
                value == IndexWorkerProductionRouteOwners.IdentityOnly) == 1 &&
            completedRoutes.Count(value =>
                value == IndexWorkerProductionRouteOwners.OrdinaryYaml) == 1 &&
            completedRoutes.Count(value =>
                value == IndexWorkerProductionRouteOwners.LargeYamlV4) == 1 &&
            session.V4Summary is
            {
                RoutingDecisionCount: 2,
                OrdinaryRouteCount: 1,
                ParallelAdmittedCount: 1,
                ParallelCompletedCount: 1,
                Complete: true
            } &&
            metrics.ProcessedRecordCount == 3 && metrics.IdentityCount == 3 &&
            metrics.ProviderAttemptCount == 2 &&
            metrics.OrdinaryProviderAttemptCount == 1 &&
            metrics.Aggregator.WriterConnectionCount == 1 &&
            metrics.Aggregator.WriterLoopCount == 1 &&
            metrics.Aggregator.QueueHighWater <=
                fixture.Handoff.ExecutionProfile.Limits.AggregatorChannelCapacity &&
            metrics.Aggregator.BackpressureWaitCount >= 0 &&
            metrics.Aggregator.WriterOperationCount > 0 &&
            metrics.Aggregator.TransactionCount > 0 &&
            metrics.Aggregator.CommitCount == metrics.Aggregator.TransactionCount &&
            session.Candidate?.Metrics.MaximumConcurrentWriterOperations == 1 &&
            metrics.StableReaderSourceReadBytes > 0 &&
            metrics.StableReaderMetaReadBytes > 0 &&
            metrics.OrdinaryProviderSourceReadBytes > 0 &&
            metrics.OrdinaryProviderExecutionMicroseconds >=
                metrics.OrdinaryProviderBridgePublicationMicroseconds &&
            database.SchemaVersion == Aggregator.AggregatorDatabase.SchemaVersion &&
            database.ProvisionalFactCount == 0 && database.AssetCount == 3 &&
            database.AttemptCount == 2 && database.CompletedAttemptCount == 2 &&
            database.EvidenceCount >= 2 && database.EdgeCount >= 2 &&
            sourceEvidenceMatches,
            "A generated route bypassed its production owner, current Evidence schema, or single SQLite Writer.");
        Require(
            capacity.RequestedCount == 3 && capacity.GrantedCount == 3 &&
            capacity.ReleasedCount == 3 && capacity.RejectedCount == 0 &&
            capacity.RolledBackCount == 0 && capacity.Balanced &&
            capacity.InternallyConsistent && watcherStartedBeforeInventory &&
            result.Session is
            {
                FactoryCreateCount: 1,
                SessionCreated: true,
                CandidateState: SourceEpochWorkerCandidateState.Completed,
                SessionDisposed: true,
                WatcherDisposed: true,
                WriterClosed: true,
                RuntimeResourcesClosed: true
            },
            "Governor leases, production session, or Writer ownership remained live at publication.");
        Require(
            allStagesComplete && timing.TotalInclusiveMicroseconds >= 0 &&
            timing.TotalExclusiveMicroseconds <= timing.TotalInclusiveMicroseconds &&
            timing.Stage(FastFullRebuildStageNames.ParsingProvider).IntervalCount == 2 &&
            timing.Stage(FastFullRebuildStageNames.AggregatorSqlitePublication)
                .IntervalCount == 2 &&
            timing.Stages.Any(value => value.OverlapsOtherStages &&
                value.InclusiveMicroseconds >= value.ExclusiveMicroseconds),
            "Fast timing did not distinguish bounded inclusive, exclusive, and overlapping stages.");
        Require(
            priorReader.ReadableBeforePublish && File.Exists(prior.DatabasePath) &&
            Aggregator.AggregatorDatabase.Inspect(prior.DatabasePath).LogicalContentSha256 ==
                prior.LogicalContentSha256,
            "The prior generation was not readable through the atomic replacement boundary.");

        var recovered = fixture.RunFullRebuild();
        var recoveredActive = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "Recovery removed the published Fast generation.");
        Require(
            recovered.Outcome == SourceEpochOutcome.Converged && recovered.Published &&
            recovered.Recovered && recovered.ReceiptSha256 == result.ReceiptSha256 &&
            recoveredActive.Generation == active.Generation &&
            recoveredActive.DatabaseSha256 == active.DatabaseSha256 &&
            recovered.Session is
            {
                FactoryCreateCount: 0,
                SessionCreated: false
            } &&
            !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            "Fast recovery restarted production work or duplicated publication.");
    }

    private static void SourceCapacityManifestInventoryAndRouteFailuresClose(
        ProjectServicePaths paths)
    {
        foreach (var scenario in new[]
        {
            "manifest", "inventory", "route", "cancelled", "source-drift", "capacity"
        })
        {
            using var cancellation = new CancellationTokenSource();
            FastRouteIntegrationContractTests.ProductionFixture? fixtureRef = null;
            var inventoryCount = 0;
            var observer = new RecordingProductionObserver(observation =>
            {
                if (scenario == "manifest" &&
                    observation.Phase == SourceEpochProductionPhases.ManifestScan)
                {
                    throw new IOException("Injected generated Manifest failure.");
                }
                if (scenario == "inventory" &&
                    observation.Phase == SourceEpochProductionPhases.InventoryCapture)
                {
                    throw new IOException("Injected generated Inventory failure.");
                }
                if (scenario == "route" &&
                    observation.Phase == SourceEpochProductionPhases.RouteStarting)
                {
                    throw new IOException("Injected generated route failure.");
                }
                if (scenario == "cancelled" &&
                    observation.Phase == SourceEpochProductionPhases.ManifestScan)
                {
                    cancellation.Cancel();
                }
                if (scenario == "source-drift" &&
                    observation.Phase == SourceEpochProductionPhases.InventoryCapture &&
                    ++inventoryCount > 1)
                {
                    fixtureRef!.RewriteIdentityOnly("Assets/Generated.cs", inventoryCount);
                }
            });
            using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
                paths,
                "full-rebuild-failure-" + scenario,
                NullSourceEpochProductionObserver.Instance);
            fixtureRef = fixture;
            fixture.AddIdentityOnly("Assets/Generated.cs", GuidFor(10));
            fixture.SeedPriorGeneration();
            var prior = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
                "The failure fixture did not create its prior generation.");
            GlobalCapacityGovernor? governor = null;
            if (scenario == "capacity")
            {
                governor = GlobalCapacityGovernor.ForWorker(
                    fixture.Handoff.ExecutionProfile.Limits);
                governor.Dispose();
            }

            var result = fixture.RunFullRebuild(
                observer,
                capacityGovernor: governor,
                cancellationToken: cancellation.Token);
            var expectedOutcome = scenario == "cancelled"
                ? SourceEpochOutcome.Cancelled
                : SourceEpochOutcome.Failed;
            var expectedReason = scenario switch
            {
                "inventory" => SourceEpochReason.InventoryFailure,
                "cancelled" => SourceEpochReason.Cancelled,
                "source-drift" => SourceEpochReason.NonConvergent,
                "capacity" => GlobalCapacityGovernor.DisposedReason,
                _ => SourceEpochReason.RouteFailure
            };
            RequireFailureClosed(fixture, prior, result, scenario, expectedOutcome, expectedReason);
            if (scenario == "source-drift")
            {
                Require(
                    result.Epoch is { RoundCount: 3, ProofSha256: null },
                    "Source drift did not exhaust the bounded three-round convergence policy.");
            }
            if (scenario == "capacity")
            {
                Require(
                    result.Capacity is
                    {
                        RequestedCount: 1,
                        GrantedCount: 0,
                        RejectedCount: 1,
                        Balanced: true,
                        InternallyConsistent: true,
                        LastTerminalReason: GlobalCapacityGovernor.DisposedReason
                    },
                    "Capacity rejection did not expose its distinct balanced terminal evidence.");
            }
        }
    }

    private static void HandoffReceiptCandidateAndPublicationEvidenceFailClosed(
        ProjectServicePaths paths)
    {
        foreach (var scenario in new[]
        {
            "malformed-handoff", "replaced-handoff", "replaced-receipt",
            "candidate-mismatch", "publication"
        })
        {
            FastRouteIntegrationContractTests.ProductionFixture? fixtureRef = null;
            ISourceEpochWorkerPublicationObserver publication = scenario switch
            {
                "replaced-handoff" => new DelegatePublicationObserver((_, _) =>
                {
                    var fixture = fixtureRef!;
                    ReplaceCanonicalHandoffWorkerLaunchId(
                        paths,
                        fixture,
                        Guid.NewGuid().ToString("D"));
                }),
                "replaced-receipt" => new DelegatePublicationObserver((path, _) =>
                    File.AppendAllText(path, "\n", new UTF8Encoding(false, true))),
                "candidate-mismatch" => new DelegatePublicationObserver((_, _) =>
                {
                    using var stream = new FileStream(
                        fixtureRef!.WorkerPaths.CandidateDatabasePath,
                        FileMode.Append,
                        FileAccess.Write,
                        FileShare.Read);
                    stream.WriteByte(0);
                    stream.Flush(flushToDisk: true);
                }),
                "publication" => new DelegatePublicationObserver((_, _) =>
                    throw new ProjectServiceContractException(
                        "fast_full_rebuild_publication_injected_failure",
                        "Injected generated publication admission failure.")),
                _ => NullSourceEpochWorkerPublicationObserver.Instance
            };
            using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
                paths,
                "full-rebuild-evidence-" + scenario,
                NullSourceEpochProductionObserver.Instance);
            fixtureRef = fixture;
            fixture.AddIdentityOnly("Assets/Generated.cs", GuidFor(20));
            fixture.SeedPriorGeneration();
            var prior = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
                "The evidence fixture did not create its prior generation.");
            if (scenario == "malformed-handoff")
            {
                File.WriteAllText(
                    fixture.WorkerPaths.HandoffPath,
                    "{}\n",
                    new UTF8Encoding(false, true));
            }

            var result = fixture.RunFullRebuild(
                publicationObserver: publication);
            var expectedReason = scenario switch
            {
                "malformed-handoff" => "index_worker_control_json_invalid",
                "replaced-receipt" => "index_worker_control_noncanonical",
                "publication" => "fast_full_rebuild_publication_injected_failure",
                _ => "source_epoch_publication_gate_invalid"
            };
            RequireFailureClosed(
                fixture,
                prior,
                result,
                scenario,
                SourceEpochOutcome.Failed,
                expectedReason,
                requireSession: scenario != "malformed-handoff");
        }
    }

    private static void TerminationAndCleanupUncertaintyPreserveTheInitiatingResult(
        ProjectServicePaths paths)
    {
        var disposeObserver = new RecordingProductionObserver(observation =>
        {
            if (observation.Phase == SourceEpochProductionPhases.SessionDisposed)
            {
                throw new IOException("Injected generated disposal uncertainty.");
            }
        });
        using (var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
                   paths,
                   "full-rebuild-dispose",
                   NullSourceEpochProductionObserver.Instance))
        {
            fixture.AddIdentityOnly("Assets/Generated.cs", GuidFor(30));
            fixture.SeedPriorGeneration();
            var prior = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
                "The disposal fixture did not create its prior generation.");
            var result = fixture.RunFullRebuild(disposeObserver);
            RequireFailureClosed(
                fixture,
                prior,
                result,
                "dispose",
                SourceEpochOutcome.Blocked,
                "source_epoch_worker_termination_unproven",
                expectSessionDisposeCompleted: false);
            Require(
                result.Cleanup is
                {
                    SessionDisposeAttempted: true,
                    SessionDisposeCompleted: false,
                    SessionDisposeFailureCode: "source_epoch_worker_dispose_failed",
                    CandidateOwnershipVerified: true,
                    CandidateDeleteCompleted: true
                } &&
                result.Session is
                {
                    SessionDisposed: true,
                    WatcherDisposed: true,
                    WriterClosed: true,
                    RuntimeResourcesClosed: true
                },
                "Disposal uncertainty did not retain bounded cleanup evidence.");
        }

        var storage = new DeleteFailingCandidateStorage();
        var routeObserver = new RecordingProductionObserver(observation =>
        {
            if (observation.Phase == SourceEpochProductionPhases.RouteStarting)
            {
                throw new IOException("Injected initiating route failure.");
            }
        });
        using (var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
                   paths,
                   "full-rebuild-cleanup",
                   NullSourceEpochProductionObserver.Instance,
                   storage))
        {
            fixture.AddIdentityOnly("Assets/Generated.cs", GuidFor(31));
            fixture.SeedPriorGeneration();
            var prior = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
                "The cleanup fixture did not create its prior generation.");
            var result = fixture.RunFullRebuild(routeObserver);
            Require(
                result.Outcome == SourceEpochOutcome.Failed &&
                result.Reason == SourceEpochReason.RouteFailure && !result.Published &&
                fixture.Publisher.ReadActive()?.Generation == prior.Generation &&
                result.Cleanup is
                {
                    CandidateOwnershipVerified: true,
                    CandidateDeleteAttempted: true,
                    CandidateDeleteCompleted: false,
                    CandidateCleanupFailureCode: "source_epoch_candidate_cleanup_failed"
                } &&
                Directory.Exists(fixture.WorkerPaths.CandidateRoot),
                "Cleanup uncertainty replaced the initiating route result or lost owned residue evidence.");
            fixture.ReleaseOwnedCandidate();
            Require(
                !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
                "The deterministic cleanup fixture did not release its positively owned residue.");
        }
    }

    private static void RequireFailureClosed(
        FastRouteIntegrationContractTests.ProductionFixture fixture,
        Aggregator.PublishedGeneration prior,
        FastFullRebuildRunResult result,
        string scenario,
        string expectedOutcome,
        string expectedReason,
        bool requireSession = true,
        bool expectSessionDisposeCompleted = true)
    {
        var active = fixture.Publisher.ReadActive();
        Require(
            result.Outcome == expectedOutcome,
            scenario + " returned an unexpected terminal outcome: " + result.Outcome + ".");
        Require(
            result.Reason == expectedReason,
            scenario + " returned an unexpected terminal reason: " + result.Reason + ".");
        Require(
            !result.Published && !result.Recovered,
            scenario + " crossed publication authority.");
        Require(
            active?.Generation == prior.Generation,
            scenario + " changed the active-generation pointer.");
        Require(
            active?.DatabaseSha256 == prior.DatabaseSha256 &&
            active?.LogicalContentSha256 == prior.LogicalContentSha256,
            scenario + " changed the active-generation identity.");
        Require(
            File.Exists(prior.DatabasePath),
            scenario + " removed the prior-generation database.");
        Require(
            IndexWorkerProtocol.ComputeSha256(prior.DatabasePath) == prior.DatabaseSha256,
            scenario + " changed the prior-generation database bytes.");
        Require(
            Aggregator.AggregatorDatabase.Inspect(prior.DatabasePath).LogicalContentSha256 ==
                prior.LogicalContentSha256,
            scenario + " changed the prior-generation logical content.");
        Require(
            !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            scenario + " retained owned candidate staging.");
        if (requireSession)
        {
            Require(
                result.Session is
                {
                    FactoryCreateCount: 1,
                    SessionCreated: true,
                    CandidateState: SourceEpochWorkerCandidateState.Aborted,
                    SessionDisposed: true,
                    WatcherDisposed: true,
                    WriterClosed: true,
                    RuntimeResourcesClosed: true
                } &&
                result.Cleanup is
                {
                    SessionDisposeAttempted: true,
                    CandidateOwnershipVerified: true,
                    CandidateDeleteCompleted: true
                } &&
                result.Cleanup.SessionDisposeCompleted == expectSessionDisposeCompleted,
                scenario + " leaked its production session, Watcher, Writer, or staging owner.");
        }
        else
        {
            Require(
                result.Session is
                {
                    FactoryCreateCount: 0,
                    SessionCreated: false
                },
                scenario + " started production work before canonical admission completed.");
        }

        if (result.Capacity != null)
        {
            Require(
                result.Capacity.Balanced && result.Capacity.InternallyConsistent,
                scenario + " leaked a Governor lease or waiter.");
        }
    }

    private static void ReplaceCanonicalHandoffWorkerLaunchId(
        ProjectServicePaths paths,
        FastRouteIntegrationContractTests.ProductionFixture fixture,
        string replacementWorkerLaunchId)
    {
        ExternalControlProtocol.RequireUuidV4(
            replacementWorkerLaunchId,
            "replacement_worker_launch_id");
        var path = fixture.WorkerPaths.HandoffPath;
        var original = IndexWorkerProtocol.ReadFastHandoff(paths, path);
        var bytes = File.ReadAllBytes(path);
        var expected = Encoding.UTF8.GetBytes(fixture.Handoff.WorkerLaunchId);
        var replacement = Encoding.UTF8.GetBytes(replacementWorkerLaunchId);
        var offset = bytes.AsSpan().IndexOf(expected);
        Require(
            offset >= 0 &&
            bytes.AsSpan(offset + expected.Length).IndexOf(expected) < 0 &&
            expected.Length == replacement.Length,
            "The generated handoff replacement target was not unique and fixed-width.");
        replacement.AsSpan().CopyTo(bytes.AsSpan(offset, replacement.Length));

        var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".replace.tmp";
        paths.AssertOwned(temporaryPath);
        try
        {
            using (var stream = new FileStream(
                       temporaryPath,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }

        var replaced = IndexWorkerProtocol.ReadFastHandoff(paths, path);
        Require(
            replaced.Handoff.WorkerLaunchId == replacementWorkerLaunchId &&
            replaced.Sha256 != original.Sha256,
            "The generated canonical handoff replacement was not observable.");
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

    private sealed class PriorGenerationPublicationObserver :
        ISourceEpochWorkerPublicationObserver
    {
        private readonly Aggregator.ImmutableGenerationPublisher publisher;
        private readonly Aggregator.PublishedGeneration prior;

        public PriorGenerationPublicationObserver(
            Aggregator.ImmutableGenerationPublisher publisher,
            Aggregator.PublishedGeneration prior)
        {
            this.publisher = publisher;
            this.prior = prior;
        }

        public bool ReadableBeforePublish { get; private set; }

        public void BeforePublish(string receiptPath, string receiptSha256)
        {
            _ = receiptPath;
            _ = receiptSha256;
            var active = publisher.ReadActive();
            ReadableBeforePublish = active != null &&
                active.Generation == prior.Generation &&
                active.DatabaseSha256 == prior.DatabaseSha256 &&
                Aggregator.AggregatorDatabase.Inspect(active.DatabasePath)
                    .LogicalContentSha256 == prior.LogicalContentSha256;
        }

        public void AfterCommit(Aggregator.PublishedGeneration published)
        {
            _ = published;
        }
    }

    private sealed class DelegatePublicationObserver :
        ISourceEpochWorkerPublicationObserver
    {
        private readonly Action<string, string> before;

        public DelegatePublicationObserver(Action<string, string> before)
        {
            this.before = before;
        }

        public void BeforePublish(string receiptPath, string receiptSha256)
        {
            before(receiptPath, receiptSha256);
        }

        public void AfterCommit(Aggregator.PublishedGeneration published)
        {
            _ = published;
        }
    }

    private sealed class DeleteFailingCandidateStorage :
        ISourceEpochWorkerCandidateStorage
    {
        private readonly SourceEpochWorkerCandidateStorage inner = new();

        public void Prepare(ProjectServicePaths paths, SourceEpochWorkerPaths workerPaths)
        {
            inner.Prepare(paths, workerPaths);
        }

        public void VerifyOwnership(
            ProjectServicePaths paths,
            SourceEpochWorkerPaths workerPaths)
        {
            inner.VerifyOwnership(paths, workerPaths);
        }

        public void DeleteOwned(ProjectServicePaths paths, SourceEpochWorkerPaths workerPaths)
        {
            throw new ProjectServiceContractException(
                "source_epoch_candidate_cleanup_failed",
                "Injected generated candidate cleanup uncertainty.");
        }
    }
}
