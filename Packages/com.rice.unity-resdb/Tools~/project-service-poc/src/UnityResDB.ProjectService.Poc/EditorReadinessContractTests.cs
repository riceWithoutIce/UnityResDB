#if RESDB_PROVIDER_VALIDATION_HARNESS
using RiceWithoutIce.UnityResDB.Editor;
namespace Rice.UnityResDB.ProjectService
{
    internal static partial class ProjectBindingAdmissionContractTests
    {
        internal static int RunEditorReadiness(ProjectServicePaths parent)
        {
            var count = 0;
            void Need(bool ok, string name) { if (!ok) throw new InvalidDataException("readiness_" + name); count++; Console.WriteLine("PASS " + name); }
            void Reject(Action a, string name) { try { a(); } catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { Need(true, name); return; } throw new InvalidDataException("expected_" + name); }
            var f = BindingFixture.Create(parent, "editor-readiness");
            var session = Guid.NewGuid().ToString("D"); var capture = Guid.NewGuid().ToString("D"); var producer = Guid.NewGuid().ToString("D"); var queue = Guid.NewGuid().ToString("D");
            Dictionary<string, object> Data(long seq, long time) => new() {
                ["schema"] = UnityResDBEditorReadiness.Schema, ["project_id"] = f.EditorConfiguration.ProjectId,
                ["instance_id"] = f.EditorConfiguration.InstanceId, ["config_hash"] = f.EditorConfiguration.ConfigurationHash,
                ["package_version"] = f.EditorConfiguration.PackageVersion, ["session_id"] = session,
                ["editor_process_id"] = 42L, ["editor_process_start_unix_ms"] = 123L,
                ["capture_session_id"] = capture, ["producer_epoch"] = producer, ["queue_epoch"] = queue,
                ["sequence"] = seq, ["activity_revision"] = 0L, ["producer_mono_ms"] = time, ["producer_utc_ms"] = 100000L + time,
                ["lifecycle"] = "running", ["compiling"] = "idle", ["importing"] = "idle", ["playing"] = "idle",
                ["testing"] = "idle", ["test_provider"] = "trusted", ["capture"] = "idle" };
            UnityResDBEditorReadiness R(long seq, long time) => new(Data(seq, time));
            UnityResDBEditorReadinessGate Gate() => new(R(0, 0), 1500, 2000);
            var gate = Gate();
            Need(!gate.Observe(R(0, 0), 0), "first_sample_not_ready");
            Need(!gate.Observe(R(1, 1000), 1000), "stable_window_pending");
            Need(gate.Observe(R(2, 2000), 2000), "progress_stable_ready_trusted_fixture_only");
            Need(!gate.Observe(R(2, 2000), 2100), "duplicate_never_grants");
            Need(gate.Observe(R(3, 3000), 3000), "fast_reader_duplicate_preserves_stability");
            Need(!gate.Observe(R(4, 5000), 5000), "ttl_expiry_resets");
            Need(!gate.Observe(R(3, 3000), 5001), "rollback_sequence_refused");
            var stale = Gate(); stale.Observe(R(0, 0), 0); stale.Observe(R(1, 1000), 1000);
            Need(!stale.Observe(R(1, 1000), 2600) && !stale.Observe(R(2, 2700), 2700), "duplicate_cannot_refresh_ttl");
            var sameSequence = Gate(); sameSequence.Observe(R(0, 0), 0); sameSequence.Observe(R(1, 1000), 1000);
            var altered = Data(1, 1000); altered["importing"] = "busy";
            Need(!sameSequence.Observe(new(altered), 1500) && !sameSequence.Observe(R(2, 2000), 2000), "same_sequence_drift_resets");
            var restarted = Gate(); Need(!restarted.Observe(R(99, 1000), 9000) && !restarted.Observe(R(99, 1000), 10000), "new_reader_stale_file_no_regrant");
            var missed = Gate(); missed.Observe(R(0, 0), 0); missed.Observe(R(1, 1000), 1000);
            var postActivity = Data(2, 2000); postActivity["activity_revision"] = 2L;
            Need(!missed.Observe(new(postActivity), 2000), "missed_busy_event_revision_resets");
            var afterActivity = Data(3, 3000); afterActivity["activity_revision"] = 2L;
            Need(!missed.Observe(new(afterActivity), 3000), "activity_requires_new_stable_window");
            Need(!missed.Observe(R(4, 4000), 4000), "activity_revision_rollback_refused");
            foreach (var key in new[] { "compiling", "importing", "playing", "testing", "capture" }) foreach (var state in new[] { "busy", "unknown" })
            {
                var g = Gate(); g.Observe(R(0, 0), 0); g.Observe(R(1, 1000), 1000);
                var d = Data(2, 2000); d[key] = state;
                Need(!g.Observe(new(d), 2000) && !g.Observe(R(3, 3000), 3000), key + "_" + state + "_resets");
            }
            foreach (var key in UnityResDBEditorReadiness.BindingKeys)
            {
                var d = Data(2, 2000);
                d[key] = key.Contains("process") ? (object)999L : key is "instance_id" or "config_hash" ? new string('b', 64) : key == "package_version" ? "9.9.9" : Guid.NewGuid().ToString("D");
                var g = Gate(); g.Observe(R(0, 0), 0); g.Observe(R(1, 1000), 1000);
                Need(!g.Observe(new(d), 2000) && !g.Observe(R(3, 3000), 3000), "binding_" + key);
            }
            foreach (var terminal in new[] { "reload", "closing" })
            { var g = Gate(); var d = Data(0, 0); d["lifecycle"] = terminal; Need(!g.Observe(new(d), 0) && !g.Observe(R(1, 1000), 1000) && !g.Observe(R(2, 2000), 2000), terminal + "_cannot_rearm"); }
            var clock = Gate(); clock.Observe(R(0, 1000), 1000);
            Need(!clock.Observe(R(1, 900), 2000), "producer_clock_backwards");
            var jump = Gate(); jump.Observe(R(0, 0), 0); var jd = Data(1, 1000); jd["producer_utc_ms"] = 999999L;
            Need(!jump.Observe(new(jd), 1000) && !jump.Observe(R(2, 2000), 2000), "wall_clock_jump_reset");
            var future = Data(0, 0); future["producer_utc_ms"] = DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeMilliseconds();
            Need(!Gate().Observe(new(future), 0), "future_artifact_refused");
            var reader = Gate(); reader.Observe(R(0, 0), 1000);
            Need(!reader.Observe(R(1, 1000), 999) && !reader.Observe(R(2, 2000), 3000), "reader_clock_failclosed");
            var path = UnityResDBEditorReadiness.PathFor(f.Root); Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, R(0, 0).Bytes()); Need(UnityResDBEditorReadiness.Read(f.Root).Matches(R(0, 0)), "strict_roundtrip");
            var readGate = Gate(); readGate.Read(f.Root, 0);
            using (var locked = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) Need(!readGate.Read(f.Root, 1000), "unreadable_failclosed");
            File.Delete(path); Need(!readGate.Read(f.Root, 2000), "missing_failclosed");
            foreach (var mutation in new[] { "schema", "extra", "missing", "state", "capability", "negative", "capture" })
            { var d = Data(1, 1000); switch (mutation) { case "schema": d["schema"] = "bad"; break; case "extra": d["extra"] = true; break; case "missing": d.Remove("sequence"); break; case "state": d["importing"] = "false"; break; case "capability": d["test_provider"] = "unavailable"; break; case "negative": d["sequence"] = -1L; break; case "capture": d["queue_epoch"] = ""; break; }
                File.WriteAllBytes(path, UnityResDBJson.Serialize(d)); Need(!readGate.Read(f.Root, 3000), "invalid_" + mutation); }
            File.WriteAllText(path, "{\"schema\":"); Need(!readGate.Read(f.Root, 4000), "partial_read_failclosed");
            File.WriteAllText(path, "{\"schema\":\"a\",\"schema\":\"b\"}"); Need(!readGate.Read(f.Root, 4001), "duplicate_member_failclosed");
            File.WriteAllText(path, new string('x', 8193)); Need(!readGate.Read(f.Root, 5000), "oversized_failclosed");
            Reject(() => UnityResDBEditorReadiness.PathFor("\0"), "invalid_path");
            var escape = Path.Combine(f.Root, "Library", "ResDB", "control", "editor-readiness-v1");
            File.Delete(path); Directory.Delete(escape);
            var target = Path.Combine(f.Root, "readiness-link-target"); Directory.CreateDirectory(target);
            Directory.CreateSymbolicLink(escape, target);
            try { Reject(() => UnityResDBEditorReadiness.Read(f.Root), "reparse_path_refused"); } finally { Directory.Delete(escape); }
            // Compile and exercise the actual Unity adapter using only narrowly declared API stubs.
            UnityEngine.Application.dataPath = Path.Combine(f.Root, "Assets"); UnityEngine.Application.unityVersion = BindingFixture.UnityVersion;
            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(UnityResDBEditorSessionPublisher).TypeHandle);
            UnityEditor.EditorApplication.Tick(10);
            var initial = UnityResDBEditorReadiness.Read(f.Root);
            Need(initial.S("testing") == "unknown" && initial.S("test_provider") == "unavailable" && !initial.Idle, "actual_adapter_testing_gap");
            var editorSession = UnityResDBExternalEditorSession.ParseCanonical(File.ReadAllBytes(f.EditorPaths.EditorSessionPath));
            Need(initial.S("session_id") == editorSession.SessionId, "actual_existing_session_identity");
            Need(!UnityResDBFormalObservationCapture.TryGetReadinessIdentity(f.EditorPaths.ResDbRoot, f.EditorConfiguration.ConfigurationHash, out _, out _, out _), "getter_did_not_initialize_capture");
            UnityEditor.Compilation.CompilationPipeline.Start(); Need(UnityResDBEditorReadiness.Read(f.Root).S("compiling") == "busy", "actual_compile_event");
            UnityEditor.Compilation.CompilationPipeline.Finish();
            Need(UnityResDBEditorReadiness.Read(f.Root).N("activity_revision") > initial.N("activity_revision"), "actual_activity_revision_retained");
            UnityEditor.EditorApplication.isUpdating = true; UnityEditor.EditorApplication.Tick(11);
            Need(UnityResDBEditorReadiness.Read(f.Root).S("importing") == "busy", "actual_import_flag");
            UnityEditor.EditorApplication.isUpdating = false;
            typeof(UnityResDBReadinessImportEvents).GetMethod("OnPostprocessAllAssets", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.Invoke(null, new object[] { Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>() });
            Need(UnityResDBEditorReadiness.Read(f.Root).S("importing") == "busy", "actual_import_callback_resets_short_import");
            UnityEditor.EditorApplication.Play(UnityEditor.PlayModeStateChange.ExitingEditMode);
            Need(UnityResDBEditorReadiness.Read(f.Root).S("playing") == "busy", "actual_play_transition");
            UnityEditor.EditorApplication.Play(UnityEditor.PlayModeStateChange.EnteredEditMode);
            File.WriteAllText(f.EditorPaths.ConfigurationPath, "partial"); UnityEditor.EditorApplication.Tick(12);
            Need(UnityResDBEditorReadiness.Read(f.Root).S("compiling") == "unknown", "actual_config_failure_unknown");
            UnityEditor.AssemblyReloadEvents.Reload(); var terminalBytes = File.ReadAllBytes(path);
            Need(UnityResDBEditorReadiness.Read(f.Root).S("lifecycle") == "reload", "actual_reload_terminal");
            UnityEditor.EditorApplication.Tick(13); UnityEditor.Compilation.CompilationPipeline.Start(); UnityEditor.EditorApplication.Quit();
            Need(File.ReadAllBytes(path).SequenceEqual(terminalBytes), "actual_terminal_no_rearm");
            Need(!File.Exists(f.EditorPaths.IndexRequestPath) && !Directory.Exists(Path.Combine(f.EditorPaths.ResDbRoot, "control", "external-v1", "submissions-v1")), "no_command_writes");
            Console.WriteLine("Editor readiness assertions: " + count); return 0;
        }
    }
}
namespace UnityEngine
{
    internal static class Application { internal static string dataPath = ""; internal static string unityVersion = ""; }
    internal static class Debug { internal static void LogWarning(string message) => Console.WriteLine("STUB warning: " + message); }
}
namespace UnityEditor
{
    internal class AssetPostprocessor { }
    [AttributeUsage(AttributeTargets.Class)] internal sealed class InitializeOnLoadAttribute : Attribute { }
    internal enum PlayModeStateChange { EnteredEditMode, ExitingEditMode, EnteredPlayMode, ExitingPlayMode }
    internal static class EditorApplication
    {
        internal static event Action? update, quitting;
        internal static event Action<PlayModeStateChange>? playModeStateChanged;
        internal static double timeSinceStartup;
        internal static bool isCompiling { get; set; }
        internal static bool isUpdating { get; set; }
        internal static bool isPlayingOrWillChangePlaymode { get; set; }
        internal static void Tick(double time) { timeSinceStartup = time; update?.Invoke(); }
        internal static void Play(PlayModeStateChange state) => playModeStateChanged?.Invoke(state);
        internal static void Quit() => quitting?.Invoke();
    }
    internal static class AssemblyReloadEvents { internal static event Action? beforeAssemblyReload; internal static void Reload() => beforeAssemblyReload?.Invoke(); }
}
namespace UnityEditor.Compilation
{
    internal static class CompilationPipeline
    {
        internal static event Action<object>? compilationStarted, compilationFinished;
        internal static void Start() => compilationStarted?.Invoke(new object());
        internal static void Finish() => compilationFinished?.Invoke(new object());
    }
}
#endif
