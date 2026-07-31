using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    public enum UnityResDBMeasurementRunMode
    {
        Cold,
        Warm
    }

    [InitializeOnLoad]
    public static class UnityResDBMeasurementController
    {
        private const double RequestPollIntervalSeconds = 1d;
        private const long MaximumRequestBytes = 32;

        private static UnityResDBMeasurementRun activeRun;
        private static string lastReportPath;
        private static string lastSummary = "No Phase 5 measurement has run in this Editor session.";
        private static double nextRequestPollAt;

        static UnityResDBMeasurementController()
        {
            AssemblyReloadEvents.beforeAssemblyReload += AbortForReload;
            EditorApplication.quitting += AbortForQuit;
            EditorApplication.update -= PollMeasurementRequest;
            EditorApplication.update += PollMeasurementRequest;
        }

        public static event Action Changed;

        public static bool IsRunning => activeRun != null;

        public static string LastReportPath => lastReportPath;

        public static string LastSummary => activeRun == null ? lastSummary : activeRun.Status;

        [MenuItem("Tools/Unity ResDB/Phase 5 Measurement/Run Cold")]
        public static void RunCold()
        {
            Start(UnityResDBMeasurementRunMode.Cold);
        }

        [MenuItem("Tools/Unity ResDB/Phase 5 Measurement/Run Warm")]
        public static void RunWarm()
        {
            Start(UnityResDBMeasurementRunMode.Warm);
        }

        [MenuItem("Tools/Unity ResDB/Phase 5 Measurement/Cancel")]
        public static void Cancel()
        {
            if (activeRun == null)
            {
                return;
            }

            activeRun.RequestCancel();
            NotifyChanged();
        }

        public static bool Start(UnityResDBMeasurementRunMode mode)
        {
            if (activeRun != null)
            {
                lastSummary = "A Phase 5 measurement is already running.";
                NotifyChanged();
                return false;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode)
            {
                lastSummary = "Unity is compiling, importing, or changing Play Mode.";
                NotifyChanged();
                return false;
            }

            try
            {
                activeRun = new UnityResDBMeasurementRun(mode);
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
                lastSummary = activeRun.Status;
                NotifyChanged();
                return true;
            }
            catch (Exception exception)
            {
                lastSummary = "Phase 5 measurement did not start: " + exception.Message;
                activeRun = null;
                NotifyChanged();
                UnityEngine.Debug.LogError(lastSummary);
                return false;
            }
        }

        private static void Tick()
        {
            if (activeRun == null)
            {
                EditorApplication.update -= Tick;
                return;
            }

            activeRun.Tick();
            if (!activeRun.IsTerminal)
            {
                NotifyChanged();
                return;
            }

            lastReportPath = activeRun.ReportPath;
            lastSummary = activeRun.Status;
            activeRun.Dispose();
            activeRun = null;
            EditorApplication.update -= Tick;
            NotifyChanged();
        }

        private static void PollMeasurementRequest()
        {
            var now = EditorApplication.timeSinceStartup;
            if (now < nextRequestPollAt || activeRun != null)
            {
                return;
            }

            nextRequestPollAt = now + RequestPollIntervalSeconds;
            var requestPath = Path.GetFullPath(Path.Combine(
                Application.dataPath,
                "../Library/ResDB/Validation/run-measurement.request"));
            if (!File.Exists(requestPath))
            {
                return;
            }

            string requestedMode;
            try
            {
                var request = new FileInfo(requestPath);
                if (request.Length > MaximumRequestBytes)
                {
                    File.Delete(requestPath);
                    UnityEngine.Debug.LogError(
                        "Unity ResDB measurement request exceeds the 32-byte limit.");
                    return;
                }

                requestedMode = File.ReadAllText(requestPath).Trim();
                File.Delete(requestPath);
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogError(
                    "Unity ResDB measurement request could not be consumed: " + exception.Message);
                return;
            }

            UnityResDBMeasurementRunMode mode;
            if (string.Equals(requestedMode, "cold", StringComparison.Ordinal))
            {
                mode = UnityResDBMeasurementRunMode.Cold;
            }
            else if (string.Equals(requestedMode, "warm", StringComparison.Ordinal))
            {
                mode = UnityResDBMeasurementRunMode.Warm;
            }
            else
            {
                UnityEngine.Debug.LogError(
                    "Unity ResDB measurement request must contain cold or warm.");
                return;
            }

            if (!Start(mode))
            {
                UnityEngine.Debug.LogWarning(
                    "Unity ResDB measurement request was consumed without starting: " + LastSummary);
            }
        }

        private static void AbortForReload()
        {
            AbortActive("domain_reload");
        }

        private static void AbortForQuit()
        {
            AbortActive("editor_quit");
        }

        private static void AbortActive(string reason)
        {
            if (activeRun == null)
            {
                return;
            }

            activeRun.AbortForShutdown(reason);
            lastReportPath = activeRun.ReportPath;
            lastSummary = activeRun.Status;
            activeRun.Dispose();
            activeRun = null;
            EditorApplication.update -= Tick;
        }

        private static void NotifyChanged()
        {
            Changed?.Invoke();
        }
    }

    internal enum UnityResDBMeasurementStage
    {
        Producer,
        Publisher,
        Sidecar,
        Finalizing,
        Terminal
    }

    internal sealed class UnityResDBMeasurementRun : IDisposable
    {
        private const string SuiteRevision = "phase5-large-project-v1";
        internal const string PackageVersion = UnityResDBExternalControlProtocol.PackageVersion;
        internal const string EndToEndBudgetFailure = "end_to_end_time_budget_exceeded";
        private const int MaxOperationsPerUpdate = 32;
        private static readonly TimeSpan WorkBudget = TimeSpan.FromMilliseconds(2d);
        internal static readonly TimeSpan EndToEndBudget = TimeSpan.FromMinutes(5d);
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        private readonly UnityResDBMeasurementRunMode mode;
        private readonly string projectRoot;
        private readonly string repositoryRoot;
        private readonly string reportRoot;
        private readonly string runRoot;
        private readonly string workspaceRoot;
        private readonly string workspaceRelative;
        private readonly string sidecarExecutable;
        private readonly string gitHead;
        private readonly string generation;
        private readonly UnityResDBSettings settings;
        private readonly UnityResDBMeasurementGuardSet guards;
        private readonly UnityResDBMeasurementRecorder recorder;
        private readonly UnityResDBMeasurementResourceSampler resources;
        private readonly Stopwatch endToEnd = new Stopwatch();
        private readonly Stopwatch publisherElapsed = new Stopwatch();
        private readonly Stopwatch sidecarElapsed = new Stopwatch();
        private readonly DateTime startedUtc;

        private UnityResDBMeasurementStage stage;
        private UnityResDBStagedSnapshotKernel kernel;
        private UnityResDBStagedSnapshotPublisher publisher;
        private UnityResDBStagedSnapshot snapshot;
        private UnityResDBMeasurementAssetSummary assetSummary;
        private Task<UnityResDBMeasurementAssetSummary> assetSummaryTask;
        private Process sidecarProcess;
        private IDictionary<string, object> sidecarResult;
        private bool cancelRequested;
        private long cancelRequestedTimestamp;
        private long cancellationLatencyMicroseconds;
        private bool terminalRequested;
        private string requestedVerdict;
        private string requestedFailure;
        private string error;
        private string verdict;
        private DateTime finishedUtc;
        private bool disposed;

        public UnityResDBMeasurementRun(UnityResDBMeasurementRunMode mode)
        {
            this.mode = mode;
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            repositoryRoot = FindRepositoryRoot(projectRoot);
            settings = UnityResDBSettings.Load(projectRoot);
            settings.RequireBoundedProducerProtocol();

            var activation = new UnityResDBActivationStore(projectRoot);
            if (activation.HasActivationFile)
            {
                throw new InvalidOperationException(
                    "Measurement-only runs require production producer activation to be absent.");
            }

            var defaultResDbRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(projectRoot);
            reportRoot = UnityResDBAtomicFile.RequireUnder(
                defaultResDbRoot,
                Path.Combine(defaultResDbRoot, "reports", SuiteRevision),
                "Phase 5 measurement report root");
            var runId = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture) +
                "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            runRoot = UnityResDBAtomicFile.RequireUnder(
                defaultResDbRoot,
                Path.Combine(reportRoot, "runs", runId),
                "Phase 5 measurement run");
            workspaceRoot = UnityResDBAtomicFile.RequireUnder(
                defaultResDbRoot,
                Path.Combine(reportRoot, "work", CreateWorkspaceId(reportRoot)),
                "Phase 5 measurement workspace");
            workspaceRelative = MakeRelative(defaultResDbRoot, workspaceRoot);

            guards = UnityResDBMeasurementGuardSet.Capture(
                projectRoot,
                repositoryRoot,
                defaultResDbRoot);
            sidecarExecutable = ResolveSidecarExecutable(defaultResDbRoot);
            gitHead = TryReadGitHead(repositoryRoot);
            generation = Guid.NewGuid().ToString("D");

            Directory.CreateDirectory(workspaceRoot);
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                workspaceRoot,
                projectRoot,
                "Phase 5 measurement workspace");

            recorder = new UnityResDBMeasurementRecorder();
            resources = new UnityResDBMeasurementResourceSampler();
            startedUtc = DateTime.UtcNow;
            endToEnd.Start();
            kernel = new UnityResDBStagedSnapshotKernel(
                settings,
                generation,
                new UnityResDBMeasuredAssetDatabase(
                    new UnityResDBAssetDatabase(),
                    recorder),
                new UnityResDBMeasuredAssetPathEnumerator(
                    new UnityResDBAssetPathEnumerator(settings),
                    recorder),
                new UnityResDBMeasurementProgressSink(recorder),
                UnityResDBBuildPolicy.Load(projectRoot),
                null,
                workspaceRoot);
            stage = UnityResDBMeasurementStage.Producer;
            Status = "Phase 5 " + ModeName + " measurement: capturing Unity facts.";
        }

        public bool IsTerminal => stage == UnityResDBMeasurementStage.Terminal;

        public string ReportPath { get; private set; }

        public string Status { get; private set; }

        private string ModeName => mode == UnityResDBMeasurementRunMode.Cold ? "cold" : "warm";

        public void RequestCancel()
        {
            if (IsTerminal || cancelRequested)
            {
                return;
            }

            cancelRequested = true;
            cancelRequestedTimestamp = Stopwatch.GetTimestamp();
            Status = "Phase 5 measurement cancellation requested.";
        }

        public void Tick()
        {
            if (IsTerminal)
            {
                return;
            }

            recorder.ObserveEditorUpdate(EditorApplication.timeSinceStartup);
            resources.Sample();
            if (cancelRequested)
            {
                if (!terminalRequested)
                {
                    CancelNow("cancelled_by_user");
                    return;
                }
            }

            if (terminalRequested)
            {
                TryFinalize();
                return;
            }

            if (HasExceededEndToEndBudget(endToEnd.Elapsed))
            {
                Fail(EndToEndBudgetFailure);
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Status = "Phase 5 measurement paused while Unity is busy.";
                return;
            }

            try
            {
                switch (stage)
                {
                    case UnityResDBMeasurementStage.Producer:
                        TickProducer();
                        break;
                    case UnityResDBMeasurementStage.Publisher:
                        TickPublisher();
                        break;
                    case UnityResDBMeasurementStage.Sidecar:
                        TickSidecar();
                        break;
                    case UnityResDBMeasurementStage.Finalizing:
                        TryFinalize();
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail(exception.ToString());
            }
        }

        internal static bool HasExceededEndToEndBudget(TimeSpan elapsed)
        {
            if (elapsed < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(elapsed));
            }

            return elapsed >= EndToEndBudget;
        }

        public void AbortForShutdown(string reason)
        {
            if (IsTerminal)
            {
                return;
            }

            cancelRequested = true;
            cancelRequestedTimestamp = Stopwatch.GetTimestamp();
            CancelNow(reason);
            if (!IsTerminal)
            {
                WaitForSidecarExitDuringShutdown();
                Complete(requestedVerdict, requestedFailure);
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            kernel?.Dispose();
            publisher?.Dispose();
            if (sidecarProcess != null)
            {
                TryStopSidecar();
                sidecarProcess.Dispose();
            }

            resources.Dispose();
        }

        private void TickProducer()
        {
            var work = Stopwatch.StartNew();
            kernel.Step(WorkBudget, MaxOperationsPerUpdate);
            work.Stop();
            recorder.ObserveMainThreadWorkUnit(work);
            if (kernel.IsResourceLimited || kernel.IsFailed)
            {
                throw new InvalidOperationException(kernel.LastError ?? "Producer measurement failed.");
            }

            if (!kernel.IsComplete)
            {
                Status = "Phase 5 " + ModeName + " measurement: " +
                    kernel.Phase.ToString().ToLowerInvariant() + " (" +
                    kernel.ProcessedUnitCount.ToString(CultureInfo.InvariantCulture) + " units).";
                return;
            }

            recorder.CompleteProducerPhases();
            snapshot = kernel.GetResult();
            kernel.Dispose();
            kernel = null;
            publisher = new UnityResDBStagedSnapshotPublisher(
                settings,
                snapshot,
                generation,
                workspaceRoot);
            publisherElapsed.Start();
            stage = UnityResDBMeasurementStage.Publisher;
            Status = "Phase 5 measurement: validating and publishing the isolated snapshot.";
        }

        private void TickPublisher()
        {
            var work = Stopwatch.StartNew();
            publisher.Step(WorkBudget, MaxOperationsPerUpdate);
            if (publisher.IsReadyToCommit)
            {
                publisher.Commit();
            }

            work.Stop();
            recorder.ObserveMainThreadWorkUnit(work);
            if (publisher.IsFailed)
            {
                throw new InvalidOperationException(publisher.LastError ?? "Snapshot publication failed.");
            }

            if (!publisher.IsComplete)
            {
                Status = "Phase 5 measurement: snapshot publication " +
                    publisher.Phase.ToString().ToLowerInvariant() + ".";
                return;
            }

            publisherElapsed.Stop();
            publisher.Dispose();
            publisher = null;
            assetSummaryTask = Task.Run(() => UnityResDBMeasurementAssetSummary.Read(snapshot));
            StartSidecar();
            stage = UnityResDBMeasurementStage.Sidecar;
            Status = "Phase 5 measurement: building isolated SQLite and opening the first query.";
        }

        private void TickSidecar()
        {
            if (!sidecarProcess.HasExited)
            {
                return;
            }

            sidecarElapsed.Stop();
            var stdout = sidecarProcess.StandardOutput.ReadToEnd();
            var stderr = sidecarProcess.StandardError.ReadToEnd();
            var exitCode = sidecarProcess.ExitCode;
            sidecarProcess.Dispose();
            sidecarProcess = null;
            if (exitCode != 0)
            {
                throw new InvalidOperationException(
                    "Sidecar measurement failed with exit code " + exitCode + ": " + stderr.Trim());
            }

            sidecarResult = UnityResDBProtocol.ParseCanonicalObject(
                Utf8.GetBytes(stdout),
                "sidecar_measurement");
            stage = UnityResDBMeasurementStage.Finalizing;
            Status = "Phase 5 measurement: finalizing the report.";
            TryFinalize();
        }

        private void TryFinalize()
        {
            if (terminalRequested)
            {
                if (!DisposeStoppedSidecar())
                {
                    Status = "Phase 5 measurement: waiting for the isolated sidecar to stop.";
                    return;
                }

                Complete(requestedVerdict, requestedFailure);
                return;
            }

            if (assetSummaryTask == null || !assetSummaryTask.IsCompleted)
            {
                return;
            }

            if (assetSummaryTask.IsFaulted)
            {
                var summaryError = assetSummaryTask.Exception;
                throw summaryError != null
                    ? (Exception)summaryError
                    : new InvalidOperationException("Asset summary task failed.");
            }

            assetSummary = assetSummaryTask.Result;
            Complete("passed", null);
        }

        private void StartSidecar()
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = sidecarExecutable,
                Arguments = "measure-build --project-root " + Quote(projectRoot) +
                    " --measurement-root " + Quote(workspaceRelative),
                WorkingDirectory = Path.GetDirectoryName(sidecarExecutable),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            sidecarProcess = Process.Start(startInfo);
            if (sidecarProcess == null)
            {
                throw new InvalidOperationException("The sidecar measurement process did not start.");
            }

            sidecarElapsed.Start();
        }

        private void CancelNow(string reason)
        {
            if (cancelRequestedTimestamp != 0L)
            {
                var elapsed = Stopwatch.GetTimestamp() - cancelRequestedTimestamp;
                cancellationLatencyMicroseconds = elapsed <= 0L
                    ? 0L
                    : (long)(elapsed * 1000000d / Stopwatch.Frequency);
            }

            BeginTerminal("cancelled", reason);
        }

        private void Fail(string message)
        {
            BeginTerminal("failed", message);
        }

        private void BeginTerminal(string requestedResult, string failure)
        {
            if (IsTerminal || terminalRequested)
            {
                return;
            }

            terminalRequested = true;
            requestedVerdict = requestedResult;
            requestedFailure = failure;
            TryStopSidecar();
            stage = UnityResDBMeasurementStage.Finalizing;
            TryFinalize();
        }

        private void Complete(string requestedVerdict, string failure)
        {
            if (IsTerminal)
            {
                return;
            }

            endToEnd.Stop();
            publisherElapsed.Stop();
            sidecarElapsed.Stop();
            recorder.CompleteProducerPhases();
            resources.Sample();
            error = failure;
            finishedUtc = DateTime.UtcNow;
            var isolation = guards.Compare();
            verdict = isolation.Unchanged ? requestedVerdict : "failed";
            if (!isolation.Unchanged)
            {
                error = string.IsNullOrEmpty(error)
                    ? "Production pointer or configuration changed during measurement."
                    : error + Environment.NewLine +
                      "Production pointer or configuration changed during measurement.";
            }

            try
            {
                WriteReports(isolation);
                Status = "Phase 5 " + ModeName + " measurement " + verdict + ".";
            }
            catch (Exception reportError)
            {
                verdict = "failed";
                error = string.IsNullOrEmpty(error)
                    ? reportError.ToString()
                    : error + Environment.NewLine + reportError;
                Status = "Phase 5 measurement failed while writing its report: " +
                    reportError.Message;
            }

            stage = UnityResDBMeasurementStage.Terminal;
        }

        private void WriteReports(UnityResDBMeasurementIsolationResult isolation)
        {
            var report = CreateReportObject(isolation);
            var jsonBytes = UnityResDBJson.Serialize(report, appendLf: true);
            var markdownBytes = Utf8.GetBytes(CreateMarkdown(isolation));
            var jsonPath = Path.Combine(runRoot, "report.json");
            var markdownPath = Path.Combine(runRoot, "report.md");
            WriteAtomic(jsonPath, jsonBytes);
            WriteAtomic(markdownPath, markdownBytes);
            WriteAtomic(Path.Combine(reportRoot, "latest.json"), jsonBytes);
            WriteAtomic(Path.Combine(reportRoot, "latest.md"), markdownBytes);
            ReportPath = markdownPath;
        }

        private IDictionary<string, object> CreateReportObject(
            UnityResDBMeasurementIsolationResult isolation)
        {
            var machine = UnityResDBJson.Object(
                UnityResDBJson.Member("device_model", SystemInfo.deviceModel ?? string.Empty),
                UnityResDBJson.Member("operating_system", SystemInfo.operatingSystem ?? string.Empty),
                UnityResDBJson.Member("processor_count", SystemInfo.processorCount),
                UnityResDBJson.Member("processor_type", SystemInfo.processorType ?? string.Empty),
                UnityResDBJson.Member(
                    "system_memory_bytes",
                    Math.Max(0L, (long)SystemInfo.systemMemorySize * 1024L * 1024L)));
            var identity = UnityResDBJson.Object(
                UnityResDBJson.Member("git_head", gitHead),
                UnityResDBJson.Member("instance_id", settings.InstanceId),
                UnityResDBJson.Member("machine", machine),
                UnityResDBJson.Member("package_version", PackageVersion),
                UnityResDBJson.Member("project_id", settings.ProjectId),
                UnityResDBJson.Member("project_root", projectRoot.Replace('\\', '/')),
                UnityResDBJson.Member("protocol_schema_version", settings.ProtocolSchemaVersion),
                UnityResDBJson.Member("settings_hash", settings.SettingsHash),
                UnityResDBJson.Member("unity_version", Application.unityVersion));
            var timings = UnityResDBJson.Object(
                UnityResDBJson.Member(
                    "cancellation_latency_us",
                    cancelRequested ? (object)cancellationLatencyMicroseconds : null),
                UnityResDBJson.Member(
                    "end_to_end_budget_us",
                    UnityResDBMeasurementDurationSeries.ToMicroseconds(EndToEndBudget)),
                UnityResDBJson.Member(
                    "end_to_end_us",
                    UnityResDBMeasurementDurationSeries.ToMicroseconds(endToEnd.Elapsed)),
                UnityResDBJson.Member(
                    "snapshot_publication_us",
                    UnityResDBMeasurementDurationSeries.ToMicroseconds(publisherElapsed.Elapsed)),
                UnityResDBJson.Member(
                    "sidecar_process_us",
                    UnityResDBMeasurementDurationSeries.ToMicroseconds(sidecarElapsed.Elapsed)));
            return UnityResDBJson.Object(
                UnityResDBJson.Member("counts", assetSummary == null ? null : assetSummary.ToJsonObject()),
                UnityResDBJson.Member("error", error),
                UnityResDBJson.Member("finished_utc", FormatUtc(finishedUtc)),
                UnityResDBJson.Member("identity", identity),
                UnityResDBJson.Member("isolation", isolation.ToJsonObject()),
                UnityResDBJson.Member("main_thread", recorder.ToJsonObject()),
                UnityResDBJson.Member("measurement_root", workspaceRelative),
                UnityResDBJson.Member("report_schema_version", 1),
                UnityResDBJson.Member("resources", resources.ToJsonObject()),
                UnityResDBJson.Member("run_mode", ModeName),
                UnityResDBJson.Member("sidecar", sidecarResult),
                UnityResDBJson.Member("started_utc", FormatUtc(startedUtc)),
                UnityResDBJson.Member("suite_revision", SuiteRevision),
                UnityResDBJson.Member("timings", timings),
                UnityResDBJson.Member("verdict", verdict));
        }

        private string CreateMarkdown(UnityResDBMeasurementIsolationResult isolation)
        {
            var builder = new StringBuilder();
            builder.AppendLine("# Unity ResDB Phase 5 Measurement");
            builder.AppendLine();
            builder.AppendLine("- Verdict: `" + verdict + "`");
            builder.AppendLine("- Run mode: `" + ModeName + "`");
            builder.AppendLine("- Started UTC: `" + FormatUtc(startedUtc) + "`");
            builder.AppendLine("- Finished UTC: `" + FormatUtc(finishedUtc) + "`");
            builder.AppendLine("- Git HEAD: `" + gitHead + "`");
            builder.AppendLine("- Unity: `" + Application.unityVersion + "`");
            builder.AppendLine("- Package: `" + PackageVersion + "`");
            builder.AppendLine();
            builder.AppendLine("## Result");
            builder.AppendLine();
            builder.AppendLine("| Metric | Value |");
            builder.AppendLine("| --- | ---: |");
            builder.AppendLine("| End-to-end | " + FormatMilliseconds(endToEnd.Elapsed) + " ms |");
            builder.AppendLine("| End-to-end budget | " +
                FormatMilliseconds(EndToEndBudget) + " ms |");
            builder.AppendLine("| Snapshot publication | " +
                FormatMilliseconds(publisherElapsed.Elapsed) + " ms |");
            builder.AppendLine("| Sidecar process | " + FormatMilliseconds(sidecarElapsed.Elapsed) + " ms |");
            if (assetSummary != null)
            {
                builder.AppendLine("| Eligible Assets | " + assetSummary.AssetCount + " |");
                builder.AppendLine("| Resources | " + assetSummary.ResourceCount + " |");
                builder.AppendLine("| Reference targets | " + assetSummary.ReferenceTargetCount + " |");
                builder.AppendLine("| Direct edges | " + assetSummary.EdgeCount + " |");
            }

            builder.AppendLine("| Production/config guards unchanged | " +
                (isolation.Unchanged ? "yes" : "no") + " |");
            AppendSidecarTimings(builder);
            AppendMainThreadTimings(builder);
            builder.AppendLine();
            builder.AppendLine("The JSON report beside this file contains per-phase timings, bounded " +
                "AssetDatabase call percentiles, Editor update gaps, process resources, type " +
                "distribution, isolated SQLite timings, and first-query readiness.");
            if (!string.IsNullOrEmpty(error))
            {
                builder.AppendLine();
                builder.AppendLine("## Error");
                builder.AppendLine();
                builder.AppendLine("```");
                builder.AppendLine(error.Replace("```", "'''"));
                builder.AppendLine("```");
            }

            return builder.ToString();
        }

        private void AppendSidecarTimings(StringBuilder builder)
        {
            if (sidecarResult == null ||
                !sidecarResult.TryGetValue("stage_timings_us", out var rawTimings) ||
                !(rawTimings is IDictionary<string, object> timings))
            {
                return;
            }

            builder.AppendLine();
            builder.AppendLine("## Sidecar Stages");
            builder.AppendLine();
            builder.AppendLine("| Stage | Duration (ms) |");
            builder.AppendLine("| --- | ---: |");
            AppendTimingRow(builder, timings, "Snapshot validation", "snapshot_validation");
            AppendTimingRow(builder, timings, "SQLite construction", "sqlite_construction");
            AppendTimingRow(builder, timings, "SQLite full validation", "sqlite_full_validation");
            AppendTimingRow(
                builder,
                timings,
                "Consumer shadow pointer commit",
                "consumer_shadow_pointer_commit");
            AppendTimingRow(
                builder,
                timings,
                "First query session open",
                "first_query_session_open");
            AppendTimingRow(builder, timings, "First bounded Search", "first_bounded_search");
        }

        private void AppendMainThreadTimings(StringBuilder builder)
        {
            var mainThread = recorder.ToJsonObject();
            builder.AppendLine();
            builder.AppendLine("## Main Thread");
            builder.AppendLine();
            builder.AppendLine("| Operation | Count | p50 (ms) | p95 (ms) | p99 (ms) | Max (ms) |");
            builder.AppendLine("| --- | ---: | ---: | ---: | ---: | ---: |");
            AppendDistributionRow(
                builder,
                "Main-thread work unit",
                (IDictionary<string, object>)mainThread["main_thread_work_units"]);
            AppendDistributionRow(
                builder,
                "Editor update gap",
                (IDictionary<string, object>)mainThread["editor_update_gaps"]);
            var api = (IDictionary<string, object>)mainThread["asset_database_calls"];
            foreach (var pair in api)
            {
                AppendDistributionRow(
                    builder,
                    pair.Key,
                    (IDictionary<string, object>)pair.Value);
            }

            var unresponsive =
                (IDictionary<string, object>)mainThread["unresponsive_intervals"];
            builder.AppendLine();
            builder.AppendLine("Unresponsive intervals (>= 100 ms): `" +
                Convert.ToInt64(unresponsive["count"], CultureInfo.InvariantCulture) + "`; max `" +
                FormatMicroseconds(unresponsive["maximum_us"]) + " ms`.");
        }

        private static void AppendTimingRow(
            StringBuilder builder,
            IDictionary<string, object> timings,
            string label,
            string key)
        {
            if (timings.TryGetValue(key, out var value))
            {
                builder.AppendLine("| " + label + " | " + FormatMicroseconds(value) + " |");
            }
        }

        private static void AppendDistributionRow(
            StringBuilder builder,
            string label,
            IDictionary<string, object> distribution)
        {
            builder.AppendLine("| " + label + " | " +
                Convert.ToInt64(distribution["count"], CultureInfo.InvariantCulture) + " | " +
                FormatMicroseconds(distribution["p50_us"]) + " | " +
                FormatMicroseconds(distribution["p95_us"]) + " | " +
                FormatMicroseconds(distribution["p99_us"]) + " | " +
                FormatMicroseconds(distribution["maximum_us"]) + " |");
        }

        private static string FormatMicroseconds(object value)
        {
            return (Convert.ToInt64(value, CultureInfo.InvariantCulture) / 1000d).ToString(
                "F3",
                CultureInfo.InvariantCulture);
        }

        private void WriteAtomic(string path, byte[] bytes)
        {
            var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(projectRoot);
            path = UnityResDBAtomicFile.RequireUnder(defaultRoot, path, "measurement report");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (File.Exists(path))
            {
                UnityResDBAtomicFile.Replace(defaultRoot, path, bytes);
            }
            else
            {
                UnityResDBAtomicFile.WriteNew(defaultRoot, path, bytes);
            }
        }

        private void TryStopSidecar()
        {
            if (sidecarProcess == null)
            {
                return;
            }

            try
            {
                if (!sidecarProcess.HasExited)
                {
                    sidecarProcess.Kill();
                }
            }
            catch
            {
            }
        }

        private bool DisposeStoppedSidecar()
        {
            if (sidecarProcess == null)
            {
                return true;
            }

            try
            {
                if (!sidecarProcess.HasExited)
                {
                    return false;
                }
            }
            catch
            {
            }

            sidecarProcess.Dispose();
            sidecarProcess = null;
            return true;
        }

        private void WaitForSidecarExitDuringShutdown()
        {
            if (sidecarProcess == null)
            {
                return;
            }

            TryStopSidecar();
            try
            {
                sidecarProcess.WaitForExit(2000);
            }
            catch
            {
            }

            DisposeStoppedSidecar();
        }

        private static string ResolveSidecarExecutable(string defaultResDbRoot)
        {
            var runtimeRoot = UnityResDBAtomicFile.RequireUnder(
                defaultResDbRoot,
                Path.Combine(defaultResDbRoot, "runtime"),
                "ResDB runtime root");
            var activePath = UnityResDBAtomicFile.RequireUnder(
                defaultResDbRoot,
                Path.Combine(runtimeRoot, "active-runtime.json"),
                "active runtime pointer");
            if (!File.Exists(activePath))
            {
                throw new FileNotFoundException(
                    "Project-local ResDB runtime is not installed.",
                    activePath);
            }

            var active = UnityResDBJson.RequireObject(
                UnityResDBJson.Parse(File.ReadAllBytes(activePath)),
                "active_runtime");
            UnityResDBJson.RequireExactMembers(
                active,
                "active_runtime",
                "active_runtime_schema_version",
                "server_version",
                "runtime_identifier",
                "runtime_directory",
                "manifest_file",
                "manifest_sha256");
            if (UnityResDBJson.RequireInteger(
                    active,
                    "active_runtime_schema_version",
                    "active_runtime") != 1L ||
                !string.Equals(
                    UnityResDBJson.RequireString(active, "server_version", "active_runtime"),
                    PackageVersion,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    UnityResDBJson.RequireString(active, "runtime_identifier", "active_runtime"),
                    "win-x64",
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Project-local ResDB runtime does not match package " +
                    PackageVersion + ".");
            }

            var distribution = ResolveRelative(
                runtimeRoot,
                UnityResDBJson.RequireString(active, "runtime_directory", "active_runtime"),
                "runtime_directory");
            var manifestPath = ResolveRelative(
                distribution,
                UnityResDBJson.RequireString(active, "manifest_file", "active_runtime"),
                "manifest_file");
            var expectedManifestHash = UnityResDBProtocol.RequireSha256(
                UnityResDBJson.RequireString(active, "manifest_sha256", "active_runtime"),
                "active_runtime.manifest_sha256");
            if (!File.Exists(manifestPath) || !string.Equals(
                    UnityResDBJson.Sha256Hex(manifestPath),
                    expectedManifestHash,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException("Project-local runtime manifest is missing or invalid.");
            }

            var manifest = UnityResDBJson.RequireObject(
                UnityResDBJson.Parse(File.ReadAllBytes(manifestPath)),
                "runtime_manifest");
            var entryPoint = UnityResDBJson.RequireString(
                manifest,
                "entry_point",
                "runtime_manifest");
            if (!string.Equals(entryPoint, "UnityResDB.Sidecar.exe", StringComparison.Ordinal))
            {
                throw new InvalidDataException("Runtime entry point is unsupported.");
            }

            var executable = ResolveRelative(distribution, entryPoint, "runtime entry point");
            if (!File.Exists(executable))
            {
                throw new FileNotFoundException("Runtime entry point is missing.", executable);
            }

            return executable;
        }

        private static string CreateWorkspaceId(string reportRoot)
        {
            var workRoot = Path.Combine(reportRoot, "work");
            for (var attempt = 0; attempt < 16; attempt++)
            {
                var value = Guid.NewGuid().ToString("N").Substring(0, 8);
                if (!Directory.Exists(Path.Combine(workRoot, value)))
                {
                    return value;
                }
            }

            throw new IOException("Could not allocate a unique Phase 5 measurement workspace.");
        }

        private static string MakeRelative(string root, string path)
        {
            var fullRoot = Path.GetFullPath(root).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            var fullPath = UnityResDBAtomicFile.RequireUnder(fullRoot, path, "measurement workspace");
            return fullPath.Substring(fullRoot.Length + 1).Replace('\\', '/');
        }

        private static string ResolveRelative(string root, string relative, string label)
        {
            if (string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative))
            {
                throw new InvalidDataException(label + " must be a relative path.");
            }

            var normalized = relative.Replace('\\', '/');
            var segments = normalized.Split('/');
            if (segments.Any(value => string.IsNullOrEmpty(value) || value == "." || value == ".." ||
                value.IndexOf(':') >= 0))
            {
                throw new InvalidDataException(label + " contains an invalid path segment.");
            }

            var fullRoot = Path.GetFullPath(root).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            var fullPath = Path.GetFullPath(Path.Combine(fullRoot, Path.Combine(segments)));
            if (!fullPath.StartsWith(
                    fullRoot + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(label + " escapes its root.");
            }

            return fullPath;
        }

        private static string FindRepositoryRoot(string start)
        {
            var current = new DirectoryInfo(start);
            while (current != null)
            {
                if (Directory.Exists(Path.Combine(current.FullName, ".git")) ||
                    File.Exists(Path.Combine(current.FullName, ".git")))
                {
                    return current.FullName;
                }

                current = current.Parent;
            }

            throw new InvalidDataException("Unity project is not inside a Git repository.");
        }

        private static string TryReadGitHead(string root)
        {
            try
            {
                var gitPath = Path.Combine(root, ".git");
                var gitDirectory = gitPath;
                if (File.Exists(gitPath))
                {
                    var pointer = File.ReadAllText(gitPath, Utf8).Trim();
                    if (!pointer.StartsWith("gitdir:", StringComparison.OrdinalIgnoreCase))
                    {
                        return "unknown";
                    }

                    var value = pointer.Substring("gitdir:".Length).Trim();
                    gitDirectory = Path.GetFullPath(Path.Combine(root, value));
                }

                var head = File.ReadAllText(Path.Combine(gitDirectory, "HEAD"), Utf8).Trim();
                if (!head.StartsWith("ref: ", StringComparison.Ordinal))
                {
                    return head;
                }

                var reference = head.Substring("ref: ".Length);
                var loose = Path.Combine(gitDirectory, reference.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(loose))
                {
                    return File.ReadAllText(loose, Utf8).Trim();
                }

                var packed = Path.Combine(gitDirectory, "packed-refs");
                if (File.Exists(packed))
                {
                    foreach (var line in File.ReadLines(packed, Utf8))
                    {
                        if (line.StartsWith("#", StringComparison.Ordinal) ||
                            line.StartsWith("^", StringComparison.Ordinal))
                        {
                            continue;
                        }

                        var split = line.IndexOf(' ');
                        if (split > 0 && string.Equals(
                                line.Substring(split + 1),
                                reference,
                                StringComparison.Ordinal))
                        {
                            return line.Substring(0, split);
                        }
                    }
                }
            }
            catch
            {
            }

            return "unknown";
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        private static string FormatUtc(DateTime value)
        {
            return value.ToUniversalTime().ToString(
                "yyyy-MM-dd'T'HH:mm:ss.fff'Z'",
                CultureInfo.InvariantCulture);
        }

        private static string FormatMilliseconds(TimeSpan value)
        {
            return value.TotalMilliseconds.ToString("F3", CultureInfo.InvariantCulture);
        }
    }

    internal sealed class UnityResDBMeasurementGuardSet
    {
        private readonly string projectRoot;
        private readonly string repositoryRoot;
        private readonly IList<UnityResDBMeasurementFileFingerprint> before;

        private UnityResDBMeasurementGuardSet(
            string projectRoot,
            string repositoryRoot,
            IList<UnityResDBMeasurementFileFingerprint> before)
        {
            this.projectRoot = projectRoot;
            this.repositoryRoot = repositoryRoot;
            this.before = before;
        }

        public static UnityResDBMeasurementGuardSet Capture(
            string projectRoot,
            string repositoryRoot,
            string defaultResDbRoot)
        {
            var paths = new[]
            {
                new KeyValuePair<string, string>(
                    "producer_activation",
                    Path.Combine(defaultResDbRoot, "control", "producer-activation.json")),
                new KeyValuePair<string, string>(
                    "producer_state",
                    Path.Combine(defaultResDbRoot, "state", "producer-state.json")),
                new KeyValuePair<string, string>(
                    "consumer_state",
                    Path.Combine(defaultResDbRoot, "index", "consumer-state.json")),
                new KeyValuePair<string, string>(
                    "resdb_runtime_pointer",
                    Path.Combine(defaultResDbRoot, "runtime", "active-runtime.json")),
                new KeyValuePair<string, string>(
                    "project_settings",
                    Path.Combine(projectRoot, "ProjectSettings", "UnityResDBSettings.json")),
                new KeyValuePair<string, string>(
                    "codex_project_config",
                    Path.Combine(repositoryRoot, ".codex", "config.toml"))
            };
            return new UnityResDBMeasurementGuardSet(
                projectRoot,
                repositoryRoot,
                paths.Select(pair => UnityResDBMeasurementFileFingerprint.Capture(
                    pair.Key,
                    pair.Value)).ToList());
        }

        public UnityResDBMeasurementIsolationResult Compare()
        {
            var results = new List<UnityResDBMeasurementFingerprintComparison>();
            foreach (var original in before)
            {
                results.Add(new UnityResDBMeasurementFingerprintComparison(
                    original,
                    UnityResDBMeasurementFileFingerprint.Capture(original.Label, original.Path)));
            }

            return new UnityResDBMeasurementIsolationResult(projectRoot, repositoryRoot, results);
        }
    }

    internal sealed class UnityResDBMeasurementFileFingerprint
    {
        private UnityResDBMeasurementFileFingerprint(
            string label,
            string path,
            bool exists,
            long length,
            string sha256)
        {
            Label = label;
            Path = path;
            Exists = exists;
            Length = length;
            Sha256 = sha256;
        }

        public string Label { get; }

        public string Path { get; }

        public bool Exists { get; }

        public long Length { get; }

        public string Sha256 { get; }

        public static UnityResDBMeasurementFileFingerprint Capture(string label, string path)
        {
            path = System.IO.Path.GetFullPath(path);
            if (!File.Exists(path))
            {
                return new UnityResDBMeasurementFileFingerprint(label, path, false, 0L, null);
            }

            return new UnityResDBMeasurementFileFingerprint(
                label,
                path,
                true,
                new FileInfo(path).Length,
                UnityResDBJson.Sha256Hex(path));
        }

        public bool ContentEquals(UnityResDBMeasurementFileFingerprint other)
        {
            return other != null && Exists == other.Exists && Length == other.Length &&
                string.Equals(Sha256, other.Sha256, StringComparison.Ordinal);
        }
    }

    internal sealed class UnityResDBMeasurementFingerprintComparison
    {
        public UnityResDBMeasurementFingerprintComparison(
            UnityResDBMeasurementFileFingerprint before,
            UnityResDBMeasurementFileFingerprint after)
        {
            Before = before ?? throw new ArgumentNullException(nameof(before));
            After = after ?? throw new ArgumentNullException(nameof(after));
        }

        public UnityResDBMeasurementFileFingerprint Before { get; }

        public UnityResDBMeasurementFileFingerprint After { get; }

        public bool Unchanged => Before.ContentEquals(After);

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("after_exists", After.Exists),
                UnityResDBJson.Member("after_sha256", After.Sha256),
                UnityResDBJson.Member("before_exists", Before.Exists),
                UnityResDBJson.Member("before_sha256", Before.Sha256),
                UnityResDBJson.Member("label", Before.Label),
                UnityResDBJson.Member("unchanged", Unchanged));
        }
    }

    internal sealed class UnityResDBMeasurementIsolationResult
    {
        private readonly IList<UnityResDBMeasurementFingerprintComparison> comparisons;

        public UnityResDBMeasurementIsolationResult(
            string projectRoot,
            string repositoryRoot,
            IList<UnityResDBMeasurementFingerprintComparison> comparisons)
        {
            ProjectRoot = projectRoot;
            RepositoryRoot = repositoryRoot;
            this.comparisons = comparisons ?? throw new ArgumentNullException(nameof(comparisons));
        }

        public string ProjectRoot { get; }

        public string RepositoryRoot { get; }

        public bool Unchanged => comparisons.All(value => value.Unchanged);

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member(
                    "guards",
                    comparisons.Select(value => (object)value.ToJsonObject()).ToList()),
                UnityResDBJson.Member("mcp_config_unchanged", Find("codex_project_config")),
                UnityResDBJson.Member("production_consumer_unchanged", Find("consumer_state")),
                UnityResDBJson.Member("production_producer_unchanged", Find("producer_state")),
                UnityResDBJson.Member("producer_activation_absent", IsAbsent("producer_activation")),
                UnityResDBJson.Member("project_settings_unchanged", Find("project_settings")),
                UnityResDBJson.Member("unchanged", Unchanged));
        }

        private bool Find(string label)
        {
            return comparisons.Single(value => value.Before.Label == label).Unchanged;
        }

        private bool IsAbsent(string label)
        {
            var value = comparisons.Single(item => item.Before.Label == label);
            return !value.Before.Exists && !value.After.Exists;
        }
    }
}
