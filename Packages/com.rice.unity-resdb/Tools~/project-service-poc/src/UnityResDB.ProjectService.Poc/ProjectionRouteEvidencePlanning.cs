using System.Text.Json;
using YamlProvider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal enum ProjectionRouteEvidenceRecordClass
{
    IdentityOnly,
    DeterministicOrdinaryYaml,
    PrefixDependentYaml
}

internal static class ProjectionRouteEvidenceCandidatePredicate
{
    public const int MaximumPrefixBytes =
        YamlProvider.DocumentRangeV4UnityYamlPrefixClassifier.MaximumPrefixProbeBytes;

    public static ProjectionRouteEvidenceRecordClass Classify(
        RepresentativeDatasetRecord record,
        IndexWorkerV4PinnedSettings pinned)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(pinned);
        if (record.State != ManifestRecordState.Indexed ||
            record.Source == null || record.Meta == null || record.Guid == null)
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_record_invalid",
                "Only complete indexed Dataset records can receive route evidence.");
        }

        if (record.ProviderKind == "opaque_identity_v1")
        {
            return ProjectionRouteEvidenceRecordClass.IdentityOnly;
        }
        if (record.ProviderKind != "unity_yaml_v1")
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_provider_unsupported",
                "The Dataset Provider classification has no production route owner.");
        }

        var providerRoute = YamlProvider.UnityYamlExtensionRegistry.Select(record.LogicalPath);
        var capability = YamlProvider.DocumentRangeV4ProviderCapabilityRegistry.Resolve(
            providerRoute);
        var providerProfile = pinned.ActiveProfile.Profile.ProviderProfiles.FirstOrDefault(
            value => string.Equals(
                value.ProviderKind,
                capability.ProviderKind,
                StringComparison.Ordinal));
        return pinned.Mode == IndexWorkerAttemptSettingsHandoff.AutomaticMode &&
            pinned.ActiveProfile.Profile.Enabled &&
            record.ResourceClass == "yaml_candidate" &&
            capability.MayAdmit &&
            providerProfile is { Enabled: true } &&
            record.Source.Bytes >= providerProfile.ParallelActivationThresholdBytes
                ? ProjectionRouteEvidenceRecordClass.PrefixDependentYaml
                : ProjectionRouteEvidenceRecordClass.DeterministicOrdinaryYaml;
    }
}

internal sealed record ProjectionRouteEvidenceReadVolume(
    long IndexedRecordCount,
    long IdentityOnlyRecordCount,
    long DeterministicOrdinaryYamlRecordCount,
    long PrefixDependentYamlRecordCount,
    long PrefixDependentSourceLockedBytes,
    long PrefixDependentMetaLockedBytes,
    long PrefixProbeBytesWithinSourceStream)
{
    public void Validate()
    {
        if (IndexedRecordCount < 0 || IdentityOnlyRecordCount < 0 ||
            DeterministicOrdinaryYamlRecordCount < 0 ||
            PrefixDependentYamlRecordCount < 0 ||
            PrefixDependentSourceLockedBytes < 0 ||
            PrefixDependentMetaLockedBytes < 0 ||
            PrefixProbeBytesWithinSourceStream < 0 ||
            IndexedRecordCount != checked(
                IdentityOnlyRecordCount + DeterministicOrdinaryYamlRecordCount +
                PrefixDependentYamlRecordCount) ||
            PrefixProbeBytesWithinSourceStream > PrefixDependentSourceLockedBytes ||
            PrefixProbeBytesWithinSourceStream > checked(
                PrefixDependentYamlRecordCount *
                ProjectionRouteEvidenceCandidatePredicate.MaximumPrefixBytes))
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_read_volume_invalid",
                "Projection route evidence read volume is internally inconsistent.");
        }
    }
}

