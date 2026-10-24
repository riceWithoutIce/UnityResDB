using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Rice.UnityResDB.FactAggregator;

internal enum AssetNodeKind
{
    Structured,
    IdentityOnly,
    Opaque
}

internal enum OutgoingCoverageKind
{
    Structured,
    IdentityOnly,
    Opaque,
    MetaOnly
}

internal enum ReferenceRelation
{
    MaterialShader,
    ComponentScript,
    PrefabSource,
    MetaExternalObject,
    SerializedReference
}

internal enum ReferenceTargetState
{
    Unresolved,
    ProjectTarget,
    ExternalBuiltin,
    MissingTarget,
    ExcludedTarget,
    PackageUnavailable
}

internal enum TargetCatalogKind
{
    ExcludedTarget,
    PackageUnavailable
}

internal enum AggregatorStoragePolicy
{
    DurableDefault,
    FreshFullCandidateFast
}

internal static class SourceEvidenceKinds
{
    public const string ContentSha256V1 = "content_sha256_v1";
    public const string StrongIdentityV1 = "strong_identity_v1";
    public const string DiagnosticPrefixV1 = "strong_identity_prefix_v1";

    public static bool IsDurable(string value) =>
        value is ContentSha256V1 or StrongIdentityV1;
}

internal sealed record SourceDocumentIdentity(
    int DocumentIndex,
    long ClassId,
    long Anchor,
    bool Stripped);

internal sealed record MetaExternalObjectFirst(
    string? Type,
    string? Assembly,
    string? Name);

internal sealed record ReferenceEvidenceInput(
    string SourcePath,
    string Provider,
    SourceDocumentIdentity? SourceDocument,
    string FieldPath,
    long SourceLine,
    long SourceColumn,
    long? TargetFileId,
    int? SerializedType,
    MetaExternalObjectFirst? MetaFirst)
{
    public ReferenceEvidenceInput Validate()
    {
        AggregatorValue.RequireLogicalPath(SourcePath, nameof(SourcePath));
        ArgumentException.ThrowIfNullOrWhiteSpace(Provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(FieldPath);
        if (SourceLine < 1 || SourceColumn < 1)
        {
            throw new AggregatorContractException(
                "invalid_evidence_position",
                "Evidence positions must be one-based.");
        }

        if (SourceDocument is { DocumentIndex: < 0 })
        {
            throw new AggregatorContractException(
                "invalid_document_identity",
                "DocumentIndex cannot be negative.");
        }

        return this;
    }
}

internal sealed record ReferenceFactInput
{
    public ReferenceFactInput(
        string sourceGuid,
        string targetGuid,
        ReferenceRelation relation,
        ReferenceEvidenceInput evidence)
    {
        SourceGuid = AggregatorValue.RequireGuid(sourceGuid, nameof(sourceGuid));
        TargetGuid = AggregatorValue.RequireGuid(targetGuid, nameof(targetGuid));
        Relation = relation;
        TargetState = ReferenceTargetState.Unresolved;
        Evidence = (evidence ?? throw new ArgumentNullException(nameof(evidence))).Validate();
    }

    public string SourceGuid { get; }

    public string TargetGuid { get; }

    public ReferenceRelation Relation { get; }

    public ReferenceTargetState TargetState { get; }

    public ReferenceEvidenceInput Evidence { get; }
}

internal sealed record AssetIdentityInput
{
    public AssetIdentityInput(
        string guid,
        string sourcePath,
        string resourceClass,
        AssetNodeKind nodeKind,
        OutgoingCoverageKind outgoingCoverage,
        string metaSha256,
        string sourceSha256,
        string sourceEvidenceKind,
        string sourceEvidenceDigest,
        long sourceLength)
    {
        Guid = AggregatorValue.RequireGuid(guid, nameof(guid));
        if (AggregatorValue.IsKnownBuiltInGuid(Guid))
        {
            throw new AggregatorContractException(
                "builtin_asset_identity",
                "A known Unity built-in GUID cannot become a project asset identity.");
        }

        SourcePath = AggregatorValue.RequireLogicalPath(sourcePath, nameof(sourcePath));
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceClass);
        ResourceClass = resourceClass;
        NodeKind = nodeKind;
        OutgoingCoverage = outgoingCoverage;
        MetaSha256 = AggregatorValue.RequireSha256(metaSha256, nameof(metaSha256));
        SourceSha256 = AggregatorValue.RequireSha256(sourceSha256, nameof(sourceSha256));
        if (!SourceEvidenceKinds.IsDurable(sourceEvidenceKind))
        {
            throw new AggregatorContractException(
                "source_evidence_kind_invalid",
                "Source Evidence kind is not valid for durable v5 storage.");
        }

        SourceEvidenceKind = sourceEvidenceKind;
        SourceEvidenceDigest = AggregatorValue.RequireSha256(
            sourceEvidenceDigest,
            nameof(sourceEvidenceDigest));
        if (sourceLength < 0)
        {
            throw new AggregatorContractException(
                "source_evidence_length_invalid",
                "Source Evidence length must be non-negative.");
        }

        if (!string.Equals(SourceEvidenceDigest, SourceSha256, StringComparison.Ordinal))
        {
            throw new AggregatorContractException(
                "source_evidence_contradictory",
                "Durable Source Evidence must match the v5 compatibility digest slot.");
        }

        SourceLength = sourceLength;
    }

    public string Guid { get; }

    public string SourcePath { get; }

    public string ResourceClass { get; }

    public AssetNodeKind NodeKind { get; }

    public OutgoingCoverageKind OutgoingCoverage { get; }

    public string MetaSha256 { get; }

    public string SourceSha256 { get; }

    public string SourceEvidenceKind { get; }

    public string SourceEvidenceDigest { get; }

    public long SourceLength { get; }
}

