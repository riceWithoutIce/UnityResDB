#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static partial class PreparationParserOverlap
{
    internal static string Evidence => Env("RESDB_OVERLAP_EVIDENCE");
    internal static string Work => Env("RESDB_OVERLAP_WORK");
    internal static string SourceSnapshot => Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256");
    internal static string HarnessHash => Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256");
    internal static string ProductionHash => Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256");
    internal static long Deadline;
    internal static void CheckBudget() => Require(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() < Deadline - 10000,
        "overlap_comparison_budget");
    internal static long DirectoryBytes(string root) => Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
        .Sum(path => { try { return new FileInfo(path).Length; } catch (FileNotFoundException) { return 0; } });

    internal static int Run(ProjectServicePaths paths)
    {
        Directory.CreateDirectory(Evidence); Directory.CreateDirectory(Work);
        var phase = "checks"; var observations = new List<Cell>(); var started = Stopwatch.StartNew();
        try
        {
            Require(HashFile(Assembly.GetExecutingAssembly().Location) == HarnessHash, "overlap_parent_build_binding");
            Write(Path.Combine(Evidence, "recipe.json"), new { version = 1, count = MainCount, seed = 163,
                order = new[] { "A1", "S1", "O1", "O2", "S2", "A2" }, directory_limit = DirectoryLimit,
                body_limit = 128L << 20, reference_limit = 100000, stage_limit = 512L << 20,
                source_snapshot = SourceSnapshot, harness_hash = HarnessHash, production_hash = ProductionHash,
                limits = Limits, animation_profile = "Default", preparation_started = "2026-10-24T22:19:39.0427444+08:00" });
            Checks(paths);
            phase = "generation";
            Deadline = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 600000;
            var comparisonClock = Stopwatch.StartNew();
            Write(Path.Combine(Evidence, "comparison-start.json"), new { started_utc_ms = Deadline - 600000,
                deadline_utc_ms = Deadline, work_deadline_utc_ms = Deadline - 10000 });
            var corpus = Generate(Path.Combine(Work, "main-corpus"), Enumerable.Range(0, MainCount).ToArray());
            Require(corpus.References.Length == 4096, "overlap_recipe_reference_count");
            Write(Path.Combine(Evidence, "input-manifest.json"), corpus);
            foreach (var name in new[] { "A1", "S1", "O1", "O2", "S2", "A2" })
            {
                phase = name; CheckBudget(); VerifyCorpus(corpus);
                var nonce = Guid.NewGuid().ToString("N"); var output = Path.Combine(Evidence, "cell-" + name + ".json");
                var startInfo = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false,
                    RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true,
                    WorkingDirectory = Work };
                startInfo.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
                foreach (var argument in new[] { "preparation-parser-overlap-child", paths.ProjectRoot,
                    Path.GetFileName(paths.RunRoot), Path.Combine(corpus.Root, "input-manifest.json"), name,
                    nonce, Deadline.ToString(), output }) startInfo.ArgumentList.Add(argument);
                using var process = Process.Start(startInfo)!;
                var processId = process.Id; var processStart = process.StartTime.ToUniversalTime().Ticks;
                var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync();
                var remaining = Math.Max(1, Deadline - 10000 - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                var exited = process.WaitForExit((int)Math.Min(int.MaxValue, remaining));
                if (!exited) { process.Kill(entireProcessTree: true); process.WaitForExit(); }
                File.WriteAllText(Path.Combine(Evidence, "cell-" + name + ".stdout.log"), stdout.GetAwaiter().GetResult());
                File.WriteAllText(Path.Combine(Evidence, "cell-" + name + ".stderr.log"), stderr.GetAwaiter().GetResult());
                Write(Path.Combine(Evidence, "cell-" + name + ".caller.json"), new { process_id = processId,
                    process_start_utc_ticks = processStart, exit_code = process.ExitCode, exited,
                    stdout_closed = stdout.IsCompletedSuccessfully, stderr_closed = stderr.IsCompletedSuccessfully,
                    nonce, output_sha256 = File.Exists(output) ? HashFile(output) : null });
                Require(exited && process.ExitCode == 0 && stdout.IsCompletedSuccessfully && stderr.IsCompletedSuccessfully,
                    "overlap_child_failed:" + name);
                var cell = Read<Cell>(output);
                Require(cell.Name == name && cell.Nonce == nonce && cell.ProcessId == processId && cell.ProcessStartUtcTicks == processStart &&
                    cell.SourceSnapshot == SourceSnapshot && cell.HarnessHash == HarnessHash && cell.ProductionHash == ProductionHash &&
                    cell.InputHash == corpus.Sha256 && cell.Joined && cell.Sealed == (name[0] == 'A' ? 0 : MainCount) &&
                    cell.Imported == cell.Sealed, "overlap_child_binding");
                if (observations.Count != 0) Require(cell.LogicalSha256 == observations[0].LogicalSha256 &&
                    cell.SemanticSha256 == observations[0].SemanticSha256 && cell.ManifestSha256 == observations[0].ManifestSha256,
                    "overlap_cross_cell_semantic_difference");
                observations.Add(cell); Console.WriteLine("OVERLAP_CELL|" + name + "|" + cell.CombinedSeconds);
                Require(DirectoryBytes(Work) <= DirectoryLimit, "overlap_directory_cap"); CheckBudget();
            }
            VerifyCorpus(corpus);
            var a1 = observations[0]; var s1 = observations[1]; var o1 = observations[2];
            var o2 = observations[3]; var s2 = observations[4]; var a2 = observations[5];
            var drift = Math.Abs(a1.CombinedSeconds - a2.CombinedSeconds) / Math.Min(a1.CombinedSeconds, a2.CombinedSeconds);
            var signal = o1.CombinedSeconds / a1.CombinedSeconds <= .90 && o2.CombinedSeconds / a2.CombinedSeconds <= .90 &&
                a1.CombinedSeconds - o1.CombinedSeconds >= 1 && a2.CombinedSeconds - o2.CombinedSeconds >= 1 && drift <= .10;
            var manifestPenalty = o1.ManifestSeconds / a1.ManifestSeconds > 1.10 || o2.ManifestSeconds / a2.ManifestSeconds > 1.10;
            // Evidence and self-contained candidates are retained; only closed job-owned corpus trees are removed.
            var inputBytes = DirectoryBytes(corpus.Root); Directory.Delete(corpus.Root, recursive: true);
            Write(Path.Combine(Evidence, "comparison.json"), new { schema = "unity-resdb-preparation-parser-overlap-v1",
                status = "complete", functional_verdict = "PASS", performance_verdict = signal ?
                    (manifestPenalty ? "DISCUSS_MANIFEST_PENALTY" : "CONTINUE_SIGNAL") : (drift > .10 ? "INCONCLUSIVE" : "DEFER"),
                source_snapshot = SourceSnapshot, harness_hash = HarnessHash, production_hash = ProductionHash,
                input_sha256 = corpus.Sha256, cells = observations, a_drift = drift,
                o1_a1 = o1.CombinedSeconds / a1.CombinedSeconds, o2_a2 = o2.CombinedSeconds / a2.CombinedSeconds,
                s1_a1 = s1.CombinedSeconds / a1.CombinedSeconds, s2_a2 = s2.CombinedSeconds / a2.CombinedSeconds,
                o1_s1 = o1.CombinedSeconds / s1.CombinedSeconds, o2_s2 = o2.CombinedSeconds / s2.CombinedSeconds,
                manifest_penalty = manifestPenalty, comparison_elapsed_seconds = comparisonClock.Elapsed.TotalSeconds,
                all_caller_outputs_closed = true, input_tree_removed = !Directory.Exists(corpus.Root), input_bytes = inputBytes,
                retained_work_bytes = DirectoryBytes(Work), no_active_publication = true,
                claim = "generated ordinary-route mechanism only; no ZT/cold-disk/full-publication acceptance" });
            Require(comparisonClock.Elapsed.TotalSeconds < 600, "overlap_final_evidence_budget"); return 0;
        }
        catch (Exception error)
        {
            Write(Path.Combine(Evidence, "failure.json"), new { phase, original_error = error.ToString(),
                completed_cells = observations, elapsed_seconds = started.Elapsed.TotalSeconds, no_retry = true,
                comparison_started = Deadline != 0, source_snapshot = SourceSnapshot });
            Console.Error.WriteLine(error); return 1;
        }
    }

    internal static int Child(string[] args)
    {
        var name = args[3]; var output = args[6];
        try
        {
            Deadline = long.Parse(args[5]); CheckBudget();
            Require(HashFile(Assembly.GetExecutingAssembly().Location) == HarnessHash, "overlap_child_binary");
            var paths = new ProjectServicePaths(args[0], args[1] + "-" + name);
            Directory.CreateDirectory(paths.RunRoot);
            var warm = Generate(Path.Combine(Work, "warm-" + name), new[] { 0, 1024, 1536 });
            _ = RunCell(paths, warm, "warm-" + name, 'S', args[4], sampling: false).GetAwaiter().GetResult();
            Directory.Delete(warm.Root, recursive: true);
            var corpus = Read<Corpus>(args[2]); VerifyCorpus(corpus); CheckBudget();
            var cell = RunCell(paths, corpus, name, name[0], args[4], sampling: true).GetAwaiter().GetResult();
            Write(output, cell); CheckBudget(); return 0;
        }
        catch (Exception error)
        {
            Write(output + ".failure.json", new { name, original_error = error.ToString(), no_retry = true });
            Console.Error.WriteLine(error); return 1;
        }
    }

    private static async Task<Cell> RunCell(ProjectServicePaths paths, Corpus corpus, string name, char mode,
        string nonce, bool sampling)
    {
        using var stop = new CancellationTokenSource();
        stop.CancelAfter(TimeSpan.FromMilliseconds(Math.Max(1, Deadline - 10000 - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())));
        var token = stop.Token; var root = Root(corpus);
        var workRoot = paths.CreateCaseRoot("overlap-" + name); Directory.CreateDirectory(workRoot);
        var dbPath = Path.Combine(workRoot, "candidate.sqlite");
        StageStore? stage = mode == 'A' ? null : new(Path.Combine(workRoot, "stage"));
        var prepared = 0; long preparedBytes = 0; var preparing = 0; var parsing = 0;
        var peakSlots = 0; var peakPreparing = 0; var peakParsing = 0; long peakDirectory = 0;
        var firstParser = -1d; var manifestSeconds = -1d; var process = Process.GetCurrentProcess();
        var cpuStart = process.TotalProcessorTime.TotalSeconds; var preparationCpu = 0d;
        var clock = Stopwatch.StartNew();
        using var samples = sampling ? new StreamWriter(Path.Combine(Evidence, "cell-" + name + ".samples.jsonl"), false, Encoding.UTF8) : null;
        var samplerGate = new object(); Aggregator.SingleWriterFactAggregator? writer = null;
        BlockingCollection<ManifestRecord>? queue = null;
        void ObserveSlots()
        {
            var p = Volatile.Read(ref preparing); var y = Volatile.Read(ref parsing);
            Require(p + y <= 2 && p <= 2 && y <= 2, "overlap_shared_slot_cap");
            if (mode == 'O') Require(p == 0 || y <= 1, "overlap_coexistence_cap");
            UpdateMax(ref peakSlots, p + y); UpdateMax(ref peakPreparing, p); UpdateMax(ref peakParsing, y);
        }
        PreparationWriterHarnessControl.PreparationStarted.Value = _ => { Interlocked.Increment(ref preparing); ObserveSlots(); };
        PreparationWriterHarnessControl.PreparationFinished.Value = _ => Interlocked.Decrement(ref preparing);
        void Sample()
        {
            lock (samplerGate)
            {
                process.Refresh(); var bytes = DirectoryBytes(Work);
                Interlocked.Exchange(ref peakDirectory, Math.Max(Interlocked.Read(ref peakDirectory), bytes));
                Require(bytes <= DirectoryLimit, "overlap_directory_cap");
                samples?.WriteLine(JsonSerializer.Serialize(new Sample(clock.Elapsed.TotalSeconds, Volatile.Read(ref prepared),
                    Interlocked.Read(ref preparedBytes), stage?.Sealed ?? 0, stage?.Imported ?? 0,
                    Volatile.Read(ref preparing), Volatile.Read(ref parsing), queue?.Count ?? 0,
                    writer?.CaptureMetrics() ?? (object)new { unavailable = true },
                    process.TotalProcessorTime.TotalSeconds - cpuStart, process.WorkingSet64, bytes, stage?.Bytes ?? 0), Json));
                samples?.Flush();
            }
        }
        Exception? samplingFailure = null;
        using var sampleTimer = sampling ? new Timer(_ => { try { Sample(); } catch (Exception e) { samplingFailure = e; stop.Cancel(); } }, null, 1000, 1000) : null;
        Task? earlyParser = null;
        var scheduled = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);
        async Task Parse(ManifestRecord record)
        {
            token.ThrowIfCancellationRequested(); Interlocked.Increment(ref parsing); ObserveSlots();
            lock (samplerGate) if (firstParser < 0) firstParser = clock.Elapsed.TotalSeconds;
            try
            {
                await IndexWorkerProcess.PreparationParserOverlapParse(record,
                    Path.Combine(corpus.Root, record.LogicalPath.Replace('/', Path.DirectorySeparatorChar)),
                    "overlap-yaml-" + record.Guid, mode == 'A' ? writer : null, stage, token);
            }
            finally { Interlocked.Decrement(ref parsing); }
        }
        try
        {
            // Match current fresh Full policy; initialization belongs to combined time.
            writer = new(dbPath, Limits, cancellationToken: token,
                coverageSchema: Aggregator.AggregatorDatabase.MetaCoverageSchema,
                storagePolicy: Aggregator.AggregatorStoragePolicy.FreshFullCandidateFast,
                consumerCollectionPolicy: Aggregator.AggregatorConsumerCollectionPolicy.FreshFullRebuild);
            var inventory = Capture(root, token);
            if (mode == 'O')
            {
                queue = new(32);
                earlyParser = Task.Run(async () =>
                {
                    try { foreach (var record in queue.GetConsumingEnumerable(token)) await Parse(record); }
                    catch { stop.Cancel(); throw; }
                }, token);
            }
            IEnumerable<ManifestRecord> Records()
            {
                foreach (var record in Scan(inventory, root, mode == 'O' ? 1 : 2, token))
                {
                    Require(record.State == ManifestRecordState.Indexed && record.ResourceClass == "yaml_candidate", "overlap_route_scope");
                    Interlocked.Increment(ref prepared); Interlocked.Add(ref preparedBytes, record.SourceFingerprint!.Length);
                    if (queue != null && queue.TryAdd(record)) Require(scheduled.TryAdd(record.LogicalPath, 0), "overlap_schedule_duplicate");
                    yield return record;
                }
            }
            ReconcileManifestSnapshot manifest;
            try
            {
                manifest = ReconcileManifestStore.Publish(paths, Path.Combine(workRoot, "manifest"),
                    new(new string('a', 64), new[] { root.Scope }), Records(), IndexWorkerProcess.ManifestOptions);
            }
            finally { queue?.CompleteAdding(); }
            manifestSeconds = clock.Elapsed.TotalSeconds;
            preparationCpu = process.TotalProcessorTime.TotalSeconds - cpuStart;
            if (earlyParser != null) await earlyParser;
            var accepted = ReconcileManifestStore.ReadRecords(manifest, IndexWorkerProcess.ManifestOptions).ToArray();
            await Parallel.ForEachAsync(accepted.Where(r => !scheduled.ContainsKey(r.LogicalPath)),
                new ParallelOptions { MaxDegreeOfParallelism = 2, CancellationToken = token }, async (record, _) => await Parse(record));
            if (stage != null) foreach (var record in accepted) await stage.Import(record, writer, token);
            await writer.PublishAsync(new Aggregator.CandidateCatalogCompleted(accepted.Length, 0, 0, 0)
                { MetaCoverage = new(0, Array.Empty<string>(), false) }, token);
            var result = await writer.CompleteAsync();
            await writer.DisposeAsync(); writer = null;
            stage?.AssertEmpty();
            Require(preparing == 0 && parsing == 0 && (earlyParser == null || earlyParser.IsCompletedSuccessfully), "overlap_not_joined");
            if (sampleTimer != null) await sampleTimer.DisposeAsync();
            Sample(); Require(samplingFailure == null, "overlap_sampling_failure:" + samplingFailure);
            var combinedSeconds = clock.Elapsed.TotalSeconds;
            var cpuSeconds = process.TotalProcessorTime.TotalSeconds - cpuStart;
            // Closed-candidate semantic checks are reported separately and included in the 600s envelope.
            var check = Stopwatch.StartNew(); var snapshot = result.Database;
            ValidateExpected(corpus, snapshot);
            var semantic = new { snapshot.CoverageSchema, snapshot.CandidateStatus,
                assets = snapshot.Assets.OrderBy(a => a.SourcePath, StringComparer.Ordinal),
                attempts = snapshot.Attempts.OrderBy(a => a.SourcePath, StringComparer.Ordinal),
                evidence = snapshot.Evidence.OrderBy(e => e.SourcePath, StringComparer.Ordinal).ThenBy(e => e.SourceLine).ThenBy(e => e.SourceColumn),
                edges = snapshot.Edges.OrderBy(e => e.SourceGuid, StringComparer.Ordinal).ThenBy(e => e.TargetGuid, StringComparer.Ordinal).ThenBy(e => e.Relation) };
            var semanticBytes = JsonSerializer.SerializeToUtf8Bytes(semantic, Json);
            if (sampling) File.WriteAllBytes(Path.Combine(Evidence, "cell-" + name + ".semantic.json"), semanticBytes);
            var manifestHash = Hash(Encoding.UTF8.GetBytes(HashFile(manifest.DescriptorPath) + HashFile(manifest.RecordsPath) + HashFile(manifest.IdentityPath)));
            Require(!File.Exists(dbPath + "-wal") && !File.Exists(dbPath + "-journal"), "overlap_database_sidecar_open");
            return new(name, nonce, process.Id, process.StartTime.ToUniversalTime().Ticks, SourceSnapshot,
                HarnessHash, ProductionHash, corpus.Sha256, combinedSeconds, manifestSeconds, firstParser, cpuSeconds,
                preparationCpu, peakSlots, peakPreparing, peakParsing, peakDirectory, stage?.PeakBytes ?? 0,
                stage?.Sealed ?? 0, stage?.Imported ?? 0, snapshot.LogicalContentSha256, Hash(semanticBytes), manifestHash,
                true, check.Elapsed.TotalSeconds, process.PeakWorkingSet64);
        }
        finally
        {
            stop.Cancel(); queue?.CompleteAdding();
            if (earlyParser != null) { try { await earlyParser; } catch { } }
            if (sampleTimer != null) await sampleTimer.DisposeAsync();
            if (writer != null) await writer.DisposeAsync();
            queue?.Dispose();
            PreparationWriterHarnessControl.PreparationStarted.Value = null;
            PreparationWriterHarnessControl.PreparationFinished.Value = null;
        }
    }
    private static void UpdateMax(ref int location, int value)
    { int old; do { old = Volatile.Read(ref location); } while (value > old && Interlocked.CompareExchange(ref location, value, old) != old); }
    internal static void ValidateExpected(Corpus corpus, Aggregator.StagingDatabaseSnapshot snapshot)
    {
        Require(snapshot.AssetCount == corpus.Inputs.Length && snapshot.CompletedAttemptCount == corpus.Inputs.Length &&
            snapshot.FailedAttemptCount == 0 && snapshot.CancelledAttemptCount == 0 && snapshot.ProvisionalFactCount == 0 &&
            snapshot.CandidateStatus == "valid_complete" && snapshot.EvidenceCount == corpus.References.Length &&
            snapshot.IntegrityResults.All(i => i == "ok"), "overlap_expected_lifecycle");
        foreach (var input in corpus.Inputs)
        {
            var asset = snapshot.Assets.Single(a => a.SourcePath == input.LogicalPath);
            Require(asset.Guid == input.Guid && asset.SourceSha256 == input.SourceSha256 && asset.MetaSha256 == input.MetaSha256 &&
                asset.SourceLength == input.SourceBytes && asset.Completeness == "complete", "overlap_expected_asset");
        }
        var actual = snapshot.Evidence.OrderBy(e => e.SourcePath, StringComparer.Ordinal).ThenBy(e => e.SourceLine).ToArray();
        var expected = corpus.References.OrderBy(e => e.SourcePath, StringComparer.Ordinal).ThenBy(e => e.SourceLine).ToArray();
        for (var index = 0; index < expected.Length; index++)
        {
            var e = expected[index]; var a = actual[index];
            Require(a.SourceGuid == e.SourceGuid && a.TargetGuid == e.TargetGuid && a.SourcePath == e.SourcePath &&
                a.Relation == "serialized_reference" && a.FieldPath == e.FieldPath && a.SourceLine == e.SourceLine &&
                a.SourceColumn == e.SourceColumn && a.TargetFileId == e.TargetFileId && a.SerializedType == e.SerializedType &&
                a.DocumentIndex == 0 && a.DocumentClassId == 21 && a.DocumentAnchor == 1 && a.DocumentStripped == false &&
                a.TargetState == (e.TargetGuid == Missing ? "missing_target" : "project_target"),
                "overlap_independent_reference:" + JsonSerializer.Serialize(new { expected = e, actual = a }));
        }
        var edges = corpus.References.Select(e => (e.SourceGuid, e.TargetGuid)).Distinct().ToArray();
        Require(snapshot.EdgeCount == edges.Length && snapshot.Edges.All(a => edges.Contains((a.SourceGuid, a.TargetGuid)) &&
            a.Relation == "serialized_reference"), "overlap_expected_edges");
    }
}
#endif
