using System.Diagnostics;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.ProjectService;

internal sealed record CandidateCostRoute(
    [property: JsonRequired] string Owner,
    long? Count,
    long? CompletedCount,
    long? SourceBytes,
    long? MetaBytes,
    long? InclusiveMicroseconds,
    long? AverageMicroseconds,
    [property: JsonRequired] string Measurement)
{
    public void Validate()
    {
        if (Owner.Length == 0 || Measurement is not ("measured" or "partial" or "unmeasured") ||
            Measurement == "measured" &&
                (Count is not >= 0 || CompletedCount is not >= 0 ||
                 CompletedCount > Count || SourceBytes is not >= 0 ||
                 MetaBytes is not >= 0 || InclusiveMicroseconds is not >= 0 ||
                 AverageMicroseconds is not >= 0) ||
            Measurement == "partial" &&
                (Count is not >= 0 || CompletedCount is not >= 0 ||
                 CompletedCount > Count || SourceBytes is not >= 0 ||
                 MetaBytes is not >= 0 || InclusiveMicroseconds is not >= 0 ||
                 AverageMicroseconds is not >= 0) ||
            Measurement == "unmeasured" &&
                (Count != null || CompletedCount != null || SourceBytes != null ||
                 MetaBytes != null || InclusiveMicroseconds != null ||
                 AverageMicroseconds != null))
        {
            throw new ProjectServiceContractException(
                "candidate_cost_route_invalid",
                "Candidate cost route totals are outside the bounded contract.");
        }
    }
}

internal sealed record CandidateCostOperation(
    [property: JsonRequired] string Name,
    long? Count,
    long? Bytes,
    long? InclusiveMicroseconds,
    long? AverageMicroseconds,
    [property: JsonRequired] string Measurement)
{
    public void Validate()
    {
        if (Name.Length == 0 || Measurement is not ("measured" or "partial" or "unmeasured") ||
            Measurement == "measured" &&
                (Count is not >= 0 || Bytes is < 0 ||
                 InclusiveMicroseconds is not >= 0 || AverageMicroseconds is not >= 0) ||
            Measurement == "partial" &&
                (Count is < 0 || Bytes is < 0 || InclusiveMicroseconds is < 0 ||
                 AverageMicroseconds is < 0 ||
                 Count == null && Bytes == null && InclusiveMicroseconds == null ||
                 AverageMicroseconds != null && (Count is not > 0 || InclusiveMicroseconds == null)) ||
            Measurement == "unmeasured" &&
                (Count != null || Bytes != null || InclusiveMicroseconds != null ||
                 AverageMicroseconds != null))
        {
            throw new ProjectServiceContractException(
                "candidate_cost_operation_invalid",
                "Candidate cost operation measurement is incomplete or inconsistent.");
        }
    }
}

