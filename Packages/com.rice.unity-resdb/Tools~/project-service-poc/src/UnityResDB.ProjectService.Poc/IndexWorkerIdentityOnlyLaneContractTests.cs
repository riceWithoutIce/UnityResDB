using System.Text;
using Microsoft.Data.Sqlite;
using Aggregator = Rice.UnityResDB.FactAggregator;
using StableReader = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal static partial class IndexWorkerContractTests
{
    public static IReadOnlyList<ContractFixtureResult> RunIdentityOnlyFocused(
        ProjectServicePaths paths)
    {
        using var context = new IndexWorkerContractContext(paths, "identity-only-lane");
        var fixtures = new (string Name, Func<IndexWorkerContractContext, Task> Run)[]
        {
            ("identity_only_extension_classification_and_canonical_vector",
                IdentityOnlyClassificationAndVectorAsync),
            ("identity_only_reader_reads_only_one_complete_meta_body",
                IdentityOnlyReaderBoundaryAsync),
            ("identity_only_reader_failures_release_owned_resources",
                IdentityOnlyFailureBoundariesAsync),
            ("identity_only_worker_bypasses_parser_and_source_content_capacity",
                IdentityOnlyWorkerPublicationAsync),
            ("identity_only_worker_failure_preserves_active_generation",
                IdentityOnlyWorkerRollbackAsync),
            ("identity_only_source_binding_escape_preserves_active_generation",
                SourceBindingEscapeAsync),
            ("adjacent_yaml_route_retains_content_evidence_and_parser_metrics",
                IdentityOnlyAdjacentYamlAsync)
        };
        return fixtures.Select(value => RunOneAsync(context, value.Name, value.Run)
                .GetAwaiter()
                .GetResult())
            .ToArray();
    }

    private static Task IdentityOnlyClassificationAndVectorAsync(
        IndexWorkerContractContext context)
    {
        _ = context;
        foreach (var path in new[] { "a.cs", "a.CS", "a.shader", "a.Lua" })
        {
            Require(
                StableReader.StableResourceClassPolicy.Classify(path) == "code_target",
                "A code-target extension did not classify deterministically.");
        }

        foreach (var path in new[] { "a.luac", "a.bin", "a.unknown", "a" })
        {
            Require(
                StableReader.StableResourceClassPolicy.Classify(path) == "opaque",
                "An opaque extension did not classify deterministically.");
        }

        foreach (var path in new[] { "a.prefab", "a.UNITY", "a.mat", "a.asset" })
        {
            Require(
                StableReader.StableResourceClassPolicy.Classify(path) == "yaml_candidate",
                "An existing YAML allowlist classification changed.");
        }

        var vector = new StableReader.FileSignature(
            StableReader.FileIdentityStrength.Strong,
            ulong.MaxValue,
            "0123456789abcdeffedcba9876543210",
            4_294_967_297,
            638_700_000_000_000_000,
            638_700_000_000_000_001,
            638_700_000_000_000_002,
            DeletePending: false);
        Require(
            StableReader.StrongIdentityEvidence.ComputeDigest(vector) ==
                "4da1c34cb35540643b7a01932db3334ad2324b7490c84d8cebb92878b198eae4",
            "The strong_identity_v1 canonical vector changed.");
        var invalid = vector with { FileId = vector.FileId!.ToUpperInvariant() };
        Require(
            RequireThrows<StableReader.StableReaderException>(() =>
                StableReader.StrongIdentityEvidence.ComputeDigest(invalid)).Code ==
                    "strong_identity_invalid",
            "A non-canonical strong identity was accepted.");
        Require(
            RequireThrows<Aggregator.AggregatorContractException>(() => new Aggregator.AssetIdentityInput(
                "71000000000000000000000000000001",
                "Assets/vector.cs",
                "code_target",
                Aggregator.AssetNodeKind.IdentityOnly,
                Aggregator.OutgoingCoverageKind.IdentityOnly,
                new string('a', 64),
                new string('b', 64),
                Aggregator.SourceEvidenceKinds.StrongIdentityV1,
                new string('c', 64),
                1)).Code == "source_evidence_contradictory",
            "A strong-identity compatibility-slot mismatch was accepted.");
        return Task.CompletedTask;
    }

    private static async Task IdentityOnlyReaderBoundaryAsync(
        IndexWorkerContractContext context)
    {
        var fixture = CreateIdentityOnlyFixture(
            context,
            "reader-boundary",
            "sample.lua",
            "72000000000000000000000000000001",
            new byte[4096],
            externalTarget: "72000000000000000000000000000002");
        var reader = new StableReader.IdentityOnlyAssetReader(
            new StableReader.StableFileReader(),
            new StableReader.MetaYamlAdapter());
        var outcome = await reader.ProcessAsync(
            new StableReader.IdentityOnlyReadScenario(
                "reader-boundary",
                fixture.SourcePath,
                "code_target"),
            CancellationToken.None).ConfigureAwait(false);
        var expectedDigest = StableReader.StrongIdentityEvidence.ComputeDigest(
            StableReader.WindowsFileIdentity.CapturePath(fixture.SourcePath));
        Require(
            outcome.Success && outcome.Node != null && outcome.MetaSeal != null &&
            outcome.Telemetry.SourceReadCalls == 0 &&
            outcome.Telemetry.MetaReadCalls == 1 &&
            outcome.Telemetry.Passes.Count == 1 &&
            outcome.Telemetry.Passes[0].Stage == "meta" &&
            outcome.Telemetry.Passes[0].BytesRead == fixture.MetaLength &&
            outcome.Telemetry.BytesRead == fixture.MetaLength &&
            outcome.Node.SourceLength == fixture.SourceLength &&
            outcome.Node.SourceEvidenceKind == "strong_identity_v1" &&
            outcome.Node.SourceEvidenceDigest == expectedDigest &&
            outcome.Node.SourceSha256 == expectedDigest &&
            outcome.Node.MetaSha256 == IndexWorkerProtocol.ComputeSha256(fixture.MetaPath) &&
            outcome.Node.ExternalObjectEdges.Count == 1,
            "The identity-only reader crossed its source/meta read or Evidence boundary.");
        RequireExclusiveOpen(fixture.SourcePath);
        RequireExclusiveOpen(fixture.MetaPath);
    }

    private static async Task IdentityOnlyFailureBoundariesAsync(
        IndexWorkerContractContext context)
    {
        var reader = new StableReader.IdentityOnlyAssetReader(
            new StableReader.StableFileReader(),
            new StableReader.MetaYamlAdapter());

        var missing = await reader.ProcessAsync(
            new StableReader.IdentityOnlyReadScenario(
                "missing-source",
                Path.Combine(context.Paths.CreateCaseRoot("identity-missing"), "missing.bin"),
                "opaque"),
            CancellationToken.None).ConfigureAwait(false);
        Require(!missing.Success && missing.Outcome == "missing_source",
            "A missing source did not fail closed.");

        var weakFixture = CreateIdentityOnlyFixture(
            context,
            "identity-weak",
            "weak.bin",
            "73000000000000000000000000000001",
            new byte[16]);
        var weak = await reader.ProcessAsync(
            new StableReader.IdentityOnlyReadScenario(
                "weak-source",
                weakFixture.SourcePath,
                "opaque",
                ForceWeakSourceIdentity: true),
            CancellationToken.None).ConfigureAwait(false);
        Require(!weak.Success && weak.Outcome == "strong_identity_unavailable" &&
            weak.Telemetry.BytesRead == 0,
            "A weak-only source identity crossed the fail-closed boundary.");

        var malformed = CreateIdentityOnlyFixture(
            context,
            "identity-malformed",
            "malformed.bin",
            "73000000000000000000000000000002",
            new byte[16],
            metaOverride: "not: [valid\n");
        var malformedOutcome = await reader.ProcessAsync(
            new StableReader.IdentityOnlyReadScenario(
                "malformed-meta",
                malformed.SourcePath,
                "opaque"),
            CancellationToken.None).ConfigureAwait(false);
        Require(!malformedOutcome.Success && malformedOutcome.Outcome == "invalid_meta",
            "Malformed meta evidence did not fail closed.");
        RequireExclusiveOpen(malformed.SourcePath);
        RequireExclusiveOpen(malformed.MetaPath);

        var sourceDrift = CreateIdentityOnlyFixture(
            context,
            "identity-source-drift",
            "drift.cs",
            "73000000000000000000000000000003",
            new byte[16]);
        var driftOutcome = await reader.ProcessAsync(
            new StableReader.IdentityOnlyReadScenario(
                "source-drift",
                sourceDrift.SourcePath,
                "code_target",
                BeforeFinalValidation: () => File.AppendAllText(
                    sourceDrift.SourcePath,
                    "x",
                    Encoding.ASCII)),
            CancellationToken.None).ConfigureAwait(false);
        Require(!driftOutcome.Success && driftOutcome.Outcome == "changed_during_identity_capture",
            "Source drift did not fail the identity-only route closed.");
        RequireExclusiveOpen(sourceDrift.SourcePath);

        var replacement = CreateIdentityOnlyFixture(
            context,
            "identity-source-replacement",
            "replacement.shader",
            "73000000000000000000000000000007",
            new byte[16]);
        var replacementBytes = Enumerable.Repeat((byte)0x5a, 16).ToArray();
        var replacementPath = replacement.SourcePath + ".new";
        File.WriteAllBytes(replacementPath, replacementBytes);
        var replacementOutcome = await reader.ProcessAsync(
            new StableReader.IdentityOnlyReadScenario(
                "source-replacement",
                replacement.SourcePath,
                "code_target",
                BeforeFinalValidation: () =>
                {
                    File.Move(replacement.SourcePath, replacement.SourcePath + ".old");
                    File.Move(replacementPath, replacement.SourcePath);
                }),
            CancellationToken.None).ConfigureAwait(false);
        Require(!replacementOutcome.Success &&
            replacementOutcome.Outcome == "changed_during_identity_capture",
            "Source replacement did not fail the identity-only route closed.");
        RequireExclusiveOpen(replacement.SourcePath);

        var metaDrift = CreateIdentityOnlyFixture(
            context,
            "identity-meta-drift",
            "drift.luac",
            "73000000000000000000000000000004",
            new byte[16]);
        var metaDriftOutcome = await reader.ProcessAsync(
            new StableReader.IdentityOnlyReadScenario(
                "meta-drift",
                metaDrift.SourcePath,
                "opaque",
                BeforeFinalValidation: () => File.AppendAllText(
                    metaDrift.MetaPath,
                    "# drift\n",
                    Encoding.ASCII)),
            CancellationToken.None).ConfigureAwait(false);
        Require(!metaDriftOutcome.Success &&
            metaDriftOutcome.Outcome == "changed_during_identity_capture",
            "Meta drift did not fail the identity-only route closed.");
        RequireExclusiveOpen(metaDrift.MetaPath);

        var cancelled = CreateIdentityOnlyFixture(
            context,
            "identity-cancelled",
            "cancelled.unknown",
            "73000000000000000000000000000005",
            new byte[16]);
        using (var cancellation = new CancellationTokenSource())
        {
            await RequireThrowsAsync<OperationCanceledException>(() => reader.ProcessAsync(
                new StableReader.IdentityOnlyReadScenario(
                    "cancelled",
                    cancelled.SourcePath,
                    "opaque",
                    BeforeFinalValidation: cancellation.Cancel),
                cancellation.Token));
        }

        RequireExclusiveOpen(cancelled.SourcePath);
        var injected = CreateIdentityOnlyFixture(
            context,
            "identity-injected",
            "injected.bin",
            "73000000000000000000000000000006",
            new byte[16]);
        await RequireThrowsAsync<StableReader.ProbeExecutionException>(() => reader.ProcessAsync(
            new StableReader.IdentityOnlyReadScenario(
                "injected",
                injected.SourcePath,
                "opaque",
                MetaProbe: new StableReader.DelegateReadProgressProbe(
                    1,
                    _ => true,
                    () => throw new InvalidOperationException("injected meta read failure"))),
            CancellationToken.None));
        RequireExclusiveOpen(injected.SourcePath);
        RequireExclusiveOpen(injected.MetaPath);
    }

    private static async Task IdentityOnlyWorkerPublicationAsync(
        IndexWorkerContractContext context)
    {
        context.AddStandaloneAsset(
            "Assets/Identity/Code.cs",
            "74000000000000000000000000000001",
            "code_target",
            new byte[4096]);
        context.AddStandaloneAsset(
            "Assets/Identity/Bytecode.luac",
            "74000000000000000000000000000002",
            "opaque",
            new byte[8192]);
        var opaqueAssetPath = context.GetAssetPhysicalPath("Assets/Identity/Bytecode.luac");
        File.WriteAllText(
            opaqueAssetPath + ".meta",
            "fileFormatVersion: 2\n" +
            "guid: 74000000000000000000000000000002\n" +
            "NativeFormatImporter:\n  externalObjects:\n" +
            "  - first:\n      type: UnityEngine:Material\n" +
            "      assembly: UnityEngine.CoreModule\n      name: Synthetic\n" +
            "    second: {fileID: 2100000, guid: 74000000000000000000000000000001, type: 2}\n",
            new UTF8Encoding(false));
        var manifest = context.PublishManifest("identity-only-success");
        context.Manifest = manifest;
        var metaBytes = new[]
        {
            context.GetAssetPhysicalPath("Assets/Identity/Code.cs"),
            opaqueAssetPath
        }.Sum(value => new FileInfo(value + ".meta").Length);
        var request = context.CreateRequest(
            "identity-only-success",
            manifest,
            context.DefaultLimits() with { MaximumSourceBytes = 1 },
            workerLaunchId: "a1b2c3d4-e5f6-47a8-9b0c-1d2e3f405162");
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var active = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Identity-only publication did not create an active generation.");
        context.Active = active;
        Require(
            result.Published && result.State == IndexWorkerTerminalState.Published &&
            result.IdentityCount == 2 && result.FactCount == 1 &&
            result.MaximumParserConcurrency == 0 &&
            result.Performance.OrdinaryProviderAttemptCount == 0 &&
            result.Performance.StableReaderSourceReadBytes == 0 &&
            result.Performance.StableReaderMetaReadBytes == metaBytes,
            "The Worker read source content, charged logical source length, or acquired Parser capacity.");

        using var connection = OpenReadOnly(active.DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT source_path, source_evidence_kind, source_sha256, " +
            "source_evidence_digest, source_length, node_kind, outgoing_coverage " +
            "FROM assets ORDER BY source_path;";
        using var rows = command.ExecuteReader();
        var observed = new List<(string Path, string Kind, string Sha, string Digest,
            long Length, string Node, string Coverage)>();
        while (rows.Read())
        {
            observed.Add((
                rows.GetString(0),
                rows.GetString(1),
                rows.GetString(2),
                rows.GetString(3),
                rows.GetInt64(4),
                rows.GetString(5),
                rows.GetString(6)));
        }

        Require(observed.Count == 2 && observed.All(value =>
                value.Kind == "strong_identity_v1" &&
                value.Sha == value.Digest &&
                value.Length > 1) &&
            observed.Single(value => value.Path.EndsWith("Code.cs", StringComparison.Ordinal))
                .Node == "identity_only" &&
            observed.Single(value => value.Path.EndsWith("Bytecode.luac", StringComparison.Ordinal))
                .Coverage == "meta_only",
            "Published identity-only rows lost Source Evidence or graph coverage semantics.");
    }

    private static async Task IdentityOnlyWorkerRollbackAsync(
        IndexWorkerContractContext context)
    {
        var active = context.Active ?? throw new InvalidOperationException(
            "Identity-only rollback requires an active generation.");
        context.AddStandaloneAsset(
            "Assets/Identity/Broken.bin",
            "75000000000000000000000000000001",
            "opaque",
            new byte[32]);
        const string brokenLogicalPath = "Assets/Identity/Broken.bin";
        var brokenPhysicalPath = context.GetAssetPhysicalPath(brokenLogicalPath);
        File.WriteAllText(
            brokenPhysicalPath + ".meta",
            "not: [valid\n",
            new UTF8Encoding(false));
        context.Manifest = context.PublishManifest(
            "identity-only-failure",
            new[] { brokenLogicalPath });
        var request = context.CreateRequest(
            "identity-only-failure",
            context.Manifest,
            context.DefaultLimits());
        var result = await context.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var after = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Identity-only failure removed the active generation.");
        Require(
            !result.Published && result.State == IndexWorkerTerminalState.Failed &&
            result.ActiveGenerationBefore == active.Generation &&
            result.ActiveGenerationAfter == active.Generation &&
            after.Generation == active.Generation &&
            result.Performance.StableReaderSourceReadBytes == 0 &&
            result.MaximumParserConcurrency == 0,
            "An identity-only failure promoted partial state or changed Parser/source-read metrics.");
        RequireExclusiveOpen(brokenPhysicalPath);
        RequireExclusiveOpen(brokenPhysicalPath + ".meta");

        var cancellationManifest = context.PublishManifest(
            "identity-only-cancellation",
            new[] { "Assets/Identity/Code.cs" });
        var cancellationRequest = context.CreateRequest(
            "identity-only-cancellation",
            cancellationManifest,
            context.DefaultLimits() with { ArtificialFileDelayMilliseconds = 5_000 });
        using var cancellation = new CancellationTokenSource();
        var cancelled = await context.Launcher.ExecuteAsync(
            cancellationRequest,
            cancellation.Token,
            _ => cancellation.Cancel()).ConfigureAwait(false);
        after = context.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Identity-only cancellation removed the active generation.");
        Require(
            !cancelled.Published && cancelled.State == IndexWorkerTerminalState.Cancelled &&
            cancelled.ActiveGenerationBefore == active.Generation &&
            cancelled.ActiveGenerationAfter == active.Generation &&
            after.Generation == active.Generation,
            "Identity-only cancellation changed the active generation.");
    }

    private static async Task IdentityOnlyAdjacentYamlAsync(IndexWorkerContractContext context)
    {
        using var yamlContext = new IndexWorkerContractContext(
            context.Paths,
            "identity-only-adjacent-yaml");
        const string yaml =
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
            "--- !u!1 &1\nGameObject:\n  m_Name: Adjacent\n";
        yamlContext.AddStandaloneAsset(
            "Assets/Adjacent.asset",
            "76000000000000000000000000000001",
            "yaml_candidate",
            yaml);
        var manifest = yamlContext.PublishManifest("adjacent-yaml");
        var request = yamlContext.CreateRequest(
            "adjacent-yaml",
            manifest,
            yamlContext.DefaultLimits(),
            workerLaunchId: "b2c3d4e5-f6a7-48b9-8c0d-2e3f40516273");
        var result = await yamlContext.Launcher.ExecuteAsync(request).ConfigureAwait(false);
        var active = yamlContext.CreatePublisher().ReadActive() ?? throw new InvalidOperationException(
            "Adjacent YAML publication did not create an active generation.");
        using var connection = OpenReadOnly(active.DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT source_evidence_kind, source_sha256, source_evidence_digest " +
            "FROM assets;";
        using var row = command.ExecuteReader();
        Require(
            result.Published && result.MaximumParserConcurrency == 1 &&
            result.Performance.StableReaderSourceReadBytes == 0 &&
            result.Performance.OrdinaryProviderSourceReadBytes ==
                new FileInfo(yamlContext.GetAssetPhysicalPath("Assets/Adjacent.asset")).Length &&
            row.Read() &&
            row.GetString(0) == "content_sha256_v1" &&
            row.GetString(1) == row.GetString(2),
            "The adjacent YAML route changed its Parser, read, or content Evidence behavior.");
    }

    private static IdentityOnlyFixture CreateIdentityOnlyFixture(
        IndexWorkerContractContext context,
        string caseName,
        string fileName,
        string guid,
        byte[] sourceBytes,
        string? externalTarget = null,
        string? metaOverride = null)
    {
        var root = context.Paths.CreateCaseRoot(caseName);
        var sourcePath = Path.Combine(root, fileName);
        var metaPath = sourcePath + ".meta";
        File.WriteAllBytes(sourcePath, sourceBytes);
        var meta = metaOverride ?? (externalTarget == null
            ? $"fileFormatVersion: 2\nguid: {guid}\nNativeFormatImporter:\n  externalObjects: {{}}\n"
            : $"fileFormatVersion: 2\nguid: {guid}\nNativeFormatImporter:\n" +
              "  externalObjects:\n  - first:\n      type: UnityEngine:Material\n" +
              "      assembly: UnityEngine.CoreModule\n      name: Synthetic\n" +
              $"    second: {{fileID: 2100000, guid: {externalTarget}, type: 2}}\n");
        File.WriteAllText(metaPath, meta, new UTF8Encoding(false));
        return new IdentityOnlyFixture(
            sourcePath,
            metaPath,
            new FileInfo(sourcePath).Length,
            new FileInfo(metaPath).Length);
    }

    private static SqliteConnection OpenReadOnly(string path)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
            Cache = SqliteCacheMode.Private,
            Pooling = false
        }.ToString());
        connection.Open();
        return connection;
    }

    private static void RequireExclusiveOpen(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
    }

    private sealed record IdentityOnlyFixture(
        string SourcePath,
        string MetaPath,
        long SourceLength,
        long MetaLength);
}
