using System.Text;

namespace Rice.UnityResDB.ProjectService;

internal interface ISourceEpochWorkerCandidateStorage
{
    void Prepare(ProjectServicePaths paths, SourceEpochWorkerPaths workerPaths);

    void VerifyOwnership(ProjectServicePaths paths, SourceEpochWorkerPaths workerPaths);

    void DeleteOwned(ProjectServicePaths paths, SourceEpochWorkerPaths workerPaths);
}

internal sealed class SourceEpochWorkerCandidateStorage :
    ISourceEpochWorkerCandidateStorage
{
    private const int MaximumCleanupEntries = 4096;

    public void Prepare(ProjectServicePaths paths, SourceEpochWorkerPaths workerPaths)
    {
        paths.AssertOwned(workerPaths.CandidateRoot);
        paths.AssertOwned(workerPaths.CandidateMarkerPath);
        if (Directory.Exists(workerPaths.CandidateRoot))
        {
            throw new ProjectServiceContractException(
                "source_epoch_candidate_staging_exists",
                "Fast Worker candidate staging already exists.");
        }

        Directory.CreateDirectory(workerPaths.CandidateRoot);
        using var marker = new FileStream(
            workerPaths.CandidateMarkerPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.Read);
        marker.Write(Encoding.ASCII.GetBytes(SourceEpochWorkerPaths.CandidateMarkerContent));
        marker.Flush(flushToDisk: true);
    }

    public void VerifyOwnership(
        ProjectServicePaths paths,
        SourceEpochWorkerPaths workerPaths)
    {
        paths.AssertOwned(workerPaths.CandidateRoot);
        paths.AssertOwned(workerPaths.CandidateMarkerPath);
        if (!Directory.Exists(workerPaths.CandidateRoot) ||
            !File.Exists(workerPaths.CandidateMarkerPath) ||
            !string.Equals(
                File.ReadAllText(workerPaths.CandidateMarkerPath, Encoding.ASCII),
                SourceEpochWorkerPaths.CandidateMarkerContent,
                StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "source_epoch_candidate_staging_not_owned",
                "Fast Worker could not prove ownership of candidate staging.");
        }

        var pending = new Stack<string>();
        pending.Push(workerPaths.CandidateRoot);
        var entryCount = 0;
        while (pending.Count != 0)
        {
            var directory = pending.Pop();
            paths.AssertOwned(directory);
            foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
            {
                if (++entryCount > MaximumCleanupEntries)
                {
                    throw new ProjectServiceContractException(
                        "source_epoch_candidate_cleanup_limit",
                        "Fast Worker candidate staging exceeds its cleanup entry bound.");
                }

                paths.AssertOwned(entry);
                if ((File.GetAttributes(entry) & FileAttributes.ReparsePoint) != 0)
                {
                    throw new ProjectServiceContractException(
                        "source_epoch_candidate_cleanup_reparse",
                        "Fast Worker candidate staging contains a reparse point.");
                }

                if (Directory.Exists(entry))
                {
                    pending.Push(entry);
                }
            }
        }
    }

    public void DeleteOwned(
        ProjectServicePaths paths,
        SourceEpochWorkerPaths workerPaths)
    {
        VerifyOwnership(paths, workerPaths);
        Directory.Delete(workerPaths.CandidateRoot, recursive: true);
    }
}
