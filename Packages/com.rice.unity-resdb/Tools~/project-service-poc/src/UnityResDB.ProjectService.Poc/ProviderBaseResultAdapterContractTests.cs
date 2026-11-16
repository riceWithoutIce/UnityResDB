using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class ProviderBaseResultAdapterContractTests
{
    private const string SourceGuid = "0123456789abcdef0123456789abcdef";
    private const string TargetGuid = "fedcba9876543210fedcba9876543210";
    private const string SourceHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
    private const string Epoch = "123e4567-e89b-42d3-a456-426614174000";
    private static readonly Provider.FactBatchLimits Limits = new(256, 1_000_000);

    public static int Run(ProjectServicePaths paths)
    {
        var completed = new List<string>();
        RunCase("complete_preserves_facts_and_defers_without_job", () => Complete(paths));
        completed.Add("complete_preserves_facts_and_defers_without_job");
        RunCase("provider_failure_is_invalid", ProviderFailure);
        completed.Add("provider_failure_is_invalid");
        RunCase("cancellation_is_incomplete", Cancellation);
        completed.Add("cancellation_is_incomplete");
        RunCase("unknown_strategy_is_unsupported", UnknownStrategy);
        completed.Add("unknown_strategy_is_unsupported");
        RunCase("identity_drift_is_incomplete", IdentityDrift);
        completed.Add("identity_drift_is_incomplete");

        paths.AssertOwned(paths.RunRoot);
        Directory.CreateDirectory(paths.RunRoot);
        File.WriteAllText(Path.Combine(paths.RunRoot, "provider-base-result-adapter.json"),
            System.Text.Json.JsonSerializer.Serialize(new
            {
                schema = "unity-resdb-provider-base-result-adapter-v1",
                repository_identity = Env("REPOSITORY_IDENTITY"),
                source_snapshot_sha256 = Env("SOURCE_SHA256"),
                harness_build_sha256 = Env("HARNESS_BUILD_SHA256"),
                production_build_sha256 = Env("PRODUCTION_BUILD_SHA256"),
                expected_case_count = 5,
                completed_case_names = completed,
                no_enrichment_job = true,
                no_production_routing_change = true,
                claim = "Provider BaseResult adapter contract only; no snapshot or FullBuild claim"
            }));
        Console.WriteLine($"Provider BaseResult adapter fixtures: {completed.Count}/5");
        return 0;
    }

    private static string Env(string suffix) =>
        Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_" + suffix) ?? "unavailable";

    private static void RunCase(string name, Action test)
    {
        Console.WriteLine("PROVIDER_BASE_RESULT_ADAPTER|" + name + "|starting");
        test();
        Console.WriteLine("PROVIDER_BASE_RESULT_ADAPTER|" + name + "|passed");
    }

    private static void Complete(ProjectServicePaths paths)
    {
        var yaml = Header() + "  m_Name: clip\n" +
            "  m_PPtrCurves:\n  - curve:\n    - time: 0\n" +
            "      value: {fileID: 1, guid: " + TargetGuid + ", type: 3}\n";
        var run = Execute(yaml, "Assets/Test.anim", SourceGuid, CancellationToken.None);
        var expectedIdentity = Identity();
        var lookup = Provider.UnityYamlResourceStrategyRegistry.CreateDefault()
            .Lookup("Assets/Test.anim", 74, "AnimationClip");
        var result = Provider.UnityYamlBaseResultAdapter.Adapt(
            lookup, expectedIdentity, expectedIdentity, run.Result, run.Messages, Limits);
        Require(result is { IsComplete: true, Status: Provider.UnityYamlBaseStatus.Complete,
            Reason: "complete", EnrichmentJobCreated: false, DeferredSemantics: not null },
            "Complete provider run did not produce a committable base result.");
        Require(result.Facts.Count == 1 && run.Facts.SequenceEqual(result.Facts),
            "Base adapter changed Fact order or content.");
        Require(result.DeferredSemantics!.Identity == expectedIdentity,
            "Deferred descriptor identity was not bound to the base identity.");
        result.DeferredSemantics.Validate();
        _ = paths;
    }

    private static void ProviderFailure()
    {
        var run = Execute(Header() + "  m_Name: [\n", "Assets/Test.anim", SourceGuid, CancellationToken.None);
        var result = Adapt(run, "Assets/Test.anim", 74, "AnimationClip", Identity());
        Require(result.Status == Provider.UnityYamlBaseStatus.Invalid && !result.CanCommit &&
            result.Reason == "yaml_syntax_error" && !result.EnrichmentJobCreated,
            "Provider syntax failure was not invalid and non-committable.");
    }

    private static void Cancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var run = Execute(Header() + "  m_Name: clip\n", "Assets/Test.anim", SourceGuid, cancellation.Token,
            cancelOnStart: true, cancellation: cancellation);
        var result = Adapt(run, "Assets/Test.anim", 74, "AnimationClip", Identity());
        Require(result.Status == Provider.UnityYamlBaseStatus.Incomplete && !result.CanCommit &&
            result.Reason == "cancelled" && !result.EnrichmentJobCreated,
            "Cancellation was not incomplete and non-committable.");
    }

    private static void UnknownStrategy()
    {
        var run = Execute(Header(114, "MonoBehaviour") + "  m_Name: script\n",
            "Assets/Test.asset", SourceGuid, CancellationToken.None);
        var result = Adapt(run, "Assets/Test.asset", 114, "MonoBehaviour", Identity());
        Require(result.Status == Provider.UnityYamlBaseStatus.Unsupported && !result.CanCommit &&
            result.Reason == "strategy_not_registered" && result.Facts.Count == 0 &&
            !result.EnrichmentJobCreated,
            "Unknown strategy was admitted or fabricated enrichment input.");
    }

    private static void IdentityDrift()
    {
        var run = Execute(Header() + "  m_Name: clip\n", "Assets/Test.anim", SourceGuid, CancellationToken.None);
        var current = Identity() with { SourceHash = new string('f', 64) };
        var result = Adapt(run, "Assets/Test.anim", 74, "AnimationClip", current, Identity());
        Require(result.Status == Provider.UnityYamlBaseStatus.Incomplete && !result.CanCommit &&
            result.Reason == "source_hash_drift" && !result.EnrichmentJobCreated,
            "Source identity drift was accepted by the BaseResult adapter.");
    }

    private static Provider.UnityYamlBaseParseResult Adapt(
        (Provider.UnityYamlProviderRunResult Result, List<Provider.ProviderFileMessage> Messages,
            Provider.NormalizedReferenceFact[] Facts) run,
        string path, long classId, string root, Provider.UnityYamlResourceStrategyIdentity identity,
        Provider.UnityYamlResourceStrategyIdentity? expected = null)
    {
        var lookup = Provider.UnityYamlResourceStrategyRegistry.CreateDefault().Lookup(path, classId, root);
        return Provider.UnityYamlBaseResultAdapter.Adapt(
            lookup, identity, expected ?? identity, run.Result, run.Messages, Limits);
    }

    private static (Provider.UnityYamlProviderRunResult Result, List<Provider.ProviderFileMessage> Messages,
        Provider.NormalizedReferenceFact[] Facts) Execute(
        string yaml, string path, string sourceGuid, CancellationToken token,
        bool cancelOnStart = false, CancellationTokenSource? cancellation = null)
    {
        var messages = new List<Provider.ProviderFileMessage>();
        var facts = new List<Provider.NormalizedReferenceFact>();
        var result = new Provider.UnityYamlReferenceProvider().Execute(
            new StringReader(yaml), "adapter-attempt", path, sourceGuid, Limits,
            message =>
            {
                messages.Add(message);
                if (message is Provider.FactBatchProduced produced) facts.AddRange(produced.Batch.Facts);
                if (cancelOnStart && message is Provider.FileStarted) cancellation!.Cancel();
            }, null, token);
        return (result, messages, facts.ToArray());
    }

    private static Provider.UnityYamlResourceStrategyIdentity Identity() =>
        new(SourceGuid, SourceHash, Epoch, "animation-base-v1", "resdb-base-facts-v1", "resdb-enrichment-facts-v1");

    private static string Header(long classId = 74, string root = "AnimationClip") =>
        $"%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!{classId} &{classId}000000\n{root}:\n";

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
