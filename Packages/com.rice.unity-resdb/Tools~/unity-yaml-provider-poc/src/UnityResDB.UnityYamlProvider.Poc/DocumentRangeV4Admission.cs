namespace Rice.UnityResDB.UnityYamlProvider;

internal static class DocumentRangeV4ProviderKinds
{
    public const string Scene = "unity_yaml_scene";
    public const string Prefab = "unity_yaml_prefab";
    public const string Material = "unity_yaml_material";
    public const string Asset = "unity_yaml_asset";
    public const string Animation = "unity_yaml_animation";
    public const string Controller = "unity_yaml_controller";
    public const string Code = "identity_code";
    public const string Shader = "identity_shader";
    public const string OpaqueBinary = "opaque_binary";
    public const string Unknown = "unknown";
    public const string RouteMismatch = "route_mismatch";
}

internal static class DocumentRangeV4CapabilityStates
{
    public const string Candidate = "candidate";
    public const string ReservedDisabled = "reserved_disabled";
    public const string Disabled = "disabled";
    public const string Unsupported = "unsupported";
}

internal sealed record DocumentRangeV4ProviderCapability(
    string ProviderKind,
    string RouteKey,
    string CapabilityState,
    SourceProviderKind RequiredSourceProvider,
    AssetNodeKind RequiredNodeKind,
    bool RequiredReadsSourceContent)
{
    public bool MayAdmit => string.Equals(
        CapabilityState,
        DocumentRangeV4CapabilityStates.Candidate,
        StringComparison.Ordinal);

    public bool Matches(ProviderRoute route)
    {
        return route.SourceProvider == RequiredSourceProvider &&
            route.NodeKind == RequiredNodeKind &&
            route.ReadsSourceContent == RequiredReadsSourceContent;
    }
}

internal static class DocumentRangeV4ProviderCapabilityRegistry
{
    public const string RegistryVersion =
        "unity-yaml-document-range-provider-capabilities-v1";

    private static readonly HashSet<string> KnownBinaryExtensions = new(
        new[] { ".fbx", ".png", ".wav" },
        StringComparer.OrdinalIgnoreCase);

    private static readonly IReadOnlyDictionary<string, DocumentRangeV4ProviderCapability>
        ByExtension = new Dictionary<string, DocumentRangeV4ProviderCapability>(
            StringComparer.Ordinal)
        {
            [".unity"] = Structured(
                DocumentRangeV4ProviderKinds.Scene,
                ".unity",
                DocumentRangeV4CapabilityStates.Candidate),
            [".prefab"] = Structured(
                DocumentRangeV4ProviderKinds.Prefab,
                ".prefab",
                DocumentRangeV4CapabilityStates.ReservedDisabled),
            [".mat"] = Structured(
                DocumentRangeV4ProviderKinds.Material,
                ".mat",
                DocumentRangeV4CapabilityStates.Disabled),
            [".asset"] = Structured(
                DocumentRangeV4ProviderKinds.Asset,
                ".asset",
                DocumentRangeV4CapabilityStates.Disabled),
            [".anim"] = Structured(
                DocumentRangeV4ProviderKinds.Animation,
                ".anim",
                DocumentRangeV4CapabilityStates.Disabled),
            [".controller"] = Structured(
                DocumentRangeV4ProviderKinds.Controller,
                ".controller",
                DocumentRangeV4CapabilityStates.Disabled),
            [".cs"] = IdentityOnly(DocumentRangeV4ProviderKinds.Code, ".cs"),
            [".shader"] = IdentityOnly(DocumentRangeV4ProviderKinds.Shader, ".shader")
        };

    private static readonly DocumentRangeV4ProviderCapability Binary = new(
        DocumentRangeV4ProviderKinds.OpaqueBinary,
        "<binary>",
        DocumentRangeV4CapabilityStates.Unsupported,
        SourceProviderKind.None,
        AssetNodeKind.Opaque,
        RequiredReadsSourceContent: false);

