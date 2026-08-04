namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4GeneratedSourceReleaseReceipt(
    string WorkloadId,
    bool SourceCreated,
    bool SourceUnchanged,
    bool MetaUnchanged,
    bool DirectoryReleased,
    string? ErrorCode,
    string? ErrorMessage);

internal sealed class DocumentRangeV4GeneratedSourceLease
{
    private readonly string corpusRoot;
    private readonly string ownedDirectory;
    private bool released;

    private DocumentRangeV4GeneratedSourceLease(
        string corpusRoot,
        string ownedDirectory,
        DocumentRangeV4GeneratedCalibrationSource source)
    {
        this.corpusRoot = corpusRoot;
        this.ownedDirectory = ownedDirectory;
        Source = source;
    }

    public DocumentRangeV4GeneratedCalibrationSource Source { get; }

    public static DocumentRangeV4GeneratedSourceLease Acquire(
        string corpusRoot,
        DocumentRangeV4CalibrationWorkload workload)
    {
        return Acquire(corpusRoot, workload, DocumentRangeV4CalibrationGeneratedData.Create);
    }

    internal static DocumentRangeV4GeneratedSourceLease Acquire(
        string corpusRoot,
        DocumentRangeV4CalibrationWorkload workload,
        Func<string, DocumentRangeV4CalibrationWorkload,
            DocumentRangeV4GeneratedCalibrationSource> factory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(corpusRoot);
        ArgumentNullException.ThrowIfNull(workload);
        ArgumentNullException.ThrowIfNull(factory);
        var root = Path.GetFullPath(corpusRoot)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        Directory.CreateDirectory(root);
        AssertNotReparsePoint(root);
        ValidateSingleSegment(workload.VariantId);
        var owned = Path.GetFullPath(Path.Combine(root, workload.VariantId));
        AssertOwned(root, owned);
        if (Directory.Exists(owned) || File.Exists(owned))
        {
            throw new InvalidOperationException(
                "A generated source lease cannot replace an existing owned path.");
        }

        try
        {
            var source = factory(root, workload);
            if (!string.Equals(
                    Path.GetFullPath(source.DirectoryPath),
                    owned,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "The generated source factory escaped its leased directory.");
            }
            return new DocumentRangeV4GeneratedSourceLease(root, owned, source);
        }
        catch (Exception exception)
        {
            try
            {
                DeleteOwnedDirectory(root, owned);
            }
            catch (Exception cleanupException)
            {
                throw new AggregateException(
                    "Generated source creation and partial cleanup both failed.",
                    exception,
                    cleanupException);
            }
            throw;
        }
    }

    public DocumentRangeV4GeneratedSourceReleaseReceipt Release()
    {
        if (released)
        {
            throw new InvalidOperationException("A generated source lease was released twice.");
        }
        released = true;
        var sourceUnchanged = false;
        var metaUnchanged = false;
        try
        {
            sourceUnchanged = DocumentRangeV4CalibrationGeneratedData.IsSourceUnchanged(Source);
            metaUnchanged = DocumentRangeV4CalibrationGeneratedData.IsMetaUnchanged(Source);
            DeleteOwnedDirectory(corpusRoot, ownedDirectory);
            return new DocumentRangeV4GeneratedSourceReleaseReceipt(
                Source.Workload.VariantId,
                SourceCreated: true,
                sourceUnchanged,
                metaUnchanged,
                DirectoryReleased: !Directory.Exists(ownedDirectory) &&
                    !File.Exists(ownedDirectory),
                ErrorCode: null,
                ErrorMessage: null);
        }
        catch (Exception exception)
        {
            return new DocumentRangeV4GeneratedSourceReleaseReceipt(
                Source.Workload.VariantId,
                SourceCreated: true,
                sourceUnchanged,
                metaUnchanged,
                DirectoryReleased: !Directory.Exists(ownedDirectory) &&
                    !File.Exists(ownedDirectory),
                ErrorCode: "generated_source_release_failed",
                exception.Message);
        }
    }

    internal static void DeleteOwnedDirectory(string corpusRoot, string target)
    {
        var root = Path.GetFullPath(corpusRoot)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var owned = Path.GetFullPath(target);
        AssertOwned(root, owned);
        if (!Directory.Exists(owned))
        {
            if (File.Exists(owned))
            {
                throw new InvalidOperationException(
                    "A generated source cleanup target is not a directory.");
            }
            return;
        }
        AssertNotReparsePoint(owned);
        Directory.Delete(owned, recursive: true);
    }

    private static void ValidateSingleSegment(string value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            value is "." or ".." ||
            value.IndexOfAny(new[]
            {
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar
            }) >= 0 ||
            !string.Equals(Path.GetFileName(value), value, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "A generated source workload id must be one path segment.");
        }
    }

    private static void AssertOwned(string root, string target)
    {
        var prefix = root + Path.DirectorySeparatorChar;
        if (!target.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(target, root, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "A generated source cleanup target escaped its corpus root.");
        }
    }

    private static void AssertNotReparsePoint(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
        {
            throw new InvalidOperationException(
                "A generated source path cannot be a reparse point.");
        }
    }
}
