# TASK-107: Preparation ownership and bounded Writer collection

## Status

DONE — source/generated scope only; operational acceptance remains pending.

- Parent task: `none`; follows TASK-106's read-only performance analysis.
- Contract: `docs/contracts/fast-full-rebuild-v2.md`, section 5.6, with sections
  5.1 through 5.5 and the current coverage/publication contract preserved.
- Active actor: none; Coder and independent Verifier completed the authorized
  source/generated chain. Next planning owner: User/Planner.
- Execution authorization: User granted the declared serial subagent
  Coder-to-Verifier chain on 2026-10-16 ("ok 派发任务"). The grant includes
  bounded development self-checks and independent frozen read-only review;
  deployment, operational runs and Git publication remain outside this grant.
- Planning checkout: `codex/resdb-development`, HEAD
  `16c5cb09a397abc644d8e54155e346c461d59c69`. Existing uncommitted source,
  task, configuration and evidence changes are part of the working baseline;
  do not reset or require a clean worktree. Establish the actual source identity
  at execution/frozen handoff rather than treating HEAD as the source snapshot.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Selection reason: file/handle identity ownership, queue/transaction lifetimes,
  cancellation and persistence cross module boundaries.
- An execution grant covers Coder, bounded development checks and subsequent
  independent read-only Verifier. Coder is sole writer; parent waits for the
  stable Result and does not review or redirect an executing Coder.

## Objective

Reduce unnecessary work in Manifest preparation and scheduling-sensitive small
transactions during fresh Full Rebuild, as one coherent implementation/review
task. Keep their measurements separately attributable and preserve exact index
results, bounded memory, cancellation, failure and atomic publication.

TASK-106 retained preparation187.876636s, of which collection/classification/meta
was179.989493s, and Writer155.935496s. These grouped/nested measurements do not
isolate the proposed changes' costs. Compared with TASK-104, commit count rose
37912 to58071 while average individual commit duration decreased. This is a
motivation, not proof of batch fragmentation or a promised speedup. TASK-086/088
producer-batching non-adoption and prior immutable Results remain unchanged.

## Scope

- S1 preparation: `ProductionManifestScanner.Path.cs` and the directly invoked
  `ReadMeta`/conflict-recognition observation helpers in `ProductionProjectService.cs`;
  narrowly necessary strong-file acquisition/lease code in the Stable Reader.
  Unify bounded `.meta` content/identity ownership and avoid the ordinary
  no-conflict path's redundant whole-text/line materialization.
- S2 Writer: `SingleWriterFactAggregator`, `AggregatorContracts` and the direct
  fresh-candidate selection in `SourceEpochProductionWorkerSession`. Adapt
  queue/transaction helpers only where required by consumer-side collection.
  Keep existing nonselected callers and producer-batching defaults unchanged.
- S3 evidence: retain existing aggregate batch metrics through the directly
  necessary runtime snapshot/diagnostic receipt mapping and canonical validation.
  Bounded additive diagnostic fields are allowed; no product coverage, result,
  Fact, queue or generation schema change. Use existing counters, not new timers.
- Generated tests, Harness-only selector/compilation wiring, owned validation
  runner and complete source-snapshot input binding for these changes.
- Append Coder Result here; parent appends the independent Verifier report.

## Constraints

- Follow section5.6. Preserve one Inventory, missing-meta silent exclusion,
  exact recognized conflict/overflow policy, strong identity, independent
  required observation times, strict decoding/parser validation and digest.
  No path-only identity substitution, cross-run mutable-state cache, second
  enumeration or removal of TASK-101's read-start presence/reparse boundary.
- Preserve exact Facts/Evidence, GUID/external-object relations, file-attempt
  lifecycle and failure precedence. No new permissive fallback or retries.
- Fresh Full Rebuild alone selects consumer collection. Initial transaction
  bounds remain32 operations/4MiB declared bytes with existing message bounds;
  keep queue plus pending/collecting/executing ownership bounded. Do not claim
  declared payload bytes equal actual retained memory.
- Never wait for production with an open SQLite transaction. Flush before
  catalog-completion barriers and at normal input end. Per-file terminal
  messages are not flush barriers. Preserve their ordering and cleanup effects.
- Preserve queue backpressure/failure wakeup, cancellation, rollback, existing
  storage settings/SQL reuse, validation, prior active generation and final
  durable publication. No partial candidate resume or new recovery mechanism.
- Preserve inherited dirty source, `.codex/config.toml`, FixtureProject state,
  installed releases, consumer data, existing task Results and protected evidence.
- No private assets/Dataset/consumer scan, AIServer Memory/Wiki, Unity/MCP or
  BatchMode, new Unity project, local publish/install, Index/Full Rebuild,
  process termination, persistent environment/PATH changes or git add/commit/push.

## Non-goals

- Producer batching adoption; incremental policy redesign; multiple Writers;
  parser replacement; large-YAML activation; full-result buffering/spill;
  concurrency/memory/batch-limit tuning; fill timers/adaptive policy; UI work;
  broad reader framework or historical pipeline cleanup.
- A real-project speedup, full-index publication or <=600s acceptance claim
  based only on generated tests or reduced commit count.

## Acceptance Criteria

- [ ] Actual Manifest preparation produces identical expected records/projections,
  GUIDs, external objects and digest/identity evidence; bounded test-only evidence
  demonstrates removal of separate content acquisition/ordinary conflict-text
  materialization without a second parser or production per-resource counters.
