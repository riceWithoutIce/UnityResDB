#nullable disable

using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    [InitializeOnLoad]
    internal static class UnityResDBEditorSessionPublisher
    {
        private const double PollIntervalSeconds = 1d;

        private static readonly string SessionId = Guid.NewGuid().ToString("D");
        private static readonly long EditorProcessId;
        private static readonly long EditorProcessStartUnixMilliseconds;
        private static readonly UnityResDBExternalControlStore ControlStore;

        private static string publishedConfigurationHash;
        private static long sequence;
        private static double nextPollAt;
        private static bool warningReported;
        private static bool stopped, compilationActive, playTransition;
        private static long readinessSequence;
        private static long activityRevision;
        private static UnityResDBExternalProjectConfiguration lastConfiguration;

        static UnityResDBEditorSessionPublisher()
        {
            using (var process = Process.GetCurrentProcess())
            {
                EditorProcessId = process.Id;
                EditorProcessStartUnixMilliseconds = new DateTimeOffset(
                    process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds();
            }

            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            ControlStore = new UnityResDBExternalControlStore(projectRoot);
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
            EditorApplication.quitting -= PublishClosing;
            EditorApplication.quitting += PublishClosing;
            AssemblyReloadEvents.beforeAssemblyReload += BeforeReload;
            EditorApplication.playModeStateChanged += PlayChanged;
            CompilationPipeline.compilationStarted += CompilationStarted;
            CompilationPipeline.compilationFinished += CompilationFinished;
        }

        private static void BeforeReload() { StopReadiness("reload"); }
        private static void CompilationStarted(object _) { activityRevision++; compilationActive = true; PublishReadiness("running"); }
        private static void CompilationFinished(object _) { activityRevision++; compilationActive = false; PublishReadiness("running"); }
        private static void PlayChanged(PlayModeStateChange state)
        {
            activityRevision++;
            playTransition = state != PlayModeStateChange.EnteredEditMode;
            PublishReadiness("running");
        }
        private static void StopReadiness(string state)
        {
            if (stopped) return;
            PublishReadiness(state); stopped = true;
        }

        internal static void ImportCompleted() { activityRevision++; PublishReadiness("running", false, true); }

        private static void PublishReadiness(string lifecycle, bool configurationUnknown = false, bool importObserved = false)
        {
            if (stopped || lastConfiguration == null) return;
            try
            {
                var c = lastConfiguration;
                var capture = UnityResDBFormalObservationCapture.TryGetReadinessIdentity(ControlStore.Paths.ResDbRoot, c.ConfigurationHash,
                    out var captureSession, out var producer, out var queue);
                var report = new UnityResDBEditorReadiness(UnityResDBJson.Object(
                    UnityResDBJson.Member("schema", UnityResDBEditorReadiness.Schema),
                    UnityResDBJson.Member("project_id", c.ProjectId), UnityResDBJson.Member("instance_id", c.InstanceId),
                    UnityResDBJson.Member("config_hash", c.ConfigurationHash), UnityResDBJson.Member("package_version", c.PackageVersion),
                    UnityResDBJson.Member("session_id", SessionId), UnityResDBJson.Member("editor_process_id", EditorProcessId),
                    UnityResDBJson.Member("editor_process_start_unix_ms", EditorProcessStartUnixMilliseconds),
                    UnityResDBJson.Member("capture_session_id", captureSession), UnityResDBJson.Member("producer_epoch", producer), UnityResDBJson.Member("queue_epoch", queue),
                    UnityResDBJson.Member("sequence", readinessSequence++),
                    UnityResDBJson.Member("activity_revision", activityRevision),
                    UnityResDBJson.Member("producer_mono_ms", checked((long)(EditorApplication.timeSinceStartup * 1000))),
                    UnityResDBJson.Member("producer_utc_ms", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()),
                    UnityResDBJson.Member("lifecycle", lifecycle),
                    UnityResDBJson.Member("compiling", configurationUnknown ? "unknown" : (compilationActive || EditorApplication.isCompiling ? "busy" : "idle")),
                    UnityResDBJson.Member("importing", configurationUnknown ? "unknown" : (importObserved || EditorApplication.isUpdating ? "busy" : "idle")),
                    UnityResDBJson.Member("playing", configurationUnknown ? "unknown" : (playTransition || EditorApplication.isPlayingOrWillChangePlaymode ? "busy" : "idle")),
                    UnityResDBJson.Member("testing", "unknown"), UnityResDBJson.Member("test_provider", "unavailable"),
                    UnityResDBJson.Member("capture", capture && !configurationUnknown ? "idle" : "unknown")));
                var path = UnityResDBEditorReadiness.PathFor(ControlStore.Paths.ProjectRoot);
                if (File.Exists(path)) UnityResDBAtomicFile.Replace(ControlStore.Paths.ResDbRoot, path, report.Bytes());
                else UnityResDBAtomicFile.WriteNew(ControlStore.Paths.ResDbRoot, path, report.Bytes());
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException || e is ArgumentException || e is OverflowException)
            { ReportOnce(e.Message); }
        }

        private static void Poll()
        {
            if (stopped) return;
            if (EditorApplication.timeSinceStartup < nextPollAt)
            {
                return;
            }

            nextPollAt = EditorApplication.timeSinceStartup + PollIntervalSeconds;
            if (!ControlStore.TryReadConfiguration(out var configuration, out var error) ||
                configuration == null)
            {
                ReportOnce(error);
                PublishReadiness("running", true);
                return;
            }

            if (!configuration.MatchesProject(
                    ControlStore.Paths.ProjectRoot,
                    Application.unityVersion))
            {
                ReportOnce("Unity ResDB Editor session ignored an incompatible project configuration.");
                PublishReadiness("running", true);
                return;
            }

            lastConfiguration = configuration;
            PublishReadiness("running");
            if (string.Equals(
                    publishedConfigurationHash,
                    configuration.ConfigurationHash,
                    StringComparison.Ordinal))
            {
                return;
            }

            Publish(configuration, "open");
        }

        private static void PublishClosing()
        {
            StopReadiness("closing");
            if (string.IsNullOrEmpty(publishedConfigurationHash) ||
                !ControlStore.TryReadConfiguration(out var configuration, out _) ||
                configuration == null ||
                !string.Equals(
                    configuration.ConfigurationHash,
                    publishedConfigurationHash,
                    StringComparison.Ordinal))
            {
                return;
            }

            Publish(configuration, "closing");
        }

        private static void Publish(
            UnityResDBExternalProjectConfiguration configuration,
            string state)
        {
            try
            {
                var session = new UnityResDBExternalEditorSession(
                    configuration.ConfigurationHash,
                    EditorProcessId,
                    EditorProcessStartUnixMilliseconds,
                    configuration.InstanceId,
                    configuration.PackageVersion,
                    configuration.ProjectId,
                    sequence,
                    SessionId,
                    state,
                    UnityResDBProtocol.FormatCreatedUtc(DateTime.UtcNow));
                ControlStore.PublishEditorSession(session, Application.unityVersion);
                publishedConfigurationHash = configuration.ConfigurationHash;
                sequence = checked(sequence + 1);
                warningReported = false;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is InvalidOperationException ||
                exception is OverflowException)
            {
                ReportOnce(exception.Message);
            }
        }

        private static void ReportOnce(string message)
        {
            if (warningReported || string.IsNullOrEmpty(message))
            {
                return;
            }

            warningReported = true;
            UnityEngine.Debug.LogWarning("Unity ResDB Editor session: " + message);
        }
    }

    // Completion is evidence of intervening import work, even when a short import
    // began and ended between update samples. It resets the reader's idle window.
    internal sealed class UnityResDBReadinessImportEvents : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            UnityResDBEditorSessionPublisher.ImportCompleted();
        }
    }
}
