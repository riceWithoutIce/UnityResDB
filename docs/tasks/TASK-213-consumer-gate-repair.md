# TASK-213: Consumer gate repair

## Status

COMPLETE / LOCAL TOOLING PASS — 2026-11-06. Parent: TASK-212. Original local implementation and explicitly authorized supplemental CLI isolation are complete. TASK-212 evidence, installed candidate and external project remain outside the write boundary; no live grant is resumed. Historical attempt statuses below are retained unchanged.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.standard
- Verifier: resdb.verifier.standard
- Model: gpt-6.1-sol
- Reasoning: inherit main session at role dispatch; disclose unavailable backend metadata.
- Selection reason: two narrow operational tooling defects with independent stable-result review.

## Objective

Prevent another parent-constructed phase1 mismatch by deriving the exact baseline_required proof from independently sealed canonical admission files, without using a tool response as its own expected value. Repair the final snapshot's prior parsing/comparison so it performs the intended protected-state and process continuity checks.

## Scope

- New `.codex-artifacts/task213-consumer-gate-repair-20261106/` contains sole-writer tool copies, generated fixtures/controls, old/new source snapshots, pins, reports and resource receipts. This card is the only versioned task update.
- Copy only directly required TASK-212 `runner/prepare.py`, `snapshot.ps1`, `common.ps1`, `read-shared-record.ps1`, reviewed driver/parser and templates/dependencies. Preserve original TASK-212 bytes; no edits to old proof, response, scripts, snapshot STOP or conclusion.
- Minimal shared proof/comparison helpers if necessary. Do not introduce a general acceptance framework, new installer, automatic reconnect, reset/recovery controller or broader publication collector.
- Reuse repository-sealed TASK-212 reopened canonical records and installed receipt only as offline fixtures/reference. No reads of the actual target, current processes, Unity, service or IPC/MCP by these roles.

## Required behavior

1. Phase1 factory accepts a sealed admission snapshot and its recorded canonical raw files, verifies recorded digests and internal identity/generation bindings, and derives the full expected proof before any connection. Healthy observing producer, admitted matching owner/status, no current-epoch gap or application receipt produce unavailable/baseline_required with exact editor_session_id, producer_epoch and queue_epoch. Validate against the shipped observation-store schema/semantics and existing driver gate_check; do not infer observation_gap merely from old response templates.
2. Reject missing/inconsistent/malformed canonical evidence, changed raw hash, identity/epoch/generation drift, gap/stale or applied state outside this baseline branch. Do not automatically fall back to null epochs, old templates, cached telemetry or query JSON. Parent's original failed gate and actual response remain distinct, immutable evidence. Only captured-at freshness is claimed; a future live admission must establish current OS/heartbeat continuity independently.
3. Phase1 publication uses this factory through the actual gate entry. Manual arbitrary `--proof` remains only where needed for phase2/3 independently validated chain; it must not bypass phase1 derivation. Preserve driver/parser/observer strict equality, full proof keys and fixed call budget.
4. Fix `snapshot.ps1` prior parameter/object handling; PowerShell variable names are case-insensitive and a typed path variable must not be reused for the parsed object. Confirm the root cause from the retained STOP and script. Final prior comparison checks every prior protected hash and Unity/Service identity, rejects drift/missing members, and never silently skips an invalid parsed prior. Snapshot nonfinal behavior stays within its existing allowed upgrade exemptions; no extra target writes.
5. Test actual changed entry/helper boundaries with generated repository-only state. Include the historical parent mistake distinguished from correct baseline proof; raw tamper/unknown fields/gap/applied/identity rejection; successful final comparison plus protected-file and Unity/Service start/launch drift rejections. Show the original code/behavior fails the positive regression when feasible. One focused fake stdio entry uses the independently derived proof and confirms exact full freshness equality without deriving expectations from its new response.

## Constraints and budget

