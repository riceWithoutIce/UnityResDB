using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class FormalBaseQueryCodec
{
    internal const string Schema="resdb-query-ipc-response-v2";
    internal const string PageSchema="resdb-query-ipc-response-v3";
    internal const string ObservedSchema="resdb-query-ipc-response-v4";
    private static long encodeCalls,decodeCalls;
    internal static long EncodeCalls=>Interlocked.Read(ref encodeCalls);
    internal static long DecodeCalls=>Interlocked.Read(ref decodeCalls);
    private static readonly JsonSerializerOptions Json=new(){PropertyNamingPolicy=JsonNamingPolicy.SnakeCaseLower,
        UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,RespectRequiredConstructorParameters=true,
        RespectNullableAnnotations=true,MaxDepth=16};
    private static readonly ConcurrentDictionary<Type,PropertyInfo[]> Properties=new();
    private static PropertyInfo[] Members(Type t)=>Properties.GetOrAdd(t,type=>type.GetProperties(BindingFlags.Instance|BindingFlags.Public)
        .OrderBy(p=>JsonNamingPolicy.SnakeCaseLower.ConvertName(p.Name),StringComparer.Ordinal).ToArray());
    internal static readonly IReadOnlyDictionary<string,string> Messages=new Dictionary<string,string>(StringComparer.Ordinal){
        ["query_unavailable"]="No valid published Base is available.",["resource_not_in_scope"]="The resource is outside the published scope.",
        ["resource_identity_mismatch"]="The resource identity does not match the selected generation.",["freshness_required"]="Base freshness is not observed.",
        ["query_result_too_large"]="The complete Base response exceeds the query budget.",["query_budget_exceeded"]="The Base query time budget was exceeded.",
        ["invalid_arguments"]="The Base query arguments are invalid.",
        ["server_busy"]="The Base query queue is full.",["queue_timeout"]="The Base query queue wait budget was exceeded.",
        ["operation_retired"]="The query operation has been retired.",["invalid_cursor"]="The query cursor is invalid.",
        ["generation_changed"]="The published Base generation changed.",
        ["query_failed"]="The Base query could not be completed."};
    internal static FormalBaseQueryEnvelope Success(string requestId,IFormalBaseQueryPayload result)=>new(Schema,requestId,true,null,result);
    internal static FormalBaseQueryEnvelope Failure(string requestId,string code)=>new(Schema,requestId,false,new(code,Messages[code]),null);
    internal static FormalBaseQueryEnvelope SuccessPage(string requestId,FormalBaseWirePage result)=>new(PageSchema,requestId,true,null,result);
    internal static FormalBaseQueryEnvelope FailurePage(string requestId,string code)=>new(PageSchema,requestId,false,new(code,Messages[code]),null);
    internal static FormalBaseQueryEnvelope SuccessObserved(string requestId, FormalBaseWireObserved result)=>new(ObservedSchema,requestId,true,null,result);
    internal static FormalBaseQueryEnvelope FailureObserved(string requestId,string code)=>new(ObservedSchema,requestId,false,new(code,Messages[code]),null);
    internal static byte[] EncodePage(FormalBaseQueryEnvelope value,FormalBaseQueryBudget budget)=>Encode(value,budget);
    internal static byte[] Encode(FormalBaseQueryEnvelope value,FormalBaseQueryBudget budget)
    {
        Interlocked.Increment(ref encodeCalls);
        Validate(value,budget);var writer=new BoundedWriter(budget);writer.Value(value);budget.Check("before_delivery",writer.Length);
        budget.EncodedBytes=writer.Length;return writer.Finish();
    }
    internal static FormalBaseQueryEnvelope Decode(byte[] bytes,FormalBaseQueryBudget budget)
    {
        Interlocked.Increment(ref decodeCalls);
        budget.Check("decode",bytes.Length);if(bytes.Length>budget.ByteLimit)throw new FormalBaseQueryException("query_result_too_large");
        using var document=JsonDocument.Parse(bytes,new JsonDocumentOptions{MaxDepth=16});
        void Unique(JsonElement e)
        {
            budget.Check("decode_node");
            if(e.ValueKind==JsonValueKind.Object){var keys=new HashSet<string>(StringComparer.Ordinal);foreach(var p in e.EnumerateObject()){if(!keys.Add(p.Name))throw new InvalidDataException("base_wire_duplicate_member");Unique(p.Value);}}
            else if(e.ValueKind==JsonValueKind.Array)foreach(var child in e.EnumerateArray())Unique(child);
        }
        Unique(document.RootElement);var root=document.RootElement;
        if(root.ValueKind!=JsonValueKind.Object||root.EnumerateObject().Select(p=>p.Name).Order(StringComparer.Ordinal).SequenceEqual(new[]{"error","ok","request_id","result","schema"})!=true)
            throw new InvalidDataException("base_wire_envelope");
        var schema=root.GetProperty("schema").GetString();var request=root.GetProperty("request_id").GetString();var ok=root.GetProperty("ok").GetBoolean();
        FormalBaseQueryError? error=root.GetProperty("error").ValueKind==JsonValueKind.Null?null:root.GetProperty("error").Deserialize<FormalBaseQueryError>(Json);
        IFormalBaseQueryPayload? payload=null;var r=root.GetProperty("result");
        if(r.ValueKind!=JsonValueKind.Null)payload=Payload(r);
        static IFormalBaseQueryPayload Payload(JsonElement value)
        {
            if(value.GetProperty("schema").GetString()=="resdb-resource-base-observed-v1")
            {
                if(!value.EnumerateObject().Select(p=>p.Name).Order(StringComparer.Ordinal).SequenceEqual(new[]{"data","freshness","schema"}))
                    throw new InvalidDataException("base_wire_observed_fields");
                var data=value.GetProperty("data");
                if(data.GetProperty("schema").GetString()=="resdb-resource-base-observed-v1")throw new InvalidDataException("base_wire_observed_nested");
                return new FormalBaseWireObserved("resdb-resource-base-observed-v1",Payload(data),value.GetProperty("freshness").Deserialize<FormalBaseWireFreshness>(Json)!);
            }
            return value.GetProperty("schema").GetString() switch{
                "resdb-resource-base-query-v1"=>value.Deserialize<FormalBaseWireResource>(Json)!,
                "resdb-resource-base-status-v1"=>value.Deserialize<FormalBaseWireStatus>(Json)!,
                "resdb-resource-base-page-v1"=>value.Deserialize<FormalBaseWirePage>(Json)!,_=>throw new InvalidDataException("base_wire_payload_schema")};
        }
        var value=new FormalBaseQueryEnvelope(schema!,request!,ok,error,payload);Validate(value,budget);budget.Check("before_delivery",bytes.Length);return value;
    }
    private static void Validate(FormalBaseQueryEnvelope e,FormalBaseQueryBudget b)
    {
        b.Check("validate");
        if(e.Schema is not (Schema or PageSchema or ObservedSchema)||!Guid.TryParseExact(e.RequestId,"D",out var id)||id.Version!=4||id.ToString("D")!=e.RequestId||
            e.Ok&&(e.Result==null||e.Error!=null)||!e.Ok&&(e.Result!=null||e.Error==null))throw new InvalidDataException("base_wire_envelope");
        if(e.Error is {} error&&(!Messages.TryGetValue(error.Code,out var text)||text!=error.Message))throw new InvalidDataException("base_wire_error");
        if (e.Result is FormalBaseWireObserved && e.Schema != ObservedSchema ||
            e.Schema == ObservedSchema && e.Result != null && e.Result is not FormalBaseWireObserved ||
            e.Result is FormalBaseWirePage && e.Schema != PageSchema ||
            e.Result is FormalBaseWireStatus or FormalBaseWireResource && e.Schema != Schema ||
            e.Schema == Schema && e.Error?.Code is "invalid_cursor" or "generation_changed")
            throw new InvalidDataException("base_wire_payload_version");
        void Walk(object? o)
        {
            b.Check("validate_node");if(o==null||o is string||o is bool||o is int||o is long)return;
            if(o is IEnumerable list){foreach(var item in list)Walk(item);return;}
            foreach(var p in Members(o.GetType()))
            {
                var v=p.GetValue(o);
                if(v is string n&&p.Name is "ClassId" or "Anchor" or "SourceLine" or "SourceColumn" or "TargetFileId" or "Line" or "Column")
                    if(!long.TryParse(n,NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out var number)||number.ToString(CultureInfo.InvariantCulture)!=n)
                        throw new InvalidDataException("base_wire_int64");
                Walk(v);
            }
        }
        Walk(e.Result);
        if(e.Result is FormalBaseWireObserved observed)
        {
            if(observed.Schema!="resdb-resource-base-observed-v1" || observed.Data is FormalBaseWireObserved)
                throw new InvalidDataException("base_wire_observed");
            Validate(new(observed.Data is FormalBaseWirePage?PageSchema:Schema,e.RequestId,true,null,observed.Data),b);
            ValidateFreshness(observed);
        }
        if(e.Result is FormalBaseWireResource r)
        {
            FormalBaseValidation.RequireRunIdentity(r.ProjectId,r.InstanceId,r.ConfigHash,r.Identity.BuildEpoch);
            _=new FormalBaseIdentity(r.Identity.ResourceGuid,r.Identity.LogicalPath,r.Identity.SourceHash,r.Identity.BuildEpoch,r.Identity.StrategyVersion,r.Identity.BaseSchemaVersion,r.Identity.EnrichmentSchemaVersion,r.Identity.ResourceType).Validate();
            ImmutableGenerationPublisher.RequireBaseGeneration(r.Generation);
            if(r.Schema!="resdb-resource-base-query-v1"||r.Mode!="BaseOnly"||r.PublicationState!="published"||r.Status!="Complete"||r.Reason!="base_complete"||r.EnrichmentJobCreated)
                throw new InvalidDataException("base_wire_resource");
            if(r.Facts.Length+r.Diagnostics.Length+r.DeferredFields.Length>b.RowLimit)throw new FormalBaseQueryException("query_result_too_large");
            if(r.DescriptorIdentity!=(r.DeferredFields.Length==0?null:r.Identity))throw new InvalidDataException("base_wire_descriptor");
            foreach(var (guid,ordinal,index) in r.Facts.Select((f,i)=>(f.ResourceGuid,f.Ordinal,i)).Concat(r.Diagnostics.Select((f,i)=>(f.ResourceGuid,f.Ordinal,i))).Concat(r.DeferredFields.Select((f,i)=>(f.ResourceGuid,f.Ordinal,i))))
                if(guid!=r.Identity.ResourceGuid||ordinal!=index)throw new InvalidDataException("base_wire_scope_ordinal");
            foreach(var d in r.Diagnostics)if(d.SourceDocument.DocumentIndex==null||d.SourceDocument.ClassId==null||d.SourceDocument.Anchor==null||d.SourceDocument.Stripped==null)throw new InvalidDataException("base_wire_diagnostic_document");
            Coverage(r.Coverage);
        }
        if(e.Result is FormalBaseWireStatus s)
        {
            if(s.Schema!="resdb-resource-base-status-v1"||s.Mode!="BaseOnly"||s.WatermarkState!="not_observed"||!s.SupportedResourceTypes.SequenceEqual(new[]{"Material","Animation"})||
                s.Available&&(s.Generation==null||s.Coverage==null||s.Reason!="base_available"||s.PublicationState!="published")||
                !s.Available&&(s.Generation!=null||s.Coverage!=null||s.PublicationState!="unavailable"||s.Reason is not ("no_published_base" or "incompatible_published_base" or "invalid_published_base" or "scope_baseline_required")))
                throw new InvalidDataException("base_wire_status");
            if(s.Coverage!=null)Coverage(s.Coverage);
        }
        if(e.Result is FormalBaseWirePage p)
        {
            var search = p.Operation == "search_base";
            if (e.Schema != PageSchema || p.Schema != "resdb-resource-base-page-v1" || p.Operation is not ("search_base" or "base_dependencies" or "base_references") ||
                p.Mode != "BaseOnly" || p.PublicationState != "published" || p.View != "stored_base_facts" ||
                p.WatermarkState != "not_observed" || p.Limit is < 1 or > 200 || p.ReturnedCount != p.Items.Length ||
                p.ReturnedCount > p.Limit || p.HasMore != (p.NextCursor != null) || p.Operation == "search_base" && p.Guid != null ||
                search && (string.IsNullOrWhiteSpace(p.Query) || p.Query.Length > 512 || p.Query.Contains('\0') || p.TargetInBase != null ||
                    p.ResourceType is not (null or "Material" or "Animation")) ||
                !search && (p.Query != null || p.ResourceType != null || !Rice.UnityResDB.QueryTransport.FormalBaseQueryWireProtocol.Hex(p.Guid,32)) ||
                p.Operation == "base_dependencies" && p.TargetInBase != true || p.Operation == "base_references" && p.TargetInBase == null)
                throw new InvalidDataException("base_wire_page");
            if (!Guid.TryParseExact(p.ProjectId,"D",out var pageProject) || pageProject.Version != 4 || pageProject.ToString("D") != p.ProjectId ||
                !FormalBaseCoverage.IsSha(p.InstanceId) || !FormalBaseCoverage.IsSha(p.ConfigHash))
                throw new InvalidDataException("base_wire_page_identity");
            if (p.Items.Length > 0) FormalBaseValidation.RequireRunIdentity(p.ProjectId,p.InstanceId,p.ConfigHash,p.Items[0].Identity.BuildEpoch);
            ImmutableGenerationPublisher.RequireBaseGeneration(p.Generation);
            Coverage(p.Coverage);
            if(p.Items.Length>b.RowLimit)throw new FormalBaseQueryException("query_result_too_large");
            if(p.HasMore && p.Items.Length!=p.Limit)throw new InvalidDataException("base_wire_page_count");
            var keys=new HashSet<string>(StringComparer.Ordinal);
            FormalBaseWirePageItem? previous=null;
            foreach (var item in p.Items)
            {
                FormalBaseValidation.RequireRunIdentity(p.ProjectId,p.InstanceId,p.ConfigHash,item.Identity.BuildEpoch);
                _ = new FormalBaseIdentity(item.Identity.ResourceGuid,item.Identity.LogicalPath,item.Identity.SourceHash,item.Identity.BuildEpoch,item.Identity.StrategyVersion,item.Identity.BaseSchemaVersion,item.Identity.EnrichmentSchemaVersion,item.Identity.ResourceType).Validate();
                if(search ? item.Fact!=null || !item.Identity.LogicalPath.Contains(p.Query!,StringComparison.Ordinal) ||
                    p.ResourceType!=null && item.Identity.ResourceType!=p.ResourceType : item.Fact==null)
                    throw new InvalidDataException("base_wire_page_item");
                if (item.Fact is {} fact && (fact.ResourceGuid != item.Identity.ResourceGuid || fact.SourcePath != item.Identity.LogicalPath || fact.Ordinal<0 ||
                    p.Operation=="base_dependencies" && fact.ResourceGuid!=p.Guid || p.Operation=="base_references" && fact.TargetGuid!=p.Guid))
                    throw new InvalidDataException("base_wire_page_fact");
                if(!keys.Add(search?item.Identity.ResourceGuid:item.Identity.ResourceGuid+":"+item.Fact!.Ordinal.ToString(CultureInfo.InvariantCulture)))
                    throw new InvalidDataException("base_wire_page_duplicate");
                if(previous!=null)
                {
                    var order=search?Binary(previous.Identity.LogicalPath,item.Identity.LogicalPath):
                        p.Operation=="base_references"?Binary(previous.Identity.ResourceGuid,item.Identity.ResourceGuid):0;
                    if(order==0)order=search?Binary(previous.Identity.ResourceGuid,item.Identity.ResourceGuid):previous.Fact!.Ordinal.CompareTo(item.Fact!.Ordinal);
                    if(order>=0)throw new InvalidDataException("base_wire_page_order");
                }
                previous=item;
            }
            if (p.NextCursor != null)
            {
                var c=FormalBasePageCursor.Decode(p.NextCursor);var last=p.Items[^1];
                if(c.Operation!=p.Operation||c.ProjectId!=p.ProjectId||c.InstanceId!=p.InstanceId||c.ConfigHash!=p.ConfigHash||c.Generation!=p.Generation||
                    c.Query!=p.Query||c.ResourceType!=p.ResourceType||c.Guid!=p.Guid||c.Limit!=p.Limit||c.LastGuid!=last.Identity.ResourceGuid||
                    c.LastPath!=(search?last.Identity.LogicalPath:null)||c.LastOrdinal!=last.Fact?.Ordinal)
                    throw new InvalidDataException("base_wire_page_cursor");
            }
        }
    }
    private static void ValidateFreshness(FormalBaseWireObserved observed)
    {
        var f=observed.Freshness;
        var data=observed.Data switch
        {
            FormalBaseWireStatus s=>(s.ProjectId,s.InstanceId,s.ConfigHash,s.Generation),
            FormalBaseWireResource r=>(r.ProjectId,r.InstanceId,r.ConfigHash,(string?)r.Generation),
            FormalBaseWirePage p=>(p.ProjectId,p.InstanceId,p.ConfigHash,(string?)p.Generation),
            _=>throw new InvalidDataException("base_wire_observed_data")
        };
        if(f==null || f.Schema!="resdb-formal-base-freshness-v1" || f.Basis!="unity_import_callbacks" ||
            (f.ProjectId,f.InstanceId,f.ConfigHash,f.SelectedGeneration)!=data)
            throw new InvalidDataException("base_wire_freshness_identity");
        _=new Rice.UnityResDB.QueryTransport.ExternalQueryWireIdentity(f.ProjectId,f.InstanceId,f.ConfigHash).Validate();
        if(f.SelectedGeneration!=null)ImmutableGenerationPublisher.RequireBaseGeneration(f.SelectedGeneration);
        bool Empty()=>f.ProducerSessionId==null&&f.ProducerEpoch==null&&f.QueueEpoch==null&&
            f.ObservedWatermark==null&&f.AppliedWatermark==null&&f.AppliedGeneration==null&&f.AppliedReceiptSha256==null;
        bool Producer()=>Rice.UnityResDB.QueryTransport.FormalBaseQueryWireProtocol.Uuid(f.ProducerSessionId)&&
            Rice.UnityResDB.QueryTransport.FormalBaseQueryWireProtocol.Uuid(f.ProducerEpoch)&&Rice.UnityResDB.QueryTransport.FormalBaseQueryWireProtocol.Uuid(f.QueueEpoch);
        if(f.State is "fresh" or "pending")
        {
            if(!Producer()||f.SelectedGeneration==null||f.AppliedGeneration!=f.SelectedGeneration||
                (f.AppliedReceiptSha256==null||!FormalBaseCoverage.IsSha(f.AppliedReceiptSha256))||f.ObservedWatermark is not (>=0 and <=100000)||
                f.AppliedWatermark is not (>=0 and <=100000)||
                (f.State=="fresh"?(f.Reason!="caught_up"||f.ObservedWatermark!=f.AppliedWatermark):
                    (f.Reason!="changes_pending"||f.AppliedWatermark>=f.ObservedWatermark)))
                throw new InvalidDataException("base_wire_freshness_watermark");
        }
        else if(f.State=="not_observed")
        {
            if(f.Reason!="not_observed"||!Empty())throw new InvalidDataException("base_wire_freshness_unobserved");
        }
        else if(f.State=="unavailable")
        {
            if(f.Reason=="baseline_required")
            {
                if(!Producer()||f.ObservedWatermark!=null||f.AppliedWatermark!=null||f.AppliedGeneration!=null||f.AppliedReceiptSha256!=null)
                    throw new InvalidDataException("base_wire_freshness_baseline");
            }
            else if(f.Reason is not ("producer_unavailable" or "observation_gap" or "applied_binding_invalid" or "query_state_changed")||!Empty())
                throw new InvalidDataException("base_wire_freshness_unavailable");
        }
        else throw new InvalidDataException("base_wire_freshness_state");
    }
    private static int Binary(string left,string right)=>Encoding.UTF8.GetBytes(left).AsSpan().SequenceCompareTo(Encoding.UTF8.GetBytes(right));
    private static void Coverage(FormalBaseWireCoverage c)
    {
        _=new FormalBaseCoverage(c.ResourceTypes,c.Roots,c.Exclusions,c.RootsHash,c.ExclusionsHash,c.ExpectedHash,c.ExpectedCount,c.CompleteCount,c.ExcludedOtherTypeCount,c.WatermarkState).Validate(ResourceBaseStorageProfile.Formal);
        if(c.WatermarkState!="not_observed"||c.ExpectedCount<0||c.CompleteCount!=c.ExpectedCount||c.ExcludedOtherTypeCount<0||!c.ResourceTypes.SequenceEqual(new[]{"Material","Animation"}))throw new InvalidDataException("base_wire_coverage");
    }
    private sealed class BoundedWriter
    {
        private readonly byte[] buffer;private readonly FormalBaseQueryBudget budget;internal int Length{get;private set;}
        internal BoundedWriter(FormalBaseQueryBudget budget){this.budget=budget;buffer=new byte[budget.ByteLimit];budget.BufferCapacity=buffer.Length;}
        private void Byte(byte value){if(Length==buffer.Length)throw new FormalBaseQueryException("query_result_too_large");buffer[Length++]=value;}
        private void Ascii(string value){foreach(var c in value)Byte((byte)c);}
        private void String(string value)
        {
            Byte(34);Span<byte> utf8=stackalloc byte[4];
            for(var i=0;i<value.Length;)
            {
                if((i&127)==0)budget.Check("encode_chunk",Length);
                var c=value[i];
                if(c=='"'||c=='\\'){Byte(92);Byte((byte)c);i++;}
                else if(c<32){Ascii("\\u00");Byte((byte)"0123456789abcdef"[c>>4]);Byte((byte)"0123456789abcdef"[c&15]);i++;}
                else{if(!Rune.TryGetRuneAt(value,i,out var rune))throw new InvalidDataException("base_wire_unicode");var count=rune.EncodeToUtf8(utf8);for(var n=0;n<count;n++)Byte(utf8[n]);i+=rune.Utf16SequenceLength;}
            }
            Byte(34);
        }
        internal void Value(object? value)
        {
            budget.Check("encode_value",Length);
            if(value==null){Ascii("null");return;}if(value is string text){String(text);return;}
            if(value is bool flag){Ascii(flag?"true":"false");return;}if(value is int number){Ascii(number.ToString(CultureInfo.InvariantCulture));return;}
            if(value is long wide){Ascii(wide.ToString(CultureInfo.InvariantCulture));return;}
            if(value is IEnumerable list){Byte(91);var first=true;foreach(var item in list){if(!first)Byte(44);Value(item);first=false;}Byte(93);return;}
            Byte(123);var initial=true;foreach(var p in Members(value.GetType())){if(!initial)Byte(44);String(JsonNamingPolicy.SnakeCaseLower.ConvertName(p.Name));Byte(58);Value(p.GetValue(value));initial=false;}Byte(125);
        }
        internal byte[] Finish()=>buffer.AsSpan(0,Length).ToArray();
    }
}