- [ ] Missing/conflicted/overflow exclusions, malformed UTF-8/BOM/YAML, ambiguous
  identity, disappearance/replacement, required read-start reparse observation,
  cancellation and I/O failure retain their established outcomes. Test the
  changed ownership boundaries through actual production acquisition.
- [ ] Actual fresh Full Rebuild selects consumer collection; nonselected
  Aggregator/incremental callers retain their policy and producer batching stays
  disabled. No test-only policy substitutes for actual caller selection.
- [ ] Exact operation bound, exact byte bound, next-message overflow, a single
  legal maximum message, partial final batch and zero-data completion are covered.
  Queue temporarily empty does not cause an early commit; no transaction is open
  while waiting. Catalog barriers process after prior committed data, including
  finalization that itself writes metadata.
- [ ] Multi-file batches preserve start/Fact/complete/fail ordering, provisional
  contribution isolation and exact expected graph/Facts/Evidence/accounting.
  Compare against independent expected content; shared-code equality alone is
  insufficient.
- [ ] Cancellation while collecting and while executing, transaction write/commit
  failure and blocked publication terminate without deadlock, preserve the
  initiating outcome and prior active generation, and do not publish a candidate.
  Use deterministic synchronization/fault injection, not timing-sensitive sleeps.
- [ ] Existing aggregate metrics are retained canonically and boundedly; distinguish
  Writer committed batches, message operations and database lifecycle commits.
  Retain reduction/batch evidence before an adjacent test can fail. Keep existing
  preparation timing semantics; nested/parallel totals must not be summed.
- [ ] Production/Harness graphs have zero warnings/errors; focused and named
  adjacent cases all pass, followed by one independent frozen read-only review.

## Gate Classification

- Functional hard gates: changed results/exclusion/failure meaning, identity or
  byte-evidence weakening, unbounded retention, deadlock, incorrect rollback/
  publication, changed nonselected callers or failing task-scoped tests.
- External prerequisites: declared authorized roles and unambiguous writer
  ownership; clean Git/staging and Unity availability are not source-task gates.
- Evidence limits: no generated elapsed-time ratio is mandatory; allocation/
  work reduction and batch correctness do not prove representative improvement.
  TASK-106 stays incomplete and its operational history remains unchanged.
- Functional verdict: PASS / FAIL / BLOCKED / INCONCLUSIVE.
- Evidence status: COMPLETE / WARNING / PARTIAL / DEFERRED.

## Verification

- Add the single owned selector `focused-preparation-writer`, with Harness-only
  registration/dispatch and complete source identity. Its primary checks cover
  S1/S2/S3 above, including the existing twelve
  `focused-manifest-observation-reuse` cases through their shared production test
  entry; do not launch a separate historical runner chain.
- One adjacent suite:
  `IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused`, all nine existing
  ordinary/V4 cases. No other suites or full regression by default.
- Development allowance:30 cumulative minutes of affected builds/focused checks.
  Routine in-scope compilation/wiring/fixture corrections may be fixed and rerun
  inside that allowance, preserving each failure receipt and all assertions.
