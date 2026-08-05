namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4SceneProfileV3StorageBlockedException : IOException
{
    public DocumentRangeV4SceneProfileV3StorageBlockedException(string message)
        : base(message)
    {
    }
}

internal sealed class DocumentRangeV4SceneProfileV3StorageGuard
{
    private readonly string generatedStorageRoot;
    private readonly long spillReservationBytes;
    private readonly long fixedHeadroomBytes;
    private readonly Func<string, long> observeAvailableBytes;
    private readonly List<DocumentRangeV4SceneProfileV3StorageReceipt> receipts = new();
    private int sequence;

    public DocumentRangeV4SceneProfileV3StorageGuard(
        string generatedStorageRoot,
        long spillReservationBytes,
        long fixedHeadroomBytes,
        Func<string, long>? observeAvailableBytes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(generatedStorageRoot);
        if (spillReservationBytes <= 0 || fixedHeadroomBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                spillReservationBytes <= 0
                    ? nameof(spillReservationBytes)
                    : nameof(fixedHeadroomBytes));
        }
        this.generatedStorageRoot = Path.GetFullPath(generatedStorageRoot);
        this.spillReservationBytes = spillReservationBytes;
        this.fixedHeadroomBytes = fixedHeadroomBytes;
        this.observeAvailableBytes = observeAvailableBytes ?? ObserveAvailableBytes;
    }

    public IReadOnlyList<DocumentRangeV4SceneProfileV3StorageReceipt> Receipts =>
        receipts.ToArray();

    public DocumentRangeV4SceneProfileV3StorageReceipt Reserve(
        string phase,
        string workloadId,
        long sourceBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phase);
        ArgumentException.ThrowIfNullOrWhiteSpace(workloadId);
        if (sourceBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sourceBytes));
        }
        var available = observeAvailableBytes(generatedStorageRoot);
        var required = checked(sourceBytes + spillReservationBytes + fixedHeadroomBytes);
        var passed = available >= required;
        var receipt = new DocumentRangeV4SceneProfileV3StorageReceipt(
            Interlocked.Increment(ref sequence),
            phase,
            workloadId,
            sourceBytes,
            available,
            SourceReservationBytes: sourceBytes,
            spillReservationBytes,
            fixedHeadroomBytes,
            required,
            passed,
            passed ? null : DocumentRangeV4SceneProfileV3CalibrationCodes.StorageBlocked);
        receipts.Add(receipt);
        if (!passed)
        {
            throw new DocumentRangeV4SceneProfileV3StorageBlockedException(
                $"Generated calibration storage preflight requires {required} bytes, " +
                $"but only {available} bytes are available.");
        }
        return receipt;
    }

    private static long ObserveAvailableBytes(string generatedStorageRoot)
    {
        var volumeRoot = Path.GetPathRoot(generatedStorageRoot) ?? throw new IOException(
            "Generated calibration storage has no rooted volume.");
        return new DriveInfo(volumeRoot).AvailableFreeSpace;
    }
}
