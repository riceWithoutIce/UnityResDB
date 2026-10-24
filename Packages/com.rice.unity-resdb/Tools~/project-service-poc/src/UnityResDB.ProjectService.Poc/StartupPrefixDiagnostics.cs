using System.Diagnostics;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.ProjectService;

internal sealed record StartupPrefixDiagnosticSpan(string Name, long Count,
    long ElapsedMicroseconds, long? CpuMicroseconds, long Bytes, long CompletedCount)
{
    public long StopwatchTicks { get; init; }
}
internal sealed record StartupPrefixCollectionCost(
    string Coverage, string Semantics, long? AuthoritativeCollectionTicks,
    long MeasuredGroupTicks, long? UnattributedResidualTicks,
    long EnteredEntries, long CompletedEntries, long Records, long ExcludedEntries,
    long IncompleteGroupScopes)
{
    internal const string TimingSemantics =
        "collection.cost.*_are_disjoint_synchronous_subgroups_of_authoritative_collection_iterator_calls;" +
        "collection.entry_is_inclusive_parent_not_additive;no_per_file_cpu;" +
        "residual_includes_iterator_callbacks_diagnostic_overhead_and_uncovered_cleanup_not_io;" +
        "completed_scope_means_boundary_returned_including_policy_exclusion_not_resource_success;" +
        "incomplete_scopes_include_unwind_until_disposal;missing_group_means_not_reached_or_dropped;" +
        "inventory_path_only_legacy_scan_uninstrumented;subgroups_do_not_prove_speedup";
    public static StartupPrefixCollectionCost Create(StartupPrefixDiagnosticsReceipt receipt)
    {
        var groups = receipt.Spans.Where(v => v.Name.StartsWith("collection.cost.", StringComparison.Ordinal)).ToArray();
        var total = receipt.ManifestPreparation?.Measurement == "measured"
            ? receipt.ManifestPreparation.Spans.Single(v => v.Name == "collection_classification_meta") : null;
        var measured = groups.Sum(v => v.StopwatchTicks);
        var entries = receipt.Spans.SingleOrDefault(v => v.Name == "collection.entry");
        long Count(string name) => receipt.Spans.SingleOrDefault(v => v.Name == name)?.Count ?? 0;
        var parallel = receipt.PreparationConcurrency != null;
        var residual = parallel || total == null ? (long?)null : total.StopwatchTicks - measured;
        var incomplete = groups.Sum(v => v.Count - v.CompletedCount);
        var exhausted = Count("collection.inventory_scan.exhausted") == 1;
        var coverage = Count("collection.inventory_scan.started") == 0 ? "inventory_path_not_observed" :
            receipt.DroppedObservations > 0 || residual < 0 ? "incomplete_or_inconsistent_observation" :
            exhausted && total is { Completed: true } && incomplete == 0
                ? "inventory_collection_exhausted_with_unattributed_residual" : "partial_inventory_collection";
        if (parallel) coverage = receipt.DroppedObservations > 0 ? "incomplete_or_inconsistent_observation" :
            exhausted && receipt.PreparationConcurrency!.Unaccepted == 0 && incomplete == 0
                ? "inventory_parallel_collection_exhausted" : "partial_parallel_inventory_collection";
        return new(coverage, parallel ? receipt.PreparationConcurrency!.Semantics : TimingSemantics, total?.StopwatchTicks, measured, residual,
            entries?.Count ?? 0, entries?.CompletedCount ?? 0, Count("collection.outcome.record"),
            Count("collection.outcome.excluded"), incomplete);
    }
}
internal sealed record StartupPrefixDiagnosticMilestone(string Name, long ElapsedMicroseconds,
    long? CpuMicroseconds, GlobalCapacityTelemetrySnapshot? Capacity,
    long? QueueWaitMicroseconds, long? QueueWaitCount);
internal sealed record StartupPrefixStatusWriteTiming(long SerializeTicks, long FlushTicks,
    long ReplaceTicks, long TotalTicks, bool Serialized, bool FlushEntered, bool Flushed,
    bool CommitEntered, bool Committed);

