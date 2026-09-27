using System.ComponentModel;
using System.Diagnostics;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal sealed class ExternalControlStore
{
    private readonly ProjectServicePaths projectPaths;
    private readonly IExternalControlAtomicReplace atomicReplace;

    public ExternalControlStore(
        ProjectServicePaths projectPaths,
        string? controlRootOverride = null,
        IExternalControlAtomicReplace? atomicReplace = null)
    {
        this.projectPaths = projectPaths ?? throw new ArgumentNullException(nameof(projectPaths));
        this.atomicReplace = atomicReplace ?? SystemExternalControlAtomicReplace.Instance;
        Paths = new ExternalControlPaths(projectPaths, controlRootOverride);
    }

    public ExternalControlPaths Paths { get; }

    public ProjectServicePaths ProjectPaths => projectPaths;

    internal IExternalControlAtomicReplace AtomicReplace => atomicReplace;

    public ExternalProjectConfiguration ReadConfiguration()
    {
        return ExternalControlProtocol.ReadCanonical<ExternalProjectConfiguration>(
            Paths,
            Paths.ConfigurationPath,
            "external project configuration",
            value => value.Validate(projectPaths.ProjectRoot));
    }

    public ExternalEditorSession? ReadEditorSession(
        ExternalProjectConfiguration configuration)
    {
        if (!File.Exists(Paths.EditorSessionPath))
        {
            return null;
        }

        return ExternalControlProtocol.ReadCanonical<ExternalEditorSession>(
            Paths,
            Paths.EditorSessionPath,
            "external Editor session",
            value => value.Validate(configuration));
    }

    public ExternalEditorCommand? PeekCommand(
        ExternalCommandSlot slot,
        ExternalProjectConfiguration configuration)
    {
        var claimPath = Paths.GetClaimPath(slot);
        if (File.Exists(claimPath))
        {
            var claim = ReadCommand(slot, claimPath, "external command claim", configuration);
            var ack = ReadAck(slot, configuration);
            if (slot != ExternalCommandSlot.Index &&
                ack != null && ack.CommandId == claim.CommandId)
            {
                DeleteClaim(claimPath);
            }
            else
            {
                return claim;
            }
        }

        var requestPath = Paths.GetRequestPath(slot);
        return File.Exists(requestPath)
            ? ReadCommand(slot, requestPath, "external Editor command", configuration)
            : null;
    }

    public ExternalEditorCommand? TryClaim(
        ExternalCommandSlot slot,
        ExternalProjectConfiguration configuration)
    {
        var existing = PeekCommand(slot, configuration);
        if (existing == null)
        {
            return null;
        }

        var claimPath = Paths.GetClaimPath(slot);
        if (File.Exists(claimPath))
        {
            return existing;
        }

        if (existing.Slot != slot)
        {
            throw new ProjectServiceContractException(
                "external_command_slot_mismatch",
                "External Editor command is stored in the wrong fixed slot.");
        }

        var requestPath = Paths.GetRequestPath(slot);
        var claimsRoot = Paths.RequireOwned(Paths.ClaimsRoot, "external claims root");
        Directory.CreateDirectory(claimsRoot);
        Paths.RequireOwned(claimsRoot, "external claims root");
        try
        {
            File.Move(requestPath, claimPath);
        }
        catch (IOException) when (File.Exists(claimPath))
        {
            return ReadCommand(slot, claimPath, "external command claim", configuration);
        }
        catch (FileNotFoundException)
        {
            return null;
        }

        return ReadCommand(slot, claimPath, "external command claim", configuration);
    }

    public void CompleteClaim(
        ExternalEditorCommand command,
        ExternalProjectConfiguration configuration,
        string disposition,
        DateTimeOffset completedUtc,
        string errorCode = "",
        string errorMessage = "")
    {
        var ack = PublishClaimAck(
            command,
            configuration,
            disposition,
            completedUtc,
            errorCode,
            errorMessage);
        RetireClaim(command, configuration, ack);
    }

    public ExternalCommandAck PublishClaimAck(
        ExternalEditorCommand command,
        ExternalProjectConfiguration configuration,
        string disposition,
        DateTimeOffset completedUtc,
        string errorCode = "",
        string errorMessage = "")
    {
        ArgumentNullException.ThrowIfNull(command);
        command.Validate(configuration);
        var claimPath = Paths.GetClaimPath(command.Slot);
        if (!File.Exists(claimPath))
        {
            throw new ProjectServiceContractException(
                "external_command_claim_missing",
                "The external command claim disappeared before acknowledgement.");
        }

        var persisted = ReadCommand(
            command.Slot,
            claimPath,
            "external command claim",
            configuration);
        if (persisted.CommandId != command.CommandId)
        {
            throw new ProjectServiceContractException(
                "external_command_claim_drift",
                "The external command claim identity changed.");
        }

        var ack = new ExternalCommandAck(
            ExternalControlProtocol.AckSchema,
            command.Command,
            command.CommandId,
            ExternalControlProtocol.FormatUtc(completedUtc),
            configuration.ConfigurationHash,
            disposition,
            errorCode,
            errorMessage,
            configuration.InstanceId,
            configuration.PackageVersion,
            configuration.ProjectId);
        ack.Validate(configuration);
        var existingAck = ReadAck(command.Slot, configuration);
        if (existingAck != null && existingAck.CommandId == command.CommandId)
        {
            if (!AckMatchesTerminal(existingAck, ack))
            {
                throw new ProjectServiceContractException(
                    "external_command_ack_drift",
                    "The existing acknowledgement disagrees with the recovered terminal result.");
            }

            return existingAck;
        }

        ExternalControlProtocol.WriteCanonical(
            Paths,
            Paths.GetAckPath(command.Slot),
            ack,
            replace: true,
            atomicReplace);
        return ack;
    }

    public void RetireClaim(
        ExternalEditorCommand command,
        ExternalProjectConfiguration configuration,
        ExternalCommandAck expectedAck)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(expectedAck);
        command.Validate(configuration);
        expectedAck.Validate(configuration);
        var claimPath = Paths.GetClaimPath(command.Slot);
        if (!File.Exists(claimPath))
        {
            return;
        }

        var persisted = ReadCommand(
            command.Slot,
            claimPath,
            "external command claim",
            configuration);
        if (persisted.CommandId != command.CommandId)
        {
            throw new ProjectServiceContractException(
                "external_command_claim_drift",
                "The external command claim identity changed before retirement.");
        }

        var persistedAck = ReadAck(command.Slot, configuration)
            ?? throw new ProjectServiceContractException(
                "external_command_ack_missing",
                "The durable acknowledgement is missing before claim retirement.");
        if (!AckMatchesTerminal(persistedAck, expectedAck))
        {
            throw new ProjectServiceContractException(
                "external_command_ack_drift",
                "The durable acknowledgement changed before claim retirement.");
        }

        DeleteClaim(claimPath);
    }

    public ExternalCommandAck? ReadAck(
        ExternalCommandSlot slot,
        ExternalProjectConfiguration configuration)
    {
        var path = Paths.GetAckPath(slot);
        if (!File.Exists(path))
        {
            return null;
        }

        var ack = ExternalControlProtocol.ReadCanonical<ExternalCommandAck>(
            Paths,
            path,
            "external command acknowledgement",
            value => value.Validate(configuration));
        if (ExternalControlProtocol.GetSlot(ack.Command) != slot)
        {
            throw new ProjectServiceContractException(
                "external_ack_slot_mismatch",
                "External command acknowledgement is stored in the wrong fixed slot.");
        }

        return ack;
    }

    public void WriteStatus(
        ExternalServiceStatus status,
        ExternalProjectConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(status);
        status.Validate(configuration);
        ExternalControlProtocol.WriteCanonical(
            Paths,
            Paths.ServiceStatusPath,
            status,
            replace: true,
            atomicReplace);
    }

    public ExternalServiceStatus? ReadStatus(
        ExternalProjectConfiguration configuration)
    {
        if (!File.Exists(Paths.ServiceStatusPath))
        {
            return null;
        }

        return ExternalControlProtocol.ReadCanonical<ExternalServiceStatus>(
            Paths,
            Paths.ServiceStatusPath,
            "external Project Service status",
            value => value.Validate(configuration));
    }

    private ExternalEditorCommand ReadCommand(
        ExternalCommandSlot slot,
        string path,
        string description,
        ExternalProjectConfiguration configuration)
    {
        var command = ExternalControlProtocol.ReadCanonical<ExternalEditorCommand>(
            Paths,
            path,
            description,
            value => value.Validate(configuration));
        if (command.Slot != slot)
        {
            throw new ProjectServiceContractException(
                "external_command_slot_mismatch",
                "External Editor command is stored in the wrong fixed slot.");
        }

        return command;
    }

    private void DeleteClaim(string claimPath)
    {
        var fullPath = Paths.RequireOwned(claimPath, "external command claim");
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private static bool AckMatchesTerminal(
        ExternalCommandAck existing,
        ExternalCommandAck expected)
    {
        return existing.Command == expected.Command &&
            existing.CommandId == expected.CommandId &&
            existing.ConfigHash == expected.ConfigHash &&
            existing.Disposition == expected.Disposition &&
            existing.ErrorCode == expected.ErrorCode &&
            existing.ErrorMessage == expected.ErrorMessage &&
            existing.InstanceId == expected.InstanceId &&
            existing.PackageVersion == expected.PackageVersion &&
            existing.ProjectId == expected.ProjectId;
    }
}

