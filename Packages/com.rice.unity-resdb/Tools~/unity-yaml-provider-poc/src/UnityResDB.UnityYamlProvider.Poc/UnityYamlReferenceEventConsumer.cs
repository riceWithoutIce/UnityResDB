using System.Text.Json;
using System.Text;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class UnityYamlReferenceEventConsumer
{
    private readonly string sourceGuid;
    private readonly string sourcePath;
    private readonly ReferenceFactNormalizer normalizer;
    private readonly Action<NormalizedReferenceFact> factSink;
    private readonly Action<ReferenceDiagnostic> diagnosticSink;
    private readonly UnityYamlProviderDiagnostics? diagnostics;
    private readonly Stack<ContainerFrame> containers = new();
    private readonly Stack<MappingFrame> idleMappings = new();
    private readonly Stack<SequenceFrame> idleSequences = new();
    private readonly List<PathSegment> pathSegments = new();
    private SourceDocumentIdentity? sourceDocument;
    private string? rootType;
    private int retainedReferenceScalars;
    private int skippedValueDepth;
    private int skippedParentPathLength;

    public UnityYamlReferenceEventConsumer(
        string sourceGuid,
        string sourcePath,
        ReferenceFactNormalizer normalizer,
        Action<NormalizedReferenceFact> factSink,
        Action<ReferenceDiagnostic> diagnosticSink,
        UnityYamlProviderDiagnostics? diagnostics = null)
    {
        this.sourceGuid = UnityGuid.NormalizeNonZero(sourceGuid, nameof(sourceGuid));
        this.sourcePath = sourcePath ?? throw new ArgumentNullException(nameof(sourcePath));
        this.normalizer = normalizer ?? throw new ArgumentNullException(nameof(normalizer));
        this.factSink = factSink ?? throw new ArgumentNullException(nameof(factSink));
        this.diagnosticSink = diagnosticSink ?? throw new ArgumentNullException(nameof(diagnosticSink));
        this.diagnostics = diagnostics;
    }

    public int OccurrenceCount { get; private set; }

    public int FactCount { get; private set; }

    public int DiagnosticCount { get; private set; }

    public int MaximumRetainedContainerDepth { get; private set; }

    public int MaximumRetainedReferenceScalars { get; private set; }

    public void Accept(UnityYamlSyntaxEvent value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Accept(UnityYamlReferenceEvent.FromDiagnostic(value));
    }

    public void Accept(UnityYamlReferenceEvent value)
    {
        if (skippedValueDepth != 0)
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            SkippedValueEventCount++;
#endif
            if (value.Kind is UnityYamlSyntaxEventKind.MappingStart or UnityYamlSyntaxEventKind.SequenceStart)
                skippedValueDepth++;
            else if (value.Kind is UnityYamlSyntaxEventKind.MappingEnd or UnityYamlSyntaxEventKind.SequenceEnd)
            {
                if (--skippedValueDepth == 0)
                    pathSegments.RemoveRange(skippedParentPathLength,
                        pathSegments.Count - skippedParentPathLength);
            }
            else if (value.Kind is UnityYamlSyntaxEventKind.DocumentEnd or UnityYamlSyntaxEventKind.DocumentStart)
                throw new UnityYamlParseException("semantic_document_state", "Value subtree did not close.");
            return;
        }
        switch (value.Kind)
        {
            case UnityYamlSyntaxEventKind.StreamStart:
            case UnityYamlSyntaxEventKind.StreamEnd:
                return;
            case UnityYamlSyntaxEventKind.DocumentStart:
                BeginDocument(value);
                return;
            case UnityYamlSyntaxEventKind.DocumentEnd:
                EndDocument();
                return;
            case UnityYamlSyntaxEventKind.MappingStart:
                PushMapping(value);
                return;
            case UnityYamlSyntaxEventKind.MappingEnd:
                PopMapping();
                return;
            case UnityYamlSyntaxEventKind.SequenceStart:
                PushSequence(value);
                return;
            case UnityYamlSyntaxEventKind.SequenceEnd:
                PopSequence();
                return;
            case UnityYamlSyntaxEventKind.Scalar:
                AcceptScalar(value);
                return;
            default:
                throw new UnityYamlParseException(
                    "unsupported_normalized_event",
                    $"Unsupported normalized event: {value.Kind}");
        }
    }

    private void BeginDocument(UnityYamlReferenceEvent value)
    {
        if (sourceDocument != null || containers.Count != 0 || value.Envelope == null)
        {
            throw new UnityYamlParseException(
                "semantic_document_state",
                "Reference Provider received an invalid DocumentStart state.");
        }

        sourceDocument = new SourceDocumentIdentity(
            value.DocumentIndex,
            value.Envelope.ClassId,
            value.Envelope.Anchor,
            value.Envelope.Stripped);
        rootType = null;
    }

    private void EndDocument()
    {
        if (sourceDocument == null || containers.Count != 0)
        {
            throw new UnityYamlParseException(
                "semantic_document_state",
                "Reference Provider received DocumentEnd with open containers.");
        }

        sourceDocument = null;
        rootType = null;
    }

    private void PushMapping(UnityYamlReferenceEvent value)
    {
        RequireDocument();
        var context = ChildMaterialContext(mapping: true);
        var location = ConsumeChildLocation();
        if (BeginValueSkip(context, location, value.Processing)) return;
        var mapping = idleMappings.Count == 0 ? new MappingFrame() : idleMappings.Pop();
        mapping.Initialize(
            location.ParentPathLength,
            location.RelationFieldName,
            isDocumentRoot: containers.Count == 0,
            value.StartLine,
            value.StartColumn);
        mapping.MaterialContext = context;
        containers.Push(mapping);
        MaximumRetainedContainerDepth = Math.Max(MaximumRetainedContainerDepth, containers.Count);
    }

    private void PopMapping()
    {
        if (containers.Count == 0 || containers.Peek() is not MappingFrame mapping)
        {
            throw new UnityYamlParseException(
                "semantic_mapping_state",
                "Reference Provider received an unmatched MappingEnd.");
        }

        if (mapping.PendingKey != null)
        {
            throw new UnityYamlParseException(
                "semantic_mapping_state",
                "Reference Provider mapping ended with a pending key.");
        }

        AnalyzeMapping(mapping);
        retainedReferenceScalars -= mapping.ScalarCount;
        containers.Pop();
        RestoreParentPath(mapping);
        mapping.ClearForReuse();
        idleMappings.Push(mapping);
    }

    private void PushSequence(UnityYamlReferenceEvent value)
    {
        RequireDocument();
        var context = ChildMaterialContext(mapping: false);
        var location = ConsumeChildLocation();
        if (BeginValueSkip(context, location, value.Processing)) return;
        var sequence = idleSequences.Count == 0 ? new SequenceFrame() : idleSequences.Pop();
        sequence.Initialize(location.ParentPathLength, location.RelationFieldName);
        sequence.MaterialContext = context;
        containers.Push(sequence);
        MaximumRetainedContainerDepth = Math.Max(MaximumRetainedContainerDepth, containers.Count);
    }

    private void PopSequence()
    {
        if (containers.Count == 0 || containers.Peek() is not SequenceFrame)
        {
            throw new UnityYamlParseException(
                "semantic_sequence_state",
                "Reference Provider received an unmatched SequenceEnd.");
        }

        var sequence = (SequenceFrame)containers.Pop();
        RestoreParentPath(sequence);
        sequence.ClearForReuse();
        idleSequences.Push(sequence);
    }

    private void AcceptScalar(UnityYamlReferenceEvent value)
    {
        RequireDocument();
        var scalar = value.ScalarValue ?? throw new UnityYamlParseException(
            "semantic_scalar_missing",
            "Reference Provider requires a materialized current Scalar event.");
        if (containers.Count == 0)
        {
            throw new UnityYamlParseException(
                "semantic_scalar_state",
                "Reference Provider received a Scalar outside a container.");
        }

        if (containers.Peek() is SequenceFrame sequence)
        {
            sequence.NextIndex = checked(sequence.NextIndex + 1);
            return;
        }

        var mapping = (MappingFrame)containers.Peek();
        if (value.IsKey)
        {
            if (mapping.PendingKey != null)
            {
                throw new UnityYamlParseException(
                    "semantic_mapping_state",
                    "Reference Provider received consecutive mapping keys.");
            }

            mapping.PendingKey = scalar;
            mapping.PendingReferenceKey = ClassifyReferenceKey(scalar);
            if (mapping.PendingReferenceKey != ReferenceKey.None)
            {
                diagnostics?.RecordReferenceCandidateField();
                if ((mapping.ReferenceKeys & mapping.PendingReferenceKey) != 0)
                    throw new UnityYamlParseException("duplicate_key",
                        "Object-reference fields must be unique within their mapping.");
                mapping.ReferenceKeys |= mapping.PendingReferenceKey;
            }
            else
            {
                mapping.HasUnknownKey = true;
            }

            if (mapping.IsDocumentRoot && rootType == null)
            {
                rootType = scalar;
            }

            return;
        }

        if (mapping.PendingKey == null)
        {
            throw new UnityYamlParseException(
                "semantic_mapping_state",
                "Reference Provider received a mapping value without a key.");
        }

        if (mapping.PendingReferenceKey != ReferenceKey.None)
        {
            mapping.SetScalar(
                mapping.PendingReferenceKey,
                scalar, value.StartLine, value.StartColumn);
            retainedReferenceScalars++;
            MaximumRetainedReferenceScalars = Math.Max(
                MaximumRetainedReferenceScalars,
                retainedReferenceScalars);
        }

        mapping.PendingKey = null;
        mapping.PendingReferenceKey = ReferenceKey.None;
    }

    private ChildLocation ConsumeChildLocation()
    {
        if (containers.Count == 0)
        {
            return new ChildLocation(0, null);
        }

        if (containers.Peek() is SequenceFrame sequence)
        {
            var parentPathLength = pathSegments.Count;
            pathSegments.Add(new PathSegment(null, sequence.NextIndex));
            sequence.NextIndex = checked(sequence.NextIndex + 1);
            return new ChildLocation(parentPathLength, sequence.RelationFieldName);
        }

        var mapping = (MappingFrame)containers.Peek();
        var key = mapping.PendingKey ?? throw new UnityYamlParseException(
            "semantic_mapping_state",
            "Reference Provider received a container value without a mapping key.");
        if (mapping.PendingReferenceKey != ReferenceKey.None)
        {
            mapping.HasComplexReferenceValue = true;
        }

        mapping.PendingKey = null;
        mapping.PendingReferenceKey = ReferenceKey.None;
        var parentLength = pathSegments.Count;
        pathSegments.Add(new PathSegment(key, 0));
        if (mapping.MaterialContext == UnityYamlMaterialContext.LegacyTextureCollection && key == "data")
            pathSegments.Add(new PathSegment(null, mapping.NextLegacyEntryIndex++));
        return new ChildLocation(parentLength, key);
    }

    private UnityYamlMaterialContext ChildMaterialContext(bool mapping) =>
        UnityYamlMaterialSemantics.Child(
            containers.Count == 0 ? UnityYamlMaterialContext.Other : containers.Peek().MaterialContext,
            containers.Count > 0 && containers.Peek() is MappingFrame parent ? parent.PendingKey : null,
            containers.Count == 0, RequireDocument().ClassId, mapping);

    private bool BeginValueSkip(UnityYamlMaterialContext context, ChildLocation location,
        UnityYamlSubtreeProcessing processing)
    {
        // Validated reference events carry opt-in policy metadata. Diagnostic
        // compatibility input still uses the original Material context policy.
        if (processing != UnityYamlSubtreeProcessing.ValidateOnly &&
            UnityYamlMaterialSemantics.Processing(context) != UnityYamlSubtreeProcessing.ValidateOnly) return false;
        skippedValueDepth = 1;
        skippedParentPathLength = location.ParentPathLength;
        return true;
    }

    private void AnalyzeMapping(MappingFrame mapping)
    {
        if (mapping.HasUnknownKey ||
            (mapping.ReferenceKeys & (ReferenceKey.Guid | ReferenceKey.FileId)) == 0)
        {
            return;
        }

        if (mapping.HasComplexReferenceValue)
        {
            throw new UnityYamlParseException(
                "invalid_object_reference",
                $"Object reference at {sourcePath}:{mapping.StartLine} contains a non-Scalar value.");
        }

        var document = RequireDocument();
        var occurrence = new StructuredReferenceOccurrence(
            sourceGuid,
            mapping.Guid,
            mapping.FileId,
            mapping.Type,
            ClassifyRelation(rootType, mapping.RelationFieldName),
            sourcePath,
            document,
            RenderPath(),
            mapping.SelectedLine,
            mapping.SelectedColumn);
        OccurrenceCount++;
        var result = normalizer.Normalize(in occurrence);
        result.EnsureValid();
        if (result.Fact != null)
        {
            FactCount++;
            factSink(result.Fact);
        }
        else if (result.Diagnostic != null)
        {
            DiagnosticCount++;
            diagnosticSink(result.Diagnostic);
        }
    }

    private SourceDocumentIdentity RequireDocument()
    {
        return sourceDocument ?? throw new UnityYamlParseException(
            "semantic_document_state",
            "Reference Provider received content outside a Unity document.");
    }

    private static ReferenceRelation ClassifyRelation(string? documentRoot, string? fieldName)
    {
        if (string.Equals(documentRoot, "Material", StringComparison.Ordinal) &&
            string.Equals(fieldName, "m_Shader", StringComparison.Ordinal))
        {
            return ReferenceRelation.MaterialShader;
        }

        if (string.Equals(documentRoot, "MonoBehaviour", StringComparison.Ordinal) &&
            string.Equals(fieldName, "m_Script", StringComparison.Ordinal))
        {
            return ReferenceRelation.ComponentScript;
        }

        if (fieldName is "m_SourcePrefab" or "m_CorrespondingSourceObject")
        {
            return ReferenceRelation.PrefabSource;
        }

        return ReferenceRelation.SerializedReference;
    }

    private static ReferenceKey ClassifyReferenceKey(string value)
    {
        return value switch
        {
            "fileID" => ReferenceKey.FileId,
            "guid" => ReferenceKey.Guid,
            "type" => ReferenceKey.Type,
            _ => ReferenceKey.None
        };
    }

    private void RestoreParentPath(ContainerFrame frame)
    {
        pathSegments.RemoveRange(frame.ParentPathLength,
            pathSegments.Count - frame.ParentPathLength);
    }

    public int PathMaterializationCount { get; private set; }

    public int SkippedValueEventCount { get; private set; }

    private string RenderPath()
    {
        PathMaterializationCount++;
        var path = new StringBuilder();
        foreach (var segment in pathSegments)
        {
            if (segment.Key == null)
            {
                path.Append('[').Append(segment.Index.ToString(
                    System.Globalization.CultureInfo.InvariantCulture)).Append(']');
            }
            else if (IsSimpleFieldName(segment.Key))
            {
                if (path.Length > 0) path.Append('.');
                path.Append(segment.Key);
            }
            else
            {
                path.Append('[').Append(JsonSerializer.Serialize(segment.Key)).Append(']');
            }
        }
        return path.ToString();
    }

    private static bool IsSimpleFieldName(string value)
    {
        if (value.Length == 0 || !(char.IsAsciiLetter(value[0]) || value[0] == '_'))
        {
            return false;
        }

        for (var index = 1; index < value.Length; index++)
        {
            if (!(char.IsAsciiLetterOrDigit(value[index]) || value[index] == '_'))
            {
                return false;
            }
        }

        return true;
    }

    private abstract class ContainerFrame
    {
        protected ContainerFrame()
        {
        }

        public int ParentPathLength { get; private set; }

        public string? RelationFieldName { get; private set; }

        public UnityYamlMaterialContext MaterialContext { get; set; }

        protected void InitializeBase(int parentPathLength, string? relationFieldName)
        {
            ParentPathLength = parentPathLength;
            RelationFieldName = relationFieldName;
        }

        protected void ClearBase()
        {
            ParentPathLength = 0;
            RelationFieldName = null;
            MaterialContext = UnityYamlMaterialContext.Other;
        }
    }

    private sealed class MappingFrame : ContainerFrame
    {
        public MappingFrame()
        {
        }

        public bool IsDocumentRoot { get; private set; }

        public long StartLine { get; private set; }

        public long SelectedLine { get; private set; }

        public long SelectedColumn { get; private set; }

        public string? PendingKey { get; set; }

        public ReferenceKey PendingReferenceKey { get; set; }

        public bool HasUnknownKey { get; set; }

        public bool HasComplexReferenceValue { get; set; }

        public ReferenceKey ReferenceKeys { get; set; }

        public string? FileId { get; private set; }

        public string? Guid { get; private set; }

        public string? Type { get; private set; }

        public int ScalarCount { get; private set; }

        public int NextLegacyEntryIndex { get; set; }

        public void Initialize(
            int parentPathLength,
            string? relationFieldName,
            bool isDocumentRoot,
            long startLine,
            long startColumn)
        {
            InitializeBase(parentPathLength, relationFieldName);
            IsDocumentRoot = isDocumentRoot;
            StartLine = startLine;
            SelectedLine = startLine;
            SelectedColumn = startColumn;
            PendingKey = null;
            PendingReferenceKey = ReferenceKey.None;
            HasUnknownKey = false;
            HasComplexReferenceValue = false;
            ReferenceKeys = ReferenceKey.None;
            FileId = null;
            Guid = null;
            Type = null;
            ScalarCount = 0;
            NextLegacyEntryIndex = 0;
        }

        public void ClearForReuse()
        {
            IsDocumentRoot = false;
            StartLine = 0;
            SelectedLine = 0;
            SelectedColumn = 0;
            PendingKey = null;
            PendingReferenceKey = ReferenceKey.None;
            HasUnknownKey = false;
            HasComplexReferenceValue = false;
            ReferenceKeys = ReferenceKey.None;
            FileId = null;
            Guid = null;
            Type = null;
            ScalarCount = 0;
            NextLegacyEntryIndex = 0;
            ClearBase();
        }

        public void SetScalar(ReferenceKey key, string value, long line, long column)
        {
            switch (key)
            {
                case ReferenceKey.FileId:
                    FileId = value;
                    // Keys are observed before values. Captured GUID text, including
                    // an empty or zero GUID, is the position-priority state.
                    if (Guid == null)
                    {
                        SelectedLine = line;
                        SelectedColumn = column;
                    }
                    break;
                case ReferenceKey.Guid:
                    Guid = value;
                    SelectedLine = line;
                    SelectedColumn = column;
                    break;
                case ReferenceKey.Type:
                    Type = value;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(key), key, null);
            }

            ScalarCount++;
        }
    }

    private sealed class SequenceFrame : ContainerFrame
    {
        public SequenceFrame()
        {
        }

        public long NextIndex { get; set; }

        public void Initialize(int parentPathLength, string? relationFieldName)
        {
            InitializeBase(parentPathLength, relationFieldName);
            NextIndex = 0;
        }

        public void ClearForReuse()
        {
            NextIndex = 0;
            ClearBase();
        }
    }

    [Flags]
    private enum ReferenceKey : byte
    {
        None = 0,
        FileId = 1,
        Guid = 2,
        Type = 4
    }

    private readonly record struct PathSegment(string? Key, long Index);

    private readonly record struct ChildLocation(int ParentPathLength, string? RelationFieldName);
}
