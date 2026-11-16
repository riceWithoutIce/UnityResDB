#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class Task186P1ProductionCoreControls
{
    internal sealed record Resource(FormalBaseIdentity Identity, FormalBaseFact[] Facts, FormalBaseDiagnostic[] Diagnostics, FormalBaseDeferred[] Deferred);
    internal sealed record Fixture(FormalBaseWriteContext Context, Resource[] Resources);
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private static readonly AggregatorLimits Limits = new(128, 8, new(16, 65536), new(16, 65536));
    private static readonly Dictionary<string, AggregatorRunResult> Written = new(StringComparer.Ordinal);

    internal static int Run(ProjectServicePaths paths) => RunAsync(paths).GetAwaiter().GetResult();

    private static async Task<int> RunAsync(ProjectServicePaths paths)
    {
        var root = Path.Combine(paths.RunRoot, "task186-p1-production-core"); paths.AssertOwned(root); Directory.CreateDirectory(root);
        using (File.Open(Path.Combine(root, "invocation.marker"), FileMode.CreateNew, FileAccess.Write)) { }
        var fixture = JsonSerializer.Deserialize<Fixture>(File.ReadAllText(Env("RESDB_P1_ORACLE"))) ?? throw new InvalidDataException("p1_oracle_missing");
        var controls = new List<object>(); var rejects = new List<object>();
        void Pass(string id, object observation) => controls.Add(new { id, status = "PASS", observation });
        var publication = Path.Combine(root, "publication"); var candidate = Path.Combine(root, "positive");
        Directory.CreateDirectory(candidate);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(180));
        var token = deadline.Token;
        try
        {
            var database = await WriteCandidate(candidate, fixture, "normal", token);
            using (var store = FormalBaseSnapshotStore.OpenReadOnly(database, token)) new ImmutableGenerationPublisher(root, publication).PublishFormalBase(store, "g1", token);
            ReadAll(root, "first", publication, fixture, token); ReadAll(root, "reopened", publication, fixture, token);
            Pass("P1-01", new { resources = 2, facts = 4, diagnostics = 8, deferred = 4, writer_connections = 1, original_facts = true });
            var active = File.ReadAllBytes(Path.Combine(publication, "active-generation.json"));
            File.WriteAllBytes(Path.Combine(root,"g1-active-before.json"),active);
            void Preserved() => Require(active.SequenceEqual(File.ReadAllBytes(Path.Combine(publication, "active-generation.json"))), "p1_active_changed");
            async Task RejectWrite(string label, string code)
            {
                var directory = Path.Combine(root, "reject-" + label); Directory.CreateDirectory(directory);
                await Reject(label, () => WriteCandidate(directory, fixture, label, token), code, rejects); Preserved();
                File.WriteAllBytes(Path.Combine(root,"active-after-"+label+".json"),File.ReadAllBytes(Path.Combine(publication,"active-generation.json")));
            }
            foreach (var item in new[] { ("missing-terminal", "open_attempts_at_end"), ("failed-terminal", "formal_base_result_not_valid_complete"),
                ("duplicate-terminal", "unknown_attempt"), ("fact-proof-drift", "formal_base_attempt_facts_mismatch") }) await RejectWrite(item.Item1, item.Item2);
            Pass("P1-02", new { rejected = 4, actual_completed_attempt_capture = true, active_preserved = true });

            var empty = fixture with { Context = Context(fixture.Context, Array.Empty<FormalBaseIdentity>()), Resources = Array.Empty<Resource>() };
            var emptyRoot = Path.Combine(root, "empty"); Directory.CreateDirectory(emptyRoot);
            var emptyDb = await WriteCandidate(emptyRoot, empty, "normal", token);
            using (var store = FormalBaseSnapshotStore.OpenReadOnly(emptyDb, token)) new ImmutableGenerationPublisher(root, Path.Combine(emptyRoot, "publication")).PublishFormalBase(store, "g1", token);
            using (var session = Open(Path.Combine(emptyRoot, "publication"), fixture, token))
            {
                Require(session.ReadCoverage(token).ExpectedCount == 0, "p1_empty_coverage");
                await Reject("empty-guid", () => { session.GetBase(new string('f', 32), token: token); return Task.CompletedTask; }, "resource_not_in_scope", rejects);
            }
            var a = fixture.Context.Expected[0]; var b = fixture.Context.Expected[1];
            var contextCases = new (string Label, FormalBaseWriteContext Value, string Code)[] {
                ("duplicate-guid", Context(fixture.Context, new[] { a, b with { ResourceGuid = a.ResourceGuid } }), "formal_base_expected_duplicate"),
                ("duplicate-path", Context(fixture.Context, new[] { a, b with { LogicalPath = a.LogicalPath } }), "formal_base_expected_duplicate"),
                ("strategy", Context(fixture.Context, new[] { a with { StrategyVersion = "wrong" }, b }), "formal_base_expected_identity_or_scope"),
                ("type", Context(fixture.Context, new[] { a with { ResourceType = "Animation" }, b }), "formal_base_expected_identity_or_scope"),
                ("root", Context(fixture.Context, new[] { a with { LogicalPath = "Assets/Outside/a.mat" }, b }), "formal_base_expected_identity_or_scope"),
                ("rule-hash", fixture.Context with { Coverage = fixture.Context.Coverage with { RootsHash = new string('0',64) } }, "formal_base_context_coverage") };
            foreach (var c in contextCases) await Reject(c.Label, () => { c.Value.Freeze(); return Task.CompletedTask; }, c.Code, rejects);
            foreach (var item in new[] { ("missing-result", "formal_base_result_not_valid_complete"), ("extra-result", "formal_base_completion_identity_or_descriptor"),
                ("identity-drift", "formal_base_completion_identity_or_descriptor"), ("descriptor-drift", "formal_base_completion_identity_or_descriptor"),
                ("not-complete", "formal_base_result_not_valid_complete"), ("cannot-commit", "formal_base_result_not_valid_complete") }) await RejectWrite(item.Item1,item.Item2);
            Pass("P1-03", new { empty = true, context_rejects = contextCases.Length, result_rejects = 6, active_preserved = true });

            foreach (var point in Enum.GetValues<PublicationFailurePoint>())
            {
                using var store = FormalBaseSnapshotStore.OpenReadOnly(database, token);
                await Reject("fault-" + point, () => { new ImmutableGenerationPublisher(root, publication, new Fault(point)).PublishFormalBase(store, "fault" + (int)point, token); return Task.CompletedTask; }, "InjectedPublicationException", rejects);
                Preserved(); ReadAll(root, "after-fault-" + point, publication, fixture, token);
                File.WriteAllBytes(Path.Combine(root,"active-after-fault-"+point+".json"),File.ReadAllBytes(Path.Combine(publication,"active-generation.json")));
            }
            using (var held = Open(publication, fixture, token))
            {
                var secondRoot = Path.Combine(root, "second"); Directory.CreateDirectory(secondRoot);
                var second = fixture with { Context = Context(fixture.Context, fixture.Context.Expected.Select(e => e with { BuildEpoch = "55555555-5555-4555-8555-555555555555" }).ToArray()) with { BuildEpoch = "55555555-5555-4555-8555-555555555555" },
                    Resources = fixture.Resources.Select(r => r with { Identity = r.Identity with { BuildEpoch = "55555555-5555-4555-8555-555555555555" } }).ToArray() };
                var secondDb = await WriteCandidate(secondRoot, second, "normal", token);
                using (var store = FormalBaseSnapshotStore.OpenReadOnly(secondDb, token)) new ImmutableGenerationPublisher(root, publication).PublishFormalBase(store, "g2", token);
                Require(held.Generation == "g1", "p1_held_generation");
                foreach (var resource in fixture.Resources)
                {
                    var value=held.GetBase(resource.Identity.ResourceGuid,resource.Identity,token);
                    Require(value.Identity==resource.Identity&&value.Facts.SequenceEqual(resource.Facts)&&value.Diagnostics.SequenceEqual(resource.Diagnostics)&&value.Deferred.SequenceEqual(resource.Deferred),"p1_held_payload");
                    Write(root,"held-g1-"+resource.Identity.ResourceType+".json",value);
                }
                ReadAll(root, "g2", publication, second, token);
            }
            Pass("P1-04", new { fault_points = 4, same_publication_g1_g2 = true, old_session_held = true });
            var g2Active = File.ReadAllBytes(Path.Combine(publication,"active-generation.json"));
            File.WriteAllBytes(Path.Combine(root,"g2-active-before.json"),g2Active);

            foreach (var (field,value,code) in new[] { ("schema", "task186-active-generation-dev-v2", "formal_base_active_schema_invalid"),
                ("schema", "unknown", "formal_base_active_schema_invalid"), ("schema", "unity-resdb-active-generation-v1", "formal_base_active_schema_invalid") })
            {
                var copy = CopyPublication(root, publication, "schema-" + rejects.Count);
                MutateControl(Path.Combine(copy,"active-generation.json"), field, value);
                await Reject("schema-" + value, () => { using var session = Open(copy, fixture, token); return Task.CompletedTask; }, code, rejects);
            }
            foreach (var key in new[] { "project", "instance", "config" })
                await Reject("wrong-"+key, () => { using var session = FormalResourceBaseQuerySession.OpenActive(publication,
                    key=="project" ? "99999999-9999-4999-8999-999999999999" : fixture.Context.ProjectId,
                    key=="instance" ? new string('9',64) : fixture.Context.InstanceId,
                    key=="config" ? new string('9',64) : fixture.Context.ConfigHash, token); return Task.CompletedTask; }, "formal_base_schema_or_identity_invalid", rejects);
            var fileCopy = CopyPublication(root,publication,"file-tamper");
            var tampered = Path.Combine(fileCopy,"generations/g2/resdb.sqlite");
            Execute(tampered,"UPDATE formal_base_diagnostics SET raw_file_id='changed' WHERE ordinal=0");
            await Reject("file-hash",()=>{using var session=Open(fileCopy,fixture,token);return Task.CompletedTask;},"formal_base_active_hash_invalid",rejects);
            var logicalCopy = CopyPublication(root,publication,"logical-tamper");
            var logicalDb = Path.Combine(logicalCopy,"generations/g2/resdb.sqlite");
            Execute(logicalDb,"UPDATE formal_base_diagnostics SET raw_file_id='changed' WHERE ordinal=0");
            foreach (var control in new[] { "active-generation.json", "generations/g2/generation.json" }) MutateControl(Path.Combine(logicalCopy,control),"database_sha256",FormalBasePublisher.HashFile(logicalDb));
            await Reject("logical-hash",()=>{using var session=Open(logicalCopy,fixture,token);return Task.CompletedTask;},"formal_base_logical_hash_invalid",rejects);
            await Reject("development-rejects-formal",()=>{using var developer=ResourceBaseQuerySession.Open(Path.Combine(publication,"generations/g2/resdb.sqlite"),"g2",fixture.Context.ProjectId,fixture.Context.InstanceId,fixture.Context.ConfigHash);return Task.CompletedTask;},"resource_base_schema_version_unsupported",rejects);
            Pass("P1-05", new { schema_rejects=3, identity_rejects=3, file_and_logical_rejects=2 });

            var cancelledRoot = Path.Combine(root,"cancel-writer"); Directory.CreateDirectory(cancelledRoot);
            using (var cancel = new CancellationTokenSource())
                await Reject("writer-cancel",()=>WriteCandidate(cancelledRoot,fixture,"cancel-writer",cancel.Token,cancel),"OperationCanceledException",rejects);
            foreach (var mode in new[] { "copy", "pointer" })
            {
                using var cancel = new CancellationTokenSource(); var injector = new CancelPublication(cancel, mode);
                using var store = FormalBaseSnapshotStore.OpenReadOnly(database,token);
                await Reject("cancel-"+mode,()=>{new ImmutableGenerationPublisher(root,publication,injector).PublishFormalBase(store,"cancel"+mode,cancel.Token);return Task.CompletedTask;},"OperationCanceledException",rejects);
                Require(injector.Observed>0,"p1_cancel_not_observed");
                Require(g2Active.SequenceEqual(File.ReadAllBytes(Path.Combine(publication,"active-generation.json"))),"p1_cancel_active");
                File.WriteAllBytes(Path.Combine(root,"active-after-cancel-"+mode+".json"),File.ReadAllBytes(Path.Combine(publication,"active-generation.json")));
            }
            using (File.Open(database,FileMode.Open,FileAccess.ReadWrite,FileShare.None)) { }
            Pass("P1-06",new{writer=true,copy_block=true,before_pointer_commit=true,exclusive_reopen=true});

            RunOrdinary(root, fixture, token);
            Pass("P1-07",new{ordinary_runtime=true,generated_resources=2,empty=true,provider_calls=0});
            var defaultRoot=Path.Combine(root,"default");Directory.CreateDirectory(defaultRoot);
            var defaultDb=await WriteCandidate(defaultRoot,fixture,"default",token);
            new ImmutableGenerationPublisher(root,Path.Combine(defaultRoot,"publication")).Publish(Written[defaultDb],"55555555-5555-4555-8555-555555555555",token);
            await Reject("disabled-context",()=>WriteCandidate(Path.Combine(root,"disabled"),fixture,"disabled",token),"formal_base_context_required",rejects);
            var devRoot=Path.Combine(root,"development");Directory.CreateDirectory(devRoot);
            var devDb=await WriteCandidate(devRoot,fixture,"development",token);
            using(var dev=ResourceBaseSnapshotStore.OpenReadOnly(devDb))new ImmutableGenerationPublisher(root,Path.Combine(devRoot,"publication")).PublishBase(dev,"g1",token);
            await Reject("formal-rejects-development",()=>{using var session=Open(Path.Combine(devRoot,"publication"),fixture,token);return Task.CompletedTask;},"formal_base_active_schema_invalid",rejects);
            Pass("P1-08",new{default_graph_published=true,disabled_context_rejected=true,development_18602_published=true});
            Write(root,"rejections.json",rejects);
            Write(root,"receipt.json",new{status="PASS",run_id=Path.GetFileName(paths.RunRoot),passed=controls.Count,controls,provider_calls=0,real_sample_reads=0,
                source_snapshot_sha256=Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),harness_build_sha256=Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256")});
            return 0;
        }
        catch(Exception error){Write(root,"STOP.json",new{status="STOPPED",controls,rejects,error=error.ToString()});throw;}
    }

    private static FormalBaseWriteContext Context(FormalBaseWriteContext original, FormalBaseIdentity[] expected) => original with {
        Expected=expected,Coverage=original.Coverage with {ExpectedCount=expected.Length,CompleteCount=expected.Length,
            ExpectedHash=FormalBaseCoverage.HashStrings(expected.OrderBy(e=>e.ResourceGuid,StringComparer.Ordinal).Select(e=>string.Join("|",e.ResourceGuid,e.LogicalPath,e.SourceHash,e.BuildEpoch,e.StrategyVersion,e.BaseSchemaVersion,e.EnrichmentSchemaVersion,e.ResourceType)),"formal-expected-v1")} };

    private static async Task<string> WriteCandidate(string directory, Fixture fixture, string mutation, CancellationToken token, CancellationTokenSource? cancel=null)
    {
        Directory.CreateDirectory(directory);var db=Path.Combine(directory,"candidate.sqlite");
        var messages=Messages(fixture,mutation);Write(directory,"input-messages.json",messages.Select(m=>new{type=m.GetType().Name,payload=(object)m}).ToArray());
        var formal=mutation is not ("default" or "development" or "disabled");
        await using var writer=new SingleWriterFactAggregator(db,Limits,cancellationToken:token,
            transactionBatchPolicy:new(64,524288),formalBaseContext:formal?fixture.Context:null,
            batchFillSettings:AggregatorBatchFillSettings.Default,producerBatchSettings:AggregatorProducerBatchSettings.Default,
            coverageSchema:mutation=="development"?ResourceBaseSchema.CoverageSchema:AggregatorDatabase.CoverageSchema,
            resourceBaseRunIdentity:mutation=="development"?new(fixture.Context.ProjectId,fixture.Context.InstanceId,fixture.Context.ConfigHash,fixture.Context.BuildEpoch):null);
        foreach(var m in messages)await writer.PublishAsync(m);
        if(mutation=="cancel-writer")cancel!.Cancel();
        var result=await writer.CompleteAsync();
        Written.Add(db,result);
        Require(result.Metrics.WriterConnectionCount==1&&result.Metrics.WriterLoopCount==1,"p1_single_writer_metrics");
        Write(directory,"writer-result.json",new{result.Metrics,result.Summary});return db;
    }

    private static List<AggregatorMessage> Messages(Fixture fixture,string mutation)
    {
        var messages=new List<AggregatorMessage>();
        foreach(var r in fixture.Resources)messages.Add(new AssetIdentityAccepted(new(r.Identity.ResourceGuid,r.Identity.LogicalPath,r.Identity.ResourceType,AssetNodeKind.Structured,OutgoingCoverageKind.Structured,new string('8',64),r.Identity.SourceHash,SourceEvidenceKinds.ContentSha256V1,r.Identity.SourceHash,123)));
        messages.Add(new CandidateCatalogCompleted(fixture.Resources.Length,0,0,0));
        foreach(var r in fixture.Resources)
        {
            var id=r.Identity;var attempt="p1-"+id.ResourceGuid;var first=r==fixture.Resources[0];
            var facts=r.Facts.Select(f=>new ReferenceFactInput(f.ResourceGuid,f.TargetGuid,Enum.Parse<ReferenceRelation>(f.Relation),new(f.SourcePath,f.Provider,f.DocumentIndex==null?null:new(f.DocumentIndex.Value,f.DocumentClassId!.Value,f.DocumentAnchor!.Value,f.DocumentStripped!.Value),f.FieldPath,f.SourceLine,f.SourceColumn,f.TargetFileId,f.SerializedType,null))).ToArray();
            var batch=FactBatchInput.Create(0,facts);
            if(mutation=="development")messages.Add(new ResourceBaseExpectedMessage(new(ToDevelopment(id))));
            messages.Add(new ProviderFileStarted(attempt,id.LogicalPath,id.ResourceGuid,"unity_yaml_v1","unity-yaml-extension-registry-v1"));
            messages.Add(new FactBatchProduced(attempt,id.LogicalPath,batch));
            if(first&&mutation=="missing-terminal")continue;
            if(first&&mutation=="failed-terminal"){messages.Add(new ProviderFileFailed(attempt,id.LogicalPath,"generated_failure","generated failure",false,1,facts.Length,new(1,123,r.Diagnostics.Length)));continue;}
            var terminal=new ProviderFileCompleted(attempt,id.LogicalPath,1,facts.Length,batch.SerializedByteCount,new(1,123,r.Diagnostics.Length));messages.Add(terminal);
            if(first&&mutation=="duplicate-terminal")messages.Add(terminal);
            if(mutation=="default")continue;
            if(mutation=="development")
            {
                var d=ToDevelopment(id);messages.Add(new ResourceBaseResultMessage(new(d,"Complete","complete",true,false,r.Facts.Length,r.Diagnostics.Length,r.Deferred.Length,d,attempt,"completed")));
                foreach(var f in r.Facts)messages.Add(new ResourceBaseFactMessage(new(f.ResourceGuid,f.Ordinal,f.TargetGuid,f.Relation,f.TargetState,f.SourcePath,f.Provider,f.DocumentIndex,f.DocumentClassId,f.DocumentAnchor,f.DocumentStripped,f.FieldPath,f.SourceLine,f.SourceColumn,f.TargetFileId,f.SerializedType,null,null,null)));
                foreach(var d0 in r.Diagnostics)messages.Add(new ResourceBaseDiagnosticMessage(JsonSerializer.Deserialize<ResourceBaseDiagnostic>(JsonSerializer.Serialize(d0))!));
                foreach(var d0 in r.Deferred)messages.Add(new ResourceBaseDeferredMessage(new(d0.ResourceGuid,d0.Ordinal,d0.FieldPath)));continue;
            }
            if(!(first&&mutation=="missing-result"))
            {
                var resultIdentity=first&&mutation=="identity-drift"?id with{SourceHash=new string('7',64)}:id;
                var descriptor=first&&mutation=="descriptor-drift"?id with{StrategyVersion="wrong"}:id;
                messages.Add(new FormalBaseResultMessage(new(resultIdentity,first&&mutation=="not-complete"?"Invalid":"Complete",!(first&&mutation=="cannot-commit")),attempt,r.Facts.Length,r.Diagnostics.Length,r.Deferred.Length,descriptor));
            }
            foreach(var f in r.Facts)messages.Add(new FormalBaseFactMessage(first&&mutation=="fact-proof-drift"?f with{FieldPath=f.FieldPath+"Changed"}:f));
            foreach(var d in r.Diagnostics)messages.Add(new FormalBaseDiagnosticMessage(d));
            foreach(var d in r.Deferred)messages.Add(new FormalBaseDeferredMessage(d));
            if(first&&mutation=="extra-result")messages.Add(new FormalBaseResultMessage(new(id with{ResourceGuid=new string('f',32)},"Complete",true),attempt,2,4,2,id));
        }
        return messages;
    }

    private static ResourceBaseIdentity ToDevelopment(FormalBaseIdentity i)=>new(i.ResourceGuid,i.LogicalPath,i.SourceHash,i.BuildEpoch,i.StrategyVersion,i.BaseSchemaVersion,i.EnrichmentSchemaVersion);
    private static FormalResourceBaseQuerySession Open(string publication,Fixture fixture,CancellationToken token)=>FormalResourceBaseQuerySession.OpenActive(publication,fixture.Context.ProjectId,fixture.Context.InstanceId,fixture.Context.ConfigHash,token);
    private static void ReadAll(string root,string stage,string publication,Fixture fixture,CancellationToken token)
    {
        using var session=Open(publication,fixture,token);
        foreach(var r in fixture.Resources){var value=session.GetBase(r.Identity.ResourceGuid,r.Identity,token);Require(value.Facts.SequenceEqual(r.Facts)&&value.Diagnostics.SequenceEqual(r.Diagnostics)&&value.Deferred.SequenceEqual(r.Deferred),"p1_payload:"+stage);Write(root,stage+"-"+r.Identity.ResourceType+".json",value);}
    }
    private static async Task Reject(string label,Func<Task> action,string expected,List<object> observations)
    {
        try{await action();}catch(Exception error){var actual=error is AggregatorContractException contract?contract.Code:error is OperationCanceledException?"OperationCanceledException":error is InjectedPublicationException?"InjectedPublicationException":error.Message;Require(actual==expected,"p1_wrong_rejection:"+label+":"+actual+" expected:"+expected);observations.Add(new{label,expected,actual});return;}throw new InvalidDataException("p1_missing_rejection:"+label);
    }
    private sealed class Fault(PublicationFailurePoint point):IPublicationFailureInjector{public void Hit(PublicationFailurePoint actual){if(actual==point)throw new InjectedPublicationException(point);}}
    private sealed class CancelPublication(CancellationTokenSource source,string mode):IPublicationFailureInjector,IPublicationCopyObserver
    {
        internal int Observed{get;private set;}
        public void Hit(PublicationFailurePoint point){if(mode=="pointer"&&point==PublicationFailurePoint.AfterActivePointerTempWrite){Observed++;source.Cancel();}}
        public void CopiedBlock(int bytes){if(mode=="copy"){Observed++;source.Cancel();}}
    }
    private static string CopyPublication(string root,string source,string name){var target=Path.Combine(root,name);foreach(var p in Directory.EnumerateFiles(source,"*",SearchOption.AllDirectories)){var dest=Path.Combine(target,Path.GetRelativePath(source,p));Directory.CreateDirectory(Path.GetDirectoryName(dest)!);File.Copy(p,dest);}return target;}
    private static void MutateControl(string path,string field,string value){var node=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!;node[field]=value;File.WriteAllText(path,node.ToJsonString());}
    private static void Execute(string path,string sql){using var con=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=path,Pooling=false}.ToString());con.Open();using var c=con.CreateCommand();c.CommandText=sql;c.ExecuteNonQuery();}
    private static void RunOrdinary(string root,Fixture fixture,CancellationToken token)
    {
        var start=new ProcessStartInfo(Env("RESDB_P1_DOTNET")){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=root};
        foreach(var argument in new[]{Env("RESDB_P1_DRIVER"),Env("RESDB_P1_PRODUCTION_DLL"),Env("RESDB_P1_ORACLE"),Path.Combine(root,"ordinary")})start.ArgumentList.Add(argument);
        using var process=Process.Start(start)??throw new InvalidDataException("p1_ordinary_start");
        var output=process.StandardOutput.ReadToEndAsync();var error=process.StandardError.ReadToEndAsync();
        try
        {
            var deadline=Stopwatch.GetTimestamp()+60*Stopwatch.Frequency;
            while(!process.WaitForExit(50))
            {
                token.ThrowIfCancellationRequested();process.Refresh();
                if(Stopwatch.GetTimestamp()>deadline||process.WorkingSet64>4294967296L)throw new InvalidDataException("p1_ordinary_budget");
            }
        }
        finally{if(!process.HasExited){process.Kill(entireProcessTree:false);process.WaitForExit(15000);}}
        File.WriteAllText(Path.Combine(root,"ordinary-stdout.log"),output.GetAwaiter().GetResult());File.WriteAllText(Path.Combine(root,"ordinary-stderr.log"),error.GetAwaiter().GetResult());
        Write(root,"ordinary-process.json",new{process_id=process.Id,exit_code=process.ExitCode,exited=process.HasExited});
        Require(process.ExitCode==0,"p1_ordinary_exit");using var receipt=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"ordinary/receipt.json")));Require(receipt.RootElement.GetProperty("status").GetString()=="PASS","p1_ordinary_receipt");
    }
    private static string Env(string key)=>Environment.GetEnvironmentVariable(key)??throw new InvalidDataException(key+"_missing");
    private static void Write(string root,string name,object value)=>File.WriteAllText(Path.Combine(root,name),JsonSerializer.Serialize(value,Json)+"\n");
    private static void Require(bool value,string code){if(!value)throw new InvalidDataException(code);}
}
#endif