internal sealed record ProvisionalAssetIdentityInput
{
    public ProvisionalAssetIdentityInput(
        string guid,
        string sourcePath,
        string resourceClass,
        AssetNodeKind nodeKind,
        OutgoingCoverageKind outgoingCoverage,
        string metaSha256,
        long sourceLength)
    {
        Guid = AggregatorValue.RequireGuid(guid, nameof(guid));
        if (AggregatorValue.IsKnownBuiltInGuid(Guid))
        {
            throw new AggregatorContractException(
                "builtin_asset_identity",
                "A known Unity built-in GUID cannot become a project asset identity.");
        }

        SourcePath = AggregatorValue.RequireLogicalPath(sourcePath, nameof(sourcePath));
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceClass);
        if (nodeKind != AssetNodeKind.Structured ||
            outgoingCoverage != OutgoingCoverageKind.Structured)
        {
            throw new AggregatorContractException(
                "provisional_identity_kind_invalid",
                "Only structured Provider identities may be provisional.");
        }

        ResourceClass = resourceClass;
        NodeKind = nodeKind;
        OutgoingCoverage = outgoingCoverage;
        MetaSha256 = AggregatorValue.RequireSha256(metaSha256, nameof(metaSha256));
        SourceLength = sourceLength >= 0
            ? sourceLength
            : throw new AggregatorContractException(
                "source_evidence_length_invalid",
                "Source Evidence length must be non-negative.");
    }

    public string Guid { get; }

    public string SourcePath { get; }

    public string ResourceClass { get; }

    public AssetNodeKind NodeKind { get; }

    public OutgoingCoverageKind OutgoingCoverage { get; }

    public string MetaSha256 { get; }

    public long SourceLength { get; }
}

internal sealed record BaselineGenerationInput
{
    public BaselineGenerationInput(
        string databasePath,
        string logicalContentSha256,
        bool preserveUnchangedContributions = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        DatabasePath = Path.GetFullPath(databasePath);
        LogicalContentSha256 = AggregatorValue.RequireSha256(
            logicalContentSha256,
            nameof(logicalContentSha256));
        PreserveUnchangedContributions = preserveUnchangedContributions;
    }

    public string DatabasePath { get; }

    public string LogicalContentSha256 { get; }

    public bool PreserveUnchangedContributions { get; }
}