internal interface IExternalControlClock
{
    DateTimeOffset UtcNow { get; }
}

internal sealed class SystemExternalControlClock : IExternalControlClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

internal interface IExternalEditorProcessProbe
{
    bool Matches(long processId, long processStartUnixMilliseconds);
}

internal sealed class SystemExternalEditorProcessProbe : IExternalEditorProcessProbe
{
    public bool Matches(long processId, long processStartUnixMilliseconds)
    {
        if (processId is < 1 or > int.MaxValue || processStartUnixMilliseconds < 1)
        {
            return false;
        }

        try
        {
            using var candidate = Process.GetProcessById(checked((int)processId));
            return !candidate.HasExited &&
                new DateTimeOffset(candidate.StartTime.ToUniversalTime())
                    .ToUnixTimeMilliseconds() == processStartUnixMilliseconds;
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidOperationException or
            NotSupportedException or Win32Exception)
        {
            return false;
        }
    }
}

internal interface IExternalWorkerProcessProbe
{
    bool Matches(long processId, long processStartUtcTicks);
}

internal sealed class SystemExternalWorkerProcessProbe : IExternalWorkerProcessProbe
{
    public bool Matches(long processId, long processStartUtcTicks)
    {
        if (processId is < 1 or > int.MaxValue || processStartUtcTicks <= 0)
        {
            return false;
        }

        try
        {
            using var candidate = Process.GetProcessById(checked((int)processId));
            return !candidate.HasExited &&
                candidate.StartTime.ToUniversalTime().Ticks == processStartUtcTicks;
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidOperationException or
            NotSupportedException or Win32Exception)
        {
            return false;
        }
    }
}

internal sealed record ExternalControlAdapterSnapshot(
    ProjectServiceSnapshot Service,
    string? ActiveIndexCommandId,
    string? ActiveIndexCommand,
    string? ActiveGeneration,
    bool EditorOpen,
    bool EditorClosing,
    string WorkerPhase,
    string LastError);

internal sealed class ExternalProjectServiceAdapter
{
    private readonly ExternalControlStore store;
    private readonly ExternalProjectConfiguration configuration;
    private readonly ProjectServiceCoordinator coordinator;
    private readonly ProductionExecutionProfileActivationProcessor profileActivationProcessor;
    private readonly IExternalControlClock clock;
    private readonly IExternalEditorProcessProbe editorProcessProbe;
    private readonly IExternalWorkerProcessProbe workerProcessProbe;
    private readonly IndexLifecycleServiceIdentity serviceIdentity;
    private readonly IIndexJobMonotonicClock timingClock;
    private readonly Stopwatch elapsed = Stopwatch.StartNew();
    private readonly Process process = Process.GetCurrentProcess();

    private ExternalEditorCommand? activeIndexCommand;
    private string? activeInternalJobId;
    private ServiceIndexJobTimingSession? activeJobTiming;
    private string? activeGeneration;
    private string? editorSessionId;
    private string? editorSessionHash;
    private long editorSessionSequence = -1;
    private bool editorOpen;
    private bool editorClosing;
    private string workerPhase = "none";
    private string lastError = "";
    private long processedRecords;
    private long totalRecords;
    private long assetCount;
    private long edgeCount;
    private long databaseBytes;

    public ExternalProjectServiceAdapter(
        ExternalControlStore store,
        string? activeGeneration = null,
        IExternalControlClock? clock = null,
        IExternalEditorProcessProbe? editorProcessProbe = null,
        IExternalWorkerProcessProbe? workerProcessProbe = null,
        IndexLifecycleServiceIdentity? serviceIdentity = null,
        IIndexJobMonotonicClock? timingClock = null)
    {
        this.store = store ?? throw new ArgumentNullException(nameof(store));
        configuration = store.ReadConfiguration();
        this.activeGeneration = activeGeneration;
        if (activeGeneration != null)
        {
            ExternalControlProtocol.RequireUuidV4(activeGeneration, nameof(activeGeneration));
        }

        coordinator = new ProjectServiceCoordinator(
            initialized: true,
            hasCompleteActiveIndex: activeGeneration != null);
        this.clock = clock ?? new SystemExternalControlClock();
        this.editorProcessProbe = editorProcessProbe ?? new SystemExternalEditorProcessProbe();
        this.workerProcessProbe = workerProcessProbe ?? new SystemExternalWorkerProcessProbe();
        this.serviceIdentity = serviceIdentity ?? IndexLifecycleServiceIdentity.Current();
        this.timingClock = timingClock ?? SystemIndexJobMonotonicClock.Instance;
        ExternalControlProtocol.RequireCanonicalText(
            this.serviceIdentity.LaunchId,
            "service_launch_id",
            256,
            allowEmpty: false);
        ExternalControlProtocol.RequireSafe(
            this.serviceIdentity.ProcessId,
            "service_process_id",
            positive: true);
        if (this.serviceIdentity.ProcessStartUtcTicks <= 0)
        {
            throw new ProjectServiceContractException(
                "service_launch_identity_invalid",
                "Service process start identity must be positive.");
        }
        profileActivationProcessor = new ProductionExecutionProfileActivationProcessor(
            new ProductionExecutionProfileActivationChannel(store),
            new ProductionExecutionProfileStore(store.ProjectPaths),
            configuration,
            this.clock);
    }

    public ExternalProjectConfiguration Configuration => configuration;

