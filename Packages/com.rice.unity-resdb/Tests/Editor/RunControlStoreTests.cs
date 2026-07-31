using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class RunControlStoreTests
    {
        private string projectRoot;
        private string resDbRoot;
        private UnityResDBSettings settings;
        private UnityResDBRunControlStore store;

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            settings = StagedSnapshotTestSupport.CreateVersionTwoSettings(projectRoot);
            resDbRoot = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "run-control-tests",
                Guid.NewGuid().ToString("N"));
            store = new UnityResDBRunControlStore(projectRoot, resDbRoot);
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
        public void MissingPauseDoesNotCreateProjectState()
        {
            Assert.That(store.HasPauseFile, Is.False);
            Assert.That(
                store.TryValidate(settings, Application.unityVersion, out var error),
                Is.False);
            Assert.That(error, Is.Null);
            Assert.That(Directory.Exists(resDbRoot), Is.False);
        }

        [Test]
        public void PausePersistsCanonicalProjectBoundGateUntilResume()
        {
            store.Pause(settings, Application.unityVersion);

            Assert.That(store.HasPauseFile, Is.True);
            Assert.That(
                store.TryValidate(settings, Application.unityVersion, out var error),
                Is.True,
                error);
            var bytes = File.ReadAllBytes(store.PausePath);
            CollectionAssert.AreEqual(
                UnityResDBPauseRecord.ParseCanonical(bytes).ToCanonicalBytes(),
                bytes);

            store.Resume();

            Assert.That(store.HasPauseFile, Is.False);
        }

        [Test]
        public void InvalidPauseStillExistsAndFailsClosedUntilExplicitResume()
        {
            store.Pause(settings, Application.unityVersion);
            File.AppendAllText(store.PausePath, " ");

            Assert.That(store.HasPauseFile, Is.True);
            Assert.That(
                store.TryValidate(settings, Application.unityVersion, out var error),
                Is.False);
            Assert.That(error, Does.Contain("invalid"));

            store.Resume();
            Assert.That(store.HasPauseFile, Is.False);
        }
    }
}
