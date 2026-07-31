using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Pipes;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Rice.UnityResDB.QueryTransport;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar.Tests;

internal static partial class Program
{
    private static void CallToolsThroughTwoExternalMcpBridges()
    {
        using var project = ExternalBridgeFixtureProject.Create();
        using var broker = new FakeExternalQueryBroker(project.Identity, listenerCount: 2);
        var before = CaptureFileHashes(project.ResDbRoot);
        var sidecarExecutable = GetSidecarExecutablePath();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var firstErrors = new ConcurrentQueue<string>();
        var secondErrors = new ConcurrentQueue<string>();

        StdioClientTransport CreateTransport(string name, ConcurrentQueue<string> errors) =>
            new(new StdioClientTransportOptions
            {
                Name = name,
                Command = sidecarExecutable,
                Arguments =
                [
                    "mcp-bridge",
                    "--project-root",
                    project.Root
                ],
                WorkingDirectory = Path.GetDirectoryName(sidecarExecutable),
                ShutdownTimeout = TimeSpan.FromSeconds(5),
                StandardErrorLines = errors.Enqueue
            });

        var first = McpClient.CreateAsync(
                CreateTransport("unity-resdb-external-bridge-a", firstErrors),
                cancellationToken: timeout.Token)
            .GetAwaiter()
            .GetResult();
        try
        {
            var second = McpClient.CreateAsync(
                    CreateTransport("unity-resdb-external-bridge-b", secondErrors),
                    cancellationToken: timeout.Token)
                .GetAwaiter()
                .GetResult();
            try
            {
                var expectedTools = new[]
                {
                    "res_dependencies",
                    "res_get",
                    "res_references",
                    "res_search",
                    "resdb_status"
                };
                var firstTools = first.ListToolsAsync(cancellationToken: timeout.Token)
                    .GetAwaiter()
                    .GetResult();
                var secondTools = second.ListToolsAsync(cancellationToken: timeout.Token)
                    .GetAwaiter()
                    .GetResult();
                AssertEx.SequenceEqual(
                    expectedTools,
                    firstTools.Select(tool => tool.Name).OrderBy(name => name, StringComparer.Ordinal));
                AssertEx.SequenceEqual(
                    expectedTools,
                    secondTools.Select(tool => tool.Name).OrderBy(name => name, StringComparer.Ordinal));
                AssertEx.True(firstTools.Concat(secondTools).All(tool =>
                    tool.ProtocolTool.Annotations?.ReadOnlyHint == true &&
                    tool.ProtocolTool.Annotations?.DestructiveHint == false &&
                    tool.ProtocolTool.Annotations?.IdempotentHint == true &&
                    tool.ProtocolTool.Annotations?.OpenWorldHint == false));

                JsonDocument ParseSuccess(
                    CallToolResult result,
                    string tool,
                    ConcurrentQueue<string> errors)
                {
                    var text = string.Join(
                        " | ",
                        result.Content.OfType<TextContentBlock>().Select(item => item.Text));
                    if (result.IsError == true)
                    {
                        throw new InvalidOperationException(
                            "External MCP " + tool + " call failed. Content: " + text +
                            ". stderr: " + string.Join(" | ", errors));
                    }

                    AssertEx.False(text.Contains(project.Root, StringComparison.OrdinalIgnoreCase));
                    return JsonDocument.Parse(text);
                }

                JsonDocument Call(
                    bool useSecond,
                    string tool,
                    IReadOnlyDictionary<string, object?> arguments)
                {
                    var client = useSecond ? second : first;
                    var errors = useSecond ? secondErrors : firstErrors;
                    var result = client.CallToolAsync(
                            tool,
                            arguments,
                            cancellationToken: timeout.Token)
                        .GetAwaiter()
                        .GetResult();
                    return ParseSuccess(result, tool, errors);
                }

                var firstStatusTask = Task.Run(() => first.CallToolAsync(
                        "resdb_status",
                        new Dictionary<string, object?>(),
                        cancellationToken: timeout.Token)
                    .GetAwaiter()
                    .GetResult());
                var secondStatusTask = Task.Run(() => second.CallToolAsync(
                        "resdb_status",
                        new Dictionary<string, object?>(),
                        cancellationToken: timeout.Token)
                    .GetAwaiter()
                    .GetResult());
                Task.WaitAll(firstStatusTask, secondStatusTask);
                using (var firstStatus = ParseSuccess(
                           firstStatusTask.Result,
                           "resdb_status",
                           firstErrors))
                using (var secondStatus = ParseSuccess(
                           secondStatusTask.Result,
                           "resdb_status",
                           secondErrors))
                {
                    AssertEx.Equal("status", firstStatus.RootElement.GetProperty("operation").GetString());
                    AssertEx.Equal(
                        firstStatus.RootElement.GetProperty("broker_id").GetString(),
                        secondStatus.RootElement.GetProperty("broker_id").GetString());
                }

                using (var search = Call(
                           useSecond: false,
                           "res_search",
                           new Dictionary<string, object?>
                           {
                               ["requests"] = new object[]
                               {
                                   new Dictionary<string, object?>
                                   {
                                       ["query"] = "Hero",
                                       ["limit"] = 2
                                   }
                               }
                           }))
                {
                    AssertBridgeOperation(search, "search", 1);
                }

                using (var get = Call(
                           useSecond: true,
                           "res_get",
                           new Dictionary<string, object?>
                           {
                               ["requests"] = new object[]
                               {
                                   new Dictionary<string, object?> { ["guid"] = new string('1', 32) }
                               }
                           }))
                {
                    AssertBridgeOperation(get, "get", 1);
                }

                using (var dependencies = Call(
                           useSecond: false,
                           "res_dependencies",
                           GraphArguments(new string('2', 32))))
                {
                    AssertBridgeOperation(dependencies, "dependencies", 1);
                }

                using (var references = Call(
                           useSecond: true,
                           "res_references",
                           GraphArguments(new string('3', 32))))
                {
                    AssertBridgeOperation(references, "references", 1);
                }
            }
            finally
            {
                second.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
        }
        finally
        {
            first.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }

        broker.WaitForIdle(TimeSpan.FromSeconds(5));
        AssertEx.Equal(2, broker.AcceptedClients);
        AssertEx.Equal(2, broker.MaximumActiveClients);
        AssertEx.SequenceEqual(
            new[] { "dependencies", "get", "references", "search", "status" },
            broker.Operations.Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal));
        AssertEx.SequenceEqual(before, CaptureFileHashes(project.ResDbRoot));
        AssertEx.False(Directory.Exists(Path.Combine(project.ResDbRoot, "index")));
        AssertEx.False(Directory.Exists(Path.Combine(project.ResDbRoot, "state")));
        AssertEx.False(Directory.Exists(Path.Combine(project.ResDbRoot, "export")));
    }

