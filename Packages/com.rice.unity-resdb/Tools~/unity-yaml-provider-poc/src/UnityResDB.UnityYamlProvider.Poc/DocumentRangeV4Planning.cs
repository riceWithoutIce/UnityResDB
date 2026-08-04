using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;

namespace Rice.UnityResDB.UnityYamlProvider;

internal static class DocumentRangeV4PlanningCodes
{
    public const string Planned = "parallel_range_planned";
    public const string PlanFailed = "parallel_range_plan_failed";
    public const string Cancelled = "cancelled";
}

internal sealed record DocumentRangeV4PlanningIdentity(
    string SourceIdentityHash,
    string MetaIdentityHash,
    string PairIdentityHash);

internal sealed record DocumentRangeV4PlanningHooks(
    Action<long>? OnProbeBytesRead = null);

internal sealed record DocumentRangeV4PlanningRequest(
    DocumentRangeV4ActiveProfile ActiveProfile,
    DocumentRangeV4AdmissionTicket AdmissionTicket,
    DocumentRangeV4PlanningIdentity Identity,
    string EngineBinaryHash,
    DocumentRangeV4PlanningHooks? Hooks = null);

internal sealed record DocumentRangeV4BoundaryProbeReceipt(
    long CandidateOrdinal,
    long NominalByteOffset,
    long SearchStartByteOffset,
    long SearchEndByteOffsetInclusive,
    long ReadStartByteOffset,
    long ReadEndByteOffsetExclusive,
    long? SelectedByteOffset,
    long ProbeBytesRead,
    int DiscoveredDocumentStartCount,
    bool Applied);

internal sealed record DocumentRangeV4PlannedRange(
    int RangeIndex,
    long StartByteOffset,
    long EndByteOffsetExclusive,
    bool OwnsDirectiveEnvelope,
    IReadOnlyList<long> KnownDocumentStartByteOffsets)
{
    public long Length => checked(EndByteOffsetExclusive - StartByteOffset);

    public int WorkerIndex => RangeIndex;

    public int ParserIndex => RangeIndex;
}

internal sealed record DocumentRangeV4Plan(
    string ContractIdentity,
    string CapabilityRegistryVersion,
    string ProviderKind,
    long SourceLength,
    long FirstDocumentStartByteOffset,
    long PlanningRangeEstimate,
    string ProfileId,
    int ProfileVersion,
    string ConfigurationHash,
    long ProfileEpoch,
    string EngineBinaryHash,
    DocumentRangeV4PlanningIdentity Identity,
    long LogicalProbeBytes,
    long UniqueProbeBytes,
    long MaximumSingleProbeBytes,
    IReadOnlyList<DocumentRangeV4BoundaryProbeReceipt> BoundaryProbes,
    IReadOnlyList<DocumentRangeV4PlannedRange> Ranges,
    string PlanIdentity)
{
    public int FinalRangeCount => Ranges.Count;

    public int WorkerCount => Ranges.Count;

    public int ParserCount => Ranges.Count;
}

internal sealed record DocumentRangeV4PlanningReceipt(
    bool Success,
    string Decision,
    string? ErrorCode,
    string? ErrorMessage,
    string ContractIdentity,
    string CapabilityRegistryVersion,
    string ProviderKind,
    long SourceLength,
    long FirstDocumentStartByteOffset,
    long TargetRangeBytes,
    long PlanningRangeEstimate,
    int FinalRangeCount,
    int WorkerCount,
    int ParserCount,
    string ConfigurationHash,
    long ProfileEpoch,
    string EngineBinaryHash,
    string? PlanIdentity,
    long LogicalProbeBytes,
    long UniqueProbeBytes,
    long MaximumSingleProbeBytes,
    IReadOnlyList<DocumentRangeV4BoundaryProbeReceipt> BoundaryProbes,
    IReadOnlyList<DocumentRangeV4PlannedRange> Ranges,
    int ProbeBufferRentCount,
    int ProbeBufferReturnCount,
    int SourceCopyCount,
    int YamlFragmentCount,
    int WorkerStartCount,
    int ParserStartCount,
    int FallbackCount);

internal sealed record DocumentRangeV4PlanningResult(
    DocumentRangeV4Plan? Plan,
    DocumentRangeV4PlanningReceipt Receipt);

