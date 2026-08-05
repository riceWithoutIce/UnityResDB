using System.Diagnostics;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4CrossoverMeasurementContractRunner
{
    private const string SuiteRevision =
        "unity-yaml-document-range-v4-crossover-measurement-contract-slice-1";
    private const string ReportSchema =
        "unity-yaml-document-range-v4-crossover-measurement-contract-report-v1";
    private const string ReadyDecision =
        "ready_for_document_range_v4_crossover_generated_measurement";
    private const string StopDecision =
        "stop_document_range_v4_crossover_measurement_contract_failure";
    private const long Mebibyte = 1024 * 1024;

    private PocOptions options = null!;
    private string corpusRoot = string.Empty;

    public int Run(PocOptions value)
    {
        ArgumentNullException.ThrowIfNull(value);
        options = value;
        var started = DateTimeOffset.UtcNow;
        corpusRoot = options.CreateDocumentRangeV4CrossoverMeasurementContractCorpusRunRoot();
        var fixtures = RunFixtures();
        var passed = fixtures.Count(value => value.Passed);
        var decision = passed == fixtures.Count ? ReadyDecision : StopDecision;
        var report = new DocumentRangeV4CrossoverMeasurementContractReport(
            ReportSchema,
            SuiteRevision,
            DocumentRangeV4CrossoverMeasurementMatrix.ContractIdentity,
            DocumentRangeV4CrossoverMeasurementMatrix.MatrixIdentity,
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
            "This compact generated-only suite validates the fixed crossover matrix, " +
            "balanced paired ordering, ordered attempt telemetry, non-adjudicating " +
            "statistics, and safety-stop classification. Its generated source and " +
            "reports remain below the selected output project's Library/ResDB. It " +
            "does not execute the 256 MiB through 2047 MiB measurement matrix, read " +
            "Assets, Packages, or a representative source, start Unity, call " +
            "AssetDatabase, emit a profile candidate, use network access, or modify " +
            "project or user configuration.");
        var reportRoot =
            options.CreateDocumentRangeV4CrossoverMeasurementContractReportRunRoot();
        DocumentRangeV4CrossoverMeasurementContractReportWriter.Write(
            reportRoot,
            report);

        Console.WriteLine(
            $"Document-range v4 crossover measurement fixtures: " +
            $"{passed}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine("Full measurement executed: false");
        Console.WriteLine("Representative source executed: false");
        Console.WriteLine("Unity executed: false");
        Console.WriteLine("Profile candidate emitted: false");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(reportRoot,
                DocumentRangeV4CrossoverMeasurementContractReportWriter.JsonFileName)}");
        return passed == fixtures.Count ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunFixtures()
    {
        return new (string Name, Action Test)[]
        {
            ("measurement_identity_matrix_and_axes_are_frozen", MatrixIsFrozen),
            ("first_touch_and_warm_pair_schedule_is_balanced", ScheduleIsFrozen),
            ("distribution_retains_median_extrema_and_dispersion",
                DistributionIsComplete),
            ("ordinary_performance_results_do_not_adjudicate_the_route",
                PerformanceDoesNotAdjudicate),
            ("deadline_resource_partial_commit_and_cleanup_stop_immediately",
                SafetyStopsAreFrozen),
            ("scheduled_executor_records_exact_order_and_complete_semantics",
                ScheduledExecutorIsComplete),
            ("command_surface_rejects_runtime_tuning", RuntimeTuningIsRejected),
            ("measurement_receipts_exclude_source_path_and_content_fields",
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
        Require(
            DocumentRangeV4CrossoverMeasurementMatrix.ContractIdentity ==
                "unity-yaml-document-range-v4-crossover-measurement/v1" &&
            DocumentRangeV4CrossoverMeasurementMatrix.MatrixIdentity ==
                "unity-yaml-document-range-v4-crossover-measurement-matrix/v1" &&
            DocumentRangeV4CrossoverMeasurementMatrix
                .CompleteFileDeadlineMilliseconds == 600_000 &&
            DocumentRangeV4CrossoverMeasurementMatrix.StructuralLaneLimit == 32,
            "The measurement identity or engine safety boundary drifted.");
        var cells = DocumentRangeV4CrossoverMeasurementMatrix.Cells;
        Require(cells.Count == 8 &&
            cells.Select(value => value.SourceBytes).Distinct().SequenceEqual(new[]
            {
                256 * Mebibyte,
                512 * Mebibyte,
                1024 * Mebibyte,
                2047 * Mebibyte
            }) &&
            cells.GroupBy(value => value.SourceBytes).All(value => value.Count() == 2) &&
            cells.Select(value => value.ExpectedLaneCount).Distinct()
                .SequenceEqual(new[] { 2, 4, 8, 16 }),
            "The four-size, two-workload measurement matrix drifted.");
        foreach (var group in cells.GroupBy(value => value.SourceBytes))
        {
            Require(group.Select(value => value.WorkloadClass)
                    .ToHashSet(StringComparer.Ordinal)
                    .SetEquals(new[]
                    {
                        "low_reference_and_diagnostic_density",
                        "high_reference_and_diagnostic_density_with_worker_skew"
                    }),
                "A size class does not contain both reviewed workloads.");
        }
        Require(DocumentRangeV4CrossoverMeasurementMatrix.Axes ==
                DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateAxes,
            "The measurement changed the existing v4 route axes.");
    }

    private static void ScheduleIsFrozen()
    {
        var schedule = DocumentRangeV4CrossoverMeasurementMatrix.Schedule;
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
            "The AB/BA paired measurement schedule drifted.");
    }

    private static void DistributionIsComplete()
    {
        var values = DocumentRangeV4CrossoverMeasurementAnalysis.Distribution(
            new[] { 0.8, 1.0, 1.2, 1.4 });
        Require(values.SampleCount == 4 && values.Median == 1.1 &&
            values.Minimum == 0.8 && values.Maximum == 1.4 &&
            Math.Abs(values.MedianAbsoluteDeviation!.Value - 0.2) < 0.000001 &&
            Math.Abs(values.RelativeSpan!.Value - (0.6 / 1.1)) < 0.000001,
            "The paired distribution omitted its median, extrema, or dispersion.");
        var empty = DocumentRangeV4CrossoverMeasurementAnalysis.Distribution(
            Array.Empty<double>());
        Require(empty.SampleCount == 0 && empty.Median == null &&
            empty.Minimum == null && empty.Maximum == null &&
            empty.MedianAbsoluteDeviation == null && empty.RelativeSpan == null,
            "An empty distribution emitted invented data.");
    }

    private static void PerformanceDoesNotAdjudicate()
    {
        var receipt = EmptyCellReceipt() with
        {
            WarmPairedRatioDistribution =
                DocumentRangeV4CrossoverMeasurementAnalysis.Distribution(
                    new[] { 1.30, 0.70, 1.15, 0.95 })
        };
        Require(
            DocumentRangeV4CrossoverMeasurementAnalysis.CompletedStatus(
                new[] { receipt }) ==
                    DocumentRangeV4CrossoverMeasurementCodes.Completed,
            "An ordinary performance result blocked the measurement route.");
        var routeFailure = receipt with
        {
            RouteFailures = new[] { "semantic_parity" }
        };
        Require(
            DocumentRangeV4CrossoverMeasurementAnalysis.CompletedStatus(
                new[] { routeFailure }) ==
                    DocumentRangeV4CrossoverMeasurementCodes
                        .CompletedWithRouteFailures,
            "An ordinary route failure did not retain a valid measurement status.");
    }

    private static void SafetyStopsAreFrozen()
    {
        Require(DocumentRangeV4CrossoverMeasurementAnalysis.ShouldStopAfterAttempt(
                Attempt(
                    success: false,
                    DocumentRangeV4CapacityCodes.FileTimeout,
                    terminalOwnershipBalanced: true,
                    factCount: 0)) &&
            DocumentRangeV4CrossoverMeasurementAnalysis.ShouldStopAfterAttempt(
                Attempt(
                    success: false,
                    DocumentRangeV4CapacityCodes.ResourceAdmissionFailed,
                    terminalOwnershipBalanced: true,
                    factCount: 0)) &&
            DocumentRangeV4CrossoverMeasurementAnalysis.ShouldStopAfterAttempt(
                Attempt(
                    success: false,
                    "parser_failed",
                    terminalOwnershipBalanced: true,
                    factCount: 1)) &&
            DocumentRangeV4CrossoverMeasurementAnalysis.ShouldStopAfterAttempt(
                Attempt(
                    success: false,
                    "parser_failed",
                    terminalOwnershipBalanced: false,
                    factCount: 0)) &&
            !DocumentRangeV4CrossoverMeasurementAnalysis.ShouldStopAfterAttempt(
                Attempt(
                    success: false,
                    "parser_failed",
                    terminalOwnershipBalanced: true,
                    factCount: 0)),
            "Safety and ordinary route failures are not separated correctly.");
    }

    private void ScheduledExecutorIsComplete()
    {
        var definition = new DocumentRangeV4CrossoverMeasurementCellDefinition(
            "compact_contract",
            "compact",
            SourceBytes: 8 * Mebibyte,
            ExpectedLaneCount: 4,
            WorkloadClass: "compact_schedule",
            DocumentTargetBytes: new[] { 64 * 1024 },
            ExternalReferencesPerDocument: 1,
            DiagnosticsPerDocument: 1,
            WorkerSkewMilliseconds: 1);
        var workload = DocumentRangeV4CrossoverMeasurementMatrix.CreateWorkload(
            definition);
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
            var profile = new DocumentRangeV4CalibrationExecutionProfile(
                "generated-crossover-contract",
                ProfileVersion: 1,
                ActivationThresholdBytes: 1,
                MaximumSessionSpillBytes: 8L * 1024 * Mebibyte,
                DeadlineMilliseconds: 600_000);
            var scheduled = new DocumentRangeV4CalibrationExecutor(
                options.ProjectRoot,
                "crossover-measurement-contract").RunScheduledCell(
                    lease.Source,
                    axes,
                    DocumentRangeV4CrossoverMeasurementMatrix.Schedule,
                    profile,
                    DocumentRangeV4CrossoverMeasurementAnalysis
                        .ShouldStopAfterAttempt);
            var receipt = DocumentRangeV4CrossoverMeasurementAnalysis.BuildCell(
                definition,
                lease.Source,
                scheduled);
            var expectedRoutes = new[]
            {
                "single_stream", "document_range_v4",
                "single_stream", "document_range_v4",
                "document_range_v4", "single_stream",
                "document_range_v4", "single_stream",
                "single_stream", "document_range_v4"
            };
            Require(scheduled.OrderedAttempts.Count == 10 &&
                scheduled.OrderedAttempts.Select(value => value.Attempt.Route)
                    .SequenceEqual(expectedRoutes) &&
                scheduled.Cell.BaselineAttempts.Count == 5 &&
                scheduled.Cell.V4Attempts.Count == 5 &&
                receipt.PairReceipts.Count == 5 &&
                receipt.WarmPairedRatioDistribution.SampleCount == 4 &&
                receipt.RouteFailures.Count == 0 &&
                receipt.SafetyFailures.Count == 0 &&
                receipt.TelemetryFailures.Count == 0,
                "The compact executor did not retain the exact paired schedule.");
        }
        finally
        {
            var release = lease.Release();
            Require(release.SourceUnchanged && release.MetaUnchanged &&
                    release.DirectoryReleased && release.ErrorCode == null,
                "The compact crossover source did not release cleanly.");
        }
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
                    "--run-id", "20260805T000000000Z",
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
        var names = typeof(DocumentRangeV4CrossoverMeasurementReport).GetProperties()
            .Concat(typeof(DocumentRangeV4CrossoverMeasurementCellReceipt).GetProperties())
            .Concat(typeof(DocumentRangeV4CrossoverMeasurementCellDefinition).GetProperties())
            .Select(value => value.Name)
            .ToArray();
        Require(!names.Any(value => value.Contains("SourcePath", StringComparison.Ordinal) ||
                value.Contains("SourceContent", StringComparison.Ordinal) ||
                value.Contains("Consumer", StringComparison.Ordinal)),
            "A measurement receipt exposes source path, content, or consumer fields.");
        Require(DocumentRangeV4CrossoverMeasurementRunner.ContractMode ==
                "document-range-v4-crossover-measurement-contract" &&
            DocumentRangeV4CrossoverMeasurementRunner.MeasurementMode ==
                "document-range-v4-crossover-measurement" &&
            DocumentRangeV4CrossoverMeasurementRunner.ReportSchema ==
                "unity-yaml-document-range-v4-crossover-measurement-report-v1",
            "The measurement command or report identity drifted.");
    }

    private static DocumentRangeV4CrossoverMeasurementCellReceipt EmptyCellReceipt()
    {
        var definition = DocumentRangeV4CrossoverMeasurementMatrix.Cells[0];
        return new DocumentRangeV4CrossoverMeasurementCellReceipt(
            definition,
            new string('a', 64),
            GeneratedDocumentCount: 1,
            ExpectedFactCount: 1,
            ExpectedDiagnosticCount: 1,
            PlanSucceeded: true,
            PlannedRangeCount: definition.ExpectedLaneCount,
            UniqueProbeBytes: 1,
            OrderedAttempts: Array.Empty<DocumentRangeV4CalibrationScheduledAttempt>(),
            PairReceipts: Array.Empty<DocumentRangeV4CrossoverPairReceipt>(),
            RouteSummaries: Array.Empty<DocumentRangeV4CrossoverRouteSummary>(),
            WarmPairedRatioDistribution:
                DocumentRangeV4CrossoverMeasurementAnalysis.Distribution(
                    Array.Empty<double>()),
            RouteFailures: Array.Empty<string>(),
            SafetyFailures: Array.Empty<string>(),
            TelemetryFailures: Array.Empty<string>());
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
            DocumentRangeV4CalibrationRoutes.DocumentRangeV4,
            "warm",
            "warm",
            AttemptNumber: 2,
            CompleteFileDeadlineMilliseconds: 600_000,
            success,
            errorCode,
            ErrorMessage: null,
            FinalRangeCount: 2,
            LogicalProbeBytes: 1,
            LogicalSourceReadAmplification: 1,
            SpillWriteBytes: 0,
            SpillReplayBytes: 0,
            LaneSpillReceipts: Array.Empty<DocumentRangeV4CalibrationLaneSpillReceipt>(),
            SourceUnchanged: true,
            MetaUnchanged: true,
            terminalOwnershipBalanced,
            NoSharedDataPathWait: true,
            semantics,
            new DocumentRangeV4CalibrationPhaseReceipt(
                PlanningMicroseconds: 1,
                ParserSpanMicroseconds: 1,
                ParserOverlapMicroseconds: 1,
                MaximumConcurrentParsers: 2,
                IntegrityMicroseconds: 1,
                ReductionMicroseconds: 1,
                MaximumWorkerThreadAllocatedBytes: 1,
                TotalWorkerThreadAllocatedBytes: 2,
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
