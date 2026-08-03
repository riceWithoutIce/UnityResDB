using System.Text;

namespace Rice.UnityResDB.ParserSelection;

internal sealed class StrictUnityYamlEventAdapter : IYamlEventAdapter
{
    private const long DefaultMaximumInputBytes = 4L * 1024L * 1024L * 1024L;

    public string CandidateName => "StrictUnityYamlV1";

    public int MaximumRetainedScalarCharacters =>
        StreamingScalarAccumulator.MaximumMaterializedCharacters;

    public ParseOutcome Parse(
        string path,
        CancellationToken cancellationToken,
        long? maximumInputBytes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (maximumInputBytes is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumInputBytes));
        }

        try
        {
            var fileStream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                64 * 1024,
                FileOptions.SequentialScan);
            using Stream stream = new MaximumReadStream(
                fileStream,
                maximumInputBytes ?? DefaultMaximumInputBytes);
            using var text = new StreamReader(
                stream,
                new UTF8Encoding(false, true),
                detectEncodingFromByteOrderMarks: true,
                bufferSize: 64 * 1024,
                leaveOpen: false);
            using var source = new StrictYamlCharacterReader(text, cancellationToken);
            return ParseOutcome.Passed(new StrictUnityYamlParser(source, cancellationToken).Parse());
        }
        catch (ParserSelectionException exception)
        {
            return ParseOutcome.Failed(exception.Code, exception);
        }
        catch (OperationCanceledException exception)
        {
            return ParseOutcome.Failed("cancelled", exception);
        }
        catch (DecoderFallbackException exception)
        {
            return ParseOutcome.Failed("invalid_utf8", exception);
        }
        catch (IOException exception)
        {
            return ParseOutcome.Failed("io_error", exception);
        }
        catch (OverflowException exception)
        {
            return ParseOutcome.Failed("input_limit", exception);
        }
    }

    private sealed class MaximumReadStream : Stream
    {
        private readonly Stream inner;
        private readonly long maximumBytes;
        private long bytesRead;

        public MaximumReadStream(Stream inner, long maximumBytes)
        {
            this.inner = inner;
            this.maximumBytes = maximumBytes;
            if (inner.Length > maximumBytes)
            {
                inner.Dispose();
                throw new ParserSelectionException(
                    "input_size_limit",
                    $"Input exceeds the {maximumBytes}-byte strict Parser limit.");
            }
        }

        public override bool CanRead => inner.CanRead;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => inner.Length;

        public override long Position
        {
            get => bytesRead;
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            ArgumentNullException.ThrowIfNull(buffer);
            if (offset < 0 || count < 0 || buffer.Length - offset < count)
            {
                throw new ArgumentOutOfRangeException(nameof(offset));
            }
            return ReadCore(buffer.AsSpan(offset, count));
        }

        public override int Read(Span<byte> buffer)
        {
            return ReadCore(buffer);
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
                inner.Dispose();
            }
            base.Dispose(disposing);
        }

        private int ReadCore(Span<byte> buffer)
        {
            if (buffer.IsEmpty)
            {
                return 0;
            }
            if (bytesRead == maximumBytes)
            {
                Span<byte> probe = stackalloc byte[1];
                if (inner.Read(probe) != 0)
                {
                    throw new ParserSelectionException(
                        "input_size_limit",
                        $"Input grew beyond the {maximumBytes}-byte strict Parser limit.");
                }
                return 0;
            }

            var allowed = (int)Math.Min(buffer.Length, maximumBytes - bytesRead);
            var read = inner.Read(buffer[..allowed]);
            bytesRead += read;
            return read;
        }
    }
}
