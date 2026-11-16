using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal enum UnityYamlResourceStrategyLookupStatus
{
    Registered,
    Unsupported
}

internal sealed record UnityYamlResourceStrategyDescriptor(
    string ResourceType,
    long ClassId,
    string RootType,
    string Extension,
    string StrategyVersion,
    string ParserMode,
    string BaseSchemaVersion,
    string EnrichmentSchemaVersion)
{
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ResourceType) || ClassId <= 0 ||
            string.IsNullOrWhiteSpace(RootType) ||
            !IsExtension(Extension) ||
            string.IsNullOrWhiteSpace(StrategyVersion) ||
            string.IsNullOrWhiteSpace(ParserMode) ||
            string.IsNullOrWhiteSpace(BaseSchemaVersion) ||
            string.IsNullOrWhiteSpace(EnrichmentSchemaVersion))
        {
            throw new InvalidOperationException("strategy_descriptor_invalid");
        }
    }

    private static bool IsExtension(string? value) =>
        value is not null && value.Length >= 2 && value[0] == '.' &&
        value[1..].All(char.IsLetterOrDigit) &&
        value == value.ToLowerInvariant();
}

internal sealed record UnityYamlResourceStrategyLookup(
    UnityYamlResourceStrategyLookupStatus Status,
    string Reason,
    UnityYamlResourceStrategyDescriptor? Descriptor)
{
    public bool IsRegistered => Status == UnityYamlResourceStrategyLookupStatus.Registered;
}

internal readonly record struct UnityYamlResourceStrategyIdentity(
    string ResourceGuid,
    string SourceHash,
    string BuildEpoch,
    string StrategyVersion,
    string BaseSchemaVersion,
    string EnrichmentSchemaVersion)
{
    public string CanonicalKey => string.Join("\0", ResourceGuid, SourceHash, BuildEpoch,
        StrategyVersion, BaseSchemaVersion, EnrichmentSchemaVersion);

    public void Validate()
    {
        if (!IsLowerHex(ResourceGuid, 32)) throw new InvalidOperationException("resource_guid_invalid");
        if (!IsLowerHex(SourceHash, 64)) throw new InvalidOperationException("source_hash_invalid");
        if (!Guid.TryParseExact(BuildEpoch, "D", out var epoch) ||
            epoch.ToString("D") != BuildEpoch ||
            BuildEpoch[14] != '4' || BuildEpoch[19] is not ('8' or '9' or 'a' or 'b'))
        {
            throw new InvalidOperationException("build_epoch_invalid");
        }
        if (string.IsNullOrWhiteSpace(StrategyVersion)) throw new InvalidOperationException("strategy_version_invalid");
        if (string.IsNullOrWhiteSpace(BaseSchemaVersion)) throw new InvalidOperationException("base_schema_version_invalid");
        if (string.IsNullOrWhiteSpace(EnrichmentSchemaVersion)) throw new InvalidOperationException("enrichment_schema_version_invalid");
    }

    public bool TryValidateAgainst(UnityYamlResourceStrategyIdentity expected, out string reason)
    {
        Validate();
        expected.Validate();
        if (ResourceGuid != expected.ResourceGuid) return Drift("resource_guid_drift", out reason);
        if (SourceHash != expected.SourceHash) return Drift("source_hash_drift", out reason);
        if (BuildEpoch != expected.BuildEpoch) return Drift("build_epoch_drift", out reason);
        if (StrategyVersion != expected.StrategyVersion) return Drift("strategy_version_drift", out reason);
        if (BaseSchemaVersion != expected.BaseSchemaVersion) return Drift("base_schema_version_drift", out reason);
        if (EnrichmentSchemaVersion != expected.EnrichmentSchemaVersion)
            return Drift("enrichment_schema_version_drift", out reason);
        reason = "match";
        return true;
    }

    public string ToCanonicalJson() => JsonSerializer.Serialize(this);

    private static bool Drift(string value, out string reason)
    {
        reason = value;
        return false;
    }

    private static bool IsLowerHex(string? value, int length) =>
        value is not null && value.Length == length && value.All(character =>
            character is >= '0' and <= '9' or >= 'a' and <= 'f');
}

internal sealed class UnityYamlResourceStrategyRegistry
{
    private readonly IReadOnlyList<UnityYamlResourceStrategyDescriptor> descriptors;

    public UnityYamlResourceStrategyRegistry(
        IEnumerable<UnityYamlResourceStrategyDescriptor> descriptors)
    {
        ArgumentNullException.ThrowIfNull(descriptors);
        var values = descriptors.ToArray();
        foreach (var descriptor in values) descriptor.Validate();
        // Exact descriptor duplicates are configuration errors. Multiple
        // versions for one lookup tuple are retained so Lookup can fail
        // closed with strategy_ambiguous instead of selecting one silently.
        var duplicate = values.GroupBy(value => value)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicate != null) throw new InvalidOperationException("strategy_registry_duplicate");
        this.descriptors = values;
    }

    public UnityYamlResourceStrategyLookup Lookup(
        string logicalPath,
        long classId,
        string rootType,
        CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(logicalPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(rootType);
        var extension = Path.GetExtension(logicalPath).ToLowerInvariant();
        var matches = descriptors.Where(value =>
            value.Extension == extension && value.ClassId == classId &&
            value.RootType == rootType).ToArray();
        if (matches.Length == 1)
            return new(UnityYamlResourceStrategyLookupStatus.Registered, "registered", matches[0]);
        if (matches.Length > 1)
            return new(UnityYamlResourceStrategyLookupStatus.Unsupported, "strategy_ambiguous", null);
        return new(UnityYamlResourceStrategyLookupStatus.Unsupported, "strategy_not_registered", null);
    }

    public static UnityYamlResourceStrategyRegistry CreateDefault() =>
        new(new[]
        {
            new UnityYamlResourceStrategyDescriptor(
                "Material", 21, "Material", ".mat", "material-base-v1", "BaseThenEnrich",
                "resdb-base-facts-v1", "resdb-enrichment-facts-v1"),
            new UnityYamlResourceStrategyDescriptor(
                "Animation", 74, "AnimationClip", ".anim", "animation-base-v1", "BaseThenEnrich",
                "resdb-base-facts-v1", "resdb-enrichment-facts-v1")
        });
}
