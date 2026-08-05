using System.Diagnostics;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4SceneProfileV2CalibrationContractRunner
{
    private const string SuiteRevision =
        "unity-yaml-document-range-v4-scene-profile-v2-calibration-contract-slice-2";
    private const string ReportSchema =
        "unity-yaml-document-range-v4-scene-profile-v2-calibration-contract-report-v1";

    private readonly List<DocumentRangeV4SceneProfileV2ScaledPlanningReceipt> receipts =
        new();
    private readonly List<DocumentRangeV4GeneratedSourceReleaseReceipt> releaseReceipts =
        new();
    private string corpusRoot = string.Empty;

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        corpusRoot = options.CreateDocumentRangeV4SceneProfileV2ContractCorpusRunRoot();
        var fixtures = RunFixtures();
        var passed = fixtures.Count(value => value.Passed);
        var decision = passed == fixtures.Count
            ? "ready_for_document_range_v4_scene_profile_v2_calibration_implementation"
            : "stop_document_range_v4_scene_profile_v2_matrix_contract_failure";
        var report = new DocumentRangeV4SceneProfileV2CalibrationContractReport(
            ReportSchema,
            SuiteRevision,
            DocumentRangeV4SceneProfileV2CalibrationMatrix.ContractIdentity,
            DocumentRangeV4SceneProfileV2CalibrationMatrix.MatrixIdentity,
            options.RunId,
            started,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ??
                "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ??
                "unknown",
            DocumentRangeV4ProfileCodec.StructuralLaneLimit,
            DocumentRangeV4SceneProfileV2CalibrationMatrix.ContractScaleDivisor,
            decision,
            RepresentativeSourceExecuted: false,
            UnityExecuted: false,
            ProfileCandidateEmitted: false,
            fixtures,
            receipts.ToArray(),
            "This generated-only contract freezes the absolute Scene profile v2 " +
            "calibration axes, staged promotion rules, scaled planning behavior, " +
            "capacity arithmetic, and one-at-a-time generated-source lifecycle. " +
            "All scaled sources and reports remain below the selected output " +
            "project's Library/ResDB. It does not materialize the formal 256 MiB " +
            "through 2047 MiB matrix, compare end-to-end performance, emit or " +
            "promote a profile candidate, read Assets or Packages, read a " +
            "representative source, start Unity, call AssetDatabase, enable Scene " +
            "or Prefab, publish a generation, use network access, or modify project " +
            "or user configuration.");
        var reportRoot = options.CreateDocumentRangeV4SceneProfileV2ContractReportRunRoot();
        DocumentRangeV4SceneProfileV2CalibrationContractReportWriter.Write(
            reportRoot,
            report);

        Console.WriteLine(
            $"Document-range v4 Scene profile v2 matrix fixtures: {passed}/{fixtures.Count}");
        Console.WriteLine($"Scaled planning cells: {receipts.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine("Representative source executed: false");
        Console.WriteLine("Unity executed: false");
        Console.WriteLine(
            $"Report JSON: " +
            $"{Path.Combine(reportRoot, "document-range-v4-scene-profile-v2-contract.json")}");
        Console.WriteLine(
            $"Report Markdown: " +
            $"{Path.Combine(reportRoot, "document-range-v4-scene-profile-v2-contract.md")}");
        return passed == fixtures.Count ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunFixtures()
    {
        return new (string Name, Action Test)[]
        {
            ("matrix_identity_and_absolute_axes_are_frozen", MatrixAxesAreFrozen),
            ("profile_v2_candidates_validate_without_concurrency_fields",
                CandidatesValidate),
            ("contract_scaling_preserves_absolute_ratios", ScalingPreservesRatios),
            ("execution_stages_require_monotonic_promotion", StagesAreMonotonic),
            ("gib_capacity_arithmetic_exposes_31_32_33", CapacityArithmeticIsExplicit),
            ("scaled_planning_matrix_is_bounded_and_fail_closed", RunScaledPlanningMatrix),
            ("large_generated_sources_have_single_owner_lifecycle",
                GeneratedSourcesHaveSingleOwner),
            ("partial_generated_source_creation_is_released",
                PartialGeneratedSourceCreationIsReleased),
            ("formal_storage_reservation_fails_closed", FormalStorageFailsClosed),
            ("formal_proposal_uses_exact_profile_v2_identity",
                FormalProposalUsesProfileV2Identity),
            ("formal_report_receipts_exclude_source_paths_and_content",
                FormalReportReceiptsAreGeneric),
            ("matrix_receipts_exclude_source_identity_and_content", ReceiptsAreGeneric),
            ("contract_emits_no_profile_or_representative_authorization",
                NoProfileOrRepresentativeAuthorization)
        }.Select(value => RunOne(value.Name, value.Test)).ToArray();
    }

    private static ContractFixtureResult RunOne(string name, Action test)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            test();
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                true,
                ToMicroseconds(stopwatch.ElapsedTicks),
                null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                exception.ToString());
        }
    }

    private static void MatrixAxesAreFrozen()
    {
        Require(DocumentRangeV4SceneProfileV2CalibrationMatrix.SourceSizeClasses
                .SequenceEqual(MiB(256, 512, 1024, 2047)),
            "The profile v2 source-size classes changed.");
        Require(DocumentRangeV4SceneProfileV2CalibrationMatrix.TargetRangeCandidates
                .SequenceEqual(MiB(64, 96, 128)),
            "The profile v2 target grid changed.");
        Require(DocumentRangeV4SceneProfileV2CalibrationMatrix.ActivationThresholdCandidates
                .SequenceEqual(MiB(256, 512)),
            "The profile v2 activation-threshold grid changed.");
        Require(DocumentRangeV4SceneProfileV2CalibrationMatrix.BoundaryWindowCandidates
                .SequenceEqual(MiB(4, 8, 16, 32)),
            "The profile v2 boundary grid changed.");
        Require(DocumentRangeV4SceneProfileV2CalibrationMatrix.SmallTailCandidates
                .SequenceEqual(MiB(32, 64)),
            "The profile v2 tail grid changed.");
        Require(DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningAxes().Count == 24,
            "The profile v2 planning grid is not the exact target/window/tail product.");
        Require(DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningWorkloads
                .Select(value => value.CoverageClass)
                .ToHashSet(StringComparer.Ordinal)
                .IsSupersetOf(new[]
                {
                    "uniform_dense",
                    "uniform",
                    "uniform_sparse",
                    "alternating",
                    "boundary_limit_and_tie",
                    "short_tail",
                    "explicit_over_limit"
                }),
            "The profile v2 planning workload coverage changed.");
    }

    private static void CandidatesValidate()
    {
        foreach (var axes in DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningAxes())
        {
            foreach (var threshold in
                DocumentRangeV4SceneProfileV2CalibrationMatrix.ActivationThresholdCandidates)
            {
                Require(threshold >= checked(axes.TargetRangeBytes * 2),
                    "An activation threshold admits a nominal one-range workload.");
                var active = DocumentRangeV4CalibrationGeneratedData.CreateProbeProfile(
                    axes,
                    threshold,
                    profileId: "generated-scene-profile-v2-matrix-contract-fixture",
                    profileVersion: 2);
                Require(active.Profile.ProfileVersion == 2 &&
                    active.Profile.ProviderProfiles.Single().ParallelActivationThresholdBytes ==
                        threshold,
                    "A profile v2 matrix candidate did not survive strict validation.");
                var fieldNames = active.Profile.GetType().GetProperties()
                    .Select(value => value.Name)
                    .ToArray();
                Require(fieldNames.All(value =>
                        !value.Contains("WorkerCount", StringComparison.Ordinal) &&
                        !value.Contains("ParserCount", StringComparison.Ordinal) &&
                        !value.Contains("LaneLimit", StringComparison.Ordinal)),
                    "A profile v2 candidate exposed concurrency cardinality.");
            }
        }
    }

    private static void ScalingPreservesRatios()
    {
        var divisor = DocumentRangeV4SceneProfileV2CalibrationMatrix.ContractScaleDivisor;
        foreach (var source in DocumentRangeV4SceneProfileV2CalibrationMatrix.SourceSizeClasses)
        {
            Require(
                DocumentRangeV4SceneProfileV2CalibrationMatrix.ScaleBytes(source) * divisor ==
                    source,
                "A source-size class did not scale exactly.");
        }
        foreach (var axes in DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningAxes())
        {
            var scaled = DocumentRangeV4SceneProfileV2CalibrationMatrix.ScaleAxes(axes);
            Require(scaled.TargetRangeBytes * divisor == axes.TargetRangeBytes &&
                scaled.BoundarySearchBeforeBytes * divisor ==
                    axes.BoundarySearchBeforeBytes &&
                scaled.SmallTailBytes * divisor == axes.SmallTailBytes &&
                scaled.MaximumMergedRangeBytes * divisor == axes.MaximumMergedRangeBytes,
                "A planning axis did not preserve its absolute byte ratio.");
        }
    }

    private static void StagesAreMonotonic()
    {
        var stages = DocumentRangeV4SceneProfileV2CalibrationMatrix.ExecutionStages;
        Require(stages.Select(value => value.StageId).SequenceEqual(new[]
            {
                "planning", "semantic_256m", "discovery_1g", "final_2047m"
            }),
            "The profile v2 execution stage order changed.");
        for (var index = 1; index < stages.Count; index++)
        {
            Require(stages[index].RequiredStageId == stages[index - 1].StageId &&
                stages[index].SourceBytes > stages[index - 1].SourceBytes &&
                stages[index].AttemptsPerRoute == 3,
                "A profile v2 stage can bypass its predecessor or shrink its workload.");
        }
    }

    private static void CapacityArithmeticIsExplicit()
    {
        var mibibyte = DocumentRangeV4SceneProfileV2CalibrationMatrix.Mebibyte;
        var maximum = 2047L * mibibyte;
        Require(DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningEstimate(
                maximum, 64L * mibibyte) == 32 &&
            DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningEstimate(
                maximum, 96L * mibibyte) == 22 &&
            DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningEstimate(
                maximum, 128L * mibibyte) == 16,
            "The GiB source-class planning estimates changed.");
        Require(DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningEstimate(
                31L * 64 * mibibyte, 64L * mibibyte) == 31 &&
            DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningEstimate(
                32L * 64 * mibibyte, 64L * mibibyte) == 32 &&
            DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningEstimate(
                33L * 64 * mibibyte, 64L * mibibyte) == 33 &&
            DocumentRangeV4ProfileCodec.StructuralLaneLimit == 32,
            "The 31/32/33 lane capacity boundary is no longer explicit.");
    }

    private void RunScaledPlanningMatrix()
    {
        var axesGrid = DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningAxes();
        foreach (var workload in
            DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningWorkloads)
        {
            var scaled = DocumentRangeV4SceneProfileV2CalibrationMatrix.ScaleWorkload(workload);
            var lease = DocumentRangeV4GeneratedSourceLease.Acquire(corpusRoot, scaled);
            var source = lease.Source;
            try
            {
                foreach (var axes in axesGrid)
                {
                    var scaledAxes =
                        DocumentRangeV4SceneProfileV2CalibrationMatrix.ScaleAxes(axes);
                    var active = DocumentRangeV4CalibrationGeneratedData.CreateProbeProfile(
                        scaledAxes,
                        DocumentRangeV4SceneProfileV2CalibrationMatrix.ScaleBytes(
                            256L * DocumentRangeV4SceneProfileV2CalibrationMatrix.Mebibyte),
                        profileId: "generated-scene-profile-v2-scaled-planning-fixture",
                        profileVersion: 2);
                    var setup = DocumentRangeV4CalibrationGeneratedData.CreatePlanningSetup(
                        source,
                        active);
                    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    var planning = DocumentRangeV4CalibrationGeneratedData.Plan(
                        setup,
                        deadline.Token);
                    receipts.Add(new DocumentRangeV4SceneProfileV2ScaledPlanningReceipt(
                        workload.WorkloadId,
                        source.SourceLength,
                        scaledAxes.TargetRangeBytes,
                        scaledAxes.BoundarySearchBeforeBytes,
                        scaledAxes.SmallTailBytes,
                        planning.Receipt.Success,
                        planning.Receipt.ErrorCode,
                        planning.Plan?.FinalRangeCount ?? 0,
                        planning.Receipt.LogicalProbeBytes,
                        planning.Receipt.UniqueProbeBytes,
                        planning.Receipt.WorkerStartCount,
                        planning.Receipt.ParserStartCount,
                        planning.Receipt.FallbackCount));
                    Require(planning.Receipt.WorkerStartCount == 0 &&
                        planning.Receipt.ParserStartCount == 0 &&
                        planning.Receipt.FallbackCount == 0 &&
                        planning.Receipt.SourceCopyCount == 0 &&
                        planning.Receipt.YamlFragmentCount == 0,
                        "A scaled planning cell started runtime work or created source output.");
                    if (planning.Receipt.Success)
                    {
                        Require(planning.Plan is { FinalRangeCount: >= 2 and <= 32 } &&
                            planning.Receipt.UniqueProbeBytes < source.SourceLength,
                            "A successful scaled plan violated range or probe bounds.");
                    }
                    else
                    {
                        Require(planning.Plan == null &&
                            planning.Receipt.ErrorCode ==
                                DocumentRangeV4PlanningCodes.PlanFailed,
                            "A failed scaled plan did not fail closed at planning.");
                    }
                }
                var workloadReceipts = receipts
                    .Where(value => value.WorkloadId == workload.WorkloadId)
                    .ToArray();
                Require(
                    workload.ExpectedToHaveCandidate
                        ? workloadReceipts.Any(value => value.Success)
                        : workloadReceipts.All(value => !value.Success),
                    "A scaled planning workload did not preserve its candidate expectation.");
                Require(DocumentRangeV4CalibrationGeneratedData.IsUnchanged(source),
                    "Scaled planning modified its generated source or meta.");
            }
            finally
            {
                var released = lease.Release();
                releaseReceipts.Add(released);
                Require(released.SourceUnchanged && released.MetaUnchanged &&
                    released.DirectoryReleased && released.ErrorCode == null,
                    "A scaled generated source did not release cleanly.");
            }
        }
    }

    private void GeneratedSourcesHaveSingleOwner()
    {
        Require(Directory.GetDirectories(corpusRoot).Length == 0,
            "A scaled generated source remained after its planning cells completed.");
        Require(receipts.Count ==
            DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningWorkloads.Count *
            DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningAxes().Count,
            "The scaled planning matrix silently skipped a workload or axis.");
        Require(releaseReceipts.Count ==
                DocumentRangeV4SceneProfileV2CalibrationMatrix.PlanningWorkloads.Count &&
            releaseReceipts.All(value => value.SourceCreated &&
                value.SourceUnchanged && value.MetaUnchanged &&
                value.DirectoryReleased && value.ErrorCode == null),
            "A scaled source lease has an incomplete terminal receipt.");
    }

    private void PartialGeneratedSourceCreationIsReleased()
    {
        var workload = new DocumentRangeV4CalibrationWorkload(
            "partial_cleanup",
            "partial_cleanup_fixture",
            SourceBytes: 256 * 1024,
            DocumentTargetBytes: new[] { 64 * 1024 },
            ExternalReferencesPerDocument: 0,
            DiagnosticsPerDocument: 0,
            WorkerSkewMilliseconds: 0,
            SizeGrid: false,
            Specialized: true,
            BaselineFirst: true);
        var expectedDirectory = Path.Combine(corpusRoot, workload.VariantId);
        var failed = false;
        try
        {
            _ = DocumentRangeV4GeneratedSourceLease.Acquire(
                corpusRoot,
                workload,
                (root, value) =>
                {
                    var directory = Path.Combine(root, value.VariantId);
                    Directory.CreateDirectory(directory);
                    File.WriteAllText(
                        Path.Combine(directory, "partial-source.unity"),
                        "partial");
                    throw new IOException("Injected generated source creation failure.");
                });
        }
        catch (IOException)
        {
            failed = true;
        }
        Require(failed && !Directory.Exists(expectedDirectory),
            "A partial generated source survived a failed lease acquisition.");
    }

    private void FormalStorageFailsClosed()
    {
        var blocked = new DocumentRangeV4SceneProfileV2StorageGuard(
            corpusRoot,
            spillReservationBytes: 100,
            fixedHeadroomBytes: 200,
            _ => 399);
        var failedClosed = false;
        try
        {
            blocked.Reserve("fixture", "blocked", sourceBytes: 100);
        }
        catch (DocumentRangeV4SceneProfileV2StorageBlockedException)
        {
            failedClosed = true;
        }
        Require(failedClosed && blocked.Receipts is
            [
                {
                    Passed: false,
                    RequiredAvailableBytes: 400,
                    ErrorCode:
                        DocumentRangeV4SceneProfileV2CalibrationCodes.StorageBlocked
                }
            ],
            "The formal storage reservation did not fail closed at its exact budget.");

        var admitted = new DocumentRangeV4SceneProfileV2StorageGuard(
            corpusRoot,
            spillReservationBytes: 100,
            fixedHeadroomBytes: 200,
            _ => 400);
        var receipt = admitted.Reserve("fixture", "admitted", sourceBytes: 100);
        Require(receipt.Passed && receipt.RequiredAvailableBytes == 400,
            "The formal storage reservation rejected an exact-fit budget.");
    }

    private static void FormalProposalUsesProfileV2Identity()
    {
        var mibibyte = DocumentRangeV4SceneProfileV2CalibrationMatrix.Mebibyte;
        var axes = new DocumentRangeV4CalibrationAxes(
            TargetRangeBytes: 64 * mibibyte,
            BoundarySearchBeforeBytes: 16 * mibibyte,
            BoundarySearchAfterBytes: 16 * mibibyte,
            SmallTailBytes: 32 * mibibyte,
            MaximumMergedRangeBytes: 96 * mibibyte,
            WorkerBatchTargetBytes: 64 * 1024,
            WorkerBatchItemLimit: 1024);
        var semantics = new DocumentRangeV4CalibrationSemanticReceipt(
            Success: true,
            DocumentCount: 4,
            PhysicalLineCount: 16,
            FactCount: 4,
            DiagnosticCount: 4,
            SourceSha256: new string('a', 64),
            FactSha256: new string('b', 64),
            DiagnosticSha256: new string('c', 64),
            ErrorCode: null,
            ErrorMessage: null);
        var phases = new DocumentRangeV4CalibrationPhaseReceipt(
            PlanningMicroseconds: 100,
            ParserSpanMicroseconds: 1000,
            ParserOverlapMicroseconds: 500,
            MaximumConcurrentParsers: 2,
            IntegrityMicroseconds: 100,
            ReductionMicroseconds: 100,
            MaximumWorkerThreadAllocatedBytes: 512 * mibibyte,
            TotalWorkerThreadAllocatedBytes: 1024 * mibibyte,
            IntegrityThreadAllocatedBytes: 1 * mibibyte,
            ReductionThreadAllocatedBytes: 1 * mibibyte);
        var process = new DocumentRangeV4CalibrationProcessReceipt(
            WallMicroseconds: 10_000_000,
            ProcessCpuMilliseconds: 100,
            StartingWorkingSetBytes: 64 * mibibyte,
            PeakWorkingSetBytes: 128 * mibibyte,
            ManagedAllocatedBytes: 1026 * mibibyte,
            Gen0Collections: 1,
            Gen1Collections: 0,
            Gen2Collections: 0,
            LohSizeBeforeBytes: 0,
            LohSizeAfterBytes: 0,
            ProcessIoAvailable: false,
            ProcessReadBytes: null,
            ProcessWriteBytes: null,
            ProcessReadOperations: null,
            ProcessWriteOperations: null,
            WorkingSetSampleCount: 1);
        var attempt = new DocumentRangeV4CalibrationAttempt(
            "document_range_v4",
            "first_touch",
            "cold",
            AttemptNumber: 1,
            CompleteFileDeadlineMilliseconds: 900_000,
            Success: true,
            ErrorCode: null,
            ErrorMessage: null,
            FinalRangeCount: 4,
            LogicalProbeBytes: 1024,
            LogicalSourceReadAmplification: 2,
            SpillWriteBytes: 0,
            SpillReplayBytes: 0,
            LaneSpillReceipts:
                Array.Empty<DocumentRangeV4CalibrationLaneSpillReceipt>(),
            SourceUnchanged: true,
            MetaUnchanged: true,
            TerminalOwnershipBalanced: true,
            NoSharedDataPathWait: true,
            semantics,
            phases,
            process);
        var workload = new DocumentRangeV4CalibrationWorkload(
            "profile_v2_proposal_fixture",
            "profile_v2_proposal_fixture",
            SourceBytes: 256 * mibibyte,
            DocumentTargetBytes: new[] { 64 * 1024 },
            ExternalReferencesPerDocument: 1,
            DiagnosticsPerDocument: 1,
            WorkerSkewMilliseconds: 0,
            SizeGrid: false,
            Specialized: true,
            BaselineFirst: true);
        var cell = new DocumentRangeV4CalibrationCell(
            workload,
            axes,
            PlanSucceeded: true,
            PlanErrorCode: null,
            PlanErrorMessage: null,
            PlannedRangeCount: 4,
            UniqueProbeBytes: 1024,
            BaselineAttempts: new[] { attempt with { Route = "single_stream" } },
            V4Attempts: new[] { attempt },
            WarmWallRatio: 0.8,
            GateFailures: Array.Empty<string>());
        var proposal = DocumentRangeV4CalibrationProposalFactory.Build(
            DocumentRangeV4SceneProfileV2CalibrationCodes.ReadyForReview,
            DocumentRangeV4SceneProfileV2CalibrationCodes.DeferNoCandidate,
            DocumentRangeV4SceneProfileV2CalibrationMatrix.CandidateProfileId,
            DocumentRangeV4SceneProfileV2CalibrationMatrix.CandidateProfileVersion,
            activationThresholdBytes: 256 * mibibyte,
            axes,
            new[] { cell },
            Array.Empty<string>());
        Require(proposal.Candidate is
            {
                ProfileId:
                    DocumentRangeV4SceneProfileV2CalibrationMatrix.CandidateProfileId,
                ProfileVersion:
                    DocumentRangeV4SceneProfileV2CalibrationMatrix.CandidateProfileVersion
            } &&
            proposal.ConfigurationHash is { Length: 64 } &&
            proposal.CanonicalJson != null,
            "The formal proposal factory did not emit the exact v2 review identity.");
        var formula = proposal.ResourceFormula ?? throw new InvalidOperationException(
            "The formal proposal omitted its resource formula.");
        var candidate = proposal.Candidate ?? throw new InvalidOperationException(
            "The formal proposal omitted its candidate.");
        Require(formula.MaximumWorkerThreadAllocatedBytes == 512 * mibibyte &&
            formula.MaximumPerLaneWorkingSetShareBytes == 32 * mibibyte &&
            formula.PerLaneMemoryReservationBytes == 64 * mibibyte &&
            candidate.PerLaneMemoryReservationBytes == 64 * mibibyte,
            "Cumulative allocation churn was treated as simultaneous lane residency.");
    }

    private static void FormalReportReceiptsAreGeneric()
    {
        var names = new[]
        {
            typeof(DocumentRangeV4SceneProfileV2PlanningCell),
            typeof(DocumentRangeV4SceneProfileV2Candidate),
            typeof(DocumentRangeV4SceneProfileV2CandidateResult),
            typeof(DocumentRangeV4SceneProfileV2StorageReceipt)
        }.SelectMany(value => value.GetProperties())
            .Select(value => value.Name)
            .ToArray();
        Require(names.All(value =>
                !value.Contains("Path", StringComparison.Ordinal) &&
                !value.Contains("Content", StringComparison.Ordinal) &&
                !value.Contains("Guid", StringComparison.Ordinal)),
            "A formal profile v2 receipt exposes a source path or source content.");
    }

    private static void ReceiptsAreGeneric()
    {
        var names = typeof(DocumentRangeV4SceneProfileV2ScaledPlanningReceipt)
            .GetProperties()
            .Select(value => value.Name)
            .ToArray();
        Require(names.All(value =>
                !value.Contains("Path", StringComparison.Ordinal) &&
                !value.Contains("Content", StringComparison.Ordinal) &&
                !value.Contains("Identity", StringComparison.Ordinal) &&
                !value.Contains("Guid", StringComparison.Ordinal)),
            "A profile v2 matrix receipt exposes source identity or content.");
    }

    private static void NoProfileOrRepresentativeAuthorization()
    {
        Require(DocumentRangeV4SceneProfileV2CalibrationMatrix.CandidateProfileVersion == 2 &&
            DocumentRangeV4SceneProfileV2CalibrationMatrix.CandidateProfileId ==
                "generated-scene-profile-review-v2" &&
            DocumentRangeV4SceneProfileV2CalibrationMatrix.MatrixIdentity.EndsWith(
                "/v1",
                StringComparison.Ordinal),
            "The profile v2 review identity changed.");
    }

    private static long[] MiB(params int[] values)
    {
        return values.Select(value => checked(
            (long)value * DocumentRangeV4SceneProfileV2CalibrationMatrix.Mebibyte)).ToArray();
    }

    private static long ToMicroseconds(long ticks)
    {
        return checked(ticks * 1_000_000L / Stopwatch.Frequency);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
