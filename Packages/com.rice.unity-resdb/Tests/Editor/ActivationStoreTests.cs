using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class ActivationStoreTests
    {
        private string projectRoot;
        private string resDbRoot;
        private UnityResDBSettings settings;
        private UnityResDBActivationStore store;

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            settings = UnityResDBSettings.Load(projectRoot);
            resDbRoot = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "activation-tests",
                Guid.NewGuid().ToString("N"));
            store = new UnityResDBActivationStore(projectRoot, resDbRoot);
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
        public void MissingActivationIsInactiveAndDoesNotCreateDirectories()
        {
            Assert.That(store.HasActivationFile, Is.False);
            Assert.That(
                store.TryValidate(settings, Application.unityVersion, out var error),
                Is.False);
            Assert.That(error, Is.Null);
            Assert.That(Directory.Exists(resDbRoot), Is.False);
        }

        [Test]
        public void ActivateWritesCanonicalProjectBoundRecordAndDeactivateRemovesIt()
        {
            store.Activate(settings, Application.unityVersion);

            Assert.That(store.HasActivationFile, Is.True);
            Assert.That(
                store.TryValidate(settings, Application.unityVersion, out var error),
                Is.True,
                error);
            var bytes = File.ReadAllBytes(store.ActivationPath);
            CollectionAssert.AreEqual(
                UnityResDBActivationRecord.ParseCanonical(bytes).ToCanonicalBytes(),
                bytes);

            store.Deactivate();

            Assert.That(store.HasActivationFile, Is.False);
        }

        [Test]
        public void UnityVersionMismatchFailsClosedWithoutChangingTheRecord()
        {
            store.Activate(settings, "0.0.activation-test");
            var original = File.ReadAllBytes(store.ActivationPath);

            Assert.That(
                store.TryValidate(settings, Application.unityVersion, out var error),
                Is.False);
            Assert.That(error, Does.Contain("does not match"));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.ActivationPath));
        }

        [Test]
        public void NonCanonicalActivationFailsClosed()
        {
            store.Activate(settings, Application.unityVersion);
            File.AppendAllText(store.ActivationPath, " ");

            Assert.That(
                store.TryValidate(settings, Application.unityVersion, out var error),
                Is.False);
            Assert.That(error, Does.Contain("invalid"));
        }

        [Test]
        public void ReactivationAtomicallyReplacesAnIncompatibleRecord()
        {
            store.Activate(settings, "0.0.activation-test");

            store.Activate(settings, Application.unityVersion);

            Assert.That(
                store.TryValidate(settings, Application.unityVersion, out var error),
                Is.True,
                error);
        }
    }
}
