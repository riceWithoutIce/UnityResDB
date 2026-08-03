using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Rice.UnityResDB.ParserSelection;

internal sealed class StrictUnityYamlParser
{
    private const int MaximumHeaderCharacters = 160;
    private const int MaximumIndentation = 4096;
    private const int MaximumDepth = 256;
    private const int MaximumMappingKeys = 1_000_000;

    private static readonly Regex HeaderPattern = new(
        "^--- !u!(?<class>[0-9]+) &(?<anchor>-?[0-9]+)(?<stripped> stripped)?$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly SearchValues<char> BlockPlainSpecial = SearchValues.Create(" \t\r\n#");
    private static readonly SearchValues<char> BlockKeySpecial = SearchValues.Create(" \t\r\n#:");
    private static readonly SearchValues<char> FlowPlainSpecial = SearchValues.Create(" \t\r\n#,]}");
    private static readonly SearchValues<char> FlowKeySpecial = SearchValues.Create(" \t\r\n#:,]}");
    private static readonly SearchValues<char> SingleQuotedSpecial = SearchValues.Create("'\r\n");
    private static readonly SearchValues<char> DoubleQuotedSpecial = SearchValues.Create("\"\\\r\n");
    private static readonly SearchValues<char> LineBreaks = SearchValues.Create("\r\n");

    private readonly StrictYamlCharacterReader source;
    private readonly CancellationToken cancellationToken;
    private readonly ParseSummaryBuilder summary = new();
    private readonly Stack<BlockFrame> blocks = new();
    private readonly Stack<NormalizedEventKind> containers = new();
    private PendingLine? pendingLine;
    private UnityDocumentEnvelope? currentEnvelope;
    private int documentIndex = -1;
    private bool documentActive;
    private bool documentRootSeen;
    private bool yamlDirectiveSeen;
    private bool tagDirectiveSeen;

    public StrictUnityYamlParser(
        StrictYamlCharacterReader source,
        CancellationToken cancellationToken)
    {
        this.source = source;
        this.cancellationToken = cancellationToken;
    }

    public ParseSummarySnapshot Parse()
    {
        EmitSimple(NormalizedEventKind.StreamStart);
        while (TryReadContentLine(out var line))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (line.Indent == 0 && source.Peek() == '%')
            {
                ParseDirective(line);
            }
            else if (line.Indent == 0 && IsDocumentHeader())
            {
                StartDocument(line);
            }
            else if (line.Indent == 0 && IsExplicitDocumentEnd())
            {
                ConsumeExactDocumentEnd();
                FinishDocument();
            }
            else
            {
                ProcessContentLine(line);
            }
        }

        FinishDocument();
        if (documentIndex < 0)
        {
            throw Syntax("missing_unity_document", "The stream has no Unity document envelope.");
        }
        EmitSimple(NormalizedEventKind.StreamEnd);
        return summary.Complete();
    }

    private void ParseDirective(LineHeader line)
    {
        if (documentActive || documentIndex >= 0)
        {
            throw Syntax("yaml_syntax_error", $"Directive is not allowed at line {line.Line}.");
        }

        var value = ReadBoundedLine(MaximumHeaderCharacters, "directive_limit");
        if (string.Equals(value, "%YAML 1.1", StringComparison.Ordinal))
        {
            if (yamlDirectiveSeen)
            {
                throw Syntax("yaml_syntax_error", "The YAML directive is duplicated.");
            }
            yamlDirectiveSeen = true;
            return;
        }
        if (string.Equals(value, "%TAG !u! tag:unity3d.com,2011:", StringComparison.Ordinal))
        {
            if (tagDirectiveSeen)
            {
                throw Syntax("yaml_syntax_error", "The Unity tag directive is duplicated.");
            }
            tagDirectiveSeen = true;
            return;
        }

        throw Syntax("yaml_syntax_error", $"Unsupported directive at line {line.Line}.");
    }

