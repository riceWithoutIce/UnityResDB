#if RESDB_PROVIDER_VALIDATION_HARNESS
using A = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal sealed record DirectCandidateSummaryEvidence(
    string ResultMode,
    bool DetailedInspectionAbsent,
    bool SummaryStagePresent,
    bool DetailedMaterializationAbsent,
    bool CanonicalHashExecuted,
    IReadOnlyList<string> CompletedStages)
{
    public static DirectCandidateSummaryEvidence From(A.AggregatorRuntimeMetrics metrics)
    {
        var validation = metrics.ValidationBreakdown;
        var stages = validation?.Detail?.Stages ?? Array.Empty<A.InspectionStageCost>();
        var completed = stages.Where(value => value.CompletedCount > 0)
            .Select(value => value.Parent + "." + value.Stage).OrderBy(value => value, StringComparer.Ordinal).ToArray();
        return new(
            validation?.ResultMode.ToString().ToLowerInvariant() ?? "missing",
            validation?.InspectMicroseconds == null,
            stages.Any(value => value.Parent == "validation.summary" && value.Stage == "total" && value.CompletedCount == 1),
            !stages.Any(value => value.Parent.StartsWith("validation.inspect", StringComparison.Ordinal) ||
                value.Stage.EndsWith("_materialization", StringComparison.Ordinal)),
            stages.Any(value => value.Parent == "validation.summary.logical_hash" &&
                value.Stage == "reference_evidence_query" && value.CompletedCount == 1),
            completed);
    }
}

internal static class DirectCandidateSummaryEvidenceObserver
{
    public static Action<IndexWorkerResult>? Capture { get; set; }
}
#endif
