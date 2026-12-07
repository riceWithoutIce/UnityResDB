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
        private const string WindowIconFile = "Editor/ResDbIcon.png";
        private const int WindowIconSize = 16;
        private const int HeaderIconSize = 20;
        private const string SearchControl = "ResDbSearch";
        private const string RelationFilterControl = "ResDbRelationFilter";
        private const int McpTab = 0;
        private const int ResourcesTab = 1;
        private const int SettingsTab = 2;
        private const float NavigationHeight = 28f;
        private const float ActionHeight = 23f;
        private const float AssetRowHeight = 37f;
        private const float AssetRowSpacing = 2f;
        private const float SearchTypeWidth = 165f;
        private const float SearchActionWidth = 104f;
        private const float SearchControlGap = 5f;
        private const float SettingsColumnGap = 16f;
        private const float McpActionWidth = 132f;
        private const int BodyGutter = 9;
        private static readonly string[] WindowTabs = { "MCP", "Resources", "Settings" };
        private static readonly string[] ProjectListModes = { "Off", "Refs", "Deps" };
        private static readonly GUIContent ProjectListLowColorLabel = new GUIContent("0 color");
        private static readonly GUIContent ProjectListHighColorLabel = new GUIContent("99+ color");
        private static readonly (string Name, int Refs, int Deps)[] ProjectListPreview =
        {
            ("Preview", 0, 4),
            ("Sprite", 1, 3),
            ("Particle", 3, 0),
            ("UIEffect", 11, 1),
            ("Outline", 50, 16),
            ("VFX", 62, 8),
            ("Toon", 124, 3)
        };
        [NonSerialized] private int selectedTab = McpTab;
        private int mcpPort;
        private string mcpMessage;
        private MessageType mcpMessageType = MessageType.Info;
        private bool mcpMessageUnderCodex;
        private Vector2 mcpScroll;
        private Vector2 settingsScroll;
        private bool showMcpAdvanced;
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
        private bool showResourcesDiagnostics;
        private bool showMcpDiagnostics;
        private bool showBuildDetails;
        private bool refreshQueued;
        private Vector2 searchScroll;
        private Vector2 resourcesDiagnosticsScroll;
        private Vector2 breadcrumbScroll;
        private bool revealCurrentBreadcrumb;
        private ResDbIndexInfo indexInfo;
        private string queryError;
        private string actionMessage;
        private Action pendingAction;
        private SavedWindowState savedWindowState;
        private string diagnosticsSession;
        private string observedDiagnosticLog;
        [NonSerialized] private GUIStyle rowNameStyle;
        [NonSerialized] private GUIStyle rowDirectoryStyle;
        [NonSerialized] private GUIStyle sectionStyle;
        [NonSerialized] private GUIStyle windowBandStyle;
        [NonSerialized] private GUIStyle bodyInsetsStyle;
        [NonSerialized] private GUIStyle navigationStyle;
        [NonSerialized] private GUIStyle packageButtonStyle;
        private Texture2D windowIcon;
        private Texture2D headerIcon;
        private bool? iconProSkin;
        [NonSerialized] private GUIStyle sectionTitleStyle;
        [NonSerialized] private GUIStyle mcpStatusStyle;
        [NonSerialized] private GUIStyle searchInputStyle;
        [NonSerialized] private GUIStyle searchButtonStyle;
        private string keyboardTargetGuid;
        private bool keyboardTargetIsRelation;
        private ResDbSearchSort searchSort;
        private bool searchDescending;
        private float resultsWidthRatio = 0.48f;
        private double? searchQueryMilliseconds;
        private double? relationQueryMilliseconds;

        private static string WindowStatePath => ResDbService.Paths.WindowStateFile;

        private static string BuildSessionsPath => ResDbService.Paths.SessionsDirectory;

        [MenuItem("Tools/Rice/ResDB")]
        private static void Open()
        {
            var window = GetWindow<ResDbWindow>();
            window.SelectTab(McpTab);
        }

        internal static void OpenProjectAsset(string guid, bool incoming)
        {
            ResDbAsset asset = ResDbService.FindByGuid(guid);
            if (asset == null) return;

            var window = GetWindow<ResDbWindow>();
            window.SelectTab(ResourcesTab);
            window.OpenSearchResult(asset, incoming ? RelationTab.ReferencedBy : RelationTab.DirectDependencies);
            window.Focus();
        }

        private void SelectTab(int tab)
        {
            if (selectedTab != tab) mcpMessage = null;
            selectedTab = tab >= 0 && tab < WindowTabs.Length ? tab : McpTab;
            revealMcpToken = false;
            Repaint();
        }

        private void OnInspectorUpdate()
        {
            if (selectedTab == McpTab) Repaint();
        }

        private void OnEnable()
        {
            RefreshWindowIcons();
            selectedTab = McpTab;
            showMcpAdvanced = false;
            revealMcpToken = false;
            minSize = new Vector2(760f, 360f);
            try { mcpPort = ResDbMcpProjectConnection.Port; }
            catch (Exception ex)
            {
                mcpPort = ResDbMcpProjectConnection.DefaultPort;
                mcpMessage = ex.Message;
                mcpMessageType = MessageType.Warning;
            }
            ResDbService.Changed += OnServiceChanged;
            diagnostics.Start(Repaint);
            ReadWindowState();
            RefreshDiagnostics(true);
            RefreshCommittedState();
        }

        private void OnDisable()
        {
            ReleaseWindowIcons();
            ResDbService.Changed -= OnServiceChanged;
            diagnostics.Dispose();
            EditorApplication.delayCall -= RefreshAfterServiceChange;
            refreshQueued = false;
            SaveWindowState();
        }

        private void RefreshWindowIcons()
        {
            bool proSkin = EditorGUIUtility.isProSkin;
            if (iconProSkin == proSkin)
                return;

            ReleaseWindowIcons();
            iconProSkin = proSkin;
            titleContent = new GUIContent("ResDB");
            Texture2D source = null;
            try
            {
                string path = Path.Combine(ResDbPaths.Discover().InstallRoot, WindowIconFile);
                source = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                if (!ImageConversion.LoadImage(source, File.ReadAllBytes(path)))
                    return;

                byte gray = proSkin ? (byte)224 : (byte)46;
                windowIcon = CreateWindowIcon(source, WindowIconSize, gray);
                headerIcon = CreateWindowIcon(source, HeaderIconSize, gray);
                titleContent = new GUIContent("ResDB", windowIcon);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException ||
                exception is InvalidOperationException)
            {
                Debug.LogWarning("ResDB could not load its window icon. " + exception.GetType().Name);
            }
            finally
            {
                if (source != null)
                    DestroyImmediate(source);
            }
        }

        private static Texture2D CreateWindowIcon(Texture2D source, int size, byte gray)
        {
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color32 pixel = source.GetPixelBilinear((x + 0.5f) / size, (y + 0.5f) / size);
                    pixels[y * size + x] = new Color32(gray, gray, gray, pixel.a);
                }
            }

            var icon = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            icon.SetPixels32(pixels);
            icon.Apply(false, true);
            return icon;
        }

        private void ReleaseWindowIcons()
        {
            if (windowIcon != null) DestroyImmediate(windowIcon);
            if (headerIcon != null) DestroyImmediate(headerIcon);
            windowIcon = headerIcon = null;
            iconProSkin = null;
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

        private void OpenSearchResult(ResDbAsset asset, RelationTab? relation = null)
        {
            if (relation.HasValue || history.Count > 0 ||
                !string.Equals(inspector?.Asset.Guid, asset.Guid, StringComparison.OrdinalIgnoreCase))
            {
                history.Clear();
                breadcrumbScroll = Vector2.zero;
                inspector = new InspectorState(asset) { Tab = relation ?? RelationTab.DirectDependencies };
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
            EnsureWindowStyles();
            DrawWindowHeader();
            if (selectedTab == McpTab)
            {
                DrawMcp();
                DrawMcpFooter();
            }
            else if (selectedTab == ResourcesTab)
            {
                DrawResources();
                DrawResourcesFooter();
            }
            else if (selectedTab == SettingsTab)
            {
                DrawSettings();
            }

            // Apply navigation after the body and footer have finished drawing.
            Action action = pendingAction;
            pendingAction = null;
            if (action != null)
            {
                action();
                Repaint();
            }
        }

        private void DrawWindowHeader()
        {
            RefreshWindowIcons();
            using (var header = new EditorGUILayout.VerticalScope(windowBandStyle))
            {
                DrawWindowSurface(header.rect, band: true);
                var information = new GUIContent(ResDbVersion.DisplayLabel, headerIcon, "ResDB package information");
                Rect informationRect = GUILayoutUtility.GetRect(
                    information, packageButtonStyle, GUILayout.Height(26f), GUILayout.ExpandWidth(false));
                if (GUI.Button(informationRect, information, packageButtonStyle))
                {
                    PopupWindow.Show(informationRect, new PackageInformationPopup());
                    GUIUtility.ExitGUI();
                }
                GUILayout.Space(4f);
                Rect navigationRect = GUILayoutUtility.GetRect(0f, NavigationHeight, GUILayout.ExpandWidth(true));
                int tab = GUI.Toolbar(navigationRect, selectedTab, WindowTabs, navigationStyle);
                if (tab != selectedTab) QueueTabChange(tab);
            }
            DrawHorizontalDivider();
        }

        private void QueueTabChange(int tab)
        {
            QueueAction(() =>
            {
                SelectTab(tab);
                GUI.FocusControl(null);
            });
        }

        private void DrawResources()
        {
            using (new EditorGUILayout.VerticalScope(bodyInsetsStyle, GUILayout.ExpandHeight(true)))
            {
                using (var search = new EditorGUILayout.VerticalScope(windowBandStyle))
                {
                    DrawWindowSurface(search.rect);
                    DrawSearchBar();
                    GUILayout.Space(3f);
                    DrawIndexSummary();
                }
                if (ResDbService.IsBusy)
                {
                    DrawBuildProgress();
                }

                string error = string.IsNullOrEmpty(ResDbService.Error) ? queryError : ResDbService.Error;
                if (!string.IsNullOrEmpty(error))
                {
                    EditorGUILayout.HelpBox(error, MessageType.Error);
                }

                GUILayout.Space(6f);
                DrawWorkspace();
            }

            Event current = Event.current;
            if (current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape &&
                !EditorGUIUtility.editingTextField && history.Count > 0)
            {
                QueueAction(() => GoBack(false));
                current.Use();
            }
        }

        private void DrawSettings()
        {
            using (var scroll = new EditorGUILayout.ScrollViewScope(settingsScroll))
            {
                settingsScroll = scroll.scrollPosition;
                using (new EditorGUILayout.VerticalScope(bodyInsetsStyle))
                using (var settings = new EditorGUILayout.VerticalScope(windowBandStyle))
                {
                    DrawWindowSurface(settings.rect);
                    bool wide = position.width >= 520f;
                    if (wide) EditorGUILayout.BeginHorizontal();
                    try
                    {
                        float available = position.width - BodyGutter * 4f - GUI.skin.verticalScrollbar.fixedWidth;
                        float columnWidth = (available - SettingsColumnGap) * 0.5f;
                        GUILayoutOption column = wide ? GUILayout.Width(columnWidth) : GUILayout.ExpandWidth(true);
                        using (new EditorGUILayout.VerticalScope(column))
                            DrawProjectListControls();
                        if (wide)
                        {
                            Rect divider = GUILayoutUtility.GetRect(SettingsColumnGap, 0f, GUILayout.ExpandHeight(true));
                            if (Event.current.type == EventType.Repaint)
                            {
                                Color tint = EditorGUIUtility.isProSkin
                                    ? new Color(1f, 1f, 1f, 0.12f)
                                    : new Color(0f, 0f, 0f, 0.16f);
                                EditorGUI.DrawRect(new Rect(divider.center.x, divider.y, 1f, divider.height), tint);
                            }
                        }
                        else GUILayout.Space(12f);
                        using (new EditorGUILayout.VerticalScope(column))
                            DrawProjectListPreview();
                    }
                    finally
                    {
                        if (wide) EditorGUILayout.EndHorizontal();
                    }
                }
            }
        }

        private void DrawProjectListControls()
        {
            GUILayout.Label("Project List", sectionTitleStyle);
            float previousLabelWidth = EditorGUIUtility.labelWidth;
            try
            {
                EditorGUIUtility.labelWidth = 76f;
                var mode = (ResDbProjectCountMode)EditorGUILayout.Popup("Display",
                    (int)ResDbProjectListSettings.Mode, ProjectListModes, GUILayout.ExpandWidth(true));
                if (mode != ResDbProjectListSettings.Mode)
                    ResDbProjectListSettings.SetMode(mode);

                Color low = EditorGUILayout.ColorField(ProjectListLowColorLabel,
                    ResDbProjectListSettings.LowColor, true, true, false, GUILayout.ExpandWidth(true));
                Color high = EditorGUILayout.ColorField(ProjectListHighColorLabel,
                    ResDbProjectListSettings.HighColor, true, true, false, GUILayout.ExpandWidth(true));
                ResDbProjectListSettings.SetColors(low, high);
            }
            finally
            {
                EditorGUIUtility.labelWidth = previousLabelWidth;
            }
            GUILayout.Space(3f);
            GUILayout.Label("Refs and Deps share these colors.", EditorStyles.miniLabel);
            GUILayout.Space(5f);
            if (GUILayout.Button("Reset Colors", GUILayout.ExpandWidth(false)))
                ResDbProjectListSettings.ResetColors();
        }

        private void DrawProjectListPreview()
        {
            const float rowHeight = 16f;
            GUILayout.Label("Project Preview", sectionTitleStyle);
            Rect preview = GUILayoutUtility.GetRect(0f, 24f + ProjectListPreview.Length * rowHeight,
                GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;

            EditorGUI.DrawRect(preview, EditorGUIUtility.isProSkin ? new Color32(51, 51, 51, 255)
                : new Color32(209, 209, 209, 255));
            GUI.Label(new Rect(preview.x + 6f, preview.y + 2f, preview.width - 12f, rowHeight),
                "Assets › Shaders", EditorStyles.miniLabel);
            var mode = ResDbProjectListSettings.Mode;
            bool incoming = mode == ResDbProjectCountMode.Refs;
            bool showCount = mode != ResDbProjectCountMode.Off;
            Texture shaderIcon = AssetPreview.GetMiniTypeThumbnail(typeof(Shader));
            var row = new Rect(preview.x + 6f, preview.y + 18f, preview.width - 12f, rowHeight);
            foreach (var sample in ProjectListPreview)
            {
                Rect label = row;
                if (showCount)
                {
                    Rect countRect = ResDbProjectCountIndicator.GetRect(row);
                    ResDbProjectCountIndicator.Draw(countRect, incoming ? sample.Refs : sample.Deps, incoming);
                    label.xMin = countRect.xMax + ResDbProjectCountIndicator.SpaceBeforeIcon;
                }
                if (shaderIcon != null)
                    GUI.DrawTexture(new Rect(label.x, label.y, rowHeight, rowHeight), shaderIcon, ScaleMode.ScaleToFit);
                label.xMin += rowHeight + 2f;
                GUI.Label(label, sample.Name, EditorStyles.label);
                row.y += rowHeight;
            }
        }

        private void DrawMcp()
        {
            mcpScroll = EditorGUILayout.BeginScrollView(mcpScroll, GUILayout.MinHeight(0f), GUILayout.ExpandHeight(true));
            try
            {
                using (new EditorGUILayout.VerticalScope(bodyInsetsStyle, GUILayout.ExpandWidth(true)))
                    DrawMcpSections();
            }
            finally { EditorGUILayout.EndScrollView(); }
        }

        private void DrawMcpSections()
        {
            string endpoint = ResDbMcpEditorService.Endpoint;
            bool listening = endpoint != null;
            bool stopping = ResDbMcpEditorService.IsStopping;
            bool initialized = false;
            bool? autoStartPreference = null;
            string connectionError = null;
            string autoStartError = null;
            try
            {
                initialized = ResDbMcpProjectConnection.IsInitialized;
                if (initialized || listening)
                {
                    mcpPort = ResDbMcpProjectConnection.Port;
                }
            }
            catch (Exception ex) { connectionError = ex.Message; }
            if (initialized && connectionError == null)
            {
                try { autoStartPreference = ResDbMcpProjectConnection.AutoStartPreference; }
                catch (Exception) { autoStartError = "Unable to read the startup preference. Check the local MCP files or reset the connection."; }
            }

            var index = GetMcpIndexStatus();
            using (var service = new EditorGUILayout.VerticalScope(windowBandStyle))
            {
                DrawWindowSurface(service.rect);
                GUILayout.Label("MCP Service", sectionTitleStyle);
                using (new EditorGUILayout.HorizontalScope())
                {
                    DrawMcpStatus(listening ? "Running on this computer" : stopping ? "Stopping…" : "Stopped", listening);
                    using (new EditorGUI.DisabledScope(stopping || (!listening && (!initialized || connectionError != null))))
                    {
                        if (DrawWindowButton(listening ? "Stop service" : "Start service", McpActionWidth,
                                !listening && initialized && connectionError == null && !stopping))
                        {
                            if (listening) RunMcpAction(() => { _ = ResDbMcpEditorService.Stop(); }, showUnderCodex: false);
                            else StartMcpService();
                        }
                    }
                }
                string serviceError = ResDbMcpEditorService.Error;
                if (!string.IsNullOrEmpty(serviceError))
                    EditorGUILayout.HelpBox(serviceError, MessageType.Warning);
                if (!listening && initialized && connectionError == null && ResDbMcpEditorService.PortConflict)
                {
                    using (new EditorGUI.DisabledScope(stopping))
                    {
                        if (GUILayout.Button("Change port and start", GUILayout.ExpandWidth(false)))
                            RunMcpAction(() => ResDbMcpEditorService.ChangePortAndStart(), showUnderCodex: false);
                    }
                }
                string portNotice = ResDbMcpEditorService.PortChangeNotice;
                if (!string.IsNullOrEmpty(portNotice))
                    EditorGUILayout.HelpBox(portNotice, MessageType.Info);
                if (autoStartError != null)
                    EditorGUILayout.HelpBox(autoStartError, MessageType.Warning);
                if (autoStartPreference.HasValue)
                {
                    bool enabled = EditorGUILayout.ToggleLeft(
                        new GUIContent("Start with Unity", "Applies the next time you open this Unity project."),
                        autoStartPreference.Value);
                    if (enabled != autoStartPreference.Value)
                        RunMcpAction(() => ResDbMcpProjectConnection.SetAutoStartPreference(enabled), showUnderCodex: false);
                }
                DrawMcpMessage(false);
            }

            GUILayout.Space(8f);
            using (var codex = new EditorGUILayout.VerticalScope(windowBandStyle))
            {
                DrawWindowSurface(codex.rect);
                GUILayout.Label("Codex", sectionTitleStyle);
                using (new EditorGUILayout.HorizontalScope())
                {
                    DrawMcpStatus(connectionError != null ? "Check configuration" :
                        initialized ? "Configured for this project" : "Not configured", initialized && connectionError == null);
                    if (!initialized)
                    {
                        using (new EditorGUI.DisabledScope(stopping || connectionError != null))
                            if (DrawWindowButton("Configure Codex", McpActionWidth, !stopping && connectionError == null))
                                RunMcpAction(ResDbMcpProjectConnection.ConfigureCodex);
                    }
                    else if (listening && index.Guidance == null &&
                        DrawWindowButton("Copy test prompt", McpActionWidth))
                    {
                        RunMcpAction(() =>
                        {
                            EditorGUIUtility.systemCopyBuffer = "Use the ResDB MCP tool to check the resource index status for this Unity project.";
                            mcpMessage = "Prompt copied. Paste it in Codex with this Unity project open.";
                        });
                    }
                }

                if (!initialized && connectionError == null)
                    GUILayout.Label("Configure this project once to use ResDB in Codex.", EditorStyles.wordWrappedMiniLabel);
                if (connectionError != null)
                    EditorGUILayout.HelpBox(connectionError, MessageType.Warning);
                DrawMcpMessage(true);
                GUILayout.Space(3f);
                showMcpAdvanced = EditorGUILayout.Foldout(showMcpAdvanced, "Connection settings", true);
                if (showMcpAdvanced)
                    DrawMcpAdvanced(initialized, endpoint, stopping, connectionError != null);
                else
                    revealMcpToken = false;
            }

            GUILayout.Space(8f);
            using (var resources = new EditorGUILayout.VerticalScope(windowBandStyle))
            {
                DrawWindowSurface(resources.rect);
                GUILayout.Label("Resource Index", sectionTitleStyle);
                using (new EditorGUILayout.HorizontalScope())
                {
                    DrawMcpStatus(index.Guidance == null ? $"Ready  ·  {indexInfo.AssetCount:N0} assets" : index.Label,
                        index.Guidance == null);
                    if (DrawWindowButton("Open Resources", McpActionWidth,
                            listening && initialized && connectionError == null && index.NeedsAttention))
                    {
                        QueueTabChange(ResourcesTab);
                    }
                }
                if (index.Guidance != null)
                    GUILayout.Label(index.Guidance, EditorStyles.wordWrappedMiniLabel);
            }
        }

        private (string Label, string Guidance, bool NeedsAttention) GetMcpIndexStatus()
        {
            if (!ResDbService.IsConfigured)
                return ("Unavailable", "Check Resources for index initialization details.", true);
            if (ResDbService.IsBusy || ResDbService.IsIncrementalPending)
                return ("Updating", "View progress in Resources.", false);
            if (indexInfo == null && !string.IsNullOrEmpty(ResDbService.Error))
                return ("Unavailable", "Review the index error in Resources.", true);
            if (indexInfo == null)
                return ("Not built", "Open Resources and choose Build Index.", true);
            if (ResDbService.NeedsRebuild)
                return ("Rebuild needed", "Resources can still query the previous index. Choose Rebuild Index to update it.", true);
            if (!string.IsNullOrEmpty(ResDbService.Error))
                return ("Check index", "Review the latest index error in Resources.", true);
            return ("Ready", null, false);
        }

        private void DrawMcpStatus(string label, bool ready)
        {
            Rect row = EditorGUILayout.GetControlRect(false, ActionHeight, GUILayout.ExpandWidth(true));
            Rect indicator = new Rect(row.x, row.y, 15f, row.height);
            Color previous = GUI.contentColor;
            try
            {
                if (ready)
                    GUI.contentColor = EditorGUIUtility.isProSkin ? new Color(0.48f, 0.83f, 0.58f) : new Color(0.14f, 0.43f, 0.24f);
                GUI.Label(indicator, ready ? "●" : "○", mcpStatusStyle);
            }
            finally { GUI.contentColor = previous; }
            Rect text = new Rect(row.x + 18f, row.y, Mathf.Max(0f, row.width - 18f), row.height);
            GUI.Label(text, new GUIContent(label, label), mcpStatusStyle);
        }

        private static bool DrawWindowButton(string label, float width, bool emphasized = false)
        {
            Color previous = GUI.backgroundColor;
            try
            {
                if (emphasized)
                    GUI.backgroundColor = EditorGUIUtility.isProSkin ? new Color(0.64f, 0.83f, 1f) : new Color(0.65f, 0.81f, 1f);
                return GUILayout.Button(label, GUILayout.Width(width), GUILayout.Height(ActionHeight));
            }
            finally { GUI.backgroundColor = previous; }
        }

        private void StartMcpService()
        {
            RunMcpAction(() => { ResDbMcpEditorService.Start(mcpPort); }, showUnderCodex: false);
        }

        private void DrawMcpAdvanced(bool initialized, string endpoint, bool stopping, bool connectionError)
        {
            bool listening = endpoint != null;
            if (listening || initialized)
                EditorGUILayout.LabelField("Port", mcpPort.ToString());
            else
            {
                using (new EditorGUI.DisabledScope(stopping || connectionError))
                    mcpPort = EditorGUILayout.IntField("Standalone service port", mcpPort);
            }
            EditorGUILayout.TextField("Project configuration", ResDbMcpProjectConnection.ConfigPath);
            if (listening)
            {
                EditorGUILayout.TextField("Endpoint", endpoint);
                revealMcpToken = EditorGUILayout.Toggle("Show access token", revealMcpToken);
                if (revealMcpToken)
                    EditorGUILayout.TextField("Bearer token", ResDbMcpEditorService.AccessToken);
            }
            else if (!initialized)
            {
                using (new EditorGUI.DisabledScope(stopping))
                    if (GUILayout.Button("Start service without Codex setup", GUILayout.ExpandWidth(false)))
                        StartMcpService();
            }

            using (new EditorGUI.DisabledScope(listening || stopping))
                if (GUILayout.Button("Reset connection...", GUILayout.ExpandWidth(false)) &&
                    EditorUtility.DisplayDialog("Reset ResDB MCP connection?",
                        "Remove the managed project registration and revoke its credential. The index is kept. Configure Codex again to reconnect.",
                        "Reset connection", "Cancel"))
                {
                    RunMcpAction(() =>
                    {
                        ResDbMcpProjectConnection.Reset();
                        mcpPort = ResDbMcpProjectConnection.Port;
                        mcpMessage = "Connection reset.";
                    });
                }
        }

        private void DrawMcpMessage(bool underCodex)
        {
            if (mcpMessageUnderCodex == underCodex && !string.IsNullOrEmpty(mcpMessage))
                EditorGUILayout.HelpBox(mcpMessage, mcpMessageType);
        }

        private void RunMcpAction(Action action, bool showUnderCodex = true)
        {
            revealMcpToken = false;
            mcpMessage = null;
            mcpMessageType = MessageType.Info;
            mcpMessageUnderCodex = showUnderCodex;
            try { action(); }
            catch (Exception ex)
            {
                mcpMessage = ex.Message;
                mcpMessageType = MessageType.Warning;
            }
            Repaint();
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
            Rect row = GUILayoutUtility.GetRect(0f, ActionHeight, GUILayout.ExpandWidth(true));
            var button = new Rect(row.xMax - SearchActionWidth, row.y, SearchActionWidth, row.height);
            var type = new Rect(button.x - SearchControlGap - SearchTypeWidth, row.y, SearchTypeWidth, row.height);
            var input = new Rect(row.x, row.y, Mathf.Max(0f, type.x - SearchControlGap - row.x), row.height);
            using (new EditorGUI.DisabledScope(indexInfo == null))
            {
                Event current = Event.current;
                bool submit = current.type == EventType.KeyDown && IsEnter(current.keyCode) &&
                    GUI.GetNameOfFocusedControl() == SearchControl;
                DrawSearchControlBackground(input, true, GUI.GetNameOfFocusedControl() == SearchControl);
                GUI.SetNextControlName(SearchControl);
                searchText = EditorGUI.TextField(input, searchText, searchInputStyle);
                DrawSearchControlBackground(type);
                searchType = DrawTypePopup(type, searchType, searchInputStyle);
                GUI.Label(new Rect(type.xMax - 17f, type.y, 15f, type.height), "▾", searchButtonStyle);
                if (DrawSearchAction(button, "Search", indexInfo != null) || submit)
                {
                    if (submit && current.type != EventType.Used)
                    {
                        current.Use();
                    }

                    QueueAction(ExecuteSearch);
                }
            }
        }

        private string DrawTypePopup(Rect rect, string currentType, GUIStyle style)
        {
            currentType = ResDbTypeFilter.Normalize(currentType);
            int current = Array.IndexOf(typeFilterKeys, currentType);
            if (current < 0)
            {
                // Keep a restored Other extension visible even if the latest index no longer contains it.
                var options = new string[typeOptions.Length + 1];
                Array.Copy(typeOptions, options, typeOptions.Length);
                options[options.Length - 1] = "Other/" + currentType.Substring("other:".Length) + " (not indexed)";
                int chosen = EditorGUI.Popup(rect, options.Length - 1, options, style);
                return chosen == options.Length - 1 ? currentType : typeFilterKeys[chosen];
            }

            int chosenIndex = EditorGUI.Popup(rect, current, typeOptions, style);
            return typeFilterKeys[chosenIndex];
        }

        private void DrawIndexSummary()
        {
            Rect row = GUILayoutUtility.GetRect(0f, ActionHeight, GUILayout.ExpandWidth(true));
            var button = new Rect(row.xMax - SearchActionWidth, row.y, SearchActionWidth, row.height);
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

                DrawEllipsizedLabel(new Rect(row.x + 6f, row.y, Mathf.Max(0f, button.x - SearchControlGap - row.x - 6f),
                    row.height), summary, summary, rowDirectoryStyle);
                if (ResDbService.IsBusy)
                {
                    using (new EditorGUI.DisabledScope(ResDbService.IsCancelling))
                    {
                        if (DrawSearchAction(button, ResDbService.IsCancelling ? "Cancelling…" : "Cancel"))
                        {
                            QueueAction(ResDbService.CancelBuild);
                        }
                    }
                }
                else
                {
                    using (new EditorGUI.DisabledScope(!ResDbService.IsConfigured))
                    {
                        if (DrawSearchAction(button, indexInfo == null ? "Build Index" : "Rebuild Index",
                                ResDbService.IsConfigured && (indexInfo == null ||
                                    (ResDbService.NeedsRebuild && !ResDbService.IsIncrementalPending))))
                        {
                            QueueAction(ResDbService.StartBuild);
                        }
                    }
                }
            }
            if (!ResDbService.ScannerAvailable)
                EditorGUILayout.HelpBox("The scanner runtime is unavailable. Existing compatible index data remains readable, but cannot be updated. Restore the matching package runtime and retry Build/Rebuild.", MessageType.Warning);
        }

        private bool DrawSearchAction(Rect rect, string label, bool emphasized = false)
        {
            DrawSearchControlBackground(rect, emphasized: emphasized);
            return GUI.Button(rect, label, searchButtonStyle);
        }

        private static void DrawSearchControlBackground(Rect rect, bool input = false,
            bool focused = false, bool emphasized = false)
        {
            if (Event.current.type != EventType.Repaint || rect.width < 2f) return;
            bool dark = EditorGUIUtility.isProSkin;
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            Color border = focused ? new Color32(85, 137, 185, 255)
                : dark ? new Color32(40, 40, 40, 255) : new Color32(150, 150, 150, 255);
            Color fill = emphasized && GUI.enabled
                ? (dark ? new Color32(56, 84, 109, 255) : new Color32(174, 206, 234, 255))
                : dark ? new Color32(57, 57, 57, 255) : new Color32(214, 214, 214, 255);
            if (input)
                fill = dark ? new Color32(42, 42, 42, 255) : new Color32(239, 239, 239, 255);
            else if (hover)
                fill = Color.Lerp(fill, Color.white, 0.10f);
            EditorGUI.DrawRect(rect, border);
            EditorGUI.DrawRect(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f), fill);
        }

        private void DrawBuildProgress()
        {
            using (new EditorGUILayout.VerticalScope(sectionStyle))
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
                float available = Mathf.Max(0f, position.width - 2f * BodyGutter - 12f);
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
            using (var results = new EditorGUILayout.VerticalScope(windowBandStyle, GUILayout.ExpandHeight(true)))
            {
                DrawWindowSurface(results.rect);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("Search Results", sectionTitleStyle);
                    GUILayout.FlexibleSpace();
                    if (hasSearched)
                    {
                        GUILayout.Label($"{searchTotal:N0}", EditorStyles.miniLabel);
                    }
                }

                GUILayout.Space(2f);
                DrawSearchTable();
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
            using (var details = new EditorGUILayout.VerticalScope(windowBandStyle, GUILayout.ExpandHeight(true)))
            {
                DrawWindowSurface(details.rect);
                if (inspector == null)
                {
                    GUILayout.Label("Asset Relations", sectionTitleStyle);
                    GUILayout.Label("Choose a search result to inspect its relations.", EditorStyles.wordWrappedMiniLabel);
                    GUILayout.FlexibleSpace();
                }
                else
                {
                    DrawAssetHeader(narrow);
                    GUILayout.Space(4f);
                    DrawRelationFilters();
                    DrawRelationList(narrow);
                }
                DrawResourcesDiagnostics();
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
                EditorGUILayout.LabelField(new GUIContent(name, asset.Path), sectionTitleStyle, GUILayout.ExpandWidth(true));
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
                Rect typeRect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight,
                    GUILayout.Width(SearchTypeWidth));
                string type = DrawTypePopup(typeRect, inspector.Type, EditorStyles.popup);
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

                Rect row = GUILayoutUtility.GetRect(0f, AssetRowHeight, GUILayout.ExpandWidth(true));
                if (DrawAssetRow(row, asset, selected, narrow, relatedResults, index, true))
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
            Rect row, ResDbAsset asset, bool selected, bool openOnSingleClick,
            IReadOnlyList<ResDbAsset> list, int index, bool relation)
        {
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
                            MoveRowFocus(list[next].Guid, relation, row.y + (next - index) * (row.height + AssetRowSpacing));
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
            GUI.Label(typeRect, new GUIContent(asset.Type ?? "Unknown", asset.Type),
                searchRow ? searchTextStyle : rowDirectoryStyle);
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

        private void EnsureWindowStyles()
        {
            // A window restored from an older assembly may have only the old styles.
            if (sectionStyle != null && searchSortStyle != null)
            {
                return;
            }

            rowNameStyle = new GUIStyle(EditorStyles.boldLabel) { clipping = TextClipping.Clip };
            rowDirectoryStyle = new GUIStyle(EditorStyles.miniLabel) { clipping = TextClipping.Clip };
            sectionStyle = new GUIStyle(EditorStyles.helpBox) { padding = new RectOffset(8, 8, 6, 7) };
            windowBandStyle = new GUIStyle { padding = new RectOffset(BodyGutter, BodyGutter, 6, 6) };
            bodyInsetsStyle = new GUIStyle { padding = new RectOffset(BodyGutter, BodyGutter, 8, 8) };
            navigationStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, fixedHeight = 0f, fontSize = 12 };
            packageButtonStyle = new GUIStyle(EditorStyles.toolbarDropDown) { fixedHeight = 0f, imagePosition = ImagePosition.ImageLeft };
            sectionTitleStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 12, clipping = TextClipping.Clip };
            mcpStatusStyle = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
            searchInputStyle = new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip,
                padding = new RectOffset(6, 18, 0, 0)
            };
            searchButtonStyle = new GUIStyle(searchInputStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(0, 0, 0, 0)
            };
            InitializeSearchStyles();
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

        private static void DrawHorizontalDivider()
        {
            Rect divider = GUILayoutUtility.GetRect(0f, 1f, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
            {
                Color color = EditorGUIUtility.isProSkin
                    ? new Color(1f, 1f, 1f, 0.14f)
                    : new Color(0f, 0f, 0f, 0.22f);
                EditorGUI.DrawRect(divider, color);
            }
        }

        private static void DrawWindowSurface(Rect rect, bool band = false)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            Color tint = EditorGUIUtility.isProSkin
                ? new Color(1f, 1f, 1f, band ? 0.035f : 0.065f)
                : new Color(0f, 0f, 0f, band ? 0.05f : 0.075f);
            EditorGUI.DrawRect(rect, tint);
        }

        private void DrawMcpFooter()
        {
            DrawHorizontalDivider();
            using (var footer = new EditorGUILayout.VerticalScope(windowBandStyle))
            {
                DrawWindowSurface(footer.rect, band: true);
                using (new EditorGUILayout.HorizontalScope())
                {
                    showMcpDiagnostics = EditorGUILayout.Foldout(showMcpDiagnostics, "MCP diagnostics", true);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Unity Console", EditorStyles.miniButton, GUILayout.Width(98f)))
                        QueueAction(() => EditorApplication.ExecuteMenuItem("Window/General/Console"));
                }

                if (!showMcpDiagnostics)
                    return;

                if (ResDbMcpEditorService.Endpoint == null)
                    GUILayout.Label("No active service instance.", EditorStyles.miniLabel);
                else
                {
                    EditorGUILayout.TextField("Service instance", ResDbMcpEditorService.InstanceId);
                    EditorGUILayout.LabelField("Protocol sessions", ResDbMcpEditorService.SessionCount.ToString());
                }
            }
        }

        private void DrawResourcesFooter()
        {
            DrawHorizontalDivider();
            using (var footer = new EditorGUILayout.VerticalScope(windowBandStyle))
            {
                DrawWindowSurface(footer.rect, band: true);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(indexInfo == null ? "No committed index" :
                        $"{indexInfo.AssetCount:N0} assets  ·  {indexInfo.DependencyCount:N0} relations", EditorStyles.miniLabel);
                    GUILayout.FlexibleSpace();
                    Rect anchor = GUILayoutUtility.GetRect(new GUIContent("Index details"), EditorStyles.miniButton);
                    if (GUI.Button(anchor, "Index details", EditorStyles.miniButton))
                    {
                        PopupWindow.Show(anchor, new IndexDetailsPopup(this));
                        GUIUtility.ExitGUI();
                    }
                }
            }
        }

        private void DrawResourcesDiagnostics()
        {
            DrawHorizontalDivider();
            string summary = diagnostics.SampleSummaryText;
            string label = string.IsNullOrEmpty(summary) ? "Diagnostic samples" : "Diagnostic samples  ·  " + summary;
            showResourcesDiagnostics = EditorGUILayout.Foldout(showResourcesDiagnostics,
                new GUIContent(label, diagnostics.SummaryText), true);
            if (!showResourcesDiagnostics)
                return;

            float height = Mathf.Clamp(position.height * 0.24f, 75f, 180f);
            resourcesDiagnosticsScroll = EditorGUILayout.BeginScrollView(resourcesDiagnosticsScroll,
                GUIStyle.none, GUI.skin.verticalScrollbar, GUILayout.MaxHeight(height), GUILayout.ExpandHeight(false));
            try
            {
                DrawDiagnosticLogActions(ResDbService.DiagnosticLogPath ?? diagnostics.LogPath, "Reveal Diagnostic Log", "Copy log path");
                string stderr = ResDbService.DiagnosticStderrPath;
                if (!string.IsNullOrEmpty(stderr) && File.Exists(stderr))
                    DrawDiagnosticLogActions(stderr, "Reveal Scanner Stderr", "Copy stderr path");
                diagnostics.DrawSummary(GetInspectorContentWidth() - 20f, ref resourcesDiagnosticsScroll);
            }
            finally { EditorGUILayout.EndScrollView(); }
        }

        private void DrawDiagnosticLogActions(string path, string revealLabel, string copyLabel)
        {
            if (string.IsNullOrEmpty(path))
                return;

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(revealLabel, EditorStyles.miniButton, GUILayout.Width(140f)))
                    QueueAction(() => EditorUtility.RevealInFinder(path));
                if (GUILayout.Button(new GUIContent(copyLabel, path), EditorStyles.miniButton, GUILayout.Width(105f)))
                    EditorGUIUtility.systemCopyBuffer = path;
                GUILayout.FlexibleSpace();
            }
        }

        private sealed class IndexDetailsPopup : PopupWindowContent
        {
            private readonly ResDbWindow window;
            private Vector2 scroll;

            public IndexDetailsPopup(ResDbWindow window)
            {
                this.window = window;
            }

            public override Vector2 GetWindowSize() => new Vector2(380f, 190f);

            public override void OnGUI(Rect rect)
            {
                if (window == null)
                    return;

                using (new EditorGUILayout.VerticalScope(window.windowBandStyle))
                {
                    GUILayout.Label("Index details", EditorStyles.boldLabel);
                    scroll = EditorGUILayout.BeginScrollView(scroll);
                    window.DrawIndexDetails();
                    EditorGUILayout.EndScrollView();
                }
            }
        }

        private void DrawIndexDetails()
        {
            if (indexInfo != null)
            {
                GUILayout.Label($"{indexInfo.AssetCount:N0} assets · {indexInfo.DependencyCount:N0} relations",
                    EditorStyles.miniLabel);
                GUILayout.Label("Index updated (UTC) " + (indexInfo.UpdatedUtc ?? "Unknown"),
                    EditorStyles.wordWrappedMiniLabel);
            }
            else
            {
                GUILayout.Label("No committed index.", EditorStyles.miniLabel);
            }

            if (!ResDbService.IsBusy && ResDbService.Elapsed > TimeSpan.Zero)
                GUILayout.Label("Last run " + FormatElapsed(ResDbService.Elapsed), EditorStyles.miniLabel);

            DrawPhaseTimings();
        }

        private float GetInspectorContentWidth()
        {
            float available = Mathf.Max(0f, position.width - 2f * BodyGutter - 12f);
            float left = Mathf.Clamp(available * resultsWidthRatio, Mathf.Min(320f, available * 0.48f), Mathf.Max(0f, available - 330f));
            return Mathf.Max(180f, available - left - 30f);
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
