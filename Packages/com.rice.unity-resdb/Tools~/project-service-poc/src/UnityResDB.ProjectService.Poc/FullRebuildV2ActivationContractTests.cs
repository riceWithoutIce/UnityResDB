using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using Aggregator = Rice.UnityResDB.FactAggregator;
using UnityResDBProjectBindingSettings = RiceWithoutIce.UnityResDB.Editor.UnityResDBProjectBindingSettings;

namespace Rice.UnityResDB.ProjectService;

internal static class FullRebuildV2ActivationContractTests
{
    private const string IndependentReadsEqualEmptyConflictPaths =
        "independent_reads_equal_empty_conflict_paths";
    private const string IndependentReadsEqualNonemptyConflictPaths =
        "independent_reads_equal_nonempty_conflict_paths";
    private const string ChangedScalarOrNullableResultContentIsRejected =
        "changed_scalar_or_nullable_result_content_is_rejected";
    private const string NullAndEmptyConflictPathsAreDistinct =
        "null_and_empty_conflict_paths_are_distinct";
    private const string ChangedConflictPathElementIsRejected =
        "changed_conflict_path_element_is_rejected";
    private const string ChangedConflictPathOrderIsRejected =
        "changed_conflict_path_order_is_rejected";
    private const string ChangedConflictPathCardinalityIsRejected =
        "changed_conflict_path_cardinality_is_rejected";
    private const string PublishedV3ZeroConflictsExplicitDiagnosticsAreAccepted =
        "published_v3_zero_conflicts_explicit_diagnostics_are_accepted";
    private const string PublishedV3MissingConflictCountIsRejected =
        "published_v3_missing_conflict_count_is_rejected";
    private const string PublishedV3MissingConflictPathsIsRejected =
        "published_v3_missing_conflict_paths_is_rejected";
    private const string PublishedV3MissingTruncationFlagIsRejected =
        "published_v3_missing_truncation_flag_is_rejected";
    private const string PublishedV3MissingPathsAndTruncationAreRejected =
        "published_v3_missing_paths_and_truncation_are_rejected";
    private const string RecoveryRejectsSameIncompletePublishedV3Result =
        "recovery_rejects_same_incomplete_published_v3_result";
    private const string ConflictedMetaSkippedCountProperty =
        "conflicted_meta_skipped_count";
    private const string ConflictedMetaPathsProperty = "conflicted_meta_paths";
    private const string ConflictedMetaPathsTruncatedProperty =
        "conflicted_meta_paths_truncated";

    public const int ExpectedFixtureCount = 6;

    public static readonly IReadOnlyList<string> Attempt5SubcaseNames = new[]
    {
        IndependentReadsEqualEmptyConflictPaths,
        IndependentReadsEqualNonemptyConflictPaths,
        ChangedScalarOrNullableResultContentIsRejected,
        NullAndEmptyConflictPathsAreDistinct,
        ChangedConflictPathElementIsRejected,
        ChangedConflictPathOrderIsRejected,
        ChangedConflictPathCardinalityIsRejected
    };

    public static readonly IReadOnlyList<string> Attempt8SubcaseNames = new[]
    {
        PublishedV3ZeroConflictsExplicitDiagnosticsAreAccepted,
        PublishedV3MissingConflictCountIsRejected,
        PublishedV3MissingConflictPathsIsRejected,
        PublishedV3MissingTruncationFlagIsRejected,
        PublishedV3MissingPathsAndTruncationAreRejected,
        RecoveryRejectsSameIncompletePublishedV3Result
    };

