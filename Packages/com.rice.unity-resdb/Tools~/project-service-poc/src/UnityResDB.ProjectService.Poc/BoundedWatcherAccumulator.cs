using System.Collections.ObjectModel;
using System.Text;

namespace Rice.UnityResDB.ProjectService;

internal sealed record WatchRootInput(string LogicalRoot, string PhysicalRoot);

internal sealed record WatcherRegistration(
    string LogicalRoot,
    string PhysicalRoot,
    bool IncludeSubdirectories,
    int InternalBufferBytes);

internal static class WatcherRegistrationPlanner
{
    public static IReadOnlyList<WatcherRegistration> Create(
        string projectRoot,
        IEnumerable<WatchRootInput> roots,
        int maximumWatchers,
        int internalBufferBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ArgumentNullException.ThrowIfNull(roots);
        if (maximumWatchers <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumWatchers));
        }

        if (internalBufferBytes is < 4096 or > 65536)
        {
            throw new ArgumentOutOfRangeException(nameof(internalBufferBytes));
        }

        var fullProjectRoot = Path.GetFullPath(projectRoot).TrimEnd('\\', '/');
        var candidates = roots
            .Select(value => NormalizeInput(fullProjectRoot, value, internalBufferBytes))
            .OrderBy(value => value.PhysicalRoot.Length)
            .ThenBy(value => value.PhysicalRoot, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (candidates.Length == 0)
        {
            throw new ProjectServiceContractException(
                "watch_root_required",
                "At least one Watcher root is required.");
        }

        var registrations = new List<WatcherRegistration>();
        foreach (var candidate in candidates)
        {
            if (registrations.Any(existing => IsWithin(
                candidate.PhysicalRoot,
                existing.PhysicalRoot)))
            {
                continue;
            }

            registrations.Add(candidate);
            if (registrations.Count > maximumWatchers)
            {
                throw new ProjectServiceContractException(
                    "watch_root_limit_exceeded",
                    "Configured roots exceed the bounded Watcher count.");
            }
        }

        return new ReadOnlyCollection<WatcherRegistration>(registrations);
    }

    private static WatcherRegistration NormalizeInput(
        string projectRoot,
        WatchRootInput input,
        int internalBufferBytes)
    {
        ArgumentNullException.ThrowIfNull(input);
        var logicalRoot = LogicalPath.NormalizeRoot(input.LogicalRoot);
        var physicalRoot = Path.GetFullPath(input.PhysicalRoot).TrimEnd('\\', '/');
        if (!IsWithin(physicalRoot, projectRoot))
        {
            throw new ProjectServiceContractException(
                "watch_root_outside_project",
                "Watcher roots must remain inside the selected project.");
        }

        if (!Directory.Exists(physicalRoot))
        {
            throw new ProjectServiceContractException(
                "watch_root_missing",
                $"Watcher root does not exist: {physicalRoot}");
        }

        AssertNoReparseBoundary(projectRoot, physicalRoot);
        return new WatcherRegistration(
            logicalRoot,
            physicalRoot,
            IncludeSubdirectories: true,
            internalBufferBytes);
    }

    private static void AssertNoReparseBoundary(string projectRoot, string path)
    {
        var current = projectRoot;
        var relative = Path.GetRelativePath(projectRoot, path);
        foreach (var segment in relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                throw new ProjectServiceContractException(
                    "watch_root_reparse_boundary",
                    $"Watcher root crosses a reparse point: {current}");
            }
        }
    }

    private static bool IsWithin(string path, string root)
    {
        return string.Equals(path, root, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}

[Flags]
internal enum DirtyOperations
{
    None = 0,
    Created = 1,
    Changed = 2,
    Deleted = 4,
    RenamedFrom = 8,
    RenamedTo = 16
}

internal enum WatcherHintKind
{
    Created,
    Changed,
    Deleted
}

internal enum BulkDirtyReason
{
    DetailedPathCapacity,
    DirectoryChange,
    EventRate,
    InvalidPath,
    WatcherError,
    WatcherOverflow
}

internal enum ReconcileSelection
{
    Targeted,
    Full
}

internal sealed record DirtyPathRecord(
    string ResourcePath,
    bool SourceObserved,
    bool MetaObserved,
    DirtyOperations Operations);

internal sealed record SealedChangeBatch(
    ReconcileSelection Selection,
    DateTimeOffset FirstObservedUtc,
    DateTimeOffset LastObservedUtc,
    long EventCount,
    IReadOnlyList<DirtyPathRecord> Paths,
    IReadOnlyList<BulkDirtyReason> Reasons);

internal sealed record WatcherAccumulatorSnapshot(
    bool Dirty,
    bool BulkDirty,
    int RetainedPathCount,
    int MaximumRetainedPathCount,
    long EventCount,
    DateTimeOffset? FirstObservedUtc,
    DateTimeOffset? LastObservedUtc,
    IReadOnlyList<BulkDirtyReason> Reasons);

internal sealed class BoundedWatcherAccumulator
{
    private readonly object sync = new();
    private readonly PhysicalToLogicalPathMapper mapper;
    private readonly int maximumDetailedPaths;
    private readonly long maximumEventsPerWindow;
    private readonly TimeSpan quietWindow;
    private readonly Dictionary<string, MutableDirtyPath> paths =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<BulkDirtyReason> reasons = new();
    private bool bulkDirty;
    private int maximumRetainedPathCount;
    private long eventCount;
    private DateTimeOffset? firstObservedUtc;
    private DateTimeOffset? lastObservedUtc;

    public BoundedWatcherAccumulator(
        IReadOnlyList<WatcherRegistration> registrations,
        int maximumDetailedPaths,
        long maximumEventsPerWindow,
        TimeSpan quietWindow)
    {
        if (maximumDetailedPaths <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumDetailedPaths));
        }

        if (maximumEventsPerWindow <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumEventsPerWindow));
        }

        if (quietWindow <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(quietWindow));
        }

        mapper = new PhysicalToLogicalPathMapper(registrations);
        this.maximumDetailedPaths = maximumDetailedPaths;
        this.maximumEventsPerWindow = maximumEventsPerWindow;
        this.quietWindow = quietWindow;
    }

    public void Observe(
        WatcherHintKind kind,
        string physicalPath,
        DateTimeOffset observedUtc)
    {
        lock (sync)
        {
            RecordEventTime(observedUtc);
            if (bulkDirty || PromoteForEventRate())
            {
                return;
            }

            try
            {
                var paired = Pair(mapper.Map(physicalPath));
                AddOrMerge(paired, Convert(kind));
            }
            catch (Exception exception) when (
                exception is ArgumentException or ProjectServiceContractException)
            {
                Promote(BulkDirtyReason.InvalidPath);
            }
        }
    }

    public void ObserveRename(
        string oldPhysicalPath,
        string newPhysicalPath,
        DateTimeOffset observedUtc)
    {
        lock (sync)
        {
            RecordEventTime(observedUtc);
            if (bulkDirty || PromoteForEventRate())
            {
                return;
            }

            try
            {
                var oldPath = Pair(mapper.Map(oldPhysicalPath));
                var newPath = Pair(mapper.Map(newPhysicalPath));
                if (!CanRetain(oldPath.ResourcePath) || !CanRetain(newPath.ResourcePath))
                {
                    Promote(BulkDirtyReason.DetailedPathCapacity);
                    return;
                }

                AddOrMerge(oldPath, DirtyOperations.Deleted | DirtyOperations.RenamedFrom);
                AddOrMerge(newPath, DirtyOperations.Created | DirtyOperations.RenamedTo);
            }
            catch (Exception exception) when (
                exception is ArgumentException or ProjectServiceContractException)
            {
                Promote(BulkDirtyReason.InvalidPath);
            }
        }
    }

    public void ObserveDirectoryChange(DateTimeOffset observedUtc)
    {
        lock (sync)
        {
            RecordEventTime(observedUtc);
            Promote(BulkDirtyReason.DirectoryChange);
        }
    }

    public void ObserveWatcherError(bool bufferOverflow, DateTimeOffset observedUtc)
    {
        lock (sync)
        {
            RecordEventTime(observedUtc);
            Promote(bufferOverflow
                ? BulkDirtyReason.WatcherOverflow
                : BulkDirtyReason.WatcherError);
        }
    }

    public bool TrySeal(DateTimeOffset now, out SealedChangeBatch? batch)
    {
        lock (sync)
        {
            if (lastObservedUtc == null || now - lastObservedUtc.Value < quietWindow)
            {
                batch = null;
                return false;
            }

            var selection = bulkDirty ? ReconcileSelection.Full : ReconcileSelection.Targeted;
            var sealedPaths = bulkDirty
                ? Array.Empty<DirtyPathRecord>()
                : paths.Values
                    .Select(value => value.ToRecord())
                    .OrderBy(value => value.ResourcePath, StringComparer.Ordinal)
                    .ToArray();
            var sealedReasons = reasons.OrderBy(value => value).ToArray();
            batch = new SealedChangeBatch(
                selection,
                firstObservedUtc ?? lastObservedUtc.Value,
                lastObservedUtc.Value,
                eventCount,
                sealedPaths,
                sealedReasons);
            ResetWindow();
            return true;
        }
    }

    public WatcherAccumulatorSnapshot Snapshot()
    {
        lock (sync)
        {
            return new WatcherAccumulatorSnapshot(
                lastObservedUtc != null,
                bulkDirty,
                paths.Count,
                maximumRetainedPathCount,
                eventCount,
                firstObservedUtc,
                lastObservedUtc,
                reasons.OrderBy(value => value).ToArray());
        }
    }

    private void AddOrMerge(PairedLogicalPath paired, DirtyOperations operation)
    {
        if (!paths.TryGetValue(paired.ResourcePath, out var existing))
        {
            if (!CanRetain(paired.ResourcePath))
            {
                Promote(BulkDirtyReason.DetailedPathCapacity);
                return;
            }

            existing = new MutableDirtyPath(paired.ResourcePath);
            paths.Add(paired.ResourcePath, existing);
            maximumRetainedPathCount = Math.Max(maximumRetainedPathCount, paths.Count);
        }

        existing.SourceObserved |= paired.SourceObserved;
        existing.MetaObserved |= paired.MetaObserved;
        existing.Operations |= operation;
    }

    private bool CanRetain(string resourcePath)
    {
        return paths.ContainsKey(resourcePath) || paths.Count < maximumDetailedPaths;
    }

    private bool PromoteForEventRate()
    {
        if (eventCount <= maximumEventsPerWindow)
        {
            return false;
        }

        Promote(BulkDirtyReason.EventRate);
        return true;
    }

    private void Promote(BulkDirtyReason reason)
    {
        bulkDirty = true;
        reasons.Add(reason);
        paths.Clear();
    }

    private void RecordEventTime(DateTimeOffset observedUtc)
    {
        if (lastObservedUtc != null && observedUtc < lastObservedUtc.Value)
        {
            observedUtc = lastObservedUtc.Value;
        }

        firstObservedUtc ??= observedUtc;
        lastObservedUtc = observedUtc;
        if (eventCount < long.MaxValue)
        {
            eventCount++;
        }
        else
        {
            Promote(BulkDirtyReason.EventRate);
        }
    }

    private void ResetWindow()
    {
        paths.Clear();
        reasons.Clear();
        bulkDirty = false;
        eventCount = 0;
        firstObservedUtc = null;
        lastObservedUtc = null;
    }

    private static PairedLogicalPath Pair(string logicalPath)
    {
        if (logicalPath.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
        {
            var resourcePath = logicalPath[..^5];
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                throw new ArgumentException("Meta path has no resource path.");
            }

            return new PairedLogicalPath(resourcePath, false, true);
        }

        return new PairedLogicalPath(logicalPath, true, false);
    }

    private static DirtyOperations Convert(WatcherHintKind kind)
    {
        return kind switch
        {
            WatcherHintKind.Created => DirtyOperations.Created,
            WatcherHintKind.Changed => DirtyOperations.Changed,
            WatcherHintKind.Deleted => DirtyOperations.Deleted,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }

    private sealed class MutableDirtyPath
    {
        public MutableDirtyPath(string resourcePath)
        {
            ResourcePath = resourcePath;
        }

        public string ResourcePath { get; }

        public bool SourceObserved { get; set; }

        public bool MetaObserved { get; set; }

        public DirtyOperations Operations { get; set; }

        public DirtyPathRecord ToRecord()
        {
            return new DirtyPathRecord(
                ResourcePath,
                SourceObserved,
                MetaObserved,
                Operations);
        }
    }

    private sealed record PairedLogicalPath(
        string ResourcePath,
        bool SourceObserved,
        bool MetaObserved);
}

