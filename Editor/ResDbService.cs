using System;
using System.Collections.Generic;
using Stopwatch = System.Diagnostics.Stopwatch;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.ResDb
{
    /// <summary>Coordinates committed index queries and standalone scanner sessions.</summary>
    public static class ResDbService
    {
        private static readonly TimeSpan HeartbeatTimeout = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan CancelTimeout = TimeSpan.FromSeconds(5);
        private static readonly HashSet<string> ChangedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> DeletedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<ResDbScannerSession.AssetMove> MovedPaths = new List<ResDbScannerSession.AssetMove>();
        private const double ChangeDebounceSeconds = 0.5;
        private static ResDbStore store;
        private static ResDbScannerSession session;
        private static ResDbScannerSession.ScannerProgress lastProgress;
        private static string scope;
        private static string projectRoot;
        private static string sessionsRoot;
        private static string scannerExecutable;
        private static string sqliteLibrary;
        private static string staleMarker;
        private static string statusMessage;
        private static bool scannerAvailable = true;
        private static bool needsRebuild;
        private static bool changedDuringScan;
        private static bool wasCurrentBeforeFullBuild;
        private static bool incrementalAllowed;
        private static bool hasCommittedIndex;
        private static bool forceTerminationRequested;
        private static double nextPoll;
        private static double incrementalStartTime;
        private static TimeSpan cancellationStarted;
        private static TimeSpan lastElapsed;
        private static readonly List<ResDbScannerSession.ScannerTiming> lastPhaseTimings = new List<ResDbScannerSession.ScannerTiming>();

        public static event Action Changed;

        public static string Scope => scope;
        public static bool IsConfigured => store != null;
        internal static bool HasCommittedIndex => store != null && hasCommittedIndex;
        public static bool IsBusy => session != null;
        public static bool IsCancelling => session?.CancellationRequested == true || forceTerminationRequested;
        public static bool NeedsRebuild => needsRebuild;
        public static string Error { get; private set; }
        public static string Progress => statusMessage ?? lastProgress?.Step;
        public static string CurrentFile => lastProgress?.CurrentPath;
        public static int Processed => lastProgress?.Processed ?? 0;
        public static int Total => lastProgress?.Total ?? 0;
        public static int QueueLength => lastProgress?.QueueLength ?? 0;
        public static TimeSpan Elapsed => session?.Elapsed ?? lastElapsed;
        internal static IReadOnlyList<ResDbScannerSession.ScannerTiming> PhaseTimings => lastPhaseTimings;
        internal static ResDbScannerSession.MetaCacheStats LastMetaCache { get; private set; }
        internal static ResDbScannerSession.BodyScanStats LastBodyScan { get; private set; }
        public static string DiagnosticLogPath { get; private set; }
        public static string DiagnosticStderrPath { get; private set; }
        public static bool ScannerAvailable => scannerAvailable;
        public static int DiagnosticCount { get; private set; }
        public static string SessionDirectory { get; private set; }
        public static int IndexRevision { get; private set; }
        public static ResDbStore Store => store;
        // Future MCP dispatcher calls this on the Editor thread for each request.
        internal static ResDbQueryState CaptureReadOnlyQueryState() => new ResDbQueryState(
            store?.DatabasePath, scope, IndexRevision, IsConfigured, IsBusy,
            IsIncrementalPending, NeedsRebuild, !string.IsNullOrEmpty(Error));
        public static ResDbPaths Paths => configuredPaths ?? ResDbPaths.Discover();
        public static string ConfigurationOwner { get; private set; }
        private static ResDbPaths configuredPaths;

        public static void Configure(
            string configuredScope,
            ResDbStore configuredStore,
            string configuredSqliteLibrary = null,
            string configuredScannerExecutable = null,
            ResDbPaths paths = null,
            string owner = null)
        {
            if (ConfigurationOwner != null && !string.Equals(ConfigurationOwner, owner, StringComparison.Ordinal))
                throw new InvalidOperationException("ResDB is already owned by " + ConfigurationOwner + "; release it explicitly before changing owners.");
            if (string.IsNullOrWhiteSpace(configuredScope))
            {
                throw new ArgumentException("Scope is required.", nameof(configuredScope));
            }
            if (configuredStore == null)
            {
                throw new ArgumentNullException(nameof(configuredStore));
            }

            ResDbPaths selectedPaths = paths ?? ResDbPaths.Discover();
            string currentProject = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).TrimEnd(Path.DirectorySeparatorChar);
            if (!string.Equals(selectedPaths.ProjectRoot, currentProject, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("ResDB paths must belong to this Unity project.", nameof(paths));
            Unload();
            ConfigurationOwner = owner;
            configuredPaths = selectedPaths;
            scope = NormalizePath(configuredScope);
            store = configuredStore;
            projectRoot = Paths.ProjectRoot;
            sessionsRoot = Paths.SessionsDirectory;
            staleMarker = Paths.StaleMarker;
            scannerExecutable = configuredScannerExecutable ?? Paths.ScannerExecutable;
            scannerAvailable = File.Exists(scannerExecutable);
            sqliteLibrary = configuredSqliteLibrary;
            Error = null;
            statusMessage = null;
            lastProgress = null;
            SessionDirectory = null;
            DiagnosticLogPath = null;
            DiagnosticStderrPath = null;
            DiagnosticCount = 0;
            lastElapsed = TimeSpan.Zero;
            lastPhaseTimings.Clear();
            LastMetaCache = null;
            LastBodyScan = null;
            ClearPendingChanges();
            hasCommittedIndex = false;
            try
            {
                ResDbIndexInfo info = store.ReadInfo();
                hasCommittedIndex = info != null;
                needsRebuild = File.Exists(staleMarker) || (hasCommittedIndex
                    && (info.SchemaVersion != ResDbStore.ScannerSchemaVersion
                        || !string.Equals(info.Scope, scope, StringComparison.Ordinal)
                        || !store.HasCurrentScanPolicy()));
                ResDbScannerSession.RecoverOrphans(sessionsRoot, projectRoot);
            }
            catch (Exception exception)
            {
                Error = exception.Message;
                needsRebuild = true;
            }

            incrementalAllowed = hasCommittedIndex && !needsRebuild;
            if (owner == null)
            {
                AssemblyReloadEvents.beforeAssemblyReload += Unload;
                EditorApplication.quitting += Unload;
            }
            IndexRevision++;
            NotifyChanged();
        }

        public static ResDbIndexInfo ReadInfo()
        {
            try
            {
                return store?.ReadInfo();
            }
            catch (Exception exception)
            {
                Error = exception.Message;
                return null;
            }
        }

        internal static void ReportInitializationError(string message)
        {
            Error = "ResDB initialization failed. Existing index and project data were kept. " +
                "Preserve and back up existing project data before repairing the reported installation or configuration problem, then reload the Unity Editor. " + message;
            Debug.LogError(Error);
            NotifyChanged();
        }

        internal static void ReleaseOwner(string owner)
        {
            if (ConfigurationOwner != null && ConfigurationOwner != owner)
                throw new InvalidOperationException("Only the active ResDB owner can release the service.");
            Unload();
            store = null;
            ConfigurationOwner = null;
            ClearPendingChanges();
            NotifyChanged();
        }

        internal static void NotifyObservationGap()
        {
            if (!CanTrackChanges()) return;
            incrementalAllowed = false;
            RegisterChanges("Resource changes exceeded the startup queue; rebuild the index.");
        }

        /// <summary>
        /// 按 GUID 读取当前已提交索引中的资源。
        /// </summary>
        /// <param name="guid">资源 GUID。</param>
        /// <returns>匹配资源，没有匹配时返回 null。</returns>
        public static ResDbAsset FindByGuid(string guid)
        {
            return store?.FindByGuid(guid);
        }

        public static IReadOnlyList<string> GetAssetTypes()
        {
            return store?.GetAssetTypes() ?? Array.Empty<string>();
        }

        public static IReadOnlyList<ResDbAsset> SearchTypes(string text, IReadOnlyList<string> types, int offset, int limit, out int total)
        {
            if (store == null)
            {
                total = 0;
                return Array.Empty<ResDbAsset>();
            }
            return store.SearchTypes(text, types, offset, limit, out total);
        }

        public static IReadOnlyList<ResDbAsset> SearchWithCounts(string text, IReadOnlyList<string> types,
            ResDbSearchSort sort, bool descending, int offset, int limit, out int total)
        {
            if (store == null)
            {
                total = 0;
                return Array.Empty<ResDbAsset>();
            }
            return store.SearchWithCounts(text, types, sort, descending, offset, limit, out total);
        }

        public static IReadOnlyList<ResDbAsset> GetRelatedTypes(
            string guid, bool incoming, string text, IReadOnlyList<string> types, int offset, int limit, out int total)
        {
            if (store == null)
            {
                total = 0;
                return Array.Empty<ResDbAsset>();
            }
            return store.GetRelatedTypes(guid, incoming, text, types, offset, limit, out total);
        }

        public static IReadOnlyList<ResDbAsset> SearchExactType(string text, string type, int offset, int limit, out int total)
        {
            if (store == null)
            {
                total = 0;
                return Array.Empty<ResDbAsset>();
            }
            return store.SearchExactType(text, type, offset, limit, out total);
        }

        public static IReadOnlyList<ResDbAsset> GetRelatedExactType(
            string guid, bool incoming, string text, string type, int offset, int limit, out int total)
        {
            if (store == null)
            {
                total = 0;
                return Array.Empty<ResDbAsset>();
            }
            return store.GetRelatedExactType(guid, incoming, text, type, offset, limit, out total);
        }

        public static IReadOnlyList<ResDbAsset> Search(string text, string type, int offset, int limit, out int total)
        {
            if (store == null)
            {
                total = 0;
                return Array.Empty<ResDbAsset>();
            }

            return store.Search(text, type, offset, limit, out total);
        }

        public static IReadOnlyList<ResDbAsset> GetRelated(string guid, bool incoming, int offset, int limit, out int total)
        {
            return GetRelated(guid, incoming, null, null, offset, limit, out total);
        }

        /// <summary>
        /// 按关系方向及资源信息筛选直接依赖或直接引用者。
        /// </summary>
        /// <param name="guid">目标资源 GUID。</param>
        /// <param name="incoming">为 true 时查询引用者。</param>
        /// <param name="text">资源名称或路径筛选文本。</param>
        /// <param name="type">资源类型筛选文本。</param>
        /// <param name="offset">分页起点。</param>
        /// <param name="limit">分页大小。</param>
        /// <param name="total">筛选后的匹配总数。</param>
        /// <returns>当前筛选页结果。</returns>
        public static IReadOnlyList<ResDbAsset> GetRelated(
            string guid,
            bool incoming,
            string text,
            string type,
            int offset,
            int limit,
            out int total)
        {
            if (store == null)
            {
                total = 0;
                return Array.Empty<ResDbAsset>();
            }

            return store.GetRelated(guid, incoming, text, type, offset, limit, out total);
        }

        /// <summary>
        /// 读取资源直接依赖与直接引用者的关系总数。
        /// </summary>
        /// <param name="guid">目标资源 GUID。</param>
        /// <param name="directDependencies">直接依赖数量。</param>
        /// <param name="referencedBy">直接引用者数量。</param>
        public static void GetRelatedCounts(string guid, out int directDependencies, out int referencedBy)
        {
            if (store == null)
            {
                directDependencies = 0;
                referencedBy = 0;
                return;
            }

            store.GetRelatedCounts(guid, out directDependencies, out referencedBy);
        }

        public static void StartBuild()
        {
            StartSession(false);
        }

        private static void StartSession(bool incremental)
        {
            if (store == null || IsBusy)
            {
                return;
            }

            EditorApplication.update -= StartPendingIncremental;
            Error = null;
            statusMessage = incremental ? "Starting incremental update" : "Starting scanner";
            lastProgress = null;
            SessionDirectory = null;
            DiagnosticLogPath = null;
            DiagnosticStderrPath = null;
            DiagnosticCount = 0;
            lastElapsed = TimeSpan.Zero;
            lastPhaseTimings.Clear();
            LastMetaCache = null;
            LastBodyScan = null;
            changedDuringScan = false;
            wasCurrentBeforeFullBuild = !incremental && hasCommittedIndex && incrementalAllowed && !needsRebuild;
            forceTerminationRequested = false;
            needsRebuild = true;

            try
            {
                scannerAvailable = File.Exists(scannerExecutable);
                if (!scannerAvailable)
                {
                    throw new FileNotFoundException("ResDB scanner runtime is missing. Existing index data was kept, but index updates are unavailable. Restore the matching package runtime and retry Build/Rebuild. Expected scanner at " + scannerExecutable);
                }

                string sessionId = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N");
                SessionDirectory = Path.Combine(sessionsRoot, sessionId);
                session = new ResDbScannerSession(projectRoot, SessionDirectory);
                DiagnosticStderrPath = session.StderrPath;
                if (incremental)
                {
                    var changedPaths = new string[ChangedPaths.Count];
                    ChangedPaths.CopyTo(changedPaths);
                    var deletedPaths = new string[DeletedPaths.Count];
                    DeletedPaths.CopyTo(deletedPaths);
                    session.Start(scannerExecutable, sqliteLibrary, scope,
                        store.DatabasePath, changedPaths, MovedPaths.ToArray(), deletedPaths, Paths);
                }
                else
                {
                    session.Start(scannerExecutable, sqliteLibrary, scope, paths: Paths);
                }
                nextPoll = 0;
                EditorApplication.update += PollSession;
            }
            catch (Exception exception)
            {
                RequestTermination(exception.Message + DiagnosticSuffix());
            }

            NotifyChanged();
        }

        public static void CancelBuild()
        {
            if (!IsBusy || IsCancelling)
            {
                return;
            }

            try
            {
                session.RequestCancel();
                cancellationStarted = session.Elapsed;
                statusMessage = "Cancelling";
            }
            catch (IOException exception)
            {
                RequestTermination(exception.Message);
            }
            catch (UnauthorizedAccessException exception)
            {
                RequestTermination(exception.Message);
            }
            NotifyChanged();
        }

        public static void NotifyAssetChanges(string[] importedAssets, string[] deletedAssets,
            string[] movedAssets, string[] movedFromAssetPaths)
        {
            if (!CanTrackChanges())
            {
                return;
            }

            bool changed = RecordTrackedPaths(importedAssets, ChangedPaths, true);
            changed |= RecordTrackedPaths(deletedAssets, DeletedPaths);

            int movedCount = movedAssets?.Length ?? 0;
            if (movedCount != (movedFromAssetPaths?.Length ?? 0))
            {
                if (ContainsTrackedPath(movedAssets) || ContainsTrackedPath(movedFromAssetPaths))
                {
                    incrementalAllowed = false;
                    changed = true;
                }
            }
            else
            {
                for (int i = 0; i < movedCount; i++)
                {
                    string from = NormalizePath(movedFromAssetPaths[i]);
                    string to = NormalizePath(movedAssets[i]);
                    bool trackFrom = IsTrackedPath(from);
                    bool trackTo = IsTrackedPath(to);
                    if (!trackFrom && !trackTo)
                    {
                        continue;
                    }
                    changed = true;
                    if (!trackFrom || !trackTo)
                    {
                        incrementalAllowed = false;
                    }
                    else if (incrementalAllowed)
                    {
                        MovedPaths.Add(new ResDbScannerSession.AssetMove { fromPath = from, toPath = to });
                    }
                }
            }

            if (changed)
            {
                RegisterChanges();
            }
        }

        public static void NotifyAssetChanges(params string[][] pathGroups)
        {
            if (!CanTrackChanges() || pathGroups == null)
            {
                return;
            }
            foreach (string[] paths in pathGroups)
            {
                if (ContainsTrackedPath(paths))
                {
                    incrementalAllowed = false;
                    RegisterChanges();
                    return;
                }
            }
        }

        public static void NotifyPackageRegistrationChanged()
        {
            if (!CanTrackChanges())
            {
                return;
            }

            incrementalAllowed = false;
            RegisterChanges("Package registration changed. Rebuild the index to refresh results.");
        }

        public static bool IsIncrementalPending => incrementalAllowed && needsRebuild && !IsBusy;

        private static bool CanTrackChanges() => store != null && (hasCommittedIndex || IsBusy);

        private static bool RecordTrackedPaths(string[] paths, HashSet<string> pending, bool imported = false)
        {
            if (paths == null)
            {
                return false;
            }

            bool tracked = false;
            foreach (string path in paths)
            {
                string normalized = NormalizePath(path);
                if (!IsTrackedPath(normalized))
                {
                    continue;
                }
                // Unity also reports imported folders. They have GUIDs but are not indexed resource files.
                // Filter only imports: deleted/moved directories must retain the existing rebuild boundary.
                if (imported && Directory.Exists(Path.Combine(Paths.ProjectRoot, normalized)))
                {
                    continue;
                }
                tracked = true;
                if (incrementalAllowed)
                {
                    pending.Add(normalized);
                }
            }
            return tracked;
        }

        private static void ClearPendingChanges()
        {
            ChangedPaths.Clear();
            DeletedPaths.Clear();
            MovedPaths.Clear();
        }

        private static bool ContainsTrackedPath(string[] paths)
        {
            return paths != null && Array.Exists(paths, path => IsTrackedPath(NormalizePath(path)));
        }

        private static bool IsTrackedPath(string path)
        {
            return (path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)
                    || path.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase))
                && !Paths.IsExcluded(path) && ResDbAssetPolicy.ShouldObservePath(path);
        }

        private static void RegisterChanges(string rebuildMessage = null)
        {
            changedDuringScan |= IsBusy;
            needsRebuild = true;
            MarkStale();
            incrementalStartTime = EditorApplication.timeSinceStartup + ChangeDebounceSeconds;
            if (!IsBusy)
            {
                ShowPendingChanges(rebuildMessage);
            }
            NotifyChanged();
        }

        private static void ShowPendingChanges(string rebuildMessage = null)
        {
            EditorApplication.update -= StartPendingIncremental;
            if (incrementalAllowed)
            {
                statusMessage = "Asset changes queued for incremental update";
                EditorApplication.update += StartPendingIncremental;
            }
            else
            {
                ClearPendingChanges();
                statusMessage = rebuildMessage ?? "Asset changes detected. Rebuild the index to refresh results.";
            }
        }

        private static void StartPendingIncremental()
        {
            if (!IsBusy && EditorApplication.timeSinceStartup >= incrementalStartTime)
            {
                StartSession(true);
            }
        }

        private static void PollSession()
        {
            double time = EditorApplication.timeSinceStartup;
            if (time < nextPoll)
            {
                return;
            }
            nextPoll = time + 0.2;

            try
            {
                PollProcess();
            }
            catch (Exception exception)
            {
                RequestTermination(exception.Message);
            }

            NotifyChanged();
        }

        private static void PollProcess()
        {
            ResDbScannerSession.ScannerProgress progress = session.ReadProgress();
            if (progress != null)
            {
                lastProgress = progress;
                DiagnosticCount = progress.Diagnostics;
                if (!IsCancelling)
                {
                    statusMessage = null;
                }
            }

            if (session.HasExited)
            {
                if (forceTerminationRequested)
                {
                    CloseSession("Failed", Error);
                    return;
                }

                ResDbScannerSession.ScannerResult result = session.ReadResult();
                CopyPhaseTimings(result);
                LastMetaCache = result?.MetaCache;
                LastBodyScan = result?.BodyScan;
                DiagnosticCount = result?.DiagnosticCount ?? DiagnosticCount;
                if (session.CancellationRequested || (session.ExitCode == 2 && result?.Status == "Cancelled"))
                {
                    CloseSession("Cancelled", null);
                    return;
                }

                if (session.IsIncremental && changedDuringScan)
                {
                    CloseSession("Superseded", null);
                    ShowPendingChanges();
                    return;
                }

                if (session.IsIncremental && result?.Status == "RequiresRebuild")
                {
                    CloseSession("Needs Rebuild", result.Error + DiagnosticSuffix());
                    return;
                }

                if (session.ExitCode != 0 || result == null || result.Status != "Completed")
                {
                    CloseSession("Failed", (result?.Error ?? "Scanner exited with code " + session.ExitCode + " without a completed result.") + DiagnosticSuffix());
                    return;
                }

                if (session.IsIncremental && (result.Mode != "Incremental" || result.ChangeSetVersion < 1))
                {
                    CloseSession("Needs Rebuild", "The installed scanner does not support the current incremental requests. Update the scanner before rebuilding the index." + DiagnosticSuffix());
                    return;
                }

                if (result.PathConfigurationVersion != 1)
                {
                    CloseSession("Failed", "The installed scanner does not support explicit ResDB path configuration. Update the scanner before rebuilding the index." + DiagnosticSuffix());
                    return;
                }

                Stopwatch publishClock = Stopwatch.StartNew();
                PublishDatabase();
                publishClock.Stop();
                AddPhaseTiming("Publish", publishClock.ElapsedMilliseconds, 1);
                CloseSession(session.IsIncremental ? "Incremental update completed" : "Completed", null);
                return;
            }

            if (forceTerminationRequested)
            {
                session.Kill();
                return;
            }

            if (session.CancellationRequested && session.Elapsed - cancellationStarted > CancelTimeout)
            {
                session.Kill();
                return;
            }

            if (session.HeartbeatExpired(HeartbeatTimeout))
            {
                RequestTermination("Scanner heartbeat timed out.");
            }
        }

        private static void PublishDatabase()
        {
            string temporaryPath = session.DatabasePath;
            if (!File.Exists(temporaryPath)
                || File.Exists(temporaryPath + "-wal") || File.Exists(temporaryPath + "-journal"))
            {
                throw new InvalidDataException("Scanner result did not identify a closed SQLite index in the current session.");
            }

            string indexDirectory = Path.GetDirectoryName(store.DatabasePath);
            string targetPath = Path.Combine(indexDirectory,
                "resdb-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N") + ".sqlite");
            Directory.CreateDirectory(indexDirectory);
            File.Move(temporaryPath, targetPath);
            store.ValidateCandidate(targetPath, scope);
            store.Dispose();
            string activePath = Path.Combine(indexDirectory, "active-index.txt");
            string activeTempPath = targetPath + ".active.tmp";
            File.WriteAllText(activeTempPath, Path.GetFileName(targetPath));
            if (File.Exists(activePath))
            {
                File.Replace(activeTempPath, activePath, null);
            }
            else
            {
                File.Move(activeTempPath, activePath);
            }
            store.SwitchDatabase(targetPath);
            hasCommittedIndex = true;
            IndexRevision++;
            needsRebuild = changedDuringScan;
            ClearPendingChanges();
            if (!changedDuringScan)
            {
                try
                {
                    File.Delete(staleMarker);
                }
                catch (IOException)
                {
                    needsRebuild = true;
                }
                catch (UnauthorizedAccessException)
                {
                    needsRebuild = true;
                }
            }
            incrementalAllowed = !needsRebuild;
        }

        private static void RequestTermination(string message)
        {
            Error = message;
            if (session == null || session.HasExited)
            {
                CloseSession("Failed", message);
                return;
            }

            forceTerminationRequested = true;
            statusMessage = "Stopping scanner";
            EditorApplication.update -= PollSession;
            EditorApplication.update += PollSession;
            try
            {
                session.Kill();
            }
            catch (Exception exception)
            {
                Error = message + " " + exception.Message;
            }
        }

        private static string DiagnosticSuffix()
        {
            return (session?.StderrCaptureError == null ? string.Empty : " " + session.StderrCaptureError) +
                (string.IsNullOrEmpty(DiagnosticStderrPath) ? string.Empty : " See scanner diagnostics: " + DiagnosticStderrPath);
        }

        private static void CloseSession(string status, string message)
        {
            EditorApplication.update -= PollSession;
            statusMessage = status;
            Error = message;
            if (session != null)
            {
                if (session.StderrCaptureError != null) Debug.LogWarning(session.StderrCaptureError);
                lastElapsed = session.Elapsed;
                DiagnosticLogPath = File.Exists(session.DiagnosticsPath) ? session.DiagnosticsPath : null;
                RecordEditorStatus(status, message);
                session.Dispose();
                session = null;
            }
            forceTerminationRequested = false;
            if (status == "Cancelled" && wasCurrentBeforeFullBuild && !changedDuringScan)
            {
                needsRebuild = false;
                incrementalAllowed = true;
                return;
            }
            if (status == "Failed" || status == "Cancelled" || status == "Needs Rebuild")
            {
                incrementalAllowed = false;
                ClearPendingChanges();
            }
        }

        /// <summary>
        /// 保存扫描器与编辑器发布阶段的耗时快照，供窗口显示和后续性能分析使用。
        /// </summary>
        /// <param name="result">扫描器写出的结果。</param>
        private static void CopyPhaseTimings(ResDbScannerSession.ScannerResult result)
        {
            lastPhaseTimings.Clear();
            if (result?.Timings == null)
            {
                return;
            }

            lastPhaseTimings.AddRange(result.Timings);
        }

        /// <summary>
        /// 追加编辑器侧阶段耗时，并限制单次运行的阶段名称重复。
        /// </summary>
        /// <param name="name">阶段名称。</param>
        /// <param name="elapsedMilliseconds">阶段耗时，单位为毫秒。</param>
        /// <param name="items">阶段处理的记录数。</param>
        private static void AddPhaseTiming(string name, long elapsedMilliseconds, int items)
        {
            lastPhaseTimings.RemoveAll(timing => string.Equals(timing.Name, name, StringComparison.Ordinal));
            lastPhaseTimings.Add(new ResDbScannerSession.ScannerTiming
            {
                Name = name,
                ElapsedMilliseconds = elapsedMilliseconds,
                Items = items
            });
        }

        private static void MarkStale()
        {
            if (File.Exists(staleMarker))
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(staleMarker));
                File.WriteAllText(staleMarker, DateTime.UtcNow.ToString("O"));
            }
            catch (IOException exception)
            {
                incrementalAllowed = false;
                Error = exception.Message;
            }
            catch (UnauthorizedAccessException exception)
            {
                incrementalAllowed = false;
                Error = exception.Message;
            }
        }

        private static void Unload()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= Unload;
            EditorApplication.quitting -= Unload;
            EditorApplication.update -= PollSession;
            EditorApplication.update -= StartPendingIncremental;
            if (session != null)
            {
                try
                {
                    session.Kill();
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("ResDB could not stop the scanner during Editor unload. " + exception.Message);
                }

                if (session.HasExited)
                {
                    RecordEditorStatus("Abandoned", "The Editor unloaded before the result was published.");
                }
                session.Dispose();
                session = null;
            }
            store?.Dispose();
        }

        private static void RecordEditorStatus(string status, string message)
        {
            try
            {
                session.RecordEditorStatus(status, message, lastPhaseTimings, LastMetaCache, LastBodyScan);
            }
            catch (IOException exception)
            {
                Debug.LogWarning("ResDB could not record session status. " + exception.Message);
            }
            catch (UnauthorizedAccessException exception)
            {
                Debug.LogWarning("ResDB could not record session status. " + exception.Message);
            }
        }

        private static string NormalizePath(string path)
        {
            return (path ?? string.Empty).Replace('\\', '/').TrimEnd('/');
        }

        private static void NotifyChanged()
        {
            Changed?.Invoke();
        }
    }
}
