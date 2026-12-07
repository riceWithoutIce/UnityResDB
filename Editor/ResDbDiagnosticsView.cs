using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.ResDb
{
    /// <summary>Displays the scanner's exact category totals and bounded diagnostic samples.</summary>
    internal sealed class ResDbDiagnosticsView : IDisposable
    {
        private const long MaximumBytes = 2 * 1024 * 1024;
        private const int MaximumCategories = 64;
        private const int MaximumSamplesPerCategory = 250;
        private const int RecordsPerPage = 10;
        private readonly List<Category> categories = new List<Category>();
        private readonly Dictionary<string, List<Record>> byPath = new Dictionary<string, List<Record>>(StringComparer.OrdinalIgnoreCase);
        private readonly ResDbBuiltinResolver resolver;
        private readonly List<Category> previewCategories = new List<Category>();
        private readonly HashSet<string> warningPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private Action repaint;
        private bool previewDirty = true;
        private int builtinSamples;
        private int warningSamples;
        private int pendingSamples;
        private const string ConfirmedBuiltinCode = "EDITOR_CONFIRMED_BUILTIN";
        private string cachedPath;
        private long cachedLength = -1;
        private DateTime cachedWrite;
        private string error;
        private bool available;
        private long total;
        /// <summary>
        /// 控制诊断样例总面板是否展开。
        /// </summary>
        private bool expanded = true;
        /// <summary>
        /// 保存诊断样例滚动区域的位置。
        /// </summary>
        private Vector2 scroll;
        private int selectedCategory;
        private string[] categoryOptions = Array.Empty<string>();
        private GUIStyle pathStyle;
        private GUIStyle messageStyle;

        public string SummaryText => !available ? "Diagnostics unavailable" : total.ToString("N0") + " raw scan records (includes info)";
        public string LogPath => cachedPath;

        internal ResDbDiagnosticsView() : this(new ResDbBuiltinResolver()) { }
        internal ResDbDiagnosticsView(ResDbBuiltinResolver resolver) { this.resolver = resolver; }

        public void Start(Action repaint)
        {
            this.repaint = repaint;
            resolver.Start(OnVerificationChanged);
            previewDirty = true;
        }

        public void Dispose()
        {
            resolver.Dispose();
            repaint = null;
        }

        private void OnVerificationChanged()
        {
            previewDirty = true;
            repaint?.Invoke();
        }

        /// <summary>Build a bounded Editor projection; never rewrite the scanner's records or category totals.</summary>
        public void UpdatePreview()
        {
            if (!previewDirty) return;
            previewDirty = false;
            string selectedCode = selectedCategory < previewCategories.Count ? previewCategories[selectedCategory].Code : null;
            var pages = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (Category previous in previewCategories) pages[previous.Code] = previous.Page;
            previewCategories.Clear();
            warningPaths.Clear();
            builtinSamples = warningSamples = pendingSamples = 0;
            var builtins = new Category { Code = ConfirmedBuiltinCode };
            foreach (Category raw in categories)
            {
                var preview = new Category { Code = raw.Code, Count = raw.Count };
                foreach (Record record in raw.Records)
                {
                    record.Resolution = record.Guid == null ? null : resolver.Get(record.Guid);
                    if (record.Resolution?.State == ResDbBuiltinResolver.ReferenceState.BuiltIn)
                    {
                        builtins.Records.Add(record);
                        builtinSamples++;
                    }
                    else
                    {
                        preview.Records.Add(record);
                        warningPaths.Add(NormalizePath(record.Path));
                        if (record.Resolution?.State == ResDbBuiltinResolver.ReferenceState.Pending) pendingSamples++;
                        else warningSamples++;
                    }
                }
                if (preview.Records.Count > 0 || raw.Records.Count == 0) previewCategories.Add(preview);
            }
            if (builtins.Records.Count > 0) previewCategories.Add(builtins);
            categoryOptions = new string[previewCategories.Count];
            selectedCategory = 0;
            for (int index = 0; index < previewCategories.Count; index++)
            {
                Category category = previewCategories[index];
                if (pages.TryGetValue(category.Code, out int page)) category.Page = page;
                categoryOptions[index] = category.Code == ConfirmedBuiltinCode
                    ? "Unity 内置引用 · " + category.Records.Count + " confirmed samples"
                    : GetLabel(category.Code) + " · raw " + category.Count.ToString("N0");
                if (category.Code == selectedCode) selectedCategory = index;
            }
        }

        public void Refresh(string logPath)
        {
            try
            {
                if (string.IsNullOrEmpty(logPath))
                {
                    if (cachedPath != null || available) Reset(null);
                    return;
                }

                var file = new FileInfo(logPath);
                if (!file.Exists)
                {
                    Reset(logPath);
                    error = "Diagnostic log is not available for this session.";
                    return;
                }

                if (string.Equals(cachedPath, logPath, StringComparison.OrdinalIgnoreCase) &&
                    cachedLength == file.Length && cachedWrite == file.LastWriteTimeUtc) return;

                Reset(logPath);
                cachedLength = file.Length;
                cachedWrite = file.LastWriteTimeUtc;
                if (file.Length > MaximumBytes)
                {
                    error = "Diagnostic log exceeds the 2 MiB preview limit. Open the log to inspect it.";
                    return;
                }

                using (var stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var reader = new StreamReader(stream))
                {
                    int lines = 0;
                    while (!reader.EndOfStream && lines++ < MaximumCategories * (MaximumSamplesPerCategory + 1))
                    {
                        string line = reader.ReadLine();
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        string[] fields = line.Split(new[] { '\t' }, 3);
                        if (fields.Length == 2)
                        {
                            int separator = fields[1].IndexOf(' ');
                            string number = separator < 0 ? fields[1] : fields[1].Substring(0, separator);
                            if (!long.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out long count) || count < 0)
                                throw new InvalidDataException("Unrecognized diagnostic count header.");
                            Category category = GetCategory(fields[0]);
                            category.Count = count;
                            category.HasTotal = true;
                        }
                        else if (fields.Length == 3)
                        {
                            Category category = GetCategory(fields[0]);
                            if (category.Records.Count >= MaximumSamplesPerCategory) continue;
                            var record = new Record { Code = fields[0], Path = fields[1], Message = fields[2] };
                            record.Guid = ResDbBuiltinResolver.ExtractGuid(record.Code, record.Message);
                            category.Records.Add(record);
                            string path = NormalizePath(record.Path);
                            if (!byPath.TryGetValue(path, out List<Record> records))
                            {
                                records = new List<Record>();
                                byPath.Add(path, records);
                            }
                            records.Add(record);
                        }
                        else throw new InvalidDataException("Unrecognized diagnostic record.");
                    }
                    if (!reader.EndOfStream) throw new InvalidDataException("Diagnostic preview line limit exceeded.");
                }

                foreach (Category category in categories)
                {
                    if (!category.HasTotal) throw new InvalidDataException("Diagnostic category has no total: " + category.Code);
                    total += category.Count;
                }
                available = true;
                previewDirty = true;
            }
            catch (Exception exception)
            {
                categories.Clear();
                byPath.Clear();
                total = 0;
                available = false;
                error = "Could not read diagnostic preview: " + exception.Message;
                previewCategories.Clear();
                warningPaths.Clear();
                categoryOptions = Array.Empty<string>();
            }
        }

        public bool HasWarning(string assetPath)
        {
            UpdatePreview();
            return available && warningPaths.Contains(NormalizePath(assetPath));
        }

        public void DrawForAsset(string assetPath, float width)
        {
            UpdatePreview();
            if (!available || !byPath.TryGetValue(NormalizePath(assetPath), out List<Record> records)) return;
            int shown = 0;
            foreach (Record record in records)
            {
                if (record.Resolution?.State == ResDbBuiltinResolver.ReferenceState.BuiltIn) continue;
                if (shown++ >= RecordsPerPage) break;
                DrawRecord(record, width);
            }
            if (shown > 0)
                GUILayout.Label("Diagnostic samples from the latest scan; other occurrences may not be included.", EditorStyles.wordWrappedMiniLabel);
        }

        public void DrawSummary(float maximumHeight, float width)
        {
            UpdatePreview();
            expanded = EditorGUILayout.Foldout(expanded, new GUIContent("Diagnostic samples"), true);
            if (!expanded) return;
            if (!available)
            {
                DrawWrappedText(error ?? "No diagnostic log is associated with this window session.", width, false);
                return;
            }
            if (previewCategories.Count == 0) { DrawWrappedText(SummaryText, width, false); return; }

            // Category selection stays outside the record viewport, even after long messages are scrolled.
            using (new EditorGUILayout.HorizontalScope())
            {
                int next = EditorGUILayout.Popup(selectedCategory, categoryOptions, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
                if (next != selectedCategory)
                {
                    selectedCategory = next;
                    scroll = Vector2.zero;
                }
                bool warning = previewCategories[selectedCategory].Code != ConfirmedBuiltinCode;
                GUIContent icon = EditorGUIUtility.IconContent(warning ? "console.warnicon.sml" : "console.infoicon.sml");
                GUILayout.Label(new GUIContent(warning ? "Warning" : "Info", icon.image),
                    EditorStyles.miniLabel, GUILayout.Width(66f));
            }
            Category category = previewCategories[selectedCategory];
            DrawWrappedText("保留样例：内置 " + builtinSamples + " · 需关注 " + warningSamples + " · 待核实 " + pendingSamples +
                "。仅核实保留样例，非全工程警告总数。", width, false);
            if (category.Code == ConfirmedBuiltinCode)
                DrawWrappedText("Unity 内置引用：由 Unity 提供，无工程内 .meta 文件；正常引用，无需处理。未验证具体 fileID。", width, false);
            int pages = Math.Max(1, (category.Records.Count + RecordsPerPage - 1) / RecordsPerPage);
            category.Page = Math.Min(category.Page, pages - 1);
            int start = category.Page * RecordsPerPage;
            int end = Math.Min(category.Records.Count, start + RecordsPerPage);
            scroll.x = 0f;
            scroll = EditorGUILayout.BeginScrollView(scroll, GUIStyle.none, GUI.skin.verticalScrollbar,
                GUILayout.MinHeight(0f), GUILayout.MaxHeight(maximumHeight));
            if (category.Records.Count == 0)
                DrawWrappedText("No samples were retained for this category. Open the diagnostic log for details.", width - 20f, false);
            for (int index = start; index < end; index++) DrawRecord(category.Records[index], width - 20f);
            EditorGUILayout.EndScrollView();

            // Sample counts and paging remain accessible without scrolling through the records.
            GUILayout.Label($"Samples {((end == 0) ? 0 : start + 1)}–{end} / {category.Records.Count} retained preview", 
                EditorStyles.wordWrappedMiniLabel, GUILayout.MinWidth(0f));
            if (pages > 1)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(category.Page == 0))
                        if (GUILayout.Button("‹ Prev", EditorStyles.miniButton, GUILayout.Width(55f))) { category.Page--; scroll = Vector2.zero; }
                    GUILayout.Label((category.Page + 1) + " / " + pages, EditorStyles.miniLabel);
                    using (new EditorGUI.DisabledScope(category.Page == pages - 1))
                        if (GUILayout.Button("Next ›", EditorStyles.miniButton, GUILayout.Width(55f))) { category.Page++; scroll = Vector2.zero; }
                }
            }
        }

        private void DrawRecord(Record record, float width)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                DrawWrappedText(record.Path, width - 12f, true);
                if (record.Resolution?.State == ResDbBuiltinResolver.ReferenceState.BuiltIn)
                {
                    DrawWrappedText("Unity Built-in · " + record.Resolution.Path, width - 12f, false);
                    DrawWrappedText("GUID " + record.Guid + " · 正常引用，无需处理；未验证 fileID。", width - 12f, false);
                    DrawWrappedText("扫描原始消息（未改写）：" + record.Message, width - 12f, false);
                }
                else
                {
                    if (record.Resolution != null)
                        DrawWrappedText(record.Resolution.State == ResDbBuiltinResolver.ReferenceState.Pending
                            ? "待核实 / 未解析" : "未解析为 Unity 内置集合", width - 12f, false);
                    DrawWrappedText(record.Message, width - 12f, false);
                    if (!string.IsNullOrEmpty(record.Resolution?.Error))
                        DrawWrappedText("核实失败：" + record.Resolution.Error, width - 12f, false);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Copy path", EditorStyles.miniButton, GUILayout.Width(70f)))
                        EditorGUIUtility.systemCopyBuffer = record.Path;
                    if (GUILayout.Button("Copy record", EditorStyles.miniButton, GUILayout.Width(79f)))
                        EditorGUIUtility.systemCopyBuffer = record.Code + "\t" + record.Path + "\t" + record.Message;
                    GUILayout.FlexibleSpace();
                }
            }
        }

        private void DrawWrappedText(string text, float width, bool path)
        {
            if (pathStyle == null)
            {
                pathStyle = new GUIStyle(EditorStyles.wordWrappedLabel) { stretchWidth = true };
                messageStyle = new GUIStyle(EditorStyles.wordWrappedMiniLabel) { stretchWidth = true };
            }
            GUIStyle style = path ? pathStyle : messageStyle;
            GUIContent content = new GUIContent(text ?? string.Empty, text);
            // Explicit width and measured height prevent long tokens from expanding the scroll content horizontally.
            float available = Mathf.Max(40f, width);
            float height = Mathf.Max(EditorGUIUtility.singleLineHeight, style.CalcHeight(content, available));
            Rect rect = GUILayoutUtility.GetRect(0f, height, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
            GUI.Label(new Rect(rect.x, rect.y, Mathf.Min(rect.width, available), height), content, style);
        }
        private Category GetCategory(string code)
        {
            foreach (Category category in categories) if (category.Code == code) return category;
            if (categories.Count >= MaximumCategories) throw new InvalidDataException("Too many diagnostic categories.");
            var added = new Category { Code = code };
            categories.Add(added);
            return added;
        }

        private void Reset(string path)
        {
            cachedPath = path;
            cachedLength = -1;
            cachedWrite = default;
            categories.Clear();
            byPath.Clear();
            available = false;
            error = null;
            total = 0;
            categoryOptions = Array.Empty<string>();
            selectedCategory = 0;
            scroll = Vector2.zero;
            previewCategories.Clear();
            warningPaths.Clear();
            previewDirty = true;
            resolver.Invalidate();
        }

        private static string NormalizePath(string path)
        {
            return (path ?? string.Empty).Replace('\\', '/');
        }

        private static string GetLabel(string code)
        {
            switch (code)
            {
                case "INVALID_GUID": return "Invalid GUID";
                case "GUID_CONFLICT": return "GUID conflicts";
                case "UNRESOLVED_REFERENCE": return "Unresolved references";
                case "BUILTIN_GUID": return "内置候选（Editor 未确认）";
                case "READ_ERROR": return "Read errors";
                default: return code;
            }
        }

        private sealed class Category
        {
            public string Code;
            public long Count;
            public bool HasTotal;
            public int Page;
            public readonly List<Record> Records = new List<Record>();
        }

        private sealed class Record
        {
            public string Code;
            public string Path;
            public string Message;
            public string Guid;
            public ResDbBuiltinResolver.Resolution Resolution;
        }
    }
}
