using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;
using YamlProvider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.FactAggregator;

internal sealed record ContractFixtureResult(
    string Name,
    bool Passed,
    long ElapsedMicroseconds,
    string? Difference);

internal sealed record StagingObservation(
    string CandidateStatus,
    string? BaselineLogicalContentSha256,
    long BaselineAssetCount,
    long RemovedBaselineAssetCount,
    long RetainedLastKnownGoodAssetCount,
    long RetainedLastKnownGoodEvidenceCount,
    long AssetCount,
    long TargetCatalogCount,
    long AttemptCount,
    long CompletedAttemptCount,
    long FailedAttemptCount,
    long CancelledAttemptCount,
    long ProvisionalFactCount,
    long EvidenceCount,
    long EdgeCount,
    string LogicalContentSha256,
    long DatabaseBytes,
    long WalBytes,
    long JournalBytes,
    IReadOnlyList<string> IntegrityResults);

internal sealed record AggregatorRunObservation(
    string Scenario,
    string DatabaseFile,
    AggregatorRunMetrics Metrics,
    StagingObservation Staging);

internal sealed record PublicationCrashWindowObservation(
    string FailurePoint,
    bool FinalGenerationPresentBeforeRecovery,
    bool OldActivePreserved,
    bool OldReaderPinned,
    bool RecoveryActivated,
    bool StagingClean,
    bool PointerTempsClean);

internal sealed record PublicationObservation(
    string OldGeneration,
    string NewGeneration,
    IReadOnlyList<PublicationCrashWindowObservation> CrashWindows,
    bool TamperedOldActiveRejected,
    bool GenerationCollisionRejected,
    long ActivePointerBytes,
    long PublishedDatabaseBytes);

internal sealed record ProviderIntegrationObservation(
    string ProviderRegistryVersion,
    int BuildCount,
    int FixtureCount,
    int CompletedFixtureCount,
    int FailedFixtureCount,
    int CancelledFixtureCount,
    long IdentityCount,
    long FactBatchCount,
    long ProducedFactCount,
    long CommittedEvidenceCount,
    long EdgeCount,
    int ReverseQueryCount,
    long BackpressureWaitCount,
    long ProviderSerializedFactBytes,
    long AggregatorSerializedFactBytes,
    bool DeterministicFullRebuild,
    bool SchemaVersionRejected,
    bool CoverageVersionRejected,
    bool HardPressurePreserved,
    bool OldActivePreserved,
    bool OldReaderPinned,
    bool FullRebuildActivated);

internal sealed record ContractAnomaly(
    string Level,
    string Code,
    string? Scenario,
    string Message);

internal sealed record ContractAnomalySummary(
    int HardFailureCount,
    int AdvisoryWarningCount,
    int TotalCount);

internal sealed record ContractEnvironment(
    string OsDescription,
    string OsArchitecture,
    string FrameworkDescription,
    string ProcessArchitecture,
    int ProcessorCount,
    long TotalAvailableGcMemoryBytes,
    long ProjectDriveAvailableBytes,
    string RuntimeTempPath,
    string FilesystemCacheState);

internal sealed record ContractSuiteResult(
    IReadOnlyList<ContractFixtureResult> Fixtures,
    IReadOnlyList<AggregatorRunObservation> Runs,
    IReadOnlyList<PublicationObservation> Publications,
    IReadOnlyList<ProviderIntegrationObservation> ProviderIntegrations,
    IReadOnlyList<ContractAnomaly> Anomalies,
    ContractAnomalySummary AnomalySummary,
    ContractEnvironment Environment)
{
    public bool Passed =>
        Fixtures.All(value => value.Passed) && AnomalySummary.HardFailureCount == 0;
}

internal static class ContractTestSuite
{
    private const string Provider = "unity_yaml_v1";
    private const string RegistryVersion = "external-provider-registry-v1";
    private const int MaximumFactBytes = 1_000_000;
    private const int MaximumTargetCatalogBytes = 64 * 1024;

    private sealed record ProviderGoldenExecution(
        AggregatorRunResult Result,
        int FixtureCount,
        int CompletedFixtureCount,
        int FailedFixtureCount,
        int CancelledFixtureCount,
        int ReverseQueryCount,
        long ProviderSerializedFactBytes,
        long AggregatorSerializedFactBytes);

    public static async Task<ContractSuiteResult> RunAsync(string fixtureRunRoot)
    {
        var context = new ContractTestContext(fixtureRunRoot);
        var fixtures = new (string Name, Func<ContractTestContext, Task> Test)[]
        {
            ("completed_promotion_retains_evidence", CompletedPromotionRetainsEvidenceAsync),
            ("asset_edge_deduplication", AssetEdgeDeduplicationAsync),
            ("failure_and_cancellation_rollback", FailureAndCancellationRollbackAsync),
            ("interleaved_attempts_use_one_writer", InterleavedAttemptsUseOneWriterAsync),
            ("bounded_transaction_batching", BoundedTransactionBatchingAsync),
            ("batch_boundaries_do_not_change_digest", BatchBoundariesDoNotChangeDigestAsync),
            ("target_state_resolves_after_complete_catalog", TargetStateResolvesAfterCompleteCatalogAsync),
            ("last_known_good_and_identity_lifecycle", LastKnownGoodAndIdentityLifecycleAsync),
            ("provider_to_published_generation", ProviderToPublishedGenerationAsync),
            ("immutable_generation_publication", ImmutableGenerationPublicationAsync),
            ("bounded_channel_applies_backpressure", BoundedChannelAppliesBackpressureAsync),
            ("running_metrics_snapshot_is_monotonic", RunningMetricsSnapshotIsMonotonicAsync),
            ("open_attempt_limit_fails_closed", OpenAttemptLimitFailsClosedAsync),
            ("malformed_lifecycle_fails_closed", MalformedLifecycleFailsClosedAsync),
            ("sqlite_schema_and_integrity", SqliteSchemaAndIntegrityAsync)
        };

        var results = new List<ContractFixtureResult>(fixtures.Length);
        foreach (var fixture in fixtures)
        {
            results.Add(await RunOneAsync(context, fixture).ConfigureAwait(false));
        }

        var anomalies = ClassifyAnomalies(
            results,
            context.Runs,
            context.Publications,
            context.ProviderIntegrations);
        return new ContractSuiteResult(
            results,
            context.Runs.ToArray(),
            context.Publications.ToArray(),
            context.ProviderIntegrations.ToArray(),
            anomalies,
            new ContractAnomalySummary(
                anomalies.Count(value => value.Level == "hard_failure"),
                anomalies.Count(value => value.Level == "advisory_warning"),
                anomalies.Count),
            CaptureEnvironment(fixtureRunRoot));
    }

