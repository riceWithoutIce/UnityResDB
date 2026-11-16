using System.Diagnostics;

namespace Rice.UnityResDB.ProjectService;

internal sealed record IndexLifecycleServiceIdentity(
    string LaunchId,
    long ProcessId,
    long ProcessStartUtcTicks)
{
    public static IndexLifecycleServiceIdentity Current()
    {
        using var process = Process.GetCurrentProcess();
        return new IndexLifecycleServiceIdentity(
            "service-" + process.Id.ToString(System.Globalization.CultureInfo.InvariantCulture) +
            "-" + process.StartTime.ToUniversalTime().Ticks.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            process.Id,
            process.StartTime.ToUniversalTime().Ticks);
    }
}

internal sealed record IndexLifecycleReceipt(
    string Schema,
    string JobId,
    string JobKind,
    string Origin,
    string ProjectId,
    string InstanceId,
    string ConfigurationHash,
    string PackageVersion,
    string CommandId,
    string Command,
    string Authority,
    string RequestSha256,
    string ClaimSha256,
    string ClaimUtc,
    string ServiceLaunchId,
    long ServiceProcessId,
    long ServiceProcessStartUtcTicks,
    string WorkerLaunchId,
    long WorkerProcessId,
    long WorkerProcessStartUtcTicks,
    int SuccessfulLaunchCount,
    int MaximumConcurrentWorkers,
    bool DuplicateLaunchRejected,
    string Stage,
    string TerminalState,
    string ResultSchema,
    string ResultSha256,
    string Generation,
    string AckSha256,
    string CompletedUtc,
    bool ClaimRetirementEligible)
{
    public const string ExpectedSchema = "resdb-project-service-index-lifecycle-v1";

    public bool IsTerminal => Stage == "terminal";

    public void Validate(ExternalProjectConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (Schema != ExpectedSchema || !IndexWorkerProtocol.IsJobId(JobId) ||
            Origin is not ("external" or "internal") ||
            JobKind is not ("fast_full_rebuild_v1" or "full_rebuild_v1" or "full_rebuild_v2" or "full_index" or "incremental_index" or "FirstFull" or
                "ManualFull" or "Incremental" or "TailReconcile") ||
            Stage is not ("request_validated" or "claimed" or "worker_launched" or "terminal") ||
            PackageVersion != configuration.PackageVersion ||
            ProjectId != configuration.ProjectId ||
            InstanceId != configuration.InstanceId ||
            ConfigurationHash != configuration.ConfigurationHash ||
            SuccessfulLaunchCount is < 0 or > 1 ||
            MaximumConcurrentWorkers is < 0 or > 1 ||
            ClaimRetirementEligible != IsTerminal)
        {
            throw new ProjectServiceContractException(
                "index_lifecycle_receipt_invalid",
                "Index lifecycle receipt violates the strict identity or state contract.");
        }

        ExternalControlProtocol.RequireCanonicalText(JobId, "lifecycle.job_id", 128, false);
        ExternalControlProtocol.RequireCanonicalText(JobKind, "lifecycle.job_kind", 64, false);
        ExternalControlProtocol.RequireCanonicalText(ServiceLaunchId, "lifecycle.service_launch_id", 256, false);
        ExternalControlProtocol.RequireSafe(ServiceProcessId, "lifecycle.service_process_id", true);
        if (ServiceProcessStartUtcTicks <= 0)
        {
            throw Invalid("The service process start identity must be positive.");
        }

        if (Origin == "external")
        {
            ExternalControlProtocol.RequireUuidV4(CommandId, "lifecycle.command_id");
            ExternalControlProtocol.RequireCanonicalText(Command, "lifecycle.command", 64, false);
            ExternalControlProtocol.RequireCanonicalText(Authority, "lifecycle.authority", 64, false);
            if (Authority != ExternalControlProtocol.CommandAuthority ||
                Command is not ("fast_full_rebuild_v1" or "full_rebuild_v1" or "full_rebuild_v2" or "full_index" or "incremental_index") ||
                JobKind != Command ||
                JobId != "job-" + Guid.Parse(CommandId).ToString("N"))
            {
                throw Invalid("External lifecycle command identity is inconsistent.");
            }
            ExternalControlProtocol.RequireSha256(RequestSha256, "lifecycle.request_sha256");
            if (Stage is "claimed" or "worker_launched" or "terminal")
            {
                ExternalControlProtocol.RequireSha256(ClaimSha256, "lifecycle.claim_sha256");
                ExternalControlProtocol.RequireUtc(ClaimUtc, "lifecycle.claim_utc");
                if (ClaimSha256 != RequestSha256)
                {
                    throw Invalid("External request and claim hashes must be identical.");
                }
            }
            else if (ClaimSha256.Length != 0 || ClaimUtc.Length != 0)
            {
                throw Invalid("Unclaimed external receipt contains claim evidence.");
            }
        }
        else if (CommandId.Length != 0 || Command.Length != 0 || Authority.Length != 0 ||
                 RequestSha256.Length != 0 || ClaimSha256.Length != 0 || ClaimUtc.Length != 0)
        {
            throw Invalid("Internal lifecycle receipt contains external command evidence.");
        }

        var workerObserved = Stage == "worker_launched" ||
            (Stage == "terminal" && SuccessfulLaunchCount != 0);
        if (workerObserved)
        {
            ExternalControlProtocol.RequireUuidV4(WorkerLaunchId, "lifecycle.worker_launch_id");
            ExternalControlProtocol.RequireSafe(WorkerProcessId, "lifecycle.worker_process_id", true);
            if (WorkerProcessStartUtcTicks <= 0)
            {
                throw Invalid("The Worker process start identity must be positive.");
            }
            if (SuccessfulLaunchCount != 1 || MaximumConcurrentWorkers != 1)
            {
                throw Invalid("A launched lifecycle receipt must prove one bounded Worker launch.");
            }
        }
        else if (Stage != "terminal" && (WorkerLaunchId.Length != 0 || WorkerProcessId != 0 ||
                 WorkerProcessStartUtcTicks != 0 || SuccessfulLaunchCount != 0 ||
                 MaximumConcurrentWorkers != 0))
        {
            throw Invalid("Pre-launch lifecycle receipt contains Worker evidence.");
        }
        else if (Stage == "terminal" && SuccessfulLaunchCount == 0 &&
                 (WorkerLaunchId.Length != 0 || WorkerProcessId != 0 ||
                  WorkerProcessStartUtcTicks != 0 || MaximumConcurrentWorkers != 0))
        {
            throw Invalid("A non-launched terminal receipt contains Worker identity.");
        }

        if (Stage == "terminal")
        {
            if (TerminalState is not ("published" or "failed" or "cancelled" or "blocked") ||
                ResultSchema is not (FastFullRebuildWorkerResult.ExpectedSchema or
                    FastFullRebuildWorkerResult.ScopedSchema or
                    FastFullRebuildWorkerResult.MetaCoverageSchema or
                    FastFullRebuildWorkerResult.MemorySchema or IndexWorkerResult.MemorySchema or
                    IndexWorkerResult.ExpectedSchema or IndexWorkerResult.FormalSchema or
                    IndexLifecycleServiceTerminal.ExpectedSchema) ||
                (TerminalState == "blocked" &&
                    (Command is not ("fast_full_rebuild_v1" or "full_rebuild_v1" or
                            "full_rebuild_v2") ||
                     ResultSchema != FastFullRebuildWorkerResult.MemorySchema && ResultSchema != (Command switch
                     {
                         "full_rebuild_v2" => FastFullRebuildWorkerResult.MetaCoverageSchema,
                         "full_rebuild_v1" => FastFullRebuildWorkerResult.ScopedSchema,
                         _ => FastFullRebuildWorkerResult.ExpectedSchema
                     }))) ||
                (TerminalState == "published" && ResultSchema is not (
                    FastFullRebuildWorkerResult.ExpectedSchema or
                    FastFullRebuildWorkerResult.ScopedSchema or
                    FastFullRebuildWorkerResult.MetaCoverageSchema or
                    FastFullRebuildWorkerResult.MemorySchema or IndexWorkerResult.MemorySchema or
                    IndexWorkerResult.ExpectedSchema or IndexWorkerResult.FormalSchema)))
            {
                throw Invalid("Terminal lifecycle receipt has an invalid result identity.");
            }

            ExternalControlProtocol.RequireSha256(ResultSha256, "lifecycle.result_sha256");
            ExternalControlProtocol.RequireUtc(CompletedUtc, "lifecycle.completed_utc");
            if (TerminalState == "published" && SuccessfulLaunchCount != 1)
            {
                throw Invalid("A published lifecycle receipt must prove one Worker launch.");
            }
            if (TerminalState == "published")
            {
                ExternalControlProtocol.RequireUuidV4(Generation, "lifecycle.generation");
            }
            else if (Generation.Length != 0)
            {
                throw Invalid("Failed or cancelled lifecycle evidence cannot name a generation.");
            }

            if (Origin == "external")
            {
                ExternalControlProtocol.RequireSha256(AckSha256, "lifecycle.ack_sha256");
            }
            else if (AckSha256.Length != 0)
            {
                throw Invalid("Internal lifecycle evidence cannot name an external acknowledgement.");
            }
        }
        else if (TerminalState.Length != 0 || ResultSchema.Length != 0 ||
                 ResultSha256.Length != 0 || Generation.Length != 0 || AckSha256.Length != 0 ||
                 CompletedUtc.Length != 0 || ClaimRetirementEligible)
        {
            throw Invalid("Non-terminal lifecycle receipt contains terminal evidence.");
        }
    }

    private static ProjectServiceContractException Invalid(string message) =>
        new("index_lifecycle_receipt_invalid", message);
}

