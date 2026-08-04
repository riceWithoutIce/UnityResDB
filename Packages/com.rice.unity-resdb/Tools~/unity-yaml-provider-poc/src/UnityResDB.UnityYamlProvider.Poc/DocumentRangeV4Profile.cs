using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4ProviderProfile(
    string ProviderKind,
    bool Enabled,
    long ParallelActivationThresholdBytes);

internal sealed record DocumentRangeV4ProfileCandidate(
    string ProfileSchema,
    string ContractId,
    string ProfileId,
    int ProfileVersion,
    bool Enabled,
    long TargetRangeBytes,
    long BoundarySearchBeforeBytes,
    long BoundarySearchAfterBytes,
    long SmallTailBytes,
    long MaximumMergedRangeBytes,
    long DeadlineMilliseconds,
    long MaximumProcessWorkingSetBytes,
    long MaximumSessionSpillBytes,
    long WorkerBatchTargetBytes,
    int WorkerBatchItemLimit,
    long PerLaneMemoryReservationBytes,
    long CoordinatorMemoryReservationBytes,
    long IntegrityMemoryReservationBytes,
    long ReductionMemoryReservationBytes,
    IReadOnlyList<DocumentRangeV4ProviderProfile> ProviderProfiles);

internal sealed record DocumentRangeV4ValidatedProfile(
    DocumentRangeV4ProfileCandidate Profile,
    string ConfigurationHash,
    string CanonicalJson);

internal sealed record DocumentRangeV4ActiveProfile(
    DocumentRangeV4ProfileCandidate Profile,
    string ConfigurationHash,
    long ProfileEpoch,
    string CanonicalJson);

internal sealed record DocumentRangeV4ProfileUpdateReceipt(
    string Decision,
    bool Accepted,
    bool Changed,
    string? ErrorCode,
    string? ErrorMessage,
    string? CandidateConfigurationHash,
    long ActiveEpochBefore,
    long ActiveEpochAfter,
    string? ActiveConfigurationHashBefore,
    string? ActiveConfigurationHashAfter,
    int ParserStartCount,
    int SourceAttemptCount,
    int FallbackCount);

internal sealed class DocumentRangeV4ProfileException : Exception
{
    public const string InvalidProfileCode = "parallel_profile_invalid";

    public DocumentRangeV4ProfileException(string message)
        : base(message)
    {
    }

    public DocumentRangeV4ProfileException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public string Code => InvalidProfileCode;
}

internal static class DocumentRangeV4ProfileCodec
{
    public const string ProfileSchema = "unity-yaml-document-range-profile/v4";
    public const string ContractIdentity = "unity-yaml-document-range-parallelism/v4";
    public const int StructuralLaneLimit = 32;
    public const int MaximumCandidateBytes = 64 * 1024;
    public const int MaximumProviderProfiles = 64;
    public static readonly long MaximumDeadlineMilliseconds =
        TimeSpan.MaxValue.Ticks / TimeSpan.TicksPerMillisecond;

    private static readonly string[] CandidatePropertyNames =
    {
        "profile_schema",
        "contract_id",
        "profile_id",
        "profile_version",
        "enabled",
        "target_range_bytes",
        "boundary_search_before_bytes",
        "boundary_search_after_bytes",
        "small_tail_bytes",
        "maximum_merged_range_bytes",
        "deadline_milliseconds",
        "maximum_process_working_set_bytes",
        "maximum_session_spill_bytes",
        "worker_batch_target_bytes",
        "worker_batch_item_limit",
        "per_lane_memory_reservation_bytes",
        "coordinator_memory_reservation_bytes",
        "integrity_memory_reservation_bytes",
        "reduction_memory_reservation_bytes",
        "provider_profiles"
    };

    private static readonly string[] ProviderPropertyNames =
    {
        "provider_kind",
        "enabled",
        "parallel_activation_threshold_bytes"
    };

