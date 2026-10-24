#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Provider = Rice.UnityResDB.UnityYamlProvider;
using Stable = Rice.UnityResDB.StableReader;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

// Generated-input experiment only. No production path depends on this class.
internal static class ProviderScalingDiagnosticContractTests
{
    private const string Target = "94000000000000000000000000000999";
    private const string Generator = "task114-shapes-v1-seed114-small16384-large524288";
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static readonly string[][] Order = { new[] { "P1", "P2", "F1", "F2" },
        new[] { "F2", "F1", "P2", "P1" }, new[] { "P2", "P1", "F2", "F1" } };
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    internal sealed record Semantic(string SourceGuid, string TargetGuid, string Relation,
        string SourcePath, string Provider, int? DocumentIndex, long? ClassId, long? Anchor,
        bool? Stripped, string FieldPath, long Line, long Column, long? FileId, int? Type,
        string? MetaType = null, string? MetaAssembly = null, string? MetaName = null);
    internal sealed record Spec(string Name, string Shape, string SizeClass, int Variant, string Guid,
        long SourceBytes, string SourceSha256, long MetaBytes, string MetaSha256,
        long YamlFacts, string YamlDigest, long MetaFacts, string MetaDigest, int Documents);
    internal sealed record Resource(string Name, string Guid, string SourceSha256, string MetaSha256,
        long YamlFacts, string YamlDigest, long MetaFacts, string? MetaDigest, string Terminal);
    internal sealed record Interval(string Path, long Start, long End);
    internal sealed record Overlap(int Peak, int ActiveAtEnd, int Count, long UnionTicks,
        long CumulativeTicks, long TwoActiveTicks, Interval[] Intervals);
    internal sealed record Metrics(long WallTicks, double CpuMilliseconds, long AllocatedBytes,
        int Gen0, int Gen1, int Gen2, double GcPauseMilliseconds, long SampledWorkingSetPeak,
        long SampledPrivatePeak, int MemorySamples, int UnavailableMemorySamples,
        long LifetimeWorkingSetPeak, long BaselineWorkingSet, long BaselinePrivate);
    internal sealed record Pass(Metrics Process, Resource[] Resources, Overlap Routes, Overlap Providers,
        long SinkTicks, long ReadMicroseconds, IndexWorkerRuntimeMetricsSnapshot? Worker,
        FastFullRebuildRunResult? Full, string? CandidateSemanticDigest, string? DatabaseSha256,
        bool Joined, int CompletedResources, string? CandidatePath);
    internal sealed record Observation(int Ordinal, int Round, string Cell, int Width, int ProcessId,
        long ProcessStartUtcTicks, string InputSha256, string SourceSha256, string HarnessSha256,
        string ProductionSha256, string Runtime, bool ServerGc, string LatencyMode, int ProcessorCount,
        string? AffinityHex, string AffinityAvailability, Pass Warmup, Pass Measured);