    private void StartDocument(LineHeader line)
    {
        FinishDocument();
        if (!yamlDirectiveSeen || !tagDirectiveSeen)
        {
            throw Syntax(
                "missing_unity_directive",
                "Unity YAML requires the YAML 1.1 and !u! tag directives.");
        }

        var header = ReadBoundedLine(MaximumHeaderCharacters, "unity_header_limit");
        var match = HeaderPattern.Match(header);
        if (!match.Success ||
            !long.TryParse(match.Groups["class"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var classId) ||
            !long.TryParse(match.Groups["anchor"].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var anchor))
        {
            throw Syntax(
                "invalid_unity_document_header",
                $"Invalid Unity document header at line {line.Line}.");
        }

        documentIndex++;
        currentEnvelope = new UnityDocumentEnvelope(
            classId,
            anchor,
            match.Groups["stripped"].Success,
            checked((int)line.Line));
        documentActive = true;
        documentRootSeen = false;
        EmitSimple(NormalizedEventKind.DocumentStart, currentEnvelope);
    }

    private void FinishDocument()
    {
        if (!documentActive)
        {
            return;
        }

        while (blocks.Count > 0)
        {
            CloseBlock();
        }
        if (containers.Count != 0)
        {
            throw Syntax("unbalanced_document", $"Document {documentIndex} has an open flow container.");
        }
        if (!documentRootSeen)
        {
            throw Syntax("missing_unity_document_root", $"Unity document {documentIndex} has no root node.");
        }

        EmitSimple(NormalizedEventKind.DocumentEnd);
        currentEnvelope = null;
        documentActive = false;
    }

    private void ProcessContentLine(LineHeader line)
    {
        if (!documentActive)
        {
            throw Syntax(
                "missing_unity_document_header",
                $"YAML content at line {line.Line} is outside a Unity document.");
        }

        while (true)
        {
            if (blocks.Count == 0)
            {
                if (documentRootSeen)
                {
                    throw Syntax("multiple_document_roots", $"Document {documentIndex} has multiple root nodes.");
                }
                if (!TryOpenBlockForLine(line))
                {
                    ParseInlineNode(isKey: false, inFlow: false, line.Indent);
                    ConsumeLineRemainder();
                    return;
                }
            }

            var frame = blocks.Peek();
            if (frame.Kind == BlockKind.Mapping &&
                frame.PendingNode &&
                line.Indent == frame.Indent &&
                IsSequenceIndicator())
            {
                frame.PendingNode = false;
                EmitContainerStart(NormalizedEventKind.SequenceStart, "Block");
                blocks.Push(new BlockFrame(BlockKind.Sequence, line.Indent));
                continue;
            }
            var belongs = line.Indent == frame.Indent && LineBelongsTo(frame.Kind);
            if (line.Indent < frame.Indent || (line.Indent == frame.Indent && !belongs))
            {
                CloseBlock();
                continue;
            }
            if (line.Indent > frame.Indent)
            {
                if (!frame.PendingNode)
                {
                    throw Syntax("unexpected_indentation", $"Unexpected indentation at line {line.Line}.");
                }

                frame.PendingNode = false;
                if (TryOpenBlockForLine(line))
                {
                    continue;
                }

                ParseInlineNode(isKey: false, inFlow: false, line.Indent);
                ConsumeLineRemainder();
                return;
            }

            if (frame.PendingNode)
            {
                EmitEmptyScalar(isKey: false);
                frame.PendingNode = false;
            }

            if (frame.Kind == BlockKind.Mapping)
            {
                ParseBlockMappingEntry(frame, line);
            }
            else
            {
                ParseBlockSequenceEntry(frame, line);
            }
            return;
        }
    }

    private bool TryOpenBlockForLine(LineHeader line)
    {
        BlockKind? kind = null;
        if (IsSequenceIndicator())
        {
            kind = BlockKind.Sequence;
        }
        else if (LooksLikeBlockMappingEntry())
        {
            kind = BlockKind.Mapping;
        }

        if (!kind.HasValue)
        {
            return false;
        }

        var eventKind = kind == BlockKind.Mapping
            ? NormalizedEventKind.MappingStart
            : NormalizedEventKind.SequenceStart;
        EmitContainerStart(eventKind, "Block");
        blocks.Push(new BlockFrame(kind.Value, line.Indent));
        return true;
    }

    private void ParseBlockMappingEntry(BlockFrame frame, LineHeader line)
    {
        if (source.Peek() == '&')
        {
            throw Syntax("data_anchor_not_supported", $"Data anchors are not supported in document {documentIndex}.");
        }
        if (source.Peek() == '*')
        {
            throw Syntax("alias_not_supported", $"Aliases are not supported in document {documentIndex}.");
        }
        if (source.Peek() == '!')
        {
            throw Syntax("explicit_tag_not_supported", $"Explicit data tags are not supported in document {documentIndex}.");
        }
        if (source.Peek() == '?' && IsSeparation(source.Peek(1)))
        {
            throw Syntax(
                "complex_mapping_key_not_supported",
                $"Complex mapping keys are not supported at line {line.Line}.");
        }

        var keyStyle = source.Peek() switch
        {
            '\'' => "SingleQuoted",
            '"' => "DoubleQuoted",
            _ => "Plain"
        };
        var key = ParseScalar(isKey: true, inFlow: false, line.Indent);
        if (source.Peek() != ':')
        {
            throw Syntax("yaml_syntax_error", $"Mapping key at line {line.Line} has no colon.");
        }
        source.Read();
        ValidateMappingKey(frame, key);
        EmitScalar(key, keyStyle, isKey: true);

        SkipInlineSpaces();
        if (AtLineEndOrComment())
        {
            ConsumeLineRemainder();
            frame.PendingNode = true;
            return;
        }

        var blockScalar = ParseInlineNode(isKey: false, inFlow: false, line.Indent);
        if (!blockScalar)
        {
            ConsumeLineRemainder();
        }
    }

    private void ParseBlockSequenceEntry(BlockFrame frame, LineHeader line)
    {
        source.Read();
        if (!IsSeparation(source.Peek()))
        {
            throw Syntax("yaml_syntax_error", $"Invalid sequence indicator at line {line.Line}.");
        }
        SkipInlineSpaces();
        if (AtLineEndOrComment())
        {
            ConsumeLineRemainder();
            frame.PendingNode = true;
            return;
        }

        if (LooksLikeBlockMappingEntry())
        {
            EmitContainerStart(NormalizedEventKind.MappingStart, "Block");
            var compact = new BlockFrame(BlockKind.Mapping, checked(line.Indent + 2));
            blocks.Push(compact);
            ParseBlockMappingEntry(compact, new LineHeader(compact.Indent, line.Line));
            return;
        }

        var blockScalar = ParseInlineNode(isKey: false, inFlow: false, line.Indent);
        if (!blockScalar)
        {
            ConsumeLineRemainder();
        }
    }

    private bool ParseInlineNode(bool isKey, bool inFlow, int parentIndent)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var current = source.Peek();
        if (current < 0 || IsLineBreak(current) || (!inFlow && current == '#'))
        {
            EmitEmptyScalar(isKey);
            return false;
        }
        if (current == '&')
        {
            throw Syntax("data_anchor_not_supported", $"Data anchors are not supported in document {documentIndex}.");
        }
        if (current == '*')
        {
            throw Syntax("alias_not_supported", $"Aliases are not supported in document {documentIndex}.");
        }
        if (current == '?' && isKey)
        {
            throw Syntax("complex_mapping_key_not_supported", "Complex mapping keys are not supported by Parser v1.");
        }
        if (current == '!')
        {
            throw Syntax("explicit_tag_not_supported", $"Explicit data tags are not supported in document {documentIndex}.");
        }

        if (current == '{')
        {
            ParseFlowMapping(parentIndent);
            return false;
        }
        if (current == '[')
        {
            ParseFlowSequence(parentIndent);
            return false;
        }
        if (!inFlow && (current == '|' || current == '>'))
        {
            var blockStyle = current == '|' ? "Literal" : "Folded";
            var value = ParseBlockScalar(parentIndent, current == '>');
            EmitScalar(value, blockStyle, isKey);
            return true;
        }

        var style = current switch
        {
            '\'' => "SingleQuoted",
            '"' => "DoubleQuoted",
            _ => "Plain"
        };
        var scalar = ParseScalar(isKey, inFlow, parentIndent);
        EmitScalar(scalar, style, isKey);
        return false;
    }

