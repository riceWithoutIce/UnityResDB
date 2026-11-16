#if RESDB_PROVIDER_VALIDATION_HARNESS
using Microsoft.Data.Sqlite;
using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

internal static class Task186BaseSnapshotContractTests
{
    private const string ProjectId = "task186-generated-project";
    private const string InstanceId = "task186-generated-instance";
    private const string ConfigHash = "0000000000000000000000000000000000000000000000000000000000000000";
    private const string Epoch = "task186-build-epoch";

    private sealed record BehaviorNegative(string Id, string ChangedField, string ExpectedRejection,
        ResourceBaseResult? BaselineResult, ResourceBaseResult? IncomingResult, IReadOnlyList<AggregatorMessage> Messages);

    internal static int RunBehaviorControls(ProjectServicePaths paths)
    {
        paths.AssertOwned(paths.RunRoot);
        Directory.CreateDirectory(paths.RunRoot);
        var evidence = Environment.GetEnvironmentVariable("RESDB_TASK186_BASE_EVIDENCE")
            ?? throw new InvalidOperationException("task186_behavior_evidence_required");
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, WriteIndented = true };
        var ids = Enumerable.Range(1, 10).Select(value => "B" + value.ToString("D2")).ToArray();
        var subIds = new[] { "B03-a", "B03-b", "B03-c", "B05-guid", "B05-path" };
        var a = Identity("66666666666666666666666666666666");
        var b = Identity("88888888888888888888888888888888");
        ResourceBaseDiagnostic Diagnostic(ResourceBaseIdentity identity, int ordinal) => new(identity.ResourceGuid, ordinal,
            "generated-diagnostic-" + ordinal, "SerializedReference", identity.LogicalPath, ordinal, 74, 7400000, false,
            "diagnostic-" + ordinal, ordinal == 0 ? 4 : null, ordinal == 0 ? 2 : null,
            ordinal == 0 ? "7" : null, ordinal == 0 ? "2800000" : null, ordinal == 0 ? "3" : null);
        ResourceBaseDeferredField[] Fields(ResourceBaseIdentity identity) => new[] {
            new ResourceBaseDeferredField(identity.ResourceGuid, 0, "animation-curves"),
            new ResourceBaseDeferredField(identity.ResourceGuid, 1, "animation-events") };
        var normal = new[] {
            new ResourceBaseQueryResult(ResourceBaseSchema.QuerySchema, ResourceBaseSchema.ScopeKind, "g1", a, "Complete", "complete",
                new[] {
                    Fact(a, 0, "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "field-zero") with {
                        DocumentIndex=0, DocumentClassId=74, DocumentAnchor=7400000, DocumentStripped=false,
                        TargetFileId=2800000, MetaFirstType="Texture2D", MetaFirstAssembly="UnityEngine.CoreModule", MetaFirstName="<NULL>" },
                    Fact(a, 1, "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "field-one") with {
                        DocumentIndex=1, DocumentClassId=74, DocumentAnchor=7400001, DocumentStripped=true },
                    Fact(a, 2, "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "field-two") with { SerializedType=null } },
                new[] { Diagnostic(a, 0), Diagnostic(a, 1) }, Fields(a), a),
            new ResourceBaseQueryResult(ResourceBaseSchema.QuerySchema, ResourceBaseSchema.ScopeKind, "g1", b, "Complete", "complete",
                new[] { Fact(b, 0, "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "other-zero"),
                    Fact(b, 1, "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "other-one") with {
                        SourceLine=12, SourceColumn=3, TargetFileId=-42, SerializedType=0, MetaFirstName="generated-name" } },
                new[] { Diagnostic(b, 0), Diagnostic(b, 1) }, Fields(b), b) };
        var zero = new[] { "11111111111111111111111111111111", "22222222222222222222222222222222", "33333333333333333333333333333333" }
            .Select((guid, index) => {
                var identity = Identity(guid);
                return new ResourceBaseQueryResult(ResourceBaseSchema.QuerySchema, ResourceBaseSchema.ScopeKind, "g1", identity,
                    "Complete", "complete", Array.Empty<ResourceBaseFact>(), new[] { Diagnostic(identity, 0), Diagnostic(identity, 1) },
                    index == 2 ? Fields(identity) : Array.Empty<ResourceBaseDeferredField>(), index == 0 ? null : identity);
            }).ToArray();
        var baseline = LifecycleMessages(normal);
        var baselineResult = baseline.OfType<ResourceBaseResultMessage>().First().Value;
        var negatives = new List<BehaviorNegative> {
            new("B04", "remove-one-result", "resource_base_not_valid_complete", baselineResult, null,
                baseline.Where(message => message is not ResourceBaseResultMessage result || result.Value.Identity != a).ToArray()) };
        var outside = Result(Identity("99999999999999999999999999999999"));
        negatives.Add(new("B06", "out-of-scope-result", "resource_base_result_identity_mismatch", null, outside,
            baseline.Append(new ResourceBaseResultMessage(outside)).ToArray()));
        foreach (var pair in new[] { ("B07", "Unsupported"), ("B08", "Incomplete"), ("B09", "Invalid"), ("B10", "Complete") })
        {
            var incoming = pair.Item1 == "B10" ? baselineResult with { CanCommit=false } : baselineResult with { Status=pair.Item2 };
            negatives.Add(new(pair.Item1, pair.Item1 == "B10" ? "CanCommit" : "Status", "resource_base_not_valid_complete",
                baselineResult, incoming, baseline.Select(message => message is ResourceBaseResultMessage result && result.Value.Identity == a
                    ? result with { Value=incoming } : message).ToArray()));
        }
        var uniqueInputs = new[] {
            new { id="B05-guid", baseline=a, incoming=a with { LogicalPath="Assets/Generated/other.anim" }, extended_code=1555, column="resource_base_expected.resource_guid" },
            new { id="B05-path", baseline=a, incoming=a with { ResourceGuid=b.ResourceGuid }, extended_code=2067, column="resource_base_expected.logical_path" } };
        object[] Messages(IReadOnlyList<AggregatorMessage> messages) => messages.Select(message => (object)new {
            type=message.GetType().Name, payload=JsonSerializer.SerializeToElement(message, message.GetType(), options) }).ToArray();
        var plan = new {
            schema="task186-base-behavior-plan-v1", control_ids=ids, subcontrol_ids=subIds,
            normal_expected=normal, zero_expected=zero, baseline_messages=Messages(baseline), zero_messages=Messages(LifecycleMessages(zero)),
            negatives=negatives.Select(input => new { input.Id, input.ChangedField, input.ExpectedRejection,
                input.BaselineResult, input.IncomingResult, messages=Messages(input.Messages) }), uniqueness_inputs=uniqueInputs,
            publication_rejection="resource_base_hash_missing", max_resources=3, max_facts=5, max_messages=64,
            child_process_count=0, imported=0, stop_on_first_unexpected_failure=true,
            source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256") };
        var planJson = JsonSerializer.Serialize(plan, options);
        File.WriteAllText(Path.Combine(paths.RunRoot, "behavior-plan.json"), planJson);
        File.WriteAllText(Path.Combine(evidence, "behavior-plan.json"), planJson);
        var rows = new List<object>();
        var completedSubIds = new List<string>();
        void Report(string? failure)
        {
            var json = JsonSerializer.Serialize(new {
                schema="task186-base-behavior-controls-v1", control_ids=ids, total=10, passed=rows.Count, imported=0,
                pending=ids.Skip(rows.Count).ToArray(), first_failure=failure, controls=rows, subcontrol_ids=subIds,
                completed_subcontrol_ids=completedSubIds, plan_sha256=HashFile(Path.Combine(evidence, "behavior-plan.json")),
                source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256") }, options);
            File.WriteAllText(Path.Combine(paths.RunRoot, "task186-base-behavior-controls.json"), json);
            File.WriteAllText(Path.Combine(evidence, "task186-base-behavior-controls.json"), json);
        }
        Report(null);
        foreach (var id in ids)
        {
            try
            {
                object detail;
                var root = paths.CreateCaseRoot("behavior-" + id.ToLowerInvariant());
                var candidate = Path.Combine(root, "candidate.sqlite");
                if (id == "B01")
                {
                    CreateLifecycleCandidate(candidate, normal);
                    ResourceBaseSnapshot snapshot;
                    using (var store=ResourceBaseSnapshotStore.OpenReadOnly(candidate)) snapshot=store.ReadSnapshot(ProjectId,InstanceId,ConfigHash);
                    AssertBehaviorSnapshot(snapshot, normal);
                    var publication=Path.Combine(root,"publication");
                    using var unavailable=new ResourceBaseSnapshotPublisher(publication).OpenActive(ProjectId,InstanceId,ConfigHash);
                    var tree=BehaviorTree(publication);
                    if(unavailable is not null || tree.Length!=0) throw new InvalidDataException("behavior_unpublished_candidate_visible");
                    detail=new { expected=normal, snapshot, active_unavailable=true, publication_entries=tree };
                }
                else if (id is "B02" or "B03")
                {
                    var expected=id=="B02"?normal:zero;
                    detail=BehaviorRoundTrip(root, expected);
                    if(id=="B03") completedSubIds.AddRange(new[]{"B03-a","B03-b","B03-c"});
                }
                else if (id == "B05")
                {
                    var subcontrols=new List<object>();
                    foreach(var input in uniqueInputs)
                    {
                        var subRoot=Path.Combine(root,input.id); Directory.CreateDirectory(subRoot);
                        var path=Path.Combine(subRoot,"candidate.sqlite");
                        string error; int extended;
                        using(var store=new ResourceBaseSnapshotStore(path,ProjectId,InstanceId,ConfigHash,Epoch))
                        {
                            store.AddExpected(new(input.baseline));
                            try { store.AddExpected(new(input.incoming)); throw new InvalidDataException("behavior_uniqueness_not_enforced"); }
                            catch(SqliteException exception) when(exception.SqliteErrorCode==19 && exception.SqliteExtendedErrorCode==input.extended_code &&
                                exception.Message.Contains("UNIQUE constraint failed: "+input.column,StringComparison.Ordinal))
                            { error=exception.Message; extended=exception.SqliteExtendedErrorCode; }
                            RequireQueryRejection<InvalidDataException>(()=>store.Complete(ProjectId,InstanceId,ConfigHash),"resource_base_not_valid_complete");
                        }
                        using(var connection=OpenLifecycleConnection(path))
                        {
                            using var command=connection.CreateCommand();
                            command.CommandText="SELECT (SELECT COUNT(*) FROM resource_base_expected),expected_count,(SELECT resource_guid FROM resource_base_expected),(SELECT logical_path FROM resource_base_expected) FROM resource_base_snapshot";
                            using var reader=command.ExecuteReader();
                            if(!reader.Read()||reader.GetInt64(0)!=1||reader.GetInt64(1)!=1||reader.GetString(2)!=a.ResourceGuid||reader.GetString(3)!=a.LogicalPath)
                                throw new InvalidDataException("behavior_unique_partial_insert");
                        }
                        var isolation=BehaviorIsolation(subRoot,path,normal);
                        subcontrols.Add(new { input.id, passed=true, input.baseline, input.incoming, sqlite_error_code=19,
                            sqlite_extended_error_code=extended, constraint_column=input.column, rejection=error, expected_count=1,
                            completion_rejection="resource_base_not_valid_complete", isolation });
                        completedSubIds.Add(input.id); Report(null);
                    }
                    detail=new { subcontrols };
                }
                else
                {
                    var input=negatives.Single(value=>value.Id==id);
                    var changed=input.BaselineResult is not null && input.IncomingResult is not null
                        ? typeof(ResourceBaseResult).GetProperties().Where(property=>!Equals(property.GetValue(input.BaselineResult),property.GetValue(input.IncomingResult)))
                            .Select(property=>property.Name).ToArray() : Array.Empty<string>();
                    if(id is "B07" or "B08" or "B09" or "B10" && !changed.SequenceEqual(new[]{input.ChangedField}))
                        throw new InvalidDataException("behavior_negative_not_single_field");
                    var rejection=RequireLifecycleRejection(()=>ExecuteLifecycleMessages(candidate,input.Messages),input.ExpectedRejection);
                    var persisted=ReadBehaviorPayload(candidate);
                    if(id!="B06")
                    {
                        var expectedResults=input.Messages.OfType<ResourceBaseResultMessage>().Select(message=>message.Value).OrderBy(result=>result.Identity.ResourceGuid,StringComparer.Ordinal);
                        var expectedFacts=normal.SelectMany(resource=>resource.Facts).OrderBy(fact=>fact.ResourceGuid,StringComparer.Ordinal).ThenBy(fact=>fact.Ordinal);
                        if(!persisted.Results.SequenceEqual(expectedResults)||!persisted.Facts.SequenceEqual(expectedFacts))
                            throw new InvalidDataException("behavior_negative_persisted_payload_mismatch");
                    }
                    detail=new { input.ChangedField, changed_fields=changed, input.BaselineResult, input.IncomingResult,
                        rejection, actual_results=persisted.Results, observed_facts=persisted.Facts, isolation=BehaviorIsolation(root,candidate,normal) };
                }
                rows.Add(new { id, passed=true, detail }); Report(null);
            }
            catch(Exception exception) { Report(id+": "+exception.GetType().Name+": "+exception.Message); throw; }
        }
        return 0;
    }

    private static void AssertBehaviorSnapshot(ResourceBaseSnapshot snapshot, IReadOnlyList<ResourceBaseQueryResult> expected)
    {
        var ordered=expected.OrderBy(resource=>resource.Identity.ResourceGuid,StringComparer.Ordinal).ToArray();
        if(snapshot.SchemaVersion!=ResourceBaseSchema.UserVersion || snapshot.ProjectId!=ProjectId || snapshot.InstanceId!=InstanceId ||
            snapshot.ConfigHash!=ConfigHash || snapshot.BuildEpoch!=Epoch || snapshot.WatermarkState!="not_observed" ||
            snapshot.ScopeKind!=ResourceBaseSchema.ScopeKind || snapshot.CandidateStatus!="valid_complete" || snapshot.LogicalContentSha256.Length!=64 ||
            !snapshot.Expected.Select(value=>value.Identity).SequenceEqual(ordered.Select(value=>value.Identity)) ||
            !snapshot.Results.SequenceEqual(ordered.Select(value=>Result(value.Identity,facts:value.Facts.Count,diagnostics:value.Diagnostics.Count,
                deferred:value.DeferredFields.Count,hasDescriptor:value.DescriptorIdentity is not null))) ||
            !snapshot.Facts.SequenceEqual(ordered.SelectMany(value=>value.Facts)) ||
            !snapshot.Diagnostics.SequenceEqual(ordered.SelectMany(value=>value.Diagnostics)) ||
            !snapshot.DeferredFields.SequenceEqual(ordered.SelectMany(value=>value.DeferredFields)))
            throw new InvalidDataException("behavior_snapshot_payload_mismatch");
    }

    private static object BehaviorRoundTrip(string root, ResourceBaseQueryResult[] expected)
    {
        var candidate=Path.Combine(root,"candidate.sqlite"); var publication=Path.Combine(root,"publication");
        CreateLifecycleCandidate(candidate,expected);
        ResourceBaseSnapshot candidateSnapshot;
        using(var store=ResourceBaseSnapshotStore.OpenReadOnly(candidate))
        {
            candidateSnapshot=store.ReadSnapshot(ProjectId,InstanceId,ConfigHash); AssertBehaviorSnapshot(candidateSnapshot,expected);
            new ResourceBaseSnapshotPublisher(publication).Publish(store,"g1");
        }
        ResourceBaseSnapshot publishedSnapshot;
        using(var store=ResourceBaseSnapshotStore.OpenReadOnly(Path.Combine(publication,"generations","g1","resdb.sqlite")))
        { publishedSnapshot=store.ReadSnapshot(ProjectId,InstanceId,ConfigHash); AssertBehaviorSnapshot(publishedSnapshot,expected); }
        if(publishedSnapshot.LogicalContentSha256!=candidateSnapshot.LogicalContentSha256)throw new InvalidDataException("behavior_copy_hash_changed");
        ResourceBaseQueryResult[] first;
        using(var query=OpenQuery(publication)) first=expected.Select(resource=>AssertIdentityPayload(query,resource)).ToArray();
        ResourceBaseQueryResult[] reopened;
        using(var query=OpenQuery(publication)) reopened=expected.Select(resource=>AssertIdentityPayload(query,resource)).ToArray();
        var zeroSubcontrols=expected.Where(resource=>resource.Facts.Count==0).Select((resource,index)=>new {
            id="B03-"+(char)('a'+index),passed=true,expected=resource,actual=reopened[index] }).ToArray();
        return new { expected, candidate_snapshot=candidateSnapshot, published_snapshot=publishedSnapshot,
            first_actual=first,reopened_actual=reopened,subcontrols=zeroSubcontrols };
    }

    private sealed record BehaviorTreeEntry(string Path, string? Sha256);
    private static BehaviorTreeEntry[] BehaviorTree(string root) => Directory.EnumerateFileSystemEntries(root,"*",SearchOption.AllDirectories)
        .OrderBy(path=>path,StringComparer.Ordinal).Select(path=>new BehaviorTreeEntry(System.IO.Path.GetRelativePath(root,path).Replace('\\','/'),
            File.Exists(path)?HashFile(path):null)).ToArray();

    private static object BehaviorIsolation(string root, string candidate, ResourceBaseQueryResult[] normal)
    {
        string state; bool hashMissing;
        using(var connection=OpenLifecycleConnection(candidate))
        {
            using var command=connection.CreateCommand();command.CommandText="SELECT candidate_status,logical_content_sha256 FROM resource_base_snapshot";
            using var reader=command.ExecuteReader();if(!reader.Read())throw new InvalidDataException("behavior_header_missing");
            state=reader.GetString(0);hashMissing=reader.IsDBNull(1);
            if(state=="valid_complete"||!hashMissing)throw new InvalidDataException("behavior_rejected_candidate_sealed");
        }
        var emptyRoot=Path.Combine(root,"empty-publication");var emptyPublisher=new ResourceBaseSnapshotPublisher(emptyRoot);
        string emptyRejection;
        using(var store=ResourceBaseSnapshotStore.OpenReadOnly(candidate))emptyRejection=RequireQueryRejection<InvalidDataException>(
            ()=>emptyPublisher.Publish(store,"g2"),"resource_base_hash_missing");
        using(var query=emptyPublisher.OpenActive(ProjectId,InstanceId,ConfigHash))
            if(query is not null)throw new InvalidDataException("behavior_failed_candidate_active");
        var emptyTree=BehaviorTree(emptyRoot);if(emptyTree.Length!=0)throw new InvalidDataException("behavior_failed_publication_side_effect");
        var guardRoot=Path.Combine(root,"guard");Directory.CreateDirectory(guardRoot);
        var guardCandidate=Path.Combine(guardRoot,"candidate.sqlite");var publication=Path.Combine(guardRoot,"publication");
        CreateLifecycleCandidate(guardCandidate,normal);
        var publisher=new ResourceBaseSnapshotPublisher(publication);
        using(var store=ResourceBaseSnapshotStore.OpenReadOnly(guardCandidate))publisher.Publish(store,"g1");
        var before=BehaviorTree(publication);
        ResourceBaseQueryResult[] heldActual;
        string activeRejection;
        using(var held=OpenQuery(publication))
        {
            foreach(var resource in normal)AssertIdentityPayload(held,resource);
            using(var store=ResourceBaseSnapshotStore.OpenReadOnly(candidate))activeRejection=RequireQueryRejection<InvalidDataException>(
                ()=>publisher.Publish(store,"g2"),"resource_base_hash_missing");
            heldActual=normal.Select(resource=>AssertIdentityPayload(held,resource)).ToArray();
        }
        ResourceBaseQueryResult[] reopenedActual;
        using(var query=OpenQuery(publication))reopenedActual=normal.Select(resource=>AssertIdentityPayload(query,resource)).ToArray();
        var after=BehaviorTree(publication);
        if(!before.SequenceEqual(after)||ReadActiveGeneration(publication)!="g1")throw new InvalidDataException("behavior_g1_changed");
        return new { candidate_status=state,hash_missing=hashMissing,empty_rejection=emptyRejection,active_rejection=activeRejection,
            empty_active_unavailable=true,empty_entries=emptyTree,active_before="g1",active_after="g1",before_entries=before,after_entries=after,
            expected=normal,held_actual=heldActual,reopened_actual=reopenedActual };
    }

    private sealed record BehaviorPersisted(ResourceBaseResult[] Results, ResourceBaseFact[] Facts);
    private static BehaviorPersisted ReadBehaviorPayload(string path)
    {
        using var connection=OpenLifecycleConnection(path);
        var results=new List<ResourceBaseResult>();var facts=new List<ResourceBaseFact>();
        long? Long(SqliteDataReader row,int index)=>row.IsDBNull(index)?null:row.GetInt64(index);
        int? Int(SqliteDataReader row,int index)=>row.IsDBNull(index)?null:row.GetInt32(index);
        string? Str(SqliteDataReader row,int index)=>row.IsDBNull(index)?null:row.GetString(index);
        ResourceBaseIdentity IdentityAt(SqliteDataReader row,int offset)=>new(row.GetString(offset),row.GetString(offset+1),row.GetString(offset+2),
            row.GetString(offset+3),row.GetString(offset+4),row.GetString(offset+5),row.GetString(offset+6));
        using(var command=connection.CreateCommand())
        {
            command.CommandText="SELECT resource_guid,logical_path,source_hash,build_epoch,strategy_version,base_schema_version,enrichment_schema_version,status,reason,can_commit,enrichment_job_created,fact_count,diagnostic_count,deferred_count,descriptor_resource_guid,descriptor_logical_path,descriptor_source_hash,descriptor_build_epoch,descriptor_strategy_version,descriptor_base_schema_version,descriptor_enrichment_schema_version,attempt_id,attempt_state FROM resource_base_results ORDER BY resource_guid";
            using var row=command.ExecuteReader();while(row.Read())results.Add(new(IdentityAt(row,0),row.GetString(7),row.GetString(8),row.GetInt32(9)!=0,
                row.GetInt32(10)!=0,row.GetInt32(11),row.GetInt32(12),row.GetInt32(13),row.IsDBNull(14)?null:IdentityAt(row,14),Str(row,21),Str(row,22)));
        }
        using(var command=connection.CreateCommand())
        {
            command.CommandText="SELECT resource_guid,ordinal,target_guid,relation,target_state,source_path,provider,document_index,document_class_id,document_anchor,document_stripped,field_path,source_line,source_column,target_file_id,serialized_type,meta_first_type,meta_first_assembly,meta_first_name FROM resource_base_facts ORDER BY resource_guid,ordinal";
            using var row=command.ExecuteReader();while(row.Read())facts.Add(new(row.GetString(0),row.GetInt32(1),row.GetString(2),row.GetString(3),row.GetString(4),
                row.GetString(5),row.GetString(6),Int(row,7),Long(row,8),Long(row,9),row.IsDBNull(10)?null:row.GetInt32(10)!=0,row.GetString(11),
                row.GetInt64(12),row.GetInt64(13),Long(row,14),Int(row,15),Str(row,16),Str(row,17),Str(row,18)));
        }
        return new(results.ToArray(),facts.ToArray());
    }

    internal static int RunDraftRetirementControls(ProjectServicePaths paths)
    {
        paths.AssertOwned(paths.RunRoot);
        Directory.CreateDirectory(paths.RunRoot);
        var evidence = Environment.GetEnvironmentVariable("RESDB_TASK186_BASE_EVIDENCE")
            ?? throw new InvalidOperationException("task186_retirement_evidence_required");
        var options = new JsonSerializerOptions { PropertyNamingPolicy=JsonNamingPolicy.SnakeCaseLower, WriteIndented=true };
        var probe = Path.Combine(paths.RunRoot,"retired-draft-must-not-exist");
        var rejection = "task186_draft_entry_retired_use_focused_groups";
        var inputs = new[]
        {
            new { id="D01", args=new[]{"focused-task186-base-snapshot"} },
            new { id="D02", args=new[]{"focused-task186-base-snapshot","--project-root",probe,"--run-id","retired-probe","--unsupported-option"} }
        };
        var rows = new List<object>();
        void Report(string? failure)
        {
            var json=JsonSerializer.Serialize(new{schema="task186-draft-retirement-controls-v1",control_ids=new[]{"D01","D02"},total=2,
                passed=rows.Count,imported=0,pending=inputs.Skip(rows.Count).Select(input=>input.id).ToArray(),first_failure=failure,controls=rows,
                source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256")},options);
            File.WriteAllText(Path.Combine(paths.RunRoot,"task186-draft-retirement-controls.json"),json);
            File.WriteAllText(Path.Combine(evidence,"task186-draft-retirement-controls.json"),json);
        }
        File.WriteAllText(Path.Combine(evidence,"draft-retirement-plan.json"),JsonSerializer.Serialize(new{
            schema="task186-draft-retirement-plan-v1",control_ids=new[]{"D01","D02","D03"},program_inputs=inputs,expected_exit_code=1,
            expected_rejection=rejection,launcher_control="D03",child_process_count=0,imported=0,stop_on_first_unexpected_failure=true,
            excluded_base_control_ids=Enumerable.Range(1,10).Select(value=>"B"+value.ToString("D2")).ToArray()},options));
        Report(null);
        foreach(var input in inputs)
        {
            try
            {
                if(Directory.Exists(probe))throw new InvalidDataException("retirement_probe_already_exists");
                var originalError=Console.Error;
                using var captured=new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
                int code;
                try{Console.SetError(captured);code=Program.Main(input.args);}
                finally{Console.SetError(originalError);}
                var error=captured.ToString();
                var legacyReports=Directory.EnumerateFiles(paths.RunRoot,"task186-base-controls.json",SearchOption.AllDirectories).ToArray();
                if(code!=1||!error.StartsWith("System.InvalidOperationException: "+rejection,StringComparison.Ordinal)||
                    Directory.Exists(probe)||legacyReports.Length!=0)
                    throw new InvalidDataException("task186_draft_retirement_not_enforced");
                rows.Add(new{input.id,passed=true,exit_code=code,rejection,error,probe_created=false,legacy_report_count=legacyReports.Length});
                Report(null);
            }
            catch(Exception exception){Report(input.id+": "+exception.GetType().Name+": "+exception.Message);throw;}
        }
        return 0;
    }

    internal static int RunPublisherFaults(ProjectServicePaths paths)
    {
        paths.AssertOwned(paths.RunRoot);
        Directory.CreateDirectory(paths.RunRoot);
        var evidence=Environment.GetEnvironmentVariable("RESDB_TASK186_BASE_EVIDENCE")
            ?? throw new InvalidOperationException("task186_publisher_evidence_required");
        var options=new JsonSerializerOptions {PropertyNamingPolicy=JsonNamingPolicy.SnakeCaseLower,WriteIndented=true};
        var inputs=new[]
        {
            (Id: "P01", Point: PublicationFailurePoint.AfterCandidateCopy),
            (Id: "P02", Point: PublicationFailurePoint.BeforeGenerationCommit),
            (Id: "P03", Point: PublicationFailurePoint.AfterGenerationCommit),
            (Id: "P04", Point: PublicationFailurePoint.AfterActivePointerTempWrite)
        };
        var ids=inputs.Select(input=>input.Id).ToArray();var expectedG1=QueryExpected(1);var expectedG2=QueryExpected(2);
        object[] Messages(ResourceBaseQueryResult[] expected)=>LifecycleMessages(expected).Select(message=>(object)new {
            type=message.GetType().Name,payload=JsonSerializer.SerializeToElement(message,message.GetType(),options)}).ToArray();
        var artifactNames=ids.SelectMany(id=>new[]{"g1.sqlite","g2.sqlite","active-before.json","active-after.json","g2-manifest.json"}
            .Select(suffix=>id.ToLowerInvariant()+"-"+suffix)).Append("p04-active-temp.json").ToArray();
        var planJson=JsonSerializer.Serialize(new {
            schema="task186-base-publisher-plan-v2",control_ids=ids,
            controls=inputs.Select((input,index)=>new {id=input.Id,failure_point=input.Point.ToString(),
                expected_exception="InjectedPublicationException",expected_error="Injected publication failure at "+input.Point+".",
                expected_visits=inputs.Take(index+1).Select(value=>value.Point.ToString()).ToArray(),expected_injection_count=1,
                expected_staging_count=index<2?1:0,expected_g2_committed=index>=2,expected_temp_count=index==3?1:0}),
            expected_g1=expectedG1,expected_g2=expectedG2,g1_messages=Messages(expectedG1),g2_messages=Messages(expectedG2),artifact_names=artifactNames,
            child_process_count=0,imported=0,max_resources=2,max_facts=2,max_messages=64,max_database_bytes=33554432,
            stop_on_first_unexpected_failure=true,
            source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256") },options);
        File.WriteAllText(Path.Combine(paths.RunRoot,"publisher-plan.json"),planJson);
        File.WriteAllText(Path.Combine(evidence,"publisher-plan.json"),planJson);
        var rows=new List<object>();
        void Report(string? failure)
        {
            var json=JsonSerializer.Serialize(new {
                schema="task186-base-publisher-controls-v2",control_ids=ids,total=4,passed=rows.Count,imported=0,
                pending=ids.Skip(rows.Count).ToArray(),first_failure=failure,controls=rows,plan_sha256=HashFile(Path.Combine(evidence,"publisher-plan.json")),
                source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256") },options);
            File.WriteAllText(Path.Combine(paths.RunRoot,"task186-base-publisher-controls.json"),json);
            File.WriteAllText(Path.Combine(evidence,"task186-base-publisher-controls.json"),json);
        }
        Report(null);
        foreach(var input in inputs)
        {
            try { rows.Add(RunPublisherFault(paths,input.Id,input.Point,expectedG1,expectedG2,evidence));Report(null); }
            catch(Exception exception){Report(input.Id+": "+exception.GetType().Name+": "+exception.Message);throw;}
        }
        return 0;
    }

    private sealed record DescriptorNegativeInput(string Id, string ChangedField, ResourceBaseResult BaselineResult,
        ResourceBaseResult IncomingResult, ResourceBaseDeferredField? BaselineField, ResourceBaseDeferredField? IncomingField, string ExpectedRejection);

    private static List<AggregatorMessage> LifecycleMessages(IReadOnlyList<ResourceBaseQueryResult> expected)
    {
        var messages = new List<AggregatorMessage>();
        foreach (var resource in expected)
        {
            var identity = resource.Identity;
            messages.Add(new AssetIdentityAccepted(new(identity.ResourceGuid, identity.LogicalPath, "AnimationClip",
                AssetNodeKind.Structured, OutgoingCoverageKind.Structured, Hash("generated-meta"), identity.SourceHash,
                SourceEvidenceKinds.ContentSha256V1, identity.SourceHash, 123)));
            messages.Add(new ResourceBaseExpectedMessage(new(identity)));
        }
        messages.Add(new CandidateCatalogCompleted(expected.Count, 0, 0, 0));
        foreach (var resource in expected)
        {
            var attempt = "attempt-" + resource.Identity.ResourceGuid;
            var provider = resource.Facts.FirstOrDefault()?.Provider ?? "provider-v1";
            messages.Add(new ProviderFileStarted(attempt, resource.Identity.LogicalPath, resource.Identity.ResourceGuid, provider, "generated-registry-v1"));
            long bytes = 0;
            // One fact per batch deliberately exercises ordered flattening.
            foreach (var fact in resource.Facts)
            {
                var document = fact.DocumentIndex is { } index
                    ? new SourceDocumentIdentity(index, fact.DocumentClassId!.Value, fact.DocumentAnchor!.Value, fact.DocumentStripped!.Value) : null;
                var meta = fact.MetaFirstType is not null || fact.MetaFirstAssembly is not null || fact.MetaFirstName is not null
                    ? new MetaExternalObjectFirst(fact.MetaFirstType, fact.MetaFirstAssembly, fact.MetaFirstName) : null;
                var input = new ReferenceFactInput(fact.ResourceGuid, fact.TargetGuid, Enum.Parse<ReferenceRelation>(fact.Relation),
                    new(fact.SourcePath, fact.Provider, document, fact.FieldPath, fact.SourceLine, fact.SourceColumn, fact.TargetFileId, fact.SerializedType, meta));
                var batch = FactBatchInput.Create(fact.Ordinal, new[] { input });
                bytes += batch.SerializedByteCount;
                messages.Add(new FactBatchProduced(attempt, resource.Identity.LogicalPath, batch));
            }
            messages.Add(new ProviderFileCompleted(attempt, resource.Identity.LogicalPath, resource.Facts.Count, resource.Facts.Count, bytes,
                new ProviderAttemptEvidence(1, 123, resource.Diagnostics.Count)));
        }
        foreach (var resource in expected)
        {
            messages.Add(new ResourceBaseResultMessage(Result(resource.Identity, facts: resource.Facts.Count,
                diagnostics: resource.Diagnostics.Count, deferred: resource.DeferredFields.Count, hasDescriptor: resource.DescriptorIdentity is not null)));
            foreach (var fact in resource.Facts.Reverse()) messages.Add(new ResourceBaseFactMessage(fact));
            foreach (var diagnostic in resource.Diagnostics.Reverse()) messages.Add(new ResourceBaseDiagnosticMessage(diagnostic));
            foreach (var field in resource.DeferredFields.Reverse()) messages.Add(new ResourceBaseDeferredMessage(field));
        }
        return messages;
    }

    private static void CreateLifecycleCandidate(string path, IReadOnlyList<ResourceBaseQueryResult> expected) =>
        ExecuteLifecycleMessages(path, LifecycleMessages(expected));

    private static void ExecuteLifecycleMessages(string path, IReadOnlyList<AggregatorMessage> messages, Action<int>? afterMessage = null)
    {
        ExecuteAsync().GetAwaiter().GetResult();
        async Task ExecuteAsync()
        {
            // Queue the bounded fixture before releasing the writer so the
            // rollback regression has one known transaction boundary.
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            await using var aggregator = new SingleWriterFactAggregator(path, new AggregatorLimits(128, 8, new(16, 65536), new(16, 65536)),
                transactionBatchPolicy: new AggregatorTransactionBatchPolicy(64, 524288), writerStartGate: gate.Task,
                batchMessageProcessed: afterMessage, coverageSchema: ResourceBaseSchema.CoverageSchema,
                batchFillSettings: AggregatorBatchFillSettings.Default, producerBatchSettings: AggregatorProducerBatchSettings.Default);
            try
            {
                foreach (var message in messages) await aggregator.PublishAsync(message);
            }
            finally { gate.TrySetResult(); }
            await aggregator.CompleteAsync();
        }
    }

    private sealed record LifecycleNegative(string Id, string ChangedDimension, string ExpectedRejection, IReadOnlyList<AggregatorMessage> Messages);

    internal static int RunLifecycleControls(ProjectServicePaths paths)
    {
        paths.AssertOwned(paths.RunRoot);
        Directory.CreateDirectory(paths.RunRoot);
        var evidence = Environment.GetEnvironmentVariable("RESDB_TASK186_BASE_EVIDENCE") ?? throw new InvalidOperationException("task186_lifecycle_evidence_required");
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, WriteIndented = true };
        var a = Identity("66666666666666666666666666666666");
        var b = Identity("88888888888888888888888888888888");
        ResourceBaseDiagnostic Diagnostic(ResourceBaseIdentity identity, int ordinal) => new(identity.ResourceGuid, ordinal,
            "generated-diagnostic-" + ordinal, "SerializedReference", identity.LogicalPath, 0, 74, 7400000, false, "diagnostic-" + ordinal, 4, null, null, "0", "3");
        var expected = new[]
        {
            new ResourceBaseQueryResult(ResourceBaseSchema.QuerySchema, ResourceBaseSchema.ScopeKind, "g1", a, "Complete", "complete",
                new[] { Fact(a,0,"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","field-zero") with { DocumentIndex=0,DocumentClassId=74,DocumentAnchor=7400000,DocumentStripped=false,MetaFirstName="<NULL>" },
                    Fact(a,1,"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","field-one") with { TargetFileId=2800000 },
                    Fact(a,2,"bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb","field-two") },
                new[] { Diagnostic(a,0), Diagnostic(a,1) }, new[] { new ResourceBaseDeferredField(a.ResourceGuid,0,"animation-curves") }, a),
            new ResourceBaseQueryResult(ResourceBaseSchema.QuerySchema, ResourceBaseSchema.ScopeKind, "g1", b, "Complete", "complete",
                Array.Empty<ResourceBaseFact>(), new[] { Diagnostic(b,0) }, Array.Empty<ResourceBaseDeferredField>(), null)
        };
        var baseline = LifecycleMessages(expected);
        var negatives = new List<LifecycleNegative>();
        void Add(string id, string dimension, string error, Func<AggregatorMessage, AggregatorMessage> mutate) =>
            negatives.Add(new("I08." + id, dimension, error, baseline.Select(mutate).ToArray()));
        bool IsA(ResourceBaseResultMessage result) => result.Value.Identity.ResourceGuid == a.ResourceGuid;
        Add("attempt-missing", "result.AttemptId", "resource_base_attempt_missing", message => message is ResourceBaseResultMessage result && IsA(result) ? result with { Value=result.Value with { AttemptId="not-a-real-attempt" } } : message);
        Add("attempt-other-resource", "result.AttemptId", "resource_base_attempt_identity_mismatch", message => message is ResourceBaseResultMessage result && IsA(result) ? result with { Value=result.Value with { AttemptId="attempt-"+b.ResourceGuid } } : message);
        foreach (var cancelled in new[] { false, true })
            Add(cancelled ? "attempt-cancelled" : "attempt-failed", "actual terminal kind", "resource_base_attempt_not_completed", message =>
                message is ProviderFileCompleted terminal && terminal.SourcePath == a.LogicalPath
                    ? new ProviderFileFailed(terminal.AttemptId,terminal.SourcePath,"generated-failure","generated failure",cancelled,terminal.BatchCount,terminal.FactCount,terminal.Evidence) : message);
        Add("attempt-state", "result.AttemptState", "resource_base_attempt_state_invalid", message => message is ResourceBaseResultMessage result && IsA(result) ? result with { Value=result.Value with { AttemptState="failed" } } : message);
        Add("fact-field", "Base Fact.FieldPath", "resource_base_attempt_facts_mismatch", message => message is ResourceBaseFactMessage fact && fact.Value.ResourceGuid == a.ResourceGuid && fact.Value.Ordinal == 0 ? fact with { Value=fact.Value with { FieldPath="changed-field" } } : message);
        Add("fact-order", "Base Fact ordinal permutation 0/1", "resource_base_attempt_facts_mismatch", message => message is ResourceBaseFactMessage fact && fact.Value.ResourceGuid == a.ResourceGuid && fact.Value.Ordinal < 2 ? fact with { Value=fact.Value with { Ordinal=1-fact.Value.Ordinal } } : message);
        Add("fact-count", "result.FactCount", "resource_base_fact_count_mismatch", message => message is ResourceBaseResultMessage result && IsA(result) ? result with { Value=result.Value with { FactCount=4 } } : message);
        Add("fact-cross-resource", "Base Fact.ResourceGuid and Ordinal relocation, total unchanged", "resource_base_fact_count_mismatch", message => message is ResourceBaseFactMessage fact && fact.Value.ResourceGuid == a.ResourceGuid && fact.Value.Ordinal == 2 ? fact with { Value=fact.Value with { ResourceGuid=b.ResourceGuid,Ordinal=0 } } : message);
        Add("diagnostic-count", "result.DiagnosticCount", "resource_base_diagnostic_count_mismatch", message => message is ResourceBaseResultMessage result && IsA(result) ? result with { Value=result.Value with { DiagnosticCount=3 } } : message);
        Add("diagnostic-cross-resource", "Base Diagnostic.ResourceGuid relocation, total unchanged", "resource_base_diagnostic_count_mismatch", message => message is ResourceBaseDiagnosticMessage diagnostic && diagnostic.Value.ResourceGuid == a.ResourceGuid && diagnostic.Value.Ordinal == 1 ? diagnostic with { Value=diagnostic.Value with { ResourceGuid=b.ResourceGuid } } : message);
        Add("terminal-diagnostic-count", "actual terminal Evidence.DiagnosticCount", "resource_base_attempt_diagnostic_count_mismatch", message => message is ProviderFileCompleted terminal && terminal.SourcePath == a.LogicalPath ? terminal with { Evidence=terminal.Evidence! with { DiagnosticCount=3 } } : message);
        Add("diagnostic-path", "Base Diagnostic.SourcePath", "resource_base_diagnostic_identity_or_ordinal_mismatch", message => message is ResourceBaseDiagnosticMessage diagnostic && diagnostic.Value.ResourceGuid == a.ResourceGuid && diagnostic.Value.Ordinal == 0 ? diagnostic with { Value=diagnostic.Value with { SourcePath=b.LogicalPath } } : message);
        Add("enrichment-job", "result.EnrichmentJobCreated", "resource_base_enrichment_job_forbidden", message => message is ResourceBaseResultMessage result && IsA(result) ? result with { Value=result.Value with { EnrichmentJobCreated=true } } : message);
        var duplicateResult = baseline.ToList(); duplicateResult.Add(baseline.OfType<ResourceBaseResultMessage>().First());
        negatives.Add(new("I08.duplicate-result", "repeat identical result message", "resource_base_duplicate_result", duplicateResult));
        var duplicateTerminal = baseline.ToList(); duplicateTerminal.Add(baseline.OfType<ProviderFileCompleted>().First());
        negatives.Add(new("I08.duplicate-terminal", "repeat identical actual terminal message", "unknown_attempt", duplicateTerminal));
        var extraIds = new[] { "I08.lifecycle-missing", "I08.proof-missing-reopen" };
        var allIds = negatives.Select(input => input.Id).Concat(extraIds).ToArray();
        var rows = new List<object>();
        object? normal = null, rollback = null, adjacent = null;
        var passed = false;
        void Report(string? failure)
        {
            var json = JsonSerializer.Serialize(new { schema="task186-base-lifecycle-controls-v1",control_ids=new[]{"I08"},total=1,passed=passed?1:0,imported=0,
                pending=passed?Array.Empty<string>():new[]{"I08"},first_failure=failure,subcontrol_ids=allIds,subcontrol_total=allIds.Length,
                subcontrol_passed=rows.Count,subcontrol_pending=allIds.Skip(rows.Count).ToArray(),subcontrols=rows,normal,rollback,adjacent,
                source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256") },options);
            File.WriteAllText(Path.Combine(paths.RunRoot,"task186-base-lifecycle-controls.json"),json);
            File.WriteAllText(Path.Combine(evidence,"task186-base-lifecycle-controls.json"),json);
        }
        File.WriteAllText(Path.Combine(evidence,"lifecycle-plan.json"),JsonSerializer.Serialize(new {
            schema="task186-base-lifecycle-plan-v1",control_ids=new[]{"I08"},subcontrol_ids=allIds,baseline_messages=baseline.Select(message=>new{type=message.GetType().Name,payload=JsonSerializer.SerializeToElement(message,message.GetType(),options)}),
            negative_inputs=negatives.Select(input=>new{input.Id,input.ChangedDimension,input.ExpectedRejection,messages=input.Messages.Select(message=>new{type=message.GetType().Name,payload=JsonSerializer.SerializeToElement(message,message.GetType(),options)})}),
            extra_inputs=new[]{new{id=extraIds[0],expected_rejection="resource_base_lifecycle_missing"},new{id=extraIds[1],expected_rejection="resource_base_attempt_proof_missing"}},
            normal_expected=expected,adjacent_control_ids=new[]{"I01","I02","I03","I04","I05","I06","I07"},max_resources=3,max_facts=3,max_diagnostics=3,max_messages=64,
            child_process_count=0,imported=0,stop_on_first_unexpected_failure=true },options));
        Report(null);
        var stage="normal-publish-reopen";
        try
        {
            var root=paths.CreateCaseRoot("lifecycle-normal");var publication=Path.Combine(root,"publication");var candidate=Path.Combine(root,"candidate.sqlite");
            CreateLifecycleCandidate(candidate,expected);
            using(var store=ResourceBaseSnapshotStore.OpenReadOnly(candidate))
            {
                store.ReadSnapshot(ProjectId,InstanceId,ConfigHash);
                new ResourceBaseSnapshotPublisher(publication).Publish(store,"g1");
            }
            var database=Path.Combine(publication,"generations","g1","resdb.sqlite");var pointer=Path.Combine(publication,"active-generation.json");
            var dbHash=HashFile(database);var pointerHash=HashFile(pointer);
            ResourceBaseQueryResult[] first;
            using(var query=OpenQuery(publication))first=expected.Select(resource=>AssertIdentityPayload(query,resource)).ToArray();
            using var reopened=OpenQuery(publication);
            var actual=expected.Select(resource=>AssertIdentityPayload(reopened,resource)).ToArray();
            var authority = new List<object>();
            using(var connection=OpenLifecycleConnection(database))
            {
                using var command=connection.CreateCommand();command.CommandText="SELECT f.attempt_id,f.source_guid,f.source_path,f.state,f.provisional_batch_count,f.committed_fact_count,f.diagnostic_count,p.fact_sha256 FROM file_attempts f JOIN resource_base_attempt_proofs p ON p.attempt_id=f.attempt_id ORDER BY f.source_guid";
                using var reader=command.ExecuteReader();while(reader.Read())authority.Add(new{attempt_id=reader.GetString(0),resource_guid=reader.GetString(1),source_path=reader.GetString(2),state=reader.GetString(3),batch_count=reader.GetInt64(4),fact_count=reader.GetInt64(5),diagnostic_count=reader.GetInt64(6),fact_sha256=reader.GetString(7)});
                if(authority.Count!=expected.Length)throw new InvalidDataException("lifecycle_normal_authority_count");
            }
            normal=new{id="lifecycle-normal-publish-reopen",passed=true,expected,first_actual=first,reopened_actual=actual,authority,database_sha256=dbHash,active_sha256=pointerHash};Report(null);
            void AddRow(string id,string dimension,string error,string state,long proofCount,string? persistedCode)
            {
                foreach(var resource in expected)AssertIdentityPayload(reopened,resource);
                if(HashFile(database)!=dbHash||HashFile(pointer)!=pointerHash)throw new InvalidDataException("lifecycle_normal_generation_changed");
                rows.Add(new{id,passed=true,changed_dimension=dimension,rejection=error,candidate_status=state,proof_count=proofCount,persisted_rejection_code=persistedCode,
                    publication_rejection="resource_base_hash_missing",published=false,normal_database_unchanged=true,normal_pointer_unchanged=true});Report(null);
            }
            foreach(var input in negatives)
            {
                stage=input.Id;var caseRoot=paths.CreateCaseRoot("lifecycle-"+input.Id.ToLowerInvariant());var path=Path.Combine(caseRoot,"candidate.sqlite");
                var rejection=RequireLifecycleRejection(()=>ExecuteLifecycleMessages(path,input.Messages),input.ExpectedRejection);
                var publisher=new ResourceBaseSnapshotPublisher(Path.Combine(caseRoot,"publication"));
                using(var store=ResourceBaseSnapshotStore.OpenReadOnly(path))RequireQueryRejection<InvalidDataException>(()=>publisher.Publish(store,"g1"),"resource_base_hash_missing");
                using(var unavailable=publisher.OpenActive(ProjectId,InstanceId,ConfigHash))if(unavailable is not null||Directory.EnumerateFileSystemEntries(Path.Combine(caseRoot,"publication")).Any())throw new InvalidDataException("lifecycle_rejected_published");
                using var connection=OpenLifecycleConnection(path);using var command=connection.CreateCommand();command.CommandText="SELECT candidate_status,(SELECT count(*) FROM resource_base_attempt_proofs),rejection_code FROM resource_base_snapshot";
                using var reader=command.ExecuteReader();if(!reader.Read())throw new InvalidDataException("lifecycle_header_missing");
                var state=reader.GetString(0);var persistedCode=reader.IsDBNull(2)?null:reader.GetString(2);
                if(state=="valid_complete"||state=="invalid"&&persistedCode!=input.ExpectedRejection)throw new InvalidDataException("lifecycle_rejected_state_invalid");
                AddRow(input.Id,input.ChangedDimension,rejection,state,reader.GetInt64(1),persistedCode);
            }
            stage=extraIds[0];var standaloneRoot=paths.CreateCaseRoot("lifecycle-no-authority");var standalone=Path.Combine(standaloneRoot,"candidate.sqlite");
            using(var store=new ResourceBaseSnapshotStore(standalone,ProjectId,InstanceId,ConfigHash,Epoch))
            {
                store.AddExpected(new(b));store.AddResult(Result(b));
                RequireQueryRejection<InvalidDataException>(()=>store.Complete(ProjectId,InstanceId,ConfigHash),"resource_base_lifecycle_missing");
            }
            using(var store=ResourceBaseSnapshotStore.OpenReadOnly(standalone))RequireQueryRejection<InvalidDataException>(()=>new ResourceBaseSnapshotPublisher(Path.Combine(standaloneRoot,"publication")).Publish(store,"g1"),"resource_base_hash_missing");
            using(var connection=OpenLifecycleConnection(standalone))
            {
                using var command=connection.CreateCommand();command.CommandText="SELECT rejection_code FROM resource_base_snapshot WHERE candidate_status='invalid'";
                if((string?)command.ExecuteScalar()!="resource_base_lifecycle_missing")throw new InvalidDataException("lifecycle_standalone_rejection_not_persisted");
            }
            if(Directory.EnumerateFileSystemEntries(Path.Combine(standaloneRoot,"publication")).Any())throw new InvalidDataException("lifecycle_standalone_published");
            AddRow(stage,"standalone Base rows without actual attempt tables","resource_base_lifecycle_missing","invalid",0,"resource_base_lifecycle_missing");
            stage=extraIds[1];var tamperRoot=paths.CreateCaseRoot("lifecycle-missing-proof");var tamper=Path.Combine(tamperRoot,"candidate.sqlite");File.Copy(candidate,tamper);
            using(var connection=OpenLifecycleConnection(tamper,true)){using var command=connection.CreateCommand();command.CommandText="DELETE FROM resource_base_attempt_proofs";command.ExecuteNonQuery();}
            string changedHash;using(var store=ResourceBaseSnapshotStore.OpenReadOnly(tamper))changedHash=store.ComputeHash();
            using(var connection=OpenLifecycleConnection(tamper,true)){using var command=connection.CreateCommand();command.CommandText="UPDATE resource_base_snapshot SET logical_content_sha256=$hash";command.Parameters.AddWithValue("$hash",changedHash);command.ExecuteNonQuery();}
            using(var store=ResourceBaseSnapshotStore.OpenReadOnly(tamper))
            {
                RequireQueryRejection<InvalidDataException>(()=>store.ReadSnapshot(ProjectId,InstanceId,ConfigHash),"resource_base_attempt_proof_missing");
                RequireQueryRejection<InvalidDataException>(()=>new ResourceBaseSnapshotPublisher(Path.Combine(tamperRoot,"publication")).Publish(store,"g1"),"resource_base_attempt_proof_missing");
            }
            if(Directory.EnumerateFileSystemEntries(Path.Combine(tamperRoot,"publication")).Any())throw new InvalidDataException("lifecycle_missing_proof_published");
            foreach(var resource in expected)AssertIdentityPayload(reopened,resource);
            if(HashFile(database)!=dbHash||HashFile(pointer)!=pointerHash)throw new InvalidDataException("lifecycle_normal_generation_changed");
            rows.Add(new{id=stage,passed=true,changed_dimension="delete actual proof rows and recompute logical hash",rejection="resource_base_attempt_proof_missing",candidate_status="valid_complete",proof_count=0,
                persisted_rejection_code=(string?)null,publication_rejection="resource_base_attempt_proof_missing",published=false,normal_database_unchanged=true,normal_pointer_unchanged=true});Report(null);
            stage="writer-transaction-rollback";var rollbackPath=Path.Combine(paths.CreateCaseRoot("lifecycle-rollback"),"candidate.sqlite");
            var terminalIndex=baseline.FindIndex(message=>message is ProviderFileCompleted)+1;var observedProof=false;
            RequireLifecycleRejection(()=>ExecuteLifecycleMessages(rollbackPath,baseline,index=>{if(index==terminalIndex){observedProof=true;throw new InvalidDataException("task186_injected_writer_rollback");}}),"task186_injected_writer_rollback");
            using(var connection=OpenLifecycleConnection(rollbackPath))
            {
                using var command=connection.CreateCommand();command.CommandText="SELECT (SELECT count(*) FROM file_attempts),(SELECT count(*) FROM resource_base_attempt_proofs),(SELECT count(*) FROM provisional_reference_facts),(SELECT count(*) FROM reference_evidence),(SELECT count(*) FROM resource_base_results)";
                using var reader=command.ExecuteReader();if(!reader.Read()||!observedProof||Enumerable.Range(0,5).Any(index=>reader.GetInt64(index)!=0))throw new InvalidDataException("lifecycle_rollback_not_atomic");
                rollback=new{id=stage,passed=true,terminal_hook_reached=observedProof,attempt_count=0,proof_count=0,provisional_count=0,evidence_count=0,result_count=0};
            }
            Report(null);stage="identity-descriptor-adjacent-regression";
            if(RunDescriptorControls(paths)!=0)throw new InvalidDataException("lifecycle_adjacent_regression_failed");
            adjacent=new{control_ids=new[]{"I01","I02","I03","I04","I05","I06","I07"},passed=7,imported=0,
                descriptor_report_sha256=HashFile(Path.Combine(evidence,"task186-base-descriptor-controls.json")),identity_report_sha256=HashFile(Path.Combine(evidence,"task186-base-identity-controls.json"))};
            passed=true;Report(null);return 0;
        }
        catch(Exception exception){Report(stage+": "+exception.GetType().Name+": "+exception.Message);throw;}
    }

    private static SqliteConnection OpenLifecycleConnection(string path,bool writable=false)
    {
        var connection=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=path,Mode=writable?SqliteOpenMode.ReadWrite:SqliteOpenMode.ReadOnly,Pooling=false}.ToString());
        connection.Open();return connection;
    }
    private static string RequireLifecycleRejection(Action action,string expected)
    {
        try{action();}catch(AggregatorContractException exception)when(exception.Code==expected){return exception.Code;}
        catch(InvalidDataException exception)when(exception.Message==expected){return exception.Message;}
        throw new InvalidDataException("lifecycle_expected_rejection_missing_"+expected);
    }

    internal static int RunDescriptorControls(ProjectServicePaths paths)
    {
        paths.AssertOwned(paths.RunRoot);
        Directory.CreateDirectory(paths.RunRoot);
        var evidence = Environment.GetEnvironmentVariable("RESDB_TASK186_BASE_EVIDENCE")
            ?? throw new InvalidOperationException("task186_descriptor_evidence_required");
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, WriteIndented = true };
        var identity = Identity("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa");
        var baseline = Result(identity);
        var fields = new[] { "ResourceGuid", "LogicalPath", "SourceHash", "BuildEpoch", "StrategyVersion", "BaseSchemaVersion", "EnrichmentSchemaVersion" };
        var negatives = fields.Select((field, index) => new DescriptorNegativeInput("I07.identity-" + field, "DescriptorIdentity." + field,
            baseline, baseline with { DescriptorIdentity = index switch
            {
                0 => identity with { ResourceGuid = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb" },
                1 => identity with { LogicalPath = "Assets/Generated/descriptor-other.anim" },
                2 => identity with { SourceHash = Hash("descriptor-other-source") },
                3 => identity with { BuildEpoch = "descriptor-other-epoch" },
                4 => identity with { StrategyVersion = "descriptor-other-strategy" },
                5 => identity with { BaseSchemaVersion = "descriptor-other-base" },
                6 => identity with { EnrichmentSchemaVersion = "descriptor-other-enrichment" },
                _ => throw new ArgumentOutOfRangeException(nameof(index))
            } }, null, null, "resource_base_descriptor_identity_mismatch")).ToList();
        var withPath = Result(identity, deferred: 1);
        var realPath = new ResourceBaseDeferredField(identity.ResourceGuid, 0, "document[0].AnimationClip.m_FloatCurves");
        negatives.Add(new("I07.placeholder-path", "FieldPath", withPath, withPath, realPath,
            realPath with { FieldPath = "resource-specific detailed semantics" }, "resource_base_deferred_placeholder"));
        negatives.Add(new("I07.missing-descriptor", "DescriptorIdentity", withPath, withPath with { DescriptorIdentity = null }, null, null,
            "resource_base_descriptor_missing"));
        var positiveIds = new[] { "descriptor-absent", "descriptor-empty", "descriptor-paths" };
        var expected = new[] { "11111111111111111111111111111111", "22222222222222222222222222222222", "33333333333333333333333333333333" }
            .Select((guid, index) =>
            {
                var resource = Identity(guid);
                return new ResourceBaseQueryResult(ResourceBaseSchema.QuerySchema, ResourceBaseSchema.ScopeKind, "g1", resource, "Complete", "complete",
                    Array.Empty<ResourceBaseFact>(), new[] { new ResourceBaseDiagnostic(guid, 0, "descriptor-diagnostic", "SerializedReference",
                        resource.LogicalPath, 0, 74, 7400000, false, "diagnostic-field", 3, null, null, "0", "3") },
                    index == 2 ? new[] { new ResourceBaseDeferredField(guid, 0, "document[0].AnimationClip.m_PositionCurves"),
                        new ResourceBaseDeferredField(guid, 1, "document[0].AnimationClip.m_RotationCurves") } : Array.Empty<ResourceBaseDeferredField>(),
                    index == 0 ? null : resource);
            }).ToArray();
        var rows = new List<object>();
        var regressions = new List<object>();
        object? identityRegression = null;
        var passed = false;
        void Report(string? failure)
        {
            var json = JsonSerializer.Serialize(new
            {
                schema = "task186-base-descriptor-controls-v1", control_ids = new[] { "I07" }, total = 1, passed = passed ? 1 : 0, imported = 0,
                pending = passed ? Array.Empty<string>() : new[] { "I07" }, first_failure = failure,
                source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
                subcontrol_ids = negatives.Select(input => input.Id).ToArray(), subcontrol_total = negatives.Count, subcontrol_passed = rows.Count,
                subcontrol_pending = negatives.Skip(rows.Count).Select(input => input.Id).ToArray(), subcontrols = rows,
                regression_count = regressions.Count, regressions, identity_regression = identityRegression
            }, options);
            File.WriteAllText(Path.Combine(paths.RunRoot, "task186-base-descriptor-controls.json"), json);
            File.WriteAllText(Path.Combine(evidence, "task186-base-descriptor-controls.json"), json);
        }
        File.WriteAllText(Path.Combine(evidence, "descriptor-plan.json"), JsonSerializer.Serialize(new
        {
            schema = "task186-base-descriptor-plan-v1", control_ids = new[] { "I07" }, negative_inputs = negatives,
            regression_ids = positiveIds, regression_expected = expected,
            identity_regression_ids = new[] { "I01", "I02", "I03", "I04", "I05", "I06" },
            max_resources_per_candidate = 3, max_facts = 1, max_diagnostics = 3, max_deferred_paths = 2,
            child_process_count = 0, imported = 0, stop_on_first_unexpected_failure = true
        }, options));
        Report(null);
        var stage = "identity-adjacent-regression";
        try
        {
            if (RunIdentityControls(paths) != 0) throw new InvalidDataException("descriptor_identity_regression_failed");
            identityRegression = new { control_ids = new[] { "I01", "I02", "I03", "I04", "I05", "I06" }, passed = 6, imported = 0,
                report_file = "task186-base-identity-controls.json", report_sha256 = HashFile(Path.Combine(evidence, "task186-base-identity-controls.json")) };
            Report(null);
            stage = "descriptor-normal-roundtrips";
            var normalRoot = paths.CreateCaseRoot("descriptor-normal");
            var publication = Path.Combine(normalRoot, "publication");
            CreateLifecycleCandidate(Path.Combine(normalRoot, "candidate.sqlite"), expected);
            using (var store = ResourceBaseSnapshotStore.OpenReadOnly(Path.Combine(normalRoot, "candidate.sqlite")))
            {
                new ResourceBaseSnapshotPublisher(publication).Publish(store, "g1");
            }
            var database = Path.Combine(publication, "generations", "g1", "resdb.sqlite");
            var pointer = Path.Combine(publication, "active-generation.json");
            var databaseHash = HashFile(database);
            var pointerHash = HashFile(pointer);
            ResourceBaseQueryResult[] firstActual;
            using (var session = OpenQuery(publication)) firstActual = expected.Select(resource => AssertIdentityPayload(session, resource)).ToArray();
            // Initial stores/sessions have closed before the persistent reread.
            using var reopened = OpenQuery(publication);
            using (var snapshotStore = ResourceBaseSnapshotStore.OpenReadOnly(database))
            {
                var snapshot = snapshotStore.ReadSnapshot(ProjectId, InstanceId, ConfigHash);
                for (var index = 0; index < expected.Length; index++)
                {
                    var resource = expected[index];
                    var result = snapshot.Results.Single(value => value.Identity.ResourceGuid == resource.Identity.ResourceGuid);
                    var actual = AssertIdentityPayload(reopened, resource);
                    if (result.DescriptorIdentity != resource.DescriptorIdentity || result.EnrichmentJobCreated || !result.CanCommit)
                        throw new InvalidDataException("descriptor_snapshot_presence_changed");
                    regressions.Add(new { id = positiveIds[index], passed = true, expected = resource, first_actual = firstActual[index], reopened_actual = actual,
                        persisted_descriptor_identity = result.DescriptorIdentity, enrichment_job_created = result.EnrichmentJobCreated });
                }
            }
            Report(null);
            foreach (var input in negatives)
            {
                stage = input.Id;
                if ((input.IncomingResult with { DescriptorIdentity = input.BaselineResult.DescriptorIdentity }) != input.BaselineResult)
                    throw new InvalidDataException("descriptor_result_other_field_changed");
                if (input.IncomingField is { } incomingField)
                {
                    if (input.BaselineField is null || (incomingField with { FieldPath = input.BaselineField.FieldPath }) != input.BaselineField ||
                        incomingField.FieldPath == input.BaselineField.FieldPath || input.IncomingResult != input.BaselineResult)
                        throw new InvalidDataException("descriptor_path_not_single_field");
                }
                else if (input.IncomingResult.DescriptorIdentity is { } incomingIdentity)
                {
                    var changed = typeof(ResourceBaseIdentity).GetProperties().Where(property =>
                        !Equals(property.GetValue(input.BaselineResult.DescriptorIdentity), property.GetValue(incomingIdentity))).Select(property => "DescriptorIdentity." + property.Name).ToArray();
                    if (!changed.SequenceEqual(new[] { input.ChangedField })) throw new InvalidDataException("descriptor_identity_not_single_field");
                }
                var root = paths.CreateCaseRoot("descriptor-" + input.Id.ToLowerInvariant());
                var rejectedDatabase = Path.Combine(root, "rejected.sqlite");
                string writeRejection, completionRejection;
                using (var store = new ResourceBaseSnapshotStore(rejectedDatabase, ProjectId, InstanceId, ConfigHash, Epoch))
                {
                    store.AddExpected(new(identity));
                    if (input.IncomingField is { } field)
                    {
                        store.AddResult(input.IncomingResult);
                        writeRejection = RequireQueryRejection<InvalidDataException>(() => store.AddDeferredField(field), input.ExpectedRejection);
                    }
                    else writeRejection = RequireQueryRejection<InvalidDataException>(() => store.AddResult(input.IncomingResult), input.ExpectedRejection);
                    completionRejection = RequireQueryRejection<InvalidDataException>(() => store.Complete(ProjectId, InstanceId, ConfigHash), input.ExpectedRejection);
                }
                string invalidState, persistedCode;
                using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = rejectedDatabase, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString()))
                {
                    connection.Open();
                    using var command = connection.CreateCommand();
                    command.CommandText = "SELECT candidate_status,rejection_code FROM resource_base_snapshot WHERE singleton=1";
                    using var reader = command.ExecuteReader();
                    if (!reader.Read()) throw new InvalidDataException("descriptor_invalid_header_missing");
                    invalidState = reader.GetString(0); persistedCode = reader.GetString(1);
                    if (invalidState != "invalid" || persistedCode != input.ExpectedRejection) throw new InvalidDataException("descriptor_rejection_not_persisted");
                }
                var rejectedPublication = Path.Combine(root, "publication");
                var publisher = new ResourceBaseSnapshotPublisher(rejectedPublication);
                string publicationRejection;
                using (var store = ResourceBaseSnapshotStore.OpenReadOnly(rejectedDatabase))
                    publicationRejection = RequireQueryRejection<InvalidDataException>(() => publisher.Publish(store, "g1"), "resource_base_hash_missing");
                using (var unavailable = publisher.OpenActive(ProjectId, InstanceId, ConfigHash))
                    if (unavailable is not null || Directory.EnumerateFileSystemEntries(rejectedPublication).Any())
                        throw new InvalidDataException("descriptor_rejected_candidate_published");
                foreach (var resource in expected) AssertIdentityPayload(reopened, resource);
                if (HashFile(database) != databaseHash || HashFile(pointer) != pointerHash) throw new InvalidDataException("descriptor_normal_generation_changed");
                rows.Add(new { id = input.Id, passed = true, changed_field = input.ChangedField, input.ExpectedRejection,
                    write_rejection = writeRejection, completion_rejection = completionRejection,
                    invalid_state = invalidState, persisted_rejection_code = persistedCode, publication_rejection = publicationRejection,
                    published = false, normal_database_unchanged = true, normal_pointer_unchanged = true });
                Report(null);
            }
            passed = true;
            Report(null);
            return 0;
        }
        catch (Exception exception)
        {
            Report(stage + ": " + exception.GetType().Name + ": " + exception.Message);
            throw;
        }
    }

    internal static int RunIdentityControls(ProjectServicePaths paths)
    {
        paths.AssertOwned(paths.RunRoot);
        Directory.CreateDirectory(paths.RunRoot);
        var evidence = Environment.GetEnvironmentVariable("RESDB_TASK186_BASE_EVIDENCE")
            ?? throw new InvalidOperationException("task186_identity_evidence_required");
        var ids = new[] { "I01", "I02", "I03", "I04", "I05", "I06" };
        var fields = new[] { "ResourceGuid", "SourceHash", "BuildEpoch", "StrategyVersion", "BaseSchemaVersion", "EnrichmentSchemaVersion" };
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, WriteIndented = true };
        var rows = new List<object>();
        object? regression = null;
        void Report(string? failure)
        {
            var json = JsonSerializer.Serialize(new
            {
                schema = "task186-base-identity-controls-v1", control_ids = ids,
                source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
                total = ids.Length, passed = rows.Count, imported = 0, pending = ids.Skip(rows.Count).ToArray(),
                first_failure = failure, controls = rows,
                regression_count = regression is null ? 0 : 1, regression
            }, options);
            File.WriteAllText(Path.Combine(paths.RunRoot, "task186-base-identity-controls.json"), json);
            File.WriteAllText(Path.Combine(evidence, "task186-base-identity-controls.json"), json);
        }
        var identity = Identity("77777777777777777777777777777777") with
        {
            SourceHash = Hash("identity-baseline-source"), StrategyVersion = "identity-strategy-v1",
            BaseSchemaVersion = "identity-base-v1", EnrichmentSchemaVersion = "identity-enrichment-v1"
        };
        ResourceBaseIdentity Mutate(int index) => index switch
        {
            0 => identity with { ResourceGuid = "88888888888888888888888888888888" },
            1 => identity with { SourceHash = Hash("identity-changed-source") },
            2 => identity with { BuildEpoch = "identity-changed-epoch" },
            3 => identity with { StrategyVersion = "identity-changed-strategy" },
            4 => identity with { BaseSchemaVersion = "identity-changed-base" },
            5 => identity with { EnrichmentSchemaVersion = "identity-changed-enrichment" },
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
        var expected = new ResourceBaseQueryResult(ResourceBaseSchema.QuerySchema, ResourceBaseSchema.ScopeKind, "g1",
            identity, "Complete", "complete",
            new[] { Fact(identity, 0, "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "identity-fact-field") with
            {
                DocumentIndex = 0, DocumentClassId = 74, DocumentAnchor = 7400000, DocumentStripped = false,
                TargetFileId = 2800000, MetaFirstType = "Texture2D", MetaFirstAssembly = "UnityEngine", MetaFirstName = "identity-reference"
            } },
            new[] { new ResourceBaseDiagnostic(identity.ResourceGuid, 0, "identity-diagnostic", "SerializedReference",
                identity.LogicalPath, 0, 74, 7400000, false, "identity-diagnostic-field", 3, 4, null, "0", "3") },
            new[] { new ResourceBaseDeferredField(identity.ResourceGuid, 0, "identity-deferred-field") }, identity);
        File.WriteAllText(Path.Combine(evidence, "identity-plan.json"), JsonSerializer.Serialize(new
        {
            schema = "task186-base-identity-plan-v1", control_ids = ids,
            controls = ids.Select((id, index) => new { id, changed_field = fields[index], baseline = identity, incoming = Mutate(index),
                expected_write_rejection = "resource_base_result_identity_mismatch", expected_query_rejection = "resource_identity_mismatch" }).ToArray(),
            regression_id = "identity-normal-publish-reopen", regression_expected = expected,
            resources_per_candidate = 1, facts_per_candidate = 1, diagnostics_per_candidate = 1, deferred_paths_per_candidate = 1,
            child_process_count = 0, imported = 0, stop_on_first_unexpected_failure = true
        }, options));
        Report(null);
        var stage = "identity-normal-publish-reopen";
        try
        {
            var normalRoot = paths.CreateCaseRoot("identity-normal");
            var publicationRoot = Path.Combine(normalRoot, "publication");
            var candidatePath = Path.Combine(normalRoot, "candidate.sqlite");
            CreateLifecycleCandidate(candidatePath, new[] { expected });
            using (var store = ResourceBaseSnapshotStore.OpenReadOnly(candidatePath))
            {
                var snapshot = store.ReadSnapshot(ProjectId, InstanceId, ConfigHash);
                if (snapshot.Results.Single().Identity != identity) throw new InvalidDataException("identity_complete_result_changed");
                new ResourceBaseSnapshotPublisher(publicationRoot).Publish(store, "g1");
            }
            var databasePath = Path.Combine(publicationRoot, "generations", "g1", "resdb.sqlite");
            var activePath = Path.Combine(publicationRoot, "active-generation.json");
            var databaseHash = HashFile(databasePath);
            var activeHash = HashFile(activePath);
            // Read the actual result columns independently of expected/query.
            ResourceBaseIdentity persisted;
            using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = databasePath, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString()))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT resource_guid,logical_path,source_hash,build_epoch,strategy_version,base_schema_version,enrichment_schema_version FROM resource_base_results";
                using var reader = command.ExecuteReader();
                if (!reader.Read()) throw new InvalidDataException("identity_persisted_result_missing");
                persisted = new(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetString(6));
                if (reader.Read() || persisted != identity) throw new InvalidDataException("identity_persisted_result_changed");
            }
            using (var reopenedStore = ResourceBaseSnapshotStore.OpenReadOnly(databasePath))
                if (reopenedStore.ReadSnapshot(ProjectId, InstanceId, ConfigHash).Results.Single().Identity != identity)
                    throw new InvalidDataException("identity_reopened_snapshot_changed");
            ResourceBaseQueryResult firstActual;
            using (var first = OpenQuery(publicationRoot)) firstActual = AssertIdentityPayload(first, expected);
            // All initial query/store connections have closed before reopening.
            using var reopened = OpenQuery(publicationRoot);
            var reopenedActual = AssertIdentityPayload(reopened, expected);
            regression = new { id = stage, passed = true, expected, persisted_result_identity = persisted,
                first_actual = firstActual, reopened_actual = reopenedActual, database_sha256 = databaseHash, active_sha256 = activeHash };
            Report(null);
            for (var index = 0; index < ids.Length; index++)
            {
                stage = ids[index];
                var incoming = Mutate(index);
                var changedFields = typeof(ResourceBaseIdentity).GetProperties().Where(property =>
                    !Equals(property.GetValue(identity), property.GetValue(incoming))).Select(property => property.Name).ToArray();
                if (!changedFields.SequenceEqual(new[] { fields[index] })) throw new InvalidDataException("identity_control_not_single_field");
                var root = paths.CreateCaseRoot("identity-" + stage.ToLowerInvariant());
                var rejectedDatabase = Path.Combine(root, "rejected.sqlite");
                string writeRejection, completionRejection;
                using (var rejected = new ResourceBaseSnapshotStore(rejectedDatabase, ProjectId, InstanceId, ConfigHash, Epoch))
                {
                    rejected.AddExpected(new(identity));
                    var baselineResult = Result(identity);
                    var incomingResult = baselineResult with { Identity = incoming };
                    writeRejection = RequireQueryRejection<InvalidDataException>(() => rejected.AddResult(incomingResult), "resource_base_result_identity_mismatch");
                    completionRejection = RequireQueryRejection<InvalidDataException>(() => rejected.Complete(ProjectId, InstanceId, ConfigHash), "resource_base_result_identity_mismatch");
                }
                string invalidState;
                long resultCount;
                using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = rejectedDatabase, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString()))
                {
                    connection.Open();
                    using var command = connection.CreateCommand();
                    command.CommandText = "SELECT count(*) FROM resource_base_results";
                    resultCount = (long)command.ExecuteScalar()!;
                    command.CommandText = "SELECT candidate_status FROM resource_base_snapshot WHERE singleton=1";
                    invalidState = (string)command.ExecuteScalar()!;
                    if (resultCount != 0 || invalidState != "invalid") throw new InvalidDataException("identity_rejected_result_persisted");
                }
                var rejectedPublication = Path.Combine(root, "publication");
                var publisher = new ResourceBaseSnapshotPublisher(rejectedPublication);
                string publicationRejection;
                using (var rejected = ResourceBaseSnapshotStore.OpenReadOnly(rejectedDatabase))
                    publicationRejection = RequireQueryRejection<InvalidDataException>(() => publisher.Publish(rejected, "g1"), "resource_base_hash_missing");
                using (var unavailable = publisher.OpenActive(ProjectId, InstanceId, ConfigHash))
                    if (unavailable is not null || Directory.EnumerateFileSystemEntries(rejectedPublication).Any())
                        throw new InvalidDataException("identity_rejected_candidate_published");
                var queryRejection = RequireQueryRejection<InvalidDataException>(() => reopened.GetBase(identity.ResourceGuid, incoming), "resource_identity_mismatch");
                var actualAfterRejection = AssertIdentityPayload(reopened, expected);
                if (HashFile(databasePath) != databaseHash || HashFile(activePath) != activeHash)
                    throw new InvalidDataException("identity_published_generation_changed");
                rows.Add(new { id = stage, passed = true, changed_field = fields[index], changed_fields = changedFields,
                    expected_identity = identity, incoming_identity = incoming,
                    write_rejection = writeRejection, completion_rejection = completionRejection, publication_rejection = publicationRejection,
                    result_count_after_rejection = resultCount, invalid_state = invalidState, published = false,
                    query_resource_guid = identity.ResourceGuid, query_rejection = queryRejection,
                    normal_query_after_rejection = actualAfterRejection, published_database_unchanged = true, active_unchanged = true });
                Report(null);
            }
            return 0;
        }
        catch (Exception exception)
        {
            Report(stage + ": " + exception.GetType().Name + ": " + exception.Message);
            throw;
        }
    }

    private static ResourceBaseQueryResult AssertIdentityPayload(ResourceBaseQuerySession session, ResourceBaseQueryResult expected)
    {
        var actual = session.GetBase(expected.Identity.ResourceGuid, expected.Identity);
        if (actual.QuerySchema != expected.QuerySchema || actual.ScopeKind != expected.ScopeKind || actual.Generation != expected.Generation ||
            actual.Identity != expected.Identity || actual.DescriptorIdentity != expected.DescriptorIdentity || actual.Status != expected.Status || actual.Reason != expected.Reason ||
            !actual.Facts.SequenceEqual(expected.Facts) || !actual.Diagnostics.SequenceEqual(expected.Diagnostics) || !actual.DeferredFields.SequenceEqual(expected.DeferredFields))
            throw new InvalidDataException("identity_normal_payload_mismatch");
        return actual;
    }

    private const string BaselineLogicalHash = "2ae7c877da1e1d443ea1ca020c75c67ce1aa64230a4798d955ca6f6f079dea52";
    private static readonly string[] BaseSelectors =
    {
        "focused-task186-base-snapshot", "focused-task186-draft-retirement", "focused-task186-base-behavior-controls", "focused-task186-base-publisher-faults",
        "focused-task186-base-hash-controls", "focused-task186-base-query-controls",
        "focused-task186-base-query-remaining", "focused-task186-base-cancellation",
        "focused-task186-base-legacy-isolation", "focused-task186-base-identity-controls", "focused-task186-base-descriptor-controls", "focused-task186-base-lifecycle-controls", "task186-query-reopen-child", "task186-production-isolation-child"
    };

    private sealed record LegacySeal(string Name, string Sha256);
    private static LegacySeal[] LegacySeals() => new[]
    {
        new LegacySeal("CollectBaseline.cs", "5a0e1e007c395cccf94126b2661e778dcbf1dc6721439bc2179fe0d969a19145"),
        new LegacySeal("baseline.sqlite", "0a0dc03bbf82dfb7af1915192c94cafd2f249157153d2beeb08ca2410401e7d5"),
        new LegacySeal("snapshot.json", "a956f702caf8b278ebecddb649e3c93c786507db97c75a176ad4225fcb2e32c4")
    };
    private static LegacySeal[] CaptureLegacySeals(string root) => LegacySeals()
        .Select(file => new LegacySeal(file.Name, HashFile(Path.Combine(root, file.Name)))).ToArray();
    private static void SaveLegacyEvidence(ProjectServicePaths paths, string name, byte[] bytes)
    {
        if (bytes.Length > 33554432) throw new InvalidDataException("legacy_evidence_file_size_limit");
        var evidence = Environment.GetEnvironmentVariable("RESDB_TASK186_BASE_EVIDENCE")
            ?? throw new InvalidOperationException("task186_legacy_evidence_required");
        File.WriteAllBytes(Path.Combine(paths.RunRoot, name), bytes);
        File.WriteAllBytes(Path.Combine(evidence, name), bytes);
    }

    private sealed record LegacyControlInput(string Id, string OrdinarySchema, string DevelopmentSchema, string OrdinaryJson, string DevelopmentJson);
    private static LegacyControlInput[] LegacyControlInputs() => new[]
    {
        (Id: "active", Ordinary: GenerationControlDocument.ActiveSchema, Development: ResourceBaseSchema.ActiveSchema),
        (Id: "manifest", Ordinary: GenerationControlDocument.ManifestSchema, Development: ResourceBaseSchema.ManifestSchema)
    }.Select(input =>
    {
        var ordinary = new GenerationControlDocument(input.Ordinary, "12345678-1234-4234-8234-123456789abc", "resdb.sqlite",
            AggregatorDatabase.SchemaIdentity, AggregatorDatabase.FactSchema, AggregatorDatabase.CoverageSchema,
            "valid_complete", ConfigHash, ConfigHash, 1).ToCanonicalBytes();
        var development = System.Text.Json.Nodes.JsonNode.Parse(ordinary)!;
        development["schema"] = input.Development;
        return new LegacyControlInput(input.Id, input.Ordinary, input.Development, Encoding.UTF8.GetString(ordinary), development.ToJsonString() + "\n");
    }).ToArray();

    internal static int RunLegacyIsolationControls(ProjectServicePaths paths)
    {
        paths.AssertOwned(paths.RunRoot);
        Directory.CreateDirectory(paths.RunRoot);
        var evidence = Environment.GetEnvironmentVariable("RESDB_TASK186_BASE_EVIDENCE")
            ?? throw new InvalidOperationException("task186_legacy_evidence_required");
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, WriteIndented = true };
        var ids = new[] { "L01", "L02" };
        var rows = new List<object>();
        void Report(string? failure)
        {
            var json = JsonSerializer.Serialize(new
            {
                schema = "task186-base-legacy-isolation-controls-v2", control_ids = ids,
                source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
                total = 2, passed = rows.Count, imported = 0, pending = ids.Skip(rows.Count).ToArray(), first_failure = failure, controls = rows,
                plan_sha256 = HashFile(Path.Combine(evidence, "legacy-isolation-plan.json"))
            }, options);
            SaveLegacyEvidence(paths, "task186-base-legacy-isolation-controls.json", Encoding.UTF8.GetBytes(json));
        }
        var sealedRoot = Environment.GetEnvironmentVariable("RESDB_TASK186_SEALED_BASELINE")
            ?? throw new InvalidOperationException("task186_sealed_baseline_required");
        if (!CaptureLegacySeals(sealedRoot).SequenceEqual(LegacySeals())) throw new InvalidDataException("legacy_plan_seal_drift");
        SaveLegacyEvidence(paths, "legacy-isolation-plan.json", Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            schema = "task186-base-legacy-isolation-plan-v2", control_ids = ids, imported = 0,
            expected_baseline_logical_sha256 = BaselineLogicalHash,
            sealed_files = LegacySeals(), expected_baseline_snapshot = JsonSerializer.Deserialize<JsonElement>(File.ReadAllBytes(Path.Combine(sealedRoot, "snapshot.json"))),
            legacy_inputs = new[] {
                new { branch="coverage", staging_schema=AggregatorDatabase.SchemaIdentity, coverage_schema=ResourceBaseSchema.CoverageSchema },
                new { branch="staging", staging_schema=ResourceBaseSchema.StagingSchema, coverage_schema=AggregatorDatabase.CoverageSchema } },
            legacy_expected_rejection = "legacy_query_entry_retired_for_task186_base",
            coverage_input = new { coverage_schema=ResourceBaseSchema.CoverageSchema, policy="DurableDefault", expected_exception="Rice.UnityResDB.FactAggregator.AggregatorContractException", expected_rejection="coverage_policy_invalid" },
            control_inputs = LegacyControlInputs(), control_expected_exception="Rice.UnityResDB.FactAggregator.PublicationContractException", control_expected_rejection="publication_schema_mismatch",
            metadata_assemblies = new[] { "UnityResDB.ProjectService.Poc.dll", "UnityResDB.FactAggregator.Poc.dll" },
            forbidden_type_fragments = new[] { "ResourceBase", "Task186" }, forbidden_methods = new[] { "PublishBase", "AttachResourceBaseStore" },
            artifact_names = new[] { "l01-v5-snapshot.json", "l01-v5.sqlite", "l02-graph-isolation.json", "l02-child.stdout.log", "l02-child.stderr.log", "l02-child-result.json", "l02-child-process.json" },
            l01 = "sealed fixture inputs unchanged; v5 hash matches; both legacy guard branches reject before nonexistent DB open",
            l02 = "isolated process loads ordinary assemblies; dev coverage/control/selectors reject; Base types/methods/selectors absent from PE metadata; bin/obj roots disjoint",
            child_process_count = 1, child_timeout_seconds = 30, child_memory_limit_bytes = 1073741824,
            stop_on_first_unexpected_failure = true, selectors = BaseSelectors,
            source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256")
        }, options)));
        SaveLegacyEvidence(paths, "l02-graph-isolation.json", File.ReadAllBytes(Environment.GetEnvironmentVariable("RESDB_TASK186_GRAPH_ISOLATION")!));
        Report(null);
        foreach (var id in ids)
        {
            try
            {
                rows.Add(id == "L01" ? LegacyBaseline(paths) : ProductionIsolation(paths));
                Report(null);
            }
            catch (Exception exception)
            {
                Report(id + ": " + exception.GetType().Name + ": " + exception.Message);
                throw;
            }
        }
        return 0;
    }