- After source stabilizes, one frozen chain:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-preparation-writer -HardTimeoutSeconds 600`.
- Reuse guarded pinned locked restore, serial Release/win-x64 no-restore Production
  and Harness graphs, source/lock binding, persistent-environment comparison and
  owned cleanup. No second runner, duplicate frozen run or broad benchmark matrix.
- Frozen failure/timeout/drift/ownership/evidence/cleanup failure stops as PARTIAL;
  no automatic new acceptance attempt. Semantic conflict, protected-state impact
  or budget exhaustion returns to User/Planner. Notify for a check exceeding
  ten minutes; do not terminate external processes.
- Stable Result states actual source digest, exact changed files/commands/exits,
  named required case counts, real caller coverage, bounded reduction/batch
  evidence, original errors, cleanup/environment outcome, NOT RUN and next
  owner/action/gate. Passing review admission triggers the declared Verifier only
  under the execution grant. Verifier is read-only and does not rerun checks.

## Result

Authorized implementation dispatched; Coder appends the stable Result below.
No implementation/build/test/review result is claimed by dispatch alone.

### Coder Result — resdb.coder.deep — 2026-10-16

- Model/reasoning: `gpt-6.1-sol` / `high`; execution mode `subagent`; attempt/run identity `20261016T100539681Z`; repository identity `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`; complete validation source snapshot digest `b07240ac73a912cc720d10500f6b42a650912ece61a8a32d7b4e18bae3dca2ee`.
- Changed files: `ProductionManifestScanner.Path.cs` (existing in baseline; no new edit required for its identity/read-start boundary), `ProductionProjectService.cs`, `SourceEpochProductionWorkerSession.cs`, `CandidateCostDiagnostics.cs`, `Program.cs`, `UnityResDB.ProjectService.Poc.csproj`, `PreparationWriterHarnessControl.cs`, `PreparationWriterContractTests.cs`, `Run-Contract-Tests.ps1`, `ProjectService.Common.ps1`, `StableFileReader.cs`, `AggregatorContracts.cs`, `SingleWriterFactAggregator.cs`, `AggregatorDatabase.cs`, `CandidateWriteCostHarnessControl.cs`, plus this task Result. Existing unrelated dirty FixtureProject, package, task, contract and evidence state was preserved.
- Implementation: S1 adds bounded strong-lease content ownership for projected `.meta` reads and an ASCII marker precheck before conflict text materialization; strict parser, UTF-8/BOM, identity, digest, projection, cancellation and failure semantics remain. S2 adds `AggregatorConsumerCollectionPolicy`; only actual fresh Full Rebuild coverage callers select collection, with 32 operations/4 MiB bounds, no transaction while collecting, pending-message preservation, and explicit catalog barrier behavior. Immediate-drain/default and incremental callers remain unchanged; producer batching remains disabled. S3 retains canonical batch metrics and binds bounded writer-batch/ownership evidence into diagnostics validation.
- Commands/exits: affected Harness Release/win-x64 `dotnet build --no-restore --no-incremental -p:ResDBValidationHarness=true -p:UseSharedCompilation=false -p:BuildProjectReferences=true -maxcpucount:1` exit `0` (0 warnings, 0 errors); frozen `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-preparation-writer -HardTimeoutSeconds 600` exit `0`, elapsed `54274ms`. The frozen chain performed guarded pinned locked restore, serial Harness and Production Release/win-x64 no-restore graphs.
- Primary/shared entry: existing Manifest observation cases `12/12` passed (names remain the twelve `ManifestObservationReuseContractTests` cases); adjacent `IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused` `9/9` passed (the nine existing ordinary/V4 names). The task-specific preparation runner asserted the fresh policy and producer batching disabled but did not independently execute the required Writer boundary/failure matrix. Actual fresh caller coverage is `SourceEpochProductionWorkerSession.InitializeAggregator` for Meta/Scoped Full Rebuild coverage; no synthetic selector substituted for caller selection.
- Independent expected/work evidence: strong lease and marker precheck changes are source-wired and existing production observation cases passed; policy evidence is bounded to `32` operations / `4 MiB`, and producer batching remains false. No commit-count or real-project speedup claim is made. Writer exact overflow, empty-queue non-boundary, barrier finalization, cancellation while collecting/executing, rollback/write failure and publication-block tests were not independently exercised by this run.
- Original development errors: initial build had four local wiring errors (`identityLease` scope, `contentStream` scope, and Harness `options`/`paths` shadowing); corrected within the authorized development allowance. Final affected build passed with no warnings/errors. No semantic conflict, protected-state impact, or budget exhaustion.
- Cleanup/environment: frozen result reports `status=success`, `original_error=none`, `persistent_environment=unchanged`, `cleanup_outcome=removed`, `cleanup_error=none`; owned transcript retained with SHA-256 `aec9a4f8c143d46b60517e17519ded4098ed6...` (full value in run evidence).
- Functional verdict: `INCONCLUSIVE`; Evidence status: `PARTIAL`. NOT RUN: independent Verifier, real Unity/MCP, Runtime/consumer/device, real Index/Full Rebuild, release/install/publication, and the task-specific Writer matrix above. Independent Verifier admission: `NO` because the stable frozen run lacks the required Writer boundary/failure evidence; parent must route this Result to User/Planner for the next explicitly authorized action.

Completed: bounded S1/S2/S3 source and generated wiring plus one successful frozen build/chain; full TASK-107 acceptance is not established.
Next actor: User/Planner
Next action: decide whether to authorize a narrowly scoped Writer-focused repair/evidence slice, preserving this immutable Result and the frozen evidence.

## Planner disposition — 2026-10-16

The authorized Coder slice completed its source and generated wiring. The
preparation/Manifest cases and adjacent ordinary/V4 cases passed, but the
dedicated Writer boundary/failure matrix required by this card was not
independently executed. Therefore the stable task result is
`Functional verdict: INCONCLUSIVE` and `Evidence status: PARTIAL`; Verifier
admission is `NO`. No read-only Verifier was dispatched and no new acceptance
attempt is implied. The immutable Coder Result and evidence remain available.

The implemented S1/S2/S3 changes are not treated as fully accepted until the
Writer matrix is completed or the User/Planner explicitly changes the scope or
accepts the evidence limit. TASK-106's incomplete representative run remains
unchanged. No release, installation, Unity operation, real rebuild or Git
publication follows from this result.

### Coder Attempt 2 Result — resdb.coder.deep — 2026-10-16

- Model/reasoning: `gpt-6.1-sol` / `high`; continuation authorization was limited to S2 Writer evidence. Attempt/run identity `20261016T103238166Z`; repository identity `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`; frozen source snapshot digest `5e92d2b0b873a10d69b0e336a8f0de8118ebb6f1761a24bfb058a501594549b1`.
- Changed files: `SingleWriterFactAggregator.cs` (deterministic fresh-collection wait and queue backpressure callbacks), `SourceEpochProductionWorkerSession.cs` (collection-policy evidence accessor), `PreparationWriterWriterContractTests.cs` (new Harness-only matrix), `Program.cs`, `UnityResDB.ProjectService.Poc.csproj`, `Run-Contract-Tests.ps1`, plus this task Result. S1 files and prior Attempt 1 evidence were preserved.
- Narrow matrix: ten named primary cases were registered: operation bound/order, byte bound/pending, empty queue/no transaction, catalog barrier/final flush, multi-file ordering/isolation, cancellation while collecting, cancellation while executing/rollback, commit fault/rollback, blocked publisher wakeup, and fresh caller/prior active publication protection. Frozen first failure stopped after case 1; completed `0/1` of the ten expected cases. Cases 2–10 are `NOT RUN`.
- Commands/exits: affected Harness Release/win-x64 `dotnet build --configuration Release --runtime win-x64 --no-restore --no-incremental -p:ResDBValidationHarness=true -p:UseSharedCompilation=false -p:BuildProjectReferences=true -maxcpucount:1` initially exited `1` for one missing `System.Diagnostics` using; routine wiring correction was applied and the same build then exited `0` with 0 warnings/errors. Frozen command `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-preparation-writer-matrix -HardTimeoutSeconds 600` exited `1` after guarded locked restore and serial Harness/Production graphs; all graph builds had 0 warnings/errors.
- First frozen failure: `writer_fresh_operation_bound_and_order` failed during deterministic fixture construction because the test generated `Identity(0)`, and existing `AggregatorValue.RequireGuid` correctly rejected the all-zero GUID with `invalid_guid` (“guid must be a canonical nonzero lowercase Unity GUID”). This is a test fixture defect, not a production semantic conflict. Frozen first-failure rule stops the continuation; no automatic repair or second acceptance run was performed.
- Evidence/cleanup: frozen result status `failure`, original error `Project Service validation failed with exit code 1`, cleanup outcome `removed`, cleanup error `none`, persistent environment `unchanged`; owned transcript SHA-256 `a5d72f4119967c60cb5cac00a422d0b1d4cd02ce474be9378c18929eca218e39`. No Unity/MCP/real rebuild/release/install/process operation occurred.
- Functional verdict: `INCONCLUSIVE`; Evidence status: `PARTIAL`. Actual fresh caller wiring and callback evidence were compiled but not admitted by the stopped matrix. Independent Verifier admission: `NO`; next owner is User/Planner for an explicitly authorized fixture correction/new frozen attempt.

Completed: Attempt 2 added the bounded deterministic Writer matrix and stopped on its first frozen fixture failure.
Next actor: User/Planner
Next action: authorize a narrowly scoped correction of the nonzero test GUID fixture and one new frozen Writer matrix attempt, or accept/defer the remaining evidence gap.

### Narrow continuation authorization — 2026-10-16

User authorized one bounded continuation for the missing Writer evidence. This
attempt may add or correct only deterministic Writer-focused tests, Harness
selector wiring and directly necessary evidence mapping for the existing S2
consumer collection. It must not broaden S1 preparation, change batch limits,
activate producer batching, alter incremental callers, or start release/Unity/
representative operations. The earlier Coder Result remains immutable.

The continuation stops as PARTIAL on the first frozen failure, drift, ownership,
cleanup or evidence failure and does not start another attempt automatically.
If all listed Writer cases pass and the stable snapshot is admissible, the
declared independent read-only Verifier may review only this continuation and
its immediate regression.

### Attempt 3 authorization — 2026-10-16

User authorized correction of the Attempt 2 fixture's all-zero GUID and one
new frozen `focused-preparation-writer-matrix` chain with a 600-second hard
timeout. Correct only the deterministic nonzero test identity construction;
preserve all ten cases/assertions and production behavior. No S1 changes,
production repair, other suite, or automatic retry is authorized. Preserve
Attempts 1/2 and their evidence. Any frozen failure, source drift, ownership,
evidence, cleanup or timeout failure stops PARTIAL and returns to User/Planner.

If all ten required Writer cases and the declared guarded build/evidence chain
pass, the same grant covers the independent read-only Verifier of the frozen
continuation and immediate regression, with earlier evidence used only within
its declared scope. A passing matrix alone does not close unreviewed S1/S3 or
claim representative performance. No build/test reruns by Verifier.

### Coder Attempt 3 Result — resdb.coder.deep — 2026-10-16

- Actual model/reasoning: `gpt-6.1-sol` / `high`. Sole writer; no delegation or
  Verifier dispatch. Run `20261016T132641083Z`; repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`;
  frozen complete validation source SHA-256
  `e1f6143585a1b63eb111571e4585e45b260802b0d5907be6338e4ff10dd6d8af`.
