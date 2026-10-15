using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;
using StableReader = Rice.UnityResDB.StableReader;
using EditorCoverage = RiceWithoutIce.UnityResDB.Editor.UnityResDBCoverageExclusion;
using EditorCoverageMatcher = RiceWithoutIce.UnityResDB.Editor.UnityResDBCoverageExclusionMatcher;

namespace Rice.UnityResDB.ProjectService;

internal static class SourceEpochOutcome
{
    public const string Converged = "converged";
    public const string Failed = "failed";
    public const string Cancelled = "cancelled";
    public const string Blocked = "blocked";
}

internal static class SourceEpochReason
{
    public const string None = "";
    public const string Cancelled = "source_epoch_cancelled";
    public const string InventoryFailure = "source_epoch_inventory_failure";
    public const string InventoryContentRead = "source_epoch_inventory_content_read";
    public const string RouteFailure = "source_epoch_route_failure";
    public const string ScopeOrConfigurationDrift = "scope_or_configuration_drift";
    public const string IdentityFailure = "source_epoch_identity_failure";
    public const string PathAmbiguityOrEscape = "source_epoch_path_ambiguity_or_escape";
    public const string WatcherError = "source_epoch_watcher_error";
    public const string WatcherOverflow = "source_epoch_watcher_overflow";
    public const string Deadline = "source_epoch_deadline";
    public const string NonConvergent = "source_epoch_non_convergent";
}

internal enum SourceEpochPathComparison
{
    Ordinal,
    OrdinalIgnoreCase
}

internal sealed record SourceEpochBindingInput(
    IReadOnlyList<string> LogicalRoots,
    IReadOnlyList<string> Excludes,
    SourceEpochPathComparison PathComparison,
    string ClassificationPolicyIdentity,
    string ExecutionProfileIdentity,
    string ConfigurationHash);

internal sealed record SourceEpochFrozenBinding(
    string Identity,
    IReadOnlyList<string> LogicalRoots,
    IReadOnlyList<string> Excludes,
    SourceEpochPathComparison PathComparison,
    string ClassificationPolicyIdentity,
    string ExecutionProfileIdentity,
    string ConfigurationHash);

internal sealed record SourceEpochOptions(
    TimeSpan QuietWindow,
    TimeSpan RoundDeadline);

internal sealed record SourceEpochInventoryEntry(
    string LogicalPath,
    string ClassificationKey,
    bool SourcePresent,
    StableReader.FileSignature? SourceIdentity,
    bool MetaPresent,
    StableReader.FileSignature? MetaIdentity);

internal sealed record SourceEpochInventoryCapture(
    IReadOnlyList<SourceEpochInventoryEntry> Entries,
    long SourceContentBytesRead,
    long MetaContentBytesRead);

[Flags]
internal enum SourceEpochWatcherOperations
{
    None = 0,
    Created = 1,
    Changed = 2,
    Deleted = 4,
    RenamedFrom = 8,
    RenamedTo = 16
}

internal enum SourceEpochWatcherEventKind
{
    Created,
    Changed,
    Deleted,
    Renamed
}

internal enum SourceEpochWatcherFault
{
    None,
    Error,
    Overflow
}

internal sealed record SourceEpochWatcherEvent(
    long Sequence,
    long ObservedTicks,
    SourceEpochWatcherEventKind Kind,
    string LogicalPath,
    string? PreviousLogicalPath = null);

internal sealed record SourceEpochWatcherRead(
    long HighWatermark,
    long TotalEventCount,
    long? LastObservedTicks,
    SourceEpochWatcherFault Fault,
    IReadOnlyList<SourceEpochWatcherEvent> Events);

internal sealed record SourceEpochWatcherSeal(
    bool Sealed,
    SourceEpochWatcherRead Read);

internal sealed record SourceEpochRouteSelection(
    string ClassificationKey,
    string Owner,
    string ClassificationPolicyIdentity);

internal sealed record SourceEpochRouteDispatch(
    int Round,
    string BindingIdentity,
    string LogicalPath,
    string ClassificationKey,
    string Owner);

internal sealed record SourceEpochRoundObservation(
    int Round,
    int InventoryEntryCount,
    long CoalescedWatcherPathCount,
    int DirtyPathCount,
    int RouteDispatchCount,
    long QuietWaitMicroseconds);

internal sealed record SourceEpochConvergenceProof(
    string Schema,
    string BindingIdentity,
    string FinalInventoryIdentity,
    int RoundCount,
    string ProofSha256);

internal sealed record SourceEpochResult(
    string Outcome,
    string Reason,
    SourceEpochFrozenBinding? Binding,
    int RoundCount,
    int InventoryCaptureCount,
    int InitialInventoryEntryCount,
    int FinalInventoryEntryCount,
    long ObservedWatcherEventCount,
    long CoalescedWatcherPathCount,
    IReadOnlyList<int> DirtyPathCounts,
    int RouteDispatchCount,
    long QuietWaitMicroseconds,
    long SourceInventoryContentBytesRead,
    long MetaInventoryContentBytesRead,
    IReadOnlyList<SourceEpochRoundObservation> Rounds,
    SourceEpochConvergenceProof? Proof);

internal interface ISourceEpochBindingProbe
{
    SourceEpochBindingInput Capture();
}

internal interface ISourceEpochInventory
{
    ValueTask<SourceEpochInventoryCapture> CaptureAsync(
        SourceEpochFrozenBinding binding,
        CancellationToken cancellationToken);
}

internal interface ISourceEpochWatcherObservation
{
    void Start();

    SourceEpochWatcherRead ReadSince(long afterSequence);

    SourceEpochWatcherSeal TrySeal(long expectedHighWatermark);
}