    private static IReadOnlyDictionary<string, object?> GraphArguments(string guid)
    {
        return new Dictionary<string, object?>
        {
            ["requests"] = new object[]
            {
                new Dictionary<string, object?>
                {
                    ["guid"] = guid,
                    ["max_depth"] = 1,
                    ["limit"] = 2
                }
            }
        };
    }

    private static void AssertBridgeOperation(
        JsonDocument response,
        string operation,
        int requestCount)
    {
        AssertEx.Equal(operation, response.RootElement.GetProperty("operation").GetString());
        AssertEx.Equal(requestCount, response.RootElement.GetProperty("request_count").GetInt32());
    }
}

internal sealed class ExternalBridgeFixtureProject : IDisposable
{
    private ExternalBridgeFixtureProject(
        string root,
        string resDbRoot,
        ExternalQueryWireIdentity identity)
    {
        Root = root;
        ResDbRoot = resDbRoot;
        Identity = identity;
    }

    public string Root { get; }

    public string ResDbRoot { get; }

    public ExternalQueryWireIdentity Identity { get; }

    public static ExternalBridgeFixtureProject Create()
    {
        var root = Path.Combine(
            Path.GetTempPath(),
            "unity-resdb-sidecar-tests",
            "external-bridge-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "Assets"));
        Directory.CreateDirectory(Path.Combine(root, "Packages"));
        Directory.CreateDirectory(Path.Combine(root, "ProjectSettings"));
        var configuration = UnityResDBExternalProjectConfiguration.CreateDefault(
            root,
            "2022.3.47f1",
            new DateTime(2026, 7, 27, 0, 0, 0, DateTimeKind.Utc));
        var resDbRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(root);
        var configurationPath = Path.Combine(
            resDbRoot,
            "control",
            "external-v1",
            "project.json");
        Directory.CreateDirectory(Path.GetDirectoryName(configurationPath)!);
        File.WriteAllBytes(configurationPath, configuration.ToCanonicalBytes());
        return new ExternalBridgeFixtureProject(
            root,
            resDbRoot,
            new ExternalQueryWireIdentity(
                configuration.ProjectId,
                configuration.InstanceId,
                configuration.ConfigurationHash).Validate());
    }

    public void Dispose()
    {
        var deadline = Stopwatch.StartNew();
        while (Directory.Exists(Root))
        {
            try
            {
                Directory.Delete(Root, recursive: true);
                return;
            }
            catch (Exception error) when (
                error is IOException or UnauthorizedAccessException &&
                deadline.Elapsed < TimeSpan.FromSeconds(5))
            {
                Thread.Sleep(50);
            }
        }
    }
}

internal sealed class FakeExternalQueryBroker : IDisposable
{
    private readonly ExternalQueryWireIdentity identity;
    private readonly string brokerId = Guid.NewGuid().ToString("D");
    private readonly int listenerCount;
    private readonly CancellationTokenSource stopping = new();
    private readonly Task[] listeners;
    private readonly ConcurrentQueue<string> operations = new();
    private int acceptedClients;
    private int activeClients;
    private int maximumActiveClients;

