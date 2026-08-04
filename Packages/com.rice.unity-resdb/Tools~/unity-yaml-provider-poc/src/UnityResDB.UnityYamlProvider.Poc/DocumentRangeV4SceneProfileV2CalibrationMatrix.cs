namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4SceneProfileV2PlanningWorkload(
    string WorkloadId,
    long SourceBytes,
    IReadOnlyList<int> DocumentTargetBytes,
    string CoverageClass,
    bool ExpectedToHaveCandidate);

internal sealed record DocumentRangeV4SceneProfileV2ExecutionStage(
    string StageId,
    long SourceBytes,
    int AttemptsPerRoute,
    string? RequiredStageId);

internal static class DocumentRangeV4SceneProfileV2CalibrationMatrix
{
    public const string ContractIdentity =
        "unity-yaml-document-range-v4-scene-profile-v2-calibration/v1";
    public const string MatrixIdentity =
        "unity-yaml-document-range-v4-scene-profile-v2-calibration-matrix/v1";
    public const string CandidateProfileId = "generated-scene-profile-review-v2";
    public const int CandidateProfileVersion = 2;
    public const int ContractScaleDivisor = 256;
    public const long Kibibyte = 1024;
    public const long Mebibyte = 1024 * 1024;

    public static IReadOnlyList<long> SourceSizeClasses { get; } = Array.AsReadOnly(
        new[]
        {
            256 * Mebibyte,
            512 * Mebibyte,
            1024 * Mebibyte,
            2047 * Mebibyte
        });

    public static IReadOnlyList<long> TargetRangeCandidates { get; } = Array.AsReadOnly(
        new[]
        {
            64 * Mebibyte,
            96 * Mebibyte,
            128 * Mebibyte
        });

    public static IReadOnlyList<long> ActivationThresholdCandidates { get; } =
        Array.AsReadOnly(new[] { 256 * Mebibyte, 512 * Mebibyte });

    public static IReadOnlyList<long> BoundaryWindowCandidates { get; } =
        Array.AsReadOnly(new[]
        {
            4 * Mebibyte,
            8 * Mebibyte,
            16 * Mebibyte,
            32 * Mebibyte
        });

    public static IReadOnlyList<long> SmallTailCandidates { get; } =
        Array.AsReadOnly(new[] { 32 * Mebibyte, 64 * Mebibyte });

    public static IReadOnlyList<(long Bytes, int Items)> BatchCandidates { get; } =
        Array.AsReadOnly(new[]
        {
            (64 * Kibibyte, 1024),
            (256 * Kibibyte, 4096)
        });

    public static IReadOnlyList<DocumentRangeV4SceneProfileV2ExecutionStage> ExecutionStages
    { get; } = Array.AsReadOnly(new[]
        {
            new DocumentRangeV4SceneProfileV2ExecutionStage(
                "planning", 0, 0, null),
            new DocumentRangeV4SceneProfileV2ExecutionStage(
                "semantic_256m", 256 * Mebibyte, 3, "planning"),
            new DocumentRangeV4SceneProfileV2ExecutionStage(
                "discovery_1g", 1024 * Mebibyte, 3, "semantic_256m"),
            new DocumentRangeV4SceneProfileV2ExecutionStage(
                "final_2047m", 2047 * Mebibyte, 3, "discovery_1g")
        });