internal sealed record TargetCatalogEntryInput
{
    public TargetCatalogEntryInput(string guid, TargetCatalogKind kind)
    {
        Guid = AggregatorValue.RequireGuid(guid, nameof(guid));
        if (AggregatorValue.IsKnownBuiltInGuid(Guid))
        {
            throw new AggregatorContractException(
                "builtin_target_catalog_entry",
                "Known Unity built-in GUIDs are resolved without catalog rows.");
        }

        if (kind is not (TargetCatalogKind.ExcludedTarget or
            TargetCatalogKind.PackageUnavailable))
        {
            throw new AggregatorContractException(
                "invalid_target_catalog_kind",
                "Target catalog entries may only classify excluded or unavailable targets.");
        }

        Kind = kind;
    }

    public string Guid { get; }

    public TargetCatalogKind Kind { get; }
}

internal sealed record TargetCatalogBatchLimits(
    int MaximumEntryCount,
    int MaximumSerializedBytes)
{
    public TargetCatalogBatchLimits Validate()
    {
        if (MaximumEntryCount < 1 || MaximumSerializedBytes < 2)
        {
            throw new AggregatorContractException(
                "invalid_target_catalog_batch_limits",
                "Target catalog batch limits must accept at least one entry.");
        }

        return this;
    }
}

internal sealed record TargetCatalogBatchInput(
    int Sequence,
    IReadOnlyList<TargetCatalogEntryInput> Entries,
    int SerializedByteCount)
{
    public static TargetCatalogBatchInput Create(
        int sequence,
        IReadOnlyList<TargetCatalogEntryInput> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var frozen = entries.ToArray();
        return new TargetCatalogBatchInput(
            sequence,
            frozen,
            AggregatorFactJson.SerializeTargetCatalogBatch(frozen).Length);
    }

    public TargetCatalogBatchInput Validate(TargetCatalogBatchLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        if (Sequence < 0)
        {
            throw new AggregatorContractException(
                "invalid_target_catalog_batch_sequence",
                "Target catalog batch sequence cannot be negative.");
        }

        if (Entries.Count < 1 || Entries.Count > limits.MaximumEntryCount)
        {
            throw new AggregatorContractException(
                "target_catalog_batch_count_limit",
                "Target catalog entry count is outside the configured bound.");
        }

        var bytes = AggregatorFactJson.SerializeTargetCatalogBatch(Entries).Length;
        if (bytes != SerializedByteCount || bytes > limits.MaximumSerializedBytes)
        {
            throw new AggregatorContractException(
                "target_catalog_batch_byte_limit",
                "Target catalog byte declaration is invalid or outside the bound.");
        }

        return this;
    }
}

internal sealed record FactBatchLimits(
    int MaximumFactCount,
    int MaximumSerializedBytes)
{
    public FactBatchLimits Validate()
    {
        if (MaximumFactCount < 1 || MaximumSerializedBytes < 2)
        {
            throw new AggregatorContractException(
                "invalid_batch_limits",
                "FactBatch limits must accept at least one fact and a JSON array envelope.");
        }

        return this;
    }
}

internal sealed class FactBatchInput
{
    private readonly int? establishedByteCount;

    // Independent declarations never acquire reusable evidence. Copy even these
    // inputs so asynchronous queue handoff cannot race a caller's list mutation.
    public FactBatchInput(int sequence, IReadOnlyList<ReferenceFactInput> facts,
        int serializedByteCount)
    {
        Sequence = sequence;
        Facts = Array.AsReadOnly(facts.ToArray());
        SerializedByteCount = serializedByteCount;
    }

    private FactBatchInput(int sequence, ReferenceFactInput[] ownedFacts)
    {
        Sequence = sequence;
        Facts = Array.AsReadOnly(ownedFacts);
        SerializedByteCount = AggregatorFactJson.SerializeBatch(Facts).Length;
        establishedByteCount = SerializedByteCount;
    }

    public int Sequence { get; }
    public IReadOnlyList<ReferenceFactInput> Facts { get; }
    public int SerializedByteCount { get; }

    public static FactBatchInput Create(
        int sequence,
        IReadOnlyList<ReferenceFactInput> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return new FactBatchInput(sequence, facts.ToArray());
    }

