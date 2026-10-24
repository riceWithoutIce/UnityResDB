using System.Text;
using System.Text.Json;
using Aggregator = Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;
#if RESDB_PROVIDER_VALIDATION_HARNESS
using EditorImportQueueV2 = RiceWithoutIce.UnityResDB.Editor.UnityResDBImportQueueV2;
using EditorImportQueueV2Configuration =
    RiceWithoutIce.UnityResDB.Editor.UnityResDBImportQueueV2Configuration;
using UnityResDBProjectBindingSettings =
    RiceWithoutIce.UnityResDB.Editor.UnityResDBProjectBindingSettings;
#endif

namespace Rice.UnityResDB.ProjectService;

internal static class FullRebuildMetaCoverageContractTests
{
#if RESDB_PROVIDER_VALIDATION_HARNESS
    internal static IReadOnlyList<ContractFixtureResult> RunOrdinaryConcurrencyFocused(ProjectServicePaths paths)
    {
        PrepareV2Configuration(paths);
        return new[]
        {
            RunOne("v2_unproven_meta_failure_preserves_active_generation", () => UnprovenMetaFailurePreservesActiveGeneration(paths)),
            RunOne("v2_production_incremental_replaces_affected_contributions", () => ProductionIncrementalTransitionsConverge(paths)),
            RunOne("v2_incremental_cancellation_cleanup_and_publication_are_atomic", () => IncrementalFailureBoundaries(paths))
        };
    }
#endif
    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        var results = new List<ContractFixtureResult>();
        PrepareV2Configuration(paths);
        results.Add(RunOne("v2_missing_meta_is_silent_before_source_read", () =>
            MissingMetaIsSilentBeforeSourceRead(paths)));
        results.Add(RunOne("v2_conflicts_publish_bounded_query_incompleteness", () =>
            ConflictsPublishBoundedQueryIncompleteness(paths)));
        results.Add(RunOne("v2_unproven_meta_failure_preserves_active_generation", () =>
            UnprovenMetaFailurePreservesActiveGeneration(paths)));
#if RESDB_PROVIDER_VALIDATION_HARNESS
        results.Add(RunOne("v2_production_incremental_replaces_affected_contributions", () =>
            ProductionIncrementalTransitionsConverge(paths)));
        results.Add(RunOne("v2_successor_recovery_and_unrelated_drift_fail_closed", () =>
            SuccessorRecoveryAndDrift(paths)));
        results.Add(RunOne("v2_pending_unavailable_and_caught_up_are_strict", () =>
            UpdateFreshnessAndControlStatus(paths)));
        results.Add(RunOne("v2_incremental_cancellation_cleanup_and_publication_are_atomic", () =>
            IncrementalFailureBoundaries(paths)));
#else
        results.Add(new ContractFixtureResult(
            "v2_production_incremental_validation_harness_required",
            false,
            0,
            "The production incremental fixtures require ResDBValidationHarness=true."));
#endif
        return results;
    }

    public static IReadOnlyList<ContractFixtureResult> RunIncrementalCompletionFocused(
        ProjectServicePaths paths)
    {
        var results = new List<ContractFixtureResult>();
#if RESDB_PROVIDER_VALIDATION_HARNESS
        results.Add(RunOne("v2_delete_only_waits_for_writer_owned_completion", () =>
            DelayedDeletionCompletes(paths, deleteFolder: false)));
        results.Add(RunOne("v2_folder_child_delete_waits_for_writer_owned_completion", () =>
            DelayedDeletionCompletes(paths, deleteFolder: true)));
        results.Add(RunOne("v2_completion_cancellation_and_writer_fault_preserve_state", () =>
            CompletionFailureBoundaries(paths)));
        results.Add(RunOne("v2_service_drain_failure_diagnostics_persist", () =>
            ServiceDrainFailureDiagnosticsPersist(paths)));
#else
        results.Add(new ContractFixtureResult(
            "v2_incremental_completion_validation_harness_required",
            false,
            0,
            "Incremental completion fixtures require ResDBValidationHarness=true."));
#endif
        return results;
    }

#if RESDB_PROVIDER_VALIDATION_HARNESS
    internal static void VerifyPreparationWriterIncrementalPolicy(ProjectServicePaths paths)
    {
        var baselineCalls = 0;
        Aggregator.CandidateWriteCostHarnessControl.AggregatorCreated.Value = (policy, baseline) =>
        {
            if (!baseline) return;
            Require(policy == Aggregator.AggregatorConsumerCollectionPolicy.ImmediateDrain,
                "Actual production incremental caller selected fresh consumer collection.");
            Interlocked.Increment(ref baselineCalls);
        };
        try
        {
            DelayedDeletionCompletes(paths, deleteFolder: false);
            Require(baselineCalls > 0, "Actual incremental caller was not exercised.");
            PreparationWriterContractTests.Observe("incremental_policy", new { baselineCalls, policy = "immediate_drain" });
        }
        finally { Aggregator.CandidateWriteCostHarnessControl.AggregatorCreated.Value = null; }
    }