internal sealed record CandidateCostDiagnosticsReceipt(
    [property: JsonRequired] string Schema,
    [property: JsonRequired] string JobId,
    [property: JsonRequired] string WorkerLaunchId,
    [property: JsonRequired] string TerminalOutcome,
    [property: JsonRequired] string TerminalReason,
    [property: JsonRequired] string ResultSchema,
    [property: JsonRequired] string ResultSha256,
    [property: JsonRequired] bool CollectionEnabled,
    [property: JsonRequired] bool Partial,
    [property: JsonRequired] long ClockFrequencyHz,
    [property: JsonRequired] long CandidateBuildElapsedTicks,
    [property: JsonRequired] long CandidateBuildInclusiveMicroseconds,
    [property: JsonRequired] string TimingSemantics,
    [property: JsonRequired] IReadOnlyList<CandidateCostRoute> Routes,
    [property: JsonRequired] IReadOnlyList<CandidateCostOperation> Operations,
    [property: JsonRequired] long ReceiptSerializationMicroseconds,
    [property: JsonRequired] long ReceiptBytes,
    [property: JsonRequired] CandidatePhaseAttribution PhaseAttribution,
    [property: JsonRequired] ManifestPreparationCost ManifestPreparation)
{
    public const string ExpectedSchema = "resdb-candidate-cost-diagnostics-v3";
    public const int MaximumBytes = 64 * 1024;
    public const string InclusiveNestedTimingSemantics =
        "inclusive_nested_routes_and_operations_must_not_be_summed";

    public Rice.UnityResDB.FactAggregator.AggregatorBatchMetrics? WriterBatches { get; init; }
    public Rice.UnityResDB.FactAggregator.AggregatorProducerBatchMetrics? WriterOwnership { get; init; }
    public Rice.UnityResDB.FactAggregator.AggregatorWriterOperationBreakdown? WriterBreakdown { get; init; }
    public Rice.UnityResDB.FactAggregator.AggregatorValidationBreakdown? ValidationBreakdown { get; init; }

    public void Validate(SourceEpochWorkerFastHandoff handoff)
    {
        ArgumentNullException.ThrowIfNull(handoff);
        var terminalReasonValid = TerminalOutcome == SourceEpochOutcome.Converged
            ? TerminalReason == SourceEpochReason.None
            : !string.IsNullOrWhiteSpace(TerminalReason);
        if (Schema != ExpectedSchema || JobId != handoff.JobId ||
            WorkerLaunchId != handoff.WorkerLaunchId ||
            TerminalOutcome is not (SourceEpochOutcome.Converged or SourceEpochOutcome.Failed or
                SourceEpochOutcome.Cancelled or SourceEpochOutcome.Blocked) ||
            !terminalReasonValid ||
            string.IsNullOrWhiteSpace(ResultSchema) || ResultSha256.Length != 64 ||
            Partial != (TerminalOutcome != SourceEpochOutcome.Converged ||
                Routes.Any(value => value.Measurement == "partial" ||
                    value.Measurement == "measured" && value.CompletedCount < value.Count)) ||
            ClockFrequencyHz <= 0 || CandidateBuildElapsedTicks < 0 ||
            CandidateBuildInclusiveMicroseconds < 0 ||
            TimingSemantics != InclusiveNestedTimingSemantics ||
            ReceiptSerializationMicroseconds < 0 || ReceiptBytes <= 0 ||
            ReceiptBytes > MaximumBytes || Routes.Count != 4 || Operations.Count != 14 ||
            Routes.Select(value => value.Owner).Distinct(StringComparer.Ordinal).Count() != 4 ||
            Operations.Select(value => value.Name).Distinct(StringComparer.Ordinal).Count() != 14)
        {
            throw new ProjectServiceContractException(
                "candidate_cost_diagnostics_invalid",
                "Candidate cost diagnostics violate the bounded receipt contract.");
        }

        foreach (var route in Routes) route.Validate();
        foreach (var operation in Operations) operation.Validate();
        PhaseAttribution.Validate(ClockFrequencyHz, CollectionEnabled);
        ManifestPreparation.Validate(ClockFrequencyHz, CollectionEnabled);
        if (WriterBatches is { } batches)
        {
            var operations = batches.OperationCountBuckets;
            var bytes = batches.DeclaredWorkByteBuckets;
            if (batches.CommittedBatchCount < 0 || batches.OperationCountSum < 0 ||
                batches.DeclaredWorkBytesSum < 0 || batches.OperationCountMinimum < 0 ||
                batches.OperationCountMaximum > 64 || batches.OperationCountMaximum < batches.OperationCountMinimum ||
                batches.DeclaredWorkBytesMinimum < 0 || batches.DeclaredWorkBytesMaximum > 4L * 1024 * 1024 ||
                batches.DeclaredWorkBytesMaximum < batches.DeclaredWorkBytesMinimum ||
                new[] { operations.One, operations.TwoToFour, operations.FiveToEight, operations.NineToSixteen,
                    operations.SeventeenToThirtyTwo, operations.ThirtyThreeToSixtyFour,
                    bytes.Zero, bytes.OneToFourKiB, bytes.OverFourKiBToSixtyFourKiB,
                    bytes.OverSixtyFourKiBToOneMiB, bytes.OverOneMiBToFourMiB }.Any(value => value < 0) ||
                operations.One + operations.TwoToFour + operations.FiveToEight + operations.NineToSixteen +
                    operations.SeventeenToThirtyTwo + operations.ThirtyThreeToSixtyFour != batches.CommittedBatchCount ||
                bytes.Zero + bytes.OneToFourKiB + bytes.OverFourKiBToSixtyFourKiB +
                    bytes.OverSixtyFourKiBToOneMiB + bytes.OverOneMiBToFourMiB != batches.CommittedBatchCount)
                throw new ProjectServiceContractException("candidate_writer_batch_metrics_invalid", "Writer batch distributions are invalid.");
        }
    }
}

internal static class CandidateCostDiagnosticsStore
{
    public static string PathFor(SourceEpochWorkerPaths paths) => paths.CostDiagnosticsPath;

