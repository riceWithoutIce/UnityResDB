namespace Rice.UnityResDB.ProjectService;

internal static class RebuildMeasurementContract
{
    public const string Schema = "resdb-rebuild-measurement-v1";
    public const string Observed = "observed";
    public const string NotApplicable = "not_applicable";
    public const string Unavailable = "unavailable";
    public const string Valid = "valid";
    public const string InvalidStatus = "invalid";
    public const string RequestMissing = "rebuild_measurement_request_missing";
    public const string RequestMalformed = "rebuild_measurement_request_malformed";
    public const string RequestIdentityMismatch = "rebuild_measurement_request_identity_mismatch";
    public const string ResultMissing = "rebuild_measurement_result_missing";
    public const string ResultMalformed = "rebuild_measurement_result_malformed";
    public const string ResultIdentityMismatch = "rebuild_measurement_result_identity_mismatch";
    public const string LifecycleMissing = "rebuild_measurement_lifecycle_missing";
    public const string LifecycleMalformed = "rebuild_measurement_lifecycle_malformed";
    public const string LifecycleIdentityMismatch = "rebuild_measurement_lifecycle_identity_mismatch";
    public const string ServiceTimingMissing = "rebuild_measurement_service_timing_missing";
    public const string ServiceTimingMalformed = "rebuild_measurement_service_timing_malformed";
    public const string ServiceTimingIdentityMismatch =
        "rebuild_measurement_service_timing_identity_mismatch";

    public static readonly string[] GroupNames =
    {
        "manifest_metadata",
        "source_evidence",
        "ordinary_yaml",
        "large_yaml",
        "fact_promotion",
        "sqlite_publication",
        "capacity_wait",
        "epoch_convergence",
        "cleanup_recovery"
    };

    public static void ValidateGroups(IReadOnlyList<RebuildMeasurementGroup> groups)
    {
        ArgumentNullException.ThrowIfNull(groups);
        if (groups.Count != GroupNames.Length)
        {
            throw Invalid("The measurement group array is incomplete.");
        }

        for (var index = 0; index < GroupNames.Length; index++)
        {
            var group = groups[index] ?? throw Invalid("A measurement group is null.");
            if (group.Name != GroupNames[index] ||
                group.Status is not (Observed or NotApplicable or Unavailable))
            {
                throw Invalid("Measurement groups must use the fixed ordered names and statuses.");
            }

            RequireSafe(group.OperationCount, "operation_count");
            RequireSafe(group.LogicalBytes, "logical_bytes");
            RequireSafe(group.ActualReadBytes, "actual_read_bytes");
            RequireSafe(group.WaitCount, "wait_count");
            RequireSafe(group.DurationMicroseconds, "duration_microseconds");
            RequireSafe(group.TransactionCount, "transaction_count");
            RequireSafe(group.CommitCount, "commit_count");
            RequireSafe(group.DurableCount, "durable_count");
            if (group.CommitCount > group.TransactionCount)
            {
                throw Invalid("Measurement commits cannot exceed transactions.");
            }

            if (group.Status != Observed &&
                (group.OperationCount != 0 || group.LogicalBytes != 0 ||
                 group.ActualReadBytes != 0 || group.WaitCount != 0 ||
                 group.DurationMicroseconds != 0 || group.TransactionCount != 0 ||
                 group.CommitCount != 0 || group.DurableCount != 0))
            {
                throw Invalid("Unavailable measurement groups must use canonical zero values.");
            }
        }
    }

    private static void RequireSafe(long value, string context)
    {
        ExternalControlProtocol.RequireSafe(value, "measurement." + context);
    }

    private static ProjectServiceContractException Invalid(string message) =>
        new("rebuild_measurement_invalid", message);
}

internal sealed record RebuildMeasurementGroup(
    string Name,
    string Status,
    long OperationCount,
    long LogicalBytes,
    long ActualReadBytes,
    long WaitCount,
    long DurationMicroseconds,
    long TransactionCount,
    long CommitCount,
    long DurableCount);

