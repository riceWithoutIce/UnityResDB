using System.Buffers;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.ProjectService;

internal sealed record RepresentativeProjectEntryEvidence(
    string ContractId,
    int SchemaVersion,
    string EntryId,
    string CapturedUtc,
    string ExpiresUtc,
    RepresentativeEntryIdentity Identity,
    RepresentativeEntryDataset Dataset,
    RepresentativeEntryRouting Routing,
    RepresentativeEntryExecutionProfile ExecutionProfile,
    RepresentativeEntryResources Resources,
    RepresentativeEntrySafety Safety,
    RepresentativeEntryAuthorization Authorization);

internal sealed record RepresentativeEntryIdentity(
    string LockedProjectIdentitySha256,
    string ObservedProjectIdentitySha256,
    string LockedCheckoutIdentitySha256,
    string ObservedCheckoutIdentitySha256,
    string LockedProductCommit,
    string ObservedProductCommit,
    string PackageVersion,
    string RuntimeVersion,
    string LockedRuntimeManifestSha256,
    string ObservedRuntimeManifestSha256,
    string WorkerRequestSchema,
    string SettingsSchema,
    string LockedSettingsConfigurationSha256,
    string ObservedSettingsConfigurationSha256,
    long LockedSettingsProfileEpoch,
    long ObservedSettingsProfileEpoch,
    string LockedEffectiveProfileSha256,
    string ObservedEffectiveProfileSha256,
    int SettingsDeadlineMilliseconds);

internal sealed record RepresentativeEntryProviderBucket(
    string ProviderKind,
    string ResourceClass,
    long FileCount,
    long SourceBytes,
    long MetaBytes,
    long LargestSourceBytes);

internal sealed record RepresentativeEntryDataset(
    string DatasetId,
    string ManifestSha256,
    string AggregateLockSha256,
    long ResourceCount,
    long SourceBytes,
    long MetaBytes,
    long LargestSourceBytes,
    long EstimatedCandidateDatabaseBytes,
    IReadOnlyList<RepresentativeEntryProviderBucket> ProviderBuckets);

internal sealed record RepresentativeEntryLaneEstimateBucket(
    int EstimatedLaneCount,
    long FileCount,
    long SourceBytes,
    long LargestSourceBytes);

internal sealed record RepresentativeEntryRouting(
    string Mode,
    long ParallelActivationThresholdBytes,
    long TargetRangeBytes,
    int HardLaneLimit,
    bool WorkerCountUserConfigurable,
    bool ParserCountUserConfigurable,
    bool FallbackAllowed,
    long ProviderCapableFileCount,
    long AutomaticAdmissionCandidateCount,
    long OrdinaryRouteFileCount,
    int MaximumEstimatedLaneCount,
    long EstimatedCapacityExceededFileCount,
    IReadOnlyList<RepresentativeEntryLaneEstimateBucket> LaneEstimateBuckets);

internal sealed record RepresentativeEntryExecutionProfile(
    string ProfileId,
    int ProfileVersion,
    string LockedConfigurationSha256,
    string ObservedConfigurationSha256,
    int OrdinaryParserConcurrency,
    int MaximumOpenAttempts,
    long MaximumInputBytes,
    long MaximumSourceBytes,
    long MaximumWorkingSetBytes,
    long MinimumAvailableMemoryBytes,
    long MaximumCandidateDatabaseBytes,
    long MaximumSessionSpillBytes,
    long MinimumLaunchDiskBytes,
    long MinimumRuntimeDiskBytes,
    int MaximumWorkerCpuMillicores,
    int CpuSampleWindowMilliseconds,
    int FullBuildTargetMilliseconds,
    int MaximumElapsedMilliseconds,
    int OrdinaryYamlFileTimeoutMilliseconds,
    int DocumentRangeDeadlineMilliseconds,
    int CancellationGraceMilliseconds);

internal sealed record RepresentativeEntryHeadroom(
    long ObservedAvailableBytes,
    long RequiredAvailableBytes,
    long RemainingHeadroomBytes);

internal sealed record RepresentativeEntryResources(
    RepresentativeEntryHeadroom Memory,
    RepresentativeEntryHeadroom Disk);

internal sealed record RepresentativeEntrySafety(
    string SourceAccess,
    bool ProtectedInputsUnchanged,
    bool RollbackContractVerified,
    bool ActiveStatePreservedOnFailure,
    string ActiveGenerationState,
    string QueryFreshness,
    bool QueryCanTriggerBuild,
    bool QueryWaitsForBuild,
    string EditorState,
    string ServiceState,
    long ActiveWorkerCount,
    long ActiveParserCount,
    long OwnedSourceHandleCount,
    long OwnedStagingEntryCount);

internal sealed record RepresentativeEntryAuthorization(
    string Status,
    string Stage,
    string AuthorizationId,
    string AuthorizedUtc,
    string ExpiresUtc,
    bool SingleRun,
    bool LargeSourceReadAuthorized,
    bool FullBuildAuthorized);

internal sealed record RepresentativeEntryCheck(
    string Name,
    string Status);

internal sealed record RepresentativeProjectEntryResult(
    string ReportSchema,
    string ContractId,
    string EvaluatedUtc,
    string EntryId,
    string EvidenceSha256,
    string Decision,
    bool Ready,
    IReadOnlyList<string> ReasonCodes,
    IReadOnlyList<RepresentativeEntryCheck> Checks);

