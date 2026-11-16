using System.Text.Json;
using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class ResourceStrategyRegistryContractTests
{
    private const string ResourceGuid = "0123456789abcdef0123456789abcdef";
    private const string SourceHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
    private const string Epoch = "123e4567-e89b-42d3-a456-426614174000";

    public static int Run(ProjectServicePaths paths)
    {
        var completed = new List<string>();
        RunCase("registered_and_unknown_are_distinct", RegisteredAndUnknown);
        completed.Add("registered_and_unknown_are_distinct");
        RunCase("duplicate_registration_is_rejected", DuplicateRegistration);
        completed.Add("duplicate_registration_is_rejected");
        RunCase("identity_round_trip_and_drift", IdentityRoundTripAndDrift);
        completed.Add("identity_round_trip_and_drift");
        RunCase("cancellation_is_not_unsupported", CancellationIsNotUnsupported);
        completed.Add("cancellation_is_not_unsupported");

        paths.AssertOwned(paths.RunRoot);
        Directory.CreateDirectory(paths.RunRoot);
        File.WriteAllText(
            Path.Combine(paths.RunRoot, "resource-strategy-registry.json"),
            JsonSerializer.Serialize(new
            {
                schema = "unity-resdb-resource-strategy-registry-v1",
                repository_identity = Env("REPOSITORY_IDENTITY"),
                source_snapshot_sha256 = Env("SOURCE_SHA256"),
                harness_build_sha256 = Env("HARNESS_BUILD_SHA256"),
                production_build_sha256 = Env("PRODUCTION_BUILD_SHA256"),
                expected_case_count = 4,
                completed_case_names = completed,
                no_profile_selector_change = true,
                no_production_routing_change = true,
                claim = "explicit registry and identity contract only; no parser or FullBuild claim"
            }));
        Console.WriteLine($"Resource strategy registry fixtures: {completed.Count}/4");
        return 0;
    }

    private static string Env(string suffix) =>
        Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_" + suffix) ?? "unavailable";

    private static void RunCase(string name, Action test)
    {
        Console.WriteLine("RESOURCE_STRATEGY_REGISTRY|" + name + "|starting");
        test();
        Console.WriteLine("RESOURCE_STRATEGY_REGISTRY|" + name + "|passed");
    }

    private static void RegisteredAndUnknown()
    {
        var registry = Provider.UnityYamlResourceStrategyRegistry.CreateDefault();
        var animation = registry.Lookup("Assets/Test.anim", 74, "AnimationClip");
        Require(animation.IsRegistered && animation.Reason == "registered" &&
            animation.Descriptor is { ResourceType: "Animation", ParserMode: "BaseThenEnrich" },
            "Animation strategy was not registered.");

        var material = registry.Lookup("Assets/Test.mat", 21, "Material");
        Require(material.IsRegistered && material.Descriptor is { ResourceType: "Material" },
            "Material strategy was not registered.");

        var unknown = registry.Lookup("Assets/Test.asset", 114, "MonoBehaviour");
        Require(!unknown.IsRegistered && unknown.Status == Provider.UnityYamlResourceStrategyLookupStatus.Unsupported &&
            unknown.Reason == "strategy_not_registered" && unknown.Descriptor == null,
            "Unknown resource was admitted by the explicit registry.");

        // Existing compatibility selection remains independent and still uses Default.
        Require(Provider.UnityYamlResourceProfileSelector.Select(
            "Assets/Test.asset", 114, "MonoBehaviour") == Provider.UnityYamlResourceProfile.Default,
            "Existing profile selector behavior changed at the registry boundary.");

        var repeated = registry.Lookup("Assets/Test.asset", 114, "MonoBehaviour");
        Require(repeated.Reason == unknown.Reason, "Unknown strategy reason was not stable.");
    }

    private static void DuplicateRegistration()
    {
        var descriptor = new Provider.UnityYamlResourceStrategyDescriptor(
            "Animation", 74, "AnimationClip", ".anim", "animation-base-v1", "BaseThenEnrich",
            "resdb-base-facts-v1", "resdb-enrichment-facts-v1");
        var failed = false;
        try { _ = new Provider.UnityYamlResourceStrategyRegistry(new[] { descriptor, descriptor }); }
        catch (InvalidOperationException error) { failed = error.Message == "strategy_registry_duplicate"; }
        Require(failed, "Duplicate registry admission was not rejected.");

        var ambiguous = new Provider.UnityYamlResourceStrategyRegistry(new[]
        {
            descriptor,
            new Provider.UnityYamlResourceStrategyDescriptor(
                "AnimationAlias", 74, "AnimationClip", ".anim", "animation-base-v2", "BaseThenEnrich",
                "resdb-base-facts-v2", "resdb-enrichment-facts-v2")
        });
        var lookup = ambiguous.Lookup("Assets/Test.anim", 74, "AnimationClip");
        Require(!lookup.IsRegistered && lookup.Reason == "strategy_ambiguous",
            "Ambiguous registry lookup was silently admitted.");
    }

    private static void IdentityRoundTripAndDrift()
    {
        var identity = new Provider.UnityYamlResourceStrategyIdentity(
            ResourceGuid, SourceHash, Epoch, "animation-base-v1", "resdb-base-facts-v1",
            "resdb-enrichment-facts-v1");
        identity.Validate();
        var json = identity.ToCanonicalJson();
        var roundTrip = JsonSerializer.Deserialize<Provider.UnityYamlResourceStrategyIdentity>(json);
        Require(roundTrip == identity && roundTrip!.CanonicalKey == identity.CanonicalKey,
            "Identity JSON round-trip was not deterministic.");

        var sourceDrift = identity with { SourceHash = new string('f', 64) };
        Require(!sourceDrift.TryValidateAgainst(identity, out var sourceReason) &&
            sourceReason == "source_hash_drift", "Source hash drift was accepted.");
        var schemaDrift = identity with { BaseSchemaVersion = "resdb-base-facts-v2" };
        Require(!schemaDrift.TryValidateAgainst(identity, out var schemaReason) &&
            schemaReason == "base_schema_version_drift", "Base schema drift was accepted.");
        var epochDrift = identity with { BuildEpoch = "223e4567-e89b-42d3-a456-426614174000" };
        Require(!epochDrift.TryValidateAgainst(identity, out var epochReason) &&
            epochReason == "build_epoch_drift", "Build epoch drift was accepted.");
    }

    private static void CancellationIsNotUnsupported()
    {
        var registry = Provider.UnityYamlResourceStrategyRegistry.CreateDefault();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var cancelled = false;
        try { _ = registry.Lookup("Assets/Test.anim", 74, "AnimationClip", cancellation.Token); }
        catch (OperationCanceledException) { cancelled = true; }
        Require(cancelled, "Cancelled registry lookup was converted to Unsupported.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