    public void RecordWorkerLaunched(
        string commandOrInternalJobId,
        IndexWorkerLaunchObservation observation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(commandOrInternalJobId);
        var jobId = "job-" + Guid.Parse(commandOrInternalJobId).ToString("N");
        var workerPaths = new IndexWorkerPaths(store.ProjectPaths, jobId);
        if (File.Exists(workerPaths.RequestPath))
        {
            var request = IndexWorkerProtocol.ReadRequest(
                store.ProjectPaths,
                workerPaths.RequestPath);
            if (request.WorkerLaunchId != observation.LaunchId)
            {
                throw new ProjectServiceContractException(
                    "index_worker_launch_identity_mismatch",
                    "Worker launch observation does not match the source-bound request identity.");
            }
        }
        else
        {
            var fastPaths = new SourceEpochWorkerPaths(store.ProjectPaths, jobId);
            if (File.Exists(fastPaths.HandoffPath))
            {
                var handoff = IndexWorkerProtocol.ReadFastHandoff(
                    store.ProjectPaths,
                    fastPaths.HandoffPath).Handoff;
                if (handoff.WorkerLaunchId != observation.LaunchId)
                {
                    throw new ProjectServiceContractException(
                        "index_worker_launch_identity_mismatch",
                        "Fast Worker launch observation does not match the source-bound handoff.");
                }
            }
        }

        _ = new IndexLifecycleReceiptStore(store.ProjectPaths, jobId, store.AtomicReplace)
            .MarkWorkerLaunched(configuration, observation);
        if (activeJobTiming?.JobId == jobId)
        {
            activeJobTiming.EnterWorkerWait();
        }
    }

    public void RecordDuplicateWorkerLaunchRejected(string commandOrInternalJobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(commandOrInternalJobId);
        var jobId = "job-" + Guid.Parse(commandOrInternalJobId).ToString("N");
        _ = new IndexLifecycleReceiptStore(store.ProjectPaths, jobId, store.AtomicReplace)
            .MarkDuplicateLaunchRejected(configuration);
    }

    public bool TryRecoverTerminalIndex(RecoveredIndexWorkerResult recovered)
    {
        ArgumentNullException.ThrowIfNull(recovered);
        if (activeInternalJobId != null)
        {
            return false;
        }

        var claim = store.PeekCommand(ExternalCommandSlot.Index, configuration);
        if (claim == null)
        {
            return false;
        }

        var expectedJobId = "job-" + Guid.Parse(claim.CommandId).ToString("N");
        if (recovered.Request.JobId != expectedJobId ||
            recovered.Result.JobId != expectedJobId ||
            recovered.Request.Generation != recovered.Result.Generation)
        {
            throw new ProjectServiceContractException(
                "external_index_recovery_identity_mismatch",
                "Recovered Index Worker controls do not belong to the current claim.");
        }

        var lifecycle = new IndexLifecycleReceiptStore(
            store.ProjectPaths,
            expectedJobId,
            store.AtomicReplace);
        var claimHash = IndexLifecycleReceiptStore.Hash(claim.ToCanonicalBytes());
        var receipt = lifecycle.Read(configuration)
            ?? throw new ProjectServiceContractException(
                "index_lifecycle_receipt_missing",
                "Recovered Index Worker claim has no lifecycle receipt.");
        if (receipt.RequestSha256 != claimHash || receipt.ClaimSha256 != claimHash)
        {
            throw new ProjectServiceContractException(
                "index_lifecycle_receipt_identity_conflict",
                "Recovered Index Worker claim does not match lifecycle request/claim evidence.");
        }

        if (receipt.WorkerLaunchId != recovered.Request.WorkerLaunchId)
        {
            throw new ProjectServiceContractException(
                "index_worker_launch_identity_mismatch",
                "Recovered lifecycle evidence does not match the source-bound request identity.");
        }

        if (receipt.Stage is not ("worker_launched" or "terminal"))
        {
            throw new ProjectServiceContractException(
                "index_lifecycle_receipt_recovery_incomplete",
                "A terminal Worker result requires prior durable Worker launch evidence.");
        }

        if (activeIndexCommand != null)
        {
            if (activeIndexCommand.CommandId != claim.CommandId)
            {
                throw new ProjectServiceContractException(
                    "external_index_recovery_claim_drift",
                    "The admitted index command differs from the recovered claim.");
            }
        }
        else
        {
            var snapshot = coordinator.Snapshot();
            if (snapshot.Phase == ServicePhase.Stopped && !editorClosing)
            {
                coordinator.TryStart(ServiceStartOrigin.UnityWindow);
                snapshot = coordinator.Snapshot();
            }

            if (snapshot.Phase != ServicePhase.Idle || snapshot.Paused)
            {
                throw new ProjectServiceContractException(
                    "external_index_recovery_not_admitted",
                    "The current Project Service state cannot recover the claimed terminal result.");
            }

            var kind = claim.Command switch
            {
                "full_index" => snapshot.HasCompleteActiveIndex
                    ? IndexJobKind.ManualFull
                    : IndexJobKind.FirstFull,
                "incremental_index" => IndexJobKind.Incremental,
                _ => throw new ProjectServiceContractException(
                    "external_command_unsupported",
                    "Unsupported external index command.")
            };
            if (snapshot.Phase is not (ServicePhase.Idle or ServicePhase.Stopped) || snapshot.Paused)
            {
                throw new ProjectServiceContractException(
                    "external_index_recovery_not_admitted",
                    "The current Project Service state rejected the claimed terminal result.");
            }

            coordinator.AdoptRecoveredJob(kind, expectedJobId);
            activeIndexCommand = claim;
        }

        workerPhase = "recovering";
        CompleteActiveIndex(
            recovered.Result.State switch
            {
                IndexWorkerTerminalState.Published => "published",
                IndexWorkerTerminalState.Cancelled => "cancelled",
                _ => "failed"
            },
            recovered.Result.Published ? recovered.Result.Generation : null,
            recovered.Result.ProcessedRecordCount,
            recovered.Result.ManifestRecordCount,
            recovered.Result.IdentityCount,
            recovered.Result.FactCount,
            recovered.Result.Published ? recovered.ActiveDatabaseBytes : 0,
            recovered.Result.State == IndexWorkerTerminalState.Failed
                ? recovered.Result.FailureCode ?? string.Empty
                : string.Empty,
            recovered.Result.State == IndexWorkerTerminalState.Failed
                ? BoundStatusError(recovered.Result.FailureMessage ?? string.Empty)
                : string.Empty,
            recovered.Result);
        return true;
    }

    public bool TryRecoverTerminalFastIndex(FastFullRebuildWorkerResult recovered)
    {
        ArgumentNullException.ThrowIfNull(recovered);
        if (activeInternalJobId != null)
        {
            return false;
        }
        var claim = store.PeekCommand(ExternalCommandSlot.Index, configuration);
        if (claim == null || !IsFullRebuildCommand(claim.Command))
        {
            return false;
        }
        var expectedJobId = "job-" + Guid.Parse(claim.CommandId).ToString("N");
        if (recovered.JobId != expectedJobId)
        {
            throw new ProjectServiceContractException(
                "external_index_recovery_identity_mismatch",
                "Recovered Fast result does not belong to the current claim.");
        }
        ValidateFastTerminal(recovered, claim);
        if (activeIndexCommand != null && activeIndexCommand.CommandId != claim.CommandId)
        {
            throw new ProjectServiceContractException(
                "external_index_recovery_claim_drift",
                "The admitted Fast command differs from the recovered claim.");
        }
        if (activeIndexCommand == null)
        {
            var snapshot = coordinator.Snapshot();
            if (snapshot.Phase == ServicePhase.Stopped && !editorClosing)
            {
                coordinator.TryStart(ServiceStartOrigin.UnityWindow);
                snapshot = coordinator.Snapshot();
            }
            if (snapshot.Phase != ServicePhase.Idle || snapshot.Paused)
            {
                throw new ProjectServiceContractException(
                    "external_index_recovery_not_admitted",
                    "The current Project Service state cannot recover the claimed Fast result.");
            }
            coordinator.AdoptRecoveredJob(
                snapshot.HasCompleteActiveIndex
                    ? IndexJobKind.ManualFull
                    : IndexJobKind.FirstFull,
                expectedJobId);
            activeIndexCommand = claim;
        }
        CompleteActiveFastIndex(recovered);
        return true;
    }

