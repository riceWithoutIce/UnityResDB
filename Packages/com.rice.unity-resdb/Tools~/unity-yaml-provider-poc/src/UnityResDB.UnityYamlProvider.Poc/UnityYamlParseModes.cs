namespace Rice.UnityResDB.UnityYamlProvider;

internal enum UnityYamlParsePurpose
{
    ReferenceExtraction,
    StructureValidation
}

// Output options do not select acceptance rules. Existing public-to-this-assembly
// wrappers preserve their summary/fingerprint defaults independently of purpose.
internal sealed record UnityYamlDiagnosticOptions(
    bool CaptureSummary = false,
    bool CaptureFingerprint = false,
    bool RetainDocumentSummaries = false);

internal enum UnityYamlSubtreeProcessing
{
    ExtractReferences,
    ValidateOnly
}

// Metadata owned by the validator. It does not contain reference coordinates or
// materialized reference paths; the underlying YamlDotNet Scalar remains owned
// by that engine even when reference projection is suppressed.
internal readonly record struct UnityYamlValidatedEvent(
    UnityYamlSyntaxEventKind Kind,
    int DocumentIndex,
    int Depth,
    bool IsKey,
    UnityDocumentEnvelope? Envelope,
    UnityYamlSubtreeProcessing Processing = UnityYamlSubtreeProcessing.ExtractReferences);

// Keeps the outer balanced pair so either a streaming Consumer or a caller
// inspecting reference events can resume with the original depth/coordinates.
// It stores one depth, not a buffered subtree or a duplicate validation stack.
internal sealed class UnityYamlReferenceProjection(
    UnityYamlParsePurpose purpose,
    UnityYamlResourceProfile resourceProfile = UnityYamlResourceProfile.Default)
{
    private int? skippedRootDepth;

    public UnityYamlResourceProfile ResourceProfile { get; } = resourceProfile;

    public bool ShouldDeliver(UnityYamlValidatedEvent value)
    {
        if (purpose != UnityYamlParsePurpose.ReferenceExtraction) return false;
        if (skippedRootDepth is { } depth)
        {
            if (value.Depth == depth && value.Kind is
                UnityYamlSyntaxEventKind.MappingEnd or UnityYamlSyntaxEventKind.SequenceEnd)
            {
                skippedRootDepth = null;
                return true;
            }
            return false;
        }
        if (value.Processing == UnityYamlSubtreeProcessing.ValidateOnly && value.Kind is
            UnityYamlSyntaxEventKind.MappingStart or UnityYamlSyntaxEventKind.SequenceStart)
            skippedRootDepth = value.Depth;
        return true;
    }

    public void Complete()
    {
        if (skippedRootDepth != null)
            throw new UnityYamlParseException("semantic_document_state", "Value subtree did not close.");
    }
}

#if RESDB_PROVIDER_VALIDATION_HARNESS
internal readonly record struct UnityYamlValidationObservation(
    UnityYamlSyntaxEventKind Kind, int Depth, UnityYamlSubtreeProcessing Processing,
    string? ScalarValue);
#endif