internal sealed record StartupPrefixDiagnosticsReceipt(
    string Schema, string JobId, string WorkerLaunchId, string HandoffSha256,
    string TerminalOutcome, string TerminalReason, long ClockFrequencyHz,
    long ProcessedRecords, long TotalRecords,
    IReadOnlyList<StartupPrefixDiagnosticSpan> Spans,
    IReadOnlyList<StartupPrefixDiagnosticMilestone> Milestones)
{
    public const string ExpectedSchema = "resdb-startup-prefix-diagnostics-v2";
    public const int MaximumBytes = 256 * 1024;
    public string MeasurementSemantics { get; init; } =
        "overlapping_inclusive_spans_not_additive;cpu_is_process_cumulative_delta_not_thread_cost;" +
        "null_cpu_unmeasured_or_unavailable;zero_count_bytes_only_has_no_timing;" +
        "completed_count_marks_success;missing_span_or_milestone_not_reached;terminal_may_be_partial;" +
        "queue_and_capacity_snapshots_are_existing_cumulative_counters";
    public string SourceBindingSemantics { get; init; } =
        "source_digest_is_process_supplied_requires_matching_build_manifest;binary_sha256_is_loaded_primary_assembly";
    public string SourceSnapshotSha256 { get; init; } = "unavailable";
    public string BinarySha256 { get; init; } = "unavailable";
    public string ResultSha256 { get; init; } = "unavailable";
    public string ConfigurationSha256 { get; init; } = "unavailable";
    public string ExecutionProfileIdentity { get; init; } = "unavailable";
    public string ScopeSha256 { get; init; } = "unavailable";
    public string BindingIdentity { get; init; } = "unavailable";
    public string? InventoryIdentity { get; init; }
    public string? ImportQueueFenceSha256 { get; init; }
    public ProductionExecutionProfileSnapshot? ExecutionProfile { get; init; }
    public WorkerMemoryBudget? MemoryBudget { get; init; }
    public ManifestPreparationCost? ManifestPreparation { get; init; }
    public StartupPrefixCollectionCost? CollectionCost { get; init; }
    public StartupPreparationDetail? CollectionDetail { get; init; }
    public StartupPreparationConcurrency? PreparationConcurrency { get; init; }
    public IReadOnlyList<StartupTraversalSample> TraversalSamples { get; init; } = Array.Empty<StartupTraversalSample>();
    public string TraversalSemantics { get; init; } = StartupTraversalSample.Semantics;
    public IReadOnlyList<StartupResourceSample> ResourceSamples { get; init; } = Array.Empty<StartupResourceSample>();
    public string ResourceSampleSemantics { get; init; } =
        "bounded_union_top12_provider_inclusive_elapsed_and_top12_source_bytes;ties_source_bytes_then_ordinal_logical_path;" +
        "completed_progress_committed_ordinary_yaml_only;failed_cancelled_inflight_uncommitted_resources_excluded;" +
        "source_path_is_manifest_bound;parser_counters_ordinary_yaml_only;class_ids_first8_distinct;" +
        "facts_include_yaml_and_meta_provider_emitted_not_database_edges;" +
        "core_excludes_nested_bridge_includes_read_decode_hash_validation_projection;" +
        "read_is_nested_stream_read_not_disk_io;identity_meta_includes_its_publications;parallel_times_not_wall_additive";
    public long DiagnosticUpdateTicks { get; init; }
    public bool TraversalTruncated { get; init; }
    public string ObservationCompleteness { get; init; } = "partial";
    public int DroppedObservations { get; init; }
    public int LogicalProcessorCount { get; init; }
    public string RuntimeVersion { get; init; } = Environment.Version.ToString();
    public string OperatingSystem { get; init; } = Environment.OSVersion.VersionString;
    public bool SnapshotInvalid() => Schema != ExpectedSchema ||
        string.IsNullOrWhiteSpace(JobId) || string.IsNullOrWhiteSpace(WorkerLaunchId) ||
        HandoffSha256.Length != 64 || string.IsNullOrWhiteSpace(TerminalOutcome) ||
        TerminalReason == null || TerminalOutcome != SourceEpochOutcome.Converged &&
            string.IsNullOrWhiteSpace(TerminalReason) || ClockFrequencyHz <= 0 ||
        ProcessedRecords < 0 || TotalRecords < ProcessedRecords ||
        Spans.Count > StartupPrefixDiagnostics.MaximumSpans ||
        Milestones.Count > StartupPrefixDiagnostics.MaximumMilestones ||
        DiagnosticUpdateTicks < 0 || CollectionDetail?.Invalid() == true || PreparationConcurrency?.Invalid() == true ||
        TraversalSamples.Count > StartupPrefixDiagnostics.MaximumTraversalSamples ||
        TraversalSamples.Any(v => v.Invalid()) ||
        ResourceSamples.Count > StartupPrefixDiagnostics.MaximumResourceSamples ||
        ResourceSamples.Any(v => v.Invalid()) ||
        ResourceSamples.Select(v => v.LogicalPath).Distinct(StringComparer.Ordinal).Count() != ResourceSamples.Count ||
        Spans.Any(v => v.Name.Length is 0 or > 96 || v.Count < 0 ||
            v.ElapsedMicroseconds < 0 || v.CpuMicroseconds < 0 || v.Bytes < 0 ||
            v.CompletedCount < 0 || v.CompletedCount > v.Count || v.StopwatchTicks < 0) ||
        Milestones.Any(v => v.Name.Length is 0 or > 96 || v.ElapsedMicroseconds < 0 ||
            v.CpuMicroseconds < 0);
}

