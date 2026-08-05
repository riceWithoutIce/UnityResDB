namespace Rice.UnityResDB.UnityYamlProvider;

internal static class DocumentRangeV4CalibrationProposalFactory
{
    private const long Kibibyte = 1024;
    private const long Mebibyte = 1024 * 1024;

    public static DocumentRangeV4ProfileProposal Build(
        string readyDecision,
        string gateFailureDecision,
        string profileId,
        int profileVersion,
        long activationThresholdBytes,
        DocumentRangeV4CalibrationAxes axes,
        IReadOnlyList<DocumentRangeV4CalibrationCell> selectedCells,
        IReadOnlyList<string> reasons)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(readyDecision);
        ArgumentException.ThrowIfNullOrWhiteSpace(gateFailureDecision);
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        ArgumentNullException.ThrowIfNull(axes);
        ArgumentNullException.ThrowIfNull(selectedCells);
        ArgumentNullException.ThrowIfNull(reasons);
        if (selectedCells.Count == 0 ||
            selectedCells.Any(value => value.GateFailures.Count != 0))
        {
            return new DocumentRangeV4ProfileProposal(
                gateFailureDecision,
                activationThresholdBytes,
                axes,
                null,
                null,
                null,
                null,
                reasons.Concat(new[] { "selected_profile_gate_failure" }).ToArray());
        }

        var attempts = selectedCells.SelectMany(value => value.V4Attempts)
            .Where(value => value.Success)
            .ToArray();
        if (attempts.Length == 0)
        {
            return new DocumentRangeV4ProfileProposal(
                gateFailureDecision,
                activationThresholdBytes,
                axes,
                null,
                null,
                null,
                null,
                reasons.Concat(new[] { "selected_profile_has_no_successful_attempt" })
                    .ToArray());
        }
        if (attempts.Any(value => value.FinalRangeCount <= 0))
        {
            return new DocumentRangeV4ProfileProposal(
                gateFailureDecision,
                activationThresholdBytes,
                axes,
                null,
                null,
                null,
                null,
                reasons.Concat(new[] { "selected_profile_has_invalid_range_count" })
                    .ToArray());
        }

        var maximumWorker = attempts.Max(value =>
            value.Phases.MaximumWorkerThreadAllocatedBytes);
        var maximumIntegrity = attempts.Max(value =>
            value.Phases.IntegrityThreadAllocatedBytes);
        var maximumReduction = attempts.Max(value =>
            value.Phases.ReductionThreadAllocatedBytes);
        var maximumResidual = attempts.Max(value => Math.Max(
            0,
            value.Process.ManagedAllocatedBytes -
                value.Phases.TotalWorkerThreadAllocatedBytes -
                value.Phases.IntegrityThreadAllocatedBytes -
                value.Phases.ReductionThreadAllocatedBytes));
        var maximumPerLaneWorkingSetShare = attempts.Max(value => CeilingDivide(
            value.Process.PeakWorkingSetBytes,
            value.FinalRangeCount));
        var perLane = RoundUp(
            Math.Max(
                checked(maximumPerLaneWorkingSetShare * 2),
                checked(64 * Kibibyte + axes.WorkerBatchTargetBytes)),
            Mebibyte);
        var integrity = RoundUp(Math.Max(Mebibyte, checked(maximumIntegrity * 2)), Mebibyte);
        var reduction = RoundUp(Math.Max(Mebibyte, checked(maximumReduction * 2)), Mebibyte);
        var coordinator = RoundUp(Math.Max(Mebibyte, checked(maximumResidual * 2)), Mebibyte);
        var maximumWorkingSet = attempts.Max(value => value.Process.PeakWorkingSetBytes);
        var maximumProcessWorkingSet = RoundUp(
            checked(maximumWorkingSet +
                perLane * DocumentRangeV4ProfileCodec.StructuralLaneLimit +
                coordinator + integrity + reduction),
            64 * Mebibyte);
        var maximumSpill = attempts.Max(value => value.SpillWriteBytes);
        var sessionSpill = RoundUp(
            Math.Max(axes.WorkerBatchTargetBytes, checked(maximumSpill * 2)),
            16 * Mebibyte);
        var firstTouch = attempts.Where(value => string.Equals(
                value.CacheClass,
                "first_touch",
                StringComparison.Ordinal))
            .ToArray();
        if (firstTouch.Length == 0)
        {
            return new DocumentRangeV4ProfileProposal(
                gateFailureDecision,
                activationThresholdBytes,
                axes,
                null,
                null,
                null,
                null,
                reasons.Concat(new[] { "selected_profile_has_no_first_touch_attempt" })
                    .ToArray());
        }
        var maximumFirstTouch = firstTouch.Max(value => value.Process.WallMicroseconds);
        var firstTouchDeadlineMilliseconds = checked(
            (checked(maximumFirstTouch * 4) + 999) / 1000);
        var deadline = Math.Max(
            30_000,
            RoundUp(firstTouchDeadlineMilliseconds, 5_000));
        var formula = new DocumentRangeV4ResourceFormulaReceipt(
            maximumWorker,
            maximumIntegrity,
            maximumReduction,
            maximumResidual,
            maximumWorkingSet,
            maximumPerLaneWorkingSetShare,
            maximumSpill,
            maximumFirstTouch,
            perLane,
            coordinator,
            integrity,
            reduction,
            maximumProcessWorkingSet,
            sessionSpill,
            deadline);
        var candidate = new DocumentRangeV4ProfileCandidate(
            DocumentRangeV4ProfileCodec.ProfileSchema,
            DocumentRangeV4ProfileCodec.ContractIdentity,
            profileId,
            profileVersion,
            Enabled: true,
            axes.TargetRangeBytes,
            axes.BoundarySearchBeforeBytes,
            axes.BoundarySearchAfterBytes,
            axes.SmallTailBytes,
            axes.MaximumMergedRangeBytes,
            deadline,
            maximumProcessWorkingSet,
            sessionSpill,
            axes.WorkerBatchTargetBytes,
            axes.WorkerBatchItemLimit,
            perLane,
            coordinator,
            integrity,
            reduction,
            new[]
            {
                new DocumentRangeV4ProviderProfile(
                    DocumentRangeV4ProviderKinds.Scene,
                    Enabled: true,
                    activationThresholdBytes)
            });
        var validated = DocumentRangeV4ProfileCodec.Validate(candidate);
        return new DocumentRangeV4ProfileProposal(
            readyDecision,
            activationThresholdBytes,
            axes,
            formula,
            validated.Profile,
            validated.ConfigurationHash,
            validated.CanonicalJson,
            reasons);
    }

    private static long RoundUp(long value, long quantum)
    {
        if (value <= 0 || quantum <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }
        return checked(((value + quantum - 1) / quantum) * quantum);
    }

    private static long CeilingDivide(long value, int divisor)
    {
        if (value < 0 || divisor <= 0)
        {
            throw new ArgumentOutOfRangeException(
                value < 0 ? nameof(value) : nameof(divisor));
        }
        return checked(value / divisor + (value % divisor == 0 ? 0 : 1));
    }
}
