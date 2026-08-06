using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4LaneStepScheduledCell(
    DocumentRangeV4PlanningResult FourLanePlanning,
    DocumentRangeV4PlanningResult FiveLanePlanning,
    IReadOnlyList<DocumentRangeV4LaneStepPairSchedule> Schedule,
    IReadOnlyList<DocumentRangeV4CalibrationScheduledAttempt> OrderedAttempts);

internal sealed record DocumentRangeV4LaneStepPairReceipt(
    int PairNumber,
    string CacheClass,
    string PairOrder,
    bool FourLaneExecuted,
    bool FiveLaneExecuted,
    bool FourLaneSucceeded,
    bool FiveLaneSucceeded,
    long? FourLaneWallMicroseconds,
    long? FiveLaneWallMicroseconds,
    double? FiveLaneToFourLaneWallRatio);

internal sealed record DocumentRangeV4LaneStepMeasurementCellReceipt(
    DocumentRangeV4LaneStepMeasurementCellDefinition Definition,
    string GeneratedSourceSha256,
    int GeneratedDocumentCount,
    int ExpectedFactCount,
    int ExpectedDiagnosticCount,
    bool FourLanePlanSucceeded,
    int FourLanePlannedRangeCount,
    long FourLaneUniqueProbeBytes,
    bool FiveLanePlanSucceeded,
    int FiveLanePlannedRangeCount,
    long FiveLaneUniqueProbeBytes,
    IReadOnlyList<DocumentRangeV4CalibrationScheduledAttempt> OrderedAttempts,
    IReadOnlyList<DocumentRangeV4LaneStepPairReceipt> PairReceipts,
    IReadOnlyList<DocumentRangeV4CrossoverRouteSummary> RouteSummaries,
    DocumentRangeV4CrossoverDistribution WarmPairedRatioDistribution,
    IReadOnlyList<string> RouteFailures,
    IReadOnlyList<string> SafetyFailures,
    IReadOnlyList<string> TelemetryFailures);

internal sealed record DocumentRangeV4LaneStepMeasurementReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string MatrixIdentity,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    string RunStatus,
    string? ErrorCode,
    string? ErrorMessage,
    string? AbortedAtCellId,
    long CompleteFileDeadlineMilliseconds,
    int StructuralLaneLimit,
    string ControlledVariable,
    IReadOnlyList<string> TreatmentDifferenceFields,
    DocumentRangeV4LaneStepTreatment FourLaneTreatment,
    DocumentRangeV4LaneStepTreatment FiveLaneTreatment,
    IReadOnlyList<DocumentRangeV4LaneStepPairSchedule> Schedule,
    DocumentRangeV4CalibrationEnvironment Environment,
    IReadOnlyList<DocumentRangeV4SceneProfileV3StorageReceipt> StorageReceipts,
    IReadOnlyList<DocumentRangeV4GeneratedSourceReleaseReceipt> SourceReleaseReceipts,
    IReadOnlyList<DocumentRangeV4LaneStepMeasurementCellReceipt> Cells,
    IReadOnlyList<string> RunFailures,
    bool PerformanceAdjudicated,
    bool RepresentativeSourceExecuted,
    bool UnityExecuted,
    bool ProfileCandidateEmitted,
    bool ActivationThresholdSelected,
    bool FiveParserExperimentExecuted,
    string Scope);

internal static class DocumentRangeV4LaneStepMeasurementAnalysis
{
    private static readonly HashSet<string> SafetyErrorCodes = new(
        StringComparer.Ordinal)
    {
        DocumentRangeV4CapacityCodes.SessionBusy,
        DocumentRangeV4CapacityCodes.CapacityExceeded,
        DocumentRangeV4CapacityCodes.ResourceAdmissionFailed,
        DocumentRangeV4CapacityCodes.WorkerStartFailed,
        DocumentRangeV4CapacityCodes.AdmissionInvariantViolation,
        DocumentRangeV4CapacityCodes.StartGateViolation,
        DocumentRangeV4CapacityCodes.SpillCapacityExceeded,
        DocumentRangeV4CapacityCodes.RollbackIncomplete,
        DocumentRangeV4CapacityCodes.FileTimeout,
        "working_set_limit"
    };

