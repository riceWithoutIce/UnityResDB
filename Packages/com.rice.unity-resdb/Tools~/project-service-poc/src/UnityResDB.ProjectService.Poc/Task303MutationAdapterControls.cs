#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text.Json;
using RiceWithoutIce.UnityResDB.Editor;
using J = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal;
using A = RiceWithoutIce.UnityResDB.Editor.UnityResDBMutationWindowAdapter;

namespace Rice.UnityResDB.ProjectService;

internal static class Task303MutationAdapterControls
{
    private sealed class MaterialHost : A.IMaterialHost
    {
        public required string ProjectRoot { get; init; }
        public string UnityVersion => "2022.3.62f3";
        public required UnityResDBExternalProjectConfiguration Configuration;
        public string Guid = new('c', 32);
        public float Value = 0.5f;
        public bool Dirty, MissingProperty, InvalidSettings, SkipWrite;
        public string? Failure;
        public int Writes, Saves, SettingsReads;
        public Action? Callback;
        public Action? BeforeLockedSettings;
        public void RequireSettings(UnityResDBExternalProjectConfiguration configuration)
        {
            SettingsReads++;
            if (SettingsReads == 2) BeforeLockedSettings?.Invoke();
            if (InvalidSettings || configuration.RecordSha256 != Configuration.RecordSha256) throw new InvalidDataException("stub_settings_mismatch");
        }
        public string GuidAt(string path) => Guid;
        public bool IsDirty(string path) => Dirty;
        public float ReadFloat(string path, string property)
        {
            if (MissingProperty || property != "_Cutoff") throw new InvalidDataException("stub_missing_property");
            return Value;
        }
        public void SaveFloat(string path, string property, float value)
        {
            Saves++;
            if (Failure == "before") throw new IOException("stub_before_save");
            Value = value;
            if (!SkipWrite) { File.WriteAllText(Path.Combine(ProjectRoot, path), "_Cutoff: " + value.ToString("R", System.Globalization.CultureInfo.InvariantCulture)); Writes++; }
            Callback?.Invoke();
            if (Failure == "after") throw new IOException("stub_after_save");
        }
    }
    private sealed record Fixture(string Project, J Journal, FormalBaseObservationStore Store, string Epoch,
        string Token, string Arm, string SourceHash, MaterialHost Host);

    internal static int Run(ProjectServicePaths paths)
    {
        var root = paths.CreateCaseRoot("task303-mutation-adapter");
        const string target = "Assets/SmokeMaterial.mat";
        var guid = new string('c', 32);
        var cases = new List<string>();
        void Need(bool value, string name)
        { if (!value) throw new InvalidDataException("task303_" + name); cases.Add(name); }
        Fixture Create(string name, bool admit = true)
        {
            var project = Path.Combine(root, name, "project");
            foreach (var dir in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(project, dir));
            var projectId = Guid.NewGuid().ToString("D");
            var config = UnityResDBExternalProjectConfiguration.CreateFormal(projectId,
                UnityResDBExternalControlProtocol.ComputeBindingInstanceId(project, projectId), new string('b', 64),
                new[] { "Assets" }, Array.Empty<string>(), "2022.3.62f3", DateTime.UtcNow, true);
            var control = new UnityResDBExternalControlPaths(project);
            Directory.CreateDirectory(Path.GetDirectoryName(control.ConfigurationPath)!);
            File.WriteAllBytes(control.ConfigurationPath, config.ToCanonicalBytes());
            File.WriteAllText(Path.Combine(project, target), "_Cutoff: 0.5");
            var fixture = ProjectServicePaths.Production(project);
            var journal = new J(fixture.GeneratedRoot, config.ProjectId, config.InstanceId, config.ConfigurationHash);
            using var process = Process.GetCurrentProcess();
            var producer = journal.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
                new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
            var epoch = J.S(producer, "producer_epoch");
            journal.Heartbeat(epoch);
            var store = new FormalBaseObservationStore(fixture, journal.ProjectId, journal.InstanceId, journal.ConfigHash);
            store.CaptureSnapshot(); journal.Heartbeat(epoch);
            Need(store.CaptureSnapshot().Online, name + "_healthy");
            var token = journal.OpenMutationWindow(epoch, J.S(producer, "editor_session_id"), guid, target, "Material", TimeSpan.FromSeconds(30));
            if (admit) Need(store.CaptureSnapshot().Reason == "mutation_in_progress", name + "_admitted");
            return new(project, journal, store, epoch, token, J.MutationWindowArmDigest(journal.ReadMutationWindow(journal.ReadProducer())!),
                UnityResDBJson.Sha256Hex(Path.Combine(project, target)), new MaterialHost { ProjectRoot = project, Configuration = config });
        }
        string Edit(Fixture f, string? token = null, string? hash = null, string? expectedGuid = null, float expected = 0.5f,
            float replacement = 0.7f, string? property = null, string? rootOverride = null)
            => A.MutateMaterialFloat(f.Host, rootOverride ?? f.Project, target, expectedGuid ?? guid,
                token ?? f.Token, f.Arm, property ?? "_Cutoff", expected, replacement, hash ?? f.SourceHash);
        void Reject(Fixture f, Action edit, string name, int expectedWrites = 0)
        {
            var rejected = false;
            try { edit(); }
            catch (Exception e) when (e is InvalidDataException or IOException) { rejected = true; }
            Need(rejected && f.Host.Writes == expectedWrites, name + "_rejected_write_count");
        }
        void ChangeAdmission(Fixture f, Action<IDictionary<string, object>> change)
        {
            var p = f.Journal.ReadProducer(); var a = f.Journal.ReadMutationAdmission(p); change(a);
            f.Journal.Save(f.Journal.MutationAdmissionPath(p), a, true);
        }
        var good = Create("success");
        good.Host.Callback = () => good.Journal.Append(good.Epoch, new[] { target }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), _ => guid);
        Need(Edit(good).StartsWith("completed:material_saved_callback_commit_pending:", StringComparison.Ordinal), "actual_adapter_outcome_distinguishes_callback");
        Need(good.Host.Writes == 1 && good.Host.Saves == 1 && good.Host.Value == 0.7f, "actual_adapter_one_edit_and_target_save");
        var gp = good.Journal.ReadProducer();
        Need(J.S(good.Journal.ReadMutationWindow(gp), "state") == "consumed" && J.N(gp, "head_sequence") == 1, "actual_callback_guid_queue_link");
        Need(J.S(good.Journal.ReadMutationAction(gp, good.Token), "state") == "completed", "actual_action_completed");
        Need(good.Store.CaptureSnapshot().Online, "actual_service_accepts_callback");
        Need(J.S(good.Journal.ReadMutationAdmission(gp), "state") == "consumed", "actual_service_terminal_admission");

