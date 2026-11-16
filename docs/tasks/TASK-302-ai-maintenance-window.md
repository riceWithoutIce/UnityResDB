# TASK-302: AI bounded mutation window design

## Status

IMPLEMENTED_LOCAL / LIVE_INTEGRATION_DEFERRED

- Parent task / stage: TASK-301 Material narrow field attempt, stopped at first anomaly
- Scope: local producer/callback/Service integration, offline Editor compilation and isolated validation only
- Authorization: user accepted a bounded strategy for AI latency and instructed implementation to continue; no new consumer installation or live attempt is included.
- Execution: existing main-session Coder retained; independent read-only subagent Verifier after the stable candidate. Reasoning inherited, actual level not independently reported by the dispatch tool.

## Objective

Allow a bounded AI-driven Material/Animation edit to survive normal agent interaction latency without weakening the ordinary five-second observation heartbeat fence or allowing stale producers to write indefinitely.

## Confirmed trigger

The TASK-301 field attempt saved `SmokeMaterial.mat` after the producer heartbeat had been idle for about 6.5 seconds. `UnityResDBFormalObservationJournal.Append` correctly rejected the observation, latched continuity loss, and preserved the old active generation. The failure was classified as `queue_persistence_failed:InvalidDataException`.

## Proposed boundary

The normal observing lease remains five seconds. A separate mutation window is opened explicitly for one bounded AI maintenance operation.

A window must bind all of:

- project ID and instance ID;
- formal configuration hash;
- producer epoch and editor session ID;
- one declared target asset GUID/path and resource type;
- an opened monotonic/UTC expiry, with a hard maximum of 30 seconds;
- a single-use token and state (`open`, `consumed`, `expired`, `failed`).

The window is never renewed implicitly. It can cover one callback batch only. The AI operation must perform the asset edit and save as one compact Unity-side call; no intermediate reads are part of the mutation step.

## Acceptance behavior

- Fresh heartbeat + no window: existing behavior.
- Stale heartbeat + no window: reject, enter `gap`, preserve old generation.
- Fresh or stale heartbeat + a matching window: verify process/binding/epoch/session/target/GUID and both expiry clocks under the queue lock; reserve the token as terminal failed before queue writes, then mark consumed only after observation/head/producer commit. This is fail-closed ordering, not a multi-file atomic transaction. A partial commit remains unavailable and never authorizes token reuse.
- Service must observe and admit the open window while its ordinary five-second lease is healthy. During the bounded wait it reports unavailable, never fresh. Only the identical terminal token and exact next target-only observation may bridge that admitted interval once; expired/unseen windows and existing gaps cannot restore continuity.
- Expired, reused, mismatched, or process-changed window: reject and enter `gap`.
- Any write, head validation, or window-consume failure: fail closed; no successful sequence and no new generation claim.
- After successful consume, ordinary five-second heartbeats and freshness rules resume immediately.

## Required evidence

The epoch-owned window record retains the target GUID/path/type, binding, process/session identity, both expiry clocks, opened head/heartbeat, committed observation sequence, terminal time and reason. The linked observation retains the existing v1 schema, target path and the same producer binding; its exact bytes remain part of the head chain. Queries remain read-only and generation-bound. No window may authorize Full, recovery, reconnect, resource addition, move or deletion.

## Local validation before implementation

Use isolated journal fixtures to prove:

1. valid window permits one stale append;
2. second append is rejected;
3. expiry is rejected;
4. config/epoch/session/target mismatch is rejected;
5. no-window stale append still fails exactly as before;
6. failed append preserves the old active generation and leaves no orphan identity.

## Live boundary

This card does not install, reopen Unity, modify ResdbTest_0, change the existing Material back, trigger Full, or start a new live attempt. A later live attempt must be a fresh evidence root with its own explicit budget.

## Initial design result

The design was accepted before the local candidate was implemented. TASK-301 evidence remains the first stopped attempt.

## Next

- Actor: Coder/Verifier
- Action: keep the candidate local until a separately authorized live attempt is planned; any live run must use a fresh evidence root and a new explicit budget.