internal sealed record RebuildMeasurementReceipt(
    string Schema,
    string MeasurementStatus,
    string InvalidReason,
    string JobId,
    string JobKind,
    string Origin,
    string ProjectId,
    string InstanceId,
    string ConfigurationHash,
    string RequestSchema,
    string RequestSha256,
    string ClaimSha256,
    string WorkerLaunchId,
    string TerminalOutcome,
    string ResultSchema,
    string ResultSha256,
    string LifecycleSchema,
    string LifecycleSha256,
    string WorkerTimingStatus,
    string WorkerTimingSchema,
    string WorkerTimingSha256,
    string ServiceTimingStatus,
    string ServiceTimingSchema,
    string ServiceTimingSha256,
    string PublishedGeneration,
    IReadOnlyList<RebuildMeasurementGroup> Groups)
{
    public void Validate(ExternalProjectConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (Schema != RebuildMeasurementContract.Schema ||
            MeasurementStatus is not (RebuildMeasurementContract.Valid or
                RebuildMeasurementContract.InvalidStatus) ||
            MeasurementStatus == RebuildMeasurementContract.Valid && InvalidReason.Length != 0 ||
            MeasurementStatus == RebuildMeasurementContract.InvalidStatus &&
                !IsStableInvalidReason(InvalidReason) ||
            !IndexWorkerProtocol.IsJobId(JobId) ||
            JobKind is not ("FirstFull" or "ManualFull" or "Incremental" or "TailReconcile" or
                "full_index" or "incremental_index") ||
            Origin is not ("external" or "internal") ||
            ProjectId != configuration.ProjectId ||
            InstanceId != configuration.InstanceId ||
            ConfigurationHash != configuration.ConfigurationHash ||
            TerminalOutcome is not ("published" or "failed" or "cancelled") ||
            ResultSchema is not (IndexWorkerResult.ExpectedSchema or IndexLifecycleServiceTerminal.ExpectedSchema) ||
            LifecycleSchema != IndexLifecycleReceipt.ExpectedSchema ||
            PublishedGeneration.Length != 0 && TerminalOutcome != "published")
        {
            throw Invalid("Measurement receipt identity or terminal state is inconsistent.");
        }

        ExternalControlProtocol.RequireCanonicalText(JobId, "measurement.job_id", 128, false);
        ExternalControlProtocol.RequireCanonicalText(
            InvalidReason,
            "measurement.invalid_reason",
            128,
            allowEmpty: MeasurementStatus == RebuildMeasurementContract.Valid);
        ExternalControlProtocol.RequireCanonicalText(JobKind, "measurement.job_kind", 64, false);
        ExternalControlProtocol.RequireCanonicalText(Origin, "measurement.origin", 16, false);
        ExternalControlProtocol.RequireUuidV4(ProjectId, "measurement.project_id");
        ExternalControlProtocol.RequireSha256(InstanceId, "measurement.instance_id");
        ExternalControlProtocol.RequireSha256(ConfigurationHash, "measurement.configuration_hash");
        ExternalControlProtocol.RequireSha256(ResultSha256, "measurement.result_sha256");
        ExternalControlProtocol.RequireSha256(LifecycleSha256, "measurement.lifecycle_sha256");

        if (Origin == "external")
        {
            if (RequestSchema != ExternalControlProtocol.CommandSchema || ClaimSha256.Length == 0)
            {
                throw Invalid("External measurement is missing request or claim identity.");
            }

            ExternalControlProtocol.RequireSha256(RequestSha256, "measurement.request_sha256");
            ExternalControlProtocol.RequireSha256(ClaimSha256, "measurement.claim_sha256");
            if (RequestSha256 != ClaimSha256)
            {
                throw Invalid("External request and claim digests must identify the same command.");
            }
        }
        else if (ClaimSha256.Length != 0 ||
                 (RequestSchema.Length == 0) != (RequestSha256.Length == 0) ||
                 RequestSchema.Length != 0 && RequestSchema != IndexWorkerRequest.ExpectedSchema)
        {
            throw Invalid("Internal measurement request identity is inconsistent.");
        }
        else if (RequestSha256.Length != 0)
        {
            ExternalControlProtocol.RequireSha256(RequestSha256, "measurement.request_sha256");
        }

        if (TerminalOutcome == "published")
        {
            ExternalControlProtocol.RequireUuidV4(PublishedGeneration, "measurement.published_generation");
        }
        else if (PublishedGeneration.Length != 0)
        {
            throw Invalid("Failed or cancelled measurement cannot name a generation.");
        }

        if (WorkerTimingStatus is not (RebuildMeasurementContract.Valid or
                RebuildMeasurementContract.NotApplicable or
                RebuildMeasurementContract.Unavailable) ||
            ServiceTimingStatus is not (RebuildMeasurementContract.Valid or
                RebuildMeasurementContract.Unavailable))
        {
            throw Invalid("Measurement timing status is unsupported.");
        }
        if (MeasurementStatus == RebuildMeasurementContract.Valid &&
            (ServiceTimingStatus != RebuildMeasurementContract.Valid ||
             (WorkerLaunchId.Length != 0 &&
              WorkerTimingStatus != RebuildMeasurementContract.Valid)))
        {
            throw Invalid("A valid measurement requires all applicable timing artifacts.");
        }

        if (WorkerTimingStatus == RebuildMeasurementContract.Valid)
        {
            if (WorkerTimingSchema != IndexJobPhaseTimingContract.WorkerSchema)
            {
                throw Invalid("Valid Worker timing is missing its schema.");
            }

            ExternalControlProtocol.RequireSha256(
                WorkerTimingSha256,
                "measurement.worker_timing_sha256");
            ExternalControlProtocol.RequireUuidV4(WorkerLaunchId, "measurement.worker_launch_id");
        }
        else if (WorkerTimingSchema.Length != 0 || WorkerTimingSha256.Length != 0)
        {
            throw Invalid("Non-valid Worker timing must use canonical absence.");
        }

        if (WorkerTimingStatus == RebuildMeasurementContract.NotApplicable &&
            WorkerLaunchId.Length != 0)
        {
            throw Invalid("Not-applicable Worker timing cannot name a launch.");
        }

        if (ServiceTimingStatus == RebuildMeasurementContract.Valid)
        {
            if (ServiceTimingSchema != IndexJobPhaseTimingContract.ServiceSchema)
            {
                throw Invalid("Valid Service timing is missing its schema.");
            }

            ExternalControlProtocol.RequireSha256(
                ServiceTimingSha256,
                "measurement.service_timing_sha256");
        }
        else if (ServiceTimingSchema.Length != 0 || ServiceTimingSha256.Length != 0)
        {
            throw Invalid("Unavailable Service timing must use canonical absence.");
        }

        RebuildMeasurementContract.ValidateGroups(Groups);
    }

    private static ProjectServiceContractException Invalid(string message) =>
        new("rebuild_measurement_invalid", message);

    private static bool IsStableInvalidReason(string reason)
    {
        return reason is
            "rebuild_measurement_invalid" or
            RebuildMeasurementContract.RequestMissing or
            RebuildMeasurementContract.RequestMalformed or
            RebuildMeasurementContract.RequestIdentityMismatch or
            RebuildMeasurementContract.ResultMissing or
            RebuildMeasurementContract.ResultMalformed or
            RebuildMeasurementContract.ResultIdentityMismatch or
            RebuildMeasurementContract.LifecycleMissing or
            RebuildMeasurementContract.LifecycleMalformed or
            RebuildMeasurementContract.LifecycleIdentityMismatch or
            IndexJobPhaseTimingContract.WorkerTimingMissing or
            IndexJobPhaseTimingContract.WorkerTimingMalformed or
            IndexJobPhaseTimingContract.WorkerTimingIdentityMismatch or
            RebuildMeasurementContract.ServiceTimingMissing or
            RebuildMeasurementContract.ServiceTimingMalformed or
            RebuildMeasurementContract.ServiceTimingIdentityMismatch;
    }
}

