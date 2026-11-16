using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class ProductionExecutionProfileControlTests
    {
        private const string ProjectId = "420f8e7b-358b-4a26-a3cd-5d6cd4ff3d47";
        private const string BootstrapHash =
            "7aa849f1f125fed55f10cd03f96c08c4c3908bc66933eb16f565db9774319043";
        private const string DevelopmentHash =
            "f3ba4c90ae76950ec804ae4f40a74d0c661a69f62f6ef51689b3090eebc0a9b9";
        private const string FormalBaseHash =
            "ed85f7627aac8fd938415ed455066a1e4a321f15593b88c4a4fe7d5031fbd307";

        private string projectRoot;
        private string resDbRoot;
        private UnityResDBExternalControlStore controlStore;
        private UnityResDBProductionExecutionProfileStore profileStore;

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            resDbRoot = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "production-execution-profile-control-tests",
                Guid.NewGuid().ToString("N"));
            controlStore = new UnityResDBExternalControlStore(projectRoot, resDbRoot);
            profileStore = new UnityResDBProductionExecutionProfileStore(projectRoot, resDbRoot);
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
        public void FormalBaseIsExplicitlySelectableAndKeepsExistingProfiles()
        {
            var profiles = UnityResDBProductionExecutionProfileRegistry.Profiles;
            Assert.That(profiles.Count, Is.EqualTo(4));
            Assert.That(profiles[0].Target.Matches(BootstrapProfile.CreateIdentity(0)), Is.True);
            Assert.That(profiles[1].Target.Matches(DevelopmentProfile.CreateIdentity(0)), Is.True);
            Assert.That(profiles[2].Target.ProfileId, Is.EqualTo("development_validation"));
            Assert.That(profiles[2].Target.ProfileVersion, Is.EqualTo(2));
            Assert.That(profiles[3].Target.Matches(FormalBaseProfile.CreateIdentity(0)), Is.True);
            Assert.That(FormalBaseProfile.Target.ConfigurationSha256, Is.EqualTo(FormalBaseHash));
            Assert.Throws<InvalidDataException>(() =>
                UnityResDBProductionExecutionProfileRegistry.Resolve(
                    new UnityResDBProductionExecutionProfileTarget("formal_base", 1, new string('0', 64))));
            Assert.Throws<InvalidDataException>(() =>
                UnityResDBProductionExecutionProfileRegistry.Resolve("formal_base", 2));
        }

        [Test]
        public void FormalBaseEnqueuePinsCurrentDevelopmentProfileWithoutActivatingIt()
        {
            var configuration = WriteConfiguration();
            var current = UnityResDBProductionExecutionProfileRegistry.Resolve(
                "development_validation", 2).CreateIdentity(1);
            var original = WriteActive(current);

            var request = controlStore.EnqueueProductionExecutionProfileActivation(
                FormalBaseProfile.Target, Application.unityVersion, DateTime.UtcNow);

            Assert.That(request.Matches(configuration), Is.True);
            Assert.That(request.ExpectedActive.Matches(current), Is.True);
            Assert.That(request.Target.Matches(FormalBaseProfile.CreateIdentity(2)), Is.True);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(profileStore.ActivePath));
        }

        [Test]
        public void FormalBaseActiveAndActivationAckAreReadableByEditor()
        {
            var configuration = WriteConfiguration();
            var active = FormalBaseProfile.CreateIdentity(2);
            WriteActive(active);

            Assert.That(profileStore.ObserveActive().Matches(active), Is.True);
            AssertAckRoundTrip(CreateAck(configuration, active, FormalBaseProfile.Target,
                "activated"), configuration);
        }

        [Test]
        public void MissingActiveReturnsBootstrapWithoutCreatingDirectories()
        {
            var active = profileStore.ObserveActive();

            Assert.That(active.ProfileId, Is.EqualTo(
                UnityResDBProductionExecutionProfileRegistry.BootstrapProfileId));
            Assert.That(active.ProfileVersion, Is.EqualTo(
                UnityResDBProductionExecutionProfileRegistry.BootstrapProfileVersion));
            Assert.That(active.ConfigurationSha256, Is.EqualTo(BootstrapHash));
            Assert.That(active.ActivationEpoch, Is.Zero);
            Assert.That(Directory.Exists(resDbRoot), Is.False);
        }

        [Test]
        public void ActiveBindingRoundTripsAsServiceCanonicalBytes()
        {
            var active = DevelopmentProfile.CreateIdentity(3);
            var binding = new UnityResDBProductionExecutionProfileActiveBinding(active);
            var expected = Utf8(
                "{\"schema\":\"resdb-production-execution-profile-active-v1\"," +
                "\"profile_id\":\"development_validation\"," +
                "\"profile_version\":1," +
                "\"configuration_sha256\":\"" + DevelopmentHash + "\"," +
                "\"activation_epoch\":3}\n");

            CollectionAssert.AreEqual(expected, binding.ToCanonicalBytes());
            var parsed = UnityResDBProductionExecutionProfileActiveBinding.ParseCanonical(expected);
            Assert.That(parsed.Active.Matches(active), Is.True);
        }

        [Test]
        public void RegistryHashAndCorruptedActiveStateFailClosed()
        {
            Assert.Throws<InvalidDataException>(() =>
                UnityResDBProductionExecutionProfileRegistry.Resolve(
                    new UnityResDBProductionExecutionProfileTarget(
                        UnityResDBProductionExecutionProfileRegistry.DevelopmentValidationProfileId,
                        UnityResDBProductionExecutionProfileRegistry.DevelopmentValidationProfileVersion,
                        new string('0', 64))));

            var valid = new UnityResDBProductionExecutionProfileActiveBinding(
                DevelopmentProfile.CreateIdentity(2)).ToCanonicalBytes();
            var corrupted = Utf8(
                Encoding.UTF8.GetString(valid).Replace(DevelopmentHash, new string('0', 64)));
            UnityResDBAtomicFile.WriteNew(resDbRoot, profileStore.ActivePath, corrupted);
            var original = File.ReadAllBytes(profileStore.ActivePath);

            Assert.Throws<InvalidDataException>(() => profileStore.ObserveActive());
            CollectionAssert.AreEqual(original, File.ReadAllBytes(profileStore.ActivePath));
        }

        [Test]
        public void ActivationRequestMatchesProjectServiceGoldenFieldOrder()
        {
            var configuration = WriteConfiguration();
            var request = new UnityResDBProductionExecutionProfileActivationRequest(
                "73b2d1be-babc-42a9-bf3f-c83cb05730ef",
                "2026-08-10T09:00:00Z",
                BootstrapProfile.CreateIdentity(0),
                DevelopmentProfile.Target,
                configuration.ProjectId,
                configuration.InstanceId,
                configuration.ConfigurationHash,
                configuration.PackageVersion,
                UnityResDBExternalControlProtocol.CommandAuthority);
            var expected = Utf8(
                "{\"schema\":\"resdb-production-execution-profile-activation-request-v1\"," +
                "\"authority\":\"unity_window\"," +
                "\"command_id\":\"73b2d1be-babc-42a9-bf3f-c83cb05730ef\"," +
                "\"config_hash\":\"" + configuration.ConfigurationHash + "\"," +
                "\"created_utc\":\"2026-08-10T09:00:00Z\"," +
                "\"expected_active\":{" +
                "\"profile_id\":\"acceptance_pending\"," +
                "\"profile_version\":1," +
                "\"configuration_sha256\":\"" + BootstrapHash + "\"," +
                "\"activation_epoch\":0}," +
                "\"instance_id\":\"" + configuration.InstanceId + "\"," +
                "\"package_version\":\"" + configuration.PackageVersion + "\"," +
                "\"project_id\":\"" + configuration.ProjectId + "\"," +
                "\"target\":{" +
                "\"profile_id\":\"development_validation\"," +
                "\"profile_version\":1," +
                "\"configuration_sha256\":\"" + DevelopmentHash + "\"}}\n");

            CollectionAssert.AreEqual(expected, request.ToCanonicalBytes());
            var parsed = UnityResDBProductionExecutionProfileActivationRequest.ParseCanonical(
                expected);
            Assert.That(parsed.Matches(configuration), Is.True);
            Assert.That(parsed.ExpectedActive.Matches(BootstrapProfile.CreateIdentity(0)), Is.True);
            Assert.That(parsed.Target.Matches(DevelopmentProfile.CreateIdentity(1)), Is.True);
        }

        [Test]
        public void EnqueueBindsCurrentActiveAndDoesNotWriteIt()
        {
            var configuration = WriteConfiguration();
            var current = DevelopmentProfile.CreateIdentity(7);
            var activeBytes = WriteActive(current);

            var request = controlStore.EnqueueProductionExecutionProfileActivation(
                BootstrapProfile.Target,
                Application.unityVersion,
                new DateTime(2026, 8, 10, 9, 0, 0, DateTimeKind.Utc));

            Assert.That(request.Matches(configuration), Is.True);
            Assert.That(request.ExpectedActive.Matches(current), Is.True);
            Assert.That(request.Target.Matches(BootstrapProfile.CreateIdentity(0)), Is.True);
            CollectionAssert.AreEqual(activeBytes, File.ReadAllBytes(profileStore.ActivePath));
            CollectionAssert.AreEqual(
                request.ToCanonicalBytes(),
                File.ReadAllBytes(controlStore.Paths.ProfileActivationRequestPath));
        }

        [Test]
        public void EnqueueAgainstBootstrapDoesNotCreateActiveBinding()
        {
            WriteConfiguration();

            var request = controlStore.EnqueueProductionExecutionProfileActivation(
                DevelopmentProfile.Target,
                Application.unityVersion,
                new DateTime(2026, 8, 10, 9, 0, 0, DateTimeKind.Utc));

            Assert.That(request.ExpectedActive.ActivationEpoch, Is.Zero);
            Assert.That(File.Exists(profileStore.ActivePath), Is.False);
            Assert.That(File.Exists(controlStore.Paths.ProfileActivationRequestPath), Is.True);
        }

        [Test]
        public void RequestAndClaimSlotsBoundRepeatedEnqueue()
        {
            WriteConfiguration();
            controlStore.EnqueueProductionExecutionProfileActivation(
                DevelopmentProfile.Target,
                Application.unityVersion,
                DateTime.UtcNow);
            var originalRequest = File.ReadAllBytes(
                controlStore.Paths.ProfileActivationRequestPath);

            Assert.Throws<InvalidOperationException>(() =>
                controlStore.EnqueueProductionExecutionProfileActivation(
                    DevelopmentProfile.Target,
                    Application.unityVersion,
                    DateTime.UtcNow));
            CollectionAssert.AreEqual(
                originalRequest,
                File.ReadAllBytes(controlStore.Paths.ProfileActivationRequestPath));

            Directory.CreateDirectory(controlStore.Paths.ClaimsRoot);
            File.Move(
                controlStore.Paths.ProfileActivationRequestPath,
                controlStore.Paths.ProfileActivationClaimPath);
            var originalClaim = File.ReadAllBytes(controlStore.Paths.ProfileActivationClaimPath);

            Assert.Throws<InvalidOperationException>(() =>
                controlStore.EnqueueProductionExecutionProfileActivation(
                    DevelopmentProfile.Target,
                    Application.unityVersion,
                    DateTime.UtcNow));
            Assert.That(File.Exists(controlStore.Paths.ProfileActivationRequestPath), Is.False);
            CollectionAssert.AreEqual(
                originalClaim,
                File.ReadAllBytes(controlStore.Paths.ProfileActivationClaimPath));
        }

        [Test]
        public void ActivationAcknowledgementsParseAllTerminalDispositions()
        {
            var configuration = WriteConfiguration();
            var activated = CreateAck(
                configuration,
                DevelopmentProfile.CreateIdentity(1),
                DevelopmentProfile.Target,
                "activated");
            var unchanged = CreateAck(
                configuration,
                BootstrapProfile.CreateIdentity(0),
                BootstrapProfile.Target,
                "unchanged");
            var rejected = CreateAck(
                configuration,
                BootstrapProfile.CreateIdentity(0),
                DevelopmentProfile.Target,
                "rejected",
                "production_profile_activation_state_changed",
                "The active production profile changed.");

            AssertAckRoundTrip(activated, configuration);
            AssertAckRoundTrip(unchanged, configuration);
            AssertAckRoundTrip(rejected, configuration);
        }

        private UnityResDBExternalProjectConfiguration WriteConfiguration()
        {
            var configuration = new UnityResDBExternalProjectConfiguration(
                ProjectId,
                UnityResDBExternalControlProtocol.ComputeInstanceId(projectRoot, ProjectId),
                UnityResDBExternalControlProtocol.PackageVersion,
                Application.unityVersion,
                "2026-08-10T08:00:00Z",
                UnityResDBExternalControlProtocol.DefaultRoots,
                UnityResDBExternalControlProtocol.DefaultExcludes,
                UnityResDBExternalControlProtocol.RequiredProviders,
                UnityResDBExternalControlProtocol.LimitsProfile);
            UnityResDBAtomicFile.WriteNew(
                resDbRoot,
                controlStore.Paths.ConfigurationPath,
                configuration.ToCanonicalBytes());
            return configuration;
        }

        private byte[] WriteActive(UnityResDBProductionExecutionProfileIdentity active)
        {
            var bytes = new UnityResDBProductionExecutionProfileActiveBinding(active)
                .ToCanonicalBytes();
            UnityResDBAtomicFile.WriteNew(resDbRoot, profileStore.ActivePath, bytes);
            return bytes;
        }

        private static UnityResDBProductionExecutionProfileActivationAck CreateAck(
            UnityResDBExternalProjectConfiguration configuration,
            UnityResDBProductionExecutionProfileIdentity active,
            UnityResDBProductionExecutionProfileTarget target,
            string disposition,
            string errorCode = "",
            string errorMessage = "")
        {
            return new UnityResDBProductionExecutionProfileActivationAck(
                active,
                "3757cd10-f97e-4b5f-8d4d-d95569630019",
                "2026-08-10T09:00:01Z",
                configuration.ConfigurationHash,
                disposition,
                errorCode,
                errorMessage,
                configuration.InstanceId,
                configuration.PackageVersion,
                configuration.ProjectId,
                target);
        }

        private static void AssertAckRoundTrip(
            UnityResDBProductionExecutionProfileActivationAck expected,
            UnityResDBExternalProjectConfiguration configuration)
        {
            var parsed = UnityResDBProductionExecutionProfileActivationAck.ParseCanonical(
                expected.ToCanonicalBytes());
            CollectionAssert.AreEqual(expected.ToCanonicalBytes(), parsed.ToCanonicalBytes());
            Assert.That(parsed.Disposition, Is.EqualTo(expected.Disposition));
            Assert.That(parsed.Matches(configuration), Is.True);
        }

        private static UnityResDBProductionExecutionProfileDescriptor BootstrapProfile =>
            UnityResDBProductionExecutionProfileRegistry.Bootstrap;

        private static UnityResDBProductionExecutionProfileDescriptor DevelopmentProfile =>
            UnityResDBProductionExecutionProfileRegistry.Resolve(
                UnityResDBProductionExecutionProfileRegistry.DevelopmentValidationProfileId,
                UnityResDBProductionExecutionProfileRegistry.DevelopmentValidationProfileVersion);

        private static UnityResDBProductionExecutionProfileDescriptor FormalBaseProfile =>
            UnityResDBProductionExecutionProfileRegistry.Resolve(
                UnityResDBProductionExecutionProfileRegistry.FormalBaseProfileId, 1);

        private static byte[] Utf8(string value)
        {
            return new UTF8Encoding(false, true).GetBytes(value);
        }
    }
}
