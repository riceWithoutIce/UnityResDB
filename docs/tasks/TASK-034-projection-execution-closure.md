# TASK-034: Close the projection execution seam

## Status

DONE

- Parent task: `TASK-033`
- Depends on: `TASK-029`, `TASK-031`, `TASK-033`
- Roadmap capability: `Rebuild Projection Gate`, execution closure
- Active actor: `User/Planner` (Stage B alignment requires separate authorization)
- Active writer: `none`

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this slice crosses the Dataset adapter, production route owners, projection runner, owned output, and a new command boundary; correctness and fail-closed behavior matter more than a minimal single-module change.

## Objective

Close the missing production-shaped execution seam between an already published
Representative Dataset and the Rebuild Projection Gate. Provide one bounded
internal entry that validates the published Dataset and its source-bound route
evidence, constructs the sanitized projection input through the existing strict
adapter, invokes the existing production route/calibration path, and writes one
source-free projection report and disposition.

This task implements and validates the seam with small generated evidence only.
It does not authorize reading the existing private Dataset or running Stage B.
Stage B remains a separate User gate after this task has a stable PASS.

## Scope

- Add the narrowest production coordinator/entry needed to connect:
  published Manifest and canonical records -> source-bound route/admission
  evidence -> `RebuildProjectionDatasetAdapter` -> existing projection runner
  and calibration executor -> owned source-free report.
- Reuse the existing `IndexWorkerProductionRoutes` and the production reader,
  parser, and route owners for generated validation workloads. Do not let a test
  executor synthesize final route results or bypass the route owner.
- Extract or expose the existing production-shaped projection cell executor
  currently used by focused tests so the execution entry and the focused test
  share one implementation. Do not create a second calibration algorithm.
- Add one explicit internal command/host entry with a documented argument shape
  for a published Dataset identity, route-evidence artifact, source snapshot,
  effective profile/settings, owned output root, and bounded run ID. The entry
  must reject missing or ambiguous inputs rather than silently using synthetic
  calibration or a fallback route.
- Add one focused selector named
  `focused-rebuild-projection-execution` using only positively owned generated
  resources. Keep the existing Stage A input and TASK-032 adjacent checks when
  shared code changes.
- Emit bounded source-free output containing Dataset/input/report digests,
  coverage, route/size counts, calibration cells, inclusive/exclusive timing,
  disposition and reason, ownership, cleanup, and remaining uncertainty. Never
  emit private paths, logical resource paths, GUIDs, raw records, source/meta
  content or machine identity.

## Constraints

- The real execution entry must require complete source-bound route evidence.
  It must not infer `large_yaml_v4` from extension, Provider, or size alone.
  Missing, stale, inconsistent, `off`, `manual_only`, or non-admitted evidence
  returns `BLOCKED` or `INCONCLUSIVE` and cannot publish an eligible report.
- Reuse `resdb-rebuild-projection-input-v2`, the strict Manifest/receipt/JSONL
  reader, `production-route-admission-v2`, the existing source/profile/settings
  bindings, and the existing projection calibration semantics. Do not change
  route ownership, v4 parsing, parser counts, Source Epoch, Governor,
  publication, SQLite schema, or the 600s/750s decision bands.
- The final cancellation observation remains between the last executor result
  and projection/report calculation or persistence. Cancellation, ownership,
  disposal, evidence, or cleanup failure must publish no eligible report and
  must retain its initiating reason.
- Generated validation may use only a small workload below one positively owned
  validation root. It must exercise identity-only, ordinary YAML, and an
  admitted large-YAML/v4 route through existing production owners where the
  generated evidence supports that route.
- This task does not read or enumerate the existing private Dataset, `Assets`,
  Packages, project source, or `.meta` content. It does not create a replacement
  Dataset, perform Stage B, run an external index, start Full Rebuild, or run
  Forensic Capture.
- Coder and Verifier must not launch Unity, create a Unity project, start a
  background Unity process, or reconnect/reconfigure Unity MCP. If an unexpected
  Unity prerequisite appears, stop and notify the User.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it.
- Do not run full regression, performance matrices, other suites, or an external
  project scan. Notify the User before any check expected to exceed 10 minutes.
- Preserve existing dirty, FixtureProject, generated-evidence, and historical
  task state. Do not stage, commit, push, or request a commit as a condition of
  completion.

## Non-goals

- No private Dataset projection or real Stage B authorization.
- No source inventory, AssetDatabase access, raw resource read, or `.meta` scan.
- No user-facing Unity/Window/MCP activation command or automatic Full Rebuild.
- No new route/parser/calibration algorithm, route fallback, synthetic real-run
  qualification, or broad architecture rewrite.
- No performance claim for the 10-minute Full Rebuild target. This task only
  proves that the projection execution seam reports bounded evidence correctly.

## Acceptance Criteria

- [ ] One explicit internal execution entry accepts only a validated published
  Dataset identity plus source-bound route evidence and produces one owned,
  source-free projection report/disposition.
- [ ] The entry invokes the existing production route owners and the existing
  projection/calibration implementation; no test-only executor supplies final
  route or timing results.
- [ ] Route evidence is bound to the canonical records digest, settings,
  effective profile/mode, and every indexed record in canonical order. Missing
  or inconsistent evidence fails closed before eligible publication.
- [ ] Generated focused fixtures cover valid mixed routes, missing/stale/
  non-admitted route evidence, missing calibration, cancellation at the final
  report boundary, ownership/cleanup failure, and a source-free output check.
