# TASK-262: Gap recovery final bounded attempt

## Status

READY_FOR_PARENT_FIELD_ENTRY. Parent: TASK-261. All prior roots 257, 259, 260 and
261 remain immutable evidence and are excluded.

## Execution Profiles

- Execution mode: session (parent coordinates current Unity MCP)
- Coder/Verifier: none; TASK-261 successor admission review is complete

## Objective and authority

Run one clean attempt through the reviewed heartbeat-aware initial-gap entry. The
existing continuation authority covers this same Recovery/Full/four-query objective.
No install, restart, Retry Service, Pause/Resume, config edit, cleanup or publish.

## Limits

- Exact new root `.codex-artifacts/task248-guard-candidate-wiring/live-attempt-262`;
  snapshots `task256/snapshots/task262/{reopened,recovered,postfull,final}`. Reject
  all prior/occupied roots.
- One bridge, one Recovery, one Full 120s, fixed four ResDB calls and first-anomaly
  STOP; no retry/reconnect/hidden control.
- Initial gap binds stable identity/session/epoch/queue/head/continuity/state/Base/
  protected data. Heartbeat/timestamp can advance monotonically for diagnostics only.
  Recovery must produce a new observing epoch and receipt before Full; returned gap,
  stale heartbeat, query or closure anomaly stops.

## Result

Pending parent-coordinated attempt.

## Next

- Actor: Parent
- Action: Create/review clean 262 successor, refresh MCP, and execute once.
