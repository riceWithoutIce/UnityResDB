using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
internal static class UnityMcpProjectBootstrap
{
    private const string ServiceLocatorTypeName =
        "MCPForUnity.Editor.Services.MCPServiceLocator, MCPForUnity.Editor";
    private const string TransportModeTypeName =
        "MCPForUnity.Editor.Services.Transport.TransportMode, MCPForUnity.Editor";
    private const string EditorConfigurationCacheTypeName =
        "MCPForUnity.Editor.Services.EditorConfigurationCache, MCPForUnity.Editor";

    private const string UpstreamAutoConfigSessionGuard =
        "MCPForUnity.StartupConfigRewrite.Ran";
    private const string UpstreamHttpAutoStartSessionGuard =
        "HttpAutoStartHandler.SessionInitialized";
    private const string UpstreamHttpConnectPendingKey =
        "HttpAutoStartHandler.ConnectPending";
    private const string UpstreamHttpResumeSessionKey =
        "MCPForUnity.ResumeHttpAfterReload";

    private const string UseHttpTransportPrefKey =
        "MCPForUnity.UseHttpTransport";
    private const string HttpTransportScopePrefKey =
        "MCPForUnity.HttpTransportScope";
    private const string HttpBaseUrlPrefKey =
        "MCPForUnity.HttpUrl";

    private const string ServerVersion = "10.1.0";
    private const string HttpBaseUrl = "http://127.0.0.1:8080";
    private const int HttpPort = 8080;
    private const double RetryIntervalSeconds = 0.5d;
    private const double RetryWindowSeconds = 300d;
    private const int MaxLaunchAttempts = 3;

    private static readonly string RuntimeRoot = Path.GetFullPath(Path.Combine(
        Application.dataPath,
        "../Library/MCPForUnity"));
    private static readonly string StatusDirectory = Path.Combine(RuntimeRoot, "State");
    private static readonly string LogDirectory = Path.Combine(RuntimeRoot, "Logs");
    private static readonly string UvCacheDirectory = Path.Combine(RuntimeRoot, "uv-cache");
    private static readonly string ScopedAppDataDirectory = Path.Combine(RuntimeRoot, "AppData");
    private static readonly string ScopedLocalAppDataDirectory = Path.Combine(RuntimeRoot, "LocalAppData");
    private static readonly string ServerPidPath = Path.Combine(
        RuntimeRoot,
        "RunState",
        $"mcp_http_{HttpPort}.pid");
    private static readonly string LauncherPidPath = Path.Combine(
        RuntimeRoot,
        "RunState",
        $"mcp_http_{HttpPort}.launcher.pid");
    private static readonly string ServerLaunchLogPath = Path.Combine(
        LogDirectory,
        $"server-launch-{HttpPort}.log");
    private static readonly string BootstrapLogPath = Path.Combine(
        LogDirectory,
        "project-bootstrap.log");

    private static readonly double RetryDeadline;
    private static double nextAttemptAt;
    private static int launchAttempts;
    private static bool serverStartRequested;
    private static Process launcherProcess;
    private static Task<bool> bridgeStartTask;

    static UnityMcpProjectBootstrap()
    {
        if (!IsMainEditorProcess())
        {
            return;
        }

        // This project owns client configuration and server startup explicitly.
        SessionState.SetBool(UpstreamAutoConfigSessionGuard, true);
        SessionState.SetBool(UpstreamHttpAutoStartSessionGuard, true);
        SessionState.EraseBool(UpstreamHttpConnectPendingKey);
        SessionState.EraseBool(UpstreamHttpResumeSessionKey);

        ConfigureUnityProcessEnvironment();
        RetryDeadline = EditorApplication.timeSinceStartup + RetryWindowSeconds;
        EditorApplication.update += EnsureBridgeStarted;
        AssemblyReloadEvents.beforeAssemblyReload += StopPolling;
        EditorApplication.quitting += OnEditorQuitting;
        AppendLog("Configured project-local MCP runtime directories; waiting for the HTTP bridge.");
    }