internal sealed record ProjectionRouteEvidenceReadObservation(
    ProjectionRouteEvidenceReadVolume Volume,
    long SourceContentOpenCount,
    long MetaContentOpenCount,
    long SourceContentBytesScheduled,
    long MetaContentBytesScheduled,
    long PrefixBytesObservedWithinSourceStream,
    long TerminalSourceIdentityCheckCount,
    long TerminalMetaIdentityOpenCount)
{
    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Volume);
        Volume.Validate();
        if (SourceContentOpenCount != Volume.PrefixDependentYamlRecordCount ||
            MetaContentOpenCount != Volume.PrefixDependentYamlRecordCount ||
            SourceContentBytesScheduled != Volume.PrefixDependentSourceLockedBytes ||
            MetaContentBytesScheduled != Volume.PrefixDependentMetaLockedBytes ||
            PrefixBytesObservedWithinSourceStream !=
                Volume.PrefixProbeBytesWithinSourceStream ||
            TerminalSourceIdentityCheckCount != Volume.PrefixDependentYamlRecordCount ||
            TerminalMetaIdentityOpenCount != Volume.PrefixDependentYamlRecordCount)
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_read_observation_invalid",
                "Projection route evidence read observations do not match candidate volume.");
        }
    }
}

internal sealed class ProjectionRouteEvidenceReadVolumeBuilder
{
    private long indexedRecordCount;
    private long identityOnlyRecordCount;
    private long deterministicOrdinaryYamlRecordCount;
    private long prefixDependentYamlRecordCount;
    private long prefixDependentSourceLockedBytes;
    private long prefixDependentMetaLockedBytes;
    private long prefixProbeBytesWithinSourceStream;

    public ProjectionRouteEvidenceRecordClass Observe(
        RepresentativeDatasetRecord record,
        IndexWorkerV4PinnedSettings pinned)
    {
        var recordClass = ProjectionRouteEvidenceCandidatePredicate.Classify(record, pinned);
        indexedRecordCount = checked(indexedRecordCount + 1);
        switch (recordClass)
        {
            case ProjectionRouteEvidenceRecordClass.IdentityOnly:
                identityOnlyRecordCount = checked(identityOnlyRecordCount + 1);
                break;
            case ProjectionRouteEvidenceRecordClass.DeterministicOrdinaryYaml:
                deterministicOrdinaryYamlRecordCount = checked(
                    deterministicOrdinaryYamlRecordCount + 1);
                break;
            case ProjectionRouteEvidenceRecordClass.PrefixDependentYaml:
                prefixDependentYamlRecordCount = checked(prefixDependentYamlRecordCount + 1);
                prefixDependentSourceLockedBytes = checked(
                    prefixDependentSourceLockedBytes + record.Source!.Bytes);
                prefixDependentMetaLockedBytes = checked(
                    prefixDependentMetaLockedBytes + record.Meta!.Bytes);
                prefixProbeBytesWithinSourceStream = checked(
                    prefixProbeBytesWithinSourceStream + Math.Min(
                        record.Source.Bytes,
                        ProjectionRouteEvidenceCandidatePredicate.MaximumPrefixBytes));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(recordClass));
        }

        return recordClass;
    }

    public ProjectionRouteEvidenceReadVolume Freeze()
    {
        var volume = new ProjectionRouteEvidenceReadVolume(
            indexedRecordCount,
            identityOnlyRecordCount,
            deterministicOrdinaryYamlRecordCount,
            prefixDependentYamlRecordCount,
            prefixDependentSourceLockedBytes,
            prefixDependentMetaLockedBytes,
            prefixProbeBytesWithinSourceStream);
        volume.Validate();
        return volume;
    }
}

internal sealed class ProjectionRouteEvidenceReadObservationBuilder
{
    private readonly ProjectionRouteEvidenceReadVolumeBuilder volume = new();
    private long sourceContentOpenCount;
    private long metaContentOpenCount;
    private long sourceContentBytesScheduled;
    private long metaContentBytesScheduled;
    private long prefixBytesObservedWithinSourceStream;
    private long terminalSourceIdentityCheckCount;
    private long terminalMetaIdentityOpenCount;

    public ProjectionRouteEvidenceRecordClass ObserveRecord(
        RepresentativeDatasetRecord record,
        IndexWorkerV4PinnedSettings pinned) => volume.Observe(record, pinned);

