# TASK-032: Rebuild Projection Gate

## Status

DONE

- Parent task: `none`
- Depends on: `TASK-022`, `TASK-023`, `TASK-024`, `TASK-025`, `TASK-027`, `TASK-028`, `TASK-029`, `TASK-030`, `TASK-031`
- Related contract: `fast-full-rebuild-v1`
- Roadmap capability: `Rebuild Projection Gate`
- Active actor: `none` (task closed; next-stage decision belongs to User/Planner)
- Active writer: `none`

## Execution Profiles

- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this is one bounded cross-route performance decision slice. It
  combines the existing route owners, the Global Capacity Governor, timing
  interpretation, sanitized dataset statistics, and a conservative projection;
  it must not change any production route or correctness contract.

## Objective

Implement and validate one source-free Rebuild Projection Gate before any new
representative Full Rebuild is considered. The gate measures a bounded
synthetic matrix, projects the measured route costs onto a sanitized dataset
distribution, and returns an explicit performance disposition without
authorizing or starting a real rebuild.

The gate must make the following distinction explicit:

- `600s` is the Fast Full Rebuild product target and a decision threshold.
- The validation attempt has its own bounded execution budget and must not turn
  into a long-running real-resource scan.

## Frozen Design

### Inputs and data boundary

- Consume only an existing locked, sanitized Dataset JSONL projection or an
  equivalent bounded aggregate. Allowed inputs are route class, sanitized
  suffix/class information, size bucket, record count, and route mix.
- Bind the report to the input projection digest, source snapshot, selected
  configuration/profile digest, and the assumptions used by the model.
- Do not reopen source files, `.meta` files, a representative project, or an
  `Assets` tree to construct a histogram. Do not use AssetDatabase.
- If no valid sanitized projection is available, a synthetic calibration may
  still exercise the runner, but the result must be `INCONCLUSIVE` and must
  never qualify a real Full Rebuild.
- Synthetic source inputs may be generated and read only below one positively
  owned validation root. They must be removed at terminal cleanup.

### Required matrix

Run matrix cells serially so that one cell cannot consume another cell's
capacity or cache state. Concurrency values are benchmark inputs, not new
user-facing settings.

| Workload | Required cells | Route boundary |
| --- | --- | --- |
| identity-only | concurrency `1/2/4/8` | existing identity-only production route |
| ordinary YAML | concurrency `1/2/4` | existing ordinary single-stream route |
| large YAML | existing generated four-Parser regression | existing isolated v4 route and fixed profile |
| mixed | one generated route mix derived from the sanitized projection | candidate profile selected from the matrix |

- The large-YAML cell must call the existing generated four-Parser regression
  entry. Do not read real large YAML, repeat the historical long measurement,
  redesign v4, or introduce a five-Parser experiment.
- Every cell records requested and effective concurrency. A silent Governor
  clamp, bypass, unbalanced lease, or unreported queue is a cell failure.
- The matrix runner must use the existing production route owners and the
  Global Capacity Governor. Test code may generate source inputs, but it may
  not manufacture final Facts, route results, identities, or publication
  evidence.

### Correctness and safety gate

- Run the direct `focused-fast-full-rebuild-integration` adjacent check once
  against the same source-bound build when the implementation changes shared
  integration code.
- Each matrix cell must prove route success or an explicitly classified,
  bounded measurement failure, balanced capacity admission/release, no partial
  publication, and owned cleanup.
- Any correctness, capacity, publication, cleanup, source-drift, or invalid
  Evidence result makes the projection decision unavailable regardless of
  elapsed time.
- A performance-only timeout or incomplete cell yields `PARTIAL`/
  `INCONCLUSIVE`; it is not silently retried or omitted.

### Timing and projection

- Record monotonic inclusive wall time and exclusive route/stage time, plus
  effective concurrency, route counts, capacity/queue waits, backpressure,
  peak working set, and cleanup outcome where those boundaries are proven.
