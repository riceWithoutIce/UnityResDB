using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal static class DocumentRangeV4CalibrationCodes
{
    public const string MatrixIdentity =
        "unity-yaml-document-range-calibration-matrix/v1";
    public const string ReadyForProfileReview =
        "ready_for_document_range_v4_scene_profile_review";
    public const string DeferNoCrossover =
        "defer_document_range_v4_scene_profile_no_generated_crossover";
    public const string StopGateFailure =
        "stop_document_range_v4_generated_calibration_gate_failure";
}

internal sealed record DocumentRangeV4CalibrationWorkload(
    string WorkloadId,
    string VariantId,
    long SourceBytes,
    IReadOnlyList<int> DocumentTargetBytes,
    int ExternalReferencesPerDocument,
    int DiagnosticsPerDocument,
    int WorkerSkewMilliseconds,
    bool SizeGrid,
    bool Specialized,
    bool BaselineFirst,
    IReadOnlyList<DocumentRangeV4CalibrationDensitySegment>? DensitySegments = null);

internal sealed record DocumentRangeV4CalibrationDensitySegment(
    long StartByteInclusive,
    long EndByteExclusive,
    int ExternalReferencesPerDocument,
    int DiagnosticsPerDocument);

internal sealed record DocumentRangeV4CalibrationAxes(
    long TargetRangeBytes,
    long BoundarySearchBeforeBytes,
    long BoundarySearchAfterBytes,
    long SmallTailBytes,
    long MaximumMergedRangeBytes,
    long WorkerBatchTargetBytes,
    int WorkerBatchItemLimit);

internal sealed record DocumentRangeV4CalibrationSemanticReceipt(
    bool Success,
    int DocumentCount,
    long PhysicalLineCount,
    int FactCount,
    int DiagnosticCount,
    string? SourceSha256,
    string? FactSha256,
    string? DiagnosticSha256,
    string? ErrorCode,
    string? ErrorMessage);

internal sealed record DocumentRangeV4CalibrationPhaseReceipt(
    long PlanningMicroseconds,
    long ParserSpanMicroseconds,
    long ParserOverlapMicroseconds,
    int MaximumConcurrentParsers,
    long IntegrityMicroseconds,
    long ReductionMicroseconds,
    long MaximumWorkerThreadAllocatedBytes,
    long TotalWorkerThreadAllocatedBytes,
    long IntegrityThreadAllocatedBytes,
    long ReductionThreadAllocatedBytes);

internal sealed record DocumentRangeV4CalibrationProcessReceipt(
    long WallMicroseconds,
    double ProcessCpuMilliseconds,
    long StartingWorkingSetBytes,
    long PeakWorkingSetBytes,
    long ManagedAllocatedBytes,
    int Gen0Collections,
    int Gen1Collections,
    int Gen2Collections,
    long LohSizeBeforeBytes,
    long LohSizeAfterBytes,
    bool ProcessIoAvailable,
    long? ProcessReadBytes,
    long? ProcessWriteBytes,
    long? ProcessReadOperations,
    long? ProcessWriteOperations,
    int WorkingSetSampleCount);

internal sealed record DocumentRangeV4CalibrationLaneSpillReceipt(
    int WorkerIndex,
    long BudgetBytes,
    long AttemptedReservationBytes,
    long ReservedBytes,
    long WrittenBytes,
    long AttemptedItemCount,
    long ReservedItemCount,
    long WrittenItemCount,
    long FailedReservationCount,
    bool Exhausted);

internal sealed record DocumentRangeV4CalibrationAttempt(
    string Route,
    string CacheClass,
    string ContractCacheAlias,
    int AttemptNumber,
    long CompleteFileDeadlineMilliseconds,
    bool Success,
    string? ErrorCode,
    string? ErrorMessage,
    int FinalRangeCount,
    long LogicalProbeBytes,
    double LogicalSourceReadAmplification,
    long SpillWriteBytes,
    long SpillReplayBytes,
    IReadOnlyList<DocumentRangeV4CalibrationLaneSpillReceipt> LaneSpillReceipts,
    bool SourceUnchanged,
    bool MetaUnchanged,
    bool TerminalOwnershipBalanced,
    bool NoSharedDataPathWait,
    DocumentRangeV4CalibrationSemanticReceipt Semantics,
    DocumentRangeV4CalibrationPhaseReceipt Phases,
    DocumentRangeV4CalibrationProcessReceipt Process);