- [ ] The output records coverage, route/size buckets, calibration identity,
  timing boundaries, disposition/reason, digest bindings, and cleanup without
  private paths, raw records, GUIDs, source/meta content or machine identity.
- [ ] Existing Stage A input behavior and the directly affected TASK-032 gate
  behavior remain passing when shared code is changed.
- [ ] Stage B remains `NOT AUTHORIZED`; this task cannot start a private Dataset
  read or a Full Rebuild by itself.

## Verification

- Primary command: `Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-execution -HardTimeoutSeconds 600`
- The bounded chain may perform at most one pinned locked restore, one serial
  `Release`/`win-x64 --no-restore` build with zero warnings/errors, and one
  primary selector. Stop on the first restore, build, selector, ownership,
  evidence, cleanup, source-drift, or timeout failure; no automatic retry.
- Adjacent check: one `focused-rebuild-projection-input` run only when the
  shared adapter/input or report contract changes; the task must state its
  exact count in the Result.
- Expected duration: `<= 10 minutes`; stop and notify the User at the bound.
- Do not run Unity/MCP, Runtime deployment, private/real Dataset, external
  indexing, Full Rebuild, Forensic Capture, other suites, or full regression.

## Result

Coder appends one immutable Result with exact changed files, branch/HEAD/source
snapshot, command exit codes, generated fixture counts, evidence/cleanup,
original errors, NOT RUN scope, and remaining risk. A stable Result hands off to
the read-only `resdb.verifier.deep` subagent for finding-only review. Verifier
returns one consolidated Verdict; Planner appends it without repeating the
review. Preserve all earlier attempt history and do not stage or commit.

## Next

- Actor: `User/Planner`
- Action: align a separate Stage B decision for the exact Dataset identity,
  permitted files, duration, and stop conditions. TASK-034 is accepted; neither
  this DONE state nor the frozen Verifier PASS authorizes Stage B.
- Stage B gate: `NOT AUTHORIZED`

### Planner Dispatch - Stage A execution seam - 2026-09-16

- Decision: `AUTHORIZED` and dispatched in `subagent` mode to
  `resdb.coder.deep` using the exact registered `gpt-5.6-sol` / `max`
  configuration. This dispatch authorizes only the bounded implementation and
  generated-fixture validation described above; it does not authorize Stage B,
  private Dataset reads, Unity, Full Rebuild, commit, or push.
- Coder is the sole writer for this checkout. Do not start Verifier until Coder
  returns a stable Result satisfying the review-admission checks. Do not
  inspect, interrupt, or append instructions while Coder is executing.
- Implement only the listed execution seam and directly affected tests/docs.
  Reuse production route owners and the existing projection/calibration path;
  do not synthesize final route results or introduce a fallback.
- Run one bounded chain: at most one pinned locked restore, one serial
  `Release`/`win-x64 --no-restore` build, and one
  `focused-rebuild-projection-execution` selector within `600s`; stop on the
  first failure and do not retry or create another task automatically. Run the
  adjacent input selector only if shared input/report code changes, as stated
  in the card.
- Preserve all existing dirty and generated state. Do not stage, commit, push,
  query AIServer Memory/Wiki, launch or reconnect Unity/MCP, access private or
  real Dataset resources, run external indexing, Full Rebuild, Forensic Capture,
  other suites, or full regression.
- Append one immutable Coder Result with exact identity, changed files,
  commands/counts, evidence and cleanup, original error, NOT RUN scope,
  remaining risk, and `next_handoff`. A stable pass hands off to the parent for
  automatic read-only `resdb.verifier.deep` subagent review; a partial/failure
  returns to User/Planner without Verifier dispatch.
- Dispatch status: `authorized_for_subagent_spawn`.

### Coder Result - Stage A execution seam Attempt 1 - 2026-09-16

- Status: `PARTIAL`; implementation was written, but the single authorized
  validation chain stopped at its first build failure and no selector ran.
- Attempt identity:
  - branch: `codex/resdb-development`;
  - HEAD: `285ce68ddcc7acf95a50c4b170de77d556188a16`;
  - validation run id: `20260916T083559126Z`;
  - validation source snapshot SHA-256:
    `3fc836b8ada10933cc72d1fc3a33c19cdc830dadbec1b7fbb7e57bf4c99c0d0f`;
  - staging remained empty.