    public void PublishRecoveryFailure(ProjectServiceContractException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        lastError = BoundStatusError(exception.Code + ": " + exception.Message);
        workerPhase = "failed";
        PublishStatus(forceFailed: true);
    }

    public bool ProcessOnce()
    {
        lastError = "";
        try
        {
            ObserveEditorSession();
            ProcessCancel();
            ProcessRunControl();
            ProcessProfileActivation();
            ProcessIndex();
            PublishStatus(forceFailed: false);
            return true;
        }
        catch (ProjectServiceContractException exception)
        {
            lastError = BoundStatusError(exception.Code + ": " + exception.Message);
            workerPhase = "failed";
            PublishStatus(forceFailed: true);
            return false;
        }
    }

    public void CompleteActiveIndex(
        string disposition,
        string? publishedGeneration,
        long processed,
        long total,
        long assets,
        long edges,
        long databaseSize,
        string errorCode = "",
        string errorMessage = "",
        IndexWorkerResult? result = null,
        string? terminalResultSchema = null,
        string? terminalResultSha256 = null,
        bool allowSyntheticLaunchEvidence = true,
        bool workerTerminalConverged = false)
    {
        if (activeIndexCommand == null && activeInternalJobId == null)
        {
            throw new InvalidOperationException("No active index job can complete.");
        }

        if (disposition is not ("published" or "failed" or "cancelled" or "blocked") ||
            disposition == "blocked" && activeInternalJobId == null &&
            !IsFullRebuildCommand(activeIndexCommand?.Command))
        {
            throw new ArgumentOutOfRangeException(nameof(disposition));
        }

        var published = disposition == "published";
        if (published)
        {
            ExternalControlProtocol.RequireUuidV4(
                publishedGeneration,
                nameof(publishedGeneration));
        }
        else if (publishedGeneration != null)
        {
            throw new ArgumentException(
                "Non-published work cannot publish a generation.",
                nameof(publishedGeneration));
        }

        foreach (var value in new[] { processed, total, assets, edges, databaseSize })
        {
            ExternalControlProtocol.RequireSafe(value, "index completion metric");
        }

        if (processed > total)
        {
            throw new ArgumentException("Processed records exceed total records.");
        }

        var completionUtc = clock.UtcNow;
        var completedCommand = activeIndexCommand;
        var lifecycleJobId = "job-" + Guid.Parse(
            completedCommand?.CommandId ?? activeInternalJobId!).ToString("N");
        activeJobTiming?.EnterTerminalConvergence(
            completedCurrentPhase: workerTerminalConverged || result?.JobId == lifecycleJobId);
        var lifecycle = new IndexLifecycleReceiptStore(
            store.ProjectPaths,
            lifecycleJobId,
            store.AtomicReplace);
        IndexLifecycleReceipt? lifecycleReceipt;
        try
        {
            lifecycleReceipt = lifecycle.Read(configuration);
        }
        catch (ProjectServiceContractException exception)
        {
            PublishRecoveryFailure(exception);
            return;
        }

        var terminalFailureCode = result?.FailureCode ?? errorCode;
        if (lifecycleReceipt is
            {
                Stage: "worker_launched" or "terminal",
                SuccessfulLaunchCount: 1
            } &&
            (result?.JobId == "job-failed" ||
             (result == null && IsPostLaunchConvergenceFailure(terminalFailureCode))))
        {
            var launchedWorkerPaths = new IndexWorkerPaths(store.ProjectPaths, lifecycleJobId);
            var hasMatchingPersistedResult = result != null &&
                    string.Equals(result.JobId, lifecycleJobId, StringComparison.Ordinal) &&
                    File.Exists(launchedWorkerPaths.ResultPath) ||
                terminalResultSchema is (FastFullRebuildWorkerResult.ExpectedSchema or
                    FastFullRebuildWorkerResult.ScopedSchema) &&
                    !string.IsNullOrWhiteSpace(terminalResultSha256);
            if (!hasMatchingPersistedResult)
            {
                PublishRecoveryFailure(new ProjectServiceContractException(
                    "index_worker_result_missing_after_launch",
                    "A launched Worker result is unavailable for terminal convergence; " +
                    "the claim remains recoverable."));
                return;
            }
        }

        if (lifecycleReceipt == null)
        {
            if (completedCommand != null)
            {
                lifecycleReceipt = lifecycle.EnsureExternalRequest(
                    completedCommand,
                    configuration,
                    serviceIdentity,
                    completionUtc,
                    claimAlreadyExists: true);
                lifecycleReceipt = lifecycle.MarkClaimed(
                    completedCommand,
                    configuration,
                    completionUtc);
            }
            else
            {
                lifecycleReceipt = lifecycle.EnsureInternal(
                    lifecycleJobId,
                    coordinator.Snapshot().ActiveJobKind?.ToString() ?? "Incremental",
                    configuration,
                    serviceIdentity,
                    completionUtc);
            }
        }
        if (lifecycleReceipt.Stage == "claimed" && !store.ProjectPaths.IsProduction &&
            allowSyntheticLaunchEvidence)
        {
            using var currentProcess = Process.GetCurrentProcess();
            _ = lifecycle.MarkWorkerLaunched(
                configuration,
                new IndexWorkerLaunchObservation(
                    Guid.Parse(completedCommand?.CommandId ?? activeInternalJobId!).ToString("D"),
                    currentProcess.Id,
                    currentProcess.StartTime.ToUniversalTime().Ticks));
        }
        ExternalCommandAck? durableAck = null;
        if (completedCommand != null)
        {
            var validationAck = new ExternalCommandAck(
                ExternalControlProtocol.AckSchema,
                completedCommand.Command,
                completedCommand.CommandId,
                ExternalControlProtocol.FormatUtc(completionUtc),
                configuration.ConfigurationHash,
                disposition,
                errorCode,
                errorMessage,
                configuration.InstanceId,
                configuration.PackageVersion,
                configuration.ProjectId);
            validationAck.Validate(configuration);
            durableAck = store.PublishClaimAck(
                completedCommand,
                configuration,
                disposition,
                completionUtc,
                errorCode,
                errorMessage);
        }

        coordinator.CompleteActiveJob(
            success: published,
            publishedCompleteActiveIndex: published);
        if (published)
        {
            activeGeneration = publishedGeneration;
        }

        processedRecords = processed;
        totalRecords = total;
        assetCount = assets;
        edgeCount = edges;
        databaseBytes = databaseSize;
        workerPhase = disposition switch
        {
            "published" => "complete",
            "failed" => "failed",
            "blocked" => "blocked",
            _ => "cancelled"
        };
        if (disposition is "failed" or "blocked")
        {
            lastError = errorCode + ": " + errorMessage;
        }
        else
        {
            lastError = "";
        }

        activeIndexCommand = null;
        activeInternalJobId = null;
        PublishStatus(forceFailed: disposition is "failed" or "blocked");
        var terminalState = disposition switch
        {
            "published" => IndexWorkerTerminalState.Published,
            "cancelled" => IndexWorkerTerminalState.Cancelled,
            "blocked" => IndexWorkerTerminalState.Blocked,
            _ => IndexWorkerTerminalState.Failed
        };
        if (result != null && result.State != terminalState)
        {
            throw new ProjectServiceContractException(
                "index_lifecycle_result_state_mismatch",
                "Terminal disposition disagrees with the supplied Worker result.");
        }

        var workerPaths = new IndexWorkerPaths(store.ProjectPaths, lifecycleJobId);
        var hasPersistedWorkerResult = result != null &&
            result.JobId == lifecycleJobId && File.Exists(workerPaths.ResultPath);
        var resultSchema = terminalResultSchema ?? (hasPersistedWorkerResult || published
            ? IndexWorkerResult.ExpectedSchema
            : IndexLifecycleServiceTerminal.ExpectedSchema);
        var resultHash = terminalResultSha256 ?? (hasPersistedWorkerResult
            ? IndexWorkerProtocol.ComputeSha256(workerPaths.ResultPath)
            : IndexLifecycleReceiptStore.ServiceTerminalHash(
                lifecycleJobId,
                disposition,
                errorCode,
                errorMessage));
        IndexLifecycleReceipt terminalLifecycle;
        if (completedCommand != null && durableAck != null)
        {
            terminalLifecycle = lifecycle.MarkTerminal(
                configuration,
                terminalState,
                resultHash,
                resultSchema,
                publishedGeneration,
                IndexLifecycleReceiptStore.Hash(durableAck.ToCanonicalBytes()),
                completionUtc);
            store.RetireClaim(completedCommand, configuration, durableAck);
        }
        else
        {
            terminalLifecycle = lifecycle.MarkTerminal(
                configuration,
                terminalState,
                resultHash,
                resultSchema,
                publishedGeneration,
                ackSha256: null,
                completionUtc);
        }

        TryPublishServiceTiming(
            terminalLifecycle,
            disposition,
            publishedGeneration,
            resultSchema,
            resultHash,
            result,
            completedCommand);
        activeJobTiming = null;
    }

