# TASK-212: Consumer recovery acceptance

## Status

STOPPED / PARTIAL CONSUMER EVIDENCE — 2026-11-06. Parent tasks: TASK-209, TASK-210 and TASK-211. One installation, user reopen and direct stdio connection occurred. The first status call stopped on a parent-constructed freshness gate mismatch; no retry/reconnect, recovery, Full or subsequent query. TASK-206/208 remain stopped and immutable; all attempts retain separate budgets.

## Execution Profiles

- Execution mode: subagent
- Coder: none (reuse reviewed tools; no product implementation)
- Verifier: none (parent verifies the bounded operational evidence)
- Reasoning: inherit main session; backend metadata unavailable.
- Selection reason: parent coordinates a user-operated external project and sequential fixed gates. Tooling changes, if essential, require a stable local-only Coder/Verifier handoff before target writes; no silent live repair.

## Objective

Validate the reviewed recovery synchronization repair and observer path handling in the user-created external test project. Recovery must preserve the running Service and end baseline_required; one subsequent manual Full must establish same-epoch applied/caught_up freshness. Direct stdio protocol evidence is labeled LIVE_STDIO_PROTOCOL_NOT_REGISTERED_AI.

## Exact candidate and target

- Target: user-created `G:/RiceProgram/Test/ResdbTest/ResdbTest_0`; historical Editor version 2022.3.62f3, recheck before installation. No ZT or FixtureProject operation.
- Historical expected project_id `70c8159b-a5f8-4eb2-bbc7-ee1f8eee8e1b`, instance_id `367f2a05086801109d69dbbced27bea6ab67b48e8235cfb46b278554a12dcbdb`, config_hash `08aebaac62c2ebc8c662c10a16d70b797cbf63d265adc0fcb340b3c5c152294c`. These are admission expectations, not current verified facts; mismatch stops before writes/connection.
- Historical selected generation `3961a07f-e1df-4485-acd3-1ac97de947af`; reviewed driver intentionally binds this old generation. Historical build_epoch `175b66d8-e607-454e-9e8d-d7952dbd0ccf`. Verify live state and unchanged stored payloads against retained TASK-202 responses before admitting the driver; do not rewrite expected data to fit unexpected state.
- Candidate `dist/0.3.0-preview.1-task209-recovery-reader-path-20261106`.
- Release manifest SHA256 `23ce1b453827a89875da2d89a6f2176571bf24960168706470b14e548fb6b764`.
- Runtime manifest SHA256 `35ac4da0f9423fd636d0af86a36c7c1f8fbd38f0df694371a57eaf1de2642635`.
- Recovery.cs SHA256 `a43f226ced9b486b93f9d59e569b3147b15825992dbcf743d350384be4845f47`, in both reviewed source and shipped Editor package; bind Service embedded source evidence from TASK-211.
- TASK-211 has current integrity PASS / historical execution evidence WARNING. Missing publisher logs and pre-run/resource proof are retained limitations, not retroactively supplied by this attempt.

## Scope and preparation

Only after explicit authorization: one bounded read-only admission, one user close of this Unity project if running, one backup/install/activation, at most one user reopen, one recovery, one user Full120s, one stdio bridge connection and four tools/call requests. initialize/notifications/one tools/list handshake are recorded separately and do not consume tools/call quota; no extra resource query or validation call.

Local evidence root: `.codex-artifacts/task212-consumer-recovery-acceptance-20261106/`. Bind a new live config, gates, output, protected inventory, launch commands and source/dependency hashes before installation; do not overwrite historical tool configs or outputs. Reuse the TASK-206 driver/parser and TASK-210 observer byte-for-byte in task-owned tool copies. Reuse reviewed read-only recovery/protocol collectors where needed and pin their exact dependencies. No new SDK, feed, package, network download, product edit or Publish is needed.

