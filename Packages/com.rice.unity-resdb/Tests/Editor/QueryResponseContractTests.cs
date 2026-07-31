using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class QueryResponseContractTests
    {
        private const string Generation = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
        private const string OtherGeneration = "bbbbbbbb-bbbb-4bbb-9bbb-bbbbbbbbbbbb";
        private const string ManifestHash =
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string TextureGuid = "11111111111111111111111111111111";
        private const string MaterialGuid = "22222222222222222222222222222222";
        private const string PrefabGuid = "33333333333333333333333333333333";
        private const string SceneGuid = "44444444444444444444444444444444";
        private const string MissingGuid = "ffffffffffffffffffffffffffffffff";

        private static readonly DateTime CreatedUtc =
            new DateTime(2026, 7, 22, 0, 0, 0, DateTimeKind.Utc);

        private string projectRoot;
        private string resDbRoot;
        private UnityResDBSettings settings;

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            settings = UnityResDBSettings.Load(projectRoot);
            resDbRoot = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "tests",
                "query-response",
                Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (resDbRoot != null && Directory.Exists(resDbRoot))
            {
                Directory.Delete(resDbRoot, recursive: true);
            }
        }

        [Test]
        public void SearchEnvelopeCarriesGenerationCoverageAndFreshness()
        {
            var session = CreateFreshSession();

            var response = session.Search("example", limit: 2);

            Assert.That(response.ProjectId, Is.EqualTo(settings.ProjectId));
            Assert.That(response.InstanceId, Is.EqualTo(settings.InstanceId));
            Assert.That(response.SettingsHash, Is.EqualTo(settings.SettingsHash));
            Assert.That(response.Generation, Is.EqualTo(Generation));
            Assert.That(response.Sequence, Is.Zero);
            Assert.That(response.Coverage.ComputeSettingsHash(), Is.EqualTo(settings.SettingsHash));
            Assert.That(response.Freshness, Is.EqualTo(UnityResDBQueryFreshnessValues.Fresh));
            Assert.That(response.FreshnessReasons, Is.Empty);
            Assert.That(response.Items, Has.Count.EqualTo(2));
            Assert.That(response.NextCursor, Is.Not.Null.And.Not.Empty);
            Assert.That(response.Truncated, Is.True);
        }

        [Test]
        public void GetUsesZeroOrOneItemsWithoutCursor()
        {
            var session = CreateFreshSession();

            var found = session.Get(TextureGuid);
            var missing = session.Get(MissingGuid);

            Assert.That(found.Items.Select(asset => asset.Guid), Is.EqualTo(new[] { TextureGuid }));
            Assert.That(found.NextCursor, Is.Null);
            Assert.That(found.Truncated, Is.False);
            Assert.That(missing.Items, Is.Empty);
            Assert.That(missing.NextCursor, Is.Null);
            Assert.That(missing.Truncated, Is.False);
        }

        [Test]
        public void ChangedPageSizeContinuesWithoutDuplicatesOrOmissions()
        {
            var session = CreateFreshSession();
            var first = session.Search("example", limit: 1);
            var second = session.Search("example", limit: 2, cursor: first.NextCursor);
            var third = session.Search("example", limit: 10, cursor: second.NextCursor);

            var all = first.Items.Concat(second.Items).Concat(third.Items).ToArray();

            Assert.That(all, Has.Length.EqualTo(4));
            Assert.That(
                all.Select(asset => asset.Guid).Distinct().ToArray(),
                Has.Length.EqualTo(4));
            Assert.That(third.NextCursor, Is.Null);
            Assert.That(third.Truncated, Is.False);
        }

        [Test]
        public void GraphEnvelopePreservesShortestDepthAndDirection()
        {
            var session = CreateFreshSession();

            var dependencies = session.Dependencies(SceneGuid, maxDepth: 3);
            var references = session.References(TextureGuid, maxDepth: 3);

            CollectionAssert.AreEqual(
                new[] { PrefabGuid, MaterialGuid, TextureGuid },
                dependencies.Items.Select(item => item.Asset.Guid));
            CollectionAssert.AreEqual(
                new[] { 1, 2, 3 },
                dependencies.Items.Select(item => item.Depth));
            CollectionAssert.AreEqual(
                new[] { MaterialGuid, PrefabGuid, SceneGuid },
                references.Items.Select(item => item.Asset.Guid));
            CollectionAssert.AreEqual(
                new[] { 1, 2, 3 },
                references.Items.Select(item => item.Depth));
        }

        [Test]
        public void LastPageHasNoCursorAndIsNotTruncated()
        {
            var response = CreateFreshSession().Search("textures", limit: 10);

            Assert.That(response.Items, Has.Count.EqualTo(1));
            Assert.That(response.NextCursor, Is.Null);
            Assert.That(response.Truncated, Is.False);
        }

        [Test]
        public void CursorIsBoundToOperation()
        {
            var session = CreateFreshSession();
            var cursor = session.Search("example", limit: 1).NextCursor;

            Assert.Throws<UnityResDBInvalidCursorException>(() =>
                session.Dependencies(SceneGuid, maxDepth: 3, limit: 1, cursor: cursor));
        }

        [TestCase("texture")]
        [TestCase("missing")]
        public void CursorIsBoundToNormalizedSearchRequest(string nextQuery)
        {
            var session = CreateFreshSession();
            var cursor = session.Search("example", limit: 1).NextCursor;

            Assert.Throws<UnityResDBInvalidCursorException>(() =>
                session.Search(nextQuery, limit: 1, cursor: cursor));
        }

        [Test]
        public void EquivalentNormalizedSearchCanContinueCursor()
        {
            var session = CreateFreshSession();
            var first = session.Search("  EXAMPLE  ", limit: 1);

            var second = session.Search("example", limit: 1, cursor: first.NextCursor);

            Assert.That(second.Items, Has.Count.EqualTo(1));
        }

        [TestCase("root")]
        [TestCase("depth")]
        public void CursorIsBoundToGraphRootAndDepth(string mismatch)
        {
            var session = CreateFreshSession();
            var cursor = session.Dependencies(
                SceneGuid,
                maxDepth: 3,
                limit: 1).NextCursor;

            Assert.Throws<UnityResDBInvalidCursorException>(() =>
                session.Dependencies(
                    mismatch == "root" ? PrefabGuid : SceneGuid,
                    maxDepth: mismatch == "depth" ? 2 : 3,
                    limit: 1,
                    cursor: cursor));
        }

        [Test]
        public void CursorIsBoundToGeneration()
        {
            var firstSession = CreateFreshSession(Generation);
            var nextSession = CreateFreshSession(OtherGeneration);
            var cursor = firstSession.Search("example", limit: 1).NextCursor;

            Assert.Throws<UnityResDBInvalidCursorException>(() =>
                nextSession.Search("example", limit: 1, cursor: cursor));
        }

        [TestCase("empty")]
        [TestCase("checksum")]
        [TestCase("payload")]
        [TestCase("separator")]
        [TestCase("oversized")]
        public void MalformedOrTamperedCursorIsRejected(string scenario)
        {
            var session = CreateFreshSession();
            var cursor = session.Search("example", limit: 1).NextCursor;
            switch (scenario)
            {
                case "empty":
                    cursor = string.Empty;
                    break;
                case "checksum":
                    cursor = cursor.Substring(0, cursor.Length - 1) +
                        (cursor[cursor.Length - 1] == 'a' ? "b" : "a");
                    break;
                case "payload":
                    cursor = (cursor[0] == 'A' ? "B" : "A") + cursor.Substring(1);
                    break;
                case "separator":
                    cursor = cursor.Replace(".", "..");
                    break;
                case "oversized":
                    cursor = new string('a', 2049);
                    break;
                default:
                    Assert.Fail("Unknown cursor scenario: " + scenario);
                    break;
            }

            Assert.Throws<UnityResDBInvalidCursorException>(() =>
                session.Search("example", limit: 1, cursor: cursor));
        }

        [Test]
        public void RequireFreshAllowsFreshQueries()
        {
            var response = CreateFreshSession().Search("example", requireFresh: true);

            Assert.That(response.Freshness, Is.EqualTo(UnityResDBQueryFreshnessValues.Fresh));
            Assert.That(response.Items, Is.Not.Empty);
        }

        [TestCase(
            UnityResDBQueryFreshnessValues.Building,
            UnityResDBQueryFreshnessReasons.ProducerBuilding)]
        [TestCase(
            UnityResDBQueryFreshnessValues.Lagging,
            UnityResDBQueryFreshnessReasons.ProducerDirty)]
        [TestCase(
            UnityResDBQueryFreshnessValues.OfflineSnapshot,
            UnityResDBQueryFreshnessReasons.ProducerOffline)]
        public void RequireFreshRejectsNonFreshWithoutReturningItems(
            string freshnessValue,
            string reason)
        {
            var session = CreateSession(
                Generation,
                new UnityResDBQueryFreshness(freshnessValue, new[] { reason }));

            var exception = Assert.Throws<UnityResDBFreshnessRequiredException>(() =>
                session.Search("example", requireFresh: true));
            var allowed = session.Search("example", requireFresh: false);

            Assert.That(exception.Freshness.Value, Is.EqualTo(freshnessValue));
            CollectionAssert.AreEqual(new[] { reason }, exception.Freshness.Reasons);
            Assert.That(allowed.Items, Is.Not.Empty);
            Assert.That(allowed.Freshness, Is.EqualTo(freshnessValue));
        }

        [TestCase("fresh", UnityResDBQueryFreshnessValues.Fresh, null)]
        [TestCase(
            "building",
            UnityResDBQueryFreshnessValues.Building,
            UnityResDBQueryFreshnessReasons.ProducerBuilding)]
        [TestCase(
            "reconciling",
            UnityResDBQueryFreshnessValues.Building,
            UnityResDBQueryFreshnessReasons.ProducerReconciling)]
        [TestCase(
            "failed",
            UnityResDBQueryFreshnessValues.Lagging,
            UnityResDBQueryFreshnessReasons.ProducerFailed)]
        [TestCase(
            "offline",
            UnityResDBQueryFreshnessValues.OfflineSnapshot,
            UnityResDBQueryFreshnessReasons.ProducerOffline)]
        [TestCase(
            "unknown",
            UnityResDBQueryFreshnessValues.OfflineSnapshot,
            UnityResDBQueryFreshnessReasons.ProducerAvailabilityUnknown)]
        [TestCase(
            "dirty",
            UnityResDBQueryFreshnessValues.Lagging,
            UnityResDBQueryFreshnessReasons.ProducerDirty)]
        [TestCase(
            "pending",
            UnityResDBQueryFreshnessValues.Lagging,
            UnityResDBQueryFreshnessReasons.PendingChanges)]
        [TestCase(
            "unstable",
            UnityResDBQueryFreshnessValues.Lagging,
            UnityResDBQueryFreshnessReasons.ProducerStateChanged)]
        [TestCase(
            "settings",
            UnityResDBQueryFreshnessValues.Lagging,
            UnityResDBQueryFreshnessReasons.SettingsMismatch)]
        public void FreshnessEvaluatorMatchesObservableProtocolSubset(
            string scenario,
            string expectedFreshness,
            string expectedReason)
        {
            var context = CreateIndex(Generation).Context;
            var selectedSettings = settings;
            var phase = UnityResDBProducerPhases.Ready;
            var availability = UnityResDBProducerAvailability.Online;
            var stable = true;
            var dirty = false;
            long pendingCount = 0;

            switch (scenario)
            {
                case "building":
                    phase = UnityResDBProducerPhases.Building;
                    break;
                case "reconciling":
                    phase = UnityResDBProducerPhases.Reconciling;
                    break;
                case "failed":
                    phase = UnityResDBProducerPhases.Failed;
                    break;
                case "offline":
                    availability = UnityResDBProducerAvailability.Offline;
                    break;
                case "unknown":
                    availability = UnityResDBProducerAvailability.Unknown;
                    break;
                case "dirty":
                    dirty = true;
                    break;
                case "pending":
                    pendingCount = 2;
                    break;
                case "unstable":
                    stable = false;
                    break;
                case "settings":
                    selectedSettings = CreateSettings(
                        settings.ProjectId,
                        new[] { ".query-response-replacement" });
                    break;
            }

            var freshness = UnityResDBQueryFreshnessEvaluator.Evaluate(
                selectedSettings,
                context,
                CreateProducerState(context, phase, dirty, pendingCount),
                stable,
                availability);

            Assert.That(freshness.Value, Is.EqualTo(expectedFreshness));
            if (expectedReason == null)
            {
                Assert.That(freshness.Reasons, Is.Empty);
            }
            else
            {
                CollectionAssert.AreEqual(new[] { expectedReason }, freshness.Reasons);
            }
        }

        [Test]
        public void FreshnessReasonsFollowProtocolOrderAcrossPriorityGroups()
        {
            var context = CreateIndex(Generation).Context;
            var replacementSettings = CreateSettings(
                settings.ProjectId,
                new[] { ".query-response-replacement" });
            var state = CreateProducerState(
                context,
                UnityResDBProducerPhases.Building,
                dirty: true,
                pendingCount: 2,
                targetSettingsHash: replacementSettings.SettingsHash);

            var freshness = UnityResDBQueryFreshnessEvaluator.Evaluate(
                replacementSettings,
                context,
                state,
                producerStateStable: false,
                producerAvailability: UnityResDBProducerAvailability.Offline);

            Assert.That(
                freshness.Value,
                Is.EqualTo(UnityResDBQueryFreshnessValues.OfflineSnapshot));
            CollectionAssert.AreEqual(
                new[]
                {
                    UnityResDBQueryFreshnessReasons.ProducerOffline,
                    UnityResDBQueryFreshnessReasons.ProducerBuilding,
                    UnityResDBQueryFreshnessReasons.ProducerStateChanged,
                    UnityResDBQueryFreshnessReasons.SettingsMismatch,
                    UnityResDBQueryFreshnessReasons.ProducerDirty,
                    UnityResDBQueryFreshnessReasons.PendingChanges
                },
                freshness.Reasons);
        }

        [TestCase("unknown")]
        [TestCase("duplicate")]
        [TestCase("out-of-order")]
        public void FreshnessModelRejectsUnknownDuplicateOrOutOfOrderReasons(string scenario)
        {
            string[] reasons;
            switch (scenario)
            {
                case "unknown":
                    reasons = new[] { "unknown_reason" };
                    break;
                case "duplicate":
                    reasons = new[]
                    {
                        UnityResDBQueryFreshnessReasons.ProducerDirty,
                        UnityResDBQueryFreshnessReasons.ProducerDirty
                    };
                    break;
                default:
                    reasons = new[]
                    {
                        UnityResDBQueryFreshnessReasons.ProducerDirty,
                        UnityResDBQueryFreshnessReasons.ProducerStateChanged
                    };
                    break;
            }

            Assert.Throws<InvalidDataException>(() =>
                new UnityResDBQueryFreshness(
                    UnityResDBQueryFreshnessValues.Lagging,
                    reasons));
        }

        [Test]
        public void PublishedSessionServesOldActiveDuringReplacementBuild()
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);
            var replacementSettings = CreateSettings(
                settings.ProjectId,
                new[] { ".query-response-replacement" });
            var store = new UnityResDBProducerStateStore(replacementSettings, resDbRoot);
            var ready = store.LoadOrCreate();
            store.WriteBuilding(ready, OtherGeneration);

            var session = UnityResDBQuerySession.OpenPublished(
                replacementSettings,
                UnityResDBProducerAvailability.Online,
                resDbRoot);
            var response = session.Search("textures");

            Assert.That(response.Generation, Is.EqualTo(Generation));
            Assert.That(response.SettingsHash, Is.EqualTo(settings.SettingsHash));
            Assert.That(
                response.Freshness,
                Is.EqualTo(UnityResDBQueryFreshnessValues.Building));
            CollectionAssert.AreEqual(
                new[]
                {
                    UnityResDBQueryFreshnessReasons.ProducerBuilding,
                    UnityResDBQueryFreshnessReasons.SettingsMismatch
                },
                response.FreshnessReasons);
            Assert.That(response.Items.Select(asset => asset.Guid), Is.EqualTo(new[] { TextureGuid }));
            Assert.Throws<UnityResDBFreshnessRequiredException>(() =>
                session.Search("textures", requireFresh: true));
        }

        [Test]
        public void PublishedSessionDetectsProducerStateChangeAcrossObservation()
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);
            var statePath = Path.Combine(resDbRoot, "state", "producer-state.json");
            var selectedBytes = File.ReadAllBytes(statePath);
            var selectedState = UnityResDBProducerState.ParseCanonical(selectedBytes);
            var changedBytes = new UnityResDBProducerState(
                selectedState.ProducerVersion,
                selectedState.ProjectId,
                selectedState.InstanceId,
                selectedState.SettingsHash,
                selectedState.Phase,
                true,
                selectedState.PendingCount,
                selectedState.Active,
                selectedState.StagingGeneration,
                selectedState.LastError).ToCanonicalBytes();
            var reads = 0;

            var session = UnityResDBQuerySession.OpenPublished(
                settings,
                UnityResDBProducerAvailability.Online,
                resDbRoot,
                path => reads++ == 0 ? selectedBytes : changedBytes);
            var response = session.Search("textures");

            Assert.That(reads, Is.EqualTo(2));
            Assert.That(response.Generation, Is.EqualTo(Generation));
            Assert.That(response.Items, Has.Count.EqualTo(1));
            Assert.That(response.Freshness, Is.EqualTo(UnityResDBQueryFreshnessValues.Lagging));
            CollectionAssert.AreEqual(
                new[] { UnityResDBQueryFreshnessReasons.ProducerStateChanged },
                response.FreshnessReasons);
        }

        [Test]
        public void PublishedSessionTreatsUnreadableSecondObservationAsChanged()
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);
            var statePath = Path.Combine(resDbRoot, "state", "producer-state.json");
            var selectedBytes = File.ReadAllBytes(statePath);
            var reads = 0;

            var session = UnityResDBQuerySession.OpenPublished(
                settings,
                UnityResDBProducerAvailability.Online,
                resDbRoot,
                path =>
                {
                    if (reads++ == 0)
                    {
                        return selectedBytes;
                    }

                    throw new InvalidDataException("Injected unreadable second observation.");
                });
            var response = session.Search("textures");

            Assert.That(reads, Is.EqualTo(2));
            Assert.That(response.Generation, Is.EqualTo(Generation));
            Assert.That(response.Items, Has.Count.EqualTo(1));
            Assert.That(response.Freshness, Is.EqualTo(UnityResDBQueryFreshnessValues.Lagging));
            CollectionAssert.AreEqual(
                new[] { UnityResDBQueryFreshnessReasons.ProducerStateChanged },
                response.FreshnessReasons);
        }

        [Test]
        public void SessionIdentityIsCapturedAndReturnedContextDriftIsRejected()
        {
            var originalContext = CreateIndex(Generation).Context;
            var driftingIndex = new DriftingReadIndex(originalContext);
            var session = new UnityResDBQuerySession(
                driftingIndex,
                UnityResDBQueryFreshness.Fresh());

            driftingIndex.CurrentContext = CreateIndex(OtherGeneration).Context;

            Assert.That(session.Context.Generation, Is.EqualTo(Generation));
            Assert.Throws<InvalidDataException>(() => session.Search("example"));
            Assert.Throws<InvalidDataException>(() => session.Get(TextureGuid));
        }

        private UnityResDBQuerySession CreateFreshSession(string generation = Generation)
        {
            return CreateSession(generation, UnityResDBQueryFreshness.Fresh());
        }

        private UnityResDBQuerySession CreateSession(
            string generation,
            UnityResDBQueryFreshness freshness)
        {
            return new UnityResDBQuerySession(CreateIndex(generation), freshness);
        }

        private UnityResDBInMemoryReadIndex CreateIndex(string generation)
        {
            return UnityResDBInMemoryReadIndex.FromSnapshot(
                CreatePopulatedSnapshot(settings),
                generation);
        }

        private static UnityResDBProducerState CreateProducerState(
            UnityResDBQueryContext context,
            string phase,
            bool dirty,
            long pendingCount,
            string targetSettingsHash = null)
        {
            var active = UnityResDBProducerActive.ForSnapshot(
                context.Generation,
                context.SettingsHash,
                ManifestHash);
            var hasStaging = phase == UnityResDBProducerPhases.Building ||
                phase == UnityResDBProducerPhases.Reconciling;
            return new UnityResDBProducerState(
                UnityResDBBuildEpoch.PackageVersion,
                context.ProjectId,
                context.InstanceId,
                targetSettingsHash ?? context.SettingsHash,
                phase,
                dirty,
                pendingCount,
                active,
                hasStaging ? OtherGeneration : null,
                phase == UnityResDBProducerPhases.Failed ? "injected failure" : null);
        }

        private void PublishReady(
            UnityResDBSettings publisherSettings,
            UnityResDBSnapshot snapshot,
            string generation)
        {
            using (var publisher = new UnityResDBSnapshotPublisher(
                publisherSettings,
                snapshot,
                generation,
                resDbRoot,
                () => CreatedUtc))
            {
                var steps = 0;
                while (!publisher.IsReadyToCommit && !publisher.IsComplete && !publisher.IsFailed &&
                    steps < 10000)
                {
                    publisher.Step(TimeSpan.Zero, 1);
                    steps++;
                }

                Assert.That(publisher.IsReadyToCommit, Is.True, publisher.LastError);
                publisher.Commit();
                Assert.That(publisher.IsComplete, Is.True, publisher.LastError);
            }
        }

        private static UnityResDBSnapshot CreatePopulatedSnapshot(UnityResDBSettings owner)
        {
            return new UnityResDBSnapshot(
                owner,
                new List<UnityResDBAssetRecord>
                {
                    CreateAsset(
                        TextureGuid,
                        "Assets/ResDBFixtures/Textures/Example.png",
                        ".png",
                        "UnityEngine.CoreModule:UnityEngine.Texture2D",
                        "UnityEditor.CoreModule:UnityEditor.TextureImporter"),
                    CreateAsset(
                        MaterialGuid,
                        "Assets/ResDBFixtures/Materials/Example.mat",
                        ".mat",
                        "UnityEngine.CoreModule:UnityEngine.Material",
                        "UnityEditor.CoreModule:UnityEditor.AssetImporter"),
                    CreateAsset(
                        PrefabGuid,
                        "Assets/ResDBFixtures/Prefabs/Example.prefab",
                        ".prefab",
                        "UnityEngine.CoreModule:UnityEngine.GameObject",
                        "UnityEditor.CoreModule:UnityEditor.PrefabImporter"),
                    CreateAsset(
                        SceneGuid,
                        "Assets/ResDBFixtures/Scenes/Example.unity",
                        ".unity",
                        "UnityEditor.CoreModule:UnityEditor.SceneAsset",
                        "UnityEditor.CoreModule:UnityEditor.AssetImporter")
                },
                new List<UnityResDBDependencyEdge>
                {
                    new UnityResDBDependencyEdge(MaterialGuid, TextureGuid),
                    new UnityResDBDependencyEdge(PrefabGuid, MaterialGuid),
                    new UnityResDBDependencyEdge(SceneGuid, PrefabGuid)
                });
        }

        private static UnityResDBAssetRecord CreateAsset(
            string guid,
            string path,
            string extension,
            string mainType,
            string importerType)
        {
            return new UnityResDBAssetRecord(
                guid,
                path,
                path.ToLowerInvariant(),
                "Example",
                extension,
                mainType,
                importerType,
                new[] { "fixture" });
        }

        private UnityResDBSettings CreateSettings(
            string projectId,
            string[] additionalExcludedExtensions)
        {
            var bytes = UnityResDBJson.Serialize(UnityResDBJson.Object(
                UnityResDBJson.Member("settings_schema_version", 1),
                UnityResDBJson.Member("project_id", projectId),
                UnityResDBJson.Member(
                    "coverage",
                    UnityResDBJson.Object(
                        UnityResDBJson.Member("policy", "unity_non_code_v1"),
                        UnityResDBJson.Member("roots", UnityResDBJson.Array(new[] { "Assets" })),
                        UnityResDBJson.Member("excludes", UnityResDBJson.Array(Array.Empty<string>())),
                        UnityResDBJson.Member(
                            "included_main_types",
                            UnityResDBJson.Array(Array.Empty<string>())),
                        UnityResDBJson.Member(
                            "excluded_main_types",
                            UnityResDBJson.Array(Array.Empty<string>())),
                        UnityResDBJson.Member(
                            "included_text_extensions",
                            UnityResDBJson.Array(Array.Empty<string>())),
                        UnityResDBJson.Member(
                            "additional_excluded_extensions",
                            UnityResDBJson.Array(additionalExcludedExtensions))))));
            return UnityResDBSettings.Parse(projectRoot, bytes);
        }

        private sealed class DriftingReadIndex : IUnityResDBReadIndex
        {
            public DriftingReadIndex(UnityResDBQueryContext context)
            {
                CurrentContext = context;
            }

            public UnityResDBQueryContext CurrentContext { get; set; }

            public UnityResDBQueryContext Context => CurrentContext;

            public UnityResDBQueryPage<UnityResDBAssetRecord> Search(
                string query,
                int offset = 0,
                int limit = UnityResDBQueryLimits.DefaultPageSize)
            {
                return new UnityResDBQueryPage<UnityResDBAssetRecord>(
                    CurrentContext,
                    Array.Empty<UnityResDBAssetRecord>(),
                    offset,
                    limit,
                    null);
            }

            public UnityResDBGetResult Get(string guid)
            {
                return new UnityResDBGetResult(CurrentContext, null);
            }

            public UnityResDBQueryPage<UnityResDBGraphResult> Dependencies(
                string guid,
                int maxDepth = 1,
                int offset = 0,
                int limit = UnityResDBQueryLimits.DefaultPageSize)
            {
                return EmptyGraphPage(offset, limit);
            }

            public UnityResDBQueryPage<UnityResDBGraphResult> References(
                string guid,
                int maxDepth = 1,
                int offset = 0,
                int limit = UnityResDBQueryLimits.DefaultPageSize)
            {
                return EmptyGraphPage(offset, limit);
            }

            private UnityResDBQueryPage<UnityResDBGraphResult> EmptyGraphPage(
                int offset,
                int limit)
            {
                return new UnityResDBQueryPage<UnityResDBGraphResult>(
                    CurrentContext,
                    Array.Empty<UnityResDBGraphResult>(),
                    offset,
                    limit,
                    null);
            }
        }
    }
}
