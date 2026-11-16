#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;
using J = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal;

namespace Rice.UnityResDB.ProjectService;

internal static class Task329PublicationReadControls
{
    private sealed record Fixture(ProjectServicePaths Paths, J Journal, FormalBaseObservationStore Store, string Epoch, string Generation)
    {
        internal string Active => Path.Combine(Paths.PublicationRoot, "active-generation.json");
        internal string Manifest => Path.Combine(Paths.PublicationRoot, "generations", Generation, "generation.json");
        internal string Gap => Path.Combine(Paths.PocRoot, "formal-observation-gap-" + Epoch + ".json");
    }
    internal static int Run(ProjectServicePaths paths)
    {
        var root = paths.CreateCaseRoot("task329-publication-read"); var cases = new List<string>();
        void Need(bool ok, string label) { if (!ok) throw new InvalidDataException("task329_" + label); cases.Add(label); }
        Fixture Create(string name)
        {
            var f = Build(Path.Combine(root, name));
            Need(f.Store.CaptureSnapshot() is { State: "fresh", Reason: "caught_up", Online: true }, name + "_actual_store_fresh");
            return f;
        }
        FileStream Hold(string p) => new(p, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        FormalBaseObservationSnapshot Busy(Fixture f) { using var held = Hold(f.Active); return f.Store.CaptureSnapshot(); }
        object? Get(FormalBaseObservationStore s, string n) => typeof(FormalBaseObservationStore).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(s);
        void Age(FormalBaseObservationStore s) => typeof(FormalBaseObservationStore).GetField("lastAdvance", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(s, Stopwatch.GetTimestamp() - 6 * Stopwatch.Frequency);

        var simple = Create("short-pointer-busy");
        var advance = Get(simple.Store, "lastAdvance"); var hb = Get(simple.Store, "heartbeat");
        Need(Busy(simple) is { State: "unavailable", Reason: "applied_binding_invalid", Online: false }, "native_pointer_sharing_unavailable");
        Need(!File.Exists(simple.Gap) && Equals(advance, Get(simple.Store, "lastAdvance")) && Equals(hb, Get(simple.Store, "heartbeat")), "same_heartbeat_busy_does_not_renew_or_latch");
        Need(simple.Store.CaptureSnapshot().State == "fresh", "release_full_reread_fresh");
        using (simple.Journal.Lock()) Need(true, "pointer_busy_released_queue_lock");

        var sustained = Create("timely-producer-sustained-pointer-busy");
        var prior = (long)Get(sustained.Store, "heartbeat")!;
        using (var held = Hold(sustained.Active))
        {
            var timer = Stopwatch.StartNew(); var stayedUnavailable = true; var captures = 0;
            while (timer.Elapsed < TimeSpan.FromSeconds(5.4))
            {
                sustained.Journal.Heartbeat(sustained.Epoch);
                stayedUnavailable &= sustained.Store.CaptureSnapshot() is { State: "unavailable", Reason: "applied_binding_invalid", Online: false };
                captures++; Thread.Sleep(200);
            }
            Need(stayedUnavailable && captures > 10 && !File.Exists(sustained.Gap), "timely_producer_over_five_seconds_pointer_busy_not_gap");
        }
        Need((long)Get(sustained.Store, "heartbeat")! > prior && sustained.Store.CaptureSnapshot().State == "fresh", "actual_heartbeat_advances_and_release_fresh");

        var stale = Create("stalled-producer"); Age(stale.Store);
        Need(Busy(stale).Reason == "observation_gap" && File.Exists(stale.Gap), "five_second_stall_precedes_pointer_read");
        var oldGap = File.ReadAllBytes(stale.Gap); stale.Journal.Heartbeat(stale.Epoch);
        Need(Busy(stale).Reason == "observation_gap" && stale.Store.CaptureSnapshot().Reason == "observation_gap" && oldGap.SequenceEqual(File.ReadAllBytes(stale.Gap)), "old_gap_busy_release_never_clear");

        var malformed = Create("malformed-pointer"); File.WriteAllText(malformed.Active, "{bad");
        Need(malformed.Store.CaptureSnapshot().Reason == "observation_gap", "malformed_pointer_json_latches");
        var manifestBusy = Create("manifest-busy");
        using (var held = Hold(manifestBusy.Manifest)) Need(manifestBusy.Store.CaptureSnapshot().Reason == "observation_gap", "manifest_sharing_not_covered");
        var manifestBad = Create("manifest-bad"); File.WriteAllText(manifestBad.Manifest, "{}");
        Need(manifestBad.Store.CaptureSnapshot().Reason == "applied_binding_invalid", "manifest_digest_mismatch_unchanged");
        var otherIo = Create("other-pointer-io"); File.Delete(otherIo.Active); Directory.CreateDirectory(otherIo.Active);
        Need(otherIo.Store.CaptureSnapshot().Reason == "observation_gap", "other_pointer_io_latches");
        var chain = Create("invalid-chain");
        var producer = chain.Journal.ReadProducer(); File.WriteAllText(chain.Journal.EpochPath(J.S(producer, "queue_epoch"), "head.json"), "{bad");
        Need(Busy(chain).Reason == "observation_gap", "invalid_chain_before_busy_latches");
        var cancelled = Create("cancelled");
        using (var cancel = new CancellationTokenSource())
        { cancel.Cancel(); var stopped = false; try { BusyWithToken(cancelled, cancel.Token); } catch (OperationCanceledException) { stopped = true; } Need(stopped && !File.Exists(cancelled.Gap), "cancel_propagates_without_gap"); }

        var query = Create("query-busy-side");
        var identity = new ExternalQueryWireIdentity(query.Journal.ProjectId, query.Journal.InstanceId, query.Journal.ConfigHash);
        var request = new FormalBaseWireRequest(Guid.NewGuid().ToString("D"), identity, "status", true, null, null, null, 4);
        FormalBaseQueryEnvelope Call(bool requireFresh, int side)
        {
            var capture = 0;
            return FormalBaseQueryCodec.Decode(FormalBaseQueryObservedService.Execute(request with { RequireFresh = requireFresh }, query.Paths.PublicationRoot,
                token => ++capture == side ? BusyWithToken(query, token) : query.Store.CaptureSnapshot(token), new(CancellationToken.None)), new(CancellationToken.None));
        }
        Need(Call(true, 0).Result is FormalBaseWireObserved { Freshness.State: "fresh" }, "actual_store_query_positive_fresh");
        foreach (var side in new[] { 1, 2 })
        {
            Need(Call(true, side).Error?.Code == "freshness_required", "query_busy_side_" + side + "_rejects_fresh");
            Need(Call(false, side).Result is FormalBaseWireObserved { Freshness.State: "unavailable" }, "query_busy_side_" + side + "_readable_unavailable");
        }
        Need(!File.Exists(query.Gap) && query.Store.CaptureSnapshot().State == "fresh", "query_release_full_actual_store_fresh");
        var report = Path.Combine(root, "result.json");
        File.WriteAllText(report, JsonSerializer.Serialize(new { status = "PASS", cases, evidence_class = "generated_actual_windows_pointer_lock_store_publication_query",
            target_accesses = 0, source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(typeof(Program).Assembly.Location))) }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("TASK329_PUBLICATION_READ_PASS " + cases.Count + " " + report); return 0;
    }

    private static FormalBaseObservationSnapshot BusyWithToken(Fixture f, CancellationToken token)
    { using var held = new FileStream(f.Active, FileMode.Open, FileAccess.ReadWrite, FileShare.None); return f.Store.CaptureSnapshot(token); }

    private static Fixture Build(string project)
    {
        foreach (var p in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(project, p));
        var paths = ProjectServicePaths.Production(project);
        var j = new J(paths.GeneratedRoot, Guid.NewGuid().ToString("D"), new string('a', 64), new string('b', 64));
        using var process = Process.GetCurrentProcess();
        var producer = j.StartProducer(Guid.NewGuid().ToString("D"), process.Id, new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
        var epoch = J.S(producer, "producer_epoch"); var store = new FormalBaseObservationStore(paths, j.ProjectId, j.InstanceId, j.ConfigHash);
        j.Heartbeat(epoch); store.CaptureSnapshot(); j.Heartbeat(epoch); store.CaptureSnapshot();
        var job = "job-" + Guid.NewGuid().ToString("N"); var fence = store.EstablishFence(job, null);
        var buildEpoch = Guid.NewGuid().ToString("D"); var generation = Guid.NewGuid().ToString("D");
        var db = Path.Combine(paths.RunRoot, "candidate.sqlite"); Directory.CreateDirectory(paths.RunRoot);
        var empty = Array.Empty<string>(); var scope = new[] { "Assets" };
        var coverage = new FormalBaseCoverage(new[] { "Material", "Animation" }, scope, empty,
            FormalBaseCoverage.HashStrings(scope, "formal-roots-v1"), FormalBaseCoverage.HashStrings(empty, "formal-exclusions-v1"),
            FormalBaseCoverage.HashStrings(empty, "formal-expected-v1"), 0, 0, 0, "not_observed");
        var context = new FormalBaseWriteContext(j.ProjectId, j.InstanceId, j.ConfigHash, buildEpoch, coverage, Array.Empty<FormalBaseIdentity>());
        async Task Write()
        {
            await using var writer = new SingleWriterFactAggregator(db, new(128, 8, new(16, 65536), new(16, 65536)), formalBaseContext: context);
            await writer.PublishAsync(new CandidateCatalogCompleted(0, 0, 0, 0)); await writer.CompleteAsync();
        }
        Write().GetAwaiter().GetResult();
        using (var snapshot = FormalBaseSnapshotStore.OpenReadOnly(db)) new ImmutableGenerationPublisher(paths.GeneratedRoot, paths.PublicationRoot).PublishFormalBase(snapshot, generation);
        string Hash(string p) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
        var manifest = Path.Combine(paths.PublicationRoot, "generations", generation, "generation.json");
        var active = Path.Combine(paths.PublicationRoot, "active-generation.json");
        using var activeDoc = JsonDocument.Parse(File.ReadAllBytes(active));
        var databaseHash = activeDoc.RootElement.GetProperty("database_sha256").GetString()!;
        var prepared = store.Prepare(job, buildEpoch, generation, Hash(manifest), new string('c', 64), new string('d', 64), new string('e', 64), databaseHash);
        // Capture validates these exact bound/hash-linked fixture receipts. This
        // seeds a controlled applied baseline; it is not worker/ConfirmPublished
        // evidence and never uses a historical/live consumer publication.
        var f = j.Read(Path.Combine(j.Root, "jobs", job, "fence.json"), "resdb-formal-base-fence-v1", J.MaximumControlBytes,
            "job_id", "parent_generation", "high_watermark", "chain_sha256", "continuity_revision", "producer_sha256");
        var a = j.Bound("resdb-formal-base-applied-v1", J.S(producer, "queue_epoch"), epoch, J.S(producer, "editor_session_id"));
        a["job_id"] = job; a["prepared_sha256"] = prepared.Sha256; a["parent_generation"] = null!; a["successor_generation"] = generation;
        a["high_watermark"] = 0L; a["chain_sha256"] = J.S(f, "chain_sha256"); a["active_sha256"] = Hash(active);
        a["manifest_sha256"] = Hash(manifest); a["database_sha256"] = databaseHash;
        j.Save(Path.Combine(j.Root, "jobs", job, "applied.json"), a, false);
        j.Save(j.EpochPath(J.S(producer, "queue_epoch"), "applied.json"), a, false);
        j.Heartbeat(epoch);
        return new(paths, j, store, epoch, generation);
    }
}
#endif
