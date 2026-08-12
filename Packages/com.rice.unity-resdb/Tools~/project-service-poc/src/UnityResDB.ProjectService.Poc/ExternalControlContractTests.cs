using System.Diagnostics;
using System.Text;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ExternalControlObservation(
    int FixedCommandSlots,
    bool UnityCanonicalCompatible,
    bool CrashRecoveryCompleted,
    bool InvalidRequestsPreserved,
    bool FirstFullGatePassed,
    bool RunControlPassed,
    bool IdleClosePassed,
    bool BusyDrainPassed,
    bool DeadEditorDetected,
    long MaximumObservedStatusBytes);

internal sealed record ExternalControlContractExecution(
    IReadOnlyList<ContractFixtureResult> Fixtures,
    ExternalControlObservation Observation);

internal static class ExternalControlContractTests
{
    private const string ProjectId = "420f8e7b-358b-4a26-a3cd-5d6cd4ff3d47";
    private const string ForeignProjectId = "84224f24-e03a-42ed-9705-d236456575ca";
    private const string SessionId = "834784c0-c717-413a-8481-f0a0b7786b89";
    private const long EditorProcessId = 4242;
    private const long EditorProcessStartUnixMs = 1_785_146_400_000;

    public static ExternalControlContractExecution Run(ProjectServicePaths paths)
    {
        var context = new ExternalControlContractContext(paths);
        var fixtures = new (string Name, Action<ExternalControlContractContext> Run)[]
        {
            ("unity_canonical_config_and_editor_session", UnityCanonicalCompatibility),
            ("fixed_claim_ack_and_crash_recovery", FixedClaimAckAndCrashRecovery),
            ("terminal_index_recovery_matrix", TerminalIndexRecoveryMatrix),
            ("atomic_replace_retry_is_bounded", AtomicReplaceRetryIsBounded),
            ("invalid_and_foreign_commands_fail_closed", InvalidAndForeignCommandsFailClosed),
            ("editor_open_first_full_and_dead_editor_gate", EditorOpenFirstFullAndDeadEditorGate),
            ("pause_resume_cancel_and_manual_incremental", PauseResumeCancelAndManualIncremental),
            ("idle_close_and_busy_draining", IdleCloseAndBusyDraining),
            ("status_is_canonical_bounded_and_project_local", StatusIsCanonicalBoundedAndProjectLocal)
        };
        var results = fixtures
            .Select(value => RunOne(context, value.Name, value.Run))
            .ToArray();
        return new ExternalControlContractExecution(
            results,
            new ExternalControlObservation(
                context.FixedCommandSlots,
                context.UnityCanonicalCompatible,
                context.CrashRecoveryCompleted,
                context.InvalidRequestsPreserved,
                context.FirstFullGatePassed,
                context.RunControlPassed,
                context.IdleClosePassed,
                context.BusyDrainPassed,
                context.DeadEditorDetected,
                context.MaximumObservedStatusBytes));
    }

    private static void UnityCanonicalCompatibility(ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("external-unity-canonical");
        var configurationBytes = File.ReadAllBytes(harness.Store.Paths.ConfigurationPath);
        Require(
            configurationBytes.AsSpan().SequenceEqual(harness.Configuration.ToCanonicalBytes()),
            "Project Service did not accept the Unity canonical configuration bytes unchanged.");

        harness.WriteSession("open", sequence: 0, SessionId);
        var session = harness.Store.ReadEditorSession(harness.Configuration)
            ?? throw new InvalidOperationException("Unity Editor session was not readable.");
        Require(
            session.EditorProcessId == EditorProcessId &&
            session.EditorProcessStartUnixMs == EditorProcessStartUnixMs &&
            session.State == "open" &&
            session.ToCanonicalBytes().AsSpan().SequenceEqual(
                File.ReadAllBytes(harness.Store.Paths.EditorSessionPath)) &&
            Encoding.UTF8.GetString(session.ToCanonicalBytes())
                .Contains("\"editor_process_start_unix_ms\"", StringComparison.Ordinal),
            "Unity Editor session was not byte-compatible with the Project Service protocol.");
        context.UnityCanonicalCompatible = true;
    }

