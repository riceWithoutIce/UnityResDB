using System.Diagnostics;
using System.Text;

namespace Rice.UnityResDB.ProjectService;

internal static class RepresentativeCaptureObservabilityContractTests
{
    private static readonly DateTimeOffset FixedNow = new(
        2026,
        9,
        7,
        8,
        0,
        0,
        TimeSpan.Zero);

    private static readonly (string Name, Action<TestContext> Run)[] Fixtures =
    {
        ("capture_phase_timer_is_exact_and_interruptible", PhaseTimerIsExactAndInterruptible),
        ("capture_progress_is_monotonic_coalesced_and_terminal", ProgressIsMonotonicCoalescedAndTerminal),
        ("capture_evidence_codec_is_strict_bounded_and_create_new", EvidenceCodecIsStrictBoundedAndCreateNew),
        ("capture_success_distinguishes_technical_and_target_miss", SuccessDistinguishesTechnicalAndTargetMiss),
        ("capture_cancellation_stops_before_next_content_stream", CancellationStopsBeforeNextContentStream),
        ("capture_publication_race_fails_closed_and_cleans_staging", PublicationRaceFailsClosedAndCleansStaging),
        ("capture_cleanup_failure_is_blocked_and_visible", CleanupFailureIsBlockedAndVisible),
        ("capture_receipt_failure_preserves_dataset_but_fails_closed", ReceiptFailurePreservesDatasetButFailsClosed),
        ("capture_deadline_joins_dispatch_with_stable_source", DeadlineJoinsDispatchWithStableSource)
    };

    public static IReadOnlyList<ContractFixtureResult> Run(ProjectServicePaths paths)
    {
        var context = new TestContext(paths);
        return Fixtures.Select(value => RunOne(context, value.Name, value.Run)).ToArray();
    }

    private static ContractFixtureResult RunOne(
        TestContext context,
        string name,
        Action<TestContext> run)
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

    private static void PhaseTimerIsExactAndInterruptible(TestContext context)
    {
        _ = context;
        var clock = new ManualClock();
        var timer = new RepresentativeCapturePhaseTimer(clock);
        for (var index = 1; index < RepresentativeCaptureContract.PhaseNames.Length - 1; index++)
        {
            clock.Advance(index);
            timer.MoveTo(RepresentativeCaptureContract.PhaseNames[index]);
        }

        clock.Advance(6);
        var success = timer.SealSuccess();
        Require(success.CaptureWallTicks == 21 &&
            success.Phases.Sum(value => value.DurationTicks) == success.CaptureWallTicks &&
            success.Phases.Take(6).All(value => value.Entered && value.Completed) &&
            success.Phases[^1].Entered && success.Phases[^1].Completed &&
            success.Phases[^1].DurationTicks == 0,
            "Successful capture timing did not preserve exact adjacent boundaries and zero cleanup.");

        var interruptedClock = new ManualClock();
        var interruptedTimer = new RepresentativeCapturePhaseTimer(interruptedClock);
        interruptedClock.Advance(3);
        interruptedTimer.BeginCleanup(completedCurrentPhase: false);
        interruptedClock.Advance(4);
        var interrupted = interruptedTimer.SealCleanup(completedNormally: false);
        var receipt = CreateResult(
            interrupted,
            RepresentativeCaptureContract.Blocked,
            "synthetic_failure",
            "cleanup_failed",
            RepresentativeCaptureDatasetBinding.Absent,
            RepresentativeCaptureContract.NoCancellation,
            0);
        receipt.Validate();
        Require(interrupted.CaptureWallTicks == 7 &&
            interrupted.Phases[0].Entered && !interrupted.Phases[0].Completed &&
            interrupted.Phases.Skip(1).Take(5).All(value => !value.Entered && value.DurationTicks == 0) &&
            interrupted.Phases[^1].Entered && !interrupted.Phases[^1].Completed,
            "Interrupted capture timing lost its partial phase or zero unentered phases.");

        var regressingClock = new ManualClock();
        var regressing = new RepresentativeCapturePhaseTimer(regressingClock);
        regressingClock.Set(-1);
        RequireThrows<InvalidOperationException>(() => regressing.Snapshot());
        RequireThrows<ProjectServiceContractException>(() =>
            RepresentativeCaptureContract.TicksForSeconds(
                ExternalControlProtocol.MaximumSafeInteger,
                RepresentativeCaptureContract.DeadlineSeconds));
    }