- Nested intervals must not be added as independent elapsed time. User wait,
  session round trips, forensic capture, and validation orchestration time must
  remain outside product timing.
- Use a deterministic, documented projection model based on route and size
  buckets, measured concurrency behavior, fixed overhead, Governor waits, and
  the ordinary/large-YAML lane exclusion. The model must be reproducible from
  the report inputs; no hidden manual multiplier is allowed.
- Report a conservative upper estimate and its uncertainty/confidence. If the
  available observations cannot support a bounded estimate, return
  `INCONCLUSIVE` instead of treating a point estimate as a pass.

### Decision bands

Use the conservative projected upper bound, only after all correctness and
safety gates pass:

- `<=600s`: `eligible_for_user_authorization` only. This does not start or
  authorize a real Full Rebuild.
- `>600s` and `<=750s`: `focused_optimization_required`; report the largest
  measured exclusive cost and stop before real-resource work.
- `>750s`: `architecture_adjustment_required`; stop the real-run plan.
- An interval crossing a band, missing dataset input, incomplete matrix, or
  invalid evidence: `INCONCLUSIVE`.
- Any hard correctness or safety failure: `BLOCKED`.

## Scope

- Add or complete one Project Service validation-harness runner and one
  dispatch selector named `focused-rebuild-projection-gate`.
- Reuse `RebuildMeasurement` and existing route, Governor, v4, and focused
  integration boundaries; add only the adapter/aggregation needed to create
  the projection matrix and report.
- Add deterministic generated workload definitions for the four required
  matrix categories, with fixed bounded sample counts and explicit attempt
  accounting. Cold/warm or repeat observations are planned samples, not
  automatic retries.
- Add one bounded, sanitized projection report containing source/input
  bindings, assumptions, route mix, per-cell timing and resource metrics,
  projection estimate/uncertainty, decision band, and cleanup status.
- Update the Project Service `Program.cs` dispatch and directly affected test
  support only. Add a contract document only if a new durable report identity
  cannot be expressed by the existing validation evidence format.

## Constraints

- The complete matrix attempt has a total validation wall budget of at most
  `600s` (10 minutes). Each cell also has a fixed short safety budget selected
  from its existing route contract; a cell cannot inherit the product `600s`
  target as its own timeout.
- Stop on the first hard restore, build, selector, ownership, cleanup, or
  Evidence failure. Do not retry automatically, extend a deadline, skip a
  failed cell, or continue after an invalid source binding.
- Do not change classification, source-read policy, Parser behavior, v4
  algorithm, Governor ownership, lane exclusion, publication semantics,
  Evidence schema, user settings, or the Fast contract.
- Do not expose Worker/Parser counts as production settings. Matrix
  concurrency is diagnostic input only.
- Do not launch or create Unity projects, start background Unity validation,
  use/reconnect/reconfigure Unity MCP, deploy Runtime, issue an external
  index command, run Full Rebuild, run Forensic Capture, or read real,
  representative, or external-project resources.
- Do not run a full regression or unrelated suites. Do not query AIServer
  Memory or Wiki unless the User explicitly requests it for this task.
- Use generic library wording. Reports and task results must not contain source
  paths, source content, consumer names, machine/user identity, process IDs,
  or session IDs.
- Preserve existing `.codex`, FixtureProject, package/settings/bootstrap,
  `Library/ResDB`, generated evidence, historical task-card, and unrelated
  dirty state. Do not clean or stage protected paths.
- Coder must not stage, commit, push, or request a commit as a condition of
  completion. Verifier remains read-only.

## Non-goals

- No real-project performance claim or representative Full Rebuild.
- No new user-facing Fast command, Window, CLI, MCP, Runtime deployment, or
  profile activation.
- No optimization of a route discovered to be slow. Such work becomes a
  separately authorized follow-up after this gate reports its largest cost.
- No remeasurement of historical v4 long-form campaigns and no five-Parser
  selection.
- No histogram construction by reopening source files and no persistence of
  raw dataset records or source identities in the projection report.

## Acceptance Criteria

