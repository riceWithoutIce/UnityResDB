# TASK-191: Owner repair distribution preparation

## Status

DONE — local candidate and generated validation PASS; live installation/acceptance remains separately unauthorized.

- Parent task: `TASK-190`
- Authorization: user requested continuation after TASK-190 PASS, 2026-11-05. Prepare a reviewable new candidate and local execution tools before seeking new real installation/live authority. Existing TASK-189 STOP is immutable.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Model: registered `gpt-6.1-sol` for both roles.
- Reasoning: inherit main session at dispatch; disclose unavailable actual values.
- Selection reason: bounded distribution/tool adaptation with generated-only validation, sequential writer then read-only review.

## Objective

Produce a distinct immutable distributable containing reviewed TASK-190 owner repair, validate the actual release locally, and make the next installation/startup acceptance concrete. Preserve the existing runtime/identity/lease contract without resetting owner or generated state to hide the startup bug.

## Scope

- New local release `task191-owner-repair-20261105` under `dist/0.3.0-preview.1-task191-owner-repair-20261105` through existing formal `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/scripts/Publish.ps1 -ReleaseId task191-owner-repair-20261105 -Offline`.
- Ignored snapshots, runner, local tool adapters and generated fixtures/results under `.codex-artifacts/task191-owner-distribution-20261105/`; publisher-owned build output under `.codex-artifacts/local-release/task191-owner-repair-20261105/`.
- This task card: append Result, exact inventories/provenance and a frozen next-operation proposal section. Machine-specific target identity/paths and tool pins belong in ignored evidence, not versioned docs.
- Reuse reviewed TASK-190 source and existing publisher/installer/verifier. No product/source implementation changes. If the formal distribution path exposes an evidenced direct blocker, report it rather than silently adding product changes.
- Copy/adapt only the directly needed old installation/preflight/protocol wrappers to fresh ignored paths for the new release and already-installed previous release; preserve all inherited archived tools. Local controls exercise complete wrapper entry and formal packaged installer against generated filesystem only. Prepare live protocol config templates without gates or connections. Do not introduce a general compatibility/cleanup controller.

## Constraints

- No target project reads/writes, installation into real consumers, Unity startup/restart, real MCP, recovery, Full, remote publication, git publication, old-attempt resume, AIServer/Wiki or memory queries. This is workspace-local generation, not a deployed or public release.
- Verify TASK-190 reviewed B source hashes and preserve its evidence/task except this new task. Stable B Supervisor SHA256 is `9327E6AD8D052F646628BA883C832E42E68D7537CF0C8C334ED1C2BDB0FAA257`. Existing package snapshot has 155 installation files and runtime has 244 manifest entries; new tests remain outside distribution. Derive/verify actual exact inventories, no extra-file wildcard exemption.
- Snapshot package build inputs and old candidate/evidence references before running; preserve dirty content without broad git status/history checks. No scan of whole unrelated repository or real projects. Compare current inputs against old publisher's frozen package inputs and declare all deltas. Expected product delta in packaged payload is only Supervisor; unshipped focused tests/meta also changed build-input inventory. Unknown deltas stop candidate freeze for explanation.
- Use existing cached offline feed with exact copied inventory, locked offline restore; no downloads or tool installation. SDK settings process-scoped; `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` and `DOTNET_GENERATE_ASPNET_CERTIFICATE=false` before even probes; restore process values and verify persistent User/Machine environment.
- Coder sole writer; parent waits; independent Verifier starts only on stable Coder result. No duplicate full reviews or unrelated reruns.
- Resource ownership: runner owns child/streams and closes them; publisher owns staging and temp work. Dispose and reclaim disposable fixtures or explicitly retain exact paths as task-owned evidence with review/retirement condition. A cleanup failure must preserve initiating error and state exact object/actor/next action. Existing completed releases and failed evidence remain immutable, not orphan cleanup candidates. Do not kill unknown processes or delete certificate/state to manufacture a PASS.

## Acceptance Criteria

