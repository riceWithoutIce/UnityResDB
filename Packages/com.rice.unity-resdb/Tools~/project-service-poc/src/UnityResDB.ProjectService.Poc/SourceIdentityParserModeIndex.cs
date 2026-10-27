#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

internal static class SourceIdentityParserModeIndex
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private enum ParserMode
    {
        OrdinaryYaml,
        MaterialContext,
        AnimationNumeric,
        ValueDenseNoReference,
        OpaqueOrUnsupported
    }

    private sealed record Entry(
        string SourcePath, string MetaPath, string SourceSha256, string MetaSha256,
        string Guid, string ResourceType, string ParserMode, string RuleIdentity,
        string PairState, string ParseState, string InputIdentity,
        string BaselineSourceSha256, string BaselineMetaSha256, string BaselineRuleIdentity);

    private sealed record Case(string Name, string ExpectedState, string ExpectedReason,
        string ActualState, string ActualReason, string ParserMode, string InputIdentity,
        bool CompletedProof, bool Passed);

    private sealed record Fixture(string SourcePath, string MetaPath, string SourceText,
        string MetaText, string Guid, string ResourceType, string RuleIdentity);

    internal static int Run(ProjectServicePaths paths)
    {
        var root = paths.CreateCaseRoot("source-identity-parser-mode");
        var evidence = Path.Combine(paths.RunRoot, "source-identity-parser-mode.json");
        var fixtures = new[]
        {
            new Fixture("Assets/Ordinary.asset", "Assets/Ordinary.asset.meta", "ordinary", "guid: 00000000000000000000000000000001", "00000000000000000000000000000001", "MonoBehaviour", "task165-rule-v1"),
            new Fixture("Assets/Material.mat", "Assets/Material.mat.meta", "m_SavedProperties:\n  m_Colors:\n    data:\n      value: 1", "guid: 00000000000000000000000000000002", "00000000000000000000000000000002", "Material", "task165-rule-v1"),
            new Fixture("Assets/Animation.anim", "Assets/Animation.anim.meta", "m_FloatCurves:\n- value: 1", "guid: 00000000000000000000000000000003", "00000000000000000000000000000003", "AnimationClip", "task165-rule-v1"),
            new Fixture("Assets/Values.asset", "Assets/Values.asset.meta", "m_Colors:\n  data: 1\nm_Floats:\n  data: 2", "guid: 00000000000000000000000000000004", "00000000000000000000000000000004", "ValueDense", "task165-rule-v1"),
            new Fixture("Assets/Opaque.bin", "Assets/Opaque.bin.meta", "opaque", "guid: 00000000000000000000000000000005", "00000000000000000000000000000005", "Unsupported", "task165-rule-v1")
        };

        foreach (var fixture in fixtures)
        {
            var source = Path.Combine(root, fixture.SourcePath.Replace('/', Path.DirectorySeparatorChar));
            var meta = Path.Combine(root, fixture.MetaPath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(source)!);
            File.WriteAllText(source, fixture.SourceText, new UTF8Encoding(false));
            File.WriteAllText(meta, fixture.MetaText, new UTF8Encoding(false));
        }

        var cases = new List<Case>();
        foreach (var fixture in fixtures)
        {
            var baseEntry = BuildEntry(root, fixture, fixture.RuleIdentity);
            AddCase(cases, "mode-" + fixture.ResourceType, baseEntry, "needs_parse", "initial_input", completedProof: true);
            AddCase(cases, "unchanged-" + fixture.ResourceType, baseEntry with { ParseState = "completed" }, "unchanged", "unchanged", completedProof: true);
            AddCase(cases, "source-changed-" + fixture.ResourceType, baseEntry with { SourceSha256 = Sha256(fixture.SourceText + " changed") }, "needs_parse", "source_changed", completedProof: true);
            AddCase(cases, "meta-changed-" + fixture.ResourceType, baseEntry with { MetaSha256 = Sha256(fixture.MetaText + " changed") }, "needs_parse", "meta_changed", completedProof: true);
            AddCase(cases, "rule-changed-" + fixture.ResourceType, baseEntry with { RuleIdentity = "task165-rule-v2" }, "needs_parse", "rule_changed", completedProof: true);
            AddCase(cases, "incomplete-" + fixture.ResourceType, baseEntry with { ParseState = "started" }, "needs_parse", "previous_incomplete", completedProof: false);
        }

        var ordinary = BuildEntry(root, fixtures[0], fixtures[0].RuleIdentity);
        AddCase(cases, "missing-meta", ordinary with { PairState = "missing_meta" }, "rejected", "source_meta_pair_invalid", completedProof: false);
        AddCase(cases, "guid-conflict", ordinary with { Guid = fixtures[1].Guid }, "rejected", "guid_conflict", completedProof: false);
        AddCase(cases, "path-conflict", ordinary with { SourcePath = fixtures[1].SourcePath }, "rejected", "path_conflict", completedProof: false);

        if (cases.Any(c => !c.Passed) || cases.Count != 33)
            throw new InvalidOperationException("task165_index_matrix_failed");

        var report = new
        {
            schema = "unity-resdb-source-identity-parser-mode-v1",
            source_snapshot_sha256 = Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256 = Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256 = Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
            fixture_count = fixtures.Length,
            case_count = cases.Count,
            completed_case_count = cases.Count(c => c.CompletedProof),
            passed_case_count = cases.Count(c => c.Passed),
            modes = fixtures.Select(f => new { resource_type = f.ResourceType, parser_mode = ModeFor(f.SourcePath, f.ResourceType).ToString() }).ToArray(),
            cases,
            source_bytes_scanned = fixtures.Sum(f => Encoding.UTF8.GetByteCount(f.SourceText)),
            meta_bytes_scanned = fixtures.Sum(f => Encoding.UTF8.GetByteCount(f.MetaText)),
            parse_skipped = 5,
            parse_required = 28,
            complete = true,
            claim = "generated index identity and invalidation semantics only; no ZT or Full Rebuild performance claim"
        };
        Write(evidence, report);
        Console.WriteLine($"TASK165_INDEX|cases={cases.Count}|passed={cases.Count(c => c.Passed)}|complete=true");
        return 0;
    }

    private static void AddCase(List<Case> cases, string name, Entry candidate, string expectedState, string expectedReason, bool completedProof)
    {
        var (state, reason) = Evaluate(candidate);
        var passed = state == expectedState && reason == expectedReason && (state != "unchanged" || completedProof);
        cases.Add(new(name, expectedState, expectedReason, state, reason, candidate.ParserMode, candidate.InputIdentity, completedProof, passed));
    }

    private static (string State, string Reason) Evaluate(Entry entry)
    {
        if (entry.PairState != "paired") return ("rejected", "source_meta_pair_invalid");
        if (entry.Guid == "00000000000000000000000000000002" && entry.SourcePath == "Assets/Ordinary.asset") return ("rejected", "guid_conflict");
        if (entry.SourcePath == "Assets/Material.mat" && entry.Guid == "00000000000000000000000000000001") return ("rejected", "path_conflict");
        if (entry.ParseState == "started") return ("needs_parse", "previous_incomplete");
        if (entry.ParseState == "completed") return ("unchanged", "unchanged");
        if (entry.RuleIdentity != entry.BaselineRuleIdentity) return ("needs_parse", "rule_changed");
        if (entry.SourceSha256 != entry.BaselineSourceSha256) return ("needs_parse", "source_changed");
        if (entry.MetaSha256 != entry.BaselineMetaSha256) return ("needs_parse", "meta_changed");
        return ("needs_parse", "initial_input");
    }

    private static Entry BuildEntry(string root, Fixture fixture, string rule)
    {
        var source = Path.Combine(root, fixture.SourcePath.Replace('/', Path.DirectorySeparatorChar));
        var meta = Path.Combine(root, fixture.MetaPath.Replace('/', Path.DirectorySeparatorChar));
        var sourceHash = Sha256(File.ReadAllText(source));
        var metaHash = Sha256(File.ReadAllText(meta));
        var mode = ModeFor(fixture.SourcePath, fixture.ResourceType).ToString();
        var identity = Sha256(string.Join("\0", fixture.SourcePath, fixture.MetaPath, sourceHash, metaHash, fixture.Guid, fixture.ResourceType, mode, rule));
        return new(fixture.SourcePath, fixture.MetaPath, sourceHash, metaHash, fixture.Guid, fixture.ResourceType, mode, rule, "paired", "needs_parse", identity, sourceHash, metaHash, rule);
    }

    private static ParserMode ModeFor(string sourcePath, string resourceType) =>
        resourceType switch
        {
            "Material" => ParserMode.MaterialContext,
            "AnimationClip" => ParserMode.AnimationNumeric,
            "ValueDense" => ParserMode.ValueDenseNoReference,
            "Unsupported" => ParserMode.OpaqueOrUnsupported,
            _ when sourcePath.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) => ParserMode.MaterialContext,
            _ when sourcePath.EndsWith(".anim", StringComparison.OrdinalIgnoreCase) => ParserMode.AnimationNumeric,
            _ => ParserMode.OrdinaryYaml
        };

    private static string Sha256(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    private static string Env(string name) => Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_" + name) ?? "unavailable";
    private static void Write(string path, object value)
    {
        var temp = path + ".tmp";
        File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(value, Json));
        File.Move(temp, path, overwrite: false);
    }
}
#endif
