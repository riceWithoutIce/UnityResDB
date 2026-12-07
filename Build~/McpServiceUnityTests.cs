using System;
using System.IO;
using System.Threading.Tasks;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.ResDb
{
    // Only copied into a disposable Temp~ Unity project by TestMcpService.py.
    [InitializeOnLoad]
    internal static class McpServiceUnityTests
    {
        private static readonly string Evidence = Environment.GetEnvironmentVariable("RESDB_SERVICE_TEST_EVIDENCE");
        private static int generation;
        private static bool ready;
        private static Task pendingStop;
        private static bool building;
        private static Type Service => Assembly.Load("RiceWithoutIce.ResDb.Editor").GetType("RiceWithoutIce.ResDb.ResDbMcpEditorService", true);
        private static Type Database => Assembly.Load("RiceWithoutIce.ResDb.Editor").GetType("RiceWithoutIce.ResDb.ResDbService", true);
        private static Type Connection => Assembly.Load("RiceWithoutIce.ResDb.Editor").GetType("RiceWithoutIce.ResDb.ResDbMcpProjectConnection", true);
        private const BindingFlags Members = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static object Call(Type type, string method, params object[] args) => type.GetMethod(method, Members).Invoke(null, args);
        private static object Read(Type type, string name) => type.GetProperty(name, Members).GetValue(null);
        private static string Endpoint => (string)Read(Service, "Endpoint");
        static McpServiceUnityTests()
        {
            if (string.IsNullOrEmpty(Evidence)) return;
            generation = SessionState.GetInt("ResDb.Test.Generation", 0) + 1;
            SessionState.SetInt("ResDb.Test.Generation", generation);
            EditorApplication.delayCall += Begin;
            EditorApplication.update += Poll;
        }
        public static void Entry() { }
        private static void Begin()
        {
            try
            {
                string reopenPreference = Environment.GetEnvironmentVariable("RESDB_SERVICE_REOPEN");
                if (reopenPreference != null)
                {
                    // Let the real callback skip automatic startup in batch mode, then exercise the interactive path.
                    EditorApplication.delayCall += () =>
                    {
                        try
                        {
                            if (!Application.isBatchMode || Endpoint != null) throw new Exception("Batch startup must leave the service stopped");
                            Call(Service, "RestoreProjectAutoStart", false);
                            if (!(bool)Read(Connection, "IsInitialized")) throw new Exception("Reopened Editor lost initialization");
                            if ((Endpoint != null) != (reopenPreference == "1"))
                                throw new Exception("Reopened Editor did not honor the project startup preference");
                            File.WriteAllText(Path.Combine(Evidence, "reopened.txt"), ((int)Read(Connection, "Port")).ToString());
                        }
                        catch (Exception ex) { Fail(ex); }
                    };
                    return;
                }
                if (Environment.GetEnvironmentVariable("RESDB_SERVICE_MULTI_PROJECT") == "1")
                {
                    File.WriteAllText(Path.Combine(Evidence, "editor-ready.txt"), "completed");
                    return;
                }
                if (generation == 1 && Environment.GetEnvironmentVariable("RESDB_SERVICE_FRESH") == "1")
                {
                    var target = ScriptableObject.CreateInstance<ResDbPackageSample>();
                    var source = ScriptableObject.CreateInstance<ResDbPackageSample>(); source.target = target;
                    AssetDatabase.CreateAsset(target, "Assets/Target.asset"); AssetDatabase.CreateAsset(source, "Assets/Source.asset"); AssetDatabase.SaveAssets();
                    File.WriteAllText(Path.Combine(Evidence, "samples.json"), "{\"source\":\"" + AssetDatabase.AssetPathToGUID("Assets/Source.asset") +
                        "\",\"target\":\"" + AssetDatabase.AssetPathToGUID("Assets/Target.asset") + "\"}");
                }
                if (generation == 1)
                {
                    CheckInitialization();
                    if (Endpoint != null) throw new Exception("Initialization started the service");
                    if (Read(Connection, "AutoStartPreference") != null) throw new Exception("Initialization saved an automatic startup preference");
                    Call(Service, "RestoreProjectAutoStart", false);
                    if (Endpoint != null) throw new Exception("Project restored before a successful manual start");
                    if (!(bool)Call(Service, "Start", int.Parse(Environment.GetEnvironmentVariable("RESDB_SERVICE_TEST_PORT"))))
                        throw new InvalidOperationException((string)Read(Service, "Error"));
                    if (!Equals(Read(Connection, "AutoStartPreference"), true)) throw new Exception("Manual start did not enable project automatic startup");
                    CheckTabs();
                }
                else if (generation > 2)
                {
                    // Restore runs on delayCall; check after that callback, not before it.
                    _ = Endpoint;
                    EditorApplication.delayCall += () =>
                    {
                        try
                        {
                            Call(Service, "RestoreProjectAutoStart", false);
                            if (Endpoint != null) throw new Exception("Explicitly stopped service resumed on reload");
                            File.WriteAllText(Path.Combine(Evidence, "stopped-reload.txt"), "completed");
                        }
                        catch (Exception ex) { Fail(ex); }
                    };
                }
            }
            catch (Exception ex) { Fail(ex); }
        }
        private static void Poll()
        {
            try
            {
                if (!ready && Endpoint != null)
                {
                    // Repeated start is idempotent, even if caller supplies a different unused port.
                    string endpoint = Endpoint;
                    if (!(bool)Call(Service, "Start", 18767) || endpoint != Endpoint) throw new Exception("Repeated start changed endpoint");
                    File.WriteAllText(Path.Combine(Evidence, "ready-" + generation + ".json"),
                        "{\"endpoint\":\"" + endpoint + "\",\"instance\":\"" + Read(Service, "InstanceId") +
                        "\",\"pointer_size\":" + IntPtr.Size + ",\"unity_version\":\"" + Application.unityVersion + "\"}");
                    ready = true;
                }
                if (building && !(bool)Read(Database, "IsBusy"))
                {
                    building = false;
                    if (Read(Database, "Error") != null || Call(Database, "ReadInfo") == null) throw new Exception("Package first index build failed: " + Read(Database, "Error"));
                    File.WriteAllText(Path.Combine(Evidence, "built.txt"), "completed");
                }
                if (pendingStop != null && pendingStop.IsCompleted)
                {
                    pendingStop.GetAwaiter().GetResult(); pendingStop = null;
                    File.WriteAllText(Path.Combine(Evidence, "stopped.txt"), "completed");
                }
                string request = Path.Combine(Evidence, "control.txt");
                if (!File.Exists(request)) return;
                string action;
                try
                {
                    action = File.ReadAllText(request).Trim();
                    File.Delete(request);
                }
                catch (IOException exception) when ((exception.HResult & 0xffff) == 32)
                {
                    // The Windows rename can expose the file just before the sender releases its handle.
                    return;
                }
                if (action == "reload")
                {
                    File.WriteAllText("Assets/ReloadMarker.cs", "class ReloadMarker { const int Value = " + generation + "; }\n");
                    AssetDatabase.ImportAsset("Assets/ReloadMarker.cs", ImportAssetOptions.ForceUpdate);
                }
                else if (action == "stop") pendingStop = (Task)Call(Service, "Stop");
                else if (action == "reset")
                {
                    Call(Connection, "Reset");
                    if ((bool)Read(Connection, "IsInitialized")) throw new Exception("Reset left initialization valid");
                    File.WriteAllText(Path.Combine(Evidence, "reset.txt"), "completed");
                }
                else if (action == "initialize")
                {
                    Call(Connection, "InitializeCodex", int.Parse(Environment.GetEnvironmentVariable("RESDB_SERVICE_TEST_PORT")));
                    if (Endpoint != null) throw new Exception("Reinitialization started service");
                    File.WriteAllText(Path.Combine(Evidence, "initialized.txt"), "completed");
                }
                else if (action == "build") { Call(Database, "StartBuild"); building = true; }
                else if (action == "configure-auto")
                {
                    Call(Connection, "ConfigureCodex");
                    if (Endpoint != null || !(bool)Read(Connection, "HasPendingPort"))
                        throw new Exception("Automatic configuration must leave a provisional port and a stopped service");
                    File.WriteAllText(Path.Combine(Evidence, "configured-auto.txt"), Read(Connection, "Port").ToString());
                }
                else if (action.StartsWith("set-test-port:"))
                {
                    int oldPort = (int)Read(Connection, "Port");
                    int newPort = int.Parse(action.Substring("set-test-port:".Length));
                    Call(Connection, "CommitPortChange", oldPort, newPort, (Action)(() => { }));
                    File.WriteAllText(Path.Combine(Evidence, "test-port.txt"), newPort.ToString());
                }
                else if (action == "start-configured" || action == "change-port")
                {
                    bool started = action == "change-port" ? (bool)Call(Service, "ChangePortAndStart") :
                        (bool)Call(Service, "Start", (int)Read(Connection, "Port"));
                    string result = started ? Endpoint : (bool)Read(Service, "PortConflict") ? "conflict: " : "failed: ";
                    if (!started) result += Read(Service, "Error");
                    File.WriteAllText(Path.Combine(Evidence, "port-action.txt"), result);
                }
                else if (action == "disable-autostart")
                {
                    Call(Connection, "SetAutoStartPreference", false);
                    if (Endpoint == null) throw new Exception("Changing the preference stopped the current service");
                    File.WriteAllText(Path.Combine(Evidence, "autostart-disabled.txt"), "completed");
                }
                else if (action == "restart")
                {
                    if (!(bool)Call(Service, "Start", int.Parse(Environment.GetEnvironmentVariable("RESDB_SERVICE_TEST_PORT")))) throw new Exception((string)Read(Service, "Error"));
                    File.WriteAllText(Path.Combine(Evidence, "restarted.txt"), (string)Read(Service, "InstanceId"));
                }
                else if (action.StartsWith("conflict:"))
                {
                    bool started = (bool)Call(Service, "Start", int.Parse(action.Substring(9)));
                    if (started) throw new Exception("Occupied port accepted");
                    File.WriteAllText(Path.Combine(Evidence, "conflict.txt"), "rejected");
                }
                else if (action == "quit") EditorApplication.Exit(0);
            }
            catch (Exception ex) { Fail(ex); }
        }
        private static void CheckInitialization()
        {
            int port = int.Parse(Environment.GetEnvironmentVariable("RESDB_SERVICE_TEST_PORT"));
            string path = (string)Read(Connection, "ConfigPath");
            string original = File.ReadAllText(path);
            foreach (string conflicting in new[] {
                "[mcp_servers.resdb]\nurl = \"http://127.0.0.1:1/mcp\"\n",
                "[mcp_servers.\"resdb\"]\nurl = \"http://127.0.0.1:1/mcp\"\n",
                "mcp_servers = { other = { url = \"http://127.0.0.1:1/mcp\" } }\n",
                "[mcp_servers]\nresdb = { url = \"http://127.0.0.1:1/mcp\" }\n" })
            {
                File.WriteAllText(path, conflicting);
                bool rejected = false;
                try { Call(Connection, "InitializeCodex", port); } catch (TargetInvocationException) { rejected = true; }
                if (!rejected || File.ReadAllText(path) != conflicting) throw new Exception("Initialization overwrote a conflicting config");
            }
            File.WriteAllText(path, original);
            Call(Connection, "InitializeCodex", port);
            string initialized = File.ReadAllText(path);
            if (!initialized.StartsWith(original, StringComparison.Ordinal)) throw new Exception("Unrelated configuration was changed");
            Call(Connection, "InitializeCodex", port);
            if (initialized != File.ReadAllText(path) || !(bool)Read(Connection, "IsInitialized")) throw new Exception("Initialization was not idempotent");
            string changed = initialized.Replace("enabled_tools =", "# edited\nenabled_tools =");
            File.WriteAllText(path, changed);
            bool refused = false;
            try { Call(Connection, "InitializeCodex", port); } catch (TargetInvocationException) { refused = true; }
            if (!refused || File.ReadAllText(path) != changed) throw new Exception("Edited managed block was overwritten");
            File.WriteAllText(path, initialized);
            string extended = initialized + "tool_timeout_sec = 120\n";
            File.WriteAllText(path, extended);
            refused = false;
            try { Call(Connection, "Reset"); } catch (TargetInvocationException) { refused = true; }
            if (!refused || File.ReadAllText(path) != extended) throw new Exception("Reset moved a user extension into an unrelated table");
            File.WriteAllText(path, initialized);
            File.WriteAllText(Path.Combine(Evidence, "config-checked.txt"), "conflict rejection, preservation, idempotence and explicit initialization completed");
        }
        private static void CheckTabs()
        {
            bool rejected = false;
            try { Call(Connection, "Reset"); } catch (TargetInvocationException) { rejected = true; }
            if (!rejected || Endpoint == null) throw new Exception("Reset was allowed while listening");
            Type windowType = Assembly.Load("RiceWithoutIce.ResDb.Editor").GetType("RiceWithoutIce.ResDb.ResDbWindow", true);
            bool hasRiceMenu = false;
            foreach (MethodInfo method in TypeCache.GetMethodsWithAttribute<MenuItem>())
            {
                if (method.DeclaringType?.Assembly != windowType.Assembly)
                    continue;

                foreach (MenuItem menu in method.GetCustomAttributes<MenuItem>())
                {
                    hasRiceMenu |= method.DeclaringType == windowType && menu.menuItem == "Tools/Rice/ResDB";
                    if (menu.menuItem == "Tools/ResDB" || menu.menuItem.StartsWith("Tools/ResDB MCP/", StringComparison.Ordinal))
                        throw new Exception("The legacy ResDB menu is still registered");
                }
            }
            if (!hasRiceMenu) throw new Exception("The Tools/Rice/ResDB menu is missing");

            // Create a window object without showing it or changing the shared desktop's foreground focus.
            var window = (EditorWindow)ScriptableObject.CreateInstance(windowType);
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            try
            {
                var windowIcon = window.titleContent.image;
                var headerIcon = windowType.GetField("headerIcon", fields).GetValue(window) as Texture2D;
                if (windowIcon == null || windowIcon.width != 16 || windowIcon.height != 16 ||
                    headerIcon == null || headerIcon.width != 20 || headerIcon.height != 20)
                    throw new Exception("The installed ResDB window did not load both icon sizes");

                FieldInfo activeTab = windowType.GetField("selectedTab", fields);
                MethodInfo selectTab = windowType.GetMethod("SelectTab", fields);
                if ((int)activeTab.GetValue(window) != 0)
                    throw new Exception("A new window did not select the first (MCP) tab");
                windowType.GetField("searchText", fields).SetValue(window, "synthetic search");
                windowType.GetField("searchPage", fields).SetValue(window, 2);
                windowType.GetField("searchSelectedGuid", fields).SetValue(window, "synthetic selection");
                string endpoint = Endpoint;
                selectTab.Invoke(window, new object[] { 1 });
                if ((int)activeTab.GetValue(window) != 1)
                    throw new Exception("The Resources tab could not be selected");
                selectTab.Invoke(window, new object[] { 0 });
                if ((int)activeTab.GetValue(window) != 0)
                    throw new Exception("The MCP tab could not be selected again");
                if ((string)windowType.GetField("searchText", fields).GetValue(window) != "synthetic search" ||
                    (int)windowType.GetField("searchPage", fields).GetValue(window) != 2 ||
                    (string)windowType.GetField("searchSelectedGuid", fields).GetValue(window) != "synthetic selection" || Endpoint != endpoint)
                    throw new Exception("Tab switch changed Resources state or service");
            }
            finally { UnityEngine.Object.DestroyImmediate(window); }
            if (Endpoint == null) throw new Exception("Closing window stopped service");
            File.WriteAllText(Path.Combine(Evidence, "tabs-checked.txt"), "menu attributes, window icons, tab state and service lifecycle checked without displaying UI");
        }
        private static void Fail(Exception ex)
        {
            File.WriteAllText(Path.Combine(Evidence, "failure.txt"), ex.ToString()); Debug.LogException(ex); EditorApplication.Exit(2);
        }
    }
}
