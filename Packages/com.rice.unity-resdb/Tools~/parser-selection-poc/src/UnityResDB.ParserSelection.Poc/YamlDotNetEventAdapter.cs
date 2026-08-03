using System.Security.Cryptography;
using System.Text;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace Rice.UnityResDB.ParserSelection;

internal sealed class YamlDotNetEventAdapter : IYamlEventAdapter
{
    private const int MaximumMaterializedScalarCharacters = 256;

    public string CandidateName => "YamlDotNet";

    public int MaximumRetainedScalarCharacters => int.MaxValue;

    public static ParserCandidateAssembly CaptureCandidateAssembly()
    {
        var assembly = typeof(Parser).Assembly;
        var informational = assembly.GetCustomAttributes(
                typeof(System.Reflection.AssemblyInformationalVersionAttribute),
                inherit: false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
            .SingleOrDefault()?.InformationalVersion ?? "unknown";
        return new ParserCandidateAssembly(
            assembly.GetName().Version?.ToString() ?? "unknown",
            informational);
    }

    public ParseOutcome Parse(
        string path,
        CancellationToken cancellationToken,
        long? maximumInputBytes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (maximumInputBytes is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumInputBytes));
        }
        var summary = new ParseSummaryBuilder();
        try
        {
            var fileStream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                64 * 1024,
                FileOptions.SequentialScan);
            using Stream stream = maximumInputBytes.HasValue
                ? new MaximumReadStream(fileStream, maximumInputBytes.Value)
                : fileStream;
            using var text = new StreamReader(
                stream,
                new UTF8Encoding(false, true),
                detectEncodingFromByteOrderMarks: true,
                bufferSize: 64 * 1024,
                leaveOpen: false);
            using var envelopeReader = new UnityEnvelopeTextReader(text);
            var parser = new Parser(envelopeReader);
            var mappings = new Stack<MappingFrame>();
            var containers = new Stack<NormalizedEventKind>();
            var documentIndex = -1;
            var documentRootSeen = false;
            UnityDocumentEnvelope? currentEnvelope = null;

