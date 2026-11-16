# TASK-256: Explicit initial gap entry

## Status

CODER_STABLE_AWAITING_INDEPENDENT_REVIEW. Parent task: TASK-255; successor to reviewed TASK-254 wiring.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Model: gpt-6.1-sol; reasoning inherits main session at each dispatch, no override.
- Selection reason: recovery state transitions across sealed admission and owner tooling.

## Objective

Permit the existing recovery acceptance toolchain to start from an explicitly
unavailable, latched producer gap. TASK-255 identified a mismatch between the
product recovery contract (gap or observing) and observing-only tool admission.
Do not represent old gap heartbeat as fresh, erase the gap or relax restored
observation checks. Produce a stable locally verified successor for parent use.

## Scope

Primary location: `.codex-artifacts/task256-gap-entry-wiring`, necessary successor
caller/observer/snapshot/admission/configure/launcher/binding/owner adapters and
focused synthetic checks. Reuse immutable reviewed dependencies by exact path/hash
where unchanged; copy only necessarily changed modules. Select modules explicitly
and reject foreign cached imports. Never modify prior bundle sources or pins.

Future field root is exactly `.codex-artifacts/task248-guard-candidate-wiring/live-attempt-257`
because unchanged guard CLI restricts its parent. Fresh snapshots belong inside
TASK-256 at `snapshots/task256/{reopened,recovered,postfull,final}`. Reject occupied
roots, wrong siblings and reparse traversal. No historical attempt is resumed.

## Authorization envelope

Source: user's autonomous workflow alignment, existing MCP recovery/Full objective
and current continuation. Necessary implementation, direct dependencies, debugging,
focused validation and independent review need no repeated approval. This card
adds no product semantics or external effects. Parent alone coordinates any later
field prerequisite/attempt under its existing stage authority and separate fresh
budget/evidence. Coder/Verifier perform no consumer reads or Unity/MCP calls,
installation, launch/restart, real protocol/product helper, deletion or Git mutation.
Preserve unrelated dirty state, inputs, installed package/runtime, scope/profile,
published Base, old STOPs and retained cache exception. No AIServer Memory/Wiki.

## Constraints

- Initial gap is a separately declared unavailable branch. Bind exact sealed old
  state/epoch/head/Base and native Editor/Service identities. Its producer heartbeat
  may be stale and must remain labeled unavailable; do not reset or rewrite it.
- Keep active Service identity, advancing fresh Service heartbeat, editor/session
  binding, protected files and no pending controls. Derive initial observation_gap
  response independently from product contract; do not reuse journal_lock-only
  service-gap assumptions or derive expected fields from actual query output.
- Admit only the sealed supported journal shape. If necessary shape semantics
  cannot be established from product/source/synthetic evidence, report that exact
  limitation; never widen acceptance speculatively.
- Exactly one authorized Recovery transitions to a validated new observing epoch
  and receipt. Reject unapproved epoch/state/head changes and any returned gap.
  Thereafter retain strict five-second advancing producer heartbeat and existing
  Full/receipt proof. Observing-entry behavior must remain unchanged.
- Retain one-second observer evidence age, tick-entry monotonic semantics, 250ms
  lock, selected TASK-253 exact refusal/timing diagnostics, first-anomaly STOP,
  one bridge/four calls and Full120. Original TASK-248 guard and actual query
  driver remain unchanged. Preserve primary and secondary failures distinctly.
- Bound PowerShell runtime from TASK-251; validate runtime/pins/full canonical
  config and exact role argv before consumer-dependent operations. No fallback.
- Own all synthetic child handles/streams; close on success/failure/cancel. Python
  bytecode disabled in parent and every child. Retained evidence belongs to parent
  until issue closeout and approved reclamation; no unowned disposable content.
- Sole Coder writer, then stable read-only independent Verifier. Parent does not
  duplicate running source review. Local iterations are proportionate AI decisions.

## Acceptance Criteria and Verification

- Explicit gap entry passes synthetic sealed state and independent expected proof
  checks with stale producer heartbeat; wrong identity, old state/head/Base drift,
  inactive/stale Service, pending controls and unauthorized epoch changes reject.
- Validate Recovery-to-new-observing handoff, returned gap and stale/new producer
  heartbeat rejection. Confirm observing branch and receipt/Full proof unchanged.
- Exercise actual selected caller/Monitor integration, not only source-string or
  mirrored checks; retain TASK-253 refusal/timing behavior and 1s/5s/.250s limits.
- Focused canonical config/argv/path/pin/runtime and protected-state mutations
  reject before target runners. Parse changed PowerShell. Reuse the existing
  owner-only 34 controls if lifecycle wiring changed; avoid full historical suites.
- Coder states exact command, tested entries, stable source/pin digests, model/
  reasoning limits, resource disposition and remaining evidence boundaries.
  Independent review is narrow to this change and necessary adjacent regression.
- Functional verdict and evidence class distinguish local synthetic from real
  Unity, protocol, freshness and field acceptance. No local PASS implies live PASS.

## Result

