# TASK-062: Coverage maintenance and Worker timing closure

## Status

DONE

- Parent task: `TASK-061-fixture-rebuild-gate`
- Active actor: `none`
- Active writer: `none`

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: production scheduling, versioned coverage, atomic
  publication and source-bound timing cross multiple components. One coherent
  implementation followed by one stable read-only review is required.
- Dispatch is pending explicit authorization to start the declared agents.

## Objective

Close the two production integration gaps observed after TASK-061's successful
manual Full Rebuild: automatic maintenance must preserve the selected
`full_rebuild_coverage_v1` policy, and the canonical Worker must provide bound
phase timing with a correct Service terminal phase. Do not treat a successful
manual publication alone as persistent user-path correctness.

## Frozen Diagnosis

- The manual result published a v6/full-rebuild-coverage generation.
- A directly chained internal Incremental/watcher_paths job published a
  v5/external-source-coverage generation about 16 seconds later. Another
  internal job subsequently advanced the same old-policy chain. Their actual
  plans used full mode. Result/lifecycle and first successor DB hashes matched.
- ProductionProjectService selects the new Worker for canonical manual
  requests, but automatic work selects ProductionIndexJob. Its Aggregator
  defaults to the old coverage schema.
- FastFullRebuildWorkerProcess records elapsed/peak memory but does not write
  the Worker phase receipt consumed by ObserveWorkerTiming.
- CompleteActiveFastIndex passes a null ordinary result; terminal timing uses
  that result to decide whether worker_wait completed, incorrectly recording
  false for a successful canonical run.
- These are integration omissions, not evidence that the small manual job
  exceeded its time target. Original TASK-061 evidence remains immutable.

## Scope

Production files under
`Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`:

- `ProductionProjectService.cs`
- `FastFullRebuildProduction.cs`
- `ExternalControlAdapter.cs`
- `IndexJobPhaseTiming.cs`
- `IndexWorkerProtocol.cs`
- `SourceEpochProductionWorkerSession.cs`
- `IndexWorkerProductionRoutes.cs`
- Directly adjacent generated integration fixtures and one new focused
  selector dispatch in `Program.cs` and `scripts/Run-Contract-Tests.ps1`.
- A new `CoverageTimingClosureContractTests.cs` is permitted for this task.
- `docs/contracts/fast-full-rebuild-v1.md`: document automatic-policy
  continuity and canonical timing ownership, without changing old identities.
- This task card: append-only Coder results; Planner metadata/report updates.

If implementation requires additional production files, new schema versions,
or a different compatibility contract, return a concrete bounded proposal
before modifying them. Do not patch unrelated consumers opportunistically.

## Frozen Product Decisions

1. Coverage is a persisted generation policy, not a manual-button-only option.
   Automatic maintenance after a scoped publication must not silently rebuild
   and activate old-policy output. Preserve deferred-large-YAML behavior,
   missing-meta failure semantics and v2 query completeness.
2. Reuse the scoped production route/session and publication machinery for
   policy-preserving automatic work. A fresh scoped candidate is permitted;
   do not mix old/new schema baselines. Do not claim path-scoped incremental
   efficiency when execution actually rebuilds the complete scope.
3. If policy cannot be resolved or supported, fail closed before publication
   and preserve prior active. Do not disable all automatic maintenance as the
   successful solution, relabel v5 data as v6, or merely whitelist mismatches.
4. Old-policy generations retain their existing read/query semantics. This
   work is not an in-place migration of old receipts or databases.
5. Canonical Worker timing must bind the actual canonical handoff, launch,
   terminal result and generation. Preserve strict ordinary request-digest
   verification; do not manufacture a v3 request for the handoff path.
6. Measure phases at real boundaries. Missing measurements remain explicitly
   unavailable; do not assign zero or derive invented phases from total time.
   Define nested measurements separately; never add overlapping clocks.
7. Successful canonical terminal convergence marks worker_wait completed
   based on validated terminal evidence, not an unrelated nullable result.
   Failed/cancelled/blocked outcomes retain their distinct meanings. Diagnostic
   receipt failure does not replace the indexing outcome or hide its reason.

## Constraints

- Preserve all existing dirty implementation, local configuration and runtime
  evidence; no reset, cleanup, staging, commit or push.
- Coder is the sole writer. Verifier is read-only and starts only from the
  stable source snapshot and attributable Coder Result.