    public void ObserveMetaContentOpen(long bytes)
    {
        metaContentOpenCount = checked(metaContentOpenCount + 1);
        metaContentBytesScheduled = checked(metaContentBytesScheduled + bytes);
    }

    public void ObserveSourceContentOpen(long bytes)
    {
        sourceContentOpenCount = checked(sourceContentOpenCount + 1);
        sourceContentBytesScheduled = checked(sourceContentBytesScheduled + bytes);
    }

    public void ObservePrefixBytes(int bytes)
    {
        prefixBytesObservedWithinSourceStream = checked(
            prefixBytesObservedWithinSourceStream + bytes);
    }

    public void ObserveTerminalSourceIdentityCheck()
    {
        terminalSourceIdentityCheckCount = checked(terminalSourceIdentityCheckCount + 1);
    }

    public void ObserveTerminalMetaIdentityOpen()
    {
        terminalMetaIdentityOpenCount = checked(terminalMetaIdentityOpenCount + 1);
    }

    public ProjectionRouteEvidenceReadObservation Freeze()
    {
        var observation = new ProjectionRouteEvidenceReadObservation(
            volume.Freeze(),
            sourceContentOpenCount,
            metaContentOpenCount,
            sourceContentBytesScheduled,
            metaContentBytesScheduled,
            prefixBytesObservedWithinSourceStream,
            terminalSourceIdentityCheckCount,
            terminalMetaIdentityOpenCount);
        observation.Validate();
        return observation;
    }
}

internal static class ProjectionRouteEvidenceSettingsBinding
{
    public static void RequireAutomatic(IndexWorkerAttemptSettingsHandoff settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (settings.Mode != IndexWorkerAttemptSettingsHandoff.AutomaticMode)
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_mode_unsupported",
                "Projection route evidence requires automatic effective settings.");
        }
    }

    public static void RequireUnchanged(
        IndexWorkerAttemptSettingsHandoff initial,
        IndexWorkerAttemptSettingsHandoff current)
    {
        ArgumentNullException.ThrowIfNull(initial);
        ArgumentNullException.ThrowIfNull(current);
        if (!JsonSerializer.SerializeToUtf8Bytes(
                initial,
                ProjectServiceJson.CanonicalOptions).AsSpan().SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(
                    current,
                    ProjectServiceJson.CanonicalOptions)))
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_settings_drift",
                "Effective settings changed during route evidence preparation.");
        }
    }
}

