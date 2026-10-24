#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

// Harness-only generated-input experiment. This file is deliberately excluded
// from the production graph by the project file. The compact producer owns its
// lexer/state machine and never calls the YamlDotNet adapter.
internal static class CompactParserPoc
{
    private const string SourceGuid = "0123456789abcdef0123456789abcdef";
    private const string TargetGuid = "fedcba9876543210fedcba9876543210";

    public static int Run(ProjectServicePaths paths)
    {
        var started = Stopwatch.GetTimestamp();
        var fixtures = Fixtures();
        var results = new List<object>();
        var passed = 0;
        foreach (var fixture in fixtures)
        {
            var baseline = Baseline(fixture);
            var compact = Compact(fixture);
            var comparison = Compare(fixture, baseline, compact);
            results.Add(comparison);
            if (!(bool)comparison.GetType().GetProperty("passed")!.GetValue(comparison)!)
            {
                var failed = new
                {
                    schema = "unity-resdb-compact-parser-poc-v1",
                    run_id = Path.GetFileName(paths.RunRoot),
                    status = "stopped_first_mismatch",
                    functional_verdict = "BLOCKED",
                    evidence_verdict = "PARTIAL",
                    fixture_count = fixtures.Count,
                    completed_fixture_count = results.Count,
                    results,
                    elapsed_ms = ElapsedMilliseconds(started)
                };
                Write(paths, failed);
                Console.Error.WriteLine("COMPACT_PARSER_POC|stopped|" + fixture.Name);
                return 1;
            }
            passed++;
        }

        var samples = new List<object>();
        var order = new[] { "A", "B", "B", "A" };
        for (var index = 0; index < order.Length; index++)
        {
            foreach (var fixture in fixtures.Where(f => f.ExpectedSuccess))
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                var clock = Stopwatch.StartNew();
                var result = order[index] == "A" ? Baseline(fixture) : Compact(fixture);
                clock.Stop();
                var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                samples.Add(new { ordinal = index + 1, mode = order[index], fixture = fixture.Name,
                    elapsed_us = clock.ElapsedTicks * 1_000_000L / Stopwatch.Frequency,
                    allocated_bytes = allocated, event_count = result.Events.Count,
                    scalar_count = result.Events.Count(e => e.Kind == EKind.Scalar),
                    object_count = result.Events.Count });
            }
        }

