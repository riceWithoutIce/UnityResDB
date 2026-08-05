using System.Runtime.InteropServices;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4SceneProfileV2CalibrationRunner
{
    private const string SuiteRevision =
        "unity-yaml-document-range-v4-scene-profile-v2-calibration-slice-3";
    private const string ReportSchema =
        "unity-yaml-document-range-v4-scene-profile-v2-calibration-report-v3";
    private const long Kibibyte = 1024;
    private const long Mebibyte = 1024 * 1024;
    private const long Gibibyte = 1024 * Mebibyte;
    private const long FixedCompleteFileDeadlineMilliseconds = 900_000;
    private const long SpillReservationBytes = 8 * Gibibyte;
    private const long FixedStorageHeadroomBytes = 8 * Gibibyte;

    private readonly List<DocumentRangeV4SceneProfileV2PlanningCell> planningCells = new();
    private readonly List<DocumentRangeV4GeneratedSourceReleaseReceipt> sourceReleases = new();
    private readonly List<DocumentRangeV4SceneProfileV2ExecutionStageReceipt> stages = new();
    private readonly List<string> globalGateFailures = new();
    private string outputProjectRoot = string.Empty;
    private string corpusRoot = string.Empty;
    private DocumentRangeV4CalibrationExecutor executor = null!;
    private DocumentRangeV4SceneProfileV2StorageGuard storage = null!;
    private bool faultCorpusReleased = true;

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        outputProjectRoot = options.ProjectRoot;
        corpusRoot = options.CreateDocumentRangeV4SceneProfileV2CalibrationCorpusRunRoot();
        var reportRoot = options.CreateDocumentRangeV4SceneProfileV2CalibrationReportRunRoot();
        executor = new DocumentRangeV4CalibrationExecutor(
            outputProjectRoot,
            "generated-scene-profile-v2-calibration");
        storage = new DocumentRangeV4SceneProfileV2StorageGuard(
            Path.Combine(outputProjectRoot, "Library", "ResDB"),
            SpillReservationBytes,
            FixedStorageHeadroomBytes);

        var runStatus = "completed";
        string? decision = null;
        string? errorCode = null;
        string? errorMessage = null;
        DocumentRangeV4FaultMatrixReceipt? faultMatrix = null;
        var planningCandidates = Array.Empty<DocumentRangeV4SceneProfileV2Candidate>();
        var proposal = EmptyProposal("not_reached", Array.Empty<string>());
        try
        {
            storage.Reserve(
                "initial_preflight",
                "maximum_generated_source",
                DocumentRangeV4SceneProfileV2CalibrationMatrix.SourceSizeClasses.Max());
            planningCandidates = RunPlanningMatrix();
            if (planningCells.Any(value =>
                    value.ProbeBufferRentCount != value.ProbeBufferReturnCount ||
                    value.SourceCopyCount != 0 || value.YamlFragmentCount != 0 ||
                    value.WorkerStartCount != 0 || value.ParserStartCount != 0 ||
                    value.FallbackCount != 0))
            {
                globalGateFailures.Add("planning_lifecycle_invariant");
            }

            faultMatrix = RunFaultMatrix();
            if (!FaultMatrixPassed(faultMatrix))
            {
                globalGateFailures.Add("fault_matrix");
            }

            if (globalGateFailures.Count != 0)
            {
                decision = DocumentRangeV4SceneProfileV2CalibrationCodes.RejectCalibration;
                proposal = EmptyProposal(decision, globalGateFailures);
            }
            else if (planningCandidates.Length == 0)
            {
                decision = DocumentRangeV4SceneProfileV2CalibrationCodes.DeferNoCandidate;
                proposal = EmptyProposal(
                    decision,
                    new[] { "no_axes_survived_the_complete_planning_matrix" });
            }
            else
            {
                var expanded = ExpandBatchCandidates(planningCandidates);
                var semanticStage = RunExecutionStage(
                    Stage("semantic_256m"),
                    expanded,
                    PromotionMode.BestPerTarget);
                if (semanticStage.PromotedCandidateIds.Count == 0)
                {
                    decision = DocumentRangeV4SceneProfileV2CalibrationCodes.DeferNoCandidate;
                    proposal = EmptyProposal(
                        decision,
                        new[] { "no_candidate_passed_semantic_256m" });
                }
                else
                {
                    var oneGibCandidates = ResolveCandidates(
                        expanded,
                        semanticStage.PromotedCandidateIds);
                    var discoveryStage = RunExecutionStage(
                        Stage("discovery_1g"),
                        oneGibCandidates,
                        PromotionMode.BestOverall);
                    if (discoveryStage.PromotedCandidateIds.Count == 0)
                    {
                        decision =
                            DocumentRangeV4SceneProfileV2CalibrationCodes.DeferNoCandidate;
                        proposal = EmptyProposal(
                            decision,
                            new[] { "no_candidate_passed_discovery_1g" });
                    }
                    else
                    {
                        var finalCandidates = ResolveCandidates(
                            oneGibCandidates,
                            discoveryStage.PromotedCandidateIds);
                        var finalStage = RunExecutionStage(
                            Stage("final_2047m"),
                            finalCandidates,
                            PromotionMode.BestOverall);
                        (decision, proposal) = BuildFinalProposal(
                            expanded,
                            finalStage.PromotedCandidateIds);
                    }
                }
            }
        }
        catch (DocumentRangeV4SceneProfileV2StorageBlockedException exception)
        {
            runStatus = "blocked";
            decision = null;
            errorCode = DocumentRangeV4SceneProfileV2CalibrationCodes.StorageBlocked;
            errorMessage = exception.Message;
            proposal = EmptyProposal(errorCode, new[] { errorCode });
        }
        catch (Exception exception)
        {
            runStatus = "failed";
            decision = DocumentRangeV4SceneProfileV2CalibrationCodes.RejectCalibration;
            errorCode = "generated_calibration_runner_failed";
            errorMessage = exception.ToString();
            globalGateFailures.Add(errorCode);
            proposal = EmptyProposal(decision, globalGateFailures);
        }

        var remainingDirectories = Directory.GetDirectories(corpusRoot);
        if (remainingDirectories.Length != 0)
        {
            globalGateFailures.Add("generated_corpus_not_empty");
            if (runStatus == "completed")
            {
                decision = DocumentRangeV4SceneProfileV2CalibrationCodes.RejectCalibration;
                proposal = EmptyProposal(decision, globalGateFailures);
            }
        }
        if (sourceReleases.Any(value => !value.SourceUnchanged || !value.MetaUnchanged ||
                !value.DirectoryReleased || value.ErrorCode != null))
        {
            globalGateFailures.Add("generated_source_release");
            if (runStatus == "completed")
            {
                decision = DocumentRangeV4SceneProfileV2CalibrationCodes.RejectCalibration;
                proposal = EmptyProposal(decision, globalGateFailures);
            }
        }

        var candidateEmitted = runStatus == "completed" &&
            decision == DocumentRangeV4SceneProfileV2CalibrationCodes.ReadyForReview &&
            proposal.Candidate is
            {
                ProfileId: DocumentRangeV4SceneProfileV2CalibrationMatrix.CandidateProfileId,
                ProfileVersion:
                    DocumentRangeV4SceneProfileV2CalibrationMatrix.CandidateProfileVersion
            } &&
            proposal.CanonicalJson != null && globalGateFailures.Count == 0;
        var report = new DocumentRangeV4SceneProfileV2CalibrationReport(
            ReportSchema,
            SuiteRevision,
            DocumentRangeV4SceneProfileV2CalibrationMatrix.ContractIdentity,
            DocumentRangeV4SceneProfileV2CalibrationMatrix.MatrixIdentity,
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
            FixedCompleteFileDeadlineMilliseconds,
            DocumentRangeV4SceneProfileV2CalibrationMatrix.SourceSizeClasses.Max(),
            CaptureEnvironment(outputProjectRoot),
            storage.Receipts,
            sourceReleases.ToArray(),
            faultCorpusReleased,
            planningCells.ToArray(),
            planningCandidates,
            faultMatrix,
            stages.ToArray(),
            proposal,
            globalGateFailures.Distinct(StringComparer.Ordinal).ToArray(),
            "This generated-only calibration uses generic Unity YAML created one source " +
            "at a time below the selected output project's Library/ResDB. It evaluates " +
            "the complete absolute planning matrix, generated fault and cleanup gates, " +
            "and staged single-stream versus v4 parity before it may emit one unpromoted " +
            "profile v2 review artifact. It does not read Assets or Packages, read or " +
            "retry a representative source, start Unity, call AssetDatabase, activate a " +
            "profile, enable Scene or Prefab, publish a generation, change project or " +
            "user configuration, or use network access.");
        DocumentRangeV4SceneProfileV2CalibrationReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range v4 Scene profile v2 planning cells: {planningCells.Count}");
        Console.WriteLine($"Planning candidates: {planningCandidates.Length}");
        Console.WriteLine($"Execution stages: {stages.Count}");
        Console.WriteLine(
            $"Fault matrix: {faultMatrix?.PassedCount ?? 0}/{faultMatrix?.CaseCount ?? 0}");
        Console.WriteLine($"Status: {runStatus}");
        Console.WriteLine($"Decision: {decision ?? "not_reached"}");
        Console.WriteLine("Representative source executed: false");
        Console.WriteLine("Unity executed: false");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(
                reportRoot,
                "document-range-v4-scene-profile-v2-calibration.json")}");
        Console.WriteLine(
            $"Report Markdown: {Path.Combine(
                reportRoot,
                "document-range-v4-scene-profile-v2-calibration.md")}");
        return runStatus == "blocked"
            ? 2
            : decision == DocumentRangeV4SceneProfileV2CalibrationCodes.RejectCalibration ||
                runStatus == "failed"
                ? 1
                : 0;
    }

    private DocumentRangeV4SceneProfileV2Candidate[] RunPlanningMatrix()
    {
        var axesGrid = DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningAxes();
        foreach (var definition in
            DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningWorkloads)
        {
            var workload = new DocumentRangeV4CalibrationWorkload(
                definition.CoverageClass,
                "profile_v2_planning_" + definition.WorkloadId,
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
                    foreach (var axes in axesGrid)
                    {
                        planningCells.Add(RunPlanningCell(definition, source, axes));
                    }
                    return true;
                });
        }

        return axesGrid.Where(axes =>
            {
                var cells = planningCells.Where(value => value.Axes == axes).ToArray();
                return cells.Length ==
                        DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningWorkloads.Count &&
                    cells.All(value => value.Passed);
            })
            .Select(axes => new DocumentRangeV4SceneProfileV2Candidate(
                CandidateId(axes),
                axes))
            .OrderBy(value => value.Axes.TargetRangeBytes)
            .ThenBy(value => value.Axes.BoundarySearchBeforeBytes)
            .ThenBy(value => value.Axes.SmallTailBytes)
            .ToArray();
    }

    private static DocumentRangeV4SceneProfileV2PlanningCell RunPlanningCell(
        DocumentRangeV4SceneProfileV2PlanningWorkload definition,
        DocumentRangeV4GeneratedCalibrationSource source,
        DocumentRangeV4CalibrationAxes axes)
    {
        var active = DocumentRangeV4CalibrationGeneratedData.CreateProbeProfile(
            axes,
            activationThresholdBytes:
                DocumentRangeV4SceneProfileV2CalibrationMatrix.ActivationThresholdCandidates[0],
            maximumSessionSpillBytes: SpillReservationBytes,
            deadlineMilliseconds: FixedCompleteFileDeadlineMilliseconds,
            profileId: "generated-scene-profile-v2-planning-probe",
            profileVersion: DocumentRangeV4SceneProfileV2CalibrationMatrix.CandidateProfileVersion);
        var setup = DocumentRangeV4CalibrationGeneratedData.CreatePlanningSetup(source, active);
        using var deadline = new CancellationTokenSource(
            TimeSpan.FromMilliseconds(FixedCompleteFileDeadlineMilliseconds));
        var result = DocumentRangeV4CalibrationGeneratedData.Plan(setup, deadline.Token);
        var receipt = result.Receipt;
        var rangeCount = result.Plan?.FinalRangeCount ?? 0;
        var decision = receipt.Success && rangeCount >
            DocumentRangeV4ProfileCodec.StructuralLaneLimit
                ? DocumentRangeV4CapacityCodes.CapacityExceeded
                : receipt.Decision;
        var lifecyclePassed = receipt.ProbeBufferRentCount == receipt.ProbeBufferReturnCount &&
            receipt.SourceCopyCount == 0 && receipt.YamlFragmentCount == 0 &&
            receipt.WorkerStartCount == 0 && receipt.ParserStartCount == 0 &&
            receipt.FallbackCount == 0;
        var candidateCompatible = definition.ExpectedToHaveCandidate
            ? receipt.Success && result.Plan != null && rangeCount is >= 2 and <=
                DocumentRangeV4ProfileCodec.StructuralLaneLimit
            : !receipt.Success && result.Plan == null &&
                receipt.ErrorCode == DocumentRangeV4PlanningCodes.PlanFailed;
        return new DocumentRangeV4SceneProfileV2PlanningCell(
            definition.WorkloadId,
            definition.CoverageClass,
            definition.SourceBytes,
            source.SourceSha256,
            axes,
            definition.ExpectedToHaveCandidate,
            candidateCompatible && lifecyclePassed,
            decision,
            receipt.Success && rangeCount > DocumentRangeV4ProfileCodec.StructuralLaneLimit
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
        var faultRoot = Path.Combine(corpusRoot, "profile_v2_fault_matrix");
        if (Directory.Exists(faultRoot) || File.Exists(faultRoot))
        {
            throw new InvalidOperationException(
                "The profile v2 fault matrix cannot replace an existing path.");
        }
        Directory.CreateDirectory(faultRoot);
        faultCorpusReleased = false;
        Exception? bodyFailure = null;
        try
        {
            Console.WriteLine("Running profile v2 bounded fault matrix.");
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

    private DocumentRangeV4SceneProfileV2ExecutionStageReceipt RunExecutionStage(
        DocumentRangeV4SceneProfileV2ExecutionStage definition,
        IReadOnlyList<DocumentRangeV4SceneProfileV2Candidate> candidates,
        PromotionMode promotionMode)
    {
        Console.WriteLine(
            $"Running {definition.StageId} with {candidates.Count} candidate(s).");
        var cells = new List<DocumentRangeV4SceneProfileV2ExecutionCell>();
        foreach (var workload in CreateStageWorkloads(definition))
        {
            WithGeneratedSource(
                definition.StageId,
                workload,
                source =>
                {
                    foreach (var candidate in candidates)
                    {
                        var cell = executor.RunCell(
                            source,
                            candidate.Axes,
                            definition.AttemptsPerRoute,
                            new DocumentRangeV4CalibrationExecutionProfile(
                                "generated-scene-profile-v2-calibration-probe",
                                DocumentRangeV4SceneProfileV2CalibrationMatrix
                                    .CandidateProfileVersion,
                                DocumentRangeV4SceneProfileV2CalibrationMatrix
                                    .ActivationThresholdCandidates[0],
                                SpillReservationBytes,
                                FixedCompleteFileDeadlineMilliseconds));
                        cells.Add(new DocumentRangeV4SceneProfileV2ExecutionCell(
                            candidate.CandidateId,
                            ApplyStageGates(cell, definition.AttemptsPerRoute)));
                    }
                    return true;
                });
        }

        var results = candidates.Select(candidate => BuildCandidateResult(
                candidate,
                cells.Where(value => value.CandidateId == candidate.CandidateId).ToArray()))
            .ToArray();
        var promoted = promotionMode == PromotionMode.BestPerTarget
            ? results.Where(value => value.Passed)
                .GroupBy(value => value.Axes.TargetRangeBytes)
                .Select(group => SelectBest(group.ToArray()))
                .Where(value => value != null)
                .Select(value => value!.CandidateId)
                .Order(StringComparer.Ordinal)
                .ToArray()
            : SelectBest(results) is { } best
                ? new[] { best.CandidateId }
                : Array.Empty<string>();
        var policy = promotionMode == PromotionMode.BestPerTarget
            ? "pass_all_hard_gates_then_select_one_near_best_candidate_per_target"
            : "pass_all_hard_gates_then_select_one_near_best_candidate_overall";
        var receipt = new DocumentRangeV4SceneProfileV2ExecutionStageReceipt(
            definition.StageId,
            definition.SourceBytes,
            definition.AttemptsPerRoute,
            definition.RequiredStageId,
            policy,
            candidates.Select(value => value.CandidateId).ToArray(),
            cells,
            results,
            promoted);
        stages.Add(receipt);
        Console.WriteLine(
            $"Completed {definition.StageId}: " +
            $"{results.Count(value => value.Passed)}/{results.Length} passed, " +
            $"{promoted.Length} promoted.");
        return receipt;
    }

    private static DocumentRangeV4CalibrationCell ApplyStageGates(
        DocumentRangeV4CalibrationCell cell,
        int attemptsPerRoute)
    {
        var failures = new List<string>(cell.GateFailures);
        AddFailure(
            failures,
            cell.PlannedRangeCount is < 2 or >
                DocumentRangeV4ProfileCodec.StructuralLaneLimit,
            "final_range_count");
        AddFailure(
            failures,
            cell.BaselineAttempts.Count != attemptsPerRoute ||
                cell.V4Attempts.Count != attemptsPerRoute,
            "attempt_count");
        var attempts = cell.BaselineAttempts.Concat(cell.V4Attempts).ToArray();
        AddFailure(
            failures,
            attempts.Any(value => checked(value.Process.WallMicroseconds * 4) >
                checked(FixedCompleteFileDeadlineMilliseconds * 1000 * 3)),
            "complete_file_deadline_headroom");
        AddFailure(failures, cell.WarmWallRatio == null, "warm_ratio_missing");
        return cell with
        {
            GateFailures = failures.Distinct(StringComparer.Ordinal).ToArray()
        };
    }

    private static DocumentRangeV4SceneProfileV2CandidateResult BuildCandidateResult(
        DocumentRangeV4SceneProfileV2Candidate candidate,
        IReadOnlyList<DocumentRangeV4SceneProfileV2ExecutionCell> cells)
    {
        var failures = cells.SelectMany(value => value.Cell.GateFailures.Select(failure =>
                $"{value.Cell.Workload.VariantId}:{failure}"))
            .ToList();
        AddFailure(failures, cells.Count != 2, "stage_workload_count");
        var ratios = cells.Select(value => value.Cell.WarmWallRatio)
            .Where(value => value != null)
            .Select(value => value!.Value)
            .ToArray();
        AddFailure(failures, ratios.Length != cells.Count, "stage_warm_ratio_coverage");
        var v4Attempts = cells.SelectMany(value => value.Cell.V4Attempts).ToArray();
        var allAttempts = cells.SelectMany(value =>
                value.Cell.BaselineAttempts.Concat(value.Cell.V4Attempts))
            .ToArray();
        return new DocumentRangeV4SceneProfileV2CandidateResult(
            candidate.CandidateId,
            candidate.Axes,
            failures.Count == 0,
            ratios.Length == 0 ? null : GeometricMean(ratios),
            cells.Count == 0 ? 0 : cells.Average(value => value.Cell.PlannedRangeCount),
            v4Attempts.Select(value => value.Process.PeakWorkingSetBytes)
                .DefaultIfEmpty(0)
                .Max(),
            v4Attempts.Select(value => value.LogicalSourceReadAmplification)
                .DefaultIfEmpty(0)
                .Average(),
            v4Attempts.Select(value => value.SpillWriteBytes).DefaultIfEmpty(0).Max(),
            allAttempts.Select(value => value.Process.WallMicroseconds).DefaultIfEmpty(0).Max(),
            failures.Distinct(StringComparer.Ordinal).ToArray());
    }

    private static DocumentRangeV4SceneProfileV2CandidateResult? SelectBest(
        IReadOnlyList<DocumentRangeV4SceneProfileV2CandidateResult> values)
    {
        var passed = values.Where(value => value.Passed &&
                value.GeometricMeanWarmWallRatio is > 0)
            .ToArray();
        if (passed.Length == 0)
        {
            return null;
        }
        var bestRatio = passed.Min(value => value.GeometricMeanWarmWallRatio!.Value);
        return passed.Where(value =>
                value.GeometricMeanWarmWallRatio!.Value <= bestRatio * 1.02)
            .OrderBy(value => value.AverageRangeCount)
            .ThenBy(value => value.PeakWorkingSetBytes)
            .ThenBy(value => value.AverageLogicalReadAmplification)
            .ThenBy(value => value.MaximumSpillWriteBytes)
            .ThenBy(value => value.MaximumWallMicroseconds)
            .ThenBy(value => value.CandidateId, StringComparer.Ordinal)
            .First();
    }

    private (string Decision, DocumentRangeV4ProfileProposal Proposal) BuildFinalProposal(
        IReadOnlyList<DocumentRangeV4SceneProfileV2Candidate> expandedCandidates,
        IReadOnlyList<string> promotedCandidateIds)
    {
        if (promotedCandidateIds.Count != 1)
        {
            var defer = DocumentRangeV4SceneProfileV2CalibrationCodes.DeferNoCandidate;
            return (defer, EmptyProposal(defer, new[]
            {
                "no_candidate_passed_final_2047m"
            }));
        }
        var selected = ResolveCandidates(expandedCandidates, promotedCandidateIds).Single();
        var reasons = new List<string>
        {
            "selected_final_candidate_" + selected.CandidateId
        };
        var activationThreshold = SelectActivationThreshold(selected.CandidateId, reasons);
        if (activationThreshold == null)
        {
            var defer = DocumentRangeV4SceneProfileV2CalibrationCodes.DeferNoCandidate;
            return (defer, EmptyProposal(defer, reasons));
        }
        var selectedCells = stages.SelectMany(value => value.Cells)
            .Where(value => value.CandidateId == selected.CandidateId)
            .Select(value => value.Cell)
            .ToArray();
        var proposal = DocumentRangeV4CalibrationProposalFactory.Build(
            DocumentRangeV4SceneProfileV2CalibrationCodes.ReadyForReview,
            DocumentRangeV4SceneProfileV2CalibrationCodes.DeferNoCandidate,
            DocumentRangeV4SceneProfileV2CalibrationMatrix.CandidateProfileId,
            DocumentRangeV4SceneProfileV2CalibrationMatrix.CandidateProfileVersion,
            activationThreshold.Value,
            selected.Axes,
            selectedCells,
            reasons);
        return proposal.Candidate != null
            ? (DocumentRangeV4SceneProfileV2CalibrationCodes.ReadyForReview, proposal)
            : (DocumentRangeV4SceneProfileV2CalibrationCodes.DeferNoCandidate, proposal);
    }

    private long? SelectActivationThreshold(string candidateId, List<string> reasons)
    {
        var ratios = stages.ToDictionary(
            value => value.StageId,
            value => value.CandidateResults.SingleOrDefault(result =>
                result.CandidateId == candidateId)?.GeometricMeanWarmWallRatio,
            StringComparer.Ordinal);
        ratios.TryGetValue("semantic_256m", out var at256);
        ratios.TryGetValue("discovery_1g", out var at1Gib);
        ratios.TryGetValue("final_2047m", out var at2047);
        if (at256 is > 0 and <= 0.95 &&
            at1Gib is > 0 and <= 1.00 && at2047 is > 0 and <= 1.00)
        {
            var threshold = DocumentRangeV4SceneProfileV2CalibrationMatrix
                .ActivationThresholdCandidates[0];
            reasons.Add("selected_activation_threshold_" + threshold);
            return threshold;
        }
        if (at1Gib is > 0 and <= 0.95 && at2047 is > 0 and <= 1.00)
        {
            var threshold = DocumentRangeV4SceneProfileV2CalibrationMatrix
                .ActivationThresholdCandidates[1];
            reasons.Add("selected_activation_threshold_" + threshold);
            return threshold;
        }
        reasons.Add("no_stable_generated_performance_crossover");
        return null;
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

    private static IReadOnlyList<DocumentRangeV4CalibrationWorkload> CreateStageWorkloads(
        DocumentRangeV4SceneProfileV2ExecutionStage stage)
    {
        return new[]
        {
            new DocumentRangeV4CalibrationWorkload(
                "low_reference_and_diagnostic_density",
                "profile_v2_" + stage.StageId + "_low_density",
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
                "profile_v2_" + stage.StageId + "_high_density",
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

    private static DocumentRangeV4SceneProfileV2Candidate[] ExpandBatchCandidates(
        IReadOnlyList<DocumentRangeV4SceneProfileV2Candidate> planningCandidates)
    {
        return planningCandidates.SelectMany(candidate =>
                DocumentRangeV4SceneProfileV2CalibrationMatrix.BatchCandidates.Select(batch =>
                {
                    var axes = candidate.Axes with
                    {
                        WorkerBatchTargetBytes = batch.Bytes,
                        WorkerBatchItemLimit = batch.Items
                    };
                    return new DocumentRangeV4SceneProfileV2Candidate(
                        CandidateId(axes),
                        axes);
                }))
            .OrderBy(value => value.Axes.TargetRangeBytes)
            .ThenBy(value => value.Axes.BoundarySearchBeforeBytes)
            .ThenBy(value => value.Axes.SmallTailBytes)
            .ThenBy(value => value.Axes.WorkerBatchTargetBytes)
            .ToArray();
    }

    private static DocumentRangeV4SceneProfileV2Candidate[] ResolveCandidates(
        IReadOnlyList<DocumentRangeV4SceneProfileV2Candidate> candidates,
        IReadOnlyList<string> ids)
    {
        var requested = ids.ToHashSet(StringComparer.Ordinal);
        var resolved = candidates.Where(value => requested.Contains(value.CandidateId)).ToArray();
        if (resolved.Length != requested.Count)
        {
            throw new InvalidOperationException(
                "A staged calibration promotion referenced an unknown candidate.");
        }
        return resolved;
    }

    private static DocumentRangeV4SceneProfileV2ExecutionStage Stage(string stageId)
    {
        return DocumentRangeV4SceneProfileV2CalibrationMatrix.ExecutionStages.Single(value =>
            value.StageId == stageId);
    }

    private static string CandidateId(DocumentRangeV4CalibrationAxes axes)
    {
        return $"t{axes.TargetRangeBytes}-w{axes.BoundarySearchBeforeBytes}-" +
            $"tail{axes.SmallTailBytes}-b{axes.WorkerBatchTargetBytes}-" +
            $"i{axes.WorkerBatchItemLimit}";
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
        return value.PassedCount == value.CaseCount &&
            value.Capacity32Passed && value.Capacity33Passed &&
            value.SessionCompetitionPassed;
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

    private enum PromotionMode
    {
        BestPerTarget,
        BestOverall
    }
}
