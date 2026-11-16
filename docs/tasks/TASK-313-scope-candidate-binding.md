# TASK-313: Bind published-scope replacement into a distributable candidate

## Status

LOCAL_CANDIDATE_AND_REVIEW_PASS / FIELD_READINESS_BLOCKED.
Parent: TASK-312 remains STOP; TASK-311 local PASS.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep, native main model/reasoning inheritance.
- Verifier: resdb.verifier.deep, native main model/reasoning inheritance.
- Exact backend metadata unavailable; no model or reasoning override.

## Objective and authorization

Correct TASK-312's candidate-binding omission locally: the frozen TASK-305 release does
not contain TASK-311's published-scope replacement APIs. Existing authorization covers
necessary local packaging/debugging and focused validation. It does not permit a second
ZT install or resume the stopped TASK-312 attempt. Preserve that stop and all target state.

## Scope and ownership

Produce a new immutable repository-local candidate containing the reviewed TASK-311 Editor
changes, bound to the preserved TASK-305 runtime and the existing product release layout.
Use existing supported packaging mechanisms. Do not mutate TASK-305 release files in place.
Disclose any additional source difference; do not introduce product behavior changes.
All scratch/build output belongs under `.codex-artifacts/task313-scope-candidate-binding/`;
distributable output belongs under `dist/`. Coder owns generated temporary processes and
must close them. Keep final candidate and evidence until superseded and explicitly retired.

Protected: real Unity projects, all Unity/MCP sessions, user/global registration, old
candidate releases, old Base/generations/evidence, unrelated dirty source state. No target
reads/writes, installs, Unity launches, reconnects, control actions, Full, query or network.

## Acceptance and verification

- [x] New candidate includes `PreviewPublishedScopeReplacement`,
  `ApplyPublishedScopeReplacement`, `CompletePublishedScopeReplacement` with bytes bound
  to the reviewed TASK-311 production source freeze.
- [x] Package and runtime inventories, release identity and all hashes pass the existing
  distribution checks; original TASK-305 hashes remain unchanged.
- [x] Actual new packaged Editor graph compiles against Unity 2022.3.47f1 references;
  compiled metadata exposes the three exact APIs. Existing TASK-311 tests remain separate
  source evidence; do not claim field UI or new native/runtime testing.
- [x] Exact invocation route for replacement is documented: direct product entry if UI
  wiring is absent. Do not claim an existing UI button uses the new API without source proof.
- [x] Freeze candidate/source/evidence for one narrow independent read-only verification.

No full regression, new generic runner, live correction or new approval loop for local
technical choices. In-scope findings route through narrow repair/recheck. First failed
field attempt remains STOP; a new candidate does not reset its external effects budget.

## Result / Next

Candidate: `dist/0.3.0-preview.1-task313-published-scope-replacement`, release manifest
SHA-256 `fe64d876182257a60ab5e1eb9e34c45c3c01bf579dfc127ad928371acccdd17f`.
Actual packaged 70-file Editor graph Unity 2022.3.47f1 compile, exact three API metadata,
161-file package and 244-file runtime inventories and existing distribution checks PASS.
Old release unchanged; exact byte delta is release.json and two reviewed Editor sources.
Original publisher-expanded templates and all runtime bytes remain unchanged.

Invocation is documented but **not field-ready**: current UI calls the old API, Apply
requires quiescent Service/worker/queue/application locks, and existing Supervisor has
no verified stop/quiesce/relaunch-suppression path. No new product flow or reflective
field wrapper was added. This missing normal product lifecycle entry is a follow-up,
not grounds to resume TASK-312. No target or Unity/MCP access occurred.

Frozen evidence: `.codex-artifacts/task313-scope-candidate-binding/conclusion.md`,
`direct-invocation.md`, `source-freeze.json`, `result.json`, `closure.json` and logs.
Independent focused review PASS, no material finding. Report:
`.codex-artifacts/task313-scope-candidate-binding/review.md`. The original freeze remains
the reviewed snapshot; this status/result update is documentation closure only.

Local packaging correction is complete. Next product work must close the normal UI and
Service quiescence/lifecycle path before another field attempt; no further target changes
or reuse of TASK-312's consumed install/start allowance is authorized here.