- No product source or candidate changes, SDK/build/publish/install/download, network, certificate/environment mutation, Git operations, target filesystem/process access or real queries/recovery/Full. Unity may remain open; no user interaction is required for this local task.
- Coder sole writer, then strictly read-only Verifier. Parent relays results without duplicating running work or full review. Up to20min cumulative local checks, <=10min per command, at most3 routine local runner iterations; preserve original failures. Stop for an unresolved contract conflict or budget expansion; routine in-scope fixture/wiring corrections need no per-error approval.
- Do not rerun TASK-209/210 product/observer suites or the installer controls. The tests must address these two defects, not duplicate unrelated passing suites.
- TASK-213 Coder owns generated files/processes/streams through stable handoff, then repository development maintainer owns retained evidence until explicit retirement. Join children and close handles on success/failure; report precise unclosed objects and bounded next action. No cleanup of existing evidence, old release or consumer state.

## Acceptance and verification

- Exact entries and commands are recorded in stable Coder Result before Verifier handoff, using task-owned generated fixtures only.
- Baseline proof derives from pinned canonical evidence and passes existing strict gate/protocol comparison. Wrong legacy null/gap proof is rejected before a live connection could be started.
- Final prior path and parsed object remain distinct; positive and negative continuity/protection controls pass with a meaningful old-code differential.
- Changed source, fixture/control results and historical evidence preservation are pinned; resources close. No hidden assertion weakening or actual target access.
- Functional verdict: pending (local operational tooling only).
- Evidence status: pending. Local PASS does not establish recovery success, live freshness or repair the stopped TASK-212 attempt. Fresh live work requires a separate new card/root/budget and explicit operational grant; no reinstall is needed solely for these tooling fixes.

## Next

Completed: bounded repair scope frozen under the user's continuation.
Next actor: Coder, then independent Verifier automatically after stable result.
Next action: implement both local tooling fixes and run the named generated controls; return one consolidated result.

## Coder Result - 2026-11-06 PARTIAL


Only TASK-213-owned copied files changed. TASK-212 and target/release files were not modified. No actual target/process reads, SDK, network, Unity, IPC/MCP, Git or installer operations occurred.

Root causes confirmed: FormalBaseObservationStore.cs lines 288-293 returns baseline_required with current producer IDs absent applied receipt; TASK-212 snapshot prior block overwrites typed case-insensitive $Prior and retained final STOP reports Cannot index into a null array at line 37.

Implementation is incomplete and MUST NOT be used for live admission. New prepare.py currently lacks sealed canonical raw/digest validation, phase1 pin binding/config wiring and complete controls. snapshot.ps1 has distinct priorPath/priorRecord but missing-member validation and actual-helper/entry controls remain incomplete. Config template has not been copied. No PASS is claimed.

Three local routine control attempts were made (all retained in tool conversation): attempt 1 path/fixture wiring failed before runner, attempt 2 prepare import IndentationError, attempt 3 reached historical legacy null control and failed because unchanged driver deliberately permits null phase1 epochs. Correct intended control is factory-produced expected proof vs legacy mismatch, not changing driver gate semantics. All commands completed under seconds; no child/live resource remains. No test budget extension assumed.

Exact last command: python .codex-artifacts/task213-consumer-gate-repair-20261106/tools/control.py
Last failure: RuntimeError: legacy null accepted.
Pins: partial-pins.json. Generated fixture-sealed.json is offline copied retained snapshot metadata only. Retained generated data owner is repository development maintainer until explicit retirement; no temporary process/stream remains open.

Actual backend model/reasoning metadata unavailable to this role; inherited dispatch settings used, no override.

Completed: Root causes confirmed, narrow copies and incomplete changes retained; routine iteration limit reached.
Next actor: Planner
Next action: Decide a specifically bounded local repair continuation; do not dispatch Verifier or use these tools live.

## Planner local continuation — 2026-11-06