    private static readonly JsonSerializerOptions StrictJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowTrailingCommas = false,
        ReadCommentHandling = JsonCommentHandling.Disallow
    };

    public static DocumentRangeV4ValidatedProfile ReadCandidate(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw Invalid("The v4 profile candidate must be non-empty JSON.");
        }
        if (Encoding.UTF8.GetByteCount(json) > MaximumCandidateBytes)
        {
            throw Invalid("The v4 profile candidate exceeds its structural byte limit.");
        }

        try
        {
            using var document = JsonDocument.Parse(
                json,
                new JsonDocumentOptions
                {
                    AllowTrailingCommas = false,
                    CommentHandling = JsonCommentHandling.Disallow,
                    MaxDepth = 32
                });
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw Invalid("The v4 profile candidate root must be an object.");
            }
            RequireNoDuplicateProperties(document.RootElement, "$", depth: 0);
            RequireExactProperties(document.RootElement, CandidatePropertyNames, "$");
            var providerProfiles = document.RootElement.GetProperty("provider_profiles");
            if (providerProfiles.ValueKind != JsonValueKind.Array)
            {
                throw Invalid("provider_profiles must be an array.");
            }
            var providerIndex = 0;
            foreach (var provider in providerProfiles.EnumerateArray())
            {
                RequireExactProperties(
                    provider,
                    ProviderPropertyNames,
                    $"$.provider_profiles[{providerIndex}]");
                providerIndex++;
            }

            var candidate = JsonSerializer.Deserialize<DocumentRangeV4ProfileCandidate>(
                document.RootElement.GetRawText(),
                StrictJson) ?? throw Invalid("The v4 profile candidate deserialized as null.");
            return Validate(candidate);
        }
        catch (DocumentRangeV4ProfileException)
        {
            throw;
        }
        catch (JsonException exception)
        {
            throw Invalid("The v4 profile candidate is not strict contract JSON.", exception);
        }
        catch (OverflowException exception)
        {
            throw Invalid("The v4 profile candidate exceeds a bounded numeric calculation.", exception);
        }
    }

    public static DocumentRangeV4ValidatedProfile Validate(
        DocumentRangeV4ProfileCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        if (!string.Equals(candidate.ProfileSchema, ProfileSchema, StringComparison.Ordinal) ||
            !string.Equals(candidate.ContractId, ContractIdentity, StringComparison.Ordinal))
        {
            throw Invalid("The v4 profile schema or contract identity is incompatible.");
        }
        RequireProfileId(candidate.ProfileId);
        if (candidate.ProfileVersion < 1)
        {
            throw Invalid("profile_version must be a positive integer.");
        }

        RequirePositive(candidate.TargetRangeBytes, "target_range_bytes");
        RequirePositive(candidate.BoundarySearchBeforeBytes, "boundary_search_before_bytes");
        RequirePositive(candidate.BoundarySearchAfterBytes, "boundary_search_after_bytes");
        RequirePositive(candidate.SmallTailBytes, "small_tail_bytes");
        RequirePositive(candidate.MaximumMergedRangeBytes, "maximum_merged_range_bytes");
        RequirePositive(candidate.DeadlineMilliseconds, "deadline_milliseconds");
        if (candidate.DeadlineMilliseconds > MaximumDeadlineMilliseconds)
        {
            throw Invalid("deadline_milliseconds exceeds the runtime duration range.");
        }
        RequirePositive(
            candidate.MaximumProcessWorkingSetBytes,
            "maximum_process_working_set_bytes");
        RequirePositive(candidate.MaximumSessionSpillBytes, "maximum_session_spill_bytes");
        RequirePositive(candidate.WorkerBatchTargetBytes, "worker_batch_target_bytes");
        if (candidate.WorkerBatchItemLimit < 1)
        {
            throw Invalid("worker_batch_item_limit must be positive.");
        }
        RequirePositive(
            candidate.PerLaneMemoryReservationBytes,
            "per_lane_memory_reservation_bytes");
        RequirePositive(
            candidate.CoordinatorMemoryReservationBytes,
            "coordinator_memory_reservation_bytes");
        RequirePositive(
            candidate.IntegrityMemoryReservationBytes,
            "integrity_memory_reservation_bytes");
        RequirePositive(
            candidate.ReductionMemoryReservationBytes,
            "reduction_memory_reservation_bytes");

        if (candidate.BoundarySearchBeforeBytes >= candidate.TargetRangeBytes ||
            candidate.BoundarySearchAfterBytes >= candidate.TargetRangeBytes)
        {
            throw Invalid("Boundary search windows must be smaller than target_range_bytes.");
        }
        if (candidate.SmallTailBytes > candidate.TargetRangeBytes)
        {
            throw Invalid("small_tail_bytes cannot exceed target_range_bytes.");
        }
        var maximumPermittedMerge = checked(
            candidate.TargetRangeBytes + candidate.SmallTailBytes);
        if (candidate.MaximumMergedRangeBytes < candidate.TargetRangeBytes ||
            candidate.MaximumMergedRangeBytes > maximumPermittedMerge)
        {
            throw Invalid(
                "maximum_merged_range_bytes must be between target and target plus tail.");
        }
        if (candidate.PerLaneMemoryReservationBytes < candidate.WorkerBatchTargetBytes)
        {
            throw Invalid(
                "per_lane_memory_reservation_bytes cannot be smaller than the batch target.");
        }
        if (candidate.MaximumSessionSpillBytes < candidate.WorkerBatchTargetBytes)
        {
            throw Invalid(
                "maximum_session_spill_bytes cannot be smaller than the batch target.");
        }
        var sharedReservation = checked(
            candidate.CoordinatorMemoryReservationBytes +
            candidate.IntegrityMemoryReservationBytes +
            candidate.ReductionMemoryReservationBytes);
        var minimumWorkingSetReservation = checked(
            sharedReservation + candidate.PerLaneMemoryReservationBytes);
        if (candidate.MaximumProcessWorkingSetBytes < minimumWorkingSetReservation)
        {
            throw Invalid(
                "maximum_process_working_set_bytes cannot admit one lane and shared owners.");
        }

        if (candidate.ProviderProfiles == null || candidate.ProviderProfiles.Count == 0 ||
            candidate.ProviderProfiles.Count > MaximumProviderProfiles)
        {
            throw Invalid("provider_profiles must contain a bounded non-empty set.");
        }
        var providers = new List<DocumentRangeV4ProviderProfile>(
            candidate.ProviderProfiles.Count);
        var providerKinds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var provider in candidate.ProviderProfiles)
        {
            if (provider == null)
            {
                throw Invalid("provider_profiles cannot contain null entries.");
            }
            RequireProviderKind(provider.ProviderKind);
            RequirePositive(
                provider.ParallelActivationThresholdBytes,
                "parallel_activation_threshold_bytes");
            if (!providerKinds.Add(provider.ProviderKind))
            {
                throw Invalid("provider_profiles cannot contain duplicate provider_kind values.");
            }
            providers.Add(provider);
        }
        providers.Sort((left, right) =>
            string.CompareOrdinal(left.ProviderKind, right.ProviderKind));

        var normalized = candidate with
        {
            ProviderProfiles = Array.AsReadOnly(providers.ToArray())
        };
        var canonicalJson = WriteCanonical(normalized);
        var configurationHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(canonicalJson))).ToLowerInvariant();
        return new DocumentRangeV4ValidatedProfile(
            normalized,
            configurationHash,
            canonicalJson);
    }

    public static string SerializeCandidate(DocumentRangeV4ProfileCandidate candidate)
    {
        return Validate(candidate).CanonicalJson;
    }

    private static string WriteCanonical(DocumentRangeV4ProfileCandidate candidate)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using var writer = new Utf8JsonWriter(
            buffer,
            new JsonWriterOptions { Indented = false, SkipValidation = false });
        writer.WriteStartObject();
        writer.WriteString("profile_schema", candidate.ProfileSchema);
        writer.WriteString("contract_id", candidate.ContractId);
        writer.WriteString("profile_id", candidate.ProfileId);
        writer.WriteNumber("profile_version", candidate.ProfileVersion);
        writer.WriteBoolean("enabled", candidate.Enabled);
        writer.WriteNumber("target_range_bytes", candidate.TargetRangeBytes);
        writer.WriteNumber(
            "boundary_search_before_bytes",
            candidate.BoundarySearchBeforeBytes);
        writer.WriteNumber(
            "boundary_search_after_bytes",
            candidate.BoundarySearchAfterBytes);
        writer.WriteNumber("small_tail_bytes", candidate.SmallTailBytes);
        writer.WriteNumber("maximum_merged_range_bytes", candidate.MaximumMergedRangeBytes);
        writer.WriteNumber("deadline_milliseconds", candidate.DeadlineMilliseconds);
        writer.WriteNumber(
            "maximum_process_working_set_bytes",
            candidate.MaximumProcessWorkingSetBytes);
        writer.WriteNumber("maximum_session_spill_bytes", candidate.MaximumSessionSpillBytes);
        writer.WriteNumber("worker_batch_target_bytes", candidate.WorkerBatchTargetBytes);
        writer.WriteNumber("worker_batch_item_limit", candidate.WorkerBatchItemLimit);
        writer.WriteNumber(
            "per_lane_memory_reservation_bytes",
            candidate.PerLaneMemoryReservationBytes);
        writer.WriteNumber(
            "coordinator_memory_reservation_bytes",
            candidate.CoordinatorMemoryReservationBytes);
        writer.WriteNumber(
            "integrity_memory_reservation_bytes",
            candidate.IntegrityMemoryReservationBytes);
        writer.WriteNumber(
            "reduction_memory_reservation_bytes",
            candidate.ReductionMemoryReservationBytes);
        writer.WritePropertyName("provider_profiles");
        writer.WriteStartArray();
        foreach (var provider in candidate.ProviderProfiles)
        {
            writer.WriteStartObject();
            writer.WriteString("provider_kind", provider.ProviderKind);
            writer.WriteBoolean("enabled", provider.Enabled);
            writer.WriteNumber(
                "parallel_activation_threshold_bytes",
                provider.ParallelActivationThresholdBytes);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
        writer.WriteEndObject();
        writer.Flush();
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    private static void RequireNoDuplicateProperties(
        JsonElement element,
        string path,
        int depth)
    {
        if (depth > 32)
        {
            throw Invalid("The v4 profile candidate exceeds its structural depth limit.");
        }

        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name))
                {
                    throw Invalid($"Duplicate JSON property is not allowed at {path}.");
                }
                RequireNoDuplicateProperties(
                    property.Value,
                    path + "." + property.Name,
                    depth + 1);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var item in element.EnumerateArray())
            {
                RequireNoDuplicateProperties(item, $"{path}[{index}]", depth + 1);
                index++;
            }
        }
    }

    private static void RequireExactProperties(
        JsonElement element,
        IReadOnlyCollection<string> expectedNames,
        string path)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw Invalid($"The JSON value at {path} must be an object.");
        }

        var actualNames = element.EnumerateObject()
            .Select(property => property.Name)
            .ToHashSet(StringComparer.Ordinal);
        if (actualNames.Count != expectedNames.Count ||
            expectedNames.Any(name => !actualNames.Contains(name)))
        {
            throw Invalid($"The JSON object at {path} does not contain the exact contract fields.");
        }
    }

    private static void RequireProfileId(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 128 ||
            !IsLowerAlphaNumeric(value[0]) ||
            value.Any(character =>
                !IsLowerAlphaNumeric(character) && character is not ('.' or '_' or '/' or '-')))
        {
            throw Invalid("profile_id must be a bounded canonical lowercase identifier.");
        }
    }

    private static void RequireProviderKind(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 128 ||
            value[0] is not (>= 'a' and <= 'z') ||
            value.Any(character =>
                character is not (>= 'a' and <= 'z') and
                    not (>= '0' and <= '9') and not '_'))
        {
            throw Invalid("provider_kind must be a bounded canonical lowercase token.");
        }
    }

    private static bool IsLowerAlphaNumeric(char value)
    {
        return value is (>= 'a' and <= 'z') or (>= '0' and <= '9');
    }

    private static void RequirePositive(long value, string name)
    {
        if (value < 1)
        {
            throw Invalid(name + " must be positive.");
        }
    }

    private static DocumentRangeV4ProfileException Invalid(
        string message,
        Exception? innerException = null)
    {
        return innerException == null
            ? new DocumentRangeV4ProfileException(message)
            : new DocumentRangeV4ProfileException(message, innerException);
    }
}

