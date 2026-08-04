using System.Buffers;
using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.UnityYamlProvider;

internal static class DocumentRangeV4IndependentIntegrityScanner
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static DocumentRangeV4IndependentIntegrityResult Scan(
        DocumentRangeV4IntegrityLane lane,
        DocumentRangeV4Plan plan,
        Action<long>? onBytesRead,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(lane);
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.SourceLength < 1)
        {
            throw Failure(
                DocumentRangeV4IntegrityReductionCodes.EmptySource,
                "The independent integrity source is empty.");
        }

        var charBuffer = ArrayPool<char>.Shared.Rent(lane.Buffer.Length);
        lane.Resources.Acquire("integrity_utf8_buffer");
        var hashAcquired = false;
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            lane.Resources.Acquire("integrity_sha256");
            hashAcquired = true;
            var decoder = StrictUtf8.GetDecoder();
            var scanner = new CompleteEnvelopeScanner(plan);
            var offset = 0L;
            byte previousTwo = 0;
            byte previousOne = 0;
            var rollingCount = 0;
            while (offset < plan.SourceLength)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var requested = (int)Math.Min(
                    lane.Buffer.LongLength,
                    plan.SourceLength - offset);
                var count = RandomAccess.Read(
                    lane.SourceHandle,
                    lane.Buffer.AsSpan(0, requested),
                    offset);
                if (count == 0)
                {
                    throw Failure(
                        DocumentRangeV4IntegrityReductionCodes.IncompleteIntegrityRead,
                        "The independent integrity lane reached EOF before the locked length.");
                }
                onBytesRead?.Invoke(checked(offset + count));

                hash.AppendData(lane.Buffer, 0, count);
                ValidateUtf8(
                    decoder,
                    lane.Buffer.AsSpan(0, count),
                    charBuffer,
                    flush: false);
                for (var index = 0; index < count; index++)
                {
                    var absoluteOffset = checked(offset + index);
                    var current = lane.Buffer[index];
                    if (rollingCount >= 2 && previousTwo == 0xef &&
                        previousOne == 0xbb && current == 0xbf &&
                        absoluteOffset - 2 != 0)
                    {
                        throw Failure(
                            DocumentRangeV4IntegrityReductionCodes.InvalidUtf8Bom,
                            "A UTF-8 BOM is allowed only at source byte zero.");
                    }
                    scanner.Accept(current, absoluteOffset);
                    previousTwo = previousOne;
                    previousOne = current;
                    if (rollingCount < 2)
                    {
                        rollingCount++;
                    }
                }

                offset = checked(offset + count);
            }

            if (RandomAccess.Read(lane.SourceHandle, lane.Buffer.AsSpan(0, 1), offset) != 0)
            {
                throw Failure(
                    DocumentRangeV4IntegrityReductionCodes.LockedLengthMismatch,
                    "The independent integrity source grew beyond its locked length.");
            }
            ValidateUtf8(decoder, ReadOnlySpan<byte>.Empty, charBuffer, flush: true);
            var completed = scanner.Complete(offset);
            return completed with
            {
                Sha256 = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant(),
                BytesRead = offset
            };
        }
        catch (DecoderFallbackException exception)
        {
            throw Failure(
                DocumentRangeV4IntegrityReductionCodes.InvalidUtf8,
                "The independent integrity source is not strict UTF-8.",
                exception);
        }
        finally
        {
            if (hashAcquired)
            {
                lane.Resources.Release("integrity_sha256");
            }
            ArrayPool<char>.Shared.Return(charBuffer);
            lane.Resources.Release("integrity_utf8_buffer");
        }
    }

    private static void ValidateUtf8(
        Decoder decoder,
        ReadOnlySpan<byte> bytes,
        char[] charBuffer,
        bool flush)
    {
        do
        {
            decoder.Convert(
                bytes,
                charBuffer,
                flush,
                out var bytesUsed,
                out _,
                out var completed);
            bytes = bytes[bytesUsed..];
            if (completed)
            {
                return;
            }
        }
        while (!bytes.IsEmpty);

        if (flush)
        {
            decoder.Convert(
                ReadOnlySpan<byte>.Empty,
                charBuffer,
                true,
                out _,
                out _,
                out _);
        }
    }

    private static DocumentRangeV4CapacityException Failure(
        string code,
        string message,
        Exception? innerException = null)
    {
        return new DocumentRangeV4CapacityException(code, message, innerException);
    }

    private sealed class CompleteEnvelopeScanner
    {
        private static ReadOnlySpan<byte> YamlDirective => "%YAML 1.1"u8;
        private static ReadOnlySpan<byte> TagDirective =>
            "%TAG !u! tag:unity3d.com,2011:"u8;

        private readonly DocumentRangeV4Plan plan;
        private readonly DocumentRangeV4CoordinateBase?[] coordinates;
        private readonly byte[] line =
            new byte[UnityYamlV2HeaderGrammar.MaximumHeaderBytes + 1];
        private int lineLength;
        private bool lineOverflow;
        private bool captureLine = true;
        private bool atLineStart = true;
        private bool sawYamlDirective;
        private bool sawTagDirective;
        private bool sawFirstDocument;
        private bool bomResolved;
        private long currentLine = 1;
        private long lineStartOffset;
        private int nextRangeIndex = 1;

        public CompleteEnvelopeScanner(DocumentRangeV4Plan plan)
        {
            this.plan = plan;
            coordinates = new DocumentRangeV4CoordinateBase?[plan.Ranges.Count];
            coordinates[0] = new DocumentRangeV4CoordinateBase(0, 0, 0, 1);
        }

        public int BomBytes { get; private set; }

        public int DocumentCount { get; private set; }

        public long PhysicalLineCount => currentLine;

        public void Accept(byte value, long absoluteOffset)
        {
            if (!bomResolved)
            {
                ResolveBom(value, absoluteOffset);
                if (!bomResolved || absoluteOffset < BomBytes)
                {
                    return;
                }
            }

            if (atLineStart)
            {
                atLineStart = false;
                lineStartOffset = absoluteOffset;
                lineLength = 0;
                lineOverflow = false;
                captureLine = DocumentCount == 0 || value is (byte)'-' or (byte)'%';
            }

            if (value == (byte)'\n')
            {
                ProcessLine();
                currentLine++;
                atLineStart = true;
                return;
            }

            if (!captureLine)
            {
                return;
            }
            if (lineLength < line.Length)
            {
                line[lineLength++] = value;
            }
            else
            {
                lineOverflow = true;
            }
        }

        public DocumentRangeV4IndependentIntegrityResult Complete(long sourceLength)
        {
            if (!bomResolved)
            {
                throw Failure(
                    DocumentRangeV4IntegrityReductionCodes.InvalidUtf8Bom,
                    "The source starts with an incomplete UTF-8 BOM.");
            }
            if (!atLineStart)
            {
                ProcessLine();
            }
            if (!sawYamlDirective || !sawTagDirective)
            {
                throw Failure(
                    DocumentRangeV4IntegrityReductionCodes.UnityDirectiveEnvelopeRequired,
                    "The source must contain the reviewed %YAML and %TAG envelope.");
            }
            if (!sawFirstDocument || DocumentCount == 0)
            {
                throw Failure(
                    DocumentRangeV4IntegrityReductionCodes.UnityDocumentRequired,
                    "The source contains no Unity YAML document header.");
            }
            if (nextRangeIndex != plan.Ranges.Count)
            {
                throw Failure(
                    DocumentRangeV4IntegrityReductionCodes.CoordinateBaseMissing,
                    "The integrity lane did not validate every planned range boundary.");
            }
            if (sourceLength != plan.SourceLength)
            {
                throw Failure(
                    DocumentRangeV4IntegrityReductionCodes.LockedLengthMismatch,
                    "The integrity length differs from the immutable range plan.");
            }

            var values = coordinates.Select(value => value ?? throw Failure(
                DocumentRangeV4IntegrityReductionCodes.CoordinateBaseMissing,
                "A final range has no global coordinate base.")).ToArray();
            var lineCounts = new long[values.Length];
            for (var index = 0; index < values.Length; index++)
            {
                lineCounts[index] = index + 1 < values.Length
                    ? checked(values[index + 1].GlobalPhysicalLine -
                        values[index].GlobalPhysicalLine)
                    : checked(PhysicalLineCount - values[index].GlobalPhysicalLine + 1);
                if (lineCounts[index] < 1)
                {
                    throw Failure(
                        DocumentRangeV4CapacityCodes.ReductionFailed,
                        "A final range has an invalid physical-line interval.");
                }
            }

            return new DocumentRangeV4IndependentIntegrityResult(
                sourceLength,
                Sha256: string.Empty,
                BomBytes,
                DocumentCount,
                PhysicalLineCount,
                BytesRead: 0,
                values,
                lineCounts);
        }

        private void ProcessLine()
        {
            if (!captureLine)
            {
                return;
            }
            var effectiveLength = lineLength;
            if (effectiveLength > 0 && line[effectiveLength - 1] == (byte)'\r')
            {
                effectiveLength--;
            }
            var value = line.AsSpan(0, Math.Min(effectiveLength, line.Length));
            if (DocumentCount == 0)
            {
                if (lineOverflow)
                {
                    throw Failure(
                        DocumentRangeV4IntegrityReductionCodes.UnityHeaderLimit,
                        "The Unity YAML preamble exceeds the bounded line limit.");
                }
                if (value.SequenceEqual(YamlDirective))
                {
                    if (sawYamlDirective || sawTagDirective)
                    {
                        throw InvalidDirectiveEnvelope();
                    }
                    sawYamlDirective = true;
                    return;
                }
                if (value.SequenceEqual(TagDirective))
                {
                    if (!sawYamlDirective || sawTagDirective)
                    {
                        throw InvalidDirectiveEnvelope();
                    }
                    sawTagDirective = true;
                    return;
                }
                if (value.IsEmpty || value[0] == (byte)'#')
                {
                    return;
                }
                if (!sawYamlDirective || !sawTagDirective)
                {
                    throw InvalidDirectiveEnvelope();
                }
            }
            else
            {
                if (!value.IsEmpty && value[0] == (byte)'%')
                {
                    throw InvalidDirectiveEnvelope();
                }
                if (!UnityYamlV2HeaderGrammar.LooksLikeDocumentMarker(value))
                {
                    return;
                }
            }

            if (lineOverflow || !UnityYamlV2HeaderGrammar.TryParse(
                value,
                out _,
                out _,
                out _))
            {
                throw Failure(
                    lineOverflow
                        ? DocumentRangeV4IntegrityReductionCodes.UnityHeaderLimit
                        : DocumentRangeV4IntegrityReductionCodes.InvalidUnityDocumentHeader,
                    lineOverflow
                        ? "A Unity document header exceeds the reviewed bounded limit."
                        : "The integrity lane encountered an invalid Unity document header.");
            }

            if (!sawFirstDocument)
            {
                if (lineStartOffset != plan.FirstDocumentStartByteOffset)
                {
                    throw Failure(
                        DocumentRangeV4IntegrityReductionCodes.CoordinateBaseMissing,
                        "The first Unity document does not match the immutable plan.");
                }
                sawFirstDocument = true;
            }
            if (nextRangeIndex < plan.Ranges.Count)
            {
                var next = plan.Ranges[nextRangeIndex];
                if (lineStartOffset > next.StartByteOffset)
                {
                    throw Failure(
                        DocumentRangeV4IntegrityReductionCodes.CoordinateBaseMissing,
                        "A planned range boundary is not a validated document start.");
                }
                if (lineStartOffset == next.StartByteOffset)
                {
                    coordinates[nextRangeIndex] = new DocumentRangeV4CoordinateBase(
                        nextRangeIndex,
                        lineStartOffset,
                        DocumentCount,
                        currentLine);
                    nextRangeIndex++;
                }
            }
            DocumentCount = checked(DocumentCount + 1);
        }

        private void ResolveBom(byte value, long absoluteOffset)
        {
            if (absoluteOffset == 0 && value == 0xef)
            {
                return;
            }
            if (absoluteOffset == 1 && value == 0xbb)
            {
                return;
            }
            if (absoluteOffset == 2 && value == 0xbf)
            {
                BomBytes = 3;
                bomResolved = true;
                return;
            }
            if (absoluteOffset is 1 or 2)
            {
                throw Failure(
                    DocumentRangeV4IntegrityReductionCodes.InvalidUtf8Bom,
                    "The source starts with an invalid UTF-8 BOM.");
            }
            bomResolved = true;
            BomBytes = 0;
        }

        private static DocumentRangeV4CapacityException InvalidDirectiveEnvelope()
        {
            return Failure(
                DocumentRangeV4IntegrityReductionCodes.InvalidUnityDirectiveEnvelope,
                "The Unity YAML directive envelope is missing, duplicated, or out of order.");
        }
    }
}
