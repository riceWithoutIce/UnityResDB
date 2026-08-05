namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4ReplacementFormulaInputs(
    long SpillHeadroomNumerator,
    long SpillHeadroomDenominator,
    long PerLaneSpillRoundingQuantumBytes,
    int StructuralLaneLimit,
    long DeadlineHeadroomNumerator,
    long DeadlineHeadroomDenominator,
    long DeadlineRoundingQuantumMilliseconds,
    long MinimumReviewedDeadlineMilliseconds,
    long EngineMaximumDeadlineMilliseconds);

internal sealed record DocumentRangeV4SceneProfileV3ExecutionStage(
    string StageId,
    long SourceBytes,
    int AttemptsPerRoute,
    string? RequiredStageId);

internal sealed record DocumentRangeV4SceneProfileV3PlanningWorkload(
    string WorkloadId,
    long SourceBytes,
    IReadOnlyList<int> DocumentTargetBytes,
    string CoverageClass,
    bool ExpectedToHaveCandidate);

internal sealed record DocumentRangeV4SceneProfileV3SpillMatrixCase(
    string CaseId,
    int ExpectedLaneCount,
    string DensityClass,
    int? HotLaneIndex,
    int BaseExternalReferencesPerDocument,
    int BaseDiagnosticsPerDocument,
    int HotExternalReferencesPerDocument,
    int HotDiagnosticsPerDocument,
    int WorkerSkewMilliseconds);

internal static class DocumentRangeV4SceneProfileV3ReplacementMatrix
{
    public const string ContractIdentity =
        "unity-yaml-document-range-v4-scene-profile-v3-replacement-calibration/v2";
    public const string MatrixIdentity =
        "unity-yaml-document-range-v4-scene-profile-v3-replacement-calibration-matrix/v2";
    public const string CandidateProfileId = "generated-scene-profile-review-v3";
    public const int CandidateProfileVersion = 3;
    public const long Kibibyte = 1024;
    public const long Mebibyte = 1024 * 1024;
    public const long Gibibyte = 1024 * Mebibyte;
    public const long CandidateActivationThresholdBytes = 256 * Mebibyte;
    public const long SpillMatrixTargetRangeBytes = 16 * Mebibyte;
    public const int SpillMatrixDocumentBytes = 64 * (int)Kibibyte;
    public const int SpillCapacityExternalReferencesPerDocument = 32;
    public const int SpillCapacityDiagnosticsPerDocument = 32;
    public const double WorkloadWarmWallRatioLimit = 1.00;
    public const double StageGeometricMeanWarmWallRatioLimit = 0.97;

    public static DocumentRangeV4CalibrationAxes CandidateAxes { get; } = new(
        TargetRangeBytes: 128 * Mebibyte,
        BoundarySearchBeforeBytes: 32 * Mebibyte,
        BoundarySearchAfterBytes: 32 * Mebibyte,
        SmallTailBytes: 32 * Mebibyte,
        MaximumMergedRangeBytes: 160 * Mebibyte,
        WorkerBatchTargetBytes: 256 * Kibibyte,
        WorkerBatchItemLimit: 4096);

    public static DocumentRangeV4CalibrationAxes SpillMatrixAxes { get; } = new(
        TargetRangeBytes: SpillMatrixTargetRangeBytes,
        BoundarySearchBeforeBytes: 4 * Mebibyte,
        BoundarySearchAfterBytes: 4 * Mebibyte,
        SmallTailBytes: 4 * Mebibyte,
        MaximumMergedRangeBytes: 20 * Mebibyte,
        WorkerBatchTargetBytes: CandidateAxes.WorkerBatchTargetBytes,
        WorkerBatchItemLimit: CandidateAxes.WorkerBatchItemLimit);

    public static DocumentRangeV4ReplacementFormulaInputs FormulaInputs { get; } = new(
        SpillHeadroomNumerator: 2,
        SpillHeadroomDenominator: 1,
        PerLaneSpillRoundingQuantumBytes: Mebibyte,
        StructuralLaneLimit: DocumentRangeV4ProfileCodec.StructuralLaneLimit,
        DeadlineHeadroomNumerator: 4,
        DeadlineHeadroomDenominator: 1,
        DeadlineRoundingQuantumMilliseconds: 5_000,
        MinimumReviewedDeadlineMilliseconds: 30_000,
        EngineMaximumDeadlineMilliseconds:
            DocumentRangeV4ProfileCodec.MaximumDeadlineMilliseconds);

    public static IReadOnlyList<int> RequiredLaneCounts { get; } =
        Array.AsReadOnly(new[] { 1, 4, 15, 32 });

