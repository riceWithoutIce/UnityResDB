using System.Diagnostics;

namespace Rice.UnityResDB.ProjectService;

internal sealed record WatcherAggregationObservation(
    int RecursiveWatcherCount,
    int FixtureDirectoryCount,
    long ConcurrentSignals,
    int MaximumRetainedPaths,
    bool SourceMetaPaired,
    bool ActualWatcherSmokeObserved,
    bool StickyBulkDiscardedDetails,
    bool QuietWindowReset);

internal sealed record WatcherContractExecution(
    IReadOnlyList<ContractFixtureResult> Fixtures,
    WatcherAggregationObservation Observation);

internal static class WatcherContractTests
{
    private static readonly (string Name, Action<WatcherTestContext> Run)[] Fixtures =
    {
        ("one_recursive_watcher_per_non_overlapping_root", OneRecursiveWatcherPerRoot),
        ("actual_watcher_emits_bounded_dirty_hint", ActualWatcherEmitsDirtyHint),
        ("source_and_meta_pair_without_source_io", SourceAndMetaPair),
        ("rename_delete_create_intents_collapse", RenameDeleteCreateCollapse),
        ("detailed_capacity_promotes_sticky_bulk", CapacityPromotesStickyBulk),
        ("event_rate_promotes_sticky_bulk", EventRatePromotesStickyBulk),
        ("overflow_and_directory_promote_full_reconcile", OverflowAndDirectoryPromoteFull),
        ("concurrent_callbacks_remain_bounded", ConcurrentCallbacksRemainBounded),
        ("invalid_path_promotes_bulk_without_escape", InvalidPathPromotesBulk),
        ("quiet_window_seals_and_resets", QuietWindowSealsAndResets)
    };

    public static WatcherContractExecution Run(ProjectServicePaths paths)
    {
        var context = new WatcherTestContext(paths);
        var results = Fixtures
            .Select(value => RunOne(context, value.Name, value.Run))
            .ToArray();
        return new WatcherContractExecution(
            results,
            new WatcherAggregationObservation(
                context.RecursiveWatcherCount,
                context.FixtureDirectoryCount,
                context.ConcurrentSignals,
                context.MaximumRetainedPaths,
                context.SourceMetaPaired,
                context.ActualWatcherSmokeObserved,
                context.StickyBulkDiscardedDetails,
                context.QuietWindowReset));
    }

    private static ContractFixtureResult RunOne(
        WatcherTestContext context,
        string name,
        Action<WatcherTestContext> run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            run(context);
            stopwatch.Stop();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch.ElapsedTicks), null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void OneRecursiveWatcherPerRoot(WatcherTestContext context)
    {
        var fixture = CreateWatcherProject(context, "watcher-plan", directoryCount: 512);
        var assetsNested = Path.Combine(fixture.AssetsRoot, "Deep", "Nested");
        Directory.CreateDirectory(assetsNested);
        var registrations = WatcherRegistrationPlanner.Create(
            fixture.ProjectRoot,
            new[]
            {
                new WatchRootInput("Assets", fixture.AssetsRoot),
                new WatchRootInput("Assets/Deep/Nested", assetsNested),
                new WatchRootInput("Packages/com.example.one", fixture.PackageOneRoot)
            },
            maximumWatchers: 2,
            internalBufferBytes: 16 * 1024);
        Require(registrations.Count == 2,
            "Nested roots created another recursive Watcher.");
        var accumulator = CreateAccumulator(registrations);
        using var watcherSet = new ProjectRootWatcherSet(registrations, accumulator);
        Require(
            watcherSet.Count == 2 &&
            watcherSet.Configuration.All(value =>
                value.IncludeSubdirectories && value.InternalBufferBytes == 16 * 1024),
            "Watcher configuration was not fixed and recursive per root.");

        var limitException = RequireThrows<ProjectServiceContractException>(() =>
            WatcherRegistrationPlanner.Create(
                fixture.ProjectRoot,
                new[]
                {
                    new WatchRootInput("Assets", fixture.AssetsRoot),
                    new WatchRootInput("Packages/com.example.one", fixture.PackageOneRoot),
                    new WatchRootInput("Packages/com.example.two", fixture.PackageTwoRoot)
                },
                maximumWatchers: 2,
                internalBufferBytes: 16 * 1024));
        Require(limitException.Code == "watch_root_limit_exceeded",
            "Watcher root overflow used the wrong failure classification.");
        context.RecursiveWatcherCount = registrations.Count;
        context.FixtureDirectoryCount = fixture.DirectoryCount;
    }

