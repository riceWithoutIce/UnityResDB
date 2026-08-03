using System.Buffers;
using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.ParserSelection;

internal sealed record StreamingScalarValue(
    int Length,
    string? MaterializedValue,
    string Sha256);

internal sealed class StreamingScalarAccumulator : IDisposable
{
    public const int MaximumMaterializedCharacters = 256;

    private const int CharacterBufferSize = 16 * 1024;

    private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private readonly Encoder encoder = Encoding.UTF8.GetEncoder();
    private readonly StringBuilder materialized = new(MaximumMaterializedCharacters);
    private readonly byte[] byteBuffer = ArrayPool<byte>.Shared.Rent(
        Encoding.UTF8.GetMaxByteCount(CharacterBufferSize));
    private int length;
    private bool completed;
    private bool disposed;

    public int Length => length;

    public void Append(char value)
    {
        Span<char> one = stackalloc char[1];
        one[0] = value;
        Append(one);
    }

    public void Append(ReadOnlySpan<char> value)
    {
        ObjectDisposedException.ThrowIf(completed, this);
        if (value.IsEmpty)
        {
            return;
        }

        length = checked(length + value.Length);
        var retained = Math.Min(
            value.Length,
            Math.Max(0, MaximumMaterializedCharacters - materialized.Length));
        if (retained > 0)
        {
            materialized.Append(value[..retained]);
        }

        while (!value.IsEmpty)
        {
            encoder.Convert(
                value,
                byteBuffer,
                flush: false,
                out var charactersUsed,
                out var bytesUsed,
                out _);
            if (bytesUsed > 0)
            {
                hash.AppendData(byteBuffer, 0, bytesUsed);
            }
            value = value[charactersUsed..];
        }
    }

    public void AppendRepeated(char value, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        Span<char> buffer = stackalloc char[128];
        buffer.Fill(value);
        while (count > 0)
        {
            var write = Math.Min(buffer.Length, count);
            Append(buffer[..write]);
            count -= write;
        }
    }

    public StreamingScalarValue Complete()
    {
        ObjectDisposedException.ThrowIf(completed, this);
        encoder.Convert(
            ReadOnlySpan<char>.Empty,
            byteBuffer,
            flush: true,
            out _,
            out var bytesUsed,
            out _);
        if (bytesUsed > 0)
        {
            hash.AppendData(byteBuffer, 0, bytesUsed);
        }

        var digest = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
        var value = length <= MaximumMaterializedCharacters
            ? materialized.ToString()
            : null;
        completed = true;
        return new StreamingScalarValue(length, value, digest);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        completed = true;
        hash.Dispose();
        ArrayPool<byte>.Shared.Return(byteBuffer, clearArray: true);
    }
}
