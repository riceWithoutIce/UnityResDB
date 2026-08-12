#nullable disable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    [InitializeOnLoad]
    internal static class UnityResDBProjectServiceSupervisor
    {
        private const double PollIntervalSeconds = 1d;
        private const double LaunchRetrySeconds = 5d;
        private const int MaximumOwnerBytes = 64 * 1024;
        private const string OwnerSchema = "project-service-owner-v1";

        private static readonly string ProjectRoot;
        private static readonly UnityResDBExternalControlStore ControlStore;

        private static Process launchedProcess;
        private static double nextPollAt;
        private static double nextLaunchAt;
        private static string state = "Not initialized";
        private static string lastError;
        private static string lastLogMessage;

        static UnityResDBProjectServiceSupervisor()
        {
            ProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            ControlStore = new UnityResDBExternalControlStore(ProjectRoot);
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
            EditorApplication.quitting -= ReleaseProcessHandle;
            EditorApplication.quitting += ReleaseProcessHandle;
        }

        public static string State => state;

        public static string LastError => lastError;

        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPollAt)
            {
                return;
            }

            nextPollAt = EditorApplication.timeSinceStartup + PollIntervalSeconds;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                SetState("Waiting for Editor idle", null);
                return;
            }

            if (!ControlStore.TryReadConfiguration(out var configuration, out var configurationError) ||
                configuration == null)
            {
                SetState("Not initialized", configurationError);
                ReleaseExitedProcess();
                return;
            }

            if (!configuration.MatchesProject(ProjectRoot, Application.unityVersion))
            {
                SetState(
                    "Configuration invalid",
                    "Project Service configuration does not match this project, package, or Unity version.");
                return;
            }

            var hasPendingIndex = ControlStore.TryReadCommand(
                UnityResDBExternalCommandSlot.Index,
                out var pendingIndex,
                out var pendingError) && pendingIndex != null;
            if (!string.IsNullOrEmpty(pendingError) ||
                (hasPendingIndex && !pendingIndex.Matches(configuration)))
            {
                SetState(
                    "Index request invalid",
                    pendingError ??
                    "Index request does not match the active project configuration.");
                return;
            }

            var hasClaimedIndex = ControlStore.TryReadClaim(
                UnityResDBExternalCommandSlot.Index,
                out var claimedIndex,
                out var claimedError) && claimedIndex != null;
            if (!string.IsNullOrEmpty(claimedError) ||
                (hasClaimedIndex && !claimedIndex.Matches(configuration)))
            {
                SetState(
                    "Index claim invalid",
                    claimedError ??
                    "Index claim does not match the active project configuration.");
                return;
            }

            var hasPendingProfileRequest = ControlStore.TryReadProfileActivationRequest(
                out var pendingProfileRequest,
                out var pendingProfileRequestError);
            if (!string.IsNullOrEmpty(pendingProfileRequestError) ||
                (hasPendingProfileRequest && !pendingProfileRequest.Matches(configuration)))
            {
                SetState(
                    "Build profile request invalid",
                    pendingProfileRequestError ??
                    "Build profile request does not match the active project configuration.");
                return;
            }

            var hasPendingProfileClaim = ControlStore.TryReadProfileActivationClaim(
                out var pendingProfileClaim,
                out var pendingProfileClaimError);
            if (!string.IsNullOrEmpty(pendingProfileClaimError) ||
                (hasPendingProfileClaim && !pendingProfileClaim.Matches(configuration)))
            {
                SetState(
                    "Build profile claim invalid",
                    pendingProfileClaimError ??
                    "Build profile claim does not match the active project configuration.");
                return;
            }

            var hasPendingProfileActivation =
                hasPendingProfileRequest || hasPendingProfileClaim;

            var hasActiveGeneration = File.Exists(
                UnityResDBAtomicFile.GetFileSystemPath(
                    UnityResDBProjectRuntime.GetActiveGenerationPath(ProjectRoot)));
            if (!UnityResDBProjectRuntime.ShouldStartService(
                    hasPendingIndex,
                    hasClaimedIndex,
                    hasPendingProfileActivation,
                    hasActiveGeneration))
            {
                SetState("Waiting for first full index", null);
                ReleaseExitedProcess();
                return;
            }

            if (!UnityResDBProjectRuntime.TryResolve(
                    ProjectRoot,
                    out var runtime,
                    out var runtimeError))
            {
                SetState("Runtime unavailable", runtimeError);
                return;
            }

            if (TryKeepLaunchedProcess())
            {
                return;
            }

            var ownerState = ObserveOwner(runtime, configuration, out var ownerError);
            if (ownerState == ServiceOwnerState.Active)
            {
                SetState("Running", null);
                return;
            }

            if (ownerState == ServiceOwnerState.Uncertain)
            {
                SetState("Owner validation failed", ownerError);
                return;
            }

            if (EditorApplication.timeSinceStartup < nextLaunchAt)
            {
                return;
            }

            Launch(runtime);
        }

        private static bool TryKeepLaunchedProcess()
        {
            if (launchedProcess == null)
            {
                return false;
            }

            try
            {
                if (!launchedProcess.HasExited)
                {
                    SetState("Starting", null);
                    return true;
                }

                var exitCode = launchedProcess.ExitCode;
                launchedProcess.Dispose();
                launchedProcess = null;
                nextLaunchAt = EditorApplication.timeSinceStartup + LaunchRetrySeconds;
                SetState(
                    "Stopped",
                    exitCode == 0
                        ? null
                        : "Project Service exited with code " + exitCode + ".");
                return false;
            }
            catch (Exception exception) when (
                exception is InvalidOperationException ||
                exception is System.ComponentModel.Win32Exception ||
                exception is NotSupportedException)
            {
                launchedProcess.Dispose();
                launchedProcess = null;
                SetState("Process observation failed", exception.Message);
                return false;
            }
        }

        private static ServiceOwnerState ObserveOwner(
            UnityResDBProjectRuntime runtime,
            UnityResDBExternalProjectConfiguration configuration,
            out string error)
        {
            var ownerPath = UnityResDBProjectRuntime.GetServiceOwnerPath(ProjectRoot);
            if (!File.Exists(UnityResDBAtomicFile.GetFileSystemPath(ownerPath)))
            {
                error = null;
                return ServiceOwnerState.Absent;
            }

            try
            {
                var bytes = ReadOwner(ownerPath);
                var owner = UnityResDBJson.RequireObject(
                    UnityResDBJson.Parse(bytes),
                    "project_service_owner");
                UnityResDBJson.RequireExactMembers(
                    owner,
                    "project_service_owner",
                    "schema",
                    "projectId",
                    "instanceId",
                    "processId",
                    "processStartUtcTicks",
                    "launchId",
                    "heartbeatUtc",
                    "heartbeatSequence",
                    "leaseState");
                RequireOwnerString(owner, "schema", OwnerSchema);
                RequireOwnerString(owner, "projectId", configuration.ProjectId);
                RequireOwnerString(owner, "instanceId", configuration.InstanceId);
                UnityResDBProtocol.RequireUuidV4(
                    UnityResDBJson.RequireString(owner, "launchId", "project_service_owner"),
                    "project_service_owner.launchId");
                UnityResDBProtocol.RequireSafeInteger(
                    owner,
                    "heartbeatSequence",
                    "project_service_owner");
                var leaseState = UnityResDBJson.RequireString(
                    owner,
                    "leaseState",
                    "project_service_owner");
                if (leaseState != "active" && leaseState != "stopped")
                {
                    throw new InvalidDataException("Project Service owner lease state is invalid.");
                }

                var processId = UnityResDBProtocol.RequireSafeInteger(
                    owner,
                    "processId",
                    "project_service_owner");
                var processStartTicks = UnityResDBJson.RequireInteger(
                    owner,
                    "processStartUtcTicks",
                    "project_service_owner");
                if (processId <= 0 || processId > int.MaxValue || processStartTicks <= 0)
                {
                    throw new InvalidDataException("Project Service owner process identity is invalid.");
                }

                Process process;
                try
                {
                    process = Process.GetProcessById((int)processId);
                }
                catch (ArgumentException)
                {
                    error = null;
                    return ServiceOwnerState.Absent;
                }

                using (process)
                {
                    if (process.HasExited)
                    {
                        error = null;
                        return ServiceOwnerState.Absent;
                    }

                    if (process.StartTime.ToUniversalTime().Ticks != processStartTicks)
                    {
                        throw new InvalidDataException(
                            "Project Service owner PID was reused by another process.");
                    }

                    var executable = process.MainModule == null
                        ? null
                        : process.MainModule.FileName;
                    if (!string.Equals(
                            Path.GetFullPath(executable ?? string.Empty),
                            runtime.EntryPointPath,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException(
                            "Project Service owner is not the selected project-local runtime.");
                    }

                    error = null;
                    return ServiceOwnerState.Active;
                }
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is InvalidOperationException ||
                exception is System.ComponentModel.Win32Exception ||
                exception is OverflowException)
            {
                error = exception.Message;
                return ServiceOwnerState.Uncertain;
            }
        }

        private static byte[] ReadOwner(string path)
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                path,
                ProjectRoot,
                "Project Service owner");
            var info = new FileInfo(UnityResDBAtomicFile.GetFileSystemPath(path));
            info.Refresh();
            if (!info.Exists || info.Length < 2 || info.Length > MaximumOwnerBytes)
            {
                throw new InvalidDataException(
                    "Project Service owner is missing, empty, or oversized.");
            }

            var bytes = new byte[checked((int)info.Length)];
            using (var stream = new FileStream(
                info.FullName,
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
                        throw new InvalidDataException(
                            "Project Service owner changed while being read.");
                    }

                    offset += read;
                }

                if (stream.ReadByte() != -1)
                {
                    throw new InvalidDataException(
                        "Project Service owner changed while being read.");
                }
            }

            return bytes;
        }

        private static void Launch(UnityResDBProjectRuntime runtime)
        {
            nextLaunchAt = EditorApplication.timeSinceStartup + LaunchRetrySeconds;
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = runtime.EntryPointPath,
                    Arguments = "service --project-root " + QuoteArgument(ProjectRoot),
                    WorkingDirectory = ProjectRoot,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                launchedProcess = Process.Start(startInfo);
                if (launchedProcess == null)
                {
                    throw new InvalidOperationException(
                        "The project-local Project Service process was not created.");
                }

                SetState("Starting", null);
                AppendLog(
                    "Started project-local Project Service PID " + launchedProcess.Id + ".");
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidOperationException ||
                exception is System.ComponentModel.Win32Exception)
            {
                launchedProcess?.Dispose();
                launchedProcess = null;
                SetState("Launch failed", exception.Message);
            }
        }

        private static void RequireOwnerString(
            IDictionary<string, object> owner,
            string name,
            string expected)
        {
            if (!string.Equals(
                    UnityResDBJson.RequireString(owner, name, "project_service_owner"),
                    expected,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Project Service owner " + name + " does not match this project.");
            }
        }

        private static void ReleaseExitedProcess()
        {
            if (launchedProcess == null)
            {
                return;
            }

            try
            {
                if (!launchedProcess.HasExited)
                {
                    return;
                }
            }
            catch
            {
            }

            launchedProcess.Dispose();
            launchedProcess = null;
        }

        private static void ReleaseProcessHandle()
        {
            launchedProcess?.Dispose();
            launchedProcess = null;
        }

        private static string QuoteArgument(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        private static void SetState(string value, string error)
        {
            state = value;
            lastError = error;
            if (!string.IsNullOrEmpty(error))
            {
                AppendLog(value + ": " + error);
            }
        }

        private static void AppendLog(string message)
        {
            if (string.IsNullOrEmpty(message) ||
                string.Equals(lastLogMessage, message, StringComparison.Ordinal))
            {
                return;
            }

            lastLogMessage = message;
            try
            {
                var logRoot = Path.Combine(ProjectRoot, "Library", "ResDB", "logs");
                Directory.CreateDirectory(logRoot);
                File.AppendAllText(
                    Path.Combine(logRoot, "project-service-supervisor.log"),
                    DateTime.UtcNow.ToString("O") + " " + message + Environment.NewLine);
            }
            catch
            {
            }
        }

        private enum ServiceOwnerState
        {
            Absent,
            Active,
            Uncertain
        }
    }
}
