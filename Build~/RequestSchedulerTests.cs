using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using RiceWithoutIce.ResDb;

internal static class RequestSchedulerTests
{
    private static readonly List<string> checks = new List<string>();
    private static TaskCompletionSource<bool> Gate() => new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    private static void Check(bool result, string name) { if (!result) throw new Exception(name); checks.Add(name); }
    private static async Task Until(Func<bool> condition)
    {
        var clock = Stopwatch.StartNew();
        while (!condition()) { if (clock.Elapsed > TimeSpan.FromSeconds(3)) throw new Exception("Wait timeout"); await Task.Delay(5); }
    }
    private static async Task Error(Task<int> task, string code)
    {
        try { await task; throw new Exception("Expected " + code); }
        catch (ResDbScheduleException ex) { Check(ex.Code == code, code + "_" + checks.Count); }
    }
    private static void Reject(Action action, string code)
    {
        try { action(); throw new Exception("Expected " + code); }
        catch (ResDbScheduleException ex) { Check(ex.Code == code, code + "_" + checks.Count); }
    }
    private static int Main(string[] args)
    {
        try
        {
            Run().GetAwaiter().GetResult(); NativeCancellation(args[0], args[1]);
            File.WriteAllText(Path.Combine(args[1], "report.json"), JsonSerializer.Serialize(new { result = "PASS", count = checks.Count, checks, scope = "scheduler and native SQLite synthetic tests; no actual AI client or installed service" }));
            Console.WriteLine("PASS " + checks.Count + " scheduler/native checks"); return 0;
        }
        catch (Exception ex) { File.WriteAllText(Path.Combine(args[1], "failure.txt"), ex.ToString()); Console.WriteLine(ex); return 1; }
    }

