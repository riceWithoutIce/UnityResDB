#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

internal static class PreparationWriterContractTests
{
    public const int ExpectedPrimaryCount = 22;
    private static readonly Dictionary<string, object> Evidence = new(StringComparer.Ordinal);

    public static void Observe(string name, object value)
    {
        Evidence.Add(name, value);
        Console.WriteLine("PREPARATION_WRITER_OBSERVED|" + name + "|" + JsonSerializer.Serialize(value));
    }

    public static void Save(ProjectServicePaths paths, string kind, IReadOnlyList<ContractFixtureResult> results, int expected)
    {
        var record = new
        {
            schema = "unity-resdb-preparation-writer-" + kind + "-v1", run_id = Path.GetFileName(paths.RunRoot),
            repository_identity = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"),
            source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
            expected_count = expected, complete = results.Count == expected && results.All(value => value.Passed),
            results, observed = Evidence
        };
        var bytes = JsonSerializer.SerializeToUtf8Bytes(record, ProjectServiceJson.CanonicalOptions);
        if (bytes.Length > 131072) throw new InvalidOperationException("preparation_writer_evidence_bound");
        var path = Path.Combine(paths.RunRoot, "preparation-writer-" + kind + ".json"); paths.AssertOwned(path);
        using var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
        output.Write(bytes); output.Flush(true);
    }

    public static int Run(ProjectServicePaths paths)
    {
        var prep = ManifestObservationReuseContractTests.RunFocused(paths);
        foreach (var item in prep)
        {
            Console.WriteLine($"PREPARATION_WRITER_MANIFEST|{item.Name}|{(item.Passed ? "passed" : "failed")}");
            if (!item.Passed) Console.Error.WriteLine(item.Name + ": " + item.Difference);
        }
        Save(paths, "primary", prep, ExpectedPrimaryCount);
        if (prep.Count != ManifestObservationReuseContractTests.ExpectedFixtureCount || prep.Any(value => !value.Passed))
            return 1;

        var writer = PreparationWriterWriterContractTests.RunFocused(paths);
        var primary = prep.Concat(writer).ToArray();
        Save(paths, "primary", primary, ExpectedPrimaryCount);
        if (primary.Length != ExpectedPrimaryCount || primary.Any(value => !value.Passed)) return 1;
        Console.WriteLine("Preparation writer S1/S2/S3 primary: 22/22; evidence saved before adjacent");

        var ordinary = IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused(paths);
        Console.WriteLine($"Preparation writer ordinary adjacent: {ordinary.Count(value => value.Passed)}/{ordinary.Count}");
        foreach (var item in ordinary)
        {
            Console.WriteLine($"PREPARATION_WRITER_ADJACENT|{item.Name}|{(item.Passed ? "passed" : "failed")}");
            if (!item.Passed) Console.Error.WriteLine(item.Name + ": " + item.Difference);
        }
        Save(paths, "adjacent", ordinary, 9);
        if (ordinary.Count != 9 || ordinary.Any(value => !value.Passed))
            return 1;

        return 0;
    }
}
#endif
