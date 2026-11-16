using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using RiceWithoutIce.UnityResDB.Editor;
using J = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal;

namespace Rice.UnityResDB.ProjectService;

internal sealed record FormalBaseObservationSnapshot(string State, string Reason,
    string? ProducerSessionId, string? ProducerEpoch, string? QueueEpoch,
    long? ObservedWatermark, long? AppliedWatermark, string? AppliedGeneration,
    string? AppliedReceiptSha256, string StableKey, bool Online);

internal sealed record FormalBaseObservationFence(string JobId, string? ParentGeneration,
    string QueueEpoch, long HighWatermark, string Sha256);
internal sealed record FormalBaseObservationPrepared(string JobId, string BuildEpoch,
    string SuccessorGeneration, string Sha256);

internal sealed class FormalBaseObservationStore
{
    private readonly ProjectServicePaths paths;
    private readonly J journal;
    private readonly object sync = new();
    private string? observedProducer, lastHeartbeatHash, lastProducerState;
    private long heartbeat = -1, lastAdvance, largestHead = -1;
    private bool onlineEstablished, continuityLost;
    private IDictionary<string, object>? admittedMutationWindow;
    private IDictionary<string, object>? admittedMutationAdmission;
    private string? gapDiagnosticEpoch, contentionDiagnosticEpoch;
    private IDictionary<string, object>? diagnosticProducer;
    // Diagnostic clocks are separate from lastAdvance: none of these fields renews a lease.
    private long? previousCaptureStarted, previousCaptureCompleted;
    private CaptureTiming? captureTiming;
    private bool diagnosticProducerRead;
    private long? diagnosticLockRequested, diagnosticLockAcquired, diagnosticHeartbeatChecked;
    private sealed record CaptureTiming(long Requested, long Entered, DateTimeOffset RequestedUtc,
        long? PreviousStarted, long? PreviousCompleted, long PreviousAdvance,
        string? PreviousEpoch, long PreviousSequence, string? PreviousState);
    internal FormalBaseObservationStore(ProjectServicePaths paths, ExternalProjectConfiguration configuration)
        : this(paths, configuration.ProjectId, configuration.InstanceId, configuration.ConfigurationHash) { }
    internal FormalBaseObservationStore(ProjectServicePaths paths, string projectId, string instanceId, string configHash)
    { this.paths = paths; journal = new(paths.GeneratedRoot, projectId, instanceId, configHash); }

    internal FormalBaseObservationFence EstablishFence(string jobId, string? parentGeneration)
    {
        RequireJob(jobId); if (parentGeneration != null) J.Uuid(parentGeneration);
        using (journal.Lock())
        {
            var p = journal.ReadProducer(); var h = journal.ValidateHead(p);
            if (J.S(p, "state") != "observing" || !MatchesProcess(p)) throw J.Invalid();
            var f = Bound("resdb-formal-base-fence-v1", p);
            f["job_id"] = jobId; f["parent_generation"] = parentGeneration!;
            f["high_watermark"] = J.N(h, "high_watermark"); f["chain_sha256"] = J.S(h, "chain_sha256");
            f["continuity_revision"] = J.N(h, "continuity_revision"); f["producer_sha256"] = J.Hash(p);
            SaveNewSame(FencePath(jobId), f);
            return Fence(f);
        }
    }

    internal FormalBaseObservationFence? ReadFence(string jobId)
    {
        RequireJob(jobId); if (!File.Exists(FencePath(jobId))) return null;
        return Fence(ReadFenceRecord(jobId));
    }

    internal FormalBaseObservationPrepared Prepare(string jobId, string buildEpoch, string successorGeneration,
        string manifestSha256, string inputSealSha256, string coverageSha256, string logicalSha256, string databaseSha256)
    {
        J.Uuid(buildEpoch); J.Uuid(successorGeneration);
        foreach (var hash in new[] { manifestSha256, inputSealSha256, coverageSha256, logicalSha256, databaseSha256 }) J.Digest(hash);
        using (journal.Lock())
        {
            var f = ReadFenceRecord(jobId); ValidateFenceNow(f);
            var v = Bound("resdb-formal-base-prepared-v1", f);
            v["job_id"] = jobId; v["fence_sha256"] = J.Hash(f); v["build_epoch"] = buildEpoch;
            v["successor_generation"] = successorGeneration; v["manifest_sha256"] = manifestSha256;
            v["input_seal_sha256"] = inputSealSha256; v["coverage_sha256"] = coverageSha256;
            v["logical_sha256"] = logicalSha256; v["database_sha256"] = databaseSha256;
            SaveNewSame(PreparedPath(jobId), v);
            return new(jobId, buildEpoch, successorGeneration, J.Hash(v));
        }
    }