internal sealed class RebuildMeasurementCollector
{
    private readonly object gate = new();
    private readonly GroupAccumulator[] accumulators =
        RebuildMeasurementContract.GroupNames.Select(value => new GroupAccumulator(value)).ToArray();
    private bool terminal;

    public void SetStatus(string name, string status)
    {
        lock (gate)
        {
            EnsureMutable();
            var accumulator = Get(name);
            if (status is not (RebuildMeasurementContract.Observed or
                RebuildMeasurementContract.NotApplicable or
                RebuildMeasurementContract.Unavailable))
            {
                throw new ArgumentException("Unknown measurement status.", nameof(status));
            }

            if (accumulator.Status != null && accumulator.Status != status)
            {
                throw new InvalidOperationException("Measurement group status cannot regress or change.");
            }

            accumulator.Status = status;
        }
    }

    public void Observe(
        string name,
        long operationCount = 0,
        long logicalBytes = 0,
        long actualReadBytes = 0,
        long waitCount = 0,
        long durationMicroseconds = 0,
        long transactionCount = 0,
        long commitCount = 0,
        long durableCount = 0)
    {
        lock (gate)
        {
            EnsureMutable();
            var accumulator = Get(name);
            if (accumulator.Status == null)
            {
                accumulator.Status = RebuildMeasurementContract.Observed;
            }
            else if (accumulator.Status != RebuildMeasurementContract.Observed)
            {
                throw new InvalidOperationException("Only observed groups can accumulate measurements.");
            }

            accumulator.Add(operationCount, logicalBytes, actualReadBytes, waitCount,
                durationMicroseconds, transactionCount, commitCount, durableCount);
        }
    }

    public IReadOnlyList<RebuildMeasurementGroup> SnapshotTerminal()
    {
        lock (gate)
        {
            terminal = true;
            return SnapshotCore();
        }
    }

    public IReadOnlyList<RebuildMeasurementGroup> Snapshot()
    {
        lock (gate)
        {
            return SnapshotCore();
        }
    }

    private RebuildMeasurementGroup[] SnapshotCore()
    {
        return accumulators.Select(value => value.ToRecord(
            value.Status ?? RebuildMeasurementContract.Unavailable)).ToArray();
    }

    private GroupAccumulator Get(string name)
    {
        var index = Array.IndexOf(RebuildMeasurementContract.GroupNames, name);
        return index >= 0
            ? accumulators[index]
            : throw new ArgumentException("Unknown measurement group.", nameof(name));
    }

    private void EnsureMutable()
    {
        if (terminal)
        {
            throw new InvalidOperationException("The terminal measurement snapshot is immutable.");
        }
    }

    private sealed class GroupAccumulator
    {
        public GroupAccumulator(string name) => Name = name;

        public string Name { get; }

        public string? Status { get; set; }

        public long OperationCount { get; private set; }

        public long LogicalBytes { get; private set; }

        public long ActualReadBytes { get; private set; }

        public long WaitCount { get; private set; }

        public long DurationMicroseconds { get; private set; }

        public long TransactionCount { get; private set; }

        public long CommitCount { get; private set; }

        public long DurableCount { get; private set; }

        public void Add(
            long operationCount,
            long logicalBytes,
            long actualReadBytes,
            long waitCount,
            long durationMicroseconds,
            long transactionCount,
            long commitCount,
            long durableCount)
        {
            foreach (var value in new[]
                     {
                         operationCount, logicalBytes, actualReadBytes, waitCount,
                         durationMicroseconds, transactionCount, commitCount, durableCount
                     })
            {
                ExternalControlProtocol.RequireSafe(value, "measurement observation");
            }

            var nextOperationCount = checked(OperationCount + operationCount);
            var nextLogicalBytes = checked(LogicalBytes + logicalBytes);
            var nextActualReadBytes = checked(ActualReadBytes + actualReadBytes);
            var nextWaitCount = checked(WaitCount + waitCount);
            var nextDurationMicroseconds = checked(DurationMicroseconds + durationMicroseconds);
            var nextTransactionCount = checked(TransactionCount + transactionCount);
            var nextCommitCount = checked(CommitCount + commitCount);
            var nextDurableCount = checked(DurableCount + durableCount);
            foreach (var value in new[]
                     {
                         nextOperationCount, nextLogicalBytes, nextActualReadBytes, nextWaitCount,
                         nextDurationMicroseconds, nextTransactionCount, nextCommitCount,
                         nextDurableCount
                     })
            {
                ExternalControlProtocol.RequireSafe(value, "measurement aggregate");
            }

            if (nextCommitCount > nextTransactionCount)
            {
                throw new InvalidOperationException("Measurement commits cannot exceed transactions.");
            }

            OperationCount = nextOperationCount;
            LogicalBytes = nextLogicalBytes;
            ActualReadBytes = nextActualReadBytes;
            WaitCount = nextWaitCount;
            DurationMicroseconds = nextDurationMicroseconds;
            TransactionCount = nextTransactionCount;
            CommitCount = nextCommitCount;
            DurableCount = nextDurableCount;
        }

