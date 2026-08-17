using System.Diagnostics;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4LaneStepMeasurementContractRunner
{
    private const string SuiteRevision =
        "unity-yaml-document-range-v4-four-to-five-lane-measurement-contract-slice-1";
    private const string ReportSchema =
        "unity-yaml-document-range-v4-four-to-five-lane-measurement-contract-report-v1";
    private const string ReadyDecision =
        "ready_for_document_range_v4_four_to_five_lane_generated_measurement";
    private const string StopDecision =
        "stop_document_range_v4_four_to_five_lane_measurement_contract_failure";
    private const long Mebibyte = 1024 * 1024;

    private PocOptions options = null!;
    private string corpusRoot = string.Empty;

    public int Run(PocOptions value)
    {
        ArgumentNullException.ThrowIfNull(value);
        options = value;
        var started = DateTimeOffset.UtcNow;
        corpusRoot = options.CreateDocumentRangeV4LaneStepMeasurementContractCorpusRunRoot();
        var fixtures = RunFixtures();
        var passed = fixtures.Count(value => value.Passed);
        var decision = passed == fixtures.Count ? ReadyDecision : StopDecision;
        var report = new DocumentRangeV4LaneStepMeasurementContractReport(
            ReportSchema,
            SuiteRevision,
            DocumentRangeV4LaneStepMeasurementMatrix.ContractIdentity,
            DocumentRangeV4LaneStepMeasurementMatrix.MatrixIdentity,
            options.RunId,
            started,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ??
                "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ??
                "unknown",
            decision,
            fixtures,
            FullMeasurementExecuted: false,
            RepresentativeSourceExecuted: false,
            UnityExecuted: false,
            ProfileCandidateEmitted: false,
            FiveParserExperimentExecuted: false,
            "This compact generated-only suite freezes the single controlled " +
            "variable, exact four- and five-lane planning, balanced paired order, " +
            "same-source semantics, non-adjudicating statistics, and safety and " +
            "cleanup boundaries. Its compact source and reports remain below the " +
            "selected output project's Library/ResDB. It does not execute the 640 " +
            "MiB measurement, read Assets, Packages, or a representative source, " +
            "start Unity, call AssetDatabase, emit a profile candidate, use network " +
            "access, or modify project or user configuration.");
        var reportRoot =
            options.CreateDocumentRangeV4LaneStepMeasurementContractReportRunRoot();
        DocumentRangeV4LaneStepMeasurementContractReportWriter.Write(
            reportRoot,
            report);

        Console.WriteLine(
            $"Document-range v4 four-to-five lane fixtures: " +
            $"{passed}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine("Full measurement executed: false");
        Console.WriteLine("Five Parser experiment executed: false");
        Console.WriteLine("Representative source executed: false");
        Console.WriteLine("Unity executed: false");
        Console.WriteLine("Profile candidate emitted: false");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(reportRoot,
                DocumentRangeV4LaneStepMeasurementContractReportWriter.JsonFileName)}");
        return passed == fixtures.Count ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunFixtures()
    {
        return new (string Name, Action Test)[]
        {
            ("measurement_identity_source_and_treatments_are_frozen", MatrixIsFrozen),
            ("target_range_bytes_is_the_only_external_treatment_difference",
                OnlyTargetRangeBytesDiffers),
            ("first_touch_and_warm_pair_schedule_is_balanced", ScheduleIsFrozen),
            ("performance_results_are_measurement_not_adjudication",
                PerformanceDoesNotAdjudicate),
            ("compact_same_source_execution_produces_exact_four_and_five_lanes",
                CompactControlledExecution),
            ("safety_failures_stop_but_ordinary_route_failures_continue",
                SafetyClassificationIsFrozen),
            ("command_surface_rejects_worker_parser_and_axis_overrides",
                RuntimeTuningIsRejected),
            ("report_surface_is_generic_and_historical_identity_is_unchanged",
                ReceiptSurfaceIsGeneric)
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

    private static void MatrixIsFrozen()
    {
        var four = DocumentRangeV4LaneStepMeasurementMatrix.FourLane;
        var five = DocumentRangeV4LaneStepMeasurementMatrix.FiveLane;
        Require(
            DocumentRangeV4LaneStepMeasurementMatrix.ContractIdentity ==
                "unity-yaml-document-range-v4-four-to-five-lane-measurement/v1" &&
            DocumentRangeV4LaneStepMeasurementMatrix.MatrixIdentity ==
                "unity-yaml-document-range-v4-four-to-five-lane-measurement-matrix/v1" &&
            DocumentRangeV4LaneStepMeasurementMatrix.SourceBytes == 640 * Mebibyte &&
            DocumentRangeV4LaneStepMeasurementMatrix
                .CompleteFileDeadlineMilliseconds == 600_000 &&
            DocumentRangeV4LaneStepMeasurementMatrix.StructuralLaneLimit == 32,
            "The measurement identity, source size, or safety boundary drifted.");
        Require(four.ExpectedLaneCount == 4 && five.ExpectedLaneCount == 5 &&
            four.Axes.TargetRangeBytes == 160 * Mebibyte &&
            five.Axes.TargetRangeBytes == 128 * Mebibyte,
            "The four-to-five treatment mapping drifted.");
        var cells = DocumentRangeV4LaneStepMeasurementMatrix.Cells;
        Require(cells.Count == 2 &&
            cells.All(value => value.SourceBytes == 640 * Mebibyte) &&
            cells.Select(value => value.WorkloadClass)
                .ToHashSet(StringComparer.Ordinal)
                .SetEquals(new[]
                {
                    "low_reference_and_diagnostic_density",
                    "high_reference_and_diagnostic_density_with_worker_skew"
                }),
            "The same-size two-workload matrix drifted.");
    }

    private static void OnlyTargetRangeBytesDiffers()
    {
        var four = DocumentRangeV4LaneStepMeasurementMatrix.FourLane.Axes;
        var five = DocumentRangeV4LaneStepMeasurementMatrix.FiveLane.Axes;
        Require(
            DocumentRangeV4LaneStepMeasurementMatrix.OnlyTargetRangeBytesDiffers(
                four,
                five),
            "The treatments differ outside target_range_bytes.");
        var equalized = five with { TargetRangeBytes = four.TargetRangeBytes };
        Require(equalized == four,
            "Equal target_range_bytes did not make the treatment axes identical.");
        var fourProfile = DocumentRangeV4CalibrationGeneratedData.CreateProbeProfile(
            four,
            activationThresholdBytes: 1,
            maximumSessionSpillBytes: 8L * 1024 * Mebibyte,
            deadlineMilliseconds: 600_000,
            profileId: "generated-four-to-five-lane-contract-validation",
            profileVersion: 1);
        var fiveProfile = DocumentRangeV4CalibrationGeneratedData.CreateProbeProfile(
            five,
            activationThresholdBytes: 1,
            maximumSessionSpillBytes: 8L * 1024 * Mebibyte,
            deadlineMilliseconds: 600_000,
            profileId: "generated-four-to-five-lane-contract-validation",
            profileVersion: 1);
        Require(fourProfile.Profile.TargetRangeBytes == 160 * Mebibyte &&
                fiveProfile.Profile.TargetRangeBytes == 128 * Mebibyte,
            "A frozen formal treatment is not a valid v4 profile.");
    }

    private static void ScheduleIsFrozen()
    {
        var schedule = DocumentRangeV4LaneStepMeasurementMatrix.Schedule;
        Require(schedule.Count == 5 &&
            schedule.Select(value => value.PairNumber)
                .SequenceEqual(new[] { 1, 2, 3, 4, 5 }) &&
            schedule.Select(value => value.CacheClass)
                .SequenceEqual(new[]
                {
                    "first_touch", "warm", "warm", "warm", "warm"
                }) &&
            schedule.Select(value => value.PairOrder)
                .SequenceEqual(new[] { "AB", "AB", "BA", "BA", "AB" }) &&
            schedule.Skip(1).Count(value => value.PairOrder == "AB") == 2 &&
            schedule.Skip(1).Count(value => value.PairOrder == "BA") == 2,
            "The balanced AB/BA schedule drifted.");
    }

    private static void PerformanceDoesNotAdjudicate()
    {
        var definition = DocumentRangeV4LaneStepMeasurementMatrix.Cells[0];
        var receipt = new DocumentRangeV4LaneStepMeasurementCellReceipt(
            definition,
            new string('a', 64),
            GeneratedDocumentCount: 1,
            ExpectedFactCount: 1,
            ExpectedDiagnosticCount: 1,
            FourLanePlanSucceeded: true,
            FourLanePlannedRangeCount: 4,
            FourLaneUniqueProbeBytes: 1,
            FiveLanePlanSucceeded: true,
            FiveLanePlannedRangeCount: 5,
            FiveLaneUniqueProbeBytes: 1,
            OrderedAttempts: Array.Empty<DocumentRangeV4CalibrationScheduledAttempt>(),
            PairReceipts: Array.Empty<DocumentRangeV4LaneStepPairReceipt>(),
            RouteSummaries: Array.Empty<DocumentRangeV4CrossoverRouteSummary>(),
            WarmPairedRatioDistribution:
                DocumentRangeV4CrossoverMeasurementAnalysis.Distribution(
                    new[] { 1.8, 0.7, 1.4, 0.9 }),
            RouteFailures: Array.Empty<string>(),
            SafetyFailures: Array.Empty<string>(),
            TelemetryFailures: Array.Empty<string>());
        Require(
            DocumentRangeV4LaneStepMeasurementAnalysis.CompletedStatus(
                new[] { receipt }) ==
                    DocumentRangeV4CrossoverMeasurementCodes.Completed,
            "A slower treatment incorrectly adjudicated the measurement.");
        var routeFailure = receipt with
        {
            RouteFailures = new[] { "pair_2_semantic_parity" }
        };
        Require(
            DocumentRangeV4LaneStepMeasurementAnalysis.CompletedStatus(
                new[] { routeFailure }) ==
                    DocumentRangeV4CrossoverMeasurementCodes
                        .CompletedWithRouteFailures,
            "An ordinary route failure did not remain measurable.");
    }

    private void CompactControlledExecution()
    {
        var definition = new DocumentRangeV4LaneStepMeasurementCellDefinition(
            "compact_controlled",
            "compact_same_source",
            SourceBytes: 20 * Mebibyte,
            DocumentTargetBytes: new[] { 64 * 1024 },
            ExternalReferencesPerDocument: 1,
            DiagnosticsPerDocument: 1,
            WorkerSkewMilliseconds: 1);
        var workload = DocumentRangeV4LaneStepMeasurementMatrix.CreateWorkload(definition);
        var lease = DocumentRangeV4GeneratedSourceLease.Acquire(corpusRoot, workload);
        try
        {
            var fourAxes = new DocumentRangeV4CalibrationAxes(
                TargetRangeBytes: 5 * Mebibyte,
                BoundarySearchBeforeBytes: 1 * Mebibyte,
                BoundarySearchAfterBytes: 1 * Mebibyte,
                SmallTailBytes: 2 * Mebibyte,
                MaximumMergedRangeBytes: 6 * Mebibyte,
                WorkerBatchTargetBytes: 16 * 1024,
                WorkerBatchItemLimit: 256);
            var fiveAxes = fourAxes with { TargetRangeBytes = 4 * Mebibyte };
            Require(
                DocumentRangeV4LaneStepMeasurementMatrix.OnlyTargetRangeBytesDiffers(
                    fourAxes,
                    fiveAxes),
                "The compact treatments differ outside target_range_bytes.");
            var scheduled = DocumentRangeV4LaneStepExecutor.Run(
                new DocumentRangeV4CalibrationExecutor(
                    options.ProjectRoot,
                    "four-to-five-lane-contract"),
                lease.Source,
                fourAxes,
                fiveAxes,
                DocumentRangeV4LaneStepMeasurementMatrix.Schedule,
                new DocumentRangeV4CalibrationExecutionProfile(
                    "generated-four-to-five-lane-contract",
                    ProfileVersion: 1,
                    ActivationThresholdBytes: 1,
                    MaximumSessionSpillBytes: 1024L * Mebibyte,
                    DeadlineMilliseconds: 600_000),
                DocumentRangeV4LaneStepMeasurementAnalysis.ShouldStopAfterAttempt);
            var receipt = DocumentRangeV4LaneStepMeasurementAnalysis.BuildCell(
                definition,
                lease.Source,
                scheduled);
            var expectedRoutes = new[]
            {
                DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute,
                DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute,
                DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute,
                DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute,
                DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute,
                DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute,
                DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute,
                DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute,
                DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute,
                DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute
            };
            Require(scheduled.OrderedAttempts.Count == 10 &&
                scheduled.OrderedAttempts.Select(value => value.Attempt.Route)
                    .SequenceEqual(expectedRoutes) &&
                scheduled.FourLanePlanning.Receipt.FinalRangeCount == 4 &&
                scheduled.FiveLanePlanning.Receipt.FinalRangeCount == 5 &&
                scheduled.OrderedAttempts.Where(value => value.Attempt.Route ==
                        DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute)
                    .All(value => value.Attempt.Success &&
                        value.Attempt.FinalRangeCount == 4 &&
                        value.Attempt.Phases.MaximumConcurrentParsers == 4) &&
                scheduled.OrderedAttempts.Where(value => value.Attempt.Route ==
                        DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute)
                    .All(value => value.Attempt.Success &&
                        value.Attempt.FinalRangeCount == 5 &&
                        value.Attempt.Phases.MaximumConcurrentParsers == 5) &&
                receipt.PairReceipts.Count == 5 &&
                receipt.WarmPairedRatioDistribution.SampleCount == 4 &&
                receipt.RouteFailures.Count == 0 &&
                receipt.SafetyFailures.Count == 0 &&
                receipt.TelemetryFailures.Count == 0,
                "The compact controlled execution did not preserve exact 4/5 lanes.");
        }
        finally
        {
            var release = lease.Release();
            Require(release.SourceUnchanged && release.MetaUnchanged &&
                    release.DirectoryReleased && release.ErrorCode == null,
                "The compact controlled source did not release cleanly.");
        }
    }

    private static void SafetyClassificationIsFrozen()
    {
        Require(
            DocumentRangeV4LaneStepMeasurementAnalysis.ShouldStopAfterAttempt(
                Attempt(
                    success: false,
                    DocumentRangeV4CapacityCodes.FileTimeout,
                    terminalOwnershipBalanced: true,
                    factCount: 0)) &&
            DocumentRangeV4LaneStepMeasurementAnalysis.ShouldStopAfterAttempt(
                Attempt(
                    success: false,
                    "parser_failed",
                    terminalOwnershipBalanced: false,
                    factCount: 0)) &&
            DocumentRangeV4LaneStepMeasurementAnalysis.ShouldStopAfterAttempt(
                Attempt(
                    success: false,
                    "parser_failed",
                    terminalOwnershipBalanced: true,
                    factCount: 1)) &&
            !DocumentRangeV4LaneStepMeasurementAnalysis.ShouldStopAfterAttempt(
                Attempt(
                    success: false,
                    "parser_failed",
                    terminalOwnershipBalanced: true,
                    factCount: 0)),
            "Safety and ordinary route failures are not separated correctly.");
    }

    private static void RuntimeTuningIsRejected()
    {
        foreach (var option in new[]
        {
            "--deadline-milliseconds",
            "--worker-count",
            "--parser-count",
            "--target-range-bytes"
        })
        {
            var rejected = false;
            try
            {
                _ = PocOptions.Parse(new[]
                {
                    "--project-root", Path.GetTempPath(),
                    "--run-id", "20260806T000000000Z",
                    option, "1"
                });
            }
            catch (ArgumentException exception)
            {
                rejected = exception.Message.Contains(
                    "Unknown arguments",
                    StringComparison.Ordinal);
            }
            Require(rejected, $"The command surface accepted {option}.");
        }
    }

    private static void ReceiptSurfaceIsGeneric()
    {
        var names = typeof(DocumentRangeV4LaneStepMeasurementReport).GetProperties()
            .Concat(typeof(DocumentRangeV4LaneStepMeasurementCellReceipt).GetProperties())
            .Concat(typeof(DocumentRangeV4LaneStepMeasurementCellDefinition).GetProperties())
            .Select(value => value.Name)
            .ToArray();
        Require(!names.Any(value =>
                value.Contains("SourcePath", StringComparison.Ordinal) ||
                value.Contains("SourceContent", StringComparison.Ordinal) ||
                value.Contains("Consumer", StringComparison.Ordinal)),
            "A measurement receipt exposes source path, content, or consumer fields.");
        Require(DocumentRangeV4LaneStepMeasurementRunner.ContractMode ==
                "document-range-v4-four-to-five-lane-measurement-contract" &&
            DocumentRangeV4LaneStepMeasurementRunner.MeasurementMode ==
                "document-range-v4-four-to-five-lane-measurement" &&
            DocumentRangeV4LaneStepMeasurementRunner.ReportSchema ==
                "unity-yaml-document-range-v4-four-to-five-lane-measurement-report-v1" &&
            DocumentRangeV4CrossoverMeasurementRunner.MeasurementMode ==
                "document-range-v4-crossover-measurement" &&
            DocumentRangeV4CrossoverMeasurementRunner.ReportSchema ==
                "unity-yaml-document-range-v4-crossover-measurement-report-v1",
            "The new or historical measurement identity drifted.");
    }

    private static DocumentRangeV4CalibrationAttempt Attempt(
        bool success,
        string? errorCode,
        bool terminalOwnershipBalanced,
        int factCount)
    {
        var semantics = new DocumentRangeV4CalibrationSemanticReceipt(
            success,
            DocumentCount: success ? 1 : 0,
            PhysicalLineCount: success ? 4 : 0,
            factCount,
            DiagnosticCount: 0,
            SourceSha256: success ? new string('a', 64) : null,
            FactSha256: success ? new string('b', 64) : null,
            DiagnosticSha256: success ? new string('c', 64) : null,
            errorCode,
            ErrorMessage: null);
        return new DocumentRangeV4CalibrationAttempt(
            DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute,
            "warm",
            "warm",
            AttemptNumber: 2,
            CompleteFileDeadlineMilliseconds: 600_000,
            success,
            errorCode,
            ErrorMessage: null,
            FinalRangeCount: 4,
            LogicalProbeBytes: 1,
            LogicalSourceReadAmplification: 2,
            SpillWriteBytes: 0,
            SpillReplayBytes: 0,
            LaneSpillReceipts:
                Array.Empty<DocumentRangeV4CalibrationLaneSpillReceipt>(),
            SourceUnchanged: true,
            MetaUnchanged: true,
            terminalOwnershipBalanced,
            NoSharedDataPathWait: true,
            semantics,
            new DocumentRangeV4CalibrationPhaseReceipt(
                PlanningMicroseconds: 1,
                ParserSpanMicroseconds: 1,
                ParserOverlapMicroseconds: 1,
                MaximumConcurrentParsers: 4,
                IntegrityMicroseconds: 1,
                ReductionMicroseconds: 1,
                MaximumWorkerThreadAllocatedBytes: 1,
                TotalWorkerThreadAllocatedBytes: 4,
                IntegrityThreadAllocatedBytes: 1,
                ReductionThreadAllocatedBytes: 1),
            new DocumentRangeV4CalibrationProcessReceipt(
                WallMicroseconds: 10,
                ProcessCpuMilliseconds: 1,
                StartingWorkingSetBytes: 1,
                PeakWorkingSetBytes: 2,
                ManagedAllocatedBytes: 1,
                Gen0Collections: 0,
                Gen1Collections: 0,
                Gen2Collections: 0,
                LohSizeBeforeBytes: 0,
                LohSizeAfterBytes: 0,
                ProcessIoAvailable: false,
                ProcessReadBytes: null,
                ProcessWriteBytes: null,
                ProcessReadOperations: null,
                ProcessWriteOperations: null,
                WorkingSetSampleCount: 1));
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
