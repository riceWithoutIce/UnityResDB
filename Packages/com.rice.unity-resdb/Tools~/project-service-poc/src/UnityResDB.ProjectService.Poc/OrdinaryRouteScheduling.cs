using System.Runtime.ExceptionServices;

namespace Rice.UnityResDB.ProjectService;

internal static class OrdinaryRouteScheduling
{
    internal enum Lane
    {
        Ordinary,
        IdentityOnly,
        Boundary
    }

    // A resource can have its YAML and meta attempts open at the same time.
    internal static int Width(IndexWorkerLimits limits) =>
        limits.ParserConcurrency >= 2 && limits.MaximumOpenAttempts >= 4 ? 2 : 1;

    internal static async Task RunAsync<T, TResult>(
        IEnumerable<T> records, int width, Func<T, bool> isOrdinary,
        Func<T, CancellationToken, ValueTask<TResult>> execute,
        Action<T, TResult> accept, CancellationToken cancellationToken)
        => await RunAsync(records, width,
            record => isOrdinary(record) ? Lane.Ordinary : Lane.Boundary,
            execute, accept, cancellationToken).ConfigureAwait(false);

    internal static async Task RunAsync<T, TResult>(
        IEnumerable<T> records, int width, Func<T, Lane> classify,
        Func<T, CancellationToken, ValueTask<TResult>> execute,
        Action<T, TResult> accept, CancellationToken cancellationToken)
    {
        if (width is < 1 or > 2) throw new ArgumentOutOfRangeException(nameof(width));
        using var stopped = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var sync = new object();
        ExceptionDispatchInfo? failure = null;
        var active = new List<Task<(T Record, TResult Result)>>(width);
        Task<(T Record, TResult Result)>? activeIdentity = null;

        void Fail(Exception exception)
        {
            lock (sync) failure ??= ExceptionDispatchInfo.Capture(exception);
            // Cancellation callbacks must not replace the initiating route failure.
            try { stopped.Cancel(); } catch { }
        }

        async Task<(T, TResult)> Execute(T record)
        {
            try
            {
                stopped.Token.ThrowIfCancellationRequested();
                return (record, await execute(record, stopped.Token).ConfigureAwait(false));
            }
            catch (Exception exception) { Fail(exception); throw; }
        }

        async Task CollectOne()
        {
            var completed = await Task.WhenAny(active).ConfigureAwait(false);
            var result = await completed.ConfigureAwait(false);
            active.Remove(completed);
            stopped.Token.ThrowIfCancellationRequested();
            accept(result.Record, result.Result);
        }

        async Task CollectIdentity()
        {
            var task = activeIdentity ?? throw new InvalidOperationException(
                "Identity lane has no active route.");
            activeIdentity = null;
            var result = await task.ConfigureAwait(false);
            stopped.Token.ThrowIfCancellationRequested();
            accept(result.Record, result.Result);
        }

        async Task DrainAll()
        {
            while (active.Count != 0) await CollectOne().ConfigureAwait(false);
            if (activeIdentity != null) await CollectIdentity().ConfigureAwait(false);
        }

        try
        {
            foreach (var record in records)
            {
                stopped.Token.ThrowIfCancellationRequested();
                switch (classify(record))
                {
                    case Lane.Ordinary:
                        if (active.Count == width) await CollectOne().ConfigureAwait(false);
                        lock (sync)
                        {
                            failure?.Throw();
                            stopped.Token.ThrowIfCancellationRequested();
                            // Provider work is synchronous CPU work. Bounded Task.Run is
                            // necessary to overlap it; the list never holds more than width.
                            active.Add(Task.Run(() => Execute(record), CancellationToken.None));
                        }
                        break;

                    case Lane.IdentityOnly:
                        // Identity-only is a single independent lane. It may overlap
                        // ordinary work, but identity routes remain serialized with each
                        // other to preserve their bounded reader/attempt footprint.
                        if (activeIdentity != null) await CollectIdentity().ConfigureAwait(false);
                        lock (sync)
                        {
                            failure?.Throw();
                            stopped.Token.ThrowIfCancellationRequested();
                            activeIdentity = Task.Run(() => Execute(record), CancellationToken.None);
                        }
                        break;

                    case Lane.Boundary:
                        // V4/deferred routes retain the historical hard boundary:
                        // neither ordinary nor identity work may cross it.
                        await DrainAll().ConfigureAwait(false);
                        var result = await Execute(record).ConfigureAwait(false);
                        stopped.Token.ThrowIfCancellationRequested();
                        accept(record, result.Item2);
                        break;

                    default:
                        throw new ArgumentOutOfRangeException(nameof(classify));
                }
            }
            await DrainAll().ConfigureAwait(false);
        }
        catch (Exception exception) { Fail(exception); }
        finally
        {
            // Includes failed/completed tasks still in the list. Never allow a
            // route to survive into Writer completion, candidate cleanup or disposal.
            try { await Task.WhenAll(active).ConfigureAwait(false); }
            catch (Exception exception) { Fail(exception); }
            if (activeIdentity != null)
            {
                try { await activeIdentity.ConfigureAwait(false); }
                catch (Exception exception) { Fail(exception); }
            }
        }
        failure?.Throw();
    }
}
