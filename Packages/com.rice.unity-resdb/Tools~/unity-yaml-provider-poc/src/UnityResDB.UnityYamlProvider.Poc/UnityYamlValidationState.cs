

namespace Rice.UnityResDB.UnityYamlProvider;

// Owns Unity document/container validation. Context meaning belongs to the shared
// semantic policy; no reference event, path or Fact is constructed here.
internal sealed class UnityYamlValidationState(UnityYamlResourceProfile resourceProfile = UnityYamlResourceProfile.Default)
{
#if RESDB_PROVIDER_VALIDATION_HARNESS
    internal static readonly AsyncLocal<Action<FrameSnapshot>?> FrameObserver = new();
    internal sealed record FrameSnapshot(int Created, int Reused, int ActivePeak,
        int IdlePeak, int Discarded, int MaximumIdleKeyCapacity, bool IdleCleared,
        int ClearedFrames, int MaximumDiscardedKeyCapacity);
    private readonly bool observeFrames = FrameObserver.Value != null;
    private int frameCreated = 0, frameReused = 0, frameActivePeak = 0, frameIdlePeak = 0, frameDiscarded = 0, frameMaximumIdleCapacity = 0;
    private bool frameIdleCleared = true;
    private int frameCleared = 0, frameMaximumDiscardedCapacity = 0;
#endif
    private readonly Stack<UnityYamlSyntaxEventKind> containers = new Stack<UnityYamlSyntaxEventKind>();
    private readonly Stack<UnityYamlMaterialContext> materialContexts = new Stack<UnityYamlMaterialContext>();
    private readonly Stack<MappingFrame> mappings = new Stack<MappingFrame>();
    private readonly Stack<MappingFrame> idleMappingFrames = new Stack<MappingFrame>();
    private readonly Stack<UnityYamlAnimationContext>? animationContexts =
        resourceProfile == UnityYamlResourceProfile.ValueDenseCandidate ? new() : null;
    private DocumentContext? document;
    private int documentIndex = -1;

    public DocumentContext? CompletedDocument { get; private set; }

