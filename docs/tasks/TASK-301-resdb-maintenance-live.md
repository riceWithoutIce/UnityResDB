# TASK-301: ResdbTest resource-change maintenance live acceptance

## Status

READONLY_ADMISSION_PASS / AUTHORIZATION REQUIRED FOR LIVE EFFECTS

- Parent task / authorized stage: TASK-300 local/generated preparation PASS

## Execution Profiles

- Execution mode: session
- Coder: none for the frozen field attempt; Planner operates the already opened
  user Unity/MCP connection and preserves complete responses.
- Verifier: resdb.verifier.standard, artifact-only and read-only after closure.
- Reasoning: inherit main session at each role's dispatch
- Selection reason: the field attempt requires the user's already opened Unity
  project and bounded human UI actions; no background Unity or substitute
  consumer is permitted.

## Objective

Validate resource-change maintenance in the user-created `ResdbTest_0` consumer
for the already supported Material / Animation scope. Each authorized mutation
must either be reflected in a new complete published generation or fail closed
with the previous generation intact. Queries must remain bound to one generation
and report the correct freshness/application state. No resource may become an
unmanaged active identity or an unexplained orphaned Base row.

## Scope

- Target: user-created `G:\\RiceProgram\\Test\\ResdbTest\\ResdbTest_0`, Unity
  2022.3.62f3, current installed Formal Base candidate, existing project binding,
  scope and profile to be re-admitted at the start.
- Primary field inputs: the two existing `Assets/ResdbSmoke` Material and
  Animation resources, plus one user-created disposable Material or Animation
  probe only if the live card is explicitly accepted.
- Protected objects: existing source files, `.meta` GUIDs unless the exact
  mutation is the current step, old and new published generations, applied and
  observation history, project binding/config/profile, package/runtime,
  registration and all prior evidence.
- Non-goals: ZT, full-project indexing, Prefab/Scene, recursive graph,
  Enrichment, performance, long-running stability or release acceptance.

## Authorization envelope

- Authorization source: TASK-300 local/generated PASS and the user's request to
  continue. This card only prepares the live sequence; it does not authorize a
  real-project mutation, Full, installation, deletion or publication.
- Inherited permitted effects: none beyond local card/evidence preparation.
- Genuinely new effect requiring user decision: operating ResdbTest_0 through
  Unity/MCP, mutating a real test asset, triggering maintenance/Full, and
  retaining or deleting a disposable probe.
- Autonomous work: freeze expected payloads, sequence, stop rules, and local
  artifact bindings; no live target access before explicit authorization.
- Necessary user interaction: user must confirm the live target is open and
  ready, and must perform any Unity UI mutation that the final card assigns to
  the human operator.
- Escalation: any target mismatch, missing MCP, compile/import error, active
  pending control, existing observation gap, extra resource type, or request to
  alter protected assets.

## Constraints

- One fresh field attempt; one already-bound MCP/stdio connection; no retry,
  reconnect, automatic repair, extra Full or supplemental query after the first
  anomaly. Exact per-attempt call/time limits must be confirmed before live
  authorization and are independent of TASK-299's consumed budget.
- Start with a read-only admission: no compile errors, ResDB Ready, Formal Base,
  five tools valid, exact target identity, no pending control and a known current
  generation. If admission fails, stop before mutation.
- Mutations are one at a time and must be reversible or owned by this attempt:
  modify Material, modify Animation, add one disposable supported resource,
  move it, query during/after generation change, then delete the disposable
  resource and verify the final Base has no orphaned identity. The final exact
  UI action sequence and whether all rows fit in one attempt remain to be frozen
  after target admission; do not silently exceed the budget.
- Full or automatic maintenance may only consume the exact operation explicitly
  authorized by the final live card. A failed candidate preserves old active;
  a published candidate is accepted only with matching generation, coverage,
  source/meta identity and application/freshness evidence.
- Close owned bridges, handles and helper processes normally. Do not kill
  foreign processes, delete historical evidence, reset generated state, or
  clean up a probe whose ownership/path/GUID has not been positively verified.

## Acceptance Criteria

- [ ] Initial target identity, scope/profile, supported-type set and current
  generation are admitted without mutation.
- [ ] Each executed Material/Animation mutation has a complete before/after
  identity, source hash, GUID/path, generation and coverage record.
