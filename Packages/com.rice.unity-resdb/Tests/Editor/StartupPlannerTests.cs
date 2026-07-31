using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class StartupPlannerTests
    {
        private const string Generation = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";

        private string checkpointContainer;
        private string checkpointRoot;
        private string projectRoot;
        private string resDbRoot;
        private UnityResDBSettings settings;

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            settings = StagedSnapshotTestSupport.CreateVersionTwoSettings(projectRoot);
            var testId = Guid.NewGuid().ToString("N");
            resDbRoot = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "startup-tests",
                testId);
            checkpointContainer = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "checkpoints",
                "startup-tests",
                testId);
            checkpointRoot = Path.Combine(checkpointContainer, "static-snapshot-v2");
        }

        [TearDown]
        public void TearDown()
        {
            DeleteTestDirectory(resDbRoot);
            DeleteTestDirectory(checkpointContainer);
        }

        [TestCase(true, false, "Wait")]
        [TestCase(false, true, "Disabled")]
        public void BusyAndImportWorkerDecisionsDoNotProbeProjectFiles(
            bool isBusy,
            bool isImportWorker,
            string expected)
        {
            var probeCount = 0;
            var planner = new UnityResDBStartupPlanner(
                projectRoot,
                checkpointRoot,
                resDbRoot,
                path =>
                {
                    probeCount++;
                    return File.Exists(path);
                },
                path => throw new InvalidOperationException("Settings must not be loaded."));

            var plan = planner.Evaluate(isBusy, isImportWorker);

            Assert.That(plan.Action.ToString(), Is.EqualTo(expected));
            Assert.That(probeCount, Is.Zero);
            Assert.That(Directory.Exists(resDbRoot), Is.False);
            Assert.That(Directory.Exists(checkpointRoot), Is.False);
        }

        [Test]
        public void MissingTrackedSettingsKeepsPackageDormantWithoutCreatingState()
        {
            var planner = new UnityResDBStartupPlanner(
                projectRoot,
                checkpointRoot,
                resDbRoot,
                path => false,
                path => throw new InvalidOperationException("Settings must not be loaded."));

            var plan = planner.Evaluate(isBusy: false, isImportWorker: false);

            Assert.That(plan.Action, Is.EqualTo(UnityResDBStartupAction.Dormant));
            Assert.That(Directory.Exists(resDbRoot), Is.False);
            Assert.That(Directory.Exists(checkpointRoot), Is.False);
        }

        [Test]
        public void MissingStateStartsNewWithoutCreatingStateDuringPlanning()
        {
            var stateStore = new UnityResDBProducerStateStore(settings, resDbRoot);
            Assert.That(File.Exists(stateStore.StatePath), Is.False);

            var plan = CreatePlanner().Evaluate(isBusy: false, isImportWorker: false);

            Assert.That(plan.Action, Is.EqualTo(UnityResDBStartupAction.StartNew));
            Assert.That(File.Exists(stateStore.StatePath), Is.False);
        }

        [Test]
        public void ConfiguredProjectWithoutLocalActivationStaysDormantWithCheckpointData()
        {
            var checkpointStore = new UnityResDBCheckpointStore(settings, checkpointRoot);
            checkpointStore.StartNewAttempt(CreateEpoch());
            checkpointStore.Commit(Array.Empty<UnityResDBCheckpointRecord>());

            var plan = CreatePlanner(activate: false).Evaluate(
                isBusy: false,
                isImportWorker: false);

            Assert.That(plan.Action, Is.EqualTo(UnityResDBStartupAction.Dormant));
            Assert.That(plan.IsActivated, Is.False);
            Assert.That(plan.Settings, Is.Null);
        }

        [Test]
        public void PersistentPauseBlocksAutomaticRecoveryUntilExplicitResume()
        {
            var activationStore = new UnityResDBActivationStore(projectRoot, resDbRoot);
            var runControlStore = new UnityResDBRunControlStore(projectRoot, resDbRoot);
            activationStore.Activate(settings, Application.unityVersion);
            runControlStore.Pause(settings, Application.unityVersion);

            var paused = CreatePlanner(activate: false).Evaluate(
                isBusy: false,
                isImportWorker: false);

            Assert.That(paused.Action, Is.EqualTo(UnityResDBStartupAction.Paused));
            Assert.That(paused.IsActivated, Is.True);
            Assert.That(runControlStore.HasPauseFile, Is.True);

            runControlStore.Resume();
            var resumed = CreatePlanner(activate: false).Evaluate(
                isBusy: false,
                isImportWorker: false);

            Assert.That(resumed.Action, Is.EqualTo(UnityResDBStartupAction.StartNew));
        }

        [Test]
        public void ActivationFromAnotherUnityVersionFailsClosed()
        {
            var activationStore = new UnityResDBActivationStore(projectRoot, resDbRoot);
            activationStore.Activate(settings, "0.0.invalid-test-version");

            var plan = CreatePlanner(activate: false).Evaluate(
                isBusy: false,
                isImportWorker: false);

            Assert.That(plan.Action, Is.EqualTo(UnityResDBStartupAction.Dormant));
            Assert.That(plan.IsActivated, Is.False);
            Assert.That(plan.ActivationError, Does.Contain("does not match"));
        }

        [Test]
        public void CurrentReadySnapshotWithoutCheckpointKeepsPackageDormant()
        {
            PublishReadySnapshot();

            var plan = CreatePlanner().Evaluate(isBusy: false, isImportWorker: false);

            Assert.That(plan.Action, Is.EqualTo(UnityResDBStartupAction.Dormant));
        }

        [Test]
        public void CurrentReadyDeltaChainWithoutCheckpointKeepsPackageDormant()
        {
            var state = PublishReadySnapshot();
            state = PublishEmptyDeltaAndReady(state);
            state = PublishEmptyDeltaAndReady(state);

            var plan = CreatePlanner().Evaluate(isBusy: false, isImportWorker: false);

            Assert.That(state.Active.ProducedSequence, Is.EqualTo(2));
            Assert.That(plan.Action, Is.EqualTo(UnityResDBStartupAction.Dormant));
        }

        [Test]
        public void MissingDeltaSequenceArtifactStartsANewGeneration()
        {
            var state = PublishReadySnapshot();
            state = PublishEmptyDeltaAndReady(state);
            PublishEmptyDeltaAndReady(state);
            File.Delete(Path.Combine(
                resDbRoot,
                "export",
                "deltas",
                Generation,
                "1",
                "manifest.json"));

            var plan = CreatePlanner().Evaluate(isBusy: false, isImportWorker: false);

            Assert.That(plan.Action, Is.EqualTo(UnityResDBStartupAction.StartNew));
        }

        [Test]
        public void DirtyProducerCleansPublishedCheckpointBeforePendingRecovery()
        {
            var ready = PublishReadySnapshot();
            var stateStore = new UnityResDBProducerStateStore(settings, resDbRoot);
            var dirty = stateStore.WriteDirtyFence(ready);
            stateStore.WritePending(dirty, 3);
            var checkpointStore = new UnityResDBCheckpointStore(settings, checkpointRoot);
            checkpointStore.StartNewAttempt(CreateEpoch());
            checkpointStore.Commit(Array.Empty<UnityResDBCheckpointRecord>());

            var cleanup = CreatePlanner().Evaluate(isBusy: false, isImportWorker: false);

            Assert.That(cleanup.Action, Is.EqualTo(UnityResDBStartupAction.CleanupCompleted));
            Assert.That(cleanup.CompletedGeneration, Is.EqualTo(Generation));
            Assert.That(cleanup.ContinueAfterCleanup, Is.True);
            UnityResDBBuildRetention.CleanupCompletedBuild(
                cleanup.Settings,
                cleanup.CompletedGeneration,
                cleanup.CheckpointStore.CheckpointRoot,
                cleanup.ProducerStateStore.ResDbRoot);

            var pending = CreatePlanner().Evaluate(isBusy: false, isImportWorker: false);
            Assert.That(pending.Action, Is.EqualTo(UnityResDBStartupAction.PendingChanges));
            Assert.That(pending.ProducerStateStore, Is.Not.Null);
            Assert.That(pending.CheckpointStore.HasCheckpointData, Is.False);
        }

        [Test]
        public void ReadyActiveSnapshotSchedulesRecoveryArtifactCleanup()
        {
            PublishReadySnapshot();
            var store = new UnityResDBCheckpointStore(settings, checkpointRoot);
            store.StartNewAttempt(CreateEpoch());
            store.Commit(Array.Empty<UnityResDBCheckpointRecord>());

            var plan = CreatePlanner().Evaluate(isBusy: false, isImportWorker: false);

            Assert.That(plan.Action, Is.EqualTo(UnityResDBStartupAction.CleanupCompleted));
            Assert.That(plan.CheckpointStore.HasCheckpointData, Is.True);
            Assert.That(plan.CompletedGeneration, Is.EqualTo(Generation));
            Assert.That(plan.ContinueAfterCleanup, Is.False);
        }

        [Test]
        public void BuildingReplacementStillRestoresItsCheckpoint()
        {
            var ready = PublishReadySnapshot();
            var store = new UnityResDBCheckpointStore(settings, checkpointRoot);
            store.StartNewAttempt(CreateEpoch());
            store.Commit(Array.Empty<UnityResDBCheckpointRecord>());
            new UnityResDBProducerStateStore(settings, resDbRoot).WriteBuilding(
                ready,
                Guid.NewGuid().ToString("D"));

            var plan = CreatePlanner().Evaluate(isBusy: false, isImportWorker: false);

            Assert.That(plan.Action, Is.EqualTo(UnityResDBStartupAction.RestoreCheckpoint));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NonReadyProducerStateStartsNewWhenNoCheckpointExists(bool failed)
        {
            var store = new UnityResDBProducerStateStore(settings, resDbRoot);
            var state = store.LoadOrCreate();
            if (failed)
            {
                store.WriteFailed(state, Generation, "injected startup failure");
            }

            var plan = CreatePlanner().Evaluate(isBusy: false, isImportWorker: false);

            Assert.That(plan.Action, Is.EqualTo(UnityResDBStartupAction.StartNew));
        }

        [TestCase("manifest-missing")]
        [TestCase("manifest-tampered")]
        [TestCase("assets-missing")]
        [TestCase("edges-length")]
        public void InvalidReadyArtifactsStartANewGeneration(string damage)
        {
            PublishReadySnapshot();
            var generationDirectory = GetGenerationDirectory();
            switch (damage)
            {
                case "manifest-missing":
                    File.Delete(Path.Combine(generationDirectory, "manifest.json"));
                    break;
                case "manifest-tampered":
                    File.AppendAllText(
                        Path.Combine(generationDirectory, "manifest.json"),
                        " ",
                        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                    break;
                case "assets-missing":
                    File.Delete(Path.Combine(generationDirectory, "assets.jsonl"));
                    break;
                case "edges-length":
                    using (var stream = new FileStream(
                        Path.Combine(generationDirectory, "edges.jsonl"),
                        FileMode.Append,
                        FileAccess.Write,
                        FileShare.None))
                    {
                        stream.WriteByte((byte)' ');
                        stream.Flush(flushToDisk: true);
                    }

                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(damage));
            }

            var plan = CreatePlanner().Evaluate(isBusy: false, isImportWorker: false);

            Assert.That(plan.Action, Is.EqualTo(UnityResDBStartupAction.StartNew));
        }

        [Test]
        public void OlderProducerVersionStartsNewEvenWhenArtifactsAreComplete()
        {
            var ready = PublishReadySnapshot();
            var older = new UnityResDBProducerState(
                "0.0.9",
                ready.ProjectId,
                ready.InstanceId,
                ready.SettingsHash,
                ready.Phase,
                ready.Dirty,
                ready.PendingCount,
                ready.Active,
                ready.StagingGeneration,
                ready.LastError);
            File.WriteAllBytes(
                new UnityResDBProducerStateStore(settings, resDbRoot).StatePath,
                older.ToCanonicalBytes());

            var plan = CreatePlanner().Evaluate(isBusy: false, isImportWorker: false);

            Assert.That(plan.Action, Is.EqualTo(UnityResDBStartupAction.StartNew));
        }

        [Test]
        public void ReadyStateFromDifferentSettingsStartsNew()
        {
            var ready = PublishReadySnapshot();
            var otherSettingsHash = new string('f', 64);
            var otherActive = UnityResDBProducerActive.ForSnapshot(
                ready.Active.Generation,
                otherSettingsHash,
                ready.Active.SnapshotManifestSha256);
            var mismatched = new UnityResDBProducerState(
                ready.ProducerVersion,
                ready.ProjectId,
                ready.InstanceId,
                otherSettingsHash,
                UnityResDBProducerPhases.Ready,
                false,
                0,
                otherActive,
                null,
                null);
            File.WriteAllBytes(
                new UnityResDBProducerStateStore(settings, resDbRoot).StatePath,
                mismatched.ToCanonicalBytes());

            var plan = CreatePlanner().Evaluate(isBusy: false, isImportWorker: false);

            Assert.That(plan.Action, Is.EqualTo(UnityResDBStartupAction.StartNew));
        }

        [Test]
        public void ResourceLimitStateRemainsBlockedUntilExplicitRetry()
        {
            var store = new UnityResDBProducerStateStore(settings, resDbRoot);
            var generation = Guid.NewGuid().ToString("D");
            var building = store.WriteBuilding(store.LoadOrCreate(), generation);
            var limited = store.WriteResourceLimit(
                building,
                generation,
                "resource_limit: working_set_absolute");
            var bytes = limited.ToCanonicalBytes();

            var first = CreatePlanner().Evaluate(isBusy: false, isImportWorker: false);
            var second = CreatePlanner().Evaluate(isBusy: false, isImportWorker: false);

            Assert.That(first.Action, Is.EqualTo(UnityResDBStartupAction.ResourceLimited));
            Assert.That(second.Action, Is.EqualTo(UnityResDBStartupAction.ResourceLimited));
            Assert.That(first.ActivationError, Does.Contain("working_set_absolute"));
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(store.StatePath));
        }

        [Test]
        public void CorruptProducerStateFailsClosedWithoutOverwritingIt()
        {
            var store = new UnityResDBProducerStateStore(settings, resDbRoot);
            Directory.CreateDirectory(Path.GetDirectoryName(store.StatePath));
            var corrupt = Encoding.UTF8.GetBytes("{not-json}\n");
            File.WriteAllBytes(store.StatePath, corrupt);

            Assert.Throws<InvalidDataException>(() =>
                CreatePlanner().Evaluate(isBusy: false, isImportWorker: false));
            CollectionAssert.AreEqual(corrupt, File.ReadAllBytes(store.StatePath));
        }

        private UnityResDBStartupPlanner CreatePlanner(bool activate = true)
        {
            var activationStore = new UnityResDBActivationStore(projectRoot, resDbRoot);
            if (activate)
            {
                activationStore.Activate(settings, Application.unityVersion);
            }

            return new UnityResDBStartupPlanner(
                projectRoot,
                checkpointRoot,
                resDbRoot,
                File.Exists,
                _ => settings,
                activationStore,
                Application.unityVersion);
        }

        private UnityResDBProducerState PublishReadySnapshot()
        {
            using (var publisher = new UnityResDBSnapshotPublisher(
                settings,
                new UnityResDBSnapshot(
                    settings,
                    new List<UnityResDBAssetRecord>(),
                    new List<UnityResDBDependencyEdge>()),
                Generation,
                resDbRoot,
                () => new DateTime(2026, 7, 21, 0, 0, 0, DateTimeKind.Utc),
                settingsLoader: _ => settings))
            {
                var steps = 0;
                while (!publisher.IsReadyToCommit && !publisher.IsFailed && steps < 1000)
                {
                    publisher.Step(TimeSpan.Zero, 1);
                    steps++;
                }

                Assert.That(publisher.IsReadyToCommit, Is.True, publisher.LastError);
                publisher.Commit();
                Assert.That(publisher.IsComplete, Is.True, publisher.LastError);
            }

            var state = new UnityResDBProducerStateStore(settings, resDbRoot).LoadOrCreate();
            Assert.That(state.Phase, Is.EqualTo(UnityResDBProducerPhases.Ready));
            return state;
        }

        private UnityResDBProducerState PublishEmptyDeltaAndReady(
            UnityResDBProducerState ready)
        {
            var stateStore = new UnityResDBProducerStateStore(settings, resDbRoot);
            var dirty = stateStore.WriteDirtyFence(ready);
            var reconciling = stateStore.WriteReconciling(dirty);
            var published = new UnityResDBDeltaPublisher(
                settings,
                resDbRoot,
                () => new DateTime(2026, 7, 21, 0, 0, 0, DateTimeKind.Utc)
                    .AddSeconds(reconciling.Active.ProducedSequence + 1)).Publish(
                        new UnityResDBDelta(Array.Empty<IUnityResDBDeltaOperation>()),
                        reconciling.Active);
            var advanced = stateStore.WritePublishedDelta(reconciling, published.Active);
            return stateStore.WriteAcknowledged(advanced, 0);
        }

        private UnityResDBBuildEpoch CreateEpoch()
        {
            return new UnityResDBBuildEpoch(
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                Application.unityVersion,
                UnityResDBBuildEpoch.PackageVersion,
                UnityResDBBuildEpoch.KernelVersion,
                UnityResDBBuildEpoch.CheckpointSchemaVersion,
                1u,
                2u);
        }

        private string GetGenerationDirectory()
        {
            return Path.Combine(resDbRoot, "export", "snapshots", Generation);
        }

        private static void DeleteTestDirectory(string path)
        {
            if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
    }
}