    private static void ProgressIsMonotonicCoalescedAndTerminal(TestContext context)
    {
        _ = context;
        var clock = new ManualClock();
        var sink = new CapturedSink();
        ManualScheduler? scheduler = null;
        var dependencies = Dependencies(
            clock,
            sink,
            callback => scheduler = new ManualScheduler(callback));
        using var session = new RepresentativeCaptureSession(ScopeSha, sink, dependencies);
        Require(sink.Statuses.Count == 1 && sink.Statuses[0].HeartbeatSequence == 1,
            "Capture startup did not publish exactly one durable status.");

        for (var index = 0; index < 100; index++)
        {
            session.AddProcessedRecord();
            session.AddSourceRead(2, 1);
        }

        Require(sink.Statuses.Count == 1,
            "Per-record memory updates performed durable writes.");
        clock.Advance(19);
        scheduler!.Fire();
        Require(sink.Statuses.Count == 1,
            "A periodic status was published before the two-second interval.");
        clock.Advance(1);
        scheduler.Fire();
        scheduler.Fire();
        Require(sink.Statuses.Count == 2 && sink.Statuses[^1].Counters.ProcessedRecords == 100,
            "Periodic status was not coalesced or did not expose current counters.");

        session.MoveTo("stable_capture");
        var cancellation = new RepresentativeCaptureCancellationState(clock);
        using var source = new CancellationTokenSource();
        Require(cancellation.Request(RepresentativeCaptureContract.UserCancellation),
            "The first cancellation source was not accepted.");
        source.Cancel();
        RequireThrows<OperationCanceledException>(() =>
            session.ThrowIfCancellationRequested(source.Token, cancellation));
        var afterFirstCancellation = sink.Statuses.Count;
        RequireThrows<OperationCanceledException>(() =>
            session.ThrowIfCancellationRequested(source.Token, cancellation));
        Require(sink.Statuses.Count == afterFirstCancellation,
            "Repeated cancellation observation published duplicate durable status.");

        session.BeginCleanup(completedCurrentPhase: false);
        clock.Advance(1);
        var result = session.CompleteCancelled();
        Require(result.Outcome == RepresentativeCaptureContract.Cancelled &&
            sink.Results.Count == 1 &&
            sink.Statuses.Select(value => value.HeartbeatSequence)
                .SequenceEqual(Enumerable.Range(1, sink.Statuses.Count).Select(value => (long)value)) &&
            sink.Statuses.Zip(sink.Statuses.Skip(1), (left, right) =>
                    left.Counters.ProcessedRecords <= right.Counters.ProcessedRecords &&
                    left.Counters.SourceContentBytesRead <= right.Counters.SourceContentBytesRead)
                .All(value => value),
            "Terminal progress was not monotonic, sequential, and durable.");

        var blockingClock = new ManualClock();
        var blockingSink = new BlockingSink();
        ManualScheduler? blockingScheduler = null;
        var blockingDependencies = Dependencies(
            blockingClock,
            blockingSink,
            callback => blockingScheduler = new ManualScheduler(callback));
        using var blockingSession = new RepresentativeCaptureSession(
            ScopeSha,
            blockingSink,
            blockingDependencies);
        blockingClock.Advance(20);
        var blockedWrite = Task.Run(() => blockingScheduler!.Fire());
        Require(blockingSink.WriteEntered.Wait(TimeSpan.FromSeconds(2)),
            "The controlled slow status write did not start.");
        for (var index = 0; index < 10; index++)
        {
            blockingScheduler!.Fire();
        }

        blockingSink.ReleaseWrite.Set();
        Require(blockedWrite.Wait(TimeSpan.FromSeconds(2)) &&
            blockingSink.StatusCount == 2 && blockingSink.MaximumConcurrentWrites == 1,
            "A slow durable status write queued timer work or allowed concurrent writers.");
    }