Reviewed driver SHA256 `570c20439c798d672b7fb0b5aff03113a9548110d482ba0a45fe68d13713a59e`; parser `466d5ec902c41df6242294bb5bda27d7a0e65c8fd21cabbc7f4f60672af17093`; TASK-210 observer `bef96862939ffa01e769d4b6b072706f713bb5d5867088982b7a28a5ba71d3da`. TASK-210 final-seal pins its adapter/dependencies. Reuse adequate controls/reviews without rerunning suites solely for a new task ID. Changed executable tooling must receive bounded generated-only self-checks (10min/check,20min cumulative) and an independent read-only review before installation, without real-target access; local wiring corrections preserve failures and cannot weaken assertions.

## Installation and protected state

1. After authorization, capture exact current binding, package dependency/lock, active runtime, profile/scope, selected generation/database and immutable recovery/diagnostic history, Smoke asset/meta inputs, registration and existing control/worker sets. Check target containment/reparse points, ownership, no in-flight commands/workers, and attributable Unity/Service/bridge process identity. Missing closure or unknown active ownership stops; never kill another process to pass admission.
2. User normally closes only this project. Verify its Unity/Service and attributable old bridges have exited. Do not restart or terminate them automatically.
3. Back up every file to be changed and pin the complete new package/runtime. Use the candidate's packaged `Tools~/RuntimeInstall/Install-ClientRuntime.ps1 -ReleaseRoot <exact candidate> -ProjectRoot <exact target> -Activate` exactly once, via PowerShell Core on .NET10, without SDK/build/network. Capture actual process exit and full output; a missing PowerShell LASTEXITCODE is not proof of install failure and never permits reinstall.
4. Change only `com.rice.unity-resdb` in target `Packages/manifest.json` to the exact candidate `package/com.rice.unity-resdb` file dependency. Preserve all other dependency values. Permit Unity to resolve the corresponding package lock/cache changes on reopen; inspect the exact delta, do not edit unrelated lock entries. Prior history showed package task191/runtime task204; do not assume that binding remains current.
5. Verify installed runtime full inventory/hash/ownership and active-runtime manifest, new package dependency and Recovery.cs hash before any live connection. Installed runtime is 244 manifest payload entries plus runtime-manifest and installer ownership file; do not confuse this with the 245-file release runtime inventory. Do not retry partial installation, rollback or switch candidates automatically.
6. User reopens once and confirms no compilation errors, ResDB Ready, Formal Base active, five tools Validate success. Validate is allowed; Repair/re-registration is excluded unless separately aligned. Re-admit actual OS starts/executable paths and project/config identity. Preinstall/reopen process changes are expected; after this seal no Unity/Service restart is accepted.

Allowed writes are the exact package dependency and derived Unity lock/cache state, new runtime release/active pointer, normal matching startup/owner/heartbeat state, one explicit recovery's owned queue/new epoch/history and one Full's worker/publication/application state. Recovery's approved development queue reset is limited to product-owned observation progress; user resources, scope/profile, identity, old generation/database and prior immutable evidence stay protected. New generation publication may update active-generation selection only at the authorized Full phase. Other projects and registrations remain untouched.

## Fixed sequence