    public static IReadOnlyList<DocumentRangeV4SceneProfileV3PlanningWorkload>
        PlanningWorkloads
    { get; } = Array.AsReadOnly(new[]
        {
            PlanningWorkload("uniform_64k_256m", 256,
                new[] { 64 * (int)Kibibyte }, "uniform_dense"),
            PlanningWorkload("uniform_1m_256m", 256,
                new[] { 1 * (int)Mebibyte }, "uniform"),
            PlanningWorkload("uniform_8m_256m", 256,
                new[] { 8 * (int)Mebibyte }, "uniform_sparse"),
            PlanningWorkload("uniform_16m_256m", 256,
                new[] { 16 * (int)Mebibyte }, "uniform_sparse"),
            PlanningWorkload("uniform_32m_512m", 512,
                new[] { 32 * (int)Mebibyte }, "uniform_sparse"),
            PlanningWorkload("alternating_256m", 256, AlternatingDocuments(),
                "alternating"),
            PlanningWorkload("alternating_512m", 512, AlternatingDocuments(),
                "alternating"),
            PlanningWorkload("alternating_1g", 1024, AlternatingDocuments(),
                "alternating"),
            PlanningWorkload("alternating_2047m", 2047, AlternatingDocuments(),
                "alternating"),
            PlanningWorkload("boundary_limits_256m", 256,
                new[] { 60 * (int)Mebibyte, 8 * (int)Mebibyte },
                "boundary_limit_and_tie"),
            PlanningWorkload("short_tail_288m", 288,
                new[] { 64 * (int)Mebibyte }, "short_tail"),
            PlanningWorkload("over_limit_256m", 256,
                new[] { 193 * (int)Mebibyte, 63 * (int)Mebibyte },
                "explicit_over_limit", expectedToHaveCandidate: false)
        });

    public static IReadOnlyList<DocumentRangeV4SceneProfileV3ExecutionStage>
        ExecutionStages
    { get; } = Array.AsReadOnly(new[]
        {
            new DocumentRangeV4SceneProfileV3ExecutionStage(
                "semantic_256m",
                256 * Mebibyte,
                AttemptsPerRoute: 3,
                RequiredStageId: null),
            new DocumentRangeV4SceneProfileV3ExecutionStage(
                "discovery_1g",
                1 * Gibibyte,
                AttemptsPerRoute: 3,
                RequiredStageId: "semantic_256m"),
            new DocumentRangeV4SceneProfileV3ExecutionStage(
                "final_2047m",
                2047 * Mebibyte,
                AttemptsPerRoute: 3,
                RequiredStageId: "discovery_1g")
        });

    public static IReadOnlyList<DocumentRangeV4SceneProfileV3SpillMatrixCase>
        SpillMatrixCases
    { get; } = Array.AsReadOnly(RequiredLaneCounts.SelectMany(CreateSpillCases).ToArray());

    public static long SpillMatrixSourceBytes(int laneCount)
    {
        if (!RequiredLaneCounts.Contains(laneCount))
        {
            throw new ArgumentOutOfRangeException(nameof(laneCount));
        }
        return checked(laneCount * SpillMatrixTargetRangeBytes);
    }

    private static IEnumerable<DocumentRangeV4SceneProfileV3SpillMatrixCase>
        CreateSpillCases(int laneCount)
    {
        var middle = laneCount / 2;
        var final = laneCount - 1;
        yield return Case(
            laneCount,
            "balanced",
            hotLaneIndex: null,
            baseExternal: 8,
            baseDiagnostics: 8,
            hotExternal: 8,
            hotDiagnostics: 8,
            skew: 0);
        yield return Case(
            laneCount,
            "fact_hot_first",
            hotLaneIndex: 0,
            baseExternal: 0,
            baseDiagnostics: 0,
            hotExternal: 128,
            hotDiagnostics: 0,
            skew: 2);
        yield return Case(
            laneCount,
            "diagnostic_hot_final",
            hotLaneIndex: final,
            baseExternal: 0,
            baseDiagnostics: 0,
            hotExternal: 0,
            hotDiagnostics: 128,
            skew: 2);
        yield return Case(
            laneCount,
            "combined_hot_middle",
            hotLaneIndex: middle,
            baseExternal: 1,
            baseDiagnostics: 1,
            hotExternal: 64,
            hotDiagnostics: 64,
            skew: 2);
    }

    private static DocumentRangeV4SceneProfileV3SpillMatrixCase Case(
        int laneCount,
        string densityClass,
        int? hotLaneIndex,
        int baseExternal,
        int baseDiagnostics,
        int hotExternal,
        int hotDiagnostics,
        int skew)
    {
        return new DocumentRangeV4SceneProfileV3SpillMatrixCase(
            $"lanes_{laneCount}_{densityClass}",
            laneCount,
            densityClass,
            hotLaneIndex,
            baseExternal,
            baseDiagnostics,
            hotExternal,
            hotDiagnostics,
            skew);
    }

    private static DocumentRangeV4SceneProfileV3PlanningWorkload PlanningWorkload(
        string id,
        long sourceMebibytes,
        IReadOnlyList<int> documentTargetBytes,
        string coverageClass,
        bool expectedToHaveCandidate = true)
    {
        return new DocumentRangeV4SceneProfileV3PlanningWorkload(
            id,
            checked(sourceMebibytes * Mebibyte),
            documentTargetBytes,
            coverageClass,
            expectedToHaveCandidate);
    }

    private static IReadOnlyList<int> AlternatingDocuments()
    {
        return new[]
        {
            64 * (int)Kibibyte,
            1 * (int)Mebibyte,
            8 * (int)Mebibyte,
            16 * (int)Mebibyte,
            32 * (int)Mebibyte
        };
    }
}