internal sealed record IndexWorkerLaunchObservation(
    string LaunchId,
    long ProcessId,
    long ProcessStartUtcTicks);

internal sealed record IndexLifecycleServiceTerminal(
    string Schema,
    string JobId,
    string State,
    string ErrorCode,
    string ErrorMessage)
{
    public const string ExpectedSchema = "resdb-project-service-index-terminal-v1";
}

internal sealed class IndexLifecycleReceiptStore
{
    private readonly ExternalControlPaths receiptPaths;
    private readonly IExternalControlAtomicReplace atomicReplace;

    public IndexLifecycleReceiptStore(
        ProjectServicePaths projectPaths,
        string jobId,
        IExternalControlAtomicReplace? atomicReplace = null)
    {
        ArgumentNullException.ThrowIfNull(projectPaths);
        var workerPaths = new IndexWorkerPaths(projectPaths, jobId);
        receiptPaths = new ExternalControlPaths(projectPaths, workerPaths.ControlRoot);
        this.atomicReplace = atomicReplace ?? SystemExternalControlAtomicReplace.Instance;
        Path = workerPaths.LifecycleReceiptPath;
    }

    public string Path { get; }

    public IndexLifecycleReceipt? Read(ExternalProjectConfiguration configuration)
    {
        if (!File.Exists(Path))
        {
            return null;
        }

        return ExternalControlProtocol.ReadCanonical<IndexLifecycleReceipt>(
            receiptPaths,
            Path,
            "Index lifecycle receipt",
            value => value.Validate(configuration));
    }

