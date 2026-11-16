#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;
using P = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class Task186DiagnosticLosslessControls
{
    private const string Epoch = "fe977010-31b1-4d6a-a839-b86374100302";
    private static readonly ResourceBaseRunIdentity Binding = new("diagnostic-project", "diagnostic-instance", Hash("diagnostic-config"), Epoch);
    private sealed record ResourceInput(ResourceBaseQueryResult Expected, P.ReferenceDiagnostic[] ProviderDiagnostics);
    private sealed record TableDump(string Name, string[] Columns, object?[][] Rows);
    private sealed record CellChange(string Table, int Row, string Column, object? Before, object? After);

    internal static int Run(ProjectServicePaths paths)
    {
        var runId = Path.GetFileName(paths.RunRoot);
        var root = Path.Combine(paths.RunRoot, "task186-diagnostic-lossless-controls");
        paths.AssertOwned(root); Directory.CreateDirectory(root);
        using (File.Open(Path.Combine(root, "invocation.marker"), FileMode.CreateNew, FileAccess.Write)) { }
        using var control = Task182RunControl.FromEnvironment(runId, root);
        var inputs = new[] { Input("11111111111111111111111111111111", "Assets/Generated/Diagnostic.mat", 21, 2100000, "material-base-v1"),
            Input("22222222222222222222222222222222", "Assets/Generated/Diagnostic.anim", 74, 7400000, "animation-base-v1") };
        var expected = inputs.Select(input => input.Expected).ToArray();
        var ids = new[] { "DG01", "DG02", "DG03", "DG04" };
        var oldRoot = Path.GetFullPath(Environment.GetEnvironmentVariable("RESDB_TASK186_OLD_FIXTURE") ?? throw new InvalidOperationException("old_generated_fixture_missing"));
        var oldBefore = Tree(oldRoot);
        Task182Evidence.WriteNew(root, "plan.json", new { schema = "task186-diagnostic-lossless-controls-v1", run_id = runId,
            control_ids = ids, subitem_counts = new[] { 0, 7, 2, 6 }, expected, provider_inputs = inputs.Select(x => x.ProviderDiagnostics),
            run_identity = Binding, old_fixture = oldRoot, old_fixture_seals = oldBefore, old_version = 18601, new_version = 18602,
            native_version = 5, provider_calls = 0, real_sample_reads = 0, imported = 0 });
        var passed = new List<string>(); var observations = new List<object>(); var serial = 0;
        void Report(string? failure) => Task182Evidence.WriteNew(root, $"progress-{serial++:D2}.json", new {
            status = failure != null ? "FAILURE_STOP" : passed.Count == 4 ? "PASS" : "RUNNING", control_ids = ids,
            passed = passed.ToArray(), pending = ids.Skip(passed.Count).ToArray(), first_failure = failure, imported = 0, observations });
        void Pass(string id, object observation)
        {
            control.Token.ThrowIfCancellationRequested(); Require(ids[passed.Count] == id, "control_order");
            passed.Add(id); observations.Add(observation); Report(null);
        }
        Report(null);
        try
        {
            // The oracle above was built from independent explicit values, before either mapping call.
            foreach (var input in inputs)
                for (var i = 0; i < input.ProviderDiagnostics.Length; i++)
                {
                    var a = Task186MaterialBaseSnapshotQuery.ToBaseDiagnostic(input.ProviderDiagnostics[i], i, input.Expected.Identity.ResourceGuid);
                    var b = Task186AnimationBaseSnapshotQuery.ToBaseDiagnostic(input.ProviderDiagnostics[i], i, input.Expected.Identity.ResourceGuid);
                    Require(a == input.Expected.Diagnostics[i] && b == input.Expected.Diagnostics[i], "diagnostic_mapping_not_lossless");
                }
            var candidate = Path.Combine(root, "candidate.sqlite"); var publication = Path.Combine(root, "publication");
            WriteCandidate(candidate, expected, control.Token).GetAwaiter().GetResult();
            ResourceBaseSnapshot snapshot;
            using (var store = ResourceBaseSnapshotStore.OpenReadOnly(candidate))
            {
                snapshot = store.ReadSnapshot(Binding.ProjectId, Binding.InstanceId, Binding.ConfigHash);
                Require(snapshot.SchemaVersion == 18602 && snapshot.Results.All(x => !x.EnrichmentJobCreated) &&
                    snapshot.Facts.SequenceEqual(expected.SelectMany(x => x.Facts)) &&
                    snapshot.Diagnostics.SequenceEqual(expected.SelectMany(x => x.Diagnostics)) &&
                    snapshot.DeferredFields.SequenceEqual(expected.SelectMany(x => x.DeferredFields)), "snapshot_payload");
                new ResourceBaseSnapshotPublisher(publication).Publish(store, "g1", control.Token);
            }
            Task182Evidence.WriteNew(root, "candidate-snapshot.json", snapshot);
            var first = Query(publication, expected); var reopened = Query(publication, expected);
            Task182Evidence.WriteNew(root, "query-first.json", first); Task182Evidence.WriteNew(root, "query-reopened.json", reopened);
            Require(Json(first) == Json(reopened), "reopen_payload");
            using (var connection = Open(candidate, false))
            {
                using var command = connection.CreateCommand(); command.CommandText = "PRAGMA user_version;";
                Require((long)command.ExecuteScalar()! == 5, "native_version_changed");
            }
            Pass("DG01", new { status = "PASS", resources = 2, facts = 2, diagnostics = 8, deferred = 4,
                mapping_comparisons = 16, snapshot.LogicalContentSha256, native_version = 5, base_version = 18602 });

            var protectedTree = Tree(publication);
            using var held = new ResourceBaseSnapshotPublisher(publication).OpenActive(Binding.ProjectId, Binding.InstanceId, Binding.ConfigHash)
                ?? throw new InvalidDataException("held_query_missing");
            void Protect()
            {
                Require(Json(Tree(publication)) == Json(protectedTree), "original_publication_changed");
                foreach (var value in expected) Check(value, held.GetBase(value.Identity.ResourceGuid, value.Identity));
                _ = Query(publication, expected);
            }
            var mutations = new (string Column, object? Value)[] {
                ("raw_guid", null), ("raw_file_id", "1"), ("raw_serialized_type", "3"), ("document_index", 2L),
                ("document_class_id", 75L), ("document_anchor", 7400001L), ("document_stripped", 0L) };
            var mutationRows = new List<object>();
            foreach (var mutation in mutations)
            {
                control.Token.ThrowIfCancellationRequested();
                var copy = Path.Combine(root, "candidate-" + mutation.Column + ".sqlite"); File.Copy(candidate, copy);
                var before = Capture(copy); Mutate(copy, mutation.Column, mutation.Value);
                var changes = Changes(before, Capture(copy));
                Require(changes.Count == 1 && changes[0].Table == "resource_base_diagnostics" && changes[0].Column == mutation.Column, "mutation_not_single_field");
                string changedHash;
                using (var store = ResourceBaseSnapshotStore.OpenReadOnly(copy))
                {
                    changedHash = store.ComputeHash(); Require(changedHash != snapshot.LogicalContentSha256, "diagnostic_not_hashed");
                    Reject(() => store.ReadSnapshot(Binding.ProjectId, Binding.InstanceId, Binding.ConfigHash), "resource_base_logical_hash_invalid");
                    Reject(() => new ResourceBaseSnapshotPublisher(publication).Publish(store, "g2", control.Token), "resource_base_logical_hash_invalid");
                }
                Protect(); mutationRows.Add(new { status = "PASS", mutation.Column, changes, changed_hash = changedHash,
                    read_rejection = "resource_base_logical_hash_invalid", publish_rejection = "resource_base_logical_hash_invalid", original_g1_unchanged = true });
            }
            Task182Evidence.WriteNew(root, "dg02-candidate-mutations.json", mutationRows);
            Pass("DG02", new { status = "PASS", subitems = mutationRows });

            var publishedRows = new List<object>();
            foreach (var mutation in new (string Column, object Value)[] { ("raw_file_id", "001"), ("document_stripped", 0L) })
            {
                control.Token.ThrowIfCancellationRequested();
                var copyRoot = Path.Combine(root, "published-" + mutation.Column); CopyTree(publication, copyRoot);
                var db = Path.Combine(copyRoot, "generations", "g1", "resdb.sqlite");
                var before = Capture(db); Mutate(db, mutation.Column, mutation.Value);
                var changes = Changes(before, Capture(db));
                Require(changes.Count == 1 && changes[0].Column == mutation.Column, "published_mutation_not_single_field");
                Reject(() => { using var ignored = ResourceBaseQuerySession.Open(db, "g1", Binding.ProjectId, Binding.InstanceId, Binding.ConfigHash); }, "resource_base_logical_hash_invalid");
                Reject(() => { using var ignored = new ResourceBaseSnapshotPublisher(copyRoot).OpenActive(Binding.ProjectId, Binding.InstanceId, Binding.ConfigHash); }, "resource_base_active_hash_invalid");
                Protect(); publishedRows.Add(new { status = "PASS", mutation.Column, changes, direct_rejection = "resource_base_logical_hash_invalid",
                    active_rejection = "resource_base_active_hash_invalid", original_g1_unchanged = true });
            }
            Task182Evidence.WriteNew(root, "dg03-published-mutations.json", publishedRows);
            Pass("DG03", new { status = "PASS", subitems = publishedRows });

            var oldRows = new List<object>();
            using (var store = ResourceBaseSnapshotStore.OpenReadOnly(Path.Combine(oldRoot, "candidate.sqlite")))
            {
                Reject(() => store.ReadSnapshot("animation-control-project", "animation-control-instance", Hash("animation-control-config")), "resource_base_schema_version_unsupported");
                oldRows.Add(new { id = "old-store", rejection = "resource_base_schema_version_unsupported" });
                Reject(() => new ResourceBaseSnapshotPublisher(publication).Publish(store, "g2", control.Token), "resource_base_schema_version_unsupported");
                oldRows.Add(new { id = "old-publish", rejection = "resource_base_schema_version_unsupported" });
            }
            Reject(() => { using var ignored = new ResourceBaseSnapshotPublisher(Path.Combine(oldRoot, "publication")).OpenActive(
                "animation-control-project", "animation-control-instance", Hash("animation-control-config")); }, "resource_base_active_schema_invalid");
            oldRows.Add(new { id = "old-active", rejection = "resource_base_active_schema_invalid" });
            foreach (var schemaMutation in new[] { "header-version", "payload-schema" })
            {
                var copy = Path.Combine(root, schemaMutation + ".sqlite"); File.Copy(candidate, copy);
                using (var connection = Open(copy, true))
                {
                    using var command = connection.CreateCommand();
                    command.CommandText = schemaMutation == "header-version"
                        ? "PRAGMA ignore_check_constraints=ON; UPDATE resource_base_snapshot SET schema_version=18601;"
                        : "UPDATE resource_base_snapshot SET payload_schema='task186-base-payload-dev-v1';";
                    command.ExecuteNonQuery();
                }
                using var store = ResourceBaseSnapshotStore.OpenReadOnly(copy);
                Reject(() => store.ReadSnapshot(Binding.ProjectId, Binding.InstanceId, Binding.ConfigHash), "resource_base_schema_version_unsupported");
                Reject(() => store.ComputeHash(), "resource_base_schema_version_unsupported");
                oldRows.Add(new { id = schemaMutation, rejection = "resource_base_schema_version_unsupported" });
            }
            var wireIdentity = new ExternalQueryWireIdentity(Epoch, Hash("instance"), Hash("config"));
            var published = new PublishedGeneration("g1", ResourceBaseSchema.StagingSchema, "valid_complete", snapshot.LogicalContentSha256,
                HashFile(candidate), new FileInfo(candidate).Length, Path.Combine(publication, "generations", "g1"), candidate,
                Path.Combine(publication, "generations", "g1", "generation.json"), Path.Combine(publication, "active-generation.json"), false,
                ResourceBaseSchema.CoverageSchema, ResourceBaseSchema.ActiveSchema);
            Reject(() => { using var ignored = ExternalGenerationQuerySession.Open(wireIdentity, published, control.Token); }, "legacy_query_entry_retired_for_task186_base");
            oldRows.Add(new { id = "legacy-v2", rejection = "legacy_query_entry_retired_for_task186_base" });
            Protect(); Require(Json(Tree(oldRoot)) == Json(oldBefore), "old_fixture_modified");
            Task182Evidence.WriteNew(root, "dg04-schema-rejections.json", oldRows);
            Pass("DG04", new { status = "PASS", subitems = oldRows, old_fixture_unchanged = true, original_g1_unchanged = true });
            Task182Evidence.WriteNew(root, "receipt.json", new { status = "PASS", run_id = runId, control_ids = ids, total = 4, passed = 4,
                pending = Array.Empty<string>(), first_failure = (string?)null, imported = 0, real_sample_reads = 0, provider_calls = 0,
                source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256") });
            return 0;
        }
        catch (Exception error) { Report(error.GetType().FullName + ":" + error.Message); throw; }
    }

    private static ResourceInput Input(string guid, string path, long classId, long anchor, string strategy)
    {
        var identity = new ResourceBaseIdentity(guid, path, Hash(path), Epoch, strategy, "resdb-base-facts-v1", "resdb-enrichment-facts-v1");
        // No mapping helper is used to build these independent expected values.
        var diagnostics = new[] {
            new ResourceBaseDiagnostic(guid, 0, "null_reference", "serialized_reference", path, 0, classId, anchor, false, "root.null", 3, 5, null, null, null),
            new ResourceBaseDiagnostic(guid, 1, "local_reference_ignored", "serialized_reference", path, 1, classId, anchor, true, "root.signed", 4, 6, new string('0',32), "+001", "+003"),
            new ResourceBaseDiagnostic(guid, 2, "local_reference_ignored", "serialized_reference", path, 2, classId, anchor, false, "root.negative", 5, 7, null, "-0002", "0003"),
            new ResourceBaseDiagnostic(guid, 3, "null_reference", "serialized_reference", path, 3, classId, anchor, true, "root.zero", 6, 8, new string('0',32), "0", null) };
        var provider = new[] {
            new P.ReferenceDiagnostic("null_reference", P.ReferenceRelation.SerializedReference, path, new(0,classId,anchor,false), "root.null", 3,5,null,null,null),
            new P.ReferenceDiagnostic("local_reference_ignored", P.ReferenceRelation.SerializedReference, path, new(1,classId,anchor,true), "root.signed", 4,6,new string('0',32),"+001","+003"),
            new P.ReferenceDiagnostic("local_reference_ignored", P.ReferenceRelation.SerializedReference, path, new(2,classId,anchor,false), "root.negative", 5,7,null,"-0002","0003"),
            new P.ReferenceDiagnostic("null_reference", P.ReferenceRelation.SerializedReference, path, new(3,classId,anchor,true), "root.zero", 6,8,new string('0',32),"0",null) };
        var fact = new ResourceBaseFact(guid, 0, "cccccccccccccccccccccccccccccccc", "SerializedReference", "unresolved", path,
            "unity_yaml_v1", 0, classId, anchor, false, "root.reference", 1, 1, 11500000, 3, null, null, null);
        var fields = new[] { new ResourceBaseDeferredField(guid, 0, "root.deferred-a"), new ResourceBaseDeferredField(guid, 1, "root.deferred-b") };
        return new(new(ResourceBaseSchema.QuerySchema, ResourceBaseSchema.ScopeKind, "g1", identity, "Complete", "complete",
            new[] { fact }, diagnostics, fields, identity), provider);
    }

    private static async Task WriteCandidate(string path, IReadOnlyList<ResourceBaseQueryResult> expected, CancellationToken token)
    {
        await using var writer = new SingleWriterFactAggregator(path, new(128, 8, new(16,65536), new(16,65536)), cancellationToken: token,
            coverageSchema: ResourceBaseSchema.CoverageSchema, batchFillSettings: AggregatorBatchFillSettings.Default,
            producerBatchSettings: AggregatorProducerBatchSettings.Default, resourceBaseRunIdentity: Binding);
        foreach (var resource in expected)
        {
            var i = resource.Identity;
            await writer.PublishAsync(new AssetIdentityAccepted(new(i.ResourceGuid, i.LogicalPath,
                i.LogicalPath.EndsWith(".mat", StringComparison.Ordinal) ? "Material" : "AnimationClip", AssetNodeKind.Structured,
                OutgoingCoverageKind.Structured, Hash("generated-meta"), i.SourceHash, SourceEvidenceKinds.ContentSha256V1, i.SourceHash, 123)), token);
            await writer.PublishAsync(new ResourceBaseExpectedMessage(new(i)), token);
        }
        await writer.PublishAsync(new CandidateCatalogCompleted(2,0,0,0), token);
        foreach (var resource in expected)
        {
            var i = resource.Identity; var attempt = "dg-generated-" + i.ResourceGuid; var fact = resource.Facts.Single();
            await writer.PublishAsync(new ProviderFileStarted(attempt, i.LogicalPath, i.ResourceGuid, "unity_yaml_v1", "generated-registry-v1"), token);
            var input = new ReferenceFactInput(i.ResourceGuid, fact.TargetGuid, ReferenceRelation.SerializedReference,
                new(i.LogicalPath, "unity_yaml_v1", new(0,fact.DocumentClassId!.Value,fact.DocumentAnchor!.Value,false), fact.FieldPath,
                    fact.SourceLine, fact.SourceColumn, fact.TargetFileId, fact.SerializedType, null));
            var batch = FactBatchInput.Create(0, new[] { input });
            await writer.PublishAsync(new FactBatchProduced(attempt, i.LogicalPath, batch), token);
            await writer.PublishAsync(new ProviderFileCompleted(attempt, i.LogicalPath, 1, 1, batch.SerializedByteCount, new(1,123,4)), token);
            await writer.PublishAsync(new ResourceBaseResultMessage(new(i,"Complete","complete",true,false,1,4,2,i,attempt,"completed")), token);
            await writer.PublishAsync(new ResourceBaseFactMessage(fact), token);
            foreach (var diagnostic in resource.Diagnostics.Reverse()) await writer.PublishAsync(new ResourceBaseDiagnosticMessage(diagnostic), token);
            foreach (var field in resource.DeferredFields.Reverse()) await writer.PublishAsync(new ResourceBaseDeferredMessage(field), token);
        }
        await writer.CompleteAsync();
    }

    private static ResourceBaseQueryResult[] Query(string root, IReadOnlyList<ResourceBaseQueryResult> expected)
    {
        using var session = new ResourceBaseSnapshotPublisher(root).OpenActive(Binding.ProjectId, Binding.InstanceId, Binding.ConfigHash)
            ?? throw new InvalidDataException("query_missing");
        return expected.Select(value => { var actual = session.GetBase(value.Identity.ResourceGuid, value.Identity); Check(value, actual); return actual; }).ToArray();
    }
    private static void Check(ResourceBaseQueryResult expected, ResourceBaseQueryResult actual) =>
        Require(Task185SealedAnimationComparison.FirstDifference(expected, actual, "DiagnosticQuery") == null, "query_full_payload_mismatch");
    private static SqliteConnection Open(string path, bool writable)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource=path,
            Mode=writable ? SqliteOpenMode.ReadWrite : SqliteOpenMode.ReadOnly, Pooling=false }.ToString());
        connection.Open(); return connection;
    }
    private static void Mutate(string path, string column, object? value)
    {
        using var connection = Open(path,true); using var command = connection.CreateCommand();
        command.CommandText = "UPDATE resource_base_diagnostics SET " + column + "=$v WHERE resource_guid='22222222222222222222222222222222' AND ordinal=1;";
        command.Parameters.AddWithValue("$v", value ?? DBNull.Value); Require(command.ExecuteNonQuery() == 1, "mutation_row_count");
    }
    private static TableDump[] Capture(string path)
    {
        using var connection = Open(path,false); using var tables = connection.CreateCommand();
        tables.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name;";
        var names = new List<string>(); using (var reader = tables.ExecuteReader()) while (reader.Read()) names.Add(reader.GetString(0));
        return names.Select(name => {
            var quoted = "\"" + name.Replace("\"","\"\"") + "\"";
            using var shape = connection.CreateCommand(); shape.CommandText = "SELECT * FROM " + quoted + " LIMIT 0;";
            int count; using (var shapeReader = shape.ExecuteReader()) count = shapeReader.FieldCount;
            using var command = connection.CreateCommand(); command.CommandText = "SELECT * FROM " + quoted +
                " ORDER BY " + string.Join(",", Enumerable.Range(1, count)) + ";";
            using var reader = command.ExecuteReader(); var columns = Enumerable.Range(0,reader.FieldCount).Select(reader.GetName).ToArray();
            var rows = new List<object?[]>(); while (reader.Read()) rows.Add(Enumerable.Range(0,reader.FieldCount).Select(i => reader.IsDBNull(i) ? null : reader.GetValue(i)).ToArray());
            return new TableDump(name,columns,rows.ToArray()); }).ToArray();
    }
    private static List<CellChange> Changes(TableDump[] before, TableDump[] after)
    {
        Require(before.Select(x=>x.Name).SequenceEqual(after.Select(x=>x.Name)), "table_list_changed"); var changes = new List<CellChange>();
        for (var t=0;t<before.Length;t++)
        {
            var a=before[t]; var b=after[t]; Require(a.Columns.SequenceEqual(b.Columns) && a.Rows.Length==b.Rows.Length,"table_shape_changed");
            for(var r=0;r<a.Rows.Length;r++) for(var c=0;c<a.Columns.Length;c++)
                if(Json(a.Rows[r][c])!=Json(b.Rows[r][c])) changes.Add(new(a.Name,r,a.Columns[c],a.Rows[r][c],b.Rows[r][c]));
        }
        return changes;
    }
    private static SortedDictionary<string,string> Tree(string root) => new(Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories)
        .ToDictionary(path=>Path.GetRelativePath(root,path).Replace('\\','/'),HashFile),StringComparer.Ordinal);
    private static void CopyTree(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach(var path in Directory.EnumerateFiles(source,"*",SearchOption.AllDirectories))
        { var target=Path.Combine(destination,Path.GetRelativePath(source,path)); Directory.CreateDirectory(Path.GetDirectoryName(target)!); File.Copy(path,target); }
    }
    private static void Reject(Action action, string reason)
    { try { action(); } catch(InvalidDataException error) when(error.Message==reason) { return; } throw new InvalidDataException("expected_rejection_missing:"+reason); }
    private static string Json(object? value) => JsonSerializer.Serialize(value);
    private static void Require(bool value,string code) { if(!value) throw new InvalidDataException(code); }
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    private static string HashFile(string path) { using var file=File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant(); }
}
#endif