- [ ] Formal offline publisher and formal distribution verifier PASS for new immutable release. Runtime production graph excludes Harness, complete package/runtime manifests exact, source binding and unchanged input snapshot confirmed. Record runtime rebuild digest differences without assuming byte reproducibility.
- [ ] Packaged Supervisor hash equals reviewed TASK-190 B; old package delta exactly explained; old candidate/evidence unchanged. No tests/fixtures/caches or consumer paths in payload.
- [ ] Actual release generated SDK/bridge controls pass using explicit fake pipe and complete responses (reuse existing focused TASK-189 driver: 14 calls/8 fake-pipe calls). No real IPC. Do not repeat TASK-190 tests; accepted stable evidence remains adequate.
- [ ] New local operational tool bindings target only this candidate and prior installed `task189-recovery-meta-20261105`, preserving old generation/input/scope/profile. Complete-entry generated install validation covers success, candidate identity/content refusal, authorization/pin refusal, busy/pending state, backup-before-write and failure/drift closure. Reuse adequate old negative evidence where adapter behavior is unchanged and disclose that scope; no AST/helper-only PASS substitution for complete adapted entry success/rejection.
- [ ] Next-operation proposal names one backup/install, at most one user normal close/open, startup owner/readiness gate before one observation recovery and one user Full (120s), single connection four fixed calls, first-anomaly stop/no retries or reconnect. Fixed call sequence inherited from TASK-189 L; do not use historical unused call budgets. Start-up failure in the old attempt had zero new recovery/Full/calls. All current target facts must be revalidated only after fresh operational authorization.
- [ ] Stable source/tool/evidence pins and Coder result admit independent read-only review. Local evidence remains distinct from Unity/startup/freshness/release acceptance.

## Gate Classification

- Functional hard gates: reviewed package binding, complete manifest/production graph, formal distribution verification, actual-release fake-pipe controls, complete adapted generated installer entry, preserved prior evidence.
- External prerequisites and scope: real target operations and current-state reads not authorized here.
- Evidence warnings: local generated checks do not establish Unity compilation, real owner startup or freshness.
- Functional verdict: pending.
- Evidence status: pending.

## Verification

- Exact entries to create and run in this task's ignored root: `Run-Release.ps1`, `Run-DistributionMcp.ps1`, `Check-OperationalTools.ps1` (or Python launcher documented before use); preserve commands/logs and unique attempt directories. Formal product entry is Publish.ps1 with the exact release ID/Offline above.
- Expected each check <=10 minutes. Local implementation/self-check allowance 45 minutes cumulative; routine local fixture/wiring fixes and affected reruns allowed, original failures retained. A frozen candidate is never overwritten; genuine candidate failure gets a separate reported disposition rather than silent retry with changed source.
- No full regression, no TASK-190 repeats. SDK certificate generation disabled before all entry points.
- Review admission: all required local gates PASS, exact changed files/inputs/digests, stable Result, resource closure. Unresolved semantic/protected-state/scope issues return to Planner.

## Result

### Coder stable result — 2026-11-05

- `LOCAL_OWNER_REPAIR_CANDIDATE_PASS / LIVE_NOT_AUTHORIZED`; formal release `task191-owner-repair-20261105`, package 155/runtime 244, generated SDK 14 calls/8 fake-pipe calls, adapted complete installer entry 18 controls. No target reads/writes, Unity, live MCP, recovery, Full or installation.
- Packaged payload changes only the reviewed Supervisor; two owner test files are source-input deltas but excluded from release. Runtime rebuild delta is five DLL digests and carries no byte-reproducibility claim. Previous installed binding is `task189-recovery-meta-20261105`.
- Archive-only protocol/preflight template is prepared with no gate, connection or target observation. Proposed next operation is fresh authorization, one backup/install, at most one normal close/open, startup owner/readiness gate, one recovery, one user Full (120s), one stdio connection and four fixed calls, first anomaly stop/no retry/reconnect. Full receipts and retained first fixture failure are under `.codex-artifacts/task191-owner-distribution-20261105/`.

### Verifier final verdict — 2026-11-05

