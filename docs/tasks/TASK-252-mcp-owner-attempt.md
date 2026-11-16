# TASK-252: Continue recovery acceptance through Unity MCP

## Status and authority

STOP_BEFORE_RECOVERY. The user requested "请你通过这个mcp 对unity进行操作。然后我们继续"
after a successful read-only connection check. This is authority to continue the
same recovery/Full objective through the existing Unity MCP, including its
necessary local path repair and one new separately recorded attempt. TASK-250
remains STOP and is not resumed. No additional install/reopen is needed or allowed.

## Execution Profiles

- Execution mode: subagent
- Local preparation: TASK-251 Coder/Verifier, gpt-6.1-sol, inherited reasoning.
- Parent owns live sequencing and Unity MCP interactions.
- Final Verifier: resdb.verifier.deep, gpt-6.1-sol, inherited reasoning; read-only.

## Objective and scope

Use reviewed TASK-251 successor owner and unchanged TASK-248 guard, snapshot,
admission, proof and driver. Target only the already open user-created ResdbTest_0,
Unity 2022.3.62f3, instance ResdbTest_0@756321b28ad34287, project identity
70c8159b-a5f8-4eb2-bbc7-ee1f8eee8e1b. Reuse the current Ready session; the frozen
snapshot label `reopened` describes the initial opened-session capture and does
not authorize another restart. Evidence root: TASK-248 `live-attempt-252`;
phase snapshots: existing unoccupied `snapshots/task248/{reopened,recovered,postfull,final}`.
Occupied paths STOP; no deletion or alternate root retry.

One Recovery and one Full with 120-second stop budget via existing Unity MCP
`execute_code`. In-memory code in the parent-owned
`.codex-artifacts/task252-mcp-interaction/action-template.cs.txt` invokes the same
product entries as Project Control buttons, after binding, ready/control-slot,
current epoch, active owner wait lease/nonce and observer checks. The user's
explicit MCP instruction supplies confirmation; no modal UI or synthetic receipt
is substituted. No scripts/assets/package changes or direct control-file writes.
Save actual submitted code and full MCP responses beside that template.
An inspect-only invocation validates code/entry prerequisites before the attempt.

Preflight adjustment before any snapshot/staging/helper/attempt: the initial
inspect rejected supervisor state `Running` (no error, existing Service active),
not `Service ready`; its complete response is preserved. Source inspection shows
this means the current Editor lacks `readinessEstablished`. Current MCP-operation
continuation authority covers one product `RequestServiceReadiness(false)` to
confirm the existing running owner's transport before live admission. Record this
separate pre-attempt probe; do not bypass the UI readiness check or manually set
readiness flags. No RetryService, restart, repeated readiness request or alternate
target. If this readiness confirmation fails, stop before live staging.

## Frozen live budget and protections

One new attempt, first anomaly STOP, no retry/reconnect or remedial target action.
One owned stdio bridge; exactly four product query calls in the unchanged driver:
status before Recovery; old Material require_fresh=false after recovered proof;
status and fresh Animation require_fresh=true after new-generation proof.
Overall staging window <=1200s, RPC30s, aggregate tool time120s, final observation30s.
Unity MCP preflight/resource reads and the two control submissions are disclosed
separately from the four ResDB query calls; no extra ResDB query is permitted.
No install, restart, Retry Service, Pause/Resume, profile/scope/input/registration
edits, cleanup or publication. Preserve old Base and all historical evidence.
Readiness is rechecked immediately before each MCP action, and again in Unity.
Five-second heartbeat, 250ms publication lock, exact pinned helpers and sealed
proof expectations are unchanged. Empty journal expectation remains binding.

## Verification and ownership

TASK-251 local runtime and synthetic controls plus independent read-only narrow
review precede field work. Parent retains the owner session and pumps <=10s while
it monitors STOP every50ms. Owner exclusively owns original helper handles;
driver owns its bridge. Cancellation uses owner-cancel.json, never killing owner.
First STOP withdraws both actions. Preserve primary, secondary cleanup and full
closure receipts. bridge_release_unconfirmed is explicitly unresolved, reported
within30s, with parent retaining responsibility; no broad process lookup/kill.
Unity/MCP server are user-owned and remain open. Evidence is retained under repo
artifacts by maintainer until issue closure/approved reclamation; no orphan output.

Completion is diagnostic sequence evidence only, not product freshness, registered
AI, performance or release acceptance. Independent final review covers the actual
sequence/closure and original invariants, not an expanded audit.

## Result

TASK-251 local review PASS, 34/34 independent synthetic controls. Parent-owned MCP
action template static review PASS. Initial inspect correctly refused `Running`;
the single disclosed pre-attempt RequestServiceReadiness(false) succeeded and
inspect then passed with Service ready. This readiness probe is separate from
the frozen ResDB query budget; code/full responses are in task252-mcp-interaction.

Live admission PASS (155 package files, 246 runtime files, 108 protected files).
One bridge and one successful phase1 resdb_status call, 0.0740232 seconds query
time. Before Recovery submission, caller latched stale_observer_readiness at
2026-11-09T03:32:19.9753962Z (owner detection time). The immediate coordinator
recheck then rejected active_wait_nonce because the lease had been withdrawn;
the MCP Recovery invocation was skipped, and Full was never submitted.
Guard's observer_stop and observer's terminal_stop:cancel.json are downstream
shutdown evidence, not the initiating failure. No WinError32 was recorded here.

owner-closure.json: seven original helpers exited, both streams closed, no forced
termination, secondary_cleanup empty, resources_released=true, success=false.
Driver result records its original bridge exit_code=0 and one of four calls.
No retries/reconnections/attempt resumption. Unity and its user-owned MCP remain
open. Functional verdict: INCONCLUSIVE. Evidence status: PARTIAL. Failure is an
acceptance-tool readiness boundary; no product freshness/release conclusion.

Next: read-only review of the retained timing evidence and exact stale sample
availability; no further live operation under this stopped attempt.

Final independent review completed: closeout PASS, functional INCONCLUSIVE,
evidence PARTIAL. Caller STOP occurred ~20.435s after its prompt; this is not a
single-tick duration. Observer age starts at tick entry and includes subsequent
reads/validation/publication/scheduling; triggering latest/ready were not retained
before terminal overwrite. Current evidence cannot attribute the stale boundary
to slow tick, publication waiting, scheduling or Unity. See the complete
`task252-mcp-interaction/report.md` for the bounded finding and exact missing data.
Next local work is diagnostic preservation, keeping the one-second rule unchanged;
no repeated live operation is part of this closed attempt.
