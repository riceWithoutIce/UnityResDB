namespace Rice.UnityResDB.FactAggregator;

internal enum AggregatorResultMode { Detailed, Summary }

// Scalar/coverage values only. No detailed rows, database getter or deferred I/O.
internal sealed record CandidateSummary(
    string SchemaIdentity,
    int SchemaVersion,
    string CandidateStatus,
    string? BaselineLogicalContentSha256,
    long BaselineAssetCount,
    long RemovedBaselineAssetCount,
    long RetainedLastKnownGoodAssetCount,
    long RetainedLastKnownGoodEvidenceCount,
    long AssetCount,
    long TargetCatalogCount,
    long AttemptCount,
    long CompletedAttemptCount,
    long FailedAttemptCount,
    long CancelledAttemptCount,
    long ProvisionalFactCount,
    long EvidenceCount,
    long EdgeCount,
    string LogicalContentSha256,
    long DatabaseBytes,
    long WalBytes,
    long JournalBytes,
    IReadOnlyList<string> IntegrityResults)
{
    public string CoverageSchema { get; init; } = AggregatorDatabase.CoverageSchema;
    public int ConflictedMetaSkippedCount { get; init; }
    public IReadOnlyList<string> ConflictedMetaPaths { get; init; } = Array.Empty<string>();
    public bool ConflictedMetaPathsTruncated { get; init; }
    public int MetaProjectionOverflowSkippedCount { get; init; }
    public IReadOnlyList<string> MetaProjectionOverflowPaths { get; init; } = Array.Empty<string>();
    public bool MetaProjectionOverflowPathsTruncated { get; init; }

    public static CandidateSummary FromSnapshot(StagingDatabaseSnapshot value) => new(
        value.SchemaIdentity, value.SchemaVersion, value.CandidateStatus, value.BaselineLogicalContentSha256,
        value.BaselineAssetCount, value.RemovedBaselineAssetCount, value.RetainedLastKnownGoodAssetCount,
        value.RetainedLastKnownGoodEvidenceCount, value.AssetCount, value.TargetCatalogCount,
        value.AttemptCount, value.CompletedAttemptCount, value.FailedAttemptCount, value.CancelledAttemptCount,
        value.ProvisionalFactCount, value.EvidenceCount, value.EdgeCount, value.LogicalContentSha256,
        value.DatabaseBytes, value.WalBytes, value.JournalBytes,
        Array.AsReadOnly(value.IntegrityResults.ToArray()))
    {
        CoverageSchema = value.CoverageSchema,
        ConflictedMetaSkippedCount = value.ConflictedMetaSkippedCount,
        ConflictedMetaPaths = Array.AsReadOnly(value.ConflictedMetaPaths.ToArray()),
        ConflictedMetaPathsTruncated = value.ConflictedMetaPathsTruncated,
        MetaProjectionOverflowSkippedCount = value.MetaProjectionOverflowSkippedCount,
        MetaProjectionOverflowPaths = Array.AsReadOnly(value.MetaProjectionOverflowPaths.ToArray()),
        MetaProjectionOverflowPathsTruncated = value.MetaProjectionOverflowPathsTruncated
    };

    internal StagingDatabaseSnapshot WithDetail(IReadOnlyList<StoredAssetState> assets,
        IReadOnlyList<StoredFileAttempt> attempts, IReadOnlyList<StoredEvidence> evidence,
        IReadOnlyList<StoredEdge> edges) => new(
        SchemaIdentity, SchemaVersion, CandidateStatus, BaselineLogicalContentSha256,
        BaselineAssetCount, RemovedBaselineAssetCount, RetainedLastKnownGoodAssetCount,
        RetainedLastKnownGoodEvidenceCount, AssetCount, TargetCatalogCount,
        AttemptCount, CompletedAttemptCount, FailedAttemptCount, CancelledAttemptCount,
        ProvisionalFactCount, EvidenceCount, EdgeCount, LogicalContentSha256,
        DatabaseBytes, WalBytes, JournalBytes,
        assets, attempts, evidence, edges, IntegrityResults)
    {
        CoverageSchema = CoverageSchema,
        ConflictedMetaSkippedCount = ConflictedMetaSkippedCount,
        ConflictedMetaPaths = ConflictedMetaPaths,
        ConflictedMetaPathsTruncated = ConflictedMetaPathsTruncated,
        MetaProjectionOverflowSkippedCount = MetaProjectionOverflowSkippedCount,
        MetaProjectionOverflowPaths = MetaProjectionOverflowPaths,
        MetaProjectionOverflowPathsTruncated = MetaProjectionOverflowPathsTruncated
    };
}

internal sealed record CandidateInspection(CandidateSummary Summary,
    StagingDatabaseSnapshot? Detail, DegradationView? Degradation);

#if RESDB_PROVIDER_VALIDATION_HARNESS
internal static class CandidateSummaryHarnessObserver
{
    public static readonly AsyncLocal<Action<AggregatorResultMode, CandidateInspection,
        AggregatorValidationBreakdown>?> Completed = new();
}
#endif
