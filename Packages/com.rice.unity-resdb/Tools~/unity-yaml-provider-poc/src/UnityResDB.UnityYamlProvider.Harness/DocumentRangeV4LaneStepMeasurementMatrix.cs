namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4LaneStepMeasurementCellDefinition(
    string CellId,
    string WorkloadClass,
    long SourceBytes,
    IReadOnlyList<int> DocumentTargetBytes,
    int ExternalReferencesPerDocument,
    int DiagnosticsPerDocument,
    int WorkerSkewMilliseconds);

internal sealed record DocumentRangeV4LaneStepTreatment(
    string TreatmentId,
    string Route,
    int ExpectedLaneCount,
    DocumentRangeV4CalibrationAxes Axes);

internal sealed record DocumentRangeV4LaneStepPairSchedule(
    int PairNumber,
    string CacheClass,
    string FirstRoute)
{
    public string PairOrder => string.Equals(
        FirstRoute,
        DocumentRangeV4LaneStepMeasurementMatrix.FourLane.Route,
        StringComparison.Ordinal)
            ? "AB"
            : "BA";
}

internal static class DocumentRangeV4LaneStepMeasurementMatrix
{
    public const string ContractIdentity =
        "unity-yaml-document-range-v4-four-to-five-lane-measurement/v1";
    public const string MatrixIdentity =
        "unity-yaml-document-range-v4-four-to-five-lane-measurement-matrix/v1";
    public const string FourLaneRoute = "document_range_v4_4_lane";
    public const string FiveLaneRoute = "document_range_v4_5_lane";
    public const long Mebibyte = 1024 * 1024;
    public const long SourceBytes = 640 * Mebibyte;
    public const long CompleteFileDeadlineMilliseconds = 600_000;
    public const int StructuralLaneLimit = 32;

    public static DocumentRangeV4LaneStepTreatment FourLane { get; } = new(
        "four_lane",
        FourLaneRoute,
        ExpectedLaneCount: 4,
        CreateAxes(160 * Mebibyte));

    public static DocumentRangeV4LaneStepTreatment FiveLane { get; } = new(
        "five_lane",
        FiveLaneRoute,
        ExpectedLaneCount: 5,
        CreateAxes(128 * Mebibyte));

    public static IReadOnlyList<DocumentRangeV4LaneStepTreatment> Treatments
    { get; } = Array.AsReadOnly(new[] { FourLane, FiveLane });

    public static IReadOnlyList<DocumentRangeV4LaneStepPairSchedule> Schedule
    { get; } = Array.AsReadOnly(new[]
        {
            Pair(1, "first_touch", FourLaneRoute),
            Pair(2, "warm", FourLaneRoute),
            Pair(3, "warm", FiveLaneRoute),
            Pair(4, "warm", FiveLaneRoute),
            Pair(5, "warm", FourLaneRoute)
        });

    public static IReadOnlyList<DocumentRangeV4LaneStepMeasurementCellDefinition> Cells
    { get; } = Array.AsReadOnly(new[]
        {
            new DocumentRangeV4LaneStepMeasurementCellDefinition(
                "640m_low_density",
                "low_reference_and_diagnostic_density",
                SourceBytes,
                new[]
                {
                    1 * (int)Mebibyte,
                    8 * (int)Mebibyte,
                    16 * (int)Mebibyte,
                    32 * (int)Mebibyte
                },
                ExternalReferencesPerDocument: 1,
                DiagnosticsPerDocument: 1,
                WorkerSkewMilliseconds: 0),
            new DocumentRangeV4LaneStepMeasurementCellDefinition(
                "640m_high_density",
                "high_reference_and_diagnostic_density_with_worker_skew",
                SourceBytes,
                new[] { 64 * 1024 },
                ExternalReferencesPerDocument: 8,
                DiagnosticsPerDocument: 8,
                WorkerSkewMilliseconds: 2)
        });

    public static DocumentRangeV4CalibrationWorkload CreateWorkload(
        DocumentRangeV4LaneStepMeasurementCellDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return new DocumentRangeV4CalibrationWorkload(
            definition.WorkloadClass,
            "lane_step_" + definition.CellId,
            definition.SourceBytes,
            definition.DocumentTargetBytes,
            definition.ExternalReferencesPerDocument,
            definition.DiagnosticsPerDocument,
            definition.WorkerSkewMilliseconds,
            SizeGrid: false,
            Specialized: true,
            BaselineFirst: true);
    }

    public static bool OnlyTargetRangeBytesDiffers(
        DocumentRangeV4CalibrationAxes left,
        DocumentRangeV4CalibrationAxes right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return left.TargetRangeBytes != right.TargetRangeBytes &&
            left.BoundarySearchBeforeBytes == right.BoundarySearchBeforeBytes &&
            left.BoundarySearchAfterBytes == right.BoundarySearchAfterBytes &&
            left.SmallTailBytes == right.SmallTailBytes &&
            left.MaximumMergedRangeBytes == right.MaximumMergedRangeBytes &&
            left.WorkerBatchTargetBytes == right.WorkerBatchTargetBytes &&
            left.WorkerBatchItemLimit == right.WorkerBatchItemLimit;
    }

    private static DocumentRangeV4CalibrationAxes CreateAxes(long targetRangeBytes)
    {
        return new DocumentRangeV4CalibrationAxes(
            targetRangeBytes,
            BoundarySearchBeforeBytes: 32 * Mebibyte,
            BoundarySearchAfterBytes: 32 * Mebibyte,
            SmallTailBytes: 64 * Mebibyte,
            MaximumMergedRangeBytes: 192 * Mebibyte,
            WorkerBatchTargetBytes: 256 * 1024,
            WorkerBatchItemLimit: 4096);
    }

    private static DocumentRangeV4LaneStepPairSchedule Pair(
        int pairNumber,
        string cacheClass,
        string firstRoute)
    {
        return new DocumentRangeV4LaneStepPairSchedule(
            pairNumber,
            cacheClass,
            firstRoute);
    }
}
