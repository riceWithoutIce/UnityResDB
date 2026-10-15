using System.Text;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ProductionExecutionProfileTarget(
    string ProfileId,
    int ProfileVersion,
    string ConfigurationSha256)
{
    public void Validate(ProductionExecutionProfileRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        if (!ProductionExecutionProfileProtocol.IsProfileId(ProfileId) ||
            ProfileVersion is < 1 or > ProductionExecutionProfileDocument.MaximumProfileVersion ||
            !IndexWorkerProtocol.IsLowerHex(ConfigurationSha256, 64))
        {
            throw new ProjectServiceContractException(
                "production_profile_activation_target_invalid",
                "Production profile activation target identity is invalid.");
        }

        var registered = registry.Resolve(ProfileId, ProfileVersion);
        if (!string.Equals(
                registered.ComputeConfigurationSha256(),
                ConfigurationSha256,
                StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "production_profile_activation_target_hash_mismatch",
                "Production profile activation target differs from the package registry.");
        }
    }

    public bool Matches(ProductionExecutionProfileSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return ProfileId == snapshot.ProfileId &&
            ProfileVersion == snapshot.ProfileVersion &&
            string.Equals(
                ConfigurationSha256,
                snapshot.ConfigurationSha256,
                StringComparison.Ordinal);
    }

    public static ProductionExecutionProfileTarget FromDocument(
        ProductionExecutionProfileDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        document.Validate();
        return new ProductionExecutionProfileTarget(
            document.ProfileId,
            document.ProfileVersion,
            document.ComputeConfigurationSha256());
    }
}

internal sealed record ProductionExecutionProfileIdentity(
    string ProfileId,
    int ProfileVersion,
    string ConfigurationSha256,
    long ActivationEpoch)
{
    public void Validate(ProductionExecutionProfileRegistry registry)
    {
        new ProductionExecutionProfileTarget(
                ProfileId,
                ProfileVersion,
                ConfigurationSha256)
            .Validate(registry);
        ExternalControlProtocol.RequireSafe(ActivationEpoch, "activation_epoch");
    }

    public bool Matches(ProductionExecutionProfileSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return ActivationEpoch == snapshot.ActivationEpoch &&
            ProfileId == snapshot.ProfileId &&
            ProfileVersion == snapshot.ProfileVersion &&
            string.Equals(
                ConfigurationSha256,
                snapshot.ConfigurationSha256,
                StringComparison.Ordinal);
    }

    public static ProductionExecutionProfileIdentity FromSnapshot(
        ProductionExecutionProfileSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        snapshot.Validate();
        return new ProductionExecutionProfileIdentity(
            snapshot.ProfileId,
            snapshot.ProfileVersion,
            snapshot.ConfigurationSha256,
            snapshot.ActivationEpoch);
    }
}

internal sealed record ProductionExecutionProfileActivationRequest(
    string Schema,
    string Authority,
    string CommandId,
    string ConfigHash,
    string CreatedUtc,
    ProductionExecutionProfileIdentity ExpectedActive,
    string InstanceId,
    string PackageVersion,
    string ProjectId,
    ProductionExecutionProfileTarget Target)
{
    public const string ExpectedSchema =
        "resdb-production-execution-profile-activation-request-v1";

    public void Validate(
        ExternalProjectConfiguration configuration,
        ProductionExecutionProfileRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(ExpectedActive);
        ArgumentNullException.ThrowIfNull(Target);
        if (Schema != ExpectedSchema ||
            Authority != ExternalControlProtocol.CommandAuthority ||
            PackageVersion != ExternalControlProtocol.PackageVersion)
        {
            throw new ProjectServiceContractException(
                "production_profile_activation_request_invalid",
                "Production profile activation request authority or schema is invalid.");
        }

        ExternalControlProtocol.RequireUuidV4(CommandId, "command_id");
        ExternalControlProtocol.RequireSha256(ConfigHash, "config_hash");
        ExternalControlProtocol.RequireUtc(CreatedUtc, "created_utc");
        ExternalControlProtocol.RequireSha256(InstanceId, "instance_id");
        ExternalControlProtocol.RequireUuidV4(ProjectId, "project_id");
        ExpectedActive.Validate(registry);
        Target.Validate(registry);
        if (ProjectId != configuration.ProjectId ||
            InstanceId != configuration.InstanceId ||
            ConfigHash != configuration.ConfigurationHash ||
            PackageVersion != configuration.PackageVersion)
        {
            throw new ProjectServiceContractException(
                "production_profile_activation_project_mismatch",
                "Production profile activation request does not match the project configuration.");
        }
    }
}

