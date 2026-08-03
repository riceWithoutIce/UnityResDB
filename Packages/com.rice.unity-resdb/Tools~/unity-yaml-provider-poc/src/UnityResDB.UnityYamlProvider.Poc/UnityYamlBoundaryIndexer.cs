using System.Buffers;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

namespace Rice.UnityResDB.UnityYamlProvider;

internal static class UnityYamlBoundaryIndexer
{
    private const int MaximumHeaderBytes = 160;
    private const string YamlDirective = "%YAML 1.1";
    private const string TagDirective = "%TAG !u! tag:unity3d.com,2011:";

    private static readonly Regex HeaderPattern = new(
        "^--- !u!(?<class>[0-9]+) &(?<anchor>-?[0-9]+)(?<stripped> stripped)?$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static UnityYamlBoundaryIndex Build(
        SafeFileHandle handle,
        DocumentRangeParseRequest request,
        SessionResourceLedger resources,
        Action<long> observeWorkingSet,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(handle);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(observeWorkingSet);

        var limits = request.Limits;
        var byteBuffer = ArrayPool<byte>.Shared.Rent(limits.ReadBufferBytes);
        var charBuffer = ArrayPool<char>.Shared.Rent(limits.ReadBufferBytes);
        resources.Acquire("buffer", 2);
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var decoder = StrictUtf8.GetDecoder();
            var scanner = new BoundaryLineScanner(limits);
            var offset = 0L;
            byte previousTwo = 0;
            byte previousOne = 0;
            var rollingCount = 0;
            while (offset < request.ExpectedLength)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var requested = (int)Math.Min(byteBuffer.Length, request.ExpectedLength - offset);
                var count = RandomAccess.Read(handle, byteBuffer.AsSpan(0, requested), offset);
                if (count == 0)
                {
                    throw new DocumentRangePocException(
                        "incomplete_read",
                        "The boundary index reached EOF before the locked source length.",
                        byteOffset: offset);
                }

                var bytes = byteBuffer.AsSpan(0, count);
                hash.AppendData(bytes);
                ValidateUtf8(decoder, bytes, charBuffer, flush: false);
                for (var index = 0; index < bytes.Length; index++)
                {
                    var absoluteOffset = checked(offset + index);
                    var current = bytes[index];
                    if (rollingCount >= 2 && previousTwo == 0xef &&
                        previousOne == 0xbb && current == 0xbf && absoluteOffset - 2 != 0)
                    {
                        throw new DocumentRangePocException(
                            "invalid_utf8_bom",
                            "A UTF-8 BOM is allowed only at source byte zero.",
                            byteOffset: absoluteOffset - 2);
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
                observeWorkingSet(DocumentRangeProcessMetrics.SampleWorkingSet());
            }

            if (RandomAccess.Read(handle, byteBuffer.AsSpan(0, 1), offset) != 0)
            {
                throw new DocumentRangePocException(
                    "locked_length_mismatch",
                    "The source contains bytes beyond its locked length.",
                    byteOffset: offset);
            }

            ValidateUtf8(decoder, ReadOnlySpan<byte>.Empty, charBuffer, flush: true);
            scanner.Complete(offset);
            var sha256 = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
            if (!string.Equals(sha256, request.ExpectedSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new DocumentRangePocException(
                    "locked_hash_mismatch",
                    "The boundary-index SHA-256 differs from locked source evidence.");
            }

            return scanner.CreateIndex(offset, sha256);
        }
        catch (DecoderFallbackException exception)
        {
            throw new DocumentRangePocException(
                "invalid_utf8",
                "The document-range source is not strict UTF-8.",
                innerException: exception);
        }
        finally
        {
            ArrayPool<char>.Shared.Return(charBuffer);
            ArrayPool<byte>.Shared.Return(byteBuffer);
            resources.Release("buffer", 2);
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

    private sealed class BoundaryLineScanner
    {
        private readonly DocumentRangeParallelismLimits limits;
        private readonly byte[] line = new byte[MaximumHeaderBytes + 1];
        private readonly List<BoundaryStart> boundaries = new();
        private int lineLength;
        private bool lineOverflow;
        private bool captureLine = true;
        private bool atLineStart = true;
        private bool sawYamlDirective;
        private bool sawTagDirective;
        private long currentLine = 1;
        private long lineStartOffset;
        private int bomBytes;
        private bool bomResolved;

        public BoundaryLineScanner(DocumentRangeParallelismLimits limits)
        {
            this.limits = limits;
        }

        public void Accept(byte value, long absoluteOffset)
        {
            if (!bomResolved)
            {
                ResolveBom(value, absoluteOffset);
                if (!bomResolved || absoluteOffset < bomBytes)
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
                captureLine = boundaries.Count == 0 || value == (byte)'-';
            }

            if (value == (byte)'\n')
            {
                ProcessLine();
                currentLine++;
                atLineStart = true;
                return;
            }

            if (captureLine)
            {
                if (lineLength < line.Length)
                {
                    line[lineLength++] = value;
                }
                else
                {
                    lineOverflow = true;
                }
            }
        }

        public void Complete(long sourceLength)
        {
            if (!bomResolved)
            {
                throw new DocumentRangePocException(
                    "empty_source",
                    "The document-range source is empty.");
            }
            if (!atLineStart)
            {
                ProcessLine();
            }
            if (!sawYamlDirective || !sawTagDirective)
            {
                throw new DocumentRangePocException(
                    "unity_directive_envelope_required",
                    "The source must contain the reviewed %YAML and %TAG envelope.");
            }
            if (boundaries.Count == 0)
            {
                throw new DocumentRangePocException(
                    "unity_document_required",
                    "The source contains no Unity YAML document header.");
            }

            for (var index = 0; index < boundaries.Count; index++)
            {
                var end = index + 1 < boundaries.Count
                    ? boundaries[index + 1].StartByteOffset
                    : sourceLength;
                boundaries[index] = boundaries[index] with { EndByteOffsetExclusive = end };
            }
        }

        public UnityYamlBoundaryIndex CreateIndex(long sourceLength, string sha256)
        {
            var documents = boundaries.Select((value, ordinal) =>
                new UnityYamlDocumentBoundary(
                    ordinal,
                    value.StartByteOffset,
                    value.EndByteOffsetExclusive,
                    value.StartPhysicalLine,
                    value.ClassId,
                    value.Anchor,
                    value.Stripped)).ToArray();
            return new UnityYamlBoundaryIndex(
                sourceLength,
                sha256,
                bomBytes,
                documents[0].StartByteOffset,
                documents);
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
                bomBytes = 3;
                bomResolved = true;
                lineStartOffset = 3;
                return;
            }

            if (absoluteOffset is 1 or 2)
            {
                throw new DocumentRangePocException(
                    "invalid_utf8_bom",
                    "The source starts with an incomplete or invalid UTF-8 BOM.",
                    byteOffset: 0);
            }

            bomResolved = true;
            bomBytes = 0;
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

            if (boundaries.Count == 0)
            {
                if (lineOverflow)
                {
                    throw new DocumentRangePocException(
                        "unity_preamble_limit",
                        "The Unity YAML preamble exceeds the bounded line limit.",
                        byteOffset: lineStartOffset);
                }

                var value = DecodeAscii(effectiveLength);
                if (string.Equals(value, YamlDirective, StringComparison.Ordinal))
                {
                    if (sawYamlDirective || sawTagDirective)
                    {
                        throw InvalidDirective();
                    }
                    sawYamlDirective = true;
                    return;
                }
                if (string.Equals(value, TagDirective, StringComparison.Ordinal))
                {
                    if (!sawYamlDirective || sawTagDirective)
                    {
                        throw InvalidDirective();
                    }
                    sawTagDirective = true;
                    return;
                }
                if (value.Length == 0 || value.StartsWith('#'))
                {
                    return;
                }
                if (!sawYamlDirective || !sawTagDirective)
                {
                    throw InvalidDirective();
                }

                AddBoundary(value, lineStartOffset, currentLine, lineOverflow);
                return;
            }

            if (effectiveLength < 3 || line[0] != (byte)'-' ||
                line[1] != (byte)'-' || line[2] != (byte)'-')
            {
                return;
            }

            var markerDelimited = effectiveLength == 3 ||
                line[3] is (byte)' ' or (byte)'\t';
            if (!markerDelimited)
            {
                return;
            }

            AddBoundary(DecodeAscii(effectiveLength), lineStartOffset, currentLine, lineOverflow);
        }

        private void AddBoundary(
            string value,
            long startByteOffset,
            long startPhysicalLine,
            bool overflow)
        {
            if (overflow)
            {
                throw new DocumentRangePocException(
                    "unity_header_limit",
                    $"Unity document header exceeds {MaximumHeaderBytes} bytes.",
                    boundaries.Count,
                    startByteOffset);
            }

            var match = HeaderPattern.Match(value);
            if (!match.Success ||
                !long.TryParse(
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
                throw new DocumentRangePocException(
                    "invalid_unity_document_header",
                    "The boundary index encountered an invalid Unity document header.",
                    boundaries.Count,
                    startByteOffset);
            }

            if (boundaries.Count >= limits.MaximumDocumentCount ||
                checked((long)(boundaries.Count + 1) *
                    DocumentRangeParallelismLimits.BoundaryIndexBytesPerDocument) >
                limits.MaximumBoundaryIndexBytes)
            {
                throw new DocumentRangePocException(
                    "boundary_index_limit",
                    "The document boundary index exceeded its shared hard limit.",
                    boundaries.Count,
                    startByteOffset);
            }

            boundaries.Add(new BoundaryStart(
                startByteOffset,
                0,
                startPhysicalLine,
                classId,
                anchor,
                match.Groups["stripped"].Success));
        }

        private string DecodeAscii(int length)
        {
            for (var index = 0; index < length; index++)
            {
                if (line[index] > 0x7f)
                {
                    throw new DocumentRangePocException(
                        "invalid_unity_document_header",
                        "Unity directives and document headers must be ASCII.",
                        boundaries.Count,
                        lineStartOffset);
                }
            }
            return Encoding.ASCII.GetString(line, 0, length);
        }

        private DocumentRangePocException InvalidDirective()
        {
            return new DocumentRangePocException(
                "invalid_unity_directive_envelope",
                "The Unity YAML directive envelope is missing, duplicated, or out of order.",
                byteOffset: lineStartOffset);
        }

        private sealed record BoundaryStart(
            long StartByteOffset,
            long EndByteOffsetExclusive,
            long StartPhysicalLine,
            long ClassId,
            long Anchor,
            bool Stripped);
    }
}

internal static class UnityYamlDocumentRangePartitioner
{
    public static IReadOnlyList<UnityYamlDocumentRange> Create(
        UnityYamlBoundaryIndex index,
        DocumentRangeParallelismLimits limits)
    {
        ArgumentNullException.ThrowIfNull(index);
        ArgumentNullException.ThrowIfNull(limits);
        if (index.Documents.Count == 0)
        {
            throw new DocumentRangePocException(
                "unity_document_required",
                "Cannot partition a source without Unity YAML documents.");
        }

        if (limits.LaneCount > 1)
        {
            if (index.Documents.Count < 2)
            {
                throw new DocumentRangePocException(
                    "range_parallelism_ineligible",
                    "The source has fewer than two indivisible Unity YAML documents.",
                    0,
                    index.Documents[0].StartByteOffset);
            }

            var maximumDocumentBytes = index.Documents.Max(value => value.Length);
            if (checked(maximumDocumentBytes * 100L) >
                checked(index.SourceLength * limits.MaximumDominantDocumentPercent))
            {
                var dominant = index.Documents.OrderByDescending(value => value.Length).First();
                throw new DocumentRangePocException(
                    "range_parallelism_ineligible",
                    "One indivisible Unity YAML document exceeds the locked dominant-document guard.",
                    dominant.Ordinal,
                    dominant.StartByteOffset);
            }
        }

        var rangeCount = Math.Min(limits.LaneCount, index.Documents.Count);
        var ranges = new List<UnityYamlDocumentRange>(rangeCount);
        var firstDocument = 0;
        var rangeStart = 0L;
        for (var rangeIndex = 0; rangeIndex < rangeCount - 1; rangeIndex++)
        {
            var remainingRanges = rangeCount - rangeIndex;
            var minimumEndExclusive = firstDocument + 1;
            var maximumEndExclusive = index.Documents.Count - (remainingRanges - 1);
            var targetLength = (index.SourceLength - rangeStart) / remainingRanges;
            var bestEndExclusive = minimumEndExclusive;
            var bestDifference = long.MaxValue;
            for (var endExclusive = minimumEndExclusive;
                endExclusive <= maximumEndExclusive;
                endExclusive++)
            {
                var candidateEnd = index.Documents[endExclusive].StartByteOffset;
                var difference = Math.Abs(checked(candidateEnd - rangeStart - targetLength));
                if (difference < bestDifference)
                {
                    bestDifference = difference;
                    bestEndExclusive = endExclusive;
                }
            }

            var end = index.Documents[bestEndExclusive].StartByteOffset;
            ranges.Add(CreateRange(
                index,
                rangeIndex,
                firstDocument,
                bestEndExclusive,
                rangeStart,
                end));
            firstDocument = bestEndExclusive;
            rangeStart = end;
        }

        ranges.Add(CreateRange(
            index,
            ranges.Count,
            firstDocument,
            index.Documents.Count,
            rangeStart,
            index.SourceLength));
        ValidateCoverage(index, ranges);
        return ranges;
    }

    private static UnityYamlDocumentRange CreateRange(
        UnityYamlBoundaryIndex index,
        int rangeIndex,
        int firstDocument,
        int endDocumentExclusive,
        long start,
        long end)
    {
        return new UnityYamlDocumentRange(
            rangeIndex,
            start,
            end,
            firstDocument,
            endDocumentExclusive - firstDocument,
            index.Documents[firstDocument].StartPhysicalLine,
            rangeIndex != 0);
    }

    private static void ValidateCoverage(
        UnityYamlBoundaryIndex index,
        IReadOnlyList<UnityYamlDocumentRange> ranges)
    {
        var nextByte = 0L;
        var nextDocument = 0;
        foreach (var range in ranges)
        {
            if (range.StartByteOffset != nextByte ||
                range.FirstDocumentOrdinal != nextDocument ||
                range.Length <= 0 || range.DocumentCount <= 0)
            {
                throw new DocumentRangePocException(
                    "range_receipt_mismatch",
                    "Virtual document ranges contain a gap, overlap, or empty interval.");
            }
            nextByte = range.EndByteOffsetExclusive;
            nextDocument = checked(nextDocument + range.DocumentCount);
        }
        if (nextByte != index.SourceLength || nextDocument != index.Documents.Count)
        {
            throw new DocumentRangePocException(
                "range_receipt_mismatch",
                "Virtual document ranges do not cover the complete source exactly once.");
        }
    }
}
