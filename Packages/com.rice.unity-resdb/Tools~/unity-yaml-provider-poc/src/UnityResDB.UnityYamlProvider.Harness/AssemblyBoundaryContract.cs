namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record AssemblyBoundarySnapshot(
    string RuntimeAssemblyName,
    string HarnessAssemblyName,
    int RuntimeTypeCount,
    int HarnessTypeCount);

internal static class AssemblyBoundaryContract
{
    private static readonly string[] RequiredRuntimeTypes =
    {
        nameof(UnityYamlReferenceProvider),
        nameof(ProviderFileMessage),
        nameof(FactBatchLimits),
        nameof(DocumentRangeV4ProfileCodec),
        nameof(DocumentRangeV4AdmissionFilter),
        nameof(DocumentRangeV4AutomaticPlanner),
        nameof(IDocumentRangeV4CapacityResourceProbe),
        nameof(DocumentRangeV4IntegrityReductionSession)
    };

    private static readonly string[] RequiredHarnessTypes =
    {
        nameof(AssemblyBoundaryContract),
        nameof(Program),
        nameof(PocOptions),
        nameof(ContractTestSuite),
        nameof(GoldenCorpusDefinitions),
        nameof(GoldenDiscoverySuite),
        nameof(ParallelParseSession),
        nameof(ParallelParseSessionV2),
        nameof(ParallelParseSessionV3),
        nameof(DocumentRangeV4GeneratedCalibrationRunner),
        nameof(DocumentRangeV4CrossoverMeasurementRunner),
        nameof(DocumentRangeV4LaneStepMeasurementRunner),
        nameof(DocumentRangeV4RealSampleRunner)
    };

    private static readonly string[] ForbiddenRuntimeTypeFragments =
    {
        "ContractReport",
        "ContractRunner",
        "ContractSuite",
        "ContractTest",
        "Golden",
        "Fixture",
        "Report",
        "Calibration",
        "Measurement",
        "RealSample",
        "ParallelParseSession"
    };

    public static AssemblyBoundarySnapshot Validate()
    {
        var runtimeAssembly = typeof(UnityYamlReferenceProvider).Assembly;
        var harnessAssembly = typeof(AssemblyBoundaryContract).Assembly;
        var runtimeName = runtimeAssembly.GetName().Name ?? string.Empty;
        var harnessName = harnessAssembly.GetName().Name ?? string.Empty;
        Require(
            string.Equals(
                runtimeName,
                "UnityResDB.UnityYamlProvider.Poc",
                StringComparison.Ordinal),
            "Unity YAML Provider runtime assembly identity changed.");
        Require(
            string.Equals(
                harnessName,
                "UnityResDB.UnityYamlProvider.Harness",
                StringComparison.Ordinal),
            "Unity YAML Provider harness assembly identity is invalid.");
        Require(
            !ReferenceEquals(runtimeAssembly, harnessAssembly),
            "Unity YAML Provider runtime and harness resolved to one assembly.");

        var runtimeTypes = runtimeAssembly.GetTypes();
        var harnessTypes = harnessAssembly.GetTypes();
        var runtimeTypeNames = runtimeTypes.Select(value => value.Name)
            .ToHashSet(StringComparer.Ordinal);
        var harnessTypeNames = harnessTypes.Select(value => value.Name)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var required in RequiredRuntimeTypes)
        {
            Require(
                runtimeTypeNames.Contains(required),
                $"Unity YAML Provider runtime is missing required type: {required}");
        }

        foreach (var validationType in RequiredHarnessTypes)
        {
            Require(
                !runtimeTypeNames.Contains(validationType),
                $"Unity YAML Provider runtime contains validation type: {validationType}");
            Require(
                harnessTypeNames.Contains(validationType),
                $"Unity YAML Provider harness is missing validation type: {validationType}");
        }

        foreach (var runtimeType in runtimeTypeNames)
        {
            var forbiddenFragment = ForbiddenRuntimeTypeFragments.FirstOrDefault(fragment =>
                runtimeType.Contains(fragment, StringComparison.Ordinal));
            Require(
                forbiddenFragment == null,
                $"Unity YAML Provider runtime contains a classified validation type: {runtimeType}");
        }

        var runtimeReferences = runtimeAssembly.GetReferencedAssemblies()
            .Select(value => value.Name ?? string.Empty)
            .ToHashSet(StringComparer.Ordinal);
        var harnessReferences = harnessAssembly.GetReferencedAssemblies()
            .Select(value => value.Name ?? string.Empty)
            .ToHashSet(StringComparer.Ordinal);
        Require(
            !runtimeReferences.Contains(harnessName),
            "Unity YAML Provider runtime references the validation harness.");
        Require(
            harnessReferences.Contains(runtimeName),
            "Unity YAML Provider harness does not reference the production runtime.");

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
