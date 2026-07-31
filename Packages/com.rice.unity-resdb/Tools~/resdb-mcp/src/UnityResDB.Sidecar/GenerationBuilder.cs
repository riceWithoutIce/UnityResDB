using System.Diagnostics;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar;

internal enum FailurePoint
{
    AfterBuildingStateCommit,
    BeforeGenerationCommit,
    BeforeReadyStateCommit
}

internal interface IFailureInjector
{
    void Hit(FailurePoint point);
}

internal sealed class NoFailureInjector : IFailureInjector
{
    public static readonly NoFailureInjector Instance = new();

    private NoFailureInjector()
    {
    }

    public void Hit(FailurePoint point)
    {
    }
}

internal sealed class InjectedFailureException : IOException
{
    public InjectedFailureException(FailurePoint point)
        : base("Injected failure at " + point + ".")
    {
        Point = point;
    }

    public FailurePoint Point { get; }
}

internal sealed record GenerationBuildResult(
    string ProjectId,
    string InstanceId,
    string SettingsHash,
    string Generation,
    long Sequence,
    long AssetCount,
    long EdgeCount,
    string DatabasePath,
    bool ReusedExistingGeneration,
    GenerationBuildMetrics ImportMetrics,
    GenerationBuildTimings Timings);

internal sealed record GenerationBuildTimings(
    long SnapshotValidationMicroseconds,
    long SqliteConstructionMicroseconds,
    long SqliteFullValidationMicroseconds,
    long ConsumerPointerCommitMicroseconds,
    long TotalMicroseconds);

internal sealed record GenerationBuildMetrics(
    long SnapshotAssetRecords,
    long SnapshotEdgeRecords,
    int MaxInFlightSnapshotRecords,
    int DeltaOperationPasses,
    long DeltaOperationRecords,
    int MaxInFlightDeltaOperationRecords,
    bool GraphMaterialized,
    long BaselineManagedBytes,
    long PeakManagedBytes,
    long BaselineWorkingSetBytes,
    long PeakWorkingSetBytes,
    long BaselinePrivateBytes,
    long PeakPrivateBytes);

internal sealed class GenerationBuildMetricsCollector : ISnapshotImportObserver, IDisposable
{
    private const long SampleIntervalRecords = 1024;

    private readonly Process process = Process.GetCurrentProcess();
    private int inFlightSnapshotRecords;
    private int inFlightDeltaOperationRecords;
    private long observedImportRecords;

    public GenerationBuildMetricsCollector()
    {
        Sample();
        BaselineManagedBytes = PeakManagedBytes;
        BaselineWorkingSetBytes = PeakWorkingSetBytes;
        BaselinePrivateBytes = PeakPrivateBytes;
    }

    public long SnapshotAssetRecords { get; private set; }

    public long SnapshotEdgeRecords { get; private set; }

    public int MaxInFlightSnapshotRecords { get; private set; }

    public int DeltaOperationPasses { get; private set; }

    public long DeltaOperationRecords { get; private set; }

    public int MaxInFlightDeltaOperationRecords { get; private set; }

    public bool GraphMaterialized { get; private set; }

    public long BaselineManagedBytes { get; }

    public long PeakManagedBytes { get; private set; }

    public long BaselineWorkingSetBytes { get; }

    public long PeakWorkingSetBytes { get; private set; }

    public long BaselinePrivateBytes { get; }

    public long PeakPrivateBytes { get; private set; }

    public void BeginSnapshotAssetRecord()
    {
        SnapshotAssetRecords++;
        BeginSnapshotRecord();
    }

    public void BeginSnapshotEdgeRecord()
    {
        SnapshotEdgeRecords++;
        BeginSnapshotRecord();
    }

    public void EndSnapshotRecord()
    {
        if (inFlightSnapshotRecords <= 0)
        {
            throw new InvalidOperationException("Snapshot import metrics record scope is unbalanced.");
        }

        inFlightSnapshotRecords--;
    }

    public void BeginDeltaOperationPass()
    {
        DeltaOperationPasses++;
    }

    public void BeginDeltaOperationRecord()
    {
        DeltaOperationRecords++;
        inFlightDeltaOperationRecords++;
        MaxInFlightDeltaOperationRecords = Math.Max(
            MaxInFlightDeltaOperationRecords,
            inFlightDeltaOperationRecords);
        ObserveImportRecord();
    }

