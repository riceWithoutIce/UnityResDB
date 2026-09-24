# TASK-048: Full Rebuild bottleneck remediation

## Status

PARTIAL

- Parent task: `TASK-043`
- Final actor: `Planner` / `User`
- Final writer: `planner`
- Final actor: `resdb.verifier.deep`
- Final writer: `planner`
- Reviewed attempt: `Attempt 2`

## Execution Profiles

- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this task changes the production-shaped Full Rebuild
  candidate path and must preserve memory, timing, publication, and failure
  semantics across modules.

## Objective

Resolve the repeatable candidate-build memory ceiling and the resulting
Full Rebuild time overrun shown by the first representative run. The repair
must keep all correctness, source-immutability, route, cancellation,
failure-atomicity, generation-publication, and cleanup guarantees intact.

The user-facing target remains `<=600s` from accepted Full Rebuild command
through publication, active-pointer stabilization, and cleanup. A faster
result is not accepted if it weakens correctness or fail-closed behavior.

## Frozen baseline

The immutable `TASK-043` terminal evidence is the only baseline for this task:

- one Worker processed `87,235 / 135,905` records before failing;
- peak Worker working set was `2,166,112,256` bytes, exceeding the active
  2 GiB ceiling by `18,628,608` bytes;
- Worker elapsed time was `2,999,597 ms` (about 50 minutes);
- production job elapsed time was about 52 minutes, with `worker_wait`
  dominating the Service timing and manifest construction taking about
  120 seconds;
- no generation was published, and cleanup converged;
- the failure reproduced the same processed-record boundary and memory
  ceiling as the preceding run.

This baseline is diagnostic evidence, not authorization to run another
representative Full Rebuild.

## Scope

- Trace the candidate-build memory and elapsed-time path using the existing
  source-bound timing and measurement receipts.
- Identify retained data, duplicated reads, oversized batches, transaction
  cadence, or route-specific work that explains the stable working-set limit.
- Apply the smallest production-path change that removes the repeatable memory
  failure and materially reduces the dominant elapsed-time stages.
- Preserve the existing source-read matrix: identity-only and opaque routes
  remain body-free, ordinary YAML remains single-stream, and the large-YAML
  route remains explicitly isolated unless this task produces evidence that a
  bounded change is required.
- Add focused deterministic coverage for the changed ownership, batching,
  retention, cancellation, and failure paths.
- Keep the active progress projection gap (`reconciling / 0 / 0` while the
  durable Worker advances) as a secondary acceptance item. It must be fixed
  only if the same change naturally covers it; otherwise record it as a
  follow-up without delaying the primary memory/timing decision.

## Constraints

- Do not remove or weaken correctness checks, source-stability checks,
  identity/digest binding, route admission, cancellation, fail-closed
  outcomes, SQLite integrity checks, atomic publication, rollback, or cleanup.
- Do not solve the issue by silently raising the 2 GiB working-set ceiling,
  disabling admission, suppressing records, reducing coverage, or publishing
  partial Facts.
- Do not introduce unbounded parallelism, independently configurable Worker or
  Parser counts, or a second SQLite writer. Any concurrency change must be
  bounded by the existing capacity contract and supported by focused evidence.
- Do not change the Full Rebuild target from `600s`; projections above the
  target return to focused optimization rather than authorizing a real run.
- Do not start Unity, Unity MCP, Runtime, Project Service, Worker, Index, or a
  representative Full Rebuild during the Coder/Verifier focused slice.
- Do not read private Dataset content or enumerate an external project.
- Do not modify task history from `TASK-043`; append immutable results only.
- Do not query AIServer Memory or Wiki.
- Do not stage, commit, or push. Preserve existing local-only Fixture, MCP,
  package, settings, bootstrap, generated evidence, and unrelated dirty state.

## Non-goals

- No HTTP transport or Unity MCP architecture change.
- No redesign of the large-YAML v4 algorithm unless a narrowly evidenced
  memory defect cannot be addressed at the common candidate boundary.
- No new user-facing concurrency settings.
- No full regression, Unity validation, Runtime deployment, or second real
  project run in this task.

## Acceptance Criteria

- [ ] The Coder identifies the retained data and dominant timing stages using
      existing source-bound receipts or bounded synthetic instrumentation;
      guessed totals are not accepted.
- [ ] The focused implementation no longer reproduces the candidate-build
      memory failure under the frozen synthetic workload and remains below the
      active memory admission ceiling with headroom.
