using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class BulkRecoveryAndConvergenceTests
    {
        private const string BaseGeneration = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
        private const string ReplacementGeneration = "dddddddd-dddd-4ddd-8ddd-dddddddddddd";
        private const string DeleteGuid = "11111111111111111111111111111111";

        private static readonly DateTime CreatedUtc =
            new DateTime(2026, 7, 22, 0, 0, 0, DateTimeKind.Utc);

        private int nextBatchNumber;
        private UnityResDBChangeQueueStore queueStore;
        private string resDbRoot;
        private UnityResDBSettings settings;
        private UnityResDBProducerStateStore stateStore;

        [SetUp]
        public void SetUp()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            settings = StagedSnapshotTestSupport.CreateLegacySettings(projectRoot);
            resDbRoot = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "t",
                Guid.NewGuid().ToString("N"));
            queueStore = new UnityResDBChangeQueueStore(settings, resDbRoot);
            stateStore = new UnityResDBProducerStateStore(settings, resDbRoot);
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
        public void RecoverOrPublishReusesACompleteMatchingOrphanDelta()
        {
            var active = CreateSyntheticBaseActive();
            var delta = CreateEmptyDelta();
            var first = CreateDeltaPublisher().Publish(delta, active);
            var operations = File.ReadAllBytes(Path.Combine(first.Directory, "operations.jsonl"));
            var manifest = File.ReadAllBytes(Path.Combine(first.Directory, "manifest.json"));

            var recovered = CreateDeltaPublisher().RecoverOrPublish(delta, active);

            Assert.That(recovered.Directory, Is.EqualTo(first.Directory));
            Assert.That(recovered.Active, Is.EqualTo(first.Active));
            CollectionAssert.AreEqual(
                operations,
                File.ReadAllBytes(Path.Combine(recovered.Directory, "operations.jsonl")));
            CollectionAssert.AreEqual(
                manifest,
                File.ReadAllBytes(Path.Combine(recovered.Directory, "manifest.json")));
            Assert.That(GetOrphanRecoveryDirectories(), Is.Empty);
        }

        [TestCase(UnityResDBDeltaPublicationFaultPoint.BeforeOperationsCommit, 0)]
        [TestCase(UnityResDBDeltaPublicationFaultPoint.BeforeManifestCommit, 1)]
        public void RecoverOrPublishQuarantinesPartialOrphanBeforeRetry(
            object faultPointValue,
            int expectedFileCount)
        {
            var faultPoint = (UnityResDBDeltaPublicationFaultPoint)faultPointValue;
            var active = CreateSyntheticBaseActive();
            var interrupted = CreateDeltaPublisher(point =>
            {
                if (point == faultPoint)
                {
                    throw new IOException("Injected partial delta publication.");
                }
            });
            Assert.Throws<IOException>(() => interrupted.Publish(CreateEmptyDelta(), active));
            Assert.That(
                Directory.GetFiles(GetDeltaDirectory(1), "*", SearchOption.TopDirectoryOnly).Length,
                Is.EqualTo(expectedFileCount));

            var recovered = CreateDeltaPublisher().RecoverOrPublish(CreateEmptyDelta(), active);

            Assert.That(File.Exists(Path.Combine(recovered.Directory, "operations.jsonl")), Is.True);
            Assert.That(File.Exists(Path.Combine(recovered.Directory, "manifest.json")), Is.True);
            var quarantine = GetOrphanRecoveryDirectories();
            Assert.That(quarantine.Length, Is.EqualTo(1));
            Assert.That(
                Directory.GetFiles(quarantine[0], "*", SearchOption.TopDirectoryOnly).Length,
                Is.EqualTo(expectedFileCount));
        }

        [Test]
        public void RecoverOrPublishQuarantinesAConflictingCompleteOrphan()
        {
            var active = CreateSyntheticBaseActive();
            var first = CreateDeltaPublisher().Publish(CreateEmptyDelta(), active);
            var firstManifest = File.ReadAllBytes(Path.Combine(first.Directory, "manifest.json"));
            var conflicting = new UnityResDBDelta(new IUnityResDBDeltaOperation[]
            {
                new UnityResDBDeleteAssetOperation(
                    DeleteGuid,
                    "Assets/Deleted.asset",
                    UnityResDBDeleteReasons.Deleted)
            });

            var recovered = CreateDeltaPublisher().RecoverOrPublish(conflicting, active);

            CollectionAssert.AreNotEqual(
                firstManifest,
                File.ReadAllBytes(Path.Combine(recovered.Directory, "manifest.json")));
            var quarantine = GetOrphanRecoveryDirectories();
            Assert.That(quarantine.Length, Is.EqualTo(1));
            CollectionAssert.AreEqual(
                firstManifest,
                File.ReadAllBytes(Path.Combine(quarantine[0], "manifest.json")));
        }

        [Test]
        public void InterruptedRecoveryMovesOldBatchesAndPreservesANewHeadBatch()
        {
            var ready = PublishBaseSnapshot();
            var first = AddPendingBatch(ready, ready.Active, "Assets/Old-A.asset");
            var second = AddPendingBatch(first, ready.Active, "Assets/Old-B.asset");
            var publishedState = PublishNoOpDelta(second);
            var selected = queueStore.LoadPending();
            MoveToAcknowledged(selected[0], publishedState.Active);

            var fenced = stateStore.WriteDirtyFence(publishedState);
            queueStore.Commit(CreateBatch(publishedState.Active, "Assets/New-Head.asset"));
            var recounted = stateStore.WritePending(fenced, queueStore.CountPendingBatches());
            Assert.That(recounted.PendingCount, Is.EqualTo(2));

            var recovery = new UnityResDBInterruptedCommitRecovery(
                settings,
                queueStore,
                stateStore);
            Assert.That(recovery.TryRecover(recounted, out var recovered), Is.True);

            Assert.That(recovered.Dirty, Is.True);
            Assert.That(recovered.PendingCount, Is.EqualTo(1));
            Assert.That(recovered.Active, Is.EqualTo(publishedState.Active));
            var pending = queueStore.LoadPending();
            Assert.That(pending.Count, Is.EqualTo(1));
            Assert.That(pending[0].Batch.BaseActive, Is.EqualTo(publishedState.Active));
            Assert.That(queueStore.LoadAcknowledged(publishedState.Active).Count, Is.EqualTo(2));
        }

        [Test]
        public void AcknowledgedButDirtyDeltaCommitRecoversToCleanReadyState()
        {
            var ready = PublishBaseSnapshot();
            var pending = AddPendingBatch(ready, ready.Active, "Assets/Old.asset");
            var publishedState = PublishNoOpDelta(pending);
            queueStore.AcknowledgeAll(queueStore.LoadPending(), publishedState.Active);

            var recovery = new UnityResDBInterruptedCommitRecovery(
                settings,
                queueStore,
                stateStore);
            Assert.That(recovery.TryRecover(publishedState, out var recovered), Is.True);

            Assert.That(recovered.Phase, Is.EqualTo(UnityResDBProducerPhases.Ready));
            Assert.That(recovered.Dirty, Is.False);
            Assert.That(recovered.PendingCount, Is.Zero);
            Assert.That(queueStore.LoadPending(), Is.Empty);
            Assert.That(queueStore.LoadAcknowledged(recovered.Active).Count, Is.EqualTo(1));
        }

        [Test]
        public void BulkAcknowledgementRevalidatesArchivedQueueBeforeReuse()
        {
            var ready = PublishBaseSnapshot();
            var pending = AddPendingBatch(
                ready,
                ready.Active,
                "Assets/Bulk.asset",
                UnityResDBChangeReconcileReasons.DirectoryPathObserved);
            var building = stateStore.WriteBuilding(pending, ReplacementGeneration);
            var replacement = UnityResDBProducerActive.ForSnapshot(
                ReplacementGeneration,
                settings.SettingsHash,
                new string('c', 64));

            var root = queueStore.AcknowledgeBulk(building, replacement);

            Assert.That(File.Exists(Path.Combine(root, "receipt.json")), Is.True);
            StringAssert.Contains(
                "\"archived_queue\"",
                File.ReadAllText(Path.Combine(root, "receipt.json"), Encoding.UTF8));
            var archived = Directory.GetFiles(
                Path.Combine(root, "queue"),
                "*",
                SearchOption.TopDirectoryOnly).Single();
            File.AppendAllText(
                UnityResDBAtomicFile.GetFileSystemPath(archived),
                " ",
                new UTF8Encoding(false));
            Assert.Throws<InvalidDataException>(() =>
                queueStore.AcknowledgeBulk(building, replacement));
        }

        [Test]
        public void BulkAcknowledgementCanClearDirtyEvidenceWithoutAPendingDirectory()
        {
            var ready = PublishBaseSnapshot();
            var dirtyEvidence = stateStore.WriteDirtyFence(ready);
            var building = stateStore.WriteBuilding(dirtyEvidence, ReplacementGeneration);
            var replacement = UnityResDBProducerActive.ForSnapshot(
                ReplacementGeneration,
                settings.SettingsHash,
                new string('c', 64));

            var root = queueStore.AcknowledgeBulk(building, replacement);
            var completed = stateStore.WriteBulkReady(building, replacement);

            Assert.That(Directory.Exists(Path.Combine(root, "queue")), Is.False);
            Assert.That(completed.Phase, Is.EqualTo(UnityResDBProducerPhases.Ready));
            Assert.That(completed.Dirty, Is.False);
            Assert.That(completed.PendingCount, Is.Zero);
            Assert.That(completed.Active, Is.EqualTo(replacement));
        }

        [TestCase(UnityResDBPublicationFaultPoint.BeforeAssetsCommit)]
        [TestCase(UnityResDBPublicationFaultPoint.BeforeEdgesCommit)]
        [TestCase(UnityResDBPublicationFaultPoint.BeforeManifestCommit)]
        [TestCase(UnityResDBPublicationFaultPoint.BeforeBulkQueueAcknowledge)]
        [TestCase(UnityResDBPublicationFaultPoint.BeforeBulkReadyStateCommit)]
        public void EveryBulkPublicationFaultKeepsOldActiveAndSameGenerationRecovers(
            object faultPointValue)
        {
            var faultPoint = (UnityResDBPublicationFaultPoint)faultPointValue;
            var ready = PublishBaseSnapshot();
            AddPendingBatch(
                ready,
                ready.Active,
                "Assets/Bulk.asset",
                UnityResDBChangeReconcileReasons.DirectoryPathObserved);
            using (var interrupted = CreateBulkPublisher(point =>
            {
                if (point == faultPoint)
                {
                    throw new IOException("Injected bulk publication fault.");
                }
            }))
            {
                DriveUntilStopped(interrupted);
                if (interrupted.IsReadyToCommit)
                {
                    interrupted.Commit();
                }

                Assert.That(interrupted.IsFailed, Is.True, interrupted.LastError);
            }

            var failed = stateStore.LoadOrCreate();
            Assert.That(failed.Active, Is.EqualTo(ready.Active));
            Assert.That(failed.Dirty, Is.True);
            Assert.That(failed.StagingGeneration, Is.EqualTo(ReplacementGeneration));

            using (var recovered = CreateBulkPublisher())
            {
                DriveUntilStopped(recovered);
                Assert.That(recovered.IsReadyToCommit, Is.True, recovered.LastError);
                recovered.Commit();
                Assert.That(recovered.IsComplete, Is.True, recovered.LastError);
            }

            var completed = stateStore.LoadOrCreate();
            Assert.That(completed.Phase, Is.EqualTo(UnityResDBProducerPhases.Ready));
            Assert.That(completed.Dirty, Is.False);
            Assert.That(completed.PendingCount, Is.Zero);
            Assert.That(completed.Active.Generation, Is.EqualTo(ReplacementGeneration));
            Assert.That(completed.Active.ProducedSequence, Is.Zero);
            Assert.That(queueStore.LoadPending(), Is.Empty);
        }

        private UnityResDBProducerState PublishBaseSnapshot()
        {
            using (var publisher = new UnityResDBSnapshotPublisher(
                settings,
                CreateEmptySnapshot(),
                BaseGeneration,
                resDbRoot,
                () => CreatedUtc,
                settingsLoader: _ => settings))
            {
                DriveUntilStopped(publisher);
                Assert.That(publisher.IsReadyToCommit, Is.True, publisher.LastError);
                publisher.Commit();
                Assert.That(publisher.IsComplete, Is.True, publisher.LastError);
            }

            return stateStore.LoadOrCreate();
        }

        private UnityResDBProducerState AddPendingBatch(
            UnityResDBProducerState state,
            UnityResDBProducerActive baseActive,
            string path,
            params string[] reasons)
        {
            var fenced = stateStore.WriteDirtyFence(state);
            queueStore.Commit(CreateBatch(baseActive, path, reasons));
            return stateStore.WritePending(fenced, queueStore.CountPendingBatches());
        }

        private UnityResDBProducerState PublishNoOpDelta(UnityResDBProducerState pending)
        {
            var reconciling = stateStore.WriteReconciling(pending);
            var published = CreateDeltaPublisher().RecoverOrPublish(
                CreateEmptyDelta(),
                reconciling.Active);
            return stateStore.WritePublishedDelta(reconciling, published.Active);
        }

        private UnityResDBChangeBatch CreateBatch(
            UnityResDBProducerActive baseActive,
            string path,
            params string[] reasons)
        {
            nextBatchNumber++;
            var batchId = string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "00000000-0000-4000-8000-{0:000000000000}",
                nextBatchNumber);
            return new UnityResDBChangeBatch(
                UnityResDBBuildEpoch.PackageVersion,
                batchId,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                baseActive,
                new[] { path },
                Array.Empty<string>(),
                Array.Empty<UnityResDBChangeMove>(),
                reasons ?? Array.Empty<string>());
        }

        private UnityResDBDeltaPublisher CreateDeltaPublisher(
            Action<UnityResDBDeltaPublicationFaultPoint> faultInjector = null)
        {
            return new UnityResDBDeltaPublisher(
                settings,
                resDbRoot,
                () => CreatedUtc,
                faultInjector);
        }

        private UnityResDBSnapshotPublisher CreateBulkPublisher(
            Action<UnityResDBPublicationFaultPoint> faultInjector = null)
        {
            return new UnityResDBSnapshotPublisher(
                settings,
                CreateEmptySnapshot(),
                ReplacementGeneration,
                resDbRoot,
                () => CreatedUtc,
                faultInjector,
                bulkRecovery: true,
                settingsLoader: _ => settings);
        }

        private UnityResDBSnapshot CreateEmptySnapshot()
        {
            return new UnityResDBSnapshot(
                settings,
                Array.Empty<UnityResDBAssetRecord>(),
                Array.Empty<UnityResDBDependencyEdge>());
        }

        private static UnityResDBDelta CreateEmptyDelta()
        {
            return new UnityResDBDelta(Array.Empty<IUnityResDBDeltaOperation>());
        }

        private UnityResDBProducerActive CreateSyntheticBaseActive()
        {
            return UnityResDBProducerActive.ForSnapshot(
                BaseGeneration,
                settings.SettingsHash,
                new string('a', 64));
        }

        private string GetDeltaDirectory(long sequence)
        {
            return Path.Combine(
                resDbRoot,
                "export",
                "deltas",
                BaseGeneration,
                sequence.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        private string[] GetOrphanRecoveryDirectories()
        {
            var root = Path.Combine(
                resDbRoot,
                "watch",
                "recovery",
                "orphan-deltas",
                BaseGeneration);
            return Directory.Exists(root)
                ? Directory.GetDirectories(root).OrderBy(path => path, StringComparer.Ordinal).ToArray()
                : Array.Empty<string>();
        }

        private void MoveToAcknowledged(
            UnityResDBCommittedChangeBatch batch,
            UnityResDBProducerActive active)
        {
            var root = Path.Combine(
                resDbRoot,
                "watch",
                "acknowledged",
                active.Generation,
                active.ProducedSequence.ToString(
                    System.Globalization.CultureInfo.InvariantCulture) +
                "-" + active.HeadManifestSha256);
            Directory.CreateDirectory(root);
            File.Move(batch.Path, Path.Combine(root, Path.GetFileName(batch.Path)));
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
        }
    }
}
