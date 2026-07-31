using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class ChangeQueueStoreTests
    {
        private const string Generation = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
        private const string ManifestSha256 =
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string BatchId = "bbbbbbbb-bbbb-4bbb-9bbb-bbbbbbbbbbbb";

        private UnityResDBProducerActive active;
        private string resDbRoot;
        private UnityResDBSettings settings;
        private UnityResDBChangeQueueStore store;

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
                "change-queue",
                Guid.NewGuid().ToString("N"));
            store = new UnityResDBChangeQueueStore(settings, resDbRoot);
            active = UnityResDBProducerActive.ForSnapshot(
                Generation,
                settings.SettingsHash,
                ManifestSha256);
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
        public void CommitUsesCanonicalContentAddressedImmutableFile()
        {
            var batch = CreateBatch(BatchId, "Assets/B.asset", "Assets/A.asset");

            var committed = store.Commit(batch);
            var loaded = store.LoadPending();

            Assert.That(loaded.Count, Is.EqualTo(1));
            Assert.That(loaded[0].Batch.BatchId, Is.EqualTo(BatchId));
            Assert.That(loaded[0].Sha256, Is.EqualTo(committed.Sha256));
            CollectionAssert.AreEqual(
                new[] { "Assets/A.asset", "Assets/B.asset" },
                loaded[0].Batch.Imported);
            CollectionAssert.AreEqual(
                batch.ToCanonicalBytes(),
                File.ReadAllBytes(committed.Path));
            var canonicalBytes = File.ReadAllBytes(committed.Path);
            Assert.That(canonicalBytes[canonicalBytes.Length - 1], Is.EqualTo((byte)'\n'));
            Assert.That(
                canonicalBytes.Length < 3 ||
                canonicalBytes[0] != 0xef || canonicalBytes[1] != 0xbb || canonicalBytes[2] != 0xbf,
                Is.True,
                "Canonical queue bytes must not contain a UTF-8 BOM.");
            Assert.Throws<InvalidDataException>(() => UnityResDBChangeBatch.ParseCanonical(
                canonicalBytes.Take(canonicalBytes.Length - 1).ToArray()));
            Assert.Throws<IOException>(() => store.Commit(batch));
        }

        [Test]
        public void TamperedCanonicalBatchFailsFilenameHashValidation()
        {
            var committed = store.Commit(CreateBatch(BatchId, "Assets/A.asset"));
            File.AppendAllText(
                committed.Path,
                " ",
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            Assert.Throws<InvalidDataException>(() => store.LoadPending());
        }

        [Test]
        public void DuplicateBatchIdAcrossDifferentContentFailsClosed()
        {
            store.Commit(CreateBatch(BatchId, "Assets/A.asset"));
            store.Commit(CreateBatch(BatchId, "Assets/B.asset"));

            var exception = Assert.Throws<InvalidDataException>(() => store.LoadPending());
            StringAssert.Contains("duplicate batch_id", exception.Message);
        }

        [Test]
        public void UnknownOrTemporaryPendingEntryFailsClosed()
        {
            Directory.CreateDirectory(store.PendingRoot);
            File.WriteAllText(
                Path.Combine(store.PendingRoot, "notes.txt"),
                "unexpected",
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            Assert.Throws<InvalidDataException>(() => store.LoadPending());
        }

        [Test]
        public void WrongProjectOwnerCannotBeCommitted()
        {
            var wrongOwner = new UnityResDBChangeBatch(
                UnityResDBBuildEpoch.PackageVersion,
                BatchId,
                "12345678-1234-4abc-8def-1234567890ab",
                settings.InstanceId,
                settings.SettingsHash,
                active,
                new[] { "Assets/A.asset" },
                Array.Empty<string>(),
                Array.Empty<UnityResDBChangeMove>(),
                Array.Empty<string>());

            Assert.Throws<InvalidDataException>(() => store.Commit(wrongOwner));
            Assert.That(Directory.Exists(store.PendingRoot), Is.False);
        }

        [Test]
        public void ParserRejectsNonCanonicalPathAndUnknownReason()
        {
            Assert.Throws<InvalidDataException>(() => new UnityResDBChangeBatch(
                UnityResDBBuildEpoch.PackageVersion,
                BatchId,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                active,
                new[] { "Assets\\A.asset" },
                Array.Empty<string>(),
                Array.Empty<UnityResDBChangeMove>(),
                Array.Empty<string>()));
            Assert.Throws<InvalidDataException>(() => new UnityResDBChangeBatch(
                UnityResDBBuildEpoch.PackageVersion,
                BatchId,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                active,
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<UnityResDBChangeMove>(),
                new[] { "not_supported" }));
            Assert.Throws<InvalidDataException>(() => CreateBatch(
                BatchId,
                "Assets/Cafe\u0301.mat"));
            Assert.Throws<InvalidDataException>(() => CreateBatch(
                BatchId,
                "assets/A.mat"));
        }

        private UnityResDBChangeBatch CreateBatch(string batchId, params string[] imported)
        {
            return new UnityResDBChangeBatch(
                UnityResDBBuildEpoch.PackageVersion,
                batchId,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                active,
                imported,
                Array.Empty<string>(),
                Array.Empty<UnityResDBChangeMove>(),
                Array.Empty<string>());
        }
    }
}
