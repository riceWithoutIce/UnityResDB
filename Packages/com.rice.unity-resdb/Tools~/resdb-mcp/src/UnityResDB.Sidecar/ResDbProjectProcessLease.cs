namespace Rice.UnityResDB.Sidecar;

internal sealed class ResDbProjectProcessLease : IDisposable
{
    private const string LeasePrefix = "Local\\Rice.UnityResDB.Mcp.";

    private Semaphore? semaphore;
    private bool acquired;

    private ResDbProjectProcessLease(Semaphore semaphore)
    {
        this.semaphore = semaphore;
        acquired = true;
    }

    public static ResDbProjectProcessLease Acquire(ProjectContext project)
    {
        ArgumentNullException.ThrowIfNull(project);
        var semaphore = new Semaphore(
            initialCount: 1,
            maximumCount: 1,
            name: LeasePrefix + project.Settings.InstanceId);
        try
        {
            if (!semaphore.WaitOne(0))
            {
                throw new InvalidOperationException(
                    "project_mcp_already_running: This Unity project already has an active " +
                    "Unity ResDB MCP process. Close that Codex session before starting another.");
            }

            return new ResDbProjectProcessLease(semaphore);
        }
        catch
        {
            semaphore.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        var owned = Interlocked.Exchange(ref semaphore, null);
        if (owned == null)
        {
            return;
        }

        if (acquired)
        {
            acquired = false;
            owned.Release();
        }

        owned.Dispose();
    }
}