    // Transfers ownership of an array that is already private to the caller.
    // The read-only wrapper still protects the asynchronous queue handoff; the
    // caller must not mutate or reuse the array after this call.
    internal static FactBatchInput CreateOwned(
        int sequence,
        ReferenceFactInput[] ownedFacts)
    {
        ArgumentNullException.ThrowIfNull(ownedFacts);
        return new FactBatchInput(sequence, ownedFacts);
    }

    public FactBatchInput Validate(FactBatchLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        if (Sequence < 0)
        {
            throw new AggregatorContractException(
                "invalid_batch_sequence",
                "FactBatch sequence cannot be negative.");
        }

        if (Facts.Count < 1 || Facts.Count > limits.MaximumFactCount)
        {
            throw new AggregatorContractException(
                "batch_count_limit",
                "FactBatch fact count is outside the configured bound.");
        }

        var bytes = establishedByteCount ?? AggregatorFactJson.SerializeBatch(Facts).Length;
        if (bytes != SerializedByteCount || bytes > limits.MaximumSerializedBytes)
        {
            throw new AggregatorContractException(
                "batch_byte_limit",
                "FactBatch serialized byte declaration is invalid or outside the bound.");
        }

        return this;
    }
}

internal abstract record AggregatorMessage;

internal sealed record AssetIdentityAccepted(AssetIdentityInput Identity)
    : AggregatorMessage;

internal sealed record ProvisionalAssetIdentityAccepted(ProvisionalAssetIdentityInput Identity)
    : AggregatorMessage;

internal sealed record AssetIdentityFinalized(AssetIdentityInput Identity)
    : AggregatorMessage;

internal sealed record AssetIdentityReplaced(AssetIdentityInput Identity)
    : AggregatorMessage;

internal sealed record ProvisionalAssetIdentityReplaced(ProvisionalAssetIdentityInput Identity)
    : AggregatorMessage;

internal sealed record AssetContributionRemoved(string SourcePath)
    : AggregatorMessage;

// Exact ownership state, streamed one path at a time. Null removes a prior
// exclusion; diagnostics are derived separately with a bounded SQL sample.
internal sealed record MetaPolicyExclusionChanged(string SourcePath, string? Reason)
    : AggregatorMessage;

internal sealed record TargetCatalogBatchAccepted(TargetCatalogBatchInput Batch)
    : AggregatorMessage;

internal sealed record MetaCoverageEvidence(
    int ConflictedMetaSkippedCount,
    IReadOnlyList<string> ConflictedMetaPaths,
    bool ConflictedMetaPathsTruncated,
    int MetaProjectionOverflowSkippedCount = 0,
    IReadOnlyList<string>? MetaProjectionOverflowPaths = null,
    bool MetaProjectionOverflowPathsTruncated = false)
{
    public IReadOnlyList<string>? CompleteConflictedMetaPaths { get; init; }
    public bool UseStoredExclusionState { get; init; }
}

internal sealed record CandidateCatalogCompleted(
    long IdentityCount,
    int TargetCatalogBatchCount,
    long TargetCatalogEntryCount,
    long SerializedTargetCatalogBytes)
    : AggregatorMessage
{
    public MetaCoverageEvidence? MetaCoverage { get; init; }
}

internal sealed record CandidateCatalogCompletionRequested(
    int TargetCatalogBatchCount,
    long TargetCatalogEntryCount,
    long SerializedTargetCatalogBytes,
    MetaCoverageEvidence? MetaCoverage = null)
    : AggregatorMessage;

internal sealed record ProviderFileStarted(
    string AttemptId,
    string SourcePath,
    string SourceGuid,
    string Provider,
    string RegistryVersion)
    : AggregatorMessage;

internal sealed record FactBatchProduced(
    string AttemptId,
    string SourcePath,
    FactBatchInput Batch)
    : AggregatorMessage;

internal sealed record ProviderFileCompleted(
    string AttemptId,
    string SourcePath,
    int BatchCount,
    int FactCount,
    long SerializedFactBytes,
    ProviderAttemptEvidence? Evidence = null)
    : AggregatorMessage;

