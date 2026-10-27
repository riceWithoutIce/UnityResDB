#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using P = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class ValidationFrameReuseScreening
{
    private const string Guid = "81000000000000000000000000000001";
    private const string Target = "81000000000000000000000000000002";
    private const string Header = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1 &1\nGameObject:\n";
    private sealed record Shape(string Name, string Yaml, int Facts, int ActivePeak, int Mappings);
    private sealed record Cell(string Shape, int Round, long[] Allocations, long[] Ticks, string[] Outputs);
    private sealed record Output(P.UnityYamlProviderRunResult Run, List<P.ProviderFileMessage> Messages, List<P.ReferenceDiagnostic> Diagnostics)
    {
        internal string Canonical => JsonSerializer.Serialize(new { run = Run,
            messages = Messages.Select(m => new { type = m.GetType().Name, data = JsonSerializer.Serialize(m, m.GetType()) }), diagnostics = Diagnostics });
    }
    private sealed record Conformance(string Name, string Canonical, P.UnityYamlValidationState.FrameSnapshot? Frames);
    private sealed record CapacityBoundary(string Name, int DistinctKeys, string Utf8Sha256,
        int Capacity, int MaximumIdleKeyCapacity, int MaximumDiscardedKeyCapacity,
        int Created, int ClearedFrames, int Reused, int Discarded, bool Cleared);
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    internal static int Run(ProjectServicePaths paths)
    {
        var phase = Env("RESDB_FRAME_REUSE_PHASE");
        Require(phase is "CollectBaseline" or "Accept" or "Repair", "phase");
        var output = Path.Combine(paths.RunRoot, "validation-frame-reuse.json");
        paths.AssertOwned(output);
        var evidence = Env("RESDB_FRAME_REUSE_EVIDENCE");
        var shapes = Shapes();
        var cells = new List<Cell>(); var conformity = new List<Conformance>();
        var capacityBoundaries = new List<CapacityBoundary>();
        var checks = new List<string>(); object? comparison = null; object? adjacent = null;
        string status = "starting"; string? error = null;
        var clock = Stopwatch.StartNew();
        var corpus = shapes.Select(s => new { s.Name, utf8_sha256 = Hash(s.Yaml), utf8_bytes = Encoding.UTF8.GetByteCount(s.Yaml), s.Facts, s.ActivePeak, s.Mappings }).ToArray();
        void Save()
        {
            var data = new { schema = "task168-validation-frame-reuse-v1", phase, status, error,
                complete = status == "complete", source = Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_source = Hash(File.ReadAllText(Env("RESDB_FRAME_REUSE_HELPER"))),
                runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
                server_gc = System.Runtime.GCSettings.IsServerGC, latency_mode = System.Runtime.GCSettings.LatencyMode.ToString(),
                harness_build = Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build = Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
                stopwatch_frequency = Stopwatch.Frequency, corpus, checks, conformance = conformity,
                cells, comparison, adjacent, elapsed_seconds = clock.Elapsed.TotalSeconds,
                measurement = "Same-thread synchronous Provider.Execute; identical collected output sinks; full diagnostic conformance separately; no forced GC; elapsed descriptive only; 2 warmups and 3x8 measured calls per shape" };
            var bytes = JsonSerializer.SerializeToUtf8Bytes(data, Json);
            if (phase == "Repair")
            {
                var repairReport = System.Text.Json.Nodes.JsonNode.Parse(bytes)!.AsObject();
                repairReport["capacity_boundaries"] = JsonSerializer.SerializeToNode(capacityBoundaries);
                repairReport["measurement"] = "Repair conformance and capacity checks only; no warmup, measurement matrix or allocation comparison";
                bytes = JsonSerializer.SerializeToUtf8Bytes(repairReport, Json);
            }
            File.WriteAllBytes(output, bytes); File.WriteAllBytes(Path.Combine(evidence, "validation-frame-reuse.json"), bytes);
        }
        void Check(string name, Action run) { Deadline(); run(); checks.Add(name); Save(); }
        try
        {
            Save();
            foreach (var shape in shapes)
            {
                var inputPath = Path.Combine(evidence, shape.Name + ".yaml");
                File.WriteAllText(inputPath, shape.Yaml, new UTF8Encoding(false));
                P.UnityYamlValidationState.FrameSnapshot? snapshot = null;
                P.UnityYamlValidationState.FrameObserver.Value = value => snapshot = value;
                Output observed;
                try { observed = Execute(shape.Yaml, true); }
                finally { P.UnityYamlValidationState.FrameObserver.Value = null; }
                Require(observed.Run.Success && observed.Run.FactCount == shape.Facts, "shape_facts:" + shape.Name);
                Require(snapshot != null && snapshot.ActivePeak == shape.ActivePeak, "active_peak:" + shape.Name);
                if (phase == "CollectBaseline") Require(snapshot!.Created == shape.Mappings && snapshot.Reused == 0, "baseline_creation:" + shape.Name);
                else if (phase == "Repair")
                {
                    Require(snapshot!.IdleCleared && snapshot.MaximumIdleKeyCapacity <= 521 && snapshot.IdlePeak <= shape.ActivePeak,
                        "repair_idle_bound:" + shape.Name);
                    Require(snapshot.ClearedFrames > 0, "repair_clear_observed:" + shape.Name);
                    if (shape.Name == "wide") Require(snapshot.Discarded == 4 && snapshot.MaximumDiscardedKeyCapacity > 521, "repair_wide_discard:" + shape.Name);
                }
                else
                {
                    Require(snapshot!.IdleCleared && snapshot.MaximumIdleKeyCapacity <= 521 && snapshot.IdlePeak <= shape.ActivePeak,
                        "idle_bound:" + shape.Name);
                    if (shape.Name is "ordinary" or "dense" or "deep")
                        Require(snapshot.Created == shape.ActivePeak && snapshot.Reused == shape.Mappings - shape.ActivePeak,
                            "reuse_high_water:" + shape.Name);
                    if (shape.Name == "wide") Require(snapshot.Discarded == 4, "wide_discard");
                }
                conformity.Add(new(shape.Name, observed.Canonical, snapshot)); Save();
            }
            var duplicate = Header + "  x: 1\n  x: 2\n";
            var material = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &1\nMaterial:\n  m_SavedProperties:\n    m_Colors:\n      data:\n        first: _Color\n        second: {r: 1, g: 1, b: 1, a: 1}\n      data:\n        first: _TintColor\n        second: {r: 0, g: 0, b: 0, a: 1}\n    m_Floats:\n      data: 1\n      data: 2\n    m_Ints:\n      data: 1\n      data: 2\n    m_TexEnvs:\n      data:\n        first: _MainTex\n        second:\n          m_Texture: {fileID: 21, guid: " + Target + ", type: 2}\n      data:\n        first: _Other\n        second:\n          m_Texture: {fileID: 21, guid: " + Target + ", type: 2}\n";
            var animation = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!74 &1\nAnimationClip:\n  m_PositionCurves:\n  - curve:\n      m_Curve:\n      - time: 0\n        value: {x: 1, y: 2, z: 3}\n";
            var cases = new (string Name, string Yaml, string? Failure, int Facts, P.UnityYamlResourceProfile Profile)[] {
                ("duplicate", duplicate, "duplicate_key", 0, P.UnityYamlResourceProfile.Default),
                ("material_context", material, null, 2, P.UnityYamlResourceProfile.Default),
                ("ordinary_lookalike", Header + "  m_Floats: {data: 1, data: 2}\n", "duplicate_key", 0, P.UnityYamlResourceProfile.Default),
                ("merge_key", Header + "  <<: 1\n", "merge_key_not_supported", 0, P.UnityYamlResourceProfile.Default),
                ("invalid_root", "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1 &1\nA: {}\nB: {}\n", "invalid_unity_document_root", 0, P.UnityYamlResourceProfile.Default),
                ("animation_default", animation, null, 0, P.UnityYamlResourceProfile.Default),
                ("animation_candidate", animation, null, 0, P.UnityYamlResourceProfile.ValueDenseCandidate),
                ("animation_duplicate", animation.Replace("time: 0", "time: 0\n        time: 1"), "duplicate_key", 0, P.UnityYamlResourceProfile.ValueDenseCandidate),
                ("cross_document", Header + "  x: {v: 1}\n--- !u!1 &2\nGameObject:\n  x: {v: 2}\n", null, 0, P.UnityYamlResourceProfile.Default),
                ("error_precedence", Header + "  x: {fileID: bad, guid: bad, type: bad}\n", "invalid_file_id", 0, P.UnityYamlResourceProfile.Default) };
            foreach (var c in cases) Check(c.Name, () => {
                var pass = Execute(c.Yaml, true, c.Profile);
                Require(pass.Run.Success == (c.Failure == null) && pass.Run.FailureCode == c.Failure && pass.Run.FactCount == c.Facts,
                    "case:" + c.Name + ":" + pass.Run.FailureCode);
                conformity.Add(new(c.Name, pass.Canonical, null));
            });
            Check("cancellation", () => {
                using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
                var pass = Execute(shapes[0].Yaml, false, token: cancellation.Token);
                Require(!pass.Run.Success && pass.Run.FailureCode == "cancelled", "cancellation");
                conformity.Add(new("cancellation", pass.Canonical, null));
            });
            JsonDocument? baseline = null;
            if (phase == "Accept")
            {
                baseline = JsonDocument.Parse(File.ReadAllBytes(Env("RESDB_FRAME_REUSE_BASELINE")));
                var b = baseline.RootElement;
                Require(b.GetProperty("complete").GetBoolean() && b.GetProperty("phase").GetString() == "CollectBaseline", "baseline_terminal");
                Require(b.GetProperty("harness_source").GetString() == Hash(File.ReadAllText(Env("RESDB_FRAME_REUSE_HELPER"))), "frozen_helper");
                Require(b.GetProperty("runtime").GetString() == System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription &&
                    b.GetProperty("architecture").GetString() == System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString() &&
                    b.GetProperty("server_gc").GetBoolean() == System.Runtime.GCSettings.IsServerGC &&
                    b.GetProperty("latency_mode").GetString() == System.Runtime.GCSettings.LatencyMode.ToString() &&
                    b.GetProperty("stopwatch_frequency").GetInt64() == Stopwatch.Frequency, "runtime_identity");
                Require(JsonSerializer.Serialize(b.GetProperty("corpus")) == JsonSerializer.Serialize(corpus), "corpus_identity");
                var old = b.GetProperty("conformance").EnumerateArray().ToArray();
                Require(old.Length == conformity.Count && old.Zip(conformity).All(pair =>
                    pair.First.GetProperty("Name").GetString() == pair.Second.Name && pair.First.GetProperty("Canonical").GetString() == pair.Second.Canonical), "conformance_identity");
            }
            if (phase == "Repair")
            {
                foreach (var distinctKeys in new[] { 431, 432 })
                {
                    var boundaryYaml = BoundaryYaml(distinctKeys);
                    File.WriteAllText(Path.Combine(evidence, "boundary-" + distinctKeys + ".yaml"), boundaryYaml, new UTF8Encoding(false));
                    P.UnityYamlValidationState.FrameSnapshot? boundarySnapshot = null;
                    P.UnityYamlValidationState.FrameObserver.Value = value => boundarySnapshot = value;
                    try
                    {
                        var boundary = Execute(boundaryYaml, true);
                        Require(boundary.Run.Success, "repair_boundary_success:" + distinctKeys);
                    }
                    finally { P.UnityYamlValidationState.FrameObserver.Value = null; }
                    Require(boundarySnapshot != null && boundarySnapshot.ClearedFrames == 5 && boundarySnapshot.IdleCleared,
                        "repair_boundary_clear:" + distinctKeys);
                    capacityBoundaries.Add(new CapacityBoundary("keys_" + distinctKeys, distinctKeys, Hash(boundaryYaml),
                        boundarySnapshot!.MaximumDiscardedKeyCapacity > 0 ? boundarySnapshot.MaximumDiscardedKeyCapacity : boundarySnapshot.MaximumIdleKeyCapacity,
                        boundarySnapshot.MaximumIdleKeyCapacity, boundarySnapshot.MaximumDiscardedKeyCapacity,
                        boundarySnapshot.Created, boundarySnapshot.ClearedFrames, boundarySnapshot.Reused, boundarySnapshot.Discarded, boundarySnapshot.IdleCleared));
                    Save();
                    if (distinctKeys == 431)
                        Require(boundarySnapshot.MaximumIdleKeyCapacity == 431 && boundarySnapshot.MaximumDiscardedKeyCapacity == 0 &&
                            boundarySnapshot.Discarded == 0 && boundarySnapshot.Created == 3 && boundarySnapshot.Reused == 2, "repair_431_policy");
                    else
                        Require(boundarySnapshot.MaximumIdleKeyCapacity == 3 && boundarySnapshot.MaximumDiscardedKeyCapacity == 919 &&
                            boundarySnapshot.Discarded == 1 && boundarySnapshot.Created == 4 && boundarySnapshot.Reused == 1, "repair_432_policy");
                }
                Require(capacityBoundaries.Count == 2 && checks.Count == 11 && conformity.Count == 15 && cells.Count == 0 && comparison == null,
                    "repair_primary_count");
                status = "primary_complete"; Save();
                File.Copy(Path.Combine(evidence, "validation-frame-reuse.json"), Path.Combine(evidence, "repair-primary.json"));
                Deadline();
                var regression = IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused(paths);
                adjacent = regression.Select(c => new { c.Name, c.Passed, c.Difference }).ToArray(); Save();
                Require(regression.Count == 9 && regression.All(c => c.Passed), "adjacent");
                status = "complete"; Save(); return 0;
            }
            foreach (var shape in shapes)
                for (var warm = 0; warm < 2; warm++) Require(Execute(shape.Yaml, false).Run.Success, "warmup");
            for (var round = 0; round < 3; round++)
                foreach (var shape in shapes)
                {
                    Deadline(); var allocations = new long[8]; var ticks = new long[8]; var passes = new Output[8];
                    var thread = Environment.CurrentManagedThreadId;
                    for (var parse = 0; parse < 8; parse++)
                    {
                        var start = GC.GetAllocatedBytesForCurrentThread(); var stamp = Stopwatch.GetTimestamp();
                        passes[parse] = Execute(shape.Yaml, false);
                        ticks[parse] = Stopwatch.GetTimestamp() - stamp;
                        allocations[parse] = GC.GetAllocatedBytesForCurrentThread() - start;
                        Require(Environment.CurrentManagedThreadId == thread, "thread_identity");
                    }
                    Require(passes.All(p => p.Run.Success && p.Run.FactCount == shape.Facts) && passes.Select(p => p.Canonical).Distinct().Count() == 1,
                        "timed_semantics:" + shape.Name);
                    cells.Add(new(shape.Name, round, allocations, ticks, passes.Select(p => Hash(p.Canonical)).ToArray()));
                    Save();
                }
            Require(cells.Count == 12, "fixed_cells");
            if (baseline != null)
            {
                using (baseline)
                {
                    var old = baseline.RootElement.GetProperty("cells").Deserialize<Cell[]>()!;
                    Require(old.Length == cells.Count && old.Zip(cells).All(pair => pair.First.Shape == pair.Second.Shape &&
                        pair.First.Round == pair.Second.Round && pair.First.Outputs.SequenceEqual(pair.Second.Outputs)), "timed_output_identity");
                    comparison = shapes.Select(shape => {
                        var a = old.Where(c => c.Shape == shape.Name).Select(c => c.Allocations.Average()).ToArray();
                        var b = cells.Where(c => c.Shape == shape.Name).Select(c => c.Allocations.Average()).ToArray();
                        var am = a.Order().ElementAt(1); var bm = b.Order().ElementAt(1);
                        var signal = shape.Name is "ordinary" or "dense" ?
                            a.Zip(b).All(p => p.Second < p.First) && am - bm >= 1024 && bm <= am * .99 : bm <= am;
                        return new { shape.Name, baseline_bytes = a, candidate_bytes = b, median_saved = am - bm, relative_saving = 1 - bm / am, signal };
                    }).ToArray();
                    status = "primary_complete"; Save();
                    var regression = IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused(paths);
                    adjacent = regression.Select(c => new { c.Name, c.Passed, c.Difference }).ToArray(); Save();
                    Require(regression.Count == 9 && regression.All(c => c.Passed), "adjacent");
                }
            }
            status = "complete"; Save(); return 0;
        }
        catch (Exception exception) { status = "failed"; error = exception.ToString(); Save(); Console.Error.WriteLine(exception); return 1; }
        finally { P.UnityYamlValidationState.FrameObserver.Value = null; P.YamlDotNetUnitySyntaxParser.FullDiagnosticFingerprint.Value = false; }
    }

    private static Shape[] Shapes()
    {
        var ordinary = new StringBuilder(Header); var dense = new StringBuilder(Header);
        var orders = new[] { "fileID: 21, guid: " + Target + ", type: 2", "fileID: 21, type: 2, guid: " + Target,
            "guid: " + Target + ", fileID: 21, type: 2", "guid: " + Target + ", type: 2, fileID: 21",
            "type: 2, fileID: 21, guid: " + Target, "type: 2, guid: " + Target + ", fileID: 21" };
        for (var i = 0; i < 512; i++) { ordinary.Append("  n").Append(i).Append(": {label: ordinary, value: 7}\n"); dense.Append("  n").Append(i).Append(": {").Append(orders[i % 6]).Append("}\n"); }
        var deep = new StringBuilder(Header);
        for (var group = 0; group < 8; group++)
        {
            deep.Append("  group").Append(group).Append(":\n");
            for (var depth = 0; depth < 63; depth++) deep.Append(' ', 4 + depth * 2).Append("n:").Append('\n');
            deep.Append(' ', 130).Append("value: 1\n");
        }
        var wide = new StringBuilder(Header);
        for (var group = 0; group < 4; group++) { wide.Append("  wide").Append(group).Append(":\n"); for (var key = 0; key < 2048; key++) wide.Append("    k").Append(key).Append(": 1\n"); }
        for (var i = 0; i < 128; i++) wide.Append("  n").Append(i).Append(": {value: 1}\n");
        return new[] { new Shape("ordinary", ordinary.ToString(), 0, 3, 514), new Shape("dense", dense.ToString(), 512, 3, 514),
            new Shape("deep", deep.ToString(), 0, 66, 514), new Shape("wide", wide.ToString(), 0, 3, 134) };
    }

    private static string BoundaryYaml(int distinctKeys)
    {
        var yaml = new StringBuilder(Header).Append("  large:\n");
        for (var i = 0; i < distinctKeys; i++) yaml.Append("    k").Append(i).Append(": 1\n");
        yaml.Append("  small1: {value: 1}\n  small2: {value: 2}\n");
        return yaml.ToString();
    }

    private static Output Execute(string yaml, bool full, P.UnityYamlResourceProfile profile = P.UnityYamlResourceProfile.Default, CancellationToken token = default)
    {
        Deadline(); using var source = new StringReader(yaml);
        var messages = new List<P.ProviderFileMessage>(); var diagnostics = new List<P.ReferenceDiagnostic>();
        P.YamlDotNetUnitySyntaxParser.FullDiagnosticFingerprint.Value = full;
        P.UnityYamlProviderRunResult run;
        try { run = new P.UnityYamlReferenceProvider().Execute(source, "task168", "Assets/FrameReuse.asset", Guid, new(128, 1000000), messages.Add, diagnostics.Add, token, null, resourceProfile: profile); }
        finally { P.YamlDotNetUnitySyntaxParser.FullDiagnosticFingerprint.Value = false; }
        return new(run, messages, diagnostics);
    }
    private static void Deadline() { Require(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() < long.Parse(Env("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS")), "deadline"); }
    private static string Env(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException("missing:" + name);
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException("task168_" + message); }
}
#endif