#endif

    internal static void PrepareV2Configuration(ProjectServicePaths paths)
    {
        var store = new ExternalControlStore(paths);
        if (File.Exists(store.Paths.ConfigurationPath))
        {
            _ = store.ReadConfiguration();
            return;
        }
        var projectId = Guid.NewGuid().ToString("D");
        var settingsBytes =
            RiceWithoutIce.UnityResDB.Editor.UnityResDBProjectBindingSettings
                .CreateDefaultAdoptionBytes(projectId);
        File.WriteAllBytes(
            Path.Combine(paths.ProjectRoot, "ProjectSettings", "UnityResDBSettings.json"),
            settingsBytes);
        var settings =
            RiceWithoutIce.UnityResDB.Editor.UnityResDBProjectBindingSettings.Parse(
                paths.ProjectRoot,
                settingsBytes);
        var configuration = new ExternalProjectConfiguration(
            ExternalControlProtocol.ConfigurationSchema,
            settings.Excludes,
            ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow),
            settings.InstanceId,
            ExternalControlProtocol.LimitsProfile,
            ExternalControlProtocol.PackageVersion,
            settings.ProjectId,
            ExternalControlProtocol.RequiredProviders,
            settings.Roots,
            "2022.3.47f1",
            CaptureEnabled: true,
            InstanceRuleVersion: ExternalControlProtocol.InstanceRuleVersion,
            SettingsHash: settings.SettingsHash);
        Directory.CreateDirectory(Path.GetDirectoryName(store.Paths.ConfigurationPath)!);
        ExternalControlProtocol.WriteCanonical(store.Paths,
            store.Paths.ConfigurationPath, configuration, replace: false);
    }

    private static void MissingMetaIsSilentBeforeSourceRead(ProjectServicePaths paths)
    {
        var observer = new Observer();
        using var fixture = CreateV2(paths, "missing-meta", observer);
        fixture.AddMissingMeta("Assets/Missing.asset", Encoding.UTF8.GetBytes("%YAML 1.1\n"));
        fixture.AddMissingMeta("Assets/Missing.cs", Encoding.UTF8.GetBytes("class Missing {}\n"));
        fixture.AddMissingMeta("Assets/Missing.bin", new byte[] { 1, 2, 3, 4 });
        fixture.AddLargeMissingMeta("Assets/Missing.unity");
        fixture.AddIdentityOnly("Assets/DirectoryWithoutMeta/Child.cs", GuidFor(1));

        var result = fixture.RunFullRebuild(observer);
        var active = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            $"The v2 missing-meta candidate was not published: {result.Outcome}/{result.Reason}.");
        var database = Aggregator.AggregatorDatabase.Inspect(active.DatabasePath);
        var session = fixture.LastCoordinator?.SessionFactory?.LastSession ??
            throw new InvalidOperationException(
            "The production session was not created.");
        var receipt = IndexWorkerProtocol.ReadSourceEpochWorkerReceipt(
            paths,
            fixture.WorkerPaths.ReceiptPath,
            fixture.Handoff,
            IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.HandoffPath)).Receipt;
        Require(result.Published && database.AssetCount == 1 && database.AttemptCount == 0 &&
                database.EvidenceCount == 0 && database.EdgeCount == 0 &&
                database.ConflictedMetaSkippedCount == 0 &&
                session.ManifestSourceBytesRead == 0 && session.CurrentRouteCount == 1 &&
                receipt.Schema == SourceEpochWorkerReceipt.MetaCoverageSchema &&
                receipt.ConflictedMetaSkippedCount == 0 &&
                receipt.ConflictedMetaPaths is { Count: 0 } &&
                receipt.ConflictedMetaPathsTruncated == false,
            "Missing-meta inputs were read, counted, diagnosed, or allowed to prune a " +
            $"descendant: {result.Outcome}/{result.Reason}.");
    }

    private static void ConflictsPublishBoundedQueryIncompleteness(ProjectServicePaths paths)
    {
        var observer = new Observer();
        using var fixture = CreateV2(paths, "conflicts", observer);
        fixture.AddIdentityOnly("Assets/Present.cs", GuidFor(2));
        fixture.AddConflictedMeta("Assets/Conflict.asset", GuidFor(3), GuidFor(4),
            Encoding.UTF8.GetBytes("%YAML 1.1\n"));
        fixture.AddConflictedMeta("Assets/Other.prefab", GuidFor(5), GuidFor(6),
            Encoding.UTF8.GetBytes("%YAML 1.1\n"));
        fixture.AddLargeYaml("Assets/Deferred.unity", GuidFor(7), GuidFor(2));

        var result = fixture.RunFullRebuild(observer);
        var active = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            $"The v2 conflicted-meta candidate was not published: {result.Outcome}/{result.Reason}.");
        var database = Aggregator.AggregatorDatabase.Inspect(active.DatabasePath);
        Require(result.Published && active.CoverageSchema ==
                Aggregator.AggregatorDatabase.MetaCoverageSchema &&
                active.ControlSchema == Aggregator.GenerationControlDocument.MetaCoverageActiveSchema &&
                active.ConflictedMetaSkippedCount == 2 &&
                active.ConflictedMetaPaths!.SequenceEqual(new[]
                {
                    "Assets/Conflict.asset", "Assets/Other.prefab"
                }) && !active.ConflictedMetaPathsTruncated && database.AssetCount == 2 &&
                database.ConflictedMetaSkippedCount == 2,
            "Published v2 generation lost exact bounded conflict evidence: " +
            $"published={result.Published}, outcome={result.Outcome}, reason={result.Reason}, " +
            $"coverage={active.CoverageSchema}, " +
            $"control={active.ControlSchema}, active_conflicts=" +
            $"{active.ConflictedMetaSkippedCount}, active_paths=[" +
            string.Join(",", active.ConflictedMetaPaths ?? Array.Empty<string>()) +
            $"], active_truncated={active.ConflictedMetaPathsTruncated}, " +
            $"assets={database.AssetCount}, db_conflicts=" +
            $"{database.ConflictedMetaSkippedCount}.");

        var identity = new ExternalQueryWireIdentity(
            fixture.Handoff.ProjectId,
            fixture.Handoff.ProjectIdentity,
            fixture.Handoff.ConfigurationSha256).Validate();
        var observedControl = fixture.Publisher.ObserveActiveControl() ??
            throw new InvalidOperationException("The v2 active control is missing.");
        var reparsedControl = fixture.Publisher.ObserveActiveControl() ??
            throw new InvalidOperationException("The v2 active control reobservation is missing.");
        var scalarDifference = reparsedControl with
        {
            DatabaseBytes = checked(reparsedControl.DatabaseBytes + 1)
        };
        var pathDifference = reparsedControl with
        {
            ConflictedMetaPaths = new[]
            {
                "Assets/Conflict.asset", "Assets/Replacement.prefab"
            }
        };
        _ = scalarDifference.Validate(reparsedControl.Schema);
        _ = pathDifference.Validate(reparsedControl.Schema);
        Require(!ReferenceEquals(
                    observedControl.ConflictedMetaPaths,
                    reparsedControl.ConflictedMetaPaths) &&
                Aggregator.GenerationControlDocument.HasSameContent(
                    observedControl, reparsedControl) &&
                !Aggregator.GenerationControlDocument.HasSameContent(
                    observedControl, scalarDifference) &&
                !Aggregator.GenerationControlDocument.HasSameContent(
                    observedControl, pathDifference),
            "Generation-control comparison did not preserve scalar and ordered-path content identity.");

        var backend = new PublishedExternalGenerationQueryBackend(
            identity, paths.RunRoot, paths.PublicationRoot);
        _ = RequireThrows<InvalidDataException>(() =>
            {
                using var unexpected = backend.Open(pathDifference, CancellationToken.None);
            },
            "The published query backend accepted different v2 conflict-path content.");
        using var query = backend.Open(reparsedControl, CancellationToken.None);
        var metrics = new ExternalQueryManagerMetrics(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        var missing = ExternalQueryDispatcher.Execute(
            query,
            CaughtUpFreshness(),
            Request(identity, ExternalQueryOperations.Get,
                new[] { new { guid = GuidFor(3) } }),
            metrics,
            CancellationToken.None);
        var references = ExternalQueryDispatcher.Execute(
            query,
            CaughtUpFreshness(),
            Request(identity, ExternalQueryOperations.References,
                new[] { new { guid = GuidFor(2), max_depth = 1, limit = 10 } }),
            metrics,
            CancellationToken.None);
        Require(query.Context.QuerySchemaVersion == 3 && !query.Context.AnalysisComplete &&
                query.Context.IncompleteReasons.SequenceEqual(new[]
                {
                    SourceEpochWorkerFastHandoff.ConflictedMetaReason,
                    SourceEpochWorkerFastHandoff.DeferredLargeYamlReason
                }) &&
                !missing.GetProperty("results")[0].GetProperty("analysis_complete").GetBoolean() &&
                missing.GetProperty("results")[0].GetProperty("incomplete_reasons")[0]
                    .GetString() == SourceEpochWorkerFastHandoff.ConflictedMetaReason &&
                !references.GetProperty("results")[0].GetProperty("analysis_complete").GetBoolean() &&
                references.GetProperty("results")[0].GetProperty("incomplete_reasons")
                    .EnumerateArray().Select(value => value.GetString()).SequenceEqual(new[]
                    {
                        SourceEpochWorkerFastHandoff.ConflictedMetaReason,
                        SourceEpochWorkerFastHandoff.DeferredLargeYamlReason
                    }),
            "Query schema 3 concealed a negative lookup or reverse-reference omission.");

        var receipt = IndexWorkerProtocol.ReadSourceEpochWorkerReceipt(
            paths,
            fixture.WorkerPaths.ReceiptPath,
            fixture.Handoff,
            IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.HandoffPath)).Receipt;
        Require(receipt.Schema == SourceEpochWorkerReceipt.MetaCoverageSchema &&
                receipt.ConflictedMetaSkippedCount == 2 &&
                receipt.ConflictedMetaPaths != null &&
                receipt.ConflictedMetaPaths.SequenceEqual(new[]
                {
                    "Assets/Conflict.asset", "Assets/Other.prefab"
                }, StringComparer.Ordinal) &&
                receipt.ConflictedMetaPathsTruncated == false,
            "Source Epoch receipt lost v2 conflict evidence.");
    }

    private static void UnprovenMetaFailurePreservesActiveGeneration(ProjectServicePaths paths)
    {
        using var fixture = CreateV2(paths, "malformed", new Observer());
        fixture.SeedPriorGeneration();
        var prior = fixture.Publisher.ReadActive()!.Generation;
        fixture.AddMissingMeta("Assets/Malformed.asset", Encoding.UTF8.GetBytes("%YAML 1.1\n"));
        fixture.WriteRawMeta("Assets/Malformed.asset", "fileFormatVersion: 2\nguid: ambiguous\n");
        var result = fixture.RunFullRebuild();
        Require(!result.Published && result.Outcome == SourceEpochOutcome.Failed &&
                fixture.Publisher.ReadActive()?.Generation == prior &&
                !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            "An unproven malformed meta was reclassified or replaced the prior generation.");
    }