- [ ] Focused coverage proves that batching/retention changes preserve record
      coverage, route identity, cancellation, rollback, and cleanup semantics.
- [ ] The focused timing evidence shows a credible path toward `<=600s`; a
      result still above `600s` is recorded as `PARTIAL`/`FAIL` with the next
      measured bottleneck, not represented as a pass.
- [ ] No source-read policy, publication contract, or failure-atomicity rule is
      weakened.
- [ ] The UI progress projection gap is either corrected with adjacent tests
      or explicitly recorded as a non-blocking follow-up.
- [ ] The Coder and Verifier provide immutable results with exact changed files,
      source snapshot, focused commands, timing/memory observations,
      original errors, NOT RUN scope, and `next_handoff`.

## Verification

- First inspect the existing `TASK-043` evidence and current measurement
  contracts; do not rerun the representative project as part of diagnosis.
- Run the package-owned locked restore only if the changed implementation
  requires it, then one serial Release `win-x64 --no-restore` build.
- Run only the new focused bottleneck suite plus directly affected focused
  regressions. Stop on the first build, test, ownership, evidence, cleanup, or
  timeout failure; do not retry in the same attempt.
- Record peak working set, candidate retention, batch counts, phase timings,
  and coverage from source-bound evidence. Overlapping operation durations
  must not be added to wall-time phases.
- A subsequent representative Full Rebuild, if still needed, requires a new
  User authorization after this task's focused PASS. It is never automatic.

## Result

Coder and Verifier append immutable results here. Existing `TASK-043` evidence
and all earlier results remain unchanged.

### Coder Result - Attempt 1 - 2026-09-19

- Verdict: `PARTIAL` (stopped at the first locked-restore failure).
- Run id: `task048-coder-20260919T174007`.
- Branch: `codex/resdb-development`.
- HEAD: `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- Source snapshot SHA-256: `87531c905ca931622fef4767fbd9afadce1cfdb83f534261370f15ccfc2b3096`.
- Evidence: `.codex-artifacts/unityresdb-validation/evidence/project-service/task048-coder-20260919T174007/result.json`.
- Intended changed files for this attempt:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastRouteIntegrationContractTests.cs`
  Both files already contained unrelated working-tree changes before this attempt; no unrelated changes were reverted.
- Focused implementation: manifest records are now streamed from the validated on-disk snapshot during route execution; the full `ManifestRecord[]` materialization was removed; watcher reconciliation retains one compact route table instead of separate full-record and owner dictionaries; indexed-record accounting remains explicit; the existing mixed-route fixture asserts route-table and indexed-record coverage.
- Command: `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-fast-route-integration -HardTimeoutSeconds 600 -RunId task048-coder-20260919T174007`.
- Locked restore: `FAIL`, exit `1`.
- Original error: `NU1004` for `UnityResDB.UnityYamlProvider.Harness.csproj`: the project runtime identifier is `win-x64` while the lock file has no runtime identifier; locked restore cannot proceed without updating the lock graph or disabling locked mode.
- Build: `NOT RUN` (restore failed).
- Focused selector: `NOT RUN` (restore failed).
- Representative Full Rebuild, Unity, Unity MCP, Runtime, Project Service, Worker, Index, private/real resources, performance rerun, and full regression: `NOT RUN`.
- Evidence/cleanup: runner result status `failure`; `cleanup_outcome=removed`; `cleanup_error=none`; no owned validation run retained; no source, lock, staging, commit, or push action was performed by this attempt.
- Remaining risk: the memory/timing implementation and focused behavior remain unverified until the lock/runtime prerequisite is resolved. No performance or memory improvement is claimed.
- `next_handoff`: owner=`Planner/User`; action=`decide whether to authorize a separate bounded provider-lock/runtime-identifier prerequisite or another TASK-048 attempt after that prerequisite`; gate=`do not run real Full Rebuild`; dispatch_status=`awaiting_decision`.

## Next

- Actor: `Planner` / `User`
- Action: decide whether to authorize a separate bounded runtime/measurement
  attempt for peak memory, retention, batch cadence, phase timing, and the
  end-to-end `<=600s` target.
- Gate: focused implementation and correctness scope are accepted, but no
  representative Full Rebuild is automatic; performance evidence remains
  required before claiming the target.
- Dispatch status: `ready_for_user_performance_decision`

### Coder Result - Attempt 2 - 2026-09-21 - PARTIAL / READY FOR VERIFICATION

- Verdict: `PARTIAL`. The focused validation chain passed; the candidate-build
  memory and phase-timing acceptance remains unmeasured by this bounded selector.
