using System.ComponentModel;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;
using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ExternalQueryPipeBrokerMetrics(
    string PipeName,
    int ListenerCount,
    long AcceptedClients,
    long CompletedRequests,
    long FailedRequests,
    int ActiveClients,
    int MaximumActiveClients,
    int MaximumRequestBytes,
    int MaximumResponseBytes);

internal sealed class ExternalQueryPipeBroker : IDisposable, IAsyncDisposable
{
    private const uint TokenDuplicate = 0x0002;
    private const uint TokenImpersonate = 0x0004;
    private const uint TokenQuery = 0x0008;
    private const uint TokenAdjustDefault = 0x0080;
    private const uint SeGroupIntegrity = 0x00000020;
    private const int SecurityImpersonation = 2;
    private const int TokenImpersonation = 2;
    private const int TokenIntegrityLevel = 25;

    private readonly ExternalProjectQueryManager? manager;
    private readonly FormalBaseQueryDispatcher? formal;
    private readonly int formalIoMilliseconds=10000;
    private readonly Action<string>? formalEvent;
    private readonly int listenerCount;
    private readonly CancellationTokenSource stopping = new();
    private readonly Task[] listeners;
    private bool disposed;
    private long acceptedClients;
    private long completedRequests;
    private long failedRequests;
    private int activeClients;
    private int maximumActiveClients;
    private int maximumRequestBytes;
    private int maximumResponseBytes;
    private long legacyDispatches;
    internal long LegacyDispatches=>Interlocked.Read(ref legacyDispatches);
    internal bool LegacyManagerAttached=>manager!=null;

    public ExternalQueryPipeBroker(
        ExternalQueryWireIdentity identity,
        ExternalProjectQueryManager manager,
        int listenerCount = 4)
    {
        identity = (identity ?? throw new ArgumentNullException(nameof(identity))).Validate();
        this.manager = manager ?? throw new ArgumentNullException(nameof(manager));
        if (listenerCount is < 1 or > ExternalQueryWireProtocol.MaximumPipeClients)
        {
            throw new ArgumentOutOfRangeException(nameof(listenerCount));
        }

        this.listenerCount = listenerCount;
        PipeName = ExternalQueryWireProtocol.GetPipeName(identity.InstanceId);
        listeners = Enumerable.Range(0, listenerCount)
            .Select(_ => Task.Run(AcceptLoopAsync))
            .ToArray();
    }

    public string PipeName { get; }

    internal ExternalQueryPipeBroker(ExternalQueryWireIdentity identity,FormalBaseQueryDispatcher dispatcher,
        int listenerCount=4,int ioMilliseconds=10000,Action<string>? observe=null)
    {
        identity.Validate();formal=dispatcher??throw new ArgumentNullException(nameof(dispatcher));
        if (identity != dispatcher.Identity) throw new InvalidDataException("formal_base_broker_identity_mismatch");
        if(listenerCount is <1 or >4||ioMilliseconds is <1 or >10000)throw new ArgumentOutOfRangeException(nameof(listenerCount));
        this.listenerCount=listenerCount;formalIoMilliseconds=ioMilliseconds;formalEvent=observe;
        PipeName=ExternalQueryWireProtocol.GetPipeName(identity.InstanceId);
        listeners=Enumerable.Range(0,listenerCount).Select(_=>Task.Run(AcceptLoopAsync)).ToArray();
    }

    public ExternalQueryPipeBrokerMetrics CaptureMetrics()
    {
        return new ExternalQueryPipeBrokerMetrics(
            PipeName,
            listenerCount,
            Interlocked.Read(ref acceptedClients),
            Interlocked.Read(ref completedRequests),
            Interlocked.Read(ref failedRequests),
            Volatile.Read(ref activeClients),
            Volatile.Read(ref maximumActiveClients),
            Volatile.Read(ref maximumRequestBytes),
            Volatile.Read(ref maximumResponseBytes));
    }