    private static void EvidenceCodecIsStrictBoundedAndCreateNew(TestContext context)
    {
        var project = context.CreateProject("strict-codec");
        var output = project.Output("capture");
        var paths = new RepresentativeDatasetPaths(project.Root, output);
        var store = new RepresentativeCaptureEvidenceStore(paths);
        var clock = new ManualClock();
        ManualScheduler? scheduler = null;
        var dependencies = Dependencies(
            clock,
            store,
            callback => scheduler = new ManualScheduler(callback));
        using (var session = new RepresentativeCaptureSession(ScopeSha, store, dependencies))
        {
            for (var index = 1; index < RepresentativeCaptureContract.PhaseNames.Length - 1; index++)
            {
                clock.Advance(1);
                session.MoveTo(RepresentativeCaptureContract.PhaseNames[index]);
            }

            session.MarkDatasetPublished(DatasetId, ManifestSha);
            clock.Advance(1);
            _ = session.CompleteSuccess();
        }

        _ = scheduler;
        var status = store.ReadStatus();
        var result = store.ReadResult();
        Require(status.TerminalOutcome == RepresentativeCaptureContract.TechnicalPass &&
            result.Dataset.ManifestSha256 == ManifestSha,
            "Strict capture evidence did not round-trip.");
        var originalStatus = File.ReadAllText(store.StatusPath, Encoding.UTF8);
        var duplicate = originalStatus.Replace(
            "{\"schema\":",
            "{\"schema\":\"resdb-representative-capture-status-v1\",\"schema\":",
            StringComparison.Ordinal);
        File.WriteAllText(store.StatusPath, duplicate, new UTF8Encoding(false));
        RequireThrows<ProjectServiceContractException>(() => store.ReadStatus());

        File.WriteAllText(
            store.StatusPath,
            originalStatus[..^2] + ",\"unknown_field\":0}\n",
            new UTF8Encoding(false));
        RequireThrows<ProjectServiceContractException>(() => store.ReadStatus());
        File.WriteAllText(store.StatusPath, originalStatus, new UTF8Encoding(false));
        RequireThrows<ProjectServiceContractException>(() => store.PublishResult(result));

        File.WriteAllBytes(
            store.ResultPath,
            Enumerable.Repeat((byte)'x', ExternalControlProtocol.MaximumControlBytes + 1).ToArray());
        RequireThrows<ProjectServiceContractException>(() => store.ReadResult());
    }

    private static void SuccessDistinguishesTechnicalAndTargetMiss(TestContext context)
    {
        var below = context.CreateProject("success-below");
        below.WritePair("one.asset", new byte[4]);
        var belowClock = new ManualClock();
        var belowSink = new CapturedSink();
        var belowDependencies = Dependencies(
            belowClock,
            belowSink,
            beforePhase: _ => belowClock.Advance(1),
            beforePublish: () => belowClock.Advance(1));
        _ = context.Prepare(below, below.Output("capture"), belowDependencies);
        Require(belowSink.Results.Single().Outcome == RepresentativeCaptureContract.TechnicalPass,
            "A valid capture below the target was not technical_pass.");

        var above = context.CreateProject("success-above");
        above.WritePair("one.asset", new byte[4]);
        var aboveClock = new ManualClock();
        var aboveSink = new CapturedSink();
        var aboveDependencies = Dependencies(
            aboveClock,
            aboveSink,
            beforePhase: phase => aboveClock.Advance(
                phase == "stable_capture" ? 6001 : 1),
            beforePublish: () => aboveClock.Advance(1));
        _ = context.Prepare(above, above.Output("capture"), aboveDependencies);
        var missed = aboveSink.Results.Single();
        Require(missed.Outcome == RepresentativeCaptureContract.PerformanceTargetMissed &&
            missed.Dataset.Published && missed.CaptureTargetMissed,
            "A technically valid capture above 600 seconds was not a performance target miss.");
    }

    private static void CancellationStopsBeforeNextContentStream(TestContext context)
    {
        var project = context.CreateProject("cancel-before-stream");
        project.WritePair("one.asset", new byte[4]);
        var clock = new ManualClock();
        var sink = new CapturedSink();
        using var source = new CancellationTokenSource();
        var cancellation = new RepresentativeCaptureCancellationState(clock);
        var streamAttempts = 0;
        var dependencies = Dependencies(
            clock,
            sink,
            beforeContent: _ =>
            {
                streamAttempts++;
                cancellation.Request(RepresentativeCaptureContract.UserCancellation);
                source.Cancel();
            });
        var preparer = context.CreatePreparer(dependencies);
        RequireThrows<OperationCanceledException>(() =>
            preparer.PrepareAsync(project.Options(project.Output("capture")), source.Token, cancellation)
                .GetAwaiter().GetResult());
        var result = sink.Results.Single();
        Require(streamAttempts == 1 && result.Outcome == RepresentativeCaptureContract.Cancelled &&
            result.CancellationSource == RepresentativeCaptureContract.UserCancellation &&
            !result.Dataset.Published && !Directory.Exists(project.Output("capture")) &&
            project.StagingCount("capture") == 0,
            "Cancellation opened another content stream, published a Dataset, or leaked staging.");
    }

