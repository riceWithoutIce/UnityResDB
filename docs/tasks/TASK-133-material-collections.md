# TASK-133: Material collection semantics

## Status

CODER_COMPLETE — 2026-10-20. User agreed the contextual duplicate-key and value-only
property rules, then requested continuation. Parent task: `TASK-132`.

## Execution Profiles

- Execution mode: session; the User selected this existing development chat.
- Coder: current development session, sole writer. No subagents dispatched.
- Verifier: pending independent read-only review after the stable Coder Result;
  selection/dispatch remains with User/Planner. No self-review is an independent Verdict.
- Reasoning: current session setting; no override. Exact runtime setting is not
  independently exposed by the tool interface.

## Objective

Remove the confirmed ordinary-YAML material collection compatibility blocker.
Uniqueness is contextual rather than an unconditional mapping rule. Known
value-only material properties do not undergo reference analysis. This task
does not establish representative performance or authorize another real run.

## Scope

- Parser and reference consumer plus one shared material-context classifier.
- Material class ID 21 and root `Material`, direct `m_SavedProperties` fields:
  `m_Colors`, `m_Floats`, `m_Ints` are value-only subtrees; legacy mapping-form
  `m_TexEnvs` permits repeated `data` entries, preserving every texture reference.
- Texture entry evidence uses ordered `data[0]`, `data[1]`, etc., including the
  first entry. Modern sequence evidence and unrelated paths remain unchanged.
- Other duplicate fields retain rejection until their semantics are defined.
  Reference `guid`, `fileID`, `type` remain unique, including consumer-side checks.
- Extend the existing focused YAML event/path suite and its retained-receipt count.
- Update governing parser/rebuild contract meaning without rewriting history.

## Constraints and non-goals

- Preserve all pre-existing dirty/untracked files. Retain before-images locally.
- Same streaming YamlDotNet parser; keep structural/envelope/encoding checks,
  alias/merge rejection, cancellation and normal failure cleanup.
- Value-only skipping removes consumer reference state, not underlying YAML reads.
- No resource edits, additional consumer scan, Unity/MCP, Full Rebuild, SDK probes
  outside guarded tooling, delivery/install, commit/push, or AIServer Memory/Wiki.
- No error-classification cleanup or general performance tuning in this slice.

## Acceptance Criteria

- [x] Legacy material collection form passes without dropping texture occurrences.
- [x] Value properties skip reference analysis only in their declared context;
  nested lookalike/custom fields and wrong class IDs retain ordinary behavior.
- [x] Modern material sequences, original paths and raw coordinates are preserved.
- [x] Repeated identity/reference fields and unsupported duplicate fields reject.
- [x] Syntax/alias/merge failures and cancellation remain effective within skips;
  diagnostics retain full raw events and skip state ends before subsequent fields.
- [x] Focused primary suite and existing ordinary single-stream adjacent suite pass;
  Harness and Production graphs compile through existing guarded tooling.

## Verification

One focused invocation of `Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
with selector `focused-yaml-event-paths`, RunId `task133-material-collections`,
and HardTimeoutSeconds 600. Existing runner owns isolated setup/restores/builds,
persistent-environment verification, receipts and cleanup. Stop on failure;
retain the original result and return to User before a new acceptance attempt.
Adjacent suite: the existing nine ordinary single-stream checks, once.

## Gate Classification

Functional gates: exact reference occurrences/evidence, context isolation,
reference ambiguity rejection, skip exit/cancellation, focused checks/builds.
Evidence warning: generated/static results do not prove Unity behavior, real
Full Rebuild completion/publication, or the <=600-second performance goal.

## Result

Coder Functional PASS / Evidence WARNING. One focused invocation succeeded in
57.047 seconds of the 600-second budget, without repair/retry. Harness and
Production graphs restored/built with zero warnings and errors. All eight SDK
ledger entries exited zero, forced `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`, and
verified unchanged persistent environment. Owned validation cleanup: removed.

Primary checks: 14/14 (nine existing plus five material cases); ordinary
single-stream adjacent checks: 9/9, once. The new checks cover repeated legacy
texture entries with the same target (four retained occurrences including shader
and post-skip reference), hand-reviewed field paths/positions, modern texture
paths, all three value-property contexts, wrong root/class/nested lookalikes,
bounded consumer state, reference/unsupported duplicates, syntax/alias/merge
failures, cancellation inside a skipped subtree and full diagnostic parity.
Existing failed/cancelled provisional cleanup and actual ordinary Worker database
checks also passed; they are not a real-consumer material acceptance run.

The production changes are the shared material-context classifier, syntax
adapter and reference consumer. Harness changes extend the existing event/path
suite; runner changes update its expected count and reuse the existing absolute
SDK deadline/ledger path for that selector. No new validation framework exists.

Tested source: 386 inputs, digest
`25ab51221ed601dcfabe6fbab344d842394a8d9f93695931e81fad803a219e19`.
All inputs still match their test receipt. Four existing source inputs differ
from TASK-132, plus the one new shared classifier. Before-images preserve the
pre-existing dirty content. The inspected consumer material hash is unchanged;
no resources or consumer configuration were edited.

Evidence: `.codex-artifacts/unityresdb-validation/evidence/project-service/task133-material-collections/`.
Stable Coder manifest: `.codex-artifacts/task133-material-collections/stable-snapshot.json`.
The snapshot retains tested source contents, changed documents, before-images,
source identity, primary/adjacent receipts, SDK ledger and build transcript.
Build output directories were removed by owned cleanup; retained graph digests
are not retained runtime binary inventories. No delivery/Unity/real Full Rebuild,
representative speedup or <=600-second performance acceptance is claimed.

This is the current session's Coder result, not an independent Verifier Verdict.
No subagent/model/reasoning override was used; exact execution model/reasoning
identifiers are not independently exposed here.

## Next

User/Planner selects an independent read-only Verifier against the frozen
snapshot. Coder writes stop after freezing. Delivery/install and human real-run
acceptance remain separate unauthorized gates; performance work remains open.

## Independent Verdict — 2026-10-20

User corrected routing to subagent workflow. The earlier cross-session return
was unrelated TASK-009 content and is invalid for this task. An independent
read-only subagent reviewed the unchanged frozen snapshot and returned
Functional PASS / Evidence WARNING, with no BLOCKER/P1/P2 or required repair.
All frozen source/evidence identities and 386 tested bindings matched; the
approved material semantics, reference preservation, isolation and cancellation
were supported. No tests were rerun. Runtime model/reasoning identifiers were
not independently exposed; native inheritance was used without override.

Full report and original invalid-return history are retained under
`.codex-artifacts/task134-zt-20261020a/`. This append follows the frozen Coder
document snapshot and does not alter that snapshot. User separately authorized
TASK-134 delivery and one 1800-second real run; Unity/readiness and performance
acceptance remain open. Source development/review for TASK-133 is complete.
