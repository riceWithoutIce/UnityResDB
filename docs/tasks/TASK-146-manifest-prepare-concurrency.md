# TASK-146: Bounded Manifest preparation concurrency

## Status

ATTEMPT2 INDEPENDENTLY REVIEWED / SOURCE-GENERATED COMPLETE — 2026-10-22.
Functional PASS / Evidence WARNING; 0 new findings, 0 BLOCKER. Original attempt
remains STOPPED / INCOMPLETE below. User approved the concrete design,
source development, bounded generated-input validation, and the serial
Coder -> stable snapshot -> independent read-only Verifier subagent workflow.

- Parent task: `TASK-145` (closed representative diagnostic; retain its evidence).
- Execution authorization is source/generated only. No consumer operation.

## Execution Profiles

- Execution mode: subagent; no cross-session dispatch or further delegation.
- Coder: `resdb.coder.deep`, sole writer until stable FINAL.
- Verifier: `resdb.verifier.deep`, read-only after stable Coder admission.
- Reasoning: native main-session inheritance at each dispatch, no override.
- Selection reason: bounded concurrency, temporal identity observations,
  ordered side effects, exception precedence, and diagnostic compatibility.
- Report actual model/reasoning if exposed, otherwise unavailable; do not invent it.

## Objective and hypothesis

Reduce waiting before resource parsing while retaining the complete initial
Inventory -> validated persisted Manifest barrier. TASK-145 first dispatch was
approximately 299.164s: Inventory 76.358s, preparation 221.199s including
collection/classification 212.128s, sorting/persistence 7.909s, readback 1.162s.
Source inspection confirms per-resource preparation is serial. Independent
resources may overlap required observation/read work, but representative benefit,
storage contention and diagnostic overhead remain unproven. Neither generated
timings nor partial traversal establish ZT speedup or the <=600s objective.

The approved mechanism is at most two preparation workers with an ordered,
bounded coordinator. Preserve each resource's checks; do not remove observations
or change preparation into a cross-stage parsing pipeline.

## Selection screening

| Candidate | Decision | Evidence / tradeoff |
| --- | --- | --- |
| Existing serial path, redundant-query reduction only | Retain as width-one control | TASK-141 already consolidated presence queries within one temporal boundary; further safe large reductions not established. |
| Bounded independent-resource preparation | Approved for source/generated implementation | Current iterator serializes independent records; existing runtime/Task facilities suffice. |
| Overlap global preparation with resource parsing | Defer | Changes the complete Manifest barrier and downstream failure/validation dependencies. |

Early gates pass for the selected source slice: existing .NET runtime and locked
build/distribution graphs, no new dependency/network/credentials, repository-local
owned generated data, existing ignored artifact boundary, narrow v2 integration,
guarded repeatable validation. Real distribution/performance acceptance is deferred.

## Scope

- Project Service production sources: `ProductionManifestScanner.Path.cs`,
  `ProductionProjectService.cs` only for directly necessary worker-local
  preparation/observer plumbing, `SourceEpochProductionWorkerSession.cs`, and a
  narrowly scoped preparation scheduling/result helper in the same directory.
- Diagnostic/receipt ownership: `StartupPrefixDiagnostics*.cs`,
  `ManifestPreparationCost.cs`, and directly necessary existing receipt validators
  or mappings. Preserve historical serial receipt interpretation; version or
  explicitly distinguish parallel timing meaning rather than silently relabel it.
- Harness-only focused contract tests, `Program.cs`, csproj exclusions and
  `Run-Contract-Tests.ps1` selector wiring; guarded shared validation plumbing only
  where required for this selector and snapshot binding.
- One dated clarification in `docs/contracts/fast-full-rebuild-v2.md`; this card.
  Planner owns ROADMAP updates after Coder stops.
- New evidence/fixtures/cache/temp only under
  `.codex-artifacts/task146-manifest-preparation-20261022/` using explicit task-local
  ValidationRoot. No external short-path directory or old evidence rewrite.

## Frozen design and constraints

1. Change only v2 initial Manifest preparation. Leave Inventory capture, parsing
   scheduler, single SQLite Writer, sorting/GUID uniqueness/readback, incremental
   paths, final validation and publication behavior intact. Width is at most two;
   respect existing low-concurrency limits with width-one fallback, no new public
   setting or unrelated capacity increase. Width-one exercises the same core.
