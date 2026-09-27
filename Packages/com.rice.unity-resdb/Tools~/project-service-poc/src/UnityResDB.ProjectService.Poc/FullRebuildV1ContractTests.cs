using Microsoft.Data.Sqlite;
using System.Text.Json;
using Aggregator = Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

internal static class FullRebuildV1ContractTests
{
    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var identityFixtures = ExternalControlContractTests.RunFullRebuildV1Focused(paths);
        var started = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            DeferredLargeYamlIsPublishedAsExplicitlyIncomplete(paths);
            started.Stop();
            return identityFixtures.Concat(new[]
            {
                new ContractFixtureResult(
                    "full_rebuild_v1_defers_large_yaml_with_query_incompleteness",
                    true,
                    started.ElapsedTicks * 1_000_000L / System.Diagnostics.Stopwatch.Frequency,
                    null)
            }).ToArray();
        }
        catch (Exception exception)
        {
            started.Stop();
            return identityFixtures.Concat(new[]
            {
                new ContractFixtureResult(
                    "full_rebuild_v1_defers_large_yaml_with_query_incompleteness",
                    false,
                    started.ElapsedTicks * 1_000_000L / System.Diagnostics.Stopwatch.Frequency,
                    exception.ToString().ReplaceLineEndings(" "))
            }).ToArray();
        }
    }

    private static void DeferredLargeYamlIsPublishedAsExplicitlyIncomplete(
        ProjectServicePaths paths)
    {
        var observer = new RouteObserver();
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "full-rebuild-v1-deferred",
            observer,
            deferLargeYaml: true,
            requireCompleteCandidate: true);
        fixture.AddIdentityOnly("Assets/Generated.cs", GuidFor(1));
        fixture.AddOrdinaryYaml("Assets/Generated.asset", GuidFor(2), GuidFor(1));
        fixture.AddLargeYaml("Assets/Generated.unity", GuidFor(3), GuidFor(1));

        var result = fixture.RunFullRebuild(observer);
        var active = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "Full Rebuild v1 did not publish an active generation.");
        var database = Aggregator.AggregatorDatabase.Inspect(active.DatabasePath);
        var deferred = ReadDeferredAsset(active.DatabasePath);

        Require(result.Published && result.Outcome == SourceEpochOutcome.Converged,
            "Full Rebuild v1 did not converge and publish its candidate.");
        Require(result.CandidateStatus == "valid_complete" &&
                database.CandidateStatus == "valid_complete" &&
                database.SchemaIdentity == Aggregator.AggregatorDatabase.ScopedSchemaIdentity &&
                database.CoverageSchema == Aggregator.AggregatorDatabase.ScopedCoverageSchema &&
                active.CoverageSchema == Aggregator.AggregatorDatabase.ScopedCoverageSchema &&
                active.ControlSchema == Aggregator.GenerationControlDocument.ScopedActiveSchema &&
                fixture.Handoff.CoveragePolicyIdentity ==
                    SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity,
            "Deferred large YAML did not retain policy-scoped valid_complete identity.");
        Require(database.AssetCount == 3 && database.ProvisionalFactCount == 0,
            "Deferred publication left the candidate incomplete or provisional.");
        Require(deferred is
            { Completeness: "unknown", FailureCode: SourceEpochWorkerFastHandoff.DeferredLargeYamlReason } &&
            (deferred.OutgoingCoverage is "opaque" or "meta_only") &&
            deferred.ResourceClass == "yaml_candidate" &&
            deferred.SourceLength >=
                IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes,
            "The deferred large YAML query state was not explicit and incomplete.");
        Require(observer.RouteOwners.Count == 3 &&
                observer.RouteOwners.Contains(IndexWorkerProductionRouteOwners.IdentityOnly) &&
                observer.RouteOwners.Contains(IndexWorkerProductionRouteOwners.OrdinaryYaml) &&
                observer.RouteOwners.Contains(IndexWorkerProductionRouteOwners.DeferredLargeYaml) &&
                !observer.RouteOwners.Contains(IndexWorkerProductionRouteOwners.LargeYamlV4),
            "Full Rebuild v1 routed large YAML through v4 instead of its deferred route.");

        var receipt = IndexWorkerProtocol.ReadSourceEpochWorkerReceipt(
            paths,
            fixture.WorkerPaths.ReceiptPath,
            fixture.Handoff,
            IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.HandoffPath)).Receipt;
        Require(receipt.Schema == SourceEpochWorkerReceipt.ScopedSchema &&
                receipt.CoveragePolicyIdentity == fixture.Handoff.CoveragePolicyIdentity &&
                receipt.CandidateStatus == "valid_complete",
            "Source Epoch receipt lost the scoped coverage binding.");
        var workerResult = new FastFullRebuildWorkerResult(
            FastFullRebuildWorkerResult.ScopedSchema,
            fixture.Handoff.CommandIdentity,
            fixture.Handoff.ProfileIdentity,
            fixture.Handoff.ResultIdentity,
            fixture.Handoff.JobId,
            fixture.Handoff.WorkerLaunchId,
            fixture.Handoff.Generation,
            SourceEpochOutcome.Converged,
            SourceEpochReason.None,
            Published: true,
            Recovered: false,
            ActiveGenerationBefore: "",
            ActiveGenerationAfter: active.Generation,
            CandidateStatus: "valid_complete",
            HandoffSha256: IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.HandoffPath),
            ReceiptSha256: IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.ReceiptPath),
            ProcessedRecords: 3,
            TotalRecords: 3,
            IdentityCount: 3,
            FactCount: database.EvidenceCount,
            DatabaseBytes: active.DatabaseBytes,
            ElapsedMilliseconds: 1,
            PeakWorkingSetBytes: 1,
            CoveragePolicyIdentity: fixture.Handoff.CoveragePolicyIdentity);
        IndexWorkerProtocol.WriteFastResult(
            paths, fixture.WorkerPaths.ResultPath, workerResult, fixture.Handoff);
        Require(IndexWorkerProtocol.ReadFastResult(
                paths, fixture.WorkerPaths.ResultPath, fixture.Handoff) == workerResult,
            "Scoped terminal result did not retain its handoff and policy identity.");
        RequireThrows<ProjectServiceContractException>(
            () => (workerResult with { CoveragePolicyIdentity = null }).Validate(fixture.Handoff));

        var identity = new ExternalQueryWireIdentity(
            fixture.Handoff.ProjectId,
            fixture.Handoff.ProjectIdentity,
            fixture.Handoff.ConfigurationSha256).Validate();
        using var query = ExternalGenerationQuerySession.Open(identity, active, CancellationToken.None);
        var search = query.Search("Generated.unity");
        var dependencies = query.Dependencies(GuidFor(2));
        var references = query.References(GuidFor(1));
        Require(query.Context.QuerySchemaVersion == 2 &&
                query.Context.CoveragePolicyIdentity ==
                    SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity &&
                !query.Context.AnalysisComplete &&
                search.Items.Count == 1 && search.Items[0].Guid == GuidFor(3) &&
                search.Items[0].Completeness == "unknown" &&
                search.Items[0].LastFailureCode ==
                    SourceEpochWorkerFastHandoff.DeferredLargeYamlReason &&
                dependencies.Items.Count == 1 && dependencies.Items[0].Guid == GuidFor(1) &&
                references.Items.Any(item => item.Guid == GuidFor(2)) &&
                query.IsGraphAnalysisComplete(ExternalQueryOperations.Dependencies, GuidFor(2), 1) &&
                !query.IsGraphAnalysisComplete(ExternalQueryOperations.Dependencies, GuidFor(3), 1) &&
                !query.IsGraphAnalysisComplete(ExternalQueryOperations.References, GuidFor(1), 1),
            "Scoped Search, Dependencies, or References lost query-level completeness.");
        var metrics = new ExternalQueryManagerMetrics(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        var freshness = ExternalQueryFreshness.Fresh();
        var searchWire = ExternalQueryDispatcher.Execute(
            query, freshness,
            Request(identity, ExternalQueryOperations.Search,
                new[] { new { query = "Generated.unity", limit = 10 } }),
            metrics, CancellationToken.None);
        var dependenciesWire = ExternalQueryDispatcher.Execute(
            query, freshness,
            Request(identity, ExternalQueryOperations.Dependencies,
                new[] { new { guid = GuidFor(3), max_depth = 1, limit = 10 } }),
            metrics, CancellationToken.None);
        var referencesWire = ExternalQueryDispatcher.Execute(
            query, freshness,
            Request(identity, ExternalQueryOperations.References,
                new[] { new { guid = GuidFor(1), max_depth = 1, limit = 10 } }),
            metrics, CancellationToken.None);
        Require(searchWire.GetProperty("query_schema_version").GetInt32() == 2 &&
                searchWire.GetProperty("coverage_policy").GetString() ==
                    SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity &&
                searchWire.GetProperty("results")[0].GetProperty("analysis_complete").GetBoolean() &&
                !dependenciesWire.GetProperty("results")[0]
                    .GetProperty("analysis_complete").GetBoolean() &&
                dependenciesWire.GetProperty("results")[0]
                    .GetProperty("incomplete_reasons")[0].GetString() ==
                    SourceEpochWorkerFastHandoff.DeferredLargeYamlReason &&
                !referencesWire.GetProperty("results")[0]
                    .GetProperty("analysis_complete").GetBoolean(),
            "Scoped query wire concealed deferred outgoing incompleteness.");

        var control = fixture.Publisher.ObserveActiveControl() ?? throw new InvalidOperationException(
            "Scoped active generation control is missing.");
        RequireThrows<Aggregator.PublicationContractException>(
            () => (control with { CoverageSchema = Aggregator.AggregatorDatabase.CoverageSchema })
                .Validate(Aggregator.GenerationControlDocument.ActiveSchema));
        RequireThrows<Aggregator.PublicationContractException>(
            () => (control with { CoverageSchema = "unknown_coverage" })
                .Validate(Aggregator.GenerationControlDocument.ActiveSchema));

        using var legacy = new FastRouteIntegrationContractTests.ProductionFixture(
            paths, "full-rebuild-v1-legacy-reader", new RouteObserver());
        legacy.AddIdentityOnly("Assets/Legacy.cs", GuidFor(4));
        Require(legacy.RunFullRebuild().Published, "Legacy coverage fixture did not publish.");
        var legacyActive = legacy.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "Legacy active generation is missing.");
        using var legacyQuery = ExternalGenerationQuerySession.Open(
            new ExternalQueryWireIdentity(
                legacy.Handoff.ProjectId,
                legacy.Handoff.ProjectIdentity,
                legacy.Handoff.ConfigurationSha256).Validate(),
            legacyActive,
            CancellationToken.None);
        Require(legacyActive.CoverageSchema == Aggregator.AggregatorDatabase.CoverageSchema &&
                legacyActive.ControlSchema == Aggregator.GenerationControlDocument.ActiveSchema &&
                legacyQuery.Context.QuerySchemaVersion == 1 &&
                legacyQuery.Context.AnalysisComplete,
            "Legacy coverage generation was reinterpreted by the scoped reader.");

        RequireThrows<ProjectServiceContractException>(
            () => (fixture.Handoff with { CoveragePolicyIdentity = "unknown_coverage" })
                .Validate(paths));
        using var failed = new FastRouteIntegrationContractTests.ProductionFixture(
            paths, "full-rebuild-v1-ordinary-failure", new RouteObserver(),
            deferLargeYaml: true);
        failed.SeedPriorGeneration();
        var prior = failed.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "Failure fixture has no prior active generation.");
        failed.AddOrdinaryYaml("Assets/Broken.asset", GuidFor(5), GuidFor(4));
        File.WriteAllBytes(Path.Combine(failed.SourceRoot, "Broken.asset"), new byte[] { 0xff });
        var failedRun = failed.RunFullRebuild();
        Require(!failedRun.Published &&
                failed.Publisher.ReadActive()?.Generation == prior.Generation &&
                failed.Publisher.ReadActive()?.CoverageSchema == prior.CoverageSchema,
            "An ordinary YAML failure published or replaced a scoped generation.");

        var missingMetaObserver = new RouteObserver();
        using var missingMeta = new FastRouteIntegrationContractTests.ProductionFixture(
            paths, "full-rebuild-v1-missing-meta", missingMetaObserver,
            deferLargeYaml: true);
        missingMeta.SeedPriorGeneration();
        var missingMetaPrior = missingMeta.Publisher.ReadActive()!.Generation;
        missingMeta.AddIdentityOnly("Assets/Present.cs", GuidFor(9));
        File.WriteAllText(
            Path.Combine(missingMeta.SourceRoot, "Missing.asset"),
            "generated source without required meta identity");
        var missingMetaRun = missingMeta.RunFullRebuild(missingMetaObserver);
        Require(missingMetaObserver.Phases.Contains(SourceEpochProductionPhases.ManifestReady) &&
                missingMetaObserver.Phases.Contains(SourceEpochProductionPhases.AggregatorStarted) &&
                missingMetaRun.Outcome == SourceEpochOutcome.Failed &&
                missingMetaRun.Reason == SourceEpochReason.RouteFailure &&
                !missingMetaRun.Published && missingMetaRun.ReceiptSha256 == null &&
                missingMeta.Publisher.ReadActive()?.Generation == missingMetaPrior &&
                missingMeta.LastCoordinator?.SessionFactory?.LastSession is
                    { CandidateState: SourceEpochWorkerCandidateState.Aborted,
                      IsDisposed: true, WatcherDisposed: true } &&
                missingMetaRun.Cleanup is
                    { SessionDisposeCompleted: true,
                      CandidateOwnershipVerified: true,
                      CandidateDeleteCompleted: true } &&
                !Directory.Exists(missingMeta.WorkerPaths.CandidateRoot),
            "Missing required meta identity escaped scoped admission or cleanup.");

        var injector = new PublicationFailureInjector();
        using var publicationFailure = new FastRouteIntegrationContractTests.ProductionFixture(
            paths, "full-rebuild-v1-publication-failure", new RouteObserver(),
            deferLargeYaml: true,
            publicationFailureInjector: injector);
        publicationFailure.SeedPriorGeneration();
        var publicationPrior = publicationFailure.Publisher.ReadActive()
            ?? throw new InvalidOperationException("Publication failure has no prior generation.");
        publicationFailure.AddIdentityOnly("Assets/Only.cs", GuidFor(6));
        injector.Enabled = true;
        var publicationRun = publicationFailure.RunFullRebuild();
        Require(!publicationRun.Published &&
                publicationFailure.Publisher.ReadActive()?.Generation == publicationPrior.Generation &&
                publicationFailure.Publisher.ReadActive()?.CoverageSchema ==
                    publicationPrior.CoverageSchema,
            "A scoped publication failure replaced the prior active generation.");

        using var cancellation = new CancellationTokenSource();
        var cancelObserver = new RouteObserver(observation =>
        {
            if (observation.Phase == SourceEpochProductionPhases.ManifestScan)
            {
                cancellation.Cancel();
            }
        });
        using var cancelled = new FastRouteIntegrationContractTests.ProductionFixture(
            paths, "full-rebuild-v1-cancelled", cancelObserver, deferLargeYaml: true);
        cancelled.SeedPriorGeneration();
        cancelled.AddIdentityOnly("Assets/Cancelled.cs", GuidFor(7));
        var cancelledPrior = cancelled.Publisher.ReadActive()!.Generation;
        var cancelledRun = cancelled.RunFullRebuild(
            cancelObserver, cancellationToken: cancellation.Token);
        Require(!cancelledRun.Published &&
                cancelledRun.Outcome == SourceEpochOutcome.Cancelled &&
                cancelled.Publisher.ReadActive()?.Generation == cancelledPrior &&
                !Directory.Exists(cancelled.WorkerPaths.CandidateRoot),
            "Scoped cancellation published or retained an owned candidate.");

        var driftObserver = new RouteObserver();
        using var drift = new FastRouteIntegrationContractTests.ProductionFixture(
            paths, "full-rebuild-v1-drift", driftObserver, deferLargeYaml: true);
        driftObserver.OnObservation = observation =>
        {
            if (observation.Phase == SourceEpochProductionPhases.RouteStarting)
            {
                drift.RewriteIdentityOnly("Assets/Drift.cs", 2);
            }
        };
        drift.SeedPriorGeneration();
        drift.AddIdentityOnly("Assets/Drift.cs", GuidFor(8));
        var driftPrior = drift.Publisher.ReadActive()!.Generation;
        var driftRun = drift.RunFullRebuild(driftObserver);
        Require(!driftRun.Published &&
                drift.Publisher.ReadActive()?.Generation == driftPrior &&
                !Directory.Exists(drift.WorkerPaths.CandidateRoot),
            "Scoped source drift published or retained an owned candidate.");
    }

    private static (string Completeness, string? FailureCode, string OutgoingCoverage,
        string ResourceClass, long SourceLength)
        ReadDeferredAsset(string databasePath)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly,
            Cache = SqliteCacheMode.Private,
            Pooling = false
        }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT completeness, last_failure_code, outgoing_coverage,
                   resource_class, source_length
            FROM assets WHERE source_path = 'Assets/Generated.unity';
            """;
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException("The deferred asset is missing from the query database.");
        }

        return (
            reader.GetString(0),
            reader.IsDBNull(1) ? null : reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetInt64(4));
    }

    private static string GuidFor(int value) =>
        value.ToString("x32", System.Globalization.CultureInfo.InvariantCulture);

    private static ExternalQueryWireRequest Request<T>(
        ExternalQueryWireIdentity identity,
        string operation,
        T requests) => new(
            ExternalQueryWireProtocol.RequestSchema,
            Guid.NewGuid().ToString("D"),
            identity,
            operation,
            RequireFresh: false,
            JsonSerializer.SerializeToElement(requests));

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void RequireThrows<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return;
        }

        throw new InvalidOperationException("Strict coverage identity accepted a mixed descriptor.");
    }

    private sealed class RouteObserver : ISourceEpochProductionObserver
    {
        public RouteObserver(Action<SourceEpochProductionObservation>? onObservation = null)
        {
            OnObservation = onObservation;
        }

        public Action<SourceEpochProductionObservation>? OnObservation { get; set; }

        public List<string> RouteOwners { get; } = new();
        public List<string> Phases { get; } = new();

        public void Observe(SourceEpochProductionObservation observation)
        {
            Phases.Add(observation.Phase);
            OnObservation?.Invoke(observation);
            if (observation.Phase == SourceEpochProductionPhases.RouteCompleted &&
                observation.RouteOwner != null)
            {
                RouteOwners.Add(observation.RouteOwner);
            }
        }
    }

    private sealed class PublicationFailureInjector : Aggregator.IPublicationFailureInjector
    {
        public bool Enabled { get; set; }

        public void Hit(Aggregator.PublicationFailurePoint point)
        {
            if (Enabled && point == Aggregator.PublicationFailurePoint.BeforeGenerationCommit)
            {
                throw new Aggregator.InjectedPublicationException(point);
            }
        }
    }
}