    // Streaming canonical fact order is document/source coordinate order, preserved by our
    // generated layouts and explicitly selected by the SQL reader. Count preserves multiplicity.
    private sealed class Digest : IDisposable
    {
        private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        internal long Count { get; private set; }
        internal void Add(Semantic fact)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(fact);
            hash.AppendData(bytes); hash.AppendData(new byte[] { 10 }); Count++;
        }
        internal string Finish() => Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
        public void Dispose() => hash.Dispose();
    }

    private sealed class Activity
    {
        private readonly object sync = new();
        private readonly Dictionary<string, long> active = new(StringComparer.Ordinal);
        private readonly List<Interval> intervals = new(32);
        private int peak;
        internal IDisposable Enter(string path)
        {
            lock (sync) { active.Add(path, Stopwatch.GetTimestamp()); peak = Math.Max(peak, active.Count); }
            return new Scope(() => Exit(path));
        }
        internal void Exit(string path)
        {
            lock (sync) { var end = Stopwatch.GetTimestamp(); intervals.Add(new(path, active[path], end)); active.Remove(path); }
        }
        internal Overlap Capture()
        {
            lock (sync)
            {
                var points = intervals.SelectMany(i => new[] { (Tick: i.Start, Delta: 1), (Tick: i.End, Delta: -1) })
                    .OrderBy(p => p.Tick).ThenBy(p => p.Delta).ToArray();
                long union = 0, two = 0, last = 0; var count = 0;
                foreach (var point in points)
                {
                    if (count > 0) union += point.Tick - last;
                    if (count > 1) two += point.Tick - last;
                    count += point.Delta; last = point.Tick;
                }
                return new(peak, active.Count, intervals.Count, union,
                    intervals.Sum(i => i.End - i.Start), two, intervals.OrderBy(i => i.Path, StringComparer.Ordinal).ToArray());
            }
        }
    }
    private sealed class Scope(Action end) : IDisposable
    {
        private bool disposed;
        public void Dispose() { if (!disposed) { disposed = true; end(); } }
    }
    private sealed class RouteObserver(Activity routes) : ISourceEpochProductionObserver
    {
        private readonly Dictionary<string, IDisposable> scopes = new(StringComparer.Ordinal);
        public void Observe(SourceEpochProductionObservation value)
        {
            if (value.Phase == SourceEpochProductionPhases.RouteStarting)
                lock (scopes) scopes.Add(value.LogicalPath!, routes.Enter(value.LogicalPath!));
            if (value.Phase == SourceEpochProductionPhases.RouteCompleted)
                lock (scopes) { scopes[value.LogicalPath!].Dispose(); scopes.Remove(value.LogicalPath!); }
        }
    }

    public static int Run(ProjectServicePaths paths)
    {
        var evidence = Env("RESDB_PROVIDER_SCALING_EVIDENCE_ROOT");
        // The existing runner supplies an owned synthetic project, never FixtureProject.
        // A shared corpus under its generated Assets root passes the existing physical-root
        // contract for every distinct child output RunRoot without weakening that validator.
        var root = Path.Combine(paths.ProjectRoot, "Assets", "task114-generated-corpus");
        var deadline = long.Parse(Env("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS"), CultureInfo.InvariantCulture);
        var observations = new List<Observation>();
        string? inputHash = null;
        try
        {
            AssertGeneratedRoot(paths, root);
            Require(!Directory.Exists(root), "generated_corpus_root_already_exists");
            Directory.CreateDirectory(root);
            var specs = Generate(root);
            inputHash = Hash(JsonSerializer.SerializeToUtf8Bytes(specs));
            WriteNew(Path.Combine(evidence, "corpus.json"), new { generator = Generator, seed = 114,
                input_sha256 = inputHash, canonical_order = "Name ordinal; shape,size,variant fixed in generator",
                maximum_corpus_bytes = 67108864, source_meta_bytes = specs.Sum(s => s.SourceBytes + s.MetaBytes),
                expected_yaml_facts = specs.Sum(s => s.YamlFacts), expected_meta_facts = specs.Sum(s => s.MetaFacts), specs });
            WriteNew(Path.Combine(evidence, "protocol.json"), new {
                schema = "provider-scaling-protocol-v1", generator = Generator, order = Order,
                input_sha256 = inputHash, source_sha256 = Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_sha256 = Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_sha256 = Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
                limits = Limits(1), writer = Aggregator.AggregatorTransactionBatchPolicy.Default,
                producer_batching = false, stopwatch_frequency = Stopwatch.Frequency,
                p_boundary = "Includes LockedSourceTextSession identity/read/hash/prefix/replay/decode/completion, production Provider envelope/syntax/reference/Fact batching, route-local synchronous bounded digest receiver and aggregate hooks. Omits Inventory/Manifest preparation, meta lease/parse/Facts, Governor, Bridge, queue, Writer, candidate validation/publication. Receiver retains only one production bounded batch and streaming per-resource digest; its serialization/hash/check cost is included and separately timed.",
                f_boundary = "Times RunFullRebuild from admission through inventory, preparation, routes, Governor/Reader/Provider/Bridge/queue/Writer, finalization, validation, generated candidate publication and session close. Fixture setup, post-run streamed SQL inspection/digests and fixture disposal are excluded. Warmup and measured use separate output/run roots. Preparation is nested; route/provider union and cumulative intervals are nonadditive.",
                metrics = "Process.TotalProcessorTime and GC.GetTotalAllocatedBytes(true) deltas, GC.CollectionCount and GC.GetTotalPauseDuration deltas. Include all process threads, sink/Writer and instrumentation, not CPU stacks. 20ms periodic working/private samples plus endpoints are measured-window samples; process PeakWorkingSet is lifetime including warmup. Filesystem cache is warm/uncontrolled; GC is not forced; no priority/affinity tuning.",
                semantics = "SHA256 over newline-delimited canonical Semantic JSON in document,line,column order; per-resource source/meta hashes and multiplicity retained; YAML target state intentionally unresolved before/after resolution, final F checks require missing_target; meta coordinates preserve the existing production PublishMetaFacts adapter (+1 to captured parser marks), not a new coordinate correction; all persisted final F rows/identity/meta/attempts/coverage and logical candidate digest checked separately. Harness adds no whole-corpus Fact collection; existing production candidate validation retains its own snapshot unchanged.",
                decision_rule = "All 3 paired rounds agree; every measured cell >=1s; median improvement >10% and >2*largest within-cell relative range (max-min)/median. Otherwise INCONCLUSIVE. Generated inputs only; no TASK113 causality or representative ZT speedup.",
                deadline_unix_ms = deadline });
            var manifestPath = Path.Combine(paths.RunRoot, "provider-scaling-specs.json"); WriteNew(manifestPath, specs);
            var development = Environment.GetEnvironmentVariable("RESDB_PROVIDER_SCALING_DEVELOPMENT") == "wiring";
            var ordinal = 0;
            foreach (var (cells, round) in Order.Select((cells, index) => (cells, index + 1)))
            foreach (var cell in cells)
            {
                if (development && (round != 1 || cell is "P2" or "F2")) continue;
                Require(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() < deadline - 5000, "matrix_budget_expired_before_admission");
                var observation = Launch(paths, root, manifestPath, specs, inputHash, evidence, ++ordinal, round, cell, deadline);
                observations.Add(observation);
                ValidateResources(observation.Warmup.Resources, specs, cell[0] == 'F');
                ValidateResources(observation.Measured.Resources, specs, cell[0] == 'F');
                CheckCorpus(root, specs);
                Console.WriteLine($"PROVIDER_SCALING|{ordinal}|round={round}|{cell}|wall_ms={observation.Measured.Process.WallTicks * 1000d / Stopwatch.Frequency:F3}");
            }
            Require(observations.Count == (development ? 2 : 12), "observation_count");
            var f = observations.Where(o => o.Cell[0] == 'F').SelectMany(o => new[] { o.Warmup, o.Measured }).ToArray();
            Require(f.Select(p => p.CandidateSemanticDigest).Distinct().Count() == 1, "full_candidate_semantics_drift");
            Require(f.Select(p => p.Full!.CandidateLogicalContentSha256).Distinct().Count() == 1, "production_logical_digest_drift");
            WriteNew(Path.Combine(evidence, "comparison.json"), new { schema = "provider-scaling-comparison-v1",
                complete = !development, development_only = development, input_sha256 = inputHash,
                observations, comparisons = development ? Array.Empty<object>() : Compare(observations),
                functional_verdict = "PASS", evidence_status = "WARNING",
                decision = development ? "development wiring only" : Decision(observations),
                limitation = "Generated four-shape warm workload; P sink cost differs from F downstream; only within-mode width speedups are comparable. No physical placement/hot stack attribution, TASK113 causality, representative speedup or full-index projection." });
            if (!development)
            {
                Require(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() < deadline - 5000, "adjacent_budget_expired_before_admission");
                var adjacentPaths = new ProjectServicePaths(paths.ProjectRoot, Path.GetFileName(paths.RunRoot) + "-adjacent");
                Directory.CreateDirectory(adjacentPaths.RunRoot);
                var exit = OrdinaryRouteConcurrencyContractTests.Run(adjacentPaths);
                File.Copy(Path.Combine(adjacentPaths.RunRoot, "ordinary-route-concurrency.json"),
                    Path.Combine(evidence, "adjacent-ordinary-route-concurrency.json"), overwrite: false);
                Require(exit == 0, "adjacent_ordinary_route_concurrency_failed");
                Require(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() < deadline, "combined_budget_expired");
            }
            return 0;
        }
        catch (Exception error)
        {
            WriteNew(Path.Combine(evidence, "matrix-failure.json"), new { complete = false, input_sha256 = inputHash,
                completed_observations = observations, original_error = error.ToString(), no_retry = true });
            Console.Error.WriteLine(error); return 1;
        }
    }

    private static Observation Launch(ProjectServicePaths paths, string corpus, string manifestPath, Spec[] specs, string inputHash,
        string evidence, int ordinal, int round, string cell, long deadline)
    {
        var name = $"observation-{ordinal:D2}-{cell}";
        var runId = Path.GetFileName(paths.RunRoot) + "-" + ordinal.ToString("D2", CultureInfo.InvariantCulture);
        var output = Path.Combine(evidence, name + ".json");
        var cancel = Path.Combine(evidence, name + ".cancel");
        var psi = new ProcessStartInfo("dotnet") { UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in new[] { Assembly.GetExecutingAssembly().Location, "provider-scaling-child",
            "--project-root", paths.ProjectRoot, "--run-id", runId }) psi.ArgumentList.Add(arg);
        psi.Environment["DOTNET_ADD_GLOBAL_TOOLS_TO_PATH"] = "false";
        psi.Environment["RESDB_PROVIDER_SCALING_CORPUS"] = corpus;
        psi.Environment["RESDB_PROVIDER_SCALING_MANIFEST"] = manifestPath;
        psi.Environment["RESDB_PROVIDER_SCALING_INPUT_SHA256"] = inputHash;
        psi.Environment["RESDB_PROVIDER_SCALING_OUTPUT"] = output;
        psi.Environment["RESDB_PROVIDER_SCALING_CANCEL"] = cancel;
        psi.Environment["RESDB_PROVIDER_SCALING_CELL"] = cell;
        psi.Environment["RESDB_PROVIDER_SCALING_ORDINAL"] = ordinal.ToString(CultureInfo.InvariantCulture);
        psi.Environment["RESDB_PROVIDER_SCALING_ROUND"] = round.ToString(CultureInfo.InvariantCulture);
        using var child = Process.Start(psi) ?? throw new InvalidOperationException("child_start_failed");
        var identity = child.StartTime.ToUniversalTime().Ticks;
        WriteNew(Path.Combine(evidence, name + "-owner.json"), new { pid = child.Id,
            start_utc_ticks = identity, parent_pid = Environment.ProcessId, cell, round, ordinal,
            assembly_sha256 = FileHash(Assembly.GetExecutingAssembly().Location), input_sha256 = inputHash });
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        var remaining = Math.Max(1, deadline - 3000 - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        if (!child.WaitForExit((int)Math.Min(remaining, int.MaxValue)))
        {
            // Only this Process handle may be terminated, after cooperative cancellation/join grace.
            File.WriteAllText(cancel, "matrix_budget_expired");
            if (!child.WaitForExit(2000))
            {
                Require(child.StartTime.ToUniversalTime().Ticks == identity, "owned_child_identity_changed");
                child.Kill(entireProcessTree: true); child.WaitForExit();
                throw new InvalidOperationException("owned_child_cooperative_join_failed");
            }
        }
        File.WriteAllText(Path.Combine(evidence, name + ".stdout.log"), stdout.GetAwaiter().GetResult());
        File.WriteAllText(Path.Combine(evidence, name + ".stderr.log"), stderr.GetAwaiter().GetResult());
        Require(child.ExitCode == 0, "child_exit_" + child.ExitCode + ":" + name);
        var observation = JsonSerializer.Deserialize<Observation>(File.ReadAllBytes(output))!;
        Require(observation.ProcessId == child.Id && observation.ProcessStartUtcTicks == identity &&
            observation.Ordinal == ordinal && observation.Round == round && observation.Cell == cell &&
            observation.Width == cell[1] - '0' && observation.InputSha256 == inputHash &&
            observation.SourceSha256 == Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") &&
            observation.HarnessSha256 == FileHash(Assembly.GetExecutingAssembly().Location) &&
            observation.ProductionSha256 == Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"), "child_binding");
        foreach (var pass in new[] { observation.Warmup, observation.Measured })
            Require(pass.Joined && pass.CompletedResources == specs.Length &&
                pass.Routes.ActiveAtEnd == 0 && pass.Providers.ActiveAtEnd == 0 &&
                pass.Routes.Peak <= observation.Width && pass.Providers.Peak <= observation.Width &&
                pass.Routes.Count == 32 && pass.Providers.Count == 32, "child_join_overlap_bounds");
        return observation;
    }

    public static int RunChild(ProjectServicePaths paths)
    {
        var output = Env("RESDB_PROVIDER_SCALING_OUTPUT");
        var corpus = Env("RESDB_PROVIDER_SCALING_CORPUS"); AssertGeneratedRoot(paths, corpus);
        var manifestPath = Env("RESDB_PROVIDER_SCALING_MANIFEST"); paths.AssertOwned(manifestPath);
        var specs = JsonSerializer.Deserialize<Spec[]>(File.ReadAllBytes(manifestPath))!;
        using var cancellation = new CancellationTokenSource();
        var deadline = long.Parse(Env("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS"), CultureInfo.InvariantCulture);
        using var timer = new Timer(_ => {
            if (File.Exists(Env("RESDB_PROVIDER_SCALING_CANCEL")) ||
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() >= deadline - 3500)
                try { cancellation.Cancel(); } catch { }
        }, null, 0, 50);
        try
        {
            Require(Hash(JsonSerializer.SerializeToUtf8Bytes(specs)) == Env("RESDB_PROVIDER_SCALING_INPUT_SHA256"), "input_manifest_binding");
            CheckCorpus(corpus, specs);
            var cell = Env("RESDB_PROVIDER_SCALING_CELL"); var width = cell[1] - '0';
            Require(cell is "P1" or "P2" or "F1" or "F2", "child_cell");
            var warm = Execute(paths, corpus, specs, cell, width, "warmup", cancellation.Token);
            ValidateResources(warm.Resources, specs, cell[0] == 'F');
            CheckCorpus(corpus, specs); cancellation.Token.ThrowIfCancellationRequested();
            var measured = Execute(paths, corpus, specs, cell, width, "measured", cancellation.Token);
            ValidateResources(measured.Resources, specs, cell[0] == 'F'); CheckCorpus(corpus, specs);
            using var process = Process.GetCurrentProcess(); string? affinity = null; var affinityStatus = "available";
            try
            {
                if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux())
                    affinity = process.ProcessorAffinity.ToInt64().ToString("x", CultureInfo.InvariantCulture);
                else affinityStatus = "unsupported_platform";
            }
            catch (Exception error) { affinityStatus = error.GetType().Name; }
            WriteNew(output, new Observation(int.Parse(Env("RESDB_PROVIDER_SCALING_ORDINAL"), CultureInfo.InvariantCulture),
                int.Parse(Env("RESDB_PROVIDER_SCALING_ROUND"), CultureInfo.InvariantCulture), cell, width,
                Environment.ProcessId, process.StartTime.ToUniversalTime().Ticks, Env("RESDB_PROVIDER_SCALING_INPUT_SHA256"),
                Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"), FileHash(Assembly.GetExecutingAssembly().Location),
                Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"), Environment.Version.ToString(), GCSettings.IsServerGC,
                GCSettings.LatencyMode.ToString(), Environment.ProcessorCount, affinity, affinityStatus, warm, measured));
            return 0;
        }
        catch (Exception error)
        {
            WriteNew(output + ".failure.json", new { complete = false, original_error = error.ToString(),
                process_id = Environment.ProcessId, cell = Env("RESDB_PROVIDER_SCALING_CELL") });
            Console.Error.WriteLine(error); return 1;
        }
    }

    internal static Pass Execute(ProjectServicePaths parent, string corpus, Spec[] specs, string cell,
        int width, string label, CancellationToken token)
    {
        var paths = new ProjectServicePaths(parent.ProjectRoot, Path.GetFileName(parent.RunRoot) + "-" + label);
        Directory.CreateDirectory(paths.RunRoot);
        var routes = new Activity(); var providers = new Activity(); long sinkTicks = 0, reads = 0;
        var resources = new List<Resource>(32);
        using var sample = new ProcessMeasurement();
        if (cell[0] == 'P')
        {
            sample.Start();
            OrdinaryRouteScheduling.RunAsync<Spec, Resource>(specs, width, _ => true,
                (spec, ct) => new ValueTask<Resource>(ParseIsolated(spec, corpus, routes, providers,
                    value => Interlocked.Add(ref sinkTicks, value), value => Interlocked.Add(ref reads, value), ct)),
                (_, result) => resources.Add(result), token).GetAwaiter().GetResult();
            var metrics = sample.Stop();
            return new(metrics, resources.OrderBy(r => r.Name, StringComparer.Ordinal).ToArray(), routes.Capture(),
                providers.Capture(), sinkTicks, reads, null, null, null, null, true, resources.Count, null);
        }
        FullRebuildMetaCoverageContractTests.PrepareV2Configuration(paths);
        OrdinaryRouteConcurrencyHarnessControl.Limits.Value = Limits(width);
        OrdinaryRouteConcurrencyHarnessControl.EnterProvider.Value = (path, _) => providers.Enter(path);
        var observer = new RouteObserver(routes);
        try
        {
            using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(paths, label, observer,
                deferLargeYaml: true, coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity,
                productionSourceRoot: corpus);
            sample.Start();
            var full = fixture.RunFullRebuild(observer, cancellationToken: token);
            var metrics = sample.Stop();
            Require(full.Published && full.CandidateStatus == "valid_complete", "generated_full_publication:" + full.Reason);
            var session = fixture.LastCoordinator!.SessionFactory!.LastSession!;
            Require(session.IsDisposed && session.RuntimeResourcesClosed && session.CapacityTelemetry.Balanced &&
                session.CapacityTelemetry.WaitingCount == 0 && session.Metrics.MaximumParserConcurrency <= width &&
                session.Candidate!.Metrics.MaximumOpenAttempts <= 4 &&
                session.Candidate.Metrics.MaximumConcurrentWriterOperations == 1, "generated_full_join_capacity");
            var database = fixture.Publisher.ReadActive()!.DatabasePath;
            paths.AssertOwned(database);
            var canonical = Inspect(database, specs, resources);
            return new(metrics, resources.ToArray(), routes.Capture(), providers.Capture(), 0,
                session.Metrics.OrdinaryProviderSourceReadMicroseconds, session.Metrics, full, canonical,
                FileHash(database), true, resources.Count, Path.GetRelativePath(parent.ProjectRoot, database).Replace('\\', '/'));
        }
        finally
        {
            OrdinaryRouteConcurrencyHarnessControl.Limits.Value = null;
            OrdinaryRouteConcurrencyHarnessControl.EnterProvider.Value = null;
        }
    }

    private static Resource ParseIsolated(Spec spec, string corpus, Activity routes, Activity providers,
        Action<long> sinkCost, Action<long> readCost, CancellationToken token)
    {
        using var route = routes.Enter("Assets/" + spec.Name);
        using var source = Stable.LockedSourceTextSession.Open(new(Path.Combine(corpus, spec.Name),
            spec.SourceBytes, ExpectedSha256: null, ForceWeakIdentity: false, Probe: null,
            ObserveWorkingSet: Stable.YamlResourceCostExperiment.LegacyReaderWorkingSetSampling), token);
        _ = source.ReadPrefix(Provider.DocumentRangeV4UnityYamlPrefixClassifier.MaximumPrefixProbeBytes);
        using var digest = new Digest(); Provider.FileCompleted? terminal = null; var batches = 0; long bytes = 0;
        Provider.UnityYamlProviderRunResult run;
        using (providers.Enter("Assets/" + spec.Name))
            run = new Provider.UnityYamlReferenceProvider().Execute(source.OpenReaderAfterPrefix(),
                "generated-" + spec.Guid, "Assets/" + spec.Name, spec.Guid, new(512, 524288), message => {
                    var start = Stopwatch.GetTimestamp();
                    try
                    {
                        token.ThrowIfCancellationRequested();
                        if (message is Provider.FactBatchProduced produced)
                        {
                            Require(produced.Batch.Facts.Count <= 512 && produced.Batch.SerializedByteCount <= 524288,
                                "bounded_receiver_batch");
                            foreach (var fact in produced.Batch.Facts) digest.Add(FromProvider(fact));
                            batches++; bytes += produced.Batch.SerializedByteCount;
                        }
                        if (message is Provider.FileCompleted completed) terminal = completed;
                        if (message is Provider.FileFailed failed) throw new InvalidOperationException("isolated_provider_failure:" + failed.FailureCode);
                    }
                    finally { sinkCost(Stopwatch.GetTimestamp() - start); }
                }, _ => throw new InvalidOperationException("unexpected_generated_diagnostic"), token);
        var complete = source.Complete(token); readCost(source.ReadMicroseconds);
        Require(run.Success && complete.Success && complete.Sha256 == spec.SourceSha256 && complete.BytesRead == spec.SourceBytes &&
            terminal != null && terminal.FactCount == digest.Count && terminal.BatchCount == batches &&
            terminal.SerializedFactBytes == bytes && run.DiagnosticCount == 0, "isolated_terminal_identity");
        return new(spec.Name, spec.Guid, complete.Sha256!, spec.MetaSha256, digest.Count, digest.Finish(), 0, null, "completed");
    }

    private static Semantic FromProvider(Provider.NormalizedReferenceFact fact) => new(fact.SourceGuid, fact.TargetGuid,
        fact.Relation == Provider.ReferenceRelation.SerializedReference ? "serialized_reference" : throw new InvalidOperationException("unexpected_relation"),
        fact.Evidence.SourcePath, fact.Evidence.Provider, fact.Evidence.SourceDocument?.DocumentIndex,
        fact.Evidence.SourceDocument?.ClassId, fact.Evidence.SourceDocument?.Anchor, fact.Evidence.SourceDocument?.Stripped,
        fact.Evidence.FieldPath, fact.Evidence.SourceLine, fact.Evidence.SourceColumn, fact.Evidence.TargetFileId, fact.Evidence.SerializedType);

    internal sealed class ProcessMeasurement : IDisposable
    {
        private readonly Process process = Process.GetCurrentProcess();
        private Timer? timer; private readonly object sync = new();
        private long ws, priv; private int samples, unavailable;
        private long start, allocated; private TimeSpan cpu, pause; private int g0, g1, g2;
        private long baselineWs, baselinePrivate;
        private void Sample()
        {
            lock (sync)
            {
                try { process.Refresh(); ws = Math.Max(ws, process.WorkingSet64); priv = Math.Max(priv, process.PrivateMemorySize64); samples++; }
                catch { unavailable++; }
            }
        }
        internal void Start()
        {
            Sample(); baselineWs = ws; baselinePrivate = priv;
            timer = new Timer(_ => Sample(), null, 20, 20);
            cpu = process.TotalProcessorTime; allocated = GC.GetTotalAllocatedBytes(true);
            g0 = GC.CollectionCount(0); g1 = GC.CollectionCount(1); g2 = GC.CollectionCount(2);
            pause = GC.GetTotalPauseDuration(); start = Stopwatch.GetTimestamp();
        }
        internal Metrics Stop()
        {
            var wall = Stopwatch.GetTimestamp() - start;
            var cpuDelta = (process.TotalProcessorTime - cpu).TotalMilliseconds;
            var allocation = GC.GetTotalAllocatedBytes(true) - allocated;
            var gen0 = GC.CollectionCount(0) - g0; var gen1 = GC.CollectionCount(1) - g1; var gen2 = GC.CollectionCount(2) - g2;
            var gcPause = (GC.GetTotalPauseDuration() - pause).TotalMilliseconds;
            timer?.DisposeAsync().AsTask().GetAwaiter().GetResult(); timer = null; Sample();
            return new(wall, cpuDelta, allocation, gen0, gen1, gen2, gcPause, ws, priv, samples,
                unavailable, process.PeakWorkingSet64, baselineWs, baselinePrivate);
        }
        public void Dispose() { timer?.DisposeAsync().AsTask().GetAwaiter().GetResult(); process.Dispose(); }
    }

    private static IndexWorkerLimits Limits(int width) => new(
        ParserConcurrency: width, AggregatorChannelCapacity: 16, MaximumOpenAttempts: 4,
        MaximumFactCountPerBatch: 512, MaximumFactBytesPerBatch: 524288,
        MaximumTargetCatalogEntriesPerBatch: 256, MaximumTargetCatalogBytesPerBatch: 524288,
        MaximumInputBytes: 67108864, MaximumSourceBytes: 2097152,
        MaximumWorkingSetBytes: 2L * 1024 * 1024 * 1024, MinimumAvailableMemoryBytes: 0,
        MaximumWorkerCpuMilliCores: 0, CpuSampleWindowMilliseconds: 30000,
        MinimumLaunchDiskBytes: 0, MinimumAvailableDiskBytes: 0, MaximumCandidateDatabaseBytes: 1073741824,
        FullBuildTargetMilliseconds: 600000, MaximumElapsedMilliseconds: 600000, YamlFileTimeoutMilliseconds: 0,
        HeartbeatIntervalMilliseconds: 100, CancellationGraceMilliseconds: 5000, ArtificialFileDelayMilliseconds: 0);

    internal static Spec[] Generate(string root)
    {
        var list = new List<Spec>(32);
        foreach (var (shape, shapeIndex) in new[] { "scalar-sparse", "dense", "multi-document", "nested-mixed" }.Select((s, i) => (s, i)))
        foreach (var large in new[] { false, true })
        for (var variant = 0; variant < 4; variant++)
        {
            var size = large ? 524288 : 16384; var name = $"{shapeIndex}-{(large ? 1 : 0)}-{variant}.asset";
            var guid = (11400 + list.Count).ToString("x32", CultureInfo.InvariantCulture);
            var text = new StringBuilder(size); long line = 0; var doc = 0; var row = 0;
            using var yaml = new Digest();
            void Line(string value) { text.Append(value).Append('\n'); line++; }
            void Header(bool first)
            {
                if (first) { Line("%YAML 1.1"); Line("%TAG !u! tag:unity3d.com,2011:"); }
                Line("--- !u!1 &" + (doc + 1)); Line("GameObject:");
                if (shape == "nested-mixed") Line("  groups:");
            }
            Header(true);
            while (text.Length < size - 1400)
            {
                if (shape == "multi-document" && row > 0 && row % 64 == 0) { doc++; Header(false); }
                var suffix = row.ToString("D6", CultureInfo.InvariantCulture);
                var reference = "{fileID: 21, guid: " + Target + ", type: 2}";
                string? refLine = null; string? field = null;
                switch (shape)
                {
                    case "scalar-sparse":
                        if (row % 64 == 0) { refLine = "  r" + suffix + ": " + reference; field = "GameObject.r" + suffix; }
                        else Line("  k" + suffix + ": value_" + variant + "_" + new string((char)('a' + (row + variant + 114) % 26), 80));
                        break;
                    case "dense": refLine = "  r" + suffix + ": " + reference; field = "GameObject.r" + suffix; break;
                    case "multi-document": refLine = "  r" + suffix + ": " + reference; field = "GameObject.r" + suffix; break;
                    case "nested-mixed":
                        Line("  - label: generated_" + variant + "_" + suffix);
                        Line("    values: [3, 7, 11]"); Line("    nested:"); Line("      refs:");
                        refLine = "      - " + reference; field = "GameObject.groups[" + row + "].nested.refs[0]"; break;
                }
                if (refLine != null)
                {
                    Line(refLine);
                    yaml.Add(new(guid, Target, "serialized_reference", "Assets/" + name, "unity_yaml_v1",
                        doc, 1, doc + 1, false, field!, line, refLine.IndexOf(Target, StringComparison.Ordinal) + 1, 21, 2));
                }
                row++;
            }
            // A final ordinary scalar fixes the byte size without artificial parse delays.
            var prefix = shape == "nested-mixed" ? "    padding: " : "  padding: ";
            Line(prefix + new string('x', size - text.Length - prefix.Length - 1));
            var source = Utf8.GetBytes(text.ToString());
            var metaText = "fileFormatVersion: 2\nguid: " + guid +
                "\nNativeFormatImporter:\n  externalObjects:\n  - first:\n      type: UnityEngine.Material\n" +
                "      assembly: UnityEngine.CoreModule\n      name: Generated\n    second: {fileID: 21, guid: " + Target + ", type: 2}\n";
            var meta = Utf8.GetBytes(metaText);
            using var metaDigest = new Digest();
            var metaLine = metaText.Split('\n')[8];
            metaDigest.Add(new(guid, Target, "meta_external_object", "Assets/" + name, "meta_yaml_v1",
                null, null, null, null, ".meta.externalObjects[0].second.guid", 10,
                metaLine.IndexOf(Target, StringComparison.Ordinal) + 2, 21, 2,
                "UnityEngine.Material", "UnityEngine.CoreModule", "Generated"));
            Require(source.Length == size && source.Length <= (large ? 2097152 : 65536), "generated_file_bound");
            File.WriteAllBytes(Path.Combine(root, name), source); File.WriteAllBytes(Path.Combine(root, name + ".meta"), meta);
            list.Add(new(name, shape, large ? "large" : "small", variant, guid, source.Length, Hash(source),
                meta.Length, Hash(meta), yaml.Count, yaml.Finish(), 1, metaDigest.Finish(), doc + 1));
        }
        Require(list.Count == 32 && list.Sum(s => s.SourceBytes + s.MetaBytes) <= 67108864, "generated_corpus_bound");
        return list.OrderBy(s => s.Name, StringComparer.Ordinal).ToArray();
    }

    internal static void CheckCorpus(string root, Spec[] specs)
    {
        Require(specs.Length == 32, "manifest_count");
        foreach (var spec in specs)
        {
            var path = Path.Combine(root, spec.Name);
            Require(new FileInfo(path).Length == spec.SourceBytes && FileHash(path) == spec.SourceSha256 &&
                new FileInfo(path + ".meta").Length == spec.MetaBytes && FileHash(path + ".meta") == spec.MetaSha256,
                "corpus_mutated:" + spec.Name);
        }
    }

    internal static void AssertGeneratedRoot(ProjectServicePaths paths, string corpus)
    {
        var validation = Path.GetFullPath(Env("UNITY_RESDB_VALIDATION_ROOT")).TrimEnd('\\', '/');
        var project = Path.GetFullPath(paths.ProjectRoot);
        Require(project.StartsWith(validation + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
            Path.GetFileName(project) == "synthetic-project" &&
            Path.GetFullPath(corpus) == Path.Combine(project, "Assets", "task114-generated-corpus"), "generated_corpus_ownership");
        var current = project;
        foreach (var segment in new[] { "Assets", "task114-generated-corpus" })
        {
            current = Path.Combine(current, segment);
            if (Directory.Exists(current)) Require((File.GetAttributes(current) & FileAttributes.ReparsePoint) == 0, "generated_corpus_reparse");
        }
    }

    internal static void ValidateResources(Resource[] resources, Spec[] specs, bool full)
    {
        Require(resources.Length == specs.Length, "resource_count");
        foreach (var (actual, expected) in resources.OrderBy(r => r.Name, StringComparer.Ordinal).Zip(specs))
            Require(actual.Name == expected.Name && actual.Guid == expected.Guid &&
                actual.SourceSha256 == expected.SourceSha256 && actual.MetaSha256 == expected.MetaSha256 &&
                actual.YamlFacts == expected.YamlFacts && actual.YamlDigest == expected.YamlDigest &&
                actual.MetaFacts == (full ? expected.MetaFacts : 0) &&
                actual.MetaDigest == (full ? expected.MetaDigest : null) && actual.Terminal == "completed",
                "resource_semantics:" + expected.Name + ":" + JsonSerializer.Serialize(actual));
    }

    // Read only this child's owned generated candidate; rows stream directly to digests.
    private static string Inspect(string database, Spec[] specs, List<Resource> resources)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource = database, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        connection.Open();
        long Scalar(string sql)
        {
            using var command = connection.CreateCommand(); command.CommandText = sql;
            return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        Require(Scalar("SELECT count(*) FROM assets") == 32 &&
            Scalar("SELECT count(*) FROM file_attempts WHERE state='completed'") == 64 &&
            Scalar("SELECT count(*) FROM file_attempts WHERE state<>'completed' OR diagnostic_count<>0") == 0 &&
            Scalar("SELECT count(*) FROM provisional_reference_facts") == 0 &&
            Scalar("SELECT count(*) FROM reference_evidence WHERE target_state<>'missing_target'") == 0 &&
            Scalar("SELECT count(*) FROM reference_evidence") == specs.Sum(s => s.YamlFacts + s.MetaFacts), "full_database_counts");
        Require(Scalar("SELECT count(*) FROM staging_metadata WHERE state='validated' AND candidate_status='valid_complete' AND coverage_schema='full_rebuild_coverage_v2'") == 1 &&
            Scalar("SELECT count(*) FROM conflicted_meta_paths") == 0 &&
            Scalar("SELECT count(*) FROM meta_projection_overflow_paths") == 0 &&
            Scalar("SELECT count(*) FROM reference_edges") == 64, "full_metadata_edges_coverage");
        using var candidateDigest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var spec in specs)
        {
            using var identity = connection.CreateCommand();
            identity.CommandText = "SELECT source_path,source_sha256,meta_sha256,source_length,validity,completeness,freshness,resource_class,node_kind,outgoing_coverage FROM assets WHERE guid=$guid";
            identity.Parameters.AddWithValue("$guid", spec.Guid);
            using (var row = identity.ExecuteReader())
            {
                Require(row.Read() && row.GetString(0) == "Assets/" + spec.Name && row.GetString(1) == spec.SourceSha256 &&
                    row.GetString(2) == spec.MetaSha256 && row.GetInt64(3) == spec.SourceBytes && row.GetString(4) == "valid" &&
                    row.GetString(5) == "complete" && row.GetString(6) == "candidate" &&
                    row.GetString(7) == "yaml_candidate" && row.GetString(8) == "structured" && row.GetString(9) == "structured", "full_identity_coverage:" + spec.Name);
                Require(!row.Read(), "duplicate_asset");
            }
            using var yaml = new Digest(); using var meta = new Digest();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT source_guid,target_guid,relation,source_path,provider,document_index,document_class_id,document_anchor,document_stripped,field_path,source_line,source_column,target_file_id,serialized_type,meta_first_type,meta_first_assembly,meta_first_name FROM reference_evidence WHERE source_guid=$guid ORDER BY provider,coalesce(document_index,-1),source_line,source_column,field_path,target_guid";
            command.Parameters.AddWithValue("$guid", spec.Guid);
            using (var row = command.ExecuteReader())
            {
                while (row.Read())
                {
                    long? N(int i) => row.IsDBNull(i) ? null : row.GetInt64(i);
                    string? S(int i) => row.IsDBNull(i) ? null : row.GetString(i);
                    var fact = new Semantic(row.GetString(0), row.GetString(1), row.GetString(2), row.GetString(3), row.GetString(4),
                        (int?)N(5), N(6), N(7), row.IsDBNull(8) ? null : row.GetInt64(8) != 0,
                        row.GetString(9), row.GetInt64(10), row.GetInt64(11), N(12), (int?)N(13), S(14), S(15), S(16));
                    if (fact.Provider == "unity_yaml_v1") yaml.Add(fact);
                    else { Require(fact.Provider == "meta_yaml_v1", "unexpected_provider"); meta.Add(fact); }
                }
            }
            var resource = new Resource(spec.Name, spec.Guid, spec.SourceSha256, spec.MetaSha256,
                yaml.Count, yaml.Finish(), meta.Count, meta.Finish(), "completed");
            resources.Add(resource); candidateDigest.AppendData(JsonSerializer.SerializeToUtf8Bytes(resource));
            using var attempts = connection.CreateCommand();
            attempts.CommandText = "SELECT provider,committed_fact_count,source_bytes_read FROM file_attempts WHERE source_guid=$guid ORDER BY provider";
            attempts.Parameters.AddWithValue("$guid", spec.Guid);
            using var terminal = attempts.ExecuteReader(); var attemptCount = 0;
            while (terminal.Read())
            {
                var yamlAttempt = terminal.GetString(0) == "unity_yaml_v1";
                Require(yamlAttempt || terminal.GetString(0) == "meta_yaml_v1", "full_attempt_provider");
                Require(terminal.GetInt64(1) == (yamlAttempt ? spec.YamlFacts : spec.MetaFacts), "full_attempt_multiplicity");
                if (yamlAttempt) Require(terminal.GetInt64(2) == spec.SourceBytes, "full_attempt_source_bytes");
                attemptCount++;
            }
            Require(attemptCount == 2, "full_per_resource_attempt_count");
        }
        // Explicit complete/coverage metadata, attempts and integrity remain F-only invariants.
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA integrity_check";
            Require((string?)command.ExecuteScalar() == "ok", "generated_database_integrity");
        }
        return Convert.ToHexString(candidateDigest.GetHashAndReset()).ToLowerInvariant();
    }

    private static double Median(IEnumerable<double> values) { var a = values.Order().ToArray(); return a[a.Length / 2]; }
    private static double Seconds(Observation o) => o.Measured.Process.WallTicks / (double)Stopwatch.Frequency;
    private static double Range(IEnumerable<double> values) { var a = values.ToArray(); return (a.Max() - a.Min()) / Median(a); }
    private static bool Signal(List<Observation> observations, char mode)
    {
        var one = observations.Where(o => o.Cell == mode + "1").OrderBy(o => o.Round).ToArray();
        var two = observations.Where(o => o.Cell == mode + "2").OrderBy(o => o.Round).ToArray();
        var improvement = 1 - Median(two.Select(Seconds)) / Median(one.Select(Seconds));
        return observations.All(o => Seconds(o) >= 1) && one.Zip(two).All(p => Seconds(p.First) > Seconds(p.Second)) &&
            improvement > .10 && improvement > 2 * observations.GroupBy(o => o.Cell).Max(g => Range(g.Select(Seconds)));
    }
    private static object[] Compare(List<Observation> observations) => new[] { 'P', 'F' }.Select(mode => (object)new {
        mode = mode.ToString(), signal = Signal(observations, mode),
        median_width_speedup = Median(observations.Where(o => o.Cell == mode + "1").Select(Seconds)) /
            Median(observations.Where(o => o.Cell == mode + "2").Select(Seconds)),
        rounds = Enumerable.Range(1, 3).Select(round => new { round,
            width_speedup = Seconds(observations.Single(o => o.Round == round && o.Cell == mode + "1")) /
                Seconds(observations.Single(o => o.Round == round && o.Cell == mode + "2")) }),
        cells = observations.Where(o => o.Cell[0] == mode).GroupBy(o => o.Cell).Select(group => new {
            cell = group.Key, wall_seconds_min = group.Min(Seconds), wall_seconds_median = Median(group.Select(Seconds)),
            wall_seconds_max = group.Max(Seconds), relative_range = Range(group.Select(Seconds)),
            cpu_ms_median = Median(group.Select(o => o.Measured.Process.CpuMilliseconds)),
            allocated_bytes_median = Median(group.Select(o => (double)o.Measured.Process.AllocatedBytes)),
            gc_pause_ms_median = Median(group.Select(o => o.Measured.Process.GcPauseMilliseconds)),
            average_cores = group.Select(o => o.Measured.Process.CpuMilliseconds / (Seconds(o) * 1000)).ToArray() })
    }).ToArray();
    private static string Decision(List<Observation> observations) => Signal(observations, 'P')
        ? Signal(observations, 'F') ? "Generated scaling signal in P and F; no demonstrated coupling loss; stop at representative-input gap."
            : "P scales under fixed rule but F does not; investigate pipeline coupling; F noise remains a limitation."
        : "INCONCLUSIVE: P scaling signal not established under fixed duration/range rule; stop at generated workload/noise gap; core/resource attribution needs discriminating evidence.";
    private static void WriteNew(string path, object value)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, Json);
        Require(bytes.Length <= 8 * 1024 * 1024, "evidence_bound");
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read); stream.Write(bytes);
    }
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string FileHash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(); }
    private static string Env(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException("missing:" + name);
    private static void Require(bool condition, string reason) { if (!condition) throw new InvalidOperationException(reason); }
}
#endif
