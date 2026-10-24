using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class UnityEnvelopeTextReader : TextReader
{
    private const int BufferCharacters = 64 * 1024;
    private const int MaximumHeaderCharacters = 160;
    private const string HeaderPrefix = "--- !u!";

    private static readonly Regex HeaderPattern = new(
        "^--- !u!(?<class>[0-9]+) &(?<anchor>-?[0-9]+)(?<stripped> stripped)?(?<ending>\\r?\\n)?$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private readonly TextReader inner;
    private readonly bool leaveOpen;
    private readonly ArrayPool<char> bufferPool;
    private readonly char[] sourceBuffer;
    private readonly char[] outputBuffer;
    private bool disposed;
    private readonly Queue<UnityDocumentEnvelope> envelopes = new();
    private int sourceBufferIndex;
    private int sourceBufferCount;
    private int outputBufferIndex;
    private int outputBufferCount;
    private bool sourceLineStart = true;
    private long sourceLine = 1;
#if RESDB_PROVIDER_VALIDATION_HARNESS
    internal long ScalarCopyCharacters { get; private set; }
    internal long BulkCopyCharacters { get; private set; }
#endif

    public UnityEnvelopeTextReader(TextReader inner, bool leaveOpen = true,
        ArrayPool<char>? bufferPool = null)
    {
        this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
        this.leaveOpen = leaveOpen;
        this.bufferPool = bufferPool ?? ArrayPool<char>.Shared;
        sourceBuffer = this.bufferPool.Rent(BufferCharacters);
        try { outputBuffer = this.bufferPool.Rent(BufferCharacters); }
        catch
        {
            this.bufferPool.Return(sourceBuffer, clearArray: true);
            throw;
        }
    }

    public int PendingEnvelopeCount => envelopes.Count;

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
        return outputBufferIndex == outputBufferCount
            ? -1
            : outputBuffer[outputBufferIndex];
    }

    public override int Read()
    {
        EnsureOutput();
        return outputBufferIndex == outputBufferCount
            ? -1
            : outputBuffer[outputBufferIndex++];
    }

    public override int Read(char[] buffer, int index, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        if (index < 0 || count < 0 || buffer.Length - index < count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return Read(buffer.AsSpan(index, count));
    }

    public override int Read(Span<char> buffer)
    {
        var read = 0;
        while (read < buffer.Length)
        {
            EnsureOutput();
            var available = outputBufferCount - outputBufferIndex;
            if (available == 0)
            {
                break;
            }

            var copy = Math.Min(buffer.Length - read, available);
            outputBuffer.AsSpan(outputBufferIndex, copy).CopyTo(buffer[read..]);
            outputBufferIndex += copy;
            read += copy;
        }

        return read;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !disposed)
        {
            disposed = true;
            try { bufferPool.Return(sourceBuffer, clearArray: true); }
            finally
            {
                try { bufferPool.Return(outputBuffer, clearArray: true); }
                finally { if (!leaveOpen) inner.Dispose(); }
            }
        }

        base.Dispose(disposing);
    }

    private void EnsureOutput()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (outputBufferIndex < outputBufferCount)
        {
            return;
        }

        outputBufferIndex = 0;
        outputBufferCount = 0;
        while (outputBufferCount < BufferCharacters)
        {
            var value = PeekSourceCharacter();
            if (value < 0)
            {
                return;
            }

            var character = (char)value;
            if (sourceLineStart && character == '-')
            {
                if (outputBufferCount != 0)
                {
                    return;
                }

                _ = ReadSourceCharacter();
                var buffered = ProbePotentialHeader(character);
                buffered.CopyTo(0, outputBuffer, 0, buffered.Length);
                outputBufferCount = buffered.Length;
                return;
            }

            // A possible envelope is special only at a source line start.
            // Copy ordinary text through the next LF (or buffer boundary) as
            // one span, then return to the same header probe at the next line.
            var available = Math.Min(sourceBufferCount - sourceBufferIndex,
                BufferCharacters - outputBufferCount);
            var source = sourceBuffer.AsSpan(sourceBufferIndex, available);
            var newline = source.IndexOf('\n');
            var copy = newline < 0 ? available : newline + 1;
            source[..copy].CopyTo(outputBuffer.AsSpan(outputBufferCount));
            sourceBufferIndex += copy;
            outputBufferCount += copy;
#if RESDB_PROVIDER_VALIDATION_HARNESS
            BulkCopyCharacters += copy;
#endif
            sourceLineStart = newline >= 0;
            if (sourceLineStart) sourceLine++;
        }
    }

    private int PeekSourceCharacter()
    {
        if (sourceBufferIndex == sourceBufferCount)
        {
            sourceBufferCount = inner.Read(sourceBuffer, 0, BufferCharacters);
            sourceBufferIndex = 0;
        }

        return sourceBufferIndex == sourceBufferCount
            ? -1
            : sourceBuffer[sourceBufferIndex];
    }

    private int ReadSourceCharacter()
    {
        var value = PeekSourceCharacter();
        if (value >= 0)
        {
            sourceBufferIndex++;
        }

        return value;
    }

    private string ProbePotentialHeader(char first)
    {
        var headerLine = sourceLine;
        var header = new StringBuilder(MaximumHeaderCharacters);
        header.Append(first);
        var prefixMatches = true;
        for (var index = 1; index < HeaderPrefix.Length; index++)
        {
            var next = ReadSourceCharacter();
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
            var buffered = header.ToString();
            if (IsYamlDocumentMarker(buffered))
            {
                throw new UnityYamlParseException(
                    "unity_document_envelope_required",
                    $"Unity YAML document at line {headerLine} has no !u! class and anchor envelope.");
            }

            return buffered;
        }

        while (header.Length <= MaximumHeaderCharacters)
        {
            var next = ReadSourceCharacter();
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
            throw new UnityYamlParseException(
                "unity_header_limit",
                $"Unity document header exceeds {MaximumHeaderCharacters} characters at line {headerLine}.");
        }

        var rawHeader = header.ToString();
        var match = HeaderPattern.Match(rawHeader);
        if (!match.Success)
        {
            throw new UnityYamlParseException(
                "invalid_unity_document_header",
                $"Invalid Unity document header at line {headerLine}: {Bounded(rawHeader)}");
        }

        if (!long.TryParse(
                match.Groups["class"].Value,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var classId) ||
            !long.TryParse(
                match.Groups["anchor"].Value,
                NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out var anchor))
        {
            throw new UnityYamlParseException(
                "invalid_unity_document_header",
                $"Unity document header numeric value is out of range at line {headerLine}.");
        }

        var stripped = match.Groups["stripped"].Success;
        envelopes.Enqueue(new UnityDocumentEnvelope(classId, anchor, stripped, headerLine));
        if (stripped)
        {
            rawHeader = rawHeader.Remove(
                match.Groups["stripped"].Index,
                match.Groups["stripped"].Length);
        }

        return rawHeader;
    }

    private static bool IsYamlDocumentMarker(string value)
    {
        return value.StartsWith("---", StringComparison.Ordinal) &&
            (value.Length == 3 || value[3] is ' ' or '\t' or '\r' or '\n');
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