internal sealed record ProjectionRouteEvidencePlan(
    string Schema,
    ProjectionRouteEvidenceReadVolume Volume,
    long DatasetRecordsJsonlBytes,
    long ConservativeReadBytes,
    long Task020BaselineReadBytes,
    long Task020BaselineRecordCount,
    long Task020BaselineElapsedMilliseconds,
    long ByteScaledMilliseconds,
    long RecordScaledMilliseconds,
    int ContingencyNumerator,
    int ContingencyDenominator,
    long ConservativeEstimatedMilliseconds,
    long MaterializationHardBoundMilliseconds,
    bool WithinMaterializationHardBound)
{
    public const string ExpectedSchema = "resdb-projection-route-evidence-plan-v1";
    public const long BaselineReadBytes = 77_477_311_846;
    public const long BaselineRecordCount = 135_588;
    public const long BaselineElapsedMilliseconds = 3_295_327;
    public const int RequiredContingencyNumerator = 5;
    public const int RequiredContingencyDenominator = 4;
    public const long HardBoundMilliseconds = 600_000;

    public static ProjectionRouteEvidencePlan Create(
        ProjectionRouteEvidenceReadVolume volume,
        long datasetRecordsJsonlBytes)
    {
        ArgumentNullException.ThrowIfNull(volume);
        volume.Validate();
        if (datasetRecordsJsonlBytes < 1)
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_plan_invalid",
                "The locked Dataset JSONL byte count is invalid.");
        }

        var conservativeReadBytes = checked(
            datasetRecordsJsonlBytes + volume.PrefixDependentSourceLockedBytes +
            volume.PrefixDependentMetaLockedBytes);
        var byteScaled = CeilingScale(
            BaselineElapsedMilliseconds,
            conservativeReadBytes,
            BaselineReadBytes);
        var recordScaled = CeilingScale(
            BaselineElapsedMilliseconds,
            volume.PrefixDependentYamlRecordCount,
            BaselineRecordCount);
        var estimated = CeilingScale(
            Math.Max(byteScaled, recordScaled),
            RequiredContingencyNumerator,
            RequiredContingencyDenominator);
        var plan = new ProjectionRouteEvidencePlan(
            ExpectedSchema,
            volume,
            datasetRecordsJsonlBytes,
            conservativeReadBytes,
            BaselineReadBytes,
            BaselineRecordCount,
            BaselineElapsedMilliseconds,
            byteScaled,
            recordScaled,
            RequiredContingencyNumerator,
            RequiredContingencyDenominator,
            estimated,
            HardBoundMilliseconds,
            estimated <= HardBoundMilliseconds);
        plan.Validate();
        return plan;
    }

    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Volume);
        Volume.Validate();
        var expectedReadBytes = checked(
            DatasetRecordsJsonlBytes + Volume.PrefixDependentSourceLockedBytes +
            Volume.PrefixDependentMetaLockedBytes);
        var expectedByteScaled = CeilingScale(
            BaselineElapsedMilliseconds,
            expectedReadBytes,
            BaselineReadBytes);
        var expectedRecordScaled = CeilingScale(
            BaselineElapsedMilliseconds,
            Volume.PrefixDependentYamlRecordCount,
            BaselineRecordCount);
        var expectedEstimate = CeilingScale(
            Math.Max(expectedByteScaled, expectedRecordScaled),
            RequiredContingencyNumerator,
            RequiredContingencyDenominator);
        if (Schema != ExpectedSchema || DatasetRecordsJsonlBytes < 1 ||
            ConservativeReadBytes != expectedReadBytes ||
            Task020BaselineReadBytes != BaselineReadBytes ||
            Task020BaselineRecordCount != BaselineRecordCount ||
            Task020BaselineElapsedMilliseconds != BaselineElapsedMilliseconds ||
            ByteScaledMilliseconds != expectedByteScaled ||
            RecordScaledMilliseconds != expectedRecordScaled ||
            ContingencyNumerator != RequiredContingencyNumerator ||
            ContingencyDenominator != RequiredContingencyDenominator ||
            ConservativeEstimatedMilliseconds != expectedEstimate ||
            MaterializationHardBoundMilliseconds != HardBoundMilliseconds ||
            WithinMaterializationHardBound !=
                (expectedEstimate <= HardBoundMilliseconds))
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_plan_invalid",
                "The source-free projection route evidence plan is inconsistent.");
        }
    }

    private static long CeilingScale(long value, long numerator, long denominator)
    {
        if (value < 0 || numerator < 0 || denominator < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(numerator));
        }

        return checked((long)decimal.Ceiling(
            (decimal)value * numerator / denominator));
    }
}

internal sealed class ProjectionRouteEvidencePlanner
{
    private readonly ProjectServicePaths paths;
    private readonly Func<IndexWorkerAttemptSettingsHandoff> settingsProvider;
    private readonly TimeSpan hardRunBound;

    public ProjectionRouteEvidencePlanner(
        ProjectServicePaths paths,
        Func<IndexWorkerAttemptSettingsHandoff> settingsProvider,
        TimeSpan? hardRunBound = null)
    {
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
        this.settingsProvider = settingsProvider ??
            throw new ArgumentNullException(nameof(settingsProvider));
        this.hardRunBound = hardRunBound ??
            ProjectionRouteEvidenceMaterializer.MaximumRunDuration;
        if (this.hardRunBound <= TimeSpan.Zero ||
            this.hardRunBound > ProjectionRouteEvidenceMaterializer.MaximumRunDuration)
        {
            throw new ArgumentOutOfRangeException(nameof(hardRunBound));
        }
    }

