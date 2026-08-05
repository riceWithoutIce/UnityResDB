using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4IntegrityReductionContractRunner
{
    private const string SuiteRevision =
        "unity-yaml-automatic-document-range-parallelism-v4-integrity-slice-3";
    private const string ReportSchema =
        "unity-yaml-document-range-v4-integrity-reduction-contract-report-v2";
    private const string SourceGuid = "22222222222222222222222222222222";
    private const string TargetGuid = "11111111111111111111111111111111";
    private const long AvailableStorageBytes = 1L * 1024 * 1024 * 1024;

    private readonly List<DocumentRangeV4IntegrityReductionReceipt> receipts = new();
    private string corpusRoot = string.Empty;
    private string outputProjectRoot = string.Empty;
    private int sessionOrdinal;

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        outputProjectRoot = options.ProjectRoot;
        corpusRoot = options.CreateDocumentRangeV4IntegrityReductionCorpusRunRoot();
        var fixtures = RunFixtures();
        var passed = fixtures.Count(value => value.Passed);
        var decision = passed == fixtures.Count
            ? DocumentRangeV4IntegrityReductionCodes.ReadyForCalibration
            : "stop_document_range_v4_integrity_reduction_contract_failure";
        var report = new DocumentRangeV4IntegrityReductionContractReport(
            ReportSchema,
            SuiteRevision,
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
            "This generated-only suite validates an authoritative sequential SHA-256 " +
            "and strict UTF-8/Unity-envelope integrity lane that starts behind the same " +
            "one-shot gate as independent Parser workers. Workers retain local document " +
            "and line coordinates; canonical post-join reduction rebases complete Facts " +
            "and diagnostics, replays worker-local digest spill, revalidates source/meta " +
            "identity, and exposes an all-or-zero generated result. Logical planning, " +
            "Parser, integrity, identity, spill-write, and spill-replay bytes are separate " +
            "from explicitly unavailable process/OS physical-I/O counters. The suite " +
            "creates no source copy or YAML fragment, uses no shared ordered hasher, does " +
            "not use a worker-composable source digest, calls no Unity or AssetDatabase, " +
            "touches no representative source, publishes no generation, and keeps all " +
            "generated inputs and reports below the selected output project's Library/ResDB.");
        var reportRoot = options.CreateDocumentRangeV4IntegrityReductionReportRunRoot();
        DocumentRangeV4IntegrityReductionContractReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range v4 integrity/reduction fixtures: {passed}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(reportRoot, "document-range-v4-integrity-reduction-report.json")}");
        Console.WriteLine(
            $"Report Markdown: {Path.Combine(reportRoot, "document-range-v4-integrity-reduction-report.md")}");
        return passed == fixtures.Count ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunFixtures()
    {
        return new (string Name, Action Test)[]
        {
            ("integrity_reaches_eof_while_selected_workers_are_delayed",
                IntegrityReachesEofIndependently),
            ("worker_completion_order_does_not_change_reduction",
                CompletionOrderDoesNotChangeReduction),
            ("single_stream_oracle_has_complete_semantic_parity",
                SingleStreamOracleHasParity),
            ("logical_read_amplification_reconciles_by_owner",
                ReadAmplificationReconciles),
            ("spill_exact_limit_reconciles_across_lane_counts",
                SpillExactLimitReconcilesAcrossLaneCounts),
            ("spill_over_limit_fails_explicitly_across_lane_counts",
                SpillOverLimitFailsExplicitlyAcrossLaneCounts),
            ("representative_range_size_preserves_exact_spill_accounting",
                RepresentativeRangeSizePreservesExactSpillAccounting),
            ("fact_density_skew_identifies_one_hot_lane",
                FactDensitySkewIdentifiesOneHotLane),
            ("diagnostic_density_skew_identifies_one_hot_lane",
                DiagnosticDensitySkewIdentifiesOneHotLane),
            ("invalid_utf8_integrity_failure_commits_zero",
                InvalidUtf8CommitsZero),
            ("meta_drift_after_join_commits_zero_and_cleans",
                MetaDriftCommitsZero),
            ("source_drift_after_join_commits_zero_and_cleans",
                SourceDriftCommitsZero),
            ("reduction_failure_discards_complete_provisional_result",
                ReductionFailureDiscardsProvisionalResult),
            ("successful_attempt_keeps_source_and_meta_immutable",
                SuccessfulAttemptKeepsInputsImmutable),
            ("repeated_success_and_failure_leave_zero_owned_resources",
                RepeatedAttemptsAreBalanced),
            ("standard_sha256_remains_authoritative",
                StandardSha256RemainsAuthoritative)
        }.Select(value => RunOne(value.Name, value.Test)).ToArray();
    }

    private static ContractFixtureResult RunOne(string name, Action test)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            test();
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                true,
                ToMicroseconds(stopwatch.ElapsedTicks),
                null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                exception.ToString());
        }
    }

    private void IntegrityReachesEofIndependently()
    {
        var setup = CreateSetup("integrity-independent", rangeCount: 6);
        using var delayedEntered = new CountdownEvent(2);
        using var integrityEof = new ManualResetEventSlim(false);
        var hooks = new DocumentRangeV4IntegrityReductionHooks(
            BeforeWorkerParse: (workerIndex, cancellationToken) =>
            {
                if (workerIndex is not (1 or 4))
                {
                    return;
                }
                delayedEntered.Signal();
                integrityEof.Wait(cancellationToken);
            },
            BeforeIntegrityScan: cancellationToken =>
                delayedEntered.Wait(cancellationToken),
            OnIntegrityEof: integrityEof.Set);
        var result = Execute(setup, hooks);
        RequireSuccessful(result);
        var delayed = result.Receipt.Ranges
            .Where(value => value.RangeIndex is 1 or 4)
            .ToArray();
        Require(delayed.Length == 2 &&
            delayed.All(value =>
                value.CompletedSequence > result.Receipt.Integrity.EofSequence),
            "The integrity lane did not independently reach EOF while workers were delayed.");
        Require(result.Receipt.Integrity.EofSequence > 0 &&
            result.Receipt.Integrity.LogicalBytesRead == setup.Plan.SourceLength &&
            !result.Receipt.ParserWaitedForIntegrityCoordinates,
            "The independent integrity receipt contradicts the no-backpressure contract.");
    }

    private void CompletionOrderDoesNotChangeReduction()
    {
        var setup = CreateSetup("completion-order", rangeCount: 6);
        var forward = Execute(setup, DelayByWorker(setup.Plan.FinalRangeCount, reverse: false));
        var reverse = Execute(setup, DelayByWorker(setup.Plan.FinalRangeCount, reverse: true));
        RequireSuccessful(forward);
        RequireSuccessful(reverse);
        var forwardOrder = forward.Receipt.Ranges
            .OrderBy(value => value.CompletedSequence)
            .Select(value => value.RangeIndex)
            .ToArray();
        var reverseOrder = reverse.Receipt.Ranges
            .OrderBy(value => value.CompletedSequence)
            .Select(value => value.RangeIndex)
            .ToArray();
        Require(!forwardOrder.SequenceEqual(reverseOrder),
            "The completion-order fixture did not produce distinct schedules.");
        Require(string.Equals(
                forward.Receipt.FactEvidenceSha256,
                reverse.Receipt.FactEvidenceSha256,
                StringComparison.Ordinal) &&
            string.Equals(
                forward.Receipt.DiagnosticSha256,
                reverse.Receipt.DiagnosticSha256,
                StringComparison.Ordinal) &&
            CanonicalFacts(forward.Facts).SequenceEqual(CanonicalFacts(reverse.Facts)) &&
            CanonicalDiagnostics(forward.Diagnostics).SequenceEqual(
                CanonicalDiagnostics(reverse.Diagnostics)),
            "Worker completion order changed canonical Facts, diagnostics, or digests.");
    }

    private void SingleStreamOracleHasParity()
    {
        var setup = CreateSetup("semantic-oracle", rangeCount: 7);
        var result = Execute(setup);
        var oracle = RunOracle(setup);
        RequireSuccessful(result);
        Require(result.Receipt.Parity.Complete &&
            result.Receipt.Integrity.DocumentCount == oracle.DocumentCount &&
            result.Receipt.Integrity.PhysicalLineCount == oracle.PhysicalLineCount &&
            string.Equals(
                result.Receipt.Integrity.Sha256,
                oracle.SourceSha256,
                StringComparison.Ordinal) &&
            result.Receipt.ReducedFactCount == oracle.Facts.Count &&
            result.Receipt.ReducedDiagnosticCount == oracle.Diagnostics.Count &&
            string.Equals(
                result.Receipt.FactEvidenceSha256,
                oracle.FactDigest,
                StringComparison.Ordinal) &&
            string.Equals(
                result.Receipt.DiagnosticSha256,
                oracle.DiagnosticDigest,
                StringComparison.Ordinal) &&
            CanonicalFacts(result.Facts).SequenceEqual(CanonicalFacts(oracle.Facts)) &&
            CanonicalDiagnostics(result.Diagnostics).SequenceEqual(
                CanonicalDiagnostics(oracle.Diagnostics)),
            "The v4 reduction differs from the accepted single-stream semantic oracle.");
        AssertExactCoverage(result.Receipt);
    }

    private void ReadAmplificationReconciles()
    {
        var setup = CreateSetup("read-accounting", rangeCount: 5);
        var result = Execute(setup);
        RequireSuccessful(result);
        var reads = result.Receipt.ReadAccounting;
        var expectedSourceReads = checked(
            setup.Plan.LogicalProbeBytes + setup.Plan.SourceLength * 2);
        Require(reads.PlanningProbeLogicalBytes == setup.Plan.LogicalProbeBytes &&
            reads.ParserRangeLogicalBytes == setup.Plan.SourceLength &&
            reads.IntegrityLogicalBytes == setup.Plan.SourceLength &&
            reads.IdentityRevalidationLogicalBytes == 0 &&
            reads.IdentityMetadataOperationCount == 4 &&
            reads.SpillWriteLogicalBytes > 0 &&
            reads.SpillAttemptedReservationBytes == reads.SpillWriteLogicalBytes &&
            reads.SpillReservedBytes == reads.SpillWriteLogicalBytes &&
            reads.SpillWriteLogicalBytes == reads.SpillReplayLogicalBytes &&
            reads.TotalLogicalSourceReadBytes == expectedSourceReads &&
            reads.TotalLogicalBytes == checked(
                expectedSourceReads + reads.SpillWriteLogicalBytes +
                reads.SpillReplayLogicalBytes) &&
            Math.Abs(reads.LogicalSourceReadAmplification -
                (double)expectedSourceReads / setup.Plan.SourceLength) < 0.000001,
            "Logical reads did not reconcile by planning, Parser, integrity, and spill owner.");
        Require(result.Receipt.PhysicalIo is
        {
            Available: false,
            ProcessReadBytes: null,
            ProcessReadOperations: null
        } && result.Receipt.PhysicalIo.Attribution.Contains(
                "not process or operating-system I/O",
                StringComparison.Ordinal),
            "Logical read amplification was mislabeled as physical process I/O.");
    }

    private void SpillExactLimitReconcilesAcrossLaneCounts()
    {
        foreach (var laneCount in new[] { 1, 4, 15, 32 })
        {
            var shapes = Enumerable.Range(0, laneCount)
                .Select(_ => new SpillLaneShape(
                    ExternalReferences: 1,
                    Diagnostics: 31))
                .ToArray();
            var expectedPerLaneBytes = 32L * CanonicalItemDigest.ItemDigestBytes;
            var setup = CreateSpillSetup(
                $"spill-exact-{laneCount}",
                shapes,
                checked(expectedPerLaneBytes * laneCount));
            var result = Execute(setup);
            RequireSuccessful(result);
            AssertSpillAccountingReconciles(result.Receipt);
            Require(result.Receipt.Admission.Workers.All(value => value.Spill is
                {
                    AttemptedItemCount: 32,
                    ReservedItemCount: 32,
                    WrittenItemCount: 32,
                    FailedReservationCount: 0,
                    Exhausted: false
                } &&
                value.Spill.BudgetBytes == expectedPerLaneBytes &&
                value.Spill.AttemptedReservationBytes == expectedPerLaneBytes &&
                value.Spill.ReservedBytes == expectedPerLaneBytes &&
                value.Spill.WrittenBytes == expectedPerLaneBytes),
                $"The {laneCount}-lane exact spill boundary did not reconcile.");
        }
    }

    private void SpillOverLimitFailsExplicitlyAcrossLaneCounts()
    {
        foreach (var laneCount in new[] { 1, 4, 15, 32 })
        {
            var shapes = Enumerable.Range(0, laneCount)
                .Select(_ => new SpillLaneShape(
                    ExternalReferences: 1,
                    Diagnostics: 31))
                .ToArray();
            var exactBytes = checked(
                (long)laneCount * 32 * CanonicalItemDigest.ItemDigestBytes);
            var setup = CreateSpillSetup(
                $"spill-over-{laneCount}",
                shapes,
                exactBytes - 1);
            var result = Execute(setup);
            RequireFailedTransaction(
                result,
                DocumentRangeV4CapacityCodes.SpillCapacityExceeded);
            AssertSpillAccountingReconciles(result.Receipt);
            var exhausted = result.Receipt.Admission.Workers
                .Where(value => value.Spill.Exhausted)
                .ToArray();
            var expectedWorker = laneCount - 1;
            Require(exhausted.Length == 1 &&
                exhausted[0].WorkerIndex == expectedWorker &&
                exhausted[0].Spill.BudgetBytes ==
                    32L * CanonicalItemDigest.ItemDigestBytes - 1 &&
                exhausted[0].Spill.AttemptedReservationBytes ==
                    32L * CanonicalItemDigest.ItemDigestBytes &&
                exhausted[0].Spill.ReservedBytes ==
                    31L * CanonicalItemDigest.ItemDigestBytes &&
                exhausted[0].Spill.WrittenBytes ==
                    31L * CanonicalItemDigest.ItemDigestBytes &&
                exhausted[0].Spill.AttemptedItemCount == 32 &&
                exhausted[0].Spill.ReservedItemCount == 31 &&
                exhausted[0].Spill.WrittenItemCount == 31 &&
                exhausted[0].Spill.FailedReservationCount == 1 &&
                result.Receipt.Admission.PrimaryFailure is
                {
                    Code: DocumentRangeV4CapacityCodes.SpillCapacityExceeded,
                    Kind: DocumentRangeV4FailureKind.Initiating
                } primary &&
                string.Equals(
                    primary.Origin,
                    $"worker:{expectedWorker}",
                    StringComparison.Ordinal),
                $"The {laneCount}-lane over-limit spill did not preserve its one-byte boundary and initiating worker.");
        }
    }

    private void FactDensitySkewIdentifiesOneHotLane()
    {
        RunHotLaneSpillCase(
            "spill-fact-skew",
            new[]
            {
                new SpillLaneShape(1, 0),
                new SpillLaneShape(1, 0),
                new SpillLaneShape(29, 0),
                new SpillLaneShape(1, 0)
            });
    }

    private void RepresentativeRangeSizePreservesExactSpillAccounting()
    {
        const int rangeBytes = 128 * 1024 * 1024;
        const int factCount = 4096;
        const int diagnosticCount = 4096;
        const long batchBytes = 256 * 1024;
        var expectedSpillBytes = checked(
            (long)(factCount + diagnosticCount) *
            CanonicalItemDigest.ItemDigestBytes);
        var setup = CreateSpillSetup(
            "spill-representative-range",
            new[] { new SpillLaneShape(factCount, diagnosticCount) },
            expectedSpillBytes,
            rangeBytes,
            batchBytes,
            workerBatchItemLimit: 256);
        var result = Execute(setup);
        RequireSuccessful(result);
        AssertSpillAccountingReconciles(result.Receipt);
        var worker = result.Receipt.Admission.Workers.Single();
        Require(result.Receipt.SourceLength == rangeBytes &&
            result.Receipt.ReadAccounting.ParserRangeLogicalBytes == rangeBytes &&
            result.Receipt.Integrity.LogicalBytesRead == rangeBytes &&
            result.Receipt.CommittedFactCount == factCount &&
            result.Receipt.CommittedDiagnosticCount == diagnosticCount &&
            worker.Spill.BudgetBytes == expectedSpillBytes &&
            worker.Spill.AttemptedReservationBytes == expectedSpillBytes &&
            worker.Spill.ReservedBytes == expectedSpillBytes &&
            worker.Spill.WrittenBytes == expectedSpillBytes &&
            worker.Spill.AttemptedItemCount == factCount + diagnosticCount &&
            worker.Spill.ReservedItemCount == factCount + diagnosticCount &&
            worker.Spill.WrittenItemCount == factCount + diagnosticCount &&
            worker.Spill.FailedReservationCount == 0 &&
            !worker.Spill.Exhausted,
            "The representative-size generated range did not preserve exact spill accounting.");
    }

    private void DiagnosticDensitySkewIdentifiesOneHotLane()
    {
        RunHotLaneSpillCase(
            "spill-diagnostic-skew",
            new[]
            {
                new SpillLaneShape(0, 1),
                new SpillLaneShape(0, 1),
                new SpillLaneShape(0, 29),
                new SpillLaneShape(0, 1)
            });
    }

    private void RunHotLaneSpillCase(
        string name,
        IReadOnlyList<SpillLaneShape> shapes)
    {
        const int hotWorker = 2;
        var totalDemandBytes = checked(shapes.Sum(value =>
            (long)(value.ExternalReferences + value.Diagnostics)) *
            CanonicalItemDigest.ItemDigestBytes);
        var setup = CreateSpillSetup(name, shapes, totalDemandBytes);
        var result = Execute(setup);
        RequireFailedTransaction(
            result,
            DocumentRangeV4CapacityCodes.SpillCapacityExceeded);
        AssertSpillAccountingReconciles(result.Receipt);
        var workers = result.Receipt.Admission.Workers;
        var hot = workers.Single(value => value.WorkerIndex == hotWorker);
        Require(workers.Count(value => value.Spill.Exhausted) == 1 &&
            hot.Spill.Exhausted &&
            hot.Spill.BudgetBytes == totalDemandBytes / shapes.Count &&
            hot.Spill.AttemptedReservationBytes ==
                9L * CanonicalItemDigest.ItemDigestBytes &&
            hot.Spill.ReservedBytes ==
                8L * CanonicalItemDigest.ItemDigestBytes &&
            hot.Spill.WrittenBytes ==
                8L * CanonicalItemDigest.ItemDigestBytes &&
            hot.Spill.AttemptedItemCount == 9 &&
            hot.Spill.ReservedItemCount == 8 &&
            hot.Spill.WrittenItemCount == 8 &&
            hot.Spill.FailedReservationCount == 1 &&
            result.Receipt.Admission.PrimaryFailure is
            {
                Code: DocumentRangeV4CapacityCodes.SpillCapacityExceeded
            } primary &&
            string.Equals(primary.Origin, $"worker:{hotWorker}", StringComparison.Ordinal),
            "A density-skew fixture did not preserve its single hot-lane failure.");
    }

    private void InvalidUtf8CommitsZero()
    {
        var setup = CreateSetup("invalid-utf8", rangeCount: 4);
        MutateInvalidUtf8(setup.Source.SourcePath);
        setup = setup with
        {
            LockedSourceIdentity = WindowsFileIdentity.CapturePath(setup.Source.SourcePath),
            Before = Snapshot(setup.Source)
        };
        var hooks = new DocumentRangeV4IntegrityReductionHooks(
            BeforeWorkerParse: (_, cancellationToken) =>
            {
                cancellationToken.WaitHandle.WaitOne(TimeSpan.FromSeconds(5));
                cancellationToken.ThrowIfCancellationRequested();
            });
        var result = Execute(setup, hooks);
        RequireFailedTransaction(
            result,
            DocumentRangeV4IntegrityReductionCodes.InvalidUtf8);
        Require(!result.Receipt.Integrity.Completed &&
            result.Receipt.Integrity.WorkerComposableDigest == null,
            "An invalid UTF-8 source produced a completed or substitute integrity digest.");
    }

    private void MetaDriftCommitsZero()
    {
        var setup = CreateSetup("meta-drift", rangeCount: 5);
        var original = File.ReadAllBytes(setup.Source.MetaPath);
        var changed = (byte[])original.Clone();
        var marker = Encoding.ASCII.GetBytes(SourceGuid);
        var markerIndex = Find(changed, marker);
        Require(markerIndex >= 0, "The generated meta GUID marker is unavailable.");
        changed[markerIndex] = (byte)'3';
        var hooks = new DocumentRangeV4IntegrityReductionHooks(
            BeforeIdentityRevalidation: () =>
                File.WriteAllBytes(setup.Source.MetaPath, changed));
        DocumentRangeV4IntegrityReductionResult result;
        try
        {
            result = Execute(setup, hooks);
        }
        finally
        {
            File.WriteAllBytes(setup.Source.MetaPath, original);
        }
        RequireFailedTransaction(
            result,
            DocumentRangeV4IntegrityReductionCodes.ChangedDuringRead);
        Require(result.Receipt.ReadAccounting.ParserRangeLogicalBytes ==
                setup.Plan.SourceLength &&
            result.Receipt.Integrity.Completed,
            "Meta drift did not occur after complete worker and integrity reads.");
    }

    private void SourceDriftCommitsZero()
    {
        var setup = CreateSetup("source-drift", rangeCount: 5);
        var original = File.ReadAllBytes(setup.Source.SourcePath);
        var changed = (byte[])original.Clone();
        changed[^2] = changed[^2] == (byte)'x' ? (byte)'y' : (byte)'x';
        var hooks = new DocumentRangeV4IntegrityReductionHooks(
            BeforeIdentityRevalidation: () =>
                File.WriteAllBytes(setup.Source.SourcePath, changed));
        DocumentRangeV4IntegrityReductionResult result;
        try
        {
            result = Execute(setup, hooks);
        }
        finally
        {
            File.WriteAllBytes(setup.Source.SourcePath, original);
        }
        RequireFailedTransaction(
            result,
            DocumentRangeV4IntegrityReductionCodes.ChangedDuringRead);
        Require(result.Receipt.ReadAccounting.ParserRangeLogicalBytes ==
                setup.Plan.SourceLength &&
            result.Receipt.Integrity.Completed,
            "Source drift did not occur after complete worker and integrity reads.");
    }

    private void ReductionFailureDiscardsProvisionalResult()
    {
        var setup = CreateSetup("reduction-failure", rangeCount: 5);
        var hooks = new DocumentRangeV4IntegrityReductionHooks(
            BeforeGeneratedCommit: () => throw new InvalidOperationException(
                "Injected generated reduction boundary failure."));
        var result = Execute(setup, hooks);
        RequireFailedTransaction(result, DocumentRangeV4CapacityCodes.ReductionFailed);
        Require(result.Receipt.ReducedFactCount > 0 &&
            result.Receipt.ReducedDiagnosticCount > 0 &&
            result.Receipt.ProvisionalResultDiscarded &&
            result.Receipt.Parity.Complete &&
            result.Facts.Count == 0 && result.Diagnostics.Count == 0,
            "A failed reduction exposed or retained its complete provisional result.");
    }

    private void SuccessfulAttemptKeepsInputsImmutable()
    {
        var setup = CreateSetup("input-immutability", rangeCount: 5);
        var result = Execute(setup);
        RequireSuccessful(result);
        Require(Snapshot(setup.Source) == setup.Before &&
            !result.Receipt.SourceCopyCreated &&
            !result.Receipt.YamlFragmentCreated,
            "The v4 attempt modified, copied, or fragmented its source inputs.");
    }

    private void RepeatedAttemptsAreBalanced()
    {
        var setup = CreateSetup("repeated-attempts", rangeCount: 5);
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var hooks = attempt == 1
                ? new DocumentRangeV4IntegrityReductionHooks(
                    BeforeGeneratedCommit: () => throw new InvalidOperationException(
                        "Injected repeated reduction failure."))
                : null;
            var result = Execute(setup, hooks);
            if (attempt == 1)
            {
                RequireFailedTransaction(
                    result,
                    DocumentRangeV4CapacityCodes.ReductionFailed);
            }
            else
            {
                RequireSuccessful(result);
            }
            RequireTerminalCleanup(result.Receipt);
        }
    }

    private void StandardSha256RemainsAuthoritative()
    {
        var setup = CreateSetup("authoritative-sha256", rangeCount: 5);
        var result = Execute(setup);
        RequireSuccessful(result);
        var expected = Convert.ToHexString(
            SHA256.HashData(File.ReadAllBytes(setup.Source.SourcePath)))
            .ToLowerInvariant();
        Require(result.Receipt.Integrity is
        {
            DigestAlgorithm: "sha256",
            DigestRole: "authoritative_standard_sequential_digest",
            WorkerComposableDigestUsed: false,
            WorkerComposableDigest: null
        } && string.Equals(
                result.Receipt.Integrity.Sha256,
                expected,
                StringComparison.Ordinal),
            "A worker-composable digest replaced the authoritative standard SHA-256.");
    }

    private DocumentRangeV4IntegrityReductionResult Execute(
        CapacitySetup setup,
        DocumentRangeV4IntegrityReductionHooks? hooks = null)
    {
        var request = new DocumentRangeV4IntegrityReductionRequest(
            setup.Plan,
            setup.ActiveProfile,
            setup.Source.SourcePath,
            setup.Source.MetaPath,
            setup.LockedSourceIdentity,
            setup.LockedMetaIdentity,
            outputProjectRoot,
            $"generated-integrity-{Interlocked.Increment(ref sessionOrdinal):D4}",
            "Assets/Generated/document-range-v4.unity",
            SourceGuid,
            hooks,
            new FixedResourceProbe(0, AvailableStorageBytes));
        var result = new DocumentRangeV4IntegrityReductionSession().Execute(
            request,
            CancellationToken.None);
        receipts.Add(result.Receipt);
        RequireTerminalCleanup(result.Receipt);
        return result;
    }

    private CapacitySetup CreateSetup(string name, int rangeCount)
    {
        const int rangeBytes = 1024;
        var source = CreateSource(name, rangeCount, rangeBytes);
        var active = CreateActiveProfile(rangeBytes);
        var identity = new DocumentRangeV4PlanningIdentity(
            HashToken(name + ":source"),
            HashToken(name + ":meta"),
            HashToken(name + ":pair"));
        var ranges = Enumerable.Range(0, rangeCount)
            .Select(index => new DocumentRangeV4PlannedRange(
                index,
                checked((long)index * rangeBytes),
                checked((long)(index + 1) * rangeBytes),
                OwnsDirectiveEnvelope: index == 0,
                new[]
                {
                    index == 0
                        ? source.FirstDocumentStart
                        : checked((long)index * rangeBytes)
                }))
            .ToArray();
        var plan = new DocumentRangeV4Plan(
            DocumentRangeV4ProfileCodec.ContractIdentity,
            DocumentRangeV4ProviderCapabilityRegistry.RegistryVersion,
            DocumentRangeV4ProviderKinds.Scene,
            source.Length,
            source.FirstDocumentStart,
            rangeCount,
            active.Profile.ProfileId,
            active.Profile.ProfileVersion,
            active.ConfigurationHash,
            active.ProfileEpoch,
            HashToken("generated-engine-binary"),
            identity,
            LogicalProbeBytes: checked(rangeCount * 17L),
            UniqueProbeBytes: checked(rangeCount * 13L),
            MaximumSingleProbeBytes: 17,
            Array.Empty<DocumentRangeV4BoundaryProbeReceipt>(),
            ranges,
            HashToken(name + ":plan"));
        return new CapacitySetup(
            source,
            active,
            plan,
            WindowsFileIdentity.CapturePath(source.SourcePath),
            WindowsFileIdentity.CapturePath(source.MetaPath),
            Snapshot(source));
    }

    private CapacitySetup CreateSpillSetup(
        string name,
        IReadOnlyList<SpillLaneShape> shapes,
        long maximumSessionSpillBytes,
        int rangeBytes = 4096,
        long workerBatchTargetBytes = 512,
        int workerBatchItemLimit = 1)
    {
        Require(shapes.Count is >= 1 and <= DocumentRangeV4ProfileCodec.StructuralLaneLimit,
            "A generated spill fixture has an invalid lane count.");
        var source = CreateSpillSource(name, shapes, rangeBytes);
        var active = CreateActiveProfile(
            rangeBytes,
            maximumSessionSpillBytes,
            workerBatchTargetBytes,
            workerBatchItemLimit);
        var identity = new DocumentRangeV4PlanningIdentity(
            HashToken(name + ":source"),
            HashToken(name + ":meta"),
            HashToken(name + ":pair"));
        var ranges = Enumerable.Range(0, shapes.Count)
            .Select(index => new DocumentRangeV4PlannedRange(
                index,
                checked((long)index * rangeBytes),
                checked((long)(index + 1) * rangeBytes),
                OwnsDirectiveEnvelope: index == 0,
                new[]
                {
                    index == 0
                        ? source.FirstDocumentStart
                        : checked((long)index * rangeBytes)
                }))
            .ToArray();
        var plan = new DocumentRangeV4Plan(
            DocumentRangeV4ProfileCodec.ContractIdentity,
            DocumentRangeV4ProviderCapabilityRegistry.RegistryVersion,
            DocumentRangeV4ProviderKinds.Scene,
            source.Length,
            source.FirstDocumentStart,
            shapes.Count,
            active.Profile.ProfileId,
            active.Profile.ProfileVersion,
            active.ConfigurationHash,
            active.ProfileEpoch,
            HashToken("generated-engine-binary"),
            identity,
            LogicalProbeBytes: checked(shapes.Count * 17L),
            UniqueProbeBytes: checked(shapes.Count * 13L),
            MaximumSingleProbeBytes: 17,
            Array.Empty<DocumentRangeV4BoundaryProbeReceipt>(),
            ranges,
            HashToken(name + ":plan"));
        return new CapacitySetup(
            source,
            active,
            plan,
            WindowsFileIdentity.CapturePath(source.SourcePath),
            WindowsFileIdentity.CapturePath(source.MetaPath),
            Snapshot(source));
    }

    private GeneratedSource CreateSource(string name, int rangeCount, int rangeBytes)
    {
        var directory = Path.Combine(corpusRoot, name);
        Directory.CreateDirectory(directory);
        var sourcePath = Path.Combine(directory, "generated-source.unity");
        var metaPath = sourcePath + ".meta";
        var prefix = Encoding.UTF8.GetBytes(
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
        var firstDocumentStart = prefix.LongLength;
        using (var stream = new MemoryStream(checked(rangeCount * rangeBytes)))
        {
            stream.Write(prefix);
            for (var index = 0; index < rangeCount; index++)
            {
                var start = checked((long)index * rangeBytes);
                if (index != 0)
                {
                    Require(stream.Position == start,
                        "A generated integrity document started at the wrong offset.");
                }
                var document = Encoding.UTF8.GetBytes(
                    $"--- !u!114 &{index + 1}\n" +
                    "MonoBehaviour:\n" +
                    $"  m_Script: {{fileID: 11500000, guid: {TargetGuid}, type: 3}}\n" +
                    "  m_LocalReference: {fileID: 0}\n");
                stream.Write(document);
                PadTo(stream, checked((long)(index + 1) * rangeBytes));
            }
            File.WriteAllBytes(sourcePath, stream.ToArray());
        }
        File.WriteAllText(
            metaPath,
            $"fileFormatVersion: 2\nguid: {SourceGuid}\n",
            new UTF8Encoding(false, true));
        return new GeneratedSource(
            sourcePath,
            metaPath,
            checked((long)rangeCount * rangeBytes),
            firstDocumentStart);
    }

    private GeneratedSource CreateSpillSource(
        string name,
        IReadOnlyList<SpillLaneShape> shapes,
        int rangeBytes)
    {
        var directory = Path.Combine(corpusRoot, name);
        Directory.CreateDirectory(directory);
        var sourcePath = Path.Combine(directory, "generated-source.unity");
        var metaPath = sourcePath + ".meta";
        var prefix = Encoding.UTF8.GetBytes(
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
        var firstDocumentStart = prefix.LongLength;
        using (var stream = new FileStream(
            sourcePath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 64 * 1024,
            FileOptions.SequentialScan))
        {
            stream.Write(prefix);
            for (var index = 0; index < shapes.Count; index++)
            {
                var start = checked((long)index * rangeBytes);
                if (index != 0)
                {
                    Require(stream.Position == start,
                        "A generated spill document started at the wrong offset.");
                }
                var shape = shapes[index];
                var document = new StringBuilder()
                    .Append("--- !u!114 &").Append(index + 1).Append('\n')
                    .Append("MonoBehaviour:\n");
                for (var reference = 0;
                    reference < shape.ExternalReferences;
                    reference++)
                {
                    document.Append("  m_External").Append(reference)
                        .Append(": {fileID: ").Append(11500000 + reference)
                        .Append(", guid: ").Append(TargetGuid)
                        .Append(", type: 3}\n");
                }
                for (var diagnostic = 0;
                    diagnostic < shape.Diagnostics;
                    diagnostic++)
                {
                    document.Append("  m_Local").Append(diagnostic)
                        .Append(": {fileID: 0}\n");
                }
                stream.Write(Encoding.UTF8.GetBytes(document.ToString()));
                PadTo(stream, checked((long)(index + 1) * rangeBytes));
            }
            stream.Flush(flushToDisk: false);
            Require(stream.Length == checked((long)shapes.Count * rangeBytes),
                "A generated spill source did not reach its exact byte contract.");
        }
        File.WriteAllText(
            metaPath,
            $"fileFormatVersion: 2\nguid: {SourceGuid}\n",
            new UTF8Encoding(false, true));
        return new GeneratedSource(
            sourcePath,
            metaPath,
            checked((long)shapes.Count * rangeBytes),
            firstDocumentStart);
    }

    private static void PadTo(Stream stream, long targetPosition)
    {
        var remaining = checked(targetPosition - stream.Position);
        Require(remaining >= 2, "A generated document exceeded its fixed interval.");
        stream.WriteByte((byte)'#');
        remaining--;
        var padding = new byte[64 * 1024];
        Array.Fill(padding, (byte)'x');
        while (remaining > 1)
        {
            var count = checked((int)Math.Min(padding.LongLength, remaining - 1));
            stream.Write(padding, 0, count);
            remaining -= count;
        }
        stream.WriteByte((byte)'\n');
    }

    private static DocumentRangeV4ActiveProfile CreateActiveProfile(
        long targetRangeBytes,
        long maximumSessionSpillBytes = 8L * 1024 * 1024,
        long workerBatchTargetBytes = 4 * 1024,
        int workerBatchItemLimit = 2)
    {
        var candidate = new DocumentRangeV4ProfileCandidate(
            DocumentRangeV4ProfileCodec.ProfileSchema,
            DocumentRangeV4ProfileCodec.ContractIdentity,
            "generated-integrity-reduction-fixture",
            ProfileVersion: 1,
            Enabled: true,
            targetRangeBytes,
            BoundarySearchBeforeBytes: 128,
            BoundarySearchAfterBytes: 128,
            SmallTailBytes: 256,
            MaximumMergedRangeBytes: checked(targetRangeBytes + 256),
            DeadlineMilliseconds: 30_000,
            MaximumProcessWorkingSetBytes: 512L * 1024 * 1024,
            maximumSessionSpillBytes,
            workerBatchTargetBytes,
            workerBatchItemLimit,
            PerLaneMemoryReservationBytes: 256L * 1024,
            CoordinatorMemoryReservationBytes: 1L * 1024 * 1024,
            IntegrityMemoryReservationBytes: 1L * 1024 * 1024,
            ReductionMemoryReservationBytes: 1L * 1024 * 1024,
            new[]
            {
                new DocumentRangeV4ProviderProfile(
                    DocumentRangeV4ProviderKinds.Scene,
                    Enabled: true,
                    ParallelActivationThresholdBytes: 1)
            });
        var store = new DocumentRangeV4ProfileStore();
        var update = store.TryPromote(
            DocumentRangeV4ProfileCodec.SerializeCandidate(candidate));
        Require(update is { Accepted: true, Changed: true } && store.Active != null,
            "The generated integrity/reduction profile did not promote.");
        return store.Active ?? throw new InvalidOperationException(
            "The generated integrity/reduction profile is unavailable.");
    }

    private static DocumentRangeV4IntegrityReductionHooks DelayByWorker(
        int rangeCount,
        bool reverse)
    {
        return new DocumentRangeV4IntegrityReductionHooks(
            BeforeWorkerParse: (workerIndex, cancellationToken) =>
            {
                var ordinal = reverse ? workerIndex : rangeCount - workerIndex - 1;
                _ = cancellationToken.WaitHandle.WaitOne(
                    TimeSpan.FromMilliseconds(ordinal * 30));
                cancellationToken.ThrowIfCancellationRequested();
            });
    }

    private static SemanticOracle RunOracle(CapacitySetup setup)
    {
        var facts = new List<NormalizedReferenceFact>();
        var diagnostics = new List<ReferenceDiagnostic>();
        var limits = new FactBatchLimits(
            setup.ActiveProfile.Profile.WorkerBatchItemLimit,
            checked((int)setup.ActiveProfile.Profile.WorkerBatchTargetBytes));
        var validator = new ProviderAttemptLifecycleValidator(limits);
        ProviderAttemptTerminal? terminal = null;
        using var stream = new FileStream(
            setup.Source.SourcePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            64 * 1024,
            FileOptions.SequentialScan);
        using var reader = new StreamReader(
            stream,
            new UTF8Encoding(false, true),
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 64 * 1024,
            leaveOpen: false);
        var provider = new UnityYamlReferenceProvider().Execute(
            reader,
            "document-range-v4-oracle",
            "Assets/Generated/document-range-v4.unity",
            SourceGuid,
            limits,
            message =>
            {
                terminal = validator.Accept(message) ?? terminal;
                if (message is FactBatchProduced produced)
                {
                    facts.AddRange(produced.Batch.Facts);
                }
            },
            diagnostics.Add,
            CancellationToken.None);
        Require(provider.Success && terminal is { CanCommit: true },
            "The generated single-stream semantic oracle failed.");
        using var factDigest = new CanonicalItemDigest();
        foreach (var fact in facts)
        {
            factDigest.Append(ProviderFactJson.SerializeFact(fact));
        }
        using var diagnosticDigest = new CanonicalItemDigest();
        foreach (var diagnostic in diagnostics)
        {
            diagnosticDigest.Append(JsonSerializer.SerializeToUtf8Bytes(
                diagnostic,
                ProviderFactJson.Options));
        }
        var bytes = File.ReadAllBytes(setup.Source.SourcePath);
        return new SemanticOracle(
            provider.SyntaxSummary?.DocumentCount ?? 0,
            bytes.LongCount(value => value == (byte)'\n') + 1,
            Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
            facts,
            diagnostics,
            factDigest.Complete(),
            diagnosticDigest.Complete());
    }

    private static void AssertExactCoverage(DocumentRangeV4IntegrityReductionReceipt receipt)
    {
        Require(receipt.Ranges.Count == receipt.FinalRangeCount &&
            receipt.Ranges[0].StartByteOffset == 0 &&
            receipt.Ranges[^1].EndByteOffsetExclusive == receipt.SourceLength,
            "The reduced ranges do not cover the complete source.");
        var documents = 0;
        var lines = 0L;
        for (var index = 0; index < receipt.Ranges.Count; index++)
        {
            var range = receipt.Ranges[index];
            Require(range.RangeIndex == index &&
                range.ParserBytesRead ==
                    range.EndByteOffsetExclusive - range.StartByteOffset &&
                (index == 0 || receipt.Ranges[index - 1].EndByteOffsetExclusive ==
                    range.StartByteOffset) &&
                range.GlobalDocumentOrdinal == documents &&
                range.GlobalPhysicalLine == lines + 1,
                "A reduced range has a byte or global-coordinate gap/overlap.");
            documents = checked(documents + range.LocalDocumentCount);
            lines = checked(lines + range.LocalPhysicalLineCount);
        }
        Require(documents == receipt.Integrity.DocumentCount &&
            lines == receipt.Integrity.PhysicalLineCount,
            "Reduced document or physical-line coverage differs from integrity.");
    }

    private static void RequireSuccessful(DocumentRangeV4IntegrityReductionResult result)
    {
        var receipt = result.Receipt;
        Require(receipt.Success &&
            string.Equals(
                receipt.Decision,
                DocumentRangeV4IntegrityReductionCodes.ReadyForCalibration,
                StringComparison.Ordinal) &&
            receipt.ErrorCode == null && receipt.Integrity.Completed &&
            receipt.Parity.Complete && receipt.AllOrZeroCommit &&
            receipt.CommittedFactCount == receipt.ReducedFactCount &&
            receipt.CommittedDiagnosticCount == receipt.ReducedDiagnosticCount &&
            receipt.CommittedFactCount == result.Facts.Count &&
            receipt.CommittedDiagnosticCount == result.Diagnostics.Count &&
            receipt.CommittedFactCount > 0 && receipt.CommittedDiagnosticCount > 0,
            "The integrity/reduction attempt did not expose one complete generated commit.");
        AssertExactCoverage(receipt);
        RequireTerminalCleanup(receipt);
    }

    private static void RequireFailedTransaction(
        DocumentRangeV4IntegrityReductionResult result,
        string expectedCode)
    {
        var receipt = result.Receipt;
        Require(!receipt.Success &&
            string.Equals(receipt.ErrorCode, expectedCode, StringComparison.Ordinal) &&
            receipt.CommittedFactCount == 0 &&
            receipt.CommittedDiagnosticCount == 0 &&
            receipt.AllOrZeroCommit &&
            receipt.PreviousActiveGenerationPreserved &&
            result.Facts.Count == 0 && result.Diagnostics.Count == 0 &&
            receipt.Admission.Rollback.Attempted &&
            receipt.Admission.Rollback.Completed,
            $"The failed transaction did not preserve zero-commit semantics for {expectedCode}.");
        RequireTerminalCleanup(receipt);
    }

    private static void RequireTerminalCleanup(
        DocumentRangeV4IntegrityReductionReceipt receipt)
    {
        var admission = receipt.Admission;
        Require(admission.JoinedWorkerCount == admission.WorkerTaskCount &&
            admission.DisposedWorkerCount == admission.WorkerContextCount &&
            (!admission.Integrity.Created ||
                (admission.Integrity.Joined && admission.Integrity.Disposed)) &&
            admission.Workers.All(value => value.Resources.Balanced) &&
            admission.Integrity.Resources.Balanced && admission.Resources.Balanced &&
            receipt.ReductionResources.Balanced &&
            receipt.ReductionResources.Outstanding == 0 &&
            admission.TerminalOwnership.Balanced &&
            admission.TerminalOwnership.TotalOutstanding == 0 &&
            admission.OutstandingGeneratedArtifactCount == 0 &&
            admission.CleanupErrorCount == 0 &&
            string.Equals(admission.TerminalState, "disposed", StringComparison.Ordinal),
            "A terminal v4 integrity/reduction attempt retained owned resources.");
    }

    private static void AssertSpillAccountingReconciles(
        DocumentRangeV4IntegrityReductionReceipt receipt)
    {
        var spills = receipt.Admission.Workers.Select(value => value.Spill).ToArray();
        Require(spills.All(value =>
                value.BudgetBytes >= 0 &&
                value.AttemptedReservationBytes >= value.ReservedBytes &&
                value.ReservedBytes >= value.WrittenBytes &&
                value.AttemptedItemCount >= value.ReservedItemCount &&
                value.ReservedItemCount >= value.WrittenItemCount &&
                value.FailedReservationCount >= 0 &&
                (value.Exhausted == (value.FailedReservationCount > 0))) &&
            receipt.ReadAccounting.SpillAttemptedReservationBytes ==
                spills.Sum(value => value.AttemptedReservationBytes) &&
            receipt.ReadAccounting.SpillReservedBytes ==
                spills.Sum(value => value.ReservedBytes) &&
            receipt.ReadAccounting.SpillWriteLogicalBytes ==
                spills.Sum(value => value.WrittenBytes),
            "Per-lane and top-level spill accounting do not reconcile.");
    }

    private static IReadOnlyList<string> CanonicalFacts(
        IReadOnlyList<NormalizedReferenceFact> facts)
    {
        return facts.Select(value => Convert.ToHexString(
            ProviderFactJson.SerializeFact(value))).ToArray();
    }

    private static IReadOnlyList<string> CanonicalDiagnostics(
        IReadOnlyList<ReferenceDiagnostic> diagnostics)
    {
        return diagnostics.Select(value => Convert.ToHexString(
            JsonSerializer.SerializeToUtf8Bytes(value, ProviderFactJson.Options))).ToArray();
    }

    private static void MutateInvalidUtf8(string path)
    {
        var bytes = File.ReadAllBytes(path);
        bytes[^3] = 0xc3;
        bytes[^2] = 0x28;
        File.WriteAllBytes(path, bytes);
    }

    private static int Find(byte[] value, byte[] marker)
    {
        for (var index = 0; index <= value.Length - marker.Length; index++)
        {
            if (value.AsSpan(index, marker.Length).SequenceEqual(marker))
            {
                return index;
            }
        }
        return -1;
    }

    private static ImmutablePairSnapshot Snapshot(GeneratedSource source)
    {
        return new ImmutablePairSnapshot(
            SnapshotFile(source.SourcePath),
            SnapshotFile(source.MetaPath));
    }

    private static ImmutableFileSnapshot SnapshotFile(string path)
    {
        return new ImmutableFileSnapshot(
            new FileInfo(path).Length,
            File.GetLastWriteTimeUtc(path).Ticks,
            Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))
                .ToLowerInvariant());
    }

    private static string HashToken(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return checked(elapsedTicks * 1_000_000L / Stopwatch.Frequency);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed record FixedResourceProbe(
        long ObservedWorkingSetBytes,
        long AvailableStorageBytes,
        long AvailableProcessMemoryBytes = long.MaxValue) :
        IDocumentRangeV4CapacityResourceProbe
    {
        public long ObserveWorkingSetBytes() => ObservedWorkingSetBytes;

        public long ObserveAvailableProcessMemoryBytes() =>
            AvailableProcessMemoryBytes;

        public long ObserveAvailableStorageBytes(string generatedStorageRoot)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(generatedStorageRoot);
            return AvailableStorageBytes;
        }
    }

    private sealed record GeneratedSource(
        string SourcePath,
        string MetaPath,
        long Length,
        long FirstDocumentStart);

    private sealed record CapacitySetup(
        GeneratedSource Source,
        DocumentRangeV4ActiveProfile ActiveProfile,
        DocumentRangeV4Plan Plan,
        FileSignature LockedSourceIdentity,
        FileSignature LockedMetaIdentity,
        ImmutablePairSnapshot Before);

    private sealed record SpillLaneShape(
        int ExternalReferences,
        int Diagnostics);

    private sealed record ImmutableFileSnapshot(
        long Length,
        long LastWriteTimeUtcTicks,
        string Sha256);

    private sealed record ImmutablePairSnapshot(
        ImmutableFileSnapshot Source,
        ImmutableFileSnapshot Meta);

    private sealed record SemanticOracle(
        int DocumentCount,
        long PhysicalLineCount,
        string SourceSha256,
        IReadOnlyList<NormalizedReferenceFact> Facts,
        IReadOnlyList<ReferenceDiagnostic> Diagnostics,
        string FactDigest,
        string DiagnosticDigest);
}
