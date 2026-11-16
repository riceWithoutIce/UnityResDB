#nullable disable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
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

        private static UnityResDBServiceChildProcess launchedProcess;
        private static double nextPollAt;
        private static double nextLaunchAt;
        private static string state = "Not initialized";
        private static string lastError;
        private static string lastLogMessage;
        private static bool readinessRequested;
        private static readonly UnityResDBServiceReadinessAttempt ReadinessAttempt =
            new UnityResDBServiceReadinessAttempt();
        private static Task<UnityResDBServiceReadinessProbeResult> readinessProbe;
        private static bool readinessEstablished;
        private static UnityResDBScopeReplacementOperation scopeOperation;
        private static string scopeRecoveryError;
        private static bool scopeResumeRequested;
        private static readonly UnityResDBServiceLaunchDisposition LaunchDisposition =
            new UnityResDBServiceLaunchDisposition();

        static UnityResDBProjectServiceSupervisor()
        {
            ProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            ControlStore = new UnityResDBExternalControlStore(ProjectRoot);
            try { new UnityResDBScopeServiceStop(ControlStore.Paths.ResDbRoot).RecoverInterrupted(); }
            catch (Exception error) { scopeRecoveryError = error.Message; }
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
            EditorApplication.quitting -= ReleaseProcessHandle;
            EditorApplication.quitting += ReleaseProcessHandle;
            AssemblyReloadEvents.beforeAssemblyReload += InterruptScopeOperation;
            EditorApplication.quitting += InterruptScopeOperation;
        }

        public static string State => state;

        public static string LastError => lastError;

        public static UnityResDBScopeReplacementOperation ScopeOperation => scopeOperation;
        public static bool ScopeOperationBusy => scopeOperation != null && !scopeOperation.Terminal;

        public static void BeginScopeReplacement(UnityResDBProjectBindingScopePreview preview)
        {
            if (ScopeOperationBusy) throw new InvalidOperationException("A scope replacement already owns supervision.");
            if (scopeRecoveryError != null) throw new InvalidOperationException("Scope lifecycle recovery failed: " + scopeRecoveryError);
            if (!UnityResDBProjectRuntime.TryResolve(ProjectRoot, out var runtime, out var error))
                throw new InvalidOperationException(error);
            scopeOperation = new UnityResDBScopeReplacementOperation(ControlStore, preview, Application.unityVersion, runtime.EntryPointPath);
            scopeResumeRequested = false;
            try { scopeOperation.Begin(); }
            catch (Exception failure) { scopeOperation.Cancel(); throw new InvalidOperationException("Scope replacement admission refused: " + failure.Message, failure); }
            nextPollAt = 0d;
        }

        public static void CancelScopeReplacement() => scopeOperation?.Cancel();

        private static void InterruptScopeOperation()
        {
            // No callback or serialized action survives reload. The immutable
            // cancel/outcome records make the late stop harmless; next domain
            // re-admits authoritative binding through ordinary readiness.
            scopeOperation?.Cancel();
        }

        public static void RequestServiceReadiness(bool bindingStateChanged = false)
        {
            if (bindingStateChanged)
            {
                readinessRequested = false;
                readinessProbe = null;
                readinessEstablished = false;
                ReadinessAttempt.Reset();
            }
            BeginReadinessAttempt();
        }

        public static void RetryService()
        {
            BeginReadinessAttempt();
        }

        public static void RecoverPublishedCommand()
        {
            LaunchDisposition.RequestRecovery();
            BeginReadinessAttempt(restartAttempt: true);
        }

        public static void NotifyImportObservation()
        {
            nextPollAt = 0d;
        }

        private static void BeginReadinessAttempt(bool restartAttempt = false)
        {
            if (readinessRequested && !restartAttempt)
            {
                nextPollAt = 0d;
                return;
            }
            readinessRequested = true;
            ReadinessAttempt.Reset();
            readinessProbe = null;
            readinessEstablished = false;
            nextLaunchAt = 0d;
            nextPollAt = 0d;
            SetState(
                EditorApplication.isCompiling || EditorApplication.isUpdating
                    ? "Waiting for Editor idle"
                    : "Service readiness requested",
                null);
        }

        private static void Poll()
        {
            if (scopeOperation != null && scopeOperation.SuppressesLaunch)
            {
                scopeOperation.Tick();
                SetState(scopeOperation.State, scopeOperation.Error);
                if (!scopeOperation.SuppressesLaunch)
                {
                    scopeResumeRequested = true;
                    RequestServiceReadiness(bindingStateChanged: true);
                }
                return;
            }
            if (scopeOperation != null && scopeOperation.AwaitingReadiness && !scopeResumeRequested)
            {
                scopeResumeRequested = true;
                RequestServiceReadiness(bindingStateChanged: true);
            }
            if (scopeOperation != null && scopeOperation.AwaitingReadiness && !readinessRequested)
            {
                if (readinessEstablished) scopeOperation.FinishReadiness(true, null);
                else scopeOperation.FinishReadiness(false, lastError ?? state);
            }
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
                if (readinessRequested)
                {
                    FinishReadinessFailure(
                        "Binding unavailable",
                        configurationError ?? "Initialize Project must commit a formal binding first.");
                }
                else
                {
                    SetState("Not initialized", configurationError);
                }
                ReleaseExitedProcess();
                return;
            }

            if (!configuration.IsFormalBinding ||
                !configuration.MatchesProject(ProjectRoot, Application.unityVersion))
            {
                readinessEstablished = false;
                var error = "Project Service formal binding does not match this project, package, or Unity version.";
                if (readinessRequested)
                {
                    FinishReadinessFailure("Binding conflict", error);
                }
                else
                {
                    SetState("Configuration invalid", error);
                }
                return;
            }

            if (!TryValidateAuthoritativeBinding(configuration, out var bindingError))
            {
                readinessEstablished = false;
                if (readinessRequested)
                {
                    FinishReadinessFailure("Binding conflict", bindingError);
                }
                else
                {
                    SetState("Configuration invalid", bindingError);
                }
                return;
            }

            var hasPendingIndex = ControlStore.TryReadCommand(
                UnityResDBExternalCommandSlot.Index,
                out var pendingIndex,
                out var pendingError) && pendingIndex != null;
            if (!string.IsNullOrEmpty(pendingError) ||
                (hasPendingIndex && !pendingIndex.Matches(configuration)))
            {
                SetStateOrFinishReadiness(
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
                SetStateOrFinishReadiness(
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
                SetStateOrFinishReadiness(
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
                SetStateOrFinishReadiness(
                    "Build profile claim invalid",
                    pendingProfileClaimError ??
                    "Build profile claim does not match the active project configuration.");
                return;
            }

            var hasPendingProfileActivation =
                hasPendingProfileRequest || hasPendingProfileClaim;

            UnityResDBExternalServiceStatus serviceStatus = null;
            var hasServiceStatus = ControlStore.TryReadStatus(
                out serviceStatus,
                out var serviceStatusError);
            var statusMatchesConfiguration = hasServiceStatus && serviceStatus != null &&
                string.IsNullOrEmpty(serviceStatusError) &&
                string.Equals(serviceStatus.ProjectId, configuration.ProjectId, StringComparison.Ordinal) &&
                string.Equals(serviceStatus.InstanceId, configuration.InstanceId, StringComparison.Ordinal) &&
                string.Equals(
                    serviceStatus.ConfigurationHash,
                    configuration.ConfigurationHash,
                    StringComparison.Ordinal);
            var publishedRecoveryRequired = statusMatchesConfiguration &&
                serviceStatus.HasPublishedCommandCompletionFailure;
            if (statusMatchesConfiguration &&
                serviceStatus.CommandCompletion == "completed")
            {
                LaunchDisposition.ObserveRecoveryCompleted();
            }

            var hasActiveGeneration = File.Exists(
                UnityResDBAtomicFile.GetFileSystemPath(
                    UnityResDBProjectRuntime.GetActiveGenerationPath(ProjectRoot)));
            var shouldStartForProcessing = UnityResDBProjectRuntime.ShouldStartService(
                    hasPendingIndex,
                    hasClaimedIndex,
                    hasPendingProfileActivation,
                    hasActiveGeneration);
            if (!readinessRequested && !readinessEstablished &&
                !shouldStartForProcessing)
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
                if (readinessRequested)
                {
                    FinishReadinessFailure("Runtime unavailable", runtimeError);
                }
                else
                {
                    SetState("Runtime unavailable", runtimeError);
                }
                return;
            }

            if (readinessRequested && !ReadinessAttempt.IsAdmitted)
            {
                ReadinessAttempt.Admit(EditorApplication.timeSinceStartup);
            }

            var launchedAlive = TryKeepLaunchedProcess(publishedRecoveryRequired);

            var ownerState = ObserveOwner(runtime, configuration, out var ownerError);
            if (ownerState == ServiceOwnerState.Active)
            {
                if (LaunchDisposition.Evaluate(
                        publishedRecoveryRequired,
                        ownerActive: true,
                        launchedChildActive: launchedAlive,
                        ordinaryStartEligible: shouldStartForProcessing,
                        readinessRequested: readinessRequested) ==
                    UnityResDBServiceLaunchDecision.WaitingForOwnerBeforeRecovery)
                {
                    SetState(
                        "Waiting for recovery owner",
                        "Published-command recovery is queued until the current matching " +
                        "Project Service owner exits; no second owner was started.");
                    return;
                }
                if (readinessRequested)
                {
                    PollReadinessProbe(configuration);
                }
                else if (readinessEstablished && !hasActiveGeneration &&
                    !shouldStartForProcessing)
                {
                    SetState("Service ready; first full index required", null);
                }
                else
                {
                    SetState(readinessEstablished ? "Service ready" : "Running", null);
                }
                return;
            }

            if (ownerState == ServiceOwnerState.Uncertain)
            {
                if (readinessRequested)
                {
                    FinishReadinessFailure("Owner conflict", ownerError);
                }
                else
                {
                    SetState("Owner validation failed", ownerError);
                }
                return;
            }

            var launchDecision = LaunchDisposition.Evaluate(
                publishedRecoveryRequired,
                ownerActive: false,
                launchedChildActive: launchedAlive,
                ordinaryStartEligible: shouldStartForProcessing,
                readinessRequested: readinessRequested);
            if (launchedAlive)
            {
                SetState(
                    launchDecision ==
                        UnityResDBServiceLaunchDecision.WaitingForOwnerBeforeRecovery
                        ? "Waiting for recovery owner"
                        : "Starting",
                    null);
                return;
            }
            if (launchDecision == UnityResDBServiceLaunchDecision.WaitingForRecovery)
            {
                var waitingError = statusMatchesConfiguration &&
                    !string.IsNullOrEmpty(serviceStatus.LastError)
                    ? serviceStatus.LastError
                    : "The published command requires the explicit Complete Published Command action.";
                if (readinessRequested)
                {
                    FinishReadinessFailure("Published command recovery required", waitingError);
                }
                else
                {
                    SetState("Waiting for published command recovery", waitingError);
                }
                return;
            }
            if (launchDecision == UnityResDBServiceLaunchDecision.RecoveryFailed)
            {
                if (readinessRequested)
                {
                    FinishReadinessFailure(
                        "Published command recovery failed",
                        LaunchDisposition.RecoveryFailure);
                }
                else
                {
                    SetState(
                        "Published command recovery failed",
                        LaunchDisposition.RecoveryFailure);
                }
                return;
            }

            if (readinessRequested && ReadinessAttempt.LaunchAttempted && !launchedAlive)
            {
                FinishReadinessFailure(
                    "Launch failed",
                    lastError ?? "Project Service exited before readiness was established.");
                return;
            }

            if (!readinessRequested && readinessEstablished &&
                !shouldStartForProcessing)
            {
                readinessEstablished = false;
                SetState("Waiting for first full index", null);
                return;
            }

            if (readinessRequested &&
                ReadinessAttempt.IsExpired(EditorApplication.timeSinceStartup))
            {
                FinishReadinessFailure(
                    "Readiness timeout",
                    "Project Service did not establish its matching query transport within 30 seconds.");
                return;
            }

            if (EditorApplication.timeSinceStartup < nextLaunchAt)
            {
                return;
            }

            if (readinessRequested)
            {
                if (!ReadinessAttempt.TryMarkLaunch())
                {
                    FinishReadinessFailure(
                        "Launch failed",
                        "The bounded readiness attempt already used its launch admission.");
                    return;
                }
            }
            var launchRecovery =
                launchDecision == UnityResDBServiceLaunchDecision.LaunchRecovery;
            Launch(runtime, launchRecovery);
            if (readinessRequested && launchedProcess == null)
            {
                FinishReadinessFailure(
                    "Launch failed",
                    lastError ?? "The Project Service process could not be started.");
            }
        }

        private static void PollReadinessProbe(
            UnityResDBExternalProjectConfiguration configuration)
        {
            if (ReadinessAttempt.IsExpired(EditorApplication.timeSinceStartup))
            {
                FinishReadinessFailure(
                    "Readiness timeout",
                    "Project Service ownership was valid, but its matching query transport " +
                    "did not become ready within 30 seconds.");
                return;
            }

            if (readinessProbe == null)
            {
                readinessProbe = ProbeReadinessAsync(configuration);
                SetState("Confirming query transport", null);
                return;
            }

            if (!readinessProbe.IsCompleted)
            {
                SetState("Confirming query transport", null);
                return;
            }

            UnityResDBServiceReadinessProbeResult result;
            try
            {
                result = readinessProbe.GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                result = new UnityResDBServiceReadinessProbeResult(
                    false,
                    true,
                    false,
                    exception.Message);
            }
            readinessProbe = null;
            if (result.Ready)
            {
                readinessRequested = false;
                ReadinessAttempt.Reset();
                readinessEstablished = true;
                SetState(
                    result.HasBaseline
                        ? "Service ready"
                        : "Service ready; first full index required",
                    null);
                return;
            }

            if (result.Retryable &&
                !ReadinessAttempt.IsExpired(EditorApplication.timeSinceStartup))
            {
                SetState("Confirming query transport", null);
                return;
            }

            FinishReadinessFailure("Readiness failed", result.Error);
        }

        private static async Task<UnityResDBServiceReadinessProbeResult> ProbeReadinessAsync(
            UnityResDBExternalProjectConfiguration configuration)
        {
            try
            {
                using (var cancellation = new CancellationTokenSource(
                    TimeSpan.FromSeconds(3)))
                {
                    var hasBaseline = await UnityResDBFormalBaseQueryRunner.ProbeReadinessAsync(
                        ProjectRoot, configuration, cancellation.Token,
                        new UnityResDBNamedPipeQueryTransport(2000)).ConfigureAwait(false);
                    return new UnityResDBServiceReadinessProbeResult(true, false, hasBaseline, null);
                }
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is TimeoutException ||
                exception is OperationCanceledException ||
                exception is ObjectDisposedException)
            {
                return new UnityResDBServiceReadinessProbeResult(
                    false,
                    true,
                    false,
                    exception.Message);
            }
            catch (Exception exception) when (
                exception is ArgumentException ||
                exception is InvalidDataException ||
                exception is OverflowException)
            {
                return new UnityResDBServiceReadinessProbeResult(
                    false,
                    false,
                    false,
                    exception.Message);
            }
        }

        private static void FinishReadinessFailure(string failedState, string error)
        {
            readinessRequested = false;
            ReadinessAttempt.Reset();
            readinessProbe = null;
            readinessEstablished = false;
            SetState(failedState, string.IsNullOrEmpty(error)
                ? "Project Service readiness failed without a diagnostic."
                : error);
        }

        private static void SetStateOrFinishReadiness(string failedState, string error)
        {
            if (readinessRequested)
            {
                FinishReadinessFailure(failedState, error);
            }
            else
            {
                SetState(failedState, error);
            }
        }

        private static bool TryValidateAuthoritativeBinding(
            UnityResDBExternalProjectConfiguration configuration,
            out string error)
        {
            try
            {
                var settings = UnityResDBProjectBindingSettings.Load(ProjectRoot);
                settings.RequireFormalProducerProtocol();
                if (!configuration.MatchesSettings(
                        settings.ProjectId,
                        settings.InstanceId,
                        settings.SettingsHash,
                        settings.Roots,
                        settings.Excludes))
                {
                    error =
                        "Project Service formal binding does not match authoritative settings.";
                    return false;
                }

                error = null;
                return true;
            }
            catch (Exception exception) when (
                exception is ArgumentException ||
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is System.Text.DecoderFallbackException ||
                exception is OverflowException)
            {
                error = "Authoritative Unity ResDB settings are unavailable or invalid. " +
                    exception.Message;
                return false;
            }
        }

        private static bool TryKeepLaunchedProcess(bool publishedRecoveryRequired)
        {
            if (launchedProcess == null)
            {
                return false;
            }

            try
            {
                if (launchedProcess.IsRunning)
                {
                    SetState("Starting", null);
                    return true;
                }

                if (!launchedProcess.TryObserveCompletion(out var completion))
                {
                    SetState("Collecting exit diagnostics", null);
                    return true;
                }

                var wasRecovery = launchedProcess.IsRecovery;
                launchedProcess.Dispose();
                launchedProcess = null;
                nextLaunchAt = EditorApplication.timeSinceStartup + LaunchRetrySeconds;
                if (wasRecovery && publishedRecoveryRequired)
                {
                    LaunchDisposition.RecordRecoveryFailure(completion.Diagnostic);
                }
                SetState(
                    wasRecovery && publishedRecoveryRequired
                        ? "Published command recovery failed"
                        : "Stopped",
                    completion.ExitCode == 0 && !publishedRecoveryRequired
                        ? null
                        : completion.Diagnostic);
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
            return ObserveOwner(
                ProjectRoot, UnityResDBProjectRuntime.GetServiceOwnerPath(ProjectRoot),
                runtime.EntryPointPath, configuration.ProjectId, configuration.InstanceId,
                out error);
        }

        // Explicit paths keep focused tests isolated from the Editor's bound project.
        internal static ServiceOwnerState ObserveOwner(
            string projectRoot, string ownerPath, string entryPointPath,
            string projectId, string instanceId, out string error,
            Func<int, Process> findProcess = null)
        {
            try
            {
                var bytes = ReadOwner(ownerPath, projectRoot);
                if (bytes == null)
                {
                    error = null;
                    return ServiceOwnerState.Absent;
                }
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
                RequireOwnerString(owner, "projectId", projectId);
                RequireOwnerString(owner, "instanceId", instanceId);
                UnityResDBProtocol.RequireUuidV4(
                    UnityResDBJson.RequireString(owner, "launchId", "project_service_owner"),
                    "project_service_owner.launchId");
                UnityResDBProtocol.RequireSafeInteger(
                    owner,
                    "heartbeatSequence",
                    "project_service_owner");
                var heartbeat = UnityResDBJson.RequireString(
                    owner, "heartbeatUtc", "project_service_owner");
                if (!DateTimeOffset.TryParseExact(heartbeat,
                        new[] { "yyyy-MM-dd'T'HH:mm:ss'Z'", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
                            "yyyy-MM-dd'T'HH:mm:sszzz", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz" },
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.AssumeUniversal, out var heartbeatUtc) ||
                    heartbeatUtc.Offset != TimeSpan.Zero ||
                    !(heartbeat.EndsWith("Z", StringComparison.Ordinal) ||
                      heartbeat.EndsWith("+00:00", StringComparison.Ordinal)))
                {
                    throw new InvalidDataException("Project Service owner heartbeat is invalid.");
                }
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
                if (processId <= 0 || processId > int.MaxValue || processStartTicks <= 0 ||
                    processStartTicks > DateTime.MaxValue.Ticks)
                {
                    throw new InvalidDataException("Project Service owner process identity is invalid.");
                }

                // A stopped identity is historical, even if its PID has since been reused.
                // This observation never authorizes bypassing the exclusive file lease.
                if (leaseState == "stopped")
                {
                    error = null;
                    return ServiceOwnerState.Absent;
                }

                Process process;
                try
                {
                    process = (findProcess ?? Process.GetProcessById)((int)processId);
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
                        error = null;
                        return ServiceOwnerState.Absent;
                    }

                    var executable = process.MainModule == null
                        ? null
                        : process.MainModule.FileName;
                    if (!string.Equals(
                            Path.GetFullPath(executable ?? string.Empty),
                            entryPointPath,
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
                if (exception.Data.Contains("owner_snapshot_cleanup_error"))
                    error += "; owner snapshot cleanup: " + exception.Data["owner_snapshot_cleanup_error"];
                return ServiceOwnerState.Uncertain;
            }
        }

        private static byte[] ReadOwner(string path, string projectRoot) =>
            UnityResDBOwnerSnapshot.With(path, () => ReadOwnerHeld(path, projectRoot));

        private static byte[] ReadOwnerHeld(string path, string projectRoot)
        {
            if (!File.Exists(UnityResDBAtomicFile.GetFileSystemPath(path))) return null;
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                path,
                projectRoot,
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

        private static void Launch(
            UnityResDBProjectRuntime runtime,
            bool recoverPublishedCommand)
        {
            nextLaunchAt = EditorApplication.timeSinceStartup + LaunchRetrySeconds;
            try
            {
                var options = UnityResDBServiceCommandOptions.Create(
                    ProjectRoot,
                    recoverPublishedCommand,
                    formalBase: true);
                launchedProcess = UnityResDBServiceChildProcess.Start(
                    runtime.EntryPointPath,
                    options,
                    ProjectRoot);
                if (recoverPublishedCommand)
                {
                    LaunchDisposition.MarkRecoveryLaunchStarted();
                }

                SetState("Starting", null);
                AppendLog(
                    "Started project-local Project Service PID " + launchedProcess.ProcessId +
                    (recoverPublishedCommand ? " for published-command recovery." : "."));
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidOperationException ||
                exception is System.ComponentModel.Win32Exception)
            {
                launchedProcess?.Dispose();
                launchedProcess = null;
                if (recoverPublishedCommand)
                {
                    LaunchDisposition.RecordRecoveryFailure(exception.Message);
                }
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
                if (launchedProcess.IsRunning)
                {
                    return;
                }
                if (!launchedProcess.TryObserveCompletion(out var completion))
                {
                    return;
                }
                if (completion.ExitCode != 0)
                {
                    SetState("Stopped", completion.Diagnostic);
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

        internal enum ServiceOwnerState
        {
            Absent,
            Active,
            Uncertain
        }

        private sealed class UnityResDBServiceReadinessProbeResult
        {
            public UnityResDBServiceReadinessProbeResult(
                bool ready,
                bool retryable,
                bool hasBaseline,
                string error)
            {
                Ready = ready;
                Retryable = retryable;
                HasBaseline = hasBaseline;
                Error = error;
            }

            public bool Ready { get; }

            public bool Retryable { get; }

            public bool HasBaseline { get; }

            public string Error { get; }
        }
    }
}