    public void CompleteActiveFastIndex(FastFullRebuildWorkerResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (activeIndexCommand == null && activeInternalJobId == null)
        {
            throw new ProjectServiceContractException(
            "external_index_recovery_claim_drift",
            "A Fast result requires the matching active command or automatic job.");
        }
        var claim = activeIndexCommand;
        if (claim != null && !IsFullRebuildCommand(claim.Command))
        {
            throw new ProjectServiceContractException(
                "external_index_recovery_identity_mismatch",
                "A Fast result cannot complete a legacy command.");
        }
        ValidateFastTerminal(result, claim);
        var fastPaths = new SourceEpochWorkerPaths(store.ProjectPaths, result.JobId);
        var resultHash = IndexWorkerProtocol.ComputeSha256(fastPaths.ResultPath);
        CompleteActiveIndex(
            result.Published
                ? "published"
                : result.Outcome switch
                {
                    SourceEpochOutcome.Cancelled => "cancelled",
                    SourceEpochOutcome.Blocked => "blocked",
                    _ => "failed"
                },
            result.Published ? result.Generation : null,
            result.ProcessedRecords,
            result.TotalRecords,
            result.IdentityCount,
            result.FactCount,
            result.DatabaseBytes,
            result.Published || result.Outcome == SourceEpochOutcome.Cancelled ? "" : result.Reason,
            result.Published || result.Outcome == SourceEpochOutcome.Cancelled
                ? ""
                : result.Outcome == SourceEpochOutcome.Blocked
                    ? "Fast Full Rebuild blocked without publication."
                    : "Fast Full Rebuild failed closed.",
            result: null,
            terminalResultSchema: result.Schema,
            terminalResultSha256: resultHash,
            allowSyntheticLaunchEvidence: false,
            workerTerminalConverged: true);
    }

    public void CompleteFailedFastStart(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        var claim = activeIndexCommand;
        if (claim == null && activeInternalJobId == null)
        {
            throw new InvalidOperationException(
                "No active Fast command can fail before handoff.");
        }
        if (claim != null && !IsFullRebuildCommand(claim.Command))
        {
            throw new InvalidOperationException("Only a Fast command may use Fast start convergence.");
        }
        var jobId = "job-" + Guid.Parse(
            claim?.CommandId ?? activeInternalJobId!).ToString("N");
        var paths = new SourceEpochWorkerPaths(store.ProjectPaths, jobId);
        if (File.Exists(paths.HandoffPath))
        {
            throw new ProjectServiceContractException(
                "index_worker_recovery_pending",
                "A persisted Fast handoff must converge through its own result.");
        }
        var code = exception switch
        {
            ProjectServiceContractException contract => contract.Code,
            IndexWorkerContractException worker => worker.Code,
            _ => "fast_full_rebuild_prelaunch_failure"
        };
        CompleteActiveIndex(
            "failed", null, 0, 0, 0, 0, 0,
            code, "Fast Full Rebuild failed before Worker handoff.",
            allowSyntheticLaunchEvidence: false,
            workerTerminalConverged: true);
    }

    private void ValidateFastTerminal(
        FastFullRebuildWorkerResult result,
        ExternalEditorCommand? claim)
    {
        var commandId = claim?.CommandId ?? activeInternalJobId ??
            throw new ProjectServiceContractException(
                "external_index_recovery_claim_drift",
                "A Fast result has no active command identity.");
        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var fastPaths = new SourceEpochWorkerPaths(store.ProjectPaths, jobId);
        var handoff = IndexWorkerProtocol.ReadFastHandoff(
            store.ProjectPaths, fastPaths.HandoffPath).Handoff;
        var persisted = IndexWorkerProtocol.ReadFastResult(
            store.ProjectPaths, fastPaths.ResultPath, handoff);
        var claimHash = claim == null
            ? ""
            : IndexLifecycleReceiptStore.Hash(claim.ToCanonicalBytes());
        var lifecycle = new IndexLifecycleReceiptStore(
            store.ProjectPaths, jobId, store.AtomicReplace).Read(configuration)
            ?? throw new ProjectServiceContractException(
                "index_lifecycle_receipt_missing",
                "Recovered Fast result has no durable lifecycle receipt.");
        if (result != persisted || result.JobId != jobId ||
            handoff.ProjectId != configuration.ProjectId ||
            handoff.ConfigurationSha256 != configuration.ConfigurationHash ||
            (claim?.Command == SourceEpochWorkerFastHandoff.CanonicalCommandIdentity ||
                claim == null) !=
                (handoff.CoveragePolicyIdentity ==
                    SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity) ||
            claim != null && handoff.CommandIdentity != claim.Command ||
            result.HandoffSha256 != IndexWorkerProtocol.ComputeSha256(fastPaths.HandoffPath) ||
            result.Published &&
                (!File.Exists(fastPaths.ReceiptPath) ||
                 result.ReceiptSha256 != IndexWorkerProtocol.ComputeSha256(fastPaths.ReceiptPath)) ||
            lifecycle.JobId != jobId ||
            (claim != null && (lifecycle.CommandId != claim.CommandId ||
                lifecycle.RequestSha256 != claimHash || lifecycle.ClaimSha256 != claimHash)) ||
            (claim == null && (lifecycle.CommandId.Length != 0 ||
                lifecycle.RequestSha256.Length != 0 || lifecycle.ClaimSha256.Length != 0)))
        {
            throw new ProjectServiceContractException(
                "external_index_recovery_identity_mismatch",
                "Fast result, handoff, lifecycle, or claim identity differs.");
        }
        if (lifecycle.Stage == "worker_launched" || lifecycle.Stage == "terminal")
        {
            if (lifecycle.SuccessfulLaunchCount != 1 ||
                lifecycle.MaximumConcurrentWorkers != 1 ||
                lifecycle.WorkerLaunchId != handoff.WorkerLaunchId)
            {
                throw new ProjectServiceContractException(
                    "index_worker_launch_identity_mismatch",
                    "Recovered Fast result does not match the durable Worker launch.");
            }
        }
        else if (lifecycle.Stage != "claimed" || lifecycle.SuccessfulLaunchCount != 0 ||
                 result.Published)
        {
            throw new ProjectServiceContractException(
                "index_lifecycle_receipt_recovery_incomplete",
                "Recovered Fast result lacks the required lifecycle stage.");
        }
        var active = new Aggregator.ImmutableGenerationPublisher(
            store.ProjectPaths.RunRoot,
            store.ProjectPaths.PublicationRoot).ObserveActiveControl();
        var activeGeneration = active?.Generation ?? "";
        if (activeGeneration != result.ActiveGenerationAfter ||
            (result.Published &&
                (active == null || active.CandidateStatus != result.CandidateStatus ||
                 active.CoverageSchema != (handoff.CoveragePolicyIdentity == null
                     ? Aggregator.AggregatorDatabase.CoverageSchema
                     : Aggregator.AggregatorDatabase.ScopedCoverageSchema) ||
                 active.Generation != result.Generation)))
        {
            throw new ProjectServiceContractException(
                result.Published
                    ? "index_worker_recovery_publication_mismatch"
                    : "index_worker_recovery_active_mismatch",
                "Recovered Fast result disagrees with the active immutable generation.");
        }
    }

