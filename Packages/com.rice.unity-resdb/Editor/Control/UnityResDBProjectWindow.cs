#nullable disable

using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBProjectWindow : EditorWindow
    {
        private const double RefreshIntervalSeconds = 0.5d;

        private static readonly string[] TabNames =
        {
            "Setup", "Index", "Status", "MCP", "Query"
        };

        private UnityResDBExternalControlStore controlStore;
        private UnityResDBCodexMcpRegistrationStore mcpStore;
        private UnityResDBExternalProjectConfiguration configuration;
        private UnityResDBExternalServiceStatus serviceStatus;
        private UnityResDBProjectRuntime projectRuntime;
        private UnityResDBCodexMcpRegistrationSnapshot mcpRegistration;
        private UnityResDBExternalCommand indexRequest;
        private UnityResDBExternalCommand runControlRequest;
        private UnityResDBExternalCommand cancelRequest;
        private string configurationError;
        private string statusError;
        private string requestError;
        private string runtimeError;
        private string mcpError;
        private string actionMessage;
        private bool actionFailed;
        private UnityResDBExternalQueryOperation queryOperation;
        private string queryMembers = string.Empty;
        private int queryTotalResultLimit = 50;
        private int queryMaxDepth = 1;
        private bool queryRequireFresh;
        private string queryState = "Idle";
        private string queryError;
        private CancellationTokenSource queryCancellation;
        private Task<UnityResDBExternalQueryRunResult> queryTask;
        private UnityResDBExternalQueryRunResult queryResult;
        private int selectedTab;
        private Vector2 scroll;
        private double nextRefreshAt;

        [MenuItem("Tools/Unity ResDB/Project Control", false, 1)]
        private static void Open()
        {
            var window = GetWindow<UnityResDBProjectWindow>();
            window.titleContent = new GUIContent("Unity ResDB");
            window.minSize = new Vector2(680f, 500f);
            window.Show();
        }

        private void OnEnable()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            controlStore = new UnityResDBExternalControlStore(projectRoot);
            mcpStore = new UnityResDBCodexMcpRegistrationStore(projectRoot);
            RefreshState();
        }

        private void OnDisable()
        {
            if (queryCancellation == null)
            {
                return;
            }

            var cancellation = queryCancellation;
            var task = queryTask;
            queryCancellation = null;
            queryTask = null;
            cancellation.Cancel();
            if (task == null)
            {
                cancellation.Dispose();
                return;
            }

            task.ContinueWith(completed =>
            {
                if (completed.IsFaulted)
                {
                    var ignored = completed.Exception;
                }

                cancellation.Dispose();
            }, TaskScheduler.Default);
        }

        private void OnProjectChange()
        {
            RefreshState();
            Repaint();
        }

        private void OnInspectorUpdate()
        {
            if (EditorApplication.timeSinceStartup < nextRefreshAt)
            {
                return;
            }

            ObserveQueryCompletion();
            RefreshState();
            Repaint();
        }

        private void OnGUI()
        {
            if (controlStore == null)
            {
                OnEnable();
            }

            EditorGUILayout.Space(8f);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Unity ResDB", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Refresh", GUILayout.Width(84f), GUILayout.Height(22f)))
                {
                    RefreshState();
                }
            }

            EditorGUILayout.Space(5f);
            selectedTab = GUILayout.Toolbar(selectedTab, TabNames, GUILayout.Height(24f));
            EditorGUILayout.Space(8f);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            switch (selectedTab)
            {
                case 0:
                    DrawSetup();
                    break;
                case 1:
                    DrawIndex();
                    break;
                case 2:
                    DrawStatus();
                    break;
                case 3:
                    DrawMcp();
                    break;
                case 4:
                    DrawQuery();
                    break;
            }

            DrawActionMessage();
            EditorGUILayout.EndScrollView();
        }

        private void DrawSetup()
        {
            DrawSectionTitle("Project Setup");
            DrawValue("Project", controlStore.Paths.ProjectRoot);
            DrawValue("Package", UnityResDBExternalControlProtocol.PackageVersion);
            DrawValue("State", GetConfigurationState());
            if (configuration != null)
            {
                DrawValue("Project ID", configuration.ProjectId);
                DrawValue("Initialized", configuration.InitializedUtc);
                DrawValue("Roots", string.Join(", ", configuration.Roots));
                DrawValue("Excludes", string.Join(", ", configuration.Excludes));
                DrawValue("Providers", string.Join(", ", configuration.Providers));
                DrawValue("Limits", configuration.LimitsProfile);
            }

            if (!string.IsNullOrEmpty(configurationError))
            {
                EditorGUILayout.HelpBox(configurationError, MessageType.Error);
            }

            EditorGUILayout.Space(10f);
            using (new EditorGUI.DisabledScope(
                configuration != null || !string.IsNullOrEmpty(configurationError)))
            {
                if (GUILayout.Button("Initialize Project", GUILayout.Height(30f)))
                {
                    RunAction(() =>
                    {
                        controlStore.InitializeDefault(Application.unityVersion, DateTime.UtcNow);
                        actionMessage = "Project initialized.";
                    });
                }
            }
        }

        private void DrawIndex()
        {
            DrawSectionTitle("Index Control");
            DrawValue("Configuration", GetConfigurationState());
            DrawValue("Service", serviceStatus == null ? "Unavailable" : serviceStatus.ServiceState);
            DrawValue(
                "Active generation",
                serviceStatus == null || string.IsNullOrEmpty(serviceStatus.ActiveGeneration)
                    ? "None"
                    : serviceStatus.ActiveGeneration);
            DrawValue(
                "Index request",
                indexRequest == null
                    ? "None"
                    : UnityResDBExternalCommand.KindToString(indexRequest.Kind));
            DrawValue(
                "Run control",
                runControlRequest == null
                    ? "None"
                    : UnityResDBExternalCommand.KindToString(runControlRequest.Kind));
            DrawValue("Cancellation", cancelRequest == null ? "None" : "Pending");

            DrawControlErrors();
            EditorGUILayout.Space(10f);

            var configured = configuration != null && string.IsNullOrEmpty(configurationError);
            var firstFullComplete = serviceStatus != null && serviceStatus.FirstFullComplete;
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!configured || indexRequest != null))
                {
                    var label = firstFullComplete ? "Full Rebuild" : "First Full Index";
                    if (GUILayout.Button(label, GUILayout.Height(30f)))
                    {
                        Enqueue(UnityResDBExternalCommandKind.FullIndex);
                    }
                }

                using (new EditorGUI.DisabledScope(
                    !configured || !firstFullComplete || indexRequest != null))
                {
                    if (GUILayout.Button("Incremental", GUILayout.Height(30f)))
                    {
                        Enqueue(UnityResDBExternalCommandKind.IncrementalIndex);
                    }
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(
                    !configured || serviceStatus == null || serviceStatus.Paused ||
                    runControlRequest != null))
                {
                    if (GUILayout.Button("Pause", GUILayout.Height(26f)))
                    {
                        Enqueue(UnityResDBExternalCommandKind.Pause);
                    }
                }

                using (new EditorGUI.DisabledScope(
                    !configured || serviceStatus == null || !serviceStatus.Paused ||
                    runControlRequest != null))
                {
                    if (GUILayout.Button("Resume", GUILayout.Height(26f)))
                    {
                        Enqueue(UnityResDBExternalCommandKind.Resume);
                    }
                }

                var running = serviceStatus != null &&
                    (serviceStatus.ServiceState == "running" ||
                     serviceStatus.ServiceState == "draining");
                using (new EditorGUI.DisabledScope(
                    !configured || (!running && indexRequest == null) || cancelRequest != null))
                {
                    if (GUILayout.Button("Cancel", GUILayout.Height(26f)))
                    {
                        Enqueue(UnityResDBExternalCommandKind.Cancel);
                    }
                }
            }
        }

        private void DrawStatus()
        {
            DrawSectionTitle("Project Service Status");
            DrawValue("Configuration", GetConfigurationState());
            if (!string.IsNullOrEmpty(configurationError))
            {
                EditorGUILayout.HelpBox(configurationError, MessageType.Error);
            }

            if (!string.IsNullOrEmpty(statusError))
            {
                EditorGUILayout.HelpBox(statusError, MessageType.Error);
                return;
            }

            if (serviceStatus == null)
            {
                DrawValue("Service", "Unavailable");
                DrawValue("Worker", "None");
                DrawValue("Automatic start", "Not eligible");
                return;
            }

            DrawValue("Service", serviceStatus.ServiceState);
            DrawValue("Worker", serviceStatus.WorkerPhase);
            DrawValue("Updated", serviceStatus.UpdatedUtc);
            DrawValue("Paused", serviceStatus.Paused ? "Yes" : "No");
            DrawValue("Dirty", serviceStatus.Dirty ? "Yes" : "No");
            DrawValue(
                "Automatic start",
                serviceStatus.FirstFullComplete ? "Eligible" : "Not eligible");
            DrawValue(
                "Generation",
                string.IsNullOrEmpty(serviceStatus.ActiveGeneration)
                    ? "None"
                    : serviceStatus.ActiveGeneration);

            EditorGUILayout.Space(8f);
            var progress = serviceStatus.TotalRecords == 0
                ? 0f
                : Mathf.Clamp01(
                    (float)((double)serviceStatus.ProcessedRecords / serviceStatus.TotalRecords));
            var progressRect = EditorGUILayout.GetControlRect(false, 20f);
            EditorGUI.ProgressBar(
                progressRect,
                progress,
                serviceStatus.ProcessedRecords.ToString(CultureInfo.InvariantCulture) + " / " +
                serviceStatus.TotalRecords.ToString(CultureInfo.InvariantCulture));
            EditorGUILayout.Space(4f);

            DrawValue("Assets", serviceStatus.AssetCount.ToString(CultureInfo.InvariantCulture));
            DrawValue("Edges", serviceStatus.EdgeCount.ToString(CultureInfo.InvariantCulture));
            DrawValue(
                "Service uptime",
                FormatMilliseconds(serviceStatus.ElapsedMilliseconds));
            DrawValue("CPU", FormatMilliseconds(serviceStatus.CpuMilliseconds));
            DrawValue("Working set", EditorUtility.FormatBytes(serviceStatus.WorkingSetBytes));
            DrawValue("Database", EditorUtility.FormatBytes(serviceStatus.DatabaseBytes));
            if (!string.IsNullOrEmpty(serviceStatus.LastError))
            {
                EditorGUILayout.HelpBox(serviceStatus.LastError, MessageType.Error);
            }
        }

        private void DrawMcp()
        {
            DrawSectionTitle("Codex MCP");
            DrawValue("Project configuration", configuration == null ? "Missing" : "Present");
            DrawValue("Runtime", projectRuntime == null ? "Unavailable" : "Validated");
            DrawValue("Project Service", UnityResDBProjectServiceSupervisor.State);
            DrawValue(
                "Registration",
                mcpRegistration == null
                    ? "Unavailable"
                    : FormatMcpState(mcpRegistration.State));
            DrawValue("Scope", "Project-local");
            DrawValue("Index authority", "Read-only");
            if (mcpRegistration != null)
            {
                DrawValue("Repository", mcpRegistration.RepositoryRoot);
                DrawValue("Config", mcpRegistration.ConfigurationPath);
            }

            if (!string.IsNullOrEmpty(runtimeError))
            {
                EditorGUILayout.HelpBox(runtimeError, MessageType.Warning);
            }

            if (!string.IsNullOrEmpty(UnityResDBProjectServiceSupervisor.LastError))
            {
                EditorGUILayout.HelpBox(
                    UnityResDBProjectServiceSupervisor.LastError,
                    MessageType.Warning);
            }

            if (!string.IsNullOrEmpty(mcpError))
            {
                EditorGUILayout.HelpBox(mcpError, MessageType.Error);
            }
            else if (mcpRegistration != null &&
                mcpRegistration.State != UnityResDBCodexMcpRegistrationState.Configured)
            {
                EditorGUILayout.HelpBox(mcpRegistration.Message, MessageType.Info);
            }

            EditorGUILayout.Space(10f);
            var canMutate = configuration != null && projectRuntime != null &&
                mcpRegistration != null && string.IsNullOrEmpty(mcpError);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(
                    !canMutate ||
                    mcpRegistration.State != UnityResDBCodexMcpRegistrationState.Missing))
                {
                    if (GUILayout.Button("Configure", GUILayout.Height(28f)))
                    {
                        RunAction(() =>
                        {
                            mcpStore.Configure();
                            actionMessage =
                                "Project Codex MCP configured. Start a new Codex task to load it.";
                        });
                    }
                }

                using (new EditorGUI.DisabledScope(mcpRegistration == null))
                {
                    if (GUILayout.Button("Validate", GUILayout.Height(28f)))
                    {
                        RunAction(() =>
                        {
                            var validation = mcpStore.Inspect();
                            if (validation.State !=
                                UnityResDBCodexMcpRegistrationState.Configured)
                            {
                                throw new InvalidDataException(validation.Message);
                            }

                            actionMessage = "Project Codex MCP registration is valid.";
                        });
                    }
                }

                using (new EditorGUI.DisabledScope(
                    !canMutate ||
                    mcpRegistration.State !=
                    UnityResDBCodexMcpRegistrationState.RepairRequired))
                {
                    if (GUILayout.Button("Repair", GUILayout.Height(28f)))
                    {
                        RunAction(() =>
                        {
                            mcpStore.Repair();
                            actionMessage =
                                "Project Codex MCP repaired. Start a new Codex task to load it.";
                        });
                    }
                }

                using (new EditorGUI.DisabledScope(
                    mcpRegistration == null ||
                    !mcpRegistration.HasServerBlock ||
                    mcpRegistration.State == UnityResDBCodexMcpRegistrationState.Conflict))
                {
                    if (GUILayout.Button("Remove", GUILayout.Height(28f)) &&
                        EditorUtility.DisplayDialog(
                            "Remove Unity ResDB MCP",
                            "Remove only the project-level mcp_servers.unity_resdb block?",
                            "Remove",
                            "Cancel"))
                    {
                        RunAction(() =>
                        {
                            mcpStore.Remove();
                            actionMessage =
                                "Project Codex MCP removed. Existing tasks keep their current process.";
                        });
                    }
                }
            }
        }

        private void DrawQuery()
        {
            DrawSectionTitle("Read-only Query");
            DrawValue(
                "Generation",
                serviceStatus == null || string.IsNullOrEmpty(serviceStatus.ActiveGeneration)
                    ? "Unavailable"
                    : serviceStatus.ActiveGeneration);
            DrawValue("Query Manager", queryState);
            DrawValue("Write authority", "None");

            EditorGUILayout.Space(10f);
            queryOperation = (UnityResDBExternalQueryOperation)EditorGUILayout.EnumPopup(
                "Operation",
                queryOperation);
            EditorGUILayout.LabelField("Members");
            queryMembers = EditorGUILayout.TextArea(
                queryMembers ?? string.Empty,
                GUILayout.MinHeight(96f));
            if (queryOperation != UnityResDBExternalQueryOperation.Get)
            {
                queryTotalResultLimit = EditorGUILayout.IntSlider(
                    "Total result limit",
                    queryTotalResultLimit,
                    1,
                    UnityResDBExternalQueryBatch.MaximumTotalResultLimit);
            }

            if (UnityResDBExternalQueryOperations.IsGraph(queryOperation))
            {
                queryMaxDepth = EditorGUILayout.IntSlider(
                    "Maximum depth",
                    queryMaxDepth,
                    1,
                    UnityResDBExternalQueryBatch.MaximumDepth);
            }

            queryRequireFresh = EditorGUILayout.Toggle("Require fresh", queryRequireFresh);
            EditorGUILayout.Space(8f);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(
                    configuration == null || queryTask != null))
                {
                    if (GUILayout.Button("Run Batch", GUILayout.Height(30f)))
                    {
                        StartQuery();
                    }
                }

                using (new EditorGUI.DisabledScope(
                    queryTask == null || queryCancellation == null ||
                    queryCancellation.IsCancellationRequested))
                {
                    if (GUILayout.Button("Cancel", GUILayout.Width(100f), GUILayout.Height(30f)))
                    {
                        queryCancellation.Cancel();
                        queryState = "Cancelling";
                    }
                }
            }

            if (!string.IsNullOrEmpty(queryError))
            {
                EditorGUILayout.HelpBox(queryError, MessageType.Error);
            }

            if (queryResult != null)
            {
                EditorGUILayout.Space(10f);
                DrawValue("Run", queryResult.RunId);
                DrawValue("Status", queryResult.Status);
                DrawValue(
                    "Elapsed",
                    (queryResult.ElapsedMicroseconds / 1000d).ToString(
                        "0.### ms",
                        CultureInfo.InvariantCulture));
                DrawValue(
                    "Results",
                    queryResult.ResultCount.ToString(CultureInfo.InvariantCulture));
                DrawValue(
                    "Truncated members",
                    queryResult.TruncatedMemberCount.ToString(CultureInfo.InvariantCulture));
                DrawValue(
                    "Analysis complete",
                    queryResult.Generation == null
                        ? "Unavailable"
                        : queryResult.AnalysisComplete ? "Yes" : "No");
                DrawValue("Freshness", queryResult.Freshness ?? "Unavailable");
                if (!string.IsNullOrEmpty(queryResult.MarkdownReportPath))
                {
                    DrawValue(
                        "Report",
                        MakeProjectRelative(queryResult.MarkdownReportPath));
                    if (GUILayout.Button("Reveal Report", GUILayout.Height(26f)))
                    {
                        EditorUtility.RevealInFinder(queryResult.MarkdownReportPath);
                    }
                }
            }
        }

        private void StartQuery()
        {
            try
            {
                var batch = UnityResDBExternalQueryBatch.Create(
                    queryOperation,
                    queryMembers,
                    queryTotalResultLimit,
                    queryMaxDepth,
                    queryRequireFresh);
                queryCancellation = new CancellationTokenSource();
                queryTask = UnityResDBExternalQueryRunner.Start(
                    controlStore.Paths.ProjectRoot,
                    configuration,
                    batch,
                    queryCancellation.Token);
                queryResult = null;
                queryError = null;
                queryState = "Running " + batch.OperationName + " batch";
            }
            catch (Exception exception) when (
                exception is InvalidDataException ||
                exception is ArgumentException ||
                exception is OverflowException)
            {
                queryCancellation?.Dispose();
                queryCancellation = null;
                queryTask = null;
                queryState = "Input rejected";
                queryError = exception.Message;
            }
        }

        private void ObserveQueryCompletion()
        {
            if (queryTask == null || !queryTask.IsCompleted)
            {
                return;
            }

            var completed = queryTask;
            queryTask = null;
            try
            {
                queryResult = completed.GetAwaiter().GetResult();
                queryState = queryResult.Status == "succeeded"
                    ? "Completed"
                    : queryResult.Status == "cancelled" ? "Cancelled" : "Failed";
                queryError = queryResult.ErrorMessage;
            }
            catch (Exception exception)
            {
                queryResult = null;
                queryState = "Failed";
                queryError = "The background query task failed: " + exception.Message;
            }
            finally
            {
                queryCancellation?.Dispose();
                queryCancellation = null;
            }
        }

        private void Enqueue(UnityResDBExternalCommandKind kind)
        {
            RunAction(() =>
            {
                var command = controlStore.Enqueue(kind, Application.unityVersion, DateTime.UtcNow);
                actionMessage = UnityResDBExternalCommand.KindToString(command.Kind) +
                    " request queued.";
            });
        }

        private void RunAction(Action action)
        {
            try
            {
                action();
                actionFailed = false;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is InvalidOperationException ||
                exception is ArgumentException ||
                exception is System.Text.DecoderFallbackException ||
                exception is OverflowException)
            {
                actionFailed = true;
                actionMessage = exception.Message;
            }

            RefreshState();
            Repaint();
        }

        private void RefreshState()
        {
            if (controlStore == null)
            {
                return;
            }

            UnityResDBProjectRuntime.TryResolve(
                controlStore.Paths.ProjectRoot,
                out projectRuntime,
                out runtimeError);
            try
            {
                mcpRegistration = mcpStore == null ? null : mcpStore.Inspect();
                mcpError = null;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is ArgumentException ||
                exception is System.Text.DecoderFallbackException ||
                exception is OverflowException)
            {
                mcpRegistration = null;
                mcpError = exception.Message;
            }

            controlStore.TryReadConfiguration(out configuration, out configurationError);
            if (configuration != null && !configuration.MatchesProject(
                    controlStore.Paths.ProjectRoot,
                    Application.unityVersion))
            {
                configurationError = "Project configuration does not match this project, package, or Unity version.";
                configuration = null;
            }

            if (configuration == null)
            {
                serviceStatus = null;
                indexRequest = null;
                runControlRequest = null;
                cancelRequest = null;
                statusError = null;
                requestError = null;
                nextRefreshAt = EditorApplication.timeSinceStartup + RefreshIntervalSeconds;
                return;
            }

            controlStore.TryReadStatus(out serviceStatus, out statusError);
            controlStore.TryReadCommand(
                UnityResDBExternalCommandSlot.Index,
                out indexRequest,
                out var indexError);
            controlStore.TryReadCommand(
                UnityResDBExternalCommandSlot.RunControl,
                out runControlRequest,
                out var runError);
            controlStore.TryReadCommand(
                UnityResDBExternalCommandSlot.Cancel,
                out cancelRequest,
                out var cancelError);
            requestError = JoinErrors(indexError, runError, cancelError);

            if (serviceStatus != null && !serviceStatus.Matches(configuration))
            {
                statusError = "Project Service status does not match the active project configuration.";
                serviceStatus = null;
            }

            ValidatePending(indexRequest, "index request");
            ValidatePending(runControlRequest, "run-control request");
            ValidatePending(cancelRequest, "cancel request");

            nextRefreshAt = EditorApplication.timeSinceStartup + RefreshIntervalSeconds;
        }

        private void ValidatePending(UnityResDBExternalCommand command, string description)
        {
            if (command != null && !command.Matches(configuration))
            {
                requestError = JoinErrors(
                    requestError,
                    "Pending " + description + " does not match the active project configuration.");
            }
        }

        private void DrawControlErrors()
        {
            if (!string.IsNullOrEmpty(configurationError))
            {
                EditorGUILayout.HelpBox(configurationError, MessageType.Error);
            }

            if (!string.IsNullOrEmpty(statusError))
            {
                EditorGUILayout.HelpBox(statusError, MessageType.Error);
            }

            if (!string.IsNullOrEmpty(requestError))
            {
                EditorGUILayout.HelpBox(requestError, MessageType.Error);
            }
        }

        private void DrawActionMessage()
        {
            if (string.IsNullOrEmpty(actionMessage))
            {
                return;
            }

            EditorGUILayout.Space(12f);
            EditorGUILayout.HelpBox(
                actionMessage,
                actionFailed ? MessageType.Error : MessageType.Info);
        }

        private string GetConfigurationState()
        {
            if (!string.IsNullOrEmpty(configurationError))
            {
                return "Invalid";
            }

            return configuration == null ? "Not initialized" : "Initialized";
        }

        private static void DrawSectionTitle(string value)
        {
            EditorGUILayout.LabelField(value, EditorStyles.boldLabel);
            EditorGUILayout.Space(5f);
        }

        private static void DrawValue(string label, string value)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(label, GUILayout.Width(145f));
                EditorGUILayout.SelectableLabel(
                    value ?? string.Empty,
                    EditorStyles.label,
                    GUILayout.Height(EditorGUIUtility.singleLineHeight));
            }
        }

        private static string FormatMilliseconds(long value)
        {
            return TimeSpan.FromMilliseconds(value).ToString("c", CultureInfo.InvariantCulture);
        }

        private static string FormatMcpState(UnityResDBCodexMcpRegistrationState value)
        {
            switch (value)
            {
                case UnityResDBCodexMcpRegistrationState.Missing: return "Not configured";
                case UnityResDBCodexMcpRegistrationState.Configured: return "Configured";
                case UnityResDBCodexMcpRegistrationState.RepairRequired: return "Repair required";
                case UnityResDBCodexMcpRegistrationState.Conflict: return "Conflict";
                default: throw new ArgumentOutOfRangeException(nameof(value));
            }
        }

        private string MakeProjectRelative(string path)
        {
            var projectRoot = controlStore.Paths.ProjectRoot.TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            var fullPath = Path.GetFullPath(path);
            if (fullPath.StartsWith(
                    projectRoot + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase))
            {
                return fullPath.Substring(projectRoot.Length + 1).Replace('\\', '/');
            }

            return "Unavailable";
        }

        private static string JoinErrors(params string[] errors)
        {
            string result = null;
            foreach (var error in errors)
            {
                if (string.IsNullOrEmpty(error))
                {
                    continue;
                }

                result = result == null ? error : result + Environment.NewLine + error;
            }

            return result;
        }
    }
}
