namespace Rice.UnityResDB.ProjectService;

internal sealed record FullRebuildRunBudget(
    long StopBudgetMilliseconds,
    string AdmissionUtc,
    long DeadlineUnixMilliseconds)
{
    public const int PerformanceAcceptanceTargetMilliseconds = 600_000;
    public const int LaterOptimizationTargetMilliseconds = 300_000;

    public static FullRebuildRunBudget Create(long stopBudgetMilliseconds, string admissionUtc)
    {
        if (stopBudgetMilliseconds is < 1 or > int.MaxValue)
        {
            throw Invalid("Full Rebuild requires one explicit finite stop budget in milliseconds.");
        }
        ExternalControlProtocol.RequireUtc(admissionUtc, "full_rebuild_budget.admission_utc");
        var admission = DateTimeOffset.ParseExact(
            admissionUtc,
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal |
            System.Globalization.DateTimeStyles.AdjustToUniversal);
        var deadline = admission.AddMilliseconds(stopBudgetMilliseconds);
        return new FullRebuildRunBudget(
            stopBudgetMilliseconds,
            admissionUtc,
            deadline.ToUnixTimeMilliseconds());
    }

    public void Validate()
    {
        var expected = Create(StopBudgetMilliseconds, AdmissionUtc);
        if (DeadlineUnixMilliseconds != expected.DeadlineUnixMilliseconds)
        {
            throw Invalid("Full Rebuild budget deadline does not match admission plus budget.");
        }
    }

    public int RemainingMilliseconds(DateTimeOffset now)
    {
        Validate();
        var admission = DateTimeOffset.ParseExact(
            AdmissionUtc,
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal |
            System.Globalization.DateTimeStyles.AdjustToUniversal);
        var deadline = DateTimeOffset.FromUnixTimeMilliseconds(DeadlineUnixMilliseconds);
        if (now < admission)
        {
            throw Invalid(
                "Full Rebuild remaining budget cannot be established because current UTC precedes admission.");
        }
        var remaining = deadline - now;
        return remaining <= TimeSpan.Zero
            ? 0
            : checked((int)Math.Min(int.MaxValue, Math.Ceiling(remaining.TotalMilliseconds)));
    }

    private static ProjectServiceContractException Invalid(string message) => new(
        "full_rebuild_stop_budget_invalid",
        message);
}

internal sealed class FullRebuildMonotonicBudget
{
    private readonly long initialRemainingMilliseconds;
    private readonly IIndexJobMonotonicClock clock;
    private readonly long startedAt;

    public FullRebuildMonotonicBudget(
        FullRebuildRunBudget budget,
        DateTimeOffset now,
        IIndexJobMonotonicClock? clock = null)
    {
        ArgumentNullException.ThrowIfNull(budget);
        initialRemainingMilliseconds = budget.RemainingMilliseconds(now);
        this.clock = clock ?? SystemIndexJobMonotonicClock.Instance;
        if (this.clock.Frequency <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(clock));
        }
        startedAt = this.clock.GetTimestamp();
        if (startedAt < 0)
        {
            throw new InvalidOperationException(
                "The Full Rebuild monotonic clock returned a negative timestamp.");
        }
    }

    public long RemainingMilliseconds => Math.Max(
        0,
        initialRemainingMilliseconds - ElapsedMilliseconds);

    public bool IsExpired => RemainingMilliseconds == 0;

    private long ElapsedMilliseconds
    {
        get
        {
            var current = clock.GetTimestamp();
            if (current < startedAt)
            {
                throw new InvalidOperationException(
                    "The Full Rebuild monotonic clock regressed within one process.");
            }
            return checked((long)Math.Floor(
                (current - startedAt) * 1000d / clock.Frequency));
        }
    }
}