        public RebuildMeasurementGroup ToRecord(string status) => new(
            Name,
            status,
            OperationCount,
            LogicalBytes,
            ActualReadBytes,
            WaitCount,
            DurationMicroseconds,
            TransactionCount,
            CommitCount,
            DurableCount);
    }
}

internal static class RebuildMeasurementReceiptFactory
{
    public static RebuildMeasurementReceipt Create(
        ProjectServicePaths projectPaths,
        ExternalProjectConfiguration configuration,
        IndexLifecycleReceipt lifecycle,
        IndexWorkerResult? result,
        IndexJobTimingStore timingStore,
        string resultSchema,
        string resultSha256,
        ExternalEditorCommand? externalCommand = null,
        IndexWorkerTimingObservation? workerObservation = null)
    {
        ArgumentNullException.ThrowIfNull(projectPaths);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(timingStore);
        var measurementStatus = RebuildMeasurementContract.Valid;
        var invalidReason = "";
        void Invalidate(string reason)
        {
            if (measurementStatus == RebuildMeasurementContract.Valid)
            {
                measurementStatus = RebuildMeasurementContract.InvalidStatus;
                invalidReason = reason;
            }
        }

        var workerPaths = new IndexWorkerPaths(projectPaths, lifecycle.JobId);
        var requestSchema = "";
        var requestSha256 = "";
        if (lifecycle.Origin == "external")
        {
            requestSchema = ExternalControlProtocol.CommandSchema;
            requestSha256 = lifecycle.RequestSha256;
            try
            {
                externalCommand?.Validate(configuration);
                if (externalCommand == null)
                {
                    Invalidate(RebuildMeasurementContract.RequestMissing);
                }
                else
                {
                    requestSchema = externalCommand.CommandSchema;
                    requestSha256 = ExternalControlProtocol.ComputeSha256(
                        externalCommand.ToCanonicalBytes());
                    if (externalCommand.CommandId != lifecycle.CommandId ||
                        externalCommand.Command != lifecycle.Command ||
                        requestSha256 != lifecycle.RequestSha256 ||
                        requestSha256 != lifecycle.ClaimSha256)
                    {
                        Invalidate(RebuildMeasurementContract.RequestIdentityMismatch);
                    }
                }
            }
            catch
            {
                Invalidate(RebuildMeasurementContract.RequestMalformed);
            }
        }
        else if (File.Exists(workerPaths.RequestPath))
        {
            try
            {
                var request = IndexWorkerProtocol.ReadRequestWithSha256(
                    projectPaths,
                    workerPaths.RequestPath);
                requestSchema = request.Request.Schema;
                requestSha256 = request.Sha256;
                if (request.Request.JobId != lifecycle.JobId ||
                    request.Request.WorkerLaunchId != lifecycle.WorkerLaunchId)
                {
                    Invalidate(RebuildMeasurementContract.RequestIdentityMismatch);
                }
            }
            catch
            {
                Invalidate(RebuildMeasurementContract.RequestMalformed);
            }
        }
        else if (lifecycle.SuccessfulLaunchCount != 0)
        {
            Invalidate(RebuildMeasurementContract.RequestMissing);
        }

        IndexWorkerResult? observedResult = null;
        if (resultSchema == IndexWorkerResult.ExpectedSchema)
        {
            if (!File.Exists(workerPaths.ResultPath))
            {
                Invalidate(RebuildMeasurementContract.ResultMissing);
            }
            else
            {
                try
                {
                    observedResult = IndexWorkerProtocol.ReadResult(projectPaths, workerPaths.ResultPath);
                    var actualResultSha256 = IndexWorkerProtocol.ComputeSha256(workerPaths.ResultPath);
                    if (actualResultSha256 != resultSha256 ||
                        actualResultSha256 != lifecycle.ResultSha256 ||
                        observedResult.JobId != lifecycle.JobId ||
                        observedResult.State.ToString().ToLowerInvariant() != lifecycle.TerminalState ||
                        (observedResult.Published ? observedResult.Generation : "") != lifecycle.Generation ||
                        result == null ||
                        !ExternalControlProtocol.SerializeCanonical(observedResult).AsSpan().SequenceEqual(
                            ExternalControlProtocol.SerializeCanonical(result)))
                    {
                        Invalidate(RebuildMeasurementContract.ResultIdentityMismatch);
                    }
                }
                catch
                {
                    Invalidate(RebuildMeasurementContract.ResultMalformed);
                }
            }
        }
        else
        {
            Invalidate(RebuildMeasurementContract.ResultMissing);
        }

        var lifecycleSha256 = ExternalControlProtocol.ComputeSha256(
            ExternalControlProtocol.SerializeCanonical(lifecycle));
        try
        {
            var persistedLifecycle = new IndexLifecycleReceiptStore(
                projectPaths,
                lifecycle.JobId).Read(configuration);
            if (persistedLifecycle == null)
            {
                Invalidate(RebuildMeasurementContract.LifecycleMissing);
            }
            else
            {
                lifecycleSha256 = IndexWorkerProtocol.ComputeSha256(workerPaths.LifecycleReceiptPath);
                if (!ExternalControlProtocol.SerializeCanonical(persistedLifecycle).AsSpan().SequenceEqual(
                        ExternalControlProtocol.SerializeCanonical(lifecycle)) ||
                    persistedLifecycle.ResultSchema != resultSchema ||
                    persistedLifecycle.ResultSha256 != resultSha256)
                {
                    Invalidate(RebuildMeasurementContract.LifecycleIdentityMismatch);
                }
            }
        }
        catch
        {
            Invalidate(RebuildMeasurementContract.LifecycleMalformed);
        }

        var workerStatus = RebuildMeasurementContract.Unavailable;
        var workerSchema = "";
        var workerSha256 = "";
        if (lifecycle.SuccessfulLaunchCount == 0)
        {
            workerStatus = RebuildMeasurementContract.NotApplicable;
        }
        else if (File.Exists(timingStore.WorkerPath))
        {
            try
            {
                var worker = timingStore.ReadWorker();
                if (worker != null &&
                    workerObservation?.Status == IndexJobPhaseTimingContract.WorkerTimingValid &&
                    worker.JobId == lifecycle.JobId &&
                    worker.WorkerLaunchId == lifecycle.WorkerLaunchId &&
                    worker.ResultSchema == resultSchema &&
                    worker.ResultSha256 == resultSha256 &&
                    worker.TerminalOutcome == lifecycle.TerminalState &&
                    worker.PublishedGeneration == lifecycle.Generation &&
                    workerObservation.Sha256 == IndexWorkerProtocol.ComputeSha256(
                        timingStore.WorkerPath))
                {
                    workerStatus = RebuildMeasurementContract.Valid;
                    workerSchema = worker.Schema;
                    workerSha256 = workerObservation.Sha256;
                    try
                    {
                        var workerRequest = timingStore.ReadWorkerRequest();
                        if (workerRequest.Request.Schema != worker.RequestSchema ||
                            workerRequest.Sha256 != worker.RequestSha256 ||
                            workerRequest.Request.JobId != lifecycle.JobId ||
                            workerRequest.Request.WorkerLaunchId != lifecycle.WorkerLaunchId)
                        {
                            Invalidate(IndexJobPhaseTimingContract.WorkerTimingIdentityMismatch);
                        }
                    }
                    catch
                    {
                        Invalidate(IndexJobPhaseTimingContract.WorkerTimingMalformed);
                    }
                }
                else
                {
                    Invalidate(workerObservation?.InvalidReason.Length > 0 == true
                        ? workerObservation.InvalidReason
                        : IndexJobPhaseTimingContract.WorkerTimingIdentityMismatch);
                }
            }
            catch
            {
                workerStatus = RebuildMeasurementContract.Unavailable;
                Invalidate(IndexJobPhaseTimingContract.WorkerTimingMalformed);
            }
        }
        else if (lifecycle.SuccessfulLaunchCount != 0)
        {
            Invalidate(IndexJobPhaseTimingContract.WorkerTimingMissing);
        }

        var serviceStatus = RebuildMeasurementContract.Unavailable;
        var serviceSchema = "";
        var serviceSha256 = "";
        try
        {
            var service = timingStore.ReadService();
            if (service != null)
            {
                if (service.JobId == lifecycle.JobId &&
                    ServiceJobKindMatches(service.JobKind, lifecycle) &&
                    service.Origin == lifecycle.Origin &&
                    service.ProjectId == configuration.ProjectId &&
                    service.ConfigurationHash == configuration.ConfigurationHash &&
                    service.CommandId == lifecycle.CommandId &&
                    service.Command == lifecycle.Command &&
                    service.Authority == lifecycle.Authority &&
                    service.RequestSha256 == lifecycle.RequestSha256 &&
                    service.ClaimSha256 == lifecycle.ClaimSha256 &&
                    service.AckSha256 == lifecycle.AckSha256 &&
                    service.TerminalOutcome == lifecycle.TerminalState &&
                    service.ResultSchema == resultSchema &&
                    service.ResultSha256 == resultSha256 &&
                    service.LifecycleSchema == lifecycle.Schema &&
                    service.LifecycleSha256 == lifecycleSha256 &&
                    service.WorkerLaunchId == lifecycle.WorkerLaunchId &&
                    workerObservation != null &&
                    service.WorkerTimingStatus == workerObservation.Status &&
                    service.WorkerTimingSchema == workerObservation.Schema &&
                    service.WorkerTimingSha256 == workerObservation.Sha256 &&
                    service.WorkerTimingInvalidReason == workerObservation.InvalidReason &&
                    service.PublishedGeneration == lifecycle.Generation)
                {
                    serviceStatus = RebuildMeasurementContract.Valid;
                    serviceSchema = service.Schema;
                    serviceSha256 = IndexWorkerProtocol.ComputeSha256(timingStore.ServicePath);
                }
                else
                {
                    Invalidate(RebuildMeasurementContract.ServiceTimingIdentityMismatch);
                }
            }
            else
            {
                Invalidate(RebuildMeasurementContract.ServiceTimingMissing);
            }
        }
        catch
        {
            serviceStatus = RebuildMeasurementContract.Unavailable;
            Invalidate(RebuildMeasurementContract.ServiceTimingMalformed);
        }

        var collector = new RebuildMeasurementCollector();
        PopulateGroups(collector, observedResult);
        return new RebuildMeasurementReceipt(
            RebuildMeasurementContract.Schema,
            measurementStatus,
            invalidReason,
            lifecycle.JobId,
            lifecycle.JobKind,
            lifecycle.Origin,
            configuration.ProjectId,
            configuration.InstanceId,
            configuration.ConfigurationHash,
            requestSchema,
            requestSha256,
            lifecycle.ClaimSha256,
            lifecycle.WorkerLaunchId,
            lifecycle.TerminalState,
            resultSchema,
            resultSha256,
            lifecycle.Schema,
            lifecycleSha256,
            workerStatus,
            workerSchema,
            workerSha256,
            serviceStatus,
            serviceSchema,
            serviceSha256,
            lifecycle.Generation,
            collector.SnapshotTerminal());
    }