internal interface ISourceEpochRouteExecutor
{
    ValueTask BuildInitialCandidateAsync(
        SourceEpochFrozenBinding binding,
        CancellationToken cancellationToken);

    SourceEpochRouteSelection ResolveOwner(
        string logicalPath,
        string? knownClassificationKey);

    ValueTask DispatchAsync(
        SourceEpochRouteDispatch dispatch,
        CancellationToken cancellationToken);
}

internal interface ISourceEpochScheduler
{
    long NowTicks { get; }

    ValueTask WaitUntilAsync(long dueTicks, CancellationToken cancellationToken);
}

internal sealed class SourceEpochKernelException : Exception
{
    public SourceEpochKernelException(
        string outcome,
        string reason,
        string message,
        Exception? inner = null)
        : base(message, inner)
    {
        Outcome = outcome;
        Reason = reason;
    }

    public string Outcome { get; }

    public string Reason { get; }
}

internal sealed class SourceEpochKernel
{
    private const int MaximumRounds = 3;
    internal const string ProofSchema = "source-epoch-convergence-proof-v1";

    private readonly ISourceEpochBindingProbe bindingProbe;
    private readonly ISourceEpochInventory inventory;
    private readonly ISourceEpochWatcherObservation watcher;
    private readonly ISourceEpochRouteExecutor routes;
    private readonly ISourceEpochScheduler scheduler;
    private readonly SourceEpochOptions options;