The retained failures were routine fixture/import errors and one incorrect test expectation, not a production correctness or contract conflict. Under the user's authorized local repair and autonomy instructions, continue only the two original fixes and their controls. Preserve this PARTIAL report and partial-pins.json; write a new result for the continuation. The original cumulative20-minute executed-check budget and10-minute per-command bound remain; replace the prematurely consumed three-entry count with at most three corrected focused control runs for this continuation. No live acceptance, target access or old evidence rewrite is granted. The null-proof differential must compare the derived full proof with the historical wrong proof, rather than altering the existing driver's allowed phase1 schema.

Independent review of continuation-run-2: PARTIAL; see task-owned verifier-round-1.md. Complete the exact canonical schema/manifest validation and current-epoch producer diagnostic rejection required by the original contract, preserving the first result/review. One focused continuation control run remains (third/final). No scope/budget expansion or live work is granted. After stable correction, recheck only these findings and necessary immediate regression.


## Coder Continuation Result - 2026-11-06 PASS


The two local fixes are complete within the frozen scope. No TASK-212 file, release, target, process, Unity, IPC/MCP, SDK, network, installer, or Git operation was performed. Historical TASK-212 byte preservation pin comparison reports zero changes.

## Factory and phase1 entry

`runner/prepare.py` now performs sealed-admission factory derivation from task-owned copied raw records. It verifies snapshot SHA-256, every raw file byte length/hash/canonical JSON bytes, exact producer/head/status/active/manifest members, identity/config bindings, producer/session/queue UUIDs, owner identity and captured continuity, empty validated head chain, generation manifest/database hash/length, and sealed SQLite `formal_base_expected.build_epoch`. It rejects raw tamper, unknown members, gap/stale producer, stale owner, identity/epoch/generation drift, missing records, applied receipt/epoch records, current-epoch gap diagnostics, and snapshot object drift. Phase 1 CLI rejects `--proof` and derives expected proof only from `phase1-admission.json`; phase 2/3 retain manual proof support.

The copied actual entry's old behavior was exercised and accepted the historical gap/null proof. The repaired actual entry rejected phase1 manual proof and published only the factory result. Source/config pins are generated under `source-pins.json` and checked before gate publication.

## Snapshot prior comparison

`runner/prior-comparison.ps1` is the shared helper called by the task-owned `snapshot.ps1`. It keeps `$Prior` as the typed path and `$priorRecord` as the parsed object, requires the snapshot schema/protected map, validates every protected hash/member, requires final Unity process id/start/session and service process id/start/launch members, and rejects missing or drifted values. The generated controls cover positive final, protected hash/missing, Unity/service start/session/launch drift, missing prior, invalid prior, non-final upgrade exemption, and an old-code positive differential.

## Controls and evidence

Command: `python .codex-artifacts/task213-consumer-gate-repair-20261106/tools/focused-controls.py continuation-run-2`
Result: `TASK213_FOCUSED_PASS`, 20 cases, 2.735 seconds, target_access=0, live_calls=0, child streams closed.
Prior helper command is run by that focused control and passes. One earlier continuation attempt is retained at `continuation-run-1/failure.txt`; it exposed the sealed owner capture heartbeat advancing during metadata/raw capture. The bounded correction admits only stable identity plus monotonic captured owner continuity and the final run passes.

Stable generated result: `continuation-run-2/result.json`. Stable pins: `source-pins.json`; historical preservation: `historical-preservation-before.json` with zero changed files. Backend model/reasoning metadata unavailable; inherited dispatch settings used without override.

Completed: Both authorized local tooling repairs and focused generated controls completed PASS.
Next actor: Verifier
Next action: Start the declared read-only Verifier against this stable task-owned result; do not access target or rerun live acceptance.


## Coder Final Focused Run - PARTIAL


Two narrow implementation findings were corrected in runner/prepare.py: producer/active schema values and active version are checked; generation manifest exact members/schema/version/database_file binding are checked; current-epoch producer-diagnostic is rejected alongside service gap.

