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
            if (SessionState.GetBool(EnabledKey, false)) Start(SessionState.GetInt(PortKey, 18766));
        }

        [MenuItem("Tools/ResDB MCP/Start")]
        private static void StartMenu() { Start(ResDbMcpProjectConnection.Port); }
        [MenuItem("Tools/ResDB MCP/Stop")]
        private static void StopMenu() { Stop(); }
        [MenuItem("Tools/ResDB MCP/Connection")]
        private static void ConnectionMenu() { ResDbWindow.OpenMcp(); }

        // Editor-thread-only API. No automatic index build, package switch or client config edit.
        internal static bool Start(int port)
        {
            if (server != null) return true;
            if (shuttingDown || !stopping.IsCompleted) { Error = "Service is still stopping."; return false; }
            ResDbMcpHttpServer candidate = null;
            try
            {
                credential = ResDbMcpProjectConnection.Prepare(port);
                data = ResDbMcpProjectConnection.DataDirectory;
                project = ReadProjectId();
                instance = Guid.NewGuid().ToString("N");
                sqlite = Path.Combine(ResDbService.Paths.InstallRoot, "Editor", "Plugins", "Windows", "x64", ResDbNativeSqliteConnection.RequiredFileName);
                candidate = new ResDbMcpHttpServer(port, credential, ResDbVersion.Details.Version, Dispatch);
                candidate.Start();
                // Write discovery only after listening. No credential is stored in discovery, URL or logs.
                ResDbMcpProjectConnection.SavePort(port);
                File.WriteAllText(Path.Combine(data, "endpoint.json"), JsonUtility.ToJson(new Discovery {
                    endpoint = candidate.Endpoint, project_id = project, service_instance_id = instance, protocol = "2025-11-25"
                }, true));
                server = candidate; SessionState.SetInt(PortKey, port); SessionState.SetBool(EnabledKey, true); Error = null;
                return true;
            }
            catch (Exception)
            {
                if (candidate != null) stopping = candidate.StopAsync();
                try
                {
                    if (data != null) File.Delete(Path.Combine(data, "endpoint.json"));
                }
                catch { /* Failure remains visible through the startup error; stale discovery is never treated as online. */ }
                credential = null; Error = "MCP startup failed. Check the port and project-local data permissions.";
                SessionState.SetBool(EnabledKey, false); return false;
            }
        }

        internal static Task Stop()
        {
            SessionState.SetBool(EnabledKey, false);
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