    public IndexLifecycleReceipt EnsureExternalRequest(
        ExternalEditorCommand command,
        ExternalProjectConfiguration configuration,
        IndexLifecycleServiceIdentity service,
        DateTimeOffset now,
        bool claimAlreadyExists)
    {
        command.Validate(configuration);
        var requestHash = Hash(command.ToCanonicalBytes());
        var current = Read(configuration);
        if (current != null)
        {
            ValidateIdentity(current, command, requestHash);
            if (claimAlreadyExists && current.Stage == "request_validated")
            {
                return Write(current with
                {
                    Stage = "claimed",
                    ClaimSha256 = requestHash,
                    ClaimUtc = ExternalControlProtocol.FormatUtc(now),
                    ClaimRetirementEligible = false
                }, configuration);
            }

            return current;
        }

        if (claimAlreadyExists)
        {
            throw new ProjectServiceContractException(
                "index_lifecycle_receipt_missing",
                "An existing Index claim has no pre-claim lifecycle evidence.");
        }

        var receipt = NewBase(
            "job-" + Guid.Parse(command.CommandId).ToString("N"),
            command.Command,
            "external",
            command.ProjectId,
            command.InstanceId,
            command.ConfigHash,
            command.PackageVersion,
            service,
            command.CommandId,
            command.Command,
            command.Authority,
            requestHash,
            "",
            "",
            "request_validated");
        return Write(receipt, configuration);
    }

    public IndexLifecycleReceipt MarkClaimed(
        ExternalEditorCommand command,
        ExternalProjectConfiguration configuration,
        DateTimeOffset now)
    {
        command.Validate(configuration);
        var hash = Hash(command.ToCanonicalBytes());
        var current = Read(configuration) ?? throw Missing();
        ValidateIdentity(current, command, hash);
        if (current.Stage == "request_validated")
        {
            return Write(current with
            {
                Stage = "claimed",
                ClaimSha256 = hash,
                ClaimUtc = ExternalControlProtocol.FormatUtc(now),
                ClaimRetirementEligible = false
            }, configuration);
        }

        return current;
    }

