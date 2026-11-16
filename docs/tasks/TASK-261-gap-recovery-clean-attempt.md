# TASK-261: Gap recovery clean field attempt

## Status

READY_FOR_PARENT_FIELD_ENTRY. Parent: TASK-260. Roots/snapshots of 257, 259 and
260 are retained and immutable; none may be reused.

## Execution Profiles

- Execution mode: session (parent coordinates current Unity MCP)
- Coder/Verifier: none; successor command-path review is required before entry

## Objective and authority

Run one fresh field attempt using TASK-258's reviewed heartbeat-aware initial gap
admission. Existing continuation authority covers the same bounded Recovery/Full/
query objective. No installation, restart, registration, scope/profile/input edit,
Retry Service, Pause/Resume, cleanup or publication.

## Limits

- New exact root: `.codex-artifacts/task248-guard-candidate-wiring/live-attempt-261`.
  New snapshots: `task256/snapshots/task261/{reopened,recovered,postfull,final}`.
  Reject all prior roots and occupied paths.
- One bridge, one Recovery, one Full at 120 seconds, fixed four ResDB calls in the
  existing order, first anomaly STOP, no retry/reconnect or hidden controls.
- Stable gap identity/session/epoch/queue/head/continuity/state/Base/protected files
  stay strict. Gap heartbeat is diagnostic only. Recovery must yield new observing
  epoch and receipt before Full; returned gap or stale new heartbeat stops.

## Result

Pending parent-coordinated attempt.

## Next

- Actor: Parent
- Action: Create/review a fully self-contained 261 command entry, refresh MCP, run once.
