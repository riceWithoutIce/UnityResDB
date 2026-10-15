#nullable disable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBServiceReadinessAttempt
    {
        public const double DeadlineSeconds = 30d;

        public bool IsAdmitted { get; private set; }

        public bool LaunchAttempted { get; private set; }

        public double Deadline { get; private set; }

        public void Admit(double monotonicNow)
        {
            RequireMonotonic(monotonicNow);
            if (IsAdmitted)
            {
                return;
            }
            IsAdmitted = true;
            Deadline = monotonicNow + DeadlineSeconds;
        }

        public bool TryMarkLaunch()
        {
            if (!IsAdmitted || LaunchAttempted)
            {
                return false;
            }
            LaunchAttempted = true;
            return true;
        }

        public bool IsExpired(double monotonicNow)
        {
            RequireMonotonic(monotonicNow);
            return IsAdmitted && monotonicNow >= Deadline;
        }

        public void Reset()
        {
            IsAdmitted = false;
            LaunchAttempted = false;
            Deadline = 0d;
        }

        private static void RequireMonotonic(double value)
        {
            if (value < 0d || double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
        }
    }

    internal static class UnityResDBExternalControlProtocol
    {
        public const string PackageVersion = "0.3.0-preview.1";
        public const string LegacyConfigurationSchema = "resdb-project-config-v1";
        public const string ConfigurationSchema = "resdb-project-config-v2";
        public const string ConfigurationCompatibilitySchema = "resdb-index-configuration-v2";
        public const string InstanceRuleVersion =
            UnityResDBProjectBindingIdentity.InstanceRuleVersion;
        public const string CommandSchema = "resdb-editor-command-v1";
        public const string AckSchema = "resdb-editor-command-ack-v1";
        public const string EditorSessionSchema = "resdb-editor-session-v1";
        public const string StatusSchema = "resdb-project-service-status-v1";
        public const string StatusSchemaV2 = "resdb-project-service-status-v2";
        public const string StatusSchemaV3 =
            UnityResDBPublishedCommandRecovery.ExpectedStatusSchema;
        public const string CommandAuthority = "unity_window";
        public const string LimitsProfile = "acceptance_pending";
        public const int MaximumControlBytes = 64 * 1024;

        public static readonly string[] DefaultRoots = { "Assets" };
        public static readonly string[] DefaultExcludes = { "**/AIWork/**" };
        public static readonly string[] RequiredProviders =
        {
            "meta_external_object_v1",
            "meta_identity_v1",
            "opaque_identity_v1",
            "unity_yaml_reference_v1"
        };

        public static string NormalizeProjectRoot(string projectRoot)
        {
            if (string.IsNullOrWhiteSpace(projectRoot))
            {
                throw new ArgumentException("Unity project root is required.", nameof(projectRoot));
            }

            var fullPath = Path.GetFullPath(projectRoot);
            foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
            {
                if (!Directory.Exists(Path.Combine(fullPath, directory)))
                {
                    throw new InvalidDataException(
                        "Unity project root is missing required directory '" + directory + "'.");
                }
            }

            fullPath = fullPath.TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            var normalized = fullPath.Replace('\\', '/').Normalize(NormalizationForm.FormC);
            return Path.DirectorySeparatorChar == '\\'
                ? normalized.ToLowerInvariant()
                : normalized;
        }

        public static string ComputeInstanceId(string projectRoot, string projectId)
        {
            UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            return UnityResDBJson.Sha256Hex(UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member("algorithm", "unity_resdb_external_instance_v1"),
                    UnityResDBJson.Member("project_id", projectId),
                    UnityResDBJson.Member(
                        "unity_project_root",
                        NormalizeProjectRoot(projectRoot)))));
        }

        public static string ComputeBindingInstanceId(string projectRoot, string projectId)
        {
            return UnityResDBProjectBindingIdentity.ComputeInstanceId(projectRoot, projectId);
        }

        public static byte[] ReadBoundedCanonicalFile(
            string path,
            string projectRoot,
            string description)
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(path, projectRoot, description);
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(path);
            var length = new FileInfo(fileSystemPath).Length;
            if (length < 2 || length > MaximumControlBytes)
            {
                throw new InvalidDataException(
                    description + " is empty or exceeds the bounded control-file limit.");
            }

            var bytes = new byte[checked((int)length)];
            using (var stream = new FileStream(
                fileSystemPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                4096,
                FileOptions.SequentialScan))
            {
                var offset = 0;
                while (offset < bytes.Length)
                {
                    var read = stream.Read(bytes, offset, bytes.Length - offset);
                    if (read == 0)
                    {
                        throw new InvalidDataException(description + " changed while being read.");
                    }

                    offset += read;
                }

                if (stream.ReadByte() != -1)
                {
                    throw new InvalidDataException(description + " changed while being read.");
                }
            }

            return bytes;
        }

        public static void RequireLogicalRoot(string value, string context)
        {
            value = UnityResDBProtocol.Normalize(value, context);
            if (string.Equals(value, "Assets", StringComparison.Ordinal))
            {
                return;
            }

            if (value.StartsWith("Assets/", StringComparison.Ordinal))
            {
                UnityResDBProtocol.RequireAssetPath(value, context);
                return;
            }

            if (!value.StartsWith("Packages/", StringComparison.Ordinal) ||
                value.Length <= "Packages/".Length ||
                value.IndexOf('\\') >= 0 ||
                value.IndexOf(':') >= 0 ||
                value.Contains("//") ||
                value.Split('/').Any(segment => segment == "." || segment == ".."))
            {
                throw new InvalidDataException(
                    context + " must be Assets, an Assets subtree, or one explicit Package root.");
            }
        }

        public static void RequireExcludeRule(string value, string context)
        {
            UnityResDBCoverageExclusion.RequireRule(value, context);
        }

        public static string RequireOptionalGeneration(string value, string context)
        {
            value = UnityResDBProtocol.Normalize(value, context);
            if (value.Length != 0)
            {
                UnityResDBProtocol.RequireUuidV4(value, context);
            }

            return value;
        }

        public static long RequireSafeCount(long value, string context)
        {
            if (value < 0 || value > UnityResDBProtocol.MaxSafeInteger)
            {
                throw new InvalidDataException(context + " is outside the safe-integer range.");
            }

            return value;
        }
    }

    internal sealed class UnityResDBExternalProjectConfiguration
    {
        public UnityResDBExternalProjectConfiguration(
            string projectId,
            string instanceId,
            string packageVersion,
            string unityVersion,
            string initializedUtc,
            IEnumerable<string> roots,
            IEnumerable<string> excludes,
            IEnumerable<string> providers,
            string limitsProfile,
            string configSchema = UnityResDBExternalControlProtocol.LegacyConfigurationSchema,
            string instanceRuleVersion = null,
            string settingsHash = null,
            bool? captureEnabled = null)
        {
            ConfigSchema = UnityResDBProtocol.Normalize(configSchema, nameof(configSchema));
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            PackageVersion = UnityResDBProtocol.RequireVersion(packageVersion, nameof(packageVersion));
            UnityVersion = UnityResDBProtocol.RequireVersion(unityVersion, nameof(unityVersion));
            InitializedUtc = UnityResDBProtocol.RequireCreatedUtc(initializedUtc, nameof(initializedUtc));
            Roots = FreezeAndValidate(roots, "roots", UnityResDBExternalControlProtocol.RequireLogicalRoot);
            Excludes = FreezeAndValidate(
                excludes,
                "excludes",
                UnityResDBExternalControlProtocol.RequireExcludeRule);
            Providers = FreezeAndValidate(providers, "providers", RequireProviderName);
            LimitsProfile = UnityResDBProtocol.Normalize(limitsProfile, nameof(limitsProfile));
            InstanceRuleVersion = instanceRuleVersion == null
                ? null
                : UnityResDBProtocol.Normalize(instanceRuleVersion, nameof(instanceRuleVersion));
            SettingsHash = settingsHash == null
                ? null
                : UnityResDBProtocol.RequireSha256(settingsHash, nameof(settingsHash));
            CaptureEnabled = captureEnabled;
            ValidateFixedContract();
        }

        public string ConfigSchema { get; }
        public string ProjectId { get; }
        public string InstanceId { get; }
        public string PackageVersion { get; }
        public string UnityVersion { get; }
        public string InitializedUtc { get; }
        public IReadOnlyList<string> Roots { get; }
        public IReadOnlyList<string> Excludes { get; }
        public IReadOnlyList<string> Providers { get; }
        public string LimitsProfile { get; }
        public string InstanceRuleVersion { get; }
        public string SettingsHash { get; }
        public bool? CaptureEnabled { get; }

        public bool IsFormalBinding => string.Equals(
            ConfigSchema,
            UnityResDBExternalControlProtocol.ConfigurationSchema,
            StringComparison.Ordinal);

        public string ConfigurationHash => IsFormalBinding
            ? UnityResDBJson.Sha256Hex(ToCompatibilityProjectionBytes())
            : UnityResDBJson.Sha256Hex(ToCanonicalBytes());

        public string RecordSha256 => UnityResDBJson.Sha256Hex(ToCanonicalBytes());

        // Retained only for explicit legacy fixtures and v1 decoding. Formal adoption
        // is settings-derived through CreateFromSettings.
        public static UnityResDBExternalProjectConfiguration CreateDefault(
            string projectRoot,
            string unityVersion,
            DateTime initializedUtc)
        {
            var projectId = Guid.NewGuid().ToString("D");
            return new UnityResDBExternalProjectConfiguration(
                projectId,
                UnityResDBExternalControlProtocol.ComputeInstanceId(projectRoot, projectId),
                UnityResDBExternalControlProtocol.PackageVersion,
                unityVersion,
                UnityResDBProtocol.FormatCreatedUtc(initializedUtc),
                UnityResDBExternalControlProtocol.DefaultRoots,
                UnityResDBExternalControlProtocol.DefaultExcludes,
                UnityResDBExternalControlProtocol.RequiredProviders,
                UnityResDBExternalControlProtocol.LimitsProfile,
                UnityResDBExternalControlProtocol.LegacyConfigurationSchema);
        }

        public static UnityResDBExternalProjectConfiguration CreateFormal(
            string projectId,
            string instanceId,
            string settingsHash,
            IEnumerable<string> roots,
            IEnumerable<string> excludes,
            string unityVersion,
            DateTime initializedUtc,
            bool captureEnabled)
        {
            return new UnityResDBExternalProjectConfiguration(
                projectId,
                instanceId,
                UnityResDBExternalControlProtocol.PackageVersion,
                unityVersion,
                UnityResDBProtocol.FormatCreatedUtc(initializedUtc),
                roots,
                excludes,
                UnityResDBExternalControlProtocol.RequiredProviders,
                UnityResDBExternalControlProtocol.LimitsProfile,
                UnityResDBExternalControlProtocol.ConfigurationSchema,
                UnityResDBExternalControlProtocol.InstanceRuleVersion,
                settingsHash,
                captureEnabled);
        }

        public byte[] ToCanonicalBytes()
        {
            if (!IsFormalBinding)
            {
                return UnityResDBJson.Serialize(
                    UnityResDBJson.Object(
                        UnityResDBJson.Member("config_schema", ConfigSchema),
                        UnityResDBJson.Member("excludes", UnityResDBJson.Array(Excludes)),
                        UnityResDBJson.Member("initialized_utc", InitializedUtc),
                        UnityResDBJson.Member("instance_id", InstanceId),
                        UnityResDBJson.Member("limits_profile", LimitsProfile),
                        UnityResDBJson.Member("package_version", PackageVersion),
                        UnityResDBJson.Member("project_id", ProjectId),
                        UnityResDBJson.Member("providers", UnityResDBJson.Array(Providers)),
                        UnityResDBJson.Member("roots", UnityResDBJson.Array(Roots)),
                        UnityResDBJson.Member("unity_version", UnityVersion)),
                    appendLf: true);
            }

            return UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member("capture_enabled", CaptureEnabled.Value),
                    UnityResDBJson.Member("config_schema", ConfigSchema),
                    UnityResDBJson.Member("excludes", UnityResDBJson.Array(Excludes)),
                    UnityResDBJson.Member("initialized_utc", InitializedUtc),
                    UnityResDBJson.Member("instance_id", InstanceId),
                    UnityResDBJson.Member("instance_rule_version", InstanceRuleVersion),
                    UnityResDBJson.Member("limits_profile", LimitsProfile),
                    UnityResDBJson.Member("package_version", PackageVersion),
                    UnityResDBJson.Member("project_id", ProjectId),
                    UnityResDBJson.Member("providers", UnityResDBJson.Array(Providers)),
                    UnityResDBJson.Member("roots", UnityResDBJson.Array(Roots)),
                    UnityResDBJson.Member("settings_hash", SettingsHash),
                    UnityResDBJson.Member("unity_version", UnityVersion)),
                appendLf: true);
        }

        public byte[] ToCompatibilityProjectionBytes()
        {
            if (!IsFormalBinding)
            {
                throw new InvalidOperationException(
                    "Legacy project configuration has no v2 compatibility projection.");
            }
            return UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member(
                        "config_schema",
                        UnityResDBExternalControlProtocol.ConfigurationCompatibilitySchema),
                    UnityResDBJson.Member("excludes", UnityResDBJson.Array(Excludes)),
                    UnityResDBJson.Member("instance_id", InstanceId),
                    UnityResDBJson.Member("instance_rule_version", InstanceRuleVersion),
                    UnityResDBJson.Member("limits_profile", LimitsProfile),
                    UnityResDBJson.Member("package_version", PackageVersion),
                    UnityResDBJson.Member("project_id", ProjectId),
                    UnityResDBJson.Member("providers", UnityResDBJson.Array(Providers)),
                    UnityResDBJson.Member("roots", UnityResDBJson.Array(Roots)),
                    UnityResDBJson.Member("settings_hash", SettingsHash),
                    UnityResDBJson.Member("unity_version", UnityVersion)),
                appendLf: true);
        }

        public static UnityResDBExternalProjectConfiguration ParseCanonical(byte[] bytes)
        {
            const string context = "external_project_configuration";
            var root = UnityResDBProtocol.ParseCanonicalObject(bytes, context);
            var schema = UnityResDBJson.RequireString(root, "config_schema", context);
            if (string.Equals(
                    schema,
                    UnityResDBExternalControlProtocol.LegacyConfigurationSchema,
                    StringComparison.Ordinal))
            {
                UnityResDBJson.RequireExactMembers(
                    root, context, "config_schema", "excludes", "initialized_utc",
                    "instance_id", "limits_profile", "package_version", "project_id",
                    "providers", "roots", "unity_version");
                return CreateParsed(root, context, schema, null, null, null);
            }

            UnityResDBJson.RequireExactMembers(
                root, context, "capture_enabled", "config_schema", "excludes",
                "initialized_utc", "instance_id", "instance_rule_version",
                "limits_profile", "package_version", "project_id", "providers",
                "roots", "settings_hash", "unity_version");
            UnityResDBProtocol.RequireConstant(
                root,
                "config_schema",
                UnityResDBExternalControlProtocol.ConfigurationSchema,
                context);
            return CreateParsed(
                root,
                context,
                schema,
                UnityResDBJson.RequireString(root, "instance_rule_version", context),
                UnityResDBProtocol.RequireSha256(root, "settings_hash", context),
                UnityResDBJson.RequireBoolean(root, "capture_enabled", context));
        }

        public UnityResDBExternalProjectConfiguration WithCaptureEnabled(bool captureEnabled)
        {
            if (!IsFormalBinding)
            {
                throw new InvalidOperationException(
                    "Legacy project configuration cannot change formal capture enablement.");
            }
            return new UnityResDBExternalProjectConfiguration(
                ProjectId, InstanceId, PackageVersion, UnityVersion, InitializedUtc,
                Roots, Excludes, Providers, LimitsProfile, ConfigSchema,
                InstanceRuleVersion, SettingsHash, captureEnabled);
        }

        public bool MatchesProject(string projectRoot, string unityVersion)
        {
            var expectedInstance = IsFormalBinding
                ? UnityResDBExternalControlProtocol.ComputeBindingInstanceId(projectRoot, ProjectId)
                : UnityResDBExternalControlProtocol.ComputeInstanceId(projectRoot, ProjectId);
            return string.Equals(InstanceId, expectedInstance, StringComparison.Ordinal) &&
                string.Equals(
                    PackageVersion,
                    UnityResDBExternalControlProtocol.PackageVersion,
                    StringComparison.Ordinal) &&
                string.Equals(UnityVersion, unityVersion, StringComparison.Ordinal);
        }

        public bool MatchesSettings(
            string projectId,
            string instanceId,
            string settingsHash,
            IEnumerable<string> roots,
            IEnumerable<string> excludes)
        {
            return IsFormalBinding &&
                string.Equals(ProjectId, projectId, StringComparison.Ordinal) &&
                string.Equals(InstanceId, instanceId, StringComparison.Ordinal) &&
                string.Equals(SettingsHash, settingsHash, StringComparison.Ordinal) &&
                Roots.SequenceEqual(roots ?? Array.Empty<string>()) &&
                Excludes.SequenceEqual(excludes ?? Array.Empty<string>());
        }

        private static UnityResDBExternalProjectConfiguration CreateParsed(
            IDictionary<string, object> root,
            string context,
            string schema,
            string instanceRuleVersion,
            string settingsHash,
            bool? captureEnabled)
        {
            return new UnityResDBExternalProjectConfiguration(
                UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
                UnityResDBProtocol.RequireSha256(root, "instance_id", context),
                UnityResDBJson.RequireString(root, "package_version", context),
                UnityResDBJson.RequireString(root, "unity_version", context),
                UnityResDBJson.RequireString(root, "initialized_utc", context),
                UnityResDBProtocol.RequireSortedStrings(
                    root, "roots", context, UnityResDBExternalControlProtocol.RequireLogicalRoot),
                UnityResDBProtocol.RequireSortedStrings(
                    root, "excludes", context, UnityResDBExternalControlProtocol.RequireExcludeRule),
                UnityResDBProtocol.RequireSortedStrings(
                    root, "providers", context, RequireProviderName),
                UnityResDBJson.RequireString(root, "limits_profile", context),
                schema,
                instanceRuleVersion,
                settingsHash,
                captureEnabled);
        }

        private void ValidateFixedContract()
        {
            var isLegacy = string.Equals(
                ConfigSchema,
                UnityResDBExternalControlProtocol.LegacyConfigurationSchema,
                StringComparison.Ordinal);
            if (!isLegacy && !IsFormalBinding)
            {
                throw new InvalidDataException("External project configuration schema is unknown.");
            }
            if (isLegacy)
            {
                if (InstanceRuleVersion != null || SettingsHash != null || CaptureEnabled.HasValue)
                {
                    throw new InvalidDataException(
                        "Legacy external project configuration contains v2 binding fields.");
                }
            }
            else if (!string.Equals(
                         InstanceRuleVersion,
                         UnityResDBExternalControlProtocol.InstanceRuleVersion,
                         StringComparison.Ordinal) ||
                     SettingsHash == null || !CaptureEnabled.HasValue)
            {
                throw new InvalidDataException(
                    "External project configuration has an invalid v2 binding contract.");
            }

            if (!string.Equals(
                    PackageVersion,
                    UnityResDBExternalControlProtocol.PackageVersion,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    LimitsProfile,
                    UnityResDBExternalControlProtocol.LimitsProfile,
                    StringComparison.Ordinal) ||
                Roots.Count == 0 ||
                !Providers.SequenceEqual(UnityResDBExternalControlProtocol.RequiredProviders))
            {
                throw new InvalidDataException(
                    "External project configuration is incompatible with this preview contract.");
            }
            UnityResDBCoverageExclusion.RequireRulesWithinRoots(
                Excludes,
                Roots,
                "external project configuration excludes");
        }

        private static IReadOnlyList<string> FreezeAndValidate(
            IEnumerable<string> values,
            string context,
            Action<string, string> validate)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            var result = values
                .Select(value => UnityResDBProtocol.Normalize(value, context))
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            for (var index = 0; index < result.Length; index++)
            {
                validate(result[index], context + "[" + index.ToString(CultureInfo.InvariantCulture) + "]");
                if (index > 0 && string.Equals(result[index - 1], result[index], StringComparison.Ordinal))
                {
                    throw new InvalidDataException(context + " must be duplicate-free.");
                }
            }

            return new ReadOnlyCollection<string>(result);
        }

        private static void RequireProviderName(string value, string context)
        {
            value = UnityResDBProtocol.Normalize(value, context);
            if (value.Length == 0 || value.Length > 128 ||
                value.Any(character =>
                    (character < 'a' || character > 'z') &&
                    (character < '0' || character > '9') &&
                    character != '_'))
            {
                throw new InvalidDataException(context + " is not a canonical Provider name.");
            }
        }
    }

    internal sealed class UnityResDBExternalEditorSession
    {
        public UnityResDBExternalEditorSession(
            string configurationHash,
            long editorProcessId,
            long editorProcessStartUnixMilliseconds,
            string instanceId,
            string packageVersion,
            string projectId,
            long sequence,
            string sessionId,
            string state,
            string updatedUtc)
        {
            ConfigurationHash = UnityResDBProtocol.RequireSha256(
                configurationHash,
                nameof(configurationHash));
            EditorProcessId = UnityResDBExternalControlProtocol.RequireSafeCount(
                editorProcessId,
                nameof(editorProcessId));
            EditorProcessStartUnixMilliseconds =
                UnityResDBExternalControlProtocol.RequireSafeCount(
                    editorProcessStartUnixMilliseconds,
                    nameof(editorProcessStartUnixMilliseconds));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            PackageVersion = UnityResDBProtocol.RequireVersion(
                packageVersion,
                nameof(packageVersion));
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            Sequence = UnityResDBExternalControlProtocol.RequireSafeCount(sequence, nameof(sequence));
            SessionId = UnityResDBProtocol.RequireUuidV4(sessionId, nameof(sessionId));
            State = UnityResDBProtocol.Normalize(state, nameof(state));
            UpdatedUtc = UnityResDBProtocol.RequireCreatedUtc(updatedUtc, nameof(updatedUtc));
            if (EditorProcessId == 0 || EditorProcessStartUnixMilliseconds == 0 ||
                !string.Equals(
                    PackageVersion,
                    UnityResDBExternalControlProtocol.PackageVersion,
                    StringComparison.Ordinal) ||
                (State != "open" && State != "closing"))
            {
                throw new InvalidDataException("External Editor session is inconsistent.");
            }
        }

        public string ConfigurationHash { get; }

        public long EditorProcessId { get; }

        public long EditorProcessStartUnixMilliseconds { get; }

        public string InstanceId { get; }

        public string PackageVersion { get; }

        public string ProjectId { get; }

        public long Sequence { get; }

        public string SessionId { get; }

        public string State { get; }

        public string UpdatedUtc { get; }

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member("config_hash", ConfigurationHash),
                    UnityResDBJson.Member("editor_process_id", EditorProcessId),
                    UnityResDBJson.Member(
                        "editor_process_start_unix_ms",
                        EditorProcessStartUnixMilliseconds),
                    UnityResDBJson.Member("instance_id", InstanceId),
                    UnityResDBJson.Member("package_version", PackageVersion),
                    UnityResDBJson.Member("project_id", ProjectId),
                    UnityResDBJson.Member("sequence", Sequence),
                    UnityResDBJson.Member("session_id", SessionId),
                    UnityResDBJson.Member(
                        "session_schema",
                        UnityResDBExternalControlProtocol.EditorSessionSchema),
                    UnityResDBJson.Member("state", State),
                    UnityResDBJson.Member("updated_utc", UpdatedUtc)),
                appendLf: true);
        }

        public static UnityResDBExternalEditorSession ParseCanonical(byte[] bytes)
        {
            const string context = "external_editor_session";
            var root = UnityResDBProtocol.ParseCanonicalObject(bytes, context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "config_hash",
                "editor_process_id",
                "editor_process_start_unix_ms",
                "instance_id",
                "package_version",
                "project_id",
                "sequence",
                "session_id",
                "session_schema",
                "state",
                "updated_utc");
            UnityResDBProtocol.RequireConstant(
                root,
                "session_schema",
                UnityResDBExternalControlProtocol.EditorSessionSchema,
                context);
            return new UnityResDBExternalEditorSession(
                UnityResDBProtocol.RequireSha256(root, "config_hash", context),
                UnityResDBProtocol.RequireSafeInteger(root, "editor_process_id", context),
                UnityResDBProtocol.RequireSafeInteger(
                    root,
                    "editor_process_start_unix_ms",
                    context),
                UnityResDBProtocol.RequireSha256(root, "instance_id", context),
                UnityResDBJson.RequireString(root, "package_version", context),
                UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
                UnityResDBProtocol.RequireSafeInteger(root, "sequence", context),
                UnityResDBProtocol.RequireUuidV4(root, "session_id", context),
                UnityResDBJson.RequireString(root, "state", context),
                UnityResDBJson.RequireString(root, "updated_utc", context));
        }

        public bool Matches(UnityResDBExternalProjectConfiguration configuration)
        {
            return configuration != null &&
                string.Equals(ProjectId, configuration.ProjectId, StringComparison.Ordinal) &&
                string.Equals(InstanceId, configuration.InstanceId, StringComparison.Ordinal) &&
                string.Equals(
                    ConfigurationHash,
                    configuration.ConfigurationHash,
                    StringComparison.Ordinal) &&
                string.Equals(PackageVersion, configuration.PackageVersion, StringComparison.Ordinal);
        }
    }

    internal enum UnityResDBExternalCommandKind
    {
        FastFullRebuild,
        FullIndex,
        IncrementalIndex,
        Pause,
        Resume,
        Cancel
    }

    internal enum UnityResDBExternalCommandSlot
    {
        Index,
        RunControl,
        Cancel
    }

    internal sealed class UnityResDBExternalCommand
    {
        public UnityResDBExternalCommand(
            string commandId,
            UnityResDBExternalCommandKind kind,
            string createdUtc,
            string projectId,
            string instanceId,
            string configurationHash,
            string packageVersion,
            string authority,
            long stopBudgetMilliseconds = 0)
        {
            CommandId = UnityResDBProtocol.RequireUuidV4(commandId, nameof(commandId));
            Kind = kind;
            CreatedUtc = UnityResDBProtocol.RequireCreatedUtc(createdUtc, nameof(createdUtc));
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            ConfigurationHash = UnityResDBProtocol.RequireSha256(
                configurationHash,
                nameof(configurationHash));
            PackageVersion = UnityResDBProtocol.RequireVersion(
                packageVersion,
                nameof(packageVersion));
            Authority = UnityResDBProtocol.Normalize(authority, nameof(authority));
            if (stopBudgetMilliseconds < 0 || stopBudgetMilliseconds > int.MaxValue)
            {
                throw new InvalidDataException(
                    "stop_budget_milliseconds is outside the finite supported range.");
            }
            var fullRebuild = kind == UnityResDBExternalCommandKind.FastFullRebuild;
            if (fullRebuild != (stopBudgetMilliseconds > 0))
            {
                throw new InvalidDataException(fullRebuild
                    ? "Full Rebuild requires an explicit finite stop budget in milliseconds."
                    : "Only Full Rebuild commands may carry a stop budget.");
            }
            StopBudgetMilliseconds = stopBudgetMilliseconds;
            if (!string.Equals(
                    PackageVersion,
                    UnityResDBExternalControlProtocol.PackageVersion,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    Authority,
                    UnityResDBExternalControlProtocol.CommandAuthority,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException("Editor command authority or package version is invalid.");
            }
        }

        public string CommandId { get; }

        public UnityResDBExternalCommandKind Kind { get; }

        public string CreatedUtc { get; }

        public string ProjectId { get; }

        public string InstanceId { get; }

        public string ConfigurationHash { get; }

        public string PackageVersion { get; }

        public string Authority { get; }

        public long StopBudgetMilliseconds { get; }

        public UnityResDBExternalCommandSlot Slot => GetSlot(Kind);

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member("authority", Authority),
                    UnityResDBJson.Member("command", KindToString(Kind)),
                    UnityResDBJson.Member("command_id", CommandId),
                    UnityResDBJson.Member("command_schema", UnityResDBExternalControlProtocol.CommandSchema),
                    UnityResDBJson.Member("config_hash", ConfigurationHash),
                    UnityResDBJson.Member("created_utc", CreatedUtc),
                    UnityResDBJson.Member("instance_id", InstanceId),
                    UnityResDBJson.Member("package_version", PackageVersion),
                    UnityResDBJson.Member("project_id", ProjectId),
                    UnityResDBJson.Member("stop_budget_milliseconds", StopBudgetMilliseconds)),
                appendLf: true);
        }

        public static UnityResDBExternalCommand ParseCanonical(byte[] bytes)
        {
            const string context = "external_editor_command";
            var root = UnityResDBProtocol.ParseCanonicalObject(bytes, context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "authority",
                "command",
                "command_id",
                "command_schema",
                "config_hash",
                "created_utc",
                "instance_id",
                "package_version",
                "project_id",
                "stop_budget_milliseconds");
            UnityResDBProtocol.RequireConstant(
                root,
                "command_schema",
                UnityResDBExternalControlProtocol.CommandSchema,
                context);
            return new UnityResDBExternalCommand(
                UnityResDBProtocol.RequireUuidV4(root, "command_id", context),
                ParseKind(UnityResDBJson.RequireString(root, "command", context)),
                UnityResDBJson.RequireString(root, "created_utc", context),
                UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
                UnityResDBProtocol.RequireSha256(root, "instance_id", context),
                UnityResDBProtocol.RequireSha256(root, "config_hash", context),
                UnityResDBJson.RequireString(root, "package_version", context),
                UnityResDBJson.RequireString(root, "authority", context),
                UnityResDBProtocol.RequireSafeInteger(
                    root,
                    "stop_budget_milliseconds",
                    context));
        }

        public bool Matches(UnityResDBExternalProjectConfiguration configuration)
        {
            return configuration != null &&
                string.Equals(ProjectId, configuration.ProjectId, StringComparison.Ordinal) &&
                string.Equals(InstanceId, configuration.InstanceId, StringComparison.Ordinal) &&
                string.Equals(
                    ConfigurationHash,
                    configuration.ConfigurationHash,
                    StringComparison.Ordinal) &&
                string.Equals(PackageVersion, configuration.PackageVersion, StringComparison.Ordinal);
        }

        public static UnityResDBExternalCommandSlot GetSlot(UnityResDBExternalCommandKind kind)
        {
            switch (kind)
            {
                case UnityResDBExternalCommandKind.FullIndex:
                case UnityResDBExternalCommandKind.FastFullRebuild:
                case UnityResDBExternalCommandKind.IncrementalIndex:
                    return UnityResDBExternalCommandSlot.Index;
                case UnityResDBExternalCommandKind.Pause:
                case UnityResDBExternalCommandKind.Resume:
                    return UnityResDBExternalCommandSlot.RunControl;
                case UnityResDBExternalCommandKind.Cancel:
                    return UnityResDBExternalCommandSlot.Cancel;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static string KindToString(UnityResDBExternalCommandKind kind)
        {
            switch (kind)
            {
                case UnityResDBExternalCommandKind.FastFullRebuild: return "full_rebuild_v2";
                case UnityResDBExternalCommandKind.FullIndex: return "full_index";
                case UnityResDBExternalCommandKind.IncrementalIndex: return "incremental_index";
                case UnityResDBExternalCommandKind.Pause: return "pause";
                case UnityResDBExternalCommandKind.Resume: return "resume";
                case UnityResDBExternalCommandKind.Cancel: return "cancel";
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        internal static UnityResDBExternalCommandKind ParseKind(string value)
        {
            switch (value)
            {
                case "fast_full_rebuild_v1":
                case "full_rebuild_v1": return UnityResDBExternalCommandKind.FastFullRebuild;
                case "full_rebuild_v2": return UnityResDBExternalCommandKind.FastFullRebuild;
                case "full_index": return UnityResDBExternalCommandKind.FullIndex;
                case "incremental_index": return UnityResDBExternalCommandKind.IncrementalIndex;
                case "pause": return UnityResDBExternalCommandKind.Pause;
                case "resume": return UnityResDBExternalCommandKind.Resume;
                case "cancel": return UnityResDBExternalCommandKind.Cancel;
                default: throw new InvalidDataException("Unsupported external editor command.");
            }
        }
    }

    internal sealed class UnityResDBExternalCommandAck
    {
        public UnityResDBExternalCommandAck(
            string command,
            string commandId,
            string completedUtc,
            string configurationHash,
            string disposition,
            string errorCode,
            string errorMessage,
            string instanceId,
            string packageVersion,
            string projectId)
        {
            Command = UnityResDBProtocol.Normalize(command, nameof(command));
            CommandId = UnityResDBProtocol.RequireUuidV4(commandId, nameof(commandId));
            CompletedUtc = UnityResDBProtocol.RequireCreatedUtc(completedUtc, nameof(completedUtc));
            ConfigurationHash = UnityResDBProtocol.RequireSha256(
                configurationHash,
                nameof(configurationHash));
            Disposition = UnityResDBProtocol.Normalize(disposition, nameof(disposition));
            ErrorCode = UnityResDBProtocol.Normalize(errorCode, nameof(errorCode));
            ErrorMessage = UnityResDBProtocol.Normalize(errorMessage, nameof(errorMessage));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            PackageVersion = UnityResDBProtocol.RequireVersion(packageVersion, nameof(packageVersion));
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            if (Disposition != "published" && Disposition != "completed" &&
                Disposition != "cancelled" && Disposition != "failed" &&
                Disposition != "rejected" && Disposition != "blocked")
            {
                throw new InvalidDataException("External command acknowledgement disposition is invalid.");
            }
            _ = UnityResDBExternalCommand.ParseKind(Command);
        }

        public string Command { get; }
        public string CommandId { get; }
        public string CompletedUtc { get; }
        public string ConfigurationHash { get; }
        public string Disposition { get; }
        public string ErrorCode { get; }
        public string ErrorMessage { get; }
        public string InstanceId { get; }
        public string PackageVersion { get; }
        public string ProjectId { get; }
        public UnityResDBExternalCommandSlot Slot =>
            UnityResDBExternalCommand.GetSlot(UnityResDBExternalCommand.ParseKind(Command));

        public UnityResDBCommandSlotIdentity Identity => new UnityResDBCommandSlotIdentity(
            ProjectId,
            InstanceId,
            ConfigurationHash,
            PackageVersion);

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member("ack_schema", UnityResDBExternalControlProtocol.AckSchema),
                    UnityResDBJson.Member("command", Command),
                    UnityResDBJson.Member("command_id", CommandId),
                    UnityResDBJson.Member("completed_utc", CompletedUtc),
                    UnityResDBJson.Member("config_hash", ConfigurationHash),
                    UnityResDBJson.Member("disposition", Disposition),
                    UnityResDBJson.Member("error_code", ErrorCode),
                    UnityResDBJson.Member("error_message", ErrorMessage),
                    UnityResDBJson.Member("instance_id", InstanceId),
                    UnityResDBJson.Member("package_version", PackageVersion),
                    UnityResDBJson.Member("project_id", ProjectId)),
                appendLf: true);
        }

        public static UnityResDBExternalCommandAck ParseCanonical(byte[] bytes)
        {
            const string context = "external_command_ack";
            var root = UnityResDBProtocol.ParseCanonicalObject(bytes, context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "ack_schema", "command", "command_id", "completed_utc", "config_hash",
                "disposition", "error_code", "error_message", "instance_id",
                "package_version", "project_id");
            UnityResDBProtocol.RequireConstant(
                root,
                "ack_schema",
                UnityResDBExternalControlProtocol.AckSchema,
                context);
            return new UnityResDBExternalCommandAck(
                UnityResDBJson.RequireString(root, "command", context),
                UnityResDBProtocol.RequireUuidV4(root, "command_id", context),
                UnityResDBJson.RequireString(root, "completed_utc", context),
                UnityResDBProtocol.RequireSha256(root, "config_hash", context),
                UnityResDBJson.RequireString(root, "disposition", context),
                UnityResDBJson.RequireString(root, "error_code", context),
                UnityResDBJson.RequireString(root, "error_message", context),
                UnityResDBProtocol.RequireSha256(root, "instance_id", context),
                UnityResDBJson.RequireString(root, "package_version", context),
                UnityResDBProtocol.RequireUuidV4(root, "project_id", context));
        }
    }

    internal sealed class UnityResDBExternalServiceStatus
    {
        private static readonly HashSet<string> ServiceStates = new HashSet<string>(
            new[] { "stopped", "idle", "running", "draining", "failed" },
            StringComparer.Ordinal);
        private static readonly HashSet<string> WorkerPhases = new HashSet<string>(
            new[]
            {
                "none", "recovering", "reconciling", "validating_manifest",
                "building_candidate", "publishing", "complete", "cancelled", "failed"
            },
            StringComparer.Ordinal);

        public UnityResDBExternalServiceStatus(
            string projectId,
            string instanceId,
            string configurationHash,
            string packageVersion,
            string serviceState,
            string workerPhase,
            string activeGeneration,
            bool firstFullComplete,
            bool paused,
            bool dirty,
            long processedRecords,
            long totalRecords,
            long assetCount,
            long edgeCount,
            long elapsedMilliseconds,
            long cpuMilliseconds,
            long workingSetBytes,
            long databaseBytes,
            string lastError,
            string updatedUtc,
            string statusSchema = UnityResDBExternalControlProtocol.StatusSchema,
            string coveragePolicy = null,
            int conflictedMetaSkippedCount = 0,
            string[] conflictedMetaPaths = null,
            bool conflictedMetaPathsTruncated = false,
            string unityUpdateState = null,
            long? unityObservedWatermark = null,
            long? unityAppliedWatermark = null,
            string commandId = null,
            string command = null,
            string commandPublication = null,
            string commandCompletion = null,
            string commandGeneration = null)
        {
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            ConfigurationHash = UnityResDBProtocol.RequireSha256(
                configurationHash,
                nameof(configurationHash));
            PackageVersion = UnityResDBProtocol.RequireVersion(
                packageVersion,
                nameof(packageVersion));
            ServiceState = UnityResDBProtocol.Normalize(serviceState, nameof(serviceState));
            WorkerPhase = UnityResDBProtocol.Normalize(workerPhase, nameof(workerPhase));
            ActiveGeneration = UnityResDBExternalControlProtocol.RequireOptionalGeneration(
                activeGeneration,
                nameof(activeGeneration));
            FirstFullComplete = firstFullComplete;
            Paused = paused;
            Dirty = dirty;
            ProcessedRecords = UnityResDBExternalControlProtocol.RequireSafeCount(
                processedRecords,
                nameof(processedRecords));
            TotalRecords = UnityResDBExternalControlProtocol.RequireSafeCount(
                totalRecords,
                nameof(totalRecords));
            AssetCount = UnityResDBExternalControlProtocol.RequireSafeCount(
                assetCount,
                nameof(assetCount));
            EdgeCount = UnityResDBExternalControlProtocol.RequireSafeCount(edgeCount, nameof(edgeCount));
            ElapsedMilliseconds = UnityResDBExternalControlProtocol.RequireSafeCount(
                elapsedMilliseconds,
                nameof(elapsedMilliseconds));
            CpuMilliseconds = UnityResDBExternalControlProtocol.RequireSafeCount(
                cpuMilliseconds,
                nameof(cpuMilliseconds));
            WorkingSetBytes = UnityResDBExternalControlProtocol.RequireSafeCount(
                workingSetBytes,
                nameof(workingSetBytes));
            DatabaseBytes = UnityResDBExternalControlProtocol.RequireSafeCount(
                databaseBytes,
                nameof(databaseBytes));
            LastError = UnityResDBProtocol.Normalize(lastError, nameof(lastError));
            UpdatedUtc = UnityResDBProtocol.RequireCreatedUtc(updatedUtc, nameof(updatedUtc));
            StatusSchema = UnityResDBProtocol.Normalize(statusSchema, nameof(statusSchema));
            CoveragePolicy = coveragePolicy == null
                ? null
                : UnityResDBProtocol.Normalize(coveragePolicy, nameof(coveragePolicy));
            ConflictedMetaSkippedCount = conflictedMetaSkippedCount;
            ConflictedMetaPaths = conflictedMetaPaths ?? new string[0];
            ConflictedMetaPathsTruncated = conflictedMetaPathsTruncated;
            UnityUpdateState = unityUpdateState == null
                ? null
                : UnityResDBProtocol.Normalize(unityUpdateState, nameof(unityUpdateState));
            UnityObservedWatermark = unityObservedWatermark;
            UnityAppliedWatermark = unityAppliedWatermark;
            CommandId = commandId == null
                ? null
                : UnityResDBProtocol.Normalize(commandId, nameof(commandId));
            Command = command == null
                ? null
                : UnityResDBProtocol.Normalize(command, nameof(command));
            CommandPublication = commandPublication == null
                ? null
                : UnityResDBProtocol.Normalize(commandPublication, nameof(commandPublication));
            CommandCompletion = commandCompletion == null
                ? null
                : UnityResDBProtocol.Normalize(commandCompletion, nameof(commandCompletion));
            CommandGeneration = commandGeneration == null
                ? null
                : UnityResDBProtocol.Normalize(commandGeneration, nameof(commandGeneration));
            Validate();
        }

        public string ProjectId { get; }
        public string InstanceId { get; }
        public string ConfigurationHash { get; }
        public string PackageVersion { get; }
        public string ServiceState { get; }
        public string WorkerPhase { get; }
        public string ActiveGeneration { get; }
        public bool FirstFullComplete { get; }
        public bool Paused { get; }
        public bool Dirty { get; }
        public long ProcessedRecords { get; }
        public long TotalRecords { get; }
        public long AssetCount { get; }
        public long EdgeCount { get; }
        public long ElapsedMilliseconds { get; }
        public long CpuMilliseconds { get; }
        public long WorkingSetBytes { get; }
        public long DatabaseBytes { get; }
        public string LastError { get; }
        public string UpdatedUtc { get; }
        public string StatusSchema { get; }
        public string CoveragePolicy { get; }
        public int ConflictedMetaSkippedCount { get; }
        public string[] ConflictedMetaPaths { get; }
        public bool ConflictedMetaPathsTruncated { get; }
        public string UnityUpdateState { get; }
        public long? UnityObservedWatermark { get; }
        public long? UnityAppliedWatermark { get; }
        public string CommandId { get; }
        public string Command { get; }
        public string CommandPublication { get; }
        public string CommandCompletion { get; }
        public string CommandGeneration { get; }

        public bool HasPublishedCommandCompletionFailure =>
            UnityResDBPublishedCommandRecovery.IsRequired(
                StatusSchema,
                CommandId,
                CommandPublication,
                CommandCompletion,
                CommandGeneration);

        public byte[] ToCanonicalBytes()
        {
            if (StatusSchema == UnityResDBExternalControlProtocol.StatusSchemaV3)
            {
                return UnityResDBJson.Serialize(
                    UnityResDBJson.Object(
                        UnityResDBJson.Member("active_generation", ActiveGeneration),
                        UnityResDBJson.Member("asset_count", AssetCount),
                        UnityResDBJson.Member("command", Command),
                        UnityResDBJson.Member("command_completion", CommandCompletion),
                        UnityResDBJson.Member("command_generation", CommandGeneration),
                        UnityResDBJson.Member("command_id", CommandId),
                        UnityResDBJson.Member("command_publication", CommandPublication),
                        UnityResDBJson.Member("config_hash", ConfigurationHash),
                        UnityResDBJson.Member("conflicted_meta_paths", ConflictedMetaPaths),
                        UnityResDBJson.Member(
                            "conflicted_meta_paths_truncated",
                            ConflictedMetaPathsTruncated),
                        UnityResDBJson.Member(
                            "conflicted_meta_skipped_count",
                            ConflictedMetaSkippedCount),
                        UnityResDBJson.Member("coverage_policy", CoveragePolicy),
                        UnityResDBJson.Member("cpu_ms", CpuMilliseconds),
                        UnityResDBJson.Member("database_bytes", DatabaseBytes),
                        UnityResDBJson.Member("dirty", Dirty),
                        UnityResDBJson.Member("edge_count", EdgeCount),
                        UnityResDBJson.Member("elapsed_ms", ElapsedMilliseconds),
                        UnityResDBJson.Member("first_full_complete", FirstFullComplete),
                        UnityResDBJson.Member("instance_id", InstanceId),
                        UnityResDBJson.Member("last_error", LastError),
                        UnityResDBJson.Member("package_version", PackageVersion),
                        UnityResDBJson.Member("paused", Paused),
                        UnityResDBJson.Member("processed_records", ProcessedRecords),
                        UnityResDBJson.Member("project_id", ProjectId),
                        UnityResDBJson.Member("service_state", ServiceState),
                        UnityResDBJson.Member("status_schema", StatusSchema),
                        UnityResDBJson.Member("total_records", TotalRecords),
                        UnityResDBJson.Member(
                            "unity_applied_watermark",
                            UnityAppliedWatermark.HasValue
                                ? (object)UnityAppliedWatermark.Value
                                : null),
                        UnityResDBJson.Member(
                            "unity_observed_watermark",
                            UnityObservedWatermark.HasValue
                                ? (object)UnityObservedWatermark.Value
                                : null),
                        UnityResDBJson.Member("unity_update_state", UnityUpdateState),
                        UnityResDBJson.Member("updated_utc", UpdatedUtc),
                        UnityResDBJson.Member("worker_phase", WorkerPhase),
                        UnityResDBJson.Member("working_set_bytes", WorkingSetBytes)),
                    appendLf: true);
            }
            if (StatusSchema == UnityResDBExternalControlProtocol.StatusSchemaV2)
            {
                return UnityResDBJson.Serialize(
                    UnityResDBJson.Object(
                        UnityResDBJson.Member("active_generation", ActiveGeneration),
                        UnityResDBJson.Member("asset_count", AssetCount),
                        UnityResDBJson.Member("config_hash", ConfigurationHash),
                        UnityResDBJson.Member("conflicted_meta_paths", ConflictedMetaPaths),
                        UnityResDBJson.Member(
                            "conflicted_meta_paths_truncated",
                            ConflictedMetaPathsTruncated),
                        UnityResDBJson.Member(
                            "conflicted_meta_skipped_count",
                            ConflictedMetaSkippedCount),
                        UnityResDBJson.Member("coverage_policy", CoveragePolicy),
                        UnityResDBJson.Member("cpu_ms", CpuMilliseconds),
                        UnityResDBJson.Member("database_bytes", DatabaseBytes),
                        UnityResDBJson.Member("dirty", Dirty),
                        UnityResDBJson.Member("edge_count", EdgeCount),
                        UnityResDBJson.Member("elapsed_ms", ElapsedMilliseconds),
                        UnityResDBJson.Member("first_full_complete", FirstFullComplete),
                        UnityResDBJson.Member("instance_id", InstanceId),
                        UnityResDBJson.Member("last_error", LastError),
                        UnityResDBJson.Member("package_version", PackageVersion),
                        UnityResDBJson.Member("paused", Paused),
                        UnityResDBJson.Member("processed_records", ProcessedRecords),
                        UnityResDBJson.Member("project_id", ProjectId),
                        UnityResDBJson.Member("service_state", ServiceState),
                        UnityResDBJson.Member("status_schema", StatusSchema),
                        UnityResDBJson.Member("total_records", TotalRecords),
                        UnityResDBJson.Member(
                            "unity_applied_watermark",
                            UnityAppliedWatermark.HasValue
                                ? (object)UnityAppliedWatermark.Value
                                : null),
                        UnityResDBJson.Member(
                            "unity_observed_watermark",
                            UnityObservedWatermark.HasValue
                                ? (object)UnityObservedWatermark.Value
                                : null),
                        UnityResDBJson.Member("unity_update_state", UnityUpdateState),
                        UnityResDBJson.Member("updated_utc", UpdatedUtc),
                        UnityResDBJson.Member("worker_phase", WorkerPhase),
                        UnityResDBJson.Member("working_set_bytes", WorkingSetBytes)),
                    appendLf: true);
            }

            return UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member("active_generation", ActiveGeneration),
                    UnityResDBJson.Member("asset_count", AssetCount),
                    UnityResDBJson.Member("config_hash", ConfigurationHash),
                    UnityResDBJson.Member("cpu_ms", CpuMilliseconds),
                    UnityResDBJson.Member("database_bytes", DatabaseBytes),
                    UnityResDBJson.Member("dirty", Dirty),
                    UnityResDBJson.Member("edge_count", EdgeCount),
                    UnityResDBJson.Member("elapsed_ms", ElapsedMilliseconds),
                    UnityResDBJson.Member("first_full_complete", FirstFullComplete),
                    UnityResDBJson.Member("instance_id", InstanceId),
                    UnityResDBJson.Member("last_error", LastError),
                    UnityResDBJson.Member("package_version", PackageVersion),
                    UnityResDBJson.Member("paused", Paused),
                    UnityResDBJson.Member("processed_records", ProcessedRecords),
                    UnityResDBJson.Member("project_id", ProjectId),
                    UnityResDBJson.Member("service_state", ServiceState),
                    UnityResDBJson.Member("status_schema", UnityResDBExternalControlProtocol.StatusSchema),
                    UnityResDBJson.Member("total_records", TotalRecords),
                    UnityResDBJson.Member("updated_utc", UpdatedUtc),
                    UnityResDBJson.Member("worker_phase", WorkerPhase),
                    UnityResDBJson.Member("working_set_bytes", WorkingSetBytes)),
                appendLf: true);
        }

        public static UnityResDBExternalServiceStatus ParseCanonical(byte[] bytes)
        {
            const string context = "external_project_service_status";
            var root = UnityResDBProtocol.ParseCanonicalObject(bytes, context);
            var statusSchema = UnityResDBJson.RequireString(root, "status_schema", context);
            if (statusSchema == UnityResDBExternalControlProtocol.StatusSchema)
            {
                UnityResDBJson.RequireExactMembers(
                    root,
                    context,
                    "active_generation",
                    "asset_count",
                    "config_hash",
                    "cpu_ms",
                    "database_bytes",
                    "dirty",
                    "edge_count",
                    "elapsed_ms",
                    "first_full_complete",
                    "instance_id",
                    "last_error",
                    "package_version",
                    "paused",
                    "processed_records",
                    "project_id",
                    "service_state",
                    "status_schema",
                    "total_records",
                    "updated_utc",
                    "worker_phase",
                    "working_set_bytes");
            }
            else if (statusSchema == UnityResDBExternalControlProtocol.StatusSchemaV2)
            {
                UnityResDBJson.RequireExactMembers(
                    root,
                    context,
                    "active_generation",
                    "asset_count",
                    "config_hash",
                    "conflicted_meta_paths",
                    "conflicted_meta_paths_truncated",
                    "conflicted_meta_skipped_count",
                    "coverage_policy",
                    "cpu_ms",
                    "database_bytes",
                    "dirty",
                    "edge_count",
                    "elapsed_ms",
                    "first_full_complete",
                    "instance_id",
                    "last_error",
                    "package_version",
                    "paused",
                    "processed_records",
                    "project_id",
                    "service_state",
                    "status_schema",
                    "total_records",
                    "unity_applied_watermark",
                    "unity_observed_watermark",
                    "unity_update_state",
                    "updated_utc",
                    "worker_phase",
                    "working_set_bytes");
            }
            else if (statusSchema == UnityResDBExternalControlProtocol.StatusSchemaV3)
            {
                UnityResDBJson.RequireExactMembers(
                    root,
                    context,
                    "active_generation",
                    "asset_count",
                    "command",
                    "command_completion",
                    "command_generation",
                    "command_id",
                    "command_publication",
                    "config_hash",
                    "conflicted_meta_paths",
                    "conflicted_meta_paths_truncated",
                    "conflicted_meta_skipped_count",
                    "coverage_policy",
                    "cpu_ms",
                    "database_bytes",
                    "dirty",
                    "edge_count",
                    "elapsed_ms",
                    "first_full_complete",
                    "instance_id",
                    "last_error",
                    "package_version",
                    "paused",
                    "processed_records",
                    "project_id",
                    "service_state",
                    "status_schema",
                    "total_records",
                    "unity_applied_watermark",
                    "unity_observed_watermark",
                    "unity_update_state",
                    "updated_utc",
                    "worker_phase",
                    "working_set_bytes");
            }
            else
            {
                throw new InvalidDataException(
                    "External Project Service status schema is unsupported.");
            }

            var extended = statusSchema == UnityResDBExternalControlProtocol.StatusSchemaV2 ||
                statusSchema == UnityResDBExternalControlProtocol.StatusSchemaV3;
            var conflictCount = extended
                ? checked((int)UnityResDBProtocol.RequireSafeInteger(
                    root, "conflicted_meta_skipped_count", context))
                : 0;
            var conflictPaths = extended
                ? UnityResDBJson.RequireStringArray(root, "conflicted_meta_paths", context)
                : new string[0];
            var conflictPathsTruncated = extended &&
                UnityResDBJson.RequireBoolean(
                    root, "conflicted_meta_paths_truncated", context);
            var unityObservedWatermark = extended
                ? RequireOptionalWatermark(root, "unity_observed_watermark", context)
                : null;
            var unityAppliedWatermark = extended
                ? RequireOptionalWatermark(root, "unity_applied_watermark", context)
                : null;
            return new UnityResDBExternalServiceStatus(
                UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
                UnityResDBProtocol.RequireSha256(root, "instance_id", context),
                UnityResDBProtocol.RequireSha256(root, "config_hash", context),
                UnityResDBJson.RequireString(root, "package_version", context),
                UnityResDBJson.RequireString(root, "service_state", context),
                UnityResDBJson.RequireString(root, "worker_phase", context),
                UnityResDBJson.RequireString(root, "active_generation", context),
                UnityResDBJson.RequireBoolean(root, "first_full_complete", context),
                UnityResDBJson.RequireBoolean(root, "paused", context),
                UnityResDBJson.RequireBoolean(root, "dirty", context),
                UnityResDBProtocol.RequireSafeInteger(root, "processed_records", context),
                UnityResDBProtocol.RequireSafeInteger(root, "total_records", context),
                UnityResDBProtocol.RequireSafeInteger(root, "asset_count", context),
                UnityResDBProtocol.RequireSafeInteger(root, "edge_count", context),
                UnityResDBProtocol.RequireSafeInteger(root, "elapsed_ms", context),
                UnityResDBProtocol.RequireSafeInteger(root, "cpu_ms", context),
                UnityResDBProtocol.RequireSafeInteger(root, "working_set_bytes", context),
                UnityResDBProtocol.RequireSafeInteger(root, "database_bytes", context),
                UnityResDBJson.RequireString(root, "last_error", context),
                UnityResDBJson.RequireString(root, "updated_utc", context),
                statusSchema,
                extended
                    ? UnityResDBJson.RequireString(root, "coverage_policy", context)
                    : null,
                conflictCount,
                conflictPaths,
                conflictPathsTruncated,
                extended
                    ? UnityResDBJson.RequireString(root, "unity_update_state", context)
                    : null,
                unityObservedWatermark,
                unityAppliedWatermark,
                statusSchema == UnityResDBExternalControlProtocol.StatusSchemaV3
                    ? UnityResDBJson.RequireString(root, "command_id", context)
                    : null,
                statusSchema == UnityResDBExternalControlProtocol.StatusSchemaV3
                    ? UnityResDBJson.RequireString(root, "command", context)
                    : null,
                statusSchema == UnityResDBExternalControlProtocol.StatusSchemaV3
                    ? UnityResDBJson.RequireString(root, "command_publication", context)
                    : null,
                statusSchema == UnityResDBExternalControlProtocol.StatusSchemaV3
                    ? UnityResDBJson.RequireString(root, "command_completion", context)
                    : null,
                statusSchema == UnityResDBExternalControlProtocol.StatusSchemaV3
                    ? UnityResDBJson.RequireString(root, "command_generation", context)
                    : null);
        }

        private static long? RequireOptionalWatermark(
            IDictionary<string, object> value,
            string name,
            string context)
        {
            if (UnityResDBJson.RequireMember(value, name, context) == null)
            {
                return null;
            }

            var result = UnityResDBJson.RequireInteger(value, name, context);
            if (result < 0 || result > 100000)
            {
                throw new InvalidDataException(context + "." + name + " is invalid.");
            }
            return result;
        }

        public bool Matches(UnityResDBExternalProjectConfiguration configuration)
        {
            return configuration != null &&
                string.Equals(ProjectId, configuration.ProjectId, StringComparison.Ordinal) &&
                string.Equals(InstanceId, configuration.InstanceId, StringComparison.Ordinal) &&
                string.Equals(
                    ConfigurationHash,
                    configuration.ConfigurationHash,
                    StringComparison.Ordinal) &&
                string.Equals(PackageVersion, configuration.PackageVersion, StringComparison.Ordinal);
        }

        private void Validate()
        {
            var v1 = string.Equals(
                StatusSchema,
                UnityResDBExternalControlProtocol.StatusSchema,
                StringComparison.Ordinal);
            var v2 = string.Equals(
                StatusSchema,
                UnityResDBExternalControlProtocol.StatusSchemaV2,
                StringComparison.Ordinal);
            var v3 = string.Equals(
                StatusSchema,
                UnityResDBExternalControlProtocol.StatusSchemaV3,
                StringComparison.Ordinal);
            if (!string.Equals(
                    PackageVersion,
                    UnityResDBExternalControlProtocol.PackageVersion,
                    StringComparison.Ordinal) ||
                (!v1 && !v2 && !v3) ||
                v1 && (!ServiceStates.Contains(ServiceState) ||
                    !WorkerPhases.Contains(WorkerPhase)) ||
                (v2 || v3) && (ServiceState != "stopped" && ServiceState != "idle" &&
                    ServiceState != "running" && ServiceState != "draining" &&
                    ServiceState != "failed" && ServiceState != "blocked" ||
                    WorkerPhase != "none" && WorkerPhase != "recovering" &&
                    WorkerPhase != "reconciling" && WorkerPhase != "validating_manifest" &&
                    WorkerPhase != "building_candidate" && WorkerPhase != "publishing" &&
                    WorkerPhase != "complete" && WorkerPhase != "cancelled" &&
                    WorkerPhase != "failed" && WorkerPhase != "blocked") ||
                ProcessedRecords > TotalRecords ||
                FirstFullComplete != (ActiveGeneration.Length != 0) ||
                LastError.Length > UnityResDBProtocol.MaxErrorLength ||
                v1 && (CoveragePolicy != null || ConflictedMetaSkippedCount != 0 ||
                    ConflictedMetaPaths.Length != 0 || ConflictedMetaPathsTruncated ||
                    UnityUpdateState != null || UnityObservedWatermark.HasValue ||
                    UnityAppliedWatermark.HasValue || CommandId != null || Command != null ||
                    CommandPublication != null || CommandCompletion != null ||
                    CommandGeneration != null) ||
                v2 && (!ValidateV2Fields() || CommandId != null || Command != null ||
                    CommandPublication != null || CommandCompletion != null ||
                    CommandGeneration != null) ||
                v3 && !ValidateV3Fields())
            {
                throw new InvalidDataException("External Project Service status is inconsistent.");
            }
        }

        private bool ValidateV2Fields()
        {
            if (CoveragePolicy != "full_rebuild_coverage_v2" ||
                ConflictedMetaSkippedCount < 0 || ConflictedMetaPaths.Length > 32 ||
                ConflictedMetaPaths.Length > ConflictedMetaSkippedCount ||
                ConflictedMetaPathsTruncated !=
                    (ConflictedMetaPaths.Length < ConflictedMetaSkippedCount) ||
                ConflictedMetaPaths.Distinct(StringComparer.Ordinal).Count() !=
                    ConflictedMetaPaths.Length ||
                !ConflictedMetaPaths.SequenceEqual(
                    ConflictedMetaPaths.OrderBy(value => value, StringComparer.Ordinal),
                    StringComparer.Ordinal))
            {
                return false;
            }

            foreach (var path in ConflictedMetaPaths)
            {
                if (string.IsNullOrEmpty(path) || path.Length > 4096 ||
                    Path.IsPathRooted(path) || path[0] == '/' ||
                    path.IndexOf('\\') >= 0 || path.IndexOf(':') >= 0 ||
                    path.Contains("//") || path.Split('/').Any(segment =>
                        segment.Length == 0 || segment == "." || segment == ".."))
                {
                    return false;
                }
            }

            var watermarksPaired = UnityObservedWatermark.HasValue ==
                UnityAppliedWatermark.HasValue;
            if (UnityUpdateState == "caught_up")
            {
                return UnityObservedWatermark.HasValue &&
                    UnityAppliedWatermark == UnityObservedWatermark;
            }
            if (UnityUpdateState == "pending")
            {
                return UnityObservedWatermark.HasValue &&
                    UnityAppliedWatermark.HasValue &&
                    UnityAppliedWatermark.Value < UnityObservedWatermark.Value;
            }
            return UnityUpdateState == "unavailable" && watermarksPaired &&
                (!UnityObservedWatermark.HasValue ||
                 UnityAppliedWatermark.Value <= UnityObservedWatermark.Value);
        }

        private bool ValidateV3Fields()
        {
            var coverageValid = CoveragePolicy == "full_rebuild_coverage_v2"
                ? ValidateV2Fields()
                : CoveragePolicy == "" && ConflictedMetaSkippedCount == 0 &&
                    ConflictedMetaPaths.Length == 0 && !ConflictedMetaPathsTruncated &&
                    UnityUpdateState == "unavailable" &&
                    !UnityObservedWatermark.HasValue && !UnityAppliedWatermark.HasValue;
            if (!coverageValid || CommandId == null || Command == null ||
                CommandPublication == null || CommandCompletion == null ||
                CommandGeneration == null)
            {
                return false;
            }
            if (CommandId.Length == 0)
            {
                return Command.Length == 0 && CommandPublication == "none" &&
                    CommandCompletion == "none" && CommandGeneration.Length == 0;
            }

            try
            {
                UnityResDBProtocol.RequireUuidV4(CommandId, nameof(CommandId));
                _ = UnityResDBExternalCommand.ParseKind(Command);
            }
            catch (Exception exception) when (
                exception is InvalidDataException || exception is ArgumentException)
            {
                return false;
            }
            if (CommandCompletion != "pending" && CommandCompletion != "completed")
            {
                return false;
            }
            if (CommandPublication == "published")
            {
                try
                {
                    UnityResDBProtocol.RequireUuidV4(
                        CommandGeneration,
                        nameof(CommandGeneration));
                }
                catch (Exception exception) when (
                    exception is InvalidDataException || exception is ArgumentException)
                {
                    return false;
                }
                if (!string.Equals(
                        CommandGeneration,
                        ActiveGeneration,
                        StringComparison.Ordinal))
                {
                    return false;
                }
            }
            else if ((CommandPublication != "unproven" &&
                      CommandPublication != "not_published") ||
                     CommandGeneration.Length != 0)
            {
                return false;
            }
            return CommandCompletion != "pending" ||
                CommandPublication != "published" ||
                (ServiceState == "failed" || ServiceState == "blocked") &&
                LastError.Length != 0;
        }
    }
}
