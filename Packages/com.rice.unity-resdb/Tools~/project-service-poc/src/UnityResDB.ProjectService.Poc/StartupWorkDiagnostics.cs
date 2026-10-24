using System.Diagnostics;

namespace Rice.UnityResDB.ProjectService;

// Fixed fields: nested detail ticks partition only their named parent; they are
// never collection.cost.* spans. Unassigned work is not filesystem/I/O evidence.
internal sealed record StartupPreparationDetail(
    long LeaseOpenAndInitialIdentityTicks = 0, long MetaFingerprintBeforeAfterTicks = 0,
    long BoundedBufferReadTicks = 0, long SourceFingerprintTicks = 0,
    long SourcePrefixOpenReadCloseTicks = 0, long FinalMetaFingerprintTicks = 0,
    long YamlPrefixEntries = 0, long NonPrefixEntries = 0, long FingerprintCalls = 0,
    long PrefixOpenCalls = 0, long PrefixReadCalls = 0, long PrefixBytes = 0,
    long AttributeSuccess = 0, long AttributeMissing = 0, long AttributeAccessSecurity = 0,
    long ReparseCompatibility = 0, long FileExistsCalls = 0, long DirectoryExistsCalls = 0,
    long CompatibilityTicks = 0)
{
    public long? MetaAcquisitionUnassignedTicks { get; init; }
    public long? SourceRecordUnassignedClassifyRecordTicks { get; init; }
    public string Semantics { get; init; } = "nested_nonadditive_detail_of_existing_collection_groups;" +
        "meta_acquisition_children_lease_fingerprint_buffer;source_record_children_source_fingerprint_prefix_final_meta;" +
        "parent_minus_children_is_unassigned_classify_record_callbacks_cleanup_and_diagnostic_cost_not_io;" +
        "ticks_include_unwind_partial_boundaries;calls_are_entered_operations_not_OS_syscalls";
    public bool Invalid() => MetaAcquisitionUnassignedTicks < 0 || SourceRecordUnassignedClassifyRecordTicks < 0 || new[] { LeaseOpenAndInitialIdentityTicks, MetaFingerprintBeforeAfterTicks,
        BoundedBufferReadTicks, SourceFingerprintTicks, SourcePrefixOpenReadCloseTicks, FinalMetaFingerprintTicks,
        YamlPrefixEntries, NonPrefixEntries, FingerprintCalls, PrefixOpenCalls, PrefixReadCalls, PrefixBytes,
        AttributeSuccess, AttributeMissing, AttributeAccessSecurity, ReparseCompatibility, FileExistsCalls,
        DirectoryExistsCalls, CompatibilityTicks }.Any(v => v < 0);
}
internal sealed record StartupTraversalRoute(string Owner, long Completed, long SourceBytes,
    long MetaBytes, long ProviderAttempts, long ProviderExecutionMicroseconds,
    long SourceReadBytes, long Facts, long InclusiveTicks, bool FactsPartial)
{
    public long ParserEventCount { get; init; }
    public long ScalarCount { get; init; }
    public long ProjectedEventCount { get; init; }
    public long SuppressedEventCount { get; init; }
    public long ReferenceCandidateFieldCount { get; init; }
}

