using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.ProjectService;

internal static class ProjectServiceJson
{
    public static readonly JsonSerializerOptions CanonicalOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) }
    };
}

internal sealed class BoundedJsonlReader<T> : IDisposable
    where T : class
{
    private const int ReadBufferBytes = 16 * 1024;

    private readonly FileStream stream;
    private readonly byte[] readBuffer = new byte[ReadBufferBytes];
    private readonly byte[] recordBuffer;
    private int readOffset;
    private int readLength;
    private int recordLength;
    private bool disposed;

    public BoundedJsonlReader(string path, int maximumRecordBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (maximumRecordBytes < 1024)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumRecordBytes));
        }

        stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            ReadBufferBytes,
            FileOptions.SequentialScan);
        recordBuffer = new byte[maximumRecordBytes];
    }

    public bool TryRead(out T? record)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        recordLength = 0;
        while (true)
        {
            if (readOffset == readLength && !Fill())
            {
                if (recordLength != 0)
                {
                    throw new ProjectServiceContractException(
                        "manifest_jsonl_missing_final_newline",
                        "Canonical JSONL records must end with LF.");
                }

                record = null;
                return false;
            }

            var unread = readBuffer.AsSpan(readOffset, readLength - readOffset);
            var newlineOffset = unread.IndexOf((byte)'\n');
            if (newlineOffset < 0)
            {
                Append(unread);
                readOffset = readLength;
                continue;
            }

            Append(unread[..newlineOffset]);
            readOffset += newlineOffset + 1;
            if (recordLength == 0 || recordBuffer[recordLength - 1] == (byte)'\r')
            {
                throw new ProjectServiceContractException(
                    "manifest_jsonl_noncanonical_line",
                    "Canonical JSONL records must be non-empty and LF terminated.");
            }

            try
            {
                record = JsonSerializer.Deserialize<T>(
                    recordBuffer.AsSpan(0, recordLength),
                    ProjectServiceJson.CanonicalOptions);
            }
            catch (JsonException exception)
            {
                throw new ProjectServiceContractException(
                    "manifest_jsonl_invalid",
                    "Manifest JSONL contains an invalid record.",
                    exception);
            }

            if (record == null)
            {
                throw new ProjectServiceContractException(
                    "manifest_jsonl_null_record",
                    "Manifest JSONL cannot contain null records.");
            }

            return true;
        }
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

    private bool Fill()
    {
        readOffset = 0;
        readLength = stream.Read(readBuffer, 0, readBuffer.Length);
        return readLength != 0;
    }

    private void Append(ReadOnlySpan<byte> bytes)
    {
        if (recordLength + bytes.Length > recordBuffer.Length)
        {
            throw new ProjectServiceContractException(
                "manifest_jsonl_record_too_large",
                $"Manifest JSONL record exceeds {recordBuffer.Length} UTF-8 bytes.");
        }

        bytes.CopyTo(recordBuffer.AsSpan(recordLength));
        recordLength += bytes.Length;
    }
}

internal sealed class BoundedJsonlWriter<T> : IDisposable
    where T : class
{
    private readonly FileStream stream;
    private readonly int maximumRecordBytes;
    private bool disposed;

    public BoundedJsonlWriter(string path, int maximumRecordBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (maximumRecordBytes < 1024)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumRecordBytes));
        }

        stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            16 * 1024,
            FileOptions.SequentialScan);
        this.maximumRecordBytes = maximumRecordBytes;
    }

    public void Write(T record)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        ArgumentNullException.ThrowIfNull(record);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(
            record,
            ProjectServiceJson.CanonicalOptions);
        if (bytes.Length > maximumRecordBytes)
        {
            throw new ProjectServiceContractException(
                "manifest_jsonl_record_too_large",
                $"Manifest JSONL record exceeds {maximumRecordBytes} UTF-8 bytes.");
        }

        stream.Write(bytes);
        stream.WriteByte((byte)'\n');
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        stream.Flush(flushToDisk: true);
        stream.Dispose();
    }
}

