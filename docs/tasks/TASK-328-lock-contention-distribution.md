# TASK-328: Distribute Service lock contention correction

## Status

LOCAL DISTRIBUTION AND INDEPENDENT REVIEW PASS; no consumer effects.

Latest parent field update: the subsequently authorized field-attempt-01 installed successfully, reopened, executed one Full and one Animation save, then **STOP / PARTIAL** on publication-pointer sharing IOException32. Five baseline fresh queries passed; final fresh queries unexecuted. See [STOP](../../.codex-artifacts/task328-lock-contention-distribution/field-attempt-01/STOP.md) and [independent closeout review](../../.codex-artifacts/task328-lock-contention-distribution/field-attempt-01/review.md). Local-only statements below describe the original candidate preparation, not this later separately authorized field phase. TASK-329's local direct repair does not resume it.

- Parent task / authorized stage: TASK-327 / E4 Animation maintenance capability.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Reasoning: inherit main session at each role dispatch
- Selection reason: source-bound Editor/runtime packaging and independent narrow review. Actual backend model/reasoning metadata is unavailable and is not assumed.

## Objective

Produce a concrete immutable repository-local candidate containing the independently reviewed TASK-327 Service acquisition correction and matching unchanged Editor package. Bind source, binaries, manifests, complete inventories and verification so the subsequent consumer decision refers to exact bytes.

## Scope

- New candidate `dist/0.3.0-preview.1-task328-lock-contention`, this card and `.codex-artifacts/task328-lock-contention-distribution/`.
- Use existing `Publish.ps1 -Offline` and `Verify-Distribution.ps1`; copy the retained 42-package offline feed into the task-owned WorkRoot with hash verification.
- Compile the packaged Editor against installed Unity managed references without launching Unity; verify embedded PDB source binding and absence of validation-only runtime types.
- Preserve all existing candidates, source, TASK-325/326/327 evidence, unrelated dirty state and every consumer. No product behavior changes under this packaging task.

## Authorization envelope

- Source: user continuation of the aligned E4 goal; necessary local preparation, debugging, packaging, proportionate verification and independent review are autonomous under workflow.
- Permitted effects: repository-local candidate and task-owned build/evidence only. This is not real external publication or deployment.
- No consumer/Unity/MCP/process inspection, installation, Recovery, Full, restart, Query, resource mutation or network use occurs here. The later concrete field plan is prospective only and supplies no authority to execute its effects.
- Local zero-consumer-write tooling corrections remain autonomous, with failures retained. Escalate protected source/behavior changes or important external effects.

## Constraints

- Rebuild runtime from current reviewed source; never relabel TASK-319 binaries. The package Editor must match TASK-319 exactly or stop and explain the delta.
- Use existing guarded SDK environment and offline feed. No persistent SDK/PATH registration or downloads.
- Do not rewrite historical helpers, STOPs, releases or evidence. TASK-326 Animation save count remains zero; old live gap remains latched.
- Coder is sole writer until stable Result; Verifier reads the frozen snapshot. Retained candidate/evidence have TASK-328 ownership until explicit retirement; generated build/cache retain existing ownership guards.

## Non-goals

Installation, actual Animation acceptance, gap recovery, Editor callback changes, performance claims, release deployment and new generic validation framework.

## Acceptance Criteria

- [x] New package/runtime/release inventories are complete and digest-bound; existing Verify-Distribution passes.
- [x] Packaged Editor matches current source and TASK-319; focused offline compilation passes.
- [x] Fresh production runtime embeds reviewed source hashes including TASK-327; validation-only controls are absent.
- [x] Existing releases/source/evidence were not modified; TASK-319 414-file and 464 source-input byte checks pass. Concrete prospective field effects are documented without execution.
- [x] Stable Result, ownership and independent narrow review readiness are recorded.

## Gate Classification

- Functional hard gates: correct complete inventories, production source/binary binding, unchanged Editor/protected state and existing distribution verification.
- External prerequisites: cached offline feed, SDK and installed Unity reference assemblies.
- Evidence warning: repository-local distribution only; no installed consumer, Unity, freshness or native Animation guarantee.
- Functional verdict: PASS for local distribution.
- Evidence status: COMPLETE for stable Coder packaging, pending independent review; no consumer/native Animation evidence.

## Verification

Existing `Publish.ps1 -ReleaseId task328-lock-contention -Offline -WorkRoot <task-owned-root>`, packaged Editor compile, metadata/PDB binding and exact old/new inventory comparison. Proportionate checks only; no broad product suite. Record all actual commands/results and child completion. Preserve local errors and fix direct tooling issues without weakening checks.

## Result

2026-11-12 Coder local distribution PASS. Native model/reasoning inheritance used; exact backend metadata unavailable and not assumed. No product behavior/source was changed in this task.

Existing publisher rebuilt a matching self-contained production runtime offline in 43.425s, exit0. The copied 42-package feed matched its archived TASK-319 source by complete inventory/hash; restore used the fresh task-owned feed and locked caches. SDK invocation used the existing persistent-environment guard and disabled compiler/MSBuild server reuse. No network feed or tool installation occurred.

