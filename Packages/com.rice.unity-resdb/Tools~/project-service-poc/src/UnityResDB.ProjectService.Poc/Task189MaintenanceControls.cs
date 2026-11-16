#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;
using J = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal;

namespace Rice.UnityResDB.ProjectService;

internal static class Task189MaintenanceControls
{
    internal static int Run(ProjectServicePaths paths) => RunAsync(paths).GetAwaiter().GetResult();
    private static void Need(bool value, string label)
    { if (!value) throw new InvalidDataException("task189_maintenance_" + label); }
    private static async Task<int> RunAsync(ProjectServicePaths paths)
    {
        var root = Path.Combine(paths.RunRoot, "task189-maintenance"); Directory.CreateDirectory(root);
        void CaptureCaseEvidence()
        {
            var caseRoot=Path.Combine(paths.RunRoot,"cases"); if(!Directory.Exists(caseRoot))return;
            var files=Directory.GetFiles(caseRoot,"*",SearchOption.AllDirectories);Need(files.Length<=4096,"case_evidence_file_bound");
            long total=0;
            foreach(var file in files)
            {
                var length=new FileInfo(file).Length;total=checked(total+length);
                Need(length<=33554432&&total<=67108864,"case_evidence_byte_bound");
                var destination=Path.Combine(root,"capture-evidence",Path.GetRelativePath(caseRoot,file));
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);File.Copy(file,destination,true);
            }
        }
        CaptureCaseEvidence();
        var regressions = new (Type Owner, string Method)[] {
            (typeof(ProjectBindingAdmissionContractTests), "EnablementInvalidatesAdmissionSnapshot"),
            (typeof(ProjectBindingAdmissionContractTests), "FormalCaptureHasFourOutcomesWithoutLegacyActivation"),
            (typeof(ProjectBindingAdmissionContractTests), "CaptureSurvivesPauseStopAndMissingBaseline"),
            (typeof(ProjectBindingAdmissionContractTests), "InvalidBindingAndQueueFaultsFailClosed"),
            (typeof(ProjectBindingAdmissionContractTests), "TransitionCommitsUsableProductionQueue"),
            (typeof(CoverageExclusionContractTests), "FormalCallbackQueuePreservesCrossBoundarySemantics")
        };
        foreach (var regression in regressions)
        {
            try { regression.Owner.GetMethod(regression.Method, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!.Invoke(null, new object[] { paths }); }
            catch (System.Reflection.TargetInvocationException exception)
            { CaptureCaseEvidence(); File.WriteAllText(Path.Combine(root,"capture-regression-failure.txt"),exception.ToString()); throw new InvalidDataException("task189_capture_regression:" + regression.Method, exception.InnerException); }
        }

        CaptureCaseEvidence();
        var project = Path.Combine(root, "generated-project");
        const string scope = "Assets/Observed";
        const string projectId = "11111111-1111-4111-8111-111111111111";
        const string guid = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        const string requestId = "77777777-7777-4777-8777-777777777777";
        var config = new string('3',64); var instance = FormalBaseCoverage.HashText("task189-c:" + paths.RunRoot);
        foreach (var name in new[] { scope, "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(project,name));
        var workerProject = new ProjectServicePaths(project, Path.GetFileName(paths.RunRoot));
        Directory.CreateDirectory(workerProject.RunRoot);
        var publication = new IndexWorkerPaths(workerProject,"probe").PublicationRoot;
        var source = Path.Combine(project,scope,"sample.mat");
        void Source(char target) => File.WriteAllText(source,
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n  m_Name: Generated\n  m_Shader: {fileID: 4800000, guid: " + new string(target,32) + ", type: 3}\n",new UTF8Encoding(false));
        Source('b'); File.WriteAllText(source+".meta","fileFormatVersion: 2\nguid: "+guid+"\n",new UTF8Encoding(false));
        var journal = new J(workerProject.GeneratedRoot,projectId,instance,config);
        using var process = Process.GetCurrentProcess();
        var producer=journal.StartProducer(Guid.NewGuid().ToString("D"),process.Id,
            new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
        var producerEpoch=J.S(producer,"producer_epoch");
        var observation = new FormalBaseObservationStore(workerProject,projectId,instance,config);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(240)); var token=deadline.Token;
        using var beating=CancellationTokenSource.CreateLinkedTokenSource(token);
        var heartbeat=Task.Run(async () =>
        {
            try { while(true) { journal.Heartbeat(producerEpoch); await Task.Delay(200,beating.Token).ConfigureAwait(false); } }
            catch(OperationCanceledException) when(beating.IsCancellationRequested) { }
        },CancellationToken.None);
        var checks=new List<string>(); var launches=new List<IndexWorkerLaunchObservation>(); var jobs=new List<object>();
        var ordinary=Environment.GetEnvironmentVariable("RESDB_TASK189_PRODUCTION_DLL") ?? throw new InvalidDataException("ordinary_worker_missing");
        void Save(string name,object value) => File.WriteAllText(Path.Combine(root,name),JsonSerializer.Serialize(value,new JsonSerializerOptions { WriteIndented=true }));
        string? Current()
        {
            var active=Path.Combine(publication,"active-generation.json"); if(!File.Exists(active))return null;
            using var doc=JsonDocument.Parse(File.ReadAllBytes(active));return doc.RootElement.GetProperty("generation").GetString();
        }
        void Append() => journal.Append(producerEpoch,new[]{scope+"/sample.mat"},Array.Empty<string>(),Array.Empty<string>(),Array.Empty<string>());
        async Task<FormalBaseObservationSnapshot> Online()
        {
            for(var i=0;i<15;i++)
            {
                var state=observation.CaptureSnapshot(token); if(state.Online)return state;
                await Task.Delay(100,token).ConfigureAwait(false);
            }
            throw new InvalidDataException("producer_not_online");
        }
        var count=0;
        async Task<IndexWorkerResult> Build(string label,bool confirm=true,bool afterFence=false,bool bad=false,bool cancel=false)
        {
            var job="observed-"+(++count).ToString("D2"); Need(count<=12,"worker_bound");
            observation.EstablishFence(job,Current());
            if(afterFence)Append();
            var roots=ProductionSourceRootResolver.Resolve(project,new[]{scope});
            var plan=new ManifestReconcilePlan(ManifestReconcileMode.Full,new[]{ManifestReconcileReason.ManualFull},Array.Empty<string>(),Array.Empty<string>(),Array.Empty<string>());
            var manifest=ReconcileManifestStore.Publish(workerProject,Path.Combine(workerProject.ManifestJobsRoot,job),new(config,roots.Select(r=>r.Scope).ToArray()),
                ProductionManifestScanner.Enumerate(roots,new ProductionExcludeMatcher(Array.Empty<string>()),token,continueOnInvalidMeta:true),new(new ExternalSortOptions(16,4,262144)));
            var receipt=new IndexWorkerManifestReceipt(IndexWorkerManifestReceipt.ExpectedSchema,ManifestInvariant.ComputeScopeHash(manifest.Descriptor.Scope),
                ManifestReconcilePlanner.ComputePlanHash(plan),IndexWorkerProtocol.ComputeSha256(manifest.DescriptorPath),manifest.Descriptor.RecordCount,manifest.Descriptor.IndexedRecordCount,true,null);
            var limits=new IndexWorkerLimits(1,16,4,1,65536,16,65536,67108864,33554432,1073741824,0,0,30000,1073741824,1073741824,1073741824,60000,60000,0,50,5000,0);
            var request=new IndexWorkerRequest(IndexWorkerRequest.FormalSchema,job,Guid.NewGuid().ToString("D"),manifest.DescriptorPath,plan,receipt,roots.Select(r=>r.Binding).ToArray(),
                IndexWorkerPreviewProfileComposer.Compose(IndexWorkerParallelSettingsDocument.CreateDefault(projectId)),ProductionExecutionProfileSnapshot.CreatePoc(limits),true)
            { WorkerLaunchId=IndexWorkerProtocol.DeriveValidationLaunchId(job),
                FormalBase=new(projectId,instance,config,Guid.NewGuid().ToString("D"),new[]{"Material","Animation"},new[]{scope},Array.Empty<string>(),receipt.DescriptorSha256,receipt.ScopeHash) };
            var worker=new IndexWorkerPaths(workerProject,job);
            if(cancel){Directory.CreateDirectory(worker.ControlRoot);File.WriteAllText(worker.CancelPath,"cancel\n");}
            var before=Current();
            var result=await new IndexWorkerLauncher(workerProject,ordinary).ExecuteAsync(request,token,launches.Add).ConfigureAwait(false);
            Save(label+"-result.json",result); Save(label+"-request.json",request);jobs.Add(new{label,job,before,generation=result.Generation,published=result.Published});
            if(!bad&&!cancel)
            {
                Need(result.Published&&Current()==request.Generation,"published:"+label+":"+result.FailureCode);
                if(confirm)observation.ConfirmPublished(job,token);
                using var reader=FormalResourceBaseQuerySession.OpenActive(publication,projectId,instance,config,token);
                Need(reader.GetBase(guid,token:token).Identity.SourceHash==Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(source))),"actual_source_hash");
            }
            else Need(!result.Published&&Current()==before&&(cancel?result.State==IndexWorkerTerminalState.Cancelled:result.FailureCode=="formal_base_provider_invalid"),"failed_preserves:"+label+":"+result.FailureCode);
            return result;
        }
        try
        {
            var initial=await Online();Need(initial.State=="unavailable"&&initial.Reason=="baseline_required"&&initial.AppliedWatermark==null,"zero_not_fresh");
            var baseline=await Build("01-baseline"); var state=await Online();
            Need(state.State=="fresh"&&state.ObservedWatermark==0&&state.AppliedWatermark==0&&state.AppliedGeneration==baseline.Generation,"baseline_zero_confirmed");checks.Add("zero_watermark_requires_published_baseline");
            await using(var dispatcher=new FormalBaseQueryDispatcher(new(projectId,instance,config),publication,observation:observation))
            {
                var request=new FormalBaseWireRequest(requestId,new(projectId,instance,config),"get_base",true,guid,null){Version=4};
                var response=FormalBaseQueryCodec.Decode(await dispatcher.ExecuteAsync(request,token),new(token));
                Need(response.Ok&&response.Result is FormalBaseWireObserved { Freshness.State:"fresh" },"actual_store_v4_fresh");
                Save("actual-v4-fresh.json",JsonDocument.Parse(FormalBaseQueryCodec.Encode(response,new(token))).RootElement.Clone());
            }
            checks.Add("v4_actual_observation_receipt");
            var executedAfterFenceFailure=false;
            var fenceFailure=await ProductionProjectServiceHost.RunFormalObservedIndexAsync(
                () => throw new InvalidDataException("generated_reload_between_observation_and_fence"),token,
                _ => { executedAfterFenceFailure=true;throw new InvalidOperationException("worker_must_not_launch"); });
            Need(!executedAfterFenceFailure&&!fenceFailure.Published&&fenceFailure.FailureCode=="formal_base_observation_unavailable"&&Current()==baseline.Generation,
                "fence_race_fails_only_job");checks.Add("fence_race_converges_before_worker");

            Source('c');Append();
            var changed=await Build("02-change-plus-tail",afterFence:true);state=await Online();
            Need(state.State=="pending"&&state.AppliedWatermark==1&&state.ObservedWatermark==2&&state.AppliedGeneration==changed.Generation,"fence_does_not_swallow_tail");checks.Add("post_fence_change_preserved");
            var tail=await Build("03-published-unconfirmed",confirm:false);
            Need(observation.CaptureSnapshot(token).State!="fresh","committed_not_confirmed");
            var activeBefore=File.ReadAllBytes(Path.Combine(publication,"active-generation.json"));
            observation.RecoverPublishedActive(token); observation.ConfirmPublished(tail.JobId,token);
            Need(activeBefore.SequenceEqual(File.ReadAllBytes(Path.Combine(publication,"active-generation.json")))&&count==3,"idempotent_confirm_no_publish");
            state=await Online();Need(state.State=="fresh"&&state.AppliedWatermark==2,"tail_confirmed");checks.Add("published_confirmation_recovery_idempotent");
            var rejected=false;try{observation.ConfirmPublished(baseline.JobId,token);}catch(InvalidDataException){rejected=true;}
            Need(rejected&&observation.CaptureSnapshot(token).AppliedGeneration==tail.Generation,"wrong_generation_confirm_rejected");checks.Add("wrong_generation_confirmation_rejected");
            File.WriteAllText(source,"%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n  broken: [\n");Append();
            await Build("04-bad-source",bad:true);Need(observation.CaptureSnapshot(token).State=="pending","failure_no_ack");
            Source('c');await Build("05-cancel",cancel:true);Need(observation.CaptureSnapshot(token).State=="pending","cancel_no_ack");checks.Add("failed_cancelled_candidate_keeps_pending");
            var queryControls=await Task189FreshQueryControls.RunAsync(publication,new(projectId,instance,config),guid,Path.Combine(root,"query-controls"),token);
            checks.Add("v4_protocol_injected_observation_controls");
            Save("jobs.json",jobs);Save("launches.json",launches);
            Save("receipt.json",new {schema="task189-maintenance-controls-v1",status="PASS",run_id=Path.GetFileName(paths.RunRoot),
                source_snapshot_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256=Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                actual_workers=count,successful_generations=3,capture_regressions=regressions.Length,checks,query_controls=queryControls,real_project_operations=0});
            return 0;
        }
        finally{beating.Cancel();await heartbeat.ConfigureAwait(false);}
    }
}
#endif