    public static DocumentRangeV4LaneStepMeasurementCellReceipt BuildCell(
        DocumentRangeV4LaneStepMeasurementCellDefinition definition,
        DocumentRangeV4GeneratedCalibrationSource source,
        DocumentRangeV4LaneStepScheduledCell scheduled)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(scheduled);
        var attempts = scheduled.OrderedAttempts;
        var safetyFailures = SafetyFailures(attempts);
        var telemetryFailures = TelemetryFailures(
            scheduled,
            safetyFailures.Count != 0);
        var pairs = scheduled.Schedule.Select(value => PairReceipt(value, attempts))
            .ToArray();
        var routeFailures = new List<string>();
        AddPlanningFailures(
            routeFailures,
            DocumentRangeV4LaneStepMeasurementMatrix.FourLane,
            scheduled.FourLanePlanning);
        AddPlanningFailures(
            routeFailures,
            DocumentRangeV4LaneStepMeasurementMatrix.FiveLane,
            scheduled.FiveLanePlanning);

        foreach (var attempt in attempts.Select(value => value.Attempt))
        {
            var treatment = TreatmentForRoute(attempt.Route);
            AddFailure(
                routeFailures,
                attempt.Success && attempt.FinalRangeCount != treatment.ExpectedLaneCount,
                $"{treatment.TreatmentId}_attempt_{attempt.AttemptNumber}_lane_count_" +
                    $"expected_{treatment.ExpectedLaneCount}_actual_{attempt.FinalRangeCount}");
            AddFailure(
                routeFailures,
                attempt.Success &&
                    attempt.Phases.MaximumConcurrentParsers !=
                        treatment.ExpectedLaneCount,
                $"{treatment.TreatmentId}_attempt_{attempt.AttemptNumber}_parser_concurrency");
            AddFailure(
                routeFailures,
                attempt.Success &&
                    (attempt.Phases.ParserOverlapMicroseconds <= 0 ||
                     !attempt.NoSharedDataPathWait),
                $"{treatment.TreatmentId}_attempt_{attempt.AttemptNumber}_parallel_path");
            if (!attempt.Success && !IsSafetyFailure(attempt))
            {
                routeFailures.Add(
                    $"attempt_failed:{attempt.Route}:{attempt.AttemptNumber}:" +
                    (attempt.ErrorCode ?? "unknown"));
            }
            AddFailure(
                routeFailures,
                attempt.Success && !MatchesGeneratedOracle(source, attempt.Semantics),
                $"{treatment.TreatmentId}_attempt_{attempt.AttemptNumber}_generated_oracle");
        }

        foreach (var pair in pairs)
        {
            if (pair.FourLaneSucceeded && pair.FiveLaneSucceeded)
            {
                var ordered = attempts.Where(value => value.PairNumber == pair.PairNumber)
                    .Select(value => value.Attempt)
                    .ToArray();
                AddFailure(
                    routeFailures,
                    ordered.Length != 2 ||
                        !SemanticParity(ordered[0].Semantics, ordered[1].Semantics),
                    $"pair_{pair.PairNumber}_semantic_parity");
            }
            if (string.Equals(pair.CacheClass, "warm", StringComparison.Ordinal) &&
                pair.FiveLaneToFourLaneWallRatio == null)
            {
                routeFailures.Add($"warm_pair_{pair.PairNumber}_incomplete");
            }
        }