    public IndexRequestDisposition SignalAutomaticMaintenance()
    {
        var snapshot = coordinator.Snapshot();
        if (!editorOpen || snapshot.Paused)
        {
            return IndexRequestDisposition.Rejected;
        }

        var internalJobId = Guid.NewGuid().ToString("D");
        var timing = ServiceIndexJobTimingSession.TryStart(
            "job-" + Guid.Parse(internalJobId).ToString("N"),
            IndexJobKind.Incremental,
            "internal",
            timingClock);
        var disposition = coordinator.RequestIndex(
            IndexJobKind.Incremental,
            IndexRequestOrigin.AutomaticMaintenance);
        if (disposition == IndexRequestDisposition.Started)
        {
            StartInternalJob(internalJobId, timing);
        }

        PublishStatus(forceFailed: false);
        return disposition;
    }

    public bool StartTailMaintenance()
    {
        if (!editorOpen)
        {
            return false;
        }

        var internalJobId = Guid.NewGuid().ToString("D");
        var timing = ServiceIndexJobTimingSession.TryStart(
            "job-" + Guid.Parse(internalJobId).ToString("N"),
            IndexJobKind.TailReconcile,
            "internal",
            timingClock);
        if (!coordinator.StartTailJob())
        {
            return false;
        }

        StartInternalJob(internalJobId, timing);
        PublishStatus(forceFailed: false);
        return true;
    }

    public ExternalControlAdapterSnapshot Snapshot()
    {
        return new ExternalControlAdapterSnapshot(
            coordinator.Snapshot(),
            activeIndexCommand?.CommandId ?? activeInternalJobId,
            activeIndexCommand?.Command,
            activeGeneration,
            editorOpen,
            editorClosing,
            workerPhase,
            lastError);
    }

    public ServiceIndexJobTimingSession? GetActiveJobTiming(string commandOrInternalJobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(commandOrInternalJobId);
        var jobId = "job-" + Guid.Parse(commandOrInternalJobId).ToString("N");
        return activeJobTiming?.JobId == jobId ? activeJobTiming : null;
    }

    private void ObserveEditorSession()
    {
        var session = store.ReadEditorSession(configuration);
        if (session == null)
        {
            return;
        }

        var sessionHash = ExternalControlProtocol.ComputeSha256(session.ToCanonicalBytes());
        if (session.SessionId == editorSessionId &&
            (session.Sequence < editorSessionSequence ||
             (session.Sequence == editorSessionSequence && sessionHash != editorSessionHash)))
        {
            throw new ProjectServiceContractException(
                "external_editor_session_regressed",
                "External Editor session sequence regressed.");
        }

        editorSessionId = session.SessionId;
        editorSessionHash = sessionHash;
        editorSessionSequence = session.Sequence;
        if (session.State == "open" && editorProcessProbe.Matches(
                session.EditorProcessId,
                session.EditorProcessStartUnixMs))
        {
            editorOpen = true;
            editorClosing = false;
            coordinator.TryStart(ServiceStartOrigin.EditorOpened);
        }
        else
        {
            editorOpen = false;
            editorClosing = true;
            coordinator.EditorClosed();
        }
    }

    private void ProcessCancel()
    {
        if (store.PeekCommand(ExternalCommandSlot.Cancel, configuration) == null)
        {
            return;
        }

        var cancel = store.TryClaim(ExternalCommandSlot.Cancel, configuration)
            ?? throw new ProjectServiceContractException(
                "external_cancel_claim_lost",
                "Cancellation request disappeared during claim.");
        if (coordinator.Snapshot().ActiveWorkers == 1)
        {
            coordinator.RequestCancellation();
        }
        else
        {
            var pendingIndex = store.PeekCommand(ExternalCommandSlot.Index, configuration);
            if (pendingIndex != null)
            {
                EnsurePostLaunchResultAvailable(pendingIndex);
                var lifecycle = new IndexLifecycleReceiptStore(
                    store.ProjectPaths,
                    "job-" + Guid.Parse(pendingIndex.CommandId).ToString("N"),
                    store.AtomicReplace);
                _ = lifecycle.EnsureExternalRequest(
                    pendingIndex,
                    configuration,
                    serviceIdentity,
                    clock.UtcNow,
                    claimAlreadyExists: File.Exists(
                        store.Paths.GetClaimPath(ExternalCommandSlot.Index)));
                pendingIndex = store.TryClaim(ExternalCommandSlot.Index, configuration)
                    ?? throw new ProjectServiceContractException(
                        "external_index_claim_lost",
                        "Index request disappeared during cancellation claim.");
                _ = lifecycle.MarkClaimed(pendingIndex, configuration, clock.UtcNow);
                var ack = store.PublishClaimAck(
                    pendingIndex,
                    configuration,
                    "cancelled",
                    clock.UtcNow);
                _ = lifecycle.MarkTerminal(
                    configuration,
                    IndexWorkerTerminalState.Cancelled,
                    IndexLifecycleReceiptStore.ServiceTerminalHash(
                        "job-" + Guid.Parse(pendingIndex.CommandId).ToString("N"),
                        "cancelled",
                        "",
                        ""),
                    IndexLifecycleServiceTerminal.ExpectedSchema,
                    generation: null,
                    ackSha256: IndexLifecycleReceiptStore.Hash(ack.ToCanonicalBytes()),
                    completedUtc: clock.UtcNow);
                store.RetireClaim(pendingIndex, configuration, ack);
            }
        }

        store.CompleteClaim(cancel, configuration, "completed", clock.UtcNow);
    }