    public SourceEpochKernel(
        ISourceEpochBindingProbe bindingProbe,
        ISourceEpochInventory inventory,
        ISourceEpochWatcherObservation watcher,
        ISourceEpochRouteExecutor routes,
        ISourceEpochScheduler scheduler,
        SourceEpochOptions options)
    {
        this.bindingProbe = bindingProbe ?? throw new ArgumentNullException(nameof(bindingProbe));
        this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        this.watcher = watcher ?? throw new ArgumentNullException(nameof(watcher));
        this.routes = routes ?? throw new ArgumentNullException(nameof(routes));
        this.scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async Task<SourceEpochResult> RunAsync(CancellationToken cancellationToken)
    {
        var metrics = new MutableMetrics();
        SourceEpochFrozenBinding? frozenBinding = null;
        try
        {
            ValidateOptions();
            cancellationToken.ThrowIfCancellationRequested();
            if (scheduler.NowTicks < 0)
            {
                throw Failure(
                    SourceEpochReason.Deadline,
                    "Source Epoch monotonic clock started with an invalid timestamp.");
            }

            frozenBinding = CaptureInitialBinding();
            StartWatcher();
            ObserveWatcher(ReadWatcher(afterSequence: 0), metrics);
            VerifyBinding(frozenBinding);

            var previous = await CaptureInventoryAsync(
                frozenBinding,
                metrics,
                cancellationToken).ConfigureAwait(false);
            metrics.InitialInventoryEntryCount = previous.Entries.Count;
            VerifyBinding(frozenBinding);

            await InvokeInitialBuildAsync(frozenBinding, cancellationToken).ConfigureAwait(false);
            ObserveWatcher(ReadWatcher(afterSequence: 0), metrics);
            VerifyBinding(frozenBinding);

            long watcherCursor = 0;
            IReadOnlyList<DirtyCandidate> pendingDispatch = Array.Empty<DirtyCandidate>();
            for (var round = 1; round <= MaximumRounds; round++)
            {
                metrics.RoundCount = round;
                var roundStartedTicks = scheduler.NowTicks;
                var roundDeadlineTicks = AddTicks(
                    roundStartedTicks,
                    options.RoundDeadline.Ticks,
                    SourceEpochReason.Deadline);
                var dispatchesBeforeRound = metrics.RouteDispatchCount;
                var waitBeforeRound = metrics.QuietWaitTicks;

                if (pendingDispatch.Count != 0)
                {
                    previous = await CaptureInventoryAsync(
                        frozenBinding,
                        metrics,
                        cancellationToken).ConfigureAwait(false);
                    AssertBeforeDeadline(roundDeadlineTicks);
                    VerifyBinding(frozenBinding);
                    await DispatchAsync(
                        round,
                        pendingDispatch,
                        frozenBinding,
                        watcherCursor,
                        roundDeadlineTicks,
                        metrics,
                        cancellationToken).ConfigureAwait(false);
                }

                await WaitForQuietAsync(
                    frozenBinding,
                    watcherCursor,
                    roundStartedTicks,
                    roundDeadlineTicks,
                    metrics,
                    cancellationToken).ConfigureAwait(false);

                var current = await CaptureInventoryAsync(
                    frozenBinding,
                    metrics,
                    cancellationToken).ConfigureAwait(false);
                AssertBeforeDeadline(roundDeadlineTicks);
                VerifyBinding(frozenBinding);

                var read = ReadWatcher(watcherCursor);
                ObserveWatcher(read, metrics);
                IReadOnlyList<DirtyCandidate> watcherDirty =
                    CoalesceWatcherPaths(read, frozenBinding);
                var dirty = Compare(previous, current, watcherDirty, frozenBinding);
                var highWatermark = read.HighWatermark;

                if (dirty.Count == 0)
                {
                    // Seal only after an empty comparison so an event racing proof issuance
                    // becomes work for the next bounded round instead of being lost.
                    var seal = TrySeal(highWatermark);
                    ObserveWatcher(seal.Read, metrics);
                    var lateDirty = CoalesceWatcherPaths(seal.Read, frozenBinding);
                    if (!seal.Sealed && lateDirty.Count == 0)
                    {
                        throw Failure(
                            SourceEpochReason.WatcherError,
                            "Watcher observation could not be sealed deterministically.");
                    }

                    watcherDirty = MergeDirty(watcherDirty, lateDirty, frozenBinding);
                    dirty = Compare(previous, current, watcherDirty, frozenBinding);
                    highWatermark = seal.Read.HighWatermark;
                    if (seal.Sealed && dirty.Count != 0)
                    {
                        throw Failure(
                            SourceEpochReason.WatcherError,
                            "Watcher observation sealed while retaining unprocessed events.");
                    }
                }

                metrics.CoalescedWatcherPathCount = checked(
                    metrics.CoalescedWatcherPathCount + watcherDirty.Count);
                metrics.FinalInventoryEntryCount = current.Entries.Count;
                metrics.DirtyPathCounts.Add(dirty.Count);
                metrics.Rounds.Add(new SourceEpochRoundObservation(
                    round,
                    current.Entries.Count,
                    watcherDirty.Count,
                    dirty.Count,
                    metrics.RouteDispatchCount - dispatchesBeforeRound,
                    ToMicroseconds(metrics.QuietWaitTicks - waitBeforeRound)));

                if (dirty.Count == 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    VerifyBinding(frozenBinding);
                    var proof = CreateProof(frozenBinding, current.Identity, round);
                    return metrics.ToResult(
                        SourceEpochOutcome.Converged,
                        SourceEpochReason.None,
                        frozenBinding,
                        proof);
                }

                if (round == MaximumRounds)
                {
                    throw Failure(
                        SourceEpochReason.NonConvergent,
                        "Source Epoch remained dirty after the third comparison round.");
                }

                watcherCursor = highWatermark;
                pendingDispatch = dirty;
                previous = current;
            }

            throw Failure(
                SourceEpochReason.NonConvergent,
                "Source Epoch exhausted its bounded convergence rounds.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return metrics.ToResult(
                SourceEpochOutcome.Cancelled,
                SourceEpochReason.Cancelled,
                frozenBinding,
                proof: null);
        }
        catch (SourceEpochKernelException exception)
        {
            return metrics.ToResult(
                exception.Outcome,
                exception.Reason,
                frozenBinding,
                proof: null);
        }
        catch
        {
            return metrics.ToResult(
                SourceEpochOutcome.Failed,
                SourceEpochReason.InventoryFailure,
                frozenBinding,
                proof: null);
        }
    }

    private void ValidateOptions()
    {
        if (options.QuietWindow <= TimeSpan.Zero ||
            options.QuietWindow == TimeSpan.MaxValue ||
            options.RoundDeadline <= TimeSpan.Zero ||
            options.RoundDeadline == TimeSpan.MaxValue)
        {
            throw Failure(
                SourceEpochReason.Deadline,
                "Source Epoch quiet windows and round deadlines must be finite and positive.");
        }
    }

    private SourceEpochFrozenBinding CaptureInitialBinding()
    {
        try
        {
            return FreezeBindingForIntegration(bindingProbe.Capture());
        }
        catch (SourceEpochKernelException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw Failure(
                SourceEpochReason.ScopeOrConfigurationDrift,
                "Source Epoch binding could not be captured.",
                exception);
        }
    }

    private void StartWatcher()
    {
        try
        {
            watcher.Start();
        }
        catch (Exception exception)
        {
            throw Failure(
                SourceEpochReason.WatcherError,
                "Watcher observation could not be started.",
                exception);
        }
    }

    private async ValueTask<CanonicalInventory> CaptureInventoryAsync(
        SourceEpochFrozenBinding binding,
        MutableMetrics metrics,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        SourceEpochInventoryCapture capture;
        try
        {
            capture = await inventory.CaptureAsync(binding, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (SourceEpochKernelException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw Failure(
                SourceEpochReason.InventoryFailure,
                "Source Epoch Inventory failed.",
                exception);
        }

        if (capture == null || capture.Entries == null ||
            capture.SourceContentBytesRead < 0 || capture.MetaContentBytesRead < 0)
        {
            throw Failure(
                SourceEpochReason.InventoryFailure,
                "Source Epoch Inventory returned invalid counters or entries.");
        }

        metrics.InventoryCaptureCount++;
        metrics.SourceContentBytesRead = checked(
            metrics.SourceContentBytesRead + capture.SourceContentBytesRead);
        metrics.MetaContentBytesRead = checked(
            metrics.MetaContentBytesRead + capture.MetaContentBytesRead);
        if (capture.SourceContentBytesRead != 0 || capture.MetaContentBytesRead != 0)
        {
            throw Failure(
                SourceEpochReason.InventoryContentRead,
                "Source Epoch Inventory crossed its zero-content boundary.");
        }

        return CanonicalizeInventory(capture, binding);
    }

    private async ValueTask InvokeInitialBuildAsync(
        SourceEpochFrozenBinding binding,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await routes.BuildInitialCandidateAsync(binding, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw Failure(
                SourceEpochReason.RouteFailure,
                "Initial candidate route execution failed.",
                exception);
        }
    }

    private async ValueTask DispatchAsync(
        int round,
        IReadOnlyList<DirtyCandidate> dirty,
        SourceEpochFrozenBinding binding,
        long watcherCursor,
        long deadlineTicks,
        MutableMetrics metrics,
        CancellationToken cancellationToken)
    {
        foreach (var candidate in dirty)
        {
            cancellationToken.ThrowIfCancellationRequested();
            AssertBeforeDeadline(deadlineTicks);
            ObserveWatcher(ReadWatcher(watcherCursor), metrics);
            VerifyBinding(binding);

            SourceEpochRouteSelection selection;
            try
            {
                selection = routes.ResolveOwner(
                    candidate.LogicalPath,
                    candidate.ClassificationKey);
                if (selection == null ||
                    string.IsNullOrWhiteSpace(selection.Owner) ||
                    string.IsNullOrWhiteSpace(selection.ClassificationKey) ||
                    !string.Equals(
                        selection.ClassificationPolicyIdentity,
                        binding.ClassificationPolicyIdentity,
                        StringComparison.Ordinal) ||
                    (candidate.ClassificationKey != null &&
                     !string.Equals(
                         candidate.ClassificationKey,
                         selection.ClassificationKey,
                         StringComparison.Ordinal)))
                {
                    throw new InvalidOperationException(
                        "A dirty path did not resolve to exactly one frozen route owner.");
                }

                await routes.DispatchAsync(
                    new SourceEpochRouteDispatch(
                        round,
                        binding.Identity,
                        candidate.LogicalPath,
                        selection.ClassificationKey,
                        selection.Owner),
                    cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                throw Failure(
                    SourceEpochReason.RouteFailure,
                    "Dirty-path route execution failed.",
                    exception);
            }

            metrics.RouteDispatchCount++;
            AssertBeforeDeadline(deadlineTicks);
            ObserveWatcher(ReadWatcher(watcherCursor), metrics);
            VerifyBinding(binding);
        }
    }

    private async ValueTask WaitForQuietAsync(
        SourceEpochFrozenBinding binding,
        long watcherCursor,
        long roundStartedTicks,
        long deadlineTicks,
        MutableMetrics metrics,
        CancellationToken cancellationToken)
    {
        var waitStartedTicks = scheduler.NowTicks;
        try
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                VerifyBinding(binding);
                var read = ReadWatcher(watcherCursor);
                ObserveWatcher(read, metrics);
                var quietStartTicks = Math.Max(
                    roundStartedTicks,
                    read.LastObservedTicks ?? roundStartedTicks);
                var quietDueTicks = AddTicks(
                    quietStartTicks,
                    options.QuietWindow.Ticks,
                    SourceEpochReason.Deadline);
                if (quietDueTicks > deadlineTicks)
                {
                    throw Failure(
                        SourceEpochReason.Deadline,
                        "Source Epoch quiet window exceeded its round deadline.");
                }

                var nowTicks = scheduler.NowTicks;
                if (nowTicks >= quietDueTicks)
                {
                    return;
                }

                try
                {
                    await scheduler.WaitUntilAsync(quietDueTicks, cancellationToken)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    throw Failure(
                        SourceEpochReason.Deadline,
                        "Source Epoch quiet wait failed.",
                        exception);
                }

                if (scheduler.NowTicks < nowTicks)
                {
                    throw Failure(
                        SourceEpochReason.Deadline,
                        "Source Epoch monotonic clock regressed.");
                }

                if (scheduler.NowTicks == nowTicks)
                {
                    var afterWait = ReadWatcher(watcherCursor);
                    ObserveWatcher(afterWait, metrics);
                    if (afterWait.HighWatermark == read.HighWatermark)
                    {
                        throw Failure(
                            SourceEpochReason.Deadline,
                            "Source Epoch scheduler made no observable progress.");
                    }
                }

                AssertBeforeDeadline(deadlineTicks);
            }
        }
        finally
        {
            var elapsedTicks = scheduler.NowTicks - waitStartedTicks;
            if (elapsedTicks >= 0)
            {
                metrics.QuietWaitTicks = checked(metrics.QuietWaitTicks + elapsedTicks);
            }
        }
    }

    private static CanonicalInventory CanonicalizeInventory(
        SourceEpochInventoryCapture capture,
        SourceEpochFrozenBinding binding)
    {
        var comparer = GetComparer(binding.PathComparison);
        var entries = new Dictionary<string, CanonicalInventoryEntry>(comparer);
        foreach (var input in capture.Entries)
        {
            if (input == null || string.IsNullOrWhiteSpace(input.ClassificationKey))
            {
                throw Failure(
                    SourceEpochReason.InventoryFailure,
                    "Source Epoch Inventory returned an incomplete entry.");
            }

            var logicalPath = NormalizeScopedPath(input.LogicalPath, binding, allowExcluded: false);
            if (logicalPath.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) ||
                (!input.SourcePresent && !input.MetaPresent) ||
                input.SourcePresent != (input.SourceIdentity != null) ||
                input.MetaPresent != (input.MetaIdentity != null))
            {
                throw Failure(
                    SourceEpochReason.IdentityFailure,
                    "Source Epoch Inventory returned an incomplete source/meta identity.");
            }

            var sourceDigest = input.SourcePresent
                ? ComputeStrongIdentity(input.SourceIdentity!)
                : "absent";
            var metaDigest = input.MetaPresent
                ? ComputeStrongIdentity(input.MetaIdentity!)
                : "absent";
            var entry = new CanonicalInventoryEntry(
                logicalPath,
                ValidateClassificationKey(input.ClassificationKey),
                input.SourcePresent,
                sourceDigest,
                input.MetaPresent,
                metaDigest);
            if (!entries.TryAdd(logicalPath, entry))
            {
                throw Failure(
                    SourceEpochReason.PathAmbiguityOrEscape,
                    "Source Epoch Inventory contained an ambiguous logical path.");
            }
        }

        var ordered = entries.Values
            .OrderBy(value => ComparisonKey(value.LogicalPath, binding.PathComparison),
                StringComparer.Ordinal)
            .ToArray();
        var identityLines = new List<string> { "source-epoch-inventory-v1" };
        foreach (var entry in ordered)
        {
            identityLines.Add(ComparisonKey(entry.LogicalPath, binding.PathComparison));
            identityLines.Add(entry.ClassificationKey);
            identityLines.Add(entry.SourcePresent ? "source=present" : "source=absent");
            identityLines.Add(entry.SourceIdentityDigest);
            identityLines.Add(entry.MetaPresent ? "meta=present" : "meta=absent");
            identityLines.Add(entry.MetaIdentityDigest);
        }

        return new CanonicalInventory(
            new ReadOnlyCollection<CanonicalInventoryEntry>(ordered),
            entries,
            HashLines(identityLines));
    }

    internal const string InitialInventoryProofSchema =
        "resdb-source-epoch-initial-inventory-proof-v1";

    internal static SourceEpochConvergenceProof CreateInitialInventoryProofForIntegration(
        SourceEpochFrozenBinding binding,
        SourceEpochInventoryCapture capture)
    {
        ArgumentNullException.ThrowIfNull(binding);
        ArgumentNullException.ThrowIfNull(capture);
        if (capture.SourceContentBytesRead != 0 || capture.MetaContentBytesRead != 0)
        {
            throw Failure(SourceEpochReason.InventoryFailure,
                "Initial Inventory read source or meta content.");
        }
        var identity = CanonicalizeInventory(capture, binding).Identity;
        return new SourceEpochConvergenceProof(
            InitialInventoryProofSchema,
            binding.Identity,
            identity,
            1,
            HashLines(new[] { InitialInventoryProofSchema, binding.Identity, identity }));
    }

    internal static void ValidateInitialInventoryProofForIntegration(
        SourceEpochFrozenBinding binding,
        SourceEpochConvergenceProof proof)
    {
        if (proof.Schema != InitialInventoryProofSchema ||
            proof.BindingIdentity != binding.Identity || proof.RoundCount != 1 ||
            proof.ProofSha256 != HashLines(new[] {
                InitialInventoryProofSchema, binding.Identity, proof.FinalInventoryIdentity }))
        {
            throw Failure(SourceEpochReason.InventoryFailure,
                "Initial Inventory proof does not match its frozen binding.");
        }
    }

    private static IReadOnlyList<DirtyCandidate> Compare(
        CanonicalInventory previous,
        CanonicalInventory current,
        IReadOnlyList<DirtyCandidate> watcherDirty,
        SourceEpochFrozenBinding binding)
    {
        var comparer = GetComparer(binding.PathComparison);
        var dirty = new Dictionary<string, DirtyCandidate>(comparer);
        foreach (var entry in previous.Entries)
        {
            if (!current.ByPath.TryGetValue(entry.LogicalPath, out var next) ||
                !Equivalent(entry, next))
            {
                var selected = next ?? entry;
                dirty[selected.LogicalPath] = new DirtyCandidate(
                    selected.LogicalPath,
                    selected.ClassificationKey);
            }
        }

        foreach (var entry in current.Entries)
        {
            if (!previous.ByPath.ContainsKey(entry.LogicalPath))
            {
                dirty[entry.LogicalPath] = new DirtyCandidate(
                    entry.LogicalPath,
                    entry.ClassificationKey);
            }
        }

        foreach (var candidate in watcherDirty)
        {
            if (current.ByPath.TryGetValue(candidate.LogicalPath, out var currentEntry))
            {
                dirty[candidate.LogicalPath] = new DirtyCandidate(
                    currentEntry.LogicalPath,
                    currentEntry.ClassificationKey);
            }
            else if (previous.ByPath.TryGetValue(candidate.LogicalPath, out var previousEntry))
            {
                dirty[candidate.LogicalPath] = new DirtyCandidate(
                    previousEntry.LogicalPath,
                    previousEntry.ClassificationKey);
            }
            else
            {
                dirty[candidate.LogicalPath] = candidate;
            }
        }

        return dirty.Values
            .OrderBy(value => ComparisonKey(value.LogicalPath, binding.PathComparison),
                StringComparer.Ordinal)
            .ToArray();
    }

    private static IReadOnlyList<DirtyCandidate> MergeDirty(
        IReadOnlyList<DirtyCandidate> first,
        IReadOnlyList<DirtyCandidate> second,
        SourceEpochFrozenBinding binding)
    {
        var comparer = GetComparer(binding.PathComparison);
        var merged = new Dictionary<string, DirtyCandidate>(comparer);
        foreach (var candidate in first.Concat(second))
        {
            merged[candidate.LogicalPath] = candidate;
        }

        return merged.Values
            .OrderBy(value => ComparisonKey(value.LogicalPath, binding.PathComparison),
                StringComparer.Ordinal)
            .ToArray();
    }

    private IReadOnlyList<DirtyCandidate> CoalesceWatcherPaths(
        SourceEpochWatcherRead read,
        SourceEpochFrozenBinding binding)
    {
        var comparer = GetComparer(binding.PathComparison);
        var paths = new Dictionary<string, SourceEpochWatcherOperations>(comparer);
        foreach (var item in read.Events.OrderBy(value => value.Sequence))
        {
            switch (item.Kind)
            {
                case SourceEpochWatcherEventKind.Created:
                    AddWatcherPath(item.LogicalPath, SourceEpochWatcherOperations.Created);
                    break;
                case SourceEpochWatcherEventKind.Changed:
                    AddWatcherPath(item.LogicalPath, SourceEpochWatcherOperations.Changed);
                    break;
                case SourceEpochWatcherEventKind.Deleted:
                    AddWatcherPath(item.LogicalPath, SourceEpochWatcherOperations.Deleted);
                    break;
                case SourceEpochWatcherEventKind.Renamed:
                    if (string.IsNullOrWhiteSpace(item.PreviousLogicalPath))
                    {
                        throw Failure(
                            SourceEpochReason.PathAmbiguityOrEscape,
                            "A rename observation did not contain both logical paths.");
                    }

                    AddWatcherPath(
                        item.PreviousLogicalPath,
                        SourceEpochWatcherOperations.Deleted |
                        SourceEpochWatcherOperations.RenamedFrom);
                    AddWatcherPath(
                        item.LogicalPath,
                        SourceEpochWatcherOperations.Created |
                        SourceEpochWatcherOperations.RenamedTo);
                    break;
                default:
                    throw Failure(
                        SourceEpochReason.WatcherError,
                        "Watcher observation used an unsupported event kind.");
            }
        }

        return paths.Keys
            .OrderBy(value => ComparisonKey(value, binding.PathComparison), StringComparer.Ordinal)
            .Select(value => new DirtyCandidate(value, ClassificationKey: null))
            .ToArray();

        void AddWatcherPath(string rawPath, SourceEpochWatcherOperations operation)
        {
            var logicalPath = NormalizeObservedResourcePath(rawPath, binding);
            if (logicalPath == null)
            {
                return;
            }

            paths.TryGetValue(logicalPath, out var existing);
            paths[logicalPath] = existing | operation;
        }
    }

    private static string? NormalizeObservedResourcePath(
        string rawPath,
        SourceEpochFrozenBinding binding)
    {
        var normalized = NormalizeScopedPath(rawPath, binding, allowExcluded: true);
        if (normalized.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
        {
            normalized = normalized[..^5];
            if (string.IsNullOrWhiteSpace(normalized))
            {
                throw Failure(
                    SourceEpochReason.PathAmbiguityOrEscape,
                    "A meta observation did not have a resource path.");
            }

            normalized = NormalizeScopedPath(normalized, binding, allowExcluded: true);
        }

        return IsExcluded(normalized, binding) ? null : normalized;
    }

    private static string NormalizeScopedPath(
        string rawPath,
        SourceEpochFrozenBinding binding,
        bool allowExcluded)
    {
        string normalized;
        try
        {
            normalized = LogicalPath.NormalizeRelative(rawPath);
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidDataException or
            ProjectServiceContractException)
        {
            throw Failure(
                SourceEpochReason.PathAmbiguityOrEscape,
                "Source Epoch observed an invalid or escaping logical path.",
                exception);
        }

        if (!binding.LogicalRoots.Any(root => IsWithin(normalized, root, binding.PathComparison)) ||
            (!allowExcluded && IsExcluded(normalized, binding)))
        {
            throw Failure(
                SourceEpochReason.PathAmbiguityOrEscape,
                "Source Epoch observed a path outside its frozen scope.");
        }

        return normalized;
    }

    private static bool IsExcluded(string logicalPath, SourceEpochFrozenBinding binding)
    {
        return new EditorCoverageMatcher(
            binding.Excludes,
            binding.PathComparison == SourceEpochPathComparison.OrdinalIgnoreCase)
            .IsExcluded(logicalPath);
    }

    private static bool IsWithin(
        string logicalPath,
        string root,
        SourceEpochPathComparison comparison)
    {
        var stringComparison = comparison == SourceEpochPathComparison.Ordinal
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;
        return string.Equals(logicalPath, root, stringComparison) ||
            logicalPath.StartsWith(root + "/", stringComparison);
    }

    private static bool Equivalent(
        CanonicalInventoryEntry first,
        CanonicalInventoryEntry second)
    {
        return string.Equals(
                first.ClassificationKey,
                second.ClassificationKey,
                StringComparison.Ordinal) &&
            first.SourcePresent == second.SourcePresent &&
            first.MetaPresent == second.MetaPresent &&
            string.Equals(
                first.SourceIdentityDigest,
                second.SourceIdentityDigest,
                StringComparison.Ordinal) &&
            string.Equals(
                first.MetaIdentityDigest,
                second.MetaIdentityDigest,
                StringComparison.Ordinal);
    }

    private SourceEpochWatcherRead ReadWatcher(long afterSequence)
    {
        SourceEpochWatcherRead read;
        try
        {
            read = watcher.ReadSince(afterSequence);
        }
        catch (Exception exception)
        {
            throw Failure(
                SourceEpochReason.WatcherError,
                "Watcher observation could not be read.",
                exception);
        }

        ValidateWatcherRead(read, afterSequence);
        if (read.LastObservedTicks > scheduler.NowTicks)
        {
            throw Failure(
                SourceEpochReason.WatcherError,
                "Watcher observation advanced beyond the monotonic clock.");
        }

        ThrowForWatcherFault(read.Fault);
        return read;
    }

    private SourceEpochWatcherSeal TrySeal(long expectedHighWatermark)
    {
        SourceEpochWatcherSeal seal;
        try
        {
            seal = watcher.TrySeal(expectedHighWatermark);
        }
        catch (Exception exception)
        {
            throw Failure(
                SourceEpochReason.WatcherError,
                "Watcher observation could not be sealed.",
                exception);
        }

        if (seal == null || seal.Read == null)
        {
            throw Failure(
                SourceEpochReason.WatcherError,
                "Watcher observation returned an invalid terminal seal.");
        }

        ValidateWatcherRead(seal.Read, expectedHighWatermark);
        if (seal.Read.LastObservedTicks > scheduler.NowTicks)
        {
            throw Failure(
                SourceEpochReason.WatcherError,
                "Watcher terminal observation advanced beyond the monotonic clock.");
        }

        ThrowForWatcherFault(seal.Read.Fault);
        return seal;
    }

    private static void ValidateWatcherRead(SourceEpochWatcherRead read, long afterSequence)
    {
        if (read == null || read.Events == null ||
            afterSequence < 0 || read.HighWatermark < afterSequence ||
            read.TotalEventCount != read.HighWatermark ||
            (read.LastObservedTicks != null && read.LastObservedTicks < 0))
        {
            throw Failure(
                SourceEpochReason.WatcherError,
                "Watcher observation returned invalid sequence metadata.");
        }

        if ((read.HighWatermark == afterSequence) != (read.Events.Count == 0))
        {
            throw Failure(
                SourceEpochReason.WatcherError,
                "Watcher observation omitted events inside its sequence window.");
        }

        long previousSequence = afterSequence;
        foreach (var item in read.Events.OrderBy(value => value.Sequence))
        {
            if (item == null || item.Sequence != previousSequence + 1 ||
                item.Sequence > read.HighWatermark || item.ObservedTicks < 0 ||
                item.ObservedTicks > (read.LastObservedTicks ?? -1))
            {
                throw Failure(
                    SourceEpochReason.WatcherError,
                    "Watcher observation returned non-canonical events.");
            }

            previousSequence = item.Sequence;
        }

        if (previousSequence != read.HighWatermark)
        {
            throw Failure(
                SourceEpochReason.WatcherError,
                "Watcher observation ended before its declared high watermark.");
        }
    }

    private static void ThrowForWatcherFault(SourceEpochWatcherFault fault)
    {
        switch (fault)
        {
            case SourceEpochWatcherFault.None:
                return;
            case SourceEpochWatcherFault.Error:
                throw Failure(
                    SourceEpochReason.WatcherError,
                    "Watcher reported an observation error.");
            case SourceEpochWatcherFault.Overflow:
                throw Failure(
                    SourceEpochReason.WatcherOverflow,
                    "Watcher reported an observation overflow.");
            default:
                throw Failure(
                    SourceEpochReason.WatcherError,
                    "Watcher reported an unknown fault.");
        }
    }

    private static void ObserveWatcher(
        SourceEpochWatcherRead read,
        MutableMetrics metrics)
    {
        metrics.ObservedWatcherEventCount = Math.Max(
            metrics.ObservedWatcherEventCount,
            read.TotalEventCount);
    }

    private void VerifyBinding(SourceEpochFrozenBinding expected)
    {
        try
        {
            var actual = FreezeBindingForIntegration(bindingProbe.Capture());
            if (!string.Equals(expected.Identity, actual.Identity, StringComparison.Ordinal))
            {
                throw Failure(
                    SourceEpochReason.ScopeOrConfigurationDrift,
                    "Source Epoch scope or configuration changed while the epoch was active.");
            }
        }
        catch (SourceEpochKernelException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw Failure(
                SourceEpochReason.ScopeOrConfigurationDrift,
                "Source Epoch scope or configuration could not be revalidated.",
                exception);
        }
    }

    internal static SourceEpochFrozenBinding FreezeBindingForIntegration(
        SourceEpochBindingInput input)
    {
        if (input == null || input.LogicalRoots == null || input.Excludes == null ||
            input.LogicalRoots.Count == 0 ||
            !IsCanonicalIdentityToken(input.ClassificationPolicyIdentity) ||
            !IsCanonicalIdentityToken(input.ExecutionProfileIdentity) ||
            !IsCanonicalSha256(input.ConfigurationHash))
        {
            throw Failure(
                SourceEpochReason.ScopeOrConfigurationDrift,
                "Source Epoch binding is incomplete.");
        }

        if (input.PathComparison is not (
            SourceEpochPathComparison.Ordinal or SourceEpochPathComparison.OrdinalIgnoreCase))
        {
            throw Failure(
                SourceEpochReason.ScopeOrConfigurationDrift,
                "Source Epoch path comparison rule is unsupported.");
        }

        var comparer = GetComparer(input.PathComparison);
        string[] roots;
        string[] excludes;
        try
        {
            roots = input.LogicalRoots
                .Select(LogicalPath.NormalizeRoot)
                .OrderBy(value => ComparisonKey(value, input.PathComparison), StringComparer.Ordinal)
                .ToArray();
            excludes = input.Excludes
                .Select(value =>
                {
                    EditorCoverage.RequireRule(value, "Source Epoch exclusion");
                    return value;
                })
                .OrderBy(value => ComparisonKey(value, input.PathComparison), StringComparer.Ordinal)
                .ToArray();
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidDataException or
            ProjectServiceContractException)
        {
            throw Failure(
                SourceEpochReason.ScopeOrConfigurationDrift,
                "Source Epoch binding contains a non-canonical path.",
                exception);
        }

        if (roots.Distinct(comparer).Count() != roots.Length ||
            excludes.Distinct(comparer).Count() != excludes.Length)
        {
            throw Failure(
                SourceEpochReason.ScopeOrConfigurationDrift,
                "Source Epoch binding contains duplicate or out-of-scope paths.");
        }
        try
        {
            EditorCoverage.RequireRulesWithinRoots(
                excludes,
                roots,
                "Source Epoch exclusions");
        }
        catch (InvalidDataException exception)
        {
            throw Failure(
                SourceEpochReason.ScopeOrConfigurationDrift,
                "Source Epoch binding contains an invalid exclusion rule.",
                exception);
        }

        var identityLines = new List<string>
        {
            "source-epoch-binding-v1",
            input.PathComparison.ToString(),
            input.ClassificationPolicyIdentity,
            input.ExecutionProfileIdentity,
            input.ConfigurationHash
        };
        identityLines.AddRange(roots.Select(value =>
            "root=" + ComparisonKey(value, input.PathComparison)));
        identityLines.AddRange(excludes.Select(value =>
            "exclude=" + ComparisonKey(value, input.PathComparison)));
        return new SourceEpochFrozenBinding(
            HashLines(identityLines),
            new ReadOnlyCollection<string>(roots),
            new ReadOnlyCollection<string>(excludes),
            input.PathComparison,
            input.ClassificationPolicyIdentity,
            input.ExecutionProfileIdentity,
            input.ConfigurationHash);
    }

    internal static void ValidateProofForIntegration(
        SourceEpochFrozenBinding binding,
        SourceEpochConvergenceProof proof)
    {
        ArgumentNullException.ThrowIfNull(binding);
        ArgumentNullException.ThrowIfNull(proof);
        var expected = CreateProof(binding, proof.FinalInventoryIdentity, proof.RoundCount);
        if (proof.Schema != ProofSchema || proof.RoundCount is < 1 or > MaximumRounds ||
            !string.Equals(proof.BindingIdentity, binding.Identity, StringComparison.Ordinal) ||
            !string.Equals(proof.ProofSha256, expected.ProofSha256, StringComparison.Ordinal))
        {
            throw Failure(
                SourceEpochReason.IdentityFailure,
                "Source Epoch convergence proof does not match its frozen binding.");
        }
    }

    private static string ComputeStrongIdentity(StableReader.FileSignature signature)
    {
        try
        {
            if (signature.DeletePending)
            {
                throw new InvalidOperationException("Delete-pending identity is not stable.");
            }

            return StableReader.StrongIdentityEvidence.ComputeDigest(signature);
        }
        catch (Exception exception)
        {
            throw Failure(
                SourceEpochReason.IdentityFailure,
                "Source Epoch Inventory requires complete strong_identity_v1 inputs.",
                exception);
        }
    }

    private void AssertBeforeDeadline(long deadlineTicks)
    {
        if (scheduler.NowTicks > deadlineTicks)
        {
            throw Failure(
                SourceEpochReason.Deadline,
                "Source Epoch exceeded its round deadline.");
        }
    }

    private static long AddTicks(long value, long duration, string reason)
    {
        try
        {
            return checked(value + duration);
        }
        catch (OverflowException exception)
        {
            throw Failure(reason, "Source Epoch time boundary overflowed.", exception);
        }
    }

    private static SourceEpochConvergenceProof CreateProof(
        SourceEpochFrozenBinding binding,
        string finalInventoryIdentity,
        int roundCount)
    {
        var digest = HashLines(new[]
        {
            ProofSchema,
            binding.Identity,
            finalInventoryIdentity,
            roundCount.ToString(System.Globalization.CultureInfo.InvariantCulture)
        });
        return new SourceEpochConvergenceProof(
            ProofSchema,
            binding.Identity,
            finalInventoryIdentity,
            roundCount,
            digest);
    }

    private static string HashLines(IEnumerable<string> lines)
    {
        var canonical = string.Join('\n', lines) + "\n";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)))
            .ToLowerInvariant();
    }

    private static string ValidateClassificationKey(string value)
    {
        if (!IsCanonicalIdentityToken(value))
        {
            throw Failure(
                SourceEpochReason.InventoryFailure,
                "Source Epoch Inventory returned a non-canonical classification key.");
        }

        return value;
    }

    private static bool IsCanonicalSha256(string? value)
    {
        return value != null && value.Length == 64 &&
            value.All(character => char.IsAsciiHexDigitLower(character));
    }

    private static bool IsCanonicalIdentityToken(string? value)
    {
        return !string.IsNullOrWhiteSpace(value) &&
            value.Length <= 256 &&
            string.Equals(value, value.Trim(), StringComparison.Ordinal) &&
            value.IndexOfAny(new[] { '\0', '\r', '\n' }) < 0;
    }

    private static StringComparer GetComparer(SourceEpochPathComparison comparison)
    {
        return comparison == SourceEpochPathComparison.Ordinal
            ? StringComparer.Ordinal
            : StringComparer.OrdinalIgnoreCase;
    }

    private static string ComparisonKey(
        string logicalPath,
        SourceEpochPathComparison comparison)
    {
        return comparison == SourceEpochPathComparison.Ordinal
            ? logicalPath
            : logicalPath.ToUpperInvariant();
    }

    private static long ToMicroseconds(long ticks)
    {
        return ticks / TimeSpan.TicksPerMicrosecond;
    }

    private static SourceEpochKernelException Failure(
        string reason,
        string message,
        Exception? inner = null)
    {
        return new SourceEpochKernelException(SourceEpochOutcome.Failed, reason, message, inner);
    }

    private sealed record CanonicalInventoryEntry(
        string LogicalPath,
        string ClassificationKey,
        bool SourcePresent,
        string SourceIdentityDigest,
        bool MetaPresent,
        string MetaIdentityDigest);

    private sealed record CanonicalInventory(
        IReadOnlyList<CanonicalInventoryEntry> Entries,
        IReadOnlyDictionary<string, CanonicalInventoryEntry> ByPath,
        string Identity);

    private sealed record DirtyCandidate(
        string LogicalPath,
        string? ClassificationKey);

    private sealed class MutableMetrics
    {
        public int RoundCount { get; set; }

        public int InventoryCaptureCount { get; set; }

        public int InitialInventoryEntryCount { get; set; }

        public int FinalInventoryEntryCount { get; set; }

        public long ObservedWatcherEventCount { get; set; }

        public long CoalescedWatcherPathCount { get; set; }

        public List<int> DirtyPathCounts { get; } = new();

        public int RouteDispatchCount { get; set; }

        public long QuietWaitTicks { get; set; }

        public long SourceContentBytesRead { get; set; }

        public long MetaContentBytesRead { get; set; }

        public List<SourceEpochRoundObservation> Rounds { get; } = new();

        public SourceEpochResult ToResult(
            string outcome,
            string reason,
            SourceEpochFrozenBinding? binding,
            SourceEpochConvergenceProof? proof)
        {
            return new SourceEpochResult(
                outcome,
                reason,
                binding,
                RoundCount,
                InventoryCaptureCount,
                InitialInventoryEntryCount,
                FinalInventoryEntryCount,
                ObservedWatcherEventCount,
                CoalescedWatcherPathCount,
                new ReadOnlyCollection<int>(DirtyPathCounts.ToArray()),
                RouteDispatchCount,
                ToMicroseconds(QuietWaitTicks),
                SourceContentBytesRead,
                MetaContentBytesRead,
                new ReadOnlyCollection<SourceEpochRoundObservation>(Rounds.ToArray()),
                proof);
        }
    }
}