    private static async Task<ContractFixtureResult> RunOneAsync(
        ContractTestContext context,
        (string Name, Func<ContractTestContext, Task> Test) fixture)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await fixture.Test(context).ConfigureAwait(false);
            stopwatch.Stop();
            return new ContractFixtureResult(
                fixture.Name,
                true,
                ToMicroseconds(stopwatch.ElapsedTicks),
                null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                fixture.Name,
                false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                exception.ToString());
        }
    }

    private static async Task CompletedPromotionRetainsEvidenceAsync(
        ContractTestContext context)
    {
        var identity = CreateIdentity(1, "Assets/Completed.asset");
        var targetA = GuidFor(101);
        var targetB = GuidFor(102);
        var facts = new[]
        {
            CreateFact(identity, targetA, 10, "Root.first", targetFileId: 21),
            CreateFact(identity, targetA, 14, "Root.second", targetFileId: 22),
            CreateFact(
                identity,
                targetB,
                18,
                "externalObjects[0]",
                ReferenceRelation.MetaExternalObject,
                metaFirst: new MetaExternalObjectFirst(
                    "ExternalType",
                    "Example.Assembly",
                    "ExampleName"))
        };
        var batch = FactBatchInput.Create(0, facts);
        var result = await ExecuteSuccessfulAsync(
            context,
            "completed-promotion",
            DefaultLimits(),
            new AggregatorMessage[]
            {
                new AssetIdentityAccepted(identity),
                Started("completed", identity),
                new FactBatchProduced("completed", identity.SourcePath, batch),
                Completed("completed", identity.SourcePath, batch)
            }).ConfigureAwait(false);

        Require(result.Database.ProvisionalFactCount == 0, "Provisional rows survived promotion.");
        Require(result.Database.EvidenceCount == 3, "Evidence occurrences were not retained.");
        Require(result.Database.EdgeCount == 2, "Asset-level edge derivation was incorrect.");
        Require(result.Database.CompletedAttemptCount == 1, "Attempt was not completed.");
        var asset = result.Database.Assets.Single();
        Require(
            asset is { Validity: "valid", Completeness: "complete", Freshness: "candidate" },
            "Completed asset state was not promoted to complete candidate coverage.");
        var first = result.Database.Evidence.Single(value => value.SourceLine == 10);
        Require(
            first.DocumentIndex == 0 && first.DocumentClassId == 114 &&
            first.DocumentAnchor == 1010 && first.DocumentStripped == false &&
            first.TargetFileId == 21 && first.SerializedType == 3,
            "Structured evidence identity or PPtr fields changed in SQLite.");
        var external = result.Database.Evidence.Single(
            value => value.Relation == "meta_external_object");
        Require(
            external.MetaFirstType == "ExternalType" &&
            external.MetaFirstAssembly == "Example.Assembly" &&
            external.MetaFirstName == "ExampleName",
            "externalObjects first-key evidence was not retained.");
    }

    private static async Task AssetEdgeDeduplicationAsync(ContractTestContext context)
    {
        var identity = CreateIdentity(2, "Assets/Deduplicate.prefab");
        var target = GuidFor(103);
        var facts = Enumerable.Range(0, 5)
            .Select(index => CreateFact(
                identity,
                target,
                20 + index,
                $"Prefab.references[{index}]"))
            .ToArray();
        var firstBatch = FactBatchInput.Create(0, facts[..2]);
        var secondBatch = FactBatchInput.Create(1, facts[2..]);
        var result = await ExecuteSuccessfulAsync(
            context,
            "edge-deduplication",
            DefaultLimits(),
            new AggregatorMessage[]
            {
                new AssetIdentityAccepted(identity),
                Started("deduplicate", identity),
                new FactBatchProduced("deduplicate", identity.SourcePath, firstBatch),
                new FactBatchProduced("deduplicate", identity.SourcePath, secondBatch),
                Completed("deduplicate", identity.SourcePath, firstBatch, secondBatch)
            }).ConfigureAwait(false);

        Require(result.Database.EvidenceCount == 5, "Aggregator discarded evidence occurrences.");
        Require(result.Database.EdgeCount == 1, "Duplicate asset edges reached SQLite.");
        Require(
            result.Database.Edges.Single() ==
            new StoredEdge(identity.Guid, target, "serialized_reference"),
            "Deduplicated edge identity changed.");
    }

    private static async Task FailureAndCancellationRollbackAsync(
        ContractTestContext context)
    {
        var failedIdentity = CreateIdentity(3, "Assets/Failed.mat");
        var cancelledIdentity = CreateIdentity(4, "Assets/Cancelled.prefab");
        var failedBatch = FactBatchInput.Create(
            0,
            new[] { CreateFact(failedIdentity, GuidFor(104), 7, "Material.m_Shader") });
        var cancelledBatch = FactBatchInput.Create(
            0,
            new[] { CreateFact(cancelledIdentity, GuidFor(105), 9, "Prefab.m_SourcePrefab") });
        var result = await ExecuteSuccessfulAsync(
            context,
            "failure-cancellation-rollback",
            DefaultLimits(),
            new AggregatorMessage[]
            {
                new AssetIdentityAccepted(failedIdentity),
                new AssetIdentityAccepted(cancelledIdentity),
                Started("failed", failedIdentity),
                Started("cancelled", cancelledIdentity),
                new FactBatchProduced("failed", failedIdentity.SourcePath, failedBatch),
                new FactBatchProduced("cancelled", cancelledIdentity.SourcePath, cancelledBatch),
                new ProviderFileFailed(
                    "failed",
                    failedIdentity.SourcePath,
                    "fixture_parse_failure",
                    "Synthetic parser failure after one provisional batch.",
                    Cancelled: false,
                    ProvisionalBatchCount: 1,
                    ProvisionalFactCount: 1),
                new ProviderFileFailed(
                    "cancelled",
                    cancelledIdentity.SourcePath,
                    "fixture_cancelled",
                    "Synthetic cancellation after one provisional batch.",
                    Cancelled: true,
                    ProvisionalBatchCount: 1,
                    ProvisionalFactCount: 1)
            }).ConfigureAwait(false);

        Require(result.Database.ProvisionalFactCount == 0, "Terminal rollback left provisional facts.");
        Require(result.Database.EvidenceCount == 0 && result.Database.EdgeCount == 0,
            "Failed or cancelled facts became queryable.");
        Require(
            result.Database.FailedAttemptCount == 1 &&
            result.Database.CancelledAttemptCount == 1,
            "Failure taxonomy was not retained.");
        foreach (var asset in result.Database.Assets)
        {
            Require(
                asset is { Completeness: "unknown", Freshness: "candidate" } &&
                asset.LastFailureCode != null,
                "Failed new-file coverage was not marked unknown.");
        }
    }

    private static async Task InterleavedAttemptsUseOneWriterAsync(
        ContractTestContext context)
    {
        var firstIdentity = CreateIdentity(5, "Assets/ConcurrentA.asset");
        var secondIdentity = CreateIdentity(6, "Assets/ConcurrentB.asset");
        var firstBatch = FactBatchInput.Create(
            0,
            new[] { CreateFact(firstIdentity, GuidFor(106), 11, "Root.a") });
        var secondBatch = FactBatchInput.Create(
            0,
            new[] { CreateFact(secondIdentity, GuidFor(107), 12, "Root.b") });
        var databasePath = context.CreateDatabasePath("interleaved-attempts");
        AggregatorRunResult result;
        await using (var aggregator = new SingleWriterFactAggregator(
            databasePath,
            DefaultLimits(channelCapacity: 2, maximumOpenAttempts: 2, delayMilliseconds: 2)))
        {
            await aggregator.PublishAsync(new AssetIdentityAccepted(firstIdentity));
            await aggregator.PublishAsync(new AssetIdentityAccepted(secondIdentity));
            await aggregator.PublishAsync(Started("interleaved-a", firstIdentity));
            await aggregator.PublishAsync(Started("interleaved-b", secondIdentity));

            await Task.WhenAll(
                PublishAttemptTailAsync(
                    aggregator,
                    "interleaved-a",
                    firstIdentity.SourcePath,
                    firstBatch),
                PublishAttemptTailAsync(
                    aggregator,
                    "interleaved-b",
                    secondIdentity.SourcePath,
                    secondBatch)).ConfigureAwait(false);
            await aggregator.PublishAsync(new CandidateCatalogCompleted(
                IdentityCount: 2,
                TargetCatalogBatchCount: 0,
                TargetCatalogEntryCount: 0,
                SerializedTargetCatalogBytes: 0));
            result = await aggregator.CompleteAsync().ConfigureAwait(false);
        }

        context.Record("interleaved-attempts", result);
        Require(result.Metrics.MaximumOpenAttempts == 2, "Attempts were not interleaved.");
        Require(result.Metrics.WriterLoopCount == 1, "Aggregator created another writer loop.");
        Require(result.Metrics.WriterConnectionCount == 1, "Aggregator created another connection.");
        Require(
            result.Metrics.MaximumConcurrentWriterOperations == 1,
            "SQLite writes overlapped.");
        Require(result.Database.EvidenceCount == 2 && result.Database.EdgeCount == 2,
            "Interleaved attempts lost committed facts.");
    }

    private static async Task BatchBoundariesDoNotChangeDigestAsync(
        ContractTestContext context)
    {
        var identity = CreateIdentity(7, "Assets/BatchInvariant.controller");
        var facts = new[]
        {
            CreateFact(identity, GuidFor(108), 30, "Controller.first"),
            CreateFact(identity, GuidFor(109), 31, "Controller.second"),
            CreateFact(identity, GuidFor(110), 32, "Controller.third")
        };
        var single = await RunDigestVariantAsync(
            context,
            "digest-single-batch",
            "digest-single",
            identity,
            new[] { FactBatchInput.Create(0, facts) },
            new[]
            {
                TargetCatalogBatchInput.Create(0, new[]
                {
                    new TargetCatalogEntryInput(GuidFor(108), TargetCatalogKind.ExcludedTarget),
                    new TargetCatalogEntryInput(GuidFor(109), TargetCatalogKind.PackageUnavailable)
                })
            }).ConfigureAwait(false);
        var split = await RunDigestVariantAsync(
            context,
            "digest-split-batches",
            "digest-split",
            identity,
            new[]
            {
                FactBatchInput.Create(0, facts[..1]),
                FactBatchInput.Create(1, facts[1..])
            },
            new[]
            {
                TargetCatalogBatchInput.Create(0, new[]
                {
                    new TargetCatalogEntryInput(GuidFor(108), TargetCatalogKind.ExcludedTarget)
                }),
                TargetCatalogBatchInput.Create(1, new[]
                {
                    new TargetCatalogEntryInput(GuidFor(109), TargetCatalogKind.PackageUnavailable)
                })
            }).ConfigureAwait(false);

        Require(
            single.Database.LogicalContentSha256 == split.Database.LogicalContentSha256,
            "Fact or target-catalog batch boundaries changed the logical SQLite digest.");
        Require(single.Database.TargetCatalogCount == 2 && split.Database.TargetCatalogCount == 2,
            "Target catalog entries changed across batch boundaries.");
        Require(single.Database.Assets.SequenceEqual(split.Database.Assets),
            "FactBatch boundaries changed assets.");
        Require(single.Database.Evidence.SequenceEqual(split.Database.Evidence),
            "FactBatch boundaries changed evidence.");
        Require(single.Database.Edges.SequenceEqual(split.Database.Edges),
            "FactBatch boundaries changed edges.");
    }

    private static async Task TargetStateResolvesAfterCompleteCatalogAsync(
        ContractTestContext context)
    {
        const string builtInGuid = "0000000000000000f000000000000000";
        var source = CreateIdentity(12, "Assets/TargetSource.asset");
        var projectTarget = CreateIdentity(
            13,
            "Assets/TargetScript.cs",
            AssetNodeKind.IdentityOnly,
            OutgoingCoverageKind.IdentityOnly);
        var missingGuid = GuidFor(201);
        var excludedGuid = GuidFor(202);
        var unavailableGuid = GuidFor(203);
        var batch = FactBatchInput.Create(0, new[]
        {
            CreateFact(source, projectTarget.Guid, 40, "Root.project"),
            CreateFact(source, builtInGuid, 41, "Root.builtin"),
            CreateFact(source, missingGuid, 42, "Root.missing"),
            CreateFact(source, excludedGuid, 43, "Root.excluded"),
            CreateFact(source, unavailableGuid, 44, "Root.package")
        });
        var catalog = TargetCatalogBatchInput.Create(0, new[]
        {
            new TargetCatalogEntryInput(excludedGuid, TargetCatalogKind.ExcludedTarget),
            new TargetCatalogEntryInput(unavailableGuid, TargetCatalogKind.PackageUnavailable)
        });
        var result = await ExecuteSuccessfulAsync(
            context,
            "target-state-resolution",
            DefaultLimits(),
            new AggregatorMessage[]
            {
                new AssetIdentityAccepted(source),
                Started("target-state", source),
                new FactBatchProduced("target-state", source.SourcePath, batch),
                Completed("target-state", source.SourcePath, batch),
                new TargetCatalogBatchAccepted(catalog),
                new AssetIdentityAccepted(projectTarget)
            }).ConfigureAwait(false);

        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [projectTarget.Guid] = "project_target",
            [builtInGuid] = "external_builtin",
            [missingGuid] = "missing_target",
            [excludedGuid] = "excluded_target",
            [unavailableGuid] = "package_unavailable"
        };
        Require(result.Database.Evidence.Count == expected.Count,
            "Target resolution lost evidence.");
        foreach (var evidence in result.Database.Evidence)
        {
            Require(expected.TryGetValue(evidence.TargetGuid, out var state) &&
                string.Equals(evidence.TargetState, state, StringComparison.Ordinal),
                $"Target {evidence.TargetGuid} resolved as {evidence.TargetState}.");
        }

        Require(result.Database.TargetCatalogCount == 2,
            "Target catalog rows were not retained for deterministic finalization.");
        Require(result.Metrics.TargetCatalogBatchCount == 1 &&
            result.Metrics.TargetCatalogEntryCount == 2,
            "Target catalog transport metrics changed.");
        var builtInCatalogError = RequireThrows<AggregatorContractException>(() =>
            new TargetCatalogEntryInput(builtInGuid, TargetCatalogKind.ExcludedTarget));
        Require(builtInCatalogError.Code == "builtin_target_catalog_entry",
            "Known built-in GUID entered the external target catalog.");
    }

    private static async Task LastKnownGoodAndIdentityLifecycleAsync(
        ContractTestContext context)
    {
        var existing = CreateIdentity(20, "Assets/Existing.asset");
        var deleted = CreateIdentity(21, "Assets/Deleted.prefab");
        var replacedOld = CreateIdentity(22, "Assets/Replaced.asset");
        var movedOld = CreateIdentity(23, "Assets/OldPath.asset");
        var stableOld = CreateIdentity(24, "Assets/Stable.mat");
        var baselineIdentities = new[] { existing, deleted, replacedOld, movedOld, stableOld };
        var baselineMessages = baselineIdentities
            .SelectMany((identity, index) =>
            {
                var attemptId = "baseline-" + index.ToString(CultureInfo.InvariantCulture);
                var batch = FactBatchInput.Create(0, new[]
                {
                    CreateFact(
                        identity,
                        GuidFor(301 + index),
                        60 + index,
                        "Root.baseline")
                });
                return new AggregatorMessage[]
                {
                    new AssetIdentityAccepted(identity),
                    Started(attemptId, identity),
                    new FactBatchProduced(attemptId, identity.SourcePath, batch),
                    Completed(attemptId, identity.SourcePath, batch)
                };
            })
            .ToArray();
        var baseline = await ExecuteSuccessfulAsync(
            context,
            "last-good-baseline",
            DefaultLimits(),
            baselineMessages).ConfigureAwait(false);
        var baselineFileSha256 = HashFile(baseline.DatabasePath);
        var digestMismatch = RequireThrows<AggregatorContractException>(() =>
        {
            using var rejected = new AggregatorDatabase(
                context.CreateDatabasePath("baseline-digest-mismatch"),
                new BaselineGenerationInput(baseline.DatabasePath, new string('0', 64)));
        });
        Require(digestMismatch.Code == "baseline_digest_mismatch",
            "A replacement accepted a baseline with the wrong logical digest.");

        var existingCurrent = CreateIdentity(
            20,
            existing.SourcePath,
            metaHashCharacter: 'c',
            sourceHashCharacter: 'd');
        var movedCurrent = CreateIdentity(
            23,
            "Assets/NewPath.asset",
            metaHashCharacter: 'c',
            sourceHashCharacter: 'd');
        var stableCurrent = CreateIdentity(
            24,
            stableOld.SourcePath,
            metaHashCharacter: 'c',
            sourceHashCharacter: 'd');
        var replacementNew = CreateIdentity(
            25,
            replacedOld.SourcePath,
            metaHashCharacter: 'c',
            sourceHashCharacter: 'd');
        var newFailure = CreateIdentity(
            26,
            "Assets/NewFailure.prefab",
            metaHashCharacter: 'c',
            sourceHashCharacter: 'd');
        var existingProvisional = FactBatchInput.Create(0, new[]
        {
            CreateFact(existingCurrent, GuidFor(401), 80, "Root.provisional")
        });
        var stableBatch = FactBatchInput.Create(0, new[]
        {
            CreateFact(stableCurrent, GuidFor(402), 81, "Root.current")
        });
        var replacement = await ExecuteSuccessfulAsync(
            context,
            "last-good-replacement",
            DefaultLimits(),
            new AggregatorMessage[]
            {
                new AssetIdentityAccepted(existingCurrent),
                new AssetIdentityAccepted(movedCurrent),
                new AssetIdentityAccepted(stableCurrent),
                new AssetIdentityAccepted(replacementNew),
                new AssetIdentityAccepted(newFailure),
                Started("existing-failed", existingCurrent),
                new FactBatchProduced(
                    "existing-failed",
                    existingCurrent.SourcePath,
                    existingProvisional),
                new ProviderFileFailed(
                    "existing-failed",
                    existingCurrent.SourcePath,
                    "fixture_parse_failure",
                    "Existing source failed after one provisional batch.",
                    Cancelled: false,
                    ProvisionalBatchCount: 1,
                    ProvisionalFactCount: 1),
                Started("moved-failed", movedCurrent),
                new ProviderFileFailed(
                    "moved-failed",
                    movedCurrent.SourcePath,
                    "fixture_parse_failure",
                    "Moved source failed before its first batch.",
                    Cancelled: false,
                    ProvisionalBatchCount: 0,
                    ProvisionalFactCount: 0),
                Started("replacement-failed", replacementNew),
                new ProviderFileFailed(
                    "replacement-failed",
                    replacementNew.SourcePath,
                    "fixture_parse_failure",
                    "Replacement GUID failed and cannot inherit old GUID facts.",
                    Cancelled: false,
                    ProvisionalBatchCount: 0,
                    ProvisionalFactCount: 0),
                Started("new-failed", newFailure),
                new ProviderFileFailed(
                    "new-failed",
                    newFailure.SourcePath,
                    "fixture_parse_failure",
                    "New source failed before its first batch.",
                    Cancelled: false,
                    ProvisionalBatchCount: 0,
                    ProvisionalFactCount: 0),
                Started("stable-current", stableCurrent),
                new FactBatchProduced("stable-current", stableCurrent.SourcePath, stableBatch),
                Completed("stable-current", stableCurrent.SourcePath, stableBatch)
            },
            new BaselineGenerationInput(
                baseline.DatabasePath,
                baseline.Database.LogicalContentSha256)).ConfigureAwait(false);

        Require(replacement.Database.CandidateStatus == "valid_degraded",
            "File-local failures did not produce a valid_degraded candidate.");
        Require(replacement.Database.BaselineLogicalContentSha256 ==
            baseline.Database.LogicalContentSha256,
            "Replacement candidate lost its validated baseline lineage.");
        Require(replacement.Metrics.WriterConnectionCount == 1 &&
            replacement.Metrics.BaselineReaderConnectionCount == 1,
            "Replacement did not use exactly one writer and one generation-scoped baseline reader.");
        Require(replacement.Database.BaselineAssetCount == 5 &&
            replacement.Database.RemovedBaselineAssetCount == 2,
            "Delete or GUID replacement did not remove exactly the absent baseline identities.");
        Require(replacement.Database.RetainedLastKnownGoodAssetCount == 2 &&
            replacement.Database.RetainedLastKnownGoodEvidenceCount == 2,
            "Existing failures did not retain exactly their last-known-good facts.");

        var existingState = replacement.Database.Assets.Single(
            value => value.Guid == existingCurrent.Guid);
        Require(existingState.MetaSha256 == new string('c', 64) &&
            existingState.SourceSha256 == new string('d', 64) &&
            existingState.FactMetaSha256 == new string('a', 64) &&
            existingState.FactSourceSha256 == new string('b', 64) &&
            existingState is
            {
                Completeness: "unknown",
                Freshness: "stale",
                LastFailureCode: "fixture_parse_failure"
            },
            "Existing failure did not separate current identity hashes from stale fact provenance.");
        var movedState = replacement.Database.Assets.Single(
            value => value.Guid == movedCurrent.Guid);
        Require(movedState.Freshness == "stale" && movedState.FactSourceSha256 == new string('b', 64),
            "Moved existing GUID did not retain last-known-good provenance.");
        foreach (var identity in new[] { replacementNew, newFailure })
        {
            var state = replacement.Database.Assets.Single(value => value.Guid == identity.Guid);
            Require(state is { Completeness: "unknown", Freshness: "candidate" } &&
                state.FactMetaSha256 == null && state.FactSourceSha256 == null,
                "New or replacement GUID inherited facts without a matching baseline identity.");
        }

        var evidenceBySource = replacement.Database.Evidence
            .GroupBy(value => value.SourceGuid, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.Ordinal);
        Require(evidenceBySource[existingCurrent.Guid].Single().TargetGuid == GuidFor(301),
            "Existing source exposed provisional facts instead of last-known-good facts.");
        Require(evidenceBySource[movedCurrent.Guid].Single().TargetGuid == GuidFor(304) &&
            evidenceBySource[movedCurrent.Guid].Single().SourcePath == movedCurrent.SourcePath,
            "Moved source evidence was not retained and rebound to the current logical path.");
        Require(evidenceBySource[stableCurrent.Guid].Single().TargetGuid == GuidFor(402),
            "Unrelated successful source did not publish its current facts.");
        Require(!replacement.Database.Assets.Any(value =>
                value.Guid == deleted.Guid || value.Guid == replacedOld.Guid) &&
            !replacement.Database.Evidence.Any(value =>
                value.SourceGuid == deleted.Guid || value.SourceGuid == replacedOld.Guid),
            "Deleted or replaced baseline sources retained outgoing facts.");
        Require(HashFile(baseline.DatabasePath) == baselineFileSha256 &&
            AggregatorDatabase.Inspect(baseline.DatabasePath).LogicalContentSha256 ==
            baseline.Database.LogicalContentSha256,
            "Read-only baseline generation changed during replacement construction.");
    }

    private static async Task ProviderToPublishedGenerationAsync(
        ContractTestContext context)
    {
        const string oldGeneration = "33333333-3333-4333-8333-333333333333";
        const string newGeneration = "44444444-4444-4444-8444-444444444444";
        var first = await ExecuteProviderGoldenAsync(
            context,
            "provider-aggregator-first").ConfigureAwait(false);
        var publicationRoot = context.CreatePublicationRoot("provider-integration");
        var publisher = new ImmutableGenerationPublisher(context.RunRoot, publicationRoot);
        var oldPublished = publisher.Publish(first.Result, oldGeneration);
        var oldPointerSha256 = HashFile(oldPublished.ActivePointerPath);
        using var oldReader = OpenReadOnlySqlite(oldPublished.DatabasePath);
        Require(
            ScalarLong(oldReader, "SELECT count(*) FROM assets;") ==
            first.Result.Database.AssetCount,
            "Provider integration old generation did not open read-only.");
        var hardPressurePreserved = await VerifyHardPressurePreservesActiveAsync(
            context,
            publisher,
            oldPublished,
            oldPointerSha256,
            oldReader,
            first.Result.Database.AssetCount).ConfigureAwait(false);

        var schemaMismatchPath = context.CreateDatabasePath("provider-schema-v2-baseline");
        File.Copy(first.Result.DatabasePath, schemaMismatchPath);
        MutateSqlite(schemaMismatchPath, "PRAGMA user_version = 2;");
        var schemaVersionRejected = RejectIncompatibleBaseline(
            context,
            "provider-schema-v2-candidate",
            schemaMismatchPath,
            first.Result.Database.LogicalContentSha256);

        var coverageMismatchPath = context.CreateDatabasePath("provider-coverage-v0-baseline");
        File.Copy(first.Result.DatabasePath, coverageMismatchPath);
        MutateSqlite(
            coverageMismatchPath,
            """
            PRAGMA ignore_check_constraints = ON;
            UPDATE staging_metadata
            SET coverage_schema = 'external-source-coverage-v0'
            WHERE singleton = 1;
            PRAGMA ignore_check_constraints = OFF;
            """);
        var coverageVersionRejected = RejectIncompatibleBaseline(
            context,
            "provider-coverage-v0-candidate",
            coverageMismatchPath,
            first.Result.Database.LogicalContentSha256);
        var oldActivePreserved =
            publisher.ReadActive()?.Generation == oldGeneration &&
            HashFile(oldPublished.ActivePointerPath) == oldPointerSha256;
        Require(schemaVersionRejected && coverageVersionRejected && oldActivePreserved,
            "An incompatible baseline was reused or disturbed the old active generation.");

        var second = await ExecuteProviderGoldenAsync(
            context,
            "provider-aggregator-full-rebuild").ConfigureAwait(false);
        var deterministicFullRebuild =
            second.Result.Database.LogicalContentSha256 ==
            first.Result.Database.LogicalContentSha256 &&
            second.Result.Metrics.FactCount == first.Result.Metrics.FactCount &&
            second.Result.Database.EvidenceCount == first.Result.Database.EvidenceCount &&
            second.Result.Database.EdgeCount == first.Result.Database.EdgeCount;
        Require(deterministicFullRebuild,
            "Provider-to-Aggregator full rebuild changed deterministic logical content.");

        var rebuilt = publisher.Publish(second.Result, newGeneration);
        var fullRebuildActivated =
            publisher.ReadActive()?.Generation == newGeneration &&
            AggregatorDatabase.Inspect(rebuilt.DatabasePath).LogicalContentSha256 ==
            first.Result.Database.LogicalContentSha256;
        var oldReaderPinned =
            ScalarLong(oldReader, "SELECT count(*) FROM assets;") ==
            first.Result.Database.AssetCount;
        Require(fullRebuildActivated && oldReaderPinned && Directory.Exists(
                oldPublished.GenerationDirectory),
            "Full rebuild activation disrupted or reclaimed the old immutable generation.");

        context.RecordProviderIntegration(new ProviderIntegrationObservation(
            YamlProvider.UnityYamlExtensionRegistry.RegistryVersion,
            BuildCount: 2,
            first.FixtureCount,
            first.CompletedFixtureCount,
            first.FailedFixtureCount,
            first.CancelledFixtureCount,
            first.Result.Metrics.IdentityCount,
            first.Result.Metrics.FactBatchCount,
            first.Result.Metrics.FactCount,
            first.Result.Database.EvidenceCount,
            first.Result.Database.EdgeCount,
            first.ReverseQueryCount,
            first.Result.Metrics.BackpressureWaitCount +
            second.Result.Metrics.BackpressureWaitCount,
            first.ProviderSerializedFactBytes,
            first.AggregatorSerializedFactBytes,
            deterministicFullRebuild,
            schemaVersionRejected,
            coverageVersionRejected,
            hardPressurePreserved,
            oldActivePreserved,
            oldReaderPinned,
            fullRebuildActivated));
    }

    private static async Task<ProviderGoldenExecution> ExecuteProviderGoldenAsync(
        ContractTestContext context,
        string scenario)
    {
#if !RESDB_PROVIDER_VALIDATION_HARNESS
        throw new InvalidOperationException(
            "Provider Golden validation requires the validation harness build.");
#else
        YamlProvider.GoldenCorpusDefinitions.Validate();
        var fixtures = YamlProvider.GoldenCorpusDefinitions.Fixtures;
        var identities = CreateProviderGoldenIdentities();
        var limits = new AggregatorLimits(
            ChannelCapacity: 1,
            MaximumOpenAttempts: 1,
            new FactBatchLimits(1, 64 * 1024),
            new TargetCatalogBatchLimits(16, MaximumTargetCatalogBytes),
            ArtificialMessageDelayMilliseconds: 2);
        var providerLimits = new YamlProvider.FactBatchLimits(1, 64 * 1024);
        var databasePath = context.CreateDatabasePath(scenario);
        long providerSerializedFactBytes = 0;
        long aggregatorSerializedFactBytes = 0;
        AggregatorRunResult result;
        await using (var aggregator = new SingleWriterFactAggregator(databasePath, limits))
        {
            foreach (var identity in identities)
            {
                await aggregator.PublishAsync(new AssetIdentityAccepted(identity))
                    .ConfigureAwait(false);
            }

            foreach (var fixture in fixtures)
            {
                using var cancellation = new CancellationTokenSource();
                var bridge = new ProviderAttemptAggregatorBridge(
                    aggregator,
                    limits.FactBatchLimits);
                void Accept(YamlProvider.ProviderFileMessage message)
                {
                    bridge.Accept(message);
                    if (fixture.CancelAfterFirstBatch &&
                        message is YamlProvider.FactBatchProduced)
                    {
                        cancellation.Cancel();
                    }
                }

                using var reader = new StringReader(fixture.Content);
                var providerResult = new YamlProvider.UnityYamlReferenceProvider().Execute(
                    reader,
                    scenario + "-" + fixture.Name,
                    fixture.SourcePath,
                    fixture.SourceGuid,
                    providerLimits,
                    Accept,
                    diagnosticSink: null,
                    cancellation.Token);
                var expectsSuccess =
                    fixture.ExpectedTerminal == YamlProvider.GoldenTerminalOutcome.Completed;
                Require(
                    providerResult.Success == expectsSuccess &&
                    providerResult.FailureCode == fixture.ExpectedFailureCode &&
                    bridge.IsTerminal,
                    "Golden Provider terminal did not survive the Aggregator bridge.");
                providerSerializedFactBytes = checked(
                    providerSerializedFactBytes + bridge.ProviderSerializedFactBytes);
                aggregatorSerializedFactBytes = checked(
                    aggregatorSerializedFactBytes + bridge.AggregatorSerializedFactBytes);
            }

            await aggregator.PublishAsync(new CandidateCatalogCompleted(
                identities.Count,
                TargetCatalogBatchCount: 0,
                TargetCatalogEntryCount: 0,
                SerializedTargetCatalogBytes: 0)).ConfigureAwait(false);
            result = await aggregator.CompleteAsync().ConfigureAwait(false);
        }

        context.Record(scenario, result);
        var completedFixtures = fixtures.Count(value =>
            value.ExpectedTerminal == YamlProvider.GoldenTerminalOutcome.Completed);
        var failedFixtures = fixtures.Count(value =>
            value.ExpectedTerminal == YamlProvider.GoldenTerminalOutcome.Failed);
        var cancelledFixtures = fixtures.Count(value =>
            value.ExpectedTerminal == YamlProvider.GoldenTerminalOutcome.Cancelled);
        var expectedFacts = fixtures
            .Where(value => value.ExpectedTerminal == YamlProvider.GoldenTerminalOutcome.Completed)
            .SelectMany(value => value.ExpectedFacts)
            .ToArray();
        var expectedEdges = expectedFacts
            .Select(value =>
                value.SourceGuid + "|" + value.TargetGuid + "|" +
                ProviderRelationText(value.Relation))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
        var actualEdges = result.Database.Edges
            .Select(value => value.SourceGuid + "|" + value.TargetGuid + "|" + value.Relation)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();

        Require(result.Database.CandidateStatus == "valid_degraded",
            "Golden failed/cancelled files did not produce explicit degraded coverage.");
        Require(
            result.Metrics.IdentityCount == identities.Count &&
            result.Database.AssetCount == identities.Count &&
            result.Database.AttemptCount == fixtures.Count &&
            result.Database.CompletedAttemptCount == completedFixtures &&
            result.Database.FailedAttemptCount == failedFixtures &&
            result.Database.CancelledAttemptCount == cancelledFixtures,
            "Provider lifecycle counts changed across the Aggregator bridge.");
        Require(
            result.Metrics.FactCount == expectedFacts.Length +
            fixtures.Sum(value => value.ExpectedProvisionalFactCount) &&
            result.Database.EvidenceCount == expectedFacts.Length &&
            result.Database.ProvisionalFactCount == 0 &&
            actualEdges.SequenceEqual(expectedEdges, StringComparer.Ordinal),
            "Provider facts, rollback, evidence, or deduplicated edges changed in SQLite.");
        Require(
            result.Metrics.SerializedFactBytes == aggregatorSerializedFactBytes &&
            result.Metrics.MaximumOpenAttempts == 1 &&
            result.Metrics.BackpressureWaitCount > 0 &&
            result.Metrics.WriterConnectionCount == 1 &&
            result.Metrics.MaximumConcurrentWriterOperations == 1,
            "Provider integration bypassed the bounded single-writer path.");
        Require(result.Database.Evidence.All(value => value.TargetState == "project_target"),
            "Aggregator did not resolve Provider targets from the complete identity view.");

        var assetsByGuid = result.Database.Assets.ToDictionary(
            value => value.Guid,
            value => value.SourcePath,
            StringComparer.Ordinal);
        foreach (var query in YamlProvider.GoldenCorpusDefinitions.ReverseQueries)
        {
            var actualSources = result.Database.Edges
                .Where(value => value.TargetGuid == query.TargetGuid)
                .Select(value => assetsByGuid[value.SourceGuid])
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            var expectedSources = query.ExpectedSourcePaths
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            Require(actualSources.SequenceEqual(expectedSources, StringComparer.Ordinal),
                "A required reverse query changed after Provider-to-SQLite integration: " +
                query.Name);
        }

        return new ProviderGoldenExecution(
            result,
            fixtures.Count,
            completedFixtures,
            failedFixtures,
            cancelledFixtures,
            YamlProvider.GoldenCorpusDefinitions.ReverseQueries.Count,
            providerSerializedFactBytes,
            aggregatorSerializedFactBytes);
#endif
    }

    private static async Task<bool> VerifyHardPressurePreservesActiveAsync(
        ContractTestContext context,
        ImmutableGenerationPublisher publisher,
        PublishedGeneration oldPublished,
        string oldPointerSha256,
        SqliteConnection oldReader,
        long oldAssetCount)
    {
#if !RESDB_PROVIDER_VALIDATION_HARNESS
        throw new InvalidOperationException(
            "Provider Golden validation requires the validation harness build.");
#else
        var fixture = YamlProvider.GoldenCorpusDefinitions.Fixtures.Single(value =>
            value.Name == "reviewed_material");
        var identity = CreateProviderGoldenIdentities().Single(value =>
            value.Guid == fixture.SourceGuid);
        var limits = new AggregatorLimits(
            ChannelCapacity: 1,
            MaximumOpenAttempts: 1,
            new FactBatchLimits(1, 64 * 1024),
            new TargetCatalogBatchLimits(16, MaximumTargetCatalogBytes),
            ArtificialMessageDelayMilliseconds: 250);
        var databasePath = context.CreateDatabasePath("provider-hard-pressure-candidate");
        await using (var aggregator = new SingleWriterFactAggregator(databasePath, limits))
        using (var hardPressure = new CancellationTokenSource())
        {
            await aggregator.PublishAsync(new AssetIdentityAccepted(identity))
                .ConfigureAwait(false);
            var bridge = new ProviderAttemptAggregatorBridge(
                aggregator,
                limits.FactBatchLimits,
                hardPressure.Token);
            var started = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var providerTask = Task.Run(() =>
            {
                using var reader = new StringReader(fixture.Content);
                return new YamlProvider.UnityYamlReferenceProvider().Execute(
                    reader,
                    "provider-hard-pressure",
                    fixture.SourcePath,
                    fixture.SourceGuid,
                    new YamlProvider.FactBatchLimits(1, 64 * 1024),
                    message =>
                    {
                        bridge.Accept(message);
                        if (message is YamlProvider.FileStarted)
                        {
                            started.TrySetResult(true);
                        }
                    },
                    diagnosticSink: null,
                    CancellationToken.None);
            });

            hardPressure.CancelAfter(TimeSpan.FromSeconds(4));
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            await WaitForAsync(
                () => aggregator.CurrentBackpressureWaitCount > 0,
                TimeSpan.FromSeconds(5),
                "Provider did not encounter the bounded Aggregator queue pressure.")
                .ConfigureAwait(false);
            hardPressure.Cancel();
            await RequireThrowsAsync<OperationCanceledException>(async () =>
                await providerTask.ConfigureAwait(false)).ConfigureAwait(false);
        }

        RequireThrows<InvalidDataException>(() => AggregatorDatabase.Inspect(databasePath));
        var preserved =
            publisher.ReadActive()?.Generation == oldPublished.Generation &&
            HashFile(oldPublished.ActivePointerPath) == oldPointerSha256 &&
            ScalarLong(oldReader, "SELECT count(*) FROM assets;") == oldAssetCount;
        Require(preserved,
            "Hard-pressure cancellation exposed its candidate or disrupted the old reader.");
        return preserved;
#endif
    }

    private static IReadOnlyList<AssetIdentityInput> CreateProviderGoldenIdentities()
    {
#if !RESDB_PROVIDER_VALIDATION_HARNESS
        throw new InvalidOperationException(
            "Provider Golden validation requires the validation harness build.");
#else
        var identities = new List<AssetIdentityInput>();
        foreach (var fixture in YamlProvider.GoldenCorpusDefinitions.Fixtures)
        {
            identities.Add(new AssetIdentityInput(
                fixture.SourceGuid,
                fixture.SourcePath,
                fixture.ResourceClass,
                AssetNodeKind.Structured,
                OutgoingCoverageKind.Structured,
                HashUtf8("meta:" + fixture.SourceGuid + "\n"),
                HashUtf8(fixture.Content),
                SourceEvidenceKinds.ContentSha256V1,
                HashUtf8(fixture.Content),
                Encoding.UTF8.GetByteCount(fixture.Content)));
        }

        foreach (var target in YamlProvider.GoldenCorpusDefinitions.Targets)
        {
            var route = YamlProvider.UnityYamlExtensionRegistry.Select(target.LogicalPath);
            var nodeKind = route.NodeKind switch
            {
                YamlProvider.AssetNodeKind.CodeTarget => AssetNodeKind.IdentityOnly,
                YamlProvider.AssetNodeKind.Opaque => AssetNodeKind.Opaque,
                _ => throw new InvalidOperationException(
                    "Golden target unexpectedly routed to a structured Provider.")
            };
            var outgoingCoverage = nodeKind == AssetNodeKind.IdentityOnly
                ? OutgoingCoverageKind.IdentityOnly
                : OutgoingCoverageKind.Opaque;
            identities.Add(new AssetIdentityInput(
                target.Guid,
                target.LogicalPath,
                target.ResourceClass,
                nodeKind,
                outgoingCoverage,
                HashUtf8("meta:" + target.Guid + "\n"),
                HashBytes(target.Content),
                SourceEvidenceKinds.ContentSha256V1,
                HashBytes(target.Content),
                target.Content.LongLength));
        }

        return identities
            .OrderBy(value => value.SourcePath, StringComparer.Ordinal)
            .ToArray();
#endif
    }

    private static bool RejectIncompatibleBaseline(
        ContractTestContext context,
        string scenario,
        string baselinePath,
        string logicalContentSha256)
    {
        var exception = RequireThrows<AggregatorContractException>(() =>
        {
            var aggregator = new SingleWriterFactAggregator(
                context.CreateDatabasePath(scenario),
                DefaultLimits(),
                new BaselineGenerationInput(baselinePath, logicalContentSha256));
            aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult();
        });
        return exception.Code == "baseline_attach_failure";
    }

    private static void MutateSqlite(string path, string sql)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWrite,
            Cache = SqliteCacheMode.Private,
            Pooling = false
        }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static string ProviderRelationText(YamlProvider.ReferenceRelation relation)
    {
        return relation switch
        {
            YamlProvider.ReferenceRelation.MaterialShader => "material_shader",
            YamlProvider.ReferenceRelation.ComponentScript => "component_script",
            YamlProvider.ReferenceRelation.PrefabSource => "prefab_source",
            YamlProvider.ReferenceRelation.MetaExternalObject => "meta_external_object",
            YamlProvider.ReferenceRelation.SerializedReference => "serialized_reference",
            _ => throw new InvalidOperationException("Unsupported Golden Provider relation.")
        };
    }

    private static string HashUtf8(string value)
    {
        return HashBytes(Encoding.UTF8.GetBytes(value));
    }

    private static string HashBytes(byte[] value)
    {
        return Convert.ToHexString(SHA256.HashData(value)).ToLowerInvariant();
    }

    private static async Task ImmutableGenerationPublicationAsync(
        ContractTestContext context)
    {
        const string oldGeneration = "11111111-1111-4111-8111-111111111111";
        const string newGeneration = "22222222-2222-4222-8222-222222222222";
        var oldIdentity = CreateIdentity(
            500,
            "Assets/Published-A.png",
            AssetNodeKind.Opaque,
            OutgoingCoverageKind.Opaque);
        var newIdentity = CreateIdentity(
            501,
            "Assets/Published-B.png",
            AssetNodeKind.Opaque,
            OutgoingCoverageKind.Opaque);
        var oldCandidate = await ExecuteSuccessfulAsync(
            context,
            "publication-old-candidate",
            DefaultLimits(),
            new AggregatorMessage[]
            {
                new AssetIdentityAccepted(oldIdentity)
            }).ConfigureAwait(false);
        var newCandidate = await ExecuteSuccessfulAsync(
            context,
            "publication-new-candidate",
            DefaultLimits(),
            new AggregatorMessage[]
            {
                new AssetIdentityAccepted(oldIdentity),
                new AssetIdentityAccepted(newIdentity)
            }).ConfigureAwait(false);

        var crashWindows = new List<PublicationCrashWindowObservation>();
        foreach (var point in Enum.GetValues<PublicationFailurePoint>())
        {
            var publicationRoot = context.CreatePublicationRoot(
                "crash-" + point.ToString().ToLowerInvariant());
            var publisher = new ImmutableGenerationPublisher(context.RunRoot, publicationRoot);
            var oldPublished = publisher.Publish(oldCandidate, oldGeneration);
            var oldPointerSha256 = HashFile(oldPublished.ActivePointerPath);
            using var oldReader = OpenReadOnlySqlite(oldPublished.DatabasePath);
            Require(ScalarLong(oldReader, "SELECT count(*) FROM assets;") == 1,
                "Old generation did not contain its expected identity.");

            var injectedPublisher = new ImmutableGenerationPublisher(
                context.RunRoot,
                publicationRoot,
                new ThrowAtPublicationPoint(point));
            var injected = RequireThrows<InjectedPublicationException>(() =>
                injectedPublisher.Publish(newCandidate, newGeneration));
            Require(injected.Point == point,
                "Publication failure injector stopped at another crash window.");
            var selectedAfterFailure = publisher.ReadActive();
            var oldActivePreserved = selectedAfterFailure?.Generation == oldGeneration &&
                HashFile(oldPublished.ActivePointerPath) == oldPointerSha256;
            var oldReaderPinned = ScalarLong(oldReader, "SELECT count(*) FROM assets;") == 1;
            var finalDirectory = Path.Combine(
                publicationRoot,
                "generations",
                newGeneration);
            var finalPresent = Directory.Exists(finalDirectory);
            var expectedFinalPresent = point is
                PublicationFailurePoint.AfterGenerationCommit or
                PublicationFailurePoint.AfterActivePointerTempWrite;
            Require(finalPresent == expectedFinalPresent && oldActivePreserved && oldReaderPinned,
                "Crash window exposed the candidate or disrupted the old generation.");

            var recovered = publisher.Publish(newCandidate, newGeneration);
            var selectedAfterRecovery = publisher.ReadActive();
            var recoveryActivated = selectedAfterRecovery?.Generation == newGeneration &&
                AggregatorDatabase.Inspect(recovered.DatabasePath).AssetCount == 2;
            var stagingPath = Path.Combine(publicationRoot, "staging");
            var stagingClean = !Directory.Exists(stagingPath) ||
                !Directory.EnumerateFileSystemEntries(stagingPath).Any();
            var pointerTempsClean = !Directory.EnumerateFiles(
                publicationRoot,
                "active-generation.json.tmp.*",
                SearchOption.TopDirectoryOnly).Any();
            Require(recovered.ReusedGeneration == expectedFinalPresent &&
                recoveryActivated && stagingClean && pointerTempsClean &&
                ScalarLong(oldReader, "SELECT count(*) FROM assets;") == 1,
                "Publication recovery did not converge without disturbing the old reader.");
            crashWindows.Add(new PublicationCrashWindowObservation(
                point.ToString(),
                finalPresent,
                oldActivePreserved,
                oldReaderPinned,
                recoveryActivated,
                stagingClean,
                pointerTempsClean));
        }

        var tamperRoot = context.CreatePublicationRoot("tampered-old-active");
        var tamperPublisher = new ImmutableGenerationPublisher(context.RunRoot, tamperRoot);
        var tamperedOld = tamperPublisher.Publish(oldCandidate, oldGeneration);
        var tamperPointerSha256 = HashFile(tamperedOld.ActivePointerPath);
        using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = tamperedOld.DatabasePath,
            Mode = SqliteOpenMode.ReadWrite,
            Cache = SqliteCacheMode.Private,
            Pooling = false
        }.ToString()))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                UPDATE assets SET source_path = 'Assets/Tampered.png'
                WHERE guid = $guid;
                """;
            command.Parameters.AddWithValue("$guid", oldIdentity.Guid);
            Require(command.ExecuteNonQuery() == 1,
                "Tampered-old fixture did not mutate its isolated generation.");
        }

        var tamperedError = RequireThrows<PublicationContractException>(() =>
            tamperPublisher.Publish(newCandidate, newGeneration));
        var tamperedOldRejected = tamperedError.Code == "publication_generation_invalid" &&
            HashFile(tamperedOld.ActivePointerPath) == tamperPointerSha256;
        Require(tamperedOldRejected,
            "Tampered old active generation did not block replacement without switching its pointer.");

        var collisionRoot = context.CreatePublicationRoot("generation-collision");
        var collisionPublisher = new ImmutableGenerationPublisher(context.RunRoot, collisionRoot);
        var collisionOld = collisionPublisher.Publish(oldCandidate, oldGeneration);
        var collisionPointerSha256 = HashFile(collisionOld.ActivePointerPath);
        var collisionError = RequireThrows<PublicationContractException>(() =>
            collisionPublisher.Publish(newCandidate, oldGeneration));
        var generationCollisionRejected =
            collisionError.Code == "publication_generation_collision" &&
            HashFile(collisionOld.ActivePointerPath) == collisionPointerSha256 &&
            collisionPublisher.ReadActive()?.Generation == oldGeneration;
        Require(generationCollisionRejected,
            "Generation ID collision replaced or invalidated the old active pointer.");

        var successfulRoot = context.CreatePublicationRoot("successful-replacement");
        var successfulPublisher = new ImmutableGenerationPublisher(context.RunRoot, successfulRoot);
        successfulPublisher.Publish(oldCandidate, oldGeneration);
        var successful = successfulPublisher.Publish(newCandidate, newGeneration);
        context.RecordPublication(new PublicationObservation(
            oldGeneration,
            newGeneration,
            crashWindows,
            tamperedOldRejected,
            generationCollisionRejected,
            new FileInfo(successful.ActivePointerPath).Length,
            successful.DatabaseBytes));
    }

    private static async Task BoundedChannelAppliesBackpressureAsync(
        ContractTestContext context)
    {
        const int identityCount = 24;
        var messages = Enumerable.Range(0, identityCount)
            .Select(index => (AggregatorMessage)new AssetIdentityAccepted(
                CreateIdentity(
                    300 + index,
                    $"Assets/Opaque-{index.ToString(CultureInfo.InvariantCulture)}.png",
                    AssetNodeKind.Opaque,
                    OutgoingCoverageKind.Opaque)))
            .ToArray();
        var result = await ExecuteSuccessfulAsync(
            context,
            "bounded-backpressure",
            DefaultLimits(channelCapacity: 1, delayMilliseconds: 8),
            messages).ConfigureAwait(false);

        Require(result.Metrics.ChannelCapacity == 1, "Fixture used the wrong channel capacity.");
        Require(result.Metrics.QueueHighWater == 1, "Bounded queue exceeded or missed capacity.");
        Require(result.Metrics.BackpressureWaitCount > 0, "Producer never observed backpressure.");
        Require(
            result.Metrics.PublishedMessageCount == identityCount + 1 &&
            result.Metrics.ProcessedMessageCount == identityCount + 1 &&
            result.Metrics.IdentityCount == identityCount,
            "Backpressure lost messages.");
    }

    private static async Task BoundedTransactionBatchingAsync(
        ContractTestContext context)
    {
        var identities = Enumerable.Range(0, 12)
            .Select(index => CreateIdentity(
                400 + index,
                $"Assets/Transaction-{index.ToString(CultureInfo.InvariantCulture)}.asset",
                AssetNodeKind.Opaque,
                OutgoingCoverageKind.Opaque))
            .ToArray();
        var identityMessages = identities
            .Select(value => (AggregatorMessage)new AssetIdentityAccepted(value))
            .Append(new CandidateCatalogCompleted(
                identities.Length,
                TargetCatalogBatchCount: 0,
                TargetCatalogEntryCount: 0,
                SerializedTargetCatalogBytes: 0))
            .ToArray();
        var unbatched = await ExecuteQueuedSuccessfulAsync(
            context,
            "transaction-unbatched",
            DefaultLimits(channelCapacity: 16),
            identityMessages,
            new AggregatorTransactionBatchPolicy(
                MaximumOperationCount: 1,
                AggregatorTransactionBatchPolicy.HardMaximumWorkBytes))
            .ConfigureAwait(false);
        var bounded = await ExecuteQueuedSuccessfulAsync(
            context,
            "transaction-operation-bound",
            DefaultLimits(channelCapacity: 16),
            identityMessages,
            new AggregatorTransactionBatchPolicy(
                MaximumOperationCount: 4,
                AggregatorTransactionBatchPolicy.HardMaximumWorkBytes))
            .ConfigureAwait(false);
        Require(
            unbatched.Metrics.WriterOperationCount == bounded.Metrics.WriterOperationCount &&
            unbatched.Metrics.WriterOperationCount == identities.Length + 1 &&
            unbatched.Metrics.TransactionCount == 16 &&
            bounded.Metrics.TransactionCount == 7 &&
            bounded.Metrics.CommitCount == bounded.Metrics.TransactionCount &&
            bounded.Metrics.TransactionCount < bounded.Metrics.WriterOperationCount,
            "Bounded operation batches did not reduce physical SQLite transactions without hiding logical operations.");
        RequireEquivalentLogicalContent(
            unbatched.Database,
            bounded.Database,
            "Operation-bounded transactions changed logical staging content.");

        var structured = CreateIdentity(430, "Assets/Transaction-Bytes.asset");
        var firstBatch = FactBatchInput.Create(
            0,
            new[] { CreateFact(structured, GuidFor(431), 10, "Root.first") });
        var secondBatch = FactBatchInput.Create(
            1,
            new[] { CreateFact(structured, GuidFor(432), 11, "Root.second") });
        var maximumBatchBytes = Math.Max(
            firstBatch.SerializedByteCount,
            secondBatch.SerializedByteCount);
        var byteLimits = new AggregatorLimits(
            ChannelCapacity: 8,
            MaximumOpenAttempts: 2,
            new FactBatchLimits(1, maximumBatchBytes),
            new TargetCatalogBatchLimits(1, 2));
        var byteMessages = new AggregatorMessage[]
        {
            new AssetIdentityAccepted(structured),
            Started("transaction-bytes", structured),
            new FactBatchProduced("transaction-bytes", structured.SourcePath, firstBatch),
            new FactBatchProduced("transaction-bytes", structured.SourcePath, secondBatch),
            Completed("transaction-bytes", structured.SourcePath, firstBatch, secondBatch),
            new CandidateCatalogCompleted(1, 0, 0, 0)
        };
        var byteUnbounded = await ExecuteQueuedSuccessfulAsync(
            context,
            "transaction-byte-unbounded",
            byteLimits,
            byteMessages,
            new AggregatorTransactionBatchPolicy(
                MaximumOperationCount: 16,
                AggregatorTransactionBatchPolicy.HardMaximumWorkBytes))
            .ConfigureAwait(false);
        var byteBounded = await ExecuteQueuedSuccessfulAsync(
            context,
            "transaction-byte-bound",
            byteLimits,
            byteMessages,
            new AggregatorTransactionBatchPolicy(
                MaximumOperationCount: 16,
                MaximumWorkBytes: maximumBatchBytes))
            .ConfigureAwait(false);
        Require(
            byteUnbounded.Metrics.TransactionCount == 5 &&
            byteBounded.Metrics.TransactionCount == 6 &&
            byteBounded.Metrics.CommitCount == byteBounded.Metrics.TransactionCount &&
            byteUnbounded.Metrics.WriterOperationCount ==
                byteBounded.Metrics.WriterOperationCount,
            "Serialized work bytes did not force the deterministic transaction boundary.");
        RequireEquivalentLogicalContent(
            byteUnbounded.Database,
            byteBounded.Database,
            "Byte-bounded transactions changed attempt, evidence, edge, or digest semantics.");

        var firstCommit = new TaskCompletionSource<int>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var emptyQueuePath = context.CreateDatabasePath("transaction-empty-queue");
        AggregatorRunResult emptyQueueResult;
        await using (var aggregator = new SingleWriterFactAggregator(
            emptyQueuePath,
            DefaultLimits(channelCapacity: 2),
            transactionBatchCommitted: messageCount =>
                firstCommit.TrySetResult(messageCount)))
        {
            await aggregator.PublishAsync(new AssetIdentityAccepted(identities[0]))
                .ConfigureAwait(false);
            var firstCommittedMessageCount = await firstCommit.Task
                .WaitAsync(TimeSpan.FromSeconds(5))
                .ConfigureAwait(false);
            Require(firstCommittedMessageCount == 1,
                "The writer waited for another message after its queue became empty.");
            await aggregator.PublishAsync(new AssetIdentityAccepted(identities[1]))
                .ConfigureAwait(false);
            await aggregator.PublishAsync(new CandidateCatalogCompleted(2, 0, 0, 0))
                .ConfigureAwait(false);
            emptyQueueResult = await aggregator.CompleteAsync().ConfigureAwait(false);
        }

        context.Record("transaction-empty-queue", emptyQueueResult);
        Require(
            emptyQueueResult.Database.AssetCount == 2 &&
            emptyQueueResult.Metrics.TransactionCount == 6 &&
            emptyQueueResult.Metrics.CommitCount == 6,
            "An empty queue delayed or lost an already available transaction batch.");

        const string oldGeneration = "71717171-7171-4717-8717-717171717171";
        var publisher = new ImmutableGenerationPublisher(
            context.RunRoot,
            context.CreatePublicationRoot("transaction-rollback"));
        var oldPublished = publisher.Publish(bounded, oldGeneration);
        var oldPointerSha256 = HashFile(oldPublished.ActivePointerPath);
        using var oldReader = OpenReadOnlySqlite(oldPublished.DatabasePath);

        var duplicate = CreateIdentity(
            450,
            "Assets/Transaction-Duplicate.asset",
            AssetNodeKind.Opaque,
            OutgoingCoverageKind.Opaque);
        var failurePath = context.CreateDatabasePath("transaction-batch-failure");
        var failureGate = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var failedAggregator = new SingleWriterFactAggregator(
            failurePath,
            DefaultLimits(channelCapacity: 4),
            transactionBatchPolicy: new AggregatorTransactionBatchPolicy(
                MaximumOperationCount: 4,
                AggregatorTransactionBatchPolicy.HardMaximumWorkBytes),
            writerStartGate: failureGate.Task);
        var failureBefore = failedAggregator.CaptureMetrics();
        await failedAggregator.PublishAsync(new AssetIdentityAccepted(duplicate))
            .ConfigureAwait(false);
        await failedAggregator.PublishAsync(new AssetIdentityAccepted(duplicate))
            .ConfigureAwait(false);
        var failedCompletion = failedAggregator.CompleteAsync();
        failureGate.SetResult();
        var failure = await RequireThrowsAsync<AggregatorContractException>(
            async () => await failedCompletion.ConfigureAwait(false)).ConfigureAwait(false);
        var failureAfter = failedAggregator.CaptureMetrics();
        await failedAggregator.DisposeAsync().ConfigureAwait(false);
        Require(
            failure.Code == "sqlite_constraint_failure" &&
            failureAfter.TransactionCount == 1 && failureAfter.CommitCount == 0 &&
            failureAfter.WriterOperationCount == 1 && failureAfter.IdentityCount == 1,
            "A failed transaction batch committed rows or hid successfully executed logical work.");
        RequireMetricsMonotonic(failureBefore, failureAfter, "failed transaction batch");
        RequireRolledBackAndReleased(failurePath);

        var cancellationPath = context.CreateDatabasePath("transaction-batch-cancelled");
        var cancellationGate = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancellation = new CancellationTokenSource();
        var cancelledAggregator = new SingleWriterFactAggregator(
            cancellationPath,
            DefaultLimits(channelCapacity: 4),
            cancellationToken: cancellation.Token,
            transactionBatchPolicy: new AggregatorTransactionBatchPolicy(
                MaximumOperationCount: 4,
                AggregatorTransactionBatchPolicy.HardMaximumWorkBytes),
            writerStartGate: cancellationGate.Task,
            batchMessageProcessed: index =>
            {
                if (index == 1)
                {
                    cancellation.Cancel();
                }
            });
        var cancellationBefore = cancelledAggregator.CaptureMetrics();
        await cancelledAggregator.PublishAsync(new AssetIdentityAccepted(identities[2]))
            .ConfigureAwait(false);
        await cancelledAggregator.PublishAsync(new AssetIdentityAccepted(identities[3]))
            .ConfigureAwait(false);
        var cancelledCompletion = cancelledAggregator.CompleteAsync();
        cancellationGate.SetResult();
        await RequireThrowsAsync<OperationCanceledException>(
            async () => await cancelledCompletion.ConfigureAwait(false)).ConfigureAwait(false);
        var cancellationAfter = cancelledAggregator.CaptureMetrics();
        await cancelledAggregator.DisposeAsync().ConfigureAwait(false);
        Require(
            cancellationAfter.TransactionCount == 1 &&
            cancellationAfter.CommitCount == 0 &&
            cancellationAfter.WriterOperationCount == 1 &&
            cancellationAfter.IdentityCount == 1,
            "Cancellation committed or concealed the in-flight transaction batch.");
        RequireMetricsMonotonic(
            cancellationBefore,
            cancellationAfter,
            "cancelled transaction batch");
        RequireRolledBackAndReleased(cancellationPath);
        Require(
            publisher.ReadActive()?.Generation == oldGeneration &&
            HashFile(oldPublished.ActivePointerPath) == oldPointerSha256 &&
            ScalarLong(oldReader, "SELECT count(*) FROM assets;") == identities.Length,
            "Batch failure or cancellation changed the old active generation or reader.");
    }

    private static async Task RunningMetricsSnapshotIsMonotonicAsync(
        ContractTestContext context)
    {
        var identity = CreateIdentity(340, "Assets/Running-Metrics.asset");
        var fact = CreateFact(identity, GuidFor(341), 12, "Root.reference");
        var batch = FactBatchInput.Create(0, new[] { fact });
        await using var aggregator = new SingleWriterFactAggregator(
            context.CreateDatabasePath("running-metrics"),
            DefaultLimits(channelCapacity: 2, delayMilliseconds: 1));
        var snapshots = new List<AggregatorRuntimeMetrics> { aggregator.CaptureMetrics() };

        var messages = new AggregatorMessage[]
        {
            new AssetIdentityAccepted(identity),
            Started("running-metrics", identity),
            new FactBatchProduced("running-metrics", identity.SourcePath, batch),
            Completed("running-metrics", identity.SourcePath, batch)
        };
        for (var index = 0; index < messages.Length; index++)
        {
            await aggregator.PublishAsync(messages[index]).ConfigureAwait(false);
            var expected = index + 1;
            await WaitForAsync(
                () => aggregator.CaptureMetrics().ProcessedMessageCount >= expected,
                TimeSpan.FromSeconds(5),
                "Aggregator running metrics did not observe a processed message.")
                .ConfigureAwait(false);
            snapshots.Add(aggregator.CaptureMetrics());
        }

        await aggregator.PublishAsync(new CandidateCatalogCompleted(
            IdentityCount: 1,
            TargetCatalogBatchCount: 0,
            TargetCatalogEntryCount: 0,
            SerializedTargetCatalogBytes: 0)).ConfigureAwait(false);
        var result = await aggregator.CompleteAsync().ConfigureAwait(false);
        snapshots.Add(aggregator.CaptureMetrics());

        for (var index = 1; index < snapshots.Count; index++)
        {
            var before = snapshots[index - 1];
            var after = snapshots[index];
            Require(
                after.PublishedMessageCount >= before.PublishedMessageCount &&
                after.ProcessedMessageCount >= before.ProcessedMessageCount &&
                after.IdentityCount >= before.IdentityCount &&
                after.StartedAttemptCount >= before.StartedAttemptCount &&
                after.FactCount >= before.FactCount &&
                after.QueueHighWater >= before.QueueHighWater &&
                after.BackpressureWaitCount >= before.BackpressureWaitCount &&
                after.WriterOperationCount >= before.WriterOperationCount &&
                after.WriterOperationMicroseconds >= before.WriterOperationMicroseconds &&
                after.TransactionCount >= before.TransactionCount &&
                after.CommitCount >= before.CommitCount,
                "Aggregator running metrics regressed between snapshots.");
        }

        var terminal = snapshots[^1];
        Require(
            terminal.IdentityCount == 1 && terminal.StartedAttemptCount == 1 &&
            terminal.FactCount == 1 && terminal.WriterLoopCount == 1 &&
            terminal.WriterConnectionCount == 1 && terminal.WriterOperationCount >= 5 &&
            terminal.TransactionCount == 8 &&
            terminal.CommitCount == terminal.TransactionCount &&
            result.Metrics.WriterOperationCount == terminal.WriterOperationCount &&
            result.Metrics.WriterOperationMicroseconds == terminal.WriterOperationMicroseconds &&
            result.Metrics.TransactionCount == terminal.TransactionCount &&
            result.Metrics.CommitCount == terminal.CommitCount,
            "Aggregator terminal metrics diverged from the last running snapshot.");

        using var failedDatabase = new AggregatorDatabase(
            context.CreateDatabasePath("running-metrics-autocommit-failure"));
        Require(
            failedDatabase.TransactionCount == 0 && failedDatabase.CommitCount == 0,
            "Aggregator initialization leaked into runtime transaction metrics.");
        failedDatabase.AcceptIdentity(identity);
        Require(
            failedDatabase.TransactionCount == 1 && failedDatabase.CommitCount == 1,
            "Successful identity autocommit did not publish one transaction and commit.");
        var failure = RequireThrows<AggregatorContractException>(
            () => failedDatabase.AcceptIdentity(identity));
        Require(
            failure.Code == "sqlite_constraint_failure" &&
            failedDatabase.TransactionCount == 2 && failedDatabase.CommitCount == 1,
            "Failed autocommit did not retain its transaction boundary or falsely reported a commit.");
    }

    private static async Task OpenAttemptLimitFailsClosedAsync(
        ContractTestContext context)
    {
        var firstIdentity = CreateIdentity(8, "Assets/OpenA.asset");
        var secondIdentity = CreateIdentity(9, "Assets/OpenB.asset");
        await ExpectFailClosedAsync(
            context,
            "open-attempt-limit",
            DefaultLimits(maximumOpenAttempts: 1),
            "open_attempt_limit",
            new AggregatorMessage[]
            {
                new AssetIdentityAccepted(firstIdentity),
                new AssetIdentityAccepted(secondIdentity),
                Started("open-a", firstIdentity),
                Started("open-b", secondIdentity)
            }).ConfigureAwait(false);
    }

    private static async Task MalformedLifecycleFailsClosedAsync(
        ContractTestContext context)
    {
        var identity = CreateIdentity(10, "Assets/Malformed.asset");
        var fact = CreateFact(identity, GuidFor(111), 10, "Root.reference");
        await ExpectFailClosedAsync(
            context,
            "unknown-attempt",
            DefaultLimits(),
            "unknown_attempt",
            new AggregatorMessage[]
            {
                new FactBatchProduced(
                    "missing",
                    identity.SourcePath,
                    FactBatchInput.Create(0, new[] { fact }))
            }).ConfigureAwait(false);

        await ExpectFailClosedAsync(
            context,
            "batch-sequence-gap",
            DefaultLimits(),
            "batch_sequence_mismatch",
            new AggregatorMessage[]
            {
                new AssetIdentityAccepted(identity),
                Started("sequence-gap", identity),
                new FactBatchProduced(
                    "sequence-gap",
                    identity.SourcePath,
                    FactBatchInput.Create(1, new[] { fact }))
            }).ConfigureAwait(false);

        await ExpectFailClosedAsync(
            context,
            "terminal-count-mismatch",
            DefaultLimits(),
            "completed_terminal_count_mismatch",
            new AggregatorMessage[]
            {
                new AssetIdentityAccepted(identity),
                Started("terminal-mismatch", identity),
                new ProviderFileCompleted(
                    "terminal-mismatch",
                    identity.SourcePath,
                    BatchCount: 1,
                    FactCount: 1,
                    SerializedFactBytes: 1)
            }).ConfigureAwait(false);

        await ExpectFailClosedAsync(
            context,
            "open-attempt-at-end",
            DefaultLimits(),
            "open_attempts_at_end",
            new AggregatorMessage[]
            {
                new AssetIdentityAccepted(identity),
                Started("left-open", identity)
            }).ConfigureAwait(false);

        await ExpectFailClosedAsync(
            context,
            "target-catalog-sequence-gap",
            DefaultLimits(),
            "target_catalog_sequence_mismatch",
            new AggregatorMessage[]
            {
                new TargetCatalogBatchAccepted(TargetCatalogBatchInput.Create(1, new[]
                {
                    new TargetCatalogEntryInput(GuidFor(204), TargetCatalogKind.ExcludedTarget)
                }))
            }).ConfigureAwait(false);

        var sealedIdentity = CreateIdentity(
            15,
            "Assets/Sealed.shader",
            AssetNodeKind.IdentityOnly,
            OutgoingCoverageKind.IdentityOnly);
        await ExpectFailClosedAsync(
            context,
            "candidate-catalog-missing-terminal",
            DefaultLimits(),
            "candidate_catalog_not_completed",
            new AggregatorMessage[]
            {
                new AssetIdentityAccepted(sealedIdentity)
            }).ConfigureAwait(false);
        await ExpectFailClosedAsync(
            context,
            "candidate-catalog-count-mismatch",
            DefaultLimits(),
            "candidate_catalog_count_mismatch",
            new AggregatorMessage[]
            {
                new AssetIdentityAccepted(sealedIdentity),
                new CandidateCatalogCompleted(2, 0, 0, 0)
            }).ConfigureAwait(false);
        await ExpectFailClosedAsync(
            context,
            "candidate-catalog-message-after-terminal",
            DefaultLimits(),
            "candidate_catalog_already_completed",
            new AggregatorMessage[]
            {
                new CandidateCatalogCompleted(0, 0, 0, 0),
                new AssetIdentityAccepted(sealedIdentity)
            }).ConfigureAwait(false);

        var overlapIdentity = CreateIdentity(
            14,
            "Assets/Overlap.shader",
            AssetNodeKind.IdentityOnly,
            OutgoingCoverageKind.IdentityOnly);
        var overlapBatch = TargetCatalogBatchInput.Create(0, new[]
        {
            new TargetCatalogEntryInput(
                overlapIdentity.Guid,
                TargetCatalogKind.ExcludedTarget)
        });
        await ExpectFailClosedAsync(
            context,
            "target-catalog-overlap",
            DefaultLimits(),
            "target_catalog_overlap",
            new AggregatorMessage[]
            {
                new AssetIdentityAccepted(overlapIdentity),
                new TargetCatalogBatchAccepted(overlapBatch),
                new CandidateCatalogCompleted(
                    1,
                    1,
                    1,
                    overlapBatch.SerializedByteCount)
            }).ConfigureAwait(false);
    }

    private static async Task SqliteSchemaAndIntegrityAsync(ContractTestContext context)
    {
        context.RequireProjectLocalTemp();
        var identity = CreateIdentity(
            11,
            "Assets/Identity.shader",
            AssetNodeKind.IdentityOnly,
            OutgoingCoverageKind.IdentityOnly);
        var result = await ExecuteSuccessfulAsync(
            context,
            "sqlite-schema",
            DefaultLimits(),
            new AggregatorMessage[] { new AssetIdentityAccepted(identity) }).ConfigureAwait(false);

        Require(result.Database.IntegrityResults.SequenceEqual(new[] { "ok" }),
            "SQLite integrity_check was not exactly ok.");
        Require(result.Database.DatabaseBytes > 0, "SQLite database file is empty.");
        Require(result.Database.WalBytes == 0 && result.Database.JournalBytes == 0,
            "Validated staging left WAL or rollback-journal sidecars.");

        SqliteRuntime.Initialize();
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = result.DatabasePath,
            Mode = SqliteOpenMode.ReadOnly,
            Cache = SqliteCacheMode.Private,
            Pooling = false
        }.ToString());
        connection.Open();
        Require(ScalarLong(connection, "PRAGMA application_id;") == AggregatorDatabase.ApplicationId,
            "SQLite application_id changed.");
        Require(ScalarLong(connection, "PRAGMA user_version;") == AggregatorDatabase.SchemaVersion,
            "SQLite user_version changed.");
        Require(ScalarText(
            connection,
            "SELECT schema_identity || '|' || fact_schema || '|' || coverage_schema || '|' || state || '|' || candidate_status FROM staging_metadata;") ==
            "external-fact-staging-v5|normalized-reference-v2|external-source-coverage-v1|validated|valid_complete",
            "Staging schema identity or validation state changed.");
        Require(ScalarLong(
            connection,
            "SELECT count(*) FROM sqlite_master WHERE type='table' AND sql LIKE '%STRICT%';") == 7,
            "Every staging table must be STRICT.");
        Require(ScalarLong(connection, "SELECT count(*) FROM pragma_foreign_key_check;") == 0,
            "SQLite foreign_key_check returned rows.");
    }

    private static async Task<AggregatorRunResult> RunDigestVariantAsync(
        ContractTestContext context,
        string scenario,
        string attemptId,
        AssetIdentityInput identity,
        IReadOnlyList<FactBatchInput> batches,
        IReadOnlyList<TargetCatalogBatchInput> targetCatalogBatches)
    {
        var messages = new List<AggregatorMessage>
        {
            new AssetIdentityAccepted(identity),
            Started(attemptId, identity)
        };
        messages.AddRange(batches.Select(
            batch => (AggregatorMessage)new FactBatchProduced(
                attemptId,
                identity.SourcePath,
                batch)));
        messages.AddRange(targetCatalogBatches.Select(
            batch => (AggregatorMessage)new TargetCatalogBatchAccepted(batch)));
        messages.Add(Completed(attemptId, identity.SourcePath, batches.ToArray()));
        return await ExecuteSuccessfulAsync(
            context,
            scenario,
            DefaultLimits(),
            messages).ConfigureAwait(false);
    }

    private static async Task PublishAttemptTailAsync(
        SingleWriterFactAggregator aggregator,
        string attemptId,
        string sourcePath,
        FactBatchInput batch)
    {
        await aggregator.PublishAsync(new FactBatchProduced(attemptId, sourcePath, batch));
        await aggregator.PublishAsync(Completed(attemptId, sourcePath, batch));
    }

    private static async Task<AggregatorRunResult> ExecuteSuccessfulAsync(
        ContractTestContext context,
        string scenario,
        AggregatorLimits limits,
        IEnumerable<AggregatorMessage> messages,
        BaselineGenerationInput? baseline = null)
    {
        var databasePath = context.CreateDatabasePath(scenario);
        var materializedMessages = messages.ToList();
        if (!materializedMessages.Any(value => value is CandidateCatalogCompleted))
        {
            materializedMessages.Add(CreateCandidateCatalogTerminal(materializedMessages));
        }

        AggregatorRunResult result;
        await using (var aggregator = new SingleWriterFactAggregator(databasePath, limits, baseline))
        {
            foreach (var message in materializedMessages)
            {
                await aggregator.PublishAsync(message).ConfigureAwait(false);
            }

            result = await aggregator.CompleteAsync().ConfigureAwait(false);
        }

        context.Record(scenario, result);
        Require(result.Metrics.WriterLoopCount == 1, "Run created more than one writer loop.");
        Require(result.Metrics.WriterConnectionCount == 1, "Run created more than one writer connection.");
        Require(result.Metrics.MaximumConcurrentWriterOperations == 1,
            "Run overlapped SQLite writer operations.");
        Require(result.Database.ProvisionalFactCount == 0,
            "Successful run retained provisional facts.");
        return result;
    }

    private static async Task<AggregatorRunResult> ExecuteQueuedSuccessfulAsync(
        ContractTestContext context,
        string scenario,
        AggregatorLimits limits,
        IReadOnlyList<AggregatorMessage> messages,
        AggregatorTransactionBatchPolicy transactionBatchPolicy)
    {
        var databasePath = context.CreateDatabasePath(scenario);
        var startGate = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        AggregatorRunResult result;
        await using (var aggregator = new SingleWriterFactAggregator(
            databasePath,
            limits,
            transactionBatchPolicy: transactionBatchPolicy,
            writerStartGate: startGate.Task))
        {
            foreach (var message in messages)
            {
                await aggregator.PublishAsync(message).ConfigureAwait(false);
            }

            var completion = aggregator.CompleteAsync();
            startGate.SetResult();
            result = await completion.ConfigureAwait(false);
        }

        context.Record(scenario, result);
        return result;
    }

    private static void RequireEquivalentLogicalContent(
        StagingDatabaseSnapshot first,
        StagingDatabaseSnapshot second,
        string message)
    {
        Require(
            first.CandidateStatus == second.CandidateStatus &&
            first.LogicalContentSha256 == second.LogicalContentSha256 &&
            first.Assets.SequenceEqual(second.Assets) &&
            first.Attempts.SequenceEqual(second.Attempts) &&
            first.Evidence.SequenceEqual(second.Evidence) &&
            first.Edges.SequenceEqual(second.Edges),
            message);
    }

    private static void RequireMetricsMonotonic(
        AggregatorRuntimeMetrics before,
        AggregatorRuntimeMetrics after,
        string scenario)
    {
        Require(
            after.PublishedMessageCount >= before.PublishedMessageCount &&
            after.ProcessedMessageCount >= before.ProcessedMessageCount &&
            after.IdentityCount >= before.IdentityCount &&
            after.StartedAttemptCount >= before.StartedAttemptCount &&
            after.FactCount >= before.FactCount &&
            after.QueueHighWater >= before.QueueHighWater &&
            after.BackpressureWaitCount >= before.BackpressureWaitCount &&
            after.WriterOperationCount >= before.WriterOperationCount &&
            after.WriterOperationMicroseconds >= before.WriterOperationMicroseconds &&
            after.TransactionCount >= before.TransactionCount &&
            after.CommitCount >= before.CommitCount &&
            after.CommitCount <= after.TransactionCount,
            scenario + " metrics were not monotonic and self-consistent.");
    }

    private static void RequireRolledBackAndReleased(string databasePath)
    {
        using (var connection = OpenReadOnlySqlite(databasePath))
        {
            Require(ScalarLong(connection, "SELECT count(*) FROM assets;") == 0,
                "Rolled-back transaction batch left durable asset rows.");
        }

        Require(
            !File.Exists(databasePath + "-wal") && !File.Exists(databasePath + "-journal"),
            "Rolled-back transaction batch left a SQLite sidecar.");
        using var exclusive = new FileStream(
            databasePath,
            FileMode.Open,
            FileAccess.ReadWrite,
            FileShare.None);
    }

    private static CandidateCatalogCompleted CreateCandidateCatalogTerminal(
        IReadOnlyList<AggregatorMessage> messages)
    {
        var catalogBatches = messages
            .OfType<TargetCatalogBatchAccepted>()
            .Select(value => value.Batch)
            .ToArray();
        return new CandidateCatalogCompleted(
            messages.LongCount(value => value is AssetIdentityAccepted),
            catalogBatches.Length,
            catalogBatches.Sum(value => (long)value.Entries.Count),
            catalogBatches.Sum(value => (long)value.SerializedByteCount));
    }

    private static async Task ExpectFailClosedAsync(
        ContractTestContext context,
        string scenario,
        AggregatorLimits limits,
        string expectedCode,
        IEnumerable<AggregatorMessage> messages)
    {
        var databasePath = context.CreateDatabasePath(scenario);
        AggregatorContractException exception;
        await using (var aggregator = new SingleWriterFactAggregator(databasePath, limits))
        {
            foreach (var message in messages)
            {
                await aggregator.PublishAsync(message).ConfigureAwait(false);
            }

            exception = await RequireThrowsAsync<AggregatorContractException>(
                async () => await aggregator.CompleteAsync().ConfigureAwait(false))
                .ConfigureAwait(false);
        }

        Require(exception.Code == expectedCode,
            $"Expected fail-closed code {expectedCode}; got {exception.Code}.");
        RequireThrows<InvalidDataException>(() => AggregatorDatabase.Inspect(databasePath));
    }

    private static AggregatorLimits DefaultLimits(
        int channelCapacity = 8,
        int maximumOpenAttempts = 8,
        int delayMilliseconds = 0)
    {
        return new AggregatorLimits(
            channelCapacity,
            maximumOpenAttempts,
            new FactBatchLimits(16, MaximumFactBytes),
            new TargetCatalogBatchLimits(16, MaximumTargetCatalogBytes),
            delayMilliseconds);
    }

    private static ProviderFileStarted Started(string attemptId, AssetIdentityInput identity)
    {
        return new ProviderFileStarted(
            attemptId,
            identity.SourcePath,
            identity.Guid,
            Provider,
            RegistryVersion);
    }

    private static ProviderFileCompleted Completed(
        string attemptId,
        string sourcePath,
        params FactBatchInput[] batches)
    {
        return new ProviderFileCompleted(
            attemptId,
            sourcePath,
            batches.Length,
            batches.Sum(value => value.Facts.Count),
            batches.Sum(value => (long)value.SerializedByteCount));
    }

    private static AssetIdentityInput CreateIdentity(
        int index,
        string sourcePath,
        AssetNodeKind nodeKind = AssetNodeKind.Structured,
        OutgoingCoverageKind outgoingCoverage = OutgoingCoverageKind.Structured,
        char metaHashCharacter = 'a',
        char sourceHashCharacter = 'b')
    {
        return new AssetIdentityInput(
            GuidFor(index),
            sourcePath,
            Path.GetExtension(sourcePath).TrimStart('.'),
            nodeKind,
            outgoingCoverage,
            new string(metaHashCharacter, 64),
            new string(sourceHashCharacter, 64),
            SourceEvidenceKinds.ContentSha256V1,
            new string(sourceHashCharacter, 64),
            sourceLength: index + 1L);
    }

    private static ReferenceFactInput CreateFact(
        AssetIdentityInput source,
        string targetGuid,
        long sourceLine,
        string fieldPath,
        ReferenceRelation relation = ReferenceRelation.SerializedReference,
        long? targetFileId = 4_800_000,
        MetaExternalObjectFirst? metaFirst = null)
    {
        return new ReferenceFactInput(
            source.Guid,
            targetGuid,
            relation,
            new ReferenceEvidenceInput(
                source.SourcePath,
                Provider,
                new SourceDocumentIdentity(0, 114, 1000 + sourceLine, false),
                fieldPath,
                sourceLine,
                3,
                targetFileId,
                3,
                metaFirst));
    }

    private static string GuidFor(int value)
    {
        if (value < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        return value.ToString("x32", CultureInfo.InvariantCulture);
    }

    private static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static SqliteConnection OpenReadOnlySqlite(string path)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
            Cache = SqliteCacheMode.Private,
            Pooling = false
        }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA query_only = ON;";
        command.ExecuteNonQuery();
        return connection;
    }

    private static IReadOnlyList<ContractAnomaly> ClassifyAnomalies(
        IReadOnlyList<ContractFixtureResult> fixtures,
        IReadOnlyList<AggregatorRunObservation> runs,
        IReadOnlyList<PublicationObservation> publications,
        IReadOnlyList<ProviderIntegrationObservation> providerIntegrations)
    {
        var anomalies = new List<ContractAnomaly>();
        foreach (var fixture in fixtures.Where(value => !value.Passed))
        {
            anomalies.Add(new ContractAnomaly(
                "hard_failure",
                "contract_fixture_failed",
                fixture.Name,
                fixture.Difference ?? "Contract fixture failed."));
        }

        foreach (var run in runs)
        {
            if (run.Metrics.WriterLoopCount != 1 || run.Metrics.WriterConnectionCount != 1 ||
                run.Metrics.BaselineReaderConnectionCount is < 0 or > 1 ||
                run.Metrics.MaximumConcurrentWriterOperations != 1)
            {
                anomalies.Add(new ContractAnomaly(
                    "hard_failure",
                    "single_writer_invariant",
                    run.Scenario,
                    "A successful run violated its one-loop, one-writer, at-most-one-baseline-reader invariant."));
            }

            if (run.Metrics.QueueHighWater > run.Metrics.ChannelCapacity)
            {
                anomalies.Add(new ContractAnomaly(
                    "hard_failure",
                    "queue_capacity_exceeded",
                    run.Scenario,
                    "Observed queue occupancy exceeded configured capacity."));
            }

            if (run.Staging.ProvisionalFactCount != 0 ||
                !run.Staging.IntegrityResults.SequenceEqual(new[] { "ok" }))
            {
                anomalies.Add(new ContractAnomaly(
                    "hard_failure",
                    "validated_staging_invalid",
                    run.Scenario,
                    "Validated SQLite retained provisional facts or failed integrity_check."));
            }

            var resources = run.Metrics.Resources;
            if (resources.ElapsedMicroseconds > 30_000_000)
            {
                anomalies.Add(new ContractAnomaly(
                    "advisory_warning",
                    "contract_run_slow",
                    run.Scenario,
                    "A synthetic contract run exceeded the 30-second advisory threshold."));
            }

            if (resources.ManagedAllocatedBytes > 256L * 1024 * 1024)
            {
                anomalies.Add(new ContractAnomaly(
                    "advisory_warning",
                    "managed_allocation_high",
                    run.Scenario,
                    "A synthetic contract run allocated more than 256 MiB."));
            }

            if (run.Staging.DatabaseBytes + run.Staging.WalBytes + run.Staging.JournalBytes >
                64L * 1024 * 1024)
            {
                anomalies.Add(new ContractAnomaly(
                    "advisory_warning",
                    "sqlite_footprint_high",
                    run.Scenario,
                    "A synthetic contract database exceeded 64 MiB."));
            }
        }

        foreach (var publication in publications)
        {
            var crashWindowsComplete =
                publication.CrashWindows.Count == Enum.GetValues<PublicationFailurePoint>().Length &&
                publication.CrashWindows.All(value =>
                    value.OldActivePreserved &&
                    value.OldReaderPinned &&
                    value.RecoveryActivated &&
                    value.StagingClean &&
                    value.PointerTempsClean);
            if (!crashWindowsComplete ||
                !publication.TamperedOldActiveRejected ||
                !publication.GenerationCollisionRejected)
            {
                anomalies.Add(new ContractAnomaly(
                    "hard_failure",
                    "immutable_publication_invariant",
                    "immutable_generation_publication",
                    "Immutable publication, crash recovery, or collision rejection was incomplete."));
            }

            if (publication.ActivePointerBytes > ImmutableGenerationPublisher.MaximumControlBytes)
            {
                anomalies.Add(new ContractAnomaly(
                    "hard_failure",
                    "active_pointer_oversized",
                    "immutable_generation_publication",
                    "The active generation pointer exceeded its bounded control-file limit."));
            }
        }

        foreach (var integration in providerIntegrations)
        {
            if (!integration.DeterministicFullRebuild ||
                !integration.SchemaVersionRejected ||
                !integration.CoverageVersionRejected ||
                !integration.HardPressurePreserved ||
                !integration.OldActivePreserved ||
                !integration.OldReaderPinned ||
                !integration.FullRebuildActivated ||
                integration.BackpressureWaitCount < 1)
            {
                anomalies.Add(new ContractAnomaly(
                    "hard_failure",
                    "provider_integration_invariant",
                    "provider_to_published_generation",
                    "Provider integration, compatibility rejection, or full rebuild was incomplete."));
            }
        }

        return anomalies;
    }

    private static ContractEnvironment CaptureEnvironment(string runRoot)
    {
        var driveRoot = Path.GetPathRoot(Path.GetFullPath(runRoot)) ??
            throw new InvalidOperationException("Fixture run root has no drive.");
        return new ContractEnvironment(
            RuntimeInformation.OSDescription,
            RuntimeInformation.OSArchitecture.ToString(),
            RuntimeInformation.FrameworkDescription,
            RuntimeInformation.ProcessArchitecture.ToString(),
            Environment.ProcessorCount,
            GC.GetGCMemoryInfo().TotalAvailableMemoryBytes,
            new DriveInfo(driveRoot).AvailableFreeSpace,
            Path.GetFullPath(Path.GetTempPath()),
            "mixed_not_controlled_contract_fixture_run");
    }

    private static long ScalarLong(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static string ScalarText(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToString(command.ExecuteScalar(), CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static TException RequireThrows<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException exception)
        {
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }

    private static async Task<TException> RequireThrowsAsync<TException>(Func<Task> action)
        where TException : Exception
    {
        try
        {
            await action().ConfigureAwait(false);
        }
        catch (TException exception)
        {
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }

    private static async Task WaitForAsync(
        Func<bool> predicate,
        TimeSpan timeout,
        string failureMessage)
    {
        var stopwatch = Stopwatch.StartNew();
        while (!predicate())
        {
            if (stopwatch.Elapsed >= timeout)
            {
                throw new InvalidOperationException(failureMessage);
            }

            await Task.Delay(10).ConfigureAwait(false);
        }
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return (long)Math.Round(
            elapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private sealed class ContractTestContext
    {
        private readonly string runRoot;
        private int databaseIndex;
        private int publicationIndex;

        public ContractTestContext(string runRoot)
        {
            this.runRoot = Path.GetFullPath(runRoot);
        }

        public List<AggregatorRunObservation> Runs { get; } = new();

        public List<PublicationObservation> Publications { get; } = new();

        public List<ProviderIntegrationObservation> ProviderIntegrations { get; } = new();

        public string RunRoot => runRoot;

        public void RequireProjectLocalTemp()
        {
            var expected = Path.GetFullPath(Path.Combine(runRoot, "temp"))
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var actual = Path.GetFullPath(Path.GetTempPath())
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            Require(
                string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase),
                "Runtime temp path is outside the fixture run root.");
        }

        public string CreateDatabasePath(string scenario)
        {
            var fileName = $"{++databaseIndex:000}-{scenario}.sqlite";
            var path = Path.GetFullPath(Path.Combine(runRoot, fileName));
            if (!path.StartsWith(
                runRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Fixture database escaped its run root.");
            }

            return path;
        }

        public string CreatePublicationRoot(string scenario)
        {
            var directoryName = $"{++publicationIndex:000}-{scenario}";
            var path = Path.GetFullPath(Path.Combine(runRoot, "publications", directoryName));
            if (!path.StartsWith(
                runRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Publication fixture escaped its run root.");
            }

            return path;
        }

        public void Record(string scenario, AggregatorRunResult result)
        {
            Runs.Add(new AggregatorRunObservation(
                scenario,
                Path.GetFileName(result.DatabasePath),
                result.Metrics,
                new StagingObservation(
                    result.Database.CandidateStatus,
                    result.Database.BaselineLogicalContentSha256,
                    result.Database.BaselineAssetCount,
                    result.Database.RemovedBaselineAssetCount,
                    result.Database.RetainedLastKnownGoodAssetCount,
                    result.Database.RetainedLastKnownGoodEvidenceCount,
                    result.Database.AssetCount,
                    result.Database.TargetCatalogCount,
                    result.Database.AttemptCount,
                    result.Database.CompletedAttemptCount,
                    result.Database.FailedAttemptCount,
                    result.Database.CancelledAttemptCount,
                    result.Database.ProvisionalFactCount,
                    result.Database.EvidenceCount,
                    result.Database.EdgeCount,
                    result.Database.LogicalContentSha256,
                    result.Database.DatabaseBytes,
                    result.Database.WalBytes,
                    result.Database.JournalBytes,
                    result.Database.IntegrityResults)));
        }

        public void RecordPublication(PublicationObservation observation)
        {
            Publications.Add(observation);
        }

        public void RecordProviderIntegration(ProviderIntegrationObservation observation)
        {
            ProviderIntegrations.Add(observation);
        }
    }

    private sealed class ThrowAtPublicationPoint : IPublicationFailureInjector
    {
        private readonly PublicationFailurePoint target;

        public ThrowAtPublicationPoint(PublicationFailurePoint target)
        {
            this.target = target;
        }

        public void Hit(PublicationFailurePoint point)
        {
            if (point == target)
            {
                throw new InjectedPublicationException(point);
            }
        }
    }
}