internal sealed record RepresentativePreflightOptions(
    string ProjectRoot,
    string EvidencePath,
    string ReportPath)
{
    public static RepresentativePreflightOptions Parse(string[] args)
    {
        string? projectRoot = null;
        string? evidencePath = null;
        string? reportPath = null;
        for (var index = 0; index < args.Length; index++)
        {
            var option = args[index];
            var value = ReadValue(args, ref index, option);
            switch (option)
            {
                case "--project-root" when projectRoot == null:
                    projectRoot = value;
                    break;
                case "--evidence" when evidencePath == null:
                    evidencePath = value;
                    break;
                case "--report" when reportPath == null:
                    reportPath = value;
                    break;
                default:
                    throw new ArgumentException(
                        $"Unknown or duplicate representative-preflight argument: {option}");
            }
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(evidencePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(reportPath);
        return new RepresentativePreflightOptions(projectRoot, evidencePath, reportPath);
    }

    private static string ReadValue(string[] args, ref int index, string option)
    {
        if (++index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
        {
            throw new ArgumentException($"Missing value for {option}.");
        }

        return args[index];
    }
}

internal sealed class RepresentativeProjectEntryPaths
{
    private readonly StringComparison comparison = StringComparison.OrdinalIgnoreCase;

    public RepresentativeProjectEntryPaths(string projectRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ProjectRoot = Path.GetFullPath(projectRoot).TrimEnd('\r', '\n', '\\', '/');
        foreach (var required in new[] { "Assets", "Packages", "ProjectSettings" })
        {
            if (!Directory.Exists(Path.Combine(ProjectRoot, required)))
            {
                throw new ProjectServiceContractException(
                    "unity_project_required",
                    $"Project root is missing {required}.");
            }
        }

        ReportRoot = Path.Combine(
            ProjectRoot,
            "Library",
            "ResDB",
            "reports",
            "representative-project-entry-v1");
        AssertNoReparseBoundary(ProjectRoot);
    }

    public string ProjectRoot { get; }

    public string ReportRoot { get; }

    public string AssertJsonPath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = Path.GetFullPath(path);
        if (!IsWithin(fullPath, ReportRoot) ||
            !string.Equals(Path.GetExtension(fullPath), ".json", comparison))
        {
            throw new ProjectServiceContractException(
                "representative_entry_path_outside_report_root",
                "Representative entry JSON must remain below its project-local report root.");
        }

        AssertNoReparseBoundary(fullPath);
        return fullPath;
    }

    public string AssertTemporaryPath(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (!IsWithin(fullPath, ReportRoot))
        {
            throw new ProjectServiceContractException(
                "representative_entry_path_outside_report_root",
                "Representative entry temporary output escaped its report root.");
        }

        AssertNoReparseBoundary(fullPath);
        return fullPath;
    }

    private bool IsWithin(string path, string root)
    {
        var fullRoot = Path.GetFullPath(root).TrimEnd('\\', '/');
        var fullPath = Path.GetFullPath(path).TrimEnd('\\', '/');
        return string.Equals(fullPath, fullRoot, comparison) ||
            fullPath.StartsWith(fullRoot + Path.DirectorySeparatorChar, comparison);
    }

    private void AssertNoReparseBoundary(string path)
    {
        var current = ProjectRoot;
        if (File.Exists(current) || Directory.Exists(current))
        {
            RequireNotReparse(current);
        }

        var relative = Path.GetRelativePath(ProjectRoot, path);
        if (relative == ".." ||
            relative.StartsWith(".." + Path.DirectorySeparatorChar, comparison))
        {
            throw new ProjectServiceContractException(
                "representative_entry_path_outside_report_root",
                "Representative entry path escaped the selected project.");
        }

        foreach (var segment in relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if (File.Exists(current) || Directory.Exists(current))
            {
                RequireNotReparse(current);
            }
        }
    }

    private static void RequireNotReparse(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
        {
            throw new ProjectServiceContractException(
                "representative_entry_reparse_boundary",
                "Representative entry path crosses a reparse point.");
        }
    }
}

internal static class RepresentativeProjectEntryHarness
{
    public const string ContractId = "resdb-representative-project-entry/v1";
    public const string ReportSchema = "resdb-representative-project-entry-result/v1";
    public const string ReadyDecision = "ready_for_stage_4_canary";
    public const string BlockedDecision = "blocked_before_stage_4_canary";
    public const int MaximumEvidenceBytes = 1024 * 1024;
    public const int HardLaneLimit = 32;
    private const long BytesPerMebibyte = 1024L * 1024L;

    private static readonly string[] CheckNames =
    {
        "evidence_structure",
        "evidence_freshness",
        "identity",
        "dataset_aggregate",
        "dataset_lock",
        "routing_capacity",
        "execution_profile",
        "execution_capacity",
        "memory_headroom",
        "disk_headroom",
        "rollback_freshness",
        "resource_ownership",
        "authorization"
    };

    private static readonly JsonSerializerOptions EvidenceJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        MaxDepth = 32
    };

    private static readonly JsonSerializerOptions ReportJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        MaxDepth = 32
    };

    public static RepresentativeProjectEntryResult Run(
        string projectRoot,
        string evidencePath,
        string reportPath,
        DateTimeOffset? evaluatedUtc = null)
    {
        var paths = new RepresentativeProjectEntryPaths(projectRoot);
        var safeEvidencePath = paths.AssertJsonPath(evidencePath);
        var safeReportPath = paths.AssertJsonPath(reportPath);
        if (string.Equals(
                safeEvidencePath,
                safeReportPath,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ProjectServiceContractException(
                "representative_entry_path_conflict",
                "Representative evidence and result paths must differ.");
        }

        if (!File.Exists(safeEvidencePath))
        {
            throw new ProjectServiceContractException(
                "representative_entry_evidence_missing",
                "Representative entry evidence is missing.");
        }

        var now = (evaluatedUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        RepresentativeProjectEntryResult result;
        using (var stream = new FileStream(
            safeEvidencePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 64 * 1024,
            FileOptions.SequentialScan))
        {
            if (stream.Length is < 2 or > MaximumEvidenceBytes)
            {
                result = InvalidResult(now, string.Empty);
            }
            else
            {
                var bytes = new byte[checked((int)stream.Length)];
                stream.ReadExactly(bytes);
                result = Evaluate(bytes, now);
            }
        }

        WriteResult(paths, safeReportPath, result);
        return result;
    }

    public static RepresentativeProjectEntryResult Evaluate(
        ReadOnlySpan<byte> evidenceBytes,
        DateTimeOffset evaluatedUtc)
    {
        var evidenceHash = LowerHex(SHA256.HashData(evidenceBytes));
        RepresentativeProjectEntryEvidence evidence;
        try
        {
            RejectDuplicateProperties(evidenceBytes);
            evidence = JsonSerializer.Deserialize<RepresentativeProjectEntryEvidence>(
                evidenceBytes,
                EvidenceJsonOptions) ?? throw new JsonException("Evidence JSON was null.");
            ValidateShape(evidence);
        }
        catch (Exception exception) when (
            exception is JsonException or InvalidDataException or OverflowException or
            DecoderFallbackException or ArgumentException)
        {
            return InvalidResult(evaluatedUtc, evidenceHash);
        }

        var reasons = new List<string>();
        var checks = new List<RepresentativeEntryCheck>
        {
            new("evidence_structure", "pass")
        };
        RunCheck(
            checks,
            reasons,
            "evidence_freshness",
            "entry_evidence_stale",
            values => ValidateFreshness(evidence, evaluatedUtc, values));
        RunCheck(
            checks,
            reasons,
            "identity",
            "identity_drift",
            values => ValidateIdentity(evidence.Identity, values));
        RunCheck(
            checks,
            reasons,
            "dataset_aggregate",
            "dataset_aggregate_invalid",
            values => ValidateDatasetAggregate(evidence.Dataset, values));
        RunCheck(
            checks,
            reasons,
            "dataset_lock",
            "dataset_lock_mismatch",
            values => ValidateDatasetLock(evidence, values));
        RunCheck(
            checks,
            reasons,
            "routing_capacity",
            "routing_summary_invalid",
            values => ValidateRouting(evidence, values));
        RunCheck(
            checks,
            reasons,
            "execution_profile",
            "execution_profile_invalid",
            values => ValidateExecutionProfile(evidence, values));
        RunCheck(
            checks,
            reasons,
            "execution_capacity",
            "worker_input_capacity_exceeded",
            values => ValidateExecutionCapacity(evidence, values));
        RunCheck(
            checks,
            reasons,
            "memory_headroom",
            "memory_headroom_insufficient",
            values => ValidateMemoryHeadroom(evidence, values));
        RunCheck(
            checks,
            reasons,
            "disk_headroom",
            "disk_headroom_insufficient",
            values => ValidateDiskHeadroom(evidence, values));
        RunCheck(
            checks,
            reasons,
            "rollback_freshness",
            "rollback_baseline_invalid",
            values => ValidateRollbackBaseline(evidence.Safety, values));
        RunCheck(
            checks,
            reasons,
            "resource_ownership",
            "outstanding_resources_detected",
            values => ValidateResourceOwnership(evidence.Safety, values));
        RunCheck(
            checks,
            reasons,
            "authorization",
            "stage_4_authorization_missing",
            values => ValidateAuthorization(evidence.Authorization, evaluatedUtc, values));

        var ready = reasons.Count == 0;
        return new RepresentativeProjectEntryResult(
            ReportSchema,
            ContractId,
            FormatUtc(evaluatedUtc),
            evidence.EntryId,
            evidenceHash,
            ready ? ReadyDecision : BlockedDecision,
            ready,
            reasons,
            checks);
    }

    public static string SerializeEvidence(RepresentativeProjectEntryEvidence evidence)
    {
        ValidateShape(evidence);
        return JsonSerializer.Serialize(evidence, ReportJsonOptions) + Environment.NewLine;
    }

    public static string ComputeDatasetAggregateLock(
        RepresentativeProjectEntryEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            var dataset = evidence.Dataset;
            var routing = evidence.Routing;
            writer.WriteStartObject();
            writer.WriteString("dataset_id", dataset.DatasetId);
            writer.WriteString("manifest_sha256", dataset.ManifestSha256);
            writer.WriteNumber("resource_count", dataset.ResourceCount);
            writer.WriteNumber("source_bytes", dataset.SourceBytes);
            writer.WriteNumber("meta_bytes", dataset.MetaBytes);
            writer.WriteNumber("largest_source_bytes", dataset.LargestSourceBytes);
            writer.WriteNumber(
                "estimated_candidate_database_bytes",
                dataset.EstimatedCandidateDatabaseBytes);
            writer.WritePropertyName("provider_buckets");
            writer.WriteStartArray();
            foreach (var bucket in dataset.ProviderBuckets
                .OrderBy(value => value.ProviderKind, StringComparer.Ordinal)
                .ThenBy(value => value.ResourceClass, StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString("provider_kind", bucket.ProviderKind);
                writer.WriteString("resource_class", bucket.ResourceClass);
                writer.WriteNumber("file_count", bucket.FileCount);
                writer.WriteNumber("source_bytes", bucket.SourceBytes);
                writer.WriteNumber("meta_bytes", bucket.MetaBytes);
                writer.WriteNumber("largest_source_bytes", bucket.LargestSourceBytes);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteNumber(
                "parallel_activation_threshold_bytes",
                routing.ParallelActivationThresholdBytes);
            writer.WriteNumber("target_range_bytes", routing.TargetRangeBytes);
            writer.WriteNumber(
                "provider_capable_file_count",
                routing.ProviderCapableFileCount);
            writer.WriteNumber(
                "automatic_admission_candidate_count",
                routing.AutomaticAdmissionCandidateCount);
            writer.WriteNumber("ordinary_route_file_count", routing.OrdinaryRouteFileCount);
            writer.WriteNumber(
                "maximum_estimated_lane_count",
                routing.MaximumEstimatedLaneCount);
            writer.WriteNumber(
                "estimated_capacity_exceeded_file_count",
                routing.EstimatedCapacityExceededFileCount);
            writer.WritePropertyName("lane_estimate_buckets");
            writer.WriteStartArray();
            foreach (var bucket in routing.LaneEstimateBuckets
                .OrderBy(value => value.EstimatedLaneCount))
            {
                writer.WriteStartObject();
                writer.WriteNumber("estimated_lane_count", bucket.EstimatedLaneCount);
                writer.WriteNumber("file_count", bucket.FileCount);
                writer.WriteNumber("source_bytes", bucket.SourceBytes);
                writer.WriteNumber("largest_source_bytes", bucket.LargestSourceBytes);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return LowerHex(SHA256.HashData(buffer.WrittenSpan));
    }

    public static string ComputeExecutionProfileHash(
        RepresentativeEntryExecutionProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("profile_id", profile.ProfileId);
            writer.WriteNumber("profile_version", profile.ProfileVersion);
            writer.WriteNumber(
                "ordinary_parser_concurrency",
                profile.OrdinaryParserConcurrency);
            writer.WriteNumber("maximum_open_attempts", profile.MaximumOpenAttempts);
            writer.WriteNumber("maximum_input_bytes", profile.MaximumInputBytes);
            writer.WriteNumber("maximum_source_bytes", profile.MaximumSourceBytes);
            writer.WriteNumber(
                "maximum_working_set_bytes",
                profile.MaximumWorkingSetBytes);
            writer.WriteNumber(
                "minimum_available_memory_bytes",
                profile.MinimumAvailableMemoryBytes);
            writer.WriteNumber(
                "maximum_candidate_database_bytes",
                profile.MaximumCandidateDatabaseBytes);
            writer.WriteNumber(
                "maximum_session_spill_bytes",
                profile.MaximumSessionSpillBytes);
            writer.WriteNumber("minimum_launch_disk_bytes", profile.MinimumLaunchDiskBytes);
            writer.WriteNumber("minimum_runtime_disk_bytes", profile.MinimumRuntimeDiskBytes);
            writer.WriteNumber(
                "maximum_worker_cpu_millicores",
                profile.MaximumWorkerCpuMillicores);
            writer.WriteNumber(
                "cpu_sample_window_milliseconds",
                profile.CpuSampleWindowMilliseconds);
            writer.WriteNumber(
                "full_build_target_milliseconds",
                profile.FullBuildTargetMilliseconds);
            writer.WriteNumber(
                "maximum_elapsed_milliseconds",
                profile.MaximumElapsedMilliseconds);
            writer.WriteNumber(
                "ordinary_yaml_file_timeout_milliseconds",
                profile.OrdinaryYamlFileTimeoutMilliseconds);
            writer.WriteNumber(
                "document_range_deadline_milliseconds",
                profile.DocumentRangeDeadlineMilliseconds);
            writer.WriteNumber(
                "cancellation_grace_milliseconds",
                profile.CancellationGraceMilliseconds);
            writer.WriteEndObject();
        }

        return LowerHex(SHA256.HashData(buffer.WrittenSpan));
    }

    private static void ValidateShape(RepresentativeProjectEntryEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence.Identity);
        ArgumentNullException.ThrowIfNull(evidence.Dataset);
        ArgumentNullException.ThrowIfNull(evidence.Routing);
        ArgumentNullException.ThrowIfNull(evidence.ExecutionProfile);
        ArgumentNullException.ThrowIfNull(evidence.Resources);
        ArgumentNullException.ThrowIfNull(evidence.Resources.Memory);
        ArgumentNullException.ThrowIfNull(evidence.Resources.Disk);
        ArgumentNullException.ThrowIfNull(evidence.Safety);
        ArgumentNullException.ThrowIfNull(evidence.Authorization);
        Require(evidence.ContractId == ContractId && evidence.SchemaVersion == 1);
        Require(IsUuidV4(evidence.EntryId));
        Require(TryParseUtc(evidence.CapturedUtc, out _));
        Require(TryParseUtc(evidence.ExpiresUtc, out _));
        ValidateIdentityShape(evidence.Identity);
        ValidateDatasetShape(evidence.Dataset);
        ValidateRoutingShape(evidence.Routing);
        ValidateExecutionShape(evidence.ExecutionProfile);
        ValidateHeadroomShape(evidence.Resources.Memory);
        ValidateHeadroomShape(evidence.Resources.Disk);
        ValidateSafetyShape(evidence.Safety);
        ValidateAuthorizationShape(evidence.Authorization);
    }

    private static void ValidateIdentityShape(RepresentativeEntryIdentity value)
    {
        ArgumentNullException.ThrowIfNull(value);
        foreach (var hash in new[]
        {
            value.LockedProjectIdentitySha256,
            value.ObservedProjectIdentitySha256,
            value.LockedCheckoutIdentitySha256,
            value.ObservedCheckoutIdentitySha256,
            value.LockedRuntimeManifestSha256,
            value.ObservedRuntimeManifestSha256,
            value.LockedSettingsConfigurationSha256,
            value.ObservedSettingsConfigurationSha256,
            value.LockedEffectiveProfileSha256,
            value.ObservedEffectiveProfileSha256
        })
        {
            Require(IsLowerHex(hash, 64));
        }

        Require(IsLowerHex(value.LockedProductCommit, 40) ||
            IsLowerHex(value.LockedProductCommit, 64));
        Require(IsLowerHex(value.ObservedProductCommit, 40) ||
            IsLowerHex(value.ObservedProductCommit, 64));
        Require(IsVersion(value.PackageVersion) && IsVersion(value.RuntimeVersion));
        Require(value.WorkerRequestSchema == "resdb-index-worker-request-v2");
        Require(value.SettingsSchema ==
            "unity-yaml-document-range-v4-user-settings-schema/v1");
        Require(value.LockedSettingsProfileEpoch >= 0 &&
            value.ObservedSettingsProfileEpoch >= 0);
        Require(value.SettingsDeadlineMilliseconds is >= 1000 and <= 599999);
    }

    private static void ValidateDatasetShape(RepresentativeEntryDataset value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Require(IsUuidV4(value.DatasetId));
        Require(IsLowerHex(value.ManifestSha256, 64));
        Require(IsLowerHex(value.AggregateLockSha256, 64));
        Require(value.ResourceCount >= 100_000 && value.SourceBytes > 0 &&
            value.MetaBytes >= 0 && value.LargestSourceBytes > 0 &&
            value.EstimatedCandidateDatabaseBytes > 0);
        ArgumentNullException.ThrowIfNull(value.ProviderBuckets);
        Require(value.ProviderBuckets is { Count: >= 1 and <= 256 });
        foreach (var bucket in value.ProviderBuckets)
        {
            ArgumentNullException.ThrowIfNull(bucket);
            Require(IsSymbol(bucket.ProviderKind) && IsSymbol(bucket.ResourceClass));
            Require(bucket.FileCount > 0 && bucket.SourceBytes >= 0 &&
                bucket.MetaBytes >= 0 && bucket.LargestSourceBytes >= 0);
        }
    }

    private static void ValidateRoutingShape(RepresentativeEntryRouting value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Require(value.Mode == "automatic");
        Require(value.ParallelActivationThresholdBytes is >= 268435456 and <= 2146435072 &&
            value.ParallelActivationThresholdBytes % BytesPerMebibyte == 0);
        Require(value.TargetRangeBytes is >= 67108864 and <= 2146435072 &&
            value.TargetRangeBytes % BytesPerMebibyte == 0);
        Require(value.HardLaneLimit == HardLaneLimit &&
            !value.WorkerCountUserConfigurable &&
            !value.ParserCountUserConfigurable &&
            !value.FallbackAllowed);
        Require(value.ProviderCapableFileCount >= 0 &&
            value.AutomaticAdmissionCandidateCount >= 0 &&
            value.OrdinaryRouteFileCount >= 0 &&
            value.MaximumEstimatedLaneCount >= 0 &&
            value.EstimatedCapacityExceededFileCount >= 0);
        ArgumentNullException.ThrowIfNull(value.LaneEstimateBuckets);
        Require(value.LaneEstimateBuckets is { Count: <= 256 });
        foreach (var bucket in value.LaneEstimateBuckets)
        {
            ArgumentNullException.ThrowIfNull(bucket);
            Require(bucket.EstimatedLaneCount > 0 && bucket.FileCount > 0 &&
                bucket.SourceBytes > 0 &&
                bucket.LargestSourceBytes > 0);
        }
    }

    private static void ValidateExecutionShape(RepresentativeEntryExecutionProfile value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Require(IsProfileId(value.ProfileId));
        Require(value.ProfileVersion > 0);
        Require(IsLowerHex(value.LockedConfigurationSha256, 64) &&
            IsLowerHex(value.ObservedConfigurationSha256, 64));
        Require(value.OrdinaryParserConcurrency is >= 1 and <= 16);
        Require(value.MaximumOpenAttempts is >= 1 and <= 64);
        Require(value.MaximumInputBytes > 0 && value.MaximumSourceBytes > 0 &&
            value.MaximumWorkingSetBytes > 0 && value.MinimumAvailableMemoryBytes >= 0 &&
            value.MaximumCandidateDatabaseBytes > 0 &&
            value.MaximumSessionSpillBytes > 0 && value.MinimumLaunchDiskBytes >= 0 &&
            value.MinimumRuntimeDiskBytes >= 0);
        Require(value.MaximumWorkerCpuMillicores is >= 0 and <= 64000);
        Require(value.CpuSampleWindowMilliseconds is >= 1000 and <= 300000);
        Require(value.FullBuildTargetMilliseconds is >= 100 and <= 1800000 &&
            value.MaximumElapsedMilliseconds is >= 100 and <= 1800000);
        Require(value.OrdinaryYamlFileTimeoutMilliseconds is >= 0 and <= 1800000);
        Require(value.DocumentRangeDeadlineMilliseconds is >= 1000 and <= 599999);
        Require(value.CancellationGraceMilliseconds is >= 100 and <= 60000);
    }

    private static void ValidateHeadroomShape(RepresentativeEntryHeadroom value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Require(value.ObservedAvailableBytes >= 0 &&
            value.RequiredAvailableBytes >= 0 && value.RemainingHeadroomBytes >= 0);
    }

    private static void ValidateSafetyShape(RepresentativeEntrySafety value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Require(value.SourceAccess == "read_only");
        Require(value.ActiveGenerationState is "missing" or "valid_complete");
        Require(value.QueryFreshness is "unavailable" or "fresh");
        Require(!value.QueryCanTriggerBuild && !value.QueryWaitsForBuild);
        Require(value.EditorState == "ready_idle" && value.ServiceState is "stopped" or "idle");
        Require(value.ActiveWorkerCount >= 0 && value.ActiveParserCount >= 0 &&
            value.OwnedSourceHandleCount >= 0 && value.OwnedStagingEntryCount >= 0);
    }

    private static void ValidateAuthorizationShape(RepresentativeEntryAuthorization value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Require(value.Status is "pending" or "approved" or "revoked" or "expired");
        Require(value.Stage == "stage_4_canary" && value.SingleRun);
        Require(value.AuthorizationId != null &&
            (value.AuthorizationId.Length == 0 || IsUuidV4(value.AuthorizationId)));
        Require(value.AuthorizedUtc != null &&
            (value.AuthorizedUtc.Length == 0 || TryParseUtc(value.AuthorizedUtc, out _)));
        Require(value.ExpiresUtc != null &&
            (value.ExpiresUtc.Length == 0 || TryParseUtc(value.ExpiresUtc, out _)));
    }

    private static void ValidateFreshness(
        RepresentativeProjectEntryEvidence evidence,
        DateTimeOffset evaluatedUtc,
        List<string> reasons)
    {
        var captured = ParseUtc(evidence.CapturedUtc);
        var expires = ParseUtc(evidence.ExpiresUtc);
        var now = evaluatedUtc.ToUniversalTime();
        if (expires < captured || expires - captured > TimeSpan.FromMinutes(15) ||
            now < captured || now > expires)
        {
            AddReason(reasons, "entry_evidence_stale");
        }
    }

    private static void ValidateIdentity(
        RepresentativeEntryIdentity value,
        List<string> reasons)
    {
        if (!Equal(value.LockedProjectIdentitySha256, value.ObservedProjectIdentitySha256) ||
            !Equal(value.LockedCheckoutIdentitySha256, value.ObservedCheckoutIdentitySha256) ||
            !Equal(value.LockedProductCommit, value.ObservedProductCommit) ||
            !Equal(value.LockedRuntimeManifestSha256, value.ObservedRuntimeManifestSha256) ||
            !Equal(
                value.LockedSettingsConfigurationSha256,
                value.ObservedSettingsConfigurationSha256) ||
            value.LockedSettingsProfileEpoch != value.ObservedSettingsProfileEpoch ||
            !Equal(value.LockedEffectiveProfileSha256, value.ObservedEffectiveProfileSha256))
        {
            AddReason(reasons, "identity_drift");
        }
    }

    private static void ValidateDatasetAggregate(
        RepresentativeEntryDataset value,
        List<string> reasons)
    {
        try
        {
            long count = 0;
            long sourceBytes = 0;
            long metaBytes = 0;
            long largestSourceBytes = 0;
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var bucket in value.ProviderBuckets)
            {
                if (!keys.Add(bucket.ProviderKind + "\n" + bucket.ResourceClass) ||
                    bucket.LargestSourceBytes > bucket.SourceBytes)
                {
                    AddReason(reasons, "dataset_aggregate_invalid");
                }

                count = checked(count + bucket.FileCount);
                sourceBytes = checked(sourceBytes + bucket.SourceBytes);
                metaBytes = checked(metaBytes + bucket.MetaBytes);
                largestSourceBytes = Math.Max(largestSourceBytes, bucket.LargestSourceBytes);
            }

            if (count != value.ResourceCount || sourceBytes != value.SourceBytes ||
                metaBytes != value.MetaBytes ||
                largestSourceBytes != value.LargestSourceBytes ||
                value.LargestSourceBytes > value.SourceBytes)
            {
                AddReason(reasons, "dataset_aggregate_invalid");
            }
        }
        catch (OverflowException)
        {
            AddReason(reasons, "dataset_aggregate_invalid");
        }
    }

    private static void ValidateDatasetLock(
        RepresentativeProjectEntryEvidence evidence,
        List<string> reasons)
    {
        if (!Equal(
            evidence.Dataset.AggregateLockSha256,
            ComputeDatasetAggregateLock(evidence)))
        {
            AddReason(reasons, "dataset_lock_mismatch");
        }
    }

    private static void ValidateRouting(
        RepresentativeProjectEntryEvidence evidence,
        List<string> reasons)
    {
        var routing = evidence.Routing;
        var dataset = evidence.Dataset;
        try
        {
            if (checked(
                    routing.AutomaticAdmissionCandidateCount +
                    routing.OrdinaryRouteFileCount) != dataset.ResourceCount ||
                routing.ProviderCapableFileCount < routing.AutomaticAdmissionCandidateCount ||
                routing.ProviderCapableFileCount > dataset.ResourceCount)
            {
                AddReason(reasons, "routing_summary_invalid");
            }

            long fileCount = 0;
            long sourceBytes = 0;
            long capacityExceededFiles = 0;
            var maximumLaneCount = 0;
            var laneCounts = new HashSet<int>();
            foreach (var bucket in routing.LaneEstimateBuckets)
            {
                if (!laneCounts.Add(bucket.EstimatedLaneCount))
                {
                    AddReason(reasons, "routing_summary_invalid");
                }

                var lowerPerFile = checked(
                    (long)(bucket.EstimatedLaneCount - 1) * routing.TargetRangeBytes);
                var upperPerFile = checked(
                    (long)bucket.EstimatedLaneCount * routing.TargetRangeBytes);
                var admissionLowerPerFile = Math.Max(
                    lowerPerFile,
                    routing.ParallelActivationThresholdBytes - 1);
                var lowerTotal = checked(admissionLowerPerFile * bucket.FileCount);
                var upperTotal = checked(upperPerFile * bucket.FileCount);
                if (bucket.SourceBytes <= lowerTotal || bucket.SourceBytes > upperTotal ||
                    bucket.LargestSourceBytes <= admissionLowerPerFile ||
                    bucket.LargestSourceBytes > upperPerFile ||
                    bucket.LargestSourceBytes > bucket.SourceBytes)
                {
                    AddReason(reasons, "routing_summary_invalid");
                }

                fileCount = checked(fileCount + bucket.FileCount);
                sourceBytes = checked(sourceBytes + bucket.SourceBytes);
                maximumLaneCount = Math.Max(maximumLaneCount, bucket.EstimatedLaneCount);
                if (bucket.EstimatedLaneCount > routing.HardLaneLimit)
                {
                    capacityExceededFiles = checked(capacityExceededFiles + bucket.FileCount);
                }
            }

            if (fileCount != routing.AutomaticAdmissionCandidateCount ||
                sourceBytes > dataset.SourceBytes ||
                maximumLaneCount != routing.MaximumEstimatedLaneCount ||
                capacityExceededFiles != routing.EstimatedCapacityExceededFileCount)
            {
                AddReason(reasons, "routing_summary_invalid");
            }

            if (capacityExceededFiles != 0 || maximumLaneCount > routing.HardLaneLimit)
            {
                AddReason(reasons, "parallel_capacity_exceeded");
            }
        }
        catch (OverflowException)
        {
            AddReason(reasons, "routing_summary_invalid");
        }
    }

    private static void ValidateExecutionProfile(
        RepresentativeProjectEntryEvidence evidence,
        List<string> reasons)
    {
        var profile = evidence.ExecutionProfile;
        if (profile.MaximumOpenAttempts < profile.OrdinaryParserConcurrency ||
            profile.MaximumSourceBytes > profile.MaximumInputBytes ||
            profile.FullBuildTargetMilliseconds > profile.MaximumElapsedMilliseconds ||
            profile.OrdinaryYamlFileTimeoutMilliseconds > profile.MaximumElapsedMilliseconds ||
            profile.DocumentRangeDeadlineMilliseconds > profile.MaximumElapsedMilliseconds ||
            profile.CancellationGraceMilliseconds > profile.MaximumElapsedMilliseconds ||
            profile.DocumentRangeDeadlineMilliseconds !=
                evidence.Identity.SettingsDeadlineMilliseconds)
        {
            AddReason(reasons, "execution_profile_invalid");
        }

        var computed = ComputeExecutionProfileHash(profile);
        if (!Equal(profile.LockedConfigurationSha256, profile.ObservedConfigurationSha256) ||
            !Equal(profile.LockedConfigurationSha256, computed))
        {
            AddReason(reasons, "execution_profile_drift");
        }
    }

    private static void ValidateExecutionCapacity(
        RepresentativeProjectEntryEvidence evidence,
        List<string> reasons)
    {
        var dataset = evidence.Dataset;
        var profile = evidence.ExecutionProfile;
        try
        {
            if (checked(dataset.SourceBytes + dataset.MetaBytes) > profile.MaximumInputBytes)
            {
                AddReason(reasons, "worker_input_capacity_exceeded");
            }
        }
        catch (OverflowException)
        {
            AddReason(reasons, "worker_input_capacity_exceeded");
        }

        if (dataset.LargestSourceBytes > profile.MaximumSourceBytes)
        {
            AddReason(reasons, "worker_source_capacity_exceeded");
        }

        if (dataset.EstimatedCandidateDatabaseBytes > profile.MaximumCandidateDatabaseBytes)
        {
            AddReason(reasons, "candidate_database_capacity_exceeded");
        }
    }

    private static void ValidateMemoryHeadroom(
        RepresentativeProjectEntryEvidence evidence,
        List<string> reasons)
    {
        var memory = evidence.Resources.Memory;
        var profile = evidence.ExecutionProfile;
        try
        {
            var minimumRequirement = checked(
                profile.MaximumWorkingSetBytes + profile.MinimumAvailableMemoryBytes);
            if (memory.RequiredAvailableBytes < minimumRequirement ||
                memory.ObservedAvailableBytes < memory.RequiredAvailableBytes ||
                checked(memory.ObservedAvailableBytes - memory.RequiredAvailableBytes) !=
                    memory.RemainingHeadroomBytes)
            {
                AddReason(reasons, "memory_headroom_insufficient");
            }
        }
        catch (OverflowException)
        {
            AddReason(reasons, "memory_headroom_insufficient");
        }
    }

    private static void ValidateDiskHeadroom(
        RepresentativeProjectEntryEvidence evidence,
        List<string> reasons)
    {
        var disk = evidence.Resources.Disk;
        var profile = evidence.ExecutionProfile;
        try
        {
            var outputRequirement = checked(
                evidence.Dataset.EstimatedCandidateDatabaseBytes +
                profile.MaximumSessionSpillBytes);
            var minimumRequirement = Math.Max(
                outputRequirement,
                Math.Max(profile.MinimumLaunchDiskBytes, profile.MinimumRuntimeDiskBytes));
            if (disk.RequiredAvailableBytes < minimumRequirement ||
                disk.ObservedAvailableBytes < disk.RequiredAvailableBytes ||
                checked(disk.ObservedAvailableBytes - disk.RequiredAvailableBytes) !=
                    disk.RemainingHeadroomBytes)
            {
                AddReason(reasons, "disk_headroom_insufficient");
            }
        }
        catch (OverflowException)
        {
            AddReason(reasons, "disk_headroom_insufficient");
        }
    }

    private static void ValidateRollbackBaseline(
        RepresentativeEntrySafety safety,
        List<string> reasons)
    {
        var generationStateValid =
            safety.ActiveGenerationState == "missing" &&
            safety.QueryFreshness == "unavailable" ||
            safety.ActiveGenerationState == "valid_complete" &&
            safety.QueryFreshness == "fresh";
        if (!safety.ProtectedInputsUnchanged ||
            !safety.RollbackContractVerified ||
            !safety.ActiveStatePreservedOnFailure ||
            !generationStateValid)
        {
            AddReason(reasons, "rollback_baseline_invalid");
        }
    }

    private static void ValidateResourceOwnership(
        RepresentativeEntrySafety safety,
        List<string> reasons)
    {
        if (safety.ActiveWorkerCount != 0 || safety.ActiveParserCount != 0 ||
            safety.OwnedSourceHandleCount != 0 || safety.OwnedStagingEntryCount != 0)
        {
            AddReason(reasons, "outstanding_resources_detected");
        }
    }

    private static void ValidateAuthorization(
        RepresentativeEntryAuthorization authorization,
        DateTimeOffset evaluatedUtc,
        List<string> reasons)
    {
        if (authorization.Status == "expired")
        {
            AddReason(reasons, "stage_4_authorization_expired");
            return;
        }

        if (authorization.Status != "approved" ||
            !IsUuidV4(authorization.AuthorizationId) ||
            !authorization.LargeSourceReadAuthorized ||
            !authorization.FullBuildAuthorized ||
            !TryParseUtc(authorization.AuthorizedUtc, out var authorized) ||
            !TryParseUtc(authorization.ExpiresUtc, out var expires))
        {
            AddReason(reasons, "stage_4_authorization_missing");
            return;
        }

        var now = evaluatedUtc.ToUniversalTime();
        if (authorized > now || expires < authorized || now > expires)
        {
            AddReason(reasons, "stage_4_authorization_expired");
        }
    }

    private static void RunCheck(
        List<RepresentativeEntryCheck> checks,
        List<string> reasons,
        string name,
        string fallbackReason,
        Action<List<string>> validate)
    {
        var before = reasons.Count;
        try
        {
            validate(reasons);
        }
        catch (Exception exception) when (
            exception is InvalidDataException or OverflowException or ArgumentException)
        {
            AddReason(reasons, fallbackReason);
        }

        checks.Add(new RepresentativeEntryCheck(
            name,
            reasons.Count == before ? "pass" : "fail"));
    }

    private static RepresentativeProjectEntryResult InvalidResult(
        DateTimeOffset evaluatedUtc,
        string evidenceHash)
    {
        var checks = CheckNames
            .Select((name, index) => new RepresentativeEntryCheck(
                name,
                index == 0 ? "fail" : "not_evaluated"))
            .ToArray();
        return new RepresentativeProjectEntryResult(
            ReportSchema,
            ContractId,
            FormatUtc(evaluatedUtc),
            string.Empty,
            evidenceHash,
            BlockedDecision,
            Ready: false,
            new[] { "entry_evidence_invalid" },
            checks);
    }

    private static void WriteResult(
        RepresentativeProjectEntryPaths paths,
        string reportPath,
        RepresentativeProjectEntryResult result)
    {
        var parent = Path.GetDirectoryName(reportPath) ?? throw new InvalidDataException(
            "Representative result directory is missing.");
        Directory.CreateDirectory(parent);
        paths.AssertJsonPath(reportPath);
        var temporaryPath = paths.AssertTemporaryPath(Path.Combine(
            parent,
            "." + Path.GetFileName(reportPath) + "." + Guid.NewGuid().ToString("N") + ".tmp"));
        var json = JsonSerializer.SerializeToUtf8Bytes(result, ReportJsonOptions);
        try
        {
            using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 64 * 1024,
                FileOptions.WriteThrough))
            {
                stream.Write(json);
                stream.WriteByte((byte)'\n');
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, reportPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static void RejectDuplicateProperties(ReadOnlySpan<byte> json)
    {
        var reader = new Utf8JsonReader(json, new JsonReaderOptions
        {
            AllowTrailingCommas = false,
            CommentHandling = JsonCommentHandling.Disallow,
            MaxDepth = 32
        });
        var objectProperties = new Stack<HashSet<string>>();
        while (reader.Read())
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.StartObject:
                    objectProperties.Push(new HashSet<string>(StringComparer.Ordinal));
                    break;
                case JsonTokenType.PropertyName:
                    var name = reader.GetString() ?? throw new JsonException(
                        "JSON property name was null.");
                    if (objectProperties.Count == 0 || !objectProperties.Peek().Add(name))
                    {
                        throw new JsonException("JSON contains a duplicate property.");
                    }

                    break;
                case JsonTokenType.EndObject:
                    if (objectProperties.Count == 0)
                    {
                        throw new JsonException("JSON object stack underflowed.");
                    }

                    objectProperties.Pop();
                    break;
            }
        }

        if (objectProperties.Count != 0)
        {
            throw new JsonException("JSON object was incomplete.");
        }
    }

    private static DateTimeOffset ParseUtc(string value)
    {
        return TryParseUtc(value, out var result)
            ? result
            : throw new InvalidDataException("UTC timestamp is invalid.");
    }

    private static bool TryParseUtc(string? value, out DateTimeOffset result)
    {
        return DateTimeOffset.TryParseExact(
            value,
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out result);
    }

    private static string FormatUtc(DateTimeOffset value) =>
        value.ToUniversalTime().ToString(
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            CultureInfo.InvariantCulture);

    private static bool Equal(string left, string right) =>
        string.Equals(left, right, StringComparison.Ordinal);

    private static bool IsLowerHex(string? value, int length)
    {
        return value != null && value.Length == length && value.All(character =>
            character is >= '0' and <= '9' or >= 'a' and <= 'f');
    }

    private static bool IsUuidV4(string? value)
    {
        return value != null && value.Length == 36 && value == value.ToLowerInvariant() &&
            Guid.TryParseExact(value, "D", out var parsed) &&
            parsed.ToString("D") == value && value[14] == '4' &&
            value[19] is '8' or '9' or 'a' or 'b';
    }

    private static bool IsSymbol(string? value)
    {
        return value != null && value.Length is >= 1 and <= 128 &&
            value[0] is >= 'a' and <= 'z' &&
            value.All(character => character is >= 'a' and <= 'z' or
                >= '0' and <= '9' or '_');
    }

    private static bool IsVersion(string? value)
    {
        return value != null && value.Length is >= 1 and <= 128 &&
            IsAsciiAlphaNumeric(value[0]) &&
            value.All(character => IsAsciiAlphaNumeric(character) ||
                character is '.' or '_' or '+' or '-');
    }

    private static bool IsProfileId(string? value)
    {
        return value != null && value.Length is >= 1 and <= 128 &&
            (value[0] is >= 'a' and <= 'z' or >= '0' and <= '9') &&
            !value.Contains("..", StringComparison.Ordinal) &&
            !value.Contains("//", StringComparison.Ordinal) &&
            value.All(character => character is >= 'a' and <= 'z' or
                >= '0' and <= '9' or '.' or '_' or '/' or '-');
    }

    private static bool IsAsciiAlphaNumeric(char value) =>
        value is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9';

    private static string LowerHex(ReadOnlySpan<byte> value) =>
        Convert.ToHexString(value).ToLowerInvariant();

    private static void AddReason(List<string> reasons, string value)
    {
        if (!reasons.Contains(value, StringComparer.Ordinal))
        {
            reasons.Add(value);
        }
    }

    private static void Require(bool condition)
    {
        if (!condition)
        {
            throw new InvalidDataException("Representative entry evidence is invalid.");
        }
    }
}
