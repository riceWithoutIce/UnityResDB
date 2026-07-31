namespace Rice.UnityResDB.Sidecar;

internal static class SidecarResourceLimits
{
    public const int MaximumControlFileBytes = 1024 * 1024;
    public const int MaximumManifestBytes = 1024 * 1024;
    public const int MaximumJsonlRecordBytes = 1024 * 1024;
    public const int MaximumDeltaChainLength = 1024;
}

internal static class SidecarBoundedFile
{
    private const int BufferSize = 64 * 1024;

    public static byte[] ReadAllBytes(
        string path,
        int maximumBytes,
        string description,
        FileShare share = FileShare.Read)
    {
        if (maximumBytes < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumBytes));
        }

        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            share,
            BufferSize,
            FileOptions.SequentialScan);
        if (stream.Length > maximumBytes)
        {
            throw new InvalidDataException(
                description + " exceeds the " + maximumBytes + " byte input limit.");
        }

        var expectedLength = checked((int)stream.Length);
        var bytes = new byte[expectedLength];
        var offset = 0;
        while (offset < bytes.Length)
        {
            var read = stream.Read(bytes, offset, bytes.Length - offset);
            if (read == 0)
            {
                throw new InvalidDataException(description + " changed while it was being read.");
            }

            offset += read;
        }

        if (stream.ReadByte() != -1)
        {
            throw new InvalidDataException(
                description + " changed or exceeded its input limit while it was being read.");
        }

        return bytes;
    }
}
