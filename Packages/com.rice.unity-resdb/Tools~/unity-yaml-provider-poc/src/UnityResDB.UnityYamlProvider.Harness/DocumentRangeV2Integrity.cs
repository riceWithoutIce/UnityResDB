using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV2IntegrityResult(
    long SourceLength,
    string Sha256,
    int BomBytes,
    int DocumentCount,
    long PhysicalLineCount,
    long BytesRead);

internal static class ProgressiveUnityYamlIntegrityScanner
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static async Task<DocumentRangeV2IntegrityResult> ScanAsync(
        SafeFileHandle sourceHandle,
        DocumentRangeV2ParseRequest request,
        DocumentRangeV2Plan plan,
        Func<DocumentRangeV2RunnableRange, ValueTask> publishRangeAsync,
        SessionResourceLedger resources,
        Action observeWorkingSet,
        System.Diagnostics.Stopwatch stopwatch,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(sourceHandle);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(publishRangeAsync);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(observeWorkingSet);
        ArgumentNullException.ThrowIfNull(stopwatch);

        await publishRangeAsync(new DocumentRangeV2RunnableRange(
            plan.Ranges[0],
            new DocumentRangeV2CoordinateBase(
                0,
                0,
                0,
                1,
                stopwatch.ElapsedMilliseconds))).ConfigureAwait(false);
        await Task.Yield();

        var byteBuffer = ArrayPool<byte>.Shared.Rent(request.Limits.ReadBufferBytes);
        var charBuffer = ArrayPool<char>.Shared.Rent(request.Limits.ReadBufferBytes);
        resources.Acquire("integrity_cursor");
        resources.Acquire("integrity_buffer", 2);
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var decoder = StrictUtf8.GetDecoder();
            var scanner = new ProgressiveLineScanner(plan, request.Limits, stopwatch);
            var offset = 0L;
            byte previousTwo = 0;
            byte previousOne = 0;
            var rollingCount = 0;
            while (offset < request.ExpectedLength)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var requested = (int)Math.Min(
                    byteBuffer.Length,
                    request.ExpectedLength - offset);
                var count = RandomAccess.Read(
                    sourceHandle,
                    byteBuffer.AsSpan(0, requested),
                    offset);
                if (count == 0)
                {
                    throw new DocumentRangeV2Exception(
                        "incomplete_integrity_read",
                        "The integrity scanner reached EOF before the locked source length.",
                        byteOffset: offset);
                }

                hash.AppendData(byteBuffer, 0, count);
                ValidateUtf8(
                    decoder,
                    byteBuffer.AsSpan(0, count),
                    charBuffer,
                    flush: false);
                for (var index = 0; index < count; index++)
                {
                    var absoluteOffset = checked(offset + index);
                    var current = byteBuffer[index];
                    if (rollingCount >= 2 && previousTwo == 0xef && previousOne == 0xbb &&
                        current == 0xbf && absoluteOffset - 2 != 0)
                    {
                        throw new DocumentRangeV2Exception(
                            "invalid_utf8_bom",
                            "A UTF-8 BOM is allowed only at source byte zero.",
                            byteOffset: absoluteOffset - 2);
                    }

                    var publication = scanner.Accept(current, absoluteOffset);
                    if (publication != null)
                    {
                        await publishRangeAsync(publication).ConfigureAwait(false);
                    }
                    previousTwo = previousOne;
                    previousOne = current;
                    if (rollingCount < 2)
                    {
                        rollingCount++;
                    }
                }

                offset = checked(offset + count);
                request.Hooks?.OnIntegrityBytesRead?.Invoke(offset);
                observeWorkingSet();
            }

            if (RandomAccess.Read(sourceHandle, byteBuffer.AsSpan(0, 1), offset) != 0)
            {
                throw new DocumentRangeV2Exception(
                    "locked_length_mismatch",
                    "The source contains bytes beyond its locked length.",
                    byteOffset: offset);
            }

            ValidateUtf8(decoder, ReadOnlySpan<byte>.Empty, charBuffer, flush: true);
            var finalPublication = scanner.Complete(offset);
            if (finalPublication != null)
            {
                await publishRangeAsync(finalPublication).ConfigureAwait(false);
            }
            var sha256 = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
            if (!string.Equals(sha256, request.ExpectedSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new DocumentRangeV2Exception(
                    "locked_hash_mismatch",
                    "The integrity SHA-256 differs from locked source evidence.");
            }

            return new DocumentRangeV2IntegrityResult(
                offset,
                sha256,
                scanner.BomBytes,
                scanner.DocumentCount,
                scanner.PhysicalLineCount,
                offset);
        }
        catch (DecoderFallbackException exception)
        {
            throw new DocumentRangeV2Exception(
                "invalid_utf8",
                "The document-range v2 source is not strict UTF-8.",
                innerException: exception);
        }
        finally
        {
            ArrayPool<char>.Shared.Return(charBuffer);
            ArrayPool<byte>.Shared.Return(byteBuffer);
            resources.Release("integrity_buffer", 2);
            resources.Release("integrity_cursor");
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

    private sealed class ProgressiveLineScanner
    {
        private static ReadOnlySpan<byte> YamlDirective => "%YAML 1.1"u8;

        private static ReadOnlySpan<byte> TagDirective => "%TAG !u! tag:unity3d.com,2011:"u8;

        private readonly DocumentRangeV2Plan plan;
        private readonly DocumentRangeV2Limits limits;
        private readonly System.Diagnostics.Stopwatch stopwatch;
        private readonly byte[] line = new byte[UnityYamlV2HeaderGrammar.MaximumHeaderBytes + 1];
        private int lineLength;
        private bool lineOverflow;
        private bool captureLine = true;
        private bool atLineStart = true;
        private bool sawYamlDirective;
        private bool sawTagDirective;
        private bool bomResolved;
        private long currentLine = 1;
        private long lineStartOffset;
        private int nextRangeIndex = 1;

        public ProgressiveLineScanner(
            DocumentRangeV2Plan plan,
            DocumentRangeV2Limits limits,
            System.Diagnostics.Stopwatch stopwatch)
        {
            this.plan = plan;
            this.limits = limits;
            this.stopwatch = stopwatch;
        }

        public int BomBytes { get; private set; }

        public int DocumentCount { get; private set; }

        public long PhysicalLineCount => currentLine;

        public DocumentRangeV2RunnableRange? Accept(byte value, long absoluteOffset)
        {
            if (!bomResolved)
            {
                ResolveBom(value, absoluteOffset);
                if (!bomResolved || absoluteOffset < BomBytes)
                {
                    return null;
                }
            }

            if (atLineStart)
            {
                atLineStart = false;
                lineStartOffset = absoluteOffset;
                lineLength = 0;
                lineOverflow = false;
                captureLine = DocumentCount == 0 || value == (byte)'-';
            }

            if (value == (byte)'\n')
            {
                var publication = ProcessLine();
                currentLine++;
                atLineStart = true;
                return publication;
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
            return null;
        }

        public DocumentRangeV2RunnableRange? Complete(long sourceLength)
        {
            if (!bomResolved)
            {
                throw new DocumentRangeV2Exception(
                    "empty_source",
                    "The document-range v2 source is empty.");
            }
            var publication = !atLineStart ? ProcessLine() : null;
            if (!sawYamlDirective || !sawTagDirective)
            {
                throw new DocumentRangeV2Exception(
                    "unity_directive_envelope_required",
                    "The source must contain the reviewed %YAML and %TAG envelope.");
            }
            if (DocumentCount == 0)
            {
                throw new DocumentRangeV2Exception(
                    "unity_document_required",
                    "The source contains no Unity YAML document header.");
            }
            if (nextRangeIndex != plan.Ranges.Count)
            {
                var missing = plan.Ranges[nextRangeIndex];
                throw new DocumentRangeV2Exception(
                    "coordinate_base_missing",
                    "The integrity scanner did not validate every planned range cut.",
                    DocumentCount,
                    missing.StartByteOffset);
            }
            if (sourceLength != plan.SourceLength)
            {
                throw new DocumentRangeV2Exception(
                    "locked_length_mismatch",
                    "The integrity scanner length differs from the range plan.");
            }
            return publication;
        }

        private DocumentRangeV2RunnableRange? ProcessLine()
        {
            if (!captureLine)
            {
                return null;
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
                    throw new DocumentRangeV2Exception(
                        "unity_preamble_limit",
                        "The Unity YAML preamble exceeds the bounded line limit.",
                        byteOffset: lineStartOffset);
                }
                if (value.SequenceEqual(YamlDirective))
                {
                    if (sawYamlDirective || sawTagDirective)
                    {
                        throw InvalidDirective();
                    }
                    sawYamlDirective = true;
                    return null;
                }
                if (value.SequenceEqual(TagDirective))
                {
                    if (!sawYamlDirective || sawTagDirective)
                    {
                        throw InvalidDirective();
                    }
                    sawTagDirective = true;
                    return null;
                }
                if (value.IsEmpty || value[0] == (byte)'#')
                {
                    return null;
                }
                if (!sawYamlDirective || !sawTagDirective)
                {
                    throw InvalidDirective();
                }
            }
            else if (!UnityYamlV2HeaderGrammar.LooksLikeDocumentMarker(value))
            {
                return null;
            }

            if (lineOverflow || !UnityYamlV2HeaderGrammar.TryParse(
                value,
                out _,
                out _,
                out _))
            {
                throw new DocumentRangeV2Exception(
                    lineOverflow ? "unity_header_limit" : "invalid_unity_document_header",
                    lineOverflow
                        ? $"Unity document header exceeds " +
                            $"{UnityYamlV2HeaderGrammar.MaximumHeaderBytes} bytes."
                        : "The integrity scanner encountered an invalid Unity document header.",
                    DocumentCount,
                    lineStartOffset);
            }
            if (DocumentCount >= limits.MaximumDocumentCount)
            {
                throw new DocumentRangeV2Exception(
                    "document_count_limit",
                    "The source exceeds the document-range v2 document-count limit.",
                    DocumentCount,
                    lineStartOffset);
            }

            DocumentRangeV2RunnableRange? publication = null;
            if (nextRangeIndex < plan.Ranges.Count)
            {
                var next = plan.Ranges[nextRangeIndex];
                if (lineStartOffset > next.StartByteOffset)
                {
                    throw new DocumentRangeV2Exception(
                        "coordinate_base_missing",
                        "A planned cut did not resolve to a validated header during integrity scan.",
                        DocumentCount,
                        next.StartByteOffset);
                }
                if (lineStartOffset == next.StartByteOffset)
                {
                    publication = new DocumentRangeV2RunnableRange(
                        next,
                        new DocumentRangeV2CoordinateBase(
                            next.RangeIndex,
                            lineStartOffset,
                            DocumentCount,
                            currentLine,
                            stopwatch.ElapsedMilliseconds));
                    nextRangeIndex++;
                }
            }

            DocumentCount++;
            return publication;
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
                lineStartOffset = 3;
                return;
            }
            if (absoluteOffset is 1 or 2)
            {
                throw new DocumentRangeV2Exception(
                    "invalid_utf8_bom",
                    "The source starts with an incomplete or invalid UTF-8 BOM.",
                    byteOffset: 0);
            }
            bomResolved = true;
            BomBytes = 0;
        }

        private DocumentRangeV2Exception InvalidDirective()
        {
            return new DocumentRangeV2Exception(
                "invalid_unity_directive_envelope",
                "The Unity YAML directive envelope is missing, duplicated, or out of order.",
                byteOffset: lineStartOffset);
        }
    }
}