    private static bool ServiceJobKindMatches(
        string serviceJobKind,
        IndexLifecycleReceipt lifecycle)
    {
        return lifecycle.Origin == "internal"
            ? serviceJobKind == lifecycle.JobKind
            : lifecycle.JobKind switch
            {
                "full_index" => serviceJobKind is "FirstFull" or "ManualFull",
                "incremental_index" => serviceJobKind == "Incremental",
                _ => false
            };
    }

    private static void PopulateGroups(
        RebuildMeasurementCollector collector,
        IndexWorkerResult? result)
    {
        if (result == null)
        {
            foreach (var name in RebuildMeasurementContract.GroupNames)
            {
                collector.SetStatus(name, RebuildMeasurementContract.Unavailable);
            }

            return;
        }

        var performance = result.Performance;
        collector.Observe("manifest_metadata", operationCount: result.ManifestRecordCount);
        collector.Observe(
            "source_evidence",
            operationCount: 1,
            logicalBytes: checked(
                performance.StableReaderSourceReadBytes + performance.StableReaderMetaReadBytes),
            actualReadBytes: checked(
                performance.StableReaderSourceReadBytes + performance.StableReaderMetaReadBytes),
            durationMicroseconds: checked(
                performance.StableReaderSourceReadMicroseconds +
                performance.StableReaderMetaReadMicroseconds));
        collector.Observe(
            "ordinary_yaml",
            operationCount: performance.OrdinaryProviderAttemptCount,
            actualReadBytes: performance.OrdinaryProviderSourceReadBytes,
            durationMicroseconds: performance.OrdinaryProviderExecutionMicroseconds);
        if (result.DocumentRangeV4.SettingsPinned)
        {
            collector.Observe(
                "large_yaml",
                operationCount: checked(
                    result.DocumentRangeV4.ParallelCompletedCount +
                    result.DocumentRangeV4.ParallelFailedCount),
                logicalBytes: result.DocumentRangeV4.DetailedReceiptBytes);
        }
        else
        {
            collector.SetStatus("large_yaml", RebuildMeasurementContract.NotApplicable);
        }
        collector.SetStatus("fact_promotion", RebuildMeasurementContract.Unavailable);
        collector.Observe(
            "sqlite_publication",
            operationCount: performance.AggregatorWriterOperationCount,
            durationMicroseconds: performance.AggregatorWriterOperationMicroseconds,
            transactionCount: performance.AggregatorTransactionCount,
            commitCount: performance.AggregatorCommitCount);
        collector.Observe(
            "capacity_wait",
            operationCount: result.AggregatorQueueHighWater,
            waitCount: result.AggregatorBackpressureWaitCount);
        collector.SetStatus("epoch_convergence", RebuildMeasurementContract.Unavailable);
        collector.Observe(
            "cleanup_recovery",
            operationCount: performance.HeartbeatUpdateCount,
            durationMicroseconds: performance.HeartbeatDurableWriteMicroseconds,
            durableCount: performance.HeartbeatDurableWriteCount);
    }
}