internal sealed record ExternalSortOptions(
    int MaximumChunkRecords,
    int MaximumMergeFanIn,
    int MaximumRecordBytes)
{
    public void Validate()
    {
        if (MaximumChunkRecords <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaximumChunkRecords));
        }

        if (MaximumMergeFanIn is < 2 or > 32)
        {
            throw new ArgumentOutOfRangeException(nameof(MaximumMergeFanIn));
        }

        if (MaximumRecordBytes is < 1024 or > 1024 * 1024)
        {
            throw new ArgumentOutOfRangeException(nameof(MaximumRecordBytes));
        }
    }
}

internal sealed record ExternalSortMetrics(
    long InputRecords,
    int InitialRunCount,
    int MergePasses,
    int MaximumChunkRecordsObserved,
    int MaximumMergeReadersObserved);

internal static class BoundedExternalJsonlSorter
{
    public static ExternalSortMetrics Sort<T>(
        IEnumerable<T> source,
        string outputPath,
        string workRoot,
        ExternalSortOptions options,
        IComparer<T> comparer,
        Action<T> validate,
        Action<T, T>? validateAdjacent = null)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(workRoot);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(comparer);
        ArgumentNullException.ThrowIfNull(validate);
        options.Validate();
        if (File.Exists(outputPath) || Directory.Exists(outputPath))
        {
            throw new ProjectServiceContractException(
                "manifest_sort_output_exists",
                $"External sort output already exists: {outputPath}");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? throw new ArgumentException(
            "External sort output requires a parent directory.",
            nameof(outputPath)));
        if (Directory.Exists(workRoot) && Directory.EnumerateFileSystemEntries(workRoot).Any())
        {
            throw new ProjectServiceContractException(
                "manifest_sort_work_not_empty",
                $"External sort work directory is not empty: {workRoot}");
        }

        Directory.CreateDirectory(workRoot);
        var createdFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var runs = new List<string>();
            var chunk = new List<T>(options.MaximumChunkRecords);
            long inputRecords = 0;
            var maximumChunk = 0;
            foreach (var record in source)
            {
                validate(record);
                chunk.Add(record);
                inputRecords++;
                maximumChunk = Math.Max(maximumChunk, chunk.Count);
                if (chunk.Count == options.MaximumChunkRecords)
                {
                    runs.Add(WriteRun(
                        chunk,
                        workRoot,
                        pass: 0,
                        runIndex: runs.Count,
                        options,
                        comparer,
                        validateAdjacent,
                        createdFiles));
                    chunk.Clear();
                }
            }

            if (chunk.Count != 0)
            {
                runs.Add(WriteRun(
                    chunk,
                    workRoot,
                    pass: 0,
                    runIndex: runs.Count,
                    options,
                    comparer,
                    validateAdjacent,
                    createdFiles));
            }

            var initialRunCount = runs.Count;
            var mergePasses = 0;
            var maximumReaders = initialRunCount == 0 ? 0 : 1;
            if (runs.Count == 0)
            {
                using var empty = new FileStream(
                    outputPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None);
            }
            else
            {
                while (runs.Count > 1)
                {
                    mergePasses++;
                    var nextRuns = new List<string>();
                    for (var offset = 0; offset < runs.Count; offset += options.MaximumMergeFanIn)
                    {
                        var group = runs
                            .Skip(offset)
                            .Take(options.MaximumMergeFanIn)
                            .ToArray();
                        maximumReaders = Math.Max(maximumReaders, group.Length);
                        var mergedPath = Path.Combine(
                            workRoot,
                            $"run-p{mergePasses:D3}-r{nextRuns.Count:D6}.jsonl");
                        createdFiles.Add(mergedPath);
                        MergeRuns(
                            group,
                            mergedPath,
                            options,
                            comparer,
                            validateAdjacent);
                        foreach (var input in group)
                        {
                            File.Delete(input);
                            createdFiles.Remove(input);
                        }

                        nextRuns.Add(mergedPath);
                    }

                    runs = nextRuns;
                }

                File.Move(runs[0], outputPath);
                createdFiles.Remove(runs[0]);
            }

