using System.Text.Json;

namespace RiceWithoutIce.ResDb.Scanner;

/// <summary>Stores the raw GUID read from each current meta file and its filesystem fingerprint.</summary>
internal sealed class MetaGuidCache
{
    private const int SchemaVersion = 2;
    private readonly string? path;
    private readonly Dictionary<string, Entry> previous;
    private readonly Dictionary<string, Entry> current = new(StringComparer.Ordinal);
    private readonly string status;
    private int hits;
    private int misses;
    private bool saved;

    private MetaGuidCache(string? path, string status, Dictionary<string, Entry>? entries = null)
    {
        this.path = path;
        this.status = status;
        previous = entries ?? new Dictionary<string, Entry>(StringComparer.Ordinal);
    }

    public static MetaGuidCache Load(string cacheDirectory, bool enabled)
    {
        if (!enabled)
        {
            return new MetaGuidCache(null, "Bypassed");
        }

        string path = Path.Combine(cacheDirectory, "meta-v1.json");
        try
        {
            using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            Snapshot? snapshot = JsonSerializer.Deserialize<Snapshot>(stream, JsonDefaults.Options);
            if (snapshot?.Version != SchemaVersion || snapshot.Entries == null
                || snapshot.Entries.Values.Any(entry => entry.PhysicalRoot == null || entry.SidecarExtension == null || entry.RawGuid == null))
            {
                return new MetaGuidCache(path, "Invalid");
            }

            return new MetaGuidCache(path, "Warm", snapshot.Entries);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return new MetaGuidCache(path, "Cold");
        }
        catch (JsonException)
        {
            return new MetaGuidCache(path, "Invalid");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new MetaGuidCache(path, "Unavailable");
        }
    }

    public string ReadGuid(string logicalPath, string physicalRoot, string physicalPath, FileStamp? stamp, Func<string, string> readFromDisk)
    {
        string sidecarExtension = physicalPath[^5..];
        if (stamp.HasValue && previous.TryGetValue(logicalPath, out Entry entry) && entry.PhysicalRoot == physicalRoot
            && entry.SidecarExtension == sidecarExtension && entry.Stamp == stamp)
        {
            hits++;
            current[logicalPath] = entry;
            return entry.RawGuid;
        }

        misses++;
        string guid = readFromDisk(physicalPath);
        if (path != null && stamp.HasValue)
        {
            current[logicalPath] = new Entry(physicalRoot, sidecarExtension, stamp.Value, guid);
        }

        return guid;
    }

    public void Save()
    {
        if (path == null || (status == "Warm" && misses == 0 && current.Count == previous.Count))
        {
            return;
        }

        // Unique temporary files allow simultaneous scans. Every future scan rechecks the disk snapshot.
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using (FileStream stream = new(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, new Snapshot(SchemaVersion, current), JsonDefaults.Options);
            }

            File.Move(temporary, path, overwrite: true);
            saved = true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            try
            {
                File.Delete(temporary);
            }
            catch (Exception cleanupException) when (cleanupException is IOException or UnauthorizedAccessException)
            {
                // A cache write or cleanup failure cannot invalidate a completed scan.
            }
        }
    }

    public Statistics GetStatistics() => new(status, hits, misses, saved);

    public Dictionary<string, string> GetAssetCandidates(Func<string, bool> includeExtension)
    {
        Dictionary<string, string> candidates = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> ambiguous = new(StringComparer.OrdinalIgnoreCase);
        foreach ((string path, Entry entry) in previous)
        {
            if (includeExtension(Path.GetExtension(path)) && GuidRules.IsValid(entry.RawGuid) && !ambiguous.Contains(entry.RawGuid)
                && !candidates.TryAdd(entry.RawGuid, path))
            {
                candidates.Remove(entry.RawGuid);
                ambiguous.Add(entry.RawGuid);
            }
        }

        return candidates;
    }

    internal readonly record struct FileStamp(long Length, long LastWriteTime, long CreationTime, long ChangeTime, long FileId, uint VolumeSerial);
    internal sealed record Statistics(string Status, int Hits, int Misses, bool Saved);
    private readonly record struct Entry(string PhysicalRoot, string SidecarExtension, FileStamp Stamp, string RawGuid);
    private sealed record Snapshot(int Version, Dictionary<string, Entry> Entries);
}