internal sealed class RebuildMeasurementStore
{
    private readonly ProjectServicePaths projectPaths;
    private readonly ExternalControlPaths controlPaths;
    private readonly IExternalControlAtomicReplace atomicReplace;

    public RebuildMeasurementStore(
        ProjectServicePaths projectPaths,
        string jobId,
        IExternalControlAtomicReplace? atomicReplace = null)
    {
        ArgumentNullException.ThrowIfNull(projectPaths);
        this.projectPaths = projectPaths;
        var paths = new IndexWorkerPaths(projectPaths, jobId);
        controlPaths = new ExternalControlPaths(projectPaths, paths.ControlRoot);
        this.atomicReplace = atomicReplace ?? SystemExternalControlAtomicReplace.Instance;
        Path = paths.RebuildMeasurementPath;
    }

    public string Path { get; }

    public int DurablePublicationCount { get; private set; }

    public RebuildMeasurementReceipt? Read(ExternalProjectConfiguration configuration)
    {
        if (!File.Exists(Path))
        {
            return null;
        }

        var receipt = ExternalControlProtocol.ReadCanonical<RebuildMeasurementReceipt>(
            controlPaths,
            Path,
            "rebuild measurement receipt",
            value => value.Validate(configuration));
        if (receipt.MeasurementStatus == RebuildMeasurementContract.Valid)
        {
            RebuildMeasurementSourceBinding.ValidateDurable(
                projectPaths,
                configuration,
                receipt);
        }

        return receipt;
    }

    public void Publish(
        RebuildMeasurementReceipt receipt,
        ExternalProjectConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        receipt.Validate(configuration);
        if (receipt.MeasurementStatus == RebuildMeasurementContract.Valid)
        {
            RebuildMeasurementSourceBinding.ValidateDurable(
                projectPaths,
                configuration,
                receipt);
        }
        var expected = ExternalControlProtocol.SerializeCanonical(receipt);
        if (File.Exists(Path))
        {
            RequireIdentical(Read(configuration), expected);
            return;
        }

        try
        {
            ExternalControlProtocol.WriteCanonical(
                controlPaths,
                Path,
                receipt,
                replace: false,
                atomicReplace);
            DurablePublicationCount++;
        }
        catch (ProjectServiceContractException exception) when (
            exception.Code == "external_control_exists")
        {
            RequireIdentical(Read(configuration), expected);
        }
    }