internal sealed class DocumentRangeV4PlanningException : Exception
{
    public DocumentRangeV4PlanningException(
        string message,
        long? nominalByteOffset = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        NominalByteOffset = nominalByteOffset;
    }

    public string Code => DocumentRangeV4PlanningCodes.PlanFailed;

    public long? NominalByteOffset { get; }
}

internal static class DocumentRangeV4AutomaticPlanner
{
    public const int ProbeBufferBytes = 64 * 1024;
    public const int MaximumProbeOverheadBytes =
        UnityYamlV2HeaderGrammar.MaximumHeaderBytes + 4;

    public static DocumentRangeV4PlanningResult TryCreate(
        SafeFileHandle sourceHandle,
        DocumentRangeV4PlanningRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(sourceHandle);
        ArgumentNullException.ThrowIfNull(request);
        var operation = new PlanningOperation(sourceHandle, request, cancellationToken);
        try
        {
            var plan = operation.CreatePlan();
            return new DocumentRangeV4PlanningResult(plan, operation.SuccessReceipt(plan));
        }
        catch (OperationCanceledException)
        {
            return new DocumentRangeV4PlanningResult(
                Plan: null,
                operation.FailureReceipt(
                    DocumentRangeV4PlanningCodes.Cancelled,
                    "Automatic document-range planning was cancelled."));
        }
        catch (DocumentRangeV4PlanningException exception)
        {
            return new DocumentRangeV4PlanningResult(
                Plan: null,
                operation.FailureReceipt(exception.Code, exception.Message));
        }
        catch (DocumentRangeV4ProfileException)
        {
            return new DocumentRangeV4PlanningResult(
                Plan: null,
                operation.FailureReceipt(
                    DocumentRangeV4PlanningCodes.PlanFailed,
                    "The active profile is invalid for automatic range planning."));
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
                ObjectDisposedException or OverflowException)
        {
            return new DocumentRangeV4PlanningResult(
                Plan: null,
                operation.FailureReceipt(
                    DocumentRangeV4PlanningCodes.PlanFailed,
                    "Automatic document-range planning could not complete a bounded read."));
        }
    }

    private sealed class PlanningOperation
    {
        private readonly SafeFileHandle sourceHandle;
        private readonly DocumentRangeV4PlanningRequest request;
        private readonly CancellationToken cancellationToken;
        private readonly List<DocumentRangeV4BoundaryProbeReceipt> probes = new();
        private readonly HashSet<long> knownDocumentStarts = new();
        private readonly ProbeCoverage coverage;
        private long logicalProbeBytes;
        private long maximumSingleProbeBytes;
        private int probeBufferRentCount;
        private int probeBufferReturnCount;

        public PlanningOperation(
            SafeFileHandle sourceHandle,
            DocumentRangeV4PlanningRequest request,
            CancellationToken cancellationToken)
        {
            this.sourceHandle = sourceHandle;
            this.request = request;
            this.cancellationToken = cancellationToken;
            coverage = new ProbeCoverage(request.AdmissionTicket.StableSourceLength);
        }