    public static readonly IReadOnlyList<string> FixtureNames = new[]
    {
        "v2_canonical_ingress_published_terminal_converges",
        "v2_failed_and_cancelled_preserve_prior_generation",
        "v2_blocked_ack_binds_persisted_result_v3",
        "v2_restart_recovery_is_single_launch",
        "v2_invalid_persisted_evidence_preserves_claim",
        "legacy_aliases_remain_strict_and_mixed_pairs_fail_closed"
    };

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var cases = new (string Name, Action<ProjectServicePaths> Run)[]
        {
            (FixtureNames[0], CanonicalIngressPublishedTerminalConverges),
            (FixtureNames[1], FailedAndCancelledPreservePriorGeneration),
            (FixtureNames[2], BlockedAckBindsPersistedResultV3),
            (FixtureNames[3], RestartRecoveryIsSingleLaunch),
            (FixtureNames[4], InvalidPersistedEvidencePreservesClaim),
            (FixtureNames[5], LegacyAliasesRemainStrictAndMixedPairsFailClosed)
        };
        var results = new List<ContractFixtureResult>(cases.Length);
        foreach (var fixture in cases)
        {
            var result = RunOne(fixture.Name, () => fixture.Run(paths));
            results.Add(result);
            if (!result.Passed)
            {
                break;
            }
        }
        return results;
    }

    private static void CanonicalIngressPublishedTerminalConverges(
        ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "published");
        var commandId = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(commandId);
        var result = harness.RunProductionV2(adapter, commandId);
        var workerPaths = new SourceEpochWorkerPaths(
            harness.Paths,
            JobId(commandId));
        RequirePublishedProductionResult(
            result,
            harness.Paths,
            workerPaths,
            harness.LastLaunchDiagnostic);

        try
        {
            var handoffEvidence = IndexWorkerProtocol.ReadFastHandoff(
                harness.Paths,
                workerPaths.HandoffPath);
            var receipt = IndexWorkerProtocol.ReadSourceEpochWorkerReceipt(
                harness.Paths,
                workerPaths.ReceiptPath,
                handoffEvidence.Handoff,
                handoffEvidence.Sha256).Receipt;
            var resultSha256 = IndexWorkerProtocol.ComputeSha256(workerPaths.ResultPath);
            var independentlyReadResult = IndexWorkerProtocol.ReadFastResult(
                harness.Paths,
                workerPaths.ResultPath,
                handoffEvidence.Handoff);
            Require(result.ConflictedMetaSkippedCount == 0 &&
                    result.ConflictedMetaPaths is { Count: 0 } &&
                    result.ConflictedMetaPathsTruncated == false &&
                    independentlyReadResult.ConflictedMetaSkippedCount == 0 &&
                    independentlyReadResult.ConflictedMetaPaths is { Count: 0 } &&
                    independentlyReadResult.ConflictedMetaPathsTruncated == false,
                PublishedV3ZeroConflictsExplicitDiagnosticsAreAccepted +
                ": production and durable results did not retain explicit zero diagnostics.");
            Require(result.ConflictedMetaPaths is { Count: 0 } &&
                    independentlyReadResult.ConflictedMetaPaths is { Count: 0 } &&
                    !ReferenceEquals(
                        result.ConflictedMetaPaths,
                        independentlyReadResult.ConflictedMetaPaths) &&
                    IndexWorkerProtocol.FastResultContentEquals(
                        result,
                        independentlyReadResult),
                IndependentReadsEqualEmptyConflictPaths +
                ": independent canonical reads did not retain equal empty content.");

            adapter.CompleteActiveFastIndex(result);

            var ack = harness.Store.ReadAck(
                ExternalCommandSlot.Index,
                harness.Configuration);
            var lifecycle = harness.ReadLifecycle(commandId);
            var active = harness.Publisher.ReadActive();
            Require(result.Published && result.Outcome == SourceEpochOutcome.Converged &&
                    result.Schema == FastFullRebuildWorkerResult.MetaCoverageSchema &&
                    result.CommandIdentity ==
                        SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity &&
                    result.CoveragePolicyIdentity ==
                        SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity &&
                    result.HandoffSha256 == handoffEvidence.Sha256 &&
                    result.ReceiptSha256 ==
                        IndexWorkerProtocol.ComputeSha256(workerPaths.ReceiptPath),
                "The canonical v2 production result lost its command, policy, schema, or digest binding.");
            Require(handoffEvidence.Handoff.Schema ==
                        SourceEpochWorkerFastHandoff.MetaCoverageSchema &&
                    handoffEvidence.Handoff.ResultIdentity ==
                        SourceEpochWorkerFastHandoff.MetaCoverageResultIdentity &&
                    receipt.Schema == SourceEpochWorkerReceipt.MetaCoverageSchema &&
                    active?.CoverageSchema == Aggregator.AggregatorDatabase.MetaCoverageSchema &&
                    active.ControlSchema ==
                        Aggregator.GenerationControlDocument.MetaCoverageActiveSchema &&
                    active.StagingSchema ==
                        Aggregator.AggregatorDatabase.MetaCoverageSchemaIdentity,
                "The v2 handoff, receipt, database, manifest, or pointer identity did not remain versioned.");
            Require(ack?.Command == SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity &&
                    ack.Disposition == "published" &&
                    lifecycle is
                    {
                        Stage: "terminal",
                        TerminalState: "published",
                        SuccessfulLaunchCount: 1,
                        MaximumConcurrentWorkers: 1
                    } &&
                    lifecycle.ResultSchema == FastFullRebuildWorkerResult.MetaCoverageSchema &&
                    lifecycle.ResultSha256 == resultSha256 &&
                    lifecycle.Generation == result.Generation &&
                    lifecycle.AckSha256 ==
                        IndexLifecycleReceiptStore.Hash(ack.ToCanonicalBytes()) &&
                    !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
                    !Directory.Exists(workerPaths.CandidateRoot),
                "Canonical v2 terminal convergence did not retire exactly one claim with matching evidence and cleanup.");
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                "Canonical v2 published-result verification failed; " +
                DescribeProductionTerminal(
                    result,
                    harness.Paths,
                    workerPaths,
                    harness.LastLaunchDiagnostic) +
                "; verification_error=" +
                BoundedDiagnostic(
                    exception.GetType().Name + ": " + exception.Message,
                    harness.Paths));
        }

        VerifyIndependentReadsEqualNonemptyConflictPaths(parent);
    }

    private static void VerifyIndependentReadsEqualNonemptyConflictPaths(
        ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "content-nonempty");
        var commandId = Guid.NewGuid().ToString("D");
        var handoff = harness.WriteHandoff(
            commandId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        var expectedPaths = new[]
        {
            "Assets/A.cs",
            "Assets/B.cs"
        };
        var written = harness.WritePublishedTerminal(
            handoff,
            conflictedMetaSkippedCount: 3,
            conflictedMetaPaths: expectedPaths,
            conflictedMetaPathsTruncated: true);
        var workerPaths = new SourceEpochWorkerPaths(harness.Paths, handoff.JobId);
        var firstRead = IndexWorkerProtocol.ReadFastResult(
            harness.Paths,
            workerPaths.ResultPath,
            handoff);
        var secondRead = IndexWorkerProtocol.ReadFastResult(
            harness.Paths,
            workerPaths.ResultPath,
            handoff);
        Require(firstRead.ConflictedMetaPaths != null &&
                secondRead.ConflictedMetaPaths != null &&
                !ReferenceEquals(
                    firstRead.ConflictedMetaPaths,
                    secondRead.ConflictedMetaPaths) &&
                firstRead.ConflictedMetaPaths.SequenceEqual(expectedPaths) &&
                secondRead.ConflictedMetaPaths.SequenceEqual(expectedPaths) &&
                IndexWorkerProtocol.FastResultContentEquals(written, firstRead) &&
                IndexWorkerProtocol.FastResultContentEquals(firstRead, secondRead),
            IndependentReadsEqualNonemptyConflictPaths +
            ": independent canonical reads did not retain equal ordered content.");
    }

    private static void FailedAndCancelledPreservePriorGeneration(
        ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "terminal-outcomes");
        var baselineId = Guid.NewGuid().ToString("D");
        var baselineAdapter = harness.AdmitV2(baselineId);
        var baseline = harness.RunProductionV2(baselineAdapter, baselineId);
        var baselinePaths = new SourceEpochWorkerPaths(
            harness.Paths,
            JobId(baselineId));
        RequirePublishedProductionResult(
            baseline,
            harness.Paths,
            baselinePaths,
            harness.LastLaunchDiagnostic);
        baselineAdapter.CompleteActiveFastIndex(baseline);
        var prior = harness.Publisher.ReadActive()?.Generation ??
            throw new InvalidOperationException("The v2 terminal fixture has no prior generation.");

        var failedId = Guid.NewGuid().ToString("D");
        var failedAdapter = harness.AdmitV2(failedId, prior);
        var failedHandoff = harness.WriteHandoff(
            failedId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(failedAdapter, failedId, failedHandoff);
        var failed = harness.WriteTerminal(
            failedHandoff,
            SourceEpochOutcome.Failed,
            "fixture_v2_failed",
            prior);
        failedAdapter.CompleteActiveFastIndex(failed);
        var failedAck = harness.Store.ReadAck(
            ExternalCommandSlot.Index,
            harness.Configuration);
        var failedLifecycle = harness.ReadLifecycle(failedId);

        var cancelledId = Guid.NewGuid().ToString("D");
        var cancelledAdapter = harness.AdmitV2(cancelledId, prior);
        var cancelledHandoff = harness.WriteHandoff(
            cancelledId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(cancelledAdapter, cancelledId, cancelledHandoff);
        var cancelled = harness.WriteTerminal(
            cancelledHandoff,
            SourceEpochOutcome.Cancelled,
            SourceEpochReason.Cancelled,
            prior);
        cancelledAdapter.CompleteActiveFastIndex(cancelled);
        var cancelledAck = harness.Store.ReadAck(
            ExternalCommandSlot.Index,
            harness.Configuration);
        var cancelledLifecycle = harness.ReadLifecycle(cancelledId);

        Require(failedAck?.Disposition == "failed" &&
                failedLifecycle?.TerminalState == "failed" &&
                failedLifecycle.ResultSchema ==
                    FastFullRebuildWorkerResult.MetaCoverageSchema &&
                cancelledAck?.Disposition == "cancelled" &&
                cancelledLifecycle?.TerminalState == "cancelled" &&
                cancelledLifecycle.ResultSchema ==
                    FastFullRebuildWorkerResult.MetaCoverageSchema,
            "V2 failed and cancelled terminals were normalized or lost their result-v3 identity.");
        Require(failed.ActiveGenerationBefore == prior &&
                failed.ActiveGenerationAfter == prior &&
                cancelled.ActiveGenerationBefore == prior &&
                cancelled.ActiveGenerationAfter == prior &&
                harness.Publisher.ReadActive()?.Generation == prior &&
                !Directory.Exists(new SourceEpochWorkerPaths(
                    harness.Paths, failedHandoff.JobId).CandidateRoot) &&
                !Directory.Exists(new SourceEpochWorkerPaths(
                    harness.Paths, cancelledHandoff.JobId).CandidateRoot),
            "A non-published v2 terminal changed the prior generation or left owned candidate state.");
    }

    private static void BlockedAckBindsPersistedResultV3(ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "blocked");
        var commandId = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(commandId);
        var handoff = harness.WriteHandoff(
            commandId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(adapter, commandId, handoff);
        var result = harness.WriteTerminal(
            handoff,
            SourceEpochOutcome.Blocked,
            "fixture_v2_blocked",
            activeGeneration: "");
        var resultPath = new SourceEpochWorkerPaths(harness.Paths, handoff.JobId).ResultPath;
        var resultSha256 = IndexWorkerProtocol.ComputeSha256(resultPath);

        adapter.CompleteActiveFastIndex(result);

        var ack = harness.Store.ReadAck(
            ExternalCommandSlot.Index,
            harness.Configuration);
        var lifecycle = harness.ReadLifecycle(commandId);
        var status = harness.Store.ReadStatusV3(harness.Configuration);
        Require(ack?.Command == SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity &&
                ack.Disposition == "blocked" && ack.ErrorCode == result.Reason &&
                lifecycle?.TerminalState == "blocked" &&
                lifecycle.ResultSchema == FastFullRebuildWorkerResult.MetaCoverageSchema &&
                lifecycle.ResultSha256 == resultSha256 &&
                lifecycle.SuccessfulLaunchCount == 1 &&
                status?.WorkerPhase == "blocked" &&
                !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "A persisted full_rebuild_result_v3 could not produce the strict v2 blocked acknowledgement.");
    }

    private static void RestartRecoveryIsSingleLaunch(ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "restart");
        var commandId = Guid.NewGuid().ToString("D");
        var first = harness.AdmitV2(commandId);
        var handoff = harness.WriteHandoff(
            commandId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(first, commandId, handoff);
        var result = harness.WriteTerminal(
            handoff,
            SourceEpochOutcome.Failed,
            "fixture_v2_recovered_failure",
            activeGeneration: "",
            recovered: true);

        var restarted = harness.CreateAdapter();
        var recovered = restarted.TryRecoverTerminalFastIndex(result);
        var recoveredAgain = restarted.TryRecoverTerminalFastIndex(result);
        var lifecycle = harness.ReadLifecycle(commandId);
        var ack = harness.Store.ReadAck(
            ExternalCommandSlot.Index,
            harness.Configuration);
        Require(recovered && !recoveredAgain && ack?.Disposition == "failed" &&
                lifecycle is
                {
                    Stage: "terminal",
                    SuccessfulLaunchCount: 1,
                    MaximumConcurrentWorkers: 1,
                    DuplicateLaunchRejected: false
                } &&
                lifecycle.ResultSchema == FastFullRebuildWorkerResult.MetaCoverageSchema &&
                !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Stable persisted v2 recovery duplicated its Worker or failed to converge exactly once.");
    }

    private static void InvalidPersistedEvidencePreservesClaim(ProjectServicePaths parent)
    {
        VerifyMissingPublishedV3DiagnosticsRejected(
            parent,
            "miss-count",
            PublishedV3MissingConflictCountIsRejected,
            ConflictedMetaSkippedCountProperty);
        VerifyMissingPublishedV3DiagnosticsRejected(
            parent,
            "miss-paths",
            PublishedV3MissingConflictPathsIsRejected,
            ConflictedMetaPathsProperty);
        VerifyMissingPublishedV3DiagnosticsRejected(
            parent,
            "miss-trunc",
            PublishedV3MissingTruncationFlagIsRejected,
            ConflictedMetaPathsTruncatedProperty);
        VerifyMissingPublishedV3DiagnosticsRejected(
            parent,
            "miss-both",
            PublishedV3MissingPathsAndTruncationAreRejected,
            ConflictedMetaPathsProperty,
            ConflictedMetaPathsTruncatedProperty);
        VerifyRecoveryRejectsSameIncompletePublishedV3Result(parent);
        VerifyChangedScalarOrNullableResultContentIsRejected(parent);
        VerifyNullAndEmptyConflictPathsAreDistinct(parent);
        VerifyChangedConflictPathListContentIsRejected(parent);
        MissingResultPreservesClaim(parent);
        MalformedResultPreservesClaim(parent);
        MismatchedDigestPreservesClaim(parent);
    }

    private static void VerifyMissingPublishedV3DiagnosticsRejected(
        ProjectServicePaths parent,
        string harnessName,
        string subcase,
        params string[] omittedProperties)
    {
        using var harness = new ActivationHarness(parent, harnessName);
        var commandId = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(commandId);
        var handoff = harness.WriteHandoff(
            commandId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(adapter, commandId, handoff);
        var valid = harness.WritePublishedTerminal(
            handoff,
            conflictedMetaSkippedCount: 0,
            conflictedMetaPaths: Array.Empty<string>(),
            conflictedMetaPathsTruncated: false);
        harness.RemoveResultProperties(handoff.JobId, omittedProperties);
        var resultPath = new SourceEpochWorkerPaths(harness.Paths, handoff.JobId).ResultPath;
        var exception = RequireThrows<ProjectServiceContractException>(
            () => _ = IndexWorkerProtocol.ReadFastResult(
                harness.Paths,
                resultPath,
                handoff),
            subcase + ": an incomplete published v3 durable result was accepted.");
        var lifecycle = harness.ReadLifecycle(commandId);
        var snapshot = adapter.Snapshot();
        Require(valid.ConflictedMetaSkippedCount == 0 &&
                valid.ConflictedMetaPaths is { Count: 0 } &&
                valid.ConflictedMetaPathsTruncated == false &&
                exception.Code == "fast_full_rebuild_result_invalid" &&
                harness.Store.ReadAck(
                    ExternalCommandSlot.Index,
                    harness.Configuration) == null &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
                harness.Publisher.ReadActive() == null &&
                snapshot.ActiveIndexCommandId == commandId &&
                snapshot.Service.ActiveWorkers == 1 &&
                lifecycle is
                {
                    Stage: "worker_launched",
                    TerminalState: "",
                    SuccessfulLaunchCount: 1,
                    MaximumConcurrentWorkers: 1,
                    DuplicateLaunchRejected: false
                },
            subcase +
            ": durable rejection did not retain the claim, launch, and inactive generation.");
    }

    private static void VerifyRecoveryRejectsSameIncompletePublishedV3Result(
        ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "recover-missing");
        var commandId = Guid.NewGuid().ToString("D");
        var first = harness.AdmitV2(commandId);
        var valid = harness.RunProductionV2(first, commandId);
        var workerPaths = new SourceEpochWorkerPaths(harness.Paths, JobId(commandId));
        RequirePublishedProductionResult(
            valid,
            harness.Paths,
            workerPaths,
            harness.LastLaunchDiagnostic);
        Require(valid.ConflictedMetaSkippedCount == 0 &&
                valid.ConflictedMetaPaths is { Count: 0 } &&
                valid.ConflictedMetaPathsTruncated == false,
            RecoveryRejectsSameIncompletePublishedV3Result +
            ": production did not create explicit zero diagnostics before mutation.");
        var activeBefore = harness.Publisher.ReadActive()?.Generation ??
            throw new InvalidOperationException(
                RecoveryRejectsSameIncompletePublishedV3Result +
                ": production did not publish its generation.");
        var lifecycleBefore = harness.ReadLifecycle(commandId) ??
            throw new InvalidOperationException(
                RecoveryRejectsSameIncompletePublishedV3Result +
                ": production did not retain lifecycle evidence.");
        harness.RemoveResultProperties(
            valid.JobId,
            ConflictedMetaPathsProperty,
            ConflictedMetaPathsTruncatedProperty);

        var restarted = harness.CreateAdapter(activeBefore);
        var processed = restarted.ProcessOnce();
        var snapshot = restarted.Snapshot();
        var lifecycleAfter = harness.ReadLifecycle(commandId);
        Require(!processed &&
                snapshot.WorkerPhase == "failed" &&
                snapshot.LastError.StartsWith(
                    "fast_full_rebuild_result_invalid:",
                    StringComparison.Ordinal) &&
                snapshot.ActiveIndexCommandId == null &&
                snapshot.Service.ActiveWorkers == 0 &&
                harness.Store.ReadAck(
                    ExternalCommandSlot.Index,
                    harness.Configuration) == null &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
                harness.Publisher.ReadActive()?.Generation == activeBefore &&
                activeBefore == valid.Generation &&
                lifecycleAfter == lifecycleBefore &&
                lifecycleAfter is
                {
                    Stage: "worker_launched",
                    TerminalState: "",
                    SuccessfulLaunchCount: 1,
                    MaximumConcurrentWorkers: 1,
                    DuplicateLaunchRejected: false
                },
            RecoveryRejectsSameIncompletePublishedV3Result +
            ": restarted durable recovery did not fail closed without terminal convergence.");
    }

    private static void VerifyChangedScalarOrNullableResultContentIsRejected(
        ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "content-scalar-nullable");
        var commandId = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(commandId);
        var handoff = harness.WriteHandoff(
            commandId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(adapter, commandId, handoff);
        var persisted = harness.WriteTerminal(
            handoff,
            SourceEpochOutcome.Failed,
            "fixture_v2_content_mismatch",
            activeGeneration: "");
        var changedScalar = persisted with
        {
            PeakWorkingSetBytes = persisted.PeakWorkingSetBytes + 1
        };
        var changedNullable = persisted with
        {
            CoveragePolicyIdentity = null
        };
        Require(!IndexWorkerProtocol.FastResultContentEquals(persisted, changedScalar) &&
                !IndexWorkerProtocol.FastResultContentEquals(persisted, changedNullable),
            ChangedScalarOrNullableResultContentIsRejected +
            ": scalar or nullable content was omitted from complete comparison.");
        RequireTerminalContentMismatchPreservesClaim(
            harness,
            adapter,
            changedScalar,
            ChangedScalarOrNullableResultContentIsRejected + ":scalar");
        RequireTerminalContentMismatchPreservesClaim(
            harness,
            adapter,
            changedNullable,
            ChangedScalarOrNullableResultContentIsRejected + ":nullable");
    }

    private static void VerifyNullAndEmptyConflictPathsAreDistinct(
        ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "content-null-empty");
        var commandId = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(commandId);
        var handoff = harness.WriteHandoff(
            commandId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(adapter, commandId, handoff);
        var persisted = harness.WriteTerminal(
            handoff,
            SourceEpochOutcome.Failed,
            "fixture_v2_null_empty_mismatch",
            activeGeneration: "");
        var changed = persisted with
        {
            ConflictedMetaPaths = Array.Empty<string>()
        };
        Require(persisted.ConflictedMetaPaths == null &&
                changed.ConflictedMetaPaths is { Count: 0 } &&
                !IndexWorkerProtocol.FastResultContentEquals(persisted, changed),
            NullAndEmptyConflictPathsAreDistinct +
            ": null and empty conflict-path content compared as equal.");
        RequireTerminalContentMismatchPreservesClaim(
            harness,
            adapter,
            changed,
            NullAndEmptyConflictPathsAreDistinct);
    }

    private static void VerifyChangedConflictPathListContentIsRejected(
        ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "content-list-mismatch");
        var commandId = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(commandId);
        var handoff = harness.WriteHandoff(
            commandId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(adapter, commandId, handoff);
        var baseline = harness.WritePublishedTerminal(
            handoff,
            conflictedMetaSkippedCount: 3,
            conflictedMetaPaths: new[] { "Assets/A.cs", "Assets/B.cs" },
            conflictedMetaPathsTruncated: true);
        var changedElement = baseline with
        {
            ConflictedMetaPaths = new[] { "Assets/A.cs", "Assets/C.cs" }
        };
        changedElement.Validate(handoff);
        Require(!IndexWorkerProtocol.FastResultContentEquals(baseline, changedElement),
            ChangedConflictPathElementIsRejected +
            ": a changed ordered conflict-path element compared as equal.");
        RequireTerminalContentMismatchPreservesClaim(
            harness,
            adapter,
            changedElement,
            ChangedConflictPathElementIsRejected);

        var changedOrder = baseline with
        {
            ConflictedMetaPaths = new[] { "Assets/B.cs", "Assets/A.cs" }
        };
        var changedOrderValidation = RequireThrows<ProjectServiceContractException>(
            () => changedOrder.Validate(handoff),
            ChangedConflictPathOrderIsRejected +
            ": an unsorted conflict-path list was accepted as canonical.");
        Require(changedOrderValidation.Code == "meta_coverage_diagnostics_invalid",
            ChangedConflictPathOrderIsRejected +
            ": an unsorted conflict-path list returned the wrong rejection code.");
        Require(!IndexWorkerProtocol.FastResultContentEquals(baseline, changedOrder),
            ChangedConflictPathOrderIsRejected +
            ": reordered conflict-path content compared as equal.");
        RequireTerminalContentMismatchPreservesClaim(
            harness,
            adapter,
            changedOrder,
            ChangedConflictPathOrderIsRejected);

        var changedCardinality = baseline with
        {
            ConflictedMetaPaths = new[] { "Assets/A.cs" }
        };
        changedCardinality.Validate(handoff);
        Require(!IndexWorkerProtocol.FastResultContentEquals(baseline, changedCardinality),
            ChangedConflictPathCardinalityIsRejected +
            ": changed conflict-path cardinality compared as equal.");
        RequireTerminalContentMismatchPreservesClaim(
            harness,
            adapter,
            changedCardinality,
            ChangedConflictPathCardinalityIsRejected);
    }

    private static void RequireTerminalContentMismatchPreservesClaim(
        ActivationHarness harness,
        ExternalProjectServiceAdapter adapter,
        FastFullRebuildWorkerResult changed,
        string subcase)
    {
        var exception = RequireThrows<ProjectServiceContractException>(
            () => adapter.CompleteActiveFastIndex(changed),
            subcase + ": changed terminal content was accepted.");
        Require(exception.Code == "external_index_recovery_identity_mismatch" &&
                harness.Store.ReadAck(
                    ExternalCommandSlot.Index,
                    harness.Configuration) == null &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
                harness.Publisher.ReadActive() == null,
            subcase +
            ": adapter rejection did not preserve the claim without a success ack.");
    }

    private static void MissingResultPreservesClaim(ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "missing-result");
        var commandId = Guid.NewGuid().ToString("D");
        var first = harness.AdmitV2(commandId);
        var handoff = harness.WriteHandoff(
            commandId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(first, commandId, handoff);

        var restarted = harness.CreateAdapter();
        Require(!restarted.ProcessOnce() &&
                harness.Store.ReadAck(
                    ExternalCommandSlot.Index,
                    harness.Configuration) == null &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
                harness.Publisher.ReadActive() == null,
            "A missing v2 result created an acknowledgement, retired its claim, or changed active state.");
    }

    private static void MalformedResultPreservesClaim(ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "malformed-result");
        var commandId = Guid.NewGuid().ToString("D");
        var first = harness.AdmitV2(commandId);
        var handoff = harness.WriteHandoff(
            commandId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(first, commandId, handoff);
        harness.WriteRawResult(handoff.JobId, "{}\n");

        var restarted = harness.CreateAdapter();
        Require(!restarted.ProcessOnce() &&
                harness.Store.ReadAck(
                    ExternalCommandSlot.Index,
                    harness.Configuration) == null &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Malformed v2 terminal evidence created an acknowledgement or retired its claim.");
    }

    private static void MismatchedDigestPreservesClaim(ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "digest-mismatch");
        var commandId = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(commandId);
        var handoff = harness.WriteHandoff(
            commandId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(adapter, commandId, handoff);
        var result = harness.WriteTerminal(
            handoff,
            SourceEpochOutcome.Failed,
            "fixture_v2_digest_mismatch",
            activeGeneration: "");
        harness.ReplaceResultDigest(handoff.JobId, result.HandoffSha256, new string('0', 64));

        var exception = RequireThrows<ProjectServiceContractException>(
            () => adapter.CompleteActiveFastIndex(result),
            "A mismatched v2 result digest was accepted.");
        Require(exception.Code == "external_index_recovery_identity_mismatch" &&
                harness.Store.ReadAck(
                    ExternalCommandSlot.Index,
                    harness.Configuration) == null &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
                harness.Publisher.ReadActive() == null,
            "Mismatched v2 evidence did not fail closed with its recoverable claim intact.");
    }

    private static void LegacyAliasesRemainStrictAndMixedPairsFailClosed(
        ProjectServicePaths parent)
    {
        ExerciseLegacyAlias(
            parent,
            "legacy-fast",
            SourceEpochWorkerFastHandoff.ExpectedCommandIdentity,
            coveragePolicyIdentity: null,
            FastFullRebuildWorkerResult.ExpectedSchema);
        ExerciseLegacyAlias(
            parent,
            "legacy-canonical",
            SourceEpochWorkerFastHandoff.CanonicalCommandIdentity,
            SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity,
            FastFullRebuildWorkerResult.ScopedSchema);
        MixedCommandAndPolicyFailClosed(parent);
        MixedTerminalSchemaFailsClosed(parent);
        UnknownCommandFailsClosed(parent);
    }

    private static void ExerciseLegacyAlias(
        ProjectServicePaths parent,
        string name,
        string commandIdentity,
        string? coveragePolicyIdentity,
        string expectedResultSchema)
    {
        using var harness = new ActivationHarness(parent, name);
        var commandId = Guid.NewGuid().ToString("D");
        var adapter = harness.Admit(commandIdentity, commandId);
        var handoff = harness.WriteHandoff(
            commandId,
            commandIdentity,
            coveragePolicyIdentity);
        harness.RecordLaunch(adapter, commandId, handoff);
        var result = harness.WriteTerminal(
            handoff,
            SourceEpochOutcome.Failed,
            "fixture_legacy_failure",
            activeGeneration: "");
        adapter.CompleteActiveFastIndex(result);
        var lifecycle = harness.ReadLifecycle(commandId);
        var ack = harness.Store.ReadAck(
            ExternalCommandSlot.Index,
            harness.Configuration);
        Require(result.Schema == expectedResultSchema &&
                lifecycle?.ResultSchema == expectedResultSchema &&
                ack?.Command == commandIdentity && ack.Disposition == "failed",
            "A historical Full Rebuild alias changed its command, policy, or result schema meaning.");
    }

    private static void MixedCommandAndPolicyFailClosed(ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "mixed-command");
        var commandId = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(commandId);
        var legacy = harness.WriteHandoff(
            commandId,
            SourceEpochWorkerFastHandoff.CanonicalCommandIdentity,
            SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity);
        harness.RecordLaunch(adapter, commandId, legacy);
        var result = harness.WriteTerminal(
            legacy,
            SourceEpochOutcome.Failed,
            "fixture_mixed_command",
            activeGeneration: "");
        var exception = RequireThrows<ProjectServiceContractException>(
            () => adapter.CompleteActiveFastIndex(result),
            "A full_rebuild_v2 claim accepted a v1 handoff/result pair.");
        Require(exception.Code == "external_index_recovery_identity_mismatch" &&
                harness.Store.ReadAck(
                    ExternalCommandSlot.Index,
                    harness.Configuration) == null &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "A mixed command/policy pair did not preserve the recoverable claim.");
    }

    private static void MixedTerminalSchemaFailsClosed(ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "mixed-schema");
        var commandId = Guid.NewGuid().ToString("D");
        var adapter = harness.AdmitV2(commandId);
        var handoff = harness.WriteHandoff(
            commandId,
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        harness.RecordLaunch(adapter, commandId, handoff);
        var result = harness.WriteTerminal(
            handoff,
            SourceEpochOutcome.Failed,
            "fixture_mixed_schema",
            activeGeneration: "");
        harness.ReplaceResultSchema(
            handoff.JobId,
            FastFullRebuildWorkerResult.MetaCoverageSchema,
            FastFullRebuildWorkerResult.ScopedSchema);
        var exception = RequireThrows<ProjectServiceContractException>(
            () => adapter.CompleteActiveFastIndex(result),
            "A v2 handoff accepted the historical result schema.");
        Require(exception.Code == "fast_full_rebuild_result_invalid" &&
                harness.Store.ReadAck(
                    ExternalCommandSlot.Index,
                    harness.Configuration) == null &&
                File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "A mixed v2/result-v2 pair did not fail closed.");
    }

    private static void UnknownCommandFailsClosed(ProjectServicePaths parent)
    {
        using var harness = new ActivationHarness(parent, "unknown-command");
        harness.WriteCommand("full_rebuild_v3", Guid.NewGuid().ToString("D"));
        var adapter = harness.CreateAdapter();
        Require(!adapter.ProcessOnce() &&
                File.Exists(harness.Store.Paths.GetRequestPath(ExternalCommandSlot.Index)) &&
                harness.Store.ReadAck(
                    ExternalCommandSlot.Index,
                    harness.Configuration) == null,
            "An unknown Full Rebuild command was claimed or acknowledged.");
    }

    private static string JobId(string commandId) =>
        "job-" + Guid.Parse(commandId).ToString("N");

    private static void RequirePublishedProductionResult(
        FastFullRebuildWorkerResult result,
        ProjectServicePaths paths,
        SourceEpochWorkerPaths workerPaths,
        FastFullRebuildLaunchDiagnostic? launchDiagnostic)
    {
        Require(
            result.Published && result.Outcome == SourceEpochOutcome.Converged,
            "The production v2 Worker did not return a published, converged result; " +
            DescribeProductionTerminal(result, paths, workerPaths, launchDiagnostic));
    }

    private static string DescribeProductionTerminal(
        FastFullRebuildWorkerResult result,
        ProjectServicePaths paths,
        SourceEpochWorkerPaths workerPaths,
        FastFullRebuildLaunchDiagnostic? launchDiagnostic)
    {
        var receiptExists = File.Exists(workerPaths.ReceiptPath);
        var receiptLength = 0L;
        if (receiptExists)
        {
            try
            {
                receiptLength = new FileInfo(workerPaths.ReceiptPath).Length;
            }
            catch (Exception)
            {
                receiptLength = -1;
            }
        }
        var description = $"worker[published={result.Published},outcome={result.Outcome}," +
            $"reason={BoundedDiagnostic(result.Reason, paths)}," +
            $"recovered={result.Recovered}];" +
            $"receipt[exists={receiptExists},length={receiptLength}]";
        return launchDiagnostic == null
            ? description
            : description + ";" + DescribeLaunchDiagnostic(launchDiagnostic);
    }

    private static string DescribeLaunchDiagnostic(
        FastFullRebuildLaunchDiagnostic diagnostic)
    {
        var nativeErrorCode = diagnostic.NativeErrorCode?.ToString() ?? "none";
        return $"launch[phase={diagnostic.Phase}," +
            $"operation={diagnostic.Operation},path={diagnostic.OwnedRelativePath}," +
            $"exception_type={diagnostic.ExceptionType}," +
            $"exception_chain={diagnostic.ExceptionChain},stack={diagnostic.Stack}," +
            $"native_error_code={nativeErrorCode},hresult={diagnostic.HResult}," +
            $"working_directory_chars={diagnostic.WorkingDirectoryCharacterCount}," +
            $"assembly_path_chars={diagnostic.AssemblyPathCharacterCount}," +
            $"host_path_chars={diagnostic.HostPathCharacterCount}," +
            $"handoff_path_chars={diagnostic.HandoffPathCharacterCount}]";
    }

    private static string BoundedDiagnostic(string value, ProjectServicePaths paths)
    {
        const int maximumCharacters = 256;
        var sanitized = value
            .Replace(paths.ProjectRoot, "<project>", StringComparison.OrdinalIgnoreCase)
            .ReplaceLineEndings(" ");
        var builder = new StringBuilder(Math.Min(sanitized.Length, maximumCharacters));
        foreach (var character in sanitized)
        {
            if (builder.Length == maximumCharacters)
            {
                break;
            }
            builder.Append(char.IsControl(character) ? ' ' : character);
        }
        return builder.ToString();
    }

    private static ContractFixtureResult RunOne(string name, Action action)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            action();
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                true,
                stopwatch.ElapsedTicks * 1_000_000L / Stopwatch.Frequency,
                null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                stopwatch.ElapsedTicks * 1_000_000L / Stopwatch.Frequency,
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static T RequireThrows<T>(Action action, string message)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T exception)
        {
            return exception;
        }
        throw new InvalidOperationException(message);
    }

    internal sealed class ActivationHarness : IDisposable
    {
        private const string FixtureCasePrefix = "v2-";
        private const string LegacyFixtureCasePrefix = "full-rebuild-v2-activation-";
        private const string LongestLogicalCaseName = "terminal-outcomes";
        private const int WindowsWorkingDirectoryCharacterBudget = 240;

        private readonly ProjectServicePaths parent;
        private readonly string caseRoot;
        private readonly string ownerMarkerPath;
        private readonly string ownerToken;
        private bool ownsCaseRoot;

        public ActivationHarness(
            ProjectServicePaths parent,
            string name,
            Action<string>? initializeProjectBinding = null)
        {
            ArgumentNullException.ThrowIfNull(parent);
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                name.Contains(Path.DirectorySeparatorChar) ||
                name.Contains(Path.AltDirectorySeparatorChar))
            {
                throw new InvalidOperationException(
                    "The activation fixture logical case name is invalid.");
            }

            this.parent = parent;
            AssertGeneratedLayoutCapacity(parent);
            caseRoot = ResolveCaseRoot(parent, name);
            ProjectRoot = Path.Combine(caseRoot, "Project");
            ownerMarkerPath = Path.Combine(caseRoot, ".owner");
            ownerToken = Guid.NewGuid().ToString("N");
            parent.AssertOwned(caseRoot);
            parent.AssertOwned(ProjectRoot);
            parent.AssertOwned(ownerMarkerPath);
            if (Directory.Exists(caseRoot) || File.Exists(caseRoot))
            {
                throw new InvalidOperationException(
                    "The activation fixture case root already exists.");
            }

            Directory.CreateDirectory(caseRoot);
            ownsCaseRoot = true;
            try
            {
                parent.AssertOwned(caseRoot);
                using (var marker = new FileStream(
                    ownerMarkerPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None))
                using (var writer = new StreamWriter(
                    marker,
                    new UTF8Encoding(false, true),
                    bufferSize: 1024,
                    leaveOpen: false))
                {
                    writer.Write(ownerToken);
                }

                if (Directory.Exists(ProjectRoot) || File.Exists(ProjectRoot))
                {
                    throw new InvalidOperationException(
                        "The activation fixture project root already exists.");
                }

                Directory.CreateDirectory(ProjectRoot);
                parent.AssertOwned(ProjectRoot);
                foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
                {
                    Directory.CreateDirectory(Path.Combine(ProjectRoot, directory));
                }
                Paths = new ProjectServicePaths(ProjectRoot, "task067-" + name);
                Store = new ExternalControlStore(Paths);
                if (initializeProjectBinding == null)
                {
                    var projectId = Guid.NewGuid().ToString("D");
                    var settingsPath = Path.Combine(
                        ProjectRoot,
                        "ProjectSettings",
                        "UnityResDBSettings.json");
                    File.WriteAllBytes(
                        settingsPath,
                        UnityResDBProjectBindingSettings.CreateDefaultAdoptionBytes(projectId));
                    var settings = UnityResDBProjectBindingSettings.Load(ProjectRoot);
                    var configuration = new ExternalProjectConfiguration(
                        ExternalControlProtocol.ConfigurationSchema,
                        settings.Excludes,
                        ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow),
                        settings.InstanceId,
                        ExternalControlProtocol.LimitsProfile,
                        ExternalControlProtocol.PackageVersion,
                        settings.ProjectId,
                        ExternalControlProtocol.RequiredProviders,
                        settings.Roots,
                        "2022.3.47f1",
                        CaptureEnabled: true,
                        InstanceRuleVersion: ExternalControlProtocol.InstanceRuleVersion,
                        SettingsHash: settings.SettingsHash);
                    ExternalControlProtocol.WriteCanonical(
                        Store.Paths,
                        Store.Paths.ConfigurationPath,
                        configuration,
                        replace: false);
                }
                else
                {
                    initializeProjectBinding(ProjectRoot);
                }
                Configuration = Store.ReadConfiguration();
                Publisher = new Aggregator.ImmutableGenerationPublisher(
                    Paths.RunRoot,
                    Paths.PublicationRoot);
                AddIdentityOnly("Assets/Baseline.cs");
            }
            catch
            {
                CleanupOwnedCaseRoot();
                throw;
            }
        }

        public string ProjectRoot { get; }

        public ProjectServicePaths Paths { get; }

        public ExternalControlStore Store { get; }

        public ExternalProjectConfiguration Configuration { get; }

        public Aggregator.ImmutableGenerationPublisher Publisher { get; }

        public FastFullRebuildLaunchDiagnostic? LastLaunchDiagnostic { get; private set; }

        public void AddDuplicateEvidenceProjectionInput()
        {
            const string sourceGuid = "68000000000000000000000000000068";
            const string targetGuid = "68000000000000000000000000000069";
            AddGeneratedAsset(
                "Assets/DiagnosticsTarget.cs",
                targetGuid,
                "// generated TASK-068 counter projection target\n",
                "MonoImporter");
            AddGeneratedAsset(
                "Assets/DiagnosticsDuplicate.prefab",
                sourceGuid,
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!114 &1\nMonoBehaviour:\n" +
                "  m_First: {fileID: 11500000, guid: " + targetGuid + ", type: 3}\n" +
                "  m_Second: {fileID: 11500000, guid: " + targetGuid + ", type: 3}\n",
                "NativeFormatImporter");
        }

        public ExternalProjectServiceAdapter CreateAdapter(string? activeGeneration = null) =>
            new(Store, activeGeneration);

        public ExternalProjectServiceAdapter AdmitV2(
            string commandId,
            string? activeGeneration = null) =>
            Admit(
                SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
                commandId,
                activeGeneration);

        public ExternalProjectServiceAdapter Admit(
            string commandIdentity,
            string commandId,
            string? activeGeneration = null)
        {
            WriteCommand(commandIdentity, commandId);
            var adapter = CreateAdapter(activeGeneration);
            Require(adapter.ProcessOnce(), "The external Full Rebuild command was not admitted.");
            var snapshot = adapter.Snapshot();
            Require(snapshot.ActiveIndexCommandId == commandId &&
                    snapshot.ActiveIndexCommand == commandIdentity &&
                    snapshot.Service.ActiveWorkers == 1,
                "The canonical external adapter did not own the admitted Full Rebuild.");
            return adapter;
        }

        public void WriteCommand(string commandIdentity, string commandId)
        {
            var command = new ExternalEditorCommand(
                ExternalControlProtocol.CommandAuthority,
                commandIdentity,
                commandId,
                ExternalControlProtocol.CommandSchema,
                Configuration.ConfigurationHash,
                ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow),
                Configuration.InstanceId,
                Configuration.PackageVersion,
                Configuration.ProjectId,
                750_000);
            ExternalControlProtocol.WriteCanonical(
                Store.Paths,
                Store.Paths.GetRequestPath(ExternalCommandSlot.Index),
                command,
                replace: false);
        }

        public FastFullRebuildWorkerResult RunProductionV2(
            ExternalProjectServiceAdapter adapter,
            string commandId)
        {
            LastLaunchDiagnostic = null;
            return ProductionFastFullRebuildJob.RunAsync(
                    Paths,
                    Configuration,
                    commandId,
                    typeof(ProjectServiceRuntime).Assembly.Location,
                    CancellationToken.None,
                    observation => adapter.RecordWorkerLaunched(commandId, observation),
                    () => adapter.RecordDuplicateWorkerLaunchRejected(commandId),
                    adapter.GetActiveJobTiming(commandId),
                    deferLargeYaml: true,
                    requireCompleteCandidate: true,
                    commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
                    coveragePolicyIdentity:
                        SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity,
                    launchDiagnosticSink:
                        diagnostic => LastLaunchDiagnostic = diagnostic)
                .GetAwaiter()
                .GetResult();
        }

        public SourceEpochWorkerFastHandoff WriteHandoff(
            string commandId,
            string commandIdentity,
            string? coveragePolicyIdentity,
            ProductionExecutionProfileSnapshot? memoryProfile = null,
            IWorkerMemoryProbe? launchMemoryProbe = null,
            FullRebuildRunBudget? runBudget = null)
        {
            var jobId = JobId(commandId);
            var profile = memoryProfile ?? ProductionIndexJob.ObserveExecutionProfile(Paths);
            var roots = ProductionSourceRootResolver.Resolve(ProjectRoot, Configuration);
            var fenceSha256 = coveragePolicyIdentity ==
                SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity
                    ? new FullRebuildImportQueueV2(Paths, Configuration)
                        .EstablishFence(jobId).Sha256
                    : null;
            var handoff = SourceEpochWorkerFastHandoff.Create(
                Paths,
                jobId,
                Guid.NewGuid().ToString("D"),
                Guid.NewGuid().ToString("D"),
                Configuration.ProjectId,
                Configuration.ConfigurationHash,
                roots.Select(value => value.Binding).ToArray(),
                Configuration.Excludes,
                OperatingSystem.IsWindows()
                    ? SourceEpochPathComparison.OrdinalIgnoreCase
                    : SourceEpochPathComparison.Ordinal,
                new IndexWorkerAttemptSettingsStore(Paths)
                    .LoadOrDefault(Configuration.ProjectId),
                profile,
                quietWindowMilliseconds: 250,
                roundDeadlineMilliseconds: Math.Min(
                    600_000,
                    profile.Limits.MaximumElapsedMilliseconds),
                requireCompleteCandidate: true,
                deferLargeYaml: coveragePolicyIdentity != null,
                commandIdentity: commandIdentity,
                coveragePolicyIdentity: coveragePolicyIdentity,
                importQueueFenceSha256: fenceSha256,
                runBudget: runBudget,
                launchMemoryProbe: launchMemoryProbe);
            var workerPaths = new SourceEpochWorkerPaths(Paths, handoff.JobId);
            IndexWorkerProtocol.WriteFastHandoff(Paths, workerPaths.HandoffPath, handoff);
            return handoff;
        }

        public void RecordLaunch(
            ExternalProjectServiceAdapter adapter,
            string commandId,
            SourceEpochWorkerFastHandoff handoff)
        {
            using var process = Process.GetCurrentProcess();
            adapter.RecordWorkerLaunched(
                commandId,
                new IndexWorkerLaunchObservation(
                    handoff.WorkerLaunchId,
                    process.Id,
                    process.StartTime.ToUniversalTime().Ticks));
        }

        public FastFullRebuildWorkerResult WriteTerminal(
            SourceEpochWorkerFastHandoff handoff,
            string outcome,
            string reason,
            string activeGeneration,
            bool recovered = false)
        {
            var workerPaths = new SourceEpochWorkerPaths(Paths, handoff.JobId);
            var result = new FastFullRebuildWorkerResult(
                FastFullRebuildWorkerResult.SchemaFor(handoff),
                handoff.CommandIdentity,
                handoff.ProfileIdentity,
                handoff.ResultIdentity,
                handoff.JobId,
                handoff.WorkerLaunchId,
                handoff.Generation,
                outcome,
                reason,
                Published: false,
                Recovered: recovered,
                activeGeneration,
                activeGeneration,
                "",
                IndexWorkerProtocol.ComputeSha256(workerPaths.HandoffPath),
                "",
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                handoff.CoveragePolicyIdentity);
            IndexWorkerProtocol.WriteFastResult(
                Paths,
                workerPaths.ResultPath,
                result,
                handoff);
            return result;
        }

        public FastFullRebuildWorkerResult WritePublishedTerminal(
            SourceEpochWorkerFastHandoff handoff,
            int conflictedMetaSkippedCount,
            IReadOnlyList<string> conflictedMetaPaths,
            bool conflictedMetaPathsTruncated)
        {
            var workerPaths = new SourceEpochWorkerPaths(Paths, handoff.JobId);
            var result = new FastFullRebuildWorkerResult(
                Schema: FastFullRebuildWorkerResult.SchemaFor(handoff),
                CommandIdentity: handoff.CommandIdentity,
                ProfileIdentity: handoff.ProfileIdentity,
                ResultIdentity: handoff.ResultIdentity,
                JobId: handoff.JobId,
                WorkerLaunchId: handoff.WorkerLaunchId,
                Generation: handoff.Generation,
                Outcome: SourceEpochOutcome.Converged,
                Reason: SourceEpochReason.None,
                Published: true,
                Recovered: false,
                ActiveGenerationBefore: "",
                ActiveGenerationAfter: handoff.Generation,
                CandidateStatus: "valid_complete",
                HandoffSha256: IndexWorkerProtocol.ComputeSha256(workerPaths.HandoffPath),
                ReceiptSha256: new string('1', 64),
                ProcessedRecords: 1,
                TotalRecords: 1,
                IdentityCount: 1,
                FactCount: 0,
                DatabaseBytes: 1,
                ElapsedMilliseconds: 1,
                PeakWorkingSetBytes: 1,
                CoveragePolicyIdentity: handoff.CoveragePolicyIdentity,
                ConflictedMetaSkippedCount: conflictedMetaSkippedCount,
                ConflictedMetaPaths: conflictedMetaPaths,
                ConflictedMetaPathsTruncated: conflictedMetaPathsTruncated);
            IndexWorkerProtocol.WriteFastResult(
                Paths,
                workerPaths.ResultPath,
                result,
                handoff);
            return result;
        }

        public IndexLifecycleReceipt? ReadLifecycle(string commandId) =>
            new IndexLifecycleReceiptStore(Paths, JobId(commandId)).Read(Configuration);

        public void WriteRawResult(string jobId, string content)
        {
            var path = new SourceEpochWorkerPaths(Paths, jobId).ResultPath;
            Paths.AssertOwned(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content, new UTF8Encoding(false, true));
        }

        public void RemoveResultProperties(string jobId, params string[] propertyNames)
        {
            ArgumentNullException.ThrowIfNull(propertyNames);
            var uniqueNames = propertyNames.Distinct(StringComparer.Ordinal).ToArray();
            Require(uniqueNames.Length > 0 && uniqueNames.Length == propertyNames.Length,
                "Result mutation requires one or more unique property names.");
            foreach (var propertyName in uniqueNames)
            {
                Require(propertyName is ConflictedMetaSkippedCountProperty or
                        ConflictedMetaPathsProperty or
                        ConflictedMetaPathsTruncatedProperty,
                    "Result mutation attempted to remove an unowned property.");
            }

            var path = new SourceEpochWorkerPaths(Paths, jobId).ResultPath;
            Paths.AssertOwned(path);
            var document = JsonNode.Parse(File.ReadAllText(path, Encoding.UTF8)) as JsonObject ??
                throw new InvalidOperationException(
                    "The canonical result was not a JSON object before mutation.");
            var originalCount = document.Count;
            foreach (var propertyName in uniqueNames)
            {
                Require(document.Remove(propertyName),
                    "The canonical result did not contain the selected diagnostic property.");
            }
            Require(document.Count == originalCount - uniqueNames.Length,
                "Result mutation changed an unexpected number of JSON members.");
            File.WriteAllText(
                path,
                document.ToJsonString() + "\n",
                new UTF8Encoding(false, true));
        }

        public void ReplaceResultDigest(string jobId, string expected, string replacement) =>
            ReplaceResultText(jobId, expected, replacement);

        public void ReplaceResultSchema(string jobId, string expected, string replacement) =>
            ReplaceResultText(jobId, expected, replacement);

        public void Dispose()
        {
            CleanupOwnedCaseRoot();
        }

        private static string ResolveCaseRoot(ProjectServicePaths parent, string name) =>
            Path.GetFullPath(Path.Combine(parent.PocRoot, FixtureCasePrefix + name));

        private static void AssertGeneratedLayoutCapacity(ProjectServicePaths parent)
        {
            if (!OperatingSystem.IsWindows())
            {
                return;
            }

            var legacyProjectRoot = Path.GetFullPath(Path.Combine(
                parent.RunRoot,
                "cases",
                LegacyFixtureCasePrefix + LongestLogicalCaseName,
                "Project"));
            var flattenedProjectRoot = Path.Combine(
                ResolveCaseRoot(parent, LongestLogicalCaseName),
                "Project");
            if (flattenedProjectRoot.Length > WindowsWorkingDirectoryCharacterBudget)
            {
                throw new InvalidOperationException(
                    "The configured owned validation root cannot accommodate the " +
                    "activation fixture layout; " +
                    "layout=poc_root/v2-<logical-case>/Project," +
                    $"old_chars={legacyProjectRoot.Length}," +
                    $"new_chars={flattenedProjectRoot.Length}," +
                    $"budget_chars={WindowsWorkingDirectoryCharacterBudget}.");
            }
        }

        private void CleanupOwnedCaseRoot()
        {
            if (!ownsCaseRoot)
            {
                return;
            }

            parent.AssertOwned(caseRoot);
            parent.AssertOwned(ProjectRoot);
            parent.AssertOwned(ownerMarkerPath);
            if (!Directory.Exists(caseRoot))
            {
                if (File.Exists(caseRoot))
                {
                    throw new InvalidOperationException(
                        "The owned activation fixture case root was replaced by a file.");
                }

                ownsCaseRoot = false;
                return;
            }

            if (!File.Exists(ownerMarkerPath) ||
                !string.Equals(
                    File.ReadAllText(ownerMarkerPath, Encoding.UTF8),
                    ownerToken,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "The activation fixture ownership marker changed before cleanup.");
            }

            Directory.Delete(caseRoot, recursive: true);
            ownsCaseRoot = false;
        }

        private void AddIdentityOnly(string logicalPath)
        {
            const string prefix = "Assets/";
            Require(logicalPath.StartsWith(prefix, StringComparison.Ordinal),
                "Generated activation input escaped Assets.");
            var sourcePath = Path.GetFullPath(Path.Combine(
                ProjectRoot,
                "Assets",
                logicalPath[prefix.Length..].Replace('/', Path.DirectorySeparatorChar)));
            Require(sourcePath.StartsWith(
                    Path.Combine(ProjectRoot, "Assets") + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase),
                "Generated activation input escaped its project.");
            Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
            File.WriteAllText(
                sourcePath,
                "// generated TASK-067 activation input\n",
                new UTF8Encoding(false, true));
            File.WriteAllText(
                sourcePath + ".meta",
                "fileFormatVersion: 2\nguid: " + Guid.NewGuid().ToString("N") +
                "\nMonoImporter:\n  externalObjects: {}\n",
                new UTF8Encoding(false, true));
        }

        private void AddGeneratedAsset(
            string logicalPath,
            string guid,
            string content,
            string importer)
        {
            const string prefix = "Assets/";
            Require(logicalPath.StartsWith(prefix, StringComparison.Ordinal),
                "Generated activation input escaped Assets.");
            Require(guid.Length == 32 && guid.All(character =>
                    character is >= '0' and <= '9' or >= 'a' and <= 'f'),
                "Generated activation input GUID is invalid.");
            var sourcePath = Path.GetFullPath(Path.Combine(
                ProjectRoot,
                "Assets",
                logicalPath[prefix.Length..].Replace('/', Path.DirectorySeparatorChar)));
            Require(sourcePath.StartsWith(
                    Path.Combine(ProjectRoot, "Assets") + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase),
                "Generated activation input escaped its project.");
            Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
            File.WriteAllText(sourcePath, content, new UTF8Encoding(false, true));
            File.WriteAllText(
                sourcePath + ".meta",
                "fileFormatVersion: 2\nguid: " + guid + "\n" + importer +
                ":\n  externalObjects: {}\n",
                new UTF8Encoding(false, true));
        }

        private void ReplaceResultText(string jobId, string expected, string replacement)
        {
            var path = new SourceEpochWorkerPaths(Paths, jobId).ResultPath;
            var original = File.ReadAllText(path, Encoding.UTF8);
            var changed = original.Replace(expected, replacement, StringComparison.Ordinal);
            Require(!string.Equals(original, changed, StringComparison.Ordinal),
                "The generated result did not contain the expected identity.");
            File.WriteAllText(path, changed, new UTF8Encoding(false, true));
        }
    }
}