internal sealed class PhysicalToLogicalPathMapper
{
    private readonly WatcherRegistration[] registrations;

    public PhysicalToLogicalPathMapper(IReadOnlyList<WatcherRegistration> registrations)
    {
        ArgumentNullException.ThrowIfNull(registrations);
        if (registrations.Count == 0)
        {
            throw new ArgumentException("At least one Watcher registration is required.");
        }

        this.registrations = registrations
            .OrderByDescending(value => value.PhysicalRoot.Length)
            .ToArray();
    }

    public string Map(string physicalPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(physicalPath);
        var fullPath = Path.GetFullPath(physicalPath).TrimEnd('\\', '/');
        foreach (var registration in registrations)
        {
            if (!IsWithin(fullPath, registration.PhysicalRoot))
            {
                continue;
            }

            var relative = Path.GetRelativePath(registration.PhysicalRoot, fullPath);
            if (relative == ".")
            {
                return registration.LogicalRoot;
            }

            if (Path.IsPathRooted(relative) ||
                relative == ".." ||
                relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                break;
            }

            var normalizedRelative = LogicalPath.NormalizeRelative(relative);
            return $"{registration.LogicalRoot}/{normalizedRelative}";
        }

        throw new ProjectServiceContractException(
            "watch_path_outside_roots",
            "Watcher callback path is outside configured roots.");
    }