    public UnityYamlValidatedEvent Accept(UnityYamlSyntaxInput current, UnityEnvelopeTextReader envelopeReader)
    {
        var value = current;
        CompletedDocument = null;
        UnityYamlValidatedEvent normalized;
        switch (current.Kind)
        {
            case UnityYamlRawEventKind.StreamStart:
                normalized = CreateSimple(
                    UnityYamlSyntaxEventKind.StreamStart,
                    value,
                    documentIndex,
                    containers.Count);
                break;
            case UnityYamlRawEventKind.StreamEnd:
                if (document != null || containers.Count != 0 || mappings.Count != 0)
                {
                    throw new UnityYamlParseException(
                        "unbalanced_stream",
                        "YAML stream ended with an open Unity document or container.");
                }

                if (documentIndex < 0)
                {
                    throw new UnityYamlParseException(
                        "unity_document_required",
                        "Unity YAML Provider input contains no document.");
                }

                if (envelopeReader.PendingEnvelopeCount != 0)
                {
                    throw new UnityYamlParseException(
                        "unmatched_unity_envelope",
                        "A Unity document envelope was not matched to a YAML document.");
                }

                normalized = CreateSimple(
                    UnityYamlSyntaxEventKind.StreamEnd,
                    value,
                    documentIndex,
                    containers.Count);
                break;
            case UnityYamlRawEventKind.DocumentStart:
                if (document != null || containers.Count != 0 || mappings.Count != 0)
                {
                    throw new UnityYamlParseException(
                        "unbalanced_document_start",
                        "A Unity document started before the previous document closed.");
                }

                if (!envelopeReader.TryDequeueEnvelope(out var envelope) || envelope == null)
                {
                    throw new UnityYamlParseException(
                        "unity_document_envelope_required",
                        "Every Unity YAML document requires a !u! class and anchor envelope.");
                }

                documentIndex++;
                document = new DocumentContext(documentIndex, envelope);
                normalized = CreateSimple(
                    UnityYamlSyntaxEventKind.DocumentStart,
                    value,
                    documentIndex,
                    containers.Count,
                    envelope);
                break;
            case UnityYamlRawEventKind.DocumentEnd:
                if (document == null)
                {
                    throw new UnityYamlParseException(
                        "document_end_without_start",
                        "Unity YAML document ended without a matching start.");
                }

                if (containers.Count != 0 || mappings.Count != 0)
                {
                    throw new UnityYamlParseException(
                        "unbalanced_document",
                        $"Document {documentIndex} ended with open containers.");
                }

                if (!document.RootMappingSeen ||
                    document.RootKeyCount != 1 ||
                    string.IsNullOrWhiteSpace(document.RootType))
                {
                    throw new UnityYamlParseException(
                        "invalid_unity_document_root",
                        $"Unity document {documentIndex} must contain one root mapping key.");
                }

                normalized = CreateSimple(
                    UnityYamlSyntaxEventKind.DocumentEnd,
                    value,
                    documentIndex,
                    containers.Count);
                CompletedDocument = document;
                document = null;
                break;
            case UnityYamlRawEventKind.MappingStart:
                {
                    var currentDocument = RequireDocument(document);
                    var materialContext = ChildMaterialContext(mappings, containers,
                        materialContexts, currentDocument, mapping: true);
                    var animationContext = ChildAnimationContext(currentDocument, mapping: true);
                    var isRoot = BeginContainerNode(mappings, containers, currentDocument);
                    ValidateNodeMetadata(value, currentDocument.Envelope, isRoot, documentIndex);
                    if (isRoot)
                    {
                        currentDocument.RootMappingSeen = true;
                    }

                    normalized = CreateNode(
                        UnityYamlSyntaxEventKind.MappingStart,
                        value,
                        documentIndex,
                        containers.Count);
                    containers.Push(UnityYamlSyntaxEventKind.MappingStart);
                    materialContexts.Push(materialContext);
                    animationContexts?.Push(animationContext);
                    var frame = idleMappingFrames.Count > 0
                        ? idleMappingFrames.Pop().Reset(containers.Count, isRoot, materialContext)
                        : new MappingFrame(containers.Count, isRoot, materialContext);
                    mappings.Push(frame);
#if RESDB_PROVIDER_VALIDATION_HARNESS
                    if (observeFrames) {
                        if (frame.WasReused) frameReused++; else frameCreated++;
                        frameActivePeak = Math.Max(frameActivePeak, mappings.Count);
                        frameIdlePeak = Math.Max(frameIdlePeak, idleMappingFrames.Count);
                    }
#endif
                    break;
                }
            case UnityYamlRawEventKind.MappingEnd:
                {
                    if (containers.Count == 0 ||
                        containers.Peek() != UnityYamlSyntaxEventKind.MappingStart ||
                        mappings.Count == 0)
                    {
                        throw new UnityYamlParseException(
                            "unbalanced_mapping",
                            $"Unexpected mapping end in document {documentIndex}.");
                    }

                    var mapping = mappings.Pop();
                    if (!mapping.ExpectingKey)
                    {
                        throw new UnityYamlParseException(
                            "mapping_value_missing",
                            $"Mapping in document {documentIndex} ended without a value.");
                    }

                    containers.Pop();
                    materialContexts.Pop();
                    animationContexts?.Pop();
                    var keyCapacity = mapping.Keys.EnsureCapacity(0);
                    mapping.ResetForIdle();
#if RESDB_PROVIDER_VALIDATION_HARNESS
                    if (observeFrames)
                    {
                        frameCleared++;
                        frameIdleCleared &= mapping.Depth == 0 && !mapping.IsDocumentRoot &&
                            mapping.ExpectingKey && mapping.PendingKey == null &&
                            mapping.MaterialContext == UnityYamlMaterialContext.Other && mapping.Keys.Count == 0;
                    }
#endif
                    if (keyCapacity <= 521)
                    {
#if RESDB_PROVIDER_VALIDATION_HARNESS
                        if (observeFrames) frameMaximumIdleCapacity = Math.Max(frameMaximumIdleCapacity, keyCapacity);
#endif
                        idleMappingFrames.Push(mapping);
#if RESDB_PROVIDER_VALIDATION_HARNESS
                        if (observeFrames) frameIdlePeak = Math.Max(frameIdlePeak, idleMappingFrames.Count);
#endif
                    }
#if RESDB_PROVIDER_VALIDATION_HARNESS
                    else if (observeFrames)
                    {
                        frameDiscarded++;
                        frameMaximumDiscardedCapacity = Math.Max(frameMaximumDiscardedCapacity, keyCapacity);
                    }
#endif
                    normalized = CreateSimple(
                        UnityYamlSyntaxEventKind.MappingEnd,
                        value,
                        documentIndex,
                        containers.Count);
                    break;
                }
            case UnityYamlRawEventKind.SequenceStart:
                {
                    var currentDocument = RequireDocument(document);
                    var materialContext = ChildMaterialContext(mappings, containers,
                        materialContexts, currentDocument, mapping: false);
                    var animationContext = ChildAnimationContext(currentDocument, mapping: false);
                    var isRoot = BeginContainerNode(mappings, containers, currentDocument);
                    if (isRoot)
                    {
                        throw new UnityYamlParseException(
                            "unity_root_mapping_required",
                            $"Unity document {documentIndex} root cannot be a sequence.");
                    }

                    ValidateNodeMetadata(value, currentDocument.Envelope, false, documentIndex);
                    normalized = CreateNode(
                        UnityYamlSyntaxEventKind.SequenceStart,
                        value,
                        documentIndex,
                        containers.Count);
                    containers.Push(UnityYamlSyntaxEventKind.SequenceStart);
                    materialContexts.Push(materialContext);
                    animationContexts?.Push(animationContext);
                    break;
                }
            case UnityYamlRawEventKind.SequenceEnd:
                if (containers.Count == 0 ||
                    containers.Peek() != UnityYamlSyntaxEventKind.SequenceStart)
                {
                    throw new UnityYamlParseException(
                        "unbalanced_sequence",
                        $"Unexpected sequence end in document {documentIndex}.");
                }

                containers.Pop();
                materialContexts.Pop();
                animationContexts?.Pop();
                normalized = CreateSimple(
                    UnityYamlSyntaxEventKind.SequenceEnd,
                    value,
                    documentIndex,
                    containers.Count);
                break;
            case UnityYamlRawEventKind.AnchorAlias:
                throw new UnityYamlParseException(
                    "alias_not_supported",
                    $"Aliases are not supported in document {documentIndex}.");
            case UnityYamlRawEventKind.Scalar:
                {
                    var currentDocument = RequireDocument(document);
                    var isRoot = containers.Count == 0 && !currentDocument.RootNodeSeen;
                    if (isRoot)
                    {
                        throw new UnityYamlParseException(
                            "unity_root_mapping_required",
                            $"Unity document {documentIndex} root cannot be a scalar.");
                    }

                    ValidateNodeMetadata(value, currentDocument.Envelope, false, documentIndex);
                    var isKey = false;
                    var scalarMapping = mappings.Count > 0 && mappings.Peek().Depth == containers.Count
                        ? mappings.Peek() : null;
                    if (resourceProfile == UnityYamlResourceProfile.ValueDenseCandidate)
                        UnityYamlAnimationSemantics.Scalar(
                            animationContexts is not { Count: > 0 } ? UnityYamlAnimationContext.Other : animationContexts.Peek(),
                            scalarMapping?.ExpectingKey ?? false, scalarMapping?.PendingKey, value.ScalarValue!);
                    if (mappings.Count > 0 && mappings.Peek().Depth == containers.Count)
                    {
                        var mapping = mappings.Peek();
                        isKey = mapping.ExpectingKey;
                        if (isKey)
                        {
                            if (string.Equals(value.ScalarValue!, "<<", StringComparison.Ordinal))
                            {
                                throw new UnityYamlParseException(
                                    "merge_key_not_supported",
                                    $"Merge keys are not supported in document {documentIndex}.");
                            }

                            if (!UnityYamlMaterialSemantics.AllowsRepeatedKey(
                                    mapping.MaterialContext, value.ScalarValue!) &&
                                !mapping.Keys.Add(value.ScalarValue!))
                            {
                                throw new UnityYamlParseException(
                                    "duplicate_key",
                                    $"Duplicate mapping key '{Bounded(value.ScalarValue!)}' in document {documentIndex}.");
                            }

                            if (mapping.IsDocumentRoot)
                            {
                                currentDocument.RootKeyCount++;
                                currentDocument.RootType ??= value.ScalarValue!;
                            }

                            mapping.ExpectingKey = false;
                            mapping.PendingKey = value.ScalarValue!;
                        }
                        else
                        {
                            mapping.ExpectingKey = true;
                            mapping.PendingKey = null;
                        }
                    }

                    normalized = new UnityYamlValidatedEvent(
                        UnityYamlSyntaxEventKind.Scalar,
                        documentIndex,
                        containers.Count,
                        isKey,
                        null);
                    break;
                }
            default:
                throw new UnityYamlParseException(
                    "unsupported_parser_event",
                    $"Unsupported YamlDotNet event: {current.UnsupportedEventIdentity}");
        }
        return normalized with
        {
            Processing = animationContexts is { Count: > 0 } && UnityYamlAnimationSemantics.IsPayload(animationContexts.Peek())
                ? UnityYamlSubtreeProcessing.ValidateOnly
                : UnityYamlMaterialSemantics.Processing(materialContexts.Count == 0
                    ? UnityYamlMaterialContext.Other : materialContexts.Peek())
        };
    }

