using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using StableReader = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ProjectionEvidencePairCommit(
    string Schema,
    string SettingsSha256,
    string RouteEvidenceSha256,
    long SettingsBytes,
    long RouteEvidenceBytes,
    string DatasetRecordsSha256,
    string SettingsConfigurationSha256,
    string EffectiveProfileConfigurationSha256,
    string EffectiveV4Mode)
{
    public const string ExpectedSchema = "resdb-projection-evidence-pair-commit-v1";

    public void Validate()
    {
        if (Schema != ExpectedSchema ||
            !IsSha256(SettingsSha256) ||
            !IsSha256(RouteEvidenceSha256) ||
            SettingsBytes < 2 || RouteEvidenceBytes < 2 ||
            !IsSha256(DatasetRecordsSha256) ||
            !IsSha256(SettingsConfigurationSha256) ||
            !IsSha256(EffectiveProfileConfigurationSha256) ||
            EffectiveV4Mode is not (
                IndexWorkerAttemptSettingsHandoff.AutomaticMode or
                IndexWorkerAttemptSettingsHandoff.OffMode or
                IndexWorkerAttemptSettingsHandoff.ManualOnlyMode))
        {
            throw new ProjectServiceContractException(
                "projection_evidence_pair_commit_invalid",
                "The projection evidence pair commit marker is invalid.");
        }
    }

    private static bool IsSha256(string? value) =>
        value != null && value.Length == 64 && value.All(
            character => character is >= '0' and <= '9' or >= 'a' and <= 'f');
}

internal sealed record ProjectionEvidencePair(
    IndexWorkerAttemptSettingsHandoff Settings,
    RebuildProjectionRouteEvidence RouteEvidence,
    ProjectionEvidencePairCommit Commit,
    string SettingsSha256,
    string RouteEvidenceSha256);

internal static class ProjectionEvidencePairCodec
{
    public const string CommitFileName = "projection-evidence.commit.json";