// One process-local opt-in object. All APIs contain diagnostic failures, including
// disposal during cancellation/failure. No source bodies, per-resource CPU probes
// or additional durable writes before the final owned receipt.
internal sealed partial class StartupPrefixDiagnostics : IDisposable
{
    internal const int MaximumSpans = 128;
    internal const int MaximumMilestones = 16;
    private sealed class Aggregate
    {
        public long Count, ElapsedTicks, CpuTicks, Bytes, Completed;
        public bool CpuMeasured;
    }
    private readonly object sync = new();
    private readonly Dictionary<string, Aggregate> spans = new(StringComparer.Ordinal);
    private readonly Dictionary<string, StartupPrefixDiagnosticMilestone> milestones = new(StringComparer.Ordinal);
    private readonly string jobId, workerLaunchId, handoffSha256, outputPath;
    private readonly long started = Stopwatch.GetTimestamp();
    private readonly Process process = Process.GetCurrentProcess();
    private readonly long? startedCpu;
    private int dropped;
    private SourceEpochWorkerFastHandoff? binding;
    private string? inventoryIdentity;
    private readonly string sourceSha256;
    private readonly string binarySha256;

    private StartupPrefixDiagnostics(string jobId, string workerLaunchId, string handoffSha256, string outputPath)
    {
        this.jobId = jobId; this.workerLaunchId = workerLaunchId;
        this.handoffSha256 = handoffSha256; this.outputPath = outputPath;
        startedCpu = Cpu();
        var source = Environment.GetEnvironmentVariable("RESDB_STARTUP_PREFIX_SOURCE_SHA256") ??
            Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256");
        sourceSha256 = IsSha(source) ? source!.ToLowerInvariant() : "unavailable";
        binarySha256 = IndexWorkerProtocol.ComputeSha256(typeof(StartupPrefixDiagnostics).Assembly.Location);
    }
    private static bool IsSha(string? v) => v?.Length == 64 && v.All(Uri.IsHexDigit);
    public static StartupPrefixDiagnostics? TryCreate(string jobId, string workerLaunchId,
        string handoffSha256, string outputPath)
    {
        var enabled = Environment.GetEnvironmentVariable("RESDB_STARTUP_PREFIX_DIAGNOSTICS");
        if (enabled != "1" && !string.Equals(enabled, "true", StringComparison.OrdinalIgnoreCase)) return null;
        try { return new(jobId, workerLaunchId, handoffSha256, outputPath); }
        catch { return null; }
    }
    public void Bind(SourceEpochWorkerFastHandoff handoff) { lock (sync) binding = handoff; }
    public void BindInventory(string identity) { lock (sync) inventoryIdentity = identity; }
    private long? Cpu() { try { return process.TotalProcessorTime.Ticks; } catch { return null; } }
    public Scope? Measure(string name, bool cpu = true)
    {
        try {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            ObservationFaultForTest?.Invoke(name);
#endif
            return new(this, name, Stopwatch.GetTimestamp(), cpu ? Cpu() : null); }
        catch { Interlocked.Increment(ref dropped); return null; }
    }
#if RESDB_PROVIDER_VALIDATION_HARNESS
    internal static Action<string>? ObservationFaultForTest;
#endif
    public void AddSpan(string name, long elapsedTicks, long? cpuTicks = null, long bytes = 0,
        long count = 1, bool completed = true)
    {
        try
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            ObservationFaultForTest?.Invoke(name);
#endif
            lock (sync)
            {
                if (name.Length is 0 or > 96 || elapsedTicks < 0 || cpuTicks < 0 || bytes < 0 || count < 0)
                { dropped++; return; }
                if (!spans.TryGetValue(name, out var v))
                {
                    if (spans.Count == MaximumSpans) { dropped++; return; }
                    spans.Add(name, v = new());
                }
                v.Count = checked(v.Count + count); v.ElapsedTicks = checked(v.ElapsedTicks + elapsedTicks);
                if (cpuTicks.HasValue) { v.CpuMeasured = true; v.CpuTicks = checked(v.CpuTicks + cpuTicks.Value); }
                v.Bytes = checked(v.Bytes + bytes); if (completed) v.Completed = checked(v.Completed + count);
            }
        }
        catch { Interlocked.Increment(ref dropped); }
    }
    public void RecordMilestone(string name, GlobalCapacityTelemetrySnapshot? capacity = null,
        long? queueWaitMicroseconds = null, long? queueWaitCount = null)
    {
        try
        {
            lock (sync)
            {
                if (milestones.ContainsKey(name)) return;
                if (milestones.Count == MaximumMilestones || name.Length is 0 or > 96) { dropped++; return; }
                var cpu = Cpu();
                milestones.Add(name, new(name, Microseconds(Stopwatch.GetTimestamp() - started),
                    cpu.HasValue && startedCpu.HasValue ? Math.Max(0, (cpu.Value - startedCpu.Value) / 10) : null,
                    capacity, queueWaitMicroseconds, queueWaitCount));
            }
        }
        catch { Interlocked.Increment(ref dropped); }
    }
    public void RecordStatusLockWait(string kind, long ticks) => AddSpan("status.lock_wait." + kind, ticks);
    public void RecordStatusWrite(StartupPrefixStatusWriteTiming t)
    {
        AddSpan("status.write.total", t.TotalTicks, completed: t.Committed);
        AddSpan("status.write.serialize", t.SerializeTicks, completed: t.Serialized);
        if (t.FlushEntered) AddSpan("status.write.flush", t.FlushTicks, completed: t.Flushed);
        if (t.CommitEntered) AddSpan("status.write.replace_or_move", t.ReplaceTicks, completed: t.Committed);
    }
    internal StartupPrefixDiagnosticsReceipt Snapshot(string outcome, string reason, long processed, long total,
        string resultSha256 = "unavailable")
    {
        lock (sync)
            return new(StartupPrefixDiagnosticsReceipt.ExpectedSchema, jobId, workerLaunchId,
                handoffSha256, outcome, reason, Stopwatch.Frequency, processed, total,
                spans.OrderBy(v => v.Key, StringComparer.Ordinal).Select(v => new StartupPrefixDiagnosticSpan(v.Key,
                    v.Value.Count, Microseconds(v.Value.ElapsedTicks), v.Value.CpuMeasured ? v.Value.CpuTicks / 10 : null,
                    v.Value.Bytes, v.Value.Completed) { StopwatchTicks = v.Value.ElapsedTicks }).ToArray(), milestones.Values.ToArray())
            {
                PreparationConcurrency = preparationConcurrency,
                SourceSnapshotSha256 = sourceSha256, BinarySha256 = binarySha256, ResultSha256 = resultSha256,
                ConfigurationSha256 = binding?.ConfigurationSha256 ?? "unavailable",
                ExecutionProfileIdentity = binding?.ExecutionProfileIdentity ?? "unavailable",
                ScopeSha256 = binding?.ScopeSha256 ?? "unavailable", BindingIdentity = binding?.BindingIdentity ?? "unavailable",
                ImportQueueFenceSha256 = binding?.ImportQueueFenceSha256, InventoryIdentity = inventoryIdentity,
                ExecutionProfile = binding?.ExecutionProfile, MemoryBudget = binding?.MemoryBudget,
                CollectionDetail = preparationDetail with
                {
                    MetaAcquisitionUnassignedTicks = spans.TryGetValue("collection.cost.meta_acquisition", out var metaParent)
                        ? metaParent.ElapsedTicks - preparationDetail.LeaseOpenAndInitialIdentityTicks - preparationDetail.MetaFingerprintBeforeAfterTicks - preparationDetail.BoundedBufferReadTicks : null,
                    SourceRecordUnassignedClassifyRecordTicks = spans.TryGetValue("collection.cost.source_record", out var sourceParent)
                        ? sourceParent.ElapsedTicks - preparationDetail.SourceFingerprintTicks - preparationDetail.SourcePrefixOpenReadCloseTicks - preparationDetail.FinalMetaFingerprintTicks : null
                }, TraversalSamples = traversalSamples.ToArray(),
                ResourceSamples = slowResourceSamples.Concat(largeResourceSamples)
                    .GroupBy(v => v.LogicalPath, StringComparer.Ordinal)
                    .Select(v => v.First())
                    .OrderByDescending(v => v.ProviderExecutionMicroseconds)
                    .ThenByDescending(v => v.SourceBytes)
                    .ThenBy(v => v.LogicalPath, StringComparer.Ordinal)
                    .Take(StartupPrefixDiagnostics.MaximumResourceSamples)
                    .ToArray(),
                DiagnosticUpdateTicks = diagnosticUpdateTicks, TraversalTruncated = traversalTruncated,
                DroppedObservations = dropped, LogicalProcessorCount = Environment.ProcessorCount,
                ObservationCompleteness = dropped == 0 && sourceSha256 != "unavailable" && inventoryIdentity != null &&
                    resultSha256 != "unavailable" ? "bound_terminal_observation_not_full_rebuild_acceptance" : "partial"
            };
    }
    public bool TryWriteTerminal(ProjectServicePaths paths, FastFullRebuildWorkerResult result,
        IndexWorkerRuntimeMetricsSnapshot? metrics, GlobalCapacityTelemetrySnapshot? capacity)
    {
        try
        {
            RecordTraversalTerminal(result.ProcessedRecords, result.TotalRecords);
            RecordMilestone("terminal", capacity, metrics?.Aggregator.BackpressureWaitMicroseconds,
                metrics?.Aggregator.BackpressureWaitCount);
            var resultPath = new SourceEpochWorkerPaths(paths, jobId).ResultPath;
            var receipt = Snapshot(result.Outcome, result.Reason, result.ProcessedRecords, result.TotalRecords,
                IndexWorkerProtocol.ComputeSha256(resultPath)) with { ManifestPreparation = metrics?.ManifestPreparation };
            receipt = receipt with { CollectionCost = StartupPrefixCollectionCost.Create(receipt) };
            IndexWorkerProtocol.WriteStartupPrefixDiagnostics(paths, outputPath, receipt);
            return true;
        }
        catch { return false; }
    }
    private static long Microseconds(long ticks) => ticks <= 0 ? 0 : (long)(ticks * 1_000_000d / Stopwatch.Frequency);
    public void Dispose() { try { process.Dispose(); } catch { } }
    internal sealed class Scope : IDisposable
    {
        private readonly StartupPrefixDiagnostics owner;
        private readonly string name;
        private readonly long started;
        private readonly long? cpu;
        private int disposed;
        private bool complete;
        internal Scope(StartupPrefixDiagnostics owner, string name, long started, long? cpu)
        { this.owner = owner; this.name = name; this.started = started; this.cpu = cpu; }
        public void Complete() => complete = true;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0) return;
            try
            {
                var endCpu = cpu.HasValue ? owner.Cpu() : null;
                owner.AddSpan(name, Stopwatch.GetTimestamp() - started,
                    cpu.HasValue && endCpu.HasValue ? Math.Max(0, endCpu.Value - cpu.Value) : null, completed: complete);
            }
            catch { Interlocked.Increment(ref owner.dropped); }
        }
    }
}
