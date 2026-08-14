namespace Rice.UnityResDB.StableReader;

internal sealed record AssemblyBoundarySnapshot(
    string RuntimeAssemblyName,
    string HarnessAssemblyName,
    int RuntimeTypeCount,
    int HarnessTypeCount);

internal static class AssemblyBoundaryContract
{
    private static readonly string[] RequiredRuntimeTypes =
    {
        nameof(LockedSourceTextSession),
        nameof(MetaFirstCoordinator),
        nameof(MetaYamlAdapter),
        nameof(StableFileReader),
        nameof(StableReadRequest),
        nameof(SystemMemory),
        nameof(WindowsFileIdentity)
    };

    private static readonly string[] RequiredHarnessTypes =
    {
        nameof(DiscoveryReport),
        nameof(DiscoveryRunner),
        nameof(FixtureCorpus),
        nameof(PocOptions),
        nameof(Program)
    };

    public static AssemblyBoundarySnapshot Validate()
    {
        var runtimeAssembly = typeof(StableFileReader).Assembly;
        var harnessAssembly = typeof(AssemblyBoundaryContract).Assembly;
        var runtimeName = runtimeAssembly.GetName().Name ?? string.Empty;
        var harnessName = harnessAssembly.GetName().Name ?? string.Empty;
        Require(
            string.Equals(runtimeName, "UnityResDB.StableReader.Poc", StringComparison.Ordinal),
            "Stable Reader runtime assembly identity changed.");
        Require(
            string.Equals(harnessName, "UnityResDB.StableReader.Harness", StringComparison.Ordinal),
            "Stable Reader harness assembly identity is invalid.");
        Require(
            !ReferenceEquals(runtimeAssembly, harnessAssembly),
            "Stable Reader runtime and harness resolved to one assembly.");

        var runtimeTypes = runtimeAssembly.GetTypes();
        var harnessTypes = harnessAssembly.GetTypes();
        var runtimeTypeNames = runtimeTypes.Select(value => value.Name).ToHashSet(StringComparer.Ordinal);
        var harnessTypeNames = harnessTypes.Select(value => value.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var required in RequiredRuntimeTypes)
        {
            Require(runtimeTypeNames.Contains(required),
                $"Stable Reader runtime is missing required type: {required}");
        }

        foreach (var forbidden in RequiredHarnessTypes)
        {
            Require(!runtimeTypeNames.Contains(forbidden),
                $"Stable Reader runtime contains harness type: {forbidden}");
            Require(harnessTypeNames.Contains(forbidden),
                $"Stable Reader harness is missing validation type: {forbidden}");
        }

        var runtimeReferences = runtimeAssembly.GetReferencedAssemblies()
            .Select(value => value.Name ?? string.Empty)
            .ToHashSet(StringComparer.Ordinal);
        var harnessReferences = harnessAssembly.GetReferencedAssemblies()
            .Select(value => value.Name ?? string.Empty)
            .ToHashSet(StringComparer.Ordinal);
        Require(!runtimeReferences.Contains(harnessName),
            "Stable Reader runtime references the validation harness.");
        Require(harnessReferences.Contains(runtimeName),
            "Stable Reader harness does not reference the production runtime.");

        return new AssemblyBoundarySnapshot(
            runtimeName,
            harnessName,
            runtimeTypes.Length,
            harnessTypes.Length);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
