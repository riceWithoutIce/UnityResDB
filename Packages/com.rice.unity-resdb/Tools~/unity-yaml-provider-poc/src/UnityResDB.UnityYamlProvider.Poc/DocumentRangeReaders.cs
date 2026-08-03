using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class RandomAccessRangeStream : Stream
{
    private readonly SafeFileHandle handle;
    private readonly UnityYamlDocumentRange range;
    private readonly int maximumReadBytes;
    private readonly Action<UnityYamlDocumentRange, long>? progress;
    private readonly CancellationToken cancellationToken;
    private long position;
    private bool disposed;

    public RandomAccessRangeStream(
        SafeFileHandle handle,
        UnityYamlDocumentRange range,
        int maximumReadBytes,
        Action<UnityYamlDocumentRange, long>? progress,
        CancellationToken cancellationToken)
    {
        this.handle = handle ?? throw new ArgumentNullException(nameof(handle));
        this.range = range ?? throw new ArgumentNullException(nameof(range));
        if (maximumReadBytes < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumReadBytes));
        }
        this.maximumReadBytes = maximumReadBytes;
        this.progress = progress;
        this.cancellationToken = cancellationToken;
    }

    public long BytesRead => position;

    public override bool CanRead => !disposed;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => range.Length;

    public override long Position
    {
        get => position;
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        return Read(buffer.AsSpan(offset, count));
    }

    public override int Read(Span<byte> buffer)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var remaining = range.Length - position;
        if (remaining == 0)
        {
            return 0;
        }

        var requested = (int)Math.Min(
            Math.Min((long)buffer.Length, remaining),
            maximumReadBytes);
        var count = RandomAccess.Read(
            handle,
            buffer[..requested],
            checked(range.StartByteOffset + position));
        if (count == 0)
        {
            throw new EndOfStreamException(
                "A virtual document range reached EOF before its assigned boundary.");
        }

        position = checked(position + count);
        progress?.Invoke(range, position);
        cancellationToken.ThrowIfCancellationRequested();
        return count;
    }

    public override void Flush()
    {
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
        disposed = true;
        base.Dispose(disposing);
    }
}

internal sealed class PrefixTextReader : TextReader
{
    private readonly TextReader prefix;
    private readonly TextReader source;
    private bool prefixComplete;

    public PrefixTextReader(string value, TextReader source)
    {
        prefix = new StringReader(value ?? throw new ArgumentNullException(nameof(value)));
        this.source = source ?? throw new ArgumentNullException(nameof(source));
    }

    public override int Read(char[] buffer, int index, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        return Read(buffer.AsSpan(index, count));
    }

    public override int Read(Span<char> buffer)
    {
        if (!prefixComplete)
        {
            var count = prefix.Read(buffer);
            if (count != 0)
            {
                return count;
            }
            prefixComplete = true;
        }
        return source.Read(buffer);
    }

    public override int Read()
    {
        if (!prefixComplete)
        {
            var value = prefix.Read();
            if (value >= 0)
            {
                return value;
            }
            prefixComplete = true;
        }
        return source.Read();
    }

    public override int Peek()
    {
        if (!prefixComplete)
        {
            var value = prefix.Peek();
            if (value >= 0)
            {
                return value;
            }
            prefixComplete = true;
        }
        return source.Peek();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            prefix.Dispose();
            source.Dispose();
        }
        base.Dispose(disposing);
    }
}

internal static class DocumentRangeReaderFactory
{
    public const string DirectivePrefix =
        "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n";

    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static (TextReader Reader, RandomAccessRangeStream Stream, UnityYamlCoordinateMap Map)
        Create(
            SafeFileHandle handle,
            UnityYamlDocumentRange range,
            int readBufferBytes,
            Action<UnityYamlDocumentRange, long>? progress,
            CancellationToken cancellationToken)
    {
        var stream = new RandomAccessRangeStream(
            handle,
            range,
            readBufferBytes,
            progress,
            cancellationToken);
        try
        {
            var reader = new StreamReader(
                stream,
                StrictUtf8,
                detectEncodingFromByteOrderMarks: range.RangeIndex == 0,
                bufferSize: readBufferBytes,
                leaveOpen: true);
            if (!range.RequiresDirectivePrefix)
            {
                return (reader, stream, new UnityYamlCoordinateMap(0, 0));
            }

            var prefixed = new PrefixTextReader(DirectivePrefix, reader);
            var lineOffset = checked(range.FirstDocumentPhysicalLine - 3);
            return (
                prefixed,
                stream,
                new UnityYamlCoordinateMap(range.FirstDocumentOrdinal, lineOffset));
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
}