    private void ParseFlowMapping(int parentIndent)
    {
        source.Read();
        EmitContainerStart(NormalizedEventKind.MappingStart, "Flow");
        var keys = new HashSet<string>(StringComparer.Ordinal);
        SkipFlowWhitespace(parentIndent);
        if (source.Peek() == '}')
        {
            source.Read();
            EmitContainerEnd(NormalizedEventKind.MappingEnd);
            return;
        }

        while (true)
        {
            if (source.Peek() is '?' or '{' or '[')
            {
                throw Syntax("complex_mapping_key_not_supported", "Complex flow mapping keys are not supported.");
            }
            if (source.Peek() == '&')
            {
                throw Syntax("data_anchor_not_supported", $"Data anchors are not supported in document {documentIndex}.");
            }
            if (source.Peek() == '*')
            {
                throw Syntax("alias_not_supported", $"Aliases are not supported in document {documentIndex}.");
            }
            if (source.Peek() == '!')
            {
                throw Syntax("explicit_tag_not_supported", $"Explicit data tags are not supported in document {documentIndex}.");
            }
            var style = source.Peek() switch
            {
                '\'' => "SingleQuoted",
                '"' => "DoubleQuoted",
                _ => "Plain"
            };
            var key = ParseScalar(isKey: true, inFlow: true, parentIndent);
            ValidateMappingKey(keys, key);
            EmitScalar(key, style, isKey: true);
            SkipFlowWhitespace(parentIndent);
            if (source.Peek() != ':')
            {
                throw Syntax("yaml_syntax_error", "Flow mapping key has no colon.");
            }
            source.Read();
            SkipFlowWhitespace(parentIndent);
            if (source.Peek() is ',' or '}')
            {
                EmitEmptyScalar(isKey: false);
            }
            else
            {
                ParseInlineNode(isKey: false, inFlow: true, parentIndent);
            }
            SkipFlowWhitespace(parentIndent);
            if (source.Peek() == '}')
            {
                source.Read();
                EmitContainerEnd(NormalizedEventKind.MappingEnd);
                return;
            }
            if (source.Peek() != ',')
            {
                throw Syntax("yaml_syntax_error", "Flow mapping entries must be comma-separated.");
            }
            source.Read();
            SkipFlowWhitespace(parentIndent);
            if (source.Peek() == '}')
            {
                throw Syntax("yaml_syntax_error", "Trailing flow mapping commas are not supported.");
            }
        }
    }

