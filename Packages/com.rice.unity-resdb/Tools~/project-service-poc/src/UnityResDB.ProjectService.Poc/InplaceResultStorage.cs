#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using A=Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static partial class InplaceResultStorage
{
    internal static readonly JsonSerializerOptions Json=new(){WriteIndented=true};
    internal static readonly A.AggregatorLimits Limits=new(8,4,new(16,65536),new(64,65536));
    internal static string Evidence=>Env("RESDB_INPLACE_EVIDENCE");
    internal static string Work=>Env("RESDB_INPLACE_WORK");
    internal static string Source=>Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256");
    internal static string Harness=>Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256");
    internal static string Production=>Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256");
    internal static string Env(string name)=>Environment.GetEnvironmentVariable(name)??throw new InvalidOperationException(name);
    internal static string GuidFor(int n)=>n.ToString("x32",CultureInfo.InvariantCulture);
    internal static string Sha(string s)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s))).ToLowerInvariant();
    internal static string HashFile(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
    internal static string PathFor(int i)=>$"Assets/R{i:D4}.asset";
    internal static A.AssetIdentityInput Identity(int i,bool changed=false)=>new(GuidFor(i+1),PathFor(i),"yaml_candidate",
        A.AssetNodeKind.Structured,A.OutgoingCoverageKind.Structured,Sha("meta:"+i),Sha((changed?"changed:":"source:")+i),
        A.SourceEvidenceKinds.ContentSha256V1,Sha((changed?"changed:":"source:")+i),128);
    internal static A.ProviderFileStarted Started(int i,string provider="unity_yaml_v1",string prefix="r-")=>
        new(prefix+i,PathFor(i),GuidFor(i+1),provider,"task164-v1");
    internal static A.ReferenceFactInput Fact(int i,int p,string provider="unity_yaml_v1",string? target=null)=>
        new(GuidFor(i+1),target??GuidFor(p%2==0?1:900000),A.ReferenceRelation.SerializedReference,
            new(PathFor(i),provider,new(0,114,11400000,false),"link_"+p,p+1,1,21,2,null));
    internal static A.FactBatchInput Batch(int i,int start,int count,int sequence,string provider="unity_yaml_v1")=>
        A.FactBatchInput.Create(sequence,Enumerable.Range(start,count).Select(p=>Fact(i,p,provider)).ToArray());
    internal static void Require(bool b,string code){if(!b)throw new InvalidOperationException(code);}
    internal static void Write(string path,object value)=>File.WriteAllText(path,JsonSerializer.Serialize(value,Json),new UTF8Encoding(false));
    internal static T Read<T>(string path)=>JsonSerializer.Deserialize<T>(File.ReadAllText(path),Json)!;
    internal static long Bytes(string root)=>Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories).Sum(p=>new FileInfo(p).Length);
    internal static void Budget(long deadline)=>Require(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()<deadline-10000,"inplace_budget");
    internal sealed record Cell(string Name,int Density,int Count,string Nonce,int Pid,long StartTicks,
        string SourceSnapshot,string HarnessHash,string ProductionHash,string EventsSha,string SemanticSha,string LogicalSha,
        double CombinedSeconds,double IndependentSeconds,long SampledPeakBytes,int CapacitySamples,
        long FinalBytes,A.AggregatorRunMetrics Metrics,IReadOnlyDictionary<string,long>? InplaceStopwatchTicks,bool DatabaseRemoved,bool OutputsClosed);

    internal static int Run(ProjectServicePaths paths)
    {
        Directory.CreateDirectory(Evidence);Directory.CreateDirectory(Work);
        var cells=new List<Cell>();var phase="recipe";long deadline=0;var clock=Stopwatch.StartNew();
        try
        {
            Require(HashFile(Assembly.GetExecutingAssembly().Location)==Harness,"inplace_parent_binary");
            Write(Path.Combine(Evidence,"recipe.json"),new{
                schema="task164-events-recipe-v1",project_uuid="16400000-0000-4000-8000-000000000001",
                groups=new[]{0,2,64},count=1024,order=new[]{"A1","B1","B2","A2"},total_occurrences=67584,
                source_guid="(i+1).ToString(x32)",source_path="Assets/R{i:D4}.asset",
                meta_hash="sha256(UTF8(meta:+decimal i))",source_hash="sha256(UTF8(source:+decimal i))",source_length=128,
                provider="unity_yaml_v1",registry="task164-v1",document=new{index=0,class_id=114,anchor=11400000,stripped=false},
                target="even position -> guid1; odd position -> guid900000 (missing)",relation="serialized_reference",
                field="link_{p}",line="p+1",column=1,file_id=21,serialized_type=2,meta_first=(string?)null,
                evidence=new{elapsed_milliseconds=0,source_bytes_read=128,diagnostic_count=0},limits=Limits,
                storage="FreshFullCandidateFast",consumer="FreshFullRebuild",producer="single serial; no parser",
                independent_expectation="Every position, full evidence fields, hashes, current/completed coverage, both targets, distinct edges, counts and explicit zero binding; independently queried in source/line order",
                max_directory_bytes=1L<<30,max_cell_bytes=256L<<20,max_references=100000,
                capacity_observation="after every 32 published logical events and after complete; sampled maximum, not instantaneous peak",
                preparation_started_utc="2026-10-24T15:14:40Z",source_snapshot=Source,harness_hash=Harness,production_hash=Production});
            phase="checks";Checks();
            Write(Path.Combine(Evidence,"preparation-checks-closed.json"),new{utc=DateTimeOffset.UtcNow,checks_complete=true});
            phase="comparison";deadline=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+600000;clock.Restart();
            Write(Path.Combine(Evidence,"comparison-start.json"),new{started_utc_ms=deadline-600000,deadline_utc_ms=deadline,reserve_ms=10000});
            // First main input generation is the bounded typed stream inside the first cell. Recipe is already closed.
            foreach(var density in new[]{0,2,64})foreach(var branch in new[]{"A1","B1","B2","A2"})
            {
                Budget(deadline);var name=$"r{density}-{branch}";phase=name;
                var nonce=System.Guid.NewGuid().ToString("N");var output=Path.Combine(Evidence,name+".json");
                var start=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false,RedirectStandardOutput=true,
                    RedirectStandardError=true,CreateNoWindow=true,WorkingDirectory=Work};
                start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
                foreach(var arg in new[]{"inplace-result-storage-child",name,density.ToString(),branch,nonce,deadline.ToString(),output})start.ArgumentList.Add(arg);
                using var process=Process.Start(start)!;var pid=process.Id;var ticks=process.StartTime.ToUniversalTime().Ticks;
                var stdout=process.StandardOutput.ReadToEndAsync();var stderr=process.StandardError.ReadToEndAsync();
                var exited=process.WaitForExit((int)Math.Max(1,deadline-10000-DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
                if(!exited){process.Kill(entireProcessTree:true);process.WaitForExit();}
                File.WriteAllText(Path.Combine(Evidence,name+".stdout.log"),stdout.GetAwaiter().GetResult());
                File.WriteAllText(Path.Combine(Evidence,name+".stderr.log"),stderr.GetAwaiter().GetResult());
                Write(Path.Combine(Evidence,name+".caller.json"),new{pid,start_utc_ticks=ticks,exited,exit_code=process.ExitCode,
                    stdout_closed=stdout.IsCompletedSuccessfully,stderr_closed=stderr.IsCompletedSuccessfully,nonce,
                    output_sha256=File.Exists(output)?HashFile(output):null});
                Require(exited&&process.ExitCode==0&&stdout.IsCompletedSuccessfully&&stderr.IsCompletedSuccessfully,"inplace_child_failed:"+name);
                var cell=Read<Cell>(output);Require(cell.Name==name&&cell.Pid==pid&&cell.StartTicks==ticks&&cell.Nonce==nonce&&
                    cell.SourceSnapshot==Source&&cell.HarnessHash==Harness&&cell.ProductionHash==Production&&
                    cell.DatabaseRemoved&&cell.OutputsClosed&&cell.Count==1024&&cell.Density==density,"inplace_child_binding");
                var first=cells.FirstOrDefault(c=>c.Density==density);
                if(first!=null)Require(first.SemanticSha==cell.SemanticSha&&first.EventsSha==cell.EventsSha&&first.LogicalSha==cell.LogicalSha,
                    "inplace_semantic_difference:"+name);
                cells.Add(cell);Console.WriteLine("INPLACE_CELL|"+name+"|"+cell.CombinedSeconds);Budget(deadline);
            }
            var groups=new[]{0,2,64}.Select(d=>{
                var c=cells.Where(c=>c.Density==d).ToArray();var drift=Math.Abs(c[0].CombinedSeconds-c[3].CombinedSeconds)/Math.Min(c[0].CombinedSeconds,c[3].CombinedSeconds);
                return new{density=d,a_drift=drift,b1_a1=c[1].CombinedSeconds/c[0].CombinedSeconds,b2_a2=c[2].CombinedSeconds/c[3].CombinedSeconds,
                    gain1=c[0].CombinedSeconds-c[1].CombinedSeconds,gain2=c[3].CombinedSeconds-c[2].CombinedSeconds,
                    short_group=Math.Min(c[0].CombinedSeconds,c[3].CombinedSeconds)<1};}).ToArray();
            var high=groups[2];var inconclusive=groups.Any(g=>g.a_drift>.10||g.short_group);
            var signal=!inconclusive&&high.b1_a1<=.90&&high.b2_a2<=.90&&high.gain1>=1&&high.gain2>=1&&groups.Take(2).All(g=>g.b1_a1<=1.10&&g.b2_a2<=1.10);
            Write(Path.Combine(Evidence,"comparison.json"),new{schema="unity-resdb-inplace-result-storage-v1",status="complete",
                functional_verdict="PASS",performance_verdict=signal?"CONTINUE_SIGNAL":inconclusive?"INCONCLUSIVE":"NO_CONTINUE_SIGNAL",
                source_snapshot=Source,harness_hash=Harness,production_hash=Production,cells,groups,
                comparison_elapsed_seconds=clock.Elapsed.TotalSeconds,all_caller_outputs_closed=true,all_cell_databases_removed=true,
                no_active_publication=true,claim="Generated typed-event storage screening only; no parser, ZT or representative Full Rebuild claim."});
            Budget(deadline);return 0;
        }
        catch(Exception error)
        {
            Write(Path.Combine(Evidence,"failure.json"),new{phase,original_error=error.ToString(),completed_cells=cells,
                comparison_started=deadline!=0,elapsed_seconds=clock.Elapsed.TotalSeconds,no_retry=true,source_snapshot=Source});
            Console.Error.WriteLine(error);return 1;
        }
    }

    internal static int Child(string[] args)
    {
        var name=args[0];var output=args[5];
        try
        {
            var density=int.Parse(args[1]);var mode=args[2][0];var deadline=long.Parse(args[4]);
            Require(HashFile(Assembly.GetExecutingAssembly().Location)==Harness,"inplace_child_binary");Budget(deadline);
            _=RunCell("warm-"+name,2,4,mode,args[3],deadline).GetAwaiter().GetResult();
            var result=RunCell(name,density,1024,mode,args[3],deadline).GetAwaiter().GetResult();
            Write(output,result);Budget(deadline);return 0;
        }
        catch(Exception error){Write(output+".failure.json",new{name,original_error=error.ToString(),no_retry=true});Console.Error.WriteLine(error);return 1;}
    }

    internal static async Task<Cell> RunCell(string name,int density,int count,char mode,string nonce,long deadline)
    {
        var root=Path.Combine(Work,"cell-"+name);Directory.CreateDirectory(root);var dbPath=Path.Combine(root,"candidate.sqlite");
        using var stop=new CancellationTokenSource(TimeSpan.FromMilliseconds(Math.Max(1,deadline-10000-DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())));
        var token=stop.Token;var process=Process.GetCurrentProcess();var combined=Stopwatch.StartNew();
        long peak=0;var samples=0;long messages=0;using var events=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Capacity(){var cell=Bytes(root);var total=Bytes(Work);peak=Math.Max(peak,cell);samples++;
            Require(cell<=256L<<20&&total<=1L<<30,"inplace_capacity");Budget(deadline);}
        A.AggregatorRunResult result;
        IReadOnlyDictionary<string,long>? inplaceCosts=null;
        A.AggregatorDatabase.InplaceCostsObserved.Value=costs=>inplaceCosts=costs;
        await using(var writer=new A.SingleWriterFactAggregator(dbPath,Limits,cancellationToken:token,
            coverageSchema:A.AggregatorDatabase.MetaCoverageSchema,storagePolicy:A.AggregatorStoragePolicy.FreshFullCandidateFast,
            consumerCollectionPolicy:A.AggregatorConsumerCollectionPolicy.FreshFullRebuild,resultMode:A.AggregatorResultMode.Summary,
            inplaceResultStorage:mode=='B'))
        {
            async Task Send(A.AggregatorMessage message)
            {
                var bytes=JsonSerializer.SerializeToUtf8Bytes(message,message.GetType());events.AppendData(bytes);events.AppendData(new byte[]{10});
                await writer.PublishAsync(message,token);if(++messages%32==0)Capacity();
            }
            for(var i=0;i<count;i++)
            {
                await Send(new A.AssetIdentityAccepted(Identity(i)));var start=Started(i);await Send(start);
                var batches=0;long serialized=0;
                for(var p=0;p<density;p+=16){var batch=Batch(i,p,Math.Min(16,density-p),batches++);serialized+=batch.SerializedByteCount;
                    await Send(new A.FactBatchProduced(start.AttemptId,start.SourcePath,batch));}
                await Send(new A.ProviderFileCompleted(start.AttemptId,start.SourcePath,batches,density,serialized,new(0,128,0)));
            }
            await Send(new A.CandidateCatalogCompleted(count,0,0,0){MetaCoverage=new(0,Array.Empty<string>(),false)});
            result=await writer.CompleteAsync();
        }
        Capacity();var independent=Stopwatch.StartNew();var semantic=CheckExpected(dbPath,count,density,mode=='B');independent.Stop();
        var finalBytes=Bytes(root);Directory.Delete(root,recursive:true);combined.Stop();
        Require(!Directory.Exists(root),"inplace_cell_cleanup");Budget(deadline);
        return new(name,density,count,nonce,process.Id,process.StartTime.ToUniversalTime().Ticks,Source,Harness,Production,
            Convert.ToHexString(events.GetHashAndReset()).ToLowerInvariant(),semantic,result.Summary.LogicalContentSha256,
            combined.Elapsed.TotalSeconds,independent.Elapsed.TotalSeconds,peak,samples,finalBytes,result.Metrics,inplaceCosts,true,true);
    }

    internal static string CheckExpected(string database,int count,int density,bool inplace)
    {
        using var c=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=database,Mode=SqliteOpenMode.ReadOnly,Pooling=false}.ToString());c.Open();
        long Scalar(string sql){using var cmd=c.CreateCommand();cmd.CommandText=sql;return Convert.ToInt64(cmd.ExecuteScalar());}
        Require(Scalar("SELECT count(*) FROM assets;")==count&&Scalar("SELECT count(*) FROM file_attempts WHERE state='completed';")==count,
            "inplace_expected_assets_attempts");
        Require(Scalar("SELECT count(*) FROM assets WHERE completeness='complete' AND freshness='candidate' AND fact_meta_sha256=meta_sha256 AND fact_source_sha256=source_sha256;")==count,"inplace_expected_coverage");
        Require(Scalar("SELECT count(*) FROM reference_evidence;")==(long)count*density&&Scalar("SELECT count(*) FROM provisional_reference_facts;")==0,
            "inplace_expected_occurrences");
        Require(Scalar("SELECT count(*) FROM reference_edges;")==(density==0?0:count*2),"inplace_expected_edges");
        if(inplace)Require(Scalar("SELECT count(*) FROM inplace_bindings;")==count&&Scalar("SELECT count(*) FROM inplace_results WHERE sealed=1;")==count&&
            Scalar("SELECT count(*) FROM inplace_facts;")==(long)count*density,"inplace_expected_explicit_zero_and_body");
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using(var assets=c.CreateCommand())
        {
            assets.CommandText="SELECT guid,source_path,meta_sha256,source_sha256,source_evidence_kind,source_length,fact_meta_sha256,fact_source_sha256 FROM assets ORDER BY guid;";
            using var reader=assets.ExecuteReader();var i=0;while(reader.Read())
            {
                var identity=Identity(i++);Require(reader.GetString(0)==identity.Guid&&reader.GetString(1)==identity.SourcePath&&reader.GetString(2)==identity.MetaSha256&&
                    reader.GetString(3)==identity.SourceSha256&&reader.GetString(4)==identity.SourceEvidenceKind&&reader.GetInt64(5)==128&&reader.GetString(6)==identity.MetaSha256&&reader.GetString(7)==identity.SourceSha256,"inplace_independent_input");
                hash.AppendData(Encoding.UTF8.GetBytes(identity.Guid+identity.MetaSha256+identity.SourceSha256));
            }Require(i==count,"inplace_independent_asset_count");
        }
        using(var command=c.CreateCommand())
        {
            command.CommandText="""
                SELECT source_guid,target_guid,relation,target_state,source_path,provider,document_index,document_class_id,
                  document_anchor,document_stripped,field_path,source_line,source_column,target_file_id,serialized_type,
                  meta_first_type,meta_first_assembly,meta_first_name FROM reference_evidence ORDER BY source_guid,source_line;
                """;
            using var reader=command.ExecuteReader();long n=0;
            while(reader.Read())
            {
                var i=(int)(n/density);var p=(int)(n%density);
                Require(reader.GetString(0)==GuidFor(i+1)&&reader.GetString(1)==GuidFor(p%2==0?1:900000)&&reader.GetString(2)=="serialized_reference"&&
                    reader.GetString(3)==(p%2==0?"project_target":"missing_target")&&reader.GetString(4)==PathFor(i)&&reader.GetString(5)=="unity_yaml_v1"&&
                    reader.GetInt64(6)==0&&reader.GetInt64(7)==114&&reader.GetInt64(8)==11400000&&reader.GetInt64(9)==0&&reader.GetString(10)=="link_"+p&&
                    reader.GetInt64(11)==p+1&&reader.GetInt64(12)==1&&reader.GetInt64(13)==21&&reader.GetInt64(14)==2&&reader.IsDBNull(15)&&reader.IsDBNull(16)&&reader.IsDBNull(17),"inplace_independent_fact:"+n);
                for(var col=0;col<reader.FieldCount;col++){hash.AppendData(Encoding.UTF8.GetBytes(reader.IsDBNull(col)?"<null>":Convert.ToString(reader.GetValue(col),CultureInfo.InvariantCulture)!));hash.AppendData(new byte[]{0});}
                n++;
            }Require(n==(long)count*density,"inplace_independent_fact_count");
        }
        using(var attempts=c.CreateCommand())
        {
            attempts.CommandText="""
                SELECT source_guid,source_path,provider,registry_version,state,provisional_batch_count,
                  provisional_fact_count,provisional_serialized_fact_bytes,committed_fact_count,
                  failure_code,failure_message,elapsed_milliseconds,source_bytes_read,diagnostic_count
                FROM file_attempts ORDER BY source_guid;
                """;
            using var r=attempts.ExecuteReader();var i=0;while(r.Read())
            {
                long bytes=0;var batches=0;for(var p=0;p<density;p+=16)bytes+=Batch(i,p,Math.Min(16,density-p),batches++).SerializedByteCount;
                Require(r.GetString(0)==GuidFor(i+1)&&r.GetString(1)==PathFor(i)&&r.GetString(2)=="unity_yaml_v1"&&r.GetString(3)=="task164-v1"&&
                    r.GetString(4)=="completed"&&r.GetInt64(5)==batches&&r.GetInt64(6)==density&&r.GetInt64(7)==bytes&&r.GetInt64(8)==density&&
                    r.IsDBNull(9)&&r.IsDBNull(10)&&r.GetInt64(11)==0&&r.GetInt64(12)==128&&r.GetInt64(13)==0,"inplace_independent_attempt");i++;
            }Require(i==count,"inplace_independent_attempt_count");
        }
        using(var edges=c.CreateCommand())
        {
            edges.CommandText="SELECT source_guid,target_guid,relation FROM reference_edges ORDER BY source_guid,target_guid;";
            using var r=edges.ExecuteReader();var n=0;while(r.Read()){Require(r.GetString(0)==GuidFor(n/2+1)&&r.GetString(1)==GuidFor(n%2==0?1:900000)&&r.GetString(2)=="serialized_reference","inplace_independent_edge");n++;}
            Require(n==(density==0?0:count*2),"inplace_independent_edge_count");
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }
}
#endif