    internal static PipeSecurity CreateCurrentUserPipeSecurity()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "The Project Service named-pipe transport requires Windows.");
        }

        var user = WindowsIdentity.GetCurrent().User ?? throw new InvalidOperationException(
            "The Project Service process has no Windows user SID.");
        var security = new PipeSecurity();
        security.SetOwner(user);
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new PipeAccessRule(
            user,
            PipeAccessRights.FullControl,
            AccessControlType.Allow));
        return security;
    }

    internal static T RunAsMediumIntegrity<T>(Func<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "The Project Service named-pipe transport requires Windows.");
        }

        using var token = CreateMediumIntegrityImpersonationToken();
        return WindowsIdentity.RunImpersonated(token, action);
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        stopping.Cancel();
        try
        {
            await Task.WhenAll(listeners).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
        }

        stopping.Dispose();
    }

    public void Dispose()
    {
        DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    private async Task AcceptLoopAsync()
    {
        while (!stopping.IsCancellationRequested)
        {
            await using var pipe = CreateServer();
            try
            {
                await pipe.WaitForConnectionAsync(stopping.Token).ConfigureAwait(false);
                Interlocked.Increment(ref acceptedClients);
                var active = Interlocked.Increment(ref activeClients);
                UpdateMaximum(ref maximumActiveClients, active);
                try
                {
                    await ServeClientAsync(pipe).ConfigureAwait(false);
                }
                finally
                {
                    Interlocked.Decrement(ref activeClients);
                }
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested)
            {
                return;
            }
            catch (IOException) when (!stopping.IsCancellationRequested)
            {
                Interlocked.Increment(ref failedRequests);
            }
            catch (InvalidDataException) when (!stopping.IsCancellationRequested)
            {
                Interlocked.Increment(ref failedRequests);
            }
            catch (OperationCanceledException) when (formal!=null && !stopping.IsCancellationRequested)
            {
                formalEvent?.Invoke("io_timeout");Interlocked.Increment(ref failedRequests);
            }
        }
    }

    private async Task ServeClientAsync(NamedPipeServerStream pipe)
    {
        if(formal!=null){await ServeFormalClientAsync(pipe).ConfigureAwait(false);return;}
        while (pipe.IsConnected && !stopping.IsCancellationRequested)
        {
            var requestBytes = await ExternalQueryWireProtocol.ReadFrameAsync(
                pipe,
                ExternalQueryWireProtocol.MaximumRequestBytes,
                stopping.Token).ConfigureAwait(false);
            if (requestBytes == null)
            {
                return;
            }

            UpdateMaximum(ref maximumRequestBytes, requestBytes.Length);
            ExternalQueryWireRequest request;
            try
            {
                request = ExternalQueryWireProtocol.ParseRequest(requestBytes);
            }
            catch (InvalidDataException)
            {
                Interlocked.Increment(ref failedRequests);
                return;
            }

            using var queryCancellation = CancellationTokenSource.CreateLinkedTokenSource(
                stopping.Token);
            var disconnect = MonitorDisconnectAsync(pipe, queryCancellation);
            var closeForProtocolViolation = false;
            ExternalQueryWireResponse response;
            try
            {
                Interlocked.Increment(ref legacyDispatches);
                var result = await manager!.ExecuteAsync(
                    request,
                    queryCancellation.Token).ConfigureAwait(false);
                response = ExternalQueryWireProtocol.Success(request.RequestId, result);
                Interlocked.Increment(ref completedRequests);
            }
            catch (OperationCanceledException) when (queryCancellation.IsCancellationRequested)
            {
                return;
            }
            catch (ExternalQueryException error)
            {
                response = ExternalQueryWireProtocol.Failure(
                    request.RequestId,
                    error.Code,
                    error.PublicMessage);
                Interlocked.Increment(ref failedRequests);
            }
            catch (Exception)
            {
                response = ExternalQueryWireProtocol.Failure(
                    request.RequestId,
                    ExternalQueryErrorCodes.QueryFailed,
                    "The query could not be completed.");
                Interlocked.Increment(ref failedRequests);
            }
            finally
            {
                queryCancellation.Cancel();
                try
                {
                    await disconnect.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }
                catch (IOException)
                {
                }
                catch (InvalidDataException)
                {
                    Interlocked.Increment(ref failedRequests);
                    closeForProtocolViolation = true;
                }
            }

            if (closeForProtocolViolation || !pipe.IsConnected)
            {
                return;
            }

            var responseBytes = ExternalQueryWireProtocol.SerializeResponse(response);
            UpdateMaximum(ref maximumResponseBytes, responseBytes.Length);
            await ExternalQueryWireProtocol.WriteFrameAsync(
                pipe,
                responseBytes,
                ExternalQueryWireProtocol.MaximumResponseBytes,
                stopping.Token).ConfigureAwait(false);
        }
    }

    private async Task ServeFormalClientAsync(NamedPipeServerStream pipe)
    {
        while(pipe.IsConnected&&!stopping.IsCancellationRequested)
        {
            using var inputBudget=CancellationTokenSource.CreateLinkedTokenSource(stopping.Token);inputBudget.CancelAfter(formalIoMilliseconds);
            var requestBytes=await ExternalQueryWireProtocol.ReadFrameAsync(pipe,ExternalQueryWireProtocol.MaximumRequestBytes,inputBudget.Token).ConfigureAwait(false);
            if(requestBytes==null){formalEvent?.Invoke("eof");return;}UpdateMaximum(ref maximumRequestBytes,requestBytes.Length);
            var admission=FormalBaseQueryWireProtocol.Admit(requestBytes);
            if(admission.Close){formalEvent?.Invoke("protocol_close");Interlocked.Increment(ref failedRequests);return;}
            byte[] response;
            if(admission.Legacy)
            {
                response=ExternalQueryWireProtocol.SerializeResponse(ExternalQueryWireProtocol.Failure(admission.RequestId!,"operation_retired","The query operation has been retired."));
                formalEvent?.Invoke("legacy_retired");
            }
            else if(admission.Request==null)response=FormalBaseQueryDispatcher.Error(admission.RequestId!,"invalid_arguments",admission.Version);
            else
            {
                using var query=CancellationTokenSource.CreateLinkedTokenSource(stopping.Token);
                using var monitorStop=CancellationTokenSource.CreateLinkedTokenSource(stopping.Token);
                var disconnect=WatchFormalDisconnect(pipe,query,monitorStop.Token,admission.RequestId!);var violation=false;
                try{response=await formal!.ExecuteAsync(admission.Request,query.Token).ConfigureAwait(false);}
                catch(OperationCanceledException)when(query.IsCancellationRequested){return;}
                finally
                {
                    monitorStop.Cancel();
                    try{violation=await disconnect.ConfigureAwait(false);}catch(OperationCanceledException)when(monitorStop.IsCancellationRequested){}
                }
                if(query.IsCancellationRequested||violation||!pipe.IsConnected)return;
            }
            UpdateMaximum(ref maximumResponseBytes,response.Length);
            using var outputBudget=CancellationTokenSource.CreateLinkedTokenSource(stopping.Token);outputBudget.CancelAfter(formalIoMilliseconds);
            formalEvent?.Invoke("write_begin:"+admission.RequestId);
            await ExternalQueryWireProtocol.WriteFrameAsync(pipe,response,ExternalQueryWireProtocol.MaximumResponseBytes,outputBudget.Token).ConfigureAwait(false);
            Interlocked.Increment(ref completedRequests);formalEvent?.Invoke("write_complete:"+admission.RequestId);
        }
    }
    private async Task<bool> WatchFormalDisconnect(NamedPipeServerStream pipe,CancellationTokenSource query,CancellationToken token,string requestId)
    {
        try
        {
            var probe=new byte[1];var count=await pipe.ReadAsync(probe,token).ConfigureAwait(false);
            formalEvent?.Invoke((count==0?"disconnect:":"pipeline_violation:")+requestId);query.Cancel();return count!=0;
        }
        catch(IOException){query.Cancel();formalEvent?.Invoke("disconnect:"+requestId);return false;}
    }

    private static async Task MonitorDisconnectAsync(
        NamedPipeServerStream pipe,
        CancellationTokenSource cancellation)
    {
        var probe = new byte[1];
        try
        {
            var read = await pipe.ReadAsync(probe, cancellation.Token).ConfigureAwait(false);
            if (read == 0)
            {
                cancellation.Cancel();
            }
            else
            {
                cancellation.Cancel();
                throw new InvalidDataException(
                    "Query transport clients may have only one request in flight.");
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
    }

    private NamedPipeServerStream CreateServer()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "The Project Service named-pipe transport requires Windows.");
        }

        return RunAsMediumIntegrity(() =>
        {
            if (!OperatingSystem.IsWindows())
            {
                throw new PlatformNotSupportedException(
                    "The Project Service named-pipe transport requires Windows.");
            }

            return NamedPipeServerStreamAcl.Create(
                PipeName,
                PipeDirection.InOut,
                listenerCount,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous,
                4096,
                4096,
                CreateCurrentUserPipeSecurity(),
                HandleInheritability.None,
                (PipeAccessRights)0);
        });
    }

    private static SafeAccessTokenHandle CreateMediumIntegrityImpersonationToken()
    {
        if (!OpenProcessToken(
                GetCurrentProcess(),
                TokenDuplicate | TokenQuery,
                out var processToken))
        {
            throw LastWin32Error("Could not open the Project Service process token.");
        }

        using (processToken)
        {
            if (!DuplicateTokenEx(
                    processToken,
                    TokenQuery | TokenImpersonate | TokenAdjustDefault,
                    IntPtr.Zero,
                    SecurityImpersonation,
                    TokenImpersonation,
                    out var mediumToken))
            {
                throw LastWin32Error("Could not duplicate the Project Service process token.");
            }

            try
            {
                SetMediumIntegrity(mediumToken);
                return mediumToken;
            }
            catch
            {
                mediumToken.Dispose();
                throw;
            }
        }
    }

    private static void SetMediumIntegrity(SafeAccessTokenHandle token)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "The Project Service named-pipe transport requires Windows.");
        }

        var mediumSid = new SecurityIdentifier("S-1-16-8192");
        var labelSize = Marshal.SizeOf<TokenMandatoryLabel>();
        var bufferSize = checked(labelSize + mediumSid.BinaryLength);
        var buffer = Marshal.AllocHGlobal(bufferSize);
        try
        {
            var sidPointer = IntPtr.Add(buffer, labelSize);
            var sidBytes = new byte[mediumSid.BinaryLength];
            mediumSid.GetBinaryForm(sidBytes, 0);
            Marshal.Copy(sidBytes, 0, sidPointer, sidBytes.Length);
            Marshal.StructureToPtr(
                new TokenMandatoryLabel
                {
                    Label = new SidAndAttributes
                    {
                        Sid = sidPointer,
                        Attributes = SeGroupIntegrity
                    }
                },
                buffer,
                fDeleteOld: false);
            if (!SetTokenInformation(token, TokenIntegrityLevel, buffer, bufferSize))
            {
                throw LastWin32Error(
                    "Could not lower the Project Service pipe-creation token to medium integrity.");
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static Win32Exception LastWin32Error(string message) =>
        new(Marshal.GetLastWin32Error(), message);

    [StructLayout(LayoutKind.Sequential)]
    private struct SidAndAttributes
    {
        public IntPtr Sid;
        public uint Attributes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TokenMandatoryLabel
    {
        public SidAndAttributes Label;
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenProcessToken(
        IntPtr processHandle,
        uint desiredAccess,
        out SafeAccessTokenHandle tokenHandle);

    [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DuplicateTokenEx(
        SafeAccessTokenHandle existingToken,
        uint desiredAccess,
        IntPtr tokenAttributes,
        int impersonationLevel,
        int tokenType,
        out SafeAccessTokenHandle newToken);

    [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetTokenInformation(
        SafeAccessTokenHandle tokenHandle,
        int tokenInformationClass,
        IntPtr tokenInformation,
        int tokenInformationLength);

    private static void UpdateMaximum(ref int target, int value)
    {
        while (true)
        {
            var current = Volatile.Read(ref target);
            if (value <= current || Interlocked.CompareExchange(ref target, value, current) == current)
            {
                return;
            }
        }
    }
}
