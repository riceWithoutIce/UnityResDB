using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;
using Aggregator = Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

internal static class SourceEvidenceSchemaContractTests
{
    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return new[]
        {
            RunOne("source_evidence_v5_round_trips_both_kinds", () =>
                V5RoundTripsBothKinds(paths)),
            RunOne("source_evidence_invalid_values_fail_closed", () =>
                InvalidValuesFailClosed(paths)),
            RunOne("source_evidence_changes_logical_identity_and_stays_separate", () =>
                LogicalIdentityAndGraphSeparation(paths)),
            RunOne("source_evidence_v4_remains_read_only_queryable", () =>
                LegacyV4RemainsQueryable(paths)),
            RunOne("source_evidence_external_query_backend_is_version_aware", () =>
                ExternalQueryBackendIsVersionAware(paths)),
            RunOne("source_evidence_v4_incremental_requires_full_rebuild", () =>
                LegacyIncrementalRequiresFullRebuild(paths)),
            RunOne("source_evidence_v4_to_v5_switch_is_atomic", () =>
                V4ToV5SwitchIsAtomic(paths)),
            RunOne("source_evidence_v5_incremental_baseline_is_allowed", () =>
                V5IncrementalBaselineIsAllowed(paths))
        };
    }

    private static ContractFixtureResult RunOne(string name, Action test)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            test();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch), null);
        }
        catch (Exception exception)
        {
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void V5RoundTripsBothKinds(ProjectServicePaths paths)
    {
        var content = Identity(1, Aggregator.SourceEvidenceKinds.ContentSha256V1, 'b', 17);
        var strong = Identity(2, Aggregator.SourceEvidenceKinds.StrongIdentityV1, 'd', 29);
        var candidate = CreateCandidate(paths, "v5-kinds", new[] { content, strong });
        var inspected = Aggregator.AggregatorDatabase.Inspect(candidate.DatabasePath);
        using var connection = OpenReadOnly(candidate.DatabasePath);

        Require(inspected.SchemaIdentity == Aggregator.AggregatorDatabase.SchemaIdentity &&
            inspected.SchemaVersion == 5 && ScalarLong(connection, "PRAGMA application_id;") ==
                Aggregator.AggregatorDatabase.ApplicationId &&
            ScalarLong(connection, "PRAGMA user_version;") == 5,
            "A fresh candidate did not use the required v5 SQLite identity.");
        var assets = inspected.Assets.OrderBy(value => value.Guid, StringComparer.Ordinal).ToArray();
        Require(assets.Length == 2 &&
            assets[0].SourceEvidenceKind == content.SourceEvidenceKind &&
            assets[0].SourceEvidenceDigest == content.SourceEvidenceDigest &&
            assets[0].SourceLength == content.SourceLength &&
            assets[1].SourceEvidenceKind == strong.SourceEvidenceKind &&
            assets[1].SourceEvidenceDigest == strong.SourceEvidenceDigest &&
            assets[1].SourceLength == strong.SourceLength,
            "A valid Source Evidence kind did not round-trip exactly.");
    }

    private static void InvalidValuesFailClosed(ProjectServicePaths paths)
    {
        RequireCode(
            () => Identity(3, "unknown_v1", 'b', 1),
            "source_evidence_kind_invalid");
        RequireCode(
            () => Identity(4, Aggregator.SourceEvidenceKinds.DiagnosticPrefixV1, 'b', 1),
            "source_evidence_kind_invalid");
        RequireThrows(() => new Aggregator.AssetIdentityInput(
            GuidFor(5),
            "Assets/5.asset",
            "asset",
            Aggregator.AssetNodeKind.IdentityOnly,
            Aggregator.OutgoingCoverageKind.IdentityOnly,
            Hash('a'),
            Hash('b'),
            Aggregator.SourceEvidenceKinds.StrongIdentityV1,
            new string('A', 64),
            1), "An uppercase Source Evidence digest was accepted.");
        RequireCode(
            () => Identity(6, Aggregator.SourceEvidenceKinds.ContentSha256V1, 'c', -1),
            "source_evidence_length_invalid");
        RequireThrows(() => new Aggregator.AssetIdentityInput(
            GuidFor(7),
            "Assets/7.asset",
            "asset",
            Aggregator.AssetNodeKind.IdentityOnly,
            Aggregator.OutgoingCoverageKind.IdentityOnly,
            Hash('a'),
            Hash('b'),
            Aggregator.SourceEvidenceKinds.ContentSha256V1,
            Hash('c'),
            1), "Contradictory content Source Evidence was accepted.");

        var malformed = Path.Combine(ScenarioRoot(paths, "missing-fields"), "missing.sqlite");
        CreateMissingEvidenceDatabase(malformed);
        RequireThrows(
            () => Aggregator.AggregatorDatabase.Inspect(malformed),
            "A v5 database missing Source Evidence fields was accepted.");
    }

    private static void LogicalIdentityAndGraphSeparation(ProjectServicePaths paths)
    {
        var first = CreateCandidate(paths, "logical-a", new[]
        {
            Identity(8, Aggregator.SourceEvidenceKinds.StrongIdentityV1, 'c', 41)
        });
        var second = CreateCandidate(paths, "logical-b", new[]
        {
            Identity(8, Aggregator.SourceEvidenceKinds.StrongIdentityV1, 'd', 41)
        });
        Require(first.Database.LogicalContentSha256 != second.Database.LogicalContentSha256,
            "Changing Source Evidence did not change deterministic logical identity.");

        using var connection = OpenReadOnly(first.DatabasePath);
        var assetColumns = ReadColumnNames(connection, "assets");
        var graphColumns = ReadColumnNames(connection, "reference_evidence");
        Require(assetColumns.Contains("source_evidence_kind") &&
            assetColumns.Contains("source_evidence_digest") &&
            assetColumns.Contains("source_length") &&
            !graphColumns.Contains("source_evidence_kind") &&
            !graphColumns.Contains("source_evidence_digest") &&
            !graphColumns.Contains("source_length"),
            "Source Evidence was mixed into graph reference_evidence storage.");
    }

    private static void LegacyV4RemainsQueryable(ProjectServicePaths paths)
    {
        var fixture = CreateLegacyPublication(paths, "v4-query");
        var active = fixture.Publisher.ReadActiveForQuery() ??
            throw new InvalidOperationException("The v4 active generation was not readable.");
        var query = Aggregator.AggregatorDatabase.ValidatePublishedForQuery(active.DatabasePath);
        var inspected = Aggregator.AggregatorDatabase.Inspect(active.DatabasePath);
        Require(active.StagingSchema == Aggregator.AggregatorDatabase.LegacySchemaIdentity &&
            query.SchemaVersion == 4 && query.AssetCount == 1 &&
            inspected.Assets.Single().SourceEvidenceKind == null &&
            inspected.Assets.Single().SourceEvidenceDigest == null &&
            inspected.Assets.Single().SourceLength == null,
            "The v4 query path rejected or fabricated Source Evidence.");
    }

    private static void ExternalQueryBackendIsVersionAware(ProjectServicePaths paths)
    {
        var identity = new ExternalQueryWireIdentity(
            "11111111-1111-4111-8111-111111111111",
            Hash('a'),
            Hash('b')).Validate();
        var freshness = new FixedExternalQueryFreshnessSource(ExternalQueryFreshness.Fresh());

        var legacy = CreateLegacyPublication(paths, "v4-manager-query");
        var legacyBackend = new PublishedExternalGenerationQueryBackend(
            identity,
            paths.RunRoot,
            legacy.PublicationRoot);
        using (var manager = new ExternalProjectQueryManager(
                   identity,
                   legacyBackend,
                   freshness,
                   ExternalQueryManagerOptions.Default))
        {
            var status = manager.ExecuteAsync(StatusRequest(identity)).GetAwaiter().GetResult();
            Require(status.GetProperty("available").GetBoolean() &&
                status.GetProperty("generation").GetString() == legacy.Active.Generation &&
                status.GetProperty("asset_count").GetInt64() == 1,
                "The external Query Manager did not expose a valid v4 generation.");
        }

        var v5Root = Path.Combine(ScenarioRoot(paths, "v5-manager-query"), "publication");
        var v5Publisher = new Aggregator.ImmutableGenerationPublisher(paths.RunRoot, v5Root);
        var v5Candidate = CreateCandidate(paths, "v5-manager-candidate", new[]
        {
            Identity(12, Aggregator.SourceEvidenceKinds.ContentSha256V1, 'b', 67)
        });
        var v5 = v5Publisher.Publish(v5Candidate, Guid.NewGuid().ToString("D"));
        var v5Backend = new PublishedExternalGenerationQueryBackend(
            identity,
            paths.RunRoot,
            v5Root);
        using (var manager = new ExternalProjectQueryManager(
                   identity,
                   v5Backend,
                   freshness,
                   ExternalQueryManagerOptions.Default))
        {
            var status = manager.ExecuteAsync(StatusRequest(identity)).GetAwaiter().GetResult();
            Require(status.GetProperty("available").GetBoolean() &&
                status.GetProperty("generation").GetString() == v5.Generation &&
                status.GetProperty("asset_count").GetInt64() == 1,
                "The descriptor repair regressed the external v5 Query Manager path.");
        }

        var observed = v5Backend.Observe().Active ??
            throw new InvalidOperationException("The v5 descriptor mismatch fixture is missing.");
        RequireThrows(
            () => v5Backend.Open(
                observed with { LogicalContentSha256 = Hash('f') },
                CancellationToken.None),
            "The backend accepted a descriptor that changed during validation.");
    }

    private static ExternalQueryWireRequest StatusRequest(ExternalQueryWireIdentity identity)
    {
        return ExternalQueryWireProtocol.CreateRequest(
            identity,
            ExternalQueryOperations.Status,
            requireFresh: false,
            ExternalQueryWireProtocol.SerializeToElement(Array.Empty<object>()));
    }

    private static void LegacyIncrementalRequiresFullRebuild(ProjectServicePaths paths)
    {
        var fixture = CreateLegacyPublication(paths, "v4-incremental");
        var pointerHash = HashFile(fixture.Active.ActivePointerPath);
        var databaseHash = HashFile(fixture.Active.DatabasePath);
        var manifestHash = HashFile(fixture.Active.ManifestPath);

        var workerError = RequireThrows<IndexWorkerContractException>(() =>
            IndexWorkerSourceEvidence.RequireCompatibleBaseline(
                fixture.Active,
                ManifestReconcileMode.Targeted));
        Require(workerError.Code == IndexWorkerSourceEvidence.FullRebuildRequired,
            "The Worker did not return the stable v4 incremental rejection code.");

        var candidatePath = Path.Combine(ScenarioRoot(paths, "v4-rejected-candidate"), "candidate.sqlite");
        var aggregatorError = RequireThrows<Aggregator.AggregatorContractException>(() =>
        {
            using var database = new Aggregator.AggregatorDatabase(
                candidatePath,
                new Aggregator.BaselineGenerationInput(
                    fixture.Active.DatabasePath,
                    fixture.Active.LogicalContentSha256));
        });
        Require(aggregatorError.Code == IndexWorkerSourceEvidence.FullRebuildRequired &&
            HashFile(fixture.Active.ActivePointerPath) == pointerHash &&
            HashFile(fixture.Active.DatabasePath) == databaseHash &&
            HashFile(fixture.Active.ManifestPath) == manifestHash &&
            fixture.Publisher.ReadActiveForQuery()?.Generation == fixture.Active.Generation,
            "A rejected v4 incremental baseline changed the immutable active generation.");
    }

    private static void V4ToV5SwitchIsAtomic(ProjectServicePaths paths)
    {
        var fixture = CreateLegacyPublication(paths, "v4-switch");
        using var pinned = OpenReadOnly(fixture.Active.DatabasePath);
        var oldPointerHash = HashFile(fixture.Active.ActivePointerPath);
        var candidate = CreateCandidate(paths, "v5-replacement", new[]
        {
            Identity(10, Aggregator.SourceEvidenceKinds.ContentSha256V1, 'b', 53)
        });

        var failedPublisher = new Aggregator.ImmutableGenerationPublisher(
            paths.RunRoot,
            fixture.PublicationRoot,
            new ThrowAt(Aggregator.PublicationFailurePoint.BeforeGenerationCommit));
        RequireThrows(
            () => failedPublisher.Publish(candidate, Guid.NewGuid().ToString("D")),
            "Injected publication failure unexpectedly switched the active generation.");
        Require(HashFile(fixture.Active.ActivePointerPath) == oldPointerHash,
            "A pre-switch publication failure changed the v4 active pointer.");

        using var cancellation = new CancellationTokenSource();
        var cancelledPublisher = new Aggregator.ImmutableGenerationPublisher(
            paths.RunRoot,
            fixture.PublicationRoot,
            new CancelAt(Aggregator.PublicationFailurePoint.AfterCandidateCopy, cancellation));
        RequireThrows(
            () => cancelledPublisher.Publish(
                candidate,
                Guid.NewGuid().ToString("D"),
                cancellation.Token),
            "Injected publication cancellation unexpectedly switched the active generation.");
        Require(HashFile(fixture.Active.ActivePointerPath) == oldPointerHash,
            "A pre-switch cancellation changed the v4 active pointer.");

        var nextGeneration = Guid.NewGuid().ToString("D");
        var published = fixture.Publisher.Publish(candidate, nextGeneration);
        Require(fixture.Publisher.ReadActive()?.Generation == nextGeneration &&
            published.StagingSchema == Aggregator.AggregatorDatabase.SchemaIdentity &&
            ScalarLong(pinned, "SELECT count(*) FROM assets;") == 1 &&
            HashFile(fixture.Active.DatabasePath) == fixture.DatabaseSha256,
            "The v4-to-v5 switch was not atomic or disrupted a pinned v4 reader.");
    }

    private static void V5IncrementalBaselineIsAllowed(ProjectServicePaths paths)
    {
        var publicationRoot = Path.Combine(ScenarioRoot(paths, "v5-incremental"), "publication");
        var publisher = new Aggregator.ImmutableGenerationPublisher(paths.RunRoot, publicationRoot);
        var first = CreateCandidate(paths, "v5-incremental-first", new[]
        {
            Identity(11, Aggregator.SourceEvidenceKinds.ContentSha256V1, 'b', 61)
        });
        var firstActive = publisher.Publish(first, Guid.NewGuid().ToString("D"));
        IndexWorkerSourceEvidence.RequireCompatibleBaseline(
            firstActive,
            ManifestReconcileMode.Targeted);
        var second = CreateCandidate(
            paths,
            "v5-incremental-second",
            new[] { Identity(11, Aggregator.SourceEvidenceKinds.ContentSha256V1, 'b', 61) },
            new Aggregator.BaselineGenerationInput(
                firstActive.DatabasePath,
                firstActive.LogicalContentSha256));
        var secondActive = publisher.Publish(second, Guid.NewGuid().ToString("D"));
        Require(second.Database.BaselineAssetCount == 1 &&
            secondActive.StagingSchema == Aggregator.AggregatorDatabase.SchemaIdentity &&
            publisher.ReadActive()?.Generation == secondActive.Generation,
            "A v5-to-v5 incremental baseline did not validate and publish.");
    }

    private static Aggregator.AggregatorRunResult CreateCandidate(
        ProjectServicePaths paths,
        string scenario,
        IReadOnlyList<Aggregator.AssetIdentityInput> identities,
        Aggregator.BaselineGenerationInput? baseline = null)
    {
        var databasePath = Path.Combine(ScenarioRoot(paths, scenario), "candidate.sqlite");
        Aggregator.StagingDatabaseSnapshot snapshot;
        using (var database = new Aggregator.AggregatorDatabase(databasePath, baseline))
        {
            foreach (var identity in identities)
            {
                database.AcceptIdentity(identity);
            }

            snapshot = database.ValidateAndSnapshot();
        }

        return new Aggregator.AggregatorRunResult(databasePath, snapshot, null!);
    }

    private static Aggregator.AssetIdentityInput Identity(
        int index,
        string evidenceKind,
        char evidenceDigest,
        long sourceLength)
    {
        var evidence = Hash(evidenceDigest);
        var sourceDigest = evidenceKind == Aggregator.SourceEvidenceKinds.ContentSha256V1
            ? Hash('b')
            : evidence;
        return new Aggregator.AssetIdentityInput(
            GuidFor(index),
            $"Assets/{index}.asset",
            "asset",
            Aggregator.AssetNodeKind.IdentityOnly,
            Aggregator.OutgoingCoverageKind.IdentityOnly,
            Hash('a'),
            sourceDigest,
            evidenceKind,
            evidenceKind == Aggregator.SourceEvidenceKinds.ContentSha256V1
                ? sourceDigest
                : evidence,
            sourceLength);
    }

    private static LegacyPublication CreateLegacyPublication(
        ProjectServicePaths paths,
        string scenario)
    {
        var root = ScenarioRoot(paths, scenario);
        var sourceDatabase = Path.Combine(root, "legacy.sqlite");
        CreateLegacyV4Database(sourceDatabase);
        var inspected = Aggregator.AggregatorDatabase.Inspect(sourceDatabase);
        var publicationRoot = Path.Combine(root, "publication");
        var generation = Guid.NewGuid().ToString("D");
        var generationRoot = Path.Combine(publicationRoot, "generations", generation);
        Directory.CreateDirectory(generationRoot);
        File.WriteAllText(
            Path.Combine(generationRoot, ".unity-resdb-publication-v1"),
            "unity-resdb-external-generation-v1\n",
            Encoding.ASCII);
        var databasePath = Path.Combine(generationRoot, "resdb.sqlite");
        File.Copy(sourceDatabase, databasePath);
        var databaseSha256 = HashFile(databasePath);
        var manifest = new Aggregator.GenerationControlDocument(
            Aggregator.GenerationControlDocument.ManifestSchema,
            generation,
            Aggregator.GenerationControlDocument.ExpectedDatabaseFile,
            Aggregator.AggregatorDatabase.LegacySchemaIdentity,
            Aggregator.AggregatorDatabase.FactSchema,
            Aggregator.AggregatorDatabase.CoverageSchema,
            inspected.CandidateStatus,
            inspected.LogicalContentSha256,
            databaseSha256,
            new FileInfo(databasePath).Length);
        File.WriteAllBytes(Path.Combine(generationRoot, "generation.json"), manifest.ToCanonicalBytes());
        Directory.CreateDirectory(publicationRoot);
        File.WriteAllBytes(
            Path.Combine(publicationRoot, "active-generation.json"),
            manifest.WithSchema(Aggregator.GenerationControlDocument.ActiveSchema).ToCanonicalBytes());
        var publisher = new Aggregator.ImmutableGenerationPublisher(paths.RunRoot, publicationRoot);
        var active = publisher.ReadActive() ??
            throw new InvalidOperationException("The generated v4 active generation was invalid.");
        return new LegacyPublication(publicationRoot, publisher, active, databaseSha256);
    }

    private static void CreateLegacyV4Database(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        Aggregator.SqliteRuntime.Initialize();
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        }.ToString());
        connection.Open();
        Execute(connection, """
            PRAGMA application_id = 0x52534442;
            PRAGMA user_version = 4;
            CREATE TABLE staging_metadata (
              singleton INTEGER PRIMARY KEY, schema_identity TEXT, fact_schema TEXT,
              coverage_schema TEXT, state TEXT, candidate_status TEXT,
              baseline_logical_sha256 TEXT, baseline_asset_count INTEGER,
              removed_baseline_asset_count INTEGER);
            INSERT INTO staging_metadata VALUES (
              1, 'external-fact-staging-v4', 'normalized-reference-v2',
              'external-source-coverage-v1', 'validated', 'valid_complete', NULL, 0, 0);
            CREATE TABLE assets (
              guid TEXT PRIMARY KEY, source_path TEXT, resource_class TEXT, node_kind TEXT,
              outgoing_coverage TEXT, meta_sha256 TEXT, source_sha256 TEXT,
              fact_meta_sha256 TEXT, fact_source_sha256 TEXT, validity TEXT,
              completeness TEXT, freshness TEXT, last_failure_code TEXT);
            INSERT INTO assets VALUES (
              '11111111111111111111111111111111', 'Assets/legacy.asset', 'asset',
              'identity_only', 'identity_only',
              'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa',
              'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb',
              'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa',
              'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb',
              'valid', 'complete', 'candidate', NULL);
            CREATE TABLE target_catalog (guid TEXT PRIMARY KEY, target_state TEXT);
            CREATE TABLE file_attempts (
              attempt_id TEXT PRIMARY KEY, source_guid TEXT, source_path TEXT,
              attempt_class TEXT, provider TEXT, registry_version TEXT, state TEXT,
              provisional_batch_count INTEGER, provisional_fact_count INTEGER,
              provisional_serialized_fact_bytes INTEGER, committed_fact_count INTEGER,
              failure_code TEXT, failure_message TEXT, elapsed_milliseconds INTEGER,
              source_bytes_read INTEGER, diagnostic_count INTEGER);
            CREATE TABLE provisional_reference_facts (
              attempt_id TEXT, batch_sequence INTEGER, fact_ordinal INTEGER,
              source_guid TEXT, target_guid TEXT, relation TEXT, target_state TEXT,
              source_path TEXT, provider TEXT, document_index INTEGER,
              document_class_id INTEGER, document_anchor INTEGER,
              document_stripped INTEGER, field_path TEXT, source_line INTEGER,
              source_column INTEGER, target_file_id INTEGER, serialized_type INTEGER,
              meta_first_type TEXT, meta_first_assembly TEXT, meta_first_name TEXT);
            CREATE TABLE reference_evidence (
              evidence_id INTEGER PRIMARY KEY, source_guid TEXT, target_guid TEXT,
              relation TEXT, target_state TEXT, source_path TEXT, provider TEXT,
              document_index INTEGER, document_class_id INTEGER, document_anchor INTEGER,
              document_stripped INTEGER, field_path TEXT, source_line INTEGER,
              source_column INTEGER, target_file_id INTEGER, serialized_type INTEGER,
              meta_first_type TEXT, meta_first_assembly TEXT, meta_first_name TEXT);
            CREATE TABLE reference_edges (
              source_guid TEXT, target_guid TEXT, relation TEXT,
              PRIMARY KEY (source_guid, target_guid, relation));
            """);
    }

    private static void CreateMissingEvidenceDatabase(string path)
    {
        CreateLegacyV4Database(path);
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWrite,
            Pooling = false
        }.ToString());
        connection.Open();
        Execute(connection, """
            PRAGMA user_version = 5;
            UPDATE staging_metadata SET schema_identity = 'external-fact-staging-v5';
            """);
    }

    private static HashSet<string> ReadColumnNames(SqliteConnection connection, string table)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info(" + table + ");";
        using var reader = command.ExecuteReader();
        var result = new HashSet<string>(StringComparer.Ordinal);
        while (reader.Read())
        {
            result.Add(reader.GetString(1));
        }

        return result;
    }

    private static string ScenarioRoot(ProjectServicePaths paths, string scenario)
    {
        var root = Path.Combine(paths.RunRoot, "source-evidence-schema", scenario);
        paths.AssertOwned(root);
        Directory.CreateDirectory(root);
        return root;
    }

    private static SqliteConnection OpenReadOnly(string path)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ToString());
        connection.Open();
        return connection;
    }

    private static void Execute(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static long ScalarLong(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static string Hash(char value) => new(value, 64);

    private static string GuidFor(int value) => value.ToString("x32");

    private static long ToMicroseconds(Stopwatch stopwatch) => checked((long)Math.Round(
        stopwatch.ElapsedTicks * 1_000_000d / Stopwatch.Frequency,
        MidpointRounding.AwayFromZero));

    private static void RequireCode(Action action, string code)
    {
        var exception = RequireThrows<Aggregator.AggregatorContractException>(action);
        Require(exception.Code == code, "Source Evidence failed with an unexpected code.");
    }

    private static T RequireThrows<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T exception)
        {
            return exception;
        }

        throw new InvalidOperationException("The expected exception was not thrown: " + typeof(T).Name);
    }

    private static void RequireThrows(Action action, string message)
    {
        try
        {
            action();
        }
        catch
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed record LegacyPublication(
        string PublicationRoot,
        Aggregator.ImmutableGenerationPublisher Publisher,
        Aggregator.PublishedGeneration Active,
        string DatabaseSha256);

    private sealed class ThrowAt : Aggregator.IPublicationFailureInjector
    {
        private readonly Aggregator.PublicationFailurePoint target;

        public ThrowAt(Aggregator.PublicationFailurePoint target) => this.target = target;

        public void Hit(Aggregator.PublicationFailurePoint point)
        {
            if (point == target)
            {
                throw new Aggregator.InjectedPublicationException(point);
            }
        }
    }

    private sealed class CancelAt : Aggregator.IPublicationFailureInjector
    {
        private readonly Aggregator.PublicationFailurePoint target;
        private readonly CancellationTokenSource cancellation;

        public CancelAt(
            Aggregator.PublicationFailurePoint target,
            CancellationTokenSource cancellation)
        {
            this.target = target;
            this.cancellation = cancellation;
        }

        public void Hit(Aggregator.PublicationFailurePoint point)
        {
            if (point == target)
            {
                cancellation.Cancel();
            }
        }
    }
}