- Attempt: `2`.
- Run id: `task048-coder-20260921T20260921T052333854Z`.
- Branch: `codex/resdb-development`.
- HEAD: `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- Source snapshot SHA-256 before and after the chain:
  `ab6ba9d10f6261e3dfb2b4148343f608be0c6e0022f25acf04f5459ac082abee`.
- Exact changed files attributable to TASK-048 (preserved from Attempt 1):
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastRouteIntegrationContractTests.cs`
  Existing unrelated working-tree changes were preserved; no other
  product/source file was edited by this attempt. This append-only task-card
  Result is the sole task-history write.
- Implementation retained: manifest records are streamed from the validated
  on-disk snapshot; watcher reconciliation keeps one compact `CurrentRoute`
  table; indexed-record accounting remains explicit. The mixed-route fixture
  asserts `CurrentRouteCount == 3` and `IndexedRecordCount == 3`.
- Preflight: TASK-049/050 accepted lock set was present. Source digest and all
  nine protected lock digests matched before and after execution.
- Exact command:
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-fast-route-integration -HardTimeoutSeconds 600 -RunId task048-coder-20260921T20260921T052333854Z`
- Locked restore: `PASS`, exit `0`, one package-owned locked restore.
- Serial Release build: `PASS`, exit `0`, `win-x64 --no-restore`, 0 warnings,
  0 errors, console-reported build elapsed `54.30s`.
- Focused selector: `PASS`, exit `0`, `focused-fast-route-integration` `4/4`.
  Coverage includes mixed identity-only/ordinary-YAML/large-YAML-v4 routes,
  one Writer, record/route coverage, cancellation/failure-atomicity, and
  candidate cleanup/publication boundaries.
- Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task048-coder-20260921T20260921T052333854Z/result.json`.
  Evidence SHA-256: `a80ac4298a0221278e3193e5f131fbd6cdd1beeff32f8b7bbec4425fdb334b83`.
  It records `status=success`, `original_error=none`,
  `elapsed_milliseconds=103983`, retained tail `Focused Fast route integration
  fixtures: 4/4`, `cleanup_outcome=removed`, and `cleanup_error=none`.
- Memory/retention/batch/timing evidence: source-bound retention and coverage
  are proven by the `3` current routes and `3` indexed records; fixture batch
  limits are `64` facts/`256 KiB` and `16` target entries/`64 KiB`. Actual
  candidate peak working set, retention bytes, batch counts, and non-overlapping
  phase timing receipts were `NOT OBSERVED` by this selector/evidence schema;
  no memory or `<=600s` performance improvement is claimed.
- Original errors: `none` in Attempt 2. Attempt 1's immutable `NU1004` remains
  historical and was resolved by the accepted TASK-049/050 prerequisite.
- Evidence/cleanup: runner-owned evidence was published; exact owned run was
  removed; no reparse residue was observed. `git diff --check` passed. No
  staging, commit, push, source rollback, lock edit, or unrelated cleanup was
  performed.
- `NOT RUN`: representative Full Rebuild, Unity, Unity MCP, Runtime,
  Project Service host, Worker, Index, private/real resources, performance
  rerun, full regression, additional selector, and any retry.
- Remaining risk: peak working-set headroom, candidate retention bytes, actual
  batch/transaction cadence, and complete phase timing remain unverified; the
  active progress projection gap remains a follow-up. A real Full Rebuild is
  still unauthorized.
- `next_handoff`: owner=`Verifier`; action=`perform one read-only frozen-scope
  review of the Attempt 2 source snapshot, command/evidence binding, focused
  4/4 assertions, lock equality, and cleanup`; gate=`focused chain passed, but
  memory/timing acceptance remains PARTIAL`; dispatch_status=`ready_for_verifier`.

### Verifier Result - Attempt 2 - 2026-09-21 (frozen-scope read-only review)

- `verifier`: `resdb.verifier.deep`.
- `verdict`: `PASS_WITH_FOLLOW_UP` for the frozen focused scope. No blocker or
  coder defect was found in the approved Attempt 2 slice. The parent task is
  not a complete memory/performance pass because the required runtime
  measurements remain open.
- `reviewed_head`: `e745fff0cbb554e3f35775d7982af5ad60662c15`.
- `reviewed_task_card_sha256_before_append`:
  `feb762adbe4e876e5174381ec18b876ad9d1789596163e0cd32e58a21cb8e1c2`.