        public DocumentRangeV4Plan CreatePlan()
        {
            cancellationToken.ThrowIfCancellationRequested();
            ValidateRequest();
            var sourceLength = request.AdmissionTicket.StableSourceLength;
            var profile = request.ActiveProfile.Profile;
            var planningEstimate = CeilingDivide(sourceLength, profile.TargetRangeBytes);
            knownDocumentStarts.Add(request.AdmissionTicket.FirstDocumentStartByteOffset);

            var intervals = new List<RangeInterval>();
            var rangeStart = 0L;
            var candidateOrdinal = 1L;
            var maximumCandidateOrdinal = checked(
                (sourceLength - 1) / profile.TargetRangeBytes);
            var buffer = ArrayPool<byte>.Shared.Rent(ProbeBufferBytes);
            probeBufferRentCount++;
            try
            {
                while (candidateOrdinal <= maximumCandidateOrdinal)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var nominal = checked(candidateOrdinal * profile.TargetRangeBytes);
                    var searchStart = checked(nominal - profile.BoundarySearchBeforeBytes);
                    var bytesAfterNominal = checked(sourceLength - 1 - nominal);
                    var searchEnd = checked(
                        nominal + Math.Min(
                            profile.BoundarySearchAfterBytes,
                            bytesAfterNominal));
                    var observation = Probe(
                        candidateOrdinal,
                        nominal,
                        searchStart,
                        searchEnd,
                        rangeStart,
                        profile.MaximumMergedRangeBytes,
                        buffer);
                    foreach (var documentStart in observation.DocumentStarts)
                    {
                        knownDocumentStarts.Add(documentStart);
                    }

                    if (observation.SelectedByteOffset is not { } cut)
                    {
                        probes.Add(observation.ToReceipt(applied: false));
                        throw new DocumentRangeV4PlanningException(
                            "No legal complete Unity YAML document boundary exists inside " +
                            "the configured absolute search window.",
                            nominal);
                    }

                    var tailLength = checked(sourceLength - cut);
                    var mergeSmallTail = tailLength <= profile.SmallTailBytes &&
                        checked(sourceLength - rangeStart) <=
                            profile.MaximumMergedRangeBytes;
                    probes.Add(observation.ToReceipt(applied: !mergeSmallTail));
                    if (mergeSmallTail)
                    {
                        intervals.Add(new RangeInterval(rangeStart, sourceLength));
                        rangeStart = sourceLength;
                        break;
                    }

                    intervals.Add(new RangeInterval(rangeStart, cut));
                    rangeStart = cut;
                    if (tailLength <= profile.SmallTailBytes)
                    {
                        intervals.Add(new RangeInterval(rangeStart, sourceLength));
                        rangeStart = sourceLength;
                        break;
                    }

                    candidateOrdinal = checked(candidateOrdinal + 1);
                }

                if (rangeStart < sourceLength)
                {
                    intervals.Add(new RangeInterval(rangeStart, sourceLength));
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
                probeBufferReturnCount++;
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (RandomAccess.GetLength(sourceHandle) != sourceLength)
            {
                throw new DocumentRangeV4PlanningException(
                    "The locked source length changed during range planning.");
            }

            var ranges = FreezeRanges(
                sourceLength,
                profile.MaximumMergedRangeBytes,
                intervals,
                knownDocumentStarts);
            var planIdentity = DocumentRangeV4PlanIdentityCodec.Compute(
                request,
                ranges);
            return new DocumentRangeV4Plan(
                DocumentRangeV4ProfileCodec.ContractIdentity,
                DocumentRangeV4ProviderCapabilityRegistry.RegistryVersion,
                request.AdmissionTicket.ProviderKind,
                sourceLength,
                request.AdmissionTicket.FirstDocumentStartByteOffset,
                planningEstimate,
                request.ActiveProfile.Profile.ProfileId,
                request.ActiveProfile.Profile.ProfileVersion,
                request.ActiveProfile.ConfigurationHash,
                request.ActiveProfile.ProfileEpoch,
                request.EngineBinaryHash,
                request.Identity,
                logicalProbeBytes,
                coverage.TotalCoveredBytes,
                maximumSingleProbeBytes,
                Array.AsReadOnly(probes.ToArray()),
                ranges,
                planIdentity);
        }

        public DocumentRangeV4PlanningReceipt SuccessReceipt(
            DocumentRangeV4Plan plan)
        {
            return Receipt(
                success: true,
                DocumentRangeV4PlanningCodes.Planned,
                errorCode: null,
                errorMessage: null,
                plan);
        }

        public DocumentRangeV4PlanningReceipt FailureReceipt(
            string errorCode,
            string errorMessage)
        {
            return Receipt(
                success: false,
                errorCode == DocumentRangeV4PlanningCodes.Cancelled
                    ? "planning_cancelled"
                    : "planning_failed",
                errorCode,
                errorMessage,
                plan: null);
        }

        private DocumentRangeV4PlanningReceipt Receipt(
            bool success,
            string decision,
            string? errorCode,
            string? errorMessage,
            DocumentRangeV4Plan? plan)
        {
            var ticket = request.AdmissionTicket;
            var profile = request.ActiveProfile;
            var ranges = plan?.Ranges ?? Array.Empty<DocumentRangeV4PlannedRange>();
            var estimate = ticket.StableSourceLength > 0 &&
                profile.Profile.TargetRangeBytes > 0
                ? CeilingDivide(ticket.StableSourceLength, profile.Profile.TargetRangeBytes)
                : 0;
            return new DocumentRangeV4PlanningReceipt(
                success,
                decision,
                errorCode,
                errorMessage,
                ticket.ContractIdentity,
                ticket.CapabilityRegistryVersion,
                ticket.ProviderKind,
                ticket.StableSourceLength,
                ticket.FirstDocumentStartByteOffset,
                profile.Profile.TargetRangeBytes,
                estimate,
                ranges.Count,
                ranges.Count,
                ranges.Count,
                profile.ConfigurationHash,
                profile.ProfileEpoch,
                request.EngineBinaryHash,
                plan?.PlanIdentity,
                logicalProbeBytes,
                coverage.TotalCoveredBytes,
                maximumSingleProbeBytes,
                Array.AsReadOnly(probes.ToArray()),
                ranges,
                probeBufferRentCount,
                probeBufferReturnCount,
                SourceCopyCount: 0,
                YamlFragmentCount: 0,
                WorkerStartCount: 0,
                ParserStartCount: 0,
                FallbackCount: 0);
        }

        private void ValidateRequest()
        {
            if (sourceHandle.IsClosed || sourceHandle.IsInvalid)
            {
                throw new DocumentRangeV4PlanningException(
                    "The locked source handle is unavailable for planning.");
            }

            var active = request.ActiveProfile;
            var ticket = request.AdmissionTicket;
            var validated = DocumentRangeV4ProfileCodec.Validate(active.Profile);
            if (!string.Equals(
                    validated.ConfigurationHash,
                    active.ConfigurationHash,
                    StringComparison.Ordinal) ||
                !string.Equals(validated.CanonicalJson, active.CanonicalJson, StringComparison.Ordinal))
            {
                throw new DocumentRangeV4PlanningException(
                    "The active profile does not match its canonical configuration hash.");
            }
            if (!string.Equals(
                    ticket.ContractIdentity,
                    DocumentRangeV4ProfileCodec.ContractIdentity,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    ticket.CapabilityRegistryVersion,
                    DocumentRangeV4ProviderCapabilityRegistry.RegistryVersion,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    ticket.ConfigurationHash,
                    active.ConfigurationHash,
                    StringComparison.Ordinal) ||
                ticket.ProfileEpoch != active.ProfileEpoch ||
                !string.Equals(
                    ticket.FailureDisposition,
                    DocumentRangeV4AdmissionTicket.FailClosedDisposition,
                    StringComparison.Ordinal))
            {
                throw new DocumentRangeV4PlanningException(
                    "The admission ticket does not match the active planning identity.");
            }
            if (!active.Profile.Enabled)
            {
                throw new DocumentRangeV4PlanningException(
                    "The active profile is disabled.");
            }

            var providerProfile = active.Profile.ProviderProfiles.FirstOrDefault(value =>
                string.Equals(
                    value.ProviderKind,
                    ticket.ProviderKind,
                    StringComparison.Ordinal));
            if (providerProfile is not { Enabled: true } ||
                providerProfile.ParallelActivationThresholdBytes !=
                    ticket.ActivationThresholdBytes ||
                ticket.StableSourceLength < ticket.ActivationThresholdBytes)
            {
                throw new DocumentRangeV4PlanningException(
                    "The admitted Provider profile does not match the active profile.");
            }
            if (ticket.StableSourceLength < 1 ||
                ticket.FirstDocumentStartByteOffset < 0 ||
                ticket.FirstDocumentStartByteOffset >= ticket.StableSourceLength)
            {
                throw new DocumentRangeV4PlanningException(
                    "The locked source length or first document start is invalid.");
            }
            if (RandomAccess.GetLength(sourceHandle) != ticket.StableSourceLength)
            {
                throw new DocumentRangeV4PlanningException(
                    "The source handle length does not match the admission ticket.");
            }

            RequireLowerSha256(active.ConfigurationHash, "configuration hash");
            RequireLowerSha256(request.EngineBinaryHash, "engine binary hash");
            RequireLowerSha256(request.Identity.SourceIdentityHash, "source identity hash");
            RequireLowerSha256(request.Identity.MetaIdentityHash, "meta identity hash");
            RequireLowerSha256(request.Identity.PairIdentityHash, "pair identity hash");
        }

        private ProbeObservation Probe(
            long candidateOrdinal,
            long nominal,
            long searchStart,
            long searchEnd,
            long previousCut,
            long maximumRangeBytes,
            byte[] buffer)
        {
            if (searchStart > searchEnd)
            {
                return new ProbeObservation(
                    candidateOrdinal,
                    nominal,
                    searchStart,
                    searchEnd,
                    searchStart,
                    searchStart,
                    SelectedByteOffset: null,
                    ProbeBytesRead: 0,
                    Array.Empty<long>());
            }

            var readStart = checked(searchStart - 1);
            var maximumGuardEnd = checked(
                searchEnd + Math.Min(
                    (long)UnityYamlV2HeaderGrammar.MaximumHeaderBytes + 2,
                    request.AdmissionTicket.StableSourceLength - searchEnd));
            var readEnd = Math.Min(
                request.AdmissionTicket.StableSourceLength,
                maximumGuardEnd);
            if (coverage.WouldCoverWholeSource(readStart, readEnd))
            {
                throw new DocumentRangeV4PlanningException(
                    "A configured boundary probe would complete a planning pre-read of " +
                    "the entire source.",
                    nominal);
            }

            var maximumEligibleOffset = previousCut > long.MaxValue - maximumRangeBytes
                ? long.MaxValue
                : checked(previousCut + maximumRangeBytes);
            var minimumEligibleOffset = Math.Max(
                checked(previousCut + 1),
                checked(request.AdmissionTicket.FirstDocumentStartByteOffset + 1));
            var scanner = new BoundaryProbeScanner(
                searchStart,
                searchEnd,
                nominal,
                minimumEligibleOffset,
                maximumEligibleOffset,
                readStart == 0);
            var offset = readStart;
            var probeBytesRead = 0L;
            while (offset < readEnd)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var requestedBytes = (int)Math.Min(buffer.Length, readEnd - offset);
                var count = RandomAccess.Read(
                    sourceHandle,
                    buffer.AsSpan(0, requestedBytes),
                    offset);
                if (count == 0)
                {
                    throw new DocumentRangeV4PlanningException(
                        "A boundary probe reached EOF before the locked source length.",
                        nominal);
                }

                for (var index = 0; index < count; index++)
                {
                    scanner.Accept(buffer[index], checked(offset + index));
                }
                coverage.Add(offset, checked(offset + count));
                offset = checked(offset + count);
                probeBytesRead = checked(probeBytesRead + count);
                logicalProbeBytes = checked(logicalProbeBytes + count);
                request.Hooks?.OnProbeBytesRead?.Invoke(logicalProbeBytes);
                cancellationToken.ThrowIfCancellationRequested();
            }
            scanner.Complete(reachedSourceEof: readEnd == request.AdmissionTicket.StableSourceLength);
            maximumSingleProbeBytes = Math.Max(maximumSingleProbeBytes, probeBytesRead);
            return new ProbeObservation(
                candidateOrdinal,
                nominal,
                searchStart,
                searchEnd,
                readStart,
                readEnd,
                scanner.BestOffset,
                probeBytesRead,
                scanner.DocumentStarts);
        }