    private static readonly DocumentRangeV4ProviderCapability Unknown = new(
        DocumentRangeV4ProviderKinds.Unknown,
        "<unknown>",
        DocumentRangeV4CapabilityStates.Unsupported,
        SourceProviderKind.None,
        AssetNodeKind.Opaque,
        RequiredReadsSourceContent: false);

    private static readonly DocumentRangeV4ProviderCapability Mismatch = new(
        DocumentRangeV4ProviderKinds.RouteMismatch,
        "<route-mismatch>",
        DocumentRangeV4CapabilityStates.Unsupported,
        SourceProviderKind.None,
        AssetNodeKind.Opaque,
        RequiredReadsSourceContent: false);

    public static IReadOnlyList<DocumentRangeV4ProviderCapability> InitialMatrix { get; } =
        Array.AsReadOnly(ByExtension.Values
            .Concat(new[] { Binary, Unknown })
            .OrderBy(value => value.ProviderKind, StringComparer.Ordinal)
            .ToArray());

    public static DocumentRangeV4ProviderCapability Resolve(ProviderRoute route)
    {
        ArgumentNullException.ThrowIfNull(route);
        if (ByExtension.TryGetValue(route.Extension, out var capability))
        {
            return capability.Matches(route) ? capability : Mismatch;
        }

        if (route.SourceProvider == SourceProviderKind.None &&
            route.NodeKind == AssetNodeKind.Opaque &&
            !route.ReadsSourceContent)
        {
            return KnownBinaryExtensions.Contains(route.Extension) ? Binary : Unknown;
        }

        return Mismatch;
    }

    private static DocumentRangeV4ProviderCapability Structured(
        string providerKind,
        string extension,
        string capabilityState)
    {
        return new DocumentRangeV4ProviderCapability(
            providerKind,
            extension,
            capabilityState,
            SourceProviderKind.UnityYaml,
            AssetNodeKind.Structured,
            RequiredReadsSourceContent: true);
    }

    private static DocumentRangeV4ProviderCapability IdentityOnly(
        string providerKind,
        string extension)
    {
        return new DocumentRangeV4ProviderCapability(
            providerKind,
            extension,
            DocumentRangeV4CapabilityStates.Unsupported,
            SourceProviderKind.IdentityOnly,
            AssetNodeKind.CodeTarget,
            RequiredReadsSourceContent: false);
    }
}

internal static class DocumentRangeV4AdmissionReasons
{
    public const string ParallelAdmitted = "parallel_admitted";
    public const string ProviderCapabilityDenied = "provider_capability_denied";
    public const string ProfileInactive = "parallel_profile_inactive";
    public const string ProfileDisabled = "parallel_profile_disabled";
    public const string ProviderProfileMissing = "parallel_provider_profile_missing";
    public const string ProviderProfileDisabled = "parallel_provider_profile_disabled";
    public const string IdentityNotAdmitted = "source_meta_identity_not_admitted";
    public const string BelowActivationThreshold = "source_below_activation_threshold";
    public const string ClassificationRejected = "source_classification_rejected";
}

internal static class DocumentRangeV4PrefixReasons
{
    public const string StructuredUnityYaml = "structured_unity_yaml_prefix";
    public const string Empty = "prefix_empty";
    public const string ProbeLimitExceeded = "prefix_probe_limit_exceeded";
    public const string YamlDirectiveRequired = "unity_yaml_directive_required";
    public const string UnityTagDirectiveRequired = "unity_tag_directive_required";
    public const string UnityEnvelopeRequired = "unity_document_envelope_required";
}

internal sealed record DocumentRangeV4PrefixClassification(
    bool IsStructuredUnityYaml,
    string ReasonCode,
    int ExaminedBytes,
    long? FirstDocumentStartByteOffset);

internal static class DocumentRangeV4UnityYamlPrefixClassifier
{
    public const int MaximumPrefixProbeBytes = 4 * 1024;

    private static readonly byte[] Utf8Bom = new byte[] { 0xef, 0xbb, 0xbf };

    private static ReadOnlySpan<byte> YamlDirective => "%YAML 1.1"u8;

