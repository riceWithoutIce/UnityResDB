namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4CrossoverMeasurementCellDefinition(
    string CellId,
    string SizeClass,
    long SourceBytes,
    int ExpectedLaneCount,
    string WorkloadClass,
    IReadOnlyList<int> DocumentTargetBytes,
    int ExternalReferencesPerDocument,
    int DiagnosticsPerDocument,
    int WorkerSkewMilliseconds);

internal static class DocumentRangeV4CrossoverMeasurementMatrix
{
    public const string ContractIdentity =
        "unity-yaml-document-range-v4-crossover-measurement/v1";
    public const string MatrixIdentity =
        "unity-yaml-document-range-v4-crossover-measurement-matrix/v1";
    public const long Mebibyte = 1024 * 1024;
    public const long Gibibyte = 1024 * Mebibyte;
    public const long CompleteFileDeadlineMilliseconds = 600_000;
    public const int StructuralLaneLimit = 32;
    public const int FirstTouchPairs = 1;
    public const int WarmPairs = 4;

    public static DocumentRangeV4CalibrationAxes Axes { get; } =
        DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateAxes;

    public static IReadOnlyList<DocumentRangeV4CalibrationPairSchedule> Schedule
    { get; } = Array.AsReadOnly(new[]
        {
            Pair(1, "first_touch", "AB"),
            Pair(2, "warm", "AB"),
            Pair(3, "warm", "BA"),
            Pair(4, "warm", "BA"),
            Pair(5, "warm", "AB")
        });

    public static IReadOnlyList<DocumentRangeV4CrossoverMeasurementCellDefinition> Cells
    { get; } = Array.AsReadOnly(new[]
        {
            LowDensity("256m", 256 * Mebibyte, expectedLaneCount: 2),
            HighDensity("256m", 256 * Mebibyte, expectedLaneCount: 2),
            LowDensity("512m", 512 * Mebibyte, expectedLaneCount: 4),
            HighDensity("512m", 512 * Mebibyte, expectedLaneCount: 4),
            LowDensity("1g", Gibibyte, expectedLaneCount: 8),
            HighDensity("1g", Gibibyte, expectedLaneCount: 8),
            LowDensity("2047m", 2047 * Mebibyte, expectedLaneCount: 16),
            HighDensity("2047m", 2047 * Mebibyte, expectedLaneCount: 16)
        });

    public static DocumentRangeV4CalibrationWorkload CreateWorkload(
        DocumentRangeV4CrossoverMeasurementCellDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return new DocumentRangeV4CalibrationWorkload(
            definition.WorkloadClass,
            "crossover_" + definition.CellId,
            definition.SourceBytes,
            definition.DocumentTargetBytes,
            definition.ExternalReferencesPerDocument,
            definition.DiagnosticsPerDocument,
            definition.WorkerSkewMilliseconds,
            SizeGrid: false,
            Specialized: true,
            BaselineFirst: true);
    }

    private static DocumentRangeV4CrossoverMeasurementCellDefinition LowDensity(
        string sizeClass,
        long sourceBytes,
        int expectedLaneCount)
    {
        return new DocumentRangeV4CrossoverMeasurementCellDefinition(
            sizeClass + "_low_density",
            sizeClass,
            sourceBytes,
            expectedLaneCount,
            "low_reference_and_diagnostic_density",
            new[]
            {
                1 * (int)Mebibyte,
                8 * (int)Mebibyte,
                16 * (int)Mebibyte,
                32 * (int)Mebibyte
            },
            ExternalReferencesPerDocument: 1,
            DiagnosticsPerDocument: 1,
            WorkerSkewMilliseconds: 0);
    }

    private static DocumentRangeV4CrossoverMeasurementCellDefinition HighDensity(
        string sizeClass,
        long sourceBytes,
        int expectedLaneCount)
    {
        return new DocumentRangeV4CrossoverMeasurementCellDefinition(
            sizeClass + "_high_density",
            sizeClass,
            sourceBytes,
            expectedLaneCount,
            "high_reference_and_diagnostic_density_with_worker_skew",
            new[] { 64 * 1024 },
            ExternalReferencesPerDocument: 8,
            DiagnosticsPerDocument: 8,
            WorkerSkewMilliseconds: 2);
    }

    private static DocumentRangeV4CalibrationPairSchedule Pair(
        int pairNumber,
        string cacheClass,
        string order)
    {
        return new DocumentRangeV4CalibrationPairSchedule(
            pairNumber,
            cacheClass,
            string.Equals(order, "AB", StringComparison.Ordinal)
                ? DocumentRangeV4CalibrationRoutes.SingleStream
                : DocumentRangeV4CalibrationRoutes.DocumentRangeV4);
    }
}
