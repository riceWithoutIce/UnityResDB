using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace RiceWithoutIce.ResDb
{
    /// <summary>Project-owned loopback endpoint. No Unity API calls, subprocesses or global client config.</summary>
    internal sealed class ResDbMcpHttpServer
    {
        private sealed class Session
        {
            public string Id;
            public StreamableHttpServerTransport Transport;
            public McpServer Server;
            public Task Run;
            public int InFlight, ToolsInFlight, ControlInFlight, Controls, Notifications;
            public long Window, NotificationWindow;
        }

        private readonly object gate = new object();
        private readonly HttpListener listener = new HttpListener();
        private readonly CancellationTokenSource stop = new CancellationTokenSource();
        private readonly ResDbRequestScheduler<ResDbQueryResponse> scheduler;
        private readonly Dictionary<string, Session> sessions = new Dictionary<string, Session>(StringComparer.Ordinal);
        private readonly HashSet<Task> handlers = new HashSet<Task>();
        private readonly Func<ResDbQueryRequest, CancellationToken, Task<ResDbQueryResponse>> dispatch;
        private readonly string token, version;
        private readonly int port;
        private Task accepting, collecting, stopping;
        private int httpActive, globalRequests, globalNotifications, toolActive, controlActive;
        private long globalWindow, notificationWindow;
        private const int MaximumHttp = 36; // 32 tool handlers plus four reserved protocol-control handlers.
        internal int SessionCount { get { lock (gate) return sessions.Count; } }
        internal int ActiveHttpCount { get { lock (gate) return httpActive; } }
        public string Endpoint => "http://127.0.0.1:" + port + "/mcp";

        public ResDbMcpHttpServer(int port, string token, string version,
            Func<ResDbQueryRequest, CancellationToken, Task<ResDbQueryResponse>> dispatch, ResDbScheduleLimits limits = null)
        {
            if (port < 1024 || port > 65535 || string.IsNullOrEmpty(token) || token.Length != 64) throw new ArgumentException("Invalid endpoint settings.");
            this.port = port; this.token = token; this.version = version;
            this.dispatch = dispatch ?? throw new ArgumentNullException(nameof(dispatch));
            scheduler = new ResDbRequestScheduler<ResDbQueryResponse>(limits);
        }

        public void Start()
        {
            lock (gate)
            {
                if (accepting != null || stop.IsCancellationRequested) throw new InvalidOperationException("Endpoint already started or stopped.");
                listener.Prefixes.Add("http://127.0.0.1:" + port + "/");
                try { listener.Start(); }
                catch { listener.Close(); scheduler.Dispose(); throw; }
                accepting = Task.Run(Accept);
                collecting = Task.Run(Collect);
            }
        }

        public Task StopAsync()
        {
            lock (gate)
            {
                if (stopping != null) return stopping;
                stop.Cancel(); listener.Close();
                Task worker = scheduler.StopAsync();
                stopping = Task.Run(async () =>
                {
                    if (accepting != null) await accepting.ConfigureAwait(false);
                    if (collecting != null) await collecting.ConfigureAwait(false);
                    Task[] pending; lock (gate) pending = handlers.ToArray();
                    await Task.WhenAll(pending).ConfigureAwait(false);
                    await worker.ConfigureAwait(false);
                    Session[] remaining; lock (gate) { remaining = sessions.Values.ToArray(); sessions.Clear(); }
                    foreach (Session session in remaining) await DisposeSession(session).ConfigureAwait(false);
                    stop.Dispose();
                });
                return stopping;
            }
        }

        private async Task Accept()
        {
            while (!stop.IsCancellationRequested)
            {
                HttpListenerContext context;
                try { context = await listener.GetContextAsync().ConfigureAwait(false); }
                catch (Exception) when (stop.IsCancellationRequested) { break; }
                lock (gate)
                {
                    if (stop.IsCancellationRequested) { context.Response.Abort(); continue; }
                    if (httpActive >= MaximumHttp)
                    { context.Response.StatusCode = 503; context.Response.Close(); continue; }
                    httpActive++;
                    Task task = Task.Run(() => Handle(context));
                    handlers.Add(task);
                    _ = task.ContinueWith(done => { lock (gate) { handlers.Remove(done); httpActive--; } }, TaskScheduler.Default);
                }
            }
        }

        private async Task Handle(HttpListenerContext context)
        {
            Session session = null;
            bool ownsSlot = false;
            bool control = false;
            using (var lifetime = CancellationTokenSource.CreateLinkedTokenSource(stop.Token))
            {
                lifetime.CancelAfter(TimeSpan.FromSeconds(15));
                using (lifetime.Token.Register(() => { try { context.Request.InputStream.Close(); context.Response.Abort(); } catch { } }))
                try
                {
                    HttpListenerRequest request = context.Request;
                    HttpListenerResponse response = context.Response;
                    if (request.Url.Authority != "127.0.0.1:" + port || request.Url.AbsolutePath != "/mcp" || request.Url.Query.Length != 0)
                    { response.StatusCode = 404; return; }
                    if (!SameCredential(request.Headers["Authorization"], "Bearer " + token)) { response.StatusCode = 401; return; }
                    // Native local clients omit Origin. Browser origins are not enabled in v1.
                    if (request.Headers["Origin"] != null) { response.StatusCode = 403; return; }
                    string id = request.Headers["Mcp-Session-Id"];
                    if (request.HttpMethod != "POST" && request.HttpMethod != "DELETE") { response.StatusCode = 405; return; }
                    if (request.HttpMethod == "DELETE")
                    {
                        lock (gate)
                        {
                            if (id == null || !sessions.TryGetValue(id, out session) || !scheduler.TouchSession(id)) { response.StatusCode = 404; return; }
                            scheduler.CloseSession(id);
                        }
                        response.StatusCode = 204; return;
                    }
                    if (request.ContentType == null || !request.ContentType.Split(';')[0].Trim().Equals("application/json", StringComparison.OrdinalIgnoreCase))
                    { response.StatusCode = 415; return; }
                    if (request.ContentLength64 > 32768) { response.StatusCode = 413; return; }
                    string raw = await ReadBody(request, lifetime.Token).ConfigureAwait(false);
                    if (!ResDbMcpTools.ValidateRawJson(raw, out string invalid)) { response.StatusCode = invalid == "input_too_large" ? 413 : 400; return; }
                    using (var json = JsonDocument.Parse(raw))
                    {
                        JsonElement message = json.RootElement;
                        if (!Envelope(message)) { response.StatusCode = 400; return; }
                        string method = message.GetProperty("method").GetString();
                        control = method != "tools/call";
                        bool initialize = method == "initialize";
                        lock (gate)
                        {
                            if (initialize)
                            {
                                if (id != null || !message.TryGetProperty("id", out _) || sessions.Count >= 16) { response.StatusCode = 503; return; }
                                string opened;
                                try { opened = scheduler.OpenSession(); }
                                catch (ResDbScheduleException) { response.StatusCode = 503; return; }
                                try
                                {
                                    var transport = new StreamableHttpServerTransport(null) { SessionId = opened };
                                    var tools = new ResDbMcpTools((requestId, query, cancellation) => scheduler.Submit(opened, requestId,
                                        ct => dispatch(query, ct), cancellation));
                                    var options = new McpServerOptions
                                    {
                                        ServerInfo = JsonSerializer.Deserialize<Implementation>(JsonSerializer.Serialize(new { name = "resdb", version })),
                                        ProtocolVersion = "2025-11-25", ScopeRequests = false, InitializationTimeout = TimeSpan.FromSeconds(10),
                                        Handlers = tools.CreateHandlers(),
                                        ServerInstructions = "Read-only resource index for one open Unity project. Check status and retain view_id on later pages. Index state is an observation, not full filesystem freshness. Do not retry overload or timeout requests in a tight loop."
                                    };
                                    var server = McpServer.Create(transport, options, null, null);
                                    session = new Session { Id = opened, Transport = transport, Server = server, Run = server.RunAsync(stop.Token) };
                                    sessions.Add(opened, session);
                                }
                                catch { scheduler.CloseSession(opened); throw; }
                                response.Headers["Mcp-Session-Id"] = opened;
                            }
                            else
                            {
                                if (id == null || !sessions.TryGetValue(id, out session) || !scheduler.TouchSession(id)) { response.StatusCode = 404; return; }
                                if (request.Headers["MCP-Protocol-Version"] != "2025-11-25") { response.StatusCode = 400; return; }
                            }
                            if (control)
                            {
                                if (session.ControlInFlight >= 2 || controlActive >= 4 ||
                                    !Take(ref session.NotificationWindow, ref session.Notifications, 16) ||
                                    !Take(ref notificationWindow, ref globalNotifications, 32)) { response.StatusCode = 429; return; }
                                session.ControlInFlight++; controlActive++;
                            }
                            else
                            {
                                if (session.ToolsInFlight >= 4 || toolActive >= 32 || !Take(ref session.Window, ref session.Controls, 32) ||
                                    !Take(ref globalWindow, ref globalRequests, 128)) { response.StatusCode = 429; return; }
                                session.ToolsInFlight++; toolActive++;
                            }
                            session.InFlight++; ownsSlot = true;
                        }
                        JsonRpcMessage rpc;
                        try { rpc = JsonSerializer.Deserialize<JsonRpcMessage>(raw); }
                        catch (JsonException) { response.StatusCode = 400; if (initialize) scheduler.CloseSession(session.Id); return; }
                        // Buffer only this bounded response. A dropped HTTP connection never cancels the query.
                        using (var buffer = new BoundedStream(300 * 1024))
                        {
                            bool responded = await session.Transport.HandlePostRequestAsync(rpc, buffer, lifetime.Token).ConfigureAwait(false);
                            lifetime.Token.ThrowIfCancellationRequested();
                            if (!responded) { response.StatusCode = 202; return; }
                            byte[] bytes = buffer.ToArray(); response.ContentType = "text/event-stream";
                            response.ContentLength64 = bytes.Length;
                            await response.OutputStream.WriteAsync(bytes, 0, bytes.Length, lifetime.Token).ConfigureAwait(false);
                        }
                    }
                }
                catch (BodyTooLargeException) { try { context.Response.StatusCode = 413; } catch { } }
                catch (Exception) { try { context.Response.StatusCode = stop.IsCancellationRequested ? 503 : 400; } catch { } }
                finally
                {
                    if (ownsSlot) lock (gate)
                    {
                        session.InFlight--;
                        if (control) { session.ControlInFlight--; controlActive--; }
                        else { session.ToolsInFlight--; toolActive--; }
                    }
                    try { context.Response.Close(); } catch { }
                }
            }
        }

        private async Task Collect()
        {
            while (!stop.IsCancellationRequested)
            {
                try { await Task.Delay(100, stop.Token).ConfigureAwait(false); } catch (OperationCanceledException) { break; }
                var expired = new List<Session>();
                lock (gate)
                    foreach (Session session in sessions.Values.ToArray())
                    {
                        if (session.Run.IsCompleted) scheduler.CloseSession(session.Id);
                        if (session.InFlight == 0 && !scheduler.ContainsSession(session.Id)) { sessions.Remove(session.Id); expired.Add(session); }
                    }
                foreach (Session session in expired) await DisposeSession(session).ConfigureAwait(false);
            }
        }

        private static async Task DisposeSession(Session session)
        {
            try { await session.Transport.DisposeAsync().ConfigureAwait(false); } catch { }
            try { await session.Run.ConfigureAwait(false); } catch { }
            try { await session.Server.DisposeAsync().ConfigureAwait(false); } catch { }
        }

        private sealed class BodyTooLargeException : Exception { }
        private static async Task<string> ReadBody(HttpListenerRequest request, CancellationToken cancellation)
        {
            using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
            using (var buffer = new MemoryStream())
            {
                deadline.CancelAfter(3000);
                using (deadline.Token.Register(() => { try { request.InputStream.Close(); } catch { } }))
                {
                    byte[] block = new byte[4096];
                    while (true)
                    {
                        int count = await request.InputStream.ReadAsync(block, 0, block.Length, deadline.Token).ConfigureAwait(false);
                        if (count == 0) break;
                        if (buffer.Length + count > 32768) throw new BodyTooLargeException();
                        buffer.Write(block, 0, count);
                    }
                    return new UTF8Encoding(false, true).GetString(buffer.ToArray());
                }
            }
        }

        private static bool Envelope(JsonElement value)
        {
            if (!value.TryGetProperty("jsonrpc", out JsonElement protocol) || protocol.ValueKind != JsonValueKind.String || protocol.GetString() != "2.0" ||
                !value.TryGetProperty("method", out JsonElement method) || method.ValueKind != JsonValueKind.String || method.GetString().Length > 128) return false;
            foreach (JsonProperty field in value.EnumerateObject())
                if (field.Name != "jsonrpc" && field.Name != "id" && field.Name != "method" && field.Name != "params") return false;
            if (value.TryGetProperty("id", out JsonElement id) &&
                (id.ValueKind != JsonValueKind.String && id.ValueKind != JsonValueKind.Number || id.GetRawText().Length > 128)) return false;
            return true;
        }

        private static bool SameCredential(string actual, string expected)
        {
            if (actual == null || actual.Length != expected.Length) return false;
            int mismatch = 0; for (int n = 0; n < actual.Length; n++) mismatch |= actual[n] ^ expected[n]; return mismatch == 0;
        }
        private static bool Take(ref long window, ref int count, int maximum)
        {
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            if (now - window >= System.Diagnostics.Stopwatch.Frequency) { window = now; count = 0; }
            if (count >= maximum) return false; count++; return true;
        }

        private sealed class BoundedStream : Stream
        {
            private readonly int maximum;
            private readonly MemoryStream inner = new MemoryStream();
            public BoundedStream(int maximum) { this.maximum = maximum; }
            public byte[] ToArray() => inner.ToArray();
            public override bool CanRead => false;
            public override bool CanSeek => false;
            public override bool CanWrite => true;
            public override long Length => inner.Length;
            public override long Position { get => inner.Position; set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long length) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count)
            { if (inner.Length + count > maximum) throw new IOException("response_too_large"); inner.Write(buffer, offset, count); }
            public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken token)
            { token.ThrowIfCancellationRequested(); Write(buffer, offset, count); return Task.CompletedTask; }
            protected override void Dispose(bool disposing) { if (disposing) inner.Dispose(); base.Dispose(disposing); }
        }
    }
}
