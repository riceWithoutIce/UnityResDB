# TASK-319: Distribute the scope handover repair

## Status

LOCAL_DISTRIBUTION_AND_CODER_FREEZE_PASS. Parent: TASK-318 local implementation/review PASS; ENGINEERING_PLAN E3
distribution stage. This task prepares a new repository-local Editor/package and matching
Service runtime candidate. It grants no consumer installation or field authority.

## Execution Profiles

- Execution mode: subagent.
- Coder: resdb.coder.deep, sole writer for card-owned packaging/evidence.
- Verifier: resdb.verifier.deep, independent narrow read-only review after freeze.
- Reasoning: inherit the main session at each role dispatch; no fixed override.
- Selection reason: package/runtime binding and release integrity require source-aware build review.

## Objective

Produce an immutable offline distribution containing the current TASK-318 scope-handover
Editor implementation and a freshly rebuilt matching Service runtime. Bind package,
runtime, source hashes, manifests and verification evidence so a later separately authorized
consumer installation can identify exactly what was shipped.

## Scope

- Primary locations: `Packages/com.rice.unity-resdb`, `dist/0.3.0-preview.1-task319-scope-handover`,
  and `.codex-artifacts/task319-scope-handover-distribution`.
- Use the existing `Publish.ps1 -Offline` and `Verify-Distribution` mechanisms with a
  task-owned `WorkRoot`.
- Compile the packaged Editor graph against Unity 2022.3.47f1 references when available,
  and verify production runtime/source binding and fixture exclusion.
- Protected: existing releases (especially TASK-315), existing source/evidence and unrelated
  dirty state, real Unity projects and all Unity/MCP processes, old Base/generations/readers/
  producers, and prior failed attempts.
- Non-goals: consumer installation, Unity launch or MCP calls, network access, Recovery,
  Full, Query, resource modification, scope/profile changes, cleanup or deletion.

## Authorization envelope

- Authorization source: current continuation after TASK-318 local PASS, under the existing
  development authority for local packaging, debugging, proportional validation and review.
- Inherited effects: repository-local generated candidate, build outputs and evidence only.
- Genuinely new effects: none; no external consumer or process state is touched.
- Autonomous work: technical packaging choices, direct packaging corrections, builds, focused
  checks and evidence freeze.
- Escalate only if packaging requires source behavior changes, protected-state mutation,
  network/consumer access, or a new external effect.

## Constraints

- Runtime must be rebuilt from the current TASK-318 source with offline inputs; do not copy or
  relabel the TASK-315 runtime.
- Existing releases remain byte-stable. Preserve all failures and diagnostic limitations.
- No Unity/MCP retry, reconnect or operation is part of this task.
- Coder freezes a stable result before the independent Verifier; Verifier writes only its
  review report and does not rerun tests or access targets.
- Keep TASK-312 STOP and TASK-318 r03 owner snapshot timeout limitation explicit.

## Acceptance Criteria

- [x] New release inventory and release/runtime manifests are complete and internally bound.
- [x] Existing `Verify-Distribution` passes for the staged runtime/candidate.
- [x] Packaged Editor source contains TASK-318 handover implementation and compiles against
  Unity 2022.3.47f1 references, with production types present and fixture types excluded.
- [x] Fresh runtime build embeds source/binary hashes matching current reviewed source.
- [x] Old releases, source and historical evidence are unchanged.
- [ ] Stable freeze and independent narrow review are recorded, with native Unity/consumer/
  field/freshness limits stated.

## Gate Classification

- Functional hard gates: package/runtime identity, complete manifests, source binding,
  production build and verification checks, and preservation of protected state.
- External prerequisites: offline toolchain and Unity reference assemblies for packaged compile.
- Evidence warnings: this is local distribution evidence only; no native Unity, MCP, Full,
  freshness, consumer or ZT-scale evidence.
- Functional verdict: PASS.
- Evidence status: COMPLETE for coder freeze; independent review pending.

## Verification

- Run `Publish.ps1 -ReleaseId task319-scope-handover -Offline -WorkRoot <owned-root>`.
- Run existing `Verify-Distribution.ps1` against the staged/final runtime and packaged release.
- Run the repository's packaged Editor compile/check used by TASK-315/TASK-318 and inspect
  production versus fixture assembly membership.
- Compute and record final release/runtime/source hashes and a complete inventory.
- Preserve any failed command output; do not weaken checks or loop without progress.

## Result

Coder freeze PASS. Candidate `dist/0.3.0-preview.1-task319-scope-handover` contains 168 package files and 244 runtime files. Packaged Editor validation compiled 73 files against Unity 2022.3.47f1; runtime source binding and fixture exclusion passed; existing Verify-Distribution passed. First missing-feed STOP is preserved. Full details are in `.codex-artifacts/task319-scope-handover-distribution/final-closure.md`, `package-validation.json`, `binding-and-delta.json` and `source-freeze.json`. Independent Verifier remains pending. No field authority is created.

## Next

After a stable coder freeze, dispatch the independent narrow read-only verifier. Only after
review PASS may a later task consider an explicitly authorized consumer installation.

## Planner closure — 2026-11-11

**LOCAL_DISTRIBUTION_AND_INDEPENDENT_REVIEW_PASS.** Independent narrow review passed:
15 frozen entries, the complete 414-file candidate inventory, 500 compilation inputs,
372 TASK-318 source entries and the exact 13-entry TASK-315 delta matched. Five production
DLL embedded PDB bindings were independently checked; no blocking defect was established.
The independent-review acceptance item above is now complete. See the task-local
`review.md` and `review-closure.md` for the final verdict and evidence limits.

The reviewed source-freeze SHA256 remains
`0b5a44879f02ac09ab72bd3c579d7b4593af1c4f69959177403855f35a6a3f6a`.
It identifies the Coder snapshot before this append-only Planner closure; no frozen
candidate, runtime, source or evidence input was rewritten. Consumer installation and
field behavior remain unperformed. Next is a concrete upgrade/field plan for the new
candidate within applicable user authorization; TASK-312 is not resumed.