    private static async Task Run()
    {
        using (var scheduler = new ResDbRequestScheduler<int>(new ResDbScheduleLimits { Sessions = 2, Queued = 4, QueuedPerSession = 2 }))
        {
            string a = scheduler.OpenSession(), b = scheduler.OpenSession();
            Reject(() => scheduler.OpenSession(), "session_limit");
            var entered = Gate(); var release = Gate(); var order = new List<string>();
            Task<int> running = scheduler.Submit(a, "same", async ct => { entered.SetResult(true); await release.Task; return 0; });
            await entered.Task;
            Task<int> a1 = scheduler.Submit(a, "a1", ct => { order.Add("a1"); return Task.FromResult(1); });
            Task<int> a2 = scheduler.Submit(a, "a2", ct => { order.Add("a2"); return Task.FromResult(2); });
            Reject(() => scheduler.Submit(a, "a3", ct => Task.FromResult(3)), "queue_full");
            Task<int> b1 = scheduler.Submit(b, "same", ct => { order.Add("b1"); return Task.FromResult(3); });
            Reject(() => scheduler.Submit(a, "same", ct => Task.FromResult(9)), "duplicate_request_id");
            Task<int> b2 = scheduler.Submit(b, "b2", ct => { order.Add("b2"); return Task.FromResult(4); });
            Check(scheduler.ActiveCount == 1 && scheduler.QueuedCount == 4, "bounded_active_and_waiting");
            release.SetResult(true); await Task.WhenAll(running, a1, a2, b1, b2);
            Check(string.Join(",", order) == "b1,a1,b2,a2", "round_robin_and_per_session_fifo");
            Check(await b1 == 3 && await running == 0, "same_id_different_sessions_isolated");
            await Until(() => scheduler.ActiveCount == 0 && scheduler.QueuedCount == 0);
            Check(scheduler.TouchSession(b), "authenticated_touch");
            scheduler.CloseSession(a); scheduler.CloseSession(b); Check(scheduler.SessionCount == 0, "explicit_close_reclaims");
            await scheduler.StopAsync(); Reject(() => scheduler.OpenSession(), "service_stopping");
        }
        using (var scheduler = new ResDbRequestScheduler<int>(new ResDbScheduleLimits { Queued = 1, QueuedPerSession = 4 }))
        {
            var a = scheduler.OpenSession(); var b = scheduler.OpenSession(); var c = scheduler.OpenSession();
            var entered = Gate(); var release = Gate();
            var active = scheduler.Submit(a, "active", async ct => { entered.SetResult(true); await release.Task; return 1; }); await entered.Task;
            var pending = scheduler.Submit(b, "wait", ct => Task.FromResult(2));
            Reject(() => scheduler.Submit(c, "overflow", ct => Task.FromResult(3)), "queue_full");
            scheduler.Cancel(b, "wait"); await Error(pending, "cancelled");
            await Until(() => scheduler.QueuedCount == 0);
            release.SetResult(true); await active; await scheduler.StopAsync();
        }
        using (var scheduler = new ResDbRequestScheduler<int>(new ResDbScheduleLimits { SweepInterval = TimeSpan.FromMilliseconds(5) }))
        {
            string a = scheduler.OpenSession(), b = scheduler.OpenSession(); var entered = Gate();
            var running = scheduler.Submit(a, "same", async ct => { entered.SetResult(true); await Task.Delay(10000, ct); return 1; }); await entered.Task;
            var other = scheduler.Submit(b, "same", ct => Task.FromResult(7));
            scheduler.Cancel(a, "same"); await Error(running, "cancelled"); Check(await other == 7, "cancel_does_not_affect_other_session");
            await Until(() => scheduler.ActiveCount == 0);
            using (var cancelled = new CancellationTokenSource())
            {
                cancelled.Cancel(); int called = 0;
                var task = scheduler.Submit(a, "external", ct => { called++; return Task.FromResult(1); }, cancelled.Token);
                await Error(task, "cancelled"); Check(called == 0, "cancelled_before_work_not_executed");
            }
            var failed = scheduler.Submit(a, "throw", ct => throw new InvalidOperationException("fixture failure"));
            try { await failed; throw new Exception("Expected work failure"); } catch (InvalidOperationException) { checks.Add("work_exception_observed"); }
            Check(await scheduler.Submit(b, "after", ct => Task.FromResult(9)) == 9, "worker_survives_failure");
            await scheduler.StopAsync();
        }
        using (var scheduler = new ResDbRequestScheduler<int>(new ResDbScheduleLimits { RequestTimeout = TimeSpan.FromMilliseconds(150), SweepInterval = TimeSpan.FromMilliseconds(5) }))
        {
            string a = scheduler.OpenSession(), b = scheduler.OpenSession(); var entered = Gate(); var release = Gate();
            var stalled = scheduler.Submit(a, "stall", async ct => { entered.SetResult(true); await release.Task; return 1; }); await entered.Task;
            int called = 0; var queued = scheduler.Submit(b, "queued", ct => { called++; return Task.FromResult(2); });
            await Error(stalled, "request_timeout"); await Error(queued, "request_timeout");
            Check(called == 0 && scheduler.ActiveCount == 1, "timeout_retains_slot_until_actual_exit");
            Check(scheduler.QueuedCount == 0, "expired_queue_removed");
            Reject(() => scheduler.Submit(a, "stall", ct => Task.FromResult(1)), "duplicate_request_id");
            release.SetResult(true); await Until(() => scheduler.ActiveCount == 0);
            Check(await scheduler.Submit(b, "recovered", ct => Task.FromResult(3)) == 3, "actual_exit_allows_recovery");
            await scheduler.StopAsync();
        }
        using (var scheduler = new ResDbRequestScheduler<int>(new ResDbScheduleLimits { SessionIdle = TimeSpan.FromMilliseconds(60), SweepInterval = TimeSpan.FromMilliseconds(5) }))
        {
            string session = scheduler.OpenSession(); await Until(() => scheduler.SessionCount == 0);
            Check(!scheduler.TouchSession(session), "idle_session_expired_without_delete");
            Reject(() => scheduler.Submit(session, "old", ct => Task.FromResult(1)), "session_unavailable");
            for (int n = 0; n < 30; n++)
            {
                string current = scheduler.OpenSession(); Check(await scheduler.Submit(current, "same", ct => Task.FromResult(1)) == 1, "repeated_session_" + n);
                scheduler.CloseSession(current);
            }
            Check(scheduler.SessionCount == 0 && scheduler.QueuedCount == 0, "repeat_sessions_return_to_baseline");
            await scheduler.StopAsync();
        }
        using (var scheduler = new ResDbRequestScheduler<int>())
        {
            var a = scheduler.OpenSession(); var b = scheduler.OpenSession(); var entered = Gate();
            var running = scheduler.Submit(a, "active", async ct => { entered.SetResult(true); await Task.Delay(10000, ct); return 0; }); await entered.Task;
            var waiting = scheduler.Submit(b, "queued", ct => Task.FromResult(1));
            await scheduler.StopAsync(); await Error(running, "service_stopping"); await Error(waiting, "service_stopping");
            Check(scheduler.ActiveCount == 0 && scheduler.QueuedCount == 0 && scheduler.SessionCount == 0, "stop_drains_and_reclaims");
        }
        using (var scheduler = new ResDbRequestScheduler<int>(new ResDbScheduleLimits { Sessions = 1 }))
        {
            string session = scheduler.OpenSession(); var entered = Gate(); var release = Gate();
            var running = scheduler.Submit(session, "active", async ct => { entered.SetResult(true); await release.Task; return 0; }); await entered.Task;
            scheduler.CloseSession(session); await Error(running, "session_closed");
            Check(!scheduler.TouchSession(session) && scheduler.SessionCount == 1, "closed_active_session_retains_capacity");
            Reject(() => scheduler.OpenSession(), "session_limit");
            Task stopped = scheduler.StopAsync(); Check(!stopped.IsCompleted, "stop_waits_for_actual_worker_exit");
            release.SetResult(true); await stopped; Check(scheduler.SessionCount == 0, "closed_active_session_finally_reclaimed");
        }
    }

    private static void NativeCancellation(string library, string output)
    {
        using (var db = new ResDbNativeSqliteConnection(library, Path.Combine(output, "native.sqlite"), false))
        using (var cancel = new CancellationTokenSource())
        {
            db.ObserveCancellation(cancel.Token); cancel.CancelAfter(50); var clock = Stopwatch.StartNew();
            try
            {
                db.ExecuteScalar<long>("WITH RECURSIVE sequence(x) AS (VALUES(1) UNION ALL SELECT x+1 FROM sequence WHERE x<1000000000) SELECT sum(x) FROM sequence");
                throw new Exception("Native long statement ignored cancellation");
            }
            catch (OperationCanceledException) { Check(clock.Elapsed < TimeSpan.FromSeconds(3), "native_progress_interrupts_executing_statement"); }
        }
        using (var db = new ResDbNativeSqliteConnection(library, Path.Combine(output, "native.sqlite"), true))
            Check(db.ExecuteScalar<int>("SELECT 1") == 1, "cancelled_connection_disposed_and_database_reopens");
    }
}
