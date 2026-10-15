using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.ProjectService;

internal static class Program
{
    public static int Main(string[] args)
    {
        try
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            if (args.Length != 0 && args[0] == "focused-candidate-write-cost")
            {
                var writeCostOptions = PocOptions.Parse(args[1..]);
                var writeCostPaths = new ProjectServicePaths(writeCostOptions.ProjectRoot, writeCostOptions.RunId);
                writeCostPaths.AssertOwned(writeCostPaths.RunRoot);
                Directory.CreateDirectory(writeCostPaths.RunRoot);
                return CandidateWriteCostContractTests.Run(writeCostPaths, writeCostOptions.RunId);
            }
#endif
            if (args.Length != 0 && string.Equals(
                    args[0],
                    ProjectionRouteEvidencePlanningCommand.Command,
                    StringComparison.Ordinal))
            {
                return ProjectionRouteEvidencePlanningCommand.Run(args[1..]);
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    ProjectionRouteEvidenceMaterializationCommand.Command,
                    StringComparison.Ordinal))
            {
                return ProjectionRouteEvidenceMaterializationCommand.Run(args[1..]);
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    RebuildProjectionExecutionCommand.Command,
                    StringComparison.Ordinal))
            {
                return RebuildProjectionExecutionCommand.Run(args[1..]);
            }

            if (args.Length != 0 &&
                RepresentativeProjectCommandDispatcher.IsSupportedCommand(args[0]))
            {
                return RepresentativeProjectCommandDispatcher.Run(args[0], args[1..]);
            }

            if (args.Length != 0 && string.Equals(args[0], "service", StringComparison.Ordinal))
            {
                var service = UnityResDBServiceCommandOptions.Parse(args[1..]);
                return ProjectServiceRuntime.RunHostAsync(
                        service.ProjectRoot,
                        recoverPublishedCommand: service.RecoverPublishedCommand)
                    .GetAwaiter()
                    .GetResult();
            }

            if (args.Length != 0 && string.Equals(args[0], "worker", StringComparison.Ordinal))
            {
                var worker = WorkerOptions.Parse(args[1..]);
                return ProjectServiceRuntime.RunWorkerAsync(
                        worker.ProjectRoot,
                        worker.RequestPath,
                        worker.Production,
                        worker.RunId)
                    .GetAwaiter()
                    .GetResult();
            }

            if (args.Length != 0 && string.Equals(args[0], "fast-worker", StringComparison.Ordinal))
            {
                var worker = FastWorkerOptions.Parse(args[1..]);
                return ProjectServiceRuntime.RunFastWorkerAsync(
                        worker.ProjectRoot,
                        worker.HandoffPath,
                        worker.Production,
                        worker.RunId)
                    .GetAwaiter()
                    .GetResult();
            }

            if (args.Length != 0 && string.Equals(args[0], "focused-lifecycle", StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ExternalControlContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused lifecycle fixtures: {fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-worker-terminal-convergence",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ExternalControlContractTests.RunWorkerTerminalConvergenceFocused(
                    focusedPaths);
                Console.WriteLine(
                    $"Focused Worker terminal convergence fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(args[0], "focused-host", StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ProductionHostContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused host fixtures: {fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(args[0], "focused-timing", StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = IndexJobPhaseTimingContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused timing fixtures: {fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

#if RESDB_PROVIDER_VALIDATION_HARNESS
            if (args.Length != 0 && args[0] == "focused-manifest-preparation-cost")
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(focusedOptions.ProjectRoot, focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = ManifestPreparationCostContractTests.RunFocused(focusedPaths);
                Console.WriteLine($"Focused manifest preparation cost primary fixtures: {primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (primary.Count != ManifestPreparationCostContractTests.ExpectedFixtureCount || primary.Any(value => !value.Passed)) return 1;
                var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(focusedPaths, stopOnFirstFailure: true);
                Console.WriteLine($"Focused manifest preparation cost adjacent fixtures: {adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                return adjacent.Count == 11 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && args[0] == "focused-candidate-phase-attribution")
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(focusedOptions.ProjectRoot, focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = CandidatePhaseAttributionContractTests.RunFocused(focusedPaths);
                Console.WriteLine($"Focused candidate phase attribution primary fixtures: {primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (primary.Count != 6 || primary.Any(value => !value.Passed)) return 1;
                var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(focusedPaths, stopOnFirstFailure: true);
                Console.WriteLine($"Focused candidate phase attribution adjacent fixtures: {adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (CandidateCostDiagnosticsContractTests.LastOverheadEvidence is { } overhead)
                    Console.WriteLine($"Candidate phase generated overhead: enabled_us={overhead.EnabledElapsedMicroseconds};disabled_us={overhead.DisabledElapsedMicroseconds};enabled_current_thread_allocated_bytes={overhead.EnabledCurrentThreadAllocatedBytes};disabled_current_thread_allocated_bytes={overhead.DisabledCurrentThreadAllocatedBytes};uncertainty={overhead.Uncertainty};hard_gate=false");
                return adjacent.Count == 11 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-candidate-cost-diagnostics",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = CandidateCostDiagnosticsContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused candidate cost diagnostics fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                if (CandidateCostDiagnosticsContractTests.LastOverheadEvidence is { } overhead)
                {
                    Console.WriteLine(
                        "Candidate cost generated overhead: " +
                        $"enabled_us={overhead.EnabledElapsedMicroseconds};" +
                        $"disabled_us={overhead.DisabledElapsedMicroseconds};" +
                        $"elapsed_ratio={overhead.ElapsedRatio.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"enabled_current_thread_allocated_bytes={overhead.EnabledCurrentThreadAllocatedBytes};" +
                        $"disabled_current_thread_allocated_bytes={overhead.DisabledCurrentThreadAllocatedBytes};" +
                        $"allocation_ratio={overhead.AllocationRatio.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"uncertainty={overhead.Uncertainty};advisory_target=approximately_1_percent;hard_gate=false");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-yaml-resource-cost",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = AggregatorProducerBatchContractTests
                    .RunYamlResourceCostComparisonFocused(
                        focusedPaths,
                        focusedOptions.RunId);
                Console.WriteLine(
                    $"Focused YAML resource-cost primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                if (!primary.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(
                    focusedPaths,
                    stopOnFirstFailure: true);
                Console.WriteLine(
                    $"Focused YAML resource-cost adjacent fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return adjacent.Count == 11 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-aggregator-batch-window",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = AggregatorBatchWindowContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Aggregator batch-window primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (AggregatorBatchWindowContractTests.LastEvidence is { } evidence)
                {
                    foreach (var sample in evidence.Samples)
                    {
                        var batches = sample.Batches;
                        var operations = batches.OperationCountBuckets;
                        var bytes = batches.DeclaredWorkByteBuckets;
                        Console.WriteLine(
                            $"Aggregator batch-window sample: label={sample.Label};" +
                            $"fill_window_ms={sample.FillWindowMilliseconds};" +
                            $"logical_content_sha256={sample.LogicalContentSha256};" +
                            $"assets={sample.AssetCount};edges={sample.EdgeCount};" +
                            $"identity_routes={sample.IdentityRouteCount};" +
                            $"ordinary_routes={sample.OrdinaryRouteCount};" +
                            $"candidate_build_inclusive_us={sample.CandidateBuildInclusiveMicroseconds};" +
                            $"end_to_end_inclusive_us={sample.EndToEndInclusiveMicroseconds};" +
                            $"provider_execution_inclusive_us={sample.ProviderExecutionInclusiveMicroseconds};" +
                            $"provider_bridge_publication_inclusive_us={sample.ProviderBridgePublicationInclusiveMicroseconds};" +
                            $"queue_wait_count={sample.BackpressureWaitCount};" +
                            $"queue_wait_inclusive_us={sample.BackpressureWaitInclusiveMicroseconds};" +
                            $"writer_drain_wait_count={sample.DrainWaitCount};" +
                            $"writer_drain_wait_inclusive_us={sample.DrainWaitInclusiveMicroseconds};" +
                            $"collection_wait_count={batches.CollectionWaitCount};" +
                            $"collection_wait_inclusive_us={batches.CollectionWaitInclusiveMicroseconds};" +
                            $"writer_inclusive_us={sample.WriterInclusiveMicroseconds};" +
                            $"transactions={sample.TransactionCount};" +
                            $"transaction_inclusive_us={sample.TransactionInclusiveMicroseconds};" +
                            $"commits={sample.CommitCount};" +
                            $"commit_inclusive_us={sample.CommitInclusiveMicroseconds};" +
                            $"batch_count={batches.CommittedBatchCount};" +
                            $"ops_sum={batches.OperationCountSum};" +
                            $"ops_min={batches.OperationCountMinimum};" +
                            $"ops_max={batches.OperationCountMaximum};" +
                            $"ops_buckets_inclusive=1:{operations.One},2-4:{operations.TwoToFour},5-8:{operations.FiveToEight},9-16:{operations.NineToSixteen},17-32:{operations.SeventeenToThirtyTwo},33-64:{operations.ThirtyThreeToSixtyFour};" +
                            $"declared_bytes_sum={batches.DeclaredWorkBytesSum};" +
                            $"declared_bytes_min={batches.DeclaredWorkBytesMinimum};" +
                            $"declared_bytes_max={batches.DeclaredWorkBytesMaximum};" +
                            $"byte_buckets_inclusive=0:{bytes.Zero},1-4096:{bytes.OneToFourKiB},4097-65536:{bytes.OverFourKiBToSixtyFourKiB},65537-1048576:{bytes.OverSixtyFourKiBToOneMiB},1048577-4194304:{bytes.OverOneMiBToFourMiB}");
                    }
                    Console.WriteLine("Aggregator batch-window order bias: " +
                        evidence.OrderBiasDisclosure);
                    Console.WriteLine("Aggregator batch-window conclusion: " +
                        evidence.PerformanceConclusion);
                }
                if (primary.Count !=
                        AggregatorBatchWindowContractTests.ExpectedPrimaryFixtureCount ||
                    !primary.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Candidate-cost nearest regression fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.Count == 11 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-aggregator-producer-batching",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = AggregatorProducerBatchContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Aggregator producer-batch primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (AggregatorProducerBatchContractTests.LastEvidence is { } evidence)
                {
                    foreach (var sample in evidence.Samples)
                    {
                        var batches = sample.Batches;
                        var producer = sample.Producer;
                        var resources = sample.Resources;
                        Console.WriteLine(
                            $"Aggregator producer-batch sample: label={sample.Label};" +
                            $"grouped={sample.Grouped};" +
                            $"logical_content_sha256={sample.LogicalContentSha256};" +
                            $"assets={sample.AssetCount};edges={sample.EdgeCount};" +
                            $"identity_routes={sample.IdentityRouteCount};" +
                            $"ordinary_routes={sample.OrdinaryRouteCount};" +
                            $"candidate_build_inclusive_us={sample.CandidateBuildInclusiveMicroseconds};" +
                            $"end_to_end_inclusive_us={sample.EndToEndInclusiveMicroseconds};" +
                            $"provider_execution_inclusive_us={sample.ProviderExecutionInclusiveMicroseconds};" +
                            $"provider_bridge_publication_inclusive_us={sample.ProviderBridgePublicationInclusiveMicroseconds};" +
                            $"producer_queue_wait_count={sample.BackpressureWaitCount};" +
                            $"producer_queue_wait_inclusive_us={sample.BackpressureWaitInclusiveMicroseconds};" +
                            $"writer_drain_wait_count={sample.DrainWaitCount};" +
                            $"writer_drain_wait_inclusive_us={sample.DrainWaitInclusiveMicroseconds};" +
                            $"writer_collection_wait_count={batches.CollectionWaitCount};" +
                            $"writer_collection_wait_inclusive_us={batches.CollectionWaitInclusiveMicroseconds};" +
                            $"writer_inclusive_us={sample.WriterInclusiveMicroseconds};" +
                            $"transactions={sample.TransactionCount};" +
                            $"transaction_inclusive_us={sample.TransactionInclusiveMicroseconds};" +
                            $"commits={sample.CommitCount};" +
                            $"commit_inclusive_us={sample.CommitInclusiveMicroseconds};" +
                            $"batch_count={batches.CommittedBatchCount};" +
                            $"ops_sum={batches.OperationCountSum};" +
                            $"ops_min={batches.OperationCountMinimum};" +
                            $"ops_max={batches.OperationCountMaximum};" +
                            $"declared_bytes_sum={batches.DeclaredWorkBytesSum};" +
                            $"declared_bytes_min={batches.DeclaredWorkBytesMinimum};" +
                            $"declared_bytes_max={batches.DeclaredWorkBytesMaximum};" +
                            $"producer_batch_count={producer.PublishedBatchCount};" +
                            $"producer_message_count={producer.PublishedLogicalMessageCount};" +
                            $"producer_buffer_peak_messages={producer.PeakBufferedLogicalMessageCount};" +
                            $"producer_buffer_peak_declared_bytes={producer.PeakBufferedDeclaredWorkBytes};" +
                            $"queue_peak_messages={producer.QueueHighWaterLogicalMessages};" +
                            $"queue_peak_declared_bytes={producer.QueueHighWaterDeclaredWorkBytes};" +
                            $"inflight_peak_messages={producer.InFlightHighWaterLogicalMessages};" +
                            $"inflight_peak_declared_bytes={producer.InFlightHighWaterDeclaredWorkBytes};" +
                            $"aggregator_elapsed_us={resources.ElapsedMicroseconds};" +
                            $"aggregator_cpu_us={resources.CpuMicroseconds};" +
                            $"managed_allocated_bytes={resources.ManagedAllocatedBytes};" +
                            $"working_set_before_bytes={resources.WorkingSetBeforeBytes};" +
                            $"process_peak_working_set_bytes={resources.ProcessPeakWorkingSetBytes};" +
                            $"working_set_after_bytes={resources.WorkingSetAfterBytes};" +
                            $"private_before_bytes={resources.PrivateBytesBefore};" +
                            $"observed_peak_private_bytes={resources.ObservedPeakPrivateBytes};" +
                            $"private_after_bytes={resources.PrivateBytesAfter};" +
                            $"gen0={resources.Gen0Collections};gen1={resources.Gen1Collections};" +
                            $"gen2={resources.Gen2Collections}");
                    }
                    Console.WriteLine(
                        "Aggregator producer-batch comparison: " +
                        $"commit_improvement_percent={evidence.CommitImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"candidate_improvement_percent={evidence.CandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"pair1_candidate_improvement_percent={evidence.PairOneCandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"pair2_candidate_improvement_percent={evidence.PairTwoCandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}");
                    Console.WriteLine("Aggregator producer-batch limitations: " +
                        evidence.MeasurementLimitations);
                    Console.WriteLine("Aggregator producer-batch recommendation: " +
                        evidence.AdoptionRecommendation);
                }
                if (primary.Count !=
                        AggregatorProducerBatchContractTests.ExpectedPrimaryFixtureCount ||
                    !primary.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Candidate-cost nearest regression fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.Count == 11 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-aggregator-timeout-diagnostics",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = AggregatorTimeoutDiagnosticsContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Aggregator timeout diagnostics fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (AggregatorTimeoutDiagnosticsContractTests.LastEvidence is { } evidence)
                {
                    Console.WriteLine(
                        "Aggregator timeout diagnostics evidence: " +
                        $"sample={evidence.LastDurableSample};phase={evidence.LastDurablePhase};" +
                        $"status={evidence.TerminalStatus};reason={evidence.TerminalReason};" +
                        $"milestones={evidence.MilestoneCount};wait_attribution={evidence.WaitAttribution};" +
                        $"cleanup={evidence.CleanupOutcome}");
                }
                return primary.Count == AggregatorTimeoutDiagnosticsContractTests.ExpectedPrimaryFixtureCount &&
                    primary.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-tail-barrier-attribution",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);

                var attribution = AggregatorProducerBatchContractTests
                    .RunTailBarrierAttributionFocused(
                        focusedPaths, focusedOptions.RunId);
                Console.WriteLine(
                    "Aggregator tail/barrier attribution fixtures: " +
                    $"{attribution.Count(value => value.Passed)}/{attribution.Count}");
                foreach (var fixture in attribution.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (AggregatorProducerBatchContractTests
                        .LastTailBarrierAttributionEvidence is { } evidence)
                {
                    Console.WriteLine(
                        "Aggregator tail/barrier attribution summary: " +
                        $"first_mismatch={evidence.FirstMismatch};" +
                        $"input_message_order={evidence.InputMessageOrder};" +
                        $"producer_batch_order={evidence.ProducerBatchOrder}");
                }
                return attribution.Count ==
                        AggregatorProducerBatchContractTests
                            .ExpectedTailBarrierAttributionFixtureCount &&
                    attribution.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-aggregator-producer-closure",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);

                var behavioral = AggregatorProducerBatchContractTests.RunBehavioralFocused(
                    focusedPaths, focusedOptions.RunId);
                Console.WriteLine(
                    "Aggregator producer-closure behavioral fixtures: " +
                    $"{behavioral.Count(value => value.Passed)}/{behavioral.Count}");
                foreach (var fixture in behavioral.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (behavioral.Count !=
                        AggregatorProducerBatchContractTests.ExpectedBehavioralFixtureCount ||
                    !behavioral.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(
                    focusedPaths,
                    (name, status) => AggregatorProducerBatchContractTests.RecordClosureCase(
                        focusedOptions.RunId, name, status),
                    stopOnFirstFailure: true);
                Console.WriteLine(
                    "Candidate-cost nearest regression fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (adjacent.Count != 11 || !adjacent.All(value => value.Passed))
                    return 1;

                var comparison = AggregatorProducerBatchContractTests.RunComparisonFocused(
                    focusedPaths, focusedOptions.RunId);
                foreach (var fixture in comparison.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                var primaryPassed = behavioral.Count(value => value.Passed) +
                    comparison.Count(value => value.Passed);
                Console.WriteLine(
                    $"Aggregator producer-closure primary fixtures: {primaryPassed}/" +
                    $"{behavioral.Count + comparison.Count}");
                if (AggregatorProducerBatchContractTests.LastEvidence is { } evidence)
                {
                    Console.WriteLine(
                        "Aggregator producer-closure comparison: " +
                        $"commit_improvement_percent={evidence.CommitImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"candidate_improvement_percent={evidence.CandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"pair1_candidate_improvement_percent={evidence.PairOneCandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"pair2_candidate_improvement_percent={evidence.PairTwoCandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}");
                    Console.WriteLine("Aggregator producer-closure limitations: " +
                        evidence.MeasurementLimitations);
                    Console.WriteLine("Aggregator producer-closure recommendation: " +
                        evidence.AdoptionRecommendation);
                }
                return comparison.Count ==
                        AggregatorProducerBatchContractTests.ExpectedComparisonFixtureCount &&
                    comparison.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-producer-metrics-closure",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);

                var behavioral = AggregatorProducerBatchContractTests
                    .RunMetricsClosureBehavioralFocused(
                        focusedPaths, focusedOptions.RunId);
                Console.WriteLine(
                    "Producer metrics-closure behavioral fixtures: " +
                    $"{behavioral.Count(value => value.Passed)}/{behavioral.Count}");
                foreach (var fixture in behavioral.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (AggregatorProducerBatchContractTests
                        .LastProducerMetricsClosureEvidence is { } metrics)
                {
                    Console.WriteLine(
                        "Producer metrics-closure tail/barrier: " +
                        $"assets={metrics.AssetCount};" +
                        $"catalog_completions={metrics.CatalogCompletionCount};" +
                        $"lifecycle_commits={metrics.LifecycleCommitCount};" +
                        $"committed_writer_batches={metrics.CommittedWriterBatchCount};" +
                        $"published_producer_batches={metrics.PublishedProducerBatchCount};" +
                        $"published_logical_messages={metrics.PublishedLogicalMessageCount}");
                }
                if (behavioral.Count !=
                        AggregatorProducerBatchContractTests.ExpectedBehavioralFixtureCount ||
                    !behavioral.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(
                    focusedPaths,
                    (name, status) => AggregatorProducerBatchContractTests.RecordClosureCase(
                        focusedOptions.RunId, name, status),
                    stopOnFirstFailure: true);
                Console.WriteLine(
                    "Candidate-cost nearest regression fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (adjacent.Count != 11 || !adjacent.All(value => value.Passed))
                    return 1;

                var repositoryIdentity = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY") ?? string.Empty;
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var comparison = AggregatorProducerBatchContractTests
                    .RunCostAttributionComparisonFocused(
                        focusedPaths,
                        focusedOptions.RunId,
                        repositoryIdentity,
                        sourceSnapshotSha256);
                foreach (var fixture in comparison.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                var primaryPassed = behavioral.Count(value => value.Passed) +
                    comparison.Count(value => value.Passed);
                Console.WriteLine(
                    $"Producer metrics-closure primary fixtures: {primaryPassed}/" +
                    $"{behavioral.Count + comparison.Count}");
                if (AggregatorProducerBatchContractTests.LastEvidence is { } evidence)
                {
                    Console.WriteLine(
                        "Producer metrics-closure comparison: " +
                        $"commit_improvement_percent={evidence.CommitImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"candidate_improvement_percent={evidence.CandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"pair1_candidate_improvement_percent={evidence.PairOneCandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"pair2_candidate_improvement_percent={evidence.PairTwoCandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}");
                    Console.WriteLine("Producer metrics-closure limitations: " +
                        evidence.MeasurementLimitations);
                    Console.WriteLine("Producer metrics-closure recommendation: " +
                        evidence.AdoptionRecommendation);
                }
                if (AggregatorProducerBatchContractTests.LastCriticalPathEvidence is { } attribution)
                {
                    Console.WriteLine(
                        "Producer metrics-closure critical-path attribution: " +
                        $"conclusion={attribution.CriticalPathConclusion};" +
                        $"boundary={attribution.ObservationBoundary};" +
                        $"recommendation={attribution.Recommendation}");
                }
                return comparison.Count ==
                        AggregatorProducerBatchContractTests.ExpectedComparisonFixtureCount &&
                    comparison.All(value => value.Passed) ? 0 : 1;
            }
#endif

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-identity-only-lane",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = IndexWorkerContractTests.RunIdentityOnlyFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused identity-only lane fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-ordinary-yaml-single-stream",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = IndexWorkerContractTests
                    .RunOrdinaryYamlSingleStreamFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused ordinary YAML single-stream fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-measurement",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = RebuildMeasurementContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused rebuild measurement fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-source-evidence-schema",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = SourceEvidenceSchemaContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Source Evidence schema fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-source-epoch-kernel",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = SourceEpochKernelContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Source Epoch kernel fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-source-epoch-worker-gate",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = SourceEpochWorkerGateContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Source Epoch Worker gate fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-fast-route-integration",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FastRouteIntegrationContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Fast route integration fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-fast-full-rebuild-integration",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FastFullRebuildIntegrationContractTests.RunFocused(
                    focusedPaths);
                Console.WriteLine(
                    $"Focused Fast Full Rebuild integration fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-full-rebuild-v1",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FullRebuildV1ContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Full Rebuild v1 fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-full-rebuild-import-queue",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot, focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FullRebuildImportQueueV2ContractTests.RunFocused(focusedPaths);
                Console.WriteLine($"Focused Full Rebuild import queue fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

#if RESDB_PROVIDER_VALIDATION_HARNESS
            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-incremental-completion",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = FullRebuildMetaCoverageContractTests
                    .RunIncrementalCompletionFocused(focusedPaths);
                Console.WriteLine(
                    $"Incremental completion primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (primary.Count != 4 || !primary.All(value => value.Passed))
                {
                    return 1;
                }

                var metaCoverage =
                    FullRebuildMetaCoverageContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Existing production meta-coverage fixtures: " +
                    $"{metaCoverage.Count(value => value.Passed)}/{metaCoverage.Count}");
                foreach (var fixture in metaCoverage.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (metaCoverage.Count != 7 || !metaCoverage.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = FullRebuildImportQueueV2ContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent import-queue fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.Count == 6 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-project-binding-admission",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = ProjectBindingAdmissionContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Project binding admission primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (primary.Count != ProjectBindingAdmissionContractTests.ExpectedFixtureCount ||
                    !primary.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = FullRebuildImportQueueV2ContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Full Rebuild import-queue adjacent fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.Count == 6 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-coverage-exclusion",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = CoverageExclusionContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Coverage exclusion primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (primary.Count != CoverageExclusionContractTests.ExpectedFixtureCount ||
                    !primary.All(value => value.Passed))
                {
                    return 1;
                }

                var binding = ProjectBindingAdmissionContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Project binding admission adjacent fixtures: " +
                    $"{binding.Count(value => value.Passed)}/{binding.Count}");
                foreach (var fixture in binding.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (binding.Count != ProjectBindingAdmissionContractTests.ExpectedFixtureCount ||
                    !binding.All(value => value.Passed))
                {
                    return 1;
                }

                var queue = FullRebuildImportQueueV2ContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Full Rebuild import-queue adjacent fixtures: " +
                    $"{queue.Count(value => value.Passed)}/{queue.Count}");
                foreach (var fixture in queue.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return queue.Count == 6 && queue.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-manifest-projection-reuse",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = ManifestProjectionReuseContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Manifest projection reuse primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                var adjacent = SourceEpochWorkerGateContractTests.RunFocused(focusedPaths);
                Console.WriteLine($"Source Epoch worker gate adjacent fixtures: {adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                return primary.Count == ManifestProjectionReuseContractTests.ExpectedFixtureCount &&
                    primary.All(value => value.Passed) && adjacent.Count == 9 &&
                    adjacent.All(value => value.Passed) ? 0 : 1;
            }
#endif

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-full-rebuild-meta-coverage",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var productionFixtures =
                    FullRebuildMetaCoverageContractTests.RunFocused(focusedPaths);
                var queueFixtures =
                    FullRebuildImportQueueV2ContractTests.RunFocused(focusedPaths);
                var v1Fixtures = FullRebuildV1ContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"TASK-065 production meta coverage fixtures: " +
                    $"{productionFixtures.Count(value => value.Passed)}/" +
                    $"{productionFixtures.Count}");
                Console.WriteLine(
                    $"TASK-066 Full Rebuild import queue fixtures: " +
                    $"{queueFixtures.Count(value => value.Passed)}/{queueFixtures.Count}");
                Console.WriteLine(
                    $"Adjacent Full Rebuild v1 fixtures: " +
                    $"{v1Fixtures.Count(value => value.Passed)}/{v1Fixtures.Count}");
                var fixtures = productionFixtures.Concat(queueFixtures).Concat(v1Fixtures)
                    .ToArray();
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-coverage-timing-closure",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = CoverageTimingClosureContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused coverage/timing closure fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-fast-production-activation",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FastProductionActivationContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Fast production activation fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-fast-production-progress-repair",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ExternalControlContractTests
                    .RunWorkerLiveWaitRepairFocused(focusedPaths)
                    .Concat(FastProductionActivationContractTests
                        .RunLiveProgressRepairFocused(focusedPaths))
                    .ToArray();
                Console.WriteLine(
                    $"Focused Fast production progress repair fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Length}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

#if RESDB_PROVIDER_VALIDATION_HARNESS
            if (args.Length != 0 && args[0] == "focused-worker-memory-policy")
            {
                var memoryOptions = PocOptions.Parse(args[1..]);
                var memoryPaths = new ProjectServicePaths(memoryOptions.ProjectRoot, memoryOptions.RunId);
                Directory.CreateDirectory(memoryPaths.RunRoot);
                var primary = WorkerMemoryPolicyContractTests.RunFocused(memoryPaths);
                foreach (var fixture in primary)
                    Console.WriteLine($"Memory policy fixture {fixture.Name}: {(fixture.Passed ? "PASS" : "FAIL")}");
                foreach (var fixture in primary.Where(x => !x.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                Console.WriteLine($"Focused memory policy fixtures: {primary.Count(x => x.Passed)}/{primary.Count}");
                if (primary.Count != WorkerMemoryPolicyContractTests.ExpectedFixtureCount || !primary.All(x => x.Passed)) return 1;
                var adjacent = FullRebuildFailureAttributionContractTests.RunFocused(memoryPaths);
                foreach (var fixture in adjacent)
                    Console.WriteLine($"Failure attribution fixture {fixture.Name}: {(fixture.Passed ? "PASS" : "FAIL")}");
                foreach (var fixture in adjacent.Where(x => !x.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                Console.WriteLine($"Adjacent failure attribution fixtures: {adjacent.Count(x => x.Passed)}/{adjacent.Count}");
                return adjacent.Count == FullRebuildFailureAttributionContractTests.ExpectedFixtureCount && adjacent.All(x => x.Passed) ? 0 : 1;
            }
            if (args.Length != 0 && args[0] == "focused-memory-incident-evidence")
            {
                var incidentOptions = PocOptions.Parse(args[1..]);
                var incidentPaths = new ProjectServicePaths(incidentOptions.ProjectRoot, incidentOptions.RunId);
                Directory.CreateDirectory(incidentPaths.RunRoot);
                var fixtures = MemoryIncidentEvidenceContractTests.RunFocused(incidentPaths);
                foreach (var f in fixtures) Console.WriteLine($"Memory incident fixture {f.Name}: {(f.Passed ? "PASS" : "FAIL")}");
                foreach (var f in fixtures.Where(x => !x.Passed)) Console.Error.WriteLine($"{f.Name}: {f.Difference}");
                Console.WriteLine($"Focused memory incident fixtures: {fixtures.Count(x => x.Passed)}/{fixtures.Count}");
                return fixtures.Count == MemoryIncidentEvidenceContractTests.ExpectedFixtureCount && fixtures.All(x => x.Passed) ? 0 : 1;
            }
            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-full-rebuild-failure-attribution",
                    StringComparison.Ordinal))
            {
                var failureOptions = PocOptions.Parse(args[1..]);
                var failurePaths = new ProjectServicePaths(failureOptions.ProjectRoot, failureOptions.RunId);
                failurePaths.AssertOwned(failurePaths.RunRoot);
                Directory.CreateDirectory(failurePaths.RunRoot);
                var primary = FullRebuildFailureAttributionContractTests.RunFocused(failurePaths);
                foreach (var fixture in primary)
                    Console.WriteLine($"Failure attribution fixture {fixture.Name}: {(fixture.Passed ? "PASS" : "FAIL")}");
                Console.WriteLine($"Focused failure attribution fixtures: {primary.Count(x => x.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(x => !x.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (primary.Count != FullRebuildFailureAttributionContractTests.ExpectedFixtureCount ||
                    !primary.All(x => x.Passed)) return 1;
                var adjacent = FullRebuildRunControlClosureContractTests.RunFocused(failurePaths);
                foreach (var fixture in adjacent)
                    Console.WriteLine($"Run control fixture {fixture.Name}: {(fixture.Passed ? "PASS" : "FAIL")}");
                Console.WriteLine($"Adjacent run-control fixtures: {adjacent.Count(x => x.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(x => !x.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                return adjacent.Count == FullRebuildRunControlClosureContractTests.ExpectedFixtureCount &&
                    adjacent.All(x => x.Passed) ? 0 : 1;
            }
            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-run-control-closure",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);

                var primary = FullRebuildRunControlClosureContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused rebuild run-control primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (primary.Count != FullRebuildRunControlClosureContractTests.ExpectedFixtureCount ||
                    !primary.All(value => value.Passed))
                    return 1;

                var terminal = ExternalControlContractTests
                    .RunWorkerTerminalConvergenceFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent Worker terminal convergence fixtures: " +
                    $"{terminal.Count(value => value.Passed)}/{terminal.Count}");
                foreach (var fixture in terminal.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (terminal.Count != 6 || !terminal.All(value => value.Passed))
                    return 1;

                var repair = ExternalControlContractTests.RunFastTerminalRepairFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent Fast terminal repair fixtures: " +
                    $"{repair.Count(value => value.Passed)}/{repair.Count}");
                foreach (var fixture in repair.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (repair.Count != 4 || !repair.All(value => value.Passed))
                    return 1;

                var activation = FullRebuildV2ActivationContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent Full Rebuild v2 activation fixtures: " +
                    $"{activation.Count(value => value.Passed)}/{activation.Count}");
                foreach (var fixture in activation.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (activation.Count != 6 || !activation.All(value => value.Passed))
                    return 1;

                var timing = IndexJobPhaseTimingContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent phase timing fixtures: " +
                    $"{timing.Count(value => value.Passed)}/{timing.Count}");
                foreach (var fixture in timing.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                return timing.Count == 9 && timing.All(value => value.Passed) ? 0 : 1;
            }
#endif

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-diagnostics",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = FullRebuildDiagnosticsContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused rebuild diagnostics primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (primary.Count != FullRebuildDiagnosticsContractTests.ExpectedFixtureCount ||
                    !primary.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = IndexJobPhaseTimingContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent phase timing fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.Count == 9 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-full-rebuild-v2-activation",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FullRebuildV2ActivationContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Full Rebuild v2 activation fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (fixtures.Count != FullRebuildV2ActivationContractTests.ExpectedFixtureCount ||
                    !fixtures.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = ExternalControlContractTests
                    .RunFastTerminalRepairFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent Fast terminal repair fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.Count == 4 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0], "focused-fast-terminal-repair", StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot, focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ExternalControlContractTests
                    .RunFastTerminalRepairFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Fast terminal repair fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (!fixtures.All(value => value.Passed))
                {
                    return 1;
                }
                var adjacent = FastProductionActivationContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent Fast production activation fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-representative-v1-advisory",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var fixtures = RepresentativeV1RebuildAdvisoryContractTests.RunFocused(
                    focusedPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused representative v1 advisory fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-projection-input",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var inputFixtures = RebuildProjectionInputContractTests.RunFocused(
                    focusedPaths,
                    sourceSnapshotSha256);
                var regressionPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId + "-task032");
                regressionPaths.AssertOwned(regressionPaths.RunRoot);
                Directory.CreateDirectory(regressionPaths.RunRoot);
                var regressionFixtures = RebuildProjectionGateContractTests.RunFocused(
                    regressionPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused rebuild projection input fixtures: " +
                    $"{inputFixtures.Count(value => value.Passed)}/{inputFixtures.Count}");
                Console.WriteLine(
                    $"Adjacent rebuild projection gate fixtures: " +
                    $"{regressionFixtures.Count(value => value.Passed)}/" +
                    $"{regressionFixtures.Count}");
                foreach (var fixture in inputFixtures.Concat(regressionFixtures)
                    .Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return inputFixtures.Concat(regressionFixtures)
                    .All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-projection-gate",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var fixtures = RebuildProjectionGateContractTests.RunFocused(
                    focusedPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused rebuild projection gate fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-projection-execution",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var fixtures = RebuildProjectionExecutionContractTests.RunFocused(
                    focusedPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused rebuild projection execution fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-integrated-dataset-route-capture",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var integrated = IntegratedDatasetRouteEvidenceContractTests
                    .RunFocused(focusedPaths);
                var manifest = RepresentativeDatasetManifestContractTests
                    .Run(focusedPaths);
                var ordinary = IndexWorkerContractTests
                    .RunOrdinaryYamlSingleStreamFocused(focusedPaths);
                var sourceEpoch = SourceEpochKernelContractTests
                    .RunFocused(focusedPaths);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var projection = RebuildProjectionInputContractTests.RunFocused(
                    focusedPaths, sourceSnapshotSha256);
                var fixtures = integrated.Concat(manifest).Concat(ordinary)
                    .Concat(sourceEpoch).Concat(projection).ToArray();
                Console.WriteLine(
                    $"Focused integrated Dataset route fixtures: " +
                    $"{integrated.Count(value => value.Passed)}/{integrated.Count}");
                Console.WriteLine(
                    $"Adjacent Dataset, ordinary, Source Epoch and projection fixtures: " +
                    $"{fixtures.Count(value => value.Passed) - integrated.Count(value => value.Passed)}/" +
                    $"{fixtures.Length - integrated.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-projection-route-evidence",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var routeFixtures = ProjectionRouteEvidenceMaterializerContractTests
                    .RunFocused(focusedPaths);
                var adjacentPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId + "-task033");
                adjacentPaths.AssertOwned(adjacentPaths.RunRoot);
                Directory.CreateDirectory(adjacentPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var adjacentFixtures = RebuildProjectionInputContractTests.RunFocused(
                    adjacentPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused projection route evidence fixtures: " +
                    $"{routeFixtures.Count(value => value.Passed)}/{routeFixtures.Count}");
                Console.WriteLine(
                    $"Adjacent rebuild projection input fixtures: " +
                    $"{adjacentFixtures.Count(value => value.Passed)}/{adjacentFixtures.Count}");
                foreach (var fixture in routeFixtures.Concat(adjacentFixtures)
                    .Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return routeFixtures.Concat(adjacentFixtures)
                    .All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-global-capacity-governor",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = GlobalCapacityGovernorContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused global capacity Governor fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-representative-observability",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = RepresentativeCaptureObservabilityContractTests.Run(focusedPaths)
                    .Concat(RepresentativeDatasetManifestContractTests.Run(focusedPaths))
                    .Concat(RepresentativeProjectEntryCompositionContractTests
                        .RunCaptureReceiptFocused(focusedPaths))
                    .ToArray();
                Console.WriteLine(
                    $"Focused representative observability fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Length}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-representative-contracts",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = RepresentativeDatasetManifestContractTests.Run(focusedPaths)
                    .Concat(RepresentativeProjectEntryCompositionContractTests.Run(focusedPaths))
                    .Concat(RepresentativeProjectEntryContractTests.Run(focusedPaths))
                    .ToArray();
                Console.WriteLine(
                    $"Focused representative fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Length}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            var options = PocOptions.Parse(args);
            var paths = new ProjectServicePaths(options.ProjectRoot, options.RunId);
            paths.AssertOwned(paths.RunRoot);
            paths.AssertOwned(paths.ReportRoot, allowReport: true);
            Directory.CreateDirectory(paths.RunRoot);
            Directory.CreateDirectory(paths.ReportRoot);
            var report = ContractTestSuite.Run(
                paths,
                options.RunId,
                Environment.GetEnvironmentVariable("PROJECT_SERVICE_RESDB_COMMIT") ?? "unknown",
                Environment.GetEnvironmentVariable("PROJECT_SERVICE_SOURCE_STATE") ?? "unknown");
            ContractReportWriter.Write(paths, report);
            Console.WriteLine(
                $"Project Service contract fixtures: {report.PassedCount}/{report.Fixtures.Count}");
            Console.WriteLine(
                $"Decision: {(report.Passed ? "ready_for_integration_c_service_host_slice" : "stop_and_fix_project_service_contract")}");
            Console.WriteLine($"Report Markdown: {Path.Combine(paths.ReportRoot, "report.md")}");
            return report.Passed ? 0 : 1;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

}

internal sealed record WorkerOptions(
    string ProjectRoot,
    string? RunId,
    bool Production,
    string RequestPath)
{
    public static WorkerOptions Parse(string[] args)
    {
        string? projectRoot = null;
        string? runId = null;
        string? mode = null;
        string? requestPath = null;
        for (var index = 0; index < args.Length; index++)
        {
            var option = args[index];
            var value = ReadValue(args, ref index, option);
            switch (option)
            {
                case "--project-root":
                    projectRoot = value;
                    break;
                case "--run-id":
                    runId = value;
                    break;
                case "--mode":
                    mode = value;
                    break;
                case "--request":
                    requestPath = value;
                    break;
                default:
                    throw new ArgumentException($"Unknown worker argument: {option}");
            }
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(mode);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestPath);
        if (mode is not ("poc" or "production") || (mode == "poc" && runId == null))
        {
            throw new ArgumentException("Worker mode or run identity is invalid.");
        }

        return new WorkerOptions(
            Path.GetFullPath(projectRoot),
            runId,
            mode == "production",
            Path.GetFullPath(requestPath));
    }

    private static string ReadValue(string[] args, ref int index, string option)
    {
        if (++index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
        {
            throw new ArgumentException($"Missing value for {option}.");
        }

        return args[index];
    }
}

internal sealed record FastWorkerOptions(
    string ProjectRoot,
    string? RunId,
    bool Production,
    string HandoffPath)
{
    public static FastWorkerOptions Parse(string[] args)
    {
        string? projectRoot = null;
        string? runId = null;
        string? mode = null;
        string? handoffPath = null;
        for (var index = 0; index < args.Length; index++)
        {
            var option = args[index];
            if (++index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
            {
                throw new ArgumentException($"Missing value for {option}.");
            }
            switch (option)
            {
                case "--project-root": projectRoot = args[index]; break;
                case "--run-id": runId = args[index]; break;
                case "--mode": mode = args[index]; break;
                case "--handoff": handoffPath = args[index]; break;
                default: throw new ArgumentException($"Unknown Fast Worker argument: {option}");
            }
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(mode);
        ArgumentException.ThrowIfNullOrWhiteSpace(handoffPath);
        if (mode is not ("poc" or "production") || (mode == "poc" && runId == null))
        {
            throw new ArgumentException("Fast Worker mode or run identity is invalid.");
        }
        return new FastWorkerOptions(
            Path.GetFullPath(projectRoot),
            runId,
            mode == "production",
            Path.GetFullPath(handoffPath));
    }
}

internal sealed record PocOptions(string ProjectRoot, string RunId)
{
    public static PocOptions Parse(string[] args)
    {
        string? projectRoot = null;
        string? runId = null;
        for (var index = 0; index < args.Length; index++)
        {
            var value = args[index];
            if (value == "--project-root")
            {
                projectRoot = ReadValue(args, ref index, value);
            }
            else if (value == "--run-id")
            {
                runId = ReadValue(args, ref index, value);
            }
            else
            {
                throw new ArgumentException($"Unknown argument: {value}");
            }
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        return new PocOptions(Path.GetFullPath(projectRoot), runId);
    }

    private static string ReadValue(string[] args, ref int index, string option)
    {
        if (++index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
        {
            throw new ArgumentException($"Missing value for {option}.");
        }

        return args[index];
    }
}