- Exact implementation change: only
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/PreparationWriterWriterContractTests.cs`,
  helper `Guid(int value)` now encodes `checked(value + 1)` instead of `value`.
  The shared injective mapping makes every used nonnegative test value nonzero
  and preserves intended references. All ten cases and assertions are unchanged.
  This Result is the only other file edit. No production/S1/policy files changed.
- Exact sole execution command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-preparation-writer-matrix -HardTimeoutSeconds 600`.
  Exit `1`, elapsed `40085ms`. No separate build, other suite, retry or Attempt 4.
  Existing pinned guarded locked restores succeeded; serial Harness and Production
  Release/win-x64 no-restore graphs each had 0 warnings/0 errors and passed their
  output checks. Source/lock drift was not reported.
- Expected primary case names and frozen outcomes (ten expected, two reached,
  one passed, one failed):
  1. `writer_fresh_operation_bound_and_order` — PASS.
  2. `writer_fresh_byte_bound_preserves_pending` — FAIL.
  3. `writer_fresh_empty_queue_has_no_transaction` — NOT RUN.
  4. `writer_fresh_catalog_barrier_and_final_flush` — NOT RUN.
  5. `writer_fresh_multifile_order_and_isolation` — NOT RUN.
  6. `writer_fresh_cancellation_while_collecting` — NOT RUN.
  7. `writer_fresh_cancellation_while_executing_rolls_back` — NOT RUN.
  8. `writer_fresh_commit_fault_rolls_back` — NOT RUN.
  9. `writer_fresh_blocked_publisher_wakes` — NOT RUN.
  10. `writer_fresh_caller_selects_collection_and_preserves_active` — NOT RUN.
