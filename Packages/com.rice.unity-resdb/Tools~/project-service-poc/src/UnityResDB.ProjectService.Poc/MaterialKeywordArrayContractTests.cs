#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using P = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class MaterialKeywordArrayContractTests
{
    private const string SourceGuid = "0123456789abcdef0123456789abcdef";
    private const string TargetGuid = "fedcba9876543210fedcba9876543210";
    private const string Epoch = "53404a2d-0bc1-4681-a357-4a7b2d63552c";
    private const string Header = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n";
    private const string Pointer = "{fileID: 1, guid: " + TargetGuid + ", type: 3}";
    private const string OracleHash = "8f518dc0cbb82df5586f6be1b1c13fa81b2da48c3064c8566de5a25f46669c28";
    private sealed record Control(string Name, string Body, string Status = "Complete", string Reason = "complete", string? Yaml = null, string Path = "Assets/Keyword.mat");

    public static int Run(ProjectServicePaths paths)
    {
        var output = Path.Combine(paths.RunRoot, "material-keyword-arrays");
        paths.AssertOwned(output); Directory.CreateDirectory(output);
        var controls = new List<Control>();
        foreach (var field in new[] { "m_ValidKeywords", "m_InvalidKeywords" })
        {
            controls.Add(new(field + "_empty", "  " + field + ": []\n"));
            controls.Add(new(field + "_flow", "  " + field + ": [FOO, _BAR]\n"));
            controls.Add(new(field + "_block", "  " + field + ":\n  - FOO\n  - _BAR\n"));
            foreach (var (name, value) in new[] { ("mapping", "{}"), ("pointer_container", "{fileID: 0}"), ("scalar", "FOO"),
                ("null_container", ""), ("nested_sequence", "[[FOO]]"), ("nested_mapping", "[{name: FOO}]"),
                ("pointer_element", "[" + Pointer + "]"), ("empty_element", "['']"), ("blank_element", "['   ']") })
                controls.Add(new(field + "_" + name, "  " + field + ": " + value + "\n", "Unsupported", "semantic_shape_unsupported"));
            controls.Add(new(field + "_nested_context", "  m_SavedProperties: {" + field + ": []}\n", "Unsupported", "semantic_shape_unsupported"));
            controls.Add(new(field + "_animation_context", "", "Unsupported", "semantic_shape_unsupported",
                Header.Replace("!u!21 &2100000\nMaterial:", "!u!74 &7400000\nAnimationClip:", StringComparison.Ordinal) + "  " + field + ": []\n", "Assets/Keyword.anim"));
            controls.Add(new(field + "_wrong_class", "", "Unsupported", "strategy_not_registered", Header.Replace("!u!21", "!u!114", StringComparison.Ordinal) + "  " + field + ": []\n"));
            controls.Add(new(field + "_wrong_root", "", "Unsupported", "strategy_not_registered", Header.Replace("Material:", "Other:", StringComparison.Ordinal) + "  " + field + ": []\n"));
        }
        controls.Add(new("both_empty", "  m_ValidKeywords: []\n  m_InvalidKeywords: []\n"));
        controls.Add(new("both_populated", "  m_ValidKeywords: [FOO]\n  m_InvalidKeywords: [BAR]\n"));
        controls.Add(new("legacy_scalar", "  m_ShaderKeywords: FOO BAR\n"));
        controls.Add(new("unknown_root_collection", "  mystery: []\n", "Unsupported", "semantic_shape_unsupported"));
        controls.Add(new("keyword_partial_pointer", "  m_ValidKeywords: [{guid: " + TargetGuid + "}]\n", "Unsupported", "semantic_shape_unsupported"));
        var rows = new List<object>();
        Save(output, "plan.json", controls);
        foreach (var control in controls)
        {
            var text = control.Yaml ?? Header + "  m_Shader: " + Pointer + "\n" + control.Body + "  after: " + Pointer + "\n";
            var identity = Identity(SourceGuid, Hash(text), control.Path);
            var run = Execute(text, control.Path, identity, control.Name);
            var expectedFacts = control.Status == "Complete" ? Golden(text, control.Path) : Array.Empty<P.NormalizedReferenceFact>();
            var passed = run.BaseResult.Status.ToString() == control.Status && run.BaseResult.Reason == control.Reason &&
                run.BaseResult.Identity == identity && run.BaseResult.CanCommit == (control.Status == "Complete") && !run.BaseResult.EnrichmentJobCreated &&
                run.BaseResult.Facts.SequenceEqual(expectedFacts) && run.BaseResult.DeferredSemantics == null &&
                run.ProviderResult.Success == (control.Status == "Complete") &&
                run.Messages.Last().GetType().Name == (control.Status == "Complete" ? "FileCompleted" : "FileFailed");
            Save(output, control.Name + ".json", new { control, yaml = text, identity, expectedFacts, actual = Payload(run), passed });
            rows.Add(new { control.Name, passed, status = run.BaseResult.Status.ToString(), run.BaseResult.Reason });
            Save(output, "generated-result.json", new { complete = false, expected = controls.Count, executed = rows.Count, rows });
            Require(passed, "keyword_control:" + control.Name);
        }
        Save(output, "generated-result.json", new { complete = true, expected = controls.Count, executed = rows.Count, rows });
        var sealedRoot = Environment.GetEnvironmentVariable("RESDB_KEYWORD_SEALED_ROOT");
        if (!string.IsNullOrWhiteSpace(sealedRoot)) RunSealed(output, sealedRoot);
        Console.WriteLine($"Material keyword formal-producer controls: {rows.Count}/{controls.Count}; sealed={(string.IsNullOrWhiteSpace(sealedRoot) ? "not_requested" : "2/2")}");
        return 0;
    }

    private static void RunSealed(string output, string root)
    {
        var oracleBytes = File.ReadAllBytes(Path.Combine(root, "oracle.json"));
        Require(Convert.ToHexString(SHA256.HashData(oracleBytes)).ToLowerInvariant() == OracleHash, "sealed_oracle_drift");
        using var oracle = JsonDocument.Parse(oracleBytes); var document = oracle.RootElement;
        var resources = document.GetProperty("resources").EnumerateArray().ToArray();
        Require(resources.Length == 2, "sealed_resource_count");
        foreach (var resource in resources)
        {
            var guid = Text(resource, "resource_guid"); var path = Text(resource, "logical_path");
            var bytes = File.ReadAllBytes(Path.Combine(root, path)); var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            Require(hash == Text(resource, "source_hash"), "sealed_source_drift");
            var identity = Identity(guid, hash, path);
            Require(identity.StrategyVersion == Text(resource, "strategy_version") && identity.BaseSchemaVersion == Text(resource, "base_schema_version") &&
                identity.EnrichmentSchemaVersion == Text(resource, "enrichment_schema_version"), "sealed_strategy_identity");
            var run = Execute(Encoding.UTF8.GetString(bytes), path, identity, "sealed-" + guid);
            var facts = document.GetProperty("facts").EnumerateArray().Where(item => Text(item, "resource_guid") == guid).Select(item =>
                new P.NormalizedReferenceFact(guid, Text(item, "target_guid"), Relation(Text(item, "relation")),
                    new P.ProviderEvidence(Text(item, "source_path"), SourceDocument(item), Text(item, "field_path"),
                        Number(item, "source_line"), Number(item, "source_column"), Number(item, "target_file_id"), item.GetProperty("serialized_type").GetInt32(), Text(item, "provider")))).ToArray();
            var diagnostics = document.GetProperty("diagnostics").EnumerateArray().Where(item => Text(item, "resource_guid") == guid).Select(item =>
                new P.ReferenceDiagnostic(Text(item, "code"), Relation(Text(item, "relation")), Text(item, "source_path"), SourceDocument(item),
                    Text(item, "field_path"), Number(item, "line"), Number(item, "column"), NullableText(item, "raw_guid"), NullableText(item, "raw_file_id"), NullableText(item, "raw_serialized_type"))).ToArray();
            var deferred = document.GetProperty("deferred_fields").EnumerateArray().Where(item => Text(item, "resource_guid") == guid).Select(item => Text(item, "field_path")).ToArray();
            var actualDeferred = run.BaseResult.DeferredSemantics?.DeferredFields.ToArray() ?? Array.Empty<string>();
            var passed = run.BaseResult.Status == P.UnityYamlBaseStatus.Complete && run.BaseResult.Reason == "complete" && run.BaseResult.CanCommit &&
                !run.BaseResult.EnrichmentJobCreated && run.BaseResult.Identity == identity && run.BaseResult.Facts.SequenceEqual(facts) &&
                run.ObservedFacts.SequenceEqual(facts) && run.Diagnostics.SequenceEqual(diagnostics) && actualDeferred.SequenceEqual(deferred) &&
                (run.BaseResult.DeferredSemantics == null || run.BaseResult.DeferredSemantics.Identity == identity) &&
                run.ProviderResult.Success && run.Messages.Last() is P.FileCompleted;
            Save(output, "sealed-" + Text(resource, "resource_type") + ".json", new { oracle_sha256 = OracleHash, identity, facts, diagnostics, deferred, actual = Payload(run), passed });
            Require(passed, "sealed_formal_mismatch:" + path);
        }
    }

    private static P.UnityYamlSemanticCandidate.Run Execute(string text, string path, P.UnityYamlResourceStrategyIdentity identity, string attempt)
    {
        using var source = new StringReader(text);
        return P.UnityYamlFormalBaseProducer.Execute(source, path, identity, attempt, new(1, 1_000_000), CancellationToken.None);
    }
    private static object Payload(P.UnityYamlSemanticCandidate.Run run) => new { run.BaseResult, run.ProviderResult, run.ObservedFacts, run.Diagnostics, messages = run.Messages.Cast<object>().ToArray() };
    private static P.NormalizedReferenceFact[] Golden(string text, string path)
    {
        var positions = text.Split('\n').Select((line, index) => (line, index)).Where(item => item.line.Contains(TargetGuid, StringComparison.Ordinal)).ToArray();
        Require(positions.Length == 2, "generated_golden_count");
        return positions.Select((item, ordinal) => new P.NormalizedReferenceFact(SourceGuid, TargetGuid,
            ordinal == 0 ? P.ReferenceRelation.MaterialShader : P.ReferenceRelation.SerializedReference,
            new(path, new(0, 21, 2100000, false), ordinal == 0 ? "Material.m_Shader" : "Material.after", item.index + 1,
                item.line.IndexOf(TargetGuid, StringComparison.Ordinal) + 1, 1, 3, "unity_yaml_v1"))).ToArray();
    }
    private static P.UnityYamlResourceStrategyIdentity Identity(string guid, string hash, string path) => new(guid, hash, Epoch,
        path.EndsWith(".mat", StringComparison.Ordinal) ? "material-base-v1" : "animation-base-v1", "resdb-base-facts-v1", "resdb-enrichment-facts-v1");
    private static P.SourceDocumentIdentity SourceDocument(JsonElement item)
    {
        var source = item.GetProperty("source_document");
        return new(source.GetProperty("document_index").GetInt32(), Number(source, "class_id"), Number(source, "anchor"), source.GetProperty("stripped").GetBoolean());
    }
    private static P.ReferenceRelation Relation(string value) => value switch { "MaterialShader" => P.ReferenceRelation.MaterialShader, "SerializedReference" or "serialized_reference" => P.ReferenceRelation.SerializedReference, "prefab_source" => P.ReferenceRelation.PrefabSource, _ => throw new InvalidDataException("unknown_oracle_relation") };
    private static string Text(JsonElement item, string field) => item.GetProperty(field).GetString() ?? throw new InvalidDataException("null_oracle_string");
    private static string? NullableText(JsonElement item, string field) => item.GetProperty(field).GetString();
    private static long Number(JsonElement item, string field) => long.Parse(Text(item, field), CultureInfo.InvariantCulture);
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    private static void Save(string output, string file, object value) => File.WriteAllText(Path.Combine(output, file), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
#endif