        var pending = Create("no-callback");
        Edit(pending);
        Reject(pending, () => Edit(pending, hash: UnityResDBJson.Sha256Hex(Path.Combine(pending.Project, target)), expected: 0.7f, replacement: 0.8f), "same_token_new_input_cannot_replay", 1);
        Need(pending.Host.Saves == 1 && J.S(pending.Journal.ReadMutationAction(pending.Journal.ReadProducer(), pending.Token), "state") == "completed", "reservation_survives_callback_absence");

        foreach (var kind in new[] { "not-admitted", "forged-token", "wrong-owner", "wrong-service", "replaced-target", "source-hash", "missing-property", "expected-value", "wrong-guid", "dirty-target", "settings", "other-project", "no-op", "expiry", "producer-gap", "head-advanced", "locked-expiry" })
        {
            var f = Create(kind, kind != "not-admitted");
            if (kind == "wrong-owner") ChangeAdmission(f, a => a["owner"] = "foreign");
            if (kind == "wrong-service") ChangeAdmission(f, a => a["service_process_start_unix_ms"] = 1L);
            if (kind == "replaced-target") ChangeAdmission(f, a => a["resource_guid"] = new string('d', 32));
            if (kind == "missing-property") f.Host.MissingProperty = true;
            if (kind == "dirty-target") f.Host.Dirty = true;
            if (kind == "settings") f.Host.InvalidSettings = true;
            if (kind == "producer-gap") f.Journal.Heartbeat(f.Epoch, "gap");
            if (kind == "head-advanced") f.Journal.Append(f.Epoch, new[] { "Assets/Other.mat" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
            void Expire()
            {
                var p = f.Journal.ReadProducer(); var w = f.Journal.ReadMutationWindow(p)!;
                w["opened_monotonic"] = Stopwatch.GetTimestamp() - 31L * Stopwatch.Frequency;
                w["expires_monotonic"] = Stopwatch.GetTimestamp() - Stopwatch.Frequency;
                w["opened_utc"] = DateTimeOffset.UtcNow.AddSeconds(-31).ToString("O");
                w["expires_utc"] = DateTimeOffset.UtcNow.AddSeconds(-1).ToString("O");
                f.Journal.Save(f.Journal.EpochPath(J.S(p, "queue_epoch"), "mutation-window.json"), w, true);
            }
            if (kind == "expiry") Expire();
            if (kind == "locked-expiry") f.Host.BeforeLockedSettings = Expire;
            Reject(f, () => Edit(f, token: kind == "forged-token" ? Guid.NewGuid().ToString("D") : null,
                hash: kind == "source-hash" ? new string('f', 64) : null,
                expectedGuid: kind == "wrong-guid" ? new string('d', 32) : null,
                expected: kind == "expected-value" ? 0.1f : 0.5f,
                replacement: kind == "no-op" ? 0.5f : 0.7f,
                rootOverride: kind == "other-project" ? root : null), kind);
        }
        foreach (var stage in new[] { "before", "after", "no-write" })
        {
            var f = Create("failure-" + stage); f.Host.Failure = stage; f.Host.SkipWrite = stage == "no-write";
            Reject(f, () => Edit(f), "failure_" + stage, stage == "after" ? 1 : 0);
            var p = f.Journal.ReadProducer();
            Need(J.S(f.Journal.ReadMutationAction(p, f.Token), "state") == "failed" &&
                J.S(f.Journal.ReadMutationAdmission(p), "state") == "failed", "failure_" + stage + "_terminal_owned");
            Reject(f, () => Edit(f), "failure_" + stage + "_cannot_retry", stage == "after" ? 1 : 0);
            Need(f.Host.Saves == 1, "failure_" + stage + "_one_attempt");
        }
        var abandoned = Create("abandoned");
        var ap = abandoned.Journal.ReadProducer();
        abandoned.Journal.BeginMutationAction(ap, abandoned.Journal.ReadMutationAdmission(ap), abandoned.Token, abandoned.SourceHash, "_Cutoff", Stopwatch.GetTimestamp());
        abandoned.Journal.Heartbeat(abandoned.Epoch, "closing");
        Need(J.S(abandoned.Journal.ReadMutationAction(ap, abandoned.Token), "state") == "failed", "closing_retires_abandoned_action");
        Need(J.N(abandoned.Journal.ReadMutationAction(ap, abandoned.Token), "expires_monotonic") > 0, "action_has_durable_deadline");
        var rollover = Create("epoch-rollover");
        var oldProducer = rollover.Journal.ReadProducer();
        var oldAction = rollover.Journal.BeginMutationAction(oldProducer, rollover.Journal.ReadMutationAdmission(oldProducer), rollover.Token, rollover.SourceHash, "_Cutoff", Stopwatch.GetTimestamp());
        using (var process = Process.GetCurrentProcess())
        {
            var nextProducer = rollover.Journal.StartProducer(Guid.NewGuid().ToString("D"), process.Id,
                new DateTimeOffset(process.StartTime.ToUniversalTime()).ToUnixTimeMilliseconds());
            Need(J.S(rollover.Journal.ReadMutationAction(oldProducer, rollover.Token), "state") == "failed", "epoch_rollover_retires_original_action");
            var rejected = false;
            try { rollover.Journal.FinishMutationAction(nextProducer, oldAction, "completed", "foreign_epoch"); }
            catch (InvalidDataException) { rejected = true; }
            Need(rejected && !File.Exists(rollover.Journal.MutationActionPath(nextProducer, rollover.Token)), "old_action_not_copied_into_new_epoch");
        }
        var serviceGap = Create("service-gap");
        serviceGap.Journal.Append(serviceGap.Epoch, new[] { "Assets/Other.mat" }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
        Need(serviceGap.Store.CaptureSnapshot().Reason == "observation_gap", "service_latches_unrelated_head_during_window");
        Need(J.S(serviceGap.Journal.ReadMutationAdmission(serviceGap.Journal.ReadProducer()), "state") == "failed", "service_gap_retires_durable_admission");
        Reject(serviceGap, () => Edit(serviceGap), "service_gap_prevents_edit");
        var oldPath = good.Journal.MutationAdmissionPath(gp);
        var second = good.Journal.OpenMutationWindow(good.Epoch, J.S(gp, "editor_session_id"), guid, target, "Material", TimeSpan.FromSeconds(30));
        Need(good.Store.CaptureSnapshot().Reason == "mutation_in_progress" && oldPath != good.Journal.MutationAdmissionPath(gp) && File.Exists(oldPath), "new_window_retains_prior_admission_without_blocking_epoch");
        File.WriteAllText(Path.Combine(root, "result.json"), JsonSerializer.Serialize(new {
            status = "PASS", cases, passed = cases.Count, actual_adapter_source_exercised = true,
            unity_boundary = "isolated_IMaterialHost_no_Editor_or_AssetDatabase", no_live_unity = true
        }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("TASK303_MUTATION_ADAPTER_PASS " + cases.Count + " " + Path.Combine(root, "result.json"));
        return 0;
    }
}
#endif

