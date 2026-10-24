using System.Security.Cryptography;
using System.Text;
using Aggregator = Rice.UnityResDB.FactAggregator;
using StableReader = Rice.UnityResDB.StableReader;
using YamlProvider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static partial class IndexWorkerContractTests
{
    public static IReadOnlyList<ContractFixtureResult> RunOrdinaryYamlSingleStreamFocused(
        ProjectServicePaths paths)
    {
        return RunOrdinaryYamlSingleStreamFocused(paths, repairOnly: false);
    }

    public static IReadOnlyList<ContractFixtureResult> RunOrdinaryYamlSingleStreamRepairFocused(
        ProjectServicePaths paths)
    {
        return RunOrdinaryYamlSingleStreamFocused(paths, repairOnly: true);
    }

    private static IReadOnlyList<ContractFixtureResult> RunOrdinaryYamlSingleStreamFocused(
        ProjectServicePaths paths,
        bool repairOnly)
    {
        using var context = new IndexWorkerContractContext(
            paths,
            "ordinary-yaml-single-stream");
        var fixtures = new (string Name, Func<IndexWorkerContractContext, Task> Run)[]
        {
            ("ordinary_source_prefix_replay_hashes_one_physical_pass",
                OrdinarySourcePrefixReplayAsync),
            ("ordinary_source_encoding_failures_are_strict",
                OrdinarySourceEncodingFailuresAsync),
            ("ordinary_worker_publishes_complete_graph_with_exact_read_telemetry",
                OrdinaryWorkerGraphAndTelemetryAsync),
            ("ordinary_source_and_meta_drift_release_strong_leases",
                OrdinarySourceAndMetaDriftAsync),
            ("ordinary_scene_timeout_drains_and_finalizes_before_degradation",
                OrdinarySceneTimeoutAsync),
            ("ordinary_non_scene_finalization_timeout_fails_closed",
                OrdinaryNonSceneFinalizationTimeoutAsync),
            ("ordinary_scene_timeout_respects_require_complete",
                OrdinarySceneTimeoutRequireCompleteAsync),
            ("adjacent_identity_only_and_v4_routes_remain_owned",
                AdjacentIdentityOnlyAndV4Async),
            ("v4_admission_rejects_same_fingerprint_source_replacement",
                V4AdmissionRejectsSourceReplacementAsync)
        };
        var selectedFixtures = repairOnly
            ? new[] { fixtures[2], fixtures[7], fixtures[8] }
            : fixtures;
        if (repairOnly)
        {
            var results = new List<ContractFixtureResult>();
            foreach (var fixture in selectedFixtures)
            {
                var result = RunOneAsync(context, fixture.Name, fixture.Run)
                    .GetAwaiter()
                    .GetResult();
                results.Add(result);
                if (!result.Passed)
                {
                    break;
                }
            }

            return results;
        }

        return selectedFixtures.Select(value => RunOneAsync(context, value.Name, value.Run)
                .GetAwaiter()
                .GetResult())
            .ToArray();
    }

    private static Task OrdinarySourcePrefixReplayAsync(IndexWorkerContractContext context)
    {
        var root = context.Paths.CreateCaseRoot("ordinary-prefix-replay");
        var path = Path.Combine(root, "prefix.asset");
        var text = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
            new string('#', 8 * 1024) +
            "\n--- !u!1 &1\nGameObject:\n  m_Name: PrefixReplay\n";
        var content = new UTF8Encoding(true).GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(text))
            .ToArray();
        File.WriteAllBytes(path, content);
        var probe = new MonotonicReadProbe();
        using var session = StableReader.LockedSourceTextSession.Open(
            new StableReader.LockedSourceTextRequest(
                path,
                content.LongLength,
                ExpectedSha256: null,
                ForceWeakIdentity: false,
                probe),
            CancellationToken.None);
        var prefix = session.ReadPrefix(
            YamlProvider.DocumentRangeV4UnityYamlPrefixClassifier.MaximumPrefixProbeBytes);
        var reader = session.OpenReaderAfterPrefix();
        var first = new char[9];
        var firstRead = reader.Read(first, 0, first.Length);
        var completion = session.Complete(CancellationToken.None);
        var expectedSha256 = Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();
        Require(
            prefix.Length ==
                YamlProvider.DocumentRangeV4UnityYamlPrefixClassifier.MaximumPrefixProbeBytes &&
            firstRead == first.Length && new string(first) == "%YAML 1.1" &&
            completion.Success && completion.Seal != null &&
            completion.BytesRead == content.LongLength &&
            completion.Seal.Length == content.LongLength &&
            completion.Sha256 == expectedSha256 &&
            completion.Seal.Sha256 == expectedSha256 &&
            session.BytesRead == content.LongLength &&
            probe.LastBytesRead == content.LongLength && probe.ReadCalls >= 2,
            "The routing prefix was reread, omitted from the raw digest, or not drained to EOF.");

        using var resumable = StableReader.LockedSourceTextSession.Open(
            new StableReader.LockedSourceTextRequest(
                path,
                content.LongLength,
                ExpectedSha256: null,
                ForceWeakIdentity: false,
                Probe: null),
            CancellationToken.None);
        resumable.ReadPrefix(16);
        resumable.OpenReaderAfterPrefix();
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        var interrupted = resumable.Complete(cancelled.Token);
        var bytesAtCancellation = resumable.BytesRead;
        var resumed = resumable.Complete(CancellationToken.None);
        Require(
            !interrupted.Success && interrupted.Outcome == "cancelled" &&
            bytesAtCancellation == 16 && resumed.Success &&
            resumed.BytesRead == content.LongLength && resumed.Sha256 == expectedSha256,
            "A cancelled sequential drain continued reading or could not resume on its owner token.");
        return Task.CompletedTask;
    }

    private static Task OrdinarySourceEncodingFailuresAsync(IndexWorkerContractContext context)
    {
        var root = context.Paths.CreateCaseRoot("ordinary-encoding");
        var bomPath = Path.Combine(root, "utf16.asset");
        var utf16 = new byte[] { 0xff, 0xfe, 0x2d, 0x00 };
        File.WriteAllBytes(bomPath, utf16);
        using (var session = StableReader.LockedSourceTextSession.Open(
            new StableReader.LockedSourceTextRequest(
                bomPath,
                utf16.LongLength,
                ExpectedSha256: null,
                ForceWeakIdentity: false,
                Probe: null),
            CancellationToken.None))
        {
            RequireThrows<DecoderFallbackException>(() => session.ReadPrefix(utf16.Length));
        }

        foreach (var fixture in new[]
                 {
                     (Name: "malformed.asset", Bytes: new byte[]
                     {
                         0x2d, 0x2d, 0x2d, 0x0a, 0xc3, 0x28
                     }),
                     (Name: "incomplete.asset", Bytes: new byte[]
                     {
                         0x2d, 0x2d, 0x2d, 0x0a, 0xe2, 0x82
                     })
                 })
        {
            var path = Path.Combine(root, fixture.Name);
            File.WriteAllBytes(path, fixture.Bytes);
            using var session = StableReader.LockedSourceTextSession.Open(
                new StableReader.LockedSourceTextRequest(
                    path,
                    fixture.Bytes.LongLength,
                    ExpectedSha256: null,
                    ForceWeakIdentity: false,
                    Probe: null),
                CancellationToken.None);
            session.ReadPrefix(4);
            session.OpenReaderAfterPrefix();
            var completion = session.Complete(CancellationToken.None);
            Require(
                !completion.Success && completion.Outcome == "invalid_utf8" &&
                completion.BytesRead == fixture.Bytes.LongLength,
                "Malformed or incomplete UTF-8 did not fail the complete raw source pass.");
        }

        return Task.CompletedTask;
    }

    private static async Task OrdinaryWorkerGraphAndTelemetryAsync(
        IndexWorkerContractContext context)
    {
        using var worker = new IndexWorkerContractContext(
            context.Paths,
            "ordinary-worker-graph");
        const string delayingTarget = "81000000000000000000000000000002";
        const string metaTarget = "81000000000000000000000000000003";
        const string guid = "81000000000000000000000000000001";
        const string logicalPath = "Assets/SingleStream/Graph.asset";
        var yaml = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
            "--- !u!1 &1\nGameObject:\n  m_Name: SingleStream\n" +
            "  m_Target: {fileID: 2100000, guid: " + delayingTarget + ", type: 2}\n";
        var source = new UTF8Encoding(true).GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(yaml))
            .ToArray();
        worker.AddStandaloneAsset(logicalPath, guid, "yaml_candidate", source);
        var sourcePath = worker.GetAssetPhysicalPath(logicalPath);
        var metaPath = sourcePath + ".meta";
        File.WriteAllText(
            metaPath,
            $$"""
            fileFormatVersion: 2
            guid: {{guid}}
            NativeFormatImporter:
              externalObjects:
              - first:
                  type: UnityEngine:Material
                  assembly: UnityEngine.CoreModule
                  name: SingleStreamMeta
                second: {fileID: 2100000, guid: {{metaTarget}}, type: 2}

            """,
            new UTF8Encoding(false, true));
        var metaLength = new FileInfo(metaPath).Length;
        var manifest = worker.PublishManifest("ordinary-worker-graph");
        var request = worker.CreateRequest(
            "ordinary-worker-graph",
            manifest,
            worker.DefaultLimits() with
            {
                MaximumInputBytes = checked(source.LongLength + metaLength),
                MaximumSourceBytes = source.LongLength
            });
        var result = await worker.Launcher.ExecuteAsync(request).ConfigureAwait(false);
