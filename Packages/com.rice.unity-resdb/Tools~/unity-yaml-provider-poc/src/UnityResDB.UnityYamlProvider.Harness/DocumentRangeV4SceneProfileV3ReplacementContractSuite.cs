using System.Diagnostics;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4SceneProfileV3ReplacementContractRunner
{
    private const string SuiteRevision =
        "unity-yaml-document-range-v4-scene-profile-v3-replacement-contract-slice-8";
    private const string ReportSchema =
        "unity-yaml-document-range-v4-scene-profile-v3-replacement-contract-report-v4";
    private const string ReadyDecision =
        "ready_for_document_range_v4_scene_profile_v3_formal_calibration_implementation";
    private const string StopDecision =
        "stop_document_range_v4_scene_profile_v3_replacement_contract_failure";
    private const long Mebibyte = 1024 * 1024;

    private PocOptions options = null!;
    private string corpusRoot = string.Empty;

    public int Run(PocOptions value)
    {
        ArgumentNullException.ThrowIfNull(value);
        options = value;
        var started = DateTimeOffset.UtcNow;
        corpusRoot = options.CreateDocumentRangeV4SceneProfileV3ReplacementContractCorpusRunRoot();
        var fixtures = RunFixtures();
        var passed = fixtures.Count(fixture => fixture.Passed);
        var decision = passed == fixtures.Count ? ReadyDecision : StopDecision;
        var report = new DocumentRangeV4SceneProfileV3ReplacementContractReport(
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
            DocumentRangeV4ProfileCodec.StructuralLaneLimit,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.FormulaInputs,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.WorkloadWarmWallRatioLimit,
            DocumentRangeV4SceneProfileV3ReplacementMatrix
                .StageGeometricMeanWarmWallRatioLimit,
            decision,
            RepresentativeSourceExecuted: false,
            UnityExecuted: false,
            ProfileCandidateEmitted: false,
            fixtures,
            "This generated-only suite validates worker-local calibration spill " +
            "receipts, replacement spill arithmetic, structural lane partitioning, " +
            "overflow rejection, and historical v2 compatibility. Compact generated " +
            "inputs and reports remain below the selected output project's " +
            "Library/ResDB. The suite does not run the formal 256 MiB through 2047 " +
            "MiB matrix, emit or promote a profile, read Assets or Packages, read a " +
            "representative source, start Unity, call AssetDatabase, publish a " +
            "generation, use network access, or modify project or user configuration.");
        var reportRoot =
            options.CreateDocumentRangeV4SceneProfileV3ReplacementContractReportRunRoot();
        DocumentRangeV4SceneProfileV3ReplacementContractReportWriter.Write(
            reportRoot,
            report);

        Console.WriteLine(
            $"Document-range v4 Scene profile v3 replacement fixtures: " +
            $"{passed}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine("Representative source executed: false");
        Console.WriteLine("Unity executed: false");
        Console.WriteLine("Profile candidate emitted: false");
        Console.WriteLine(
            $"Report JSON: " +
            $"{Path.Combine(reportRoot, "document-range-v4-scene-profile-v3-contract.json")}");
        return passed == fixtures.Count ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunFixtures()
    {
        return new (string Name, Action Test)[]
        {
            ("replacement_identity_and_formula_inputs_are_frozen", IdentityIsFrozen),
            ("formal_candidate_axes_and_execution_stages_are_frozen",
                FormalCandidateMatrixIsFrozen),
            ("formal_performance_policy_requires_each_workload_and_mean",
                FormalPerformancePolicyIsFrozen),
            ("formal_spill_matrix_covers_required_lane_density_and_skew_axes",
                FormalSpillMatrixIsComplete),
            ("formal_runner_maps_absolute_segments_and_distinct_evidence",
                FormalRunnerMappingIsFrozen),
            ("capacity_boundary_remains_inside_the_valid_profile_domain",
                CapacityBoundaryRemainsInsideProfileDomain),
            ("generated_attempt_captures_complete_lane_spill_receipts",
                GeneratedAttemptCapturesLaneSpills),
            ("absolute_density_segment_heats_only_the_selected_lane",
                AbsoluteDensitySegmentHeatsOnlySelectedLane),
            ("replacement_uses_hot_lane_instead_of_total_spill",
                ReplacementUsesHotLane),
            ("replacement_rounds_after_per_lane_headroom", RoundingOrderIsFrozen),
            ("session_spill_covers_1_4_15_32_lane_partitions",
                SessionSpillCoversRequiredPartitions),
            ("malformed_or_zero_lane_receipts_emit_no_candidate",
                MalformedLaneReceiptsAreRejected),
            ("replacement_spill_arithmetic_overflow_is_fail_closed",
                SpillOverflowIsFailClosed),
            ("reviewed_deadline_uses_minimum_rounding_and_engine_maximum",
                ReviewedDeadlineFormulaIsFrozen),
            ("above_ceiling_or_overflowed_deadline_emits_no_candidate",
                InvalidDeadlineIsFailClosed),
            ("command_surface_rejects_raw_deadline_argument",
                CommandSurfaceRejectsDeadline),
            ("historical_v2_hash_and_total_spill_formula_are_unchanged",
                HistoricalV2BehaviorIsUnchanged),
            ("replacement_receipts_exclude_source_paths_and_content",
                ReceiptsAreGeneric)
        }.Select(value => RunOne(value.Name, value.Test)).ToArray();
    }

    private static ContractFixtureResult RunOne(string name, Action test)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            test();
            stopwatch.Stop();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch), null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch),
                exception.Message);
        }
    }

    private static void IdentityIsFrozen()
    {
        var inputs = DocumentRangeV4SceneProfileV3ReplacementMatrix.FormulaInputs;
        Require(
            DocumentRangeV4SceneProfileV3ReplacementMatrix.ContractIdentity ==
                "unity-yaml-document-range-v4-scene-profile-v3-replacement-calibration/v2" &&
            DocumentRangeV4SceneProfileV3ReplacementMatrix.MatrixIdentity ==
                "unity-yaml-document-range-v4-scene-profile-v3-replacement-calibration-matrix/v2" &&
            DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileId ==
                "generated-scene-profile-review-v3" &&
            DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileVersion == 3,
            "The replacement contract, matrix, or profile identity drifted.");
        Require(inputs == new DocumentRangeV4ReplacementFormulaInputs(
                SpillHeadroomNumerator: 2,
                SpillHeadroomDenominator: 1,
                PerLaneSpillRoundingQuantumBytes: Mebibyte,
                StructuralLaneLimit: 32,
                DeadlineHeadroomNumerator: 4,
                DeadlineHeadroomDenominator: 1,
                DeadlineRoundingQuantumMilliseconds: 5_000,
                MinimumReviewedDeadlineMilliseconds: 30_000,
                EngineMaximumDeadlineMilliseconds: 600_000),
            "The reviewed replacement formula inputs drifted.");
        Require(
            DocumentRangeV4SceneProfileV3ReplacementMatrix.RequiredLaneCounts
                .SequenceEqual(new[] { 1, 4, 15, 32 }),
            "The required lane-count matrix drifted.");
    }

    private static void FormalCandidateMatrixIsFrozen()
    {
        var axes = DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateAxes;
        Require(axes == new DocumentRangeV4CalibrationAxes(
                TargetRangeBytes: 128 * Mebibyte,
                BoundarySearchBeforeBytes: 32 * Mebibyte,
                BoundarySearchAfterBytes: 32 * Mebibyte,
                SmallTailBytes: 32 * Mebibyte,
                MaximumMergedRangeBytes: 160 * Mebibyte,
                WorkerBatchTargetBytes: 256 * 1024,
                WorkerBatchItemLimit: 4096),
            "The fixed replacement candidate axes drifted from the reviewed v2 axes.");
        Require(
            DocumentRangeV4SceneProfileV3ReplacementMatrix
                .CandidateActivationThresholdBytes == 256 * Mebibyte,
            "The replacement candidate activation threshold drifted.");
        var stages = DocumentRangeV4SceneProfileV3ReplacementMatrix.ExecutionStages;
        Require(stages.Count == 3 &&
            stages[0] == new DocumentRangeV4SceneProfileV3ExecutionStage(
                "semantic_256m", 256 * Mebibyte, 3, null) &&
            stages[1] == new DocumentRangeV4SceneProfileV3ExecutionStage(
                "discovery_1g", 1024 * Mebibyte, 3, "semantic_256m") &&
            stages[2] == new DocumentRangeV4SceneProfileV3ExecutionStage(
                "final_2047m", 2047 * Mebibyte, 3, "discovery_1g"),
            "The formal replacement execution stages drifted.");
        var planning =
            DocumentRangeV4SceneProfileV3ReplacementMatrix.PlanningWorkloads;
        Require(planning.Count == 12 &&
            planning.Max(value => value.SourceBytes) == 2047 * Mebibyte &&
            planning.Count(value => !value.ExpectedToHaveCandidate) == 1 &&
            planning.Single(value => !value.ExpectedToHaveCandidate).WorkloadId ==
                "over_limit_256m" &&
            planning.Select(value => value.CoverageClass).ToHashSet(StringComparer.Ordinal)
                .SetEquals(new[]
                {
                    "uniform_dense",
                    "uniform",
                    "uniform_sparse",
                    "alternating",
                    "boundary_limit_and_tie",
                    "short_tail",
                    "explicit_over_limit"
                }),
            "The fixed candidate planning review matrix drifted.");
    }

    private static void FormalPerformancePolicyIsFrozen()
    {
        Require(
            DocumentRangeV4SceneProfileV3ReplacementMatrix.WorkloadWarmWallRatioLimit ==
                1.00 &&
            DocumentRangeV4SceneProfileV3ReplacementMatrix
                .StageGeometricMeanWarmWallRatioLimit == 0.97,
            "The replacement performance policy limits drifted.");

        DocumentRangeV4CalibrationCell Cell(string id, double ratio) =>
            CreateCell(id, Mebibyte) with { WarmWallRatio = ratio };

        var accepted = DocumentRangeV4SceneProfileV3CalibrationRunner
            .EvaluateStagePerformance(new[]
            {
                Cell("inclusive_workload_limit", 1.00),
                Cell("accepted_mean", 0.90)
            });
        Require(accepted.GateFailures.Count == 0 &&
                accepted.MaximumWarmWallRatio == 1.00 &&
                accepted.GeometricMeanWarmWallRatio is <= 0.97,
            "The inclusive workload limit did not pass the replacement policy.");

        var workloadRegression = DocumentRangeV4SceneProfileV3CalibrationRunner
            .EvaluateStagePerformance(new[]
            {
                Cell("regressed_workload", 1.01),
                Cell("faster_workload", 0.90)
            });
        Require(workloadRegression.GeometricMeanWarmWallRatio is <= 0.97 &&
                workloadRegression.GateFailures.SequenceEqual(new[]
                {
                    "regressed_workload:workload_performance_regression"
                }),
            "A workload regression was hidden by an acceptable geometric mean.");

        var meanRegression = DocumentRangeV4SceneProfileV3CalibrationRunner
            .EvaluateStagePerformance(new[]
            {
                Cell("mean_regression_a", 0.98),
                Cell("mean_regression_b", 0.98)
            });
        Require(meanRegression.MaximumWarmWallRatio is <= 1.00 &&
                meanRegression.GateFailures.SequenceEqual(new[]
                {
                    "stage_geometric_mean_performance_regression"
                }),
            "An above-limit geometric mean passed the replacement policy.");
    }

    private static void FormalSpillMatrixIsComplete()
    {
        var matrix = DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixCases;
        var expectedDensity = new HashSet<string>(StringComparer.Ordinal)
        {
            "balanced",
            "fact_hot_first",
            "diagnostic_hot_final",
            "combined_hot_middle"
        };
        Require(matrix.Count == 16,
            "The formal spill matrix no longer contains four density cells per lane count.");
        foreach (var laneCount in
            DocumentRangeV4SceneProfileV3ReplacementMatrix.RequiredLaneCounts)
        {
            var cells = matrix.Where(value => value.ExpectedLaneCount == laneCount)
                .ToArray();
            Require(cells.Length == 4 &&
                cells.Select(value => value.DensityClass)
                    .ToHashSet(StringComparer.Ordinal)
                    .SetEquals(expectedDensity),
                $"The {laneCount}-lane formal spill density coverage drifted.");
            Require(cells.All(value => value.HotLaneIndex == null ||
                    value.HotLaneIndex is >= 0 && value.HotLaneIndex < laneCount),
                $"The {laneCount}-lane formal spill matrix contains an invalid hot lane.");
            Require(cells.Single(value => value.DensityClass == "fact_hot_first")
                    .HotLaneIndex == 0 &&
                cells.Single(value => value.DensityClass == "diagnostic_hot_final")
                    .HotLaneIndex == laneCount - 1 &&
                cells.Single(value => value.DensityClass == "combined_hot_middle")
                    .HotLaneIndex == laneCount / 2,
                $"The {laneCount}-lane first/middle/final skew coverage drifted.");
            Require(
                DocumentRangeV4SceneProfileV3ReplacementMatrix
                    .SpillMatrixSourceBytes(laneCount) == laneCount * 16 * Mebibyte,
                $"The {laneCount}-lane spill source is not derived from an absolute range size.");
        }
        var spillAxes = DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixAxes;
        Require(spillAxes.TargetRangeBytes == 16 * Mebibyte &&
            spillAxes.BoundarySearchBeforeBytes == 4 * Mebibyte &&
            spillAxes.BoundarySearchAfterBytes == 4 * Mebibyte &&
            spillAxes.SmallTailBytes == 4 * Mebibyte &&
            spillAxes.MaximumMergedRangeBytes == 20 * Mebibyte &&
            DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixDocumentBytes ==
                64 * 1024 &&
            DocumentRangeV4SceneProfileV3ReplacementMatrix
                .SpillCapacityExternalReferencesPerDocument == 32 &&
            DocumentRangeV4SceneProfileV3ReplacementMatrix
                .SpillCapacityDiagnosticsPerDocument == 32,
            "The formal spill matrix absolute byte axes drifted.");
    }

    private static void FormalRunnerMappingIsFrozen()
    {
        foreach (var definition in
            DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixCases)
        {
            var workload =
                DocumentRangeV4SceneProfileV3CalibrationRunner.CreateSpillWorkload(
                    definition);
            Require(workload.SourceBytes ==
                    DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixSourceBytes(
                        definition.ExpectedLaneCount) &&
                workload.DocumentTargetBytes.SequenceEqual(new[] { 64 * 1024 }) &&
                workload.ExternalReferencesPerDocument ==
                    definition.BaseExternalReferencesPerDocument &&
                workload.DiagnosticsPerDocument ==
                    definition.BaseDiagnosticsPerDocument,
                $"The {definition.CaseId} formal workload mapping drifted.");
            var segments = workload.DensitySegments ??
                Array.Empty<DocumentRangeV4CalibrationDensitySegment>();
            if (definition.HotLaneIndex is not { } hotLane)
            {
                Require(segments.Count == 0,
                    $"The {definition.CaseId} balanced cell gained a hot segment.");
                continue;
            }
            var segment = segments.Single();
            Require(segment.StartByteInclusive == hotLane * 16 * Mebibyte &&
                segment.EndByteExclusive == (hotLane + 1L) * 16 * Mebibyte &&
                segment.ExternalReferencesPerDocument ==
                    definition.HotExternalReferencesPerDocument &&
                segment.DiagnosticsPerDocument ==
                    definition.HotDiagnosticsPerDocument,
                $"The {definition.CaseId} absolute hot segment drifted.");
        }

        var exact = DocumentRangeV4SceneProfileV3CalibrationRunner.MinimumSessionSpill(
            new[]
            {
                Lane(workerIndex: 0, writtenBytes: 10),
                Lane(workerIndex: 1, writtenBytes: 8),
                Lane(workerIndex: 2, writtenBytes: 9),
                Lane(workerIndex: 3, writtenBytes: 9)
            });
        Require(exact == 37,
            "The formal exact session-spill boundary is not minimal.");
        foreach (var laneCount in
            DocumentRangeV4SceneProfileV3ReplacementMatrix.RequiredLaneCounts)
        {
            var capacity = DocumentRangeV4SceneProfileV3CalibrationRunner
                .CreateSpillCapacityWorkload(laneCount);
            Require(capacity.SourceBytes == laneCount * 16 * Mebibyte &&
                capacity.ExternalReferencesPerDocument == 32 &&
                capacity.DiagnosticsPerDocument == 32 &&
                (capacity.DensitySegments?.Count ?? 0) == 0,
                $"The {laneCount}-lane capacity workload drifted.");
        }
        Require(
            DocumentRangeV4SceneProfileV3CalibrationRunner.Mode ==
                "document-range-v4-scene-profile-v3-generated-calibration" &&
            DocumentRangeV4SceneProfileV3CalibrationRunner.ReportSchema ==
                "unity-yaml-document-range-v4-scene-profile-v3-calibration-report-v2" &&
            DocumentRangeV4SceneProfileV3CalibrationReportWriter.JsonFileName ==
                "document-range-v4-scene-profile-v3-calibration.json" &&
            DocumentRangeV4SceneProfileV3CalibrationReportWriter.CandidateFileName ==
                "scene-profile-review-v3-candidate.json",
            "The formal v3 mode, report, or candidate identity drifted.");
    }

    private void CapacityBoundaryRemainsInsideProfileDomain()
    {
        var workload = DocumentRangeV4SceneProfileV3CalibrationRunner
            .CreateSpillCapacityWorkload(laneCount: 1) with
        {
            VariantId = "profile_v3_contract_capacity_profile_domain"
        };
        var lease = DocumentRangeV4GeneratedSourceLease.Acquire(corpusRoot, workload);
        try
        {
            var executor = new DocumentRangeV4CalibrationExecutor(
                options.ProjectRoot,
                "profile-v3-capacity-profile-domain-contract");
            DocumentRangeV4CalibrationExecutionProfile Profile(long spillBytes) => new(
                "generated-scene-profile-v3-capacity-contract",
                ProfileVersion: 3,
                ActivationThresholdBytes: 1,
                MaximumSessionSpillBytes: spillBytes,
                DeadlineMilliseconds: 600_000);

            var observed = executor.RunCell(
                lease.Source,
                DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixAxes,
                attemptsPerRoute: 1,
                Profile(8L * 1024 * Mebibyte));
            var exactBytes = DocumentRangeV4SceneProfileV3CalibrationRunner
                .MinimumSessionSpill(observed.V4Attempts.Single().LaneSpillReceipts);
            Require(observed.GateFailures.Count == 0 && exactBytes == 512 * 1024,
                "The compact capacity observation did not reach its exact boundary.");

            var exact = executor.RunCell(
                lease.Source,
                DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixAxes,
                attemptsPerRoute: 1,
                Profile(exactBytes));
            var oneByteOver = executor.RunCell(
                lease.Source,
                DocumentRangeV4SceneProfileV3ReplacementMatrix.SpillMatrixAxes,
                attemptsPerRoute: 1,
                Profile(exactBytes - 1));
            var exactAttempt = exact.V4Attempts.Single();
            var overAttempt = oneByteOver.V4Attempts.Single();
            Require(exact.GateFailures.Count == 0 && exactAttempt.Success &&
                !overAttempt.Success &&
                overAttempt.ErrorCode ==
                    DocumentRangeV4CapacityCodes.SpillCapacityExceeded &&
                overAttempt.Semantics.FactCount == 0 &&
                overAttempt.Semantics.DiagnosticCount == 0 &&
                overAttempt.TerminalOwnershipBalanced &&
                overAttempt.NoSharedDataPathWait &&
                overAttempt.LaneSpillReceipts.Single() is
                {
                    FailedReservationCount: 1,
                    Exhausted: true
                },
                "The compact one-byte capacity boundary did not fail closed.");
        }
        finally
        {
            var release = lease.Release();
            Require(release.SourceUnchanged && release.MetaUnchanged &&
                    release.DirectoryReleased && release.ErrorCode == null,
                "The compact capacity-domain source did not release cleanly.");
        }
    }

    private void GeneratedAttemptCapturesLaneSpills()
    {
        var workload = new DocumentRangeV4CalibrationWorkload(
            "lane_spill_receipt_capture",
            "profile_v3_contract_lane_spill_capture",
            SourceBytes: 8 * Mebibyte,
            DocumentTargetBytes: new[] { 64 * 1024 },
            ExternalReferencesPerDocument: 2,
            DiagnosticsPerDocument: 2,
            WorkerSkewMilliseconds: 1,
            SizeGrid: false,
            Specialized: true,
            BaselineFirst: true);
        var lease = DocumentRangeV4GeneratedSourceLease.Acquire(corpusRoot, workload);
        try
        {
            var axes = new DocumentRangeV4CalibrationAxes(
                TargetRangeBytes: 2 * Mebibyte,
                BoundarySearchBeforeBytes: 256 * 1024,
                BoundarySearchAfterBytes: 256 * 1024,
                SmallTailBytes: 512 * 1024,
                MaximumMergedRangeBytes: 2 * Mebibyte + 512 * 1024,
                WorkerBatchTargetBytes: 16 * 1024,
                WorkerBatchItemLimit: 256);
            var cell = new DocumentRangeV4CalibrationExecutor(
                options.ProjectRoot,
                "profile-v3-replacement-contract").RunCell(
                    lease.Source,
                    axes,
                    attemptsPerRoute: 1);
            var attempt = cell.V4Attempts.Single();
            Require(attempt.Success && cell.GateFailures.Count == 0,
                "The compact generated receipt attempt did not pass its v4 gates.");
            Require(attempt.FinalRangeCount > 1 &&
                attempt.LaneSpillReceipts.Count == attempt.FinalRangeCount,
                "The generated attempt did not retain one receipt per v4 lane.");
            Require(attempt.LaneSpillReceipts.Select(value => value.WorkerIndex)
                    .SequenceEqual(Enumerable.Range(0, attempt.FinalRangeCount)),
                "Generated lane spill receipts are not complete and ordered.");
            Require(attempt.LaneSpillReceipts.All(value =>
                    value.BudgetBytes > 0 &&
                    value.AttemptedReservationBytes == value.ReservedBytes &&
                    value.ReservedBytes == value.WrittenBytes &&
                    value.AttemptedItemCount == value.ReservedItemCount &&
                    value.ReservedItemCount == value.WrittenItemCount &&
                    value.FailedReservationCount == 0 && !value.Exhausted),
                "A successful generated lane retained an inconsistent spill receipt.");
            Require(attempt.LaneSpillReceipts.Sum(value => value.WrittenBytes) ==
                    attempt.SpillWriteBytes && attempt.SpillWriteBytes > 0,
                "Generated per-lane spill did not reconcile to the attempt total.");
            Require(cell.BaselineAttempts.All(value =>
                    value.LaneSpillReceipts.Count == 0),
                "A single-stream baseline unexpectedly retained v4 lane receipts.");
        }
        finally
        {
            var release = lease.Release();
            Require(release.SourceUnchanged && release.MetaUnchanged &&
                    release.DirectoryReleased && release.ErrorCode == null,
                "The compact generated receipt source did not release cleanly.");
        }
    }

    private void AbsoluteDensitySegmentHeatsOnlySelectedLane()
    {
        var workload = new DocumentRangeV4CalibrationWorkload(
            "absolute_density_segment",
            "profile_v3_contract_absolute_density_segment",
            SourceBytes: 4 * Mebibyte,
            DocumentTargetBytes: new[] { 64 * 1024 },
            ExternalReferencesPerDocument: 0,
            DiagnosticsPerDocument: 0,
            WorkerSkewMilliseconds: 2,
            SizeGrid: false,
            Specialized: true,
            BaselineFirst: true,
            DensitySegments: new[]
            {
                new DocumentRangeV4CalibrationDensitySegment(
                    StartByteInclusive: 2 * Mebibyte,
                    EndByteExclusive: 3 * Mebibyte,
                    ExternalReferencesPerDocument: 32,
                    DiagnosticsPerDocument: 16)
            });
        var lease = DocumentRangeV4GeneratedSourceLease.Acquire(corpusRoot, workload);
        try
        {
            Require(lease.Source.DocumentCount == 64 &&
                lease.Source.ExpectedFactCount == 512 &&
                lease.Source.ExpectedDiagnosticCount == 256,
                "The absolute density segment did not retain its exact generated oracle.");
            var axes = new DocumentRangeV4CalibrationAxes(
                TargetRangeBytes: Mebibyte,
                BoundarySearchBeforeBytes: 256 * 1024,
                BoundarySearchAfterBytes: 256 * 1024,
                SmallTailBytes: 256 * 1024,
                MaximumMergedRangeBytes: Mebibyte + 256 * 1024,
                WorkerBatchTargetBytes: 16 * 1024,
                WorkerBatchItemLimit: 256);
            var cell = new DocumentRangeV4CalibrationExecutor(
                options.ProjectRoot,
                "profile-v3-absolute-density-contract").RunCell(
                    lease.Source,
                    axes,
                    attemptsPerRoute: 1);
            var baseline = cell.BaselineAttempts.Single();
            var candidate = cell.V4Attempts.Single();
            Require(cell.GateFailures.Count == 0 && baseline.Success && candidate.Success,
                "The compact absolute density attempt did not pass its semantic gates.");
            Require(candidate.FinalRangeCount == 4 &&
                candidate.Semantics.FactCount == lease.Source.ExpectedFactCount &&
                candidate.Semantics.DiagnosticCount ==
                    lease.Source.ExpectedDiagnosticCount,
                "The compact absolute density attempt drifted from its exact oracle.");
            Require(candidate.LaneSpillReceipts.Count == 4 &&
                candidate.LaneSpillReceipts.Single(value => value.WorkerIndex == 2)
                    .WrittenItemCount > 0 &&
                candidate.LaneSpillReceipts.Where(value => value.WorkerIndex != 2)
                    .All(value => value.WrittenItemCount == 0 && value.WrittenBytes == 0),
                "Density escaped the selected absolute-byte lane.");
        }
        finally
        {
            var release = lease.Release();
            Require(release.SourceUnchanged && release.MetaUnchanged &&
                    release.DirectoryReleased && release.ErrorCode == null,
                "The compact absolute density source did not release cleanly.");
        }
    }

    private static void ReplacementUsesHotLane()
    {
        var proposal = BuildReplacement(CreateCell(
            "hot_lane_formula",
            1 * Mebibyte,
            1 * Mebibyte,
            7 * Mebibyte,
            1 * Mebibyte));
        var formula = RequiredFormula(proposal);
        var replacement = formula.ReplacementFormula ??
            throw new InvalidOperationException("The replacement formula receipt is absent.");
        Require(replacement.MaximumSuccessfulPerLaneSpillBytes == 7 * Mebibyte &&
            replacement.MaximumPerLaneSpillWorkerIndex == 2 &&
            formula.MaximumSuccessfulSpillWriteBytes == 10 * Mebibyte,
            "The replacement proposal selected aggregate spill instead of the hot lane.");
        Require(replacement.HeadroomPerLaneSpillBytes == 14 * Mebibyte &&
            replacement.ReviewedPerLaneSpillBytes == 14 * Mebibyte &&
            replacement.MinimumSessionSpillBytes == 448 * Mebibyte &&
            proposal.Candidate?.MaximumSessionSpillBytes == 448 * Mebibyte,
            "The replacement per-lane spill formula did not produce the reviewed session value.");
        Require(proposal.Candidate is
            {
                ProfileId: "generated-scene-profile-review-v3",
                ProfileVersion: 3
            },
            "The replacement proposal emitted the wrong profile identity.");
    }

    private static void RoundingOrderIsFrozen()
    {
        var proposal = BuildReplacement(CreateCell(
            "rounding_formula",
            Mebibyte + 1));
        var replacement = RequiredFormula(proposal).ReplacementFormula ??
            throw new InvalidOperationException("The replacement formula receipt is absent.");
        Require(replacement.HeadroomPerLaneSpillBytes == 2 * Mebibyte + 2 &&
            replacement.ReviewedPerLaneSpillBytes == 3 * Mebibyte &&
            replacement.MinimumSessionSpillBytes == 96 * Mebibyte,
            "Per-lane headroom was not applied before one-MiB rounding.");
    }

    private static void SessionSpillCoversRequiredPartitions()
    {
        var replacement = RequiredFormula(BuildReplacement(CreateCell(
                "partition_formula",
                1 * Mebibyte,
                7 * Mebibyte,
                1 * Mebibyte,
                1 * Mebibyte)))
            .ReplacementFormula ?? throw new InvalidOperationException(
                "The replacement formula receipt is absent.");
        foreach (var laneCount in
            DocumentRangeV4SceneProfileV3ReplacementMatrix.RequiredLaneCounts)
        {
            var budgets = Enumerable.Range(0, laneCount)
                .Select(index => DocumentRangeV4SpillPartition.BudgetForLane(
                    replacement.MinimumSessionSpillBytes,
                    laneCount,
                    index))
                .ToArray();
            Require(budgets.All(value => value >= replacement.ReviewedPerLaneSpillBytes),
                $"The {laneCount}-lane partition underfunded a reviewed lane.");
            Require(budgets.Aggregate(0L, (sum, value) => checked(sum + value)) ==
                    replacement.MinimumSessionSpillBytes,
                $"The {laneCount}-lane partition did not reconcile to the session budget.");
        }
    }

    private static void MalformedLaneReceiptsAreRejected()
    {
        var valid = CreateCell(
            "malformed_formula",
            1 * Mebibyte,
            2 * Mebibyte,
            1 * Mebibyte,
            1 * Mebibyte);
        var attempt = valid.V4Attempts.Single();
        var lanes = attempt.LaneSpillReceipts.ToArray();
        var malformed = new[]
        {
            valid with
            {
                V4Attempts = new[]
                {
                    attempt with { LaneSpillReceipts = lanes.Take(3).ToArray() }
                }
            },
            valid with
            {
                V4Attempts = new[]
                {
                    attempt with
                    {
                        LaneSpillReceipts = lanes.Select((value, index) =>
                                index == 1 ? value with { WorkerIndex = 0 } : value)
                            .ToArray()
                    }
                }
            },
            valid with
            {
                V4Attempts = new[]
                {
                    attempt with { SpillWriteBytes = attempt.SpillWriteBytes + 1 }
                }
            },
            valid with
            {
                V4Attempts = new[]
                {
                    attempt with
                    {
                        LaneSpillReceipts = lanes.Select((value, index) => index == 2
                                ? value with
                                {
                                    FailedReservationCount = 1,
                                    Exhausted = true
                                }
                                : value)
                            .ToArray()
                    }
                }
            }
        };
        foreach (var cell in malformed)
        {
            var proposal = BuildReplacement(cell);
            Require(proposal.Candidate == null &&
                proposal.Reasons.Contains(
                    "selected_profile_has_invalid_lane_spill_receipt",
                    StringComparer.Ordinal),
                "A malformed successful lane receipt emitted a replacement candidate.");
        }

        var zero = BuildReplacement(CreateCell("zero_spill_formula", 0, 0, 0, 0));
        Require(zero.Candidate == null && zero.Reasons.Contains(
                "selected_profile_has_no_positive_per_lane_spill",
                StringComparer.Ordinal),
            "A zero-spill selected matrix emitted a replacement candidate.");
    }

    private static void SpillOverflowIsFailClosed()
    {
        var proposal = BuildReplacement(CreateCell(
            "overflow_formula",
            long.MaxValue / 2 + 1));
        Require(proposal.Candidate == null && proposal.ResourceFormula == null &&
            proposal.Reasons.Contains(
                DocumentRangeV4ProfileException.InvalidProfileCode,
                StringComparer.Ordinal) &&
            proposal.Reasons.Contains("replacement_formula_overflow", StringComparer.Ordinal),
            "Replacement spill overflow did not fail closed without a candidate.");
    }

    private static void ReviewedDeadlineFormulaIsFrozen()
    {
        var minimum = RequiredFormula(BuildReplacement(WithWall(
            CreateCell("deadline_minimum_formula", Mebibyte),
            wallMicroseconds: 1)));
        var rounded = RequiredFormula(BuildReplacement(WithWall(
            CreateCell("deadline_rounding_formula", Mebibyte),
            wallMicroseconds: 7_500_001)));
        var maximum = RequiredFormula(BuildReplacement(WithWall(
            CreateCell("deadline_maximum_formula", Mebibyte),
            wallMicroseconds: 150_000_000)));
        Require(minimum.DeadlineMilliseconds == 30_000 &&
            rounded.DeadlineMilliseconds == 35_000 &&
            maximum.DeadlineMilliseconds == 600_000,
            "The reviewed deadline minimum, rounding, or engine maximum drifted.");
        Require(maximum.ReplacementFormula is
            {
                DeadlineHeadroomNumerator: 4,
                DeadlineHeadroomDenominator: 1,
                DeadlineRoundingQuantumMilliseconds: 5_000,
                MinimumReviewedDeadlineMilliseconds: 30_000,
                EngineMaximumDeadlineMilliseconds: 600_000
            },
            "The replacement deadline formula receipt omitted a reviewed input.");
    }

    private static void InvalidDeadlineIsFailClosed()
    {
        var above = BuildReplacement(WithWall(
            CreateCell("deadline_above_ceiling_formula", Mebibyte),
            wallMicroseconds: 150_000_001));
        Require(above.Candidate == null && above.ResourceFormula == null &&
            above.Reasons.Contains(
                DocumentRangeV4ProfileException.InvalidProfileCode,
                StringComparer.Ordinal) &&
            above.Reasons.Contains(
                "replacement_deadline_exceeds_engine_maximum",
                StringComparer.Ordinal),
            "An above-ceiling reviewed deadline emitted a replacement candidate.");

        var overflow = BuildReplacement(WithWall(
            CreateCell("deadline_overflow_formula", Mebibyte),
            wallMicroseconds: long.MaxValue / 4 + 1));
        Require(overflow.Candidate == null && overflow.ResourceFormula == null &&
            overflow.Reasons.Contains("replacement_formula_overflow", StringComparer.Ordinal),
            "Deadline headroom overflow did not fail closed without a candidate.");
    }

    private void CommandSurfaceRejectsDeadline()
    {
        try
        {
            _ = PocOptions.Parse(new[]
            {
                "--project-root",
                options.ProjectRoot,
                "--run-id",
                options.RunId,
                "--deadline-milliseconds",
                "600000"
            });
        }
        catch (ArgumentException exception)
            when (exception.Message.Contains("Unknown arguments", StringComparison.Ordinal))
        {
            return;
        }
        throw new InvalidOperationException(
            "The generic command surface accepted a raw deadline argument.");
    }

    private static void HistoricalV2BehaviorIsUnchanged()
    {
        var validated = DocumentRangeV4ProfileCodec.Validate(
            new DocumentRangeV4ProfileCandidate(
                DocumentRangeV4ProfileCodec.ProfileSchema,
                DocumentRangeV4ProfileCodec.ContractIdentity,
                "generated-scene-profile-review-v2",
                ProfileVersion: 2,
                Enabled: true,
                TargetRangeBytes: 134_217_728,
                BoundarySearchBeforeBytes: 33_554_432,
                BoundarySearchAfterBytes: 33_554_432,
                SmallTailBytes: 33_554_432,
                MaximumMergedRangeBytes: 167_772_160,
                DeadlineMilliseconds: 80_000,
                MaximumProcessWorkingSetBytes: 10_334_765_056,
                MaximumSessionSpillBytes: 33_554_432,
                WorkerBatchTargetBytes: 262_144,
                WorkerBatchItemLimit: 4096,
                PerLaneMemoryReservationBytes: 247_463_936,
                CoordinatorMemoryReservationBytes: 15_728_640,
                IntegrityMemoryReservationBytes: 1_048_576,
                ReductionMemoryReservationBytes: 968_884_224,
                new[]
                {
                    new DocumentRangeV4ProviderProfile(
                        DocumentRangeV4ProviderKinds.Scene,
                        Enabled: true,
                        ParallelActivationThresholdBytes: 268_435_456)
                }));
        Require(validated.ConfigurationHash ==
                "95fa2b200764b40e78dc4ca7de7aee48521cb7b12cba3d5f12ce98da37f288f2",
            "The locked v2 canonical profile hash changed.");

        var cell = CreateCell(
            "historical_total_spill_formula",
            1 * Mebibyte,
            1 * Mebibyte,
            7 * Mebibyte,
            1 * Mebibyte);
        var proposal = DocumentRangeV4CalibrationProposalFactory.Build(
            "historical_ready",
            "historical_stop",
            "generated-scene-profile-review-v2",
            profileVersion: 2,
            activationThresholdBytes: 256 * Mebibyte,
            cell.Axes,
            new[] { cell },
            Array.Empty<string>());
        Require(proposal.Candidate?.MaximumSessionSpillBytes == 32 * Mebibyte &&
                proposal.ResourceFormula?.ReplacementFormula == null,
            "The historical proposal path no longer uses its frozen total-spill formula.");
    }

    private static void ReceiptsAreGeneric()
    {
        var propertyNames = new[]
        {
            typeof(DocumentRangeV4CalibrationLaneSpillReceipt),
            typeof(DocumentRangeV4ReplacementFormulaReceipt),
            typeof(DocumentRangeV4SceneProfileV3ReplacementContractReport),
            typeof(DocumentRangeV4SceneProfileV3CalibrationReport)
        }.SelectMany(value => value.GetProperties())
            .Select(value => value.Name)
            .ToArray();
        Require(propertyNames.All(value =>
                !value.Contains("Path", StringComparison.Ordinal) &&
                !value.Contains("Content", StringComparison.Ordinal) &&
                !value.Contains("Guid", StringComparison.Ordinal)),
            "A replacement receipt exposes a source path, identity, or content.");
    }

    private static DocumentRangeV4ProfileProposal BuildReplacement(
        DocumentRangeV4CalibrationCell cell)
    {
        return DocumentRangeV4CalibrationProposalFactory.BuildReplacement(
            ReadyDecision,
            StopDecision,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileId,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileVersion,
            activationThresholdBytes: 256 * Mebibyte,
            cell.Axes,
            DocumentRangeV4SceneProfileV3ReplacementMatrix.FormulaInputs,
            new[] { cell },
            Array.Empty<string>());
    }

    private static DocumentRangeV4CalibrationLaneSpillReceipt Lane(
        int workerIndex,
        long writtenBytes)
    {
        return new DocumentRangeV4CalibrationLaneSpillReceipt(
            workerIndex,
            BudgetBytes: long.MaxValue,
            AttemptedReservationBytes: writtenBytes,
            ReservedBytes: writtenBytes,
            WrittenBytes: writtenBytes,
            AttemptedItemCount: 1,
            ReservedItemCount: 1,
            WrittenItemCount: 1,
            FailedReservationCount: 0,
            Exhausted: false);
    }

    private static DocumentRangeV4ResourceFormulaReceipt RequiredFormula(
        DocumentRangeV4ProfileProposal proposal)
    {
        Require(proposal.Candidate != null && proposal.ConfigurationHash is { Length: 64 },
            "The in-memory replacement proposal did not emit a valid candidate.");
        return proposal.ResourceFormula ?? throw new InvalidOperationException(
            "The in-memory replacement proposal omitted its formula receipt.");
    }

    private static DocumentRangeV4CalibrationCell CreateCell(
        string workloadVariantId,
        params long[] laneWrites)
    {
        if (laneWrites.Length == 0)
        {
            throw new ArgumentException("At least one lane is required.", nameof(laneWrites));
        }
        var axes = new DocumentRangeV4CalibrationAxes(
            TargetRangeBytes: 64 * Mebibyte,
            BoundarySearchBeforeBytes: 16 * Mebibyte,
            BoundarySearchAfterBytes: 16 * Mebibyte,
            SmallTailBytes: 32 * Mebibyte,
            MaximumMergedRangeBytes: 96 * Mebibyte,
            WorkerBatchTargetBytes: 64 * 1024,
            WorkerBatchItemLimit: 1024);
        var laneReceipts = laneWrites.Select((written, index) =>
                new DocumentRangeV4CalibrationLaneSpillReceipt(
                    index,
                    BudgetBytes: long.MaxValue,
                    AttemptedReservationBytes: written,
                    ReservedBytes: written,
                    WrittenBytes: written,
                    AttemptedItemCount: written == 0 ? 0 : 1,
                    ReservedItemCount: written == 0 ? 0 : 1,
                    WrittenItemCount: written == 0 ? 0 : 1,
                    FailedReservationCount: 0,
                    Exhausted: false))
            .ToArray();
        var spillTotal = laneWrites.Aggregate(
            0L,
            (sum, value) => checked(sum + value));
        var semantics = new DocumentRangeV4CalibrationSemanticReceipt(
            Success: true,
            DocumentCount: laneWrites.Length,
            PhysicalLineCount: laneWrites.Length * 4L,
            FactCount: laneWrites.Length,
            DiagnosticCount: laneWrites.Length,
            SourceSha256: new string('a', 64),
            FactSha256: new string('b', 64),
            DiagnosticSha256: new string('c', 64),
            ErrorCode: null,
            ErrorMessage: null);
        var phases = new DocumentRangeV4CalibrationPhaseReceipt(
            PlanningMicroseconds: 100,
            ParserSpanMicroseconds: 2_000,
            ParserOverlapMicroseconds: laneWrites.Length > 1 ? 1_000 : 0,
            MaximumConcurrentParsers: Math.Min(2, laneWrites.Length),
            IntegrityMicroseconds: 100,
            ReductionMicroseconds: 100,
            MaximumWorkerThreadAllocatedBytes: Mebibyte,
            TotalWorkerThreadAllocatedBytes: laneWrites.Length * Mebibyte,
            IntegrityThreadAllocatedBytes: Mebibyte,
            ReductionThreadAllocatedBytes: Mebibyte);
        var process = new DocumentRangeV4CalibrationProcessReceipt(
            WallMicroseconds: 5_000_000,
            ProcessCpuMilliseconds: 100,
            StartingWorkingSetBytes: 32 * Mebibyte,
            PeakWorkingSetBytes: 64 * Mebibyte,
            ManagedAllocatedBytes: (laneWrites.Length + 2L) * Mebibyte,
            Gen0Collections: 1,
            Gen1Collections: 0,
            Gen2Collections: 0,
            LohSizeBeforeBytes: 0,
            LohSizeAfterBytes: 0,
            ProcessIoAvailable: false,
            ProcessReadBytes: null,
            ProcessWriteBytes: null,
            ProcessReadOperations: null,
            ProcessWriteOperations: null,
            WorkingSetSampleCount: 1);
        var attempt = new DocumentRangeV4CalibrationAttempt(
            "document_range_v4",
            "first_touch",
            "cold",
            AttemptNumber: 1,
            CompleteFileDeadlineMilliseconds: 600_000,
            Success: true,
            ErrorCode: null,
            ErrorMessage: null,
            FinalRangeCount: laneWrites.Length,
            LogicalProbeBytes: 1024,
            LogicalSourceReadAmplification: 2,
            SpillWriteBytes: spillTotal,
            SpillReplayBytes: spillTotal,
            laneReceipts,
            SourceUnchanged: true,
            MetaUnchanged: true,
            TerminalOwnershipBalanced: true,
            NoSharedDataPathWait: true,
            semantics,
            phases,
            process);
        var workload = new DocumentRangeV4CalibrationWorkload(
            "replacement_formula_fixture",
            workloadVariantId,
            SourceBytes: 256 * Mebibyte,
            DocumentTargetBytes: new[] { 64 * 1024 },
            ExternalReferencesPerDocument: 1,
            DiagnosticsPerDocument: 1,
            WorkerSkewMilliseconds: 0,
            SizeGrid: false,
            Specialized: true,
            BaselineFirst: true);
        return new DocumentRangeV4CalibrationCell(
            workload,
            axes,
            PlanSucceeded: true,
            PlanErrorCode: null,
            PlanErrorMessage: null,
            PlannedRangeCount: laneWrites.Length,
            UniqueProbeBytes: 1024,
            BaselineAttempts: Array.Empty<DocumentRangeV4CalibrationAttempt>(),
            V4Attempts: new[] { attempt },
            WarmWallRatio: 0.8,
            GateFailures: Array.Empty<string>());
    }

    private static DocumentRangeV4CalibrationCell WithWall(
        DocumentRangeV4CalibrationCell cell,
        long wallMicroseconds)
    {
        var attempts = cell.V4Attempts.Select(attempt => attempt with
            {
                Process = attempt.Process with { WallMicroseconds = wallMicroseconds }
            })
            .ToArray();
        return cell with { V4Attempts = attempts };
    }

    private static long ToMicroseconds(Stopwatch stopwatch)
    {
        return checked(stopwatch.ElapsedTicks * 1_000_000L / Stopwatch.Frequency);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