    private static void FixedClaimAckAndCrashRecovery(ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("external-claim-ack");
        var fullId = "562db3fd-d41a-4d86-8faa-ed1423b479d5";
        harness.WriteCommand(ExternalCommandSlot.Index, "full_index", fullId);
        var claimed = harness.Store.TryClaim(ExternalCommandSlot.Index, harness.Configuration)
            ?? throw new InvalidOperationException("Index request was not claimed.");
        var claimedAgain = harness.Store.TryClaim(ExternalCommandSlot.Index, harness.Configuration)
            ?? throw new InvalidOperationException("Existing Index claim was not recovered.");
        Require(
            claimed.CommandId == fullId && claimedAgain.CommandId == fullId &&
            !File.Exists(harness.Store.Paths.GetRequestPath(ExternalCommandSlot.Index)) &&
            File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Index claim was not a single same-volume fixed-file move.");

        harness.Store.CompleteClaim(
            claimed,
            harness.Configuration,
            "published",
            harness.Clock.UtcNow);
        var indexAck = harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)
            ?? throw new InvalidOperationException("Index acknowledgement was not published.");
        Require(
            indexAck.CommandId == fullId && indexAck.Disposition == "published" &&
            !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Index acknowledgement did not replace the fixed ack and retire its claim.");

        var pauseId = "607fa5f0-6d19-4eac-b2cc-c220147b6e80";
        harness.WriteCommand(ExternalCommandSlot.RunControl, "pause", pauseId);
        var pause = harness.Store.TryClaim(
            ExternalCommandSlot.RunControl,
            harness.Configuration) ?? throw new InvalidOperationException(
                "Run-control request was not claimed.");
        harness.WriteAck(ExternalCommandSlot.RunControl, pause, "completed");
        Require(
            harness.Store.PeekCommand(
                ExternalCommandSlot.RunControl,
                harness.Configuration) == null &&
            !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.RunControl)),
            "Ack-before-claim-delete crash recovery did not retire completed work.");

