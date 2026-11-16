using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Aggregator = Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

internal static class ExternalQueryErrorCodes
{
    public const string InvalidArguments = "invalid_arguments";
    public const string InvalidCursor = "invalid_cursor";
    public const string FreshnessRequired = "freshness_required";
    public const string AssetNotFound = "asset_not_found";
    public const string QueryUnavailable = "query_unavailable";
    public const string ServerBusy = "server_busy";
    public const string QueryBudgetExceeded = "query_budget_exceeded";
    public const string QueryFailed = "query_failed";
}

internal sealed class ExternalQueryException : Exception
{
    public ExternalQueryException(string code, string publicMessage, Exception? inner = null)
        : base(publicMessage, inner)
    {
        Code = code;
        PublicMessage = publicMessage;
    }

    public string Code { get; }

    public string PublicMessage { get; }
}

internal sealed record ExternalQueryFreshness(
    string Value,
    IReadOnlyList<string> Reasons,
    string? UnityUpdateState = null,
    long? UnityObservedWatermark = null,
    long? UnityAppliedWatermark = null)
{
    private static readonly string[] KnownValues =
    {
        "service_offline",
        "service_building",
        "service_reconciling",
        "pending_changes",
        "active_degraded",
        "unity_updates_unavailable"
    };

    public bool IsFresh => Value == "fresh" &&
        UnityUpdateState is null or ImportQueueUpdateStateV2.CaughtUp;

    public ExternalQueryFreshness Validate()
    {
        if (Value is not ("fresh" or "building" or "lagging" or "offline_snapshot") ||
            IsFresh != (Reasons.Count == 0) ||
            Reasons.Count > KnownValues.Length ||
            Reasons.Distinct(StringComparer.Ordinal).Count() != Reasons.Count ||
            Reasons.Any(reason => !KnownValues.Contains(reason, StringComparer.Ordinal)) ||
            !ValidateUnityUpdateState())
        {
            throw new InvalidDataException("External query freshness is invalid.");
        }

        return this;
    }

    public static ExternalQueryFreshness Fresh() => new("fresh", Array.Empty<string>());

    public static ExternalQueryFreshness Offline() =>
        new("offline_snapshot", new[] { "service_offline" });

    public static ExternalQueryFreshness ForV2(ImportQueueUpdateStateV2 state)
    {
        state = (state ?? throw new ArgumentNullException(nameof(state))).Validate();
        return state.Value switch
        {
            ImportQueueUpdateStateV2.CaughtUp => new ExternalQueryFreshness(
                "fresh",
                Array.Empty<string>(),
                state.Value,
                state.ObservedWatermark,
                state.AppliedWatermark),
            ImportQueueUpdateStateV2.Pending => new ExternalQueryFreshness(
                "lagging",
                new[] { "pending_changes" },
                state.Value,
                state.ObservedWatermark,
                state.AppliedWatermark),
            _ => new ExternalQueryFreshness(
                "lagging",
                new[] { "unity_updates_unavailable" },
                state.Value,
                state.ObservedWatermark,
                state.AppliedWatermark)
        };
    }

    private bool ValidateUnityUpdateState()
    {
        if (UnityUpdateState == null)
            return UnityObservedWatermark == null && UnityAppliedWatermark == null;
        try
        {
            _ = new ImportQueueUpdateStateV2(
                UnityUpdateState,
                UnityObservedWatermark,
                UnityAppliedWatermark).Validate();
            return UnityUpdateState == ImportQueueUpdateStateV2.CaughtUp || Value != "fresh";
        }
        catch (ProjectServiceContractException)
        {
            return false;
        }
    }
}

internal interface IExternalQueryFreshnessSource
{
    ExternalQueryFreshness Observe();
}

internal sealed class FixedExternalQueryFreshnessSource : IExternalQueryFreshnessSource
{
    private ExternalQueryFreshness value;

    public FixedExternalQueryFreshnessSource(ExternalQueryFreshness value)
    {
        this.value = (value ?? throw new ArgumentNullException(nameof(value))).Validate();
    }

    public ExternalQueryFreshness Observe() => Volatile.Read(ref value).Validate();

    public void Set(ExternalQueryFreshness next)
    {
        Volatile.Write(
            ref value,
            (next ?? throw new ArgumentNullException(nameof(next))).Validate());
    }
}

internal sealed record ExternalQueryRevision(
    string Generation,
    string CandidateStatus,
    string LogicalContentSha256,
    string DatabaseSha256,
    long DatabaseBytes);