- Exact TASK-034 changed files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionExecution.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionExecutionContractTests.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionGate.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionGateContractTests.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionInputContractTests.cs`;
  - `docs/contracts/rebuild-projection-gate-v1.md`;
  - this append-only Coder Result in the task card.
- Implemented snapshot:
  - added the explicit internal `rebuild-projection-execute` command and
    coordinator requiring project/run identity, published Dataset and expected
    Manifest digest, canonical route/settings artifacts, source snapshot, and
    the exact owned report root;
  - retained the strict `resdb-rebuild-projection-input-v2` adapter and route
    evidence binding, then invoked the existing projection runner; missing,
    stale, inconsistent, `off`, `manual_only`, and non-admitted evidence is
    designed to emit one source-free `BLOCKED` disposition with no eligible
    report;
  - exposed the production-shaped cell executor already used by TASK-032 tests
    so command and tests share its production scanner/readers/routes/Governor/
    aggregator/v4 implementation, with no second calibration algorithm or
    synthesized final route result;
  - separated runner evaluation from its legacy report path so the coordinator
    can write one owned execution disposition, and retained the final
    cancellation observation before projection/report creation;
  - added the `focused-rebuild-projection-execution` selector with five
    registered generated fixtures covering valid mixed routes, missing/stale/
    inconsistent/off/manual-only/non-admitted evidence, missing route-size
    calibration, final cancellation, ownership, cleanup failure, canonical
    command shape, and source-free output.
- Static preflight:
  - PowerShell AST parse: `PASS`;
  - `git diff --check`: `PASS` (line-ending warnings only).
- Bounded validation stopped at the first failure with no retry:
  - command: `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-execution -HardTimeoutSeconds 600`;
  - wrapper exit code: `1`;
  - one pinned locked restore: `PASS`, exit `0`;
  - one serial `Release`/`win-x64 --no-restore` build: `FAIL`, exit `1`,
    warnings/errors `0/1`;
  - `focused-rebuild-projection-execution`: `NOT RUN`; registered generated
    fixtures: `0/5` executed;
  - adjacent `focused-rebuild-projection-input`: `NOT RUN` because the shared
    runner/report boundary changed but the primary build failed first;
  - elapsed time: `16342 ms`.
- Original error:
  - `RebuildProjectionExecutionContractTests.cs(394,40)` reports `CS0246`:
    type or namespace `Stopwatch` was not found because the new fixture file
    omitted the required `System.Diagnostics` import;
  - no correction or build retry was made after this first failure.
- Evidence and cleanup:
  - canonical evidence:
    `.codex-artifacts/unityresdb-validation/evidence/project-service/20260916T083559126Z/result.json`;
  - evidence status: `failure`; original wrapper error:
    `dotnet failed with exit code 1.`;
  - owned validation run cleanup: `removed`; cleanup error: `none`; owned run
    root is absent.
- `NOT RUN`: primary and adjacent selectors; generated route/calibration/
  cancellation/ownership/cleanup/output assertions; private or real Dataset;
  Assets, Packages, source, or `.meta` content; Unity/MCP; Runtime deployment;
  external indexing; Full Rebuild; Forensic Capture; Stage B; other suites;
  full regression; performance matrices; AIServer Memory/Wiki; staging;
  commit; push; protected-state cleanup or change.
- Remaining risk: the new execution seam is not compiled or behaviorally
  validated. The omitted import is a narrow fixture compile defect, but the
  production coordinator, shared executor extraction, fail-closed disposition,
  output sanitization, and directly affected TASK-033/TASK-032 behavior remain
  unproven until a separately authorized attempt fixes it and completes the
  bounded primary plus required adjacent selector evidence.
- Next handoff:
  - owner: `User/Planner`;
  - action: review this immutable partial result and decide whether to authorize
    a new bounded attempt for the one-line fixture import correction and fresh
    restore/build/primary/adjacent validation chain;
  - gate: `resdb.verifier.deep` finding-only review is not authorized because
    the build and focused selector did not pass;
  - dispatch_status: `returned_to_user_planner`.

### Planner Authorization - Stage A execution seam Attempt 2 - 2026-09-16

- Decision: `AUTHORIZED` as one narrow repair and validation attempt. Attempt 1
  remains immutable `PARTIAL` evidence with its original `CS0246` error.
- Dispatch profile: `resdb.coder.deep`; execution mode: `subagent`; exact
  configuration: `gpt-5.6-sol` / `max`.
- The only authorized source correction is adding the missing
  `System.Diagnostics` import in
  `RebuildProjectionExecutionContractTests.cs` so its existing `Stopwatch`
  reference compiles. Do not change production implementation, fixtures,
  assertions, scripts, contracts, command shape, schemas, or behavior. The
  only additional write is one append-only Attempt 2 Result in this task card.
- Before editing, require branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, staging empty, and record a new
  complete source snapshot. Preserve all Attempt 1 implementation and all
  protected/unrelated worktree state.
- After the one-line correction, run at most two bounded wrapper invocations,
  without retry: first
  `Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-execution
  -HardTimeoutSeconds 600`; only if it passes completely, run once
  `Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-input
  -HardTimeoutSeconds 600` for the required adjacent regression. Each wrapper
  owns its normal locked restore/build/evidence/cleanup lifecycle. Stop at the
  first restore, build, selector, evidence, ownership, cleanup, source-drift,
  or timeout failure; do not fix a new failure, rerun, or create Attempt 3.
- Keep the attempt within 10 minutes total. A stable pass requires both wrapper
  invocations to exit `0`, both Release builds to report zero warnings/errors,
  the primary five fixtures and the adjacent TASK-033/TASK-032 counts to pass,
  canonical evidence `success`, cleanup `removed`, and no source/lock drift.
- Do not access private/real Dataset or Assets/Packages/source/`.meta` content;
  launch Unity/MCP/Runtime; run external Index, Full Rebuild, Forensic Capture,
  other suites or full regression; query AIServer Memory/Wiki; stage, commit,
  push, or clean protected state.
- Append one immutable Attempt 2 Coder Result with exact identity, changed
  files, both command outcomes and counts, original errors, evidence/cleanup,
  NOT RUN scope, remaining risk, and `next_handoff`. A stable complete pass
  returns to the parent for automatic read-only `resdb.verifier.deep` review;
  any failure returns to User/Planner without Verifier dispatch.
- Dispatch status: `authorized_for_subagent_spawn`.

### Coder Result - Stage A execution seam Attempt 2 - 2026-09-16

- Status: `PASS`; the authorized one-line fixture compile repair and both
  bounded wrapper invocations completed successfully within the 10-minute
  attempt bound.
- Attempt identity:
  - branch: `codex/resdb-development`;
  - HEAD: `285ce68ddcc7acf95a50c4b170de77d556188a16`;
  - staging: empty before the correction, throughout validation, and at final
    evidence inspection;
  - fresh pre-edit complete validation source snapshot SHA-256:
    `3fc836b8ada10933cc72d1fc3a33c19cdc830dadbec1b7fbb7e57bf4c99c0d0f`;
  - validated post-correction source snapshot SHA-256:
    `0a01e273be8bef30d936dd9cb05975a583354efd014bb05442a9e141566297b7`;
  - validation lock-manifest SHA-256 remained
    `5cbb91990d4a0e98568349855b238195c593283980846b3781cd238753c5ca5d`.
- Exact Attempt 2 changed files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionExecutionContractTests.cs`:
    added only `using System.Diagnostics;`; removing that added LF-terminated
    line reproduces the exact pre-edit file SHA-256
    `10ffcfc2056a3b63f42e756e5f15dc0e82c77bf2f4056202cf3a33710c617433`;
  - this append-only Attempt 2 Coder Result in the task card.