    private void ProcessRunControl()
    {
        if (store.PeekCommand(ExternalCommandSlot.RunControl, configuration) == null)
        {
            return;
        }

        var snapshot = coordinator.Snapshot();
        if (snapshot.Phase == ServicePhase.Stopped && !editorClosing)
        {
            coordinator.TryStart(ServiceStartOrigin.UnityWindow);
        }

        var command = store.TryClaim(ExternalCommandSlot.RunControl, configuration)
            ?? throw new ProjectServiceContractException(
                "external_run_control_claim_lost",
                "Run-control request disappeared during claim.");
        coordinator.SetPaused(command.Command == "pause");
        store.CompleteClaim(command, configuration, "completed", clock.UtcNow);
    }

    private void ProcessIndex()
    {
        if (activeIndexCommand != null)
        {
            _ = EnsurePostLaunchResultAvailable(activeIndexCommand);
            return;
        }

        if (activeInternalJobId != null ||
            store.PeekCommand(ExternalCommandSlot.Index, configuration) == null)
        {
            return;
        }

        var snapshot = coordinator.Snapshot();
        if (snapshot.Phase == ServicePhase.Stopped && !editorClosing)
        {
            coordinator.TryStart(ServiceStartOrigin.UnityWindow);
            snapshot = coordinator.Snapshot();
        }

        if (snapshot.Phase != ServicePhase.Idle || snapshot.Paused)
        {
            return;
        }

        var observed = store.PeekCommand(ExternalCommandSlot.Index, configuration)
            ?? throw new ProjectServiceContractException(
                "external_index_claim_lost",
                "Index request disappeared during claim.");
        var kind = observed.Command switch
        {
            "fast_full_rebuild_v1" or "full_rebuild_v1" => snapshot.HasCompleteActiveIndex
                ? IndexJobKind.ManualFull
                : IndexJobKind.FirstFull,
            "full_index" => snapshot.HasCompleteActiveIndex
                ? IndexJobKind.ManualFull
                : IndexJobKind.FirstFull,
            "incremental_index" => IndexJobKind.Incremental,
            _ => throw new ProjectServiceContractException(
                "external_command_unsupported",
                "Unsupported external index command.")
        };
        var timing = ServiceIndexJobTimingSession.TryStart(
            "job-" + Guid.Parse(observed.CommandId).ToString("N"),
            kind,
            "external",
            timingClock);
        var postLaunch = EnsurePostLaunchResultAvailable(observed);
        if (postLaunch == WorkerTerminalObservation.Live)
        {
            coordinator.AdoptRecoveredJob(
                kind,
                "job-" + Guid.Parse(observed.CommandId).ToString("N"));
            activeIndexCommand = observed;
            activeJobTiming = timing;
            workerPhase = "reconciling";
            processedRecords = 0;
            totalRecords = 0;
            return;
        }
        var observedLifecycle = new IndexLifecycleReceiptStore(
            store.ProjectPaths,
            "job-" + Guid.Parse(observed.CommandId).ToString("N"),
            store.AtomicReplace);
        _ = observedLifecycle.EnsureExternalRequest(
            observed,
            configuration,
            serviceIdentity,
            clock.UtcNow,
            claimAlreadyExists: File.Exists(store.Paths.GetClaimPath(ExternalCommandSlot.Index)));
        var command = store.TryClaim(ExternalCommandSlot.Index, configuration)
            ?? throw new ProjectServiceContractException(
                "external_index_claim_lost",
                "Index request disappeared during claim.");
        var lifecycle = new IndexLifecycleReceiptStore(
            store.ProjectPaths,
            "job-" + Guid.Parse(command.CommandId).ToString("N"),
            store.AtomicReplace);
        _ = lifecycle.MarkClaimed(command, configuration, clock.UtcNow);
        var disposition = coordinator.RequestIndex(kind, IndexRequestOrigin.UnityWindow);
        if (disposition == IndexRequestDisposition.Started)
        {
            activeIndexCommand = command;
            activeJobTiming = timing;
            workerPhase = "reconciling";
            processedRecords = 0;
            totalRecords = 0;
            return;
        }

        store.CompleteClaim(
            command,
            configuration,
            "rejected",
            clock.UtcNow,
            "index_not_admitted",
            "The current Project Service state cannot admit this index command.");
    }

    private WorkerTerminalObservation EnsurePostLaunchResultAvailable(
        ExternalEditorCommand command)
    {
        var jobId = "job-" + Guid.Parse(command.CommandId).ToString("N");
        var workerPaths = new IndexWorkerPaths(store.ProjectPaths, jobId);
        var fastPaths = new SourceEpochWorkerPaths(store.ProjectPaths, jobId);
        var lifecycle = new IndexLifecycleReceiptStore(
            store.ProjectPaths,
            jobId,
            store.AtomicReplace).Read(configuration);
        if (lifecycle == null || lifecycle.SuccessfulLaunchCount != 1 ||
            lifecycle.Stage is not ("worker_launched" or "terminal"))
        {
            return WorkerTerminalObservation.NotLaunched;
        }

        if (IsFullRebuildCommand(command.Command) &&
            File.Exists(fastPaths.ResultPath))
        {
            var handoff = IndexWorkerProtocol.ReadFastHandoff(
                store.ProjectPaths,
                fastPaths.HandoffPath).Handoff;
            _ = IndexWorkerProtocol.ReadFastResult(store.ProjectPaths, fastPaths.ResultPath, handoff);
            return WorkerTerminalObservation.TerminalResultReady;
        }

        if (File.Exists(workerPaths.ResultPath))
        {
            try
            {
                var requestPathExists = File.Exists(workerPaths.RequestPath);
                IndexWorkerRequest? request = requestPathExists
                    ? IndexWorkerProtocol.ReadRequest(store.ProjectPaths, workerPaths.RequestPath)
                    : null;
                var result = IndexWorkerProtocol.ReadResult(
                    store.ProjectPaths,
                    workerPaths.ResultPath);
                if (store.ProjectPaths.IsProduction && request == null ||
                    result.JobId != jobId ||
                    result.JobId != lifecycle.JobId ||
                    result.Generation.Length == 0 ||
                    request != null &&
                    (request.JobId != jobId ||
                     request.WorkerLaunchId != lifecycle.WorkerLaunchId ||
                     request.Generation != result.Generation))
                {
                    throw new InvalidDataException(
                        "Worker result identity does not match the launched request.");
                }
            }
            catch (Exception exception) when (
                exception is IOException or InvalidDataException or ProjectServiceContractException)
            {
                throw new ProjectServiceContractException(
                    "index_worker_result_missing_after_launch",
                    "A launched Worker result is missing, malformed, or mismatched; the claim remains recoverable.",
                    exception);
            }

            return WorkerTerminalObservation.TerminalResultReady;
        }

        try
        {
            var status = IndexWorkerProtocol.ReadStatus(
                store.ProjectPaths,
                workerPaths.StatusPath);
            var heartbeatAge = clock.UtcNow - status.HeartbeatUtc;
            var heartbeatWindow = TimeSpan.FromMilliseconds(
                Math.Clamp(
                    4L * ReadHeartbeatIntervalMilliseconds(store.ProjectPaths, workerPaths),
                    1_000L,
                    30_000L));
            if (status.JobId != jobId ||
                status.LaunchId != lifecycle.WorkerLaunchId ||
                status.ProcessId != lifecycle.WorkerProcessId ||
                status.ProcessStartUtcTicks != lifecycle.WorkerProcessStartUtcTicks ||
                status.HeartbeatSequence <= 0 ||
                status.HeartbeatUtc > clock.UtcNow ||
                heartbeatAge > heartbeatWindow ||
                status.Phase is "completed" or "failed" or "cancelled" or "blocked" ||
                !workerProcessProbe.Matches(
                    lifecycle.WorkerProcessId,
                    lifecycle.WorkerProcessStartUtcTicks))
            {
                throw new InvalidDataException(
                    "Worker process or heartbeat evidence is stale, malformed, or mismatched.");
            }

            if (IsFullRebuildCommand(command.Command))
            {
                workerPhase = status.Phase;
                processedRecords = Math.Max(processedRecords, status.ProcessedRecords);
                totalRecords = Math.Max(totalRecords, status.TotalRecords);
            }
        }
        catch (Exception exception) when (
            exception is IOException or InvalidDataException or ProjectServiceContractException)
        {
            throw new ProjectServiceContractException(
                "index_worker_result_missing_after_launch",
                "A launched Worker result is missing, malformed, or mismatched; the claim remains recoverable.",
                exception);
        }

        return WorkerTerminalObservation.Live;
    }