- [ ] One `focused-rebuild-projection-gate` selector executes the complete
  required matrix in one bounded, source-free validation root.
- [ ] Identity-only `1/2/4/8`, ordinary YAML `1/2/4`, the existing generated
  four-Parser regression, and the mixed workload all use their existing route
  owners and the Global Capacity Governor.
- [ ] Requested/effective concurrency, capacity accounting, route outcome,
  cleanup, and any measurement invalidity are observable for every cell.
- [ ] The report is source-free, bounded, canonical enough to re-read, and
  bound to the source snapshot, sanitized input digest, profile/configuration,
  assumptions, and exact attempt counts.
- [ ] Inclusive/exclusive timing is explicit, nested durations are not double
  counted, and the projection formula can be recomputed from the report.
- [ ] The conservative decision band follows the `600s`/`750s` rules and
  never authorizes a real run automatically.
- [ ] Missing input, invalid evidence, hard safety failure, or incomplete
  matrix produces `BLOCKED` or `INCONCLUSIVE` as specified and cannot produce
  an eligible projection.
- [ ] The affected locked Release build, the new selector, and the one direct
  integration regression pass within the total validation budget with zero
  warnings/errors, or the attempt stops with an immutable bounded result.

## Verification

- Use one fresh owned validation run and the pinned locked toolchain.
- Run one locked restore only when required, one `Release`/`win-x64` build with
  `--no-restore`, one MSBuild node, build parallelism disabled, and shared
  compilation disabled.
- Run exactly one `focused-rebuild-projection-gate` selector. Run exactly one
  `focused-fast-full-rebuild-integration` adjacent regression when shared
  integration code is affected.
- The total validation wall budget is `<=600s`; stop and report `PARTIAL` at
  the bound. Do not silently retry or start another attempt.
- Unity/MCP, Runtime deployment, real or representative resources, external
  projects, Full Rebuild, Forensic Capture, full regression, and unrelated
  suites are `NOT RUN`.

## Result

Coder and Verifier append concise, immutable results containing changed files,
source/input bindings, exact matrix counts, per-cell status, timing and
projection disposition, original error, cleanup outcome, and remaining risk.
Results must not contain private machine, project, process, or session data.

## Next

- Actor: Coder (`resdb.coder.deep`)
- Action: Read this task, implement only the frozen projection slice, run the
  bounded verification listed above, append an immutable Coder Result, and
  hand the stable source snapshot to `resdb.verifier.deep` only when the build
  and focused selector are complete.

### Coder Progress - 2026-09-15

- Status: `PREPARING`
- The Coder has read the task and its direct contracts and is preparing the
  bounded projection runner. No implementation, validation, Unity/MCP,
  real-resource, staging, commit, or push action has been reported.
- The task remains within the frozen source-free matrix boundary. Verifier
  dispatch is not yet eligible; it requires a stable source snapshot and a
  complete focused result.
- Next actor: Coder (`resdb.coder.deep`)
- Next action: implement the task, run only the listed bounded checks, and
  append the immutable Coder Result.

### Coder Result - Attempt 1 - 2026-09-15

- Result: `PARTIAL`; source base/HEAD:
  `285ce68ddcc7acf95a50c4b170de77d556188a16` on
  `codex/resdb-development`; source snapshot SHA-256:
  `6ecfe6bb7719b8b289458a874bda240c238932d0168b836ed98c9a0cb469bd87`.
- Changed files: new `RebuildProjectionGate.cs` and
  `RebuildProjectionGateContractTests.cs`; selector-only additions in Project
  Service `Program.cs` and `scripts/Run-Contract-Tests.ps1`. Existing Fast
  integration code and production route owners were not changed by this attempt.
- Input binding: fixed `synthetic_calibration` aggregate is defined in source;
  no sanitized dataset projection was supplied. No input report digest was
  published because the selector did not run.
- Focused static checks: `git diff --check` exit `0`; runner PowerShell AST
  parse exit `0`; bounded generic-disclosure scan exit `0` (only synthetic
  logical route names and report rejection assertions matched).