2. Each worker handles a complete resource: immutable input ordinal/path,
   pre-Inventory comparison -> independent read-start observation -> existing
   Meta/source-prefix work -> post-Inventory comparison. Preserve strong identity,
   decoding/projection, current-path/reparse checks, failure classifications and
   original temporal hooks. No cross-resource/boundary/run mutable filesystem cache.
3. Bound running plus finished-but-not-accepted resources together to the selected
   width (maximum two). Refill only on ordered acceptance. No task per project
   record, whole-project results/event log, unbounded channel, or buffering raw
   source/Meta bodies in results. Preserve existing per-input size/projection
   limits and document the combined buffer/handle/result ownership bound.
4. Result carries a record or policy exclusion, bounded statistics/observations,
   completion state and captured original failure. Dispose streams/leases before
   returning it. Keep resource-local read/check hooks at their original positions;
   only observational aggregation is deferred. Coordinator alone accepts results
   in input order, updates shared counters/path sets and emits exclusion/Writer
   callbacks. No newly concurrent legacy external callback invocation.
5. Stop admission as soon as a fatal worker failure is known. Preserve input-order
   failure precedence: earlier admitted inputs may finish within the existing
   cancellation/budget; after determining the authoritative failure cancel later
   work and join all workers before return, iterator disposal or shared cleanup.
   External cancellation/budget can cancel all workers. Never replace a known
   initiating business failure with sibling cancellation, diagnostic or cleanup
   error. A failed/cancelled candidate cannot publish. Enumerator early disposal,
   consumer/sorter/callback failure must also join admitted work.
6. Recognized Meta conflict and projection overflow retain policy exclusion;
   missing-meta and all other existing branches retain their behavior. Do not
   turn an exclusion into a fatal error or an unknown error into an exclusion.
7. Diagnostics remain opt-in, aggregate and bounded. Separate preparation wall
   time, worker cumulative group/detail time, ordered-result wait and ownership
   high-water. Concurrent group sums cannot be subtracted from wall time for a
   residual. Preparation iterator-consumption timing is not automatically total
   parallel work; workers can overlap downstream sorter consumption. Distinguish
   these meanings in receipts/validators and fixture assertions. No per-file CPU,
   payload/path logging, new filesystem queries or heartbeat frequency increase.
   Failure/unaccepted work statistics must be explicitly distinguished from
   accepted record progress. Retain original partial/dropped-fault semantics.
8. Preserve all inherited dirty/untracked state, fixture/consumer configuration,
   locks, old installed artifacts and task evidence. No git stage/commit/push/reset,
   cleanup, package export/install, Unity/Service/MCP, private assets/SQL/consumer
   reads, AIServer Memory/Wiki, or external process termination.
9. Every SDK entry including probes uses the existing guarded isolated locked
   runner with process DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false, compares persistent
   User/Machine environment, and restores process variables. Build Harness and
   actual Production dependency graphs independently; do not enable Harness in
   production or weaken publication/coverage gates for fixtures.

## Acceptance Criteria

- [x] Real v2 production path overlaps two independent preparations when allowed,
  while width one and nonselected paths preserve existing behavior.
- [x] Equivalent generated input produces byte-identical canonical Manifest
  payloads/descriptors where deterministic, equal record/projection/identity
  digests, exact independent expected results and ordered exclusion/observer
  effects at widths one/two, including forced completion inversion.
- [x] Bound running plus pending results <= width, worker streams/leases/buffers
  remain bounded, no live worker/resource survives success, fatal failure,
  cancellation, consumer failure or early enumeration disposal.
- [x] Real resource-mutation hooks still reject pre/read/post identity changes;
  missing/recognized conflict/overflow retain policy semantics. Multi-failure
  inversion preserves agreed input-order business failure and stop admission.
- [x] Diagnostic off/on, timing reconciliation with concurrent worker/sorter
  overlap, partial interruption, diagnostic faults, and high-water/ordered-wait
  evidence are meaningful, bounded and correctly validated. Historical serial
  semantics remain accepted without reinterpreting frozen evidence.
