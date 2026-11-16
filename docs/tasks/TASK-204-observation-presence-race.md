# TASK-204: Observation producer presence race

## Status

COMPLETE / LOCAL REPAIR AND INDEPENDENT VERIFIER PASS — 2026-11-05. Parent task: TASK-203. User accepted the recommendation to reproduce the unlocked presence check during atomic replacement, then make an evidence-supported narrow correction. TASK-199 STOP and TASK-202 Base PASS remain immutable. This task grants local work only.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Model: registered gpt-6.1-sol; reasoning inherits main session at dispatch. Disclose unavailable actual runtime metadata.
- Selection reason: narrow concurrency and persistence fix with independent review of a stable result.

## Objective and scope

Reproduce whether the producer presence decision outside the journal lock can report missing during the existing atomic writer's replacement. If supported, move the decision/read into the existing synchronization boundary with the smallest correction. Do not call a synthetic delete/move stand-in proof of real File.Replace behavior. If the bounded reproduction is inconclusive, report that result and stop product implementation rather than inventing a root cause.

Allowed product paths:

- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FormalBaseObservationStore.cs`.
- One focused Harness test file in the same directory, plus a minimal Harness-only selector in existing `Program.cs` if needed.
- Reuse existing focused observation/diagnostics/recovery controls; edit an existing control only if directly necessary, with disclosure. No new diagnostic schema, dependencies, global test seam or writer redesign.
- This task card and `.codex-artifacts/task204-observation-presence-race-20261105/` for local repro/build/test tools, owned synthetic inputs, logs, errors and stable snapshots. Read TASK-203 sealed evidence and the installed-package source **in repository dist** only; no consumer access.

## Constraints

- Coder is the exclusive writer, then separate Verifier strictly read-only. Preserve unrelated extensive dirty/untracked state, including existing Program selectors; no Git mutations or broad diff/audit/cleanup.
- No consumer/production-project reads or writes, Unity launch/operation, MCP, query, recovery, Full, installation, new release or edits to dist/old evidence. Do not use retired FixtureProject as a harness. Synthetic directories live only under this task's repository artifact root; they are ordinary test input, not a Unity-created project.
- Preserve five-second expiry, same-epoch gap latch, starting handshake, producer/head/project/session identity and chain validation, genuine missing/malformed/foreign-state rejection, cancellation behavior and explicit new-epoch recovery. No automatic recovery/Full, retries hiding a gap, legacy compatibility/fallback, lease extension, stale read acceptance or ignored I/O errors.
- Cold no-observation behavior remains `not_observed`. Do not introduce startup generated-state recreation or unexplained writes merely to test existence. Existing lock/ownership primitives govern any temporary handles. Ensure lock failures and cancellation leave no leaked handles/threads/tasks.
- Bound natural atomic-replace contention experiments to at most three distinct, recorded local configurations, <=15 seconds each; record negative/inconclusive results rather than repeat until favorable. Additional deterministic scheduling tests may prove the synchronization invariant, but their injected condition and evidence class must be explicit. If root cause cannot be supported under this budget, stop before product edits with an honest local result.
- Local build/test checks <=10 minutes each, <=25 minutes cumulative, up to three implementation/self-check iterations for routine compile/fixture/direct-regression corrections. Preserve initiating errors. SDK invocations use existing ToolchainEnvironment.Common.ps1 and `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` before probes; preserve persistent User/Machine environment. Reuse compatible local caches; no package downloads or new feed scaffolding.
- The task owns local repro/test/build outputs; retain them for independent review, then development maintainer explicitly retires them. Owned handles/threads/processes stop before handoff. Record any failure of reclamation with exact object and next action; do not delete historical evidence or external resources.

## Acceptance and review admission

- Reproduction result identifies the actual implementation entry points, writer and lock behavior, old-source/build pins, observed failures/counts and duration. Distinguish actual filesystem concurrency from a deterministic simulated window and from the unobservable historical incident.
- If proceeding to fix, focused tests exercise the real observer with the existing writer/lock boundary and distinguish original from corrected behavior. Genuine missing producer still latches a gap; later same-epoch return cannot clear it. Missing cold root stays not_observed; invalid/foreign producer/head and expired/resumed heartbeat still reject; explicit new epoch remains required. Exercise affected contention/cancellation/resource exits proportionately.
- Run existing smallest observation/diagnostics/recovery regressions needed by the change, plus production/Harness builds if a Harness selector/file is added. Production cannot include test hooks/types or depend on Harness. Avoid full regression.
- Coder freezes changed-source/build/test pins and appends a stable Result with exact commands, full local results, original errors, unrun boundaries and resource disposition. Once review admission is satisfied, Planner automatically dispatches one read-only Verifier; no duplicate parent review or repeated tests without a concrete gap.
- Functional verdict and evidence completeness are separate. Local PASS does not establish original OS cause, consumer freshness, successful distribution, Unity behavior or performance. A stopped/inconclusive repro is an acceptable honest diagnosis result and does not authorize broader changes.

## Next

Actor: User/Planner. Local correction and independent review complete. Next proposed stage is one immutable candidate using the reviewed source; consumer installation and freshness acceptance remain separate operational decisions.

## Result — stable Coder handoff, 2026-11-05

Functional verdict: PASS (local source/build/isolated controls).
Evidence status: COMPLETE for the authorized local scope. Historical OS incident cause, consumer freshness, distribution, Unity and performance remain unproved/unrun.

Coder: resdb.coder.deep, registered gpt-6.1-sol, main-session reasoning inherited at dispatch; actual backend model/reasoning metadata unavailable and not asserted.

Actual Journal.Heartbeat -> Save -> AtomicFile.Replace -> File.Replace under queue.lock reproduced false unlocked presence results: one writer/one reader, configured10s, elapsed10.0150955s, 1,226 writes, 2,677,477 checks, 8,675 false results, zero errors, final producer present. No delete/move surrogate was used in that experiment. It supports a local real-filesystem race; it does not identify the historical OS event/error code. Store now preserves cold no-root not_observed without writes, then decides producer presence/read under the existing lock. Five-second rules, same-epoch latch, identity/chain validation and explicit new-epoch recovery unchanged.

Changed source limited to Store, new Harness-only Task204ObservationPresenceControls, and six-line Harness-only Program selector. No existing controls edited. Same reflection scheduling control against original/fixed real observer DLLs gives original premature gap without lock request vs fixed wait and baseline_required. Its injected moved-file window is explicitly synchronization evidence, not File.Replace proof. Focused presence PASS22; second natural configuration real fixed observer+writer, configured2s, elapsed2.0455427s, 66 writes/66 captures/zero gaps. Exactly two natural configurations executed, each below15s. Existing observation31, producer diagnostics95, gap diagnostics88 PASS; recovery continuation observation31/recovery119 PASS with three isolated production workers. Production-library, Harness and production-host graphs build with zero warnings/errors; production excludes test types.

Preserved errors: initial runner missing synthetic Assets; original-fixture test seeded online before observer saw heartbeat advance; fixed runner omitted required RESDB_TASK189_PRODUCTION_DLL after presence/diagnostics passed. Original receipts stay FAIL, with full logs. Routine fixture wiring corrected without weakening checks. Planner explicitly authorized one additional administrative local runner continuation after the original three rounds: unchanged fixed source, build required production host, set exact worker DLL, recovery-only rerun; no scope/semantic change. It passed. Four SDK runner elapsed totals121.0878755s, each <=54s, within original25min allowance. SDK10.0.300 guarded by ToolchainEnvironment.Common.ps1 with DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false before probes; persistent User/Machine environment unchanged on all success/failure exits. Existing task200 cache reused; no new feed/download scaffolding.

Stable full result, commands, errors, source/build SHA-256 pins and boundary receipt: `.codex-artifacts/task204-observation-presence-race-20261105/result.md`, `pins.json`, `source/`, per-round logs/receipts, natural and differential JSONs. Exact commands are the retained run-natural.ps1; run-local.ps1 -Round original / original-fixture / fixed; run-differential.ps1 -Graph original-fixture / fixed; run-recovery.ps1. Initial runner version retained separately. Independent reviewer should use sealed results, not rerun the natural experiment by default.

Owned threads/tasks/locks/SDK/worker processes ended; failed missing-worker heartbeat was reclaimed at dotnet host exit (existing control throws before cleanup try), not claimed cooperatively disposed. No helper remains. Task-local inputs/builds/caches/evidence retained for Verifier; development/test maintainer explicitly retires after review. No foreign process termination or historical cleanup. Unrelated dirty state, dist and prior evidence preserved. Consumer access, live Unity/MCP, external recovery/Full, installation, release and distribution operations zero. Existing recovery control's ordinary workers operate only on owned synthetic inputs.

Completed: evidence-supported narrow correction and local self-checks; stable handoff sealed.
Next actor: Verifier.
Next action: parent automatically dispatches one independent read-only review of this frozen result and direct regression evidence.

## Independent Verifier Result — 2026-11-05

PASS. Functional verdict PASS and evidence COMPLETE for the authorized local scope; no actionable findings. Verifier `resdb.verifier.deep`, registered model `gpt-6.1-sol`, reasoning inherited at dispatch; actual backend model/reasoning metadata unavailable and not asserted. Parent appends the returned report without duplicating review.

Verifier checked all 62 manifest pins, current Store/Tests/Program against frozen snapshots, actual Journal/AtomicFile sources and natural/differential/retained receipts. Real atomic-writer reproduction establishes a local unlocked-presence race; moved-file deterministic differential proves the lock-boundary correction, explicitly not natural filesystem evidence. Historical OS cause remains unproved.

Presence/read now occurs under the existing lock, preserving cold-root not_observed, five-second expiry, same-epoch gap latch, explicit new-epoch handshake/baseline, identity/chain checks and cancellation propagation. Focused presence22, observation31, producer diagnostics95, gap diagnostics88 and recovery119 with three isolated ordinary workers PASS. Production library/Harness/host builds have zero warnings/errors; test guards and production-boundary receipt support test exclusion.

Original fixture/handshake/missing-worker FAIL receipts remain; the authorized unchanged-source host/recovery continuation supplies successful evidence. SDK receipt total121.0878755s; persistent environment unchanged. Failed-worker-lookup resource reclamation limitations are disclosed. Verifier performed read-only inspection/hash verification only: no rerun, edit, consumer, Unity/MCP, network, installation or distribution operation. Full report retained as `verifier-report.md` in the task evidence root.

Completed: TASK-204 local repair and independent review PASS.
Next actor: User/Planner.
Next action: align immutable candidate production, then a separately scoped consumer upgrade and freshness acceptance. Keep current installed consumer unchanged until authorized.