internal sealed record ProductionExecutionProfileActivationAck(
    string Schema,
    ProductionExecutionProfileIdentity Active,
    string CommandId,
    string CompletedUtc,
    string ConfigHash,
    string Disposition,
    string ErrorCode,
    string ErrorMessage,
    string InstanceId,
    string PackageVersion,
    string ProjectId,
    ProductionExecutionProfileTarget Target)
{
    public const string ExpectedSchema =
        "resdb-production-execution-profile-activation-ack-v1";

    public void Validate(
        ExternalProjectConfiguration configuration,
        ProductionExecutionProfileRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(Active);
        ArgumentNullException.ThrowIfNull(Target);
        ExternalControlProtocol.RequireCanonicalText(
            ErrorCode,
            "error_code",
            128,
            allowEmpty: true);
        ExternalControlProtocol.RequireCanonicalText(
            ErrorMessage,
            "error_message",
            4096,
            allowEmpty: true);
        if (Schema != ExpectedSchema ||
            PackageVersion != ExternalControlProtocol.PackageVersion ||
            Disposition is not ("activated" or "unchanged" or "rejected") ||
            ((Disposition == "rejected") != (ErrorCode.Length != 0)) ||
            (ErrorCode.Length == 0) != (ErrorMessage.Length == 0))
        {
            throw new ProjectServiceContractException(
                "production_profile_activation_ack_invalid",
                "Production profile activation acknowledgement is inconsistent.");
        }

        ExternalControlProtocol.RequireUuidV4(CommandId, "command_id");
        ExternalControlProtocol.RequireUtc(CompletedUtc, "completed_utc");
        ExternalControlProtocol.RequireSha256(ConfigHash, "config_hash");
        ExternalControlProtocol.RequireSha256(InstanceId, "instance_id");
        ExternalControlProtocol.RequireUuidV4(ProjectId, "project_id");
        Active.Validate(registry);
        Target.Validate(registry);
        if (Disposition is "activated" or "unchanged" && !Target.Matches(
                new ProductionExecutionProfileSnapshot(
                    Active.ProfileId,
                    Active.ProfileVersion,
                    Active.ConfigurationSha256,
                    Active.ActivationEpoch,
                    registry.Resolve(Active.ProfileId, Active.ProfileVersion).Limits,
                    registry.Resolve(Active.ProfileId, Active.ProfileVersion).MemoryPolicy)))
        {
            throw new ProjectServiceContractException(
                "production_profile_activation_ack_invalid",
                "Successful activation acknowledgement does not identify its target.");
        }

        if (ProjectId != configuration.ProjectId ||
            InstanceId != configuration.InstanceId ||
            ConfigHash != configuration.ConfigurationHash ||
            PackageVersion != configuration.PackageVersion)
        {
            throw new ProjectServiceContractException(
                "production_profile_activation_ack_project_mismatch",
                "Production profile activation acknowledgement does not match the project.");
        }
    }
}

internal sealed class ProductionExecutionProfileActivationChannel
{
    private readonly ExternalControlStore controlStore;
    private readonly ProductionExecutionProfileRegistry registry;

    public ProductionExecutionProfileActivationChannel(
        ExternalControlStore controlStore,
        ProductionExecutionProfileRegistry? registry = null)
    {
        this.controlStore = controlStore ?? throw new ArgumentNullException(nameof(controlStore));
        this.registry = registry ?? ProductionExecutionProfileRegistry.Package;
    }

