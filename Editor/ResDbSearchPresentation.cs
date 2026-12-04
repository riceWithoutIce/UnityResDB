using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.ResDb
{
    internal sealed partial class ResDbWindow
    {
        private GUIStyle searchNumberStyle;

        private static void GetSearchColumns(Rect row, out Rect name, out Rect type, out Rect deps, out Rect refs)
        {
            const float numberWidth = 46f;
            const float typeWidth = 47f;
            float right = row.xMax - 7f;
            refs = new Rect(right - numberWidth, row.y, numberWidth, row.height);
            deps = new Rect(refs.x - numberWidth - 3f, row.y, numberWidth, row.height);
            type = new Rect(deps.x - typeWidth - 3f, row.y, typeWidth, row.height);
            name = new Rect(row.x + 7f, row.y, Mathf.Max(0f, type.x - row.x - 14f), row.height);
        }

        private void DrawSearchColumns()
        {
            Rect row = GUILayoutUtility.GetRect(0f, 23f, GUILayout.ExpandWidth(true));
            row.width -= GUI.skin.verticalScrollbar.fixedWidth;
            GetSearchColumns(row, out Rect name, out Rect type, out Rect deps, out Rect refs);
            DrawSearchColumn(name, "Name", ResDbSearchSort.Name, "Sort all matching resources by name.");
            DrawSearchColumn(type, "Type", ResDbSearchSort.Type, "Sort by stored resource extension.");
            DrawSearchColumn(deps, "Deps", ResDbSearchSort.DirectDependencies,
                "Number of direct dependency resources. Sort all matches before paging.");
            DrawSearchColumn(refs, "Refs", ResDbSearchSort.ReferencedBy,
                "Number of resources in the current index that directly reference this asset. Unaffected by relation filters.");
        }

        private void DrawSearchColumn(Rect rect, string label, ResDbSearchSort sort, string tooltip)
        {
            bool selected = searchSort == sort;
            string arrow = selected ? (searchDescending ? " ↓" : " ↑") : string.Empty;
            if (GUI.Toggle(rect, selected, new GUIContent(label + arrow, tooltip), EditorStyles.toolbarButton) != selected)
                QueueAction(() => SetSearchSort(sort));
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
            if (searchNumberStyle == null)
                searchNumberStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleRight };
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
