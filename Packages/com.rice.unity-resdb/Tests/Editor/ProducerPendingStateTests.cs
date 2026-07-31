using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class ProducerPendingStateTests
    {
        private const string Generation = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
        private const string ManifestSha256 =
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

        private string resDbRoot;
        private UnityResDBSettings settings;
        private UnityResDBProducerStateStore store;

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
                "producer-pending",
                Guid.NewGuid().ToString("N"));
            store = new UnityResDBProducerStateStore(settings, resDbRoot);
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
        public void DirtyFenceReservesOneWorkItemBeforeExactPendingCount()
        {
            var initial = store.LoadOrCreate();

            var fenced = store.WriteDirtyFence(initial);
            var pending = store.WritePending(fenced, 7);
            var persisted = UnityResDBProducerState.ParseCanonical(
                File.ReadAllBytes(store.StatePath));

            Assert.That(fenced.Dirty, Is.True);
            Assert.That(fenced.PendingCount, Is.EqualTo(1));
            Assert.That(pending.Dirty, Is.True);
            Assert.That(pending.PendingCount, Is.EqualTo(7));
            Assert.That(persisted, Is.EqualTo(pending));
        }

        [Test]
        public void PendingSummaryRequiresAnExistingDirtyFence()
        {
            var initial = store.LoadOrCreate();

            Assert.Throws<InvalidOperationException>(() => store.WritePending(initial, 1));
            Assert.That(store.LoadOrCreate(), Is.EqualTo(initial));
        }

        [Test]
        public void ReadyCommitRefusesToEraseObservedChanges()
        {
            var initial = store.LoadOrCreate();
            var fenced = store.WriteDirtyFence(initial);

            Assert.Throws<InvalidOperationException>(() => store.WriteReady(
                fenced,
                Generation,
                ManifestSha256));
            Assert.That(store.LoadOrCreate(), Is.EqualTo(fenced));
        }

        [Test]
        public void DirtyFenceRefusesSafeIntegerOverflow()
        {
            var initial = store.LoadOrCreate();
            var full = new UnityResDBProducerState(
                initial.ProducerVersion,
                initial.ProjectId,
                initial.InstanceId,
                initial.SettingsHash,
                initial.Phase,
                true,
                UnityResDBProtocol.MaxSafeInteger,
                initial.Active,
                initial.StagingGeneration,
                initial.LastError);
            UnityResDBAtomicFile.Replace(resDbRoot, store.StatePath, full.ToCanonicalBytes());

            Assert.Throws<InvalidDataException>(() => store.WriteDirtyFence(full));
            Assert.That(store.LoadOrCreate(), Is.EqualTo(full));
        }
    }
}