- Primary wrapper:
  - command: `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-execution -HardTimeoutSeconds 600`;
  - exit: `0`; validation run id: `20260916T084358421Z`;
  - pinned locked restore: `PASS`; serial `Release`/`win-x64
    --no-restore` build: `PASS`, warnings/errors `0/0`;
  - `focused-rebuild-projection-execution`: `5/5` registered generated
    fixtures passed;
  - canonical evidence:
    `.codex-artifacts/unityresdb-validation/evidence/project-service/20260916T084358421Z/result.json`;
    status: `success`; elapsed: `54373 ms`; original error: `none`;
    cleanup: `removed`; cleanup error: `none`; owned run root absent.
- Required adjacent wrapper:
  - command: `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-input -HardTimeoutSeconds 600`;
  - exit: `0`; validation run id: `20260916T084525221Z`;
  - pinned locked restore: `PASS`; serial `Release`/`win-x64
    --no-restore` build: `PASS`, warnings/errors `0/0`;
  - TASK-033 `focused-rebuild-projection-input`: `6/6`; adjacent TASK-032
    `focused-rebuild-projection-gate`: `3/3`;
  - canonical evidence:
    `.codex-artifacts/unityresdb-validation/evidence/project-service/20260916T084525221Z/result.json`;
    status: `success`; elapsed: `31741 ms`; original error: `none`;
    cleanup: `removed`; cleanup error: `none`; owned run root absent.
- Source/lock integrity: both wrappers retained the validated source snapshot,
  all wrapper lock-digest checks passed, the final source and lock-manifest
  digests match their recorded values, and no source or lock drift occurred.
  Combined canonical wrapper elapsed time was `86114 ms`.
- Original errors: `none` in Attempt 2. Attempt 1 and its original `CS0246`
  error remain unchanged as immutable prior evidence.
- `NOT RUN`: private or real Dataset and its Assets/Packages/source/`.meta`
  content; Stage B; Unity/MCP/Runtime; external Index; Full Rebuild; Forensic
  Capture; other suites; full regression; performance matrices; AIServer
  Memory/Wiki; staging; commit; push; protected-state cleanup or change.
- Remaining risk: validation used only bounded generated fixtures. No claim is
  made for a private/real Dataset, Stage B, external indexing, or the 10-minute
  Full Rebuild target; those remain separately gated and unvalidated.
- `next_handoff`:
  - owner: parent;
  - action: automatically dispatch the read-only `resdb.verifier.deep`
    finding-only review against this stable Attempt 2 snapshot;
  - gate: Stage B remains `NOT AUTHORIZED`;
  - dispatch_status: `ready_for_verifier_review`.

### Planner Handoff - Stage A execution seam frozen review - 2026-09-16

- Status: `REVIEW`. Attempt 2 is admitted as the stable Coder snapshot; this
  handoff is not an acceptance verdict. Attempt 1 remains immutable `PARTIAL`
  evidence with its original `CS0246` error.
- Review binding: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, source snapshot
  `0a01e273be8bef30d936dd9cb05975a583354efd014bb05442a9e141566297b7`,
  staging empty, lock-manifest digest
  `5cbb91990d4a0e98568349855b238195c593283980846b3781cd238753c5ca5d`.
- Accepted Coder evidence: primary run `20260916T084358421Z`, status
  `success`, Release warnings/errors `0/0`, fixtures `5/5`, original error
  `none`, cleanup `removed`; adjacent run `20260916T084525221Z`, status
  `success`, Release warnings/errors `0/0`, TASK-033 `6/6`, TASK-032 `3/3`,
  original error `none`, cleanup `removed`. Both owned run roots are absent.
- Review the frozen TASK-034 acceptance surface only: explicit internal command
  and argument/ownership boundary; strict Dataset, route-evidence, settings,
  profile/mode and source-snapshot bindings; reuse of production route owners
  and the existing projection/calibration executor; source-free disposition
  output; fail-closed missing/stale/inconsistent/off/manual-only/non-admitted
  evidence; missing calibration; terminal cancellation; ownership/cleanup;
  exact five focused fixtures and the registered TASK-033/TASK-032 adjacency.
- Confirm that extracting the production-shaped executor did not leave a
  test-only result path, weaken legacy gate behavior, duplicate the calibration
  algorithm, or expose an entry that can silently use synthetic calibration,
  infer v4 ownership, overwrite an output, read private sources, or start a
  rebuild.
