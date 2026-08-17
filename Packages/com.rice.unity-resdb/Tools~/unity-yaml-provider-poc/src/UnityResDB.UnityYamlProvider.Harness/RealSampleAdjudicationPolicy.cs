namespace Rice.UnityResDB.UnityYamlProvider;

internal static class RealSampleAdjudicationPolicy
{
    public const string PassedDecision = "stage_2a_pass";
    public const string ValidDegradedDecision = "stage_2a_valid_degraded";

    public static bool CanContinueAfter(AdjudicationFileResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return string.Equals(result.Status, "success", StringComparison.Ordinal) ||
            IsRecordedSceneTimeout(result);
    }

    public static string Decide(
        bool workingSetExceeded,
        bool stageCancelled,
        IReadOnlyList<AdjudicationFileResult> files,
        int expectedFileCount,
        IReadOnlyList<ComparisonAdjudication> comparisons)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(comparisons);
        if (workingSetExceeded)
        {
            return "stop_working_set_guard";
        }
        if (stageCancelled)
        {
            return "stop_stage_timeout";
        }
        if (files.Count != expectedFileCount)
        {
            return "stop_provider_sample_failure";
        }

        var failedFiles = files
            .Where(value => !string.Equals(value.Status, "success", StringComparison.Ordinal))
            .ToArray();
        if (failedFiles.Any(value => !IsRecordedSceneTimeout(value)))
        {
            return "stop_provider_sample_failure";
        }
        if (comparisons.Any(value => !string.Equals(value.Status, "match", StringComparison.Ordinal)))
        {
            return "stop_comparison_difference";
        }

        return failedFiles.Length == 0 ? PassedDecision : ValidDegradedDecision;
    }

    public static bool IsSuccessfulDecision(string decision)
    {
        return string.Equals(decision, PassedDecision, StringComparison.Ordinal) ||
            string.Equals(decision, ValidDegradedDecision, StringComparison.Ordinal);
    }

    private static bool IsRecordedSceneTimeout(AdjudicationFileResult result)
    {
        return string.Equals(result.ResourceClass, "unity_yaml_scene", StringComparison.Ordinal) &&
            string.Equals(result.Status, "failed", StringComparison.Ordinal) &&
            string.Equals(result.FailureCode, "file_timeout", StringComparison.Ordinal);
    }
}
