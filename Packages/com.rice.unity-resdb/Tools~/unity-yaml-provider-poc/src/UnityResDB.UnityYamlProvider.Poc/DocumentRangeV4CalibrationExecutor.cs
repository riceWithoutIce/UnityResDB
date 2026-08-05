using System.Diagnostics;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4CalibrationExecutionProfile(
    string ProfileId,
    int ProfileVersion,
    long ActivationThresholdBytes,
    long MaximumSessionSpillBytes,
    long DeadlineMilliseconds)
{
    public static DocumentRangeV4CalibrationExecutionProfile LegacyDefault { get; } = new(
        "generated-scene-calibration-probe-v1",
        ProfileVersion: 1,
        ActivationThresholdBytes: 1,
        MaximumSessionSpillBytes: 1024L * 1024 * 1024,
        DeadlineMilliseconds: 120_000);
}

internal sealed class DocumentRangeV4CalibrationExecutor
{
    private readonly string outputProjectRoot;
    private readonly string sessionPrefix;
    private int sessionOrdinal;

    public DocumentRangeV4CalibrationExecutor(
        string outputProjectRoot,
        string sessionPrefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputProjectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionPrefix);
        this.outputProjectRoot = Path.GetFullPath(outputProjectRoot);
        this.sessionPrefix = sessionPrefix;
    }

    public DocumentRangeV4CalibrationCell RunCell(
        DocumentRangeV4GeneratedCalibrationSource source,
        DocumentRangeV4CalibrationAxes axes,
        int attemptsPerRoute,
        DocumentRangeV4CalibrationExecutionProfile? executionProfile = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(axes);
        if (attemptsPerRoute <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(attemptsPerRoute));
        }

        var profile = executionProfile ??
            DocumentRangeV4CalibrationExecutionProfile.LegacyDefault;
        var active = DocumentRangeV4CalibrationGeneratedData.CreateProbeProfile(
            axes,
            profile.ActivationThresholdBytes,
            profile.MaximumSessionSpillBytes,
            profile.DeadlineMilliseconds,
            profile.ProfileId,
            profile.ProfileVersion);
        var setup = DocumentRangeV4CalibrationGeneratedData.CreatePlanningSetup(source, active);
        using var planningDeadline = CreatePlanningDeadline(active);
        var preliminary = DocumentRangeV4CalibrationGeneratedData.Plan(
            setup,
            planningDeadline.Token);
        var baselines = new List<DocumentRangeV4CalibrationAttempt>(attemptsPerRoute);
        var candidates = new List<DocumentRangeV4CalibrationAttempt>(attemptsPerRoute);
        var baselineFirst = source.Workload.BaselineFirst;
        for (var attempt = 1; attempt <= attemptsPerRoute; attempt++)
        {
            var cacheClass = attempt == 1 ? "first_touch" : "warm";
            if (baselineFirst)
            {
                baselines.Add(RunBaselineAttempt(
                    source,
                    axes,
                    active.Profile.DeadlineMilliseconds,
                    cacheClass,
                    attempt));
                candidates.Add(RunV4Attempt(source, setup, cacheClass, attempt));
            }
            else
            {
                candidates.Add(RunV4Attempt(source, setup, cacheClass, attempt));
                baselines.Add(RunBaselineAttempt(
                    source,
                    axes,
                    active.Profile.DeadlineMilliseconds,
                    cacheClass,
                    attempt));
            }
        }

        var sourceUnchanged = DocumentRangeV4CalibrationGeneratedData.IsSourceUnchanged(source);
        var metaUnchanged = DocumentRangeV4CalibrationGeneratedData.IsMetaUnchanged(source);
        baselines = baselines.Select(value => value with
        {
            SourceUnchanged = sourceUnchanged,
            MetaUnchanged = metaUnchanged
        }).ToList();
        candidates = candidates.Select(value => value with
        {
            SourceUnchanged = sourceUnchanged,
            MetaUnchanged = metaUnchanged
        }).ToList();
        var gates = BuildCellGateFailures(
            source,
            preliminary,
            baselines,
            candidates,
            sourceUnchanged,
            metaUnchanged);
        return new DocumentRangeV4CalibrationCell(
            source.Workload,
            axes,
            preliminary.Receipt.Success && preliminary.Plan != null,
            preliminary.Receipt.ErrorCode,
            preliminary.Receipt.ErrorMessage,
            preliminary.Plan?.FinalRangeCount ?? 0,
            preliminary.Receipt.UniqueProbeBytes,
            baselines,
            candidates,
            WarmWallRatio(baselines, candidates),
            gates);
    }

    private static DocumentRangeV4CalibrationAttempt RunBaselineAttempt(
        DocumentRangeV4GeneratedCalibrationSource source,
        DocumentRangeV4CalibrationAxes axes,
        long completeFileDeadlineMilliseconds,
        string cacheClass,
        int attemptNumber)
    {
        DocumentRangeV4CalibrationSemanticReceipt semantics;
        Exception? failure = null;
        DocumentRangeV4CalibrationProcessReceipt process;
        using (var meter = new DocumentRangeV4CalibrationProcessMeter())
        {
            try
            {
                using var deadline = new CancellationTokenSource(
                    TimeSpan.FromMilliseconds(completeFileDeadlineMilliseconds));
                semantics = DocumentRangeV4CalibrationGeneratedData.RunSingleStream(
                    source,
                    axes,
                    deadline.Token);
            }
            catch (Exception exception)
            {
                failure = exception;
                semantics = FailedSemantics("single_stream_exception", exception.Message);
            }
            process = meter.Complete();
        }

        var success = failure == null && semantics.Success;
        return new DocumentRangeV4CalibrationAttempt(
            "single_stream",
            cacheClass,
            attemptNumber == 1 ? "cold" : "warm",
            attemptNumber,
            completeFileDeadlineMilliseconds,
            success,
            success ? null : semantics.ErrorCode ?? "single_stream_exception",
            success ? null : semantics.ErrorMessage ?? failure?.Message,
            FinalRangeCount: 1,
            LogicalProbeBytes: 0,
            LogicalSourceReadAmplification: 1,
            SpillWriteBytes: 0,
            SpillReplayBytes: 0,
            LaneSpillReceipts:
                Array.Empty<DocumentRangeV4CalibrationLaneSpillReceipt>(),
            SourceUnchanged: false,
            MetaUnchanged: false,
            TerminalOwnershipBalanced: true,
            NoSharedDataPathWait: true,
            semantics,
            EmptyPhases(),
            process);
    }

    private DocumentRangeV4CalibrationAttempt RunV4Attempt(
        DocumentRangeV4GeneratedCalibrationSource source,
        DocumentRangeV4CalibrationPlanningSetup setup,
        string cacheClass,
        int attemptNumber)
    {
        DocumentRangeV4PlanningResult? planning = null;
        DocumentRangeV4IntegrityReductionResult? result = null;
        DocumentRangeV4CalibrationPhaseTracker? phases = null;
        Exception? failure = null;
        var planningMicroseconds = 0L;
        DocumentRangeV4CalibrationProcessReceipt process;
        using (var meter = new DocumentRangeV4CalibrationProcessMeter())
        {
            try
            {
                using var deadline = new CancellationTokenSource(
                    TimeSpan.FromMilliseconds(setup.ActiveProfile.Profile.DeadlineMilliseconds));
                var planningWatch = Stopwatch.StartNew();
                planning = DocumentRangeV4CalibrationGeneratedData.Plan(setup, deadline.Token);
                planningWatch.Stop();
                planningMicroseconds = checked(
                    planningWatch.ElapsedTicks * 1_000_000L / Stopwatch.Frequency);
                var plan = planning.Plan ?? throw new DocumentRangeV4PlanningException(
                    planning.Receipt.ErrorMessage ?? "Generated v4 planning failed.");
                phases = new DocumentRangeV4CalibrationPhaseTracker(plan.FinalRangeCount);
                var request = new DocumentRangeV4IntegrityReductionRequest(
                    plan,
                    setup.ActiveProfile,
                    source.SourcePath,
                    source.MetaPath,
                    source.LockedSourceIdentity,
                    source.LockedMetaIdentity,
                    outputProjectRoot,
                    $"{sessionPrefix}-{Interlocked.Increment(ref sessionOrdinal):D6}",
                    DocumentRangeV4CalibrationGeneratedData.LogicalPath,
                    DocumentRangeV4CalibrationGeneratedData.SourceGuid,
                    phases.CreateHooks(source.Workload.WorkerSkewMilliseconds),
                    new DocumentRangeV4SystemCapacityResourceProbe());
                result = new DocumentRangeV4IntegrityReductionSession().Execute(
                    request,
                    deadline.Token);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            process = meter.Complete();
        }

        var semantic = result == null
            ? FailedSemantics(
                planning?.Receipt.ErrorCode ?? "document_range_v4_exception",
                planning?.Receipt.ErrorMessage ?? failure?.Message ?? "v4 attempt failed.")
            : DocumentRangeV4CalibrationGeneratedData.Semantics(result);
        var receipt = result?.Receipt;
        var admission = receipt?.Admission;
        var success = failure == null && receipt is { Success: true } && semantic.Success;
        return new DocumentRangeV4CalibrationAttempt(
            "document_range_v4",
            cacheClass,
            attemptNumber == 1 ? "cold" : "warm",
            attemptNumber,
            setup.ActiveProfile.Profile.DeadlineMilliseconds,
            success,
            success ? null : receipt?.ErrorCode ?? semantic.ErrorCode,
            success ? null : receipt?.ErrorMessage ?? semantic.ErrorMessage ?? failure?.Message,
            planning?.Plan?.FinalRangeCount ?? receipt?.FinalRangeCount ?? 0,
            planning?.Receipt.LogicalProbeBytes ?? 0,
            receipt?.ReadAccounting.LogicalSourceReadAmplification ?? 0,
            receipt?.ReadAccounting.SpillWriteLogicalBytes ?? 0,
            receipt?.ReadAccounting.SpillReplayLogicalBytes ?? 0,
            DocumentRangeV4CalibrationReceiptFactory.LaneSpills(admission),
            SourceUnchanged: false,
            MetaUnchanged: false,
            TerminalOwnershipBalanced: receipt != null &&
                admission is { TerminalOwnership.Balanced: true } &&
                receipt.ReductionResources.Balanced,
            NoSharedDataPathWait: admission != null && NoSharedWait(admission),
            semantic,
            phases?.Snapshot(planningMicroseconds) ?? EmptyPhases(planningMicroseconds),
            process);
    }

    private static IReadOnlyList<string> BuildCellGateFailures(
        DocumentRangeV4GeneratedCalibrationSource source,
        DocumentRangeV4PlanningResult preliminary,
        IReadOnlyList<DocumentRangeV4CalibrationAttempt> baselines,
        IReadOnlyList<DocumentRangeV4CalibrationAttempt> candidates,
        bool sourceUnchanged,
        bool metaUnchanged)
    {
        var failures = new List<string>();
        AddFailure(failures, !preliminary.Receipt.Success || preliminary.Plan == null,
            "planning_failed");
        AddFailure(failures, baselines.Any(value => !value.Success), "baseline_failed");
        AddFailure(failures, candidates.Any(value => !value.Success), "v4_failed");
        AddFailure(failures, !sourceUnchanged, "source_changed");
        AddFailure(failures, !metaUnchanged, "meta_changed");
        AddFailure(failures, candidates.Any(value => !value.TerminalOwnershipBalanced),
            "terminal_ownership");
        AddFailure(failures, candidates.Any(value => !value.NoSharedDataPathWait),
            "shared_data_path_wait");
        AddFailure(
            failures,
            candidates.Any(value => value.FinalRangeCount > 1 &&
                (value.Phases.MaximumConcurrentParsers < 2 ||
                    value.Phases.ParserOverlapMicroseconds <= 0)),
            "parser_overlap");
        AddFailure(
            failures,
            baselines.Count != candidates.Count || baselines.Zip(candidates).Any(pair =>
                !SemanticParity(pair.First.Semantics, pair.Second.Semantics)),
            "semantic_parity");
        AddFailure(
            failures,
            baselines.Any(value => value.Semantics.DocumentCount != source.DocumentCount ||
                value.Semantics.FactCount != checked(
                    source.DocumentCount * source.Workload.ExternalReferencesPerDocument) ||
                value.Semantics.DiagnosticCount != checked(
                    source.DocumentCount * source.Workload.DiagnosticsPerDocument)),
            "generated_oracle_shape");
        return failures;
    }

    private static DocumentRangeV4CalibrationSemanticReceipt FailedSemantics(
        string code,
        string message)
    {
        return new DocumentRangeV4CalibrationSemanticReceipt(
            Success: false,
            DocumentCount: 0,
            PhysicalLineCount: 0,
            FactCount: 0,
            DiagnosticCount: 0,
            SourceSha256: null,
            FactSha256: null,
            DiagnosticSha256: null,
            code,
            message);
    }

    private static DocumentRangeV4CalibrationPhaseReceipt EmptyPhases(
        long planningMicroseconds = 0)
    {
        return new DocumentRangeV4CalibrationPhaseReceipt(
            planningMicroseconds,
            ParserSpanMicroseconds: 0,
            ParserOverlapMicroseconds: 0,
            MaximumConcurrentParsers: 0,
            IntegrityMicroseconds: 0,
            ReductionMicroseconds: 0,
            MaximumWorkerThreadAllocatedBytes: 0,
            TotalWorkerThreadAllocatedBytes: 0,
            IntegrityThreadAllocatedBytes: 0,
            ReductionThreadAllocatedBytes: 0);
    }

    private static bool NoSharedWait(DocumentRangeV4CapacityAdmissionReceipt receipt)
    {
        return receipt.SharedDataPathQueueCount == 0 &&
            receipt.SharedDataPathAggregatorCount == 0 &&
            receipt.SharedDataPathParserCount == 0 &&
            receipt.SharedDataPathProviderCount == 0 &&
            receipt.SharedDataPathStreamCount == 0 &&
            receipt.SharedDataPathBufferCount == 0 &&
            receipt.SharedDataPathBatchCount == 0 &&
            receipt.SharedDataPathSpillCount == 0 &&
            receipt.SharedDataPathLockCount == 0 &&
            receipt.SharedDataPathSemaphoreCount == 0 &&
            receipt.PeerWaitCount == 0;
    }

    private static bool SemanticParity(
        DocumentRangeV4CalibrationSemanticReceipt baseline,
        DocumentRangeV4CalibrationSemanticReceipt candidate)
    {
        return baseline.Success && candidate.Success &&
            baseline.DocumentCount == candidate.DocumentCount &&
            baseline.PhysicalLineCount == candidate.PhysicalLineCount &&
            baseline.FactCount == candidate.FactCount &&
            baseline.DiagnosticCount == candidate.DiagnosticCount &&
            string.Equals(baseline.SourceSha256, candidate.SourceSha256, StringComparison.Ordinal) &&
            string.Equals(baseline.FactSha256, candidate.FactSha256, StringComparison.Ordinal) &&
            string.Equals(
                baseline.DiagnosticSha256,
                candidate.DiagnosticSha256,
                StringComparison.Ordinal);
    }

    private static double? WarmWallRatio(
        IReadOnlyList<DocumentRangeV4CalibrationAttempt> baselines,
        IReadOnlyList<DocumentRangeV4CalibrationAttempt> candidates)
    {
        var baseline = baselines.Where(value => value.Success &&
                string.Equals(value.CacheClass, "warm", StringComparison.Ordinal))
            .Select(value => value.Process.WallMicroseconds)
            .Order()
            .ToArray();
        var candidate = candidates.Where(value => value.Success &&
                string.Equals(value.CacheClass, "warm", StringComparison.Ordinal))
            .Select(value => value.Process.WallMicroseconds)
            .Order()
            .ToArray();
        if (baseline.Length == 0 || candidate.Length == 0 || Median(baseline) <= 0)
        {
            return null;
        }
        return Median(candidate) / Median(baseline);
    }

    private static double Median(IReadOnlyList<long> values)
    {
        var middle = values.Count / 2;
        return values.Count % 2 == 0
            ? (values[middle - 1] + values[middle]) / 2d
            : values[middle];
    }

    private static void AddFailure(List<string> values, bool condition, string value)
    {
        if (condition)
        {
            values.Add(value);
        }
    }

    private static CancellationTokenSource CreatePlanningDeadline(
        DocumentRangeV4ActiveProfile activeProfile)
    {
        return new CancellationTokenSource(TimeSpan.FromMilliseconds(
            activeProfile.Profile.DeadlineMilliseconds));
    }
}