    public IndexLifecycleReceipt EnsureInternal(
        string jobId,
        string jobKind,
        ExternalProjectConfiguration configuration,
        IndexLifecycleServiceIdentity service,
        DateTimeOffset now)
    {
        var current = Read(configuration);
        if (current != null)
        {
            if (current.Origin != "internal" || current.JobId != jobId || current.JobKind != jobKind)
            {
                throw new ProjectServiceContractException(
                    "index_lifecycle_receipt_identity_conflict",
                    "The existing lifecycle receipt belongs to another internal job.");
            }

            return current;
        }

        return Write(NewBase(
            jobId,
            jobKind,
            "internal",
            configuration.ProjectId,
            configuration.InstanceId,
            configuration.ConfigurationHash,
            configuration.PackageVersion,
            service,
            "",
            "",
            "",
            "",
            "",
            "",
            "claimed"), configuration);
    }

    public IndexLifecycleReceipt MarkWorkerLaunched(
        ExternalProjectConfiguration configuration,
        IndexWorkerLaunchObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        ExternalControlProtocol.RequireUuidV4(observation.LaunchId, "worker_launch_id");
        ExternalControlProtocol.RequireSafe(observation.ProcessId, "worker_process_id", true);
        if (observation.ProcessStartUtcTicks <= 0)
        {
            throw new ProjectServiceContractException(
                "index_lifecycle_receipt_invalid",
                "Worker process start identity must be positive.");
        }
        var current = Read(configuration) ?? throw Missing();
        if (current.Stage == "worker_launched" || current.Stage == "terminal")
        {
            if (current.WorkerLaunchId != observation.LaunchId ||
                current.WorkerProcessId != observation.ProcessId ||
                current.WorkerProcessStartUtcTicks != observation.ProcessStartUtcTicks)
            {
                throw new ProjectServiceContractException(
                    "index_lifecycle_receipt_identity_conflict",
                    "The lifecycle receipt already contains a different Worker launch identity.");
            }

            return current;
        }

        if (current.Stage != "claimed")
        {
            throw new ProjectServiceContractException(
                "index_lifecycle_receipt_order_invalid",
                "Worker launch evidence cannot precede a durable claim evidence stage.");
        }

        return Write(current with
        {
            Stage = "worker_launched",
            WorkerLaunchId = observation.LaunchId,
            WorkerProcessId = observation.ProcessId,
            WorkerProcessStartUtcTicks = observation.ProcessStartUtcTicks,
            SuccessfulLaunchCount = 1,
            MaximumConcurrentWorkers = 1,
            ClaimRetirementEligible = false
        }, configuration);
    }

    public IndexLifecycleReceipt MarkDuplicateLaunchRejected(
        ExternalProjectConfiguration configuration)
    {
        var current = Read(configuration) ?? throw Missing();
        if (current.Stage == "terminal")
        {
            throw new ProjectServiceContractException(
                "index_lifecycle_receipt_terminal_conflict",
                "Terminal lifecycle evidence cannot be changed by a later launch attempt.");
        }

        return current.DuplicateLaunchRejected
            ? current
            : Write(current with { DuplicateLaunchRejected = true }, configuration);
    }