    // Caller owns the existing single Service publication authority; no queue lock crosses a worker await.
    internal void ConfirmPublished(string jobId, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var prepared = ReadPrepared(jobId); var f = ReadFenceRecord(jobId);
        using var session = FormalResourceBaseQuerySession.OpenActive(paths.PublicationRoot,
            journal.ProjectId, journal.InstanceId, journal.ConfigHash, token);
        var generation = J.S(prepared, "successor_generation");
        if (session.Generation != generation || session.BuildEpoch != J.S(prepared, "build_epoch") ||
            Hash(JsonSerializer.SerializeToUtf8Bytes(session.ReadCoverage(token))) != J.S(prepared, "coverage_sha256")) throw J.Invalid();
        VerifyInputSeal(jobId, prepared, session, token);
        var activePath = Path.Combine(paths.PublicationRoot, "active-generation.json");
        var manifestPath = Path.Combine(paths.PublicationRoot, "generations", generation, "generation.json");
        var active = ReadPublication(activePath, token);
        if (active.GetProperty("generation").GetString() != generation ||
            active.GetProperty("database_sha256").GetString() != J.S(prepared, "database_sha256") ||
            active.GetProperty("logical_content_sha256").GetString() != J.S(prepared, "logical_sha256")) throw J.Invalid();
        var activeHash = Hash(journal.ReadBytes(activePath, check: token.ThrowIfCancellationRequested));
        var manifestHash = Hash(journal.ReadBytes(manifestPath, check: token.ThrowIfCancellationRequested));
        using (journal.Lock())
        {
            token.ThrowIfCancellationRequested(); ValidateFenceNow(f, token);
            if (Hash(journal.ReadBytes(activePath, check: token.ThrowIfCancellationRequested)) != activeHash || J.S(prepared, "fence_sha256") != J.Hash(f)) throw J.Invalid();
            var applied = Bound("resdb-formal-base-applied-v1", f);
            applied["job_id"] = jobId; applied["prepared_sha256"] = J.Hash(prepared);
            applied["parent_generation"] = f["parent_generation"]; applied["successor_generation"] = generation;
            applied["high_watermark"] = J.N(f, "high_watermark"); applied["chain_sha256"] = J.S(f, "chain_sha256");
            applied["active_sha256"] = activeHash; applied["manifest_sha256"] = manifestHash;
            applied["database_sha256"] = J.S(prepared, "database_sha256");
            var pointerPath = journal.EpochPath(J.S(f, "queue_epoch"), "applied.json");
            if (File.Exists(pointerPath))
            {
                var current = ReadApplied(pointerPath);
                if (J.N(current, "high_watermark") > J.N(f, "high_watermark")) throw J.Invalid();
                if (J.S(current, "successor_generation") != generation &&
                    current["successor_generation"]?.ToString() != f["parent_generation"]?.ToString()) throw J.Invalid();
            }
            SaveNewSame(AppliedPath(jobId), applied);
            journal.Save(pointerPath, applied, true);
        }
    }

    internal void RecoverPublishedActive(CancellationToken token = default)
    {
        var jobs = Path.Combine(journal.Root, "jobs");
        if (!Directory.Exists(jobs) || !File.Exists(Path.Combine(paths.PublicationRoot, "active-generation.json"))) return;
        journal.Safe(jobs);
        var current = ReadPublication(Path.Combine(paths.PublicationRoot, "active-generation.json"), token).GetProperty("generation").GetString();
        var matches = new List<string>(); var count = 0;
        foreach (var path in Directory.EnumerateDirectories(jobs))
        {
            token.ThrowIfCancellationRequested(); if (++count > J.MaximumSequence) throw J.Invalid();
            var job = Path.GetFileName(path); RequireJob(job);
            if (!File.Exists(PreparedPath(job))) continue;
            var p = ReadPrepared(job);
            if (J.S(p, "successor_generation") == current) matches.Add(job);
        }
        if (matches.Count > 1) throw J.Invalid();
        if (matches.Count == 1) ConfirmPublished(matches[0], token);
    }

