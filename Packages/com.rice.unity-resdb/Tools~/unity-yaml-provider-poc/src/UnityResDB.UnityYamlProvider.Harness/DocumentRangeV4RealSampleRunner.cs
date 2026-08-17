using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;
using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4RealSampleRunner
{
    private const string SuiteRevision =
        "unity-yaml-document-range-v4-real-sample-slice-3";
    private const string ContractIdentity = "unity-yaml-document-range-parallelism/v4";

    public int Run(DocumentRangeV4RealSampleOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var activeProfile = DocumentRangeV4SceneProfileLock.Load(options.ProfilePath);
        var report = RunAsync(
            options,
            activeProfile,
            DocumentRangeV4RealSamplePolicy.Locked()).GetAwaiter().GetResult();
        return string.Equals(report.Status, "success", StringComparison.Ordinal) ? 0 : 1;
    }

    internal async Task<DocumentRangeV4RealSampleReport> RunAsync(
        DocumentRangeV4RealSampleOptions options,
        DocumentRangeV4ActiveProfile activeProfile,
        DocumentRangeV4RealSamplePolicy policy)
    {
        ArgumentNullException.ThrowIfNull(options);
        DocumentRangeV4SceneProfileLock.Validate(activeProfile);
        policy = (policy ?? throw new ArgumentNullException(nameof(policy))).Validate();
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

        var sceneThreshold = activeProfile.Profile.ProviderProfiles.Single(value =>
            string.Equals(
                value.ProviderKind,
                DocumentRangeV4ProviderKinds.Scene,
                StringComparison.Ordinal)).ParallelActivationThresholdBytes;
        var eligible = manifest.Entries
            .Where(value =>
                string.Equals(value.Extension, ".unity", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(value.ResourceClass, "unity_yaml_scene", StringComparison.Ordinal) &&
                value.Source.Bytes >= sceneThreshold)
            .OrderByDescending(value => value.Source.Bytes)
            .ThenBy(value => value.LogicalPath, StringComparer.Ordinal)
            .ToArray();
        var selected = eligible.FirstOrDefault() ?? throw new InvalidOperationException(
            "The locked manifest contains no Scene eligible for document-range v4.");
        var expectedMetaGuid = UnityGuid.NormalizeNonZero(
            selected.MetaGuid ?? string.Empty,
            "locked Scene meta guid");
        var physicalPath = RealSampleAdjudicationRunner.ResolveSourcePath(
            options.SourceProjectRoot,
            selected.LogicalPath);
        var layout = DocumentRangeV4RealSampleLayout.Create(
            options.OutputProjectRoot,
            options.RunId,
            policy,
            activeProfile);
        if (policy.EnforceSingleAttempt)
        {
            layout.ClaimLockedAttempt(new DocumentRangeV4RealSampleAttemptMarker(
                "unity-yaml-document-range-v4-locked-attempt-v2",
                options.RunId,
                DateTimeOffset.UtcNow,
                activeProfile.Profile.ProfileId,
                activeProfile.Profile.ProfileVersion,
                activeProfile.ConfigurationHash,
                activeProfile.ProfileEpoch,
                manifestSha256,
                verificationSha256,
                addendumSha256,
                selected.LogicalPath,
                selected.Source.Bytes));
        }

        var engineBinaryHash = HashAssembly();
        var startedUtc = DateTimeOffset.UtcNow;
        var attemptStopwatch = Stopwatch.StartNew();
        using var deadlineCancellation = new CancellationTokenSource(
            TimeSpan.FromMilliseconds(activeProfile.Profile.DeadlineMilliseconds));
        using var metrics = new ProcessMetricSampler(
            activeProfile.Profile.MaximumProcessWorkingSetBytes,
            deadlineCancellation);
        var stableReader = new StableFileReader();
        FileSignature? sourceIdentity = null;
        FileSignature? metaIdentity = null;
        var sourceLockMatchedBefore = false;
        var metaLockMatchedBefore = false;
        var metaGuidMatchedBefore = false;
        var sourceIdentityStableAfter = false;
        var metaIdentityStableAfter = false;
        DocumentRangeV4AdmissionReceipt? admissionReceipt = null;
        DocumentRangeV4PlanningReceipt? planningReceipt = null;
        DocumentRangeV4IntegrityReductionResult? sessionResult = null;
        string? failureCode = null;
        string? failureMessage = null;

        try
        {
            var metaRead = await stableReader.ReadAsync(
                physicalPath + ".meta",
                new StableReadRequest(
                    CaptureContent: true,
                    ForceWeakIdentity: false,
                    policy.QuietWindowMilliseconds,
                    policy.MaximumMetaBytes,
                    Probe: null),
                deadlineCancellation.Token).ConfigureAwait(false);
            if (!metaRead.Success || metaRead.Seal == null || metaRead.Content == null ||
                metaRead.Seal.Signature.Strength != FileIdentityStrength.Strong)
            {
                throw Failure(
                    deadlineCancellation.IsCancellationRequested
                        ? "file_timeout"
                        : "meta_read_failed",
                    metaRead.Message ?? "The locked Scene meta file could not be read stably.");
            }

            metaIdentity = metaRead.Seal.Signature;
            metaLockMatchedBefore = RealSampleAdjudicationRunner.DigestMatches(
                selected.Meta,
                metaRead.Seal);
            var metaParse = new MetaYamlAdapter().Parse(metaRead.Content);
            metaGuidMatchedBefore = metaParse is { Success: true, Identity: not null } &&
                string.Equals(
                    expectedMetaGuid,
                    metaParse.Identity.Guid,
                    StringComparison.Ordinal);
            if (!metaLockMatchedBefore || !metaGuidMatchedBefore)
            {
                throw Failure(
                    metaLockMatchedBefore ? "meta_guid_drift" : "meta_lock_drift",
                    "The current Scene meta identity differs from locked evidence.");
            }

            using var sourceHandle = File.OpenHandle(
                physicalPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                FileOptions.RandomAccess);
            sourceIdentity = WindowsFileIdentity.CaptureHandle(sourceHandle);
            var sourcePathIdentity = WindowsFileIdentity.CapturePath(physicalPath);
            sourceLockMatchedBefore = sourceIdentity.Strength == FileIdentityStrength.Strong &&
                !sourceIdentity.DeletePending &&
                sourceIdentity.EquivalentTo(sourcePathIdentity) &&
                MatchesLockedMetadata(selected.Source, sourceIdentity);
            if (!sourceLockMatchedBefore)
            {
                throw Failure(
                    "source_lock_drift",
                    "The current Scene source metadata differs from locked evidence.");
            }

            var prefix = ReadPrefix(sourceHandle, selected.Source.Bytes);
            var admission = DocumentRangeV4AdmissionFilter.Evaluate(
                selected.LogicalPath,
                activeProfile,
                new DocumentRangeV4SourceMetaIdentityAdmission(
                    SourceIdentitySucceeded: true,
                    MetaIdentitySucceeded: true,
                    PairIdentitySucceeded: true,
                    selected.Source.Bytes),
                prefix);
            admissionReceipt = admission.Receipt;
            if (!admission.Receipt.ParallelAttemptAdmitted || admission.Ticket == null)
            {
                throw Failure(
                    admission.Receipt.ReasonCode,
                    "The locked Scene did not pass v4 Provider admission.");
            }

            var planning = DocumentRangeV4AutomaticPlanner.TryCreate(
                sourceHandle,
                new DocumentRangeV4PlanningRequest(
                    activeProfile,
                    admission.Ticket,
                    new DocumentRangeV4PlanningIdentity(
                        selected.Source.Sha256,
                        selected.Meta.Sha256,
                        HashToken(selected.Source.Sha256 + ":" + selected.Meta.Sha256)),
                    engineBinaryHash),
                deadlineCancellation.Token);
            planningReceipt = planning.Receipt;
            if (!planning.Receipt.Success || planning.Plan == null)
            {
                throw Failure(
                    planning.Receipt.ErrorCode ?? DocumentRangeV4PlanningCodes.PlanFailed,
                    planning.Receipt.ErrorMessage ??
                        "The locked Scene range plan was not created.");
            }

            sessionResult = new DocumentRangeV4IntegrityReductionSession().Execute(
                new DocumentRangeV4IntegrityReductionRequest(
                    planning.Plan,
                    activeProfile,
                    physicalPath,
                    physicalPath + ".meta",
                    sourceIdentity,
                    metaIdentity,
                    options.OutputProjectRoot,
                    options.RunId,
                    selected.LogicalPath,
                    expectedMetaGuid,
                    ExpectedSourceSha256: selected.Source.Sha256),
                deadlineCancellation.Token);
            if (!sessionResult.Receipt.Success)
            {
                failureCode = sessionResult.Receipt.ErrorCode;
                failureMessage = sessionResult.Receipt.ErrorMessage;
            }
        }
        catch (DocumentRangeV4RealSampleException exception)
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
        metrics.SampleNow();
        metrics.Dispose();
        if (sourceIdentity != null)
        {
            sourceIdentityStableAfter = IdentityStillMatches(physicalPath, sourceIdentity);
        }
        if (metaIdentity != null)
        {
            metaIdentityStableAfter = IdentityStillMatches(physicalPath + ".meta", metaIdentity);
        }

        var gateFailures = BuildGateFailures(
            selected,
            activeProfile,
            sourceLockMatchedBefore,
            metaLockMatchedBefore,
            metaGuidMatchedBefore,
            sourceIdentityStableAfter,
            metaIdentityStableAfter,
            admissionReceipt,
            planningReceipt,
            sessionResult,
            attemptStopwatch.ElapsedMilliseconds,
            metrics.PeakWorkingSetBytes,
            metrics.WorkingSetExceeded,
            deadlineCancellation.IsCancellationRequested);
        var passed = gateFailures.Count == 0;
        if (!passed && string.IsNullOrWhiteSpace(failureCode))
        {
            failureCode = "acceptance_gate_failure";
            failureMessage = "One or more locked document-range v4 gates failed.";
        }

        var report = new DocumentRangeV4RealSampleReport(
            "unity-yaml-document-range-v4-real-sample-adjudication-v2",
            ContractIdentity,
            SuiteRevision,
            policy.ExecutionKind,
            policy.MaximumSceneExecuted,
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
            activeProfile.Profile.ProfileId,
            activeProfile.Profile.ProfileVersion,
            activeProfile.ConfigurationHash,
            activeProfile.ProfileEpoch,
            activeProfile.Profile,
            sourceLockMatchedBefore,
            metaLockMatchedBefore,
            metaGuidMatchedBefore,
            sourceIdentityStableAfter,
            metaIdentityStableAfter,
            attemptStopwatch.ElapsedMilliseconds,
            metrics.PeakWorkingSetBytes,
            admissionReceipt,
            planningReceipt,
            sessionResult?.Receipt,
            passed ? "success" : "failed",
            failureCode,
            SanitizeMessage(failureMessage, options, physicalPath),
            gateFailures,
            passed ? policy.SuccessDecision : policy.FailureDecision,
            BuildScope(policy));
        DocumentRangeV4RealSampleReportWriter.Write(layout, report);

        Console.WriteLine($"Document-range v4 real-sample status: {report.Status}");
        Console.WriteLine($"Execution: {report.ExecutionKind}");
        Console.WriteLine($"Maximum Scene executed: {report.MaximumSceneExecuted}");
        Console.WriteLine($"Decision: {report.Decision}");
        Console.WriteLine($"Elapsed: {report.TotalAttemptElapsedMilliseconds} ms");
        Console.WriteLine($"Peak Working Set: {report.PeakWorkingSetBytes} bytes");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(layout.ReportRunRoot, "document-range-v4-real-sample.json")}");
        return report;
    }

    private static IReadOnlyList<string> BuildGateFailures(
        ParserSelectionManifestEntry selected,
        DocumentRangeV4ActiveProfile activeProfile,
        bool sourceLockMatchedBefore,
        bool metaLockMatchedBefore,
        bool metaGuidMatchedBefore,
        bool sourceIdentityStableAfter,
        bool metaIdentityStableAfter,
        DocumentRangeV4AdmissionReceipt? admission,
        DocumentRangeV4PlanningReceipt? planning,
        DocumentRangeV4IntegrityReductionResult? result,
        long elapsedMilliseconds,
        long peakWorkingSetBytes,
        bool workingSetExceeded,
        bool deadlineCancellationRequested)
    {
        var failures = new List<string>();
        AddFailure(failures, !sourceLockMatchedBefore, "source_lock_before");
        AddFailure(failures, !metaLockMatchedBefore, "meta_lock_before");
        AddFailure(failures, !metaGuidMatchedBefore, "meta_guid_before");
        AddFailure(failures, !sourceIdentityStableAfter, "source_identity_after");
        AddFailure(failures, !metaIdentityStableAfter, "meta_identity_after");
        AddFailure(
            failures,
            elapsedMilliseconds > activeProfile.Profile.DeadlineMilliseconds ||
                deadlineCancellationRequested,
            "complete_file_deadline");
        AddFailure(
            failures,
            workingSetExceeded ||
                peakWorkingSetBytes > activeProfile.Profile.MaximumProcessWorkingSetBytes,
            "working_set_guard");
        AddFailure(
            failures,
            admission is not { ParallelAttemptAdmitted: true } ||
                admission.ParserFallbackAllowed || admission.FallbackCount != 0 ||
                admission.ParserStartCount != 0 || admission.SourceAttemptCount != 0,
            "provider_admission");
        AddFailure(
            failures,
            planning is not { Success: true } || planning.PlanIdentity == null ||
                planning.FinalRangeCount < 1 ||
                planning.WorkerCount != planning.FinalRangeCount ||
                planning.ParserCount != planning.FinalRangeCount ||
                planning.UniqueProbeBytes >= selected.Source.Bytes ||
                planning.SourceCopyCount != 0 || planning.YamlFragmentCount != 0 ||
                planning.WorkerStartCount != 0 || planning.ParserStartCount != 0 ||
                planning.FallbackCount != 0,
            "immutable_complete_range_plan");
        if (result == null)
        {
            failures.Add("session_result_missing");
            return failures;
        }

        var receipt = result.Receipt;
        var capacity = receipt.Admission;
        AddFailure(failures, !receipt.Success, "session_success");
        AddFailure(
            failures,
            !string.Equals(
                receipt.Integrity.Sha256,
                selected.Source.Sha256,
                StringComparison.Ordinal) ||
                receipt.Integrity.LogicalBytesRead != selected.Source.Bytes ||
                receipt.ReadAccounting.ParserRangeLogicalBytes != selected.Source.Bytes,
            "locked_complete_integrity");
        AddFailure(
            failures,
            !receipt.Parity.Complete || !receipt.AllOrZeroCommit ||
                receipt.ProvisionalResultDiscarded ||
                receipt.SourceCopyCreated || receipt.YamlFragmentCreated ||
                receipt.ParserWaitedForIntegrityCoordinates,
            "deterministic_reduction_commit");
        AddFailure(
            failures,
            !RangesCoverSource(receipt.Ranges, selected.Source.Bytes),
            "range_receipt_coverage");
        AddFailure(
            failures,
            capacity.FinalRangeCount != planning?.FinalRangeCount ||
                capacity.FinalRangeCount > DocumentRangeV4ProfileCodec.StructuralLaneLimit ||
                capacity.WorkerContextCount != capacity.FinalRangeCount ||
                capacity.WorkerTaskCount != capacity.FinalRangeCount ||
                capacity.ReadyWorkerCount != capacity.FinalRangeCount ||
                capacity.StartedParserCount != capacity.FinalRangeCount ||
                capacity.CompletedWorkerCount != capacity.FinalRangeCount ||
                capacity.JoinedWorkerCount != capacity.FinalRangeCount ||
                capacity.DisposedWorkerCount != capacity.FinalRangeCount ||
                capacity.UniqueWorkerThreadCount != capacity.FinalRangeCount ||
                capacity.UniqueSourceHandleOwnerCount != capacity.FinalRangeCount ||
                capacity.UniqueParserOwnerCount != capacity.FinalRangeCount ||
                capacity.UniqueProviderOwnerCount != capacity.FinalRangeCount ||
                capacity.StartGateReleaseCount != 1 ||
                capacity.EarlyParserStartCount != 0 ||
                capacity.MaximumConcurrentParserLanes != capacity.FinalRangeCount,
            "one_range_one_isolated_lane");
        AddFailure(
            failures,
            capacity.PeerWaitCount != 0 ||
                capacity.SharedDataPathQueueCount != 0 ||
                capacity.SharedDataPathAggregatorCount != 0 ||
                capacity.SharedDataPathParserCount != 0 ||
                capacity.SharedDataPathProviderCount != 0 ||
                capacity.SharedDataPathStreamCount != 0 ||
                capacity.SharedDataPathBufferCount != 0 ||
                capacity.SharedDataPathBatchCount != 0 ||
                capacity.SharedDataPathSpillCount != 0 ||
                capacity.SharedDataPathLockCount != 0 ||
                capacity.SharedDataPathSemaphoreCount != 0 ||
                capacity.LaneClampCount != 0 || capacity.FallbackCount != 0 ||
                capacity.PlanMutationCount != 0,
            "no_shared_data_path_or_fallback");
        AddFailure(
            failures,
            !capacity.TerminalOwnership.Balanced ||
                capacity.TerminalOwnership.TotalOutstanding != 0 ||
                capacity.OutstandingGeneratedArtifactCount != 0 ||
                capacity.CleanupErrorCount != 0 ||
                !capacity.LifecycleValid ||
                !receipt.ReductionResources.Balanced ||
                receipt.ReductionResources.Outstanding != 0,
            "terminal_resource_release");
        AddFailure(
            failures,
            !receipt.Success &&
                (receipt.CommittedFactCount != 0 ||
                 receipt.CommittedDiagnosticCount != 0 ||
                 result.Facts.Count != 0 || result.Diagnostics.Count != 0),
            "failure_zero_commit");
        return failures;
    }

    private static bool RangesCoverSource(
        IReadOnlyList<DocumentRangeV4IntegrityReductionRangeReceipt> ranges,
        long sourceLength)
    {
        var next = 0L;
        foreach (var range in ranges.OrderBy(value => value.RangeIndex))
        {
            if (range.StartByteOffset != next ||
                range.ParserBytesRead !=
                    range.EndByteOffsetExclusive - range.StartByteOffset)
            {
                return false;
            }
            next = range.EndByteOffsetExclusive;
        }
        return next == sourceLength;
    }

    private static ReadOnlyMemory<byte> ReadPrefix(
        SafeFileHandle sourceHandle,
        long sourceLength)
    {
        var buffer = new byte[Math.Min(
            DocumentRangeV4UnityYamlPrefixClassifier.MaximumPrefixProbeBytes,
            checked((int)Math.Min(sourceLength, int.MaxValue)))];
        var count = RandomAccess.Read(sourceHandle, buffer, fileOffset: 0);
        return buffer.AsMemory(0, count);
    }

    private static bool MatchesLockedMetadata(
        LockedFileDigest expected,
        FileSignature observed)
    {
        return observed.Length == expected.Bytes &&
            observed.LastWriteTimeUtcTicks == expected.LastWriteUtc.UtcDateTime.ToFileTimeUtc();
    }

    private static bool IdentityStillMatches(string path, FileSignature expected)
    {
        try
        {
            var observed = WindowsFileIdentity.CapturePath(path);
            return observed.EquivalentTo(expected) && !observed.DeletePending;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or Win32Exception)
        {
            return false;
        }
    }

    private static string HashAssembly()
    {
        var path = typeof(DocumentRangeV4RealSampleRunner).Assembly.Location;
        return string.IsNullOrWhiteSpace(path)
            ? HashToken("document-range-v4-real-sample-engine")
            : DocumentRangeV4CalibrationGeneratedData.HashFile(path);
    }

    private static string HashToken(string value)
    {
        return Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();
    }

    private static void AddFailure(List<string> failures, bool condition, string name)
    {
        if (condition)
        {
            failures.Add(name);
        }
    }

    private static DocumentRangeV4RealSampleException Failure(string code, string message)
    {
        return new DocumentRangeV4RealSampleException(code, message);
    }

    private static string BuildScope(DocumentRangeV4RealSamplePolicy policy)
    {
        return policy.MaximumSceneExecuted
            ? "This explicit read-only adjudication selects only the largest locked Scene eligible for the reviewed document-range v4 profile from a complete independently verified manifest. It uses bounded prefix classification and local boundary probes before one range creates one worker and one independent Parser, with an independent complete integrity lane, deterministic post-join reduction, locked digest verification before commit, and one complete-file deadline beginning before source/meta handle acquisition. It allows no retry, tuning, lane clamp, fallback, source copy, YAML fragment, source modification, Unity, or AssetDatabase operation. Reports and temporary artifacts remain below the selected output project's Library/ResDB. A pass permits only a separate production-integration decision; a failure preserves the existing production and manual policies."
            : "This generated entry contract exercises the locked document-range v4 profile, evidence validation, deterministic maximum-eligible selection, bounded admission and planning, isolated Parser lanes, independent integrity, locked digest verification, zero-commit failure, reporting, and terminal cleanup below Library/ResDB. It does not consume the formal one-attempt marker, read an external project, start Unity, call AssetDatabase, activate production routing, or modify any non-generated source asset.";
    }

    private static string? SanitizeMessage(
        string? message,
        DocumentRangeV4RealSampleOptions options,
        string physicalPath)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return null;
        }
        return message
            .Replace(physicalPath, "<source-file>", StringComparison.OrdinalIgnoreCase)
            .Replace(options.SourceProjectRoot, "<source-project>", StringComparison.OrdinalIgnoreCase)
            .Replace(options.OutputProjectRoot, "<output-project>", StringComparison.OrdinalIgnoreCase)
            .Replace(options.ProfilePath, "<locked-profile>", StringComparison.OrdinalIgnoreCase)
            .Replace('\r', ' ')
            .Replace('\n', ' ');
    }

    private sealed class DocumentRangeV4RealSampleException : Exception
    {
        public DocumentRangeV4RealSampleException(string code, string message)
            : base(message)
        {
            Code = code;
        }

        public string Code { get; }
    }
}