        context.FixedCommandSlots = new[]
        {
            harness.Store.Paths.GetRequestPath(ExternalCommandSlot.Index),
            harness.Store.Paths.GetRequestPath(ExternalCommandSlot.RunControl),
            harness.Store.Paths.GetRequestPath(ExternalCommandSlot.Cancel)
        }.Distinct(StringComparer.OrdinalIgnoreCase).Count();
        context.CrashRecoveryCompleted = true;
    }

    private static void TerminalIndexRecoveryMatrix(ExternalControlContractContext context)
    {
        foreach (var state in new[]
        {
            IndexWorkerTerminalState.Published,
            IndexWorkerTerminalState.Failed,
            IndexWorkerTerminalState.Cancelled
        })
        {
            var harness = context.CreateHarness("external-terminal-recovery-" + state);
            var oldCommand = harness.CreateCommand(
                "full_index",
                "72fe392c-e516-4d19-8308-914ff2f490b6");
            harness.WriteAck(
                ExternalCommandSlot.Index,
                oldCommand,
                "published");
            var commandId = state switch
            {
                IndexWorkerTerminalState.Published => "14fa4f65-a036-46c7-b794-a0669832bca6",
                IndexWorkerTerminalState.Failed => "897391d4-7efd-4a43-a467-b43dfaec9d2c",
                _ => "a5573cd4-745c-496d-8bb4-4ce67b32b5a9"
            };
            harness.WriteCommand(ExternalCommandSlot.Index, "full_index", commandId);
            var claim = harness.Store.TryClaim(ExternalCommandSlot.Index, harness.Configuration)
                ?? throw new InvalidOperationException("Recovery fixture did not create a claim.");
            var generation = "556f00a3-74bd-4056-8f0d-e0e5c7b0f23d";
            var result = harness.CreateRecoveredResult(commandId, generation, state);
            if (state == IndexWorkerTerminalState.Published)
            {
                harness.ActiveGeneration = generation;
            }
            else if (state == IndexWorkerTerminalState.Cancelled)
            {
                harness.WriteAck(
                    ExternalCommandSlot.Index,
                    claim,
                    "cancelled");
            }

            var first = harness.CreateAdapter(harness.ActiveGeneration);
            if (state == IndexWorkerTerminalState.Failed)
            {
                var mismatched = result with
                {
                    Result = result.Result with
                    {
                        JobId = "job-" + Guid.NewGuid().ToString("N")
                    }
                };
                RequireThrows<ProjectServiceContractException>(
                    () => first.TryRecoverTerminalIndex(mismatched),
                    "Mismatched recovered result was accepted for the current claim.");
                Require(File.Exists(
                        harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
                    "Mismatched recovered result retired the current claim.");
            }

            first.TryRecoverTerminalIndex(result);
            var ack = harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)
                ?? throw new InvalidOperationException("Recovered result did not publish an ack.");
            var status = harness.Store.ReadStatus(harness.Configuration)
                ?? throw new InvalidOperationException("Recovered result did not publish status.");
            var expectedDisposition = state switch
            {
                IndexWorkerTerminalState.Published => "published",
                IndexWorkerTerminalState.Cancelled => "cancelled",
                _ => "failed"
            };
            Require(
                ack.CommandId == claim.CommandId && ack.Disposition == expectedDisposition &&
                (state == IndexWorkerTerminalState.Failed ||
                    (ack.ErrorCode.Length == 0 && ack.ErrorMessage.Length == 0)) &&
                status.WorkerPhase == (state switch
                {
                    IndexWorkerTerminalState.Published => "complete",
                    IndexWorkerTerminalState.Cancelled => "cancelled",
                    _ => "failed"
                }) &&
                !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
                "Terminal recovery did not converge ack, status, and claim state.");

            var restarted = harness.CreateAdapter(harness.ActiveGeneration);
            Require(!restarted.TryRecoverTerminalIndex(result),
                "Idempotent restart repeated a completed claim recovery.");
        }
    }

    private static void AtomicReplaceRetryIsBounded(ExternalControlContractContext context)
    {
        var statusRetry = new ScriptedAtomicReplace(
            new IOException("sharing", unchecked((int)0x80070020)),
            new IOException("locking", unchecked((int)0x80070021)));
        var harness = context.CreateHarness("external-status-replace-retry", statusRetry);
        harness.CreateAdapter().ProcessOnce();
        harness.CreateAdapter().ProcessOnce();
        Require(statusRetry.ReplaceCalls == 3 && statusRetry.WaitCalls == 2,
            "Status sharing and lock violations were not retried deterministically.");

        var ackRetry = new ScriptedAtomicReplace(
            new IOException("sharing", unchecked((int)0x80070020)),
            new IOException("locking", unchecked((int)0x80070021)));
        var ackHarness = context.CreateHarness("external-ack-replace-retry", ackRetry);
        ackHarness.WriteCommand(
            ExternalCommandSlot.Index,
            "full_index",
            "c47bb8ba-a71e-4ae0-bd7e-c7a523211b72");
        var command = ackHarness.Store.TryClaim(
            ExternalCommandSlot.Index,
            ackHarness.Configuration) ?? throw new InvalidOperationException(
                "Ack retry fixture did not create a claim.");
        ackHarness.WriteAck(
            ExternalCommandSlot.Index,
            ackHarness.CreateCommand(
                "full_index",
                "4e910239-bb93-4908-9d99-29ec6b44bfd6"),
            "published");
        ackHarness.Store.CompleteClaim(
            command,
            ackHarness.Configuration,
            "cancelled",
            ackHarness.Clock.UtcNow);
        Require(
            ackRetry.ReplaceCalls == 3 && ackRetry.WaitCalls == 2 &&
            ackHarness.Store.ReadAck(ExternalCommandSlot.Index, ackHarness.Configuration)
                ?.Disposition == "cancelled" &&
            !File.Exists(ackHarness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Ack sharing and lock violations did not recover before claim retirement.");

        var exhausted = new ScriptedAtomicReplace(
            Enumerable.Range(0, ExternalControlProtocol.MaximumAtomicReplaceAttempts)
                .Select(_ => new IOException("sharing", unchecked((int)0x80070020)))
                .ToArray());
        var exhaustedHarness = context.CreateHarness("external-replace-exhausted", exhausted);
        exhaustedHarness.CreateAdapter().ProcessOnce();
        RequireThrows<IOException>(
            () => exhaustedHarness.CreateAdapter().ProcessOnce(),
            "Exhausted sharing retries did not fail closed.");
        Require(
            exhausted.ReplaceCalls == ExternalControlProtocol.MaximumAtomicReplaceAttempts &&
            exhausted.WaitCalls == ExternalControlProtocol.MaximumAtomicReplaceAttempts - 1,
            "Sharing retry budget was not bounded exactly.");

        var denied = new ScriptedAtomicReplace(new IOException(
            "unrelated",
            unchecked((int)0x80070005)));
        var deniedHarness = context.CreateHarness("external-replace-nontarget", denied);
        deniedHarness.CreateAdapter().ProcessOnce();
        RequireThrows<IOException>(
            () => deniedHarness.CreateAdapter().ProcessOnce(),
            "A non-target I/O error was retried or suppressed.");
        Require(denied.ReplaceCalls == 1 && denied.WaitCalls == 0,
            "A non-target I/O error consumed retry budget.");
    }

    private static void InvalidAndForeignCommandsFailClosed(
        ExternalControlContractContext context)
    {
        var wrongSlot = context.CreateHarness("external-invalid-slot");
        wrongSlot.WriteCommand(
            ExternalCommandSlot.Index,
            "pause",
            "281412fd-6c88-44af-8359-3abdc2b72aa2");
        var wrongSlotPath = wrongSlot.Store.Paths.GetRequestPath(ExternalCommandSlot.Index);
        var wrongSlotBytes = File.ReadAllBytes(wrongSlotPath);
        var wrongSlotAdapter = wrongSlot.CreateAdapter();
        Require(!wrongSlotAdapter.ProcessOnce(), "Wrong-slot command was unexpectedly accepted.");
        Require(
            wrongSlotBytes.AsSpan().SequenceEqual(File.ReadAllBytes(wrongSlotPath)) &&
            !File.Exists(wrongSlot.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Wrong-slot command was moved or modified before validation completed.");

        var foreign = context.CreateHarness("external-foreign-command");
        foreign.WriteCommand(
            ExternalCommandSlot.Index,
            "full_index",
            "bdd6c359-4f9b-4cac-b22e-30ddb66337e3",
            projectId: ForeignProjectId);
        var foreignPath = foreign.Store.Paths.GetRequestPath(ExternalCommandSlot.Index);
        var foreignBytes = File.ReadAllBytes(foreignPath);
        var foreignAdapter = foreign.CreateAdapter();
        Require(!foreignAdapter.ProcessOnce(), "Foreign command was unexpectedly accepted.");
        var failedStatus = foreign.Store.ReadStatus(foreign.Configuration)
            ?? throw new InvalidOperationException("Failed command did not publish bounded status.");
        Require(
            foreignBytes.AsSpan().SequenceEqual(File.ReadAllBytes(foreignPath)) &&
            !File.Exists(foreign.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)) &&
            failedStatus.ServiceState == "failed" &&
            failedStatus.LastError.Contains(
                "external_command_project_mismatch",
                StringComparison.Ordinal),
            "Foreign command did not fail closed in its original request slot.");
        context.InvalidRequestsPreserved = true;
    }

    private static void EditorOpenFirstFullAndDeadEditorGate(
        ExternalControlContractContext context)
    {
        var harness = context.CreateHarness("external-first-full");
        harness.WriteSession("open", sequence: 0, SessionId);
        var adapter = harness.CreateAdapter();
        Require(adapter.ProcessOnce(), "Editor-open observation failed.");
        var before = adapter.Snapshot();
        Require(
            before.EditorOpen && !before.EditorClosing &&
            before.Service.Phase == ServicePhase.Stopped &&
            !before.Service.HasCompleteActiveIndex,
            "Editor open incorrectly bypassed the first-full visible-authority gate.");

        harness.WriteCommand(
            ExternalCommandSlot.Index,
            "full_index",
            "e4aaf2cf-8fd7-45e3-adad-0f2f37bc910b");
        Require(adapter.ProcessOnce(), "First-full command was not admitted.");
        var running = adapter.Snapshot();
        Require(
            running.Service.Phase == ServicePhase.Running &&
            running.Service.ActiveJobKind == IndexJobKind.FirstFull &&
            running.ActiveIndexCommandId != null,
            "Visible first-full command did not start exactly one first-full job.");

        var generation = "1f92dd55-2cb2-4c2e-95fe-8451eef67217";
        adapter.CompleteActiveIndex("published", generation, 10, 10, 8, 4, 65_536);
        var complete = adapter.Snapshot();
        Require(
            complete.Service.Phase == ServicePhase.Idle &&
            complete.Service.HasCompleteActiveIndex &&
            complete.ActiveGeneration == generation,
            "Published first full did not open the automatic Editor-start gate.");

        var restarted = harness.CreateAdapter(generation);
        Require(restarted.ProcessOnce(), "Post-first-index Editor restart failed.");
        Require(
            restarted.Snapshot().Service.Phase == ServicePhase.Idle,
            "Editor open did not start the post-first-index idle service.");
        harness.ProcessProbe.Alive = false;
        Require(restarted.ProcessOnce(), "Dead Editor observation failed.");
        var dead = restarted.Snapshot();
        Require(
            !dead.EditorOpen && dead.EditorClosing &&
            dead.Service.Phase == ServicePhase.Stopped,
            "PID/start-time mismatch did not stop an idle service.");
        context.FirstFullGatePassed = true;
        context.DeadEditorDetected = true;
    }

    private static void PauseResumeCancelAndManualIncremental(
        ExternalControlContractContext context)
    {
        var generation = "26241b85-aaaf-4160-9b64-cfdb1b84eea9";
        var harness = context.CreateHarness("external-run-control");
        harness.WriteSession("open", sequence: 0, SessionId);
        var adapter = harness.CreateAdapter(generation);
        Require(adapter.ProcessOnce(), "Initialized Editor session did not start idle.");

        harness.WriteCommand(
            ExternalCommandSlot.RunControl,
            "pause",
            "e8e40737-2de1-4b94-86c7-18b91a987220");
        Require(adapter.ProcessOnce() && adapter.Snapshot().Service.Paused,
            "Pause command was not acknowledged and applied.");
        harness.WriteCommand(
            ExternalCommandSlot.Index,
            "incremental_index",
            "e813ed3e-3f92-48bd-bd54-14debbd17950");
        Require(adapter.ProcessOnce(), "Paused service status update failed.");
        Require(
            File.Exists(harness.Store.Paths.GetRequestPath(ExternalCommandSlot.Index)) &&
            !File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Paused service claimed new index work.");

        harness.WriteCommand(
            ExternalCommandSlot.RunControl,
            "resume",
            "bce81875-4071-4662-9c3a-9b3050011abc");
        Require(adapter.ProcessOnce(), "Resume command failed.");
        Require(
            adapter.Snapshot().Service.Phase == ServicePhase.Running &&
            adapter.Snapshot().Service.ActiveJobKind == IndexJobKind.Incremental,
            "Resume did not admit the queued manual incremental job.");
        harness.WriteCommand(
            ExternalCommandSlot.Cancel,
            "cancel",
            "fc10f9f3-dd8f-4bcf-acce-07d38c32eb49");
        Require(adapter.ProcessOnce() && adapter.Snapshot().Service.CancellationRequested,
            "Cancel command did not signal the active job.");
        adapter.CompleteActiveIndex("cancelled", null, 4, 10, 0, 0, 0);
        Require(
            adapter.Snapshot().Service.Phase == ServicePhase.Idle &&
            adapter.Snapshot().ActiveGeneration == generation &&
            harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)
                ?.Disposition == "cancelled",
            "Cancelled incremental work changed the active generation or lost its ack.");

        harness.WriteCommand(
            ExternalCommandSlot.Index,
            "incremental_index",
            "eb025652-71f5-4618-9772-b1e69a770c5f");
        Require(adapter.ProcessOnce(), "Second manual incremental command failed.");
        RequireThrows<ProjectServiceContractException>(
            () => adapter.CompleteActiveIndex("failed", null, 1, 1, 0, 0, 0),
            "Invalid failure completion mutated service state before ack validation.");
        Require(
            adapter.Snapshot().Service.Phase == ServicePhase.Running &&
            File.Exists(harness.Store.Paths.GetClaimPath(ExternalCommandSlot.Index)),
            "Invalid completion retired a live claim or active job.");
        var replacement = "738ba247-381d-4339-a71a-13664f0a495c";
        adapter.CompleteActiveIndex("published", replacement, 12, 12, 9, 6, 98_304);
        Require(
            adapter.Snapshot().ActiveGeneration == replacement &&
            harness.Store.ReadAck(ExternalCommandSlot.Index, harness.Configuration)
                ?.Disposition == "published",
            "Manual incremental publication did not replace status and fixed ack state.");
        context.RunControlPassed = true;
    }

    private static void IdleCloseAndBusyDraining(ExternalControlContractContext context)
    {
        var generation = "5f9d9d46-5c43-49e1-898f-31d66c66b74d";
        var harness = context.CreateHarness("external-editor-close");
        harness.WriteSession("open", sequence: 0, SessionId);
        var adapter = harness.CreateAdapter(generation);
        Require(adapter.ProcessOnce(), "Open Editor did not start idle service.");
        harness.WriteSession("closing", sequence: 1, SessionId);
        Require(adapter.ProcessOnce(), "Idle Editor close failed.");
        Require(
            adapter.Snapshot().Service.Phase == ServicePhase.Stopped,
            "Idle service did not stop when the Editor closed.");
        context.IdleClosePassed = true;

        var reopenedSession = "5462a2c8-ab51-4f75-8621-44032797fd66";
        harness.WriteSession("open", sequence: 0, reopenedSession);
        Require(adapter.ProcessOnce(), "Editor reopen failed.");
        harness.WriteCommand(
            ExternalCommandSlot.Index,
            "full_index",
            "5dd8e8a8-6ddb-4281-8948-c1f41cd8db3c");
        Require(adapter.ProcessOnce(), "Manual replacement did not start.");
        harness.WriteSession("closing", sequence: 1, reopenedSession);
        Require(adapter.ProcessOnce(), "Busy Editor close failed.");
        Require(
            adapter.Snapshot().Service.Phase == ServicePhase.Draining &&
            adapter.Snapshot().ActiveIndexCommandId != null,
            "Busy service did not retain its one active job while draining.");
        var replacement = "9fe37ce9-975c-4ad3-85c7-dbe6a97e6a67";
        adapter.CompleteActiveIndex("published", replacement, 20, 20, 15, 10, 131_072);
        Require(
            adapter.Snapshot().Service.Phase == ServicePhase.Stopped &&
            adapter.Snapshot().ActiveGeneration == replacement,
            "Draining service did not stop after its bounded active job completed.");
        context.BusyDrainPassed = true;
    }

    private static void StatusIsCanonicalBoundedAndProjectLocal(
        ExternalControlContractContext context)
    {
        var generation = "e453608e-524a-4b5f-ae29-d4f31d847328";
        var harness = context.CreateHarness("external-status");
        var adapter = harness.CreateAdapter(generation);
        Require(adapter.ProcessOnce(), "Status publication failed.");
        var status = harness.Store.ReadStatus(harness.Configuration)
            ?? throw new InvalidOperationException("Status was not readable.");
        var statusBytes = File.ReadAllBytes(harness.Store.Paths.ServiceStatusPath);
        Require(
            statusBytes.Length <= ExternalControlProtocol.MaximumControlBytes &&
            statusBytes.AsSpan().SequenceEqual(status.ToCanonicalBytes()) &&
            status.ProjectId == harness.Configuration.ProjectId &&
            status.InstanceId == harness.Configuration.InstanceId &&
            status.ConfigHash == harness.Configuration.ConfigurationHash,
            "Service status was not canonical, bounded, and project-bound.");
        context.MaximumObservedStatusBytes = statusBytes.Length;

        var oversized = Enumerable.Repeat(
            (byte)'x',
            ExternalControlProtocol.MaximumControlBytes + 1).ToArray();
        harness.WriteBytes(harness.Store.Paths.ServiceStatusPath, oversized);
        RequireThrows<ProjectServiceContractException>(
            () => harness.Store.ReadStatus(harness.Configuration),
            "Oversized status was not rejected before parsing.");
        Require(
            oversized.AsSpan().SequenceEqual(
                File.ReadAllBytes(harness.Store.Paths.ServiceStatusPath)),
            "Oversized status rejection modified the observed file.");

        var outside = Path.Combine(context.Paths.ProjectRoot, "Assets", "forbidden-control");
        RequireThrows<ProjectServiceContractException>(
            () => _ = new ExternalControlPaths(context.Paths, outside),
            "External control override escaped Project Service-owned Library state.");
    }

    private static ContractFixtureResult RunOne(
        ExternalControlContractContext context,
        string name,
        Action<ExternalControlContractContext> run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            run(context);
            stopwatch.Stop();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch.ElapsedTicks), null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void RequireThrows<T>(Action action, string message)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return (long)Math.Round(
            elapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private static byte[] CanonicalObject(params (string Key, string JsonValue)[] members)
    {
        var json = "{" + string.Join(",", members.Select(value =>
            JsonString(value.Key) + ":" + value.JsonValue)) + "}\n";
        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(json);
    }

    private static string JsonString(string value)
    {
        var builder = new StringBuilder(value.Length + 2);
        builder.Append('"');
        foreach (var character in value.Normalize(NormalizationForm.FormC))
        {
            switch (character)
            {
                case '"': builder.Append("\\\""); break;
                case '\\': builder.Append("\\\\"); break;
                case '\b': builder.Append("\\b"); break;
                case '\t': builder.Append("\\t"); break;
                case '\n': builder.Append("\\n"); break;
                case '\f': builder.Append("\\f"); break;
                case '\r': builder.Append("\\r"); break;
                default:
                    if (character < 0x20)
                    {
                        builder.Append("\\u");
                        builder.Append(((int)character).ToString(
                            "x4",
                            System.Globalization.CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        builder.Append(character);
                    }

                    break;
            }
        }

        builder.Append('"');
        return builder.ToString();
    }

    private sealed class ExternalControlContractContext
    {
        public ExternalControlContractContext(ProjectServicePaths paths)
        {
            Paths = paths;
        }

        public ProjectServicePaths Paths { get; }
        public int FixedCommandSlots { get; set; }
        public bool UnityCanonicalCompatible { get; set; }
        public bool CrashRecoveryCompleted { get; set; }
        public bool InvalidRequestsPreserved { get; set; }
        public bool FirstFullGatePassed { get; set; }
        public bool RunControlPassed { get; set; }
        public bool IdleClosePassed { get; set; }
        public bool BusyDrainPassed { get; set; }
        public bool DeadEditorDetected { get; set; }
        public long MaximumObservedStatusBytes { get; set; }

        public ExternalControlHarness CreateHarness(
            string name,
            IExternalControlAtomicReplace? atomicReplace = null)
        {
            var root = Path.Combine(Paths.CreateCaseRoot(name), "control");
            Paths.AssertOwned(root);
            return new ExternalControlHarness(Paths, root, atomicReplace);
        }
    }

    private sealed class ExternalControlHarness
    {
        public ExternalControlHarness(
            ProjectServicePaths paths,
            string controlRoot,
            IExternalControlAtomicReplace? atomicReplace = null)
        {
            Paths = paths;
            Store = new ExternalControlStore(paths, controlRoot, atomicReplace);
            Clock = new FixedExternalControlClock(
                new DateTimeOffset(2026, 7, 27, 10, 0, 0, TimeSpan.Zero));
            ProcessProbe = new FixedExternalEditorProcessProbe();
            var instanceId = ExternalControlProtocol.ComputeInstanceId(paths.ProjectRoot, ProjectId);
            var bytes = CanonicalObject(
                ("config_schema", JsonString(ExternalControlProtocol.ConfigurationSchema)),
                ("excludes", "[\"**/AIWork/**\",\"Assets/美术<&>/**\"]"),
                ("initialized_utc", JsonString("2026-07-27T09:00:00Z")),
                ("instance_id", JsonString(instanceId)),
                ("limits_profile", JsonString(ExternalControlProtocol.LimitsProfile)),
                ("package_version", JsonString(ExternalControlProtocol.PackageVersion)),
                ("project_id", JsonString(ProjectId)),
                ("providers", "[\"meta_external_object_v1\",\"meta_identity_v1\",\"opaque_identity_v1\",\"unity_yaml_reference_v1\"]"),
                ("roots", "[\"Assets\",\"Assets/美术<&>\"]"),
                ("unity_version", JsonString("2022.3.47f1")));
            WriteBytes(Store.Paths.ConfigurationPath, bytes);
            Configuration = Store.ReadConfiguration();
        }

        public ExternalControlStore Store { get; }
        public ProjectServicePaths Paths { get; }
        public ExternalProjectConfiguration Configuration { get; }
        public FixedExternalControlClock Clock { get; }
        public FixedExternalEditorProcessProbe ProcessProbe { get; }
        public string? ActiveGeneration { get; set; }

        public ExternalProjectServiceAdapter CreateAdapter(string? activeGeneration = null)
        {
            return new ExternalProjectServiceAdapter(
                Store,
                activeGeneration,
                Clock,
                ProcessProbe);
        }

        public void WriteCommand(
            ExternalCommandSlot slot,
            string command,
            string commandId,
            string? projectId = null)
        {
            var bytes = CanonicalObject(
                ("authority", JsonString(ExternalControlProtocol.CommandAuthority)),
                ("command", JsonString(command)),
                ("command_id", JsonString(commandId)),
                ("command_schema", JsonString(ExternalControlProtocol.CommandSchema)),
                ("config_hash", JsonString(Configuration.ConfigurationHash)),
                ("created_utc", JsonString("2026-07-27T10:00:00Z")),
                ("instance_id", JsonString(Configuration.InstanceId)),
                ("package_version", JsonString(Configuration.PackageVersion)),
                ("project_id", JsonString(projectId ?? Configuration.ProjectId)));
            WriteBytes(Store.Paths.GetRequestPath(slot), bytes);
        }

        public ExternalEditorCommand CreateCommand(string command, string commandId)
        {
            return new ExternalEditorCommand(
                ExternalControlProtocol.CommandAuthority,
                command,
                commandId,
                ExternalControlProtocol.CommandSchema,
                Configuration.ConfigurationHash,
                "2026-07-27T10:00:00Z",
                Configuration.InstanceId,
                Configuration.PackageVersion,
                Configuration.ProjectId);
        }

        public void WriteSession(string state, long sequence, string sessionId)
        {
            var bytes = CanonicalObject(
                ("config_hash", JsonString(Configuration.ConfigurationHash)),
                ("editor_process_id", EditorProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                ("editor_process_start_unix_ms", EditorProcessStartUnixMs.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                ("instance_id", JsonString(Configuration.InstanceId)),
                ("package_version", JsonString(Configuration.PackageVersion)),
                ("project_id", JsonString(Configuration.ProjectId)),
                ("sequence", sequence.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                ("session_id", JsonString(sessionId)),
                ("session_schema", JsonString(ExternalControlProtocol.EditorSessionSchema)),
                ("state", JsonString(state)),
                ("updated_utc", JsonString("2026-07-27T10:00:00Z")));
            WriteBytes(Store.Paths.EditorSessionPath, bytes);
        }

        public RecoveredIndexWorkerResult CreateRecoveredResult(
            string commandId,
            string generation,
            IndexWorkerTerminalState state)
        {
            var jobId = "job-" + Guid.Parse(commandId).ToString("N");
            var request = new IndexWorkerRequest(
                IndexWorkerRequest.ExpectedSchema,
                jobId,
                generation,
                ManifestDescriptorPath: Path.Combine(Paths.RunRoot, "recovery-placeholder.json"),
                Plan: new ManifestReconcilePlan(
                    ManifestReconcileMode.Full,
                    new[] { ManifestReconcileReason.ManualFull },
                    Array.Empty<string>(),
                    Array.Empty<string>(),
                    Array.Empty<string>()),
                ManifestReceipt: new IndexWorkerManifestReceipt(
                    IndexWorkerManifestReceipt.ExpectedSchema,
                    new string('0', 64),
                    new string('1', 64),
                    new string('2', 64),
                    10,
                    8,
                    Complete: true,
                    Failure: null),
                SourceRoots: Array.Empty<IndexWorkerSourceRoot>(),
                AttemptSettings: IndexWorkerPreviewProfileComposer.Compose(
                    IndexWorkerParallelSettingsDocument.CreateDefault(Configuration.ProjectId)),
                ExecutionProfile: ProductionExecutionProfileSnapshot.CreatePoc(
                    ProductionExecutionProfileRegistry.Package.Resolve(
                        ProductionExecutionProfileRegistry.BootstrapProfileId,
                        ProductionExecutionProfileRegistry.BootstrapProfileVersion).Limits),
                RequireCompleteCandidate: true);
            var published = state == IndexWorkerTerminalState.Published;
            var result = new IndexWorkerResult(
                IndexWorkerResult.ExpectedSchema,
                jobId,
                generation,
                state,
                published,
                published ? null : state == IndexWorkerTerminalState.Cancelled
                    ? "cancelled"
                    : "fixture_failure",
                published ? null : "terminal fixture",
                published ? "valid_complete" : null,
                published ? null : ActiveGeneration,
                published ? generation : ActiveGeneration,
                10,
                8,
                4,
                3,
                2,
                1,
                1,
                1,
                1,
                1,
                0,
                1,
                0,
                1,
                1,
                IndexWorkerV4AttemptSummary.Unpinned(),
                IndexWorkerPerformanceMetrics.Empty());
            return new RecoveredIndexWorkerResult(request, result, published ? 4096 : 0);
        }

        public void WriteAck(
            ExternalCommandSlot slot,
            ExternalEditorCommand command,
            string disposition)
        {
            var bytes = CanonicalObject(
                ("ack_schema", JsonString(ExternalControlProtocol.AckSchema)),
                ("command", JsonString(command.Command)),
                ("command_id", JsonString(command.CommandId)),
                ("completed_utc", JsonString("2026-07-27T10:00:00Z")),
                ("config_hash", JsonString(Configuration.ConfigurationHash)),
                ("disposition", JsonString(disposition)),
                ("error_code", JsonString("")),
                ("error_message", JsonString("")),
                ("instance_id", JsonString(Configuration.InstanceId)),
                ("package_version", JsonString(Configuration.PackageVersion)),
                ("project_id", JsonString(Configuration.ProjectId)));
            WriteBytes(Store.Paths.GetAckPath(slot), bytes);
        }

        public void WriteBytes(string path, byte[] bytes)
        {
            var fullPath = Store.Paths.RequireOwned(path, "external contract fixture");
            var parent = Path.GetDirectoryName(fullPath)
                ?? throw new InvalidOperationException("Fixture output has no parent.");
            Store.Paths.RequireOwned(parent, "external contract fixture directory");
            Directory.CreateDirectory(parent);
            Store.Paths.RequireOwned(parent, "external contract fixture directory");
            File.WriteAllBytes(fullPath, bytes);
        }
    }

    private sealed class FixedExternalControlClock : IExternalControlClock
    {
        public FixedExternalControlClock(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; }
    }

    private sealed class FixedExternalEditorProcessProbe : IExternalEditorProcessProbe
    {
        public bool Alive { get; set; } = true;

        public bool Matches(long processId, long processStartUnixMilliseconds)
        {
            return Alive && processId == EditorProcessId &&
                processStartUnixMilliseconds == EditorProcessStartUnixMs;
        }
    }

    private sealed class ScriptedAtomicReplace : IExternalControlAtomicReplace
    {
        private readonly Queue<IOException> failures;

        public ScriptedAtomicReplace(params IOException[] failures)
        {
            this.failures = new Queue<IOException>(failures);
        }

        public int ReplaceCalls { get; private set; }
        public int WaitCalls { get; private set; }

        public void Replace(string sourcePath, string destinationPath)
        {
            ReplaceCalls++;
            if (failures.Count != 0)
            {
                throw failures.Dequeue();
            }

            File.Replace(sourcePath, destinationPath, null);
        }

        public void WaitBeforeRetry(int attempt)
        {
            WaitCalls++;
        }
    }
}
