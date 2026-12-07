using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.ResDb
{
    internal enum ResDbProjectCountMode
    {
        Off,
        Refs,
        Deps
    }

    [FilePath("Library/ricewithoutice/ResDB/WindowState/project-list.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class ResDbProjectListSettings : ScriptableSingleton<ResDbProjectListSettings>
    {
        private static readonly Color DefaultLowColor = new Color32(36, 123, 104, 255);
        private static readonly Color DefaultHighColor = new Color32(187, 80, 87, 255);

        [SerializeField] private ResDbProjectCountMode mode = ResDbProjectCountMode.Refs;
        [SerializeField] private Color lowColor = DefaultLowColor;
        [SerializeField] private Color highColor = DefaultHighColor;

        internal static ResDbProjectCountMode Mode => instance.mode;
        internal static Color LowColor => instance.lowColor;
        internal static Color HighColor => instance.highColor;

        internal static void SetMode(ResDbProjectCountMode value)
        {
            if (value == Mode) return;
            instance.mode = value;
            instance.Save(true);
            ResDbProjectListCounts.Refresh();
        }

        internal static void SetColors(Color low, Color high)
        {
            if (low.Equals(LowColor) && high.Equals(HighColor)) return;
            instance.lowColor = low;
            instance.highColor = high;
            instance.Save(true);
            EditorApplication.RepaintProjectWindow();
        }

        internal static void ResetColors() => SetColors(DefaultLowColor, DefaultHighColor);
    }

    internal static class ResDbProjectCountIndicator
    {
        internal const int Width = 34;
        internal const int SpaceBeforeIcon = 4;
        private const int MaxCount = 99;
        private const float DotDiameter = 5f;
        private const float TextOffset = DotDiameter + 3f;
        private static readonly GUIContent Content = new GUIContent();
        private static GUIStyle labelStyle;

        internal static Rect GetRect(Rect row)
        {
            return new Rect(row.x, row.y, Width, row.height);
        }

        internal static Color GetDotColor(int count)
        {
            return Color.Lerp(ResDbProjectListSettings.LowColor, ResDbProjectListSettings.HighColor,
                Mathf.Clamp01(count / (float)MaxCount));
        }

        internal static void Draw(Rect rect, int count, bool incoming)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(EditorStyles.label)
                {
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(),
                    clipping = TextClipping.Clip,
                    contentOffset = Vector2.zero
                };
                labelStyle.normal.textColor = Color.white;
            }

            string exact = count.ToString(CultureInfo.InvariantCulture);
            Content.text = count >= MaxCount ? "99+" : exact;
            Content.tooltip = (incoming ? "Refs: " : "Deps: ") + exact;
            Color previousColor = GUI.color;
            Color previousContentColor = GUI.contentColor;
            try
            {
                GUI.color = Color.white;
                GUI.contentColor = Color.white;
                Color dotColor = GetDotColor(count);
                if (dotColor.a > 0f)
                {
                    var dot = new Rect(rect.x, rect.center.y - DotDiameter * 0.5f, DotDiameter, DotDiameter);
                    GUI.DrawTexture(dot, Texture2D.whiteTexture, ScaleMode.StretchToFill, true,
                        0f, dotColor, 0f, DotDiameter * 0.5f);
                }
                var text = new Rect(rect.x + TextOffset, rect.y, rect.width - TextOffset, rect.height);
                GUI.Label(text, Content, labelStyle);
            }
            finally
            {
                GUI.contentColor = previousContentColor;
                GUI.color = previousColor;
            }
        }
    }

    [InitializeOnLoad]
    internal static class ResDbProjectListCounts
    {
        private const int BatchSize = 128;
        private const int CacheLimit = 8192;
        private const int ListRowHeight = 16;
        private const int GutterWidth = 1 + ResDbProjectCountIndicator.Width + ResDbProjectCountIndicator.SpaceBeforeIcon;
        private static readonly Dictionary<string, ResDbAsset> Counts = new Dictionary<string, ResDbAsset>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> Pending = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<int, ProjectGui> Windows = new Dictionary<int, ProjectGui>();
        private static readonly List<int> ClosedWindows = new List<int>();
        private static readonly ProjectLayout Layout = new ProjectLayout();
        private static int revision = -1;
        private static bool indexAvailable;
        private static bool loadQueued;
        private static double nextWindowScan;
        private static ProjectGui activeList;

        static ResDbProjectListCounts()
        {
            revision = ResDbService.IndexRevision;
            indexAvailable = ResDbService.HasCommittedIndex;
            EditorApplication.delayCall += Refresh;
            ResDbService.Changed += OnServiceChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Shutdown;
            EditorApplication.quitting += Shutdown;
        }

        internal static void Refresh()
        {
            StopDrawing();
            if (Layout.Available && indexAvailable && ResDbProjectListSettings.Mode != ResDbProjectCountMode.Off)
            {
                EditorApplication.projectWindowItemOnGUI += DrawListItem;
                EditorApplication.update += ScanWindows;
                nextWindowScan = 0;
                ScanWindows();
            }
            EditorApplication.RepaintProjectWindow();
        }

        private static void OnServiceChanged()
        {
            bool available = ResDbService.HasCommittedIndex;
            if (revision == ResDbService.IndexRevision && indexAvailable == available) return;

            bool availabilityChanged = indexAvailable != available;
            revision = ResDbService.IndexRevision;
            indexAvailable = available;
            Counts.Clear();
            Pending.Clear();
            if (availabilityChanged || !available) Refresh();
            else EditorApplication.RepaintProjectWindow();
        }

        private static void StopDrawing()
        {
            EditorApplication.update -= ScanWindows;
            EditorApplication.projectWindowItemOnGUI -= DrawListItem;
            EditorApplication.delayCall -= LoadCounts;
            loadQueued = false;
            Pending.Clear();
            foreach (ProjectGui binding in Windows.Values) binding.Restore();
            Windows.Clear();
        }

        private static void Shutdown()
        {
            ResDbService.Changed -= OnServiceChanged;
            EditorApplication.delayCall -= Refresh;
            StopDrawing();
        }

        private static void ScanWindows()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now < nextWindowScan) return;
            nextWindowScan = now + 0.5;

            foreach (var entry in Windows)
            {
                if (!entry.Value.IsAttached)
                {
                    entry.Value.Restore();
                    ClosedWindows.Add(entry.Key);
                }
            }
            foreach (int id in ClosedWindows) Windows.Remove(id);
            ClosedWindows.Clear();

            foreach (var window in Resources.FindObjectsOfTypeAll(Layout.Browser))
            {
                int id = window.GetInstanceID();
                if (Windows.ContainsKey(id)) continue;
                var browser = (EditorWindow)window;
                object host = Layout.Parent.GetValue(browser);
                if (!(host is UnityEngine.Object hostObject) || !hostObject) continue;
                if (!(Layout.OnGui.GetValue(host) is Delegate original) || !ReferenceEquals(original.Target, browser) ||
                    original.Method.Name != "OnGUI") continue;

                var binding = new ProjectGui(browser, hostObject, original);
                Windows.Add(id, binding);
                browser.Repaint();
            }
        }

        private static void DrawListItem(string guid, Rect row)
        {
            // The right-hand list uses the foldout's right edge for main items.
            // Sub-assets use Unity's separately indented rectangle, even when they share the main GUID.
            if (activeList == null || row.height != ListRowHeight ||
                !Mathf.Approximately(row.x, activeList.MainItemX)) return;
            DrawCount(guid, new Rect(row.x + activeList.LabelMargin + 1f, row.y, GutterWidth, row.height));
        }

        private static void DrawCount(string guid, Rect gutter)
        {
            var current = Event.current;
            if (string.IsNullOrEmpty(guid) || (current.type != EventType.Repaint &&
                (current.type != EventType.MouseDown || current.button != 0))) return;

            if (!Counts.TryGetValue(guid, out ResDbAsset asset))
            {
                if (current.type == EventType.Repaint && Pending.Add(guid) && !loadQueued)
                {
                    loadQueued = true;
                    EditorApplication.delayCall += LoadCounts;
                }
                return;
            }
            if (asset == null) return;

            ResDbProjectCountMode mode = ResDbProjectListSettings.Mode;
            bool incoming = mode == ResDbProjectCountMode.Refs;
            int count = incoming ? asset.ReferencedByCount : asset.DirectDependencyCount;
            Rect rect = ResDbProjectCountIndicator.GetRect(gutter);
            if (current.type == EventType.Repaint)
            {
                ResDbProjectCountIndicator.Draw(rect, count, incoming);
                EditorGUIUtility.AddCursorRect(rect, MouseCursor.Link);
            }
            else if (rect.Contains(current.mousePosition))
            {
                // Consume the press before Project Browser handles row selection and drag.
                current.Use();
                EditorApplication.delayCall += () => ResDbWindow.OpenProjectAsset(guid, incoming);
            }
        }

        private static void LoadCounts()
        {
            loadQueued = false;
            if (!indexAvailable || Pending.Count == 0) return;

            if (Counts.Count >= CacheLimit) Counts.Clear();
            var query = new List<string>(BatchSize);
            var read = new List<string>(BatchSize);
            foreach (string guid in Pending)
            {
                read.Add(guid);
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) && !AssetDatabase.IsValidFolder(path))
                    query.Add(guid);
                if (read.Count == BatchSize) break;
            }
            foreach (string guid in read)
            {
                Pending.Remove(guid);
                Counts[guid] = null;
            }

            try
            {
                if (query.Count > 0)
                {
                    foreach (ResDbAsset asset in ResDbService.Store.GetProjectListCounts(query))
                        Counts[asset.Guid] = asset;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("ResDB could not read Project list counts. " + exception.Message);
            }

            if (Pending.Count > 0)
            {
                loadQueued = true;
                EditorApplication.delayCall += LoadCounts;
            }
            EditorApplication.RepaintProjectWindow();
        }

        // Unity 2022.3 provides an overlay callback, but its native layout owns the icon and foldout.
        // Reserve space while this Project Browser draws and restore its layout before returning.
        private sealed class ProjectGui
        {
            private readonly EditorWindow browser;
            private readonly UnityEngine.Object host;
            private readonly Delegate original;
            private readonly Delegate wrapper;
            private readonly Action drawNative;
            private Action<int, Rect> treeCallback;

            internal float MainItemX { get; private set; }
            internal int LabelMargin { get; private set; }

            internal ProjectGui(EditorWindow browser, UnityEngine.Object host, Delegate original)
            {
                this.browser = browser;
                this.host = host;
                this.original = original;
                drawNative = (Action)Delegate.CreateDelegate(typeof(Action), browser, original.Method);
                wrapper = Delegate.CreateDelegate(original.GetType(), this, nameof(Draw));
                Layout.OnGui.SetValue(host, wrapper);
            }

            internal bool IsAttached => browser && host && ReferenceEquals(Layout.Parent.GetValue(browser), host)
                && ReferenceEquals(Layout.OnGui.GetValue(host), wrapper);

            internal void Restore()
            {
                if (host && ReferenceEquals(Layout.OnGui.GetValue(host), wrapper))
                    Layout.OnGui.SetValue(host, original);
            }

            public void Draw()
            {
                object search = Layout.Search.GetValue(browser);
                if (search == null || (bool)Layout.IsSearching.Invoke(search, null))
                {
                    drawNative();
                    return;
                }

                if (Convert.ToInt32(Layout.Mode.GetValue(browser)) == 0)
                    DrawTree();
                else
                    DrawList();
            }

            private void DrawList()
            {
                object list = Layout.List.GetValue(browser);
                if (list == null || (int)Layout.GridSize.GetValue(list) != ListRowHeight)
                {
                    drawNative();
                    return;
                }

                var label = (GUIStyle)Layout.ListLabel.GetValue(null);
                var foldout = (GUIStyle)Layout.ListFoldout.GetValue(null);
                LabelMargin = label.margin.left;
                MainItemX = foldout.margin.left + foldout.padding.left;
                ProjectGui previous = activeList;
                try
                {
                    label.margin.left = LabelMargin + GutterWidth;
                    activeList = this;
                    drawNative();
                }
                finally
                {
                    label.margin.left = LabelMargin;
                    activeList = previous;
                }
            }

            private void DrawTree()
            {
                object tree = Layout.Tree.GetValue(browser);
                object gui = tree == null ? null : Layout.TreeGui.GetValue(tree);
                if (gui == null)
                {
                    drawNative();
                    return;
                }

                float spacing = (float)Layout.TreeSpacing.GetValue(gui);
                treeCallback = (Action<int, Rect>)Layout.TreeRow.GetValue(tree);
                try
                {
                    Layout.TreeSpacing.SetValue(gui, spacing + GutterWidth);
                    Layout.TreeRow.SetValue(tree, (Action<int, Rect>)DrawTreeItem);
                    drawNative();
                }
                finally
                {
                    Layout.TreeRow.SetValue(tree, treeCallback);
                    Layout.TreeSpacing.SetValue(gui, spacing);
                    treeCallback = null;
                }
            }

            private void DrawTreeItem(int instanceId, Rect row)
            {
                treeCallback?.Invoke(instanceId, row);
                if (AssetDatabase.IsMainAsset(instanceId))
                {
                    string path = AssetDatabase.GetAssetPath(instanceId);
                    if (path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                        DrawCount(AssetDatabase.AssetPathToGUID(path), row);
                }
            }
        }

        private sealed class ProjectLayout
        {
            private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            private static readonly Assembly EditorAssembly = typeof(EditorWindow).Assembly;
            internal readonly Type Browser = EditorAssembly.GetType("UnityEditor.ProjectBrowser");
            internal readonly FieldInfo Parent = typeof(EditorWindow).GetField("m_Parent", Instance);
            internal readonly FieldInfo OnGui = EditorAssembly.GetType("UnityEditor.HostView")?.GetField("m_OnGUI", Instance);
            internal readonly FieldInfo Search;
            internal readonly MethodInfo IsSearching;
            internal readonly FieldInfo Mode;
            internal readonly FieldInfo List;
            internal readonly PropertyInfo GridSize;
            internal readonly FieldInfo ListLabel;
            internal readonly FieldInfo ListFoldout;
            internal readonly FieldInfo Tree;
            internal readonly PropertyInfo TreeGui;
            internal readonly PropertyInfo TreeRow;
            internal readonly PropertyInfo TreeSpacing;

            internal ProjectLayout()
            {
                Search = Browser?.GetField("m_SearchFilter", Instance);
                IsSearching = Search?.FieldType.GetMethod("IsSearching", Instance);
                Mode = Browser?.GetField("m_ViewMode", Instance);
                List = Browser?.GetField("m_ListArea", Instance);
                GridSize = List?.FieldType.GetProperty("gridSize", Instance);
                Type styles = List?.FieldType.GetNestedType("Styles", BindingFlags.NonPublic);
                ListLabel = styles?.GetField("resultsLabel");
                ListFoldout = styles?.GetField("groupFoldout");
                Tree = Browser?.GetField("m_AssetTree", Instance);
                TreeGui = Tree?.FieldType.GetProperty("gui", Instance);
                TreeRow = Tree?.FieldType.GetProperty("onGUIRowCallback", Instance);
                TreeSpacing = EditorAssembly.GetType("UnityEditor.IMGUI.Controls.TreeViewGUI")
                    ?.GetProperty("extraSpaceBeforeIconAndLabel", Instance);
            }

            internal bool Available => Browser != null && Parent != null && OnGui != null && Search != null &&
                IsSearching != null && Mode != null && List != null && GridSize != null && ListLabel != null &&
                ListFoldout != null && Tree != null && TreeGui != null && TreeRow != null && TreeSpacing != null;
        }
    }
}
