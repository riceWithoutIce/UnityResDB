using System.Diagnostics;
using System.Runtime.ExceptionServices;

namespace Rice.UnityResDB.ProjectService;

internal static partial class ProductionManifestScanner
{
    internal static int PreparationWidth(IndexWorkerLimits limits) =>
        limits.ParserConcurrency >= 2 && limits.MaximumOpenAttempts >= 4 ? 2 : 1;

    // No payloads or event histories escape a worker. The current scanner emits
    // at most one meta read, one prefix read and one policy exclusion per entry.
    private sealed class PreparedEntry
    {
        internal ManifestRecord? Record;
        internal ProductionManifestReadObservation? MetaRead, SourceRead;
        internal string? Exclusion;
        internal ExceptionDispatchInfo? Failure;
    }

    private static IEnumerable<ManifestRecord> PrepareBounded(
        IReadOnlyList<SourceEpochInventoryEntry> entries,
        IReadOnlyList<ProductionSourceRoot> roots, ProductionExcludeMatcher excludes,
        CancellationToken cancellationToken,
        Action<ProductionManifestReadObservation>? readObserver,
        Action<string>? conflictedMetaObserver, Action<string, string>? policyExclusionObserver,
        StartupPrefixDiagnostics? diagnostics, int width)
    {
        if (width is < 1 or > 2) throw new ArgumentOutOfRangeException(nameof(width));
        using var stopped = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var input = entries.OrderBy(v => v.LogicalPath, StringComparer.Ordinal).GetEnumerator();
        var gate = new object();
        var active = new Queue<(SourceEpochInventoryEntry Entry, Task<PreparedEntry> Task)>();
        var failureKnown = false;
        var exhausted = false;
        var lifetime = Stopwatch.GetTimestamp();
        diagnostics?.BeginPreparationConcurrency(width);
        diagnostics?.AddSpan("collection.inventory_scan.started", 0);

        PreparedEntry Execute(SourceEpochInventoryEntry entry)
        {
            var result = new PreparedEntry();
            var started = Stopwatch.GetTimestamp();
            diagnostics?.PreparationWorkerStarted();
            using var entryCost = diagnostics?.Measure("collection.entry", cpu: false);
            try
            {
                stopped.Token.ThrowIfCancellationRequested();
#if RESDB_PROVIDER_VALIDATION_HARNESS
                PreparationWriterHarnessControl.PreparationStarted.Value?.Invoke(entry.LogicalPath);
#endif
                ResourceObservation observation;
                using (var cost = diagnostics?.Measure("collection.cost.path_enumeration", cpu: false))
                { observation = ResolveObservation(roots, excludes, entry.LogicalPath); cost?.Complete(); }
                ValidateInventoryIdentity(entry, observation, diagnostics);
                result.Record = ObserveResolvedPath(observation, stopped.Token, read =>
                {
                    if (read.ContentKind == "meta" && result.MetaRead == null) result.MetaRead = read;
                    else if (read.ContentKind == "source" && result.SourceRead == null) result.SourceRead = read;
                    else throw new InvalidOperationException("Preparation read observation bound exceeded.");
                }, excludeMissingAndConflictedMeta: true,
                conflictedMetaObserver: _ => result.Exclusion = SourceEpochWorkerFastHandoff.ConflictedMetaReason,
                policyExclusionObserver: (reason, _) => result.Exclusion = reason,
                diagnostics: diagnostics);
                ValidateInventoryIdentity(entry, observation, diagnostics);
                entryCost?.Complete();
            }
            catch (Exception error)
            {
                result.Failure = ExceptionDispatchInfo.Capture(error);
                // Same lock as admission: no new work after failure is known.
                lock (gate) failureKnown = true;
            }
            finally
            {
                diagnostics?.PreparationWorkerFinished(Stopwatch.GetTimestamp() - started, result.Failure != null);
#if RESDB_PROVIDER_VALIDATION_HARNESS
                PreparationWriterHarnessControl.PreparationFinished.Value?.Invoke(entry.LogicalPath);
#endif
            }
            return result;
        }

        void Cancel() { try { stopped.Cancel(); } catch { /* preserve initiating failure */ } }
        void ThrowCancellation(ExceptionDispatchInfo? original = null)
        {
            Cancel();
            // Join before selecting: external cancellation may have interrupted
            // an earlier input while a later admitted input already failed.
            // The bounded queue retains original input-order business failures.
            foreach (var pending in active)
            {
                var completed = pending.Task.GetAwaiter().GetResult();
                if (completed.Failure is { SourceException: not OperationCanceledException } failure)
                    failure.Throw();
            }
            if (original != null) original.Throw();
            cancellationToken.ThrowIfCancellationRequested();
        }
        try
        {
            while (true)
            {
                lock (gate)
                {
                    while (!failureKnown && !exhausted && active.Count < width)
                    {
                        if (cancellationToken.IsCancellationRequested) break;
                        if (!input.MoveNext()) { exhausted = true; break; }
                        var entry = input.Current;
                        diagnostics?.PreparationOwned(active.Count + 1);
                        active.Enqueue((entry, Task.Run(() => Execute(entry), CancellationToken.None)));
                    }
                }
                if (active.Count == 0)
                {
                    if (cancellationToken.IsCancellationRequested) ThrowCancellation();
                    break;
                }
                var current = active.Peek();
                var waitStarted = Stopwatch.GetTimestamp();
                PreparedEntry result;
                try { result = current.Task.GetAwaiter().GetResult(); }
                finally { diagnostics?.PreparationOrderedWait(Stopwatch.GetTimestamp() - waitStarted); }
                // Failure selection is input-ordered. A later worker does not
                // cancel an earlier worker before its authoritative outcome.
                if (result.Failure is { SourceException: OperationCanceledException }) ThrowCancellation(result.Failure);
                if (result.Failure != null) { Cancel(); result.Failure.Throw(); }
                if (cancellationToken.IsCancellationRequested) ThrowCancellation();
                if (result.MetaRead != null) readObserver?.Invoke(result.MetaRead.Value);
                if (result.SourceRead != null) readObserver?.Invoke(result.SourceRead.Value);
                if (result.Exclusion == SourceEpochWorkerFastHandoff.ConflictedMetaReason)
                    conflictedMetaObserver?.Invoke(current.Entry.LogicalPath);
                else if (result.Exclusion != null)
                    policyExclusionObserver?.Invoke(result.Exclusion, current.Entry.LogicalPath);
                diagnostics?.AddSpan(result.Record == null ? "collection.outcome.excluded" : "collection.outcome.record", 0);
                diagnostics?.PreparationAccepted();
                active.Dequeue();
                if (result.Record != null) yield return result.Record;
            }
            diagnostics?.AddSpan("collection.inventory_scan.exhausted", 0);
        }
        finally
        {
            Cancel();
            foreach (var pending in active)
            {
                try { pending.Task.GetAwaiter().GetResult(); }
                catch { /* task failure or harness hook must not replace the caller's error */ }
            }
            diagnostics?.EndPreparationConcurrency(Stopwatch.GetTimestamp() - lifetime, active.Count);
        }
    }
}