    private static bool IsWithin(string path, string root)
    {
        return string.Equals(path, root, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}

internal static class LogicalPath
{
    public static string NormalizeRoot(string value)
    {
        var normalized = NormalizeRelative(value);
        if (normalized == "Assets" || normalized.StartsWith("Assets/", StringComparison.Ordinal))
        {
            return normalized;
        }

        if (normalized.StartsWith("Packages/", StringComparison.Ordinal) &&
            normalized.Split('/').Length >= 2)
        {
            return normalized;
        }

        throw new ProjectServiceContractException(
            "watch_logical_root_invalid",
            "Watcher logical roots must be Assets or Packages paths.");
    }

    public static string NormalizeRelative(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (Path.IsPathFullyQualified(value) || value.Contains(':', StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "watch_logical_path_absolute",
                "Logical paths must be project-relative.");
        }

        var normalized = value
            .Replace('\\', '/')
            .Normalize(NormalizationForm.FormC)
            .Trim('/');
        var segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || segments.Any(segment => segment is "." or ".."))
        {
            throw new ProjectServiceContractException(
                "watch_logical_path_invalid",
                "Logical path contains an invalid segment.");
        }

        return string.Join('/', segments);
    }
}

internal sealed class ProjectRootWatcherSet : IDisposable
{
    private readonly List<FileSystemWatcher> watchers = new();
    private readonly BoundedWatcherAccumulator accumulator;
    private readonly Func<DateTimeOffset> clock;
    private bool disposed;