    public static IReadOnlyList<DocumentRangeV4SceneProfileV2PlanningWorkload>
        PlanningWorkloads
    { get; } = Array.AsReadOnly(new[]
        {
            Workload("uniform_64k_256m", 256, new[] { 64 * (int)Kibibyte },
                "uniform_dense"),
            Workload("uniform_1m_256m", 256, new[] { 1 * (int)Mebibyte },
                "uniform"),
            Workload("uniform_8m_256m", 256, new[] { 8 * (int)Mebibyte },
                "uniform_sparse"),
            Workload("uniform_16m_256m", 256, new[] { 16 * (int)Mebibyte },
                "uniform_sparse"),
            Workload("uniform_32m_512m", 512, new[] { 32 * (int)Mebibyte },
                "uniform_sparse"),
            Workload("alternating_256m", 256, AlternatingDocuments(),
                "alternating"),
            Workload("alternating_512m", 512, AlternatingDocuments(),
                "alternating"),
            Workload("alternating_1g", 1024, AlternatingDocuments(),
                "alternating"),
            Workload("alternating_2047m", 2047, AlternatingDocuments(),
                "alternating"),
            Workload("boundary_limits_256m", 256,
                new[] { 60 * (int)Mebibyte, 8 * (int)Mebibyte },
                "boundary_limit_and_tie"),
            Workload("short_tail_288m", 288, new[] { 64 * (int)Mebibyte },
                "short_tail"),
            Workload("over_limit_256m", 256,
                new[] { 193 * (int)Mebibyte, 63 * (int)Mebibyte },
                "explicit_over_limit", expectedToHaveCandidate: false)
        });

    public static IReadOnlyList<DocumentRangeV4CalibrationAxes> PlanningAxes()
    {
        var values = new List<DocumentRangeV4CalibrationAxes>();
        foreach (var target in TargetRangeCandidates)
        {
            foreach (var boundary in BoundaryWindowCandidates)
            {
                foreach (var tail in SmallTailCandidates)
                {
                    values.Add(new DocumentRangeV4CalibrationAxes(
                        target,
                        boundary,
                        boundary,
                        tail,
                        checked(target + tail),
                        BatchCandidates[0].Bytes,
                        BatchCandidates[0].Items));
                }
            }
        }
        return values;
    }

    public static long PlanningEstimate(long sourceBytes, long targetRangeBytes)
    {
        if (sourceBytes <= 0 || targetRangeBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                sourceBytes <= 0 ? nameof(sourceBytes) : nameof(targetRangeBytes));
        }
        return checked((sourceBytes + targetRangeBytes - 1) / targetRangeBytes);
    }

    public static long ScaleBytes(long value)
    {
        if (value <= 0 || value % ContractScaleDivisor != 0)
        {
            throw new InvalidOperationException(
                "A profile v2 matrix byte value cannot be scaled exactly.");
        }
        return value / ContractScaleDivisor;
    }

    public static DocumentRangeV4CalibrationWorkload ScaleWorkload(
        DocumentRangeV4SceneProfileV2PlanningWorkload workload)
    {
        ArgumentNullException.ThrowIfNull(workload);
        return new DocumentRangeV4CalibrationWorkload(
            workload.CoverageClass,
            "profile_v2_contract_" + workload.WorkloadId,
            ScaleBytes(workload.SourceBytes),
            workload.DocumentTargetBytes
                .Select(value => checked((int)ScaleBytes(value)))
                .ToArray(),
            ExternalReferencesPerDocument: 0,
            DiagnosticsPerDocument: 0,
            WorkerSkewMilliseconds: 0,
            SizeGrid: false,
            Specialized: true,
            BaselineFirst: false);
    }

    public static DocumentRangeV4CalibrationAxes ScaleAxes(
        DocumentRangeV4CalibrationAxes axes)
    {
        ArgumentNullException.ThrowIfNull(axes);
        return new DocumentRangeV4CalibrationAxes(
            ScaleBytes(axes.TargetRangeBytes),
            ScaleBytes(axes.BoundarySearchBeforeBytes),
            ScaleBytes(axes.BoundarySearchAfterBytes),
            ScaleBytes(axes.SmallTailBytes),
            ScaleBytes(axes.MaximumMergedRangeBytes),
            Math.Max(1024, ScaleBytes(axes.WorkerBatchTargetBytes)),
            axes.WorkerBatchItemLimit);
    }

    private static DocumentRangeV4SceneProfileV2PlanningWorkload Workload(
        string id,
        long sourceMebibytes,
        IReadOnlyList<int> documentTargetBytes,
        string coverageClass,
        bool expectedToHaveCandidate = true)
    {
        return new DocumentRangeV4SceneProfileV2PlanningWorkload(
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