    private static void ActualWatcherEmitsDirtyHint(WatcherTestContext context)
    {
        var fixture = CreateWatcherProject(context, "watcher-smoke", directoryCount: 0);
        var registrations = WatcherRegistrationPlanner.Create(
            fixture.ProjectRoot,
            new[] { new WatchRootInput("Assets", fixture.AssetsRoot) },
            maximumWatchers: 1,
            internalBufferBytes: 8 * 1024);
        var accumulator = CreateAccumulator(registrations);
        var observed = DateTimeOffset.Parse("2026-07-27T07:00:00Z");
        using (var watcherSet = new ProjectRootWatcherSet(
            registrations,
            accumulator,
            () => observed))
        {
            watcherSet.Start();
            File.WriteAllText(Path.Combine(fixture.AssetsRoot, "WatcherProbe.asset"), "probe\n");
            Require(
                SpinWait.SpinUntil(
                    () => accumulator.Snapshot().Dirty,
                    TimeSpan.FromSeconds(5)),
                "Windows FileSystemWatcher did not emit a bounded dirty hint.");
        }

        Require(accumulator.TrySeal(observed.AddMilliseconds(101), out var batch),
            "Actual Watcher hint did not seal after the quiet window.");
        Require(
            batch != null &&
            batch.Selection == ReconcileSelection.Targeted &&
            batch.Paths.Count == 1 &&
            batch.Paths[0].ResourcePath == "Assets/WatcherProbe.asset",
            "Actual Watcher hint escaped targeted bounded aggregation.");
        context.ActualWatcherSmokeObserved = true;
    }

    private static void SourceAndMetaPair(WatcherTestContext context)
    {
        var fixture = CreateWatcherProject(context, "source-meta-pair", directoryCount: 0);
        var registrations = AssetsRegistration(fixture);
        var accumulator = CreateAccumulator(registrations);
        var observed = DateTimeOffset.Parse("2026-07-27T08:00:00Z");
        var source = Path.Combine(fixture.AssetsRoot, "Missing", "Example.mat");
        accumulator.Observe(WatcherHintKind.Changed, source, observed);
        accumulator.Observe(WatcherHintKind.Changed, source + ".meta", observed.AddMilliseconds(1));
        accumulator.Observe(WatcherHintKind.Changed, source, observed.AddMilliseconds(2));
        Require(!File.Exists(source) && !File.Exists(source + ".meta"),
            "Source/meta fixture unexpectedly created watched files.");
        Require(!accumulator.TrySeal(observed.AddMilliseconds(50), out _),
            "Accumulator sealed before its quiet window.");
        Require(accumulator.TrySeal(observed.AddMilliseconds(103), out var batch),
            "Source/meta pair did not seal.");
        Require(
            batch != null &&
            batch.Paths.Count == 1 &&
            batch.Paths[0].ResourcePath == "Assets/Missing/Example.mat" &&
            batch.Paths[0].SourceObserved &&
            batch.Paths[0].MetaObserved &&
            batch.Paths[0].Operations == DirtyOperations.Changed,
            "Source and meta hints did not collapse into one resource record.");
        context.SourceMetaPaired = true;
    }

