using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class PublishedSnapshotReaderTests
    {
        private const string Generation = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
        private const string OtherGeneration = "bbbbbbbb-bbbb-4bbb-9bbb-bbbbbbbbbbbb";
        private const string OrphanGeneration = "cccccccc-cccc-4ccc-accc-cccccccccccc";
        private const string OtherProjectId = "dddddddd-dddd-4ddd-addd-dddddddddddd";
        private const string OtherInstanceId =
            "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        private const string OtherSettingsHash =
            "cccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccc";
        private const string OtherManifestHash =
            "dddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddd";
        private const string TextureGuid = "11111111111111111111111111111111";
        private const string MaterialGuid = "22222222222222222222222222222222";
        private const string PrefabGuid = "33333333333333333333333333333333";
        private const string SceneGuid = "44444444444444444444444444444444";
        private const string MissingGuid = "ffffffffffffffffffffffffffffffff";

        private static readonly DateTime CreatedUtc =
            new DateTime(2026, 7, 21, 0, 0, 0, DateTimeKind.Utc);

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
                "reader",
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
        public void PopulatedActiveSnapshotLoadsIntoAManifestBoundQueryIndex()
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);

            var published = CreateReader().ReadActive();
            var index = UnityResDBInMemoryReadIndex.FromPublishedSnapshot(published);

            Assert.That(published.Assets, Has.Count.EqualTo(4));
            Assert.That(published.DependencyEdges, Has.Count.EqualTo(3));
            Assert.That(
                published.ManifestSha256,
                Is.EqualTo(published.ProducerState.Active.SnapshotManifestSha256));
            Assert.That(index.Context.ProjectId, Is.EqualTo(published.Manifest.ProjectId));
            Assert.That(index.Context.InstanceId, Is.EqualTo(published.Manifest.InstanceId));
            Assert.That(index.Context.SettingsHash, Is.EqualTo(published.Manifest.SettingsHash));
            Assert.That(index.Context.Generation, Is.EqualTo(Generation));
            Assert.That(index.Context.Sequence, Is.Zero);
            CollectionAssert.AreEqual(
                new[] { PrefabGuid, MaterialGuid, TextureGuid },
                index.Dependencies(SceneGuid, 3).Items.Select(item => item.Asset.Guid));
            CollectionAssert.AreEqual(
                new[] { MaterialGuid, PrefabGuid, SceneGuid },
                index.References(TextureGuid, 3).Items.Select(item => item.Asset.Guid));
        }

        [Test]
        public void EmptyActiveSnapshotLoadsWithoutManufacturingRecords()
        {
            PublishReady(settings, CreateEmptySnapshot(settings), Generation);

            var published = CreateReader().ReadActive();
            var index = UnityResDBInMemoryReadIndex.FromPublishedSnapshot(published);

            Assert.That(published.Assets, Is.Empty);
            Assert.That(published.DependencyEdges, Is.Empty);
            Assert.That(index.Search("anything").Items, Is.Empty);
            Assert.That(index.Get(MissingGuid).Found, Is.False);
        }

        [Test]
        public void TwoDeltaSequencesApplyInOrderAndBindQueriesToTheActiveSequence()
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);
            PublishTwoMaterialMoves();

            var published = CreateReader().ReadActive();
            var index = UnityResDBInMemoryReadIndex.FromPublishedSnapshot(published);

            Assert.That(published.Sequence, Is.EqualTo(2));
            Assert.That(published.HeadManifestSha256, Is.EqualTo(
                published.ProducerState.Active.HeadManifestSha256));
            Assert.That(index.Context.Sequence, Is.EqualTo(2));
            Assert.That(
                index.Get(MaterialGuid).Asset.Path,
                Is.EqualTo("Assets/ResDBFixtures/Materials/FinalExample.mat"));
            CollectionAssert.AreEqual(
                new[] { PrefabGuid, MaterialGuid },
                index.Dependencies(SceneGuid, 3).Items.Select(item => item.Asset.Guid));
            Assert.That(index.References(TextureGuid, 3).Items, Is.Empty);
        }

        [Test]
        public void MissingIntermediateDeltaPayloadFailsClosedWithoutFallingBackToTheSnapshot()
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);
            PublishTwoMaterialMoves();
            File.Delete(Path.Combine(
                resDbRoot,
                "export",
                "deltas",
                Generation,
                "1",
                UnityResDBPayloadDescriptor.OperationsFileName));

            AssertRejectedWithoutMutation<InvalidDataException>(() => CreateReader().ReadActive());
        }

        [TestCase("missing-state")]
        [TestCase("null-active")]
        public void MissingStateOrActiveIsExplicitlyUnavailable(string scenario)
        {
            if (scenario == "null-active")
            {
                new UnityResDBProducerStateStore(settings, resDbRoot).LoadOrCreate();
            }

            AssertRejectedWithoutMutation<UnityResDBPublishedSnapshotUnavailableException>(
                () => CreateReader().ReadActive());
        }

        [TestCase("building")]
        [TestCase("failed")]
        public void OldActiveRemainsReadableWhileReplacementStateAndArtifactsExist(string phase)
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);
            var replacementSettings = CreateSettings(
                settings.ProjectId,
                new[] { ".reader-replacement" });
            var store = new UnityResDBProducerStateStore(replacementSettings, resDbRoot);
            var ready = store.LoadOrCreate();
            var building = store.WriteBuilding(ready, OtherGeneration);
            if (phase == "failed")
            {
                store.WriteFailed(building, OtherGeneration, "replacement failed");
            }

            WriteOrphanArtifact(OtherGeneration);
            WriteOrphanArtifact(OrphanGeneration);

            var published = new UnityResDBPublishedSnapshotReader(
                replacementSettings,
                resDbRoot).ReadActive();
            var index = UnityResDBInMemoryReadIndex.FromPublishedSnapshot(published);

            Assert.That(published.Manifest.Generation, Is.EqualTo(Generation));
            Assert.That(published.Manifest.SettingsHash, Is.EqualTo(settings.SettingsHash));
            Assert.That(published.Manifest.SettingsHash, Is.Not.EqualTo(replacementSettings.SettingsHash));
            Assert.That(index.Context.SettingsHash, Is.EqualTo(settings.SettingsHash));
            Assert.That(index.Context.Coverage.ComputeSettingsHash(), Is.EqualTo(settings.SettingsHash));
            Assert.That(index.Get(TextureGuid).Found, Is.True);
        }

        [TestCase("manifest.json")]
        [TestCase("assets.jsonl")]
        [TestCase("edges.jsonl")]
        public void MissingActiveArtifactFailsWithoutFallingBackToOlderGeneration(string fileName)
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);
            PublishReady(settings, CreatePopulatedSnapshot(settings), OtherGeneration);
            File.Delete(Path.Combine(GetGenerationDirectory(OtherGeneration), fileName));

            AssertRejectedWithoutMutation<InvalidDataException>(() => CreateReader().ReadActive());
        }

        [TestCase("manifest-sha")]
        [TestCase("generation")]
        [TestCase("settings")]
        [TestCase("sequence")]
        [TestCase("manifest-project")]
        [TestCase("manifest-instance")]
        [TestCase("coverage")]
        public void ActiveAndManifestIdentityFaultsFailClosed(string scenario)
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);
            switch (scenario)
            {
                case "manifest-sha":
                    RewriteState(state => CopyState(
                        state,
                        active: UnityResDBProducerActive.ForSnapshot(
                            state.Active.Generation,
                            state.Active.SettingsHash,
                            OtherManifestHash)));
                    break;
                case "generation":
                    Directory.Move(
                        GetGenerationDirectory(Generation),
                        GetGenerationDirectory(OtherGeneration));
                    RewriteState(state => CopyState(
                        state,
                        active: UnityResDBProducerActive.ForSnapshot(
                            OtherGeneration,
                            state.Active.SettingsHash,
                            state.Active.SnapshotManifestSha256)));
                    break;
                case "settings":
                    RewriteState(state => CopyState(
                        state,
                        settingsHash: OtherSettingsHash,
                        active: UnityResDBProducerActive.ForSnapshot(
                            state.Active.Generation,
                            OtherSettingsHash,
                            state.Active.SnapshotManifestSha256)));
                    break;
                case "sequence":
                    RewriteState(state => CopyState(
                        state,
                        active: new UnityResDBProducerActive(
                            state.Active.Generation,
                            state.Active.SettingsHash,
                            state.Active.SnapshotManifestSha256,
                            1,
                            OtherManifestHash)));
                    break;
                case "manifest-project":
                    RewriteManifestAndReseal(root => root["project_id"] = OtherProjectId);
                    break;
                case "manifest-instance":
                    RewriteManifestAndReseal(root => root["instance_id"] = OtherInstanceId);
                    break;
                case "coverage":
                    RewriteManifestAndReseal(root =>
                    {
                        var coverage = RequireObject(root["coverage"]);
                        coverage["additional_excluded_extensions"] =
                            UnityResDBJson.Array(new[] { ".reader-mismatch" });
                    });
                    break;
                default:
                    Assert.Fail("Unknown scenario: " + scenario);
                    break;
            }

            AssertRejectedWithoutMutation<InvalidDataException>(() => CreateReader().ReadActive());
        }

        [TestCase("producer-state")]
        [TestCase("manifest")]
        public void NonCanonicalControlDocumentsAreRejected(string document)
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);
            if (document == "producer-state")
            {
                var path = GetStatePath();
                File.WriteAllBytes(path, AddSpaceBeforeFinalLf(File.ReadAllBytes(path)));
            }
            else
            {
                var path = GetManifestPath(Generation);
                var bytes = AddSpaceBeforeFinalLf(File.ReadAllBytes(path));
                File.WriteAllBytes(path, bytes);
                ResealActiveManifestHash(UnityResDBJson.Sha256Hex(bytes));
            }

            AssertRejectedWithoutMutation<InvalidDataException>(() => CreateReader().ReadActive());
        }

        [TestCase("assets", "count")]
        [TestCase("assets", "bytes")]
        [TestCase("assets", "sha")]
        [TestCase("edges", "count")]
        [TestCase("edges", "bytes")]
        [TestCase("edges", "sha")]
        public void PayloadDescriptorFaultsAreRejected(string payload, string field)
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);
            RewriteManifestAndReseal(root =>
            {
                var descriptor = RequireObject(root[GetManifestPayloadMember(payload)]);
                switch (field)
                {
                    case "count":
                        descriptor["record_count"] = (long)descriptor["record_count"] + 1;
                        break;
                    case "bytes":
                        descriptor["byte_count"] = (long)descriptor["byte_count"] + 1;
                        break;
                    case "sha":
                        descriptor["sha256"] = OtherManifestHash;
                        break;
                }
            });

            AssertRejectedWithoutMutation<InvalidDataException>(() => CreateReader().ReadActive());
        }

        [TestCase("bom")]
        [TestCase("crlf")]
        [TestCase("blank")]
        [TestCase("missing-lf")]
        [TestCase("non-jcs")]
        [TestCase("duplicate-key")]
        public void JsonlByteAndCanonicalFaultsAreRejectedAfterDescriptorValidation(string scenario)
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);
            var bytes = File.ReadAllBytes(GetPayloadPath(Generation, "assets"));
            switch (scenario)
            {
                case "bom":
                    bytes = new byte[] { 0xef, 0xbb, 0xbf }.Concat(bytes).ToArray();
                    break;
                case "crlf":
                    bytes = Encoding.UTF8.GetBytes(
                        Encoding.UTF8.GetString(bytes).Replace("\n", "\r\n"));
                    break;
                case "blank":
                    bytes = new byte[] { (byte)'\n' }.Concat(bytes).ToArray();
                    break;
                case "missing-lf":
                    bytes = bytes.Take(bytes.Length - 1).ToArray();
                    break;
                case "non-jcs":
                    bytes = AddSpaceBeforeFirstLf(bytes);
                    break;
                case "duplicate-key":
                    bytes = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes).Replace(
                        "{\"extension\":",
                        "{\"extension\":\".png\",\"extension\":"));
                    break;
            }

            RewritePayloadAndReseal("assets", bytes);
            AssertRejectedWithoutMutation<InvalidDataException>(() => CreateReader().ReadActive());
        }

        [TestCase("guid-order")]
        [TestCase("duplicate-path")]
        [TestCase("label-order")]
        [TestCase("normalized-path")]
        [TestCase("extension")]
        [TestCase("coverage")]
        public void AssetSemanticFaultsAreRejectedAfterCanonicalValidation(string scenario)
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);
            var records = ReadCanonicalRecords(GetPayloadPath(Generation, "assets"), "assets");
            switch (scenario)
            {
                case "guid-order":
                    var first = records[0];
                    records[0] = records[1];
                    records[1] = first;
                    break;
                case "duplicate-path":
                    CopyPathFields(records[0], records[1]);
                    break;
                case "label-order":
                    records[0]["labels"] = UnityResDBJson.Array(new[] { "z", "a" });
                    break;
                case "normalized-path":
                    records[0]["normalized_path"] = "assets/wrong.png";
                    break;
                case "extension":
                    records[0]["extension"] = ".wrong";
                    break;
                case "coverage":
                    SetPath(records[0], "Packages/com.rice.unity-resdb/Outside.png");
                    break;
            }

            RewriteCanonicalRecordsAndReseal("assets", records);
            AssertRejectedWithoutMutation<InvalidDataException>(() => CreateReader().ReadActive());
        }

        [TestCase("edge-order")]
        [TestCase("duplicate")]
        [TestCase("dangling")]
        [TestCase("self")]
        [TestCase("relation")]
        public void EdgeAndGraphFaultsAreRejectedAfterCanonicalValidation(string scenario)
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);
            var records = ReadCanonicalRecords(GetPayloadPath(Generation, "edges"), "edges");
            switch (scenario)
            {
                case "edge-order":
                    var first = records[0];
                    records[0] = records[1];
                    records[1] = first;
                    break;
                case "duplicate":
                    records[1] = CloneObject(records[0]);
                    break;
                case "dangling":
                    records[0]["target_guid"] = MissingGuid;
                    break;
                case "self":
                    records[0]["target_guid"] = records[0]["source_guid"];
                    break;
                case "relation":
                    records[0]["relation_kind"] = "inferred";
                    break;
            }

            RewriteCanonicalRecordsAndReseal("edges", records);
            AssertRejectedWithoutMutation<InvalidDataException>(() => CreateReader().ReadActive());
        }

        [TestCase("project")]
        [TestCase("instance")]
        public void ProducerStateFromAnotherProjectOrCheckoutIsRejected(string field)
        {
            PublishReady(settings, CreatePopulatedSnapshot(settings), Generation);
            RewriteState(state => CopyState(
                state,
                projectId: field == "project" ? OtherProjectId : state.ProjectId,
                instanceId: field == "instance" ? OtherInstanceId : state.InstanceId));

            AssertRejectedWithoutMutation<InvalidDataException>(() => CreateReader().ReadActive());
        }

        [Test]
        public void ReaderRejectsAResDbRootOutsideTheSelectedProjectBoundary()
        {
            var outside = Path.Combine(
                projectRoot,
                "Library",
                "ResDB-outside",
                Guid.NewGuid().ToString("N"));

            Assert.Throws<InvalidDataException>(() =>
                new UnityResDBPublishedSnapshotReader(settings, outside));
            Assert.That(Directory.Exists(outside), Is.False);
        }

        private UnityResDBPublishedSnapshotReader CreateReader()
        {
            return new UnityResDBPublishedSnapshotReader(settings, resDbRoot);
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

        private void PublishTwoMaterialMoves()
        {
            var firstPath = "Assets/ResDBFixtures/Materials/MovedExample.mat";
            var secondPath = "Assets/ResDBFixtures/Materials/FinalExample.mat";
            PublishDeltaAndReady(new UnityResDBDelta(new IUnityResDBDeltaOperation[]
            {
                new UnityResDBPutAssetOperation(
                    "Assets/ResDBFixtures/Materials/Example.mat",
                    CreateAsset(
                        MaterialGuid,
                        firstPath,
                        ".mat",
                        "UnityEngine.CoreModule:UnityEngine.Material",
                        "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                        new[] { "fixture", "material" }),
                    new[] { TextureGuid })
            }));
            PublishDeltaAndReady(new UnityResDBDelta(new IUnityResDBDeltaOperation[]
            {
                new UnityResDBPutAssetOperation(
                    firstPath,
                    CreateAsset(
                        MaterialGuid,
                        secondPath,
                        ".mat",
                        "UnityEngine.CoreModule:UnityEngine.Material",
                        "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                        new[] { "fixture", "material" }),
                    Array.Empty<string>())
            }));
        }

        private UnityResDBProducerState PublishDeltaAndReady(UnityResDBDelta delta)
        {
            var stateStore = new UnityResDBProducerStateStore(settings, resDbRoot);
            var dirty = stateStore.WriteDirtyFence(stateStore.LoadOrCreate());
            var reconciling = stateStore.WriteReconciling(dirty);
            var published = new UnityResDBDeltaPublisher(
                settings,
                resDbRoot,
                () => CreatedUtc.AddSeconds(reconciling.Active.ProducedSequence + 1)).Publish(
                    delta,
                    reconciling.Active);
            var advanced = stateStore.WritePublishedDelta(reconciling, published.Active);
            return stateStore.WriteAcknowledged(advanced, 0);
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
                        "UnityEditor.CoreModule:UnityEditor.TextureImporter",
                        new[] { "fixture", "texture" }),
                    CreateAsset(
                        MaterialGuid,
                        "Assets/ResDBFixtures/Materials/Example.mat",
                        ".mat",
                        "UnityEngine.CoreModule:UnityEngine.Material",
                        "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                        new[] { "fixture", "material" }),
                    CreateAsset(
                        PrefabGuid,
                        "Assets/ResDBFixtures/Prefabs/Example.prefab",
                        ".prefab",
                        "UnityEngine.CoreModule:UnityEngine.GameObject",
                        "UnityEditor.CoreModule:UnityEditor.PrefabImporter",
                        new[] { "fixture", "prefab" }),
                    CreateAsset(
                        SceneGuid,
                        "Assets/ResDBFixtures/Scenes/Example.unity",
                        ".unity",
                        "UnityEditor.CoreModule:UnityEditor.SceneAsset",
                        "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                        new[] { "fixture", "scene" })
                },
                new List<UnityResDBDependencyEdge>
                {
                    new UnityResDBDependencyEdge(MaterialGuid, TextureGuid),
                    new UnityResDBDependencyEdge(PrefabGuid, MaterialGuid),
                    new UnityResDBDependencyEdge(SceneGuid, PrefabGuid)
                });
        }

        private static UnityResDBSnapshot CreateEmptySnapshot(UnityResDBSettings owner)
        {
            return new UnityResDBSnapshot(
                owner,
                new List<UnityResDBAssetRecord>(),
                new List<UnityResDBDependencyEdge>());
        }

        private static UnityResDBAssetRecord CreateAsset(
            string guid,
            string path,
            string extension,
            string mainType,
            string importerType,
            string[] labels)
        {
            return new UnityResDBAssetRecord(
                guid,
                path,
                path.Normalize(NormalizationForm.FormC).ToLowerInvariant(),
                "Example",
                extension,
                mainType,
                importerType,
                labels);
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

        private void RewritePayloadAndReseal(string payload, byte[] bytes)
        {
            File.WriteAllBytes(GetPayloadPath(Generation, payload), bytes);
            RewriteManifestAndReseal(root =>
            {
                root[GetManifestPayloadMember(payload)] = new UnityResDBPayloadDescriptor(
                    GetPayloadFileName(payload),
                    bytes.LongCount(value => value == (byte)'\n'),
                    bytes.LongLength,
                    UnityResDBJson.Sha256Hex(bytes)).ToJsonObject();
            });
        }

        private void RewriteCanonicalRecordsAndReseal(
            string payload,
            IList<IDictionary<string, object>> records)
        {
            using (var stream = new MemoryStream())
            {
                foreach (var record in records)
                {
                    var bytes = UnityResDBJson.Serialize(record, appendLf: true);
                    stream.Write(bytes, 0, bytes.Length);
                }

                RewritePayloadAndReseal(payload, stream.ToArray());
            }
        }

        private void RewriteManifestAndReseal(Action<IDictionary<string, object>> mutate)
        {
            var root = RequireObject(UnityResDBJson.Parse(File.ReadAllBytes(GetManifestPath(Generation))));
            mutate(root);
            var bytes = UnityResDBJson.Serialize(root, appendLf: true);
            File.WriteAllBytes(GetManifestPath(Generation), bytes);
            ResealActiveManifestHash(UnityResDBJson.Sha256Hex(bytes));
        }

        private void ResealActiveManifestHash(string manifestSha256)
        {
            RewriteState(state => CopyState(
                state,
                active: UnityResDBProducerActive.ForSnapshot(
                    state.Active.Generation,
                    state.Active.SettingsHash,
                    manifestSha256)));
        }

        private void RewriteState(Func<UnityResDBProducerState, UnityResDBProducerState> mutate)
        {
            var state = UnityResDBProducerState.ParseCanonical(File.ReadAllBytes(GetStatePath()));
            File.WriteAllBytes(GetStatePath(), mutate(state).ToCanonicalBytes());
        }

        private static UnityResDBProducerState CopyState(
            UnityResDBProducerState state,
            string projectId = null,
            string instanceId = null,
            string settingsHash = null,
            UnityResDBProducerActive active = null)
        {
            return new UnityResDBProducerState(
                state.ProducerVersion,
                projectId ?? state.ProjectId,
                instanceId ?? state.InstanceId,
                settingsHash ?? state.SettingsHash,
                state.Phase,
                state.Dirty,
                state.PendingCount,
                active ?? state.Active,
                state.StagingGeneration,
                state.LastError);
        }

        private static List<IDictionary<string, object>> ReadCanonicalRecords(
            string path,
            string context)
        {
            var bytes = File.ReadAllBytes(path);
            var result = new List<IDictionary<string, object>>();
            var start = 0;
            for (var index = 0; index < bytes.Length; index++)
            {
                if (bytes[index] != (byte)'\n')
                {
                    continue;
                }

                var record = new byte[index - start + 1];
                Buffer.BlockCopy(bytes, start, record, 0, record.Length);
                result.Add(UnityResDBProtocol.ParseCanonicalObject(
                    record,
                    context + " record " + result.Count));
                start = index + 1;
            }

            Assert.That(start, Is.EqualTo(bytes.Length));
            return result;
        }

        private static IDictionary<string, object> CloneObject(IDictionary<string, object> value)
        {
            return RequireObject(UnityResDBJson.Parse(UnityResDBJson.Serialize(value)));
        }

        private static void CopyPathFields(
            IDictionary<string, object> source,
            IDictionary<string, object> target)
        {
            target["path"] = source["path"];
            target["normalized_path"] = source["normalized_path"];
            target["extension"] = source["extension"];
        }

        private static void SetPath(IDictionary<string, object> record, string path)
        {
            record["path"] = path;
            record["normalized_path"] = path.Normalize(NormalizationForm.FormC).ToLowerInvariant();
            record["extension"] = Path.GetExtension(path).ToLowerInvariant();
        }

        private static IDictionary<string, object> RequireObject(object value)
        {
            return UnityResDBJson.RequireObject(value, "test mutation");
        }

        private void WriteOrphanArtifact(string generation)
        {
            var directory = GetGenerationDirectory(generation);
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "manifest.json"), "orphan\n");
        }

        private void AssertRejectedWithoutMutation<TException>(TestDelegate read)
            where TException : Exception
        {
            var before = CaptureTree();
            Assert.Throws<TException>(read);
            CollectionAssert.AreEqual(before, CaptureTree());
        }

        private string[] CaptureTree()
        {
            if (!Directory.Exists(resDbRoot))
            {
                return Array.Empty<string>();
            }

            return Directory.GetFiles(resDbRoot, "*", SearchOption.AllDirectories)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(path =>
                    path.Substring(resDbRoot.Length).Replace('\\', '/') + "|" +
                    new FileInfo(path).Length.ToString(CultureInfo.InvariantCulture) + "|" +
                    UnityResDBJson.Sha256Hex(path))
                .ToArray();
        }

        private string GetStatePath()
        {
            return Path.Combine(resDbRoot, "state", "producer-state.json");
        }

        private string GetGenerationDirectory(string generation)
        {
            return Path.Combine(resDbRoot, "export", "snapshots", generation);
        }

        private string GetManifestPath(string generation)
        {
            return Path.Combine(GetGenerationDirectory(generation), "manifest.json");
        }

        private string GetPayloadPath(string generation, string payload)
        {
            return Path.Combine(GetGenerationDirectory(generation), GetPayloadFileName(payload));
        }

        private static string GetManifestPayloadMember(string payload)
        {
            return payload == "assets" ? "assets" : "dependency_edges";
        }

        private static string GetPayloadFileName(string payload)
        {
            return payload == "assets" ? "assets.jsonl" : "edges.jsonl";
        }

        private static byte[] AddSpaceBeforeFinalLf(byte[] bytes)
        {
            Assert.That(bytes.Last(), Is.EqualTo((byte)'\n'));
            return bytes.Take(bytes.Length - 1)
                .Concat(new[] { (byte)' ', (byte)'\n' })
                .ToArray();
        }

        private static byte[] AddSpaceBeforeFirstLf(byte[] bytes)
        {
            var index = Array.IndexOf(bytes, (byte)'\n');
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            return bytes.Take(index)
                .Concat(new[] { (byte)' ', (byte)'\n' })
                .Concat(bytes.Skip(index + 1))
                .ToArray();
        }
    }
}