    public static CandidateCostDiagnosticsReceipt Read(
        ProjectServicePaths paths,
        string path,
        SourceEpochWorkerFastHandoff handoff)
    {
        var receipt = IndexWorkerProtocol.ReadCandidateCostDiagnostics(
            paths,
            path,
            "candidate cost diagnostics");
        receipt.Validate(handoff);
        var resultPath = new SourceEpochWorkerPaths(paths, handoff.JobId).ResultPath;
        if (!File.Exists(resultPath) ||
            !string.Equals(
                receipt.ResultSha256,
                IndexWorkerProtocol.ComputeSha256(resultPath),
                StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "candidate_cost_result_digest_mismatch",
                "Candidate cost diagnostics do not bind the immutable Worker result.");
        }
        if (ExternalControlProtocol.ComputeSha256(File.ReadAllBytes(path)) !=
            ExternalControlProtocol.ComputeSha256(
                IndexWorkerProtocol.SerializeCandidateCostDiagnostics(receipt)))
        {
            throw new ProjectServiceContractException(
                "candidate_cost_diagnostics_canonical_mismatch",
                "Candidate cost diagnostics are not canonical.");
        }

        return receipt;
    }

    public static bool TryPublish(
        ProjectServicePaths paths,
        string path,
        CandidateCostDiagnosticsReceipt receipt,
        SourceEpochWorkerFastHandoff handoff)
    {
        try
        {
            receipt.Validate(handoff);
            var bytes = IndexWorkerProtocol.SerializeCandidateCostDiagnostics(receipt);
            if (bytes.Length > CandidateCostDiagnosticsReceipt.MaximumBytes)
            {
                return false;
            }

            if (File.Exists(path))
            {
                return File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes);
            }

            IndexWorkerProtocol.WriteCandidateCostDiagnostics(paths, path, receipt);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

internal static partial class IndexWorkerProtocol
{
    // Use the same enum/escaping codec for size, idempotence, write and read.
    internal static byte[] SerializeCandidateCostDiagnostics(CandidateCostDiagnosticsReceipt receipt) =>
        SerializeCanonical(receipt);

    public static CandidateCostDiagnosticsReceipt ReadCandidateCostDiagnostics(
        ProjectServicePaths paths,
        string path,
        string description)
    {
        return ReadCanonical<CandidateCostDiagnosticsReceipt>(paths, path, description);
    }

    public static void WriteCandidateCostDiagnostics(
        ProjectServicePaths paths,
        string path,
        CandidateCostDiagnosticsReceipt receipt)
    {
        WriteCanonical(paths, path, receipt);
    }
}

internal static class CandidateCostDiagnosticsFactory
{
    public static CandidateCostDiagnosticsReceipt Create(
        SourceEpochWorkerFastHandoff handoff,
        FastFullRebuildWorkerResult result,
        IndexWorkerRuntimeMetricsSnapshot? metrics,
        GlobalCapacityTelemetrySnapshot? capacity,
        string resultSha256)
    {
        var snapshot = metrics;
        var routes = snapshot is { CollectionEnabled: true, Routes.Count: 4 }
            ? snapshot.Routes.Select(value => value.CompletedCount < value.Count
                ? value with { Measurement = "partial" }
                : value).ToArray()
            : new[]
            {
                UnmeasuredRoute(IndexWorkerProductionRouteOwners.IdentityOnly),
                UnmeasuredRoute(IndexWorkerProductionRouteOwners.OrdinaryYaml),
                UnmeasuredRoute(IndexWorkerProductionRouteOwners.LargeYamlV4),
                UnmeasuredRoute(IndexWorkerProductionRouteOwners.DeferredLargeYaml)
            };
        var operations = snapshot == null
            ? new List<CandidateCostOperation>(14)
            {
                Unmeasured("source_read"), Unmeasured("meta_read"),
                Unmeasured("parser_provider"), Unmeasured("aggregator_publication"),
                Unmeasured("aggregator_batching"), Unmeasured("aggregator_writer"),
                Unmeasured("aggregator_transaction"), Unmeasured("aggregator_commit"),
                Unmeasured("aggregator_drain_wait"), Unmeasured("aggregator_queue_wait"),
                capacity == null
                    ? Unmeasured("capacity_wait")
                    : Measured("capacity_wait", capacity.WaitedCount, 0,
                        capacity.TotalWaitMicroseconds),
                Unmeasured("path_stability_correctness"),
                Unmeasured("cancellation_terminal_overhead"),
                Unmeasured("terminal_output")
            }
            : new List<CandidateCostOperation>(14)
            {
                Measured("source_read", snapshot.SourceReadCount,
                    snapshot.StableReaderSourceReadBytes + snapshot.OrdinaryProviderSourceReadBytes,
                    snapshot.StableReaderSourceReadMicroseconds + snapshot.OrdinaryProviderSourceReadMicroseconds),
                Measured("meta_read", snapshot.MetaReadCount,
                    snapshot.StableReaderMetaReadBytes,
                    snapshot.StableReaderMetaReadMicroseconds),
                Measured("parser_provider", snapshot.OrdinaryProviderAttemptCount,
                    null, snapshot.OrdinaryProviderExecutionMicroseconds),
                Partial("aggregator_publication", snapshot.Aggregator.PublishedMessageCount),
                Unmeasured("aggregator_batching"),
                Measured("aggregator_writer", snapshot.Aggregator.WriterOperationCount,
                    null, snapshot.Aggregator.WriterOperationMicroseconds),
                Measured("aggregator_transaction", snapshot.Aggregator.TransactionCount,
                    null, snapshot.Aggregator.TransactionMicroseconds),
                Measured("aggregator_commit", snapshot.Aggregator.CommitCount,
                    null, snapshot.Aggregator.CommitMicroseconds),
                Measured("aggregator_drain_wait", snapshot.Aggregator.DrainWaitCount,
                    null, snapshot.Aggregator.DrainWaitMicroseconds),
                Measured("aggregator_queue_wait", snapshot.Aggregator.BackpressureWaitCount,
                    null, snapshot.Aggregator.BackpressureWaitMicroseconds),
                capacity == null
                    ? Unmeasured("capacity_wait")
                    : Measured("capacity_wait", capacity.WaitedCount, 0, capacity.TotalWaitMicroseconds),
                Measured("path_stability_correctness", snapshot.CorrectnessCheckCount,
                    null, snapshot.CorrectnessCheckMicroseconds),
                Unmeasured("cancellation_terminal_overhead"),
                Unmeasured("terminal_output")
            };

        var partial = result.Outcome != SourceEpochOutcome.Converged || routes.Any(value =>
            value.Measurement == "partial" ||
            value.Measurement == "measured" && value.CompletedCount < value.Count);

        var receipt = new CandidateCostDiagnosticsReceipt(
            CandidateCostDiagnosticsReceipt.ExpectedSchema,
            handoff.JobId,
            handoff.WorkerLaunchId,
            result.Outcome,
            result.Reason,
            result.Schema,
            resultSha256,
            snapshot?.CollectionEnabled == true,
            partial,
            Stopwatch.Frequency,
            snapshot?.CandidateBuildElapsedTicks ?? 0,
            snapshot?.CandidateBuildInclusiveMicroseconds ?? 0,
            CandidateCostDiagnosticsReceipt.InclusiveNestedTimingSemantics,
            routes,
            operations,
            0,
            1,
            snapshot?.PhaseAttribution ??
                new CandidatePhaseAttributionMetrics(false).Capture(),
            snapshot?.ManifestPreparation ??
                new ManifestPreparationMeasurement(snapshot?.CollectionEnabled == true).Capture())
        {
            WriterBatches = snapshot?.Aggregator.BatchMetrics,
            WriterOwnership = snapshot?.Aggregator.ProducerBatchMetrics,
            WriterBreakdown = snapshot?.Aggregator.WriterBreakdown,
            ValidationBreakdown = snapshot?.Aggregator.ValidationBreakdown
        };
        var started = Stopwatch.GetTimestamp();
        _ = IndexWorkerProtocol.SerializeCandidateCostDiagnostics(receipt);
        var elapsed = checked(
            (Stopwatch.GetTimestamp() - started) * 1_000_000L / Stopwatch.Frequency);
        receipt = receipt with { ReceiptSerializationMicroseconds = elapsed };
        for (var attempt = 0; attempt < 4; attempt++)
        {
            var length = IndexWorkerProtocol.SerializeCandidateCostDiagnostics(receipt).Length;
            if (receipt.ReceiptBytes == length)
            {
                return receipt;
            }

            receipt = receipt with { ReceiptBytes = length };
        }

        throw new ProjectServiceContractException(
            "candidate_cost_receipt_size_unstable",
            "Candidate cost diagnostics could not establish their canonical byte length.");
    }

    private static CandidateCostOperation Measured(string name, long count, long? bytes, long duration) =>
        new(name, count, bytes, duration, count == 0 ? 0 : duration / count, "measured");

    private static CandidateCostOperation Partial(
        string name,
        long? count = null,
        long? bytes = null,
        long? duration = null) =>
        new(name, count, bytes, duration,
            count is > 0 && duration != null ? duration / count : null, "partial");

    private static CandidateCostOperation Unmeasured(string name) =>
        new(name, null, null, null, null, "unmeasured");

    private static CandidateCostRoute UnmeasuredRoute(string owner) =>
        new(owner, null, null, null, null, null, null, "unmeasured");
}
