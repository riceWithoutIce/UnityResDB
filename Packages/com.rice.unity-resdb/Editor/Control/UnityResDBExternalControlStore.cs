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
            ClaimsRoot = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ControlRoot, "claims"),
                "external claim root");
            AcksRoot = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(ControlRoot, "acks"),
                "external acknowledgement root");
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
            ProfileActivationRequestPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(
                    RequestsRoot,
                    "execution-profile-activation.request.json"),
                "production profile activation request");
            ProfileActivationClaimPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(
                    ClaimsRoot,
                    "execution-profile-activation.claim.json"),
                "production profile activation claim");
            ProfileActivationAckPath = UnityResDBAtomicFile.RequireUnder(
                ResDbRoot,
                Path.Combine(
                    AcksRoot,
                    "execution-profile-activation.ack.json"),
                "production profile activation acknowledgement");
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
        public string ClaimsRoot { get; }
        public string AcksRoot { get; }
        public string StatusRoot { get; }
        public string ConfigurationPath { get; }
        public string IndexRequestPath { get; }
        public string RunControlRequestPath { get; }
        public string CancelRequestPath { get; }
        public string ProfileActivationRequestPath { get; }
        public string ProfileActivationClaimPath { get; }
        public string ProfileActivationAckPath { get; }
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

        public string GetClaimPath(UnityResDBExternalCommandSlot slot)
        {
            switch (slot)
            {
                case UnityResDBExternalCommandSlot.Index:
                    return UnityResDBAtomicFile.RequireUnder(
                        ResDbRoot,
                        Path.Combine(ClaimsRoot, "index.claim.json"),
                        "external index claim");
                case UnityResDBExternalCommandSlot.RunControl:
                    return UnityResDBAtomicFile.RequireUnder(
                        ResDbRoot,
                        Path.Combine(ClaimsRoot, "run-control.claim.json"),
                        "external run-control claim");
                case UnityResDBExternalCommandSlot.Cancel:
                    return UnityResDBAtomicFile.RequireUnder(
                        ResDbRoot,
                        Path.Combine(ClaimsRoot, "cancel.claim.json"),
                        "external cancel claim");
                default: throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }

        public string GetAckPath(UnityResDBExternalCommandSlot slot)
        {
            switch (slot)
            {
                case UnityResDBExternalCommandSlot.Index:
                    return UnityResDBAtomicFile.RequireUnder(
                        ResDbRoot,
                        Path.Combine(AcksRoot, "index.ack.json"),
                        "external index acknowledgement");
                case UnityResDBExternalCommandSlot.RunControl:
                    return UnityResDBAtomicFile.RequireUnder(
                        ResDbRoot,
                        Path.Combine(AcksRoot, "run-control.ack.json"),
                        "external run-control acknowledgement");
                case UnityResDBExternalCommandSlot.Cancel:
                    return UnityResDBAtomicFile.RequireUnder(
                        ResDbRoot,
                        Path.Combine(AcksRoot, "cancel.ack.json"),
                        "external cancel acknowledgement");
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
#if RESDB_PROVIDER_VALIDATION_HARNESS
        internal static Action<string> OptionalReadAfterExistsForValidation { get; set; }
#endif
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
            return InitializeDefaultWithOutcome(unityVersion, initializedUtc)
                .Configuration;
        }

        public UnityResDBProjectBindingTransitionResult InitializeDefaultWithOutcome(
            string unityVersion,
            DateTime initializedUtc)
        {
            UnityResDBProtocol.RequireVersion(unityVersion, nameof(unityVersion));
#if RESDB_PROVIDER_VALIDATION_HARNESS
            var settings = UnityResDBProjectBindingSettings.Load(paths.ProjectRoot);
            settings.RequireFormalProducerProtocol();
#else
            var settings = UnityResDBSettings.LoadOrCreateForAdoption(paths.ProjectRoot);
            settings.RequireBoundedProducerProtocol();
#endif
            var target = UnityResDBExternalProjectConfiguration.CreateFormal(
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                settings.Roots,
                settings.Excludes,
                unityVersion,
                initializedUtc,
                captureEnabled: true);
            if (HasConfigurationFile)
            {
                var currentBytes = ReadConfigurationBytesOrThrow();
                var existing = UnityResDBExternalProjectConfiguration.ParseCanonical(currentBytes);
                RequireCurrentProject(existing, unityVersion);
                if (existing.IsFormalBinding)
                {
                    if (!existing.MatchesSettings(
                            settings.ProjectId,
                            settings.InstanceId,
                            settings.SettingsHash,
                            settings.Roots,
                            settings.Excludes))
                    {
                        throw new InvalidDataException(
                            "The formal project binding conflicts with authoritative settings. " +
                            "Use an explicit reviewed transition instead of changing identity.");
                    }
                    if (existing.CaptureEnabled == true)
                    {
                        target = existing;
                    }
                    else
                    {
                        target = existing.WithCaptureEnabled(true);
                    }
                }

                return new UnityResDBProjectBindingTransition(paths).Complete(
                    currentBytes,
                    target);
            }

            try
            {
                return new UnityResDBProjectBindingTransition(paths).Complete(null, target);
            }
            catch (IOException) when (File.Exists(
                UnityResDBAtomicFile.GetFileSystemPath(paths.ConfigurationPath)))
            {
                var existing = ReadConfigurationOrThrow();
                RequireCurrentProject(existing, unityVersion);
                if (!existing.IsFormalBinding || !existing.MatchesSettings(
                        settings.ProjectId,
                        settings.InstanceId,
                        settings.SettingsHash,
                        settings.Roots,
                        settings.Excludes) ||
                    existing.CaptureEnabled != true)
                {
                    throw new InvalidDataException(
                        "A concurrent project binding does not match authoritative settings.");
                }
                return new UnityResDBProjectBindingTransitionResult(
                    existing,
                    bindingCommitted: false,
                    auxiliaryStateChanged: false);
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
            DateTime createdUtc,
            long stopBudgetMilliseconds = 0)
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
                UnityResDBExternalControlProtocol.CommandAuthority,
                stopBudgetMilliseconds);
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

        public UnityResDBProductionExecutionProfileActivationRequest
            EnqueueProductionExecutionProfileActivation(
                UnityResDBProductionExecutionProfileTarget target,
                string unityVersion,
                DateTime createdUtc)
        {
            UnityResDBProtocol.RequireVersion(unityVersion, nameof(unityVersion));
            UnityResDBProductionExecutionProfileRegistry.Resolve(target);
            var configuration = ReadConfigurationOrThrow();
            RequireCurrentProject(configuration, unityVersion);
            if (TryReadProfileActivationRequest(out var pending, out var requestError))
            {
                throw new InvalidOperationException(
                    "A profile change to " + pending.Target.ProfileId +
                    " is already queued.");
            }

            if (!string.IsNullOrEmpty(requestError))
            {
                throw new InvalidDataException(requestError);
            }

            if (TryReadProfileActivationClaim(out var claim, out var claimError))
            {
                throw new InvalidOperationException(
                    "A profile change to " + claim.Target.ProfileId +
                    " is already being applied.");
            }

            if (!string.IsNullOrEmpty(claimError))
            {
                throw new InvalidDataException(claimError);
            }

            var expectedActive = new UnityResDBProductionExecutionProfileStore(
                paths.ProjectRoot,
                paths.ResDbRoot).ObserveActive();
            var request = new UnityResDBProductionExecutionProfileActivationRequest(
                Guid.NewGuid().ToString("D"),
                UnityResDBProtocol.FormatCreatedUtc(createdUtc),
                expectedActive,
                target,
                configuration.ProjectId,
                configuration.InstanceId,
                configuration.ConfigurationHash,
                configuration.PackageVersion,
                UnityResDBExternalControlProtocol.CommandAuthority);
            paths.RequireSafe(
                paths.ProfileActivationRequestPath,
                "production profile activation request");
            try
            {
                UnityResDBAtomicFile.WriteNew(
                    paths.ResDbRoot,
                    paths.ProfileActivationRequestPath,
                    request.ToCanonicalBytes());
                return request;
            }
            catch (IOException) when (File.Exists(
                UnityResDBAtomicFile.GetFileSystemPath(
                    paths.ProfileActivationRequestPath)))
            {
                throw new InvalidOperationException(
                    "The profile activation request slot was filled concurrently.");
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

        public bool TryReadProfileActivationRequest(
            out UnityResDBProductionExecutionProfileActivationRequest request,
            out string error)
        {
            return TryRead(
                paths.ProfileActivationRequestPath,
                "production profile activation request",
                UnityResDBProductionExecutionProfileActivationRequest.ParseCanonical,
                out request,
                out error);
        }

        public bool TryReadClaim(
            UnityResDBExternalCommandSlot slot,
            out UnityResDBExternalCommand command,
            out string error)
        {
            var found = TryRead(
                paths.GetClaimPath(slot),
                "external " + slot + " claim",
                UnityResDBExternalCommand.ParseCanonical,
                out command,
                out error);
            if (!found || command == null || !string.IsNullOrEmpty(error))
            {
                return found;
            }

            if (command.Slot == slot)
            {
                return true;
            }

            command = null;
            error = "External " + slot + " claim contains a command for a different fixed slot.";
            return false;
        }

        public bool TryReadAck(
            UnityResDBExternalCommandSlot slot,
            out UnityResDBExternalCommandAck ack,
            out string error)
        {
            var found = TryRead(
                paths.GetAckPath(slot),
                "external " + slot + " acknowledgement",
                UnityResDBExternalCommandAck.ParseCanonical,
                out ack,
                out error);
            if (!found || ack == null || !string.IsNullOrEmpty(error))
            {
                return found;
            }
            if (ack.Slot == slot)
            {
                return true;
            }
            ack = null;
            error = "External " + slot + " acknowledgement is stored in a different fixed slot.";
            return false;
        }

        public bool TryReadProfileActivationClaim(
            out UnityResDBProductionExecutionProfileActivationRequest claim,
            out string error)
        {
            return TryRead(
                paths.ProfileActivationClaimPath,
                "production profile activation claim",
                UnityResDBProductionExecutionProfileActivationRequest.ParseCanonical,
                out claim,
                out error);
        }

        public bool TryReadProfileActivationAck(
            out UnityResDBProductionExecutionProfileActivationAck ack,
            out string error)
        {
            return TryRead(
                paths.ProfileActivationAckPath,
                "production profile activation acknowledgement",
                UnityResDBProductionExecutionProfileActivationAck.ParseCanonical,
                out ack,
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

        private byte[] ReadConfigurationBytesOrThrow()
        {
            paths.RequireSafe(paths.ConfigurationPath, "external project configuration");
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(paths.ConfigurationPath);
            if (!File.Exists(fileSystemPath))
            {
                throw new FileNotFoundException(
                    "External project configuration was not found.",
                    paths.ConfigurationPath);
            }
            return UnityResDBExternalControlProtocol.ReadBoundedCanonicalFile(
                paths.ConfigurationPath,
                paths.ProjectRoot,
                "external project configuration");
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
            try
            {
                paths.RequireSafe(path, description);
            }
            catch (FileNotFoundException)
            {
                value = null;
                error = null;
                return false;
            }
            catch (DirectoryNotFoundException)
            {
                value = null;
                error = null;
                return false;
            }

            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(path);
            if (!File.Exists(fileSystemPath))
            {
                value = null;
                error = null;
                return false;
            }

#if RESDB_PROVIDER_VALIDATION_HARNESS
            OptionalReadAfterExistsForValidation?.Invoke(fileSystemPath);
#endif

            try
            {
                value = parser(UnityResDBExternalControlProtocol.ReadBoundedCanonicalFile(
                    path,
                    paths.ProjectRoot,
                    description));
                error = null;
                return true;
            }
            catch (FileNotFoundException)
            {
                value = null;
                error = null;
                return false;
            }
            catch (DirectoryNotFoundException)
            {
                value = null;
                error = null;
                return false;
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
