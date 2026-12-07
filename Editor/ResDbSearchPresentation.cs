using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.ResDb
{
    internal sealed partial class ResDbWindow
    {
        private const float SearchHeaderHeight = 23f;
        private const float SearchColumnPadding = 4f;
        private const float SearchSortSlotWidth = 16f;
        [NonSerialized] private GUIStyle searchTextStyle;
        [NonSerialized] private GUIStyle searchNumberStyle;
        [NonSerialized] private GUIStyle searchTextHeaderStyle;
        [NonSerialized] private GUIStyle searchNumberHeaderStyle;
        [NonSerialized] private GUIStyle searchSortStyle;

        private void InitializeSearchStyles()
        {
            searchTextStyle = new GUIStyle(rowDirectoryStyle)
            {
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset((int)SearchColumnPadding, (int)SearchColumnPadding, 0, 0)
            };
            searchNumberStyle = new GUIStyle(searchTextStyle) { alignment = TextAnchor.MiddleRight };
            searchTextHeaderStyle = new GUIStyle(EditorStyles.toolbarButton)
            {
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset((int)SearchColumnPadding, (int)SearchSortSlotWidth, 0, 0)
            };
            searchNumberHeaderStyle = new GUIStyle(searchTextHeaderStyle)
            {
                alignment = TextAnchor.MiddleRight,
                padding = new RectOffset((int)SearchSortSlotWidth, (int)SearchColumnPadding, 0, 0)
            };
            searchSortStyle = new GUIStyle(searchTextStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset()
            };
        }

        private static float GetSearchContentWidth(Rect viewport, float contentHeight, GUIStyle scrollbar)
        {
            // Match the space reserved inside GUI.BeginScrollView when content overflows.
            float scrollbarSpace = contentHeight > viewport.height ? scrollbar.fixedWidth + scrollbar.margin.left : 0f;
            return Mathf.Max(0f, viewport.width - scrollbarSpace);
        }

        private void DrawSearchTable()
        {
            Rect table = GUILayoutUtility.GetRect(0f, SearchHeaderHeight,
                GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            var viewport = new Rect(table.x, table.y + SearchHeaderHeight,
                table.width, Mathf.Max(0f, table.height - SearchHeaderHeight));
            float rowStride = AssetRowHeight + AssetRowSpacing;
            GUIContent emptyMessage = searchResults.Count == 0 ? new GUIContent(indexInfo == null
                ? "Build the index to search." : hasSearched ? "No matching resources." : "Search by asset name or path.") : null;
            float contentHeight = emptyMessage != null
                ? EditorStyles.wordWrappedMiniLabel.CalcHeight(emptyMessage, viewport.width)
                : searchResults.Count * rowStride - AssetRowSpacing;
            GUIStyle scrollbar = GUI.skin.verticalScrollbar;
            float contentWidth = GetSearchContentWidth(viewport, contentHeight, scrollbar);
            DrawSearchColumns(new Rect(table.x, table.y, contentWidth, SearchHeaderHeight));

            searchScroll.x = 0f;
            var content = new Rect(0f, 0f, contentWidth, contentHeight);
            using (var scroll = new GUI.ScrollViewScope(viewport, searchScroll, content, GUIStyle.none, scrollbar))
            {
                searchScroll = scroll.scrollPosition;
                if (emptyMessage != null)
                {
                    GUI.Label(content, emptyMessage, EditorStyles.wordWrappedMiniLabel);
                }

                for (int index = 0; index < searchResults.Count; index++)
                {
                    ResDbAsset asset = searchResults[index];
                    bool selected = string.Equals(searchSelectedGuid, asset.Guid, StringComparison.OrdinalIgnoreCase);
                    var row = new Rect(0f, index * rowStride, contentWidth, AssetRowHeight);
                    if (DrawAssetRow(row, asset, selected, true, searchResults, index, false))
                        QueueAction(() => OpenSearchResult(asset));
                }
            }
        }

        private static void GetSearchColumns(Rect row, out Rect name, out Rect type, out Rect deps, out Rect refs)
        {
            const float numberWidth = 56f;
            const float typeWidth = 62f;
            float right = row.xMax - 7f;
            refs = new Rect(right - numberWidth, row.y, numberWidth, row.height);
            deps = new Rect(refs.x - numberWidth - 3f, row.y, numberWidth, row.height);
            type = new Rect(deps.x - typeWidth - 3f, row.y, typeWidth, row.height);
            name = new Rect(row.x + 7f, row.y, Mathf.Max(0f, type.x - row.x - 14f), row.height);
        }

        private void DrawSearchColumns(Rect row)
        {
            GetSearchColumns(row, out Rect name, out Rect type, out Rect deps, out Rect refs);
            DrawSearchColumn(name, "Name", ResDbSearchSort.Name, "Sort all matching resources by name.");
            DrawSearchColumn(type, "Type", ResDbSearchSort.Type, "Sort by stored resource extension.");
            DrawSearchColumn(deps, "Deps", ResDbSearchSort.DirectDependencies,
                "Number of direct dependency resources. Sort all matches before paging.", numeric: true);
            DrawSearchColumn(refs, "Refs", ResDbSearchSort.ReferencedBy,
                "Number of resources in the current index that directly reference this asset. Unaffected by relation filters.", numeric: true);
        }

        private void DrawSearchColumn(Rect rect, string label, ResDbSearchSort sort, string tooltip, bool numeric = false)
        {
            bool selected = searchSort == sort;
            GUIStyle style = numeric ? searchNumberHeaderStyle : searchTextHeaderStyle;
            if (GUI.Toggle(rect, selected, new GUIContent(label, tooltip), style) != selected)
                QueueAction(() => SetSearchSort(sort));
            if (selected && Event.current.type == EventType.Repaint)
            {
                float markerX = numeric ? rect.x : rect.xMax - SearchSortSlotWidth;
                GUI.Label(new Rect(markerX, rect.y, SearchSortSlotWidth, rect.height),
                    searchDescending ? "▼" : "▲", searchSortStyle);
            }
        }

        private void SetSearchSort(ResDbSearchSort sort)
        {
            searchDescending = searchSort == sort ? !searchDescending :
                sort == ResDbSearchSort.DirectDependencies || sort == ResDbSearchSort.ReferencedBy;
            searchSort = sort;
            searchPage = 0;
            searchScroll = Vector2.zero;
            keyboardTargetGuid = null;
            GUIUtility.keyboardControl = 0;
            if (hasSearched) LoadSearchPage();
        }

        private void DrawSearchCounts(ResDbAsset asset, Rect deps, Rect refs)
        {
            GUI.Label(deps, new GUIContent(asset.DirectDependencyCount.ToString("N0"), "Direct dependency resources"), searchNumberStyle);
            GUI.Label(refs, new GUIContent(asset.ReferencedByCount.ToString("N0"), "Direct referrers in the current index"), searchNumberStyle);
        }

        private static void DrawQueryTiming(int total, string unit, double? milliseconds, int pageRows, string scope)
        {
            string time = milliseconds.HasValue
                ? milliseconds.Value.ToString("F2", CultureInfo.InvariantCulture) + " ms" : "—";
            string label = $"{total:N0} {unit} · Query {time}";
            string tooltip = scope + $"\nCurrent page: {pageRows:N0} rows. Last query only; SQLite/OS caches affect timing.";
            GUILayout.Label(new GUIContent(label, tooltip), EditorStyles.miniLabel);
        }

        private void DrawResultsSplitter(float available, float leftWidth)
        {
            Rect rect = GUILayoutUtility.GetRect(5f, 5f, GUILayout.ExpandHeight(true));
            if (Event.current.type == EventType.Repaint)
            {
                Color divider = EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.12f) : new Color(0f, 0f, 0f, 0.18f);
                EditorGUI.DrawRect(new Rect(rect.center.x, rect.y + 4f, 1f, Mathf.Max(0f, rect.height - 8f)), divider);
            }
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeHorizontal);
            int control = GUIUtility.GetControlID(FocusType.Passive, rect);
            Event current = Event.current;
            switch (current.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (current.button == 0 && rect.Contains(current.mousePosition))
                    {
                        GUIUtility.hotControl = control;
                        current.Use();
                    }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == control)
                    {
                        resultsWidthRatio = Mathf.Clamp((leftWidth + current.delta.x) / Mathf.Max(1f, available), 0.3f, 0.7f);
                        current.Use();
                        Repaint();
                    }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == control)
                    {
                        GUIUtility.hotControl = 0;
                        current.Use();
                    }
                    break;
            }
        }
    }
}