- [x] Primary focused suite and one named adjacent suite pass; Harness and real
  Production builds have no errors. Results name any warnings and omitted gates.
- [x] Stable Coder Result supplies pre-edit copies/hashes, exact task-local delta,
  complete current source-input manifest, command/attempt receipts, environment
  evidence and limitations, with no unexplained non-owned source drift.

## Gate Classification

- Functional hard gates: ordered equivalent outputs/policy, identity integrity,
  bounded ownership, joined cancellation/failure, truthful timing semantics,
  task-scoped tests and both build graphs.
- Evidence warnings: generated distribution, unmeasured actual storage contention,
  production diagnostic overhead and ZT speedup; no complete Rebuild acceptance.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.

## Verification

- Add primary Harness selector `focused-manifest-preparation-concurrency` through
  the existing guarded `Run-Contract-Tests.ps1`, with explicit task-local
  ValidationRoot, unique RunId and HardTimeoutSeconds.
- One adjacent selector: `focused-manifest-observation-reuse` (retain its named
  existing adjacency); primary covers directly changed timing/diagnostic cases.
- Generated data only: at most 256 source/Meta pairs and 16 MiB total fixture
  payload per case; large-buffer boundary cases stay within those limits. Exercise
  real production implementation; no representative benchmark or timing loop.
- Development allowance <=600 seconds cumulative command execution across
  isolated builds/checks plus recorded attempt bookkeeping. Ordinary local
  compile/wiring/fixture/implementation corrections may be made within that
  allowance; preserve every failed command and do not restart its budget. Stop
  immediately on protected-state/identity drift or material design conflict.
- After source freeze: one primary acceptance allowance <=600 seconds and one
  adjacent allowance <=300 seconds, each cumulative including build/bookkeeping.
  First frozen semantic assertion, protection, identity or timeout failure stops
  that acceptance; preserve it and return to User/Planner without retry/extension.
- Stable Result marks freeze/acceptance boundaries explicitly. No tests rerun
  merely for a favorable performance verdict. Acceptance does not imply speedup.
- Verifier reads only stable source and supplied evidence; no SDK/tests, writes,
  consumer access, further delegation or contacting the running Coder. Return one
  consolidated findings set to User/Planner, with BLOCKER limited to the user's
  declared review boundary. Do not broaden repair review or add theoretical gates.

## Result

### Coder stopped Result — 2026-10-22

**Functional INCOMPLETE / Evidence PARTIAL.** Coder used native model/reasoning
inheritance without override; actual model/reasoning metadata unavailable. Coder
stopped on its own task-boundary violation and did not run acceptance or request
an independent acceptance review.

- One initial implementation edit in `ProductionManifestScanner.Path.cs` adds
  two worker tasks, input-ordered result acceptance, worker-local read/exclusion
  callbacks, failure signalling and finally-join. It is unfinished: low-limit
  width-one fallback, admission atomicity, original failure stack, diagnostics
  semantics and generated fixtures have not been completed or verified. Do not
  install or treat the partial code as accepted.
- Coder did not save the required pre-edit file or full source manifest before
  editing. `source-manifest-current-before-check.json` was created after the
  source edit and is only a current top-directory source listing, not a pre-edit
  snapshot. `preexisting-status.txt` is likewise after-edit status. No fabricated
  pre-edit reconstruction or HEAD-relative task-delta claim is supplied.
- Coder invoked an unguarded `dotnet build --no-restore` with Harness enabled,
  process `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` and task-local DOTNET_CLI_HOME,
  but without isolated output overrides or persistent environment comparison.
  The SDK reported success (0 warnings/errors; 28.92 seconds SDK elapsed) and
  outputs under the existing `FixtureProject/Library/ResDB/poc/` stable-reader,
  YAML-provider, FactAggregator and ProjectService artifact roots. This is an
  out-of-bound build, not valid TASK-146 verification. Production graph and tests
  were not run. Raw tool output additionally reported first-run development
  certificate installation; actual certificate/environment delta is unverified
  because no before baseline exists.
- No retry, frozen acceptance, adjacent suite, install, Unity/Service/MCP,
  consumer read, process termination, cleanup or rollback was performed. Further
  production edits and tests stopped as soon as the violation was recognized.