    public ProjectRootWatcherSet(
        IReadOnlyList<WatcherRegistration> registrations,
        BoundedWatcherAccumulator accumulator,
        Func<DateTimeOffset>? clock = null)
    {
        ArgumentNullException.ThrowIfNull(registrations);
        this.accumulator = accumulator ?? throw new ArgumentNullException(nameof(accumulator));
        this.clock = clock ?? (() => DateTimeOffset.UtcNow);
        foreach (var registration in registrations)
        {
            var watcher = new FileSystemWatcher(registration.PhysicalRoot)
            {
                IncludeSubdirectories = registration.IncludeSubdirectories,
                InternalBufferSize = registration.InternalBufferBytes,
                NotifyFilter = NotifyFilters.FileName |
                    NotifyFilters.DirectoryName |
                    NotifyFilters.LastWrite |
                    NotifyFilters.Size,
                EnableRaisingEvents = false
            };
            watcher.Created += OnCreated;
            watcher.Changed += OnChanged;
            watcher.Deleted += OnDeleted;
            watcher.Renamed += OnRenamed;
            watcher.Error += OnError;
            watchers.Add(watcher);
        }
    }

    public int Count => watchers.Count;

    public IReadOnlyList<(bool IncludeSubdirectories, int InternalBufferBytes)> Configuration =>
        watchers
            .Select(value => (value.IncludeSubdirectories, value.InternalBufferSize))
            .ToArray();

    public void Start()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        foreach (var watcher in watchers)
        {
            watcher.EnableRaisingEvents = true;
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        foreach (var watcher in watchers)
        {
            watcher.Dispose();
        }

        watchers.Clear();
    }

    private void OnCreated(object sender, FileSystemEventArgs args)
    {
        accumulator.Observe(WatcherHintKind.Created, args.FullPath, clock());
    }

    private void OnChanged(object sender, FileSystemEventArgs args)
    {
        accumulator.Observe(WatcherHintKind.Changed, args.FullPath, clock());
    }

    private void OnDeleted(object sender, FileSystemEventArgs args)
    {
        accumulator.Observe(WatcherHintKind.Deleted, args.FullPath, clock());
    }

    private void OnRenamed(object sender, RenamedEventArgs args)
    {
        accumulator.ObserveRename(args.OldFullPath, args.FullPath, clock());
    }

    private void OnError(object sender, ErrorEventArgs args)
    {
        accumulator.ObserveWatcherError(
            args.GetException() is InternalBufferOverflowException,
            clock());
    }
}
