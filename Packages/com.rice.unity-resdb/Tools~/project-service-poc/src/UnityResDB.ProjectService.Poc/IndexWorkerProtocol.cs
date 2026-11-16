using System.Buffers;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Aggregator = Rice.UnityResDB.FactAggregator;
using YamlProvider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal enum IndexWorkerTerminalState
{
    Published,
    Failed,
    Cancelled,
    Blocked
}

internal sealed record IndexWorkerSourceRoot(
    string LogicalRoot,
    string PhysicalRoot,
    ManifestRootKind Kind,
    string ResolutionToken,
    bool SyntheticFixture,
    int SyntheticYamlReadDelayMilliseconds = 0);

internal sealed record IndexWorkerManifestReceipt(
    string Schema,
    string ScopeHash,
    string PlanHash,
    string DescriptorSha256,
    long RecordCount,
    long IndexedRecordCount,
    bool Complete,
    ManifestObservationFailure? Failure)
{
    public const string ExpectedSchema = "resdb-index-worker-manifest-receipt-v1";
}

internal sealed record IndexWorkerAttemptSettingsHandoff(
    string Schema,
    string SettingsSchema,
    string ProjectId,
    string SettingsSource,
    string Mode,
    long ParallelActivationThresholdBytes,
    long TargetRangeBytes,
    long DeadlineMilliseconds,
    string SettingsConfigurationHash,
    long SettingsProfileEpoch,
    YamlProvider.DocumentRangeV4ProfileCandidate EffectiveProfile,
    string EffectiveProfileConfigurationHash)
{
    public const string ExpectedSchema = "resdb-index-worker-attempt-settings-v1";
    public const string ExpectedSettingsSchema =
        "unity-yaml-document-range-v4-user-settings-schema/v1";
    public const string ReviewedDefaultSource = "reviewed_default";
    public const string ProjectOverrideSource = "project_override";
    public const string AutomaticMode = "automatic";
    public const string OffMode = "off";
    public const string ManualOnlyMode = "manual_only";
    public const string PreviewBaseProfileId = "unity_yaml_scene_preview";
    public const int PreviewBaseProfileVersion = 1;
    public const long BytesPerMebibyte = 1024L * 1024L;
    public const long MinimumActivationThresholdBytes = 256L * BytesPerMebibyte;
    public const long MaximumActivationThresholdBytes = 2047L * BytesPerMebibyte;
    public const long MinimumTargetRangeBytes = 64L * BytesPerMebibyte;
    public const long MaximumTargetRangeBytes = 2047L * BytesPerMebibyte;
    public const long PreviewActivationThresholdBytes = 256L * BytesPerMebibyte;
    public const long PreviewTargetRangeBytes = 128L * BytesPerMebibyte;
    public const long PreviewDeadlineMilliseconds = 300_000;
    public const long MinimumDeadlineMilliseconds = 1_000;
    public const long MaximumDeadlineMilliseconds = 599_999;

    public static IndexWorkerAttemptSettingsHandoff Create(
        string projectId,
        string settingsSource,
        string mode,
        long parallelActivationThresholdBytes,
        long targetRangeBytes,
        long deadlineMilliseconds,
        long settingsProfileEpoch,
        YamlProvider.DocumentRangeV4ProfileCandidate effectiveProfile)
    {
        var validated = ValidateEffectiveProfile(effectiveProfile);
        var handoff = new IndexWorkerAttemptSettingsHandoff(
            ExpectedSchema,
            ExpectedSettingsSchema,
            projectId,
            settingsSource,
            mode,
            parallelActivationThresholdBytes,
            targetRangeBytes,
            deadlineMilliseconds,
            ComputeSettingsConfigurationHash(
                projectId,
                mode,
                parallelActivationThresholdBytes,
                targetRangeBytes,
                deadlineMilliseconds),
            settingsProfileEpoch,
            validated.Profile,
            validated.ConfigurationHash);
        handoff.Validate();
        return handoff;
    }

    public void Validate()
    {
        try
        {
            ValidateCore();
        }
        catch (IndexWorkerContractException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidOperationException or
            OverflowException or ProjectServiceContractException or
            YamlProvider.DocumentRangeV4ProfileException)
        {
            throw Invalid("Index Worker attempt settings are invalid.", exception);
        }
    }

    public static string ComputeSettingsConfigurationHash(
        string projectId,
        string mode,
        long parallelActivationThresholdBytes,
        long targetRangeBytes,
        long deadlineMilliseconds)
    {
        ExternalControlProtocol.RequireUuidV4(projectId, "attempt_settings.project_id");
        RequireMode(mode);
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(
            buffer,
            new JsonWriterOptions { Indented = false, SkipValidation = false }))
        {
            writer.WriteStartObject();
            writer.WriteString("base_profile_id", PreviewBaseProfileId);
            writer.WriteNumber("base_profile_version", PreviewBaseProfileVersion);
            writer.WriteNumber("deadline_milliseconds", deadlineMilliseconds);
            writer.WriteString("mode", mode);
            writer.WriteNumber(
                "parallel_activation_threshold_bytes",
                parallelActivationThresholdBytes);
            writer.WriteString("project_id", projectId);
            writer.WriteString("settings_schema", ExpectedSettingsSchema);
            writer.WriteNumber("target_range_bytes", targetRangeBytes);
            writer.WriteEndObject();
            writer.Flush();
        }

        return Convert.ToHexString(SHA256.HashData(buffer.WrittenSpan)).ToLowerInvariant();
    }

    private void ValidateCore()
    {
        if (Schema != ExpectedSchema || SettingsSchema != ExpectedSettingsSchema ||
            SettingsSource is not (ReviewedDefaultSource or ProjectOverrideSource))
        {
            throw Invalid("Index Worker attempt settings schema or source is unsupported.");
        }

        ExternalControlProtocol.RequireUuidV4(ProjectId, "attempt_settings.project_id");
        RequireMode(Mode);
        RequireWholeMebibytes(
            ParallelActivationThresholdBytes,
            MinimumActivationThresholdBytes,
            MaximumActivationThresholdBytes,
            "parallel_activation_threshold_bytes");
        RequireWholeMebibytes(
            TargetRangeBytes,
            MinimumTargetRangeBytes,
            MaximumTargetRangeBytes,
            "target_range_bytes");
        if (DeadlineMilliseconds is < MinimumDeadlineMilliseconds or
            > MaximumDeadlineMilliseconds ||
            SettingsProfileEpoch is < 0 or > ExternalControlProtocol.MaximumSafeInteger)
        {
            throw Invalid("Index Worker attempt settings numeric values are outside the preview envelope.");
        }

        var reviewedDefault = Mode == AutomaticMode &&
            ParallelActivationThresholdBytes == PreviewActivationThresholdBytes &&
            TargetRangeBytes == PreviewTargetRangeBytes &&
            DeadlineMilliseconds == PreviewDeadlineMilliseconds;
        if (reviewedDefault != string.Equals(
                SettingsSource,
                ReviewedDefaultSource,
                StringComparison.Ordinal))
        {
            throw Invalid("Index Worker attempt settings provenance does not match its pinned values.");
        }

        ExternalControlProtocol.RequireSha256(
            SettingsConfigurationHash,
            "attempt_settings.settings_configuration_hash");
        var expectedSettingsHash = ComputeSettingsConfigurationHash(
            ProjectId,
            Mode,
            ParallelActivationThresholdBytes,
            TargetRangeBytes,
            DeadlineMilliseconds);
        if (!string.Equals(
                SettingsConfigurationHash,
                expectedSettingsHash,
                StringComparison.Ordinal))
        {
            throw Invalid("Index Worker attempt settings hash does not match its pinned values.");
        }

        ArgumentNullException.ThrowIfNull(EffectiveProfile);
        ExternalControlProtocol.RequireSha256(
            EffectiveProfileConfigurationHash,
            "attempt_settings.effective_profile_configuration_hash");
        var validated = ValidateEffectiveProfile(EffectiveProfile);
        if (!string.Equals(
                validated.ConfigurationHash,
                EffectiveProfileConfigurationHash,
                StringComparison.Ordinal) ||
            !string.Equals(
                validated.Profile.ProfileId,
                PreviewBaseProfileId,
                StringComparison.Ordinal) ||
            validated.Profile.ProfileVersion != PreviewBaseProfileVersion ||
            !validated.Profile.Enabled ||
            validated.Profile.TargetRangeBytes != TargetRangeBytes ||
            validated.Profile.DeadlineMilliseconds != DeadlineMilliseconds ||
            validated.Profile.ProviderProfiles.Count != 1)
        {
            throw Invalid("Index Worker effective profile does not match the pinned settings.");
        }

        var provider = validated.Profile.ProviderProfiles[0];
        if (!string.Equals(
                provider.ProviderKind,
                YamlProvider.DocumentRangeV4ProviderKinds.Scene,
                StringComparison.Ordinal) ||
            !provider.Enabled ||
            provider.ParallelActivationThresholdBytes != ParallelActivationThresholdBytes)
        {
            throw Invalid("Index Worker effective Provider profile does not match the pinned settings.");
        }
    }

    private static YamlProvider.DocumentRangeV4ValidatedProfile ValidateEffectiveProfile(
        YamlProvider.DocumentRangeV4ProfileCandidate effectiveProfile)
    {
        try
        {
            return YamlProvider.DocumentRangeV4ProfileCodec.Validate(effectiveProfile);
        }
        catch (YamlProvider.DocumentRangeV4ProfileException exception)
        {
            throw Invalid("Index Worker effective profile failed v4 validation.", exception);
        }
    }

    private static void RequireMode(string mode)
    {
        if (mode is not (OffMode or AutomaticMode or ManualOnlyMode))
        {
            throw Invalid("Index Worker attempt settings mode is unsupported.");
        }
    }

    private static void RequireWholeMebibytes(
        long value,
        long minimum,
        long maximum,
        string name)
    {
        if (value < minimum || value > maximum || value % BytesPerMebibyte != 0)
        {
            throw Invalid(name + " is outside the whole-MiB preview envelope.");
        }
    }

    private static IndexWorkerContractException Invalid(
        string message,
        Exception? inner = null)
    {
        return new IndexWorkerContractException(
            "index_worker_attempt_settings_invalid",
            message,
            inner);
    }
}

