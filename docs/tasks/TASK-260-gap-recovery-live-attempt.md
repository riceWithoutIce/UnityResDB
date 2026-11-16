# TASK-260: Gap recovery clean attempt

## Status

READY_FOR_PARENT_FIELD_ENTRY. Parent: TASK-259. TASK-257 and TASK-259 roots and
snapshots are retained and never reused.

## Execution Profiles

- Execution mode: session (parent coordinates the current Unity MCP)
- Coder/Verifier: none; TASK-259 static path review is complete

## Objective and authority

Use the reviewed TASK-258 heartbeat-aware gap entry once with a clean root after
TASK-259 stopped on occupied/invalid local staging paths. Existing continuation
authority covers this same bounded recovery/Full/query objective. No installation,
restart, Retry Service, Pause/Resume, configuration edit, cleanup or publication.

## Limits

- New root exactly `.codex-artifacts/task248-guard-candidate-wiring/live-attempt-260`;
  snapshots exactly `task256/snapshots/task260/{reopened,recovered,postfull,final}`.
  Reject all occupied roots and prior roots.
- One bridge, one Recovery, one Full (120 seconds), four ResDB calls in the fixed
  order. First anomaly STOP, no retry/reconnect or hidden control.
- Preserve unavailable gap semantics: stable identity/session/epoch/queue/head/
  continuity/state=gap/Base/protected files strict; gap heartbeat monotonic and
  diagnostic only. Recovery must yield a new observing epoch and receipt before
  Full; returned gap or stale new heartbeat stops.

## Evidence

Retain complete MCP/code/query/phase/closure evidence under the new root and keep
all prior roots immutable. Distinguish live evidence from local synthetic PASS.

## Result

Pending parent-coordinated attempt.

## Next

- Actor: Parent
- Action: Create and pass the clean-root successor entry, refresh MCP, then run once.