- Reuse the stable Attempt 2 evidence. Do not rerun restore, build, selectors,
  or other tests unless a concrete identity/evidence mismatch prevents review.
  Verifier is strictly read-only and must not modify source, tests, task card,
  evidence, configuration, locks, staging, commits, or protected state, and
  must not dispatch Coder.
- Return one consolidated PASS/FAIL/BLOCKED report to User/Planner with ordered
  findings, exact identity/evidence binding, original errors, `NOT RUN`, and
  remaining risks. The review may report only direct frozen-scope defects or
  immediate regressions; theoretical hardening and unfrozen rare cases are
  non-blocking FOLLOW-UP.
- Stage B, private/real Dataset, Assets/Packages/source/`.meta`, Unity/MCP,
  Runtime, external Index, Full Rebuild, Forensic Capture, performance, other
  suites, and full regression remain `NOT AUTHORIZED` or `NOT RUN`.
- Dispatch profile: `resdb.verifier.deep`; execution mode: `subagent`; exact
  configuration: `gpt-5.6-sol` / `max`; dispatch status:
  `authorized_for_subagent_spawn`.

### Verifier Result - Stage A execution seam frozen review - 2026-09-16

- Verdict: `FAIL`; new findings: one `P1/BLOCKER` and one non-blocking `P2`.
  Coder's Attempt 2 build and focused evidence remain accepted, but do not
  establish complete TASK-034 acceptance. Verifier performed a read-only
  frozen-scope review; Planner persists this report without repeating it.
- Frozen binding confirmed by Verifier:
  - branch: `codex/resdb-development`;
  - HEAD: `285ce68ddcc7acf95a50c4b170de77d556188a16`;
  - staging: empty;
  - source snapshot SHA-256:
    `0a01e273be8bef30d936dd9cb05975a583354efd014bb05442a9e141566297b7`;
  - nine-lock manifest SHA-256:
    `5cbb91990d4a0e98568349855b238195c593283980846b3781cd238753c5ca5d`;
  - repository identity:
    `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`.
- `P1-1 / BLOCKER`: reusing a RunId can overwrite and delete an existing
  calibration case. `RebuildProjectionExecution.cs:237` rejects an existing
  final disposition but does not require fresh calibration work directories.
  `RebuildProjectionGateContractTests.cs:367` reuses fixed case names, and
  `ProjectServiceLease.cs:90` accepts an already existing directory through
  `Directory.CreateDirectory`. Subsequent writes overwrite existing files;
  `RebuildProjectionGateContractTests.cs:993` recursively removes the case,
  including content not created by this invocation. A historical or interrupted
  calibration directory without a final disposition is sufficient; no
  concurrent race is needed. This violates positive ownership and preservation
  of historical generated state. The affected risk is calibration artifacts;
  no actual overwrite/deletion incident or ResDB generation corruption was
  observed, and no destructive reproduction was run.
- `P2-1 / non-BLOCKER`: combined execution and cleanup failure loses the
  initiating reason in the persisted output.
  `RebuildProjectionGateContractTests.cs:389` wraps the execution exception as
  `rebuild_projection_calibration_cleanup_failed`;
  `RebuildProjectionExecution.cs:336` persists only the outer Code. The original
  cancellation/execution reason remains in an unreported inner exception.
  This path remains fail-closed and emits no eligible report, but violates the
  frozen initiating-reason requirement. Existing coverage tests standalone
  transient-input cleanup failure, not this combination.