internal sealed record IndexWorkerLimits(
    int ParserConcurrency,
    int AggregatorChannelCapacity,
    int MaximumOpenAttempts,
    int MaximumFactCountPerBatch,
    int MaximumFactBytesPerBatch,
    int MaximumTargetCatalogEntriesPerBatch,
    int MaximumTargetCatalogBytesPerBatch,
    long MaximumInputBytes,
    long MaximumSourceBytes,
    long MaximumWorkingSetBytes,
    long MinimumAvailableMemoryBytes,
    int MaximumWorkerCpuMilliCores,
    int CpuSampleWindowMilliseconds,
    long MinimumLaunchDiskBytes,
    long MinimumAvailableDiskBytes,
    long MaximumCandidateDatabaseBytes,
    int FullBuildTargetMilliseconds,
    int MaximumElapsedMilliseconds,
    int YamlFileTimeoutMilliseconds,
    int HeartbeatIntervalMilliseconds,
    int CancellationGraceMilliseconds,
    int ArtificialFileDelayMilliseconds)
{
    public void Validate()
    {
        if (ParserConcurrency is < 1 or > 16 ||
            AggregatorChannelCapacity is < 1 or > 256 ||
            MaximumOpenAttempts < ParserConcurrency || MaximumOpenAttempts > 64 ||
            MaximumFactCountPerBatch is < 1 or > 4096 ||
            MaximumFactBytesPerBatch is < 1024 or > 4 * 1024 * 1024 ||
            MaximumTargetCatalogEntriesPerBatch is < 1 or > 4096 ||
            MaximumTargetCatalogBytesPerBatch is < 1024 or > 4 * 1024 * 1024 ||
            MaximumInputBytes < 1 || MaximumSourceBytes < 1 ||
            MaximumSourceBytes > MaximumInputBytes || MaximumWorkingSetBytes < 1 ||
            MinimumAvailableMemoryBytes < 0 ||
            MaximumWorkerCpuMilliCores is < 0 or > 64_000 ||
            CpuSampleWindowMilliseconds is < 1_000 or > 5 * 60 * 1000 ||
            MinimumLaunchDiskBytes < 0 || MinimumAvailableDiskBytes < 0 ||
            MinimumAvailableDiskBytes > MinimumLaunchDiskBytes ||
            MaximumCandidateDatabaseBytes < 1 ||
            FullBuildTargetMilliseconds is < 100 or > 2 * 60 * 60 * 1000 ||
            MaximumElapsedMilliseconds is < 100 or > 2 * 60 * 60 * 1000 ||
            FullBuildTargetMilliseconds > MaximumElapsedMilliseconds ||
            YamlFileTimeoutMilliseconds is < 0 or > 2 * 60 * 60 * 1000 ||
            HeartbeatIntervalMilliseconds is < 25 or > 10_000 ||
            CancellationGraceMilliseconds is < 100 or > 60_000 ||
            ArtificialFileDelayMilliseconds is < 0 or > 10_000)
        {
            throw new ProjectServiceContractException(
                "index_worker_limits_invalid",
                "Index Worker limits are outside their bounded protocol ranges.");
        }
    }
}