    private static object LegacyBaseline(ProjectServicePaths paths)
    {
        var sealedRoot = Environment.GetEnvironmentVariable("RESDB_TASK186_SEALED_BASELINE")
            ?? throw new InvalidOperationException("task186_sealed_baseline_required");
        var sealsBefore = CaptureLegacySeals(sealedRoot);
        if (!sealsBefore.SequenceEqual(LegacySeals())) throw new InvalidDataException("l01_sealed_baseline_drift");
        var root = paths.CreateCaseRoot("legacy-l01");
        var databasePath = Path.Combine(root, "baseline.sqlite");
        string beforeClose;
        // Identical inputs/order to the sealed CollectBaseline.cs; only typed calls
        // replace its reflection adapter. The expected hash predates Base wiring.
        var guid = "1234567890abcdef1234567890abcdef";
        var zeroGuid = "abcdef1234567890abcdef1234567890";
        var target = "11111111222222223333333344444444";
        var sourceHash = new string('a', 64);
        var metaHash = new string('b', 64);
        using (var database = new AggregatorDatabase(databasePath, null, "external-source-coverage-v1", AggregatorStoragePolicy.DurableDefault))
        {
            foreach (var item in new[] { (guid, "Assets/Generated/Base.anim"), (zeroGuid, "Assets/Generated/Zero.mat") })
            {
                database.AcceptIdentity(new AssetIdentityInput(item.Item1, item.Item2, "task186_generated", AssetNodeKind.Structured,
                    OutgoingCoverageKind.Structured, metaHash, sourceHash, "content_sha256_v1", sourceHash, 128L));
                var attemptId = "baseline-" + item.Item1;
                var started = new ProviderFileStarted(attemptId, item.Item2, item.Item1, "task186_generated_v1", "task186_baseline_v1");
                database.StartAttempt(started);
                var count = item.Item1 == guid ? 2 : 0;
                var bytes = 0;
                if (count != 0)
                {
                    var facts = Enumerable.Range(0, count).Select(index => new ReferenceFactInput(item.Item1, target,
                        ReferenceRelation.SerializedReference, new ReferenceEvidenceInput(item.Item2, "task186_generated_v1",
                            new SourceDocumentIdentity(0, 74L, 7400000L, false), "AnimationClip.generated[" + index + "]",
                            2L + index, 1L, 11500000L, 3, null))).ToArray();
                    var batch = FactBatchInput.Create(0, facts);
                    bytes = batch.SerializedByteCount;
                    database.WriteBatch(started, new FactBatchProduced(attemptId, item.Item2, batch));
                }
                database.CompleteAttempt(started, new ProviderFileCompleted(attemptId, item.Item2, count == 0 ? 0 : 1, count,
                    bytes, new ProviderAttemptEvidence(0L, 128L, 0)));
            }
            beforeClose = database.ValidateAndSnapshot().LogicalContentSha256;
        }
        var reopened = AggregatorDatabase.Inspect(databasePath, null, "inspect");
        if (beforeClose != BaselineLogicalHash || reopened.LogicalContentSha256 != BaselineLogicalHash ||
            reopened.SchemaVersion != 5 || reopened.CandidateStatus != "valid_complete" || reopened.AssetCount != 2 ||
            reopened.CompletedAttemptCount != 2 || reopened.EvidenceCount != 2 || reopened.EdgeCount != 1)
            throw new InvalidDataException("l01_v5_baseline_mismatch");
        if (!System.Text.Json.Nodes.JsonNode.DeepEquals(JsonSerializer.SerializeToNode(reopened),
            System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllBytes(Path.Combine(sealedRoot, "snapshot.json")))))
            throw new InvalidDataException("l01_baseline_snapshot_mismatch");
        SaveLegacyEvidence(paths, "l01-v5-snapshot.json", JsonSerializer.SerializeToUtf8Bytes(reopened));
        SaveLegacyEvidence(paths, "l01-v5.sqlite", File.ReadAllBytes(databasePath));
        var missingDatabase = Path.Combine(root, "must-not-open.sqlite");
        var identity = new ExternalQueryWireIdentity("12345678-1234-4234-8234-123456789abc", new string('a', 64), ConfigHash);
        var rejections = new List<object>();
        var treeBefore = BehaviorTree(root);
        foreach (var branch in new[] { "coverage", "staging" })
        {
            var generation = new PublishedGeneration("g1", branch == "staging" ? ResourceBaseSchema.StagingSchema : AggregatorDatabase.SchemaIdentity,
                "valid_complete", BaselineLogicalHash, ConfigHash, 1, root, missingDatabase, "missing-manifest", "missing-active", false,
                branch == "coverage" ? ResourceBaseSchema.CoverageSchema : AggregatorDatabase.CoverageSchema);
            if (File.Exists(missingDatabase)) throw new InvalidDataException("l01_legacy_database_preexists");
            var rejection = RequireQueryRejection<InvalidDataException>(() =>
            {
                using var unexpected = ExternalGenerationQuerySession.Open(identity, generation, CancellationToken.None);
            }, "legacy_query_entry_retired_for_task186_base");
            if (File.Exists(missingDatabase)) throw new InvalidDataException("l01_legacy_database_created");
            rejections.Add(new { branch, generation, rejection, database_absent_before = true, database_absent = true });
        }
        var sealsAfter = CaptureLegacySeals(sealedRoot); var treeAfter = BehaviorTree(root);
        if (!sealsBefore.SequenceEqual(sealsAfter) || !treeBefore.SequenceEqual(treeAfter)) throw new InvalidDataException("l01_rejection_changed_state");
        return new { id = "L01", passed = true, expected_logical_sha256 = BaselineLogicalHash, before_close_logical_sha256 = beforeClose,
            reopened_logical_sha256 = reopened.LogicalContentSha256, sealed_files_before = sealsBefore, sealed_files_after = sealsAfter,
            snapshot = JsonSerializer.SerializeToElement(reopened), database_sha256 = HashFile(databasePath), tree_before = treeBefore, tree_after = treeAfter,
            sealed_inputs_unchanged = true, fixture_adapter = "typed calls with identical sealed inputs/order", legacy_rejections = rejections };
    }

    private static object ProductionIsolation(ProjectServicePaths paths)
    {
        var root = paths.CreateCaseRoot("isolation-l02");
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("l02_host_missing");
        var receipt = Path.Combine(root, "child-result.json");
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(typeof(Task186BaseSnapshotContractTests).Assembly.Location);
        start.ArgumentList.Add("task186-production-isolation-child");
        start.ArgumentList.Add(root);
        start.ArgumentList.Add(receipt);
        using var child = Process.Start(start) ?? throw new InvalidOperationException("l02_child_start_failed");
        var childId = child.Id;
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        var elapsed = Stopwatch.StartNew();
        long peak = 0;
        var samples = 0;
        var exitDuringSample = false;
        var budgetExceeded = false;
        try
        {
            while (!child.WaitForExit(100))
            {
                try { child.Refresh(); peak = Math.Max(peak, child.WorkingSet64); samples++; }
                catch (InvalidOperationException) when (child.HasExited) { exitDuringSample = true; break; }
                if (elapsed.Elapsed.TotalSeconds >= 30 || peak > 1073741824)
                {
                    budgetExceeded = true;
                    throw new InvalidDataException("l02_child_budget_exceeded");
                }
            }
        }
        finally
        {
            if (!child.HasExited)
            {
                try { child.Kill(entireProcessTree: false); }
                catch (InvalidOperationException) when (child.HasExited) { }
            }
            child.WaitForExit();
            SaveLegacyEvidence(paths, "l02-child.stdout.log", Encoding.UTF8.GetBytes(stdout.GetAwaiter().GetResult()));
            SaveLegacyEvidence(paths, "l02-child.stderr.log", Encoding.UTF8.GetBytes(stderr.GetAwaiter().GetResult()));
            if (File.Exists(receipt)) SaveLegacyEvidence(paths, "l02-child-result.json", File.ReadAllBytes(receipt));
            SaveLegacyEvidence(paths, "l02-child-process.json", JsonSerializer.SerializeToUtf8Bytes(new
            {
                parent_process_id = Environment.ProcessId, child_process_id = childId, exit_code = child.ExitCode,
                elapsed_milliseconds = elapsed.ElapsedMilliseconds, observed_peak_working_set_bytes = peak, sample_count = samples,
                exit_during_sample = exitDuringSample, budget_exceeded = budgetExceeded, receipt_present = File.Exists(receipt)
            }));
        }
        if (child.ExitCode != 0 || !File.Exists(receipt)) throw new InvalidDataException("l02_child_failed");
        using var proof = JsonDocument.Parse(File.ReadAllText(receipt));
        if (!proof.RootElement.GetProperty("passed").GetBoolean() || proof.RootElement.GetProperty("process_id").GetInt32() != childId)
            throw new InvalidDataException("l02_receipt_invalid");
        return new { id = "L02", passed = true, parent_process_id = Environment.ProcessId, child_process_id = childId, actual = proof.RootElement.Clone() };
    }

    private sealed class ProductionContext : AssemblyLoadContext
    {
        private readonly AssemblyDependencyResolver resolver;
        public ProductionContext(string host) : base("task186-ordinary-production", isCollectible: true) => resolver = new(host);
        protected override Assembly? Load(AssemblyName name)
        {
            var path = resolver.ResolveAssemblyToPath(name);
            return path is null ? null : LoadFromAssemblyPath(path);
        }
    }

    internal static int ProductionIsolationChild(string root, string receipt)
    {
        var host = Environment.GetEnvironmentVariable("UNITY_RESDB_PRODUCTION_SIDECAR_PATH")
            ?? throw new InvalidOperationException("l02_production_host_required");
        var directory = Path.GetDirectoryName(host)!;
        var context = new ProductionContext(Path.ChangeExtension(host, ".dll"));
        var service = context.LoadFromAssemblyPath(Path.Combine(directory, "UnityResDB.ProjectService.Poc.dll"));
        var aggregator = context.LoadFromAssemblyPath(Path.Combine(directory, "UnityResDB.FactAggregator.Poc.dll"));
        var metadata = new List<object>();
        foreach (var assembly in new[] { service, aggregator })
        {
            using var stream = File.OpenRead(assembly.Location);
            using var pe = new PEReader(stream);
            var reader = pe.GetMetadataReader();
            var types = reader.TypeDefinitions.Select(h => reader.GetString(reader.GetTypeDefinition(h).Name)).ToArray();
            var methods = reader.MethodDefinitions.Select(h => reader.GetString(reader.GetMethodDefinition(h).Name)).ToArray();
            var forbiddenTypes = types.Where(n => n.Contains("ResourceBase", StringComparison.Ordinal) || n.Contains("Task186", StringComparison.Ordinal)).ToArray();
            var forbiddenMethods = methods.Where(n => n is "PublishBase" or "AttachResourceBaseStore").ToArray();
            var bytes = pe.GetMetadata().GetContent().ToArray();
            var forbiddenSelectors = BaseSelectors.Where(s => bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(s)) >= 0).ToArray();
            if (forbiddenTypes.Length != 0 || forbiddenMethods.Length != 0 || forbiddenSelectors.Length != 0)
                throw new InvalidDataException("l02_production_metadata_leak");
            if (AssemblyLoadContext.GetLoadContext(assembly) != context || !string.Equals(Path.GetDirectoryName(assembly.Location), directory, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("l02_loaded_wrong_graph");
            metadata.Add(new { path = assembly.Location, sha256 = HashFile(assembly.Location), type_count = types.Length,
                method_count = methods.Length, forbidden_types = forbiddenTypes, forbidden_methods = forbiddenMethods, forbidden_selectors = forbiddenSelectors });
        }
        var rejections = new List<object>();
        void ExpectCode(Action action, string typeName, string code, string input, object inputDetails)
        {
            try { action(); }
            catch (TargetInvocationException exception) when (exception.InnerException is { } inner && inner.GetType().Name == typeName &&
                (string?)inner.GetType().GetProperty("Code")?.GetValue(inner) == code)
            {
                rejections.Add(new { input, input_details = inputDetails, exception_type = inner.GetType().FullName, code });
                return;
            }
            throw new InvalidDataException("l02_expected_rejection_missing_" + input);
        }
        var databaseType = aggregator.GetType("Rice.UnityResDB.FactAggregator.AggregatorDatabase", throwOnError: true)!;
        var policyType = aggregator.GetType("Rice.UnityResDB.FactAggregator.AggregatorStoragePolicy", throwOnError: true)!;
        var databasePath = Path.Combine(root, "must-not-create.sqlite");
        if (File.Exists(databasePath)) throw new InvalidDataException("l02_production_dev_database_preexists");
        ExpectCode(() =>
        {
            using var unexpected = (IDisposable)Activator.CreateInstance(databaseType,
                new object?[] { databasePath, null, ResourceBaseSchema.CoverageSchema, Enum.Parse(policyType, "DurableDefault") })!;
        }, "AggregatorContractException", "coverage_policy_invalid", ResourceBaseSchema.CoverageSchema,
            new { database_path=databasePath, coverage_schema=ResourceBaseSchema.CoverageSchema, policy="DurableDefault", database_absent_before=true });
        if (File.Exists(databasePath)) throw new InvalidDataException("l02_production_created_dev_database");
        var controlType = aggregator.GetType("Rice.UnityResDB.FactAggregator.GenerationControlDocument", throwOnError: true)!;
        var parse = controlType.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static)!;
        var positives = new List<object>();
        foreach (var input in LegacyControlInputs())
        {
            var parsed = parse.Invoke(null, new object[] { Encoding.UTF8.GetBytes(input.OrdinaryJson), input.OrdinarySchema, "l02-positive-v5" })!;
            var canonical = Encoding.UTF8.GetString((byte[])controlType.GetMethod("ToCanonicalBytes")!.Invoke(parsed, null)!);
            if (canonical != input.OrdinaryJson) throw new InvalidDataException("l02_positive_control_payload_mismatch");
            positives.Add(new { id=input.Id, passed=true, input, parsed_canonical_json=canonical });
            ExpectCode(() => parse.Invoke(null, new object[] { Encoding.UTF8.GetBytes(input.DevelopmentJson), input.OrdinarySchema, "l02-dev-control" }),
                "PublicationContractException", "publication_schema_mismatch", input.DevelopmentSchema, input);
        }
        var program = service.GetType("Rice.UnityResDB.ProjectService.Program", throwOnError: true)!;
        var main = program.GetMethod("Main", BindingFlags.Public | BindingFlags.Static)!;
        var selectorRejections = new List<object>();
        foreach (var selector in BaseSelectors)
        {
            var originalError = Console.Error;
            using var error = new StringWriter();
            int exit;
            try { Console.SetError(error); exit = (int)main.Invoke(null, new object[] { new[] { selector } })!; }
            finally { Console.SetError(originalError); }
            var actualError = error.ToString();
            if (exit != 1 || !actualError.Contains("Unknown argument: " + selector, StringComparison.Ordinal))
                throw new InvalidDataException("l02_production_selector_admitted");
            selectorRejections.Add(new { selector, exit_code = exit, stderr = actualError });
        }
        File.WriteAllText(receipt, JsonSerializer.Serialize(new
        {
            schema = "task186-production-isolation-child-v2", process_id = Environment.ProcessId, passed = true,
            load_context = context.Name, metadata, rejections, selector_rejections = selectorRejections,
            child_root=root, dev_database_absent = true, positive_v5_controls = positives,
            source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
            graph_isolation = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("RESDB_TASK186_GRAPH_ISOLATION")!)).RootElement.Clone()
        }, new JsonSerializerOptions { PropertyNamingPolicy=JsonNamingPolicy.SnakeCaseLower, WriteIndented=true }));
        context.Unload();
        return 0;
    }

    internal static int RunCancellationControl(ProjectServicePaths paths)
    {
        paths.AssertOwned(paths.RunRoot);
        Directory.CreateDirectory(paths.RunRoot);
        var evidenceRoot = Environment.GetEnvironmentVariable("RESDB_TASK186_BASE_EVIDENCE")
            ?? throw new InvalidOperationException("task186_cancellation_evidence_root_required");
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, WriteIndented = true };
        object? row = null;
        void Save(string name, byte[] bytes)
        {
            if (bytes.Length > 33554432) throw new InvalidDataException("cancellation_evidence_file_size_limit");
            File.WriteAllBytes(Path.Combine(paths.RunRoot, name), bytes);
            File.WriteAllBytes(Path.Combine(evidenceRoot, name), bytes);
        }
        void WriteReport(string? failure)
        {
            var json = JsonSerializer.Serialize(new
            {
                schema = "task186-base-cancellation-controls-v2",
                source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
                control_ids = new[] { "C01" }, total = 1, passed = row is null ? 0 : 1, imported = 0,
                pending = row is null ? new[] { "C01" } : Array.Empty<string>(),
                first_failure = failure, controls = row is null ? Array.Empty<object>() : new[] { row },
                plan_sha256 = HashFile(Path.Combine(evidenceRoot, "cancellation-plan.json"))
            }, options);
            Save("task186-base-cancellation-controls.json", Encoding.UTF8.GetBytes(json));
        }
        Save("cancellation-plan.json", Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            schema = "task186-base-cancellation-plan-v2", control_ids = new[] { "C01" }, imported = 0,
            cancellation_point = "AfterActivePointerTempWrite",
            expected_exception = "System.OperationCanceledException", expected_cancellation_count = 1,
            expected_visits = Enum.GetValues<PublicationFailurePoint>().Select(point => point.ToString()).ToArray(),
            expected_staging_count = 0, expected_g2_committed = true, expected_pointer_temp_count = 1,
            expected = "matching-token OperationCanceledException; active bytes unchanged; held G1 view and closed/reopened G1 match all fields",
            expected_g1 = QueryExpected(1), expected_g2 = QueryExpected(2),
            g1_messages = LifecycleMessages(QueryExpected(1)).Select(message => new { type=message.GetType().Name, payload=JsonSerializer.SerializeToElement(message,message.GetType(),options) }),
            g2_messages = LifecycleMessages(QueryExpected(2)).Select(message => new { type=message.GetType().Name, payload=JsonSerializer.SerializeToElement(message,message.GetType(),options) }),
            artifact_names = new[] { "c01-active-before.json", "c01-active-after.json", "c01-g1.sqlite", "c01-g2.sqlite", "c01-g2-manifest.json", "c01-active-temp.json" },
            source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
            child_process_count = 0, stop_on_first_unexpected_failure = true
        }, options)));
        WriteReport(null);
        try
        {
            var caseRoot = paths.CreateCaseRoot("cancellation-c01");
            var root = Path.Combine(caseRoot, "publication");
            PublishQueryCandidate(caseRoot, root, 1);
            var activePath = Path.Combine(root, "active-generation.json");
            var pointerBefore = File.ReadAllBytes(activePath);
            var oldDatabase = Path.Combine(root, "generations", "g1", "resdb.sqlite");
            var oldDatabaseHash = HashFile(oldDatabase);
            var oldTreeBefore = BehaviorTree(Path.GetDirectoryName(oldDatabase)!);
            ResourceBaseSnapshot g1Snapshot;
            using (var store = ResourceBaseSnapshotStore.OpenReadOnly(oldDatabase)) g1Snapshot = store.ReadSnapshot(ProjectId, InstanceId, ConfigHash);
            AssertBehaviorSnapshot(g1Snapshot, QueryExpected(1));
            if (ReadActiveGeneration(root) != "g1") throw new InvalidDataException("c01_initial_active_invalid");
            ResourceBaseQueryResult[] heldBefore, heldResults;
            string[] identityRejections;
            using var cancellation = new CancellationTokenSource();
            var injector = new CancelBeforePointerCommit(cancellation);
            var cancelled = false;
            string? exceptionType = null;
            var exceptionTokenRequested = false;
            var exceptionTokenCanBeCanceled = false;
            using (var heldSession = OpenQuery(root))
            {
                heldBefore = AssertQuery(heldSession, 1);
                try
                {
                    PublishQueryCandidate(caseRoot, root, 2, injector, cancellation.Token);
                }
                catch (OperationCanceledException exception) when (exception.GetType() == typeof(OperationCanceledException) && exception.CancellationToken == cancellation.Token)
                {
                    cancelled = true;
                    exceptionType = exception.GetType().FullName;
                    exceptionTokenRequested = exception.CancellationToken.IsCancellationRequested;
                    exceptionTokenCanBeCanceled = exception.CancellationToken.CanBeCanceled;
                }
                if (!cancelled || !cancellation.IsCancellationRequested || injector.CancellationCount != 1 ||
                    !exceptionTokenRequested || !exceptionTokenCanBeCanceled || injector.RequestedBeforeCancel != false || injector.RequestedAfterCancel != true ||
                    !injector.Visits.SequenceEqual(Enum.GetValues<PublicationFailurePoint>()))
                    throw new InvalidDataException("c01_expected_cancellation_missing");
                heldResults = AssertQuery(heldSession, 1);
                identityRejections = QueryExpected(2).Select(resource => RequireQueryRejection<InvalidDataException>(
                    () => heldSession.GetBase(resource.Identity.ResourceGuid, resource.Identity), "resource_identity_mismatch")).ToArray();
            }
            // The held session and all stores are now closed. Reopen through
            // the active pointer to prove the original generation still wins.
            ResourceBaseQueryResult[] reopenedResults;
            using (var reopened = OpenQuery(root)) reopenedResults = AssertQuery(reopened, 1);
            var pointerAfter = File.ReadAllBytes(activePath);
            var oldTreeAfter = BehaviorTree(Path.GetDirectoryName(oldDatabase)!);
            var g2Root = Path.Combine(root, "generations", "g2");
            var stages = Directory.GetDirectories(Path.Combine(root, "staging"));
            var temps = Directory.GetFiles(root, "active-generation.json.tmp.*");
            if (!pointerBefore.SequenceEqual(pointerAfter) || HashFile(oldDatabase) != oldDatabaseHash ||
                !oldTreeBefore.SequenceEqual(oldTreeAfter) || ReadActiveGeneration(root) != "g1" || !Directory.Exists(g2Root) ||
                stages.Length != 0 || temps.Length != 1)
                throw new InvalidDataException("c01_publication_state_changed");
            var g2Database = Path.Combine(g2Root, "resdb.sqlite");
            var g2Hash = HashFile(g2Database);
            ResourceBaseSnapshot g2Snapshot, persistedSnapshot;
            using (var store = ResourceBaseSnapshotStore.OpenReadOnly(Path.Combine(caseRoot, "g2.sqlite"))) g2Snapshot = store.ReadSnapshot(ProjectId, InstanceId, ConfigHash);
            using (var store = ResourceBaseSnapshotStore.OpenReadOnly(g2Database)) persistedSnapshot = store.ReadSnapshot(ProjectId, InstanceId, ConfigHash);
            AssertBehaviorSnapshot(g2Snapshot, QueryExpected(2)); AssertBehaviorSnapshot(persistedSnapshot, QueryExpected(2));
            if (g2Hash != HashFile(Path.Combine(caseRoot, "g2.sqlite")) || JsonSerializer.Serialize(g2Snapshot) != JsonSerializer.Serialize(persistedSnapshot))
                throw new InvalidDataException("c01_g2_copy_mismatch");
            var manifestPath = Path.Combine(g2Root, "generation.json");
            var manifest = JsonSerializer.Deserialize<JsonElement>(File.ReadAllBytes(manifestPath));
            var temporary = JsonSerializer.Deserialize<JsonElement>(File.ReadAllBytes(temps[0]));
            foreach (var control in new[] { manifest, temporary })
            {
                if (control.GetProperty("generation").GetString() != "g2" || control.GetProperty("schema_version").GetInt32() != ResourceBaseSchema.UserVersion ||
                    control.GetProperty("database_file").GetString() != "resdb.sqlite" || control.GetProperty("database_sha256").GetString() != g2Hash ||
                    control.GetProperty("database_bytes").GetInt64() != new FileInfo(g2Database).Length || control.GetProperty("logical_content_sha256").GetString() != g2Snapshot.LogicalContentSha256 ||
                    control.GetProperty("staging_schema").GetString() != ResourceBaseSchema.StagingSchema || control.GetProperty("coverage_schema").GetString() != ResourceBaseSchema.CoverageSchema ||
                    control.GetProperty("scope_kind").GetString() != ResourceBaseSchema.ScopeKind)
                    throw new InvalidDataException("c01_g2_control_mismatch");
            }
            if (manifest.GetProperty("schema").GetString() != ResourceBaseSchema.ManifestSchema || temporary.GetProperty("schema").GetString() != ResourceBaseSchema.ActiveSchema)
                throw new InvalidDataException("c01_g2_control_schema");
            // Every query/store is closed. Export synchronously before runner cleanup.
            Save("c01-active-before.json", pointerBefore); Save("c01-active-after.json", pointerAfter);
            Save("c01-g1.sqlite", File.ReadAllBytes(oldDatabase)); Save("c01-g2.sqlite", File.ReadAllBytes(g2Database));
            Save("c01-g2-manifest.json", File.ReadAllBytes(manifestPath)); Save("c01-active-temp.json", File.ReadAllBytes(temps[0]));
            row = new
            {
                id = "C01", passed = true, cancellation_point = "AfterActivePointerTempWrite",
                cancellation_observed = cancelled, cancellation_token_matched = true, cancellation_count = injector.CancellationCount,
                exception_type = exceptionType, exception_token_requested = exceptionTokenRequested, exception_token_can_be_canceled = exceptionTokenCanBeCanceled,
                requested_before_cancel = injector.RequestedBeforeCancel, requested_after_cancel = injector.RequestedAfterCancel,
                visits = injector.Visits.Select(point => point.ToString()).ToArray(),
                active_before = "g1", active_after = "g1", active_bytes_unchanged = true,
                active_before_sha256 = HashFile(Path.Combine(evidenceRoot, "c01-active-before.json")),
                active_after_sha256 = HashFile(Path.Combine(evidenceRoot, "c01-active-after.json")),
                old_database_sha256 = oldDatabaseHash, old_database_unchanged = true,
                g2_database_sha256 = g2Hash, committed_g2_not_active = true, staging_count = stages.Length,
                pointer_temp_count = temps.Length, temporary_pointer_relative = Path.GetRelativePath(root, temps[0]).Replace('\\','/'),
                expected = QueryExpected(1), expected_g2 = QueryExpected(2), held_before_actual = heldBefore, held_view_actual = heldResults, reopened_actual = reopenedResults,
                g2_identity_rejections = identityRejections, g1_snapshot = g1Snapshot, g2_snapshot = g2Snapshot, persisted_g2_snapshot = persistedSnapshot,
                g1_tree_before = oldTreeBefore, g1_tree_after = oldTreeAfter, publication_tree = BehaviorTree(root),
                g2_manifest = manifest, temporary_pointer = temporary
            };
            WriteReport(null);
            return 0;
        }
        catch (Exception exception)
        {
            WriteReport("C01: " + exception.GetType().Name + ": " + exception.Message);
            throw;
        }
    }

    private sealed class CancelBeforePointerCommit : IPublicationFailureInjector
    {
        private readonly CancellationTokenSource cancellation;
        public CancelBeforePointerCommit(CancellationTokenSource cancellation) => this.cancellation = cancellation;
        public int CancellationCount { get; private set; }
        public List<PublicationFailurePoint> Visits { get; } = new();
        public bool? RequestedBeforeCancel { get; private set; }
        public bool? RequestedAfterCancel { get; private set; }
        public void Hit(PublicationFailurePoint point)
        {
            Visits.Add(point);
            if (point != PublicationFailurePoint.AfterActivePointerTempWrite) return;
            CancellationCount++;
            RequestedBeforeCancel = cancellation.IsCancellationRequested;
            cancellation.Cancel();
            RequestedAfterCancel = cancellation.IsCancellationRequested;
        }
    }

    internal static int RunQueryControls(ProjectServicePaths paths, bool remainingOnly = false)
    {
        paths.AssertOwned(paths.RunRoot);
        Directory.CreateDirectory(paths.RunRoot);
        var rows = new List<object>();
        var ids = remainingOnly ? new[] { "Q02", "Q03" } : new[] { "Q01", "Q02", "Q03" };
        var evidenceRoot = Environment.GetEnvironmentVariable("RESDB_TASK186_BASE_EVIDENCE")
            ?? throw new InvalidOperationException("task186_query_evidence_root_required");
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, WriteIndented = true };
        void WriteReport(string? firstFailure)
        {
            var report = new
            {
                schema = "task186-base-query-controls-v2",
                source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
                control_ids = ids,
                imported = 0,
                total = ids.Length,
                passed = rows.Count,
                pending = ids.Skip(rows.Count).ToArray(),
                first_failure = firstFailure,
                controls = rows,
                plan_sha256 = HashFile(Path.Combine(evidenceRoot,"query-plan.json"))
            };
            var json = JsonSerializer.Serialize(report, options);
            File.WriteAllText(Path.Combine(paths.RunRoot, "task186-base-query-controls.json"), json);
            File.WriteAllText(Path.Combine(evidenceRoot, "task186-base-query-controls.json"), json);
        }
        var planJson=JsonSerializer.Serialize(new
        {
            schema = "task186-base-query-plan-v2",control_ids=ids,imported=0,
            expected_g1=QueryExpected(1),expected_g2=QueryExpected(2),
            g1_messages=LifecycleMessages(QueryExpected(1)).Select(message=>new{type=message.GetType().Name,payload=JsonSerializer.SerializeToElement(message,message.GetType(),options)}),
            g2_messages=LifecycleMessages(QueryExpected(2)).Select(message=>new{type=message.GetType().Name,payload=JsonSerializer.SerializeToElement(message,message.GetType(),options)}),
            child_rejections=QueryChildInputs(),
            q03_mutations=new[]{new{id="manifest",relative_path="generations/g2/generation.json",expected_rejection="resource_base_manifest_invalid"},
                new{id="database-hash",relative_path="generations/g2/resdb.sqlite",expected_rejection="resource_base_active_hash_invalid"}},
            artifact_names=(remainingOnly?Array.Empty<string>():new[]{"q01-active-before.json","q01-active-after.json"})
                .Concat(new[]{"q02-child.stdout.log","q02-child.stderr.log","q02-child-result.json","q02-child-process.json"})
                .Concat(new[]{"manifest","database-hash"}.SelectMany(mutation=>new[]{"manifest-before.json","manifest-after.json","active-before.json","active-after.json","database.sqlite"}
                    .Select(suffix=>"q03-"+mutation+"-"+suffix))).ToArray(),
            controls = new[]
            {
                new { id = "Q01", expected = "G1 session stays G1 across G2 publication; new session reads G2; both resources match all fields" },
                new { id = "Q02", expected = "one new process reopens G2 with all fields; wrong project/instance/config and out-of-scope GUID rejected" },
                new { id = "Q03", expected = "candidate path unavailable; independent malformed manifest and database hash controls reject G2 without fallback to G1" }
            }.Where(control => ids.Contains(control.id)).ToArray(),
            resources_per_candidate = 2,
            child_process_count = 1,
            child_timeout_seconds = 30,
            child_memory_limit_bytes = 1073741824,
            stop_on_first_unexpected_failure = true,
            source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256")
        }, options);
        SaveQueryEvidence(paths,"query-plan.json",Encoding.UTF8.GetBytes(planJson));
        WriteReport(null);
        foreach (var id in ids)
        {
            try
            {
                rows.Add(id switch
                {
                    "Q01" => QueryFixedViews(paths),
                    "Q02" => QueryReopenInChild(paths),
                    "Q03" => QueryRejectInvalidPublication(paths),
                    _ => throw new InvalidOperationException(id)
                });
                WriteReport(null);
            }
            catch (Exception exception)
            {
                WriteReport(id + ": " + exception.GetType().Name + ": " + exception.Message);
                throw;
            }
        }
        return 0;
    }

    private static ResourceBaseQueryResult[] QueryExpected(int version)
    {
        return new[] { "44444444444444444444444444444444", "55555555555555555555555555555555" }
            .Select(guid =>
            {
                var identity = Identity(guid) with { SourceHash = Hash(guid + ":g" + version) };
                var fact = Fact(identity, 0, version == 1 ? "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa" : "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "field-g" + version)
                    with { DocumentIndex = 0, DocumentClassId = 74, DocumentAnchor = 7400000, DocumentStripped = false, TargetFileId = 2800000, MetaFirstType = "Texture2D", MetaFirstAssembly = "UnityEngine", MetaFirstName = "generated-g" + version };
                return new ResourceBaseQueryResult(ResourceBaseSchema.QuerySchema, ResourceBaseSchema.ScopeKind, "g" + version,
                    identity, "Complete", "complete", new[] { fact },
                    new[] { new ResourceBaseDiagnostic(guid, 0, "diag-g" + version, "SerializedReference", identity.LogicalPath, 0, 74, 7400000, false, "diagnostic-field", 3, 4, null, "0", "3") },
                    new[] { new ResourceBaseDeferredField(guid, 0, "deferred-g" + version) }, identity);
            }).ToArray();
    }

    private static void PublishQueryCandidate(string caseRoot, string publicationRoot, int version,
        IPublicationFailureInjector? failureInjector = null, CancellationToken cancellationToken = default)
    {
        var expected = QueryExpected(version);
        var candidatePath = Path.Combine(caseRoot, "g" + version + ".sqlite");
        CreateLifecycleCandidate(candidatePath, expected);
        using var store = ResourceBaseSnapshotStore.OpenReadOnly(candidatePath);
        new ResourceBaseSnapshotPublisher(publicationRoot, failureInjector).Publish(store, "g" + version, cancellationToken);
    }

    private static ResourceBaseQuerySession OpenQuery(string root) =>
        new ResourceBaseSnapshotPublisher(root).OpenActive(ProjectId, InstanceId, ConfigHash)
        ?? throw new InvalidDataException("query_active_missing");

    private static ResourceBaseQueryResult[] AssertQuery(ResourceBaseQuerySession session, int version)
    {
        return QueryExpected(version).Select(expected =>
        {
            var actual = session.GetBase(expected.Identity.ResourceGuid, expected.Identity);
            if (actual.QuerySchema != expected.QuerySchema || actual.ScopeKind != expected.ScopeKind ||
                actual.Generation != expected.Generation || actual.Identity != expected.Identity || actual.DescriptorIdentity != expected.DescriptorIdentity ||
                actual.Status != expected.Status || actual.Reason != expected.Reason ||
                !actual.Facts.SequenceEqual(expected.Facts) || !actual.Diagnostics.SequenceEqual(expected.Diagnostics) ||
                !actual.DeferredFields.SequenceEqual(expected.DeferredFields))
                throw new InvalidDataException("query_payload_mismatch_g" + version);
            return actual;
        }).ToArray();
    }

    private static object QueryFixedViews(ProjectServicePaths paths)
    {
        var caseRoot = paths.CreateCaseRoot("query-q01");
        var root = Path.Combine(caseRoot, "publication");
        PublishQueryCandidate(caseRoot, root, 1);
        var beforePointer=File.ReadAllBytes(Path.Combine(root,"active-generation.json"));
        var oldRoot=Path.Combine(root,"generations","g1");var oldTree=BehaviorTree(oldRoot);
        using var oldSession = OpenQuery(root);
        var beforeResults=AssertQuery(oldSession, 1);
        PublishQueryCandidate(caseRoot, root, 2);
        var oldResults = AssertQuery(oldSession, 1);
        using var newSession = OpenQuery(root);
        var newResults = AssertQuery(newSession, 2);
        var expectedG2 = QueryExpected(2)[0];
        var rejected = RequireQueryRejection<InvalidDataException>(() => oldSession.GetBase(expectedG2.Identity.ResourceGuid, expectedG2.Identity), "resource_identity_mismatch");
        var afterPointer=File.ReadAllBytes(Path.Combine(root,"active-generation.json"));var afterTree=BehaviorTree(oldRoot);
        if(!oldTree.SequenceEqual(afterTree)||beforePointer.SequenceEqual(afterPointer)||ReadActiveGeneration(root)!="g2")
            throw new InvalidDataException("query_fixed_view_publication_mismatch");
        SaveQueryEvidence(paths,"q01-active-before.json",beforePointer);SaveQueryEvidence(paths,"q01-active-after.json",afterPointer);
        return new { id = "Q01", passed = true, expected_g1 = QueryExpected(1), held_before_g1=beforeResults,actual_g1 = oldResults,
            expected_g2 = QueryExpected(2), actual_g2 = newResults, cross_generation_identity_rejection = rejected,
            g1_tree_before=oldTree,g1_tree_after=afterTree,active_before="g1",active_after="g2",
            active_before_sha256=Convert.ToHexString(SHA256.HashData(beforePointer)).ToLowerInvariant(),
            active_after_sha256=Convert.ToHexString(SHA256.HashData(afterPointer)).ToLowerInvariant() };
    }

    private static object QueryReopenInChild(ProjectServicePaths paths)
    {
        var caseRoot = paths.CreateCaseRoot("query-q02");
        var root = Path.Combine(caseRoot, "publication");
        PublishQueryCandidate(caseRoot, root, 1);
        PublishQueryCandidate(caseRoot, root, 2);
        var treeBefore=BehaviorTree(root);
        // Every store and session is disposed before the only child starts.
        var childResultPath = Path.Combine(caseRoot, "child-result.json");
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("query_child_host_missing");
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(typeof(Task186BaseSnapshotContractTests).Assembly.Location);
        start.ArgumentList.Add("task186-query-reopen-child");
        start.ArgumentList.Add(root);
        start.ArgumentList.Add(childResultPath);
        using var child = Process.Start(start) ?? throw new InvalidOperationException("query_child_start_failed");
        var childId = child.Id;
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        var elapsed = Stopwatch.StartNew();
        long peak = 0;
        var sampleCount = 0;
        var exitDuringSample = false;
        var budgetExceeded = false;
        try
        {
            while (!child.WaitForExit(100))
            {
                try
                {
                    child.Refresh();
                    peak = Math.Max(peak, child.WorkingSet64);
                    sampleCount++;
                }
                catch (InvalidOperationException) when (child.HasExited)
                {
                    // An exited process has no working set. Its exit code and
                    // query receipt must still pass the checks below.
                    exitDuringSample = true;
                    break;
                }
                if (elapsed.Elapsed.TotalSeconds >= 30 || peak > 1073741824)
                {
                    budgetExceeded = true;
                    throw new InvalidDataException("query_child_budget_exceeded");
                }
            }
        }
        finally
        {
            // This Process instance is the only child started by Q02. On an
            // observation failure, stop only that owned child before export.
            if (!child.HasExited)
            {
                try { child.Kill(entireProcessTree: false); }
                catch (InvalidOperationException) when (child.HasExited) { }
            }
            child.WaitForExit();
            SaveQueryEvidence(paths,"q02-child.stdout.log",Encoding.UTF8.GetBytes(stdout.GetAwaiter().GetResult()));
            SaveQueryEvidence(paths,"q02-child.stderr.log",Encoding.UTF8.GetBytes(stderr.GetAwaiter().GetResult()));
            if (File.Exists(childResultPath))
                SaveQueryEvidence(paths,"q02-child-result.json",File.ReadAllBytes(childResultPath));
            SaveQueryEvidence(paths,"q02-child-process.json",Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
            {
                parent_process_id = Environment.ProcessId,
                child_process_id = childId,
                exit_code = child.ExitCode,
                elapsed_milliseconds = elapsed.ElapsedMilliseconds,
                observed_peak_working_set_bytes = peak,
                sample_count = sampleCount,
                exit_during_sample = exitDuringSample,
                budget_exceeded = budgetExceeded,
                receipt_present = File.Exists(childResultPath)
            })));
        }
        var output = stdout.GetAwaiter().GetResult();
        var error = stderr.GetAwaiter().GetResult();
        if (child.ExitCode != 0) throw new InvalidDataException("query_child_failed: " + error + output);
        using var proof = JsonDocument.Parse(File.ReadAllText(childResultPath));
        var actual = proof.RootElement;
        if (actual.GetProperty("process_id").GetInt32() != childId || childId == Environment.ProcessId ||
            !actual.GetProperty("passed").GetBoolean()) throw new InvalidDataException("query_child_proof_invalid");
        var treeAfter=BehaviorTree(root);if(!treeBefore.SequenceEqual(treeAfter))throw new InvalidDataException("query_child_changed_publication");
        return new { id = "Q02", passed = true, parent_process_id = Environment.ProcessId, child_process_id = childId, child_exit_code = child.ExitCode,
            observed_peak_working_set_bytes = peak, sample_count = sampleCount, exit_during_sample = exitDuringSample, elapsed_milliseconds = elapsed.ElapsedMilliseconds,
            expected = QueryExpected(2), actual = actual.Clone(),publication_tree_before=treeBefore,publication_tree_after=treeAfter };
    }

    private static void SaveQueryEvidence(ProjectServicePaths paths,string name,byte[] bytes)
    {
        if(bytes.Length>33554432)throw new InvalidDataException("query_evidence_file_size_limit");
        var evidence=Environment.GetEnvironmentVariable("RESDB_TASK186_BASE_EVIDENCE")??throw new InvalidOperationException("query_evidence_required");
        File.WriteAllBytes(Path.Combine(paths.RunRoot,name),bytes);File.WriteAllBytes(Path.Combine(evidence,name),bytes);
    }

    private sealed record QueryChildInput(string Id,string ProjectId,string InstanceId,string ConfigHash,string ResourceGuid,string ExpectedRejection);
    private static QueryChildInput[] QueryChildInputs()=>new[] {
        new QueryChildInput("Q02.project","wrong-project",InstanceId,ConfigHash,QueryExpected(2)[0].Identity.ResourceGuid,"resource_base_project_identity_mismatch"),
        new QueryChildInput("Q02.instance",ProjectId,"wrong-instance",ConfigHash,QueryExpected(2)[0].Identity.ResourceGuid,"resource_base_project_identity_mismatch"),
        new QueryChildInput("Q02.config",ProjectId,InstanceId,new string('1',64),QueryExpected(2)[0].Identity.ResourceGuid,"resource_base_project_identity_mismatch"),
        new QueryChildInput("Q02.scope",ProjectId,InstanceId,ConfigHash,"66666666666666666666666666666666","resource_not_in_scope") };

    internal static int QueryReopenChild(string root, string resultPath)
    {
        using var session = OpenQuery(root);
        var results = AssertQuery(session, 2);
        var publisher = new ResourceBaseSnapshotPublisher(root);
        var rejections = new List<object>();
        foreach(var input in QueryChildInputs())
        {
            var rejection=input.Id=="Q02.scope"?RequireQueryRejection<KeyNotFoundException>(
                ()=>session.GetBase(input.ResourceGuid,Identity(input.ResourceGuid)),input.ExpectedRejection):RequireQueryRejection<InvalidDataException>(
                ()=>{using var unexpected=publisher.OpenActive(input.ProjectId,input.InstanceId,input.ConfigHash);},input.ExpectedRejection);
            rejections.Add(new {id=input.Id,passed=true,input,rejection});
        }
        File.WriteAllText(resultPath, JsonSerializer.Serialize(new { process_id = Environment.ProcessId, passed = true, results, rejections,
            source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256") },
            new JsonSerializerOptions {PropertyNamingPolicy=JsonNamingPolicy.SnakeCaseLower,WriteIndented=true}));
        return 0;
    }

    private static object QueryRejectInvalidPublication(ProjectServicePaths paths)
    {
        var caseRoot = paths.CreateCaseRoot("query-q03");
        var candidateRoot = Path.Combine(caseRoot, "unpublished");
        Directory.CreateDirectory(candidateRoot);
        var candidatePath = Path.Combine(candidateRoot, "candidate.sqlite");
        CreateLifecycleCandidate(candidatePath, QueryExpected(1));
        using (var store = ResourceBaseSnapshotStore.OpenReadOnly(candidatePath))
            AssertBehaviorSnapshot(store.ReadSnapshot(ProjectId, InstanceId, ConfigHash), QueryExpected(1));
        var candidateBefore = BehaviorTree(candidateRoot);
        string? candidateRejection = null;
        try
        {
            using var unexpected = new ResourceBaseSnapshotPublisher(candidatePath).OpenActive(ProjectId, InstanceId, ConfigHash);
        }
        catch (IOException exception) when (exception.GetType() == typeof(IOException))
        {
            candidateRejection = exception.GetType().Name;
        }
        if (candidateRejection is null) throw new InvalidDataException("candidate_file_accepted_as_root");
        using (var unexpected = new ResourceBaseSnapshotPublisher(candidateRoot).OpenActive(ProjectId, InstanceId, ConfigHash))
            if (unexpected is not null) throw new InvalidDataException("unpublished_candidate_became_active");
        var candidateAfter = BehaviorTree(candidateRoot);
        if (!candidateBefore.SequenceEqual(candidateAfter)) throw new InvalidDataException("query_candidate_changed");

        var rejected = new List<object>();
        foreach (var mutation in new[] { "manifest", "database-hash" })
        {
            var mutationRoot = Path.Combine(caseRoot, mutation);
            Directory.CreateDirectory(mutationRoot);
            var root = Path.Combine(mutationRoot, "publication");
            PublishQueryCandidate(mutationRoot, root, 1);
            PublishQueryCandidate(mutationRoot, root, 2);
            ResourceBaseQueryResult[] validG1, validG2;
            using (var valid = OpenQuery(root)) validG2 = AssertQuery(valid, 2);
            var pointerBefore = File.ReadAllBytes(Path.Combine(root, "active-generation.json"));
            var oldDatabase = Path.Combine(root, "generations", "g1", "resdb.sqlite");
            using (var valid = ResourceBaseQuerySession.Open(oldDatabase, "g1", ProjectId, InstanceId, ConfigHash)) validG1 = AssertQuery(valid, 1);
            var treeBefore = BehaviorTree(root);
            var oldTreeBefore = BehaviorTree(Path.GetDirectoryName(oldDatabase)!);
            var generationRoot = Path.Combine(root, "generations", "g2");
            var manifestPath = Path.Combine(generationRoot, "generation.json");
            var manifestBefore = File.ReadAllBytes(manifestPath);
            var database = Path.Combine(generationRoot, "resdb.sqlite");
            var databaseHashBefore = HashFile(database);
            var tablesBefore = CaptureHashTables(database);
            var expectedError = mutation == "manifest" ? "resource_base_manifest_invalid" : "resource_base_active_hash_invalid";
            if (mutation == "manifest")
            {
                var manifest = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(manifestPath))!;
                manifest["generation"] = "wrong-generation";
                File.WriteAllText(manifestPath, manifest.ToJsonString());
            }
            else
            {
                using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = database, Mode = SqliteOpenMode.ReadWrite, Pooling = false }.ToString());
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "UPDATE resource_base_diagnostics SET code='tampered';";
                if (command.ExecuteNonQuery() != 2) throw new InvalidDataException("query_hash_mutation_count");
            }
            var manifestAfter = File.ReadAllBytes(manifestPath);
            var databaseHashAfter = HashFile(database);
            var tablesAfter = CaptureHashTables(database);
            var expectedManifest = System.Text.Json.Nodes.JsonNode.Parse(manifestBefore)!;
            if (mutation == "manifest") expectedManifest["generation"] = "wrong-generation";
            if (!System.Text.Json.Nodes.JsonNode.DeepEquals(expectedManifest, System.Text.Json.Nodes.JsonNode.Parse(manifestAfter)))
                throw new InvalidDataException("query_manifest_mutation_not_exact");
            var changedRows = 0;
            var expectedTables = tablesBefore.Select(table =>
            {
                if (mutation != "database-hash" || table.Name != "resource_base_diagnostics") return table;
                var column = Array.IndexOf(table.Columns, "code");
                if (column < 0) throw new InvalidDataException("query_diagnostic_code_missing");
                return table with { Rows = CanonicalHashRows(table.Rows.Select(original =>
                {
                    var row = (object?[])original.Clone(); row[column] = "tampered"; changedRows++; return row;
                })) };
            }).ToArray();
            if (tablesBefore.Length != 14 || changedRows != (mutation == "manifest" ? 0 : 2) ||
                JsonSerializer.Serialize(expectedTables) != JsonSerializer.Serialize(tablesAfter) ||
                (databaseHashBefore == databaseHashAfter) != (mutation == "manifest"))
                throw new InvalidDataException("query_database_mutation_not_exact");
            var target = mutation == "manifest" ? "generations/g2/generation.json" : "generations/g2/resdb.sqlite";
            var treeMutated = BehaviorTree(root);
            var expectedTree = treeBefore.Select(entry => entry.Path == target ? entry with { Sha256 = HashFile(Path.Combine(root, target)) } : entry).ToArray();
            if (!expectedTree.SequenceEqual(treeMutated) || treeBefore.SequenceEqual(treeMutated))
                throw new InvalidDataException("query_mutation_tree_not_exact");
            var error = RequireQueryRejection<InvalidDataException>(() => { using var unexpected = OpenQuery(root); }, expectedError);
            ResourceBaseQueryResult[] oldResults;
            using (var oldSession = ResourceBaseQuerySession.Open(oldDatabase, "g1", ProjectId, InstanceId, ConfigHash)) oldResults = AssertQuery(oldSession, 1);
            var pointerAfter = File.ReadAllBytes(Path.Combine(root, "active-generation.json"));
            var treeAfter = BehaviorTree(root); var oldTreeAfter = BehaviorTree(Path.GetDirectoryName(oldDatabase)!);
            if (!pointerBefore.SequenceEqual(pointerAfter) || !oldTreeBefore.SequenceEqual(oldTreeAfter) ||
                !treeMutated.SequenceEqual(treeAfter) || ReadActiveGeneration(root) != "g2")
                throw new InvalidDataException("query_rejection_changed_publication");
            var prefix = "q03-" + mutation + "-";
            SaveQueryEvidence(paths, prefix + "manifest-before.json", manifestBefore);
            SaveQueryEvidence(paths, prefix + "manifest-after.json", manifestAfter);
            SaveQueryEvidence(paths, prefix + "active-before.json", pointerBefore);
            SaveQueryEvidence(paths, prefix + "active-after.json", pointerAfter);
            SaveQueryEvidence(paths, prefix + "database.sqlite", File.ReadAllBytes(database));
            rejected.Add(new { mutation, relative_path = target, expected_rejection = expectedError, actual_rejection = error,
                active_generation = ReadActiveGeneration(root), fallback_returned = false, valid_g1 = validG1, valid_g2 = validG2, old_actual = oldResults,
                tree_before = treeBefore, tree_mutated = treeMutated, tree_after = treeAfter, g1_tree_before = oldTreeBefore, g1_tree_after = oldTreeAfter,
                manifest_before = JsonSerializer.Deserialize<JsonElement>(manifestBefore), manifest_after = JsonSerializer.Deserialize<JsonElement>(manifestAfter),
                database_before_sha256 = databaseHashBefore, database_after_sha256 = databaseHashAfter,
                tables_before = tablesBefore, tables_after = tablesAfter, changed_diagnostic_rows = changedRows,
                active_before_sha256 = Convert.ToHexString(SHA256.HashData(pointerBefore)).ToLowerInvariant(),
                active_after_sha256 = Convert.ToHexString(SHA256.HashData(pointerAfter)).ToLowerInvariant() });
        }
        return new { id = "Q03", passed = true, candidate_file_rejection = candidateRejection, unpublished_root_active = (string?)null,
            candidate_tree_before = candidateBefore, candidate_tree_after = candidateAfter, corrupt_publications = rejected };
    }

    private static string RequireQueryRejection<T>(Action action, string expectedMessage) where T : Exception
    {
        try { action(); }
        catch (T exception) when (exception.Message == expectedMessage) { return exception.Message; }
        throw new InvalidDataException("query_expected_rejection_missing: " + expectedMessage);
    }

    private static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    internal static int RunHashControls(ProjectServicePaths paths)
    {
        paths.AssertOwned(paths.RunRoot);
        Directory.CreateDirectory(paths.RunRoot);
        var evidence=Environment.GetEnvironmentVariable("RESDB_TASK186_BASE_EVIDENCE")
            ?? throw new InvalidOperationException("task186_hash_evidence_required");
        var options=new JsonSerializerOptions { PropertyNamingPolicy=JsonNamingPolicy.SnakeCaseLower,WriteIndented=true };
        var ids=new[]{"H01","H02","H03","H04"};
        var subIds=new[]{"H04.candidate","H04.published-copy"};
        var identity=Identity("33333333333333333333333333333333");
        var inputs=ids.Select(id=>new HashInput(id,
            id switch {"H01"=>"resource_base_expected","H02"=>"resource_base_diagnostics","H03"=>"resource_base_deferred_fields",_=>"resource_base_facts"},
            id switch {"H01"=>"strategy_version","H02"=>"code","H03"=>"field_path",_=>"ordinal"},
            id switch {"H01"=>"mutated-strategy","H02"=>"mutated-diagnostic","H03"=>"mutated/deferred/path",_=>"swap-0-1"},
            id=="H04"?2:1,HashExpected(id,identity))).ToArray();
        var planJson=JsonSerializer.Serialize(new {
            schema="task186-base-hash-plan-v2",control_ids=ids,subcontrol_ids=subIds,
            controls=inputs.Select(input=>new {input.Id,input.Table,input.Column,input.NewValue,input.ChangedRows,input.Expected,
                messages=LifecycleMessages(input.Expected).Select(message=>new {type=message.GetType().Name,
                    payload=JsonSerializer.SerializeToElement(message,message.GetType(),options)})}),
            expected_logical_rejection="resource_base_logical_hash_invalid",expected_active_rejection="resource_base_active_hash_invalid",
            expected_native_version=5,expected_base_version=ResourceBaseSchema.UserVersion,max_resources=1,max_facts=2,max_messages=64,
            child_process_count=0,imported=0,stop_on_first_unexpected_failure=true,
            source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256") },options);
        File.WriteAllText(Path.Combine(paths.RunRoot,"hash-plan.json"),planJson);
        File.WriteAllText(Path.Combine(evidence,"hash-plan.json"),planJson);
        var rows=new List<object>();var completedSubIds=new List<string>();
        void Report(string? failure)
        {
            var json=JsonSerializer.Serialize(new {
                schema="task186-base-hash-controls-v2",control_ids=ids,total=4,passed=rows.Count,imported=0,
                pending=ids.Skip(rows.Count).ToArray(),first_failure=failure,controls=rows,subcontrol_ids=subIds,
                completed_subcontrol_ids=completedSubIds,plan_sha256=HashFile(Path.Combine(evidence,"hash-plan.json")),
                source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256") },options);
            File.WriteAllText(Path.Combine(paths.RunRoot,"task186-base-hash-controls.json"),json);
            File.WriteAllText(Path.Combine(evidence,"task186-base-hash-controls.json"),json);
        }
        Report(null);
        foreach(var input in inputs)
        {
            try
            {
                var root=paths.CreateCaseRoot("hash-"+input.Id.ToLowerInvariant());var candidate=Path.Combine(root,"candidate.sqlite");
                CreateLifecycleCandidate(candidate,input.Expected);
                ResourceBaseSnapshot snapshot;
                using(var store=ResourceBaseSnapshotStore.OpenReadOnly(candidate))snapshot=store.ReadSnapshot(ProjectId,InstanceId,ConfigHash);
                AssertBehaviorSnapshot(snapshot,input.Expected);
                var versions=ReadHashVersions(candidate);
                var before=CaptureHashTables(candidate);
                MutateSealedCandidate(candidate,input.Id,identity.ResourceGuid);
                var after=CaptureHashTables(candidate);AssertHashMutation(input,before,after);
                string changedHash,rejection;
                using(var store=ResourceBaseSnapshotStore.OpenReadOnly(candidate))
                {
                    changedHash=store.ComputeHash();
                    rejection=RequireQueryRejection<InvalidDataException>(()=>store.ReadSnapshot(ProjectId,InstanceId,ConfigHash),"resource_base_logical_hash_invalid");
                }
                if(changedHash==snapshot.LogicalContentSha256)throw new InvalidDataException("hash_candidate_digest_unchanged");
                var publication=Path.Combine(root,"rejected-publication");var publisher=new ResourceBaseSnapshotPublisher(publication);
                string publicationRejection;
                using(var store=ResourceBaseSnapshotStore.OpenReadOnly(candidate))publicationRejection=RequireQueryRejection<InvalidDataException>(
                    ()=>publisher.Publish(store,"g1"),"resource_base_logical_hash_invalid");
                using(var query=publisher.OpenActive(ProjectId,InstanceId,ConfigHash))
                    if(query is not null)throw new InvalidDataException("hash_rejected_candidate_visible");
                var publicationEntries=BehaviorTree(publication);
                if(publicationEntries.Length!=0)throw new InvalidDataException("hash_candidate_publication_side_effect");
                object? publishedCopy=null;
                if(input.Id=="H04")
                {
                    completedSubIds.Add(subIds[0]);Report(null);
                    publishedCopy=RunPublishedHashCopy(root,input);completedSubIds.Add(subIds[1]);
                }
                rows.Add(new {id=input.Id,passed=true,expected=input.Expected,snapshot,versions,
                    original_hash=snapshot.LogicalContentSha256,mutated_hash=changedHash,rejection,publication_rejection=publicationRejection,
                    before_tables=before,after_tables=after,publication_entries=publicationEntries,active_unavailable=true,published_copy=publishedCopy});
                Report(null);
            }
            catch(Exception exception){Report(input.Id+": "+exception.GetType().Name+": "+exception.Message);throw;}
        }
        return 0;
    }

    private sealed record HashInput(string Id,string Table,string Column,string NewValue,int ChangedRows,ResourceBaseQueryResult[] Expected);
    private sealed record HashVersions(int NativeVersion,int BaseVersion);
    private static HashVersions ReadHashVersions(string path)
    {
        using var connection=OpenLifecycleConnection(path);
        using var command=connection.CreateCommand();command.CommandText="PRAGMA user_version";
        var native=Convert.ToInt32(command.ExecuteScalar(),System.Globalization.CultureInfo.InvariantCulture);
        command.CommandText="SELECT schema_version FROM resource_base_snapshot WHERE singleton=1";
        var payload=Convert.ToInt32(command.ExecuteScalar(),System.Globalization.CultureInfo.InvariantCulture);
        if(native!=5||payload!=ResourceBaseSchema.UserVersion)throw new InvalidDataException("hash_dual_schema_version_mismatch");
        return new(native,payload);
    }

    private sealed record HashTableState(string Name,string[] Columns,object?[][] Rows);
    private static object?[][] CanonicalHashRows(IEnumerable<object?[]> rows) => rows.OrderBy(row=>JsonSerializer.Serialize(row),StringComparer.Ordinal).ToArray();
    private static HashTableState[] CaptureHashTables(string path)
    {
        using var connection=OpenLifecycleConnection(path);
        var names=new List<string>();
        using(var command=connection.CreateCommand())
        {
            command.CommandText="SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name";
            using var reader=command.ExecuteReader();while(reader.Read())names.Add(reader.GetString(0));
        }
        return names.Select(name=>
        {
            using var command=connection.CreateCommand();command.CommandText="SELECT * FROM \""+name.Replace("\"","\"\"",StringComparison.Ordinal)+"\"";
            using var reader=command.ExecuteReader();var columns=Enumerable.Range(0,reader.FieldCount).Select(reader.GetName).ToArray();
            var rows=new List<object?[]>();
            while(reader.Read())rows.Add(Enumerable.Range(0,reader.FieldCount).Select(index=>reader.IsDBNull(index)?null:reader.GetValue(index)).ToArray());
            return new HashTableState(name,columns,CanonicalHashRows(rows));
        }).ToArray();
    }

    private static void AssertHashMutation(HashInput input,HashTableState[] before,HashTableState[] after)
    {
        var changed=0;
        var expected=before.Select(table=>
        {
            if(table.Name!=input.Table)return table;
            var guidIndex=Array.IndexOf(table.Columns,"resource_guid");var columnIndex=Array.IndexOf(table.Columns,input.Column);
            if(guidIndex<0||columnIndex<0)throw new InvalidDataException("hash_mutation_column_missing");
            var rows=table.Rows.Select(original=>
            {
                var row=(object?[])original.Clone();
                if(Equals(row[guidIndex],input.Expected[0].Identity.ResourceGuid))
                {
                    row[columnIndex]=input.Id=="H04"?1-Convert.ToInt64(row[columnIndex],System.Globalization.CultureInfo.InvariantCulture):input.NewValue;
                    changed++;
                }
                return row;
            });
            return table with { Rows=CanonicalHashRows(rows) };
        }).ToArray();
        if(changed!=input.ChangedRows||JsonSerializer.Serialize(expected)!=JsonSerializer.Serialize(after))
            throw new InvalidDataException("hash_mutation_not_exact_"+input.Id);
    }

    private static object RunPublishedHashCopy(string root,HashInput input)
    {
        var originalRoot=Path.Combine(root,"original-publication");var copyRoot=Path.Combine(root,"copied-publication");
        var candidate=Path.Combine(root,"published-candidate.sqlite");
        CreateLifecycleCandidate(candidate,input.Expected);
        using(var store=ResourceBaseSnapshotStore.OpenReadOnly(candidate))new ResourceBaseSnapshotPublisher(originalRoot).Publish(store,"g1");
        ResourceBaseQueryResult[] first;
        using(var query=OpenQuery(originalRoot))first=input.Expected.Select(resource=>AssertIdentityPayload(query,resource)).ToArray();
        var originalTree=BehaviorTree(originalRoot);
        Directory.CreateDirectory(copyRoot);
        foreach(var directory in Directory.EnumerateDirectories(originalRoot,"*",SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(copyRoot,Path.GetRelativePath(originalRoot,directory)));
        foreach(var file in Directory.EnumerateFiles(originalRoot,"*",SearchOption.AllDirectories))
            File.Copy(file,Path.Combine(copyRoot,Path.GetRelativePath(originalRoot,file)));
        var copyTreeBefore=BehaviorTree(copyRoot);
        if(!copyTreeBefore.SequenceEqual(originalTree))throw new InvalidDataException("hash_publication_copy_changed");
        const string databaseRelative="generations/g1/resdb.sqlite";
        var database=Path.Combine(copyRoot,"generations","g1","resdb.sqlite");
        ResourceBaseSnapshot snapshot;
        using(var store=ResourceBaseSnapshotStore.OpenReadOnly(database))snapshot=store.ReadSnapshot(ProjectId,InstanceId,ConfigHash);
        AssertBehaviorSnapshot(snapshot,input.Expected);
        using(var query=OpenQuery(copyRoot))foreach(var resource in input.Expected)AssertIdentityPayload(query,resource);
        var versions=ReadHashVersions(database);
        var before=CaptureHashTables(database);
        MutateSealedCandidate(database,"H04",input.Expected[0].Identity.ResourceGuid);
        var after=CaptureHashTables(database);AssertHashMutation(input,before,after);
        string changedHash,logicalRejection;
        using(var store=ResourceBaseSnapshotStore.OpenReadOnly(database))
        {
            changedHash=store.ComputeHash();
            logicalRejection=RequireQueryRejection<InvalidDataException>(()=>store.ReadSnapshot(ProjectId,InstanceId,ConfigHash),"resource_base_logical_hash_invalid");
        }
        if(changedHash==snapshot.LogicalContentSha256)throw new InvalidDataException("hash_published_copy_digest_unchanged");
        var activeRejection=RequireQueryRejection<InvalidDataException>(()=>
        {using var unexpected=new ResourceBaseSnapshotPublisher(copyRoot).OpenActive(ProjectId,InstanceId,ConfigHash);},"resource_base_active_hash_invalid");
        var copyTreeAfter=BehaviorTree(copyRoot);
        var changedDbHash=HashFile(database);
        if(!copyTreeBefore.Select(entry=>entry.Path==databaseRelative?entry with {Sha256=changedDbHash}:entry).SequenceEqual(copyTreeAfter)||
            originalTree.Single(entry=>entry.Path==databaseRelative).Sha256==changedDbHash)
            throw new InvalidDataException("hash_copy_changed_other_files");
        ResourceBaseQueryResult[] originalReopened;
        using(var query=OpenQuery(originalRoot))originalReopened=input.Expected.Select(resource=>AssertIdentityPayload(query,resource)).ToArray();
        var originalTreeAfter=BehaviorTree(originalRoot);
        if(!originalTree.SequenceEqual(originalTreeAfter))throw new InvalidDataException("hash_original_publication_changed");
        return new {id="H04.published-copy",passed=true,expected=input.Expected,snapshot,versions,first_actual=first,
            original_reopened_actual=originalReopened,original_hash=snapshot.LogicalContentSha256,mutated_hash=changedHash,
            logical_rejection=logicalRejection,active_rejection=activeRejection,before_tables=before,after_tables=after,
            original_tree_before=originalTree,original_tree_after=originalTreeAfter,copy_tree_before=copyTreeBefore,copy_tree_after=copyTreeAfter,
            database_relative=databaseRelative,mutated_database_sha256=changedDbHash};
    }

    private static ResourceBaseQueryResult[] HashExpected(string id, ResourceBaseIdentity identity)
    {
        var facts = id == "H04" ? new[] { Fact(identity, 0, "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "field-a"), Fact(identity, 1, "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "field-b") } : Array.Empty<ResourceBaseFact>();
        var diagnostics = id == "H02" ? new[] { new ResourceBaseDiagnostic(identity.ResourceGuid, 0, "diag", "SerializedReference", identity.LogicalPath, 0, 74, 7400000, false, "field", 1, 1, null, null, "3") } : Array.Empty<ResourceBaseDiagnostic>();
        var deferred = id == "H03" ? new[] { new ResourceBaseDeferredField(identity.ResourceGuid, 0, "document[0]/object[1]/Animation.x") } : Array.Empty<ResourceBaseDeferredField>();
        if (id is not ("H01" or "H02" or "H03" or "H04")) throw new ArgumentOutOfRangeException(nameof(id));
        return new[] { new ResourceBaseQueryResult(ResourceBaseSchema.QuerySchema, ResourceBaseSchema.ScopeKind, "g1", identity, "Complete", "complete", facts, diagnostics, deferred, identity) };
    }

    private static ResourceBaseFact Fact(ResourceBaseIdentity identity, int ordinal, string targetGuid, string fieldPath) =>
        new(identity.ResourceGuid, ordinal, targetGuid, "SerializedReference", "unresolved", identity.LogicalPath, "provider-v1", null, null, null, null, fieldPath, 1, 1, null, 3, null, null, null);

    private static void MutateSealedCandidate(string path, string id, string resourceGuid)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWrite,
            Pooling = false
        }.ToString());
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("$g", resourceGuid);
        command.CommandText = id switch
        {
            "H01" => "UPDATE resource_base_expected SET strategy_version='mutated-strategy' WHERE resource_guid=$g;",
            "H02" => "UPDATE resource_base_diagnostics SET code='mutated-diagnostic' WHERE resource_guid=$g AND ordinal=0;",
            "H03" => "UPDATE resource_base_deferred_fields SET field_path='mutated/deferred/path' WHERE resource_guid=$g AND ordinal=0;",
            "H04" => "UPDATE resource_base_facts SET ordinal=-1 WHERE resource_guid=$g AND ordinal=0; UPDATE resource_base_facts SET ordinal=0 WHERE resource_guid=$g AND ordinal=1; UPDATE resource_base_facts SET ordinal=1 WHERE resource_guid=$g AND ordinal=-1;",
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
        };
        if (command.ExecuteNonQuery() == 0) throw new InvalidDataException(id + " mutation_did_not_apply");
        transaction.Commit();
    }

    private static object RunPublisherFault(ProjectServicePaths paths,string id,PublicationFailurePoint point,
        ResourceBaseQueryResult[] expectedG1,ResourceBaseQueryResult[] expectedG2,string evidence)
    {
        var root=paths.CreateCaseRoot("publisher-"+id.ToLowerInvariant());var publication=Path.Combine(root,"publication");
        var g1Candidate=Path.Combine(root,"g1.sqlite");var g2Candidate=Path.Combine(root,"g2.sqlite");
        CreateLifecycleCandidate(g1Candidate,expectedG1);CreateLifecycleCandidate(g2Candidate,expectedG2);
        ResourceBaseSnapshot g1Snapshot,g2Snapshot;
        using(var store=ResourceBaseSnapshotStore.OpenReadOnly(g1Candidate))g1Snapshot=store.ReadSnapshot(ProjectId,InstanceId,ConfigHash);
        using(var store=ResourceBaseSnapshotStore.OpenReadOnly(g2Candidate))g2Snapshot=store.ReadSnapshot(ProjectId,InstanceId,ConfigHash);
        AssertBehaviorSnapshot(g1Snapshot,expectedG1);AssertBehaviorSnapshot(g2Snapshot,expectedG2);
        using(var store=ResourceBaseSnapshotStore.OpenReadOnly(g1Candidate))new ResourceBaseSnapshotPublisher(publication).Publish(store,"g1");
        var g1Root=Path.Combine(publication,"generations","g1");var g1Database=Path.Combine(g1Root,"resdb.sqlite");
        var pointer=Path.Combine(publication,"active-generation.json");var activeBefore=File.ReadAllBytes(pointer);
        var beforeTree=BehaviorTree(g1Root);var g1Hash=HashFile(g1Database);var g2Hash=HashFile(g2Candidate);
        if(ReadActiveGeneration(publication)!="g1")throw new InvalidDataException("publisher_initial_active_invalid");
        var injector=new ThrowAtPublicationPoint(point);
        ResourceBaseQueryResult[] heldBefore,heldAfter,reopened;
        string error;string[] g2IdentityRejections;
        using(var held=OpenQuery(publication))
        {
            heldBefore=expectedG1.Select(resource=>AssertIdentityPayload(held,resource)).ToArray();
            try
            {
                using var store=ResourceBaseSnapshotStore.OpenReadOnly(g2Candidate);
                new ResourceBaseSnapshotPublisher(publication,injector).Publish(store,"g2");
                throw new InvalidDataException("publisher_injection_not_observed");
            }
            catch(InjectedPublicationException exception) when(exception.Point==point && exception.Message=="Injected publication failure at "+point+".")
            {error=exception.Message;}
            heldAfter=expectedG1.Select(resource=>AssertIdentityPayload(held,resource)).ToArray();
            g2IdentityRejections=expectedG2.Select(resource=>RequireQueryRejection<InvalidDataException>(
                ()=>held.GetBase(resource.Identity.ResourceGuid,resource.Identity),"resource_identity_mismatch")).ToArray();
        }
        using(var query=OpenQuery(publication))reopened=expectedG1.Select(resource=>AssertIdentityPayload(query,resource)).ToArray();
        var activeAfter=File.ReadAllBytes(pointer);var afterTree=BehaviorTree(g1Root);
        var expectedVisits=Enum.GetValues<PublicationFailurePoint>().Take((int)point+1).ToArray();
        if(!activeBefore.SequenceEqual(activeAfter)||!beforeTree.SequenceEqual(afterTree)||HashFile(g1Database)!=g1Hash||
            ReadActiveGeneration(publication)!="g1"||injector.InjectionCount!=1||!injector.Visits.SequenceEqual(expectedVisits))
            throw new InvalidDataException("publisher_old_generation_or_injection_changed");
        var stages=Directory.GetDirectories(Path.Combine(publication,"staging"));
        var final=Path.Combine(publication,"generations","g2");var committed=Directory.Exists(final);
        var temps=Directory.GetFiles(publication,"active-generation.json.tmp.*");
        var expectStage=point is PublicationFailurePoint.AfterCandidateCopy or PublicationFailurePoint.BeforeGenerationCommit;
        var expectCommitted=point is PublicationFailurePoint.AfterGenerationCommit or PublicationFailurePoint.AfterActivePointerTempWrite;
        if(stages.Length!=(expectStage?1:0)||committed!=expectCommitted||temps.Length!=(point==PublicationFailurePoint.AfterActivePointerTempWrite?1:0))
            throw new InvalidDataException("publisher_fault_filesystem_mismatch");
        var persistedRoot=expectStage?stages.Single():final;var persistedDatabase=Path.Combine(persistedRoot,"resdb.sqlite");
        ResourceBaseSnapshot persistedSnapshot;
        using(var store=ResourceBaseSnapshotStore.OpenReadOnly(persistedDatabase))persistedSnapshot=store.ReadSnapshot(ProjectId,InstanceId,ConfigHash);
        AssertBehaviorSnapshot(persistedSnapshot,expectedG2);
        if(persistedSnapshot.LogicalContentSha256!=g2Snapshot.LogicalContentSha256||HashFile(persistedDatabase)!=g2Hash)
            throw new InvalidDataException("publisher_g2_copy_changed");
        var manifestPath=Path.Combine(persistedRoot,"generation.json");
        using var manifestDocument=JsonDocument.Parse(File.ReadAllBytes(manifestPath));var manifest=manifestDocument.RootElement.Clone();
        void ValidateControl(JsonElement control)
        {
            if(control.GetProperty("schema_version").GetInt32()!=ResourceBaseSchema.UserVersion||control.GetProperty("generation").GetString()!="g2"||
                control.GetProperty("database_sha256").GetString()!=g2Hash||control.GetProperty("logical_content_sha256").GetString()!=g2Snapshot.LogicalContentSha256||
                control.GetProperty("database_bytes").GetInt64()!=new FileInfo(persistedDatabase).Length||
                control.GetProperty("staging_schema").GetString()!=ResourceBaseSchema.StagingSchema||control.GetProperty("coverage_schema").GetString()!=ResourceBaseSchema.CoverageSchema||
                control.GetProperty("scope_kind").GetString()!=ResourceBaseSchema.ScopeKind||control.GetProperty("database_file").GetString()!="resdb.sqlite")
                throw new InvalidDataException("publisher_g2_control_mismatch");
        }
        ValidateControl(manifest);
        if(manifest.GetProperty("schema").GetString()!=ResourceBaseSchema.ManifestSchema)throw new InvalidDataException("publisher_manifest_schema");
        JsonElement? temporary=null;
        if(temps.Length==1)
        {
            using var tempDocument=JsonDocument.Parse(File.ReadAllBytes(temps[0]));temporary=tempDocument.RootElement.Clone();ValidateControl(temporary.Value);
            if(temporary.Value.GetProperty("schema").GetString()!=ResourceBaseSchema.ActiveSchema)throw new InvalidDataException("publisher_temp_schema");
        }
        var files=new List<object>();
        void Save(string suffix,byte[] bytes)
        {
            if(bytes.Length>33554432)throw new InvalidDataException("publisher_artifact_size_limit");
            var name=id.ToLowerInvariant()+"-"+suffix;var original=Path.Combine(paths.RunRoot,name);File.WriteAllBytes(original,bytes);
            File.WriteAllBytes(Path.Combine(evidence,name),bytes);files.Add(new {name,sha256=HashFile(original),bytes=bytes.LongLength});
        }
        // All query handles are closed; collect synchronously before runner cleanup.
        Save("g1.sqlite",File.ReadAllBytes(g1Database));Save("g2.sqlite",File.ReadAllBytes(persistedDatabase));
        Save("active-before.json",activeBefore);Save("active-after.json",activeAfter);Save("g2-manifest.json",File.ReadAllBytes(manifestPath));
        if(temps.Length==1)Save("active-temp.json",File.ReadAllBytes(temps[0]));
        return new {id,passed=true,failure_point=point.ToString(),exception_type="InjectedPublicationException",rejection=error,
            visits=injector.Visits.Select(value=>value.ToString()).ToArray(),injection_count=injector.InjectionCount,
            expected_g1=expectedG1,expected_g2=expectedG2,g1_snapshot=g1Snapshot,g2_snapshot=g2Snapshot,persisted_g2_snapshot=persistedSnapshot,
            held_before=heldBefore,held_after=heldAfter,reopened_actual=reopened,g2_identity_rejections=g2IdentityRejections,
            active_before="g1",active_after="g1",active_before_sha256=Convert.ToHexString(SHA256.HashData(activeBefore)).ToLowerInvariant(),
            active_after_sha256=Convert.ToHexString(SHA256.HashData(activeAfter)).ToLowerInvariant(),g1_database_sha256=g1Hash,g2_database_sha256=g2Hash,
            g1_tree_before=beforeTree,g1_tree_after=afterTree,publication_tree=BehaviorTree(publication),
            staging_count=stages.Length,g2_committed=committed,temp_count=temps.Length,
            persisted_location=expectStage?"staging":"generations/g2",persisted_root_relative=Path.GetRelativePath(publication,persistedRoot).Replace('\\','/'),
            g2_manifest=manifest,temporary_pointer=temporary,files};
    }

    private static void CreateValidCandidate(string path, ResourceBaseIdentity identity)
    {
        CreateLifecycleCandidate(path, new[] { new ResourceBaseQueryResult(ResourceBaseSchema.QuerySchema, ResourceBaseSchema.ScopeKind, "g1", identity, "Complete", "complete", Array.Empty<ResourceBaseFact>(), Array.Empty<ResourceBaseDiagnostic>(), Array.Empty<ResourceBaseDeferredField>(), identity) });
    }

    private static string ReadActiveGeneration(string publicationRoot)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(publicationRoot, "active-generation.json")));
        return document.RootElement.GetProperty("generation").GetString()!;
    }

    private sealed class ThrowAtPublicationPoint : IPublicationFailureInjector
    {
        private readonly PublicationFailurePoint point;
        public List<PublicationFailurePoint> Visits { get; } = new();
        public int InjectionCount { get; private set; }
        public ThrowAtPublicationPoint(PublicationFailurePoint point) => this.point = point;
        public void Hit(PublicationFailurePoint point)
        {
            Visits.Add(point);
            if (point == this.point) { InjectionCount++; throw new InjectedPublicationException(point); }
        }
    }

    private static ResourceBaseIdentity Identity(string guid, int drift = -1) => new(guid, "Assets/Generated/" + guid + ".anim", Hash(guid), drift == 2 ? "other-epoch" : Epoch, drift == 3 ? "other-strategy" : "strategy-v1", drift == 4 ? "other-base" : "base-v1", drift == 5 ? "other-enrichment" : "enrichment-v1");
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    private static ResourceBaseResult Result(ResourceBaseIdentity i, string status = "Complete", bool canCommit = true, ResourceBaseIdentity? descriptor = null, int facts = 0, int diagnostics = 0, int deferred = 0, bool hasDescriptor = true) => new(i, status, status == "Complete" ? "complete" : status.ToLowerInvariant(), canCommit, false, facts, diagnostics, deferred, hasDescriptor ? descriptor ?? i : null, "attempt-" + i.ResourceGuid, "completed");
}
#endif