    public static ProjectionRouteEvidencePlanner CreateProduction(string projectRoot)
    {
        var productionPaths = ProjectServicePaths.Production(projectRoot);
        var configuration = new ExternalControlStore(productionPaths).ReadConfiguration();
        return new ProjectionRouteEvidencePlanner(
            productionPaths,
            () => new IndexWorkerAttemptSettingsStore(productionPaths)
                .LoadOrDefault(configuration.ProjectId));
    }

    public ProjectionRouteEvidencePlan Plan(
        string datasetDirectory,
        string expectedManifestSha256,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(datasetDirectory);
        ExternalControlProtocol.RequireSha256(
            expectedManifestSha256,
            "projection_route_evidence.expected_manifest_sha256");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken);
        deadline.CancelAfter(hardRunBound);
        var boundedToken = deadline.Token;
        var settings = settingsProvider();
        settings.Validate();
        ProjectionRouteEvidenceSettingsBinding.RequireAutomatic(settings);
        var pinned = IndexWorkerV4PinnedSettings.FromHandoff(settings);
        var volume = new ProjectionRouteEvidenceReadVolumeBuilder();
        var dataset = RepresentativeProjectEntryComposer
            .ReadProjectionDatasetEvidenceWithRecordObserver(
                new RepresentativeDatasetPaths(paths.ProjectRoot, datasetDirectory),
                expectedManifestSha256,
                settings,
                record =>
                {
                    if (record.State == ManifestRecordState.Indexed)
                    {
                        _ = volume.Observe(record, pinned);
                    }
                },
                requireRepresentativeMinimum: false,
                cancellationToken: boundedToken);
        if (dataset.ProjectionEvidence.RouteEvidence != null)
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_plan_invalid",
                "Source-free planning unexpectedly produced route evidence.");
        }

        var finalSettings = settingsProvider();
        finalSettings.Validate();
        ProjectionRouteEvidenceSettingsBinding.RequireUnchanged(settings, finalSettings);
        boundedToken.ThrowIfCancellationRequested();
        return ProjectionRouteEvidencePlan.Create(volume.Freeze(), dataset.RecordsBytes);
    }
}

internal static class ProjectionRouteEvidencePlanningCommand
{
    public const string Command = "projection-route-evidence-plan";

    public static int Run(string[] args)
    {
        try
        {
            using var deadline = new CancellationTokenSource(
                ProjectionRouteEvidenceMaterializer.MaximumRunDuration);
            var options = ProjectionRouteEvidenceMaterializationOptions.Parse(args);
            var plan = ProjectionRouteEvidencePlanner.CreateProduction(options.ProjectRoot).Plan(
                options.DatasetDirectory,
                options.ExpectedManifestSha256,
                deadline.Token);
            plan.Validate();
            Console.WriteLine(JsonSerializer.Serialize(
                plan,
                ProjectServiceJson.CanonicalOptions));
            return 0;
        }
        catch (ProjectServiceContractException exception)
        {
            Console.Error.WriteLine(
                "Projection route evidence planning failed: " +
                ProjectionRouteEvidenceCommandError.NormalizeCode(exception.Code) + ".");
            return 2;
        }
        catch (IndexWorkerContractException exception)
        {
            Console.Error.WriteLine(
                "Projection route evidence planning failed: " +
                ProjectionRouteEvidenceCommandError.NormalizeCode(exception.Code) + ".");
            return 2;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine(
                "Projection route evidence planning failed: cancelled_or_timed_out.");
            return 2;
        }
        catch (ArgumentException)
        {
            Console.Error.WriteLine(
                "Projection route evidence planning failed: invalid_arguments.");
            return 1;
        }
        catch
        {
            Console.Error.WriteLine(
                "Projection route evidence planning failed: unexpected_failure.");
            return 1;
        }
    }
}

internal static class ProjectionRouteEvidenceCommandError
{
    public static string NormalizeCode(string value)
    {
        var normalized = new string(value.Select(character =>
                character is >= 'a' and <= 'z' or >= '0' and <= '9' or '_'
                    ? character
                    : '_')
            .Take(128)
            .ToArray());
        return string.IsNullOrWhiteSpace(normalized) ? "route_evidence_failed" : normalized;
    }
}
