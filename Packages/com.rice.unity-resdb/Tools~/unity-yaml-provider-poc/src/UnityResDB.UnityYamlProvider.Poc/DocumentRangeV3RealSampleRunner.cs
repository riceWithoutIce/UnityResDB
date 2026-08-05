using System.ComponentModel;
using System.Diagnostics;
using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV3RealSampleRunner
{
    private const string SuiteRevision =
        "unity-yaml-isolated-document-range-parallelism-v3-real-sample-slice-1";
    private const string ContractIdentity = "unity-yaml-document-range-parallelism/v3";

    public int Run(DocumentRangeV3RealSampleOptions options)
    {
        var report = RunAsync(
            options ?? throw new ArgumentNullException(nameof(options)),
            DocumentRangeV3RealSampleProfile.Locked()).GetAwaiter().GetResult();
        return string.Equals(report.Status, "success", StringComparison.Ordinal) ? 0 : 1;
    }

    public int RunCompletionBaseline(DocumentRangeV3RealSampleOptions options)
    {
        var report = RunAsync(
            options ?? throw new ArgumentNullException(nameof(options)),
            DocumentRangeV3RealSampleProfile.CompletionBaseline()).GetAwaiter().GetResult();
        return string.Equals(report.Status, "success", StringComparison.Ordinal) ? 0 : 1;
    }

    internal async Task<DocumentRangeV3RealSampleReport> RunAsync(
        DocumentRangeV3RealSampleOptions options,
        DocumentRangeV3RealSampleProfile profile)
    {
        ArgumentNullException.ThrowIfNull(options);
        profile = (profile ?? throw new ArgumentNullException(nameof(profile))).Validate();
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

        var eligible = manifest.Entries
            .Where(value =>
                string.Equals(value.Extension, ".unity", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(value.ResourceClass, "unity_yaml_scene", StringComparison.Ordinal) &&
                value.Source.Bytes >= profile.Limits.ActivationThresholdBytes &&
                value.Source.Bytes <= profile.Limits.MaximumSourceBytes)
            .OrderByDescending(value => value.Source.Bytes)
            .ThenBy(value => value.LogicalPath, StringComparer.Ordinal)
            .ToArray();
        var selected = eligible.FirstOrDefault() ?? throw new InvalidOperationException(
            "The locked manifest contains no Scene eligible for document-range v3.");
        var expectedMetaGuid = UnityGuid.NormalizeNonZero(
            selected.MetaGuid ?? string.Empty,
            "locked Scene meta guid");
        var physicalPath = RealSampleAdjudicationRunner.ResolveSourcePath(
            options.SourceProjectRoot,
            selected.LogicalPath);
        var layout = DocumentRangeV3RealSampleLayout.Create(
            options.OutputProjectRoot,
            options.RunId,
            profile);
        if (profile.EnforceSingleAttempt)
        {
            layout.ClaimLockedAttempt(new DocumentRangeV3RealSampleAttemptMarker(
                profile.AttemptMarkerSchema,
                options.RunId,
                DateTimeOffset.UtcNow,
                profile.ConfigurationIdentity,
                manifestSha256,
                verificationSha256,
                addendumSha256,
                selected.LogicalPath));
        }

        var startedUtc = DateTimeOffset.UtcNow;
        var attemptStopwatch = Stopwatch.StartNew();
        using var process = Process.GetCurrentProcess();
        process.Refresh();
        var processCpuBefore = process.TotalProcessorTime;
        using var deadlineCancellation = new CancellationTokenSource(
            profile.Limits.FileDeadline);
        var stableReader = new StableFileReader();
        StableReadResult? metaRead = null;
        SealValidationResult? metaValidation = null;
        DocumentRangeV3ParseResult? parseResult = null;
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
                    profile.QuietWindowMilliseconds,
                    profile.MaximumMetaBytes,
                    Probe: null),
                deadlineCancellation.Token).ConfigureAwait(false);
            peakWorkingSetBytes = Math.Max(
                peakWorkingSetBytes,
                metaRead.PeakWorkingSetBytes);
            if (!metaRead.Success || metaRead.Seal == null || metaRead.Content == null)
            {
                throw new DocumentRangeV3Exception(
                    deadlineCancellation.IsCancellationRequested
                        ? "file_timeout"
                        : "meta_read_failed",
                    metaRead.Message ?? "The locked Scene meta file could not be read stably.");
            }

            var metaParse = new MetaYamlAdapter().Parse(metaRead.Content);
            if (!metaParse.Success || metaParse.Identity == null)
            {
                throw new DocumentRangeV3Exception(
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
                throw new DocumentRangeV3Exception(
                    metaLockMatchedBefore ? "meta_guid_drift" : "meta_lock_drift",
                    "The current Scene meta identity differs from locked evidence.");
            }

            var remaining = profile.Limits.FileDeadline - attemptStopwatch.Elapsed;
            if (remaining <= TimeSpan.Zero)
            {
                throw new DocumentRangeV3Exception(
                    "file_timeout",
                    "The shared deadline expired before source-handle acquisition.");
            }

            var metaSeal = metaRead.Seal;
            var hooks = new DocumentRangeV3Hooks(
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
                            throw new DocumentRangeV3Exception(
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
            var request = new DocumentRangeV3ParseRequest(
                physicalPath,
                physicalPath + ".meta",
                selected.LogicalPath,
                options.OutputProjectRoot,
                Path.Combine(layout.ReportRunRoot, "staging"),
                expectedMetaGuid,
                selected.Source.Bytes,
                selected.Source.Sha256,
                selected.Source.LastWriteUtc.UtcDateTime.ToFileTimeUtc(),
                selected.Meta.Bytes,
                selected.Meta.Sha256,
                selected.Meta.LastWriteUtc.UtcDateTime.ToFileTimeUtc(),
                profile.Limits with { FileDeadline = remaining },
                hooks,
                CompletionMeasurement: profile.CompletionMeasurement);
            parseResult = await new ParallelParseSessionV3().ExecuteAsync(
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
        catch (DocumentRangeV3Exception exception)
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
        catch (Exception exception)
        {
            failureCode = "unexpected_real_sample_failure";
            failureMessage = exception.Message;
        }

        attemptStopwatch.Stop();
        process.Refresh();
        var processCpuMilliseconds = Math.Max(
            0,
            (process.TotalProcessorTime - processCpuBefore).TotalMilliseconds);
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
            deadlineCancellation.IsCancellationRequested,
            profile);
        var passed = gateFailures.Count == 0;
        if (!passed && string.IsNullOrWhiteSpace(failureCode))
        {
            failureCode = "acceptance_gate_failure";
            failureMessage = "One or more locked document-range v3 gates failed.";
        }

        var report = new DocumentRangeV3RealSampleReport(
            "unity-yaml-isolated-document-range-real-sample-adjudication-v3",
            ContractIdentity,
            profile.ConfigurationIdentity,
            SuiteRevision,
            profile.ExecutionKind,
            profile.MaximumSceneExecuted,
            options.RunId,
            startedUtc,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ?? "unknown",
            manifest.SourceProjectName,
            selected.LogicalPath,
            manifest.Entries.Count,
            eligible.Length,
            manifestSha256,
            verificationSha256,
            addendumSha256,
            selected.Source,
            selected.Meta,
            expectedMetaGuid,
            profile.Limits,
            metaLockMatchedBefore,
            metaGuidMatchedBefore,
            metaSealRevalidated,
            attemptStopwatch.ElapsedMilliseconds,
            processCpuMilliseconds,
            peakWorkingSetBytes,
            passed ? "success" : "failed",
            failureCode,
            SanitizeMessage(failureMessage, options, physicalPath),
            gateFailures,
            parseResult,
            passed ? profile.SuccessDecision : profile.FailureDecision,
            BuildScope(profile));
        DocumentRangeV3RealSampleReportWriter.Write(layout, report);

        Console.WriteLine($"Document-range v3 real-sample status: {report.Status}");
        Console.WriteLine($"Execution: {report.ExecutionKind}");
        Console.WriteLine($"Maximum Scene executed: {report.MaximumSceneExecuted}");
        Console.WriteLine($"Decision: {report.Decision}");
        Console.WriteLine($"Elapsed: {report.TotalAttemptElapsedMilliseconds} ms");
        Console.WriteLine($"Peak Working Set: {report.PeakWorkingSetBytes} bytes");
        var reportJsonPath = Path.Combine(
            layout.ReportRunRoot,
            DocumentRangeV3RealSampleReportWriter.GetJsonFileName(report));
        Console.WriteLine($"Report JSON: {reportJsonPath}");
        return report;
    }

    private static IReadOnlyList<string> BuildGateFailures(
        ParserSelectionManifestEntry selected,
        DocumentRangeV3ParseResult? result,
        bool metaLockMatchedBefore,
        bool metaGuidMatchedBefore,
        bool metaSealRevalidated,
        long elapsedMilliseconds,
        long peakWorkingSetBytes,
        bool deadlineCancellationRequested,
        DocumentRangeV3RealSampleProfile profile)
    {
        var failures = new List<string>();
        AddFailure(failures, !metaLockMatchedBefore, "meta_lock_before");
        AddFailure(failures, !metaGuidMatchedBefore, "meta_guid_before");
        AddFailure(failures, !metaSealRevalidated, "meta_revalidation_before_commit");
        AddFailure(
            failures,
            elapsedMilliseconds > profile.Limits.FileDeadline.TotalMilliseconds ||
                deadlineCancellationRequested,
            "shared_deadline");
        AddFailure(
            failures,
            peakWorkingSetBytes > profile.Limits.MaximumWorkingSetBytes,
            "working_set_guard");
        if (result == null)
        {
            failures.Add("parse_result_missing");
            return failures;
        }

        AddFailure(failures, !result.Success, "session_success");
        AddFailure(
            failures,
            result.WorkerCount != DocumentRangeV3Limits.MaximumWorkers,
            "worker_count");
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
            result.DocumentCount < 1 || result.RangeCount < profile.Limits.WorkerCount ||
                result.RangeCount > profile.Limits.MaximumLogicalRanges,
            "complete_range_plan");
        AddFailure(
            failures,
            result.ProvisionalFactCount != result.CommittedFactCount ||
                string.IsNullOrWhiteSpace(result.FactEvidenceSha256) ||
                string.IsNullOrWhiteSpace(result.DiagnosticSha256),
            "complete_fact_evidence_commit");
        AddFailure(
            failures,
            result.Timing.FirstWorkerStartMilliseconds >=
                result.Timing.IntegrityEofMilliseconds ||
                result.Timing.CoordinateBases.Count != result.RangeCount ||
                result.Timing.IntegrityBytesRead != result.SourceLength ||
                result.Timing.ParserBytesRead != result.SourceLength,
            "progressive_complete_read");
        AddFailure(
            failures,
            result.WorkerReceipts.Count != DocumentRangeV3Limits.MaximumWorkers ||
                result.WorkerReceipts.Any(value =>
                    value.AssignedRangeIndices.Count == 0 ||
                    !string.Equals(value.Status, "success", StringComparison.Ordinal)),
            "isolated_worker_receipts");
        AddFailure(
            failures,
            result.WorkerReceipts.Select(value => value.ManagedThreadId).Distinct().Count() !=
                DocumentRangeV3Limits.MaximumWorkers ||
                result.Timing.DedicatedWorkerThreadCount != DocumentRangeV3Limits.MaximumWorkers,
            "dedicated_worker_threads");
        AddFailure(
            failures,
            result.Timing.MaximumConcurrentWorkers != DocumentRangeV3Limits.MaximumWorkers ||
                result.Timing.MaximumConcurrentParsers != DocumentRangeV3Limits.MaximumWorkers ||
                result.Timing.FourWorkerOverlapMilliseconds <= 0 ||
                result.Timing.FourParserOverlapMilliseconds <= 0,
            "four_worker_parser_overlap");
        AddFailure(
            failures,
            result.Timing.PeerWaitMilliseconds != 0 ||
                result.Timing.SharedQueueWaitMilliseconds != 0 ||
                result.WorkerReceipts.Any(value =>
                    value.PeerWaitMilliseconds != 0 ||
                    value.SharedQueueWaitMilliseconds != 0),
            "no_peer_or_shared_queue_wait");
        AddFailure(
            failures,
            !result.Resources.Balanced || result.Resources.Outstanding != 0,
            "resource_balance");
        AddFailure(
            failures,
            result.StateHistory.Count == 0 ||
                result.StateHistory[^1] != DocumentRangeV3SessionState.Disposed,
            "disposed_terminal");
        AddFailure(failures, !ReceiptsCoverSource(result), "range_receipt_coverage");
        AddFailure(failures, !WorklistsCoverSource(result), "worklist_coverage");
        AddFailure(
            failures,
            HasForbiddenSharedDataPathResource(result),
            "no_shared_data_path_resources");
        AddFailure(
            failures,
            !HasExactResourceCardinality(result),
            "isolated_resource_cardinality");

        var requiredResources = new List<string>
        {
            "cancellation_registration",
            "cancellation_source",
            "coordinator",
            "coordinator_meta_handle",
            "coordinator_source_handle",
            "integrity_buffer",
            "integrity_cursor",
            "integrity_task",
            "meta_hash_buffer",
            "meta_hash_cursor",
            "meta_identity_lease",
            "meta_validation_handle",
            "parser_provider",
            "planner_probe_buffer",
            "range_buffer",
            "range_view",
            "session_lease",
            "source_identity_lease",
            "staging_lease",
            "worker_source_handle",
            "worker_source_identity_lease",
            "worker_task",
            "worker_thread"
        };
        if (result.ProvisionalFactCount > 0)
        {
            requiredResources.Add("local_fact_batch_buffer");
        }
        if (result.DiagnosticCount > 0)
        {
            requiredResources.Add("local_diagnostic_batch_buffer");
        }
        if (result.ProvisionalFactCount > 0 || result.DiagnosticCount > 0)
        {
            requiredResources.Add("reduce_replay_buffer");
            requiredResources.Add("reduce_spill_handle");
            requiredResources.Add("worker_spill_file");
            requiredResources.Add("worker_spill_handle");
        }
        AddFailure(
            failures,
            requiredResources.Any(name => !result.Resources.Resources.Any(
                value => value.Name == name && value.Acquired > 0 && value.Balanced)),
            "resource_receipt_coverage");
        return failures;
    }

    private static bool ReceiptsCoverSource(DocumentRangeV3ParseResult result)
    {
        if (result.RangeReceipts.Count != result.RangeCount)
        {
            return false;
        }

        var nextByte = 0L;
        var nextDocument = 0;
        foreach (var receipt in result.RangeReceipts.OrderBy(value => value.RangeIndex))
        {
            if (!string.Equals(receipt.Status, "success", StringComparison.Ordinal) ||
                receipt.StartByteOffset != nextByte ||
                receipt.GlobalDocumentStartOrdinal != nextDocument ||
                receipt.GlobalDocumentEndOrdinalExclusive !=
                    receipt.GlobalDocumentStartOrdinal + receipt.LocalDocumentCount ||
                receipt.BytesConsumed !=
                    receipt.EndByteOffsetExclusive - receipt.StartByteOffset)
            {
                return false;
            }
            nextByte = receipt.EndByteOffsetExclusive;
            nextDocument = receipt.GlobalDocumentEndOrdinalExclusive;
        }
        return nextByte == result.SourceLength && nextDocument == result.DocumentCount;
    }

    private static bool WorklistsCoverSource(DocumentRangeV3ParseResult result)
    {
        var workers = result.WorkerReceipts.OrderBy(value => value.WorkerIndex).ToArray();
        if (workers.Length != result.WorkerCount ||
            workers.Sum(value => value.AssignedBytes) != result.SourceLength)
        {
            return false;
        }

        var assigned = workers.SelectMany(value => value.AssignedRangeIndices).ToArray();
        return assigned.SequenceEqual(Enumerable.Range(0, result.RangeCount)) &&
            workers.All(value => value.ParserBytesRead == value.AssignedBytes) &&
            workers.All(value => value.AssignedRangeIndices
                .Zip(value.AssignedRangeIndices.Skip(1), (left, right) => right == left + 1)
                .All(contiguous => contiguous));
    }

    private static bool HasForbiddenSharedDataPathResource(DocumentRangeV3ParseResult result)
    {
        var forbidden = new HashSet<string>(StringComparer.Ordinal)
        {
            "aggregate_queue",
            "aggregator_task",
            "range_queue",
            "shared_parser",
            "shared_queue",
            "shared_source_handle"
        };
        return result.Resources.Resources.Any(value => forbidden.Contains(value.Name));
    }

    private static bool HasExactResourceCardinality(DocumentRangeV3ParseResult result)
    {
        return ResourceMatches(result, "worker_task", result.WorkerCount) &&
            ResourceMatches(result, "worker_thread", result.WorkerCount) &&
            ResourceMatches(result, "worker_source_handle", result.WorkerCount) &&
            ResourceMatches(result, "worker_source_identity_lease", result.WorkerCount) &&
            ResourceMatches(result, "parser_provider", result.RangeCount) &&
            ResourceMatches(result, "range_buffer", result.RangeCount) &&
            ResourceMatches(result, "range_view", result.RangeCount);
    }

    private static bool ResourceMatches(
        DocumentRangeV3ParseResult result,
        string name,
        long expected)
    {
        var receipt = result.Resources.Resources.SingleOrDefault(value => value.Name == name);
        return receipt != null && receipt.Acquired == expected && receipt.Balanced;
    }

    private static void AddFailure(List<string> failures, bool condition, string name)
    {
        if (condition)
        {
            failures.Add(name);
        }
    }

    private static string BuildScope(DocumentRangeV3RealSampleProfile profile)
    {
        if (profile.MaximumSceneExecuted && profile.CompletionMeasurement)
        {
            return "This explicit read-only measurement selects only the largest locked Scene eligible for the reviewed document-range v3 completion baseline. It preserves the frozen four-Parser architecture, range planning, resource limits, identity checks, all-or-zero reduction, and source immutability while replacing the historical acceptance deadline with one fixed bounded measurement safety deadline. It allows no retry, runtime deadline tuning, fallback, source copy, YAML fragment, source modification, Unity, or AssetDatabase operation. Reports contain no source content and remain below the selected output project's Library/ResDB. A success records measurement evidence only and does not approve production or change existing policy.";
        }
        if (profile.MaximumSceneExecuted)
        {
            return "This explicit read-only adjudication selected only the largest locked Scene eligible for unity_yaml_scene document-range v3 from a complete independently verified manifest. It used fixed byte-size complete-document ranges, four immutable contiguous worklists, four independent source handles and Parser data paths, worker-local batching and digest spill, one independent complete integrity scan, deterministic post-join reduction, and one shared deadline beginning before source/meta handle acquisition. It allowed no retry, tuning, fallback, source copy, YAML fragment, source modification, Unity, or AssetDatabase operation. Reports contain no source content and remain below the selected output project's Library/ResDB. A pass permits only separate integration planning; a failure rejects v3 without changing production or manual policy.";
        }
        if (profile.CompletionMeasurement)
        {
            return "This scaled generated contract exercises the bounded v3 completion-measurement deadline path, four isolated Parser lanes, complete reduction, identity checks, resource balance, and report isolation below Library/ResDB. It does not execute a representative Scene, claim a formal measurement marker, read external project Assets or Packages, start Unity, publish a generation, or modify any non-generated source asset.";
        }
        return "This scaled synthetic entry contract exercises the v3 real-sample admission, selection, report, isolated parsing, post-join reduction, identity, and resource boundaries using generated inputs below Library/ResDB. It does not execute the locked maximum Scene, consume the formal one-attempt marker, approve production integration, read project Assets or Packages, start Unity, or modify any external source asset.";
    }

    private static string? SanitizeMessage(
        string? message,
        DocumentRangeV3RealSampleOptions options,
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
