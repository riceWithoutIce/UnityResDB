using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class SnapshotSchedulerCheckpointTests
    {
        private const string AssetGuidA = "11111111111111111111111111111111";
        private const string AssetGuidB = "22222222222222222222222222222222";
        private const string AssetGuidC = "33333333333333333333333333333333";

        private string allowedCheckpointRoot;
        private FakeAssetDatabase database;
        private FakeEditorEnvironment environment;
        private string projectRoot;
        private UnityResDBSettings settings;
        private string testContainer;

        public enum CheckpointCut
        {
            Enumerating,
            Metadata,
            Dependencies
        }

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            settings = UnityResDBSettings.Load(projectRoot);
            allowedCheckpointRoot = Path.GetFullPath(Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "checkpoints"));
            testContainer = Path.Combine(
                allowedCheckpointRoot,
                "t",
                Guid.NewGuid().ToString("N").Substring(0, 8));
            database = new FakeAssetDatabase();
            environment = new FakeEditorEnvironment(settings);
        }

        [TearDown]
        public void TearDown()
        {
            database?.Dispose();
            if (testContainer != null && Directory.Exists(testContainer))
            {
                Directory.Delete(testContainer, recursive: true);
            }
        }

        [Test]
        public void BusyFlagsAndManualPauseBlockWorkUntilTheQuietWindowPasses()
        {
            var store = CreateStore("busy");
            var coordinator = CreateCoordinator(store, idleUpdates: 2, quietSeconds: 0.25d);

            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.Dormant));
            Assert.That(Directory.Exists(store.CheckpointRoot), Is.False);
            Assert.That(coordinator.Start(), Is.True);

            environment.IsCompilingValue = true;
            coordinator.Tick();
            AssertBusyWithoutEpochRead(coordinator);

            environment.IsCompilingValue = false;
            environment.IsUpdatingValue = true;
            coordinator.Tick();
            AssertBusyWithoutEpochRead(coordinator);

            environment.IsUpdatingValue = false;
            environment.IsPlayingOrWillChangePlaymodeValue = true;
            coordinator.Tick();
            AssertBusyWithoutEpochRead(coordinator);

            environment.IsPlayingOrWillChangePlaymodeValue = false;
            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.WaitingForIdle));
            Assert.That(environment.CaptureCount, Is.Zero);

            environment.TimeSinceStartupValue = 0.25d;
            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.Running));
            Assert.That(coordinator.ProcessedUnitCount, Is.Zero);
            Assert.That(environment.CaptureCount, Is.EqualTo(1));

            Assert.That(coordinator.Pause(), Is.True);
            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.PausedManual));
            Assert.That(coordinator.ProcessedUnitCount, Is.Zero);

            Assert.That(coordinator.Resume(), Is.True);
            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.WaitingForIdle));
            environment.TimeSinceStartupValue = 0.50d;
            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.Running));
            Assert.That(coordinator.ProcessedUnitCount, Is.EqualTo(1));
        }

        [Test]
        public void NewAttemptPersistsBuildingBeforeTheFirstKernelUnit()
        {
            var store = CreateStore("producer-building");
            var coordinator = CreateCoordinator(store);

            StartAndPrepare(coordinator);

            var state = CreateProducerStateStore(store).LoadOrCreate();
            Assert.That(state.Phase, Is.EqualTo(UnityResDBProducerPhases.Building));
            Assert.That(state.StagingGeneration, Is.EqualTo(store.ActiveBuildId));
            Assert.That(state.Active, Is.Null);
            Assert.That(coordinator.ProcessedUnitCount, Is.Zero);
        }

        [Test]
        public void EpochChangeBeforeStepStartsANewAttemptWithoutSteppingOldKernel()
        {
            var store = CreateStore("epoch-before");
            var coordinator = CreateCoordinator(store);
            StartAndPrepare(coordinator);
            var oldAttempt = store.ActiveAttemptDirectory;

            environment.ArtifactDependencyVersion++;
            coordinator.Tick();

            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.WaitingForIdle));
            Assert.That(coordinator.ProcessedUnitCount, Is.Zero);
            Assert.That(store.ActiveReplayState.CandidatesByGuid, Is.Empty);
            coordinator.Tick();
            Assert.That(store.ActiveAttemptDirectory, Is.Not.EqualTo(oldAttempt));
            Assert.That(store.ActiveRevision, Is.EqualTo(1));
        }

        [Test]
        public void EpochChangeDuringStepDiscardsThatStepsProgressAndStartsANewAttempt()
        {
            var store = CreateStore("epoch-during");
            var coordinator = CreateCoordinator(store);
            StartAndPrepare(coordinator);
            coordinator.Tick();
            Assert.That(coordinator.ProcessedUnitCount, Is.EqualTo(1));
            var oldAttempt = store.ActiveAttemptDirectory;

            environment.MutateDependencyVersionAfterCapture = environment.CaptureCount + 1;
            coordinator.Tick();

            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.WaitingForIdle));
            Assert.That(store.ActiveReplayState.CandidatesByGuid, Is.Empty);
            coordinator.Tick();
            Assert.That(store.ActiveAttemptDirectory, Is.Not.EqualTo(oldAttempt));
            Assert.That(store.ActiveReplayState.CandidatesByGuid, Is.Empty);
        }

        [TestCase(CheckpointCut.Enumerating)]
        [TestCase(CheckpointCut.Metadata)]
        [TestCase(CheckpointCut.Dependencies)]
        public void CheckpointRoundTripAtEachKernelPhaseMatchesUninterruptedResult(CheckpointCut cut)
        {
            var store = CreateStore("roundtrip-" + cut.ToString().ToLowerInvariant());
            var coordinator = CreateCoordinator(store);
            StartAndPrepare(coordinator);
            RunUntil(coordinator, () => HasReachedCut(store.ActiveReplayState, cut));
            var revisionBeforeReload = store.ActiveRevision;
            Assert.That(revisionBeforeReload, Is.GreaterThan(1));
            if (cut == CheckpointCut.Dependencies)
            {
                Assert.That(store.ActiveReplayState.PendingEdges, Is.Not.Empty);
            }

            var restoredStore = new UnityResDBCheckpointStore(settings, store.CheckpointRoot);
            var restoredCoordinator = CreateCoordinator(restoredStore);
            Assert.That(restoredCoordinator.RequestRestoreExisting(), Is.True);
            var capturesBeforeReplay = environment.CaptureCount;
            restoredCoordinator.Tick();
            Assert.That(restoredCoordinator.State, Is.EqualTo(UnityResDBCoordinatorState.Restoring));
            Assert.That(environment.CaptureCount, Is.EqualTo(capturesBeforeReplay));
            RunUntil(
                restoredCoordinator,
                () => restoredCoordinator.State == UnityResDBCoordinatorState.Running ||
                    restoredCoordinator.State == UnityResDBCoordinatorState.Complete);
            if (cut == CheckpointCut.Dependencies)
            {
                Assert.That(restoredStore.ActiveReplayState.PendingEdges, Is.Empty);
                Assert.That(restoredStore.ActiveRevision, Is.GreaterThan(revisionBeforeReload));
            }

            RunToComplete(restoredCoordinator);
            AssertSnapshotMatchesFakeGraph(restoredCoordinator.GetResult());
        }

        [Test]
        public void CorruptDescriptorAndOrphanRecordsFallBackThenContinueTheValidChain()
        {
            var store = CreateStore("corrupt-tail");
            store.StartNewAttempt(environment.CaptureEpoch(settings));
            store.Commit(Array.Empty<UnityResDBCheckpointRecord>());
            store.Commit(new[]
            {
                UnityResDBCheckpointRecord.CandidateSeen(
                    new UnityResDBCandidate(AssetGuidA, "Assets/Fake/A.png"))
            });
            store.Commit(new[]
            {
                UnityResDBCheckpointRecord.CandidateSeen(
                    new UnityResDBCandidate(AssetGuidB, "Assets/Fake/B.png"))
            });

            var attempt = store.ActiveAttemptDirectory;
            File.WriteAllText(Path.Combine(attempt, "0000000000000003.checkpoint.json"), "{");
            File.Copy(
                Path.Combine(attempt, "0000000000000003.records.jsonl"),
                Path.Combine(attempt, "0000000000000004.records.jsonl"));
            File.WriteAllText(
                Path.Combine(attempt, "0000000000000004.checkpoint.json.tmp-interrupted"),
                "incomplete");

            var restoredStore = new UnityResDBCheckpointStore(settings, store.CheckpointRoot);
            Assert.That(restoredStore.TryRestoreLatest(out var restored), Is.True);
            Assert.That(restored.Revision, Is.EqualTo(2));
            CollectionAssert.AreEqual(
                new[] { AssetGuidA },
                restored.ReplayState.CandidatesByGuid.Keys);

            restoredStore.Commit(new[]
            {
                UnityResDBCheckpointRecord.CandidateSeen(
                    new UnityResDBCandidate(AssetGuidB, "Assets/Fake/B.png"))
            });
            Assert.That(restoredStore.ActiveRevision, Is.EqualTo(5));

            var loadedAgain = new UnityResDBCheckpointStore(settings, store.CheckpointRoot);
            Assert.That(loadedAgain.TryRestoreLatest(out var latest), Is.True);
            Assert.That(latest.Revision, Is.EqualTo(5));
            CollectionAssert.AreEqual(
                new[] { AssetGuidA, AssetGuidB },
                latest.ReplayState.CandidatesByGuid.Keys);
        }

        [Test]
        public void CheckpointStoreRejectsPathsOutsideLibraryResDBCheckpoints()
        {
            var outside = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "not-checkpoints",
                Guid.NewGuid().ToString("N"));
            Assert.Throws<InvalidDataException>(() =>
                new UnityResDBCheckpointStore(settings, outside));
            Assert.That(Directory.Exists(outside), Is.False);

            var store = CreateStore("path-boundary");
            store.StartNewAttempt(environment.CaptureEpoch(settings));
            store.Commit(Array.Empty<UnityResDBCheckpointRecord>());
            var comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            Assert.That(
                Directory.GetFiles(testContainer, "*", SearchOption.AllDirectories)
                    .All(path => Path.GetFullPath(path).StartsWith(
                        allowedCheckpointRoot + Path.DirectorySeparatorChar,
                        comparison)),
                Is.True);
        }

        [Test]
        public void KernelRejectsAValidatingCheckpointWithIncompleteRoots()
        {
            var candidate = new UnityResDBCandidate(AssetGuidA, "Assets/Fake/A.png");
            var candidates = new SortedDictionary<string, UnityResDBCandidate>(StringComparer.Ordinal)
            {
                { candidate.Guid, candidate }
            };
            var record = new UnityResDBAssetRecord(
                AssetGuidA,
                candidate.Path,
                candidate.Path.ToLowerInvariant(),
                "A",
                ".png",
                UnityResDBSettings.GetTypeId(typeof(Texture2D)),
                UnityResDBSettings.GetTypeId(typeof(TextureImporter)),
                Array.Empty<string>());
            var resume = new UnityResDBSnapshotResumeState(
                UnityResDBSnapshotPhase.Validating,
                completedRootCount: 0,
                candidates,
                new HashSet<string>(new[] { AssetGuidA }, StringComparer.Ordinal),
                new List<UnityResDBAssetRecord> { record },
                completedDependencySourceCount: 1,
                new List<UnityResDBDependencyEdge>());

            Assert.Throws<InvalidDataException>(() => new UnityResDBSnapshotKernel(
                settings,
                database,
                UnityResDBNullProgressSink.Instance,
                resume));
        }

        [Test]
        public void CompleteCheckpointDoesNotWatchOrRestartAfterLaterEpochChanges()
        {
            var store = CreateStore("complete");
            var coordinator = CreateCoordinator(store);
            StartAndPrepare(coordinator);
            RunToComplete(coordinator);
            var attemptCount = Directory.GetDirectories(
                store.CheckpointRoot,
                "attempt-*",
                SearchOption.TopDirectoryOnly).Length;
            var capturesAtCompletion = environment.CaptureCount;

            environment.ArtifactDependencyVersion++;
            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.Complete));
            Assert.That(environment.CaptureCount, Is.EqualTo(capturesAtCompletion));

            environment.ArtifactDependencyVersion--;
            var restoredStore = new UnityResDBCheckpointStore(settings, store.CheckpointRoot);
            var restoredCoordinator = CreateCoordinator(restoredStore);
            Assert.That(restoredCoordinator.RequestRestoreExisting(), Is.True);
            RunUntil(
                restoredCoordinator,
                () => restoredCoordinator.State == UnityResDBCoordinatorState.Complete);
            Assert.That(restoredCoordinator.State, Is.EqualTo(UnityResDBCoordinatorState.Complete));
            AssertSnapshotMatchesFakeGraph(restoredCoordinator.GetResult());
            Assert.That(
                Directory.GetDirectories(
                    store.CheckpointRoot,
                    "attempt-*",
                    SearchOption.TopDirectoryOnly).Length,
                Is.EqualTo(attemptCount));

            var capturesAfterRestore = environment.CaptureCount;
            environment.ArtifactDependencyVersion++;
            restoredCoordinator.Tick();
            Assert.That(environment.CaptureCount, Is.EqualTo(capturesAfterRestore));

            var mismatchedStore = new UnityResDBCheckpointStore(settings, store.CheckpointRoot);
            var mismatchedCoordinator = CreateCoordinator(mismatchedStore);
            Assert.That(mismatchedCoordinator.RequestRestoreExisting(), Is.True);
            RunUntil(
                mismatchedCoordinator,
                () => mismatchedCoordinator.State == UnityResDBCoordinatorState.Running);
            Assert.That(mismatchedCoordinator.State, Is.EqualTo(UnityResDBCoordinatorState.Running));
            Assert.That(
                Directory.GetDirectories(
                    store.CheckpointRoot,
                    "attempt-*",
                    SearchOption.TopDirectoryOnly).Length,
                Is.EqualTo(attemptCount + 1));
        }

        [Test]
        public void KernelCompletionWaitsForPublisherCommitBeforeCoordinatorCompletes()
        {
            var store = CreateStore("publication-commit");
            ControlledPublisher createdPublisher = null;
            var coordinator = CreateCoordinator(
                store,
                publisherFactory: (snapshot, generation) =>
                    createdPublisher = new ControlledPublisher(generation));
            StartAndPrepare(coordinator);

            RunUntil(
                coordinator,
                () => coordinator.State == UnityResDBCoordinatorState.Publishing);

            Assert.That(createdPublisher, Is.Not.Null);
            Assert.That(createdPublisher.StepCount, Is.Zero);
            Assert.That(coordinator.GetResult, Throws.InvalidOperationException);

            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.Publishing));
            Assert.That(createdPublisher.CommitCount, Is.Zero);

            createdPublisher.ReadyOnStep = true;
            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.Complete));
            Assert.That(createdPublisher.CommitCount, Is.EqualTo(1));
        }

        [Test]
        public void BusyAndManualPauseDoNotAdvancePublisher()
        {
            var store = CreateStore("publication-pause");
            ControlledPublisher createdPublisher = null;
            var coordinator = CreateCoordinator(
                store,
                publisherFactory: (snapshot, generation) =>
                    createdPublisher = new ControlledPublisher(generation));
            StartAndPrepare(coordinator);
            RunUntil(
                coordinator,
                () => coordinator.State == UnityResDBCoordinatorState.Publishing);

            environment.IsCompilingValue = true;
            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.PausedBusy));
            Assert.That(createdPublisher.StepCount, Is.Zero);

            environment.IsCompilingValue = false;
            Assert.That(coordinator.Pause(), Is.True);
            Assert.That(createdPublisher.FlushCount, Is.EqualTo(1));
            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.PausedManual));
            Assert.That(createdPublisher.StepCount, Is.Zero);

            Assert.That(coordinator.Resume(), Is.True);
            coordinator.Tick();
            Assert.That(createdPublisher.StepCount, Is.EqualTo(1));
        }

        [Test]
        public void EpochChangeDuringPublishingAbortsItAndStartsANewAttempt()
        {
            var store = CreateStore("publication-epoch");
            var publishers = new List<ControlledPublisher>();
            var coordinator = CreateCoordinator(
                store,
                publisherFactory: (snapshot, generation) =>
                {
                    var result = new ControlledPublisher(generation);
                    publishers.Add(result);
                    return result;
                });
            StartAndPrepare(coordinator);
            RunUntil(
                coordinator,
                () => coordinator.State == UnityResDBCoordinatorState.Publishing);
            var oldAttempt = store.ActiveAttemptDirectory;
            var oldPublisher = publishers.Single();

            environment.ArtifactDependencyVersion++;
            coordinator.Tick();

            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.WaitingForIdle));
            Assert.That(oldPublisher.AbortCount, Is.EqualTo(1));
            Assert.That(oldPublisher.DisposeCount, Is.EqualTo(1));
            coordinator.Tick();
            Assert.That(store.ActiveAttemptDirectory, Is.Not.EqualTo(oldAttempt));
            Assert.That(store.ActiveBuildId, Is.Not.EqualTo(oldPublisher.Generation));
        }

        [Test]
        public void CompleteCheckpointRecoveryReturnsToPublishingWithTheSameGeneration()
        {
            var store = CreateStore("publication-restore");
            ControlledPublisher firstPublisher = null;
            var coordinator = CreateCoordinator(
                store,
                publisherFactory: (snapshot, generation) =>
                    firstPublisher = new ControlledPublisher(generation));
            StartAndPrepare(coordinator);
            RunUntil(
                coordinator,
                () => coordinator.State == UnityResDBCoordinatorState.Publishing);
            var generation = firstPublisher.Generation;
            coordinator.FlushForShutdown();

            ControlledPublisher restoredPublisher = null;
            var restoredStore = new UnityResDBCheckpointStore(settings, store.CheckpointRoot);
            var restoredCoordinator = CreateCoordinator(
                restoredStore,
                publisherFactory: (snapshot, restoredGeneration) =>
                    restoredPublisher = new ControlledPublisher(restoredGeneration));
            Assert.That(restoredCoordinator.RequestRestoreExisting(), Is.True);
            RunUntil(
                restoredCoordinator,
                () => restoredCoordinator.State == UnityResDBCoordinatorState.Publishing);

            Assert.That(restoredPublisher, Is.Not.Null);
            Assert.That(restoredPublisher.Generation, Is.EqualTo(generation));
            Assert.That(restoredCoordinator.State, Is.Not.EqualTo(UnityResDBCoordinatorState.Complete));
        }

        [Test]
        public void PublisherFailureMovesCoordinatorToFailed()
        {
            var store = CreateStore("publication-failure");
            ControlledPublisher createdPublisher = null;
            var coordinator = CreateCoordinator(
                store,
                publisherFactory: (snapshot, generation) =>
                    createdPublisher = new ControlledPublisher(generation)
                    {
                        FailOnStep = true
                    });
            StartAndPrepare(coordinator);
            RunUntil(
                coordinator,
                () => coordinator.State == UnityResDBCoordinatorState.Publishing);

            coordinator.Tick();

            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.Failed));
            StringAssert.Contains("Snapshot publication failed.", coordinator.LastError);
            Assert.That(createdPublisher.AbortCount, Is.EqualTo(1));
            Assert.That(createdPublisher.DisposeCount, Is.EqualTo(1));
        }

        [Test]
        public void PublisherFactoryFailureMovesCoordinatorToFailed()
        {
            var store = CreateStore("publication-factory-failure");
            var coordinator = CreateCoordinator(
                store,
                publisherFactory: (snapshot, generation) =>
                    throw new IOException("publisher factory failure"));
            StartAndPrepare(coordinator);

            RunUntil(
                coordinator,
                () => coordinator.State == UnityResDBCoordinatorState.Failed);

            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.Failed));
            StringAssert.Contains("Snapshot publisher could not be created.", coordinator.LastError);
            var state = CreateProducerStateStore(store).LoadOrCreate();
            Assert.That(state.Phase, Is.EqualTo(UnityResDBProducerPhases.Failed));
            Assert.That(state.StagingGeneration, Is.EqualTo(store.ActiveBuildId));
            Assert.That(state.LastError, Does.Contain("Snapshot publisher could not be created."));
        }

        private UnityResDBCheckpointStore CreateStore(string name)
        {
            return new UnityResDBCheckpointStore(
                settings,
                Path.Combine(testContainer, name, "static-snapshot-v1"));
        }

        private UnityResDBSnapshotCoordinator CreateCoordinator(
            UnityResDBCheckpointStore store,
            int idleUpdates = 1,
            double quietSeconds = 0d,
            Func<UnityResDBSnapshot, string, IUnityResDBSnapshotPublisher> publisherFactory = null)
        {
            return new UnityResDBSnapshotCoordinator(
                settings,
                environment,
                store,
                (sink, resume) => new UnityResDBSnapshotKernel(settings, database, sink, resume),
                TimeSpan.Zero,
                maxOperationsPerTick: 1,
                checkpointRecordLimit: 1,
                checkpointIntervalSeconds: 1000d,
                idleUpdateCount: idleUpdates,
                quietSeconds: quietSeconds,
                publisherFactory: publisherFactory ?? ((snapshot, generation) =>
                    new ImmediatePublisher(generation)),
                producerStateStore: CreateProducerStateStore(store));
        }

        private UnityResDBProducerStateStore CreateProducerStateStore(
            UnityResDBCheckpointStore store)
        {
            return new UnityResDBProducerStateStore(
                settings,
                Path.GetDirectoryName(store.CheckpointRoot));
        }

        private void StartAndPrepare(UnityResDBSnapshotCoordinator coordinator)
        {
            Assert.That(coordinator.Start(), Is.True);
            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.Running));
            Assert.That(coordinator.ProcessedUnitCount, Is.Zero);
        }

        private void RunToComplete(UnityResDBSnapshotCoordinator coordinator)
        {
            RunUntil(coordinator, () => coordinator.State == UnityResDBCoordinatorState.Complete);
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.Complete), coordinator.LastError);
        }

        private void RunUntil(UnityResDBSnapshotCoordinator coordinator, Func<bool> predicate)
        {
            var ticks = 0;
            while (!predicate() &&
                coordinator.State != UnityResDBCoordinatorState.Failed &&
                ticks < 1000)
            {
                environment.TimeSinceStartupValue += 0.01d;
                coordinator.Tick();
                ticks++;
            }

            Assert.That(predicate(), Is.True, coordinator.LastError);
        }

        private static bool HasReachedCut(
            UnityResDBCheckpointReplayState state,
            CheckpointCut cut)
        {
            switch (cut)
            {
                case CheckpointCut.Enumerating:
                    return state.Phase == UnityResDBSnapshotPhase.Enumerating &&
                        state.CompletedRootCount == 0 &&
                        state.CandidatesByGuid.Count == 1;
                case CheckpointCut.Metadata:
                    return state.Phase == UnityResDBSnapshotPhase.Metadata &&
                        state.CompletedCandidateGuids.Count == 1;
                case CheckpointCut.Dependencies:
                    return state.Phase == UnityResDBSnapshotPhase.Dependencies &&
                        state.PendingEdges.Count > 0;
                default:
                    throw new ArgumentOutOfRangeException(nameof(cut));
            }
        }

        private void AssertBusyWithoutEpochRead(UnityResDBSnapshotCoordinator coordinator)
        {
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBCoordinatorState.PausedBusy));
            Assert.That(coordinator.ProcessedUnitCount, Is.Zero);
            Assert.That(environment.CaptureCount, Is.Zero);
        }

        private static void AssertSnapshotMatchesFakeGraph(UnityResDBSnapshot snapshot)
        {
            CollectionAssert.AreEqual(
                new[] { AssetGuidA, AssetGuidB, AssetGuidC },
                snapshot.Assets.Select(asset => asset.Guid));
            CollectionAssert.AreEqual(
                new[]
                {
                    AssetGuidB + ">" + AssetGuidA,
                    AssetGuidC + ">" + AssetGuidA,
                    AssetGuidC + ">" + AssetGuidB
                },
                snapshot.DependencyEdges.Select(edge => edge.SourceGuid + ">" + edge.TargetGuid));
        }

        private sealed class FakeEditorEnvironment : IUnityResDBEditorEnvironment
        {
            private readonly UnityResDBSettings settings;

            public FakeEditorEnvironment(UnityResDBSettings settings)
            {
                this.settings = settings;
            }

            public bool IsCompilingValue { get; set; }

            public bool IsUpdatingValue { get; set; }

            public bool IsPlayingOrWillChangePlaymodeValue { get; set; }

            public double TimeSinceStartupValue { get; set; }

            public uint ArtifactDependencyVersion { get; set; } = 10;

            public uint ArtifactProcessedVersion { get; set; } = 20;

            public int CaptureCount { get; private set; }

            public int MutateDependencyVersionAfterCapture { get; set; } = -1;

            public bool IsCompiling => IsCompilingValue;

            public bool IsUpdating => IsUpdatingValue;

            public bool IsPlayingOrWillChangePlaymode => IsPlayingOrWillChangePlaymodeValue;

            public double TimeSinceStartup => TimeSinceStartupValue;

            public UnityResDBBuildEpoch CaptureEpoch(UnityResDBSettings currentSettings)
            {
                Assert.That(currentSettings, Is.SameAs(settings));
                CaptureCount++;
                var result = new UnityResDBBuildEpoch(
                    settings.ProjectId,
                    settings.InstanceId,
                    settings.SettingsHash,
                    "2022.3.47f1",
                    UnityResDBBuildEpoch.PackageVersion,
                    UnityResDBBuildEpoch.KernelVersion,
                    UnityResDBBuildEpoch.CheckpointSchemaVersion,
                    ArtifactDependencyVersion,
                    ArtifactProcessedVersion);
                if (CaptureCount == MutateDependencyVersionAfterCapture)
                {
                    ArtifactDependencyVersion++;
                }

                return result;
            }
        }

        private sealed class ImmediatePublisher : IUnityResDBSnapshotPublisher
        {
            public ImmediatePublisher(string generation)
            {
                Generation = generation;
                Phase = UnityResDBSnapshotPublicationPhase.Initializing;
            }

            public UnityResDBSnapshotPublicationPhase Phase { get; private set; }

            public long ProcessedUnitCount { get; private set; }

            public string Generation { get; }

            public string ManifestSha256 => null;

            public string LastError => null;

            public bool IsReadyToCommit =>
                Phase == UnityResDBSnapshotPublicationPhase.ReadyToCommit;

            public bool IsComplete => Phase == UnityResDBSnapshotPublicationPhase.Complete;

            public bool IsFailed => false;

            public void Step(TimeSpan budget, int maxOperations)
            {
                ProcessedUnitCount++;
                Phase = UnityResDBSnapshotPublicationPhase.ReadyToCommit;
            }

            public void Commit()
            {
                Phase = UnityResDBSnapshotPublicationPhase.Complete;
            }

            public void Flush()
            {
            }

            public void Abort()
            {
            }

            public void Dispose()
            {
            }
        }

        private sealed class ControlledPublisher : IUnityResDBSnapshotPublisher
        {
            public ControlledPublisher(string generation)
            {
                Generation = generation;
                Phase = UnityResDBSnapshotPublicationPhase.Initializing;
            }

            public UnityResDBSnapshotPublicationPhase Phase { get; private set; }

            public long ProcessedUnitCount => StepCount;

            public string Generation { get; }

            public string ManifestSha256 => null;

            public string LastError { get; private set; }

            public bool ReadyOnStep { get; set; }

            public bool FailOnStep { get; set; }

            public int StepCount { get; private set; }

            public int CommitCount { get; private set; }

            public int FlushCount { get; private set; }

            public int AbortCount { get; private set; }

            public int DisposeCount { get; private set; }

            public bool IsReadyToCommit =>
                Phase == UnityResDBSnapshotPublicationPhase.ReadyToCommit;

            public bool IsComplete => Phase == UnityResDBSnapshotPublicationPhase.Complete;

            public bool IsFailed => Phase == UnityResDBSnapshotPublicationPhase.Failed;

            public void Step(TimeSpan budget, int maxOperations)
            {
                StepCount++;
                if (FailOnStep)
                {
                    LastError = "controlled publication failure";
                    Phase = UnityResDBSnapshotPublicationPhase.Failed;
                }
                else if (ReadyOnStep)
                {
                    Phase = UnityResDBSnapshotPublicationPhase.ReadyToCommit;
                }
            }

            public void Commit()
            {
                CommitCount++;
                Phase = UnityResDBSnapshotPublicationPhase.Complete;
            }

            public void Flush()
            {
                FlushCount++;
            }

            public void Abort()
            {
                AbortCount++;
            }

            public void Dispose()
            {
                DisposeCount++;
            }
        }

        private sealed class FakeAssetDatabase : IUnityResDBAssetDatabase, IDisposable
        {
            private static readonly string[] Guids = { AssetGuidA, AssetGuidB, AssetGuidC };

            private readonly Dictionary<string, Texture2D> assetsByPath =
                new Dictionary<string, Texture2D>(StringComparer.Ordinal)
                {
                    { "Assets/Fake/A.png", new Texture2D(1, 1) { name = "A" } },
                    { "Assets/Fake/B.png", new Texture2D(1, 1) { name = "B" } },
                    { "Assets/Fake/C.png", new Texture2D(1, 1) { name = "C" } }
                };

            private readonly Dictionary<string, string> pathByGuid =
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { AssetGuidA, "Assets/Fake/A.png" },
                    { AssetGuidB, "Assets/Fake/B.png" },
                    { AssetGuidC, "Assets/Fake/C.png" }
                };

            public string[] FindAssets(string root)
            {
                return Guids.ToArray();
            }

            public string GuidToAssetPath(string guid)
            {
                return pathByGuid.TryGetValue(guid, out var path) ? path : string.Empty;
            }

            public bool IsValidFolder(string path)
            {
                return false;
            }

            public Type GetMainAssetTypeAtPath(string path)
            {
                return assetsByPath.ContainsKey(path) ? typeof(Texture2D) : null;
            }

            public Type GetImporterType(string path)
            {
                return assetsByPath.ContainsKey(path) ? typeof(TextureImporter) : null;
            }

            public string AssetPathToGuid(string path)
            {
                return pathByGuid.FirstOrDefault(pair =>
                    string.Equals(pair.Value, path, StringComparison.Ordinal)).Key ?? string.Empty;
            }

            public UnityEngine.Object LoadMainAssetAtPath(string path)
            {
                return assetsByPath.TryGetValue(path, out var asset) ? asset : null;
            }

            public string[] GetLabels(UnityEngine.Object asset)
            {
                return Array.Empty<string>();
            }

            public string[] GetDependencies(string path)
            {
                switch (path)
                {
                    case "Assets/Fake/A.png":
                        return new[] { path };
                    case "Assets/Fake/B.png":
                        return new[] { path, "Assets/Fake/A.png" };
                    case "Assets/Fake/C.png":
                        return new[] { path, "Assets/Fake/B.png", "Assets/Fake/A.png" };
                    default:
                        return Array.Empty<string>();
                }
            }

            public void Dispose()
            {
                foreach (var asset in assetsByPath.Values)
                {
                    UnityEngine.Object.DestroyImmediate(asset);
                }
            }
        }
    }
}