    private static void RequireIdentical(
        RebuildMeasurementReceipt? existing,
        ReadOnlySpan<byte> expected)
    {
        if (existing == null ||
            !ExternalControlProtocol.SerializeCanonical(existing).AsSpan().SequenceEqual(expected))
        {
            throw new ProjectServiceContractException(
                "rebuild_measurement_conflict",
                "An existing rebuild measurement conflicts with the immutable observation.");
        }
    }
}

internal static class RebuildMeasurementSourceBinding
{
    public static void ValidateDurable(
        ProjectServicePaths projectPaths,
        ExternalProjectConfiguration configuration,
        RebuildMeasurementReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(projectPaths);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(receipt);
        var paths = new IndexWorkerPaths(projectPaths, receipt.JobId);

        IndexLifecycleReceipt lifecycle;
        if (!File.Exists(paths.LifecycleReceiptPath))
        {
            throw Invalid(RebuildMeasurementContract.LifecycleMissing);
        }

        try
        {
            lifecycle = new IndexLifecycleReceiptStore(projectPaths, receipt.JobId)
                .Read(configuration) ?? throw Invalid(RebuildMeasurementContract.LifecycleMissing);
        }
        catch (ProjectServiceContractException exception) when (
            exception.Code == RebuildMeasurementContract.LifecycleMissing)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw Invalid(RebuildMeasurementContract.LifecycleMalformed, exception);
        }

        var lifecycleSha256 = IndexWorkerProtocol.ComputeSha256(paths.LifecycleReceiptPath);
        if (lifecycleSha256 != receipt.LifecycleSha256 ||
            lifecycle.Schema != receipt.LifecycleSchema ||
            lifecycle.JobId != receipt.JobId || lifecycle.JobKind != receipt.JobKind ||
            lifecycle.Origin != receipt.Origin || lifecycle.ProjectId != receipt.ProjectId ||
            lifecycle.InstanceId != receipt.InstanceId ||
            lifecycle.ConfigurationHash != receipt.ConfigurationHash ||
            lifecycle.TerminalState != receipt.TerminalOutcome ||
            lifecycle.ResultSchema != receipt.ResultSchema ||
            lifecycle.ResultSha256 != receipt.ResultSha256 ||
            lifecycle.WorkerLaunchId != receipt.WorkerLaunchId ||
            lifecycle.Generation != receipt.PublishedGeneration)
        {
            throw Invalid(RebuildMeasurementContract.LifecycleIdentityMismatch);
        }

        if (receipt.Origin == "external")
        {
            if (receipt.RequestSchema != ExternalControlProtocol.CommandSchema ||
                receipt.RequestSha256 != lifecycle.RequestSha256 ||
                receipt.ClaimSha256 != lifecycle.ClaimSha256)
            {
                throw Invalid(RebuildMeasurementContract.RequestIdentityMismatch);
            }
        }
        else if (receipt.RequestSchema.Length != 0)
        {
            if (!File.Exists(paths.RequestPath))
            {
                throw Invalid(RebuildMeasurementContract.RequestMissing);
            }

            try
            {
                var request = IndexWorkerProtocol.ReadRequestWithSha256(
                    projectPaths,
                    paths.RequestPath);
                if (request.Request.Schema != receipt.RequestSchema ||
                    request.Sha256 != receipt.RequestSha256 ||
                    request.Request.JobId != receipt.JobId ||
                    request.Request.WorkerLaunchId != receipt.WorkerLaunchId)
                {
                    throw Invalid(RebuildMeasurementContract.RequestIdentityMismatch);
                }
            }
            catch (ProjectServiceContractException exception) when (
                exception.Code == RebuildMeasurementContract.RequestIdentityMismatch)
            {
                throw;
            }
            catch (Exception exception)
            {
                throw Invalid(RebuildMeasurementContract.RequestMalformed, exception);
            }
        }

        if (receipt.ResultSchema != IndexWorkerResult.ExpectedSchema ||
            !File.Exists(paths.ResultPath))
        {
            throw Invalid(RebuildMeasurementContract.ResultMissing);
        }

