using System.Text;
using YamlProvider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal sealed record IndexWorkerParallelSettingsApplyReceipt(
    bool Accepted,
    long ActiveEpochAfter,
    long ActiveEpochBefore,
    string AppliedUtc,
    string CandidateConfigurationHash,
    bool Changed,
    string Decision,
    string ErrorCode,
    string ErrorMessage)
{
    public void Validate()
    {
        if (Decision is not ("promoted" or "unchanged" or "rejected"))
        {
            throw Invalid("Parallel settings apply decision is unsupported.");
        }

        ExternalControlProtocol.RequireSafe(ActiveEpochBefore, "last_apply.active_epoch_before");
        ExternalControlProtocol.RequireSafe(ActiveEpochAfter, "last_apply.active_epoch_after");
        ExternalControlProtocol.RequireUtc(AppliedUtc, "last_apply.applied_utc");
        ExternalControlProtocol.RequireCanonicalText(
            ErrorCode,
            "last_apply.error_code",
            128,
            allowEmpty: true);
        ExternalControlProtocol.RequireCanonicalText(
            ErrorMessage,
            "last_apply.error_message",
            4096,
            allowEmpty: true);
        if (CandidateConfigurationHash.Length != 0)
        {
            ExternalControlProtocol.RequireSha256(
                CandidateConfigurationHash,
                "last_apply.candidate_configuration_hash");
        }

        var promoted = Decision == "promoted";
        var rejected = Decision == "rejected";
        if (Accepted == rejected || Changed != promoted ||
            ActiveEpochAfter != checked(ActiveEpochBefore + (Changed ? 1L : 0L)) ||
            (Accepted && CandidateConfigurationHash.Length == 0) ||
            (Accepted && (ErrorCode.Length != 0 || ErrorMessage.Length != 0)) ||
            (!Accepted && (CandidateConfigurationHash.Length != 0 ||
                ErrorCode != "parallel_profile_invalid" || ErrorMessage.Length == 0)))
        {
            throw Invalid("Parallel settings apply receipt fields are inconsistent.");
        }
    }

    private static IndexWorkerContractException Invalid(string message)
    {
        return new IndexWorkerContractException(
            "index_worker_attempt_settings_invalid",
            message);
    }
}

internal sealed record IndexWorkerParallelSettingsDocument(
    string ConfigurationHash,
    long DeadlineMilliseconds,
    IndexWorkerParallelSettingsApplyReceipt LastApply,
    string Mode,
    long ParallelActivationThresholdBytes,
    long ProfileEpoch,
    string ProjectId,
    string SettingsSchema,
    string Source,
    long TargetRangeBytes)
{
    public static IndexWorkerParallelSettingsDocument CreateDefault(string projectId)
    {
        var hash = IndexWorkerAttemptSettingsHandoff.ComputeSettingsConfigurationHash(
            projectId,
            IndexWorkerAttemptSettingsHandoff.AutomaticMode,
            IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes,
            IndexWorkerAttemptSettingsHandoff.PreviewTargetRangeBytes,
            IndexWorkerAttemptSettingsHandoff.PreviewDeadlineMilliseconds);
        return new IndexWorkerParallelSettingsDocument(
            ConfigurationHash: hash,
            DeadlineMilliseconds:
                IndexWorkerAttemptSettingsHandoff.PreviewDeadlineMilliseconds,
            LastApply: new IndexWorkerParallelSettingsApplyReceipt(
                Accepted: true,
                ActiveEpochAfter: 0,
                ActiveEpochBefore: 0,
                AppliedUtc: "1970-01-01T00:00:00Z",
                CandidateConfigurationHash: hash,
                Changed: false,
                Decision: "unchanged",
                ErrorCode: string.Empty,
                ErrorMessage: string.Empty),
            Mode: IndexWorkerAttemptSettingsHandoff.AutomaticMode,
            ParallelActivationThresholdBytes:
                IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes,
            ProfileEpoch: 0,
            ProjectId: projectId,
            SettingsSchema: IndexWorkerAttemptSettingsHandoff.ExpectedSettingsSchema,
            Source: IndexWorkerAttemptSettingsHandoff.ReviewedDefaultSource,
            TargetRangeBytes: IndexWorkerAttemptSettingsHandoff.PreviewTargetRangeBytes);
    }

    public void Validate(string expectedProjectId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedProjectId);
        ArgumentNullException.ThrowIfNull(LastApply);
        if (!string.Equals(
                SettingsSchema,
                IndexWorkerAttemptSettingsHandoff.ExpectedSettingsSchema,
                StringComparison.Ordinal) ||
            !string.Equals(ProjectId, expectedProjectId, StringComparison.Ordinal))
        {
            throw new IndexWorkerContractException(
                "index_worker_attempt_settings_invalid",
                "Parallel settings schema or project identity is unsupported.");
        }

        LastApply.Validate();
        var profile = IndexWorkerPreviewProfileComposer.Compose(this);
        if (LastApply.ActiveEpochAfter != ProfileEpoch ||
            (LastApply.Accepted && !string.Equals(
                LastApply.CandidateConfigurationHash,
                ConfigurationHash,
                StringComparison.Ordinal)))
        {
            throw new IndexWorkerContractException(
                "index_worker_attempt_settings_invalid",
                "Parallel settings epoch or apply receipt is inconsistent.");
        }

        profile.Validate();
    }
}

