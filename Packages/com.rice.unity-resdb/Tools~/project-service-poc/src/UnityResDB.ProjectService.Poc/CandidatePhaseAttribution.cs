using System.Diagnostics;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.ProjectService;

internal sealed record CandidatePhaseCost(
    [property: JsonRequired] string Name,
    [property: JsonRequired] long Count,
    [property: JsonRequired] long StopwatchTicks,
    [property: JsonRequired] long Microseconds);

internal sealed record CandidatePhaseAttribution(
    [property: JsonRequired] string Schema,
    [property: JsonRequired] string TimingSemantics,
    [property: JsonRequired] string Measurement,
    [property: JsonRequired] IReadOnlyList<CandidatePhaseCost> Phases)
{
    public const string ExpectedSchema = "resdb-candidate-phase-attribution-v1";
    public const string Semantics =
        "provider_core_excludes_bridge_callbacks_includes_reader_and_diagnostics;" +
        "bridge_publication_includes_synchronous_wait;" +
        "identity_meta_finalization_includes_its_publications;" +
        "synchronous_wait_includes_resumption_not_queue_only;" +
        "parallel_attempt_totals_and_nested_operations_must_not_be_summed_as_wall_time";
    public static readonly string[] Names =
    {
        "ordinary_yaml_provider_core", "ordinary_yaml_bridge_publication",
        "ordinary_yaml_bridge_synchronous_wait", "ordinary_yaml_identity_meta_finalization"
    };

    public void Validate(long frequency, bool enabled)
    {
        if (Schema != ExpectedSchema || TimingSemantics != Semantics ||
            Measurement != (enabled ? "measured" : "unmeasured") ||
            Phases.Count != Names.Length || !Phases.Select(value => value.Name)
                .SequenceEqual(Names, StringComparer.Ordinal) ||
            Phases.Any(value => value.Count < 0 || value.StopwatchTicks < 0 ||
                value.Microseconds != ToMicroseconds(value.StopwatchTicks, frequency) ||
                !enabled && (value.Count != 0 || value.StopwatchTicks != 0)) ||
            Phases[2].StopwatchTicks > Phases[1].StopwatchTicks)
            throw new ProjectServiceContractException("candidate_phase_attribution_invalid",
                "Candidate phase attribution violates its fixed observational boundaries.");
    }

    internal static long ToMicroseconds(long ticks, long frequency) =>
        (long)((decimal)ticks * 1_000_000 / frequency);
}

// Fixed four counters, no per-resource payloads or retained event stream.
internal sealed class CandidatePhaseAttributionMetrics
{
    private readonly long[] counts = new long[4];
    private readonly long[] ticks = new long[4];
    public bool Enabled { get; }
    public CandidatePhaseAttributionMetrics(bool enabled) => Enabled = enabled;

    public void Record(int phase, long elapsedTicks, long count = 1)
    {
        if (!Enabled) return;
        Interlocked.Add(ref counts[phase], count);
        Interlocked.Add(ref ticks[phase], Math.Max(0, elapsedTicks));
    }

    public CandidatePhaseAttribution Capture() => new(
        CandidatePhaseAttribution.ExpectedSchema, CandidatePhaseAttribution.Semantics,
        Enabled ? "measured" : "unmeasured",
        CandidatePhaseAttribution.Names.Select((name, index) =>
        {
            var elapsed = Interlocked.Read(ref ticks[index]);
            return new CandidatePhaseCost(name, Interlocked.Read(ref counts[index]), elapsed,
                CandidatePhaseAttribution.ToMicroseconds(elapsed, Stopwatch.Frequency));
        }).ToArray());
}

// Per-attempt ticks are deducted before conversion, so concurrent parsers never
// subtract each other's bridge time and short callbacks do not accumulate rounding.
internal sealed class OrdinaryYamlPhaseMeasurement
{
    private readonly CandidatePhaseAttributionMetrics metrics;
    private readonly Func<long>? clockForValidation;
    private readonly StartupRouteWork? diagnosticWork;
    private long bridgeTicks;
    public OrdinaryYamlPhaseMeasurement(CandidatePhaseAttributionMetrics metrics,
        Func<long>? clockForValidation = null, StartupRouteWork? diagnosticWork = null)
    {
        this.metrics = metrics;
        this.clockForValidation = clockForValidation;
        this.diagnosticWork = diagnosticWork;
    }
    private long Timestamp() => clockForValidation?.Invoke() ?? Stopwatch.GetTimestamp();
    public Scope BeginProviderCore() => new(this, 0);
    public Scope BeginBridgePublication() => new(this, 1);
    public Scope BeginIdentityMetaFinalization() => new(this, 3);

    internal static long ProviderCoreTicks(long elapsed, long nestedBridge) =>
        Math.Max(0, elapsed - nestedBridge);

    public readonly struct Scope : IDisposable
    {
        private readonly OrdinaryYamlPhaseMeasurement owner;
        private readonly int phase;
        private readonly long started;
        private readonly long initialBridgeTicks;
        internal Scope(OrdinaryYamlPhaseMeasurement owner, int phase)
        {
            this.owner = owner;
            this.phase = phase;
            started = owner.metrics.Enabled || owner.diagnosticWork != null ? owner.Timestamp() : 0;
            initialBridgeTicks = owner.bridgeTicks;
        }
        public void Dispose()
        {
            if (!owner.metrics.Enabled && owner.diagnosticWork == null) return;
            var elapsed = Math.Max(0, owner.Timestamp() - started);
            if (phase == 1) owner.bridgeTicks += elapsed;
            var measured = phase == 0
                ? ProviderCoreTicks(elapsed, owner.bridgeTicks - initialBridgeTicks)
                : elapsed;
            owner.metrics.Record(phase, measured);
            if (owner.diagnosticWork is { } work)
            {
                if (phase == 0) work.ProviderCoreTicks += measured;
                if (phase == 1) work.BridgePublicationTicks += measured;
                if (phase == 3) work.IdentityMetaFinalizationTicks += measured;
            }
        }
    }
}