internal sealed record ExternalQueryContext(
    int QuerySchemaVersion,
    string ProjectId,
    string InstanceId,
    string ConfigHash,
    string Generation,
    string CandidateStatus,
    bool AnalysisComplete,
    long AssetCount,
    long EvidenceCount,
    long EdgeCount,
    string CoveragePolicyIdentity = Aggregator.AggregatorDatabase.CoverageSchema,
    long DeferredAssetCount = 0,
    int ConflictedMetaSkippedCount = 0,
    int MetaProjectionOverflowSkippedCount = 0,
    IReadOnlyList<string>? ConflictedMetaPaths = null,
    bool ConflictedMetaPathsTruncated = false,
    IReadOnlyList<string>? MetaProjectionOverflowPaths = null,
    bool MetaProjectionOverflowPathsTruncated = false)
{
    public IReadOnlyList<string> PolicyExclusionReasons => new[]
    {
        ConflictedMetaSkippedCount > 0 ? SourceEpochWorkerFastHandoff.ConflictedMetaReason : null,
        MetaProjectionOverflowSkippedCount > 0 ? "meta_projection_overflow" : null
    }.Where(value => value != null).Select(value => value!).OrderBy(value => value, StringComparer.Ordinal).ToArray();

    public IReadOnlyList<string> IncompleteReasons => PolicyExclusionReasons
        .Concat(DeferredAssetCount > 0 ? new[] { SourceEpochWorkerFastHandoff.DeferredLargeYamlReason } : Array.Empty<string>())
        .OrderBy(value => value, StringComparer.Ordinal).ToArray();
}

internal sealed record ExternalQueryAsset(
    string Guid,
    string Path,
    string ResourceClass,
    string NodeKind,
    string OutgoingCoverage,
    string Validity,
    string Completeness,
    string Freshness,
    string? LastFailureCode);

internal sealed record ExternalQueryGraphItem(
    string Guid,
    ExternalQueryAsset? Asset,
    int Depth,
    string TargetState,
    IReadOnlyList<string> RelationTypes);

internal sealed record ExternalQueryPage<T>(
    IReadOnlyList<T> Items,
    string? NextCursor);

internal sealed class ExternalGenerationQuerySession : IDisposable
{
    private const string OrdinalCollation = "RESDB_ORDINAL_V1";
    private const int DefaultPageSize = 50;
    private const int MaximumPageSize = 200;
    private const int MaximumDepth = 32;

    private readonly object sync = new();
    private readonly SqliteConnection connection;
    private bool disposed;

    private ExternalGenerationQuerySession(
        SqliteConnection connection,
        ExternalQueryContext context,
        ExternalQueryRevision revision)
    {
        this.connection = connection;
        Context = context;
        Revision = revision;
    }

    public ExternalQueryContext Context { get; }

    public ExternalQueryRevision Revision { get; }