    public void Complete()
    {
        if (document != null || containers.Count != 0 || mappings.Count != 0)
            throw new UnityYamlParseException("unbalanced_stream",
                "YAML parser stopped with an open Unity document or container.");
#if RESDB_PROVIDER_VALIDATION_HARNESS
        if (observeFrames) FrameObserver.Value?.Invoke(new(frameCreated, frameReused,
            frameActivePeak, frameIdlePeak, frameDiscarded, frameMaximumIdleCapacity, frameIdleCleared,
            frameCleared, frameMaximumDiscardedCapacity));
#endif
    }

    private static DocumentContext RequireDocument(DocumentContext? document)
    {
        return document ?? throw new UnityYamlParseException(
            "unity_document_envelope_required",
            "YAML content appeared outside a Unity document envelope.");
    }

    private UnityYamlAnimationContext ChildAnimationContext(DocumentContext current, bool mapping)
    {
        if (resourceProfile != UnityYamlResourceProfile.ValueDenseCandidate) return UnityYamlAnimationContext.Other;
        var key = mappings.Count > 0 && mappings.Peek().Depth == containers.Count
            ? mappings.Peek().PendingKey : null;
        return UnityYamlAnimationSemantics.Child(
            animationContexts is not { Count: > 0 } ? UnityYamlAnimationContext.Other : animationContexts.Peek(),
            key, containers.Count == 0, current.Envelope.ClassId, mapping);
    }