    public IndexLifecycleReceipt MarkTerminal(
        ExternalProjectConfiguration configuration,
        IndexWorkerTerminalState state,
        string resultSha256,
        string resultSchema,
        string? generation,
        string? ackSha256,
        DateTimeOffset completedUtc)
    {
        var current = Read(configuration) ?? throw Missing();
        if (current.Stage == "terminal")
        {
            if (current.TerminalState != StateName(state) ||
                current.ResultSchema != resultSchema || current.ResultSha256 != resultSha256 ||
                current.Generation != (state == IndexWorkerTerminalState.Published ? generation : "") ||
                current.AckSha256 != (ackSha256 ?? ""))
            {
                throw new ProjectServiceContractException(
                    "index_lifecycle_receipt_terminal_conflict",
                    "The existing terminal lifecycle receipt disagrees with the recovered result.");
            }

            return current;
        }

        if (current.Stage != "worker_launched" &&
            !(current.Stage == "claimed" && state != IndexWorkerTerminalState.Published))
        {
            throw new ProjectServiceContractException(
                "index_lifecycle_receipt_order_invalid",
                "Terminal evidence cannot precede durable Worker launch evidence.");
        }

        var normalizedGeneration = state == IndexWorkerTerminalState.Published
            ? generation ?? throw new ProjectServiceContractException(
                "index_lifecycle_receipt_generation_missing",
                "Published terminal evidence requires a generation.")
            : "";
        if (state == IndexWorkerTerminalState.Published)
        {
            ExternalControlProtocol.RequireUuidV4(normalizedGeneration, "lifecycle.generation");
        }

        ExternalControlProtocol.RequireSha256(resultSha256, "lifecycle.result_sha256");
        if (current.Origin == "external")
        {
            ExternalControlProtocol.RequireSha256(ackSha256, "lifecycle.ack_sha256");
        }

        return Write(current with
        {
            Stage = "terminal",
            TerminalState = StateName(state),
            ResultSchema = resultSchema,
            ResultSha256 = resultSha256,
            Generation = normalizedGeneration,
            AckSha256 = ackSha256 ?? "",
            CompletedUtc = ExternalControlProtocol.FormatUtc(completedUtc),
            ClaimRetirementEligible = true
        }, configuration);
    }

    public static string Hash(ReadOnlySpan<byte> bytes) =>
        ExternalControlProtocol.ComputeSha256(bytes);

    public static string ServiceTerminalHash(
        string jobId,
        string state,
        string errorCode,
        string errorMessage) => Hash(ExternalControlProtocol.SerializeCanonical(
            new IndexLifecycleServiceTerminal(
                IndexLifecycleServiceTerminal.ExpectedSchema,
                jobId,
                state,
                errorCode,
                errorMessage)));

    private IndexLifecycleReceipt Write(
        IndexLifecycleReceipt receipt,
        ExternalProjectConfiguration configuration)
    {
        receipt.Validate(configuration);
        try
        {
            ExternalControlProtocol.WriteCanonical(
                receiptPaths,
                Path,
                receipt,
                replace: true,
                atomicReplace);
        }
        catch (IOException exception)
        {
            throw new ProjectServiceContractException(
                "index_lifecycle_receipt_write_failed",
                "The durable Index lifecycle receipt could not be published.",
                exception);
        }

        return receipt;
    }

    private static IndexLifecycleReceipt NewBase(
        string jobId,
        string jobKind,
        string origin,
        string projectId,
        string instanceId,
        string configurationHash,
        string packageVersion,
        IndexLifecycleServiceIdentity service,
        string commandId,
        string command,
        string authority,
        string requestSha,
        string claimSha,
        string claimUtc,
        string stage)
    {
        return new IndexLifecycleReceipt(
            IndexLifecycleReceipt.ExpectedSchema,
            jobId,
            jobKind,
            origin,
            projectId,
            instanceId,
            configurationHash,
            packageVersion,
            commandId,
            command,
            authority,
            requestSha,
            claimSha,
            claimUtc,
            service.LaunchId,
            service.ProcessId,
            service.ProcessStartUtcTicks,
            "",
            0,
            0,
            0,
            0,
            false,
            stage,
            "",
            "",
            "",
            "",
            "",
            "",
            false);
    }

    private static void ValidateIdentity(
        IndexLifecycleReceipt current,
        ExternalEditorCommand command,
        string requestHash)
    {
        if (current.Origin != "external" || current.CommandId != command.CommandId ||
            current.Command != command.Command || current.ProjectId != command.ProjectId ||
            current.InstanceId != command.InstanceId ||
            current.ConfigurationHash != command.ConfigHash || current.RequestSha256 != requestHash)
        {
            throw new ProjectServiceContractException(
                "index_lifecycle_receipt_identity_conflict",
                "The lifecycle receipt does not match the current external command.");
        }
    }

    private static string StateName(IndexWorkerTerminalState state) => state switch
    {
        IndexWorkerTerminalState.Published => "published",
        IndexWorkerTerminalState.Failed => "failed",
        IndexWorkerTerminalState.Cancelled => "cancelled",
        IndexWorkerTerminalState.Blocked => "blocked",
        _ => throw new ArgumentOutOfRangeException(nameof(state))
    };

    private static ProjectServiceContractException Missing() =>
        new("index_lifecycle_receipt_missing", "The Index lifecycle receipt is missing.");
}
