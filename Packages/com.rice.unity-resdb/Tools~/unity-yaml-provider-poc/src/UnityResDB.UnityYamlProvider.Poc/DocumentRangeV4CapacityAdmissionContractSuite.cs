using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed partial class DocumentRangeV4CapacityAdmissionContractRunner
{
    private const string SuiteRevision =
        "unity-yaml-automatic-document-range-parallelism-v4-capacity-slice-5";
    private const string ReportSchema =
        "unity-yaml-document-range-v4-capacity-admission-contract-report-v2";
    private const long AvailableStorageBytes = 1L * 1024 * 1024 * 1024;

    private readonly List<DocumentRangeV4CapacityAdmissionReceipt> receipts = new();
    private string corpusRoot = string.Empty;
    private string outputProjectRoot = string.Empty;
    private int sessionOrdinal;

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        outputProjectRoot = options.ProjectRoot;
        corpusRoot = options.CreateDocumentRangeV4CapacityAdmissionCorpusRunRoot();
        var fixtures = RunFixtures();
        var decision = fixtures.All(value => value.Passed)
            ? DocumentRangeV4CapacityAdmission.AdmittedDecision
            : "stop_document_range_v4_capacity_admission_contract_failure";
        var report = new DocumentRangeV4CapacityAdmissionContractReport(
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
            DocumentRangeV4ProfileCodec.StructuralLaneLimit,
            DocumentRangeV4CapacityAdmission.WorkerBufferMaximumBytes,
            DocumentRangeV4CapacityAdmission.IntegrityBufferMaximumBytes,
            decision,
            fixtures,
            receipts.ToArray(),
            "This generated-only suite validates process-wide fail-fast admission, the " +
            "fixed 32-lane capacity gate, complete logical and environmental budget " +
            "admission, independent worker and integrity ownership, the ready barrier, " +
            "the one-shot start gate, real LongRunning lane overlap, and rollback of " +
            "every construction and readiness fault. Parser and integrity hooks are " +
            "bounded lifecycle probes only; they do not parse source content, perform " +
            "the v4 integrity scan, semantically reduce or publish Facts, activate a " +
            "Provider profile, " +
            "call Unity or AssetDatabase, or use representative project evidence. " +
            "Generated generic inputs and reports remain below the selected output " +
            "project's Library/ResDB. Receipts contain no input path, source content, " +
            "or source/meta identity value. Structured root-cause precedence, rollback, " +
            "and terminal ownership are exercised separately by DocumentRangeV4Rollback.");
        var reportRoot = options.CreateDocumentRangeV4CapacityAdmissionReportRunRoot();
        DocumentRangeV4CapacityAdmissionContractReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range v4 capacity-admission fixtures: " +
            $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine(
            $"Report JSON: " +
            $"{Path.Combine(reportRoot, "document-range-v4-capacity-admission-report.json")}");
        Console.WriteLine(
            $"Report Markdown: " +
            $"{Path.Combine(reportRoot, "document-range-v4-capacity-admission-report.md")}");
        return fixtures.All(value => value.Passed) ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunFixtures()
    {
        return new (string Name, Action Test)[]
        {
            ("thirty_two_lanes_admit_without_clamp_or_fallback", ThirtyTwoLanesAdmit),
            ("thirty_three_lanes_fail_before_resource_activity", ThirtyThreeLanesFail),
            ("competing_process_session_fails_fast", CompetingSessionFailsFast),
            ("every_resource_construction_fault_rolls_back", ResourceFaultMatrixRollsBack),
            ("every_readiness_fault_starts_zero_parsers", ReadinessFaultsStartZero),
            ("pre_release_fault_never_opens_start_gate", PreReleaseFaultKeepsGateClosed),
            ("four_independent_lanes_really_overlap", FourIndependentLanesOverlap),
            ("working_set_headroom_is_a_hard_gate", WorkingSetIsHardGate),
            ("available_process_memory_is_a_hard_gate", AvailableMemoryIsHardGate),
            ("generated_storage_headroom_is_a_hard_gate", StorageIsHardGate),
            ("logical_budget_formula_is_complete", LogicalBudgetIsComplete),
            ("source_and_meta_remain_unchanged", InputsRemainUnchanged),
            ("receipts_exclude_path_content_and_identity", ReceiptsExcludeSourceDetails),
            ("repeated_attempts_leave_zero_session_artifacts", RepeatedAttemptsLeaveNoArtifacts)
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

    private void ThirtyTwoLanesAdmit()
    {
        var setup = CreateSetup("capacity-32", 32);
        var result = Execute(setup);
        var receipt = Record(result);
        RequireSuccessful(receipt, 32);
        Require(receipt.CapacityChecked && receipt.ResourcesReserved,
            "The 32-lane plan did not enter complete resource admission.");
        Require(receipt.WorkerContextCount == 32 && receipt.WorkerTaskCount == 32,
            "The 32-lane plan did not create one context and task per range.");
        Require(receipt.LaneClampCount == 0 && receipt.FallbackCount == 0 &&
            receipt.PlanMutationCount == 0,
            "The 32-lane plan was clamped, mutated, or sent to fallback.");
        RequireUnchanged(setup);
    }

    private void ThirtyThreeLanesFail()
    {
        var setup = CreateSetup("capacity-33", 33);
        var receipt = Record(Execute(setup));
        RequireFailure(receipt, DocumentRangeV4CapacityCodes.CapacityExceeded);
        Require(receipt.CapacityChecked && receipt.Budget == null,
            "The 33-lane plan crossed the structural capacity gate.");
        Require(receipt.WorkerContextCount == 0 && receipt.WorkerTaskCount == 0 &&
            receipt.StartedParserCount == 0 && receipt.StartGateReleaseCount == 0,
            "The 33-lane rejection created runtime work.");
        Require(receipt.LaneClampCount == 0 && receipt.FallbackCount == 0 &&
            receipt.FinalRangeCount == 33,
            "The 33-lane rejection hid or changed the final range count.");
        RequireTerminalCleanup(receipt);
        RequireUnchanged(setup);
    }

    private void CompetingSessionFailsFast()
    {
        var setup = CreateSetup("session-busy", 4);
        using var parserEntered = new ManualResetEventSlim(false);
        using var releaseParsers = new ManualResetEventSlim(false);
        var firstHooks = new DocumentRangeV4CapacityHooks(
            RunParser: (_, cancellationToken) =>
            {
                parserEntered.Set();
                releaseParsers.Wait(cancellationToken);
            });
        var firstTask = Task.Run(() => Execute(setup, firstHooks));
        try
        {
            Require(parserEntered.Wait(TimeSpan.FromSeconds(5)),
                "The first session did not enter a Parser lifecycle probe.");

            var second = Record(Execute(setup));
            RequireFailure(second, DocumentRangeV4CapacityCodes.SessionBusy);
            Require(!second.SessionLeaseAcquired && second.StartedParserCount == 0 &&
                second.WorkerContextCount == 0 && second.StartGateReleaseCount == 0,
                "The competing session waited or created runtime work.");
            RequireTerminalCleanup(second);
        }
        finally
        {
            releaseParsers.Set();
        }
        Require(firstTask.Wait(TimeSpan.FromSeconds(5)),
            "The admitted session did not finish after its probe was released.");
        var first = Record(firstTask.GetAwaiter().GetResult());
        RequireSuccessful(first, 4);
        RequireUnchanged(setup);
    }

    private void ResourceFaultMatrixRollsBack()
    {
        var setup = CreateSetup("resource-faults", 4);
        var points = Enum.GetValues<DocumentRangeV4CapacityFaultPoint>()
            .Where(value => (int)value <=
                (int)DocumentRangeV4CapacityFaultPoint.BeforeStartGateRelease)
            .Where(value => value is not (
                DocumentRangeV4CapacityFaultPoint.None or
                DocumentRangeV4CapacityFaultPoint.WorkerReadiness or
                DocumentRangeV4CapacityFaultPoint.IntegrityReadiness or
                DocumentRangeV4CapacityFaultPoint.BeforeStartGateRelease))
            .ToArray();
        foreach (var point in points)
        {
            var workerIndex = point.ToString().StartsWith(
                "Worker",
                StringComparison.Ordinal)
                    ? 1
                    : (int?)null;
            var receipt = Record(Execute(
                setup,
                fault: new DocumentRangeV4CapacityFaultInjection(
                    point,
                    workerIndex)));
            RequireFailure(
                receipt,
                DocumentRangeV4CapacityCodes.ResourceAdmissionFailed);
            Require(receipt.StartedParserCount == 0 &&
                receipt.StartGateReleaseCount == 0,
                $"Fault {point} started a Parser or released the gate.");
            Require(receipt.ErrorMessage?.Contains(
                point.ToString(),
                StringComparison.Ordinal) == true,
                $"Fault {point} is not locatable in its receipt.");
            RequireTerminalCleanup(receipt);
        }
        RequireUnchanged(setup);
    }

    private void ReadinessFaultsStartZero()
    {
        var setup = CreateSetup("readiness-faults", 4);
        foreach (var fault in new[]
        {
            new DocumentRangeV4CapacityFaultInjection(
                DocumentRangeV4CapacityFaultPoint.WorkerReadiness,
                WorkerIndex: 2),
            new DocumentRangeV4CapacityFaultInjection(
                DocumentRangeV4CapacityFaultPoint.IntegrityReadiness)
        })
        {
            var receipt = Record(Execute(setup, fault: fault));
            RequireFailure(receipt, DocumentRangeV4CapacityCodes.WorkerStartFailed);
            Require(receipt.ResourcesReserved && receipt.WorkerTaskCount == 4,
                "A readiness fixture did not begin from complete resource admission.");
            Require(receipt.StartedParserCount == 0 &&
                receipt.StartGateReleaseCount == 0,
                "A readiness failure started a Parser or released the gate.");
            RequireTerminalCleanup(receipt);
        }
        RequireUnchanged(setup);
    }

    private void PreReleaseFaultKeepsGateClosed()
    {
        var setup = CreateSetup("pre-release-fault", 4);
        var receipt = Record(Execute(
            setup,
            fault: new DocumentRangeV4CapacityFaultInjection(
                DocumentRangeV4CapacityFaultPoint.BeforeStartGateRelease)));
        RequireFailure(receipt, DocumentRangeV4CapacityCodes.WorkerStartFailed);
        Require(receipt.ReadyWorkerCount == 4 && receipt.Integrity.Ready,
            "The pre-release fixture did not reach the complete ready barrier.");
        Require(receipt.StartGateReleaseCount == 0 &&
            receipt.StartedParserCount == 0,
            "The pre-release fault opened the gate.");
        RequireTerminalCleanup(receipt);
        RequireUnchanged(setup);
    }

    private void FourIndependentLanesOverlap()
    {
        const int laneCount = 4;
        var setup = CreateSetup("four-lane-overlap", laneCount);
        var ownership = new ConcurrentBag<DocumentRangeV4WorkerOwnershipSnapshot>();
        using var allEntered = new ManualResetEventSlim(false);
        using var releaseLanes = new ManualResetEventSlim(false);
        var enteredCount = 0;
        var hooks = new DocumentRangeV4CapacityHooks(
            OnWorkerReady: ownership.Add,
            RunParser: (_, cancellationToken) =>
            {
                if (Interlocked.Increment(ref enteredCount) == laneCount)
                {
                    allEntered.Set();
                }
                releaseLanes.Wait(cancellationToken);
            });
        var execution = Task.Run(() => Execute(setup, hooks));
        try
        {
            Require(allEntered.Wait(TimeSpan.FromSeconds(5)),
                "The independent Parser lifecycle probes did not overlap.");
        }
        finally
        {
            releaseLanes.Set();
        }
        Require(execution.Wait(TimeSpan.FromSeconds(5)),
            "The overlapping Parser lifecycle probes did not finish.");
        var receipt = Record(execution.GetAwaiter().GetResult());
        RequireSuccessful(receipt, laneCount);
        Require(receipt.MaximumConcurrentParserLanes == laneCount &&
            receipt.UniqueWorkerThreadCount == laneCount,
            "The four Parser lifecycle probes did not overlap on independent threads.");
        Require(ownership.Count == laneCount,
            "The ready barrier did not expose every worker ownership snapshot.");
        RequireUnique(ownership.Select(value => value.SourceStreamOwner), laneCount, "streams");
        RequireUnique(ownership.Select(value => value.SourceHandleOwner), laneCount, "handles");
        RequireUnique(ownership.Select(value => value.RangeReaderOwner), laneCount, "readers");
        RequireUnique(ownership.Select(value => value.ParserOwner), laneCount, "Parsers");
        RequireUnique(ownership.Select(value => value.ProviderOwner), laneCount, "Providers");
        RequireUnique(ownership.Select(value => value.BufferOwner), laneCount, "buffers");
        RequireUnique(ownership.Select(value => value.LocalBatchOwner), laneCount, "batches");
        RequireUnique(ownership.Select(value => value.SpillLedgerOwner), laneCount, "spill ledgers");
        RequireUnique(ownership.Select(value => value.ResultOwner), laneCount, "results");
        RequireUnique(ownership.Select(value => value.CancellationOwner), laneCount,
            "cancellation registrations");
        RequireUnique(ownership.Select(value => value.TerminalReceiptOwner), laneCount,
            "terminal receipts");
        RequireUnique(ownership.Select(value => value.ResourceLedgerOwner), laneCount,
            "resource ledgers");
        foreach (var snapshot in ownership)
        {
            var reader = (DocumentRangeV4RangeReaderLease)snapshot.RangeReaderOwner;
            Require(ReferenceEquals(reader.SourceHandle, snapshot.SourceHandleOwner) &&
                ReferenceEquals(reader.Buffer, snapshot.BufferOwner),
                "A range reader does not own its lane-local handle and buffer.");
        }
        Require(receipt.Workers.All(value =>
                !string.Equals(
                    value.SourceHandleOwnerId,
                    receipt.Integrity.SourceHandleOwnerId,
                    StringComparison.Ordinal) &&
                !string.Equals(
                    value.BufferOwnerId,
                    receipt.Integrity.BufferOwnerId,
                    StringComparison.Ordinal)),
            "The integrity lane shares a handle or buffer identity with a Parser lane.");
        Require(receipt.SharedDataPathQueueCount == 0 &&
            receipt.SharedDataPathAggregatorCount == 0 &&
            receipt.SharedDataPathParserCount == 0 &&
            receipt.SharedDataPathProviderCount == 0 &&
            receipt.SharedDataPathStreamCount == 0 &&
            receipt.SharedDataPathBufferCount == 0 &&
            receipt.SharedDataPathBatchCount == 0 &&
            receipt.SharedDataPathSpillCount == 0 &&
            receipt.SharedDataPathLockCount == 0 &&
            receipt.SharedDataPathSemaphoreCount == 0 &&
            receipt.PeerWaitCount == 0,
            "The admitted Parser data paths expose shared mutable ownership.");
        RequireUnchanged(setup);
    }

    private void WorkingSetIsHardGate()
    {
        var setup = CreateSetup("working-set-gate", 4);
        var probe = new FixedResourceProbe(
            setup.ActiveProfile.Profile.MaximumProcessWorkingSetBytes,
            AvailableStorageBytes);
        var receipt = Record(Execute(setup, resourceProbe: probe));
        RequireFailure(receipt, DocumentRangeV4CapacityCodes.ResourceAdmissionFailed);
        Require(receipt.Budget != null &&
            receipt.Budget.ProjectedWorkingSetBytes >
                receipt.Budget.MaximumProcessWorkingSetBytes,
            "The Working Set rejection did not expose its complete projection.");
        Require(receipt.WorkerContextCount == 0 && receipt.StartedParserCount == 0,
            "The Working Set failure created a worker.");
        RequireTerminalCleanup(receipt);
        RequireUnchanged(setup);
    }

    private void AvailableMemoryIsHardGate()
    {
        var setup = CreateSetup("available-memory-gate", 4);
        foreach (var availableMemory in new[]
        {
            0L,
            setup.ActiveProfile.Profile.MaximumProcessWorkingSetBytes - 1
        })
        {
            var probe = new FixedResourceProbe(
                ObservedWorkingSetBytes: 0,
                AvailableStorageBytes: AvailableStorageBytes,
                AvailableProcessMemoryBytes: availableMemory);
            var receipt = Record(Execute(setup, resourceProbe: probe));
            RequireFailure(receipt, DocumentRangeV4CapacityCodes.ResourceAdmissionFailed);
            Require(receipt.Budget != null &&
                receipt.Budget.MaximumProcessWorkingSetBytes >
                    receipt.Budget.AvailableProcessMemoryBytes,
                "The process-memory rejection did not expose both hard limits.");
            Require(receipt.WorkerContextCount == 0 && receipt.StartedParserCount == 0,
                "The process-memory failure created a worker.");
            RequireTerminalCleanup(receipt);
        }
        RequireUnchanged(setup);
    }

    private void StorageIsHardGate()
    {
        var setup = CreateSetup("storage-gate", 4);
        var probe = new FixedResourceProbe(
            ObservedWorkingSetBytes: 0,
            AvailableStorageBytes: setup.ActiveProfile.Profile.MaximumSessionSpillBytes - 1);
        var receipt = Record(Execute(setup, resourceProbe: probe));
        RequireFailure(receipt, DocumentRangeV4CapacityCodes.ResourceAdmissionFailed);
        Require(receipt.Budget != null &&
            receipt.Budget.AvailableGeneratedStorageBytes <
                receipt.Budget.ReservedSessionSpillBytes,
            "The generated-storage rejection did not expose its complete reservation.");
        Require(receipt.WorkerContextCount == 0 && receipt.StartedParserCount == 0,
            "The generated-storage failure created a worker.");
        RequireTerminalCleanup(receipt);
        RequireUnchanged(setup);
    }

    private void LogicalBudgetIsComplete()
    {
        const int laneCount = 4;
        var setup = CreateSetup("logical-budget", laneCount);
        var receipt = Record(Execute(setup));
        RequireSuccessful(receipt, laneCount);
        var budget = receipt.Budget ?? throw new InvalidOperationException(
            "A successful capacity admission omitted its budget receipt.");
        Require(budget.LaneReservationBytes ==
            checked(budget.PerLaneReservationBytes * laneCount),
            "The lane reservation does not include every final range.");
        Require(budget.SharedReservationBytes == checked(
            budget.CoordinatorReservationBytes +
            budget.IntegrityReservationBytes +
            budget.ReductionReservationBytes),
            "The shared reservation omitted a required owner.");
        Require(budget.TotalLogicalReservationBytes == checked(
            budget.LaneReservationBytes + budget.SharedReservationBytes),
            "The total logical reservation does not reconcile.");
        Require(budget.ProjectedWorkingSetBytes == checked(
            budget.ObservedWorkingSetBytes + budget.TotalLogicalReservationBytes),
            "The projected Working Set does not include the logical reservation.");
        Require(budget.WorkerBufferBytes <=
                DocumentRangeV4CapacityAdmission.WorkerBufferMaximumBytes &&
            budget.IntegrityBufferBytes <=
                DocumentRangeV4CapacityAdmission.IntegrityBufferMaximumBytes,
            "An admitted buffer exceeded its engine bound.");
        RequireUnchanged(setup);
    }

    private void InputsRemainUnchanged()
    {
        var setup = CreateSetup("immutable-inputs", 4);
        Record(Execute(setup));
        Record(Execute(
            setup,
            fault: new DocumentRangeV4CapacityFaultInjection(
                DocumentRangeV4CapacityFaultPoint.WorkerProvider,
                WorkerIndex: 2)));
        RequireUnchanged(setup);
    }

    private void ReceiptsExcludeSourceDetails()
    {
        var setup = CreateSetup("receipt-redaction", 4);
        var receipt = Record(Execute(setup));
        var json = JsonSerializer.Serialize(
            receipt,
            new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            });
        foreach (var forbidden in new[]
        {
            setup.Source.SourcePath,
            setup.Source.MetaPath,
            setup.Source.Marker,
            setup.Source.MetaGuid,
            setup.LockedIdentity.FileId ?? string.Empty
        }.Where(value => !string.IsNullOrEmpty(value)))
        {
            Require(!json.Contains(forbidden, StringComparison.OrdinalIgnoreCase),
                "A capacity-admission receipt exposed an input path, content, or identity.");
        }
        RequireUnchanged(setup);
    }

    private void RepeatedAttemptsLeaveNoArtifacts()
    {
        var setup = CreateSetup("repeated-cleanup", 4);
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var receipt = attempt == 1
                ? Record(Execute(
                    setup,
                    fault: new DocumentRangeV4CapacityFaultInjection(
                        DocumentRangeV4CapacityFaultPoint.IntegrityTask)))
                : Record(Execute(setup));
            RequireTerminalCleanup(receipt);
        }
        var sessionsRoot = Path.Combine(
            outputProjectRoot,
            "Library",
            "ResDB",
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "capacity-admission",
            "sessions");
        Require(!Directory.Exists(sessionsRoot) ||
            !Directory.EnumerateFileSystemEntries(sessionsRoot).Any(),
            "Repeated attempts left an owned generated session directory.");
        RequireUnchanged(setup);
    }

    private DocumentRangeV4CapacityAdmissionResult Execute(
        CapacitySetup setup,
        DocumentRangeV4CapacityHooks? hooks = null,
        DocumentRangeV4CapacityFaultInjection? fault = null,
        IDocumentRangeV4CapacityResourceProbe? resourceProbe = null,
        IReadOnlyList<DocumentRangeV4CapacityFaultInjection>? faults = null,
        CancellationToken cancellationToken = default)
    {
        var sessionId = $"generated-{Interlocked.Increment(ref sessionOrdinal):D4}";
        var request = new DocumentRangeV4CapacityRequest(
            setup.Plan,
            setup.ActiveProfile,
            setup.Source.SourcePath,
            setup.LockedIdentity,
            outputProjectRoot,
            sessionId,
            hooks,
            fault,
            faults);
        var admission = new DocumentRangeV4CapacityAdmission(
            resourceProbe ?? new FixedResourceProbe(
                ObservedWorkingSetBytes: 0,
                AvailableStorageBytes));
        return admission.Execute(request, cancellationToken);
    }

    private DocumentRangeV4CapacityAdmissionReceipt Record(
        DocumentRangeV4CapacityAdmissionResult result)
    {
        receipts.Add(result.Receipt);
        return result.Receipt;
    }

    private CapacitySetup CreateSetup(string name, int rangeCount)
    {
        const int rangeBytes = 128;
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
            LogicalProbeBytes: 0,
            UniqueProbeBytes: 0,
            MaximumSingleProbeBytes: 0,
            Array.Empty<DocumentRangeV4BoundaryProbeReceipt>(),
            ranges,
            HashToken(name + ":plan"));
        var lockedIdentity = WindowsFileIdentity.CapturePath(source.SourcePath);
        return new CapacitySetup(
            source,
            active,
            plan,
            lockedIdentity,
            Snapshot(source));
    }

    private GeneratedSource CreateSource(string name, int rangeCount, int rangeBytes)
    {
        var directory = Path.Combine(corpusRoot, name);
        Directory.CreateDirectory(directory);
        var sourcePath = Path.Combine(directory, "generated-source.unity");
        var metaPath = sourcePath + ".meta";
        var marker = $"generated-capacity-marker-{name}";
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
                        "A generated capacity document started at the wrong offset.");
                }
                var document = Encoding.UTF8.GetBytes(
                    $"--- !u!1 &{index + 1}\nG: {{m: {marker}}}\n");
                stream.Write(document);
                PadTo(stream, checked((long)(index + 1) * rangeBytes));
            }
            File.WriteAllBytes(sourcePath, stream.ToArray());
        }
        const string metaGuid = "22222222222222222222222222222222";
        File.WriteAllText(
            metaPath,
            $"fileFormatVersion: 2\nguid: {metaGuid}\n",
            new UTF8Encoding(false, true));
        return new GeneratedSource(
            sourcePath,
            metaPath,
            checked((long)rangeCount * rangeBytes),
            firstDocumentStart,
            marker,
            metaGuid);
    }

    private static void PadTo(Stream stream, long targetPosition)
    {
        var remaining = checked(targetPosition - stream.Position);
        Require(remaining >= 2,
            "A generated capacity document exceeded its fixed interval.");
        var padding = new byte[checked((int)remaining)];
        padding[0] = (byte)'#';
        Array.Fill(padding, (byte)'x', 1, padding.Length - 2);
        padding[^1] = (byte)'\n';
        stream.Write(padding);
    }

    private static DocumentRangeV4ActiveProfile CreateActiveProfile(long targetRangeBytes)
    {
        var candidate = new DocumentRangeV4ProfileCandidate(
            DocumentRangeV4ProfileCodec.ProfileSchema,
            DocumentRangeV4ProfileCodec.ContractIdentity,
            "generated-capacity-admission-fixture",
            ProfileVersion: 1,
            Enabled: true,
            targetRangeBytes,
            BoundarySearchBeforeBytes: 32,
            BoundarySearchAfterBytes: 32,
            SmallTailBytes: 64,
            MaximumMergedRangeBytes: 192,
            DeadlineMilliseconds: 30_000,
            MaximumProcessWorkingSetBytes: 64L * 1024 * 1024,
            MaximumSessionSpillBytes: 8L * 1024 * 1024,
            WorkerBatchTargetBytes: 1_024,
            WorkerBatchItemLimit: 64,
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
            "The generated capacity-admission profile did not promote.");
        return store.Active ?? throw new InvalidOperationException(
            "The promoted capacity-admission profile is unavailable.");
    }

    private static void RequireSuccessful(
        DocumentRangeV4CapacityAdmissionReceipt receipt,
        int expectedLanes)
    {
        Require(receipt.Success &&
            string.Equals(
                receipt.Decision,
                DocumentRangeV4CapacityAdmission.AdmittedDecision,
                StringComparison.Ordinal),
            "Capacity admission did not return its success decision.");
        Require(receipt.FinalRangeCount == expectedLanes &&
            receipt.ReadyWorkerCount == expectedLanes &&
            receipt.StartedParserCount == expectedLanes &&
            receipt.CompletedWorkerCount == expectedLanes,
            "Capacity admission did not execute every final range exactly once.");
        Require(receipt.StartGateReleaseCount == 1 &&
            receipt.EarlyParserStartCount == 0,
            "The successful admission violated the one-shot start gate.");
        Require(
            receipt.Integrity is
            {
                Created: true,
                Ready: true,
                Started: true,
                Completed: true
            },
            "The independent integrity lifecycle did not cross the same ready barrier.");
        Require(!receipt.FreshnessFailureExposed &&
            receipt.ActiveGenerationPreserved && receipt.CommittedFactCount == 0,
            "The capacity-only slice changed publication state.");
        RequireTerminalCleanup(receipt);
    }

    private static void RequireFailure(
        DocumentRangeV4CapacityAdmissionReceipt receipt,
        string expectedCode)
    {
        Require(!receipt.Success &&
            string.Equals(receipt.ErrorCode, expectedCode, StringComparison.Ordinal),
            $"Expected {expectedCode}, received {receipt.ErrorCode ?? "<none>"}.");
        Require(receipt.CommittedFactCount == 0 &&
            receipt.ActiveGenerationPreserved && receipt.FreshnessFailureExposed,
            "A failed admission did not preserve publication and freshness semantics.");
    }

    private static void RequireTerminalCleanup(
        DocumentRangeV4CapacityAdmissionReceipt receipt)
    {
        Require(receipt.JoinedWorkerCount == receipt.WorkerTaskCount,
            "Not every created worker task was joined.");
        Require(receipt.DisposedWorkerCount == receipt.WorkerContextCount,
            "Not every created worker context was disposed.");
        Require(receipt.Workers.All(value => value.Resources.Balanced) &&
            receipt.Integrity.Resources.Balanced && receipt.Resources.Balanced,
            "A terminal resource ledger is unbalanced.");
        Require(receipt.OutstandingGeneratedArtifactCount == 0 &&
            receipt.CleanupErrorCount == 0,
            "An admission attempt left generated artifacts or cleanup errors.");
        Require(receipt.StateHistory.Count > 0 &&
            string.Equals(receipt.StateHistory[^1], "disposed", StringComparison.Ordinal),
            "An admission attempt did not reach terminal disposal.");
    }

    private static void RequireUnique(
        IEnumerable<object> values,
        int expected,
        string ownershipName)
    {
        Require(values.Distinct(ReferenceEqualityComparer.Instance).Count() == expected,
            $"Worker-local {ownershipName} are not reference-distinct.");
    }

    private static void RequireUnchanged(CapacitySetup setup)
    {
        Require(Snapshot(setup.Source) == setup.Before,
            "Capacity admission modified the generated source or meta input.");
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
        long FirstDocumentStart,
        string Marker,
        string MetaGuid);

    private sealed record CapacitySetup(
        GeneratedSource Source,
        DocumentRangeV4ActiveProfile ActiveProfile,
        DocumentRangeV4Plan Plan,
        FileSignature LockedIdentity,
        ImmutablePairSnapshot Before);

    private sealed record ImmutableFileSnapshot(
        long Length,
        long LastWriteTimeUtcTicks,
        string Sha256);

    private sealed record ImmutablePairSnapshot(
        ImmutableFileSnapshot Source,
        ImmutableFileSnapshot Meta);
}