        try
        {
            var result = IndexWorkerProtocol.ReadResult(projectPaths, paths.ResultPath);
            if (IndexWorkerProtocol.ComputeSha256(paths.ResultPath) != receipt.ResultSha256 ||
                result.Schema != receipt.ResultSchema || result.JobId != receipt.JobId ||
                result.State.ToString().ToLowerInvariant() != receipt.TerminalOutcome ||
                (result.Published ? result.Generation : "") != receipt.PublishedGeneration)
            {
                throw Invalid(RebuildMeasurementContract.ResultIdentityMismatch);
            }
        }
        catch (ProjectServiceContractException exception) when (
            exception.Code == RebuildMeasurementContract.ResultIdentityMismatch)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw Invalid(RebuildMeasurementContract.ResultMalformed, exception);
        }

        var timingStore = new IndexJobTimingStore(projectPaths, receipt.JobId);
        if (receipt.WorkerTimingStatus == RebuildMeasurementContract.Valid)
        {
            if (!File.Exists(timingStore.WorkerPath))
            {
                throw Invalid(IndexJobPhaseTimingContract.WorkerTimingMissing);
            }

            try
            {
                var worker = timingStore.ReadWorker() ?? throw new InvalidDataException();
                var workerRequest = timingStore.ReadWorkerRequest();
                if (IndexWorkerProtocol.ComputeSha256(timingStore.WorkerPath) !=
                        receipt.WorkerTimingSha256 ||
                    worker.Schema != receipt.WorkerTimingSchema ||
                    worker.JobId != receipt.JobId ||
                    worker.WorkerLaunchId != receipt.WorkerLaunchId ||
                    worker.ResultSchema != receipt.ResultSchema ||
                    worker.ResultSha256 != receipt.ResultSha256 ||
                    worker.TerminalOutcome != receipt.TerminalOutcome ||
                    worker.PublishedGeneration != receipt.PublishedGeneration ||
                    worker.RequestSchema != workerRequest.Request.Schema ||
                    worker.RequestSha256 != workerRequest.Sha256)
                {
                    throw Invalid(IndexJobPhaseTimingContract.WorkerTimingIdentityMismatch);
                }
            }
            catch (ProjectServiceContractException exception) when (
                exception.Code == IndexJobPhaseTimingContract.WorkerTimingIdentityMismatch)
            {
                throw;
            }
            catch (Exception exception)
            {
                throw Invalid(IndexJobPhaseTimingContract.WorkerTimingMalformed, exception);
            }
        }

        if (!File.Exists(timingStore.ServicePath))
        {
            throw Invalid(RebuildMeasurementContract.ServiceTimingMissing);
        }

        try
        {
            var service = timingStore.ReadService() ?? throw new InvalidDataException();
            if (IndexWorkerProtocol.ComputeSha256(timingStore.ServicePath) !=
                    receipt.ServiceTimingSha256 ||
                service.Schema != receipt.ServiceTimingSchema ||
                service.JobId != receipt.JobId ||
                !ServiceJobKindMatches(service.JobKind, lifecycle) ||
                service.Origin != receipt.Origin || service.ProjectId != receipt.ProjectId ||
                service.ConfigurationHash != receipt.ConfigurationHash ||
                service.CommandId != lifecycle.CommandId ||
                service.Command != lifecycle.Command ||
                service.Authority != lifecycle.Authority ||
                service.RequestSha256 != lifecycle.RequestSha256 ||
                service.ClaimSha256 != lifecycle.ClaimSha256 ||
                service.AckSha256 != lifecycle.AckSha256 ||
                service.TerminalOutcome != receipt.TerminalOutcome ||
                service.ResultSchema != receipt.ResultSchema ||
                service.ResultSha256 != receipt.ResultSha256 ||
                service.LifecycleSchema != receipt.LifecycleSchema ||
                service.LifecycleSha256 != receipt.LifecycleSha256 ||
                service.WorkerLaunchId != receipt.WorkerLaunchId ||
                service.WorkerTimingStatus != receipt.WorkerTimingStatus ||
                service.WorkerTimingSchema != receipt.WorkerTimingSchema ||
                service.WorkerTimingSha256 != receipt.WorkerTimingSha256 ||
                service.WorkerTimingInvalidReason.Length != 0 ||
                service.PublishedGeneration != receipt.PublishedGeneration)
            {
                throw Invalid(RebuildMeasurementContract.ServiceTimingIdentityMismatch);
            }
        }
        catch (ProjectServiceContractException exception) when (
            exception.Code == RebuildMeasurementContract.ServiceTimingIdentityMismatch)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw Invalid(RebuildMeasurementContract.ServiceTimingMalformed, exception);
        }
    }

    private static bool ServiceJobKindMatches(
        string serviceJobKind,
        IndexLifecycleReceipt lifecycle)
    {
        return lifecycle.Origin == "internal"
            ? serviceJobKind == lifecycle.JobKind
            : lifecycle.JobKind switch
            {
                "full_index" => serviceJobKind is "FirstFull" or "ManualFull",
                "incremental_index" => serviceJobKind == "Incremental",
                _ => false
            };
    }

    private static ProjectServiceContractException Invalid(
        string code,
        Exception? inner = null) => new(code, "Rebuild measurement source binding is invalid.", inner);
}

internal sealed record RebuildMeasurementValidity(string Status, string Reason)
{
    public static RebuildMeasurementValidity Classify(
        Action validate,
        string reason = "rebuild_measurement_invalid")
    {
        try
        {
            validate();
            return new RebuildMeasurementValidity(RebuildMeasurementContract.Valid, "");
        }
        catch (ProjectServiceContractException exception)
        {
            return new RebuildMeasurementValidity(RebuildMeasurementContract.InvalidStatus, exception.Code);
        }
        catch
        {
            return new RebuildMeasurementValidity(RebuildMeasurementContract.InvalidStatus, reason);
        }
    }
}

internal static class RebuildMeasurementIntegration
{
    public static bool TryPublish(
        ExternalProjectConfiguration configuration,
        IndexLifecycleReceipt lifecycle,
        IndexWorkerResult? result,
        IndexJobTimingStore timingStore,
        string resultSchema,
        string resultSha256,
        ExternalEditorCommand? externalCommand = null,
        IndexWorkerTimingObservation? workerObservation = null,
        IExternalControlAtomicReplace? atomicReplace = null)
    {
        try
        {
            var receipt = RebuildMeasurementReceiptFactory.Create(
                timingStore.ProjectPaths,
                configuration,
                lifecycle,
                result,
                timingStore,
                resultSchema,
                resultSha256,
                externalCommand,
                workerObservation);
            var store = new RebuildMeasurementStore(
                timingStore.ProjectPaths,
                lifecycle.JobId,
                atomicReplace);
            store.Publish(receipt, configuration);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