- Validation command: Project Service `Run-Contract-Tests.ps1` with selector
  `focused-rebuild-projection-gate`, one fresh owned run and a 480-second
  child timeout. Pinned locked restore exit `0`; lock and source digest checks
  passed before build. The single Release/win-x64 `--no-restore` build exited
  `1` with one compiler error; command exit `1`. Original compiler error:
  `RebuildProjectionGate.cs(106,46): error CS9135: expected a constant value of
  type 'int'`. Runner wrapper error:
  `dotnet failed with exit code 1.` No source edit or second build followed
  this first failure.
- Matrix: 9 cells planned (identity-only `1/2/4/8`, ordinary YAML `1/2/4`,
  generated large YAML four-Parser, selected mixed); 0 cells executed, 0 route
  attempts observed. Per-cell metrics, publication proof, report round-trip,
  projection upper bound and decision band: `NOT RUN`/unavailable. Validation
  orchestration elapsed 23,938 ms; this is not product inclusive/exclusive time.
- Canonical bounded validation evidence was published with status `failure`;
  owned cleanup outcome `removed`, cleanup error `none`. No protected local
  state or existing generated evidence was cleaned or staged. Staging remained
  empty; no commit, push, Unity/MCP, Runtime deployment, real-resource scan,
  Full Rebuild, performance matrix, or full regression occurred.
- `focused-rebuild-projection-gate`: `NOT RUN` due to build failure.
  `focused-fast-full-rebuild-integration`: `NOT RUN`; no shared integration
  implementation was modified. Other suites: `NOT RUN`.
- Remaining risk: compile failure blocks behavioral evidence; the generated
  four-Parser v4 adapter has not yet been shown to satisfy the task card's
  existing-regression-entry requirement. No real-rebuild eligibility can be
  inferred from this partial snapshot.
- Next actor: User/Planner. Next action: decide whether to authorize a new,
  separately bounded corrective attempt for the compiler error and four-Parser
  entry binding. Verifier handoff gate: `not eligible` until a fresh locked
  build and focused selector complete against a stable source snapshot.

### Planner Authorization - Attempt 2 - 2026-09-15

- Decision: `AUTHORIZED`. Attempt 1 remains immutable `PARTIAL` evidence;
  `0/9` executed cells and `NOT RUN` focused checks must not be relabelled as
  projection or performance results. This is a continuous corrective attempt
  under TASK-032, not a new task or a real-rebuild authorization.
- Fix the `CS9135` at `RebuildProjectionGate.cs:106` using an ordinary
  comparison to the variable `RequestedConcurrency`. Preserve the existing
  lower/upper bound validation and fail-closed cell-definition semantics.
- Source-bind the large-YAML cell to the existing compact generated
  four-Parser regression entry and production v4 route. The focused result
  must identify the reused entry and prove the actual four-range/four-Parser
  plan, route owner, provider attempts, bounded capacity accounting, and
  cleanup; asserting an intended count or manufacturing a fixture result is
  insufficient. Keep v4 algorithm and profile unchanged, and do not rerun
  historical long-form measurements.
- Keep edits narrowly within `RebuildProjectionGate.cs`,
  `RebuildProjectionGateContractTests.cs`, and their existing selector adapters
  only if needed for this correction. Do not create a second long-running
  harness, change production routes, publication, Evidence, Governor, user
  settings, or Fast/Forensic contracts. If the existing entry cannot be reused
  under the frozen source-free, ten-minute boundary without an expanded
  cross-Harness integration, stop and report that scope conflict rather than
  substituting a synthetic count or silently expanding the task.
- Use one fresh positively owned validation run against a new source snapshot:
  at most one locked restore if needed, one serial Release/win-x64
  `--no-restore` build, then exactly one
  `focused-rebuild-projection-gate` selector. Run the single adjacent
  `focused-fast-full-rebuild-integration` check only if shared integration
  implementation actually changed. The whole chain, including any adjacent
  check, must stay within `600s`; each cell retains its own short bound.
  Stop at the first build, selector, Evidence, ownership, timeout, or cleanup
  failure; no automatic retry, skipped cell, deadline extension, or reused
  Attempt 1 run ID.
