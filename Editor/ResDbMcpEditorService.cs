using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.ResDb
{
    [InitializeOnLoad]
    internal static class ResDbMcpEditorService
    {
        private const string EnabledKey = "ResDb.Mcp.Enabled";
        private const string PortKey = "ResDb.Mcp.Port";
        private const string AutoStartCheckedKey = "ResDb.Mcp.AutoStartChecked";
        private static readonly object gate = new object();
        private static readonly Queue<Capture> captures = new Queue<Capture>();
        private sealed class Capture
        {
            public CancellationToken Token;
            public TaskCompletionSource<ResDbQueryState> Result = new TaskCompletionSource<ResDbQueryState>(TaskCreationOptions.RunContinuationsAsynchronously);
        }
        private static ResDbMcpHttpServer server;
        private static Task stopping = Task.CompletedTask;
        private static string instance, project, sqlite, data, credential;
        private static bool shuttingDown;
        internal static string Endpoint => server?.Endpoint;
        internal static string InstanceId => instance;
        internal static string Error { get; private set; }
        internal static string PortChangeNotice { get; private set; }
        internal static bool PortConflict { get; private set; }
        internal static int SessionCount => server?.SessionCount ?? 0;
        internal static bool IsStopping => !stopping.IsCompleted;
        internal static string AccessToken => credential;

        static ResDbMcpEditorService()
        {
            EditorApplication.update += Update;
            AssemblyReloadEvents.beforeAssemblyReload += Shutdown;
            EditorApplication.quitting += Shutdown;
            EditorApplication.delayCall += Restore;
        }

        private static void Restore()
        {
            if (SessionState.GetBool(EnabledKey, false))
            {
                StartCore(SessionState.GetInt(PortKey, ResDbMcpProjectConnection.DefaultPort), manual: false);
                return;
            }

            RestoreProjectAutoStart(Application.isBatchMode);
        }

        private static void RestoreProjectAutoStart(bool isBatchMode)
        {
            if (isBatchMode || SessionState.GetBool(AutoStartCheckedKey, false)) return;
            SessionState.SetBool(AutoStartCheckedKey, true);

            try
            {
                ResDbMcpProjectConnection.RecoverPortChange();
                if (ResDbMcpProjectConnection.AutoStartPreference != true) return;
                StartCore(ResDbMcpProjectConnection.GetAutoStartPort(), manual: false);
            }
            catch (Exception exception)
            {
                ReportStartupFailure("automatic startup configuration", exception);
            }
        }

        // Editor-thread-only API.
        internal static bool Start(int port) => StartCore(port, manual: true);
        internal static bool ChangePortAndStart() => StartCore(0, manual: true, changeFixedPort: true);

        private static bool StartCore(int port, bool manual, bool changeFixedPort = false)
        {
            if (server != null) return true;
            if (shuttingDown || !stopping.IsCompleted) { Error = "Service is still stopping."; return false; }
            SessionState.SetBool(AutoStartCheckedKey, true);
            PortConflict = false;
            PortChangeNotice = null;
            ResDbMcpHttpServer candidate = null;
            string stage = "project connection preparation";
            bool wroteAutoStart = false;
            bool clearedPendingPort = false;
            try
            {
                data = ResDbMcpProjectConnection.DataDirectory;
                bool recovered = ResDbMcpProjectConnection.RecoverPortChange();
                if (changeFixedPort || recovered) port = ResDbMcpProjectConnection.Port;
                bool configured = manual && ResDbMcpProjectConnection.IsInitialized && port == ResDbMcpProjectConnection.Port;
                if (changeFixedPort && !configured)
                    throw new InvalidOperationException("The configured MCP connection is incomplete. Check Connection settings before retrying.");
                bool pendingPort = configured && ResDbMcpProjectConnection.HasPendingPort;
                bool enableAutoStart = configured && !changeFixedPort &&
                    ResDbMcpProjectConnection.AutoStartPreference == null;
                credential = ResDbMcpProjectConnection.Prepare(port, allowCredentialCreation: manual && !changeFixedPort);
                stage = "project identity loading";
                project = ReadProjectId();
                instance = Guid.NewGuid().ToString("N");
                stage = "MCP listener startup";
                sqlite = Path.Combine(ResDbService.Paths.InstallRoot, "Editor", "Plugins", "Windows", "x64", ResDbNativeSqliteConnection.RequiredFileName);
                int boundPort = port;
                if (!changeFixedPort) candidate = TryStartListener(port);
                if (candidate == null)
                {
                    PortConflict = true;
                    if (!pendingPort && !changeFixedPort)
                        throw new InvalidOperationException("The saved MCP port is in use.");
                    foreach (int alternative in ResDbMcpProjectConnection.CandidatePorts(port))
                    {
                        candidate = TryStartListener(alternative);
                        if (candidate == null) continue;
                        boundPort = alternative;
                        break;
                    }
                    if (candidate == null)
                        throw new InvalidOperationException("No available MCP port was found. Free a local port and try again.");
                }

                stage = "project discovery persistence";
                void Publish()
                {
                    if (enableAutoStart)
                    {
                        ResDbMcpProjectConnection.SetAutoStartPreference(true);
                        wroteAutoStart = true;
                    }
                    if (pendingPort)
                    {
                        ResDbMcpProjectConnection.SetPortPending(false);
                        clearedPendingPort = true;
                    }
                    // Discovery is published only after the bound port and project files agree.
                    File.WriteAllText(Path.Combine(data, "endpoint.json"), JsonUtility.ToJson(new Discovery {
                        endpoint = candidate.Endpoint, project_id = project, service_instance_id = instance, protocol = "2025-11-25"
                    }, true));
                }

                if (boundPort != port)
                {
                    stage = "project port change";
                    ResDbMcpProjectConnection.CommitPortChange(port, boundPort, Publish);
                    PortChangeNotice = $"MCP now uses port {boundPort}. Reload the project MCP connection in any open Codex session to use the new address.";
                }
                else
                {
                    if (manual) ResDbMcpProjectConnection.SavePort(port);
                    Publish();
                }

                server = candidate;
                SessionState.SetInt(PortKey, boundPort);
                SessionState.SetBool(EnabledKey, true);
                PortConflict = false;
                Error = null;
                return true;
            }
            catch (Exception exception)
            {
                if (candidate != null) stopping = candidate.StopAsync();
                credential = null;
                SessionState.SetBool(EnabledKey, false);
                try
                {
                    if (clearedPendingPort) ResDbMcpProjectConnection.SetPortPending(true);
                    if (wroteAutoStart) ResDbMcpProjectConnection.ClearAutoStartPreference();
                }
                catch (Exception cleanup) when (cleanup is IOException || cleanup is UnauthorizedAccessException)
                {
                    exception = new IOException(ResDbMcpProjectConnection.PortChangeRecoveryError, cleanup);
                }
                ReportStartupFailure(stage, exception);
                return false;
            }
        }

        private static ResDbMcpHttpServer TryStartListener(int port)
        {
            var listener = new ResDbMcpHttpServer(port, credential, ResDbVersion.Details.Version, Dispatch);
            try
            {
                listener.Start();
                return listener;
            }
            catch (Exception exception)
            {
                _ = listener.StopAsync();
                if (ResDbMcpProjectConnection.IsPortInUse(exception, port)) return null;
                throw;
            }
        }

        private static void ReportStartupFailure(string stage, Exception exception)
        {
            try { File.Delete(Path.Combine(ResDbMcpProjectConnection.DataDirectory, "endpoint.json")); }
            catch { /* Failure remains visible through the startup error; stale discovery is never treated as online. */ }
            Error = FormatStartupFailure(stage, exception);
            Debug.LogError(Error);
        }

        private static string FormatStartupFailure(string stage, Exception exception)
        {
            // Only known product messages are safe to show; exception text may contain file contents or credentials.
            string detail = "";
            switch (exception.Message)
            {
                case "Invalid project-local MCP port. Restore the port file or reset the connection.":
                case "Invalid MCP automatic startup state. Reset the connection explicitly.":
                case "The configured MCP connection is incomplete. Check Connection settings before retrying.":
                case "The project MCP credential is missing. Reset the connection explicitly.":
                case "The Codex connection uses different settings. Stop and reset the connection before changing its port.":
                case "Invalid MCP credential. Reset the connection explicitly.":
                case "Project credential could not be protected or decrypted. Reset the connection explicitly.":
                case "The managed Codex section was changed. Review it before resetting or initializing.":
                case "An existing ResDB entry or complex Codex configuration needs manual review; no configuration was changed.":
                case "Project Codex configuration is too large to initialize safely.":
                case "The managed Codex section was changed. Review it before changing its port.":
                case "The saved MCP port is in use.":
                case "No available MCP port was found. Free a local port and try again.":
                case ResDbMcpProjectConnection.PortChangeRecoveryError:
                    detail = " " + exception.Message;
                    break;
            }
            string recovery = exception is System.Net.Sockets.SocketException
                ? "Check local listener permissions and retry Start"
                : exception is UnauthorizedAccessException
                    ? "Check project-local file permissions and retry Start"
                    : exception is System.Security.Cryptography.CryptographicException
                        ? "Reset and explicitly initialize the project connection for the current Windows user"
                        : stage == "project identity loading"
                            ? "Check project-id.txt in the project-local ResDB MCP data directory; preserve the existing data before repairing it"
                            : stage == "MCP listener startup"
                                ? "Check whether another listener is using the selected port and whether local listener permissions allow startup"
                                : "Review the project-local Codex configuration, port and credential files before retrying Start";
            return "MCP startup failed during " + stage + ": " + exception.GetType().Name + "." + detail + " " + recovery + ".";
        }

        internal static Task Stop()
        {
            SessionState.SetBool(EnabledKey, false);
            SessionState.SetBool(AutoStartCheckedKey, true);
            return StopCore();
        }

        private static Task StopCore()
        {
            lock (gate)
                while (captures.Count > 0) captures.Dequeue().Result.TrySetException(new ResDbScheduleException("service_stopping"));
            ResDbMcpHttpServer current = server; server = null; credential = null;
            if (current != null) stopping = current.StopAsync();
            try
            {
                if (data != null) File.Delete(Path.Combine(data, "endpoint.json"));
            }
            catch { Error = "Service stopped; local discovery cleanup was incomplete."; }
            return stopping;
        }

        private static async Task<ResDbQueryResponse> Dispatch(ResDbQueryRequest request, CancellationToken cancellation)
        {
            var pending = new Capture { Token = cancellation };
            lock (gate)
            {
                if (shuttingDown || server == null) throw new ResDbScheduleException("service_stopping");
                if (captures.Count >= 32) throw new ResDbScheduleException("queue_full");
                captures.Enqueue(pending);
            }
            using (cancellation.Register(() => pending.Result.TrySetCanceled()))
            {
                ResDbQueryState snapshot = await pending.Result.Task.ConfigureAwait(false);
                cancellation.ThrowIfCancellationRequested();
                return new ResDbReadOnlyQuery(snapshot, project, instance,
                    (path, readOnly) => new ResDbNativeSqliteConnection(sqlite, path, readOnly)).Execute(request, cancellation);
            }
        }

        private static void Update()
        {
            // At most one cheap snapshot per Editor tick; all SQLite work runs on the scheduler worker.
            Capture pending = null;
            lock (gate) if (captures.Count > 0) pending = captures.Dequeue();
            if (pending == null) return;
            if (pending.Token.IsCancellationRequested) pending.Result.TrySetCanceled();
            else if (server == null || shuttingDown) pending.Result.TrySetException(new ResDbScheduleException("service_stopping"));
            else pending.Result.TrySetResult(ResDbService.CaptureReadOnlyQueryState());
        }

        private static void Shutdown()
        {
            shuttingDown = true;
            EditorApplication.update -= Update; EditorApplication.delayCall -= Restore;
            Task complete = StopCore();
            // Captures have already been completed, so no worker needs the Editor thread to finish shutdown.
            try { if (!complete.Wait(12000)) Debug.LogWarning("ResDB MCP shutdown exceeded its wait budget."); }
            catch { Debug.LogWarning("ResDB MCP shutdown did not complete cleanly."); }
        }

        private static string ReadProjectId()
        {
            string path = Path.Combine(data, "project-id.txt");
            if (File.Exists(path))
            {
                if (new FileInfo(path).Length > 128) throw new InvalidDataException();
                string value = File.ReadAllText(path).Trim(); if (Guid.TryParseExact(value, "N", out _)) return value;
                throw new InvalidDataException();
            }
            string created = Guid.NewGuid().ToString("N"); File.WriteAllText(path, created); return created;
        }

        [Serializable] private sealed class Discovery { public string endpoint, project_id, service_instance_id, protocol; }

    }
}
