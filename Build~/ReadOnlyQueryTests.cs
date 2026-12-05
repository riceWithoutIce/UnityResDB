using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using RiceWithoutIce.ResDb;

// Synthetic regression executable; sources are compiled with the product query/storage files.
internal static class ReadOnlyQueryTests
{
    private const string A = "11111111111111111111111111111111";
    private const string B = "abcdefabcdefabcdefabcdefabcdefab";
    private const string P = "33333333333333333333333333333333";
    private const string Missing = "44444444444444444444444444444444";
    private const string Unknown = "55555555555555555555555555555555";
    private static string library;
    private static string database;
    private static readonly List<string> passed = new List<string>();
    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    public static int Main(string[] args)
    {
        library = Path.GetFullPath(args[0]);
        string output = Path.GetFullPath(args[1]);
        database = Path.Combine(output, "query-fixture.sqlite");
        try
        {
            CreateDatabase(database);
            string before = Hash(database);
            Run();
            Check(Hash(database) == before, "all_queries_preserve_database_bytes");
            SnapshotIsolation(output);
            File.WriteAllText(Path.Combine(output, "report.json"), JsonSerializer.Serialize(new { result = "PASS", tests = passed, count = passed.Count, scope = "synthetic native SQLite query adapter; not MCP or Unity acceptance" }, Json));
            Console.WriteLine("PASS " + passed.Count + " query checks");
            return 0;
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(output, "report.json"), JsonSerializer.Serialize(new { result = "FAIL", tests = passed, error = ex.ToString() }, Json));
            Console.WriteLine(ex);
            return 1;
        }
    }

    private static IResDbSqliteConnection Open(string path, bool readOnly) => new ResDbNativeSqliteConnection(library, path, readOnly);
    private static ResDbReadOnlyQuery Query(string path = null, int revision = 1, bool configured = true,
        bool updating = false, bool pending = false, bool rebuild = false, bool error = false,
        string project = "fixture-project", string instance = "fixture-service") =>
        new ResDbReadOnlyQuery(new ResDbQueryState(path ?? database, "Assets", revision, configured,
            updating, pending, rebuild, error), project, instance, Open);
    private static void Check(bool value, string label) { if (!value) throw new Exception(label); passed.Add(label); }
    private static void Error(ResDbQueryRequest request, string code) => Check(Query().Execute(request).ErrorCode == code, code + "_" + passed.Count);
    private static ResDbQueryRequest Search(int offset = 0, string view = null, int limit = 25) =>
        new ResDbQueryRequest { Operation = ResDbQueryOperation.Search, Offset = offset, ViewId = view, Limit = limit };
    private static ResDbQueryRequest Locate(string guid) => new ResDbQueryRequest { Operation = ResDbQueryOperation.GetAsset, Guid = guid };
    private static ResDbQueryRequest Related(string guid, string direction) =>
        new ResDbQueryRequest { Operation = ResDbQueryOperation.GetRelations, Guid = guid, Direction = direction };

    private static void Run()
    {
        var status = Query().Execute(new ResDbQueryRequest());
        Check(status.Ok && status.Status.CanQuery && status.Status.HasIndex && status.Status.IndexState == "ready" && status.Status.AssetCount == 2, "ready_status");
        var page = Query().Execute(Search(limit: 1));
        Check(page.Ok && page.Total == 3 && page.Assets.Count == 1 && page.Assets[0].Guid == A && page.NextOffset == 1, "stable_first_page_including_dependency_targets");
        var next = Query().Execute(Search(1, page.Status.ViewId, 1));
        Check(next.Ok && next.Total == 3 && next.Assets[0].Guid == B && next.NextOffset == 2, "same_view_continuation");
        Check(Query(revision: 2).Execute(Search(1, page.Status.ViewId)).ErrorCode == "invalid_view", "revision_rejects_pagination");
        Check(Query(project: "other-project").Execute(Search(1, page.Status.ViewId)).ErrorCode == "invalid_view", "project_rejects_pagination");
        Check(Query(instance: "other-service").Execute(Search(1, page.Status.ViewId)).ErrorCode == "invalid_view", "instance_rejects_pagination");
        Check(Query().Execute(Search(int.MaxValue, page.Status.ViewId)).Assets.Count == 0, "large_offset_no_overflow");
        using (var baseline = new ResDbStore(database, Open))
        {
            var list = baseline.GetProjectListCounts(new[] { A, B, Unknown }).ToDictionary(asset => asset.Guid);
            Check(list.Count == 2 && !list.ContainsKey(Unknown), "project_list_omits_unindexed_guid");
            Check(list[A].DirectDependencyCount == 2 && list[A].ReferencedByCount == 0 &&
                list[B].DirectDependencyCount == 0 && list[B].ReferencedByCount == 1,
                "project_list_returns_direct_counts_including_zero");
            foreach (ResDbSearchSort sort in Enum.GetValues(typeof(ResDbSearchSort)))
            foreach (bool descending in new[] { false, true })
            {
                string name = new[] { "name", "type", "direct_dependencies", "referenced_by" }[(int)sort];
                var request = Search(); request.Sort = name; request.Descending = descending;
                var expected = baseline.SearchWithCounts(null, null, sort, descending, 0, 25, out int total);
                var actual = Query().Execute(request);
                Check(actual.Ok && actual.Total == total && actual.Assets.Select(x => x.Guid).SequenceEqual(expected.Select(x => x.Guid)), "baseline_sort_" + name + "_" + descending);
            }
        }
        var types = Search(); types.Types = new[] { "MAT" };
        Check(Query().Execute(types).Total == 1, "exact_case_insensitive_types");
        types.Types = Array.Empty<string>(); Check(Query().Execute(types).Total == 0, "empty_types_matches_none");
        var text = Search(); text.Text = "%"; Check(Query().Execute(text).Total == 3, "existing_sql_like_wildcard_semantics");
        text.Text = "absent"; var empty = Query().Execute(text);
        Check(empty.Ok && empty.Total == 0 && empty.Assets.Count == 0, "empty_success_not_error");
        var asset = Query().Execute(Locate(A.ToUpperInvariant()));
        Check(asset.Ok && asset.Assets[0].DirectDependencyCount == 2 && asset.Assets[0].ReferencedByCount == 0 && asset.UnresolvedReferenceCount == 1, "asset_counts_and_unresolved");
        Check(Query().Execute(Locate(B.ToUpperInvariant())).Assets[0].Guid == B, "hex_letter_guid_case_normalization");
        var byPath = Query().Execute(new ResDbQueryRequest { Operation = ResDbQueryOperation.GetAsset, Path = "Assets/A.mat" });
        Check(byPath.Ok && byPath.Assets[0].Guid == A, "exact_path_lookup");
        var dependencies = Query().Execute(Related(A, "dependencies"));
        Check(dependencies.Ok && dependencies.Total == 2 && dependencies.UnresolvedReferenceCount == 1 && dependencies.Assets[0].DirectDependencyCount == null, "resolved_and_unresolved_separated");
        var package = Query().Execute(Locate(P));
        Check(package.Ok && !package.Assets[0].InScope && package.Assets[0].DirectDependencyCount == null, "package_outgoing_counts_unknown");
        var incoming = Query().Execute(Related(P, "referenced_by"));
        Check(incoming.Ok && incoming.Total == 1 && incoming.Assets[0].Guid == A, "package_incoming_query_supported");
        using (var baseline = new ResDbStore(database, Open))
        {
            foreach (string[] filter in new[] { null, Array.Empty<string>(), new[] { "PREFAB" }, new[] { "asset" } })
            {
                var relation = Related(A, "dependencies"); relation.Text = "%"; relation.Types = filter; relation.Limit = 1;
                var expected = baseline.GetRelatedTypes(A, false, "%", filter, 0, 1, out int total);
                var actual = Query().Execute(relation);
                Check(actual.Ok && actual.Total == total && actual.Assets.Select(x => x.Guid).SequenceEqual(expected.Select(x => x.Guid)), "relation_filter_baseline_" + passed.Count);
            }
        }
        var firstRelation = Related(A, "dependencies"); firstRelation.Limit = 1;
        var relationPage = Query().Execute(firstRelation);
        var secondRelation = Related(A, "dependencies"); secondRelation.Limit = 1; secondRelation.Offset = 1; secondRelation.ViewId = relationPage.Status.ViewId;
        var relationNext = Query().Execute(secondRelation);
        Check(relationPage.NextOffset == 1 && relationNext.Ok && relationNext.NextOffset == null && relationNext.Assets[0].Guid == P, "relation_pagination_same_view");
        Error(Related(P, "dependencies"), "resource_not_in_scope");
        Error(Locate(Missing), "missing_reference"); Error(Locate(Unknown), "resource_not_found");
        Error(Locate("invalid-guid"), "invalid_guid"); Error(Locate(new string('0', 32)), "invalid_guid");
        foreach (string path in new[] { "Assets/../other", "Assets//A.mat", "Library/index.sqlite", "Assets\\A.mat", "Assets/C:/file", "/Assets/A.mat" })
            Error(new ResDbQueryRequest { Operation = ResDbQueryOperation.GetAsset, Path = path }, "invalid_path");
        Error(new ResDbQueryRequest { Operation = ResDbQueryOperation.GetAsset, Guid = A, Path = "Assets/A.mat" }, "invalid_arguments");
        Error(Search(offset: 1), "invalid_view"); Error(Search(limit: 0), "invalid_arguments"); Error(Search(limit: 101), "invalid_arguments");
        var invalidText = Search(); invalidText.Text = new string('x', 257); Error(invalidText, "invalid_arguments");
        invalidText.Text = "line\ntext"; Error(invalidText, "invalid_arguments");
        var invalidType = Search(); invalidType.Types = new[] { ".mat" }; Error(invalidType, "invalid_arguments");
        Check(Query(configured: false).Execute(Search()).ErrorCode == "service_unavailable", "unconfigured_not_empty");
        var missingPath = Path.Combine(Path.GetDirectoryName(database), "not-created.sqlite");
        var missingStatus = Query(missingPath).Execute(new ResDbQueryRequest());
        Check(missingStatus.Ok && missingStatus.Status.IndexState == "index_missing" && !File.Exists(missingPath), "status_missing_does_not_create_database");
        Check(Query(missingPath).Execute(Search()).ErrorCode == "index_missing", "missing_search_not_empty");
        Check(Query(updating: true).Execute(Search()).Status.IndexState == "updating", "updating_old_index_queryable");
        Check(Query(pending: true, rebuild: true).Execute(Search()).Status.IndexState == "update_pending", "incremental_pending_distinct");
        var rebuild = Query(rebuild: true, error: true).Execute(Search());
        Check(rebuild.Ok && rebuild.Status.NeedsRebuild && rebuild.Status.HasError, "failed_update_keeps_old_index_flags");
        using (var cancel = new CancellationTokenSource())
        {
            cancel.Cancel(); Check(Query().Execute(Search(), cancel.Token).ErrorCode == "cancelled", "cancelled_before_query");
        }
        var faulty = new ResDbReadOnlyQuery(new ResDbQueryState(database, "Assets", 1, true, false, false, false, false), "fixture-project", "fixture-service",
            (p, r) => throw new IOException("secret-machine-path"));
        var failure = faulty.Execute(Search());
        Check(failure.ErrorCode == "query_failed" && !JsonSerializer.Serialize(failure, Json).Contains("secret-machine-path"), "native_errors_not_exposed");
        var tasks = Enumerable.Range(0, 8).Select(n => Task.Run(() => Query().Execute(n % 2 == 0 ? Locate(A) : Locate(B)))).ToArray();
        Task.WaitAll(tasks);
        Check(tasks.Select((t, i) => t.Result.Ok && t.Result.Assets[0].Guid == (i % 2 == 0 ? A : B)).All(x => x), "independent_concurrent_connections");
    }

    private static void SnapshotIsolation(string output)
    {
        string concurrent = Path.Combine(output, "concurrent.sqlite");
        File.Copy(database, concurrent);
        using (var writer = Open(concurrent, false)) writer.ExecuteScalar<string>("PRAGMA journal_mode = WAL");
        bool changed = false;
        var query = new ResDbReadOnlyQuery(new ResDbQueryState(concurrent, "Assets", 1, true, false, false, false, false), "fixture-project", "fixture-service",
            (path, readOnly) => new InterleavedConnection(Open(path, readOnly), () =>
            {
                if (changed) return;
                changed = true;
                using (var writer = Open(concurrent, false))
                {
                    writer.Execute("UPDATE assets SET name = 'Changed' WHERE guid = ?", A);
                    writer.Execute("UPDATE index_info SET updated_utc = '2026-12-01T00:00:00.0000000Z'");
                }
            }));
        var response = query.Execute(Locate(A));
        Check(changed && response.Ok && response.Assets[0].Name == "A" && response.Status.UpdatedUtc.StartsWith("2026-11-30"), "single_read_transaction_survives_concurrent_commit");
        Check(Query(concurrent).Execute(new ResDbQueryRequest()).Status.ViewId != response.Status.ViewId, "committed_update_changes_view");
        string old = Path.Combine(output, "old-policy.sqlite"); File.Copy(database, old);
        using (var writer = Open(old, false)) writer.Execute("UPDATE scan_policy SET version = 1");
        var readable = Query(old).Execute(Search());
        Check(readable.Ok && readable.Status.CanQuery && readable.Status.NeedsRebuild, "older_policy_readable_but_rebuild_required");
        using (var writer = Open(old, false)) writer.Execute("UPDATE index_info SET schema_version = 999");
        Check(Query(old).Execute(Search()).ErrorCode == "index_incompatible", "incompatible_schema_rejected");
        string corrupt = Path.Combine(output, "corrupt.sqlite"); File.WriteAllText(corrupt, "not sqlite");
        Check(Query(corrupt).Execute(Search()).ErrorCode == "query_failed", "corruption_not_empty_success");
    }

    private sealed class InterleavedConnection : IResDbSqliteConnection
    {
        private readonly IResDbSqliteConnection inner;
        private readonly Action afterInfo;
        public InterleavedConnection(IResDbSqliteConnection inner, Action afterInfo) { this.inner = inner; this.afterInfo = afterInfo; }
        public List<T> Query<T>(string sql, params object[] args) where T : new()
        {
            List<T> result = inner.Query<T>(sql, args);
            if (sql.Contains("FROM index_info WHERE id = 1")) afterInfo();
            return result;
        }
        public int Execute(string sql, params object[] args) => inner.Execute(sql, args);
        public T ExecuteScalar<T>(string sql, params object[] args) => inner.ExecuteScalar<T>(sql, args);
        public void BeginTransaction() => inner.BeginTransaction();
        public void Commit() => inner.Commit();
        public void Rollback() => inner.Rollback();
        public void Dispose() => inner.Dispose();
    }

    private static string Hash(string path) { using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path))); }
    private static void CreateDatabase(string path)
    {
        using (var db = Open(path, false))
        {
            db.Execute("CREATE TABLE assets (guid TEXT PRIMARY KEY, path TEXT UNIQUE, name TEXT, type TEXT, in_scope INTEGER)");
            db.Execute("CREATE TABLE dependencies (source_guid TEXT, target_guid TEXT, PRIMARY KEY(source_guid,target_guid))");
            db.Execute("CREATE TABLE unresolved_dependencies (source_guid TEXT, target_guid TEXT, PRIMARY KEY(source_guid,target_guid))");
            db.Execute("CREATE TABLE index_info (id INTEGER PRIMARY KEY, schema_version INTEGER, scope TEXT, updated_utc TEXT)");
            db.Execute("CREATE TABLE scan_policy (id INTEGER PRIMARY KEY, version INTEGER)");
            db.Execute("INSERT INTO index_info VALUES (1, 2, 'Assets', '2026-11-30T00:00:00.0000000Z')");
            db.Execute("INSERT INTO scan_policy VALUES (1, 2)");
            db.Execute("INSERT INTO assets VALUES (?, 'Assets/A.mat', 'A', 'mat', 1)", A);
            db.Execute("INSERT INTO assets VALUES (?, 'Assets/B.prefab', 'B', 'prefab', 1)", B);
            db.Execute("INSERT INTO assets VALUES (?, 'Packages/com.example.fixture/Target.asset', 'Target', 'asset', 0)", P);
            db.Execute("INSERT INTO dependencies VALUES (?, ?)", A, B);
            db.Execute("INSERT INTO dependencies VALUES (?, ?)", A, P);
            db.Execute("INSERT INTO unresolved_dependencies VALUES (?, ?)", A, Missing);
        }
    }
}
