#nullable disable

using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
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
        }

        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPollAt)
            {
                return;
            }

            nextPollAt = EditorApplication.timeSinceStartup + PollIntervalSeconds;
            if (!ControlStore.TryReadConfiguration(out var configuration, out var error) ||
                configuration == null)
            {
                ReportOnce(error);
                return;
            }

            if (!configuration.MatchesProject(
                    ControlStore.Paths.ProjectRoot,
                    Application.unityVersion))
            {
                ReportOnce("Unity ResDB Editor session ignored an incompatible project configuration.");
                return;
            }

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
}
