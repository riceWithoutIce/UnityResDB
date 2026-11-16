#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

internal static class ProjectServiceOwnerReplaceContractTests
{
    public const int ExpectedFixtureCount = 4;

    public static int Run(ProjectServicePaths paths)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Owner replace controls require Windows file-sharing semantics.");
        paths.AssertOwned(paths.RunRoot);
        if (Directory.Exists(paths.RunRoot))
            throw new InvalidOperationException("Owner replace attempt is already occupied.");
        Directory.CreateDirectory(paths.RunRoot);
        var cases = new (string Name, Action Run)[]
        {
            ("first_acquire_retains_exclusive_lease", () => FirstAcquire(paths)),
            ("heartbeats_replace_shared_reader_snapshot", () => SharedHeartbeat(paths)),
            ("dispose_and_reacquire_replace_shared_reader_snapshot", () => SharedDispose(paths)),
            ("non_delete_reader_failure_remains_visible", () => BlockingReader(paths))
        };
        var results = new List<ContractFixtureResult>();
        foreach (var fixture in cases)
        {
            var clock = Stopwatch.StartNew();
            try
            {
                fixture.Run();
                results.Add(new ContractFixtureResult(fixture.Name, true,
                    clock.ElapsedTicks * 1_000_000 / Stopwatch.Frequency, null));
            }
            catch (Exception exception)
            {
                results.Add(new ContractFixtureResult(fixture.Name, false,
                    clock.ElapsedTicks * 1_000_000 / Stopwatch.Frequency, exception.ToString()));
            }
            if (!results[^1].Passed) break;
        }
        File.WriteAllText(Path.Combine(paths.RunRoot, "owner-replace-results.json"),
            JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }) + "\n");
        Console.WriteLine($"Service owner replace fixtures: {results.Count(value => value.Passed)}/{ExpectedFixtureCount}");
        foreach (var result in results.Where(value => !value.Passed))
            Console.Error.WriteLine($"{result.Name}: {result.Difference}");
        return results.Count == ExpectedFixtureCount && results.All(value => value.Passed) ? 0 : 1;
    }

    private static void FirstAcquire(ProjectServicePaths paths)
    {
        var state = paths.CreateCaseRoot("owner-first-acquire");
        var now = DateTimeOffset.UtcNow;
        using var lease = ProjectServiceLease.Acquire(paths, state, "project", "instance", now);
        var owner = Owner(state);
        Require(owner.Schema == "project-service-owner-v1" && owner.ProjectId == "project" &&
            owner.InstanceId == "instance" && owner.ProcessId == Environment.ProcessId &&
            owner.ProcessStartUtcTicks == Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks &&
            owner.LaunchId == lease.Descriptor.LaunchId && owner.HeartbeatSequence == 0 &&
            owner.HeartbeatUtc == now && owner.LeaseState == "active", "Initial owner identity differs.");
        try
        {
            using var unexpected = ProjectServiceLease.Acquire(paths, state, "project", "instance", now);
            throw new InvalidOperationException("A second lease was admitted.");
        }
        catch (ProjectServiceContractException exception) when (exception.Code == "service_lease_unavailable") { }
        NoTemporaryFiles(state);
    }

    private static void SharedHeartbeat(ProjectServicePaths paths)
    {
        var state = paths.CreateCaseRoot("owner-shared-heartbeat");
        var now = DateTimeOffset.UtcNow;
        using var lease = ProjectServiceLease.Acquire(paths, state, "project", "instance", now);
        using var reader = OpenOwner(state, allowDelete: true);
        var original = ReadSnapshot(reader);
        for (var index = 1; index <= 16; index++)
        {
            lease.Heartbeat(now.AddSeconds(index));
            var owner = Owner(state);
            Require(owner.HeartbeatSequence == index && owner.HeartbeatUtc == now.AddSeconds(index) &&
                owner.LaunchId == lease.Descriptor.LaunchId && owner.LeaseState == "active",
                "Heartbeat was not published at the existing owner path.");
            Require(ReadSnapshot(reader) == original, "An already-open reader lost its original complete snapshot.");
            NoTemporaryFiles(state);
        }
    }

    private static void SharedDispose(ProjectServicePaths paths)
    {
        var state = paths.CreateCaseRoot("owner-shared-dispose");
        var now = DateTimeOffset.UtcNow;
        var lease = ProjectServiceLease.Acquire(paths, state, "project", "instance", now);
        using var reader = OpenOwner(state, allowDelete: true);
        var original = ReadSnapshot(reader);
        try { lease.Dispose(); }
        finally { lease.Dispose(); }
        var stopped = Owner(state);
        Require(stopped.LeaseState == "stopped" && stopped.LaunchId == lease.Descriptor.LaunchId &&
            ReadSnapshot(reader) == original, "Dispose did not atomically publish stopped state.");
        using var stoppedReader = OpenOwner(state, allowDelete: true);
        var stoppedSnapshot = ReadSnapshot(stoppedReader);
        using var replacement = ProjectServiceLease.Acquire(paths, state, "project", "instance", now.AddSeconds(1));
        Require(replacement.PreviousOwner == stopped && !replacement.RecoveredStaleOwner &&
            Owner(state).LaunchId != stopped.LaunchId && ReadSnapshot(stoppedReader) == stoppedSnapshot,
            "Reacquisition did not release the prior lock or preserve reader snapshots.");
        NoTemporaryFiles(state);
    }

    private static void BlockingReader(ProjectServicePaths paths)
    {
        var state = paths.CreateCaseRoot("owner-blocking-reader");
        var now = DateTimeOffset.UtcNow;
        using var lease = ProjectServiceLease.Acquire(paths, state, "project", "instance", now);
        var before = File.ReadAllBytes(Path.Combine(state, "service-owner.json"));
        using (var reader = OpenOwner(state, allowDelete: false))
        {
            var failed = false;
            try { lease.Heartbeat(now.AddSeconds(1)); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { failed = true; }
            Require(failed, "An incompatible reader failure was silently accepted.");
            Require(File.ReadAllBytes(Path.Combine(state, "service-owner.json")).AsSpan().SequenceEqual(before),
                "A failed replacement damaged the prior owner snapshot.");
            NoTemporaryFiles(state);
        }
        lease.Heartbeat(now.AddSeconds(2));
        Require(Owner(state).HeartbeatUtc == now.AddSeconds(2), "A closed incompatible reader still blocked publication.");
    }

    private static FileStream OpenOwner(string state, bool allowDelete) => new(
        Path.Combine(state, "service-owner.json"), FileMode.Open, FileAccess.Read,
        FileShare.ReadWrite | (allowDelete ? FileShare.Delete : FileShare.None));

    private static string ReadSnapshot(FileStream stream)
    {
        stream.Position = 0;
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        return reader.ReadToEnd();
    }

    private static ServiceOwnerDescriptor Owner(string state) => ProjectServiceLease.ReadOwner(state)
        ?? throw new InvalidOperationException("Owner snapshot is missing.");

    private static void NoTemporaryFiles(string state) => Require(
        !Directory.EnumerateFiles(state, "service-owner.*.tmp").Any(), "Temporary owner bytes were left behind.");

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
#endif