    public void EndDeltaOperationRecord()
    {
        if (inFlightDeltaOperationRecords <= 0)
        {
            throw new InvalidOperationException(
                "Delta import metrics record scope is unbalanced.");
        }

        inFlightDeltaOperationRecords--;
    }

    public void MarkGraphMaterialized()
    {
        GraphMaterialized = true;
        Sample();
    }

    public void Sample()
    {
        PeakManagedBytes = Math.Max(PeakManagedBytes, GC.GetTotalMemory(forceFullCollection: false));
        process.Refresh();
        PeakWorkingSetBytes = Math.Max(PeakWorkingSetBytes, process.WorkingSet64);
        PeakPrivateBytes = Math.Max(PeakPrivateBytes, process.PrivateMemorySize64);
    }

    public GenerationBuildMetrics Capture()
    {
        Sample();
        if (inFlightSnapshotRecords != 0 || inFlightDeltaOperationRecords != 0)
        {
            throw new InvalidOperationException("Import metrics ended with an active record.");
        }

        return new GenerationBuildMetrics(
            SnapshotAssetRecords,
            SnapshotEdgeRecords,
            MaxInFlightSnapshotRecords,
            DeltaOperationPasses,
            DeltaOperationRecords,
            MaxInFlightDeltaOperationRecords,
            GraphMaterialized,
            BaselineManagedBytes,
            PeakManagedBytes,
            BaselineWorkingSetBytes,
            PeakWorkingSetBytes,
            BaselinePrivateBytes,
            PeakPrivateBytes);
    }

    public void Dispose()
    {
        process.Dispose();
    }

    private void BeginSnapshotRecord()
    {
        inFlightSnapshotRecords++;
        MaxInFlightSnapshotRecords = Math.Max(
            MaxInFlightSnapshotRecords,
            inFlightSnapshotRecords);
        ObserveImportRecord();
    }

    private void ObserveImportRecord()
    {
        observedImportRecords++;
        if (observedImportRecords % SampleIntervalRecords == 0)
        {
            Sample();
        }
    }
}

internal sealed class GenerationBuilder
{
    public const string ConsumerVersion = "0.2.0";

    private readonly IFailureInjector failureInjector;

    public GenerationBuilder(IFailureInjector? failureInjector = null)
    {
        this.failureInjector = failureInjector ?? NoFailureInjector.Instance;
    }

    public GenerationBuildResult Build(string projectRoot)
    {
        return Build(ProjectContext.Load(projectRoot));
    }

