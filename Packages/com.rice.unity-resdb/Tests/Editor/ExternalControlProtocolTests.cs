using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class ExternalControlProtocolTests
    {
        private string projectRoot;
        private string resDbRoot;
        private UnityResDBExternalControlStore store;

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            resDbRoot = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "external-control-tests",
                Guid.NewGuid().ToString("N"));
            store = new UnityResDBExternalControlStore(projectRoot, resDbRoot);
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
        public void MissingControlStateDoesNotCreateDirectories()
        {
            Assert.That(store.TryReadConfiguration(out _, out var configError), Is.False);
            Assert.That(configError, Is.Null);
            Assert.That(store.TryReadStatus(out _, out var statusError), Is.False);
            Assert.That(statusError, Is.Null);
            foreach (UnityResDBExternalCommandSlot slot in Enum.GetValues(
                typeof(UnityResDBExternalCommandSlot)))
            {
                Assert.That(store.TryReadCommand(slot, out _, out var error), Is.False);
                Assert.That(error, Is.Null);
            }

            Assert.That(Directory.Exists(resDbRoot), Is.False);
        }

        [Test]
        public void InitializeWritesCanonicalProjectBoundConfiguration()
        {
            var initialized = store.InitializeDefault(
                Application.unityVersion,
                new DateTime(2026, 7, 27, 8, 30, 0, DateTimeKind.Utc));

            Assert.That(initialized.MatchesProject(projectRoot, Application.unityVersion), Is.True);
            Assert.That(initialized.Roots, Is.EqualTo(new[] { "Assets" }));
            Assert.That(initialized.Excludes, Is.EqualTo(new[] { "**/AIWork/**" }));
            Assert.That(
                initialized.Providers,
                Is.EqualTo(UnityResDBExternalControlProtocol.RequiredProviders));
            var bytes = File.ReadAllBytes(store.Paths.ConfigurationPath);
            CollectionAssert.AreEqual(initialized.ToCanonicalBytes(), bytes);
            var parsed = UnityResDBExternalProjectConfiguration.ParseCanonical(bytes);
            Assert.That(parsed.ConfigurationHash, Is.EqualTo(initialized.ConfigurationHash));
        }

        [Test]
        public void InitializeIsIdempotentAndDoesNotRotateIdentity()
        {
            var first = Initialize();
            var original = File.ReadAllBytes(store.Paths.ConfigurationPath);

            var second = store.InitializeDefault(
                Application.unityVersion,
                DateTime.UtcNow.AddDays(1));

            Assert.That(second.ProjectId, Is.EqualTo(first.ProjectId));
            Assert.That(second.InitializedUtc, Is.EqualTo(first.InitializedUtc));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.Paths.ConfigurationPath));
        }

        [Test]
        public void InvalidConfigurationFailsClosedWithoutReplacement()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(store.Paths.ConfigurationPath));
            File.WriteAllText(store.Paths.ConfigurationPath, "{}\n");
            var original = File.ReadAllBytes(store.Paths.ConfigurationPath);

            Assert.That(
                store.TryReadConfiguration(out _, out var error),
                Is.False);
            Assert.That(error, Does.Contain("invalid"));
            Assert.Throws<InvalidDataException>(() => store.InitializeDefault(
                Application.unityVersion,
                DateTime.UtcNow));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.Paths.ConfigurationPath));
        }

        [Test]
        public void FullAndIncrementalCommandsShareOneBoundedIndexSlot()
        {
            Initialize();
            var full = store.Enqueue(
                UnityResDBExternalCommandKind.FullIndex,
                Application.unityVersion,
                DateTime.UtcNow);

            var exception = Assert.Throws<InvalidOperationException>(() => store.Enqueue(
                UnityResDBExternalCommandKind.IncrementalIndex,
                Application.unityVersion,
                DateTime.UtcNow));
            Assert.That(exception.Message, Does.Contain("Index"));
            Assert.That(
                store.TryReadCommand(
                    UnityResDBExternalCommandSlot.Index,
                    out var pending,
                    out var error),
                Is.True,
                error);
            Assert.That(pending.CommandId, Is.EqualTo(full.CommandId));
            Assert.That(Directory.GetFiles(store.Paths.RequestsRoot).Length, Is.EqualTo(1));
        }

        [Test]
        public void PauseAndResumeCommandsShareOneBoundedRunControlSlot()
        {
            Initialize();
            var pause = store.Enqueue(
                UnityResDBExternalCommandKind.Pause,
                Application.unityVersion,
                DateTime.UtcNow);

            Assert.Throws<InvalidOperationException>(() => store.Enqueue(
                UnityResDBExternalCommandKind.Resume,
                Application.unityVersion,
                DateTime.UtcNow));
            Assert.That(
                store.TryReadCommand(
                    UnityResDBExternalCommandSlot.RunControl,
                    out var pending,
                    out var error),
                Is.True,
                error);
            Assert.That(pending.CommandId, Is.EqualTo(pause.CommandId));
            Assert.That(Directory.GetFiles(store.Paths.RequestsRoot).Length, Is.EqualTo(1));
        }

        [Test]
        public void CancelUsesAnIndependentFixedSlot()
        {
            Initialize();
            store.Enqueue(
                UnityResDBExternalCommandKind.FullIndex,
                Application.unityVersion,
                DateTime.UtcNow);
            store.Enqueue(
                UnityResDBExternalCommandKind.Cancel,
                Application.unityVersion,
                DateTime.UtcNow);

            Assert.That(
                store.TryReadCommand(
                    UnityResDBExternalCommandSlot.Index,
                    out _,
                    out var indexError),
                Is.True,
                indexError);
            Assert.That(
                store.TryReadCommand(
                    UnityResDBExternalCommandSlot.Cancel,
                    out var cancel,
                    out var cancelError),
                Is.True,
                cancelError);
            Assert.That(cancel.Kind, Is.EqualTo(UnityResDBExternalCommandKind.Cancel));
            Assert.That(Directory.GetFiles(store.Paths.RequestsRoot).Length, Is.EqualTo(2));
        }

        [Test]
        public void CommandIsCanonicalAndBoundToCurrentConfiguration()
        {
            var configuration = Initialize();
            var command = store.Enqueue(
                UnityResDBExternalCommandKind.FullIndex,
                Application.unityVersion,
                new DateTime(2026, 7, 27, 8, 31, 0, DateTimeKind.Utc));
            var bytes = File.ReadAllBytes(store.Paths.IndexRequestPath);

            CollectionAssert.AreEqual(command.ToCanonicalBytes(), bytes);
            var parsed = UnityResDBExternalCommand.ParseCanonical(bytes);
            Assert.That(parsed.Matches(configuration), Is.True);
            Assert.That(
                parsed.Authority,
                Is.EqualTo(UnityResDBExternalControlProtocol.CommandAuthority));
        }

        [Test]
        public void IndexClaimReadIsCanonicalProjectBoundAndReadOnly()
        {
            var configuration = Initialize();
            var command = store.Enqueue(
                UnityResDBExternalCommandKind.FullIndex,
                Application.unityVersion,
                new DateTime(2026, 7, 27, 8, 31, 0, DateTimeKind.Utc));
            var claimPath = store.Paths.GetClaimPath(UnityResDBExternalCommandSlot.Index);
            Directory.CreateDirectory(Path.GetDirectoryName(claimPath));
            File.Move(store.Paths.IndexRequestPath, claimPath);
            var original = File.ReadAllBytes(claimPath);

            Assert.That(
                store.TryReadClaim(
                    UnityResDBExternalCommandSlot.Index,
                    out var claim,
                    out var error),
                Is.True,
                error);
            Assert.That(claim.CommandId, Is.EqualTo(command.CommandId));
            Assert.That(claim.Matches(configuration), Is.True);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(claimPath));

            var foreign = Encoding.UTF8.GetString(original).Replace(
                configuration.ProjectId,
                "84224f24-e03a-42ed-9705-d236456575ca");
            File.WriteAllText(claimPath, foreign, new UTF8Encoding(false));
            Assert.That(
                store.TryReadClaim(
                    UnityResDBExternalCommandSlot.Index,
                    out var mismatched,
                    out var mismatchError),
                Is.True,
                mismatchError);
            Assert.That(mismatched.Matches(configuration), Is.False);
        }

        [Test]
        public void IndexClaimReadRejectsWrongSlotWithoutChangingBytes()
        {
            Initialize();
            store.Enqueue(
                UnityResDBExternalCommandKind.Pause,
                Application.unityVersion,
                new DateTime(2026, 7, 27, 8, 32, 0, DateTimeKind.Utc));
            var requestPath = store.Paths.GetRequestPath(
                UnityResDBExternalCommandSlot.RunControl);
            var claimPath = store.Paths.GetClaimPath(UnityResDBExternalCommandSlot.Index);
            Directory.CreateDirectory(Path.GetDirectoryName(claimPath));
            File.Move(requestPath, claimPath);
            var original = File.ReadAllBytes(claimPath);

            Assert.That(
                store.TryReadClaim(
                    UnityResDBExternalCommandSlot.Index,
                    out var claim,
                    out var error),
                Is.False);
            Assert.That(claim, Is.Null);
            Assert.That(error, Does.Contain("different fixed slot"));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(claimPath));
        }

        [Test]
        public void ServiceStatusReadIsBoundedReadOnlyAndProjectBound()
        {
            var configuration = Initialize();
            var status = CreateStatus(configuration, firstFullComplete: true);
            UnityResDBAtomicFile.WriteNew(
                store.Paths.ResDbRoot,
                store.Paths.ServiceStatusPath,
                status.ToCanonicalBytes());
            var original = File.ReadAllBytes(store.Paths.ServiceStatusPath);
            var lastWrite = File.GetLastWriteTimeUtc(store.Paths.ServiceStatusPath);

            Assert.That(store.TryReadStatus(out var read, out var error), Is.True, error);
            Assert.That(read.Matches(configuration), Is.True);
            Assert.That(read.ActiveGeneration, Is.EqualTo(status.ActiveGeneration));
            Assert.That(File.GetLastWriteTimeUtc(store.Paths.ServiceStatusPath), Is.EqualTo(lastWrite));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.Paths.ServiceStatusPath));
        }

        [Test]
        public void NonCanonicalStatusFailsClosedWithoutMutation()
        {
            var configuration = Initialize();
            var status = CreateStatus(configuration, firstFullComplete: false);
            UnityResDBAtomicFile.WriteNew(
                store.Paths.ResDbRoot,
                store.Paths.ServiceStatusPath,
                status.ToCanonicalBytes());
            File.AppendAllText(store.Paths.ServiceStatusPath, " ");
            var original = File.ReadAllBytes(store.Paths.ServiceStatusPath);

            Assert.That(store.TryReadStatus(out _, out var error), Is.False);
            Assert.That(error, Does.Contain("invalid"));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(store.Paths.ServiceStatusPath));
        }

        [Test]
        public void RepeatedRequestsRemainBoundedToThreeFiles()
        {
            Initialize();
            store.Enqueue(
                UnityResDBExternalCommandKind.FullIndex,
                Application.unityVersion,
                DateTime.UtcNow);
            store.Enqueue(
                UnityResDBExternalCommandKind.Pause,
                Application.unityVersion,
                DateTime.UtcNow);
            store.Enqueue(
                UnityResDBExternalCommandKind.Cancel,
                Application.unityVersion,
                DateTime.UtcNow);

            for (var index = 0; index < 100; index++)
            {
                Assert.Throws<InvalidOperationException>(() => store.Enqueue(
                    UnityResDBExternalCommandKind.FullIndex,
                    Application.unityVersion,
                    DateTime.UtcNow));
                Assert.Throws<InvalidOperationException>(() => store.Enqueue(
                    UnityResDBExternalCommandKind.Resume,
                    Application.unityVersion,
                    DateTime.UtcNow));
                Assert.Throws<InvalidOperationException>(() => store.Enqueue(
                    UnityResDBExternalCommandKind.Cancel,
                    Application.unityVersion,
                    DateTime.UtcNow));
            }

            Assert.That(Directory.GetFiles(store.Paths.RequestsRoot).Length, Is.EqualTo(3));
        }

        [Test]
        public void EditorSessionPublicationRequiresInitializationWithoutCreatingState()
        {
            var session = new UnityResDBExternalEditorSession(
                new string('a', 64),
                editorProcessId: 100,
                editorProcessStartUnixMilliseconds: 200,
                new string('b', 64),
                UnityResDBExternalControlProtocol.PackageVersion,
                "420f8e7b-358b-4a26-a3cd-5d6cd4ff3d47",
                sequence: 0,
                "562db3fd-d41a-4d86-8faa-ed1423b479d5",
                "open",
                "2026-07-27T10:00:00Z");

            Assert.Throws<InvalidOperationException>(() =>
                store.PublishEditorSession(session, Application.unityVersion));
            Assert.That(Directory.Exists(resDbRoot), Is.False);
        }

        [Test]
        public void EditorSessionIsCanonicalProjectBoundAndAtomicallyReplaceable()
        {
            var configuration = Initialize();
            var open = CreateEditorSession(configuration, "open", sequence: 0);
            store.PublishEditorSession(open, Application.unityVersion);

            CollectionAssert.AreEqual(
                open.ToCanonicalBytes(),
                File.ReadAllBytes(store.Paths.EditorSessionPath));
            Assert.That(
                store.TryReadEditorSession(out var readOpen, out var openError),
                Is.True,
                openError);
            Assert.That(readOpen.Matches(configuration), Is.True);
            Assert.That(readOpen.State, Is.EqualTo("open"));

            var closing = CreateEditorSession(configuration, "closing", sequence: 1);
            store.PublishEditorSession(closing, Application.unityVersion);

            Assert.That(
                store.TryReadEditorSession(out var readClosing, out var closingError),
                Is.True,
                closingError);
            Assert.That(readClosing.SessionId, Is.EqualTo(open.SessionId));
            Assert.That(readClosing.Sequence, Is.EqualTo(1));
            Assert.That(readClosing.State, Is.EqualTo("closing"));
            CollectionAssert.AreEqual(
                closing.ToCanonicalBytes(),
                File.ReadAllBytes(store.Paths.EditorSessionPath));
        }

        private UnityResDBExternalProjectConfiguration Initialize()
        {
            return store.InitializeDefault(
                Application.unityVersion,
                new DateTime(2026, 7, 27, 8, 30, 0, DateTimeKind.Utc));
        }

        private static UnityResDBExternalServiceStatus CreateStatus(
            UnityResDBExternalProjectConfiguration configuration,
            bool firstFullComplete)
        {
            return new UnityResDBExternalServiceStatus(
                configuration.ProjectId,
                configuration.InstanceId,
                configuration.ConfigurationHash,
                configuration.PackageVersion,
                firstFullComplete ? "idle" : "stopped",
                "none",
                firstFullComplete ? Guid.NewGuid().ToString("D") : string.Empty,
                firstFullComplete,
                paused: false,
                dirty: false,
                processedRecords: firstFullComplete ? 10 : 0,
                totalRecords: firstFullComplete ? 10 : 0,
                assetCount: firstFullComplete ? 10 : 0,
                edgeCount: firstFullComplete ? 5 : 0,
                elapsedMilliseconds: 1200,
                cpuMilliseconds: 300,
                workingSetBytes: 48 * 1024 * 1024,
                databaseBytes: firstFullComplete ? 64 * 1024 : 0,
                lastError: string.Empty,
                updatedUtc: "2026-07-27T08:32:00Z");
        }

        private static UnityResDBExternalEditorSession CreateEditorSession(
            UnityResDBExternalProjectConfiguration configuration,
            string state,
            long sequence)
        {
            return new UnityResDBExternalEditorSession(
                configuration.ConfigurationHash,
                editorProcessId: 1234,
                editorProcessStartUnixMilliseconds: 1785146400000,
                configuration.InstanceId,
                configuration.PackageVersion,
                configuration.ProjectId,
                sequence,
                "834784c0-c717-413a-8481-f0a0b7786b89",
                state,
                sequence == 0
                    ? "2026-07-27T10:00:00Z"
                    : "2026-07-27T10:05:00Z");
        }
    }
}