- Source locations above are relative to
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`.
- Accepted Attempt 2 evidence, without rerunning:
  - primary: `.codex-artifacts/unityresdb-validation/evidence/project-service/20260916T084358421Z/result.json`;
    status `success`, primary fixtures `5/5`, elapsed `54373 ms`;
  - adjacent: `.codex-artifacts/unityresdb-validation/evidence/project-service/20260916T084525221Z/result.json`;
    status `success`, TASK-033 `6/6`, TASK-032 `3/3`, elapsed `31741 ms`;
  - both Release records have warnings/errors `0/0`, original error `none`,
    cleanup `removed`, cleanup error `none`; both exact owned run roots are
    absent. Successful cleanup in those runs does not cover the P1/P2 paths.
- Other frozen checks have source and accepted evidence support: strict
  Dataset/route/settings/profile validation, existing production route use,
  missing-calibration INCONCLUSIVE, terminal cancellation after the ninth
  result, and source-free canonical output.
- A bounded fixture's eligible assertion is not a production finding by
  itself: the public entry requires `requireRepresentativeMinimum=true`, while
  the bounded fixture uses `false`. No concrete production qualification
  bypass was established; additional origin recognition is at most FOLLOW-UP.
- Historical original error: Attempt 1 remains immutable `PARTIAL` with
  `CS0246` from the missing `System.Diagnostics` import. Attempt 2's original
  error remains `none`; neither prior result is rewritten.
- `NOT RUN`: Verifier restore/build/selectors or other tests; Unity/MCP/Runtime;
  private or real Dataset, Assets/source/`.meta`; external Index, Full Rebuild,
  Forensic Capture, performance, other suites, full regression, AIServer
  Memory/Wiki, staging, commit, push, or protected-state cleanup.
- Remaining limits: generated validation only; Stage B remains
  `NOT AUTHORIZED`. No real Dataset qualification or 600s Full Rebuild claim
  follows from this review. Findings are static, not newly executed fixtures.
- Completed: TASK-034 Attempt 2 frozen-scope read-only review and report
  persistence; task remains unaccepted.
- Next actor: `User/Planner`.
- Next action: decide the disposition of P1-1 and P2-1. Planner recommends one
  coherent in-task repair covering both findings, followed only by original
  findings and immediate regression review. Do not start Attempt 3, modify
  source, or repeat validation until explicitly authorized.
- `next_handoff`:
  - owner: `User/Planner`;
  - action: authorize the bounded ownership/initiating-reason repair or record
    an explicit P2 deferral;
  - gate: P1-1 open; new repair and Stage B both `NOT AUTHORIZED`;
  - dispatch_status: `returned_to_user_planner`.

### Planner Authorization - Stage A findings repair Attempt 3 - 2026-09-16

- Decision: `AUTHORIZED` by the User as one coherent repair of P1-1 and P2-1
  within TASK-034, followed by automatic read-only finding-only recheck when
  the new Coder Result is stable and complete. All prior Results and the final
  frozen review remain immutable; this is not a new task or Stage B approval.
- Dispatch profile: `resdb.coder.deep`; execution mode: `subagent`; exact
  configuration: `gpt-5.6-sol` / `max`. Coder is the sole checkout writer.
- Starting identity: require branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, staging empty, and pre-edit source
  snapshot `0a01e273be8bef30d936dd9cb05975a583354efd014bb05442a9e141566297b7`.
  Use the existing wrapper identity mechanism once and preserve unrelated and
  protected dirty state; do not repeat a broad repository audit.
- Authorized changes: the projection execution coordinator, its shared
  calibration executor/owned-case helper and directly relevant deterministic
  fixtures in `RebuildProjectionExecution.cs`,
  `RebuildProjectionGateContractTests.cs`, and
  `RebuildProjectionExecutionContractTests.cs`. A directly necessary projection
  error/disposition DTO change in `RebuildProjectionGate.cs` is also permitted.
  Do not change generic lease semantics, other production routes or algorithms,
  admission, source/profile/settings bindings, Dataset schemas, publication,
  Source Epoch, Governor, SQLite, decision bands, or other task behavior.
- P1-1 repair: reject an existing calibration case/work directory before
  overwriting, acquiring/adopting it, or cleaning any contents. Final
  disposition absence must not imply directory ownership. Require positive
  current-invocation ownership before recursive case cleanup. Keep interrupted
  or historical cases intact; do not add a retry, stale-directory takeover,
  replacement scan, broad cleanup, or race-hardening refactor.
- P1-1 evidence: add deterministic cases for preexisting populated and empty
  calibration directories, including the no-final-disposition/interrupted
  condition. Prove rejection/no eligible report and preservation of sentinel
  bytes and directory contents. Also retain normal fresh-case cleanup coverage.
  All negative-test directories and sentinels must be newly generated under
  this wrapper's positively owned root; do not exercise existing real artifacts.
- P2-1 repair: when execution or cancellation is followed by cleanup failure,
  remain fail-closed and preserve both the initiating reason and cleanup
  failure in bounded source-free output. Do not expose raw exception messages,
  private paths, source content, or machine identity. Do not collapse the
  initiating cancellation/execution reason into the cleanup code.
- P2-1 evidence: inject deterministic combined execution+cleanup and
  cancellation+cleanup failures; assert no eligible report and exact preserved
  initiating and cleanup reasons. Retain existing standalone cleanup and final
  cancellation assertions without weakening them.
- Validation: after implementing both findings, run at most one primary wrapper
  `Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-execution
  -HardTimeoutSeconds 600`, then only on complete success run once
  `Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-input
  -HardTimeoutSeconds 600` for the shared executor's TASK-033/TASK-032 adjacency.
  Each wrapper uses its normal pinned locked restore, serial Release/win-x64
  build, canonical evidence, and owned cleanup. Record the exact new primary
  fixture count, TASK-033 `6/6`, and TASK-032 `3/3`; all build warnings/errors
  must be `0/0`. No third invocation, retry, other selector, or full regression.
- Keep total validation within `600s`; stop the attempt on the first restore,
  build, selector, evidence, ownership, cleanup, source/lock drift, or timeout
  failure and append immutable `PARTIAL` evidence. Routine in-scope development
  corrections before this validation chain need no additional task/dispatch.
- Append one immutable Attempt 3 Coder Result with exact changed files, fresh
  source snapshot, branch/HEAD, command exits/counts, evidence/cleanup, original
  errors, NOT RUN, remaining risks, and `next_handoff`.
- Stable PASS: parent automatically starts `resdb.verifier.deep` as a separate
  read-only `gpt-5.6-sol` / `max` subagent. Recheck only P1-1, P2-1 and immediate
  regression, using the new evidence without build/test reruns. Parent persists
  its consolidated report without a second code review. New findings or failed
  validation return to User/Planner; no automatic Attempt 4.
- Preserve all existing artifacts and protected state. Do not access private or
  real Dataset/Assets/source/`.meta`, query AIServer Memory/Wiki, launch or
  reconnect Unity/MCP/Runtime, deploy, start external Index/Full Rebuild/Forensic
  Capture, run performance or other suites, stage, commit, or push.
- Completed: repair authorization recorded.
- Next actor: `Coder`.
- Next action: execute the two-finding repair and one bounded validation chain.
- `next_handoff`: owner `resdb.coder.deep`; action repair P1-1/P2-1; gate
  Attempt 3 authorized, Stage B `NOT AUTHORIZED`; dispatch_status
  `authorized_for_subagent_spawn`.

### Coder Result - Stage A findings repair Attempt 3 - 2026-09-16

- Status: `PASS`; the authorized P1-1 calibration-case ownership repair and
  P2-1 initiating/cleanup-reason repair completed as one coherent change, and
  both bounded wrappers passed within the shared 600-second limit.
- Attempt identity and binding:
  - branch: `codex/resdb-development`;
  - HEAD: `285ce68ddcc7acf95a50c4b170de77d556188a16`;
  - staging: empty before implementation, throughout validation, and at final
    evidence inspection;
  - authorized pre-edit source snapshot SHA-256:
    `0a01e273be8bef30d936dd9cb05975a583354efd014bb05442a9e141566297b7`;
  - validated post-repair source snapshot SHA-256:
    `16f9231dc574af1e1c63d9005e6124fa30ea4431ad959ba9017e9b5985054cc8`;
  - nine-lock manifest SHA-256 remained
    `5cbb91990d4a0e98568349855b238195c593283980846b3781cd238753c5ca5d`;
  - repository identity remained
    `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`.
- Exact Attempt 3 changed files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionExecution.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionGateContractTests.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/RebuildProjectionExecutionContractTests.cs`;
  - this append-only Attempt 3 Coder Result in the task card.
