using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class AssetChangeIngressTests
    {
        private const string Generation = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
        private const string ManifestSha256 =
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private static readonly Guid BatchId =
            new Guid("bbbbbbbb-bbbb-4bbb-9bbb-bbbbbbbbbbbb");

        private int notificationCount;
        private string resDbRoot;
        private UnityResDBSettings settings;
        private UnityResDBProducerStateStore stateStore;

        [SetUp]
        public void SetUp()
        {
            notificationCount = 0;
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            settings = StagedSnapshotTestSupport.CreateLegacySettings(projectRoot);
            resDbRoot = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "tests",
                "change-ingress",
                Guid.NewGuid().ToString("N"));
            stateStore = new UnityResDBProducerStateStore(settings, resDbRoot);
            var initial = stateStore.LoadOrCreate();
            stateStore.WriteReady(initial, Generation, ManifestSha256);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(resDbRoot))
            {
                Directory.Delete(resDbRoot, recursive: true);
            }
        }

        [Test]
        public void CanonicalBatchFiltersCodeAndRetainsCrossScopeMoves()
        {
            var result = CreateIngress().Record(
                new[]
                {
                    "Assets/Z.mat",
                    "Assets/Z.mat",
                    "Assets/Scripts/Probe.cs",
                    "Packages/com.example/Outside.mat"
                },
                new[] { "Assets/A.prefab" },
                new[]
                {
                    "Packages/com.example/Moved.mat",
                    "Assets/New.asset",
                    "Assets/New.shader"
                },
                new[]
                {
                    "Assets/Old.mat",
                    "Packages/com.example/Old.asset",
                    "Assets/Old.shader"
                });

            Assert.That(result.Ignored, Is.False);
            Assert.That(result.PendingCount, Is.EqualTo(1));
            Assert.That(notificationCount, Is.EqualTo(1));
            var batch = result.CommittedBatch.Batch;
            CollectionAssert.AreEqual(new[] { "Assets/Z.mat" }, batch.Imported);
            CollectionAssert.AreEqual(new[] { "Assets/A.prefab" }, batch.Deleted);
            Assert.That(batch.Moved.Count, Is.EqualTo(2));
            Assert.That(batch.Moved[0].FromPath, Is.EqualTo("Assets/Old.mat"));
            Assert.That(batch.Moved[0].ToPath, Is.EqualTo("Packages/com.example/Moved.mat"));
            Assert.That(batch.Moved[1].FromPath, Is.EqualTo("Packages/com.example/Old.asset"));
            Assert.That(batch.Moved[1].ToPath, Is.EqualTo("Assets/New.asset"));
            Assert.That(batch.EventCount, Is.EqualTo(4));
            Assert.That(batch.RequiresBulkReconcile, Is.False);
            Assert.That(batch.Reasons, Is.Empty);

            var bytes = File.ReadAllBytes(result.CommittedBatch.Path);
            CollectionAssert.AreEqual(batch.ToCanonicalBytes(), bytes);
            Assert.That(
                Path.GetFileName(result.CommittedBatch.Path),
                Is.EqualTo(UnityResDBChangeQueueStore.GetBatchFileName(
                    batch.BatchId,
                    UnityResDBJson.Sha256Hex(bytes))));

            var state = stateStore.LoadOrCreate();
            Assert.That(state.Dirty, Is.True);
            Assert.That(state.PendingCount, Is.EqualTo(1));
            Assert.That(state.Active.Generation, Is.EqualTo(Generation));
        }

        [Test]
        public void InvalidPathAndMoveShapeCommitBulkEvidenceWithoutGuessing()
        {
            var result = CreateIngress().Record(
                new[] { "Assets\\Invalid.mat" },
                Array.Empty<string>(),
                new[] { "Assets/New.mat" },
                Array.Empty<string>());

            var batch = result.CommittedBatch.Batch;
            Assert.That(batch.EventCount, Is.Zero);
            Assert.That(batch.RequiresBulkReconcile, Is.True);
            CollectionAssert.AreEqual(
                new[]
                {
                    UnityResDBChangeReconcileReasons.InvalidCallbackPath,
                    UnityResDBChangeReconcileReasons.MoveArrayLengthMismatch
                },
                batch.Reasons);
            Assert.That(batch.Imported, Is.Empty);
            Assert.That(batch.Moved, Is.Empty);
            Assert.That(stateStore.LoadOrCreate().Dirty, Is.True);
        }

        [Test]
        public void EmptyAndHardExcludedCallbacksDoNotMutateState()
        {
            var before = stateStore.LoadOrCreate();

            var empty = CreateIngress().Record(
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());
            var codeOnly = CreateIngress().Record(
                new[] { "Assets/Probe.cs", "Assets/Probe.shader" },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());

            Assert.That(empty.Ignored, Is.True);
            Assert.That(codeOnly.Ignored, Is.True);
            Assert.That(notificationCount, Is.Zero);
            Assert.That(stateStore.LoadOrCreate(), Is.EqualTo(before));
            Assert.That(Directory.Exists(Path.Combine(resDbRoot, "watch")), Is.False);
        }

        [Test]
        public void ThresholdIsInclusiveThenBecomesOneStickyBulkMarker()
        {
            var paths = Enumerable.Range(0, UnityResDBAssetChangeIngress.BulkEventThreshold)
                .Select(index => "Assets/Bulk/A" + index.ToString("D4") + ".asset")
                .ToArray();

            var exact = CreateIngress().Record(
                paths,
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());
            var over = CreateIngress(new Guid("cccccccc-cccc-4ccc-9ccc-cccccccccccc")).Record(
                new[] { "Assets/Bulk/Overflow.asset" },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());
            var afterBulk = CreateIngress(new Guid("dddddddd-dddd-4ddd-9ddd-dddddddddddd")).Record(
                new[] { "Assets/Bulk/Later.asset" },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());

            Assert.That(exact.CommittedBatch.Batch.EventCount, Is.EqualTo(1024));
            Assert.That(exact.CommittedBatch.Batch.RequiresBulkReconcile, Is.False);
            Assert.That(over.CommittedBatch.Batch.RequiresBulkReconcile, Is.True);
            CollectionAssert.Contains(
                over.CommittedBatch.Batch.Reasons,
                UnityResDBChangeReconcileReasons.EventThresholdExceeded);
            Assert.That(afterBulk.Ignored, Is.True);
            Assert.That(new UnityResDBChangeQueueStore(settings, resDbRoot).LoadPending().Count, Is.EqualTo(2));
            Assert.That(stateStore.LoadOrCreate().PendingCount, Is.EqualTo(2));
        }

        [TestCase((int)UnityResDBChangeIngressFaultPoint.AfterDirtyFence, 0)]
        [TestCase((int)UnityResDBChangeIngressFaultPoint.AfterBatchCommit, 1)]
        [TestCase((int)UnityResDBChangeIngressFaultPoint.AfterFinalCountUpdate, 1)]
        public void InterruptedCommitKeepsDirtyFenceAndNotifiesEditor(
            int faultPointValue,
            int expectedBatchCount)
        {
            var faultPoint = (UnityResDBChangeIngressFaultPoint)faultPointValue;
            var ingress = new UnityResDBAssetChangeIngress(
                settings,
                resDbRoot,
                () => BatchId,
                point =>
                {
                    if (point == faultPoint)
                    {
                        throw new IOException("Injected change ingress interruption.");
                    }
                },
                () => notificationCount++);

            Assert.Throws<IOException>(() => ingress.Record(
                new[] { "Assets/Interrupted.mat" },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>()));

            var state = stateStore.LoadOrCreate();
            Assert.That(state.Dirty, Is.True);
            Assert.That(state.PendingCount, Is.EqualTo(1));
            Assert.That(notificationCount, Is.EqualTo(1));
            Assert.That(
                new UnityResDBChangeQueueStore(settings, resDbRoot).LoadPending().Count,
                Is.EqualTo(expectedBatchCount));
        }

        [Test]
        public void InvalidExistingQueueCommitsDirtyFenceBeforeFailing()
        {
            var pendingRoot = new UnityResDBChangeQueueStore(settings, resDbRoot).PendingRoot;
            Directory.CreateDirectory(pendingRoot);
            File.WriteAllText(
                Path.Combine(pendingRoot, ".tmp-interrupted"),
                "partial",
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            Assert.Throws<InvalidDataException>(() => CreateIngress().Record(
                new[] { "Assets/Next.mat" },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>()));

            var state = stateStore.LoadOrCreate();
            Assert.That(state.Dirty, Is.True);
            Assert.That(state.PendingCount, Is.EqualTo(1));
            Assert.That(notificationCount, Is.EqualTo(1));
        }

        [Test]
        public void ExistingBatchCountMismatchForcesBulkAndRepairsSummary()
        {
            var queueStore = new UnityResDBChangeQueueStore(settings, resDbRoot);
            var ready = stateStore.LoadOrCreate();
            queueStore.Commit(new UnityResDBChangeBatch(
                UnityResDBBuildEpoch.PackageVersion,
                "eeeeeeee-eeee-4eee-9eee-eeeeeeeeeeee",
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                ready.Active,
                new[] { "Assets/Existing.mat" },
                Array.Empty<string>(),
                Array.Empty<UnityResDBChangeMove>(),
                Array.Empty<string>()));

            var result = CreateIngress().Record(
                new[] { "Assets/New.mat" },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());

            Assert.That(result.CommittedBatch.Batch.RequiresBulkReconcile, Is.True);
            CollectionAssert.Contains(
                result.CommittedBatch.Batch.Reasons,
                UnityResDBChangeReconcileReasons.PendingCountMismatch);
            Assert.That(stateStore.LoadOrCreate().PendingCount, Is.EqualTo(2));
            Assert.That(queueStore.LoadPending().Count, Is.EqualTo(2));
        }

        [Test]
        public void ProtocolV2CoalescesLargeCallbacksWithoutMaterializingAQueue()
        {
            var v2Settings = CreateReferenceTargetSettings();
            var v2Root = Path.Combine(
                resDbRoot,
                "protocol-v2");
            var v2StateStore = new UnityResDBProducerStateStore(v2Settings, v2Root);
            var initial = v2StateStore.LoadOrCreate();
            v2StateStore.WriteReady(initial, Generation, ManifestSha256);
            var ingress = new UnityResDBAssetChangeIngress(
                v2Settings,
                v2Root,
                pendingNotifier: () => notificationCount++);
            var paths = Enumerable.Range(0, 4096)
                .Select(index => "Assets/Bulk/V2-" + index.ToString("D4") + ".mat")
                .ToArray();

            var first = ingress.Record(
                paths,
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());
            var afterFirst = v2StateStore.LoadOrCreate();
            var second = ingress.Record(
                new[] { "Assets/Scripts/ReferenceTarget.cs" },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());
            var afterSecond = v2StateStore.LoadOrCreate();

            Assert.That(first.Ignored, Is.False);
            Assert.That(first.CommittedBatch, Is.Null);
            Assert.That(first.PendingCount, Is.EqualTo(1));
            Assert.That(second.Ignored, Is.False);
            Assert.That(second.CommittedBatch, Is.Null);
            Assert.That(second.PendingCount, Is.EqualTo(1));
            Assert.That(notificationCount, Is.EqualTo(2));
            Assert.That(afterFirst.Dirty, Is.True);
            Assert.That(afterFirst.PendingCount, Is.EqualTo(1));
            Assert.That(afterSecond, Is.EqualTo(afterFirst));
            Assert.That(Directory.Exists(Path.Combine(v2Root, "watch")), Is.False);
        }

        private UnityResDBAssetChangeIngress CreateIngress()
        {
            return CreateIngress(BatchId);
        }

        private UnityResDBAssetChangeIngress CreateIngress(Guid batchId)
        {
            return new UnityResDBAssetChangeIngress(
                settings,
                resDbRoot,
                () => batchId,
                pendingNotifier: () => notificationCount++);
        }

        private UnityResDBSettings CreateReferenceTargetSettings()
        {
            var coverage = UnityResDBJson.Object(
                UnityResDBJson.Member("policy", UnityResDBSettings.ReferenceTargetPolicy),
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
                    UnityResDBJson.Array(Array.Empty<string>())),
                UnityResDBJson.Member(
                    "reference_target_main_types",
                    UnityResDBJson.Array(new[]
                    {
                        UnityResDBSettings.GetTypeId(typeof(UnityEditor.MonoScript)),
                        UnityResDBSettings.GetTypeId(typeof(Shader))
                    })));
            var root = UnityResDBJson.Object(
                UnityResDBJson.Member(
                    "settings_schema_version",
                    UnityResDBSettings.ReferenceTargetSettingsSchemaVersion),
                UnityResDBJson.Member("project_id", settings.ProjectId),
                UnityResDBJson.Member("coverage", coverage));
            return UnityResDBSettings.Parse(settings.ProjectRoot, UnityResDBJson.Serialize(root));
        }
    }
}
