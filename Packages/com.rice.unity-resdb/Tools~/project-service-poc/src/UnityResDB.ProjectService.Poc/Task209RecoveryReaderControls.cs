#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text.Json;
using J = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal;
using R = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationRecovery;

namespace Rice.UnityResDB.ProjectService;

internal static class Task209RecoveryReaderControls
{
    internal static int Run(ProjectServicePaths paths)
    {
        var root = paths.CreateCaseRoot("task209-recovery-reader"); var cases = new List<string>();
        void Need(bool value, string name) { if (!value) throw new InvalidDataException(name); cases.Add(name); }
        foreach (var afterCommit in new[] { false, true })
        foreach (var journalLock in new[] { false, true })
        {
            var name = (afterCommit ? "after" : "before") + (journalLock ? "-journal-lock" : "-producer-handle");
            var generated = Path.Combine(root, name); Directory.CreateDirectory(generated);
            var j = new J(generated, Guid.NewGuid().ToString("D"), new string('a',64), new string('b',64));
            using var process = Process.GetCurrentProcess();
            var session=Guid.NewGuid().ToString("D"); var launch=Guid.NewGuid().ToString("D");
            var ticks=process.StartTime.ToUniversalTime().Ticks;
            var ms=new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds();
            var p=j.StartProducer(session,process.Id,ms); var epoch=J.S(p,"producer_epoch");
            j.Heartbeat(epoch); j.Heartbeat(epoch); var r=new R(j); var id=r.Enqueue(epoch); var commits=0;
            j.Save(Path.Combine(generated,"service","external-v1","service-owner.json"),new Dictionary<string,object> {
                ["schema"]="project-service-owner-v1",["projectId"]=j.ProjectId,["instanceId"]=j.InstanceId,
                ["processId"]=(long)process.Id,["processStartUtcTicks"]=ticks,["launchId"]=launch,["leaseState"]="active"
            },false);
            if(afterCommit)
            {
                Need(r.ServiceStep(launch,process.Id,ticks,true,(_,_)=>false),name+"-grant");
                Need(r.EditorStep(session,process.Id,ms,old=>{commits++;return j.StartProducer(session,process.Id,ms);}),name+"-commit");
            }
            var blockedPath=Path.Combine(j.Root,journalLock?"queue.lock":"producer.json");
            using(var held=new FileStream(blockedPath,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
            {
                var timer=Stopwatch.StartNew();
                Need(r.ServiceStep(launch,process.Id,ticks,true,(_,_)=>throw new InvalidDataException("online_callback_not_allowed")),name+"-service-survives");
                Need(timer.Elapsed<TimeSpan.FromSeconds(2),name+"-bounded");
                var result=r.ObserveResult();
                Need(J.S(result,"outcome")=="failed" && J.S(result,"reason")=="new_producer_unavailable",name+"-terminal-failure");
                Need(!File.Exists(r.ClaimPath),name+"-claim-retired");
            }
            Need(!r.EditorStep(session,process.Id,ms,old=>{commits++;return j.StartProducer(session,process.Id,ms);}) && commits==(afterCommit?1:0),name+"-no-duplicate-commit");
            Need(!r.ServiceStep(launch,process.Id,ticks,true,(_,_)=>false),name+"-next-service-pass-idle");
            Need(!File.Exists(j.EpochPath(J.S(j.ReadProducer(),"queue_epoch"),"applied.json")),name+"-no-freshness");
        }
        File.WriteAllText(Path.Combine(root,"result.json"),JsonSerializer.Serialize(new{status="PASS",cases,evidence_class="DETERMINISTIC_REAL_HELD_WINDOWS_HANDLES_NOT_HISTORICAL_CAUSE",target_accesses=0,actual_backend_metadata="unavailable"},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine("TASK209_RECOVERY_READER_PASS "+cases.Count); return 0;
    }
}
#endif
