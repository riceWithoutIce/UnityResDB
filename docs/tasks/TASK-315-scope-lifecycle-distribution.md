# TASK-315: Distribute the reviewed scope lifecycle with its matching runtime

## Status

LOCAL_DISTRIBUTION_AND_INDEPENDENT_REVIEW_PASS.
Parent: ENGINEERING_PLAN E3; TASK-314 local implementation/review PASS.
TASK-312 remains STOP. This task creates no installation or field-run authority.

## Execution Profiles

- Execution mode: subagent.
- Coder: resdb.coder.deep, sole writer for packaging and necessary direct fixes.
- Verifier: resdb.verifier.deep, independent narrow read-only stable-result review.
- Native main-session model/reasoning inheritance at dispatch, no override; disclose
  unavailable backend metadata rather than assuming a hidden value.
- Selection reason: Editor/shared protocol/Service binary and release-manifest binding.

## Objective and authorization

The user's current "继续" advances the stated next delivery: a new repository-local
distribution containing the reviewed TASK-314 Editor changes AND rebuilt matching
Service runtime. Existing development authority covers local packaging, proportional
self-checks, direct regressions, independent review and narrow repair/recheck.
No real Unity project, installation or new field attempt is authorized.

## Scope and ownership

Use the existing publisher and verification mechanisms, existing offline dependencies
and current release layout. Produce a new immutable candidate under
`dist/0.3.0-preview.1-task315-scope-lifecycle`. Scratch, builds, fixture state and evidence
belong under `.codex-artifacts/task315-scope-lifecycle-distribution/`; preserve failures.
Runtime MUST be rebuilt from the matching reviewed source, not inherited unchanged from
TASK-305/313. Record exact source/delta/manifests and final package/runtime identity.
Necessary packaging corrections are within scope; disclose any source behavior change
and obtain narrow review rather than silently diverging from TASK-314.

Protected: real consumers and their files/processes, Unity/MCP sessions, old releases,
old Base/generations, historical evidence and unrelated dirty state. No consumer reads,
install, Unity launch, MCP probe/reconnect, Recovery/Full/query acceptance or network.
Owned isolated validation processes are allowed and must terminate normally with clear
ownership/cleanup. Final candidate/evidence remain owned and retained until superseded
and explicitly retired; no cleanup of historical releases is part of this task.

## Acceptance and focused verification

- [x] New release inventories and existing Verify-Distribution pass; source/package/runtime
  hashes bind the TASK-314 frozen implementation plus the prior TASK-311 store APIs.
  Disclose all differences from TASK-313; preserve the original releases byte-for-byte.
- [x] Compile the actual packaged Editor graph against Unity 2022.3.47f1 references and verify
  normal UI/Supervisor/operation/shared protocol presence and exact store API signatures.
- [x] Rebuild the actual distributed Service with offline inputs and prove embedded/shared
  source binding to the reviewed stop protocol and both Service admission insertions.
  Avoid shipping fixture/test executable in place of production runtime.
- [x] Use existing focused controls only as needed to validate packaged boundaries. Do not
  rerun unrelated suites or equate compilation with native Unity or formal host execution.
  Record actual packaged verification versus reused TASK-314 source evidence separately.
- [x] Freeze release/source/evidence with complete inventories for independent narrow review.
  State remaining deployment/native/formal-host/freshness/scale evidence limitations.
- [x] Provide the normal product route and a concise readiness/deployment checklist identifying
  any concrete blocker before a separately authorized field attempt. No new field attempt
  is drafted as already authorized, and TASK-312 is never resumed.

## Completion

Candidate: `dist/0.3.0-preview.1-task315-scope-lifecycle`.
Release SHA256 `263b0745d0086dd1d23931e0c7cc0655a20d9de0a2a29fe4061ba9da5114e473`;
runtime manifest SHA256 `b166e765a5e34e59dd5126d2f068aca94c9821123e6c49df1473c7596c59c808`.
Formal offline publish rebuilt the matching runtime. Actual packaged 72-Editor-source
Unity47 compile, exact three API/normal route metadata, complete inventories and existing
distribution checks PASS. Distributed production Service embedded source hashes match
reviewed TASK-314; all 366 frozen package source entries unchanged. Sole source difference
is an optional owned WorkRoot publishing parameter, preserving the old default, tested
with valid task-local output and out-of-owned-root rejection. No new product behavior.
Old 305/313 releases remain byte-stable. Exact deltas and freeze are task-local artifacts.

TASK-314 18/18 isolated controls are reused, not rerun or relabeled packaged/native proof.
Formal host independent execution, native Unity, deployment, MCP, Full, freshness and
scale evidence remain unrun. product-route.md records normal route/readiness boundaries.
No target access/network/install or field authority; TASK-312 remains STOP.

Coder freezes a stable Result before the Verifier starts. Verifier may write only the
new review report, with no tests/SDK/process/network/consumer/Unity/MCP access. Findings
return to Planner for necessary in-scope repair and narrow recheck. Parent appends closure
and updates the engineering plan without rewriting frozen evidence. Stop after relevant
checks pass; do not expand into new architecture, product features or field activity.
