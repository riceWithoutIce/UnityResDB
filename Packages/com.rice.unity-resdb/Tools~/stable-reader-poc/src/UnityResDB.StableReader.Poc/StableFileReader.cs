using System.Buffers;
using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;

namespace Rice.UnityResDB.StableReader;

internal sealed class StableFileReader
{
    internal const int BufferSize = 64 * 1024;
    internal const int MaximumPrefixCaptureBytes = 4 * 1024;

    public async Task<StableReadResult> ReadAsync(
        string path,
        StableReadRequest request,
        CancellationToken cancellationToken)
    {
        return await ReadCoreAsync(
                path,
                request,
                allowWeakFallback: true,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<StableReadResult> ReadStrongAsync(
        string path,
        StableReadRequest request,
        CancellationToken cancellationToken)
    {
        return await ReadCoreAsync(
                path,
                request,
                allowWeakFallback: false,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    public StrongFileIdentityLease OpenStrongIdentityLease(
        string path,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        cancellationToken.ThrowIfCancellationRequested();
        FileStream? stream = null;
        try
        {
            stream = OpenSharedRead(path);
            var handle = WindowsFileIdentity.CaptureHandle(stream.SafeFileHandle);
            var currentPath = WindowsFileIdentity.CapturePath(path);
            if (!handle.EquivalentTo(currentPath) || handle.DeletePending)
            {
                throw new StableReaderException(
                    "changed_during_identity_capture",
                    "The opened strong-identity handle did not match its current path.");
            }

            var lease = new StrongFileIdentityLease(path, stream, handle);
            stream = null;
            return lease;
        }
        finally
        {
            stream?.Dispose();
        }
    }

    private async Task<StableReadResult> ReadCoreAsync(
        string path,
        StableReadRequest request,
        bool allowWeakFallback,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (request.MaximumCapturedBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request));
        }

        if (request.MaximumPrefixBytes < 0 ||
            request.MaximumPrefixBytes > MaximumPrefixCaptureBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(request));
        }

        if (request.ForceWeakIdentity)
        {
            if (!allowWeakFallback)
            {
                return Failed(
                    "strong_identity_unavailable",
                    "The caller required strong identity.",
                    Array.Empty<ReadPassRecord>(),
                    0) with { IdentityReason = "forced_weak_fixture" };
            }

            var forcedWeak = await ReadWeakAsync(path, request, cancellationToken).ConfigureAwait(false);
            return forcedWeak with { IdentityReason = "forced_weak_fixture" };
        }

        try
        {
            var pass = await ReadStrongPassAsync(
                path,
                1,
                request.CaptureContent,
                request.MaximumCapturedBytes,
                request.MaximumPrefixBytes,
                request.Probe,
                request.ObserveWorkingSet,
                cancellationToken).ConfigureAwait(false);
            if (!pass.Success || pass.Record.HandleAfter == null || pass.Sha256 == null)
            {
                var failed = Failed(pass.Outcome, pass.Message, new[] { pass.Record }, 0);
                return failed with { IdentityReason = "windows_file_id_info_basic_standard" };
            }

            return new StableReadResult(
                true,
                "success",
                null,
                new FileSeal(path, pass.Record.HandleAfter, pass.Sha256, pass.Record.HandleAfter.Length),
                pass.Content,
                new[] { pass.Record },
                0)
            {
                IdentityReason = "windows_file_id_info_basic_standard",
                Prefix = pass.Prefix ?? Array.Empty<byte>()
            };
        }
        catch (WeakIdentityUnavailableException exception)
        {
            if (!allowWeakFallback)
            {
                return Failed(
                    "strong_identity_unavailable",
                    exception.Message,
                    Array.Empty<ReadPassRecord>(),
                    0) with
                {
                    IdentityReason = "windows_file_id_info_basic_standard"
                };
            }

            var weak = await ReadWeakAsync(path, request, cancellationToken).ConfigureAwait(false);
            return weak with
            {
                IdentityReason = "automatic_weak_fallback: " + exception.Message
            };
        }
        catch (FileNotFoundException exception)
        {
            return Failed("missing", exception.Message, Array.Empty<ReadPassRecord>(), 0);
        }
        catch (DirectoryNotFoundException exception)
        {
            return Failed("missing", exception.Message, Array.Empty<ReadPassRecord>(), 0);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Failed("access_denied", exception.Message, Array.Empty<ReadPassRecord>(), 0);
        }
        catch (IOException exception)
        {
            return Failed("io_error", exception.Message, Array.Empty<ReadPassRecord>(), 0);
        }
    }

    public async Task<SealValidationResult> ValidateSealAsync(
        FileSeal seal,
        CancellationToken cancellationToken,
        bool observeWorkingSet = true)
    {
        if (seal.Signature.Strength == FileIdentityStrength.Strong)
        {
            try
            {
                var pass = await ReadStrongPassAsync(
                    seal.Path,
                    2,
                    captureContent: false,
                    maximumCapturedBytes: 0,
                    maximumPrefixBytes: 0,
                    probe: null,
                    observeWorkingSet,
                    cancellationToken).ConfigureAwait(false);
                var matches = pass.Success &&
                    pass.Record.HandleAfter != null &&
                    pass.Record.HandleAfter.EquivalentTo(seal.Signature) &&
                    pass.Record.BytesRead == seal.Length &&
                    string.Equals(pass.Sha256, seal.Sha256, StringComparison.Ordinal);
                return new SealValidationResult(
                    matches,
                    matches ? "success" : pass.Success ? "changed_during_read" : pass.Outcome,
                    matches
                        ? null
                        : pass.Message ?? "Strong pair revalidation produced a different complete hash or signature.",
                    new[] { pass.Record });
            }
            catch (OperationCanceledException exception)
            {
                return new SealValidationResult(
                    false,
                    "cancelled",
                    exception.Message,
                    Array.Empty<ReadPassRecord>());
            }
            catch (FileNotFoundException exception)
            {
                return new SealValidationResult(
                    false,
                    "changed_during_read",
                    exception.Message,
                    Array.Empty<ReadPassRecord>());
            }
            catch (DirectoryNotFoundException exception)
            {
                return new SealValidationResult(
                    false,
                    "changed_during_read",
                    exception.Message,
                    Array.Empty<ReadPassRecord>());
            }
            catch (IOException exception)
            {
                return new SealValidationResult(
                    false,
                    "io_error",
                    exception.Message,
                    Array.Empty<ReadPassRecord>());
            }
        }

        try
        {
            var pass = await ReadWeakPassAsync(
                seal.Path,
                3,
                captureContent: false,
                maximumCapturedBytes: 0,
                maximumPrefixBytes: 0,
                probe: null,
                observeWorkingSet,
                cancellationToken).ConfigureAwait(false);
            if (!pass.Success)
            {
                return new SealValidationResult(
                    false,
                    pass.Outcome,
                    pass.Message,
                    new[] { pass.Record });
            }

            var matches = string.Equals(pass.Sha256, seal.Sha256, StringComparison.Ordinal) &&
                pass.Record.BytesRead == seal.Length;
            return new SealValidationResult(
                matches,
                matches ? "success" : "changed_during_read",
                matches ? null : "Weak pair revalidation produced a different complete hash.",
                new[] { pass.Record });
        }
        catch (FileNotFoundException exception)
        {
            return new SealValidationResult(
                false,
                "changed_during_read",
                exception.Message,
                Array.Empty<ReadPassRecord>());
        }
        catch (DirectoryNotFoundException exception)
        {
            return new SealValidationResult(
                false,
                "changed_during_read",
                exception.Message,
                Array.Empty<ReadPassRecord>());
        }
        catch (IOException exception)
        {
            return new SealValidationResult(
                false,
                "io_error",
                exception.Message,
                Array.Empty<ReadPassRecord>());
        }
    }

    private static async Task<StableReadResult> ReadWeakAsync(
        string path,
        StableReadRequest request,
        CancellationToken cancellationToken)
    {
        var passes = new List<ReadPassRecord>(2);
        var quietWait = Stopwatch.StartNew();
        quietWait.Stop();
        try
        {
            var first = await ReadWeakPassAsync(
                path,
                1,
                captureContent: false,
                maximumCapturedBytes: 0,
                maximumPrefixBytes: 0,
                request.Probe,
                request.ObserveWorkingSet,
                cancellationToken).ConfigureAwait(false);
            passes.Add(first.Record);
            if (!first.Success)
            {
                return Failed(first.Outcome, first.Message, passes, 0);
            }

            NotifyPassCompleted(request.Probe, path, 1, first.Sha256!);

            quietWait.Restart();
            await Task.Delay(request.QuietWindowMilliseconds, cancellationToken).ConfigureAwait(false);
            quietWait.Stop();

            var second = await ReadWeakPassAsync(
                path,
                2,
                request.CaptureContent,
                request.MaximumCapturedBytes,
                request.MaximumPrefixBytes,
                request.Probe,
                request.ObserveWorkingSet,
                cancellationToken).ConfigureAwait(false);
            passes.Add(second.Record);
            if (!second.Success || second.Sha256 == null || second.Record.CurrentPathAfter == null)
            {
                return Failed(
                    second.Outcome,
                    second.Message,
                    passes,
                    checked((int)Math.Min(int.MaxValue, quietWait.ElapsedMilliseconds)));
            }

            if (!string.Equals(first.Sha256, second.Sha256, StringComparison.Ordinal) ||
                first.Record.BytesRead != second.Record.BytesRead)
            {
                return Failed(
                    "changed_during_read",
                    "Weak filesystem passes did not produce matching complete hashes.",
                    passes,
                    checked((int)Math.Min(int.MaxValue, quietWait.ElapsedMilliseconds)));
            }

            return new StableReadResult(
                true,
                "success",
                null,
                new FileSeal(
                    path,
                    second.Record.CurrentPathAfter,
                    second.Sha256,
                    second.Record.BytesRead),
                second.Content,
                passes,
                checked((int)Math.Min(int.MaxValue, quietWait.ElapsedMilliseconds)))
            {
                Prefix = second.Prefix ?? Array.Empty<byte>()
            };
        }
        catch (OperationCanceledException exception)
        {
            quietWait.Stop();
            return Failed(
                "cancelled",
                exception.Message,
                passes,
                checked((int)Math.Min(int.MaxValue, quietWait.ElapsedMilliseconds)));
        }
        catch (FileNotFoundException exception)
        {
            return Failed("missing", exception.Message, passes, 0);
        }
        catch (DirectoryNotFoundException exception)
        {
            return Failed("missing", exception.Message, passes, 0);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Failed("access_denied", exception.Message, passes, 0);
        }
        catch (IOException exception)
        {
            return Failed("io_error", exception.Message, passes, 0);
        }
    }

    private static async Task<PassExecution> ReadStrongPassAsync(
        string path,
        int pass,
        bool captureContent,
        int maximumCapturedBytes,
        int maximumPrefixBytes,
        IReadProgressProbe? probe,
        bool observeWorkingSet,
        CancellationToken cancellationToken)
    {
        using var stream = OpenSharedRead(path);
        var handleBefore = WindowsFileIdentity.CaptureHandle(stream.SafeFileHandle);
        var pathBefore = WindowsFileIdentity.CapturePath(path);
        if (!handleBefore.EquivalentTo(pathBefore))
        {
            return PassExecution.Failed(
                pass,
                "changed_during_read",
                "The opened handle did not match the current path before reading.",
                handleBefore,
                null,
                pathBefore,
                null,
                0,
                0,
                observeWorkingSet ? SampleWorkingSet() : 0,
                peakWorkingSetAvailable: observeWorkingSet);
        }

        var streamResult = await HashStreamAsync(
            stream,
            path,
            pass,
            captureContent,
            maximumCapturedBytes,
            maximumPrefixBytes,
            probe,
            observeWorkingSet,
            cancellationToken).ConfigureAwait(false);
        var handleAfter = TryCaptureHandle(stream.SafeFileHandle);
        var pathAfter = TryCaptureStrongPath(path);
        if (!streamResult.Success)
        {
            return PassExecution.Failed(
                pass,
                streamResult.Outcome,
                streamResult.Message,
                handleBefore,
                handleAfter,
                pathBefore,
                pathAfter,
                streamResult.BytesRead,
                streamResult.ElapsedMicroseconds,
                streamResult.PeakWorkingSetBytes);
        }

        if (handleAfter == null || pathAfter == null ||
            !handleBefore.EquivalentTo(handleAfter) ||
            !pathBefore.EquivalentTo(pathAfter) ||
            !handleAfter.EquivalentTo(pathAfter) ||
            streamResult.BytesRead != handleBefore.Length ||
            streamResult.BytesRead != handleAfter.Length)
        {
            return PassExecution.Failed(
                pass,
                "changed_during_read",
                "The handle or current-path signature changed during the read.",
                handleBefore,
                handleAfter,
                pathBefore,
                pathAfter,
                streamResult.BytesRead,
                streamResult.ElapsedMicroseconds,
                streamResult.PeakWorkingSetBytes,
                streamResult.Sha256);
        }

        return PassExecution.Passed(
            pass,
            streamResult.BytesRead,
            streamResult.Sha256!,
            streamResult.Content,
            streamResult.Prefix,
            handleBefore,
            handleAfter,
            pathBefore,
            pathAfter,
            streamResult.ElapsedMicroseconds,
            streamResult.PeakWorkingSetBytes);
    }

    private static async Task<PassExecution> ReadWeakPassAsync(
        string path,
        int pass,
        bool captureContent,
        int maximumCapturedBytes,
        int maximumPrefixBytes,
        IReadProgressProbe? probe,
        bool observeWorkingSet,
        CancellationToken cancellationToken)
    {
        using var stream = OpenSharedRead(path);
        var pathBefore = WindowsFileIdentity.CaptureWeakPath(path);
        var streamResult = await HashStreamAsync(
            stream,
            path,
            pass,
            captureContent,
            maximumCapturedBytes,
            maximumPrefixBytes,
            probe,
            observeWorkingSet,
            cancellationToken).ConfigureAwait(false);
        var pathAfter = TryCaptureWeakPath(path);
        if (!streamResult.Success)
        {
            return PassExecution.Failed(
                pass,
                streamResult.Outcome,
                streamResult.Message,
                null,
                null,
                pathBefore,
                pathAfter,
                streamResult.BytesRead,
                streamResult.ElapsedMicroseconds,
                streamResult.PeakWorkingSetBytes);
        }

        if (pathAfter == null || !pathBefore.EquivalentTo(pathAfter))
        {
            return PassExecution.Failed(
                pass,
                "changed_during_read",
                "Weak path metadata changed during a complete hash pass.",
                null,
                null,
                pathBefore,
                pathAfter,
                streamResult.BytesRead,
                streamResult.ElapsedMicroseconds,
                streamResult.PeakWorkingSetBytes,
                streamResult.Sha256);
        }

        if (streamResult.BytesRead != pathBefore.Length ||
            streamResult.BytesRead != pathAfter.Length)
        {
            return PassExecution.Failed(
                pass,
                "incomplete_read",
                "The complete hash did not cover the signature length.",
                null,
                null,
                pathBefore,
                pathAfter,
                streamResult.BytesRead,
                streamResult.ElapsedMicroseconds,
                streamResult.PeakWorkingSetBytes,
                streamResult.Sha256);
        }

        return PassExecution.Passed(
            pass,
            streamResult.BytesRead,
            streamResult.Sha256!,
            streamResult.Content,
            streamResult.Prefix,
            null,
            null,
            pathBefore,
            pathAfter,
            streamResult.ElapsedMicroseconds,
            streamResult.PeakWorkingSetBytes);
    }

    private static async Task<StreamHashResult> HashStreamAsync(
        FileStream stream,
        string path,
        int pass,
        bool captureContent,
        int maximumCapturedBytes,
        int maximumPrefixBytes,
        IReadProgressProbe? probe,
        bool observeWorkingSet,
        CancellationToken cancellationToken)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var content = captureContent ? new MemoryStream() : null;
        var prefixCapacity = checked((int)Math.Min(
            maximumPrefixBytes,
            Math.Max(0L, stream.Length)));
        var prefix = prefixCapacity == 0 ? Array.Empty<byte>() : new byte[prefixCapacity];
        var prefixBytes = 0;
        var bytesRead = 0L;
        var reads = 0;
        var peakWorkingSet = observeWorkingSet ? SampleWorkingSet() : 0;
        var stopwatch = Stopwatch.StartNew();
        try
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var count = await stream.ReadAsync(
                    buffer.AsMemory(0, BufferSize),
                    cancellationToken).ConfigureAwait(false);
                if (count == 0)
                {
                    break;
                }

                hash.AppendData(buffer, 0, count);
                bytesRead = checked(bytesRead + count);
                if (prefixBytes < prefix.Length)
                {
                    var prefixCount = Math.Min(count, prefix.Length - prefixBytes);
                    Buffer.BlockCopy(buffer, 0, prefix, prefixBytes, prefixCount);
                    prefixBytes += prefixCount;
                }

                if (content != null)
                {
                    if (bytesRead > maximumCapturedBytes)
                    {
                        throw new StableReaderException(
                            "capture_limit_exceeded",
                            $"Captured content exceeded {maximumCapturedBytes} bytes.");
                    }

                    content.Write(buffer, 0, count);
                }

                if (probe != null)
                {
                    try
                    {
                        probe.OnBytesRead(path, pass, bytesRead);
                    }
                    catch (Exception exception)
                    {
                        throw new ProbeExecutionException(path, pass, exception);
                    }
                }
                cancellationToken.ThrowIfCancellationRequested();
                reads++;
                if ((reads & 15) == 0)
                {
                    if (observeWorkingSet)
                    {
                        peakWorkingSet = Math.Max(peakWorkingSet, SampleWorkingSet());
                    }
                }
            }

