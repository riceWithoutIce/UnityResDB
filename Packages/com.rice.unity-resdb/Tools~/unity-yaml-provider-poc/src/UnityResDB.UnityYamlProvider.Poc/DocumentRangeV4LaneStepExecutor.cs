namespace Rice.UnityResDB.UnityYamlProvider;

internal static class DocumentRangeV4LaneStepExecutor
{
    public static DocumentRangeV4LaneStepScheduledCell Run(
        DocumentRangeV4CalibrationExecutor executor,
        DocumentRangeV4GeneratedCalibrationSource source,
        DocumentRangeV4CalibrationAxes fourLaneAxes,
        DocumentRangeV4CalibrationAxes fiveLaneAxes,
        IReadOnlyList<DocumentRangeV4LaneStepPairSchedule> schedule,
        DocumentRangeV4CalibrationExecutionProfile executionProfile,
        Func<DocumentRangeV4CalibrationAttempt, bool>? stopAfterAttempt = null)
    {
        ArgumentNullException.ThrowIfNull(executor);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(fourLaneAxes);
        ArgumentNullException.ThrowIfNull(fiveLaneAxes);
        ArgumentNullException.ThrowIfNull(schedule);
        ArgumentNullException.ThrowIfNull(executionProfile);
        ValidateSchedule(schedule);

        var fourSetup = CreateSetup(source, fourLaneAxes, executionProfile);
        var fiveSetup = CreateSetup(source, fiveLaneAxes, executionProfile);
        using var planningDeadline = new CancellationTokenSource(
            TimeSpan.FromMilliseconds(executionProfile.DeadlineMilliseconds));
        var fourPlanning = DocumentRangeV4CalibrationGeneratedData.Plan(
            fourSetup,
            planningDeadline.Token);
        var fivePlanning = DocumentRangeV4CalibrationGeneratedData.Plan(
            fiveSetup,
            planningDeadline.Token);
        var ordered = new List<DocumentRangeV4CalibrationScheduledAttempt>(
            checked(schedule.Count * 2));
        var stop = false;
        foreach (var pair in schedule)
        {
            if (stop)
            {
                break;
            }
            var routes = string.Equals(
                    pair.FirstRoute,
                    DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute,
                    StringComparison.Ordinal)
                ? new[]
                {
                    DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute,
                    DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute
                }
                : new[]
                {
                    DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute,
                    DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute
                };
            for (var position = 0; position < routes.Length; position++)
            {
                var route = routes[position];
                var setup = string.Equals(
                    route,
                    DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute,
                    StringComparison.Ordinal)
                        ? fourSetup
                        : fiveSetup;
                var attempt = executor.RunV4Attempt(
                    source,
                    setup,
                    pair.CacheClass,
                    pair.PairNumber,
                    route);
                ordered.Add(new DocumentRangeV4CalibrationScheduledAttempt(
                    ordered.Count + 1,
                    pair.PairNumber,
                    pair.PairOrder,
                    position + 1,
                    attempt));
                if (stopAfterAttempt?.Invoke(attempt) == true)
                {
                    stop = true;
                    break;
                }
            }
        }

        var sourceUnchanged =
            DocumentRangeV4CalibrationGeneratedData.IsSourceUnchanged(source);
        var metaUnchanged =
            DocumentRangeV4CalibrationGeneratedData.IsMetaUnchanged(source);
        var finalized = ordered.Select(value => value with
        {
            Attempt = value.Attempt with
            {
                SourceUnchanged = sourceUnchanged,
                MetaUnchanged = metaUnchanged
            }
        }).ToArray();
        return new DocumentRangeV4LaneStepScheduledCell(
            fourPlanning,
            fivePlanning,
            schedule.ToArray(),
            finalized);
    }

    private static DocumentRangeV4CalibrationPlanningSetup CreateSetup(
        DocumentRangeV4GeneratedCalibrationSource source,
        DocumentRangeV4CalibrationAxes axes,
        DocumentRangeV4CalibrationExecutionProfile profile)
    {
        var active = DocumentRangeV4CalibrationGeneratedData.CreateProbeProfile(
            axes,
            profile.ActivationThresholdBytes,
            profile.MaximumSessionSpillBytes,
            profile.DeadlineMilliseconds,
            profile.ProfileId,
            profile.ProfileVersion);
        return DocumentRangeV4CalibrationGeneratedData.CreatePlanningSetup(
            source,
            active);
    }

    private static void ValidateSchedule(
        IReadOnlyList<DocumentRangeV4LaneStepPairSchedule> schedule)
    {
        if (schedule.Count == 0 ||
            schedule.Select(value => value.PairNumber).Distinct().Count() !=
                schedule.Count ||
            schedule.Any(value => value.PairNumber <= 0 ||
                string.IsNullOrWhiteSpace(value.CacheClass) ||
                value.FirstRoute is not (
                    DocumentRangeV4LaneStepMeasurementMatrix.FourLaneRoute or
                    DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute)))
        {
            throw new ArgumentException(
                "The four-to-five lane schedule is invalid.",
                nameof(schedule));
        }
    }
}