    private static int ReadHeartbeatIntervalMilliseconds(
        ProjectServicePaths projectPaths,
        IndexWorkerPaths workerPaths)
    {
        if (!File.Exists(workerPaths.RequestPath))
        {
            var fastPaths = new SourceEpochWorkerPaths(projectPaths, Path.GetFileNameWithoutExtension(
                Path.GetFileNameWithoutExtension(workerPaths.StatusPath)));
            if (File.Exists(fastPaths.HandoffPath))
            {
                return IndexWorkerProtocol.ReadFastHandoff(projectPaths, fastPaths.HandoffPath)
                    .Handoff.ExecutionProfile.Limits.HeartbeatIntervalMilliseconds;
            }
            return 250;
        }

        try
        {
            return IndexWorkerProtocol.ReadRequest(projectPaths, workerPaths.RequestPath)
                .Limits.HeartbeatIntervalMilliseconds;
        }
        catch (Exception exception) when (
            exception is IOException or InvalidDataException or ProjectServiceContractException)
        {
            throw new ProjectServiceContractException(
                "index_worker_result_missing_after_launch",
                "A launched Worker request is missing, malformed, or mismatched; the claim remains recoverable.",
                exception);
        }
    }

    private static bool IsFullRebuildCommand(string? command)
    {
        return command is SourceEpochWorkerFastHandoff.ExpectedCommandIdentity or
            SourceEpochWorkerFastHandoff.CanonicalCommandIdentity;
    }

    private enum WorkerTerminalObservation
    {
        NotLaunched,
        Live,
        TerminalResultReady
    }

    private static bool IsPostLaunchConvergenceFailure(string? code)
    {
        return !string.IsNullOrWhiteSpace(code) &&
            (code.StartsWith("index_worker_", StringComparison.Ordinal) ||
             string.Equals(code, "index_cancelled", StringComparison.Ordinal));
    }

    private void ProcessProfileActivation()
    {
        if (!profileActivationProcessor.HasPendingRequest())
        {
            return;
        }

        var snapshot = coordinator.Snapshot();
        if (snapshot.Phase == ServicePhase.Stopped && !editorClosing)
        {
            coordinator.TryStart(ServiceStartOrigin.UnityWindow);
            snapshot = coordinator.Snapshot();
        }

        _ = profileActivationProcessor.Process(snapshot);
    }

    private void PublishStatus(bool forceFailed)
    {
        var snapshot = coordinator.Snapshot();
        process.Refresh();
        var serviceState = forceFailed
            ? workerPhase == "blocked" ? "blocked" : "failed"
            : snapshot.Phase switch
            {
                ServicePhase.Stopped => "stopped",
                ServicePhase.Idle => "idle",
                ServicePhase.Running => "running",
                ServicePhase.Draining => "draining",
                _ => throw new ArgumentOutOfRangeException()
            };
        var status = new ExternalServiceStatus(
            activeGeneration ?? "",
            assetCount,
            configuration.ConfigurationHash,
            checked((long)process.TotalProcessorTime.TotalMilliseconds),
            databaseBytes,
            snapshot.TailPending || snapshot.DirtyAfterDrain,
            edgeCount,
            elapsed.ElapsedMilliseconds,
            snapshot.HasCompleteActiveIndex,
            configuration.InstanceId,
            lastError,
            configuration.PackageVersion,
            snapshot.Paused,
            processedRecords,
            configuration.ProjectId,
            serviceState,
            ExternalControlProtocol.StatusSchema,
            totalRecords,
            ExternalControlProtocol.FormatUtc(clock.UtcNow),
            workerPhase,
            process.WorkingSet64);
        store.WriteStatus(status, configuration);
    }

    private void StartInternalJob(
        string internalJobId,
        ServiceIndexJobTimingSession? timing)
    {
        if (activeIndexCommand != null || activeInternalJobId != null)
        {
            throw new InvalidOperationException("An index job already owns the adapter.");
        }

        ExternalControlProtocol.RequireUuidV4(internalJobId, nameof(internalJobId));
        activeInternalJobId = internalJobId;
        var snapshot = coordinator.Snapshot();
        var jobId = "job-" + Guid.Parse(activeInternalJobId).ToString("N");
        var lifecycle = new IndexLifecycleReceiptStore(
            store.ProjectPaths,
            jobId,
            store.AtomicReplace);
        _ = lifecycle.EnsureInternal(
            jobId,
            snapshot.ActiveJobKind?.ToString() ?? "Incremental",
            configuration,
            serviceIdentity,
            clock.UtcNow);
        activeJobTiming = timing;
        workerPhase = "reconciling";
        processedRecords = 0;
        totalRecords = 0;
    }

    private void TryPublishServiceTiming(
        IndexLifecycleReceipt lifecycle,
        string disposition,
        string? publishedGeneration,
        string resultSchema,
        string resultHash,
        IndexWorkerResult? result,
        ExternalEditorCommand? completedCommand)
    {
        var timing = activeJobTiming;
        if (timing == null)
        {
            return;
        }

        var timingStore = new IndexJobTimingStore(
            store.ProjectPaths,
            lifecycle.JobId,
            store.AtomicReplace);
        IndexWorkerTimingObservation? workerTimingObservation = null;
        _ = IndexJobPhaseTimingDiagnostics.TryPublish(() =>
        {
            var workerTiming = IndexJobPhaseTimingDiagnostics.ObserveWorkerTiming(
                timingStore,
                lifecycle,
                resultSchema,
                resultHash,
                disposition,
                publishedGeneration ?? "");
            workerTimingObservation = workerTiming;
            var lifecyclePath = new IndexWorkerPaths(
                store.ProjectPaths,
                lifecycle.JobId).LifecycleReceiptPath;
            var receipt = timing.TryComplete(
                configuration,
                lifecycle,
                disposition,
                publishedGeneration ?? "",
                resultSchema,
                resultHash,
                ExternalControlProtocol.ComputeSha256(File.ReadAllBytes(lifecyclePath)),
                workerTiming);
            if (receipt != null)
            {
                timingStore.PublishService(receipt);
            }
        });
        _ = RebuildMeasurementIntegration.TryPublish(
            configuration,
            lifecycle,
            result,
            timingStore,
            resultSchema,
            resultHash,
            completedCommand,
            workerTimingObservation,
            store.AtomicReplace);
    }

    private static string BoundStatusError(string value)
    {
        var normalized = value.Normalize(System.Text.NormalizationForm.FormC);
        if (normalized.Length <= 4096)
        {
            return normalized;
        }

        var length = 4096;
        if (char.IsHighSurrogate(normalized[length - 1]))
        {
            length--;
        }

        return normalized[..length];
    }
}
