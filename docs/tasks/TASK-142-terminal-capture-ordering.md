# TASK-142: Finalize capture inventory after process exit

## Status

AUTHORIZED — 2026-10-21. User accepted the bounded TASK-140 P2 capture repair: new script copies, inventory only after relevant child exits and redirected logs close, unchanged capture/protection stages, first failure stops, original error retained. No real-project capture replay or operational run is authorized.

- Parent task: TASK-140.

## Execution Profiles

- Execution mode: subagent.
- Coder: resdb.coder.deep, sole writer until stable FINAL.
- Verifier: resdb.verifier.deep, independent read-only following stable completion.
- Reasoning: native main-session inheritance at each dispatch, no override; disclose actual values as unavailable if tools do not expose them.
- Selection reason: process/log ownership, failure propagation and complete evidence boundaries.

## Objective

Close the local administrative P2 without altering product behavior or historical Results. TASK-140 Capture-Terminal.ps1 hashed its own redirected stderr before the outer Capture-Terminal-Once.ps1 released that log, causing sharing-lock exit 1 after valid terminal/diagnostic files had already been saved. Integrity/FinalState never ran and remain unverified for that historical attempt.

Separate semantic terminal capture from final evidence inventory. The outer orchestration finalizes the intended evidence set only after contributing children and redirected log writers have closed, including all completed-stage logs and raw receipts. A later inventory error must never overwrite an earlier stage error or turn an incomplete chain into PASS.

## Scope

- New task-owned scripts, generated fixtures and results only under `.codex-artifacts/task142-terminal-capture-ordering-20261021/`, plus this card.
- Copy the directly needed TASK-140 terminal capture/orchestration scripts with exact pre-edit/provenance hashes. Modify only inventory ownership/timing, stage orchestration and necessary bounded test seams. If common helper extraction is useful, keep it minimal and task-local. Do not introduce a general process runner, new dependencies, runtime scaffolding or operational configuration.
- New Capture-Terminal copy removes its final directory-level inventory work; terminal result/lifecycle/diagnostic reads, binding checks and summary remain unchanged. Integrity and FinalState stage bodies are retained unchanged. Original TASK-140 scripts and all receipts/manifests are immutable.
- An explicit local generated-data harness invokes the actual new orchestration/inventory implementation using harmless child stage fixtures. Generated stages must be unmistakably test inputs and never accepted as production evidence. Future production use of the repair requires separately prepared target/run bindings and review; this task must not silently turn the old run into a new capture attempt.

## Frozen behavior

- Existing success order remains terminal -> integrity -> final-state, each at most once. The first launch/exit/capture failure skips later semantic stages, exits nonzero, records exact failed stage/exit and preserves raw stderr/stdout. No retry or cleanup that erases failure.
- Capture-only children do not enumerate/hash their own redirected output. Final evidence collection happens after relevant subprocesses have exited and redirection has closed. Include stdout/stderr of every attempted child, authoritative raw receipts and terminal/integrity/final-state outputs when reached, stage-result record and script provenance. Be explicit about the self-referential inventory/outer finalization receipt; do not solve locking by broad `.log` exclusions or swallowing unreadable evidence. An outer active redirected log must not be claimed as closed/frozen; structure orchestration/ownership or explicit pending state accordingly.
- Preserve an initiating stage failure as original_error if inventory finalization also fails; report finalization failure separately and fail the overall chain. If stages succeed but inventory fails, overall result is not PASS. Evidence freezing after failure is administrative preservation only, not permission to run skipped stages.
- New attempt/run fixtures use unique, non-overwriting paths/CreateNew receipts. Keep inventories internally coherent: lengths/hashes reflect final bytes, result receipts are not mutated after their hash is inventoried, no hash-self-reference or stale RUNNING receipt presented as terminal.
- Required Inventory failure is never silently converted into a successful partial inventory. Original files and first errors remain reviewable on any path.

## Constraints and non-goals

