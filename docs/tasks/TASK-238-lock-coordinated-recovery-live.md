# TASK-238: Lock-coordinated recovery live retry

PROPOSED / NOT EXECUTED — 2026-11-08. Parent: TASK-237 local derived observer
repair; TASK-235 remains an immutable STOP.

## Authority and decision

This card records a possible new operational effect; it does not authorize it.
The prior TASK-235 one-attempt grant was consumed by its first-error STOP and is
not reused. A user decision is required before any target read, process start,
Recovery, Full or stdio connection. Ordinary preparation and review are covered
by current development authority.

## Target and exact effects

Target only the user-created `G:/RiceProgram/Test/ResdbTest/ResdbTest_0`, with its
existing Unity 2022.3.62f3 and installed Formal Base runtime. Do not install,
restart, Retry Service, Pause/Resume, edit scope/profile/config/input, reset,
delete, or change assets.

If authorized, create fresh roots `live-attempt-238` and `snapshots/task238`; do
not reuse TASK-235 roots or evidence. Use the TASK-237 derived observer
`.codex-artifacts/task237-observer-lock-20261108/diagnostic_observer.py`, pinned
SHA256 `fa62abe1b2f0a2727df3ae0f8811b1c7c65597bc466e066ed5e875faebc8aff3`,
and its reviewed native reader. The observer must use the existing queue.lock
protocol; no producer error allowlist is added.

The new attempt permits exactly one user Recovery, one user Full with the existing
120-second configured stop budget, one owned stdio bridge connection and four
fixed calls:

1. phase1 `resdb_status` with the authenticated pre-Recovery gap proof;
2. phase2 old Material `res_get_base`, `require_fresh=false`;
3. phase3 `resdb_status` after independently verified Full publication;
4. phase3 Animation `res_get_base`, `require_fresh=true`.

Recovery, Full, each call, cumulative call time, final observation and closure
retain the existing TASK-235 bounds. First anomaly stops the attempt; no retry,
reconnect, second Recovery or second Full. Direct stdio evidence is not registered
AI acceptance and cannot claim freshness, performance, scale or release status.

## Admission and stop rules

Take a fresh snapshot and independently verify target identity, package/runtime
pins, Unity/Service PID/start/path/parent, old generation, empty journal,
heartbeat and no pending controls. Phase1 may admit only the authenticated empty
epoch Service gap branch from TASK-234 and must emit `observation_gap` with null
epoch/application fields. After Recovery, require a new producer/queue epoch and
`baseline_required`; after Full, independently verify fence → prepared → applied
→ lifecycle/result → generation/manifest/receipt/coverage and the recovered epoch
binding. Any gap, ownership ambiguity, stale/foreign record, path/reparse error,
or semantic mismatch stops the attempt.

Parent remains active during UI waits, samples the reviewed evidence reader and
promptly prevents further user actions after STOP. Close observer, collector,
guard, driver/bridge and attributable children cooperatively; retain actual exit
receipts and verify no owned resource remains. Original Unity/Service stay
user-owned. All historical STOPs and old generations remain protected.

## Evidence and verification

Use fresh task238 roots and the existing derived admission/driver/classifier
lineage, updating only the attempt identity and source pin for the TASK-237
observer. Do not use the old TASK-231 observer entry or reuse TASK-235 evidence.
The classifier can return only `READY_FOR_CHAIN_REVIEW` or `DIAGNOSTIC_ONLY`; it
never grants freshness automatically. Any user action after STOP is late evidence
and cannot resume the attempt.

## Next

No live operation is started by this card. The next action is a user decision on
the exact one-attempt Recovery/Full/four-call envelope above. If approved,
ordinary UI clicks within that envelope do not require repeated approval; a new
effect outside it requires a new decision.
