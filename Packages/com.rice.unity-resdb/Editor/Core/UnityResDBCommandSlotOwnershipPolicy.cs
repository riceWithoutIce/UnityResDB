#nullable disable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal enum UnityResDBCommandSlotOwnership
    {
        Target,
        KnownPrior,
        Unknown
    }

    internal sealed class UnityResDBCommandSlotIdentity
    {
        public UnityResDBCommandSlotIdentity(
            string projectId,
            string instanceId,
            string configurationHash,
            string packageVersion)
        {
            ProjectId = projectId ?? throw new ArgumentNullException(nameof(projectId));
            InstanceId = instanceId ?? throw new ArgumentNullException(nameof(instanceId));
            ConfigurationHash = configurationHash ??
                throw new ArgumentNullException(nameof(configurationHash));
            PackageVersion = packageVersion ??
                throw new ArgumentNullException(nameof(packageVersion));
        }

        public string ProjectId { get; }
        public string InstanceId { get; }
        public string ConfigurationHash { get; }
        public string PackageVersion { get; }

        public bool Matches(UnityResDBCommandSlotIdentity other)
        {
            return other != null &&
                string.Equals(ProjectId, other.ProjectId, StringComparison.Ordinal) &&
                string.Equals(InstanceId, other.InstanceId, StringComparison.Ordinal) &&
                string.Equals(
                    ConfigurationHash,
                    other.ConfigurationHash,
                    StringComparison.Ordinal) &&
                string.Equals(PackageVersion, other.PackageVersion, StringComparison.Ordinal);
        }
    }

    internal static class UnityResDBCommandSlotOwnershipPolicy
    {
        public static UnityResDBCommandSlotOwnership Classify(
            UnityResDBCommandSlotIdentity record,
            UnityResDBCommandSlotIdentity target,
            IEnumerable<UnityResDBCommandSlotIdentity> knownPrior)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            if (knownPrior == null)
            {
                throw new ArgumentNullException(nameof(knownPrior));
            }
            if (record.Matches(target))
            {
                return UnityResDBCommandSlotOwnership.Target;
            }
            return knownPrior.Any(record.Matches)
                ? UnityResDBCommandSlotOwnership.KnownPrior
                : UnityResDBCommandSlotOwnership.Unknown;
        }
    }

    internal static class UnityResDBPublishedCommandRecovery
    {
        public const string ExpectedStatusSchema = "resdb-project-service-status-v3";

        public static bool IsRequired(
            string statusSchema,
            string commandId,
            string publication,
            string completion,
            string commandGeneration)
        {
            return string.Equals(
                    statusSchema,
                    ExpectedStatusSchema,
                    StringComparison.Ordinal) &&
                !string.IsNullOrEmpty(commandId) &&
                string.Equals(publication, "published", StringComparison.Ordinal) &&
                string.Equals(completion, "pending", StringComparison.Ordinal) &&
                !string.IsNullOrEmpty(commandGeneration);
        }
    }

    internal sealed class UnityResDBCommandAckRetirementDiagnostic
    {
        public const string ExpectedSchema = "resdb-command-ack-retirement-v1";
        public const string KnownPriorReason = "known_prior_terminal_ack_discarded";

        public UnityResDBCommandAckRetirementDiagnostic(
            string acknowledgementSha256,
            string commandId,
            string configurationHash,
            string disposition,
            string instanceId,
            string packageVersion,
            string projectId,
            string slot)
        {
            AcknowledgementSha256 = UnityResDBProtocol.RequireSha256(
                acknowledgementSha256,
                nameof(acknowledgementSha256));
            CommandId = UnityResDBProtocol.RequireUuidV4(commandId, nameof(commandId));
            ConfigurationHash = UnityResDBProtocol.RequireSha256(
                configurationHash,
                nameof(configurationHash));
            Disposition = UnityResDBProtocol.Normalize(disposition, nameof(disposition));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            PackageVersion = UnityResDBProtocol.RequireVersion(
                packageVersion,
                nameof(packageVersion));
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            Slot = UnityResDBProtocol.Normalize(slot, nameof(slot));
            if (Disposition != "published" && Disposition != "completed" &&
                Disposition != "cancelled" && Disposition != "failed" &&
                Disposition != "rejected" && Disposition != "blocked" ||
                Slot != "index" && Slot != "run_control" && Slot != "cancel")
            {
                throw new InvalidDataException(
                    "Command acknowledgement retirement diagnostic is inconsistent.");
            }
        }

        public string AcknowledgementSha256 { get; }
        public string CommandId { get; }
        public string ConfigurationHash { get; }
        public string Disposition { get; }
        public string InstanceId { get; }
        public string PackageVersion { get; }
        public string ProjectId { get; }
        public string Slot { get; }

        public string Description =>
            KnownPriorReason + ": slot=" + Slot + ", command_id=" + CommandId +
            ", ack_sha256=" + AcknowledgementSha256;

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member("ack_sha256", AcknowledgementSha256),
                    UnityResDBJson.Member("command_id", CommandId),
                    UnityResDBJson.Member("config_hash", ConfigurationHash),
                    UnityResDBJson.Member("disposition", Disposition),
                    UnityResDBJson.Member("instance_id", InstanceId),
                    UnityResDBJson.Member("package_version", PackageVersion),
                    UnityResDBJson.Member("project_id", ProjectId),
                    UnityResDBJson.Member("reason", KnownPriorReason),
                    UnityResDBJson.Member("retirement_schema", ExpectedSchema),
                    UnityResDBJson.Member("slot", Slot)),
                appendLf: true);
        }

        public static UnityResDBCommandAckRetirementDiagnostic ParseCanonical(byte[] bytes)
        {
            const string context = "command_ack_retirement_diagnostic";
            var root = UnityResDBProtocol.ParseCanonicalObject(bytes, context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "ack_sha256",
                "command_id",
                "config_hash",
                "disposition",
                "instance_id",
                "package_version",
                "project_id",
                "reason",
                "retirement_schema",
                "slot");
            if (UnityResDBJson.RequireString(root, "retirement_schema", context) !=
                    ExpectedSchema ||
                UnityResDBJson.RequireString(root, "reason", context) != KnownPriorReason)
            {
                throw new InvalidDataException(
                    "Command acknowledgement retirement diagnostic schema is unsupported.");
            }
            return new UnityResDBCommandAckRetirementDiagnostic(
                UnityResDBJson.RequireString(root, "ack_sha256", context),
                UnityResDBJson.RequireString(root, "command_id", context),
                UnityResDBJson.RequireString(root, "config_hash", context),
                UnityResDBJson.RequireString(root, "disposition", context),
                UnityResDBJson.RequireString(root, "instance_id", context),
                UnityResDBJson.RequireString(root, "package_version", context),
                UnityResDBJson.RequireString(root, "project_id", context),
                UnityResDBJson.RequireString(root, "slot", context));
        }
    }
}