    public FakeExternalQueryBroker(ExternalQueryWireIdentity identity, int listenerCount)
    {
        this.identity = identity.Validate();
        this.listenerCount = listenerCount;
        PipeName = ExternalQueryWireProtocol.GetPipeName(identity.InstanceId);
        listeners = Enumerable.Range(0, listenerCount)
            .Select(_ => Task.Run(AcceptLoopAsync))
            .ToArray();
    }

    public string PipeName { get; }

    public int AcceptedClients => Volatile.Read(ref acceptedClients);

    public int MaximumActiveClients => Volatile.Read(ref maximumActiveClients);

    public IReadOnlyList<string> Operations => operations.ToArray();

    public void WaitForIdle(TimeSpan timeout)
    {
        var timer = Stopwatch.StartNew();
        while (Volatile.Read(ref activeClients) != 0)
        {
            if (timer.Elapsed >= timeout)
            {
                throw new TimeoutException("External bridge clients did not disconnect from the broker.");
            }

            Thread.Sleep(10);
        }
    }

    public void Dispose()
    {
        stopping.Cancel();
        try
        {
            Task.WhenAll(listeners).GetAwaiter().GetResult();
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
        }
        finally
        {
            stopping.Dispose();
        }
    }

    private async Task AcceptLoopAsync()
    {
        while (!stopping.IsCancellationRequested)
        {
            await using var pipe = new NamedPipeServerStream(
                PipeName,
                PipeDirection.InOut,
                listenerCount,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly,
                4096,
                4096);
            try
            {
                await pipe.WaitForConnectionAsync(stopping.Token).ConfigureAwait(false);
                Interlocked.Increment(ref acceptedClients);
                var active = Interlocked.Increment(ref activeClients);
                UpdateMaximum(ref maximumActiveClients, active);
                try
                {
                    await ServeClientAsync(pipe).ConfigureAwait(false);
                }
                finally
                {
                    Interlocked.Decrement(ref activeClients);
                }
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested)
            {
                return;
            }
            catch (IOException) when (!stopping.IsCancellationRequested)
            {
            }
        }
    }

    private async Task ServeClientAsync(NamedPipeServerStream pipe)
    {
        while (pipe.IsConnected && !stopping.IsCancellationRequested)
        {
            var bytes = await ExternalQueryWireProtocol.ReadFrameAsync(
                pipe,
                ExternalQueryWireProtocol.MaximumRequestBytes,
                stopping.Token).ConfigureAwait(false);
            if (bytes == null)
            {
                return;
            }

            var request = ExternalQueryWireProtocol.ParseRequest(bytes);
            if (request.Identity != identity)
            {
                throw new InvalidDataException("External bridge sent a foreign project identity.");
            }

            operations.Enqueue(request.Operation);
            var result = ExternalQueryWireProtocol.SerializeToElement(new
            {
                broker_id = brokerId,
                operation = request.Operation,
                request_count = request.Requests.GetArrayLength(),
                require_fresh = request.RequireFresh
            });
            var response = ExternalQueryWireProtocol.SerializeResponse(
                ExternalQueryWireProtocol.Success(request.RequestId, result));
            await ExternalQueryWireProtocol.WriteFrameAsync(
                pipe,
                response,
                ExternalQueryWireProtocol.MaximumResponseBytes,
                stopping.Token).ConfigureAwait(false);
        }
    }

    private static void UpdateMaximum(ref int target, int value)
    {
        while (true)
        {
            var current = Volatile.Read(ref target);
            if (value <= current || Interlocked.CompareExchange(ref target, value, current) == current)
            {
                return;
            }
        }
    }
}
