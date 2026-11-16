# TASK-197: External consumer first setup

## Status

DONE / FIRST SETUP PASS — 2026-11-05. One authorized installation completed; user-provided screenshot confirms Project Control availability and expected uninitialized state, and user explicitly confirmed no compilation errors.

- Parent task: TASK-196. TASK-195 remains a separate terminal STOP against its original target.
- The user manually created and selected the external ResdbTest_0 project. Exact machine path and inspection belong in the ignored task record.

## Execution Profiles

- Execution mode: session; Planner prepares and records the bounded installation, User owns Unity interaction.
- No implementation or separate Coder/Verifier dispatch is proposed. Product defects return with the original error and a scoped repair proposal.
- Runtime model/reasoning metadata is not independently verified.

## Objective

Install the existing immutable Package and matching prebuilt Runtime into the newly created consumer and verify package compilation and Project Control availability. This is a fresh installation, not a continuation of the old production-project acceptance.

## Scope

- Candidate: `dist/0.3.0-preview.1-task191-owner-repair-20261105`; release.json SHA-256 `9b197e519226a86977306bd44fd1f8e011844442c18f6bd7e3866a3ad5cd1e5f` matches the reviewed candidate record. Full package/runtime inventory validation remains mandatory at installation, before writes.
- Evidence, original small configuration backups and install receipts: `.codex-artifacts/task197-consumer-first-setup-20261105/`. No new external artifact root.
- One installation using the release's own standalone `Tools~/RuntimeInstall/Install-ClientRuntime.ps1 -ReleaseRoot <release> -ProjectRoot <selected-consumer> -Activate`, under its required compatible PowerShell/.NET host. No SDK, restore, rebuild or downloads in the consumer.
- Bind the consumer's `Packages/manifest.json` to the immutable distributed Package snapshot, preserving other dependencies and recording the exact delta. Unity may update its packages-lock and ordinary generated import/compilation state when the user reopens it.
- Before installation, verify the exact target and no active target Unity/Service/bridge. Ask the user to close only this project normally if needed; never terminate unrelated processes. Validate candidate and current target again before writes.
- User opens the project after installation using its recorded Unity version, confirms no compilation errors and opens Tools > Unity ResDB > Project Control. Record the actual displayed uninitialized state; Service Ready is not required before explicit initialization.

## Constraints and non-goals

- Current consumer Unity version is **2022.3.62f3 (96770f904ca7)**. Package declares Unity 2022.3; this is declared compatibility, not proof of compilation. Do not downgrade the user-created project to the earlier production target's patch version.
- No project creation, tool-driven Unity launch, automatic initialization, scope/profile change, MCP registration/connection/query, Full/Index, recovery, Pause/Resume or freshness acceptance in this slice.
- No migration of FixtureProject/production project identities, databases, Library, settings or source assets. No reads/writes to the old production project, no user/global configuration changes, no candidate/source edits or repository publication.
- No managed installation files are silently deleted on failure. Retain exact partial state, backups, actor and next action. Close only owned installer children/streams; no unowned process kill or repeated install loop.
- Stop at the first installation/integrity/compilation anomaly; retain its error and receipts. Local implementation evidence and prior target PASS do not substitute for this consumer's result.

## Acceptance and verification

- [x] User authorizes this exact candidate, new target and installation/compilation scope.
- [x] Target/version, compatible installer host, no-active-use admission and complete candidate inventory validated; small original configuration backed up before writes.
- [x] Matching Runtime installed/activated, UPM dependency bound to the distributed snapshot, exact deltas and receipt recorded.
- [x] User confirms compilation and Project Control availability; uninitialized state accurately reported. No Service Ready, query, Base or freshness PASS inferred.
- Only scoped installation/inventory/config checks; no regression suite, source build or MCP calls. Each automated check <=10 minutes; if exceeded, stop and report. User compilation/import duration is recorded separately.

## Gate classification

- Functional verdict: FIRST SETUP PASS; evidence status: COMPLETE for installation plus user-confirmed compilation/UI scope.
- External prerequisite: none for this completed slice. Installation authorization was consumed by the one completed installation.
- Compatibility evidence: user-confirmed compilation and screenshot-backed package UI loading in the selected Unity 2022.3.62f3 project; runtime/query/freshness acceptance remains separate.

