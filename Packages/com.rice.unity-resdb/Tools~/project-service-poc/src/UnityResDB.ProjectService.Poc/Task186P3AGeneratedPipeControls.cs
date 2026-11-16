#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

internal static class Task186P3AGeneratedPipeControls
{
    private static readonly JsonSerializerOptions Json=new(){WriteIndented=true};
    private static string Env(string name)=>Environment.GetEnvironmentVariable(name)??throw new InvalidDataException(name+"_missing");
    private sealed record Child(string Role,Process Process,long StartTicks,Stopwatch Watch,Task Output,Task Error);
    internal static int Run(ProjectServicePaths paths)=>RunAsync(paths).GetAwaiter().GetResult();
    private static async Task<int> RunAsync(ProjectServicePaths paths)
    {
        var root=Path.Combine(paths.RunRoot,"task186-p3a-generated-pipe");paths.AssertOwned(root);Directory.CreateDirectory(root);
        using(File.Open(Path.Combine(root,"invocation.marker"),FileMode.CreateNew,FileAccess.Write)){}
        var children=new List<Child>();var clock=Stopwatch.StartNew();long maximumMemory=0;
        void Save(string name,object value)=>File.WriteAllText(Path.Combine(root,name),JsonSerializer.Serialize(value,Json));
        async Task Drain(StreamReader reader,string name)
        {
            using var file=new FileStream(Path.Combine(root,name),FileMode.CreateNew,FileAccess.Write,FileShare.Read);var buffer=new char[2048];long bytes=0;int count;
            while((count=await reader.ReadAsync(buffer))>0){var data=System.Text.Encoding.UTF8.GetBytes(buffer,0,count);if(bytes+data.Length>4194304)throw new InvalidDataException("p3a_child_log_bound");await file.WriteAsync(data);bytes+=data.Length;}
        }
        Child Start(string role)
        {
            var info=new ProcessStartInfo(Env("RESDB_P3A_DOTNET")){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
            foreach(var arg in new[]{Env("RESDB_P3A_DRIVER"),role,Env("RESDB_P3A_PRODUCTION_DLL"),Env("RESDB_P3A_INPUTS"),root})info.ArgumentList.Add(arg);
            var p=Process.Start(info)??throw new InvalidDataException("p3a_start");var child=new Child(role,p,p.StartTime.ToUniversalTime().Ticks,Stopwatch.StartNew(),Drain(p.StandardOutput,role+".stdout.log"),Drain(p.StandardError,role+".stderr.log"));
            children.Add(child);Save(role+"-launch.json",new{role,pid=p.Id,start_ticks=child.StartTicks});return child;
        }
        void Check()
        {
            if(clock.ElapsedMilliseconds>300000)throw new InvalidDataException("p3a_shared_budget");long memory=Process.GetCurrentProcess().WorkingSet64;
            foreach(var child in children)
            {
                if(child.Output.IsFaulted)child.Output.GetAwaiter().GetResult();if(child.Error.IsFaulted)child.Error.GetAwaiter().GetResult();child.Process.Refresh();
                if(!child.Process.HasExited){if(child.Watch.ElapsedMilliseconds>240000)throw new InvalidDataException("p3a_child_time");memory+=child.Process.WorkingSet64;}
                else if(child.Process.ExitCode!=0)throw new InvalidDataException("p3a_child_failure:"+child.Role+":"+child.Process.ExitCode);
                else if(child.Role=="server"&&!File.Exists(Path.Combine(root,"server-closed.json")))throw new InvalidDataException("p3a_server_early_exit");
            }
            maximumMemory=Math.Max(maximumMemory,memory);if(memory>4294967296L)throw new InvalidDataException("p3a_total_memory");
        }
        async Task Until(Func<bool> condition){while(!condition()){Check();await Task.Delay(20);}Check();}
        try
        {
            var server=Start("server");await Until(()=>File.Exists(Path.Combine(root,"ready.json")));
            using(var ready=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"ready.json"))))
            {if(ready.RootElement.GetProperty("pid").GetInt32()!=server.Process.Id||ready.RootElement.GetProperty("start_ticks").GetInt64()!=server.StartTicks)throw new InvalidDataException("p3a_ready_owner");}
            var client1=Start("client1");await Until(()=>client1.Process.HasExited);await Task.WhenAll(client1.Output,client1.Error);
            var client2=Start("client2");await Until(()=>client2.Process.HasExited);await Task.WhenAll(client2.Output,client2.Error);
            await Until(()=>server.Process.HasExited);await Task.WhenAll(server.Output,server.Error);Check();
            foreach(var child in children){Save(child.Role+"-exit.json",new{role=child.Role,pid=child.Process.Id,start_ticks=child.StartTicks,exit_code=child.Process.ExitCode,elapsed_ms=child.Watch.ElapsedMilliseconds});}
            using var one=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"client1-receipt.json")));using var two=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"client2-receipt.json")));using var srv=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"server-receipt.json")));
            if(new[]{one,two,srv}.Any(d=>d.RootElement.GetProperty("status").GetString()!="PASS"))throw new InvalidDataException("p3a_receipts");
            Save("receipt.json",new{status="PASS",run_id=Path.GetFileName(paths.RunRoot),groups=Enumerable.Range(1,9).Select(i=>"P3A-0"+i).ToArray(),passed=9,owned_children=children.Count,provider_calls=0,real_sample_reads=0,
                maximum_sampled_working_set_bytes=maximumMemory,elapsed_ms=clock.ElapsedMilliseconds,
                source_snapshot_sha256=Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),harness_build_sha256=Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256")});return 0;
        }
        catch(Exception e){Save("STOP.json",new{status="STOPPED",error=e.ToString()});throw;}
        finally
        {
            foreach(var child in children)
            {
                if(!child.Process.HasExited){if(child.Process.StartTime.ToUniversalTime().Ticks!=child.StartTicks)throw new InvalidDataException("p3a_process_identity_changed");child.Process.Kill(false);if(!child.Process.WaitForExit(15000))throw new InvalidDataException("p3a_owned_close_unconfirmed");}
            }
            try{await Task.WhenAll(children.SelectMany(c=>new[]{c.Output,c.Error}));}
            catch(Exception logError){Save("log-STOP.json",new{error=logError.ToString()});}
            foreach(var child in children)
            {
                child.Process.Dispose();
            }
        }
    }
}
#endif
