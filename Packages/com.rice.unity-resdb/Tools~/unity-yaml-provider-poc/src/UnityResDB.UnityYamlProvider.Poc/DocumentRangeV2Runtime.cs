using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV2PlannedRange(
    int RangeIndex,
    long StartByteOffset,
    long EndByteOffsetExclusive,
    bool RequiresDirectivePrefix)
{
    public long Length => checked(EndByteOffsetExclusive - StartByteOffset);
}

internal sealed record DocumentRangeV2CoordinateBase(
    int RangeIndex,
    long StartByteOffset,
    int DocumentOrdinal,
    long PhysicalLine,
    long PublishedMilliseconds);

internal sealed record DocumentRangeV2RunnableRange(
    DocumentRangeV2PlannedRange Plan,
    DocumentRangeV2CoordinateBase CoordinateBase);

internal static class UnityYamlV2HeaderGrammar
{
    public const int MaximumHeaderBytes = 160;

    private static ReadOnlySpan<byte> Prefix => "--- !u!"u8;

    private static ReadOnlySpan<byte> StrippedSuffix => " stripped"u8;

    public static bool LooksLikeDocumentMarker(ReadOnlySpan<byte> line)
    {
        return line.Length >= 3 && line[0] == (byte)'-' && line[1] == (byte)'-' &&
            line[2] == (byte)'-' && (line.Length == 3 || line[3] is (byte)' ' or (byte)'\t');
    }

    public static bool TryParse(
        ReadOnlySpan<byte> line,
        out long classId,
        out long anchor,
        out bool stripped)
    {
        classId = 0;
        anchor = 0;
        stripped = false;
        if (!line.StartsWith(Prefix))
        {
            return false;
        }

        var offset = Prefix.Length;
        if (!TryReadUnsigned(line, ref offset, out var classMagnitude) ||
            classMagnitude > long.MaxValue || offset >= line.Length ||
            line[offset++] != (byte)' ' || offset >= line.Length ||
            line[offset++] != (byte)'&')
        {
            return false;
        }

        var negative = offset < line.Length && line[offset] == (byte)'-';
        if (negative)
        {
            offset++;
        }
        if (!TryReadUnsigned(line, ref offset, out var anchorMagnitude))
        {
            return false;
        }

        if (offset != line.Length)
        {
            if (!line[offset..].SequenceEqual(StrippedSuffix))
            {
                return false;
            }
            stripped = true;
            offset = line.Length;
        }
        if (offset != line.Length ||
            (!negative && anchorMagnitude > long.MaxValue) ||
            (negative && anchorMagnitude > (ulong)long.MaxValue + 1UL))
        {
            return false;
        }

        classId = (long)classMagnitude;
        anchor = negative
            ? anchorMagnitude == (ulong)long.MaxValue + 1UL
                ? long.MinValue
                : -(long)anchorMagnitude
            : (long)anchorMagnitude;
        return true;
    }

    private static bool TryReadUnsigned(
        ReadOnlySpan<byte> value,
        ref int offset,
        out ulong result)
    {
        result = 0;
        var start = offset;
        while (offset < value.Length && value[offset] is >= (byte)'0' and <= (byte)'9')
        {
            var digit = (uint)(value[offset] - (byte)'0');
            if (result > (ulong.MaxValue - digit) / 10UL)
            {
                return false;
            }
            result = checked((result * 10UL) + digit);
            offset++;
        }
        return offset != start;
    }
}

internal sealed class DocumentRangeV2Stream : Stream
{
    private readonly SafeFileHandle handle;
    private readonly DocumentRangeV2PlannedRange range;
    private readonly int maximumReadBytes;
    private readonly Action<DocumentRangeV2PlannedRange, long>? progress;
    private readonly CancellationToken cancellationToken;
    private long position;
    private long newlineCount;
    private bool disposed;

    public DocumentRangeV2Stream(
        SafeFileHandle handle,
        DocumentRangeV2PlannedRange range,
        int maximumReadBytes,
        Action<DocumentRangeV2PlannedRange, long>? progress,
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

    public long NewlineCount => newlineCount;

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
                "A v2 range reached EOF before its assigned boundary.");
        }
        for (var index = 0; index < count; index++)
        {
            if (buffer[index] == (byte)'\n')
            {
                newlineCount++;
            }
        }
        position = checked(position + count);
        progress?.Invoke(range, position);
        cancellationToken.ThrowIfCancellationRequested();
        return count;
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) =>
        throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        disposed = true;
        base.Dispose(disposing);
    }
}

internal static class DocumentRangeV2ReaderFactory
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static (TextReader Reader, DocumentRangeV2Stream Stream, UnityYamlCoordinateMap Map)
        Create(
            SafeFileHandle handle,
            DocumentRangeV2RunnableRange range,
            int readBufferBytes,
            Action<DocumentRangeV2PlannedRange, long>? progress,
            CancellationToken cancellationToken)
    {
        var stream = new DocumentRangeV2Stream(
            handle,
            range.Plan,
            readBufferBytes,
            progress,
            cancellationToken);
        try
        {
            var reader = new StreamReader(
                stream,
                StrictUtf8,
                detectEncodingFromByteOrderMarks: range.Plan.RangeIndex == 0,
                bufferSize: readBufferBytes,
                leaveOpen: true);
            if (!range.Plan.RequiresDirectivePrefix)
            {
                return (reader, stream, new UnityYamlCoordinateMap(0, 0));
            }
            var prefixed = new PrefixTextReader(ProviderDirectivePrefix.Value, reader);
            var lineOffset = checked(range.CoordinateBase.PhysicalLine - 3);
            return (
                prefixed,
                stream,
                new UnityYamlCoordinateMap(range.CoordinateBase.DocumentOrdinal, lineOffset));
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
}