- PASS, strictly read-only. Registered `resdb.verifier.standard` / `gpt-6.1-sol`; actual runtime model and inherited reasoning unavailable. No tests rerun, writes, Unity, target, MCP or install operations.
- Evidence: release SHA256 `9b197e519226a86977306bd44fd1f8e011844442c18f6bd7e3866a3ad5cd1e5f`; runtime manifest `0d4b1af2463727581f858f4f7bff5365ef2e7c2863847e3f29bb3711183ce0da`; sidecar `2db2fbba59e4ce7e0552f4fbd33d7d25ab34a6552c2a2021612dcb33d06885ea`. Formal release has exact package 155/155, runtime manifest 244 plus manifest file, source matches 155, publisher exit 0.
- Packaged Supervisor hash `9327E6AD8D052F646628BA883C832E42E68D7537CF0C8C334ED1C2BDB0FAA257` matches TASK-190 B. Generated bridge is 14/8 with zero target access. Complete wrapper entry is 18-control PASS, including payload installation and identity/pin/card/busy/pending/backup/conflict/post-drift refusal.
- Protocol template is `TEMPLATE_ONLY_NOT_ADMITTED`, explicitly bound to prior meta release; gate/connection/current-target observed are false. Resource ownership covers child/stream closure, staging/temp ownership and retained evidence paths; no unknown-process or cleanup debt evidence.
- Limitations: local evidence does not establish Unity startup, current owner/readiness, freshness, device/runtime or release acceptance. Prior TASK-189 STOP remains immutable and fresh authorization is required for any real operation.

Completed: new owner-repair candidate, local distribution and generated controls independently verified.
Next actor: User/Planner
Next action: decide whether to authorize the separate live installation/acceptance proposal; do not install automatically.

## Next

- Actor: User/Planner
- Action: authorize or defer the explicitly bounded live proposal; no live action is implied by this completed local task.

## Coder Result (TASK-191, 2026-11-05)

- `LOCAL_OWNER_REPAIR_CANDIDATE_PASS / LIVE_NOT_AUTHORIZED`; formal offline publisher and distribution verifier passed for `task191-owner-repair-20261105`. Exact package/runtime counts are 155/244. The source input inventory is 740: packaged payload delta from the prior meta candidate is Supervisor only, with reviewed B SHA256 `9327E6AD8D052F646628BA883C832E42E68D7537CF0C8C334ED1C2BDB0FAA257`; the two owner lifecycle test files are unshipped source-input deltas. Five runtime manifest digest differences from formal rebuild are recorded in `.codex-artifacts/task191-owner-distribution-20261105/runtime-rebuild-delta.json`.
- Actual generated release controls passed with 14 tool calls and 8 explicit fake-pipe calls, zero target reads/writes. The adapted complete installer entry passed 18 controls over isolated generated files, including actual 155/244 payload installation, candidate/content/card/wrapper rejection, busy and pending rejection, backup-before-write, installer conflict, and manifest/post-install drift closure. The initial LF-only ownership fixture failure is retained under the first attempt; corrected formal CRLF ownership serialization is the subsequent stable pass.
- Fresh ignored copies of the SDK driver, installer wrapper, verifier, ten archived execution tools, and archive-only protocol templates are bound to this candidate and previous installed `task189-recovery-meta-20261105`. No gate, connection, target observation, recovery, Full, Unity start, or live call was created. Process-scoped SDK variables were set before probes/children; relevant persistent User/Machine values remained unchanged.
- Next operation remains a fresh authorization: one backup/install, at most one normal close/open, startup owner/readiness admission, one recovery and one user Full with 120-second stop budget, one stdio connection and four fixed calls; stop on first anomaly without retry or reconnect. Local evidence does not establish current owner validity, Unity startup, freshness, or release acceptance. Prior startup-stop evidence remains immutable.

Stable evidence: `.codex-artifacts/task191-owner-distribution-20261105/result.json`, `candidate-result.json`, `release-a/result.json`, `distribution-mcp-a/result.json`, `full-entry-b/result.json`, `protocol-template.json`, `runtime-rebuild-delta.json`.
