using System.Diagnostics;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ManifestPreparationSpan(
    [property: JsonRequired] string Name,
    [property: JsonRequired] bool Entered,
    [property: JsonRequired] bool Completed,
    [property: JsonRequired] long Count,
    [property: JsonRequired] long StopwatchTicks,
    [property: JsonRequired] long Microseconds);

internal sealed record ManifestPreparationCost(
    [property: JsonRequired] string Schema,
    [property: JsonRequired] string TimingSemantics,
    [property: JsonRequired] string Measurement,
    [property: JsonRequired] IReadOnlyList<ManifestPreparationSpan> Spans)
{
    public const string ExpectedSchema = "resdb-manifest-preparation-cost-v1";
    public const string Semantics = "one_publish_invocation;total_nested_in_candidate_build;" +
        "collection_iterator_calls_nested_in_sort;sorting_persistence_excludes_collection_ticks;" +
        "readback_existing_open;total_equals_components_in_ticks;microseconds_truncate_independently";
    public static readonly string[] Names =
        { "preparation_total", "collection_classification_meta", "sorting_persistence", "readback_validation" };

    public void Validate(long frequency, bool enabled)
    {
        if (frequency <= 0 || Schema != ExpectedSchema || TimingSemantics != Semantics ||
            Measurement != (enabled ? "measured" : "unmeasured") || Spans.Count != 4 ||
            !Spans.Select(value => value.Name).SequenceEqual(Names, StringComparer.Ordinal) ||
            Spans.Any(value => value.Count < 0 || value.StopwatchTicks < 0 ||
                value.Microseconds != CandidatePhaseAttribution.ToMicroseconds(value.StopwatchTicks, frequency) ||
                value.Completed && !value.Entered ||
                !value.Entered && (value.Count != 0 || value.StopwatchTicks != 0) ||
                !enabled && (value.Entered || value.Completed || value.Count != 0 || value.StopwatchTicks != 0)) ||
            Spans.Where((_, index) => index != 1).Any(value => value.Count != (value.Entered ? 1 : 0)) ||
            (decimal)Spans[0].StopwatchTicks != Spans.Skip(1).Sum(value => (decimal)value.StopwatchTicks) ||
            Spans[0].Entered != Spans[2].Entered ||
            Spans[1].Entered && !Spans[0].Entered ||
            Spans[3].Entered != Spans[2].Completed ||
            Spans[0].Completed != Spans[3].Completed ||
            Spans[2].Completed && !Spans[1].Completed)
            throw new ProjectServiceContractException("manifest_preparation_cost_invalid",
                "Manifest preparation attribution violates its fixed invocation boundaries.");
    }
}

// One instance per candidate, fixed four spans. No source payload or event history.
internal sealed class ManifestPreparationMeasurement
{
    private readonly bool enabled;
    private readonly Func<long> clock;
    private readonly bool[] entered = new bool[4];
    private readonly bool[] completed = new bool[4];
    private readonly long[] counts = new long[4];
    private readonly long[] ticks = new long[4];
    private long started;
    private long readbackStarted;
    public ManifestPreparationMeasurement(bool enabled, Func<long>? clock = null)
    { this.enabled = enabled; this.clock = clock ?? Stopwatch.GetTimestamp; }

    public IDisposable Begin()
    {
        if (enabled)
        {
            started = clock();
            entered[0] = entered[2] = true;
            counts[0] = counts[2] = 1;
        }
        return new Completion(this);
    }

    public IEnumerable<ManifestRecord> Observe(IEnumerable<ManifestRecord> source) =>
        enabled ? Enumerate(source) : source;

    private IEnumerable<ManifestRecord> Enumerate(IEnumerable<ManifestRecord> source)
    {
        IEnumerator<ManifestRecord>? iterator = null;
        var exhausted = false;
        try
        {
            entered[1] = true;
            var before = clock();
            try { iterator = source.GetEnumerator(); }
            finally { ticks[1] += clock() - before; }
            while (true)
            {
                ManifestRecord record = null!;
                bool moved;
                before = clock();
                try
                {
                    moved = iterator.MoveNext();
                    if (moved) record = iterator.Current;
                }
                finally { ticks[1] += clock() - before; }
                if (!moved) { exhausted = true; break; }
                counts[1]++;
                yield return record;
            }
        }
        finally
        {
            var before = clock();
            try { iterator?.Dispose(); completed[1] = exhausted; }
            finally { ticks[1] += clock() - before; }
        }
    }

    public void BeginReadback()
    {
        if (!enabled) return;
        readbackStarted = clock();
        ticks[2] = readbackStarted - started - ticks[1];
        completed[2] = true;
        entered[3] = true;
        counts[3] = 1;
    }

    public void Complete()
    {
        if (!enabled) return;
        completed[0] = completed[3] = true;
    }

    private void Stop()
    {
        if (!enabled) return;
        var stopped = clock();
        ticks[0] = stopped - started;
        if (entered[3]) ticks[3] = stopped - readbackStarted;
        else ticks[2] = ticks[0] - ticks[1];
    }

    public ManifestPreparationCost Capture() => new(ManifestPreparationCost.ExpectedSchema,
        ManifestPreparationCost.Semantics, enabled ? "measured" : "unmeasured",
        ManifestPreparationCost.Names.Select((name, index) => new ManifestPreparationSpan(name,
            entered[index], completed[index], counts[index], ticks[index],
            CandidatePhaseAttribution.ToMicroseconds(ticks[index], Stopwatch.Frequency))).ToArray());

    private sealed class Completion(ManifestPreparationMeasurement owner) : IDisposable
    { public void Dispose() => owner.Stop(); }
}
