using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4GeneratedCalibrationRunner
{
    private const string SuiteRevision =
        "unity-yaml-automatic-document-range-parallelism-v4-calibration-slice-1";
    private const string ReportSchema =
        "unity-yaml-document-range-v4-generated-calibration-report-v1";
    private const long Kibibyte = 1024;
    private const long Mebibyte = 1024 * 1024;

    private static readonly long[] TargetGrid =
    {
        1 * Mebibyte,
        2 * Mebibyte,
        4 * Mebibyte
    };

    private static readonly long[] BoundaryGrid =
    {
        64 * Kibibyte,
        256 * Kibibyte,
        512 * Kibibyte
    };

    private static readonly long[] TailGrid =
    {
        256 * Kibibyte,
        512 * Kibibyte,
        1 * Mebibyte
    };

    private static readonly (long Bytes, int Items)[] BatchGrid =
    {
        (16 * Kibibyte, 256),
        (64 * Kibibyte, 1024)
    };

    private string outputProjectRoot = string.Empty;
    private int sessionOrdinal;

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        outputProjectRoot = options.ProjectRoot;
        var corpusRoot = options.CreateDocumentRangeV4CalibrationCorpusRunRoot();
        var reportRoot = options.CreateDocumentRangeV4CalibrationReportRunRoot();
        var workloads = CreateWorkloads();
        var sources = workloads.ToDictionary(
            value => value.VariantId,
            value => DocumentRangeV4CalibrationGeneratedData.Create(corpusRoot, value),
            StringComparer.Ordinal);

        var faultMatrix = new DocumentRangeV4CalibrationFaultMatrixRunner(
            outputProjectRoot,
            corpusRoot).Run();
        var sizeGrid = RunSizeGrid(sources);
        var selection = FaultMatrixPassed(faultMatrix)
            ? SelectTarget(sizeGrid)
            : new TargetSelection(
                TargetRangeBytes: null,
                ActivationThresholdBytes: null,
                new[] { "fault_matrix_failed_before_numeric_selection" });
        var boundaryCandidates = new List<DocumentRangeV4BoundaryCandidateReceipt>();
        var specializedCells = new List<DocumentRangeV4CalibrationCell>();
        DocumentRangeV4CalibrationAxes? selectedAxes = null;
        long? activationThreshold = null;
        var selectionReasons = new List<string>(selection.Reasons);

        if (selection.TargetRangeBytes != null &&
            selection.ActivationThresholdBytes != null)
        {
            activationThreshold = selection.ActivationThresholdBytes;
            boundaryCandidates.AddRange(RunBoundaryGrid(
                selection.TargetRangeBytes.Value,
                SpecializedSources(sources)));
            var boundary = boundaryCandidates
                .Where(value => value.Passed)
                .OrderBy(value => value.Axes.BoundarySearchBeforeBytes)
                .ThenBy(value => value.Axes.SmallTailBytes)
                .ThenBy(value => value.TotalUniqueProbeBytes)
                .FirstOrDefault();
            if (boundary == null)
            {
                selectionReasons.Add("no_boundary_tail_candidate_planned_every_workload");
            }
            else
            {
                var batchCells = RunBatchGrid(
                    boundary.Axes,
                    sources["reference_dense"],
                    sources["diagnostic_dense"]);
                specializedCells.AddRange(batchCells);
                var selectedBatch = SelectBatch(batchCells);
                if (selectedBatch == null)
                {
                    selectionReasons.Add("no_batch_candidate_passed_dense_workloads");
                }
                else
                {
                    selectedAxes = boundary.Axes with
                    {
                        WorkerBatchTargetBytes = selectedBatch.Value.Bytes,
                        WorkerBatchItemLimit = selectedBatch.Value.Items
                    };
                    var alreadyMeasured = batchCells
                        .Where(value => value.Axes.WorkerBatchTargetBytes ==
                                selectedAxes.WorkerBatchTargetBytes &&
                            value.Axes.WorkerBatchItemLimit ==
                                selectedAxes.WorkerBatchItemLimit)
                        .Select(value => value.Workload.VariantId)
                        .ToHashSet(StringComparer.Ordinal);
                    foreach (var source in SpecializedSources(sources)
                        .Where(value => !alreadyMeasured.Contains(value.Workload.VariantId)))
                    {
                        specializedCells.Add(RunCell(source, selectedAxes, attemptsPerRoute: 3));
                    }
                }
            }
        }

        var proposal = BuildProposal(
            selection,
            activationThreshold,
            selectedAxes,
            sizeGrid,
            specializedCells,
            selectionReasons);
        var gateFailures = BuildGlobalGateFailures(
            faultMatrix,
            selection,
            selectedAxes,
            sizeGrid,
            specializedCells);
        var decision = gateFailures.Count != 0
            ? DocumentRangeV4CalibrationCodes.StopGateFailure
            : proposal.Candidate != null
                ? DocumentRangeV4CalibrationCodes.ReadyForProfileReview
                : DocumentRangeV4CalibrationCodes.DeferNoCrossover;
        var report = new DocumentRangeV4CalibrationReport(
            ReportSchema,
            SuiteRevision,
            DocumentRangeV4ProfileCodec.ContractIdentity,
            DocumentRangeV4CalibrationCodes.MatrixIdentity,
            options.RunId,
            started,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ??
                "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ??
                "unknown",
            RepresentativeSourceExecuted: false,
            UnityExecuted: false,
            workloads.Max(value => value.SourceBytes),
            decision,
            CaptureEnvironment(outputProjectRoot),
            faultMatrix,
            sizeGrid,
            boundaryCandidates,
            specializedCells,
            proposal,
            gateFailures,
            "This generated-only calibration and exhaustive fault-injection run uses " +
            "only generic Unity YAML created below the selected output project's " +
            "Library/ResDB. It compares the existing single-stream Provider with v4 " +
            "over identical bytes, reports first-touch and warm observations without " +
            "purging the OS cache, and may emit one disabled-by-process profile review " +
            "artifact without promoting it. It does not read Assets or Packages, scan a " +
            "representative or maximum Scene, start Unity, call AssetDatabase, publish a " +
            "generation, enable Scene or Prefab, change source assets or metadata, alter " +
            "project or user configuration, use network access, or authorize a " +
            "representative-project run.");
        DocumentRangeV4CalibrationReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range v4 fault matrix: {faultMatrix.PassedCount}/{faultMatrix.CaseCount}");
        Console.WriteLine($"Document-range v4 size cells: {sizeGrid.Count}");
        Console.WriteLine($"Document-range v4 specialized cells: {specializedCells.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine("Representative source executed: false");
        Console.WriteLine("Unity executed: false");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(reportRoot, "document-range-v4-calibration-report.json")}");
        Console.WriteLine(
            $"Report Markdown: {Path.Combine(reportRoot, "document-range-v4-calibration-report.md")}");
        return gateFailures.Count == 0 ? 0 : 1;
    }

    private IReadOnlyList<DocumentRangeV4CalibrationCell> RunSizeGrid(
        IReadOnlyDictionary<string, DocumentRangeV4GeneratedCalibrationSource> sources)
    {
        var cells = new List<DocumentRangeV4CalibrationCell>();
        foreach (var target in TargetGrid)
        {
            var axes = DefaultAxes(target);
            foreach (var source in sources.Values
                .Where(value => value.Workload.SizeGrid)
                .OrderBy(value => value.SourceLength))
            {
                cells.Add(RunCell(source, axes, attemptsPerRoute: 3));
            }
        }
        return cells;
    }

    private IReadOnlyList<DocumentRangeV4BoundaryCandidateReceipt> RunBoundaryGrid(
        long targetRangeBytes,
        IReadOnlyList<DocumentRangeV4GeneratedCalibrationSource> sources)
    {
        var receipts = new List<DocumentRangeV4BoundaryCandidateReceipt>();
        foreach (var boundary in BoundaryGrid.Where(value => value < targetRangeBytes))
        {
            foreach (var tail in TailGrid.Where(value => value <= targetRangeBytes))
            {
                var axes = new DocumentRangeV4CalibrationAxes(
                    targetRangeBytes,
                    boundary,
                    boundary,
                    tail,
                    checked(targetRangeBytes + tail),
                    64 * Kibibyte,
                    1024);
                var failures = new List<string>();
                var totalUniqueProbeBytes = 0L;
                foreach (var source in sources)
                {
                    var active = DocumentRangeV4CalibrationGeneratedData.CreateProbeProfile(axes);
                    var setup = DocumentRangeV4CalibrationGeneratedData.CreatePlanningSetup(
                        source,
                        active);
                    using var planningDeadline = CreatePlanningDeadline(active);
                    var planning = DocumentRangeV4CalibrationGeneratedData.Plan(
                        setup,
                        planningDeadline.Token);
                    if (!planning.Receipt.Success || planning.Plan == null ||
                        planning.Plan.FinalRangeCount is < 2 or >
                            DocumentRangeV4ProfileCodec.StructuralLaneLimit ||
                        (string.Equals(
                                source.Workload.VariantId,
                                "short_tail",
                                StringComparison.Ordinal) &&
                            planning.Plan.Ranges[^1].Length >= targetRangeBytes))
                    {
                        failures.Add(source.Workload.VariantId);
                    }
                    totalUniqueProbeBytes = checked(
                        totalUniqueProbeBytes + planning.Receipt.UniqueProbeBytes);
                }
                receipts.Add(new DocumentRangeV4BoundaryCandidateReceipt(
                    axes,
                    failures.Count == 0,
                    totalUniqueProbeBytes,
                    failures));
            }
        }
        return receipts;
    }

    private IReadOnlyList<DocumentRangeV4CalibrationCell> RunBatchGrid(
        DocumentRangeV4CalibrationAxes boundaryAxes,
        DocumentRangeV4GeneratedCalibrationSource referenceDense,
        DocumentRangeV4GeneratedCalibrationSource diagnosticDense)
    {
        var cells = new List<DocumentRangeV4CalibrationCell>();
        foreach (var batch in BatchGrid)
        {
            var axes = boundaryAxes with
            {
                WorkerBatchTargetBytes = batch.Bytes,
                WorkerBatchItemLimit = batch.Items
            };
            cells.Add(RunCell(referenceDense, axes, attemptsPerRoute: 3));
            cells.Add(RunCell(diagnosticDense, axes, attemptsPerRoute: 3));
        }
        return cells;
    }

    private DocumentRangeV4CalibrationCell RunCell(
        DocumentRangeV4GeneratedCalibrationSource source,
        DocumentRangeV4CalibrationAxes axes,
        int attemptsPerRoute)
    {
        var active = DocumentRangeV4CalibrationGeneratedData.CreateProbeProfile(axes);
        var setup = DocumentRangeV4CalibrationGeneratedData.CreatePlanningSetup(source, active);
        using var planningDeadline = CreatePlanningDeadline(active);
        var preliminary = DocumentRangeV4CalibrationGeneratedData.Plan(setup, planningDeadline.Token);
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
                    $"generated-calibration-{Interlocked.Increment(ref sessionOrdinal):D6}",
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

    private static TargetSelection SelectTarget(
        IReadOnlyList<DocumentRangeV4CalibrationCell> sizeGrid)
    {
        var candidates = new List<TargetCandidate>();
        var reasons = new List<string>();
        foreach (var group in sizeGrid.GroupBy(value => value.Axes.TargetRangeBytes))
        {
            var cells = group.OrderBy(value => value.Workload.SourceBytes).ToArray();
            TargetCandidate? accepted = null;
            foreach (var threshold in cells.Where(value => value.PlannedRangeCount >= 2))
            {
                var atAndAbove = cells.Where(value =>
                    value.Workload.SourceBytes >= threshold.Workload.SourceBytes).ToArray();
                if (threshold.WarmWallRatio is > 0 and <= 0.95 &&
                    atAndAbove.All(value => value.GateFailures.Count == 0 &&
                        value.PlannedRangeCount is >= 2 and <=
                            DocumentRangeV4ProfileCodec.StructuralLaneLimit &&
                        value.WarmWallRatio is > 0 and <= 1.00))
                {
                    var ratios = atAndAbove.Select(value => value.WarmWallRatio!.Value).ToArray();
                    accepted = new TargetCandidate(
                        group.Key,
                        threshold.Workload.SourceBytes,
                        GeometricMean(ratios),
                        atAndAbove.Average(value => value.PlannedRangeCount),
                        atAndAbove.SelectMany(value => value.V4Attempts)
                            .Max(value => value.Process.PeakWorkingSetBytes),
                        atAndAbove.SelectMany(value => value.V4Attempts)
                            .Average(value => value.LogicalSourceReadAmplification));
                    break;
                }
            }
            if (accepted != null)
            {
                candidates.Add(accepted);
            }
            else
            {
                reasons.Add($"target_{group.Key}_has_no_stable_generated_crossover");
            }
        }
        if (candidates.Count == 0)
        {
            return new TargetSelection(null, null, reasons);
        }
        var bestRatio = candidates.Min(value => value.GeometricMeanWarmRatio);
        var nearBest = candidates.Where(value =>
                value.GeometricMeanWarmRatio <= bestRatio * 1.02)
            .OrderBy(value => value.AverageRangeCount)
            .ThenBy(value => value.PeakWorkingSetBytes)
            .ThenBy(value => value.LogicalReadAmplification)
            .ThenBy(value => value.TargetRangeBytes)
            .First();
        reasons.Add(
            $"selected_target_{nearBest.TargetRangeBytes}_threshold_{nearBest.ActivationThresholdBytes}");
        return new TargetSelection(
            nearBest.TargetRangeBytes,
            nearBest.ActivationThresholdBytes,
            reasons);
    }

    private static (long Bytes, int Items)? SelectBatch(
        IReadOnlyList<DocumentRangeV4CalibrationCell> cells)
    {
        var candidates = cells
            .GroupBy(value => (
                value.Axes.WorkerBatchTargetBytes,
                value.Axes.WorkerBatchItemLimit))
            .Where(value => value.Count() == 2 &&
                value.All(cell => cell.GateFailures.Count == 0))
            .Select(value => new
            {
                value.Key.WorkerBatchTargetBytes,
                value.Key.WorkerBatchItemLimit,
                PeakAllocated = value.SelectMany(cell => cell.V4Attempts)
                    .Max(attempt => attempt.Process.ManagedAllocatedBytes),
                PeakWorkingSet = value.SelectMany(cell => cell.V4Attempts)
                    .Max(attempt => attempt.Process.PeakWorkingSetBytes)
            })
            .OrderBy(value => value.PeakAllocated)
            .ThenBy(value => value.PeakWorkingSet)
            .ThenBy(value => value.WorkerBatchTargetBytes)
            .FirstOrDefault();
        return candidates == null
            ? null
            : (candidates.WorkerBatchTargetBytes, candidates.WorkerBatchItemLimit);
    }

    private static DocumentRangeV4ProfileProposal BuildProposal(
        TargetSelection selection,
        long? activationThreshold,
        DocumentRangeV4CalibrationAxes? axes,
        IReadOnlyList<DocumentRangeV4CalibrationCell> sizeGrid,
        IReadOnlyList<DocumentRangeV4CalibrationCell> specializedCells,
        IReadOnlyList<string> reasons)
    {
        if (selection.TargetRangeBytes == null || activationThreshold == null || axes == null)
        {
            return new DocumentRangeV4ProfileProposal(
                DocumentRangeV4CalibrationCodes.DeferNoCrossover,
                null,
                null,
                null,
                null,
                null,
                null,
                reasons);
        }
        var selectedCells = sizeGrid.Where(value =>
                value.Axes.TargetRangeBytes == axes.TargetRangeBytes &&
                value.Workload.SourceBytes >= activationThreshold.Value)
            .Concat(specializedCells.Where(value =>
                value.Axes == axes))
            .ToArray();
        if (selectedCells.Length == 0 || selectedCells.Any(value => value.GateFailures.Count != 0))
        {
            return new DocumentRangeV4ProfileProposal(
                "defer_selected_profile_has_generated_gate_failure",
                activationThreshold,
                axes,
                null,
                null,
                null,
                null,
                reasons.Concat(new[] { "selected_profile_gate_failure" }).ToArray());
        }
        var attempts = selectedCells.SelectMany(value => value.V4Attempts)
            .Where(value => value.Success)
            .ToArray();
        var maximumWorker = attempts.Max(value =>
            value.Phases.MaximumWorkerThreadAllocatedBytes);
        var maximumIntegrity = attempts.Max(value =>
            value.Phases.IntegrityThreadAllocatedBytes);
        var maximumReduction = attempts.Max(value =>
            value.Phases.ReductionThreadAllocatedBytes);
        var maximumResidual = attempts.Max(value => Math.Max(
            0,
            value.Process.ManagedAllocatedBytes -
                value.Phases.TotalWorkerThreadAllocatedBytes -
                value.Phases.IntegrityThreadAllocatedBytes -
                value.Phases.ReductionThreadAllocatedBytes));
        var perLane = RoundUp(
            Math.Max(
                checked(maximumWorker * 2),
                checked(64 * Kibibyte + axes.WorkerBatchTargetBytes)),
            Mebibyte);
        var integrity = RoundUp(Math.Max(Mebibyte, checked(maximumIntegrity * 2)), Mebibyte);
        var reduction = RoundUp(Math.Max(Mebibyte, checked(maximumReduction * 2)), Mebibyte);
        var coordinator = RoundUp(Math.Max(Mebibyte, checked(maximumResidual * 2)), Mebibyte);
        var maximumWorkingSet = attempts.Max(value => value.Process.PeakWorkingSetBytes);
        var maximumProcessWorkingSet = RoundUp(
            checked(maximumWorkingSet +
                perLane * DocumentRangeV4ProfileCodec.StructuralLaneLimit +
                coordinator + integrity + reduction),
            64 * Mebibyte);
        var maximumSpill = attempts.Max(value => value.SpillWriteBytes);
        var sessionSpill = RoundUp(
            Math.Max(axes.WorkerBatchTargetBytes, checked(maximumSpill * 2)),
            16 * Mebibyte);
        var maximumFirstTouch = attempts
            .Where(value => string.Equals(
                value.CacheClass,
                "first_touch",
                StringComparison.Ordinal))
            .Max(value => value.Process.WallMicroseconds);
        var firstTouchDeadlineMilliseconds = checked(
            (checked(maximumFirstTouch * 4) + 999) / 1000);
        var deadline = Math.Max(
            30_000,
            RoundUp(firstTouchDeadlineMilliseconds, 5_000));
        var formula = new DocumentRangeV4ResourceFormulaReceipt(
            maximumWorker,
            maximumIntegrity,
            maximumReduction,
            maximumResidual,
            maximumWorkingSet,
            maximumSpill,
            maximumFirstTouch,
            perLane,
            coordinator,
            integrity,
            reduction,
            maximumProcessWorkingSet,
            sessionSpill,
            deadline);
        var candidate = new DocumentRangeV4ProfileCandidate(
            DocumentRangeV4ProfileCodec.ProfileSchema,
            DocumentRangeV4ProfileCodec.ContractIdentity,
            "generated-scene-profile-review-v1",
            ProfileVersion: 1,
            Enabled: true,
            axes.TargetRangeBytes,
            axes.BoundarySearchBeforeBytes,
            axes.BoundarySearchAfterBytes,
            axes.SmallTailBytes,
            axes.MaximumMergedRangeBytes,
            deadline,
            maximumProcessWorkingSet,
            sessionSpill,
            axes.WorkerBatchTargetBytes,
            axes.WorkerBatchItemLimit,
            perLane,
            coordinator,
            integrity,
            reduction,
            new[]
            {
                new DocumentRangeV4ProviderProfile(
                    DocumentRangeV4ProviderKinds.Scene,
                    Enabled: true,
                    activationThreshold.Value)
            });
        var validated = DocumentRangeV4ProfileCodec.Validate(candidate);
        return new DocumentRangeV4ProfileProposal(
            DocumentRangeV4CalibrationCodes.ReadyForProfileReview,
            activationThreshold,
            axes,
            formula,
            validated.Profile,
            validated.ConfigurationHash,
            validated.CanonicalJson,
            reasons);
    }

    private static IReadOnlyList<string> BuildGlobalGateFailures(
        DocumentRangeV4FaultMatrixReceipt faults,
        TargetSelection selection,
        DocumentRangeV4CalibrationAxes? selectedAxes,
        IReadOnlyList<DocumentRangeV4CalibrationCell> sizeGrid,
        IReadOnlyList<DocumentRangeV4CalibrationCell> specializedCells)
    {
        var failures = new List<string>();
        AddFailure(failures, faults.PassedCount != faults.CaseCount, "fault_matrix");
        AddFailure(failures, !faults.Capacity32Passed, "capacity_32");
        AddFailure(failures, !faults.Capacity33Passed, "capacity_33");
        AddFailure(failures, !faults.SessionCompetitionPassed, "session_competition");
        if (selection.TargetRangeBytes != null && selection.ActivationThresholdBytes != null)
        {
            var selectedSizeCells = sizeGrid.Where(value =>
                value.Axes.TargetRangeBytes == selection.TargetRangeBytes.Value &&
                value.Workload.SourceBytes >= selection.ActivationThresholdBytes.Value);
            foreach (var cell in selectedSizeCells.Where(value => value.GateFailures.Count != 0))
            {
                failures.Add($"size:{cell.Workload.VariantId}:{string.Join(',', cell.GateFailures)}");
            }
        }
        if (selectedAxes != null)
        {
            foreach (var cell in specializedCells.Where(value =>
                    value.Axes == selectedAxes && value.GateFailures.Count != 0))
            {
                failures.Add(
                    $"specialized:{cell.Workload.VariantId}:" +
                    string.Join(',', cell.GateFailures));
            }
        }
        return failures;
    }

    private static IReadOnlyList<DocumentRangeV4CalibrationWorkload> CreateWorkloads()
    {
        var workloads = new[]
        {
            Workload("size_uniform", "size_uniform_2m", 2 * Mebibyte,
                new[] { 64 * (int)Kibibyte }, 1, 0, sizeGrid: true),
            Workload("size_uniform", "size_uniform_4m", 4 * Mebibyte,
                new[] { 64 * (int)Kibibyte }, 1, 0, sizeGrid: true),
            Workload("size_uniform", "size_uniform_8m", 8 * Mebibyte,
                new[] { 64 * (int)Kibibyte }, 1, 0, sizeGrid: true),
            Workload("size_uniform", "size_uniform_16m", 16 * Mebibyte,
                new[] { 64 * (int)Kibibyte }, 1, 0, sizeGrid: true),
            Workload("document_dense", "document_dense", 8 * Mebibyte,
                new[] { 4 * (int)Kibibyte }, 1, 0),
            Workload("document_sparse", "document_sparse", 8 * Mebibyte,
                new[] { 256 * (int)Kibibyte, 768 * (int)Kibibyte }, 1, 0),
            Workload("reference_dense", "reference_dense", 8 * Mebibyte,
                new[] { 64 * (int)Kibibyte }, 8, 0),
            Workload("diagnostic_dense", "diagnostic_dense", 8 * Mebibyte,
                new[] { 64 * (int)Kibibyte }, 1, 8),
            Workload("alternating_documents", "alternating_documents", 12 * Mebibyte,
                new[]
                {
                    16 * (int)Kibibyte,
                    96 * (int)Kibibyte,
                    512 * (int)Kibibyte,
                    1024 * (int)Kibibyte
                },
                2,
                2),
            Workload("short_tail", "short_tail", 9 * Mebibyte + 256 * Kibibyte,
                new[] { 64 * (int)Kibibyte }, 1, 0),
            Workload("worker_skew", "worker_skew", 8 * Mebibyte,
                new[] { 64 * (int)Kibibyte }, 1, 0, workerSkewMilliseconds: 5)
        };
        return workloads.Select((value, index) => value with
        {
            BaselineFirst = index % 2 == 0
        }).ToArray();
    }

    private static DocumentRangeV4CalibrationWorkload Workload(
        string workloadId,
        string variantId,
        long sourceBytes,
        IReadOnlyList<int> documentTargetBytes,
        int externalReferences,
        int diagnostics,
        bool sizeGrid = false,
        int workerSkewMilliseconds = 0)
    {
        return new DocumentRangeV4CalibrationWorkload(
            workloadId,
            variantId,
            sourceBytes,
            documentTargetBytes,
            externalReferences,
            diagnostics,
            workerSkewMilliseconds,
            sizeGrid,
            Specialized: !sizeGrid,
            BaselineFirst: false);
    }

    private static IReadOnlyList<DocumentRangeV4GeneratedCalibrationSource> SpecializedSources(
        IReadOnlyDictionary<string, DocumentRangeV4GeneratedCalibrationSource> sources)
    {
        return sources.Values.Where(value => value.Workload.Specialized)
            .OrderBy(value => value.Workload.VariantId, StringComparer.Ordinal)
            .ToArray();
    }

    private static DocumentRangeV4CalibrationAxes DefaultAxes(long targetRangeBytes)
    {
        var boundary = Math.Min(512 * Kibibyte, targetRangeBytes / 2);
        var tail = Math.Min(512 * Kibibyte, targetRangeBytes);
        return new DocumentRangeV4CalibrationAxes(
            targetRangeBytes,
            boundary,
            boundary,
            tail,
            checked(targetRangeBytes + tail),
            64 * Kibibyte,
            1024);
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

    private static double GeometricMean(IReadOnlyList<double> values)
    {
        return Math.Exp(values.Average(Math.Log));
    }

    private static long RoundUp(long value, long quantum)
    {
        if (value <= 0 || quantum <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }
        return checked(((value + quantum - 1) / quantum) * quantum);
    }

    private static void AddFailure(List<string> values, bool condition, string value)
    {
        if (condition)
        {
            values.Add(value);
        }
    }

    private static bool FaultMatrixPassed(DocumentRangeV4FaultMatrixReceipt faults)
    {
        return faults.PassedCount == faults.CaseCount &&
            faults.Capacity32Passed &&
            faults.Capacity33Passed &&
            faults.SessionCompetitionPassed;
    }

    private static CancellationTokenSource CreatePlanningDeadline(
        DocumentRangeV4ActiveProfile activeProfile)
    {
        return new CancellationTokenSource(TimeSpan.FromMilliseconds(
            activeProfile.Profile.DeadlineMilliseconds));
    }

    private static DocumentRangeV4CalibrationEnvironment CaptureEnvironment(string projectRoot)
    {
        var root = Path.GetPathRoot(Path.GetFullPath(projectRoot)) ?? throw new IOException(
            "The output project has no rooted volume.");
        return new DocumentRangeV4CalibrationEnvironment(
            RuntimeInformation.OSDescription,
            RuntimeInformation.ProcessArchitecture.ToString(),
            RuntimeInformation.FrameworkDescription,
            Environment.ProcessorCount,
            GC.GetGCMemoryInfo().TotalAvailableMemoryBytes,
            new DriveInfo(root).AvailableFreeSpace,
            "first_touch is ordered evidence only; the harness does not purge the OS file cache",
            "LOH values are post-attempt GC snapshots and may miss transient peaks",
            "process I/O is nullable when the operating system counter is unavailable");
    }

    private sealed record TargetSelection(
        long? TargetRangeBytes,
        long? ActivationThresholdBytes,
        IReadOnlyList<string> Reasons);

    private sealed record TargetCandidate(
        long TargetRangeBytes,
        long ActivationThresholdBytes,
        double GeometricMeanWarmRatio,
        double AverageRangeCount,
        long PeakWorkingSetBytes,
        double LogicalReadAmplification);
}