- No product source change, SDK/test-suite invocation, consumer read, Unity/Service/MCP launch, observer, package publication/install, real Full Rebuild, live capture retry, historical baseline rewrite or deferred Service anomaly repair.
- Every new file/output/temp location stays inside this workspace and task-owned directory. No new short-path or other workspace-external artifact directory. Preserve the completed T136a archive and deletion receipts.
- Protect TASK-141's accepted 389-input source digest `3fbe977bb5e67a133eb423c5b2ac9447909d8ac4448cc03c0ba37bf0357846f9` and historical TASK-140 stable frozen files. A source drift or immutable evidence mutation stops work. No git stage/reset/cleanup/commit/push. No default AIServer Memory/Wiki query.
- Coder is sole writer, parent waits without inspecting changing source; independent Verifier only after FINAL, no Coder contact or writes. User decides consolidated findings; no automatic repair after frozen acceptance/Verifier finding.

## Acceptance Criteria

- [x] New terminal copy differs only in the intended inventory responsibility; integrity/final-state stage bodies and all binding/protection semantics remain unchanged. Original scripts/evidence match provenance hashes.
- [x] Success fixture exercises actual orchestration with stdout/stderr redirection, reaches each semantic stage once and inventories all closed intended files with recomputable length/hash.
- [x] Failure fixtures at each semantic stage demonstrate later stages are not invoked and exact original failure/logs retained. Zero retry and no stage replay.
- [x] Inventory failure following successful stages produces non-PASS; combined stage+inventory failure preserves the first stage error plus a distinct inventory error. No unreadable-file skipping or silent coverage shrink.
- [x] Demonstrate the original self-log lock pattern with a harmless child fixture and show repaired ownership/timing handles actual exclusive redirected log access after writer exit. A synthetic old-path failure is expected evidence, not a new live failure.
- [x] Finalization/result/log scope is explicit, no stale hashed result or self-reference; active outer redirection is either closed before declared freeze or explicitly outside that freeze with pending ownership, never claimed complete.
- [x] Stable source/evidence manifest, genuine original copies/hashes, exact commands/fixtures/results, budget and immutable/protected comparisons ready for independent review.

## Gate Classification

- Functional hard gates: original P2 closure, first-error/first-failure semantics, meaningful real orchestration coverage, complete and coherent intended evidence, immutable inputs unchanged.
- External gates: live capture, new delivery/install/run and actual target protected-state validation remain separate and unstarted.
- Evidence limits: generated PowerShell fixtures demonstrate local administration only. TASK-140 remains STOPPED_FIRST_FAILURE with historical postrun protection UNVERIFIED; TASK-141 real performance remains unverified.
- Functional verdict: pending. Evidence status: pending.

## Verification

- PowerShell parsing plus one task-owned focused harness using generated text/JSON and harmless PowerShell child processes, no SDK or consumer. Test actual modified helpers rather than replacing the orchestration with a parallel model.
- 180-second cumulative subprocess/harness allowance across all invocations, including failed local development invocations. Record exact RunIds/commands and raw receipts. No long sleeps, timing benchmark loops or full regression.
- Routine wiring/fixture-construction corrections are allowed inside the cumulative budget; first semantic/protected-state failure, scope conflict or exhaustion stops and returns to Planner/User with original evidence. Do not reset allowance using new RunIds. Expected injected child-stage/lock/finalization failures are assertions of the harness, not permission to weaken real capture failures.
- Independent Verifier consumes the stable delta and retained fixtures/results read-only, does not rerun PowerShell operational entries or tests, and limits review to original finding and adjacent failure propagation/log coverage.

## Result

Pending. Coder appends exact file delta, provenance, raw verification and known limitations, freezes stable manifest and stops all writes. Planner then appends independent verdict without changing original results.

## Next

- Actor: Coder.
- Action: implement and verify the local administrative repair, freeze the stable snapshot for independent read-only Verifier. No delivery or live operational action.

### Coder stable result — 2026-10-21

