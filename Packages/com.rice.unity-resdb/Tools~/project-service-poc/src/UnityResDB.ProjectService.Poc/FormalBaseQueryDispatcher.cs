using System.Diagnostics;
using Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

internal sealed record FormalBaseDispatcherMetrics(long Submitted,long Services,long Completed,long Cancelled,long Rejected,int Queued,int QueueMaximum,int Active,int ActiveMaximum);
internal sealed record FormalBaseDispatcherOptions(int QueueMilliseconds=5000,int ActiveMilliseconds=10000,
    Action<string,string,CancellationToken>? Observe=null,Action<string,byte[]>? Encoded=null,Action<string,string>? Diagnostic=null,Func<CancellationToken,FormalBaseObservationSnapshot>? ObserveFreshness=null)
{
    internal void Validate(){if(QueueMilliseconds is <1 or >5000||ActiveMilliseconds is <1 or >10000)throw new ArgumentOutOfRangeException(nameof(QueueMilliseconds));}
}
internal sealed class FormalBaseQueryDispatcher:IAsyncDisposable
{
    internal ExternalQueryWireIdentity Identity => identity;
    private readonly ExternalQueryWireIdentity identity;private readonly string publication;private readonly FormalBaseDispatcherOptions options;
    private readonly FormalBaseObservationStore? observation;
    private readonly object sync=new();private readonly LinkedList<Item> queue=new();private readonly SemaphoreSlim signal=new(0);
    private readonly CancellationTokenSource stopping=new();private readonly Task worker;private bool disposed;
    private long submitted,services,completed,cancelled,rejected;private int maximumQueue,active,maximumActive;
    private sealed class Item(FormalBaseWireRequest request,CancellationToken token)
    {
        internal readonly FormalBaseWireRequest Request=request;internal readonly CancellationToken Token=token;
        internal readonly TaskCompletionSource<byte[]> Completion=new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal LinkedListNode<Item>? Node;internal Timer? Timer;internal CancellationTokenRegistration Registration;
        internal readonly long Enqueued=Stopwatch.GetTimestamp();
    }
    internal FormalBaseQueryDispatcher(ExternalQueryWireIdentity identity,string publication,FormalBaseDispatcherOptions? options=null,FormalBaseObservationStore? observation=null)
    {
        this.observation=observation;this.identity=identity.Validate();this.publication=Path.GetFullPath(publication);this.options=options??new();this.options.Validate();
        worker=Task.Run(Loop);
    }
    internal static byte[] Error(string requestId,string code,int version=2)=>FormalBaseQueryCodec.Encode(
        version==4?FormalBaseQueryCodec.FailureObserved(requestId,code):version==3?FormalBaseQueryCodec.FailurePage(requestId,code):FormalBaseQueryCodec.Failure(requestId,code),new());
    private static byte[] Error(FormalBaseWireRequest request,string code)=>Error(request.RequestId,code,request.Version);
    internal Task<byte[]> ExecuteAsync(FormalBaseWireRequest request,CancellationToken token=default)
    {
        token.ThrowIfCancellationRequested();
        if(request.Identity!=identity)return Task.FromResult(Error(request,"invalid_arguments"));
        if(request.Operation is "search" or "get" or "dependencies" or "references")return Task.FromResult(Error(request,"operation_retired"));
        if(request.Version==2 && (request.Page!=null || request.Operation is not ("status" or "get_base")) ||
            request.Version==3 && (request.Page==null || request.Operation is not ("search_base" or "base_dependencies" or "base_references")) ||
            request.Version==4 && (request.Operation is not ("status" or "get_base" or "search_base" or "base_dependencies" or "base_references") ||
                (request.Operation is "search_base" or "base_dependencies" or "base_references")!=(request.Page!=null)) ||
            request.Version is not (2 or 3 or 4))return Task.FromResult(Error(request,"invalid_arguments"));
        if(request.RequireFresh && request.Version!=4)return Task.FromResult(Error(request,"freshness_required"));
        var item=new Item(request,token);
        lock(sync)
        {
            ObjectDisposedException.ThrowIf(disposed,this);submitted++;
            if(queue.Count>=32){rejected++;return Task.FromResult(Error(request,"server_busy"));}
            item.Node=queue.AddLast(item);maximumQueue=Math.Max(maximumQueue,queue.Count);
            item.Timer=new Timer(_=>Remove(item,false),null,options.QueueMilliseconds,Timeout.Infinite);
            // Register outside the lock so immediate cancellation cannot leave a removed item registered.
        }
        var registration=token.Register(()=>Remove(item,true));
        lock(sync){if(item.Node==null)registration.Unregister();else item.Registration=registration;if(!disposed)signal.Release();}
        return item.Completion.Task;
    }
    private void Remove(Item item,bool cancel)
    {
        lock(sync)
        {
            if(item.Node==null)return;queue.Remove(item.Node);item.Node=null;item.Timer?.Dispose();
            if(cancel){cancelled++;item.Completion.TrySetCanceled(item.Token);}else{rejected++;item.Completion.TrySetResult(Error(item.Request,"queue_timeout"));}
        }
        // Non-blocking Unregister is safe even from the cancellation callback itself.
        item.Registration.Unregister();
    }
    private async Task Loop()
    {
        try
        {
            while(true)
            {
                await signal.WaitAsync(stopping.Token).ConfigureAwait(false);Item? item;
                lock(sync){item=queue.First?.Value;if(item!=null){queue.RemoveFirst();item.Node=null;}}
                if(item==null)continue;item.Timer?.Dispose();item.Registration.Dispose();
                try
                {
                    item.Token.ThrowIfCancellationRequested();stopping.Token.ThrowIfCancellationRequested();
                    if(Stopwatch.GetElapsedTime(item.Enqueued).TotalMilliseconds>=options.QueueMilliseconds){item.Completion.TrySetResult(Error(item.Request,"queue_timeout"));Interlocked.Increment(ref rejected);continue;}
                    using var activity=CancellationTokenSource.CreateLinkedTokenSource(stopping.Token,item.Token);activity.CancelAfter(options.ActiveMilliseconds);
                    var request=item.Request;var budget=new FormalBaseQueryBudget(activity.Token,milliseconds:options.ActiveMilliseconds,
                        observer:(stage,_)=>options.Observe?.Invoke(request.RequestId,stage,activity.Token));
                    var current=Interlocked.Increment(ref active);maximumActive=Math.Max(maximumActive,current);
                    byte[] bytes;
                    try
                    {
                        options.Observe?.Invoke(request.RequestId,"dispatch",activity.Token);budget.Check("dispatch_ready");Interlocked.Increment(ref services);
                        var expected=request.ExpectedIdentity is {} e?new FormalBaseIdentity(e.ResourceGuid,e.LogicalPath,e.SourceHash,e.BuildEpoch,e.StrategyVersion,e.BaseSchemaVersion,e.EnrichmentSchemaVersion,e.ResourceType):null;
                        bytes=request.Version==4?FormalBaseQueryObservedService.Execute(request,publication,options.ObserveFreshness ?? (observation==null?null:observation.CaptureSnapshot),budget):request.Version==3?FormalBasePageQueryService.Execute(request.RequestId,publication,identity.ProjectId,identity.InstanceId,identity.ConfigHash,
                            request.Operation,request.Page!.Query,request.Page.ResourceType,request.Page.Guid,request.Page.Limit,request.Page.Cursor,false,budget):
                            request.Operation=="status"?FormalBaseQueryService.Status(request.RequestId,publication,identity.ProjectId,identity.InstanceId,identity.ConfigHash,budget):
                            FormalBaseQueryService.GetBase(request.RequestId,publication,identity.ProjectId,identity.InstanceId,identity.ConfigHash,request.Guid!,false,expected,budget);
                        item.Token.ThrowIfCancellationRequested();stopping.Token.ThrowIfCancellationRequested();
                        if(activity.IsCancellationRequested)bytes=Error(request,"query_budget_exceeded");
                    }
                    finally{Interlocked.Decrement(ref active);}
                    options.Encoded?.Invoke(request.RequestId,bytes);item.Completion.TrySetResult(bytes);Interlocked.Increment(ref completed);
                }
                catch(OperationCanceledException)when(item.Token.IsCancellationRequested||stopping.IsCancellationRequested){item.Completion.TrySetCanceled();Interlocked.Increment(ref cancelled);}
                catch(OperationCanceledException){item.Completion.TrySetResult(Error(item.Request,"query_budget_exceeded"));Interlocked.Increment(ref completed);}
                catch(FormalBaseQueryException e){item.Completion.TrySetResult(Error(item.Request,e.Code));Interlocked.Increment(ref completed);}
                catch(Exception e){options.Diagnostic?.Invoke(item.Request.RequestId,e.GetType().Name);item.Completion.TrySetResult(Error(item.Request,"query_failed"));Interlocked.Increment(ref completed);}
            }
        }
        catch(OperationCanceledException)when(stopping.IsCancellationRequested){}
    }
    internal FormalBaseDispatcherMetrics CaptureMetrics(){lock(sync)return new(submitted,Interlocked.Read(ref services),Interlocked.Read(ref completed),Interlocked.Read(ref cancelled),rejected,queue.Count,maximumQueue,Volatile.Read(ref active),maximumActive);}
    public async ValueTask DisposeAsync()
    {
        lock(sync){if(disposed)return;disposed=true;foreach(var item in queue){item.Node=null;item.Timer?.Dispose();item.Registration.Unregister();item.Completion.TrySetCanceled();}queue.Clear();}
        stopping.Cancel();await worker.ConfigureAwait(false);signal.Dispose();stopping.Dispose();
    }
}
