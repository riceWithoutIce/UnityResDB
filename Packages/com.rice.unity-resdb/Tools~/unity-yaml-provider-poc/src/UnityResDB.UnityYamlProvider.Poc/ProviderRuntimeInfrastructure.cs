using System.Security.Cryptography;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record SessionResourceCount(
    string Name,
    int Acquired,
    int Released)
{
    public bool Balanced => Acquired == Released;
}

internal sealed record SessionResourceReceipt(IReadOnlyList<SessionResourceCount> Resources)
{
    public bool Balanced => Resources.All(value => value.Balanced);

    public int Outstanding => Resources.Sum(value => value.Acquired - value.Released);
}

internal sealed record UnityYamlCoordinateMap(int DocumentIndexOffset, long SourceLineOffset)
{
    public UnityYamlReferenceEvent Transform(UnityYamlReferenceEvent value)
    {
        return value with
        {
            DocumentIndex = value.DocumentIndex < 0 ? value.DocumentIndex :
                checked(value.DocumentIndex + DocumentIndexOffset),
            StartLine = checked(value.StartLine + SourceLineOffset),
            Envelope = value.Envelope == null ? null : value.Envelope with
            {
                SourceLine = checked(value.Envelope.SourceLine + SourceLineOffset)
            }
        };
    }

    public UnityYamlSyntaxEvent Transform(UnityYamlSyntaxEvent value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var documentIndex = value.DocumentIndex < 0
            ? value.DocumentIndex
            : checked(value.DocumentIndex + DocumentIndexOffset);
        var envelope = value.Envelope == null
            ? null
            : value.Envelope with
            {
                SourceLine = checked(value.Envelope.SourceLine + SourceLineOffset)
            };
        return value with
        {
            DocumentIndex = documentIndex,
            StartLine = checked(value.StartLine + SourceLineOffset),
            EndLine = checked(value.EndLine + SourceLineOffset),
            Envelope = envelope
        };
    }
}

internal sealed class CanonicalItemDigest : IDisposable
{
    public const int ItemDigestBytes = 32;

    private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private bool completed;
    private string? value;

    public void Append(ReadOnlySpan<byte> item)
    {
        ObjectDisposedException.ThrowIf(completed, this);
        Span<byte> itemDigest = stackalloc byte[ItemDigestBytes];
        _ = SHA256.HashData(item, itemDigest);
        AppendDigest(itemDigest);
    }

    public void AppendDigest(ReadOnlySpan<byte> itemDigest)
    {
        ObjectDisposedException.ThrowIf(completed, this);
        if (itemDigest.Length != ItemDigestBytes)
        {
            throw new ArgumentException("Canonical item hash length is invalid.");
        }
        hash.AppendData(itemDigest);
    }

    public string Complete()
    {
        if (!completed)
        {
            value = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
            completed = true;
            hash.Dispose();
        }
        return value!;
    }

    public void Dispose()
    {
        if (!completed)
        {
            completed = true;
            hash.Dispose();
        }
    }
}

internal sealed class SessionResourceLedger
{
    private readonly object gate = new();
    private readonly Dictionary<string, MutableResourceCount> values =
        new(StringComparer.Ordinal);

    public void Acquire(string name, int count = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (count < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }
        lock (gate)
        {
            var value = Get(name);
            value.Acquired = checked(value.Acquired + count);
        }
    }

    public void Release(string name, int count = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (count < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }
        lock (gate)
        {
            var value = Get(name);
            if (value.Released + count > value.Acquired)
            {
                throw new InvalidOperationException($"Resource '{name}' was released too many times.");
            }
            value.Released = checked(value.Released + count);
        }
    }

    public SessionResourceReceipt Snapshot()
    {
        lock (gate)
        {
            return new SessionResourceReceipt(values
                .OrderBy(value => value.Key, StringComparer.Ordinal)
                .Select(value => new SessionResourceCount(
                    value.Key,
                    value.Value.Acquired,
                    value.Value.Released))
                .ToArray());
        }
    }

    private MutableResourceCount Get(string name)
    {
        if (!values.TryGetValue(name, out var value))
        {
            value = new MutableResourceCount();
            values.Add(name, value);
        }
        return value;
    }

    private sealed class MutableResourceCount
    {
        public int Acquired { get; set; }

        public int Released { get; set; }
    }
}

internal static class ProviderDirectivePrefix
{
    public const string Value = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n";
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
