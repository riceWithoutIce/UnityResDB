# Maintenance state machine POC

TASK-361 is an isolated, standard-library Python policy model for the direction in
[TASK-360](../../../../docs/tasks/TASK-360-background-pause-resume-behavior.md).
Nothing imports this module from the Editor, Service, runtime, packaging scripts,
or formal protocol. It has no filesystem, process, network, Unity or queue adapter.

Run from this directory:

```powershell
python -B -m unittest -v test_maintenance
```

## Model and observable behavior

- `Binding` fixes project/instance/Editor session/config/scope/profile and current
  producer epoch, queue epoch and continuity revision. `owner_id` is separate.
- `Coordinator.create(..., enabled=False)` is disabled by default. Its caller is
  trusted to supply an explicit, already-authorized binding and finite `Limits`.
  This constructor is not an authorization service.
- `begin(observation)` reserves a parent attempt and episode allowance. A known
  gap requires first-gap evidence and selects Recovery; `baseline_required`
  selects Full; fresh selects no work. Repeated notifications coalesce. Pending
  or unknown freshness does not select a command.
- `plan_child` records a child **submission intent**, not an executable command.
  `submitted` records a durable submission reported by a hypothetical adapter.
  `finish` records the bound result. Each attempt has at most one Recovery and one
  Full. Slot emptiness and missing replies never create another child.
- Recovery success requires both new epochs and a new continuity revision while
  preserving the complete project/instance/session/config/scope/profile identity.
  A fresh baseline observation and all gates are rechecked before Full. No old
  applied value is carried forward by the model.
- Full success records publication separately from `verify`. Completion requires
  current full binding, `fresh` and a nonempty generation matching both this
  attempt's Full result and its applied generation. Stored publication alone is
  insufficient. Receipt/fence/chain authenticity remains an adapter responsibility.
- Every safety gate is explicit: compile, import, reload, test, play, closing,
  Service controls, Service worker, owner, configuration. In this model `True`
  means **known safe**; `False`/`None` prevent a child. `ready_ms` must reach the
  explicit stability requirement. A caller supplies this evidence; the model
  cannot measure Editor busy state or a real stability window.
- Pause/disable forbid new children but leave already submitted children intact.
  Their eventual results can still be recorded, including a generation published
  after a timeout. No cancel API is claimed. Paused/disabled waiting still consumes
  elapsed budget. Reenable never resets a terminal STOP/UNKNOWN or its budgets.
- A new episode requires a successfully completed predecessor, a new continuity
  identity relative to its origin, new first-gap evidence, remaining time and
  episode allowance. Failures remain locked. Binding/owner changes stop progress;
  a late old result can be retained but cannot advance the workflow.
- `query` only returns a read decision. It cannot mutate the coordinator, create
  work, or silently replace strict fresh with stored.

## Time, snapshots and crash boundary

All `Limits` are explicit and positive except stability may be zero. The test
fixture uses wait=100ms, attempt=500ms, total=900ms, lifetime=2000ms,
stability=20ms and two episodes. **These are artificial test values, not product
defaults, recommendations, or inherited live budgets.** Time is an injected
nonnegative integer increment. NaN, infinity, fractions, booleans and negative
increments are rejected. Authority lifetime advances even while idle/disabled;
active attempt time, cumulative time and phase waiting time are persisted counters.
The attempt budget includes Recovery, Full and waits; no separate child cap is
implemented. Episode allowance is reserved at parent creation.

`to_json` serializes the complete trusted model. `from_json` preserves counters and
identities and checks budget accounting. Any **active** restored parent, including
parent-without-child, submission intent, running child, Recovery-finished and
published-but-unverified phases, becomes UNKNOWN. It never redispatches. A known
terminal result may still be recorded; it cannot unlock that UNKNOWN. Successful
completed snapshots can accept a genuinely new episode within the same limits.

This is deliberately conservative restart behavior, not a claim of recoverable
exactly-once production execution. There are no atomic writes, locks, flushes,
transaction logs, strict untrusted wire codec, actual claims, fs crash testing,
clock/downtime accounting or lifecycle adapters. A real owner must secure storage,
measure monotonic elapsed time and downtime without refund, bind genuine reports,
and implement submission/cancel reconciliation before product integration. This
POC does not freeze a new production schema, path, protocol or default parameter.

The original 28 test traces cover normal gap/direct-baseline/no-work branches, all busy and
unknown gates, stability, seven active crash stages, budgets/restarts/expiry,
disable versus cancel, duplicate/new episodes, stale/unknown/out-of-order results,
binding/owner changes, publication versus freshness and query immutability.

Only short-lived in-memory objects are created while tests run; Python owns and
releases them on exit. Source and immutable task evidence remain for review.
No persistent POC state directory is automatically created or garbage-collected.

## TASK-362: real local fixture files, fake queue reconciliation