internal static class IndexWorkerPreviewProfileComposer
{
    private const long Mebibyte = IndexWorkerAttemptSettingsHandoff.BytesPerMebibyte;
    private const long BoundarySearchBytes = 4L * Mebibyte;
    private const long SmallTailBytes = 16L * Mebibyte;
    private const long MaximumProcessWorkingSetBytes = 16L * 1024 * Mebibyte;
    private const long MaximumSessionSpillBytes = 1024L * Mebibyte;
    private const long WorkerBatchTargetBytes = 256L * 1024;
    private const int WorkerBatchItemLimit = 4096;
    private const long PerLaneMemoryReservationBytes = 128L * Mebibyte;
    private const long SharedOwnerMemoryReservationBytes = 256L * Mebibyte;

    public static IndexWorkerAttemptSettingsHandoff Compose(
        IndexWorkerParallelSettingsDocument settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var profile = new YamlProvider.DocumentRangeV4ProfileCandidate(
            YamlProvider.DocumentRangeV4ProfileCodec.ProfileSchema,
            YamlProvider.DocumentRangeV4ProfileCodec.ContractIdentity,
            IndexWorkerAttemptSettingsHandoff.PreviewBaseProfileId,
            IndexWorkerAttemptSettingsHandoff.PreviewBaseProfileVersion,
            Enabled: true,
            settings.TargetRangeBytes,
            BoundarySearchBeforeBytes: BoundarySearchBytes,
            BoundarySearchAfterBytes: BoundarySearchBytes,
            SmallTailBytes,
            MaximumMergedRangeBytes: checked(settings.TargetRangeBytes + SmallTailBytes),
            settings.DeadlineMilliseconds,
            MaximumProcessWorkingSetBytes,
            MaximumSessionSpillBytes,
            WorkerBatchTargetBytes,
            WorkerBatchItemLimit,
            PerLaneMemoryReservationBytes,
            CoordinatorMemoryReservationBytes: SharedOwnerMemoryReservationBytes,
            IntegrityMemoryReservationBytes: SharedOwnerMemoryReservationBytes,
            ReductionMemoryReservationBytes: SharedOwnerMemoryReservationBytes,
            new[]
            {
                new YamlProvider.DocumentRangeV4ProviderProfile(
                    YamlProvider.DocumentRangeV4ProviderKinds.Scene,
                    Enabled: true,
                    settings.ParallelActivationThresholdBytes)
            });
        var handoff = IndexWorkerAttemptSettingsHandoff.Create(
            settings.ProjectId,
            settings.Source,
            settings.Mode,
            settings.ParallelActivationThresholdBytes,
            settings.TargetRangeBytes,
            settings.DeadlineMilliseconds,
            settings.ProfileEpoch,
            profile);
        if (!string.Equals(
                handoff.SettingsConfigurationHash,
                settings.ConfigurationHash,
                StringComparison.Ordinal))
        {
            throw new IndexWorkerContractException(
                "index_worker_attempt_settings_invalid",
                "Parallel settings configuration hash does not match its effective values.");
        }

        return handoff;
    }
}

internal sealed class IndexWorkerAttemptSettingsStore
{
    private readonly ExternalControlPaths paths;

    public IndexWorkerAttemptSettingsStore(
        ProjectServicePaths projectPaths,
        string? controlRootOverride = null)
    {
        paths = new ExternalControlPaths(projectPaths, controlRootOverride);
    }

    public string SettingsPath => paths.ParallelSettingsPath;

    public IndexWorkerAttemptSettingsHandoff LoadOrDefault(string projectId)
    {
        ExternalControlProtocol.RequireUuidV4(projectId, "parallel_settings.project_id");
        if (!File.Exists(SettingsPath))
        {
            return IndexWorkerPreviewProfileComposer.Compose(
                IndexWorkerParallelSettingsDocument.CreateDefault(projectId));
        }

        try
        {
            var settings = ExternalControlProtocol.ReadCanonical<IndexWorkerParallelSettingsDocument>(
                paths,
                SettingsPath,
                "parallel settings",
                value => value.Validate(projectId));
            return IndexWorkerPreviewProfileComposer.Compose(settings);
        }
        catch (IndexWorkerContractException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
            ProjectServiceContractException or DecoderFallbackException or
            OverflowException)
        {
            throw new IndexWorkerContractException(
                "index_worker_attempt_settings_invalid",
                "Parallel settings could not be pinned for the Index Worker request.",
                exception);
        }
    }
}
