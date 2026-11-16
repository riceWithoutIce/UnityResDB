# Reviewed scope replacement

Project Control → Setup → Advanced / Diagnostics → Change Resource Scope is the normal
entry. Change only authoritative roots/excludes, preview, review old/new coverage and
the retained published generation, then explicitly confirm Apply. With a published Base
the window selects PreviewPublishedScopeReplacement/ApplyPublishedScopeReplacement;
without one it retains PreviewScopeTransition/ApplyScopeTransition.

Preview performs no stop or binding mutation. Apply owns one Supervisor operation,
disables other control actions in this window and shows admission, graceful-exit,
commit and readiness states. Closing the window cancels an in-flight precommit operation.
Other clients are not closed by this flow. A new scope never automatically activates a
profile or starts Full: reactivate the desired Build Profile and explicitly submit a new
Full baseline. The retained old Base describes the old scope only.

The committed replacement retains a bounded `scope-handover.json` pointer and an
identical immutable record in its scope-transition archive. It binds the exact source
and target canonical bindings, prior active pointer and prior producer bytes. The
current binding must be the exact target and the archive/history must validate before
the prior Base can be treated as a retained predecessor. The Service and Full worker
validate that database under its source configuration; it is never a current baseline.
Current status reports `scope_baseline_required`, with no generation/coverage, while
current resource/page queries refuse the prior configuration. Strict database/query
identity checks remain unchanged. A valid current Base no longer needs this historical
retention admission.

The transition holds the formal journal lock across capture, commit and retirement.
After commit the exact prior producer pointer is moved into the owning transition
archive as `producer.retired.json`; old epochs and their receipts remain in place.
No prior watermarks are reused. If commit succeeds but retirement is interrupted,
new-configuration capture may finish only this exact receipt-bound retirement before
starting a new epoch. A changed, foreign or malformed producer is refused. No Recovery,
profile activation or Full follows automatically.

## Admission and ownership

The Editor revalidates the reviewed source/target records and active pointer. It refuses
pending/claimed commands, worker/application/transition/recovery lock contention, foreign
or malformed owner records, stale heartbeat, mismatched PID/start or runtime executable.
Idle is a coordinator state, not process exit. Both Idle and the no-first-Base Stopped
coordinator phase can describe a live but work-free host; only unpaused, non-closing,
zero-worker/task host state can accept shutdown, and the Service independently rechecks
binding, runtime, owner, deadline and control/ownership files before it returns normally.

The `scope-service-stop/active.json` request is outside ordinary command slots. It binds
operation UUID, whole binding record/config, owner launch/PID/start, executable path/hash,
Editor PID/start and a 30-second deadline. The Service writes an immutable request-hash
bound service acceptance/refusal. Acceptance is not exit proof. The Editor observes the
same admitted process exit and exclusive Service/worker/application locks before Apply;
the original transition then acquires/holds its authoritative locks and rechecks receipts
through commit. No process is killed and no command slot is cleared for admission.

Normal host return unwinds query broker/listeners, query sessions and lease ownership.
An accepted request cannot affect a new Service owner: requests are owner-bound, terminal
records prevent replay, cancellation/Editor exit invalidates them, and deadlines expire.
Relaunch is suppressed by the live Supervisor operation only through stop and apply.
After success/refusal/cancel/error it releases suppression and uses ordinary readiness
under the authoritative resulting binding. Readiness failure is displayed explicitly.
Errors after a partial commit inspect/report whether the target binding actually committed;
they never claim rollback. Primary and terminal-record/cleanup errors are retained together.

## Reload and retained state

The operation is not serialized and cannot reapply across domain reload. Before reload or
Editor exit it records cancel/outcome when possible; a new domain terminalizes a request
left by its interrupted Editor, never replays Apply, then uses ordinary supervision. A
different live Editor owner is refused. Malformed/unbindable lifecycle state grants no
stop authority and requires inspection rather than silent deletion. The Service ignores
unparseable stop records. Valid completed requests retain immutable service, cancellation
and outcome receipts under the explicit scope operation UUID; a later operation replaces
the active pointer only after terminal outcome. These small history receipts are product
control evidence, retired only with their owning project control history.

Local TASK-314 evidence covers actual compiled product paths and an isolated child host.
Native Unity window rendering, real target installation, MCP, freshness and new Full
acceptance remain separate; none follows from standalone compile or fixture PASS.
