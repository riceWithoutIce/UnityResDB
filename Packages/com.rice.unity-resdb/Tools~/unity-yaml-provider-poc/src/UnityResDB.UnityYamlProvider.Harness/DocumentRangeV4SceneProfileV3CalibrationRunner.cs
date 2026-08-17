using System.Runtime.InteropServices;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4SceneProfileV3CalibrationRunner
{
    public const string Mode =
        "document-range-v4-scene-profile-v3-generated-calibration";
    internal const string SuiteRevision =
        "unity-yaml-document-range-v4-scene-profile-v3-calibration-slice-3";
    internal const string ReportSchema =
        "unity-yaml-document-range-v4-scene-profile-v3-calibration-report-v2";
    private const long Kibibyte = 1024;
    private const long Mebibyte = 1024 * 1024;
    private const long Gibibyte = 1024 * Mebibyte;
    private const long ExecutionSpillReservationBytes = 8 * Gibibyte;
    private const long FixedStorageHeadroomBytes = 8 * Gibibyte;
    private const long EngineMaximumDeadlineMilliseconds = 600_000;
    private const int RequiredFaultCaseCount = 88;

    private readonly List<DocumentRangeV4SceneProfileV3PlanningCell> planningCells =
        new();
    private readonly List<DocumentRangeV4GeneratedSourceReleaseReceipt> sourceReleases =
        new();
    private readonly List<DocumentRangeV4SceneProfileV3ExecutionStageReceipt> stages =
        new();
    private readonly List<DocumentRangeV4SceneProfileV3SpillCellReceipt> spillCells =
        new();
    private readonly List<DocumentRangeV4SceneProfileV3SpillCapacityReceipt>
        spillCapacityReceipts = new();
    private readonly List<string> globalGateFailures = new();
    private string outputProjectRoot = string.Empty;
    private string corpusRoot = string.Empty;
    private DocumentRangeV4CalibrationExecutor executor = null!;
    private DocumentRangeV4SceneProfileV3StorageGuard storage = null!;
    private bool faultCorpusReleased = true;

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        outputProjectRoot = options.ProjectRoot;
        corpusRoot = options.CreateDocumentRangeV4SceneProfileV3CalibrationCorpusRunRoot();
        var reportRoot =
            options.CreateDocumentRangeV4SceneProfileV3CalibrationReportRunRoot();
        executor = new DocumentRangeV4CalibrationExecutor(
            outputProjectRoot,
            "generated-scene-profile-v3-calibration");
        storage = new DocumentRangeV4SceneProfileV3StorageGuard(
            Path.Combine(outputProjectRoot, "Library", "ResDB"),
            ExecutionSpillReservationBytes,
            FixedStorageHeadroomBytes);

        var runStatus = "completed";
        string? decision = null;
        string? errorCode = null;
        string? errorMessage = null;
        DocumentRangeV4FaultMatrixReceipt? faultMatrix = null;
        var proposal = EmptyProposal("not_reached", Array.Empty<string>());
        try
        {
            RequireFrozenEngineBoundary();
            storage.Reserve(
                "initial_preflight",
                "maximum_generated_source",
                MaximumGeneratedSourceBytes());

            RunPlanningReview();
            if (planningCells.Any(value => !value.Passed))
            {
                globalGateFailures.Add("fixed_candidate_planning_review");
            }

            faultMatrix = RunFaultMatrix();
            if (!FaultMatrixPassed(faultMatrix))
            {
                globalGateFailures.Add("fault_matrix");
            }

            if (globalGateFailures.Count == 0)
            {
                RunSpillMatrix();
                if (spillCells.Count !=
                        DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixCases.Count ||
                    spillCells.Any(value => !value.Passed) ||
                    spillCapacityReceipts.Count !=
                        DocumentRangeV4SceneProfileV3ReplacementMatrix.RequiredLaneCounts.Count ||
                    spillCapacityReceipts.Any(value => !value.Passed))
                {
                    globalGateFailures.Add("formal_spill_matrix");
                }
            }

            if (globalGateFailures.Count == 0)
            {
                foreach (var definition in
                    DocumentRangeV4SceneProfileV3ReplacementMatrix.ExecutionStages)
                {
                    var stage = RunExecutionStage(definition);
                    if (!stage.Passed)
                    {
                        globalGateFailures.Add("execution_stage_" + definition.StageId);
                        break;
                    }
                }
            }

            if (globalGateFailures.Count == 0 &&
                stages.Count ==
                    DocumentRangeV4SceneProfileV3ReplacementMatrix.ExecutionStages.Count)
            {
                var selectedCells = stages.SelectMany(value => value.Cells)
                    .Concat(spillCells.Select(value => value.Cell))
                    .ToArray();
                var reasons = new[]
                {
                    "fixed_reviewed_candidate_axes",
                    "formal_generated_matrix_passed",
                    "selected_activation_threshold_" +
                        DocumentRangeV4SceneProfileV3ReplacementMatrix
                            .CandidateActivationThresholdBytes
                };
                proposal = DocumentRangeV4CalibrationProposalFactory.BuildReplacement(
                    DocumentRangeV4SceneProfileV3CalibrationCodes.ReadyForReview,
                    DocumentRangeV4SceneProfileV3CalibrationCodes.RejectCalibration,
                    DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileId,
                    DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileVersion,
                    DocumentRangeV4SceneProfileV3ReplacementMatrix
                        .CandidateActivationThresholdBytes,
                    DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateAxes,
                    DocumentRangeV4SceneProfileV3ReplacementMatrix.FormulaInputs,
                    selectedCells,
                    reasons);
                if (proposal.Candidate == null || proposal.CanonicalJson == null)
                {
                    globalGateFailures.Add("replacement_profile_proposal");
                }
            }

            decision = globalGateFailures.Count == 0
                ? DocumentRangeV4SceneProfileV3CalibrationCodes.ReadyForReview
                : DocumentRangeV4SceneProfileV3CalibrationCodes.RejectCalibration;
            if (globalGateFailures.Count != 0)
            {
                proposal = EmptyProposal(decision, globalGateFailures);
            }
        }
        catch (DocumentRangeV4SceneProfileV3StorageBlockedException exception)
        {
            runStatus = "blocked";
            decision = null;
            errorCode = DocumentRangeV4SceneProfileV3CalibrationCodes.StorageBlocked;
            errorMessage = Sanitize(exception.Message);
            proposal = EmptyProposal(errorCode, new[] { errorCode });
        }
        catch (Exception exception)
        {
            runStatus = "failed";
            decision = DocumentRangeV4SceneProfileV3CalibrationCodes.RejectCalibration;
            errorCode = "generated_profile_v3_calibration_runner_failed";
            errorMessage = Sanitize(exception.Message);
            globalGateFailures.Add(errorCode);
            proposal = EmptyProposal(decision, globalGateFailures);
        }

        if (Directory.GetDirectories(corpusRoot).Length != 0)
        {
            globalGateFailures.Add("generated_corpus_not_empty");
        }
        if (sourceReleases.Any(value => !value.SourceUnchanged || !value.MetaUnchanged ||
                !value.DirectoryReleased || value.ErrorCode != null))
        {
            globalGateFailures.Add("generated_source_release");
        }
        if (globalGateFailures.Count != 0 && runStatus == "completed")
        {
            decision = DocumentRangeV4SceneProfileV3CalibrationCodes.RejectCalibration;
            proposal = EmptyProposal(decision, globalGateFailures);
        }

        var candidateEmitted = runStatus == "completed" &&
            decision == DocumentRangeV4SceneProfileV3CalibrationCodes.ReadyForReview &&
            proposal.Candidate is
            {
                ProfileId:
                    DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileId,
                ProfileVersion:
                    DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileVersion
            } &&
            proposal.CanonicalJson != null && globalGateFailures.Count == 0;
        var report = new DocumentRangeV4SceneProfileV3CalibrationReport(
            ReportSchema,
            SuiteRevision,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.ContractIdentity,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.MatrixIdentity,
            options.RunId,
            started,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ??
                "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ??
                "unknown",
            runStatus,
            decision,
            errorCode,
            errorMessage,
            RepresentativeSourceExecuted: false,
            UnityExecuted: false,
            candidateEmitted,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileId,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileVersion,
            DocumentRangeV4SceneProfileV3ReplacementMatrix
                .CandidateActivationThresholdBytes,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateAxes,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.FormulaInputs,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.WorkloadWarmWallRatioLimit,
            DocumentRangeV4SceneProfileV3ReplacementMatrix
                .StageGeometricMeanWarmWallRatioLimit,
            EngineMaximumDeadlineMilliseconds,
            MaximumGeneratedSourceBytes(),
            CaptureEnvironment(outputProjectRoot),
            storage.Receipts,
            sourceReleases.ToArray(),
            faultCorpusReleased,
            planningCells.ToArray(),
            faultMatrix,
            stages.ToArray(),
            spillCells.ToArray(),
            spillCapacityReceipts.ToArray(),
            proposal,
            globalGateFailures.Distinct(StringComparer.Ordinal).ToArray(),
            "This generated-only formal calibration creates one generic Unity YAML " +
            "source at a time below the selected output project's Library/ResDB. It " +
            "does not read Assets, Packages, a representative source, or a prior " +
            "acceptance manifest; start Unity; call AssetDatabase; activate a profile; " +
            "publish a generation; change project or user configuration; use network " +
            "access; or authorize representative-source execution.");
        DocumentRangeV4SceneProfileV3CalibrationReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range v4 Scene profile v3 planning cells: {planningCells.Count}");
        Console.WriteLine(
            $"Fault matrix: {faultMatrix?.PassedCount ?? 0}/{faultMatrix?.CaseCount ?? 0}");
        Console.WriteLine($"Spill density cells: {spillCells.Count}");
        Console.WriteLine($"Spill capacity cells: {spillCapacityReceipts.Count}");
        Console.WriteLine($"Execution stages: {stages.Count}");
        Console.WriteLine($"Status: {runStatus}");
        Console.WriteLine($"Decision: {decision ?? "not_reached"}");
        Console.WriteLine("Representative source executed: false");
        Console.WriteLine("Unity executed: false");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(
                reportRoot,
                DocumentRangeV4SceneProfileV3CalibrationReportWriter.JsonFileName)}");
        Console.WriteLine(
            $"Report Markdown: {Path.Combine(
                reportRoot,
                DocumentRangeV4SceneProfileV3CalibrationReportWriter.MarkdownFileName)}");
        return runStatus == "blocked"
            ? 2
            : decision == DocumentRangeV4SceneProfileV3CalibrationCodes.RejectCalibration ||
                runStatus == "failed"
                ? 1
                : 0;
    }

    private void RunPlanningReview()
    {
        foreach (var definition in
            DocumentRangeV4SceneProfileV3ReplacementMatrix.PlanningWorkloads)
        {
            var workload = new DocumentRangeV4CalibrationWorkload(
                definition.CoverageClass,
                "profile_v3_planning_" + definition.WorkloadId,
                definition.SourceBytes,
                definition.DocumentTargetBytes,
                ExternalReferencesPerDocument: 0,
                DiagnosticsPerDocument: 0,
                WorkerSkewMilliseconds: 0,
                SizeGrid: false,
                Specialized: true,
                BaselineFirst: true);
            WithGeneratedSource(
                "planning",
                workload,
                source =>
                {
                    planningCells.Add(RunPlanningCell(definition, source));
                    return true;
                });
        }
    }

    private static DocumentRangeV4SceneProfileV3PlanningCell RunPlanningCell(
        DocumentRangeV4SceneProfileV3PlanningWorkload definition,
        DocumentRangeV4GeneratedCalibrationSource source)
    {
        var axes = DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateAxes;
        var active = DocumentRangeV4CalibrationGeneratedData.CreateProbeProfile(
            axes,
            DocumentRangeV4SceneProfileV3ReplacementMatrix
                .CandidateActivationThresholdBytes,
            ExecutionSpillReservationBytes,
            EngineMaximumDeadlineMilliseconds,
            "generated-scene-profile-v3-planning-probe",
            DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileVersion);
        var setup = DocumentRangeV4CalibrationGeneratedData.CreatePlanningSetup(source, active);
        using var deadline = new CancellationTokenSource(
            TimeSpan.FromMilliseconds(EngineMaximumDeadlineMilliseconds));
        var result = DocumentRangeV4CalibrationGeneratedData.Plan(setup, deadline.Token);
        var receipt = result.Receipt;
        var rangeCount = result.Plan?.FinalRangeCount ?? 0;
        var decision = receipt.Success &&
            rangeCount > DocumentRangeV4ProfileCodec.StructuralLaneLimit
                ? DocumentRangeV4CapacityCodes.CapacityExceeded
                : receipt.Decision;
        var lifecyclePassed =
            receipt.ProbeBufferRentCount == receipt.ProbeBufferReturnCount &&
            receipt.SourceCopyCount == 0 && receipt.YamlFragmentCount == 0 &&
            receipt.WorkerStartCount == 0 && receipt.ParserStartCount == 0 &&
            receipt.FallbackCount == 0;
        var candidateCompatible = definition.ExpectedToHaveCandidate
            ? receipt.Success && result.Plan != null && rangeCount is >= 2 and <=
                DocumentRangeV4ProfileCodec.StructuralLaneLimit
            : !receipt.Success && result.Plan == null &&
                receipt.ErrorCode == DocumentRangeV4PlanningCodes.PlanFailed;
        return new DocumentRangeV4SceneProfileV3PlanningCell(
            definition.WorkloadId,
            definition.CoverageClass,
            definition.SourceBytes,
            source.SourceSha256,
            axes,
            definition.ExpectedToHaveCandidate,
            candidateCompatible && lifecyclePassed,
            decision,
            receipt.Success &&
                rangeCount > DocumentRangeV4ProfileCodec.StructuralLaneLimit
                    ? DocumentRangeV4CapacityCodes.CapacityExceeded
                    : receipt.ErrorCode,
            receipt.ErrorMessage,
            receipt.PlanningRangeEstimate,
            rangeCount,
            receipt.LogicalProbeBytes,
            receipt.UniqueProbeBytes,
            receipt.MaximumSingleProbeBytes,
            result.Plan?.PlanIdentity,
            receipt.BoundaryProbes,
            receipt.Ranges,
            receipt.ProbeBufferRentCount,
            receipt.ProbeBufferReturnCount,
            receipt.SourceCopyCount,
            receipt.YamlFragmentCount,
            receipt.WorkerStartCount,
            receipt.ParserStartCount,
            receipt.FallbackCount);
    }

    private DocumentRangeV4FaultMatrixReceipt RunFaultMatrix()
    {
        storage.Reserve("fault_matrix", "bounded_fault_matrix", 256 * Kibibyte);
        var faultRoot = Path.Combine(corpusRoot, "profile_v3_fault_matrix");
        if (Directory.Exists(faultRoot) || File.Exists(faultRoot))
        {
            throw new InvalidOperationException(
                "The profile v3 fault matrix cannot replace an existing path.");
        }
        Directory.CreateDirectory(faultRoot);
        faultCorpusReleased = false;
        Exception? bodyFailure = null;
        try
        {
            Console.WriteLine("Running profile v3 bounded fault matrix.");
            return new DocumentRangeV4CalibrationFaultMatrixRunner(
                outputProjectRoot,
                faultRoot).Run();
        }
        catch (Exception exception)
        {
            bodyFailure = exception;
            throw;
        }
        finally
        {
            try
            {
                DocumentRangeV4GeneratedSourceLease.DeleteOwnedDirectory(
                    corpusRoot,
                    faultRoot);
                faultCorpusReleased = !Directory.Exists(faultRoot);
            }
            catch (Exception cleanupException)
            {
                if (bodyFailure != null)
                {
                    throw new AggregateException(bodyFailure, cleanupException);
                }
                throw;
            }
        }
    }

    private void RunSpillMatrix()
    {
        foreach (var definition in
            DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixCases)
        {
            var workload = CreateSpillWorkload(definition);
            WithGeneratedSource(
                "spill_matrix",
                workload,
                source =>
                {
                    var cell = executor.RunCell(
                        source,
                        DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixAxes,
                        attemptsPerRoute: 1,
                        ExecutionProfile(
                            activationThresholdBytes: 1,
                            ExecutionSpillReservationBytes));
                    var failures = ValidateSpillCell(definition, source, cell);
                    var retainedCell = cell with
                    {
                        GateFailures = failures
                    };
                    spillCells.Add(new DocumentRangeV4SceneProfileV3SpillCellReceipt(
                        definition,
                        source.SourceLength,
                        source.ExpectedFactCount,
                        source.ExpectedDiagnosticCount,
                        failures.Count == 0,
                        retainedCell,
                        failures));
                    return true;
                });
        }
        foreach (var laneCount in
            DocumentRangeV4SceneProfileV3ReplacementMatrix.RequiredLaneCounts)
        {
            var workload = CreateSpillCapacityWorkload(laneCount);
            WithGeneratedSource(
                "spill_capacity",
                workload,
                source =>
                {
                    spillCapacityReceipts.Add(RunSpillCapacityBoundary(
                        laneCount,
                        source));
                    return true;
                });
        }
    }

    private DocumentRangeV4SceneProfileV3SpillCapacityReceipt
        RunSpillCapacityBoundary(
            int laneCount,
            DocumentRangeV4GeneratedCalibrationSource source)
    {
        var observedCell = executor.RunCell(
            source,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixAxes,
            attemptsPerRoute: 1,
            ExecutionProfile(
                activationThresholdBytes: 1,
                ExecutionSpillReservationBytes));
        var observedAttempt = observedCell.V4Attempts.Single();
        if (observedCell.GateFailures.Count != 0 ||
            observedAttempt.FinalRangeCount != laneCount ||
            !LaneSpillsAreComplete(observedAttempt))
        {
            throw new InvalidOperationException(
                "The capacity-boundary observation did not produce complete lanes.");
        }
        var exactBytes = MinimumSessionSpill(observedAttempt.LaneSpillReceipts);
        var oneByteOverBytes = checked(exactBytes - 1);
        if (oneByteOverBytes <
            DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixAxes
                .WorkerBatchTargetBytes)
        {
            throw new InvalidOperationException(
                "The one-byte capacity boundary is outside the valid profile domain.");
        }
        var exactCell = executor.RunCell(
            source,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixAxes,
            attemptsPerRoute: 1,
            ExecutionProfile(activationThresholdBytes: 1, exactBytes));
        var oneByteOverCell = executor.RunCell(
            source,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixAxes,
            attemptsPerRoute: 1,
            ExecutionProfile(activationThresholdBytes: 1, oneByteOverBytes));
        var exact = exactCell.V4Attempts.Single();
        var oneByteOver = oneByteOverCell.V4Attempts.Single();
        var failures = new List<string>();
        AddFailure(failures, exactCell.GateFailures.Count != 0 || !exact.Success,
            "exact_limit_failed");
        AddFailure(failures,
            oneByteOver.Success ||
            !string.Equals(
                oneByteOver.ErrorCode,
                DocumentRangeV4CapacityCodes.SpillCapacityExceeded,
                StringComparison.Ordinal),
            "one_byte_over_error_origin");
        AddFailure(failures,
            oneByteOver.Semantics.FactCount != 0 ||
            oneByteOver.Semantics.DiagnosticCount != 0,
            "one_byte_over_partial_commit");
        AddFailure(failures,
            !oneByteOver.TerminalOwnershipBalanced ||
            !oneByteOver.NoSharedDataPathWait ||
            !oneByteOver.SourceUnchanged || !oneByteOver.MetaUnchanged,
            "one_byte_over_cleanup");
        AddFailure(failures,
            oneByteOver.FinalRangeCount != laneCount ||
            oneByteOver.LaneSpillReceipts.Count != laneCount ||
            !oneByteOver.LaneSpillReceipts.Any(value =>
                value.FailedReservationCount > 0 && value.Exhausted) ||
            oneByteOver.LaneSpillReceipts.Sum(value => value.WrittenBytes) !=
                oneByteOver.SpillWriteBytes,
            "one_byte_over_lane_receipts");
        return new DocumentRangeV4SceneProfileV3SpillCapacityReceipt(
            laneCount,
            exactBytes,
            oneByteOverBytes,
            failures.Count == 0,
            exact,
            oneByteOver,
            failures.Distinct(StringComparer.Ordinal).ToArray());
    }

    private DocumentRangeV4SceneProfileV3ExecutionStageReceipt RunExecutionStage(
        DocumentRangeV4SceneProfileV3ExecutionStage definition)
    {
        Console.WriteLine($"Running {definition.StageId}.");
        var cells = new List<DocumentRangeV4CalibrationCell>();
        foreach (var workload in CreateStageWorkloads(definition))
        {
            WithGeneratedSource(
                definition.StageId,
                workload,
                source =>
                {
                    var cell = executor.RunCell(
                        source,
                        DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateAxes,
                        definition.AttemptsPerRoute,
                        ExecutionProfile(
                            DocumentRangeV4SceneProfileV3ReplacementMatrix
                                .CandidateActivationThresholdBytes,
                            ExecutionSpillReservationBytes));
                    cells.Add(ApplyStageCellGates(cell, definition.AttemptsPerRoute));
                    return true;
                });
        }

        var failures = cells.SelectMany(value => value.GateFailures.Select(failure =>
                $"{value.Workload.VariantId}:{failure}"))
            .ToList();
        AddFailure(failures, cells.Count != 2, "stage_workload_count");
        var performance = EvaluateStagePerformance(cells);
        failures.AddRange(performance.GateFailures);
        var receipt = new DocumentRangeV4SceneProfileV3ExecutionStageReceipt(
            definition.StageId,
            definition.SourceBytes,
            definition.AttemptsPerRoute,
            definition.RequiredStageId,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.WorkloadWarmWallRatioLimit,
            DocumentRangeV4SceneProfileV3ReplacementMatrix
                .StageGeometricMeanWarmWallRatioLimit,
            performance.MaximumWarmWallRatio,
            performance.GeometricMeanWarmWallRatio,
            failures.Count == 0,
            cells,
            failures.Distinct(StringComparer.Ordinal).ToArray());
        stages.Add(receipt);
        Console.WriteLine(
            $"Completed {definition.StageId}: {(receipt.Passed ? "pass" : "fail")}, " +
            $"warm ratio {performance.GeometricMeanWarmWallRatio?.ToString("F3") ?? "n/a"}.");
        return receipt;
    }

    internal static (
        double? MaximumWarmWallRatio,
        double? GeometricMeanWarmWallRatio,
        IReadOnlyList<string> GateFailures) EvaluateStagePerformance(
            IReadOnlyList<DocumentRangeV4CalibrationCell> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        var failures = new List<string>();
        var ratios = new List<double>(cells.Count);
        foreach (var cell in cells)
        {
            if (cell.WarmWallRatio is not { } ratio ||
                !double.IsFinite(ratio) || ratio <= 0)
            {
                continue;
            }

            ratios.Add(ratio);
            AddFailure(
                failures,
                ratio > DocumentRangeV4SceneProfileV3ReplacementMatrix
                    .WorkloadWarmWallRatioLimit,
                $"{cell.Workload.VariantId}:workload_performance_regression");
        }

        AddFailure(failures, ratios.Count != cells.Count, "stage_warm_ratio_coverage");
        double? geometricMean = ratios.Count == cells.Count && ratios.Count > 0
            ? GeometricMean(ratios)
            : null;
        AddFailure(
            failures,
            geometricMean is not > 0 || !double.IsFinite(geometricMean.Value) ||
                geometricMean > DocumentRangeV4SceneProfileV3ReplacementMatrix
                    .StageGeometricMeanWarmWallRatioLimit,
            "stage_geometric_mean_performance_regression");
        return (
            ratios.Count == 0 ? null : ratios.Max(),
            geometricMean,
            failures.Distinct(StringComparer.Ordinal).ToArray());
    }

    private static IReadOnlyList<string> ValidateSpillCell(
        DocumentRangeV4SceneProfileV3SpillMatrixCase definition,
        DocumentRangeV4GeneratedCalibrationSource source,
        DocumentRangeV4CalibrationCell cell)
    {
        var failures = new List<string>(cell.GateFailures);
        AddFailure(failures,
            cell.PlannedRangeCount != definition.ExpectedLaneCount,
            "spill_lane_count");
        AddFailure(failures,
            cell.BaselineAttempts.Count != 1 || cell.V4Attempts.Count != 1,
            "spill_attempt_count");
        var attempt = cell.V4Attempts.Single();
        AddFailure(failures,
            attempt.Semantics.FactCount != source.ExpectedFactCount ||
            attempt.Semantics.DiagnosticCount != source.ExpectedDiagnosticCount,
            "spill_exact_oracle");
        AddFailure(failures, !LaneSpillsAreComplete(attempt),
            "spill_lane_receipts");
        if (definition.HotLaneIndex is { } hotLane)
        {
            var hot = attempt.LaneSpillReceipts.SingleOrDefault(value =>
                value.WorkerIndex == hotLane);
            var sparse = attempt.LaneSpillReceipts.Where(value =>
                    value.WorkerIndex != hotLane)
                .ToArray();
            AddFailure(failures,
                hot == null || hot.WrittenItemCount == 0 ||
                sparse.Any(value => value.WrittenItemCount >= hot.WrittenItemCount),
                "spill_hot_lane_not_unique");
            if (definition.BaseExternalReferencesPerDocument == 0 &&
                definition.BaseDiagnosticsPerDocument == 0)
            {
                AddFailure(failures,
                    sparse.Any(value => value.WrittenItemCount != 0 ||
                        value.WrittenBytes != 0),
                    "spill_density_escaped_hot_lane");
            }
        }
        return failures.Distinct(StringComparer.Ordinal).ToArray();
    }

    private static DocumentRangeV4CalibrationCell ApplyStageCellGates(
        DocumentRangeV4CalibrationCell cell,
        int attemptsPerRoute)
    {
        var failures = new List<string>(cell.GateFailures);
        AddFailure(failures,
            cell.PlannedRangeCount is < 2 or >
                DocumentRangeV4ProfileCodec.StructuralLaneLimit,
            "final_range_count");
        AddFailure(failures,
            cell.BaselineAttempts.Count != attemptsPerRoute ||
            cell.V4Attempts.Count != attemptsPerRoute,
            "attempt_count");
        var attempts = cell.BaselineAttempts.Concat(cell.V4Attempts).ToArray();
        AddFailure(failures,
            attempts.Count(value => string.Equals(
                value.CacheClass,
                "first_touch",
                StringComparison.Ordinal)) != 2 ||
            attempts.Count(value => string.Equals(
                value.CacheClass,
                "warm",
                StringComparison.Ordinal)) != 4,
            "cache_class_attempts");
        AddFailure(failures,
            attempts.Any(value =>
                value.CompleteFileDeadlineMilliseconds !=
                    EngineMaximumDeadlineMilliseconds),
            "execution_deadline_boundary");
        AddFailure(
            failures,
            cell.WarmWallRatio is not { } ratio || !double.IsFinite(ratio) || ratio <= 0,
            "warm_ratio_missing");
        return cell with
        {
            GateFailures = failures.Distinct(StringComparer.Ordinal).ToArray()
        };
    }

    private static bool LaneSpillsAreComplete(DocumentRangeV4CalibrationAttempt attempt)
    {
        if (!attempt.Success ||
            attempt.LaneSpillReceipts.Count != attempt.FinalRangeCount)
        {
            return false;
        }
        var written = 0L;
        for (var index = 0; index < attempt.LaneSpillReceipts.Count; index++)
        {
            var lane = attempt.LaneSpillReceipts[index];
            if (lane.WorkerIndex != index || lane.BudgetBytes <= 0 ||
                lane.AttemptedReservationBytes < 0 || lane.ReservedBytes < 0 ||
                lane.WrittenBytes < 0 || lane.AttemptedItemCount < 0 ||
                lane.ReservedItemCount < 0 || lane.WrittenItemCount < 0 ||
                lane.FailedReservationCount != 0 || lane.Exhausted ||
                lane.AttemptedReservationBytes != lane.ReservedBytes ||
                lane.ReservedBytes != lane.WrittenBytes ||
                lane.AttemptedItemCount != lane.ReservedItemCount ||
                lane.ReservedItemCount != lane.WrittenItemCount)
            {
                return false;
            }
            written = checked(written + lane.WrittenBytes);
        }
        return written == attempt.SpillWriteBytes;
    }

    internal static long MinimumSessionSpill(
        IReadOnlyList<DocumentRangeV4CalibrationLaneSpillReceipt> lanes)
    {
        if (lanes.Count == 0 || lanes.Any(value => value.WrittenBytes <= 0))
        {
            throw new InvalidOperationException(
                "A balanced spill boundary requires positive lane observations.");
        }
        var high = checked(lanes.Max(value => value.WrittenBytes) * lanes.Count);
        var low = 1L;
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            if (SpillFits(middle, lanes))
            {
                high = middle;
            }
            else
            {
                low = checked(middle + 1);
            }
        }
        if (!SpillFits(low, lanes) || low <= 1 || SpillFits(low - 1, lanes))
        {
            throw new InvalidOperationException(
                "The exact session spill boundary could not be established.");
        }
        return low;
    }

    private static bool SpillFits(
        long totalBytes,
        IReadOnlyList<DocumentRangeV4CalibrationLaneSpillReceipt> lanes)
    {
        return Enumerable.Range(0, lanes.Count).All(index =>
            DocumentRangeV4SpillPartition.BudgetForLane(
                totalBytes,
                lanes.Count,
                index) >= lanes[index].WrittenBytes);
    }

    internal static DocumentRangeV4CalibrationWorkload CreateSpillWorkload(
        DocumentRangeV4SceneProfileV3SpillMatrixCase definition)
    {
        var segments = definition.HotLaneIndex is { } hotLane
            ? new[]
            {
                new DocumentRangeV4CalibrationDensitySegment(
                    checked(hotLane *
                        DocumentRangeV4SceneProfileV3ReplacementMatrix
                            .SpillMatrixTargetRangeBytes),
                    checked((hotLane + 1L) *
                        DocumentRangeV4SceneProfileV3ReplacementMatrix
                            .SpillMatrixTargetRangeBytes),
                    definition.HotExternalReferencesPerDocument,
                    definition.HotDiagnosticsPerDocument)
            }
            : Array.Empty<DocumentRangeV4CalibrationDensitySegment>();
        return new DocumentRangeV4CalibrationWorkload(
            definition.DensityClass,
            "profile_v3_spill_" + definition.CaseId,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixSourceBytes(
                definition.ExpectedLaneCount),
            new[]
            {
                DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixDocumentBytes
            },
            definition.BaseExternalReferencesPerDocument,
            definition.BaseDiagnosticsPerDocument,
            definition.WorkerSkewMilliseconds,
            SizeGrid: false,
            Specialized: true,
            BaselineFirst: true,
            segments);
    }

    internal static DocumentRangeV4CalibrationWorkload CreateSpillCapacityWorkload(
        int laneCount)
    {
        return new DocumentRangeV4CalibrationWorkload(
            "spill_capacity_boundary",
            $"profile_v3_spill_capacity_lanes_{laneCount}",
            DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixSourceBytes(
                laneCount),
            new[]
            {
                DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixDocumentBytes
            },
            DocumentRangeV4SceneProfileV3ReplacementMatrix
                .SpillCapacityExternalReferencesPerDocument,
            DocumentRangeV4SceneProfileV3ReplacementMatrix
                .SpillCapacityDiagnosticsPerDocument,
            WorkerSkewMilliseconds: 0,
            SizeGrid: false,
            Specialized: true,
            BaselineFirst: true);
    }

    private static IReadOnlyList<DocumentRangeV4CalibrationWorkload> CreateStageWorkloads(
        DocumentRangeV4SceneProfileV3ExecutionStage stage)
    {
        return new[]
        {
            new DocumentRangeV4CalibrationWorkload(
                "low_reference_and_diagnostic_density",
                "profile_v3_" + stage.StageId + "_low_density",
                stage.SourceBytes,
                new[]
                {
                    1 * (int)Mebibyte,
                    8 * (int)Mebibyte,
                    16 * (int)Mebibyte,
                    32 * (int)Mebibyte
                },
                ExternalReferencesPerDocument: 1,
                DiagnosticsPerDocument: 1,
                WorkerSkewMilliseconds: 0,
                SizeGrid: false,
                Specialized: true,
                BaselineFirst: true),
            new DocumentRangeV4CalibrationWorkload(
                "high_reference_and_diagnostic_density_with_worker_skew",
                "profile_v3_" + stage.StageId + "_high_density",
                stage.SourceBytes,
                new[] { 64 * (int)Kibibyte },
                ExternalReferencesPerDocument: 8,
                DiagnosticsPerDocument: 8,
                WorkerSkewMilliseconds: 2,
                SizeGrid: false,
                Specialized: true,
                BaselineFirst: false)
        };
    }

    private static DocumentRangeV4CalibrationExecutionProfile ExecutionProfile(
        long activationThresholdBytes,
        long maximumSessionSpillBytes)
    {
        return new DocumentRangeV4CalibrationExecutionProfile(
            "generated-scene-profile-v3-calibration-probe",
            DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileVersion,
            activationThresholdBytes,
            maximumSessionSpillBytes,
            EngineMaximumDeadlineMilliseconds);
    }

    private T WithGeneratedSource<T>(
        string phase,
        DocumentRangeV4CalibrationWorkload workload,
        Func<DocumentRangeV4GeneratedCalibrationSource, T> action)
    {
        storage.Reserve(phase, workload.VariantId, workload.SourceBytes);
        Console.WriteLine(
            $"Materializing {workload.VariantId} ({workload.SourceBytes} bytes).");
        var lease = DocumentRangeV4GeneratedSourceLease.Acquire(corpusRoot, workload);
        Exception? bodyFailure = null;
        try
        {
            return action(lease.Source);
        }
        catch (Exception exception)
        {
            bodyFailure = exception;
            throw;
        }
        finally
        {
            var release = lease.Release();
            sourceReleases.Add(release);
            Console.WriteLine(
                $"Released {workload.VariantId}: " +
                $"{release.DirectoryReleased && release.SourceUnchanged && release.MetaUnchanged}.");
            if (!release.DirectoryReleased || !release.SourceUnchanged ||
                !release.MetaUnchanged || release.ErrorCode != null)
            {
                var cleanupFailure = new InvalidOperationException(
                    release.ErrorMessage ??
                    "A generated calibration source did not release cleanly.");
                if (bodyFailure != null)
                {
                    throw new AggregateException(bodyFailure, cleanupFailure);
                }
                throw cleanupFailure;
            }
        }
    }

    private static DocumentRangeV4ProfileProposal EmptyProposal(
        string selectionDecision,
        IReadOnlyList<string> reasons)
    {
        return new DocumentRangeV4ProfileProposal(
            selectionDecision,
            ActivationThresholdBytes: null,
            SelectedAxes: null,
            ResourceFormula: null,
            Candidate: null,
            ConfigurationHash: null,
            CanonicalJson: null,
            reasons);
    }

    private static bool FaultMatrixPassed(DocumentRangeV4FaultMatrixReceipt value)
    {
        return value.CaseCount == RequiredFaultCaseCount &&
            value.PassedCount == value.CaseCount &&
            value.Capacity32Passed && value.Capacity33Passed &&
            value.SessionCompetitionPassed;
    }

    private static void RequireFrozenEngineBoundary()
    {
        if (DocumentRangeV4ProfileCodec.MaximumDeadlineMilliseconds !=
                EngineMaximumDeadlineMilliseconds ||
            DocumentRangeV4SceneProfileV3ReplacementMatrix.FormulaInputs
                .EngineMaximumDeadlineMilliseconds != EngineMaximumDeadlineMilliseconds)
        {
            throw new InvalidOperationException(
                "The formal runner deadline drifted from the engine-owned maximum.");
        }
    }

    private static long MaximumGeneratedSourceBytes()
    {
        return new[]
        {
            DocumentRangeV4SceneProfileV3ReplacementMatrix.PlanningWorkloads
                .Max(value => value.SourceBytes),
            DocumentRangeV4SceneProfileV3ReplacementMatrix.ExecutionStages
                .Max(value => value.SourceBytes),
            DocumentRangeV4SceneProfileV3ReplacementMatrix.RequiredLaneCounts
                .Max(DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixSourceBytes)
        }.Max();
    }

    private static double GeometricMean(IReadOnlyList<double> values)
    {
        return Math.Exp(values.Average(Math.Log));
    }

    private static void AddFailure(List<string> values, bool condition, string value)
    {
        if (condition)
        {
            values.Add(value);
        }
    }

    private static DocumentRangeV4CalibrationEnvironment CaptureEnvironment(
        string projectRoot)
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

    private string Sanitize(string value)
    {
        return value.Replace(outputProjectRoot, "<output-project>",
                StringComparison.OrdinalIgnoreCase)
            .Replace(corpusRoot, "<generated-corpus>",
                StringComparison.OrdinalIgnoreCase);
    }
}
