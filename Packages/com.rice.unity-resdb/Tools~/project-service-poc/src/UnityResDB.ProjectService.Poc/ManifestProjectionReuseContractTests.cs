#if RESDB_PROVIDER_VALIDATION_HARNESS

using System.Text;
using System.Text.Json;
using Rice.UnityResDB.QueryTransport;
using Aggregator = Rice.UnityResDB.FactAggregator;
using StableReader = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal static class ManifestProjectionReuseContractTests
{
    public const int ExpectedFixtureCount = 10;

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths parent)
    {
        return new[]
        {
            RunOne("manifest_emits_bounded_meta_projection_once", () =>
                ManifestEmitsBoundedMetaProjectionOnce(parent)),
            RunOne("projected_identity_route_does_not_read_or_parse_meta", () =>
                ProjectedIdentityRouteDoesNotReadOrParseMeta(parent)),
            RunOne("projection_limits_fail_closed_without_fallback", () =>
                ProjectionLimitsFailClosedWithoutFallback()),
            RunOne("projection_utf8_byte_limit_is_bounded", ProjectionUtf8ByteLimitIsBounded),
            RunOne("projection_meta_identity_drift_fails_closed", () => ProjectionMetaIdentityDriftFailsClosed(parent)),
            RunOne("scanner_overflow_skips_before_source_read", () => ScannerOverflowSkipsBeforeSourceRead(parent)),
            RunOne("incremental_exclusion_state_is_exact_beyond_samples", () => IncrementalExclusionStateIsExactBeyondSamples(parent).GetAwaiter().GetResult()),
            RunOne("production_routes_and_publication_wire_preserve_projection", () => ProductionRoutesAndPublicationWire(parent)),
            RunOne("dependency_overflow_intermediate_is_incomplete", () => DependencyOverflowIntermediateIsIncomplete(parent)),
            RunOne("query_exclusion_summary_is_bounded_and_generation_bound", () => QueryExclusionSummaryIsBounded(parent).GetAwaiter().GetResult())
        };
    }

    private static void ManifestEmitsBoundedMetaProjectionOnce(ProjectServicePaths parent)
    {
        var root = CreateProject(parent, "manifest");
        WriteAsset(root, "Assets/Projected.asset", "a", "b");
        var sourceRoot = CreateSourceRoot(root);
        var reads = new List<ProductionManifestReadObservation>();
        var record = ProductionManifestScanner.Enumerate(
                new[] { sourceRoot },
                new ProductionExcludeMatcher(Array.Empty<string>()),
                CancellationToken.None,
                readObserver: reads.Add,
                excludeMissingAndConflictedMeta: true)
            .Single(value => value.State == ManifestRecordState.Indexed);

        Require(record.MetaProjection != null && record.MetaProjection.Guid == record.Guid &&
                record.MetaProjection.ExternalObjects.Count == 1 &&
                record.MetaProjection.Sha256.Length == 64 &&
                reads.Count(value => value.ContentKind == "meta") == 1,
            "Manifest did not emit one bounded .meta projection from its single parse.");
    }

    private static void ProjectedIdentityRouteDoesNotReadOrParseMeta(ProjectServicePaths parent)
    {
        var root = CreateProject(parent, "route");
        var guid = new string('c', 32);
        var target = new string('d', 32);
        WriteAsset(root, "Assets/Projected.cs", guid, target);
        var physical = Path.Combine(root, "Assets", "Projected.cs");
        var metaBytes = File.ReadAllBytes(physical + ".meta");
        var parsed = new StableReader.MetaYamlAdapter().Parse(metaBytes);
        Require(parsed.Success && parsed.Identity != null,
            "The synthetic projection fixture failed its source parse.");
        var identity = parsed.Identity!;
        using var metaLease = new StableReader.StableFileReader().OpenStrongIdentityLease(physical + ".meta", CancellationToken.None);
        var projection = new ManifestMetaProjection(
            identity.Guid,
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(metaBytes)).ToLowerInvariant(),
            metaBytes.LongLength,
            identity.ExternalObjects.Select(value =>
                new ManifestExternalObjectProjection(
                    value.TargetGuid,
                    value.TargetFileId,
                    value.SerializedType,
                    value.FirstType,
                    value.FirstAssembly,
                    value.FirstName,
                    value.SourceLine,
                    value.SourceColumn)).ToArray(), StableReader.StrongIdentityEvidence.ComputeDigest(metaLease.Signature)).Validate();

        var reader = new StableReader.IdentityOnlyAssetReader(
            new StableReader.StableFileReader(),
            new StableReader.MetaYamlAdapter());
        var outcome = reader.ProcessAsync(
            new StableReader.IdentityOnlyReadScenario(
                "Assets/Projected.cs",
                physical,
                "code_target",
                ObserveWorkingSet: false,
                AcceptedMetaIdentity: identity,
                AcceptedMetaSha256: projection.Sha256,
                AcceptedMetaStrongIdentitySha256: projection.StrongIdentitySha256),
            CancellationToken.None).GetAwaiter().GetResult();
        Require(outcome.Success && outcome.Node != null &&
                outcome.Telemetry.MetaReadCalls == 0 &&
                outcome.Node.ExternalObjectEdges.Count == 1 &&
                outcome.Node.Guid == guid,
            "The projected identity route reopened or reparsed .meta content.");
    }

    private static void ProjectionLimitsFailClosedWithoutFallback()
    {
        var overflow = Enumerable.Range(0, ManifestMetaProjection.MaximumExternalObjects + 1)
            .Select(index => new ManifestExternalObjectProjection(
                new string('e', 31) + (index % 10).ToString(),
                null,
                null,
                null,
                null,
                null,
                1,
                1))
            .ToArray();
        var failure = ObserveFailure(() => new ManifestMetaProjection(
            new string('f', 32),
            new string('1', 64),
            1,
            overflow).Validate());
        Require(failure is ProjectServiceContractException exception &&
                exception.Code == "meta_projection_overflow",
            "Projection limits did not fail closed without an unbounded fallback.");
    }

    private static void ProjectionUtf8ByteLimitIsBounded()
    {
        var text = new string('中', ManifestMetaProjection.MaximumProjectionBytes / 3 + 1);
        var edge = new ManifestExternalObjectProjection(new string('b', 32), null, null,
            null, null, text, 1, 1);
        var failure = ObserveFailure(() => new ManifestMetaProjection(new string('a', 32),
            new string('c', 64), 1, new[] { edge }).Validate());
        Require(failure is ProjectServiceContractException { Code: "meta_projection_overflow" },
            "The projection byte bound counted characters instead of UTF-8 bytes.");
    }

    private static string OverflowMeta(string guid) =>
        "fileFormatVersion: 2\nguid: " + guid + "\nNativeFormatImporter:\n  externalObjects:\n" +
        string.Concat(Enumerable.Range(0, ManifestMetaProjection.MaximumExternalObjects + 1)
            .Select(index => "  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: Entry" +
                index + "\n    second: {fileID: 2100000, guid: " + new string('b', 32) + ", type: 2}\n"));

    private static void ScannerOverflowSkipsBeforeSourceRead(ProjectServicePaths parent)
    {
        var root = CreateProject(parent, "overflow");
        WriteAsset(root, "Assets/Overflow.asset", "a", "b");
        File.WriteAllText(Path.Combine(root, "Assets", "Overflow.asset.meta"),
            OverflowMeta(new string('a', 32)), new UTF8Encoding(false));
        WriteAsset(root, "Assets/Unknown.custom", "c", "d");
        var exclusions = new List<(string Reason, string Path)>();
        var reads = new List<ProductionManifestReadObservation>();
        var records = ProductionManifestScanner.Enumerate(new[] { CreateSourceRoot(root) },
            new ProductionExcludeMatcher(Array.Empty<string>()), CancellationToken.None,
            readObserver: reads.Add, excludeMissingAndConflictedMeta: true,
            policyExclusionObserver: (reason, path) => exclusions.Add((reason, path))).ToArray();
        Require(records.Length == 1 && records[0].ResourceClass == "opaque" &&
            records[0].MetaProjection != null &&
            exclusions.SequenceEqual(new[] { ("meta_projection_overflow", "Assets/Overflow.asset") }) &&
            reads.Count(value => value.ContentKind == "meta") == 2 &&
            reads.All(value => value.ContentKind != "source"),
            "Projection overflow retried, read source, or excluded the opaque route.");
        var legacy = ProductionManifestScanner.Enumerate(new[] { CreateSourceRoot(root) },
            new ProductionExcludeMatcher(new[] { "Assets/Overflow.asset" }),
            CancellationToken.None).Single();
        Require(legacy.MetaProjection == null, "The legacy Manifest wire gained a projection.");
    }

    private static void ProjectionMetaIdentityDriftFailsClosed(ProjectServicePaths parent)
    {
        var root = CreateProject(parent, "identity-drift");
        WriteAsset(root, "Assets/Drift.cs", "a", "b");
        var record = ProductionManifestScanner.Enumerate(new[] { CreateSourceRoot(root) },
            new ProductionExcludeMatcher(Array.Empty<string>()), CancellationToken.None,
            excludeMissingAndConflictedMeta: true).Single();
        var physical = Path.Combine(root, "Assets", "Drift.cs");
        var accepted = record.MetaProjection!;
        var bytes = File.ReadAllBytes(physical + ".meta");
        var identity = new StableReader.MetaYamlAdapter().Parse(bytes).Identity!;
        var time = File.GetLastWriteTimeUtc(physical + ".meta");
        File.Move(physical + ".meta", physical + ".meta.previous");
        File.WriteAllBytes(physical + ".meta", bytes);
        File.SetLastWriteTimeUtc(physical + ".meta", time);
        var outcome = new StableReader.IdentityOnlyAssetReader(new StableReader.StableFileReader(),
            new StableReader.MetaYamlAdapter()).ProcessAsync(new StableReader.IdentityOnlyReadScenario(
                "Assets/Drift.cs", physical, "code_target", ObserveWorkingSet: false,
                AcceptedMetaIdentity: identity, AcceptedMetaSha256: accepted.Sha256,
                AcceptedMetaStrongIdentitySha256: accepted.StrongIdentitySha256),
                CancellationToken.None).GetAwaiter().GetResult();
        Require(!outcome.Success && outcome.Outcome == "meta_projection_invalid" &&
            outcome.Telemetry.MetaReadCalls == 0 && outcome.Node == null,
            "A same-length/timestamp replacement reused stale meta content evidence.");
    }

    private static async Task IncrementalExclusionStateIsExactBeyondSamples(ProjectServicePaths parent)
    {
        var root = parent.CreateCaseRoot("projection-exact-state");
        Directory.CreateDirectory(root);
        var limits = new Aggregator.AggregatorLimits(8, 4,
            new Aggregator.FactBatchLimits(16, 65536),
            new Aggregator.TargetCatalogBatchLimits(16, 65536));
        var baselinePath = Path.Combine(root, "baseline.sqlite");
        Aggregator.AggregatorRunResult baseline;
        await using (var writer = new Aggregator.SingleWriterFactAggregator(baselinePath, limits,
            coverageSchema: Aggregator.AggregatorDatabase.MetaCoverageSchema))
        {
            for (var index = 0; index < 40; index++)
            {
                writer.PublishAsync(new Aggregator.MetaPolicyExclusionChanged(
                    $"Assets/Conflict{index:D2}.asset", Aggregator.AggregatorDatabase.ConflictedMetaReason)).AsTask().GetAwaiter().GetResult();
                writer.PublishAsync(new Aggregator.MetaPolicyExclusionChanged(
                    $"Assets/Overflow{index:D2}.asset", "meta_projection_overflow")).AsTask().GetAwaiter().GetResult();
            }
            Complete(writer);
            baseline = writer.CompleteAsync().GetAwaiter().GetResult();
        }
        Require(baseline.Database.ConflictedMetaSkippedCount == 40 &&
            baseline.Database.MetaProjectionOverflowSkippedCount == 40 &&
            baseline.Database.ConflictedMetaPaths.Count == 32 &&
            baseline.Database.MetaProjectionOverflowPaths.Count == 32 &&
            baseline.Database.ConflictedMetaPathsTruncated &&
            baseline.Database.MetaProjectionOverflowPathsTruncated,
            "Bounded samples lost exact exclusion membership.");
        await using var successor = new Aggregator.SingleWriterFactAggregator(Path.Combine(root, "successor.sqlite"),
            limits, new Aggregator.BaselineGenerationInput(baselinePath,
                baseline.Database.LogicalContentSha256, preserveUnchangedContributions: true),
            coverageSchema: Aggregator.AggregatorDatabase.MetaCoverageSchema);
        successor.PublishAsync(new Aggregator.MetaPolicyExclusionChanged("Assets/Conflict39.asset", null)).AsTask().GetAwaiter().GetResult();
        successor.PublishAsync(new Aggregator.MetaPolicyExclusionChanged("Assets/Overflow39.asset",
            Aggregator.AggregatorDatabase.ConflictedMetaReason)).AsTask().GetAwaiter().GetResult();
        successor.PublishAsync(new Aggregator.MetaPolicyExclusionChanged("Assets/NeverExcluded.asset", null)).AsTask().GetAwaiter().GetResult();
        successor.PublishAsync(new Aggregator.MetaPolicyExclusionChanged("Assets/Overflow39.asset",
            Aggregator.AggregatorDatabase.ConflictedMetaReason)).AsTask().GetAwaiter().GetResult();
        Complete(successor);
        var result = successor.CompleteAsync().GetAwaiter().GetResult();
        Require(result.Database.ConflictedMetaSkippedCount == 40 &&
            result.Database.MetaProjectionOverflowSkippedCount == 39 &&
            result.Database.ConflictedMetaPaths.SequenceEqual(baseline.Database.ConflictedMetaPaths) &&
            result.Database.MetaProjectionOverflowPaths.SequenceEqual(baseline.Database.MetaProjectionOverflowPaths) &&
            result.Database.LogicalContentSha256 != baseline.Database.LogicalContentSha256,
            "An affected path outside the bounded samples was not replaced exactly.");
        Require(Aggregator.AggregatorDatabase.Inspect(baselinePath).LogicalContentSha256 ==
            baseline.Database.LogicalContentSha256, "The predecessor exclusion state changed.");
    }

    private static void Complete(Aggregator.SingleWriterFactAggregator writer) =>
        writer.PublishAsync(new Aggregator.CandidateCatalogCompleted(0, 0, 0, 0)
        {
            MetaCoverage = new Aggregator.MetaCoverageEvidence(0, Array.Empty<string>(), false)
            {
                UseStoredExclusionState = true
            }
        }).AsTask().GetAwaiter().GetResult();

    private static void ProductionRoutesAndPublicationWire(ProjectServicePaths parent)
    {
        FullRebuildMetaCoverageContractTests.PrepareV2Configuration(parent);
        using var projected = new FastRouteIntegrationContractTests.ProductionFixture(
            parent, "projection-wire", NullSourceEpochProductionObserver.Instance,
            deferLargeYaml: true, coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        var sourceGuid = new string('a', 32);
        var targetGuid = new string('b', 32);
        projected.AddIdentityOnly("Assets/Target.custom", targetGuid);
        projected.AddOrdinaryYaml("Assets/Ordinary.asset", sourceGuid, targetGuid);
        WriteAssetMeta(projected.SourceRoot, "Ordinary.asset", sourceGuid, targetGuid);
        projected.AddIdentityOnly("Assets/Overflow.custom", new string('c', 32));
        projected.WriteRawMeta("Assets/Overflow.custom", OverflowMeta(new string('c', 32)));
        var run = projected.Run();
        var published = run.Publication ?? throw new InvalidOperationException(
            $"The projected candidate did not publish: {run.Outcome}/{run.Reason}");
        var database = Aggregator.AggregatorDatabase.Inspect(published.DatabasePath);
        var session = projected.Factory.LastSession!;
        Require(run.Published && database.AssetCount == 2 &&
            database.EvidenceCount == 2 && database.EdgeCount == 2 &&
            session.Metrics.StableReaderMetaReadBytes == 0 &&
            session.Metrics.MetaReadCount == 0 &&
            published.MetaProjectionOverflowSkippedCount == 1 &&
            published.MetaProjectionOverflowPaths!.SequenceEqual(new[] { "Assets/Overflow.custom" }),
            "Production ordinary/opaque routes did not preserve one-pass projection and overflow accounting.");
        var receipt = IndexWorkerProtocol.ReadSourceEpochWorkerReceipt(parent,
            projected.WorkerPaths.ReceiptPath, projected.Handoff,
            IndexWorkerProtocol.ComputeSha256(projected.WorkerPaths.HandoffPath)).Receipt;
        Require(receipt.MetaProjectionOverflowSkippedCount == 1 &&
            receipt.MetaProjectionOverflowPaths!.SequenceEqual(published.MetaProjectionOverflowPaths!) &&
            receipt.MetaProjectionOverflowPathsTruncated == false,
            "The worker receipt lost published projection coverage.");
        var active = projected.Publisher.ObserveActiveControl()!;
        var canonical = Aggregator.GenerationControlDocument.Parse(active.ToCanonicalBytes(),
            active.Schema, "projection fixture");
        Require(Aggregator.GenerationControlDocument.HasSameContent(active, canonical) &&
            !Aggregator.GenerationControlDocument.HasSameContent(active,
                active with { MetaProjectionOverflowSkippedCount = 2 }),
            "Generation parsing/equality did not bind projection evidence.");
        var identity = new ExternalQueryWireIdentity(projected.Handoff.ProjectId,
            projected.Handoff.ProjectIdentity, projected.Handoff.ConfigurationSha256).Validate();
        using var query = ExternalGenerationQuerySession.Open(identity, published, CancellationToken.None);
        Require(!query.Context.AnalysisComplete &&
            query.Context.MetaProjectionOverflowSkippedCount == 1 &&
            query.Context.PolicyExclusionReasons.SequenceEqual(new[] { "meta_projection_overflow" }) &&
            !query.IsGraphAnalysisComplete("references", targetGuid, 1),
            "The query context hid excluded resources behind a complete answer.");

        var freshness = ExternalQueryFreshness.ForV2(new ImportQueueUpdateStateV2(
            ImportQueueUpdateStateV2.CaughtUp, 0, 0));
        var missing = ExternalQueryDispatcher.Execute(query, freshness,
            new ExternalQueryWireRequest(ExternalQueryWireProtocol.RequestSchema,
                Guid.NewGuid().ToString("D"), identity, ExternalQueryOperations.Get, false,
                JsonSerializer.SerializeToElement(new[] { new { guid = new string('c', 32) } })),
            new ExternalQueryManagerMetrics(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0),
            CancellationToken.None);
        Require(!missing.GetProperty("analysis_complete").GetBoolean() &&
            !missing.GetProperty("results")[0].GetProperty("analysis_complete").GetBoolean() &&
            missing.GetProperty("results")[0].GetProperty("incomplete_reasons")[0].GetString() == "meta_projection_overflow",
            "Query wire reported a conclusive negative for an excluded resource.");
        var workerResult = new FastFullRebuildWorkerResult(
            FastFullRebuildWorkerResult.SchemaFor(projected.Handoff), projected.Handoff.CommandIdentity,
            projected.Handoff.ProfileIdentity, projected.Handoff.ResultIdentity, projected.Handoff.JobId,
            projected.Handoff.WorkerLaunchId, projected.Handoff.Generation, SourceEpochOutcome.Converged,
            SourceEpochReason.None, true, false, run.ActiveGenerationBefore ?? "",
            published.Generation, published.CandidateStatus,
            IndexWorkerProtocol.ComputeSha256(projected.WorkerPaths.HandoffPath), run.ReceiptSha256!,
            2, 2, 2, 2, published.DatabaseBytes, 0, 0, projected.Handoff.CoveragePolicyIdentity,
            published.ConflictedMetaSkippedCount, published.ConflictedMetaPaths,
            published.ConflictedMetaPathsTruncated,
            MetaProjectionOverflowSkippedCount: published.MetaProjectionOverflowSkippedCount,
            MetaProjectionOverflowPaths: published.MetaProjectionOverflowPaths,
            MetaProjectionOverflowPathsTruncated: published.MetaProjectionOverflowPathsTruncated);
        var resultPath = Path.Combine(parent.CreateCaseRoot("projection-result-wire"), "result.json");
        Directory.CreateDirectory(Path.GetDirectoryName(resultPath)!);
        IndexWorkerProtocol.WriteFastResult(parent, resultPath, workerResult, projected.Handoff);
        var reparsedResult = IndexWorkerProtocol.ReadFastResult(parent, resultPath, projected.Handoff);
        Require(IndexWorkerProtocol.FastResultContentEquals(workerResult, reparsedResult) &&
            !IndexWorkerProtocol.FastResultContentEquals(workerResult, reparsedResult with
                { MetaProjectionOverflowPaths = new[] { "Assets/Different.custom" } }),
            "Fast result wire/equality lost exact bounded exclusion evidence.");

        using var legacy = new FastRouteIntegrationContractTests.ProductionFixture(parent,
            "projection-legacy", NullSourceEpochProductionObserver.Instance);
        legacy.AddIdentityOnly("Assets/Target.custom", targetGuid);
        legacy.AddOrdinaryYaml("Assets/Ordinary.asset", sourceGuid, targetGuid);
        WriteAssetMeta(legacy.SourceRoot, "Ordinary.asset", sourceGuid, targetGuid);
        var legacyRun = legacy.Run();
        var legacyPublished = legacyRun.Publication ?? throw new InvalidOperationException(
            $"Legacy equivalence candidate did not publish: {legacyRun.Outcome}/{legacyRun.Reason}");
        var legacyDatabase = Aggregator.AggregatorDatabase.Inspect(legacyPublished.DatabasePath);
        Require(legacyDatabase.Evidence.SequenceEqual(database.Evidence) &&
            legacyDatabase.Edges.SequenceEqual(database.Edges) &&
            legacy.Factory.LastSession!.Metrics.StableReaderMetaReadBytes > 0,
            "Projected ordinary/meta facts differed from the existing production reader route.");
    }

    private static void DependencyOverflowIntermediateIsIncomplete(ProjectServicePaths parent)
    {
        FullRebuildMetaCoverageContractTests.PrepareV2Configuration(parent);
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(parent,
            "projection-dependency", NullSourceEpochProductionObserver.Instance,
            deferLargeYaml: true, coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        var source = new string('a', 32);
        var excluded = new string('b', 32);
        var independent = new string('c', 32);
        var target = new string('d', 32);
        fixture.AddOrdinaryYaml("Assets/Source.asset", source, excluded);
        fixture.AddIdentityOnly("Assets/Excluded.custom", excluded);
        fixture.WriteRawMeta("Assets/Excluded.custom", OverflowMeta(excluded));
        fixture.AddOrdinaryYaml("Assets/Independent.asset", independent, target);
        fixture.AddIdentityOnly("Assets/Target.custom", target);
        var run = fixture.Run();
        var published = run.Publication ?? throw new InvalidOperationException("Dependency candidate did not publish.");
        var identity = new ExternalQueryWireIdentity(fixture.Handoff.ProjectId,
            fixture.Handoff.ProjectIdentity, fixture.Handoff.ConfigurationSha256).Validate();
        using var query = ExternalGenerationQuerySession.Open(identity, published, CancellationToken.None);
        Require(query.IsGraphAnalysisComplete(ExternalQueryOperations.Dependencies, source, 1) &&
            query.GraphIncompleteReasons(ExternalQueryOperations.Dependencies, source, 1).Count == 0 &&
            !query.IsGraphAnalysisComplete(ExternalQueryOperations.Dependencies, source, 2) &&
            query.GraphIncompleteReasons(ExternalQueryOperations.Dependencies, source, 2)
                .SequenceEqual(new[] { "meta_projection_overflow" }) &&
            query.IsGraphAnalysisComplete(ExternalQueryOperations.Dependencies, independent, 4),
            "An excluded intermediate was complete, mislabelled, or contaminated an independent admitted chain.");
        var response = QueryWire(query, identity, ExternalQueryOperations.Dependencies,
            new[] { new { guid = source, max_depth = 2 }, new { guid = independent, max_depth = 4 } });
        var results = response.GetProperty("results");
        Require(!results[0].GetProperty("analysis_complete").GetBoolean() &&
            results[0].GetProperty("incomplete_reasons").EnumerateArray().Select(value => value.GetString())
                .SequenceEqual(new[] { "meta_projection_overflow" }) &&
            results[1].GetProperty("analysis_complete").GetBoolean() &&
            results[1].GetProperty("incomplete_reasons").GetArrayLength() == 0,
            "The normal graph envelope lost the dependency coverage decision.");
    }

    private static async Task QueryExclusionSummaryIsBounded(ProjectServicePaths parent)
    {
        var root = parent.CreateCaseRoot("projection-query-summary");
        Directory.CreateDirectory(root);
        var limits = new Aggregator.AggregatorLimits(8, 4, new Aggregator.FactBatchLimits(16, 65536),
            new Aggregator.TargetCatalogBatchLimits(16, 65536));
        var identity = new ExternalQueryWireIdentity(Guid.NewGuid().ToString("D"),
            new string('b', 64), new string('a', 64)).Validate();
        foreach (var count in new[] { 40, 0 })
        {
            Aggregator.AggregatorRunResult candidate;
            await using (var writer = new Aggregator.SingleWriterFactAggregator(
                Path.Combine(root, $"summary-{count}.sqlite"), limits,
                coverageSchema: Aggregator.AggregatorDatabase.MetaCoverageSchema))
            {
                for (var index = count - 1; index >= 0; index--)
                {
                    await writer.PublishAsync(new Aggregator.MetaPolicyExclusionChanged(
                        $"Assets/Conflict{index:D2}.asset", Aggregator.AggregatorDatabase.ConflictedMetaReason));
                    await writer.PublishAsync(new Aggregator.MetaPolicyExclusionChanged(
                        $"Assets/Overflow{index:D2}.asset", "meta_projection_overflow"));
                }
                Complete(writer);
                candidate = await writer.CompleteAsync();
            }
            var published = new Aggregator.ImmutableGenerationPublisher(root,
                Path.Combine(root, "publication-" + count)).Publish(candidate, Guid.NewGuid().ToString("D"));
            using var query = ExternalGenerationQuerySession.Open(identity, published, CancellationToken.None);
            Require(query.Context.ConflictedMetaSkippedCount == count &&
                query.Context.MetaProjectionOverflowSkippedCount == count &&
                query.Context.ConflictedMetaPaths!.SequenceEqual(published.ConflictedMetaPaths!) &&
                query.Context.MetaProjectionOverflowPaths!.SequenceEqual(published.MetaProjectionOverflowPaths!) &&
                query.Context.ConflictedMetaPathsTruncated == (count > 32) &&
                query.Context.MetaProjectionOverflowPathsTruncated == (count > 32),
                "The query context lost bounded generation diagnostics.");
            foreach (var operation in new[] { ExternalQueryOperations.Status, ExternalQueryOperations.Get })
            {
                var response = QueryWire(query, identity, operation,
                    operation == ExternalQueryOperations.Status ? (object)new { } : new[] { new { guid = new string('f', 32) } });
                foreach (var reason in new[] { "conflicted_meta", "meta_projection_overflow" })
                {
                    var paths = response.GetProperty(reason + "_paths").EnumerateArray().Select(value => value.GetString()).ToArray();
                    var expected = reason == "conflicted_meta" ? published.ConflictedMetaPaths! : published.MetaProjectionOverflowPaths!;
                    Require(response.GetProperty(reason + "_skipped_count").GetInt32() == count &&
                        paths.Length == Math.Min(count, 32) && paths.SequenceEqual(expected) &&
                        response.GetProperty(reason + "_paths_truncated").GetBoolean() == (count > 32),
                        "The status/normal wire omitted or expanded exclusion evidence.");
                }
            }
            var failure = ObserveFailure(() => ExternalGenerationQuerySession.Open(identity,
                published with { MetaProjectionOverflowSkippedCount = count + 1 }, CancellationToken.None));
            Require(failure is InvalidDataException, "A mismatched generation exclusion binding was admitted.");
        }
        using var legacy = new FastRouteIntegrationContractTests.ProductionFixture(parent,
            "projection-query-legacy", NullSourceEpochProductionObserver.Instance);
        legacy.AddIdentityOnly("Assets/Legacy.custom", new string('e', 32));
        var legacyPublished = legacy.Run().Publication ?? throw new InvalidOperationException("Legacy query candidate did not publish.");
        using var legacyQuery = ExternalGenerationQuerySession.Open(identity, legacyPublished, CancellationToken.None);
        foreach (var operation in new[] { ExternalQueryOperations.Status, ExternalQueryOperations.Get })
        {
            var response = QueryWire(legacyQuery, identity, operation,
                operation == ExternalQueryOperations.Status ? (object)new { } : new[] { new { guid = new string('e', 32) } });
            Require(response.GetProperty("query_schema_version").GetInt32() == 1 &&
                !response.EnumerateObject().Any(property => property.Name.StartsWith("conflicted_meta", StringComparison.Ordinal) ||
                    property.Name.StartsWith("meta_projection_overflow", StringComparison.Ordinal)),
                "Legacy query output gained v2 exclusion fields.");
        }
    }

    private static JsonElement QueryWire(ExternalGenerationQuerySession query,
        ExternalQueryWireIdentity identity, string operation, object arguments) =>
        ExternalQueryDispatcher.Execute(query, ExternalQueryFreshness.ForV2(new ImportQueueUpdateStateV2(
                ImportQueueUpdateStateV2.CaughtUp, 0, 0)),
            new ExternalQueryWireRequest(ExternalQueryWireProtocol.RequestSchema,
                Guid.NewGuid().ToString("D"), identity, operation, false,
                JsonSerializer.SerializeToElement(arguments)),
            new ExternalQueryManagerMetrics(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0), CancellationToken.None);

    private static void WriteAssetMeta(string root, string filename, string guid, string targetGuid) =>
        File.WriteAllText(Path.Combine(root, filename + ".meta"), $$"""
fileFormatVersion: 2
guid: {{guid}}
NativeFormatImporter:
  externalObjects:
  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: ProjectionTarget
    second: {fileID: 2100000, guid: {{targetGuid}}, type: 2}
""", new UTF8Encoding(false));

    private static ProductionSourceRoot CreateSourceRoot(string root)
    {
        var token = new string('a', 64);
        return new ProductionSourceRoot(
            new ManifestRootStamp("Assets", ManifestRootKind.Assets, token),
            new IndexWorkerSourceRoot(
                "Assets",
                Path.Combine(root, "Assets"),
                ManifestRootKind.Assets,
                token,
                SyntheticFixture: true));
    }

    private static string CreateProject(ProjectServicePaths parent, string name)
    {
        var root = parent.CreateCaseRoot("manifest-projection-" + name + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "Assets"));
        Directory.CreateDirectory(Path.Combine(root, "Packages"));
        Directory.CreateDirectory(Path.Combine(root, "ProjectSettings"));
        return root;
    }

    private static void WriteAsset(string root, string logicalPath, string guidChar, string targetGuidChar)
    {
        var physical = Path.Combine(root, logicalPath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(physical)!);
        File.WriteAllText(physical, "// projection fixture\n", new UTF8Encoding(false));
        File.WriteAllText(physical + ".meta", $$"""
fileFormatVersion: 2
guid: {{new string(guidChar[0], 32)}}
MonoImporter:
  externalObjects:
  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: ProjectionTarget
    second: {fileID: 2100000, guid: {{new string(targetGuidChar[0], 32)}}, type: 2}
""", new UTF8Encoding(false));
    }

    private static ContractFixtureResult RunOne(string name, Action action)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            action();
            return new ContractFixtureResult(name, true,
                stopwatch.ElapsedTicks * 1_000_000L / System.Diagnostics.Stopwatch.Frequency,
                "All assertions passed.");
        }
        catch (Exception exception)
        {
            return new ContractFixtureResult(name, false,
                stopwatch.ElapsedTicks * 1_000_000L / System.Diagnostics.Stopwatch.Frequency,
                exception.GetType().Name + ": " + exception.Message);
        }
    }

    private static Exception? ObserveFailure(Action action)
    {
        try { action(); } catch (Exception exception) { return exception; }
        return null;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

#endif