- P1-1 repair:
  - the shared production-shaped calibration executor now rejects any existing
    case file or directory before creating or writing the case;
  - a fresh case receives a current-invocation ownership token, and recursive
    cleanup requires the exact token plus the existing bounded/reparse checks;
  - deterministic generated fixtures cover an empty interrupted case and a
    populated interrupted case without a final disposition. Both return
    `BLOCKED`, produce no eligible report, preserve the directory, and preserve
    exact sentinel bytes/content. The successful mixed-route fixture also
    asserts that every fresh calibration case was removed.
- P2-1 repair:
  - a blocked source-free execution disposition now records exact bounded
    `initiating_reason` and optional `cleanup_reason`; its primary `reason`
    remains the initiating reason, and `cleanup_reason` is permitted only with
    failed cleanup;
  - combined typed execution/cancellation plus calibration cleanup failure is
    carried structurally, without persisting exception messages, paths, source
    content, or machine identity;
  - deterministic combined execution+cleanup and cancellation+cleanup cases
    assert both exact reasons, `BLOCKED`, no report, and no authorization.
    Existing standalone transient-input cleanup and final-boundary cancellation
    assertions remain passing.
- Primary wrapper:
  - command: `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-execution -HardTimeoutSeconds 600`;
  - exit: `0`; validation run id: `20260916T103251611Z`;
  - pinned locked restore: `PASS`; serial `Release`/`win-x64
    --no-restore` build: `PASS`, warnings/errors `0/0`;
  - `focused-rebuild-projection-execution`: `6/6` generated fixtures passed;
  - canonical evidence:
    `.codex-artifacts/unityresdb-validation/evidence/project-service/20260916T103251611Z/result.json`;
    status: `success`; elapsed: `61639 ms`; original error: `none`;
    cleanup: `removed`; cleanup error: `none`; exact owned run root absent.
- Required adjacent wrapper:
  - command: `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-rebuild-projection-input -HardTimeoutSeconds 600`;
  - exit: `0`; validation run id: `20260916T103419334Z`;
  - pinned locked restore: `PASS`; serial `Release`/`win-x64
    --no-restore` build: `PASS`, warnings/errors `0/0`;
  - TASK-033 `focused-rebuild-projection-input`: `6/6`; adjacent TASK-032
    `focused-rebuild-projection-gate`: `3/3`;
  - canonical evidence:
    `.codex-artifacts/unityresdb-validation/evidence/project-service/20260916T103419334Z/result.json`;
    status: `success`; elapsed: `32644 ms`; original error: `none`;
    cleanup: `removed`; cleanup error: `none`; exact owned run root absent.
- Integrity and budget: both wrappers retained the same validated source
  snapshot, all wrapper source/lock checks passed, final source and lock digests
  matched their recorded values, and no source or lock drift occurred. Combined
  canonical wrapper elapsed time was `94283 ms`, below `600000 ms`.
- Original errors: `none` in Attempt 3. Attempt 1's immutable `CS0246` and the
  Attempt 2 frozen Verifier findings remain unchanged as historical evidence.
- `NOT RUN`: any retry or third wrapper; private or real Dataset and its
  Assets/Packages/source/`.meta` content; Stage B; Unity/MCP/Runtime; deploy;
  external Index; Full Rebuild; Forensic Capture; performance or race-stress
  matrices; other suites; full regression; AIServer Memory/Wiki; staging;
  commit; push; historical/protected-state cleanup or change.
- Remaining risk: validation remains bounded generated-fixture evidence. No
  claim is made for a private/real Dataset, concurrent external case creation,
  Stage B, external indexing, or the 10-minute Full Rebuild target; those stay
  separately gated and unvalidated.
- Completed: P1-1 and P2-1 repair plus the authorized primary and adjacent
  validation chain.
- Next actor: parent, then `resdb.verifier.deep`.
- Next action: automatically start one separate read-only finding-only recheck
  of P1-1, P2-1, and their immediate regression against this stable snapshot
  and accepted evidence, without rerunning build or tests.
- `next_handoff`: owner `parent`; action dispatch automatic read-only Verifier
  recheck; gate Stage B remains `NOT AUTHORIZED`; dispatch_status
  `ready_for_verifier_recheck`.

### Planner Handoff - Stage A findings repair Attempt 3 recheck - 2026-09-16

- Status: `REVIEW`. Attempt 3 is admitted as the stable Coder repair snapshot;
  this handoff is not an acceptance verdict. All earlier attempts and the
  frozen review remain immutable.