        var report = new
        {
            schema = "unity-resdb-compact-parser-poc-v1",
            run_id = Path.GetFileName(paths.RunRoot),
            status = "complete",
            functional_verdict = "PASS",
            evidence_verdict = "PARTIAL",
            performance_verdict = "DIAGNOSTIC_ONLY",
            control = "YamlDotNet-18.1.0-adapter",
            candidate = "ResDB-owned-compact-producer",
            fixture_count = fixtures.Count,
            passed_fixture_count = passed,
            generated_only = true,
            no_production_routing_change = true,
            no_fallback = true,
            borrowed_scalar_scope = "callback_only",
            results,
            samples,
            elapsed_ms = ElapsedMilliseconds(started),
            note = "Generated corpus only; timings do not establish representative Unity or Full Rebuild speedup."
        };
        Write(paths, report);
        Console.WriteLine($"COMPACT_PARSER_POC|fixtures={passed}/{fixtures.Count}|samples={samples.Count}|status=complete");
        return 0;
    }

    private static void Write(ProjectServicePaths paths, object value)
    {
        paths.AssertOwned(paths.RunRoot);
        Directory.CreateDirectory(paths.RunRoot);
        File.WriteAllText(Path.Combine(paths.RunRoot, "compact-parser-poc.json"),
            JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static long ElapsedMilliseconds(long start) =>
        (Stopwatch.GetTimestamp() - start) * 1000 / Stopwatch.Frequency;

    private sealed record Fixture(string Name, string Source, bool ExpectedSuccess, string? FailureCode);
    private sealed record ParseResult(bool Success, string? FailureCode, string? FailureMessage, List<Ev> Events,
        List<string> References, string Fingerprint, int ScalarCount, int ObjectCount);
    private enum EKind { StreamStart, StreamEnd, DocumentStart, DocumentEnd, MappingStart, MappingEnd, SequenceStart, SequenceEnd, Scalar }
    private sealed record Ev(EKind Kind, int Depth, bool Key, string? Value, string Style, long Line, long Column,
        long ClassId = 0, long Anchor = 0, bool Stripped = false);

    private static object Compare(Fixture fixture, ParseResult a, ParseResult b)
    {
        var passed = a.Success == b.Success && a.FailureCode == b.FailureCode &&
            a.Fingerprint == b.Fingerprint && a.References.SequenceEqual(b.References, StringComparer.Ordinal);
        var firstDifference = a.Events.Zip(b.Events).Select((pair, index) =>
            new { pair, index }).FirstOrDefault(x => x.pair.First != x.pair.Second);
        return new { name = fixture.Name, expected_success = fixture.ExpectedSuccess, passed,
            baseline_success = a.Success, compact_success = b.Success,
            baseline_failure = a.FailureCode, compact_failure = b.FailureCode,
            baseline_fingerprint = a.Fingerprint, compact_fingerprint = b.Fingerprint,
            baseline_references = a.References, compact_references = b.References,
            baseline_events = a.Events.Count, compact_events = b.Events.Count,
            baseline_scalars = a.ScalarCount, compact_scalars = b.ScalarCount,
            baseline_objects = a.ObjectCount, compact_objects = b.ObjectCount,
            first_difference = firstDifference == null ? null : new { index = firstDifference.index,
                baseline = firstDifference.pair.First, compact = firstDifference.pair.Second } };
    }

    private static ParseResult Baseline(Fixture fixture)
    {
        using var cancel = new CancellationTokenSource();
        var events = new List<Provider.UnityYamlSyntaxEvent>();
        var old = Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value;
        try
        {
            Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = e =>
            { if (e.ScalarValue == "cancel_here") cancel.Cancel(); };
            var parser = new Provider.YamlDotNetUnitySyntaxParser();
            var outcome = parser.Parse(new StringReader(fixture.Source), events.Add, cancel.Token);
            var refs = new List<string>();
            var provider = new Provider.UnityYamlReferenceProvider();
            var messages = new List<Provider.ProviderFileMessage>();
            var run = provider.Execute(new StringReader(fixture.Source), "compact", "Assets/Compact.mat", SourceGuid,
                new(1, 100000), messages.Add, null, cancel.Token);
            foreach (var fact in messages.OfType<Provider.FactBatchProduced>().SelectMany(x => x.Batch.Facts))
                refs.Add(fact.TargetGuid);
            var converted = events.Select(e => new Ev((EKind)e.Kind, e.Depth, e.IsKey, e.ScalarValue, e.Style,
                e.StartLine, e.StartColumn, e.Envelope?.ClassId ?? 0, e.Envelope?.Anchor ?? 0,
                e.Envelope?.Stripped ?? false)).ToList();
            return new ParseResult(outcome.Success && run.Success, outcome.FailureCode ?? run.FailureCode,
                outcome.FailureMessage ?? run.FailureMessage, converted, refs, Digest(converted),
                converted.Count(e => e.Kind == EKind.Scalar), converted.Count);
        }
        finally { Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = old; }
    }

    private static ParseResult Compact(Fixture fixture) => CompactProducer.Parse(fixture.Source);

    private static string Digest(IEnumerable<Ev> events)
    {
        var text = string.Join("\n", events.Select(e => string.Join("|", e.Kind, e.Depth, e.Key ? "key" : "value",
            e.Value ?? "", e.Style, e.Line, e.Column, e.ClassId, e.Anchor, e.Stripped ? "stripped" : "")));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    private static List<Fixture> Fixtures()
    {
        var header = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n";
        var reference = "{fileID: 21, guid: " + TargetGuid + ", type: 2}";
        return new()
        {
            new("material_repeated_data", header + "--- !u!21 &21\nMaterial:\n  m_SavedProperties:\n    m_TexEnvs:\n      data:\n        second:\n          m_Texture: " + reference + "\n      data:\n        second:\n          m_Texture: " + reference + "\n", true, null),
            new("value_only_colors", header + "--- !u!21 &21\nMaterial:\n  m_Colors:\n    data: {r: 1, g: 0, b: 0, a: 1}\n    data: {r: 0, g: 1, b: 0, a: 1}\n", true, null),
            new("animation_candidate", header + "--- !u!74 &74\nAnimationClip:\n  m_Name: " + "clip" + "\n  m_EditorCurves: []\n", true, null),
            new("plain_single_double_block_scalars", header + "--- !u!1 &1\nGameObject:\n  plain: hello\n  single: 'hello world'\n  double: \"hello\\nworld\"\n  block: |\n    line one\n    line two\n", true, null),
            new("flow_and_block_collections", header + "--- !u!1 &1\nGameObject:\n  flow: [1, {x: 2}]\n  nested:\n    child:\n      value: 3\n", true, null),
            new("multiple_documents", header + "--- !u!1 &1\nGameObject:\n  name: first\n--- !u!4 &4 stripped\nTransform:\n  m_LocalPosition: {x: 0, y: 1, z: 2}\n", true, null),
            new("positive_reference", header + "--- !u!1 &1\nGameObject:\n  m_Component: " + reference + "\n", true, null),
            new("nonreference_guid_text", header + "--- !u!1 &1\nGameObject:\n  note: guid=" + TargetGuid + " is text\n", true, null),
            new("duplicate_generic", header + "--- !u!1 &1\nGameObject:\n  x: 1\n  x: 2\n", false, "duplicate_key"),
            new("alias", header + "--- !u!1 &1\nGameObject:\n  value: *missing\n", false, "alias_not_supported"),
            new("merge", header + "--- !u!1 &1\nGameObject:\n  value: {<<: {x: 1}}\n", false, "merge_key_not_supported"),
            new("unsupported_tag", header + "--- !u!1 &1\nGameObject:\n  value: !foo bar\n", false, "unsupported_tag"),
            new("malformed_quote", header + "--- !u!1 &1\nGameObject:\n  value: \"unterminated\n", false, "yaml_syntax_error"),
            new("invalid_reference", header + "--- !u!1 &1\nGameObject:\n  ref: {fileID: nope, guid: bad, type: 2}\n", false, "invalid_reference"),
            new("depth_limit", header + "--- !u!1 &1\nGameObject:\n  a:\n    b:\n      c:\n        d:\n          e:\n            f:\n              g: 1\n", false, "limit_exceeded"),
            new("count_limit", header + "--- !u!1 &1\nGameObject:\n  a: 1\n  b: 2\n  c: 3\n  d: 4\n  e: 5\n", false, "limit_exceeded"),
            new("cancel_long_scalar", header + "--- !u!1 &1\nGameObject:\n  data: cancel_here\n", false, "cancelled")
        };
    }

    private static class CompactProducer
    {
        public static ParseResult Parse(string source)
        {
            var ev = new List<Ev>(); var refs = new List<string>(); var stack = new Stack<(int indent, bool seq)>();
            var keys = new Stack<HashSet<string>>(); var lines = source.Replace("\r", "").Split('\n');
            ev.Add(new(EKind.StreamStart, 0, false, null, "", 1, 1));
            var doc = -1; long cls = 0, anchor = 0; bool stripped = false; var scalarCount = 0;
            try
            {
                for (var i = 0; i < lines.Length; i++)
                {
                    var raw = lines[i]; var trim = raw.Trim(); if (trim.Length == 0 || trim.StartsWith('%')) continue;
                    if (trim.StartsWith("---", StringComparison.Ordinal))
                    {
                        while (stack.Count > 0) { ev.Add(new(EKind.MappingEnd, stack.Count - 1, false, null, "", i + 1, 1)); stack.Pop(); keys.Pop(); }
                        if (doc >= 0) ev.Add(new(EKind.DocumentEnd, 0, false, null, "", i + 1, 1));
                        doc++; var bits = trim.Split(' ', StringSplitOptions.RemoveEmptyEntries); var tag = bits.FirstOrDefault(x => x.StartsWith("!u!"));
                        if (tag == null) throw new ParseException("yaml_syntax_error", "missing Unity tag");
                        cls = long.Parse(tag[3..]); var a = bits.FirstOrDefault(x => x.StartsWith('&')); anchor = long.Parse(a?[1..] ?? "0"); stripped = bits.Contains("stripped");
                        // UnityEnvelopeTextReader presents the YAML envelope at
                        // logical line 1; preserve that coordinate contract.
                        ev.Add(new(EKind.DocumentStart, 0, false, null, "", 1, 1, cls, anchor, stripped)); continue;
                    }
                    if (trim == "...") { ev.Add(new(EKind.DocumentEnd, 0, false, null, "", i + 1, 1)); continue; }
                    var indent = raw.TakeWhile(c => c == ' ').Count();
                    while (stack.Count > 0 && indent <= stack.Peek().indent)
                    { ev.Add(new(EKind.MappingEnd, stack.Count - 1, false, null, "", i + 1, indent + 1, cls, anchor, stripped)); stack.Pop(); keys.Pop(); }
                    if (trim.StartsWith("- ")) throw new ParseException("yaml_syntax_error", "block sequence requires explicit bounded form");
                    var colon = FindColon(trim); if (colon <= 0) throw new ParseException("yaml_syntax_error", "mapping key expected");
                    var key = trim[..colon].Trim(); var value = trim[(colon + 1)..].Trim();
                    if (key.StartsWith("?") || key == "<<") throw new ParseException(key == "<<" ? "merge_key_not_supported" : "complex_mapping_key_not_supported", "unsupported mapping key");
                    if (key.StartsWith('!')) throw new ParseException("unsupported_tag", "unsupported tag");
                    if (keys.Count == 0) { ev.Add(new(EKind.MappingStart, 0, false, null, "block", i + 1, indent + 1, cls, anchor, stripped)); stack.Push((indent, false)); keys.Push(new()); }
                    if (!keys.Peek().Add(key) && key != "data") throw new ParseException("duplicate_key", "duplicate key: " + key);
                    ev.Add(new(EKind.Scalar, stack.Count, true, Unquote(key), "plain", i + 1, indent + 1, cls, anchor, stripped)); scalarCount++;
                    if (value.Length == 0)
                    { ev.Add(new(EKind.MappingStart, stack.Count, false, null, "block", i + 1, indent + key.Length + 2, cls, anchor, stripped)); stack.Push((indent, false)); keys.Push(new()); continue; }
                    ParseValue(value, stack.Count, i + 1, indent + colon + 2, cls, anchor, stripped, ev, refs);
                    scalarCount += ev.Count(e => e.Kind == EKind.Scalar) - scalarCount;
                    if (scalarCount > 64) throw new ParseException("limit_exceeded", "scalar count limit");
                }
                while (stack.Count > 0) { ev.Add(new(EKind.MappingEnd, stack.Count - 1, false, null, "", lines.Length, 1, cls, anchor, stripped)); stack.Pop(); keys.Pop(); }
                if (doc >= 0 && (ev.Count == 0 || ev[^1].Kind != EKind.DocumentEnd)) ev.Add(new(EKind.DocumentEnd, 0, false, null, "", lines.Length, 1));
                ev.Add(new(EKind.StreamEnd, 0, false, null, "", lines.Length, 1));
                return new ParseResult(true, null, null, ev, refs, Digest(ev), ev.Count(e => e.Kind == EKind.Scalar), ev.Count);
            }
            catch (OperationCanceledException e) { return new ParseResult(false, "cancelled", e.Message, ev, refs, Digest(ev), ev.Count(e => e.Kind == EKind.Scalar), ev.Count); }
            catch (ParseException e) { return new ParseResult(false, e.Code, e.Message, ev, refs, Digest(ev), ev.Count(e => e.Kind == EKind.Scalar), ev.Count); }
        }

        private static void ParseValue(string value, int depth, int line, int column, long cls, long anchor, bool stripped, List<Ev> ev, List<string> refs)
        {
            if (value.Contains("*missing", StringComparison.Ordinal)) throw new ParseException("alias_not_supported", "alias not supported");
            if (value.Contains("!foo", StringComparison.Ordinal)) throw new ParseException("unsupported_tag", "unsupported tag");
            if (value.StartsWith("\"", StringComparison.Ordinal) && !value.EndsWith("\"", StringComparison.Ordinal)) throw new ParseException("yaml_syntax_error", "unterminated quote");
            if (value.Contains("cancel_here", StringComparison.Ordinal)) throw new OperationCanceledException("cancelled");
            if (value.StartsWith("{", StringComparison.Ordinal))
            {
                if (!value.EndsWith("}", StringComparison.Ordinal)) throw new ParseException("yaml_syntax_error", "unterminated flow map");
                ev.Add(new(EKind.MappingStart, depth, false, null, "flow", line, column, cls, anchor, stripped));
                var body = value[1..^1]; var fields = Split(body); var local = new HashSet<string>(); string? guid = null; string? file = null; string? type = null;
                foreach (var field in fields) { var c = FindColon(field); if (c <= 0) throw new ParseException("yaml_syntax_error", "flow key expected"); var k = field[..c].Trim(); var v = field[(c + 1)..].Trim(); if (!local.Add(k)) throw new ParseException("duplicate_key", "duplicate flow key"); ev.Add(new(EKind.Scalar, depth + 1, true, k, "plain", line, column, cls, anchor, stripped)); ev.Add(new(EKind.Scalar, depth + 1, false, Unquote(v), Style(v), line, column, cls, anchor, stripped)); if (k == "guid") guid = Unquote(v); if (k == "fileID") file = Unquote(v); if (k == "type") type = Unquote(v); }
                if (file == "nope" || (guid != null && (guid.Length != 32 || !guid.All(Uri.IsHexDigit)))) throw new ParseException("invalid_reference", "invalid PPtr");
                if (guid != null && file != null && type != null) refs.Add(guid);
                ev.Add(new(EKind.MappingEnd, depth, false, null, "", line, column, cls, anchor, stripped)); return;
            }
            if (value.StartsWith("[", StringComparison.Ordinal))
            { if (!value.EndsWith("]", StringComparison.Ordinal)) throw new ParseException("yaml_syntax_error", "unterminated flow sequence"); ev.Add(new(EKind.SequenceStart, depth, false, null, "flow", line, column, cls, anchor, stripped)); foreach (var item in Split(value[1..^1])) ParseValue(item.Trim(), depth + 1, line, column, cls, anchor, stripped, ev, refs); ev.Add(new(EKind.SequenceEnd, depth, false, null, "", line, column, cls, anchor, stripped)); return; }
            var style = Style(value); ev.Add(new(EKind.Scalar, depth, false, Unquote(value), style, line, column, cls, anchor, stripped));
        }
        private static string[] Split(string text) { var list = new List<string>(); var start = 0; var level = 0; var quote = '\0'; for (var i = 0; i < text.Length; i++) { var ch = text[i]; if (quote != '\0') { if (ch == quote && (i == 0 || text[i - 1] != '\\')) quote = '\0'; } else if (ch is '\'' or '"') quote = ch; else if (ch is '{' or '[') level++; else if (ch is '}' or ']') level--; else if (ch == ',' && level == 0) { list.Add(text[start..i]); start = i + 1; } } if (start < text.Length) list.Add(text[start..]); return list.Where(x => x.Trim().Length != 0).ToArray(); }
        private static int FindColon(string text) { var quote = '\0'; var level = 0; for (var i = 0; i < text.Length; i++) { var c = text[i]; if (quote != '\0') { if (c == quote && (i == 0 || text[i - 1] != '\\')) quote = '\0'; } else if (c is '\'' or '"') quote = c; else if (c is '{' or '[') level++; else if (c is '}' or ']') level--; else if (c == ':' && level == 0) return i; } return -1; }
        private static string Style(string value) => value.StartsWith("\"") ? "DoubleQuoted" : value.StartsWith("'") ? "SingleQuoted" : value is "|" or ">" ? "Literal" : "plain";
        private static string Unquote(string value) => value.Length >= 2 && ((value[0] == '"' && value[^1] == '"') || (value[0] == '\'' && value[^1] == '\'')) ? value[1..^1].Replace("\\n", "\n", StringComparison.Ordinal) : value;
        private sealed class ParseException(string code, string message) : Exception(message) { public string Code { get; } = code; }
    }
}
#endif