internal sealed record ProviderFileFailed(
    string AttemptId,
    string SourcePath,
    string FailureCode,
    string FailureMessage,
    bool Cancelled,
    int ProvisionalBatchCount,
    int ProvisionalFactCount,
    ProviderAttemptEvidence? Evidence = null)
    : AggregatorMessage;

internal sealed record ProviderAttemptEvidence(
    long ElapsedMilliseconds,
    long SourceBytesRead,
    int DiagnosticCount)
{
    public static ProviderAttemptEvidence Empty { get; } = new(0, 0, 0);

    public ProviderAttemptEvidence Validate()
    {
        if (ElapsedMilliseconds < 0 || SourceBytesRead < 0 || DiagnosticCount < 0)
        {
            throw new AggregatorContractException(
                "invalid_attempt_evidence",
                "Provider attempt timing, progress, and diagnostic counts cannot be negative.");
        }

        return this;
    }
}

internal sealed record AggregatorLimits(
    int ChannelCapacity,
    int MaximumOpenAttempts,
    FactBatchLimits FactBatchLimits,
    TargetCatalogBatchLimits TargetCatalogBatchLimits,
    int ArtificialMessageDelayMilliseconds = 0)
{
    public AggregatorLimits Validate()
    {
        if (ChannelCapacity < 1 || MaximumOpenAttempts < 1 ||
            ArtificialMessageDelayMilliseconds < 0)
        {
            throw new AggregatorContractException(
                "invalid_aggregator_limits",
                "Aggregator channel, attempt, and delay limits are invalid.");
        }

        FactBatchLimits.Validate();
        TargetCatalogBatchLimits.Validate();
        if (FactBatchLimits.MaximumSerializedBytes >
                AggregatorTransactionBatchPolicy.HardMaximumWorkBytes ||
            TargetCatalogBatchLimits.MaximumSerializedBytes >
                AggregatorTransactionBatchPolicy.HardMaximumWorkBytes)
        {
            throw new AggregatorContractException(
                "invalid_aggregator_limits",
                "One serialized message cannot exceed the hard transaction work bound.");
        }

        return this;
    }
}

internal enum AggregatorConsumerCollectionPolicy
{
    ImmediateDrain,
    FreshFullRebuild
}

internal sealed record AggregatorTransactionBatchPolicy(
    int MaximumOperationCount,
    long MaximumWorkBytes)
{
    public const int HardMaximumOperationCount = 64;
    public const long HardMaximumWorkBytes = 4L * 1024 * 1024;

    public static AggregatorTransactionBatchPolicy Default { get; } = new(
        MaximumOperationCount: 32,
        MaximumWorkBytes: HardMaximumWorkBytes);

    public AggregatorTransactionBatchPolicy Validate(AggregatorLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        if (MaximumOperationCount is < 1 or > HardMaximumOperationCount ||
            MaximumWorkBytes < 1 || MaximumWorkBytes > HardMaximumWorkBytes ||
            MaximumWorkBytes < limits.FactBatchLimits.MaximumSerializedBytes ||
            MaximumWorkBytes < limits.TargetCatalogBatchLimits.MaximumSerializedBytes)
        {
            throw new AggregatorContractException(
                "invalid_transaction_batch_policy",
                "Aggregator transaction batch bounds must contain one legal message and remain within hard limits.");
        }

        return this;
    }
}

internal sealed record AggregatorBatchFillSettings(int MaximumWaitMilliseconds)
{
    public const int HardMaximumWaitMilliseconds = 1_000;

    public static AggregatorBatchFillSettings Default { get; } = new(0);

    public AggregatorBatchFillSettings Validate()
    {
        if (MaximumWaitMilliseconds is < 0 or > HardMaximumWaitMilliseconds)
        {
            throw new AggregatorContractException(
                "invalid_batch_fill_window",
                "The Aggregator batch-fill window must remain within its bounded limit.");
        }

        return this;
    }
}

internal static class AggregatorBatchFillExperiment
{
    private static readonly AsyncLocal<AggregatorBatchFillSettings?> CurrentOverride = new();

    public static AggregatorBatchFillSettings Current =>
        (CurrentOverride.Value ?? AggregatorBatchFillSettings.Default).Validate();