    private const int MaximumCommitBytes = 16 * 1024;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        MaxDepth = 16
    };

    public static string CommitPath(RepresentativeDatasetPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return paths.AssertEvidencePath(
            Path.Combine(paths.CaptureDirectory, CommitFileName),
            "projection evidence pair commit marker");
    }

    public static ProjectionEvidencePair ReadCommitted(
        RepresentativeDatasetPaths paths,
        IndexWorkerAttemptSettingsHandoff? expectedSettings = null)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var settingsPath = paths.AssertEvidencePath(
            Path.Combine(
                paths.CaptureDirectory,
                RebuildProjectionExecutionArtifactCodec.SettingsFileName),
            "projection settings evidence");
        var routePath = paths.AssertEvidencePath(
            Path.Combine(
                paths.CaptureDirectory,
                RebuildProjectionExecutionArtifactCodec.RouteEvidenceFileName),
            "projection route evidence");
        var commitPath = CommitPath(paths);
        RequireRegularFile(settingsPath, "rebuild_projection_settings_invalid");
        RequireRegularFile(routePath, "rebuild_projection_route_evidence_invalid");
        RequireRegularFile(commitPath, "projection_pair_commit_missing");

        var settings = RebuildProjectionExecutionArtifactCodec.ReadSettings(settingsPath);
        var routeEvidence = RebuildProjectionExecutionArtifactCodec.ReadRouteEvidence(
            routePath,
            settings);
        var settingsBytes = File.ReadAllBytes(settingsPath);
        var routeBytes = File.ReadAllBytes(routePath);
        var commit = ReadCommit(commitPath);
        var settingsSha256 = ComputeSha256(settingsBytes);
        var routeSha256 = ComputeSha256(routeBytes);
        if (!string.Equals(commit.SettingsSha256, settingsSha256, StringComparison.Ordinal) ||
            !string.Equals(commit.RouteEvidenceSha256, routeSha256, StringComparison.Ordinal) ||
            commit.SettingsBytes != settingsBytes.LongLength ||
            commit.RouteEvidenceBytes != routeBytes.LongLength ||
            !string.Equals(
                commit.DatasetRecordsSha256,
                routeEvidence.DatasetRecordsSha256,
                StringComparison.Ordinal) ||
            !string.Equals(
                commit.SettingsConfigurationSha256,
                settings.SettingsConfigurationHash,
                StringComparison.Ordinal) ||
            !string.Equals(
                commit.EffectiveProfileConfigurationSha256,
                settings.EffectiveProfileConfigurationHash,
                StringComparison.Ordinal) ||
            !string.Equals(commit.EffectiveV4Mode, settings.Mode, StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "projection_evidence_pair_binding_mismatch",
                "The projection evidence pair commit marker does not bind both artifacts.");
        }

        if (expectedSettings != null &&
            !SerializeSettings(expectedSettings).AsSpan().SequenceEqual(
                SerializeSettings(settings)))
        {
            throw new ProjectServiceContractException(
                "projection_evidence_pair_settings_drift",
                "The committed projection settings differ from the pinned settings.");
        }

        return new ProjectionEvidencePair(
            settings,
            routeEvidence,
            commit,
            settingsSha256,
            routeSha256);
    }

    internal static void Publish(
        RepresentativeDatasetPaths paths,
        IndexWorkerAttemptSettingsHandoff settings,
        RebuildProjectionRouteEvidence routeEvidence,
        Action<string>? beforeStagingCleanup = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(routeEvidence);
        settings.Validate();
        routeEvidence.Validate(routeEvidence.DatasetRecordsSha256, settings);
        cancellationToken.ThrowIfCancellationRequested();

        var finalSettingsPath = paths.AssertEvidencePath(
            Path.Combine(
                paths.CaptureDirectory,
                RebuildProjectionExecutionArtifactCodec.SettingsFileName),
            "projection settings evidence");
        var finalRoutePath = paths.AssertEvidencePath(
            Path.Combine(
                paths.CaptureDirectory,
                RebuildProjectionExecutionArtifactCodec.RouteEvidenceFileName),
            "projection route evidence");
        var finalCommitPath = CommitPath(paths);
        foreach (var path in new[] { finalSettingsPath, finalRoutePath, finalCommitPath })
        {
            if (File.Exists(path) || Directory.Exists(path))
            {
                throw new ProjectServiceContractException(
                    "projection_evidence_pair_exists",
                    "Projection evidence publication cannot replace existing evidence.");
            }
        }

        var entryPaths = new RepresentativeProjectEntryPaths(paths.ProjectRoot);
        var staging = entryPaths.AssertTemporaryPath(Path.Combine(
            paths.CaptureDirectory,
            ".projection-evidence-staging-" + Guid.NewGuid().ToString("N")));
        var temporaryCommitPath = paths.AssertEvidencePath(
            Path.Combine(
                paths.CaptureDirectory,
                ".projection-evidence-commit-" + Guid.NewGuid().ToString("N") + ".tmp"),
            "temporary projection evidence pair commit marker");
        entryPaths.AssertTemporaryPath(paths.CaptureDirectory);
        Directory.CreateDirectory(staging);
        var stagedSettings = Path.Combine(
            staging,
            RebuildProjectionExecutionArtifactCodec.SettingsFileName);
        var stagedRoute = Path.Combine(
            staging,
            RebuildProjectionExecutionArtifactCodec.RouteEvidenceFileName);
        var movedSettings = false;
        var movedRoute = false;
        var committed = false;
        try
        {
            RebuildProjectionExecutionArtifactCodec.WriteSettings(stagedSettings, settings);
            RebuildProjectionExecutionArtifactCodec.WriteRouteEvidence(stagedRoute, routeEvidence);
            cancellationToken.ThrowIfCancellationRequested();
            var settingsBytes = File.ReadAllBytes(stagedSettings);
            var routeBytes = File.ReadAllBytes(stagedRoute);
            var commit = new ProjectionEvidencePairCommit(
                ProjectionEvidencePairCommit.ExpectedSchema,
                ComputeSha256(settingsBytes),
                ComputeSha256(routeBytes),
                settingsBytes.LongLength,
                routeBytes.LongLength,
                routeEvidence.DatasetRecordsSha256,
                settings.SettingsConfigurationHash,
                settings.EffectiveProfileConfigurationHash,
                settings.Mode);
            commit.Validate();

            File.Move(stagedSettings, finalSettingsPath, overwrite: false);
            movedSettings = true;
            File.Move(stagedRoute, finalRoutePath, overwrite: false);
            movedRoute = true;
            beforeStagingCleanup?.Invoke(staging);
            cancellationToken.ThrowIfCancellationRequested();
            var commitBytes = SerializeCommit(commit);
            using (var stream = new FileStream(
                       temporaryCommitPath,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None,
                       16 * 1024,
                       FileOptions.WriteThrough))
            {
                stream.Write(commitBytes);
                stream.Flush(flushToDisk: true);
            }
            Directory.Delete(staging);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryCommitPath, finalCommitPath, overwrite: false);
            committed = true;
        }
        catch (ProjectServiceContractException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
            InvalidOperationException)
        {
            throw new ProjectServiceContractException(
                "projection_evidence_pair_publication_failed",
                "The owned projection evidence pair could not be published.",
                exception);
        }
        finally
        {
            if (!committed)
            {
                if (File.Exists(temporaryCommitPath))
                {
                    File.Delete(temporaryCommitPath);
                }

                if (movedSettings && File.Exists(finalSettingsPath))
                {
                    File.Delete(finalSettingsPath);
                }

                if (movedRoute && File.Exists(finalRoutePath))
                {
                    File.Delete(finalRoutePath);
                }
            }

            if (Directory.Exists(staging))
            {
                Directory.Delete(staging, recursive: true);
            }
        }
    }

    private static ProjectionEvidencePairCommit ReadCommit(string path)
    {
        var info = new FileInfo(path);
        if (info.Length is < 2 or > MaximumCommitBytes)
        {
            throw new ProjectServiceContractException(
                "projection_pair_commit_invalid",
                "The projection evidence commit marker is missing or oversized.");
        }

        var bytes = File.ReadAllBytes(path);
        if (bytes.Length != info.Length || bytes[^1] != (byte)'\n' ||
            bytes.Length > 1 && bytes[^2] == (byte)'\r')
        {
            throw new ProjectServiceContractException(
                "projection_pair_commit_invalid",
                "The projection evidence commit marker is not canonical LF JSON.");
        }

        try
        {
            StrictJson.RejectDuplicateProperties(bytes.AsSpan(0, bytes.Length - 1));
            var commit = JsonSerializer.Deserialize<ProjectionEvidencePairCommit>(
                    bytes.AsSpan(0, bytes.Length - 1),
                    Options)
                ?? throw new JsonException("The projection evidence commit marker was null.");
            commit.Validate();
            if (!bytes.AsSpan().SequenceEqual(SerializeCommit(commit)))
            {
                throw new ProjectServiceContractException(
                    "projection_pair_commit_invalid",
                    "The projection evidence commit marker is not canonical JSON.");
            }

            return commit;
        }
        catch (ProjectServiceContractException)
        {
            throw;
        }
        catch (Exception exception) when (exception is JsonException or OverflowException)
        {
            throw new ProjectServiceContractException(
                "projection_pair_commit_invalid",
                "The projection evidence commit marker is not strict JSON.",
                exception);
        }
    }

    private static byte[] SerializeCommit(ProjectionEvidencePairCommit commit)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(commit, Options);
        var bytes = new byte[checked(json.Length + 1)];
        json.CopyTo(bytes, 0);
        bytes[^1] = (byte)'\n';
        return bytes;
    }

    private static byte[] SerializeSettings(IndexWorkerAttemptSettingsHandoff settings) =>
        JsonSerializer.SerializeToUtf8Bytes(settings, ProjectServiceJson.CanonicalOptions);

    private static string ComputeSha256(ReadOnlySpan<byte> bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static void RequireRegularFile(string path, string code)
    {
        if (!File.Exists(path) ||
            (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
        {
            throw new ProjectServiceContractException(
                code,
                "Projection evidence pair members must be regular non-reparse files.");
        }
    }
}

internal sealed record ProjectionRouteEvidenceMaterialization(
    IndexWorkerAttemptSettingsHandoff Settings,
    RebuildProjectionRouteEvidence RouteEvidence,
    string SettingsSha256,
    string RouteEvidenceSha256,
    ProjectionRouteEvidenceReadObservation ReadObservation);

internal sealed class ProjectionRouteEvidenceMaterializer
{
    private const int MaximumMetaBytes = 4 * 1024 * 1024;
    internal static readonly TimeSpan MaximumRunDuration = TimeSpan.FromSeconds(600);

    private readonly ProjectServicePaths paths;
    private readonly Func<IndexWorkerAttemptSettingsHandoff> settingsProvider;
    private readonly StableReader.StableFileReader stableReader = new();
    private readonly StableReader.MetaYamlAdapter metaAdapter = new();
    private readonly IndexWorkerDocumentRangeV4Executor v4Executor;
    private readonly bool forceWeakSourceIdentity;
    private readonly TimeSpan hardRunBound;
    private readonly Func<string, bool> reparseProbe;
    private readonly Action<string>? beforeFinalSourceValidation;
    private readonly Dictionary<string, ProductionSourceRoot> sourceRoots =
        new(StringComparer.Ordinal);

    public ProjectionRouteEvidenceMaterializer(
        ProjectServicePaths paths,
        Func<IndexWorkerAttemptSettingsHandoff> settingsProvider,
        bool forceWeakSourceIdentity = false,
        TimeSpan? hardRunBound = null,
        Func<string, bool>? reparseProbe = null,
        Action<string>? beforeFinalSourceValidation = null)
    {
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
        this.settingsProvider = settingsProvider ??
            throw new ArgumentNullException(nameof(settingsProvider));
        v4Executor = new IndexWorkerDocumentRangeV4Executor(new SemaphoreSlim(1, 1));
        this.forceWeakSourceIdentity = forceWeakSourceIdentity;
        this.hardRunBound = hardRunBound ?? MaximumRunDuration;
        if (this.hardRunBound <= TimeSpan.Zero ||
            this.hardRunBound > MaximumRunDuration)
        {
            throw new ArgumentOutOfRangeException(nameof(hardRunBound));
        }
        this.reparseProbe = reparseProbe ?? (path =>
            (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0);
        this.beforeFinalSourceValidation = beforeFinalSourceValidation;
    }

    public static ProjectionRouteEvidenceMaterializer CreateProduction(string projectRoot)
    {
        var productionPaths = ProjectServicePaths.Production(projectRoot);
        var configuration = new ExternalControlStore(productionPaths).ReadConfiguration();
        return new ProjectionRouteEvidenceMaterializer(
            productionPaths,
            () => new IndexWorkerAttemptSettingsStore(productionPaths)
                .LoadOrDefault(configuration.ProjectId));
    }

    public ProjectionRouteEvidenceMaterialization MaterializeAndPublish(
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

        boundedToken.ThrowIfCancellationRequested();
        var pinned = IndexWorkerV4PinnedSettings.FromHandoff(settings);
        var readObservation = new ProjectionRouteEvidenceReadObservationBuilder();
        var routeRecords = new List<RebuildProjectionRecordRouteEvidence>();
        var evidence = RepresentativeProjectEntryComposer
            .ReadProjectionDatasetEvidenceWithRouteFactory(
                new RepresentativeDatasetPaths(paths.ProjectRoot, datasetDirectory),
                expectedManifestSha256,
                settings,
                record =>
                {
                    var decision = Decide(
                        record,
                        pinned,
                        readObservation,
                        boundedToken);
                    routeRecords.Add(decision);
                    return decision;
                },
                requireRepresentativeMinimum: false,
                cancellationToken: boundedToken);
        var routeEvidence = new RebuildProjectionRouteEvidence(
            RebuildProjectionRouteEvidence.ExpectedSchema,
            evidence.RecordsSha256,
            settings.SettingsConfigurationHash,
            settings.EffectiveProfileConfigurationHash,
            settings.Mode,
            routeRecords);
        routeEvidence.Validate(evidence.RecordsSha256, settings);
        if (evidence.RouteEvidence == null ||
            !string.Equals(
                evidence.RouteEvidence.EvidenceSha256,
                routeEvidence.ComputeSha256(),
                StringComparison.Ordinal) ||
            evidence.RouteEvidence.IndexedRecordCount != routeRecords.Count)
        {
            throw RebuildProjectionRouteEvidence.Invalid(
                "The route evidence lost its canonical Dataset binding.");
        }

        var finalSettings = settingsProvider();
        finalSettings.Validate();
        ProjectionRouteEvidenceSettingsBinding.RequireUnchanged(settings, finalSettings);
        var finalReadObservation = readObservation.Freeze();

        boundedToken.ThrowIfCancellationRequested();
        var datasetPaths = new RepresentativeDatasetPaths(paths.ProjectRoot, datasetDirectory);
        ProjectionEvidencePairCodec.Publish(
            datasetPaths,
            settings,
            routeEvidence,
            cancellationToken: boundedToken);
        var pair = ProjectionEvidencePairCodec.ReadCommitted(datasetPaths, settings);
        return new ProjectionRouteEvidenceMaterialization(
            pair.Settings,
            pair.RouteEvidence,
            pair.SettingsSha256,
            pair.RouteEvidenceSha256,
            finalReadObservation);
    }

    private RebuildProjectionRecordRouteEvidence Decide(
        RepresentativeDatasetRecord record,
        IndexWorkerV4PinnedSettings pinned,
        ProjectionRouteEvidenceReadObservationBuilder readObservation,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var recordClass = readObservation.ObserveRecord(record, pinned);
        if (recordClass == ProjectionRouteEvidenceRecordClass.IdentityOnly)
        {
            return Deterministic(
                record,
                IndexWorkerProductionRouteOwners.IdentityOnly);
        }
        if (recordClass == ProjectionRouteEvidenceRecordClass.DeterministicOrdinaryYaml)
        {
            return Deterministic(
                record,
                IndexWorkerProductionRouteOwners.OrdinaryYaml);
        }

        try
        {
            return DecidePrefixDependentYaml(
                record,
                ResolveSourcePath(record),
                pinned,
                readObservation,
                cancellationToken);
        }
        catch (StableReader.StableReaderException exception)
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_source_failed",
                "The prefix-dependent source could not satisfy its complete Dataset lock.",
                exception);
        }
    }

    private static RebuildProjectionRecordRouteEvidence Deterministic(
        RepresentativeDatasetRecord record,
        string routeOwner)
    {
        return new RebuildProjectionRecordRouteEvidence(
            RebuildProjectionRouteEvidence.ComputeRecordBindingSha256(record),
            routeOwner,
            RebuildProjectionPrefixAdmission.NotApplicable);
    }

    private RebuildProjectionRecordRouteEvidence DecidePrefixDependentYaml(
        RepresentativeDatasetRecord record,
        string sourcePath,
        IndexWorkerV4PinnedSettings pinned,
        ProjectionRouteEvidenceReadObservationBuilder readObservation,
        CancellationToken cancellationToken)
    {
        var metaRead = stableReader.ReadStrongAsync(
                sourcePath + ".meta",
                new StableReader.StableReadRequest(
                    CaptureContent: true,
                    ForceWeakIdentity: false,
                    QuietWindowMilliseconds: 0,
                    MaximumCapturedBytes: MaximumMetaBytes,
                    Probe: null),
                cancellationToken)
            .GetAwaiter().GetResult();
        if (!metaRead.Success || metaRead.Seal == null || metaRead.Content == null)
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_meta_failed",
                "The production Stable Reader could not validate the YAML meta lock.");
        }

        readObservation.ObserveMetaContentOpen(record.Meta!.Bytes);
        RequireMetaLock(record, metaRead.Seal);
        var parsed = metaAdapter.Parse(metaRead.Content);
        if (!parsed.Success || parsed.Identity == null ||
            !string.Equals(parsed.Identity.Guid, record.Guid, StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_guid_mismatch",
                "The YAML meta GUID did not match the Dataset record.");
        }

        using var sourceSession = StableReader.LockedSourceTextSession.Open(
            new StableReader.LockedSourceTextRequest(
                sourcePath,
                record.Source!.Bytes,
                record.Source.Sha256,
                ForceWeakIdentity: forceWeakSourceIdentity,
                Probe: null),
            cancellationToken);
        readObservation.ObserveSourceContentOpen(record.Source.Bytes);
        var prefix = sourceSession.ReadPrefix(
            ProjectionRouteEvidenceCandidatePredicate.MaximumPrefixBytes);
        readObservation.ObservePrefixBytes(prefix.Length);
        var route = v4Executor.SelectRoute(
            record.LogicalPath,
            sourceSession.InitialIdentity,
            metaRead.Seal.Signature,
            pinned,
            prefix);
        beforeFinalSourceValidation?.Invoke(sourcePath);
        _ = sourceSession.OpenReaderAfterPrefix();
        var completion = sourceSession.Complete(cancellationToken);
        if (!completion.Success || completion.Seal == null)
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_source_failed",
                "The source identity or digest changed during the production route read.");
        }
        readObservation.ObserveTerminalSourceIdentityCheck();

        using var finalMetaLease = stableReader.OpenStrongIdentityLease(
            sourcePath + ".meta",
            cancellationToken);
        var finalMeta = finalMetaLease.Validate(cancellationToken);
        readObservation.ObserveTerminalMetaIdentityOpen();
        if (!metaRead.Seal.Signature.EquivalentTo(finalMeta))
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_meta_drift",
                "The YAML meta identity changed before route evidence publication.");
        }

        if (!route.ParallelAttemptAdmitted)
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_v4_not_admitted",
                "A large YAML candidate did not receive source-bound prefix admission.");
        }

        return new RebuildProjectionRecordRouteEvidence(
            RebuildProjectionRouteEvidence.ComputeRecordBindingSha256(record),
            IndexWorkerProductionRouteOwners.LargeYamlV4,
            RebuildProjectionPrefixAdmission.Admitted);
    }

    private string ResolveSourcePath(RepresentativeDatasetRecord record)
    {
        if (!ManifestInvariant.IsUnder(record.LogicalPath, record.ScopeRoot))
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_scope_unsupported",
                "The Dataset record is outside its declared logical root.");
        }

        if (!sourceRoots.TryGetValue(record.ScopeRoot, out var resolvedRoot))
        {
            resolvedRoot = ProductionSourceRootResolver.Resolve(
                paths.ProjectRoot,
                new[] { record.ScopeRoot }).Single();
            sourceRoots.Add(record.ScopeRoot, resolvedRoot);
        }

        var relative = record.LogicalPath[(record.ScopeRoot.Length + 1)..]
            .Replace('/', Path.DirectorySeparatorChar);
        var root = Path.GetFullPath(resolvedRoot.Binding.PhysicalRoot)
            .TrimEnd('\\', '/');
        if (!root.StartsWith(paths.ProjectRoot + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_root_escape",
                "The resolved source root is outside the Dataset project boundary.");
        }
        AssertNoReparse(paths.ProjectRoot, root);
        var source = Path.GetFullPath(Path.Combine(root, relative));
        if (!source.StartsWith(root + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_source_escape",
                "The Dataset logical path escaped its declared source root.");
        }

        AssertNoReparse(root, source);
        AssertNoReparse(root, source + ".meta");
        return source;
    }

    private void AssertNoReparse(string root, string path)
    {
        var current = Path.GetFullPath(root).TrimEnd('\\', '/');
        if ((File.Exists(current) || Directory.Exists(current)) && reparseProbe(current))
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_reparse_boundary",
                "The source-bound route crossed a reparse point.");
        }

        var relative = Path.GetRelativePath(current, Path.GetFullPath(path));
        foreach (var segment in relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if ((File.Exists(current) || Directory.Exists(current)) &&
                reparseProbe(current))
            {
                throw new ProjectServiceContractException(
                    "projection_route_evidence_reparse_boundary",
                    "The source-bound route crossed a reparse point.");
            }
        }
    }

    private static void RequireMetaLock(
        RepresentativeDatasetRecord record,
        StableReader.FileSeal seal)
    {
        if (record.Meta == null || seal.Signature.Strength != StableReader.FileIdentityStrength.Strong ||
            seal.Signature.DeletePending || seal.Length != record.Meta.Bytes ||
            !string.Equals(seal.Sha256, record.Meta.Sha256, StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "projection_route_evidence_meta_lock_mismatch",
                "The Stable Reader meta seal did not match the Dataset lock.");
        }
    }

}