        var routeSummaries = new[]
        {
            RouteSummary(DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute,
                attempts),
            RouteSummary(DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute,
                attempts)
        };
        var ratios = pairs.Where(value =>
                string.Equals(value.CacheClass, "warm", StringComparison.Ordinal) &&
                value.FiveLaneToFourLaneWallRatio is > 0)
            .Select(value => value.FiveLaneToFourLaneWallRatio!.Value)
            .ToArray();
        return new DocumentRangeV4LaneStepMeasurementCellReceipt(
            definition,
            source.SourceSha256,
            source.DocumentCount,
            source.ExpectedFactCount,
            source.ExpectedDiagnosticCount,
            scheduled.FourLanePlanning.Receipt.Success,
            scheduled.FourLanePlanning.Receipt.FinalRangeCount,
            scheduled.FourLanePlanning.Receipt.UniqueProbeBytes,
            scheduled.FiveLanePlanning.Receipt.Success,
            scheduled.FiveLanePlanning.Receipt.FinalRangeCount,
            scheduled.FiveLanePlanning.Receipt.UniqueProbeBytes,
            attempts.ToArray(),
            pairs,
            routeSummaries,
            DocumentRangeV4CrossoverMeasurementAnalysis.Distribution(ratios),
            routeFailures.Distinct(StringComparer.Ordinal).ToArray(),
            safetyFailures,
            telemetryFailures);
    }

    public static bool ShouldStopAfterAttempt(DocumentRangeV4CalibrationAttempt attempt)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        return IsSafetyFailure(attempt) || !TelemetryIsValid(attempt);
    }

    public static string CompletedStatus(
        IReadOnlyList<DocumentRangeV4LaneStepMeasurementCellReceipt> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        return cells.Any(value => value.RouteFailures.Count != 0)
            ? DocumentRangeV4CrossoverMeasurementCodes.CompletedWithRouteFailures
            : DocumentRangeV4CrossoverMeasurementCodes.Completed;
    }

    private static void AddPlanningFailures(
        List<string> failures,
        DocumentRangeV4LaneStepTreatment treatment,
        DocumentRangeV4PlanningResult planning)
    {
        AddFailure(
            failures,
            !planning.Receipt.Success || planning.Plan == null,
            $"{treatment.TreatmentId}_planning_failed");
        AddFailure(
            failures,
            planning.Receipt.Success &&
                planning.Receipt.FinalRangeCount != treatment.ExpectedLaneCount,
            $"{treatment.TreatmentId}_planned_lane_count_expected_" +
                $"{treatment.ExpectedLaneCount}_actual_{planning.Receipt.FinalRangeCount}");
    }

    private static DocumentRangeV4LaneStepPairReceipt PairReceipt(
        DocumentRangeV4LaneStepPairSchedule pair,
        IReadOnlyList<DocumentRangeV4CalibrationScheduledAttempt> attempts)
    {
        var selected = attempts.Where(value => value.PairNumber == pair.PairNumber)
            .ToArray();
        var four = selected.SingleOrDefault(value => string.Equals(
            value.Attempt.Route,
            DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute,
            StringComparison.Ordinal));
        var five = selected.SingleOrDefault(value => string.Equals(
            value.Attempt.Route,
            DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute,
            StringComparison.Ordinal));
        double? ratio = four?.Attempt is { Success: true, Process.WallMicroseconds: > 0 }
            && five?.Attempt is { Success: true, Process.WallMicroseconds: > 0 }
                ? five.Attempt.Process.WallMicroseconds /
                    (double)four.Attempt.Process.WallMicroseconds
                : null;
        return new DocumentRangeV4LaneStepPairReceipt(
            pair.PairNumber,
            pair.CacheClass,
            pair.PairOrder,
            four != null,
            five != null,
            four?.Attempt.Success == true,
            five?.Attempt.Success == true,
            four?.Attempt.Process.WallMicroseconds,
            five?.Attempt.Process.WallMicroseconds,
            ratio);
    }

    private static DocumentRangeV4CrossoverRouteSummary RouteSummary(
        string route,
        IReadOnlyList<DocumentRangeV4CalibrationScheduledAttempt> attempts)
    {
        var selected = attempts.Where(value => string.Equals(
                value.Attempt.Route,
                route,
                StringComparison.Ordinal))
            .Select(value => value.Attempt)
            .ToArray();
        var warm = selected.Where(value => value.Success && string.Equals(
                value.CacheClass,
                "warm",
                StringComparison.Ordinal))
            .Select(value => value.Process.WallMicroseconds)
            .ToArray();
        return new DocumentRangeV4CrossoverRouteSummary(
            route,
            selected.Length,
            selected.Count(value => value.Success),
            warm,
            DocumentRangeV4CrossoverMeasurementAnalysis.Distribution(
                warm.Select(value => (double)value)));
    }

    private static IReadOnlyList<string> SafetyFailures(
        IReadOnlyList<DocumentRangeV4CalibrationScheduledAttempt> attempts)
    {
        var failures = new List<string>();
        foreach (var attempt in attempts.Select(value => value.Attempt))
        {
            AddFailure(failures, !attempt.SourceUnchanged, "source_changed");
            AddFailure(failures, !attempt.MetaUnchanged, "meta_changed");
            AddFailure(
                failures,
                !attempt.TerminalOwnershipBalanced,
                $"terminal_ownership:{attempt.Route}:{attempt.AttemptNumber}");
            AddFailure(
                failures,
                !attempt.Success &&
                    (attempt.Semantics.FactCount != 0 ||
                     attempt.Semantics.DiagnosticCount != 0),
                $"partial_commit:{attempt.Route}:{attempt.AttemptNumber}");
            AddFailure(
                failures,
                attempt.FinalRangeCount >
                    DocumentRangeV4LaneStepMeasurementMatrix.StructuralLaneLimit,
                DocumentRangeV4CapacityCodes.CapacityExceeded);
            if (IsSafetyFailure(attempt) && attempt.ErrorCode != null)
            {
                failures.Add(attempt.ErrorCode);
            }
        }
        return failures.Distinct(StringComparer.Ordinal).ToArray();
    }

    private static IReadOnlyList<string> TelemetryFailures(
        DocumentRangeV4LaneStepScheduledCell scheduled,
        bool safetyStopped)
    {
        var failures = new List<string>();
        var expected = scheduled.Schedule.SelectMany(pair =>
        {
            var routes = string.Equals(
                    pair.FirstRoute,
                    DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute,
                    StringComparison.Ordinal)
                ? new[]
                {
                    DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute,
                    DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute
                }
                : new[]
                {
                    DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute,
                    DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute
                };
            return routes.Select((route, index) => new
            {
                pair.PairNumber,
                pair.CacheClass,
                pair.PairOrder,
                Position = index + 1,
                Route = route
            });
        }).ToArray();
        AddFailure(
            failures,
            !safetyStopped && scheduled.OrderedAttempts.Count != expected.Length,
            "attempt_coverage");
        AddFailure(
            failures,
            scheduled.OrderedAttempts.Count > expected.Length,
            "attempt_overflow");
        for (var index = 0; index < scheduled.OrderedAttempts.Count &&
            index < expected.Length; index++)
        {
            var actual = scheduled.OrderedAttempts[index];
            var planned = expected[index];
            AddFailure(
                failures,
                actual.ExecutionOrdinal != index + 1 ||
                    actual.PairNumber != planned.PairNumber ||
                    actual.PairOrder != planned.PairOrder ||
                    actual.PositionInPair != planned.Position ||
                    actual.Attempt.AttemptNumber != planned.PairNumber ||
                    actual.Attempt.CacheClass != planned.CacheClass ||
                    actual.Attempt.Route != planned.Route,
                $"attempt_order_{index + 1}");
            AddFailure(
                failures,
                actual.Attempt.CompleteFileDeadlineMilliseconds !=
                    DocumentRangeV4LaneStepMeasurementMatrix
                        .CompleteFileDeadlineMilliseconds,
                $"attempt_deadline_{index + 1}");
            AddFailure(
                failures,
                !TelemetryIsValid(actual.Attempt),
                $"attempt_telemetry_{index + 1}");
        }
        return failures.Distinct(StringComparer.Ordinal).ToArray();
    }

    private static bool IsSafetyFailure(DocumentRangeV4CalibrationAttempt attempt)
    {
        return !attempt.TerminalOwnershipBalanced ||
            (!attempt.Success &&
                (attempt.Semantics.FactCount != 0 ||
                 attempt.Semantics.DiagnosticCount != 0)) ||
            attempt.FinalRangeCount >
                DocumentRangeV4LaneStepMeasurementMatrix.StructuralLaneLimit ||
            attempt.ErrorCode != null && SafetyErrorCodes.Contains(attempt.ErrorCode);
    }

    private static bool TelemetryIsValid(DocumentRangeV4CalibrationAttempt attempt)
    {
        var process = attempt.Process;
        var phases = attempt.Phases;
        var ioShape = process.ProcessIoAvailable
            ? process.ProcessReadBytes is >= 0 && process.ProcessWriteBytes is >= 0 &&
                process.ProcessReadOperations is >= 0 &&
                process.ProcessWriteOperations is >= 0
            : process.ProcessReadBytes == null && process.ProcessWriteBytes == null &&
                process.ProcessReadOperations == null &&
                process.ProcessWriteOperations == null;
        return process.WallMicroseconds > 0 &&
            double.IsFinite(process.ProcessCpuMilliseconds) &&
            process.ProcessCpuMilliseconds >= 0 &&
            process.StartingWorkingSetBytes >= 0 &&
            process.PeakWorkingSetBytes >= process.StartingWorkingSetBytes &&
            process.ManagedAllocatedBytes >= 0 &&
            process.Gen0Collections >= 0 && process.Gen1Collections >= 0 &&
            process.Gen2Collections >= 0 && process.LohSizeBeforeBytes >= 0 &&
            process.LohSizeAfterBytes >= 0 && process.WorkingSetSampleCount > 0 &&
            ioShape && double.IsFinite(attempt.LogicalSourceReadAmplification) &&
            attempt.LogicalSourceReadAmplification >= 0 &&
            phases.PlanningMicroseconds >= 0 && phases.ParserSpanMicroseconds >= 0 &&
            phases.ParserOverlapMicroseconds >= 0 &&
            phases.MaximumConcurrentParsers >= 0 &&
            phases.MaximumConcurrentParsers <= Math.Max(1, attempt.FinalRangeCount) &&
            phases.IntegrityMicroseconds >= 0 && phases.ReductionMicroseconds >= 0 &&
            phases.MaximumWorkerThreadAllocatedBytes >= 0 &&
            phases.TotalWorkerThreadAllocatedBytes >= 0 &&
            phases.IntegrityThreadAllocatedBytes >= 0 &&
            phases.ReductionThreadAllocatedBytes >= 0;
    }

    private static bool MatchesGeneratedOracle(
        DocumentRangeV4GeneratedCalibrationSource source,
        DocumentRangeV4CalibrationSemanticReceipt semantics)
    {
        return semantics.Success &&
            semantics.DocumentCount == source.DocumentCount &&
            semantics.FactCount == source.ExpectedFactCount &&
            semantics.DiagnosticCount == source.ExpectedDiagnosticCount &&
            string.Equals(
                semantics.SourceSha256,
                source.SourceSha256,
                StringComparison.Ordinal);
    }

    private static bool SemanticParity(
        DocumentRangeV4CalibrationSemanticReceipt left,
        DocumentRangeV4CalibrationSemanticReceipt right)
    {
        return left.Success == right.Success &&
            left.DocumentCount == right.DocumentCount &&
            left.PhysicalLineCount == right.PhysicalLineCount &&
            left.FactCount == right.FactCount &&
            left.DiagnosticCount == right.DiagnosticCount &&
            string.Equals(left.SourceSha256, right.SourceSha256, StringComparison.Ordinal) &&
            string.Equals(left.FactSha256, right.FactSha256, StringComparison.Ordinal) &&
            string.Equals(
                left.DiagnosticSha256,
                right.DiagnosticSha256,
                StringComparison.Ordinal);
    }

    private static DocumentRangeV4LaneStepTreatment TreatmentForRoute(string route)
    {
        return string.Equals(
            route,
            DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute,
            StringComparison.Ordinal)
                ? DocumentRangeV4LaneStepMeasurementMatrix.FourLane
                : string.Equals(
                    route,
                    DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute,
                    StringComparison.Ordinal)
                    ? DocumentRangeV4LaneStepMeasurementMatrix.FiveLane
                    : throw new InvalidOperationException(
                        $"Unknown lane-step route: {route}");
    }

    private static void AddFailure(List<string> values, bool condition, string value)
    {
        if (condition)
        {
            values.Add(value);
        }
    }
}

