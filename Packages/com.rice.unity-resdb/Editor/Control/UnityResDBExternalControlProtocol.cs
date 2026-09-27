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
    internal static class UnityResDBExternalControlProtocol
    {
        public const string PackageVersion = "0.3.0-preview.1";
        public const string ConfigurationSchema = "resdb-project-config-v1";
        public const string CommandSchema = "resdb-editor-command-v1";
        public const string EditorSessionSchema = "resdb-editor-session-v1";
        public const string StatusSchema = "resdb-project-service-status-v1";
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
            value = UnityResDBProtocol.Normalize(value, context);
            if (value.Length == 0 || value.Length > 512 ||
                value[0] == '/' || value.IndexOf('\\') >= 0 ||
                value.IndexOf(':') >= 0 || value.IndexOf('\0') >= 0 ||
                value.Split('/').Any(segment => segment == "." || segment == ".."))
            {
                throw new InvalidDataException(
                    context + " must be a bounded project-relative path prefix or glob.");
            }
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
            string limitsProfile)
        {
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            PackageVersion = UnityResDBProtocol.RequireVersion(
                packageVersion,
                nameof(packageVersion));
            UnityVersion = UnityResDBProtocol.RequireVersion(unityVersion, nameof(unityVersion));
            InitializedUtc = UnityResDBProtocol.RequireCreatedUtc(
                initializedUtc,
                nameof(initializedUtc));
            Roots = FreezeAndValidate(roots, "roots", UnityResDBExternalControlProtocol.RequireLogicalRoot);
            Excludes = FreezeAndValidate(
                excludes,
                "excludes",
                UnityResDBExternalControlProtocol.RequireExcludeRule);
            Providers = FreezeAndValidate(providers, "providers", RequireProviderName);
            LimitsProfile = UnityResDBProtocol.Normalize(limitsProfile, nameof(limitsProfile));
            ValidateFixedContract();
        }

        public string ProjectId { get; }

        public string InstanceId { get; }

        public string PackageVersion { get; }

        public string UnityVersion { get; }

        public string InitializedUtc { get; }

        public IReadOnlyList<string> Roots { get; }

        public IReadOnlyList<string> Excludes { get; }

        public IReadOnlyList<string> Providers { get; }

        public string LimitsProfile { get; }

        public string ConfigurationHash => UnityResDBJson.Sha256Hex(ToCanonicalBytes());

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
                UnityResDBExternalControlProtocol.LimitsProfile);
        }

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member("config_schema", UnityResDBExternalControlProtocol.ConfigurationSchema),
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

        public static UnityResDBExternalProjectConfiguration ParseCanonical(byte[] bytes)
        {
            const string context = "external_project_configuration";
            var root = UnityResDBProtocol.ParseCanonicalObject(bytes, context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "config_schema",
                "excludes",
                "initialized_utc",
                "instance_id",
                "limits_profile",
                "package_version",
                "project_id",
                "providers",
                "roots",
                "unity_version");
            UnityResDBProtocol.RequireConstant(
                root,
                "config_schema",
                UnityResDBExternalControlProtocol.ConfigurationSchema,
                context);
            return new UnityResDBExternalProjectConfiguration(
                UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
                UnityResDBProtocol.RequireSha256(root, "instance_id", context),
                UnityResDBJson.RequireString(root, "package_version", context),
                UnityResDBJson.RequireString(root, "unity_version", context),
                UnityResDBJson.RequireString(root, "initialized_utc", context),
                UnityResDBProtocol.RequireSortedStrings(
                    root,
                    "roots",
                    context,
                    UnityResDBExternalControlProtocol.RequireLogicalRoot),
                UnityResDBProtocol.RequireSortedStrings(
                    root,
                    "excludes",
                    context,
                    UnityResDBExternalControlProtocol.RequireExcludeRule),
                UnityResDBProtocol.RequireSortedStrings(
                    root,
                    "providers",
                    context,
                    RequireProviderName),
                UnityResDBJson.RequireString(root, "limits_profile", context));
        }

        public bool MatchesProject(string projectRoot, string unityVersion)
        {
            return string.Equals(
                    InstanceId,
                    UnityResDBExternalControlProtocol.ComputeInstanceId(projectRoot, ProjectId),
                    StringComparison.Ordinal) &&
                string.Equals(
                    PackageVersion,
                    UnityResDBExternalControlProtocol.PackageVersion,
                    StringComparison.Ordinal) &&
                string.Equals(UnityVersion, unityVersion, StringComparison.Ordinal);
        }

        private void ValidateFixedContract()
        {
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
            string authority)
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
                    UnityResDBJson.Member("project_id", ProjectId)),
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
                "project_id");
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
                UnityResDBJson.RequireString(root, "authority", context));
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
                case UnityResDBExternalCommandKind.FastFullRebuild: return "full_rebuild_v1";
                case UnityResDBExternalCommandKind.FullIndex: return "full_index";
                case UnityResDBExternalCommandKind.IncrementalIndex: return "incremental_index";
                case UnityResDBExternalCommandKind.Pause: return "pause";
                case UnityResDBExternalCommandKind.Resume: return "resume";
                case UnityResDBExternalCommandKind.Cancel: return "cancel";
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        private static UnityResDBExternalCommandKind ParseKind(string value)
        {
            switch (value)
            {
                case "fast_full_rebuild_v1":
                case "full_rebuild_v1": return UnityResDBExternalCommandKind.FastFullRebuild;
                case "full_index": return UnityResDBExternalCommandKind.FullIndex;
                case "incremental_index": return UnityResDBExternalCommandKind.IncrementalIndex;
                case "pause": return UnityResDBExternalCommandKind.Pause;
                case "resume": return UnityResDBExternalCommandKind.Resume;
                case "cancel": return UnityResDBExternalCommandKind.Cancel;
                default: throw new InvalidDataException("Unsupported external editor command.");
            }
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
            string updatedUtc)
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

        public byte[] ToCanonicalBytes()
        {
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
            UnityResDBProtocol.RequireConstant(
                root,
                "status_schema",
                UnityResDBExternalControlProtocol.StatusSchema,
                context);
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

        private void Validate()
        {
            if (!string.Equals(
                    PackageVersion,
                    UnityResDBExternalControlProtocol.PackageVersion,
                    StringComparison.Ordinal) ||
                !ServiceStates.Contains(ServiceState) ||
                !WorkerPhases.Contains(WorkerPhase) ||
                ProcessedRecords > TotalRecords ||
                FirstFullComplete != (ActiveGeneration.Length != 0) ||
                LastError.Length > UnityResDBProtocol.MaxErrorLength)
            {
                throw new InvalidDataException("External Project Service status is inconsistent.");
            }
        }
    }
}
