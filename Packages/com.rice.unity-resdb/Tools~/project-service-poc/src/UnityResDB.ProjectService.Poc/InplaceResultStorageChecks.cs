#if RESDB_PROVIDER_VALIDATION_HARNESS
using Microsoft.Data.Sqlite;
using A=Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static partial class InplaceResultStorage
{
    internal static void Checks()
    {
        var completed=new List<string>();var root=Path.Combine(Work,"mechanisms");Directory.CreateDirectory(root);
        void Mark(string name){completed.Add(name);Write(Path.Combine(Evidence,"checks.json"),new{status="running",passed=completed});Console.WriteLine("INPLACE_CHECK|"+name+"|PASS");}
        void Expect(Action action,string expected)
        {
            try{action();}catch(Exception e)when(e is A.AggregatorContractException contract
                ? string.Equals(contract.Code,expected,StringComparison.Ordinal) ||
                  expected=="inplace seal counts and input" && contract.Code=="sqlite_row_count_mismatch" &&
                  contract.Message.StartsWith(expected+" affected ",StringComparison.Ordinal)
                : e.ToString().Contains(expected,StringComparison.Ordinal)){return;}
            throw new InvalidOperationException("inplace_negative_not_rejected:"+expected);
        }
        A.AggregatorDatabase Database(string name)=>new(Path.Combine(root,name+".sqlite"),coverageSchema:A.AggregatorDatabase.MetaCoverageSchema,
            storagePolicy:A.AggregatorStoragePolicy.FreshFullCandidateFast,inplaceResultStorage:true);
        (int batches,long bytes) Supply(A.AggregatorDatabase db,A.ProviderFileStarted start,int count,string? target=null)
        {
            db.StartAttempt(start);var batches=0;long bytes=0;
            for(var p=0;p<count;p+=16)
            {
                var batch=A.FactBatchInput.Create(batches,Enumerable.Range(p,Math.Min(16,count-p)).Select(n=>Fact(0,n,start.Provider,target)).ToArray());
                db.WriteBatch(start,new(start.AttemptId,start.SourcePath,batch));batches++;bytes+=batch.SerializedByteCount;
            }return(batches,bytes);
        }
        void Finish(A.AggregatorDatabase db,A.ProviderFileStarted start,int count)
        {
            var tail=Supply(db,start,count);db.CompleteAttempt(start,new(start.AttemptId,start.SourcePath,tail.batches,count,tail.bytes,new(0,128,0)));
        }
        using(var db=Database("unsealed"))
        {
            db.AcceptIdentity(Identity(0));var s=Started(0);Supply(db,s,2);
            Require(db.InplaceProbe("SELECT count(*) FROM reference_evidence;")==0,"inplace_unsealed_visible");
            Expect(()=>db.InplaceMutateForCheck("INSERT INTO inplace_bindings VALUES('"+GuidFor(1)+"','unity_yaml_v1','r-0','current');"),"inplace_unsealed_binding");
            Expect(()=>db.ValidateCandidate(A.AggregatorResultMode.Summary),"incomplete_staging_attempts");
        }Mark("unsealed_not_selected_or_validated");
        using(var db=Database("missing-slot"))
        {
            db.AcceptIdentity(Identity(0));Expect(()=>db.ValidateCandidate(A.AggregatorResultMode.Summary),"candidate_identity_incomplete");
        }Mark("required_provider_slot_missing_rejected");
        using(var db=Database("zero-replacement"))
        {
            db.AcceptIdentity(Identity(0));Finish(db,Started(0),2);
            db.InplacePrepareReplacement(Identity(0),"unity_yaml_v1",false);Finish(db,Started(0,prefix:"zero-"),0);
            var summary=db.ValidateCandidate(A.AggregatorResultMode.Summary).Summary;
            Require(summary.EvidenceCount==0&&summary.EdgeCount==0&&summary.CompletedAttemptCount==1,"inplace_zero_did_not_replace");
        }Mark("zero_replaces_nonzero_with_explicit_complete_binding");
        using(var db=Database("multi-provider"))
        {
            db.AcceptIdentity(Identity(0));Finish(db,Started(0),2);Finish(db,Started(0,"other_provider","other-"),2);
            db.InplacePrepareReplacement(Identity(0),"unity_yaml_v1",false);Finish(db,Started(0,prefix:"zero-"),0);
            Require(db.InplaceProbe("SELECT count(*) FROM inplace_bindings;")==2&&db.InplaceProbe("SELECT count(*) FROM reference_edges;")==2,
                "inplace_shared_edges_deleted");var summary=db.ValidateCandidate(A.AggregatorResultMode.Summary).Summary;
            Require(summary.EvidenceCount==2&&summary.EdgeCount==2&&summary.CompletedAttemptCount==2,"inplace_provider_slot_mismatch");
        }Mark("multi_provider_shared_edges_retained");
        using(var db=Database("counts"))
        {
            db.AcceptIdentity(Identity(0));var s=Started(0);Supply(db,s,2);
            Expect(()=>db.CompleteAttempt(s,new(s.AttemptId,s.SourcePath,1,3,0)),"terminal_count_mismatch");
            Require(db.InplaceProbe("SELECT count(*) FROM inplace_bindings;")==0,"inplace_bad_counts_selected");
        }Mark("persistent_count_mismatch_rejected");
        using(var db=Database("input"))
        {
            db.AcceptIdentity(Identity(0));var s=Started(0);var tail=Supply(db,s,2);
            db.InplaceMutateForCheck("UPDATE assets SET source_sha256='"+Sha("drift")+"',source_evidence_digest='"+Sha("drift")+"';");
            Expect(()=>db.CompleteAttempt(s,new(s.AttemptId,s.SourcePath,tail.batches,2,tail.bytes)),"inplace seal counts and input");
            Require(db.InplaceProbe("SELECT count(*) FROM inplace_bindings;")==0,"inplace_drift_selected");
        }Mark("input_proof_mismatch_rejected");
        using(var db=Database("stale"))
        {
            db.AcceptIdentity(Identity(0));Finish(db,Started(0),2);
            db.InplacePrepareReplacement(Identity(0,true),"unity_yaml_v1",true);var s=Started(0,prefix:"failed-");var tail=Supply(db,s,1);
            db.FailAttempt(s,new(s.AttemptId,s.SourcePath,"parse_failure","generated failure",false,tail.batches,1));
            Require(db.InplaceProbe("SELECT count(*) FROM reference_evidence;")==2&&
                db.InplaceProbe("SELECT count(*) FROM assets WHERE freshness='stale' AND source_sha256<>fact_source_sha256;")==1&&
                db.InplaceProbe("SELECT count(*) FROM file_attempts WHERE state='failed';")==1,"inplace_stale_identity_lost");
            Require(db.ValidateCandidate(A.AggregatorResultMode.Summary).Summary.CandidateStatus=="valid_degraded","inplace_stale_claimed_complete");
        }Mark("explicit_old_result_stale_and_new_failure_separate");
        using(var db=Database("required-failure"))
        {
            db.AcceptIdentity(Identity(0));var s=Started(0);var tail=Supply(db,s,1);
            db.FailAttempt(s,new(s.AttemptId,s.SourcePath,"parse_failure","required failure",false,tail.batches,1));
            var summary=db.ValidateCandidate(A.AggregatorResultMode.Summary).Summary;
            Require(summary.EvidenceCount==0&&summary.CandidateStatus!="valid_complete"&&summary.FailedAttemptCount==1,
                "inplace_required_failure_downgraded");
            Expect(()=>Require(summary.CandidateStatus=="valid_complete","fresh_complete_required"),"fresh_complete_required");
        }Mark("required_failure_not_complete_or_partial_evidence");
        using(var db=Database("rollback"))
        {
            db.AcceptIdentity(Identity(0));
            using(db.BeginWriterBatch()){var s=Started(0);Finish(db,s,2);}
            Require(db.InplaceProbe("SELECT count(*) FROM inplace_results;")==0&&db.InplaceProbe("SELECT count(*) FROM reference_evidence;")==0,
                "inplace_uncommitted_transaction_survived");
            Finish(db,Started(0,prefix:"committed-"),2);
            Expect(()=>db.InplaceMutateForCheck("DELETE FROM inplace_facts;"),"inplace_selected_cleanup");
            db.ValidateCandidate(A.AggregatorResultMode.Summary);
        }Mark("transaction_rollback_and_selected_cleanup_guard");
        using(var db=Database("targets"))
        {
            db.AcceptIdentity(Identity(0));var catalog=A.TargetCatalogBatchInput.Create(0,new[]{
                new A.TargetCatalogEntryInput(GuidFor(10),A.TargetCatalogKind.ExcludedTarget),new A.TargetCatalogEntryInput(GuidFor(11),A.TargetCatalogKind.PackageUnavailable)});
            db.AcceptTargetCatalogBatch(catalog);var s=Started(0);db.StartAttempt(s);
            var targets=new[]{GuidFor(1),GuidFor(900000),A.AggregatorValue.BuiltInGuids[0],GuidFor(10),GuidFor(11)};
            var batch=A.FactBatchInput.Create(0,targets.Select((t,p)=>Fact(0,p,target:t)).ToArray());db.WriteBatch(s,new(s.AttemptId,s.SourcePath,batch));
            db.CompleteAttempt(s,new(s.AttemptId,s.SourcePath,1,5,batch.SerializedByteCount));
            var snapshot=db.ValidateAndSnapshot();Require(snapshot.Evidence.Select(e=>e.TargetState).Order().SequenceEqual(
                new[]{"project_target","missing_target","external_builtin","excluded_target","package_unavailable"}.Order()),"inplace_target_states");
            Require(snapshot.LogicalContentSha256.Length==64,"inplace_logical_digest_missing");
        }Mark("all_target_interpretations_and_shared_logical_digest");
        ProtocolChecks(root).GetAwaiter().GetResult();Mark("shared_writer_cross_stream_missing_batch_and_count_guards");
        CancellationCheck(root).GetAwaiter().GetResult();Mark("shared_writer_precommit_cancellation");
        Directory.Delete(root,recursive:true);
        Write(Path.Combine(Evidence,"checks.json"),new{status="complete",functional_verdict="PASS",passed=completed,check_root_removed=!Directory.Exists(root),
            boundary="stale mechanism is in-candidate explicit policy only; not production baseline/incremental acceptance"});
    }

    private static async Task ProtocolChecks(string root)
    {
        foreach(var b in new[]{false,true})foreach(var kind in new[]{"stream","missing","count"})
        {
            var path=Path.Combine(root,$"protocol-{b}-{kind}.sqlite");
            await using var writer=new A.SingleWriterFactAggregator(path,Limits,coverageSchema:A.AggregatorDatabase.MetaCoverageSchema,
                storagePolicy:A.AggregatorStoragePolicy.FreshFullCandidateFast,consumerCollectionPolicy:A.AggregatorConsumerCollectionPolicy.FreshFullRebuild,
                inplaceResultStorage:b);
            var s=Started(0);var code=kind=="stream"?"attempt_path_mismatch":kind=="missing"?"batch_sequence_mismatch":"completed_terminal_count_mismatch";
            Exception? failure=null;
            try
            {
                await writer.PublishAsync(new A.AssetIdentityAccepted(Identity(0)));await writer.PublishAsync(s);
                if(kind=="stream")await writer.PublishAsync(new A.FactBatchProduced(s.AttemptId,"Assets/Wrong.asset",Batch(0,0,2,0)));
                else if(kind=="missing")await writer.PublishAsync(new A.FactBatchProduced(s.AttemptId,s.SourcePath,Batch(0,0,2,1)));
                else await writer.PublishAsync(new A.ProviderFileCompleted(s.AttemptId,s.SourcePath,0,2,0));
                await writer.CompleteAsync();
            }catch(Exception e){failure=e;}
            if(failure is not A.AggregatorContractException contract || !string.Equals(contract.Code,code,StringComparison.Ordinal))
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure??new InvalidOperationException("inplace_protocol_negative:"+kind)).Throw();
        }
    }

    private static async Task CancellationCheck(string root)
    {
        foreach(var b in new[]{false,true})
        {
            using var cancellation=new CancellationTokenSource();var gate=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var path=Path.Combine(root,"cancel-"+b+".sqlite");
            await using(var writer=new A.SingleWriterFactAggregator(path,Limits,cancellationToken:cancellation.Token,writerStartGate:gate.Task,
                coverageSchema:A.AggregatorDatabase.MetaCoverageSchema,storagePolicy:A.AggregatorStoragePolicy.FreshFullCandidateFast,
                consumerCollectionPolicy:A.AggregatorConsumerCollectionPolicy.FreshFullRebuild,inplaceResultStorage:b))
            {
                await writer.PublishAsync(new A.AssetIdentityAccepted(Identity(0)));cancellation.Cancel();gate.SetResult();
                var cancelled=false;try{await writer.CompleteAsync();}catch(OperationCanceledException){cancelled=true;}
                Require(cancelled,"inplace_cancellation_not_observed");
            }
            using var c=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=path,Mode=SqliteOpenMode.ReadOnly,Pooling=false}.ToString());c.Open();
            using var q=c.CreateCommand();q.CommandText="SELECT count(*) FROM assets;";
            Require(Convert.ToInt64(q.ExecuteScalar())==0,"inplace_cancelled_transaction_committed");
        }
    }
}
#endif