    [UnityEditor.Callbacks.DidReloadScripts(-10000)]
    private static void ReapplyProjectClientConfigGuard()
    {
        if (IsMainEditorProcess())
        {
            SessionState.SetBool(UpstreamAutoConfigSessionGuard, true);
        }
    }

    private static bool IsMainEditorProcess()
    {
        if (UnityEditorInternal.InternalEditorUtility.inBatchMode)
        {
            return false;
        }

        try
        {
            var method = typeof(AssetDatabase).GetMethod(
                "IsAssetImportWorkerProcess",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (method != null &&
                method.GetParameters().Length == 0 &&
                method.Invoke(null, null) is bool isWorker &&
                isWorker)
            {
                return false;
            }
        }
        catch
        {
        }

        var commandLine = Environment.CommandLine ?? string.Empty;
        return commandLine.IndexOf("-importWorker", StringComparison.OrdinalIgnoreCase) < 0 &&
               commandLine.IndexOf("AssetImportWorker", StringComparison.OrdinalIgnoreCase) < 0;
    }

    private static void ConfigureUnityProcessEnvironment()
    {
        Directory.CreateDirectory(StatusDirectory);
        Directory.CreateDirectory(LogDirectory);
        Directory.CreateDirectory(UvCacheDirectory);
        Directory.CreateDirectory(ScopedAppDataDirectory);
        Directory.CreateDirectory(ScopedLocalAppDataDirectory);
        Directory.CreateDirectory(Path.GetDirectoryName(ServerPidPath));

        SetProcessEnvironment("UNITY_MCP_STATUS_DIR", StatusDirectory);
        SetProcessEnvironment("UNITY_MCP_LOG_DIR", LogDirectory);
        SetProcessEnvironment("UNITY_MCP_DISABLE_TELEMETRY", "1");
        SetProcessEnvironment("MCP_DISABLE_TELEMETRY", "1");
        SetProcessEnvironment("DISABLE_TELEMETRY", "1");
    }

    private static void SetProcessEnvironment(string name, string value)
    {
        Environment.SetEnvironmentVariable(name, value, EnvironmentVariableTarget.Process);
    }

    private static void EnsureBridgeStarted()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            return;
        }

        var now = EditorApplication.timeSinceStartup;
        if (now < nextAttemptAt)
        {
            return;
        }

        nextAttemptAt = now + RetryIntervalSeconds;

        var serviceLocatorType = Type.GetType(ServiceLocatorTypeName, throwOnError: false);
        var transportModeType = Type.GetType(TransportModeTypeName, throwOnError: false);
        if (serviceLocatorType == null || transportModeType == null)
        {
            if (now >= RetryDeadline)
            {
                AppendLog("MCP for Unity was not loaded before the bootstrap retry window expired.");
                StopPolling();
            }

            return;
        }

        try
        {
            var transportManager = serviceLocatorType.GetProperty(
                "TransportManager",
                BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            if (transportManager == null)
            {
                AppendLog("MCP for Unity transport manager was not found in the loaded package.");
                StopPolling();
                return;
            }

            if (!EnsureOwnedServerReady(now))
            {
                return;
            }

            EnsureHttpTransportStarted(transportManager, transportModeType);
        }
        catch (TargetInvocationException exception)
        {
            AppendLog("Failed to start the HTTP bridge: " +
                      (exception.InnerException?.Message ?? exception.Message));
        }
        catch (Exception exception)
        {
            AppendLog("Failed to start the HTTP bridge: " + exception.Message);
        }

        CheckRetryDeadline(now);
    }

