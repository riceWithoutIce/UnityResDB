using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4CalibrationFaultMatrixRunner
{
    private const long AvailableStorageBytes = 4L * 1024 * 1024 * 1024;
    private const int FaultRangeBytes = 4 * 1024;

    private readonly string outputProjectRoot;
    private readonly string corpusRoot;
    private readonly List<DocumentRangeV4FaultInjectionReceipt> cases = new();
    private int sessionOrdinal;

    public DocumentRangeV4CalibrationFaultMatrixRunner(
        string outputProjectRoot,
        string corpusRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputProjectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(corpusRoot);
        this.outputProjectRoot = outputProjectRoot;
        this.corpusRoot = corpusRoot;
    }

    public DocumentRangeV4FaultMatrixReceipt Run()
    {
        var setup = CreateCapacitySetup("fault-matrix", rangeCount: 4);
        foreach (var point in Enum.GetValues<DocumentRangeV4CapacityFaultPoint>()
            .Where(value => value != DocumentRangeV4CapacityFaultPoint.None))
        {
            if (IsWorkerScoped(point))
            {
                for (var workerIndex = 0; workerIndex < setup.Plan.FinalRangeCount; workerIndex++)
                {
                    RunCapacityFault(setup, point, workerIndex);
                }
            }
            else
            {
                RunCapacityFault(setup, point, workerIndex: null);
            }
        }

        var capacity32 = RunCapacityBoundary(rangeCount: 32, shouldPass: true);
        var capacity33 = RunCapacityBoundary(rangeCount: 33, shouldPass: false);
        var competition = RunSessionCompetition();
        RunPrimaryPrecedence(setup);
        RunRepeatedTerminals(setup);
        RunIntegrityFaults();
        var cancellationLatency = cases
            .Where(value => string.Equals(
                value.FaultPoint,
                DocumentRangeV4CapacityFaultPoint.CancellationAfterStart.ToString(),
                StringComparison.Ordinal))
            .Select(value => value.ElapsedMicroseconds)
            .DefaultIfEmpty(0)
            .Max();
        return new DocumentRangeV4FaultMatrixReceipt(
            cases.Count,
            cases.Count(value => value.Passed),
            capacity32,
            capacity33,
            competition,
            cancellationLatency,
            cases.ToArray());
    }

    private void RunCapacityFault(
        CapacitySetup setup,
        DocumentRangeV4CapacityFaultPoint point,
        int? workerIndex)
    {
        var expected = ExpectedCode(point);
        var fault = new DocumentRangeV4CapacityFaultInjection(point, workerIndex);
        var terminalStopwatch = point is
            DocumentRangeV4CapacityFaultPoint.CancellationAfterStart or
            DocumentRangeV4CapacityFaultPoint.DeadlineAfterStart
                ? new Stopwatch()
                : null;
        var hooks = terminalStopwatch == null
            ? null
            : new DocumentRangeV4CapacityHooks(
                OnStartGateReleased: terminalStopwatch.Start);
        var stopwatch = Stopwatch.StartNew();
        var result = ExecuteCapacity(setup, hooks: hooks, fault: fault);
        stopwatch.Stop();
        terminalStopwatch?.Stop();
        var receipt = result.Receipt;
        var allowLogicalOutstanding = point == DocumentRangeV4CapacityFaultPoint.RollbackCleanup;
        var sourceUnchanged = SourceUnchanged(setup);
        var metaUnchanged = MetaUnchanged(setup);
        var passed = !receipt.Success &&
            string.Equals(receipt.ErrorCode, expected, StringComparison.Ordinal) &&
            receipt.CommittedFactCount == 0 &&
            receipt.FallbackCount == 0 &&
            receipt.TerminalOwnership.OutstandingHandles == 0 &&
            receipt.TerminalOwnership.OutstandingTasks == 0 &&
            receipt.TerminalOwnership.OutstandingBuffers == 0 &&
            receipt.TerminalOwnership.OutstandingParsers == 0 &&
            receipt.TerminalOwnership.OutstandingRegistrations == 0 &&
            receipt.TerminalOwnership.OutstandingStagingEntries == 0 &&
            receipt.TerminalOwnership.OutstandingSpillFiles == 0 &&
            AllCreatedTasksJoined(receipt) &&
            receipt.OutstandingGeneratedArtifactCount == 0 &&
            (allowLogicalOutstanding
                ? !receipt.TerminalOwnership.Balanced &&
                    receipt.TerminalOwnership.TotalOutstanding == 1
                : receipt.TerminalOwnership.Balanced &&
                    receipt.TerminalOwnership.TotalOutstanding == 0) &&
            receipt.LifecycleValid &&
            string.Equals(receipt.TerminalState, "disposed", StringComparison.Ordinal) &&
            sourceUnchanged && metaUnchanged;
        if ((int)point <= (int)DocumentRangeV4CapacityFaultPoint.BeforeStartGateRelease)
        {
            passed = passed && receipt.StartedParserCount == 0 &&
                receipt.StartGateReleaseCount == 0;
        }
        AddCase(
            $"fault:{point}:{workerIndex?.ToString() ?? "global"}",
            point.ToString(),
            workerIndex,
            expected,
            receipt,
            terminalStopwatch?.ElapsedTicks ?? stopwatch.ElapsedTicks,
            sourceUnchanged,
            metaUnchanged,
            passed,
            passed ? null : "The injected capacity receipt violated its expected terminal contract.");
    }

    private bool RunCapacityBoundary(int rangeCount, bool shouldPass)
    {
        var setup = CreateCapacitySetup($"capacity-{rangeCount}", rangeCount);
        var stopwatch = Stopwatch.StartNew();
        var result = ExecuteCapacity(setup);
        stopwatch.Stop();
        var receipt = result.Receipt;
        var expected = shouldPass
            ? "success"
            : DocumentRangeV4CapacityCodes.CapacityExceeded;
        var sourceUnchanged = SourceUnchanged(setup);
        var metaUnchanged = MetaUnchanged(setup);
        var passed = shouldPass
            ? receipt.Success && receipt.FinalRangeCount == rangeCount &&
                receipt.StartedParserCount == rangeCount &&
                receipt.TerminalOwnership.Balanced
            : !receipt.Success &&
                string.Equals(receipt.ErrorCode, expected, StringComparison.Ordinal) &&
                receipt.FinalRangeCount == rangeCount &&
                receipt.StartedParserCount == 0 &&
                receipt.WorkerContextCount == 0 &&
                receipt.LaneClampCount == 0 &&
                receipt.FallbackCount == 0 &&
                receipt.TerminalOwnership.Balanced;
        passed = passed && sourceUnchanged && metaUnchanged;
        AddCase(
            $"capacity:{rangeCount}",
            $"N={rangeCount}",
            null,
            expected,
            receipt,
            stopwatch.ElapsedTicks,
            sourceUnchanged,
            metaUnchanged,
            passed,
            passed ? null : "The structural lane boundary returned an unexpected receipt.");
        return passed;
    }

    private bool RunSessionCompetition()
    {
        var setup = CreateCapacitySetup("session-competition", rangeCount: 4);
        using var parserEntered = new ManualResetEventSlim(false);
        using var releaseParsers = new ManualResetEventSlim(false);
        var hooks = new DocumentRangeV4CapacityHooks(
            RunParser: (_, cancellationToken) =>
            {
                parserEntered.Set();
                releaseParsers.Wait(cancellationToken);
            });
        var admitted = Task.Run(() => ExecuteCapacity(setup, hooks: hooks));
        DocumentRangeV4CapacityAdmissionResult competing;
        var stopwatch = Stopwatch.StartNew();
        try
        {
            if (!parserEntered.Wait(TimeSpan.FromSeconds(5)))
            {
                throw new InvalidOperationException(
                    "The admitted fault-matrix session did not start its Parser probe.");
            }
            competing = ExecuteCapacity(setup);
        }
        finally
        {
            stopwatch.Stop();
            releaseParsers.Set();
        }
        if (!admitted.Wait(TimeSpan.FromSeconds(5)))
        {
            throw new InvalidOperationException(
                "The admitted fault-matrix session did not terminate after release.");
        }
        var first = admitted.GetAwaiter().GetResult().Receipt;
        var receipt = competing.Receipt;
        var sourceUnchanged = SourceUnchanged(setup);
        var metaUnchanged = MetaUnchanged(setup);
        var passed = first.Success &&
            !receipt.Success &&
            string.Equals(
                receipt.ErrorCode,
                DocumentRangeV4CapacityCodes.SessionBusy,
                StringComparison.Ordinal) &&
            !receipt.SessionLeaseAcquired &&
            receipt.StartedParserCount == 0 &&
            receipt.WorkerContextCount == 0 &&
            receipt.TerminalOwnership.Balanced &&
            sourceUnchanged && metaUnchanged;
        AddCase(
            "session:competition",
            "session_competition",
            null,
            DocumentRangeV4CapacityCodes.SessionBusy,
            receipt,
            stopwatch.ElapsedTicks,
            sourceUnchanged,
            metaUnchanged,
            passed,
            passed ? null : "A competing session waited or acquired runtime ownership.");
        return passed;
    }

    private void RunPrimaryPrecedence(CapacitySetup setup)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = ExecuteCapacity(
            setup,
            faults: new[]
            {
                new DocumentRangeV4CapacityFaultInjection(
                    DocumentRangeV4CapacityFaultPoint.WorkerExecution,
                    WorkerIndex: 2),
                new DocumentRangeV4CapacityFaultInjection(
                    DocumentRangeV4CapacityFaultPoint.RollbackCleanup)
            });
        stopwatch.Stop();
        var receipt = result.Receipt;
        var sourceUnchanged = SourceUnchanged(setup);
        var metaUnchanged = MetaUnchanged(setup);
        var passed = !receipt.Success &&
            string.Equals(
                receipt.ErrorCode,
                DocumentRangeV4CapacityCodes.WorkerExecutionFailed,
                StringComparison.Ordinal) &&
            receipt.SecondaryFailures.Any(value =>
                string.Equals(
                    value.Code,
                    DocumentRangeV4CapacityCodes.RollbackIncomplete,
                    StringComparison.Ordinal)) &&
            receipt.CommittedFactCount == 0 &&
            receipt.TerminalOwnership.OutstandingHandles == 0 &&
            receipt.TerminalOwnership.OutstandingTasks == 0 &&
            receipt.OutstandingGeneratedArtifactCount == 0 &&
            sourceUnchanged && metaUnchanged;
        AddCase(
            "fault:primary_precedence",
            "worker_execution_plus_rollback_cleanup",
            2,
            DocumentRangeV4CapacityCodes.WorkerExecutionFailed,
            receipt,
            stopwatch.ElapsedTicks,
            sourceUnchanged,
            metaUnchanged,
            passed,
            passed ? null : "Rollback cleanup hid or altered the worker root cause.");
    }

    private void RunRepeatedTerminals(CapacitySetup setup)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var fault = attempt switch
            {
                0 => null,
                1 => new DocumentRangeV4CapacityFaultInjection(
                    DocumentRangeV4CapacityFaultPoint.WorkerExecution,
                    WorkerIndex: 1),
                _ => new DocumentRangeV4CapacityFaultInjection(
                    DocumentRangeV4CapacityFaultPoint.Reduction)
            };
            var stopwatch = Stopwatch.StartNew();
            var result = ExecuteCapacity(setup, fault: fault);
            stopwatch.Stop();
            var receipt = result.Receipt;
            var expected = attempt switch
            {
                0 => "success",
                1 => DocumentRangeV4CapacityCodes.WorkerExecutionFailed,
                _ => DocumentRangeV4CapacityCodes.ReductionFailed
            };
            var sourceUnchanged = SourceUnchanged(setup);
            var metaUnchanged = MetaUnchanged(setup);
            var passed = (attempt == 0 ? receipt.Success : !receipt.Success) &&
                (attempt == 0 || string.Equals(receipt.ErrorCode, expected, StringComparison.Ordinal)) &&
                receipt.TerminalOwnership.Balanced &&
                receipt.TerminalOwnership.TotalOutstanding == 0 &&
                receipt.OutstandingGeneratedArtifactCount == 0 &&
                sourceUnchanged && metaUnchanged;
            AddCase(
                $"repeat:{attempt + 1}",
                fault?.Point.ToString() ?? "success",
                fault?.WorkerIndex,
                expected,
                receipt,
                stopwatch.ElapsedTicks,
                sourceUnchanged,
                metaUnchanged,
                passed,
                passed ? null : "A repeated terminal retained owned resources.");
        }
    }

    private void RunIntegrityFaults()
    {
        var axes = new DocumentRangeV4CalibrationAxes(
            TargetRangeBytes: 64 * 1024,
            BoundarySearchBeforeBytes: 8 * 1024,
            BoundarySearchAfterBytes: 8 * 1024,
            SmallTailBytes: 16 * 1024,
            MaximumMergedRangeBytes: 80 * 1024,
            WorkerBatchTargetBytes: 4 * 1024,
            WorkerBatchItemLimit: 64);

        var invalid = CreateIntegritySource("fault-invalid-utf8", externalReferences: 1);
        MutateInvalidUtf8(invalid.SourcePath);
        invalid = RefreshSourceIdentity(invalid);
        RunIntegrityCase(
            "integrity:invalid_utf8",
            "invalid_utf8",
            invalid,
            axes,
            DocumentRangeV4IntegrityReductionCodes.InvalidUtf8,
            new DocumentRangeV4IntegrityReductionHooks(
                BeforeWorkerParse: (workerIndex, cancellationToken) =>
                {
                    cancellationToken.WaitHandle.WaitOne(TimeSpan.FromMilliseconds(20));
                    cancellationToken.ThrowIfCancellationRequested();
                }));

        var sourceDrift = CreateIntegritySource("fault-source-drift", externalReferences: 1);
        var originalSource = File.ReadAllBytes(sourceDrift.SourcePath);
        var originalSourceWrite = File.GetLastWriteTimeUtc(sourceDrift.SourcePath);
        var changedSource = (byte[])originalSource.Clone();
        changedSource[^2] = changedSource[^2] == (byte)'x' ? (byte)'y' : (byte)'x';
        RunIntegrityCase(
            "integrity:source_drift",
            "source_drift",
            sourceDrift,
            axes,
            DocumentRangeV4IntegrityReductionCodes.ChangedDuringRead,
            new DocumentRangeV4IntegrityReductionHooks(
                BeforeIdentityRevalidation: () =>
                    File.WriteAllBytes(sourceDrift.SourcePath, changedSource)),
            restore: () =>
            {
                File.WriteAllBytes(sourceDrift.SourcePath, originalSource);
                File.SetLastWriteTimeUtc(sourceDrift.SourcePath, originalSourceWrite);
            });

        var metaDrift = CreateIntegritySource("fault-meta-drift", externalReferences: 1);
        var originalMeta = File.ReadAllBytes(metaDrift.MetaPath);
        var originalMetaWrite = File.GetLastWriteTimeUtc(metaDrift.MetaPath);
        var changedMeta = (byte[])originalMeta.Clone();
        changedMeta[^2] = changedMeta[^2] == (byte)'1' ? (byte)'2' : (byte)'1';
        RunIntegrityCase(
            "integrity:meta_drift",
            "meta_drift",
            metaDrift,
            axes,
            DocumentRangeV4IntegrityReductionCodes.ChangedDuringRead,
            new DocumentRangeV4IntegrityReductionHooks(
                BeforeIdentityRevalidation: () =>
                    File.WriteAllBytes(metaDrift.MetaPath, changedMeta)),
            restore: () =>
            {
                File.WriteAllBytes(metaDrift.MetaPath, originalMeta);
                File.SetLastWriteTimeUtc(metaDrift.MetaPath, originalMetaWrite);
            });

        var staging = CreateIntegritySource("fault-generated-commit", externalReferences: 1);
        RunIntegrityCase(
            "integrity:generated_commit",
            "generated_commit_failure",
            staging,
            axes,
            DocumentRangeV4CapacityCodes.ReductionFailed,
            new DocumentRangeV4IntegrityReductionHooks(
                BeforeGeneratedCommit: () => throw new InvalidOperationException(
                    "Injected generated commit/staging boundary failure.")));

        var spill = CreateIntegritySource("fault-spill-exhaustion", externalReferences: 32);
        RunIntegrityCase(
            "integrity:spill_exhaustion",
            "spill_exhaustion",
            spill,
            axes with
            {
                WorkerBatchTargetBytes = 1024,
                WorkerBatchItemLimit = 8
            },
            DocumentRangeV4CapacityCodes.SpillCapacityExceeded,
            hooks: null,
            maximumSessionSpillBytes: 1024);
    }

    private DocumentRangeV4GeneratedCalibrationSource CreateIntegritySource(
        string variant,
        int externalReferences)
    {
        var workload = new DocumentRangeV4CalibrationWorkload(
            "fault_integrity",
            variant,
            SourceBytes: 256 * 1024,
            DocumentTargetBytes: new[] { 64 * 1024 },
            externalReferences,
            DiagnosticsPerDocument: 1,
            WorkerSkewMilliseconds: 0,
            SizeGrid: false,
            Specialized: false,
            BaselineFirst: true);
        return DocumentRangeV4CalibrationGeneratedData.Create(corpusRoot, workload);
    }

    private void RunIntegrityCase(
        string caseId,
        string faultPoint,
        DocumentRangeV4GeneratedCalibrationSource source,
        DocumentRangeV4CalibrationAxes axes,
        string expectedCode,
        DocumentRangeV4IntegrityReductionHooks? hooks,
        Action? restore = null,
        long maximumSessionSpillBytes = 64L * 1024 * 1024)
    {
        var active = DocumentRangeV4CalibrationGeneratedData.CreateProbeProfile(
            axes,
            maximumSessionSpillBytes: maximumSessionSpillBytes);
        var planningSetup = DocumentRangeV4CalibrationGeneratedData.CreatePlanningSetup(
            source,
            active);
        using var planningDeadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(
            active.Profile.DeadlineMilliseconds));
        var planning = DocumentRangeV4CalibrationGeneratedData.Plan(
            planningSetup,
            planningDeadline.Token);
        var plan = planning.Plan ?? throw new InvalidOperationException(
            "An integrity fault fixture could not be planned.");
        DocumentRangeV4IntegrityReductionResult result;
        var stopwatch = Stopwatch.StartNew();
        try
        {
            result = new DocumentRangeV4IntegrityReductionSession().Execute(
                new DocumentRangeV4IntegrityReductionRequest(
                    plan,
                    active,
                    source.SourcePath,
                    source.MetaPath,
                    source.LockedSourceIdentity,
                    source.LockedMetaIdentity,
                    outputProjectRoot,
                    $"generated-fault-{Interlocked.Increment(ref sessionOrdinal):D5}",
                    DocumentRangeV4CalibrationGeneratedData.LogicalPath,
                    DocumentRangeV4CalibrationGeneratedData.SourceGuid,
                    hooks,
                    new FixedResourceProbe(0, AvailableStorageBytes)),
                CancellationToken.None);
        }
        finally
        {
            stopwatch.Stop();
            restore?.Invoke();
        }
        var receipt = result.Receipt;
        var sourceUnchanged = DocumentRangeV4CalibrationGeneratedData.IsSourceUnchanged(source);
        var metaUnchanged = DocumentRangeV4CalibrationGeneratedData.IsMetaUnchanged(source);
        var spills = receipt.Admission.Workers.Select(value => value.Spill).ToArray();
        var spillTelemetryPassed = !string.Equals(
                faultPoint,
                "spill_exhaustion",
                StringComparison.Ordinal) ||
            (spills.Any(value => value.Exhausted) &&
             spills.Where(value => value.Exhausted).All(value =>
                 value.FailedReservationCount > 0) &&
             receipt.Admission.PrimaryFailure?.Code ==
                DocumentRangeV4CapacityCodes.SpillCapacityExceeded &&
             receipt.ReadAccounting.SpillAttemptedReservationBytes >
                receipt.ReadAccounting.SpillReservedBytes &&
             receipt.ReadAccounting.SpillReservedBytes >=
                receipt.ReadAccounting.SpillWriteLogicalBytes &&
             receipt.ReadAccounting.SpillWriteLogicalBytes > 0 &&
             receipt.ReadAccounting.SpillAttemptedReservationBytes ==
                spills.Sum(value => value.AttemptedReservationBytes) &&
             receipt.ReadAccounting.SpillReservedBytes ==
                spills.Sum(value => value.ReservedBytes) &&
             receipt.ReadAccounting.SpillWriteLogicalBytes ==
                spills.Sum(value => value.WrittenBytes));
        var passed = !receipt.Success &&
            string.Equals(receipt.ErrorCode, expectedCode, StringComparison.Ordinal) &&
            receipt.CommittedFactCount == 0 &&
            receipt.CommittedDiagnosticCount == 0 &&
            result.Facts.Count == 0 && result.Diagnostics.Count == 0 &&
            receipt.Admission.TerminalOwnership.Balanced &&
            receipt.ReductionResources.Balanced &&
            receipt.Admission.OutstandingGeneratedArtifactCount == 0 &&
            AllCreatedTasksJoined(receipt.Admission) &&
            spillTelemetryPassed && sourceUnchanged && metaUnchanged;
        cases.Add(new DocumentRangeV4FaultInjectionReceipt(
            caseId,
            faultPoint,
            WorkerIndex: null,
            expectedCode,
            receipt.ErrorCode,
            passed,
            ToMicroseconds(stopwatch.ElapsedTicks),
            receipt.FinalRangeCount,
            receipt.Admission.StartedParserCount,
            receipt.CommittedFactCount,
            receipt.Admission.TerminalOwnership.TotalOutstanding +
                receipt.ReductionResources.Outstanding,
            receipt.Admission.TerminalOwnership.OutstandingHandles,
            receipt.Admission.TerminalOwnership.OutstandingTasks,
            receipt.Admission.TerminalOwnership.OutstandingBuffers,
            receipt.Admission.TerminalOwnership.OutstandingParsers,
            receipt.Admission.TerminalOwnership.OutstandingRegistrations,
            receipt.Admission.TerminalOwnership.OutstandingStagingEntries,
            receipt.Admission.TerminalOwnership.OutstandingSpillFiles,
            AllCreatedTasksJoined(receipt.Admission),
            receipt.Admission.OutstandingGeneratedArtifactCount,
            sourceUnchanged,
            metaUnchanged,
            passed ? null : "The integrity fault did not fail closed with complete cleanup."));
    }

    private DocumentRangeV4CapacityAdmissionResult ExecuteCapacity(
        CapacitySetup setup,
        DocumentRangeV4CapacityHooks? hooks = null,
        DocumentRangeV4CapacityFaultInjection? fault = null,
        IReadOnlyList<DocumentRangeV4CapacityFaultInjection>? faults = null)
    {
        return new DocumentRangeV4CapacityAdmission(
            new FixedResourceProbe(0, AvailableStorageBytes)).Execute(
                new DocumentRangeV4CapacityRequest(
                    setup.Plan,
                    setup.ActiveProfile,
                    setup.SourcePath,
                    setup.LockedSourceIdentity,
                    outputProjectRoot,
                    $"generated-capacity-fault-{Interlocked.Increment(ref sessionOrdinal):D5}",
                    hooks,
                    fault,
                    faults),
                CancellationToken.None);
    }

    private CapacitySetup CreateCapacitySetup(string name, int rangeCount)
    {
        var directory = Path.Combine(corpusRoot, name);
        Directory.CreateDirectory(directory);
        var sourcePath = Path.Combine(directory, "generated-source.unity");
        var metaPath = sourcePath + ".meta";
        var prefix = Encoding.UTF8.GetBytes(
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
        var firstDocumentStart = prefix.LongLength;
        using (var stream = new MemoryStream(checked(rangeCount * FaultRangeBytes)))
        {
            stream.Write(prefix);
            for (var index = 0; index < rangeCount; index++)
            {
                var start = checked((long)index * FaultRangeBytes);
                if (index != 0 && stream.Position != start)
                {
                    throw new InvalidOperationException(
                        "A fault-matrix document did not start at its fixed range boundary.");
                }
                var body = Encoding.UTF8.GetBytes(
                    $"--- !u!114 &{index + 1}\n" +
                    "MonoBehaviour:\n" +
                    $"  m_Target: {{fileID: 1000, guid: {(index + 1).ToString("x32")}, type: 3}}\n" +
                    "  m_Local: {fileID: 3000}\n");
                stream.Write(body);
                PadTo(stream, checked((long)(index + 1) * FaultRangeBytes));
            }
            File.WriteAllBytes(sourcePath, stream.ToArray());
        }
        File.WriteAllText(
            metaPath,
            $"fileFormatVersion: 2\nguid: {DocumentRangeV4CalibrationGeneratedData.SourceGuid}\n",
            new UTF8Encoding(false, true));
        var axes = new DocumentRangeV4CalibrationAxes(
            FaultRangeBytes,
            BoundarySearchBeforeBytes: 512,
            BoundarySearchAfterBytes: 512,
            SmallTailBytes: 1024,
            MaximumMergedRangeBytes: FaultRangeBytes + 1024,
            WorkerBatchTargetBytes: 1024,
            WorkerBatchItemLimit: 8);
        var active = DocumentRangeV4CalibrationGeneratedData.CreateProbeProfile(
            axes,
            maximumSessionSpillBytes: 64L * 1024 * 1024);
        var ranges = Enumerable.Range(0, rangeCount)
            .Select(index => new DocumentRangeV4PlannedRange(
                index,
                checked((long)index * FaultRangeBytes),
                checked((long)(index + 1) * FaultRangeBytes),
                OwnsDirectiveEnvelope: index == 0,
                new[]
                {
                    index == 0
                        ? firstDocumentStart
                        : checked((long)index * FaultRangeBytes)
                }))
            .ToArray();
        var identity = new DocumentRangeV4PlanningIdentity(
            DocumentRangeV4CalibrationGeneratedData.HashFile(sourcePath),
            DocumentRangeV4CalibrationGeneratedData.HashFile(metaPath),
            DocumentRangeV4CalibrationGeneratedData.HashToken(name + ":pair"));
        var plan = new DocumentRangeV4Plan(
            DocumentRangeV4ProfileCodec.ContractIdentity,
            DocumentRangeV4ProviderCapabilityRegistry.RegistryVersion,
            DocumentRangeV4ProviderKinds.Scene,
            checked((long)rangeCount * FaultRangeBytes),
            firstDocumentStart,
            rangeCount,
            active.Profile.ProfileId,
            active.Profile.ProfileVersion,
            active.ConfigurationHash,
            active.ProfileEpoch,
            DocumentRangeV4CalibrationGeneratedData.HashToken("fault-matrix-binary"),
            identity,
            LogicalProbeBytes: checked(rangeCount * 17L),
            UniqueProbeBytes: checked(rangeCount * 13L),
            MaximumSingleProbeBytes: 17,
            Array.Empty<DocumentRangeV4BoundaryProbeReceipt>(),
            ranges,
            DocumentRangeV4CalibrationGeneratedData.HashToken(name + ":plan"));
        return new CapacitySetup(
            sourcePath,
            metaPath,
            active,
            plan,
            WindowsFileIdentity.CapturePath(sourcePath),
            DocumentRangeV4CalibrationGeneratedData.HashFile(sourcePath),
            DocumentRangeV4CalibrationGeneratedData.HashFile(metaPath),
            File.GetLastWriteTimeUtc(sourcePath).Ticks,
            File.GetLastWriteTimeUtc(metaPath).Ticks);
    }

    private void AddCase(
        string caseId,
        string faultPoint,
        int? workerIndex,
        string expectedCode,
        DocumentRangeV4CapacityAdmissionReceipt receipt,
        long elapsedTicks,
        bool sourceUnchanged,
        bool metaUnchanged,
        bool passed,
        string? difference)
    {
        cases.Add(new DocumentRangeV4FaultInjectionReceipt(
            caseId,
            faultPoint,
            workerIndex,
            expectedCode,
            receipt.Success ? "success" : receipt.ErrorCode,
            passed,
            ToMicroseconds(elapsedTicks),
            receipt.FinalRangeCount,
            receipt.StartedParserCount,
            receipt.CommittedFactCount,
            receipt.TerminalOwnership.TotalOutstanding,
            receipt.TerminalOwnership.OutstandingHandles,
            receipt.TerminalOwnership.OutstandingTasks,
            receipt.TerminalOwnership.OutstandingBuffers,
            receipt.TerminalOwnership.OutstandingParsers,
            receipt.TerminalOwnership.OutstandingRegistrations,
            receipt.TerminalOwnership.OutstandingStagingEntries,
            receipt.TerminalOwnership.OutstandingSpillFiles,
            AllCreatedTasksJoined(receipt),
            receipt.OutstandingGeneratedArtifactCount,
            sourceUnchanged,
            metaUnchanged,
            difference));
    }

    private static bool IsWorkerScoped(DocumentRangeV4CapacityFaultPoint point)
    {
        return point.ToString().StartsWith("Worker", StringComparison.Ordinal);
    }

    private static bool AllCreatedTasksJoined(DocumentRangeV4CapacityAdmissionReceipt receipt)
    {
        return receipt.Rollback.AllCreatedTasksJoined;
    }

    private static string ExpectedCode(DocumentRangeV4CapacityFaultPoint point)
    {
        return point switch
        {
            DocumentRangeV4CapacityFaultPoint.WorkerReadiness or
            DocumentRangeV4CapacityFaultPoint.IntegrityReadiness or
            DocumentRangeV4CapacityFaultPoint.BeforeStartGateRelease =>
                DocumentRangeV4CapacityCodes.WorkerStartFailed,
            _ when (int)point <=
                (int)DocumentRangeV4CapacityFaultPoint.IntegrityTask =>
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed,
            DocumentRangeV4CapacityFaultPoint.AdmissionInvariantViolation =>
                DocumentRangeV4CapacityCodes.AdmissionInvariantViolation,
            DocumentRangeV4CapacityFaultPoint.StartGateViolation =>
                DocumentRangeV4CapacityCodes.StartGateViolation,
            DocumentRangeV4CapacityFaultPoint.WorkerExecution =>
                DocumentRangeV4CapacityCodes.WorkerExecutionFailed,
            DocumentRangeV4CapacityFaultPoint.IntegrityExecution =>
                DocumentRangeV4CapacityCodes.IntegrityExecutionFailed,
            DocumentRangeV4CapacityFaultPoint.CancellationAfterStart =>
                DocumentRangeV4CapacityCodes.Cancelled,
            DocumentRangeV4CapacityFaultPoint.DeadlineAfterStart =>
                DocumentRangeV4CapacityCodes.FileTimeout,
            DocumentRangeV4CapacityFaultPoint.PlanIdentityChanged =>
                DocumentRangeV4CapacityCodes.PlanIdentityChanged,
            DocumentRangeV4CapacityFaultPoint.Reduction =>
                DocumentRangeV4CapacityCodes.ReductionFailed,
            DocumentRangeV4CapacityFaultPoint.RollbackCleanup =>
                DocumentRangeV4CapacityCodes.RollbackIncomplete,
            _ => throw new ArgumentOutOfRangeException(nameof(point), point, null)
        };
    }

    private static bool SourceUnchanged(CapacitySetup setup)
    {
        return new FileInfo(setup.SourcePath).Length == setup.Plan.SourceLength &&
            File.GetLastWriteTimeUtc(setup.SourcePath).Ticks == setup.SourceLastWriteTicks &&
            string.Equals(
                DocumentRangeV4CalibrationGeneratedData.HashFile(setup.SourcePath),
                setup.SourceSha256,
                StringComparison.Ordinal);
    }

    private static bool MetaUnchanged(CapacitySetup setup)
    {
        return File.GetLastWriteTimeUtc(setup.MetaPath).Ticks == setup.MetaLastWriteTicks &&
            string.Equals(
                DocumentRangeV4CalibrationGeneratedData.HashFile(setup.MetaPath),
                setup.MetaSha256,
                StringComparison.Ordinal);
    }

    private static DocumentRangeV4GeneratedCalibrationSource RefreshSourceIdentity(
        DocumentRangeV4GeneratedCalibrationSource source)
    {
        return source with
        {
            SourceSha256 = DocumentRangeV4CalibrationGeneratedData.HashFile(source.SourcePath),
            LockedSourceIdentity = WindowsFileIdentity.CapturePath(source.SourcePath),
            SourceLastWriteTicks = File.GetLastWriteTimeUtc(source.SourcePath).Ticks
        };
    }

    private static void MutateInvalidUtf8(string path)
    {
        var bytes = File.ReadAllBytes(path);
        bytes[^3] = 0xc3;
        bytes[^2] = 0x28;
        File.WriteAllBytes(path, bytes);
    }

    private static void PadTo(Stream stream, long targetPosition)
    {
        var remaining = checked(targetPosition - stream.Position);
        if (remaining < 2)
        {
            throw new InvalidOperationException("A fault-matrix document exceeded its range.");
        }
        var padding = new byte[checked((int)remaining)];
        padding[0] = (byte)'#';
        Array.Fill(padding, (byte)'x', 1, padding.Length - 2);
        padding[^1] = (byte)'\n';
        stream.Write(padding);
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return checked(elapsedTicks * 1_000_000L / Stopwatch.Frequency);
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

    private sealed record CapacitySetup(
        string SourcePath,
        string MetaPath,
        DocumentRangeV4ActiveProfile ActiveProfile,
        DocumentRangeV4Plan Plan,
        FileSignature LockedSourceIdentity,
        string SourceSha256,
        string MetaSha256,
        long SourceLastWriteTicks,
        long MetaLastWriteTicks);
}
