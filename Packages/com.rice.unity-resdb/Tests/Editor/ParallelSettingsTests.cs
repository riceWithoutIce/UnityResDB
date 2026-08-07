using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class ParallelSettingsTests
    {
        private string projectRoot;
        private string projectId;
        private string resDbRoot;
        private UnityResDBParallelSettingsStore store;

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            projectId = UnityResDBSettings.Load(projectRoot).ProjectId;
            resDbRoot = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "parallel-settings-tests",
                Guid.NewGuid().ToString("N"));
            store = new UnityResDBParallelSettingsStore(projectRoot, resDbRoot);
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
        public void MissingSettingsReturnReviewedDefaultWithoutCreatingDirectories()
        {
            Assert.That(store.TryLoad(projectId, out var settings, out var error), Is.True, error);
            Assert.That(settings.Source, Is.EqualTo(UnityResDBParallelSettingsContract.ReviewedDefaultSource));
            Assert.That(settings.Mode, Is.EqualTo(UnityResDBLargeFileProcessingMode.Automatic));
            Assert.That(
                settings.TargetRangeBytes,
                Is.EqualTo(UnityResDBParallelSettingsContract.PreviewTargetRangeMiB *
                    UnityResDBParallelSettingsContract.BytesPerMiB));
            Assert.That(settings.ProfileEpoch, Is.Zero);
            Assert.That(settings.LastApply.Decision, Is.EqualTo("unchanged"));
            Assert.That(Directory.Exists(resDbRoot), Is.False);
        }

        [Test]
        public void DefaultSnapshotRoundTripsAsCanonicalBytes()
        {
            var settings = UnityResDBParallelSettingsSnapshot.CreateDefault(projectId);
            var bytes = settings.ToCanonicalBytes();

            CollectionAssert.AreEqual(
                bytes,
                UnityResDBParallelSettingsSnapshot.ParseCanonical(bytes).ToCanonicalBytes());
        }

        [Test]
        public void SettingsHashMatchesWorkerHandoffGoldenVector()
        {
            var hash = UnityResDBParallelSettingsContract.ComputeConfigurationHash(
                "420f8e7b-358b-4a26-a3cd-5d6cd4ff3d47",
                UnityResDBLargeFileProcessingMode.Automatic,
                256L * UnityResDBParallelSettingsContract.BytesPerMiB,
                128L * UnityResDBParallelSettingsContract.BytesPerMiB,
                300000L);

            Assert.That(
                hash,
                Is.EqualTo("6f5182b860360271a987bfe30be702353fdf407bc785361aec927bf2dff7b5c0"));
        }

        [Test]
        public void ValidOverridePromotesAndChangesOnlyTheEffectiveSettings()
        {
            var defaults = UnityResDBParallelSettingsSnapshot.CreateDefault(projectId);
            var draft = UnityResDBParallelSettingsDraft.CreateDefault();
            draft.TargetRangeMiB = 160;

            var result = store.Apply(projectId, draft, new DateTime(2026, 8, 6, 10, 0, 0, DateTimeKind.Utc));

            Assert.That(result.Receipt.Decision, Is.EqualTo("promoted"));
            Assert.That(result.Receipt.Accepted, Is.True);
            Assert.That(result.Receipt.Changed, Is.True);
            Assert.That(result.Active.Source, Is.EqualTo(UnityResDBParallelSettingsContract.ProjectOverrideSource));
            Assert.That(result.Active.Mode, Is.EqualTo(defaults.Mode));
            Assert.That(result.Active.ActivationThresholdBytes, Is.EqualTo(defaults.ActivationThresholdBytes));
            Assert.That(result.Active.TargetRangeBytes, Is.EqualTo(160L * UnityResDBParallelSettingsContract.BytesPerMiB));
            Assert.That(result.Active.DeadlineMilliseconds, Is.EqualTo(defaults.DeadlineMilliseconds));
            Assert.That(result.Active.ConfigurationHash, Is.Not.EqualTo(defaults.ConfigurationHash));
            Assert.That(result.Active.ProfileEpoch, Is.EqualTo(1));
            Assert.That(result.Active.LastApply.ActiveEpochAfter, Is.EqualTo(result.Active.ProfileEpoch));
            Assert.That(File.Exists(store.SettingsPath), Is.True);
            CollectionAssert.AreEqual(
                File.ReadAllBytes(store.SettingsPath),
                UnityResDBParallelSettingsSnapshot.ParseCanonical(
                    File.ReadAllBytes(store.SettingsPath)).ToCanonicalBytes());
        }

        [Test]
        public void SemanticNoOpDoesNotAdvanceEpoch()
        {
            var draft = UnityResDBParallelSettingsDraft.CreateDefault();
            var first = store.Apply(projectId, draft, Utc(10));
            var second = store.Apply(projectId, draft.Clone(), Utc(11));

            Assert.That(first.Receipt.Decision, Is.EqualTo("unchanged"));
            Assert.That(second.Receipt.Decision, Is.EqualTo("unchanged"));
            Assert.That(second.Receipt.Changed, Is.False);
            Assert.That(second.Active.ProfileEpoch, Is.Zero);
            Assert.That(second.Active.ConfigurationHash, Is.EqualTo(first.Active.ConfigurationHash));
        }

        [Test]
        public void InvalidOverridePreservesActiveValuesAndRecordsRejection()
        {
            var valid = UnityResDBParallelSettingsDraft.CreateDefault();
            valid.TargetRangeMiB = 160;
            var before = store.Apply(projectId, valid, Utc(10)).Active;

            var invalid = valid.Clone();
            invalid.TargetRangeMiB = 1;
            var result = store.Apply(projectId, invalid, Utc(11));

            Assert.That(result.Receipt.Decision, Is.EqualTo("rejected"));
            Assert.That(result.Receipt.Accepted, Is.False);
            Assert.That(result.Receipt.ErrorCode, Is.EqualTo("parallel_profile_invalid"));
            Assert.That(result.Active.ConfigurationHash, Is.EqualTo(before.ConfigurationHash));
            Assert.That(result.Active.TargetRangeBytes, Is.EqualTo(before.TargetRangeBytes));
            Assert.That(result.Active.ProfileEpoch, Is.EqualTo(before.ProfileEpoch));
            Assert.That(result.Active.LastApply.ErrorMessage, Is.Not.Empty);
        }

        [Test]
        public void SettingsBoundToAnotherProjectFailClosed()
        {
            var draft = UnityResDBParallelSettingsDraft.CreateDefault();
            store.Apply(projectId, draft, Utc(10));

            Assert.That(
                store.TryLoad(
                    "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
                    out _,
                    out var error),
                Is.False);
            Assert.That(error, Does.Contain("different project identity"));
        }

        [Test]
        public void ExternalConfigurationIdentityWinsWhenTrackedIdentityDiffers()
        {
            const string externalProjectId = "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb";
            var binding = UnityResDBParallelSettingsIdentityBinding.Create(
                externalProjectId,
                projectId);

            Assert.That(binding.CanonicalProjectId, Is.EqualTo(externalProjectId));
            Assert.That(binding.KnownGeneratedProjectId, Is.EqualTo(projectId));
            Assert.That(binding.HasKnownGeneratedMismatch, Is.True);
        }

        [Test]
        public void KnownGeneratedIdentityCanBeExplicitlyRepaired()
        {
            const string externalProjectId = "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb";
            var draft = UnityResDBParallelSettingsDraft.CreateDefault();
            draft.TargetRangeMiB = 160;
            var generated = store.Apply(projectId, draft, Utc(10)).Active;

            Assert.That(
                store.TryLoad(externalProjectId, out _, out var mismatchError),
                Is.False);
            Assert.That(mismatchError, Does.Contain("different project identity"));
            Assert.That(
                store.CanRepairKnownGeneratedIdentity(externalProjectId, projectId),
                Is.True);

            var repaired = store.RepairKnownGeneratedIdentity(
                externalProjectId,
                projectId,
                Utc(11));

            Assert.That(repaired.ProjectId, Is.EqualTo(externalProjectId));
            Assert.That(repaired.TargetRangeBytes, Is.EqualTo(
                160L * UnityResDBParallelSettingsContract.BytesPerMiB));
            Assert.That(repaired.Source, Is.EqualTo(
                UnityResDBParallelSettingsContract.ProjectOverrideSource));
            Assert.That(repaired.LastApply.Decision, Is.EqualTo("promoted"));
            Assert.That(repaired.ProfileEpoch, Is.EqualTo(generated.ProfileEpoch + 1));
            Assert.That(repaired.LastApply.ActiveEpochBefore, Is.EqualTo(
                generated.ProfileEpoch));
            Assert.That(store.TryLoad(externalProjectId, out var loaded, out var error),
                Is.True,
                error);
            Assert.That(loaded.ConfigurationHash, Is.EqualTo(repaired.ConfigurationHash));
        }

        [Test]
        public void ReviewedDefaultRepairStillRecordsIdentityChange()
        {
            const string externalProjectId = "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb";
            var generated = store.Apply(
                projectId,
                UnityResDBParallelSettingsDraft.CreateDefault(),
                Utc(10)).Active;

            var repaired = store.RepairKnownGeneratedIdentity(
                externalProjectId,
                projectId,
                Utc(11));

            Assert.That(repaired.Source, Is.EqualTo(
                UnityResDBParallelSettingsContract.ReviewedDefaultSource));
            Assert.That(repaired.LastApply.Decision, Is.EqualTo("promoted"));
            Assert.That(repaired.LastApply.Changed, Is.True);
            Assert.That(repaired.ProfileEpoch, Is.EqualTo(generated.ProfileEpoch + 1));
            Assert.That(repaired.ConfigurationHash, Is.Not.EqualTo(
                generated.ConfigurationHash));
        }

        [Test]
        public void ArbitraryForeignIdentityCannotBeRepaired()
        {
            const string externalProjectId = "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb";
            const string unrelatedProjectId = "cccccccc-cccc-4ccc-8ccc-cccccccccccc";
            store.Apply(projectId, UnityResDBParallelSettingsDraft.CreateDefault(), Utc(10));
            var before = File.ReadAllBytes(store.SettingsPath);

            Assert.That(
                store.CanRepairKnownGeneratedIdentity(
                    externalProjectId,
                    unrelatedProjectId),
                Is.False);
            Assert.Throws<InvalidDataException>(() =>
                store.RepairKnownGeneratedIdentity(
                    externalProjectId,
                    unrelatedProjectId,
                    Utc(11)));
            CollectionAssert.AreEqual(before, File.ReadAllBytes(store.SettingsPath));
        }

        [Test]
        public void DeadlineAtEngineCeilingIsRejectedBeforeWrite()
        {
            var draft = UnityResDBParallelSettingsDraft.CreateDefault();
            draft.DeadlineMilliseconds = UnityResDBParallelSettingsContract.EngineMaximumDeadlineMilliseconds;

            var result = store.Apply(projectId, draft, Utc(10));

            Assert.That(result.Receipt.Decision, Is.EqualTo("rejected"));
            Assert.That(result.Receipt.ErrorCode, Is.EqualTo("parallel_profile_invalid"));
            Assert.That(result.Active.ProfileEpoch, Is.Zero);
            Assert.That(result.Active.TargetRangeBytes, Is.EqualTo(128L * UnityResDBParallelSettingsContract.BytesPerMiB));
        }

        [Test]
        public void AcceptedReceiptMustBindToEffectiveConfigurationHash()
        {
            var settings = UnityResDBParallelSettingsSnapshot.CreateDefault(projectId);
            var root = UnityResDBProtocol.ParseCanonicalObject(
                settings.ToCanonicalBytes(),
                "parallel-settings-test");
            var receipt = UnityResDBJson.RequireObject(
                UnityResDBJson.RequireMember(root, "last_apply", "parallel-settings-test"),
                "parallel-settings-test.last_apply");
            receipt["candidate_configuration_hash"] = new string('b', 64);

            Assert.Throws<InvalidDataException>(() =>
                UnityResDBParallelSettingsSnapshot.ParseCanonical(
                    UnityResDBJson.Serialize(root, appendLf: true)));
        }

        private static DateTime Utc(int second)
        {
            return new DateTime(2026, 8, 6, 10, 0, second, DateTimeKind.Utc);
        }
    }
}
