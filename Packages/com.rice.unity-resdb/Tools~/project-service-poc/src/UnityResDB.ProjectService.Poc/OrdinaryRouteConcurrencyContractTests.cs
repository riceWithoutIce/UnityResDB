#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class OrdinaryRouteConcurrencyHarnessControl
{
    internal static readonly AsyncLocal<IndexWorkerLimits?> Limits = new();
    internal static readonly AsyncLocal<Func<string, CancellationToken, IDisposable>?> EnterProvider = new();
    internal static readonly AsyncLocal<Func<string, CancellationToken, Task>?> MetaStarted = new();
}

internal static class OrdinaryRouteConcurrencyContractTests
{
    private const string Target = "92000000000000000000000000000999";
    private const string Header = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1 &1\nGameObject:\n";
    private static readonly List<object> observations = new();
    private static int generatedPairs;
    private static long generatedBytes;

    public static int Run(ProjectServicePaths paths)
    {
        FullRebuildMetaCoverageContractTests.PrepareV2Configuration(paths);
        var primary = new List<ContractFixtureResult>();
        var groups = new Dictionary<string, IReadOnlyList<ContractFixtureResult>>();
        var cases = new (string Name, Action Run)[]
        {
            ("v2_zero_and_one_resource", () => { RunCandidate(paths, "zero", 0, 2, 4); RunCandidate(paths, "one", 1, 2, 4); }),
            ("v2_serial_parallel_equivalence_and_inverted_completion", () => Equivalence(paths)),
            ("v2_parser_and_open_attempt_serial_fallback", () => Fallback(paths)),
            ("v2_four_open_yaml_meta_attempts_and_queued_terminals", () => OpenAttempts(paths)),
            ("v2_identity_only_overlaps_ordinary_workers", () => IdentityOverlap(paths)),
            ("v2_identity_failure_cancels_and_joins_ordinary_workers", IdentityFailureJoins),
            ("v2_deferred_v4_boundaries_and_default_governor", () => LaneBoundaries()),
            ("v2_fatal_parse_cancels_blocked_sibling_and_stops_admission", () => Failure(paths, "parse")),
            ("v2_source_stability_failure_preserves_prior_and_joins", () => StabilityFailure(paths)),
            ("v2_external_cancellation_joins_before_disposal", () => Failure(paths, "cancel")),
            ("v2_writer_fault_joins_blocked_sibling_preserves_prior", () => Failure(paths, "writer")),
            ("repair_f1_deferred_policy_mode_threshold_manifest_matrix", DeferredPolicyMatrix),
            ("repair_f1_shared_manifest_policy_drains_nondefault_deferred", DeferredPolicyDrain),
            ("repair_f2_timing_overlap_second_route_completes_first", () => RouteTiming("second_first")),
            ("repair_f2_timing_overlap_first_route_completes_first", () => RouteTiming("first_first")),
            ("repair_f2_timing_disjoint_routes", () => RouteTiming("disjoint")),
            ("repair_f2_timing_nonparser_completion_is_ignored", () => RouteTiming("nonparser")),
            ("repair_f2_timing_unfinished_route_remains_incomplete", () => RouteTiming("unfinished")),
            ("repair_f2_timing_cross_stage_overlap_remains_nonadditive", () => RouteTiming("cross_stage"))
        };
        foreach (var item in cases)
        {
            try { item.Run(); primary.Add(new(item.Name, true, 0, null)); }
            catch (Exception exception) { primary.Add(new(item.Name, false, 0, exception.ToString())); }
            finally
            {
                OrdinaryRouteConcurrencyHarnessControl.Limits.Value = null;
                OrdinaryRouteConcurrencyHarnessControl.EnterProvider.Value = null;
                OrdinaryRouteConcurrencyHarnessControl.MetaStarted.Value = null;
                Aggregator.CandidateWriteCostHarnessControl.BeforeWriterBatchCommit.Value = null;
            }
            Print("primary", primary[^1]);
        }
        groups["primary"] = primary;
        groups["governor"] = GlobalCapacityGovernorContractTests.RunFocused(paths);
        groups["meta_coverage"] = FullRebuildMetaCoverageContractTests.RunOrdinaryConcurrencyFocused(paths);
        groups["ordinary_single_stream"] = IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused(paths);
        foreach (var group in groups.Where(value => value.Key != "primary"))
            foreach (var result in group.Value) Print(group.Key, result);
        var complete = groups["primary"].Count == 19 && groups["governor"].Count == 12 &&
            groups["meta_coverage"].Count == 3 && groups["ordinary_single_stream"].Count == 9 &&
            groups.Values.SelectMany(value => value).All(value => value.Passed);
        var evidence = new
        {
            schema = "unity-resdb-ordinary-route-concurrency-v1",
            repository_identity = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"),
            source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
            complete, groups, observations, generatedPairs, generatedBytes,
            claim = "actual generated v2 route correctness and bounded overlap only; no real-project performance or release acceptance"
        };
        File.WriteAllBytes(Path.Combine(paths.RunRoot, "ordinary-route-concurrency.json"), JsonSerializer.SerializeToUtf8Bytes(evidence));
        return complete ? 0 : 1;
    }