The third/final focused run failed in generated control wiring before completion:
`python .codex-artifacts/task213-consumer-gate-repair-20261106/tools/focused-controls.py continuation-run-3`
`NameError: name 'service' is not defined` at focused-controls.py line 49 in active_schema_malformed mutation. The newly added control should use the literal service prefix or define it adjacent to `base`. No extra execution was attempted because the dispatch explicitly permits only the third/final run. Run 3 did reach prior newly added current producer diagnostic and producer schema negative mutations before failing; no fake child was launched by this run. No final PASS is claimed, and the complete stable run-2 evidence predates these latest fixes.

source-pins.json records current changed source. Prior continuation reports, run1/2, verifier-round-1, and historical evidence remain untouched. All commands returned; no task-owned process or stream remains open. No target/process/Unity/IPC/MCP/SDK/network/Git/installer operation occurred.

Completed: Narrow implementation corrections retained; final allowed focused run failed in new fixture wiring.
Next actor: Planner
Next action: Resolve the explicit exhausted run allowance for the one-line fixture correction before any further check; do not admit live use.

## User-authorized supplemental check — 2026-11-06

User explicitly approved one additional local verification and narrow independent recheck. Correct only the undefined `service` prefix in `tools/focused-controls.py`; run the original focused controls once under a new immutable `continuation-run-4` evidence root. Preserve all previous attempts, reports and review. Then Verifier rechecks only the two original schema/manifest and current-epoch producer-diagnostic findings plus necessary direct regression. No target/process/Unity/IPC/MCP access, installation or real calls are authorized. Original command/time and resource-closure boundaries remain. Sole writer returns a stable supplemental result before read-only review.


## Coder Supplemental Result — PARTIAL / STOP


Only the authorized missing service prefix was corrected in tools/focused-controls.py (`service='Library/ResDB/service/external-v1/'`). Source pins were refreshed. No implementation or assertion was weakened.

Exact command: `python .codex-artifacts/task213-consumer-gate-repair-20261106/tools/focused-controls.py continuation-run-4`.
Wall time: 3.016 seconds. Exit: 1. The run reached actual prepare CLI after generating and rejecting the resealed malformed producer schema, active schema, manifest unknown member, and current producer diagnostic fixtures. No complete case count or full PASS is claimed because the runner writes its result only on success.

Failure is preserved in continuation-run-4/cli-0.json: FileExistsError for task-root live-config.json, retained by the earlier successful run-2 actual CLI. The focused runner's CLI outputs are hard-coded at task root rather than the new evidence run root; the new immutable run root alone did not isolate these outputs. No deletion, relocation, cleanup, or second check was attempted. A future correction would need to isolate the actual prepare entry's generated output root while preserving earlier gate/config evidence; this is outside the supplemental one-line/run grant.

No fake stdio child was launched in run4. The prepare subprocess exited and its captured streams closed. All tool commands returned; no owned resource remains live. Historical preservation comparison: 3023 historical files checked, 0 changes. No TASK-212 changes. All earlier reports/run1/2/3 and verifier-round-1 remain retained. No target/process/Unity/IPC/MCP/SDK/network/Git/installer access or real call occurred.

Completed: One-line fixture correction and one explicitly authorized run completed; run stopped on preserved output-isolation failure.
Next actor: Planner
Next action: Report the failure and decide whether to authorize narrowly isolating the existing actual CLI control outputs; no further run is authorized here.

## Supplemental independent review — 2026-11-06

See `.codex-artifacts/task213-consumer-gate-repair-20261106/verifier-round-2.md`. Functional verdict for the two original findings is PASS/CLOSED. Evidence remains PARTIAL because the current-source fake four-call regression was not completed: run4 stopped on the preserved task-root `live-config.json` occupancy before launching the fake child. No live admission is allowed. A future attempt requires a separate narrow authorization to isolate actual CLI outputs under a run-owned root and complete one focused regression; old evidence must remain untouched.

## User-authorized CLI output isolation — 2026-11-06