## Result

Read-only inspection found the user-created project, Unity 2022.3.62f3, no ResDB dependency in Packages/manifest.json, no project .codex/config.toml and no Library/ResDB. Assets top-level contains Scenes and Scenes.meta. No project files were changed, no process inspected/terminated, and no connection or Unity action performed. Candidate release manifest hash matches the TASK-191 independent review; full payload validation is deferred to installation admission.

### Authorized installation result — 2026-11-05

- User authorized this card. Executed exactly one task-owned `install-once.ps1` invocation of the distributed standalone installer with `-Activate`; installation completed in 15.210 seconds (10:09:21.9388942–10:09:37.1484432 UTC). Host: PowerShell Core 7.6.5 / .NET 10.0.11. No process was terminated, Unity launched or MCP called.
- Before writes, revalidated exact selected target/Unity version, target ancestors/no reparse, no matching active target processes, absent prior ResDB/MCP state, pinned release manifest, complete exact Package 155 files and Runtime 244 entries plus manifest, and per-file lengths/SHA-256. Formal installer repeats its candidate validation before copying.
- Backed up and verified original Packages/manifest.json, Packages/packages-lock.json and ProjectSettings/ProjectVersion.txt under the ignored task root. Manifest changed by exactly one distributed-package dependency insertion; every other original byte is preserved. Installed/activated Runtime, launcher and ownership marker stay under the consumer's Library/ResDB/runtime. Lock and Unity-version hashes remained unchanged at installation completion.
- Post-install full Runtime inventory/length/hash, installed manifest, active pointer and launcher all PASS. Library/ResDB contained only runtime, with no initialization/index/Service state or MCP registration. Target process admission remained clear. These statements bind installation completion, before the user's later Unity import/compilation.
- Evidence: `.codex-artifacts/task197-consumer-first-setup-20261105/installation-result.json`, `installer-output.txt`, `target-process-admission.json`, original small backups, `manifest.proposed.json`, `manifest.after.json` and `active-runtime.after.json`. Task-owned wrapper SHA-256 `52ecf3c538a94ce83aae6a93c986302290fc1b8af74ff925bc9c8d0fad70dd20`; PowerShell parser check passed before execution. Wrapper is one-shot task tooling, with no resident helper or ongoing connection.
- User asked to open the selected project in Unity 2022.3.62f3, wait for import/compilation and report Project Control availability and displayed state. Do not initialize, register MCP or index. Actual compilation/UI acceptance remains NOT RUN until the user reports it; no Ready, Base, freshness or release acceptance is claimed.

### User compilation and UI acceptance — 2026-11-05

- User supplied a Project Control screenshot showing the exact selected ResdbTest_0 path, package 0.3.0-preview.1, Setup `Not initialized`, Service `Not ready: initialize a valid project binding`, default `Acceptance baseline (acceptance_pending/v1)` and activation epoch 0. These are the expected pre-initialization state, not a Service startup failure. User then explicitly confirmed `没有编译报错`.
- Evidence: ignored task-root `project-control-uninitialized.png` (byte-preserving copy of the user attachment) and `user-compilation-acceptance.json`. Compilation is user-confirmed evidence; no independent compiler-log or live MCP acceptance is claimed.
- TASK-197 closes with FIRST SETUP PASS. No new target read/write, initialization, profile change, MCP connection, query, worker or Full was performed while recording this acceptance. The screenshot's displayed state is retained as observed, without extrapolating to later target state.

## Next

Actor: User/Planner. Action: align and authorize the next new-target slice: one explicit user Initialize Project, then one explicit Formal Base profile activation and bounded read-only readiness/identity verification. Proposed budget: no install, test-asset creation, MCP registration/connection/query, recovery or Full/Index; at most 60 seconds of automated readiness observation, stop at first error with no retry/restart. User performs Unity actions; generated project configuration/control/identity/Service state remains project-local, and evidence stays under repository .codex-artifacts. Existing TASK-195 STOP remains immutable. TASK-197's authorization explicitly excluded initialization/profile changes, so do not perform or prompt those actions until the new scope is authorized.
