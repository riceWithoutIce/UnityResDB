using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace RiceWithoutIce.ResDb
{
    internal sealed class ResDbScheduleException : Exception
    {
        public string Code { get; }
        public ResDbScheduleException(string code) : base(code) { Code = code; }
    }

    internal sealed class ResDbScheduleLimits
    {
        public int Sessions { get; set; } = 16;
        public int Queued { get; set; } = 32;
        public int QueuedPerSession { get; set; } = 4;
        public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(10);
        public TimeSpan SessionIdle { get; set; } = TimeSpan.FromMinutes(5);
        public TimeSpan SweepInterval { get; set; } = TimeSpan.FromMilliseconds(100);
    }

    /// <summary>One worker, per-session FIFO and round-robin selection. No per-session threads/timers.</summary>
    internal sealed class ResDbRequestScheduler<T> : IDisposable
    {
        private sealed class Session
        {
            public string Id;
            public bool Closed;
            public long Touched;
            public readonly LinkedList<Request> Queue = new LinkedList<Request>();
            public readonly Dictionary<string, Request> Requests = new Dictionary<string, Request>(StringComparer.Ordinal);
        }
        private sealed class Request
        {
            public Session Session;
            public string Id;
            public long Deadline;
            public Func<CancellationToken, Task<T>> Work;
            public CancellationToken External;
            public readonly CancellationTokenSource Cancellation = new CancellationTokenSource();
            public readonly TaskCompletionSource<T> Completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            public string StopReason;
            public LinkedListNode<Request> Node;
        }

        private readonly object gate = new object();
        private readonly List<Session> order = new List<Session>();
        private readonly Dictionary<string, Session> sessions = new Dictionary<string, Session>(StringComparer.Ordinal);
        private readonly Timer timer;
        private readonly int maxSessions, maxQueued, maxPerSession;
        private readonly long timeout, idle;
        private int queued, cursor;
        private Request active;
        private bool pumping, stopped;
        private Task pump = Task.CompletedTask;

        public ResDbRequestScheduler(ResDbScheduleLimits limits = null)
        {
            limits = limits ?? new ResDbScheduleLimits();
            if (limits.Sessions < 1 || limits.Queued < 1 || limits.QueuedPerSession < 1 ||
                limits.RequestTimeout <= TimeSpan.Zero || limits.SessionIdle <= TimeSpan.Zero ||
                limits.SweepInterval < TimeSpan.FromMilliseconds(1)) throw new ArgumentException("Invalid scheduler limits.");
            maxSessions = limits.Sessions; maxQueued = limits.Queued; maxPerSession = limits.QueuedPerSession;
            timeout = Ticks(limits.RequestTimeout); idle = Ticks(limits.SessionIdle);
            timer = new Timer(_ => Sweep(), null, limits.SweepInterval, limits.SweepInterval);
        }

        public string OpenSession()
        {
            lock (gate)
            {
                if (stopped) throw new ResDbScheduleException("service_stopping");
                if (sessions.Count >= maxSessions) throw new ResDbScheduleException("session_limit");
                var session = new Session { Id = Guid.NewGuid().ToString("N"), Touched = Stopwatch.GetTimestamp() };
                sessions.Add(session.Id, session); order.Add(session); return session.Id;
            }
        }

        // Transport calls for authenticated activity, including tool discovery; disconnect does not call CloseSession.
        public bool TouchSession(string id)
        {
            lock (gate)
            {
                if (stopped || id == null || !sessions.TryGetValue(id, out Session session) || session.Closed) return false;
                session.Touched = Stopwatch.GetTimestamp(); return true;
            }
        }

        public Task<T> Submit(string sessionId, string requestId, Func<CancellationToken, Task<T>> work,
            CancellationToken cancellation = default)
        {
            if (work == null) throw new ArgumentNullException(nameof(work));
            if (string.IsNullOrEmpty(requestId) || requestId.Length > 128) throw new ResDbScheduleException("invalid_request_id");
            lock (gate)
            {
                if (stopped) throw new ResDbScheduleException("service_stopping");
                if (sessionId == null || !sessions.TryGetValue(sessionId, out Session session) || session.Closed)
                    throw new ResDbScheduleException("session_unavailable");
                if (session.Requests.ContainsKey(requestId)) throw new ResDbScheduleException("duplicate_request_id");
                if (queued >= maxQueued || session.Queue.Count >= maxPerSession) throw new ResDbScheduleException("queue_full");
                long now = Stopwatch.GetTimestamp(); session.Touched = now;
                var request = new Request { Session = session, Id = requestId, Work = work, External = cancellation, Deadline = now + timeout };
                request.Node = session.Queue.AddLast(request); session.Requests.Add(requestId, request); queued++;
                if (!pumping) { pumping = true; pump = Task.Run(Pump); }
                return request.Completion.Task;
            }
        }

        public void Cancel(string sessionId, string requestId)
        {
            Request target = null;
            lock (gate)
            {
                if (sessionId != null && requestId != null && sessions.TryGetValue(sessionId, out Session session) &&
                    session.Requests.TryGetValue(requestId, out Request request))
                { Mark(request, "cancelled"); target = request; }
            }
            Signal(target);
        }

        public void CloseSession(string id)
        {
            var targets = new List<Request>();
            lock (gate)
            {
                if (id != null && sessions.TryGetValue(id, out Session session)) Close(session, "session_closed", targets);
                RemoveClosed();
            }
            foreach (Request request in targets) Signal(request);
        }

        public int SessionCount { get { lock (gate) return sessions.Count; } }
        public int QueuedCount { get { lock (gate) return queued; } }
        public int ActiveCount { get { lock (gate) return active == null ? 0 : 1; } }
        public bool ContainsSession(string id) { lock (gate) return id != null && sessions.ContainsKey(id); }

        public Task StopAsync()
        {
            var targets = new List<Request>();
            Task pending;
            lock (gate)
            {
                stopped = true;
                foreach (Session session in order) Close(session, "service_stopping", targets);
                RemoveClosed(); pending = pump;
            }
            timer.Dispose();
            foreach (Request request in targets) Signal(request);
            return pending;
        }

        public void Dispose() { _ = StopAsync(); }

        private async Task Pump()
        {
            while (true)
            {
                Request request = null;
                lock (gate)
                {
                    for (int n = 0; n < order.Count; n++)
                    {
                        int index = (cursor + n) % order.Count;
                        Session session = order[index];
                        if (session.Queue.Count == 0) continue;
                        request = session.Queue.First.Value; session.Queue.RemoveFirst(); request.Node = null; queued--;
                        active = request; cursor = (index + 1) % order.Count; break;
                    }
                    if (request == null) { pumping = false; return; }
                }
                T value = default;
                Exception failure = null;
                try
                {
                    lock (gate) CheckStop(request, Stopwatch.GetTimestamp());
                    if (request.StopReason == null) value = await request.Work(request.Cancellation.Token).ConfigureAwait(false);
                }
                catch (Exception ex) { failure = ex; }
                lock (gate)
                {
                    CheckStop(request, Stopwatch.GetTimestamp());
                    if (request.StopReason != null) request.Completion.TrySetException(new ResDbScheduleException(request.StopReason));
                    else if (failure != null) request.Completion.TrySetException(failure);
                    else request.Completion.TrySetResult(value);
                    active = null; request.Session.Requests.Remove(request.Id);
                    request.Work = null; RemoveClosed();
                }
                request.Cancellation.Dispose();
            }
        }

        private void Sweep()
        {
            var targets = new List<Request>();
            lock (gate)
            {
                if (stopped) return;
                long now = Stopwatch.GetTimestamp();
                foreach (Session session in order)
                {
                    // A running/queued request keeps a session live only until its bounded request deadline.
                    if (!session.Closed && session.Requests.Count == 0 && now - session.Touched >= idle)
                        Close(session, "session_expired", targets);
                    foreach (Request request in new List<Request>(session.Requests.Values))
                    {
                        CheckStop(request, now);
                        if (request.StopReason == null) continue;
                        if (request.Node != null)
                        {
                            session.Queue.Remove(request.Node); request.Node = null; queued--; session.Requests.Remove(request.Id);
                            request.Work = null; request.Cancellation.Dispose();
                        }
                        else targets.Add(request);
                    }
                }
                RemoveClosed();
            }
            foreach (Request request in targets) Signal(request);
        }

        private static void CheckStop(Request request, long now)
        {
            if (request.External.IsCancellationRequested) Mark(request, "cancelled");
            else if (now >= request.Deadline) Mark(request, "request_timeout");
        }

        private static void Mark(Request request, string reason)
        {
            if (request.StopReason != null) return;
            request.StopReason = reason;
            request.Completion.TrySetException(new ResDbScheduleException(reason));
        }

        private void Close(Session session, string reason, List<Request> targets)
        {
            session.Closed = true;
            foreach (Request request in session.Requests.Values) { Mark(request, reason); if (request.Node == null) targets.Add(request); }
            foreach (Request request in session.Queue) { request.Node = null; request.Work = null; request.Cancellation.Dispose(); queued--; }
            session.Queue.Clear();
            session.Requests.Clear();
            // Keep the closed session counted while its actual worker is still running.
            if (active != null && active.Session == session) session.Requests.Add(active.Id, active);
        }

        private void RemoveClosed()
        {
            for (int i = order.Count - 1; i >= 0; i--)
            {
                Session session = order[i];
                if (!session.Closed || session.Requests.Count != 0) continue;
                order.RemoveAt(i); sessions.Remove(session.Id);
                if (i < cursor) cursor--;
            }
            if (order.Count == 0) cursor = 0; else cursor %= order.Count;
        }

        private static void Signal(Request request)
        {
            if (request == null) return;
            try { request.Cancellation.Cancel(); } catch (ObjectDisposedException) { }
            catch (AggregateException) { /* A bad consumer callback cannot crash the sweep timer. */ }
        }
        private static long Ticks(TimeSpan value) => checked((long)(value.TotalSeconds * Stopwatch.Frequency));
    }
}