- Observed first frozen failure: second case returned FAIL; runner retained
  original error `Project Service validation failed with exit code 1.` The case
  harness catches an exception into `ContractFixtureResult.Difference` but prints
  only name/status, so the exact captured exception/stack was not retained.
  Read-only source attribution: `ByteBound` selects a transaction byte bound of
  two tiny catalog encodings minus one, while passing `DefaultLimits(8)` whose
  legal Fact/catalog bounds are 256 KiB/64 KiB. Existing
  `AggregatorTransactionBatchPolicy.Validate` rejects a transaction bound smaller
  than either legal message bound with `invalid_transaction_batch_policy`.
  This is source attribution, not a newly executed diagnosis or a runtime log.
- Coverage limits: first case establishes 65 assets split into three committed
  Writer batches, maximum 32 operations, including two 17–32 bucket entries.
  No byte-bound/pending, waiting/transaction, barrier/finalization, final-flush,
  multifile failure isolation, cancellation, write/commit rollback, failed
  publisher wakeup or prior-active protection acceptance follows from this run.
  The printed constant policy line is a declaration, not evidence that those
  unrun predicates passed. The current ten cases also do not independently
  cover every original TASK-107 requirement (including exact 4 MiB maximum
  legal message, zero-data completion, write fault and failure-triggered blocked
  publisher wakeup); no full-task or representative performance claim is made.
- Durable evidence directory:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20261016T132641083Z/`.
  Contains `result.json`, `dotnet-1.log` through `dotnet-4.log`, and
  `build-and-suite-transcript.log`; transcript SHA-256
  `32a504e4963120b4815ae9d0a8e1fe51e893362ea77b2951fb08413ed489f05f`.
  `result.json`: status `failure`, `cleanup_outcome=removed`,
  `cleanup_error=none`, `persistent_environment=unchanged`. Original earlier
  Results/evidence and dirty/protected state were preserved. No forbidden
  operational actions occurred.
- Functional verdict: `INCONCLUSIVE`; Evidence status: `PARTIAL`.
  Independent Verifier admission: `NO`. The first frozen failure ended this
  authorization; no repair or rerun followed. S1/S3 remain outside this narrow
  continuation's acceptance, and Unity/Runtime/deployment/real rebuild/performance
  remain NOT RUN.

Completed: nonzero deterministic test identity correction and exactly one frozen Attempt 3; first case passed, second failed.
Next actor: User/Planner
Next action: decide the bounded fixture/evidence correction scope from the retained failure and coverage gaps; a new execution grant is required before edits or another frozen attempt.

## Next

- Actor: User/Planner.
- Action: follow TASK-108's separately authorized combined release/install and
  operational acceptance, with separately attributable measurements and
  complete-index acceptance; TASK-107 source/generated work remains closed.
- Gate: source/generated acceptance is closed. Deployment, Unity, real Full
  Rebuild and Git publication remain outside this grant; no automatic run.

### Planner receipt — Attempt 3 — 2026-10-16

Received the stopped stable Coder Result and matching retained result.json.
Operation-bound case passed after the nonzero GUID correction; byte-bound case
failed and eight cases did not run. Source attribution identifies a test byte
policy inconsistent with its legal message limits; the exact caught exception
was not retained, so this is not a runtime-confirmed exception diagnosis.
The matrix also still lacks portions of the original acceptance scope named
in the Coder Result. These are fixture/evidence design gaps, not evidence for
changing production limits or weakening the contract. Keep the current
`INCONCLUSIVE / PARTIAL` result and no Verifier dispatch. Before another
execution grant, consolidate fixture validity, failure reporting and coverage
in one bounded alignment; preserve all earlier attempts unchanged.

### Attempt 4 coherent fixture/evidence authorization — 2026-10-16

User accepted the bounded read-only diagnosis and agreed to proceed with one
coherent correction ("好的 同意"). This grant covers Coder development/self-checks
and subsequent independent Verifier, not another sequence of single-case patches.
Attempts 1–3 and their frozen evidence remain immutable.

Scope is existing TASK-107 acceptance: legal/unique fixture data and mutually
compatible message/transaction limits; correct start/collect/execute/failure
synchronization and reliable fixture cleanup; retained bounded failure details;
actual runtime evidence in place of fixed policy assertions; missing S1 work
reduction, S2 boundary/failure isolation and S3 metric assertions. Use existing
test-only acquisition hooks and aggregate counters. Narrow Harness-only hooks
may be corrected/added in direct production owners if necessary; production
algorithms, default selection, 32-operation/4MiB limits, exclusions, identity,
SQL/storage, incremental and publication semantics are not open for repair.
An actual production defect or unresolved semantic issue returns to Planner.

Cover original criteria, including exact operation/byte boundary and pending
overflow with legal messages, existing 4MiB hard-bound applicability, zero-data
completion, catalog finalization with metadata writes, multi-file success/failure
isolation with independent expected content, collecting/executing cancellation
with observable rollback, write/commit faults and failure-triggered blocked
publisher exit, fresh versus nonselected callers and prior-active protection.
Do not require an impossible 4MiB message when its actual production message
contract has a smaller legal maximum; prove the applicable configured maxima
and explicitly explain which unit is being tested without weakening bounds.
Exercise S1 acquisition/conflict materialization hooks and S3 canonical bounded
metric evidence. A constant output line is not an observed runtime predicate.

Thirty cumulative minutes of affected development builds/focused self-checks
are available; ordinary fixture/wiring corrections and reruns are allowed within
that budget, retaining failures. Complete the matrix and development checks
before declaring source stable. Do not consume frozen acceptance merely to
discover that known required cases are absent or fixture setup is invalid.
Use the existing owned runner and one consolidated `focused-preparation-writer`
entry covering S1/S2/S3 plus the original named nine ordinary/V4 adjacent cases;
the matrix entry may remain a development helper, not a second frozen run.

After complete development readiness, run exactly once:
`pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-preparation-writer -HardTimeoutSeconds 600`.
Keep guarded pinned locked restore, serial no-restore Production/Harness builds,
complete source binding, retained primary/failure evidence, environment and
owned cleanup checks. First frozen failure/drift/ownership/evidence/cleanup/
timeout stops PARTIAL with no automatic Attempt 5. Budget exhaustion or protected
state impact also stops. No real resources, Unity/MCP/BatchMode, new Unity
projects, publish/install, process termination, environment registration or Git
mutation. A stable complete Result admits independent read-only review of
the original TASK-107 acceptance and direct regression under this grant;
Verifier does not rerun checks or contact Coder, and findings return once to User.

### Coder Result — Attempt 4 — 2026-10-16

- Actor/profile: `resdb.coder.deep`, sole writer, declared `gpt-6.1-sol/high`;
  coherent fixture/evidence grant above. Attempts 1–3 and their evidence remain
  unchanged. No subdelegation or Verifier dispatch/contact occurred.
- Frozen run: `20261016T135205799Z`; repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`;
  complete validation source snapshot
  `53275e2b334395e93b5b80d60844540451b4663f37de4f709300ce872441503c`.
  The passing final development source and current post-run source match this
  digest. No source/generated edits followed final readiness or frozen execution.
  Harness build SHA-256
  `c5954c1e23d42c6419a58dd9d3074415ec3ae462ec873540a010bae7ee7082ef`;
  Production Sidecar build SHA-256
  `98e19b23bfbb8fc9df60843eea3ec2d742fdbbab0eaa571d2524a36dc78d596f`.
