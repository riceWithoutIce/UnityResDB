using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.UnityYamlProvider;

internal static class DocumentRangeV4IntegrityReductionCodes
{
    public const string ReadyForCalibration =
        "ready_for_document_range_v4_generated_calibration_and_fault_injection";
    public const string Rejected = "document_range_v4_integrity_reduction_rejected";
    public const string ChangedDuringRead = "changed_during_read";
    public const string IncompleteIntegrityRead = "incomplete_integrity_read";
    public const string LockedLengthMismatch = "locked_length_mismatch";
    public const string InvalidUtf8 = "invalid_utf8";
    public const string InvalidUtf8Bom = "invalid_utf8_bom";
    public const string EmptySource = "empty_source";
    public const string UnityDirectiveEnvelopeRequired =
        "unity_directive_envelope_required";
    public const string InvalidUnityDirectiveEnvelope =
        "invalid_unity_directive_envelope";
    public const string UnityDocumentRequired = "unity_document_required";
    public const string InvalidUnityDocumentHeader =
        "invalid_unity_document_header";
    public const string UnityHeaderLimit = "unity_header_limit";
    public const string CoordinateBaseMissing = "coordinate_base_missing";
    public const string LockedSourceDigestMismatch = "locked_source_digest_mismatch";
}

internal sealed record DocumentRangeV4IntegrityReductionHooks(
    Action<int, CancellationToken>? BeforeWorkerParse = null,
    Action<int>? AfterWorkerParse = null,
    Action<CancellationToken>? BeforeIntegrityScan = null,
    Action? OnIntegrityEof = null,
    Action? OnIntegrityTerminated = null,
    Action? BeforeIdentityRevalidation = null,
    Action? BeforeGeneratedCommit = null);

internal sealed record DocumentRangeV4IntegrityReductionRequest(
    DocumentRangeV4Plan Plan,
    DocumentRangeV4ActiveProfile ActiveProfile,
    string SourcePath,
    string MetaPath,
    FileSignature LockedSourceIdentity,
    FileSignature LockedMetaIdentity,
    string OutputProjectRoot,
    string SessionId,
    string LogicalPath,
    string SourceGuid,
    DocumentRangeV4IntegrityReductionHooks? Hooks = null,
    IDocumentRangeV4CapacityResourceProbe? ResourceProbe = null,
    DocumentRangeV4CapacityFaultInjection? CapacityFault = null,
    IReadOnlyList<DocumentRangeV4CapacityFaultInjection>? CapacityFaults = null,
    string? ExpectedSourceSha256 = null);

internal sealed record DocumentRangeV4CoordinateBase(
    int RangeIndex,
    long StartByteOffset,
    int GlobalDocumentOrdinal,
    long GlobalPhysicalLine);

internal sealed record DocumentRangeV4IndependentIntegrityResult(
    long SourceLength,
    string Sha256,
    int BomBytes,
    int DocumentCount,
    long PhysicalLineCount,
    long BytesRead,
    IReadOnlyList<DocumentRangeV4CoordinateBase> CoordinateBases,
    IReadOnlyList<long> RangePhysicalLineCounts);

internal sealed record DocumentRangeV4DigestSpillResult(
    string? Path,
    int ItemCount,
    long LogicalWriteBytes,
    string CanonicalDigest);

internal sealed record DocumentRangeV4WorkerLocalResult(
    string PlanIdentity,
    string ConfigurationHash,
    int WorkerIndex,
    DocumentRangeV4PlannedRange Range,
    long ParserBytesRead,
    int LocalDocumentCount,
    long LocalPhysicalLineCount,
    int FactCount,
    int DiagnosticCount,
    int FactBatchCount,
    long SerializedFactBatchBytes,
    string LocalFactBatchDigest,
    string LocalFactDigest,
    string LocalDiagnosticDigest,
    DocumentRangeV4DigestSpillResult FactSpill,
    DocumentRangeV4DigestSpillResult DiagnosticSpill,
    IReadOnlyList<NormalizedReferenceFact> Facts,
    IReadOnlyList<ReferenceDiagnostic> Diagnostics,
    IReadOnlyList<byte[]> FactBatches,
    long StartedSequence,
    long CompletedSequence,
    int ManagedThreadId);