- Stable stopped evidence is under
  `.codex-artifacts/task146-manifest-preparation-20261022/`: current source copy,
  complete current `source-inputs-after-stop.json` (390 inputs), and
  `coder-stopped-result.json`. Source aggregate SHA is
  `ca581ccb700426dcf182dc81016eca553ae570a405ba105780a1fad5f4db2a10`;
  stopped receipt SHA is
  `642db4b42f8d0c0b3d197e711a6aea92b5ddcf0533583d1719a5b8a413dd209c`.
  Modified source SHA is
  `b9f8d11eaa4bf8a622a01b83cd32ef161e4ba9aec3f558caea4aa637bc324894`.

Coder stops all writes after this FINAL. Remaining work and operational effects
require User/Planner disposition; do not infer an acceptance PASS from the build.

## Next

- Actor: User / Planner.
- Action: decide disposition of the stopped attempt and unfinished source before
  any fresh correction/validation attempt. Stable review admission is not met.
  Installation, human Unity validation and representative performance remain
  outside this source/generated task authorization.

### Read-only recovery review — 2026-10-22

User separately authorized read-only review after the stopped attempt. Parent
and independent read-only recovery Verifier performed no writes, SDK/tests,
consumer access or cleanup. This was impact/baseline review, not acceptance of
the unfinished implementation. Native inheritance; actual role metadata unavailable.

- TASK-145 source-before/after lists match: 390 inputs, aggregate SHA
  `4e3c48a44e9e26a1d3e07656268c295eb58c14ceee81f9dbfb194c56ed39d386`.
  Current 390/390 inputs match the TASK-146 stopped list. Exactly one file differs
  from TASK-145: `ProductionManifestScanner.Path.cs`; other 389 inputs match.
- In-memory reconstruction from TASK-144 pre-edit copy plus ten patch hunks,
  UTF-8 BOM/CRLF, yields accepted file SHA
  `178eca868be30118449a2fc62454c3db7214bc4ce47becd95357d7f8537ebd4b`.
  Historical pre-edit/patch hashes match their frozen manifest. This permits an
  exact scoped recovery, but does not repair the missing contemporaneous snapshot.
- Four reported FixtureProject artifact roots have 107 timestamp-correlated
  files around the reported build; without pre-build inventories this is not a
  complete attributable delta. No generated cache was deleted or restored.
- Current raw User/Machine environment digest matches historical TASK-145 digest
  `5b936802cf2f3da91a87e8941dc76c62415bfbe4251003abf23891b8da97d56b`.
  No new current-user development certificate matching the build time was found.
  Neither observation fabricates a TASK-146 before/after environment/certificate
  comparison or proves transient changes absent.
- Workspace published TASK-145 Package143 and Runtime244 files match their
  manifests, release and runtime manifest hashes match. Installed consumer was
  not accessed. Original failure remains permanent; build exit0 is not acceptance.

### Authorized Attempt2 recovery and continuation — 2026-10-22

After the precise recommendation to preserve stopped evidence, restore only the
one source file, and restart with a genuine baseline and guarded isolated runner,
User answered "好的 我们继续". This authorizes that recovery plus the original
source/generated slice and subsequent independent stable read-only review; it
does not authorize cleanup of the touched caches, environment/certificate writes,
delivery/install, Unity/Service/MCP, or a representative run.

- Use new owned `.codex-artifacts/task146-manifest-preparation-20261022/attempt2/`.
  Preserve all original stopped evidence byte-for-byte, including stopped source
  copy, receipt SHA `642db4b42f8d0c0b3d197e711a6aea92b5ddcf0533583d1719a5b8a413dd209c`,
  and all TASK-144/145 evidence. No reset or cleanup.
- Before any recovery write verify current edited file SHA
  `b9f8d11eaa4bf8a622a01b83cd32ef161e4ba9aec3f558caea4aa637bc324894`,
  preserve a new exact snapshot and complete input manifest. Reconstruct accepted
  bytes in memory and verify expected SHA before writing only that source file.
  Verify recovered file, all390 inputs and accepted aggregate digest afterwards.
  Stop on unexplained drift. Record this as historical reconstruction, never a
  contemporaneous snapshot from the original attempt.