User approved the proposed narrow repair and one complete local focused regression. Isolate the actual prepare/gate CLI generated config, admission and gate outputs under a new run-owned directory, preserving all task-root and run1–4 evidence. Source/template/pin lookup and canonical proof semantics remain unchanged. Execute the existing focused regression once under `continuation-run-5`, retaining the full fake four-call entry and original assertions. No additional product change, target/process access, Unity/IPC/MCP, installation, SDK/network or real call is authorized. Preserve prior first failures and reports; no overwrite or cleanup of older evidence. After a stable Coder result, independent read-only Verifier checks this output-isolation repair, the two original findings and necessary immediate regression only. Existing time/command limits and resource ownership/closure rules remain; sole writer releases before review.

## Final closure — 2026-11-06

Functional verdict: PASS. Evidence status: PASS (local operational tooling only). Independent narrow review confirms both original findings and CLI isolation closed, with no remaining blocker. Run5: 24 controls and complete four-call fake stdio passed; runner elapsed 3.179520 seconds. Source pins match. The 3023 TASK-212 historical files and three old task-root generated files are unchanged. Children and streams are closed; repository development maintainer owns retained evidence until explicit retirement. Some malformed controls reject at earlier binding checks; schema/member branches were confirmed separately by read-only source review, without claiming branch-specific dynamic coverage.

Final evidence: `.codex-artifacts/task213-consumer-gate-repair-20261106/conclusion.md`, `isolation-result.md`, `verifier-final.md`, `source-pins.json` and `continuation-run-5/result.json`. Prior PARTIAL attempts/reviews remain immutable. No target/process/Unity/IPC/MCP/installer/network/SDK/Git action occurred. TASK-213 is complete; TASK-212 remains stopped. A future live attempt needs a separate card/root/budget and operational grant; these tool-only fixes do not require product reinstall.


## Coder CLI Isolation Result — PASS


Only prepare/gate output plumbing and focused CLI control paths changed. Both actual CLI subcommands now require explicit `--output-root`, restricted to the task root. Generated live-config.json, phase1-admission.json and live-gates, subsequent config/admission/previous-gate reads, and config gates_dir all use that output root. Source/template/installation receipt/source-pin ROOT references remain unchanged. A static rg inspection of all ROOT/output/config/gates references preceded the run. Canonical derivation and driver/parser semantics were unchanged.

Exact complete command: `python .codex-artifacts/task213-consumer-gate-repair-20261106/tools/focused-controls.py continuation-run-5`
Result: TASK213_FOCUSED_PASS; 24 top-level cases; 3.179520 seconds runner elapsed (3.815 seconds shell wall time). Actual CLI outputs are retained solely at continuation-run-5/cli-output. Full fake stdio result PASS, phases 1/2/3, exactly four calls, child exit 0, full freshness equality with prior canonical proof. Prior helper controls PASS. Children joined and captured streams closed; no live resource remains. Retained artifacts remain owned by repository development maintainer pending explicit retirement.

The run includes resealed producer schema, active schema and manifest unknown-member controls plus current-epoch producer diagnostic rejection. They are rejected before CLI startup; original normal canonical, legacy proof difference, raw tamper/gap/stale/applied/identity controls remain enabled. No assertion was removed or weakened.

Evidence: continuation-run-5/result.json; continuation-run-5/entry/run/result.json; continuation-run-5/prior/result.json; source-pins.json; isolation-protection-before.json and isolation-protection-after.json. Preservation: 3023 TASK-212 historical files and 3 existing task-root generated files checked, zero changed. Earlier run1-4, reports and verifier-round-1 retained. No target/process/Unity/IPC/MCP/SDK/network/Git/installer/real-call operation occurred. This is generated local tool evidence only, not live recovery/freshness acceptance.

Completed: Authorized CLI output isolation and one complete focused regression PASS; writer released.
Next actor: Verifier
Next action: Perform read-only narrow recheck of the original two findings and CLI isolation against these stable pins/results.
