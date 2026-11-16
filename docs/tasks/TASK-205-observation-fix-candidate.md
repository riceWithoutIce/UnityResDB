# TASK-205: Observation fix candidate

## Status

COMPLETE / LOCAL CANDIDATE AND INDEPENDENT VERIFIER PASS — 2026-11-05. Parent task: TASK-204. User requested continuation after local repair and independent Verifier PASS. Candidate is reviewable and immutable; no consumer operation is authorized by this card.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Registered model: gpt-6.1-sol, reasoning inherits main session at each dispatch; disclose actual metadata unavailable.
- Selection reason: bounded candidate packaging with sequential sole writer and independent stable-result verification.

## Objective and scope

Create immutable release `task204-observation-presence-20261105` under `dist/0.3.0-preview.1-task204-observation-presence-20261105`, using formal `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1 -ReleaseId task204-observation-presence-20261105 -Offline`. Validate complete package/runtime contents and bind production output to the reviewed TASK-204 source. This card, `.codex-artifacts/task205-observation-fix-candidate-20261105/` and publisher-owned `.codex-artifacts/local-release/task204-observation-presence-20261105/` are the only new work/evidence roots. No product/tooling implementation change.

Reuse the existing TASK-200 offline feed with exact copied inventory/provenance; verify direct dependency configuration/locks unchanged or explain supported inputs before publishing. Locked offline restore only, no downloads. Existing complete releases and all prior evidence stay immutable. Reviewed Store SHA256: `45227f5964adddd8848496fc2a3f98f8f82b802c82953f148854cdc45390e7c8`; Harness Tests `80ec87420f7ba1857bef97d23db8dd7a68e863d172690f4b07ada429aff1fc1a`; Program `59758bb3d3629853ed6700049c36d56f4ffa8535d04d39f175ad08a954404b06`.

## Constraints

- Coder exclusive writer, then separate strictly read-only Verifier. Preserve unrelated dirty state; no Git mutation, broad audit or cleanup. Do not reopen TASK-204 self-checks or rerun its suites.
- No target-project reads/writes, Unity, live IPC/MCP, recovery, Full/Index/query, installation, registry/environment mutation, AIServer/Wiki or external publication. Candidate creation is workspace-local output only. No real consumer probes to prepare a live card.
- Snapshot relevant package/build inputs and existing TASK-200 release hashes before publishing. Package payload should match TASK-200 exactly (the reviewed change is Service-only); disclose source-input deltas and production rebuild digest changes without claiming byte reproducibility. Unknown source deltas stop freeze for explanation. Harness code stays out of shipped runtime.
- Use existing guarded SDK invocation with process-local `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` and certificate generation disabled before probes; restore process environment and verify persistent User/Machine environment on all exits. Do not edit common build/publisher scripts to force a PASS.
- Formal candidate creation once per release ID; never overwrite a completed candidate. Preserve failures/logs. Routine local wrapper/fixture fixes allowed within <=10min/check and <=25min cumulative, up to three local runner iterations; a product/publisher defect or unsupported scope returns to Planner. No exhaustive regression or repeated performance/contention tests.
- Ownership: task owns local tools, feed copy, source seals/build/cache/receipts; publisher owns staging. Close child processes/streams/handles. Retain precise evidence paths until development maintainer explicitly retires them. Any cleanup failure preserves initiating error, exact object/owner and bounded next action. Existing releases, live resources and unknown ownership remain protected.

## Acceptance and verification

- Formal offline Publish and Verify-Distribution PASS. Exact package set/hashes, runtime manifest/set/hashes and single production entrypoint validated; native SQLite/licences and production/Harness boundary covered by formal verifier plus focused reflection if needed. No test artifacts or fixture data shipped.
- Reviewed Store/current inputs match frozen TASK-204 snapshots before/after build; packaging and direct build-input binding recorded. Record package comparison with TASK-200 and exact runtime digest deltas. Distinct build source paths may change assembly digests; do not compare unrelated development DLL byte hashes as a reproducibility gate.
- If formal verifier does not execute the revised Store, use one isolated actual-release reflection check for the already-proved lock-boundary behavior with the existing retained TASK-204 helper. Use only task-owned generated files and exact production runtime DLL/dependencies; no new Harness build or contention matrix. Label deterministic scheduling evidence accurately.
- Stable Coder Result records release/runtime/Service hashes, complete inventory/provenance, commands/full logs, environment checks, original errors and resource disposition. Parent then dispatches independent read-only Verifier automatically. No product code changes or full suite reruns by Verifier.
- Prepare a concise next-stage proposal only: candidate install preserving inputs/scope/profile/current Base, startup admission, explicit observation recovery/new epoch, one human Full120s and bounded freshness reads. No gate, connection, observer or real-project fact capture. Actual installation/call budget requires separate operational alignment; historical unused quotas do not carry forward.
- Local candidate PASS does not establish consumer installation, Unity compile/startup, freshness, automatic maintenance, scale, performance or public release readiness.