- Before development edits save actual recovered pre-edit copies and complete
  manifest. Before any SDK invocation prepare and inspect a task-local wrapper
  that calls only guarded `Run-Contract-Tests.ps1` with explicit task-local
  ValidationRoot/RunId/budget. No direct `dotnet`, SDK version probe, or ad-hoc
  build. Existing runner already supplies separate Harness/Production graph
  outputs, cert-generation suppression, telemetry suppression and process-only
  toolchain/cache/temp settings. Reuse these; do not bypass the guard for speed.
- Capture current protected generated roots' file inventory/hash and persistent
  environment as new before-state; recheck after authorized validation. This
  verifies no further writes to those existing roots, not retroactive integrity.
- Original command and historical stop retain original budget/error. Attempt2
  gets the original declared development <=600s cumulative command/bookkeeping,
  then one frozen primary <=600s and one adjacent <=300s allowance. Preserve every
  development failure; ordinary local compile/fixture/implementation corrections
  within allowance are permitted. First frozen semantic/protection/identity/
  timeout failure stops without retry or extension. Do not declare a development
  run frozen retroactively.
- Original frozen scope, architecture, failure ordering, diagnostics semantics,
  named suites and generated bounds otherwise remain unchanged. Coder is sole
  writer through stable FINAL; no new agent or instruction from review while it
  runs. Stable accepted evidence is prerequisite for independent Verifier.

Current next actor: Attempt2 Coder; recovery, implementation and bounded generated
checks, then stop and provide stable result. All operational gates remain deferred.


### Attempt2 stable Coder Result — 2026-10-22

**Functional PASS / Evidence WARNING** for the source/generated scope only.
Coder is sole writer, native inherited model/reasoning; actual metadata unavailable.
The original stopped attempt above and its invalid build remain permanently recorded.

- Recovery verified the stopped receipt/source hashes, preserved exact stopped
  bytes, reconstructed only the accepted scanner, and matched all390 TASK-145
  inputs (aggregate `4e3c48a44e9e26a1d3e07656268c295eb58c14ceee81f9dbfb194c56ed39d386`).
  Actual recovered pre-edit copies and manifest were saved before Attempt2 edits.
  This is explicit historical recovery, not an original contemporaneous snapshot.
- Implemented the approved v2 preparation scheduler, width2 or low-profile
  width1, shared ordered acceptance and legacy callback replay, bounded results,
  original error stacks/precedence and cancel/dispose/consumer-failure joins.
  Frozen Inventory, per-resource temporal checks, canonical persistence/readback,
  parsing and single Writer/publication remain at their original barriers.
- Added opt-in fixed concurrency counters and worker cumulative timing semantics;
  concurrent group sums have null wall residual. Existing ManifestPreparation
  v1 stays iterator-consumption/sort-complement/readback; parallel metadata states
  worker/sorter overlap explicitly. Historical serial interpretation is retained.
- Frozen393 source inputs before acceptance, SHA
  `d1c5eeaff0de684246fdd3f9eba6b224f7126bb9418a518bf8f1babd975eb189`.
  There are11 owned source/script changes (8 existing and3 new),382 unchanged
  old inputs, and no non-owned source drift. Task-local delta uses recovered
  pre-edit files, never HEAD. Contract/card copies are separately included.
- Unique frozen primary `r146primary1`:18/18 PASS; named adjacent
  `r146adjacent1` focused-manifest-observation-reuse:16/16 plus its retained9/9
  adjacent fixtures PASS. Harness and
  actual Production dependency graphs (including Sidecar) build independently
  with0 warnings/errors. No frozen retry or extension occurred.
- Development failures remain preserved: `r146dev1` ordinary C# shadowing
  compile error, corrected before freeze; `r146dev3`18/18 semantic checks but
  overall FAIL because a task-owned read-start fixture left its created symlink.
  The cleanup guard correctly refused cleanup and preserved that run. This was
  a development fixture correction, not protected old-state drift; the new
  fixture unlinks only its newly created link in finally. No guard was weakened
  and no stopped workspace was cleaned. `r146dev2`13/13 and `r146dev4`18/18 pass.
  Initial inline Python parse error before execution is also in setup evidence.
