# TASK-218: Recovery live attempt

## Status

STOPPED / OBSERVER READ ERROR AND PHASE2 PROOF CONSTRUCTION ERROR — 2026-11-06. The one authorized attempt reached one successful status call and one recovery submission, then stopped on the first observer read anomaly. A later phase2 proof construction also failed because it read a non-existent producer `build_epoch` field. TASK-215 and TASK-217 remain immutable. No retry, reconnect, Full, or subsequent query is permitted under this card.

## Objective and fixed envelope

Use the reviewed TASK-217 stable tools directly, without copying or rebinding them, for one fresh bounded acceptance in `G:/RiceProgram/Test/ResdbTest/ResdbTest_0`:

- fresh snapshot and SHA/admission;
- current Unity/Service PID, start, parent, executable, launch and heartbeat continuity;
- complete installed package/runtime/protected inventory;
- one observer and one recovery collector;
- one stdio bridge connection;
- exactly four tools/call requests: status, old Material, status, require-fresh Animation;
- one user Recovery Observation click;
- one user Full Rebuild with configured stop budget 120 seconds;
- independent post-Full `fence → prepared → applied → lifecycle/result → generation/manifest/receipt/coverage` verification;
- final observation and cooperative closure.

No reinstall, Unity restart, Retry Service, Pause/Resume, second Recovery, second Full, retry, reconnect, extra query or target reset. The candidate remains the already installed TASK-209 recovery-reader-path release. Evidence class is `LIVE_STDIO_PROTOCOL_NOT_REGISTERED_AI`.

## Evidence and paths

Stable tool root: `.codex-artifacts/task217-live-tooling-preflight-20261106/`.

New independent output root, created only after authorization and fresh admission: `.codex-artifacts/task217-live-tooling-preflight-20261106/live-attempt-2/`. Do not use `generated-run-1`, `generated-run-2`, TASK-215 output, or any generated fixture. Execute the absolute command arrays emitted by fresh prepare; do not transcribe relative paths. Run `preflight_prepared` before starting observer, collector or driver.

## Stop and budget

First anomaly, identity/heartbeat drift, malformed canonical read, unexpected worker/control, missing recovery/publication chain, timeout or closure error stops the attempt. Preserve all raw evidence; no in-attempt repair. Tools/call budget is four calls, 30 seconds each, 120 seconds cumulative. Recovery terminal wait is at most 60 seconds; Full observation at most 180 seconds; final observation 30 seconds. Each future attempt would require a new root and authorization; this envelope authorizes at most one attempt.

## User decision

Authorization is required because this envelope reads the external project and permits one Recovery and one Full, which can change project-owned queue, worker, publication and selected generation state. If approved, parent executes the exact sequence without asking for per-step approval; user only performs the two specified UI actions and reports their outcomes.

## Next

This card is closed. A future attempt requires a new task, evidence root, budget and explicit live authorization. Reuse of the stable TASK-217 tools is possible, but phase2 proof construction must take `build_epoch` from the phase1 gate/configuration (the producer record has no such field) and must pass a local proof-construction check before any live connection. Do not reinstall or reset the target based on this evidence.

## Result — 2026-11-06

Functional verdict: INCONCLUSIVE for recovery, Full, publication and freshness. Evidence status: PARTIAL. The fresh admission passed: package/runtime inventory, Unity/Service identity and heartbeat, old generation, observer readiness and recovery-collector readiness were captured. The installed package contained 155 files and the runtime 246 files.

One stdio connection completed exactly one `resdb_status` call. The complete response matched the retained Base and reported `baseline_required`; no Material, Animation, Full or post-Full query call was executed. The protocol result records one call and operator stop; no retry or reconnect occurred.

The first terminal anomaly was the observer read at `2026-11-06T08:19:09.131790Z` (`2026-11-06 16:19:09.131790+08:00`): `target.read_shared` of `Library/ResDB/control/external-v1/status/project-service.json` failed with `[WinError 32]` because another process held the file. The observer retained the raw/canonical paths, exception chain, traceback and `observer_phase: 0` in `live-observer/STOP.json` and `live-observer/result.json`. The driver stopped after phase 1 and its owned bridge exited normally; the first-anomaly rule prevented continuation of the protocol sequence.

The already requested user recovery was then captured by the still-running recovery collector. `recovery-PASS.json` and `recovery-capture-k/trace.json` prove the single recovery submission and the epoch transition from producer `9556a710-f128-4d35-a06b-12e13923f920` / queue `0187cdcf-08f6-4a91-bb60-c210b4879c47` to producer `22c2167f-1f1c-4587-8a84-33b6fb508624` / queue `0108b7f0-c1d6-445d-b9c5-02166afdae37`. This changed the product-owned observation epoch as authorized, but it did not establish a Full, publication or freshness result.

During closeout, phase2 proof construction wrote `proof-phase-2.json` with `build_epoch: null` and stopped on the orchestration gate. The producer schema has no `build_epoch`; the correct value was already pinned in `live-gates/phase-1.json` as `175b66d8-e607-454e-9e8d-d7952dbd0ccf`. This is an execution-tool construction error, not evidence of a product failure. It was not repaired in this attempt.

`stop-closeout.json` records zero TASK-218 child processes, one tool call, one recovery submission, zero target writes and zero Full submissions. Unity and Service identities remained active, the old generation remained `3961a07f-e1df-4485-acd3-1ac97de947af`, and no publication or freshness claim is made. Retained evidence is immutable; no target files, runtime, Base or user resources were deleted.
