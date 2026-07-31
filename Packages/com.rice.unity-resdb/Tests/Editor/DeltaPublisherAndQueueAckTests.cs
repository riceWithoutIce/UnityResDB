using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class DeltaPublisherAndQueueAckTests
    {
        private const string Generation = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
        private const string SnapshotManifestSha256 =
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string PublishedHeadSha256 =
            "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        private const string EmptySha256 =
            "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
        private const string FirstBatchId = "bbbbbbbb-bbbb-4bbb-9bbb-bbbbbbbbbbbb";
        private const string SecondBatchId = "cccccccc-cccc-4ccc-8ccc-cccccccccccc";

        private static readonly DateTime CreatedUtc =
            new DateTime(2026, 7, 22, 0, 0, 0, DateTimeKind.Utc);

        private UnityResDBProducerActive baseActive;
        private UnityResDBProducerState readyState;
        private string resDbRoot;
        private UnityResDBChangeQueueStore queueStore;
        private UnityResDBSettings settings;
        private UnityResDBProducerStateStore stateStore;

        [SetUp]
        public void SetUp()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            settings = UnityResDBSettings.Load(projectRoot);
            resDbRoot = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "tests",
                "delta-publisher-ack",
                Guid.NewGuid().ToString("N"));
            stateStore = new UnityResDBProducerStateStore(settings, resDbRoot);
            queueStore = new UnityResDBChangeQueueStore(settings, resDbRoot);
            baseActive = UnityResDBProducerActive.ForSnapshot(
                Generation,
                settings.SettingsHash,
                SnapshotManifestSha256);
            readyState = stateStore.WriteReady(stateStore.LoadOrCreate(), baseActive);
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
        public void EmptyDeltaWritesExactArtifactsAndConstructsNextActivePointer()
        {
            var reconciling = PrepareReconcilingState();
            var stateBeforePublish = File.ReadAllBytes(stateStore.StatePath);
            var delta = new UnityResDBDelta(Array.Empty<IUnityResDBDeltaOperation>());

            var published = CreatePublisher().Publish(delta, baseActive);

            var operationsPath = Path.Combine(published.Directory, "operations.jsonl");
            var manifestPath = Path.Combine(published.Directory, "manifest.json");
            var operationsBytes = File.ReadAllBytes(operationsPath);
            var manifestBytes = File.ReadAllBytes(manifestPath);
            Assert.That(operationsBytes, Is.Empty);
            Assert.That(UnityResDBJson.Sha256Hex(operationsBytes), Is.EqualTo(EmptySha256));

            var expectedDescriptor = UnityResDBPayloadDescriptor.FromBytes(
                UnityResDBPayloadDescriptor.OperationsFileName,
                0,
                Array.Empty<byte>());
            var expectedManifest = UnityResDBDeltaManifest.Create(
                settings,
                baseActive,
                CreatedUtc,
                expectedDescriptor).ToCanonicalBytes();
            CollectionAssert.AreEqual(expectedManifest, manifestBytes);
            Assert.That(manifestBytes[manifestBytes.Length - 1], Is.EqualTo((byte)'\n'));
            Assert.That(
                manifestBytes.Length < 3 ||
                manifestBytes[0] != 0xef || manifestBytes[1] != 0xbb || manifestBytes[2] != 0xbf,
                Is.True,
                "Canonical delta manifest must not contain a UTF-8 BOM.");
            Assert.That(published.Manifest.Operations.RecordCount, Is.Zero);
            Assert.That(published.Manifest.Operations.ByteCount, Is.Zero);
            Assert.That(published.Manifest.Operations.Sha256, Is.EqualTo(EmptySha256));
            Assert.That(
                published.ManifestSha256,
                Is.EqualTo(UnityResDBJson.Sha256Hex(manifestBytes)));
            Assert.That(published.Active.Generation, Is.EqualTo(baseActive.Generation));
            Assert.That(published.Active.SettingsHash, Is.EqualTo(baseActive.SettingsHash));
            Assert.That(
                published.Active.SnapshotManifestSha256,
                Is.EqualTo(baseActive.SnapshotManifestSha256));
            Assert.That(published.Active.ProducedSequence, Is.EqualTo(1));
            Assert.That(published.Active.HeadManifestSha256, Is.EqualTo(published.ManifestSha256));
            CollectionAssert.AreEqual(stateBeforePublish, File.ReadAllBytes(stateStore.StatePath));

            var advanced = stateStore.WritePublishedDelta(reconciling, published.Active);
            Assert.That(advanced.Phase, Is.EqualTo(UnityResDBProducerPhases.Reconciling));
            Assert.That(advanced.Dirty, Is.True);
            Assert.That(advanced.PendingCount, Is.EqualTo(1));
            Assert.That(advanced.Active, Is.EqualTo(published.Active));
            Assert.That(stateStore.LoadOrCreate(), Is.EqualTo(advanced));
        }

        [Test]
        public void ExistingSequenceDirectoryRejectsImmutableCollisionWithoutChangingArtifacts()
        {
            var delta = new UnityResDBDelta(Array.Empty<IUnityResDBDeltaOperation>());
            var first = CreatePublisher().Publish(delta, baseActive);
            var operationsPath = Path.Combine(first.Directory, "operations.jsonl");
            var manifestPath = Path.Combine(first.Directory, "manifest.json");
            var operationsBefore = File.ReadAllBytes(operationsPath);
            var manifestBefore = File.ReadAllBytes(manifestPath);
            var stateBefore = File.ReadAllBytes(stateStore.StatePath);

            var exception = Assert.Throws<IOException>(() =>
                CreatePublisher().Publish(delta, baseActive));

            StringAssert.Contains("immutable", exception.Message);
            CollectionAssert.AreEqual(operationsBefore, File.ReadAllBytes(operationsPath));
            CollectionAssert.AreEqual(manifestBefore, File.ReadAllBytes(manifestPath));
            CollectionAssert.AreEqual(stateBefore, File.ReadAllBytes(stateStore.StatePath));
            AssertNoOwnedTempFiles();
        }

        [Test]
        public void OperationsFaultLeavesProducerStateUnchangedAndSequenceUnpublished()
        {
            AssertPublicationFaultPreservesState(
                UnityResDBDeltaPublicationFaultPoint.BeforeOperationsCommit,
                expectOperations: false);
        }

        [Test]
        public void ManifestFaultLeavesProducerStateUnchangedAndSequenceUnpublished()
        {
            AssertPublicationFaultPreservesState(
                UnityResDBDeltaPublicationFaultPoint.BeforeManifestCommit,
                expectOperations: true);
        }

        [Test]
        public void AcknowledgeAllRenamesWholePendingDirectoryToHeadBoundDestination()
        {
            queueStore.Commit(CreateBatch(FirstBatchId, "Assets/A.asset"));
            queueStore.Commit(CreateBatch(SecondBatchId, "Assets/B.asset"));
            var selected = queueStore.LoadPending();
            var expectedFiles = selected.ToDictionary(
                batch => Path.GetFileName(batch.Path),
                batch => File.ReadAllBytes(UnityResDBAtomicFile.GetFileSystemPath(batch.Path)),
                StringComparer.Ordinal);
            var publishedActive = CreatePublishedActive();

            var acknowledgedRoot = queueStore.AcknowledgeAll(selected, publishedActive);

            Assert.That(Directory.Exists(queueStore.PendingRoot), Is.False);
            Assert.That(Directory.Exists(acknowledgedRoot), Is.True);
            Assert.That(acknowledgedRoot, Is.EqualTo(GetAcknowledgedRoot(publishedActive)));
            Assert.That(queueStore.LoadPending(), Is.Empty);
            var acknowledgedFiles = Directory.GetFiles(
                    acknowledgedRoot,
                    "*",
                    SearchOption.TopDirectoryOnly)
                .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
                .ToArray();
            Assert.That(acknowledgedFiles.Length, Is.EqualTo(expectedFiles.Count));
            foreach (var path in acknowledgedFiles)
            {
                CollectionAssert.AreEqual(
                    expectedFiles[Path.GetFileName(path)],
                    File.ReadAllBytes(UnityResDBAtomicFile.GetFileSystemPath(path)));
            }
        }

        [Test]
        public void AcknowledgeAllRejectsSelectionWhenPendingSetChanged()
        {
            queueStore.Commit(CreateBatch(FirstBatchId, "Assets/A.asset"));
            var selected = queueStore.LoadPending();
            queueStore.Commit(CreateBatch(SecondBatchId, "Assets/B.asset"));
            var publishedActive = CreatePublishedActive();

            var exception = Assert.Throws<InvalidOperationException>(() =>
                queueStore.AcknowledgeAll(selected, publishedActive));

            StringAssert.Contains("changed after reconciliation selected", exception.Message);
            Assert.That(Directory.Exists(queueStore.PendingRoot), Is.True);
            Assert.That(queueStore.LoadPending().Count, Is.EqualTo(2));
            Assert.That(Directory.Exists(GetAcknowledgedRoot(publishedActive)), Is.False);
        }

        [Test]
        public void AcknowledgeAllIsIdempotentAndRevalidatesAcknowledgedContents()
        {
            queueStore.Commit(CreateBatch(FirstBatchId, "Assets/A.asset"));
            queueStore.Commit(CreateBatch(SecondBatchId, "Assets/B.asset"));
            var selected = queueStore.LoadPending();
            var publishedActive = CreatePublishedActive();
            var firstRoot = queueStore.AcknowledgeAll(selected, publishedActive);
            var firstBytes = Directory.GetFiles(firstRoot)
                .ToDictionary(
                    path => Path.GetFileName(path),
                    path => File.ReadAllBytes(UnityResDBAtomicFile.GetFileSystemPath(path)),
                    StringComparer.Ordinal);

            var replayedRoot = queueStore.AcknowledgeAll(selected, publishedActive);

            Assert.That(replayedRoot, Is.EqualTo(firstRoot));
            foreach (var pair in firstBytes)
            {
                CollectionAssert.AreEqual(
                    pair.Value,
                    File.ReadAllBytes(UnityResDBAtomicFile.GetFileSystemPath(
                        Path.Combine(replayedRoot, pair.Key))));
            }

            var tamperedPath = Directory.GetFiles(replayedRoot)
                .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
                .First();
            File.AppendAllText(
                UnityResDBAtomicFile.GetFileSystemPath(tamperedPath),
                " ",
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            Assert.Throws<InvalidDataException>(() =>
                queueStore.AcknowledgeAll(selected, publishedActive));
        }

        private UnityResDBDeltaPublisher CreatePublisher(
            Action<UnityResDBDeltaPublicationFaultPoint> faultInjector = null)
        {
            return new UnityResDBDeltaPublisher(
                settings,
                resDbRoot,
                () => CreatedUtc,
                faultInjector);
        }

        private UnityResDBProducerState PrepareReconcilingState()
        {
            queueStore.Commit(CreateBatch(FirstBatchId, "Assets/A.asset"));
            var fenced = stateStore.WriteDirtyFence(readyState);
            Assert.That(fenced.PendingCount, Is.EqualTo(queueStore.CountPendingBatches()));
            return stateStore.WriteReconciling(fenced);
        }

        private void AssertPublicationFaultPreservesState(
            UnityResDBDeltaPublicationFaultPoint faultPoint,
            bool expectOperations)
        {
            var stateBefore = File.ReadAllBytes(stateStore.StatePath);
            var publisher = CreatePublisher(point =>
            {
                if (point == faultPoint)
                {
                    throw new InvalidOperationException("Injected delta publication fault.");
                }
            });

            Assert.Throws<InvalidOperationException>(() => publisher.Publish(
                new UnityResDBDelta(Array.Empty<IUnityResDBDeltaOperation>()),
                baseActive));

            CollectionAssert.AreEqual(stateBefore, File.ReadAllBytes(stateStore.StatePath));
            Assert.That(stateStore.LoadOrCreate().Active, Is.EqualTo(baseActive));
            var sequenceDirectory = GetDeltaDirectory(1);
            Assert.That(Directory.Exists(sequenceDirectory), Is.True);
            Assert.That(
                File.Exists(Path.Combine(sequenceDirectory, "operations.jsonl")),
                Is.EqualTo(expectOperations));
            Assert.That(File.Exists(Path.Combine(sequenceDirectory, "manifest.json")), Is.False);
            AssertNoOwnedTempFiles();
        }

        private UnityResDBChangeBatch CreateBatch(string batchId, params string[] imported)
        {
            return new UnityResDBChangeBatch(
                UnityResDBBuildEpoch.PackageVersion,
                batchId,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                baseActive,
                imported,
                Array.Empty<string>(),
                Array.Empty<UnityResDBChangeMove>(),
                Array.Empty<string>());
        }

        private UnityResDBProducerActive CreatePublishedActive()
        {
            return new UnityResDBProducerActive(
                Generation,
                settings.SettingsHash,
                SnapshotManifestSha256,
                1,
                PublishedHeadSha256);
        }

        private string GetDeltaDirectory(long sequence)
        {
            return Path.Combine(
                resDbRoot,
                "export",
                "deltas",
                Generation,
                sequence.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        private string GetAcknowledgedRoot(UnityResDBProducerActive active)
        {
            return Path.Combine(
                resDbRoot,
                "watch",
                "acknowledged",
                active.Generation,
                active.ProducedSequence.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                "-" + active.HeadManifestSha256);
        }

        private void AssertNoOwnedTempFiles()
        {
            var tempFiles = Directory.Exists(resDbRoot)
                ? Directory.GetFiles(resDbRoot, ".tmp-*", SearchOption.AllDirectories)
                : Array.Empty<string>();
            Assert.That(tempFiles, Is.Empty);
        }
    }
}
