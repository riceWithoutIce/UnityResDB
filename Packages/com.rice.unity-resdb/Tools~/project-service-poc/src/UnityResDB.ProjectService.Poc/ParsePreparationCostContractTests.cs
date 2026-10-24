#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Buffers;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Provider = Rice.UnityResDB.UnityYamlProvider;
using Stable = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal static class ParsePreparationCostContractTests
{
    private const string SourceGuid = "91000000000000000000000000000001";
    private const string TargetGuid = "91000000000000000000000000000002";
    private const string Header = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1 &1\nGameObject:\n";
    private const string Reference = "{fileID: 21, guid: " + TargetGuid + ", type: 2}";
    private const int FilesPerFamily = 8;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly string[] Families = { "sparse-flat", "nested-unicode", "dense", "multidoc-long", "meta-simple", "meta-external", "meta-unknown" };
    private static readonly string[] BoundaryNames = { "envelope_mixed_read_peek_fragmented_boundaries", "envelope_header_failures_precedence", "syntax_reference_failures", "strict_decoding_bom", "ownership_success_failure_cancel_io", "production_worker_golden" };
    private sealed record Spec(string Family, string Name, byte[] Source, byte[] Meta,
        Provider.NormalizedReferenceFact[] Facts, Provider.ReferenceDiagnostic[] Diagnostics, Stable.MetaExternalObject[] External);
    private sealed record Sample(string Family, string Layer, int Repetition, long ElapsedTicks, long AllocatedThreadBytes, long WorkUnits);
    private sealed record EnvelopeWork(string Family, long ScalarCharacters, long BulkCharacters);
    private sealed record Fixture(string Name, bool Passed);

    public static int Run(ProjectServicePaths paths)
    {
        var operation = Environment.GetEnvironmentVariable("RESDB_PARSE_PREPARATION_OPERATION") ?? "Accept";
        var baseline = operation == "CollectBaseline";
        var specs = Generate();
        var manifest = specs.Select(value => new { value.Family, value.Name, source_bytes = value.Source.Length,
            source_sha256 = Hash(value.Source), meta_bytes = value.Meta.Length, meta_sha256 = Hash(value.Meta),
            expected_facts = value.Facts, expected_diagnostics = value.Diagnostics, expected_external_objects = value.External }).ToArray();
        var protocol = new { schema = "parse-preparation-protocol-v1", seed = 109, files_per_family = FilesPerFamily,
            families = Families, maximum_file_bytes = 1_048_576, maximum_corpus_bytes = 33_554_432,
            warmup_repetitions = 1, measured_repetitions = 3, fixed_order = "family,layer,warmup then repetitions 1..3,file name ordinal",
            layers_yaml = new[] { "strict-decode", "strict-envelope-drain", "syntax-reference-drain", "reference-fact-drain", "provider-full", "preparation-full" },
            layers_meta = new[] { "meta-parse-project", "identity-handle-no-content", "source-observation-prefix", "preparation-full" },
            allocation_scope = "GC.GetAllocatedBytesForCurrentThread synchronous layer, includes assertions and receiver; excludes generation/writing/warmup",
            elapsed_scope = "Stopwatch ticks; synchronous layer plus independent assertions; warm generated files; no cold disk or continuous memory peak claim",
            layers_overlap = "Separate experiments, downstream omitted as named; differences are not additive CPU shares. Provider full includes strict file decoding, syntax/reference, Fact construction and canonical batch checks, no Bridge/Writer.",
            primary_names = Families.Concat(BoundaryNames).ToArray(), adjacent = "RunOrdinaryYamlSingleStreamFocused:9",
            baseline_invocation = "pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-parse-preparation-cost -ParsePreparationOperation CollectBaseline -RunId task109-baseline -HardTimeoutSeconds 600" };
        var inputHash = Hash(JsonSerializer.SerializeToUtf8Bytes(manifest));
        var protocolHash = Hash(JsonSerializer.SerializeToUtf8Bytes(protocol));
        Require(specs.Count == 56 && specs.Sum(value => value.Source.Length + value.Meta.Length) <= 33_554_432 &&
            specs.All(value => value.Source.Length <= 1_048_576 && value.Meta.Length <= 1_048_576), "corpus_bounds");
        JsonElement? baselineRecord = null;
        var baselineHash = Environment.GetEnvironmentVariable("RESDB_PARSE_PREPARATION_BASELINE_SHA256");
        if (!baseline)
        {
            var baselinePath = Environment.GetEnvironmentVariable("RESDB_PARSE_PREPARATION_BASELINE_PATH") ?? throw new InvalidOperationException("baseline_path_missing");
            var baselineBytes = File.ReadAllBytes(baselinePath);
            Require(Hash(baselineBytes) == baselineHash, "baseline_file_identity");
            baselineRecord = JsonSerializer.Deserialize<JsonElement>(baselineBytes);
            Require(baselineRecord.Value.GetProperty("complete").GetBoolean() &&
                baselineRecord.Value.GetProperty("operation").GetString() == "CollectBaseline" &&
                baselineRecord.Value.GetProperty("input_sha256").GetString() == inputHash &&
                baselineRecord.Value.GetProperty("protocol_sha256").GetString() == protocolHash &&
                baselineRecord.Value.GetProperty("source_snapshot_sha256").GetString() != Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"), "baseline_comparison_boundary");
        }
        var root = paths.CreateCaseRoot("parse-preparation-corpus");
        Directory.CreateDirectory(root);
        var stamp = new string('b', 64);
        var sourceRoot = new ProductionSourceRoot(new("Assets", ManifestRootKind.Assets, stamp), new("Assets", root, ManifestRootKind.Assets, stamp, SyntheticFixture: true));
        var roots = new[] { sourceRoot };
        var excludes = new ProductionExcludeMatcher(Array.Empty<string>());
        foreach (var spec in specs)
        {
            File.WriteAllBytes(Path.Combine(root, spec.Name), spec.Source);
            File.WriteAllBytes(Path.Combine(root, spec.Name + ".meta"), spec.Meta);
        }
        var samples = new List<Sample>();
        var work = new List<EnvelopeWork>();
        var results = new List<Fixture>();
        var primarySaved = false;
        void Save(bool complete) => Write(paths, "primary", new { schema = "unity-resdb-parse-preparation-cost-primary-v1",
            operation, complete, run_id = Path.GetFileName(paths.RunRoot), repository_identity = Env("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"),
            source_snapshot_sha256 = Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"), harness_build_sha256 = Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256 = Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"), input_sha256 = inputHash, protocol_sha256 = protocolHash,
            harness_graph_sha256 = Env("RESDB_PARSE_PREPARATION_HARNESS_GRAPH_SHA256"), production_graph_sha256 = Env("RESDB_PARSE_PREPARATION_PRODUCTION_GRAPH_SHA256"),
            baseline_sha256 = baselineHash, baseline_source_sha256 = baselineRecord?.GetProperty("source_snapshot_sha256").GetString(),
            protocol, manifest, results, expected_count = 13, stopwatch_frequency = Stopwatch.Frequency, samples,
            distributions = samples.GroupBy(value => (value.Family, value.Layer)).Select(group => new { group.Key.Family, group.Key.Layer,
                elapsed_ticks = Distribution(group.Select(value => value.ElapsedTicks)), allocated_thread_bytes = Distribution(group.Select(value => value.AllocatedThreadBytes)) }),
            envelope_work = work, total_input_bytes = specs.Sum(value => value.Source.Length + value.Meta.Length),
            claim = "Generated same-byte diagnostic corpus and removed work only; no representative speedup, cold disk, memory peak, complete index or <=600s claim" });
        try
        {
            foreach (var family in Families)
            {
                var entries = specs.Where(value => value.Family == family).OrderBy(value => value.Name, StringComparer.Ordinal).ToArray();
                var layers = family.StartsWith("meta-", StringComparison.Ordinal)
                    ? new[] { "meta-parse-project", "identity-handle-no-content", "source-observation-prefix", "preparation-full" }
                    : new[] { "strict-decode", "strict-envelope-drain", "syntax-reference-drain", "reference-fact-drain", "provider-full", "preparation-full" };
                foreach (var layer in layers)
                {
                    void RunLayer()
                    {
                        foreach (var spec in entries)
                        {
                            var physical = Path.Combine(root, spec.Name);
                            switch (layer)
                            {
                                case "strict-decode": using (var reader = Open(physical)) { Drain(reader); } break;
                                case "strict-envelope-drain":
                                    using (var reader = Open(physical)) using (var envelope = new Provider.UnityEnvelopeTextReader(reader))
                                    { Drain(envelope); } break;
                                case "syntax-reference-drain":
                                    using (var reader = Open(physical)) Require(new Provider.YamlDotNetUnitySyntaxParser().ParseReferences(reader, _ => { }, CancellationToken.None).Success, "syntax_drain"); break;
                                case "reference-fact-drain":
                                    using (var reader = Open(physical))
                                    {
                                        var facts = 0; var diags = 0;
                                        var consumer = new Provider.UnityYamlReferenceEventConsumer(SourceGuid, "Assets/" + spec.Name, new(), _ => facts++, _ => diags++);
                                        Require(new Provider.YamlDotNetUnitySyntaxParser().ParseReferences(reader, consumer.Accept, CancellationToken.None).Success && facts == spec.Facts.Length && diags == spec.Diagnostics.Length, "fact_drain");
                                    }
                                    break;
                                case "provider-full": FullProvider(spec, physical); break;
                                case "meta-parse-project":
                                    using (var stream = File.OpenRead(physical + ".meta")) CheckMeta(new Stable.MetaYamlAdapter().Parse(stream), spec); break;
                                case "identity-handle-no-content":
                                    using (var lease = new Stable.StableFileReader().OpenStrongIdentityLease(physical + ".meta", CancellationToken.None)) { _ = lease.Validate(CancellationToken.None); } break;
                                case "source-observation-prefix": ProductionManifestScanner.ProfileSourceForParseCost(physical); break;
                                case "preparation-full":
                                    var reads = new List<ProductionManifestReadObservation>();
                                    CheckManifest(ProductionManifestScanner.ObservePath(roots, excludes, "Assets/" + spec.Name, CancellationToken.None, reads.Add, excludeMissingAndConflictedMeta: true), spec, physical);
                                    Require(reads.Count == 2 && reads.Single(value => value.ContentKind == "meta").BytesRead == spec.Meta.Length &&
                                        reads.Single(value => value.ContentKind == "source").BytesRead == Math.Min(spec.Source.Length, Stable.StableResourceClassPolicy.BinaryEvidencePrefixBytes), "manifest_read_accounting");
                                    break;
                                default: throw new InvalidOperationException("unknown_layer");
                            }
                        }
                    }
                    RunLayer(); // Exactly one excluded warmup for each family/layer.
                    for (var repetition = 1; repetition <= 3; repetition++)
                    {
                        var allocated = GC.GetAllocatedBytesForCurrentThread(); var start = Stopwatch.GetTimestamp();
                        RunLayer();
                        samples.Add(new(family, layer, repetition, Stopwatch.GetTimestamp() - start, GC.GetAllocatedBytesForCurrentThread() - allocated, entries.Length));
                    }
                    Console.WriteLine("PARSE_PREPARATION_MEASURED|" + family + "|" + layer + "|3");
                }
                if (!family.StartsWith("meta-", StringComparison.Ordinal))
                {
                    long scalar = 0, bulk = 0;
                    foreach (var spec in entries)
                    {
                        using var reader = Open(Path.Combine(root, spec.Name)); using var envelope = new Provider.UnityEnvelopeTextReader(reader);
                        Drain(envelope); scalar += envelope.ScalarCopyCharacters; bulk += envelope.BulkCopyCharacters;
                    }
                    work.Add(new(family, scalar, bulk));
                }
                results.Add(new(family, true)); Save(false);
            }
            void Check(string name, Action action) { action(); results.Add(new(name, true)); Console.WriteLine("PARSE_PREPARATION_FIXTURE|" + name + "|passed"); Save(false); }
            Check(BoundaryNames[0], EnvelopeGolden);
            Check(BoundaryNames[1], EnvelopeFailures);
            Check(BoundaryNames[2], ReferenceFailures);
            Check(BoundaryNames[3], StrictDecoding);
            Check(BoundaryNames[4], Ownership);
            Check(BoundaryNames[5], () => IndexWorkerContractTests.RunYamlEventPathsWorkerGolden(paths));
            Require(results.Count == 13 && samples.Count == 108, "primary_count");
            if (!baseline)
            {
                var oldWork = baselineRecord!.Value.GetProperty("envelope_work").EnumerateArray().Sum(value => value.GetProperty("ScalarCharacters").GetInt64());
                Require(oldWork > 0 && work.Sum(value => value.ScalarCharacters) < oldWork && work.Sum(value => value.BulkCharacters) > 0, "target_work_not_reduced");
            }
            Save(true); // Primary evidence survives a failing adjacent suite.
            primarySaved = true;
            if (baseline) return 0;
            var adjacent = IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused(paths);
            Write(paths, "adjacent", new { schema = "unity-resdb-parse-preparation-cost-adjacent-v1", complete = adjacent.Count == 9 && adjacent.All(value => value.Passed), results = adjacent });
            foreach (var item in adjacent) Console.WriteLine($"PARSE_PREPARATION_ADJACENT|{item.Name}|{(item.Passed ? "passed" : "failed")}");
            Require(adjacent.Count == 9 && adjacent.All(value => value.Passed), "adjacent_failed: " + string.Join(";", adjacent.Where(value => !value.Passed).Select(value => value.Difference)));
            return 0;
        }
        catch (Exception error) { if (!primarySaved) Save(false); Console.Error.WriteLine(error); return 1; }
    }

    private static List<Spec> Generate()
    {
        var specs = new List<Spec>();
        foreach (var family in Families)
        for (var file = 0; file < FilesPerFamily; file++)
        {
            var name = family + "-" + file.ToString("D2") + ".asset";
            var text = new StringBuilder(Header);
            var facts = new List<Provider.NormalizedReferenceFact>();
            var diagnostics = new List<Provider.ReferenceDiagnostic>();
            var line = 5;
            void Append(string value) { text.Append(value).Append('\n'); line++; }
            void Ref(string prefix, string path, int document = 0, bool stripped = false)
            {
                var value = prefix + Reference;
                facts.Add(new(SourceGuid, TargetGuid, Provider.ReferenceRelation.SerializedReference,
                    new("Assets/" + name, new(document, 1, document + 1, stripped), path, line,
                        prefix.Length + "{fileID: 21, guid: ".Length + 1, 21, 2, "unity_yaml_v1")));
                Append(value);
            }
            if (family == "sparse-flat")
            {
                for (var i = 0; i < 1024; i++) Append("  key" + i + ": ordinary " + TargetGuid);
                Ref("  tail: ", "GameObject.tail");
            }
            else if (family == "nested-unicode")
            {
                for (var i = 0; i < 64; i++)
                {
                    Append("  branch" + i + ":"); Append("    items:"); Append("    - ordinary: [1, 2, 3]");
                    Ref("      '雪.\"key': ", "GameObject.branch" + i + ".items[0][" + JsonSerializer.Serialize("雪.\"key") + "]");
                }
                var document = new Provider.SourceDocumentIdentity(0, 1, 1, false);
                diagnostics.Add(new("null_reference", Provider.ReferenceRelation.SerializedReference, "Assets/" + name, document, "GameObject.none", line, 18, null, "0", null));
                Append("  none: {fileID: 0}");
                diagnostics.Add(new("local_reference_ignored", Provider.ReferenceRelation.SerializedReference, "Assets/" + name, document, "GameObject.local", line, 19, null, "8", null));
                Append("  local: {fileID: 8}");
            }
            else if (family == "dense") { for (var i = 0; i < 256; i++) Ref("  ref" + i + ": ", "GameObject.ref" + i); }
            else if (family == "multidoc-long")
            {
                Append("  long: " + new string('x', 180_000)); Ref("  first: ", "GameObject.first");
                Append("--- !u!1 &2 stripped"); Append("GameObject:"); Ref("  second: ", "GameObject.second", 1, true);
            }
            else Append("  name: generated-prefix");
            var meta = new StringBuilder("fileFormatVersion: 2\nguid: " + SourceGuid + "\n");
            var external = Array.Empty<Stable.MetaExternalObject>();
            if (family == "meta-external")
            {
                meta.Append("NativeFormatImporter:\n  externalObjects:\n  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: 雪\n    second: {fileID: 21, guid: " + TargetGuid + ", type: 2}\n");
                external = new[] { new Stable.MetaExternalObject(TargetGuid, 21, 2, "UnityEngine:Material", "UnityEngine.CoreModule", "雪", 9, 32) };
            }
            if (family == "meta-unknown")
            {
                meta.Append("NativeFormatImporter:\n  externalObjects: {}\n  unknown:\n");
                for (var i = 0; i < 1024; i++) meta.Append("    node" + i + ": {x: 1, nested: [a, b, c], note: 未投影}\n");
            }
            specs.Add(new(family, name, StrictUtf8.GetBytes(text.ToString()), StrictUtf8.GetBytes(meta.ToString()), facts.ToArray(), diagnostics.ToArray(), external));
        }
        return specs;
    }

    private static void FullProvider(Spec spec, string physical)
    {
        var facts = new List<Provider.NormalizedReferenceFact>(); var diagnostics = new List<Provider.ReferenceDiagnostic>();
        var batches = 0; long bytes = 0; Provider.FileCompleted? terminal = null;
        using var reader = Open(physical);
        var run = new Provider.UnityYamlReferenceProvider().Execute(reader, "generated", "Assets/" + spec.Name, SourceGuid, new(64, 1_000_000), message =>
        {
            if (message is Provider.FactBatchProduced batch) { facts.AddRange(batch.Batch.Facts); batches++; Require(batch.Batch.SerializeCanonical().Length == batch.Batch.SerializedByteCount, "exact_batch_bytes"); bytes += batch.Batch.SerializedByteCount; }
            if (message is Provider.FileCompleted completed) terminal = completed;
        }, diagnostics.Add, CancellationToken.None);
        Require(run.Success && terminal != null && run.FactCount == spec.Facts.Length && run.DiagnosticCount == spec.Diagnostics.Length &&
            terminal.BatchCount == batches && terminal.FactCount == facts.Count && terminal.SerializedFactBytes == bytes, "provider_accounting:" + spec.Name);
        Equal(facts, spec.Facts, "independent_facts:" + spec.Name); Equal(diagnostics, spec.Diagnostics, "independent_diagnostics:" + spec.Name);
    }

    private static void CheckMeta(Stable.MetaParseResult parsed, Spec spec)
    {
        Require(parsed.Success && parsed.Identity?.Guid == SourceGuid, "meta_guid:" + spec.Name);
        Equal(parsed.Identity!.ExternalObjects, spec.External, "independent_meta_external:" + spec.Name);
    }

    private static void CheckManifest(ManifestRecord? record, Spec spec, string physical)
    {
        Require(record is { State: ManifestRecordState.Indexed, ResourceClass: "yaml_candidate", Guid: SourceGuid, ScopeRoot: "Assets" } &&
            record.LogicalPath == "Assets/" + spec.Name && record.SourceFingerprint?.Length == spec.Source.Length &&
            record.SourceFingerprint.LastWriteUtcTicks == File.GetLastWriteTimeUtc(physical).Ticks && record.MetaFingerprint?.Length == spec.Meta.Length &&
            record.MetaFingerprint.LastWriteUtcTicks == File.GetLastWriteTimeUtc(physical + ".meta").Ticks && record.MetaProjection is { } projection &&
            projection.Sha256 == Hash(spec.Meta) && projection.Length == spec.Meta.Length && projection.Guid == SourceGuid && projection.StrongIdentitySha256?.Length == 64, "independent_manifest:" + spec.Name);
        var expected = spec.External.Select(value => new ManifestExternalObjectProjection(value.TargetGuid, value.TargetFileId, value.SerializedType,
            value.FirstType, value.FirstAssembly, value.FirstName, value.SourceLine, value.SourceColumn));
        Equal(record!.MetaProjection!.ExternalObjects, expected, "manifest_external_projection:" + spec.Name);
    }

    private static void EnvelopeGolden()
    {
        foreach (var ending in new[] { "\n", "\r\n", "\r" })
        foreach (var chunk in new[] { 1, 7, 65_535, 65_536 })
        {
            // Header probing deliberately tracks LF only, including historical bare-CR semantics.
            var text = Header + "  long: " + new string('x', 140_000) + "\n--- !u!1 &-2 stripped\nGameObject:\n  data: --- ordinary\n";
            text = text.Replace("\n", ending, StringComparison.Ordinal);
            var expected = ending == "\r" ? text : text.Replace(" stripped", "", StringComparison.Ordinal);
            using var inner = new FragmentReader(text, chunk);
            using var reader = new Provider.UnityEnvelopeTextReader(inner);
            var output = new StringBuilder(); var buffer = new char[213]; var step = 0;
            while (reader.Peek() >= 0)
            {
                if (++step % 3 == 0) output.Append((char)reader.Read());
                else { var count = reader.Read(buffer.AsSpan()); output.Append(buffer, 0, count); }
            }
            Require(output.ToString() == expected && reader.Read() == -1, "mixed_reader_chunk:" + chunk + ":" + ending.Length);
        }
    }

    private static void EnvelopeFailures()
    {
        foreach (var (text, code) in new[] { ("---\n", "unity_document_envelope_required"), ("--- !u!x &1\n", "invalid_unity_document_header"),
            ("--- !u!1 &999999999999999999999999\n", "invalid_unity_document_header"), ("--- !u!1 &1 " + new string('x', 160), "unity_header_limit") })
        {
            using var reader = new Provider.UnityEnvelopeTextReader(new FragmentReader(new string('x', 65_535) + "\n" + text, 7));
            try { Drain(reader); throw new InvalidOperationException("expected_envelope_failure:" + code); }
            catch (Provider.UnityYamlParseException error) { Require(error.Code == code, "envelope_failure_precedence:" + error.Code); }
        }
    }

    private static void ReferenceFailures()
    {
        foreach (var (body, code) in new[] { ("  a: 1\n  a: 2\n", "duplicate_key"), ("  x: *alias\n", "alias_not_supported"),
            ("  x: {<<: {x: 1}}\n", "merge_key_not_supported"), ("  x: [1,\n", "yaml_syntax_error"),
            ("  x: {guid: nope}\n", "invalid_guid"), ("  x: {fileID: nope}\n", "invalid_file_id"),
            ("  x: {guid: [1]}\n", "invalid_object_reference"), ("  x: {fileID: 1, type: nope}\n", "invalid_serialized_type") })
        {
            var run = new Provider.UnityYamlReferenceProvider().Execute(new StringReader(Header + body), "invalid", "Assets/invalid.asset", SourceGuid, new(64, 1_000_000), _ => { }, null, CancellationToken.None);
            Require(!run.Success && run.FailureCode == code, "reference_failure:" + code + ":" + run.FailureCode);
        }
    }

    private static void StrictDecoding()
    {
        foreach (var prefix in new[] { new byte[] { 0xff, 0xfe }, new byte[] { 0xfe, 0xff }, new byte[] { 0, 0, 0xfe, 0xff } })
            Require(!new Stable.MetaYamlAdapter().Parse(prefix.Concat(StrictUtf8.GetBytes("guid: " + SourceGuid)).ToArray()).Success, "meta_bom_rejected");
        Require(new Stable.MetaYamlAdapter().Parse(new byte[] { 0xc3, 0x28 }).Outcome == "invalid_utf8", "meta_invalid_utf8");
        using var stream = new MemoryStream(StrictUtf8.GetBytes(Header + "  text: ").Concat(new byte[] { 0xc3, 0x28 }).ToArray());
        using var reader = new StreamReader(stream, StrictUtf8, false, 4096);
        var result = new Provider.YamlDotNetUnitySyntaxParser().ParseReferences(reader, _ => { }, CancellationToken.None);
        Require(!result.Success && result.FailureCode == "invalid_utf8", "ordinary_invalid_utf8:" + result.FailureCode);
        using var bomStream = new MemoryStream(new UTF8Encoding(true).GetPreamble().Concat(StrictUtf8.GetBytes(Header)).ToArray());
        using var bomReader = new StreamReader(bomStream, StrictUtf8, true, 4096);
        Require(new Provider.YamlDotNetUnitySyntaxParser().ParseReferences(bomReader, _ => { }, CancellationToken.None).Success, "utf8_bom");
    }

    private static void Ownership()
    {
        foreach (var mode in new[] { "success", "failure", "cancel", "io" })
        {
            var pool = new TrackingPool(); using var cancellation = new CancellationTokenSource();
            using var source = new FragmentReader(mode == "failure" ? Header + "  x: [1," : Header + "  x: [1, 2, 3]", 7, mode == "io");
            var outcome = new Provider.YamlDotNetUnitySyntaxParser(pool).ParseReferences(source, _ => { if (mode == "cancel") cancellation.Cancel(); }, cancellation.Token);
            Require(outcome.Success == (mode == "success") && pool.Rents == 2 && pool.Returns == 2 && pool.Cleared && !source.Disposed, "ownership:" + mode);
            if (mode == "cancel") Require(outcome.FailureCode == "cancelled", "cancel_code");
        }
    }

    private sealed class FragmentReader(string text, int chunk, bool fail = false) : StringReader(text)
    {
        public bool Disposed { get; private set; }
        public override int Read(char[] buffer, int index, int count) => fail ? throw new IOException("owned_read_failure") : base.Read(buffer, index, Math.Min(chunk, count));
        protected override void Dispose(bool disposing) { Disposed = true; base.Dispose(disposing); }
    }
    private sealed class TrackingPool : ArrayPool<char>
    {
        public int Rents, Returns; public bool Cleared = true;
        public override char[] Rent(int minimumLength) { Rents++; return new char[minimumLength]; }
        public override void Return(char[] array, bool clearArray = false) { Returns++; Cleared &= clearArray; if (clearArray) Array.Clear(array); }
    }
    private static StreamReader Open(string path) => new(File.OpenRead(path), StrictUtf8, true, 65_536);
    private static void Drain(TextReader reader) { Span<char> buffer = stackalloc char[4096]; while (reader.Read(buffer) != 0) { } }
    private static object Distribution(IEnumerable<long> values) { var ordered = values.Order().ToArray(); return new { minimum = ordered[0], median = ordered[1], maximum = ordered[2] }; }
    private static void Equal<T, U>(T actual, U expected, string code) => Require(JsonSerializer.Serialize(actual) == JsonSerializer.Serialize(expected), code);
    private static string Env(string key) => Environment.GetEnvironmentVariable(key) ?? throw new InvalidOperationException("identity_missing:" + key);
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static void Require(bool value, string code) { if (!value) throw new InvalidOperationException(code); }
    private static void Write(ProjectServicePaths paths, string kind, object value)
    {
        var path = Path.Combine(paths.RunRoot, "parse-preparation-cost-" + kind + ".json"); paths.AssertOwned(path);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value);
        Require(bytes.Length <= 2_097_152, "evidence_bound");
        using var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read); output.Write(bytes); output.Flush(true);
    }
}

internal static partial class ProductionManifestScanner
{
    internal static void ProfileSourceForParseCost(string path) => _ = ObserveSource(path, CancellationToken.None, null);
}
#endif
