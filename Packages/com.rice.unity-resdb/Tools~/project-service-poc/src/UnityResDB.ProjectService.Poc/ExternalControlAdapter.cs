using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Aggregator = Rice.UnityResDB.FactAggregator;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.ProjectService;

internal sealed class ExternalControlStore
{
    private readonly ProjectServicePaths projectPaths;
    private readonly IExternalControlAtomicReplace atomicReplace;
    private readonly Action<ExternalCommandRetirementPoint>? retirementFaultInjector;

    public ExternalControlStore(
        ProjectServicePaths projectPaths,
        string? controlRootOverride = null,
        IExternalControlAtomicReplace? atomicReplace = null,
        Action<ExternalCommandRetirementPoint>? retirementFaultInjector = null)
    {
        this.projectPaths = projectPaths ?? throw new ArgumentNullException(nameof(projectPaths));
        this.atomicReplace = atomicReplace ?? SystemExternalControlAtomicReplace.Instance;
        this.retirementFaultInjector = retirementFaultInjector;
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

    public ExternalProjectConfiguration ReadFormalConfiguration()
    {
        var configuration = ReadConfiguration();
        configuration.ValidateFormalAdmission(projectPaths.ProjectRoot);
        return configuration;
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

    public ExternalEditorCommand? ReadClaimForTerminalRecovery(
        ExternalCommandSlot slot,
        ExternalProjectConfiguration configuration)
    {
        var claimPath = Paths.GetClaimPath(slot);
        return File.Exists(claimPath)
            ? ReadCommand(slot, claimPath, "external command claim", configuration)
            : null;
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
        string errorMessage = "",
        bool allowKnownPriorAckRetirement = false)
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

        RequireReservedClaim(command, persisted);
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
        if (allowKnownPriorAckRetirement)
        {
            RetireAttributablePriorAck(command.Slot, configuration);
        }
        var existingAck = ReadAck(command.Slot, configuration);
        if (existingAck != null && existingAck.CommandId == command.CommandId)
        {
            if (!AckMatchesTerminal(existingAck, ack))
            {
                throw new ProjectServiceContractException(
                    "external_command_ack_drift",
                    "The existing acknowledgement disagrees with the recovered terminal result.");
            }

            ArchiveReservedAck(command, persisted, existingAck);
            return existingAck;
        }

        ArchiveReservedAck(command, persisted, ack);
        ExternalControlProtocol.WriteCanonical(
            Paths,
            Paths.GetAckPath(command.Slot),
            ack,
            replace: true,
            atomicReplace);
        return ack;
    }

    private bool RequireReservedClaim(ExternalEditorCommand command, ExternalEditorCommand persisted)
    {
        var record = UnityResDBReservedSubmission.PathFor(Paths.ControlRoot, command.CommandId, "attempt");
        var marker = record + ".lock";
        Paths.RequireOwned(record, "reserved submission");
        Paths.RequireOwned(marker, "reserved submission marker");
        if (!File.Exists(record) && !File.Exists(marker)) return false; // legacy semantics unchanged
        var actual = persisted.ToCanonicalBytes();
        if (!actual.AsSpan().SequenceEqual(command.ToCanonicalBytes()))
            throw new InvalidDataException("reserved_claim_request_drift");
        UnityResDBReservedSubmission.Require(projectPaths.GeneratedRoot, record, actual);
        return true;
    }

    private void ArchiveReservedAck(ExternalEditorCommand command, ExternalEditorCommand persisted, ExternalCommandAck ack)
    {
        if (!RequireReservedClaim(command, persisted)) return;
        var path = UnityResDBReservedSubmission.PathFor(Paths.ControlRoot, command.CommandId, "ack.json");
        Paths.RequireOwned(path, "reserved acknowledgement");
        var bytes = ack.ToCanonicalBytes();
        if (File.Exists(path))
        {
            if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
                throw new InvalidDataException("reserved_ack_drift");
        }
        else UnityResDBAtomicFile.WriteNew(projectPaths.GeneratedRoot, path, bytes);
    }

    public string? RetireAttributablePriorAck(
        ExternalCommandSlot slot,
        ExternalProjectConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var path = Paths.GetAckPath(slot);
        if (!File.Exists(path))
        {
            return null;
        }
        var ack = ExternalControlProtocol.ReadCanonical<ExternalCommandAck>(
            Paths,
            path,
            "external command acknowledgement",
            value => value.ValidateContract());
        if (ack.Slot != slot)
        {
            throw new ProjectServiceContractException(
                "external_ack_slot_mismatch",
                "External command acknowledgement is stored in the wrong fixed slot.");
        }
        var target = ToCommandIdentity(configuration);
        var knownPrior = ReadKnownPriorBindings(configuration)
            .Select(ToCommandIdentity)
            .ToArray();
        var ownership = UnityResDBCommandSlotOwnershipPolicy.Classify(
            ToCommandIdentity(ack),
            target,
            knownPrior);
        if (ownership == UnityResDBCommandSlotOwnership.Target)
        {
            return null;
        }
        if (ownership == UnityResDBCommandSlotOwnership.Unknown)
        {
            throw new ProjectServiceContractException(
                "external_command_ack_ownership_unknown",
                "External command acknowledgement has unknown or foreign project ownership.");
        }

        var bytes = File.ReadAllBytes(Paths.RequireOwned(
            path,
            "external command acknowledgement"));
        if (!bytes.AsSpan().SequenceEqual(ack.ToCanonicalBytes()))
        {
            throw new ProjectServiceContractException(
                "external_control_noncanonical",
                "External command acknowledgement changed during retirement admission.");
        }
        var diagnosticRoot = Paths.RequireOwned(
            Path.Combine(Paths.CommandHistoryRoot, slot.ToString().ToLowerInvariant()),
            "external command acknowledgement retirement diagnostic root");
        Directory.CreateDirectory(diagnosticRoot);
        var digest = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var diagnostic = new UnityResDBCommandAckRetirementDiagnostic(
            digest,
            ack.CommandId,
            ack.ConfigHash,
            ack.Disposition,
            ack.InstanceId,
            ack.PackageVersion,
            ack.ProjectId,
            slot switch
            {
                ExternalCommandSlot.Index => "index",
                ExternalCommandSlot.RunControl => "run_control",
                ExternalCommandSlot.Cancel => "cancel",
                _ => throw new ArgumentOutOfRangeException(nameof(slot))
            });
        var diagnosticBytes = diagnostic.ToCanonicalBytes();
        var diagnosticPath = Paths.RequireOwned(
            Path.Combine(diagnosticRoot, digest + ".retired.json"),
            "external command acknowledgement retirement diagnostic");
        if (File.Exists(diagnosticPath))
        {
            if (!File.ReadAllBytes(diagnosticPath).AsSpan().SequenceEqual(diagnosticBytes))
            {
                throw new ProjectServiceContractException(
                    "external_command_ack_retirement_diagnostic_drift",
                    "External command acknowledgement retirement diagnostic differs from the live record.");
            }
        }
        else
        {
            using var stream = new FileStream(
                diagnosticPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.Read,
                4096,
                FileOptions.WriteThrough);
            stream.Write(diagnosticBytes);
            stream.Flush(flushToDisk: true);
        }
        if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
        {
            throw new ProjectServiceContractException(
                "external_command_ack_drift",
                "External command acknowledgement changed before retirement.");
        }
        File.Delete(path);
        retirementFaultInjector?.Invoke(ExternalCommandRetirementPoint.AfterPriorAckDiscarded);
        return diagnostic.Description;
    }

    private IReadOnlyList<ExternalProjectConfiguration> ReadKnownPriorBindings(
        ExternalProjectConfiguration target)
    {
        if (!Directory.Exists(Paths.BindingHistoryRoot))
        {
            return Array.Empty<ExternalProjectConfiguration>();
        }
        var result = new List<ExternalProjectConfiguration>();
        foreach (var path in Directory.EnumerateFileSystemEntries(Paths.BindingHistoryRoot))
        {
            Paths.RequireOwned(path, "project binding history record");
            if (Directory.Exists(path) ||
                !path.EndsWith(".project.json", StringComparison.Ordinal))
            {
                throw new ProjectServiceContractException(
                    "external_binding_history_invalid",
                    "Project binding history contains an unknown entry.");
            }
            var configuration = ExternalControlProtocol.ReadCanonical<ExternalProjectConfiguration>(
                Paths,
                path,
                "project binding history record",
                value => value.Validate(projectPaths.ProjectRoot));
            if (Path.GetFileName(path) !=
                    Convert.ToHexString(SHA256.HashData(configuration.ToCanonicalBytes()))
                        .ToLowerInvariant() + ".project.json")
            {
                throw new ProjectServiceContractException(
                    "external_binding_history_invalid",
                    "Project binding history record name does not match its digest.");
            }
            if (configuration.ProjectId != target.ProjectId ||
                configuration.InstanceId != target.InstanceId ||
                configuration.ConfigurationHash != target.ConfigurationHash)
            {
                result.Add(configuration);
            }
        }
        return result;
    }

    private static UnityResDBCommandSlotIdentity ToCommandIdentity(
        ExternalProjectConfiguration configuration) => new(
            configuration.ProjectId,
            configuration.InstanceId,
            configuration.ConfigurationHash,
            configuration.PackageVersion);

    private static UnityResDBCommandSlotIdentity ToCommandIdentity(
        ExternalCommandAck ack) => new(
            ack.ProjectId,
            ack.InstanceId,
            ack.ConfigHash,
            ack.PackageVersion);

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

        RequireReservedClaim(command, persisted);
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

        retirementFaultInjector?.Invoke(ExternalCommandRetirementPoint.BeforeClaimRetired);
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

    public void WriteStatus(
        ExternalServiceStatusV2 status,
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

    public void WriteStatus(
        ExternalServiceStatusV3 status,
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

    public ExternalServiceStatusV2? ReadStatusV2(
        ExternalProjectConfiguration configuration)
    {
        if (!File.Exists(Paths.ServiceStatusPath))
        {
            return null;
        }

        using (var document = JsonDocument.Parse(File.ReadAllBytes(Paths.ServiceStatusPath)))
        {
            if (document.RootElement.GetProperty("status_schema").GetString() ==
                ExternalControlProtocol.StatusSchemaV3)
            {
                var v3 = ReadStatusV3(configuration) ??
                    throw new InvalidDataException("External Project Service v3 status is missing.");
                var projected = new ExternalServiceStatusV2(
                    v3.ActiveGeneration,
                    v3.AssetCount,
                    v3.ConfigHash,
                    v3.ConflictedMetaPaths,
                    v3.ConflictedMetaPathsTruncated,
                    v3.ConflictedMetaSkippedCount,
                    v3.CoveragePolicy,
                    v3.CpuMs,
                    v3.DatabaseBytes,
                    v3.Dirty,
                    v3.EdgeCount,
                    v3.ElapsedMs,
                    v3.FirstFullComplete,
                    v3.InstanceId,
                    v3.LastError,
                    v3.PackageVersion,
                    v3.Paused,
                    v3.ProcessedRecords,
                    v3.ProjectId,
                    v3.ServiceState,
                    ExternalControlProtocol.StatusSchemaV2,
                    v3.TotalRecords,
                    v3.UnityAppliedWatermark,
                    v3.UnityObservedWatermark,
                    v3.UnityUpdateState,
                    v3.UpdatedUtc,
                    v3.WorkerPhase,
                    v3.WorkingSetBytes);
                projected.Validate(configuration);
                return projected;
            }
        }

        return ExternalControlProtocol.ReadCanonical<ExternalServiceStatusV2>(
            Paths,
            Paths.ServiceStatusPath,
            "external Project Service v2 status",
            value => value.Validate(configuration));
    }

    public ExternalServiceStatusV3? ReadStatusV3(
        ExternalProjectConfiguration configuration)
    {
        if (!File.Exists(Paths.ServiceStatusPath))
        {
            return null;
        }

        return ExternalControlProtocol.ReadCanonical<ExternalServiceStatusV3>(
            Paths,
            Paths.ServiceStatusPath,
            "external Project Service v3 status",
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

internal sealed record ExternalServiceStatusV2Snapshot(
    string Generation,
    string CoveragePolicy,
    int ConflictedMetaSkippedCount,
    IReadOnlyList<string> ConflictedMetaPaths,
    bool ConflictedMetaPathsTruncated,
    ImportQueueUpdateStateV2 UnityUpdateState,
    string LastError);

internal sealed record ExternalCommandStatusProjection(
    string CommandId,
    string Command,
    string Publication,
    string Completion,
    string Generation)
{
    public static ExternalCommandStatusProjection None { get; } = new(
        "", "", "none", "none", "");

    public static ExternalCommandStatusProjection Pending(
        ExternalEditorCommand command,
        string publication = "unproven",
        string generation = "")
    {
        ArgumentNullException.ThrowIfNull(command);
        return new ExternalCommandStatusProjection(
            command.CommandId,
            command.Command,
            publication,
            "pending",
            generation);
    }

    public ExternalCommandStatusProjection Completed() => this with
    {
        Completion = "completed"
    };
}

internal interface IExternalServiceStatusV2Source
{
    ExternalServiceStatusV2Snapshot? Observe();
}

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
    private readonly IExternalServiceStatusV2Source? statusV2Source;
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
    private string? projectedCounterGeneration;
    private ExternalCommandStatusProjection commandStatus =
        ExternalCommandStatusProjection.None;
    private readonly bool allowKnownPriorAckRetirement;

    public ExternalProjectServiceAdapter(
        ExternalControlStore store,
        string? activeGeneration = null,
        IExternalControlClock? clock = null,
        IExternalEditorProcessProbe? editorProcessProbe = null,
        IExternalWorkerProcessProbe? workerProcessProbe = null,
        IndexLifecycleServiceIdentity? serviceIdentity = null,
        IIndexJobMonotonicClock? timingClock = null,
        IExternalServiceStatusV2Source? statusV2Source = null,
        bool allowKnownPriorAckRetirement = false)
    {
        this.store = store ?? throw new ArgumentNullException(nameof(store));
        configuration = store.ReadFormalConfiguration();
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
        this.statusV2Source = statusV2Source;
        this.allowKnownPriorAckRetirement = allowKnownPriorAckRetirement;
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

        var claim = allowKnownPriorAckRetirement
            ? store.ReadClaimForTerminalRecovery(ExternalCommandSlot.Index, configuration)
            : store.PeekCommand(ExternalCommandSlot.Index, configuration);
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
        var claim = allowKnownPriorAckRetirement
            ? store.ReadClaimForTerminalRecovery(ExternalCommandSlot.Index, configuration)
            : store.PeekCommand(ExternalCommandSlot.Index, configuration);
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

    public void RestoreRestartCommandProjection(
        ExternalEditorCommand claim,
        FastFullRebuildWorkerResult? recovered = null)
    {
        ArgumentNullException.ThrowIfNull(claim);
        claim.Validate(configuration);
        if (claim.Slot != ExternalCommandSlot.Index || !IsFullRebuildCommand(claim.Command))
        {
            throw new ProjectServiceContractException(
                "external_index_recovery_identity_mismatch",
                "Restart projection requires the current claimed Fast command.");
        }

        commandStatus = ExternalCommandStatusProjection.Pending(claim);
        if (recovered == null)
        {
            return;
        }

        ValidateFastTerminal(recovered, claim);
        if (recovered.Published)
        {
            commandStatus = ExternalCommandStatusProjection.Pending(
                claim,
                "published",
                recovered.Generation);
        }
    }

    public void PublishRecoveryFailure(ProjectServiceContractException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        PublishCompletionFailure(exception);
    }

    private void PublishCompletionFailure(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        lastError = BoundStatusError(exception is ProjectServiceContractException contract
            ? contract.Code + ": " + contract.Message
            : exception.GetType().Name + ": " + exception.Message);
        workerPhase = "failed";
        PublishStatus(forceFailed: true);
    }

    public bool ProcessOnce(string? ownedIndexCommandId = null)
    {
        lastError = "";
        try
        {
            ObserveEditorSession();
            ProcessCancel(ownedIndexCommandId);
            ProcessRunControl();
            ProcessProfileActivation();
            ProcessIndex(ownedIndexCommandId);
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

    internal Action<string, string>? CancellationObserved { get; set; }
    private void ObserveCancellation(string source, string stage)
    { try { CancellationObserved?.Invoke(source, stage); } catch { } }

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
        if (disposition is "failed" or "blocked" && result?.MemorySummary is { } memorySummary)
        {
            var suffix = "; " + memorySummary.Describe();
            var message = BoundStatusError(errorMessage);
            var maximumMessageLength = 4096 - suffix.Length;
            if (message.Length > maximumMessageLength)
            {
                if (maximumMessageLength > 0 && char.IsHighSurrogate(message[maximumMessageLength - 1]))
                    maximumMessageLength--;
                message = message[..maximumMessageLength];
            }
            errorMessage = message + suffix;
        }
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
                    FastFullRebuildWorkerResult.ScopedSchema or
                    FastFullRebuildWorkerResult.MetaCoverageSchema or
                    FastFullRebuildWorkerResult.MemorySchema) &&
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
        if (completedCommand != null)
        {
            commandStatus = ExternalCommandStatusProjection.Pending(
                completedCommand,
                published ? "published" : "not_published",
                publishedGeneration ?? "");
        }

        ExternalCommandAck? durableAck = null;
        try
        {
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
                    errorMessage,
                    allowKnownPriorAckRetirement);
            }

            var workerPaths = new IndexWorkerPaths(store.ProjectPaths, lifecycleJobId);
            var hasPersistedWorkerResult = result != null &&
                result.JobId == lifecycleJobId && File.Exists(workerPaths.ResultPath);
            var resultSchema = terminalResultSchema ?? (hasPersistedWorkerResult
                ? result!.Schema
                : published ? IndexWorkerResult.ExpectedSchema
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
        }
        catch (Exception exception)
        {
            try
            {
                PublishCompletionFailure(exception);
            }
            catch
            {
            }
            throw;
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
        lastError = disposition is "failed" or "blocked"
            ? errorCode + ": " + errorMessage
            : "";
        activeIndexCommand = null;
        activeInternalJobId = null;
        if (completedCommand != null)
        {
            commandStatus = commandStatus.Completed();
        }
        PublishStatus(forceFailed: disposition is "failed" or "blocked");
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
                    : result.FailureAttribution?.Initiating is { } failure
                        ? failure.Classification + "; stage=" + failure.Stage + "; " + failure.Summary +
                            (result.MemorySummary == null ? "" : "; " + result.MemorySummary.Describe())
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
        if (!IndexWorkerProtocol.FastResultContentEquals(result, persisted) ||
            result.JobId != jobId ||
            handoff.ProjectId != configuration.ProjectId ||
            handoff.ConfigurationSha256 != configuration.ConfigurationHash ||
            claim != null && claim.Command ==
                SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity !=
                (handoff.CoveragePolicyIdentity ==
                    SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity) ||
            (claim?.Command == SourceEpochWorkerFastHandoff.CanonicalCommandIdentity ||
                claim == null) && handoff.CoveragePolicyIdentity is not (
                    SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity or
                    SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity) ||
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
                 active.CoverageSchema != (handoff.CoveragePolicyIdentity switch
                 {
                     SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity =>
                         Aggregator.AggregatorDatabase.MetaCoverageSchema,
                     SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity =>
                         Aggregator.AggregatorDatabase.ScopedCoverageSchema,
                     _ => Aggregator.AggregatorDatabase.CoverageSchema
                 }) ||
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
        var preserveMetaCoverage = new Aggregator.ImmutableGenerationPublisher(
            store.ProjectPaths.RunRoot,
            store.ProjectPaths.PublicationRoot).ReadActive()?.CoverageSchema ==
            Aggregator.AggregatorDatabase.MetaCoverageSchema;
        var jobKind = preserveMetaCoverage
            ? IndexJobKind.ManualFull
            : IndexJobKind.Incremental;
        var timing = ServiceIndexJobTimingSession.TryStart(
            "job-" + Guid.Parse(internalJobId).ToString("N"),
            jobKind,
            "internal",
            timingClock);
        var disposition = coordinator.RequestIndex(
            jobKind,
            IndexRequestOrigin.AutomaticMaintenance);
        if (disposition == IndexRequestDisposition.Started)
        {
            StartInternalJob(internalJobId, timing);
        }

        PublishStatus(forceFailed: false);
        return disposition;
    }

    // Formal maintenance still builds a complete Full candidate; the coordinator's
    // automatic origin uses Incremental solely to preserve its existing admission rules.
    public IndexRequestDisposition SignalFormalBaseMaintenance()
    {
        var snapshot = coordinator.Snapshot();
        if (!editorOpen || snapshot.Paused || snapshot.Phase != ServicePhase.Idle ||
            !snapshot.HasCompleteActiveIndex) return IndexRequestDisposition.Rejected;
        var id = Guid.NewGuid().ToString("D");
        var timing = ServiceIndexJobTimingSession.TryStart("job-" + Guid.Parse(id).ToString("N"),
            IndexJobKind.Incremental, "internal", timingClock);
        var disposition = coordinator.RequestIndex(IndexJobKind.Incremental, IndexRequestOrigin.AutomaticMaintenance);
        if (disposition == IndexRequestDisposition.Started) StartInternalJob(id, timing);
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
            if (coordinator.Snapshot().ActiveWorkers == 1)
            {
                ObserveCancellation("editor_close_observed", "editor_session_observation");
                coordinator.RequestCancellation();
            }
            coordinator.EditorClosed();
        }
    }

    private void ProcessCancel(string? ownedIndexCommandId)
    {
        if (store.PeekCommand(ExternalCommandSlot.Cancel, configuration) == null)
        {
            return;
        }

        var cancel = store.TryClaim(ExternalCommandSlot.Cancel, configuration)
            ?? throw new ProjectServiceContractException(
                "external_cancel_claim_lost",
                "Cancellation request disappeared during claim.");
        var pendingIndex = store.PeekCommand(ExternalCommandSlot.Index, configuration);
        var terminal = pendingIndex == null
            ? WorkerTerminalObservation.NotLaunched
            : IsOwnedIndexCommand(pendingIndex, ownedIndexCommandId) &&
                !File.Exists(new IndexWorkerPaths(store.ProjectPaths,
                    "job-" + Guid.Parse(pendingIndex.CommandId).ToString("N")).ResultPath)
            ? WorkerTerminalObservation.Live
            : EnsurePostLaunchResultAvailable(pendingIndex);
        if (terminal == WorkerTerminalObservation.TerminalResultReady)
        {
            store.CompleteClaim(
                cancel,
                configuration,
                "rejected",
                clock.UtcNow,
                "index_command_already_terminal",
                "The matching Index command already has terminal evidence; use its recovery path.");
            return;
        }
        if (coordinator.Snapshot().ActiveWorkers == 1)
        {
            ObserveCancellation("user_cancel", "cancel_command");
            coordinator.RequestCancellation();
        }
        else
        {
            if (pendingIndex != null)
            {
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
                if (terminal == WorkerTerminalObservation.Live)
                {
                    var kind = pendingIndex.Command is "fast_full_rebuild_v1" or
                        "full_rebuild_v1" or "full_rebuild_v2"
                            ? coordinator.Snapshot().HasCompleteActiveIndex
                                ? IndexJobKind.ManualFull
                                : IndexJobKind.FirstFull
                            : IndexJobKind.Incremental;
                    coordinator.AdoptRecoveredJob(
                        kind,
                        "job-" + Guid.Parse(pendingIndex.CommandId).ToString("N"));
                    activeIndexCommand = pendingIndex;
                    workerPhase = "cancelling";
                    ObserveCancellation("user_cancel", "cancel_command_recovery");
                    coordinator.RequestCancellation();
                    store.CompleteClaim(cancel, configuration, "completed", clock.UtcNow);
                    return;
                }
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

    private bool IsOwnedIndexCommand(ExternalEditorCommand command, string? ownedIndexCommandId) =>
        ownedIndexCommandId != null && command.CommandId == ownedIndexCommandId &&
        activeIndexCommand?.CommandId == ownedIndexCommandId && coordinator.Snapshot().ActiveWorkers == 1;

    private void ProcessIndex(string? ownedIndexCommandId)
    {
        if (activeIndexCommand != null)
        {
            // The host's pending task and launcher supervise this exact worker, including startup.
            // All callers without that ownership retain strict orphan/heartbeat reconciliation.
            if (!IsOwnedIndexCommand(activeIndexCommand, ownedIndexCommandId))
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
            "fast_full_rebuild_v1" or "full_rebuild_v1" or "full_rebuild_v2" =>
                snapshot.HasCompleteActiveIndex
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
        if (postLaunch == WorkerTerminalObservation.TerminalResultReady)
        {
            // The host recovery path closes this exact result. Admission must not
            // launch another Worker while terminal evidence is awaiting convergence.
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
            SourceEpochWorkerFastHandoff.CanonicalCommandIdentity or
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity;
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
        var cpuMs = checked((long)process.TotalProcessorTime.TotalMilliseconds);
        var dirty = snapshot.TailPending || snapshot.DirtyAfterDrain;
        var updatedUtc = ExternalControlProtocol.FormatUtc(clock.UtcNow);
        var v2 = statusV2Source?.Observe();
        if (v2 != null)
        {
            TryRefreshPublishedCounterProjection(v2.Generation);
        }

        var projectedCommand = activeIndexCommand != null &&
            commandStatus.CommandId != activeIndexCommand.CommandId
                ? ExternalCommandStatusProjection.Pending(activeIndexCommand)
                : commandStatus;
        commandStatus = projectedCommand;
        var statusGeneration = projectedCommand.Publication == "published"
            ? projectedCommand.Generation
            : v2?.Generation ?? activeGeneration ?? "";
        var statusV3 = new ExternalServiceStatusV3(
            statusGeneration,
            assetCount,
            projectedCommand.Command,
            projectedCommand.Completion,
            projectedCommand.Generation,
            projectedCommand.CommandId,
            projectedCommand.Publication,
            configuration.ConfigurationHash,
            v2?.ConflictedMetaPaths ?? Array.Empty<string>(),
            v2?.ConflictedMetaPathsTruncated ?? false,
            v2?.ConflictedMetaSkippedCount ?? 0,
            v2?.CoveragePolicy ?? "",
            cpuMs,
            databaseBytes,
            dirty,
            edgeCount,
            elapsed.ElapsedMilliseconds,
            statusGeneration.Length != 0,
            configuration.InstanceId,
            v2 is { LastError.Length: > 0 } ? v2.LastError : lastError,
            configuration.PackageVersion,
            snapshot.Paused,
            processedRecords,
            configuration.ProjectId,
            serviceState,
            ExternalControlProtocol.StatusSchemaV3,
            totalRecords,
            v2?.UnityUpdateState.AppliedWatermark,
            v2?.UnityUpdateState.ObservedWatermark,
            v2?.UnityUpdateState.Value ?? ImportQueueUpdateStateV2.Unavailable,
            updatedUtc,
            workerPhase,
            process.WorkingSet64);
        store.WriteStatus(statusV3, configuration);
    }

    private void TryRefreshPublishedCounterProjection(string generation)
    {
        if (string.Equals(projectedCounterGeneration, generation, StringComparison.Ordinal))
        {
            return;
        }

        try
        {
            var publisher = new Aggregator.ImmutableGenerationPublisher(
                store.ProjectPaths.RunRoot,
                store.ProjectPaths.PublicationRoot);
            var published = publisher.ReadActiveForQuery();
            if (published == null ||
                !string.Equals(published.Generation, generation, StringComparison.Ordinal))
            {
                return;
            }

            var counters = Aggregator.AggregatorDatabase.ValidatePublishedForQuery(
                published.DatabasePath);
            assetCount = counters.AssetCount;
            edgeCount = counters.EdgeCount;
            databaseBytes = published.DatabaseBytes;
            projectedCounterGeneration = generation;
        }
        catch
        {
            // Status counters are diagnostic projections. A read/validation fault must not
            // change the accepted terminal result, acknowledgement, lifecycle, or generation.
        }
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