1. Before recovery, establish reviewed observer readiness and the sole stdio connection. Call1 `resdb_status({})`: exact old Base readable, freshness unavailable with baseline_required or observation_gap consistent with independently captured startup state. An inherited gap is captured as the condition to recover; new continuity failure after admission stops. Existing current-format corruption, identity drift or pending controls stop.
2. Parent enables the local recovery gate, user clicks Re-establish Observation once. Require canonical owner/command-bound success, one new producer/queue epoch, baseline_required, no Service exit/restart, no automatic Full and unchanged old Base. Recovery bounded by existing 30s product semantics; parent waits at most60s for terminal evidence and never repeats the action.
3. Call2 `res_get_base({guid:"5a91c87dea0c4a638cfdf2cd5fc08b14",require_fresh:false})`: complete old Material payload, new recovery epoch and baseline_required. No enrichment job.
4. Parent enables the local Full gate, user sets Configured stop budget(s)=120 and submits Full Rebuild once (First Full Index if that is the actual button). Observe for at most180s; no cancellation, repeated Full, Retry Service, Pause/Resume or second recovery. Require exactly one attributable new worker request and new generation, canonical same-epoch fence/prepared/applied chain, exact coverage and stored payloads.
5. Call3 `resdb_status({})`: exact newly selected generation and same-epoch fresh/caught_up, applied and observed watermarks equal, applied generation/receipt digest bound to canonical files.
6. Call4 `res_get_base({guid:"69d0a4f6256c41d7be0674095f08d181",require_fresh:true})`: exact complete Animation payload including objectReferenceParameter target, same-epoch fresh/caught_up, no enrichment job.
7. Final30s read-only observation, then normal stdin/owned bridge closure and cooperative observer/collector shutdown with joins. Retain full stdio frames/responses/stderr and final protected-state/process/receipt checks. No extra query after completion. User Unity remains open.

Each tools/call has30s and cumulative tools time120s. Human waits do not consume tools time; driver/observer phase bounds remain1200s and observer total3600s. If a human delay exhausts admission continuity or phase limit, stop rather than refresh/reconnect. Parent rechecks identities/observation/receipts at gates using files, not additional tool calls. Observer sampling every0.25s and five-second continuity limits remain unchanged; samples do not prove every transient.

## Stop, ownership and retirement

First unexpected error, hash/identity drift, new gap after admission, malformed canonical read, unapproved control/worker, failed recovery/Full/freshness or closure error stops the attempt. Keep initiating error/raw path/cause chain; do not retry, reconnect, substitute cached evidence, hide errors, restart, reset or add calls. An outstanding UI instruction is explicitly withdrawn on STOP. Do not kill a still-running product worker; retain its exact identity under product ownership and report a bounded next action.

TASK-212 parent owns tools, bridge/observer/collector children, streams and gates, closes/joins them on success, STOP and cancellation. Failure to close records exact PID/object, reason and responsible next action, without declaring closure PASS. No ambient development MCP registration is created. Installer owns installed releases through its ownership manifest; product owns queue/history/generations. Old runtime/candidate and backups have an explicit rollback/evidence retention reason under repository/consumer maintainer ownership until a later explicit retirement, not an untracked orphan. No deletion/broad cleanup is included.

## Acceptance and gate classification

- Exact candidate package and runtime installed once with backup and full manifest binding; no protected-input/scope/profile drift.
- One successful recovery preserves admitted Service identity, produces new epoch and baseline_required only.
- One manual Full produces exactly one attributable generation with same-epoch fence/prepared/applied proof.
- Four full tool payloads match the independently sealed data/proofs; final Animation require_fresh succeeds and30s observation/closure pass.
- Functional verdict: pending. Functional failures are confirmed recovery/Service survival, payload, publication/application, freshness or protected-state violations.
- Evidence status: pending. Missing prerequisites/tooling-only STOP are BLOCKED or INCONCLUSIVE/PARTIAL for the untested consumer behavior; missing historical logs remain WARNING. Do not turn observer failure alone into a product query failure.
- PASS proves this candidate/target/epoch/sequence only, not registered-AI invocation, automatic maintenance, full-engine scale, performance, long-term stability or public release readiness.

## Verification entry points

- Packaged installer command above; one invocation, full process exit/log capture.
- Task-owned copy of reviewed `driver.py --config <task212/live-config.json> --output <task212/live-protocol>` (no offline flag for authorized live run).
- Task-owned copy of reviewed `observer.py --baseline <task212/observer-baseline.json> --output <task212/live-observer>`.
- User menus: Project Control / MCP Validate; Index / Re-establish Observation; Index / Full Rebuild budget120.
- Exact protected files and all auxiliary collector entry commands are sealed from fresh admission before connection; no whole-project scan or unrelated regression.