    private static void PublicationRaceFailsClosedAndCleansStaging(TestContext context)
    {
        var project = context.CreateProject("publication-race");
        project.WritePair("one.asset", new byte[4]);
        var output = project.Output("capture");
        var sink = new CapturedSink();
        var dependencies = Dependencies(
            new ManualClock(),
            sink,
            beforePublish: () =>
            {
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, "foreign.txt"), "owned elsewhere\n");
            });
        var failure = RequireThrows<ProjectServiceContractException>(() =>
            context.Prepare(project, output, dependencies));
        Require(failure.Code == "representative_dataset_output_exists" &&
            sink.Results.Single().Outcome == RepresentativeCaptureContract.Blocked &&
            !sink.Results.Single().Dataset.Published &&
            File.Exists(Path.Combine(output, "foreign.txt")) && project.StagingCount("capture") == 0,
            "Publication race replaced foreign output or failed to clean owned staging.");
    }

    private static void CleanupFailureIsBlockedAndVisible(TestContext context)
    {
        var project = context.CreateProject("cleanup-failure");
        project.WritePair("one.asset", new byte[4]);
        var sink = new CapturedSink();
        var clock = new ManualClock();
        var dependencies = Dependencies(
            clock,
            sink,
            beforeCleanup: () =>
            {
                clock.Advance(2);
                throw new IOException("synthetic cleanup failure");
            });
        var preparer = context.CreatePreparer(
            dependencies,
            _ => throw new ProjectServiceContractException(
                "synthetic_capture_failure",
                "Synthetic capture failure."));
        var failure = RequireThrows<ProjectServiceContractException>(() =>
            preparer.PrepareAsync(project.Options(project.Output("capture")), CancellationToken.None)
                .GetAwaiter().GetResult());
        var result = sink.Results.Single();
        Require(failure.Code == "representative_dataset_cleanup_failed" &&
            result.Outcome == RepresentativeCaptureContract.Blocked &&
            result.TerminalDetail == "cleanup_failed" &&
            !result.Phases[^1].Completed && project.StagingCount("capture") == 1,
            "Cleanup failure did not remain blocked with visible incomplete owned cleanup.");
    }

    private static void ReceiptFailurePreservesDatasetButFailsClosed(TestContext context)
    {
        var project = context.CreateProject("receipt-failure");
        project.WritePair("one.asset", new byte[4]);
        var output = project.Output("capture");
        var sink = new CapturedSink { FailResultPublication = true };
        var dependencies = Dependencies(new ManualClock(), sink);
        var failure = RequireThrows<ProjectServiceContractException>(() =>
            context.Prepare(project, output, dependencies));
        Require(failure.Code == "representative_capture_result_write_failed" &&
            Directory.Exists(output) && sink.Results.Count == 0 &&
            sink.Statuses[^1].TerminalOutcome == RepresentativeCaptureContract.Blocked &&
            sink.Statuses[^1].TerminalDetail == "failed_preserved" &&
            project.StagingCount("capture") == 0,
            "Receipt failure did not preserve the committed Dataset while failing closed.");
    }

    private static void DeadlineJoinsDispatchWithStableSource(TestContext context)
    {
        var deadline = new ManualDeadline(cancelled: true);
        var clock = new ManualClock();
        RepresentativeCaptureCancellationState? observed = null;
        var exitCode = RepresentativeProjectCommandDispatcher.RunManifestPreparation(
            new[]
            {
                "--project-root", context.Root,
                "--output", Path.Combine(context.Root, "output"),
                "--root", "Assets"
            },
            clock,
            deadline,
            (_, token, cancellation) =>
            {
                observed = cancellation;
                token.ThrowIfCancellationRequested();
                throw new InvalidOperationException("The deadline token was not cancelled.");
            });
        var receiptClock = new ManualClock();
        var receiptSink = new CapturedSink();
        var receiptDependencies = Dependencies(receiptClock, receiptSink);
        using var session = new RepresentativeCaptureSession(
            ScopeSha,
            receiptSink,
            receiptDependencies);
        var deadlineState = new RepresentativeCaptureCancellationState(receiptClock);
        using var deadlineToken = new CancellationTokenSource();
        receiptClock.Advance(20);
        deadlineState.Request(RepresentativeCaptureContract.DeadlineCancellation);
        deadlineToken.Cancel();
        RequireThrows<OperationCanceledException>(() =>
            session.ThrowIfCancellationRequested(deadlineToken.Token, deadlineState));
        session.BeginCleanup(completedCurrentPhase: false);
        var deadlineResult = session.CompleteCancelled();
        Require(exitCode == 1 && deadline.Disposed &&
            observed?.Snapshot().Source == RepresentativeCaptureContract.DeadlineCancellation &&
            deadlineResult.CancellationSource == RepresentativeCaptureContract.DeadlineCancellation &&
            deadlineResult.CancellationRequestTick == 20 &&
            RepresentativeProjectCommandDispatcher.IsSupportedCommand(
                RepresentativeProjectCommandDispatcher.PrepareManifestCommand) &&
            !RepresentativeProjectCommandDispatcher.IsSupportedCommand(
                "focused-representative-observability"),
            "The deadline did not join dispatch with a stable source or changed production commands.");
    }

    private static RepresentativeCaptureDependencies Dependencies(
        ManualClock clock,
        IRepresentativeCaptureEvidenceSink sink,
        Func<Action, IRepresentativeCapturePeriodicScheduler>? schedulerFactory = null,
        Action<string>? beforePhase = null,
        Action<string>? beforeContent = null,
        Action? beforePublish = null,
        Action? beforeCleanup = null) => new(
            clock,
            _ => sink,
            schedulerFactory ?? (callback => new ManualScheduler(callback)),
            beforePhase,
            beforeContent,
            beforePublish,
            beforeCleanup);

    private static RepresentativeCaptureResult CreateResult(
        RepresentativeCaptureTimingSnapshot timing,
        string outcome,
        string reason,
        string detail,
        RepresentativeCaptureDatasetBinding dataset,
        string cancellationSource,
        long cancellationTick)
    {
        var target = RepresentativeCaptureContract.TicksForSeconds(
            timing.ClockFrequencyHz,
            RepresentativeCaptureContract.CaptureTargetSeconds);
        return new RepresentativeCaptureResult(
            RepresentativeCaptureContract.ResultSchema,
            1,
            ScopeSha,
            outcome,
            reason,
            detail,
            timing.ClockFrequencyHz,
            timing.CaptureWallTicks,
            target,
            timing.CaptureWallTicks > target,
            timing.Phases,
            new RepresentativeCaptureCounters(0, 0, 0, 0, 0, 0),
            cancellationSource,
            cancellationTick,
            dataset);
    }

    private static T RequireThrows<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T exception)
        {
            return exception;
        }

        throw new InvalidOperationException("Expected " + typeof(T).Name + ".");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidDataException(message);
        }
    }

    private static long ToMicroseconds(long ticks) =>
        checked(ticks * 1_000_000L / Stopwatch.Frequency);

    private const string ScopeSha =
        "1111111111111111111111111111111111111111111111111111111111111111";
    private const string ManifestSha =
        "2222222222222222222222222222222222222222222222222222222222222222";
    private const string DatasetId = "11111111-1111-4111-8111-111111111111";

    private sealed class TestContext
    {
        public TestContext(ProjectServicePaths paths)
        {
            Root = paths.CreateCaseRoot("representative-capture-observability");
        }

        public string Root { get; }

        public SyntheticProject CreateProject(string name) =>
            SyntheticProject.Create(Path.Combine(Root, name));

        public RepresentativeDatasetPreparer CreatePreparer(
            RepresentativeCaptureDependencies dependencies,
            Action<RepresentativeDatasetHashObservation>? afterHash = null) =>
            new(
                new Rice.UnityResDB.StableReader.StableFileReader(),
                () => FixedNow,
                () => Guid.Parse(DatasetId),
                afterHash,
                dependencies);

        public RepresentativeDatasetPrepareResult Prepare(
            SyntheticProject project,
            string output,
            RepresentativeCaptureDependencies dependencies) =>
            CreatePreparer(dependencies).PrepareAsync(
                    project.Options(output),
                    CancellationToken.None)
                .GetAwaiter().GetResult();
    }

    private sealed class SyntheticProject
    {
        private SyntheticProject(string root)
        {
            Root = root;
            AssetsRoot = Path.Combine(root, "Assets");
        }

        public string Root { get; }

        private string AssetsRoot { get; }

        public static SyntheticProject Create(string root)
        {
            Directory.CreateDirectory(Path.Combine(root, "Assets"));
            Directory.CreateDirectory(Path.Combine(root, "Packages"));
            Directory.CreateDirectory(Path.Combine(root, "ProjectSettings"));
            return new SyntheticProject(root);
        }

        public void WritePair(string relative, byte[] content)
        {
            var source = Path.Combine(AssetsRoot, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(source) ?? AssetsRoot);
            File.WriteAllBytes(source, content);
            File.WriteAllText(
                source + ".meta",
                "fileFormatVersion: 2\nguid: aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\n" +
                "DefaultImporter:\n  externalObjects: {}\n",
                new UTF8Encoding(false));
        }

        public RepresentativeDatasetPrepareOptions Options(string output) => new(
            Root,
            output,
            new[] { "Assets" },
            Array.Empty<string>());

        public string Output(string capture) => Path.Combine(
            Root,
            "Library",
            "ResDB",
            "reports",
            "representative-project-entry-v1",
            capture,
            "dataset");

        public int StagingCount(string capture)
        {
            var captureRoot = Path.GetDirectoryName(Output(capture))!;
            return !Directory.Exists(captureRoot)
                ? 0
                : Directory.EnumerateDirectories(
                        captureRoot,
                        ".dataset.representative-staging-*",
                        SearchOption.TopDirectoryOnly)
                    .Count();
        }
    }

    private sealed class ManualClock : IIndexJobMonotonicClock
    {
        public long Frequency => 10;

        public long Timestamp { get; private set; }

        public long GetTimestamp() => Timestamp;

        public void Advance(long ticks) => Timestamp = checked(Timestamp + ticks);

        public void Set(long timestamp) => Timestamp = timestamp;
    }

    private sealed class ManualScheduler : IRepresentativeCapturePeriodicScheduler
    {
        private readonly Action callback;

        public ManualScheduler(Action callback)
        {
            this.callback = callback;
        }

        public bool Disposed { get; private set; }

        public void Fire()
        {
            if (!Disposed)
            {
                callback();
            }
        }

        public void Dispose() => Disposed = true;
    }

    private sealed class CapturedSink : IRepresentativeCaptureEvidenceSink
    {
        public List<RepresentativeCaptureStatus> Statuses { get; } = new();

        public List<RepresentativeCaptureResult> Results { get; } = new();

        public bool FailResultPublication { get; init; }

        public void PublishStatus(RepresentativeCaptureStatus status)
        {
            status.Validate();
            Statuses.Add(status);
        }

        public void PublishResult(RepresentativeCaptureResult result)
        {
            result.Validate();
            if (FailResultPublication)
            {
                throw new IOException("synthetic result publication failure");
            }

            Results.Add(result);
        }
    }

    private sealed class BlockingSink : IRepresentativeCaptureEvidenceSink
    {
        private int concurrentWrites;
        private int maximumConcurrentWrites;
        private int statusCount;

        public ManualResetEventSlim WriteEntered { get; } = new(false);

        public ManualResetEventSlim ReleaseWrite { get; } = new(false);

        public int StatusCount => Volatile.Read(ref statusCount);

        public int MaximumConcurrentWrites => Volatile.Read(ref maximumConcurrentWrites);

        public void PublishStatus(RepresentativeCaptureStatus status)
        {
            status.Validate();
            var concurrent = Interlocked.Increment(ref concurrentWrites);
            UpdateMaximum(concurrent);
            try
            {
                var count = Interlocked.Increment(ref statusCount);
                if (count == 2)
                {
                    WriteEntered.Set();
                    if (!ReleaseWrite.Wait(TimeSpan.FromSeconds(2)))
                    {
                        throw new TimeoutException("Controlled status write was not released.");
                    }
                }
            }
            finally
            {
                Interlocked.Decrement(ref concurrentWrites);
            }
        }

        public void PublishResult(RepresentativeCaptureResult result)
        {
            result.Validate();
        }

        private void UpdateMaximum(int value)
        {
            while (true)
            {
                var observed = Volatile.Read(ref maximumConcurrentWrites);
                if (observed >= value ||
                    Interlocked.CompareExchange(ref maximumConcurrentWrites, value, observed) == observed)
                {
                    return;
                }
            }
        }
    }

    private sealed class ManualDeadline : IRepresentativeCaptureDeadline
    {
        private readonly CancellationTokenSource source = new();

        public ManualDeadline(bool cancelled)
        {
            if (cancelled)
            {
                source.Cancel();
            }
        }

        public CancellationToken Token => source.Token;

        public bool Disposed { get; private set; }

        public void Dispose()
        {
            Disposed = true;
            source.Dispose();
        }
    }
}