    internal GenerationBuildResult Build(ProjectContext project)
    {
        ArgumentNullException.ThrowIfNull(project);
        using var metrics = new GenerationBuildMetricsCollector();
        var totalTimer = Stopwatch.StartNew();
        var snapshotTimer = Stopwatch.StartNew();
        var snapshot = ValidatedSnapshot.ReadActive(project, metrics);
        snapshotTimer.Stop();
        var sqliteConstructionMicroseconds = 0L;
        var sqliteFullValidationMicroseconds = 0L;
        var consumerPointerCommitMicroseconds = 0L;
        using var writerLock = AcquireWriterLock(project);
        var stateStore = new ConsumerStateStore(project);
        var existingState = stateStore.Read();
        existingState?.ValidateProject(project);
        if (existingState != null && !existingState.MatchesConsumerVersion(ConsumerVersion))
        {
            existingState = null;
        }
        var oldActive = existingState?.Active;
        string? oldDatabase = null;
        if (oldActive != null)
        {
            oldDatabase = SqliteGenerationLayout.ResolveActiveDatabasePath(project, oldActive);
            SqliteGenerationLayout.RequireDirectoryShape(project, oldDatabase);
            SqliteIndex.ValidateActive(
                oldDatabase,
                project,
                oldActive,
                ConsumerVersion);
        }

        var targetActive = ConsumerActive.FromSnapshot(snapshot);
        if (oldActive != null && string.Equals(
            oldActive.Generation,
            targetActive.Generation,
            StringComparison.Ordinal))
        {
            if (oldActive.AppliedSequence > targetActive.AppliedSequence)
            {
                throw new InvalidDataException(
                    "Consumer sequence is ahead of the selected producer head.");
            }

            if (!string.Equals(
                oldActive.AppliedHeadManifestSha256,
                snapshot.GetHeadManifestSha256(oldActive.AppliedSequence),
                StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Consumer active is not an ancestor of the selected producer chain.");
            }
        }

        CleanupStaging(project);
        var buildingCommitted = false;
        string? currentStagingDirectory = null;
        try
        {
            var applying = oldActive != null &&
                string.Equals(
                    oldActive.Generation,
                    targetActive.Generation,
                    StringComparison.Ordinal) &&
                oldActive.AppliedSequence < targetActive.AppliedSequence;
            stateStore.Commit(applying
                ? ConsumerState.Applying(project, ConsumerVersion, oldActive!)
                : ConsumerState.Building(project, ConsumerVersion, oldActive));
            buildingCommitted = true;
            failureInjector.Hit(FailurePoint.AfterBuildingStateCommit);

            var finalDatabase = SqliteGenerationLayout.GetDatabasePath(project, targetActive);
            var finalDirectory = Path.GetDirectoryName(finalDatabase) ?? throw new InvalidDataException(
                "SQLite generation path has no parent directory.");
            var reused = false;
            SqliteGraphCounts finalCounts;
            if (Directory.Exists(finalDirectory))
            {
                SqliteGenerationLayout.RequireDirectoryShape(project, finalDatabase);
                var validationTimer = Stopwatch.StartNew();
                finalCounts = SqliteIndex.Validate(finalDatabase, snapshot, ConsumerVersion);
                validationTimer.Stop();
                sqliteFullValidationMicroseconds = ToMicroseconds(validationTimer.Elapsed);
                reused = true;
            }
            else
            {
                var constructionTimer = Stopwatch.StartNew();
                var stagingRoot = GetStagingRoot(project);
                Directory.CreateDirectory(stagingRoot);
                RequireSafePath(project, stagingRoot, "SQLite staging root");
                currentStagingDirectory = UnityResDBAtomicFile.RequireUnder(
                    project.ResDbRoot,
                    Path.Combine(
                        stagingRoot,
                        snapshot.Manifest.Generation + "-" + Guid.NewGuid().ToString("N")),
                    "SQLite staging generation");
                Directory.CreateDirectory(currentStagingDirectory);
                RequireSafePath(project, currentStagingDirectory, "SQLite staging generation");
                var stagingDatabase = UnityResDBAtomicFile.RequireUnder(
                    project.ResDbRoot,
                    Path.Combine(currentStagingDirectory, "resdb.sqlite"),
                    "SQLite staging database");
                var canApplyIncrementally = oldActive != null && oldDatabase != null &&
                    string.Equals(
                        oldActive.Generation,
                        targetActive.Generation,
                        StringComparison.Ordinal) &&
                    oldActive.AppliedSequence <= targetActive.AppliedSequence &&
                    SqliteIndex.IsCurrentSchema(oldDatabase, project);
                var fromSequence = 0L;
                if (canApplyIncrementally)
                {
                    File.Copy(oldDatabase!, stagingDatabase, overwrite: false);
                    FlushGeneratedFile(stagingDatabase);
                    fromSequence = oldActive!.AppliedSequence;
                }
                else
                {
                    SqliteIndex.Create(stagingDatabase, snapshot, ConsumerVersion);
                }

                SqliteIndex.ApplyDeltas(
                    stagingDatabase,
                    snapshot,
                    fromSequence,
                    ConsumerVersion);
                failureInjector.Hit(FailurePoint.BeforeGenerationCommit);
                snapshot.EnsureProducerStateStable();

                var generationsRoot = Path.GetDirectoryName(finalDirectory) ?? throw new InvalidDataException(
                    "SQLite generations root is invalid.");
                Directory.CreateDirectory(generationsRoot);
                RequireSafePath(project, generationsRoot, "SQLite generations root");
                if (Directory.Exists(finalDirectory))
                {
                    throw new IOException(
                        "Immutable SQLite generation appeared during commit: " + finalDirectory);
                }

                Directory.Move(currentStagingDirectory, finalDirectory);
                currentStagingDirectory = null;
                SqliteGenerationLayout.RequireDirectoryShape(project, finalDatabase);
                constructionTimer.Stop();
                sqliteConstructionMicroseconds = ToMicroseconds(constructionTimer.Elapsed);
                var validationTimer = Stopwatch.StartNew();
                finalCounts = SqliteIndex.Validate(finalDatabase, snapshot, ConsumerVersion);
                validationTimer.Stop();
                sqliteFullValidationMicroseconds = ToMicroseconds(validationTimer.Elapsed);
            }

            failureInjector.Hit(FailurePoint.BeforeReadyStateCommit);
            snapshot.EnsureProducerStateStable();
            var pointerTimer = Stopwatch.StartNew();
            stateStore.Commit(ConsumerState.Ready(
                project,
                ConsumerVersion,
                targetActive));
            pointerTimer.Stop();
            consumerPointerCommitMicroseconds = ToMicroseconds(pointerTimer.Elapsed);
            totalTimer.Stop();
            return new GenerationBuildResult(
                snapshot.Manifest.ProjectId,
                snapshot.Manifest.InstanceId,
                snapshot.Manifest.SettingsHash,
                snapshot.Manifest.Generation,
                targetActive.AppliedSequence,
                finalCounts.AssetCount,
                finalCounts.EdgeCount,
                finalDatabase,
                reused,
                metrics.Capture(),
                new GenerationBuildTimings(
                    ToMicroseconds(snapshotTimer.Elapsed),
                    sqliteConstructionMicroseconds,
                    sqliteFullValidationMicroseconds,
                    consumerPointerCommitMicroseconds,
                    ToMicroseconds(totalTimer.Elapsed)));
        }
        catch (Exception error)
        {
            var simulatedCrash = error is InjectedFailureException;
            if (!simulatedCrash && currentStagingDirectory != null)
            {
                DeleteGeneratedDirectory(project, currentStagingDirectory, "failed SQLite staging generation");
            }

            if (buildingCommitted && !simulatedCrash)
            {
                try
                {
                    stateStore.Commit(ConsumerState.Failed(
                        project,
                        ConsumerVersion,
                        oldActive,
                        error));
                }
                catch (Exception stateError)
                {
                    throw new AggregateException(
                        "SQLite generation failed and consumer failure state could not be committed.",
                        error,
                        stateError);
                }
            }

            throw;
        }
    }

    private static FileStream AcquireWriterLock(ProjectContext project)
    {
        var lockPath = UnityResDBAtomicFile.RequireUnder(
            project.ResDbRoot,
            Path.Combine(project.ResDbRoot, "locks", "consumer-writer.lock"),
            "consumer writer lock");
        var parent = Path.GetDirectoryName(lockPath) ?? throw new InvalidDataException(
            "Consumer writer lock has no parent directory.");
        Directory.CreateDirectory(parent);
        RequireSafePath(project, parent, "consumer writer lock directory");
        try
        {
            return new FileStream(
                lockPath,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None,
                1,
                FileOptions.WriteThrough);
        }
        catch (IOException error)
        {
            throw new IOException(
                "Another sidecar writer owns this project's consumer lock.",
                error);
        }
    }

    private static string GetStagingRoot(ProjectContext project)
    {
        return UnityResDBAtomicFile.RequireUnder(
            project.ResDbRoot,
            Path.Combine(project.ResDbRoot, "index", "staging"),
            "SQLite staging root");
    }

    private static void CleanupStaging(ProjectContext project)
    {
        var stagingRoot = GetStagingRoot(project);
        if (!Directory.Exists(stagingRoot))
        {
            return;
        }

        RequireSafePath(project, stagingRoot, "SQLite staging root");
        foreach (var entry in Directory.EnumerateFileSystemEntries(stagingRoot))
        {
            if (!Directory.Exists(entry))
            {
                throw new InvalidDataException(
                    "SQLite staging root contains an unexpected file: " + entry);
            }

            DeleteGeneratedDirectory(project, entry, "orphan SQLite staging generation");
        }
    }

    private static void DeleteGeneratedDirectory(
        ProjectContext project,
        string path,
        string description)
    {
        var safePath = UnityResDBAtomicFile.RequireUnder(project.ResDbRoot, path, description);
        RequireSafePath(project, safePath, description);
        if (Directory.Exists(safePath))
        {
            Directory.Delete(safePath, recursive: true);
        }
    }

    private static void RequireSafePath(
        ProjectContext project,
        string path,
        string description)
    {
        UnityResDBAtomicFile.RequireNoReparsePointsBelow(
            path,
            project.ProjectRoot,
            description);
    }

    private static void FlushGeneratedFile(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.ReadWrite,
            FileShare.None,
            4096,
            FileOptions.WriteThrough);
        stream.Flush(flushToDisk: true);
    }

    private static long ToMicroseconds(TimeSpan elapsed)
    {
        return Math.Max(0L, elapsed.Ticks / 10L);
    }
}
