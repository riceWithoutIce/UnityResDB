# TASK-259: Gap recovery live retry

## Status

READY_FOR_PARENT_FIELD_ENTRY. Parent: TASK-258. TASK-257 is closed STOP and is
never resumed; its root and snapshots remain occupied evidence.

## Execution Profiles

- Execution mode: session (parent coordinates existing Unity MCP)
- Coder: none; Verifier: none
- Parent uses the current user-owned ResdbTest_0 Unity/MCP session

## Objective and authority

Run one fresh field attempt using the reviewed TASK-258 heartbeat-aware gap entry.
The existing continuation authority covers this new bounded attempt under the same
recovery/Full/query objective. No new installation, restart, registration,
scope/profile/input edit, Retry Service, Pause/Resume, direct control write,
cleanup or publication is introduced.

## Limits

- New root exactly `.codex-artifacts/task248-guard-candidate-wiring/live-attempt-259`;
  new snapshots exactly `task256/snapshots/task259/{reopened,recovered,postfull,final}`.
  Reject occupied/drifted paths and do not reuse TASK-257.
- One existing bridge, one Recovery, one Full at 120 seconds, and four ResDB calls:
  status before Recovery; Material after recovery; status; fresh Animation after
  Full. First anomaly STOP, no retry/reconnect/hidden Recovery.
- Gap heartbeat is diagnostic only. Stable identity/session/epoch/queue/head/
  continuity/state=gap/Base/protected files and Service/OS identity remain strict.
  Recovery must yield a new observing epoch and receipt before Full; returned gap,
  stale new heartbeat, query mismatch or closure anomaly stops this attempt.

## Evidence

Retain complete responses, submitted code, snapshots, phase proofs, owner/bridge
closure and primary/secondary failures in the new root. Preserve all old attempts,
Base, scope/profile, inputs and cache exception. Distinguish live evidence from
TASK-258 local synthetic PASS.

## Result

Pending parent-coordinated attempt.

## Next

- Actor: Parent
- Action: Use the TASK-258 reviewed entry after an immediate MCP/readiness refresh.
