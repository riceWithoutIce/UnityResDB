#nullable disable

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal enum UnityResDBLargeFileProcessingMode
    {
        Off,
        Automatic,
        ManualOnly
    }

    internal sealed class UnityResDBParallelSettingsValidation
    {
        private UnityResDBParallelSettingsValidation(bool valid, string errorCode, string errorMessage)
        {
            IsValid = valid;
            ErrorCode = errorCode ?? string.Empty;
            ErrorMessage = errorMessage ?? string.Empty;
        }

        public bool IsValid { get; }

        public string ErrorCode { get; }

        public string ErrorMessage { get; }

        public static UnityResDBParallelSettingsValidation Valid()
        {
            return new UnityResDBParallelSettingsValidation(true, string.Empty, string.Empty);
        }

        public static UnityResDBParallelSettingsValidation Invalid(string message)
        {
            return new UnityResDBParallelSettingsValidation(
                false,
                UnityResDBParallelSettingsContract.InvalidProfileCode,
                message);
        }
    }

    internal static class UnityResDBParallelSettingsContract
    {
        public const string Schema = "unity-yaml-document-range-v4-user-settings-schema/v1";
        public const string SettingsRelativePath = "control/external-v1/parallel-settings.json";
        public const string ReviewedDefaultSource = "reviewed_default";
        public const string ProjectOverrideSource = "project_override";
        public const string InvalidProfileCode = "parallel_profile_invalid";
        public const string PreviewBaseProfileId = "unity_yaml_scene_preview";
        public const int PreviewBaseProfileVersion = 1;
        public const long BytesPerMiB = 1024L * 1024L;
        public const long PreviewActivationThresholdMiB = 256L;
        public const long PreviewTargetRangeMiB = 128L;
        public const long PreviewDeadlineMilliseconds = 300000L;
        public const long MinimumActivationThresholdMiB = 256L;
        public const long MaximumActivationThresholdMiB = 2047L;
        public const long MinimumTargetRangeMiB = 64L;
        public const long MaximumTargetRangeMiB = 2047L;
        public const long MinimumDeadlineMilliseconds = 1000L;
        public const long MaximumDeadlineMilliseconds = 599999L;
        public const long EngineMaximumDeadlineMilliseconds = 600000L;
        public const long BoundarySearchBeforeMiB = 4L;
        public const long BoundarySearchAfterMiB = 4L;
        public const long SmallTailMiB = 16L;

        public static string ModeToString(UnityResDBLargeFileProcessingMode mode)
        {
            switch (mode)
            {
                case UnityResDBLargeFileProcessingMode.Off: return "off";
                case UnityResDBLargeFileProcessingMode.Automatic: return "automatic";
                case UnityResDBLargeFileProcessingMode.ManualOnly: return "manual_only";
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }

        public static UnityResDBLargeFileProcessingMode ParseMode(string value)
        {
            switch (value)
            {
                case "off": return UnityResDBLargeFileProcessingMode.Off;
                case "automatic": return UnityResDBLargeFileProcessingMode.Automatic;
                case "manual_only": return UnityResDBLargeFileProcessingMode.ManualOnly;
                default: throw new InvalidDataException("settings.mode is not supported.");
            }
        }

        public static long MiBToBytes(long value, string name)
        {
            if (value < 0)
            {
                throw new InvalidDataException(name + " cannot be negative.");
            }

            return checked(value * BytesPerMiB);
        }

        public static bool IsReviewedDefault(
            UnityResDBLargeFileProcessingMode mode,
            long activationThresholdBytes,
            long targetRangeBytes,
            long deadlineMilliseconds)
        {
            return mode == UnityResDBLargeFileProcessingMode.Automatic &&
                activationThresholdBytes == MiBToBytes(
                    PreviewActivationThresholdMiB,
                    "preview activation threshold") &&
                targetRangeBytes == MiBToBytes(
                    PreviewTargetRangeMiB,
                    "preview target range") &&
                deadlineMilliseconds == PreviewDeadlineMilliseconds;
        }

        public static string ComputeConfigurationHash(
            string projectId,
            UnityResDBLargeFileProcessingMode mode,
            long activationThresholdBytes,
            long targetRangeBytes,
            long deadlineMilliseconds)
        {
            return UnityResDBJson.Sha256Hex(UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member("base_profile_id", PreviewBaseProfileId),
                    UnityResDBJson.Member("base_profile_version", PreviewBaseProfileVersion),
                    UnityResDBJson.Member("deadline_milliseconds", deadlineMilliseconds),
                    UnityResDBJson.Member("mode", ModeToString(mode)),
                    UnityResDBJson.Member(
                        "parallel_activation_threshold_bytes",
                        activationThresholdBytes),
                    UnityResDBJson.Member("project_id", projectId),
                    UnityResDBJson.Member("settings_schema", Schema),
                    UnityResDBJson.Member("target_range_bytes", targetRangeBytes))));
        }

        public static UnityResDBParallelSettingsValidation Validate(
            UnityResDBLargeFileProcessingMode mode,
            long activationThresholdMiB,
            long targetRangeMiB,
            long deadlineMilliseconds)
        {
            if (mode != UnityResDBLargeFileProcessingMode.Off &&
                mode != UnityResDBLargeFileProcessingMode.Automatic &&
                mode != UnityResDBLargeFileProcessingMode.ManualOnly)
            {
                return UnityResDBParallelSettingsValidation.Invalid("Choose a supported large-file mode.");
            }

            if (activationThresholdMiB < MinimumActivationThresholdMiB ||
                activationThresholdMiB > MaximumActivationThresholdMiB)
            {
                return UnityResDBParallelSettingsValidation.Invalid(
                    "The activation threshold must be between " +
                    MinimumActivationThresholdMiB + " and " +
                    MaximumActivationThresholdMiB + " MiB.");
            }

            if (targetRangeMiB < MinimumTargetRangeMiB ||
                targetRangeMiB > MaximumTargetRangeMiB)
            {
                return UnityResDBParallelSettingsValidation.Invalid(
                    "The target range must be between " +
                    MinimumTargetRangeMiB + " and " +
                    MaximumTargetRangeMiB + " MiB.");
            }

            if (deadlineMilliseconds < MinimumDeadlineMilliseconds ||
                deadlineMilliseconds > MaximumDeadlineMilliseconds)
            {
                return UnityResDBParallelSettingsValidation.Invalid(
                    "The deadline must be between " +
                    MinimumDeadlineMilliseconds + " and " +
                    MaximumDeadlineMilliseconds + " ms.");
            }

            var targetRangeBytes = MiBToBytes(targetRangeMiB, "target range");
            var boundaryBeforeBytes = MiBToBytes(BoundarySearchBeforeMiB, "boundary before");
            var boundaryAfterBytes = MiBToBytes(BoundarySearchAfterMiB, "boundary after");
            var smallTailBytes = MiBToBytes(SmallTailMiB, "small tail");
            var maximumMergedRangeBytes = checked(targetRangeBytes + smallTailBytes);
            if (boundaryBeforeBytes >= targetRangeBytes || boundaryAfterBytes >= targetRangeBytes ||
                smallTailBytes > targetRangeBytes || maximumMergedRangeBytes < targetRangeBytes ||
                maximumMergedRangeBytes > checked(targetRangeBytes + smallTailBytes))
            {
                return UnityResDBParallelSettingsValidation.Invalid(
                    "The target range does not satisfy the reviewed document-boundary envelope.");
            }

            return UnityResDBParallelSettingsValidation.Valid();
        }
    }

    internal sealed class UnityResDBParallelSettingsDraft
    {
        public UnityResDBLargeFileProcessingMode Mode { get; set; }

        public long ActivationThresholdMiB { get; set; }

        public long TargetRangeMiB { get; set; }

        public long DeadlineMilliseconds { get; set; }

        public static UnityResDBParallelSettingsDraft CreateDefault()
        {
            return new UnityResDBParallelSettingsDraft
            {
                Mode = UnityResDBLargeFileProcessingMode.Automatic,
                ActivationThresholdMiB = UnityResDBParallelSettingsContract.PreviewActivationThresholdMiB,
                TargetRangeMiB = UnityResDBParallelSettingsContract.PreviewTargetRangeMiB,
                DeadlineMilliseconds = UnityResDBParallelSettingsContract.PreviewDeadlineMilliseconds
            };
        }

        public static UnityResDBParallelSettingsDraft FromSnapshot(
            UnityResDBParallelSettingsSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            return new UnityResDBParallelSettingsDraft
            {
                Mode = snapshot.Mode,
                ActivationThresholdMiB = snapshot.ActivationThresholdBytes /
                    UnityResDBParallelSettingsContract.BytesPerMiB,
                TargetRangeMiB = snapshot.TargetRangeBytes /
                    UnityResDBParallelSettingsContract.BytesPerMiB,
                DeadlineMilliseconds = snapshot.DeadlineMilliseconds
            };
        }

        public UnityResDBParallelSettingsDraft Clone()
        {
            return new UnityResDBParallelSettingsDraft
            {
                Mode = Mode,
                ActivationThresholdMiB = ActivationThresholdMiB,
                TargetRangeMiB = TargetRangeMiB,
                DeadlineMilliseconds = DeadlineMilliseconds
            };
        }

        public UnityResDBParallelSettingsValidation Validate()
        {
            return UnityResDBParallelSettingsContract.Validate(
                Mode,
                ActivationThresholdMiB,
                TargetRangeMiB,
                DeadlineMilliseconds);
        }

        public bool IsReviewedDefault()
        {
            return UnityResDBParallelSettingsContract.IsReviewedDefault(
                Mode,
                UnityResDBParallelSettingsContract.MiBToBytes(
                    ActivationThresholdMiB,
                    "activation threshold"),
                UnityResDBParallelSettingsContract.MiBToBytes(TargetRangeMiB, "target range"),
                DeadlineMilliseconds);
        }
    }

    internal sealed class UnityResDBParallelSettingsApplyReceipt
    {
        public UnityResDBParallelSettingsApplyReceipt(
            string decision,
            bool accepted,
            bool changed,
            string candidateConfigurationHash,
            long activeEpochBefore,
            long activeEpochAfter,
            string appliedUtc,
            string errorCode,
            string errorMessage)
        {
            Decision = decision ?? string.Empty;
            Accepted = accepted;
            Changed = changed;
            CandidateConfigurationHash = candidateConfigurationHash ?? string.Empty;
            ActiveEpochBefore = activeEpochBefore;
            ActiveEpochAfter = activeEpochAfter;
            AppliedUtc = UnityResDBProtocol.RequireCreatedUtc(appliedUtc, nameof(appliedUtc));
            ErrorCode = errorCode ?? string.Empty;
            ErrorMessage = errorMessage ?? string.Empty;

            if (Decision != "promoted" && Decision != "unchanged" && Decision != "rejected")
            {
                throw new InvalidDataException("settings.last_apply.decision is not supported.");
            }

            if (CandidateConfigurationHash.Length != 0)
            {
                UnityResDBProtocol.RequireSha256(
                    CandidateConfigurationHash,
                    "settings.last_apply.candidate_configuration_hash");
            }

            if (ActiveEpochBefore < 0 || ActiveEpochAfter < 0 ||
                ActiveEpochBefore > UnityResDBProtocol.MaxSafeInteger ||
                ActiveEpochAfter > UnityResDBProtocol.MaxSafeInteger)
            {
                throw new InvalidDataException("settings.last_apply epoch is outside the safe range.");
            }

            if (ErrorCode.Length > 128 || ErrorMessage.Length > UnityResDBProtocol.MaxErrorLength)
            {
                throw new InvalidDataException("settings.last_apply error details exceed their bounds.");
            }

            var promoted = Decision == "promoted";
            var rejected = Decision == "rejected";
            if (Accepted == rejected || Changed != promoted ||
                ActiveEpochAfter != checked(ActiveEpochBefore + (Changed ? 1L : 0L)) ||
                (Accepted && CandidateConfigurationHash.Length == 0) ||
                (Accepted && (ErrorCode.Length != 0 || ErrorMessage.Length != 0)) ||
                (!Accepted && (CandidateConfigurationHash.Length != 0 ||
                    ErrorCode != UnityResDBParallelSettingsContract.InvalidProfileCode ||
                    ErrorMessage.Length == 0)))
            {
                throw new InvalidDataException("settings.last_apply fields are inconsistent.");
            }
        }

        public string Decision { get; }

        public bool Accepted { get; }

        public bool Changed { get; }

        public string CandidateConfigurationHash { get; }

        public long ActiveEpochBefore { get; }

        public long ActiveEpochAfter { get; }

        public string AppliedUtc { get; }

        public string ErrorCode { get; }

        public string ErrorMessage { get; }

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("accepted", Accepted),
                UnityResDBJson.Member("active_epoch_after", ActiveEpochAfter),
                UnityResDBJson.Member("active_epoch_before", ActiveEpochBefore),
                UnityResDBJson.Member("applied_utc", AppliedUtc),
                UnityResDBJson.Member("candidate_configuration_hash", CandidateConfigurationHash),
                UnityResDBJson.Member("changed", Changed),
                UnityResDBJson.Member("decision", Decision),
                UnityResDBJson.Member("error_code", ErrorCode),
                UnityResDBJson.Member("error_message", ErrorMessage));
        }

        public static UnityResDBParallelSettingsApplyReceipt Parse(
            IDictionary<string, object> root,
            string context)
        {
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "accepted",
                "active_epoch_after",
                "active_epoch_before",
                "applied_utc",
                "candidate_configuration_hash",
                "changed",
                "decision",
                "error_code",
                "error_message");
            var decision = UnityResDBJson.RequireString(root, "decision", context);
            if (decision != "promoted" && decision != "unchanged" && decision != "rejected")
            {
                throw new InvalidDataException(context + ".decision is not supported.");
            }

            var candidateHash = UnityResDBJson.RequireString(
                root,
                "candidate_configuration_hash",
                context);
            if (candidateHash.Length != 0)
            {
                UnityResDBProtocol.RequireSha256(candidateHash, context + ".candidate_configuration_hash");
            }

            return new UnityResDBParallelSettingsApplyReceipt(
                decision,
                UnityResDBJson.RequireBoolean(root, "accepted", context),
                UnityResDBJson.RequireBoolean(root, "changed", context),
                candidateHash,
                UnityResDBProtocol.RequireSafeInteger(root, "active_epoch_before", context),
                UnityResDBProtocol.RequireSafeInteger(root, "active_epoch_after", context),
                UnityResDBJson.RequireString(root, "applied_utc", context),
                UnityResDBJson.RequireString(root, "error_code", context),
                UnityResDBJson.RequireString(root, "error_message", context));
        }
    }

    internal sealed class UnityResDBParallelSettingsSnapshot
    {
        private UnityResDBParallelSettingsSnapshot(
            string projectId,
            string source,
            UnityResDBLargeFileProcessingMode mode,
            long activationThresholdBytes,
            long targetRangeBytes,
            long deadlineMilliseconds,
            string configurationHash,
            long profileEpoch,
            UnityResDBParallelSettingsApplyReceipt lastApply)
        {
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            if (source != UnityResDBParallelSettingsContract.ReviewedDefaultSource &&
                source != UnityResDBParallelSettingsContract.ProjectOverrideSource)
            {
                throw new InvalidDataException("settings.source is not supported.");
            }

            if (activationThresholdBytes % UnityResDBParallelSettingsContract.BytesPerMiB != 0 ||
                targetRangeBytes % UnityResDBParallelSettingsContract.BytesPerMiB != 0)
            {
                throw new InvalidDataException("Parallel settings byte values must be exact whole MiB.");
            }

            var validation = UnityResDBParallelSettingsContract.Validate(
                mode,
                activationThresholdBytes /
                    UnityResDBParallelSettingsContract.BytesPerMiB,
                targetRangeBytes /
                    UnityResDBParallelSettingsContract.BytesPerMiB,
                deadlineMilliseconds);
            if (!validation.IsValid)
            {
                throw new InvalidDataException(validation.ErrorMessage);
            }

            if (lastApply == null)
            {
                throw new ArgumentNullException(nameof(lastApply));
            }

            var expectedHash = UnityResDBParallelSettingsContract.ComputeConfigurationHash(
                ProjectId,
                mode,
                activationThresholdBytes,
                targetRangeBytes,
                deadlineMilliseconds);
            if (!string.Equals(configurationHash, expectedHash, StringComparison.Ordinal))
            {
                throw new InvalidDataException("settings.configuration_hash does not match the effective values.");
            }

            if (lastApply.Accepted && !string.Equals(
                    lastApply.CandidateConfigurationHash,
                    expectedHash,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "settings.last_apply candidate hash does not match the effective values.");
            }

            if (profileEpoch < 0 || profileEpoch > UnityResDBProtocol.MaxSafeInteger)
            {
                throw new InvalidDataException("settings.profile_epoch is outside the safe range.");
            }

            var reviewedDefault = UnityResDBParallelSettingsContract.IsReviewedDefault(
                mode,
                activationThresholdBytes,
                targetRangeBytes,
                deadlineMilliseconds);
            if (reviewedDefault != string.Equals(
                    source,
                    UnityResDBParallelSettingsContract.ReviewedDefaultSource,
                    StringComparison.Ordinal) ||
                lastApply.ActiveEpochAfter != profileEpoch)
            {
                throw new InvalidDataException("Parallel settings provenance or receipt is inconsistent.");
            }

            Source = source;
            Mode = mode;
            ActivationThresholdBytes = activationThresholdBytes;
            TargetRangeBytes = targetRangeBytes;
            DeadlineMilliseconds = deadlineMilliseconds;
            ConfigurationHash = configurationHash;
            ProfileEpoch = profileEpoch;
            LastApply = lastApply;
        }

        public string ProjectId { get; }

        public string Source { get; }

        public UnityResDBLargeFileProcessingMode Mode { get; }

        public long ActivationThresholdBytes { get; }

        public long TargetRangeBytes { get; }

        public long DeadlineMilliseconds { get; }

        public string ConfigurationHash { get; }

        public long ProfileEpoch { get; }

        public UnityResDBParallelSettingsApplyReceipt LastApply { get; }

        public static UnityResDBParallelSettingsSnapshot CreateDefault(string projectId)
        {
            var mode = UnityResDBLargeFileProcessingMode.Automatic;
            var threshold = UnityResDBParallelSettingsContract.MiBToBytes(
                UnityResDBParallelSettingsContract.PreviewActivationThresholdMiB,
                "preview activation threshold");
            var target = UnityResDBParallelSettingsContract.MiBToBytes(
                UnityResDBParallelSettingsContract.PreviewTargetRangeMiB,
                "preview target range");
            var hash = UnityResDBParallelSettingsContract.ComputeConfigurationHash(
                projectId,
                mode,
                threshold,
                target,
                UnityResDBParallelSettingsContract.PreviewDeadlineMilliseconds);
            return new UnityResDBParallelSettingsSnapshot(
                projectId,
                UnityResDBParallelSettingsContract.ReviewedDefaultSource,
                mode,
                threshold,
                target,
                UnityResDBParallelSettingsContract.PreviewDeadlineMilliseconds,
                hash,
                0,
                CreateInitialReceipt(hash));
        }

        public static UnityResDBParallelSettingsSnapshot Compose(
            string projectId,
            UnityResDBParallelSettingsDraft draft,
            UnityResDBParallelSettingsSnapshot previous,
            DateTime appliedUtc)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            if (previous == null)
            {
                throw new ArgumentNullException(nameof(previous));
            }

            if (!string.Equals(previous.ProjectId, projectId, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Previous parallel settings use a different project identity.");
            }

            var validation = draft.Validate();
            if (!validation.IsValid)
            {
                throw new InvalidDataException(validation.ErrorMessage);
            }

            var threshold = UnityResDBParallelSettingsContract.MiBToBytes(
                draft.ActivationThresholdMiB,
                "activation threshold");
            var target = UnityResDBParallelSettingsContract.MiBToBytes(
                draft.TargetRangeMiB,
                "target range");
            var hash = UnityResDBParallelSettingsContract.ComputeConfigurationHash(
                projectId,
                draft.Mode,
                threshold,
                target,
                draft.DeadlineMilliseconds);
            var changed = !string.Equals(hash, previous.ConfigurationHash, StringComparison.Ordinal);
            var epoch = changed ? checked(previous.ProfileEpoch + 1) : previous.ProfileEpoch;
            var source = draft.IsReviewedDefault()
                ? UnityResDBParallelSettingsContract.ReviewedDefaultSource
                : UnityResDBParallelSettingsContract.ProjectOverrideSource;
            var receipt = new UnityResDBParallelSettingsApplyReceipt(
                changed ? "promoted" : "unchanged",
                true,
                changed,
                hash,
                previous.ProfileEpoch,
                epoch,
                UnityResDBProtocol.FormatCreatedUtc(appliedUtc),
                string.Empty,
                string.Empty);
            return new UnityResDBParallelSettingsSnapshot(
                projectId,
                source,
                draft.Mode,
                threshold,
                target,
                draft.DeadlineMilliseconds,
                hash,
                epoch,
                receipt);
        }

        public static UnityResDBParallelSettingsSnapshot RebindProjectIdentity(
            UnityResDBParallelSettingsSnapshot previous,
            string projectId,
            DateTime reboundUtc)
        {
            if (previous == null)
            {
                throw new ArgumentNullException(nameof(previous));
            }

            projectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            if (string.Equals(previous.ProjectId, projectId, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Parallel settings already use the requested project identity.");
            }

            var hash = UnityResDBParallelSettingsContract.ComputeConfigurationHash(
                projectId,
                previous.Mode,
                previous.ActivationThresholdBytes,
                previous.TargetRangeBytes,
                previous.DeadlineMilliseconds);
            var epoch = checked(previous.ProfileEpoch + 1L);
            var receipt = new UnityResDBParallelSettingsApplyReceipt(
                "promoted",
                true,
                true,
                hash,
                previous.ProfileEpoch,
                epoch,
                UnityResDBProtocol.FormatCreatedUtc(reboundUtc),
                string.Empty,
                string.Empty);
            return new UnityResDBParallelSettingsSnapshot(
                projectId,
                previous.Source,
                previous.Mode,
                previous.ActivationThresholdBytes,
                previous.TargetRangeBytes,
                previous.DeadlineMilliseconds,
                hash,
                epoch,
                receipt);
        }

        public UnityResDBParallelSettingsSnapshot WithReceipt(
            UnityResDBParallelSettingsApplyReceipt receipt)
        {
            return new UnityResDBParallelSettingsSnapshot(
                ProjectId,
                Source,
                Mode,
                ActivationThresholdBytes,
                TargetRangeBytes,
                DeadlineMilliseconds,
                ConfigurationHash,
                ProfileEpoch,
                receipt);
        }

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member("configuration_hash", ConfigurationHash),
                    UnityResDBJson.Member("deadline_milliseconds", DeadlineMilliseconds),
                    UnityResDBJson.Member("last_apply", LastApply.ToJsonObject()),
                    UnityResDBJson.Member("mode", UnityResDBParallelSettingsContract.ModeToString(Mode)),
                    UnityResDBJson.Member(
                        "parallel_activation_threshold_bytes",
                        ActivationThresholdBytes),
                    UnityResDBJson.Member("profile_epoch", ProfileEpoch),
                    UnityResDBJson.Member("project_id", ProjectId),
                    UnityResDBJson.Member("settings_schema", UnityResDBParallelSettingsContract.Schema),
                    UnityResDBJson.Member("source", Source),
                    UnityResDBJson.Member("target_range_bytes", TargetRangeBytes)),
                appendLf: true);
        }

        public static UnityResDBParallelSettingsSnapshot ParseCanonical(byte[] bytes)
        {
            const string context = "parallel_settings";
            var root = UnityResDBProtocol.ParseCanonicalObject(bytes, context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "configuration_hash",
                "deadline_milliseconds",
                "last_apply",
                "mode",
                "parallel_activation_threshold_bytes",
                "profile_epoch",
                "project_id",
                "settings_schema",
                "source",
                "target_range_bytes");
            UnityResDBProtocol.RequireConstant(
                root,
                "settings_schema",
                UnityResDBParallelSettingsContract.Schema,
                context);
            var lastApply = UnityResDBParallelSettingsApplyReceipt.Parse(
                UnityResDBJson.RequireObject(
                    UnityResDBJson.RequireMember(root, "last_apply", context),
                    context + ".last_apply"),
                context + ".last_apply");
            return new UnityResDBParallelSettingsSnapshot(
                UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
                UnityResDBJson.RequireString(root, "source", context),
                UnityResDBParallelSettingsContract.ParseMode(
                    UnityResDBJson.RequireString(root, "mode", context)),
                UnityResDBProtocol.RequireSafeInteger(
                    root,
                    "parallel_activation_threshold_bytes",
                    context),
                UnityResDBProtocol.RequireSafeInteger(root, "target_range_bytes", context),
                UnityResDBProtocol.RequireSafeInteger(root, "deadline_milliseconds", context),
                UnityResDBProtocol.RequireSha256(root, "configuration_hash", context),
                UnityResDBProtocol.RequireSafeInteger(root, "profile_epoch", context),
                lastApply);
        }

        private static UnityResDBParallelSettingsApplyReceipt CreateInitialReceipt(string hash)
        {
            return new UnityResDBParallelSettingsApplyReceipt(
                "unchanged",
                true,
                false,
                hash,
                0,
                0,
                "1970-01-01T00:00:00Z",
                string.Empty,
                string.Empty);
        }
    }

    internal sealed class UnityResDBParallelSettingsApplyResult
    {
        public UnityResDBParallelSettingsApplyResult(
            UnityResDBParallelSettingsSnapshot active,
            UnityResDBParallelSettingsApplyReceipt receipt)
        {
            Active = active ?? throw new ArgumentNullException(nameof(active));
            Receipt = receipt ?? throw new ArgumentNullException(nameof(receipt));
        }

        public UnityResDBParallelSettingsSnapshot Active { get; }

        public UnityResDBParallelSettingsApplyReceipt Receipt { get; }
    }

    internal sealed class UnityResDBParallelSettingsIdentityBinding
    {
        private UnityResDBParallelSettingsIdentityBinding(
            string canonicalProjectId,
            string knownGeneratedProjectId)
        {
            CanonicalProjectId = UnityResDBProtocol.RequireUuidV4(
                canonicalProjectId,
                nameof(canonicalProjectId));
            KnownGeneratedProjectId = UnityResDBProtocol.RequireUuidV4(
                knownGeneratedProjectId,
                nameof(knownGeneratedProjectId));
        }

        public string CanonicalProjectId { get; }

        public string KnownGeneratedProjectId { get; }

        public bool HasKnownGeneratedMismatch => !string.Equals(
            CanonicalProjectId,
            KnownGeneratedProjectId,
            StringComparison.Ordinal);

        public static UnityResDBParallelSettingsIdentityBinding Create(
            string externalConfigurationProjectId,
            string trackedSettingsProjectId)
        {
            return new UnityResDBParallelSettingsIdentityBinding(
                externalConfigurationProjectId,
                trackedSettingsProjectId);
        }
    }

    internal sealed class UnityResDBParallelSettingsStore
    {
        private readonly string resDbRoot;
        private readonly string settingsPath;

        public UnityResDBParallelSettingsStore(
            string projectRoot,
            string resDbRootOverride = null)
        {
            if (string.IsNullOrWhiteSpace(projectRoot))
            {
                throw new ArgumentException("Unity project root is required.", nameof(projectRoot));
            }

            projectRoot = Path.GetFullPath(projectRoot)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            UnityResDBExternalControlProtocol.NormalizeProjectRoot(projectRoot);
            var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(projectRoot);
            resDbRoot = resDbRootOverride == null
                ? defaultRoot
                : UnityResDBAtomicFile.RequireUnderOrEqual(
                    defaultRoot,
                    resDbRootOverride,
                    "parallel settings test override");
            settingsPath = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(
                    resDbRoot,
                    UnityResDBParallelSettingsContract.SettingsRelativePath.Replace('/', Path.DirectorySeparatorChar)),
                "parallel settings");
        }

        public string SettingsPath => settingsPath;

        public bool TryLoad(
            string projectId,
            out UnityResDBParallelSettingsSnapshot settings,
            out string error)
        {
            UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(settingsPath, resDbRoot, "parallel settings");
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(settingsPath);
            if (!File.Exists(fileSystemPath))
            {
                settings = UnityResDBParallelSettingsSnapshot.CreateDefault(projectId);
                error = null;
                return true;
            }

            try
            {
                var parsed = UnityResDBParallelSettingsSnapshot.ParseCanonical(
                    UnityResDBExternalControlProtocol.ReadBoundedCanonicalFile(
                        settingsPath,
                        resDbRoot,
                        "parallel settings"));
                if (!string.Equals(parsed.ProjectId, projectId, StringComparison.Ordinal))
                {
                    throw new InvalidDataException(
                        "Parallel settings are bound to a different project identity.");
                }

                settings = parsed;
                error = null;
                return true;
            }
            catch (Exception exception) when (IsControlledFailure(exception))
            {
                settings = null;
                error = "Parallel settings are invalid." + System.Environment.NewLine + exception.Message;
                return false;
            }
        }

        public UnityResDBParallelSettingsSnapshot LoadOrThrow(string projectId)
        {
            if (TryLoad(projectId, out var settings, out var error))
            {
                return settings;
            }

            throw new InvalidDataException(error);
        }

        public UnityResDBParallelSettingsApplyResult Apply(
            string projectId,
            UnityResDBParallelSettingsDraft draft,
            DateTime appliedUtc)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            var current = LoadOrThrow(projectId);
            var validation = draft.Validate();
            if (!validation.IsValid)
            {
                var rejected = new UnityResDBParallelSettingsApplyReceipt(
                    "rejected",
                    false,
                    false,
                    string.Empty,
                    current.ProfileEpoch,
                    current.ProfileEpoch,
                    UnityResDBProtocol.FormatCreatedUtc(appliedUtc),
                    validation.ErrorCode,
                    validation.ErrorMessage);
                var preserved = current.WithReceipt(rejected);
                Write(preserved);
                return new UnityResDBParallelSettingsApplyResult(preserved, rejected);
            }

            var next = UnityResDBParallelSettingsSnapshot.Compose(
                projectId,
                draft,
                current,
                appliedUtc);
            Write(next);
            return new UnityResDBParallelSettingsApplyResult(next, next.LastApply);
        }

        public bool CanRepairKnownGeneratedIdentity(
            string canonicalProjectId,
            string knownGeneratedProjectId)
        {
            UnityResDBProtocol.RequireUuidV4(canonicalProjectId, nameof(canonicalProjectId));
            UnityResDBProtocol.RequireUuidV4(
                knownGeneratedProjectId,
                nameof(knownGeneratedProjectId));
            if (string.Equals(
                    canonicalProjectId,
                    knownGeneratedProjectId,
                    StringComparison.Ordinal))
            {
                return false;
            }

            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                settingsPath,
                resDbRoot,
                "parallel settings");
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(settingsPath);
            if (!File.Exists(fileSystemPath))
            {
                return false;
            }

            try
            {
                var stored = ReadStored();
                return string.Equals(
                    stored.ProjectId,
                    knownGeneratedProjectId,
                    StringComparison.Ordinal);
            }
            catch (Exception exception) when (IsControlledFailure(exception))
            {
                return false;
            }
        }

        public UnityResDBParallelSettingsSnapshot RepairKnownGeneratedIdentity(
            string canonicalProjectId,
            string knownGeneratedProjectId,
            DateTime repairedUtc)
        {
            UnityResDBProtocol.RequireUuidV4(canonicalProjectId, nameof(canonicalProjectId));
            UnityResDBProtocol.RequireUuidV4(
                knownGeneratedProjectId,
                nameof(knownGeneratedProjectId));
            if (string.Equals(
                    canonicalProjectId,
                    knownGeneratedProjectId,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Parallel settings already use the active project identity.");
            }

            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                settingsPath,
                resDbRoot,
                "parallel settings");
            if (!File.Exists(UnityResDBAtomicFile.GetFileSystemPath(settingsPath)))
            {
                throw new InvalidDataException("Parallel settings do not exist.");
            }

            var stored = ReadStored();
            if (!string.Equals(
                    stored.ProjectId,
                    knownGeneratedProjectId,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Parallel settings do not use the known generated project identity.");
            }

            // Only this explicit repair path may rebind a recognized generated identity.
            var repaired = UnityResDBParallelSettingsSnapshot.RebindProjectIdentity(
                stored,
                canonicalProjectId,
                repairedUtc);
            Write(repaired);
            return repaired;
        }

        private UnityResDBParallelSettingsSnapshot ReadStored()
        {
            return UnityResDBParallelSettingsSnapshot.ParseCanonical(
                UnityResDBExternalControlProtocol.ReadBoundedCanonicalFile(
                    settingsPath,
                    resDbRoot,
                    "parallel settings"));
        }

        private void Write(UnityResDBParallelSettingsSnapshot settings)
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(settingsPath, resDbRoot, "parallel settings");
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(settingsPath);
            if (File.Exists(fileSystemPath))
            {
                UnityResDBAtomicFile.Replace(resDbRoot, settingsPath, settings.ToCanonicalBytes());
                return;
            }

            try
            {
                UnityResDBAtomicFile.WriteNew(resDbRoot, settingsPath, settings.ToCanonicalBytes());
            }
            catch (IOException) when (File.Exists(fileSystemPath))
            {
                UnityResDBAtomicFile.Replace(resDbRoot, settingsPath, settings.ToCanonicalBytes());
            }
        }

        private static bool IsControlledFailure(Exception exception)
        {
            return exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is DecoderFallbackException ||
                exception is OverflowException;
        }
    }
}