internal sealed class DocumentRangeV4ProfileStore
{
    private readonly object sync = new();
    private DocumentRangeV4ActiveProfile? active;

    public DocumentRangeV4ActiveProfile? Active
    {
        get
        {
            lock (sync)
            {
                return active;
            }
        }
    }

    public DocumentRangeV4ProfileUpdateReceipt TryPromote(string candidateJson)
    {
        DocumentRangeV4ValidatedProfile candidate;
        try
        {
            candidate = DocumentRangeV4ProfileCodec.ReadCandidate(candidateJson);
        }
        catch (DocumentRangeV4ProfileException exception)
        {
            lock (sync)
            {
                return Receipt(
                    "rejected",
                    accepted: false,
                    changed: false,
                    exception.Code,
                    exception.Message,
                    candidateHash: null,
                    active,
                    active);
            }
        }

        lock (sync)
        {
            var before = active;
            if (before != null && string.Equals(
                    before.ConfigurationHash,
                    candidate.ConfigurationHash,
                    StringComparison.Ordinal))
            {
                return Receipt(
                    "unchanged",
                    accepted: true,
                    changed: false,
                    errorCode: null,
                    errorMessage: null,
                    candidate.ConfigurationHash,
                    before,
                    before);
            }

            if (before != null && string.Equals(
                    before.Profile.ProfileId,
                    candidate.Profile.ProfileId,
                    StringComparison.Ordinal) &&
                candidate.Profile.ProfileVersion <= before.Profile.ProfileVersion)
            {
                return Receipt(
                    "rejected",
                    accepted: false,
                    changed: false,
                    DocumentRangeV4ProfileException.InvalidProfileCode,
                    "A changed profile must advance profile_version.",
                    candidate.ConfigurationHash,
                    before,
                    before);
            }

            var nextEpoch = checked((before?.ProfileEpoch ?? 0) + 1);
            var promoted = new DocumentRangeV4ActiveProfile(
                candidate.Profile,
                candidate.ConfigurationHash,
                nextEpoch,
                candidate.CanonicalJson);
            active = promoted;
            return Receipt(
                "promoted",
                accepted: true,
                changed: true,
                errorCode: null,
                errorMessage: null,
                candidate.ConfigurationHash,
                before,
                promoted);
        }
    }

    private static DocumentRangeV4ProfileUpdateReceipt Receipt(
        string decision,
        bool accepted,
        bool changed,
        string? errorCode,
        string? errorMessage,
        string? candidateHash,
        DocumentRangeV4ActiveProfile? before,
        DocumentRangeV4ActiveProfile? after)
    {
        return new DocumentRangeV4ProfileUpdateReceipt(
            decision,
            accepted,
            changed,
            errorCode,
            errorMessage,
            candidateHash,
            before?.ProfileEpoch ?? 0,
            after?.ProfileEpoch ?? 0,
            before?.ConfigurationHash,
            after?.ConfigurationHash,
            ParserStartCount: 0,
            SourceAttemptCount: 0,
            FallbackCount: 0);
    }
}