            if (observeWorkingSet)
            {
                peakWorkingSet = Math.Max(peakWorkingSet, SampleWorkingSet());
            }
            stopwatch.Stop();
            return StreamHashResult.Passed(
                bytesRead,
                Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant(),
                content?.ToArray(),
                prefix,
                ToMicroseconds(stopwatch.ElapsedTicks),
                peakWorkingSet,
                observeWorkingSet);
        }
        catch (OperationCanceledException exception)
        {
            stopwatch.Stop();
            return StreamHashResult.Failed(
                "cancelled",
                exception.Message,
                bytesRead,
                ToMicroseconds(stopwatch.ElapsedTicks),
                peakWorkingSet,
                observeWorkingSet);
        }
        catch (StableReaderException exception)
        {
            stopwatch.Stop();
            return StreamHashResult.Failed(
                exception.Code,
                exception.Message,
                bytesRead,
                ToMicroseconds(stopwatch.ElapsedTicks),
                peakWorkingSet,
                observeWorkingSet);
        }
        catch (IOException exception)
        {
            stopwatch.Stop();
            return StreamHashResult.Failed(
                "io_error",
                exception.Message,
                bytesRead,
                ToMicroseconds(stopwatch.ElapsedTicks),
                peakWorkingSet,
                observeWorkingSet);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }

    private static FileStream OpenSharedRead(string path)
    {
        return new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            BufferSize,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
    }

    private static void NotifyPassCompleted(
        IReadProgressProbe? probe,
        string path,
        int pass,
        string sha256)
    {
        if (probe == null)
        {
            return;
        }

        try
        {
            probe.OnPassCompleted(path, pass, sha256);
        }
        catch (Exception exception)
        {
            throw new ProbeExecutionException(path, pass, exception);
        }
    }

    private static FileSignature? TryCaptureHandle(Microsoft.Win32.SafeHandles.SafeFileHandle handle)
    {
        try
        {
            return WindowsFileIdentity.CaptureHandle(handle);
        }
        catch (WeakIdentityUnavailableException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (Win32Exception)
        {
            return null;
        }
    }

    private static FileSignature? TryCaptureStrongPath(string path)
    {
        try
        {
            return WindowsFileIdentity.CapturePath(path);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (Win32Exception)
        {
            return null;
        }
    }

    private static FileSignature? TryCaptureWeakPath(string path)
    {
        try
        {
            return WindowsFileIdentity.CaptureWeakPath(path);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    private static StableReadResult Failed(
        string outcome,
        string? message,
        IReadOnlyList<ReadPassRecord> passes,
        int quietWaitMilliseconds)
    {
        return new StableReadResult(
            false,
            outcome,
            message,
            null,
            null,
            passes,
            quietWaitMilliseconds);
    }

    private static long SampleWorkingSet()
    {
        return Process.GetCurrentProcess().WorkingSet64;
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return checked(elapsedTicks * 1_000_000L / Stopwatch.Frequency);
    }

    private sealed record PassExecution(
        bool Success,
        string Outcome,
        string? Message,
        string? Sha256,
        byte[]? Content,
        byte[]? Prefix,
        ReadPassRecord Record)
    {
        public static PassExecution Passed(
            int pass,
            long bytesRead,
            string sha256,
            byte[]? content,
            byte[]? prefix,
            FileSignature? handleBefore,
            FileSignature? handleAfter,
            FileSignature? pathBefore,
            FileSignature? pathAfter,
            long elapsedMicroseconds,
            long peakWorkingSetBytes,
            bool peakWorkingSetAvailable = true)
        {
            return new PassExecution(
                true,
                "success",
                null,
                sha256,
                content,
                prefix,
                new ReadPassRecord(
                    pass,
                    "success",
                    bytesRead,
                    sha256,
                    handleBefore,
                    handleAfter,
                    pathBefore,
                    pathAfter,
                    elapsedMicroseconds,
                    peakWorkingSetBytes,
                    peakWorkingSetAvailable));
        }

        public static PassExecution Failed(
            int pass,
            string outcome,
            string? message,
            FileSignature? handleBefore,
            FileSignature? handleAfter,
            FileSignature? pathBefore,
            FileSignature? pathAfter,
            long bytesRead,
            long elapsedMicroseconds,
            long peakWorkingSetBytes,
            string? sha256 = null,
            bool peakWorkingSetAvailable = true)
        {
            return new PassExecution(
                false,
                outcome,
                message,
                sha256,
                null,
                null,
                new ReadPassRecord(
                    pass,
                    outcome,
                    bytesRead,
                    sha256,
                    handleBefore,
                    handleAfter,
                    pathBefore,
                    pathAfter,
                    elapsedMicroseconds,
                    peakWorkingSetBytes,
                    peakWorkingSetAvailable));
        }
    }

    private sealed record StreamHashResult(
        bool Success,
        string Outcome,
        string? Message,
        long BytesRead,
        string? Sha256,
        byte[]? Content,
        byte[]? Prefix,
        long ElapsedMicroseconds,
        long PeakWorkingSetBytes,
        bool PeakWorkingSetAvailable)
    {
        public static StreamHashResult Passed(
            long bytesRead,
            string sha256,
            byte[]? content,
            byte[]? prefix,
            long elapsedMicroseconds,
            long peakWorkingSetBytes,
            bool peakWorkingSetAvailable)
        {
            return new StreamHashResult(
                true,
                "success",
                null,
                bytesRead,
                sha256,
                content,
                prefix,
                elapsedMicroseconds,
                peakWorkingSetBytes,
                peakWorkingSetAvailable);
        }

        public static StreamHashResult Failed(
            string outcome,
            string message,
            long bytesRead,
            long elapsedMicroseconds,
            long peakWorkingSetBytes,
            bool peakWorkingSetAvailable)
        {
            return new StreamHashResult(
                false,
                outcome,
                message,
                bytesRead,
                null,
                null,
                null,
                elapsedMicroseconds,
                peakWorkingSetBytes,
                peakWorkingSetAvailable);
        }
    }
}

internal sealed class StrongFileIdentityLease : IDisposable
{
    private readonly FileStream stream;
    private bool disposed;

    internal StrongFileIdentityLease(string path, FileStream stream, FileSignature signature)
    {
        Path = path;
        this.stream = stream;
        Signature = signature;
    }

    public string Path { get; }

    public FileSignature Signature { get; }

    // Borrowed by the bounded Manifest acquisition; the lease remains the owner.
    public FileStream ContentStream
    {
        get
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return stream;
        }
    }

    public FileSignature Validate(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        var handle = WindowsFileIdentity.CaptureHandle(stream.SafeFileHandle);
        var currentPath = WindowsFileIdentity.CapturePath(Path);
        if (!Signature.EquivalentTo(handle) || !handle.EquivalentTo(currentPath) ||
            handle.DeletePending)
        {
            throw new StableReaderException(
                "changed_during_identity_capture",
                "The strong file identity changed before final validation.");
        }

        return handle;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        stream.Dispose();
    }
}
