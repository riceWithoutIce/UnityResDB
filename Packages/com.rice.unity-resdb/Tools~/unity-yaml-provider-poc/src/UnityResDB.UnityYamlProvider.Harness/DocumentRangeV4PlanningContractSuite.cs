using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4PlanningContractRunner
{
    private const string SuiteRevision =
        "unity-yaml-automatic-document-range-parallelism-v4-planning-slice-3";
    private const string ReportSchema =
        "unity-yaml-document-range-v4-planning-contract-report-v1";

    private readonly List<DocumentRangeV4PlanningReceipt> receipts = new();
    private string corpusRoot = string.Empty;

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        corpusRoot = options.CreateDocumentRangeV4PlanningCorpusRunRoot();
        var fixtures = RunFixtures();
        var decision = fixtures.All(value => value.Passed)
            ? "ready_for_capacity_admission_and_start_gate"
            : "stop_document_range_v4_planning_contract_failure";
        var report = new DocumentRangeV4PlanningContractReport(
            ReportSchema,
            SuiteRevision,
            DocumentRangeV4ProfileCodec.ContractIdentity,
            DocumentRangeV4ProviderCapabilityRegistry.RegistryVersion,
            options.RunId,
            started,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ?? "unknown",
            DocumentRangeV4AutomaticPlanner.ProbeBufferBytes,
            DocumentRangeV4AutomaticPlanner.MaximumProbeOverheadBytes,
            decision,
            fixtures,
            receipts.ToArray(),
            "This generated-only suite validates immutable automatic range planning after " +
            "v4 Provider admission and before capacity or resource admission. It uses " +
            "absolute byte targets, asymmetric bounded local probes, complete Unity YAML " +
            "document starts, deterministic tail handling, and canonical plan identities. " +
            "Scaled source sizes and profile values are contract fixtures, not defaults or " +
            "calibration proposals. The planner opens no write handle, creates no source " +
            "copy or YAML fragment, starts no worker or Parser, performs no fallback, and " +
            "does not execute capacity admission, Unity, AssetDatabase, or representative " +
            "project evidence. Generated corpus and reports remain below the selected " +
            "output project's Library/ResDB and contain no source path, source content, or " +
            "source/meta identity value.");
        var reportRoot = options.CreateDocumentRangeV4PlanningReportRunRoot();
        DocumentRangeV4PlanningContractReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range v4 planning fixtures: " +
            $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine(
            $"Report JSON: " +
            $"{Path.Combine(reportRoot, "document-range-v4-planning-report.json")}");
        Console.WriteLine(
            $"Report Markdown: " +
            $"{Path.Combine(reportRoot, "document-range-v4-planning-report.md")}");
        return fixtures.All(value => value.Passed) ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunFixtures()
    {
        return new (string Name, Action Test)[]
        {
            ("absolute_targets_do_not_accumulate_boundary_drift", AbsoluteTargetsDoNotDrift),
            ("asymmetric_windows_and_lower_tie_break_are_exact", AsymmetricWindowsAndTieBreak),
            ("small_tail_merge_and_preserve_are_deterministic", SmallTailIsDeterministic),
            ("ranges_cover_source_and_map_one_to_one", RangeCoverageAndOwnership),
            ("first_document_header_is_never_selected_as_a_cut", FirstDocumentIsNotCut),
            ("missing_boundary_fails_closed_without_runtime_activity", MissingBoundaryFailsClosed),
            ("planning_cancellation_releases_probe_resources", CancellationReleasesResources),
            ("probes_are_local_bounded_and_never_complete_preread", ProbesAreBounded),
            ("whole_source_probe_is_rejected_before_read", WholeSourceProbeIsRejected),
            ("plan_identity_binds_all_frozen_inputs", PlanIdentityBindsInputs),
            ("planning_hands_33_ranges_to_capacity_admission", ThirtyThreeRangesRemainVisible),
            ("admission_identity_mismatch_fails_before_read", AdmissionMismatchFailsBeforeRead),
            ("invalid_active_profile_fails_before_read", InvalidActiveProfileFailsBeforeRead),
            ("receipts_exclude_source_identity_path_and_content", ReceiptsExcludeSourceDetails),
            ("all_planning_paths_leave_source_and_meta_unchanged", InputsRemainUnchanged)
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

    private void AbsoluteTargetsDoNotDrift()
    {
        var source = CreateSource(
            "absolute-targets",
            sourceLength: 15_000,
            4_608,
            8_192,
            8_704,
            12_288);
        var setup = CreateSetup(
            source,
            CreateActiveProfile(4_096, 1_024, 1_024, 1_024, 5_120));
        var result = Plan(setup);
        var plan = result.Plan ?? throw new InvalidOperationException(
            "The absolute-target fixture did not produce a plan.");
        Require(result.Receipt.Success,
            "The absolute-target fixture did not plan successfully.");
        Require(plan.BoundaryProbes.Select(value => value.NominalByteOffset)
                .SequenceEqual(new long[] { 4_096, 8_192, 12_288 }),
            "Planning nominals drifted from absolute k * target offsets.");
        Require(plan.BoundaryProbes.Select(value => value.SelectedByteOffset)
                .SequenceEqual(new long?[] { 4_608, 8_192, 12_288 }),
            "The planner reused previous-cut-relative targets.");
        Require(plan.Ranges[2].KnownDocumentStartByteOffsets
                .SequenceEqual(new long[] { 8_192, 8_704 }),
            "Bounded probes did not freeze the known local document starts.");
    }

    private void AsymmetricWindowsAndTieBreak()
    {
        var source = CreateSource(
            "asymmetric-window",
            sourceLength: 10_000,
            3_840,
            4_352,
            8_192);
        var setup = CreateSetup(
            source,
            CreateActiveProfile(4_096, 512, 1_024, 512, 4_608));
        var result = Plan(setup);
        var plan = result.Plan ?? throw new InvalidOperationException(
            "The asymmetric-window fixture did not produce a plan.");
        Require(result.Receipt.Success,
            "The asymmetric-window fixture did not plan successfully.");
        var first = plan.BoundaryProbes[0];
        Require(first.SearchStartByteOffset == 3_584 &&
            first.SearchEndByteOffsetInclusive == 5_120 &&
            first.SelectedByteOffset == 3_840,
            "The asymmetric window or lower-offset tie-break changed.");
    }

    private void SmallTailIsDeterministic()
    {
        var active = CreateActiveProfile(4_096, 1_024, 1_024, 1_024, 5_120);
        var merged = Plan(CreateSetup(
            CreateSource("tail-merged", 5_120, 4_096),
            active));
        var preserved = Plan(CreateSetup(
            CreateSource("tail-preserved", 5_632, 4_608),
            active));
        Require(merged.Plan is { FinalRangeCount: 1 } &&
            merged.Plan.Ranges[0].Length == 5_120 &&
            merged.Plan.BoundaryProbes.Single().Applied == false &&
            merged.Plan.PlanningRangeEstimate == 2,
            "An exactly-small tail was not merged within the maximum merged range.");
        Require(preserved.Plan is { FinalRangeCount: 2 } &&
            preserved.Plan.Ranges[1].Length == 1_024 &&
            preserved.Plan.BoundaryProbes.Single().Applied,
            "A small tail was hidden even though its merge would exceed the absolute limit.");
    }

    private void RangeCoverageAndOwnership()
    {
        var source = CreateSource(
            "coverage",
            sourceLength: 15_000,
            4_608,
            8_192,
            8_704,
            12_288);
        var result = Plan(CreateSetup(
            source,
            CreateActiveProfile(4_096, 1_024, 1_024, 1_024, 5_120)));
        var plan = result.Plan ?? throw new InvalidOperationException(
            "The coverage fixture did not produce a plan.");
        var nextByte = 0L;
        for (var index = 0; index < plan.Ranges.Count; index++)
        {
            var range = plan.Ranges[index];
            Require(range.RangeIndex == index && range.WorkerIndex == index &&
                range.ParserIndex == index && range.StartByteOffset == nextByte &&
                range.Length > 0,
                "A final range has a gap, overlap, duplicate, or ownership mismatch.");
            Require(index == 0
                    ? range.OwnsDirectiveEnvelope &&
                        range.KnownDocumentStartByteOffsets.Contains(source.FirstDocumentStart)
                    : !range.OwnsDirectiveEnvelope &&
                        range.KnownDocumentStartByteOffsets[0] == range.StartByteOffset,
                "A final range does not own the required complete document boundary.");
            nextByte = range.EndByteOffsetExclusive;
        }
        Require(nextByte == source.Length && plan.FinalRangeCount == plan.WorkerCount &&
            plan.WorkerCount == plan.ParserCount &&
            result.Receipt.WorkerStartCount == 0 &&
            result.Receipt.ParserStartCount == 0,
            "Range coverage or one-range/one-worker/one-Parser planning changed.");
    }

    private void FirstDocumentIsNotCut()
    {
        var starts = new long[]
        {
            300, 512, 768, 1_024, 1_280, 1_536, 1_792
        };
        var source = CreateSource("first-document", 2_048, starts);
        var result = Plan(CreateSetup(
            source,
            CreateActiveProfile(256, 220, 64, 256, 512)));
        Require(result.Plan != null &&
            result.Plan.BoundaryProbes[0].SearchStartByteOffset <=
                source.FirstDocumentStart &&
            result.Plan.Ranges[0].EndByteOffsetExclusive == 300 &&
            result.Plan.Ranges[0].KnownDocumentStartByteOffsets[0] ==
                source.FirstDocumentStart,
            "The admission-validated first document header was selected as a cut.");
    }

    private void MissingBoundaryFailsClosed()
    {
        var source = CreateSource("missing-boundary", sourceLength: 10_000);
        var before = Snapshot(source);
        var result = Plan(CreateSetup(
            source,
            CreateActiveProfile(4_096, 512, 512, 512, 4_608)));
        Require(!result.Receipt.Success && result.Plan == null &&
            result.Receipt.ErrorCode == DocumentRangeV4PlanningCodes.PlanFailed &&
            result.Receipt.FinalRangeCount == 0 &&
            result.Receipt.WorkerStartCount == 0 &&
            result.Receipt.ParserStartCount == 0 &&
            result.Receipt.FallbackCount == 0 &&
            result.Receipt.ProbeBufferRentCount ==
                result.Receipt.ProbeBufferReturnCount,
            "A missing boundary did not fail closed as parallel_range_plan_failed.");
        RequireUnchanged(source, before);
    }

    private void CancellationReleasesResources()
    {
        var source = CreateSource("cancelled", 10_000, 4_096, 8_192);
        var before = Snapshot(source);
        using var cancellation = new CancellationTokenSource();
        var setup = CreateSetup(
            source,
            CreateActiveProfile(4_096, 512, 512, 512, 4_608));
        var result = Plan(
            setup,
            hooks: new DocumentRangeV4PlanningHooks(_ => cancellation.Cancel()),
            cancellationToken: cancellation.Token);
        Require(!result.Receipt.Success && result.Plan == null &&
            result.Receipt.ErrorCode == DocumentRangeV4PlanningCodes.Cancelled &&
            result.Receipt.LogicalProbeBytes > 0 &&
            result.Receipt.ProbeBufferRentCount == 1 &&
            result.Receipt.ProbeBufferReturnCount == 1 &&
            result.Receipt.FinalRangeCount == 0 &&
            result.Receipt.WorkerStartCount == 0 &&
            result.Receipt.ParserStartCount == 0,
            "Cancellation did not stop planning and release its probe buffer.");
        RequireUnchanged(source, before);
    }

    private void ProbesAreBounded()
    {
        var source = CreateSource(
            "bounded-probes",
            sourceLength: 15_000,
            4_608,
            8_192,
            8_704,
            12_288);
        var before = Snapshot(source);
        var filesBefore = Directory.GetFiles(source.DirectoryPath).Order().ToArray();
        var active = CreateActiveProfile(4_096, 1_024, 1_024, 1_024, 5_120);
        var result = Plan(CreateSetup(source, active));
        var maximumProbe = checked(
            active.Profile.BoundarySearchBeforeBytes +
            active.Profile.BoundarySearchAfterBytes +
            DocumentRangeV4AutomaticPlanner.MaximumProbeOverheadBytes);
        Require(result.Receipt.Success && result.Plan != null &&
            result.Receipt.MaximumSingleProbeBytes <= maximumProbe &&
            result.Receipt.UniqueProbeBytes < source.Length &&
            result.Receipt.LogicalProbeBytes >= result.Receipt.UniqueProbeBytes &&
            result.Receipt.BoundaryProbes.All(value =>
                value.SelectedByteOffset >= value.SearchStartByteOffset &&
                value.SelectedByteOffset <= value.SearchEndByteOffsetInclusive) &&
            result.Receipt.SourceCopyCount == 0 &&
            result.Receipt.YamlFragmentCount == 0 &&
            result.Receipt.WorkerStartCount == 0 &&
            result.Receipt.ParserStartCount == 0 &&
            result.Receipt.FallbackCount == 0,
            "Planning exceeded its bounded local-probe or zero-runtime contract.");
        Require(filesBefore.SequenceEqual(Directory.GetFiles(source.DirectoryPath).Order()),
            "Planning created a source copy, YAML fragment, or other generated file.");
        RequireUnchanged(source, before);
    }

    private void WholeSourceProbeIsRejected()
    {
        var source = CreateSource("whole-source-probe", 128, 64);
        var result = Plan(CreateSetup(
            source,
            CreateActiveProfile(64, 63, 63, 64, 128)));
        Require(!result.Receipt.Success && result.Plan == null &&
            result.Receipt.ErrorCode == DocumentRangeV4PlanningCodes.PlanFailed &&
            result.Receipt.LogicalProbeBytes == 0 &&
            result.Receipt.UniqueProbeBytes == 0 &&
            result.Receipt.ProbeBufferRentCount == 1 &&
            result.Receipt.ProbeBufferReturnCount == 1,
            "A whole-source planning probe was not rejected before reading.");
    }

    private void PlanIdentityBindsInputs()
    {
        var source = CreateSource(
            "plan-identity",
            sourceLength: 15_000,
            4_608,
            8_192,
            8_704,
            12_288);
        var active = CreateActiveProfile(4_096, 1_024, 1_024, 1_024, 5_120);
        var setup = CreateSetup(source, active);
        var first = Plan(setup);
        var repeated = Plan(setup);
        var firstPlan = first.Plan ?? throw new InvalidOperationException(
            "The first identity fixture did not produce a plan.");
        var repeatedPlan = repeated.Plan ?? throw new InvalidOperationException(
            "The repeated identity fixture did not produce a plan.");
        Require(firstPlan.PlanIdentity == repeatedPlan.PlanIdentity &&
            firstPlan.Ranges.Select(value => (
                    value.RangeIndex,
                    value.StartByteOffset,
                    value.EndByteOffsetExclusive))
                .SequenceEqual(repeatedPlan.Ranges.Select(value => (
                    value.RangeIndex,
                    value.StartByteOffset,
                    value.EndByteOffsetExclusive))) &&
            firstPlan.Ranges.SelectMany(value => value.KnownDocumentStartByteOffsets)
                .SequenceEqual(repeatedPlan.Ranges.SelectMany(value =>
                    value.KnownDocumentStartByteOffsets)),
            "Identical frozen planning inputs produced a different plan identity or range set.");

        var identities = new HashSet<string>(StringComparer.Ordinal)
        {
            firstPlan.PlanIdentity
        };
        AddIdentity(identities, Plan(setup with
        {
            Identity = setup.Identity with { SourceIdentityHash = HashToken("source-drift") }
        }));
        AddIdentity(identities, Plan(setup with
        {
            Identity = setup.Identity with { MetaIdentityHash = HashToken("meta-drift") }
        }));
        AddIdentity(identities, Plan(setup with
        {
            Identity = setup.Identity with { PairIdentityHash = HashToken("pair-drift") }
        }));
        AddIdentity(identities, Plan(setup with
        {
            EngineBinaryHash = HashToken("engine-binary-drift")
        }));

        var changedProfile = CreateActiveProfile(
            4_096,
            1_024,
            1_024,
            1_024,
            5_120,
            profileVersion: 2);
        AddIdentity(identities, Plan(CreateSetup(source, changedProfile)));

        var epoch = checked(active.ProfileEpoch + 1);
        AddIdentity(identities, Plan(setup with
        {
            ActiveProfile = active with { ProfileEpoch = epoch },
            Ticket = setup.Ticket with { ProfileEpoch = epoch }
        }));

        var changedIntervals = CreateSource(
            "plan-identity-interval-drift",
            sourceLength: 15_000,
            4_608,
            8_448,
            12_288);
        var changedIntervalSetup = CreateSetup(changedIntervals, active) with
        {
            Identity = setup.Identity
        };
        AddIdentity(identities, Plan(changedIntervalSetup));
        Require(identities.Count == 8,
            "Plan identity did not bind every source/meta/profile/binary/range input.");
    }

    private void ThirtyThreeRangesRemainVisible()
    {
        var documentStarts = Enumerable.Range(1, 32)
            .Select(value => (long)value * 256)
            .ToArray();
        var source = CreateSource("thirty-three-ranges", 33L * 256, documentStarts);
        var result = Plan(CreateSetup(
            source,
            CreateActiveProfile(256, 32, 32, 128, 384)));
        Require(result.Plan is
            {
                FinalRangeCount: 33,
                WorkerCount: 33,
                ParserCount: 33,
                PlanningRangeEstimate: 33
            } &&
            result.Receipt.Success && result.Receipt.WorkerStartCount == 0 &&
            result.Receipt.ParserStartCount == 0,
            "Planning clamped or hid a 33-range plan before capacity admission.");
    }

    private void AdmissionMismatchFailsBeforeRead()
    {
        var source = CreateSource("admission-mismatch", 10_000, 4_096, 8_192);
        var setup = CreateSetup(
            source,
            CreateActiveProfile(4_096, 512, 512, 512, 4_608));
        var result = Plan(setup with
        {
            Ticket = setup.Ticket with
            {
                ConfigurationHash = HashToken("mismatched-configuration")
            }
        });
        Require(!result.Receipt.Success && result.Plan == null &&
            result.Receipt.ErrorCode == DocumentRangeV4PlanningCodes.PlanFailed &&
            result.Receipt.LogicalProbeBytes == 0 &&
            result.Receipt.ProbeBufferRentCount == 0 &&
            result.Receipt.WorkerStartCount == 0 &&
            result.Receipt.ParserStartCount == 0 &&
            result.Receipt.FallbackCount == 0,
            "An admission identity mismatch reached source planning or runtime activity.");
    }

    private void InvalidActiveProfileFailsBeforeRead()
    {
        var source = CreateSource("invalid-active-profile", 10_000, 4_096, 8_192);
        var setup = CreateSetup(
            source,
            CreateActiveProfile(4_096, 512, 512, 512, 4_608));
        var result = Plan(setup with
        {
            ActiveProfile = setup.ActiveProfile with
            {
                Profile = setup.ActiveProfile.Profile with { TargetRangeBytes = 0 }
            }
        });
        Require(!result.Receipt.Success && result.Plan == null &&
            result.Receipt.ErrorCode == DocumentRangeV4PlanningCodes.PlanFailed &&
            result.Receipt.LogicalProbeBytes == 0 &&
            result.Receipt.ProbeBufferRentCount == 0 &&
            result.Receipt.WorkerStartCount == 0 &&
            result.Receipt.ParserStartCount == 0 &&
            result.Receipt.FallbackCount == 0,
            "An invalid active profile escaped fail-closed pre-read planning validation.");
    }

    private static void ReceiptsExcludeSourceDetails()
    {
        var names = typeof(DocumentRangeV4PlanningReceipt).GetProperties()
            .Select(value => value.Name)
            .ToArray();
        Require(names.All(value =>
            !value.Contains("Path", StringComparison.Ordinal) &&
            !value.Contains("Content", StringComparison.Ordinal) &&
            !value.Contains("SourceIdentity", StringComparison.Ordinal) &&
            !value.Contains("MetaIdentity", StringComparison.Ordinal) &&
            !value.Contains("PairIdentity", StringComparison.Ordinal)),
            "Planning receipts expose a source path, source content, or source/meta identity.");
    }

    private void InputsRemainUnchanged()
    {
        var successSource = CreateSource(
            "unchanged-success",
            10_000,
            4_096,
            8_192);
        var failureSource = CreateSource("unchanged-failure", 10_000);
        var cancelledSource = CreateSource(
            "unchanged-cancelled",
            10_000,
            4_096,
            8_192);
        var active = CreateActiveProfile(4_096, 512, 512, 512, 4_608);
        var successBefore = Snapshot(successSource);
        var failureBefore = Snapshot(failureSource);
        var cancelledBefore = Snapshot(cancelledSource);

        var success = Plan(CreateSetup(successSource, active));
        var failure = Plan(CreateSetup(failureSource, active));
        using var cancellation = new CancellationTokenSource();
        var cancelled = Plan(
            CreateSetup(cancelledSource, active),
            hooks: new DocumentRangeV4PlanningHooks(_ => cancellation.Cancel()),
            cancellationToken: cancellation.Token);
        Require(success.Receipt.Success &&
            failure.Receipt.ErrorCode == DocumentRangeV4PlanningCodes.PlanFailed &&
            cancelled.Receipt.ErrorCode == DocumentRangeV4PlanningCodes.Cancelled,
            "The immutability fixture did not exercise success, failure, and cancellation.");
        RequireUnchanged(successSource, successBefore);
        RequireUnchanged(failureSource, failureBefore);
        RequireUnchanged(cancelledSource, cancelledBefore);
    }

    private PlanningSetup CreateSetup(
        GeneratedSource source,
        DocumentRangeV4ActiveProfile active)
    {
        var prefix = File.ReadAllBytes(source.SourcePath)
            .AsMemory(0, (int)Math.Min(
                source.Length,
                DocumentRangeV4UnityYamlPrefixClassifier.MaximumPrefixProbeBytes));
        var admission = DocumentRangeV4AdmissionFilter.Evaluate(
            "Generated/Source.unity",
            active,
            new DocumentRangeV4SourceMetaIdentityAdmission(
                SourceIdentitySucceeded: true,
                MetaIdentitySucceeded: true,
                PairIdentitySucceeded: true,
                StableSourceLength: source.Length),
            prefix);
        var ticket = admission.Ticket ?? throw new InvalidOperationException(
            "The generated planning source did not receive an admission ticket.");
        Require(admission.Receipt.ParallelAttemptAdmitted,
            "The generated planning source did not pass v4 Provider admission.");
        Require(ticket.FirstDocumentStartByteOffset == source.FirstDocumentStart,
            "Provider admission did not bind the first complete document start.");

        var sourceHash = Sha256File(source.SourcePath);
        var metaHash = Sha256File(source.MetaPath);
        return new PlanningSetup(
            source,
            active,
            ticket,
            new DocumentRangeV4PlanningIdentity(
                sourceHash,
                metaHash,
                HashToken(sourceHash + ":" + metaHash)),
            HashToken("generated-engine-binary-v1"));
    }

    private DocumentRangeV4PlanningResult Plan(
        PlanningSetup setup,
        DocumentRangeV4PlanningHooks? hooks = null,
        CancellationToken cancellationToken = default)
    {
        using var sourceHandle = File.OpenHandle(
            setup.Source.SourcePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            FileOptions.RandomAccess);
        var result = DocumentRangeV4AutomaticPlanner.TryCreate(
            sourceHandle,
            new DocumentRangeV4PlanningRequest(
                setup.ActiveProfile,
                setup.Ticket,
                setup.Identity,
                setup.EngineBinaryHash,
                hooks),
            cancellationToken);
        receipts.Add(result.Receipt);
        return result;
    }

    private static DocumentRangeV4ActiveProfile CreateActiveProfile(
        long targetRangeBytes,
        long boundarySearchBeforeBytes,
        long boundarySearchAfterBytes,
        long smallTailBytes,
        long maximumMergedRangeBytes,
        int profileVersion = 1)
    {
        var candidate = new DocumentRangeV4ProfileCandidate(
            DocumentRangeV4ProfileCodec.ProfileSchema,
            DocumentRangeV4ProfileCodec.ContractIdentity,
            "generated-automatic-planning-fixture",
            profileVersion,
            Enabled: true,
            targetRangeBytes,
            boundarySearchBeforeBytes,
            boundarySearchAfterBytes,
            smallTailBytes,
            maximumMergedRangeBytes,
            DeadlineMilliseconds: 30_000,
            MaximumProcessWorkingSetBytes: 64L * 1024 * 1024,
            MaximumSessionSpillBytes: 16L * 1024 * 1024,
            WorkerBatchTargetBytes: 1_024,
            WorkerBatchItemLimit: 64,
            PerLaneMemoryReservationBytes: 4L * 1024 * 1024,
            CoordinatorMemoryReservationBytes: 2L * 1024 * 1024,
            IntegrityMemoryReservationBytes: 2L * 1024 * 1024,
            ReductionMemoryReservationBytes: 2L * 1024 * 1024,
            new[]
            {
                new DocumentRangeV4ProviderProfile(
                    DocumentRangeV4ProviderKinds.Scene,
                    Enabled: true,
                    ParallelActivationThresholdBytes: 1)
            });
        var store = new DocumentRangeV4ProfileStore();
        var update = store.TryPromote(DocumentRangeV4ProfileCodec.SerializeCandidate(candidate));
        Require(update is { Accepted: true, Changed: true } && store.Active != null,
            "The generated planning profile did not promote.");
        return store.Active ?? throw new InvalidOperationException(
            "The promoted planning profile is unavailable.");
    }

    private GeneratedSource CreateSource(
        string fixtureName,
        long sourceLength,
        params long[] additionalDocumentStarts)
    {
        var directory = Path.Combine(corpusRoot, fixtureName);
        Directory.CreateDirectory(directory);
        var sourcePath = Path.Combine(directory, "generated-source.unity");
        var metaPath = sourcePath + ".meta";
        var prefix = Encoding.UTF8.GetBytes(
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
        var firstDocumentStart = prefix.LongLength;
        var starts = new[] { firstDocumentStart }
            .Concat(additionalDocumentStarts)
            .Order()
            .ToArray();
        Require(starts.Distinct().Count() == starts.Length &&
            starts[0] == firstDocumentStart && starts[^1] < sourceLength,
            "The generated document starts are invalid.");

        using var stream = new MemoryStream(checked((int)sourceLength));
        stream.Write(prefix);
        for (var index = 0; index < starts.Length; index++)
        {
            Require(stream.Position == starts[index],
                "A generated document did not begin at its requested byte offset.");
            var document = Encoding.UTF8.GetBytes(
                $"--- !u!1 &{index + 1}\nG: {{}}\n");
            stream.Write(document);
            var next = index + 1 < starts.Length ? starts[index + 1] : sourceLength;
            PadTo(stream, next);
        }
        Require(stream.Length == sourceLength,
            "The generated source length changed during construction.");
        File.WriteAllBytes(sourcePath, stream.ToArray());
        File.WriteAllText(
            metaPath,
            "fileFormatVersion: 2\nguid: 11111111111111111111111111111111\n",
            new UTF8Encoding(false, true));
        return new GeneratedSource(
            directory,
            sourcePath,
            metaPath,
            sourceLength,
            firstDocumentStart);
    }

    private static void PadTo(Stream stream, long targetPosition)
    {
        var remaining = checked(targetPosition - stream.Position);
        Require(remaining >= 0, "A generated document exceeded its requested interval.");
        if (remaining == 0)
        {
            return;
        }
        if (remaining == 1)
        {
            stream.WriteByte((byte)'\n');
            return;
        }

        var padding = new byte[checked((int)remaining)];
        padding[0] = (byte)'#';
        Array.Fill(padding, (byte)'x', 1, padding.Length - 2);
        padding[^1] = (byte)'\n';
        stream.Write(padding);
    }

    private static ImmutablePairSnapshot Snapshot(GeneratedSource source)
    {
        return new ImmutablePairSnapshot(
            new ImmutableFileSnapshot(
                new FileInfo(source.SourcePath).Length,
                File.GetLastWriteTimeUtc(source.SourcePath).Ticks,
                Sha256File(source.SourcePath)),
            new ImmutableFileSnapshot(
                new FileInfo(source.MetaPath).Length,
                File.GetLastWriteTimeUtc(source.MetaPath).Ticks,
                Sha256File(source.MetaPath)));
    }

    private static void RequireUnchanged(
        GeneratedSource source,
        ImmutablePairSnapshot before)
    {
        Require(Snapshot(source) == before,
            "Planning modified the generated source or meta input.");
    }

    private static void AddIdentity(
        ISet<string> identities,
        DocumentRangeV4PlanningResult result)
    {
        Require(result.Plan != null && result.Receipt.Success,
            "A plan-identity drift fixture failed to produce a plan.");
        var plan = result.Plan ?? throw new InvalidOperationException(
            "A plan-identity drift fixture did not produce a plan.");
        identities.Add(plan.PlanIdentity);
    }

    private static string Sha256File(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static string HashToken(string value)
    {
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return checked(elapsedTicks * 1_000_000L / Stopwatch.Frequency);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed record GeneratedSource(
        string DirectoryPath,
        string SourcePath,
        string MetaPath,
        long Length,
        long FirstDocumentStart);

    private sealed record PlanningSetup(
        GeneratedSource Source,
        DocumentRangeV4ActiveProfile ActiveProfile,
        DocumentRangeV4AdmissionTicket Ticket,
        DocumentRangeV4PlanningIdentity Identity,
        string EngineBinaryHash);

    private sealed record ImmutableFileSnapshot(
        long Length,
        long LastWriteTimeUtcTicks,
        string Sha256);

    private sealed record ImmutablePairSnapshot(
        ImmutableFileSnapshot Source,
        ImmutableFileSnapshot Meta);
}