    private void ParseFlowSequence(int parentIndent)
    {
        source.Read();
        EmitContainerStart(NormalizedEventKind.SequenceStart, "Flow");
        SkipFlowWhitespace(parentIndent);
        if (source.Peek() == ']')
        {
            source.Read();
            EmitContainerEnd(NormalizedEventKind.SequenceEnd);
            return;
        }

        while (true)
        {
            ParseInlineNode(isKey: false, inFlow: true, parentIndent);
            SkipFlowWhitespace(parentIndent);
            if (source.Peek() == ']')
            {
                source.Read();
                EmitContainerEnd(NormalizedEventKind.SequenceEnd);
                return;
            }
            if (source.Peek() != ',')
            {
                throw Syntax("yaml_syntax_error", "Flow sequence entries must be comma-separated.");
            }
            source.Read();
            SkipFlowWhitespace(parentIndent);
            if (source.Peek() == ']')
            {
                throw Syntax("yaml_syntax_error", "Trailing flow sequence commas are not supported.");
            }
        }
    }

    private StreamingScalarValue ParseScalar(bool isKey, bool inFlow, int parentIndent)
    {
        return source.Peek() switch
        {
            '\'' => ParseSingleQuotedScalar(),
            '"' => ParseDoubleQuotedScalar(),
            _ => ParsePlainScalar(isKey, inFlow, parentIndent)
        };
    }

    private StreamingScalarValue ParsePlainScalar(bool isKey, bool inFlow, int parentIndent)
    {
        using var value = new StreamingScalarAccumulator();
        var pendingSpaces = 0;
        var specialValues = isKey
            ? (inFlow ? FlowKeySpecial : BlockKeySpecial)
            : (inFlow ? FlowPlainSpecial : BlockPlainSpecial);

        while (true)
        {
            var available = source.AvailableSpan();
            if (available.IsEmpty)
            {
                break;
            }
            var special = available.IndexOfAny(specialValues);
            if (special < 0)
            {
                if (pendingSpaces > 0)
                {
                    value.AppendRepeated(' ', pendingSpaces);
                    pendingSpaces = 0;
                }
                value.Append(available);
                source.Advance(available.Length);
                continue;
            }
            if (special > 0)
            {
                if (pendingSpaces > 0)
                {
                    value.AppendRepeated(' ', pendingSpaces);
                    pendingSpaces = 0;
                }
                value.Append(available[..special]);
                source.Advance(special);
                continue;
            }

            var current = source.Peek();
            if (current == ' ')
            {
                source.Read();
                pendingSpaces++;
                continue;
            }
            if (current == '\t')
            {
                throw Syntax("yaml_syntax_error", "Tabs are not supported in plain Scalars.");
            }
            if (IsLineBreak(current))
            {
                if (!isKey && !inFlow && TryConsumePlainScalarContinuation(parentIndent))
                {
                    pendingSpaces = 1;
                    continue;
                }
                break;
            }
            if ((isKey && current == ':' && (inFlow || IsSeparation(source.Peek(1)))) ||
                (inFlow && current is ',' or ']' or '}'))
            {
                break;
            }
            if (current == '#' && (pendingSpaces > 0 || value.Length == 0))
            {
                break;
            }

            if (pendingSpaces > 0)
            {
                value.AppendRepeated(' ', pendingSpaces);
                pendingSpaces = 0;
            }
            value.Append((char)source.Read());
        }

        var result = value.Complete();
        if (isKey && result.Length == 0)
        {
            throw Syntax("complex_mapping_key_not_supported", "Empty mapping keys are not supported.");
        }
        return result;
    }

    private bool TryConsumePlainScalarContinuation(int parentIndent)
    {
        var lookahead = source.Peek() == '\r' && source.Peek(1) == '\n' ? 2 : 1;
        var indent = 0;
        while (source.Peek(lookahead) == ' ')
        {
            lookahead++;
            indent++;
            if (indent > MaximumIndentation)
            {
                throw Syntax("indentation_limit", $"Indentation exceeds {MaximumIndentation} spaces.");
            }
        }
        if (indent <= parentIndent)
        {
            return false;
        }

        var next = source.Peek(lookahead);
        if (next < 0 || IsLineBreak(next) || next == '#')
        {
            return false;
        }
        if (next == '\t')
        {
            throw Syntax("yaml_syntax_error", $"Tab indentation is not supported at line {source.Line + 1}.");
        }

        ConsumeLineBreak();
        ReadIndentation();
        return true;
    }