- [ ] A query opened before a generation switch remains on its original
  generation; stale continuation/cursor use is rejected accurately.
- [ ] Failed, cancelled or source-drift maintenance leaves the previous active
  generation intact and does not create an orphaned active resource.
- [ ] The disposable added resource is either present with an owned identity or
  removed with an explicit deletion callback and absent from the final Base.
- [ ] All live responses, UI confirmations, process identities and closure
  evidence are retained; first anomaly stops the attempt.

## Gate Classification

- Functional hard gates: target binding, generation identity, complete supported
  Base, mutation-to-generation correctness, fail-closed publication and orphan
  absence.
- External prerequisites and scope: user-open ResdbTest_0 and valid project MCP;
  these block only the field attempt.
- Evidence warnings: one bounded consumer test cannot prove whole-project,
  performance, long-term or release behavior.
- Functional verdict: PENDING
- Evidence status: DEFERRED until live authorization and admission

## Verification

- Before live action, prepare a fixed call budget and exact JSON/UI sequence from
  the admitted target's current resource GUIDs and generation; do not reuse
  stale TASK-299 identities without re-admission.
- During live action, retain complete status/get/search/reference responses and
  before/after protection snapshots. Compare each response to the frozen
  pre-mutation oracle and stop at the first mismatch.
- After closure, run only artifact-only verification of bindings, hashes,
  generation chain, orphan absence and owned-process exit. Do not rerun live
  controls to fill a missing field.
- No local source or Unity regression is required by this preparation card;
  TASK-300 already passed the proportional generated checks.

## Result

### Read-only admission — 2026-11-10

The user authorized only admission and read-only baseline. The already-open
Unity MCP identified exactly `ResdbTest_0@756321b28ad34287`, project root
`G:\\RiceProgram\\Test\\ResdbTest\\ResdbTest_0`, Unity `2022.3.62f3`, idle
Editor, no compile/import activity, and the Unity Console returned zero errors or
warnings. The target files confirm project/instance/config binding, roots
`Assets`, empty excludes, supported types Material/Animation, active profile
`formal_base/v1`, and active generation
`32f98a5a-d3a7-4448-b895-3dd752077880`. Service status is idle with the same
completed Full generation and no pending external request/claim files. The
producer is observing at producer epoch
`97a7c128-ef50-4e9e-a7d6-39627ddcb2a8` and queue epoch
`31ef3ccd-c1eb-4c39-9c90-f075b947ec41`, head sequence 0. Freshness remains
unavailable; this is recorded as a baseline fact and is not cleared or treated
as a mutation failure.

The four existing ResdbSmoke asset GUIDs and all eight source/.meta hashes were
sealed in `.codex-artifacts/task301-resdb-maintenance-live/admission.json` with
the copied control/config files and manifest. No resource, control, profile,
generation, Full or query was changed or submitted. The screen capture path was
unavailable, so no UI text was inferred from it; MCP state and explicit control
files are the admission evidence.

Functional verdict: PASS for read-only admission only.
Evidence status: COMPLETE for admission; live mutation evidence DEFERRED.
TASK-300's local PASS remains independent. The complete field mutation sequence
still requires explicit authorization because it changes real ResdbTest state.

## Next

- Actor: User/Planner
- Action: review the read-only admission and explicitly authorize the bounded
  ResdbTest_0 mutation/maintenance sequence, including the final call budget
  and disposable-probe ownership; otherwise keep the card at admission PASS.

### Material narrow field attempt — 2026-11-10

The authorized single Material mutation was executed through the already-bound Unity MCP. `Assets/ResdbSmoke/SmokeMaterial.mat` changed `_SampleValue` from `0.5` to `0.75` and the serialized file was saved. Unity then reported the first anomaly: `Unity ResDB import observation capture failed: queue_persistence_failed:InvalidDataException`. The producer entered `gap`; the previous active generation `32f98a5a-d3a7-4448-b895-3dd752077880` remained active and no new generation was published. No post-mutation ResDB query, retry, reconnect, recovery, Full, or additional resource mutation was performed. The attempt is stopped at first anomaly; freshness and new-generation correctness remain unproven.

Evidence: `.codex-artifacts/task301-resdb-maintenance-live/material-attempt-20261110/`.

Functional verdict: STOPPED_FIRST_ANOMALY.