internal sealed record IndexWorkerRequest(
    string Schema,
    string JobId,
    string Generation,
    string ManifestDescriptorPath,
    ManifestReconcilePlan Plan,
    IndexWorkerManifestReceipt ManifestReceipt,
    IReadOnlyList<IndexWorkerSourceRoot> SourceRoots,
    IndexWorkerAttemptSettingsHandoff AttemptSettings,
    ProductionExecutionProfileSnapshot ExecutionProfile,
    bool RequireCompleteCandidate)
{
    public const string ExpectedSchema = "resdb-index-worker-request-v3";
    public const string MemorySchema = "resdb-index-worker-request-v4";
    public const string FormalSchema = "resdb-index-worker-request-v5";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IndexWorkerFormalBaseHandoff? FormalBase { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public WorkerMemoryBudget? MemoryBudget { get; init; }

    // The service creates this once at the launch boundary and the Worker echoes it
    // in every durable status record.
    public string WorkerLaunchId { get; init; } = string.Empty;

    [JsonIgnore]
    public IndexWorkerLimits Limits => ExecutionProfile.Limits;

    public void Validate(ProjectServicePaths paths, bool routeOnly = false)
    {
        ArgumentNullException.ThrowIfNull(paths);
        if ((Schema != ExpectedSchema && Schema != MemorySchema && Schema != FormalSchema) || !IndexWorkerProtocol.IsJobId(JobId))
        {
            throw new ProjectServiceContractException(
                "index_worker_request_identity_invalid",
                "Index Worker request schema or job identity is invalid.");
        }

        if (paths.IsProduction || Schema == FormalSchema || WorkerLaunchId.Length != 0)
        {
            ExternalControlProtocol.RequireUuidV4(WorkerLaunchId, "worker_launch_id");
        }

        Aggregator.GenerationControlDocument.RequireGeneration(Generation);
        ArgumentNullException.ThrowIfNull(Plan);
        ArgumentNullException.ThrowIfNull(ManifestReceipt);
        ArgumentNullException.ThrowIfNull(SourceRoots);
        ArgumentNullException.ThrowIfNull(AttemptSettings);
        ArgumentNullException.ThrowIfNull(ExecutionProfile);
        AttemptSettings.Validate();
        ExecutionProfile.Validate();
        if (!routeOnly && (ExecutionProfile.MemoryPolicy != null) != (MemoryBudget != null))
            throw WorkerMemoryPolicy.Invalid("Request policy/budget presence differs.");
        if (!routeOnly && Schema != FormalSchema && (Schema == MemorySchema) != (MemoryBudget != null))
            throw WorkerMemoryPolicy.Invalid("Request schema/budget presence differs.");
        if ((Schema == FormalSchema) != (FormalBase != null))
            throw new ProjectServiceContractException("formal_base_request_schema", "Formal Base requires its independent v5 protocol.");
        FormalBase?.Validate(this);
        MemoryBudget?.Validate(ExecutionProfile, JobId, WorkerLaunchId, Generation,
            ManifestReceipt.PlanHash);
        if (paths.IsProduction)
        {
            ProductionExecutionProfileRegistry.Package.RequireRegistered(ExecutionProfile);
        }
        IndexWorkerProtocol.RequireRunOwnedPath(paths, ManifestDescriptorPath);
        if (!File.Exists(ManifestDescriptorPath))
        {
            throw new ProjectServiceContractException(
                "index_worker_manifest_missing",
                "Index Worker Manifest descriptor does not exist.");
        }

        if (ManifestReceipt.Schema != IndexWorkerManifestReceipt.ExpectedSchema ||
            !IndexWorkerProtocol.IsLowerHex(ManifestReceipt.ScopeHash, 64) ||
            !IndexWorkerProtocol.IsLowerHex(ManifestReceipt.PlanHash, 64) ||
            !IndexWorkerProtocol.IsLowerHex(ManifestReceipt.DescriptorSha256, 64) ||
            ManifestReceipt.RecordCount < 0 || ManifestReceipt.IndexedRecordCount < 0 ||
            ManifestReceipt.IndexedRecordCount > ManifestReceipt.RecordCount ||
            !ManifestReceipt.Complete || ManifestReceipt.Failure != null)
        {
            throw new ProjectServiceContractException(
                "index_worker_manifest_receipt_invalid",
                "Index Worker requires one complete, bounded Manifest receipt.");
        }

        if (!string.Equals(
                ManifestReceipt.PlanHash,
                ManifestReconcilePlanner.ComputePlanHash(Plan),
                StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "index_worker_plan_receipt_mismatch",
                "Index Worker plan does not match its Manifest receipt.");
        }

        if (SourceRoots.Count is < 1 or > 256)
        {
            throw new ProjectServiceContractException(
                "index_worker_source_root_count_invalid",
                "Index Worker requires between one and 256 source roots.");
        }

        var logicalRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var sourceRoot in SourceRoots)
        {
            ArgumentNullException.ThrowIfNull(sourceRoot);
            var logical = LogicalPath.NormalizeRoot(sourceRoot.LogicalRoot);
            if (!string.Equals(logical, sourceRoot.LogicalRoot, StringComparison.Ordinal) ||
                !logicalRoots.Add(logical) ||
                !Path.IsPathFullyQualified(sourceRoot.PhysicalRoot) ||
                !IndexWorkerProtocol.IsLowerHex(sourceRoot.ResolutionToken, 64) ||
                sourceRoot.SyntheticYamlReadDelayMilliseconds is < 0 or > 10_000 ||
                !sourceRoot.SyntheticFixture &&
                    sourceRoot.SyntheticYamlReadDelayMilliseconds != 0)
            {
                throw new ProjectServiceContractException(
                    "index_worker_source_root_invalid",
                    "Index Worker source roots must be unique canonical roots with absolute bindings.");
            }
        }
    }
}