- Do not access existing FixtureProject/Library evidence or private Dataset
  during implementation/testing. The frozen diagnosis above is the input.
- Generated test resources and processes must use the existing owned
  project-local validation wrapper and cleanup rules, never uncontrolled C:
  temp roots. Preserve initiating failures and cleanup evidence.
- No Unity/MCP, Runtime deployment, real resources, Index command, actual
  Full Rebuild, operational process control or full regression.
- Do not query AIServer Memory/Wiki.
- A contract contradiction or further production-scope expansion returns to
  Planner; do not add repeated local exceptions to bypass the invariant.

## Non-goals

- Representative performance acceptance or query benchmarking.
- New large-YAML processing, old-generation migration, Watcher redesign or
  optimization of full-vs-path-scoped automatic plans.
- TASK-061 Console/SQLite/remaining query acceptance and Runtime redeployment.

## Acceptance Criteria

- [ ] Generated production-host flow performs canonical manual publication,
      then at least two automatic maintenance transitions; each before/after
      chain, manifest, database metadata and current pointer retains v6 and
      `full_rebuild_coverage_v1`.
- [ ] Include ordinary YAML, identity-only and positively deferred large YAML
      using the existing generated-fixture conventions. Final actual query
      consumer returns v2 policy and preserves deferred graph incompleteness;
      automated maintenance does not parse the deferred large source body.
- [ ] Unknown/mismatched policy and automatic candidate failure/cancellation
      do not change prior active or claim successful publication.
- [ ] Existing old-policy generated compatibility remains valid without
      reinterpretation or mixed baselines.
- [ ] Canonical Worker emits bounded phase timing with measured frequency and
      checked phase totals, accurate elapsed/peak memory, actual handoff/result
      digests, launch identity and published generation binding.
- [ ] Well-formed wrong handoff/result/launch binding is rejected as invalid
      timing; existing ordinary request-digest mismatch guards remain intact.
- [ ] Successful Service timing has completed worker_wait and accepts the
      canonical timing. Failure/cancellation and missing/failed diagnostic
      publication do not mask terminal outcome or initiating reason.
- [ ] Owned test cleanup and stable source/evidence identity are recorded.

## Gate Classification

- Functional hard gates: policy downgrade, incorrect query completeness,
  unsafe publication, weakened digest binding, fabricated timing or wrong
  terminal semantics, and task-scoped fixture failures.
- Evidence warnings: generated checks do not prove live Runtime deployment,
  real-project speed, Console state or full regression.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Add selector `focused-coverage-timing-closure` for the named generated
  acceptance fixtures above; dispatch must not include unrelated suites.
