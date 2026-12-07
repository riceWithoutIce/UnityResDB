using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace RiceWithoutIce.ResDb
{
    internal sealed partial class ResDbWindow : EditorWindow
    {
        private const int PageSize = 50;
        private const int MaxHistoryCount = 128;
        private const int WindowStateVersion = 1;
        private const int MaxWindowStateBytes = 256 * 1024;
        private const int MaxDiagnosticSessionCandidates = 128;
        private const string DiagnosticLogName = "diagnostics.log";
        private const string SearchControl = "ResDbSearch";
        private const string RelationFilterControl = "ResDbRelationFilter";
        [SerializeField] private int selectedTab;
        private int mcpPort;
        private string mcpMessage;
        private Vector2 mcpScroll;
        private bool revealMcpToken;
        private static readonly string[] AllTypes = { "All types" };

        private enum RelationTab
        {
            DirectDependencies,
            ReferencedBy
        }

        private sealed class InspectorState
        {
            public ResDbAsset Asset;
            public RelationTab Tab;
            public string Filter = string.Empty;
            public string Type = string.Empty;
            public string FocusedGuid;
            public int Page;
            public Vector2 Scroll;
            public bool ShowDetails = true;
            public bool ShowDiagnostics;
            public Vector2 DiagnosticsScroll;

            public InspectorState(ResDbAsset asset)
            {
                Asset = asset;
            }
        }

        [Serializable]
        private sealed class SavedInspectorState
        {
            public string Guid;
            public RelationTab Tab;
            public string Filter;
            public string Type;
            public string FocusedGuid;
            public int Page;
            public Vector2 Scroll;
            public bool ShowDetails;
        }

        [Serializable]
        private sealed class SavedWindowState
        {
            public int Version;
            public string SearchText;
            public string SearchType;
            public string AppliedSearchText;
            public string AppliedSearchType;
            public string SearchSelectedGuid;
            public bool HasSearched;
            public bool NarrowInspector;
            public int SearchPage;
            public Vector2 SearchScroll;
            public SavedInspectorState Current;
            public SavedInspectorState[] History;
            public string DiagnosticsSession;
            public ResDbSearchSort SearchSort;
            public bool SearchDescending;
            public float ResultsWidthRatio;
        }

        private string searchText = string.Empty;
        private string searchType = string.Empty;
        private string appliedSearchText = string.Empty;
        private string appliedSearchType = string.Empty;
        private string searchSelectedGuid;
        private string[] typeOptions = AllTypes;
        private string[] typeFilterKeys = { string.Empty };
        private IReadOnlyList<string> indexedTypes = Array.Empty<string>();
        private IReadOnlyList<ResDbAsset> searchResults = Array.Empty<ResDbAsset>();
        private IReadOnlyList<ResDbAsset> relatedResults = Array.Empty<ResDbAsset>();
        private readonly List<InspectorState> history = new List<InspectorState>();
        private readonly ResDbDiagnosticsView diagnostics = new ResDbDiagnosticsView();
        private InspectorState inspector;
        private int searchTotal;
        private int relatedTotal;
        private int searchPage;
        private int directCount;
        private int incomingCount;
        private int shownRevision = -1;
        private bool hasSearched;
        private bool narrowInspector;
        private bool showIndexDetails;
        private bool showBuildDetails;
        private bool refreshQueued;
        private Vector2 searchScroll;
        private Vector2 indexDetailsScroll;
        private Vector2 breadcrumbScroll;
        private bool revealCurrentBreadcrumb;
        private ResDbIndexInfo indexInfo;
        private string queryError;
        private string actionMessage;
        private Action pendingAction;
        private SavedWindowState savedWindowState;
        private string diagnosticsSession;
        private string observedDiagnosticLog;
        private GUIStyle rowNameStyle;
        private GUIStyle rowDirectoryStyle;
        private string keyboardTargetGuid;
        private bool keyboardTargetIsRelation;
        private ResDbSearchSort searchSort;
        private bool searchDescending;
        private float resultsWidthRatio = 0.48f;
        private double? searchQueryMilliseconds;
        private double? relationQueryMilliseconds;

        private static string WindowStatePath => ResDbService.Paths.WindowStateFile;

        private static string BuildSessionsPath => ResDbService.Paths.SessionsDirectory;

        [MenuItem("Tools/ResDB")]
        private static void Open()
        {
            GetWindow<ResDbWindow>("ResDB");
        }

        internal static void OpenMcp()
        {
            var window = GetWindow<ResDbWindow>("ResDB");
            window.SelectTab(1);
        }

        private void SelectTab(int tab)
        {
            selectedTab = tab == 1 ? 1 : 0;
            revealMcpToken = false;
            Repaint();
        }

        private void OnInspectorUpdate()
        {
            if (selectedTab == 1) Repaint();
        }

        private void OnEnable()
        {
            minSize = new Vector2(760f, 360f);
            try { mcpPort = ResDbMcpProjectConnection.Port; }
            catch (Exception ex) { mcpPort = 18766; mcpMessage = ex.Message; }
            ResDbService.Changed += OnServiceChanged;
            diagnostics.Start(Repaint);
            ReadWindowState();
            RefreshDiagnostics(true);
            RefreshCommittedState();
        }

        private void OnDisable()
        {
            ResDbService.Changed -= OnServiceChanged;
            diagnostics.Dispose();
            EditorApplication.delayCall -= RefreshAfterServiceChange;
            refreshQueued = false;
            SaveWindowState();
        }

        private void OnServiceChanged()
        {
            if (refreshQueued)
            {
                return;
            }

            refreshQueued = true;
            EditorApplication.delayCall += RefreshAfterServiceChange;
        }

        private void RefreshAfterServiceChange()
        {
            refreshQueued = false;
            if (this == null)
            {
                return;
            }

            if (shownRevision != ResDbService.IndexRevision)
            {
                RefreshCommittedState();
            }

            RefreshDiagnostics(false);
            Repaint();
        }

        private void RefreshCommittedState()
        {
            shownRevision = ResDbService.IndexRevision;
            indexInfo = ResDbService.ReadInfo();
            queryError = null;
            if (indexInfo == null)
            {
                searchResults = Array.Empty<ResDbAsset>();
                searchTotal = 0;
                searchQueryMilliseconds = null;
                if (savedWindowState == null)
                {
                    searchSelectedGuid = null;
                }
                ClearInspector();
                typeOptions = AllTypes;
                typeFilterKeys = new[] { string.Empty };
                indexedTypes = Array.Empty<string>();
                return;
            }

            try
            {
                indexedTypes = ResDbService.GetAssetTypes();
                ResDbTypeFilter.BuildOptions(indexedTypes, out typeOptions, out typeFilterKeys);
            }
            catch (Exception exception)
            {
                queryError = exception.Message;
            }

            if (hasSearched)
            {
                LoadSearchPage();
            }

            if (savedWindowState != null)
            {
                RestoreWindowInspector();
                return;
            }

            if (inspector != null)
            {
                RestoreInspector();
            }
        }

        private void ReadWindowState()
        {
            try
            {
                var file = new FileInfo(WindowStatePath);
                if (!file.Exists || file.Length > MaxWindowStateBytes)
                {
                    return;
                }

                SavedWindowState saved = JsonUtility.FromJson<SavedWindowState>(File.ReadAllText(file.FullName));
                if (saved == null || saved.Version != WindowStateVersion)
                {
                    return;
                }

                savedWindowState = saved;
                diagnosticsSession = saved.DiagnosticsSession;
                searchText = saved.SearchText ?? string.Empty;
                searchType = saved.SearchType ?? string.Empty;
                appliedSearchText = saved.AppliedSearchText ?? string.Empty;
                appliedSearchType = saved.AppliedSearchType ?? string.Empty;
                searchSelectedGuid = saved.SearchSelectedGuid;
                hasSearched = saved.HasSearched;
                searchSort = Enum.IsDefined(typeof(ResDbSearchSort), saved.SearchSort) ? saved.SearchSort : ResDbSearchSort.Name;
                searchDescending = saved.SearchDescending;
                resultsWidthRatio = saved.ResultsWidthRatio >= 0.3f && saved.ResultsWidthRatio <= 0.7f
                    ? saved.ResultsWidthRatio : 0.48f;
                searchPage = ClampSavedPage(saved.SearchPage);
                searchScroll = CleanSavedScroll(saved.SearchScroll);
            }
            catch (Exception exception) when (
                exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            {
                Debug.LogWarning("ResDB could not read its local window state. " + exception.Message);
            }
        }

        private void RestoreWindowInspector()
        {
            SavedWindowState saved = savedWindowState;
            history.Clear();
            try
            {
                if (saved.History != null)
                {
                    int start = Mathf.Max(0, saved.History.Length - MaxHistoryCount);
                    for (int i = start; i < saved.History.Length; i++)
                    {
                        InspectorState ancestor = RestoreSavedInspector(saved.History[i]);
                        if (ancestor != null)
                        {
                            history.Add(ancestor);
                        }
                    }
                }

                inspector = RestoreSavedInspector(saved.Current);
                if (inspector == null && history.Count > 0)
                {
                    TakeHistoryState(history.Count - 1);
                }

                narrowInspector = saved.NarrowInspector && inspector != null;
                revealCurrentBreadcrumb = history.Count > 0;
                savedWindowState = null;
                if (inspector != null)
                {
                    LoadInspector();
                }
            }
            catch (Exception exception)
            {
                ClearInspector();
                queryError = exception.Message;
            }
        }

        private static InspectorState RestoreSavedInspector(SavedInspectorState saved)
        {
            if (string.IsNullOrEmpty(saved?.Guid))
            {
                return null;
            }

            ResDbAsset asset = ResDbService.FindByGuid(saved.Guid);
            if (asset == null)
            {
                return null;
            }

            return new InspectorState(asset)
            {
                Tab = saved.Tab == RelationTab.ReferencedBy ? RelationTab.ReferencedBy : RelationTab.DirectDependencies,
                Filter = saved.Filter ?? string.Empty,
                Type = saved.Type ?? string.Empty,
                FocusedGuid = saved.FocusedGuid,
                Page = ClampSavedPage(saved.Page),
                Scroll = CleanSavedScroll(saved.Scroll),
                ShowDetails = saved.ShowDetails
            };
        }

        private SavedWindowState CaptureWindowState()
        {
            var ancestors = new SavedInspectorState[history.Count];
            for (int i = 0; i < history.Count; i++)
            {
                ancestors[i] = CaptureInspector(history[i]);
            }

            return new SavedWindowState
            {
                Version = WindowStateVersion,
                SearchText = searchText,
                SearchType = searchType,
                AppliedSearchText = appliedSearchText,
                AppliedSearchType = appliedSearchType,
                SearchSelectedGuid = searchSelectedGuid,
                HasSearched = hasSearched,
                NarrowInspector = savedWindowState?.NarrowInspector ?? narrowInspector,
                SearchPage = searchPage,
                SearchScroll = searchScroll,
                Current = savedWindowState?.Current ?? CaptureInspector(inspector),
                History = savedWindowState?.History ?? ancestors,
                DiagnosticsSession = diagnosticsSession,
                SearchSort = searchSort,
                SearchDescending = searchDescending,
                ResultsWidthRatio = resultsWidthRatio
            };
        }

        private void RefreshDiagnostics(bool recoverCompletedSession)
        {
            string log = ResDbService.DiagnosticLogPath;
            if (!recoverCompletedSession && string.Equals(observedDiagnosticLog, log, StringComparison.Ordinal))
            {
                return;
            }

            observedDiagnosticLog = log;
            if (!string.IsNullOrEmpty(log))
            {
                string directory = Path.GetDirectoryName(log);
                string session = Path.GetFileName(directory);
                string completedLog = GetCompletedSessionLog(session);
                if (completedLog != null && string.Equals(Path.GetFullPath(log), Path.GetFullPath(completedLog),
                    StringComparison.OrdinalIgnoreCase))
                {
                    diagnosticsSession = session;
                }
            }

            string lastCompletedLog = GetCompletedSessionLog(diagnosticsSession);
            if (recoverCompletedSession)
            {
                string recovered = FindLatestCompletedSessionLog();
                if (recovered != null)
                {
                    lastCompletedLog = recovered;
                    diagnosticsSession = Path.GetFileName(Path.GetDirectoryName(recovered));
                }
            }

            diagnostics.Refresh(string.IsNullOrEmpty(log) ? lastCompletedLog : log);
        }

        private static string FindLatestCompletedSessionLog()
        {
            try
            {
                if (!Directory.Exists(BuildSessionsPath) ||
                    (File.GetAttributes(BuildSessionsPath) & FileAttributes.ReparsePoint) != 0)
                {
                    return null;
                }

                string[] directories = Directory.GetDirectories(BuildSessionsPath);
                Array.Sort(directories, StringComparer.Ordinal);
                int candidates = 0;
                for (int index = directories.Length - 1; index >= 0 && candidates < MaxDiagnosticSessionCandidates; index--)
                {
                    string session = Path.GetFileName(directories[index]);
                    if (!IsBuildSessionId(session))
                    {
                        continue;
                    }

                    candidates++;
                    string log = GetCompletedSessionLog(session);
                    if (log != null)
                    {
                        return log;
                    }
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return null;
            }

            return null;
        }

        private static string GetCompletedSessionLog(string session)
        {
            if (!IsBuildSessionId(session))
            {
                return null;
            }

            try
            {
                string root = BuildSessionsPath;
                string directory = Path.Combine(root, session);
                if (!Directory.Exists(directory) ||
                    (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0 ||
                    (File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
                {
                    return null;
                }

                var resultFile = new FileInfo(Path.Combine(directory, "editor-result.json"));
                var log = new FileInfo(Path.Combine(directory, DiagnosticLogName));
                if (!resultFile.Exists || resultFile.Length > MaxWindowStateBytes || !log.Exists ||
                    (resultFile.Attributes & FileAttributes.ReparsePoint) != 0 ||
                    (log.Attributes & FileAttributes.ReparsePoint) != 0)
                {
                    return null;
                }

                ResDbScannerSession.ScannerResult result =
                    JsonUtility.FromJson<ResDbScannerSession.ScannerResult>(File.ReadAllText(resultFile.FullName));
                return result?.Status == "Completed" || result?.Status == "Incremental update completed" ? log.FullName : null;
            }
            catch (Exception exception) when (
                exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            {
                return null;
            }
        }

        private static bool IsBuildSessionId(string session)
        {
            return session != null && session.Length == 48 && session[15] == '-' &&
                DateTime.TryParseExact(session.Substring(0, 15), "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out _) && Guid.TryParseExact(session.Substring(16), "N", out _);
        }

        private static SavedInspectorState CaptureInspector(InspectorState state)
        {
            if (state == null)
            {
                return null;
            }

            return new SavedInspectorState
            {
                Guid = state.Asset.Guid,
                Tab = state.Tab,
                Filter = state.Filter,
                Type = state.Type,
                FocusedGuid = state.FocusedGuid,
                Page = state.Page,
                Scroll = state.Scroll,
                ShowDetails = state.ShowDetails
            };
        }

        private void SaveWindowState()
        {
            string path = WindowStatePath;
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                string json = JsonUtility.ToJson(CaptureWindowState());
                if (System.Text.Encoding.UTF8.GetByteCount(json) > MaxWindowStateBytes)
                {
                    Debug.LogWarning("ResDB window state exceeds the local save limit.");
                    return;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temp, json);
                if (File.Exists(path))
                {
                    File.Replace(temp, path, null);
                }
                else
                {
                    File.Move(temp, path);
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning("ResDB could not save its local window state. " + exception.Message);
            }
            finally
            {
                try
                {
                    if (File.Exists(temp))
                    {
                        File.Delete(temp);
                    }
                }
                catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
                {
                    Debug.LogWarning("ResDB could not clear a temporary window state file. " + exception.Message);
                }
            }
        }

        private static int ClampSavedPage(int page)
        {
            return Mathf.Clamp(page, 0, int.MaxValue / PageSize);
        }

        private static Vector2 CleanSavedScroll(Vector2 scroll)
        {
            float y = float.IsNaN(scroll.y) || float.IsInfinity(scroll.y) ? 0f : Mathf.Max(0f, scroll.y);
            return new Vector2(0f, y);
        }

        private void ExecuteSearch()
        {
            if (indexInfo == null)
            {
                return;
            }

            appliedSearchText = searchText.Trim();
            appliedSearchType = searchType;
            hasSearched = true;
            searchPage = 0;
            searchScroll = Vector2.zero;
            narrowInspector = false;
            actionMessage = null;
            LoadSearchPage();
            ClearInspector();
            searchSelectedGuid = null;
            if (searchResults.Count > 0)
            {
                searchSelectedGuid = searchResults[0].Guid;
                inspector = new InspectorState(searchResults[0]);
                LoadInspector();
            }
        }

        private void LoadSearchPage()
        {
            var timer = Stopwatch.StartNew();
            searchQueryMilliseconds = null;
            try
            {
                searchResults = ResDbService.SearchWithCounts(
                    appliedSearchText, ResDbTypeFilter.Resolve(appliedSearchType, indexedTypes), searchSort, searchDescending,
                    searchPage * PageSize, PageSize, out searchTotal);
                int lastPage = GetPageCount(searchTotal) - 1;
                if (searchPage > lastPage)
                {
                    searchPage = lastPage;
                    searchScroll = Vector2.zero;
                    searchResults = ResDbService.SearchWithCounts(
                        appliedSearchText, ResDbTypeFilter.Resolve(appliedSearchType, indexedTypes), searchSort, searchDescending,
                        searchPage * PageSize, PageSize, out searchTotal);
                }

                queryError = null;
                searchQueryMilliseconds = timer.Elapsed.TotalMilliseconds;
            }
            catch (Exception exception)
            {
                searchResults = Array.Empty<ResDbAsset>();
                searchTotal = 0;
                queryError = exception.Message;
            }
        }

        private void OpenSearchResult(ResDbAsset asset)
        {
            if (history.Count > 0 || !string.Equals(inspector?.Asset.Guid, asset.Guid, StringComparison.OrdinalIgnoreCase))
            {
                history.Clear();
                breadcrumbScroll = Vector2.zero;
                inspector = new InspectorState(asset);
                actionMessage = null;
                LoadInspector();
            }

            searchSelectedGuid = asset.Guid;
            narrowInspector = true;
        }

        private void OpenRelation(ResDbAsset asset)
        {
            if (string.Equals(inspector.Asset.Guid, asset.Guid, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            inspector.FocusedGuid = asset.Guid;
            history.Add(inspector);
            if (history.Count > MaxHistoryCount)
            {
                history.RemoveAt(0);
            }

            inspector = new InspectorState(asset);
            revealCurrentBreadcrumb = true;
            actionMessage = null;
            LoadInspector();
        }

        private void RestoreInspector()
        {
            try
            {
                while (inspector != null)
                {
                    ResDbAsset current = ResDbService.FindByGuid(inspector.Asset.Guid);
                    if (current != null)
                    {
                        inspector.Asset = current;
                        LoadInspector();
                        return;
                    }

                    if (history.Count == 0)
                    {
                        ClearInspector();
                        return;
                    }

                    TakeHistoryState(history.Count - 1);
                }
            }
            catch (Exception exception)
            {
                queryError = exception.Message;
            }
        }

        private void GoBack(bool narrow)
        {
            actionMessage = null;
            if (history.Count > 0)
            {
                NavigateToBreadcrumb(history.Count - 1);
            }
            else if (narrow)
            {
                narrowInspector = false;
            }
        }

        private void ClearInspector()
        {
            inspector = null;
            history.Clear();
            breadcrumbScroll = Vector2.zero;
            revealCurrentBreadcrumb = false;
            relatedResults = Array.Empty<ResDbAsset>();
            relatedTotal = 0;
            directCount = 0;
            incomingCount = 0;
            relationQueryMilliseconds = null;
            narrowInspector = false;
            actionMessage = null;
            keyboardTargetGuid = null;
        }

        private void TakeHistoryState(int index)
        {
            inspector = history[index];
            history.RemoveRange(index, history.Count - index);
            revealCurrentBreadcrumb = true;
            keyboardTargetGuid = null;
        }

        private void LoadInspector()
        {
            var timer = Stopwatch.StartNew();
            relationQueryMilliseconds = null;
            try
            {
                ResDbService.GetRelatedCounts(inspector.Asset.Guid, out directCount, out incomingCount);
                LoadRelationPage();
                if (relationQueryMilliseconds.HasValue)
                    relationQueryMilliseconds = timer.Elapsed.TotalMilliseconds;
            }
            catch (Exception exception)
            {
                relatedResults = Array.Empty<ResDbAsset>();
                relatedTotal = 0;
                directCount = 0;
                incomingCount = 0;
                queryError = exception.Message;
            }
        }

        private void LoadRelationPage()
        {
            var timer = Stopwatch.StartNew();
            relationQueryMilliseconds = null;
            try
            {
                relatedResults = QueryRelations(out relatedTotal);
                int lastPage = GetPageCount(relatedTotal) - 1;
                if (inspector.Page > lastPage)
                {
                    inspector.Page = lastPage;
                    inspector.Scroll = Vector2.zero;
                    relatedResults = QueryRelations(out relatedTotal);
                }

                queryError = null;
                relationQueryMilliseconds = timer.Elapsed.TotalMilliseconds;
            }
            catch (Exception exception)
            {
                relatedResults = Array.Empty<ResDbAsset>();
                relatedTotal = 0;
                queryError = exception.Message;
            }
        }

        private IReadOnlyList<ResDbAsset> QueryRelations(out int total)
        {
            return ResDbService.GetRelatedTypes(
                inspector.Asset.Guid,
                inspector.Tab == RelationTab.ReferencedBy,
                inspector.Filter,
                ResDbTypeFilter.Resolve(inspector.Type, indexedTypes),
                inspector.Page * PageSize,
                PageSize,
                out total);
        }

        private void ResetRelationPage()
        {
            inspector.Page = 0;
            inspector.Scroll = Vector2.zero;
            inspector.FocusedGuid = null;
            LoadRelationPage();
        }

        private void OnGUI()
        {
            diagnostics.UpdatePreview();
            EnsureRowStyles();
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                Rect informationRect = GUILayoutUtility.GetRect(
                    new GUIContent(ResDbVersion.DisplayLabel), EditorStyles.toolbarDropDown, GUILayout.ExpandWidth(false));
                if (GUI.Button(informationRect, new GUIContent(ResDbVersion.DisplayLabel, "ResDB package information"),
                    EditorStyles.toolbarDropDown))
                {
                    PopupWindow.Show(informationRect, new PackageInformationPopup());
                    GUIUtility.ExitGUI();
                }
                GUILayout.FlexibleSpace();
                int tab = GUILayout.Toolbar(selectedTab, new[] { "Resources", "MCP" }, EditorStyles.toolbarButton, GUILayout.Width(180f));
                if (tab != selectedTab) { SelectTab(tab); GUI.FocusControl(null); }
            }
            if (selectedTab == 1)
            {
                DrawMcp();
                return;
            }
            DrawSearchBar();
            DrawIndexSummary();
            if (ResDbService.IsBusy)
            {
                DrawBuildProgress();
            }

            string error = string.IsNullOrEmpty(ResDbService.Error) ? queryError : ResDbService.Error;
            if (!string.IsNullOrEmpty(error))
            {
                EditorGUILayout.HelpBox(error, MessageType.Error);
            }

            DrawWorkspace();
            DrawIndexDetails();

            Event current = Event.current;
            if (current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape &&
                !EditorGUIUtility.editingTextField && history.Count > 0)
            {
                QueueAction(() => GoBack(false));
                current.Use();
            }

            // Apply navigation after all controls for the current layout have been drawn.
            Action action = pendingAction;
            pendingAction = null;
            if (action != null)
            {
                action();
                Repaint();
            }
        }

        private void DrawMcp()
        {
            mcpScroll = EditorGUILayout.BeginScrollView(mcpScroll);
            try
            {
                GUILayout.Space(10f);
                bool listening = ResDbMcpEditorService.Endpoint != null;
                bool stopping = ResDbMcpEditorService.IsStopping;
                bool initialized = false;
                bool connectionReadable = true;
                try { initialized = ResDbMcpProjectConnection.IsInitialized; }
                catch (Exception ex) { connectionReadable = false; mcpMessage = ex.Message; }
                EditorGUILayout.LabelField("MCP service", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Status", listening ? "Listening on this computer" : stopping ? "Stopping" : "Stopped");
                using (new EditorGUI.DisabledScope(listening || stopping || initialized || !connectionReadable))
                    mcpPort = EditorGUILayout.IntField("Port", mcpPort);
                using (new EditorGUI.DisabledScope(stopping))
                {
                    if (GUILayout.Button(listening ? "Stop" : "Start", GUILayout.Width(160f)))
                    {
                        revealMcpToken = false;
                        if (listening) _ = ResDbMcpEditorService.Stop();
                        else ResDbMcpEditorService.Start(mcpPort);
                    }
                }
                if (listening)
                {
                    EditorGUILayout.TextField("Endpoint", ResDbMcpEditorService.Endpoint);
                    EditorGUILayout.TextField("Service instance", ResDbMcpEditorService.InstanceId);
                    EditorGUILayout.LabelField("Protocol sessions", ResDbMcpEditorService.SessionCount.ToString());
                }
                GUILayout.Space(12f);
                EditorGUILayout.LabelField("Codex project connection", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Initialization", initialized ? "Initialized for this project" : "Not initialized");
                EditorGUILayout.TextField("Project configuration", ResDbMcpProjectConnection.ConfigPath);
                using (new EditorGUI.DisabledScope(stopping || initialized || !connectionReadable))
                    if (GUILayout.Button("Initialize Codex for this project", GUILayout.Width(250f)))
                    {
                        ResDbMcpProjectConnection.InitializeCodex(mcpPort);
                        mcpMessage = "Project connection initialized. Open Codex in this Unity project and trust the project configuration. Start the service explicitly before connecting.";
                    }
                EditorGUILayout.HelpBox("Initialize once for this project. Starting the service is a separate action; reopening Unity leaves it stopped. Assembly reload restores a service started in this Editor. Closing this window does not stop it.", MessageType.Info);
                GUILayout.Space(8f);
                if (listening)
                {
                    revealMcpToken = EditorGUILayout.Toggle("Show access token", revealMcpToken);
                    if (revealMcpToken) EditorGUILayout.TextField("Bearer token", ResDbMcpEditorService.AccessToken);
                }
                using (new EditorGUI.DisabledScope(listening || stopping))
                    if (GUILayout.Button("Reset connection...", GUILayout.Width(180f)) &&
                        EditorUtility.DisplayDialog("Reset ResDB MCP connection?", "Remove the managed project registration and revoke its credential. The index is kept. Initialize the connection again before using Codex.", "Reset connection", "Cancel"))
                    {
                        ResDbMcpProjectConnection.Reset();
                        mcpPort = ResDbMcpProjectConnection.Port;
                        mcpMessage = "Connection reset. Initialize again to reconnect.";
                    }
                if (initialized) EditorGUILayout.HelpBox("Stop and reset the connection before changing its port. Clients must reconnect after a service restart; the saved configuration and credential remain valid.", MessageType.None);
            }
            catch (Exception ex) { mcpMessage = ex.Message; }
            finally { EditorGUILayout.EndScrollView(); }
            if (!string.IsNullOrEmpty(ResDbMcpEditorService.Error)) EditorGUILayout.HelpBox(ResDbMcpEditorService.Error, MessageType.Warning);
            if (!string.IsNullOrEmpty(mcpMessage)) EditorGUILayout.HelpBox(mcpMessage, MessageType.Info);
        }

        private void QueueAction(Action action)
        {
            pendingAction = action;
        }

        private sealed class PackageInformationPopup : PopupWindowContent
        {
            public override Vector2 GetWindowSize() => new Vector2(330f, 128f);

            public override void OnGUI(Rect rect)
            {
                ResDbVersion.PackageDetails details = ResDbVersion.Details;
                GUILayout.Space(8f);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(12f);
                    using (new EditorGUILayout.VerticalScope())
                    {
                        GUILayout.Label("ResDB", EditorStyles.boldLabel);
                        GUILayout.Space(8f);
                        DrawInformation("Version", details.Version);
                        DrawInformation("Author", details.Author);
                        DrawInformation("Package", details.PackageName);
                    }
                    GUILayout.Space(12f);
                }
            }

            private static void DrawInformation(string label, string value)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(label, EditorStyles.miniLabel, GUILayout.Width(54f));
                    EditorGUILayout.SelectableLabel(value, EditorStyles.label, GUILayout.Height(18f));
                }
            }
        }

        private void DrawSearchBar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            using (new EditorGUI.DisabledScope(indexInfo == null))
            {
                Event current = Event.current;
                bool submit = current.type == EventType.KeyDown && IsEnter(current.keyCode) &&
                    GUI.GetNameOfFocusedControl() == SearchControl;
                GUI.SetNextControlName(SearchControl);
                searchText = EditorGUILayout.TextField(searchText, EditorStyles.toolbarSearchField, GUILayout.ExpandWidth(true));
                searchType = DrawTypePopup(searchType);
                if (GUILayout.Button("Search", EditorStyles.toolbarButton, GUILayout.Width(59f)) || submit)
                {
                    if (submit && current.type != EventType.Used)
                    {
                        current.Use();
                    }

                    QueueAction(ExecuteSearch);
                }
            }
        }

        private string DrawTypePopup(string currentType)
        {
            currentType = ResDbTypeFilter.Normalize(currentType);
            int current = Array.IndexOf(typeFilterKeys, currentType);
            if (current < 0)
            {
                // Keep a restored Other extension visible even if the latest index no longer contains it.
                var options = new string[typeOptions.Length + 1];
                Array.Copy(typeOptions, options, typeOptions.Length);
                options[options.Length - 1] = "Other/" + currentType.Substring("other:".Length) + " (not indexed)";
                int chosen = EditorGUILayout.Popup(options.Length - 1, options, GUILayout.Width(165f));
                return chosen == options.Length - 1 ? currentType : typeFilterKeys[chosen];
            }

            int chosenIndex = EditorGUILayout.Popup(current, typeOptions, GUILayout.Width(165f));
            return typeFilterKeys[chosenIndex];
        }

        private void DrawIndexSummary()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                string scope = ResDbService.Scope ?? "Assets";
                string summary = indexInfo == null ? scope + " · No committed index" : $"{scope} · {indexInfo.AssetCount:N0} assets";
                if (indexInfo != null)
                {
                    string timestamp = FormatIndexTime(indexInfo.UpdatedUtc);
                    if (!string.IsNullOrEmpty(timestamp))
                    {
                        summary += " · Updated " + timestamp;
                    }
                }

                string status = ResDbService.Progress;
                if (!ResDbService.IsBusy && indexInfo != null && ResDbService.NeedsRebuild && !ResDbService.IsIncrementalPending)
                {
                    summary = $"{scope} · Rebuild needed · {indexInfo.AssetCount:N0} assets";
                }
                else if (!ResDbService.IsBusy && !string.IsNullOrEmpty(status))
                {
                    string elapsed = ResDbService.Elapsed > TimeSpan.Zero ? " " + FormatElapsed(ResDbService.Elapsed) : string.Empty;
                    summary += " · " + status + elapsed;
                }

                EditorGUILayout.LabelField(new GUIContent(summary, summary), rowDirectoryStyle, GUILayout.ExpandWidth(true));
                if (ResDbService.IsBusy)
                {
                    using (new EditorGUI.DisabledScope(ResDbService.IsCancelling))
                    {
                        if (GUILayout.Button(ResDbService.IsCancelling ? "Cancelling…" : "Cancel",
                                EditorStyles.toolbarButton, GUILayout.Width(84f)))
                        {
                            QueueAction(ResDbService.CancelBuild);
                        }
                    }
                }
                else
                {
                    using (new EditorGUI.DisabledScope(!ResDbService.IsConfigured))
                    {
                        if (GUILayout.Button(indexInfo == null ? "Build Index" : "Rebuild Index",
                                EditorStyles.toolbarButton, GUILayout.Width(97f)))
                        {
                            QueueAction(ResDbService.StartBuild);
                        }
                    }
                }
            }
            if (!ResDbService.ScannerAvailable)
                EditorGUILayout.HelpBox("The scanner runtime is unavailable. Existing compatible index data remains readable, but cannot be updated. Restore the matching package runtime and retry Build/Rebuild.", MessageType.Warning);
        }

        private void DrawBuildProgress()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    string phase = ResDbService.Progress ?? "Starting scanner";
                    EditorGUILayout.LabelField(new GUIContent(phase, phase), rowNameStyle, GUILayout.ExpandWidth(true));
                    GUILayout.Label(FormatElapsed(ResDbService.Elapsed), EditorStyles.miniLabel, GUILayout.Width(63f));
                    if (GUILayout.Button(showBuildDetails ? "Hide details" : "Details", EditorStyles.miniButton, GUILayout.Width(75f)))
                    {
                        QueueAction(() => showBuildDetails = !showBuildDetails);
                    }
                }

                int total = ResDbService.Total;
                int processed = ResDbService.Processed;
                if (total > 0)
                {
                    float fraction = Mathf.Clamp01((float)processed / total);
                    EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), fraction,
                        $"{processed:N0} / {total:N0} · Phase {fraction:P0}");
                }
                else
                {
                    GUILayout.Label($"{processed:N0} processed", EditorStyles.miniLabel);
                }

                GUILayout.Label(indexInfo != null
                    ? "Queries use the last committed index."
                    : "Search is available after the first index is published.", EditorStyles.wordWrappedMiniLabel);

                if (showBuildDetails)
                {
                    GUILayout.Label($"Queue {ResDbService.QueueLength:N0} · Diagnostics {ResDbService.DiagnosticCount:N0}", EditorStyles.miniLabel);
                    string currentFile = ResDbService.CurrentFile;
                    if (!string.IsNullOrEmpty(currentFile))
                    {
                        EditorGUILayout.LabelField(new GUIContent(currentFile, currentFile), rowDirectoryStyle);
                    }
                }
            }
        }

        private void DrawWorkspace()
        {
            using (new EditorGUILayout.HorizontalScope(GUILayout.ExpandHeight(true)))
            {
                float available = Mathf.Max(0f, position.width - 12f);
                float leftWidth = Mathf.Clamp(available * resultsWidthRatio, Mathf.Min(320f, available * 0.48f), Mathf.Max(0f, available - 330f));
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(leftWidth), GUILayout.ExpandHeight(true)))
                {
                    DrawResults();
                }

                DrawResultsSplitter(available, leftWidth);
                using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true)))
                {
                    DrawInspector(false);
                }
            }
        }

        private void DrawResults()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.ExpandHeight(true)))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("Search results", EditorStyles.boldLabel);
                    GUILayout.FlexibleSpace();
                    if (hasSearched)
                    {
                        GUILayout.Label($"{searchTotal:N0}", EditorStyles.miniLabel);
                    }
                }

                DrawSearchColumns();
                searchScroll.x = 0f;
                searchScroll = EditorGUILayout.BeginScrollView(searchScroll, GUIStyle.none, GUI.skin.verticalScrollbar,
                    GUILayout.MinHeight(0f), GUILayout.ExpandHeight(true));
                if (searchResults.Count == 0)
                {
                    string message = indexInfo == null ? "Build the index to search." :
                        hasSearched ? "No matching resources." : "Search by asset name or path.";
                    GUILayout.Label(message, EditorStyles.wordWrappedMiniLabel);
                }

                for (int index = 0; index < searchResults.Count; index++)
                {
                    ResDbAsset asset = searchResults[index];
                    bool selected = string.Equals(searchSelectedGuid, asset.Guid, StringComparison.OrdinalIgnoreCase);
                    if (DrawAssetRow(asset, selected, true, searchResults, index, false))
                    {
                        QueueAction(() => OpenSearchResult(asset));
                    }
                }

                EditorGUILayout.EndScrollView();
                DrawQueryTiming(searchTotal, "results", searchQueryMilliseconds, searchResults.Count,
                    "Search count, dependency/reference counts, sorting, page read and data conversion. Excludes rendering and the separate asset-relation query.");
                if (searchTotal > PageSize)
                {
                    DrawPager(searchTotal, searchPage, page =>
                    {
                        searchPage = page;
                        searchScroll = Vector2.zero;
                        LoadSearchPage();
                    });
                }
            }
        }

        private void DrawInspector(bool narrow)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.ExpandHeight(true)))
            {
                if (inspector == null)
                {
                    GUILayout.Label("Asset relations", EditorStyles.boldLabel);
                    GUILayout.Label("Choose a search result to inspect its relations.", EditorStyles.wordWrappedMiniLabel);
                    GUILayout.FlexibleSpace();
                    DrawDiagnosticsPanel();
                    return;
                }

                DrawAssetHeader(narrow);
                DrawRelationFilters();
                DrawRelationList(narrow);
                DrawDiagnosticsPanel();
            }
        }

        private void DrawAssetHeader(bool narrow)
        {
            ResDbAsset asset = inspector.Asset;
            DrawBreadcrumbs();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (narrow && GUILayout.Button("‹ Results",
                        EditorStyles.miniButton, GUILayout.Width(65f)))
                {
                    QueueAction(() => narrowInspector = false);
                }

                string name = GetDisplayName(asset);
                EditorGUILayout.LabelField(new GUIContent(name, asset.Path), rowNameStyle, GUILayout.ExpandWidth(true));
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(asset.Path)))
                {
                    if (GUILayout.Button("Ping", EditorStyles.miniButton, GUILayout.Width(44f)))
                    {
                        QueueAction(() => PingAsset(asset));
                    }
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                inspector.ShowDetails = EditorGUILayout.Foldout(inspector.ShowDetails, "Asset details", true);
                string scope = (asset.Path ?? string.Empty).StartsWith("Packages/", StringComparison.OrdinalIgnoreCase)
                    ? " · Package (read-only)"
                    : asset.InScope == 0 ? " · Out of scope" : string.Empty;
                GUILayout.Label((asset.Type ?? "Unknown") + scope, EditorStyles.miniLabel);
            }

            if (inspector.ShowDetails)
            {
                DrawCopyableValue("Path", asset.Path);
                DrawCopyableValue("GUID", asset.Guid);
                if (diagnostics.HasWarning(asset.Path))
                {
                    inspector.ShowDiagnostics = EditorGUILayout.Foldout(inspector.ShowDiagnostics, "Selected asset diagnostics", true);
                    if (inspector.ShowDiagnostics)
                    {
                        inspector.DiagnosticsScroll = EditorGUILayout.BeginScrollView(inspector.DiagnosticsScroll,
                            false, false, GUILayout.MaxHeight(Mathf.Min(150f, position.height * 0.2f)));
                        diagnostics.DrawForAsset(asset.Path, GetInspectorContentWidth() - 20f);
                        EditorGUILayout.EndScrollView();
                    }
                }
            }

            if (!string.IsNullOrEmpty(actionMessage))
            {
                GUILayout.Label(actionMessage, EditorStyles.wordWrappedMiniLabel);
            }
        }

        private void DrawBreadcrumbs()
        {
            // Scroll to the current asset when the chain changes. The scrollbar keeps other levels accessible.
            if (revealCurrentBreadcrumb)
            {
                breadcrumbScroll.x = (history.Count + 1) * 236f;
                revealCurrentBreadcrumb = false;
            }

            breadcrumbScroll = GUILayout.BeginScrollView(
                breadcrumbScroll,
                false,
                false,
                GUI.skin.horizontalScrollbar,
                GUIStyle.none,
                GUILayout.Height(EditorGUIUtility.singleLineHeight + 18f),
                GUILayout.ExpandWidth(true));
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int index = 0; index < history.Count; index++)
                {
                    int targetIndex = index;
                    InspectorState ancestor = history[index];
                    if (DrawBreadcrumb(ancestor.Asset, false))
                    {
                        QueueAction(() => NavigateToBreadcrumb(targetIndex));
                    }

                    GUILayout.Label("›", EditorStyles.miniLabel, GUILayout.Width(10f));
                }

                DrawBreadcrumb(inspector.Asset, true);
            }
            GUILayout.EndScrollView();
        }

        private static bool DrawBreadcrumb(ResDbAsset asset, bool current)
        {
            GUIStyle style = EditorStyles.miniButton;
            string name = GetDisplayName(asset);
            var content = new GUIContent(name, asset.Path);
            float width = Mathf.Min(220f, style.CalcSize(content).x + 1f);
            FitLabel(content, width, style);
            if (current)
            {
                GUILayout.Toggle(true, content, style, GUILayout.Width(width));
                return false;
            }

            return GUILayout.Button(content, style, GUILayout.Width(width));
        }

        private void NavigateToBreadcrumb(int index)
        {
            if (index < 0 || index >= history.Count)
            {
                return;
            }

            TakeHistoryState(index);
            actionMessage = null;
            RestoreInspector();
        }

        private static void DrawCopyableValue(string label, string value)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(label, EditorStyles.miniLabel, GUILayout.Width(32f));
                GUILayout.Label(value ?? "Unknown", EditorStyles.wordWrappedMiniLabel, GUILayout.ExpandWidth(true));
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(value)))
                {
                    if (GUILayout.Button("Copy", EditorStyles.miniButton, GUILayout.Width(43f)))
                    {
                        EditorGUIUtility.systemCopyBuffer = value;
                    }
                }
            }
        }

        private void DrawRelationFilters()
        {
            int selectedTab = GUILayout.Toolbar((int)inspector.Tab, new[]
            {
                $"Direct Dependencies {directCount:N0}",
                $"Referenced By {incomingCount:N0}"
            }, GUILayout.ExpandWidth(true));
            if (selectedTab != (int)inspector.Tab)
            {
                QueueAction(() =>
                {
                    inspector.Tab = (RelationTab)selectedTab;
                    ResetRelationPage();
                });
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.SetNextControlName(RelationFilterControl);
                string filter = EditorGUILayout.TextField(inspector.Filter, EditorStyles.toolbarSearchField, GUILayout.ExpandWidth(true));
                string type = DrawTypePopup(inspector.Type);
                if (filter != inspector.Filter || type != inspector.Type)
                {
                    QueueAction(() =>
                    {
                        inspector.Filter = filter;
                        inspector.Type = type;
                        ResetRelationPage();
                    });
                }
            }
        }

        private void DrawRelationList(bool narrow)
        {
            inspector.Scroll.x = 0f;
            inspector.Scroll = EditorGUILayout.BeginScrollView(inspector.Scroll, GUIStyle.none, GUI.skin.verticalScrollbar,
                GUILayout.MinHeight(0f), GUILayout.MaxHeight(Mathf.Max(120f, position.height * 0.42f)));
            if (relatedResults.Count == 0)
            {
                bool filtered = !string.IsNullOrWhiteSpace(inspector.Filter) || !string.IsNullOrEmpty(inspector.Type);
                GUILayout.Label(filtered ? "No relations match these filters." : "No related resources.",
                    EditorStyles.wordWrappedMiniLabel);
            }

            ResDbAsset focused = null;
            for (int index = 0; index < relatedResults.Count; index++)
            {
                ResDbAsset asset = relatedResults[index];
                bool selected = string.Equals(inspector.FocusedGuid, asset.Guid, StringComparison.OrdinalIgnoreCase);
                if (selected)
                {
                    focused = asset;
                }

                if (DrawAssetRow(asset, selected, narrow, relatedResults, index, true))
                {
                    QueueAction(() => OpenRelation(asset));
                }
            }

            EditorGUILayout.EndScrollView();

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawQueryTiming(relatedTotal, "relations", relationQueryMilliseconds, relatedResults.Count,
                    "Relation count, filtered page read and conversion. Opening an asset also includes both direction counts. Excludes rendering.");
                GUILayout.FlexibleSpace();
                if (focused != null && !narrow)
                {
                    if (GUILayout.Button("Open", EditorStyles.miniButton, GUILayout.Width(52f)))
                    {
                        ResDbAsset target = focused;
                        QueueAction(() => OpenRelation(target));
                    }
                }
                else
                {
                    GUILayout.Label(narrow ? "Click to open" : "Double-click or press Enter", EditorStyles.miniLabel);
                }
            }

            if (relatedTotal > PageSize)
            {
                DrawPager(relatedTotal, inspector.Page, page =>
                {
                    inspector.Page = page;
                    inspector.Scroll = Vector2.zero;
                    inspector.FocusedGuid = null;
                    LoadRelationPage();
                });
            }
        }

        private bool DrawAssetRow(
            ResDbAsset asset, bool selected, bool openOnSingleClick, IReadOnlyList<ResDbAsset> list, int index, bool relation)
        {
            Rect row = GUILayoutUtility.GetRect(0f, 37f, GUILayout.ExpandWidth(true));
            Rect pingRect = new Rect(row.xMax - 51f, row.y + 7f, 44f, 23f);
            int control = GUIUtility.GetControlID(FocusType.Keyboard, row);
            Event current = Event.current;
            if (current.type == EventType.Repaint && keyboardTargetGuid != null && keyboardTargetIsRelation == relation &&
                string.Equals(keyboardTargetGuid, asset.Guid, StringComparison.OrdinalIgnoreCase))
            {
                GUIUtility.keyboardControl = control;
                keyboardTargetGuid = null;
            }

            switch (current.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (current.button == 0 && row.Contains(current.mousePosition) &&
                        !(relation && pingRect.Contains(current.mousePosition)))
                    {
                        GUIUtility.keyboardControl = control;
                        EditorGUIUtility.editingTextField = false;
                        if (!openOnSingleClick)
                        {
                            inspector.FocusedGuid = asset.Guid;
                        }

                        bool open = openOnSingleClick || current.clickCount == 2;
                        current.Use();
                        Repaint();
                        return open;
                    }

                    break;

                case EventType.KeyDown:
                    if (GUIUtility.keyboardControl != control)
                    {
                        break;
                    }

                    if (IsEnter(current.keyCode) || current.keyCode == KeyCode.Space)
                    {
                        current.Use();
                        return true;
                    }

                    if (current.keyCode == KeyCode.UpArrow || current.keyCode == KeyCode.DownArrow)
                    {
                        int step = current.keyCode == KeyCode.UpArrow ? -1 : 1;
                        int next = Mathf.Clamp(index + step, 0, list.Count - 1);
                        if (next != index)
                        {
                            MoveRowFocus(list[next].Guid, relation, row.y + (next - index) * (row.height + 2f));
                        }

                        current.Use();
                    }

                    break;

                case EventType.Repaint:
                    DrawRowContents(row, asset, selected || GUIUtility.keyboardControl == control, index, !relation);
                    break;
            }

            if (relation)
            {
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(asset.Path)))
                {
                    if (GUI.Button(pingRect, new GUIContent("Ping", "Locate this resource in the Project window without navigating."), EditorStyles.miniButton))
                    {
                        QueueAction(() => PingAsset(asset));
                    }
                }
            }

            return false;
        }

        private void MoveRowFocus(string guid, bool relation, float rowY)
        {
            keyboardTargetGuid = guid;
            keyboardTargetIsRelation = relation;
            float scrollY = Mathf.Max(0f, rowY - 38f);
            if (relation)
            {
                inspector.FocusedGuid = guid;
                inspector.Scroll.y = scrollY;
            }
            else
            {
                searchScroll.y = scrollY;
            }

            Repaint();
        }

        private void DrawRowContents(Rect row, ResDbAsset asset, bool selected, int index, bool searchRow)
        {
            bool hover = row.Contains(Event.current.mousePosition);
            if (selected || hover || index % 2 != 0)
            {
                Color background = selected
                    ? (EditorGUIUtility.isProSkin ? new Color(0.16f, 0.31f, 0.46f) : new Color(0.67f, 0.80f, 0.94f))
                    : new Color(0.5f, 0.5f, 0.5f, hover ? 0.28f : 0.09f);
                EditorGUI.DrawRect(row, background);
            }

            EditorGUIUtility.AddCursorRect(row, MouseCursor.Link);
            if (!searchRow)
            {
                // Keep relation text out of the always-visible Ping operation column.
                row.width = Mathf.Max(0f, row.width - 58f);
            }
            string path = asset.Path ?? string.Empty;
            float typeWidth = Mathf.Min(116f, row.width * 0.34f);
            Rect nameRect = new Rect(row.x + 7f, row.y + 3f, Mathf.Max(0f, row.width - typeWidth - 17f), 17f);
            Rect typeRect = new Rect(row.xMax - typeWidth - 7f, row.y + 3f, typeWidth, 17f);
            Rect directoryRect = new Rect(row.x + 7f, row.y + 20f, Mathf.Max(0f, row.width - 14f), 15f);
            if (searchRow)
            {
                GetSearchColumns(new Rect(row.x, row.y + 3f, row.width, 17f), out nameRect, out typeRect, out Rect depsRect, out Rect refsRect);
                DrawSearchCounts(asset, depsRect, refsRect);
            }
            string name = GetDisplayName(asset);
            string tooltip = path;
            if (diagnostics.HasWarning(path))
            {
                name = "⚠ " + name;
                tooltip += "\nDiagnostic samples are available for this asset.";
            }

            DrawEllipsizedLabel(nameRect, name, tooltip, rowNameStyle);
            GUI.Label(typeRect, new GUIContent(asset.Type ?? "Unknown", asset.Type), rowDirectoryStyle);
            string directory = GetDirectory(path);
            DrawEllipsizedLabel(directoryRect, directory, path, rowDirectoryStyle);
        }

        private static void DrawEllipsizedLabel(Rect rect, string label, string tooltip, GUIStyle style)
        {
            var content = new GUIContent(label, tooltip);
            FitLabel(content, rect.width, style);
            GUI.Label(rect, content, style);
        }

        private static void FitLabel(GUIContent content, float width, GUIStyle style)
        {
            string label = content.text;
            if (style.CalcSize(content).x > width)
            {
                const string ellipsis = "…";
                int low = 0;
                int high = label.Length;
                while (low < high)
                {
                    int candidate = (low + high + 1) / 2;
                    content.text = label.Substring(0, candidate) + ellipsis;
                    if (style.CalcSize(content).x <= width)
                    {
                        low = candidate;
                    }
                    else
                    {
                        high = candidate - 1;
                    }
                }

                if (low > 0 && char.IsHighSurrogate(label[low - 1]))
                {
                    low--;
                }

                content.text = label.Substring(0, low) + ellipsis;
            }

        }

        private void EnsureRowStyles()
        {
            if (rowNameStyle != null)
            {
                return;
            }

            rowNameStyle = new GUIStyle(EditorStyles.boldLabel) { clipping = TextClipping.Clip };
            rowDirectoryStyle = new GUIStyle(EditorStyles.miniLabel) { clipping = TextClipping.Clip };
        }

        private void DrawPager(int total, int page, Action<int> reload)
        {
            int pageCount = GetPageCount(total);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(page == 0))
                {
                    if (GUILayout.Button("‹ Prev", EditorStyles.miniButton, GUILayout.Width(58f)))
                    {
                        QueueAction(() => reload(page - 1));
                    }
                }

                GUILayout.Label($"{page + 1:N0} / {pageCount:N0}", EditorStyles.miniLabel);
                using (new EditorGUI.DisabledScope(page >= pageCount - 1))
                {
                    if (GUILayout.Button("Next ›", EditorStyles.miniButton, GUILayout.Width(58f)))
                    {
                        QueueAction(() => reload(page + 1));
                    }
                }
            }
        }

        private void DrawIndexDetails()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    showIndexDetails = EditorGUILayout.Foldout(showIndexDetails, "Index details", true);
                    GUILayout.FlexibleSpace();
                    GUILayout.Label(diagnostics.SummaryText, EditorStyles.miniLabel);
                }
                if (!showIndexDetails)
                {
                    return;
                }

                indexDetailsScroll = EditorGUILayout.BeginScrollView(indexDetailsScroll, false, false,
                    GUILayout.MaxHeight(Mathf.Max(64f, position.height * 0.31f)));
                if (indexInfo != null)
                {
                    GUILayout.Label($"{indexInfo.AssetCount:N0} assets · {indexInfo.DependencyCount:N0} relations",
                        EditorStyles.miniLabel);
                    GUILayout.Label("Index updated (UTC) " + (indexInfo.UpdatedUtc ?? "Unknown"),
                        EditorStyles.wordWrappedMiniLabel);
                }

                if (!ResDbService.IsBusy && ResDbService.Elapsed > TimeSpan.Zero)
                {
                    GUILayout.Label("Last run " + FormatElapsed(ResDbService.Elapsed), EditorStyles.miniLabel);
                }

                DrawPhaseTimings();
                EditorGUILayout.EndScrollView();
            }
        }

        /// <summary>
        /// 绘制诊断样例及其固定日志操作入口。
        /// </summary>
        private void DrawDiagnosticsPanel()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                diagnostics.DrawSummary(Mathf.Clamp(position.height * 0.22f, 64f, 180f), GetInspectorContentWidth() - 12f);
                string log = ResDbService.DiagnosticLogPath ?? diagnostics.LogPath;
                if (!string.IsNullOrEmpty(log))
                {
                    // Log actions remain outside the diagnostic scroll region so they stay reachable.
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Reveal Diagnostic Log", EditorStyles.miniButton, GUILayout.Width(145f)))
                        {
                            QueueAction(() => EditorUtility.RevealInFinder(log));
                        }
                        if (GUILayout.Button(new GUIContent("Copy log path", log), EditorStyles.miniButton, GUILayout.Width(93f)))
                        {
                            EditorGUIUtility.systemCopyBuffer = log;
                        }
                        GUILayout.FlexibleSpace();
                    }
                }
                string stderr = ResDbService.DiagnosticStderrPath;
                if (!string.IsNullOrEmpty(stderr) && File.Exists(stderr))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Reveal Scanner Stderr", EditorStyles.miniButton, GUILayout.Width(145f)))
                            QueueAction(() => EditorUtility.RevealInFinder(stderr));
                        if (GUILayout.Button(new GUIContent("Copy log path", stderr), EditorStyles.miniButton, GUILayout.Width(93f)))
                            EditorGUIUtility.systemCopyBuffer = stderr;
                        GUILayout.FlexibleSpace();
                    }
                }
            }
        }

        private float GetInspectorContentWidth()
        {
            float available = Mathf.Max(0f, position.width - 12f);
            float left = Mathf.Clamp(available * resultsWidthRatio, Mathf.Min(320f, available * 0.48f), Mathf.Max(0f, available - 330f));
            return Mathf.Max(180f, available - left - 24f);
        }

        private static void DrawPhaseTimings()
        {
            ResDbScannerSession.BodyScanStats bodyScan = ResDbService.LastBodyScan;
            if (bodyScan != null)
            {
                GUILayout.Label(
                    $"Source bodies · {bodyScan.ParsedYaml:N0} parsed · {bodyScan.SkippedByType:N0} skipped by type · " +
                    $"{bodyScan.SkippedByHeader:N0} skipped by header · {bodyScan.ReadErrors:N0} read errors",
                    EditorStyles.wordWrappedMiniLabel);
            }

            ResDbScannerSession.MetaCacheStats cache = ResDbService.LastMetaCache;
            if (!string.IsNullOrEmpty(cache?.Status))
            {
                GUILayout.Label($"Meta cache · {cache.Status} · {cache.Hits:N0} reused · {cache.Misses:N0} read",
                    EditorStyles.wordWrappedMiniLabel);
            }

            IReadOnlyList<ResDbScannerSession.ScannerTiming> timings = ResDbService.PhaseTimings;
            if (timings == null)
            {
                return;
            }

            foreach (ResDbScannerSession.ScannerTiming timing in timings)
            {
                if (timing != null)
                {
                    GUILayout.Label($"{timing.Name ?? "Unknown"} · {timing.ElapsedMilliseconds:N0} ms · {timing.Items:N0} items",
                        EditorStyles.wordWrappedMiniLabel);
                }
            }
        }

        private void PingAsset(ResDbAsset asset)
        {
            UnityEngine.Object target = AssetDatabase.LoadMainAssetAtPath(asset.Path);
            if (target == null)
            {
                actionMessage = "Unity could not locate this asset.";
                return;
            }

            actionMessage = null;
            Selection.activeObject = target;
            EditorGUIUtility.PingObject(target);
        }

        private static int GetPageCount(int total)
        {
            return Mathf.Max(1, Mathf.CeilToInt(total / (float)PageSize));
        }

        private static bool IsEnter(KeyCode key)
        {
            return key == KeyCode.Return || key == KeyCode.KeypadEnter;
        }

        private static string GetDisplayName(ResDbAsset asset)
        {
            string path = asset.Path;
            if (string.IsNullOrEmpty(path))
            {
                return asset.Name ?? "(unnamed)";
            }

            int separator = path.LastIndexOf('/');
            return separator < path.Length - 1 ? path.Substring(separator + 1) : asset.Name ?? "(unnamed)";
        }

        private static string GetDirectory(string path)
        {
            int separator = path.LastIndexOf('/');
            return separator > 0 ? path.Substring(0, separator) : path;
        }

        private static string FormatIndexTime(string utc)
        {
            if (DateTimeOffset.TryParse(utc, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset timestamp))
            {
                return timestamp.ToLocalTime().ToString("MM-dd HH:mm", CultureInfo.CurrentCulture);
            }

            return utc;
        }

        private static string FormatElapsed(TimeSpan elapsed)
        {
            return $"{(int)elapsed.TotalMinutes:00}:{elapsed.Seconds:00}";
        }
    }
}