    public ProductionExecutionProfileActivationRequest? Peek(
        ExternalProjectConfiguration configuration)
    {
        var paths = controlStore.Paths;
        if (File.Exists(paths.ProfileActivationClaimPath))
        {
            var claim = ReadRequest(
                paths.ProfileActivationClaimPath,
                "production profile activation claim",
                configuration);
            var ack = ReadAck(configuration);
            if (ack != null &&
                ack.CommandId == claim.CommandId &&
                ack.Target == claim.Target)
            {
                DeleteClaim();
            }
            else
            {
                return claim;
            }
        }

        return File.Exists(paths.ProfileActivationRequestPath)
            ? ReadRequest(
                paths.ProfileActivationRequestPath,
                "production profile activation request",
                configuration)
            : null;
    }

    public ProductionExecutionProfileActivationRequest? TryClaim(
        ExternalProjectConfiguration configuration)
    {
        var existing = Peek(configuration);
        if (existing == null)
        {
            return null;
        }

        var paths = controlStore.Paths;
        if (File.Exists(paths.ProfileActivationClaimPath))
        {
            return existing;
        }

        var claimsRoot = paths.RequireOwned(paths.ClaimsRoot, "external claims root");
        Directory.CreateDirectory(claimsRoot);
        paths.RequireOwned(claimsRoot, "external claims root");
        try
        {
            File.Move(paths.ProfileActivationRequestPath, paths.ProfileActivationClaimPath);
        }
        catch (IOException) when (File.Exists(paths.ProfileActivationClaimPath))
        {
            return ReadRequest(
                paths.ProfileActivationClaimPath,
                "production profile activation claim",
                configuration);
        }
        catch (FileNotFoundException)
        {
            return null;
        }

        return ReadRequest(
            paths.ProfileActivationClaimPath,
            "production profile activation claim",
            configuration);
    }

    public void CompleteClaim(
        ProductionExecutionProfileActivationRequest request,
        ProductionExecutionProfileActivationAck ack,
        ExternalProjectConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(ack);
        request.Validate(configuration, registry);
        ack.Validate(configuration, registry);
        var paths = controlStore.Paths;
        if (!File.Exists(paths.ProfileActivationClaimPath))
        {
            throw new ProjectServiceContractException(
                "production_profile_activation_claim_missing",
                "Production profile activation claim disappeared before acknowledgement.");
        }

        var persisted = ReadRequest(
            paths.ProfileActivationClaimPath,
            "production profile activation claim",
            configuration);
        if (persisted != request ||
            ack.CommandId != request.CommandId ||
            ack.Target != request.Target)
        {
            throw new ProjectServiceContractException(
                "production_profile_activation_claim_drift",
                "Production profile activation claim identity changed.");
        }

        ExternalControlProtocol.WriteCanonical(
            paths,
            paths.ProfileActivationAckPath,
            ack,
            replace: true);
        DeleteClaim();
    }

    public ProductionExecutionProfileActivationAck? ReadAck(
        ExternalProjectConfiguration configuration)
    {
        var paths = controlStore.Paths;
        if (!File.Exists(paths.ProfileActivationAckPath))
        {
            return null;
        }

        return ExternalControlProtocol.ReadCanonical<ProductionExecutionProfileActivationAck>(
            paths,
            paths.ProfileActivationAckPath,
            "production profile activation acknowledgement",
            value => value.Validate(configuration, registry));
    }

    private ProductionExecutionProfileActivationRequest ReadRequest(
        string path,
        string description,
        ExternalProjectConfiguration configuration)
    {
        return ExternalControlProtocol.ReadCanonical<ProductionExecutionProfileActivationRequest>(
            controlStore.Paths,
            path,
            description,
            value => value.Validate(configuration, registry));
    }