- No Unity/MCP, Runtime deployment, real/representative/external resources,
  Full Rebuild, Forensic Capture, full regression, AIServer Memory/Wiki query,
  Git staging, commit, or push. Preserve all protected and unrelated local
  state. No missing dataset may be converted into real-run eligibility:
  `synthetic_calibration` remains `INCONCLUSIVE` for that decision.
- Next actor: Coder (`resdb.coder.deep`).
- Next action: apply only these two corrections, run the one bounded chain,
  append an immutable Attempt 2 Coder Result with the original error, exact
  matrix/route/Parser evidence and cleanup outcome, and hand a stable snapshot
  to `resdb.verifier.deep` only if the build and entire focused selector pass.

### Coder Result - Attempt 2 - 2026-09-15

- Result: `PARTIAL`; Attempt 1 remains immutable. Source base and HEAD were
  `285ce68ddcc7acf95a50c4b170de77d556188a16` on `codex/resdb-development`;
  the fresh source snapshot SHA-256 was
  `cd9ffa97c89cfc18e42712014094bbc31757d416d11bb73f5707156a2355fd4f`.
- Changed files in this attempt:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionGate.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionGateContractTests.cs`
- Implementation correction: replaced the invalid variable pattern upper-bound
  comparison with an ordinary comparison while retaining the cell bounds and
  fail-closed validation. The large-YAML cell now uses the existing generated
  v4 four-to-five-lane regression entry identity and source lease to create its
  bounded input, then sends that input through the Project Service production
  route. The result surface records the reused entry identity and v4 route
  owner; it does not manufacture Facts or route receipts.
- Validation command: one fresh
  `Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-gate
  -HardTimeoutSeconds 600` chain. Locked restore: `PASS` (exit `0`); lock and
  source digests remained stable. Release/win-x64 `--no-restore` build: `PASS`
  (exit `0`, 0 warnings, 0 errors). Focused selector: `FAIL`, `2/3` fixtures;
  command exit `1`. The first and only selector failure was
  `generated_matrix_uses_production_routes_and_persists_source_free_report`.
- Original error: `ProjectServiceContractException: The pinned v4 attempt
  summary is inconsistent.` It was raised by
  `IndexWorkerV4AttemptSummary.Validate` while taking the v4 receipt snapshot
  in `RebuildProjectionGateContractTests.ProductionProjectionCellExecutor`.
  No source edit or validation retry followed this first real failure.
- Matrix evidence: identity-only and ordinary-YAML cells completed before the
  failing large-YAML path; the complete matrix was not available. Four-range,
  four-Parser, route-owner, provider-attempt, capacity, and per-cell cleanup
  evidence for the large-YAML cell are `NOT ESTABLISHED` because the pinned v4
  summary failed validation before the cell result was produced. Projection
  report and decision: `NOT RUN`/unavailable; no performance or real-run claim
  is made.
- Canonical validation evidence status was `failure`; owned workspace cleanup
  was `removed` with no cleanup error. `git diff --check` passed for the two
  changed files. No Unity/MCP, Runtime deployment, real-resource scan, Full
  Rebuild, Forensic Capture, adjacent integration selector, full regression,
  staging, commit, or push was performed. Protected local state and existing
  generated evidence were not cleaned or staged.
- Remaining risk: the v4 receipt-summary inconsistency blocks proof that the
  reused four-Parser entry can be consumed by the projection cell. Verifier
  handoff is `not eligible` because the focused selector did not complete.
- Next actor: User/Planner. Next action: decide whether to authorize a new,
  separately bounded correction for the v4 summary/entry binding; do not infer
  projection or performance results from this partial attempt.

### Planner Authorization - Attempt 3 - 2026-09-15

- Decision: `AUTHORIZED` as one continuous, narrowly bounded TASK-032 corrective
  attempt. Attempts 1 and 2 remain immutable `PARTIAL` evidence. No new task,
  real-resource capture, or Full Rebuild is authorized.
- Correct only the generated four-Parser projection fixture's v4 receipt
  directory binding in `RebuildProjectionGateContractTests.cs`: the
  `IndexWorkerV4ReceiptStore` directory must use the existing contract's
  `<jobId>.v4-attempts` shape. Point `ReadV4PlanningEvidence` at that same
  directory so receipts, summary validation, and planning evidence share one
  source-bound path. Keep production v4 summary parsing, route, algorithm,
  capacity/profile, and fail-closed checks unchanged; do not manufacture
  receipt results or weaken the four-range/four-Parser assertions.
- Use one new positively owned validation run against a fresh source snapshot:
  at most one pinned locked restore if needed, one serial Release/win-x64
  `--no-restore` build, then exactly one
  `focused-rebuild-projection-gate` selector. Run the adjacent
  `focused-fast-full-rebuild-integration` selector only if shared integration
  implementation actually changes. The entire chain, including any adjacent
  check, must finish within `600s`; each matrix cell retains its short bound.
  Stop at the first build, selector, Evidence, ownership, timeout, or cleanup
  failure; no retry, skipped cell, deadline extension, or reused run ID.
- No Unity/MCP, Runtime deployment, real/representative/external resources,
  Full Rebuild, Forensic Capture, full regression, AIServer Memory/Wiki query,
  Git staging, commit, or push. Preserve all protected and unrelated local
  state. A synthetic-only PASS does not supply a sanitized Dataset projection:
  real-rebuild eligibility remains `INCONCLUSIVE` without that input.
- Next actor: Coder (`resdb.coder.deep`). Next action: apply only this receipt
  binding correction and the one bounded verification chain, append an
  immutable Attempt 3 Coder Result with the original error (if any), exact
  matrix/four-Parser evidence, owned cleanup, and a stable source snapshot.
  Hand off to `resdb.verifier.deep` only if the build and entire focused
  selector pass; otherwise stop and return the partial result to User/Planner.

### Coder Result - Attempt 3 - 2026-09-15

- Result: `COMPLETE`; Attempts 1 and 2 remain immutable `PARTIAL` evidence.
  Source base and HEAD were
  `285ce68ddcc7acf95a50c4b170de77d556188a16` on `codex/resdb-development`;
  the fresh source snapshot SHA-256 was
  `0d2a28e3cfde18ae4b73e1b1857056ab31003417f803b86674578793c6141537`.
- Changed implementation file in this attempt:
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionGateContractTests.cs`.
  The v4 receipt store now uses `IndexWorkerPaths.V4AttemptReceiptRoot`
  (`<jobId>.v4-attempts`), and `ReadV4PlanningEvidence` reads that same
  source-bound directory. Production v4 code, schema, route, algorithm, and
  fail-closed checks were unchanged.