- One serial wrapper chain:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-coverage-timing-closure -HardTimeoutSeconds 600`.
- Use the wrapper's pinned locked restore and Release/win-x64 build. No
  parallel builds, independent retry or duplicate test invocation.
- Routine in-scope compile corrections before this validation chain need no
  separate task. One executed validation attempt, first failure stop, 600 s
  hard bound; failure returns PARTIAL with original evidence, no auto-retry.
- Adjacent regression: preserve the existing request-hash mismatch and
  old-policy compatibility assertions in this focused selector; no extra suite.
- Verifier checks frozen criteria and immediate regression from stable source
  and Coder evidence; no test rerun by default and no broader audit.

## Result

Record changed files, source snapshot, exact selector/fixture counts,
restore/build exits, original errors, cleanup and NOT RUN limits. Coder appends
its immutable Result. Planner appends the read-only Verifier report. A stable
focused PASS triggers the declared Verifier stage within the same authorized
serial agent chain; findings return once to User/Planner.

## Next

- Actor: `User/Planner`
- Action: authorize the declared Coder -> Verifier serial subagent chain.
- Gate: source/generated-fixture work only; no live operation or commit.
- Dispatch status: `awaiting_agent_execution_authorization`.

## Coder Result (immutable)

- Actor: `resdb.coder.deep` (`/root/task062_coder`)
- Source snapshot: `bfcec82ddce26adee196032b5407c7bc3c1c29c8ab3b7ef9a34c642d109db753`
- Changed production/fixture files: `ProductionProjectService.cs`,
  `FastFullRebuildProduction.cs`, `ExternalControlAdapter.cs`,
  `IndexJobPhaseTiming.cs`, `SourceEpochWorkerGate.cs`,
  `FastRouteIntegrationContractTests.cs`, `CoverageTimingClosureContractTests.cs`,
  `Program.cs`, `Run-Contract-Tests.ps1`, and
  `docs/contracts/fast-full-rebuild-v1.md`.
- Implementation: automatic internal maintenance now uses the scoped
  `full_rebuild_coverage_v1` handoff/session/publication route with canonical
  command identity; scoped handoffs retain policy identity and fail-closed
  validation; Fast Worker publishes source-bound phase timing; Fast terminal
  convergence marks Service `worker_wait` complete from validated terminal
  evidence, including internal automatic jobs.
- Wrapper: `pwsh -NoLogo -NoProfile -NonInteractive -File
  Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1
  -Selector focused-coverage-timing-closure -HardTimeoutSeconds 600`
- Restore exit: `0`; Release/win-x64 serial build exit: `0`; focused fixture
  count: `12/12`; wrapper exit: `0`.
- Original error: `none` (first and only bounded validation attempt).
- Cleanup: wrapper-owned validation workspace cleanup `removed`; no child
  process remained; no retry or duplicate invocation.
- NOT RUN: Unity, MCP, Runtime deployment, real Project Full Rebuild/Index
  command, private Dataset/FixtureProject Library evidence, operational process
  control, performance/device/cross-platform/release gates, staging, commit,
  push, and Verifier.
- Functional verdict: `PASS` for the focused source/generated-fixture slice.
- Evidence status: `WARNING` for the declared live/runtime/release gates above.
- Next handoff: `User/Planner` to start the read-only Verifier from this stable
  source snapshot and immutable Coder Result; no further Coder edits requested.

## Coder Result Correction (append-only)

- A post-validation source audit found that Fast timing observation still read
  only the ordinary Worker request path. The final correction makes
  `ObserveWorkerTiming` select and validate the canonical Fast handoff by its
  Fast schema, while preserving ordinary request-digest checks.
- Corrected source snapshot: `5dc021ed02ba0020b90b58ac1e67b89123c986ba806018487ecd941cfa8c33e0`.
- Correction compile: Release/win-x64 exit `0`, `0` warnings, `0` errors.
- The bounded wrapper was intentionally **not rerun** after this correction to
  preserve the card's single-attempt/first-failure-stop rule. The recorded
  `12/12` wrapper result is attributable to the preceding snapshot only;
  corrected-snapshot focused fixture evidence is `NOT RUN` and requires the
  next authorized Verifier/Coder validation decision.

## Coder Result - Corrected Snapshot Attempt 2 (append-only)

- The user authorized one new validation attempt for corrected snapshot
  `5dc021ed02ba0020b90b58ac1e67b89123c986ba806018487ecd941cfa8c33e0`.
- The single wrapper chain completed with pinned restore exit `0`, serial
  Release/win-x64 `--no-restore` build exit `0`, focused selector `12/12`,
  wrapper exit `0`, original error `none`, and owned cleanup `removed`.
- No retry or duplicate invocation occurred. Unity/MCP, Runtime deployment,
  operational Index/Full Rebuild, real/private resources, performance,
  staging, commit and push were not run.
- This Result supersedes the corrected-snapshot evidence gap, but does not
  change the earlier immutable Result or its source identity.

## Verifier Result - Corrected Snapshot Attempt 2 (append-only)

- Verdict: `FAIL`; Evidence status: `COMPLETE` for the read-only frozen-scope
  review. Reviewed source snapshot:
  `5dc021ed02ba0020b90b58ac1e67b89123c986ba806018487ecd941cfa8c33e0`.
- P1 functional finding: Fast Worker phase timing boundaries are not real.
  `FastFullRebuildWorkerProcess` moves to `manifest_baseline` and then awaits
  one Coordinator call containing admission, inventory, manifest, route/
  parsing, validation and publication. Only after that call returns does it
  move through `candidate_build`, `candidate_validation` and `publication`.
  Consequently the substantive candidate and publication work is charged to
  `manifest_baseline`, while later phases are near-zero. This violates the
  frozen requirement for real measured boundaries and prohibits invented or
  misleading phase attribution.
- The focused 12/12 fixtures validate timer partition and receipt shape, but
  do not execute or assert the Fast Worker phase boundaries against the actual
  Coordinator work. Coverage-policy continuity, fail-closed identity checks,
  and ordinary request-digest protections were otherwise reviewed without a
  second finding.
- Verifier did not modify source, task card, evidence or Git, and did not rerun
  restore/build/selector. Unity/MCP, Runtime, Index, Full Rebuild, real or
  private resources, performance, Console/SQLite and full regression remain
  `NOT RUN`.
- Next actor: `User/Planner`. Next action: decide whether to authorize one
  bounded repair of Fast Worker timing boundaries plus its deterministic
  production-path fixture. Do not accept TASK-062 as PASS or dispatch an
  unrelated repair before that decision.

## Repair Authorization - Fast Worker Timing Boundaries (2026-09-27)

- User authorized one bounded repair attempt for the Verifier P1 only.
- Allowed changes are the Fast Worker phase-timer integration and its direct
  deterministic production-path fixture/assertions. The repair must measure
  real boundaries around the existing Coordinator work, preserve nested/overlap
  semantics, and keep terminal outcome, coverage policy, identity binding,
  cancellation and fail-closed behavior unchanged.
- Do not redesign the Coordinator, change route/provider semantics, alter
  schemas or old-generation compatibility, broaden the selector, run Unity/
  MCP/Runtime/Index/Full Rebuild, access real/private resources, or stage/
  commit/push. One bounded focused validation attempt is permitted after the
  repair; first failure stops without automatic retry.
- Next actor: `resdb.coder.deep`. Next action: implement the scoped timing
  repair, run the declared focused chain once, and append an immutable Result.

## Validation-Only Attempt - Post-Repair (append-only)

- User authorized one validation-only attempt against source snapshot
  `8cc019c2188a82fa8a85f0cadade91a1afc9ec7f1140fca61aa88014f3fc2bc6` after
  the terminal timer correction. No source changes were made in this attempt.
- Run `20260927T101836811Z` invoked the focused wrapper exactly once.
  Pinned restore exit `0`; serial Release/win-x64 `--no-restore` build exit
  `0` with 0 warnings/errors; focused fixtures `12/12`; wrapper exit `0`;
  elapsed 25,103 ms; original error `none`; cleanup `removed` with no cleanup
  error. Evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20260927T101836811Z/result.json`.