        private IReadOnlyList<DocumentRangeV4PlannedRange> FreezeRanges(
            long sourceLength,
            long maximumRangeBytes,
            IReadOnlyList<RangeInterval> intervals,
            IReadOnlyCollection<long> documentStarts)
        {
            if (intervals.Count == 0)
            {
                throw new DocumentRangeV4PlanningException(
                    "Automatic planning produced no final range.");
            }

            var orderedDocumentStarts = documentStarts.Order().ToArray();
            var ranges = new List<DocumentRangeV4PlannedRange>(intervals.Count);
            var nextByte = 0L;
            for (var index = 0; index < intervals.Count; index++)
            {
                var interval = intervals[index];
                var length = checked(interval.EndByteOffsetExclusive - interval.StartByteOffset);
                if (interval.StartByteOffset != nextByte || length < 1 ||
                    length > maximumRangeBytes)
                {
                    throw new DocumentRangeV4PlanningException(
                        "The final range plan contains a gap, overlap, or merged-size violation.");
                }

                var localStarts = orderedDocumentStarts.Where(value =>
                        value >= interval.StartByteOffset &&
                        value < interval.EndByteOffsetExclusive)
                    .ToArray();
                if (localStarts.Length == 0 ||
                    (index == 0
                        ? !localStarts.Contains(
                            request.AdmissionTicket.FirstDocumentStartByteOffset)
                        : localStarts[0] != interval.StartByteOffset))
                {
                    throw new DocumentRangeV4PlanningException(
                        "A final range does not begin with or contain its required complete " +
                        "Unity YAML document boundary.");
                }

                ranges.Add(new DocumentRangeV4PlannedRange(
                    index,
                    interval.StartByteOffset,
                    interval.EndByteOffsetExclusive,
                    OwnsDirectiveEnvelope: index == 0,
                    Array.AsReadOnly(localStarts)));
                nextByte = interval.EndByteOffsetExclusive;
            }
            if (nextByte != sourceLength)
            {
                throw new DocumentRangeV4PlanningException(
                    "The final range plan does not cover the locked source exactly once.");
            }
            return Array.AsReadOnly(ranges.ToArray());
        }