            RemoveEmptyDirectory(workRoot);
            return new ExternalSortMetrics(
                inputRecords,
                initialRunCount,
                mergePasses,
                maximumChunk,
                maximumReaders);
        }
        catch
        {
            foreach (var path in createdFiles)
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }

            RemoveEmptyDirectory(workRoot);
            throw;
        }
    }

    public static IEnumerable<T> Read<T>(string path, int maximumRecordBytes)
        where T : class
    {
        using var reader = new BoundedJsonlReader<T>(path, maximumRecordBytes);
        while (reader.TryRead(out var record))
        {
            yield return record!;
        }
    }

    public static string ComputeSha256(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            64 * 1024,
            FileOptions.SequentialScan);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static string WriteRun<T>(
        List<T> chunk,
        string workRoot,
        int pass,
        int runIndex,
        ExternalSortOptions options,
        IComparer<T> comparer,
        Action<T, T>? validateAdjacent,
        ISet<string> createdFiles)
        where T : class
    {
        chunk.Sort(comparer);
        ValidateAdjacent(chunk, validateAdjacent);
        var path = Path.Combine(workRoot, $"run-p{pass:D3}-r{runIndex:D6}.jsonl");
        createdFiles.Add(path);
        using (var writer = new BoundedJsonlWriter<T>(path, options.MaximumRecordBytes))
        {
            foreach (var record in chunk)
            {
                writer.Write(record);
            }
        }

        return path;
    }

    private static void MergeRuns<T>(
        IReadOnlyList<string> inputPaths,
        string outputPath,
        ExternalSortOptions options,
        IComparer<T> comparer,
        Action<T, T>? validateAdjacent)
        where T : class
    {
        var readers = inputPaths
            .Select(path => new BoundedJsonlReader<T>(path, options.MaximumRecordBytes))
            .ToArray();
        try
        {
            var queue = new PriorityQueue<MergeItem<T>, MergeItem<T>>(
                new MergeItemComparer<T>(comparer));
            for (var index = 0; index < readers.Length; index++)
            {
                if (readers[index].TryRead(out var record))
                {
                    var item = new MergeItem<T>(record!, index);
                    queue.Enqueue(item, item);
                }
            }

            using var writer = new BoundedJsonlWriter<T>(
                outputPath,
                options.MaximumRecordBytes);
            T? previous = null;
            while (queue.TryDequeue(out var item, out _))
            {
                if (previous != null)
                {
                    validateAdjacent?.Invoke(previous, item.Record);
                }

                writer.Write(item.Record);
                previous = item.Record;
                if (readers[item.ReaderIndex].TryRead(out var next))
                {
                    var nextItem = new MergeItem<T>(next!, item.ReaderIndex);
                    queue.Enqueue(nextItem, nextItem);
                }
            }
        }
        finally
        {
            foreach (var reader in readers)
            {
                reader.Dispose();
            }
        }
    }

    private static void ValidateAdjacent<T>(
        IReadOnlyList<T> records,
        Action<T, T>? validateAdjacent)
    {
        if (validateAdjacent == null)
        {
            return;
        }

        for (var index = 1; index < records.Count; index++)
        {
            validateAdjacent(records[index - 1], records[index]);
        }
    }

    private static void RemoveEmptyDirectory(string path)
    {
        if (Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any())
        {
            Directory.Delete(path);
        }
    }

    private sealed record MergeItem<T>(T Record, int ReaderIndex)
        where T : class;

    private sealed class MergeItemComparer<T> : IComparer<MergeItem<T>>
        where T : class
    {
        private readonly IComparer<T> comparer;

        public MergeItemComparer(IComparer<T> comparer)
        {
            this.comparer = comparer;
        }

        public int Compare(MergeItem<T>? left, MergeItem<T>? right)
        {
            if (ReferenceEquals(left, right))
            {
                return 0;
            }

            if (left == null)
            {
                return -1;
            }

            if (right == null)
            {
                return 1;
            }

            var result = comparer.Compare(left.Record, right.Record);
            return result != 0 ? result : left.ReaderIndex.CompareTo(right.ReaderIndex);
        }
    }
}
