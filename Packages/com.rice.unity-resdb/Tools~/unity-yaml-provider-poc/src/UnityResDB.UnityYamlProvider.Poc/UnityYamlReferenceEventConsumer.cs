using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class UnityYamlReferenceEventConsumer
{
    private readonly string sourceGuid;
    private readonly string sourcePath;
    private readonly ReferenceFactNormalizer normalizer;
    private readonly Action<NormalizedReferenceFact> factSink;
    private readonly Action<ReferenceDiagnostic> diagnosticSink;
    private readonly Stack<ContainerFrame> containers = new();
    private SourceDocumentIdentity? sourceDocument;
    private string? rootType;
    private int retainedReferenceScalars;

    public UnityYamlReferenceEventConsumer(
        string sourceGuid,
        string sourcePath,
        ReferenceFactNormalizer normalizer,
        Action<NormalizedReferenceFact> factSink,
        Action<ReferenceDiagnostic> diagnosticSink)
    {
        this.sourceGuid = UnityGuid.NormalizeNonZero(sourceGuid, nameof(sourceGuid));
        this.sourcePath = sourcePath ?? throw new ArgumentNullException(nameof(sourcePath));
        this.normalizer = normalizer ?? throw new ArgumentNullException(nameof(normalizer));
        this.factSink = factSink ?? throw new ArgumentNullException(nameof(factSink));
        this.diagnosticSink = diagnosticSink ?? throw new ArgumentNullException(nameof(diagnosticSink));
    }

    public int OccurrenceCount { get; private set; }

    public int FactCount { get; private set; }

    public int DiagnosticCount { get; private set; }

    public int MaximumRetainedContainerDepth { get; private set; }

    public int MaximumRetainedReferenceScalars { get; private set; }

    public void Accept(UnityYamlSyntaxEvent value)
    {
        ArgumentNullException.ThrowIfNull(value);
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
                PushSequence();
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

    private void BeginDocument(UnityYamlSyntaxEvent value)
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

    private void PushMapping(UnityYamlSyntaxEvent value)
    {
        RequireDocument();
        var location = ConsumeChildLocation();
        containers.Push(new MappingFrame(
            location.Path,
            location.RelationFieldName,
            isDocumentRoot: containers.Count == 0,
            value.StartLine,
            value.StartColumn));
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
    }

    private void PushSequence()
    {
        RequireDocument();
        var location = ConsumeChildLocation();
        containers.Push(new SequenceFrame(location.Path, location.RelationFieldName));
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

        containers.Pop();
    }

    private void AcceptScalar(UnityYamlSyntaxEvent value)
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
                new ScalarCapture(scalar, value.StartLine, value.StartColumn));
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
            return new ChildLocation(string.Empty, null);
        }

        if (containers.Peek() is SequenceFrame sequence)
        {
            var path = AppendIndex(sequence.Path, sequence.NextIndex);
            sequence.NextIndex = checked(sequence.NextIndex + 1);
            return new ChildLocation(path, sequence.RelationFieldName);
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
        return new ChildLocation(AppendKey(mapping.Path, key), key);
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
        var position = SelectPosition(mapping);
        var occurrence = new StructuredReferenceOccurrence(
            sourceGuid,
            Value(mapping.Guid),
            Value(mapping.FileId),
            Value(mapping.Type),
            ClassifyRelation(rootType, mapping.RelationFieldName),
            sourcePath,
            document,
            mapping.Path,
            position.Line,
            position.Column);
        OccurrenceCount++;
        var result = normalizer.Normalize(occurrence);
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
        else
        {
            throw new UnityYamlParseException(
                "reference_normalization_empty",
                "Reference normalization produced neither a fact nor a diagnostic.");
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

    private static ScalarCapture SelectPosition(MappingFrame mapping)
    {
        if (mapping.Guid is { } guid)
        {
            return guid;
        }

        if (mapping.FileId is { } fileId)
        {
            return fileId;
        }

        return new ScalarCapture(string.Empty, mapping.StartLine, mapping.StartColumn);
    }

    private static string? Value(ScalarCapture? capture)
    {
        return capture?.Value;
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

    private static string AppendKey(string path, string key)
    {
        if (IsSimpleFieldName(key))
        {
            return string.IsNullOrEmpty(path) ? key : path + "." + key;
        }

        return path + "[" + JsonSerializer.Serialize(key) + "]";
    }

    private static string AppendIndex(string path, long index)
    {
        return path + "[" + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]";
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
        protected ContainerFrame(string path, string? relationFieldName)
        {
            Path = path;
            RelationFieldName = relationFieldName;
        }

        public string Path { get; }

        public string? RelationFieldName { get; }
    }

    private sealed class MappingFrame : ContainerFrame
    {
        public MappingFrame(
            string path,
            string? relationFieldName,
            bool isDocumentRoot,
            long startLine,
            long startColumn)
            : base(path, relationFieldName)
        {
            IsDocumentRoot = isDocumentRoot;
            StartLine = startLine;
            StartColumn = startColumn;
        }

        public bool IsDocumentRoot { get; }

        public long StartLine { get; }

        public long StartColumn { get; }

        public string? PendingKey { get; set; }

        public ReferenceKey PendingReferenceKey { get; set; }

        public bool HasUnknownKey { get; set; }

        public bool HasComplexReferenceValue { get; set; }

        public ReferenceKey ReferenceKeys { get; set; }

        public ScalarCapture? FileId { get; private set; }

        public ScalarCapture? Guid { get; private set; }

        public ScalarCapture? Type { get; private set; }

        public int ScalarCount { get; private set; }

        public void SetScalar(ReferenceKey key, ScalarCapture value)
        {
            switch (key)
            {
                case ReferenceKey.FileId:
                    FileId = value;
                    break;
                case ReferenceKey.Guid:
                    Guid = value;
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
        public SequenceFrame(string path, string? relationFieldName)
            : base(path, relationFieldName)
        {
        }

        public long NextIndex { get; set; }
    }

    private sealed record ScalarCapture(string Value, long Line, long Column);

    [Flags]
    private enum ReferenceKey : byte
    {
        None = 0,
        FileId = 1,
        Guid = 2,
        Type = 4
    }

    private sealed record ChildLocation(string Path, string? RelationFieldName);
}
