#nullable disable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class ExternalQueryClientTests
    {
        private string testRoot;
        private string fixtureProjectRoot;
        private UnityResDBExternalProjectConfiguration configuration;

        [SetUp]
        public void SetUp()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            testRoot = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "external-query-client-tests",
                Guid.NewGuid().ToString("N"));
            fixtureProjectRoot = Path.Combine(testRoot, "Project");
            foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
            {
                Directory.CreateDirectory(Path.Combine(fixtureProjectRoot, directory));
            }

            configuration = UnityResDBExternalProjectConfiguration.CreateDefault(
                fixtureProjectRoot,
                Application.unityVersion,
                DateTime.UtcNow);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(testRoot))
            {
                Directory.Delete(testRoot, recursive: true);
            }
        }

        [Test]
        public void BatchContractEnforcesBoundsAndDistributesOneTotalLimit()
        {
            var batch = UnityResDBExternalQueryBatch.Create(
                UnityResDBExternalQueryOperation.Search,
                " Hero \nMaterial\nTexture",
                5,
                32,
                requireFresh: true);

            Assert.That(batch.MemberCount, Is.EqualTo(3));
            Assert.That(batch.GetMember(0), Is.EqualTo("Hero"));
            Assert.That(
                Enumerable.Range(0, batch.MemberCount)
                    .Select(batch.GetMemberLimit)
                    .ToArray(),
                Is.EqualTo(new[] { 2, 2, 1 }));
            Assert.That(batch.MaxDepth, Is.Zero);
            Assert.That(batch.RequireFresh, Is.True);

            Assert.Throws<InvalidDataException>(() => UnityResDBExternalQueryBatch.Create(
                UnityResDBExternalQueryOperation.Search,
                string.Join("\n", Enumerable.Range(0, 17).Select(index => "q" + index)),
                17,
                1,
                false));
            Assert.Throws<InvalidDataException>(() => UnityResDBExternalQueryBatch.Create(
                UnityResDBExternalQueryOperation.Search,
                "same\n same ",
                2,
                1,
                false));
            Assert.Throws<InvalidDataException>(() => UnityResDBExternalQueryBatch.Create(
                UnityResDBExternalQueryOperation.Get,
                GuidFor(10).ToUpperInvariant(),
                1,
                1,
                false));
            Assert.Throws<InvalidDataException>(() => UnityResDBExternalQueryBatch.Create(
                UnityResDBExternalQueryOperation.Dependencies,
                GuidFor(1),
                1,
                33,
                false));
            Assert.Throws<InvalidDataException>(() => UnityResDBExternalQueryBatch.Create(
                UnityResDBExternalQueryOperation.References,
                GuidFor(1) + "\n" + GuidFor(2),
                1,
                1,
                false));

            var get = UnityResDBExternalQueryBatch.Create(
                UnityResDBExternalQueryOperation.Get,
                string.Join("\n", Enumerable.Range(1, 128).Select(GuidFor)),
                1,
                99,
                false);
            Assert.That(get.MemberCount, Is.EqualTo(128));
            Assert.That(get.TotalResultLimit, Is.EqualTo(128));
            Assert.That(get.MaxDepth, Is.Zero);
        }

        [Test]
        public void WireRequestIsCanonicalBoundedAndProjectBound()
        {
            var batch = UnityResDBExternalQueryBatch.Create(
                UnityResDBExternalQueryOperation.Dependencies,
                GuidFor(1) + "\n" + GuidFor(2),
                7,
                4,
                false);
            var request = UnityResDBExternalQueryWireProtocol.CreateRequest(
                configuration,
                batch,
                "12345678-1234-4234-9234-123456789abc");
            var document = UnityResDBJson.RequireObject(
                UnityResDBJson.Parse(request.Bytes),
                "request");

            Assert.That(
                request.Bytes,
                Is.EqualTo(UnityResDBJson.Serialize(document)));
            Assert.That(request.Bytes.Length, Is.LessThan(1024 * 1024));
            Assert.That(request.PipeName, Does.EndWith(configuration.InstanceId));
            Assert.That(document["operation"], Is.EqualTo("dependencies"));
            Assert.That(document["require_fresh"], Is.False);
            Assert.That(
                ((IList<object>)document["requests"]).Count,
                Is.EqualTo(2));
            Assert.That(document["config_hash"], Is.EqualTo(configuration.ConfigurationHash));
        }

        [Test]
        public void WireFramesUseLittleEndianLengthAndRejectOversizePayloads()
        {
            var payload = Enumerable.Range(0, 300).Select(index => (byte)index).ToArray();
            using (var stream = new MemoryStream())
            {
                UnityResDBExternalQueryWireProtocol.WriteFrameAsync(
                    stream,
                    payload,
                    512,
                    CancellationToken.None).GetAwaiter().GetResult();
                var framed = stream.ToArray();
                Assert.That(framed[0], Is.EqualTo(44));
                Assert.That(framed[1], Is.EqualTo(1));
                Assert.That(framed[2], Is.Zero);
                Assert.That(framed[3], Is.Zero);
                stream.Position = 0;
                Assert.That(
                    UnityResDBExternalQueryWireProtocol.ReadFrameAsync(
                        stream,
                        512,
                        CancellationToken.None).GetAwaiter().GetResult(),
                    Is.EqualTo(payload));
            }

            Assert.Throws<InvalidDataException>(() =>
                UnityResDBExternalQueryWireProtocol.WriteFrameAsync(
                    new MemoryStream(),
                    payload,
                    128,
                    CancellationToken.None).GetAwaiter().GetResult());
        }

        [Test]
        public void NamedPipeTransportRoundTripsExactlyOneBatchFrame()
        {
            var batch = UnityResDBExternalQueryBatch.Create(
                UnityResDBExternalQueryOperation.Search,
                "Hero\nMaterial",
                4,
                1,
                false);
            var request = UnityResDBExternalQueryWireProtocol.CreateRequest(
                configuration,
                batch);
            var observedFrames = 0;
            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
            using (var server = new NamedPipeServerStream(
                request.PipeName,
                PipeDirection.InOut,
                1,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous))
            {
                var serverTask = Task.Run(async () =>
                {
                    await server.WaitForConnectionAsync(timeout.Token).ConfigureAwait(false);
                    var observedRequest = await UnityResDBExternalQueryWireProtocol.ReadFrameAsync(
                        server,
                        UnityResDBExternalQueryWireProtocol.MaximumRequestBytes,
                        timeout.Token).ConfigureAwait(false);
                    Interlocked.Increment(ref observedFrames);
                    Assert.That(observedRequest, Is.EqualTo(request.Bytes));
                    var response = CreateSuccessResponse(
                        observedRequest,
                        configuration,
                        batch,
                        graph: false);
                    await UnityResDBExternalQueryWireProtocol.WriteFrameAsync(
                        server,
                        response,
                        UnityResDBExternalQueryWireProtocol.MaximumResponseBytes,
                        timeout.Token).ConfigureAwait(false);
                }, timeout.Token);

                var transport = new UnityResDBNamedPipeQueryTransport(2000);
                var responseBytes = transport.RoundTripAsync(
                    request.PipeName,
                    request.Bytes,
                    timeout.Token).GetAwaiter().GetResult();
                serverTask.GetAwaiter().GetResult();
                var response = UnityResDBExternalQueryWireProtocol.ParseResponse(
                    responseBytes,
                    request.RequestId);
                Assert.That(response.Ok, Is.True);
                Assert.That(observedFrames, Is.EqualTo(1));
            }
        }

        [Test]
        public void RunnerReturnsBeforeBlockedTransportAndCancellationWritesReport()
        {
            var entered = new ManualResetEventSlim();
            var transport = new CallbackTransport(async (requestBytes, token) =>
            {
                entered.Set();
                await Task.Delay(Timeout.Infinite, token).ConfigureAwait(false);
                return null;
            });
            var batch = UnityResDBExternalQueryBatch.Create(
                UnityResDBExternalQueryOperation.Get,
                GuidFor(1),
                1,
                1,
                false);
            using (var cancellation = new CancellationTokenSource())
            {
                var stopwatch = Stopwatch.StartNew();
                var task = UnityResDBExternalQueryRunner.Start(
                    fixtureProjectRoot,
                    configuration,
                    batch,
                    cancellation.Token,
                    transport);
                stopwatch.Stop();

                Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(250));
                Assert.That(task.IsCompleted, Is.False);
                Assert.That(entered.Wait(TimeSpan.FromSeconds(2)), Is.True);
                cancellation.Cancel();
                Assert.That(task.Wait(TimeSpan.FromSeconds(5)), Is.True);
                var result = task.GetAwaiter().GetResult();
                Assert.That(result.Status, Is.EqualTo("cancelled"));
                Assert.That(result.ErrorCode, Is.EqualTo("cancelled"));
                Assert.That(result.MarkdownReportPath, Does.StartWith(
                    Path.Combine(fixtureProjectRoot, "Library", "ResDB")));
                Assert.That(File.Exists(result.MarkdownReportPath), Is.True);
                Assert.That(File.ReadAllText(result.MarkdownReportPath), Does.Contain("cancelled"));
                Assert.That(transport.CallCount, Is.EqualTo(1));
            }
        }

        [Test]
        public void RunnerWritesElapsedDepthAndCompleteObjectListsIntoIsolatedReport()
        {
            var sentinelPath = Path.Combine(fixtureProjectRoot, "Assets", "sentinel.txt");
            File.WriteAllText(sentinelPath, "unchanged", new UTF8Encoding(false));
            var batch = UnityResDBExternalQueryBatch.Create(
                UnityResDBExternalQueryOperation.References,
                GuidFor(1),
                5,
                4,
                false);
            var transport = new CallbackTransport((requestBytes, token) =>
                Task.FromResult(CreateSuccessResponse(
                    requestBytes,
                    configuration,
                    batch,
                    graph: true)));

            var result = UnityResDBExternalQueryRunner.Start(
                fixtureProjectRoot,
                configuration,
                batch,
                CancellationToken.None,
                transport).GetAwaiter().GetResult();

            Assert.That(result.Status, Is.EqualTo("succeeded"));
            Assert.That(result.ResultCount, Is.EqualTo(1));
            Assert.That(result.ElapsedMicroseconds, Is.GreaterThanOrEqualTo(0));
            Assert.That(result.AnalysisComplete, Is.True);
            Assert.That(result.Freshness, Is.EqualTo("fresh"));
            Assert.That(transport.CallCount, Is.EqualTo(1));
            Assert.That(File.ReadAllText(sentinelPath), Is.EqualTo("unchanged"));
            Assert.That(result.JsonReportPath, Does.StartWith(
                Path.Combine(fixtureProjectRoot, "Library", "ResDB", "reports")));

            var json = UnityResDBJson.RequireObject(
                UnityResDBJson.Parse(File.ReadAllBytes(result.JsonReportPath)),
                "report");
            Assert.That(json["schema"], Is.EqualTo("unity-resdb-query-report-v1"));
            Assert.That((long)json["elapsed_us"], Is.GreaterThanOrEqualTo(0));
            var reportResult = (IDictionary<string, object>)json["result"];
            var response = (IDictionary<string, object>)reportResult["wire"];
            var envelope = (IDictionary<string, object>)response["result"];
            var members = (IList<object>)envelope["results"];
            var member = (IDictionary<string, object>)members[0];
            var items = (IList<object>)member["items"];
            var graphItem = (IDictionary<string, object>)items[0];
            Assert.That(graphItem["depth"], Is.EqualTo(2L));
            Assert.That(graphItem["guid"], Is.EqualTo(GuidFor(2)));

            var markdown = File.ReadAllText(result.MarkdownReportPath);
            Assert.That(markdown, Does.Contain("Elapsed"));
            Assert.That(markdown, Does.Contain("Maximum depth"));
            Assert.That(markdown, Does.Contain(GuidFor(2)));
            Assert.That(markdown, Does.Contain("Assets/Materials/Hero.mat"));
            Assert.That(markdown, Does.Contain("material_shader"));
        }

        [Test]
        public void WireResponseRejectsMismatchedAndNoncanonicalDocuments()
        {
            var batch = UnityResDBExternalQueryBatch.Create(
                UnityResDBExternalQueryOperation.Get,
                GuidFor(1),
                1,
                1,
                false);
            var request = UnityResDBExternalQueryWireProtocol.CreateRequest(
                configuration,
                batch);
            var response = CreateSuccessResponse(
                request.Bytes,
                configuration,
                batch,
                graph: false);

            Assert.Throws<InvalidDataException>(() =>
                UnityResDBExternalQueryWireProtocol.ParseResponse(
                    response,
                    Guid.NewGuid().ToString("D")));
            Assert.Throws<InvalidDataException>(() =>
                UnityResDBExternalQueryWireProtocol.ParseResponse(
                    response.Concat(new byte[] { (byte)'\n' }).ToArray(),
                    request.RequestId));
        }

        private static byte[] CreateSuccessResponse(
            byte[] requestBytes,
            UnityResDBExternalProjectConfiguration configuration,
            UnityResDBExternalQueryBatch batch,
            bool graph)
        {
            var request = UnityResDBJson.RequireObject(
                UnityResDBJson.Parse(requestBytes),
                "request");
            var results = new List<object>();
            for (var index = 0; index < batch.MemberCount; index++)
            {
                var items = new List<object>();
                if (index == 0)
                {
                    items.Add(graph ? CreateGraphItem() : CreateAsset(GuidFor(2)));
                }

                results.Add(UnityResDBJson.Object(
                    UnityResDBJson.Member("error", null),
                    UnityResDBJson.Member("items", items),
                    UnityResDBJson.Member("next_cursor", null),
                    UnityResDBJson.Member("request_index", index),
                    UnityResDBJson.Member("truncated", false)));
            }

            var envelope = UnityResDBJson.Object(
                UnityResDBJson.Member("analysis_complete", true),
                UnityResDBJson.Member("candidate_status", "valid_complete"),
                UnityResDBJson.Member("config_hash", configuration.ConfigurationHash),
                UnityResDBJson.Member("freshness", "fresh"),
                UnityResDBJson.Member("freshness_reasons", new List<object>()),
                UnityResDBJson.Member("generation", "12345678-1234-4234-9234-123456789abc"),
                UnityResDBJson.Member("instance_id", configuration.InstanceId),
                UnityResDBJson.Member("project_id", configuration.ProjectId),
                UnityResDBJson.Member("query_schema_version", 1),
                UnityResDBJson.Member("results", results));
            return UnityResDBJson.Serialize(UnityResDBJson.Object(
                UnityResDBJson.Member("error", null),
                UnityResDBJson.Member("ok", true),
                UnityResDBJson.Member("request_id", request["request_id"]),
                UnityResDBJson.Member("result", envelope),
                UnityResDBJson.Member(
                    "schema",
                    UnityResDBExternalQueryWireProtocol.ResponseSchema)));
        }

        private static IDictionary<string, object> CreateGraphItem()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("asset", CreateAsset(GuidFor(2))),
                UnityResDBJson.Member("depth", 2),
                UnityResDBJson.Member("guid", GuidFor(2)),
                UnityResDBJson.Member(
                    "relation_types",
                    UnityResDBJson.Array(new[] { "material_shader", "serialized_reference" })),
                UnityResDBJson.Member("target_state", "indexed"));
        }

        private static IDictionary<string, object> CreateAsset(string guid)
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("completeness", "complete"),
                UnityResDBJson.Member("freshness", "current"),
                UnityResDBJson.Member("guid", guid),
                UnityResDBJson.Member("last_failure_code", null),
                UnityResDBJson.Member("node_kind", "structured"),
                UnityResDBJson.Member("outgoing_coverage", "analyzed"),
                UnityResDBJson.Member("path", "Assets/Materials/Hero.mat"),
                UnityResDBJson.Member("resource_class", "material"),
                UnityResDBJson.Member("validity", "valid"));
        }

        private static string GuidFor(int value)
        {
            return value.ToString("x32", CultureInfo.InvariantCulture);
        }

        private sealed class CallbackTransport : IUnityResDBExternalQueryTransport
        {
            private readonly Func<byte[], CancellationToken, Task<byte[]>> callback;
            private int callCount;

            public CallbackTransport(Func<byte[], CancellationToken, Task<byte[]>> callback)
            {
                this.callback = callback;
            }

            public int CallCount => Volatile.Read(ref callCount);

            public Task<byte[]> RoundTripAsync(
                string pipeName,
                byte[] requestBytes,
                CancellationToken cancellationToken)
            {
                Assert.That(pipeName, Does.StartWith("unity-resdb-v1-"));
                Interlocked.Increment(ref callCount);
                return callback(requestBytes, cancellationToken);
            }
        }
    }
}