    private static UnityYamlMaterialContext ChildMaterialContext(
        Stack<MappingFrame> mappings, Stack<UnityYamlSyntaxEventKind> containers,
        Stack<UnityYamlMaterialContext> contexts, DocumentContext document, bool mapping)
    {
        var key = mappings.Count > 0 && mappings.Peek().Depth == containers.Count
            ? mappings.Peek().PendingKey : null;
        return UnityYamlMaterialSemantics.Child(
            contexts.Count == 0 ? UnityYamlMaterialContext.Other : contexts.Peek(),
            key, containers.Count == 0, document.Envelope.ClassId, mapping);
    }

    private static bool BeginContainerNode(
        Stack<MappingFrame> mappings,
        Stack<UnityYamlSyntaxEventKind> containers,
        DocumentContext document)
    {
        var isRoot = containers.Count == 0 && !document.RootNodeSeen;
        document.RootNodeSeen = true;
        if (mappings.Count > 0 && mappings.Peek().Depth == containers.Count)
        {
            var parent = mappings.Peek();
            if (parent.ExpectingKey)
            {
                throw new UnityYamlParseException(
                    "complex_mapping_key_not_supported",
                    "Complex mapping keys are not supported by Parser v1.");
            }

            parent.ExpectingKey = true;
            parent.PendingKey = null;
        }

        return isRoot;
    }