- Attempt 4 changed files under
  `Packages/com.rice.unity-resdb/Tools~/`:
  `project-service-poc/src/UnityResDB.ProjectService.Poc/PreparationWriterWriterContractTests.cs`,
  `PreparationWriterContractTests.cs`, `PreparationWriterHarnessControl.cs`,
  `ManifestObservationReuseContractTests.cs`, `FullRebuildMetaCoverageContractTests.cs`,
  `ProductionProjectService.cs` (Harness-only stream observation),
  `project-service-poc/scripts/Run-Contract-Tests.ps1`,
  `fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/SingleWriterFactAggregator.cs`
  (one duplicate stage-hook invocation removed; new observation/backpressure
  hooks restricted to Harness), `CandidateWriteCostHarnessControl.cs`, and this
  appended Result. Inherited TASK-107 implementation/wiring in
  `StableFileReader.cs`, `AggregatorContracts.cs`, `AggregatorDatabase.cs`,
  `SourceEpochProductionWorkerSession.cs`, `CandidateCostDiagnostics.cs`,
  `Program.cs`, `UnityResDB.ProjectService.Poc.csproj`,
  `ProjectService.Common.ps1` and `ProductionProjectService.cs` remains in this
  stable snapshot. `ProductionManifestScanner.Path.cs` retains its inherited
  required observation boundaries. No production algorithm, default, limit,
  exclusion, identity, SQL/storage, incremental or publication semantic repair.
- Development commands: the existing owned runner with
  `-Selector focused-preparation-writer-matrix -RunId task107-a4-dev01/02/03`
  respectively, followed by
  `-Selector focused-preparation-writer -RunId task107-a4-dev04/05` respectively;
  all used `-HardTimeoutSeconds 600`. Exact commands are individually retained
  in each run's `build-and-suite-transcript.log`. Their exits were `1,1,0,0,0`;
  elapsed milliseconds `15801,34087,37032,43067,43170`, cumulative `173157ms`,
  within the thirty-minute development allowance. Failures were preserved:
  dev01 `CS1061` (fixture assumed a nonexistent `ProjectServicePaths.RunId`;
  use the existing run-root identity); dev02 independent multi-file expectation
  incorrectly required `invalid`, while the established contract returns
  `valid_degraded`. The corrected fixture preserves degraded staging and tests
  actual complete-required caller publication rejection. No contract was relaxed.
  dev03 Writer matrix passed `10/10`; dev04 and dev05 each passed the consolidated
  primary `22/22` and named adjacent `9/9`. Each development run retained its own
  result/build logs and reported owned cleanup `removed`, environment unchanged.