            while (parser.MoveNext())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var current = parser.Current ?? throw new ParserSelectionException(
                    "missing_parser_event",
                    "YamlDotNet returned a null parser event.");
                NormalizedYamlEvent normalized;
                switch (current)
                {
                    case StreamStart value:
                        normalized = CreateSimple(
                            NormalizedEventKind.StreamStart,
                            value,
                            documentIndex,
                            containers.Count);
                        break;
                    case StreamEnd value:
                        normalized = CreateSimple(
                            NormalizedEventKind.StreamEnd,
                            value,
                            documentIndex,
                            containers.Count);
                        break;
                    case DocumentStart value:
                        documentIndex++;
                        documentRootSeen = false;
                        currentEnvelope = envelopeReader.TryDequeueEnvelope(out var envelope)
                            ? envelope
                            : null;
                        normalized = CreateSimple(
                            NormalizedEventKind.DocumentStart,
                            value,
                            documentIndex,
                            containers.Count,
                            currentEnvelope);
                        break;
                    case DocumentEnd value:
                        if (containers.Count != 0 || mappings.Count != 0)
                        {
                            throw new ParserSelectionException(
                                "unbalanced_document",
                                $"Document {documentIndex} ended with open containers.");
                        }
                        if (currentEnvelope != null && !documentRootSeen)
                        {
                            throw new ParserSelectionException(
                                "missing_unity_document_root",
                                $"Unity document {documentIndex} has no root node.");
                        }
                        normalized = CreateSimple(
                            NormalizedEventKind.DocumentEnd,
                            value,
                            documentIndex,
                            containers.Count);
                        currentEnvelope = null;
                        break;
                    case MappingStart value:
                    {
                        var isRoot = BeginContainerNode(mappings, containers, documentRootSeen);
                        ValidateNodeMetadata(value, currentEnvelope, isRoot, documentIndex);
                        documentRootSeen = true;
                        normalized = CreateNode(
                            NormalizedEventKind.MappingStart,
                            value,
                            documentIndex,
                            containers.Count,
                            value.Style.ToString());
                        containers.Push(NormalizedEventKind.MappingStart);
                        mappings.Push(new MappingFrame(containers.Count));
                        break;
                    }
                    case MappingEnd value:
                    {
                        if (containers.Count == 0 ||
                            containers.Peek() != NormalizedEventKind.MappingStart ||
                            mappings.Count == 0)
                        {
                            throw new ParserSelectionException(
                                "unbalanced_mapping",
                                $"Unexpected mapping end in document {documentIndex}.");
                        }
                        var mapping = mappings.Pop();
                        if (!mapping.ExpectingKey)
                        {
                            throw new ParserSelectionException(
                                "mapping_value_missing",
                                $"Mapping in document {documentIndex} ended without a value.");
                        }
                        containers.Pop();
                        normalized = CreateSimple(
                            NormalizedEventKind.MappingEnd,
                            value,
                            documentIndex,
                            containers.Count);
                        break;
                    }
                    case SequenceStart value:
                    {
                        var isRoot = BeginContainerNode(mappings, containers, documentRootSeen);
                        ValidateNodeMetadata(value, currentEnvelope, isRoot, documentIndex);
                        documentRootSeen = true;
                        normalized = CreateNode(
                            NormalizedEventKind.SequenceStart,
                            value,
                            documentIndex,
                            containers.Count,
                            value.Style.ToString());
                        containers.Push(NormalizedEventKind.SequenceStart);
                        break;
                    }
                    case SequenceEnd value:
                        if (containers.Count == 0 ||
                            containers.Peek() != NormalizedEventKind.SequenceStart)
                        {
                            throw new ParserSelectionException(
                                "unbalanced_sequence",
                                $"Unexpected sequence end in document {documentIndex}.");
                        }
                        containers.Pop();
                        normalized = CreateSimple(
                            NormalizedEventKind.SequenceEnd,
                            value,
                            documentIndex,
                            containers.Count);
                        break;
                    case AnchorAlias:
                        throw new ParserSelectionException(
                            "alias_not_supported",
                            $"Aliases are not supported in document {documentIndex}.");
                    case Scalar value:
                    {
                        var isRoot = containers.Count == 0 && !documentRootSeen;
                        ValidateNodeMetadata(value, currentEnvelope, isRoot, documentIndex);
                        documentRootSeen = true;
                        var isKey = false;
                        if (mappings.Count > 0 && mappings.Peek().Depth == containers.Count)
                        {
                            var mapping = mappings.Peek();
                            isKey = mapping.ExpectingKey;
                            if (isKey)
                            {
                                if (string.Equals(value.Value, "<<", StringComparison.Ordinal))
                                {
                                    throw new ParserSelectionException(
                                        "merge_key_not_supported",
                                        $"Merge keys are not supported in document {documentIndex}.");
                                }
                                if (!mapping.Keys.Add(value.Value))
                                {
                                    throw new ParserSelectionException(
                                        "duplicate_key",
                                        $"Duplicate mapping key '{Bounded(value.Value)}' in document {documentIndex}.");
                                }
                                mapping.ExpectingKey = false;
                            }
                            else
                            {
                                mapping.ExpectingKey = true;
                            }
                        }

                        var materialized = value.Value.Length <= MaximumMaterializedScalarCharacters
                            ? value.Value
                            : null;
                        var sha256 = HashScalar(value.Value);
                        normalized = new NormalizedYamlEvent(
                            NormalizedEventKind.Scalar,
                            documentIndex,
                            containers.Count,
                            value.Style.ToString(),
                            Normalize(value.Tag.ToString()),
                            Normalize(value.Anchor.ToString()),
                            isKey,
                            value.Value.Length,
                            materialized,
                            sha256,
                            value.Start.Line,
                            value.Start.Column,
                            value.End.Line,
                            value.End.Column,
                            null);
                        break;
                    }
                    default:
                        throw new ParserSelectionException(
                            "unsupported_parser_event",
                            $"Unsupported YamlDotNet event: {current.GetType().FullName}");
                }

