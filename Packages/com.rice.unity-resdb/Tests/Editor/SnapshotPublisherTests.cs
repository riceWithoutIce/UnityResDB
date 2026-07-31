using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class SnapshotPublisherTests
    {
        private const string Generation = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
        private const string OldGeneration = "bbbbbbbb-bbbb-4bbb-9bbb-bbbbbbbbbbbb";
        private const string LoserGeneration = "cccccccc-cccc-4ccc-8ccc-cccccccccccc";
        private const string EmptySha256 =
            "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
        private const string AssetsSha256 =
            "bee5250511affbfe5c4f616cd3f73f9ecdd51ad334cfe28f9e02d2a72a7dca48";
        private const string EdgesSha256 =
            "f06ec1482f54bf7820b9458ffbc659721b39c1d41f650bc01209e2a5a46abf5b";

        private const string AssetsJsonl =
            "{\"extension\":\".png\",\"guid\":\"11111111111111111111111111111111\",\"importer_type\":\"UnityEditor.CoreModule:UnityEditor.TextureImporter\",\"labels\":[\"fixture\",\"texture\"],\"main_type\":\"UnityEngine.CoreModule:UnityEngine.Texture2D\",\"name\":\"Example\",\"normalized_path\":\"assets/resdbfixtures/textures/example.png\",\"path\":\"Assets/ResDBFixtures/Textures/Example.png\",\"record_type\":\"asset\",\"state\":\"present\"}\n" +
            "{\"extension\":\".mat\",\"guid\":\"22222222222222222222222222222222\",\"importer_type\":\"UnityEditor.CoreModule:UnityEditor.AssetImporter\",\"labels\":[\"fixture\",\"material\"],\"main_type\":\"UnityEngine.CoreModule:UnityEngine.Material\",\"name\":\"Example\",\"normalized_path\":\"assets/resdbfixtures/materials/example.mat\",\"path\":\"Assets/ResDBFixtures/Materials/Example.mat\",\"record_type\":\"asset\",\"state\":\"present\"}\n" +
            "{\"extension\":\".prefab\",\"guid\":\"33333333333333333333333333333333\",\"importer_type\":\"UnityEditor.CoreModule:UnityEditor.PrefabImporter\",\"labels\":[\"fixture\",\"prefab\"],\"main_type\":\"UnityEngine.CoreModule:UnityEngine.GameObject\",\"name\":\"Example\",\"normalized_path\":\"assets/resdbfixtures/prefabs/example.prefab\",\"path\":\"Assets/ResDBFixtures/Prefabs/Example.prefab\",\"record_type\":\"asset\",\"state\":\"present\"}\n" +
            "{\"extension\":\".unity\",\"guid\":\"44444444444444444444444444444444\",\"importer_type\":\"UnityEditor.CoreModule:UnityEditor.AssetImporter\",\"labels\":[\"fixture\",\"scene\"],\"main_type\":\"UnityEditor.CoreModule:UnityEditor.SceneAsset\",\"name\":\"Example\",\"normalized_path\":\"assets/resdbfixtures/scenes/example.unity\",\"path\":\"Assets/ResDBFixtures/Scenes/Example.unity\",\"record_type\":\"asset\",\"state\":\"present\"}\n";

        private const string EdgesJsonl =
            "{\"record_type\":\"dependency_edge\",\"relation_kind\":\"asset_database_direct\",\"source_guid\":\"22222222222222222222222222222222\",\"target_guid\":\"11111111111111111111111111111111\"}\n" +
            "{\"record_type\":\"dependency_edge\",\"relation_kind\":\"asset_database_direct\",\"source_guid\":\"33333333333333333333333333333333\",\"target_guid\":\"22222222222222222222222222222222\"}\n" +
            "{\"record_type\":\"dependency_edge\",\"relation_kind\":\"asset_database_direct\",\"source_guid\":\"44444444444444444444444444444444\",\"target_guid\":\"33333333333333333333333333333333\"}\n";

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
                "publisher",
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
        public void PopulatedSnapshotWritesExactJsonlManifestDescriptorsAndReadyState()
        {
            var snapshot = CreatePopulatedSnapshot();
            var expectedAssets = Encoding.UTF8.GetBytes(AssetsJsonl);
            var expectedEdges = Encoding.UTF8.GetBytes(EdgesJsonl);
            Assert.That(expectedAssets.LongLength, Is.EqualTo(1573));
            Assert.That(expectedEdges.LongLength, Is.EqualTo(516));
            Assert.That(UnityResDBJson.Sha256Hex(expectedAssets), Is.EqualTo(AssetsSha256));
            Assert.That(UnityResDBJson.Sha256Hex(expectedEdges), Is.EqualTo(EdgesSha256));

            using (var publisher = CreatePublisher(snapshot))
            {
                RunToReady(publisher);
                var assetsPath = Path.Combine(publisher.GenerationDirectory, "assets.jsonl");
                var edgesPath = Path.Combine(publisher.GenerationDirectory, "edges.jsonl");
                var manifestPath = Path.Combine(publisher.GenerationDirectory, "manifest.json");
                CollectionAssert.AreEqual(expectedAssets, File.ReadAllBytes(assetsPath));
                CollectionAssert.AreEqual(expectedEdges, File.ReadAllBytes(edgesPath));

                var assetsDescriptor = UnityResDBPayloadDescriptor.FromBytes(
                    "assets.jsonl", 4, expectedAssets);
                var edgesDescriptor = UnityResDBPayloadDescriptor.FromBytes(
                    "edges.jsonl", 3, expectedEdges);
                var expectedManifest = UnityResDBSnapshotManifest.Create(
                    settings,
                    Generation,
                    CreatedUtc,
                    assetsDescriptor,
                    edgesDescriptor).ToCanonicalBytes();
                var actualManifest = File.ReadAllBytes(manifestPath);
                CollectionAssert.AreEqual(expectedManifest, actualManifest);
                Assert.That(
                    publisher.ManifestSha256,
                    Is.EqualTo(UnityResDBJson.Sha256Hex(actualManifest)));

                var parsedManifest = UnityResDBSnapshotManifest.ParseCanonical(actualManifest);
                Assert.That(parsedManifest.Assets.RecordCount, Is.EqualTo(4));
                Assert.That(parsedManifest.Assets.ByteCount, Is.EqualTo(1573));
                Assert.That(parsedManifest.Assets.Sha256, Is.EqualTo(AssetsSha256));
                Assert.That(parsedManifest.DependencyEdges.RecordCount, Is.EqualTo(3));
                Assert.That(parsedManifest.DependencyEdges.ByteCount, Is.EqualTo(516));
                Assert.That(parsedManifest.DependencyEdges.Sha256, Is.EqualTo(EdgesSha256));

                publisher.Commit();
                Assert.That(publisher.IsComplete, Is.True, publisher.LastError);

                var state = LoadState();
                Assert.That(state.Phase, Is.EqualTo(UnityResDBProducerPhases.Ready));
                Assert.That(state.Dirty, Is.False);
                Assert.That(state.PendingCount, Is.Zero);
                Assert.That(state.StagingGeneration, Is.Null);
                Assert.That(state.Active, Is.Not.Null);
                Assert.That(state.Active.Generation, Is.EqualTo(Generation));
                Assert.That(state.Active.ProducedSequence, Is.Zero);
                Assert.That(state.Active.SnapshotManifestSha256, Is.EqualTo(publisher.ManifestSha256));
                Assert.That(state.Active.HeadManifestSha256, Is.EqualTo(publisher.ManifestSha256));
            }
        }

        [Test]
        public void EmptySnapshotWritesStrictlyEmptyPayloadFiles()
        {
            using (var publisher = CreatePublisher(CreateEmptySnapshot()))
            {
                RunToReady(publisher);
                var assets = File.ReadAllBytes(Path.Combine(
                    publisher.GenerationDirectory,
                    "assets.jsonl"));
                var edges = File.ReadAllBytes(Path.Combine(
                    publisher.GenerationDirectory,
                    "edges.jsonl"));
                Assert.That(assets, Is.Empty);
                Assert.That(edges, Is.Empty);

                var manifest = UnityResDBSnapshotManifest.ParseCanonical(File.ReadAllBytes(
                    Path.Combine(publisher.GenerationDirectory, "manifest.json")));
                Assert.That(manifest.Assets.RecordCount, Is.Zero);
                Assert.That(manifest.Assets.ByteCount, Is.Zero);
                Assert.That(manifest.Assets.Sha256, Is.EqualTo(EmptySha256));
                Assert.That(manifest.DependencyEdges.RecordCount, Is.Zero);
                Assert.That(manifest.DependencyEdges.ByteCount, Is.Zero);
                Assert.That(manifest.DependencyEdges.Sha256, Is.EqualTo(EmptySha256));
            }
        }

        [Test]
        public void PayloadOnlyGenerationResumesByValidatingExistingPayloads()
        {
            var snapshot = CreatePopulatedSnapshot();
            using (var interrupted = CreatePublisher(
                snapshot,
                point =>
                {
                    if (point == UnityResDBPublicationFaultPoint.BeforeManifestCommit)
                    {
                        throw new IOException("Injected manifest commit interruption.");
                    }
                }))
            {
                RunToFailed(interrupted);
            }

            var directory = GetGenerationDirectory(Generation);
            var assetsBefore = File.ReadAllBytes(Path.Combine(directory, "assets.jsonl"));
            var edgesBefore = File.ReadAllBytes(Path.Combine(directory, "edges.jsonl"));
            Assert.That(File.Exists(Path.Combine(directory, "manifest.json")), Is.False);

            using (var recovered = CreatePublisher(snapshot))
            {
                RunToReady(recovered);
                CollectionAssert.AreEqual(
                    assetsBefore,
                    File.ReadAllBytes(Path.Combine(directory, "assets.jsonl")));
                CollectionAssert.AreEqual(
                    edgesBefore,
                    File.ReadAllBytes(Path.Combine(directory, "edges.jsonl")));
                recovered.Commit();
                Assert.That(recovered.IsComplete, Is.True, recovered.LastError);
            }
        }

        [Test]
        public void ManifestOnlyCommitWindowResumesWithoutRewritingImmutableFiles()
        {
            var snapshot = CreatePopulatedSnapshot();
            byte[] assetsBefore;
            byte[] edgesBefore;
            byte[] manifestBefore;
            using (var interrupted = CreatePublisher(snapshot))
            {
                RunToReady(interrupted);
                assetsBefore = File.ReadAllBytes(Path.Combine(
                    interrupted.GenerationDirectory,
                    "assets.jsonl"));
                edgesBefore = File.ReadAllBytes(Path.Combine(
                    interrupted.GenerationDirectory,
                    "edges.jsonl"));
                manifestBefore = File.ReadAllBytes(Path.Combine(
                    interrupted.GenerationDirectory,
                    "manifest.json"));
            }

            using (var recovered = CreatePublisher(snapshot))
            {
                RunToReady(recovered);
                CollectionAssert.AreEqual(
                    assetsBefore,
                    File.ReadAllBytes(Path.Combine(recovered.GenerationDirectory, "assets.jsonl")));
                CollectionAssert.AreEqual(
                    edgesBefore,
                    File.ReadAllBytes(Path.Combine(recovered.GenerationDirectory, "edges.jsonl")));
                CollectionAssert.AreEqual(
                    manifestBefore,
                    File.ReadAllBytes(Path.Combine(recovered.GenerationDirectory, "manifest.json")));
                recovered.Commit();
                Assert.That(recovered.IsComplete, Is.True, recovered.LastError);
            }
        }

        [Test]
        public void AlreadyCommittedGenerationRecoversIdempotentlyWithoutStateReplacement()
        {
            var snapshot = CreatePopulatedSnapshot();
            using (var first = CreatePublisher(snapshot))
            {
                RunToReady(first);
                first.Commit();
                Assert.That(first.IsComplete, Is.True, first.LastError);
            }

            var statePath = Path.Combine(resDbRoot, "state", "producer-state.json");
            var stateBefore = File.ReadAllBytes(statePath);
            using (var recovered = CreatePublisher(snapshot))
            {
                DriveUntilStopped(recovered);
                Assert.That(recovered.IsComplete, Is.True, recovered.LastError);
                Assert.That(recovered.IsReadyToCommit, Is.False);
            }

            CollectionAssert.AreEqual(stateBefore, File.ReadAllBytes(statePath));
        }

        [Test]
        public void CommittedGenerationTamperingMarksProducerFailedWithoutChangingActive()
        {
            var snapshot = CreatePopulatedSnapshot();
            using (var first = CreatePublisher(snapshot))
            {
                RunToReady(first);
                first.Commit();
                Assert.That(first.IsComplete, Is.True, first.LastError);
            }

            var assetsPath = Path.Combine(GetGenerationDirectory(Generation), "assets.jsonl");
            using (var stream = new FileStream(
                assetsPath,
                FileMode.Append,
                FileAccess.Write,
                FileShare.None))
            {
                stream.WriteByte((byte)' ');
                stream.Flush(flushToDisk: true);
            }

            using (var recovered = CreatePublisher(snapshot))
            {
                RunToFailed(recovered);
            }

            var state = LoadState();
            Assert.That(state.Phase, Is.EqualTo(UnityResDBProducerPhases.Failed));
            Assert.That(state.Active, Is.Not.Null);
            Assert.That(state.Active.Generation, Is.EqualTo(Generation));
            Assert.That(state.StagingGeneration, Is.Null);
            Assert.That(state.LastError, Is.Not.Empty);
        }

        [TestCase("assets.jsonl")]
        [TestCase("edges.jsonl")]
        [TestCase("manifest.json")]
        public void ExistingGenerationTamperingIsRejected(string fileName)
        {
            var snapshot = CreatePopulatedSnapshot();
            using (var first = CreatePublisher(snapshot))
            {
                RunToReady(first);
            }

            var path = Path.Combine(GetGenerationDirectory(Generation), fileName);
            using (var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.None))
            {
                stream.WriteByte((byte)' ');
                stream.Flush(flushToDisk: true);
            }

            using (var recovered = CreatePublisher(snapshot))
            {
                RunToFailed(recovered);
                Assert.That(recovered.LastError, Is.Not.Empty);
            }

            Assert.That(File.ReadAllBytes(path)[new FileInfo(path).Length - 1], Is.EqualTo((byte)' '));
            Assert.That(LoadState().Phase, Is.EqualTo(UnityResDBProducerPhases.Failed));
        }

        [Test]
        public void ReadyStateCommitFailurePreservesThePreviousActiveGeneration()
        {
            var store = new UnityResDBProducerStateStore(settings, resDbRoot);
            var initial = store.LoadOrCreate();
            var building = store.WriteBuilding(initial, OldGeneration);
            var oldReady = store.WriteReady(building, OldGeneration, new string('a', 64));

            using (var publisher = CreatePublisher(
                CreatePopulatedSnapshot(),
                point =>
                {
                    if (point == UnityResDBPublicationFaultPoint.BeforeReadyStateCommit)
                    {
                        throw new IOException("Injected ready-state commit failure.");
                    }
                }))
            {
                RunToReady(publisher);
                publisher.Commit();
                Assert.That(publisher.IsFailed, Is.True);
                Assert.That(publisher.LastError, Does.Contain("Injected ready-state commit failure"));
            }

            var state = store.LoadOrCreate();
            Assert.That(state.Phase, Is.EqualTo(UnityResDBProducerPhases.Failed));
            Assert.That(state.Active, Is.EqualTo(oldReady.Active));
            Assert.That(state.Active.Generation, Is.EqualTo(OldGeneration));
            Assert.That(state.StagingGeneration, Is.EqualTo(Generation));
        }

        [TestCase(UnityResDBPublicationFaultPoint.BeforeAssetsCommit)]
        [TestCase(UnityResDBPublicationFaultPoint.BeforeEdgesCommit)]
        [TestCase(UnityResDBPublicationFaultPoint.BeforeManifestCommit)]
        [TestCase(UnityResDBPublicationFaultPoint.BeforeReadyStateCommit)]
        public void EveryPublicationFaultPreservesOldActiveAndSameGenerationRecovers(
            object faultPointValue)
        {
            var faultPoint = (UnityResDBPublicationFaultPoint)faultPointValue;
            var store = new UnityResDBProducerStateStore(settings, resDbRoot);
            var initial = store.LoadOrCreate();
            var oldBuilding = store.WriteBuilding(initial, OldGeneration);
            var oldReady = store.WriteReady(oldBuilding, OldGeneration, new string('a', 64));
            var snapshot = CreatePopulatedSnapshot();

            using (var interrupted = CreatePublisher(
                snapshot,
                point =>
                {
                    if (point == faultPoint)
                    {
                        throw new IOException("Injected publication fault at " + point + ".");
                    }
                }))
            {
                if (faultPoint == UnityResDBPublicationFaultPoint.BeforeReadyStateCommit)
                {
                    RunToReady(interrupted);
                    interrupted.Commit();
                    Assert.That(interrupted.IsFailed, Is.True, interrupted.LastError);
                }
                else
                {
                    RunToFailed(interrupted);
                }

                Assert.That(interrupted.Generation, Is.EqualTo(Generation));
            }

            var failed = store.LoadOrCreate();
            Assert.That(failed.Phase, Is.EqualTo(UnityResDBProducerPhases.Failed));
            Assert.That(failed.Active, Is.EqualTo(oldReady.Active));
            Assert.That(failed.Active.Generation, Is.EqualTo(OldGeneration));
            Assert.That(failed.StagingGeneration, Is.EqualTo(Generation));
            AssertNoOwnedTempFiles();

            using (var recovered = CreatePublisher(snapshot))
            {
                Assert.That(recovered.Generation, Is.EqualTo(Generation));
                RunToReady(recovered);

                var beforeCommit = store.LoadOrCreate();
                Assert.That(beforeCommit.Active, Is.EqualTo(oldReady.Active));
                Assert.That(beforeCommit.StagingGeneration, Is.EqualTo(Generation));
                recovered.Commit();
                Assert.That(recovered.IsComplete, Is.True, recovered.LastError);

                var ready = store.LoadOrCreate();
                Assert.That(ready.Phase, Is.EqualTo(UnityResDBProducerPhases.Ready));
                Assert.That(ready.Active, Is.Not.Null);
                Assert.That(ready.Active.Generation, Is.EqualTo(Generation));
                Assert.That(
                    ready.Active.SnapshotManifestSha256,
                    Is.EqualTo(recovered.ManifestSha256));
                Assert.That(ready.StagingGeneration, Is.Null);
            }

            AssertNoOwnedTempFiles();
        }

        [Test]
        public void SequentialStaleProducerStateWriteDoesNotOverwriteWinner()
        {
            var seedStore = new UnityResDBProducerStateStore(settings, resDbRoot);
            var initial = seedStore.LoadOrCreate();
            var oldBuilding = seedStore.WriteBuilding(initial, OldGeneration);
            seedStore.WriteReady(oldBuilding, OldGeneration, new string('a', 64));

            var winnerStore = new UnityResDBProducerStateStore(settings, resDbRoot);
            var staleStore = new UnityResDBProducerStateStore(settings, resDbRoot);
            var winnerView = winnerStore.LoadOrCreate();
            var staleView = staleStore.LoadOrCreate();
            var winner = winnerStore.WriteBuilding(winnerView, Generation);
            var statePath = Path.Combine(resDbRoot, "state", "producer-state.json");
            var winnerBytes = File.ReadAllBytes(statePath);

            var exception = Assert.Throws<InvalidOperationException>(() =>
                staleStore.WriteBuilding(staleView, LoserGeneration));
            Assert.That(exception.Message, Does.Contain("changed after it was loaded"));
            CollectionAssert.AreEqual(winnerBytes, File.ReadAllBytes(statePath));

            var persisted = winnerStore.LoadOrCreate();
            Assert.That(persisted, Is.EqualTo(winner));
            Assert.That(persisted.Active, Is.EqualTo(winnerView.Active));
            Assert.That(persisted.StagingGeneration, Is.EqualTo(Generation));
            AssertNoOwnedTempFiles();
        }

        [Test]
        public void PendingObservationAfterPublisherBaselineCannotBeClearedByCommit()
        {
            using (var publisher = CreatePublisher(CreateEmptySnapshot()))
            {
                RunToReady(publisher);
                var store = new UnityResDBProducerStateStore(settings, resDbRoot);
                var publishing = store.LoadOrCreate();
                var pending = store.WriteDirtyFence(publishing);

                publisher.Commit();

                Assert.That(publisher.IsFailed, Is.True, publisher.LastError);
                var persisted = store.LoadOrCreate();
                Assert.That(persisted, Is.EqualTo(pending));
                Assert.That(persisted.Dirty, Is.True);
                Assert.That(persisted.PendingCount, Is.EqualTo(1));
                Assert.That(persisted.Active, Is.Null);
            }
        }

        [Test]
        public void OlderProducerVersionStateRemainsWritableWithinProtocolVersionOne()
        {
            var stateDirectory = Path.Combine(resDbRoot, "state");
            Directory.CreateDirectory(stateDirectory);
            var previous = new UnityResDBProducerState(
                "0.0.9",
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                UnityResDBProducerPhases.Building,
                false,
                0,
                null,
                null,
                null);
            File.WriteAllBytes(
                Path.Combine(stateDirectory, "producer-state.json"),
                previous.ToCanonicalBytes());

            var store = new UnityResDBProducerStateStore(settings, resDbRoot);
            var loaded = store.LoadOrCreate();
            Assert.That(loaded.ProducerVersion, Is.EqualTo("0.0.9"));

            var building = store.WriteBuilding(loaded, Generation);
            Assert.That(
                building.ProducerVersion,
                Is.EqualTo(UnityResDBBuildEpoch.PackageVersion));
            Assert.That(building.StagingGeneration, Is.EqualTo(Generation));
        }

        [TestCase("path")]
        [TestCase("main_type")]
        [TestCase("label")]
        public void InvalidAssetProtocolFieldsFailBeforeGenerationArtifacts(string invalidField)
        {
            var path = invalidField == "path"
                ? "Assets\\Invalid.prefab"
                : "Assets/Invalid.prefab";
            var mainType = invalidField == "main_type"
                ? "invalid-type"
                : "UnityEngine.CoreModule:UnityEngine.GameObject";
            var labels = invalidField == "label"
                ? new[] { string.Empty }
                : new[] { "fixture" };
            var snapshot = new UnityResDBSnapshot(
                settings,
                new List<UnityResDBAssetRecord>
                {
                    new UnityResDBAssetRecord(
                        "11111111111111111111111111111111",
                        path,
                        "assets/invalid.prefab",
                        string.Empty,
                        ".prefab",
                        mainType,
                        "UnityEditor.CoreModule:UnityEditor.PrefabImporter",
                        labels)
                },
                new List<UnityResDBDependencyEdge>());

            using (var publisher = CreatePublisher(snapshot))
            {
                RunToFailed(publisher);
            }

            Assert.That(Directory.Exists(GetGenerationDirectory(Generation)), Is.False);
            Assert.That(LoadState().Phase, Is.EqualTo(UnityResDBProducerPhases.Failed));
        }

        [Test]
        public void PublisherRejectsResDbRootOutsideTheProjectLocalBoundary()
        {
            var outside = Path.Combine(
                projectRoot,
                "Library",
                "ResDB-outside",
                Guid.NewGuid().ToString("N"));

            Assert.Throws<InvalidDataException>(() => new UnityResDBSnapshotPublisher(
                settings,
                CreateEmptySnapshot(),
                Generation,
                outside,
                () => CreatedUtc));
            Assert.That(Directory.Exists(outside), Is.False);
        }

        [Test]
        public void ConcurrentImmutablePayloadCollisionIsRejectedWithoutOverwrite()
        {
            var collisionBytes = Encoding.UTF8.GetBytes("occupied\n");
            var assetsPath = Path.Combine(GetGenerationDirectory(Generation), "assets.jsonl");
            using (var publisher = CreatePublisher(
                CreateEmptySnapshot(),
                point =>
                {
                    if (point == UnityResDBPublicationFaultPoint.BeforeAssetsCommit)
                    {
                        File.WriteAllBytes(assetsPath, collisionBytes);
                    }
                }))
            {
                RunToFailed(publisher);
                Assert.That(
                    publisher.LastError,
                    Does.Contain("Immutable snapshot payload appeared during publication"));
            }

            CollectionAssert.AreEqual(collisionBytes, File.ReadAllBytes(assetsPath));
            Assert.That(
                Directory.GetFiles(GetGenerationDirectory(Generation), ".tmp-*"),
                Is.Empty);
        }

        [Test]
        public void StepHonorsMaxOperationsAcrossIndividualRecordWrites()
        {
            using (var publisher = CreatePublisher(CreatePopulatedSnapshot()))
            {
                publisher.Step(TimeSpan.FromMinutes(1), 1);
                Assert.That(publisher.ProcessedUnitCount, Is.EqualTo(1));
                Assert.That(
                    publisher.Phase,
                    Is.EqualTo(UnityResDBSnapshotPublicationPhase.ValidatingSnapshotAssets));
                Assert.That(publisher.GenerationDirectory, Is.Null);

                var before = publisher.ProcessedUnitCount;
                publisher.Step(TimeSpan.FromMinutes(1), 2);
                Assert.That(publisher.ProcessedUnitCount - before, Is.EqualTo(2));
                Assert.That(
                    publisher.Phase,
                    Is.EqualTo(UnityResDBSnapshotPublicationPhase.ValidatingSnapshotAssets));
                Assert.That(
                    Directory.Exists(GetGenerationDirectory(Generation)),
                    Is.False);

                before = publisher.ProcessedUnitCount;
                publisher.Step(TimeSpan.FromMinutes(1), 1);
                Assert.That(publisher.ProcessedUnitCount - before, Is.EqualTo(1));
                Assert.That(
                    publisher.Phase,
                    Is.EqualTo(UnityResDBSnapshotPublicationPhase.ValidatingSnapshotAssets));
                RunToReady(publisher);
            }
        }

        private UnityResDBSnapshotPublisher CreatePublisher(
            UnityResDBSnapshot snapshot,
            Action<UnityResDBPublicationFaultPoint> faultInjector = null)
        {
            return new UnityResDBSnapshotPublisher(
                settings,
                snapshot,
                Generation,
                resDbRoot,
                () => CreatedUtc,
                faultInjector);
        }

        private UnityResDBSnapshot CreatePopulatedSnapshot()
        {
            return new UnityResDBSnapshot(
                settings,
                new List<UnityResDBAssetRecord>
                {
                    new UnityResDBAssetRecord(
                        "11111111111111111111111111111111",
                        "Assets/ResDBFixtures/Textures/Example.png",
                        "assets/resdbfixtures/textures/example.png",
                        "Example",
                        ".png",
                        "UnityEngine.CoreModule:UnityEngine.Texture2D",
                        "UnityEditor.CoreModule:UnityEditor.TextureImporter",
                        new[] { "fixture", "texture" }),
                    new UnityResDBAssetRecord(
                        "22222222222222222222222222222222",
                        "Assets/ResDBFixtures/Materials/Example.mat",
                        "assets/resdbfixtures/materials/example.mat",
                        "Example",
                        ".mat",
                        "UnityEngine.CoreModule:UnityEngine.Material",
                        "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                        new[] { "fixture", "material" }),
                    new UnityResDBAssetRecord(
                        "33333333333333333333333333333333",
                        "Assets/ResDBFixtures/Prefabs/Example.prefab",
                        "assets/resdbfixtures/prefabs/example.prefab",
                        "Example",
                        ".prefab",
                        "UnityEngine.CoreModule:UnityEngine.GameObject",
                        "UnityEditor.CoreModule:UnityEditor.PrefabImporter",
                        new[] { "fixture", "prefab" }),
                    new UnityResDBAssetRecord(
                        "44444444444444444444444444444444",
                        "Assets/ResDBFixtures/Scenes/Example.unity",
                        "assets/resdbfixtures/scenes/example.unity",
                        "Example",
                        ".unity",
                        "UnityEditor.CoreModule:UnityEditor.SceneAsset",
                        "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                        new[] { "fixture", "scene" })
                },
                new List<UnityResDBDependencyEdge>
                {
                    new UnityResDBDependencyEdge(
                        "22222222222222222222222222222222",
                        "11111111111111111111111111111111"),
                    new UnityResDBDependencyEdge(
                        "33333333333333333333333333333333",
                        "22222222222222222222222222222222"),
                    new UnityResDBDependencyEdge(
                        "44444444444444444444444444444444",
                        "33333333333333333333333333333333")
                });
        }

        private UnityResDBSnapshot CreateEmptySnapshot()
        {
            return new UnityResDBSnapshot(
                settings,
                new List<UnityResDBAssetRecord>(),
                new List<UnityResDBDependencyEdge>());
        }

        private UnityResDBProducerState LoadState()
        {
            return new UnityResDBProducerStateStore(settings, resDbRoot).LoadOrCreate();
        }

        private void AssertNoOwnedTempFiles()
        {
            var tempFiles = Directory.Exists(resDbRoot)
                ? Directory.GetFiles(resDbRoot, ".tmp-*", SearchOption.AllDirectories)
                : Array.Empty<string>();
            Assert.That(tempFiles, Is.Empty);
        }

        private string GetGenerationDirectory(string generation)
        {
            return Path.Combine(resDbRoot, "export", "snapshots", generation);
        }

        private static void RunToReady(UnityResDBSnapshotPublisher publisher)
        {
            DriveUntilStopped(publisher);
            Assert.That(publisher.IsReadyToCommit, Is.True, publisher.LastError);
        }

        private static void RunToFailed(UnityResDBSnapshotPublisher publisher)
        {
            DriveUntilStopped(publisher);
            Assert.That(publisher.IsFailed, Is.True, publisher.LastError);
        }

        private static void DriveUntilStopped(UnityResDBSnapshotPublisher publisher)
        {
            var steps = 0;
            while (!publisher.IsReadyToCommit && !publisher.IsComplete && !publisher.IsFailed &&
                steps < 10000)
            {
                publisher.Step(TimeSpan.Zero, 1);
                steps++;
            }

            Assert.That(steps, Is.LessThan(10000), publisher.LastError);
            Assert.That(
                publisher.IsReadyToCommit || publisher.IsComplete || publisher.IsFailed,
                Is.True,
                publisher.LastError);
        }
    }
}