#if RESDB_PROVIDER_VALIDATION_HARNESS
        DirectCandidateSummaryEvidenceObserver.Capture?.Invoke(result);
#endif
        var active = worker.CreatePublisher().ReadActive() ??
            throw new InvalidOperationException("Ordinary YAML did not publish a generation.");
        using var connection = OpenReadOnly(active.DatabasePath);
        using var asset = connection.CreateCommand();
        asset.CommandText =
            "SELECT source_sha256, source_evidence_kind, source_evidence_digest, " +
            "source_length FROM assets WHERE guid = $guid;";
        asset.Parameters.AddWithValue("$guid", guid);
        using var row = asset.ExecuteReader();
        Require(row.Read(), "The ordinary YAML Asset Identity was not published.");
        var sourceSha256 = row.GetString(0);
        var evidenceKind = row.GetString(1);
        var evidenceDigest = row.GetString(2);
        var sourceLength = row.GetInt64(3);
        Require(!row.Read(), "The ordinary YAML Asset Identity was duplicated.");
        using var evidence = connection.CreateCommand();
        evidence.CommandText =
            "SELECT provider, target_guid FROM reference_evidence " +
            "WHERE source_guid = $guid ORDER BY provider, target_guid;";
        evidence.Parameters.AddWithValue("$guid", guid);
        var observed = new List<(string Provider, string Target)>();
        using (var rows = evidence.ExecuteReader())
        {
            while (rows.Read())
            {
                observed.Add((rows.GetString(0), rows.GetString(1)));
            }
        }

        var expectedSha256 = Convert.ToHexString(SHA256.HashData(source)).ToLowerInvariant();
        Require(
            result.Published && result.CandidateStatus == "valid_complete" &&
            result.MaximumParserConcurrency == 1 &&
            result.Performance.StableReaderSourceReadBytes == 0 &&
            result.Performance.StableReaderMetaReadBytes == metaLength &&
            result.Performance.OrdinaryProviderSourceReadBytes == source.LongLength &&
            result.Performance.OrdinaryProviderAttemptCount == 1 &&
            sourceSha256 == expectedSha256 && evidenceDigest == expectedSha256 &&
            evidenceKind == Aggregator.SourceEvidenceKinds.ContentSha256V1 &&
            sourceLength == source.LongLength && observed.Count == 2 &&
            observed.Contains(("meta_yaml_v1", metaTarget)) &&
            observed.Contains(("unity_yaml_v1", delayingTarget)),
            "Ordinary YAML graph, Evidence, or single-pass telemetry changed.");
        RequireExclusiveOpen(sourcePath);
        RequireExclusiveOpen(metaPath);
    }

    private static async Task OrdinarySourceAndMetaDriftAsync(
        IndexWorkerContractContext context)
    {
        var root = context.Paths.CreateCaseRoot("ordinary-identity-drift");
        var sourcePath = Path.Combine(root, "drift.asset");
        var displacedSource = sourcePath + ".displaced";
        var source = Encoding.UTF8.GetBytes("--- !u!1 &1\nGameObject:\n  m_Name: Stable\n");
        File.WriteAllBytes(sourcePath, source);
        try
        {
            using var session = StableReader.LockedSourceTextSession.Open(
                new StableReader.LockedSourceTextRequest(
                    sourcePath,
                    source.LongLength,
                    ExpectedSha256: null,
                    ForceWeakIdentity: false,
                    Probe: null),
                CancellationToken.None);
            session.ReadPrefix(Math.Min(8, source.Length));
            session.OpenReaderAfterPrefix();
            File.Move(sourcePath, displacedSource);
            File.WriteAllBytes(sourcePath, source);
            var completion = session.Complete(CancellationToken.None);
            Require(
                !completion.Success && completion.Outcome == "changed_during_read",
                "A replaced ordinary source retained publication eligibility.");
        }
        finally
        {
            if (File.Exists(sourcePath))
            {
                RequireExclusiveOpen(sourcePath);
                File.Delete(sourcePath);
            }
            if (File.Exists(displacedSource))
            {
                RequireExclusiveOpen(displacedSource);
                File.Delete(displacedSource);
            }
        }

        var metaPath = Path.Combine(root, "drift.asset.meta");
        var displacedMeta = metaPath + ".displaced";
        File.WriteAllText(
            metaPath,
            "fileFormatVersion: 2\nguid: 82000000000000000000000000000001\n",
            new UTF8Encoding(false, true));
        var reader = new StableReader.StableFileReader();
        var metaRead = await reader.ReadStrongAsync(
            metaPath,
            new StableReader.StableReadRequest(
                CaptureContent: true,
                ForceWeakIdentity: false,
                QuietWindowMilliseconds: 1,
                MaximumCapturedBytes: 4 * 1024 * 1024,
                Probe: null),
            CancellationToken.None).ConfigureAwait(false);
        var metaSeal = metaRead.Success && metaRead.Seal != null
            ? metaRead.Seal
            : throw new InvalidOperationException("The meta fixture was not readable.");
        try
        {
            using var lease = reader.OpenStrongIdentityLease(metaPath, CancellationToken.None);
            Require(
                metaSeal.Signature.EquivalentTo(lease.Signature),
                "The meta identity changed before the drift fixture started.");
            File.Move(metaPath, displacedMeta);
            File.WriteAllText(metaPath, "replacement-meta\n", new UTF8Encoding(false, true));
            RequireThrows<StableReader.StableReaderException>(() =>
                lease.Validate(CancellationToken.None));
        }
        finally
        {
            if (File.Exists(metaPath))
            {
                RequireExclusiveOpen(metaPath);
                File.Delete(metaPath);
            }
            if (File.Exists(displacedMeta))
            {
                RequireExclusiveOpen(displacedMeta);
                File.Delete(displacedMeta);
            }
        }
    }

    private static async Task OrdinarySceneTimeoutAsync(IndexWorkerContractContext context)
    {
        using var worker = new IndexWorkerContractContext(
            context.Paths,
            "ordinary-scene-timeout");
        const string logicalPath = "Assets/SingleStream/Timeout.unity";
        const string guid = "83000000000000000000000000000001";
        const string targetGuid = "83000000000000000000000000000002";
        var source = Encoding.UTF8.GetBytes(
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
            "--- !u!1 &1\nGameObject:\n  m_Name: Timeout\n" +
            "  m_Target: {fileID: 2100000, guid: " + targetGuid + ", type: 2}\n");
        worker.AddStandaloneAsset(logicalPath, guid, "yaml_candidate", source);
        var sourcePath = worker.GetAssetPhysicalPath(logicalPath);
        var metaLength = new FileInfo(sourcePath + ".meta").Length;
        var manifest = worker.PublishManifest("ordinary-scene-timeout");
        var request = worker.CreateRequest(
            "ordinary-scene-timeout",
            manifest,
            worker.DefaultLimits() with { YamlFileTimeoutMilliseconds = 500 });
        request = EnableSyntheticYamlTimeout(request, delayMilliseconds: 750);
        var result = await worker.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var active = worker.CreatePublisher().ReadActive() ??
            throw new InvalidOperationException("Scene timeout did not publish degraded evidence.");
        var inspected = Aggregator.AggregatorDatabase.Inspect(active.DatabasePath);
        var attempt = inspected.Attempts.Single(value => value.SourcePath == logicalPath);
        var asset = inspected.Assets.Single(value => value.SourcePath == logicalPath);
        var expectedSha256 = Convert.ToHexString(SHA256.HashData(source)).ToLowerInvariant();
        Require(
            result.Published && result.CandidateStatus == "valid_degraded" &&
            inspected.CandidateStatus == "valid_degraded",
            $"Scene timeout terminal outcome changed: published={result.Published}, " +
            $"result_candidate={result.CandidateStatus}, " +
            $"database_candidate={inspected.CandidateStatus}.");
        Require(
            attempt.State == "cancelled" && attempt.FailureCode == "file_timeout" &&
            attempt.SourceBytesRead == source.LongLength,
            $"Scene timeout attempt changed: state={attempt.State}, " +
            $"failure={attempt.FailureCode}, bytes={attempt.SourceBytesRead}, " +
            $"expected_bytes={source.LongLength}.");
        Require(
            inspected.ProvisionalFactCount == 0 &&
            attempt.ProvisionalFactCount == 1 && attempt.CommittedFactCount == 0 &&
            inspected.Evidence.All(value => value.SourcePath != logicalPath),
            $"Scene timeout Fact rollback changed: database_provisional=" +
            $"{inspected.ProvisionalFactCount}, attempt_provisional=" +
            $"{attempt.ProvisionalFactCount}, attempt_committed=" +
            $"{attempt.CommittedFactCount}.");
        Require(
            asset.SourceSha256 == expectedSha256 &&
            asset.SourceEvidenceDigest == expectedSha256 &&
            asset.SourceLength == source.LongLength,
            $"Scene timeout identity evidence changed: source_sha={asset.SourceSha256}, " +
            $"evidence_digest={asset.SourceEvidenceDigest}, " +
            $"source_length={asset.SourceLength}.");
        Require(
            result.Performance.StableReaderSourceReadBytes == 0 &&
            result.Performance.StableReaderMetaReadBytes == metaLength &&
            result.Performance.OrdinaryProviderSourceReadBytes == source.LongLength,
            $"Scene timeout read ownership changed: stable_source=" +
            $"{result.Performance.StableReaderSourceReadBytes}, stable_meta=" +
            $"{result.Performance.StableReaderMetaReadBytes}, ordinary_source=" +
            $"{result.Performance.OrdinaryProviderSourceReadBytes}.");
        RequireExclusiveOpen(sourcePath);
        RequireExclusiveOpen(sourcePath + ".meta");
    }

    private static async Task OrdinaryNonSceneFinalizationTimeoutAsync(
        IndexWorkerContractContext context)
    {
        using var worker = new IndexWorkerContractContext(
            context.Paths,
            "ordinary-non-scene-finalization-timeout");
        const string seedPath = "Assets/SingleStream/Seed.cs";
        worker.AddStandaloneAsset(
            seedPath,
            "83100000000000000000000000000001",
            "code_target",
            Encoding.UTF8.GetBytes("sealed class Seed {}\n"));
        var seedManifest = worker.PublishManifest(
            "ordinary-non-scene-seed",
            new[] { seedPath });
        var seeded = await worker.Launcher.ExecuteAsync(
            worker.CreateRequest(
                "ordinary-non-scene-seed",
                seedManifest,
                worker.DefaultLimits()))
            .ConfigureAwait(false);
        var active = worker.CreatePublisher().ReadActive() ??
            throw new InvalidOperationException("The timeout fixture did not seed an active generation.");
        Require(seeded.Published, "The timeout fixture seed was not published.");

        const string logicalPath = "Assets/SingleStream/Timeout.prefab";
        worker.AddStandaloneAsset(
            logicalPath,
            "83100000000000000000000000000002",
            "yaml_candidate",
            Encoding.UTF8.GetBytes(
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!1 &1\nGameObject:\n  m_Name: Timeout\n"));
        var manifest = worker.PublishManifest(
            "ordinary-non-scene-finalization-timeout",
            new[] { logicalPath });
        var request = worker.CreateRequest(
            "ordinary-non-scene-finalization-timeout",
            manifest,
            worker.DefaultLimits() with { YamlFileTimeoutMilliseconds = 25 });
        request = EnableSyntheticYamlTimeout(request, delayMilliseconds: 250);
        var result = await worker.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var after = worker.CreatePublisher().ReadActive() ??
            throw new InvalidOperationException("The failed timeout removed the active generation.");
        Require(
            !result.Published && result.State == IndexWorkerTerminalState.Failed &&
            result.FailureCode == "unity_yaml_file_timeout" &&
            result.ActiveGenerationBefore == active.Generation &&
            result.ActiveGenerationAfter == active.Generation &&
            after.Generation == active.Generation &&
            result.Performance.OrdinaryProviderAttemptCount == 1,
            "A non-Scene deadline reached after Provider execution published FileCompleted.");
    }

    private static async Task OrdinarySceneTimeoutRequireCompleteAsync(
        IndexWorkerContractContext context)
    {
        using var worker = new IndexWorkerContractContext(
            context.Paths,
            "ordinary-scene-timeout-require-complete");
        const string seedPath = "Assets/SingleStream/CompleteSeed.cs";
        worker.AddStandaloneAsset(
            seedPath,
            "83200000000000000000000000000001",
            "code_target",
            Encoding.UTF8.GetBytes("sealed class CompleteSeed {}\n"));
        var seedManifest = worker.PublishManifest(
            "ordinary-scene-require-complete-seed",
            new[] { seedPath });
        var seeded = await worker.Launcher.ExecuteAsync(
            worker.CreateRequest(
                "ordinary-scene-require-complete-seed",
                seedManifest,
                worker.DefaultLimits()))
            .ConfigureAwait(false);
        var active = worker.CreatePublisher().ReadActive() ??
            throw new InvalidOperationException("The require-complete fixture did not seed an active generation.");
        Require(seeded.Published, "The require-complete fixture seed was not published.");

        const string logicalPath = "Assets/SingleStream/RequireComplete.unity";
        worker.AddStandaloneAsset(
            logicalPath,
            "83200000000000000000000000000002",
            "yaml_candidate",
            Encoding.UTF8.GetBytes(
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!1 &1\nGameObject:\n  m_Name: RequireComplete\n"));
        var manifest = worker.PublishManifest(
            "ordinary-scene-timeout-require-complete",
            new[] { logicalPath });
        var request = worker.CreateRequest(
            "ordinary-scene-timeout-require-complete",
            manifest,
            worker.DefaultLimits() with { YamlFileTimeoutMilliseconds = 25 });
        request = EnableSyntheticYamlTimeout(
            request,
            delayMilliseconds: 250,
            allowDegraded: false);
        Require(request.RequireCompleteCandidate,
            "The default require_complete policy was disabled by the timeout fixture.");
        var result = await worker.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var after = worker.CreatePublisher().ReadActive() ??
            throw new InvalidOperationException("The rejected degraded candidate removed the active generation.");
        Require(
            !result.Published && result.State == IndexWorkerTerminalState.Failed &&
            result.FailureCode == "candidate_not_complete" &&
            after.Generation == active.Generation,
            "The default require_complete rule published a degraded Scene candidate.");
    }

    private static async Task AdjacentIdentityOnlyAndV4Async(IndexWorkerContractContext context)
    {
        using (var identity = new IndexWorkerContractContext(
                   context.Paths,
                   "ordinary-adjacent-identity"))
        {
            const string path = "Assets/SingleStream/Unread.cs";
            identity.AddStandaloneAsset(
                path,
                "84000000000000000000000000000001",
                "code_target",
                new byte[] { 0xff, 0xfe, 0x00, 0x00 });
            var manifest = identity.PublishManifest("ordinary-adjacent-identity");
            var request = identity.CreateRequest(
                "ordinary-adjacent-identity",
                manifest,
                identity.DefaultLimits() with { MaximumSourceBytes = 1 });
            var result = await identity.Launcher.ExecuteAsync(request).ConfigureAwait(false);
            Require(
                result.Published && result.MaximumParserConcurrency == 0 &&
                result.Performance.StableReaderSourceReadBytes == 0 &&
                result.Performance.OrdinaryProviderSourceReadBytes == 0 &&
                result.Performance.OrdinaryProviderAttemptCount == 0,
                "The identity-only lane began reading source content or entered the Parser.");
        }

        var fixture = CreateV4GeneratedFixture(context, "ordinary-adjacent-v4", withCuts: true);
        var settings = CreateGeneratedV4Settings(
            CreateGeneratedV4Profile(activationThresholdBytes: 1, profileEpoch: 25),
            IndexWorkerAttemptSettingsHandoff.AutomaticMode);
        var prefix = ReadBoundedPrefix(
            fixture.SourcePath,
            YamlProvider.DocumentRangeV4UnityYamlPrefixClassifier.MaximumPrefixProbeBytes);
        using var gate = new SemaphoreSlim(1, 1);
        var executor = new IndexWorkerDocumentRangeV4Executor(gate);
        var selected = executor.SelectRoute(
            fixture.LogicalPath,
            fixture.SourceIdentity,
            fixture.MetaIdentity,
            settings,
            prefix);
        var route = await executor.ExecuteAsync(
            CreateV4ExecutionRequest(
                context,
                fixture,
                "ordinary-adjacent-v4",
                fixture.LogicalPath,
                settings) with
            {
                AdmissionHandoff = selected.AdmissionHandoff
            },
            CancellationToken.None).ConfigureAwait(false);
        Require(
            selected.ParallelAttemptAdmitted && !selected.OrdinaryRouteSelected &&
            route.Success && route.ParallelAttemptAdmitted &&
            !route.OrdinaryRouteSelected && route.ParserFallbackCount == 0 &&
            route.Admission?.ReasonCode == selected.Admission?.ReasonCode &&
            route.Execution?.Receipt.Success == true &&
            (route.Execution?.Facts.Count ?? 0) > 0,
            "The supplied-prefix v4 route fell back or changed its terminal ownership.");
        RequireV4FixtureUnchanged(fixture);
    }

    private static async Task V4AdmissionRejectsSourceReplacementAsync(
        IndexWorkerContractContext context)
    {
        var fixture = CreateV4GeneratedFixture(
            context,
            "ordinary-v4-admission-drift",
            withCuts: true);
        var settings = CreateGeneratedV4Settings(
            CreateGeneratedV4Profile(activationThresholdBytes: 1, profileEpoch: 26),
            IndexWorkerAttemptSettingsHandoff.AutomaticMode);
        var prefix = ReadBoundedPrefix(
            fixture.SourcePath,
            YamlProvider.DocumentRangeV4UnityYamlPrefixClassifier.MaximumPrefixProbeBytes);
        using var gate = new SemaphoreSlim(1, 1);
        var executor = new IndexWorkerDocumentRangeV4Executor(gate);
        var selected = executor.SelectRoute(
            fixture.LogicalPath,
            fixture.SourceIdentity,
            fixture.MetaIdentity,
            settings,
            prefix);
        var handoff = selected.AdmissionHandoff ??
            throw new InvalidOperationException("The v4 drift fixture was not admitted.");
        var displaced = fixture.SourcePath + ".admission-source";
        var replacement = File.ReadAllBytes(fixture.SourcePath);
        replacement[^2] = replacement[^2] == (byte)'x' ? (byte)'y' : (byte)'x';
        File.Move(fixture.SourcePath, displaced);
        try
        {
            File.WriteAllBytes(fixture.SourcePath, replacement);
            File.SetLastWriteTimeUtc(
                fixture.SourcePath,
                new DateTime(fixture.SourceLastWriteUtcTicks, DateTimeKind.Utc));
            var replacementInfo = new FileInfo(fixture.SourcePath);
            var replacementIdentity = StableReader.WindowsFileIdentity.CapturePath(
                fixture.SourcePath);
            Require(
                replacementInfo.Length == fixture.SourceLength &&
                replacementInfo.LastWriteTimeUtc.Ticks == fixture.SourceLastWriteUtcTicks &&
                !replacementIdentity.EquivalentTo(fixture.SourceIdentity),
                "The v4 drift fixture did not preserve the weak Manifest fingerprint.");

            var route = await executor.ExecuteAsync(
                CreateV4ExecutionRequest(
                    context,
                    fixture,
                    "ordinary-v4-admission-drift",
                    fixture.LogicalPath,
                    settings) with
                {
                    AdmissionHandoff = handoff
                },
                CancellationToken.None).ConfigureAwait(false);
            Require(
                route.ParallelAttemptAdmitted && !route.OrdinaryRouteSelected &&
                !route.Success && !route.Cancelled &&
                route.FailureCode == IndexWorkerV4RoutingCodes.RouteDrift &&
                route.Admission == selected.Admission && route.Planning == null &&
                route.Execution == null &&
                IndexWorkerProtocol.ComputeSha256(fixture.SourcePath) != fixture.SourceSha256,
                "A stale v4 admission prefix/ticket was reused after source replacement.");
        }
        finally
        {
            if (File.Exists(fixture.SourcePath))
            {
                File.Delete(fixture.SourcePath);
            }
            File.Move(displaced, fixture.SourcePath);
            File.SetLastWriteTimeUtc(
                fixture.SourcePath,
                new DateTime(fixture.SourceLastWriteUtcTicks, DateTimeKind.Utc));
        }

        RequireV4FixtureUnchanged(fixture);
    }

    private static byte[] ReadBoundedPrefix(string path, int maximumBytes)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            64 * 1024,
            FileOptions.SequentialScan);
        var prefix = new byte[checked((int)Math.Min(maximumBytes, stream.Length))];
        var filled = 0;
        while (filled < prefix.Length)
        {
            var read = stream.Read(prefix, filled, prefix.Length - filled);
            if (read == 0)
            {
                break;
            }

            filled += read;
        }

        return filled == prefix.Length ? prefix : prefix[..filled];
    }

    private sealed class MonotonicReadProbe : StableReader.IReadProgressProbe
    {
        public int ReadCalls { get; private set; }

        public long LastBytesRead { get; private set; }

        public void OnBytesRead(string path, int pass, long bytesRead)
        {
            _ = path;
            Require(pass == 1 && bytesRead > LastBytesRead,
                "The physical source read probe was not strictly monotonic.");
            ReadCalls++;
            LastBytesRead = bytesRead;
        }
    }
}