    private void DeleteClaim()
    {
        var path = controlStore.Paths.RequireOwned(
            controlStore.Paths.ProfileActivationClaimPath,
            "production profile activation claim");
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}

internal sealed class ProductionExecutionProfileActivationProcessor
{
    private readonly ProductionExecutionProfileActivationChannel channel;
    private readonly ProductionExecutionProfileStore profileStore;
    private readonly ExternalProjectConfiguration configuration;
    private readonly ProductionExecutionProfileRegistry registry;
    private readonly IExternalControlClock clock;

    public ProductionExecutionProfileActivationProcessor(
        ProductionExecutionProfileActivationChannel channel,
        ProductionExecutionProfileStore profileStore,
        ExternalProjectConfiguration configuration,
        IExternalControlClock clock,
        ProductionExecutionProfileRegistry? registry = null)
    {
        this.channel = channel ?? throw new ArgumentNullException(nameof(channel));
        this.profileStore = profileStore ?? throw new ArgumentNullException(nameof(profileStore));
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        this.registry = registry ?? ProductionExecutionProfileRegistry.Package;
    }

    public bool HasPendingRequest()
    {
        return channel.Peek(configuration) != null;
    }

    public ProductionExecutionProfileActivationAck? Process(
        ProjectServiceSnapshot serviceSnapshot)
    {
        ArgumentNullException.ThrowIfNull(serviceSnapshot);
        var request = channel.TryClaim(configuration);
        if (request == null)
        {
            return null;
        }

        var current = profileStore.ObserveActive();
        if (IsRecoveredActivation(request, current))
        {
            return Complete(request, current, "activated");
        }

        if (!request.ExpectedActive.Matches(current))
        {
            return Complete(
                request,
                current,
                "rejected",
                "production_profile_activation_state_changed",
                "The active production profile changed after the request was created.");
        }

        try
        {
            var result = profileStore.Activate(
                serviceSnapshot,
                request.Target.ProfileId,
                request.Target.ProfileVersion,
                current);
            return Complete(request, result.Snapshot, result.Disposition);
        }
        catch (ProjectServiceContractException exception)
        {
            var preserved = profileStore.ObserveActive();
            if (preserved != current)
            {
                throw new ProjectServiceContractException(
                    "production_profile_activation_rollback_drift",
                    "Rejected production profile activation changed the active tuple.",
                    exception);
            }

            return Complete(
                request,
                preserved,
                "rejected",
                exception.Code,
                BoundErrorMessage(exception.Message));
        }
    }

    private ProductionExecutionProfileActivationAck Complete(
        ProductionExecutionProfileActivationRequest request,
        ProductionExecutionProfileSnapshot active,
        string disposition,
        string errorCode = "",
        string errorMessage = "")
    {
        var ack = new ProductionExecutionProfileActivationAck(
            ProductionExecutionProfileActivationAck.ExpectedSchema,
            ProductionExecutionProfileIdentity.FromSnapshot(active),
            request.CommandId,
            ExternalControlProtocol.FormatUtc(clock.UtcNow),
            configuration.ConfigurationHash,
            disposition,
            errorCode,
            errorMessage,
            configuration.InstanceId,
            configuration.PackageVersion,
            configuration.ProjectId,
            request.Target);
        ack.Validate(configuration, registry);
        channel.CompleteClaim(request, ack, configuration);
        return ack;
    }

    private static bool IsRecoveredActivation(
        ProductionExecutionProfileActivationRequest request,
        ProductionExecutionProfileSnapshot current)
    {
        return request.ExpectedActive.ActivationEpoch <
                ProductionExecutionProfileDocument.MaximumSafeInteger &&
            request.Target.Matches(current) &&
            current.ActivationEpoch == request.ExpectedActive.ActivationEpoch + 1;
    }

    private static string BoundErrorMessage(string message)
    {
        var normalized = message.ReplaceLineEndings(" ").Normalize(NormalizationForm.FormC);
        return normalized.Length <= 4096 ? normalized : normalized[..4096];
    }
}
