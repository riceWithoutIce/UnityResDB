using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using RiceWithoutIce.ResDb;

// Standalone .NET fixture only. Gates never enter an installed Editor or product dispatch.
internal static class McpConcurrencyFixture
{
    private static readonly object gate = new object();
    private static readonly Dictionary<string, TaskCompletionSource<bool>> holds = new Dictionary<string, TaskCompletionSource<bool>>();
    private static readonly List<object> events = new List<object>();
    private static readonly Dictionary<string, object> knownSessions = new Dictionary<string, object>();
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static int sequence, dispatchActive, maximumDispatchActive;

    private static object Field(object value, string name) => value.GetType().GetField(name, Fields).GetValue(value);
    private static void Record(string kind, string label)
    {
        lock (gate) events.Add(new { sequence = sequence++, ticks = Stopwatch.GetTimestamp(), kind, label });
    }

    private static async Task<ResDbQueryResponse> Dispatch(ResDbQueryRequest query, CancellationToken cancellation)
    {
        string label = query.Text ?? query.Guid ?? query.Operation.ToString();
        TaskCompletionSource<bool> hold;
        lock (gate)
        {
            holds.TryGetValue(label, out hold);
            dispatchActive++;
            maximumDispatchActive = Math.Max(maximumDispatchActive, dispatchActive);
        }
        Record("enter", label);
        try
        {
            using (cancellation.Register(() => Record("cancel_observed", label)))
            {
                // Deliberately retain the real work slot until released, including after cancellation.
                if (hold != null) await hold.Task.ConfigureAwait(false);
                cancellation.ThrowIfCancellationRequested();
                return await McpToolsTests.Dispatch(query, cancellation).ConfigureAwait(false);
            }
        }
        finally
        {
            Record("exit", label);
            lock (gate) dispatchActive--;
        }
    }

    private static object Snapshot(ResDbMcpHttpServer server)
    {
        var perSession = new List<object>();
        var queued = new List<object>();
        object active = null;
        int http, tools, controls, sdkSessions, schedulerSessions;
        object scheduler = Field(server, "scheduler");
        // Match the production lock order; do not mutate dictionaries, queues or request state.
        lock (Field(server, "gate"))
        {
            http = (int)Field(server, "httpActive");
            tools = (int)Field(server, "toolActive");
            controls = (int)Field(server, "controlActive");
            var sessions = (IDictionary)Field(server, "sessions");
            sdkSessions = sessions.Count;
            foreach (DictionaryEntry entry in sessions)
            {
                knownSessions[(string)entry.Key] = entry.Value;
                perSession.Add(new { id = entry.Key, tools = Field(entry.Value, "ToolsInFlight"), controls = Field(entry.Value, "ControlInFlight") });
            }
            lock (Field(scheduler, "gate"))
            {
                schedulerSessions = ((IDictionary)Field(scheduler, "sessions")).Count;
                object running = Field(scheduler, "active");
                if (running != null) active = new { session = Field(Field(running, "Session"), "Id"), id = Field(running, "Id") };
                foreach (object session in (IEnumerable)Field(scheduler, "order"))
                    foreach (object request in (IEnumerable)Field(session, "Queue"))
                        queued.Add(new { session = Field(session, "Id"), id = Field(request, "Id") });
            }
        }
        lock (gate) return new {
            ticks = Stopwatch.GetTimestamp(), frequency = Stopwatch.Frequency,
            http, tools, controls, sdk_sessions = sdkSessions, scheduler_sessions = schedulerSessions,
            sessions = perSession, active, queued, dispatch_active = dispatchActive,
            sdk_runs = knownSessions.Select(pair => new { id = pair.Key, completed = ((Task)Field(pair.Value, "Run")).IsCompleted }).ToArray(),
            maximum_dispatch_active = maximumDispatchActive, events = events.ToArray(),
            scope = "synthetic .NET fixture; not Unity, native AI, or SQLite execution tracing"
        };
    }

    internal static async Task<int> Serve(int port)
    {
        var server = new ResDbMcpHttpServer(port, Environment.GetEnvironmentVariable("RESDB_TOOL_TEST_TOKEN"), "0.0.0", Dispatch);
        try
        {
            server.Start(); Console.WriteLine("READY"); Console.Out.Flush();
            while (true)
            {
                string line = await Task.Run(() => Console.ReadLine());
                if (line == null || line == "stop") break;
                string[] command = line.Split(new[] { ' ' }, 2);
                if (command[0] == "hold" && command.Length == 2)
                {
                    lock (gate) holds.Add(command[1], new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously));
                }
                else if (command[0] == "release" && command.Length == 2)
                {
                    lock (gate) holds[command[1]].TrySetResult(true);
                }
                else if (line != "snapshot") throw new InvalidOperationException("Unknown fixture command.");
                Console.WriteLine("CONTROL " + JsonSerializer.Serialize(Snapshot(server))); Console.Out.Flush();
            }
        }
        finally
        {
            Task stopped = server.StopAsync();
            lock (gate) foreach (var hold in holds.Values) hold.TrySetResult(true);
            await stopped;
        }
        Console.WriteLine("STOPPED"); Console.Out.Flush(); return 0;
    }
}
