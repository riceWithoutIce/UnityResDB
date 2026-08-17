namespace Rice.UnityResDB.UnityYamlProvider;

internal static class Program
{
    private const string SuiteRevision = "unity-yaml-provider-contract-v1-slice-13";

    public static int Main(string[] args)
    {
        try
        {
            var assemblyBoundary = AssemblyBoundaryContract.Validate();
            if (args.Length > 0 && string.Equals(args[0], "--mode", StringComparison.Ordinal))
            {
                if (args.Length < 2)
                {
                    throw new ArgumentException("--mode requires a value.");
                }

                var modeArguments = args.Skip(2).ToArray();
                return args[1] switch
                {
                    "document-range-contract" =>
                        new DocumentRangeContractRunner().Run(PocOptions.Parse(modeArguments)),
                    "document-range-v2-contract" =>
                        new DocumentRangeV2ContractRunner().Run(PocOptions.Parse(modeArguments)),
                    "document-range-v3-contract" =>
                        new DocumentRangeV3ContractRunner().Run(PocOptions.Parse(modeArguments)),
                    "document-range-v4-profile-contract" =>
                        new DocumentRangeV4ProfileContractRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    "document-range-v4-admission-contract" =>
                        new DocumentRangeV4AdmissionContractRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    "document-range-v4-planning-contract" =>
                        new DocumentRangeV4PlanningContractRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    "document-range-v4-capacity-contract" =>
                        new DocumentRangeV4CapacityAdmissionContractRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    "document-range-v4-rollback-contract" =>
                        new DocumentRangeV4CapacityAdmissionContractRunner().RunRollback(
                            PocOptions.Parse(modeArguments)),
                    "document-range-v4-integrity-reduction-contract" =>
                        new DocumentRangeV4IntegrityReductionContractRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    "document-range-v4-generated-calibration" =>
                        new DocumentRangeV4GeneratedCalibrationRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    "document-range-v4-scene-profile-v2-calibration-contract" =>
                        new DocumentRangeV4SceneProfileV2CalibrationContractRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    "document-range-v4-scene-profile-v2-generated-calibration" =>
                        new DocumentRangeV4SceneProfileV2CalibrationRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    "document-range-v4-scene-profile-v3-replacement-contract" =>
                        new DocumentRangeV4SceneProfileV3ReplacementContractRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    DocumentRangeV4SceneProfileV3CalibrationRunner.Mode =>
                        new DocumentRangeV4SceneProfileV3CalibrationRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    DocumentRangeV4CrossoverMeasurementRunner.ContractMode =>
                        new DocumentRangeV4CrossoverMeasurementContractRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    DocumentRangeV4CrossoverMeasurementRunner.MeasurementMode =>
                        new DocumentRangeV4CrossoverMeasurementRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    DocumentRangeV4LaneStepMeasurementRunner.ContractMode =>
                        new DocumentRangeV4LaneStepMeasurementContractRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    DocumentRangeV4LaneStepMeasurementRunner.MeasurementMode =>
                        new DocumentRangeV4LaneStepMeasurementRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    "document-range-v4-real-sample-contract" =>
                        new DocumentRangeV4RealSampleContractRunner().Run(
                            DocumentRangeV4RealSampleContractOptions.Parse(modeArguments)),
                    "document-range-v4-real-sample" =>
                        new DocumentRangeV4RealSampleRunner().Run(
                            DocumentRangeV4RealSampleOptions.Parse(modeArguments)),
                    "document-range-v3-four-worker-closure" =>
                        new DocumentRangeV3ClosureBenchmarkRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    "document-range-v3-real-sample-contract" =>
                        new DocumentRangeV3RealSampleContractRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    "document-range-v3-real-sample" =>
                        new DocumentRangeV3RealSampleRunner().Run(
                            DocumentRangeV3RealSampleOptions.Parse(modeArguments)),
                    "document-range-v3-completion-baseline" =>
                        new DocumentRangeV3RealSampleRunner().RunCompletionBaseline(
                            DocumentRangeV3RealSampleOptions.ParseCompletionBaseline(
                                modeArguments)),
                    "document-range-v2-real-sample-contract" =>
                        new DocumentRangeV2RealSampleContractRunner().Run(
                            PocOptions.Parse(modeArguments)),
                    "document-range-v2-real-sample" =>
                        new DocumentRangeV2RealSampleRunner().Run(
                            DocumentRangeV2RealSampleOptions.Parse(modeArguments)),
                    "document-range-real-sample" =>
                        new DocumentRangeRealSampleRunner().Run(
                            DocumentRangeRealSampleOptions.Parse(modeArguments)),
                    "comparison-addendum-create" =>
                        new RealSampleAdjudicationRunner().CreateComparisonAddendum(
                            ComparisonAddendumCreateOptions.Parse(modeArguments)),
                    "real-sample-adjudicate" =>
                        new RealSampleAdjudicationRunner().Adjudicate(
                            RealSampleAdjudicationOptions.Parse(modeArguments)),
                    _ => throw new ArgumentException($"Unknown mode: {args[1]}")
                };
            }

            var options = PocOptions.Parse(args);
            var startedUtc = DateTimeOffset.UtcNow;
            var fixtures = ContractTestSuite.Run();
            var passed = fixtures.Count(value => value.Passed);
            var goldenDiscovery = GoldenDiscoverySuite.Run(options);
            var decision = passed != fixtures.Count
                ? "stop_contract_failure"
                : goldenDiscovery.Passed
                    ? "ready_for_factbatch_aggregator_integration"
                    : "stop_golden_hard_gate_failure";
            var report = new ContractReport(
                "unity-resdb-unity-yaml-provider-contract-v1",
                SuiteRevision,
                options.RunId,
                startedUtc,
                DateTimeOffset.UtcNow,
                Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ?? "unknown",
                Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ?? "unknown",
                UnityYamlExtensionRegistry.RegistryVersion,
                YamlDotNetUnitySyntaxParser.CandidateVersion,
                UnityYamlExtensionRegistry.ReviewedUnityYamlExtensions,
                decision,
                fixtures,
                goldenDiscovery,
                "This slice validates Provider routing and lifecycle, the pinned YamlDotNet Unity syntax layer, structural PPtr normalization, unresolved target facts, six reviewed extension fixtures, Fact-derived reverse queries, and transactional rollback after provisional batches. Target state is intentionally deferred until the Aggregator sees the complete candidate identity/catalog view. Synthetic sources, identity metadata, the corpus manifest, and reports are generated only below the selected project's Library/ResDB. It does not scan Assets or Packages, call Unity or AssetDatabase, write SQLite, publish a generation, or modify source assets, metadata, Package manifests, VCS files, or user configuration.");
            var reportRunRoot = options.CreateReportRunRoot();
            ContractReportWriter.Write(reportRunRoot, report);

            Console.WriteLine($"Provider contract fixtures: {passed}/{fixtures.Count}");
            Console.WriteLine(
                $"Provider assembly boundary: {assemblyBoundary.RuntimeAssemblyName} " +
                $"({assemblyBoundary.RuntimeTypeCount} types) + " +
                $"{assemblyBoundary.HarnessAssemblyName} " +
                $"({assemblyBoundary.HarnessTypeCount} types)");
            Console.WriteLine(
                $"Golden discovery fixtures: " +
                $"{goldenDiscovery.Fixtures.Count(value => value.Passed)}/" +
                $"{goldenDiscovery.Fixtures.Count}");
            Console.WriteLine(
                $"Golden reverse queries: " +
                $"{goldenDiscovery.ReverseQueries.Count(value => value.Passed)}/" +
                $"{goldenDiscovery.ReverseQueries.Count}");
            Console.WriteLine($"Decision: {decision}");
            Console.WriteLine($"Report JSON: {Path.Combine(reportRunRoot, "report.json")}");
            Console.WriteLine($"Report Markdown: {Path.Combine(reportRunRoot, "report.md")}");
            return passed == fixtures.Count && goldenDiscovery.Passed ? 0 : 1;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.ToString());
            return 2;
        }
    }
}
