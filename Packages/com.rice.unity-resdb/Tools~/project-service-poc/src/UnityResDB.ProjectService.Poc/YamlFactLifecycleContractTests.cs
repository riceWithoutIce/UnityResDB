#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Buffers;
using System.Text;
using System.Text.Json;
using Aggregator = Rice.UnityResDB.FactAggregator;
using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class YamlFactLifecycleContractTests
{
    public const int ExpectedPrimaryCount = 16;
    private const string SourceGuid = "81000000000000000000000000000001";
    private const string TargetGuid = "81000000000000000000000000000002";
    private const string LogicalPath = "Assets/雪\".asset";
    private const string Header = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1 &1\nGameObject:\n";
    private static readonly Provider.FactBatchLimits ProviderLimits = new(2, 1_000_000);
    private static readonly Aggregator.FactBatchLimits AggregatorLimits = new(2, 1_000_000);

    public static int Run(ProjectServicePaths paths)
    {
        object? allocationEvidence = null;
        object? serializationEvidence = null;
        var cases = new (string Name, Action Test)[]
        {
            ("yaml_buffers_bounded_reuse_and_clear", () => allocationEvidence = BufferReuse()),
            ("yaml_buffers_exclusive_overlapping_parses", BufferExclusive),
            ("yaml_buffers_release_parse_io_and_cancel", BufferFailures),
            ("yaml_buffers_disposal_and_partial_rent", BufferDisposal),
            ("yaml_diagnostics_opt_in_complete_summary", Diagnostics),
            ("yaml_disabled_diagnostics_preserve_validation", DisabledValidation),
            ("yaml_provider_golden_escape_unicode_evidence", ProviderGolden),
            ("yaml_provider_exact_count_byte_and_oversized_bounds", ProviderBounds),
            ("yaml_provider_immutable_handoff", ProviderImmutable),
            ("yaml_provider_independent_declaration_and_lifecycle_rejection", ProviderIndependent),
            ("yaml_aggregator_immutable_exact_codec_and_limits", AggregatorImmutable),
            ("yaml_aggregator_independent_declarations_rejected", AggregatorIndependent),
            ("yaml_production_bridge_writer_exact_results_and_removed_work",
                () => serializationEvidence = ProductionChain(paths)),
            ("yaml_bridge_identity_sequence_terminal_rejection", () => BridgeRejection(paths)),
            ("yaml_writer_frozen_batch_binding_and_sequence_rejection", () => WriterRejection(paths)),
            ("yaml_failed_cancelled_attempt_provisional_cleanup", () => FailedAttempts(paths))
        };
        var completed = new List<string>();
        foreach (var item in cases)
        {
            Console.WriteLine("YAML_LIFECYCLE_FIXTURE|" + item.Name + "|starting");
            try { item.Test(); }
            catch (Exception error)
            {
                Console.Error.WriteLine(item.Name + ": " + error);
                return 1;
            }
            completed.Add(item.Name);
            Console.WriteLine("YAML_LIFECYCLE_FIXTURE|" + item.Name + "|passed");
        }
        Require(completed.Count == ExpectedPrimaryCount, "Primary declaration count changed.");
        Console.WriteLine($"YAML lifecycle primary fixtures: {completed.Count}/{ExpectedPrimaryCount}");
        var adjacent = IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused(paths);
        foreach (var item in adjacent)
        {
            Console.WriteLine($"YAML_LIFECYCLE_ADJACENT|{item.Name}|{(item.Passed ? "passed" : "failed")}");
            if (!item.Passed) Console.Error.WriteLine(item.Name + ": " + item.Difference);
        }
        if (adjacent.Count != 9 || adjacent.Any(item => !item.Passed)) return 1;
        Console.WriteLine("YAML lifecycle ordinary single-stream adjacent fixtures: 9/9");
        var evidence = new
        {
            schema = "unity-resdb-yaml-fact-lifecycle-v1",
            repository_identity = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"),
            source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
            expected_primary_count = ExpectedPrimaryCount,
            completed_primary_names = completed,
            adjacent_names = adjacent.Select(item => item.Name).ToArray(),
            allocation_evidence = allocationEvidence,
            serialization_evidence = serializationEvidence,
            claim = "generated eliminated-work evidence only; no elapsed-time ratio or representative speedup"
        };
        File.WriteAllBytes(Path.Combine(paths.RunRoot, "yaml-fact-lifecycle.json"),
            JsonSerializer.SerializeToUtf8Bytes(evidence));
        return 0;
    }

    private static string Yaml(int count = 1) => Header + string.Concat(
        Enumerable.Range(0, count).Select(index =>
            $"  m_Ref{index}: {{fileID: 21, guid: {TargetGuid}, type: 2}}\n"));

    internal static object RunSizingAdjacent(ProjectServicePaths paths)
    {
        object? chain = null;
        var cases = new (string Name, Action Test)[]
        {
            ("provider_golden", ProviderGolden), ("provider_bounds", ProviderBounds),
            ("provider_immutable", ProviderImmutable), ("provider_independent", ProviderIndependent),
            ("aggregator_immutable_exact_codec", AggregatorImmutable),
            ("aggregator_independent", AggregatorIndependent),
            ("production_bridge_writer", () => chain = ProductionChain(paths)),
            ("bridge_rejections", () => BridgeRejection(paths)),
            ("writer_rejections", () => WriterRejection(paths)),
            ("failed_cancelled_cleanup", () => FailedAttempts(paths))
        };
        foreach (var test in cases)
        {
            test.Test();
            Console.WriteLine("FACT_SIZING_ADJACENT|" + test.Name + "|passed");
        }
        return new { completed = cases.Select(test => test.Name).ToArray(), chain };
    }

    private static Provider.UnityYamlParseOutcome Parse(Provider.YamlDotNetUnitySyntaxParser parser,
        string text, bool diagnostics = false, Action<Provider.UnityYamlSyntaxEvent>? sink = null,
        CancellationToken token = default) => parser.Parse(new StringReader(text), sink, token,
            captureDiagnosticFingerprint: diagnostics, retainDocumentSummaries: diagnostics,
            captureDiagnosticSummary: diagnostics);

    private static object BufferReuse()
    {
        var pool = new TrackingPool();
        var parser = new Provider.YamlDotNetUnitySyntaxParser(pool);
        // Cross both source/output chunk boundaries and stripped-header rewriting.
        var longText = Header.Replace("&1\n", "&1 stripped\n", StringComparison.Ordinal) +
            "  m_Name: " + new string('x', 140_000) + "\n";
        var first = Parse(parser, longText, diagnostics: true);
        Require(first.Success && first.Summary!.StrippedDocumentCount == 1 &&
            first.Summary.MaximumScalarCharacters == 140_000, "Chunked source content changed.");
        for (var index = 0; index < 63; index++)
            Require(Parse(parser, Yaml()).Success, "Reused buffer exposed stale long content.");
        Require(pool.Allocations == 2 && pool.Rents == 128 && pool.Returns == 128 &&
            pool.Outstanding == 0 && pool.AllReturnedClear && pool.MaximumRequested == 65_536,
            "Bounded buffers allocated repeatedly, leaked or retained stale content.");
        return new { parses = 64, requested_characters_per_buffer = 65_536,
            rents = pool.Rents, returns = pool.Returns, allocated_arrays = pool.Allocations,
            allocated_char_payload_bytes = pool.Allocations * 65_536L * sizeof(char),
            previous_per_parse_array_count = 2,
            previous_array_payload_bytes_for_same_parse_count = 64L * 2 * 65_536 * sizeof(char),
            note = "Counting pool injected into actual production envelope/parser; array payload excludes headers and other parser allocations" };
    }

    private static void BufferExclusive()
    {
        var pool = new TrackingPool();
        var parser = new Provider.YamlDotNetUnitySyntaxParser(pool);
        using var entered = new CountdownEvent(2);
        using var release = new ManualResetEventSlim();
        Task<Provider.UnityYamlParseOutcome> Start() => Task.Factory.StartNew(() =>
            parser.Parse(new CallbackReader(Yaml(), () =>
            {
                entered.Signal();
                Require(release.Wait(TimeSpan.FromSeconds(10)), "Overlap release timed out.");
            }), null, CancellationToken.None, false, false, false),
            CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        var first = Start();
        var second = Start();
        try { Require(entered.Wait(TimeSpan.FromSeconds(10)), "Both parses did not acquire buffers."); }
        finally { release.Set(); }
        Require(first.GetAwaiter().GetResult().Success && second.GetAwaiter().GetResult().Success &&
            pool.PeakOutstanding == 4 && pool.Outstanding == 0 && pool.Allocations == 4,
            "Overlapping production parses shared buffer ownership.");
    }

    private static void BufferFailures()
    {
        var pool = new TrackingPool();
        var parser = new Provider.YamlDotNetUnitySyntaxParser(pool);
        Require(Parse(parser, Header + "  a: 1\n  a: 2\n").FailureCode == "duplicate_key",
            "Malformed source did not fail.");
        var io = parser.Parse(new CallbackReader(Yaml(), () => throw new IOException("initiating-io")),
            null, CancellationToken.None, false, false, false);
        Require(io.FailureCode == "io_error" && io.FailureMessage == "initiating-io",
            "Initiating IO error was replaced.");
        using var cancel = new CancellationTokenSource();
        var result = Parse(parser, Yaml(), sink: value =>
        {
            if (value.Kind == Provider.UnityYamlSyntaxEventKind.Scalar) cancel.Cancel();
        }, token: cancel.Token);
        Require(result.FailureCode == "cancelled" && pool.Rents == 6 && pool.Returns == 6 &&
            pool.Outstanding == 0 && pool.AllReturnedClear, "Failure/cancel leaked owned buffers.");
        Require(Parse(parser, Yaml()).Success, "Failure contaminated a later parse.");
    }

    private static void BufferDisposal()
    {
        var pool = new TrackingPool();
        var inner = new CallbackReader(Yaml(), () => { });
        var reader = new Provider.UnityEnvelopeTextReader(inner, false, pool);
        Require(reader.Read() >= 0, "Reader did not consume input.");
        reader.Dispose(); reader.Dispose();
        Throws<ObjectDisposedException>(() => reader.Read());
        Require(inner.Disposed && pool.Returns == 2 && pool.Outstanding == 0,
            "Reader disposal did not release exactly once.");
        var failing = new TrackingPool { FailRent = 2 };
        Throws<InvalidOperationException>(() => new Provider.UnityEnvelopeTextReader(new StringReader(Yaml()), true, failing));
        Require(failing.Returns == 1 && failing.Outstanding == 0 && failing.AllReturnedClear,
            "Partial constructor rent leaked ownership.");
    }

    private static void Diagnostics()
    {
        var parser = new Provider.YamlDotNetUnitySyntaxParser();
        var events = new List<Provider.UnityYamlSyntaxEvent>();
        var enabled = Parse(parser, Yaml(), true, events.Add);
        var summary = enabled.Summary!;
        Require(enabled.Success && summary.DocumentCount == 1 && summary.Documents.Count == 1 &&
            summary.MappingCount == 3 && summary.SequenceCount == 0 && summary.ScalarCount == 8 &&
            summary.EventCount == events.Count && summary.ScalarStyles["Plain"] == 8 &&
            summary.EventSha256?.Length == 64 &&
            events.Where(item => item.Kind == Provider.UnityYamlSyntaxEventKind.Scalar)
                .All(item => item.ScalarSha256?.Length == 64), "Enabled diagnostic summary changed.");
        events.Clear();
        var disabled = Parse(parser, Yaml(), false, events.Add);
        Require(disabled.Success && disabled.Summary == null && events.All(item => item.ScalarSha256 == null),
            "Disabled diagnostics still materialized summary/fingerprints.");
    }

    private static void DisabledValidation()
    {
        var parser = new Provider.YamlDotNetUnitySyntaxParser();
        foreach (var (text, code) in new[]
        {
            (Header + "  a: 1\n  a: 2\n", "duplicate_key"),
            ("---\nGameObject: {}\n", "unity_document_envelope_required"),
            (Header + "  a: *invalid\n", "alias_not_supported"),
            ("--- !u!" + new string('1', 170) + " &1\nGameObject: {}\n", "unity_header_limit")
        }) Require(Parse(parser, text).FailureCode == code, "Disabled correctness check: " + code);
    }

    private static Provider.NormalizedReferenceFact Fact(string field = "GameObject.雪\"\\\n😀",
        string source = SourceGuid, string provider = "unity_yaml_v1") => new(source, TargetGuid,
            Provider.ReferenceRelation.SerializedReference,
            new Provider.ProviderEvidence(LogicalPath, new(0, 1, 1, false), field, 5, 30, 21, 2, provider));

    private static Aggregator.ReferenceFactInput Convert(Provider.NormalizedReferenceFact fact) => new(
        fact.SourceGuid, fact.TargetGuid, Aggregator.ReferenceRelation.SerializedReference,
        new(fact.Evidence.SourcePath, fact.Evidence.Provider,
            new(fact.Evidence.SourceDocument!.DocumentIndex, fact.Evidence.SourceDocument.ClassId,
                fact.Evidence.SourceDocument.Anchor, fact.Evidence.SourceDocument.Stripped),
            fact.Evidence.FieldPath, fact.Evidence.SourceLine, fact.Evidence.SourceColumn,
            fact.Evidence.TargetFileId, fact.Evidence.SerializedType, null));

    private static void ProviderGolden()
    {
        var messages = new List<Provider.ProviderFileMessage>();
        var run = new Provider.UnityYamlReferenceProvider().Execute(new StringReader(Yaml()),
            "golden", LogicalPath, SourceGuid, ProviderLimits, messages.Add, null, CancellationToken.None);
        var fact = messages.OfType<Provider.FactBatchProduced>().Single().Batch.Facts.Single();
        Require(run.Success && run.SyntaxSummary == null && fact.SourceGuid == SourceGuid &&
            fact.TargetGuid == TargetGuid && fact.Evidence == Fact("GameObject.m_Ref0").Evidence,
            "Production normalized Fact/Evidence differs from explicit expected fields.");
        const string expected = """
        [{"sourceGuid":"81000000000000000000000000000001","targetGuid":"81000000000000000000000000000002","relation":"serialized_reference","targetState":"unresolved","evidence":{"sourcePath":"Assets/\u96EA\u0022.asset","sourceDocument":{"documentIndex":0,"classId":1,"anchor":1,"stripped":false},"fieldPath":"GameObject.\u96EA\u0022\\\n\uD83D\uDE00","sourceLine":5,"sourceColumn":30,"targetFileId":21,"serializedType":2,"provider":"unity_yaml_v1"}}]
        """;
        var batches = Build(new[] { Fact() }, ProviderLimits);
        Require(Encoding.UTF8.GetString(batches.Single().SerializeCanonical()) == expected &&
            batches.Single().SerializedByteCount == Encoding.UTF8.GetByteCount(expected),
            "Provider canonical codec or exact escaped/Unicode byte evidence changed.");
    }

    private static List<Provider.FactBatch> Build(IEnumerable<Provider.NormalizedReferenceFact> facts,
        Provider.FactBatchLimits limits)
    {
        var batches = new List<Provider.FactBatch>();
        var builder = new Provider.FactBatchBuilder(limits, batches.Add);
        foreach (var fact in facts) builder.Add(fact);
        builder.Flush();
        return batches;
    }

    private static void ProviderBounds()
    {
        var one = Fact();
        var bytes = Provider.ProviderFactJson.SerializeFact(one).Length;
        foreach (var (limits, expectedCounts) in new[]
        {
            (new Provider.FactBatchLimits(2, 1_000_000), new[] { 2, 2, 1 }),
            (new Provider.FactBatchLimits(10, 2 * bytes + 3), new[] { 2, 2, 1 }),
            (new Provider.FactBatchLimits(10, 2 * bytes + 2), new[] { 1, 1, 1, 1, 1 }),
            (new Provider.FactBatchLimits(10, bytes + 2), new[] { 1, 1, 1, 1, 1 })
        })
        {
            var batches = Build(Enumerable.Repeat(one, 5), limits);
            Require(batches.Select(batch => batch.Facts.Count).SequenceEqual(expectedCounts) &&
                batches.Select(batch => batch.Sequence).SequenceEqual(Enumerable.Range(0, batches.Count)) &&
                batches.All(batch => batch.SerializeCanonical().Length == batch.SerializedByteCount),
                "Exact count/byte split boundary changed.");
        }
        ProviderError(() => Build(new[] { one }, new(2, bytes + 1)), "oversized_fact");
    }

    private static void ProviderImmutable()
    {
        var original = Fact();
        var input = new[] { original };
        var batch = new Provider.FactBatch(0, input, Provider.ProviderFactJson.SerializeBatch(input).Length);
        input[0] = Fact("changed");
        Throws<NotSupportedException>(() => ((IList<Provider.NormalizedReferenceFact>)batch.Facts)[0] = input[0]);
        var replacement = original.Evidence with { FieldPath = "changed" };
        Require(batch.Facts.Single().Evidence != replacement && batch.Facts.Single() == original,
            "Caller list or Evidence mutation changed a frozen batch.");
        var built = Build(new[] { original, original, original }, ProviderLimits);
        Require(built.Count == 2 && built[0].Facts.Count == 2 && built[1].Facts.Count == 1,
            "Builder reuse mutated an emitted batch.");
        Throws<NotSupportedException>(() => ((IList<Provider.NormalizedReferenceFact>)built[0].Facts).Clear());
    }

    private static void ProviderIndependent()
    {
        var facts = new[] { Fact() };
        var bytes = Provider.ProviderFactJson.SerializeBatch(facts).Length;
        ProviderError(() => new Provider.FactBatch(0, facts, bytes - 1).ValidateCanonicalSize(), "batch_byte_count_mismatch");
        Provider.ProviderAttemptLifecycleValidator Started()
        {
            var validator = new Provider.ProviderAttemptLifecycleValidator(ProviderLimits);
            validator.Accept(new Provider.FileStarted("p", LogicalPath, SourceGuid, "unity_yaml_v1", "v"));
            return validator;
        }
        ProviderError(() => Started().Accept(new Provider.FactBatchProduced("other", LogicalPath,
            new(0, facts, bytes))), "attempt_identity_mismatch");
        ProviderError(() => Started().Accept(new Provider.FactBatchProduced("p", LogicalPath,
            new(1, facts, bytes))), "batch_sequence_mismatch");
        ProviderError(() => Started().Accept(new Provider.FactBatchProduced("p", LogicalPath,
            new(0, new[] { facts[0], facts[0], facts[0] }, bytes))), "batch_limit_violation");
        ProviderError(() => Started().Accept(new Provider.FileCompleted("p", LogicalPath, 1, 1, bytes)),
            "completed_attempt_count_mismatch");
    }

    private static void AggregatorImmutable()
    {
        var original = Convert(Fact());
        var facts = new[] { original };
        var batch = Aggregator.FactBatchInput.Create(0, facts);
        facts[0] = Convert(Fact("changed"));
        Throws<NotSupportedException>(() => ((IList<Aggregator.ReferenceFactInput>)batch.Facts)[0] = facts[0]);
        Require(batch.Facts.Single() == original, "Aggregator copied only a mutable list view.");
        const string expected = """
        [{"source_guid":"81000000000000000000000000000001","target_guid":"81000000000000000000000000000002","relation":"serialized_reference","target_state":"unresolved","evidence":{"source_path":"Assets/\u96EA\u0022.asset","provider":"unity_yaml_v1","source_document":{"document_index":0,"class_id":1,"anchor":1,"stripped":false},"field_path":"GameObject.\u96EA\u0022\\\n\uD83D\uDE00","source_line":5,"source_column":30,"target_file_id":21,"serialized_type":2,"meta_first":null}}]
        """;
        Require(Encoding.UTF8.GetString(Aggregator.AggregatorFactJson.SerializeBatch(batch.Facts)) == expected &&
            batch.SerializedByteCount == Encoding.UTF8.GetByteCount(expected), "Aggregator canonical bytes drifted.");
        batch.Validate(new(1, batch.SerializedByteCount));
        AggregatorError(() => batch.Validate(new(1, batch.SerializedByteCount - 1)), "batch_byte_limit");
        AggregatorError(() => Aggregator.FactBatchInput.Create(0, new[] { original, original }).Validate(new(1, 1_000_000)),
            "batch_count_limit");
    }

    private static void AggregatorIndependent()
    {
        var facts = new[] { Convert(Fact()) };
        var bytes = Aggregator.AggregatorFactJson.SerializeBatch(facts).Length;
        foreach (var declared in new[] { -1, bytes - 1, bytes + 1 })
            AggregatorError(() => new Aggregator.FactBatchInput(0, facts, declared).Validate(AggregatorLimits), "batch_byte_limit");
        AggregatorError(() => new Aggregator.FactBatchInput(-1, facts, bytes).Validate(AggregatorLimits), "invalid_batch_sequence");
        AggregatorError(() => new Aggregator.FactBatchInput(0, Array.Empty<Aggregator.ReferenceFactInput>(), 2)
            .Validate(AggregatorLimits), "batch_count_limit");
        var validations = 0;
        Aggregator.AggregatorFactJson.BatchSerializationObserver.Value = () => validations++;
        try
        {
            var independent = new Aggregator.FactBatchInput(0, facts, bytes);
            independent.Validate(AggregatorLimits); independent.Validate(AggregatorLimits);
            Require(validations == 2, "Independent declarations silently acquired trusted evidence.");
        }
        finally { Aggregator.AggregatorFactJson.BatchSerializationObserver.Value = null; }
    }

    private static object ProductionChain(ProjectServicePaths paths)
    {
        var providerFacts = 0; var providerBatches = 0; var aggregatorBatches = 0;
        Provider.ProviderFactJson.SerializationObserver.Value = kind =>
        {
            if (kind == "fact") Interlocked.Increment(ref providerFacts);
            else Interlocked.Increment(ref providerBatches);
        };
        Aggregator.AggregatorFactJson.BatchSerializationObserver.Value = () => Interlocked.Increment(ref aggregatorBatches);
        try
        {
            using var session = new Session(paths, "chain");
            var bridge = new Aggregator.ProviderAttemptAggregatorBridge(session.Writer, AggregatorLimits);
            var validator = new Provider.ProviderAttemptLifecycleValidator(ProviderLimits);
            var batches = new List<Provider.FactBatch>();
            Provider.ProviderAttemptTerminal? terminal = null;
            var run = new Provider.UnityYamlReferenceProvider().Execute(new StringReader(Yaml(4)),
                "chain", LogicalPath, SourceGuid, ProviderLimits, message =>
                {
                    terminal = validator.Accept(message);
                    if (message is Provider.FactBatchProduced produced) batches.Add(produced.Batch);
                    bridge.Accept(message);
                }, null, CancellationToken.None);
            var result = session.Complete();
            Require(run.Success && terminal is { CanCommit: true, BatchCount: 2, FactCount: 4 } &&
                bridge.IsTerminal && bridge.ProviderSerializedFactBytes == terminal.SerializedFactBytes &&
                bridge.ProviderSerializedFactBytes == batches.Sum(batch => batch.SerializedByteCount) &&
                bridge.AggregatorSerializedFactBytes == result.Metrics.SerializedFactBytes &&
                bridge.AggregatorSerializedFactBytes != bridge.ProviderSerializedFactBytes &&
                result.Database.EvidenceCount == 4 && result.Database.EdgeCount == 1 &&
                result.Database.CompletedAttemptCount == 1 && result.Database.ProvisionalFactCount == 0 &&
                result.Metrics.FactBatchCount == 2 && providerFacts == 4 && providerBatches == 0 && aggregatorBatches == 2,
                $"Canonical accounting or eliminated size work changed: providerFacts={providerFacts}, providerBatches={providerBatches}, aggregatorBatches={aggregatorBatches}.");
            var stored = result.Database.Evidence.OrderBy(item => item.FieldPath, StringComparer.Ordinal).ToArray();
            for (var index = 0; index < 4; index++)
            {
                var evidence = stored[index];
                Require(evidence.SourceGuid == SourceGuid && evidence.TargetGuid == TargetGuid &&
                    evidence.SourcePath == LogicalPath && evidence.Provider == "unity_yaml_v1" &&
                    evidence.FieldPath == "GameObject.m_Ref" + index && evidence.SourceLine == 5 + index &&
                    evidence.SourceColumn == 30 && evidence.TargetFileId == 21 && evidence.SerializedType == 2 &&
                    evidence.DocumentIndex == 0 && evidence.DocumentClassId == 1 && evidence.DocumentAnchor == 1 &&
                    evidence.DocumentStripped == false && evidence.TargetState == "missing_target" &&
                    evidence.Relation == "serialized_reference", "Persisted canonical Evidence changed.");
            }
            return new { facts = 4, batches = 2, provider_fact_encodings = providerFacts,
                provider_full_batch_size_encodings = providerBatches,
                aggregator_full_batch_encodings = aggregatorBatches,
                provider_bytes = bridge.ProviderSerializedFactBytes,
                aggregator_bytes = bridge.AggregatorSerializedFactBytes,
                previous_provider_full_batch_encodings_per_batch = 3,
                previous_aggregator_full_batch_encodings_per_batch = 3,
                note = "Current path includes Provider flush, lifecycle validator, Bridge conversion/validation, asynchronous Writer; old counts are source-derived including validator, not a retained legacy pipeline" };
        }
        finally
        {
            Provider.ProviderFactJson.SerializationObserver.Value = null;
            Aggregator.AggregatorFactJson.BatchSerializationObserver.Value = null;
        }
    }

    private static void BridgeRejection(ProjectServicePaths paths)
    {
        using var session = new Session(paths, "bridge-rejection");
        var bridge = new Aggregator.ProviderAttemptAggregatorBridge(session.Writer, AggregatorLimits);
        bridge.Accept(new Provider.FileStarted("bridge", LogicalPath, SourceGuid, "unity_yaml_v1", "v"));
        var batch = Build(new[] { Fact() }, ProviderLimits).Single();
        AggregatorError(() => bridge.Accept(new Provider.FactBatchProduced("other", LogicalPath, batch)), "provider_bridge_attempt_identity");
        AggregatorError(() => bridge.Accept(new Provider.FactBatchProduced("bridge", "Assets/other.asset", batch)), "provider_bridge_attempt_identity");
        AggregatorError(() => bridge.Accept(new Provider.FactBatchProduced("bridge", LogicalPath,
            new(1, batch.Facts, batch.SerializedByteCount))), "provider_bridge_batch_sequence");
        ProviderError(() => bridge.Accept(new Provider.FactBatchProduced("bridge", LogicalPath,
            new(0, batch.Facts, batch.SerializedByteCount - 1))), "batch_byte_count_mismatch");
        AggregatorError(() => bridge.Accept(new Provider.FileCompleted("bridge", LogicalPath, 1, 1, 1)), "provider_bridge_completed_counts");
        AggregatorError(() => bridge.Accept(new Provider.FileFailed("bridge", LogicalPath, "x", "x", false, 1, 1)), "provider_bridge_failed_counts");
        bridge.Accept(new Provider.FileCompleted("bridge", LogicalPath, 0, 0, 0));
        AggregatorError(() => bridge.Accept(new Provider.FileCompleted("bridge", LogicalPath, 0, 0, 0)), "provider_bridge_message_after_terminal");
        Require(session.Complete().Database.CompletedAttemptCount == 1, "Rejected bridge messages changed terminal accounting.");
    }

    private static void WriterRejection(ProjectServicePaths paths)
    {
        for (var index = 0; index < 5; index++)
        {
            using var session = new Session(paths, "writer-rejection-" + index);
            session.Publish(new Aggregator.ProviderFileStarted("w", LogicalPath, SourceGuid, "unity_yaml_v1", "v"));
            var fact = Convert(Fact(source: index == 0 ? TargetGuid : SourceGuid,
                provider: index == 1 ? "wrong" : "unity_yaml_v1"));
            if (index == 2) fact = new(SourceGuid, TargetGuid, fact.Relation,
                fact.Evidence with { SourcePath = "Assets/other.asset" });
            var batch = Aggregator.FactBatchInput.Create(index == 3 ? 1 : 0, new[] { fact });
            session.Publish(new Aggregator.FactBatchProduced("w", index == 4 ? "Assets/other.asset" : LogicalPath, batch));
            AggregatorError(() => session.Complete(), index == 3 ? "batch_sequence_mismatch" :
                index == 4 ? "attempt_path_mismatch" : "fact_attempt_identity_mismatch");
        }
    }

    private static void FailedAttempts(ProjectServicePaths paths)
    {
        foreach (var cancelled in new[] { false, true })
        {
            using var session = new Session(paths, "failed-" + cancelled);
            using var cancellation = new CancellationTokenSource();
            var bridge = new Aggregator.ProviderAttemptAggregatorBridge(session.Writer, AggregatorLimits);
            var messages = new List<Provider.ProviderFileMessage>();
            var pool = new TrackingPool();
            var provider = new Provider.UnityYamlReferenceProvider(new Provider.YamlDotNetUnitySyntaxParser(pool));
            var run = provider.Execute(new StringReader(Yaml(3) + (cancelled ? "" : "  duplicate: 1\n  duplicate: 2\n")),
                "failed", LogicalPath, SourceGuid, new(1, 1_000_000), message =>
                {
                    messages.Add(message); bridge.Accept(message);
                    if (cancelled && message is Provider.FactBatchProduced) cancellation.Cancel();
                }, null, cancellation.Token);
            var result = session.Complete();
            var terminal = messages.OfType<Provider.FileFailed>().Single();
            Require(!run.Success && run.FailureCode == (cancelled ? "cancelled" : "duplicate_key") &&
                terminal.Cancelled == cancelled && terminal.ProvisionalBatchCount >= 1 &&
                terminal.ProvisionalFactCount == terminal.ProvisionalBatchCount &&
                result.Database.EvidenceCount == 0 && result.Database.EdgeCount == 0 &&
                result.Database.ProvisionalFactCount == 0 &&
                result.Database.FailedAttemptCount == (cancelled ? 0 : 1) &&
                result.Database.CancelledAttemptCount == (cancelled ? 1 : 0) &&
                pool.Outstanding == 0 && pool.Rents == pool.Returns,
                "Failed/cancelled provisional facts survived or initiating outcome changed.");
        }
    }

    private sealed class Session : IDisposable
    {
        public Aggregator.SingleWriterFactAggregator Writer { get; }
        public Session(ProjectServicePaths paths, string name)
        {
            Writer = new(Path.Combine(paths.CreateCaseRoot("yaml-lifecycle-" + name), "candidate.sqlite"),
                new(32, 4, AggregatorLimits, new(2, 1_000_000)));
            Publish(new Aggregator.AssetIdentityAccepted(new(SourceGuid, LogicalPath, "yaml_candidate",
                Aggregator.AssetNodeKind.Structured, Aggregator.OutgoingCoverageKind.Structured,
                new string('a', 64), new string('b', 64), Aggregator.SourceEvidenceKinds.ContentSha256V1,
                new string('b', 64), 1)));
            Publish(new Aggregator.CandidateCatalogCompleted(1, 0, 0, 0));
        }
        public void Publish(Aggregator.AggregatorMessage message) => Writer.PublishAsync(message).AsTask().GetAwaiter().GetResult();
        public Aggregator.AggregatorRunResult Complete() => Writer.CompleteAsync().GetAwaiter().GetResult();
        public void Dispose() => Writer.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    private sealed class CallbackReader : StringReader
    {
        private Action? callback;
        public bool Disposed { get; private set; }
        public CallbackReader(string text, Action callback) : base(text) { this.callback = callback; }
        public override int Read(char[] buffer, int index, int count)
        {
            var action = Interlocked.Exchange(ref callback, null); action?.Invoke();
            return base.Read(buffer, index, count);
        }
        protected override void Dispose(bool disposing) { Disposed = true; base.Dispose(disposing); }
    }

    private sealed class TrackingPool : ArrayPool<char>
    {
        private readonly Stack<char[]> available = new();
        private readonly HashSet<char[]> active = new();
        public int Rents { get; private set; }
        public int Returns { get; private set; }
        public int Allocations { get; private set; }
        public int Outstanding => active.Count;
        public int PeakOutstanding { get; private set; }
        public int MaximumRequested { get; private set; }
        public int FailRent { get; init; }
        public bool AllReturnedClear { get; private set; } = true;
        public override char[] Rent(int minimumLength)
        {
            lock (active)
            {
                Rents++;
                if (Rents == FailRent) throw new InvalidOperationException("injected-rent");
                MaximumRequested = Math.Max(MaximumRequested, minimumLength);
                char[] buffer;
                if (available.Count == 0) { buffer = new char[minimumLength]; Allocations++; }
                else buffer = available.Pop();
                Require(buffer.All(item => item == '\0'), "Rented buffer retained prior resource content.");
                Require(active.Add(buffer), "An active lease was shared.");
                PeakOutstanding = Math.Max(PeakOutstanding, active.Count);
                return buffer;
            }
        }
        public override void Return(char[] array, bool clearArray = false)
        {
            lock (active)
            {
                Require(active.Remove(array), "Buffer returned without exclusive ownership.");
                AllReturnedClear &= clearArray;
                if (clearArray) Array.Clear(array);
                Returns++; available.Push(array);
            }
        }
    }

    private static void ProviderError(Action test, string code)
    {
        try { test(); }
        catch (Provider.ProviderContractException error) when (error.Code == code) { return; }
        throw new InvalidOperationException("Expected Provider rejection: " + code);
    }
    private static void AggregatorError(Action test, string code)
    {
        try { test(); }
        catch (Aggregator.AggregatorContractException error) when (error.Code == code) { return; }
        throw new InvalidOperationException("Expected Aggregator rejection: " + code);
    }
    private static void Throws<T>(Action test) where T : Exception
    {
        try { test(); } catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
#endif