internal sealed record IndexWorkerStatus(
    string Schema,
    string JobId,
    string LaunchId,
    int ProcessId,
    long ProcessStartUtcTicks,
    string Phase,
    long HeartbeatSequence,
    DateTimeOffset HeartbeatUtc,
    long ProcessedRecords,
    long TotalRecords,
    bool CancellationRequested)
{
    public const string ExpectedSchema = "resdb-index-worker-status-v1";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? CancellationObservedUtc { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CancellationObservedPhase { get; init; }
}

internal sealed record IndexWorkerPerformanceMetrics(
    long StableReaderSourceReadBytes,
    long StableReaderSourceReadMicroseconds,
    long StableReaderMetaReadBytes,
    long StableReaderMetaReadMicroseconds,
    long OrdinaryProviderSourceReadBytes,
    long OrdinaryProviderSourceReadMicroseconds,
    long OrdinaryProviderAttemptCount,
    long OrdinaryProviderExecutionMicroseconds,
    long OrdinaryProviderBridgePublicationMicroseconds,
    long AggregatorWriterOperationCount,
    long AggregatorWriterOperationMicroseconds,
    long AggregatorTransactionCount,
    long AggregatorCommitCount,
    long HeartbeatUpdateCount,
    long HeartbeatDurableWriteCount,
    long HeartbeatDurableWriteMicroseconds)
{
    public static IndexWorkerPerformanceMetrics Empty()
    {
        return new IndexWorkerPerformanceMetrics(
            StableReaderSourceReadBytes: 0,
            StableReaderSourceReadMicroseconds: 0,
            StableReaderMetaReadBytes: 0,
            StableReaderMetaReadMicroseconds: 0,
            OrdinaryProviderSourceReadBytes: 0,
            OrdinaryProviderSourceReadMicroseconds: 0,
            OrdinaryProviderAttemptCount: 0,
            OrdinaryProviderExecutionMicroseconds: 0,
            OrdinaryProviderBridgePublicationMicroseconds: 0,
            AggregatorWriterOperationCount: 0,
            AggregatorWriterOperationMicroseconds: 0,
            AggregatorTransactionCount: 0,
            AggregatorCommitCount: 0,
            HeartbeatUpdateCount: 0,
            HeartbeatDurableWriteCount: 0,
            HeartbeatDurableWriteMicroseconds: 0);
    }

    public void Validate()
    {
        if (StableReaderSourceReadBytes < 0 || StableReaderSourceReadMicroseconds < 0 ||
            StableReaderMetaReadBytes < 0 || StableReaderMetaReadMicroseconds < 0 ||
            OrdinaryProviderSourceReadBytes < 0 || OrdinaryProviderSourceReadMicroseconds < 0 ||
            OrdinaryProviderAttemptCount < 0 || OrdinaryProviderExecutionMicroseconds < 0 ||
            OrdinaryProviderBridgePublicationMicroseconds < 0 ||
            OrdinaryProviderBridgePublicationMicroseconds > OrdinaryProviderExecutionMicroseconds ||
            OrdinaryProviderSourceReadMicroseconds >
                OrdinaryProviderExecutionMicroseconds -
                OrdinaryProviderBridgePublicationMicroseconds ||
            (OrdinaryProviderAttemptCount == 0 &&
                (OrdinaryProviderSourceReadBytes != 0 ||
                 OrdinaryProviderSourceReadMicroseconds != 0 ||
                 OrdinaryProviderExecutionMicroseconds != 0 ||
                 OrdinaryProviderBridgePublicationMicroseconds != 0)) ||
            AggregatorWriterOperationCount < 0 || AggregatorWriterOperationMicroseconds < 0 ||
            AggregatorTransactionCount < 0 || AggregatorCommitCount < 0 ||
            AggregatorCommitCount > AggregatorTransactionCount || HeartbeatUpdateCount < 0 ||
            HeartbeatDurableWriteCount < 0 || HeartbeatDurableWriteMicroseconds < 0)
        {
            throw new ProjectServiceContractException(
                "index_worker_performance_invalid",
                "Index Worker performance observations must be monotonic non-negative totals.");
        }
    }
}

internal sealed record IndexWorkerResult(
    string Schema,
    string JobId,
    string Generation,
    IndexWorkerTerminalState State,
    bool Published,
    string? FailureCode,
    string? FailureMessage,
    string? CandidateStatus,
    string? ActiveGenerationBefore,
    string? ActiveGenerationAfter,
    long ManifestRecordCount,
    long IndexedRecordCount,
    long ProcessedRecordCount,
    long IdentityCount,
    long ProviderAttemptCount,
    long FactCount,
    int MaximumParserConcurrency,
    int AggregatorWriterLoopCount,
    int AggregatorWriterConnectionCount,
    int AggregatorQueueHighWater,
    long AggregatorBackpressureWaitCount,
    long HeartbeatSequence,
    int RecoveredStagingCount,
    long ElapsedMilliseconds,
    long PeakWorkingSetBytes,
    IndexWorkerV4AttemptSummary DocumentRangeV4,
    IndexWorkerPerformanceMetrics Performance)
{
    public const string ExpectedSchema = "resdb-index-worker-result-v3";
    public const string MemorySchema = "resdb-index-worker-result-v4";
    public const string FormalSchema = "resdb-index-worker-result-v5";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IndexWorkerFormalBaseSummary? FormalBase { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public WorkerMemorySummary? MemorySummary { get; init; }
    public const string PreviousSchema = "resdb-index-worker-result-v2";
#if RESDB_PROVIDER_VALIDATION_HARNESS
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DirectCandidateSummaryEvidence? DirectCandidateSummaryEvidence { get; init; }
#endif

    public void Validate()
    {
        if ((Schema != ExpectedSchema && Schema != MemorySchema && Schema != FormalSchema) || !IndexWorkerProtocol.IsJobId(JobId) ||
            Published != (State == IndexWorkerTerminalState.Published) ||
            (Published && (FailureCode != null || ActiveGenerationAfter != Generation)) ||
            (!Published && string.IsNullOrWhiteSpace(FailureCode)) ||
            (!Published && ActiveGenerationBefore != ActiveGenerationAfter) ||
            ManifestRecordCount < 0 || IndexedRecordCount < 0 ||
            ProcessedRecordCount < 0 || IdentityCount < 0 ||
            ProviderAttemptCount < 0 || FactCount < 0 ||
            MaximumParserConcurrency < 0 || AggregatorWriterLoopCount < 0 ||
            AggregatorWriterConnectionCount < 0 || AggregatorQueueHighWater < 0 ||
            AggregatorBackpressureWaitCount < 0 || HeartbeatSequence < 0 ||
            RecoveredStagingCount < 0 || ElapsedMilliseconds < 0 ||
            PeakWorkingSetBytes < 0 || DocumentRangeV4 == null || Performance == null)
        {
            throw new ProjectServiceContractException(
                "index_worker_result_invalid",
                "Index Worker result violates the terminal protocol shape.");
        }

        Aggregator.GenerationControlDocument.RequireGeneration(Generation);
        if (ActiveGenerationBefore != null)
        {
            Aggregator.GenerationControlDocument.RequireGeneration(ActiveGenerationBefore);
        }

        if (ActiveGenerationAfter != null)
        {
            Aggregator.GenerationControlDocument.RequireGeneration(ActiveGenerationAfter);
        }

        DocumentRangeV4.Validate();
        MemorySummary?.Validate();
        MemorySummary?.ValidateTerminalReason(FailureCode);
        if (Schema != FormalSchema && (Schema == MemorySchema) != (MemorySummary != null) ||
            MemorySummary != null && (MemorySummary.Budget.JobId != JobId ||
                MemorySummary.Budget.Generation != Generation))
            throw WorkerMemoryPolicy.Invalid("Worker result memory identity differs.");
        if ((Schema == FormalSchema) != (FormalBase != null))
            throw new ProjectServiceContractException("formal_base_result_schema", "Formal Base result requires v5 identity.");
        FormalBase?.Validate(Published);
        Performance.Validate();
        if (Performance.OrdinaryProviderAttemptCount > ProviderAttemptCount)
        {
            throw new ProjectServiceContractException(
                "index_worker_result_invalid",
                "Ordinary Provider attempts cannot exceed all observed Provider attempts.");
        }

        if (HeartbeatSequence != Performance.HeartbeatDurableWriteCount)
        {
            throw new ProjectServiceContractException(
                "index_worker_result_invalid",
                "The heartbeat sequence must equal the durable heartbeat publication count.");
        }

        if (Published && !DocumentRangeV4.Complete)
        {
            throw new ProjectServiceContractException(
                "index_worker_result_invalid",
                "A published Worker result requires complete v4 decision receipts.");
        }
    }
}

internal sealed class IndexWorkerContractException : Exception
{
    public IndexWorkerContractException(string code, string message, Exception? inner = null)
        : base(message, inner)
    {
        Code = code;
    }

    public string Code { get; }
}

internal sealed class IndexWorkerPaths
{
    public IndexWorkerPaths(ProjectServicePaths projectPaths, string jobId)
    {
        ArgumentNullException.ThrowIfNull(projectPaths);
        if (!IndexWorkerProtocol.IsJobId(jobId))
        {
            throw new ArgumentException("Invalid Index Worker job ID.", nameof(jobId));
        }

        WorkerRoot = Path.Combine(projectPaths.RunRoot, "worker");
        ControlRoot = Path.Combine(WorkerRoot, "control");
        StagingRoot = Path.Combine(WorkerRoot, "staging");
        PublicationRoot = projectPaths.PublicationRoot;
        RequestPath = Path.Combine(ControlRoot, jobId + ".request.json");
        ResultPath = Path.Combine(ControlRoot, jobId + ".result.json");
        LifecycleReceiptPath = Path.Combine(ControlRoot, jobId + ".lifecycle.json");
        WorkerPhaseTimingPath = Path.Combine(ControlRoot, jobId + ".worker-phase-timing.json");
        StartupPrefixDiagnosticsPath = Path.Combine(ControlRoot, jobId + ".startup-prefix-diagnostics.json");
        JobTimingPath = Path.Combine(ControlRoot, jobId + ".job-timing.json");
        RebuildMeasurementPath = Path.Combine(ControlRoot, jobId + ".rebuild-measurement.json");
        StatusPath = Path.Combine(ControlRoot, jobId + ".status.json");
        CancelPath = Path.Combine(ControlRoot, jobId + ".cancel");
        LaunchLockPath = Path.Combine(WorkerRoot, "index-worker-launch.lock");
        WorkerLockPath = Path.Combine(WorkerRoot, "index-worker.lock");
        JobStagingRoot = Path.Combine(StagingRoot, jobId);
        CandidateDatabasePath = Path.Combine(JobStagingRoot, "candidate", "resdb.sqlite");
        StdoutPath = Path.Combine(ControlRoot, jobId + ".stdout.log");
        StderrPath = Path.Combine(ControlRoot, jobId + ".stderr.log");
        V4AttemptReceiptRoot = Path.Combine(ControlRoot, jobId + ".v4-attempts");

        foreach (var path in new[]
        {
            WorkerRoot,
            ControlRoot,
            StagingRoot,
            PublicationRoot,
            RequestPath,
            ResultPath,
            LifecycleReceiptPath,
            WorkerPhaseTimingPath,
            StartupPrefixDiagnosticsPath,
            JobTimingPath,
            RebuildMeasurementPath,
            StatusPath,
            CancelPath,
            LaunchLockPath,
            WorkerLockPath,
            JobStagingRoot,
            CandidateDatabasePath,
            StdoutPath,
            StderrPath,
            V4AttemptReceiptRoot
        })
        {
            projectPaths.AssertOwned(path);
        }
    }

    public string WorkerRoot { get; }

    public string ControlRoot { get; }

    public string StagingRoot { get; }

    public string PublicationRoot { get; }

    public string RequestPath { get; }

    public string ResultPath { get; }

    public string LifecycleReceiptPath { get; }

    public string WorkerPhaseTimingPath { get; }

    public string StartupPrefixDiagnosticsPath { get; }

    public string JobTimingPath { get; }

    public string RebuildMeasurementPath { get; }

    public string StatusPath { get; }

    public string CancelPath { get; }

    public string LaunchLockPath { get; }

    public string WorkerLockPath { get; }

    public string JobStagingRoot { get; }

    public string CandidateDatabasePath { get; }

    public string StdoutPath { get; }

    public string StderrPath { get; }

    public string V4AttemptReceiptRoot { get; }
}

internal static partial class IndexWorkerProtocol
{
    private const int MaximumControlBytes = 1024 * 1024;
    private const int MaximumAtomicReplaceAttempts = 41;
    private const int AtomicReplaceRetryDelayMilliseconds = 5;
    private const int WindowsSharingViolation = 32;
    private const int WindowsLockViolation = 33;

    private static readonly JsonSerializerOptions StrictJson = CreateJsonOptions();

    [GeneratedRegex("^[a-z0-9](?:[a-z0-9_-]{0,62}[a-z0-9])?$", RegexOptions.CultureInvariant)]
    private static partial Regex JobIdRegex();

    public static bool IsJobId(string? value)
    {
        return value != null && JobIdRegex().IsMatch(value);
    }

    public static bool IsLowerHex(string? value, int length)
    {
        return value != null && value.Length == length &&
            value.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f');
    }

    public static string DeriveValidationLaunchId(string jobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(jobId))[..16];
        bytes[7] = (byte)((bytes[7] & 0x0f) | 0x40);
        bytes[8] = (byte)((bytes[8] & 0x3f) | 0x80);
        return new Guid(bytes).ToString("D");
    }

    public static string ComputeSha256(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read | FileShare.Delete,
            64 * 1024,
            FileOptions.SequentialScan);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    public static void WriteRequest(
        ProjectServicePaths paths,
        IndexWorkerRequest request)
    {
        request.Validate(paths);
        WriteCanonical(paths, new IndexWorkerPaths(paths, request.JobId).RequestPath, request);
    }

    public static IndexWorkerRequest ReadRequest(
        ProjectServicePaths paths,
        string path)
    {
        return ReadRequestWithSha256(paths, path).Request;
    }

    public static (IndexWorkerRequest Request, string Sha256) ReadRequestWithSha256(
        ProjectServicePaths paths,
        string path)
    {
        var request = ReadCanonical<IndexWorkerRequest>(
            paths,
            path,
            "Index Worker request",
            out var sha256);
        request.Validate(paths);
        return (request, sha256);
    }

    public static void WriteStatus(
        ProjectServicePaths paths,
        string path,
        IndexWorkerStatus status,
        Action<StartupPrefixStatusWriteTiming>? timing = null)
    {
        if (status.Schema != IndexWorkerStatus.ExpectedSchema ||
            !IsJobId(status.JobId) || !Guid.TryParseExact(status.LaunchId, "D", out _) ||
            status.ProcessId <= 0 || status.ProcessStartUtcTicks <= 0 ||
            string.IsNullOrWhiteSpace(status.Phase) || status.HeartbeatSequence < 0 ||
            status.ProcessedRecords < 0 || status.TotalRecords < 0 ||
            (status.CancellationObservedUtc != null) != (status.CancellationObservedPhase != null) ||
            status.CancellationObservedUtc != null &&
                (!status.CancellationRequested || string.IsNullOrWhiteSpace(status.CancellationObservedPhase)))
        {
            throw new ProjectServiceContractException(
                "index_worker_status_invalid",
                "Index Worker heartbeat status is invalid.");
        }

        WriteCanonical(paths, path, status, replace: true, timing);
    }

    internal static void WriteStartupPrefixDiagnostics(
        ProjectServicePaths paths,
        string path,
        StartupPrefixDiagnosticsReceipt receipt)
    {
        if (receipt.Schema != StartupPrefixDiagnosticsReceipt.ExpectedSchema ||
            receipt.SnapshotInvalid() || !string.Equals(Path.GetFullPath(path),
                new IndexWorkerPaths(paths, receipt.JobId).StartupPrefixDiagnosticsPath,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ProjectServiceContractException(
                "startup_prefix_diagnostics_invalid",
                "Startup prefix diagnostics receipt is invalid.");
        }

        var bytes = SerializeCanonical(receipt);
        if (bytes.Length > StartupPrefixDiagnosticsReceipt.MaximumBytes)
        {
            throw new ProjectServiceContractException(
                "startup_prefix_diagnostics_too_large",
                "Startup prefix diagnostics receipt exceeds its bounded size.");
        }

        WriteCanonical(paths, path, receipt, replace: true);
    }

    public static IndexWorkerStatus ReadStatus(ProjectServicePaths paths, string path)
    {
        return ReadCanonical<IndexWorkerStatus>(paths, path, "Index Worker status");
    }

    public static void WriteResult(
        ProjectServicePaths paths,
        string path,
        IndexWorkerResult result)
    {
        result.Validate();
        WriteCanonical(paths, path, result, replace: true);
    }

    public static IndexWorkerResult ReadResult(ProjectServicePaths paths, string path)
    {
        var result = ReadCanonical<IndexWorkerResult>(paths, path, "Index Worker result");
        result.Validate();
        return result;
    }

    public static string RequireRunOwnedPath(ProjectServicePaths paths, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        paths.AssertOwned(path);
        var full = Path.GetFullPath(path).TrimEnd('\\', '/');
        var runRoot = Path.GetFullPath(paths.RunRoot).TrimEnd('\\', '/');
        if (!string.Equals(full, runRoot, StringComparison.OrdinalIgnoreCase) &&
            !full.StartsWith(
                runRoot + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ProjectServiceContractException(
                "index_worker_path_outside_run",
                "Index Worker control paths must remain inside the selected run root.");
        }

        return full;
    }

    private static T ReadCanonical<T>(
        ProjectServicePaths paths,
        string path,
        string description)
        where T : class
    {
        return ReadCanonical<T>(paths, path, description, out _);
    }

    private static T ReadCanonical<T>(
        ProjectServicePaths paths,
        string path,
        string description,
        out string sha256)
        where T : class
    {
        var fullPath = RequireRunOwnedPath(paths, path);
        var info = new FileInfo(fullPath);
        if (!info.Exists || info.Length is < 2 or > MaximumControlBytes)
        {
            throw new ProjectServiceContractException(
                "index_worker_control_size_invalid",
                description + " is missing, empty, or oversized.");
        }

        var bytes = ReadStable(fullPath, checked((int)info.Length), description);
        if (bytes[^1] != (byte)'\n')
        {
            throw new ProjectServiceContractException(
                "index_worker_control_noncanonical",
                description + " must end with one LF.");
        }

        T value;
        try
        {
            value = JsonSerializer.Deserialize<T>(bytes.AsSpan(0, bytes.Length - 1), StrictJson)
                ?? throw new JsonException(description + " deserialized as null.");
        }
        catch (JsonException exception)
        {
            throw new ProjectServiceContractException(
                "index_worker_control_json_invalid",
                description + " is not strict protocol JSON.",
                exception);
        }

        var canonical = SerializeCanonical(value);
        if (!bytes.AsSpan().SequenceEqual(canonical))
        {
            throw new ProjectServiceContractException(
                "index_worker_control_noncanonical",
                description + " is not canonical protocol JSON.");
        }

        sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        return value;
    }

    private static byte[] ReadStable(string path, int length, string description)
    {
        var bytes = new byte[length];
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            4096,
            FileOptions.SequentialScan);
        var offset = 0;
        while (offset < bytes.Length)
        {
            var read = stream.Read(bytes, offset, bytes.Length - offset);
            if (read == 0)
            {
                throw new ProjectServiceContractException(
                    "index_worker_control_changed",
                    description + " changed while being read.");
            }

            offset += read;
        }

        if (stream.ReadByte() != -1)
        {
            throw new ProjectServiceContractException(
                "index_worker_control_changed",
                description + " changed while being read.");
        }

        return bytes;
    }

    private static void WriteCanonical<T>(
        ProjectServicePaths paths,
        string path,
        T value,
        bool replace = false,
        Action<StartupPrefixStatusWriteTiming>? timing = null)
    {
        var fullPath = RequireRunOwnedPath(paths, path);
        var parent = Path.GetDirectoryName(fullPath) ?? throw new InvalidOperationException(
            "Index Worker control file has no parent directory.");
        paths.AssertOwned(parent);
        Directory.CreateDirectory(parent);
        var totalStarted = timing != null ? Stopwatch.GetTimestamp() : 0;
        var serializeTicks = 0L;
        var flushTicks = 0L;
        var replaceTicks = 0L;
        var serialized = false;
        var flushEntered = false;
        var flushed = false;
        var commitEntered = false;
        var committed = false;
        string? tempPath = null;
        try
        {
            byte[] bytes;
            try { bytes = SerializeCanonical(value); serialized = true; }
            finally { if (timing != null) serializeTicks = Stopwatch.GetTimestamp() - totalStarted; }
            tempPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            paths.AssertOwned(tempPath);
            using (var stream = new FileStream(
                tempPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                stream.Write(bytes);
                var flushStarted = timing != null ? Stopwatch.GetTimestamp() : 0;
                flushEntered = true;
                try { stream.Flush(flushToDisk: true); flushed = true; }
                finally { if (timing != null) flushTicks = Stopwatch.GetTimestamp() - flushStarted; }
            }

            if (File.Exists(fullPath))
            {
                if (!replace)
                {
                    throw new ProjectServiceContractException(
                        "index_worker_control_exists",
                        "Index Worker immutable control file already exists.");
                }

                var replaceStarted = timing != null ? Stopwatch.GetTimestamp() : 0;
                commitEntered = true;
                try { ReplaceWithSharingRetry(tempPath, fullPath); committed = true; }
                finally { if (timing != null) replaceTicks = Stopwatch.GetTimestamp() - replaceStarted; }
            }
            else
            {
                var moveStarted = timing != null ? Stopwatch.GetTimestamp() : 0;
                commitEntered = true;
                try { File.Move(tempPath, fullPath); committed = true; }
                finally { if (timing != null) replaceTicks = Stopwatch.GetTimestamp() - moveStarted; }
            }
        }
        finally
        {
            // Timing callbacks must not skip cleanup or mask a serialization/I/O error.
            if (timing != null)
                try { timing(new(serializeTicks, flushTicks, replaceTicks, Stopwatch.GetTimestamp() - totalStarted,
                    serialized, flushEntered, flushed, commitEntered, committed)); }
                catch { }
            if (tempPath != null && File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static void ReplaceWithSharingRetry(string sourcePath, string destinationPath)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Replace(sourcePath, destinationPath, null);
                return;
            }
            catch (IOException exception) when (
                attempt < MaximumAtomicReplaceAttempts &&
                IsWindowsSharingOrLockViolation(exception))
            {
                Thread.Sleep(AtomicReplaceRetryDelayMilliseconds);
            }
        }
    }

    private static bool IsWindowsSharingOrLockViolation(IOException exception)
    {
        var nativeError = exception.HResult & 0xFFFF;
        return nativeError is WindowsSharingViolation or WindowsLockViolation;
    }

    private static byte[] SerializeCanonical<T>(T value)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(value, StrictJson);
        if (json.Length + 1 > MaximumControlBytes)
        {
            throw new ProjectServiceContractException(
                "index_worker_control_too_large",
                "Index Worker control payload exceeds its hard byte limit.");
        }

        var result = new byte[json.Length + 1];
        json.CopyTo(result, 0);
        result[^1] = (byte)'\n';
        return result;
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
            PropertyNameCaseInsensitive = false,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }
}
