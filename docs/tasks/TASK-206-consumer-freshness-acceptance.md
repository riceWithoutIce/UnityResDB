# TASK-206: Consumer freshness acceptance

## Status

STOPPED / PARTIAL EVIDENCE — 2026-11-06. Parent task: TASK-205. Direct user authorization: “授权按 TASK-206 执行（推荐）”. Exact candidate installed once, user reopened once. One direct stdio status call passed; one authorized recovery completed. Read-only observer FileNotFoundError triggered first-anomaly STOP before recovery completion. No Full, subsequent tool call, retry or reconnect. Full evidence and limitations: `.codex-artifacts/task206-consumer-freshness-acceptance-20261106/conclusion.md`.

## Local execution tooling

Execution mode: subagent; Coder `resdb.coder.standard`, Verifier `resdb.verifier.standard`, registered gpt-6.1-sol, reasoning inherits main dispatch (actual runtime metadata unavailable). Prepare only this task's ignored tools and controls, then stable read-only review. No product changes or live calls by these roles. Reuse retained parser/helpers where suitable; do not impose old target identities or old timing gates. Driver must implement the authorized sequence: call1 before explicit recovery; call2 after recovered baseline_required; call3/4 after sole Full/applied. Four calls, one stdio connection,30s/call and120s total tools time, raw responses preserved, first anomaly stop, no retries/reconnects. Separate evidence for actual stdio MCP protocol versus registered AI invocation; never claim AI-tool acceptance from a direct bridge driver. Local fake subprocess controls test actual entry/sequence/error stop/gates and may iterate within10min/check,20min cumulative for routine wiring corrections. No external target access, SDK, downloads or live IPC during tooling development. Parent continues only after stable Coder and read-only Verifier PASS. Tool resources/evidence are TASK-206-owned; close all fake processes/handles and retain exact evidence until explicit maintainer retirement.

## Candidate and target

- Candidate: `dist/0.3.0-preview.1-task204-observation-presence-20261105`.
- Release manifest SHA-256: `e890bb9922194551f25ed5be4d626cbdaebed513bed7e7935cd031d2e9de784e`.
- Runtime manifest SHA-256: `1323684360040e5c15d516d389858519cf0ec9333805215bedae1673ef962707`.
- Target: user-created `G:\RiceProgram\Test\ResdbTest\ResdbTest_0`, Unity 2022.3.62f3, existing scope/profile/Base preserved.
- Existing Base: TASK-202 generation `3961a07f-e1df-4485-acd3-1ac97de947af`; prior `observation_gap` evidence remains immutable.

## Proposed live scope

One normal user close of target Unity, one backup and activation of the exact candidate, at most one user reopen, one explicit `Re-establish Observation`, one user Full with configured stop budget 120 seconds, one stdio connection, and exactly four tool calls through that connection. This available direct bridge entry is `LIVE_STDIO_PROTOCOL_NOT_REGISTERED_AI`; it does not establish actual registered AI invocation acceptance. No retry, reconnect, second recovery, second Full, query before the stated point, Pause/Resume, or real-project input edits. Other Unity projects remain untouched.

The target must be re-admitted after reopen: no compile errors, ResDB Ready, Formal Base active, five tools validated, exact project/instance/config binding and service owner identity. If the gate fails, stop before recovery or Full. The old epoch/gap diagnostic is captured before recovery. Any new gap, identity drift, unexpected worker, automatic Full, or extra control is first anomaly and stops the run.

## Fixed sequence and evidence

1. After startup and before recovery: `resdb_status({})`; expect the stored Base readable but freshness unavailable/baseline required.
2. Before Full: `res_get_base` for Material GUID `5a91c87dea0c4a638cfdf2cd5fc08b14`, `require_fresh=false`; expect the old complete Base and `baseline_required` for the new epoch.
3. User sets stop budget to 120 and submits exactly one Full. Wait up to 180 seconds; do not cancel or repeat. Validate new generation, same-new-epoch fence/prepared/applied chain, coverage and database identity.
4. After successful publication and applied confirmation: `resdb_status({})`; expect the new generation, correct coverage, same-epoch application and `caught_up`.
5. Final call: `res_get_base` for Animation GUID `69d0a4f6256c41d7be0674095f08d181`, `require_fresh=true`; expect complete Animation data with `freshness.state=fresh` and `reason=caught_up`.

Calls 1–2 are pre-Full controls, calls 3–4 are post-Full controls; the Full itself is a user UI action, not an MCP call. Each tool call has a 30-second budget and the four-call query budget is 120 seconds. Save complete JSON/stdio payloads and before/after protection snapshots; do not substitute counts or partial fields. Keep Unity open for the final 30-second read-only observation, then close the owned connection normally.

## Stop and evidence boundaries

First anomaly stops the sequence after preserving the complete response and current state. Do not infer historical causality from this run. A PASS covers this candidate, target, epoch and four calls only; it does not establish automatic maintenance, whole-project coverage, performance, long-term stability or public release readiness. If freshness remains unavailable after a successful recovery/Full, report the exact reason and do not retry within this card.

Allowed target changes are limited to the candidate runtime/package activation, normal Unity-generated package/runtime state, one recovery history/new epoch, and one Full's worker/publication/application records. Scope, profile, user resources, existing Base and prior evidence remain protected. Unknown ownership or active use is retained as an actionable stop; no process kill or broad cleanup.

## Authorization gate

Direct user authorization is recorded under this task's ignored evidence. Installation executed once and was verified by full payload hashes plus ownership/manifest exact inventory (246 installed files). Packages manifest/lock and old generation unchanged. Earlier preparation did not actually complete the promised four-call driver before installation; this omission is recorded, and no query/recovery/Full may proceed until its local validation/review completes. No reinstallation or repetition of consumed operations follows from tooling correction.

Completed: candidate installed once, old Base protected, user confirms reopened Ready/Formal Base/five-tool Validate. Snapshot sees exact owner/new runtime, no pending controls or current epoch diagnostic; not full startup-continuity or freshness proof.
Local driver and observer controls plus independent narrow reviews passed before connection. Live observer then stopped on FileNotFoundError; the missing path was not retained in the error report, so exact cause is unproven. Static recovery receipt passed and closeout protection passed, but post-recovery continuity/Full/freshness remain unverified. Unity remains open; all three owned live tool processes joined, bridge closed normally.

Next actor: User/Planner alignment.
Next action: consider local-only observer diagnostic/evidence-policy correction. This stopped attempt cannot consume remaining calls or Full without a new live grant. Preserve all prior failures; do not restart or reinstall automatically.
