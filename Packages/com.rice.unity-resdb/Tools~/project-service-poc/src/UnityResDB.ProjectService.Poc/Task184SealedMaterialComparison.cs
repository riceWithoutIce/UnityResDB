#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using P = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class Task184SealedMaterialComparison
{
    internal const string LogicalPath = "Assets/Task184/kun_mat.mat";
    internal static readonly P.FactBatchLimits Limits = new(1, 1_000_000);
    internal sealed record Execution(P.UnityYamlProviderRunResult Provider,
        IReadOnlyList<P.ProviderFileMessage> Messages, IReadOnlyList<P.ReferenceDiagnostic> Diagnostics,
        P.UnityYamlBaseParseResult Base, IReadOnlyList<P.NormalizedReferenceFact> ObservedFacts);
    internal sealed record Difference(string Collection, int? Index, string Member, object? Expected, object? Actual);
    internal sealed record Check(bool Passed, string Reason, Difference? Difference = null);
    internal sealed record DeferredExpectation(P.UnityYamlResourceStrategyIdentity Identity, string[] OrderedPaths);
    internal sealed record InputExpectation(long AssetBytes, string AssetHash, long MetaBytes, string MetaHash,
        string Guid, string StrategyVersion, string BaseSchemaVersion, string EnrichmentSchemaVersion, string[] OrderedPaths);
    internal sealed record Outcome(string Status, string? Reason, int DefaultCalls, int CandidateCalls,
        Execution? Default, Execution? Candidate, Check? Comparison);
    private sealed record FileSeal(long Bytes, string Sha256, long LastWriteUtcTicks);

    // Shared by real default/candidate calls and by generated delegate controls.
    internal static Outcome ExecutePair(Func<CancellationToken, Execution> first, Func<CancellationToken, Execution> second,
        P.UnityYamlResourceStrategyIdentity identity, DeferredExpectation deferred, Task182RunControl control,
        Action<string, Execution> persist, TimeSpan? perCall = null)
    {
        var defaultCalls = 0; var candidateCalls = 0;
        Execution? a = null; Execution? b = null;
        var cap = perCall ?? TimeSpan.FromSeconds(280);
        try
        {
            using (var call = control.LinkCall(cap))
            {
                defaultCalls++;
                a = first(call.Token);
                persist("default", a);
                control.ObserveCall(call);
            }
            var valid = Validate(a, identity);
            if (!valid.Passed || !a.Provider.Success || control.IsCancellationRequested)
                return new("DEFAULT_NOT_COMPLETE", control.Reason ?? valid.Reason, defaultCalls, 0, a, null, valid);
            using (var call = control.LinkCall(cap))
            {
                candidateCalls++;
                b = second(call.Token);
                persist("candidate", b);
                control.ObserveCall(call);
            }
            if (control.IsCancellationRequested)
                return new("CANCELLED", control.Reason, defaultCalls, candidateCalls, a, b, null);
            var comparison = Compare(a, b, identity, deferred);
            return new(comparison.Passed ? "PASS" : "DIFFERENCE", comparison.Reason, defaultCalls, candidateCalls, a, b, comparison);
        }
        catch (OperationCanceledException error)
        {
            control.Cancel(control.Reason ?? "call_cancelled");
            return new("CANCELLED", error.Message, defaultCalls, candidateCalls, a, b, null);
        }
        catch (Exception error) { return new("FIRST_FAILURE_STOPPED", error.ToString(), defaultCalls, candidateCalls, a, b, null); }
    }

    internal static Check Validate(Execution value, P.UnityYamlResourceStrategyIdentity identity)
    {
        P.ProviderAttemptTerminal? terminal = null;
        try
        {
            var validator = new P.ProviderAttemptLifecycleValidator(Limits);
            foreach (var message in value.Messages) terminal = validator.Accept(message) ?? terminal;
        }
        catch (P.ProviderContractException error) { return new(false, error.Code); }
        if (terminal == null) return new(false, "provider_terminal_missing");
        var started = value.Messages.OfType<P.FileStarted>().Single();
        if (started.SourceGuid != identity.ResourceGuid || started.Provider != "unity_yaml_v1" ||
            started.RegistryVersion != P.UnityYamlExtensionRegistry.RegistryVersion)
            return new(false, "provider_started_binding");
        if (value.Provider.Success != terminal.CanCommit) return new(false, "provider_terminal_success");
        if (!value.Provider.Success)
        {
            if (value.Base.CanCommit || value.Base.EnrichmentJobCreated || value.Base.DeferredSemantics != null)
                return new(false, "failed_result_admission");
            return new(true, "closed_failure:" + value.Base.Status + ":" + value.Base.Reason);
        }
        var facts = value.Messages.OfType<P.FactBatchProduced>().SelectMany(x => x.Batch.Facts).ToArray();
        if (value.Provider.FactCount != facts.Length)
            return new(false, "provider_fact_count", new("Counts", null, "FactCount", facts.Length, value.Provider.FactCount));
        if (value.Provider.DiagnosticCount != value.Diagnostics.Count)
            return new(false, "provider_diagnostic_count", new("Counts", null, "DiagnosticCount", value.Diagnostics.Count, value.Provider.DiagnosticCount));
        if (value.Provider.OccurrenceCount != facts.Length + value.Diagnostics.Count)
            return new(false, "provider_occurrence_count", new("Counts", null, "OccurrenceCount", facts.Length + value.Diagnostics.Count, value.Provider.OccurrenceCount));
        var difference = FirstDifference(facts, value.Base.Facts, "BaseFacts") ?? FirstDifference(facts, value.ObservedFacts, "ObservedFacts");
        if (difference != null) return new(false, "fact_projection", difference);
        if (value.Base.Identity != identity) return new(false, "base_identity", FirstDifference(identity, value.Base.Identity, "BaseIdentity"));
        if (value.Base.Status != P.UnityYamlBaseStatus.Complete || value.Base.Reason != "complete" || !value.Base.CanCommit || value.Base.EnrichmentJobCreated)
            return new(false, "base_not_complete");
        return new(true, "complete");
    }

    internal static Check Compare(Execution first, Execution second, P.UnityYamlResourceStrategyIdentity identity, DeferredExpectation expected)
    {
        var a = Validate(first, identity); if (!a.Passed) return a;
        var b = Validate(second, identity); if (!b.Passed) return b;
        if (!first.Provider.Success || !second.Provider.Success) return new(false, "provider_not_complete");
        var difference = FirstDifference(first.Base.Facts, second.Base.Facts, "Facts") ??
            FirstDifference(first.Diagnostics, second.Diagnostics, "Diagnostics") ??
            FirstDifference(first.Provider.OccurrenceCount, second.Provider.OccurrenceCount, "OccurrenceCount");
        if (difference != null) return new(false, "semantic_difference", difference);
        return CheckDeferred(second.Base.DeferredSemantics, expected);
    }

    internal static Check CheckDeferred(P.DeferredSemanticDescriptor? actual, DeferredExpectation expected)
    {
        expected.Identity.Validate();
        if (expected.OrderedPaths.Distinct(StringComparer.Ordinal).Count() != expected.OrderedPaths.Length ||
            expected.OrderedPaths.Any(path => !Regex.IsMatch(path, @"^document\[\d+\]/object\[-?\d+:-?\d+\]/Material\.\S+$")))
            return new(false, "expected_deferred_paths_invalid");
        if (expected.OrderedPaths.Length == 0)
            return actual == null ? new(true, "empty_deferred") : new(false, "unexpected_deferred_descriptor");
        if (actual == null) return new(false, "deferred_descriptor_missing");
        var difference = FirstDifference(expected.Identity, actual.Identity, "DeferredIdentity") ??
            FirstDifference(expected.OrderedPaths, actual.DeferredFields, "DeferredFields");
        return difference == null ? new(true, "match") : new(false, "deferred_difference", difference);
    }

    // JSON is a typed field projection here, never the equality oracle: descend
    // to the first differing member and retain both original scalar values.
    internal static Difference? FirstDifference(object? expected, object? actual, string collection) =>
        DifferenceAt(JsonSerializer.SerializeToElement(expected), JsonSerializer.SerializeToElement(actual), collection, null, "");
    private static Difference? DifferenceAt(JsonElement a, JsonElement b, string collection, int? index, string member)
    {
        if (a.ValueKind != b.ValueKind) return new(collection, index, member, a.Clone(), b.Clone());
        if (a.ValueKind == JsonValueKind.Array)
        {
            var x = a.EnumerateArray().ToArray(); var y = b.EnumerateArray().ToArray();
            for (var i = 0; i < Math.Min(x.Length, y.Length); i++)
            {
                var diff = DifferenceAt(x[i], y[i], collection, index ?? i, member + "[" + i + "]");
                if (diff != null) return diff;
            }
            return x.Length == y.Length ? null : new(collection, index, member + ".Count", x.Length, y.Length);
        }
        if (a.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in a.EnumerateObject())
            {
                if (!b.TryGetProperty(property.Name, out var right)) return new(collection, index, member + "." + property.Name, property.Value.Clone(), null);
                var diff = DifferenceAt(property.Value, right, collection, index, member + "." + property.Name);
                if (diff != null) return diff;
            }
            foreach (var property in b.EnumerateObject())
                if (!a.TryGetProperty(property.Name, out _)) return new(collection, index, member + "." + property.Name, null, property.Value.Clone());
            return null;
        }
        return a.GetRawText() == b.GetRawText() ? null : new(collection, index, member, a.Clone(), b.Clone());
    }

    public static int Run(ProjectServicePaths paths)
    {
        var runId = Path.GetFileName(paths.RunRoot);
        if (Env("RESDB_TASK184_REAL_ADMISSION") != runId) throw new InvalidOperationException("task184_real_sample_not_admitted");
        var root = Path.Combine(paths.RunRoot, "task184"); paths.AssertOwned(root); Directory.CreateDirectory(root);
        var asset = Path.GetFullPath(Env("RESDB_TASK184_INPUT_ASSET"));
        var meta = Path.GetFullPath(Env("RESDB_TASK184_INPUT_META"));
        var expectationPath = Path.GetFullPath(Env("RESDB_TASK184_EXPECTED_INPUT"));
        var expected = JsonSerializer.Deserialize<InputExpectation>(File.ReadAllText(expectationPath)) ?? throw new InvalidOperationException("expected_input_missing");
        if (!expected.OrderedPaths.SequenceEqual(new[] {
            "document[0]/object[21:2100000]/Material.m_SavedProperties.m_Floats",
            "document[0]/object[21:2100000]/Material.m_SavedProperties.m_Colors" }))
            throw new InvalidOperationException("material_independent_deferred_paths");
        using (File.Open(Path.Combine(root, "invocation.marker"), FileMode.CreateNew, FileAccess.Write)) { }
        if (expected.AssetBytes != 821 || expected.AssetHash != "db9fb5c4639f50dd8701e526148fb90e2e7420640f9ad908034e2d3a7ec8f1ba" ||
            expected.MetaBytes != 188 || expected.MetaHash != "2dff159d91be488ef24e00496a9b085e39d5d072fff0962d551f26aca3a23819" ||
            expected.Guid != "182f5a4ec022cfe479726743102b2172") throw new InvalidOperationException("unique_sealed_input_expectation");
        var before = Seal(asset); var metaBefore = Seal(meta);
        if (before.Bytes != expected.AssetBytes || before.Sha256 != expected.AssetHash || metaBefore.Bytes != expected.MetaBytes || metaBefore.Sha256 != expected.MetaHash)
            throw new InvalidOperationException("input_binding_mismatch");
        var guid = Regex.Match(File.ReadAllText(meta), @"(?m)^guid:\s*([0-9a-f]{32})\s*$").Groups[1].Value;
        if (guid != expected.Guid) throw new InvalidOperationException("input_guid_mismatch");
        var identity = new P.UnityYamlResourceStrategyIdentity(guid, before.Sha256, Env("RESDB_TASK184_BUILD_EPOCH"),
            expected.StrategyVersion, expected.BaseSchemaVersion, expected.EnrichmentSchemaVersion);
        identity.Validate();
        var deferred = new DeferredExpectation(identity, expected.OrderedPaths);
        var lookup = P.UnityYamlResourceStrategyRegistry.CreateDefault().Lookup(LogicalPath, 21, "Material");
        using var control = Task182RunControl.FromEnvironment(runId, root);
        Task182Evidence.WriteNew(root, "plan.json", new { run_id = runId, identity, deferred, input_expectation_sha256 = Seal(expectationPath).Sha256,
            asset = before, meta = metaBefore, expected_provider_calls = 2, imported = 0 });
        Task182Evidence.WriteNew(root, "input-before.json", new { asset = before, meta = metaBefore, guid });
        var outcome = ExecutePair(token =>
        {
            VerifySeal(asset, before); VerifySeal(meta, metaBefore);
            var messages = new List<P.ProviderFileMessage>(); var diagnostics = new List<P.ReferenceDiagnostic>();
            using var reader = Open(asset);
            var result = new P.UnityYamlReferenceProvider().Execute(reader, "task184-default", LogicalPath, guid, Limits, messages.Add, diagnostics.Add, token, null);
            var adapted = P.UnityYamlBaseResultAdapter.Adapt(lookup, identity, identity, result, messages, Limits);
            return new(result, messages, diagnostics, adapted, messages.OfType<P.FactBatchProduced>().SelectMany(x => x.Batch.Facts).ToArray());
        }, token =>
        {
            VerifySeal(asset, before); VerifySeal(meta, metaBefore);
            using var reader = Open(asset);
            var result = P.UnityYamlSemanticCandidate.Execute(reader, LogicalPath, identity, identity, token);
            return new(result.ProviderResult, result.Messages, result.Diagnostics, result.BaseResult, result.ObservedFacts);
        }, identity, deferred, control, (name, value) =>
        {
            Task182Evidence.WriteNew(root, name + ".raw.json", Raw(value));
            Task182Evidence.WriteNew(root, name + ".lifecycle.json", Validate(value, identity));
            VerifySeal(asset, before); VerifySeal(meta, metaBefore);
            var afterGuid = Regex.Match(File.ReadAllText(meta), @"(?m)^guid:\s*([0-9a-f]{32})\s*$").Groups[1].Value;
            if (afterGuid != guid) throw new InvalidOperationException("meta_guid_drift");
            Task182Evidence.WriteNew(root, name + ".input-after.json", new { asset = Seal(asset), meta = Seal(meta), guid = afterGuid });
        });
        Task182Evidence.WriteNew(root, "comparison.json", outcome);
        Task182Evidence.WriteNew(root, "receipt.json", new { run_id = runId, outcome.Status, outcome.Reason,
            executed = outcome.DefaultCalls + outcome.CandidateCalls, imported = 0, pending = outcome.CandidateCalls == 0 ? new[] { "candidate" } : Array.Empty<string>(),
            cancellation = control.Reason, historical_reference_used = false, historical_reference_count = 0 });
        return outcome.Status == "PASS" ? 0 : 1;
    }
    public static int Supervise(string planPath, string root)
    {
        using var plan = JsonDocument.Parse(File.ReadAllText(planPath));
        var runId = plan.RootElement.GetProperty("run_id").GetString()!;
        var project = Env("RESDB_TASK184_PROJECT_ROOT");
        var start = Task182ProcessControl.StartInfo("focused-task184-material-real", new[] { "--project-root", project, "--run-id", runId });
        var receipt = Task182ProcessControl.Observe(start, runId, root, new(570000, 585000, 600000, 15000));
        var work = Path.Combine(project, "Library", "ResDB", "poc", "project-service-v1", "runs", runId, "task184");
        if (receipt.OutputsClosed && Directory.Exists(work))
        {
            foreach (var file in Directory.GetFiles(work)) File.Copy(file, Path.Combine(root, Path.GetFileName(file)), false);
        }
        return receipt.CanAdmit ? 0 : 1;
    }
    public static int Controls(ProjectServicePaths paths)
    {
        var output = Env("RESDB_SEMANTIC_EVIDENCE");
        const string guid = "0123456789abcdef0123456789abcdef";
        const string yaml = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n  m_Shader: {fileID: 1, guid: fedcba9876543210fedcba9876543210, type: 3}\n  stringTagMap: {}\n  disabledShaderPasses: []\n  m_SavedProperties: {m_TexEnvs: [{_MainTex: {m_Texture: {fileID: 2, guid: 1123456789abcdef0123456789abcdef, type: 3}}}], m_Floats: [{_Cutoff: 0.5}], m_Colors: [{_Color: {r: 1, g: 1, b: 1, a: 1}}]}\n  m_BuildTextureStacks: []\n";
        var identity = new P.UnityYamlResourceStrategyIdentity(guid, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(yaml))).ToLowerInvariant(),
            "123e4567-e89b-42d3-a456-426614174000", "material-base-v1", "resdb-base-facts-v1", "resdb-enrichment-facts-v1");
        var deferred = new DeferredExpectation(identity, new[] {
            "document[0]/object[21:2100000]/Material.m_SavedProperties.m_Floats",
            "document[0]/object[21:2100000]/Material.m_SavedProperties.m_Colors" });
        using var control = Task182RunControl.FromEnvironment("task184-generated", output);
        var outcome = ExecutePair(token =>
        {
            var messages = new List<P.ProviderFileMessage>(); var diagnostics = new List<P.ReferenceDiagnostic>();
            var provider = new P.UnityYamlReferenceProvider().Execute(new StringReader(yaml), "generated-material-default", LogicalPath, guid, Limits, messages.Add, diagnostics.Add, token, null);
            var lookup = P.UnityYamlResourceStrategyRegistry.CreateDefault().Lookup(LogicalPath, 21, "Material");
            var adapted = P.UnityYamlBaseResultAdapter.Adapt(lookup, identity, identity, provider, messages, Limits);
            return new(provider, messages, diagnostics, adapted, messages.OfType<P.FactBatchProduced>().SelectMany(x => x.Batch.Facts).ToArray());
        }, token =>
        {
            var run = P.UnityYamlSemanticCandidate.Execute(new StringReader(yaml), LogicalPath, identity, identity, token);
            return new(run.ProviderResult, run.Messages, run.Diagnostics, run.BaseResult, run.ObservedFacts);
        }, identity, deferred, control, (name, value) => Task182Evidence.WriteNew(output, name + ".raw.json", Raw(value)));
        var checks = new List<object>();
        void Require(string name, bool ok) { checks.Add(new { name, passed = ok }); if (!ok) throw new InvalidOperationException(name); }
        Require("material_pair_complete", outcome.Status == "PASS" && outcome.DefaultCalls == 1 && outcome.CandidateCalls == 1);
        Require("external_facts_retained", outcome.Candidate!.Base.Facts.Count == 2);
        Require("animation_deferred_rejected", !CheckDeferred(outcome.Candidate.Base.DeferredSemantics,
            new(identity, new[] { "document[0]/object[74:1]/AnimationClip.m_Curve" })).Passed);
        Require("wrong_order_rejected", !CheckDeferred(outcome.Candidate.Base.DeferredSemantics, new(identity, deferred.OrderedPaths.Reverse().ToArray())).Passed);
        Require("missing_deferred_rejected", !CheckDeferred(null, deferred).Passed);
        var candidateCalls = 0;
        var failure = outcome.Default! with { Provider = outcome.Default.Provider with { Success = false } };
        var gated = ExecutePair(_ => failure, _ => { candidateCalls++; return outcome.Candidate; }, identity, deferred, control, (_, _) => { });
        Require("default_failure_gates_candidate", gated.CandidateCalls == 0 && candidateCalls == 0);
        Task182Evidence.WriteNew(output, "task184-controls.json", new { status = "PASS", passed = checks.Count, checks, provider_calls = 2, real_sample_reads = 0, outcome });
        _ = paths; return 0;
    }
    internal static object Raw(Execution value) => new { value.Provider, messages = value.Messages.Cast<object>().ToArray(), value.Diagnostics,
        base_result = value.Base, value.ObservedFacts };
    internal static string Env(string key) => Environment.GetEnvironmentVariable(key) is { Length: > 0 } value ? value : throw new InvalidOperationException(key + "_missing");
    private static StreamReader Open(string path) => new(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read));
    private static FileSeal Seal(string path)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length > 4_294_967_296L || (info.Attributes & FileAttributes.ReparsePoint) != 0) throw new InvalidOperationException("input_path_or_size");
        for (var directory = info.Directory; directory != null; directory = directory.Parent)
            if ((directory.Attributes & FileAttributes.ReparsePoint) != 0) throw new InvalidOperationException("input_reparse_boundary");
        using var file = info.OpenRead();
        return new(info.Length, Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant(), info.LastWriteTimeUtc.Ticks);
    }
    private static void VerifySeal(string path, FileSeal seal) { if (Seal(path) != seal) throw new InvalidOperationException("input_changed"); }
}

#endif