    private static void Print(string group, ContractFixtureResult result)
    {
        Console.WriteLine($"ORDINARY_CONCURRENCY|{group}|{result.Name}|{(result.Passed ? "passed" : "failed")}");
        if (!result.Passed) Console.Error.WriteLine(result.Difference);
    }

    private static IndexWorkerLimits Limits(int parsers, int attempts) => new(
        ParserConcurrency: parsers, AggregatorChannelCapacity: 1, MaximumOpenAttempts: attempts,
        MaximumFactCountPerBatch: 2, MaximumFactBytesPerBatch: 65536,
        MaximumTargetCatalogEntriesPerBatch: 16, MaximumTargetCatalogBytesPerBatch: 65536,
        MaximumInputBytes: 16777216, MaximumSourceBytes: 1048576,
        MaximumWorkingSetBytes: 4L * 1024 * 1024 * 1024, MinimumAvailableMemoryBytes: 0,
        MaximumWorkerCpuMilliCores: 0, CpuSampleWindowMilliseconds: 30000,
        MinimumLaunchDiskBytes: 0, MinimumAvailableDiskBytes: 0,
        MaximumCandidateDatabaseBytes: 1073741824, FullBuildTargetMilliseconds: 300000,
        MaximumElapsedMilliseconds: 600000, YamlFileTimeoutMilliseconds: 0,
        HeartbeatIntervalMilliseconds: 100, CancellationGraceMilliseconds: 5000, ArtificialFileDelayMilliseconds: 0);