- Validation command: one fresh
  `Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-gate
  -HardTimeoutSeconds 600` chain. Locked restore: `PASS` (exit `0`); lock and
  source digests remained stable. Release/win-x64 `--no-restore` build: `PASS`
  (exit `0`, 0 warnings, 0 errors). Focused selector: `PASS`, `3/3` fixtures;
  command exit `0`. Canonical validation evidence status was `success`, with
  owned cleanup `removed` and no cleanup error.
- Deterministic matrix evidence from the passing fixture: all nine required
  cells ran (identity-only `1/2/4/8`, ordinary YAML `1/2/4`, generated
  large-YAML v4, and selected mixed). The large-YAML assertions observed
  requested concurrency `4`, effective route concurrency `1`, effective Parser
  concurrency `4`, final range count `4`, Parser count `4`, provider attempts
  `1`, successful `large_yaml_v4` route ownership, and the existing generated
  four-Parser entry identity
  `unity-yaml-document-range-v4-four-to-five-lane-measurement/v1`. The v4
  summary/receipt assertions passed with one routing decision, one detailed
  receipt, and complete status. Every cell asserted balanced and internally
  consistent capacity with requested/granted/released counts equal to the
  cell record count, no publication, successful route outcome, and removed
  cleanup. The canonical report round-trip and source-free disclosure checks
  also passed.
