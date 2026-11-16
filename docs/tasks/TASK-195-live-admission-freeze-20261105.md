# TASK-195: Fresh live admission and recovery acceptance

## Status

STOP — first live admission attempt stopped, 2026-11-05.

- Parent task: TASK-194
- Target: `F:\work\ZT\Client`
- Candidate: existing `task191-owner-repair-20261105`; candidate identity must be freshly read and pinned during admission. No reinstall or upgrade is proposed.

## Execution Profiles

- Execution mode: session
- Entry: TASK-194 correction `prepare_bundle.py` followed by its current strict `coordinate.py`.
- Requested local profile: `resdb.coder.standard` / registered `gpt-6.1-sol`; reasoning inherited. The live operator is the user; actual model metadata remains unavailable.

## Objective

Run one fresh, bounded live admission and recovery-to-query acceptance after the historical TASK-192/TASK-189 observation gap. Establish current target identity and evidence first, require one new human recovery and producer/queue epoch, then one human Full and four fixed read-only queries. Preserve a first anomaly as terminal STOP.

## Required authorization

Before any target read, process query or UI instruction, User must separately authorize this exact card and current target/candidate. That authorization covers only one fresh admission bundle and one attempt with the budgets below. It does not authorize installation, restart, reset, deletion, reconnect, retry, or reuse of an old attempt.

## Scope and fixed budget

- One read-only current admission of target files, Unity/editor and Service owner process identity, current generation/database, diagnostics, pending controls, exact recovery history and frozen worker request set.
- One stdio connection using the registered five-tool allowlist; exactly four calls in two phases: status plus Material/Animation base reads before Full, then the remaining two fixed contract queries after publication. Complete structured/text payloads are retained.
- Exactly one user recovery, producing a new producer epoch and queue epoch; recovery must occur only after observer armed acknowledgment and all phase-1 readiness gates.
- Exactly one user Full/Rebuild with configured stop budget `120` seconds; user performs the UI action. The coordinator never performs human actions.
- Existing bounded human recovery wait `1200` seconds, unchanged five-second heartbeat/gap rule, and unchanged post-query observation window.
- Fresh non-overlapping evidence root. Every bundle input, candidate/config/executable identity, archive DB, query template, dependency and tool hash is pinned. Unknown, missing, changed or overlapping inputs refuse admission.

## Ordering and stop conditions

1. Confirm the user has closed or left the target in the state required by the preparation card; do not infer current state from historical screenshots or PIDs.
2. Build and review the current admission bundle. Check process PID/start/path, editor session, Service owner/lease, project/instance/config identity, generation, diagnostics, worker/history/preservation inventories and idle control directories.
3. Start the observer, recovery collector, stop supervisor, publication watcher and one protocol driver. Require current health and observer armed acknowledgment bound to the old producer/owner before exposing recovery instruction.
4. Any recovery before the barrier, producer/owner/epoch/generation mismatch, heartbeat stall at five seconds, stale health, pending control, process drift, invalid cursor, protocol mismatch, user cancellation or cleanup failure is terminal STOP. Revoke prompts and do not retry/reconnect.
5. After the new epoch passes bounded observation, release the first two fixed queries. Only after both pass and publication watcher is ready, expose the single Full instruction. Require same-epoch publication/applied/fence/prepared receipts before the remaining two queries.
6. Close the one connection after the fixed calls and post-query observation. Perform final preservation once; report exact missing/unreadable/changed/unknown paths separately from the initiating error.

## Non-goals and boundaries

- No installation, package/runtime replacement, Unity restart, scope/profile change, Index submission outside the single user Full, deletion or cleanup of historical evidence.
- No automatic recovery, Full, retry, reconnect, fallback observer or compatibility manager.
- This card cannot claim freshness, whole-project coverage, performance, device, release or production acceptance from a generated or single-root result.
- Historical TASK-192 STOP and all prior evidence remain immutable reference records; they cannot satisfy current admission.

## Evidence and handoff

- Required bundle: `manifest.json`, `baseline-k.json`, `pre-recovery-admission.json`, `pre-recovery-diagnostics.json`, `live-proposal-final.json`, `protocol-config-k.json`, three exact templates and `archive/resdb.sqlite`.
- Required result: complete responses, recovery terminal chain, temporal observation, publication/applied receipts, process and preservation snapshots, exact call order/count and cleanup state.
- Operational entry after authorization: use the pinned TASK-194 correction source and its explicit Python runtime from the reviewed bundle; do not hand-edit JSON or substitute TASK-193 generated fixtures.
- Generated TASK-194 PASS is local tooling evidence only. Live/freshness evidence is `NOT RUN` until this card completes.

## Gate classification

- Functional hard gates: fresh identity admission, armed-before-recovery ordering, new epoch and five-second continuity, exact one-connection/four-call budget, same-epoch publication, fail-closed first anomaly and preservation.
- External prerequisite: explicit User authorization and current target readiness; current target state is unknown.
- Evidence warning: no live PASS may be inferred from historical or generated receipts.
- Functional verdict: STOP before recovery/Full/query acceptance
- Evidence status: PARTIAL — one query-manager-unavailable receipt

## Next

- Actor: User/Planner
- Action: review this exact scope. If authorized, first perform only the required target readiness/closure step; the operator will then create and review the fresh admission bundle before any recovery or Full prompt.

## Attempt 1 — terminal STOP, 2026-11-05

User authorized this card. Read-only target/process admission observations were collected, then the first registered `mcp__unity_resdb.resdb_status` call returned `query_unavailable: The project Query Manager is unavailable`. Fixed budget consumed: one status call; recovery 0; Full 0; subsequent queries 0; retries/reconnects 0. No target files were written and no UI action was requested. Evidence: `.codex-artifacts/task195-live-admission-20261105/live-attempt-1/result.json` and `conclusion.md`. This attempt is terminal and must not be resumed or converted into a PASS. A future run needs separate authorization and fresh current admission after the query-manager issue is resolved.