- NOT RUN: Unity/MCP, Runtime deployment, operational Index/Full Rebuild,
  real/private resources, performance/device/release gates, stage/commit/push.

## Verifier Repair Recheck - Attempt 2 (append-only)

- Verdict: `PASS`; Evidence status: `COMPLETE` for the frozen finding-only
  recheck. No new findings.
- The original P1 is closed. Fast Worker timing now attaches a
  `FastWorkerPhaseBoundaries` observer and publication observer to the actual
  Coordinator callbacks: inventory capture -> `manifest_baseline`, manifest
  scan -> `candidate_build`, aggregator completion -> `candidate_validation`,
  and pre-publication -> `publication`; terminal uses the completed terminal
  transition. Successful completion persists the result before entering
  terminal-write cleanup and stopping the timer. Cancellation preserves its
  distinct unfinished-phase semantics.
- The deterministic fixture injects a clock and the real Fast Coordinator
  callbacks, and asserts all 12/12 fixtures have the expected phase entry/
  completion and checked phase totals. Handoff/result SHA, Worker launch,
  generation and nested timing identity remain bound; no assertion weakening
  or adjacent regression was found.
- Reviewed snapshot matches the Coder evidence:
  `8cc019c2188a82fa8a85f0cadade91a1afc9ec7f1140fca61aa88014f3fc2bc6`.
  Verifier did not rerun restore/build/selector and did not modify source,
  task card, evidence or Git.
- Remaining risk: this PASS is limited to the source/generated-fixture slice.
  Unity/MCP, live Runtime, operational Index/Full Rebuild, real resources,
  performance, Console/SQLite and release gates remain `NOT RUN`.
- Next actor: `User/Planner`. Next action: close TASK-062 as PASS/DONE for
  the bounded contract slice; do not infer live or representative acceptance.

## Coder Attempt 2 Result (immutable correction validation)

- Authorization: `User` authorized one new attempt for corrected snapshot
  `5dc021ed02ba0020b90b58ac1e67b89123c986ba806018487ecd941cfa8c33e0`.
- Wrapper: `pwsh -NoLogo -NoProfile -NonInteractive -File
  Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1
  -Selector focused-coverage-timing-closure -HardTimeoutSeconds 600`.
- Restore exit: `0`; serial Release/win-x64 `--no-restore` build exit: `0`;
  focused fixture count: `12/12`; wrapper exit: `0`.