internal static class DocumentRangeV4LaneStepMeasurementReportWriter
{
    public const string JsonFileName =
        "document-range-v4-four-to-five-lane-measurement.json";
    public const string MarkdownFileName =
        "document-range-v4-four-to-five-lane-measurement.md";

    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public static void Write(
        string reportRoot,
        DocumentRangeV4LaneStepMeasurementReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, JsonFileName),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, MarkdownFileName),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
    }

    private static string BuildMarkdown(DocumentRangeV4LaneStepMeasurementReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine(
            "# Unity YAML Document-Range v4 Four-to-Five Lane Measurement");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Status: `{report.RunStatus}`");
        builder.AppendLine($"- Error: `{report.ErrorCode ?? "none"}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine($"- Matrix: `{report.MatrixIdentity}`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine($"- Controlled variable: `{report.ControlledVariable}`");
        builder.AppendLine("- Treatment difference fields: `target_range_bytes`");
        builder.AppendLine("- Performance adjudicated: `false`");
        builder.AppendLine("- Representative source executed: `false`");
        builder.AppendLine("- Unity executed: `false`");
        builder.AppendLine("- Profile candidate emitted: `false`");
        builder.AppendLine(
            $"- Five Parser experiment executed: " +
            $"`{report.FiveParserExperimentExecuted.ToString().ToLowerInvariant()}`");
        builder.AppendLine();
        builder.AppendLine("## Cells");
        builder.AppendLine();
        builder.AppendLine(
            "| Cell | MiB | A lanes | B lanes | Warm pairs | Median B/A | Min | Max | Relative span | Route failures | Safety | Telemetry |");
        builder.AppendLine(
            "| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
        foreach (var cell in report.Cells)
        {
            var distribution = cell.WarmPairedRatioDistribution;
            builder.AppendLine(
                $"| `{Escape(cell.Definition.CellId)}` | " +
                $"{FormatMiB(cell.Definition.SourceBytes)} | " +
                $"{cell.FourLanePlannedRangeCount} | " +
                $"{cell.FiveLanePlannedRangeCount} | " +
                $"{distribution.SampleCount} | {Format(distribution.Median)} | " +
                $"{Format(distribution.Minimum)} | {Format(distribution.Maximum)} | " +
                $"{Format(distribution.RelativeSpan)} | {cell.RouteFailures.Count} | " +
                $"{cell.SafetyFailures.Count} | {cell.TelemetryFailures.Count} |");
        }
        builder.AppendLine();
        builder.AppendLine("## Run failures");
        builder.AppendLine();
        if (report.RunFailures.Count == 0)
        {
            builder.AppendLine("No run-level failures.");
        }
        else
        {
            foreach (var failure in report.RunFailures)
            {
                builder.AppendLine($"- `{Escape(failure)}`");
            }
        }
        builder.AppendLine();
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.Scope);
        return builder.ToString();
    }

    private static string FormatMiB(long bytes)
    {
        return (bytes / 1024d / 1024d).ToString("F0", CultureInfo.InvariantCulture);
    }

    private static string Format(double? value)
    {
        return value?.ToString("F6", CultureInfo.InvariantCulture) ?? "n/a";
    }

    private static string Escape(string value)
    {
        return value.Replace("|", "\\|", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = true
        };
        options.Converters.Add(
            new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }
}
