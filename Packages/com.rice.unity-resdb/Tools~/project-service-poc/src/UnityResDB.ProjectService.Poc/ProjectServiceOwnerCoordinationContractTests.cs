#if RESDB_PROVIDER_VALIDATION_HARNESS
using RiceWithoutIce.UnityResDB.Editor;
using System.Diagnostics;
using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

internal static class ProjectServiceOwnerCoordinationContractTests
{
    public static int Run(ProjectServicePaths paths)
    {
        var results = new List<object>();
        var failures = 0;
        var state = paths.CreateCaseRoot("coordinated-owner");
        var path = Path.Combine(state, "service-owner.json");
        void Check(string name, Action action)
        {
            var clock = Stopwatch.StartNew();
            try { action(); results.Add(new { name, passed = true, elapsed_ms = clock.Elapsed.TotalMilliseconds }); }
            catch (Exception error) { failures++; results.Add(new { name, passed = false, error = error.ToString(), elapsed_ms = clock.Elapsed.TotalMilliseconds }); }
        }
        Check("canonical_vectors", () =>
        {
            var vectors = new[] { @"C:\Owner\service-owner.json", @"c:/owner/SERVICE-owner.json", @"\\?\C:\Owner\service-owner.json", @"C:\Owner\a\..\service-owner.json" };
            Require(vectors.Select(UnityResDBOwnerSnapshot.MutexName).Distinct().Count() == 1, "Aliases differ.");
            Require(UnityResDBOwnerSnapshot.MutexName(vectors[0]) != UnityResDBOwnerSnapshot.MutexName(@"D:\Owner\service-owner.json"), "Roots collide.");
            File.WriteAllText(Path.Combine(paths.RunRoot, "canonical-vectors.json"), JsonSerializer.Serialize(vectors.Concat(new[] { @"\\server\share\Owner\service-owner.json", @"\\?\UNC\server\share\Owner\service-owner.json", @"D:\Owner\service-owner.json", @"C:\测试\service-owner.json" }).Select(p => new { path = p, canonical = UnityResDBOwnerSnapshot.CanonicalPath(p), name = UnityResDBOwnerSnapshot.MutexName(p) })));
        });
        Check("cold_absent", () => Require(ProjectServiceLease.ReadOwner(state) == null, "Cold owner was fabricated."));
        Check("timeout_precedes_file_open", () =>
        {
            using var held = new ManualResetEventSlim(); using var release = new ManualResetEventSlim();
            var holder = Task.Run(() => UnityResDBOwnerSnapshot.With(path, () => { held.Set(); Require(release.Wait(2000), "Holder exceeded bound."); return true; }));
            try
            {
                Require(held.Wait(2000), "Holder failed."); var clock = Stopwatch.StartNew();
                try { ProjectServiceLease.ReadOwner(state); throw new Exception("Read ignored held boundary."); }
                catch (IOException error) when (error.Message.Contains("timeout")) { Require(clock.ElapsedMilliseconds >= 200 && clock.ElapsedMilliseconds < 1500, "Timeout differs."); }
            }
            finally { release.Set(); Require(holder.Wait(2000), "Holder did not close."); }
            Require(ProjectServiceLease.ReadOwner(state) == null, "Boundary did not retire.");
        });
        Check("abandoned_owner_fails_closed_then_releases", () =>
        {
            using var keeper = new Mutex(false, UnityResDBOwnerSnapshot.MutexName(path));
            var thread = new Thread(() => { using var abandoned = new Mutex(false, UnityResDBOwnerSnapshot.MutexName(path)); Require(abandoned.WaitOne(250), "Could not acquire abandonment fixture."); });
            thread.Start(); Require(thread.Join(2000), "Abandonment thread did not exit.");
            try { ProjectServiceLease.ReadOwner(state); throw new Exception("Abandonment accepted."); }
            catch (IOException error) when (error.InnerException is AbandonedMutexException) { }
            Require(ProjectServiceLease.ReadOwner(state) == null, "Abandoned acquisition leaked ownership.");
        });
        Check("exception_releases_boundary", () =>
        {
            var expected = new InvalidDataException("fixture primary");
            try { UnityResDBOwnerSnapshot.With<bool>(path, () => throw expected); }
            catch (InvalidDataException error) { Require(ReferenceEquals(error, expected), "Primary replaced."); }
            Require(ProjectServiceLease.ReadOwner(state) == null, "Exceptional boundary leaked.");
        });
        using (var lease = ProjectServiceLease.Acquire(paths, state, "project", "instance", DateTimeOffset.UtcNow))
        {
            Check("reader_waits_at_publication_boundary", () =>
            {
                using var entered = new ManualResetEventSlim();
                Task<ServiceOwnerDescriptor?>? reader = null;
                UnityResDBOwnerSnapshot.With(path, () =>
                {
                    reader = Task.Run(() => { entered.Set(); return ProjectServiceLease.ReadOwner(state); });
                    Require(entered.Wait(1000), "Reader did not enter.");
                    Thread.Sleep(60);
                    Require(!reader.IsCompleted, "Reader opened inside held boundary.");
                    lease.Heartbeat(DateTimeOffset.UtcNow);
                    return true;
                });
                Require(reader!.Wait(2000) && reader.Result?.HeartbeatSequence == 1, "Reader did not capture replacement after release.");
            });
            Check("actual_writer_new_open_concurrency", () =>
            {
                long reads = 0; long writes = 0;
                using var stop = new CancellationTokenSource();
                var reader = Task.Run(() =>
                {
                    while (!stop.IsCancellationRequested)
                    {
                        var value = ProjectServiceLease.ReadOwner(state);
                        Require(value?.LaunchId == lease.Descriptor.LaunchId && value.LeaseState == "active", "Incomplete or foreign snapshot.");
                        Interlocked.Increment(ref reads);
                    }
                });
                var clock = Stopwatch.StartNew();
                try { while (clock.ElapsedMilliseconds < 2000) { lease.Heartbeat(DateTimeOffset.UtcNow); writes++; } }
                finally { stop.Cancel(); Require(reader.Wait(2000), "Reader did not close."); }
                Require(reads > 0 && writes > 0, "No concurrent samples.");
                File.WriteAllText(Path.Combine(paths.RunRoot, "owner-coordination-concurrency.json"), JsonSerializer.Serialize(new { reads, writes, errors = 0, elapsed_ms = clock.Elapsed.TotalMilliseconds }));
            });
        }
        Check("stopped_publication", () => Require(ProjectServiceLease.ReadOwner(state)?.LeaseState == "stopped", "Stopped publication missing."));
        Check("malformed_remains_fatal", () =>
        {
            File.WriteAllText(path, "{broken");
            try { ProjectServiceLease.ReadOwner(state); throw new Exception("Malformed owner accepted."); }
            catch (ProjectServiceContractException error) when (error.Code == "service_owner_invalid") { }
        });
        File.WriteAllText(Path.Combine(paths.RunRoot, "owner-coordination-results.json"), JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"Owner coordination: {results.Count - failures}/{results.Count}");
        return failures == 0 && results.Count == 9 ? 0 : 1;
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
