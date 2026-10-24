# TASK-130: Summary critical-path reassessment

## Status

COMPLETE — 2026-10-19. Attempt2 closed the same-file evidence gap and the
independent read-only review found no BLOCKER/P1/P2. Functional evidence remains
limited to generated diagnostics; historical attempt1 findings remain below.

PREPARED — 2026-10-19. This task records the agreed diagnostic direction after
TASK-129. Preparation changes documentation only; no implementation, benchmark,
Unity run or production acceptance has started.

- Parent task: `TASK-129`
- Current stage: diagnostic contract prepared for User/Planner authorization.

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.standard`
- Verifier: `resdb.verifier.standard`
- Reasoning: inherit main session at each role's dispatch; no separate override.
- Selection reason: bounded instrumentation/diagnostic slice with an independent
  read-only review of evidence and attribution.

## Objective

Reassess the ordinary candidate path after TASK-129 removed detailed candidate
materialization from Summary mode. Determine whether that removed work is still a
material critical-path cost, whether canonical hashing or Publisher inspections
now dominate, and which strategic direction merits the next optimization slice.

This is a diagnostic task. It must not claim representative end-to-end speedup
from generated or nested timings and must not implement a new optimization during
the measurement.

## Hypothesis and strategy boundary

- Confirmed structural fact: ordinary Worker can construct Summary directly while
  detailed mode remains available and Publisher fresh Inspect checks remain.
- Hypothesis to test: the removed detailed collection construction may be a
  meaningful cost only for some candidate sizes; canonical hash, validation,
  Writer/Provider work, or Publisher checks may still dominate wall time.
- Strategic decision: use equivalent-work stage attribution to decide whether to
  continue Summary-path tactics, move to hashing/publisher/storage, or stop local
  optimization and pursue a separate acceptance task.

## Scope

- Use existing TASK-126/TASK-129 instrumentation and contract fixtures where
  possible. If a Harness-only diagnostic seam is required, keep it under the
  existing project-service validation boundary.
- Compare Detailed and Summary reads against the same fixed SQLite content and
  the same logical candidate inputs. Preserve schema, row ordering, duplicate
  evidence, coverage branches and canonical SQL/hash traversal.
- Attribute at least: validation/metadata, compact or detailed materialization,
  canonical hash, summary projection, and each Publisher fresh Inspect boundary
  that is already instrumented. Keep nested timings labeled; do not sum them into
  wall time.
- Report object/row construction counts or allocation evidence only when the
  existing instrumentation can provide them without changing production behavior.
- Include small and larger equivalent fixtures sufficient to show whether the
  contribution scales with candidate size. Keep generated fixtures clearly marked
  as diagnostic and non-representative.

## Constraints and non-goals

- No production code optimization, cache/pool, concurrent read, hash reuse,
  Publisher proof reuse, indexing, Writer/queue tuning or API contract change.
- No Unity/MCP, real ZT project, Full Rebuild, package publication/installation,
  device run, stage/commit/push, dirty-state cleanup or AIServer Memory/Wiki.
- Preserve TASK-126 through TASK-129 evidence and local dirty/untracked state.
- Do not compare independently generated database bytes as if they were equal;
  use one fixed database for Detailed/Summary equivalence.
- No CPU/allocation benchmark claim, representative throughput claim or release
  gate is allowed unless separately authorized and designed.

## Acceptance criteria

- [ ] Detailed and Summary produce equivalent scalar/degradation/hash results for
  the same fixed SQLite content, with explicit detail omission in Summary mode.
- [ ] Stage attribution distinguishes removed detailed construction, remaining
  canonical hash work, validation, and Publisher fresh Inspect work.
- [ ] Measurements are labeled nested/overlapping where applicable and are not
  linearly added into a false wall-time total.
- [ ] At least two equivalent candidate-size cases are retained with inputs,
  identities, raw logs and source/build manifests.
- [ ] Result classifies the next bottleneck as evidence-supported, inconclusive,
  or low-value, and recommends one strategic next direction without implementing
  it in this task.
- [ ] Any missing instrumentation, generated-input limitation, or unrun Unity/
  Full Rebuild boundary is recorded as Evidence WARNING or DEFERRED.

## Verification plan

Planned selector and RunId are intentionally unset until the User authorizes an
execution attempt and the exact existing diagnostic entry is confirmed. The
future attempt must use one bounded absolute budget, stop at the first executable
failure/timeout, retain partial evidence, and admit an independent read-only
Verifier only after a stable result.

## Result

Completed: one authorized bounded attempt on 2026-10-19 with
`focused-summary-critical-path-reassessment` and RunId
`task130-summary-critical-path-reassessment`.

- Attempt elapsed 43.805 seconds of the 600-second budget; exit success, no retry.
- Harness and Production graphs built with 0 warnings and 0 errors.
- Two generated fixed SQLite cases (64 and 4096 evidence rows) preserved scalar,
  degradation and logical-hash equivalence; Summary omitted detailed rows while
  retaining canonical hash traversal.
- Publisher retained fresh candidate/copy/final/staging Inspect boundaries; one
  new-generation publication was observed.
- Detailed and Summary timings are inclusive nested wall intervals and are not
  additive. At 4096 rows, the detailed read recorded 19,358 microseconds of
  collection materialization versus 84 microseconds of compact projection, while
  canonical hash recorded 38,738 versus 41,532 microseconds. Worker Summary
  validation recorded 41,107 microseconds total, with 23,990 target-resolution
  microseconds and 8,377 integrity microseconds; the detailed counterpart's
  Inspect interval was 58,737 microseconds.

Classification: **Functional PASS / Evidence WARNING**. The generated evidence
supports continuing strategic analysis toward canonical hash and remaining
validation/Publisher work after the direct Summary construction slice. It does
not establish representative end-to-end speedup, allocation reduction, or a
production bottleneck; Unity/ZT, real Full Rebuild, device, release and package
gates remain unrun.

Evidence:
`.codex-artifacts/unityresdb-validation/evidence/project-service/task130-summary-critical-path-reassessment/`

## Attempt 2 authorization (narrow same-file evidence repair)

- User authorization: 2026-10-19, Harness-only repair of the P1 same-file
  evidence gap and one new bounded attempt.
- RunId: `task130-summary-critical-path-reassessment-attempt2`
- Selector: `focused-summary-critical-path-reassessment`
- Absolute budget: 600 seconds; first executable failure or timeout stops the
  attempt; no automatic repair or retry.
- Frozen scope: each of the 64-row and 4096-row cases generates one SQLite
  database. Detailed and Summary reads use that same path, with file size and
  SHA-256 checked before and after both reads. Production behavior, Publisher
  coverage, and attempt1 evidence remain unchanged.

## Attempt 2 result (same-file evidence repair)

Attempt2 completed successfully in 39.445 seconds of the 600-second budget;
no retry or additional repair was performed. Harness and Production graphs each
reported 0 warnings and 0 errors. Both candidate sizes now use one fixed SQLite
path: size and SHA-256 matched before and after Detailed/Summary reads.

- 64 evidence rows: Detailed materialization 682 microseconds, Summary
  projection 298 microseconds, Detailed hash 1,424 microseconds, Summary hash
  1,284 microseconds.
- 4096 evidence rows: Detailed materialization 25,647 microseconds, Summary
  projection 97 microseconds, Detailed hash 51,249 microseconds, Summary hash
  35,088 microseconds.
- All 7 checks passed, including scalar/degradation/hash equivalence, detail
  omission, canonical hash execution and Publisher fresh Inspect boundaries.

Classification remains **Functional PASS / Evidence WARNING**. The same-file
repair closes the P1 evidence gap from attempt1. Timings remain generated,
inclusive nested observations and do not establish allocation or representative
end-to-end speedup. Evidence:
`.codex-artifacts/unityresdb-validation/evidence/project-service/task130-summary-critical-path-reassessment-attempt2/`

## Authorized execution

- User authorization: 2026-10-19, one bounded diagnostic attempt authorized.
- RunId: `task130-summary-critical-path-reassessment`
- Selector: `focused-summary-critical-path-reassessment`
- Absolute budget: 600 seconds; first executable failure or timeout stops the attempt; no automatic retry.

## Verifier Verdict — 2026-10-19

- Independent read-only review completed with no BLOCKER or P2 findings.
- **Functional verdict: PASS. Evidence status: WARNING.** Stable manifest and
  six implementation/evidence files match; both graphs have 0 warnings/errors;
  the result is 43.805 seconds with two cases and seven checks.
- **P1 evidence gap:** each case creates separate Detailed and Summary SQLite
  files. The task requires one fixed SQLite content for both reads. Deterministic
  inputs and matching scalar/hash results reduce risk, but do not prove the same
  physical snapshot was read; key-path attribution remains limited evidence.
  This is a diagnostic evidence defect, not a demonstrated production failure.
- FOLLOW-UP: raw publication stages include candidate, copy, final and staging
  Inspect boundaries, but direct assertions cover only candidate and copy.
- No tests were rerun and no files were changed by the Verifier.

Completed: TASK-130 implementation, bounded diagnostic attempt and independent
read-only review; findings recorded for User/Planner disposition.
Next actor: User/Planner.
Next action: choose a narrow same-file fixture repair and new attempt, or accept
the current attribution as limited evidence.

## Verifier Verdict — attempt 2, 2026-10-19

- Independent read-only review supersedes the attempt1 P1 evidence finding for
  the repaired slice. No BLOCKER, P1 or P2 findings remain.
- **Functional verdict: PASS. Evidence status: WARNING.** Six stable source/
  evidence files and ten evidence artifacts match; Harness/Production builds have
  0 warnings/errors; result is 39.445 seconds with two cases and 7/7 checks.
- Both 64-row and 4096-row cases use one SQLite path for Detailed/Summary reads;
  size and SHA-256 match before and after. Scalar, DegradationView and logical
  hash results are equivalent, Summary omits Detail, and canonical hash executes.
- Publisher fresh Inspect stages are retained and candidate/copy assertions pass.
  Nested timing semantics are explicit and are not additive, isolated SQL CPU,
  or allocation measurements.
- The result supports structural direction analysis but does not establish
  representative end-to-end speedup, allocation reduction, Unity/ZT, real Full
  Rebuild, device or release acceptance.

Completed: TASK-130 repaired diagnostic, bounded attempt and independent review.
Next actor: User/Planner.
Next action: use the cost attribution to choose the next strategic slice; any
performance or real-project acceptance requires a separate authorized task.