internal static class DocumentRangeV4CalibrationReceiptFactory
{
    public static IReadOnlyList<DocumentRangeV4CalibrationLaneSpillReceipt> LaneSpills(
        DocumentRangeV4CapacityAdmissionReceipt? admission)
    {
        if (admission == null)
        {
            return Array.Empty<DocumentRangeV4CalibrationLaneSpillReceipt>();
        }

        return admission.Workers
            .OrderBy(value => value.WorkerIndex)
            .Select(value => new DocumentRangeV4CalibrationLaneSpillReceipt(
                value.WorkerIndex,
                value.Spill.BudgetBytes,
                value.Spill.AttemptedReservationBytes,
                value.Spill.ReservedBytes,
                value.Spill.WrittenBytes,
                value.Spill.AttemptedItemCount,
                value.Spill.ReservedItemCount,
                value.Spill.WrittenItemCount,
                value.Spill.FailedReservationCount,
                value.Spill.Exhausted))
            .ToArray();
    }
}

internal sealed record DocumentRangeV4CalibrationCell(
    DocumentRangeV4CalibrationWorkload Workload,
    DocumentRangeV4CalibrationAxes Axes,
    bool PlanSucceeded,
    string? PlanErrorCode,
    string? PlanErrorMessage,
    int PlannedRangeCount,
    long UniqueProbeBytes,
    IReadOnlyList<DocumentRangeV4CalibrationAttempt> BaselineAttempts,
    IReadOnlyList<DocumentRangeV4CalibrationAttempt> V4Attempts,
    double? WarmWallRatio,
    IReadOnlyList<string> GateFailures);

internal sealed record DocumentRangeV4BoundaryCandidateReceipt(
    DocumentRangeV4CalibrationAxes Axes,
    bool Passed,
    long TotalUniqueProbeBytes,
    IReadOnlyList<string> FailedWorkloads);

internal sealed record DocumentRangeV4FaultInjectionReceipt(
    string CaseId,
    string FaultPoint,
    int? WorkerIndex,
    string ExpectedErrorCode,
    string? ActualErrorCode,
    bool Passed,
    long ElapsedMicroseconds,
    int FinalRangeCount,
    int StartedParserCount,
    int CommittedFactCount,
    int OutstandingLogicalOwnership,
    int OutstandingRealHandles,
    int OutstandingRealTasks,
    int OutstandingRealBuffers,
    int OutstandingRealParsers,
    int OutstandingRealRegistrations,
    int OutstandingRealStagingEntries,
    int OutstandingRealSpillFiles,
    bool AllCreatedTasksJoined,
    int OutstandingGeneratedArtifacts,
    bool SourceUnchanged,
    bool MetaUnchanged,
    string? Difference);

internal sealed record DocumentRangeV4FaultMatrixReceipt(
    int CaseCount,
    int PassedCount,
    bool Capacity32Passed,
    bool Capacity33Passed,
    bool SessionCompetitionPassed,
    long CancellationLatencyMicroseconds,
    IReadOnlyList<DocumentRangeV4FaultInjectionReceipt> Cases);

internal sealed record DocumentRangeV4ResourceFormulaReceipt(
    long MaximumWorkerThreadAllocatedBytes,
    long MaximumIntegrityThreadAllocatedBytes,
    long MaximumReductionThreadAllocatedBytes,
    long MaximumResidualAttemptAllocatedBytes,
    long MaximumObservedWorkingSetBytes,
    long MaximumPerLaneWorkingSetShareBytes,
    long MaximumSuccessfulSpillWriteBytes,
    long MaximumFirstTouchWallMicroseconds,
    long PerLaneMemoryReservationBytes,
    long CoordinatorMemoryReservationBytes,
    long IntegrityMemoryReservationBytes,
    long ReductionMemoryReservationBytes,
    long MaximumProcessWorkingSetBytes,
    long MaximumSessionSpillBytes,
    long DeadlineMilliseconds,
    DocumentRangeV4ReplacementFormulaReceipt? ReplacementFormula);