    private static void ValidateNodeMetadata(
        UnityYamlSyntaxInput value,
        UnityDocumentEnvelope envelope,
        bool isDocumentRoot,
        int documentIndex)
    {
        var anchor = value.Anchor;
        if (!isDocumentRoot && anchor != null)
        {
            throw new UnityYamlParseException(
                "data_anchor_not_supported",
                $"Data anchors are not supported in document {documentIndex}.");
        }

        if (!isDocumentRoot)
        {
            return;
        }

        if (!string.Equals(
                anchor,
                envelope.Anchor.ToString(System.Globalization.CultureInfo.InvariantCulture),
                StringComparison.Ordinal))
        {
            throw new UnityYamlParseException(
                "unity_anchor_mismatch",
                $"Unity document {documentIndex} anchor does not match its envelope.");
        }

        var tag = value.Tag;
        var classId = envelope.ClassId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (tag == null ||
            !(tag.EndsWith(':' + classId, StringComparison.Ordinal) ||
              tag.EndsWith('!' + classId, StringComparison.Ordinal)))
        {
            throw new UnityYamlParseException(
                "unity_class_tag_mismatch",
                $"Unity document {documentIndex} tag does not match class ID {classId}.");
        }
    }

    private static UnityYamlValidatedEvent CreateSimple(
        UnityYamlSyntaxEventKind kind, UnityYamlSyntaxInput value, int documentIndex,
        int depth, UnityDocumentEnvelope? envelope = null) =>
        new(kind, documentIndex, depth, false, envelope);

    private static UnityYamlValidatedEvent CreateNode(
        UnityYamlSyntaxEventKind kind, UnityYamlSyntaxInput value, int documentIndex, int depth) =>
        CreateSimple(kind, value, documentIndex, depth);

    private static string Bounded(string value)
    {
        const int maximumDiagnosticCharacters = 256;
        return value.Length <= maximumDiagnosticCharacters
            ? value
            : value[..maximumDiagnosticCharacters];
    }

    private sealed class MappingFrame
    {
        public MappingFrame(int depth, bool isDocumentRoot, UnityYamlMaterialContext materialContext)
        {
            Reset(depth, isDocumentRoot, materialContext);
#if RESDB_PROVIDER_VALIDATION_HARNESS
            WasReused = false;
#endif
        }

        public int Depth { get; private set; }

        public bool IsDocumentRoot { get; private set; }

        public bool ExpectingKey { get; set; } = true;

        public string? PendingKey { get; set; }

        public UnityYamlMaterialContext MaterialContext { get; private set; }

        public HashSet<string> Keys { get; } = new(StringComparer.Ordinal);

#if RESDB_PROVIDER_VALIDATION_HARNESS
        public bool WasReused { get; private set; }
#endif

        public MappingFrame Reset(int depth, bool isDocumentRoot, UnityYamlMaterialContext materialContext)
        {
            Depth = depth;
            IsDocumentRoot = isDocumentRoot;
            ExpectingKey = true;
            PendingKey = null;
            MaterialContext = materialContext;
            Keys.Clear();
#if RESDB_PROVIDER_VALIDATION_HARNESS
            WasReused = true;
#endif
            return this;
        }

        public void ResetForIdle()
        {
            Depth = 0;
            IsDocumentRoot = false;
            MaterialContext = UnityYamlMaterialContext.Other;
            ExpectingKey = true;
            PendingKey = null;
            Keys.Clear();
#if RESDB_PROVIDER_VALIDATION_HARNESS
            WasReused = false;
#endif
        }
    }

    internal sealed class DocumentContext
    {
        public DocumentContext(int documentIndex, UnityDocumentEnvelope envelope)
        {
            DocumentIndex = documentIndex;
            Envelope = envelope;
        }

        public int DocumentIndex { get; }

        public UnityDocumentEnvelope Envelope { get; }

        public bool RootNodeSeen { get; set; }

        public bool RootMappingSeen { get; set; }

        public int RootKeyCount { get; set; }

        public string? RootType { get; set; }
    }
}