#if RESDB_PROVIDER_VALIDATION_HARNESS
    private static void ProductionIncrementalTransitionsConverge(ProjectServicePaths parent)
    {
        using var project = new GeneratedV2Project(parent, "transitions");
        using var fixture = project.CreateProductionFixture("baseline");
        var targetGuid = GuidFor(101);
        var deleteGuid = GuidFor(102);
        var repairGuid = GuidFor(103);
        var newConflictGuid = GuidFor(104);
        var replacedGuid = GuidFor(105);
        var replacementGuid = GuidFor(106);
        var movedGuid = GuidFor(107);
        var createdGuid = GuidFor(108);

        fixture.AddIdentityOnly("Assets/Target.cs", targetGuid);
        fixture.AddMissingMeta("Assets/Created.asset", OrdinaryYaml(targetGuid));
        fixture.AddOrdinaryYaml("Assets/Deleted.asset", deleteGuid, targetGuid);
        fixture.AddConflictedMeta(
            "Assets/Repaired.asset", repairGuid, GuidFor(203), OrdinaryYaml(targetGuid));
        fixture.AddOrdinaryYaml("Assets/NewConflict.asset", newConflictGuid, targetGuid);
        fixture.AddOrdinaryYaml("Assets/Replaced.asset", replacedGuid, targetGuid);
        fixture.AddOrdinaryYaml("Assets/BeforeMove.asset", movedGuid, targetGuid);

        var baselineResult = fixture.RunFullRebuild();
        var baseline = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            $"The production v2 baseline was not published: " +
            $"{baselineResult.Outcome}/{baselineResult.Reason}.");
        var baselineDatabase = Aggregator.AggregatorDatabase.Inspect(baseline.DatabasePath);
        Require(baselineResult.Published && baselineDatabase.AssetCount == 5 &&
                baselineDatabase.EdgeCount == 4 &&
                baselineDatabase.ConflictedMetaSkippedCount == 1 &&
                baselineDatabase.ConflictedMetaPaths.SequenceEqual(
                    new[] { "Assets/Repaired.asset" }, StringComparer.Ordinal),
            "The production baseline did not preserve its frozen pre-update coverage.");

        fixture.WriteValidMeta("Assets/Created.asset", createdGuid);
        fixture.DeleteMeta("Assets/Deleted.asset");
        fixture.WriteValidMeta("Assets/Repaired.asset", repairGuid);
        fixture.WriteRawMeta(
            "Assets/NewConflict.asset", ConflictMeta(newConflictGuid, GuidFor(204)));
        fixture.WriteValidMeta("Assets/Replaced.asset", replacementGuid);
        project.MoveAsset("Assets/BeforeMove.asset", "Assets/AfterMove.asset");
        var sequence = project.Writer.Append(
            new[]
            {
                "Assets/Created.asset.meta",
                "Assets/Deleted.asset.meta",
                "Assets/NewConflict.asset.meta",
                "Assets/Repaired.asset.meta",
                "Assets/Replaced.asset.meta"
            },
            Array.Empty<string>(),
            new[] { "Assets/AfterMove.asset" },
            new[] { "Assets/BeforeMove.asset" });
        var pending = project.Queue.ReadPending();
        var pendingState = project.Queue.ObserveUpdateState();
        Require(sequence == 1 && pending.Count == 1 &&
                pendingState.Value == ImportQueueUpdateStateV2.Pending &&
                pendingState.ObservedWatermark == 1 && pendingState.AppliedWatermark == 0,
            "The production Editor callback did not become one pending Service observation.");

        var drained = project.Queue.DrainAfterPublicationAsync(
            fixture.Publisher,
            project.CreateProductionSink(fixture.Publisher),
            CancellationToken.None).GetAwaiter().GetResult();
        var successor = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The production incremental successor is missing.");
        var database = Aggregator.AggregatorDatabase.Inspect(successor.DatabasePath);
        var assets = database.Assets.ToDictionary(value => value.SourcePath, StringComparer.Ordinal);
        var expectedPaths = new[]
        {
            "Assets/AfterMove.asset",
            "Assets/Created.asset",
            "Assets/Repaired.asset",
            "Assets/Replaced.asset",
            "Assets/Target.cs"
        };
        var expectedEdgeSources = new[]
        {
            createdGuid, movedGuid, repairGuid, replacementGuid
        }.OrderBy(value => value, StringComparer.Ordinal).ToArray();
        var actualEdgeSources = database.Edges.Select(value => value.SourceGuid)
            .OrderBy(value => value, StringComparer.Ordinal).ToArray();
        var actualEvidenceSources = database.Evidence.Select(value => value.SourceGuid)
            .OrderBy(value => value, StringComparer.Ordinal).ToArray();
        var acknowledgement = ReadJson(project.AcknowledgementPath(sequence));
        var caughtUp = project.Queue.ObserveUpdateState();

        Require(drained == 1 && successor.Generation != baseline.Generation &&
                successor.CoverageSchema == Aggregator.AggregatorDatabase.MetaCoverageSchema &&
                database.AssetCount == 5 && database.EvidenceCount == 4 &&
                database.EdgeCount == 4 && database.ProvisionalFactCount == 0 &&
                database.ConflictedMetaSkippedCount == 1 &&
                !database.ConflictedMetaPathsTruncated &&
                database.ConflictedMetaPaths.SequenceEqual(
                    new[] { "Assets/NewConflict.asset" }, StringComparer.Ordinal) &&
                successor.ConflictedMetaSkippedCount == 1 &&
                successor.ConflictedMetaPathsTruncated == false &&
                successor.ConflictedMetaPaths!.SequenceEqual(
                    new[] { "Assets/NewConflict.asset" }, StringComparer.Ordinal) &&
                assets.Keys.OrderBy(value => value, StringComparer.Ordinal)
                    .SequenceEqual(expectedPaths, StringComparer.Ordinal) &&
                assets["Assets/Created.asset"].Guid == createdGuid &&
                assets["Assets/Repaired.asset"].Guid == repairGuid &&
                assets["Assets/Replaced.asset"].Guid == replacementGuid &&
                assets["Assets/AfterMove.asset"].Guid == movedGuid &&
                !database.Assets.Any(value => value.Guid is var guid &&
                    (guid == deleteGuid || guid == newConflictGuid || guid == replacedGuid)) &&
                actualEdgeSources.SequenceEqual(expectedEdgeSources, StringComparer.Ordinal) &&
                actualEvidenceSources.SequenceEqual(expectedEdgeSources, StringComparer.Ordinal) &&
                database.Edges.All(value => value.TargetGuid == targetGuid) &&
                acknowledgement.GetProperty("schema").GetString() ==
                    FullRebuildImportQueueV2.SuccessorOutcomeSchema &&
                acknowledgement.GetProperty("sequence").GetInt64() == sequence &&
                acknowledgement.GetProperty("parent_generation").GetString() ==
                    baseline.Generation &&
                acknowledgement.GetProperty("successor_generation").GetString() ==
                    successor.Generation &&
                caughtUp.Value == ImportQueueUpdateStateV2.CaughtUp &&
                caughtUp.ObservedWatermark == sequence &&
                caughtUp.AppliedWatermark == sequence &&
                project.Queue.ReadPending().Count == 0,
            "The production successor retained a stale identity, Fact, edge, path, " +
            "diagnostic, or queue acknowledgement.");

        var preservedBaseline = Aggregator.AggregatorDatabase.Inspect(baseline.DatabasePath);
        Require(preservedBaseline.AssetCount == 5 && preservedBaseline.EdgeCount == 4 &&
                preservedBaseline.Assets.Any(value =>
                    value.SourcePath == "Assets/BeforeMove.asset" && value.Guid == movedGuid) &&
                preservedBaseline.Assets.Any(value =>
                    value.SourcePath == "Assets/Replaced.asset" && value.Guid == replacedGuid) &&
                preservedBaseline.ConflictedMetaPaths.SequenceEqual(
                    new[] { "Assets/Repaired.asset" }, StringComparer.Ordinal),
            "Successor publication mutated the immutable baseline generation.");
    }

    private static void SuccessorRecoveryAndDrift(ProjectServicePaths parent)
    {
        using var project = new GeneratedV2Project(parent, "successors");
        using var fixture = project.CreateProductionFixture("baseline");
        fixture.AddIdentityOnly("Assets/Baseline.cs", GuidFor(301));
        var baselineResult = fixture.RunFullRebuild();
        var baseline = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            $"The serial-successor baseline was not published: " +
            $"{baselineResult.Outcome}/{baselineResult.Reason}.");
        var sink = project.CreateProductionSink(fixture.Publisher);

        fixture.AddOrdinaryYaml("Assets/First.asset", GuidFor(302), GuidFor(301));
        _ = project.Writer.Append(
            new[] { "Assets/First.asset" }, Array.Empty<string>(),
            Array.Empty<string>(), Array.Empty<string>());
        Require(project.Queue.DrainAfterPublicationAsync(
                    fixture.Publisher, sink, CancellationToken.None).GetAwaiter().GetResult() == 1,
            "The first legitimate successor did not drain.");
        var first = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The first legitimate successor is missing.");

        fixture.AddOrdinaryYaml("Assets/Second.asset", GuidFor(303), GuidFor(301));
        _ = project.Writer.Append(
            new[] { "Assets/Second.asset" }, Array.Empty<string>(),
            Array.Empty<string>(), Array.Empty<string>());
        Require(project.Queue.DrainAfterPublicationAsync(
                    fixture.Publisher, sink, CancellationToken.None).GetAwaiter().GetResult() == 1,
            "The second legitimate successor did not drain.");
        var second = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The second legitimate successor is missing.");
        var serialState = project.Queue.ObserveUpdateState();
        Require(baseline.Generation != first.Generation && first.Generation != second.Generation &&
                Aggregator.AggregatorDatabase.Inspect(second.DatabasePath).AssetCount == 3 &&
                serialState.Value == ImportQueueUpdateStateV2.CaughtUp &&
                serialState.ObservedWatermark == 2 && serialState.AppliedWatermark == 2,
            "Two serial successors did not advance generation and watermark state in order.");

        fixture.AddOrdinaryYaml("Assets/Recovered.asset", GuidFor(304), GuidFor(301));
        var recoverySequence = project.Writer.Append(
            new[] { "Assets/Recovered.asset" }, Array.Empty<string>(),
            Array.Empty<string>(), Array.Empty<string>());
        var recoveryPending = project.Queue.ReadPending().Single();
        _ = sink.AcceptAsync(
            recoveryPending.Observation,
            recoveryPending.Sha256,
            second.Generation,
            CancellationToken.None).GetAwaiter().GetResult();
        var publishedBeforeAcknowledgement = fixture.Publisher.ReadActive() ??
            throw new InvalidOperationException("The recovery successor was not published.");
        Require(project.Queue.ReadPending().Single().Observation.Sequence == recoverySequence &&
                !File.Exists(project.AcknowledgementPath(recoverySequence)),
            "Successor publication acknowledged the observation before durable queue acceptance.");
        var recoveredDrain = project.Queue.DrainAfterPublicationAsync(
            fixture.Publisher, sink, CancellationToken.None).GetAwaiter().GetResult();
        var recovered = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The published-before-acknowledgement successor disappeared.");
        Require(recoveredDrain == 1 &&
                recovered.Generation == publishedBeforeAcknowledgement.Generation &&
                project.Queue.ReadPending().Count == 0 &&
                File.Exists(project.AcknowledgementPath(recoverySequence)) &&
                Aggregator.AggregatorDatabase.Inspect(recovered.DatabasePath).AssetCount == 4,
            "Restart recovery republished, lost, or failed to acknowledge the durable successor.");

        fixture.AddOrdinaryYaml("Assets/Drift.asset", GuidFor(305), GuidFor(301));
        var driftSequence = project.Writer.Append(
            new[] { "Assets/Drift.asset" }, Array.Empty<string>(),
            Array.Empty<string>(), Array.Empty<string>());
        var driftPending = project.Queue.ReadPending().Single();
        _ = sink.AcceptAsync(
            driftPending.Observation,
            driftPending.Sha256,
            recovered.Generation,
            CancellationToken.None).GetAwaiter().GetResult();
        var intendedSuccessor = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The drift fixture did not publish its intended successor.");
        using (var unrelated = project.CreateProductionFixture("unrelated-full"))
        {
            var unrelatedResult = unrelated.RunFullRebuild();
            Require(unrelatedResult.Published,
                $"The unrelated v2 generation was not published: " +
                $"{unrelatedResult.Outcome}/{unrelatedResult.Reason}.");
        }
        var unrelatedActive = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The unrelated active generation is missing.");
        Require(unrelatedActive.Generation != intendedSuccessor.Generation,
            "The unrelated publication did not change active generation identity.");
        var drift = RequireThrows<ProjectServiceContractException>(() =>
            project.Queue.DrainAfterPublicationAsync(
                fixture.Publisher, sink, CancellationToken.None).GetAwaiter().GetResult(),
            "An unrelated active generation was accepted as a serial successor.");
        Require((drift.Code is "incremental_intent_mismatch" or
                    "full_rebuild_import_queue_invalid") &&
                fixture.Publisher.ReadActive()?.Generation == unrelatedActive.Generation &&
                project.Queue.ReadPending().Single().Observation.Sequence == driftSequence &&
                !File.Exists(project.AcknowledgementPath(driftSequence)),
            "Unrelated generation drift changed active state or acknowledged pending work.");
    }

    private static void UpdateFreshnessAndControlStatus(ProjectServicePaths parent)
    {
        using var project = new GeneratedV2Project(parent, "freshness");
        using var fixture = project.CreateProductionFixture("baseline");
        fixture.AddIdentityOnly("Assets/Baseline.cs", GuidFor(401));
        fixture.AddConflictedMeta(
            "Assets/Conflict.asset", GuidFor(402), GuidFor(403), OrdinaryYaml(GuidFor(401)));
        var baselineResult = fixture.RunFullRebuild();
        var baseline = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            $"The freshness baseline was not published: " +
            $"{baselineResult.Outcome}/{baselineResult.Reason}.");
        var identity = new ExternalQueryWireIdentity(
            project.Configuration.ProjectId,
            project.Configuration.InstanceId,
            project.Configuration.ConfigurationHash).Validate();
        var statusSource = new ProductionExternalServiceStatusV2Source(
            fixture.Publisher, project.Queue);
        var caughtUpZero = statusSource.Observe() ?? throw new InvalidOperationException(
            "The v2 caught-up service snapshot is missing.");
        var freshness = new FixedExternalQueryFreshnessSource(
            ExternalQueryFreshness.ForV2(caughtUpZero.UnityUpdateState));
        using var manager = new ExternalProjectQueryManager(
            identity, project.Paths.RunRoot, project.Paths.PublicationRoot, freshness);
        var initialStatus = manager.ExecuteAsync(
            Request(identity, ExternalQueryOperations.Status, Array.Empty<object>(),
                requireFresh: true)).GetAwaiter().GetResult();
        RequireV3UpdateStatus(initialStatus, ImportQueueUpdateStateV2.CaughtUp, 0, 0);
        var initialMetrics = manager.CaptureMetrics();
        Require(initialStatus.GetProperty("generation").GetString() == baseline.Generation &&
                initialMetrics.FullValidationCount == 1 &&
                initialMetrics.SessionOpenCount == 1,
            "The real Query Manager/backend did not open the published v2 baseline once.");

        fixture.AddOrdinaryYaml("Assets/Pending.asset", GuidFor(404), GuidFor(401));
        var sequence = project.Writer.Append(
            new[] { "Assets/Pending.asset" }, Array.Empty<string>(),
            Array.Empty<string>(), Array.Empty<string>());
        var pending = statusSource.Observe() ?? throw new InvalidOperationException(
            "The v2 pending service snapshot is missing.");
        freshness.Set(ExternalQueryFreshness.ForV2(pending.UnityUpdateState));
        var pendingStatus = manager.ExecuteAsync(
            Request(identity, ExternalQueryOperations.Status, Array.Empty<object>()))
            .GetAwaiter().GetResult();
        RequireV3UpdateStatus(pendingStatus, ImportQueueUpdateStateV2.Pending, sequence, 0);
        RequireFreshnessRejected(manager, identity, "pending");

        statusSource.MarkUnavailable();
        var unavailable = statusSource.Observe() ?? throw new InvalidOperationException(
            "The v2 unavailable service snapshot is missing.");
        freshness.Set(ExternalQueryFreshness.ForV2(unavailable.UnityUpdateState));
        var unavailableStatus = manager.ExecuteAsync(
            Request(identity, ExternalQueryOperations.Status, Array.Empty<object>()))
            .GetAwaiter().GetResult();
        RequireV3UpdateStatus(
            unavailableStatus, ImportQueueUpdateStateV2.Unavailable, sequence, 0);
        RequireFreshnessRejected(manager, identity, "unavailable");
        var reuseMetrics = manager.CaptureMetrics();
        Require(reuseMetrics.FullValidationCount == 1 &&
                reuseMetrics.SessionOpenCount == 1 &&
                reuseMetrics.ActiveConnections == 1,
            "Equal independently parsed v2 controls reopened or dropped the cached query session.");

        var drained = project.Queue.DrainAfterPublicationAsync(
            fixture.Publisher,
            project.CreateProductionSink(fixture.Publisher),
            CancellationToken.None).GetAwaiter().GetResult();
        var caughtUpSource = new ProductionExternalServiceStatusV2Source(
            fixture.Publisher, project.Queue);
        var caughtUp = caughtUpSource.Observe() ?? throw new InvalidOperationException(
            "The post-drain v2 service snapshot is missing.");
        freshness.Set(ExternalQueryFreshness.ForV2(caughtUp.UnityUpdateState));
        var caughtUpStatus = manager.ExecuteAsync(
            Request(identity, ExternalQueryOperations.Status, Array.Empty<object>(),
                requireFresh: true)).GetAwaiter().GetResult();
        RequireV3UpdateStatus(
            caughtUpStatus, ImportQueueUpdateStateV2.CaughtUp, sequence, sequence);
        var active = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The caught-up successor is missing.");
        var successorMetrics = manager.CaptureMetrics();
        Require(caughtUpStatus.GetProperty("generation").GetString() == active.Generation &&
                baseline.Generation != active.Generation &&
                successorMetrics.FullValidationCount == 2 &&
                successorMetrics.SessionOpenCount == 2 &&
                successorMetrics.ActiveConnections == 1,
            "A real successor control did not replace the cached baseline query session.");

        var store = new ExternalControlStore(project.Paths);
        var adapter = new ExternalProjectServiceAdapter(
            store,
            active.Generation,
            statusV2Source: caughtUpSource);
        Require(adapter.ProcessOnce(), "Project Control could not publish v2 status.");
        var control = store.ReadStatusV2(project.Configuration) ??
            throw new InvalidOperationException("Project Control v2 status readback is missing.");
        Require(drained == 1 && baseline.Generation != active.Generation &&
                control.StatusSchema == ExternalControlProtocol.StatusSchemaV2 &&
                control.ActiveGeneration == active.Generation &&
                control.CoveragePolicy == Aggregator.AggregatorDatabase.MetaCoverageSchema &&
                control.FirstFullComplete && control.ConflictedMetaSkippedCount == 1 &&
                control.ConflictedMetaPaths.SequenceEqual(
                    new[] { "Assets/Conflict.asset" }, StringComparer.Ordinal) &&
                !control.ConflictedMetaPathsTruncated &&
                control.UnityUpdateState == ImportQueueUpdateStateV2.CaughtUp &&
                control.UnityObservedWatermark == sequence &&
                control.UnityAppliedWatermark == sequence,
            "Project Control lost completed-with-conflicts or caught-up v2 evidence.");
    }

    private static void IncrementalFailureBoundaries(ProjectServicePaths parent)
    {
        IncrementalCancellationPreservesBaseline(parent);
        IncrementalPublicationFailurePreservesBaseline(parent);
        IncrementalRouteAndCleanupFailurePreservePrimary(parent);
    }

    private static void IncrementalCancellationPreservesBaseline(ProjectServicePaths parent)
    {
        using var project = new GeneratedV2Project(parent, "incremental-cancel");
        using var fixture = project.CreateProductionFixture("baseline");
        fixture.AddIdentityOnly("Assets/Baseline.cs", GuidFor(501));
        Require(fixture.RunFullRebuild().Published, "The cancellation baseline did not publish.");
        var baseline = fixture.Publisher.ReadActive()!;
        fixture.AddOrdinaryYaml("Assets/Cancelled.asset", GuidFor(502), GuidFor(501));
        _ = project.Writer.Append(
            new[] { "Assets/Cancelled.asset" }, Array.Empty<string>(),
            Array.Empty<string>(), Array.Empty<string>());
        var pending = project.Queue.ReadPending().Single();
        using var cancellation = new CancellationTokenSource();
        var storage = new InjectedCandidateStorage(afterPrepare: cancellation.Cancel);
        var workerPaths = IncrementalWorkerPaths(project.Paths, pending.Sha256);
        _ = RequireThrows<OperationCanceledException>(() =>
            project.Queue.DrainAfterPublicationAsync(
                fixture.Publisher,
                project.CreateProductionSink(fixture.Publisher, storage),
                cancellation.Token).GetAwaiter().GetResult(),
            "Incremental cancellation did not leave the queued observation pending.");
        Require(fixture.Publisher.ReadActive()?.Generation == baseline.Generation &&
                project.Queue.ReadPending().Count == 1 &&
                !Directory.Exists(workerPaths.CandidateRoot),
            "Incremental cancellation published, acknowledged, or leaked its candidate.");
    }

    private static void IncrementalPublicationFailurePreservesBaseline(ProjectServicePaths parent)
    {
        using var project = new GeneratedV2Project(parent, "incremental-publication");
        var injector = new FailureInjector();
        using var fixture = project.CreateProductionFixture(
            "baseline", publicationFailureInjector: injector);
        fixture.AddIdentityOnly("Assets/Baseline.cs", GuidFor(511));
        Require(fixture.RunFullRebuild().Published,
            "The publication-failure baseline did not publish.");
        var baseline = fixture.Publisher.ReadActive()!;
        fixture.AddOrdinaryYaml("Assets/Publish.asset", GuidFor(512), GuidFor(511));
        _ = project.Writer.Append(
            new[] { "Assets/Publish.asset" }, Array.Empty<string>(),
            Array.Empty<string>(), Array.Empty<string>());
        var pending = project.Queue.ReadPending().Single();
        var workerPaths = IncrementalWorkerPaths(project.Paths, pending.Sha256);
        injector.Enabled = true;
        _ = RequireThrows<Aggregator.InjectedPublicationException>(() =>
            project.Queue.DrainAfterPublicationAsync(
                fixture.Publisher,
                project.CreateProductionSink(fixture.Publisher),
                CancellationToken.None).GetAwaiter().GetResult(),
            "An injected incremental publication failure was not preserved.");
        Require(fixture.Publisher.ReadActive()?.Generation == baseline.Generation &&
                project.Queue.ReadPending().Count == 1 &&
                !Directory.Exists(workerPaths.CandidateRoot),
            "Incremental publication failure changed active state, acknowledged, or leaked.");
    }

    private static void IncrementalRouteAndCleanupFailurePreservePrimary(
        ProjectServicePaths parent)
    {
        using var project = new GeneratedV2Project(parent, "incremental-cleanup");
        using var fixture = project.CreateProductionFixture("baseline");
        fixture.AddIdentityOnly("Assets/Baseline.cs", GuidFor(521));
        Require(fixture.RunFullRebuild().Published, "The cleanup baseline did not publish.");
        var baseline = fixture.Publisher.ReadActive()!;
        fixture.WriteRawMeta(
            "Assets/Baseline.cs", "fileFormatVersion: 2\nguid: ambiguous\n");
        _ = project.Writer.Append(
            new[] { "Assets/Baseline.cs.meta" }, Array.Empty<string>(),
            Array.Empty<string>(), Array.Empty<string>());
        var pending = project.Queue.ReadPending().Single();
        var workerPaths = IncrementalWorkerPaths(project.Paths, pending.Sha256);
        var storage = new InjectedCandidateStorage(failDelete: true);
        Exception primary;
        try
        {
            primary = RequireThrows<Exception>(() =>
                project.Queue.DrainAfterPublicationAsync(
                    fixture.Publisher,
                    project.CreateProductionSink(fixture.Publisher, storage),
                    CancellationToken.None).GetAwaiter().GetResult(),
                "The initiating incremental route failure was lost.");
            Require(primary is ProjectServiceContractException contract &&
                    contract.Code != "incremental_candidate_cleanup_failed" &&
                    primary.Data[ProductionImportQueueIncrementalSinkV2.CleanupFailureDataKey]
                        is ProjectServiceContractException
                        { Code: "incremental_candidate_cleanup_failed" } &&
                    fixture.Publisher.ReadActive()?.Generation == baseline.Generation &&
                    project.Queue.ReadPending().Count == 1 &&
                    Directory.Exists(workerPaths.CandidateRoot),
                "Cleanup failure replaced the initiating route error or changed durable state.");
        }
        finally
        {
            storage.FailDelete = false;
            storage.DeleteIfOwned(project.Paths, workerPaths);
        }
        Require(!Directory.Exists(workerPaths.CandidateRoot),
            "The failure fixture did not release its positively owned candidate.");
    }

    private static void DelayedDeletionCompletes(
        ProjectServicePaths parent,
        bool deleteFolder)
    {
        var suffix = deleteFolder ? "folder-delete-held" : "file-delete-held";
        using var project = new GeneratedV2Project(parent, suffix);
        using var fixture = project.CreateProductionFixture("baseline");
        var targetGuid = GuidFor(deleteFolder ? 601 : 611);
        var deletedGuid = GuidFor(deleteFolder ? 602 : 612);
        var retainedGuid = GuidFor(deleteFolder ? 603 : 613);
        var deletedPath = deleteFolder
            ? "Assets/Folder/Child.asset"
            : "Assets/Deleted.asset";
        fixture.AddIdentityOnly("Assets/Target.cs", targetGuid);
        fixture.AddOrdinaryYaml(deletedPath, deletedGuid, targetGuid);
        fixture.AddOrdinaryYaml("Assets/Retained.asset", retainedGuid, targetGuid);
        Require(fixture.RunFullRebuild().Published,
            "The delayed deletion baseline did not publish.");
        var baseline = fixture.Publisher.ReadActive()!;

        project.DeleteAsset(deletedPath);
        if (deleteFolder)
        {
            project.DeleteEmptyFolder("Assets/Folder");
        }
        var deleted = deleteFolder
            ? new[] { "Assets/Folder", deletedPath }
            : new[] { deletedPath };
        var sequence = project.Writer.Append(
            Array.Empty<string>(), deleted, Array.Empty<string>(), Array.Empty<string>());
        var writerGate = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var completionPublished = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var drain = project.Queue.DrainAfterPublicationAsync(
            fixture.Publisher,
            project.CreateProductionSink(
                fixture.Publisher,
                writerStartGate: writerGate.Task,
                candidateCompletionPublished: () => completionPublished.TrySetResult()),
            CancellationToken.None);
        Require(completionPublished.Task.Wait(TimeSpan.FromSeconds(5)) &&
                !drain.IsCompleted &&
                fixture.Publisher.ReadActive()?.Generation == baseline.Generation &&
                !File.Exists(project.AcknowledgementPath(sequence)),
            "The producer did not reach its terminal while the writer was held, or it " +
            "published/acknowledged before ordered completion.");

        writerGate.SetResult();
        Require(drain.Wait(TimeSpan.FromSeconds(10)) && drain.GetAwaiter().GetResult() == 1,
            "The delayed deletion did not release through writer-owned completion.");
        var successor = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The delayed deletion successor is missing.");
        var database = Aggregator.AggregatorDatabase.Inspect(successor.DatabasePath);
        Require(successor.Generation != baseline.Generation &&
                database.AssetCount == 2 && database.EvidenceCount == 1 &&
                database.EdgeCount == 1 &&
                database.Assets.Any(value => value.Guid == targetGuid) &&
                database.Assets.Any(value => value.Guid == retainedGuid) &&
                !database.Assets.Any(value => value.Guid == deletedGuid) &&
                !database.Evidence.Any(value => value.SourceGuid == deletedGuid) &&
                !database.Edges.Any(value => value.SourceGuid == deletedGuid) &&
                File.Exists(project.AcknowledgementPath(sequence)) &&
                project.Queue.ReadPending().Count == 0,
            "The delayed deletion retained removed contributions, lost unaffected state, " +
            "or failed publication-bound acknowledgement.");
    }

    private static void CompletionFailureBoundaries(ProjectServicePaths parent)
    {
        CompletionCancellationPreservesState(parent);
        CompletionWriterFaultPreservesState(parent);
    }

    private static void CompletionCancellationPreservesState(ProjectServicePaths parent)
    {
        using var project = new GeneratedV2Project(parent, "completion-cancel");
        using var fixture = project.CreateProductionFixture("baseline");
        var deletedPath = "Assets/Cancelled.cs";
        fixture.AddIdentityOnly(deletedPath, GuidFor(621));
        var baselineResult = fixture.RunFullRebuild();
        Require(baselineResult.Published,
            $"The completion-cancellation baseline did not publish: " +
            $"{baselineResult.Outcome}/{baselineResult.Reason}.");
        var baseline = fixture.Publisher.ReadActive()!;
        project.DeleteAsset(deletedPath);
        var sequence = project.Writer.Append(
            Array.Empty<string>(), new[] { deletedPath },
            Array.Empty<string>(), Array.Empty<string>());
        var pending = project.Queue.ReadPending().Single();
        var workerPaths = IncrementalWorkerPaths(project.Paths, pending.Sha256);
        using var cancellation = new CancellationTokenSource();
        var writerGate = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var completionPublished = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var drain = project.Queue.DrainAfterPublicationAsync(
            fixture.Publisher,
            project.CreateProductionSink(
                fixture.Publisher,
                writerStartGate: writerGate.Task,
                candidateCompletionPublished: () => completionPublished.TrySetResult()),
            cancellation.Token);
        Require(completionPublished.Task.Wait(TimeSpan.FromSeconds(5)),
            "Cancellation fixture did not reach ordered completion.");
        cancellation.Cancel();
        _ = RequireThrows<OperationCanceledException>(
            () => drain.GetAwaiter().GetResult(),
            "Cancellation did not release the held writer completion.");
        Require(fixture.Publisher.ReadActive()?.Generation == baseline.Generation &&
                project.Queue.ReadPending().Count == 1 &&
                !File.Exists(project.AcknowledgementPath(sequence)) &&
                !Directory.Exists(workerPaths.CandidateRoot),
            "Completion cancellation published, acknowledged, or leaked its candidate.");
    }

    private static void CompletionWriterFaultPreservesState(ProjectServicePaths parent)
    {
        using var project = new GeneratedV2Project(parent, "completion-writer-fault");
        using var fixture = project.CreateProductionFixture("baseline");
        var deletedPath = "Assets/Faulted.cs";
        fixture.AddIdentityOnly(deletedPath, GuidFor(631));
        var baselineResult = fixture.RunFullRebuild();
        Require(baselineResult.Published,
            $"The writer-fault baseline did not publish: " +
            $"{baselineResult.Outcome}/{baselineResult.Reason}.");
        var baseline = fixture.Publisher.ReadActive()!;
        project.DeleteAsset(deletedPath);
        var sequence = project.Writer.Append(
            Array.Empty<string>(), new[] { deletedPath },
            Array.Empty<string>(), Array.Empty<string>());
        var pending = project.Queue.ReadPending().Single();
        var workerPaths = IncrementalWorkerPaths(project.Paths, pending.Sha256);
        var failure = new ProjectServiceContractException(
            "incremental_writer_fault_fixture",
            "Injected writer start failure.");
        var observed = RequireThrows<ProjectServiceContractException>(() =>
            project.Queue.DrainAfterPublicationAsync(
                fixture.Publisher,
                project.CreateProductionSink(
                    fixture.Publisher,
                    writerStartGate: Task.FromException(failure)),
                CancellationToken.None).GetAwaiter().GetResult(),
            "Writer failure did not release ordered completion.");
        Require(observed.Code == "incremental_writer_fault_fixture" &&
                fixture.Publisher.ReadActive()?.Generation == baseline.Generation &&
                project.Queue.ReadPending().Count == 1 &&
                !File.Exists(project.AcknowledgementPath(sequence)) &&
                !Directory.Exists(workerPaths.CandidateRoot),
            "Writer failure was replaced, published, acknowledged, or leaked its candidate.");
    }

    private static void ServiceDrainFailureDiagnosticsPersist(ProjectServicePaths parent)
    {
        using var project = new GeneratedV2Project(parent, "service-diagnostics", production: true);
        using var fixture = project.CreateProductionFixture("baseline");
        fixture.AddIdentityOnly("Assets/Baseline.cs", GuidFor(641));
        var baselineResult = fixture.RunFullRebuild();
        Require(baselineResult.Published,
            $"The service diagnostics baseline did not publish: " +
            $"{baselineResult.Outcome}/{baselineResult.Reason}.");
        var baseline = fixture.Publisher.ReadActive()!;
        fixture.AddIdentityOnly("Assets/Pending.cs", GuidFor(642));
        var sequence = project.Writer.Append(
            new[] { "Assets/Pending.cs" }, Array.Empty<string>(),
            Array.Empty<string>(), Array.Empty<string>());
        var sink = new DiagnosticFailureSink();
        using var cancellation = new CancellationTokenSource();
        var host = ProductionProjectServiceHost.RunAsync(
            project.ProjectRoot,
            cancellation.Token,
            sink);
        var store = new ExternalControlStore(project.Paths);
        ExternalServiceStatusV2? first = null;
        try
        {
            Require(SpinWait.SpinUntil(() =>
            {
                try
                {
                    var current = store.ReadStatusV2(project.Configuration);
                    if (current?.LastError.Contains(
                            "incremental_drain_failed", StringComparison.Ordinal) == true)
                    {
                        first = current;
                        return true;
                    }
                }
                catch (IOException)
                {
                }
                return false;
            }, TimeSpan.FromSeconds(10)),
                "The actual Service drain path did not publish bounded diagnostics.");
            var captured = first ?? throw new InvalidOperationException(
                "The Service failure status was not captured.");
            ExternalServiceStatusV2? later = null;
            Require(SpinWait.SpinUntil(() =>
            {
                try
                {
                    var current = store.ReadStatusV2(project.Configuration);
                    if (current != null && current.UpdatedUtc != captured.UpdatedUtc)
                    {
                        later = current;
                        return true;
                    }
                }
                catch (IOException)
                {
                }
                return false;
            }, TimeSpan.FromSeconds(5)),
                "No later normal status update followed the drain failure.");
            var retained = later ?? throw new InvalidOperationException(
                "The later Service status was not captured.");
            Require(captured.UnityUpdateState == ImportQueueUpdateStateV2.Unavailable &&
                    retained.UnityUpdateState == ImportQueueUpdateStateV2.Unavailable &&
                    captured.LastError == retained.LastError &&
                    captured.LastError.Contains(
                        "cause_code=incremental_diagnostic_fixture", StringComparison.Ordinal) &&
                    captured.LastError.Contains(
                        "cause_message=Injected initiating drain failure.", StringComparison.Ordinal) &&
                    captured.LastError.Contains(
                        "observation_sequence=" + sequence, StringComparison.Ordinal) &&
                    captured.LastError.Contains(
                        "job_id=" + sink.JobId, StringComparison.Ordinal) &&
                    captured.LastError.Contains(
                        "cleanup=incremental_candidate_cleanup_failed", StringComparison.Ordinal) &&
                    captured.LastError.Contains(
                        "cleanup_message=Injected cleanup failure.", StringComparison.Ordinal) &&
                    sink.CallCount == 1 &&
                    fixture.Publisher.ReadActive()?.Generation == baseline.Generation &&
                    project.Queue.ReadPending().Count == 1 &&
                    !File.Exists(project.AcknowledgementPath(sequence)),
                "Service diagnostics lost cause/context/cleanup, retried, reported fresh, " +
                "published, or acknowledged the failed observation.");
        }
        finally
        {
            cancellation.Cancel();
            Require(host.Wait(TimeSpan.FromSeconds(5)) && host.GetAwaiter().GetResult() == 0,
                "The generated Service diagnostics host did not stop after cancellation.");
        }
    }
