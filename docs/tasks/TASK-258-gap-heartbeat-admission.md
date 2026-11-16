# TASK-258: Allow latched gap heartbeat

## Status

TODO. Parent: TASK-256; field boundary: TASK-257 STOP_BEFORE_RECOVERY.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Model: gpt-6.1-sol; native inherited reasoning, no override
- Selection reason: narrow correction to the initial gap admission contract

## Objective

Correct the initial gap branch after TASK-257 showed that Unity continues to
advance the producer heartbeat and `updated_utc` while producer state remains
`gap`. Preserve strict sealed identity/state/head/Base and native process binding,
but do not require the entire producer document to be byte-identical. Heartbeat
progress is diagnostic only and must never make the old gap fresh or available.

## Scope and authorization

Use the reviewed TASK-256 bundle as the sole candidate, preserving its before-fix
and P2 review evidence. Change only the selected snapshot/admission/Monitor/Caller
and focused checks needed for this correction. A stable gap branch binds all
identity and continuity fields, `state=gap`, epoch/queue/head/continuity, editor
session/process, old Base and protected records. It admits heartbeat_sequence and
updated_utc only when their types and chronology are valid and the state remains
unavailable. No product source, Unity/MCP, consumer, install, restart, deletion,
Git mutation or real protocol access. The prior TASK-257 root is occupied and
must never be reused; any future field attempt requires a new root and fresh
evidence under existing stage authority.

## Constraints

- Do not use gap heartbeat or timestamp for producer freshness, continuity or
  Recovery authorization. Keep explicit `observation_state=unavailable`,
  `observation_reason=observation_gap`, `producer_heartbeat_fresh=false`.
- Reject identity, editor/session, epoch, queue, head, continuity, state, Base,
  process, protected-file, nonmonotonic heartbeat or malformed timestamp changes.
  Reject returned gap after recovery and preserve strict new observing heartbeat.
- The raw-byte digest check remains valid for immutable stable fields or must be
  replaced by an independently checked canonical stable projection; do not accept
  arbitrary producer rewrites. Test whitespace-only rewrite that changes no stable
  fields, stable-field tampering, heartbeat regression and valid monotonic advance.
- Preserve TASK-253 timing/refusal, TASK-248 guard/driver, 1s/5s/250ms limits,
  Full120/four-call budget, first-anomaly STOP, original owner lifecycle and all
  prior evidence. Python bytecode remains disabled.

## Acceptance and verification

- Focused actual selected Monitor/Caller tests: valid gap heartbeat advance passes
  as unavailable; unchanged old gap passes; whitespace rewrite of only stable
  representation is rejected unless canonical stable projection is unchanged by
  the declared rule; stable field/epoch/head/state tamper rejects; heartbeat
  regression/timestamp rollback rejects; authorized new observing handoff passes.
- Re-run wiring and owner regressions only. Independent Verifier confirms changed
  semantics and stable snapshot/pins; no live operation by either local role.

## Result

Pending Coder and independent Verifier.

## Next

- Actor: Coder
- Action: Implement the narrow heartbeat-aware gap admission correction.