- SOURCE/LOCAL ADMINISTRATION FUNCTIONAL PASS, generated-only evidence. No real operation attempted.
- Implemented in `.codex-artifacts/task142-terminal-capture-ordering-20261021/`: new outer entry and minimal `CaptureChain.Common.ps1`; genuine original copies/provenance, unchanged direct dependencies and Integrity/Final-State bodies; Terminal copy deletes only its two directory-inventory lines. Entry is deliberately fixture-only until separate target/run preparation.
- Own each child stdout/stderr exclusively, drain concurrent streams, wait for process/tasks and close logs before inventory. Write terminal stage-result once before hashing. Inventory covers every required recursive OutputRoot file except its explicit self-reference/finalization receipt; finalization binds inventory hash. Caller active outer logs are explicitly outside this freeze and closed/hashed by the caller before stable evidence freeze.
- First stage failure skips all later semantic stages; original stage/exit/message and logs survive even if required inventory read fails. Inventory failure produces non-PASS, no swallowed lock and no partial success.
- Initial generated invocation (`focused-*`, 2.3251347s) stopped on wrapper output-pipeline wiring: native Task GetResult values polluted helper return; raw failure, earlier helper and fixtures preserved. Allowed correction suppresses those return values. Next unique `task142-focused-b` invocation PASS all 7 cases in 10.1229700s: success, three stage failures, actual old self-log lock, required-input finalization failure and combined failure. Stages used exclusive actual redirected logs; complete sets and final lengths/hashes recomputed. No retry/replay of any case directory. Cumulative budget is conservatively recorded including setup/overhead in budget-final.json, well below 180s.
- Protected comparison: accepted TASK-141 389 inputs/digest `3fbe977bb5e67a133eb423c5b2ac9447909d8ac4448cc03c0ba37bf0357846f9` and all TASK-140 historical files unchanged. No SDK/Unity/Service/MCP/consumer read/publish/install/live capture/real Rebuild, no external output path.
- Evidence status WARNING: generated PowerShell administration only; TASK-140 historical missing final protection checks remain UNVERIFIED, TASK-141 real performance UNVERIFIED. Exact commands, original failed development result and fixture raw evidence retained. Native main-session inheritance with no override; actual model/reasoning not exposed and not inferred.
- Stable manifest and coder-stable.json freeze all task files except their explicit self-referential outer record. Coder stops writes at FINAL. Next: independent read-only Verifier, original P2 and adjacent failure/log coverage only.

### Independent read-only verdict — 2026-10-21

FUNCTIONAL PASS / EVIDENCE WARNING, zero blocker and zero new finding. Original P2 local repair and declared adjacent regressions satisfied; current review stopped. Stable manifest SHA `3ac3c7b75d0af438feebe2c3298c9dbe6c32abab7b9645aaa3242eeef42d8c2b` and complete 240-file set/length/hash match. Nine genuine provenance entries match. Terminal only removes its two inventory lines; the seven other copies are byte-identical.

Verifier confirmed actual process exit, concurrent stdout/stderr drain and exclusive log closure precede final inventory. All seven retained fixture cases and inventory/caller-log bindings independently recompute. Exact exit 17/stderr and stage skipping survive failure; original self-log lock exit 1 remains; combined failure retains initiating Integrity error separately from inventory error. No unreadable evidence is silently omitted. Terminal receipt is not rewritten after hashing; inventory/finalization self-reference and pending caller outer-log ownership are explicit.

Initial wrapper wiring failure and old helper remain intact; correction only suppresses Task GetResult output. Cumulative accounted allowance 20.2332325/180 seconds. All 389 TASK-141 inputs match accepted digest `3fbe977bb5e67a133eb423c5b2ac9447909d8ac4448cc03c0ba37bf0357846f9`; all 135 historical TASK-140 files unchanged. Verifier performed only reads/hash computations, no writes, scripts/tests/SDK/consumer/Unity/MCP or Coder contact. Native model/reasoning inheritance, actual values unexposed.

Generated-only limitation remains: the entry admits no live target/run. Future delivery needs newly prepared bindings and integration review. TASK-140 missing final protection remains UNVERIFIED and TASK-141 real performance is unverified. No historical receipt or acceptance verdict was repaired retroactively.

### Current handoff

Completed: bounded P2 local implementation and independent read-only review.
Next actor: User/Planner.
Next action: align a new delivery/observation task combining accepted TASK-141 source with this reviewed capture ordering, including target/run admission and the existing human operational gates. No publication/install/live capture/Full Rebuild has started or is automatically authorized by this result.