    private static FastRouteIntegrationContractTests.ProductionFixture Fixture(ProjectServicePaths paths,
        string name, ISourceEpochProductionObserver observer, int parsers = 2, int attempts = 4)
    {
        OrdinaryRouteConcurrencyHarnessControl.Limits.Value = Limits(parsers, attempts);
        return new(paths, "concurrency-" + name, observer, deferLargeYaml: true,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
    }

    private static string GuidFor(int index) => (9200 + index).ToString("x32");
    private static string PathFor(int index) => $"Assets/{index:D2}.asset";
    private static string Yaml(int index) => Header +
        "  m_Target: {fileID: 21, guid: " + Target + ", type: 2}\n" +
        "  m_Name: " + new string('x', index % 2 == 0 ? 17000 : 7) + "\n";
    private static string Meta(string guid) => "fileFormatVersion: 2\nguid: " + guid +
        "\nNativeFormatImporter:\n  externalObjects:\n  - first:\n      type: UnityEngine.Material\n" +
        "      assembly: UnityEngine.CoreModule\n      name: Generated\n    second: {fileID: 21, guid: " + Target + ", type: 2}\n";

    private static void Add(FastRouteIntegrationContractTests.ProductionFixture fixture, int index, bool malformed = false)
    {
        var yaml = malformed ? Header + "  duplicate: 1\n  duplicate: 2\n" : Yaml(index);
        fixture.AddMissingMeta(PathFor(index), Encoding.UTF8.GetBytes(yaml));
        fixture.WriteRawMeta(PathFor(index), Meta(GuidFor(index)));
        generatedPairs++;
        generatedBytes += Encoding.UTF8.GetByteCount(yaml) + Encoding.UTF8.GetByteCount(Meta(GuidFor(index)));
        Require(generatedPairs <= 256 && generatedBytes <= 16777216 && Encoding.UTF8.GetByteCount(yaml) <= 1048576,
            "Generated corpus exceeded its bound.");
    }

    private sealed class Observation : ISourceEpochProductionObserver
    {
        internal readonly List<string> Completed = new();
        internal int ActiveProviders;
        internal Action<SourceEpochProductionObservation>? Callback;
        public void Observe(SourceEpochProductionObservation observation)
        {
            if (observation.Phase is SourceEpochProductionPhases.AggregatorCompleted or SourceEpochProductionPhases.SessionDisposed)
                Require(Volatile.Read(ref ActiveProviders) == 0, "Shared state reached terminal/disposal with a live Provider.");
            if (observation.Phase == SourceEpochProductionPhases.RouteCompleted)
                lock (Completed) Completed.Add(observation.LogicalPath!);
            Callback?.Invoke(observation);
        }
    }

    private sealed class Exit(Action exit) : IDisposable { public void Dispose() => exit(); }
    private static readonly TimeSpan WaitBound = TimeSpan.FromSeconds(10);
    private static TaskCompletionSource<bool> Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static Aggregator.StagingDatabaseSnapshot RunCandidate(ProjectServicePaths paths, string name,
        int count, int parsers, int attempts, bool invert = false, bool metaOverlap = false)
    {
        var observer = new Observation();
        using var fixture = Fixture(paths, name, observer, parsers, attempts);
        for (var index = 0; index < count; index++) Add(fixture, index);
        var twoEntered = Signal();
        var secondCompleted = Signal();
        var twoMetas = Signal();
        var starts = 0;
        var metas = 0;
        var peak = 0;
        observer.Callback = observation =>
        {
            if (observation.Phase == SourceEpochProductionPhases.RouteCompleted && observation.LogicalPath == PathFor(1))
                secondCompleted.TrySetResult(true);
        };
        OrdinaryRouteConcurrencyHarnessControl.EnterProvider.Value = (path, token) =>
        {
            var active = Interlocked.Increment(ref observer.ActiveProviders);
            lock (observer) peak = Math.Max(peak, active);
            if (Interlocked.Increment(ref starts) == 2) twoEntered.TrySetResult(true);
            try
            {
                if (invert && (path == PathFor(0) || path == PathFor(1)))
                {
                    twoEntered.Task.WaitAsync(WaitBound, token).GetAwaiter().GetResult();
                    if (path == PathFor(0)) secondCompleted.Task.WaitAsync(WaitBound, token).GetAwaiter().GetResult();
                }
            }
            catch { Interlocked.Decrement(ref observer.ActiveProviders); throw; }
            return new Exit(() => Interlocked.Decrement(ref observer.ActiveProviders));
        };
        if (metaOverlap) OrdinaryRouteConcurrencyHarnessControl.MetaStarted.Value = async (path, token) =>
        {
            if (path != PathFor(0) && path != PathFor(1)) return;
            if (Interlocked.Increment(ref metas) == 2) twoMetas.TrySetResult(true);
            await twoMetas.Task.WaitAsync(WaitBound, token);
        };
        var result = fixture.RunFullRebuild(observer);
        Require(result.Published, $"Candidate {name} failed: {result.Outcome}/{result.Reason}.");
        var session = fixture.LastCoordinator!.SessionFactory!.LastSession!;
        Require(session.IsDisposed && session.RuntimeResourcesClosed && observer.ActiveProviders == 0,
            "Success left route or session resources alive.");
        var candidate = session.Candidate!;
        var database = Aggregator.AggregatorDatabase.Inspect(fixture.Publisher.ReadActive()!.DatabasePath);
        Require(database.AssetCount == count && database.CompletedAttemptCount == count * 2 &&
            database.EvidenceCount == count * 2 && database.EdgeCount == count * 2 && database.ProvisionalFactCount == 0 &&
            database.CoverageSchema == Aggregator.AggregatorDatabase.MetaCoverageSchema && database.CandidateStatus == "valid_complete",
            "Independent expected counts/coverage did not match.");
        foreach (var asset in database.Assets)
        {
            var index = int.Parse(System.IO.Path.GetFileNameWithoutExtension(asset.SourcePath));
            Require(asset.Guid == GuidFor(index) && asset.SourceSha256 == Hash(Yaml(index)) && asset.MetaSha256 == Hash(Meta(GuidFor(index))),
                "Stored identity/content bindings differ from generated inputs.");
        }
        foreach (var fact in database.Evidence)
        {
            var index = int.Parse(System.IO.Path.GetFileNameWithoutExtension(fact.SourcePath));
            Require(fact.SourceGuid == GuidFor(index) && fact.TargetGuid == Target && fact.TargetState == "missing_target" &&
                fact.TargetFileId == 21 && fact.SerializedType == 2 &&
                (fact.Provider == "unity_yaml_v1" ? fact.FieldPath == "GameObject.m_Target" && fact.DocumentAnchor == 1 :
                    fact.Provider == "meta_yaml_v1" && fact.FieldPath == ".meta.externalObjects[0].second.guid" && fact.MetaFirstName == "Generated"),
                "Stored Fact/Evidence differs from independent expectations.");
        }
        var bound = OrdinaryRouteScheduling.Width(Limits(parsers, attempts));
        Require(session.CapacityTelemetry.Balanced && session.CapacityTelemetry.WaitingCount == 0 &&
            session.CapacityTelemetry.PeakContentStream <= bound && session.Metrics.MaximumParserConcurrency <= bound &&
            candidate.Metrics.MaximumOpenAttempts <= attempts && candidate.Metrics.MaximumConcurrentWriterOperations == 1 &&
            candidate.Metrics.CandidateCatalogCompletionCount == 1, "Capacity/Attempt/Writer bounds changed.");
        if (invert) Require(peak == 2 && observer.Completed.IndexOf(PathFor(1)) < observer.Completed.IndexOf(PathFor(0)) &&
            session.Metrics.MaximumParserConcurrency == 2, "Real v2 routes did not overlap/invert.");
        if (metaOverlap) Require(candidate.Metrics.MaximumOpenAttempts == 4, "Four interleaved YAML/meta attempts were not exercised.");
        observations.Add(new { name, count, parsers, attempts, peak, session.Metrics.MaximumParserConcurrency,
            session.CapacityTelemetry, candidate.Metrics.MaximumOpenAttempts, candidate.Metrics.BackpressureWaitCount,
            database.LogicalContentSha256, completed = observer.Completed.ToArray() });
        return database;
    }

    private static void Equivalence(ProjectServicePaths paths)
    {
        var serial = RunCandidate(paths, "equivalence-serial", 6, 1, 4);
        var parallel = RunCandidate(paths, "equivalence-parallel", 6, 2, 4, invert: true);
        Require(serial.LogicalContentSha256 == parallel.LogicalContentSha256 &&
            serial.Evidence.OrderBy(value => value.SourcePath).ThenBy(value => value.Provider).SequenceEqual(
                parallel.Evidence.OrderBy(value => value.SourcePath).ThenBy(value => value.Provider)),
            "Same-input canonical logical digest or exact Evidence changed with completion order.");
    }

    private static void Fallback(ProjectServicePaths paths)
    {
        var first = RunCandidate(paths, "fallback-parser", 4, 1, 4);
        var second = RunCandidate(paths, "fallback-attempt", 4, 2, 3);
        Require(first.LogicalContentSha256 == second.LogicalContentSha256, "Serial fallback changed canonical results.");
    }

    private static void OpenAttempts(ProjectServicePaths paths) => RunCandidate(paths, "four-attempts", 8, 2, 4, metaOverlap: true);

    private static void IdentityOverlap(ProjectServicePaths paths)
    {
        var observer = new Observation();
        using var fixture = Fixture(paths, "identity-boundary", observer);
        Add(fixture, 0); Add(fixture, 1);
        fixture.AddIdentityOnly("Assets/02.cs", GuidFor(2));
        Add(fixture, 3);
        var exited = 0;
        var activeOrdinary = 0;
        var ordinaryEntered = Signal();
        var identityEntered = Signal();
        OrdinaryRouteConcurrencyHarnessControl.EnterProvider.Value = (path, token) =>
        {
            if (path == "Assets/02.cs")
            {
                ordinaryEntered.Task.Wait(WaitBound);
                Require(Volatile.Read(ref activeOrdinary) > 0,
                    "Identity-only route did not overlap active ordinary provider work.");
                identityEntered.TrySetResult(true);
                return new Exit(() => Interlocked.Increment(ref exited));
            }

            Interlocked.Increment(ref activeOrdinary);
            ordinaryEntered.TrySetResult(true);
            try
            {
                identityEntered.Task.Wait(WaitBound, token);
                return new Exit(() =>
                {
                    Interlocked.Increment(ref exited);
                    Interlocked.Decrement(ref activeOrdinary);
                });
            }
            catch
            {
                Interlocked.Increment(ref exited);
                Interlocked.Decrement(ref activeOrdinary);
                throw;
            }
        };
        Require(fixture.RunFullRebuild(observer).Published && exited == 3 && activeOrdinary == 0,
            "Identity-only route failed to overlap and join ordinary work.");
    }

    private static void IdentityFailureJoins()
    {
        var identityStarted = Signal();
        var exited = 0;
        var failed = false;
        try
        {
            OrdinaryRouteScheduling.RunAsync<int, string>(new[] { 0, 1, 2 }, 2,
                value => value == 1
                    ? OrdinaryRouteScheduling.Lane.IdentityOnly
                    : OrdinaryRouteScheduling.Lane.Ordinary,
                async (value, token) =>
                {
                    try
                    {
                        if (value == 1)
                        {
                            identityStarted.TrySetResult(true);
                            await Task.Delay(Timeout.InfiniteTimeSpan, token);
                        }
                        else if (value == 0)
                        {
                            await identityStarted.Task.WaitAsync(WaitBound, token);
                            throw new InvalidOperationException("identity_overlap_ordinary_failure");
                        }
                        else
                        {
                            await Task.Delay(Timeout.InfiniteTimeSpan, token);
                        }
                        return value.ToString();
                    }
                    finally { Interlocked.Increment(ref exited); }
                }, (_, _) => { }, CancellationToken.None).GetAwaiter().GetResult();
        }
        catch (InvalidOperationException exception) when (
            exception.Message.Contains("identity_overlap_ordinary_failure", StringComparison.Ordinal))
        {
            failed = true;
        }

        Require(failed && exited == 3,
            "An ordinary failure did not cancel and join the identity lane and its ordinary siblings.");
    }

    private static void LaneBoundaries()
    {
        Require(GlobalCapacityLimits.From(Limits(2, 4)).ContentStreamCapacity == 1 &&
            GlobalCapacityLimits.From(Limits(2, 4), true).ContentStreamCapacity == 2,
            "Default/v2 capacity policy changed.");
        foreach (var boundary in new[] { "identity", "deferred", "v4" })
        {
            var live = 0;
            var reached = 0;
            OrdinaryRouteScheduling.RunAsync<string, string>(new[] { "ordinary-a", "ordinary-b", boundary, "ordinary-c" }, 2,
                value => value.StartsWith("ordinary"), async (value, _) =>
                {
                    if (!value.StartsWith("ordinary")) { Require(live == 0, "Nonordinary boundary did not drain."); reached++; }
                    else { Interlocked.Increment(ref live); await Task.Yield(); Interlocked.Decrement(ref live); }
                    return value;
                }, (_, _) => { }, CancellationToken.None).GetAwaiter().GetResult();
            Require(live == 0 && reached == 1, "Boundary work escaped lifetime.");
        }
        using var governor = GlobalCapacityGovernor.ForWorker(Limits(2, 4), true);
        using var ordinary = governor.AcquireAsync(GlobalCapacityRequest.OrdinaryYaml()).AsTask().GetAwaiter().GetResult().Lease!;
        using var cancelled = new CancellationTokenSource();
        var waiting = governor.AcquireAsync(GlobalCapacityRequest.LargeYamlV4(), cancelled.Token).AsTask();
        Require(!waiting.IsCompleted, "V4 overlapped an ordinary lane despite spare capacity.");
        cancelled.Cancel();
        Require(waiting.GetAwaiter().GetResult().Outcome == GlobalCapacityAcquireOutcome.Cancelled, "Lane waiter did not cancel.");
        ordinary.Dispose(); governor.AssertBalanced();
    }

    private static void Failure(ProjectServicePaths paths, string mode)
    {
        var observer = new Observation();
        using var fixture = Fixture(paths, "failure-" + mode, observer);
        for (var index = 0; index < 5; index++) Add(fixture, index, malformed: mode == "parse" && index == 0);
        if (mode == "writer")
        {
            // Cross a real Writer transaction while the sibling is blocked;
            // a tiny source could finish before the existing 32-op collection.
            var text = Yaml(0) + string.Concat(Enumerable.Range(0, 100).Select(index =>
                $"  m_Extra{index}: {{fileID: 21, guid: {Target}, type: 2}}\n"));
            File.WriteAllText(System.IO.Path.Combine(fixture.SourceRoot, "00.asset"), text, new UTF8Encoding(false));
            generatedBytes += Encoding.UTF8.GetByteCount(text) - Encoding.UTF8.GetByteCount(Yaml(0));
        }
        fixture.SeedPriorGeneration();
        var prior = fixture.Publisher.ReadActive()!.Generation;
        using var cancelled = new CancellationTokenSource();
        var siblingEntered = Signal();
        var entered = 0;
        var exited = 0;
        OrdinaryRouteConcurrencyHarnessControl.EnterProvider.Value = (path, token) =>
        {
            Interlocked.Increment(ref entered);
            Interlocked.Increment(ref observer.ActiveProviders);
            try
            {
                if (path == PathFor(1))
                {
                    siblingEntered.TrySetResult(true);
                    if (mode == "cancel") cancelled.Cancel();
                    token.WaitHandle.WaitOne(WaitBound);
                    token.ThrowIfCancellationRequested();
                    throw new TimeoutException("Blocked sibling was never cancelled.");
                }
                siblingEntered.Task.WaitAsync(WaitBound, token).GetAwaiter().GetResult();
                return new Exit(() => { Interlocked.Increment(ref exited); Interlocked.Decrement(ref observer.ActiveProviders); });
            }
            catch { Interlocked.Increment(ref exited); Interlocked.Decrement(ref observer.ActiveProviders); throw; }
        };
        if (mode == "writer") Aggregator.CandidateWriteCostHarnessControl.BeforeWriterBatchCommit.Value =
            () => { if (siblingEntered.Task.IsCompleted) throw new IndexWorkerContractException("task112_writer_fault", "Generated Writer failure."); };
        var result = fixture.RunFullRebuild(observer, cancellationToken: cancelled.Token);
        var session = fixture.LastCoordinator!.SessionFactory!.LastSession!;
        Require(!result.Published && fixture.Publisher.ReadActive()!.Generation == prior &&
            entered <= 2 && entered == exited && observer.ActiveProviders == 0 && session.IsDisposed &&
            session.RuntimeResourcesClosed && session.CapacityTelemetry.Balanced && session.CapacityTelemetry.WaitingCount == 0 &&
            !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            $"{mode} failure escaped joined cleanup or replaced prior generation: {result.Outcome}/{result.Reason}; {entered}/{exited}.");
        if (mode == "parse") Require(result.Reason.Contains("duplicate", StringComparison.Ordinal),
            "Initiating parse failure was replaced by sibling cancellation: " + result.Reason);
        if (mode == "writer") Require(result.Outcome == SourceEpochOutcome.Failed && result.Reason == "task112_writer_fault",
            "Initiating Writer fault was replaced by cancellation/cleanup: " + result.Reason);
        observations.Add(new { mode, entered, exited, result.Outcome, result.Reason, session.CapacityTelemetry });
    }

    private static void StabilityFailure(ProjectServicePaths paths)
    {
        var observer = new Observation();
        using var fixture = Fixture(paths, "stability-failure", observer);
        Add(fixture, 0); Add(fixture, 1); Add(fixture, 2);
        fixture.SeedPriorGeneration();
        var prior = fixture.Publisher.ReadActive()!.Generation;
        observer.Callback = observation =>
        {
            if (observation.Phase == SourceEpochProductionPhases.ManifestReady)
                File.WriteAllText(System.IO.Path.Combine(fixture.SourceRoot, "00.asset"), Yaml(0) + "  drift: true\n",
                    new UTF8Encoding(false));
        };
        var result = fixture.RunFullRebuild(observer);
        var session = fixture.LastCoordinator!.SessionFactory!.LastSession!;
        Require(!result.Published && result.Outcome == SourceEpochOutcome.Failed &&
            fixture.Publisher.ReadActive()!.Generation == prior && session.RuntimeResourcesClosed &&
            session.CapacityTelemetry.Balanced && !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            "Source stability failure published or escaped cleanup: " + result.Reason);
        observations.Add(new { mode = "stability", result.Outcome, result.Reason, session.CapacityTelemetry });
    }

    private static IndexWorkerAttemptSettingsHandoff PolicySettings(string mode, long threshold)
    {
        var baseline = IndexWorkerParallelSettingsDocument.CreateDefault("92000000-0000-4000-8000-000000000112");
        var settings = baseline with
        {
            Mode = mode,
            ParallelActivationThresholdBytes = threshold,
            Source = mode == "automatic" && threshold == 256L * 1024 * 1024
                ? IndexWorkerAttemptSettingsHandoff.ReviewedDefaultSource : IndexWorkerAttemptSettingsHandoff.ProjectOverrideSource,
            ConfigurationHash = IndexWorkerAttemptSettingsHandoff.ComputeSettingsConfigurationHash(
                baseline.ProjectId, mode, threshold, baseline.TargetRangeBytes, baseline.DeadlineMilliseconds)
        };
        return IndexWorkerPreviewProfileComposer.Compose(settings);
    }

    private static ManifestRecord PolicyRecord(string path, long length, string classification = "yaml_candidate") =>
        new(path, "Assets", GuidFor(1), classification, ManifestRecordState.Indexed,
            new ManifestFileFingerprint(length, 1, null), new ManifestFileFingerprint(1, 1, null));

    private static void DeferredPolicyMatrix()
    {
        const long mib = 1024L * 1024L;
        var checkedCases = 0;
        foreach (var mode in new[] { "automatic", "off", "manual_only" })
        foreach (var threshold in new[] { 256 * mib, 512 * mib })
        {
            var settings = PolicySettings(mode, threshold);
            foreach (var length in new[] { 256 * mib - 1, 256 * mib, 300 * mib, 512 * mib - 1, 512 * mib, 512 * mib + 1 })
            foreach (var extension in new[] { ".unity", ".PREFAB", ".asset", ".unityx", "" })
            foreach (var deferred in new[] { false, true })
            foreach (var classification in new[] { "yaml_candidate", "code_target", "opaque" })
            {
                var record = PolicyRecord("Assets/Policy" + extension, length, classification);
                var identity = classification is "code_target" or "opaque";
                var supported = extension is ".unity" or ".PREFAB";
                var expectedDeferred = !identity && deferred && length >= 256 * mib && supported;
                var expectedOwner = identity ? IndexWorkerProductionRouteOwners.IdentityOnly :
                    expectedDeferred ? IndexWorkerProductionRouteOwners.DeferredLargeYaml :
                    mode == "automatic" && length >= threshold && supported ? IndexWorkerProductionRouteOwners.LargeYamlV4 :
                    IndexWorkerProductionRouteOwners.OrdinaryYaml;
                Require(IndexWorkerProductionRoutePolicy.IsDeferred(record, deferred) == expectedDeferred &&
                    IndexWorkerProductionRoutePolicy.PredictOwner(record, classification, settings, deferred) == expectedOwner,
                    $"Deferred scheduling/execution policy drift: {mode}/{threshold}/{length}/{extension}/{deferred}/{classification}.");
                checkedCases++;
            }
        }
        var noFingerprint = PolicyRecord("Assets/Absent.unity", 1) with { SourceFingerprint = null };
        Require(!IndexWorkerProductionRoutePolicy.IsDeferred(noFingerprint, true) &&
            IndexWorkerProductionRoutePolicy.PredictOwner(noFingerprint, "yaml_candidate", PolicySettings("automatic", 256 * mib), true) ==
                IndexWorkerProductionRouteOwners.OrdinaryYaml, "Absent fingerprint became deferred.");
        Require(checkedCases == 1080, "Policy matrix shape changed.");
        observations.Add(new { repair = "F1", checkedCases, large_physical_files = 0,
            modes = new[] { "automatic", "off", "manual_only" }, thresholds_mib = new[] { 256, 512 } });
    }

    private static void DeferredPolicyDrain()
    {
        const long mib = 1024L * 1024L;
        var observedBoundaries = 0;
        foreach (var setting in new[] { ("automatic", 256 * mib), ("automatic", 512 * mib),
                     ("off", 256 * mib), ("manual_only", 512 * mib) })
        {
            var settings = PolicySettings(setting.Item1, setting.Item2);
            var records = new[] { PolicyRecord("Assets/A.asset", 1), PolicyRecord("Assets/B.asset", 1),
                PolicyRecord("Assets/Deferred.unity", 300 * mib), PolicyRecord("Assets/After.asset", 1) };
            var firstTwo = Signal();
            var live = 0;
            var entered = 0;
            var exited = 0;
            OrdinaryRouteScheduling.RunAsync<ManifestRecord, string>(records, 2,
                record => IndexWorkerProductionRoutePolicy.PredictOwner(record, record.ResourceClass, settings, true) ==
                    IndexWorkerProductionRouteOwners.OrdinaryYaml,
                async (record, token) =>
                {
                    // This is the same decision used by actual execution. No
                    // synthetic large record is resolved or opened as a file.
                    if (IndexWorkerProductionRoutePolicy.IsDeferred(record, true))
                    {
                        Require(live == 0 && exited == 2, "Real deferred policy failed to drain both prior ordinary routes.");
                        observedBoundaries++;
                        return IndexWorkerProductionRouteOwners.DeferredLargeYaml;
                    }
                    Interlocked.Increment(ref live);
                    try
                    {
                        if (record.LogicalPath is "Assets/A.asset" or "Assets/B.asset")
                        {
                            if (Interlocked.Increment(ref entered) == 2) firstTwo.TrySetResult(true);
                            await firstTwo.Task.WaitAsync(WaitBound, token);
                        }
                        return IndexWorkerProductionRouteOwners.OrdinaryYaml;
                    }
                    finally { Interlocked.Increment(ref exited); Interlocked.Decrement(ref live); }
                }, (_, _) => { }, CancellationToken.None).GetAwaiter().GetResult();
            Require(live == 0 && exited == 3, "Deferred policy drain left unfinished routes.");
        }
        Require(observedBoundaries == 4, "Non-default policy drain cases did not execute.");
        observations.Add(new { repair = "F1", observedBoundaries, classification = "shared production policy over pure Manifest inputs" });
    }

    private sealed class TimingClock : IIndexJobMonotonicClock
    {
        internal long Now;
        public long Frequency => 1000000;
        public long GetTimestamp() => Now;
    }

    private static void RouteTiming(string scenario)
    {
        var clock = new TimingClock();
        var recorder = new FastFullRebuildTimingRecorder(clock);
        recorder.StartRun();
        void Event(long time, string phase, string path, string owner = IndexWorkerProductionRouteOwners.OrdinaryYaml)
        {
            clock.Now = time;
            recorder.ObserveProduction(new SourceEpochProductionObservation(phase, path, owner));
        }
        var starting = SourceEpochProductionPhases.RouteStarting;
        var completed = SourceEpochProductionPhases.RouteCompleted;
        FastFullRebuildTimingScope? otherStage = null;
        if (scenario == "cross_stage") otherStage = recorder.Begin(FastFullRebuildStageNames.ManifestSourceRoutes);
        Event(10, starting, "Assets/A.asset");
        long expectedInclusive;
        var expectedIntervals = 2;
        var expectedCompleted = true;
        if (scenario == "disjoint")
        {
            Event(20, completed, "Assets/A.asset");
            Event(30, starting, "Assets/B.prefab", IndexWorkerProductionRouteOwners.LargeYamlV4);
            Event(50, completed, "Assets/B.prefab", IndexWorkerProductionRouteOwners.LargeYamlV4);
            expectedInclusive = 30;
        }
        else if (scenario == "nonparser")
        {
            // Even a non-parser completion with A's path must not close A.
            Event(20, completed, "Assets/A.asset", IndexWorkerProductionRouteOwners.IdentityOnly);
            Event(25, starting, "Assets/Deferred.unity", IndexWorkerProductionRouteOwners.DeferredLargeYaml);
            Event(30, completed, "Assets/Deferred.unity", IndexWorkerProductionRouteOwners.DeferredLargeYaml);
            Event(50, completed, "Assets/A.asset");
            expectedInclusive = 40;
            expectedIntervals = 1;
        }
        else
        {
            Event(20, starting, "Assets/B.prefab", IndexWorkerProductionRouteOwners.LargeYamlV4);
            Event(30, completed, scenario == "first_first" ? "Assets/A.asset" : "Assets/B.prefab",
                scenario == "first_first" ? IndexWorkerProductionRouteOwners.OrdinaryYaml : IndexWorkerProductionRouteOwners.LargeYamlV4);
            if (scenario == "unfinished") { expectedInclusive = 50; expectedCompleted = false; }
            else
            {
                if (otherStage != null) { clock.Now = 40; otherStage.Complete(); }
                Event(50, completed, scenario == "first_first" ? "Assets/B.prefab" : "Assets/A.asset",
                    scenario == "first_first" ? IndexWorkerProductionRouteOwners.LargeYamlV4 : IndexWorkerProductionRouteOwners.OrdinaryYaml);
                expectedInclusive = 40;
            }
        }
        clock.Now = 60;
        var snapshot = recorder.Capture();
        snapshot.Validate();
        var stage = snapshot.Stage(FastFullRebuildStageNames.ParsingProvider);
        Require(stage.Entered && stage.Completed == expectedCompleted && stage.IntervalCount == expectedIntervals &&
            stage.InclusiveMicroseconds == expectedInclusive &&
            stage.ExclusiveMicroseconds == (scenario == "cross_stage" ? 10 : expectedInclusive) &&
            stage.OverlapsOtherStages == (scenario == "cross_stage") && snapshot.TotalInclusiveMicroseconds == 60 &&
            snapshot.TotalExclusiveMicroseconds == (scenario == "cross_stage" ? 10 : 60 - expectedInclusive),
            "Concurrent route timing truncated/double-counted/misclassified completion: " + scenario);
        observations.Add(new { repair = "F2", scenario, snapshot });
    }

    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
