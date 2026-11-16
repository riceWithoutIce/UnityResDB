# TASK-263: Gap recovery live final attempt

## Status

READY_FOR_PARENT_FIELD_ENTRY. Parent: TASK-262. Roots and snapshots 257, 259, 260,
261 and 262 are immutable evidence and excluded.

## Execution Profiles

- Execution mode: session (parent coordinates current Unity MCP)
- Coder/Verifier: none; TASK-262 full-tree review is complete

## Objective and authority

Execute one clean field attempt with the reviewed heartbeat-aware gap admission.
Existing continuation authority covers the same bounded Recovery/Full/four-query
objective. No installation, restart, Retry Service, Pause/Resume, config edit,
cleanup or publication.

## Limits

- Exact new root `.codex-artifacts/task248-guard-candidate-wiring/live-attempt-263`;
  snapshots `task256/snapshots/task263/{reopened,recovered,postfull,final}`. Reject
  every prior or occupied root.
- One bridge, one Recovery, one Full (120s), fixed four ResDB calls, first anomaly
  STOP; no retry, reconnect or hidden control.
- Stable gap identity/session/epoch/queue/head/continuity/state/Base/protected data
  strict; heartbeat/timestamp monotonic diagnostic only. Recovery must create a new
  observing epoch and receipt before Full; returned gap/stale heartbeat/query or
  closure anomaly stops.

## Result

Pending parent-coordinated attempt.

## Next

- Actor: Parent
- Action: Create/review complete 263 tree, refresh MCP and run once.