    private void VerifyInputSeal(string job, IDictionary<string, object> prepared, FormalResourceBaseQuerySession session, CancellationToken token)
    {
        var worker = new IndexWorkerPaths(paths, job);
        var sealPath = Path.Combine(worker.ControlRoot, job + ".formal-input-seal.json");
        paths.AssertOwned(sealPath);
        var bytes = journal.ReadBytes(sealPath, 262144, token.ThrowIfCancellationRequested);
        if (Hash(bytes) != J.S(prepared, "input_seal_sha256")) throw J.Invalid();
        using var seal = JsonDocument.Parse(bytes); var s = seal.RootElement;
        Exact(s, "schema", "project_id", "instance_id", "config_hash", "job_id", "build_epoch", "generation",
            "manifest_descriptor_sha256", "manifest_scope_hash", "roots", "exclusions", "sources");
        if (s.GetProperty("schema").GetString() != "resdb-formal-base-input-seal-v1" ||
            s.GetProperty("project_id").GetString() != journal.ProjectId || s.GetProperty("instance_id").GetString() != journal.InstanceId ||
            s.GetProperty("config_hash").GetString() != journal.ConfigHash || s.GetProperty("job_id").GetString() != job ||
            s.GetProperty("generation").GetString() != session.Generation || s.GetProperty("build_epoch").GetString() != session.BuildEpoch ||
            s.GetProperty("manifest_descriptor_sha256").GetString() != J.S(prepared, "manifest_sha256")) throw J.Invalid();
        var request = IndexWorkerProtocol.ReadRequest(paths, worker.RequestPath);
        if (request.Generation != session.Generation || request.FormalBase == null ||
            request.FormalBase.ManifestDescriptorSha256 != J.S(prepared, "manifest_sha256") ||
            HashFile(request.ManifestDescriptorPath, token) != J.S(prepared, "manifest_sha256") ||
            request.FormalBase.ManifestScopeHash != s.GetProperty("manifest_scope_hash").GetString()) throw J.Invalid();
        var coverage = session.ReadCoverage(token);
        if (!s.GetProperty("roots").EnumerateArray().Select(x => x.GetString()).SequenceEqual(coverage.Roots) ||
            !s.GetProperty("exclusions").EnumerateArray().Select(x => x.GetString()).SequenceEqual(coverage.Exclusions)) throw J.Invalid();
        var db = Path.Combine(paths.PublicationRoot, "generations", session.Generation, "resdb.sqlite");
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = db, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        connection.Open();
        var sources = s.GetProperty("sources"); if (sources.GetArrayLength() > 128) throw J.Invalid();
        using (var count = connection.CreateCommand())
        { count.CommandText = "SELECT count(*) FROM formal_base_expected"; if (Convert.ToInt64(count.ExecuteScalar()) != sources.GetArrayLength()) throw J.Invalid(); }
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var source in sources.EnumerateArray())
        {
            token.ThrowIfCancellationRequested(); var i = source.GetProperty("identity");
            Exact(source, "identity", "meta_hash");
            Exact(i, "ResourceGuid", "LogicalPath", "SourceHash", "BuildEpoch", "StrategyVersion", "BaseSchemaVersion", "EnrichmentSchemaVersion", "ResourceType");
            var guid = i.GetProperty("ResourceGuid").GetString()!;
            if (!seen.Add(guid)) throw J.Invalid();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT e.logical_path,e.source_hash,e.build_epoch,e.strategy_version,e.base_schema_version,e.enrichment_schema_version,e.resource_type,a.meta_sha256 FROM formal_base_expected e JOIN assets a ON e.resource_guid=a.guid WHERE e.resource_guid=$g";
            command.Parameters.AddWithValue("$g", guid); using var reader = command.ExecuteReader();
            if (!reader.Read()) throw J.Invalid();
            var fields = new[] { "LogicalPath", "SourceHash", "BuildEpoch", "StrategyVersion", "BaseSchemaVersion", "EnrichmentSchemaVersion", "ResourceType" };
            for (var index = 0; index < fields.Length; index++) if (reader.GetString(index) != i.GetProperty(fields[index]).GetString()) throw J.Invalid();
            if (reader.GetString(7) != source.GetProperty("meta_hash").GetString()) throw J.Invalid();
        }
    }

    private static void Exact(JsonElement value, params string[] keys)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in value.EnumerateObject()) if (!keys.Contains(property.Name) || !seen.Add(property.Name)) throw J.Invalid();
        if (seen.Count != keys.Length) throw J.Invalid();
    }

    internal FormalBaseObservationSnapshot CaptureSnapshot(CancellationToken token = default)
    {
        var requested = Stopwatch.GetTimestamp();
        var requestedUtc = DateTimeOffset.UtcNow;
        lock (sync)
        {
            var entered = Stopwatch.GetTimestamp();
            captureTiming = new(requested, entered, requestedUtc, previousCaptureStarted, previousCaptureCompleted,
                lastAdvance, observedProducer, heartbeat, lastProducerState);
            diagnosticProducerRead = false; diagnosticLockRequested = null; diagnosticLockAcquired = null; diagnosticHeartbeatChecked = null;
            try
            {
                var snapshot = CaptureSnapshotCore(token);
                if (snapshot.Reason == "observation_gap")
                {
                    // Retirement cannot turn a failed observation into success. If the
                    // same I/O fault prevents it, admission's original deadline and the
                    // first-gap diagnostic still make the Editor gate fail closed.
                    try { using (journal.Lock()) journal.RetireMutationAttempt(journal.ReadProducer(), "failed", "service_observation_gap"); }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { }
                }
                return snapshot;
            }
            finally
            {
                previousCaptureStarted = entered;
                previousCaptureCompleted = Stopwatch.GetTimestamp();
            }
        }
    }

    // Called only while sync is held, including every early return and diagnostic write.
    private FormalBaseObservationSnapshot CaptureSnapshotCore(CancellationToken token)
    {
            token.ThrowIfCancellationRequested();
            // A cold observer must not create generated state merely to test presence.
            if (observedProducer == null && !Directory.Exists(journal.Root)) return Empty("not_observed", "not_observed");
            var captureStage = "journal_lock";
            var capturePath = Path.Combine(journal.Root, "queue.lock");
            try
            {
                diagnosticLockRequested = Stopwatch.GetTimestamp();
                using var held = journal.Lock(); diagnosticLockAcquired = Stopwatch.GetTimestamp(); token.ThrowIfCancellationRequested();
                // The producer replaces this file under the same lock. Decide presence only
                // after acquiring it, so a transient replacement cannot latch a missing gap.
                if (!File.Exists(Path.Combine(journal.Root, "producer.json")))
                {
                    continuityLost = true;
                    RecordGap("producer_presence", "producer_file_missing", Path.Combine(journal.Root, "producer.json"), null, observedProducer);
                    return Empty("unavailable", "observation_gap");
                }
                captureStage = "producer_read"; capturePath = Path.Combine(journal.Root, "producer.json");
                var p = journal.ReadProducer(); diagnosticProducer = p; diagnosticProducerRead = true;
                // ValidateHead includes the head and the complete observation chain.
                captureStage = "journal_validation"; capturePath = journal.Root;
                var h = journal.ValidateHead(p, token.ThrowIfCancellationRequested);
                captureStage = "producer_validation"; capturePath = Path.Combine(journal.Root, "producer.json");
                var epoch = J.S(p, "producer_epoch"); var seq = J.N(p, "heartbeat_sequence"); var now = Stopwatch.GetTimestamp();
                diagnosticHeartbeatChecked = now;
                var hash = J.Hash(p); var high = J.N(h, "high_watermark"); var producerState = J.S(p, "state");
                var window = journal.ReadMutationWindow(p);
                var mutationPending = false; var mutationBridge = false;
                if (observedProducer != epoch) { admittedMutationWindow = null; admittedMutationAdmission = null; }
                if (!continuityLost && onlineEstablished && observedProducer == epoch &&
                    lastProducerState == "observing" && producerState == "observing" && MatchesProcess(p))
                {
                    if (window != null && J.S(window, "state") == "open" && J.IsMutationWindowTimely(window))
                    {
                        // Admission has to precede a stall. A late reader cannot discover a
                        // window after its ordinary five-second lease has already elapsed.
                        if (admittedMutationWindow == null && Stopwatch.GetElapsedTime(lastAdvance, now).TotalSeconds <= 5 &&
                            J.N(window, "opened_heartbeat_sequence") >= heartbeat &&
                            J.N(window, "opened_head_sequence") == largestHead && high == largestHead)
                        {
                            var admissionPath = journal.MutationAdmissionPath(p);
                            if (File.Exists(admissionPath))
                            {
                                var existing = journal.ReadMutationAdmission(p);
                                using var service = Process.GetCurrentProcess();
                                var serviceStart = new DateTimeOffset(service.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds();
                                if (J.S(existing, "state") != "admitted" ||
                                    J.S(existing, "arm_sha256") != J.MutationWindowArmDigest(window) ||
                                    J.N(existing, "service_process_id") != service.Id ||
                                    J.N(existing, "service_process_start_unix_ms") != serviceStart)
                                    throw J.Invalid();
                                admittedMutationAdmission = existing;
                            }
                            else
                            {
                                admittedMutationAdmission = journal.AdmitMutationWindow(p, window);
                            }
                            admittedMutationWindow = new Dictionary<string, object>(window, StringComparer.Ordinal);
                        }
                        mutationPending = SameMutationWindow(window) && high == J.N(window, "opened_head_sequence");
                    }
                    else if (window != null && J.S(window, "state") == "consumed" && SameMutationWindow(window) &&
                        seq > heartbeat && high == J.N(window, "observation_sequence") &&
                        UnityResDBMutationClock.IsRecent(J.N(window, "ended_monotonic"), UnityResDBMutationClock.Timestamp(), 5))
                    {
                        var observation = journal.Read(journal.ObservationPath(J.S(p, "queue_epoch"), high),
                            "resdb-formal-base-observation-v1", J.MaximumObservationBytes,
                            "sequence", "imported", "deleted", "moved");
                        J.SameProducer(p, observation);
                        mutationBridge = J.N(observation, "sequence") == high &&
                            UnityResDBJson.RequireStringArray(observation, "imported", "mutation observation")
                                .SequenceEqual(new[] { J.S(window, "logical_path") }) &&
                            UnityResDBJson.RequireStringArray(observation, "deleted", "mutation observation").Length == 0 &&
                            UnityResDBJson.RequireArray(observation["moved"], "mutation moves").Count == 0;
                    }
                }
                if (observedProducer != epoch)
                { observedProducer = epoch; heartbeat = seq; lastHeartbeatHash = hash; lastAdvance = now; largestHead = high; onlineEstablished = false; continuityLost = false; lastProducerState = producerState; }
                else
                {
                    if (seq < heartbeat || high < largestHead || seq == heartbeat && hash != lastHeartbeatHash) throw J.Invalid();
                    if (seq > heartbeat)
                    {
                        // A stalled producer cannot revalidate its old baseline simply by resuming a stale epoch.
                        if (lastProducerState != "starting" && Stopwatch.GetElapsedTime(lastAdvance, now).TotalSeconds > 5 &&
                            !mutationPending && !mutationBridge)
                        {
                            continuityLost = true;
                            RecordGap("heartbeat_interval", "heartbeat_interval_exceeded", Path.Combine(journal.Root, "producer.json"), null, epoch, seq,
                                "heartbeat_advance_expired");
                            return Empty("unavailable", "observation_gap");
                        }
                        onlineEstablished = true; heartbeat = seq; lastHeartbeatHash = hash; lastAdvance = now;
                        if (mutationBridge)
                        {
                            journal.FinishMutationAdmission(p, window, "consumed", "target_callback_committed");
                            admittedMutationWindow = null; admittedMutationAdmission = null;
                        }
                    }
                    largestHead = high;
                }
                if (continuityLost || J.S(p, "state") == "gap")
                {
                    continuityLost = true;
                    RecordGap("producer_state", J.S(p, "state") == "gap" ? "producer_state_gap" : "latched_continuity_gap",
                        Path.Combine(journal.Root, "producer.json"), null, epoch, seq);
                    return Empty("unavailable", "observation_gap");
                }
                if (producerState == "starting")
                {
                    if (lastProducerState != "starting") throw J.Invalid();
                    // No online lease or baseline exists during activation. Keep validating the
                    // queue and monotonic sequence, but do not expire a lease not yet established.
                    onlineEstablished = false; lastAdvance = now;
                    return Empty("unavailable", "producer_unavailable");
                }
                lastProducerState = producerState;
                if (window != null && J.S(window, "state") == "open")
                {
                    if (mutationPending)
                        return Empty("unavailable", "mutation_in_progress");
                    continuityLost = true;
                    RecordGap("mutation_window", "mutation_window_not_admitted_or_expired", journal.Root, null, epoch, seq);
                    return Empty("unavailable", "observation_gap");
                }
                if (window != null && (J.S(window, "state") == "failed" || J.S(window, "state") == "expired"))
                {
                    continuityLost = true;
                    RecordGap("mutation_window", "mutation_window_" + J.S(window, "state"), journal.Root, null, epoch, seq);
                    return Empty("unavailable", "observation_gap");
                }
                if (Stopwatch.GetElapsedTime(lastAdvance, now).TotalSeconds > 5)
                {
                    continuityLost = true;
                    RecordGap("heartbeat_interval", "heartbeat_interval_exceeded", Path.Combine(journal.Root, "producer.json"), null, epoch, seq,
                        "heartbeat_not_advanced_expired");
                    return Empty("unavailable", "observation_gap");
                }
                if (J.S(p, "state") != "observing" || !onlineEstablished || !MatchesProcess(p) ||
                    Stopwatch.GetElapsedTime(lastAdvance, now).TotalSeconds > 5) return Empty("unavailable", "producer_unavailable");
                var appliedPath = journal.EpochPath(J.S(p, "queue_epoch"), "applied.json");
                var baseKey = J.Hash(h);
                if (!File.Exists(appliedPath)) return new("unavailable", "baseline_required", J.S(p, "editor_session_id"),
                    epoch, J.S(p, "queue_epoch"), null, null, null, null, baseKey, true);
                captureStage = "applied_validation"; capturePath = appliedPath;
                var a = ReadApplied(appliedPath); J.SameProducer(p, a);
                captureStage = "application_binding_validation"; capturePath = journal.Root;
                var job = J.S(a, "job_id"); var prepared = ReadPrepared(job); var f = ReadFenceRecord(job);
                if (J.S(a, "prepared_sha256") != J.Hash(prepared) || J.S(prepared, "fence_sha256") != J.Hash(f) ||
                    J.Hash(ReadApplied(AppliedPath(job))) != J.Hash(a) || J.N(a, "high_watermark") > high) throw J.Invalid();
                ValidateFenceNow(f, token); var generation = J.S(a, "successor_generation");
                var activePath = Path.Combine(paths.PublicationRoot, "active-generation.json");
                captureStage = "publication_validation"; capturePath = paths.PublicationRoot;
                JsonElement active; string activeHash;
                try
                {
                    // Only the derived pointer's native read contention is transient.
                    // Producer/head/fence and the original heartbeat lease were fully
                    // validated above; no cached publication may supply fresh proof.
                    active = ReadPublication(activePath, token);
                    activeHash = Hash(journal.ReadBytes(activePath, check: token.ThrowIfCancellationRequested));
                }
                catch (IOException e) when (e.HResult is unchecked((int)0x80070020) or unchecked((int)0x80070021))
                {
                    token.ThrowIfCancellationRequested();
                    return Empty("unavailable", "applied_binding_invalid");
                }
                if (active.GetProperty("generation").GetString() != generation || activeHash != J.S(a, "active_sha256") ||
                    active.GetProperty("database_sha256").GetString() != J.S(a, "database_sha256") ||
                    Hash(journal.ReadBytes(Path.Combine(paths.PublicationRoot, "generations", generation, "generation.json"), check: token.ThrowIfCancellationRequested)) != J.S(a, "manifest_sha256"))
                    return Empty("unavailable", "applied_binding_invalid");
                var applied = J.N(a, "high_watermark"); var receipt = J.Hash(a);
                return new(applied == high ? "fresh" : "pending", applied == high ? "caught_up" : "changes_pending",
                    J.S(p, "editor_session_id"), epoch, J.S(p, "queue_epoch"), high, applied, generation,
                    receipt, Hash(System.Text.Encoding.UTF8.GetBytes(baseKey + receipt)), true);
            }
            catch (OperationCanceledException) { throw; }
            catch (IOException e) when (diagnosticLockAcquired == null && captureStage == "journal_lock" &&
                e.HResult is unchecked((int)0x80070020) or unchecked((int)0x80070021))
            {
                token.ThrowIfCancellationRequested();
                // Failure to inspect an exclusively held journal is not evidence that
                // the producer lost its chain. It supplies no online/fresh proof and
                // renews no lease. The existing admitted window keeps only its own
                // original deadline; a busy reader cannot discover or admit a new one.
                RecordLockContention(capturePath, e);
                if (!continuityLost && onlineEstablished && lastProducerState != "starting" &&
                    Stopwatch.GetElapsedTime(lastAdvance).TotalSeconds > 5 &&
                    (admittedMutationWindow == null || !J.IsMutationWindowTimely(admittedMutationWindow)))
                {
                    continuityLost = true;
                    RecordGap("journal_lock", "journal_lock_lease_expired", capturePath, e,
                        observedProducer, heartbeat < 0 ? null : heartbeat, "journal_lock_lease_expired");
                }
                return Empty("unavailable", continuityLost ? "observation_gap" : "producer_unavailable");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or InvalidOperationException or System.Text.Json.JsonException)
            {
                continuityLost = true;
                RecordGap(captureStage, "observation_exception", capturePath, e, observedProducer, heartbeat < 0 ? null : heartbeat);
                return Empty("unavailable", "observation_gap");
            }
    }

    private bool SameMutationWindow(IDictionary<string, object> window)
    {
        if (admittedMutationWindow == null) return false;
        // The terminal state is written only after the queue/head/producer commit.
        // Every arm field, including both clocks and process identity, stays fixed.
        foreach (var field in admittedMutationWindow.Keys.Except(new[] {
            "state", "reason", "observation_sequence", "consumed_utc", "ended_monotonic" }))
            if (!Equals(admittedMutationWindow[field], window[field])) return false;
        return true;
    }

    private void ValidateFenceNow(IDictionary<string, object> f, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested(); var p = journal.ReadProducer(); J.SameProducer(p, f); var h = journal.ValidateHead(p, token.ThrowIfCancellationRequested);
        if (J.S(p, "state") != "observing" || !MatchesProcess(p) || J.N(h, "high_watermark") < J.N(f, "high_watermark") ||
            J.N(h, "continuity_revision") != J.N(f, "continuity_revision")) throw J.Invalid();
        var chain = J.EmptyChain;
        for (long i = 1; i <= J.N(f, "high_watermark"); i++)
        { token.ThrowIfCancellationRequested(); chain = J.Chain(chain, journal.ReadBytes(journal.ObservationPath(J.S(f, "queue_epoch"), i), J.MaximumObservationBytes, token.ThrowIfCancellationRequested)); }
        if (chain != J.S(f, "chain_sha256")) throw J.Invalid();
    }

    private IDictionary<string, object> ReadFenceRecord(string job)
    {
        RequireJob(job); var value = journal.Read(FencePath(job), "resdb-formal-base-fence-v1", J.MaximumControlBytes,
            "job_id", "parent_generation", "high_watermark", "chain_sha256", "continuity_revision", "producer_sha256");
        if (J.S(value, "job_id") != job || J.N(value, "high_watermark") > J.MaximumSequence) throw J.Invalid();
        Parent(value); J.N(value, "continuity_revision"); J.Digest(J.S(value, "chain_sha256")); J.Digest(J.S(value, "producer_sha256"));
        return value;
    }
    private IDictionary<string, object> ReadPrepared(string job)
    {
        RequireJob(job); var value = journal.Read(PreparedPath(job), "resdb-formal-base-prepared-v1", J.MaximumControlBytes,
            "job_id", "fence_sha256", "build_epoch", "successor_generation", "manifest_sha256", "input_seal_sha256", "coverage_sha256", "logical_sha256", "database_sha256");
        if (J.S(value, "job_id") != job) throw J.Invalid();
        J.Uuid(J.S(value, "build_epoch")); J.Uuid(J.S(value, "successor_generation"));
        foreach (var field in new[] { "fence_sha256", "manifest_sha256", "input_seal_sha256", "coverage_sha256", "logical_sha256", "database_sha256" }) J.Digest(J.S(value, field));
        return value;
    }
    private IDictionary<string, object> ReadApplied(string path)
    {
        var value = journal.Read(path, "resdb-formal-base-applied-v1", J.MaximumControlBytes,
            "job_id", "prepared_sha256", "parent_generation", "successor_generation", "high_watermark", "chain_sha256", "active_sha256", "manifest_sha256", "database_sha256");
        RequireJob(J.S(value, "job_id")); Parent(value); J.Uuid(J.S(value, "successor_generation"));
        if (J.N(value, "high_watermark") > J.MaximumSequence) throw J.Invalid();
        foreach (var field in new[] { "prepared_sha256", "chain_sha256", "active_sha256", "manifest_sha256", "database_sha256" }) J.Digest(J.S(value, field));
        return value;
    }
    private static void Parent(IDictionary<string, object> value)
    { if (value["parent_generation"] != null) J.Uuid(J.S(value, "parent_generation")); }
    private IDictionary<string, object> Bound(string schema, IDictionary<string, object> p) => journal.Bound(schema, J.S(p, "queue_epoch"), J.S(p, "producer_epoch"), J.S(p, "editor_session_id"));
    private void SaveNewSame(string path, IDictionary<string, object> value)
    {
        if (File.Exists(path)) { if (!journal.ReadBytes(path).SequenceEqual(J.Bytes(value))) throw J.Invalid(); }
        else journal.Save(path, value, false);
    }
    private string FencePath(string job) { RequireJob(job); return Path.Combine(journal.Root, "jobs", job, "fence.json"); }
    private string PreparedPath(string job) { RequireJob(job); return Path.Combine(journal.Root, "jobs", job, "prepared.json"); }
    private string AppliedPath(string job) { RequireJob(job); return Path.Combine(journal.Root, "jobs", job, "applied.json"); }
    private static void RequireJob(string job)
    { if (string.IsNullOrEmpty(job) || job.Length > 100 || job.Any(c => !(char.IsAsciiLetterOrDigit(c) || c == '-'))) throw J.Invalid(); }
    private static FormalBaseObservationFence Fence(IDictionary<string, object> f) => new(J.S(f, "job_id"), f["parent_generation"] as string,
        J.S(f, "queue_epoch"), J.N(f, "high_watermark"), J.Hash(f));
    private static FormalBaseObservationSnapshot Empty(string state, string reason) => new(state, reason, null, null, null, null, null, null, null, state + ":" + reason, false);

    private void RecordLockContention(string path, IOException error)
    {
        // At most one Service-owned diagnostic per observed epoch, with the same
        // generated-root/epoch retention as first-gap diagnostics. It does not
        // create, overwrite or retire a gap record and has no authority over proof.
        var epoch = observedProducer ?? "unknown";
        if (contentionDiagnosticEpoch == epoch) return;
        contentionDiagnosticEpoch = epoch;
        var diagnosticPath = Path.Combine(paths.PocRoot, "formal-observation-lock-contention-" + epoch + ".json");
        try
        {
            paths.AssertOwned(diagnosticPath);
            if (File.Exists(diagnosticPath)) return;
            var json = JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object?> {
                ["schema"] = "resdb-formal-base-lock-contention-diagnostic-v1",
                ["recorded_utc"] = DateTimeOffset.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
                ["stage"] = "journal_lock", ["reason"] = "journal_lock_busy", ["path"] = path,
                ["exception_type"] = error.GetType().FullName, ["exception_hresult"] = error.HResult,
                ["exception_message"] = error.Message, ["producer_epoch"] = observedProducer,
                ["capture_context"] = CaptureDiagnosticContext(null),
            });
            var bytes = new byte[json.Length + 1]; json.CopyTo(bytes, 0); bytes[^1] = (byte)'\n';
            UnityResDBAtomicFile.WriteNew(paths.GeneratedRoot, diagnosticPath, bytes);
        }
        catch (Exception diagnosticError) when (diagnosticError is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            // Best-effort diagnostics cannot supply freshness or replace the result.
        }
    }

    private void RecordGap(string stage, string reason, string path, Exception? error, string? producerEpoch,
        long? heartbeatSequence = null, string? heartbeatBranch = null)
    {
        var epoch = diagnosticProducer?["producer_epoch"] as string ?? producerEpoch ?? observedProducer ?? "unknown";
        if (gapDiagnosticEpoch == epoch) return;
        gapDiagnosticEpoch = epoch;
        var diagnosticPath = Path.Combine(paths.PocRoot, "formal-observation-gap-" + epoch + ".json");
        try
        {
            paths.AssertOwned(diagnosticPath);
            var value = new Dictionary<string, object?>
            {
                ["schema"] = "resdb-formal-base-gap-diagnostic-v2",
                ["first_latch"] = true,
                ["recorded_utc"] = DateTimeOffset.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
                ["stage"] = stage,
                ["reason"] = reason,
                ["path"] = path,
                ["exception_type"] = error?.GetType().FullName,
                ["exception_hresult"] = error?.HResult,
                ["exception_message"] = error?.Message,
                ["producer_epoch"] = epoch == "unknown" ? null : epoch,
                ["queue_epoch"] = diagnosticProducer != null ? diagnosticProducer["queue_epoch"] : null,
                ["editor_session_id"] = diagnosticProducer != null ? diagnosticProducer["editor_session_id"] : null,
                ["heartbeat_sequence"] = diagnosticProducer != null ? diagnosticProducer["heartbeat_sequence"] : heartbeatSequence,
                ["capture_context"] = CaptureDiagnosticContext(heartbeatBranch),
            };
            if (File.Exists(diagnosticPath)) return;
            var json = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(value, new System.Text.Json.JsonSerializerOptions { WriteIndented = false });
            var bytes = new byte[json.Length + 1];
            json.CopyTo(bytes, 0); bytes[^1] = (byte)'\n';
            UnityResDBAtomicFile.WriteNew(paths.GeneratedRoot, diagnosticPath, bytes);
        }
        catch (Exception diagnosticError) when (diagnosticError is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            // Diagnostic persistence must never mask the original observation gap.
        }
    }

    private object? CaptureDiagnosticContext(string? heartbeatBranch)
    {
        var timing = captureTiming;
        if (timing == null) return null;
        var at = diagnosticHeartbeatChecked ?? Stopwatch.GetTimestamp();
        var current = diagnosticProducerRead ? diagnosticProducer : null;
        var sameEpoch = current != null && timing.PreviousEpoch == J.S(current, "producer_epoch");
        using var process = Process.GetCurrentProcess();
        static double? Milliseconds(long? from, long to) => from.HasValue ? Stopwatch.GetElapsedTime(from.Value, to).TotalMilliseconds : null;
        return new Dictionary<string, object?>
        {
            ["heartbeat_branch"] = heartbeatBranch,
            ["threshold_ms"] = 5000,
            ["service_process_id"] = process.Id,
            ["service_process_start_utc"] = process.StartTime.ToUniversalTime().ToString("O", System.Globalization.CultureInfo.InvariantCulture),
            ["capture_requested_utc"] = timing.RequestedUtc.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
            ["producer_read_in_capture"] = diagnosticProducerRead,
            ["previous_producer_epoch"] = timing.PreviousEpoch,
            ["previous_heartbeat_sequence"] = timing.PreviousSequence < 0 ? null : timing.PreviousSequence,
            ["previous_producer_state"] = timing.PreviousState,
            ["current_producer_state"] = current == null ? null : J.S(current, "state"),
            ["current_producer_updated_utc"] = current == null ? null : J.S(current, "updated_utc"),
            ["heartbeat_sequence_delta"] = sameEpoch ? J.N(current!, "heartbeat_sequence") - timing.PreviousSequence : null,
            ["since_previous_advance_ms"] = sameEpoch ? Milliseconds(timing.PreviousAdvance, at) : null,
            ["since_previous_capture_started_ms"] = Milliseconds(timing.PreviousStarted, at),
            ["since_previous_capture_completed_ms"] = Milliseconds(timing.PreviousCompleted, at),
            ["sync_wait_ms"] = Milliseconds(timing.Requested, timing.Entered),
            ["journal_lock_wait_ms"] = Milliseconds(diagnosticLockRequested, diagnosticLockAcquired ?? at),
            ["capture_to_check_ms"] = Milliseconds(timing.Requested, at),
            ["after_lock_to_check_ms"] = diagnosticLockAcquired.HasValue ? Milliseconds(diagnosticLockAcquired, at) : null,
        };
    }
    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    private JsonElement ReadPublication(string path, CancellationToken token = default)
    {
        using var doc = JsonDocument.Parse(journal.ReadBytes(path, check: token.ThrowIfCancellationRequested)); return doc.RootElement.Clone();
    }
    private string HashFile(string path, CancellationToken token)
    {
        paths.AssertOwned(path); token.ThrowIfCancellationRequested();
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        if (stream.Length > 64L * 1024 * 1024) throw J.Invalid();
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var buffer = new byte[65536]; long total = 0;
        while (true)
        {
            token.ThrowIfCancellationRequested(); var read = stream.Read(buffer, 0, buffer.Length); if (read == 0) break;
            if ((total += read) > 64L * 1024 * 1024) throw J.Invalid(); sha.AppendData(buffer, 0, read);
        }
        return Convert.ToHexStringLower(sha.GetHashAndReset());
    }
    private static bool MatchesProcess(IDictionary<string, object> p)
    {
        try { using var process = Process.GetProcessById(checked((int)J.N(p, "editor_process_id")));
            return !process.HasExited && new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds() == J.N(p, "editor_process_start_unix_ms"); }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception or OverflowException) { return false; }
    }
}