internal sealed record DocumentRangeV4IntegrityReceipt(
    bool Completed,
    string DigestAlgorithm,
    string DigestRole,
    string? Sha256,
    int BomBytes,
    int DocumentCount,
    long PhysicalLineCount,
    long LogicalBytesRead,
    int CoordinateBaseCount,
    long StartedSequence,
    long EofSequence,
    int ManagedThreadId,
    bool WorkerComposableDigestUsed,
    string? WorkerComposableDigest);

internal sealed record DocumentRangeV4IntegrityReductionRangeReceipt(
    int RangeIndex,
    long StartByteOffset,
    long EndByteOffsetExclusive,
    long ParserBytesRead,
    int LocalDocumentCount,
    long LocalPhysicalLineCount,
    int GlobalDocumentOrdinal,
    long GlobalPhysicalLine,
    int FactCount,
    int DiagnosticCount,
    int FactBatchCount,
    long SerializedFactBatchBytes,
    string LocalFactBatchDigest,
    string LocalFactDigest,
    string LocalDiagnosticDigest,
    long SpillWriteLogicalBytes,
    long SpillReplayLogicalBytes,
    long StartedSequence,
    long CompletedSequence,
    int ManagedThreadId);

internal sealed record DocumentRangeV4ReadAccountingReceipt(
    long PlanningProbeLogicalBytes,
    long ParserRangeLogicalBytes,
    long IntegrityLogicalBytes,
    long IdentityRevalidationLogicalBytes,
    int IdentityMetadataOperationCount,
    long SpillAttemptedReservationBytes,
    long SpillReservedBytes,
    long SpillWriteLogicalBytes,
    long SpillReplayLogicalBytes,
    long TotalLogicalSourceReadBytes,
    long TotalLogicalBytes,
    double LogicalSourceReadAmplification);

internal sealed record DocumentRangeV4PhysicalIoReceipt(
    bool Available,
    long? ProcessReadBytes,
    long? ProcessReadOperations,
    string Attribution);

internal sealed record DocumentRangeV4ParityReceipt(
    bool PlanIdentity,
    bool ConfigurationIdentity,
    bool ByteCoverage,
    bool DocumentCoverage,
    bool PhysicalLineCoverage,
    bool CoordinateCoverage,
    bool BatchCount,
    bool BatchDigest,
    bool FactCount,
    bool DiagnosticCount,
    bool FactDigest,
    bool DiagnosticDigest,
    bool SpillReplay,
    bool SourceIdentity,
    bool MetaIdentity,
    bool Complete);

internal sealed record DocumentRangeV4IntegrityReductionReceipt(
    bool Success,
    string Decision,
    string? ErrorCode,
    string? ErrorMessage,
    string ContractIdentity,
    string CapabilityRegistryVersion,
    string PlanIdentity,
    string ConfigurationHash,
    long SourceLength,
    int FinalRangeCount,
    DocumentRangeV4IntegrityReceipt Integrity,
    DocumentRangeV4ReadAccountingReceipt ReadAccounting,
    DocumentRangeV4PhysicalIoReceipt PhysicalIo,
    DocumentRangeV4ParityReceipt Parity,
    IReadOnlyList<DocumentRangeV4IntegrityReductionRangeReceipt> Ranges,
    string? FactEvidenceSha256,
    string? DiagnosticSha256,
    int ReducedFactCount,
    int ReducedDiagnosticCount,
    int CommittedFactCount,
    int CommittedDiagnosticCount,
    bool AllOrZeroCommit,
    bool PreviousActiveGenerationPreserved,
    bool ProvisionalResultDiscarded,
    bool SourceCopyCreated,
    bool YamlFragmentCreated,
    bool ParserWaitedForIntegrityCoordinates,
    SessionResourceReceipt ReductionResources,
    DocumentRangeV4CapacityAdmissionReceipt Admission);

internal sealed record DocumentRangeV4IntegrityReductionResult(
    DocumentRangeV4IntegrityReductionReceipt Receipt,
    IReadOnlyList<NormalizedReferenceFact> Facts,
    IReadOnlyList<ReferenceDiagnostic> Diagnostics);

internal sealed record DocumentRangeV4ReductionResult(
    IReadOnlyList<DocumentRangeV4IntegrityReductionRangeReceipt> RangeReceipts,
    IReadOnlyList<NormalizedReferenceFact> Facts,
    IReadOnlyList<ReferenceDiagnostic> Diagnostics,
    string FactEvidenceSha256,
    string DiagnosticSha256,
    long SpillReplayLogicalBytes,
    DocumentRangeV4ParityReceipt Parity);