- Every SDK call went through the task-local wrapper and existing guarded runner
  with explicit owned ValidationRoot, unique RunId, locked isolated graph outputs,
  process-only toolchain settings and certificate/telemetry suppression. All six
  checks preserve before/after source, raw persistent environment, process restore,
  and all638 existing generated files (including no additions/removals). This
  proves no further writes to the four old roots, not retroactive original-build
  integrity. Original stopped evidence is retained unchanged.
- Budgets, exact receipts, logs, pre-edit/current source manifests, patch and
  stable evidence hashes are under the task's `attempt2/`; budget-accounting.json
  includes conservative non-SDK bookkeeping, all within600s/600s/300s allowances.
- Generated fixtures exercise real code with at most3 pairs/case, including two
  4MiB Meta buffers (<16MiB payload/case), independent canonical expected results,
  external-object projection, forced worker completion inversion, profile limits,
  earliest business failure and external cancellation, resource/stream disposal,
  pre/read-start/post mutation, conflict/overflow, diagnostic faults, partial
  progress and forced worker/sorter timing overlap. They are functional evidence.

No ZT/consumer read, Unity/Service/MCP, delivery/install, commit, cleanup of old
caches or representative Full Rebuild was performed. Storage contention,
production diagnostic overhead, representative improvement and <=600s Rebuild
acceptance remain unmeasured/deferred. The retained failed dev3 task-local
workspace is evidence, not an authorized cleanup candidate.

Coder stops all writes after stable FINAL. Next actor: parent Planner admits the
independent read-only Verifier on this frozen source and stable evidence; Verifier
does not rerun SDK/tests, access the consumer, repair source or broaden the task.

### Independent Attempt2 Verifier verdict — 2026-10-22

**Functional PASS / Evidence WARNING; 0 new findings (0 BLOCKER).** Independent
Verifier read only the stable snapshot and supplied evidence after Coder FINAL.
No SDK/tests, Unity/Service/consumer operation, file write or further delegation.
Model/reasoning used native inheritance without override; actual metadata unavailable.

- Verified393/393 frozen source inputs and484/484 evidence files; independently
  recomputed source SHA
  `d1c5eeaff0de684246fdd3f9eba6b224f7126bb9418a518bf8f1babd975eb189`.
  Coder Result SHA
  `d7481619b7daf258f1e97a8521749c5ef53a5e1ce9d93c240bfc2dd33fed6b48`;
  stable evidence manifest SHA
  `a0a61b03a37a96f49421208ebccf6b58a9862eece387ba8f628eff5c928e3a00`.
- Recovered390/390 pre-edit inputs match TASK-145 aggregate `4e3c48...` and exact
  saved copies. Recovery affected only the scanner. Subsequent8 modifications,
  3 additions and two documentation changes match their before/after identities;
  no out-of-scope drift found.
- Scheduling satisfies maximum width2, low-limit width1 fallback, input-ordered
  acceptance, failure admission stop and cancellation/Dispose joins. Identity
  boundaries, stream ownership, initiating-error precedence and overlapping
  timing meanings have targeted source/generated coverage.
- Frozen primary18/18 and named adjacent16/16 plus retained9/9 pass. Raw primary
  transcripts show actual Harness/Production graphs including Sidecar, both
  zero warnings/errors with outputs isolated per Attempt2 RunId. Freeze predates
  primary; exactly one formal primary and one formal adjacent invocation.
- Accounted development409.977/600s, primary96.954/600s, adjacent89.470/300s.
  Six raw persistent environment snapshot pairs match. Current exact file set,
  lengths and hashes of638 historical generated files match the new before-state.
- Original attempt remains stopped and invalid as acceptance evidence; historical
  reconstruction does not retroactively supply its missing pre-edit snapshot.
  dev1 compiler failure and dev3 cleanup refusal evidence remain preserved; the
  later fixture correction did not weaken the cleanup guard. The retained failed
  task-owned symlink/workspace is not an authorized cleanup candidate.

Source/generated work is complete. No representative speedup is established;
generated overhead observations remain non-gating and confounded. Delivery/install,
human Unity compile/readiness, one separately authorized real ZT run, complete
publication and <=600s performance acceptance remain open.

Next actor: User / Planner. If operational validation is selected, prepare an
exact source-bound delivery and bounded-run plan before any installation or
Unity/Full Rebuild operation. Both task roles have stopped; no automatic rerun.
