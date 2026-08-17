using System.Buffers;
using Microsoft.Win32.SafeHandles;

namespace Rice.UnityResDB.UnityYamlProvider;

internal static class UnityYamlSizeTargetedRangePlanner
{
    public static DocumentRangeV2Plan Create(
        SafeFileHandle sourceHandle,
        long sourceLength,
        DocumentRangeV2Limits limits,
        SessionResourceLedger resources,
        Action observeWorkingSet,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(sourceHandle);
        limits = (limits ?? throw new ArgumentNullException(nameof(limits))).Validate();
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(observeWorkingSet);
        if (sourceLength < limits.ActivationThresholdBytes)
        {
            throw new DocumentRangeV2Exception(
                "below_activation_threshold",
                "The source remains on the ordinary single-stream route.");
        }
        if (sourceLength > limits.MaximumSourceBytes)
        {
            throw new DocumentRangeV2Exception(
                "source_size_limit",
                "The source exceeds the document-range v2 maximum size.");
        }

        var buffer = ArrayPool<byte>.Shared.Rent(limits.ReadBufferBytes);
        resources.Acquire("planner_probe_buffer");
        try
        {
            var ranges = new List<DocumentRangeV2PlannedRange>();
            var cuts = new List<DocumentRangeV2CutReceipt>();
            var rangeStart = 0L;
            var totalProbeBytes = 0L;
            while (sourceLength - rangeStart > limits.TargetRangeBytes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var nominal = checked(rangeStart + limits.TargetRangeBytes);
                var searchStart = Math.Max(
                    checked(rangeStart + 1),
                    checked(nominal - limits.BoundarySearchRadiusBytes));
                var searchEnd = Math.Min(
                    checked(sourceLength - 1),
                    checked(nominal + limits.BoundarySearchRadiusBytes));
                var probe = Probe(
                    sourceHandle,
                    sourceLength,
                    nominal,
                    searchStart,
                    searchEnd,
                    buffer,
                    cancellationToken);
                totalProbeBytes = checked(totalProbeBytes + probe.BytesRead);
                if (probe.SelectedOffset is not { } cut)
                {
                    throw new DocumentRangeV2Exception(
                        "range_parallelism_ineligible",
                        "No complete Unity document header exists inside the locked search window.",
                        byteOffset: nominal);
                }

                var rangeLength = checked(cut - rangeStart);
                var minimumRange = checked(
                    limits.TargetRangeBytes - limits.BoundarySearchRadiusBytes);
                var maximumRange = checked(
                    limits.TargetRangeBytes + limits.BoundarySearchRadiusBytes);
                if (rangeLength < minimumRange || rangeLength > maximumRange)
                {
                    throw new DocumentRangeV2Exception(
                        "range_parallelism_ineligible",
                        "A locally selected range falls outside the locked target window.",
                        byteOffset: cut);
                }

                var tail = checked(sourceLength - cut);
                var mergeTail = tail < limits.SmallTailBytes &&
                    sourceLength - rangeStart <= limits.MaximumMergedRangeBytes;
                cuts.Add(new DocumentRangeV2CutReceipt(
                    ranges.Count,
                    nominal,
                    searchStart,
                    searchEnd,
                    cut,
                    probe.BytesRead,
                    Applied: !mergeTail));
                if (mergeTail)
                {
                    ranges.Add(CreateRange(ranges.Count, rangeStart, sourceLength));
                    rangeStart = sourceLength;
                    break;
                }

                ranges.Add(CreateRange(ranges.Count, rangeStart, cut));
                rangeStart = cut;
                if (tail < limits.SmallTailBytes)
                {
                    ranges.Add(CreateRange(ranges.Count, rangeStart, sourceLength));
                    rangeStart = sourceLength;
                    break;
                }
                observeWorkingSet();
            }

            if (rangeStart < sourceLength)
            {
                ranges.Add(CreateRange(ranges.Count, rangeStart, sourceLength));
            }
            ValidatePlan(sourceLength, limits, ranges);
            return new DocumentRangeV2Plan(
                sourceLength,
                totalProbeBytes,
                cuts,
                ranges);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
            resources.Release("planner_probe_buffer");
        }
    }

    private static DocumentRangeV2PlannedRange CreateRange(int index, long start, long end)
    {
        return new DocumentRangeV2PlannedRange(index, start, end, index != 0);
    }