    public static ExternalGenerationQuerySession Open(
        ExternalQueryWireIdentity identity,
        Aggregator.PublishedGeneration generation,
        CancellationToken cancellationToken)
    {
        identity = (identity ?? throw new ArgumentNullException(nameof(identity))).Validate();
        ArgumentNullException.ThrowIfNull(generation);
        cancellationToken.ThrowIfCancellationRequested();
#if RESDB_PROVIDER_VALIDATION_HARNESS
        // TASK-186 Base snapshots use their dedicated query surface. This
        // legacy entry point must reject them before opening the database.
        if (string.Equals(generation.CoverageSchema,
                "task186-resource-scope-dev-v1", StringComparison.Ordinal) ||
            string.Equals(generation.StagingSchema,
                "task186-resource-base-dev-v1", StringComparison.Ordinal) ||
            string.Equals(generation.CoverageSchema,
                "task186-resource-scope-dev-v2", StringComparison.Ordinal) ||
            string.Equals(generation.StagingSchema,
                "task186-resource-base-dev-v2", StringComparison.Ordinal))
        {
            throw new InvalidDataException("legacy_query_entry_retired_for_task186_base");
        }
#endif
        Aggregator.SqliteRuntime.Initialize();
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = generation.DatabasePath,
            Mode = SqliteOpenMode.ReadOnly,
            Cache = SqliteCacheMode.Private,
            Pooling = false,
            DefaultTimeout = 0
        }.ToString());
        try
        {
            connection.Open();
            connection.CreateCollation(
                OrdinalCollation,
                static (left, right) => string.CompareOrdinal(left, right));
            connection.CreateFunction<string, string, long>(
                "resdb_contains_v1",
                static (value, query) =>
                    value?.IndexOf(query ?? string.Empty, StringComparison.OrdinalIgnoreCase) >= 0
                        ? 1L
                        : 0L,
                isDeterministic: true);
            using (var pragmas = connection.CreateCommand())
            {
                pragmas.CommandText = """
                    PRAGMA query_only = ON;
                    PRAGMA foreign_keys = ON;
                    PRAGMA temp_store = FILE;
                    PRAGMA cache_size = -8192;
                    PRAGMA mmap_size = 0;
                    PRAGMA busy_timeout = 0;
                    """;
                pragmas.ExecuteNonQuery();
            }

            using var metadata = connection.CreateCommand();
            metadata.CommandTimeout = 10;
            metadata.CommandText = """
                SELECT candidate_status, coverage_schema,
                       (SELECT count(*) FROM assets),
                       (SELECT count(*) FROM reference_evidence),
                       (SELECT count(*) FROM reference_edges),
                       (SELECT count(*) FROM assets
                        WHERE completeness = 'unknown' AND
                          last_failure_code = 'large_yaml_policy_disabled')
                FROM staging_metadata
                WHERE singleton = 1 AND state = 'validated';
                """;
            using var registration = RegisterCancellation(metadata, cancellationToken);
            using var reader = metadata.ExecuteReader();
            if (!reader.Read())
            {
                throw new InvalidDataException("External query generation metadata is missing.");
            }

            var candidateStatus = reader.GetString(0);
            var coverageSchema = reader.GetString(1);
            var assetCount = reader.GetInt64(2);
            var evidenceCount = reader.GetInt64(3);
            var edgeCount = reader.GetInt64(4);
            var deferredCount = reader.GetInt64(5);
            if (reader.Read() || candidateStatus != generation.CandidateStatus ||
                coverageSchema != generation.CoverageSchema ||
                assetCount < 0 || evidenceCount < 0 || edgeCount < 0 || deferredCount < 0)
            {
                throw new InvalidDataException("External query generation metadata is invalid.");
            }
            reader.Close();
            var conflictCount = 0;
            var overflowCount = 0;
            IReadOnlyList<string> conflictPaths = Array.Empty<string>();
            IReadOnlyList<string> overflowPaths = Array.Empty<string>();
            var conflictTruncated = false;
            var overflowTruncated = false;
            if (coverageSchema == Aggregator.AggregatorDatabase.MetaCoverageSchema)
            {
                using var coverage = connection.CreateCommand();
                coverage.CommandText = """
                    SELECT conflicted_meta_skipped_count
                    FROM meta_coverage_summary WHERE singleton = 1;
                    """;
                conflictCount = checked(Convert.ToInt32(coverage.ExecuteScalar(),
                    CultureInfo.InvariantCulture));
                coverage.CommandText = "SELECT skipped_count FROM meta_projection_overflow_summary WHERE singleton = 1;";
                overflowCount = checked(Convert.ToInt32(coverage.ExecuteScalar(), CultureInfo.InvariantCulture));
                if (conflictCount < 0 || overflowCount < 0)
                {
                    throw new InvalidDataException("External query meta coverage is invalid.");
                }
                (conflictPaths, conflictTruncated) = ReadExclusionSummary(connection,
                    "meta_coverage_summary", "conflicted_meta_paths", conflictCount,
                    generation.ConflictedMetaSkippedCount, generation.ConflictedMetaPaths,
                    generation.ConflictedMetaPathsTruncated, cancellationToken);
                (overflowPaths, overflowTruncated) = ReadExclusionSummary(connection,
                    "meta_projection_overflow_summary", "meta_projection_overflow_paths", overflowCount,
                    generation.MetaProjectionOverflowSkippedCount, generation.MetaProjectionOverflowPaths,
                    generation.MetaProjectionOverflowPathsTruncated, cancellationToken);
            }

            return new ExternalGenerationQuerySession(
                connection,
                new ExternalQueryContext(
                    coverageSchema switch
                    {
                        Aggregator.AggregatorDatabase.MetaCoverageSchema => 3,
                        Aggregator.AggregatorDatabase.ScopedCoverageSchema => 2,
                        _ => 1
                    },
                    identity.ProjectId,
                    identity.InstanceId,
                    identity.ConfigHash,
                    generation.Generation,
                    generation.CandidateStatus,
                    generation.CandidateStatus == "valid_complete" &&
                        (coverageSchema == Aggregator.AggregatorDatabase.CoverageSchema ||
                         deferredCount == 0 && conflictCount == 0 && overflowCount == 0),
                    assetCount,
                    evidenceCount,
                    edgeCount,
                    coverageSchema,
                    deferredCount,
                    conflictCount,
                    overflowCount,
                    conflictPaths,
                    conflictTruncated,
                    overflowPaths,
                    overflowTruncated),
                new ExternalQueryRevision(
                    generation.Generation,
                    generation.CandidateStatus,
                    generation.LogicalContentSha256,
                    generation.DatabaseSha256,
                    generation.DatabaseBytes));
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static (IReadOnlyList<string> Paths, bool Truncated) ReadExclusionSummary(
        SqliteConnection connection, string summaryTable, string pathsTable, int count,
        int expectedCount, IReadOnlyList<string>? expectedPaths, bool expectedTruncated,
        CancellationToken cancellationToken)
    {
        using var command = connection.CreateCommand();
        command.CommandTimeout = 10;
        using var registration = RegisterCancellation(command, cancellationToken);
        // Table identifiers are internal constants, never request input.
        command.CommandText = $"SELECT paths_truncated, (SELECT count(*) FROM {pathsTable}) FROM {summaryTable} WHERE singleton = 1;";
        using var reader = command.ExecuteReader();
        if (!reader.Read() || reader.GetInt64(1) != count)
            throw new InvalidDataException("External query exclusion summary is missing or inconsistent.");
        var truncated = reader.GetInt64(0) == 1;
        if (reader.GetInt64(0) is not (0 or 1) || reader.Read())
            throw new InvalidDataException("External query exclusion truncation is invalid.");
        reader.Close();
        command.CommandText = $"SELECT source_path FROM {pathsTable} ORDER BY source_path COLLATE RESDB_ORDINAL_V1 LIMIT 32;";
        using var pathsReader = command.ExecuteReader();
        var paths = new List<string>(32);
        while (pathsReader.Read()) paths.Add(pathsReader.GetString(0));
        if (paths.Count != Math.Min(count, 32) || truncated != (count > paths.Count) ||
            expectedCount != count || expectedTruncated != truncated || expectedPaths == null ||
            !paths.SequenceEqual(expectedPaths, StringComparer.Ordinal))
            throw new InvalidDataException("External query exclusion evidence does not match its generation.");
        return (paths.ToArray(), truncated);
    }

    public ExternalQueryPage<ExternalQueryAsset> Search(
        string query,
        int limit = DefaultPageSize,
        string? cursor = null,
        CancellationToken cancellationToken = default)
    {
        query = NormalizeSearch(query);
        ValidatePage(limit);
        var requestHash = ExternalQueryCursor.HashRequest(new
        {
            operation = ExternalQueryOperations.Search,
            query
        });
        var offset = ExternalQueryCursor.ReadOffset(
            cursor,
            Context,
            ExternalQueryOperations.Search,
            requestHash);
        lock (sync)
        {
            RequireNotDisposed();
            using var command = connection.CreateCommand();
            Prepare(command);
            command.CommandText = """
                SELECT guid, source_path, resource_class, node_kind, outgoing_coverage,
                       validity, completeness, freshness, last_failure_code
                FROM assets
                WHERE resdb_contains_v1(source_path, $query) = 1
                ORDER BY source_path COLLATE RESDB_ORDINAL_V1, guid
                LIMIT $fetch OFFSET $offset;
                """;
            command.Parameters.AddWithValue("$query", query);
            command.Parameters.AddWithValue("$fetch", checked(limit + 1));
            command.Parameters.AddWithValue("$offset", offset);
            var rows = ReadAssets(command, cancellationToken);
            return Page(
                rows,
                limit,
                offset,
                ExternalQueryOperations.Search,
                requestHash);
        }
    }

    public IReadOnlyList<ExternalQueryAsset?> GetMany(
        IReadOnlyList<string> guids,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(guids);
        if (guids.Count is < 1 or > 128)
        {
            throw InvalidArguments();
        }

        var normalized = guids.Select(RequireGuid).ToArray();
        if (normalized.Distinct(StringComparer.Ordinal).Count() != normalized.Length)
        {
            throw InvalidArguments();
        }

        lock (sync)
        {
            RequireNotDisposed();
            using var command = connection.CreateCommand();
            Prepare(command);
            var values = new StringBuilder();
            for (var index = 0; index < normalized.Length; index++)
            {
                if (index > 0)
                {
                    values.Append(',');
                }

                var parameter = "$guid" + index.ToString(CultureInfo.InvariantCulture);
                values.Append('(').Append(index).Append(',').Append(parameter).Append(')');
                command.Parameters.AddWithValue(parameter, normalized[index]);
            }

            command.CommandText = """
                WITH requested(request_ordinal, requested_guid) AS (VALUES
                """ + values + """
                )
                SELECT requested.request_ordinal,
                       assets.guid, assets.source_path, assets.resource_class,
                       assets.node_kind, assets.outgoing_coverage, assets.validity,
                       assets.completeness, assets.freshness, assets.last_failure_code
                FROM requested
                LEFT JOIN assets ON assets.guid = requested.requested_guid
                ORDER BY requested.request_ordinal;
                """;
            var result = new ExternalQueryAsset?[normalized.Length];
            using var registration = RegisterCancellation(command, cancellationToken);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var ordinal = reader.GetInt32(0);
                result[ordinal] = reader.IsDBNull(1) ? null : ReadAsset(reader, 1);
            }

            return result;
        }
    }

    public ExternalQueryPage<ExternalQueryGraphItem> Dependencies(
        string guid,
        int maxDepth = 1,
        int limit = DefaultPageSize,
        string? cursor = null,
        CancellationToken cancellationToken = default)
    {
        return Traverse(
            ExternalQueryOperations.Dependencies,
            guid,
            maxDepth,
            limit,
            cursor,
            cancellationToken);
    }

    public ExternalQueryPage<ExternalQueryGraphItem> References(
        string guid,
        int maxDepth = 1,
        int limit = DefaultPageSize,
        string? cursor = null,
        CancellationToken cancellationToken = default)
    {
        return Traverse(
            ExternalQueryOperations.References,
            guid,
            maxDepth,
            limit,
            cursor,
            cancellationToken);
    }

    public bool IsGraphAnalysisComplete(string operation, string guid, int maxDepth)
    {
        if (Context.QuerySchemaVersion == 1)
        {
            return Context.AnalysisComplete;
        }

        if (operation == ExternalQueryOperations.References)
        {
            return Context.DeferredAssetCount == 0 &&
                Context.PolicyExclusionReasons.Count == 0;
        }

        return DependencyIncompleteReasons(guid, maxDepth).Count == 0;
    }

    private IReadOnlyList<string> DependencyIncompleteReasons(string guid, int maxDepth)
    {
        guid = RequireGuid(guid);
        ValidateDepth(maxDepth);
        lock (sync)
        {
            RequireNotDisposed();
            using var command = connection.CreateCommand();
            Prepare(command);
            command.CommandText = """
                WITH RECURSIVE reachable(guid, depth) AS (
                  SELECT $guid, 0
                  UNION
                  SELECT edges.target_guid, reachable.depth + 1
                  FROM reachable
                  JOIN reference_edges edges ON edges.source_guid = reachable.guid
                  WHERE reachable.depth < $max_depth - 1
                )
                SELECT
                  coalesce(max(assets.completeness = 'unknown' AND
                    assets.last_failure_code = 'large_yaml_policy_disabled'), 0),
                  coalesce(max(assets.guid IS NULL AND
                    reachable.guid NOT IN ($builtin0, $builtin1, $builtin2) AND
                    (target_catalog.target_state IS NULL OR
                     target_catalog.target_state = 'missing_target')), 0)
                FROM reachable
                LEFT JOIN assets ON assets.guid = reachable.guid
                LEFT JOIN target_catalog ON target_catalog.guid = reachable.guid;
                """;
            command.Parameters.AddWithValue("$guid", guid);
            command.Parameters.AddWithValue("$max_depth", maxDepth);
            for (var index = 0; index < Aggregator.AggregatorValue.BuiltInGuids.Count; index++)
                command.Parameters.AddWithValue("$builtin" + index.ToString(CultureInfo.InvariantCulture),
                    Aggregator.AggregatorValue.BuiltInGuids[index]);
            using var reader = command.ExecuteReader();
            if (!reader.Read()) throw new InvalidDataException("Dependency coverage observation is missing.");
            var reasons = new List<string>(3);
            if (reader.GetInt64(0) != 0) reasons.Add(SourceEpochWorkerFastHandoff.DeferredLargeYamlReason);
            // Excluded paths have no retained GUID. A missing intermediate cannot be
            // distinguished from an excluded node; only required outgoing coverage
            // is affected, so a terminal edge at maxDepth remains independently provable.
            if (reader.GetInt64(1) != 0) reasons.AddRange(Context.PolicyExclusionReasons);
            return reasons.OrderBy(value => value, StringComparer.Ordinal).ToArray();
        }
    }

    public IReadOnlyList<string> GraphIncompleteReasons(
        string operation,
        string guid,
        int maxDepth)
    {
        if (Context.QuerySchemaVersion != 1 && operation == ExternalQueryOperations.Dependencies)
            return DependencyIncompleteReasons(guid, maxDepth);
        var reasons = new List<string>(2);
        if (Context.QuerySchemaVersion == 3 && operation == ExternalQueryOperations.References)
            reasons.AddRange(Context.PolicyExclusionReasons);
        if (!IsGraphAnalysisComplete(operation, guid, maxDepth) &&
            (operation == ExternalQueryOperations.Dependencies ||
             Context.DeferredAssetCount > 0))
        {
            reasons.Add(SourceEpochWorkerFastHandoff.DeferredLargeYamlReason);
        }
        return reasons.Distinct(StringComparer.Ordinal).OrderBy(value => value,
            StringComparer.Ordinal).ToArray();
    }

    public void Dispose()
    {
        lock (sync)
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            connection.Dispose();
        }
    }

    internal static string RequireGuid(string? value)
    {
        if (value == null || !ExternalQueryWireProtocol.IsLowerHex(value, 32) ||
            value.All(character => character == '0'))
        {
            throw InvalidArguments();
        }

        return value;
    }

    internal static int ValidateLimit(int value)
    {
        ValidatePage(value);
        return value;
    }

    internal static int ValidateDepth(int value)
    {
        if (value is < 1 or > MaximumDepth)
        {
            throw InvalidArguments();
        }

        return value;
    }

    internal static string NormalizeSearch(string? value)
    {
        var normalized = value?.Normalize(NormalizationForm.FormC) ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length > 512 ||
            normalized.IndexOf('\0') >= 0)
        {
            throw InvalidArguments();
        }

        return normalized;
    }

    private ExternalQueryPage<ExternalQueryGraphItem> Traverse(
        string operation,
        string guid,
        int maxDepth,
        int limit,
        string? cursor,
        CancellationToken cancellationToken)
    {
        guid = RequireGuid(guid);
        ValidateDepth(maxDepth);
        ValidatePage(limit);
        var requestHash = ExternalQueryCursor.HashRequest(new
        {
            operation,
            guid,
            max_depth = maxDepth
        });
        var offset = ExternalQueryCursor.ReadOffset(
            cursor,
            Context,
            operation,
            requestHash);
        lock (sync)
        {
            RequireNotDisposed();
            RequireGraphRoot(operation, guid, cancellationToken);
            using var command = connection.CreateCommand();
            Prepare(command);
            command.CommandText = operation == ExternalQueryOperations.References
                ? ReferencesSql
                : DependenciesSql;
            command.Parameters.AddWithValue("$guid", guid);
            command.Parameters.AddWithValue("$max_depth", maxDepth);
            command.Parameters.AddWithValue("$fetch", checked(limit + 1));
            command.Parameters.AddWithValue("$offset", offset);
            for (var index = 0; index < Aggregator.AggregatorValue.BuiltInGuids.Count; index++)
            {
                command.Parameters.AddWithValue(
                    "$builtin" + index.ToString(CultureInfo.InvariantCulture),
                    Aggregator.AggregatorValue.BuiltInGuids[index]);
            }

            var rows = ReadGraph(command, cancellationToken);
            return Page(rows, limit, offset, operation, requestHash);
        }
    }

    private void RequireGraphRoot(
        string operation,
        string guid,
        CancellationToken cancellationToken)
    {
        using var command = connection.CreateCommand();
        Prepare(command);
        command.CommandText = operation == ExternalQueryOperations.References
            ? "SELECT 1 WHERE EXISTS (SELECT 1 FROM assets WHERE guid = $guid) " +
              "OR EXISTS (SELECT 1 FROM reference_edges WHERE target_guid = $guid);"
            : "SELECT 1 FROM assets WHERE guid = $guid;";
        command.Parameters.AddWithValue("$guid", guid);
        using var registration = RegisterCancellation(command, cancellationToken);
        if (command.ExecuteScalar() == null)
        {
            throw new KeyNotFoundException("Graph root is not present in the selected generation.");
        }
    }

    private static List<ExternalQueryAsset> ReadAssets(
        SqliteCommand command,
        CancellationToken cancellationToken)
    {
        var result = new List<ExternalQueryAsset>();
        using var registration = RegisterCancellation(command, cancellationToken);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            result.Add(ReadAsset(reader, 0));
        }

        return result;
    }

    private static List<ExternalQueryGraphItem> ReadGraph(
        SqliteCommand command,
        CancellationToken cancellationToken)
    {
        var result = new List<ExternalQueryGraphItem>();
        PendingGraph? pending = null;
        using var registration = RegisterCancellation(command, cancellationToken);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var guid = reader.GetString(0);
            if (pending == null || pending.Guid != guid)
            {
                if (pending != null)
                {
                    result.Add(pending.Complete());
                }

                pending = new PendingGraph(
                    guid,
                    reader.IsDBNull(3) ? null : ReadAsset(reader, 3),
                    reader.GetInt32(1),
                    reader.GetString(2));
            }

            if (!reader.IsDBNull(12))
            {
                pending.Relations.Add(reader.GetString(12));
            }
        }

        if (pending != null)
        {
            result.Add(pending.Complete());
        }

        return result;
    }

    private static ExternalQueryAsset ReadAsset(SqliteDataReader reader, int offset)
    {
        return new ExternalQueryAsset(
            reader.GetString(offset),
            reader.GetString(offset + 1),
            reader.GetString(offset + 2),
            reader.GetString(offset + 3),
            reader.GetString(offset + 4),
            reader.GetString(offset + 5),
            reader.GetString(offset + 6),
            reader.GetString(offset + 7),
            reader.IsDBNull(offset + 8) ? null : reader.GetString(offset + 8));
    }

    private ExternalQueryPage<T> Page<T>(
        List<T> rows,
        int limit,
        int offset,
        string operation,
        string requestHash)
    {
        var hasMore = rows.Count > limit;
        if (hasMore)
        {
            rows.RemoveRange(limit, rows.Count - limit);
        }

        return new ExternalQueryPage<T>(
            rows,
            hasMore
                ? ExternalQueryCursor.Create(
                    Context,
                    operation,
                    requestHash,
                    checked(offset + limit))
                : null);
    }

    private static void ValidatePage(int limit)
    {
        if (limit is < 1 or > MaximumPageSize)
        {
            throw InvalidArguments();
        }
    }

    private static void Prepare(SqliteCommand command)
    {
        command.CommandTimeout = 10;
    }

    private static CancellationTokenRegistration RegisterCancellation(
        SqliteCommand command,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return cancellationToken.Register(
            static state => ((SqliteCommand)state!).Cancel(),
            command);
    }

    private void RequireNotDisposed()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
    }

    private static ExternalQueryException InvalidArguments()
    {
        return new ExternalQueryException(
            ExternalQueryErrorCodes.InvalidArguments,
            "Arguments do not match the bounded query contract.");
    }

    private sealed class PendingGraph
    {
        public PendingGraph(
            string guid,
            ExternalQueryAsset? asset,
            int depth,
            string targetState)
        {
            Guid = guid;
            Asset = asset;
            Depth = depth;
            TargetState = targetState;
        }

        public string Guid { get; }

        public ExternalQueryAsset? Asset { get; }

        public int Depth { get; }

        public string TargetState { get; }

        public SortedSet<string> Relations { get; } = new(StringComparer.Ordinal);

        public ExternalQueryGraphItem Complete()
        {
            return new ExternalQueryGraphItem(
                Guid,
                Asset,
                Depth,
                TargetState,
                Relations.ToArray());
        }
    }

    private const string DependenciesSql = """
        WITH RECURSIVE reachable(guid, depth) AS (
          SELECT $guid, 0
          UNION
          SELECT edges.target_guid, reachable.depth + 1
          FROM reachable
          JOIN reference_edges AS edges ON edges.source_guid = reachable.guid
          WHERE reachable.depth < $max_depth
        ),
        shortest(guid, depth) AS (
          SELECT guid, min(depth)
          FROM reachable
          WHERE guid <> $guid
          GROUP BY guid
        ),
        selected AS (
          SELECT shortest.guid, shortest.depth,
                 CASE
                   WHEN assets.guid IS NOT NULL THEN 'project_target'
                   WHEN shortest.guid IN ($builtin0, $builtin1, $builtin2) THEN 'external_builtin'
                   WHEN target_catalog.target_state IS NOT NULL THEN target_catalog.target_state
                   ELSE 'missing_target'
                 END AS target_state,
                 assets.source_path, assets.resource_class, assets.node_kind,
                 assets.outgoing_coverage, assets.validity, assets.completeness,
                 assets.freshness, assets.last_failure_code,
                 CASE WHEN assets.guid IS NULL THEN 1 ELSE 0 END AS sort_missing
          FROM shortest
          LEFT JOIN assets ON assets.guid = shortest.guid
          LEFT JOIN target_catalog ON target_catalog.guid = shortest.guid
          ORDER BY shortest.depth, sort_missing,
                   assets.source_path COLLATE RESDB_ORDINAL_V1, shortest.guid
          LIMIT $fetch OFFSET $offset
        )
        SELECT selected.guid, selected.depth, selected.target_state,
               assets.guid, assets.source_path, assets.resource_class, assets.node_kind,
               assets.outgoing_coverage, assets.validity, assets.completeness,
               assets.freshness, assets.last_failure_code, relations.relation
        FROM selected
        LEFT JOIN assets ON assets.guid = selected.guid
        LEFT JOIN (
          SELECT DISTINCT child.guid AS child_guid, edges.relation
          FROM shortest AS child
          JOIN reachable AS parent ON parent.depth = child.depth - 1
          JOIN reference_edges AS edges
            ON edges.source_guid = parent.guid AND edges.target_guid = child.guid
        ) AS relations ON relations.child_guid = selected.guid
        ORDER BY selected.depth, selected.sort_missing,
                 selected.source_path COLLATE RESDB_ORDINAL_V1,
                 selected.guid, relations.relation;
        """;

    private const string ReferencesSql = """
        WITH RECURSIVE reachable(guid, depth) AS (
          SELECT $guid, 0
          UNION
          SELECT edges.source_guid, reachable.depth + 1
          FROM reachable
          JOIN reference_edges AS edges ON edges.target_guid = reachable.guid
          WHERE reachable.depth < $max_depth
        ),
        shortest(guid, depth) AS (
          SELECT guid, min(depth)
          FROM reachable
          WHERE guid <> $guid
          GROUP BY guid
        ),
        selected AS (
          SELECT shortest.guid, shortest.depth, 'project_target' AS target_state,
                 assets.source_path, assets.resource_class, assets.node_kind,
                 assets.outgoing_coverage, assets.validity, assets.completeness,
                 assets.freshness, assets.last_failure_code, 0 AS sort_missing
          FROM shortest
          JOIN assets ON assets.guid = shortest.guid
          ORDER BY shortest.depth,
                   assets.source_path COLLATE RESDB_ORDINAL_V1, shortest.guid
          LIMIT $fetch OFFSET $offset
        )
        SELECT selected.guid, selected.depth, selected.target_state,
               assets.guid, assets.source_path, assets.resource_class, assets.node_kind,
               assets.outgoing_coverage, assets.validity, assets.completeness,
               assets.freshness, assets.last_failure_code, relations.relation
        FROM selected
        JOIN assets ON assets.guid = selected.guid
        LEFT JOIN (
          SELECT DISTINCT child.guid AS child_guid, edges.relation
          FROM shortest AS child
          JOIN reachable AS parent ON parent.depth = child.depth - 1
          JOIN reference_edges AS edges
            ON edges.target_guid = parent.guid AND edges.source_guid = child.guid
        ) AS relations ON relations.child_guid = selected.guid
        ORDER BY selected.depth,
                 selected.source_path COLLATE RESDB_ORDINAL_V1,
                 selected.guid, relations.relation;
        """;
}