The subsequent isolated adapter in `fixture_store.py` exercises real files under
an `OwnedSandbox`, which creates its own exclusive `TemporaryDirectory`. It never
accepts an arbitrary existing external parent as writable authority. Each Store
must create a new single child root; `load` is restricted to the same live sandbox
capability, its exact owner marker and fixture name. Nested/absolute/traversal
names, symlink/reparse ancestors and unknown entries are rejected. Tests retain an
external sentinel and assert unchanged bytes. Reparse checks run deterministically;
the additional real symlink branch runs only if Windows allows symlink creation.
These are single-process owned-root checks, not adversarial filesystem/TOCTOU or
cross-process exclusion guarantees. TemporaryDirectory owns cleanup on success,
test failure and context exit. A fixture context cannot be resurrected after exit.

Run the combined, dependency-free suite:

```powershell
python -B -m unittest -v test_maintenance test_fixture_store
```

The initial 54-test pass consists of the unchanged original 28 tests and 26 new
file traces. Fixtures write a parent/model snapshot, fixed child-ID request,
matching ack and matching result. Records have canonical payload SHA256 envelopes.
A parent snapshot fixes the child ID/hash before request creation; creation uses
exclusive mode and never overwrites a mismatching ID. Ack and result reference
the same request hash. A complete identical record is idempotent. Missing original
requests, missing previously observed ack/results, orphan files, partial JSON,
hash/content drift, unknown owners or read failures raise `FixtureUnknown` and
retire the handle. A dedicated error may be returned instead of fabricating a
usable model when its parent snapshot is unreadable.

The injected crash points cover parent-only, child intent, partial request,
request-before-ack, ack-before-model-save, result-before-model-save and snapshot
temporary-file boundaries. `load` reconciles only known fixed child IDs with all
binding/hash checks; it never creates a request. A request without ack stays an
intent until the fake gateway explicitly acknowledges that existing ID. A result
without saved model confirmation is absorbed once after exact binding checks.
An unexplained parent without child or leftover snapshot temp file is UNKNOWN.
`Coordinator.from_json` itself still makes every active restore UNKNOWN; only the
new, explicitly selected fake adapter can restore an explainable original child.
Snapshot file replacement is atomic at that file boundary only; this is not a
cross-file transaction or a power-loss durability guarantee. Flush/fsync are used
on fixture file writes; no directory-fsync, kernel-crash or killed-process claim.

Reopening a Store within the live sandbox invalidates its older handle. The
snapshot digest is compared before save to reject unexpected snapshot changes.
This enforces this fixture's exclusive lifecycle and covers stale-object writes;
there is no multi-process compare-and-swap or lease framework. Raw Store/model
internals are test harness state, not an untrusted API or a security boundary.

Time remains synthetic and explicit: each operation supplies an integer checkpoint
and a fixed clock identity. The snapshot persists both. Restore charges the full
nonnegative gap since the previous durable checkpoint, including synthetic
downtime, before reconciling progress. Missing/changed/backward clock inputs stop;
there is no zero default. Successful repeated loads at the same checkpoint do not
refund or double-charge time. No actual system clock, OS restart identity, clock
trust, restart after machine boot or real Service downtime accounting is proved.
Read-only `query` performs no file write; disable/stop retain original submitted
work and observable late publication while forbidding new work.

`arm_checkpoint` adds one explicit model path: after verified current Full success,
the caller may durably record a checkpoint with the same full binding/generation
and fresh/applied proof. It can authorize the first later gap in the same
continuity identity (needed after a direct-baseline Full). It is consumed by parent
reservation; replay cannot rearm a failed/consumed episode. New first-gap evidence
is mandatory and same-gap replay/attempt-time gap still stops. Without an explicit
arm, the original same-continuity rejection oracle remains unchanged. As with all
observations here, chronology/authenticity of checkpoint/gap proof is supplied by
the hypothetical adapter rather than independently established from Unity.

### Production compatibility remains absent

This fake gateway reserves an ID before its exclusive request write. Existing
production Recovery and Full enqueue entry points generate their own GUIDs; this
adapter is **not compatible with those APIs** and changes no real protocol.
Recovery's public `ObserveResult` reads a fixed ack while per-ID history readers
are private; Full's Editor-side request/claim/ack readers are slot based. Existing
Service lifecycle receipts have per-ID/hash building blocks, but they do not close
every pre-Service-observation window or expose this reconciliation to the Editor.
Production worker lookup also revalidates current configuration/profile/manifest,
and complete busy test/reload getters are not yet available. Integration requires
a separately defined reserved-ID/receipt/reconciliation seam and trustworthy gates.
This file exercise therefore proves neither production exactly-once submission,
safe automatic maintenance, genuine fresh evidence nor Unity/ZT behavior.

TASK-362 narrow repair adds five submit-path tests (59 combined tests total).
Before either reusing an existing child or reserving a new one, `submit` now
reconciles the complete original ledger. Existing-child calls still apply current
binding and gap policy, including changed first-gap evidence while Recovery runs;
disabled/stopped originals remain observable without creating replacement work.
Missing/drifted predecessor request, ack or result blocks the next Full before any
file write. The original Verifier findings and 54-test initial result remain in
their evidence roots; the repaired result does not erase those earlier gaps.