Functional verdict: PASS (local synthetic only). Independent Verifier pending.
Evidence status: COMPLETE for local synthetic gap-entry/wiring; live Unity/product/
protocol/freshness/field acceptance DEFERRED. Sole Coder writer released.

Exact commands: `D:/python/python.exe -B .codex-artifacts/task256-gap-entry-wiring/check_gap.py`
and `D:/python/python.exe -B .codex-artifacts/task256-gap-entry-wiring/check_wiring.py`.
Final focused results: `runs/gap-1794198238273350900/results.json` passed36/36;
`runs/1794198249803223700/results.json` passed87/87 wiring plus34/34 owner.
Bundle `RESULT.json`, `README.md` and `stable-coder-snapshot.json` retain commands,
source/product-contract digests, pins, tested roles, resources and boundaries.
Tool-pins SHA256: `76f727b02ceaa3d304a5962160760345a2fd54a5f60bda9c447f000c1ffb3de3`.

Explicit sealed initial gap is unavailable, with exact old producer/head/Base and
native identity binding. Empty journal only; no consumer shape was read. Product
state=gap independently determines empty unavailable/observation_gap phase1 proof.
Actual selected Caller/Monitor, unchanged248 guard and restored phase2/Full receipt
proofs were exercised. Original telemetry flags retain guard's strict inverse
invariant and are not producer health; separate observation_state/reason and
producer_heartbeat_fresh=false mark the old gap. Recovery must lead to a new
observing epoch; old changes/returned gap/stale Service or new heartbeat reject.
Original1s/5s/.250s, timing/refusal/STOP, receipt/Full and bridge/query budgets remain.

Profile resdb.coder.deep; registered dispatch model gpt-6.1-sol. Native reasoning
inheritance, no override; actual model telemetry and numeric reasoning level are
not exposed, so no stronger metadata assertion is made.
Old254's71 bound files digest-verified unchanged; no new bytecode cache, field
root or real snapshot created. Four retained253 caches untouched. All originally
owned synthetic handles/streams retired; earlier evidence retained under256 and
owned by parent until issue closeout/approved reclamation. No consumer/Unity/MCP,
real protocol/helper, installation/restart, deletion, Git mutation or AIServer
Memory/Wiki actions occurred.

## Next

- Actor: Independent Verifier
- Action: Read-only narrow review of stable TASK-256 result and necessary adjacent regression.


### Coder narrow P2 correction

Independent Verifier requested one P2: parsed-object equality allowed a whitespace-
only rewrite of sealed old gap producer bytes. It did not assert false freshness.
Original reproduction remains at bundle `runs/verifier-raw-gap-1794198493398757500/results.json`.
Before-fix stable Result/snapshot/pins and changed sources are preserved under
`revisions/before-p2-raw-gap`; reviewer evidence was not modified.

Fixed Monitor to hash its already once-captured producer raw bytes and bind the
sealed snapshot producer record digest while on the initial old gap, alongside
existing parsed checks. It publishes `producer_raw_sha256`; actual Caller requires
the same sealed digest. No mutable-file reread or policy/heartbeat weakening.

Same exact commands above: final gap `runs/gap-1794198601068776800/results.json`
passed42/42 including six raw-binding controls; final wiring
`runs/1794198602140416700/results.json` passed87/87 plus34/34 owner. Counted
producer capture remains exactly once; actual Monitor/Caller reject whitespace
rewrite and missing/mismatched digest and accept restored sealed bytes.
The test fixture's prior JSON-reserialization restore was correctly rejected and
was corrected to restore exact sealed bytes; earlier synthetic outputs retained.

Current source/result digests are in updated RESULT.json and stable-coder-snapshot.json.
Tool-pins SHA256: `ab3e748b8fd019206c2247c10518524465c74da92a1cf866b69b3e78d7bfa154`.
Functional verdict: PASS local synthetic, narrow independent recheck pending.
Same registered model/native inherited reasoning metadata limitations and all
resource/effect boundaries remain. Sole Coder writer released; no live resources,
consumer/Unity/MCP/protocol/helper/deletion/Git/AIServer actions occurred.


### TASK-258 heartbeat-aware gap correction

TASK-257 field STOP showed the old gap producer heartbeat sequence and updated UTC
advance while stable identity, editor/session/process, epoch/queue, head, continuity
and state=gap stayed fixed. The P2 raw-byte rule was therefore too strict.

The current candidate uses an independently hashed canonical stable projection that
excludes only `heartbeat_sequence` and `updated_utc`; those fields require typed
monotonic progression and valid chronology, while stable tamper rejects.
Whitespace-only producer representation is explicitly accepted through the stable
projection and caller projection digest; mismatched/missing projection rejects.

TASK-258 focused results: gap `runs/gap-1794199314359013200/results.json` 42/42;
wiring `runs/1794199322819386500/results.json` 87/87 plus34/34 owner. Tool-pins
SHA256: `544c0b2e3b7bca7bc881741290a7cb3e6cef85708e358a7d74abac178e270b56`. Prior P2 and pre-P2 evidence remain preserved
under `revisions/before-p2-raw-gap`; no field root, target, Unity/MCP or consumer
operation was performed. Sole writer released for independent recheck.
