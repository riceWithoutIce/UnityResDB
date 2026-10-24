using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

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
    Unresolved
}

internal sealed record SourceDocumentIdentity(
    int DocumentIndex,
    long ClassId,
    long Anchor,
    bool Stripped);

internal sealed record ProviderEvidence(
    string SourcePath,
    SourceDocumentIdentity? SourceDocument,
    string FieldPath,
    long SourceLine,
    long SourceColumn,
    long? TargetFileId,
    int? SerializedType,
    string Provider)
{
    public ProviderEvidence Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(SourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(FieldPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(Provider);
        if (Path.IsPathFullyQualified(SourcePath))
        {
            throw new ArgumentException("Evidence paths must be project-relative logical paths.");
        }

        if (SourceLine < 1 || SourceColumn < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(SourceLine),
                "Evidence positions are one-based.");
        }

        if (SourceDocument is { DocumentIndex: < 0 })
        {
            throw new ArgumentOutOfRangeException(
                nameof(SourceDocument),
                "DocumentIndex cannot be negative.");
        }

        return this;
    }
}

internal sealed record NormalizedReferenceFact
{
    public NormalizedReferenceFact(
        string sourceGuid,
        string targetGuid,
        ReferenceRelation relation,
        ProviderEvidence evidence)
    {
        SourceGuid = UnityGuid.NormalizeNonZero(sourceGuid, nameof(sourceGuid));
        TargetGuid = UnityGuid.NormalizeNonZero(targetGuid, nameof(targetGuid));
        Relation = relation;
        TargetState = ReferenceTargetState.Unresolved;
        Evidence = (evidence ?? throw new ArgumentNullException(nameof(evidence))).Validate();
    }

    public string SourceGuid { get; }

    public string TargetGuid { get; }

    public ReferenceRelation Relation { get; }

    public ReferenceTargetState TargetState { get; }

    public ProviderEvidence Evidence { get; }

}

internal static class ProviderFactJson
{
#if RESDB_PROVIDER_VALIDATION_HARNESS
    internal static readonly AsyncLocal<Action<string>?> SerializationObserver = new();
#endif
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    public static byte[] SerializeFact(NormalizedReferenceFact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);
#if RESDB_PROVIDER_VALIDATION_HARNESS
        SerializationObserver.Value?.Invoke("fact");
#endif
        return JsonSerializer.SerializeToUtf8Bytes(fact, Options);
    }

    public static byte[] SerializeBatch(IReadOnlyList<NormalizedReferenceFact> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
#if RESDB_PROVIDER_VALIDATION_HARNESS
        SerializationObserver.Value?.Invoke("batch");
#endif
        return JsonSerializer.SerializeToUtf8Bytes(facts, Options);
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }
}

internal sealed class ProviderContractException : Exception
{
    public ProviderContractException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}
