using System.Diagnostics;
using System.Globalization;
using Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal sealed class FormalBaseQueryException(string code) : Exception(code)
{
    internal string Code { get; } = code;
}

internal sealed class FormalBaseQueryBudget
{
    internal const int MaximumBytes = 8 * 1024 * 1024;
    internal const int MaximumRows = 4096;
    internal CancellationToken Token { get; }
    internal int ByteLimit { get; }
    internal int RowLimit { get; }
    internal long InputBytes { get; private set; }
    internal int Rows { get; private set; }
    internal int MaterializedRows { get; private set; }
    internal int EncodedBytes { get; set; }
    internal int BufferCapacity { get; set; }
    internal int RemainingMilliseconds=>Math.Max(0,(int)Math.Ceiling((deadline-Stopwatch.GetTimestamp())*1000.0/Stopwatch.Frequency));
    private readonly long deadline;
    private readonly Action<string,long>? observer;
    internal FormalBaseQueryBudget(CancellationToken token = default, int byteLimit = MaximumBytes,
        int rowLimit = MaximumRows, int milliseconds = 10000, Action<string,long>? observer = null)
    {
        if (byteLimit < 1024 || byteLimit > MaximumBytes || rowLimit < 0 || rowLimit > MaximumRows || milliseconds < 0 || milliseconds > 10000)
            throw new ArgumentOutOfRangeException(nameof(byteLimit));
        Token=token;ByteLimit=byteLimit;RowLimit=rowLimit;this.observer=observer;
        deadline=Stopwatch.GetTimestamp()+(long)milliseconds*Stopwatch.Frequency/1000;
    }
    internal void Check(string stage,long units=0)
    {
        Token.ThrowIfCancellationRequested();
        if(Stopwatch.GetTimestamp()>=deadline)throw new FormalBaseQueryException("query_budget_exceeded");
        observer?.Invoke(stage,units);
        Token.ThrowIfCancellationRequested();
        if(Stopwatch.GetTimestamp()>=deadline)throw new FormalBaseQueryException("query_budget_exceeded");
    }
    internal void Reserve(long bytes,bool detailRow=false)
    {
        Check("preflight",bytes);
        if(bytes<0 || bytes>ByteLimit || InputBytes>ByteLimit-bytes || detailRow&&Rows>=RowLimit)
            throw new FormalBaseQueryException("query_result_too_large");
        InputBytes+=bytes;if(detailRow)Rows++;
    }
    internal void Materialized(){MaterializedRows++;Check("payload_row",MaterializedRows);}
}

internal interface IFormalBaseQueryPayload { }
internal sealed record FormalBaseWireIdentity(string ResourceGuid,string LogicalPath,string SourceHash,string BuildEpoch,
    string StrategyVersion,string BaseSchemaVersion,string EnrichmentSchemaVersion,string ResourceType)
{
    internal static FormalBaseWireIdentity From(FormalBaseIdentity v)=>new(v.ResourceGuid,v.LogicalPath,v.SourceHash,v.BuildEpoch,v.StrategyVersion,v.BaseSchemaVersion,v.EnrichmentSchemaVersion,v.ResourceType);
}
internal sealed record FormalBaseWireDocument(int? DocumentIndex,string? ClassId,string? Anchor,bool? Stripped);
internal sealed record FormalBaseWireFact(string ResourceGuid,int Ordinal,string TargetGuid,string Relation,string TargetState,
    string SourcePath,string Provider,FormalBaseWireDocument? SourceDocument,string FieldPath,string SourceLine,string SourceColumn,string? TargetFileId,int? SerializedType);
internal sealed record FormalBaseWireDiagnostic(string ResourceGuid,int Ordinal,string Code,string Relation,string SourcePath,
    FormalBaseWireDocument SourceDocument,string FieldPath,string? Line,string? Column,string? RawGuid,string? RawFileId,string? RawSerializedType);
internal sealed record FormalBaseWireDeferred(string ResourceGuid,int Ordinal,string FieldPath);
internal sealed record FormalBaseWireCoverage(string[] ResourceTypes,string[] Roots,string[] Exclusions,string RootsHash,
    string ExclusionsHash,string ExpectedHash,int ExpectedCount,int CompleteCount,int ExcludedOtherTypeCount,string WatermarkState)
{
    internal static FormalBaseWireCoverage From(FormalBaseCoverage c)=>new(c.ResourceTypes,c.Roots,c.Exclusions,c.RootsHash,c.ExclusionsHash,c.ExpectedHash,c.ExpectedCount,c.CompleteCount,c.ExcludedOtherTypeCount,c.WatermarkState);
}
internal sealed record FormalBaseWireResource(string Schema,string Mode,string PublicationState,string Generation,string ProjectId,
    string InstanceId,string ConfigHash,FormalBaseWireCoverage Coverage,FormalBaseWireIdentity Identity,string Status,string Reason,
    FormalBaseWireFact[] Facts,FormalBaseWireDiagnostic[] Diagnostics,FormalBaseWireDeferred[] DeferredFields,
    FormalBaseWireIdentity? DescriptorIdentity,bool EnrichmentJobCreated) : IFormalBaseQueryPayload
{
    private static string? Number(long? n)=>n?.ToString(CultureInfo.InvariantCulture);
    internal static FormalBaseWireResource From(FormalBaseResource r,FormalBaseCoverage c,string project,string instance,string config)=>new(
        "resdb-resource-base-query-v1","BaseOnly","published",r.Generation,project,instance,config,FormalBaseWireCoverage.From(c),FormalBaseWireIdentity.From(r.Identity),r.Result.Status,"base_complete",
        r.Facts.Select(f=>new FormalBaseWireFact(f.ResourceGuid,f.Ordinal,f.TargetGuid,f.Relation,f.TargetState,f.SourcePath,f.Provider,
            f.DocumentIndex==null&&f.DocumentClassId==null&&f.DocumentAnchor==null&&f.DocumentStripped==null?null:new(f.DocumentIndex,Number(f.DocumentClassId),Number(f.DocumentAnchor),f.DocumentStripped),
            f.FieldPath,Number(f.SourceLine)!,Number(f.SourceColumn)!,Number(f.TargetFileId),f.SerializedType)).ToArray(),
        r.Diagnostics.Select(d=>new FormalBaseWireDiagnostic(d.ResourceGuid,d.Ordinal,d.Code,d.Relation,d.SourcePath,new(d.DocumentIndex,Number(d.DocumentClassId),Number(d.DocumentAnchor),d.DocumentStripped),d.FieldPath,Number(d.Line),Number(d.Column),d.RawGuid,d.RawFileId,d.RawSerializedType)).ToArray(),
        r.Deferred.Select(d=>new FormalBaseWireDeferred(d.ResourceGuid,d.Ordinal,d.FieldPath)).ToArray(),r.Deferred.Count==0?null:FormalBaseWireIdentity.From(r.Identity),false);
}
internal sealed record FormalBaseWireStatus(string Schema,string Mode,string ProjectId,string InstanceId,string ConfigHash,bool Available,
    string Reason,string[] SupportedResourceTypes,string PublicationState,string? Generation,FormalBaseWireCoverage? Coverage,string WatermarkState) : IFormalBaseQueryPayload;
internal sealed record FormalBaseQueryError(string Code,string Message);
internal sealed record FormalBaseQueryEnvelope(string Schema,string RequestId,bool Ok,FormalBaseQueryError? Error,IFormalBaseQueryPayload? Result);