    private StreamingScalarValue ParseSingleQuotedScalar()
    {
        source.Read();
        using var value = new StreamingScalarAccumulator();
        while (true)
        {
            var available = source.AvailableSpan();
            if (available.IsEmpty)
            {
                throw Syntax("yaml_syntax_error", "Single-quoted Scalar is unterminated.");
            }
            var special = available.IndexOfAny(SingleQuotedSpecial);
            if (special < 0)
            {
                value.Append(available);
                source.Advance(available.Length);
                continue;
            }
            if (special > 0)
            {
                value.Append(available[..special]);
                source.Advance(special);
                continue;
            }
            if (IsLineBreak(source.Peek()))
            {
                throw Syntax("yaml_syntax_error", "Multiline quoted Scalars are outside strict Parser v1.");
            }

            source.Read();
            if (source.Peek() == '\'')
            {
                source.Read();
                value.Append('\'');
                continue;
            }
            return value.Complete();
        }
    }

    private StreamingScalarValue ParseDoubleQuotedScalar()
    {
        source.Read();
        using var value = new StreamingScalarAccumulator();
        while (true)
        {
            var available = source.AvailableSpan();
            if (available.IsEmpty)
            {
                throw Syntax("yaml_syntax_error", "Double-quoted Scalar is unterminated.");
            }
            var special = available.IndexOfAny(DoubleQuotedSpecial);
            if (special < 0)
            {
                value.Append(available);
                source.Advance(available.Length);
                continue;
            }
            if (special > 0)
            {
                value.Append(available[..special]);
                source.Advance(special);
                continue;
            }

            var current = source.Read();
            if (current == '"')
            {
                return value.Complete();
            }
            if (IsLineBreak(current))
            {
                throw Syntax("yaml_syntax_error", "Multiline quoted Scalars are outside strict Parser v1.");
            }
            AppendEscapedCharacter(value);
        }
    }

    private void AppendEscapedCharacter(StreamingScalarAccumulator value)
    {
        var escape = source.Read();
        if (escape < 0)
        {
            throw Syntax("yaml_syntax_error", "Double-quoted Scalar ends after an escape character.");
        }
        switch ((char)escape)
        {
            case '0': value.Append('\0'); return;
            case 'a': value.Append('\a'); return;
            case 'b': value.Append('\b'); return;
            case 't': value.Append('\t'); return;
            case 'n': value.Append('\n'); return;
            case 'v': value.Append('\v'); return;
            case 'f': value.Append('\f'); return;
            case 'r': value.Append('\r'); return;
            case 'e': value.Append('\u001b'); return;
            case ' ': value.Append(' '); return;
            case '"': value.Append('"'); return;
            case '/': value.Append('/'); return;
            case '\\': value.Append('\\'); return;
            case 'N': value.Append('\u0085'); return;
            case '_': value.Append('\u00a0'); return;
            case 'L': value.Append('\u2028'); return;
            case 'P': value.Append('\u2029'); return;
            case 'x': AppendUnicodeEscape(value, 2); return;
            case 'u': AppendUnicodeEscape(value, 4); return;
            case 'U': AppendUnicodeEscape(value, 8); return;
            default:
                throw Syntax("yaml_syntax_error", $"Unsupported double-quoted escape: \\{(char)escape}");
        }
    }

    private void AppendUnicodeEscape(StreamingScalarAccumulator value, int digits)
    {
        uint codePoint = 0;
        for (var index = 0; index < digits; index++)
        {
            var current = source.Read();
            var digit = current switch
            {
                >= '0' and <= '9' => current - '0',
                >= 'a' and <= 'f' => current - 'a' + 10,
                >= 'A' and <= 'F' => current - 'A' + 10,
                _ => -1
            };
            if (digit < 0)
            {
                throw Syntax("yaml_syntax_error", "Unicode escape contains a non-hexadecimal digit.");
            }
            codePoint = checked(codePoint * 16 + (uint)digit);
        }
        if (codePoint > 0x10ffff || codePoint is >= 0xd800 and <= 0xdfff)
        {
            throw Syntax("yaml_syntax_error", "Unicode escape is not a valid scalar value.");
        }
        var decoded = char.ConvertFromUtf32((int)codePoint);
        value.Append(decoded.AsSpan());
    }

