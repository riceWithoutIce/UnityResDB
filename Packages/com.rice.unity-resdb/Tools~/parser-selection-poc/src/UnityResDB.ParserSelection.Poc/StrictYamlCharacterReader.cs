using System.Buffers;

namespace Rice.UnityResDB.ParserSelection;

internal sealed class StrictYamlCharacterReader : IDisposable
{
    private const int BufferSize = 64 * 1024;
    private const int CancellationIntervalCharacters = 64 * 1024;

    private readonly TextReader inner;
    private readonly CancellationToken cancellationToken;
    private readonly char[] buffer = ArrayPool<char>.Shared.Rent(BufferSize + 512);
    private int offset;
    private int count;
    private int charactersUntilCancellation = CancellationIntervalCharacters;
    private bool endOfInput;
    private bool previousWasCarriageReturn;
    private bool disposed;

    public StrictYamlCharacterReader(TextReader inner, CancellationToken cancellationToken)
    {
        this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
        this.cancellationToken = cancellationToken;
    }

    public long Line { get; private set; } = 1;

    public long Column { get; private set; } = 1;

    public int Peek(int lookahead = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(lookahead);
        if (lookahead >= buffer.Length)
        {
            throw new ParserSelectionException(
                "lookahead_limit",
                $"Strict Parser lookahead exceeds {buffer.Length - 1} characters.");
        }
        return Ensure(lookahead) ? buffer[offset + lookahead] : -1;
    }

    public bool StartsWith(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        for (var index = 0; index < value.Length; index++)
        {
            if (Peek(index) != value[index])
            {
                return false;
            }
        }
        return true;
    }

    public int Read()
    {
        if (!Ensure(0))
        {
            return -1;
        }

        var value = buffer[offset++];
        TrackConsumed(value);
        return value;
    }

    public ReadOnlySpan<char> AvailableSpan()
    {
        Ensure(0);
        return buffer.AsSpan(offset, count - offset);
    }

    public void Advance(int characters)
    {
        if (characters < 0 || characters > count - offset)
        {
            throw new ArgumentOutOfRangeException(nameof(characters));
        }
        if (characters == 0)
        {
            return;
        }

        var consumed = buffer.AsSpan(offset, characters);
        var lineBreak = consumed.IndexOfAny('\r', '\n');
        if (lineBreak < 0)
        {
            Column += characters;
            previousWasCarriageReturn = false;
            TrackCancellation(characters);
            offset += characters;
            return;
        }

        foreach (var value in consumed)
        {
            TrackPosition(value);
        }
        TrackCancellation(characters);
        offset += characters;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        ArrayPool<char>.Shared.Return(buffer, clearArray: true);
    }

    private bool Ensure(int lookahead)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (offset + lookahead < count)
        {
            return true;
        }
        if (endOfInput)
        {
            return false;
        }

        if (offset > 0)
        {
            var remaining = count - offset;
            if (remaining > 0)
            {
                buffer.AsSpan(offset, remaining).CopyTo(buffer);
            }
            offset = 0;
            count = remaining;
        }

        while (count <= lookahead)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var read = inner.Read(buffer, count, buffer.Length - count);
            if (read == 0)
            {
                endOfInput = true;
                break;
            }
            count += read;
        }
        return count > lookahead;
    }

    private void TrackConsumed(char value)
    {
        TrackPosition(value);
        TrackCancellation(1);
    }

    private void TrackPosition(char value)
    {
        if (value == '\r')
        {
            Line++;
            Column = 1;
            previousWasCarriageReturn = true;
        }
        else if (value == '\n')
        {
            if (!previousWasCarriageReturn)
            {
                Line++;
            }
            Column = 1;
            previousWasCarriageReturn = false;
        }
        else
        {
            Column++;
            previousWasCarriageReturn = false;
        }
    }

    private void TrackCancellation(int characters)
    {
        charactersUntilCancellation -= characters;
        if (charactersUntilCancellation > 0)
        {
            return;
        }
        cancellationToken.ThrowIfCancellationRequested();
        charactersUntilCancellation = CancellationIntervalCharacters;
    }
}