    private static void RenameDeleteCreateCollapse(WatcherTestContext context)
    {
        var fixture = CreateWatcherProject(context, "rename-collapse", directoryCount: 0);
        var accumulator = CreateAccumulator(AssetsRegistration(fixture));
        var observed = DateTimeOffset.Parse("2026-07-27T09:00:00Z");
        var oldPath = Path.Combine(fixture.AssetsRoot, "Old.prefab");
        var newPath = Path.Combine(fixture.AssetsRoot, "New.prefab");
        accumulator.ObserveRename(oldPath, newPath, observed);
        accumulator.Observe(WatcherHintKind.Deleted, oldPath, observed.AddMilliseconds(1));
        accumulator.Observe(WatcherHintKind.Created, newPath, observed.AddMilliseconds(2));
        Require(accumulator.TrySeal(observed.AddMilliseconds(103), out var batch),
            "Rename intent did not seal.");
        var sealedBatch = batch ?? throw new InvalidOperationException(
            "Rename intent produced no sealed batch.");
        Require(sealedBatch.Paths.Count == 2,
            "Rename intent retained more or fewer than two endpoints.");
        var oldRecord = sealedBatch.Paths.Single(
            value => value.ResourcePath == "Assets/Old.prefab");
        var newRecord = sealedBatch.Paths.Single(
            value => value.ResourcePath == "Assets/New.prefab");
        Require(
            oldRecord.Operations.HasFlag(DirtyOperations.Deleted) &&
            oldRecord.Operations.HasFlag(DirtyOperations.RenamedFrom) &&
            newRecord.Operations.HasFlag(DirtyOperations.Created) &&
            newRecord.Operations.HasFlag(DirtyOperations.RenamedTo),
            "Rename/create/delete operations did not collapse deterministically.");
    }

    private static void CapacityPromotesStickyBulk(WatcherTestContext context)
    {
        var fixture = CreateWatcherProject(context, "capacity-bulk", directoryCount: 0);
        var registrations = AssetsRegistration(fixture);
        var accumulator = new BoundedWatcherAccumulator(
            registrations,
            maximumDetailedPaths: 4,
            maximumEventsPerWindow: 100,
            quietWindow: TimeSpan.FromMilliseconds(100));
        var observed = DateTimeOffset.Parse("2026-07-27T10:00:00Z");
        for (var index = 0; index < 5; index++)
        {
            accumulator.Observe(
                WatcherHintKind.Changed,
                Path.Combine(fixture.AssetsRoot, $"Asset{index:D2}.asset"),
                observed.AddMilliseconds(index));
        }

        var bulk = accumulator.Snapshot();
        Require(
            bulk.BulkDirty &&
            bulk.RetainedPathCount == 0 &&
            bulk.MaximumRetainedPathCount == 4 &&
            bulk.Reasons.SequenceEqual(new[] { BulkDirtyReason.DetailedPathCapacity }),
            "Detailed-path capacity did not discard retained details.");
        var later = observed.AddSeconds(1);
        accumulator.Observe(
            WatcherHintKind.Created,
            Path.Combine(fixture.AssetsRoot, "Later.asset"),
            later);
        var stillBulk = accumulator.Snapshot();
        Require(
            stillBulk.BulkDirty &&
            stillBulk.RetainedPathCount == 0 &&
            stillBulk.LastObservedUtc == later,
            "Sticky bulk retained later details or failed to update stability time.");
        Require(accumulator.TrySeal(later.AddMilliseconds(101), out var batch),
            "Sticky bulk did not seal.");
        Require(
            batch != null &&
            batch.Selection == ReconcileSelection.Full &&
            batch.Paths.Count == 0,
            "Sticky bulk did not select detail-free full reconciliation.");
        context.StickyBulkDiscardedDetails = true;
    }

