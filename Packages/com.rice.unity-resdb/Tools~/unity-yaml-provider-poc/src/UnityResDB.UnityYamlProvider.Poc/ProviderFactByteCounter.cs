#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

// Validation candidate until TASK-116's fixed retention decision admits it.
// One owner reuses this sink; the serializer owns its bounded internal buffers.
internal sealed class ProviderFactByteCounter : Stream
{
    private int byteCount;

    internal int CountFact(NormalizedReferenceFact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);
        ProviderFactJson.SerializationObserver.Value?.Invoke("fact_count");
        return CountSerialized(fact, ProviderFactJson.Options);
    }

    // The exact path used above also permits a throwing codec in recovery tests.
    internal int CountSerialized<T>(T value, JsonSerializerOptions options)
    {
        byteCount = 0;
        try
        {
            JsonSerializer.Serialize(this, value, options);
            return byteCount;
        }
        finally { byteCount = 0; }
    }

    public override bool CanRead => false;
    public override bool CanSeek => false;
    public override bool CanWrite => true;
    public override long Length => byteCount;
    public override long Position { get => byteCount; set => throw new NotSupportedException(); }
    public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));
    public override void Write(ReadOnlySpan<byte> buffer) => byteCount = checked(byteCount + buffer.Length);
    public override void WriteByte(byte value) => byteCount = checked(byteCount + 1);
    public override void Flush() { }
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
}
#endif