        private static long CeilingDivide(long value, long divisor)
        {
            return checked(value / divisor + (value % divisor == 0 ? 0 : 1));
        }

        private static void RequireLowerSha256(string value, string name)
        {
            if (string.IsNullOrEmpty(value) || value.Length != 64 || value.Any(character =>
                    character is not (>= '0' and <= '9') and
                        not (>= 'a' and <= 'f')))
            {
                throw new DocumentRangeV4PlanningException(
                    $"The {name} must be a lowercase SHA-256 value.");
            }
        }
    }

    private sealed record RangeInterval(
        long StartByteOffset,
        long EndByteOffsetExclusive);

    private sealed record ProbeObservation(
        long CandidateOrdinal,
        long NominalByteOffset,
        long SearchStartByteOffset,
        long SearchEndByteOffsetInclusive,
        long ReadStartByteOffset,
        long ReadEndByteOffsetExclusive,
        long? SelectedByteOffset,
        long ProbeBytesRead,
        IReadOnlyList<long> DocumentStarts)
    {
        public DocumentRangeV4BoundaryProbeReceipt ToReceipt(bool applied)
        {
            return new DocumentRangeV4BoundaryProbeReceipt(
                CandidateOrdinal,
                NominalByteOffset,
                SearchStartByteOffset,
                SearchEndByteOffsetInclusive,
                ReadStartByteOffset,
                ReadEndByteOffsetExclusive,
                SelectedByteOffset,
                ProbeBytesRead,
                DocumentStarts.Count,
                applied);
        }
    }