- Review binding: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, staging empty, source snapshot
  `16f9231dc574af1e1c63d9005e6124fa30ea4431ad959ba9017e9b5985054cc8`,
  lock-manifest digest
  `5cbb91990d4a0e98568349855b238195c593283980846b3781cd238753c5ca5d`,
  repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`.
- Accepted Coder evidence: primary run `20260916T103251611Z`, status
  `success`, Release warnings/errors `0/0`, TASK-034 fixtures `6/6`, original
  error `none`, cleanup `removed`; adjacent run `20260916T103419334Z`, status
  `success`, Release warnings/errors `0/0`, TASK-033 `6/6`, TASK-032 `3/3`,
  original error `none`, cleanup `removed`. Both exact owned run roots are
  absent; combined canonical wrapper elapsed is `94283 ms`.
- Recheck only P1-1 and P2-1 plus their immediate regression. For P1-1, verify
  that an existing empty or populated calibration case is rejected before any
  mutation/adoption/cleanup, sentinel data is preserved, and only a positively
  owned fresh case can be recursively cleaned. For P2-1, verify that combined
  execution/cancellation and cleanup failures persist bounded source-free
  initiating and cleanup reasons separately, remain fail-closed, and cannot
  publish an eligible report. Confirm nearby fresh-case cleanup, standalone
  cleanup failure, and final cancellation behavior were not weakened.
- Use the stable Attempt 3 evidence. Do not rerun restore, build, selectors, or
  other tests unless an exact binding mismatch prevents review; if so return
  `BLOCKED` rather than generating replacement evidence. Do not expand into a
  new frozen-scope audit or promote theoretical hardening to a blocker.
- Verifier is strictly read-only: do not modify source, tests, task card,
  evidence, configuration, locks, staging, commits, or protected state; do not
  dispatch Coder. Return one consolidated PASS/FAIL/BLOCKED report to the
  parent with finding closure, exact binding, original errors, NOT RUN, and
  remaining risk. Parent alone persists the report.
- Stage B, private/real Dataset, Assets/Packages/source/`.meta`, Unity/MCP,
  Runtime/deploy, external Index, Full Rebuild, Forensic Capture, performance,
  other suites, full regression, AIServer Memory/Wiki, commit, and push remain
  `NOT AUTHORIZED` or `NOT RUN`.
- Dispatch profile: `resdb.verifier.deep`; execution mode: `subagent`; exact
  configuration: `gpt-5.6-sol` / `max`; dispatch status:
  `authorized_for_subagent_spawn`.

### Verifier Result - Stage A findings repair Attempt 3 recheck - 2026-09-16

- Verdict: `PASS`. P1-1 and P2-1 are closed on the frozen Attempt 3 snapshot;
  no directly caused immediate regression found. This was a read-only
  finding-only recheck, not a new full frozen-scope audit or test run.
- P1-1 closure: the shared calibration executor rejects an existing empty or
  populated case before lease creation or mutation. Recursive cleanup requires
  a fresh current-invocation ownership token. Generated fixtures prove
  preservation of sentinel bytes and contents; the successful fresh-case
  fixture proves normal case removal. Reviewed locations:
  `RebuildProjectionGateContractTests.cs:372` and
  `RebuildProjectionExecutionContractTests.cs:267`.
- P2-1 closure: combined execution or cancellation plus cleanup failure
  persists separate bounded initiating and cleanup reasons and remains
  `BLOCKED`, with no report or authorization. Standalone cleanup failure and
  terminal cancellation assertions remain. Reviewed locations:
  `RebuildProjectionExecution.cs:371` and
  `RebuildProjectionExecutionContractTests.cs:322`.
- Those source locations are under
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`.
- Verifier independently matched branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`, empty staging, source snapshot
  `16f9231dc574af1e1c63d9005e6124fa30ea4431ad959ba9017e9b5985054cc8`,
  nine-lock manifest
  `5cbb91990d4a0e98568349855b238195c593283980846b3781cd238753c5ca5d`,
  and repository identity
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`.
- Accepted primary evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20260916T103251611Z/result.json`
  records `success`, TASK-034 `6/6`. Accepted adjacent evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/20260916T103419334Z/result.json`
  records `success`, TASK-033 `6/6`, TASK-032 `3/3`. Both report original error
  `none`, cleanup `removed`, and absent exact owned run roots. Release build
  warnings/errors `0/0` are accepted from Coder's stable Result, not a rerun.
- Historical error: Attempt 1's original `CS0246` remains unchanged. Attempt 3
  has no original error; earlier immutable attempts and review are preserved.
- `NOT RUN`: Verifier restore/build/selectors; Unity/MCP/Runtime; private or
  real Dataset and source; external Index, Full Rebuild, performance, other
  suites, full regression, staging, commit, or push.
- Remaining risk: generated-fixture-only evidence; external concurrency and
  the real Dataset/Stage B behavior remain untested. Stage B is
  `NOT AUTHORIZED` and no Full Rebuild timing claim is made.
- Completed: TASK-034 Stage A execution closure and P1-1/P2-1 finding-only
  repair recheck accepted. No further current-review work is required.
- Next actor: `User/Planner`.
- Next action: decide the separate Stage B scope and explicit authorization
  before any private Dataset read or performance operation. Do not infer a
  Runtime deployment, index, commit, or push authorization from this PASS.
- `next_handoff`:
  - owner: `User/Planner`;
  - action: align Stage B independently;
  - gate: Stage B `NOT AUTHORIZED`;
  - dispatch_status: `review_closed`.