## Authorization and next

The user granted TASK-212's one backup/install (package + runtime), at most one close/reopen, one recovery, one Full120 and one connection/four calls. TASK-211 expressly excluded consumer operations; no older grant resumes TASK-206/208. Independent local tooling review passed with one evidence limitation: `snapshot.ps1` does not automatically seal `jobs/<job_id>/{fence,prepared,applied,lifecycle,result}.json`; after Full, the parent must locate the actual job id and independently read and verify the canonical fence→prepared→applied chain and digests before phase 3. This is a mandatory live gate, not a reason to infer publication from query output.

Completed: concrete local operational proposal; no target accessed or changed.
Next actor: User
Next action: User reopens `ResdbTest_0` once and confirms compilation/Ready/Formal Base/five-tool Validate; parent admits the reopened identity before the sole connection.

## Installation result — 2026-11-06

User confirmed normal close. Closed snapshot found zero attributable Unity/Service/bridge processes, no pending controls and the same old selected Base. Initial read-only facts and closed protected records agreed. Sealed 63 records (56 protected, 12 asset files); all 63 backups were verified against their captured hashes. No separate pre-close `admission` snapshot was run because the user had already closed; the recorded parent initial read and the closed snapshot remain distinct. The reopened comparison will use `snapshots/closed/baseline.json` rather than a nonexistent admission snapshot.

The packaged installer ran exactly once: actual process exit0, complete stdout/stderr retained (stderr empty). Runtime246 installed files and manifest/ownership hashes passed; the package dependency now selects the same exact TASK-211 candidate. Only the manifest dependency, active-runtime pointer and packaged launcher changed. Existing package lock, scope/profile, resources, old database/generation and immutable records passed protected comparisons. Old runtimes and backups are retained under the declared owners. No Unity launch, recovery, Full or tools/call occurred. Receipts: task evidence `installation/PASS.json`, `installer-exit.json`, `prewrite-seal.json`, backup tree and `parent/install-closeout.json`.

Completed: one authorized backed-up package/runtime install and closed-state verification.
Next actor: User
Next action: normal reopen and readiness confirmation, without Index/recovery/Query.

## Live attempt and closeout — 2026-11-06

Functional verdict: INCONCLUSIVE for consumer recovery/Full/freshness. Evidence status: PARTIAL. Reopened observing/idle state and new candidate were admitted, then one status tools/call returned the old Base with current-epoch unavailable/baseline_required. Parent incorrectly supplied phase1 observation_gap with null epochs instead of constructing the expected proof from current canonical state. Driver stopped correctly on full_freshness_mismatch:status. This is a parent gate construction error, not an established product defect; the failed gate/response remain immutable. No recovery or Full was submitted and no remaining quota may resume automatically.

Bridge69900 exited0; driver55976, observer151004 and collector128860 were absent after cooperative closure. Observer and collector recorded STOPPED_ON_REQUEST. Unity140364 and Service53368 remain open with unchanged identities, epochs, old generation and worker set. Parent independently compared all56 protected files with zero drift and confirmed no pending controls. The named final snapshot script failed with a null-reference in its prior comparison; its original STOP remains retained, and the independent protection receipt is not represented as a passing rerun of that entry.

Complete conclusion and raw evidence: `.codex-artifacts/task212-consumer-recovery-acceptance-20261106/conclusion.md`, `live-protocol/`, `live-observer/`, `snapshots/final/` and `parent/after-stop/receipt.json`. No product or tooling repair was performed after the frozen first-anomaly stop. Installation stays intact; no reinstall/restart is required merely to correct the gate.

Completed: stopped first live call, retained errors and closed task-owned processes; current protection check PASS.
Next actor: User/Planner
Next action: align local-only correction of phase1 proof construction and final-snapshot prior handling before any separately authorized new live attempt. Unity may remain open; do not click recovery, Full or Query for this stopped attempt.
