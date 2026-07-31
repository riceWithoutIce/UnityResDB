using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class ChangeReconcileCoordinatorTests
    {
        private const string Generation = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";

        private FakeEditorEnvironment environment;
        private int graphLoadCount;
        private int nextBatchId;
        private int publishCount;
        private UnityResDBChangeQueueStore queueStore;
        private long revision;
        private string resDbRoot;
        private UnityResDBSettings settings;
        private UnityResDBProducerStateStore stateStore;

        [SetUp]
        public void SetUp()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            settings = StagedSnapshotTestSupport.CreateLegacySettings(projectRoot);
            graphLoadCount = 0;
            nextBatchId = 0;
            publishCount = 0;
            revision = 0;
            resDbRoot = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "tests",
                "change-reconcile-coordinator",
                Guid.NewGuid().ToString("N"));
            environment = new FakeEditorEnvironment(settings);
            queueStore = new UnityResDBChangeQueueStore(settings, resDbRoot);
            stateStore = new UnityResDBProducerStateStore(settings, resDbRoot);
            PublishEmptySnapshot();
            AddPendingBatch("Assets/Incremental/Missing.asset");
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
        public void QuietReconcilePublishesEvenAnEmptyDeltaThenAcknowledgesTheWholeQueue()
        {
            using (var coordinator = CreateCoordinator())
            {
                coordinator.Start();
                RunToTerminal(coordinator);

                var state = stateStore.LoadOrCreate();
                Assert.That(coordinator.State, Is.EqualTo(UnityResDBChangeCoordinatorState.Complete));
                Assert.That(publishCount, Is.EqualTo(1));
                Assert.That(state.Phase, Is.EqualTo(UnityResDBProducerPhases.Ready));
                Assert.That(state.Dirty, Is.False);
                Assert.That(state.PendingCount, Is.Zero);
                Assert.That(state.Active.ProducedSequence, Is.EqualTo(1));
                Assert.That(queueStore.LoadPending(), Is.Empty);
                Assert.That(File.ReadAllBytes(GetDeltaOperationsPath(1)), Is.Empty);
                Assert.That(CountAcknowledgedBatchFiles(), Is.EqualTo(1));
            }
        }

        [Test]
        public void BusyInterruptionRequiresANewQuietWindowBeforeAssetDatabaseWorkResumes()
        {
            using (var coordinator = CreateCoordinator())
            {
                coordinator.Start();
                AdvanceThroughGraphLoad(coordinator);
                var processedBeforeBusy = coordinator.ProcessedUnitCount;

                environment.IsUpdatingValue = true;
                coordinator.Tick();
                Assert.That(coordinator.State, Is.EqualTo(UnityResDBChangeCoordinatorState.PausedBusy));

                environment.IsUpdatingValue = false;
                environment.TimeSinceStartupValue += 0.25d;
                coordinator.Tick();
                Assert.That(coordinator.State, Is.EqualTo(UnityResDBChangeCoordinatorState.WaitingForIdle));
                Assert.That(coordinator.ProcessedUnitCount, Is.EqualTo(processedBeforeBusy));

                environment.TimeSinceStartupValue += 0.25d;
                coordinator.Tick();
                Assert.That(coordinator.ProcessedUnitCount, Is.GreaterThan(processedBeforeBusy));
            }
        }

        [Test]
        public void ManualPauseAndResumeRestartTheQuietWindow()
        {
            using (var coordinator = CreateCoordinator())
            {
                coordinator.Start();
                Assert.That(coordinator.Pause(), Is.True);
                coordinator.Tick();
                Assert.That(coordinator.State, Is.EqualTo(UnityResDBChangeCoordinatorState.PausedManual));
                Assert.That(graphLoadCount, Is.Zero);

                Assert.That(coordinator.Resume(), Is.True);
                coordinator.Tick();
                Assert.That(coordinator.State, Is.EqualTo(UnityResDBChangeCoordinatorState.WaitingForIdle));
                Assert.That(graphLoadCount, Is.Zero);

                environment.TimeSinceStartupValue += 0.25d;
                coordinator.Tick();
                Assert.That(coordinator.State, Is.EqualTo(UnityResDBChangeCoordinatorState.LoadingActiveGraph));
                Assert.That(graphLoadCount, Is.EqualTo(1));
            }
        }

        [Test]
        public void ObservationRevisionChangeDiscardsTheLoadedAttemptAndConsumesTheExpandedBatchSet()
        {
            var firstLoad = new TaskCompletionSource<UnityResDBPublishedSnapshot>();
            Func<Task<UnityResDBPublishedSnapshot>> loader = () =>
            {
                graphLoadCount++;
                return graphLoadCount == 1
                    ? firstLoad.Task
                    : Task.FromResult(ReadActive());
            };
            using (var coordinator = CreateCoordinator(graphLoader: loader))
            {
                coordinator.Start();
                AdvanceToAttemptStart(coordinator);
                Assert.That(graphLoadCount, Is.EqualTo(1));

                AddPendingBatch("Assets/Incremental/AlsoMissing.asset");
                revision++;
                coordinator.NotifyObservationChanged();
                firstLoad.SetResult(ReadActive());

                RunToTerminal(coordinator);

                var state = stateStore.LoadOrCreate();
                Assert.That(coordinator.State, Is.EqualTo(UnityResDBChangeCoordinatorState.Complete));
                Assert.That(graphLoadCount, Is.EqualTo(2));
                Assert.That(publishCount, Is.EqualTo(1));
                Assert.That(state.Active.ProducedSequence, Is.EqualTo(1));
                Assert.That(state.Dirty, Is.False);
                Assert.That(state.PendingCount, Is.Zero);
                Assert.That(CountAcknowledgedBatchFiles(), Is.EqualTo(2));
            }
        }

        [TestCase("BeforeProducerStateCommit", 0, true)]
        [TestCase("BeforeQueueAcknowledge", 1, true)]
        [TestCase("BeforeCleanStateCommit", 1, false)]
        public void CommitFaultWindowsRemainDirtyAndNeverClaimAcknowledgedWorkIsFresh(
            string faultPointName,
            long expectedSequence,
            bool expectPendingDirectory)
        {
            var faultPoint = (UnityResDBChangeCommitFaultPoint)Enum.Parse(
                typeof(UnityResDBChangeCommitFaultPoint),
                faultPointName);
            using (var coordinator = CreateCoordinator(
                faultInjector: point =>
                {
                    if (point == faultPoint)
                    {
                        throw new InvalidOperationException("Injected commit fault.");
                    }
                }))
            {
                coordinator.Start();
                RunToTerminal(coordinator);

                var state = stateStore.LoadOrCreate();
                Assert.That(coordinator.State, Is.EqualTo(UnityResDBChangeCoordinatorState.Failed));
                Assert.That(state.Phase, Is.EqualTo(UnityResDBProducerPhases.Reconciling));
                Assert.That(state.Dirty, Is.True);
                Assert.That(state.PendingCount, Is.EqualTo(1));
                Assert.That(state.Active.ProducedSequence, Is.EqualTo(expectedSequence));
                Assert.That(Directory.Exists(queueStore.PendingRoot), Is.EqualTo(expectPendingDirectory));
                Assert.That(File.Exists(GetDeltaOperationsPath(1)), Is.True);
                Assert.That(
                    CountAcknowledgedBatchFiles(),
                    Is.EqualTo(expectPendingDirectory ? 0 : 1));
            }
        }

        private UnityResDBChangeReconcileCoordinator CreateCoordinator(
            Func<Task<UnityResDBPublishedSnapshot>> graphLoader = null,
            Action<UnityResDBChangeCommitFaultPoint> faultInjector = null)
        {
            return new UnityResDBChangeReconcileCoordinator(
                settings,
                environment,
                () => revision,
                new EmptyAssetDatabase(),
                queueStore,
                stateStore,
                TimeSpan.Zero,
                maxOperationsPerTick: 1,
                idleUpdateCount: 2,
                quietSeconds: 0.25d,
                graphLoader: graphLoader ?? (() =>
                {
                    graphLoadCount++;
                    return Task.FromResult(ReadActive());
                }),
                publishDelta: (delta, active) =>
                {
                    publishCount++;
                    return new UnityResDBDeltaPublisher(
                        settings,
                        resDbRoot,
                        () => new DateTime(2026, 7, 22, 0, 0, 1, DateTimeKind.Utc))
                        .Publish(delta, active);
                },
                faultInjector: faultInjector,
                settingsLoader: _ => settings);
        }

        private void AdvanceToAttemptStart(UnityResDBChangeReconcileCoordinator coordinator)
        {
            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBChangeCoordinatorState.WaitingForIdle));
            environment.TimeSinceStartupValue += 0.25d;
            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBChangeCoordinatorState.LoadingActiveGraph));
        }

        private void AdvanceThroughGraphLoad(UnityResDBChangeReconcileCoordinator coordinator)
        {
            AdvanceToAttemptStart(coordinator);
            coordinator.Tick();
            Assert.That(coordinator.State, Is.EqualTo(UnityResDBChangeCoordinatorState.ReadingFinalFacts));
        }

        private void RunToTerminal(UnityResDBChangeReconcileCoordinator coordinator)
        {
            for (var step = 0; step < 200; step++)
            {
                if (coordinator.State == UnityResDBChangeCoordinatorState.Complete ||
                    coordinator.State == UnityResDBChangeCoordinatorState.BulkRequired ||
                    coordinator.State == UnityResDBChangeCoordinatorState.Failed)
                {
                    return;
                }

                environment.TimeSinceStartupValue += 0.25d;
                coordinator.Tick();
            }

            Assert.Fail("Incremental reconcile did not reach a terminal state.");
        }

        private void AddPendingBatch(string path)
        {
            var previous = stateStore.LoadOrCreate();
            var batchId = "10000000-0000-4000-8000-" + (++nextBatchId).ToString("D12");
            var batch = new UnityResDBChangeBatch(
                UnityResDBBuildEpoch.PackageVersion,
                batchId,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                previous.Active,
                new[] { path },
                Array.Empty<string>(),
                Array.Empty<UnityResDBChangeMove>(),
                Array.Empty<string>());
            var dirty = stateStore.WriteDirtyFence(previous);
            queueStore.Commit(batch);
            stateStore.WritePending(dirty, queueStore.CountPendingBatches());
        }

        private void PublishEmptySnapshot()
        {
            using (var publisher = new UnityResDBSnapshotPublisher(
                settings,
                new UnityResDBSnapshot(
                    settings,
                    new List<UnityResDBAssetRecord>(),
                    new List<UnityResDBDependencyEdge>()),
                Generation,
                resDbRoot,
                () => new DateTime(2026, 7, 22, 0, 0, 0, DateTimeKind.Utc),
                settingsLoader: _ => settings))
            {
                for (var step = 0;
                    !publisher.IsReadyToCommit && !publisher.IsFailed && step < 1000;
                    step++)
                {
                    publisher.Step(TimeSpan.Zero, 1);
                }

                Assert.That(publisher.IsReadyToCommit, Is.True, publisher.LastError);
                publisher.Commit();
                Assert.That(publisher.IsComplete, Is.True, publisher.LastError);
            }
        }

        private UnityResDBPublishedSnapshot ReadActive()
        {
            return new UnityResDBPublishedSnapshotReader(settings, resDbRoot).ReadActive();
        }

        private string GetDeltaOperationsPath(long sequence)
        {
            return Path.Combine(
                resDbRoot,
                "export",
                "deltas",
                Generation,
                sequence.ToString(System.Globalization.CultureInfo.InvariantCulture),
                UnityResDBPayloadDescriptor.OperationsFileName);
        }

        private int CountAcknowledgedBatchFiles()
        {
            var root = Path.Combine(resDbRoot, "watch", "acknowledged");
            return Directory.Exists(root)
                ? Directory.GetFiles(root, "*.json", SearchOption.AllDirectories).Length
                : 0;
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

            public bool IsCompiling => IsCompilingValue;

            public bool IsUpdating => IsUpdatingValue;

            public bool IsPlayingOrWillChangePlaymode => IsPlayingOrWillChangePlaymodeValue;

            public double TimeSinceStartup => TimeSinceStartupValue;

            public UnityResDBBuildEpoch CaptureEpoch(UnityResDBSettings currentSettings)
            {
                Assert.That(currentSettings, Is.SameAs(settings));
                return new UnityResDBBuildEpoch(
                    settings.ProjectId,
                    settings.InstanceId,
                    settings.SettingsHash,
                    "2022.3.47f1",
                    UnityResDBBuildEpoch.PackageVersion,
                    UnityResDBBuildEpoch.KernelVersion,
                    UnityResDBBuildEpoch.CheckpointSchemaVersion,
                    10,
                    20);
            }
        }

        private sealed class EmptyAssetDatabase : IUnityResDBAssetDatabase
        {
            public string[] FindAssets(string root)
            {
                return Array.Empty<string>();
            }

            public string GuidToAssetPath(string guid)
            {
                return string.Empty;
            }

            public bool IsValidFolder(string path)
            {
                return false;
            }

            public Type GetMainAssetTypeAtPath(string path)
            {
                return null;
            }

            public Type GetImporterType(string path)
            {
                return null;
            }

            public string AssetPathToGuid(string path)
            {
                return string.Empty;
            }

            public UnityEngine.Object LoadMainAssetAtPath(string path)
            {
                return null;
            }

            public string[] GetLabels(UnityEngine.Object asset)
            {
                return Array.Empty<string>();
            }

            public string[] GetDependencies(string path)
            {
                return Array.Empty<string>();
            }
        }
    }
}