    private static void EventRatePromotesStickyBulk(WatcherTestContext context)
    {
        var fixture = CreateWatcherProject(context, "event-rate-bulk", directoryCount: 0);
        var accumulator = new BoundedWatcherAccumulator(
            AssetsRegistration(fixture),
            maximumDetailedPaths: 16,
            maximumEventsPerWindow: 10,
            quietWindow: TimeSpan.FromMilliseconds(100));
        var observed = DateTimeOffset.Parse("2026-07-27T11:00:00Z");
        var path = Path.Combine(fixture.AssetsRoot, "Repeated.asset");
        for (var index = 0; index < 11; index++)
        {
            accumulator.Observe(WatcherHintKind.Changed, path, observed.AddTicks(index));
        }

        var snapshot = accumulator.Snapshot();
        Require(
            snapshot.BulkDirty &&
            snapshot.RetainedPathCount == 0 &&
            snapshot.Reasons.Contains(BulkDirtyReason.EventRate),
            "Event-rate threshold did not promote repeated-path traffic to bulk.");
    }

    private static void OverflowAndDirectoryPromoteFull(WatcherTestContext context)
    {
        var fixture = CreateWatcherProject(context, "overflow-directory", directoryCount: 0);
        var registrations = AssetsRegistration(fixture);
        var observed = DateTimeOffset.Parse("2026-07-27T12:00:00Z");
        var overflow = CreateAccumulator(registrations);
        overflow.ObserveWatcherError(bufferOverflow: true, observed);
        Require(
            overflow.Snapshot().Reasons.Contains(BulkDirtyReason.WatcherOverflow),
            "Watcher overflow did not become bulk dirty.");

        var directory = CreateAccumulator(registrations);
        directory.ObserveDirectoryChange(observed);
        Require(
            directory.Snapshot().Reasons.Contains(BulkDirtyReason.DirectoryChange),
            "Directory hint did not become bulk dirty.");

        var error = CreateAccumulator(registrations);
        error.ObserveWatcherError(bufferOverflow: false, observed);
        Require(
            error.Snapshot().Reasons.Contains(BulkDirtyReason.WatcherError),
            "Watcher error did not become bulk dirty.");
    }

    private static void ConcurrentCallbacksRemainBounded(WatcherTestContext context)
    {
        const int signalCount = 100_000;
        const int retainedLimit = 128;
        var fixture = CreateWatcherProject(context, "concurrent-bounded", directoryCount: 0);
        var accumulator = new BoundedWatcherAccumulator(
            AssetsRegistration(fixture),
            retainedLimit,
            maximumEventsPerWindow: 200_000,
            quietWindow: TimeSpan.FromMilliseconds(100));
        var observed = DateTimeOffset.Parse("2026-07-27T13:00:00Z");
        Parallel.For(0, signalCount, index =>
            accumulator.Observe(
                WatcherHintKind.Changed,
                Path.Combine(fixture.AssetsRoot, $"Bulk{index:D6}.asset"),
                observed.AddTicks(index)));
        var snapshot = accumulator.Snapshot();
        Require(
            snapshot.BulkDirty &&
            snapshot.EventCount == signalCount &&
            snapshot.RetainedPathCount == 0 &&
            snapshot.MaximumRetainedPathCount <= retainedLimit &&
            snapshot.Reasons.Contains(BulkDirtyReason.DetailedPathCapacity),
            "Concurrent callbacks exceeded retained-path capacity.");
        context.ConcurrentSignals = signalCount;
        context.MaximumRetainedPaths = snapshot.MaximumRetainedPathCount;
    }

    private static void InvalidPathPromotesBulk(WatcherTestContext context)
    {
        var fixture = CreateWatcherProject(context, "invalid-path", directoryCount: 0);
        var accumulator = CreateAccumulator(AssetsRegistration(fixture));
        var outside = Path.Combine(fixture.ProjectRoot, "ProjectSettings", "Outside.asset");
        accumulator.Observe(
            WatcherHintKind.Changed,
            outside,
            DateTimeOffset.Parse("2026-07-27T14:00:00Z"));
        var snapshot = accumulator.Snapshot();
        Require(
            snapshot.BulkDirty &&
            snapshot.RetainedPathCount == 0 &&
            snapshot.Reasons.Contains(BulkDirtyReason.InvalidPath),
            "Outside callback path escaped instead of promoting bulk dirty.");
        Require(!File.Exists(outside), "Invalid callback path created a file.");
    }