## Result — local integration candidate

The implementation now covers Journal, Capture, ImportCapture/Ingress/Postprocessor, the explicit `Tools/Unity ResDB/Arm AI Mutation Window` menu and the Service observation reader. Necessary Service integration was included because its independent five-second fence would otherwise still latch a gap during the declared AI interval.

The normal five-second checks and startup handshake remain unchanged. Arming requires a currently live producer and current process identity; only existing selected `.mat`/`.anim` resources in the authoritative formal scope are admitted. Callback GUID resolution runs under the same journal lock after `.meta` normalization, immediately before commit. Fresh callbacks also consume the token. A bounded callback cannot include another resource, deletes or moves. Unrelated ordinary fresh callbacks keep their original behavior but do not renew the window or authorize bridging another queue head.

The Service must first admit the token while already online and within its normal five-second lease. It retains the immutable arm fields, reports an internal `unavailable/mutation_in_progress` while waiting, and allows a bounded bridge only after validating the exact next target-only observation and terminal record. Public freshness stays on the existing unavailable/producer_unavailable wire meaning; no new wire schema or fresh guarantee was added. Already latched gaps, unseen tokens, late admission and expired tokens remain unavailable. New baseline construction is not authorized by this feature.

Windows live under their queue epoch, not a shared root/config slot. The Capture/Journal owns the single bounded state record: consume, expiry, explicit gap and normal close retire an open window. An incomplete append reserves failed before writing the queue, so a crash/write failure cannot leave a reusable token. Abrupt exit leaves only an expired record in the old epoch; the owning epoch retains it as diagnostic history with the queue's existing retention lifetime. There are no new background processes, timers or listeners. Local fixture/build/compile evidence belongs to TASK-302, is retained for this development decision, and becomes reclaimable with that evidence set after supersession; no consumer history was deleted.

Local evidence:

- `focused-task302-mutation-window`: 81 passing assertions, including Producer+Service delay bridging, fresh one-shot consumption, hard expiry, no renewal, GUID/resolver/identity mismatches, mixed/deleted/moved targets, stale/no-window failure, no gap recovery, close/crash retirement, write failure, and the actual Capture `.meta` normalization path.
- `focused-task189-observation-diagnostics`: 31 observation, 95 producer diagnostic and 88 reader diagnostic checks passed on the integrated candidate.
- .NET validation harness build: 0 warnings / 0 errors.
- Offline complete Editor compilation against the installed Unity 2022.3.62f3 assemblies: compiler exit 0. This covers the menu, Ingress and Postprocessor that the .NET harness does not compile. It does not establish live Unity import/Editor behavior.

Latest evidence roots (earlier local failed runs are retained):

- `.codex-artifacts/task302-ai-maintenance-window/harness-fixture/Library/ResDB/poc/project-service-v1/runs/integration-03/cases/task302-mutation-window/result.json`
- `.codex-artifacts/task302-ai-maintenance-window/harness-fixture/Library/ResDB/poc/project-service-v1/runs/integration-regression-01/`
- `.codex-artifacts/task302-ai-maintenance-window/build-final.log`
- `.codex-artifacts/task302-ai-maintenance-window/editor-compile/compile.rsp`

Current verdict: LOCAL_IMPLEMENTATION_AND_REVIEW_PASS. Independent read-only review verified the 11-file snapshot in `.codex-artifacts/task302-ai-maintenance-window/review-source.json`, closed the original findings and reported no blockers. Review used the recorded evidence rather than rerunning tests. Its report is retained at `.codex-artifacts/task302-ai-maintenance-window/review-conclusion.md`; this verdict paragraph is the subsequent administrative closeout, and product source is unchanged from the reviewed snapshot.

No installation, Unity launch, resource edit, Full, recovery, reconnect or live MCP call was performed. A future adapter must verify a successfully armed token and Service admission before its single compact edit/save, rather than treat a menu dispatch acknowledgment as proof. Menu failures log and propagate. The stopped TASK-301 attempt remains stopped and its Material state is preserved. Next work is local adapter/distribution preparation; current evidence does not grant consumer installation or another live attempt.