internal sealed record DocumentRangeV4ReplacementFormulaReceipt(
    long MaximumSuccessfulPerLaneSpillBytes,
    string MaximumPerLaneSpillWorkloadVariantId,
    string MaximumPerLaneSpillCacheClass,
    int MaximumPerLaneSpillAttemptNumber,
    int MaximumPerLaneSpillWorkerIndex,
    long SpillHeadroomNumerator,
    long SpillHeadroomDenominator,
    long PerLaneSpillRoundingQuantumBytes,
    long HeadroomPerLaneSpillBytes,
    long ReviewedPerLaneSpillBytes,
    int StructuralLaneLimit,
    long MinimumSessionSpillBytes,
    long DeadlineHeadroomNumerator,
    long DeadlineHeadroomDenominator,
    long DeadlineRoundingQuantumMilliseconds,
    long MinimumReviewedDeadlineMilliseconds,
    long EngineMaximumDeadlineMilliseconds);

internal sealed record DocumentRangeV4ProfileProposal(
    string SelectionDecision,
    long? ActivationThresholdBytes,
    DocumentRangeV4CalibrationAxes? SelectedAxes,
    DocumentRangeV4ResourceFormulaReceipt? ResourceFormula,
    DocumentRangeV4ProfileCandidate? Candidate,
    string? ConfigurationHash,
    string? CanonicalJson,
    IReadOnlyList<string> Reasons);

internal sealed record DocumentRangeV4CalibrationEnvironment(
    string OsDescription,
    string ProcessArchitecture,
    string FrameworkDescription,
    int ProcessorCount,
    long TotalAvailableGcMemoryBytes,
    long ProjectDriveAvailableBytes,
    string FilesystemCacheState,
    string LohMeasurementLimitation,
    string ProcessIoLimitation);

internal sealed record DocumentRangeV4CalibrationReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string MatrixIdentity,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    bool RepresentativeSourceExecuted,
    bool UnityExecuted,
    long MaximumGeneratedSourceBytes,
    string Decision,
    DocumentRangeV4CalibrationEnvironment Environment,
    DocumentRangeV4FaultMatrixReceipt FaultMatrix,
    IReadOnlyList<DocumentRangeV4CalibrationCell> SizeGrid,
    IReadOnlyList<DocumentRangeV4BoundaryCandidateReceipt> BoundaryCandidates,
    IReadOnlyList<DocumentRangeV4CalibrationCell> SpecializedCells,
    DocumentRangeV4ProfileProposal ProfileProposal,
    IReadOnlyList<string> GateFailures,
    string Scope);

