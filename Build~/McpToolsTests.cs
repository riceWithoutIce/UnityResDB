using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using RiceWithoutIce.ResDb;

// Finite synthetic fixture; never runs inside the user's project or registers an AI client.
internal static class McpToolsTests
{
    internal const string A = "abcdefabcdefabcdefabcdefabcdefab";
    internal const string B = "22222222222222222222222222222222";
    internal const string Package = "33333333333333333333333333333333";
    internal const string Missing = "44444444444444444444444444444444";
    private static readonly List<string> checks = new List<string>();
    private static string sqlite, database;
    private static int revision = 1;
    private static int dispatched;

    private static int Main(string[] args)
    {
        try
        {
            sqlite = Path.GetFullPath(args[0]); database = Path.Combine(Path.GetFullPath(args[1]), "fixture.sqlite");
            if (args.Length > 3 && args[3] == "--concurrency") return McpConcurrencyFixture.Serve(int.Parse(args[2])).GetAwaiter().GetResult();
            if (args.Length > 2) return Serve(int.Parse(args[2])).GetAwaiter().GetResult();
            CreateDatabase(database);
            Test().GetAwaiter().GetResult();
            File.WriteAllText(Path.Combine(args[1], "report.json"), JsonSerializer.Serialize(new { result = "PASS", count = checks.Count, checks, scope = "SDK tool adapter and synthetic SQLite; not installed package or AI client" }));
            Console.WriteLine("PASS " + checks.Count + " MCP adapter checks");
            return 0;
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(args[1], "failure.txt"), ex.ToString()); Console.WriteLine(ex); return 1;
        }
    }

    private static IResDbSqliteConnection Open(string path, bool readOnly) => new ResDbNativeSqliteConnection(sqlite, path, readOnly);
    internal static Task<ResDbQueryResponse> Dispatch(ResDbQueryRequest request, CancellationToken cancellation)
    {
        Interlocked.Increment(ref dispatched);
        var state = new ResDbQueryState(database, "Assets", revision, true, false, false, false, false);
        return Task.Run(async () =>
        {
            if (request.Text == "__scheduler_hold__") await Task.Delay(1000, cancellation);
            return new ResDbReadOnlyQuery(state, "fixture-project", "fixture-service", Open).Execute(request, cancellation);
        });
    }
    private static void Check(bool ok, string name) { if (!ok) throw new Exception(name); lock (checks) checks.Add(name); }
    private static JsonNode Parse(string json) { return JsonNode.Parse(json); }
    private static async Task<JsonElement> Call(ResDbMcpTools tools, string name, string arguments = "{}")
    {
        var result = await tools.CallAsync(Parse("{\"name\":" + JsonSerializer.Serialize(name) + ",\"arguments\":" + arguments + "}"), default);
        JsonElement envelope = JsonSerializer.SerializeToElement(result);
        JsonElement structured = envelope.GetProperty("structuredContent");
        Check(structured.GetRawText() == Parse(envelope.GetProperty("content")[0].GetProperty("text").GetString()).ToJsonString(), "text_structured_equivalence_" + checks.Count);
        Check(envelope.GetProperty("isError").GetBoolean() == !structured.GetProperty("ok").GetBoolean(), "is_error_mapping_" + checks.Count);
        return structured;
    }

    private static async Task Test()
    {
        var tools = new ResDbMcpTools(Dispatch);
        Check(ResDbMcpTools.ValidateRawJson("{\"name\":\"resdb_status\",\"name\":\"resdb_status\"}", out _ ) == false, "raw_duplicate_top_level_rejected");
        Check(ResDbMcpTools.ValidateRawJson("{\"name\":\"resdb_search\",\"arguments\":{\"limit\":1,\"limit\":2}}", out _ ) == false, "raw_duplicate_nested_rejected");
        Check(ResDbMcpTools.ValidateRawJson("{\"name\":\"resdb_status\",\"_meta\":{\"x\":1}}", out _), "raw_unique_json_accepted");
        foreach (string raw in new[] { "", " ", "[]", "null", "{", "{} {}", "{\"x\":1,}" })
            Check(!ResDbMcpTools.ValidateRawJson(raw, out _), "raw_invalid_json_" + checks.Count);
        Check(!ResDbMcpTools.ValidateRawJson("{\"text\":\"" + new string('x', 32768) + "\"}", out string sizeError) && sizeError == "input_too_large", "raw_input_bytes_bounded");
        var status = await Call(tools, "resdb_status"); Check(status.GetProperty("status").GetProperty("can_query").GetBoolean(), "status");
        var search = await Call(tools, "resdb_search", "{\"limit\":1}"); Check(search.GetProperty("total").GetInt32() == 3, "search");
        string view = search.GetProperty("status").GetProperty("view_id").GetString();
        var second = await Call(tools, "resdb_search", "{\"offset\":1,\"limit\":1,\"view_id\":\"" + view + "\"}");
        Check(second.GetProperty("assets")[0].GetProperty("guid").GetString() == B, "paging");
        revision++;
        var stale = await Call(tools, "resdb_search", "{\"offset\":1,\"view_id\":\"" + view + "\"}");
        Check(stale.GetProperty("error_code").GetString() == "invalid_view", "changed_view");
        var asset = await Call(tools, "resdb_get_asset", "{\"guid\":\"" + A.ToUpperInvariant() + "\"}");
        Check(asset.GetProperty("assets")[0].GetProperty("direct_dependency_count").GetInt32() == 2, "locate_guid");
        var path = await Call(tools, "resdb_get_asset", "{\"path\":\"Assets/Source.mat\"}");
        Check(path.GetProperty("assets")[0].GetProperty("guid").GetString() == A, "locate_path");
        var relations = await Call(tools, "resdb_get_relations", "{\"guid\":\"" + A + "\",\"direction\":\"dependencies\"}");
        Check(relations.GetProperty("total").GetInt32() == 2 && relations.GetProperty("unresolved_reference_count").GetInt32() == 1, "relation_counts");
        var missing = await Call(tools, "resdb_get_asset", "{\"guid\":\"" + Missing + "\"}");
        Check(missing.GetProperty("error_code").GetString() == "missing_reference", "missing_reference");
        var empty = await Call(tools, "resdb_search", "{\"text\":\"absent\"}"); Check(empty.GetProperty("ok").GetBoolean() && empty.GetProperty("total").GetInt32() == 0, "empty_success");
        var invalid = await Call(tools, "resdb_search", "{\"limit\":101}"); Check(invalid.GetProperty("error_code").GetString() == "invalid_arguments", "semantic_error_tool_result");
        string[] invalidParams = {
            "null", "[]", "{}", "{\"name\":2}", "{\"name\":\"unknown\"}",
            "{\"name\":\"resdb_search\",\"name\":\"resdb_status\"}",
            "{\"name\":\"resdb_search\",\"arguments\":{\"limit\":1,\"limit\":2}}",
            "{\"name\":\"resdb_search\",\"arguments\":{\"li\\u006dit\":1,\"limit\":2}}",
            "{\"name\":\"resdb_search\",\"arguments\":{\"offset\":\"1\"}}",
            "{\"name\":\"resdb_search\",\"arguments\":{\"offset\":1.5}}",
            "{\"name\":\"resdb_search\",\"arguments\":{\"offset\":2147483648}}",
            "{\"name\":\"resdb_search\",\"arguments\":{\"descending\":\"false\"}}",
            "{\"name\":\"resdb_search\",\"arguments\":{\"text\":null}}",
            "{\"name\":\"resdb_search\",\"arguments\":{\"types\":[2]}}",
            "{\"name\":\"resdb_search\",\"arguments\":{\"types\":\"mat\"}}",
            "{\"name\":\"resdb_search\",\"arguments\":{\"database\":\"secret\"}}",
            "{\"name\":\"resdb_status\",\"arguments\":{\"limit\":25}}",
            "{\"name\":\"resdb_get_asset\",\"arguments\":{\"sort\":\"name\"}}",
            "{\"name\":\"resdb_get_relations\",\"arguments\":{\"descending\":false}}",
            "{\"name\":\"resdb_search\",\"arguments\":null}",
            "{\"name\":\"resdb_search\",\"task\":{}}",
            "{\"name\":\"resdb_status\",\"_meta\":{\"x\":1,\"x\":2}}"
        };
        foreach (string parameters in invalidParams)
        {
            int before = dispatched;
            try { await tools.CallAsync(Parse(parameters), default); throw new Exception("Invalid parameters accepted"); }
            catch (McpProtocolException ex) { Check(ex.ErrorCode == McpErrorCode.InvalidParams && dispatched == before, "strict_parameters_" + checks.Count); }
        }
        var defaultArgs = await tools.CallAsync(Parse("{\"name\":\"resdb_status\",\"_meta\":{\"fixture\":true}}"), default);
        Check(defaultArgs.IsError != true, "optional_arguments_and_metadata");
        int beforeCancel = dispatched;
        using (var cancel = new CancellationTokenSource())
        {
            cancel.Cancel();
            try { await tools.CallAsync(Parse("{\"name\":\"resdb_status\"}"), cancel.Token); throw new Exception("Cancellation ignored"); }
            catch (OperationCanceledException) { Check(dispatched == beforeCancel, "cancel_before_dispatch"); }
        }
        var faulty = new ResDbMcpTools((r, c) => throw new IOException("fixture-secret-physical-path"));
        try { await faulty.CallAsync(Parse("{\"name\":\"resdb_status\"}"), default); throw new Exception("Dispatch error ignored"); }
        catch (McpProtocolException ex) { Check(ex.ErrorCode == McpErrorCode.InternalError && !ex.ToString().Contains("fixture-secret"), "dispatch_error_sanitized"); }
        var overloaded = new ResDbMcpTools((r, c) => throw new ResDbScheduleException("queue_full"));
        try { await overloaded.CallAsync(Parse("{\"name\":\"resdb_status\"}"), default); throw new Exception("Overload ignored"); }
        catch (McpProtocolException ex) { Check((int)ex.ErrorCode == -32000 && ex.Message == "queue_full", "overload_code_preserved"); }
        var oversized = new ResDbMcpTools((r, c) => Task.FromResult(new ResDbQueryResponse { Status = new ResDbQueryStatus { IndexState = new string('x', 140000) } }));
        try { await oversized.CallAsync(Parse("{\"name\":\"resdb_status\"}"), default); throw new Exception("Oversized response accepted"); }
        catch (McpProtocolException ex) { Check((int)ex.ErrorCode == -32000 && ex.Message == "response_too_large", "output_bytes_bounded"); }
        var requests = new[] { Call(tools, "resdb_get_asset", "{\"guid\":\"" + A + "\"}"), Call(tools, "resdb_get_asset", "{\"guid\":\"" + B + "\"}") };
        var values = await Task.WhenAll(requests); Check(values[0].GetProperty("assets")[0].GetProperty("guid").GetString() == A && values[1].GetProperty("assets")[0].GetProperty("guid").GetString() == B, "concurrent_calls");
    }

    internal static void CreateDatabase(string path)
    {
        using (var db = Open(path, false))
        {
            db.Execute("CREATE TABLE assets (guid TEXT PRIMARY KEY, path TEXT UNIQUE, name TEXT, type TEXT, in_scope INTEGER)");
            db.Execute("CREATE TABLE dependencies (source_guid TEXT, target_guid TEXT, PRIMARY KEY(source_guid,target_guid))");
            db.Execute("CREATE TABLE unresolved_dependencies (source_guid TEXT, target_guid TEXT, PRIMARY KEY(source_guid,target_guid))");
            db.Execute("CREATE TABLE index_info (id INTEGER PRIMARY KEY, schema_version INTEGER, scope TEXT, updated_utc TEXT)");
            db.Execute("CREATE TABLE scan_policy (id INTEGER PRIMARY KEY, version INTEGER)");
            db.Execute("INSERT INTO index_info VALUES(1,2,'Assets','2026-11-30T00:00:00.0000000Z')");
            db.Execute("INSERT INTO scan_policy VALUES(1,2)");
            db.Execute("INSERT INTO assets VALUES(?,'Assets/Source.mat','Source','mat',1)", A);
            db.Execute("INSERT INTO assets VALUES(?,'Assets/Target.prefab','Target','prefab',1)", B);
            db.Execute("INSERT INTO assets VALUES(?,'Packages/com.example.fixture/Target.asset','Target','asset',0)", Package);
            db.Execute("INSERT INTO dependencies VALUES(?,?)", A, B); db.Execute("INSERT INTO dependencies VALUES(?,?)", A, Package);
            db.Execute("INSERT INTO unresolved_dependencies VALUES(?,?)", A, Missing);
        }
    }

    // Exercise the production HTTP server with short leases and synthetic query data.
    private static async Task<int> Serve(int port)
    {
        string token = Environment.GetEnvironmentVariable("RESDB_TOOL_TEST_TOKEN");
        if (string.IsNullOrEmpty(token)) throw new InvalidOperationException("Test credential required.");
        var server = new ResDbMcpHttpServer(port, token, "0.0.0", Dispatch,
            new ResDbScheduleLimits { Sessions = 4, SessionIdle = TimeSpan.FromSeconds(2), SweepInterval = TimeSpan.FromMilliseconds(20) });
        using (var sampling = new CancellationTokenSource())
        {
        Task sample = Task.Run(async () =>
        {
            while (!sampling.IsCancellationRequested)
            {
                if (server.ActiveHttpCount >= 4) File.WriteAllText(Path.Combine(Path.GetDirectoryName(database), "saturated.txt"), "observed");
                await Task.Delay(10);
            }
        });
        try
        {
            server.Start(); Console.WriteLine("READY"); Console.Out.Flush();
            await Task.Run(() => Console.ReadLine());
        }
        finally { sampling.Cancel(); await sample; await server.StopAsync(); }
        }
        Console.WriteLine("STOPPED"); return 0;
    }
}