internal static class ExternalQueryCursor
{
    private const int MaximumCursorLength = 2048;

    public static string HashRequest<T>(T value)
    {
        var element = ExternalQueryWireProtocol.SerializeToElement(value);
        return Convert.ToHexString(SHA256.HashData(
                ExternalQueryWireProtocol.SerializeCanonicalElement(element)))
            .ToLowerInvariant();
    }

    public static string Create(
        ExternalQueryContext context,
        string operation,
        string requestHash,
        int offset)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!ExternalQueryOperations.IsKnown(operation) ||
            operation is ExternalQueryOperations.Status or ExternalQueryOperations.Get ||
            !ExternalQueryWireProtocol.IsLowerHex(requestHash, 64) || offset < 1)
        {
            throw new InvalidDataException("External query cursor arguments are invalid.");
        }

        var payload = ExternalQueryWireProtocol.SerializeCanonicalElement(
            ExternalQueryWireProtocol.SerializeToElement(new
            {
                config_hash = context.ConfigHash,
                generation = context.Generation,
                instance_id = context.InstanceId,
                offset,
                operation,
                project_id = context.ProjectId,
                query_schema_version = context.QuerySchemaVersion,
                request_hash = requestHash
            }));
        var checksum = Convert.ToHexString(SHA256.HashData(payload)).ToLowerInvariant();
        return Base64UrlEncode(payload) + "." + checksum;
    }

    public static int ReadOffset(
        string? cursor,
        ExternalQueryContext context,
        string operation,
        string requestHash)
    {
        if (cursor == null)
        {
            return 0;
        }

        try
        {
            if (cursor.Length > MaximumCursorLength)
            {
                throw new InvalidDataException("Cursor is too long.");
            }

            var separator = cursor.IndexOf('.');
            if (separator <= 0 || separator != cursor.LastIndexOf('.') ||
                !ExternalQueryWireProtocol.IsLowerHex(cursor[(separator + 1)..], 64))
            {
                throw new InvalidDataException("Cursor shape is invalid.");
            }

            var payload = Base64UrlDecode(cursor[..separator]);
            var checksum = Convert.ToHexString(SHA256.HashData(payload)).ToLowerInvariant();
            if (checksum != cursor[(separator + 1)..])
            {
                throw new InvalidDataException("Cursor checksum is invalid.");
            }

            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                root.EnumerateObject().Count() != 8 ||
                root.GetProperty("query_schema_version").GetInt32() != context.QuerySchemaVersion ||
                root.GetProperty("project_id").GetString() != context.ProjectId ||
                root.GetProperty("instance_id").GetString() != context.InstanceId ||
                root.GetProperty("config_hash").GetString() != context.ConfigHash ||
                root.GetProperty("generation").GetString() != context.Generation ||
                root.GetProperty("operation").GetString() != operation ||
                root.GetProperty("request_hash").GetString() != requestHash ||
                !root.GetProperty("offset").TryGetInt32(out var offset) || offset < 1 ||
                !payload.AsSpan().SequenceEqual(
                    ExternalQueryWireProtocol.SerializeCanonicalElement(root)))
            {
                throw new InvalidDataException("Cursor context is invalid.");
            }

            return offset;
        }
        catch (ExternalQueryException)
        {
            throw;
        }
        catch (Exception error) when (error is
            ArgumentException or FormatException or InvalidDataException or JsonException or
            OverflowException)
        {
            throw new ExternalQueryException(
                ExternalQueryErrorCodes.InvalidCursor,
                "Cursor is malformed or does not match the selected query revision.",
                error);
        }
    }

    private static string Base64UrlEncode(byte[] value)
    {
        return Convert.ToBase64String(value)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static byte[] Base64UrlDecode(string value)
    {
        var normalized = value.Replace('-', '+').Replace('_', '/');
        normalized += (normalized.Length % 4) switch
        {
            0 => string.Empty,
            2 => "==",
            3 => "=",
            _ => throw new FormatException("Invalid base64url length.")
        };
        return Convert.FromBase64String(normalized);
    }
}
