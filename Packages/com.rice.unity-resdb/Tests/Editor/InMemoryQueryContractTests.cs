using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class InMemoryQueryContractTests
    {
        private const string Generation = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
        private const string OtherGeneration = "bbbbbbbb-bbbb-4bbb-9bbb-bbbbbbbbbbbb";
        private const string ProjectId = "11111111-1111-4111-8111-111111111111";
        private const string OtherProjectId = "22222222-2222-4222-9222-222222222222";

        private const string TextureGuid = "b90f202b670aa4c4c9c5fb9f1fde762e";
        private const string MaterialGuid = "2d9f1bedd39dcae4c9351517ce511724";
        private const string PrefabGuid = "a7dea318f333d8141b3acfb7f781d407";
        private const string SceneGuid = "7c1c70ccf69907b4fa996a91158cad79";
        private const string MissingGuid = "ffffffffffffffffffffffffffffffff";

        private UnityResDBSettings settings;

        [SetUp]
        public void SetUp()
        {
            settings = CreateSettings(ProjectId);
        }

        [Test]
        public void ContextIsDerivedFromSnapshotAndStaticSequenceIsZero()
        {
            var index = CreateChainIndex();

            Assert.That(index.Context.ProjectId, Is.EqualTo(settings.ProjectId));
            Assert.That(index.Context.InstanceId, Is.EqualTo(settings.InstanceId));
            Assert.That(index.Context.SettingsHash, Is.EqualTo(settings.SettingsHash));
            Assert.That(index.Context.Generation, Is.EqualTo(Generation));
            Assert.That(index.Context.Sequence, Is.Zero);
            Assert.That(index.Context.Coverage.ComputeSettingsHash(), Is.EqualTo(settings.SettingsHash));
            Assert.That(index.Search("example").Context, Is.SameAs(index.Context));
            Assert.That(index.Get(TextureGuid).Context, Is.SameAs(index.Context));
            Assert.That(index.Dependencies(SceneGuid).Context, Is.SameAs(index.Context));
            Assert.That(index.References(TextureGuid).Context, Is.SameAs(index.Context));
        }

        [Test]
        public void SearchMatchesNameAndNormalizedPathWithStableOrder()
        {
            var index = CreateChainIndex();

            var all = index.Search("EXAMPLE");
            CollectionAssert.AreEqual(
                new[] { MaterialGuid, PrefabGuid, SceneGuid, TextureGuid },
                all.Items.Select(item => item.Guid));

            var pathMatch = index.Search("PREFABS");
            CollectionAssert.AreEqual(new[] { PrefabGuid }, pathMatch.Items.Select(item => item.Guid));

            var trimmed = index.Search("  Example  ");
            CollectionAssert.AreEqual(
                all.Items.Select(item => item.Guid),
                trimmed.Items.Select(item => item.Guid));
        }

        [Test]
        public void SearchNormalizesUnicodeToNfc()
        {
            var asset = CreateAsset(
                TextureGuid,
                "Assets/ResDBFixtures/Textures/Cafe.png",
                "Caf\u00e9");
            var index = CreateIndex(new[] { asset }, Array.Empty<UnityResDBDependencyEdge>());

            var page = index.Search("CAFE\u0301");

            CollectionAssert.AreEqual(new[] { TextureGuid }, page.Items.Select(item => item.Guid));
        }

        [Test]
        public void SearchIgnoresFieldsOutsideNameAndNormalizedPathAndRejectsBlank()
        {
            var asset = CreateAsset(
                TextureGuid,
                "Assets/ResDBFixtures/Textures/Example.png",
                "Example",
                labels: new[] { "label-only-token" },
                mainType: "QueryTests:MainTypeOnlyToken",
                importerType: "QueryTests:ImporterOnlyToken");
            var dependency = CreateAsset(
                MaterialGuid,
                "Assets/ResDBFixtures/Materials/Other.bin",
                "Other");
            var index = CreateIndex(
                new[] { asset, dependency },
                new[] { new UnityResDBDependencyEdge(TextureGuid, MaterialGuid) });

            Assert.That(index.Search(TextureGuid).Items, Is.Empty);
            Assert.That(index.Search(MaterialGuid).Items, Is.Empty);
            Assert.That(index.Search("maintypeonlytoken").Items, Is.Empty);
            Assert.That(index.Search("importeronlytoken").Items, Is.Empty);
            Assert.That(index.Search("label-only-token").Items, Is.Empty);
            Assert.That(index.Search("present").Items, Is.Empty);
            Assert.Throws<ArgumentException>(() => index.Search(string.Empty));
            Assert.Throws<ArgumentException>(() => index.Search("   "));
        }

        [Test]
        public void GetDistinguishesMissingAndInvalidGuids()
        {
            var index = CreateChainIndex();

            var found = index.Get(TextureGuid);
            var missing = index.Get(MissingGuid);

            Assert.That(found.Found, Is.True);
            Assert.That(found.Asset.Path, Does.EndWith("Example.png"));
            Assert.That(found.Context, Is.SameAs(index.Context));
            Assert.That(missing.Found, Is.False);
            Assert.That(missing.Asset, Is.Null);
            Assert.That(missing.Context, Is.SameAs(index.Context));
            Assert.Throws<ArgumentException>(() => index.Get(TextureGuid.ToUpperInvariant()));
            Assert.Throws<ArgumentException>(() => index.Get("not-a-guid"));
        }

        [Test]
        public void DependenciesRespectDirectionAndMaximumDepth()
        {
            var index = CreateChainIndex();

            AssertGraph(index.Dependencies(SceneGuid, 1), (PrefabGuid, 1));
            AssertGraph(
                index.Dependencies(SceneGuid, 3),
                (PrefabGuid, 1),
                (MaterialGuid, 2),
                (TextureGuid, 3));
        }

        [Test]
        public void ReferencesRespectDirectionAndMaximumDepth()
        {
            var index = CreateChainIndex();

            AssertGraph(index.References(TextureGuid, 1), (MaterialGuid, 1));
            AssertGraph(
                index.References(TextureGuid, 3),
                (MaterialGuid, 1),
                (PrefabGuid, 2),
                (SceneGuid, 3));
        }

        [Test]
        public void IndexedLeavesReturnEmptyGraphPages()
        {
            var index = CreateChainIndex();

            Assert.That(index.Dependencies(TextureGuid).Items, Is.Empty);
            Assert.That(index.References(SceneGuid).Items, Is.Empty);
        }

        [Test]
        public void TraversalUsesShortestDepthAndTerminatesCycles()
        {
            var a = CreateAsset("00000000000000000000000000000001", "Assets/Graph/A.asset", "A");
            var b = CreateAsset("00000000000000000000000000000002", "Assets/Graph/B.asset", "B");
            var c = CreateAsset("00000000000000000000000000000003", "Assets/Graph/C.asset", "C");
            var d = CreateAsset("00000000000000000000000000000004", "Assets/Graph/D.asset", "D");
            var index = CreateIndex(
                new[] { d, c, b, a },
                new[]
                {
                    new UnityResDBDependencyEdge(c.Guid, d.Guid),
                    new UnityResDBDependencyEdge(d.Guid, a.Guid),
                    new UnityResDBDependencyEdge(a.Guid, c.Guid),
                    new UnityResDBDependencyEdge(b.Guid, d.Guid),
                    new UnityResDBDependencyEdge(a.Guid, b.Guid)
                });

            AssertGraph(
                index.Dependencies(a.Guid, UnityResDBQueryLimits.MaxDepth),
                (b.Guid, 1),
                (c.Guid, 1),
                (d.Guid, 2));
        }

        [Test]
        public void ResultsDoNotDependOnAssetOrEdgeInputOrder()
        {
            var ordered = CreateChainIndex();
            var snapshot = CreateChainSnapshot(reverseInput: true);
            var reversed = UnityResDBInMemoryReadIndex.FromSnapshot(snapshot, Generation);

            CollectionAssert.AreEqual(
                ordered.Search("example").Items.Select(item => item.Guid),
                reversed.Search("example").Items.Select(item => item.Guid));
            CollectionAssert.AreEqual(
                ordered.Dependencies(SceneGuid, 3).Items.Select(ToGraphKey),
                reversed.Dependencies(SceneGuid, 3).Items.Select(ToGraphKey));
            CollectionAssert.AreEqual(
                ordered.References(TextureGuid, 3).Items.Select(ToGraphKey),
                reversed.References(TextureGuid, 3).Items.Select(ToGraphKey));

            var upper = CreateAsset(
                "00000000000000000000000000000002",
                "Assets/Sort/Alpha.asset",
                "Collision");
            var lower = CreateAsset(
                "00000000000000000000000000000001",
                "Assets/Sort/alpha.asset",
                "Collision");
            var forwardCollision = CreateIndex(
                new[] { lower, upper },
                Array.Empty<UnityResDBDependencyEdge>());
            var reversedCollision = CreateIndex(
                new[] { upper, lower },
                Array.Empty<UnityResDBDependencyEdge>());

            Assert.That(upper.NormalizedPath, Is.EqualTo(lower.NormalizedPath));
            CollectionAssert.AreEqual(
                new[] { upper.Guid, lower.Guid },
                forwardCollision.Search("collision").Items.Select(item => item.Guid));
            CollectionAssert.AreEqual(
                forwardCollision.Search("collision").Items.Select(item => item.Guid),
                reversedCollision.Search("collision").Items.Select(item => item.Guid));
        }

        [Test]
        public void PaginationHasNoDuplicatesOrOmissions()
        {
            var index = CreateChainIndex();
            var full = index.Search("example").Items.Select(item => item.Guid).ToArray();
            var first = index.Search("example", 0, 2);
            var second = index.Search("example", first.NextOffset.Value, 2);

            Assert.That(first.NextOffset, Is.EqualTo(2));
            Assert.That(first.HasMore, Is.True);
            Assert.That(second.NextOffset, Is.Null);
            Assert.That(second.HasMore, Is.False);
            CollectionAssert.AreEqual(
                full,
                first.Items.Concat(second.Items).Select(item => item.Guid));
            Assert.That(first.Items.Select(item => item.Guid).Intersect(
                second.Items.Select(item => item.Guid)), Is.Empty);
            Assert.That(first.Context, Is.SameAs(index.Context));
            Assert.That(second.Context, Is.SameAs(index.Context));

            AssertConsecutiveGraphPages(
                index.Context,
                (offset, limit) => index.Dependencies(SceneGuid, 3, offset, limit));
            AssertConsecutiveGraphPages(
                index.Context,
                (offset, limit) => index.References(TextureGuid, 3, offset, limit));
        }

        [Test]
        public void OffsetAtOrBeyondTheEndReturnsAnEmptyPage()
        {
            var index = CreateChainIndex();

            var atEnd = index.Search("example", 4, 2);
            var beyondEnd = index.Search("example", 1000, 2);
            var dependenciesAtEnd = index.Dependencies(SceneGuid, 3, 3, 2);
            var referencesBeyondEnd = index.References(TextureGuid, 3, 1000, 2);

            Assert.That(atEnd.Items, Is.Empty);
            Assert.That(atEnd.NextOffset, Is.Null);
            Assert.That(beyondEnd.Items, Is.Empty);
            Assert.That(beyondEnd.NextOffset, Is.Null);
            Assert.That(dependenciesAtEnd.Items, Is.Empty);
            Assert.That(dependenciesAtEnd.NextOffset, Is.Null);
            Assert.That(referencesBeyondEnd.Items, Is.Empty);
            Assert.That(referencesBeyondEnd.NextOffset, Is.Null);
        }

        [Test]
        public void PageAndDepthBoundsAreRejected()
        {
            var index = CreateChainIndex();

            Assert.Throws<ArgumentOutOfRangeException>(() => index.Search("example", -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => index.Search("example", 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                index.Search("example", 0, UnityResDBQueryLimits.MaxPageSize + 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => index.Dependencies(SceneGuid, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                index.Dependencies(SceneGuid, UnityResDBQueryLimits.MaxDepth + 1));
        }

        [Test]
        public void EmptySnapshotIsQueryableWithoutManufacturingResults()
        {
            var index = CreateIndex(
                Array.Empty<UnityResDBAssetRecord>(),
                Array.Empty<UnityResDBDependencyEdge>());

            Assert.That(index.Search("anything").Items, Is.Empty);
            Assert.That(index.Get(MissingGuid).Found, Is.False);
            Assert.Throws<KeyNotFoundException>(() => index.Dependencies(MissingGuid));
        }

        [Test]
        public void UnknownGraphRootIsDistinctFromAnIndexedLeaf()
        {
            var index = CreateChainIndex();

            Assert.That(index.Dependencies(TextureGuid).Items, Is.Empty);
            Assert.Throws<KeyNotFoundException>(() => index.Dependencies(MissingGuid));
            Assert.Throws<KeyNotFoundException>(() => index.References(MissingGuid));
        }

        [TestCase("duplicate-guid")]
        [TestCase("duplicate-path")]
        [TestCase("normalized-path")]
        [TestCase("dangling-edge")]
        [TestCase("self-edge")]
        [TestCase("duplicate-edge")]
        public void InvalidGraphsAreRejected(string scenario)
        {
            var first = CreateAsset(
                "00000000000000000000000000000001",
                "Assets/Invalid/First.asset",
                "First");
            var second = CreateAsset(
                "00000000000000000000000000000002",
                "Assets/Invalid/Second.asset",
                "Second");
            var assets = new List<UnityResDBAssetRecord> { first, second };
            var edges = new List<UnityResDBDependencyEdge>();

            switch (scenario)
            {
                case "duplicate-guid":
                    assets[1] = CreateAsset(first.Guid, second.Path, second.Name);
                    break;
                case "duplicate-path":
                    assets[1] = CreateAsset(second.Guid, first.Path, second.Name);
                    break;
                case "normalized-path":
                    assets[1] = CreateAsset(
                        second.Guid,
                        second.Path,
                        second.Name,
                        normalizedPath: "assets/wrong.asset");
                    break;
                case "dangling-edge":
                    edges.Add(new UnityResDBDependencyEdge(first.Guid, MissingGuid));
                    break;
                case "self-edge":
                    edges.Add(new UnityResDBDependencyEdge(first.Guid, first.Guid));
                    break;
                case "duplicate-edge":
                    edges.Add(new UnityResDBDependencyEdge(first.Guid, second.Guid));
                    edges.Add(new UnityResDBDependencyEdge(first.Guid, second.Guid));
                    break;
                default:
                    Assert.Fail("Unknown scenario: " + scenario);
                    break;
            }

            var snapshot = new UnityResDBSnapshot(settings, assets, edges);
            Assert.Throws<InvalidDataException>(() =>
                UnityResDBInMemoryReadIndex.FromSnapshot(snapshot, Generation));
        }

        [Test]
        public void QuerySessionsWithTheSameGuidDoNotShareState()
        {
            var otherSettings = CreateSettings(OtherProjectId);
            var otherCoverageSettings = CreateSettings(
                ProjectId,
                new[] { ".query-session-only" });
            var firstAsset = CreateAsset(
                TextureGuid,
                "Assets/ProjectA/First.asset",
                "First");
            var secondAsset = CreateAsset(
                TextureGuid,
                "Assets/ProjectB/Second.asset",
                "Second");
            var thirdAsset = CreateAsset(
                TextureGuid,
                "Assets/ProjectC/Third.asset",
                "Third");
            var first = UnityResDBInMemoryReadIndex.FromSnapshot(
                new UnityResDBSnapshot(
                    settings,
                    new[] { firstAsset },
                    Array.Empty<UnityResDBDependencyEdge>()),
                Generation);
            var second = UnityResDBInMemoryReadIndex.FromSnapshot(
                new UnityResDBSnapshot(
                    otherSettings,
                    new[] { secondAsset },
                    Array.Empty<UnityResDBDependencyEdge>()),
                OtherGeneration);
            var third = UnityResDBInMemoryReadIndex.FromSnapshot(
                new UnityResDBSnapshot(
                    otherCoverageSettings,
                    new[] { thirdAsset },
                    Array.Empty<UnityResDBDependencyEdge>()),
                Generation);

            Assert.That(first.Context.ProjectId, Is.Not.EqualTo(second.Context.ProjectId));
            Assert.That(first.Context.InstanceId, Is.Not.EqualTo(second.Context.InstanceId));
            Assert.That(first.Context.Generation, Is.Not.EqualTo(second.Context.Generation));
            Assert.That(first.Context.ProjectId, Is.EqualTo(third.Context.ProjectId));
            Assert.That(first.Context.InstanceId, Is.EqualTo(third.Context.InstanceId));
            Assert.That(first.Context.Generation, Is.EqualTo(third.Context.Generation));
            Assert.That(first.Context.SettingsHash, Is.Not.EqualTo(third.Context.SettingsHash));
            CollectionAssert.AreNotEqual(
                first.Context.Coverage.AdditionalExcludedExtensions,
                third.Context.Coverage.AdditionalExcludedExtensions);
            Assert.That(first.Get(TextureGuid).Asset.Path, Is.EqualTo(firstAsset.Path));
            Assert.That(second.Get(TextureGuid).Asset.Path, Is.EqualTo(secondAsset.Path));
            Assert.That(third.Get(TextureGuid).Asset.Path, Is.EqualTo(thirdAsset.Path));
            Assert.That(first.Search("ProjectB").Items, Is.Empty);
            Assert.That(second.Search("ProjectA").Items, Is.Empty);
            Assert.That(first.Search("ProjectC").Items, Is.Empty);
            Assert.That(third.Search("ProjectA").Items, Is.Empty);
        }

        [Test]
        public void CallerCollectionMutationDoesNotChangeAnExistingIndex()
        {
            var assets = CreateChainAssets().ToList();
            var edges = CreateChainEdges().ToList();
            var snapshot = new UnityResDBSnapshot(settings, assets, edges);
            var index = UnityResDBInMemoryReadIndex.FromSnapshot(snapshot, Generation);

            assets.Clear();
            edges.Clear();

            Assert.That(index.Search("example").Items, Has.Count.EqualTo(4));
            AssertGraph(
                index.Dependencies(SceneGuid, 3),
                (PrefabGuid, 1),
                (MaterialGuid, 2),
                (TextureGuid, 3));
        }

        private UnityResDBInMemoryReadIndex CreateChainIndex()
        {
            return UnityResDBInMemoryReadIndex.FromSnapshot(CreateChainSnapshot(), Generation);
        }

        private UnityResDBSnapshot CreateChainSnapshot(bool reverseInput = false)
        {
            var assets = CreateChainAssets().ToList();
            var edges = CreateChainEdges().ToList();
            if (reverseInput)
            {
                assets.Reverse();
                edges.Reverse();
            }

            return new UnityResDBSnapshot(settings, assets, edges);
        }

        private UnityResDBInMemoryReadIndex CreateIndex(
            IReadOnlyList<UnityResDBAssetRecord> assets,
            IReadOnlyList<UnityResDBDependencyEdge> edges)
        {
            return UnityResDBInMemoryReadIndex.FromSnapshot(
                new UnityResDBSnapshot(settings, assets.ToList(), edges.ToList()),
                Generation);
        }

        private static IEnumerable<UnityResDBAssetRecord> CreateChainAssets()
        {
            yield return CreateAsset(
                SceneGuid,
                "Assets/ResDBFixtures/Scenes/Example.unity",
                "Example");
            yield return CreateAsset(
                TextureGuid,
                "Assets/ResDBFixtures/Textures/Example.png",
                "Example");
            yield return CreateAsset(
                PrefabGuid,
                "Assets/ResDBFixtures/Prefabs/Example.prefab",
                "Example");
            yield return CreateAsset(
                MaterialGuid,
                "Assets/ResDBFixtures/Materials/Example.mat",
                "Example");
        }

        private static IEnumerable<UnityResDBDependencyEdge> CreateChainEdges()
        {
            yield return new UnityResDBDependencyEdge(SceneGuid, PrefabGuid);
            yield return new UnityResDBDependencyEdge(MaterialGuid, TextureGuid);
            yield return new UnityResDBDependencyEdge(PrefabGuid, MaterialGuid);
        }

        private static UnityResDBAssetRecord CreateAsset(
            string guid,
            string path,
            string name,
            string normalizedPath = null,
            string[] labels = null,
            string mainType = null,
            string importerType = null)
        {
            return new UnityResDBAssetRecord(
                guid,
                path,
                normalizedPath ?? path.Normalize(NormalizationForm.FormC).ToLowerInvariant(),
                name,
                Path.GetExtension(path).ToLowerInvariant(),
                mainType ?? "UnityEngine.CoreModule:UnityEngine.Object",
                importerType ?? "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                labels ?? Array.Empty<string>());
        }

        private static UnityResDBSettings CreateSettings(
            string projectId,
            string[] additionalExcludedExtensions = null)
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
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
                            UnityResDBJson.Array(
                                additionalExcludedExtensions ?? Array.Empty<string>()))))));
            return UnityResDBSettings.Parse(projectRoot, bytes);
        }

        private static void AssertConsecutiveGraphPages(
            UnityResDBQueryContext context,
            Func<int, int, UnityResDBQueryPage<UnityResDBGraphResult>> query)
        {
            var full = query(0, UnityResDBQueryLimits.MaxPageSize);
            var first = query(0, 2);
            var second = query(first.NextOffset.Value, 2);

            Assert.That(first.NextOffset, Is.EqualTo(2));
            Assert.That(first.HasMore, Is.True);
            Assert.That(second.NextOffset, Is.Null);
            Assert.That(second.HasMore, Is.False);
            CollectionAssert.AreEqual(
                full.Items.Select(ToGraphKey),
                first.Items.Concat(second.Items).Select(ToGraphKey));
            Assert.That(
                first.Items.Select(ToGraphKey).Intersect(second.Items.Select(ToGraphKey)),
                Is.Empty);
            Assert.That(first.Context, Is.SameAs(context));
            Assert.That(second.Context, Is.SameAs(context));
        }

        private static void AssertGraph(
            UnityResDBQueryPage<UnityResDBGraphResult> page,
            params (string Guid, int Depth)[] expected)
        {
            CollectionAssert.AreEqual(
                expected.Select(item => item.Guid + ":" + item.Depth),
                page.Items.Select(ToGraphKey));
        }

        private static string ToGraphKey(UnityResDBGraphResult result)
        {
            return result.Asset.Guid + ":" + result.Depth;
        }
    }
}
