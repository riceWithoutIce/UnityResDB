using System.Diagnostics;

namespace Rice.UnityResDB.FactAggregator;

// Fixed production stage names only; no paths, row data or per-invocation events.
// Durations are inclusive and nested. Gaps include disposal and instrumentation.
internal sealed record InspectionStageCost(
    string Parent, string Stage, long Count, long CompletedCount, long FailedCount,
    long Microseconds);

internal sealed record InspectionCostSnapshot(IReadOnlyList<InspectionStageCost> Stages)
{
    public string Semantics { get; init; } =
        "inclusive_nested_wall_time;query_includes_execute_order_read_convert_append;" +
        "parent_gaps_include_dispose_and_instrumentation;not_isolated_sql_cpu_or_allocation";
}

internal sealed class InspectionCostDiagnostics
{
    private const int MaximumStages = 256;
    private readonly Dictionary<(string Parent, string Stage), InspectionStageCost> stages = new();

    public Scope Start(string parent, string stage) => new(this, parent, stage);

    public T Measure<T>(string parent, string stage, Func<T> action)
    {
        using var scope = Start(parent, stage);
        var value = action();
        scope.Complete();
        return value;
    }

    public void Measure(string parent, string stage, Action action)
    {
        using var scope = Start(parent, stage);
        action();
        scope.Complete();
    }

    public InspectionCostSnapshot Snapshot() => new(stages.Values
        .OrderBy(value => value.Parent, StringComparer.Ordinal)
        .ThenBy(value => value.Stage, StringComparer.Ordinal).ToArray());

    internal sealed class Scope : IDisposable
    {
        private readonly InspectionCostDiagnostics owner;
        private readonly string parent;
        private readonly string stage;
        private readonly long started = Stopwatch.GetTimestamp();
        private bool completed;
        private bool disposed;

        internal Scope(InspectionCostDiagnostics owner, string parent, string stage)
        { this.owner = owner; this.parent = parent; this.stage = stage; }

        public void Complete() => completed = true;

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            var key = (parent, stage);
            if (!owner.stages.TryGetValue(key, out var previous))
            {
                // Overflow must never change production success or failure semantics.
                if (owner.stages.Count >= MaximumStages) return;
                previous = new(parent, stage, 0, 0, 0, 0);
            }
            var micros = (long)((Stopwatch.GetTimestamp() - started) *
                1_000_000.0 / Stopwatch.Frequency);
            owner.stages[key] = previous with
            {
                Count = previous.Count + 1,
                CompletedCount = previous.CompletedCount + (completed ? 1 : 0),
                FailedCount = previous.FailedCount + (completed ? 0 : 1),
                Microseconds = previous.Microseconds + micros
            };
        }
    }
}