    private static void QuietWindowSealsAndResets(WatcherTestContext context)
    {
        var fixture = CreateWatcherProject(context, "quiet-reset", directoryCount: 0);
        var accumulator = CreateAccumulator(AssetsRegistration(fixture));
        var observed = DateTimeOffset.Parse("2026-07-27T15:00:00Z");
        accumulator.Observe(
            WatcherHintKind.Created,
            Path.Combine(fixture.AssetsRoot, "First.asset"),
            observed);
        Require(!accumulator.TrySeal(observed.AddMilliseconds(99), out _),
            "Quiet window sealed one millisecond early.");
        Require(accumulator.TrySeal(observed.AddMilliseconds(100), out var batch),
            "Quiet window did not seal at its boundary.");
        Require(batch != null && batch.Selection == ReconcileSelection.Targeted,
            "Quiet window selected the wrong reconcile mode.");
        var reset = accumulator.Snapshot();
        Require(
            !reset.Dirty &&
            !reset.BulkDirty &&
            reset.EventCount == 0 &&
            reset.RetainedPathCount == 0 &&
            reset.Reasons.Count == 0,
            "Sealed accumulator did not reset its active window.");
        context.QuietWindowReset = true;
    }

    private static BoundedWatcherAccumulator CreateAccumulator(
        IReadOnlyList<WatcherRegistration> registrations)
    {
        return new BoundedWatcherAccumulator(
            registrations,
            maximumDetailedPaths: 64,
            maximumEventsPerWindow: 1024,
            quietWindow: TimeSpan.FromMilliseconds(100));
    }

    private static IReadOnlyList<WatcherRegistration> AssetsRegistration(
        WatcherProjectFixture fixture)
    {
        return WatcherRegistrationPlanner.Create(
            fixture.ProjectRoot,
            new[] { new WatchRootInput("Assets", fixture.AssetsRoot) },
            maximumWatchers: 1,
            internalBufferBytes: 8 * 1024);
    }

    private static WatcherProjectFixture CreateWatcherProject(
        WatcherTestContext context,
        string name,
        int directoryCount)
    {
        var caseRoot = context.Paths.CreateCaseRoot(name);
        var projectRoot = Path.Combine(caseRoot, "Project");
        var assetsRoot = Path.Combine(projectRoot, "Assets");
        var packagesRoot = Path.Combine(projectRoot, "Packages");
        var packageOneRoot = Path.Combine(packagesRoot, "com.example.one");
        var packageTwoRoot = Path.Combine(packagesRoot, "com.example.two");
        Directory.CreateDirectory(assetsRoot);
        Directory.CreateDirectory(packageOneRoot);
        Directory.CreateDirectory(packageTwoRoot);
        Directory.CreateDirectory(Path.Combine(projectRoot, "ProjectSettings"));
        for (var index = 0; index < directoryCount; index++)
        {
            Directory.CreateDirectory(Path.Combine(assetsRoot, "Wide", $"D{index:D4}"));
        }

        return new WatcherProjectFixture(
            projectRoot,
            assetsRoot,
            packageOneRoot,
            packageTwoRoot,
            directoryCount);
    }

    private static TException RequireThrows<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException exception)
        {
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return (long)Math.Round(
            elapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private sealed class WatcherTestContext
    {
        public WatcherTestContext(ProjectServicePaths paths)
        {
            Paths = paths;
        }

        public ProjectServicePaths Paths { get; }

        public int RecursiveWatcherCount { get; set; }

        public int FixtureDirectoryCount { get; set; }

        public long ConcurrentSignals { get; set; }

        public int MaximumRetainedPaths { get; set; }

        public bool SourceMetaPaired { get; set; }

        public bool ActualWatcherSmokeObserved { get; set; }

        public bool StickyBulkDiscardedDetails { get; set; }

        public bool QuietWindowReset { get; set; }
    }

    private sealed record WatcherProjectFixture(
        string ProjectRoot,
        string AssetsRoot,
        string PackageOneRoot,
        string PackageTwoRoot,
        int DirectoryCount);
}
