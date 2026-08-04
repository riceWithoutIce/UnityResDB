namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4LifecycleTracker
{
    private static readonly IReadOnlyDictionary<
        DocumentRangeV4LifecycleState,
        IReadOnlySet<DocumentRangeV4LifecycleState>> LegalTransitions =
        new Dictionary<DocumentRangeV4LifecycleState, IReadOnlySet<DocumentRangeV4LifecycleState>>
        {
            [DocumentRangeV4LifecycleState.Created] = Set(
                DocumentRangeV4LifecycleState.Planned),
            [DocumentRangeV4LifecycleState.Planned] = Set(
                DocumentRangeV4LifecycleState.CapacityChecked,
                DocumentRangeV4LifecycleState.Rollback),
            [DocumentRangeV4LifecycleState.CapacityChecked] = Set(
                DocumentRangeV4LifecycleState.ResourcesReserved,
                DocumentRangeV4LifecycleState.Joined,
                DocumentRangeV4LifecycleState.Rollback),
            [DocumentRangeV4LifecycleState.ResourcesReserved] = Set(
                DocumentRangeV4LifecycleState.WorkersReady,
                DocumentRangeV4LifecycleState.Joined,
                DocumentRangeV4LifecycleState.Rollback),
            [DocumentRangeV4LifecycleState.WorkersReady] = Set(
                DocumentRangeV4LifecycleState.StartGateReleased,
                DocumentRangeV4LifecycleState.Joined,
                DocumentRangeV4LifecycleState.Rollback),
            [DocumentRangeV4LifecycleState.StartGateReleased] = Set(
                DocumentRangeV4LifecycleState.Running,
                DocumentRangeV4LifecycleState.Joined),
            [DocumentRangeV4LifecycleState.Running] = Set(
                DocumentRangeV4LifecycleState.Joined),
            [DocumentRangeV4LifecycleState.Joined] = Set(
                DocumentRangeV4LifecycleState.Reducing,
                DocumentRangeV4LifecycleState.Rollback),
            [DocumentRangeV4LifecycleState.Reducing] = Set(
                DocumentRangeV4LifecycleState.Committed,
                DocumentRangeV4LifecycleState.Rollback),
            [DocumentRangeV4LifecycleState.Committed] = Set(
                DocumentRangeV4LifecycleState.Disposed),
            [DocumentRangeV4LifecycleState.Rollback] = Set(
                DocumentRangeV4LifecycleState.Disposed),
            [DocumentRangeV4LifecycleState.Disposed] =
                new HashSet<DocumentRangeV4LifecycleState>()
        };

    private readonly object gate = new();
    private readonly List<DocumentRangeV4LifecycleState> history = new()
    {
        DocumentRangeV4LifecycleState.Created
    };
    private DocumentRangeV4LifecycleState current =
        DocumentRangeV4LifecycleState.Created;

    public DocumentRangeV4LifecycleState Current
    {
        get
        {
            lock (gate)
            {
                return current;
            }
        }
    }

    public void Transition(DocumentRangeV4LifecycleState next)
    {
        lock (gate)
        {
            if (!LegalTransitions[current].Contains(next))
            {
                throw new DocumentRangeV4CapacityException(
                    DocumentRangeV4CapacityCodes.AdmissionInvariantViolation,
                    $"Lifecycle transition {current.ToContractValue()} -> " +
                    $"{next.ToContractValue()} is not permitted.");
            }
            current = next;
            history.Add(next);
        }
    }

    public IReadOnlyList<string> Snapshot()
    {
        lock (gate)
        {
            return history.Select(value => value.ToContractValue()).ToArray();
        }
    }

    public bool IsValidTerminalHistory()
    {
        lock (gate)
        {
            if (current != DocumentRangeV4LifecycleState.Disposed || history.Count < 4)
            {
                return false;
            }
            for (var index = 1; index < history.Count; index++)
            {
                if (!LegalTransitions[history[index - 1]].Contains(history[index]))
                {
                    return false;
                }
            }
            return history[^2] is DocumentRangeV4LifecycleState.Committed or
                DocumentRangeV4LifecycleState.Rollback;
        }
    }

    private static IReadOnlySet<DocumentRangeV4LifecycleState> Set(
        params DocumentRangeV4LifecycleState[] values)
    {
        return new HashSet<DocumentRangeV4LifecycleState>(values);
    }
}

internal sealed class DocumentRangeV4FailureJournal
{
    private readonly object gate = new();
    private readonly List<Entry> entries = new();
    private readonly HashSet<Exception> recordedExceptions = new(
        ReferenceEqualityComparer.Instance);
    private long sequence;

    public void Record(
        DocumentRangeV4CapacityException failure,
        DocumentRangeV4FailureKind kind,
        string origin,
        DocumentRangeV4LifecycleState lifecycleState)
    {
        ArgumentNullException.ThrowIfNull(failure);
        ArgumentException.ThrowIfNullOrWhiteSpace(origin);
        lock (gate)
        {
            if (!recordedExceptions.Add(failure))
            {
                return;
            }
            entries.Add(new Entry(
                failure,
                new DocumentRangeV4FailureReceipt(
                    ++sequence,
                    failure.Code,
                    failure.Message,
                    origin,
                    lifecycleState.ToContractValue(),
                    kind)));
        }
    }

    public DocumentRangeV4CapacityException? FirstInitiatingException()
    {
        lock (gate)
        {
            return entries
                .Where(value => value.Receipt.Kind == DocumentRangeV4FailureKind.Initiating)
                .OrderBy(value => value.Receipt.Sequence)
                .Select(value => value.Exception)
                .FirstOrDefault();
        }
    }

    public DocumentRangeV4FailureReceipt? PrimaryReceipt()
    {
        lock (gate)
        {
            return SelectPrimary(entries)?.Receipt;
        }
    }

    public IReadOnlyList<DocumentRangeV4FailureReceipt> SecondaryReceipts()
    {
        lock (gate)
        {
            var primary = SelectPrimary(entries);
            return entries
                .Where(value => !ReferenceEquals(value, primary))
                .OrderBy(value => value.Receipt.Sequence)
                .Select(value => value.Receipt)
                .ToArray();
        }
    }

    public bool ContainsCode(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        lock (gate)
        {
            return entries.Any(value => string.Equals(
                value.Receipt.Code,
                code,
                StringComparison.Ordinal));
        }
    }

    private static Entry? SelectPrimary(IReadOnlyList<Entry> values)
    {
        return values
            .Where(value => value.Receipt.Kind == DocumentRangeV4FailureKind.Initiating)
            .OrderBy(value => value.Receipt.Sequence)
            .FirstOrDefault() ??
            values
                .Where(value => value.Receipt.Kind ==
                    DocumentRangeV4FailureKind.Cancellation &&
                    !string.Equals(
                        value.Receipt.Code,
                        DocumentRangeV4CapacityCodes.SiblingCancelled,
                        StringComparison.Ordinal))
                .OrderBy(value => value.Receipt.Sequence)
                .FirstOrDefault() ??
            values
                .Where(value => value.Receipt.Kind ==
                    DocumentRangeV4FailureKind.Cancellation)
                .OrderBy(value => value.Receipt.Sequence)
                .FirstOrDefault() ??
            values
                .Where(value => value.Receipt.Kind == DocumentRangeV4FailureKind.Cleanup)
                .OrderBy(value => value.Receipt.Sequence)
                .FirstOrDefault();
    }

    private sealed record Entry(
        DocumentRangeV4CapacityException Exception,
        DocumentRangeV4FailureReceipt Receipt);
}