## Next

Actor: User/Planner. Align a separate bounded consumer upgrade and freshness acceptance against this exact candidate. No installation or live operation follows this local result automatically.

## Stable Coder Result — 2026-11-05

PASS for workspace-local candidate only. Detailed immutable Coder handoff: `.codex-artifacts/task205-observation-fix-candidate-20261105/result.md`; complete pins, inventories, source snapshots, build/feed provenance, full formal publish log, environment and resource receipts retained alongside it.

- Formal `Publish.ps1 -ReleaseId task204-observation-presence-20261105 -Offline` executed exactly once; publisher Verify-Distribution PASS. Exact reused TASK200 feed: 42 files/122003369 bytes, direct inputs unchanged, no downloads.
- Candidate `dist/0.3.0-preview.1-task204-observation-presence-20261105`; package155 files byte-identical TASK200; runtime244 manifest files/245 including manifest. TASK200 unchanged before/after. Only known production source deltas Store and Harness-guarded Program; reviewed three pins match. 738 source/build inputs sealed before/after;259 embedded production source documents bound to frozen current source.
- Release manifest `e890bb9922194551f25ed5be4d626cbdaebed513bed7e7935cd031d2e9de784e`; runtime manifest `1323684360040e5c15d516d389858519cf0ec9333805215bedae1673ef962707`; shipped Service `cecfa03698f1979d70533d4230ee2d984ba0f1a30f7ac2db061624ac16a1d535`. Exact six digest deltas recorded; no byte reproducibility claim.
- One exact retained helper checks actual shipped production Store: lock-boundary deterministic scheduling PASS; no Harness type/references, no suite rerun. Process and persistent environments restored/unchanged; no owned process/staging remains. Resources retained under named development maintainer for explicit retirement. Two bounded administrative wrapper errors preserved, no publisher retry or product change.
- Registered gpt-6.1-sol, inherited main-session reasoning; actual metadata unavailable. No installation/consumer/Unity/MCP/live action. Next operational proposal is in Result only and needs separate scope/call-budget alignment. Local PASS is not consumer freshness/performance/public-release acceptance.

Next actor: independent read-only Verifier. Coder writer released after evidence seal.

## Independent Verifier Result — 2026-11-05

PASS, no actionable findings. Functional verdict and evidence completeness PASS for the local candidate only. Registered `resdb.verifier.standard` / `gpt-6.1-sol`, inherited main reasoning; actual backend metadata unavailable. Parent persists returned report without repeating review.

Verifier independently recomputed 771 evidence pins,738 current source/build inputs,401 candidate files,401 unchanged TASK200 release files and259 bound source documents: zero mismatches. Candidate package155 byte-identical TASK200. Only Store and Harness-guarded Program production-input deltas; six runtime digest differences disclosed without reproducibility claims. Frozen Coder task-card hash matched before this Planner closeout append.

Formal publisher/verifier receipts support offline build, runtime244 plus manifest, single Sidecar production entrypoint, native SQLite/licences and Harness exclusion. Exact retained TASK204 helper against shipped Service proves lock wait then baseline_required, with task completion and lock reacquisition; deterministic scheduling evidence only. Environment/resource closure and both administrative failures retained coherently. No reruns, edits, consumer/Unity/MCP/network/install/publication by Verifier.

Full returned report: `.codex-artifacts/task205-observation-fix-candidate-20261105/verifier-report.md`. Acceptance excludes consumer installation, Unity startup/compile, freshness, automatic maintenance, scale/performance and public release readiness. Next live stage needs separate scope/call-budget alignment.

Completed: TASK-205 immutable local candidate and independent review PASS.
Next actor: User/Planner.
Next action: freeze the concrete consumer installation/freshness acceptance card before any target operation.
