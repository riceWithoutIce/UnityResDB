using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.StableReader;

internal sealed class LockedSourceTextSession : IDisposable
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    private readonly LockedSourceTextRequest request;
    private readonly FileStream stream;
    private readonly HashingReadStream hashingStream;
    private readonly FileSignature handleBefore;
    private readonly FileSignature pathBefore;
    private readonly Stopwatch stopwatch = Stopwatch.StartNew();
    private LockedSourceTextCompletion? completion;
    private bool disposed;

    private LockedSourceTextSession(
        LockedSourceTextRequest request,
        FileStream stream,
        HashingReadStream hashingStream,
        FileSignature handleBefore,
        FileSignature pathBefore,
        StreamReader reader)
    {
        this.request = request;
        this.stream = stream;
        this.hashingStream = hashingStream;
        this.handleBefore = handleBefore;
        this.pathBefore = pathBefore;
        Reader = reader;
    }

    public TextReader Reader { get; }

    public static LockedSourceTextSession Open(
        LockedSourceTextRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Path);
        if (request.ExpectedLength < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request));
        }

        ValidateSha256(request.ExpectedSha256);
        if (request.ForceWeakIdentity)
        {
            throw new StableReaderException(
                "strong_identity_required",
                "The locked text lane requires a strong file identity and has no weak fallback.");
        }

        var stream = new FileStream(
            request.Path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            StableFileReader.BufferSize,
            FileOptions.SequentialScan);
        HashingReadStream? hashingStream = null;
        StreamReader? reader = null;
        try
        {
            FileSignature handleBefore;
            FileSignature pathBefore;
            try
            {
                handleBefore = WindowsFileIdentity.CaptureHandle(stream.SafeFileHandle);
                pathBefore = WindowsFileIdentity.CapturePath(request.Path);
            }
            catch (WeakIdentityUnavailableException exception)
            {
                throw new StableReaderException(
                    "strong_identity_required",
                    $"The locked text lane could not capture a strong file identity: {exception.Message}");
            }

            if (handleBefore.Strength != FileIdentityStrength.Strong ||
                pathBefore.Strength != FileIdentityStrength.Strong)
            {
                throw new StableReaderException(
                    "strong_identity_required",
                    "The locked text lane received a weak file identity.");
            }
            if (!handleBefore.EquivalentTo(pathBefore))
            {
                throw new StableReaderException(
                    "changed_during_read",
                    "The opened handle did not match the current path before text consumption.");
            }
            if (handleBefore.Length != request.ExpectedLength)
            {
                throw new StableReaderException(
                    "locked_length_mismatch",
                    "The opened source length differs from its locked evidence.");
            }

            hashingStream = new HashingReadStream(
                stream,
                request.Path,
                request.Probe,
                cancellationToken);
            reader = new StreamReader(
                hashingStream,
                StrictUtf8,
                detectEncodingFromByteOrderMarks: true,
                bufferSize: StableFileReader.BufferSize,
                leaveOpen: true);
            return new LockedSourceTextSession(
                request,
                stream,
                hashingStream,
                handleBefore,
                pathBefore,
                reader);
        }
        catch
        {
            reader?.Dispose();
            hashingStream?.Dispose();
            stream.Dispose();
            throw;
        }
    }

    public LockedSourceTextCompletion Complete()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (completion != null)
        {
            return completion;
        }

        try
        {
            var buffer = new char[StableFileReader.BufferSize];
            while (Reader.Read(buffer, 0, buffer.Length) != 0)
            {
            }

            var sha256 = hashingStream.CompleteHash();
            var handleAfter = TryCaptureHandle(stream.SafeFileHandle);
            var pathAfter = TryCapturePath(request.Path);
            stopwatch.Stop();

            if (handleAfter == null || pathAfter == null ||
                !handleBefore.EquivalentTo(handleAfter) ||
                !pathBefore.EquivalentTo(pathAfter) ||
                !handleAfter.EquivalentTo(pathAfter))
            {
                return CacheFailure(
                    "changed_during_read",
                    "The handle or current-path identity changed during locked text consumption.",
                    sha256,
                    handleAfter,
                    pathAfter);
            }
            if (hashingStream.BytesRead != request.ExpectedLength ||
                hashingStream.BytesRead != handleAfter.Length)
            {
                return CacheFailure(
                    "incomplete_read",
                    "Locked text consumption did not cover the complete locked length.",
                    sha256,
                    handleAfter,
                    pathAfter);
            }
            if (!string.Equals(sha256, request.ExpectedSha256, StringComparison.OrdinalIgnoreCase))
            {
                return CacheFailure(
                    "locked_hash_mismatch",
                    "Locked text consumption produced a different complete SHA-256.",
                    sha256,
                    handleAfter,
                    pathAfter);
            }

            completion = new LockedSourceTextCompletion(
                true,
                "success",
                null,
                new FileSeal(request.Path, handleAfter, sha256, hashingStream.BytesRead),
                hashingStream.BytesRead,
                sha256,
                handleBefore,
                handleAfter,
                pathBefore,
                pathAfter,
                ToMicroseconds(stopwatch.ElapsedTicks),
                hashingStream.PeakWorkingSetBytes);
            return completion;
        }
        catch (OperationCanceledException exception)
        {
            return CacheException("cancelled", exception);
        }
        catch (DecoderFallbackException exception)
        {
            return CacheException("invalid_utf8", exception);
        }
        catch (StableReaderException exception)
        {
            return CacheException(exception.Code, exception);
        }
        catch (IOException exception)
        {
            return CacheException("io_error", exception);
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        Reader.Dispose();
        hashingStream.Dispose();
        stream.Dispose();
    }

    private LockedSourceTextCompletion CacheException(string outcome, Exception exception)
    {
        stopwatch.Stop();
        completion = new LockedSourceTextCompletion(
            false,
            outcome,
            exception.Message,
            null,
            hashingStream.BytesRead,
            null,
            handleBefore,
            TryCaptureHandle(stream.SafeFileHandle),
            pathBefore,
            TryCapturePath(request.Path),
            ToMicroseconds(stopwatch.ElapsedTicks),
            hashingStream.PeakWorkingSetBytes);
        return completion;
    }

    private LockedSourceTextCompletion CacheFailure(
        string outcome,
        string message,
        string sha256,
        FileSignature? handleAfter,
        FileSignature? pathAfter)
    {
        completion = new LockedSourceTextCompletion(
            false,
            outcome,
            message,
            null,
            hashingStream.BytesRead,
            sha256,
            handleBefore,
            handleAfter,
            pathBefore,
            pathAfter,
            ToMicroseconds(stopwatch.ElapsedTicks),
            hashingStream.PeakWorkingSetBytes);
        return completion;
    }

    private static FileSignature? TryCaptureHandle(
        Microsoft.Win32.SafeHandles.SafeFileHandle handle)
    {
        try
        {
            return WindowsFileIdentity.CaptureHandle(handle);
        }
        catch (Exception exception) when (
            exception is IOException or Win32Exception or WeakIdentityUnavailableException)
        {
            return null;
        }
    }

    private static FileSignature? TryCapturePath(string path)
    {
        try
        {
            return WindowsFileIdentity.CapturePath(path);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or Win32Exception or
                WeakIdentityUnavailableException)
        {
            return null;
        }
    }

    private static void ValidateSha256(string sha256)
    {
        if (sha256.Length != 64 || sha256.Any(value => !Uri.IsHexDigit(value)))
        {
            throw new ArgumentException("ExpectedSha256 must contain exactly 64 hexadecimal characters.");
        }
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return checked(elapsedTicks * 1_000_000L / Stopwatch.Frequency);
    }

    private sealed class HashingReadStream : Stream
    {
        private readonly FileStream inner;
        private readonly string path;
        private readonly IReadProgressProbe? probe;
        private readonly CancellationToken cancellationToken;
        private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        private readonly byte[] prefix = new byte[4];
        private int prefixLength;
        private int reads;
        private bool hashCompleted;

        public HashingReadStream(
            FileStream inner,
            string path,
            IReadProgressProbe? probe,
            CancellationToken cancellationToken)
        {
            this.inner = inner;
            this.path = path;
            this.probe = probe;
            this.cancellationToken = cancellationToken;
            PeakWorkingSetBytes = SampleWorkingSet();
        }

        public long BytesRead { get; private set; }

        public long PeakWorkingSetBytes { get; private set; }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => inner.Length;

        public override long Position
        {
            get => BytesRead;
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            return Read(buffer.AsSpan(offset, count));
        }

        public override int Read(Span<byte> buffer)
        {
            EnsureReadable();
            cancellationToken.ThrowIfCancellationRequested();
            var count = inner.Read(buffer[..Math.Min(buffer.Length, StableFileReader.BufferSize)]);
            Observe(buffer[..count]);
            return count;
        }

        public override async ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            EnsureReadable();
            this.cancellationToken.ThrowIfCancellationRequested();
            cancellationToken.ThrowIfCancellationRequested();
            var count = await inner.ReadAsync(
                buffer[..Math.Min(buffer.Length, StableFileReader.BufferSize)],
                cancellationToken).ConfigureAwait(false);
            Observe(buffer.Span[..count]);
            return count;
        }

        public string CompleteHash()
        {
            if (hashCompleted)
            {
                throw new InvalidOperationException("The locked text hash was already completed.");
            }

            hashCompleted = true;
            return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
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
            if (disposing)
            {
                hash.Dispose();
            }
            base.Dispose(disposing);
        }

        private void Observe(ReadOnlySpan<byte> bytes)
        {
            if (bytes.Length == 0)
            {
                PeakWorkingSetBytes = Math.Max(PeakWorkingSetBytes, SampleWorkingSet());
                return;
            }

            ValidateBom(bytes);
            hash.AppendData(bytes);
            BytesRead = checked(BytesRead + bytes.Length);
            if (probe != null)
            {
                try
                {
                    probe.OnBytesRead(path, 1, BytesRead);
                }
                catch (Exception exception)
                {
                    throw new ProbeExecutionException(path, 1, exception);
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            reads++;
            if ((reads & 15) == 0)
            {
                PeakWorkingSetBytes = Math.Max(PeakWorkingSetBytes, SampleWorkingSet());
            }
        }

        private void ValidateBom(ReadOnlySpan<byte> bytes)
        {
            var copy = Math.Min(prefix.Length - prefixLength, bytes.Length);
            bytes[..copy].CopyTo(prefix.AsSpan(prefixLength));
            prefixLength += copy;
            var utf16 = prefixLength >= 2 &&
                ((prefix[0] == 0xff && prefix[1] == 0xfe) ||
                 (prefix[0] == 0xfe && prefix[1] == 0xff));
            var utf32BigEndian = prefixLength >= 4 &&
                prefix[0] == 0x00 && prefix[1] == 0x00 &&
                prefix[2] == 0xfe && prefix[3] == 0xff;
            if (utf16 || utf32BigEndian)
            {
                throw new DecoderFallbackException("Unity YAML locked text must use UTF-8.");
            }
        }

        private void EnsureReadable()
        {
            ObjectDisposedException.ThrowIf(hashCompleted, this);
        }

        private static long SampleWorkingSet()
        {
            return Process.GetCurrentProcess().WorkingSet64;
        }
    }
}
