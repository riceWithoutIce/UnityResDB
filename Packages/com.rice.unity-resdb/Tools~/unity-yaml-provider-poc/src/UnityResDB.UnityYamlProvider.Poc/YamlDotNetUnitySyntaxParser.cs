using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class YamlDotNetUnitySyntaxParser
{
    public static string CandidateVersion
    {
        get
        {
            var assembly = typeof(Parser).Assembly;
            return assembly.GetCustomAttributes(
                    typeof(System.Reflection.AssemblyInformationalVersionAttribute),
                    inherit: false)
                .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
                .SingleOrDefault()?.InformationalVersion ??
                assembly.GetName().Version?.ToString() ??
                "unknown";
        }
    }

    public UnityYamlParseOutcome Parse(
        TextReader source,
        Action<UnityYamlSyntaxEvent>? eventSink,
        CancellationToken cancellationToken,
        bool captureDiagnosticFingerprint = true,
        bool retainDocumentSummaries = true)
    {
        ArgumentNullException.ThrowIfNull(source);
        using var summary = new UnityYamlParseSummaryBuilder(
            captureDiagnosticFingerprint,
            retainDocumentSummaries);
        try
        {
            using var envelopeReader = new UnityEnvelopeTextReader(source, leaveOpen: true);
            var parser = new Parser(envelopeReader);
            var containers = new Stack<UnityYamlSyntaxEventKind>();
            var mappings = new Stack<MappingFrame>();
            DocumentContext? document = null;
            var documentIndex = -1;

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!parser.MoveNext())
                {
                    break;
                }

                cancellationToken.ThrowIfCancellationRequested();
                var current = parser.Current ?? throw new UnityYamlParseException(
                    "missing_parser_event",
                    "YamlDotNet returned a null parser event.");
                UnityYamlSyntaxEvent normalized;
                switch (current)
                {
                    case StreamStart value:
                        normalized = CreateSimple(
                            UnityYamlSyntaxEventKind.StreamStart,
                            value,
                            documentIndex,
                            containers.Count);
                        break;
                    case StreamEnd value:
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
                    case DocumentStart value:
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
                    case DocumentEnd value:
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
                        summary.CompleteDocument(
                            documentIndex,
                            document.Envelope.ClassId,
                            document.Envelope.Anchor,
                            document.Envelope.Stripped,
                            document.Envelope.SourceLine,
                            document.RootType);
                        document = null;
                        break;
                    case MappingStart value:
                        {
                            var currentDocument = RequireDocument(document);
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
                                containers.Count,
                                value.Style.ToString());
                            containers.Push(UnityYamlSyntaxEventKind.MappingStart);
                            mappings.Push(new MappingFrame(containers.Count, isRoot));
                            break;
                        }
                    case MappingEnd value:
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
                            normalized = CreateSimple(
                                UnityYamlSyntaxEventKind.MappingEnd,
                                value,
                                documentIndex,
                                containers.Count);
                            break;
                        }
                    case SequenceStart value:
                        {
                            var currentDocument = RequireDocument(document);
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
                                containers.Count,
                                value.Style.ToString());
                            containers.Push(UnityYamlSyntaxEventKind.SequenceStart);
                            break;
                        }
                    case SequenceEnd value:
                        if (containers.Count == 0 ||
                            containers.Peek() != UnityYamlSyntaxEventKind.SequenceStart)
                        {
                            throw new UnityYamlParseException(
                                "unbalanced_sequence",
                                $"Unexpected sequence end in document {documentIndex}.");
                        }

                        containers.Pop();
                        normalized = CreateSimple(
                            UnityYamlSyntaxEventKind.SequenceEnd,
                            value,
                            documentIndex,
                            containers.Count);
                        break;
                    case AnchorAlias:
                        throw new UnityYamlParseException(
                            "alias_not_supported",
                            $"Aliases are not supported in document {documentIndex}.");
                    case Scalar value:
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
                            if (mappings.Count > 0 && mappings.Peek().Depth == containers.Count)
                            {
                                var mapping = mappings.Peek();
                                isKey = mapping.ExpectingKey;
                                if (isKey)
                                {
                                    if (string.Equals(value.Value, "<<", StringComparison.Ordinal))
                                    {
                                        throw new UnityYamlParseException(
                                            "merge_key_not_supported",
                                            $"Merge keys are not supported in document {documentIndex}.");
                                    }

                                    if (!mapping.Keys.Add(value.Value))
                                    {
                                        throw new UnityYamlParseException(
                                            "duplicate_key",
                                            $"Duplicate mapping key '{Bounded(value.Value)}' in document {documentIndex}.");
                                    }

                                    if (mapping.IsDocumentRoot)
                                    {
                                        currentDocument.RootKeyCount++;
                                        currentDocument.RootType ??= value.Value;
                                    }

                                    mapping.ExpectingKey = false;
                                }
                                else
                                {
                                    mapping.ExpectingKey = true;
                                }
                            }

                            normalized = new UnityYamlSyntaxEvent(
                                UnityYamlSyntaxEventKind.Scalar,
                                documentIndex,
                                containers.Count,
                                value.Style.ToString(),
                                Normalize(value.Tag.ToString()),
                                Normalize(value.Anchor.ToString()),
                                isKey,
                                value.Value,
                                value.Value.Length,
                                captureDiagnosticFingerprint ? HashScalar(value.Value) : null,
                                value.Start.Line,
                                value.Start.Column,
                                value.End.Line,
                                value.End.Column,
                                null);
                            break;
                        }
                    default:
                        throw new UnityYamlParseException(
                            "unsupported_parser_event",
                            $"Unsupported YamlDotNet event: {current.GetType().FullName}");
                }

                summary.Accept(normalized);
                eventSink?.Invoke(normalized);
            }

            if (document != null || containers.Count != 0 || mappings.Count != 0)
            {
                throw new UnityYamlParseException(
                    "unbalanced_stream",
                    "YAML parser stopped with an open Unity document or container.");
            }

            return UnityYamlParseOutcome.Passed(summary.Complete());
        }
        catch (UnityYamlParseException exception)
        {
            return UnityYamlParseOutcome.Failed(exception.Code, exception);
        }
        catch (OperationCanceledException exception)
        {
            return UnityYamlParseOutcome.Failed("cancelled", exception);
        }
        catch (DecoderFallbackException exception)
        {
            return UnityYamlParseOutcome.Failed("invalid_utf8", exception);
        }
        catch (YamlException exception)
        {
            return UnityYamlParseOutcome.Failed("yaml_syntax_error", exception);
        }
        catch (IOException exception)
        {
            return UnityYamlParseOutcome.Failed("io_error", exception);
        }
    }

    private static DocumentContext RequireDocument(DocumentContext? document)
    {
        return document ?? throw new UnityYamlParseException(
            "unity_document_envelope_required",
            "YAML content appeared outside a Unity document envelope.");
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
        }

        return isRoot;
    }

    private static void ValidateNodeMetadata(
        NodeEvent value,
        UnityDocumentEnvelope envelope,
        bool isDocumentRoot,
        int documentIndex)
    {
        var anchor = Normalize(value.Anchor.ToString());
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

        var tag = Normalize(value.Tag.ToString());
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

    private static UnityYamlSyntaxEvent CreateSimple(
        UnityYamlSyntaxEventKind kind,
        ParsingEvent value,
        int documentIndex,
        int depth,
        UnityDocumentEnvelope? envelope = null)
    {
        return new UnityYamlSyntaxEvent(
            kind,
            documentIndex,
            depth,
            string.Empty,
            null,
            null,
            false,
            null,
            0,
            null,
            value.Start.Line,
            value.Start.Column,
            value.End.Line,
            value.End.Column,
            envelope);
    }

    private static UnityYamlSyntaxEvent CreateNode(
        UnityYamlSyntaxEventKind kind,
        NodeEvent value,
        int documentIndex,
        int depth,
        string style)
    {
        return new UnityYamlSyntaxEvent(
            kind,
            documentIndex,
            depth,
            style,
            Normalize(value.Tag.ToString()),
            Normalize(value.Anchor.ToString()),
            false,
            null,
            0,
            null,
            value.Start.Line,
            value.Start.Column,
            value.End.Line,
            value.End.Column,
            null);
    }

    private static string? Normalize(string value)
    {
        return string.IsNullOrEmpty(value) || value == "[empty]" ? null : value;
    }

    private static string HashScalar(string value)
    {
        const int characterBufferSize = 4096;
        var byteBuffer = ArrayPool<byte>.Shared.Rent(
            Encoding.UTF8.GetMaxByteCount(characterBufferSize));
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var encoder = Encoding.UTF8.GetEncoder();
            var offset = 0;
            while (offset < value.Length)
            {
                var count = Math.Min(characterBufferSize, value.Length - offset);
                var flush = offset + count == value.Length;
                encoder.Convert(
                    value.AsSpan(offset, count),
                    byteBuffer.AsSpan(),
                    flush,
                    out var charactersUsed,
                    out var bytesUsed,
                    out _);
                hash.AppendData(byteBuffer, 0, bytesUsed);
                offset += charactersUsed;
            }

            if (value.Length == 0)
            {
                hash.AppendData(ReadOnlySpan<byte>.Empty);
            }

            return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(byteBuffer, clearArray: true);
        }
    }

    private static string Bounded(string value)
    {
        const int maximumDiagnosticCharacters = 256;
        return value.Length <= maximumDiagnosticCharacters
            ? value
            : value[..maximumDiagnosticCharacters];
    }

    private sealed class MappingFrame
    {
        public MappingFrame(int depth, bool isDocumentRoot)
        {
            Depth = depth;
            IsDocumentRoot = isDocumentRoot;
        }

        public int Depth { get; }

        public bool IsDocumentRoot { get; }

        public bool ExpectingKey { get; set; } = true;

        public HashSet<string> Keys { get; } = new(StringComparer.Ordinal);
    }

    private sealed class DocumentContext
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