internal sealed record ProjectionRouteEvidenceMaterializationOptions(
    string ProjectRoot,
    string DatasetDirectory,
    string ExpectedManifestSha256)
{
    public static ProjectionRouteEvidenceMaterializationOptions Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < args.Length; index++)
        {
            var option = args[index];
            if (!Supported.Contains(option) || values.ContainsKey(option) ||
                ++index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
            {
                throw new ArgumentException(
                    "Projection route evidence arguments are incomplete or ambiguous.");
            }

            values.Add(option, args[index]);
        }

        if (values.Count != Supported.Count)
        {
            throw new ArgumentException(
                "Projection route evidence requires every documented argument.");
        }

        return new ProjectionRouteEvidenceMaterializationOptions(
            Path.GetFullPath(values["--project-root"]),
            Path.GetFullPath(values["--dataset"]),
            values["--expected-manifest-sha256"]);
    }

    private static readonly HashSet<string> Supported = new(StringComparer.Ordinal)
    {
        "--project-root",
        "--dataset",
        "--expected-manifest-sha256"
    };
}

internal static class ProjectionRouteEvidenceMaterializationCommand
{
    public const string Command = "projection-route-evidence-materialize";

    public static int Run(string[] args)
    {
        try
        {
            using var deadline = new CancellationTokenSource(
                ProjectionRouteEvidenceMaterializer.MaximumRunDuration);
            var options = ProjectionRouteEvidenceMaterializationOptions.Parse(args);
            _ = ProjectionRouteEvidenceMaterializer.CreateProduction(options.ProjectRoot)
                .MaterializeAndPublish(
                    options.DatasetDirectory,
                    options.ExpectedManifestSha256,
                    deadline.Token);
            Console.WriteLine("Projection route evidence materialization: success.");
            return 0;
        }
        catch (ProjectServiceContractException exception)
        {
            Console.Error.WriteLine(
                "Projection route evidence materialization failed: " +
                ProjectionRouteEvidenceCommandError.NormalizeCode(exception.Code) + ".");
            return 2;
        }
        catch (IndexWorkerContractException exception)
        {
            Console.Error.WriteLine(
                "Projection route evidence materialization failed: " +
                ProjectionRouteEvidenceCommandError.NormalizeCode(exception.Code) + ".");
            return 2;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine(
                "Projection route evidence materialization failed: cancelled_or_timed_out.");
            return 2;
        }
        catch (ArgumentException)
        {
            Console.Error.WriteLine(
                "Projection route evidence materialization failed: invalid_arguments.");
            return 1;
        }
        catch
        {
            Console.Error.WriteLine(
                "Projection route evidence materialization failed: unexpected_failure.");
            return 1;
        }
    }

}
