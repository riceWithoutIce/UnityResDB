using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RiceWithoutIce.UnityResDB.McpAutomation
{
    public sealed partial class AutomationEngine : IDisposable
    {
        private readonly IAutomationHost host;
        private static readonly object Gate = new object();
        private string qualification;
        private long qualificationAt;
        private const long QualificationLifetimeMilliseconds=120000;
        private const string StateRelative = "Library/ResDB/mcp-automation-v1/operations";
        private sealed class Target { internal string Root,Version,Domain; internal int Pid; internal long Start; }
        private sealed class AssetSpec { internal string Path,Guid,Hash,Meta; internal long FileId; }
        private sealed class CopySpec
        {
            internal string Id,Digest,Destination,Property,Generation,ProducerEpoch,QueueEpoch,Qualification;
            internal float Sample;
            internal long Head,Deadline;
            internal Target Target;
            internal AssetSpec Material,Animation,Texture;
            internal EventView Event;
            internal Dictionary<string,string> Producer = new Dictionary<string,string>();
            internal string ActiveHash,AppliedHash,HeadHash;
        }
        public AutomationEngine(IAutomationHost host) : this(host,null) { }
        public AutomationEngine(IAutomationHost host,IAutomationQueryHost queryHost)
        { this.host=host ?? throw new ArgumentNullException(nameof(host));this.queryHost=queryHost; }
        public JObject Handle(string requestJson)
        {
            try
            {
                host.RequireEditorContext();
                var request=Contract.Parse(requestJson);
                var action=Contract.Str(request,"action",32);
                Contract.Equal(Contract.Str(request,"schema",64),Contract.Schema,"schema");
                if (action=="qualify")
                {
                    Contract.Keys(request,"schema","action","target");
                    var target=ReadTarget(Contract.Obj(request,"target"),false);
                    var identity=Bind(target,false);
                    qualification=Guid.NewGuid().ToString("D");qualificationAt=host.MonotonicMilliseconds;
                    return Success(new JObject {["status"]="qualified_identity_only",["qualification_id"]=qualification,["qualification_lifetime_ms"]=QualificationLifetimeMilliseconds,["domain_id"]=identity.Domain,["process_id"]=identity.ProcessId,["process_start_unix_ms"]=identity.ProcessStart,["root"]=identity.Root,["unity_version"]=identity.Version});
                }
                if(action=="get_result")
                {
                    Contract.Keys(request,"schema","action","target","operation_id","request_sha256");
                    var target=ReadTarget(Contract.Obj(request,"target"),true);Bind(target,true);
                    var id=Contract.Str(request,"operation_id",64);Contract.Id(id);
                    var digest=Contract.Str(request,"request_sha256",64);Contract.Hex(digest,64);
                    // No directory/lock writes and no observation health check for historical reads.
                    return Existing(target.Root,id,digest);
                }
                if(action=="inspect_assets") return Inspect(request,requestJson);
                if(action=="query_submit") return SubmitQuery(request,requestJson);
                if(action=="query_result") return QueryResult(request);
                if(action!="copy_material_once") throw new InvalidDataException("action");
                var spec=ReadCopy(request,requestJson);
                lock(Gate) return Copy(spec);
            }
            catch(Exception e) { return Failure("rejected",e.GetType().Name+":"+e.Message); }
        }
        private static JObject Success(JObject data) { return new JObject {["success"]=true,["data"]=data}; }
        private static JObject Failure(string status,string error) { return new JObject {["success"]=false,["error"]=error,["data"]=new JObject {["status"]=status}}; }
        private Target ReadTarget(JObject obj,bool domain)
        {
            if(domain) Contract.Keys(obj,"root","unity_version","process_id","process_start_unix_ms","domain_id");
            else Contract.Keys(obj,"root","unity_version","process_id","process_start_unix_ms");
            long pid=Contract.Int(obj,"process_id");
            if(pid<=0 || pid>int.MaxValue || Contract.Int(obj,"process_start_unix_ms")<=0) throw new InvalidDataException("process");
            return new Target {Root=AutomationFiles.Root(Contract.Str(obj,"root")),Version=Contract.Str(obj,"unity_version",32),Pid=(int)pid,Start=Contract.Int(obj,"process_start_unix_ms"),Domain=domain?Contract.Str(obj,"domain_id",36):null};
        }
        private EditorIdentity Bind(Target target,bool domain)
        {
            host.RequireEditorContext();
            var actual=host.Identity();
            Contract.Equal(AutomationFiles.Root(actual.Root),target.Root,"target_root");
            Contract.Equal(actual.Version,target.Version,"target_version");
            Contract.Equal(actual.ProcessId,target.Pid,"target_process");
            Contract.Equal(actual.ProcessStart,target.Start,"target_process_start");
            if(domain) Contract.Equal(actual.Domain,target.Domain,"target_domain");
            return actual;
        }
        private static AssetSpec ReadAssetSpec(JObject value)
        {
            Contract.Keys(value,"path","guid","file_id","sha256","meta_sha256");
            var spec=new AssetSpec {Path=Contract.Str(value,"path"),Guid=Contract.Str(value,"guid",32),FileId=Contract.Int(value,"file_id"),Hash=Contract.Str(value,"sha256",64),Meta=Contract.Str(value,"meta_sha256",64)};
            Contract.Hex(spec.Guid,32);Contract.Hex(spec.Hash,64);Contract.Hex(spec.Meta,64);
            return spec;
        }
        private CopySpec ReadCopy(JObject request,string original)
        {
            Contract.Keys(request,"schema","action","target","operation_id","qualification_id","expected","assets","destination");
            var spec=new CopySpec {Target=ReadTarget(Contract.Obj(request,"target"),true),Id=Contract.Str(request,"operation_id",64),Digest=AutomationFiles.Hash(Encoding.UTF8.GetBytes(original)),Destination=Contract.Str(request,"destination")};
            Contract.Id(spec.Id);
            spec.Qualification=Contract.Str(request,"qualification_id",36);Contract.Uuid(spec.Qualification);
            var e=Contract.Obj(request,"expected");
            Contract.Keys(e,"project_id","instance_id","config_hash","producer_epoch","queue_epoch","editor_session_id","head_sequence","generation","active_sha256","applied_sha256","head_sha256","deadline_unix_ms");
            foreach(var key in new[]{"project_id","instance_id","config_hash","producer_epoch","queue_epoch","editor_session_id"}) spec.Producer[key]=Contract.Str(e,key,128);
            Contract.Uuid(spec.Producer["project_id"]);Contract.Hex(spec.Producer["instance_id"],64);Contract.Hex(spec.Producer["config_hash"],64);
            Contract.Uuid(spec.Producer["producer_epoch"]);Contract.Uuid(spec.Producer["queue_epoch"]);Contract.Uuid(spec.Producer["editor_session_id"]);
            spec.ProducerEpoch=spec.Producer["producer_epoch"];spec.QueueEpoch=spec.Producer["queue_epoch"];
            spec.Generation=Contract.Str(e,"generation",36);Contract.Uuid(spec.Generation);
            spec.Head=Contract.Int(e,"head_sequence");spec.Deadline=Contract.Int(e,"deadline_unix_ms");
            if(spec.Head<0) throw new InvalidDataException("head");
            spec.ActiveHash=Contract.Str(e,"active_sha256",64);spec.AppliedHash=Contract.Str(e,"applied_sha256",64);spec.HeadHash=Contract.Str(e,"head_sha256",64);
            Contract.Hex(spec.ActiveHash,64);Contract.Hex(spec.AppliedHash,64);Contract.Hex(spec.HeadHash,64);
            ReadAssets(request,spec);
            return spec;
        }
        private void ReadAssets(JObject request,CopySpec spec)
        {
            var a=Contract.Obj(request,"assets");Contract.Keys(a,"material","animation","texture","sample_property","sample_value","event");
            spec.Material=ReadAssetSpec(Contract.Obj(a,"material"));spec.Animation=ReadAssetSpec(Contract.Obj(a,"animation"));spec.Texture=ReadAssetSpec(Contract.Obj(a,"texture"));
            Contract.Equal(spec.Material.FileId,2100000L,"material_file_id");Contract.Equal(spec.Animation.FileId,7400000L,"animation_file_id");Contract.Equal(spec.Texture.FileId,2800000L,"texture_file_id");
            if(new[]{spec.Material.Guid,spec.Animation.Guid,spec.Texture.Guid}.Distinct().Count()!=3) throw new InvalidDataException("asset_guid_alias");
            spec.Property=Contract.Str(a,"sample_property",128);spec.Sample=Contract.Number(a,"sample_value");
            var ev=Contract.Obj(a,"event");Contract.Keys(ev,"time","function","string_parameter","float_parameter","int_parameter","message_options","reference_guid");
            // Empty string is a legitimate animation event string parameter.
            if(ev["string_parameter"].Type!=JTokenType.String || ((string)ev["string_parameter"]).Length>512) throw new InvalidDataException("event_string");
            spec.Event=new EventView {Time=Contract.Number(ev,"time"),Function=Contract.Str(ev,"function",128),StringParameter=(string)ev["string_parameter"],FloatParameter=Contract.Number(ev,"float_parameter"),IntParameter=checked((int)Contract.Int(ev,"int_parameter")),MessageOptions=checked((int)Contract.Int(ev,"message_options")),ReferenceGuid=Contract.Str(ev,"reference_guid",32)};
            Contract.Equal(spec.Event.ReferenceGuid,spec.Texture.Guid,"event_reference");
            var textureExtension=Path.GetExtension(spec.Texture.Path).ToLowerInvariant();
            if(!new[]{".png",".jpg",".jpeg",".tga",".psd",".tif",".tiff",".exr",".bmp"}.Contains(textureExtension)) throw new InvalidDataException("texture_extension");
            AutomationFiles.Asset(spec.Target.Root,spec.Material.Path,".mat");AutomationFiles.Asset(spec.Target.Root,spec.Animation.Path,".anim");AutomationFiles.Asset(spec.Target.Root,spec.Texture.Path,textureExtension);
            AutomationFiles.Asset(spec.Target.Root,spec.Destination,".mat");
            if(new[]{spec.Material.Path,spec.Animation.Path,spec.Texture.Path,spec.Destination}.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=4) throw new InvalidDataException("asset_path_alias");
        }
        private JObject Inspect(JObject request,string original)
        {
            Contract.Keys(request,"schema","action","target","assets","destination");
            var spec=new CopySpec {Target=ReadTarget(Contract.Obj(request,"target"),true),Destination=Contract.Str(request,"destination")};
            if(Bind(spec.Target,true).Busy) throw new InvalidDataException("editor_busy");
            ReadAssets(request,spec);CheckAssets(spec);Destination(spec);
            return Success(new JObject {["schema"]="resdb-automation-assets-v1",["status"]="assets_match_destination_absent",["request_sha256"]=AutomationFiles.Hash(Encoding.UTF8.GetBytes(original)),["target"]=request["target"].DeepClone(),["assets"]=request["assets"].DeepClone(),["destination"]=spec.Destination,["destination_absent"]=true,["dirty"]=false});
        }
        private JObject Copy(CopySpec s)
        {
            Bind(s.Target,true);
            string root=AutomationFiles.Under(s.Target.Root,StateRelative);
            string operation=AutomationFiles.Under(s.Target.Root,StateRelative+"/"+s.Id);
            if(Directory.Exists(operation) || File.Exists(operation)) return Existing(s.Target.Root,s.Id,s.Digest);
            Check(s); // Reject obvious bad input before creating owned state.
            Directory.CreateDirectory(root);AutomationFiles.NoReparse(root);
            var lockPath=AutomationFiles.Under(s.Target.Root,StateRelative+"/gate.lock");
            using(var gate=new FileStream(lockPath,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
            {
                if(Directory.Exists(operation) || File.Exists(operation)) return Existing(s.Target.Root,s.Id,s.Digest);
                var all=Directory.EnumerateFileSystemEntries(root).Take(130).ToArray();
                if(all.Length>129 || all.Any(e=>File.Exists(e)&&Path.GetFileName(e)!="gate.lock")) return Failure("rejected","foreign_journal_entry");
                var entries=all.Where(Directory.Exists).ToArray();
                if(entries.Length>=128) return Failure("rejected","journal_capacity");
                foreach(var entry in entries)
                {
                    AutomationFiles.NoReparse(entry);
                    var priorId=Path.GetFileName(entry);Contract.Id(priorId);
                    if(!File.Exists(Path.Combine(entry,"reservation.json"))||!File.Exists(Path.Combine(entry,"result.json"))) return Failure("rejected","outstanding_owned_operation");
                    var prior=AutomationFiles.Record(Path.Combine(entry,"reservation.json"));
                    var priorResult=Existing(s.Target.Root,priorId,Contract.Str(prior,"request_sha256",64));
                    if((string)priorResult["data"]?["status"]!="completed" && (string)priorResult["data"]?["status"]!="rejected_not_executed") return Failure("rejected","outstanding_owned_operation");
                }
                Directory.CreateDirectory(operation);
                var reservation=new JObject {["schema"]="resdb-automation-reservation-v1",["operation_id"]=s.Id,["request_sha256"]=s.Digest,["target_root"]=s.Target.Root,["domain_id"]=s.Target.Domain,["process_id"]=s.Target.Pid,["process_start_unix_ms"]=s.Target.Start,["source"]=s.Material.Path,["destination"]=s.Destination,["status"]="reserved_intent_not_effect_proof",["created_unix_ms"]=host.UtcMilliseconds};
                try { AutomationFiles.DurableNew(Path.Combine(operation,"reservation.json"),reservation); }
                catch(Exception e) { return OwnedUnknown(s,operation,"reservation_write_failed:"+e.Message,false); }
                bool entered=false;
                try
                {
                    // Slow reservation flush must complete before the final complete guard pass.
                    Check(s);
                    var enteredAt=host.UtcMilliseconds;
                    Qualification(s);
                    if(enteredAt>s.Deadline) throw new InvalidDataException("deadline");
                    entered=true; // Memory only: no I/O/await/compiler work before the sole effect.
                    bool copied=host.CopyMaterial(s.Material.Path,s.Destination);
                    if(!copied) throw new InvalidDataException("copy_returned_false");
                    var added=host.ReadAsset(s.Destination,s.Property);
                    if(added==null || added.Kind!="Material" || added.Dirty || added.FileId!=2100000 || !added.HasSampleProperty || added.SampleValue!=s.Sample) throw new InvalidDataException("post_copy_semantics");
                    Contract.Hex(added.Guid,32);
                    if(new[]{s.Material.Guid,s.Animation.Guid,s.Texture.Guid}.Contains(added.Guid)) throw new InvalidDataException("post_copy_guid_alias");
                    string dest=AutomationFiles.Asset(s.Target.Root,s.Destination,".mat");
                    Contract.Equal(AutomationFiles.Hash(dest),AutomationFiles.Hash(AutomationFiles.Under(s.Target.Root,s.Material.Path)),"post_copy_bytes");
                    var result=Owned(s,"completed",null,true);
                    result["effect_entered_unix_ms"]=enteredAt;result["resource_guid"]=added.Guid;result["file_id"]=added.FileId;
                    result["source_sha256"]=AutomationFiles.Hash(dest);result["meta_sha256"]=AutomationFiles.Hash(dest+".meta");
                    AutomationFiles.DurableNew(Path.Combine(operation,"result.json"),result);
                    return Success(result);
                }
                catch(Exception e)
                {
                    var result=Owned(s,entered?"outcome_unknown":"rejected_not_executed",e.GetType().Name+":"+e.Message,entered);
                    try { AutomationFiles.DurableNew(Path.Combine(operation,"result.json"),result); }
                    catch(Exception persistence) { return OwnedUnknown(s,operation,"terminal_write_failed:"+persistence.Message,entered); }
                    return new JObject {["success"]=false,["error"]=(string)result["error"],["data"]=result};
                }
            }
        }
        private JObject Owned(CopySpec s,string status,string error,bool entered)
        {
            return new JObject {["schema"]="resdb-automation-result-v1",["operation_id"]=s.Id,["request_sha256"]=s.Digest,["target_root"]=s.Target.Root,["domain_id"]=s.Target.Domain,["source"]=s.Material.Path,["destination"]=s.Destination,["status"]=status,["effect_entered_in_memory"]=entered,["error"]=error,["observed_unix_ms"]=host.UtcMilliseconds};
        }
        private JObject OwnedUnknown(CopySpec s,string operation,string error,bool entered)
        {
            var result=Owned(s,"outcome_unknown",error,entered);result["owned_record_directory"]=operation;
            return new JObject {["success"]=false,["error"]=error,["data"]=result};
        }
        private JObject Existing(string targetRoot,string id,string digest)
        {
            var dir=AutomationFiles.Under(targetRoot,StateRelative+"/"+id);
            if(!Directory.Exists(dir)) return Failure("not_found","owned_operation_not_found");
            try
            {
            if(Directory.EnumerateFileSystemEntries(dir).Take(3).Any(p=>Path.GetFileName(p)!="reservation.json"&&Path.GetFileName(p)!="result.json")) return Failure("outcome_unknown","foreign_operation_entry_no_replay");
            var reservationPath=Path.Combine(dir,"reservation.json");
            if(!File.Exists(reservationPath)) return Failure("outcome_unknown","owned_directory_missing_reservation_no_replay");
            var reservation=AutomationFiles.Record(reservationPath);
            Contract.Keys(reservation,"schema","operation_id","request_sha256","target_root","domain_id","process_id","process_start_unix_ms","source","destination","status","created_unix_ms");
            Contract.Equal(Contract.Str(reservation,"schema",64),"resdb-automation-reservation-v1","foreign_reservation");
            Contract.Equal(Contract.Str(reservation,"operation_id",64),id,"record_id");
            Contract.Equal(Contract.Str(reservation,"target_root"),targetRoot,"record_target");
            Contract.Equal(Contract.Str(reservation,"status",64),"reserved_intent_not_effect_proof","record_status");
            Contract.Uuid(Contract.Str(reservation,"domain_id",36));
            if(Contract.Int(reservation,"process_id")<=0||Contract.Int(reservation,"process_start_unix_ms")<=0) throw new InvalidDataException("record_process");
            Nonnegative(reservation,"created_unix_ms");
            AutomationFiles.AssetText(Contract.Str(reservation,"source"),".mat");AutomationFiles.AssetText(Contract.Str(reservation,"destination"),".mat");
            Contract.Hex(Contract.Str(reservation,"request_sha256",64),64);
            if(Contract.Str(reservation,"request_sha256",64)!=digest) return Failure("rejected","operation_id_conflict");
            var path=Path.Combine(dir,"result.json");
            if(!File.Exists(path)) return new JObject {["success"]=false,["error"]="reserved_outcome_unknown_no_replay",["data"]=new JObject {["status"]="outcome_unknown",["reservation"]=reservation}};
            var result=AutomationFiles.Record(path);
            var status=Contract.Str(result,"status",32);
            var resultFields=new[]{"schema","operation_id","request_sha256","target_root","domain_id","source","destination","status","effect_entered_in_memory","error","observed_unix_ms"};
            Contract.Keys(result,status=="completed"?resultFields.Concat(new[]{"effect_entered_unix_ms","resource_guid","file_id","source_sha256","meta_sha256"}).ToArray():resultFields);
            Contract.Equal(Contract.Str(result,"schema",64),"resdb-automation-result-v1","foreign_result");
            Contract.Equal(Contract.Str(result,"operation_id",64),id,"result_id");
            Contract.Equal(Contract.Str(result,"target_root"),targetRoot,"result_target");
            Contract.Equal(Contract.Str(result,"request_sha256",64),digest,"result_digest");
            if(!new[]{"completed","rejected_not_executed","outcome_unknown"}.Contains(status)) return Failure("outcome_unknown","foreign_result_status_no_replay");
            Contract.Equal(Contract.Str(result,"domain_id",36),Contract.Str(reservation,"domain_id",36),"result_domain");
            if(result["effect_entered_in_memory"]?.Type!=JTokenType.Boolean || (status=="completed"&&!(bool)result["effect_entered_in_memory"]) || (status=="rejected_not_executed"&&(bool)result["effect_entered_in_memory"])) throw new InvalidDataException("result_effect_status");
            if(result["error"]?.Type!=JTokenType.Null && result["error"]?.Type!=JTokenType.String) throw new InvalidDataException("result_error");
            Nonnegative(result,"observed_unix_ms");
            if(status=="completed")
            {
                Nonnegative(result,"effect_entered_unix_ms");Contract.Hex(Contract.Str(result,"resource_guid",32),32);Contract.Equal(Contract.Int(result,"file_id"),2100000L,"result_file_id");
                Contract.Hex(Contract.Str(result,"source_sha256",64),64);Contract.Hex(Contract.Str(result,"meta_sha256",64),64);
            }
            Contract.Equal(Contract.Str(result,"source"),Contract.Str(reservation,"source"),"result_source");Contract.Equal(Contract.Str(result,"destination"),Contract.Str(reservation,"destination"),"result_destination");
            return new JObject {["success"]=(string)result["status"]=="completed",["data"]=result};
            }
            catch(Exception e) { return Failure("outcome_unknown","owned_record_unreadable_no_replay:"+e.GetType().Name+":"+e.Message); }
        }
        private void Check(CopySpec s)
        {
            Qualification(s);
            if(Bind(s.Target,true).Busy) throw new InvalidDataException("editor_busy");
            if(host.UtcMilliseconds>s.Deadline) throw new InvalidDataException("deadline");
            CheckAssets(s);
            Destination(s);
            var root=s.Target.Root;
            var obs="Library/ResDB/control/formal-base-observation-v1/";
            var producer=ReadProducer(s,AutomationFiles.Under(root,obs+"producer.json"));
            string epoch=obs+"epochs/"+s.QueueEpoch+"/";
            var appliedPath=AutomationFiles.Under(root,epoch+"applied.json");var headPath=AutomationFiles.Under(root,epoch+"head.json");
            var activePath=AutomationFiles.Under(root,"Library/ResDB/service/external-v1/runtime/worker/index/active-generation.json");
            var appliedBytes=AutomationFiles.Bytes(appliedPath,32768);var activeBytes=AutomationFiles.Bytes(activePath,32768);
            Contract.Equal(AutomationFiles.Hash(appliedBytes),s.AppliedHash,"applied_hash");Contract.Equal(AutomationFiles.Hash(activeBytes),s.ActiveHash,"active_hash");
            Contract.Equal(AutomationFiles.Hash(headPath,32768),s.HeadHash,"head_hash");
            var applied=Contract.Parse(Encoding.UTF8.GetString(appliedBytes));var active=Contract.Parse(Encoding.UTF8.GetString(activeBytes));
            var head=AutomationFiles.Record(headPath);
            Bound(s,head,"resdb-formal-base-head-v1","high_watermark","chain_sha256","continuity_revision");
            Bound(s,applied,"resdb-formal-base-applied-v1","job_id","prepared_sha256","parent_generation","successor_generation","high_watermark","chain_sha256","active_sha256","manifest_sha256","database_sha256");
            Contract.Equal(Nonnegative(head,"high_watermark"),s.Head,"head_watermark");
            if(s.Head>100000) throw new InvalidDataException("head_bound");
            Contract.Equal(Nonnegative(head,"continuity_revision"),Nonnegative(producer,"continuity_revision"),"head_revision");
            var chain=Contract.Str(head,"chain_sha256",64);Contract.Hex(chain,64);
            Contract.Equal(Contract.Str(applied,"chain_sha256",64),chain,"applied_chain");
            if(s.Head==0 && chain!=new string('0',64)) throw new InvalidDataException("zero_head_chain");
            Contract.Equal(Contract.Str(applied,"active_sha256",64),s.ActiveHash,"applied_active_digest");
            Contract.Equal(Contract.Str(applied,"database_sha256",64),Contract.Str(active,"database_sha256",64),"applied_database_digest");
            Contract.Equal(Contract.Str(active,"generation",36),s.Generation,"active_generation");
            Contract.Equal(Contract.Str(applied,"successor_generation",36),s.Generation,"applied_generation");Contract.Equal(Contract.Int(applied,"high_watermark"),s.Head,"applied_watermark");
            var gap=AutomationFiles.Under(root,"Library/ResDB/service/external-v1/formal-observation-gap-"+s.ProducerEpoch+".json");
            if(File.Exists(gap)||Directory.Exists(gap)) throw new InvalidDataException("current_gap");
            var windowPath=AutomationFiles.Under(root,epoch+"mutation-window.json");
            CheckWindowPath(s,windowPath,producer);
            foreach(var path in new[]{"Library/ResDB/control/external-v1/requests","Library/ResDB/control/external-v1/claims"})
            {
                var full=AutomationFiles.Under(root,path);
                if(!Directory.Exists(full)||Directory.EnumerateFileSystemEntries(full).Take(1).Any()) throw new InvalidDataException("pending_control");
            }
            // Decisive fence bytes are re-read after all potentially slower asset/file checks.
            var producer2=ReadProducer(s,AutomationFiles.Under(root,obs+"producer.json"));
            Contract.Equal(Nonnegative(producer2,"continuity_revision"),Nonnegative(producer,"continuity_revision"),"producer_revision_changed");
            var sequence=Nonnegative(producer,"heartbeat_sequence");var sequence2=Nonnegative(producer2,"heartbeat_sequence");
            if(sequence2<sequence || (sequence2==sequence && producer2.ToString(Formatting.None)!=producer.ToString(Formatting.None))) throw new InvalidDataException("producer_heartbeat_regressed_or_changed");
            Contract.Equal(AutomationFiles.Hash(activePath,32768),s.ActiveHash,"active_changed");Contract.Equal(AutomationFiles.Hash(appliedPath,32768),s.AppliedHash,"applied_changed");Contract.Equal(AutomationFiles.Hash(headPath,32768),s.HeadHash,"head_changed");
            if(File.Exists(gap)||Directory.Exists(gap)||host.UtcMilliseconds>s.Deadline) throw new InvalidDataException("final_gap_or_deadline");
            foreach(var asset in new[]{s.Material,s.Animation,s.Texture})
            {
                var view=host.ReadAsset(asset.Path,asset==s.Material?s.Property:null);
                if(view==null||view.Dirty||view.Guid!=asset.Guid||view.FileId!=asset.FileId) throw new InvalidDataException("final_asset_dirty_or_identity");
            }
            CheckWindowPath(s,windowPath,producer2);
            Destination(s);
        }
        private void Qualification(CopySpec s)
        {
            var age=host.MonotonicMilliseconds-qualificationAt;
            if(qualification==null||qualification!=s.Qualification||age<0||age>QualificationLifetimeMilliseconds) throw new InvalidDataException("qualification_expired_or_unknown");
        }
        private static long Nonnegative(JObject record,string key)
        {
            var value=Contract.Int(record,key);
            if(value<0 || value>9007199254740991L) throw new InvalidDataException("safe_integer_"+key);
            return value;
        }
        private static void Bound(CopySpec s,JObject record,string schema,params string[] fields)
        {
            Contract.Keys(record,new[]{"schema","project_id","instance_id","config_hash","producer_epoch","queue_epoch","editor_session_id"}.Concat(fields).ToArray());
            Contract.Equal(Contract.Str(record,"schema",64),schema,"control_schema");
            foreach(var pair in s.Producer) Contract.Equal(Contract.Str(record,pair.Key,128),pair.Value,"control_"+pair.Key);
        }
        private static DateTimeOffset Time(JObject record,string key)
        {
            DateTimeOffset value;
            if(!DateTimeOffset.TryParseExact(Contract.Str(record,key,64),"O",CultureInfo.InvariantCulture,DateTimeStyles.None,out value)) throw new InvalidDataException("time_"+key);
            return value;
        }
        private static JObject ReadProducer(CopySpec s,string path)
        {
            var p=AutomationFiles.Record(path);
            Bound(s,p,"resdb-formal-base-producer-v1","editor_process_id","editor_process_start_unix_ms","heartbeat_sequence","state","updated_utc","head_sequence","continuity_revision");
            Contract.Equal(Contract.Int(p,"editor_process_id"),(long)s.Target.Pid,"producer_pid");
            Contract.Equal(Contract.Int(p,"editor_process_start_unix_ms"),s.Target.Start,"producer_start");
            Contract.Equal(Contract.Str(p,"state",32),"observing","producer_state");
            Contract.Equal(Nonnegative(p,"head_sequence"),s.Head,"producer_head");
            Nonnegative(p,"heartbeat_sequence");Nonnegative(p,"continuity_revision");Time(p,"updated_utc");
            return p;
        }
        private static void Window(CopySpec s,JObject w,JObject p)
        {
            Bound(s,w,"resdb-formal-mutation-window-v2","token","owner","resource_guid","logical_path","resource_type","opened_utc","expires_utc","state","consumed_utc","opened_monotonic","expires_monotonic","clock_frequency","editor_process_id","editor_process_start_unix_ms","opened_heartbeat_sequence","opened_head_sequence","observation_sequence","ended_monotonic","reason");
            Contract.Uuid(Contract.Str(w,"token",36));Contract.Hex(Contract.Str(w,"resource_guid",32),32);
            Contract.Equal(Contract.Str(w,"owner",32),"editor-ai","window_owner");
            Contract.Equal(Contract.Str(w,"state",32),"consumed","mutation_window");
            var kind=Contract.Str(w,"resource_type",32);
            if(kind!="Material"&&kind!="Animation") throw new InvalidDataException("window_type");
            AutomationFiles.Asset(s.Target.Root,Contract.Str(w,"logical_path"),kind=="Material"?".mat":".anim");
            long opened=Nonnegative(w,"opened_monotonic"),expires=Nonnegative(w,"expires_monotonic"),ended=Nonnegative(w,"ended_monotonic"),frequency=Nonnegative(w,"clock_frequency");
            if(frequency!=Stopwatch.Frequency||opened==0||expires<=opened||(expires-opened)/(double)frequency>30||ended<opened||ended>=expires) throw new InvalidDataException("window_clock");
            var openedUtc=Time(w,"opened_utc");var expiresUtc=Time(w,"expires_utc");Time(w,"consumed_utc");
            if(expiresUtc<=openedUtc||(expiresUtc-openedUtc).TotalSeconds>30) throw new InvalidDataException("window_time");
            Contract.Equal(Contract.Int(w,"editor_process_id"),(long)s.Target.Pid,"window_pid");Contract.Equal(Contract.Int(w,"editor_process_start_unix_ms"),s.Target.Start,"window_start");
            if(Nonnegative(w,"opened_heartbeat_sequence")>Nonnegative(p,"heartbeat_sequence")||Nonnegative(w,"opened_head_sequence")>s.Head||Nonnegative(w,"observation_sequence")!=Nonnegative(w,"opened_head_sequence")+1||Contract.Str(w,"reason",64)!="target_callback_committed") throw new InvalidDataException("window_consumption");
        }
        private static void CheckWindowPath(CopySpec s,string path,JObject producer)
        {
            AutomationFiles.NoReparse(path);
            if(Directory.Exists(path)) throw new InvalidDataException("mutation_window_path_occupied");
            if(File.Exists(path)) Window(s,AutomationFiles.Record(path),producer);
        }
        private AssetView CheckAsset(string root,AssetSpec s,string kind,string property,float sample)
        {
            var file=AutomationFiles.Under(root,s.Path);
            Contract.Equal(AutomationFiles.Hash(file),s.Hash,"source_hash");Contract.Equal(AutomationFiles.Hash(file+".meta",32768),s.Meta,"meta_hash");
            var asset=host.ReadAsset(s.Path,property);
            if(asset==null||asset.Kind!=kind||asset.Dirty||asset.Guid!=s.Guid||asset.FileId!=s.FileId) throw new InvalidDataException("asset_identity_or_dirty");
            if(property!=null&&(!asset.HasSampleProperty||asset.SampleValue!=sample)) throw new InvalidDataException("material_property");
            return asset;
        }
        private void CheckAssets(CopySpec s)
        {
            CheckAsset(s.Target.Root,s.Material,"Material",s.Property,s.Sample);
            CheckAsset(s.Target.Root,s.Texture,"Texture",null,0);
            var animation=CheckAsset(s.Target.Root,s.Animation,"Animation",null,0);
            if(animation.Events==null||animation.Events.Length!=1) throw new InvalidDataException("event_count");
            var a=animation.Events[0];var b=s.Event;
            if(a.Time!=b.Time||a.Function!=b.Function||a.StringParameter!=b.StringParameter||a.FloatParameter!=b.FloatParameter||a.IntParameter!=b.IntParameter||a.MessageOptions!=b.MessageOptions||a.ReferenceGuid!=b.ReferenceGuid) throw new InvalidDataException("event_drift");
        }
        private void Destination(CopySpec s)
        {
            var path=AutomationFiles.Asset(s.Target.Root,s.Destination,".mat");
            if(!Directory.Exists(Path.GetDirectoryName(path))) throw new InvalidDataException("destination_parent_missing");
            if(File.Exists(path)||Directory.Exists(path)||File.Exists(path+".meta")||Directory.Exists(path+".meta")||host.CatalogContains(s.Destination)) throw new InvalidDataException("destination_exists");
        }
    }
}
