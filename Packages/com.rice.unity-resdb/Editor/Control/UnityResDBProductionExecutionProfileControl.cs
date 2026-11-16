#nullable disable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal static class UnityResDBProductionExecutionProfileContract
    {
        public const string ActiveSchema =
            "resdb-production-execution-profile-active-v1";
        public const string ActivationRequestSchema =
            "resdb-production-execution-profile-activation-request-v1";
        public const string ActivationAckSchema =
            "resdb-production-execution-profile-activation-ack-v1";
        public const int MaximumProfileVersion = 1000000;

        public static string RequireProfileId(string value, string context)
        {
            value = UnityResDBProtocol.Normalize(value, context);
            if (value.Length < 1 || value.Length > 64 ||
                !IsAlphaNumeric(value[0]) ||
                !IsAlphaNumeric(value[value.Length - 1]) ||
                value.Any(character => !IsAlphaNumeric(character) &&
                    character != '_' && character != '-'))
            {
                throw new InvalidDataException(context + " is not a canonical profile ID.");
            }

            return value;
        }

        public static int RequireProfileVersion(long value, string context)
        {
            if (value < 1 || value > MaximumProfileVersion)
            {
                throw new InvalidDataException(
                    context + " is outside the supported profile version range.");
            }

            return checked((int)value);
        }

        public static string RequireBoundedText(
            string value,
            string context,
            int maximumLength,
            bool allowEmpty)
        {
            value = UnityResDBProtocol.Normalize(value, context);
            if ((!allowEmpty && value.Length == 0) ||
                value.Length > maximumLength ||
                value.Any(character => character < 0x20))
            {
                throw new InvalidDataException(context + " is not bounded canonical text.");
            }

            return value;
        }

        public static void RequireCanonical(
            byte[] bytes,
            byte[] canonical,
            string context)
        {
            if (bytes == null || canonical == null || !bytes.SequenceEqual(canonical))
            {
                throw new InvalidDataException(
                    context + " must be canonical UTF-8 JSON followed by one LF.");
            }
        }

        private static bool IsAlphaNumeric(char value)
        {
            return (value >= 'a' && value <= 'z') ||
                (value >= '0' && value <= '9');
        }
    }

    internal sealed class UnityResDBProductionExecutionProfileTarget
    {
        public UnityResDBProductionExecutionProfileTarget(
            string profileId,
            int profileVersion,
            string configurationSha256)
        {
            ProfileId = UnityResDBProductionExecutionProfileContract.RequireProfileId(
                profileId,
                nameof(profileId));
            ProfileVersion = UnityResDBProductionExecutionProfileContract.RequireProfileVersion(
                profileVersion,
                nameof(profileVersion));
            ConfigurationSha256 = UnityResDBProtocol.RequireSha256(
                configurationSha256,
                nameof(configurationSha256));
        }

        public string ProfileId { get; }

        public int ProfileVersion { get; }

        public string ConfigurationSha256 { get; }

        public bool Matches(UnityResDBProductionExecutionProfileIdentity identity)
        {
            return identity != null &&
                string.Equals(ProfileId, identity.ProfileId, StringComparison.Ordinal) &&
                ProfileVersion == identity.ProfileVersion &&
                string.Equals(
                    ConfigurationSha256,
                    identity.ConfigurationSha256,
                    StringComparison.Ordinal);
        }

        public object ToJsonValue()
        {
            return UnityResDBJson.OrderedObject(
                UnityResDBJson.Member("profile_id", ProfileId),
                UnityResDBJson.Member("profile_version", ProfileVersion),
                UnityResDBJson.Member("configuration_sha256", ConfigurationSha256));
        }

        public static UnityResDBProductionExecutionProfileTarget Parse(
            object value,
            string context)
        {
            var root = UnityResDBJson.RequireObject(value, context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "profile_id",
                "profile_version",
                "configuration_sha256");
            return new UnityResDBProductionExecutionProfileTarget(
                UnityResDBJson.RequireString(root, "profile_id", context),
                UnityResDBProductionExecutionProfileContract.RequireProfileVersion(
                    UnityResDBJson.RequireInteger(root, "profile_version", context),
                    context + ".profile_version"),
                UnityResDBProtocol.RequireSha256(root, "configuration_sha256", context));
        }
    }

    internal sealed class UnityResDBProductionExecutionProfileIdentity
    {
        public UnityResDBProductionExecutionProfileIdentity(
            string profileId,
            int profileVersion,
            string configurationSha256,
            long activationEpoch)
        {
            ProfileId = UnityResDBProductionExecutionProfileContract.RequireProfileId(
                profileId,
                nameof(profileId));
            ProfileVersion = UnityResDBProductionExecutionProfileContract.RequireProfileVersion(
                profileVersion,
                nameof(profileVersion));
            ConfigurationSha256 = UnityResDBProtocol.RequireSha256(
                configurationSha256,
                nameof(configurationSha256));
            if (activationEpoch < 0 || activationEpoch > UnityResDBProtocol.MaxSafeInteger)
            {
                throw new InvalidDataException(
                    nameof(activationEpoch) + " is outside the safe-integer range.");
            }

            ActivationEpoch = activationEpoch;
        }

        public string ProfileId { get; }

        public int ProfileVersion { get; }

        public string ConfigurationSha256 { get; }

        public long ActivationEpoch { get; }

        public UnityResDBProductionExecutionProfileTarget Target =>
            new UnityResDBProductionExecutionProfileTarget(
                ProfileId,
                ProfileVersion,
                ConfigurationSha256);

        public bool Matches(UnityResDBProductionExecutionProfileIdentity other)
        {
            return other != null &&
                ActivationEpoch == other.ActivationEpoch &&
                Target.Matches(other);
        }

        public object ToJsonValue()
        {
            return UnityResDBJson.OrderedObject(
                UnityResDBJson.Member("profile_id", ProfileId),
                UnityResDBJson.Member("profile_version", ProfileVersion),
                UnityResDBJson.Member("configuration_sha256", ConfigurationSha256),
                UnityResDBJson.Member("activation_epoch", ActivationEpoch));
        }

        public static UnityResDBProductionExecutionProfileIdentity Parse(
            object value,
            string context)
        {
            var root = UnityResDBJson.RequireObject(value, context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "profile_id",
                "profile_version",
                "configuration_sha256",
                "activation_epoch");
            return new UnityResDBProductionExecutionProfileIdentity(
                UnityResDBJson.RequireString(root, "profile_id", context),
                UnityResDBProductionExecutionProfileContract.RequireProfileVersion(
                    UnityResDBJson.RequireInteger(root, "profile_version", context),
                    context + ".profile_version"),
                UnityResDBProtocol.RequireSha256(root, "configuration_sha256", context),
                UnityResDBProtocol.RequireSafeInteger(root, "activation_epoch", context));
        }
    }

    internal sealed class UnityResDBProductionExecutionProfileDescriptor
    {
        public UnityResDBProductionExecutionProfileDescriptor(
            string displayName,
            string profileId,
            int profileVersion,
            string configurationSha256,
            long maximumInputBytes,
            long maximumSourceBytes,
            long maximumWorkingSetBytes,
            long maximumCandidateDatabaseBytes,
            long fullBuildTargetMilliseconds,
            long maximumElapsedMilliseconds)
        {
            DisplayName = UnityResDBProductionExecutionProfileContract.RequireBoundedText(
                displayName,
                nameof(displayName),
                128,
                allowEmpty: false);
            Target = new UnityResDBProductionExecutionProfileTarget(
                profileId,
                profileVersion,
                configurationSha256);
            MaximumInputBytes = RequirePositiveSafe(maximumInputBytes, nameof(maximumInputBytes));
            MaximumSourceBytes = RequirePositiveSafe(maximumSourceBytes, nameof(maximumSourceBytes));
            MaximumWorkingSetBytes = RequirePositiveSafe(
                maximumWorkingSetBytes,
                nameof(maximumWorkingSetBytes));
            MaximumCandidateDatabaseBytes = RequirePositiveSafe(
                maximumCandidateDatabaseBytes,
                nameof(maximumCandidateDatabaseBytes));
            FullBuildTargetMilliseconds = RequirePositiveSafe(
                fullBuildTargetMilliseconds,
                nameof(fullBuildTargetMilliseconds));
            MaximumElapsedMilliseconds = RequirePositiveSafe(
                maximumElapsedMilliseconds,
                nameof(maximumElapsedMilliseconds));
        }

        public string DisplayName { get; }

        public UnityResDBProductionExecutionProfileTarget Target { get; }

        public long MaximumInputBytes { get; }

        public long MaximumSourceBytes { get; }

        public long MaximumWorkingSetBytes { get; }

        public long MaximumCandidateDatabaseBytes { get; }

        public long FullBuildTargetMilliseconds { get; }

        public long MaximumElapsedMilliseconds { get; }

        public UnityResDBProductionExecutionProfileIdentity CreateIdentity(long activationEpoch)
        {
            return new UnityResDBProductionExecutionProfileIdentity(
                Target.ProfileId,
                Target.ProfileVersion,
                Target.ConfigurationSha256,
                activationEpoch);
        }

        private static long RequirePositiveSafe(long value, string context)
        {
            if (value < 1 || value > UnityResDBProtocol.MaxSafeInteger)
            {
                throw new InvalidDataException(context + " is outside the positive safe range.");
            }

            return value;
        }
    }

    internal static class UnityResDBProductionExecutionProfileRegistry
    {
        public const string BootstrapProfileId = "acceptance_pending";
        public const int BootstrapProfileVersion = 1;
        public const string DevelopmentValidationProfileId = "development_validation";
        public const int DevelopmentValidationProfileVersion = 1;
        public const string FormalBaseProfileId = "formal_base";

        private static readonly ReadOnlyCollection<UnityResDBProductionExecutionProfileDescriptor>
            RegisteredProfiles = Array.AsReadOnly(new[]
            {
                new UnityResDBProductionExecutionProfileDescriptor(
                    "Acceptance baseline",
                    BootstrapProfileId,
                    BootstrapProfileVersion,
                    "7aa849f1f125fed55f10cd03f96c08c4c3908bc66933eb16f565db9774319043",
                    4L * 1024 * 1024 * 1024,
                    4L * 1024 * 1024 * 1024,
                    2L * 1024 * 1024 * 1024,
                    4L * 1024 * 1024 * 1024,
                    5L * 60 * 1000,
                    5L * 60 * 1000),
                new UnityResDBProductionExecutionProfileDescriptor(
                    "Development validation",
                    DevelopmentValidationProfileId,
                    DevelopmentValidationProfileVersion,
                    "f3ba4c90ae76950ec804ae4f40a74d0c661a69f62f6ef51689b3090eebc0a9b9",
                    128L * 1024 * 1024 * 1024,
                    4L * 1024 * 1024 * 1024,
                    2L * 1024 * 1024 * 1024,
                    8L * 1024 * 1024 * 1024,
                    30L * 60 * 1000,
                    2L * 60 * 60 * 1000),
                new UnityResDBProductionExecutionProfileDescriptor(
                    "Development memory policy (launch ceiling)",
                    DevelopmentValidationProfileId, 2,
                    "7d7a44a8ba6229dbd13f5dec9556aaae76d19609e2e9981e06e7b647a5f5f180",
                    128L * 1024 * 1024 * 1024,
                    4L * 1024 * 1024 * 1024,
                    2L * 1024 * 1024 * 1024,
                    8L * 1024 * 1024 * 1024,
                    30L * 60 * 1000,
                    2L * 60 * 60 * 1000),
                new UnityResDBProductionExecutionProfileDescriptor(
                    "Formal Base",
                    FormalBaseProfileId,
                    1,
                    "ed85f7627aac8fd938415ed455066a1e4a321f15593b88c4a4fe7d5031fbd307",
                    4L * 1024 * 1024 * 1024,
                    4L * 1024 * 1024 * 1024,
                    2L * 1024 * 1024 * 1024,
                    4L * 1024 * 1024 * 1024,
                    5L * 60 * 1000,
                    5L * 60 * 1000)
            });

        public static IReadOnlyList<UnityResDBProductionExecutionProfileDescriptor> Profiles =>
            RegisteredProfiles;

        public static UnityResDBProductionExecutionProfileDescriptor Bootstrap =>
            RegisteredProfiles[0];

        public static UnityResDBProductionExecutionProfileDescriptor Resolve(
            string profileId,
            int profileVersion)
        {
            profileId = UnityResDBProductionExecutionProfileContract.RequireProfileId(
                profileId,
                nameof(profileId));
            profileVersion = UnityResDBProductionExecutionProfileContract.RequireProfileVersion(
                profileVersion,
                nameof(profileVersion));
            var result = RegisteredProfiles.FirstOrDefault(profile =>
                string.Equals(
                    profile.Target.ProfileId,
                    profileId,
                    StringComparison.Ordinal) &&
                profile.Target.ProfileVersion == profileVersion);
            if (result == null)
            {
                throw new InvalidDataException(
                    "Production execution profile is not registered by the package.");
            }

            return result;
        }

        public static UnityResDBProductionExecutionProfileDescriptor Resolve(
            UnityResDBProductionExecutionProfileTarget target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            var result = Resolve(target.ProfileId, target.ProfileVersion);
            if (!string.Equals(
                    result.Target.ConfigurationSha256,
                    target.ConfigurationSha256,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Production execution profile hash differs from the package registry.");
            }

            return result;
        }

        public static UnityResDBProductionExecutionProfileDescriptor Resolve(
            UnityResDBProductionExecutionProfileIdentity identity)
        {
            if (identity == null)
            {
                throw new ArgumentNullException(nameof(identity));
            }

            return Resolve(identity.Target);
        }
    }

    internal sealed class UnityResDBProductionExecutionProfileActiveBinding
    {
        public UnityResDBProductionExecutionProfileActiveBinding(
            UnityResDBProductionExecutionProfileIdentity active)
        {
            Active = active ?? throw new ArgumentNullException(nameof(active));
            if (Active.ActivationEpoch < 1)
            {
                throw new InvalidDataException(
                    "Persisted active profile epoch must be at least one.");
            }

            UnityResDBProductionExecutionProfileRegistry.Resolve(Active);
        }

        public UnityResDBProductionExecutionProfileIdentity Active { get; }

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(
                UnityResDBJson.OrderedObject(
                    UnityResDBJson.Member(
                        "schema",
                        UnityResDBProductionExecutionProfileContract.ActiveSchema),
                    UnityResDBJson.Member("profile_id", Active.ProfileId),
                    UnityResDBJson.Member("profile_version", Active.ProfileVersion),
                    UnityResDBJson.Member(
                        "configuration_sha256",
                        Active.ConfigurationSha256),
                    UnityResDBJson.Member("activation_epoch", Active.ActivationEpoch)),
                appendLf: true);
        }

        public static UnityResDBProductionExecutionProfileActiveBinding ParseCanonical(
            byte[] bytes)
        {
            const string context = "production_execution_profile_active";
            var root = UnityResDBJson.RequireObject(UnityResDBJson.Parse(bytes), context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "schema",
                "profile_id",
                "profile_version",
                "configuration_sha256",
                "activation_epoch");
            UnityResDBProtocol.RequireConstant(
                root,
                "schema",
                UnityResDBProductionExecutionProfileContract.ActiveSchema,
                context);
            var result = new UnityResDBProductionExecutionProfileActiveBinding(
                new UnityResDBProductionExecutionProfileIdentity(
                    UnityResDBJson.RequireString(root, "profile_id", context),
                    UnityResDBProductionExecutionProfileContract.RequireProfileVersion(
                        UnityResDBJson.RequireInteger(root, "profile_version", context),
                        context + ".profile_version"),
                    UnityResDBProtocol.RequireSha256(
                        root,
                        "configuration_sha256",
                        context),
                    UnityResDBProtocol.RequireSafeInteger(
                        root,
                        "activation_epoch",
                        context)));
            UnityResDBProductionExecutionProfileContract.RequireCanonical(
                bytes,
                result.ToCanonicalBytes(),
                context);
            return result;
        }
    }

    internal sealed class UnityResDBProductionExecutionProfileActivationRequest
    {
        public UnityResDBProductionExecutionProfileActivationRequest(
            string commandId,
            string createdUtc,
            UnityResDBProductionExecutionProfileIdentity expectedActive,
            UnityResDBProductionExecutionProfileTarget target,
            string projectId,
            string instanceId,
            string configurationHash,
            string packageVersion,
            string authority)
        {
            CommandId = UnityResDBProtocol.RequireUuidV4(commandId, nameof(commandId));
            CreatedUtc = UnityResDBProtocol.RequireCreatedUtc(createdUtc, nameof(createdUtc));
            ExpectedActive = expectedActive ?? throw new ArgumentNullException(
                nameof(expectedActive));
            Target = target ?? throw new ArgumentNullException(nameof(target));
            UnityResDBProductionExecutionProfileRegistry.Resolve(ExpectedActive);
            UnityResDBProductionExecutionProfileRegistry.Resolve(Target);
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            ConfigurationHash = UnityResDBProtocol.RequireSha256(
                configurationHash,
                nameof(configurationHash));
            PackageVersion = UnityResDBProtocol.RequireVersion(
                packageVersion,
                nameof(packageVersion));
            Authority = UnityResDBProtocol.Normalize(authority, nameof(authority));
            if (!string.Equals(
                    PackageVersion,
                    UnityResDBExternalControlProtocol.PackageVersion,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    Authority,
                    UnityResDBExternalControlProtocol.CommandAuthority,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Production profile activation request authority is invalid.");
            }
        }

        public string CommandId { get; }

        public string CreatedUtc { get; }

        public UnityResDBProductionExecutionProfileIdentity ExpectedActive { get; }

        public UnityResDBProductionExecutionProfileTarget Target { get; }

        public string ProjectId { get; }

        public string InstanceId { get; }

        public string ConfigurationHash { get; }

        public string PackageVersion { get; }

        public string Authority { get; }

        public bool Matches(UnityResDBExternalProjectConfiguration configuration)
        {
            return configuration != null &&
                string.Equals(ProjectId, configuration.ProjectId, StringComparison.Ordinal) &&
                string.Equals(InstanceId, configuration.InstanceId, StringComparison.Ordinal) &&
                string.Equals(
                    ConfigurationHash,
                    configuration.ConfigurationHash,
                    StringComparison.Ordinal) &&
                string.Equals(
                    PackageVersion,
                    configuration.PackageVersion,
                    StringComparison.Ordinal);
        }

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(
                UnityResDBJson.OrderedObject(
                    UnityResDBJson.Member(
                        "schema",
                        UnityResDBProductionExecutionProfileContract.ActivationRequestSchema),
                    UnityResDBJson.Member("authority", Authority),
                    UnityResDBJson.Member("command_id", CommandId),
                    UnityResDBJson.Member("config_hash", ConfigurationHash),
                    UnityResDBJson.Member("created_utc", CreatedUtc),
                    UnityResDBJson.Member("expected_active", ExpectedActive.ToJsonValue()),
                    UnityResDBJson.Member("instance_id", InstanceId),
                    UnityResDBJson.Member("package_version", PackageVersion),
                    UnityResDBJson.Member("project_id", ProjectId),
                    UnityResDBJson.Member("target", Target.ToJsonValue())),
                appendLf: true);
        }

        public static UnityResDBProductionExecutionProfileActivationRequest ParseCanonical(
            byte[] bytes)
        {
            const string context = "production_profile_activation_request";
            var root = UnityResDBJson.RequireObject(UnityResDBJson.Parse(bytes), context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "schema",
                "authority",
                "command_id",
                "config_hash",
                "created_utc",
                "expected_active",
                "instance_id",
                "package_version",
                "project_id",
                "target");
            UnityResDBProtocol.RequireConstant(
                root,
                "schema",
                UnityResDBProductionExecutionProfileContract.ActivationRequestSchema,
                context);
            var result = new UnityResDBProductionExecutionProfileActivationRequest(
                UnityResDBProtocol.RequireUuidV4(root, "command_id", context),
                UnityResDBJson.RequireString(root, "created_utc", context),
                UnityResDBProductionExecutionProfileIdentity.Parse(
                    UnityResDBJson.RequireMember(root, "expected_active", context),
                    context + ".expected_active"),
                UnityResDBProductionExecutionProfileTarget.Parse(
                    UnityResDBJson.RequireMember(root, "target", context),
                    context + ".target"),
                UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
                UnityResDBProtocol.RequireSha256(root, "instance_id", context),
                UnityResDBProtocol.RequireSha256(root, "config_hash", context),
                UnityResDBJson.RequireString(root, "package_version", context),
                UnityResDBJson.RequireString(root, "authority", context));
            UnityResDBProductionExecutionProfileContract.RequireCanonical(
                bytes,
                result.ToCanonicalBytes(),
                context);
            return result;
        }
    }

    internal sealed class UnityResDBProductionExecutionProfileActivationAck
    {
        public UnityResDBProductionExecutionProfileActivationAck(
            UnityResDBProductionExecutionProfileIdentity active,
            string commandId,
            string completedUtc,
            string configurationHash,
            string disposition,
            string errorCode,
            string errorMessage,
            string instanceId,
            string packageVersion,
            string projectId,
            UnityResDBProductionExecutionProfileTarget target)
        {
            Active = active ?? throw new ArgumentNullException(nameof(active));
            Target = target ?? throw new ArgumentNullException(nameof(target));
            UnityResDBProductionExecutionProfileRegistry.Resolve(Active);
            UnityResDBProductionExecutionProfileRegistry.Resolve(Target);
            CommandId = UnityResDBProtocol.RequireUuidV4(commandId, nameof(commandId));
            CompletedUtc = UnityResDBProtocol.RequireCreatedUtc(
                completedUtc,
                nameof(completedUtc));
            ConfigurationHash = UnityResDBProtocol.RequireSha256(
                configurationHash,
                nameof(configurationHash));
            Disposition = UnityResDBProtocol.Normalize(disposition, nameof(disposition));
            ErrorCode = UnityResDBProductionExecutionProfileContract.RequireBoundedText(
                errorCode,
                nameof(errorCode),
                128,
                allowEmpty: true);
            ErrorMessage = UnityResDBProductionExecutionProfileContract.RequireBoundedText(
                errorMessage,
                nameof(errorMessage),
                UnityResDBProtocol.MaxErrorLength,
                allowEmpty: true);
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            PackageVersion = UnityResDBProtocol.RequireVersion(
                packageVersion,
                nameof(packageVersion));
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            var rejected = string.Equals(Disposition, "rejected", StringComparison.Ordinal);
            if ((!rejected &&
                    !string.Equals(Disposition, "activated", StringComparison.Ordinal) &&
                    !string.Equals(Disposition, "unchanged", StringComparison.Ordinal)) ||
                rejected != (ErrorCode.Length != 0) ||
                (ErrorCode.Length == 0) != (ErrorMessage.Length == 0) ||
                (!rejected && !Target.Matches(Active)) ||
                !string.Equals(
                    PackageVersion,
                    UnityResDBExternalControlProtocol.PackageVersion,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Production profile activation acknowledgement is inconsistent.");
            }
        }

        public UnityResDBProductionExecutionProfileIdentity Active { get; }

        public string CommandId { get; }

        public string CompletedUtc { get; }

        public string ConfigurationHash { get; }

        public string Disposition { get; }

        public string ErrorCode { get; }

        public string ErrorMessage { get; }

        public string InstanceId { get; }

        public string PackageVersion { get; }

        public string ProjectId { get; }

        public UnityResDBProductionExecutionProfileTarget Target { get; }

        public bool Matches(UnityResDBExternalProjectConfiguration configuration)
        {
            return configuration != null &&
                string.Equals(ProjectId, configuration.ProjectId, StringComparison.Ordinal) &&
                string.Equals(InstanceId, configuration.InstanceId, StringComparison.Ordinal) &&
                string.Equals(
                    ConfigurationHash,
                    configuration.ConfigurationHash,
                    StringComparison.Ordinal) &&
                string.Equals(
                    PackageVersion,
                    configuration.PackageVersion,
                    StringComparison.Ordinal);
        }

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(
                UnityResDBJson.OrderedObject(
                    UnityResDBJson.Member(
                        "schema",
                        UnityResDBProductionExecutionProfileContract.ActivationAckSchema),
                    UnityResDBJson.Member("active", Active.ToJsonValue()),
                    UnityResDBJson.Member("command_id", CommandId),
                    UnityResDBJson.Member("completed_utc", CompletedUtc),
                    UnityResDBJson.Member("config_hash", ConfigurationHash),
                    UnityResDBJson.Member("disposition", Disposition),
                    UnityResDBJson.Member("error_code", ErrorCode),
                    UnityResDBJson.Member("error_message", ErrorMessage),
                    UnityResDBJson.Member("instance_id", InstanceId),
                    UnityResDBJson.Member("package_version", PackageVersion),
                    UnityResDBJson.Member("project_id", ProjectId),
                    UnityResDBJson.Member("target", Target.ToJsonValue())),
                appendLf: true);
        }

        public static UnityResDBProductionExecutionProfileActivationAck ParseCanonical(
            byte[] bytes)
        {
            const string context = "production_profile_activation_ack";
            var root = UnityResDBJson.RequireObject(UnityResDBJson.Parse(bytes), context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "schema",
                "active",
                "command_id",
                "completed_utc",
                "config_hash",
                "disposition",
                "error_code",
                "error_message",
                "instance_id",
                "package_version",
                "project_id",
                "target");
            UnityResDBProtocol.RequireConstant(
                root,
                "schema",
                UnityResDBProductionExecutionProfileContract.ActivationAckSchema,
                context);
            var result = new UnityResDBProductionExecutionProfileActivationAck(
                UnityResDBProductionExecutionProfileIdentity.Parse(
                    UnityResDBJson.RequireMember(root, "active", context),
                    context + ".active"),
                UnityResDBProtocol.RequireUuidV4(root, "command_id", context),
                UnityResDBJson.RequireString(root, "completed_utc", context),
                UnityResDBProtocol.RequireSha256(root, "config_hash", context),
                UnityResDBJson.RequireString(root, "disposition", context),
                UnityResDBJson.RequireString(root, "error_code", context),
                UnityResDBJson.RequireString(root, "error_message", context),
                UnityResDBProtocol.RequireSha256(root, "instance_id", context),
                UnityResDBJson.RequireString(root, "package_version", context),
                UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
                UnityResDBProductionExecutionProfileTarget.Parse(
                    UnityResDBJson.RequireMember(root, "target", context),
                    context + ".target"));
            UnityResDBProductionExecutionProfileContract.RequireCanonical(
                bytes,
                result.ToCanonicalBytes(),
                context);
            return result;
        }
    }

    internal sealed class UnityResDBProductionExecutionProfileStore
    {
        private readonly string projectRoot;
        private readonly string resDbRoot;

        public UnityResDBProductionExecutionProfileStore(
            string projectRoot,
            string resDbRootOverride = null)
        {
            this.projectRoot = Path.GetFullPath(
                projectRoot ?? throw new ArgumentNullException(nameof(projectRoot)))
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            UnityResDBExternalControlProtocol.NormalizeProjectRoot(this.projectRoot);
            var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(this.projectRoot);
            resDbRoot = resDbRootOverride == null
                ? defaultRoot
                : UnityResDBAtomicFile.RequireUnderOrEqual(
                    defaultRoot,
                    resDbRootOverride,
                    "production execution profile test override");
            ProfileRoot = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(resDbRoot, "service", "external-v1", "execution-profile"),
                "production execution profile root");
            ActivePath = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(ProfileRoot, "active.json"),
                "active production execution profile");
        }

        public string ProfileRoot { get; }

        public string ActivePath { get; }

        public UnityResDBProductionExecutionProfileIdentity ObserveActive()
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                ActivePath,
                projectRoot,
                "active production execution profile");
            if (!File.Exists(UnityResDBAtomicFile.GetFileSystemPath(ActivePath)))
            {
                return UnityResDBProductionExecutionProfileRegistry.Bootstrap.CreateIdentity(0);
            }

            var binding = UnityResDBProductionExecutionProfileActiveBinding.ParseCanonical(
                UnityResDBExternalControlProtocol.ReadBoundedCanonicalFile(
                    ActivePath,
                    projectRoot,
                    "active production execution profile"));
            UnityResDBProductionExecutionProfileRegistry.Resolve(binding.Active);
            return binding.Active;
        }
    }
}