    private static ProbeResult Probe(
        SafeFileHandle sourceHandle,
        long sourceLength,
        long nominal,
        long candidateStart,
        long candidateEnd,
        byte[] buffer,
        CancellationToken cancellationToken)
    {
        if (candidateStart > candidateEnd)
        {
            return new ProbeResult(null, 0);
        }
        var readStart = candidateStart == 0 ? 0 : candidateStart - 1;
        var guardBytes = UnityYamlV2HeaderGrammar.MaximumHeaderBytes + 2L;
        var readEndExclusive = Math.Min(
            sourceLength,
            checked(candidateEnd + guardBytes));
        var scanner = new ProbeLineScanner(candidateStart, candidateEnd, nominal, readStart == 0);
        var offset = readStart;
        var bytesRead = 0L;
        while (offset < readEndExclusive)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var requested = (int)Math.Min(buffer.Length, readEndExclusive - offset);
            var count = RandomAccess.Read(sourceHandle, buffer.AsSpan(0, requested), offset);
            if (count == 0)
            {
                throw new DocumentRangeV2Exception(
                    "incomplete_probe_read",
                    "A boundary probe reached EOF before the locked source length.",
                    byteOffset: offset);
            }
            for (var index = 0; index < count; index++)
            {
                scanner.Accept(buffer[index], checked(offset + index));
            }
            offset = checked(offset + count);
            bytesRead = checked(bytesRead + count);
        }
        scanner.Complete(reachedSourceEof: readEndExclusive == sourceLength);
        return new ProbeResult(scanner.BestOffset, bytesRead);
    }

    private static void ValidatePlan(
        long sourceLength,
        DocumentRangeV2Limits limits,
        IReadOnlyList<DocumentRangeV2PlannedRange> ranges)
    {
        if (ranges.Count < 2 || ranges.Count > limits.MaximumLogicalRanges)
        {
            throw new DocumentRangeV2Exception(
                "range_parallelism_ineligible",
                "The logical range count falls outside the locked v2 bounds.");
        }

        var nextByte = 0L;
        for (var index = 0; index < ranges.Count; index++)
        {
            var range = ranges[index];
            if (range.RangeIndex != index || range.StartByteOffset != nextByte ||
                range.Length <= 0 || range.Length > limits.MaximumMergedRangeBytes)
            {
                throw new DocumentRangeV2Exception(
                    "range_plan_mismatch",
                    "The logical range plan contains a gap, overlap, or size violation.",
                    byteOffset: range.StartByteOffset);
            }
            nextByte = range.EndByteOffsetExclusive;
        }
        if (nextByte != sourceLength)
        {
            throw new DocumentRangeV2Exception(
                "range_plan_mismatch",
                "The logical range plan does not cover the complete source.");
        }
    }

    private sealed record ProbeResult(long? SelectedOffset, long BytesRead);

    private sealed class ProbeLineScanner
    {
        private readonly long candidateStart;
        private readonly long candidateEnd;
        private readonly long nominal;
        private readonly byte[] line = new byte[UnityYamlV2HeaderGrammar.MaximumHeaderBytes + 1];
        private bool atLineStart;
        private bool capture;
        private bool overflow;
        private int lineLength;
        private long lineStart;
        private long bestDistance = long.MaxValue;

        public ProbeLineScanner(
            long candidateStart,
            long candidateEnd,
            long nominal,
            bool startsAtSourceZero)
        {
            this.candidateStart = candidateStart;
            this.candidateEnd = candidateEnd;
            this.nominal = nominal;
            atLineStart = startsAtSourceZero;
        }

        public long? BestOffset { get; private set; }

        public void Accept(byte value, long absoluteOffset)
        {
            if (atLineStart)
            {
                atLineStart = false;
                lineStart = absoluteOffset;
                lineLength = 0;
                overflow = false;
                capture = absoluteOffset >= candidateStart && absoluteOffset <= candidateEnd &&
                    value == (byte)'-';
            }

            if (value == (byte)'\n')
            {
                if (capture)
                {
                    ProcessLine();
                }
                capture = false;
                atLineStart = true;
                return;
            }

            if (capture)
            {
                if (lineLength < line.Length)
                {
                    line[lineLength++] = value;
                }
                else
                {
                    overflow = true;
                }
            }
        }

        public void Complete(bool reachedSourceEof)
        {
            if (capture && reachedSourceEof)
            {
                ProcessLine();
            }
        }

        private void ProcessLine()
        {
            if (overflow)
            {
                return;
            }
            var length = lineLength;
            if (length > 0 && line[length - 1] == (byte)'\r')
            {
                length--;
            }
            if (!UnityYamlV2HeaderGrammar.TryParse(
                line.AsSpan(0, length),
                out _,
                out _,
                out _))
            {
                return;
            }

            var distance = Math.Abs(checked(lineStart - nominal));
            if (distance < bestDistance ||
                (distance == bestDistance && (BestOffset == null || lineStart < BestOffset.Value)))
            {
                BestOffset = lineStart;
                bestDistance = distance;
            }
        }
    }
}
