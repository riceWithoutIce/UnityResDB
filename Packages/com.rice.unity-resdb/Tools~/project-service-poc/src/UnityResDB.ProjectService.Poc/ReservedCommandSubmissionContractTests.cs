#if RESDB_PROVIDER_VALIDATION_HARNESS
using RiceWithoutIce.UnityResDB.Editor;
namespace Rice.UnityResDB.ProjectService;
internal static partial class ProjectBindingAdmissionContractTests
{
    internal static int RunReservedSubmission(ProjectServicePaths parent)
    {
        var count = 0;
        void Need(bool value) { if (!value) throw new InvalidDataException("reserved_full_oracle"); count++; }
        void Reject(Action action) { try { action(); } catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { count++; return; } throw new InvalidDataException("reserved_full_expected_refusal"); }
        var f = BindingFixture.Create(parent, "reserved-full");
        var editor = new UnityResDBExternalControlStore(f.Root);
        var command = editor.PrepareReservedFull(Guid.NewGuid().ToString("D"), BindingFixture.UnityVersion, DateTime.UtcNow, 30000);
        Reject(() => editor.ObserveReservedFull(command));
        Need(editor.SubmitReservedFull(command, BindingFixture.UnityVersion));
        Need(!editor.SubmitReservedFull(command, BindingFixture.UnityVersion));
        Need(editor.ObserveReservedFull(command) == null);
        var claim = f.ServiceStore.TryClaim(ExternalCommandSlot.Index, f.ServiceConfiguration)!;
        var ack = f.ServiceStore.PublishClaimAck(claim, f.ServiceConfiguration, "failed", DateTimeOffset.UtcNow, "fixture", "fixture");
        f.ServiceStore.RetireClaim(claim, f.ServiceConfiguration, ack);
        File.Delete(f.ServiceStore.Paths.GetAckPath(ExternalCommandSlot.Index));
        Need(editor.ObserveReservedFull(command)!.Disposition == "failed");
        Need(!editor.SubmitReservedFull(command, BindingFixture.UnityVersion) && !File.Exists(f.EditorPaths.IndexRequestPath));
        var configurationBytes = File.ReadAllBytes(f.EditorPaths.ConfigurationPath);
        File.WriteAllText(f.EditorPaths.ConfigurationPath, "invalid current eligibility sentinel");
        Need(editor.ObserveReservedFull(command)!.Disposition == "failed");
        File.WriteAllBytes(f.EditorPaths.ConfigurationPath, configurationBytes);
        var drift = editor.PrepareReservedFull(command.CommandId, BindingFixture.UnityVersion, DateTime.UtcNow.AddSeconds(1), 30000);
        Reject(() => editor.SubmitReservedFull(drift, BindingFixture.UnityVersion));
        var crash = editor.PrepareReservedFull(Guid.NewGuid().ToString("D"), BindingFixture.UnityVersion, DateTime.UtcNow, 30000);
        Reject(() => editor.SubmitReservedFull(crash, BindingFixture.UnityVersion, () => throw new IOException("before_slot")));
        Need(!editor.SubmitReservedFull(crash, BindingFixture.UnityVersion));
        Need(editor.ObserveReservedFull(crash) == null && !File.Exists(f.EditorPaths.IndexRequestPath));
        var control = f.EditorPaths.ControlRoot;
        var record = UnityResDBReservedSubmission.PathFor(control, crash.CommandId, "attempt");
        using (var unreadable = new FileStream(record, FileMode.Open, FileAccess.Read, FileShare.None))
        { Reject(() => editor.ObserveReservedFull(crash)); Reject(() => editor.SubmitReservedFull(crash, BindingFixture.UnityVersion)); }
        File.Delete(record);
        Reject(() => editor.SubmitReservedFull(crash, BindingFixture.UnityVersion));
        Need(!File.Exists(f.EditorPaths.IndexRequestPath));
        File.WriteAllText(record, "partial");
        Reject(() => editor.SubmitReservedFull(crash, BindingFixture.UnityVersion));
        Reject(() => editor.PrepareReservedFull("../escape", BindingFixture.UnityVersion, DateTime.UtcNow, 30000));
        // Parallel same-ID calls have at most one slot write; contention is an explicit error.
        var concurrent = editor.PrepareReservedFull(Guid.NewGuid().ToString("D"), BindingFixture.UnityVersion, DateTime.UtcNow, 30000);
        var writes = 0; var errors = 0;
        Parallel.For(0, 8, _ => { try { if (editor.SubmitReservedFull(concurrent, BindingFixture.UnityVersion)) Interlocked.Increment(ref writes); } catch (IOException) { Interlocked.Increment(ref errors); } });
        Need(writes == 1 && File.ReadAllBytes(f.EditorPaths.IndexRequestPath).SequenceEqual(concurrent.ToCanonicalBytes()));
        File.Delete(f.EditorPaths.IndexRequestPath);
        Need(!editor.SubmitReservedFull(concurrent, BindingFixture.UnityVersion));
        var busy = editor.PrepareReservedFull(Guid.NewGuid().ToString("D"), BindingFixture.UnityVersion, DateTime.UtcNow, 30000);
        var busyPath = f.EditorPaths.IndexRequestPath;
        File.WriteAllText(busyPath, "unrelated slot sentinel");
        Reject(() => editor.SubmitReservedFull(busy, BindingFixture.UnityVersion));
        Need(File.ReadAllText(busyPath) == "unrelated slot sentinel");
        File.Delete(busyPath);
        Need(!editor.SubmitReservedFull(busy, BindingFixture.UnityVersion) && !File.Exists(busyPath));
        var budgetDrift = editor.PrepareReservedFull(busy.CommandId, BindingFixture.UnityVersion, DateTime.Parse(busy.CreatedUtc).ToUniversalTime(), 30001);
        Reject(() => editor.SubmitReservedFull(budgetDrift, BindingFixture.UnityVersion));
        // A pre-record admission-marker crash must also remain UNKNOWN, never replay.
        var orphan = editor.PrepareReservedFull(Guid.NewGuid().ToString("D"), BindingFixture.UnityVersion, DateTime.UtcNow, 30000);
        var orphanRecord = UnityResDBReservedSubmission.PathFor(control, orphan.CommandId, "attempt");
        Directory.CreateDirectory(Path.GetDirectoryName(orphanRecord)!); File.WriteAllBytes(orphanRecord + ".lock", Array.Empty<byte>());
        Reject(() => editor.SubmitReservedFull(orphan, BindingFixture.UnityVersion));
        Need(!File.Exists(f.EditorPaths.IndexRequestPath));
        var archiveFailure = editor.PrepareReservedFull(Guid.NewGuid().ToString("D"), BindingFixture.UnityVersion, DateTime.UtcNow, 30000);
        Need(editor.SubmitReservedFull(archiveFailure, BindingFixture.UnityVersion));
        var archiveClaim = f.ServiceStore.TryClaim(ExternalCommandSlot.Index, f.ServiceConfiguration)!;
        var archivePath = UnityResDBReservedSubmission.PathFor(control, archiveFailure.CommandId, "ack.json");
        File.WriteAllText(archivePath, "corrupt fixture archive");
        Reject(() => f.ServiceStore.PublishClaimAck(archiveClaim, f.ServiceConfiguration, "failed", DateTimeOffset.UtcNow, "fixture", "fixture"));
        Need(File.Exists(f.ServiceStore.Paths.GetClaimPath(ExternalCommandSlot.Index)) && !File.Exists(f.ServiceStore.Paths.GetAckPath(ExternalCommandSlot.Index)));
        File.Delete(archivePath); // fixture owns this injected corruption
        var archiveAck = f.ServiceStore.PublishClaimAck(archiveClaim, f.ServiceConfiguration, "failed", DateTimeOffset.UtcNow, "fixture", "fixture");
        f.ServiceStore.RetireClaim(archiveClaim, f.ServiceConfiguration, archiveAck);
        Need(editor.ObserveReservedFull(archiveFailure)!.Disposition == "failed");
        var legacyCommand = editor.Enqueue(UnityResDBExternalCommandKind.IncrementalIndex, BindingFixture.UnityVersion, DateTime.UtcNow);
        var legacyClaim = f.ServiceStore.TryClaim(ExternalCommandSlot.Index, f.ServiceConfiguration)!;
        Need(legacyClaim.CommandId == legacyCommand.CommandId);
        var legacyAck = f.ServiceStore.PublishClaimAck(legacyClaim, f.ServiceConfiguration, "failed", DateTimeOffset.UtcNow, "fixture", "fixture");
        f.ServiceStore.RetireClaim(legacyClaim, f.ServiceConfiguration, legacyAck);
        Need(!File.Exists(UnityResDBReservedSubmission.PathFor(control, legacyCommand.CommandId, "attempt")) &&
            !File.Exists(f.ServiceStore.Paths.GetClaimPath(ExternalCommandSlot.Index)));
        foreach (var field in new[] { "budget", "created_utc", "command" })
        {
            var original = editor.PrepareReservedFull(Guid.NewGuid().ToString("D"), BindingFixture.UnityVersion, DateTime.UtcNow, 30000);
            Need(editor.SubmitReservedFull(original, BindingFixture.UnityVersion));
            var originalClaim = f.ServiceStore.TryClaim(ExternalCommandSlot.Index, f.ServiceConfiguration)!;
            var changed = field switch
            {
                "budget" => originalClaim with { StopBudgetMilliseconds = 30001 },
                "created_utc" => originalClaim with { CreatedUtc = ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow.AddMinutes(1)) },
                _ => originalClaim with { Command = "full_rebuild_v1" }
            };
            changed.Validate(f.ServiceConfiguration); // genuine valid canonical same-ID request-field drift
            var claimPath = f.ServiceStore.Paths.GetClaimPath(ExternalCommandSlot.Index);
            var fixedPath = f.ServiceStore.Paths.GetAckPath(ExternalCommandSlot.Index);
            var historyPath = UnityResDBReservedSubmission.PathFor(control, original.CommandId, "ack.json");
            var previousFixed = File.ReadAllBytes(fixedPath);
            File.WriteAllBytes(claimPath, changed.ToCanonicalBytes());
            Reject(() => f.ServiceStore.PublishClaimAck(originalClaim, f.ServiceConfiguration, "failed", DateTimeOffset.UtcNow, "fixture", "fixture"));
            Reject(() => f.ServiceStore.CompleteClaim(originalClaim, f.ServiceConfiguration, "failed", DateTimeOffset.UtcNow, "fixture", "fixture"));
            // Even a caller supplying the mutated command cannot explain the immutable reservation.
            Reject(() => f.ServiceStore.PublishClaimAck(changed, f.ServiceConfiguration, "failed", DateTimeOffset.UtcNow, "fixture", "fixture"));
            Need(!File.Exists(historyPath) && File.ReadAllBytes(fixedPath).SequenceEqual(previousFixed));
            Need(File.ReadAllBytes(claimPath).SequenceEqual(changed.ToCanonicalBytes()));
            File.WriteAllBytes(claimPath, originalClaim.ToCanonicalBytes()); // restore only owned injected fixture
            var normalAck = f.ServiceStore.PublishClaimAck(originalClaim, f.ServiceConfiguration, "failed", DateTimeOffset.UtcNow, "fixture", "fixture");
            var repeatedAck = f.ServiceStore.PublishClaimAck(originalClaim, f.ServiceConfiguration, "failed", DateTimeOffset.UtcNow.AddSeconds(1), "fixture", "fixture");
            Need(normalAck.ToCanonicalBytes().SequenceEqual(repeatedAck.ToCanonicalBytes()));
            var historicalBytes = File.ReadAllBytes(historyPath); var fixedBytes = File.ReadAllBytes(fixedPath);
            File.WriteAllBytes(claimPath, changed.ToCanonicalBytes());
            Reject(() => f.ServiceStore.RetireClaim(originalClaim, f.ServiceConfiguration, normalAck));
            Reject(() => f.ServiceStore.RetireClaim(changed, f.ServiceConfiguration, normalAck));
            Reject(() => f.ServiceStore.PublishClaimAck(originalClaim, f.ServiceConfiguration, "failed", DateTimeOffset.UtcNow, "fixture", "fixture"));
            Need(File.ReadAllBytes(claimPath).SequenceEqual(changed.ToCanonicalBytes()));
            Need(File.ReadAllBytes(historyPath).SequenceEqual(historicalBytes) && File.ReadAllBytes(fixedPath).SequenceEqual(fixedBytes));
            File.WriteAllBytes(claimPath, originalClaim.ToCanonicalBytes());
            f.ServiceStore.RetireClaim(originalClaim, f.ServiceConfiguration, normalAck);
            f.ServiceStore.RetireClaim(originalClaim, f.ServiceConfiguration, normalAck);
            Need(!File.Exists(claimPath) && editor.ObserveReservedFull(original)!.Disposition == "failed");
            Console.WriteLine("Reserved persisted claim drift controls: " + field + " PASS");
        }
        Console.WriteLine($"Reserved full controls: {count}; concurrent contention refusals: {errors}");
        return Task189ObservationRecoveryControls.RunReserved(parent);
    }
}
#endif
