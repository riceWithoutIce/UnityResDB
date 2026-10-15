namespace Rice.UnityResDB.StableReader;

internal static class YamlResourceCostExperiment
{
    public static bool LegacyReaderWorkingSetSampling { get; set; }

    public static bool LegacyCompletionBuffer { get; set; }
}

internal enum FileIdentityStrength
{
    Strong,
    Weak
}

internal sealed record FileSignature(
    FileIdentityStrength Strength,
    ulong? VolumeSerialNumber,
    string? FileId,
    long Length,
    long CreationTimeUtcTicks,
    long LastWriteTimeUtcTicks,
    long ChangeTimeUtcTicks,
    bool DeletePending)
{
    public bool EquivalentTo(FileSignature? other)
    {
        if (other == null || Strength != other.Strength || Length != other.Length ||
            CreationTimeUtcTicks != other.CreationTimeUtcTicks ||
            LastWriteTimeUtcTicks != other.LastWriteTimeUtcTicks ||
            ChangeTimeUtcTicks != other.ChangeTimeUtcTicks ||
            DeletePending != other.DeletePending)
        {
            return false;
        }

        return Strength == FileIdentityStrength.Weak ||
            (VolumeSerialNumber == other.VolumeSerialNumber &&
             string.Equals(FileId, other.FileId, StringComparison.Ordinal));
    }
}

internal sealed record FileSeal(
    string Path,
    FileSignature Signature,
    string Sha256,
    long Length);

internal sealed record ReadPassRecord(
    int Pass,
    string Outcome,
    long BytesRead,
    string? Sha256,
    FileSignature? HandleBefore,
    FileSignature? HandleAfter,
    FileSignature? CurrentPathBefore,
    FileSignature? CurrentPathAfter,
    long ElapsedMicroseconds,
    long PeakWorkingSetBytes,
    bool PeakWorkingSetAvailable = true);

internal sealed record StableReadResult(
    bool Success,
    string Outcome,
    string? Message,
    FileSeal? Seal,
    byte[]? Content,
    IReadOnlyList<ReadPassRecord> Passes,
    int QuietWaitMilliseconds)
{
    public byte[] Prefix { get; init; } = Array.Empty<byte>();

    public string IdentityReason { get; init; } = "unknown";

    public long BytesRead => Passes.Sum(value => value.BytesRead);

    public int HashPasses => Passes.Count(value => value.Sha256 != null);

    public long PeakWorkingSetBytes => Passes.Count == 0
        ? 0
        : Passes.Max(value => value.PeakWorkingSetBytes);

    public bool PeakWorkingSetAvailable => Passes.Any(value => value.PeakWorkingSetAvailable);
}

internal sealed record SealValidationResult(
    bool Success,
    string Outcome,
    string? Message,
    IReadOnlyList<ReadPassRecord> Passes)
{
    public long BytesRead => Passes.Sum(value => value.BytesRead);

    public int HashPasses => Passes.Count(value => value.Sha256 != null);

    public long PeakWorkingSetBytes => Passes.Count == 0
        ? 0
        : Passes.Max(value => value.PeakWorkingSetBytes);

    public bool PeakWorkingSetAvailable => Passes.Any(value => value.PeakWorkingSetAvailable);
}

internal sealed record LockedSourceTextRequest(
    string Path,
    long ExpectedLength,
    string? ExpectedSha256,
    bool ForceWeakIdentity,
    IReadProgressProbe? Probe,
    bool ObserveWorkingSet = true);

internal sealed record LockedSourceTextCompletion(
    bool Success,
    string Outcome,
    string? Message,
    FileSeal? Seal,
    long BytesRead,
    string? Sha256,
    FileSignature? HandleBefore,
    FileSignature? HandleAfter,
    FileSignature? PathBefore,
    FileSignature? PathAfter,
    long ElapsedMicroseconds,
    long PeakWorkingSetBytes,
    bool PeakWorkingSetAvailable = true);

internal interface IReadProgressProbe
{
    void OnBytesRead(string path, int pass, long bytesRead);

    void OnPassCompleted(string path, int pass, string sha256)
    {
    }
}

internal sealed class DelegateReadProgressProbe : IReadProgressProbe
{
    private readonly Func<int, bool> passPredicate;
    private readonly long triggerBytes;
    private readonly Action action;
    private readonly HashSet<int> triggeredPasses = new();

    public DelegateReadProgressProbe(
        long triggerBytes,
        Func<int, bool> passPredicate,
        Action action)
    {
        this.triggerBytes = triggerBytes;
        this.passPredicate = passPredicate;
        this.action = action;
    }

    public void OnBytesRead(string path, int pass, long bytesRead)
    {
        if (bytesRead < triggerBytes || !passPredicate(pass) || !triggeredPasses.Add(pass))
        {
            return;
        }

        action();
    }
}

internal sealed class DelegatePassCompletionProbe : IReadProgressProbe
{
    private readonly Func<int, bool> passPredicate;
    private readonly Action action;
    private readonly HashSet<int> triggeredPasses = new();

    public DelegatePassCompletionProbe(Func<int, bool> passPredicate, Action action)
    {
        this.passPredicate = passPredicate;
        this.action = action;
    }

    public void OnBytesRead(string path, int pass, long bytesRead)
    {
    }

    public void OnPassCompleted(string path, int pass, string sha256)
    {
        if (passPredicate(pass) && triggeredPasses.Add(pass))
        {
            action();
        }
    }
}

internal sealed record StableReadRequest(
    bool CaptureContent,
    bool ForceWeakIdentity,
    int QuietWindowMilliseconds,
    int MaximumCapturedBytes,
    IReadProgressProbe? Probe,
    int MaximumPrefixBytes = 0,
    bool ObserveWorkingSet = true);

internal sealed class StableReaderException : Exception
{
    public StableReaderException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

internal sealed class WeakIdentityUnavailableException : Exception
{
    public WeakIdentityUnavailableException(string message)
        : base(message)
    {
    }
}

internal sealed class ProbeExecutionException : Exception
{
    public ProbeExecutionException(string path, int pass, Exception innerException)
        : base($"Fixture mutation probe failed for '{path}' pass {pass}.", innerException)
    {
    }
}