    private static ReadOnlySpan<byte> UnityTagDirective =>
        "%TAG !u! tag:unity3d.com,2011:"u8;

    public static DocumentRangeV4PrefixClassification Classify(
        ReadOnlyMemory<byte> prefixProbe)
    {
        var source = prefixProbe.Span;
        if (source.Length == 0)
        {
            return Rejected(DocumentRangeV4PrefixReasons.Empty, examinedBytes: 0);
        }
        if (source.Length > MaximumPrefixProbeBytes)
        {
            return Rejected(
                DocumentRangeV4PrefixReasons.ProbeLimitExceeded,
                examinedBytes: 0);
        }

        var offset = source.StartsWith(Utf8Bom) ? Utf8Bom.Length : 0;
        if (!TryReadLine(source, ref offset, out var yamlDirective) ||
            !yamlDirective.SequenceEqual(YamlDirective))
        {
            return Rejected(
                DocumentRangeV4PrefixReasons.YamlDirectiveRequired,
                offset);
        }
        if (!TryReadLine(source, ref offset, out var tagDirective) ||
            !tagDirective.SequenceEqual(UnityTagDirective))
        {
            return Rejected(
                DocumentRangeV4PrefixReasons.UnityTagDirectiveRequired,
                offset);
        }
        var firstDocumentStartByteOffset = offset;
        if (!TryReadLine(source, ref offset, out var envelope) ||
            envelope.Length > UnityYamlV2HeaderGrammar.MaximumHeaderBytes ||
            !UnityYamlV2HeaderGrammar.TryParse(
                envelope,
                out _,
                out _,
                out _))
        {
            return Rejected(
                DocumentRangeV4PrefixReasons.UnityEnvelopeRequired,
                offset);
        }

        return new DocumentRangeV4PrefixClassification(
            true,
            DocumentRangeV4PrefixReasons.StructuredUnityYaml,
            offset,
            firstDocumentStartByteOffset);
    }

    private static DocumentRangeV4PrefixClassification Rejected(
        string reasonCode,
        int examinedBytes)
    {
        return new DocumentRangeV4PrefixClassification(
            false,
            reasonCode,
            examinedBytes,
            FirstDocumentStartByteOffset: null);
    }

    private static bool TryReadLine(
        ReadOnlySpan<byte> source,
        ref int offset,
        out ReadOnlySpan<byte> line)
    {
        if (offset >= source.Length)
        {
            line = default;
            return false;
        }

        var remaining = source[offset..];
        var newline = remaining.IndexOf((byte)'\n');
        if (newline < 0)
        {
            line = remaining;
            offset = source.Length;
        }
        else
        {
            line = remaining[..newline];
            offset = checked(offset + newline + 1);
        }
        if (line.EndsWith("\r"u8))
        {
            line = line[..^1];
        }
        return line.Length != 0;
    }
}

internal sealed record DocumentRangeV4SourceMetaIdentityAdmission(
    bool SourceIdentitySucceeded,
    bool MetaIdentitySucceeded,
    bool PairIdentitySucceeded,
    long? StableSourceLength)
{
    public bool IsAdmitted =>
        SourceIdentitySucceeded &&
        MetaIdentitySucceeded &&
        PairIdentitySucceeded &&
        StableSourceLength is >= 0;
}

internal sealed record DocumentRangeV4AdmissionTicket(
    string ContractIdentity,
    string CapabilityRegistryVersion,
    string ProviderKind,
    string ConfigurationHash,
    long ProfileEpoch,
    long StableSourceLength,
    long ActivationThresholdBytes,
    long FirstDocumentStartByteOffset,
    string FailureDisposition)
{
    public const string FailClosedDisposition =
        "fail_closed_without_parser_fallback";
}

