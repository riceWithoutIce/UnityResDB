using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace Rice.UnityResDB.StableReader;

internal sealed record MetaExternalObject(
    string TargetGuid,
    long? TargetFileId,
    int? SerializedType,
    string? FirstType,
    string? FirstAssembly,
    string? FirstName,
    long SourceLine,
    long SourceColumn);

internal sealed record MetaIdentity(
    string Guid,
    IReadOnlyList<MetaExternalObject> ExternalObjects);

internal sealed record MetaParseResult(
    bool Success,
    string Outcome,
    string? Message,
    MetaIdentity? Identity)
{
    public static MetaParseResult Passed(MetaIdentity identity)
    {
        return new MetaParseResult(true, "success", null, identity);
    }

    public static MetaParseResult Failed(string outcome, Exception exception)
    {
        return new MetaParseResult(false, outcome, exception.Message, null);
    }
}

internal sealed record MetaParserAssembly(
    string AssemblyVersion,
    string InformationalVersion);

internal sealed class MetaYamlAdapter
{
    // Meta decoding has its own bounded buffer. Do not change the shared file
    // reader buffer or retain caller content; parsing still consumes the stream.
    private const int MetaDecodingBufferSize = 4 * 1024;
#if RESDB_PROVIDER_VALIDATION_HARNESS
    // Bounded comparison only; no override or profiling state exists in Production.
    internal static readonly AsyncLocal<int?> HarnessDecodingBufferSize = new();
#endif
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly Regex UnityGuidPattern = new(
        "^[0-9a-fA-F]{32}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static MetaParserAssembly CaptureCandidateAssembly()
    {
        var assembly = typeof(Parser).Assembly;
        var informational = assembly.GetCustomAttributes(
                typeof(System.Reflection.AssemblyInformationalVersionAttribute),
                inherit: false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
            .SingleOrDefault()?.InformationalVersion ?? "unknown";
        return new MetaParserAssembly(
            assembly.GetName().Version?.ToString() ?? "unknown",
            informational);
    }

    public MetaParseResult Parse(ReadOnlyMemory<byte> content)
    {
        try
        {
            RejectNonUtf8Bom(content.Span);
            using var stream = new MemoryStream(content.ToArray(), writable: false);
            return ParseStream(stream);
        }
        catch (MetaParserException exception)
        {
            return MetaParseResult.Failed(exception.Code, exception);
        }
        catch (DecoderFallbackException exception)
        {
            return MetaParseResult.Failed("invalid_utf8", exception);
        }
        catch (YamlException exception)
        {
            return MetaParseResult.Failed("yaml_syntax_error", exception);
        }
    }

    public MetaParseResult Parse(Stream content)
    {
        ArgumentNullException.ThrowIfNull(content);
        try
        {
            if (!content.CanRead || !content.CanSeek)
            {
                throw new MetaParserException(
                    "meta_stream_not_seekable",
                    "Streaming .meta parsing requires a readable, seekable stream.");
            }

            RejectNonUtf8Bom(content);
            return ParseStream(content);
        }
        catch (MetaParserException exception)
        {
            return MetaParseResult.Failed(exception.Code, exception);
        }
        catch (DecoderFallbackException exception)
        {
            return MetaParseResult.Failed("invalid_utf8", exception);
        }
        catch (YamlException exception)
        {
            return MetaParseResult.Failed("yaml_syntax_error", exception);
        }
    }

    private static MetaParseResult ParseStream(Stream content)
    {
        using var reader = new StreamReader(
            content,
            StrictUtf8,
            detectEncodingFromByteOrderMarks: true,
            bufferSize:
#if RESDB_PROVIDER_VALIDATION_HARNESS
                HarnessDecodingBufferSize.Value ??
#endif
                MetaDecodingBufferSize,
            leaveOpen: true);
        var cursor = new EventCursor(new Parser(reader));
        cursor.MoveRequired();
        cursor.Require<StreamStart>("meta_stream_start");
        cursor.MoveRequired();
        cursor.Require<DocumentStart>("meta_document_start");
        cursor.MoveRequired();

        var builder = new MetaBuilder();
        ParseRootMapping(cursor, builder);
        cursor.Require<DocumentEnd>("meta_document_end");
        cursor.MoveRequired();
        cursor.Require<StreamEnd>("meta_stream_end");
        if (cursor.Move())
        {
            throw new MetaParserException(
                "multiple_meta_documents",
                "A Unity .meta file must contain exactly one YAML document.");
        }

        if (builder.Guid == null)
        {
            throw new MetaParserException(
                "missing_meta_guid",
                "The root guid field is required.");
        }

        return MetaParseResult.Passed(
            new MetaIdentity(builder.Guid, builder.ExternalObjects.ToArray()));
    }

    private static void ParseRootMapping(EventCursor cursor, MetaBuilder builder)
    {
        if (cursor.Current is not MappingStart)
        {
            throw new MetaParserException(
                "invalid_meta_root",
                "The .meta document root must be a mapping.");
        }

        ParseMapping(cursor, (key, valueCursor) =>
        {
            if (string.Equals(key, "guid", StringComparison.Ordinal))
            {
                var scalar = ReadScalar(valueCursor, "invalid_meta_guid");
                builder.Guid = NormalizeGuid(scalar.Value, "invalid_meta_guid", allowZero: false);
                return;
            }

            if (IsImporterKey(key) && valueCursor.Current is MappingStart)
            {
                ParseImporterMapping(valueCursor, builder);
            }
            else
            {
                SkipNode(valueCursor);
            }
        });
    }

    private static bool IsImporterKey(string key)
    {
        return key.EndsWith("Importer", StringComparison.Ordinal) && key.Length > "Importer".Length;
    }

    private static void ParseImporterMapping(EventCursor cursor, MetaBuilder builder)
    {
        ParseMapping(cursor, (key, valueCursor) =>
        {
            if (string.Equals(key, "externalObjects", StringComparison.Ordinal))
            {
                ParseExternalObjects(valueCursor, builder);
            }
            else
            {
                SkipNode(valueCursor);
            }
        });
    }

    private static void ParseExternalObjects(EventCursor cursor, MetaBuilder builder)
    {
        if (cursor.Current is MappingStart)
        {
            var entryCount = 0;
            ParseMapping(cursor, (_, valueCursor) =>
            {
                entryCount++;
                SkipNode(valueCursor);
            });
            if (entryCount != 0)
            {
                throw new MetaParserException(
                    "invalid_external_objects_shape",
                    "externalObjects accepts an empty mapping or a sequence of first/second entries.");
            }

            return;
        }

        if (cursor.Current is not SequenceStart sequence)
        {
            throw new MetaParserException(
                "invalid_external_objects_shape",
                "externalObjects must be an empty mapping or a sequence.");
        }

        ValidateNode(sequence);
        cursor.MoveRequired();
        while (cursor.Current is not SequenceEnd)
        {
            var externalObject = ParseExternalObject(cursor);
            if (externalObject != null)
            {
                builder.ExternalObjects.Add(externalObject);
            }
        }

        cursor.MoveRequired();
    }

    private static MetaExternalObject? ParseExternalObject(EventCursor cursor)
    {
        if (cursor.Current is not MappingStart)
        {
            throw new MetaParserException(
                "invalid_external_object",
                "Each externalObjects item must be a mapping.");
        }

        var first = new ExternalFirstBuilder();
        var second = new ExternalSecondBuilder();
        var firstSeen = false;
        var secondSeen = false;
        ParseMapping(cursor, (key, valueCursor) =>
        {
            switch (key)
            {
                case "first":
                    firstSeen = true;
                    ParseExternalFirst(valueCursor, first);
                    break;
                case "second":
                    secondSeen = true;
                    ParseExternalSecond(valueCursor, second);
                    break;
                default:
                    SkipNode(valueCursor);
                    break;
            }
        });

        if (!firstSeen || !secondSeen)
        {
            throw new MetaParserException(
                "invalid_external_object",
                "Each external object requires first and second mappings.");
        }

        if (second.Guid == null)
        {
            if (second.InstanceIdSeen || second.FileId != null)
            {
                return null;
            }

            throw new MetaParserException(
                "invalid_external_object",
                "An external object requires a target guid or a local/null reference.");
        }

        return new MetaExternalObject(
            second.Guid,
            second.FileId,
            second.SerializedType,
            first.Type,
            first.Assembly,
            first.Name,
            second.SourceLine,
            second.SourceColumn);
    }

    private static void ParseExternalFirst(EventCursor cursor, ExternalFirstBuilder builder)
    {
        if (cursor.Current is not MappingStart)
        {
            throw new MetaParserException(
                "invalid_external_object_first",
                "externalObjects.first must be a mapping.");
        }

        ParseMapping(cursor, (key, valueCursor) =>
        {
            switch (key)
            {
                case "type":
                    builder.Type = ReadScalar(valueCursor, "invalid_external_object_first").Value;
                    break;
                case "assembly":
                    builder.Assembly = ReadScalar(valueCursor, "invalid_external_object_first").Value;
                    break;
                case "name":
                    builder.Name = ReadScalar(valueCursor, "invalid_external_object_first").Value;
                    break;
                default:
                    SkipNode(valueCursor);
                    break;
            }
        });
    }

    private static void ParseExternalSecond(EventCursor cursor, ExternalSecondBuilder builder)
    {
        if (cursor.Current is not MappingStart)
        {
            throw new MetaParserException(
                "invalid_external_object_second",
                "externalObjects.second must be a mapping.");
        }

        ParseMapping(cursor, (key, valueCursor) =>
        {
            var scalar = ReadScalar(valueCursor, "invalid_external_object_second");
            switch (key)
            {
                case "guid":
                    builder.Guid = NormalizeGuid(
                        scalar.Value,
                        "invalid_external_object_guid",
                        allowZero: false);
                    builder.SourceLine = scalar.Start.Line;
                    builder.SourceColumn = scalar.Start.Column;
                    break;
                case "fileID":
                    if (!long.TryParse(
                        scalar.Value,
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out var fileId))
                    {
                        throw new MetaParserException(
                            "invalid_external_object_file_id",
                            "externalObjects.second.fileID must be an Int64 scalar.");
                    }

                    builder.FileId = fileId;
                    break;
                case "type":
                    if (!int.TryParse(
                        scalar.Value,
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out var serializedType))
                    {
                        throw new MetaParserException(
                            "invalid_external_object_type",
                            "externalObjects.second.type must be an Int32 scalar.");
                    }

                    builder.SerializedType = serializedType;
                    break;
                case "instanceID":
                    if (!long.TryParse(
                        scalar.Value,
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out _))
                    {
                        throw new MetaParserException(
                            "invalid_external_object_instance_id",
                            "externalObjects.second.instanceID must be an Int64 scalar.");
                    }

                    builder.InstanceIdSeen = true;
                    break;
            }
        });
    }

    private static void ParseMapping(EventCursor cursor, Action<string, EventCursor> consumeValue)
    {
        var start = cursor.Require<MappingStart>("mapping_expected");
        ValidateNode(start);
        cursor.MoveRequired();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        while (cursor.Current is not MappingEnd)
        {
            if (cursor.Current is AnchorAlias)
            {
                throw new MetaParserException(
                    "alias_not_supported",
                    "Aliases are not supported in .meta files.");
            }

            if (cursor.Current is not Scalar keyScalar)
            {
                throw new MetaParserException(
                    "complex_mapping_key_not_supported",
                    "Complex mapping keys are not supported in .meta files.");
            }

            ValidateNode(keyScalar);
            var key = keyScalar.Value;
            if (string.Equals(key, "<<", StringComparison.Ordinal))
            {
                throw new MetaParserException(
                    "merge_key_not_supported",
                    "YAML merge keys are not supported in .meta files.");
            }

            if (!keys.Add(key))
            {
                throw new MetaParserException(
                    "duplicate_key",
                    $"Duplicate .meta mapping key: {Bounded(key)}");
            }

            cursor.MoveRequired();
            consumeValue(key, cursor);
        }

        cursor.MoveRequired();
    }

    private static void SkipNode(EventCursor cursor)
    {
        switch (cursor.Current)
        {
            case AnchorAlias:
                throw new MetaParserException(
                    "alias_not_supported",
                    "Aliases are not supported in .meta files.");
            case Scalar scalar:
                ValidateNode(scalar);
                cursor.MoveRequired();
                return;
            case MappingStart:
                SkipMapping(cursor);
                return;
            case SequenceStart sequence:
                ValidateNode(sequence);
                cursor.MoveRequired();
                while (cursor.Current is not SequenceEnd)
                {
                    SkipNode(cursor);
                }

                cursor.MoveRequired();
                return;
            default:
                throw new MetaParserException(
                    "invalid_meta_node",
                    $"Unexpected YAML event: {cursor.Current.GetType().Name}");
        }
    }

    private static Scalar ReadScalar(EventCursor cursor, string failureCode)
    {
        if (cursor.Current is AnchorAlias)
        {
            throw new MetaParserException(
                "alias_not_supported",
                "Aliases are not supported in .meta files.");
        }

        if (cursor.Current is not Scalar scalar)
        {
            throw new MetaParserException(failureCode, "Expected a scalar value.");
        }

        ValidateNode(scalar);
        cursor.MoveRequired();
        return scalar;
    }

    private static void ValidateNode(NodeEvent node)
    {
        var anchor = node.Anchor.ToString();
        if (!string.IsNullOrEmpty(anchor) && !string.Equals(anchor, "[empty]", StringComparison.Ordinal))
        {
            throw new MetaParserException(
                "data_anchor_not_supported",
                "YAML data anchors are not supported in .meta files.");
        }
    }

    private static string NormalizeGuid(string value, string failureCode, bool allowZero)
    {
        if (!UnityGuidPattern.IsMatch(value) ||
            (!allowZero && value.All(character => character == '0')))
        {
            throw new MetaParserException(
                failureCode,
                "Unity GUID values must contain exactly 32 hexadecimal characters and cannot be all zero.");
        }

        return value.ToLowerInvariant();
    }

    private static void RejectNonUtf8Bom(ReadOnlySpan<byte> content)
    {
        var utf16LittleEndian = content.Length >= 2 && content[0] == 0xff && content[1] == 0xfe;
        var utf16BigEndian = content.Length >= 2 && content[0] == 0xfe && content[1] == 0xff;
        var utf32BigEndian = content.Length >= 4 &&
            content[0] == 0x00 && content[1] == 0x00 && content[2] == 0xfe && content[3] == 0xff;
        if (utf16LittleEndian || utf16BigEndian || utf32BigEndian)
        {
            throw new MetaParserException(
                "invalid_utf8",
                ".meta files must use strict UTF-8; UTF-16 and UTF-32 BOMs are rejected.");
        }
    }

    private static void SkipMapping(EventCursor cursor)
    {
        var start = cursor.Require<MappingStart>("mapping_expected");
        ValidateNode(start);
        cursor.MoveRequired();
        while (cursor.Current is not MappingEnd)
        {
            if (cursor.Current is AnchorAlias)
            {
                throw new MetaParserException(
                    "alias_not_supported",
                    "Aliases are not supported in .meta files.");
            }

            if (cursor.Current is not Scalar keyScalar)
            {
                throw new MetaParserException(
                    "complex_mapping_key_not_supported",
                    "Complex mapping keys are not supported in .meta files.");
            }

            ValidateNode(keyScalar);
            var key = keyScalar.Value;
            if (string.Equals(key, "<<", StringComparison.Ordinal))
            {
                throw new MetaParserException(
                    "merge_key_not_supported",
                    "YAML merge keys are not supported in .meta files.");
            }

            cursor.MoveRequired();
            if (key.Length == 0 && cursor.Current is MappingEnd)
            {
                cursor.MoveRequired();
                return;
            }

            SkipNode(cursor);
        }

        cursor.MoveRequired();
    }

    private static void RejectNonUtf8Bom(Stream content)
    {
        var start = content.Position;
        Span<byte> prefix = stackalloc byte[4];
        var length = content.Read(prefix);
        content.Position = start;
        RejectNonUtf8Bom(prefix[..length]);
    }

    private static string Bounded(string value)
    {
        return value.Length <= 128 ? value : value[..128];
    }

    private sealed class EventCursor
    {
        private readonly IParser parser;

        public EventCursor(IParser parser)
        {
            this.parser = parser;
        }

        public ParsingEvent Current => parser.Current ?? throw new MetaParserException(
            "missing_parser_event",
            "YamlDotNet returned a null event.");

        public bool Move()
        {
            return parser.MoveNext();
        }

        public void MoveRequired()
        {
            if (!Move())
            {
                throw new MetaParserException(
                    "unexpected_yaml_end",
                    "The .meta YAML stream ended unexpectedly.");
            }
        }

        public T Require<T>(string failureCode)
            where T : ParsingEvent
        {
            if (Current is T value)
            {
                return value;
            }

            throw new MetaParserException(
                failureCode,
                $"Expected {typeof(T).Name}; got {Current.GetType().Name}.");
        }
    }

    private sealed class MetaBuilder
    {
        public string? Guid { get; set; }

        public List<MetaExternalObject> ExternalObjects { get; } = new();
    }

    private sealed class ExternalFirstBuilder
    {
        public string? Type { get; set; }

        public string? Assembly { get; set; }

        public string? Name { get; set; }
    }

    private sealed class ExternalSecondBuilder
    {
        public string? Guid { get; set; }

        public long? FileId { get; set; }

        public int? SerializedType { get; set; }

        public bool InstanceIdSeen { get; set; }

        public long SourceLine { get; set; }

        public long SourceColumn { get; set; }
    }
}

internal sealed class MetaParserException : Exception
{
    public MetaParserException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}
