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

internal static class DocumentRangeV4SceneProfileV3ReplacementMatrix
{
    public const string ContractIdentity =
        "unity-yaml-document-range-v4-scene-profile-v3-replacement-calibration/v1";
    public const string MatrixIdentity =
        "unity-yaml-document-range-v4-scene-profile-v3-replacement-calibration-matrix/v1";
    public const string CandidateProfileId = "generated-scene-profile-review-v3";
    public const int CandidateProfileVersion = 3;
    public const long Kibibyte = 1024;
    public const long Mebibyte = 1024 * 1024;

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
}