internal sealed record DocumentRangeV4AdmissionReceipt(
    string Decision,
    string ReasonCode,
    string ProviderKind,
    string CapabilityState,
    string OrdinarySourceProvider,
    string OrdinaryNodeKind,
    bool OrdinaryRouteSelected,
    bool ParallelAttemptAdmitted,
    bool ParserFallbackAllowed,
    long? StableSourceLength,
    bool SourceIdentitySucceeded,
    bool MetaIdentitySucceeded,
    bool PairIdentitySucceeded,
    long? ActivationThresholdBytes,
    int PrefixBytesExamined,
    string? PrefixClassificationReasonCode,
    string? ConfigurationHash,
    long? ProfileEpoch,
    int ParserStartCount,
    int SourceAttemptCount,
    int FallbackCount);

internal sealed record DocumentRangeV4AdmissionResult(
    DocumentRangeV4AdmissionReceipt Receipt,
    DocumentRangeV4AdmissionTicket? Ticket);

internal static class DocumentRangeV4AdmissionFilter
{
    public const string ParallelDecision = "parallel_admitted";
    public const string OrdinaryDecision = "ordinary_provider_route";

    public static DocumentRangeV4AdmissionResult Evaluate(
        string logicalPath,
        DocumentRangeV4ActiveProfile? activeProfile,
        DocumentRangeV4SourceMetaIdentityAdmission identityAdmission,
        ReadOnlyMemory<byte> prefixProbe)
    {
        ArgumentNullException.ThrowIfNull(identityAdmission);
        var ordinaryRoute = UnityYamlExtensionRegistry.Select(logicalPath);
        var capability = DocumentRangeV4ProviderCapabilityRegistry.Resolve(ordinaryRoute);
        if (!capability.MayAdmit)
        {
            return Ordinary(
                ordinaryRoute,
                capability,
                DocumentRangeV4AdmissionReasons.ProviderCapabilityDenied,
                identityAdmission,
                activeProfile,
                providerProfile: null,
                prefixClassification: null);
        }
        if (activeProfile == null)
        {
            return Ordinary(
                ordinaryRoute,
                capability,
                DocumentRangeV4AdmissionReasons.ProfileInactive,
                identityAdmission,
                activeProfile,
                providerProfile: null,
                prefixClassification: null);
        }
        if (!activeProfile.Profile.Enabled)
        {
            return Ordinary(
                ordinaryRoute,
                capability,
                DocumentRangeV4AdmissionReasons.ProfileDisabled,
                identityAdmission,
                activeProfile,
                providerProfile: null,
                prefixClassification: null);
        }

        var providerProfile = activeProfile.Profile.ProviderProfiles.FirstOrDefault(value =>
            string.Equals(
                value.ProviderKind,
                capability.ProviderKind,
                StringComparison.Ordinal));
        if (providerProfile == null)
        {
            return Ordinary(
                ordinaryRoute,
                capability,
                DocumentRangeV4AdmissionReasons.ProviderProfileMissing,
                identityAdmission,
                activeProfile,
                providerProfile: null,
                prefixClassification: null);
        }
        if (!providerProfile.Enabled)
        {
            return Ordinary(
                ordinaryRoute,
                capability,
                DocumentRangeV4AdmissionReasons.ProviderProfileDisabled,
                identityAdmission,
                activeProfile,
                providerProfile,
                prefixClassification: null);
        }
        if (!identityAdmission.IsAdmitted)
        {
            return Ordinary(
                ordinaryRoute,
                capability,
                DocumentRangeV4AdmissionReasons.IdentityNotAdmitted,
                identityAdmission,
                activeProfile,
                providerProfile,
                prefixClassification: null);
        }

        var sourceLength = identityAdmission.StableSourceLength!.Value;
        if (sourceLength < providerProfile.ParallelActivationThresholdBytes)
        {
            return Ordinary(
                ordinaryRoute,
                capability,
                DocumentRangeV4AdmissionReasons.BelowActivationThreshold,
                identityAdmission,
                activeProfile,
                providerProfile,
                prefixClassification: null);
        }

        var classification = DocumentRangeV4UnityYamlPrefixClassifier.Classify(prefixProbe);
        if (!classification.IsStructuredUnityYaml)
        {
            return Ordinary(
                ordinaryRoute,
                capability,
                DocumentRangeV4AdmissionReasons.ClassificationRejected,
                identityAdmission,
                activeProfile,
                providerProfile,
                classification);
        }

        var ticket = new DocumentRangeV4AdmissionTicket(
            DocumentRangeV4ProfileCodec.ContractIdentity,
            DocumentRangeV4ProviderCapabilityRegistry.RegistryVersion,
            capability.ProviderKind,
            activeProfile.ConfigurationHash,
            activeProfile.ProfileEpoch,
            sourceLength,
            providerProfile.ParallelActivationThresholdBytes,
            classification.FirstDocumentStartByteOffset ?? throw new InvalidOperationException(
                "An admitted Unity YAML prefix must expose its first document start."),
            DocumentRangeV4AdmissionTicket.FailClosedDisposition);
        return new DocumentRangeV4AdmissionResult(
            Receipt(
                ParallelDecision,
                DocumentRangeV4AdmissionReasons.ParallelAdmitted,
                ordinaryRoute,
                capability,
                ordinaryRouteSelected: false,
                parallelAttemptAdmitted: true,
                identityAdmission,
                activeProfile,
                providerProfile,
                classification),
            ticket);
    }