Candidate `dist/0.3.0-preview.1-task328-lock-contention` contains 168 package files and 244 runtime-manifest file entries. Release manifest SHA256 `d59badc9319608501b505fd6d321756fef4e0892b51165c15860d9f5fecc5bf1`; runtime manifest SHA256 `f14543e9e79b59ccd6254ae45ef3a6d7b9ab6dfa0b80df9b608a23b2dd8a66d2`; Service DLL SHA256 `f9871bba301e5cb936d84c47dcd8f7987601b22e2952eee95f2efa51b302d084`.

The complete package is byte-identical to TASK-319, including all 155 Editor files. All 73 Editor C# files compiled against Unity 2022.3.62f3 managed references, exit0 with no compiler output. Existing Verify-Distribution passed against the staged and final runtime, including isolated packaged SQLite native-info. It did not open a consumer or start Service/Unity/MCP.

Five production DLL embedded PDB repository-source hashes matched the current source; Service Store matches the frozen reviewed TASK-327 source. New validation-only Task327LockContentionControls and existing excluded fixture types are absent from production metadata. Relative to TASK-319, seven release entries differ: release/runtime manifests and all five freshly rebuilt production DLLs. Four non-Service assemblies have no repository-source document delta; Service source-document deltas are exactly the four TASK-327 files (the Store and validation-only source changes). This is source/binary binding evidence, not a claim of binary-identical dependencies or field behavior.

All 464 captured source inputs and 414 TASK-319 release files remained byte-stable after packaging. Historical source/helpers/releases/evidence were not written. All task-owned compiler/SDK/checker commands exited; the exact disposable `publish-work` was then reclaimed through the existing generated-root guard. Its removed files/bytes and boundary checks are recorded in `work-retirement.json`; archived source feed and candidate/logs/pins remain. No new background process or orphan workspace remains. TASK-328 owns retained immutable candidate and evidence until supersession or explicit retirement.

The concrete [prospective field plan](../../.codex-artifacts/task328-lock-contention-distribution/prospective-field-plan.md) identifies one backup/install, at most one close/reopen, only-needed Recovery/Full, one Animation event save and native asynchronous read-only verification. None was executed. `candidate-pins.json` binds new package/runtime bytes. TASK-326's installed-release helper remains pinned to TASK-319; the new candidate's task-local binding adaptation and focused control are explicitly outstanding before any field attempt. The local candidate does not mean the entire live runner is ready.

Evidence: `.codex-artifacts/task328-lock-contention-distribution/`, including exact commands, complete binding/inventory/source delta, stable source freeze and Result. No broad regression, target read, Unity/MCP, installation, Recovery, Full, resource modification or live query occurred. TASK-326 remains STOP with zero saves and its old gap is not cleared; historical lock holder and Editor contention behavior remain outside this result.

## Next

- Actor: Planner.
- Action: complete the task-local candidate context adaptation and focused check before concrete field preparation. Actual installation and new field effects require the applicable consumer decision. No consumer access under this task.

## Concrete field preparation closure

Both remaining local preparations are now complete and independently reviewed: TASK-326 [candidate context](../../.codex-artifacts/task326-animation-callback/task328-context/review.md), manifest `9110bc7ae9515c3c4cb9792fa2b2c4d29f30784d79d062f1f30be9a4f1c59254`, 18/18 focused controls; and [installation preparation](../../.codex-artifacts/task328-lock-contention-distribution/install-preparation/review.md), manifest `c09b8ea48859d9f738bb5e0b6eb8fa005ae72618a6201efe17434eddb8c6bba1`, 12/12 isolated controls, four syntax checks and wrong-target entry rejection. The exact packaged installer remains reused once; complete backup and package pointer handling are prepared. No consumer access or actual installation occurred. These append-only records supersede earlier preparation-pending statements without rewriting the original snapshots.

Current next: one consolidated consumer decision on the existing [concrete field plan](../../.codex-artifacts/task328-lock-contention-distribution/prospective-field-plan.md): one backup/upgrade and at most one normal close/reopen; only-needed one Recovery and one Full (120s); the existing authorized single Animation edit and native query proof. First anomaly ends the attempt; no retry/reconnection. Material=1.0, other resources/meta, configuration and old Base/evidence are protected. No new consumer effect before that decision.

## Independent closure

Read-only narrow Verifier PASS, no blocking findings, bound to stable manifest `e3a9c5044b369c4af4499859fe351288814d43d81c5311fdbdde0164f8d438f4`. The complete inventory, source binding, old-release protection, exact seven-file delta and build-work retirement were checked. See [review](../../.codex-artifacts/task328-lock-contention-distribution/review.md). Candidate remains local-only; consumer installation, Unity field behavior, freshness and Animation callback are unperformed. Native model/reasoning inheritance used; actual backend metadata unavailable.