#endif

    private static FastRouteIntegrationContractTests.ProductionFixture CreateV2(
        ProjectServicePaths paths,
        string name,
        ISourceEpochProductionObserver observer) => new(
            paths,
            "meta-v2-" + name,
            observer,
            deferLargeYaml: true,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);

#if RESDB_PROVIDER_VALIDATION_HARNESS
    private static byte[] OrdinaryYaml(string targetGuid) => Encoding.UTF8.GetBytes(
        "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
        "--- !u!114 &1\nMonoBehaviour:\n" +
        "  m_Target: {fileID: 2100000, guid: " + targetGuid + ", type: 2}\n");

    private static string ConflictMeta(string leftGuid, string rightGuid) =>
        "fileFormatVersion: 2\n<<<<<<< ours\nguid: " + leftGuid +
        "\n=======\nguid: " + rightGuid + "\n>>>>>>> theirs\n";

    private static JsonElement ReadJson(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(path));
        return document.RootElement.Clone();
    }

    private static SourceEpochWorkerPaths IncrementalWorkerPaths(
        ProjectServicePaths paths,
        string observationSha256) => new(paths, "job-" + observationSha256[..24]);

    private static void RequireV3UpdateStatus(
        JsonElement status,
        string expectedState,
        long expectedObserved,
        long expectedApplied)
    {
        Require(status.GetProperty("query_schema_version").GetInt32() == 3 &&
                status.GetProperty("coverage_policy").GetString() ==
                    Aggregator.AggregatorDatabase.MetaCoverageSchema &&
                status.GetProperty("unity_update_state").GetString() == expectedState &&
                status.GetProperty("unity_observed_watermark").GetInt64() == expectedObserved &&
                status.GetProperty("unity_applied_watermark").GetInt64() == expectedApplied,
            "Query schema 3 lost strict Unity update state or watermark evidence.");
    }

    private static void RequireFreshnessRejected(
        ExternalProjectQueryManager manager,
        ExternalQueryWireIdentity identity,
        string state)
    {
        var exception = RequireThrows<ExternalQueryException>(() =>
            manager.ExecuteAsync(Request(
                    identity,
                    ExternalQueryOperations.Status,
                    Array.Empty<object>(),
                    requireFresh: true))
                .GetAwaiter().GetResult(),
            $"A {state} v2 update state satisfied require_fresh.");
        Require(exception.Code == ExternalQueryErrorCodes.FreshnessRequired,
            $"The {state} require_fresh rejection used the wrong public error code.");
    }

    private sealed class GeneratedV2Project : IDisposable
    {
        private readonly ProjectServicePaths parent;

        public GeneratedV2Project(
            ProjectServicePaths parent,
            string name,
            bool production = false)
        {
            this.parent = parent ?? throw new ArgumentNullException(nameof(parent));
            ProjectRoot = Path.Combine(
                parent.CreateCaseRoot("meta-v2-generated-" + name),
                "Project");
            parent.AssertOwned(ProjectRoot);
            foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
                Directory.CreateDirectory(Path.Combine(ProjectRoot, directory));
            AssetsRoot = Path.Combine(ProjectRoot, "Assets");
            Paths = production
                ? ProjectServicePaths.Production(ProjectRoot)
                : new ProjectServicePaths(ProjectRoot, "meta-v2-" + name);
            var projectId = Guid.NewGuid().ToString("D");
            var settingsBytes = UnityResDBProjectBindingSettings.CreateDefaultAdoptionBytes(
                projectId);
            File.WriteAllBytes(
                Path.Combine(ProjectRoot, "ProjectSettings", "UnityResDBSettings.json"),
                settingsBytes);
            var settings = UnityResDBProjectBindingSettings.Parse(ProjectRoot, settingsBytes);
            Configuration = new ExternalProjectConfiguration(
                ExternalControlProtocol.ConfigurationSchema,
                Array.Empty<string>(),
                ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow),
                settings.InstanceId,
                ExternalControlProtocol.LimitsProfile,
                ExternalControlProtocol.PackageVersion,
                projectId,
                ExternalControlProtocol.RequiredProviders,
                new[] { "Assets" },
                "2022.3.47f1",
                CaptureEnabled: true,
                InstanceRuleVersion: ExternalControlProtocol.InstanceRuleVersion,
                SettingsHash: settings.SettingsHash);
            var store = new ExternalControlStore(Paths);
            Directory.CreateDirectory(Path.GetDirectoryName(store.Paths.ConfigurationPath)!);
            ExternalControlProtocol.WriteCanonical(
                store.Paths,
                store.Paths.ConfigurationPath,
                Configuration,
                replace: false);
            Queue = new FullRebuildImportQueueV2(Paths, Configuration);
        }

        public string ProjectRoot { get; }

        public string AssetsRoot { get; }

        public ProjectServicePaths Paths { get; }

        public ExternalProjectConfiguration Configuration { get; }

        public FullRebuildImportQueueV2 Queue { get; }

        public EditorImportQueueV2 Writer => new(new EditorImportQueueV2Configuration(
            ProjectRoot,
            Paths.GeneratedRoot,
            Configuration.ProjectId,
            Configuration.InstanceId,
            Configuration.ConfigurationHash,
            Configuration.Roots,
            Configuration.Excludes));

        public FastRouteIntegrationContractTests.ProductionFixture CreateProductionFixture(
            string name,
            Aggregator.IPublicationFailureInjector? publicationFailureInjector = null) => new(
                Paths,
                "generated-" + name,
                NullSourceEpochProductionObserver.Instance,
                deferLargeYaml: true,
                publicationFailureInjector: publicationFailureInjector,
                coveragePolicyIdentity:
                    SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity,
                productionSourceRoot: AssetsRoot);

        public ProductionImportQueueIncrementalSinkV2 CreateProductionSink(
            Aggregator.ImmutableGenerationPublisher publisher,
            ISourceEpochWorkerCandidateStorage? storage = null,
            Task? writerStartGate = null,
            Action? candidateCompletionPublished = null) => new(
                Paths,
                Configuration,
                publisher,
                storage,
                writerStartGate,
                candidateCompletionPublished);

        public string AcknowledgementPath(long sequence) => Path.Combine(
            Paths.GeneratedRoot,
            "control",
            "import-queue-v2",
            "acknowledgements",
            sequence.ToString("D20") + ".json");

        public void MoveAsset(string fromLogicalPath, string toLogicalPath)
        {
            var from = AssetPath(fromLogicalPath);
            var to = AssetPath(toLogicalPath);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Move(from, to);
            File.Move(from + ".meta", to + ".meta");
        }

        public void DeleteAsset(string logicalPath)
        {
            var path = AssetPath(logicalPath);
            File.Delete(path);
            File.Delete(path + ".meta");
        }

        public void DeleteEmptyFolder(string logicalPath)
        {
            var path = AssetPath(logicalPath);
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: false);
            }
            File.Delete(path + ".meta");
        }

        public void Dispose()
        {
            parent.AssertOwned(ProjectRoot);
            if (Directory.Exists(ProjectRoot))
                Directory.Delete(ProjectRoot, recursive: true);
        }

        private string AssetPath(string logicalPath)
        {
            const string prefix = "Assets/";
            var canonical = ManifestInvariant.NormalizeResourcePath(logicalPath);
            if (canonical != logicalPath ||
                !logicalPath.StartsWith(prefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Generated asset path escaped Assets.");
            var path = Path.GetFullPath(Path.Combine(
                AssetsRoot,
                logicalPath[prefix.Length..].Replace('/', Path.DirectorySeparatorChar)));
            if (!path.StartsWith(
                    AssetsRoot + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Generated asset path escaped its project.");
            return path;
        }
    }

    private sealed class InjectedCandidateStorage : ISourceEpochWorkerCandidateStorage
    {
        private readonly SourceEpochWorkerCandidateStorage inner = new();
        private readonly Action? afterPrepare;

        public InjectedCandidateStorage(Action? afterPrepare = null, bool failDelete = false)
        {
            this.afterPrepare = afterPrepare;
            FailDelete = failDelete;
        }

        public bool FailDelete { get; set; }

        public void Prepare(ProjectServicePaths paths, SourceEpochWorkerPaths workerPaths)
        {
            inner.Prepare(paths, workerPaths);
            afterPrepare?.Invoke();
        }

        public void VerifyOwnership(
            ProjectServicePaths paths,
            SourceEpochWorkerPaths workerPaths) => inner.VerifyOwnership(paths, workerPaths);

        public void DeleteOwned(ProjectServicePaths paths, SourceEpochWorkerPaths workerPaths)
        {
            if (FailDelete)
                throw new IOException("Injected incremental candidate cleanup failure.");
            inner.DeleteOwned(paths, workerPaths);
        }

        public void DeleteIfOwned(ProjectServicePaths paths, SourceEpochWorkerPaths workerPaths)
        {
            if (!Directory.Exists(workerPaths.CandidateRoot))
                return;
            inner.VerifyOwnership(paths, workerPaths);
            inner.DeleteOwned(paths, workerPaths);
        }
    }

    private sealed class DiagnosticFailureSink : IImportQueueIncrementalSinkV2
    {
        private int callCount;

        public string JobId { get; } = "job-" + new string('d', 24);

        public int CallCount => Volatile.Read(ref callCount);

        public ValueTask<ImportQueueOutcomeEvidenceV2> AcceptAsync(
            ImportObservationV2 observation,
            string observationSha256,
            string baselineGeneration,
            CancellationToken cancellationToken)
        {
            _ = observation;
            _ = observationSha256;
            _ = baselineGeneration;
            cancellationToken.ThrowIfCancellationRequested();
            Interlocked.Increment(ref callCount);
            var failure = new ProjectServiceContractException(
                "incremental_diagnostic_fixture",
                "Injected initiating drain failure.");
            failure.Data[ProductionImportQueueIncrementalSinkV2.FailureJobIdDataKey] = JobId;
            failure.Data[ProductionImportQueueIncrementalSinkV2.CleanupFailureDataKey] =
                new ProjectServiceContractException(
                    "incremental_candidate_cleanup_failed",
                    "Injected cleanup failure.");
            return ValueTask.FromException<ImportQueueOutcomeEvidenceV2>(failure);
        }
    }
#endif

    private static ExternalQueryWireRequest Request<T>(
        ExternalQueryWireIdentity identity,
        string operation,
        T requests,
        bool requireFresh = false) => new(
            ExternalQueryWireProtocol.RequestSchema,
            Guid.NewGuid().ToString("D"),
            identity,
            operation,
            RequireFresh: requireFresh,
            JsonSerializer.SerializeToElement(requests));

    private static ExternalQueryFreshness CaughtUpFreshness() =>
        ExternalQueryFreshness.ForV2(new ImportQueueUpdateStateV2(
            ImportQueueUpdateStateV2.CaughtUp,
            0,
            0));

    private static ContractFixtureResult RunOne(string name, Action action)
    {
        var started = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            action();
            started.Stop();
            return new ContractFixtureResult(name, true,
                started.ElapsedTicks * 1_000_000L / System.Diagnostics.Stopwatch.Frequency, null);
        }
        catch (Exception exception)
        {
            started.Stop();
            return new ContractFixtureResult(name, false,
                started.ElapsedTicks * 1_000_000L / System.Diagnostics.Stopwatch.Frequency,
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static string GuidFor(int value) =>
        value.ToString("x32", System.Globalization.CultureInfo.InvariantCulture);

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static T RequireThrows<T>(Action action, string message)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T exception)
        {
            return exception;
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                message + " Actual exception: " + exception.GetType().FullName + ".",
                exception);
        }
        throw new InvalidOperationException(message);
    }

    private sealed class Observer : ISourceEpochProductionObserver
    {
        public Action<SourceEpochProductionObservation>? OnObservation { get; set; }

        public void Observe(SourceEpochProductionObservation observation) =>
            OnObservation?.Invoke(observation);
    }

    private sealed class FailureInjector : Aggregator.IPublicationFailureInjector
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