                summary.Accept(normalized);
            }

            if (containers.Count != 0 || mappings.Count != 0)
            {
                throw new ParserSelectionException(
                    "unbalanced_stream",
                    "YAML stream ended with open containers.");
            }

            return ParseOutcome.Passed(summary.Complete());
        }
        catch (ParserSelectionException exception)
        {
            return ParseOutcome.Failed(exception.Code, exception);
        }
        catch (OperationCanceledException exception)
        {
            return ParseOutcome.Failed("cancelled", exception);
        }
        catch (DecoderFallbackException exception)
        {
            return ParseOutcome.Failed("invalid_utf8", exception);
        }
        catch (YamlException exception)
        {
            return ParseOutcome.Failed("yaml_syntax_error", exception);
        }
        catch (IOException exception)
        {
            return ParseOutcome.Failed("io_error", exception);
        }
    }

    private sealed class MaximumReadStream : Stream
    {
        private readonly Stream inner;
        private readonly long maximumBytes;
        private long bytesRead;

        public MaximumReadStream(Stream inner, long maximumBytes)
        {
            this.inner = inner;
            this.maximumBytes = maximumBytes;
            if (inner.Length > maximumBytes)
            {
                inner.Dispose();
                throw new ParserSelectionException(
                    "input_size_limit",
                    $"Input exceeds the {maximumBytes}-byte Parser screening limit.");
            }
        }

        public override bool CanRead => inner.CanRead;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => inner.Length;

        public override long Position
        {
            get => bytesRead;
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            ArgumentNullException.ThrowIfNull(buffer);
            if (offset < 0 || count < 0 || buffer.Length - offset < count)
            {
                throw new ArgumentOutOfRangeException(nameof(offset));
            }
            return ReadCore(buffer.AsSpan(offset, count));
        }

        public override int Read(Span<byte> buffer)
        {
            return ReadCore(buffer);
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            throw new NotSupportedException();
        }

        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
            }
            base.Dispose(disposing);
        }

        private int ReadCore(Span<byte> buffer)
        {
            if (buffer.Length == 0)
            {
                return 0;
            }
            if (bytesRead == maximumBytes)
            {
                Span<byte> probe = stackalloc byte[1];
                if (inner.Read(probe) != 0)
                {
                    throw new ParserSelectionException(
                        "input_size_limit",
                        $"Input grew beyond the {maximumBytes}-byte Parser screening limit.");
                }
                return 0;
            }

            var allowed = (int)Math.Min(buffer.Length, maximumBytes - bytesRead);
            var read = inner.Read(buffer[..allowed]);
            bytesRead += read;
            return read;
        }
    }

    private static bool BeginContainerNode(
        Stack<MappingFrame> mappings,
        Stack<NormalizedEventKind> containers,
        bool documentRootSeen)
    {
        var isRoot = containers.Count == 0 && !documentRootSeen;
        if (mappings.Count > 0 && mappings.Peek().Depth == containers.Count)
        {
            var parent = mappings.Peek();
            if (parent.ExpectingKey)
            {
                throw new ParserSelectionException(
                    "complex_mapping_key_not_supported",
                    "Complex mapping keys are not supported by Parser v1.");
            }
            parent.ExpectingKey = true;
        }
        return isRoot;
    }

    private static void ValidateNodeMetadata(
        NodeEvent value,
        UnityDocumentEnvelope? envelope,
        bool isDocumentRoot,
        int documentIndex)
    {
        var anchor = Normalize(value.Anchor.ToString());
        if (!isDocumentRoot && anchor != null)
        {
            throw new ParserSelectionException(
                "data_anchor_not_supported",
                $"Data anchors are not supported in document {documentIndex}.");
        }

        if (envelope == null || !isDocumentRoot)
        {
            return;
        }

        if (!string.Equals(
            anchor,
            envelope.Anchor.ToString(System.Globalization.CultureInfo.InvariantCulture),
            StringComparison.Ordinal))
        {
            throw new ParserSelectionException(
                "unity_anchor_mismatch",
                $"Unity document {documentIndex} anchor does not match its envelope.");
        }

        var tag = Normalize(value.Tag.ToString());
        var classId = envelope.ClassId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (tag == null ||
            !(tag.EndsWith(':' + classId, StringComparison.Ordinal) ||
              tag.EndsWith('!' + classId, StringComparison.Ordinal)))
        {
            throw new ParserSelectionException(
                "unity_class_tag_mismatch",
                $"Unity document {documentIndex} tag does not match class ID {classId}.");
        }
    }

    private static NormalizedYamlEvent CreateSimple(
        NormalizedEventKind kind,
        ParsingEvent value,
        int documentIndex,
        int depth,
        UnityDocumentEnvelope? envelope = null)
    {
        return new NormalizedYamlEvent(
            kind,
            documentIndex,
            depth,
            string.Empty,
            null,
            null,
            false,
            0,
            null,
            null,
            value.Start.Line,
            value.Start.Column,
            value.End.Line,
            value.End.Column,
            envelope);
    }

    private static NormalizedYamlEvent CreateNode(
        NormalizedEventKind kind,
        NodeEvent value,
        int documentIndex,
        int depth,
        string style)
    {
        return new NormalizedYamlEvent(
            kind,
            documentIndex,
            depth,
            style,
            Normalize(value.Tag.ToString()),
            Normalize(value.Anchor.ToString()),
            false,
            0,
            null,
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
        var byteBuffer = System.Buffers.ArrayPool<byte>.Shared.Rent(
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
            System.Buffers.ArrayPool<byte>.Shared.Return(byteBuffer, clearArray: true);
        }
    }

    private static string Bounded(string value)
    {
        return value.Length <= MaximumMaterializedScalarCharacters
            ? value
            : value[..MaximumMaterializedScalarCharacters];
    }

    private sealed class MappingFrame
    {
        public MappingFrame(int depth)
        {
            Depth = depth;
        }

        public int Depth { get; }

        public bool ExpectingKey { get; set; } = true;

        public HashSet<string> Keys { get; } = new(StringComparer.Ordinal);
    }
}