    private static bool EnsureOwnedServerReady(double now)
    {
        if (IsPortOpen(HttpPort))
        {
            if (IsOwnedServerHealthy())
            {
                return true;
            }

            if (serverStartRequested || IsLauncherProcessAlive())
            {
                CheckRetryDeadline(now);
                return false;
            }

            AppendLog(
                $"Refused to attach to port {HttpPort}: it is not the project-owned MCP for Unity {ServerVersion} server.");
            StopPolling();
            return false;
        }

        if (serverStartRequested)
        {
            if (HasLauncherExited())
            {
                serverStartRequested = false;
                nextAttemptAt = now + 2d;
            }

            CheckRetryDeadline(now);
            return false;
        }

        if (IsLauncherProcessAlive() || IsOwnedServerProcessAlive())
        {
            CheckRetryDeadline(now);
            return false;
        }

        DeleteFileBestEffort(ServerPidPath);
        DeleteFileBestEffort(LauncherPidPath);

        if (launchAttempts >= MaxLaunchAttempts)
        {
            AppendLog($"MCP for Unity server launch failed after {MaxLaunchAttempts} attempts.");
            StopPolling();
            return false;
        }

        launchAttempts++;
        serverStartRequested = StartProjectServer();
        if (!serverStartRequested)
        {
            nextAttemptAt = now + 2d;
        }

        CheckRetryDeadline(now);
        return false;
    }

    private static bool StartProjectServer()
    {
        var uvxPath = FindUvxPath();
        if (string.IsNullOrEmpty(uvxPath))
        {
            AppendLog("uvx.exe was not found. Install uv before starting the project MCP server.");
            return false;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ServerPidPath));
            Directory.CreateDirectory(LogDirectory);
            File.WriteAllText(ServerLaunchLogPath, string.Empty);

