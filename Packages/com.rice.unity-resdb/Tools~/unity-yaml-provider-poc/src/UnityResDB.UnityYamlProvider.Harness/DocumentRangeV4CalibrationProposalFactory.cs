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
            deadline,
            ReplacementFormula: null);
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

    public static DocumentRangeV4ProfileProposal BuildReplacement(
        string readyDecision,
        string gateFailureDecision,
        string profileId,
        int profileVersion,
        long activationThresholdBytes,
        DocumentRangeV4CalibrationAxes axes,
        DocumentRangeV4ReplacementFormulaInputs inputs,
        IReadOnlyList<DocumentRangeV4CalibrationCell> selectedCells,
        IReadOnlyList<string> reasons)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(readyDecision);
        ArgumentException.ThrowIfNullOrWhiteSpace(gateFailureDecision);
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        ArgumentNullException.ThrowIfNull(axes);
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(selectedCells);
        ArgumentNullException.ThrowIfNull(reasons);

        if (!string.Equals(
                profileId,
                DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileId,
                StringComparison.Ordinal) ||
            profileVersion !=
                DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileVersion)
        {
            return Failure(
                gateFailureDecision,
                activationThresholdBytes,
                axes,
                reasons,
                "replacement_profile_identity_invalid");
        }
        if (!ValidReplacementInputs(inputs))
        {
            return Failure(
                gateFailureDecision,
                activationThresholdBytes,
                axes,
                reasons,
                "replacement_formula_inputs_invalid");
        }
        if (selectedCells.Count == 0 ||
            selectedCells.Any(value => value.GateFailures.Count != 0))
        {
            return Failure(
                gateFailureDecision,
                activationThresholdBytes,
                axes,
                reasons,
                "selected_profile_gate_failure");
        }

        var attempts = selectedCells.SelectMany(cell => cell.V4Attempts
                .Where(attempt => attempt.Success)
                .Select(attempt => new ReplacementAttempt(cell.Workload.VariantId, attempt)))
            .ToArray();
        if (attempts.Length == 0)
        {
            return Failure(
                gateFailureDecision,
                activationThresholdBytes,
                axes,
                reasons,
                "selected_profile_has_no_successful_attempt");
        }
        if (attempts.Any(value => value.Attempt.FinalRangeCount <= 0))
        {
            return Failure(
                gateFailureDecision,
                activationThresholdBytes,
                axes,
                reasons,
                "selected_profile_has_invalid_range_count");
        }

        try
        {
            if (!LaneSpillsAreComplete(attempts))
            {
                return Failure(
                    gateFailureDecision,
                    activationThresholdBytes,
                    axes,
                    reasons,
                    "selected_profile_has_invalid_lane_spill_receipt");
            }

            var spillObservation = attempts
                .SelectMany(value => value.Attempt.LaneSpillReceipts.Select(lane =>
                    new ReplacementSpillObservation(value, lane)))
                .OrderByDescending(value => value.Lane.WrittenBytes)
                .ThenBy(value => value.Attempt.WorkloadVariantId, StringComparer.Ordinal)
                .ThenBy(value => value.Attempt.Attempt.CacheClass, StringComparer.Ordinal)
                .ThenBy(value => value.Attempt.Attempt.AttemptNumber)
                .ThenBy(value => value.Lane.WorkerIndex)
                .First();
            if (spillObservation.Lane.WrittenBytes <= 0)
            {
                return Failure(
                    gateFailureDecision,
                    activationThresholdBytes,
                    axes,
                    reasons,
                    "selected_profile_has_no_positive_per_lane_spill");
            }

            var successfulAttempts = attempts.Select(value => value.Attempt).ToArray();
            var maximumWorker = successfulAttempts.Max(value =>
                value.Phases.MaximumWorkerThreadAllocatedBytes);
            var maximumIntegrity = successfulAttempts.Max(value =>
                value.Phases.IntegrityThreadAllocatedBytes);
            var maximumReduction = successfulAttempts.Max(value =>
                value.Phases.ReductionThreadAllocatedBytes);
            var maximumResidual = successfulAttempts.Max(value => Math.Max(
                0,
                value.Process.ManagedAllocatedBytes -
                    value.Phases.TotalWorkerThreadAllocatedBytes -
                    value.Phases.IntegrityThreadAllocatedBytes -
                    value.Phases.ReductionThreadAllocatedBytes));
            var maximumPerLaneWorkingSetShare = successfulAttempts.Max(value =>
                CeilingDivide(value.Process.PeakWorkingSetBytes, value.FinalRangeCount));
            var perLaneMemory = RoundUp(
                Math.Max(
                    checked(maximumPerLaneWorkingSetShare * 2),
                    checked(64 * Kibibyte + axes.WorkerBatchTargetBytes)),
                Mebibyte);
            var integrityMemory = RoundUp(
                Math.Max(Mebibyte, checked(maximumIntegrity * 2)),
                Mebibyte);
            var reductionMemory = RoundUp(
                Math.Max(Mebibyte, checked(maximumReduction * 2)),
                Mebibyte);
            var coordinatorMemory = RoundUp(
                Math.Max(Mebibyte, checked(maximumResidual * 2)),
                Mebibyte);
            var maximumWorkingSet = successfulAttempts.Max(value =>
                value.Process.PeakWorkingSetBytes);
            var maximumProcessWorkingSet = RoundUp(
                checked(maximumWorkingSet +
                    perLaneMemory * inputs.StructuralLaneLimit +
                    coordinatorMemory + integrityMemory + reductionMemory),
                64 * Mebibyte);

            var maximumPerLaneSpill = spillObservation.Lane.WrittenBytes;
            var headroomPerLaneSpill = CeilingDivide(
                checked(maximumPerLaneSpill * inputs.SpillHeadroomNumerator),
                inputs.SpillHeadroomDenominator);
            var reviewedPerLaneSpill = RoundUp(
                headroomPerLaneSpill,
                inputs.PerLaneSpillRoundingQuantumBytes);
            var minimumSessionSpill = checked(
                reviewedPerLaneSpill * inputs.StructuralLaneLimit);

            var firstTouch = successfulAttempts.Where(value => string.Equals(
                    value.CacheClass,
                    "first_touch",
                    StringComparison.Ordinal))
                .ToArray();
            if (firstTouch.Length == 0)
            {
                return Failure(
                    gateFailureDecision,
                    activationThresholdBytes,
                    axes,
                    reasons,
                    "selected_profile_has_no_first_touch_attempt");
            }
            var maximumFirstTouch = firstTouch.Max(value => value.Process.WallMicroseconds);
            if (maximumFirstTouch <= 0)
            {
                return Failure(
                    gateFailureDecision,
                    activationThresholdBytes,
                    axes,
                    reasons,
                    "selected_profile_has_invalid_first_touch_duration");
            }
            var deadlineHeadroomMicroseconds = CeilingDivide(
                checked(maximumFirstTouch * inputs.DeadlineHeadroomNumerator),
                inputs.DeadlineHeadroomDenominator);
            var deadlineHeadroomMilliseconds = CeilingDivide(
                deadlineHeadroomMicroseconds,
                1000L);
            var deadline = Math.Max(
                inputs.MinimumReviewedDeadlineMilliseconds,
                RoundUp(
                    deadlineHeadroomMilliseconds,
                    inputs.DeadlineRoundingQuantumMilliseconds));
            if (deadline > inputs.EngineMaximumDeadlineMilliseconds)
            {
                return Failure(
                    gateFailureDecision,
                    activationThresholdBytes,
                    axes,
                    reasons,
                    DocumentRangeV4ProfileException.InvalidProfileCode,
                    "replacement_deadline_exceeds_engine_maximum");
            }

            var replacementFormula = new DocumentRangeV4ReplacementFormulaReceipt(
                maximumPerLaneSpill,
                spillObservation.Attempt.WorkloadVariantId,
                spillObservation.Attempt.Attempt.CacheClass,
                spillObservation.Attempt.Attempt.AttemptNumber,
                spillObservation.Lane.WorkerIndex,
                inputs.SpillHeadroomNumerator,
                inputs.SpillHeadroomDenominator,
                inputs.PerLaneSpillRoundingQuantumBytes,
                headroomPerLaneSpill,
                reviewedPerLaneSpill,
                inputs.StructuralLaneLimit,
                minimumSessionSpill,
                inputs.DeadlineHeadroomNumerator,
                inputs.DeadlineHeadroomDenominator,
                inputs.DeadlineRoundingQuantumMilliseconds,
                inputs.MinimumReviewedDeadlineMilliseconds,
                inputs.EngineMaximumDeadlineMilliseconds);
            var formula = new DocumentRangeV4ResourceFormulaReceipt(
                maximumWorker,
                maximumIntegrity,
                maximumReduction,
                maximumResidual,
                maximumWorkingSet,
                maximumPerLaneWorkingSetShare,
                successfulAttempts.Max(value => value.SpillWriteBytes),
                maximumFirstTouch,
                perLaneMemory,
                coordinatorMemory,
                integrityMemory,
                reductionMemory,
                maximumProcessWorkingSet,
                minimumSessionSpill,
                deadline,
                replacementFormula);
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
                minimumSessionSpill,
                axes.WorkerBatchTargetBytes,
                axes.WorkerBatchItemLimit,
                perLaneMemory,
                coordinatorMemory,
                integrityMemory,
                reductionMemory,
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
        catch (OverflowException)
        {
            return Failure(
                gateFailureDecision,
                activationThresholdBytes,
                axes,
                reasons,
                DocumentRangeV4ProfileException.InvalidProfileCode,
                "replacement_formula_overflow");
        }
        catch (DocumentRangeV4ProfileException)
        {
            return Failure(
                gateFailureDecision,
                activationThresholdBytes,
                axes,
                reasons,
                DocumentRangeV4ProfileException.InvalidProfileCode,
                "replacement_candidate_validation_failed");
        }
    }

    private static bool LaneSpillsAreComplete(
        IReadOnlyList<ReplacementAttempt> attempts)
    {
        foreach (var value in attempts)
        {
            var attempt = value.Attempt;
            if (attempt.LaneSpillReceipts.Count != attempt.FinalRangeCount)
            {
                return false;
            }

            var written = 0L;
            for (var index = 0; index < attempt.LaneSpillReceipts.Count; index++)
            {
                var lane = attempt.LaneSpillReceipts[index];
                if (lane.WorkerIndex != index ||
                    lane.BudgetBytes <= 0 ||
                    lane.AttemptedReservationBytes < 0 ||
                    lane.ReservedBytes < 0 ||
                    lane.WrittenBytes < 0 ||
                    lane.AttemptedItemCount < 0 ||
                    lane.ReservedItemCount < 0 ||
                    lane.WrittenItemCount < 0 ||
                    lane.FailedReservationCount != 0 ||
                    lane.Exhausted ||
                    lane.AttemptedReservationBytes != lane.ReservedBytes ||
                    lane.ReservedBytes != lane.WrittenBytes ||
                    lane.AttemptedItemCount != lane.ReservedItemCount ||
                    lane.ReservedItemCount != lane.WrittenItemCount)
                {
                    return false;
                }
                written = checked(written + lane.WrittenBytes);
            }
            if (written != attempt.SpillWriteBytes)
            {
                return false;
            }
        }
        return true;
    }

    private static bool ValidReplacementInputs(
        DocumentRangeV4ReplacementFormulaInputs inputs)
    {
        return inputs.SpillHeadroomNumerator > 0 &&
            inputs.SpillHeadroomDenominator > 0 &&
            inputs.PerLaneSpillRoundingQuantumBytes > 0 &&
            inputs.StructuralLaneLimit == DocumentRangeV4ProfileCodec.StructuralLaneLimit &&
            inputs.DeadlineHeadroomNumerator > 0 &&
            inputs.DeadlineHeadroomDenominator > 0 &&
            inputs.DeadlineRoundingQuantumMilliseconds > 0 &&
            inputs.MinimumReviewedDeadlineMilliseconds > 0 &&
            inputs.EngineMaximumDeadlineMilliseconds >=
                inputs.MinimumReviewedDeadlineMilliseconds;
    }

    private static DocumentRangeV4ProfileProposal Failure(
        string gateFailureDecision,
        long activationThresholdBytes,
        DocumentRangeV4CalibrationAxes axes,
        IReadOnlyList<string> reasons,
        params string[] failures)
    {
        return new DocumentRangeV4ProfileProposal(
            gateFailureDecision,
            activationThresholdBytes,
            axes,
            ResourceFormula: null,
            Candidate: null,
            ConfigurationHash: null,
            CanonicalJson: null,
            reasons.Concat(failures).Distinct(StringComparer.Ordinal).ToArray());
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

    private static long CeilingDivide(long value, long divisor)
    {
        if (value < 0 || divisor <= 0)
        {
            throw new ArgumentOutOfRangeException(
                value < 0 ? nameof(value) : nameof(divisor));
        }
        return checked(value / divisor + (value % divisor == 0 ? 0 : 1));
    }

    private sealed record ReplacementAttempt(
        string WorkloadVariantId,
        DocumentRangeV4CalibrationAttempt Attempt);

    private sealed record ReplacementSpillObservation(
        ReplacementAttempt Attempt,
        DocumentRangeV4CalibrationLaneSpillReceipt Lane);
}
