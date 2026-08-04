namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed partial class DocumentRangeV4CapacityAdmissionContractRunner
{
    private const string RollbackSuiteRevision =
        "unity-yaml-automatic-document-range-parallelism-v4-rollback-slice-5";
    private const string RollbackReportSchema =
        "unity-yaml-document-range-v4-rollback-contract-report-v1";
    private const string RollbackAcceptedDecision =
        "ready_for_document_range_v4_integrity_and_reduction_slice";

    public int RunRollback(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        receipts.Clear();
        outputProjectRoot = options.ProjectRoot;
        corpusRoot = options.CreateDocumentRangeV4RollbackCorpusRunRoot();
        var fixtures = RunRollbackFixtures();
        var decision = fixtures.All(value => value.Passed)
            ? RollbackAcceptedDecision
            : "stop_document_range_v4_rollback_contract_failure";
        var report = new DocumentRangeV4RollbackContractReport(
            RollbackReportSchema,
            RollbackSuiteRevision,
            DocumentRangeV4ProfileCodec.ContractIdentity,
            DocumentRangeV4ProviderCapabilityRegistry.RegistryVersion,
            options.RunId,
            started,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ??
                "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ??
                "unknown",
            decision,
            fixtures,
            receipts.ToArray(),
            "This generated-only suite validates the monotonic admission lifecycle, " +
            "structured primary and secondary failures, rollback precedence, " +
            "simulated zero-Fact commit boundaries, and terminal ownership receipts. " +
            "Parser, integrity, and reduction hooks are lifecycle probes only. The " +
            "suite does not parse source content, perform the complete integrity scan, " +
            "rebase document or line coordinates, reconcile read amplification, " +
            "perform semantic reduction, stage or publish Facts, activate a Provider " +
            "profile, call Unity or AssetDatabase, or use representative project " +
            "evidence. Generated generic inputs and reports remain below the selected " +
            "output project's Library/ResDB, and receipts contain no input path, " +
            "source content, or source/meta identity value.");
        var reportRoot = options.CreateDocumentRangeV4RollbackReportRunRoot();
        DocumentRangeV4RollbackContractReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range v4 rollback fixtures: " +
            $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine(
            $"Report JSON: " +
            $"{Path.Combine(reportRoot, "document-range-v4-rollback-report.json")}");
        Console.WriteLine(
            $"Report Markdown: " +
            $"{Path.Combine(reportRoot, "document-range-v4-rollback-report.md")}");
        return fixtures.All(value => value.Passed) ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunRollbackFixtures()
    {
        return new (string Name, Action Test)[]
        {
            ("success_commits_only_after_zero_terminal_ownership", SuccessLifecycleCommits),
            ("startup_failure_rolls_back_from_joined_state", StartupFailureRollsBack),
            ("worker_failure_preserves_first_initiating_root", WorkerFailureIsPrimary),
            ("integrity_failure_has_independent_primary_receipt", IntegrityFailureIsPrimary),
            ("caller_cancellation_has_deterministic_receipt", CancellationReceiptIsDeterministic),
            ("deadline_has_distinct_deterministic_receipt", DeadlineReceiptIsDeterministic),
            ("reduction_failure_discards_provisional_result", ReductionFailureRollsBack),
            ("rollback_failure_cannot_report_success", RollbackFailureCannotSucceed),
            ("specialized_invariant_codes_are_independently_injectable", SpecializedCodesAreLocatable),
            ("rollback_incomplete_is_secondary_to_worker_root", CleanupCannotHideWorkerRoot),
            ("impossible_lifecycle_transition_fails_closed", ImpossibleTransitionFailsClosed),
            ("repeated_clean_terminals_leave_zero_owned_state", RepeatedCleanTerminalsAreBalanced)
        }.Select(value => RunOne(value.Name, value.Test)).ToArray();
    }

    private void SuccessLifecycleCommits()
    {
        var setup = CreateSetup("rollback-success", 4);
        var receipt = Record(Execute(setup));
        RequireSuccessful(receipt, 4);
        RequireLifecycle(
            receipt,
            "created",
            "planned",
            "capacity_checked",
            "resources_reserved",
            "workers_ready",
            "start_gate_released",
            "running",
            "joined",
            "reducing",
            "committed",
            "disposed");
        Require(receipt.PrimaryFailure == null &&
            receipt.SecondaryFailures.Count == 0,
            "A successful lifecycle exposed a failure journal entry.");
        Require(receipt.Commit is
            {
                Attempted: true,
                Completed: true,
                CommittedFactCount: 0,
                ActiveGenerationPreserved: true
            },
            "The success receipt omitted its simulated zero-Fact commit boundary.");
        Require(!receipt.Rollback.Attempted &&
            string.Equals(receipt.Rollback.Result, "not_required", StringComparison.Ordinal),
            "A successful lifecycle reported rollback.");
        RequireTerminalOwnershipZero(receipt);
        RequireUnchanged(setup);
    }

    private void StartupFailureRollsBack()
    {
        var setup = CreateSetup("rollback-startup", 4);
        var receipt = Record(Execute(
            setup,
            fault: new DocumentRangeV4CapacityFaultInjection(
                DocumentRangeV4CapacityFaultPoint.WorkerReadiness,
                WorkerIndex: 1)));
        RequireStructuredFailure(
            receipt,
            DocumentRangeV4CapacityCodes.WorkerStartFailed,
            DocumentRangeV4FailureKind.Initiating);
        RequireLifecycle(
            receipt,
            "created",
            "planned",
            "capacity_checked",
            "resources_reserved",
            "joined",
            "rollback",
            "disposed");
        Require(receipt.Rollback is
            {
                Attempted: true,
                Completed: true,
                StartGateClosedBeforeRelease: true,
                AllCreatedTasksJoined: true
            },
            "The startup failure did not prove closed-gate rollback.");
        RequireTerminalCleanup(receipt);
        RequireUnchanged(setup);
    }

    private void WorkerFailureIsPrimary()
    {
        var setup = CreateSetup("rollback-worker", 4);
        var receipt = Record(Execute(
            setup,
            fault: new DocumentRangeV4CapacityFaultInjection(
                DocumentRangeV4CapacityFaultPoint.WorkerExecution,
                WorkerIndex: 1)));
        RequireStructuredFailure(
            receipt,
            DocumentRangeV4CapacityCodes.WorkerExecutionFailed,
            DocumentRangeV4FailureKind.Initiating);
        RequireRunningRollbackLifecycle(receipt, includesReducing: false);
        Require(receipt.FailedWorkerCount == 1 && receipt.Rollback.Completed,
            "The worker failure did not retain one initiating lane and clean rollback.");
        Require(receipt.SecondaryFailures.All(value =>
                value.Kind == DocumentRangeV4FailureKind.Cancellation),
            "A worker failure exposed an unexpected secondary failure kind.");
        RequireTerminalCleanup(receipt);
        RequireUnchanged(setup);
    }

    private void IntegrityFailureIsPrimary()
    {
        var setup = CreateSetup("rollback-integrity", 4);
        var receipt = Record(Execute(
            setup,
            fault: new DocumentRangeV4CapacityFaultInjection(
                DocumentRangeV4CapacityFaultPoint.IntegrityExecution)));
        RequireStructuredFailure(
            receipt,
            DocumentRangeV4CapacityCodes.IntegrityExecutionFailed,
            DocumentRangeV4FailureKind.Initiating);
        RequireRunningRollbackLifecycle(receipt, includesReducing: false);
        Require(receipt.Integrity.Failed && receipt.Rollback.Completed,
            "The integrity failure did not preserve its independent terminal receipt.");
        RequireTerminalCleanup(receipt);
        RequireUnchanged(setup);
    }

    private void CancellationReceiptIsDeterministic()
    {
        var setup = CreateSetup("rollback-cancel", 4);
        var receipt = Record(Execute(
            setup,
            fault: new DocumentRangeV4CapacityFaultInjection(
                DocumentRangeV4CapacityFaultPoint.CancellationAfterStart)));
        RequireStructuredFailure(
            receipt,
            DocumentRangeV4CapacityCodes.Cancelled,
            DocumentRangeV4FailureKind.Cancellation);
        RequireRunningRollbackLifecycle(receipt, includesReducing: false);
        Require(receipt.Rollback.CancellationSignalled && receipt.Rollback.Completed,
            "Caller cancellation did not signal and complete rollback.");
        RequireTerminalCleanup(receipt);
        RequireUnchanged(setup);
    }

    private void DeadlineReceiptIsDeterministic()
    {
        var setup = CreateSetup("rollback-deadline", 4);
        var receipt = Record(Execute(
            setup,
            fault: new DocumentRangeV4CapacityFaultInjection(
                DocumentRangeV4CapacityFaultPoint.DeadlineAfterStart)));
        RequireStructuredFailure(
            receipt,
            DocumentRangeV4CapacityCodes.FileTimeout,
            DocumentRangeV4FailureKind.Cancellation);
        RequireRunningRollbackLifecycle(receipt, includesReducing: false);
        Require(receipt.Rollback.CancellationSignalled && receipt.Rollback.Completed,
            "Deadline expiry did not signal and complete rollback.");
        RequireTerminalCleanup(receipt);
        RequireUnchanged(setup);
    }

    private void ReductionFailureRollsBack()
    {
        var setup = CreateSetup("rollback-reduction", 4);
        var receipt = Record(Execute(
            setup,
            fault: new DocumentRangeV4CapacityFaultInjection(
                DocumentRangeV4CapacityFaultPoint.Reduction)));
        RequireStructuredFailure(
            receipt,
            DocumentRangeV4CapacityCodes.ReductionFailed,
            DocumentRangeV4FailureKind.Initiating);
        RequireRunningRollbackLifecycle(receipt, includesReducing: true);
        Require(receipt.Rollback.ProvisionalReductionDiscarded &&
            receipt.Rollback.StagingDiscarded &&
            !receipt.Commit.Attempted,
            "Reduction failure did not discard provisional output before commit.");
        RequireTerminalCleanup(receipt);
        RequireUnchanged(setup);
    }

    private void RollbackFailureCannotSucceed()
    {
        var setup = CreateSetup("rollback-incomplete", 4);
        var receipt = Record(Execute(
            setup,
            fault: new DocumentRangeV4CapacityFaultInjection(
                DocumentRangeV4CapacityFaultPoint.RollbackCleanup)));
        RequireStructuredFailure(
            receipt,
            DocumentRangeV4CapacityCodes.RollbackIncomplete,
            DocumentRangeV4FailureKind.Cleanup);
        RequireRunningRollbackLifecycle(receipt, includesReducing: true);
        Require(!receipt.Success && receipt.Rollback is
            {
                Attempted: true,
                Completed: false,
                Result: "incomplete"
            },
            "An incomplete rollback reported success or completion.");
        Require(!receipt.TerminalOwnership.Balanced &&
            receipt.TerminalOwnership.OutstandingCoordinatorResources == 1 &&
            receipt.TerminalOwnership.OutstandingHandles == 0 &&
            receipt.TerminalOwnership.OutstandingTasks == 0 &&
            receipt.OutstandingGeneratedArtifactCount == 0,
            "The rollback fault did not isolate one logical ownership defect.");
        RequireUnchanged(setup);
    }

    private void SpecializedCodesAreLocatable()
    {
        var setup = CreateSetup("rollback-specialized", 4);
        foreach (var (point, code) in new[]
        {
            (
                DocumentRangeV4CapacityFaultPoint.AdmissionInvariantViolation,
                DocumentRangeV4CapacityCodes.AdmissionInvariantViolation),
            (
                DocumentRangeV4CapacityFaultPoint.StartGateViolation,
                DocumentRangeV4CapacityCodes.StartGateViolation),
            (
                DocumentRangeV4CapacityFaultPoint.PlanIdentityChanged,
                DocumentRangeV4CapacityCodes.PlanIdentityChanged)
        })
        {
            var receipt = Record(Execute(
                setup,
                fault: new DocumentRangeV4CapacityFaultInjection(point)));
            RequireStructuredFailure(
                receipt,
                code,
                DocumentRangeV4FailureKind.Initiating);
            Require(receipt.ErrorMessage?.Contains(
                    point.ToString(),
                    StringComparison.Ordinal) == true ||
                point == DocumentRangeV4CapacityFaultPoint.PlanIdentityChanged,
                $"Specialized fault {point} was not locatable.");
            Require(receipt.PlanMutationCount ==
                    (point == DocumentRangeV4CapacityFaultPoint.PlanIdentityChanged ? 1 : 0),
                $"Specialized fault {point} exposed an incorrect plan-mutation count.");
            RequireTerminalCleanup(receipt);
        }
        RequireUnchanged(setup);
    }

    private void CleanupCannotHideWorkerRoot()
    {
        var setup = CreateSetup("rollback-primary-precedence", 4);
        var receipt = Record(Execute(
            setup,
            faults: new[]
            {
                new DocumentRangeV4CapacityFaultInjection(
                    DocumentRangeV4CapacityFaultPoint.WorkerExecution,
                    WorkerIndex: 1),
                new DocumentRangeV4CapacityFaultInjection(
                    DocumentRangeV4CapacityFaultPoint.RollbackCleanup)
            }));
        RequireStructuredFailure(
            receipt,
            DocumentRangeV4CapacityCodes.WorkerExecutionFailed,
            DocumentRangeV4FailureKind.Initiating);
        Require(receipt.SecondaryFailures.Any(value =>
                string.Equals(
                    value.Code,
                    DocumentRangeV4CapacityCodes.RollbackIncomplete,
                    StringComparison.Ordinal) &&
                value.Kind == DocumentRangeV4FailureKind.Cleanup),
            "Rollback cleanup hid or omitted the earlier worker root cause.");
        Require(!receipt.Rollback.Completed &&
            !receipt.TerminalOwnership.Balanced &&
            receipt.CommittedFactCount == 0,
            "The combined failure did not remain a zero-Fact incomplete rollback.");
        RequireUnchanged(setup);
    }

    private static void ImpossibleTransitionFailsClosed()
    {
        var tracker = new DocumentRangeV4LifecycleTracker();
        tracker.Transition(DocumentRangeV4LifecycleState.Planned);
        try
        {
            tracker.Transition(DocumentRangeV4LifecycleState.ResourcesReserved);
            throw new InvalidOperationException(
                "An impossible lifecycle transition was accepted.");
        }
        catch (DocumentRangeV4CapacityException exception)
        {
            Require(
                string.Equals(
                    exception.Code,
                    DocumentRangeV4CapacityCodes.AdmissionInvariantViolation,
                    StringComparison.Ordinal),
                "An impossible transition returned the wrong invariant code.");
        }
        Require(tracker.Current == DocumentRangeV4LifecycleState.Planned &&
            tracker.Snapshot().SequenceEqual(new[] { "created", "planned" }),
            "An impossible transition mutated the lifecycle history.");
    }

    private void RepeatedCleanTerminalsAreBalanced()
    {
        var setup = CreateSetup("rollback-repeated", 4);
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var receipt = attempt switch
            {
                0 => Record(Execute(setup)),
                1 => Record(Execute(
                    setup,
                    fault: new DocumentRangeV4CapacityFaultInjection(
                        DocumentRangeV4CapacityFaultPoint.WorkerExecution,
                        WorkerIndex: 2))),
                _ => Record(Execute(
                    setup,
                    fault: new DocumentRangeV4CapacityFaultInjection(
                        DocumentRangeV4CapacityFaultPoint.Reduction)))
            };
            RequireTerminalOwnershipZero(receipt);
            RequireTerminalCleanup(receipt);
        }
        RequireUnchanged(setup);
    }

    private static void RequireStructuredFailure(
        DocumentRangeV4CapacityAdmissionReceipt receipt,
        string expectedCode,
        DocumentRangeV4FailureKind expectedKind)
    {
        RequireFailure(receipt, expectedCode);
        Require(receipt.PrimaryFailure != null &&
            string.Equals(
                receipt.PrimaryFailure.Code,
                receipt.ErrorCode,
                StringComparison.Ordinal) &&
            string.Equals(
                receipt.PrimaryFailure.Message,
                receipt.ErrorMessage,
                StringComparison.Ordinal) &&
            receipt.PrimaryFailure.Kind == expectedKind,
            "The compatibility error fields do not match the structured primary failure.");
        Require(receipt.LifecycleValid &&
            string.Equals(receipt.TerminalState, "disposed", StringComparison.Ordinal),
            "A failure receipt did not expose a valid disposed lifecycle.");
    }

    private static void RequireRunningRollbackLifecycle(
        DocumentRangeV4CapacityAdmissionReceipt receipt,
        bool includesReducing)
    {
        var expected = new List<string>
        {
            "created",
            "planned",
            "capacity_checked",
            "resources_reserved",
            "workers_ready",
            "start_gate_released",
            "running",
            "joined"
        };
        if (includesReducing)
        {
            expected.Add("reducing");
        }
        expected.Add("rollback");
        expected.Add("disposed");
        RequireLifecycle(receipt, expected.ToArray());
    }

    private static void RequireLifecycle(
        DocumentRangeV4CapacityAdmissionReceipt receipt,
        params string[] expected)
    {
        Require(receipt.StateHistory.SequenceEqual(expected),
            $"Lifecycle mismatch. Expected {string.Join(" -> ", expected)}; " +
            $"received {string.Join(" -> ", receipt.StateHistory)}.");
        Require(receipt.LifecycleValid &&
            string.Equals(receipt.TerminalState, "disposed", StringComparison.Ordinal),
            "The lifecycle did not reach valid terminal disposal.");
    }

    private static void RequireTerminalOwnershipZero(
        DocumentRangeV4CapacityAdmissionReceipt receipt)
    {
        Require(receipt.TerminalOwnership is
            {
                OutstandingCoordinatorResources: 0,
                OutstandingWorkerResources: 0,
                OutstandingIntegrityResources: 0,
                OutstandingHandles: 0,
                OutstandingParsers: 0,
                OutstandingTasks: 0,
                OutstandingBuffers: 0,
                OutstandingRegistrations: 0,
                OutstandingStagingEntries: 0,
                OutstandingSpillFiles: 0,
                OutstandingGeneratedArtifacts: 0,
                TotalOutstanding: 0,
                Balanced: true
            },
            "A clean terminal receipt retained owned state.");
    }
}
