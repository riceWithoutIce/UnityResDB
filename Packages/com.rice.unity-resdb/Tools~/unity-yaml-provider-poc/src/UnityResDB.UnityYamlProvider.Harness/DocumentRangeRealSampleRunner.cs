using System.ComponentModel;
using System.Diagnostics;
using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeRealSampleRunner
{
    private const string SuiteRevision =
        "unity-yaml-document-range-parallelism-v1-real-sample-slice-1";
    private const string ContractIdentity = "unity-yaml-document-range-parallelism/v1";
    private const string ConfigurationIdentity =
        "unity-yaml-document-range-parallelism-v1-locked-maximum-scene-4lane-120s";
    private const int LaneCount = 4;
    private const int SharedDeadlineSeconds = 120;
    private const int MaximumDocumentCount = 4_000_000;
    private const int MaximumDominantDocumentPercent = 50;
    private const int ReadBufferBytes = 256 * 1024;
    private const int MaximumMetaBytes = 4 * 1024 * 1024;
    private const int QuietWindowMilliseconds = 25;
    private const long Mebibyte = 1024L * 1024L;
    private const long MaximumSourceBytes = 2047L * Mebibyte;
    private const long MaximumBoundaryIndexBytes = 256L * Mebibyte;
    private const long MaximumSpillBytes = 1024L * Mebibyte;
    private const long MaximumWorkingSetBytes = 1024L * Mebibyte;

    public int Run(DocumentRangeRealSampleOptions options)
    {
        return RunAsync(options ?? throw new ArgumentNullException(nameof(options)))
            .GetAwaiter()
            .GetResult();
    }

    private static async Task<int> RunAsync(DocumentRangeRealSampleOptions options)
    {
        var layout = DocumentRangeRealSampleLayout.Create(
            options.OutputProjectRoot,
            options.RunId);
        var (manifest, manifestSha256) =
            RealSampleAdjudicationReportWriter.ReadManifest(options.ManifestPath);
        var (verification, verificationSha256) =
            RealSampleAdjudicationReportWriter.ReadVerification(options.VerificationPath);
        var (addendum, addendumSha256) =
            RealSampleAdjudicationReportWriter.ReadAddendum(options.ComparisonAddendumPath);
        RealSampleAdjudicationRunner.ValidateManifest(manifest);
        RealSampleAdjudicationRunner.ValidateVerification(
            manifest,
            manifestSha256,
            verification);
        RealSampleAdjudicationRunner.ValidateAddendum(addendum);
        RealSampleAdjudicationRunner.ValidateProjectIdentity(
            options.SourceProjectRoot,
            manifest,
            addendum);
        if (!string.Equals(manifest.RunId, addendum.RunId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The locked manifest and comparison addendum do not share one run identity.");
        }

        var selected = manifest.Entries
            .Where(value =>
                string.Equals(value.Extension, ".unity", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(
                    value.ResourceClass,
                    "unity_yaml_scene",
                    StringComparison.Ordinal))
            .OrderByDescending(value => value.Source.Bytes)
            .ThenBy(value => value.LogicalPath, StringComparer.Ordinal)
            .FirstOrDefault() ?? throw new InvalidOperationException(
                "The locked manifest contains no eligible Unity Scene.");
        if (selected.Source.Bytes < 1 || selected.Source.Bytes > MaximumSourceBytes)
        {
            throw new InvalidOperationException(
                "The locked maximum Scene exceeds the fixed v1 POC source envelope.");
        }

        var expectedMetaGuid = UnityGuid.NormalizeNonZero(
            selected.MetaGuid ?? string.Empty,
            "locked Scene meta guid");
        var physicalPath = RealSampleAdjudicationRunner.ResolveSourcePath(
            options.SourceProjectRoot,
            selected.LogicalPath);
        var startedUtc = DateTimeOffset.UtcNow;
        var attemptStopwatch = Stopwatch.StartNew();
        using var deadlineCancellation = new CancellationTokenSource(
            TimeSpan.FromSeconds(SharedDeadlineSeconds));
        var stableReader = new StableFileReader();
        StableReadResult? metaRead = null;
        SealValidationResult? metaValidation = null;
        DocumentRangeParseResult? parseResult = null;
        var metaLockMatchedBefore = false;
        var metaGuidMatchedBefore = false;
        var peakWorkingSetBytes = DocumentRangeProcessMetrics.SampleWorkingSet();
        string? failureCode = null;
        string? failureMessage = null;

        try
        {
            metaRead = await stableReader.ReadAsync(
                physicalPath + ".meta",
                new StableReadRequest(
                    CaptureContent: true,
                    ForceWeakIdentity: false,
                    QuietWindowMilliseconds,
                    MaximumMetaBytes,
                    Probe: null),
                deadlineCancellation.Token).ConfigureAwait(false);
            peakWorkingSetBytes = Math.Max(
                peakWorkingSetBytes,
                metaRead.PeakWorkingSetBytes);
            if (!metaRead.Success || metaRead.Seal == null || metaRead.Content == null)
            {
                throw new DocumentRangePocException(
                    deadlineCancellation.IsCancellationRequested
                        ? "file_timeout"
                        : "meta_read_failed",
                    metaRead.Message ?? "The locked Scene meta file could not be read stably.");
            }

            var metaParse = new MetaYamlAdapter().Parse(metaRead.Content);
            if (!metaParse.Success || metaParse.Identity == null)
            {
                throw new DocumentRangePocException(
                    "invalid_meta",
                    metaParse.Message ?? "The locked Scene meta identity is invalid.");
            }

            metaLockMatchedBefore = RealSampleAdjudicationRunner.DigestMatches(
                selected.Meta,
                metaRead.Seal);
            metaGuidMatchedBefore = string.Equals(
                expectedMetaGuid,
                metaParse.Identity.Guid,
                StringComparison.Ordinal);
            if (!metaLockMatchedBefore || !metaGuidMatchedBefore)
            {
                throw new DocumentRangePocException(
                    metaLockMatchedBefore ? "meta_guid_drift" : "meta_lock_drift",
                    "The current Scene meta identity differs from locked evidence.");
            }

            var remaining = TimeSpan.FromSeconds(SharedDeadlineSeconds) -
                attemptStopwatch.Elapsed;
            if (remaining <= TimeSpan.Zero)
            {
                throw new DocumentRangePocException(
                    "file_timeout",
                    "The shared deadline expired before source-handle acquisition.");
            }

            var metaSeal = metaRead.Seal;
            var hooks = new DocumentRangePocHooks(
                BeforeCommitAsync: async (resources, cancellationToken) =>
                {
                    resources.Acquire("meta_validation_handle");
                    try
                    {
                        metaValidation = await stableReader.ValidateSealAsync(
                            metaSeal,
                            cancellationToken).ConfigureAwait(false);
                        peakWorkingSetBytes = Math.Max(
                            peakWorkingSetBytes,
                            metaValidation.PeakWorkingSetBytes);
                        if (!metaValidation.Success)
                        {
                            throw new DocumentRangePocException(
                                cancellationToken.IsCancellationRequested
                                    ? "file_timeout"
                                    : "meta_changed_during_read",
                                metaValidation.Message ??
                                    "The Scene meta identity changed before commit.");
                        }
                    }
                    finally
                    {
                        resources.Release("meta_validation_handle");
                    }
                });
            var request = new DocumentRangeParseRequest(
                physicalPath,
                selected.LogicalPath,
                options.OutputProjectRoot,
                Path.Combine(layout.ReportRunRoot, "staging"),
                expectedMetaGuid,
                selected.Source.Bytes,
                selected.Source.Sha256,
                selected.Source.LastWriteUtc.UtcDateTime.ToFileTimeUtc(),
                new DocumentRangeParallelismLimits(
                    LaneCount,
                    remaining,
                    MaximumSourceBytes,
                    MaximumDocumentCount,
                    MaximumBoundaryIndexBytes,
                    MaximumSpillBytes,
                    ReadBufferBytes,
                    MaximumRetainedFacts: 0,
                    MaximumWorkingSetBytes,
                    MaximumDominantDocumentPercent,
                    new FactBatchLimits(256, 1024 * 1024)),
                hooks);
            parseResult = await new ParallelParseSession().ExecuteAsync(
                request,
                deadlineCancellation.Token).ConfigureAwait(false);
            peakWorkingSetBytes = Math.Max(
                peakWorkingSetBytes,
                parseResult.PeakWorkingSetBytes);
            if (!parseResult.Success)
            {
                failureCode = deadlineCancellation.IsCancellationRequested &&
                    string.Equals(parseResult.FailureCode, "cancelled", StringComparison.Ordinal)
                        ? "file_timeout"
                        : parseResult.FailureCode;
                failureMessage = parseResult.FailureMessage;
            }
        }
        catch (DocumentRangePocException exception)
        {
            failureCode = exception.Code;
            failureMessage = exception.Message;
        }
        catch (OperationCanceledException exception)
        {
            failureCode = deadlineCancellation.IsCancellationRequested
                ? "file_timeout"
                : "cancelled";
            failureMessage = exception.Message;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or Win32Exception)
        {
            failureCode = "io_error";
            failureMessage = exception.Message;
        }

        attemptStopwatch.Stop();
        peakWorkingSetBytes = Math.Max(
            peakWorkingSetBytes,
            DocumentRangeProcessMetrics.SampleWorkingSet());
        var metaSealRevalidated = metaValidation?.Success == true;
        var gateFailures = BuildGateFailures(
            selected,
            parseResult,
            metaLockMatchedBefore,
            metaGuidMatchedBefore,
            metaSealRevalidated,
            attemptStopwatch.ElapsedMilliseconds,
            peakWorkingSetBytes,
            deadlineCancellation.IsCancellationRequested);
        var passed = gateFailures.Count == 0;
        if (!passed && string.IsNullOrWhiteSpace(failureCode))
        {
            failureCode = "acceptance_gate_failure";
            failureMessage = "One or more locked document-range acceptance gates failed.";
        }

        var status = passed ? "success" : "failed";
        var decision = passed
            ? "eligible_for_integration_planning"
            : "reject_document_range_parallelism_v1";
        var report = new DocumentRangeRealSampleReport(
            "unity-yaml-document-range-real-sample-adjudication-v1",
            ContractIdentity,
            ConfigurationIdentity,
            SuiteRevision,
            options.RunId,
            startedUtc,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ?? "unknown",
            manifest.SourceProjectName,
            selected.LogicalPath,
            manifestSha256,
            verificationSha256,
            addendumSha256,
            selected.Source,
            selected.Meta,
            expectedMetaGuid,
            LaneCount,
            SharedDeadlineSeconds,
            MaximumWorkingSetBytes,
            MaximumDocumentCount,
            MaximumBoundaryIndexBytes,
            MaximumSpillBytes,
            MaximumDominantDocumentPercent,
            metaLockMatchedBefore,
            metaGuidMatchedBefore,
            metaSealRevalidated,
            attemptStopwatch.ElapsedMilliseconds,
            peakWorkingSetBytes,
            status,
            failureCode,
            SanitizeMessage(failureMessage, options, physicalPath),
            gateFailures,
            parseResult,
            decision,
            "This explicit read-only adjudication selected only the largest locked unity_yaml_scene from a complete independently verified manifest. It used exactly four virtual document ranges, one Parser and Provider instance per range, one shared 120-second deadline beginning before source/meta handle acquisition, and no retry, lane change, Parser fallback, manual fallback, source copy, or source modification. Source and meta identity were required to match locked evidence and were revalidated before whole-file commitment. Reports contain no source content and remain below the selected output project's Library/ResDB. A pass permits only separate integration planning; a failure rejects document-range parallelism v1 without changing production.");
        DocumentRangeRealSampleReportWriter.Write(layout, report);

        Console.WriteLine($"Document-range maximum Scene status: {status}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine($"Elapsed: {report.TotalAttemptElapsedMilliseconds} ms");
        Console.WriteLine($"Peak Working Set: {report.PeakWorkingSetBytes} bytes");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(layout.ReportRunRoot, "document-range-real-sample.json")}");
        return passed ? 0 : 1;
    }

    private static IReadOnlyList<string> BuildGateFailures(
        ParserSelectionManifestEntry selected,
        DocumentRangeParseResult? result,
        bool metaLockMatchedBefore,
        bool metaGuidMatchedBefore,
        bool metaSealRevalidated,
        long elapsedMilliseconds,
        long peakWorkingSetBytes,
        bool deadlineCancellationRequested)
    {
        var failures = new List<string>();
        AddFailure(failures, !metaLockMatchedBefore, "meta_lock_before");
        AddFailure(failures, !metaGuidMatchedBefore, "meta_guid_before");
        AddFailure(failures, !metaSealRevalidated, "meta_revalidation_before_commit");
        AddFailure(
            failures,
            elapsedMilliseconds > SharedDeadlineSeconds * 1000L ||
                deadlineCancellationRequested,
            "shared_deadline");
        AddFailure(
            failures,
            peakWorkingSetBytes > MaximumWorkingSetBytes,
            "working_set_guard");
        if (result == null)
        {
            failures.Add("parse_result_missing");
            return failures;
        }

        AddFailure(failures, !result.Success, "session_success");
        AddFailure(failures, result.LaneCount != LaneCount, "lane_count");
        AddFailure(
            failures,
            result.SourceLength != selected.Source.Bytes ||
                !string.Equals(
                    result.SourceSha256,
                    selected.Source.Sha256,
                    StringComparison.Ordinal),
            "source_lock");
        AddFailure(
            failures,
            result.DocumentCount < LaneCount || result.RangeCount != LaneCount,
            "four_complete_ranges");
        AddFailure(
            failures,
            result.ProvisionalFactCount != result.CommittedFactCount ||
                string.IsNullOrWhiteSpace(result.FactEvidenceSha256) ||
                string.IsNullOrWhiteSpace(result.DiagnosticSha256),
            "complete_fact_evidence_commit");
        AddFailure(
            failures,
            !result.Resources.Balanced || result.Resources.Outstanding != 0,
            "resource_balance");
        var requiredResources = new List<string>
        {
            "boundary_index",
            "buffer",
            "cancellation_registration",
            "cancellation_source",
            "channel",
            "coordinator",
            "coordinator_task",
            "meta_validation_handle",
            "parser_provider",
            "session_lease",
            "source_handle",
            "source_identity_lease",
            "spill_file",
            "spill_handle",
            "staging_lease",
            "task",
            "view"
        };
        if (result.ProvisionalFactCount > 0)
        {
            requiredResources.Add("fact_batch");
        }
        AddFailure(
            failures,
            requiredResources.Any(name => !result.Resources.Resources.Any(
                value => value.Name == name && value.Acquired > 0 && value.Balanced)),
            "resource_receipt_coverage");
        AddFailure(
            failures,
            result.StateHistory.Count == 0 ||
                result.StateHistory[^1] != ParallelParseSessionState.Disposed,
            "disposed_terminal");
        AddFailure(
            failures,
            !ReceiptsCoverSource(result),
            "range_receipt_coverage");
        return failures;
    }

    private static bool ReceiptsCoverSource(DocumentRangeParseResult result)
    {
        if (result.RangeReceipts.Count != LaneCount)
        {
            return false;
        }

        var nextByte = 0L;
        var nextDocument = 0;
        foreach (var receipt in result.RangeReceipts.OrderBy(value => value.RangeIndex))
        {
            if (!string.Equals(receipt.Status, "success", StringComparison.Ordinal) ||
                receipt.StartByteOffset != nextByte ||
                receipt.FirstDocumentOrdinal != nextDocument ||
                receipt.BytesConsumed !=
                    receipt.EndByteOffsetExclusive - receipt.StartByteOffset)
            {
                return false;
            }
            nextByte = receipt.EndByteOffsetExclusive;
            nextDocument = checked(receipt.LastDocumentOrdinal + 1);
        }

        return nextByte == result.SourceLength && nextDocument == result.DocumentCount;
    }

    private static void AddFailure(List<string> failures, bool condition, string name)
    {
        if (condition)
        {
            failures.Add(name);
        }
    }

    private static string? SanitizeMessage(
        string? message,
        DocumentRangeRealSampleOptions options,
        string physicalPath)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return null;
        }

        return message
            .Replace(physicalPath, "<source-file>", StringComparison.OrdinalIgnoreCase)
            .Replace(
                options.SourceProjectRoot,
                "<source-project>",
                StringComparison.OrdinalIgnoreCase)
            .Replace(
                options.OutputProjectRoot,
                "<output-project>",
                StringComparison.OrdinalIgnoreCase)
            .Replace('\r', ' ')
            .Replace('\n', ' ');
    }
}