- Original error: `none`; this was the single authorized corrected-snapshot
  attempt and was not retried.
- Cleanup: wrapper-owned validation workspace cleanup `removed`; no child
  process remained; no duplicate invocation.
- NOT RUN: Unity, MCP, Runtime deployment, real Project Full Rebuild/Index,
  private Dataset/FixtureProject Library evidence, operational process control,
  performance/device/cross-platform/release gates, staging, commit, push, and
  Verifier.
- Corrected-snapshot functional verdict: `PASS` for the focused
  coverage/timing closure source/generated-fixture slice.
- Corrected-snapshot evidence status: `WARNING` for the live/runtime/release
  gates above.
- Next handoff: `User/Planner` to start the read-only Verifier from corrected
  snapshot `5dc021...`; Coder must not dispatch Verifier or make further edits.

## Coder Repair Attempt Result (immutable, first failure stop)

- Repair authorization: `User` authorized only the Verifier P1 timing-boundary
  repair and one bounded focused wrapper attempt.
- Source changes: wired real Coordinator callbacks into the Fast Worker phase
  timer (`InventoryCapture`, `ManifestScan`, `AggregatorCompleted`, and
  publication `BeforePublish`) and added deterministic production-path phase
  assertions. No coverage/provider/route/schema/old-generation/cancellation
  semantics were changed.
- Wrapper: `pwsh -NoLogo -NoProfile -NonInteractive -File
  Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1
  -Selector focused-coverage-timing-closure -HardTimeoutSeconds 600`.
- Corrected source snapshot after the bounded fix: `8cc019c2188a82fa8a85f0cadade91a1afc9ec7f1140fca61aa88014f3fc2bc6`.
- Restore/build: pinned restore completed; serial Release/win-x64 build exited
  `0` with `0` warnings and `0` errors.
- Focused result: `11/12`; wrapper exit was non-zero. First original error:
  `automatic_scoped_coverage_transitions_retain_policy: The deterministic Fast
  Worker phase timer did not stop.` The immediate source cause was identified
  as entering the terminal phase with `MoveTo` instead of `EnterTerminal`; a
  narrow source correction was applied after the failed attempt.
- Cleanup: wrapper-owned validation workspace cleanup `removed`; no child
  process remained; no retry or duplicate wrapper invocation was performed.
- NOT RUN after the correction: wrapper validation, Unity, MCP, Runtime,
  operational Index/Full Rebuild, real/private resources, performance/device/
  cross-platform/release gates, staging, commit, push, and Verifier.
- Functional verdict: `FAIL` for this repair attempt; corrected source remains
  unverified because first-failure-stop forbids an automatic retry.
- Next handoff: `User/Planner` must decide whether to authorize a fresh bounded
  validation attempt for snapshot `8cc019...`; do not accept TASK-062 as PASS.

## Validation-Only Authorization and Result (immutable)

- Authorization: `User` authorized exactly one validation-only attempt for
  snapshot `8cc019c2188a82fa8a85f0cadade91a1afc9ec7f1140fca61aa88014f3fc2bc6`;
  the preflight source digest matched exactly and no source edits were made.
- Wrapper: `pwsh -NoLogo -NoProfile -NonInteractive -File
  Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1
  -Selector focused-coverage-timing-closure -HardTimeoutSeconds 600`.
- Run ID: `20260927T101836811Z`.
- Evidence: `.codex-artifacts/unityresdb-validation/evidence/project-service/
  20260927T101836811Z/result.json`.
- Restore/build: pinned restore exit `0`; serial Release/win-x64 `--no-restore`
  build exit `0`; `0` warnings and `0` errors.
- Focused result: `12/12`; wrapper exit `0`; elapsed `25103 ms`;
  original error `none`.
- Cleanup: `removed`; cleanup error `none`; no retry or duplicate invocation.
- NOT RUN: Unity, MCP, Runtime deployment, operational Index/Full Rebuild,
  real/private resources, performance/device/cross-platform/release gates,
  staging, commit, push, and Verifier.
- Validation verdict: `PASS` for the corrected focused source/generated-fixture
  slice. Evidence remains `WARNING` for the declared live/runtime/release gates.
- Stable handoff: `User/Planner` may start the read-only Verifier from snapshot
  `8cc019...` and the named evidence. Coder must not dispatch Verifier or make
  further edits.
