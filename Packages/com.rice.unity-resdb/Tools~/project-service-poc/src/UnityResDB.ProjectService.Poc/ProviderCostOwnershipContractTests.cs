#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Text.Json;
using Ownership = Rice.UnityResDB.ProjectService.ProviderCostAttributionContractTests.ProcessOwnership;

namespace Rice.UnityResDB.ProjectService;

internal static class ProviderCostOwnershipContractTests
{
    private sealed record Result(string name, bool passed, string? difference);
    private sealed class FakeHandle : IDisposable
    {
        internal long Identity = 123;
        internal bool ThrowIdentity, Exited, CooperativeJoin;
        internal int Reads, ExitChecks, Waits, Kills, Joins, Disposals, Cancellations;
        internal long ReadIdentity() { Reads++; if (ThrowIdentity) throw new IOException("fake_identity_read"); return Identity; }
        internal bool HasExited() { ExitChecks++; return Exited; }
        internal bool Wait() { Waits++; return CooperativeJoin; }
        internal void KillAndJoin() { Kills++; Joins++; Exited = true; }
        public void Dispose() => Disposals++;
    }
    public static int Run(ProjectServicePaths paths)
    {
        var results = new List<Result>(9);
        void Case(string name, Action test)
        {
            try { test(); results.Add(new Result(name, true, null)); }
            catch (Exception error) { results.Add(new Result(name, false, error.ToString())); }
        }
        Case("accepted_identity_cooperative_cleanup", () => {
            var candidate = new FakeHandle { CooperativeJoin = true };
            var owned = Ownership.Adopt(candidate, 123, p => p.ReadIdentity());
            Require(ReferenceEquals(candidate, owned) && candidate.Disposals == 0 && candidate.Reads == 1, "accepted_transfer");
            Cleanup(owned);
            Require(candidate.Waits == 1 && candidate.Cancellations == 1 && candidate.Kills == 0 && candidate.Joins == 0 && candidate.Disposals == 1, "cooperative_cleanup");
        });
        Case("accepted_identity_forced_cleanup", () => {
            var candidate = new FakeHandle(); var owned = Ownership.Adopt(candidate, 123, p => p.ReadIdentity());
            Cleanup(owned);
            Require(candidate.Waits == 1 && candidate.Cancellations == 1 && candidate.Kills == 1 && candidate.Joins == 1 && candidate.Disposals == 1, "forced_owned_cleanup");
        });
        Case("accepted_identity_already_exited", () => {
            var candidate = new FakeHandle { Exited = true }; var owned = Ownership.Adopt(candidate, 123, p => p.ReadIdentity());
            Cleanup(owned);
            Require(candidate.ExitChecks == 1 && candidate.Waits == 0 && candidate.Cancellations == 0 && candidate.Kills == 0 && candidate.Disposals == 1, "already_exited_cleanup");
        });
        Case("rejected_identity_dispose_without_authority", () => {
            var candidate = new FakeHandle { Identity = 456 }; FakeHandle? owned = null;
            try { Expect<InvalidOperationException>(() => owned = Ownership.Adopt(candidate, 123, p => p.ReadIdentity())); }
            finally { Cleanup(owned); }
            Require(owned == null && candidate.Reads == 1 && candidate.Disposals == 1 && candidate.ExitChecks == 0 && candidate.Waits == 0 && candidate.Kills == 0 && candidate.Joins == 0 && candidate.Cancellations == 0, "rejected_candidate_leaked_authority");
        });
        Case("identity_read_exception_dispose_without_authority", () => {
            var candidate = new FakeHandle { ThrowIdentity = true }; FakeHandle? owned = null;
            try { Expect<IOException>(() => owned = Ownership.Adopt(candidate, 123, p => p.ReadIdentity())); }
            finally { Cleanup(owned); }
            Require(owned == null && candidate.Reads == 1 && candidate.Disposals == 1 && candidate.ExitChecks == 0 && candidate.Waits == 0 && candidate.Kills == 0 && candidate.Joins == 0 && candidate.Cancellations == 0, "unverifiable_candidate_leaked_authority");
        });
        Case("direct_owned_child_live_cleanup", () => {
            var child = new FakeHandle();
            using (child) Ownership.CleanupChild(child, p => p.HasExited(), p => Require(p.ReadIdentity() == 123, "child_identity"), p => p.KillAndJoin());
            Require(child.Reads == 1 && child.Kills == 1 && child.Joins == 1 && child.Disposals == 1, "direct_owned_cleanup");
        });
        Case("direct_owned_child_already_exited", () => {
            var child = new FakeHandle { Exited = true };
            using (child) Ownership.CleanupChild(child, p => p.HasExited(), p => Require(p.ReadIdentity() == 123, "child_identity"), p => p.KillAndJoin());
            Require(child.Reads == 0 && child.Kills == 0 && child.Joins == 0 && child.Disposals == 1, "direct_exited_cleanup");
        });
        Case("direct_owned_child_identity_rejection_prevents_kill", () => {
            var child = new FakeHandle { Identity = 456 };
            using (child) Expect<InvalidOperationException>(() => Ownership.CleanupChild(child, p => p.HasExited(), p => Require(p.ReadIdentity() == 123, "child_identity"), p => p.KillAndJoin()));
            Require(child.Reads == 1 && child.Kills == 0 && child.Joins == 0 && child.Disposals == 1, "direct_rejection_cleanup");
        });
        Case("validated_target_disposes_on_cancellation_callback_error", () => {
            var candidate = new FakeHandle(); var owned = Ownership.Adopt(candidate, 123, p => p.ReadIdentity());
            Expect<IOException>(() => Ownership.CleanupTarget(owned, p => p.HasExited(), p => p.Wait(), p => p.KillAndJoin(), () => throw new IOException("fake_cancel")));
            Require(candidate.Disposals == 1 && candidate.Waits == 0 && candidate.Kills == 0, "exception_cleanup_disposal");
        });
        var passed = results.Count(r => r.passed);
        var path = Path.Combine(paths.RunRoot, "provider-cost-ownership.json"); paths.AssertOwned(path);
        File.WriteAllText(path, JsonSerializer.Serialize(new { schema = "provider-cost-ownership-v1", complete = results.Count == 9,
            expected_count = 9, passed_count = passed, results,
            source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            repository_identity = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"),
            harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
            process_actions = "Fake IDisposable handles and callbacks only; no Process lookup, launch, wait or kill in this suite.",
            production_path = "RunOwned uses these exact Adopt, CleanupTarget and CleanupChild helpers; rejection never assigns target authority." }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"PROVIDER_COST_OWNERSHIP|{passed}/9");
        return passed == 9 ? 0 : 1;
    }
    private static void Cleanup(FakeHandle? owned) => Ownership.CleanupTarget(owned, p => p.HasExited(), p => p.Wait(), p => p.KillAndJoin(), () => owned!.Cancellations++);
    private static void Expect<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new InvalidOperationException("expected_" + typeof(T).Name);
    }
    private static void Require(bool condition, string reason) { if (!condition) throw new InvalidOperationException(reason); }
}
#endif