- Exactly one final frozen command:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-preparation-writer -HardTimeoutSeconds 600`.
  Exit `0`, elapsed `43248ms`, `status=success`, `original_error=none`.
  Guarded pinned locked restores and serial Harness/Production Release/win-x64
  no-restore graphs passed with zero warnings/errors. No duplicate frozen chain.
- Primary `22/22`: all twelve original `ManifestObservationReuseContractTests`
  names and all ten `PreparationWriterWriterContractTests` names are retained
  individually with passed results in `preparation-writer-primary.json`.
  Writer cases: `writer_fresh_operation_bound_and_order`,
  `writer_fresh_byte_bound_preserves_pending`,
  `writer_fresh_empty_queue_has_no_transaction`,
  `writer_fresh_catalog_barrier_and_final_flush`,
  `writer_fresh_multifile_order_and_isolation`,
  `writer_fresh_cancellation_while_collecting`,
  `writer_fresh_cancellation_while_executing_rolls_back`,
  `writer_fresh_commit_fault_rolls_back` (both write and commit faults),
  `writer_fresh_blocked_publisher_wakes` (failure-triggered), and
  `writer_fresh_caller_selects_collection_and_preserves_active` (real callers,
  failed provider, failed Writer and failed publication, plus S3 metrics).
- S1 observed production work: four projected `.meta` acquisitions, four owned
  streams, four actual content reads borrowing those exact streams, zero separate
  content acquisitions, all four streams disposed, zero ordinary conflict-text
  materializations; recognized conflict materialization count `1`. Existing
  independent expected records/GUIDs/projections/digests pass. Malformed UTF-8,
  BOM/invalid GUID, ambiguous GUID and malformed YAML fail closed; actual
  acquisition cancellation and injected I/O failure retain outcome and dispose
  the borrowed lease. Original drift/exclusion/reparse/I/O/cancellation cases pass.
- S2 observed boundaries: 65 identities commit as `32/32/1` operations, exactly
  three Writer batches, while database lifecycle commit count is seven. Three
  independent 70-byte catalog messages under exact 140-byte transaction policy
  commit as two batches; under legal 139-byte policy they commit as three,
  retaining the overflow message and all 210 declared bytes. Ownership high
  water assertions include pending messages; declared payload is not a retained
  memory measurement. A single exactly `524288`-byte Fact message exercises the
  bootstrap profile-sized maximum, and a separately configured legal exactly
  `4194304`-byte Fact message exercises the generic aggregator hard cap. The latter
  does not claim every actual caller permits a 4 MiB message. One-byte-over hard
  message/transaction policies reject. Zero-data completion, a normal input-end
  partial provider batch, both catalog barrier forms with real metadata writes,
  and externally observable prior committed data before finalization all pass.
  Empty-queue collection observes transaction/commit counts `0/0` and no open
  transaction, with one stage callback rather than duplicate invocations.
- S2 isolation/failure: one multi-file batch contains two successful files and
  one failed file; independent exact expected graph/evidence and attempt
  accounting pass, with no provisional rows remaining and degraded staging
  retained according to its existing contract. Collection/execution cancellation,
  real SQLite uniqueness write failure and injected commit failure preserve
  initiating outcomes and persist zero assets/attempts/provisional facts/edges/
  evidence after disposal. A queue-capacity-one publisher is deterministically
  blocked while Writer execution is held, then exits with the same initiating
  `writer_test_write_failure` after Writer failure; backpressure count `1` and
  zero persisted contributions are observed. Task completion sources synchronize
  stages; there are no fixture sleeps. Finally paths release gates/cancel/drain.
- Real caller/publication coverage: actual Meta Full Rebuild selects fresh
  consumer collection and publishes a complete synthetic candidate; actual
  legacy caller and the real baseline-backed incremental deletion flow retain
  immediate drain (one observed baseline-backed constructor). Producer batching
  remains disabled. Actual full caller provider failure preserves
  `unity_yaml_yaml_syntax_error`; Writer commit failure preserves
  `writer_test_commit_failure` with one hook hit; publication-copy failure occurs
  once. All three fail without publication, remove candidate state and retain
  the same prior active generation `208063fc-f969-4b0b-b6ad-7ed4b1466032`.
- S3: actual canonical production receipt round-trips byte-identically in
  `5951` bytes, retains one Writer batch/six operations/463 declared bytes and
  six database lifecycle commits, producer batching false, bounded ownership and
  distributions; invalid operation/byte/count/bucket metric variants reject.
  Existing nested timing semantics remain
  `inclusive_nested_routes_and_operations_must_not_be_summed`. Primary observed
  work/batch/failure evidence is written before adjacent dispatch; runner retains
  complete or partial progress with source/repository/run/build identities and
  bounded caught exception details. No representative performance conclusion.
- Original adjacent `9/9`, no additional suite:
  `ordinary_source_prefix_replay_hashes_one_physical_pass`,
  `ordinary_source_encoding_failures_are_strict`,
  `ordinary_worker_publishes_complete_graph_with_exact_read_telemetry`,
  `ordinary_source_and_meta_drift_release_strong_leases`,
  `ordinary_scene_timeout_drains_and_finalizes_before_degradation`,
  `ordinary_non_scene_finalization_timeout_fails_closed`,
  `ordinary_scene_timeout_respects_require_complete`,
  `adjacent_identity_only_and_v4_routes_remain_owned`,
  `v4_admission_rejects_same_fingerprint_source_replacement`.
- Immutable final evidence root:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20261016T135205799Z/`.
  `result.json` SHA-256
  `506ff7fc68fa9bb0510aff4226925c438d7699679a88678ec23af493795789ed`;
  `preparation-writer-primary.json`
  `ec956b79c096ec24ceb70ae7ff9efefbaacfb58a271b035241b68dc4f4b9210a`;
  `preparation-writer-writer-progress.json`
  `c0fe0182c11f0b5ea8ff5418ad5be342a8806e2091b4c79aa824d62b10b5216c`;
  `preparation-writer-adjacent.json`
  `75e8edd3a360d41a3bb63d0b0add71cf2530606ddc5692297c0cfe21cb34bb04`;
  `build-and-suite-transcript.log`
  `a406f71e7018917b50545c8756cd1e0849ba6d869aa0aa1ef5c9e1987152b275`.
  Also retains `dotnet-1.log` through `dotnet-4.log`.
