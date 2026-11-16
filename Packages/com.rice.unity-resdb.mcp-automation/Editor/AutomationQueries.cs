using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RiceWithoutIce.UnityResDB.McpAutomation
{
    // Explicit core boundary: production uses the fixed, qualified reflection seam.
    // Offline controls substitute this edge, never the parser/ownership state machine.
    public interface IAutomationQueryHost
    {
        QueryBinding ReadBinding(string root,string actualUnityVersion);
        Task<string> Start(string root,QueryBinding binding,QueryArguments arguments,CancellationToken token);
    }
    public sealed class QueryBinding
    {
        public string Root,UnityVersion,ProjectId,InstanceId,ConfigHash,RecordSha256;
        internal object NativeConfiguration;
    }
    public sealed class QueryArguments
    {
        public string Operation,Guid,Query,ResourceType,Cursor,ExpectedGeneration;
        public int Limit;
        public bool RequireFresh;
    }
    public sealed partial class AutomationEngine
    {
        private readonly IAutomationQueryHost queryHost;
        private readonly object queryGate=new object();
        private readonly Dictionary<string,QuerySlot> queries=new Dictionary<string,QuerySlot>();
        private bool queriesClosed;
        private const int MaximumQuerySlots=8;
        private const int MaximumResponseBytes=8*1024*1024;
        private sealed class QuerySlot
        {
            internal string Id,Digest,Status="submitting",Wire,ReturnedGeneration,ErrorType,ErrorMessage,CancelError;
            internal Target Target;
            internal QueryBinding Binding;
            internal QueryArguments Arguments;
            internal Task<string> Task;
            internal Task Observer;
            internal bool GenerationObserved;
            internal CancellationTokenSource Cancellation=new CancellationTokenSource();
            internal int CancellationDisposed;
        }
        private static string Optional(JObject obj,string key,int maximum)
        {
            if(obj[key]?.Type==JTokenType.Null)return null;
            return Contract.Str(obj,key,maximum);
        }
        private static QueryBinding ReadExpectedBinding(JObject value)
        {
            Contract.Keys(value,"project_id","instance_id","config_hash","record_sha256");
            var b=new QueryBinding {ProjectId=Contract.Str(value,"project_id",36),InstanceId=Contract.Str(value,"instance_id",64),ConfigHash=Contract.Str(value,"config_hash",64),RecordSha256=Contract.Str(value,"record_sha256",64)};
            Contract.Uuid(b.ProjectId);Contract.Hex(b.InstanceId,64);Contract.Hex(b.ConfigHash,64);Contract.Hex(b.RecordSha256,64);
            return b;
        }
        private QueryBinding Binding(Target target,QueryBinding expected)
        {
            if(queryHost==null)throw new InvalidOperationException("query_seam_unavailable");
            Bind(target,true);
            var actual=queryHost.ReadBinding(target.Root,target.Version);
            if(actual==null)throw new InvalidDataException("configuration_missing");
            Contract.Equal(actual.Root,target.Root,"binding_root");Contract.Equal(actual.UnityVersion,target.Version,"binding_unity");
            Contract.Equal(actual.ProjectId,expected.ProjectId,"binding_project");Contract.Equal(actual.InstanceId,expected.InstanceId,"binding_instance");
            Contract.Equal(actual.ConfigHash,expected.ConfigHash,"binding_config");Contract.Equal(actual.RecordSha256,expected.RecordSha256,"binding_record_changed");
            return actual;
        }
        private static QueryArguments ReadQuery(JObject value)
        {
            Contract.Keys(value,"operation","guid","query","resource_type","limit","cursor","require_fresh","expected_generation");
            if(value["require_fresh"]?.Type!=JTokenType.Boolean)throw new InvalidDataException("query_require_fresh");
            var q=new QueryArguments {Operation=Contract.Str(value,"operation",32),Guid=Optional(value,"guid",32),Query=Optional(value,"query",512),ResourceType=Optional(value,"resource_type",32),Cursor=Optional(value,"cursor",4096),RequireFresh=(bool)value["require_fresh"],ExpectedGeneration=Optional(value,"expected_generation",36)};
            if(q.ExpectedGeneration!=null)Contract.Uuid(q.ExpectedGeneration);
            if(q.Operation=="status"||q.Operation=="get_base")
            {
                if(value["limit"].Type!=JTokenType.Null||q.Query!=null||q.ResourceType!=null||q.Cursor!=null||(q.Operation=="status"?q.Guid!=null:q.Guid==null))throw new InvalidDataException("query_arguments");
                if(q.Guid!=null)Contract.Hex(q.Guid,32);
                return q;
            }
            q.Limit=checked((int)Contract.Int(value,"limit"));
            if(q.Limit<1||q.Limit>200||q.Cursor!=null&&q.Cursor.Any(c=>!(c>='a'&&c<='z')&&!(c>='A'&&c<='Z')&&!(c>='0'&&c<='9')&&c!='-'&&c!='_'))throw new InvalidDataException("query_page_arguments");
            if(q.Operation=="search_base")
            {
                if(string.IsNullOrWhiteSpace(q.Query)||q.Guid!=null||q.ResourceType!=null&&q.ResourceType!="Material"&&q.ResourceType!="Animation")throw new InvalidDataException("query_search_arguments");
                for(int i=0;i<q.Query.Length;i++)if(char.IsSurrogate(q.Query[i])&&(!char.IsHighSurrogate(q.Query[i])||++i>=q.Query.Length||!char.IsLowSurrogate(q.Query[i])))throw new InvalidDataException("query_unicode");
            }
            else
            {
                if(q.Operation!="base_dependencies"&&q.Operation!="base_references"||q.Query!=null||q.ResourceType!=null||q.Guid==null)throw new InvalidDataException("query_operation_arguments");
                Contract.Hex(q.Guid,32);
            }
            return q;
        }
        private JObject SubmitQuery(JObject request,string original)
        {
            Contract.Keys(request,"schema","action","target","operation_id","binding","query");
            var target=ReadTarget(Contract.Obj(request,"target"),true);Bind(target,true);
            var id=Contract.Str(request,"operation_id",64);Contract.Id(id);
            var expected=ReadExpectedBinding(Contract.Obj(request,"binding"));
            var arguments=ReadQuery(Contract.Obj(request,"query"));
            var digest=AutomationFiles.Hash(Encoding.UTF8.GetBytes(original));
            lock(queryGate)
            {
                if(queriesClosed)throw new InvalidOperationException("query_domain_closed");
                QuerySlot existing;
                if(queries.TryGetValue(id,out existing))
                {
                    if(existing.Digest!=digest)throw new InvalidDataException("query_operation_id_conflict");
                    Binding(target,existing.Binding);
                    return QueryView(existing);
                }
                if(queries.Count>=MaximumQuerySlots)throw new InvalidOperationException("query_capacity");
                if(queries.Values.Any(s=>s.Status=="pending"||s.Status=="submitting"))throw new InvalidOperationException("query_already_pending");
                var binding=Binding(target,expected);
                var slot=new QuerySlot {Id=id,Digest=digest,Target=target,Binding=binding,Arguments=arguments};
                queries.Add(id,slot); // Reserve ownership before calling the only core Start edge.
                try
                {
                    slot.Task=queryHost.Start(target.Root,binding,arguments,slot.Cancellation.Token);
                    if(slot.Task==null)throw new InvalidOperationException("query_runner_returned_null_task");
                    slot.Status="pending";
                    slot.Observer=Task.Run(()=>ObserveQuery(slot));
                }
                catch(Exception e)
                {
                    slot.Status="faulted";slot.ErrorType=e.GetType().FullName;slot.ErrorMessage=e.Message;DisposeCancellation(slot);
                }
                return QueryView(slot);
            }
        }
        private JObject QueryResult(JObject request)
        {
            Contract.Keys(request,"schema","action","target","operation_id","request_sha256","binding");
            var target=ReadTarget(Contract.Obj(request,"target"),true);Bind(target,true);
            var id=Contract.Str(request,"operation_id",64);Contract.Id(id);
            var digest=Contract.Str(request,"request_sha256",64);Contract.Hex(digest,64);
            var expected=ReadExpectedBinding(Contract.Obj(request,"binding"));
            lock(queryGate)
            {
                if(queriesClosed)throw new InvalidOperationException("query_domain_closed");
                QuerySlot slot;
                if(!queries.TryGetValue(id,out slot))return Failure("not_found","query_not_owned_in_this_domain");
                if(slot.Digest!=digest)throw new InvalidDataException("query_operation_id_conflict");
                Contract.Equal(target.Root,slot.Target.Root,"query_target_root");Contract.Equal(target.Domain,slot.Target.Domain,"query_target_domain");
                Binding(target,expected);
                Contract.Equal(expected.ProjectId,slot.Binding.ProjectId,"query_project_changed");Contract.Equal(expected.InstanceId,slot.Binding.InstanceId,"query_instance_changed");Contract.Equal(expected.ConfigHash,slot.Binding.ConfigHash,"query_config_changed");Contract.Equal(expected.RecordSha256,slot.Binding.RecordSha256,"query_record_changed");
                return QueryView(slot);
            }
        }
        private async Task ObserveQuery(QuerySlot slot)
        {
            string wire=null,generation=null,errorType=null,errorMessage=null;bool generationObserved=false;
            try
            {
                wire=await slot.Task.ConfigureAwait(false);
                if(wire==null||wire.Length<2||wire.Length>MaximumResponseBytes||new UTF8Encoding(false,true).GetByteCount(wire)>MaximumResponseBytes)
                {wire=null;throw new InvalidDataException("query_response_size_or_null");}
                // Core validates the complete protocol. This extracts only the local generation relationship.
                using(var reader=new JsonTextReader(new StringReader(wire)) {MaxDepth=128,DateParseHandling=DateParseHandling.None})
                {
                    var response=JObject.Load(reader,new JsonLoadSettings {DuplicatePropertyNameHandling=DuplicatePropertyNameHandling.Error});
                    var data=response["result"]?["data"] as JObject;
                    if(data==null||data["generation"]==null||(data["generation"].Type!=JTokenType.String&&data["generation"].Type!=JTokenType.Null))throw new InvalidDataException("query_response_generation_missing");
                    generation=(string)data["generation"];
                    generationObserved=true;
                    if(generation!=null)Contract.Uuid(generation);
                    if(reader.Read())throw new InvalidDataException("query_response_trailing");
                }
                if(slot.Arguments.ExpectedGeneration!=null&&generation!=slot.Arguments.ExpectedGeneration)throw new InvalidDataException("generation_changed: The selected generation changed.");
            }
            catch(Exception e){errorType=e.GetType().FullName;errorMessage=e.Message;}
            finally
            {
                lock(queryGate)
                {
                    slot.Wire=wire;slot.ReturnedGeneration=generation;slot.GenerationObserved=generationObserved;slot.ErrorType=errorType;slot.ErrorMessage=errorMessage;
                    slot.Status=errorType==null?"completed":slot.Task.IsCanceled?"cancelled":"faulted";
                    DisposeCancellation(slot);
                }
            }
        }
        private static void DisposeCancellation(QuerySlot slot)
        {
            if(Interlocked.Exchange(ref slot.CancellationDisposed,1)==0)slot.Cancellation.Dispose();
        }
        private JObject QueryView(QuerySlot s)
        {
            var data=new JObject {["schema"]="resdb-automation-query-state-v1",["operation_id"]=s.Id,["request_sha256"]=s.Digest,["status"]=s.Status,["domain_id"]=s.Target.Domain,["project_id"]=s.Binding.ProjectId,["instance_id"]=s.Binding.InstanceId,["config_hash"]=s.Binding.ConfigHash,["record_sha256"]=s.Binding.RecordSha256,["operation"]=s.Arguments.Operation,["expected_generation"]=s.Arguments.ExpectedGeneration,["returned_generation"]=s.ReturnedGeneration,["generation_matches_expected"]=s.Arguments.ExpectedGeneration==null||!s.GenerationObserved?JValue.CreateNull():new JValue(s.ReturnedGeneration==s.Arguments.ExpectedGeneration),["wire_response"]=s.Wire==null?JValue.CreateNull():new JValue(s.Wire),["error_type"]=s.ErrorType,["error_message"]=s.ErrorMessage,["cancellation_error"]=s.CancelError};
            return new JObject {["success"]=s.Status=="completed"||s.Status=="pending"||s.Status=="submitting",["data"]=data};
        }
        public void Dispose()
        {
            lock(queryGate)
            {
                if(queriesClosed)return;
                queriesClosed=true;
                foreach(var slot in queries.Values)
                {
                    if(slot.CancellationDisposed!=0)continue;
                    try{slot.Cancellation.Cancel();}catch(Exception e){slot.CancelError=e.GetType().FullName+":"+e.Message;}
                    finally{DisposeCancellation(slot);}
                }
            }
        }
    }
}