internal sealed record StartupResourceSample(
    string LogicalPath,
    string Owner,
    long SourceBytes,
    long MetaBytes,
    long ProviderAttempts,
    long ProviderExecutionMicroseconds,
    long SourceReadBytes,
    long Facts,
    long InclusiveMicroseconds,
    long ParserEventCount,
    long ScalarCount,
    long ProjectedEventCount,
    long SuppressedEventCount,
    long ReferenceCandidateFieldCount,
    bool FactsPartial)
{
    public string Extension { get; init; } = "";
    public string ResourceClass { get; init; } = "";
    public long DocumentCount { get; init; }
    public IReadOnlyList<long> ClassIds { get; init; } = Array.Empty<long>();
    public bool ClassIdsTruncated { get; init; }
    public long SourceReadMicroseconds { get; init; }
    public long ProviderCoreMicroseconds { get; init; }
    public long BridgePublicationMicroseconds { get; init; }
    public long IdentityMetaFinalizationMicroseconds { get; init; }
    internal bool Invalid() => string.IsNullOrWhiteSpace(LogicalPath) ||
        Owner != IndexWorkerProductionRouteOwners.OrdinaryYaml || SourceBytes < 0 || MetaBytes < 0 ||
        ProviderAttempts < 0 || ProviderExecutionMicroseconds < 0 ||
        SourceReadBytes < 0 || Facts < 0 || InclusiveMicroseconds < 0 ||
        ParserEventCount < 0 || ScalarCount < 0 || ProjectedEventCount < 0 ||
        SuppressedEventCount < 0 || ReferenceCandidateFieldCount < 0 ||
        DocumentCount < 0 || ClassIds.Count > 8 || ClassIds.Distinct().Count() != ClassIds.Count ||
        SourceReadMicroseconds < 0 || ProviderCoreMicroseconds < 0 ||
        BridgePublicationMicroseconds < 0 || IdentityMetaFinalizationMicroseconds < 0;
}
internal sealed record StartupTraversalSample(long Processed, long Total, long ElapsedMicroseconds,
    long? ProcessCpuMicroseconds, string Lifecycle, long Inflight, long Uncommitted,
    bool DroppedOrTruncated, IReadOnlyList<StartupTraversalRoute> Routes)
{
    internal const string Semantics = "atomic_progress_commit_of_completed_route_bundles_only;" +
        "inflight_and_finished_uncommitted_work_excluded;facts_are_provider_emitted_not_deduplicated_database_edges;" +
        "facts_partial_marks_v4_or_allowed_scene_timeout_omissions;provider_and_route_cumulative_work_overlap_in_parallel_not_wall_additive;" +
        "cpu_is_process_cumulative_since_diagnostic_start_not_route_cpu;fixed_capacity_30second_completion_sampling_plus_terminal;" +
        "diagnostic_update_ticks_exclude_clock_reads_and_route_local_counter_cost_nonzero_overhead_warning";
    public bool Invalid() => Processed < 0 || Total < Processed || ElapsedMicroseconds < 0 ||
        ProcessCpuMicroseconds < 0 || Inflight < 0 || Uncommitted < 0 ||
        Lifecycle is not ("complete" or "partial" or "inflight") || Routes.Count > 4 ||
        Routes.Select(v => v.Owner).Distinct(StringComparer.Ordinal).Count() != Routes.Count ||
        Routes.Any(v => !StartupPrefixDiagnostics.RouteOwners.Contains(v.Owner) || v.Completed < 0 ||
            v.SourceBytes < 0 || v.MetaBytes < 0 || v.ProviderAttempts < 0 ||
            v.ProviderExecutionMicroseconds < 0 || v.SourceReadBytes < 0 || v.Facts < 0 || v.InclusiveTicks < 0 ||
            v.ParserEventCount < 0 || v.ScalarCount < 0 || v.ProjectedEventCount < 0 ||
            v.SuppressedEventCount < 0 || v.ReferenceCandidateFieldCount < 0) ||
        Routes.Sum(v => v.Completed) > Processed;
}
internal sealed class StartupRouteWork
{
    internal long Attempts, ExecutionMicroseconds, ReadBytes, Facts;
    internal long ParserEventCount, ScalarCount, ProjectedEventCount,
        SuppressedEventCount, ReferenceCandidateFieldCount;
    internal long Started, ElapsedTicks = -1, SourceBytes, MetaBytes;
    internal long SourceReadMicroseconds, ProviderCoreTicks, BridgePublicationTicks, IdentityMetaFinalizationTicks;
    internal long DocumentCount;
    internal IReadOnlyList<long> ClassIds = Array.Empty<long>();
    internal bool ClassIdsTruncated;
    internal string ResourceClass = "";
    internal bool FactsPartial;
    internal string Owner = "";
    internal string LogicalPath = "";
}
internal sealed partial class StartupPrefixDiagnostics
{
    internal const int MaximumTraversalSamples = 64;
    internal const int MaximumResourceSamples = 24;
    private const int MaximumSlowResourceSamples = 12;
    private const int MaximumLargeResourceSamples = 12;
    internal static readonly string[] RouteOwners = { IndexWorkerProductionRouteOwners.IdentityOnly,
        IndexWorkerProductionRouteOwners.OrdinaryYaml, IndexWorkerProductionRouteOwners.LargeYamlV4,
        IndexWorkerProductionRouteOwners.DeferredLargeYaml };
    private StartupPreparationDetail preparationDetail = new();
    private readonly List<StartupTraversalSample> traversalSamples = new();
    private readonly List<StartupResourceSample> slowResourceSamples = new();
    private readonly List<StartupResourceSample> largeResourceSamples = new();
    private readonly Dictionary<string, StartupTraversalRoute> traversalRoutes = new(StringComparer.Ordinal);
    private long diagnosticUpdateTicks, nextTraversalSample, traversalProcessed, traversalTotal, activeRoutes, pendingRoutes;
    private bool traversalTruncated;
    internal void AddPreparation(StartupPreparationDetail delta)
    {
        var clock = Stopwatch.GetTimestamp();
        try
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            ObservationFaultForTest?.Invoke("collection.detail");
#endif
            lock (sync)
            {
                if (delta.Invalid()) { dropped++; return; }
                var a = preparationDetail; var b = delta;
                checked { preparationDetail = new(a.LeaseOpenAndInitialIdentityTicks+b.LeaseOpenAndInitialIdentityTicks,
                    a.MetaFingerprintBeforeAfterTicks+b.MetaFingerprintBeforeAfterTicks, a.BoundedBufferReadTicks+b.BoundedBufferReadTicks,
                    a.SourceFingerprintTicks+b.SourceFingerprintTicks, a.SourcePrefixOpenReadCloseTicks+b.SourcePrefixOpenReadCloseTicks,
                    a.FinalMetaFingerprintTicks+b.FinalMetaFingerprintTicks, a.YamlPrefixEntries+b.YamlPrefixEntries,
                    a.NonPrefixEntries+b.NonPrefixEntries, a.FingerprintCalls+b.FingerprintCalls,
                    a.PrefixOpenCalls+b.PrefixOpenCalls, a.PrefixReadCalls+b.PrefixReadCalls, a.PrefixBytes+b.PrefixBytes,
                    a.AttributeSuccess+b.AttributeSuccess, a.AttributeMissing+b.AttributeMissing,
                    a.AttributeAccessSecurity+b.AttributeAccessSecurity, a.ReparseCompatibility+b.ReparseCompatibility,
                    a.FileExistsCalls+b.FileExistsCalls, a.DirectoryExistsCalls+b.DirectoryExistsCalls,
                    a.CompatibilityTicks+b.CompatibilityTicks); }
            }
        }
        catch { Interlocked.Increment(ref dropped); }
        finally { Interlocked.Add(ref diagnosticUpdateTicks, Stopwatch.GetTimestamp()-clock); }
    }
    internal StartupRouteWork? BeginTraversalRoute(ManifestRecord record, string owner)
    {
        try { lock (sync) { activeRoutes++; return new() { Owner=owner,
            SourceBytes=record.SourceFingerprint?.Length ?? 0, MetaBytes=record.MetaFingerprint?.Length ?? 0,
            Started=Stopwatch.GetTimestamp(), LogicalPath=record.LogicalPath, ResourceClass=record.ResourceClass,
            FactsPartial=owner == IndexWorkerProductionRouteOwners.LargeYamlV4 }; } }
        catch { Interlocked.Increment(ref dropped); return null; }
    }
    internal void FinishTraversalRoute(StartupRouteWork? work, bool completed)
    {
        if (work == null) return;
        try { lock (sync) { activeRoutes--; if (completed) { pendingRoutes++;
            if (work.ElapsedTicks < 0)
                work.ElapsedTicks = Stopwatch.GetTimestamp() - work.Started;
            } } }
        catch { Interlocked.Increment(ref dropped); }
    }

    private void AddResourceSampleNoLock(StartupRouteWork work)
    {
        if (work.Owner != IndexWorkerProductionRouteOwners.OrdinaryYaml) return;
        if (work.LogicalPath.Length == 0) { dropped++; return; }
        var sample = new StartupResourceSample(
            work.LogicalPath, work.Owner, work.SourceBytes, work.MetaBytes,
            work.Attempts, work.ExecutionMicroseconds, work.ReadBytes, work.Facts,
            Microseconds(work.ElapsedTicks), work.ParserEventCount, work.ScalarCount,
            work.ProjectedEventCount, work.SuppressedEventCount,
            work.ReferenceCandidateFieldCount, work.FactsPartial)
        {
            Extension = Path.GetExtension(work.LogicalPath), ResourceClass = work.ResourceClass,
            DocumentCount = work.DocumentCount, ClassIds = work.ClassIds.ToArray(),
            ClassIdsTruncated = work.ClassIdsTruncated, SourceReadMicroseconds = work.SourceReadMicroseconds,
            ProviderCoreMicroseconds = Microseconds(work.ProviderCoreTicks),
            BridgePublicationMicroseconds = Microseconds(work.BridgePublicationTicks),
            IdentityMetaFinalizationMicroseconds = Microseconds(work.IdentityMetaFinalizationTicks)
        };
        if (sample.Invalid()) { dropped++; return; }
        InsertTopNoLock(slowResourceSamples, sample, MaximumSlowResourceSamples, false);
        InsertTopNoLock(largeResourceSamples, sample, MaximumLargeResourceSamples, true);
    }

    private static void InsertTopNoLock(
        List<StartupResourceSample> samples,
        StartupResourceSample sample,
        int capacity,
        bool byBytes)
    {
        samples.Add(sample);
        samples.Sort((left, right) =>
        {
            var primary = byBytes
                ? right.SourceBytes.CompareTo(left.SourceBytes)
                : right.ProviderExecutionMicroseconds.CompareTo(left.ProviderExecutionMicroseconds);
            if (primary != 0) return primary;
            var secondary = byBytes
                ? right.ProviderExecutionMicroseconds.CompareTo(left.ProviderExecutionMicroseconds)
                : right.SourceBytes.CompareTo(left.SourceBytes);
            return secondary != 0 ? secondary :
                StringComparer.Ordinal.Compare(left.LogicalPath, right.LogicalPath);
        });
        if (samples.Count > capacity) samples.RemoveAt(samples.Count - 1);
    }
    internal void CommitTraversalProgress(long processed, long total, StartupRouteWork? work)
    {
        var clock = Stopwatch.GetTimestamp();
        try
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            ObservationFaultForTest?.Invoke("traversal.commit");
#endif
            lock (sync)
            {
                if (processed != traversalProcessed + 1 || total < processed || work != null &&
                    (!RouteOwners.Contains(work.Owner) || work.Attempts < 0 || work.ElapsedTicks < 0 || work.ExecutionMicroseconds < 0 ||
                    work.ReadBytes < 0 || work.Facts < 0 || pendingRoutes <= 0)) { dropped++; return; }
                if (work != null)
                {
                    var a = traversalRoutes.GetValueOrDefault(work.Owner) ?? new(work.Owner,0,0,0,0,0,0,0,0,false);
                    checked { traversalRoutes[work.Owner] = new(work.Owner,a.Completed+1,a.SourceBytes+work.SourceBytes,
                        a.MetaBytes+work.MetaBytes,a.ProviderAttempts+work.Attempts,a.ProviderExecutionMicroseconds+work.ExecutionMicroseconds,
                        a.SourceReadBytes+work.ReadBytes,a.Facts+work.Facts,
                        a.InclusiveTicks+work.ElapsedTicks,a.FactsPartial||work.FactsPartial)
                    {
                        ParserEventCount = a.ParserEventCount + work.ParserEventCount,
                        ScalarCount = a.ScalarCount + work.ScalarCount,
                        ProjectedEventCount = a.ProjectedEventCount + work.ProjectedEventCount,
                        SuppressedEventCount = a.SuppressedEventCount + work.SuppressedEventCount,
                        ReferenceCandidateFieldCount = a.ReferenceCandidateFieldCount + work.ReferenceCandidateFieldCount
                    }; }
                    pendingRoutes--;
                    AddResourceSampleNoLock(work);
                }
                traversalProcessed=processed; traversalTotal=total;
                if (clock >= nextTraversalSample)
                { CaptureTraversalNoLock(false); nextTraversalSample=clock+30*Stopwatch.Frequency; }
            }
        }
        catch { Interlocked.Increment(ref dropped); }
        finally { Interlocked.Add(ref diagnosticUpdateTicks, Stopwatch.GetTimestamp()-clock); }
    }
    private void CaptureTraversalNoLock(bool terminal)
    {
        if (traversalSamples.Count >= MaximumTraversalSamples - (terminal ? 0 : 1))
        { traversalTruncated=true; return; }
        var cpu=Cpu();
        traversalSamples.Add(new(traversalProcessed,traversalTotal,Microseconds(Stopwatch.GetTimestamp()-started),
            cpu.HasValue && startedCpu.HasValue ? Math.Max(0,(cpu.Value-startedCpu.Value)/10) : null,
            activeRoutes>0 ? "inflight" : terminal && traversalProcessed==traversalTotal && pendingRoutes==0 && dropped==0 ? "complete" : "partial",
            activeRoutes,pendingRoutes,dropped>0||traversalTruncated,traversalRoutes.Values.OrderBy(v=>v.Owner,StringComparer.Ordinal).ToArray()));
    }
#if RESDB_PROVIDER_VALIDATION_HARNESS
    internal void SampleTraversalForTest() { lock (sync) CaptureTraversalNoLock(false); }
#endif
    private void RecordTraversalTerminal(long processed, long total)
    {
        try { lock(sync) { if (processed != traversalProcessed) dropped++; traversalTotal=total; CaptureTraversalNoLock(true); } }
        catch { Interlocked.Increment(ref dropped); }
    }
}