    private StreamingScalarValue ParseBlockScalar(int parentIndent, bool folded)
    {
        source.Read();
        var chomping = Chomping.Clip;
        int? explicitIndent = null;
        for (var index = 0; index < 2; index++)
        {
            var current = source.Peek();
            if (current is '+' or '-')
            {
                if (chomping != Chomping.Clip)
                {
                    throw Syntax("yaml_syntax_error", "Block Scalar has duplicate chomping indicators.");
                }
                chomping = current == '+' ? Chomping.Keep : Chomping.Strip;
                source.Read();
            }
            else if (current is >= '1' and <= '9')
            {
                if (explicitIndent.HasValue)
                {
                    throw Syntax("yaml_syntax_error", "Block Scalar has duplicate indentation indicators.");
                }
                explicitIndent = current - '0';
                source.Read();
            }
            else
            {
                break;
            }
        }
        SkipInlineSpaces();
        if (source.Peek() == '#')
        {
            SkipToLineEnd();
        }
        if (source.Peek() >= 0 && !IsLineBreak(source.Peek()))
        {
            throw Syntax("yaml_syntax_error", "Unexpected content after a block Scalar header.");
        }
        var headerHadLineBreak = ConsumeLineBreak();
        using var value = new StreamingScalarAccumulator();
        if (!headerHadLineBreak)
        {
            return value.Complete();
        }

        var contentIndent = explicitIndent.HasValue
            ? checked(parentIndent + explicitIndent.Value)
            : (int?)null;
        var leadingBlankLines = 0;
        var hasLine = false;
        var previousBlank = false;
        var previousMoreIndented = false;
        var lastLineHadBreak = false;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var lineNumber = source.Line;
            var indent = ReadIndentation();
            var current = source.Peek();
            if (current < 0)
            {
                break;
            }
            if (IsLineBreak(current))
            {
                ConsumeLineBreak();
                if (!contentIndent.HasValue)
                {
                    leadingBlankLines++;
                    continue;
                }
                if (hasLine)
                {
                    value.Append('\n');
                }
                else
                {
                    value.AppendRepeated('\n', leadingBlankLines + 1);
                    leadingBlankLines = 0;
                }
                hasLine = true;
                previousBlank = true;
                previousMoreIndented = false;
                lastLineHadBreak = true;
                continue;
            }

            if (!contentIndent.HasValue)
            {
                if (indent <= parentIndent)
                {
                    pendingLine = new PendingLine(indent, lineNumber);
                    break;
                }
                contentIndent = indent;
            }
            if (indent < contentIndent.Value)
            {
                pendingLine = new PendingLine(indent, lineNumber);
                break;
            }

            var moreIndented = indent > contentIndent.Value;
            if (!hasLine && leadingBlankLines > 0)
            {
                value.AppendRepeated('\n', leadingBlankLines);
                leadingBlankLines = 0;
            }
            else if (hasLine)
            {
                var foldToSpace = folded &&
                    !previousBlank &&
                    !previousMoreIndented &&
                    !moreIndented;
                value.Append(foldToSpace ? ' ' : '\n');
            }
            if (moreIndented)
            {
                value.AppendRepeated(' ', indent - contentIndent.Value);
            }
            AppendUntilLineEnd(value);
            hasLine = true;
            previousBlank = false;
            previousMoreIndented = moreIndented;
            lastLineHadBreak = ConsumeLineBreak();
            if (!lastLineHadBreak)
            {
                break;
            }
        }