    public static IDisposable Push(AggregatorBatchFillSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var previous = CurrentOverride.Value;
        CurrentOverride.Value = settings.Validate();
        return new Scope(previous);
    }

    private sealed class Scope(AggregatorBatchFillSettings? previous) : IDisposable
    {
        private int disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) == 0)
            {
                CurrentOverride.Value = previous;
            }
        }
    }
}

internal sealed record AggregatorProducerBatchSettings(bool Enabled)
{
    public static AggregatorProducerBatchSettings Default { get; } = new(false);
}

internal static class AggregatorProducerBatchExperiment
{
    private static readonly AsyncLocal<AggregatorProducerBatchSettings?> CurrentOverride = new();

    public static AggregatorProducerBatchSettings Current =>
        CurrentOverride.Value ?? AggregatorProducerBatchSettings.Default;

    public static IDisposable Push(AggregatorProducerBatchSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var previous = CurrentOverride.Value;
        CurrentOverride.Value = settings;
        return new Scope(previous);
    }

    private sealed class Scope(AggregatorProducerBatchSettings? previous) : IDisposable
    {
        private bool disposed;

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            CurrentOverride.Value = previous;
        }
    }
}

internal static class AggregatorFactJson
{
#if RESDB_PROVIDER_VALIDATION_HARNESS
    internal static readonly AsyncLocal<Action?> BatchSerializationObserver = new();
#endif
    private static readonly JsonSerializerOptions Options = CreateOptions();

    public static byte[] SerializeBatch(IReadOnlyList<ReferenceFactInput> facts)
    {
#if RESDB_PROVIDER_VALIDATION_HARNESS
        BatchSerializationObserver.Value?.Invoke();
#endif
        return JsonSerializer.SerializeToUtf8Bytes(facts, Options);
    }

    public static byte[] SerializeTargetCatalogBatch(
        IReadOnlyList<TargetCatalogEntryInput> entries)
    {
        return JsonSerializer.SerializeToUtf8Bytes(entries, Options);
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = false
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }
}

internal static partial class AggregatorValue
{
    private static readonly Regex GuidPattern = GuidRegex();
    private static readonly Regex Sha256Pattern = Sha256Regex();
    private static readonly HashSet<string> KnownBuiltInGuids = new(
        new[]
        {
            "0000000000000000d000000000000000",
            "0000000000000000e000000000000000",
            "0000000000000000f000000000000000"
        },
        StringComparer.Ordinal);

    public static IReadOnlyList<string> BuiltInGuids { get; } =
        KnownBuiltInGuids.OrderBy(value => value, StringComparer.Ordinal).ToArray();

    public static bool IsKnownBuiltInGuid(string guid)
    {
        return KnownBuiltInGuids.Contains(guid);
    }

    public static string RequireGuid(string value, string description)
    {
        if (value == null || !GuidPattern.IsMatch(value) || value.All(character => character == '0'))
        {
            throw new AggregatorContractException(
                "invalid_guid",
                $"{description} must be a canonical nonzero lowercase Unity GUID.");
        }

        return value;
    }

    public static string RequireSha256(string value, string description)
    {
        if (value == null || !Sha256Pattern.IsMatch(value))
        {
            throw new AggregatorContractException(
                "invalid_sha256",
                $"{description} must be a canonical lowercase SHA-256 value.");
        }

        return value;
    }

    public static string RequireLogicalPath(string value, string description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (Path.IsPathFullyQualified(value) || value.Contains('\\') ||
            value.Split('/').Any(segment => segment is "" or "." or "..") ||
            !(value.StartsWith("Assets/", StringComparison.Ordinal) ||
              value.StartsWith("Packages/", StringComparison.Ordinal)))
        {
            throw new AggregatorContractException(
                "invalid_logical_path",
                $"{description} must be a normalized Unity logical path.");
        }

        return value;
    }

    [GeneratedRegex("^[0-9a-f]{32}$", RegexOptions.CultureInvariant)]
    private static partial Regex GuidRegex();

    [GeneratedRegex("^[0-9a-f]{64}$", RegexOptions.CultureInvariant)]
    private static partial Regex Sha256Regex();
}

internal sealed class AggregatorContractException : Exception
{
    public AggregatorContractException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}
