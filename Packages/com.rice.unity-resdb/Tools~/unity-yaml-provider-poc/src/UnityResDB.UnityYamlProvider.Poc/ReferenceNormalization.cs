using System.Globalization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record StructuredReferenceOccurrence(
    string SourceGuid,
    string? TargetGuidText,
    string? TargetFileIdText,
    string? SerializedTypeText,
    ReferenceRelation Relation,
    string SourcePath,
    SourceDocumentIdentity SourceDocument,
    string FieldPath,
    long SourceLine,
    long SourceColumn);

internal sealed record ReferenceDiagnostic(
    string Code,
    ReferenceRelation Relation,
    string SourcePath,
    SourceDocumentIdentity SourceDocument,
    string FieldPath,
    long SourceLine,
    long SourceColumn,
    string? RawGuid,
    string? RawFileId,
    string? RawSerializedType);

internal sealed record ReferenceNormalizationResult(
    NormalizedReferenceFact? Fact,
    ReferenceDiagnostic? Diagnostic);

internal sealed class ReferenceFactNormalizer
{
    public ReferenceNormalizationResult Normalize(StructuredReferenceOccurrence occurrence)
    {
        ArgumentNullException.ThrowIfNull(occurrence);
        var fileId = ParseFileId(occurrence.TargetFileIdText);
        var serializedType = ParseSerializedType(occurrence.SerializedTypeText);
        string? targetGuid = null;
        var hasValidGuid = false;
        if (occurrence.TargetGuidText != null)
        {
            if (!UnityGuid.TryNormalize(
                    occurrence.TargetGuidText,
                    out var normalizedGuid,
                    out var isZero))
            {
                throw new UnityYamlParseException(
                    "invalid_guid",
                    $"Malformed GUID at {occurrence.SourcePath}:{occurrence.SourceLine}.");
            }

            if (!isZero)
            {
                targetGuid = normalizedGuid;
                hasValidGuid = true;
            }
        }

        if (!hasValidGuid)
        {
            var code = fileId.GetValueOrDefault() == 0
                ? "null_reference"
                : "local_reference_ignored";
            return new ReferenceNormalizationResult(
                null,
                CreateDiagnostic(code, occurrence));
        }

        var evidence = new ProviderEvidence(
            occurrence.SourcePath,
            occurrence.SourceDocument,
            occurrence.FieldPath,
            occurrence.SourceLine,
            occurrence.SourceColumn,
            fileId,
            serializedType,
            "unity_yaml_v1");
        return new ReferenceNormalizationResult(
            new NormalizedReferenceFact(
                occurrence.SourceGuid,
                targetGuid!,
                occurrence.Relation,
                evidence),
            null);
    }

    private static long? ParseFileId(string? value)
    {
        if (value == null)
        {
            return null;
        }

        if (!long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var parsed))
        {
            throw new UnityYamlParseException(
                "invalid_file_id",
                $"Object reference fileID is not a signed 64-bit integer: {Bounded(value)}");
        }

        return parsed;
    }

    private static int? ParseSerializedType(string? value)
    {
        if (value == null)
        {
            return null;
        }

        if (!int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var parsed))
        {
            throw new UnityYamlParseException(
                "invalid_serialized_type",
                $"Object reference type is not a signed 32-bit integer: {Bounded(value)}");
        }

        return parsed;
    }

    private static ReferenceDiagnostic CreateDiagnostic(
        string code,
        StructuredReferenceOccurrence occurrence)
    {
        return new ReferenceDiagnostic(
            code,
            occurrence.Relation,
            occurrence.SourcePath,
            occurrence.SourceDocument,
            occurrence.FieldPath,
            occurrence.SourceLine,
            occurrence.SourceColumn,
            occurrence.TargetGuidText,
            occurrence.TargetFileIdText,
            occurrence.SerializedTypeText);
    }

    private static string Bounded(string value)
    {
        const int maximumCharacters = 128;
        return value.Length <= maximumCharacters ? value : value[..maximumCharacters];
    }
}