internal static class DocumentRangeV4CalibrationReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public static void Write(string reportRoot, DocumentRangeV4CalibrationReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-v4-calibration-report.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-v4-calibration-report.md"),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
        if (report.Decision == DocumentRangeV4CalibrationCodes.ReadyForProfileReview &&
            report.GateFailures.Count == 0 &&
            report.ProfileProposal is
            {
                Candidate: not null,
                CanonicalJson: not null
            } proposal)
        {
            File.WriteAllText(
                Path.Combine(reportRoot, "scene-profile-review-candidate.json"),
                proposal.CanonicalJson + "\n",
                new UTF8Encoding(false, true));
        }
    }

    private static string BuildMarkdown(DocumentRangeV4CalibrationReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Document-Range v4 Generated Calibration");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Matrix: `{report.MatrixIdentity}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine($"- Maximum generated source: `{FormatMiB(report.MaximumGeneratedSourceBytes)} MiB`");
        builder.AppendLine("- Representative source executed: `false`");
        builder.AppendLine("- Unity executed: `false`");
        builder.AppendLine();
        builder.AppendLine("## Fault matrix");
        builder.AppendLine();
        builder.AppendLine(
            $"- Cases: `{report.FaultMatrix.PassedCount}/{report.FaultMatrix.CaseCount}`");
        builder.AppendLine(
            $"- N=32 / N=33 / competition: `" +
            $"{Pass(report.FaultMatrix.Capacity32Passed)}/" +
            $"{Pass(report.FaultMatrix.Capacity33Passed)}/" +
            $"{Pass(report.FaultMatrix.SessionCompetitionPassed)}`");
        builder.AppendLine(
            $"- Cancellation latency: `{report.FaultMatrix.CancellationLatencyMicroseconds} us`");
        builder.AppendLine();
        builder.AppendLine("## Size grid");
        builder.AppendLine();
        builder.AppendLine("| Workload | Target MiB | Ranges | Plan | Warm v4/baseline | Gates |");
        builder.AppendLine("| --- | ---: | ---: | --- | ---: | --- |");
        foreach (var cell in report.SizeGrid)
        {
            builder.AppendLine(
                $"| `{Escape(cell.Workload.VariantId)}` | " +
                $"{FormatMiB(cell.Axes.TargetRangeBytes)} | {cell.PlannedRangeCount} | " +
                $"`{Pass(cell.PlanSucceeded)}` | " +
                $"{FormatRatio(cell.WarmWallRatio)} | " +
                $"{Escape(string.Join(',', cell.GateFailures))} |");
        }
        builder.AppendLine();
        builder.AppendLine("## Specialized workloads");
        builder.AppendLine();
        builder.AppendLine("| Workload | Ranges | Warm v4/baseline | Facts | Diagnostics | Gates |");
        builder.AppendLine("| --- | ---: | ---: | ---: | ---: | --- |");
        foreach (var cell in report.SpecializedCells)
        {
            var semantics = cell.V4Attempts.LastOrDefault()?.Semantics;
            builder.AppendLine(
                $"| `{Escape(cell.Workload.VariantId)}` | {cell.PlannedRangeCount} | " +
                $"{FormatRatio(cell.WarmWallRatio)} | {semantics?.FactCount ?? 0} | " +
                $"{semantics?.DiagnosticCount ?? 0} | " +
                $"{Escape(string.Join(',', cell.GateFailures))} |");
        }
        builder.AppendLine();
        builder.AppendLine("## Profile proposal");
        builder.AppendLine();
        builder.AppendLine(
            $"- Selection: `{report.ProfileProposal.SelectionDecision}`");
        builder.AppendLine(
            $"- Activation threshold: `{FormatOptionalMiB(report.ProfileProposal.ActivationThresholdBytes)}`");
        builder.AppendLine(
            $"- Configuration hash: `{report.ProfileProposal.ConfigurationHash ?? "not_proposed"}`");
        foreach (var reason in report.ProfileProposal.Reasons)
        {
            builder.AppendLine($"- `{Escape(reason)}`");
        }
        builder.AppendLine();
        builder.AppendLine("## Gate failures");
        builder.AppendLine();
        if (report.GateFailures.Count == 0)
        {
            builder.AppendLine("All generated gates passed.");
        }
        else
        {
            foreach (var failure in report.GateFailures)
            {
                builder.AppendLine($"- `{Escape(failure)}`");
            }
        }
        builder.AppendLine();
        builder.AppendLine("## Measurement limits");
        builder.AppendLine();
        builder.AppendLine($"- {report.Environment.FilesystemCacheState}");
        builder.AppendLine($"- {report.Environment.LohMeasurementLimitation}");
        builder.AppendLine($"- {report.Environment.ProcessIoLimitation}");
        builder.AppendLine();
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.Scope);
        return builder.ToString();
    }

    private static string Pass(bool value) => value ? "pass" : "fail";

    private static string FormatMiB(long bytes)
    {
        return (bytes / 1024d / 1024d).ToString("F2", CultureInfo.InvariantCulture);
    }

    private static string FormatOptionalMiB(long? bytes)
    {
        return bytes == null ? "not_proposed" : FormatMiB(bytes.Value) + " MiB";
    }

    private static string FormatRatio(double? value)
    {
        return value?.ToString("F3", CultureInfo.InvariantCulture) ?? "n/a";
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
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }
}