    private static DocumentRangeV4AdmissionResult Ordinary(
        ProviderRoute ordinaryRoute,
        DocumentRangeV4ProviderCapability capability,
        string reasonCode,
        DocumentRangeV4SourceMetaIdentityAdmission identityAdmission,
        DocumentRangeV4ActiveProfile? activeProfile,
        DocumentRangeV4ProviderProfile? providerProfile,
        DocumentRangeV4PrefixClassification? prefixClassification)
    {
        return new DocumentRangeV4AdmissionResult(
            Receipt(
                OrdinaryDecision,
                reasonCode,
                ordinaryRoute,
                capability,
                ordinaryRouteSelected: true,
                parallelAttemptAdmitted: false,
                identityAdmission,
                activeProfile,
                providerProfile,
                prefixClassification),
            Ticket: null);
    }

    private static DocumentRangeV4AdmissionReceipt Receipt(
        string decision,
        string reasonCode,
        ProviderRoute ordinaryRoute,
        DocumentRangeV4ProviderCapability capability,
        bool ordinaryRouteSelected,
        bool parallelAttemptAdmitted,
        DocumentRangeV4SourceMetaIdentityAdmission identityAdmission,
        DocumentRangeV4ActiveProfile? activeProfile,
        DocumentRangeV4ProviderProfile? providerProfile,
        DocumentRangeV4PrefixClassification? prefixClassification)
    {
        return new DocumentRangeV4AdmissionReceipt(
            decision,
            reasonCode,
            capability.ProviderKind,
            capability.CapabilityState,
            ProviderName(ordinaryRoute.SourceProvider),
            NodeName(ordinaryRoute.NodeKind),
            ordinaryRouteSelected,
            parallelAttemptAdmitted,
            ParserFallbackAllowed: false,
            identityAdmission.StableSourceLength,
            identityAdmission.SourceIdentitySucceeded,
            identityAdmission.MetaIdentitySucceeded,
            identityAdmission.PairIdentitySucceeded,
            providerProfile?.ParallelActivationThresholdBytes,
            prefixClassification?.ExaminedBytes ?? 0,
            prefixClassification?.ReasonCode,
            activeProfile?.ConfigurationHash,
            activeProfile?.ProfileEpoch,
            ParserStartCount: 0,
            SourceAttemptCount: 0,
            FallbackCount: 0);
    }

    private static string ProviderName(SourceProviderKind value)
    {
        return value switch
        {
            SourceProviderKind.UnityYaml => "unity_yaml",
            SourceProviderKind.IdentityOnly => "identity_only",
            SourceProviderKind.None => "none",
            _ => "unknown"
        };
    }

    private static string NodeName(AssetNodeKind value)
    {
        return value switch
        {
            AssetNodeKind.Structured => "structured",
            AssetNodeKind.CodeTarget => "code_target",
            AssetNodeKind.Opaque => "opaque",
            _ => "unknown"
        };
    }
}
