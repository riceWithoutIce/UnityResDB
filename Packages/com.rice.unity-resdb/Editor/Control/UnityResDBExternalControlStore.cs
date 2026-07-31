#nullable disable

using System;
using System.IO;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBExternalControlPaths
    {
        public UnityResDBExternalControlPaths(
            string projectRoot,
            string resDbRootOverride = null)
        {
            ProjectRoot = Path.GetFullPath(projectRoot ?? throw new ArgumentNullException(nameof(projectRoot)))
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            UnityResDBExternalControlProtocol.NormalizeProjectRoot(ProjectRoot);
            var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(ProjectRoot);
            ResDbRoot = resDbRootOverride == null
                ? defaultRoot
                : UnityResDBAtomicFile.RequireUnderOrEqual(
                    defaultRoot,
                    resDbRootOverride,
                    "external control test override");
            ControlRoot = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ResDbRoot, "control", "external-v1"),
                "external control root");
            RequestsRoot = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ControlRoot, "requests"),
                "external request root");
            StatusRoot = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ControlRoot, "status"),
                "external status root");
            ConfigurationPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ControlRoot, "project.json"),
                "external project configuration");
            IndexRequestPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(RequestsRoot, "index.request.json"),
                "external index request");
            RunControlRequestPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(RequestsRoot, "run-control.request.json"),
                "external run-control request");
            CancelRequestPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(RequestsRoot, "cancel.request.json"),
                "external cancel request");
            ServiceStatusPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(StatusRoot, "project-service.json"),
                "external Project Service status");
            EditorSessionPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ControlRoot, "editor-session.json"),
                "external Editor session");
        }

        public string ProjectRoot { get; }
        public string ResDbRoot { get; }
        public string ControlRoot { get; }
        public string RequestsRoot { get; }
        public string StatusRoot { get; }
        public string ConfigurationPath { get; }
        public string IndexRequestPath { get; }
        public string RunControlRequestPath { get; }
        public string CancelRequestPath { get; }
        public string ServiceStatusPath { get; }
        public string EditorSessionPath { get; }

        public string GetRequestPath(UnityResDBExternalCommandSlot slot)
        {
            switch (slot)
            {
                case UnityResDBExternalCommandSlot.Index: return IndexRequestPath;
                case UnityResDBExternalCommandSlot.RunControl: return RunControlRequestPath;
                case UnityResDBExternalCommandSlot.Cancel: return CancelRequestPath;
                default: throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }

        public void RequireSafe(string path, string description)
        {
            UnityResDBAtomicFile.RequireUnder(ResDbRoot, path, description);
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(path, ProjectRoot, description);
        }
    }

    internal sealed class UnityResDBExternalControlStore
    {
        private readonly UnityResDBExternalControlPaths paths;

        public UnityResDBExternalControlStore(
            string projectRoot,
            string resDbRootOverride = null)
        {
            paths = new UnityResDBExternalControlPaths(projectRoot, resDbRootOverride);
        }

        public UnityResDBExternalControlPaths Paths => paths;

        public bool HasConfigurationFile
        {
            get
            {
                paths.RequireSafe(paths.ConfigurationPath, "external project configuration");
                return File.Exists(UnityResDBAtomicFile.GetFileSystemPath(paths.ConfigurationPath));
            }
        }

        public UnityResDBExternalProjectConfiguration InitializeDefault(
            string unityVersion,
            DateTime initializedUtc)
        {
            UnityResDBProtocol.RequireVersion(unityVersion, nameof(unityVersion));
            if (HasConfigurationFile)
            {
                var existing = ReadConfigurationOrThrow();
                RequireCurrentProject(existing, unityVersion);
                return existing;
            }

            var configuration = UnityResDBExternalProjectConfiguration.CreateDefault(
                paths.ProjectRoot,
                unityVersion,
                initializedUtc);
            paths.RequireSafe(paths.ConfigurationPath, "external project configuration");
            try
            {
                UnityResDBAtomicFile.WriteNew(
                    paths.ResDbRoot,
                    paths.ConfigurationPath,
                    configuration.ToCanonicalBytes());
                return configuration;
            }
            catch (IOException) when (File.Exists(
                UnityResDBAtomicFile.GetFileSystemPath(paths.ConfigurationPath)))
            {
                var existing = ReadConfigurationOrThrow();
                RequireCurrentProject(existing, unityVersion);
                return existing;
            }
        }

        public bool TryReadConfiguration(
            out UnityResDBExternalProjectConfiguration configuration,
            out string error)
        {
            return TryRead(
                paths.ConfigurationPath,
                "external project configuration",
                UnityResDBExternalProjectConfiguration.ParseCanonical,
                out configuration,
                out error);
        }

        public UnityResDBExternalCommand Enqueue(
            UnityResDBExternalCommandKind kind,
            string unityVersion,
            DateTime createdUtc)
        {
            UnityResDBProtocol.RequireVersion(unityVersion, nameof(unityVersion));
            var configuration = ReadConfigurationOrThrow();
            RequireCurrentProject(configuration, unityVersion);
            var command = new UnityResDBExternalCommand(
                Guid.NewGuid().ToString("D"),
                kind,
                UnityResDBProtocol.FormatCreatedUtc(createdUtc),
                configuration.ProjectId,
                configuration.InstanceId,
                configuration.ConfigurationHash,
                configuration.PackageVersion,
                UnityResDBExternalControlProtocol.CommandAuthority);
            var requestPath = paths.GetRequestPath(command.Slot);
            paths.RequireSafe(requestPath, "external editor command");
            if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(requestPath)))
            {
                var pending = ReadCommandOrThrow(command.Slot);
                throw new InvalidOperationException(
                    "The fixed " + command.Slot + " request slot already contains " +
                    UnityResDBExternalCommand.KindToString(pending.Kind) + ".");
            }

            try
            {
                UnityResDBAtomicFile.WriteNew(
                    paths.ResDbRoot,
                    requestPath,
                    command.ToCanonicalBytes());
                return command;
            }
            catch (IOException) when (File.Exists(
                UnityResDBAtomicFile.GetFileSystemPath(requestPath)))
            {
                throw new InvalidOperationException(
                    "The fixed " + command.Slot + " request slot was filled concurrently.");
            }
        }

        public bool TryReadCommand(
            UnityResDBExternalCommandSlot slot,
            out UnityResDBExternalCommand command,
            out string error)
        {
            return TryRead(
                paths.GetRequestPath(slot),
                "external " + slot + " request",
                UnityResDBExternalCommand.ParseCanonical,
                out command,
                out error);
        }

        public bool TryReadStatus(
            out UnityResDBExternalServiceStatus status,
            out string error)
        {
            return TryRead(
                paths.ServiceStatusPath,
                "external Project Service status",
                UnityResDBExternalServiceStatus.ParseCanonical,
                out status,
                out error);
        }

        public bool TryReadEditorSession(
            out UnityResDBExternalEditorSession session,
            out string error)
        {
            return TryRead(
                paths.EditorSessionPath,
                "external Editor session",
                UnityResDBExternalEditorSession.ParseCanonical,
                out session,
                out error);
        }

        public void PublishEditorSession(
            UnityResDBExternalEditorSession session,
            string unityVersion)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            var configuration = ReadConfigurationOrThrow();
            RequireCurrentProject(configuration, unityVersion);
            if (!session.Matches(configuration))
            {
                throw new InvalidDataException(
                    "External Editor session does not match the active project configuration.");
            }

            paths.RequireSafe(paths.EditorSessionPath, "external Editor session");
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(paths.EditorSessionPath);
            var bytes = session.ToCanonicalBytes();
            if (File.Exists(fileSystemPath))
            {
                UnityResDBAtomicFile.Replace(paths.ResDbRoot, paths.EditorSessionPath, bytes);
                return;
            }

            try
            {
                UnityResDBAtomicFile.WriteNew(paths.ResDbRoot, paths.EditorSessionPath, bytes);
            }
            catch (IOException) when (File.Exists(fileSystemPath))
            {
                UnityResDBAtomicFile.Replace(paths.ResDbRoot, paths.EditorSessionPath, bytes);
            }
        }

        private UnityResDBExternalProjectConfiguration ReadConfigurationOrThrow()
        {
            if (TryReadConfiguration(out var configuration, out var error))
            {
                return configuration;
            }

            if (error == null)
            {
                throw new InvalidOperationException(
                    "Initialize the project from the Unity ResDB Window before sending commands.");
            }

            throw new InvalidDataException(error);
        }

        private UnityResDBExternalCommand ReadCommandOrThrow(
            UnityResDBExternalCommandSlot slot)
        {
            if (TryReadCommand(slot, out var command, out var error))
            {
                return command;
            }

            throw new InvalidDataException(error ?? "The pending command disappeared.");
        }

        private void RequireCurrentProject(
            UnityResDBExternalProjectConfiguration configuration,
            string unityVersion)
        {
            if (!configuration.MatchesProject(paths.ProjectRoot, unityVersion))
            {
                throw new InvalidDataException(
                    "External project configuration does not match this project, package, or Unity version.");
            }
        }

        private bool TryRead<T>(
            string path,
            string description,
            Func<byte[], T> parser,
            out T value,
            out string error)
            where T : class
        {
            paths.RequireSafe(path, description);
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(path);
            if (!File.Exists(fileSystemPath))
            {
                value = null;
                error = null;
                return false;
            }

            try
            {
                value = parser(UnityResDBExternalControlProtocol.ReadBoundedCanonicalFile(
                    path,
                    paths.ProjectRoot,
                    description));
                error = null;
                return true;
            }
            catch (Exception exception) when (IsControlledFailure(exception))
            {
                value = null;
                error = description + " is invalid." + Environment.NewLine + exception.Message;
                return false;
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
