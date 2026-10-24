namespace Rice.UnityResDB.ProjectService;

// Attempted worker work includes failures and completed-but-unaccepted entries;
// accepted counters alone describe ordered coordinator progress. No path/event log.
internal sealed record StartupPreparationConcurrency(int Width, long Started, long Finished,
    long Accepted, long Failed, long Unaccepted, int PeakOwned, int PeakRunning,
    long WorkerCumulativeTicks, long OrderedResultWaitTicks, long SchedulerLifetimeTicks)
{
    public string Semantics { get; init; } = "bounded_preparation_v1;worker_groups_and_detail_are_cumulative_attempted_work_not_wall;" +
        "accepted_effects_input_ordered;unaccepted_includes_failed_or_cancelled_or_uncommitted;" +
        "ordered_wait_is_nested_in_iterator_consumption;" +
        "scheduler_lifetime_includes_downstream_sorter_pauses;preparation_total_is_wall;" +
        "iterator_consumption_excludes_worker_overlap_with_sorter;no_wall_minus_worker_residual";
    internal bool Invalid() => Width is < 1 or > 2 || Started < 0 || Finished < 0 || Finished > Started ||
        Accepted < 0 || Accepted > Finished || Failed < 0 || Failed > Finished || Unaccepted < 0 ||
        Unaccepted != Started - Accepted || PeakOwned < 0 || PeakOwned > Width || PeakRunning < 0 ||
        PeakRunning > PeakOwned || WorkerCumulativeTicks < 0 || OrderedResultWaitTicks < 0 || SchedulerLifetimeTicks < 0;
}

internal sealed partial class StartupPrefixDiagnostics
{
    private StartupPreparationConcurrency? preparationConcurrency;
    private int preparationRunning;
    internal void BeginPreparationConcurrency(int width)
    { try { lock (sync) preparationConcurrency = new(width, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0); } catch { Interlocked.Increment(ref dropped); } }
    internal void PreparationOwned(int owned)
    { try { lock (sync) if (preparationConcurrency is { } v) preparationConcurrency = v with { PeakOwned = Math.Max(v.PeakOwned, owned) }; } catch { Interlocked.Increment(ref dropped); } }
    internal void PreparationWorkerStarted()
    { try { lock (sync) if (preparationConcurrency is { } v) { preparationRunning++; preparationConcurrency = v with {
        Started = v.Started + 1, Unaccepted = v.Unaccepted + 1, PeakRunning = Math.Max(v.PeakRunning, preparationRunning) }; } } catch { Interlocked.Increment(ref dropped); } }
    internal void PreparationWorkerFinished(long ticks, bool failed)
    { try { lock (sync) if (preparationConcurrency is { } v) { preparationRunning--; preparationConcurrency = v with {
        Finished = v.Finished + 1, Failed = v.Failed + (failed ? 1 : 0), WorkerCumulativeTicks = v.WorkerCumulativeTicks + ticks }; } } catch { Interlocked.Increment(ref dropped); } }
    internal void PreparationAccepted()
    { try { lock (sync) if (preparationConcurrency is { } v) preparationConcurrency = v with { Accepted = v.Accepted + 1, Unaccepted = v.Unaccepted - 1 }; } catch { Interlocked.Increment(ref dropped); } }
    internal void PreparationOrderedWait(long ticks)
    { try { lock (sync) if (preparationConcurrency is { } v) preparationConcurrency = v with { OrderedResultWaitTicks = v.OrderedResultWaitTicks + ticks }; } catch { Interlocked.Increment(ref dropped); } }
    internal void EndPreparationConcurrency(long ticks, int unaccepted)
    { try { lock (sync) if (preparationConcurrency is { } v) preparationConcurrency = v with { SchedulerLifetimeTicks = ticks, Unaccepted = unaccepted }; } catch { Interlocked.Increment(ref dropped); } }
}