- `reviewed_source_snapshot_sha256`:
  `ab6ba9d10f6261e3dfb2b4148343f608be0c6e0022f25acf04f5459ac082abee`.
  The repository's `Get-ProjectServiceValidationSourceDigest` function
  recomputed this exact value from the accepted source set.
- `baseline`: the immutable TASK-043 terminal evidence was read and retained
  as diagnostic baseline only: `87,235 / 135,905` processed before the
  `2,166,112,256`-byte peak working-set failure, about 52 minutes total, no
  publication, and converged cleanup. No representative run was authorized or
  started by this review.
- `source_review`: `PASS`. `SourceEpochProductionWorkerSession` publishes the
  validated manifest to its bounded on-disk snapshot and consumes it through
  `ReconcileManifestStore.ReadRecords`; no full `ManifestRecord[]` is retained
  for candidate construction. Watcher ownership uses one compact
  `CurrentRoute(ResourceClass, Owner)` entry per logical path. Initial indexed
  records increment `indexedRecordCount`, and deletion/replacement paths remove
  or add exactly one count as appropriate.
- `focused_validation`: `PASS`. The accepted Attempt 2 command was
  `Run-Contract-Tests.ps1 -Selector focused-fast-route-integration
  -HardTimeoutSeconds 600 -RunId task048-coder-20260921T20260921T052333854Z`.
  Canonical evidence is
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task048-coder-20260921T20260921T052333854Z/result.json`
  with SHA-256
  `a80ac4298a0221278e3193e5f131fbd6cdd1beeff32f8b7bbec4425fdb334b83`.
  Its schema, repository identity, run id, source digest, `status=success`,
  `original_error=none`, `elapsed_milliseconds=103983`, retained tail
  `Focused Fast route integration fixtures: 4/4`, and cleanup fields are
  internally consistent. The reviewed fixture source directly asserts mixed
  identity-only/ordinary-YAML/large-YAML-v4 routing, record and route counts,
  one Writer, cancellation/failure atomicity, candidate cleanup, and
  publication boundaries.
- `restore_build`: `PASS` by the accepted Coder evidence and TASK-049 locked
  verification. One package-owned locked restore passed; the serial Release
  `win-x64 --no-restore` build passed with zero warnings/errors and reported
  `54.30s`. This Verifier did not rerun either operation. All nine protected
  lock digests recomputed equal the accepted TASK-049/TASK-050 lock set.
- `cleanup_and_ownership`: `PASS`. The canonical runner evidence records
  `cleanup_outcome=removed` and `cleanup_error=none`; the exact owned run was
  absent after completion with no reparse residue reported. The Coder's
  `git diff --check` passed. No staging, commit, push, rollback, lock edit, or
  unrelated cleanup was performed.
- `changed_file_attribution`: `PASS` for the declared boundary. The only
  TASK-048 product files are
  `SourceEpochProductionWorkerSession.cs` and
  `FastRouteIntegrationContractTests.cs`; both were pre-existing TASK-048
  Attempt 1 working-tree changes preserved into Attempt 2. Unrelated dirty
  state was preserved and no other product/source file was attributed to this
  attempt.
- `performance_verdict`: `NOT_RUN`. Candidate peak working set, candidate
  retention bytes, actual batch/transaction counts, and non-overlapping phase
  timing receipts were not emitted by this selector/evidence schema. The
  `<=600s` target therefore remains an open acceptance risk; no memory or
  performance improvement is claimed from the focused `4/4` result.
- `findings`: none within the frozen Attempt 2 correctness, ownership,
  attribution, source-snapshot, focused-selector, restore/build-evidence, or
  cleanup scope. The missing memory/retention/batch/timing observations are an
  explicit follow-up boundary, not an Attempt 2 implementation finding.
- `NOT RUN`: representative Full Rebuild; Unity, Unity MCP, Runtime, Project
  Service host, Worker, Index, private/real resources; any performance rerun,
  full regression, additional selector, retry, or process/service action.
- `remaining_risk`: peak working-set headroom and candidate retention remain
  unmeasured; actual batch/transaction cadence and non-overlapping phase
  timings remain unmeasured; the active progress projection gap remains the
  declared follow-up. A real Full Rebuild remains unauthorized.
- `next_handoff`: owner=`Planner/User`; action=`record this frozen-scope
  PASS_WITH_FOLLOW_UP and decide whether to authorize a separate bounded
  measurement/runtime attempt for peak memory, retention, batch cadence, and
  end-to-end <=600s evidence`; gate=`do not run a representative Full Rebuild
  automatically`; dispatch_status=`ready_for_planner`.
