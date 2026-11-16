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
        public void BasePageAdapterAcceptsByteOrderedUnicodeAndRejectsStaleOrMismatchedPages()
        {
            var page = CreateBasePage("search_base", "Assets/", null, null, 2,
                BasePageItem("Assets/\ue000.mat", GuidFor(1), null),
                BasePageItem("Assets/\U00010000.mat", GuidFor(2), null));
            var bytes = BasePageBytes(page);
            ValidateBasePage(bytes, "search_base", "Assets/", null, null, 2);
            Assert.Throws<InvalidDataException>(() => ValidateBasePage(bytes,
                "search_base", "Different", null, null, 2));
            Assert.Throws<InvalidDataException>(() => ValidateBasePage(bytes,
                "search_base", "Assets/", null, null, 2, "12345678-1234-4234-9234-123456789abd"));
            var items = (IList<object>)page["items"];
            page["items"] = new List<object> { items[1], items[0] };
            Assert.Throws<InvalidDataException>(() => ValidateBasePage(BasePageBytes(page),
                "search_base", "Assets/", null, null, 2));
            page["items"] = items; page["returned_count"] = 1;
            Assert.Throws<InvalidDataException>(() => ValidateBasePage(BasePageBytes(page),
                "search_base", "Assets/", null, null, 2));
        }

        [Test]
        public void BaseReversePageKeepsExternalTargetAndFactOrdinalWithoutDeduplication()
        {
            var target = GuidFor(9);
            var first = BasePageFact(GuidFor(1), target, 7, "9007199254740993");
            var second = BasePageFact(GuidFor(1), target, 8, "9223372036854775807");
            var page = CreateBasePage("base_references", null, null, target, 2,
                BasePageItem("Assets/Hero.mat", GuidFor(1), first),
                BasePageItem("Assets/Hero.mat", GuidFor(1), second));
            ValidateBasePage(BasePageBytes(page), "base_references", null, null, target, 2);
            second["target_guid"] = GuidFor(8);
            Assert.Throws<InvalidDataException>(() => ValidateBasePage(BasePageBytes(page),
                "base_references", null, null, target, 2));
            second["target_guid"] = target; second["target_file_id"] = 42;
            Assert.Throws<InvalidDataException>(() => ValidateBasePage(BasePageBytes(page),
                "base_references", null, null, target, 2));
        }

        [Test]
        public void BasePageAdapterRejectsWrongVersionAndInvalidClientArguments()
        {
            var page = CreateBasePage("search_base", "Hero", null, null, 1,
                BasePageItem("Assets/Hero.mat", GuidFor(1), null));
            var root = UnityResDBJson.RequireObject(UnityResDBJson.Parse(BasePageBytes(page)), "Base");
            root["schema"] = "resdb-query-ipc-response-v2";
            Assert.Throws<InvalidDataException>(() => ValidateBasePage(UnityResDBJson.Serialize(root),
                "search_base", "Hero", null, null, 1));
            foreach (var query in new[] { "", " ", "x\0", "\ud800", new string('x', 513) })
                Assert.Throws<InvalidDataException>(() => UnityResDBFormalBaseQueryRunner.RequirePageArguments(
                    "search_base", query, null, null, 1, null));
            Assert.Throws<InvalidDataException>(() => UnityResDBFormalBaseQueryRunner.RequirePageArguments(
                "base_references", null, null, GuidFor(1), 201, null));
            Assert.Throws<InvalidDataException>(() => UnityResDBFormalBaseQueryRunner.RequirePageArguments(
                "search_base", "Hero", "Texture", null, 1, null));
        }

        [Test]
        public void ObservedBasePageKeepsOriginalPayloadAndRejectsInvalidFreshnessProofs()
        {
            const string id = "12345678-1234-4234-9234-123456789abc";
            var page = CreateBasePage("search_base", "Assets/", null, null, 1,
                BasePageItem("Assets/Hero.mat", GuidFor(1), null));
            var proof = UnityResDBJson.Object(
                UnityResDBJson.Member("schema", "resdb-formal-base-freshness-v1"),
                UnityResDBJson.Member("basis", "unity_import_callbacks"),
                UnityResDBJson.Member("state", "fresh"), UnityResDBJson.Member("reason", "caught_up"),
                UnityResDBJson.Member("project_id", id), UnityResDBJson.Member("instance_id", new string('1', 64)),
                UnityResDBJson.Member("config_hash", new string('2', 64)),
                UnityResDBJson.Member("selected_generation", page["generation"]),
                UnityResDBJson.Member("producer_session_id", id), UnityResDBJson.Member("producer_epoch", id),
                UnityResDBJson.Member("queue_epoch", id), UnityResDBJson.Member("observed_watermark", 0),
                UnityResDBJson.Member("applied_watermark", 0), UnityResDBJson.Member("applied_generation", page["generation"]),
                UnityResDBJson.Member("applied_receipt_sha256", new string('a', 64)));
            var wrapper = UnityResDBJson.Object(UnityResDBJson.Member("schema", "resdb-resource-base-observed-v1"),
                UnityResDBJson.Member("data", page), UnityResDBJson.Member("freshness", proof));
            var envelope = UnityResDBJson.Object(UnityResDBJson.Member("schema", "resdb-query-ipc-response-v4"),
                UnityResDBJson.Member("request_id", id), UnityResDBJson.Member("ok", true),
                UnityResDBJson.Member("error", null), UnityResDBJson.Member("result", wrapper));
            Action<bool> validate = requireFresh => UnityResDBFormalBaseQueryRunner.ValidateObservedPageResponse(
                UnityResDBJson.Serialize(envelope), id, "search_base", id, new string('1', 64), new string('2', 64),
                "Assets/", null, null, 1, requireFresh: requireFresh);
            validate(true);
            proof["observed_watermark"] = 1;
            Assert.Throws<InvalidDataException>(() => validate(false));
            proof["state"] = "pending"; proof["reason"] = "changes_pending";
            validate(false);
            Assert.Throws<InvalidDataException>(() => validate(true));
            proof["applied_generation"] = "12345678-1234-4234-9234-123456789abd";
            Assert.Throws<InvalidDataException>(() => validate(false));
            proof["applied_generation"] = page["generation"];
            proof["extra"] = true;
            Assert.Throws<InvalidDataException>(() => validate(false));
            proof.Remove("extra");
            envelope["schema"] = "resdb-query-ipc-response-v3";
            Assert.Throws<InvalidDataException>(() => validate(false));
            envelope["schema"] = "resdb-query-ipc-response-v4";
            proof["state"] = "not_observed"; proof["reason"] = "not_observed";
            foreach (var field in new[] { "producer_session_id", "producer_epoch", "queue_epoch", "observed_watermark",
                "applied_watermark", "applied_generation", "applied_receipt_sha256" }) proof[field] = null;
            validate(false);
            Assert.Throws<InvalidDataException>(() => validate(true));
            proof["observed_watermark"] = 0;
            Assert.Throws<InvalidDataException>(() => validate(false));
        }

        private static void ValidateBasePage(byte[] bytes, string operation, string query,
            string resourceType, string guid, int limit, string generation = null)
        {
            UnityResDBFormalBaseQueryRunner.ValidatePageResponse(bytes,
                "12345678-1234-4234-9234-123456789abc", operation,
                "12345678-1234-4234-9234-123456789abc", new string('1', 64), new string('2', 64),
                query, resourceType, guid, limit, generation);
        }

        private static byte[] BasePageBytes(IDictionary<string, object> page)
        {
            return UnityResDBJson.Serialize(UnityResDBJson.Object(
                UnityResDBJson.Member("schema", "resdb-query-ipc-response-v3"),
                UnityResDBJson.Member("request_id", "12345678-1234-4234-9234-123456789abc"),
                UnityResDBJson.Member("ok", true), UnityResDBJson.Member("error", null),
                UnityResDBJson.Member("result", page)));
        }

        private static IDictionary<string, object> CreateBasePage(string operation, string query,
            string resourceType, string guid, int limit, params object[] items)
        {
            var coverage = UnityResDBJson.Object(
                UnityResDBJson.Member("resource_types", new object[] { "Material", "Animation" }),
                UnityResDBJson.Member("roots", new object[] { "Assets" }), UnityResDBJson.Member("exclusions", new object[0]),
                UnityResDBJson.Member("roots_hash", new string('a', 64)), UnityResDBJson.Member("exclusions_hash", new string('b', 64)),
                UnityResDBJson.Member("expected_hash", new string('c', 64)), UnityResDBJson.Member("expected_count", 2),
                UnityResDBJson.Member("complete_count", 2), UnityResDBJson.Member("excluded_other_type_count", 0),
                UnityResDBJson.Member("watermark_state", "not_observed"));
            return UnityResDBJson.Object(
                UnityResDBJson.Member("schema", "resdb-resource-base-page-v1"), UnityResDBJson.Member("operation", operation),
                UnityResDBJson.Member("mode", "BaseOnly"), UnityResDBJson.Member("publication_state", "published"),
                UnityResDBJson.Member("generation", "12345678-1234-4234-9234-123456789abc"),
                UnityResDBJson.Member("project_id", "12345678-1234-4234-9234-123456789abc"),
                UnityResDBJson.Member("instance_id", new string('1', 64)), UnityResDBJson.Member("config_hash", new string('2', 64)),
                UnityResDBJson.Member("coverage", coverage), UnityResDBJson.Member("view", "stored_base_facts"),
                UnityResDBJson.Member("query", query), UnityResDBJson.Member("resource_type", resourceType),
                UnityResDBJson.Member("guid", guid), UnityResDBJson.Member("limit", limit),
                UnityResDBJson.Member("items", items), UnityResDBJson.Member("returned_count", items.Length),
                UnityResDBJson.Member("has_more", false), UnityResDBJson.Member("next_cursor", null),
                UnityResDBJson.Member("target_in_base", operation == "search_base" ? null : (object)false),
                UnityResDBJson.Member("watermark_state", "not_observed"));
        }

        private static IDictionary<string, object> BasePageItem(string path, string guid, object fact)
        {
            var identity = UnityResDBJson.Object(
                UnityResDBJson.Member("resource_guid", guid), UnityResDBJson.Member("logical_path", path),
                UnityResDBJson.Member("source_hash", new string('a', 64)),
                UnityResDBJson.Member("build_epoch", "12345678-1234-4234-9234-123456789abc"),
                UnityResDBJson.Member("strategy_version", "material-base-v1"),
                UnityResDBJson.Member("base_schema_version", "resdb-base-facts-v1"),
                UnityResDBJson.Member("enrichment_schema_version", "resdb-enrichment-facts-v1"),
                UnityResDBJson.Member("resource_type", "Material"));
            return UnityResDBJson.Object(UnityResDBJson.Member("identity", identity), UnityResDBJson.Member("fact", fact));
        }

        private static IDictionary<string, object> BasePageFact(string source, string target, int ordinal, object fileId)
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("resource_guid", source), UnityResDBJson.Member("ordinal", ordinal),
                UnityResDBJson.Member("target_guid", target), UnityResDBJson.Member("relation", "SerializedReference"),
                UnityResDBJson.Member("target_state", "unresolved"), UnityResDBJson.Member("source_path", "Assets/Hero.mat"),
                UnityResDBJson.Member("provider", "unity_yaml_v1"), UnityResDBJson.Member("source_document", null),
                UnityResDBJson.Member("field_path", "Material.m_Shader"), UnityResDBJson.Member("source_line", "1"),
                UnityResDBJson.Member("source_column", "2"), UnityResDBJson.Member("target_file_id", fileId),
                UnityResDBJson.Member("serialized_type", 3));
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

        [Test]
        public void ActualResponseReaderKeepsV1AndValidatesScopedV2Completeness()
        {
            foreach (var operation in new[]
            {
                UnityResDBExternalQueryOperation.Search,
                UnityResDBExternalQueryOperation.Get,
                UnityResDBExternalQueryOperation.Dependencies,
                UnityResDBExternalQueryOperation.References
            })
            {
                var graph = UnityResDBExternalQueryOperations.IsGraph(operation);
                var input = operation == UnityResDBExternalQueryOperation.Search
                    ? "Hero" : GuidFor(1);
                var batch = UnityResDBExternalQueryBatch.Create(
                    operation, input, 1, graph ? 2 : 1, false);
                var request = UnityResDBExternalQueryWireProtocol.CreateRequest(
                    configuration, batch);
                var legacy = ReadEnvelope(CreateSuccessResponse(
                    request.Bytes, configuration, batch, graph), request.RequestId, batch);
                Assert.That(legacy.QuerySchemaVersion, Is.EqualTo(1));
                Assert.That(legacy.CoveragePolicy, Is.Null);
                Assert.That(legacy.AnalysisComplete, Is.True);
                Assert.That(legacy.Results[0].AnalysisComplete, Is.Null);

                var affected = graph;
                var scopedBytes = CreateSuccessResponse(
                    request.Bytes, configuration, batch, graph,
                    querySchemaVersion: 2, analysisComplete: false,
                    memberAnalysisComplete: !affected);
                var scoped = ReadEnvelope(scopedBytes, request.RequestId, batch);
                Assert.That(scoped.QuerySchemaVersion, Is.EqualTo(2));
                Assert.That(scoped.CoveragePolicy, Is.EqualTo("full_rebuild_coverage_v1"));
                Assert.That(scoped.CandidateStatus, Is.EqualTo("valid_complete"));
                Assert.That(scoped.AnalysisComplete, Is.False);
                Assert.That(scoped.Results[0].AnalysisComplete, Is.EqualTo(!affected));
                if (affected)
                {
                    Assert.That(scoped.Results[0].IncompleteReasons,
                        Is.EqualTo(new[] { "large_yaml_policy_disabled" }));
                }
                else
                {
                    Assert.That(scoped.Results[0].IncompleteReasons, Is.Empty);
                }

                if (graph)
                {
                    var unaffected = ReadEnvelope(CreateSuccessResponse(
                        request.Bytes, configuration, batch, graph,
                        querySchemaVersion: 2, analysisComplete: false,
                        memberAnalysisComplete: true), request.RequestId, batch);
                    Assert.That(unaffected.Results[0].AnalysisComplete, Is.True);
                    Assert.That(unaffected.Results[0].IncompleteReasons, Is.Empty);
                }
            }

            var searchBatch = UnityResDBExternalQueryBatch.Create(
                UnityResDBExternalQueryOperation.Search, "Hero", 1, 1, false);
            var searchRequest = UnityResDBExternalQueryWireProtocol.CreateRequest(
                configuration, searchBatch);
            var valid = CreateSuccessResponse(
                searchRequest.Bytes, configuration, searchBatch, false,
                querySchemaVersion: 2, analysisComplete: false);
            var document = UnityResDBJson.RequireObject(UnityResDBJson.Parse(valid), "response");
            var result = (IDictionary<string, object>)document["result"];
            result["coverage_policy"] = "unknown_policy";
            Assert.Throws<InvalidDataException>(() => ReadEnvelope(
                UnityResDBJson.Serialize(document), searchRequest.RequestId, searchBatch));
            result["coverage_policy"] = "full_rebuild_coverage_v1";
            result["query_schema_version"] = 1;
            Assert.Throws<InvalidDataException>(() => ReadEnvelope(
                UnityResDBJson.Serialize(document), searchRequest.RequestId, searchBatch));
            result["query_schema_version"] = 2;
            var member = (IDictionary<string, object>)((IList<object>)result["results"])[0];
            member["incomplete_reasons"] = UnityResDBJson.Array(
                new[] { "large_yaml_policy_disabled" });
            Assert.Throws<InvalidDataException>(() => ReadEnvelope(
                UnityResDBJson.Serialize(document), searchRequest.RequestId, searchBatch));
        }

        private UnityResDBExternalQueryEnvelope ReadEnvelope(
            byte[] responseBytes,
            string requestId,
            UnityResDBExternalQueryBatch batch)
        {
            var response = UnityResDBExternalQueryWireProtocol.ParseResponse(
                responseBytes, requestId);
            return UnityResDBExternalQueryEnvelopeParser.Parse(
                response.Result, configuration, batch);
        }

        private static byte[] CreateSuccessResponse(
            byte[] requestBytes,
            UnityResDBExternalProjectConfiguration configuration,
            UnityResDBExternalQueryBatch batch,
            bool graph,
            int querySchemaVersion = 1,
            bool analysisComplete = true,
            bool memberAnalysisComplete = true)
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

                var member = UnityResDBJson.Object(
                    UnityResDBJson.Member("error", null),
                    UnityResDBJson.Member("items", items),
                    UnityResDBJson.Member("next_cursor", null),
                    UnityResDBJson.Member("request_index", index),
                    UnityResDBJson.Member("truncated", false));
                if (querySchemaVersion == 2)
                {
                    member["analysis_complete"] = memberAnalysisComplete;
                    member["incomplete_reasons"] = memberAnalysisComplete
                        ? UnityResDBJson.Array(new string[0])
                        : UnityResDBJson.Array(new[] { "large_yaml_policy_disabled" });
                }
                results.Add(member);
            }

            var envelope = UnityResDBJson.Object(
                UnityResDBJson.Member("analysis_complete", analysisComplete),
                UnityResDBJson.Member("candidate_status", "valid_complete"),
                UnityResDBJson.Member("config_hash", configuration.ConfigurationHash),
                UnityResDBJson.Member("freshness", "fresh"),
                UnityResDBJson.Member("freshness_reasons", new List<object>()),
                UnityResDBJson.Member("generation", "12345678-1234-4234-9234-123456789abc"),
                UnityResDBJson.Member("instance_id", configuration.InstanceId),
                UnityResDBJson.Member("project_id", configuration.ProjectId),
                UnityResDBJson.Member("query_schema_version", querySchemaVersion),
                UnityResDBJson.Member("results", results));
            if (querySchemaVersion == 2)
            {
                envelope["coverage_policy"] = "full_rebuild_coverage_v1";
            }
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