- Projection disposition remains `INCONCLUSIVE` with reason
  `sanitized_projection_unavailable`; synthetic calibration does not provide a
  sanitized Dataset projection or real-rebuild authorization. The Attempt 2
  `pinned v4 attempt summary is inconsistent` error did not recur.
- `focused-fast-full-rebuild-integration`: `NOT RUN`; only the projection
  fixture file changed, so shared integration implementation was unaffected.
  Unity/MCP, Runtime deployment, real/representative resources, Full Rebuild,
  Forensic Capture, full regression, staging, commit, and push were not run.
  Protected local state and existing generated evidence were preserved.
- Next actor: Verifier (`resdb.verifier.deep`). Next action: perform a
  finding-only review of the Attempt 2 receipt-binding issue and its immediate
  regression boundary against this stable source snapshot; do not expand into
  projection performance or real-run acceptance.

### Planner Handoff - Attempt 3 finding-only review - 2026-09-15

- Status: `REVIEW`; the Coder supplied a stable Attempt 3 snapshot and a
  completed `focused-rebuild-projection-gate` result (`3/3`). This records
  review admission, not a Planner or Verifier PASS. HEAD and branch match the
  Coder Result; staging is empty. Attempts 1/2 retain their original `PARTIAL`
  status and errors.
- Frozen finding to review: Attempt 2's v4 receipt-summary inconsistency caused
  by the projection fixture's receipt directory not matching the
  `<jobId>.v4-attempts` contract. Verify that receipt store and planning
  evidence now use the same source-bound `V4AttemptReceiptRoot`, then check
  only adjacent summary, four-range/four-Parser, route/capacity, report, and
  owned-cleanup behavior represented by the source-bound focused result.
- Do not rerun Unity/MCP, real-resource capture, Full Rebuild, Runtime
  deployment, a broad contract suite, or a performance acceptance matrix.
  Synthetic-only projection disposition remains `INCONCLUSIVE` without a
  sanitized Dataset input and is not a real-rebuild authorization.
- Next actor: Verifier (`resdb.verifier.deep`). Next action: return one
  finding-only PASS/FAIL/BLOCKED disposition with exact source/result binding,
  original errors if any, and only immediate regression findings to
  User/Planner. Planner closes or redirects TASK-032 after that verdict.

### Planner Closure - 2026-09-15

- Decision: accept the `resdb.verifier.deep` Attempt 3 finding-only `PASS`;
  new findings: none. Attempt 2's v4 receipt-binding finding is closed. The
  Verifier independently matched branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, source snapshot
  `0d2a28e3cfde18ae4b73e1b1857056ab31003417f803b86674578793c6141537`,
  empty staging, and the canonical focused evidence (`3/3`, original error
  `none`, owned cleanup `removed`). No build or selector was rerun in review.
- Status: `DONE` for the implemented, bounded, source-free projection gate and
  its synthetic focused validation. Attempts 1/2 remain immutable `PARTIAL`
  history. This closure does not qualify a user Full Rebuild: no sanitized
  Dataset projection was available, so projection disposition remains
  `INCONCLUSIVE` / `sanitized_projection_unavailable`; the product `600s`
  target and real-resource performance have not been accepted.
- Unity/MCP, Runtime deployment, representative resources, Full Rebuild,
  Forensic Capture, broad regression, performance qualification, Git staging,
  commit, and push remain `NOT RUN`. No new Coder correction is requested.
- Next actor: User/Planner. Next action: separately align an existing locked,
  sanitized Dataset projection (or its bounded creation, with User consent)
  and a performance acceptance plan before considering any real Full Rebuild.
  Do not automatically dispatch that work or start a real-resource run here.