            var instanceToken = Guid.NewGuid().ToString("N");
            var command =
                $"{QuoteForCmd(uvxPath)} --python 3.12 --from mcpforunityserver=={ServerVersion} " +
                $"mcp-for-unity --transport http --http-url {HttpBaseUrl} " +
                $"--project-scoped-tools --pidfile {QuoteForCmd(ServerPidPath)} " +
                $"--unity-instance-token {instanceToken}";
            var redirectCommand = $"{command} >> {QuoteForCmd(ServerLaunchLogPath)} 2>&1";
            var startInfo = new ProcessStartInfo
            {
                FileName = Environment.GetEnvironmentVariable("COMSPEC") ?? "cmd.exe",
                Arguments = $"/d /s /c \"{redirectCommand}\"",
                WorkingDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "..")),
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            };

            ConfigureServerEnvironment(startInfo);
            launcherProcess = Process.Start(startInfo);
            if (launcherProcess == null)
            {
                AppendLog("Failed to create the project-local MCP server process.");
                return false;
            }

            File.WriteAllText(LauncherPidPath, launcherProcess.Id.ToString());
            AppendLog(
                $"Started project-local MCP for Unity {ServerVersion} launcher (PID {launcherProcess.Id}).");
            return true;
        }
        catch (Exception exception)
        {
            AppendLog("Failed to launch the project-local MCP server: " + exception.Message);
            return false;
        }
    }

    private static void ConfigureServerEnvironment(ProcessStartInfo startInfo)
    {
        var sharedUvPythonDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "uv",
            "python");

        SetChildEnvironment(startInfo, "APPDATA", ScopedAppDataDirectory);
        SetChildEnvironment(startInfo, "LOCALAPPDATA", ScopedLocalAppDataDirectory);
        SetChildEnvironment(startInfo, "UV_CACHE_DIR", UvCacheDirectory);
        SetChildEnvironment(startInfo, "UV_PYTHON_INSTALL_DIR", sharedUvPythonDirectory);
        SetChildEnvironment(startInfo, "UV_PYTHON_DOWNLOADS", "never");
        SetChildEnvironment(startInfo, "UNITY_MCP_STATUS_DIR", StatusDirectory);
        SetChildEnvironment(startInfo, "UNITY_MCP_LOG_DIR", LogDirectory);
        SetChildEnvironment(startInfo, "UNITY_MCP_HTTP_URL", HttpBaseUrl);
        SetChildEnvironment(startInfo, "UNITY_MCP_PROJECT_SCOPED_TOOLS", "true");
        SetChildEnvironment(startInfo, "UNITY_MCP_DISABLE_TELEMETRY", "1");
        SetChildEnvironment(startInfo, "MCP_DISABLE_TELEMETRY", "1");
        SetChildEnvironment(startInfo, "DISABLE_TELEMETRY", "1");
        SetChildEnvironment(startInfo, "PYTHONUTF8", "1");
        SetChildEnvironment(startInfo, "NO_COLOR", "1");
    }

    private static void SetChildEnvironment(ProcessStartInfo startInfo, string name, string value)
    {
        startInfo.EnvironmentVariables[name] = value;
    }

    private static string FindUvxPath()
    {
        var executableName = Application.platform == RuntimePlatform.WindowsEditor
            ? "uvx.exe"
            : "uvx";
        var pathValue = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var rawDirectory in pathValue.Split(Path.PathSeparator))
        {
            if (string.IsNullOrWhiteSpace(rawDirectory))
            {
                continue;
            }

            var candidate = Path.Combine(rawDirectory.Trim(), executableName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var candidates = new[]
        {
            Path.Combine(userProfile, ".local", "bin", executableName),
            Path.Combine(localAppData, "Programs", "uv", executableName),
            Path.Combine(localAppData, "Microsoft", "WinGet", "Links", executableName),
            Path.Combine(programFiles, "uv", executableName),
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static void EnsureHttpTransportStarted(object transportManager, Type transportModeType)
    {
        var httpMode = Enum.Parse(transportModeType, "Http");
        var isRunningMethod = transportManager.GetType().GetMethod(
            "IsRunning",
            BindingFlags.Public | BindingFlags.Instance,
            null,
            new[] { transportModeType },
            null);
        var startAsyncMethod = transportManager.GetType().GetMethod(
            "StartAsync",
            BindingFlags.Public | BindingFlags.Instance,
            null,
            new[] { transportModeType },
            null);
        if (isRunningMethod == null || startAsyncMethod == null)
        {
            AppendLog("MCP for Unity HTTP transport API was not found in the loaded package.");
            StopPolling();
            return;
        }

        if ((bool)isRunningMethod.Invoke(transportManager, new[] { httpMode }))
        {
            AppendLog("Project-local HTTP server and Unity bridge are running.");
            StopPolling();
            return;
        }

        if (bridgeStartTask == null)
        {
            bridgeStartTask = StartBridgeWithScopedPreferences(
                transportManager,
                startAsyncMethod,
                httpMode);
            return;
        }

        if (!bridgeStartTask.IsCompleted)
        {
            return;
        }

        if (bridgeStartTask.Status == TaskStatus.RanToCompletion && bridgeStartTask.Result)
        {
            AppendLog("Project-local HTTP server and Unity bridge are running.");
            StopPolling();
            return;
        }

        AppendLog("Unity did not connect its HTTP bridge to the project-local server.");
        bridgeStartTask = null;
    }

    private static Task<bool> StartBridgeWithScopedPreferences(
        object transportManager,
        MethodInfo startAsyncMethod,
        object httpMode)
    {
        var hadUseHttp = EditorPrefs.HasKey(UseHttpTransportPrefKey);
        var previousUseHttp = EditorPrefs.GetBool(UseHttpTransportPrefKey, true);
        var hadScope = EditorPrefs.HasKey(HttpTransportScopePrefKey);
        var previousScope = EditorPrefs.GetString(HttpTransportScopePrefKey, string.Empty);
        var hadUrl = EditorPrefs.HasKey(HttpBaseUrlPrefKey);
        var previousUrl = EditorPrefs.GetString(HttpBaseUrlPrefKey, string.Empty);

        try
        {
            EditorPrefs.SetBool(UseHttpTransportPrefKey, true);
            EditorPrefs.SetString(HttpTransportScopePrefKey, "local");
            EditorPrefs.SetString(HttpBaseUrlPrefKey, HttpBaseUrl);
            InvalidateUpstreamConfigurationCache();

            return startAsyncMethod.Invoke(
                transportManager,
                new[] { httpMode }) as Task<bool>;
        }
        finally
        {
            RestoreBoolPreference(UseHttpTransportPrefKey, hadUseHttp, previousUseHttp);
            RestoreStringPreference(HttpTransportScopePrefKey, hadScope, previousScope);
            RestoreStringPreference(HttpBaseUrlPrefKey, hadUrl, previousUrl);
            InvalidateUpstreamConfigurationCache();
        }
    }

    private static void InvalidateUpstreamConfigurationCache()
    {
        var cacheType = Type.GetType(EditorConfigurationCacheTypeName, throwOnError: false);
        var cache = cacheType?.GetProperty(
            "Instance",
            BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
        var invalidateMethod = cacheType?.GetMethod(
            "InvalidateKey",
            BindingFlags.Public | BindingFlags.Instance);
        if (cache == null || invalidateMethod == null)
        {
            throw new InvalidOperationException(
                "MCP for Unity configuration cache API was not found.");
        }

        invalidateMethod.Invoke(cache, new object[] { "UseHttpTransport" });
        invalidateMethod.Invoke(cache, new object[] { "HttpTransportScope" });
        invalidateMethod.Invoke(cache, new object[] { "HttpBaseUrl" });
    }

    private static void RestoreBoolPreference(string key, bool existed, bool value)
    {
        if (existed)
        {
            EditorPrefs.SetBool(key, value);
        }
        else
        {
            EditorPrefs.DeleteKey(key);
        }
    }

    private static void RestoreStringPreference(string key, bool existed, string value)
    {
        if (existed)
        {
            EditorPrefs.SetString(key, value);
        }
        else
        {
            EditorPrefs.DeleteKey(key);
        }
    }

    private static bool IsOwnedServerHealthy()
    {
        return IsOwnedServerProcessAlive() && HasExpectedHealthResponse();
    }

    private static bool IsOwnedServerProcessAlive()
    {
        return TryGetOwnedProcess(ServerPidPath, out var process) && DisposeAndReturn(process, true);
    }

    private static bool IsLauncherProcessAlive()
    {
        return TryGetOwnedProcess(LauncherPidPath, out var process) && DisposeAndReturn(process, true);
    }

    private static bool DisposeAndReturn(Process process, bool value)
    {
        process.Dispose();
        return value;
    }

    private static bool TryGetOwnedProcess(string pidPath, out Process process)
    {
        process = null;
        try
        {
            if (!File.Exists(pidPath) ||
                !int.TryParse(File.ReadAllText(pidPath).Trim(), out var pid) ||
                pid <= 0)
            {
                return false;
            }

            var candidate = Process.GetProcessById(pid);
            if (candidate.HasExited)
            {
                candidate.Dispose();
                return false;
            }

            var fileWrittenAt = File.GetLastWriteTimeUtc(pidPath);
            var processStartedAt = candidate.StartTime.ToUniversalTime();
            if (Math.Abs((fileWrittenAt - processStartedAt).TotalMinutes) > 5d)
            {
                candidate.Dispose();
                return false;
            }

            if (string.Equals(pidPath, ServerPidPath, StringComparison.OrdinalIgnoreCase))
            {
                var processName = candidate.ProcessName ?? string.Empty;
                var isExpectedName =
                    processName.StartsWith("python", StringComparison.OrdinalIgnoreCase) ||
                    processName.IndexOf("mcp", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isExpectedName)
                {
                    candidate.Dispose();
                    return false;
                }
            }

            process = candidate;
            return true;
        }
        catch
        {
            process?.Dispose();
            process = null;
            return false;
        }
    }

    private static bool HasExpectedHealthResponse()
    {
        try
        {
            var request = WebRequest.CreateHttp($"{HttpBaseUrl}/health");
            request.Method = "GET";
            request.Proxy = null;
            request.Timeout = 500;
            request.ReadWriteTimeout = 500;
            using var response = (HttpWebResponse)request.GetResponse();
            if (response.StatusCode != HttpStatusCode.OK)
            {
                return false;
            }

            using var reader = new StreamReader(response.GetResponseStream());
            var payload = JsonUtility.FromJson<HealthPayload>(reader.ReadToEnd());
            return payload != null &&
                   string.Equals(payload.status, "healthy", StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(payload.version, ServerVersion, StringComparison.Ordinal);
        }
        catch
        {
            return false;
        }
    }

    private static bool HasLauncherExited()
    {
        try
        {
            if (launcherProcess != null && launcherProcess.HasExited)
            {
                AppendLog(
                    $"MCP for Unity launcher exited with code {launcherProcess.ExitCode}; see {ServerLaunchLogPath}.");
                launcherProcess.Dispose();
                launcherProcess = null;
                DeleteFileBestEffort(LauncherPidPath);
                return true;
            }
        }
        catch
        {
            launcherProcess = null;
            DeleteFileBestEffort(LauncherPidPath);
            return true;
        }

        return false;
    }

    private static bool IsPortOpen(int port)
    {
        try
        {
            using var client = new TcpClient();
            return client.ConnectAsync("127.0.0.1", port).Wait(150) && client.Connected;
        }
        catch
        {
            return false;
        }
    }

    private static void CheckRetryDeadline(double now)
    {
        if (now < RetryDeadline)
        {
            return;
        }

        AppendLog(
            $"Stopped retrying the HTTP bridge after {RetryWindowSeconds:0} seconds. See {ServerLaunchLogPath}.");
        StopPolling();
    }

    private static void OnEditorQuitting()
    {
        StopPolling();
        StopOwnedServer();
    }

    private static void StopOwnedServer()
    {
        var serverStopped = false;
        if (TryGetOwnedProcess(ServerPidPath, out var serverProcess))
        {
            try
            {
                var serverPid = serverProcess.Id;
                if (!HasExpectedHealthResponse())
                {
                    AppendLog(
                        $"Refused to stop PID {serverPid}: port {HttpPort} is not the expected MCP for Unity {ServerVersion} server.");
                }
                else
                {
                    serverProcess.Kill();
                    serverStopped = serverProcess.WaitForExit(1000) || serverProcess.HasExited;
                    if (serverStopped)
                    {
                        DeleteFileBestEffort(ServerPidPath);
                        AppendLog($"Stopped project-local MCP server PID {serverPid}.");
                    }
                    else
                    {
                        AppendLog(
                            $"Timed out while stopping project-local MCP server PID {serverPid}; retained its PID file.");
                    }
                }
            }
            catch (Exception exception)
            {
                AppendLog("Failed to stop the project-local MCP server: " + exception.Message);
            }
            finally
            {
                serverProcess.Dispose();
            }
        }

        if (TryGetOwnedProcess(LauncherPidPath, out var ownedLauncher))
        {
            try
            {
                var launcherPid = ownedLauncher.Id;
                if (StopProcessTree(ownedLauncher, 2000))
                {
                    DeleteFileBestEffort(LauncherPidPath);
                }
                else
                {
                    AppendLog(
                        $"Timed out while stopping project-local launcher PID {launcherPid}; retained its PID file.");
                }
            }
            catch (Exception exception)
            {
                AppendLog("Failed to stop the project-local launcher: " + exception.Message);
            }
            finally
            {
                ownedLauncher.Dispose();
            }
        }
        else if (serverStopped)
        {
            DeleteFileBestEffort(LauncherPidPath);
        }
    }

    private static bool StopProcessTree(Process process, int timeoutMilliseconds)
    {
        if (process.HasExited)
        {
            return true;
        }

        if (Application.platform == RuntimePlatform.WindowsEditor)
        {
            using var taskkill = Process.Start(new ProcessStartInfo
            {
                FileName = "taskkill.exe",
                Arguments = $"/PID {process.Id} /T /F",
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            });
            taskkill?.WaitForExit(timeoutMilliseconds);
        }
        else
        {
            process.Kill();
        }

        return process.WaitForExit(timeoutMilliseconds) || process.HasExited;
    }

    private static void StopPolling()
    {
        EditorApplication.update -= EnsureBridgeStarted;
    }

    private static void DeleteFileBestEffort(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
        }
    }

    private static string QuoteForCmd(string value)
    {
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private static void AppendLog(string message)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            File.AppendAllText(
                BootstrapLogPath,
                $"{DateTime.UtcNow:O} {message}{Environment.NewLine}");
        }
        catch
        {
            // Logging must never interfere with the Unity domain reload.
        }
    }

    [Serializable]
    private sealed class HealthPayload
    {
        public string status;
        public string version;
    }
}
