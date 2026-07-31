using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Rice.UnityResDB.ParserSelection;

internal sealed class UnityEnvelopeTextReader : TextReader
{
    private const int MaximumHeaderCharacters = 160;
    private const string HeaderPrefix = "--- !u!";

    private static readonly Regex HeaderPattern = new(
        "^--- !u!(?<class>[0-9]+) &(?<anchor>-?[0-9]+)(?<stripped> stripped)?(?<ending>\\r?\\n)?$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private readonly TextReader inner;
    private readonly Queue<char> output = new();
    private readonly Queue<UnityDocumentEnvelope> envelopes = new();
    private bool sourceLineStart = true;
    private int sourceLine = 1;

    public UnityEnvelopeTextReader(TextReader inner)
    {
        this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public bool TryDequeueEnvelope(out UnityDocumentEnvelope? envelope)
    {
        if (envelopes.Count == 0)
        {
            envelope = null;
            return false;
        }

        envelope = envelopes.Dequeue();
        return true;
    }

    public override int Peek()
    {
        EnsureOutput();
        return output.Count == 0 ? -1 : output.Peek();
    }

    public override int Read()
    {
        EnsureOutput();
        return output.Count == 0 ? -1 : output.Dequeue();
    }

    public override int Read(char[] buffer, int index, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        if (index < 0 || count < 0 || buffer.Length - index < count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        var read = 0;
        while (read < count)
        {
            var value = Read();
            if (value < 0)
            {
                break;
            }

            buffer[index + read] = (char)value;
            read++;
        }

        return read;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            inner.Dispose();
        }
        base.Dispose(disposing);
    }

    private void EnsureOutput()
    {
        while (output.Count == 0)
        {
            var value = inner.Read();
            if (value < 0)
            {
                return;
            }

            var character = (char)value;
            if (sourceLineStart && character == '-')
            {
                ProbeHeader(character);
            }
            else
            {
                EnqueueSourceCharacter(character);
            }
        }
    }

    private void ProbeHeader(char first)
    {
        var headerLine = sourceLine;
        var header = new StringBuilder(MaximumHeaderCharacters);
        header.Append(first);
        var prefixMatches = true;
        for (var index = 1; index < HeaderPrefix.Length; index++)
        {
            var next = inner.Read();
            if (next < 0)
            {
                prefixMatches = false;
                break;
            }

            var character = (char)next;
            header.Append(character);
            TrackSourceCharacter(character);
            if (character != HeaderPrefix[index])
            {
                prefixMatches = false;
                break;
            }
        }

        if (!prefixMatches)
        {
            EnqueueBuffered(header);
            return;
        }

        while (header.Length <= MaximumHeaderCharacters)
        {
            var next = inner.Read();
            if (next < 0)
            {
                break;
            }

            var character = (char)next;
            header.Append(character);
            TrackSourceCharacter(character);
            if (character == '\n')
            {
                break;
            }
        }

        if (header.Length > MaximumHeaderCharacters)
        {
            throw new ParserSelectionException(
                "unity_header_limit",
                $"Unity document header exceeds {MaximumHeaderCharacters} characters at line {headerLine}.");
        }

        var rawHeader = header.ToString();
        var match = HeaderPattern.Match(rawHeader);
        if (!match.Success)
        {
            throw new ParserSelectionException(
                "invalid_unity_document_header",
                $"Invalid Unity document header at line {headerLine}: {Bounded(rawHeader)}");
        }

        var classId = long.Parse(match.Groups["class"].Value, CultureInfo.InvariantCulture);
        var anchor = long.Parse(match.Groups["anchor"].Value, CultureInfo.InvariantCulture);
        var stripped = match.Groups["stripped"].Success;
        envelopes.Enqueue(new UnityDocumentEnvelope(classId, anchor, stripped, headerLine));

        if (stripped)
        {
            rawHeader = rawHeader.Remove(
                match.Groups["stripped"].Index,
                match.Groups["stripped"].Length);
        }

        foreach (var character in rawHeader)
        {
            output.Enqueue(character);
        }
    }

    private void EnqueueSourceCharacter(char character)
    {
        output.Enqueue(character);
        TrackSourceCharacter(character);
    }

    private void EnqueueBuffered(StringBuilder value)
    {
        foreach (var character in value.ToString())
        {
            output.Enqueue(character);
        }
    }

    private void TrackSourceCharacter(char character)
    {
        if (character == '\n')
        {
            sourceLine++;
            sourceLineStart = true;
        }
        else
        {
            sourceLineStart = false;
        }
    }

    private static string Bounded(string value)
    {
        var normalized = value.Replace("\r", "\\r", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal);
        return normalized.Length <= MaximumHeaderCharacters
            ? normalized
            : normalized[..MaximumHeaderCharacters];
    }
}
