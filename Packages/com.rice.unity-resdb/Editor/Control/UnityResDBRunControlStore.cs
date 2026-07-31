#nullable disable

using System;
using System.IO;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBPauseRecord
    {
        public const int SchemaVersion = 1;

        public UnityResDBPauseRecord(
            string projectId,
            string instanceId,
            string settingsHash,
            string producerVersion,
            string unityVersion)
        {
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            SettingsHash = UnityResDBProtocol.RequireSha256(settingsHash, nameof(settingsHash));
            ProducerVersion = UnityResDBProtocol.RequireVersion(
                producerVersion,
                nameof(producerVersion));
            UnityVersion = UnityResDBProtocol.RequireVersion(unityVersion, nameof(unityVersion));
        }

        public string ProjectId { get; }

        public string InstanceId { get; }

        public string SettingsHash { get; }

        public string ProducerVersion { get; }

        public string UnityVersion { get; }

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member("instance_id", InstanceId),
                    UnityResDBJson.Member("pause_schema_version", SchemaVersion),
                    UnityResDBJson.Member("producer_version", ProducerVersion),
                    UnityResDBJson.Member("project_id", ProjectId),
                    UnityResDBJson.Member("settings_hash", SettingsHash),
                    UnityResDBJson.Member("unity_version", UnityVersion)),
                appendLf: true);
        }

        public static UnityResDBPauseRecord ParseCanonical(byte[] bytes)
        {
            const string context = "producer_pause";
            var root = UnityResDBProtocol.ParseCanonicalObject(bytes, context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "instance_id",
                "pause_schema_version",
                "producer_version",
                "project_id",
                "settings_hash",
                "unity_version");
            UnityResDBProtocol.RequireConstant(
                root,
                "pause_schema_version",
                SchemaVersion,
                context);
            return new UnityResDBPauseRecord(
                UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
                UnityResDBProtocol.RequireSha256(root, "instance_id", context),
                UnityResDBProtocol.RequireSha256(root, "settings_hash", context),
                UnityResDBProtocol.RequireVersion(
                    UnityResDBJson.RequireString(root, "producer_version", context),
                    context + ".producer_version"),
                UnityResDBProtocol.RequireVersion(
                    UnityResDBJson.RequireString(root, "unity_version", context),
                    context + ".unity_version"));
        }

        public bool Matches(UnityResDBSettings settings, string unityVersion)
        {
            return settings != null &&
                string.Equals(ProjectId, settings.ProjectId, StringComparison.Ordinal) &&
                string.Equals(InstanceId, settings.InstanceId, StringComparison.Ordinal) &&
                string.Equals(SettingsHash, settings.SettingsHash, StringComparison.Ordinal) &&
                string.Equals(
                    ProducerVersion,
                    UnityResDBBuildEpoch.PackageVersion,
                    StringComparison.Ordinal) &&
                string.Equals(UnityVersion, unityVersion, StringComparison.Ordinal);
        }
    }

    internal sealed class UnityResDBRunControlStore
    {
        private readonly string projectRoot;

        public UnityResDBRunControlStore(
            string projectRoot,
            string resDbRootOverride = null)
        {
            if (string.IsNullOrWhiteSpace(projectRoot))
            {
                throw new ArgumentException("Project root is required.", nameof(projectRoot));
            }

            this.projectRoot = Path.GetFullPath(projectRoot);
            var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(this.projectRoot);
            ResDbRoot = resDbRootOverride == null
                ? defaultRoot
                : UnityResDBAtomicFile.RequireUnderOrEqual(
                    defaultRoot,
                    resDbRootOverride,
                    "run control test override");
            PausePath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ResDbRoot, "control", "producer-pause.json"),
                "producer pause");
        }

        public string ResDbRoot { get; }

        public string PausePath { get; }

        public bool HasPauseFile
        {
            get
            {
                RequireSafePath();
                return File.Exists(UnityResDBAtomicFile.GetFileSystemPath(PausePath));
            }
        }

        public bool TryValidate(
            UnityResDBSettings settings,
            string unityVersion,
            out string error)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            UnityResDBProtocol.RequireVersion(unityVersion, nameof(unityVersion));
            RequireSafePath();
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(PausePath);
            if (!File.Exists(fileSystemPath))
            {
                error = null;
                return false;
            }

            try
            {
                var record = UnityResDBPauseRecord.ParseCanonical(File.ReadAllBytes(fileSystemPath));
                if (!record.Matches(settings, unityVersion))
                {
                    error = "Project-local Unity ResDB pause does not match the current project, settings, package, or Unity version.";
                    return false;
                }

                error = null;
                return true;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is DecoderFallbackException ||
                exception is OverflowException)
            {
                error = "Project-local Unity ResDB pause is invalid." +
                    Environment.NewLine + exception.Message;
                return false;
            }
        }

        public void Pause(UnityResDBSettings settings, string unityVersion)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            RequireMatchingProject(settings);
            var record = new UnityResDBPauseRecord(
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                UnityResDBBuildEpoch.PackageVersion,
                unityVersion);
            RequireSafePath();
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(PausePath);
            if (File.Exists(fileSystemPath))
            {
                UnityResDBAtomicFile.Replace(ResDbRoot, PausePath, record.ToCanonicalBytes());
                return;
            }

            try
            {
                UnityResDBAtomicFile.WriteNew(ResDbRoot, PausePath, record.ToCanonicalBytes());
            }
            catch (IOException) when (File.Exists(fileSystemPath))
            {
                UnityResDBAtomicFile.Replace(ResDbRoot, PausePath, record.ToCanonicalBytes());
            }
        }

        public void Resume()
        {
            RequireSafePath();
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(PausePath);
            if (File.Exists(fileSystemPath))
            {
                File.Delete(fileSystemPath);
            }
        }

        private void RequireMatchingProject(UnityResDBSettings settings)
        {
            var comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (!string.Equals(
                settings.ProjectRoot.TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar),
                projectRoot.TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar),
                comparison))
            {
                throw new InvalidDataException(
                    "Pause settings do not belong to the selected Unity project.");
            }
        }

        private void RequireSafePath()
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                PausePath,
                projectRoot,
                "producer pause");
        }
    }
}