        if (chomping != Chomping.Strip && hasLine && lastLineHadBreak)
        {
            value.Append('\n');
        }
        return value.Complete();
    }

    private void AppendUntilLineEnd(StreamingScalarAccumulator value)
    {
        while (true)
        {
            var available = source.AvailableSpan();
            if (available.IsEmpty)
            {
                return;
            }
            var lineBreak = available.IndexOfAny(LineBreaks);
            if (lineBreak < 0)
            {
                value.Append(available);
                source.Advance(available.Length);
                continue;
            }
            if (lineBreak > 0)
            {
                value.Append(available[..lineBreak]);
                source.Advance(lineBreak);
            }
            return;
        }
    }

    private void ValidateMappingKey(BlockFrame frame, StreamingScalarValue key)
    {
        ValidateMappingKey(frame.Keys, key);
        if (frame.Keys.Count > MaximumMappingKeys)
        {
            throw Syntax("mapping_key_limit", $"Mapping exceeds {MaximumMappingKeys} keys.");
        }
    }

    private void ValidateMappingKey(HashSet<string> keys, StreamingScalarValue key)
    {
        if (key.MaterializedValue == null)
        {
            throw Syntax(
                "mapping_key_limit",
                $"Mapping keys may not exceed {StreamingScalarAccumulator.MaximumMaterializedCharacters} characters.");
        }
        if (string.Equals(key.MaterializedValue, "<<", StringComparison.Ordinal))
        {
            throw Syntax("merge_key_not_supported", $"Merge keys are not supported in document {documentIndex}.");
        }
        if (!keys.Add(key.MaterializedValue))
        {
            throw Syntax(
                "duplicate_key",
                $"Duplicate mapping key '{key.MaterializedValue}' in document {documentIndex}.");
        }
    }

    private void CloseBlock()
    {
        var frame = blocks.Pop();
        if (frame.PendingNode)
        {
            EmitEmptyScalar(isKey: false);
        }
        EmitContainerEnd(frame.Kind == BlockKind.Mapping
            ? NormalizedEventKind.MappingEnd
            : NormalizedEventKind.SequenceEnd);
    }

    private void EmitContainerStart(NormalizedEventKind kind, string style)
    {
        if (containers.Count >= MaximumDepth)
        {
            throw Syntax("nesting_depth_limit", $"YAML nesting exceeds {MaximumDepth} containers.");
        }
        var isRoot = containers.Count == 0 && !documentRootSeen;
        var tag = isRoot
            ? $"tag:unity3d.com,2011:{currentEnvelope!.ClassId.ToString(CultureInfo.InvariantCulture)}"
            : "?";
        var anchor = isRoot
            ? currentEnvelope!.Anchor.ToString(CultureInfo.InvariantCulture)
            : null;
        summary.Accept(new NormalizedYamlEvent(
            kind,
            documentIndex,
            containers.Count,
            style,
            tag,
            anchor,
            false,
            0,
            null,
            null,
            source.Line,
            source.Column,
            source.Line,
            source.Column,
            null));
        containers.Push(kind);
        documentRootSeen = true;
    }

    private void EmitContainerEnd(NormalizedEventKind endKind)
    {
        var expectedStart = endKind == NormalizedEventKind.MappingEnd
            ? NormalizedEventKind.MappingStart
            : NormalizedEventKind.SequenceStart;
        if (containers.Count == 0 || containers.Peek() != expectedStart)
        {
            throw Syntax("unbalanced_container", $"Unexpected {endKind} event.");
        }
        containers.Pop();
        summary.Accept(new NormalizedYamlEvent(
            endKind,
            documentIndex,
            containers.Count,
            string.Empty,
            null,
            null,
            false,
            0,
            null,
            null,
            source.Line,
            source.Column,
            source.Line,
            source.Column,
            null));
    }

    private void EmitScalar(StreamingScalarValue value, string style, bool isKey)
    {
        var isRoot = containers.Count == 0 && !documentRootSeen;
        var tag = isRoot
            ? $"tag:unity3d.com,2011:{currentEnvelope!.ClassId.ToString(CultureInfo.InvariantCulture)}"
            : "?";
        var anchor = isRoot
            ? currentEnvelope!.Anchor.ToString(CultureInfo.InvariantCulture)
            : null;
        summary.Accept(new NormalizedYamlEvent(
            NormalizedEventKind.Scalar,
            documentIndex,
            containers.Count,
            style,
            tag,
            anchor,
            isKey,
            value.Length,
            value.MaterializedValue,
            value.Sha256,
            source.Line,
            source.Column,
            source.Line,
            source.Column,
            null));
        documentRootSeen = true;
    }

    private void EmitEmptyScalar(bool isKey)
    {
        using var empty = new StreamingScalarAccumulator();
        EmitScalar(empty.Complete(), "Plain", isKey);
    }

    private void EmitSimple(
        NormalizedEventKind kind,
        UnityDocumentEnvelope? envelope = null)
    {
        summary.Accept(new NormalizedYamlEvent(
            kind,
            documentIndex,
            containers.Count,
            string.Empty,
            null,
            null,
            false,
            0,
            null,
            null,
            source.Line,
            source.Column,
            source.Line,
            source.Column,
            envelope));
    }

    private bool TryReadContentLine(out LineHeader line)
    {
        if (pendingLine is { } pending)
        {
            pendingLine = null;
            line = new LineHeader(pending.Indent, pending.Line);
            return true;
        }

        while (true)
        {
            var lineNumber = source.Line;
            var indent = ReadIndentation();
            var current = source.Peek();
            if (current < 0)
            {
                line = default;
                return false;
            }
            if (IsLineBreak(current))
            {
                ConsumeLineBreak();
                continue;
            }
            if (current == '#')
            {
                SkipToLineEnd();
                ConsumeLineBreak();
                continue;
            }

            line = new LineHeader(indent, lineNumber);
            return true;
        }
    }

    private int ReadIndentation()
    {
        var indent = 0;
        while (source.Peek() == ' ')
        {
            source.Read();
            indent++;
            if (indent > MaximumIndentation)
            {
                throw Syntax("indentation_limit", $"Indentation exceeds {MaximumIndentation} spaces.");
            }
        }
        if (source.Peek() == '\t')
        {
            throw Syntax("yaml_syntax_error", $"Tab indentation is not supported at line {source.Line}.");
        }
        return indent;
    }

    private bool LooksLikeBlockMappingEntry()
    {
        if (source.Peek() == '?' && IsSeparation(source.Peek(1)))
        {
            return true;
        }
        var quote = 0;
        var escaped = false;
        for (var index = 0; index <= StreamingScalarAccumulator.MaximumMaterializedCharacters + 1; index++)
        {
            var current = source.Peek(index);
            if (current < 0 || IsLineBreak(current) || (current == '#' && index == 0))
            {
                return false;
            }
            if (quote == '"' && escaped)
            {
                escaped = false;
                continue;
            }
            if (quote == '"' && current == '\\')
            {
                escaped = true;
                continue;
            }
            if (quote != 0)
            {
                if (current == quote)
                {
                    if (quote == '\'' && source.Peek(index + 1) == '\'')
                    {
                        index++;
                    }
                    else
                    {
                        quote = 0;
                    }
                }
                continue;
            }
            if (current is '\'' or '"')
            {
                quote = current;
                continue;
            }
            if (current == ':' && IsSeparation(source.Peek(index + 1)))
            {
                return true;
            }
            if (current is '{' or '[' or ']' or '}' or ',')
            {
                return false;
            }
        }
        return false;
    }

    private bool LineBelongsTo(BlockKind kind)
    {
        return kind == BlockKind.Sequence
            ? IsSequenceIndicator()
            : !IsSequenceIndicator();
    }

    private bool IsSequenceIndicator()
    {
        return source.Peek() == '-' && IsSeparation(source.Peek(1));
    }

    private bool IsDocumentHeader()
    {
        return source.StartsWith("---") && IsSeparation(source.Peek(3));
    }

    private bool IsExplicitDocumentEnd()
    {
        return source.StartsWith("...") && IsSeparation(source.Peek(3));
    }

    private void ConsumeExactDocumentEnd()
    {
        source.Advance(3);
        SkipInlineSpaces();
        if (source.Peek() == '#')
        {
            SkipToLineEnd();
        }
        if (source.Peek() >= 0 && !IsLineBreak(source.Peek()))
        {
            throw Syntax("yaml_syntax_error", "Unexpected content after the document end marker.");
        }
        ConsumeLineBreak();
    }

    private string ReadBoundedLine(int maximumCharacters, string failureCode)
    {
        var value = new StringBuilder(Math.Min(maximumCharacters, 128));
        while (source.Peek() >= 0 && !IsLineBreak(source.Peek()))
        {
            if (value.Length == maximumCharacters)
            {
                throw Syntax(failureCode, $"Line exceeds {maximumCharacters} characters.");
            }
            value.Append((char)source.Read());
        }
        ConsumeLineBreak();
        return value.ToString();
    }

    private void ConsumeLineRemainder()
    {
        SkipInlineSpaces();
        if (source.Peek() == '#')
        {
            SkipToLineEnd();
        }
        if (source.Peek() >= 0 && !IsLineBreak(source.Peek()))
        {
            throw Syntax("yaml_syntax_error", $"Unexpected trailing content at line {source.Line}.");
        }
        ConsumeLineBreak();
    }

    private void SkipInlineSpaces()
    {
        while (source.Peek() == ' ')
        {
            source.Read();
        }
        if (source.Peek() == '\t')
        {
            throw Syntax("yaml_syntax_error", "Tabs are outside strict Parser v1.");
        }
    }

    private void SkipFlowWhitespace(int parentIndent)
    {
        while (true)
        {
            while (source.Peek() == ' ')
            {
                source.Read();
            }
            if (source.Peek() == '\t')
            {
                throw Syntax("yaml_syntax_error", "Tabs are outside strict Parser v1.");
            }
            if (source.Peek() == '#')
            {
                SkipToLineEnd();
            }
            if (!ConsumeLineBreak())
            {
                return;
            }

            var line = source.Line;
            var indent = ReadIndentation();
            if (source.Peek() < 0)
            {
                return;
            }
            if (IsLineBreak(source.Peek()) || source.Peek() == '#')
            {
                continue;
            }
            if (indent <= parentIndent)
            {
                throw Syntax(
                    "yaml_syntax_error",
                    $"Flow continuation at line {line} must be indented beyond its parent node.");
            }
            return;
        }
    }

    private void SkipToLineEnd()
    {
        while (source.Peek() >= 0 && !IsLineBreak(source.Peek()))
        {
            source.Read();
        }
    }

    private bool ConsumeLineBreak()
    {
        if (source.Peek() == '\r')
        {
            source.Read();
            if (source.Peek() == '\n')
            {
                source.Read();
            }
            return true;
        }
        if (source.Peek() == '\n')
        {
            source.Read();
            return true;
        }
        return false;
    }

    private bool AtLineEndOrComment()
    {
        return source.Peek() < 0 || IsLineBreak(source.Peek()) || source.Peek() == '#';
    }

    private static bool IsLineBreak(int value)
    {
        return value is '\r' or '\n';
    }

    private static bool IsSeparation(int value)
    {
        return value < 0 || value is ' ' or '\t' or '\r' or '\n';
    }

    private static ParserSelectionException Syntax(string code, string message)
    {
        return new ParserSelectionException(code, message);
    }

    private enum BlockKind
    {
        Mapping,
        Sequence
    }

    private enum Chomping
    {
        Clip,
        Strip,
        Keep
    }

    private sealed class BlockFrame
    {
        public BlockFrame(BlockKind kind, int indent)
        {
            Kind = kind;
            Indent = indent;
        }

        public BlockKind Kind { get; }

        public int Indent { get; }

        public bool PendingNode { get; set; }

        public HashSet<string> Keys { get; } = new(StringComparer.Ordinal);
    }

    private readonly record struct LineHeader(int Indent, long Line);

    private readonly record struct PendingLine(int Indent, long Line);
}