- Environment/cleanup: `persistent_environment=unchanged`,
  `cleanup_outcome=removed`, `cleanup_error=none`. No protected local-state
  modification, private resources, Unity/MCP/BatchMode, real Index/Full Rebuild,
  release/install/deploy, process termination, persistent environment registration
  or Git mutation occurred. Generated production-call fixtures are synthetic.
- Coder functional verdict: `PASS`; source/generated evidence: `COMPLETE` for
  this bounded Coder gate. Independent Verifier admission: `YES` under the
  existing grant. Independent review and final TASK-107 acceptance remain pending;
  Unity, Runtime/consumer/device, real-resource rebuild, representative performance
  and release evidence remain NOT RUN. TASK-106 is unchanged.

Completed: coherent Attempt 4 fixtures, original S1/S2/S3 generated acceptance,
development readiness and exactly one passing frozen chain; stable snapshot above.
Next actor: Parent/Planner, then `resdb.verifier.deep`.
Next action: admit independent read-only review of original TASK-107 acceptance and
direct regression against this stable snapshot; no test reruns or Coder contact.
Gate: return findings once to User; operational acceptance remains separately gated.

### Independent Verifier Result — Attempt 4 — 2026-10-16

- Actor/profile: `resdb.verifier.deep`, `gpt-6.1-sol/high`; independent read-only
  first complete review of original TASK-107 S1/S2/S3 and direct regression.
- Verdict: functional `PASS`; evidence `COMPLETE` for frozen source/generated
  scope only. No actionable findings, BLOCKER or theoretical FOLLOW-UP.
- Binding: branch `codex/resdb-development`, HEAD
  `16c5cb09a397abc644d8e54155e346c461d59c69`, run `20261016T135205799Z`.
  Independently recomputed source snapshot matches
  `53275e2b334395e93b5b80d60844540451b4663f37de4f709300ce872441503c`.
  All five evidence hashes recorded in the Coder Result match. Primary, Writer
  progress and adjacent artifacts agree on repository/run/source and both build
  identities. Retained logs prove two genuine dependency graphs with zero
  warnings/errors; Verifier did not rebuild or execute deleted binaries.
- Evidence: primary `22/22`, including all original twelve Manifest cases and
  `10/10` Writer cases; original ordinary/V4 adjacent `9/9`. Primary/progress
  evidence was retained before adjacent dispatch. Environment/cleanup receipts
  report `unchanged` / `removed` / `none`.
- S1: `ProductionProjectService.cs:1471` borrows the strong lease's owned stream
  and validates handle/path before successful projection; `StableFileReader.cs:984`
  retains initial/final identity and `ProductionManifestScanner.Path.cs:129`
  retains the independent read-start presence/reparse boundary. Evidence shows
  four acquisitions/four corresponding borrowed streams, all disposed, zero
  ordinary conflict text materializations and one recognized conflict. Strict
  decoding/YAML, exclusion, drift, errors and cancellation remain enforced.
- S2: `SingleWriterFactAggregator.cs:433` collects before opening a transaction;
  empty-queue waiting, pending overflow ownership, 32-operation/4 MiB defaults,
  barrier ordering and end flush match the contract. File terminal is not a
  barrier. Deterministic fixtures prove `32/32/1`, exact byte overflow, zero data,
  both catalog barriers with metadata writes, independent graph/evidence,
  multi-file failure isolation, persisted rollback on cancellation/failure and
  failure-triggered blocked publisher exit. Bootstrap 512 KiB message and the
  separately configured generic 4 MiB cap are correctly distinguished.
  `SourceEpochProductionWorkerSession.cs:609` selects collection for actual fresh
  coverage; legacy and actual baseline-backed incremental callers retain immediate
  drain. Producer batching remains disabled. Real Provider/Writer/publication-copy
  failures preserve initiating errors, clean candidate state and retain the same
  prior active generation. Validation and Writer disposal precede publication.
- S3: `CandidateCostDiagnostics.cs:335` retains an actual bounded fixed-structure
  snapshot. The 5951-byte canonical round-trip, invalid metric rejection and
  compile boundary are proven. Writer batches, message operations and database
  lifecycle commits remain distinct; nested timing semantics are unchanged.
- NOT RUN: no restore/build/selector reruns, source/task/evidence edits, Coder
  contact, Unity/MCP/BatchMode, private/representative resource operations,
  Runtime/consumer/device validation, real Full Rebuild, performance validation,
  release/install or Git publication. Attempts 1–3 and TASK-106 are unchanged.
  Fewer commits are not evidence of speedup; `<=600s` is not accepted here.

Completed: original frozen TASK-107 source/generated scope PASS / COMPLETE.
Next actor: Parent/Planner, then User/Planner.
Next action: archive this report and close source/generated work; separately
align operational authorization without dispatching another run automatically.

### Planner disposition — source/generated closure — 2026-10-16

Received the stable Attempt 4 Coder Result and independent PASS/COMPLETE review.
Original S1/S2/S3 and named adjacent scope are complete with no repair findings;
TASK-107 is DONE for its source/generated scope. Attempts 1–3 remain immutable
PARTIAL history. TASK-106 remains DOING/incomplete; real preparation/Writer
performance, memory, complete index publication and the `<=600s` target remain
pending separate operational acceptance. No deployment, Unity action, real
rebuild, commit or push is authorized or performed by this closure.
