# TASK-257: Gap recovery live attempt

## Status

READY_FOR_PARENT_FIELD_ENTRY. Parent: TASK-256. This is a new attempt; no prior
STOP is resumed.

## Execution Profiles

- Execution mode: session (parent coordinates the existing Unity MCP)
- Coder: none
- Verifier: none; TASK-256 independent local review is complete
- Parent uses the current user-owned Unity/MCP session; no new session or endpoint

## Objective

Use the reviewed TASK-256 entry once against the already prepared ResdbTest_0 to
test the supported initial producer-gap path: capture old gap as unavailable,
perform exactly one authorized Recovery through Unity MCP, require a new observing
epoch and receipt, perform one Full with the existing 120-second budget, then run
the fixed four query calls. A local PASS remains separate from live freshness or
release acceptance.

## Authorization envelope

Inherited from the user's continuation of the existing recovery/Full objective and
prior bounded live authority. This card adds one fresh, independently recorded
attempt under the same target/effects and does not revive TASK-252 or any earlier
attempt. No installation, restart, Retry Service, Pause/Resume, profile/scope/input
or MCP registration changes, direct control-file writes, cleanup or publication.

## Live limits and protections

- Target only the existing user-created `ResdbTest_0` Unity 2022.3.62f3 session,
  project identity and instance already bound by TASK-255/252. Refresh identity and
  readiness immediately before each action.
- One field root only: `.codex-artifacts/task248-guard-candidate-wiring/live-attempt-257`;
  snapshots only under TASK-256 `snapshots/task256/{reopened,recovered,postfull,final}`.
  Occupied or drifted paths stop. No alternate root or retry.
- One existing stdio bridge and exactly four ResDB calls: status before Recovery;
  old Material require_fresh=false after recovery proof; status; fresh Animation
  require_fresh=true after Full proof. Unity/MCP readiness checks and the two
  control submissions are outside this four-call budget.
- One Recovery and one Full (120 seconds), first anomaly STOP, no retry/reconnect,
  no hidden preliminary Recovery. Parent retains owner and pumps its stop monitor.
  Keep 1-second observer age, 5-second new-observing heartbeat, 250ms lock,
  immutable old gap, exact receipts and original 248 guard/driver semantics.
- If the target gap is not the sealed supported empty-journal shape, or Service /
  Editor identity is stale, stop before Recovery. If Recovery does not produce a
  new observing epoch, stop before Full. Returned gap, stale heartbeat, receipt,
  query or owner closure anomaly is terminal for this attempt.

## Evidence and ownership

Keep complete raw MCP responses, submitted in-memory code, snapshots, phase proof,
owner/bridge closure and primary/secondary errors under the new root. Unity and
its MCP are user-owned. Close every helper/stream cooperatively; never kill or
search unrelated processes. Preserve all earlier artifacts, old Base, inputs,
scope/profile and the retained cache exception.

## Result

STOP_BEFORE_RECOVERY. The guarded entry created the fresh reopened snapshot and
staging root, then admission stopped before owner/observer/bridge creation because
the producer's heartbeat advanced while its state remained `gap`. Old snapshot
heartbeat was 4830 / updated `2026-11-09T04:37:07.8449913+00:00`; the current
producer was still the same project, instance, editor session, epoch, queue epoch,
head sequence, continuity revision and `gap` state, but heartbeat was 4890 with
updated `2026-11-09T04:38:13.0681076+00:00`. No Recovery, Full or query was
submitted (four-call usage zero). This is a tooling admission mismatch, not a
Unity identity failure. The attempt root and snapshots are retained and must not
be reused. Functional verdict: INCONCLUSIVE; evidence status: PARTIAL for the
pre-Recovery boundary. Parent owns the retained evidence.

The local TASK-256 raw-byte fix is therefore superseded for live gap entry: the
stable producer identity/state/head/Base fields remain sealed, while heartbeat and
updated timestamp are allowed to advance monotonically and remain explicitly
unavailable (never freshness evidence). A new local correction and independent
review are required before another fresh attempt.

## Next

- Actor: Parent
- Action: Read-only refresh of the existing MCP instance, then run the guarded
  TASK-256 entry once if all preconditions are met.