    private sealed class BoundaryProbeScanner
    {
        private readonly long candidateStart;
        private readonly long candidateEnd;
        private readonly long nominal;
        private readonly long minimumEligibleOffset;
        private readonly long maximumEligibleOffset;
        private readonly byte[] line =
            new byte[UnityYamlV2HeaderGrammar.MaximumHeaderBytes + 1];
        private readonly List<long> documentStarts = new();
        private bool atLineStart;
        private bool capture;
        private bool overflow;
        private int lineLength;
        private long lineStart;
        private long bestDistance = long.MaxValue;

        public BoundaryProbeScanner(
            long candidateStart,
            long candidateEnd,
            long nominal,
            long minimumEligibleOffset,
            long maximumEligibleOffset,
            bool startsAtSourceZero)
        {
            this.candidateStart = candidateStart;
            this.candidateEnd = candidateEnd;
            this.nominal = nominal;
            this.minimumEligibleOffset = minimumEligibleOffset;
            this.maximumEligibleOffset = maximumEligibleOffset;
            atLineStart = startsAtSourceZero;
        }

        public long? BestOffset { get; private set; }

        public IReadOnlyList<long> DocumentStarts => documentStarts;

        public void Accept(byte value, long absoluteOffset)
        {
            if (atLineStart)
            {
                atLineStart = false;
                lineStart = absoluteOffset;
                lineLength = 0;
                overflow = false;
                capture = absoluteOffset >= candidateStart &&
                    absoluteOffset <= candidateEnd && value == (byte)'-';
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

            if (!capture)
            {
                return;
            }
            if (lineLength < line.Length)
            {
                line[lineLength++] = value;
            }
            else
            {
                overflow = true;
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

            documentStarts.Add(lineStart);
            if (lineStart < minimumEligibleOffset || lineStart > maximumEligibleOffset)
            {
                return;
            }
            var distance = Math.Abs(checked(lineStart - nominal));
            if (distance < bestDistance ||
                (distance == bestDistance &&
                    (BestOffset == null || lineStart < BestOffset.Value)))
            {
                BestOffset = lineStart;
                bestDistance = distance;
            }
        }
    }

    private sealed class ProbeCoverage
    {
        private readonly long sourceLength;
        private readonly List<RangeInterval> intervals = new();

        public ProbeCoverage(long sourceLength)
        {
            this.sourceLength = sourceLength;
        }

        public long TotalCoveredBytes => intervals.Sum(value =>
            checked(value.EndByteOffsetExclusive - value.StartByteOffset));

        public bool WouldCoverWholeSource(long start, long end)
        {
            var candidate = intervals
                .Append(new RangeInterval(start, end))
                .OrderBy(value => value.StartByteOffset)
                .ToArray();
            if (candidate.Length == 0 || candidate[0].StartByteOffset != 0)
            {
                return false;
            }

            var coveredEnd = candidate[0].EndByteOffsetExclusive;
            foreach (var interval in candidate.Skip(1))
            {
                if (interval.StartByteOffset > coveredEnd)
                {
                    return false;
                }
                coveredEnd = Math.Max(coveredEnd, interval.EndByteOffsetExclusive);
            }
            return coveredEnd >= sourceLength;
        }

        public void Add(long start, long end)
        {
            if (start >= end)
            {
                return;
            }
            intervals.Add(new RangeInterval(start, end));
            intervals.Sort((left, right) =>
                left.StartByteOffset.CompareTo(right.StartByteOffset));
            for (var index = 0; index + 1 < intervals.Count;)
            {
                var current = intervals[index];
                var next = intervals[index + 1];
                if (next.StartByteOffset > current.EndByteOffsetExclusive)
                {
                    index++;
                    continue;
                }
                intervals[index] = new RangeInterval(
                    current.StartByteOffset,
                    Math.Max(current.EndByteOffsetExclusive, next.EndByteOffsetExclusive));
                intervals.RemoveAt(index + 1);
            }
        }
    }
}

internal static class DocumentRangeV4PlanIdentityCodec
{
    public static string Compute(
        DocumentRangeV4PlanningRequest request,
        IReadOnlyList<DocumentRangeV4PlannedRange> ranges)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(ranges);
        var buffer = new ArrayBufferWriter<byte>();
        using var writer = new Utf8JsonWriter(
            buffer,
            new JsonWriterOptions { Indented = false, SkipValidation = false });
        writer.WriteStartObject();
        writer.WriteString(
            "contract_identity",
            DocumentRangeV4ProfileCodec.ContractIdentity);
        writer.WriteString(
            "capability_registry_version",
            DocumentRangeV4ProviderCapabilityRegistry.RegistryVersion);
        writer.WriteString("provider_kind", request.AdmissionTicket.ProviderKind);
        writer.WriteNumber("source_length", request.AdmissionTicket.StableSourceLength);
        writer.WriteNumber(
            "first_document_start_byte_offset",
            request.AdmissionTicket.FirstDocumentStartByteOffset);
        writer.WriteString("source_identity_hash", request.Identity.SourceIdentityHash);
        writer.WriteString("meta_identity_hash", request.Identity.MetaIdentityHash);
        writer.WriteString("pair_identity_hash", request.Identity.PairIdentityHash);
        writer.WriteString("profile_id", request.ActiveProfile.Profile.ProfileId);
        writer.WriteNumber("profile_version", request.ActiveProfile.Profile.ProfileVersion);
        writer.WriteString("configuration_hash", request.ActiveProfile.ConfigurationHash);
        writer.WriteNumber("profile_epoch", request.ActiveProfile.ProfileEpoch);
        writer.WriteString("engine_binary_hash", request.EngineBinaryHash);
        writer.WritePropertyName("ranges");
        writer.WriteStartArray();
        foreach (var range in ranges)
        {
            writer.WriteStartObject();
            writer.WriteNumber("range_index", range.RangeIndex);
            writer.WriteNumber("start_byte_offset", range.StartByteOffset);
            writer.WriteNumber("end_byte_offset_exclusive", range.EndByteOffsetExclusive);
            writer.WriteBoolean("owns_directive_envelope", range.OwnsDirectiveEnvelope);
            writer.WritePropertyName("known_document_start_byte_offsets");
            writer.WriteStartArray();
            foreach (var documentStart in range.KnownDocumentStartByteOffsets)
            {
                writer.WriteNumberValue(documentStart);
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
        writer.WriteEndObject();
        writer.Flush();
        return Convert.ToHexString(SHA256.HashData(buffer.WrittenSpan)).ToLowerInvariant();
    }
}
