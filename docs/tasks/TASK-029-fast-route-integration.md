# TASK-029: Integrate Fast Worker production routes

## Status

DONE

- Parent task: `TASK-028`
- Depends on: `TASK-024`, `TASK-025`, `TASK-027`, `TASK-028`
- Roadmap capability: `Source Epoch Convergence`, production-shaped Fast route
  integration

## Execution Profiles

- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this is one bounded vertical slice across the Worker
  session boundary, existing route ownership, SQLite provisional state, and
  terminal cleanup. It must preserve cross-module identity and failure
  semantics, so standard reasoning is not sufficient.

## Objective

Replace TASK-028's test-only Source Epoch Worker session with one concrete
internal production-shaped session/factory that executes the existing Worker
routes for a small generated mixed workload. The session must use the existing
identity-only, ordinary-YAML, and large-YAML/v4 reader/parser/route paths and
must keep the Fast handoff, Source Epoch proof, receipt, publication gate, and
v3 compatibility boundaries unchanged.

This task also closes the lifecycle gap exposed by TASK-028: cleanup or
disposal failures must never replace an already determined `failed` or
`cancelled` terminal result. If owned termination or evidence completeness
cannot be proved, the result must be the frozen `blocked` outcome and the
previous active generation must remain untouched.

## Frozen Design

### Production-shaped session

- Add the narrowest concrete `ISourceEpochWorkerSession` and factory in the
  existing Project Service/Worker implementation boundary. The focused tests
  must invoke that implementation, not a test-only session that reconstructs
  Facts, identities, or route outcomes.
- Reuse the existing `IndexWorkerRuntime` route ownership and its production
  reader/parser boundaries for:
  - identity-only resources;
  - ordinary YAML resources;
  - large YAML/v4 resources.
- The generated fixture workload must pass through those routes and the
  existing single-Writer Aggregator boundary. It may not synthesize final
  Facts or bypass route execution merely to satisfy assertions.
- Preserve the existing classification policy, strong identities, Evidence,
  attempts, bounded queue/backpressure, one Writer, and one Worker ownership
  chain. Do not introduce a parallel route or second publication owner.

### Terminal result and cleanup

- Preserve the initiating terminal outcome and reason for ordinary
  `failed`/`cancelled` paths even when disposal, marker handling, ownership
  checks, or deletion cleanup reports an error.
- Cleanup is restricted to positively owned staging and must run at most once
  per owned resource. A cleanup error must be represented in bounded evidence
  without silently converting a failure into success.
- Return `blocked` only when the implementation cannot prove owned termination
  or required evidence completeness. A blocked result has no proof, no
  publication authority, and does not retire the prior active generation.
- Inject deterministic failures for session disposal, marker ownership, and
  owned-delete cleanup. Each fixture must assert the terminal outcome/reason,
  proof absence, prior-generation preservation, and final owned-state result.
- Cancellation and route/Manifest/Inventory failures remain distinguishable;
  cleanup must not mask their initiating reason unless the frozen `blocked`
  condition is reached.

### Compatibility and handoff boundaries

- Keep `resdb-index-worker-request-v3`, the Fast handoff schema, Source Epoch
  proof, epoch receipt, publication gate, and existing recovery identities
  unchanged except for the narrow adapter/lifecycle hooks required here.
- Do not activate a user-facing Fast command or emit the Fast handoff from a
  Window, CLI, MCP, external request, or automatic-maintenance path.
- Do not change the existing legacy/full or incremental route behavior.

## Scope

- The existing Project Service/Worker implementation modules containing
  `IndexWorkerRuntime`, the Fast Worker gate, route adapters, and lifecycle
  cleanup; add only narrowly named adapter or helper files where necessary.
- Existing Aggregator command boundaries only when required to preserve the
  single-Writer transactional lifecycle.
- One focused generated fixture suite and one dispatch selector named
  `focused-fast-route-integration`.
- Directly affected generic contract documentation only if a new lifecycle
  outcome or adapter identity must be recorded.
- Do not rewrite the reusable Source Epoch kernel or redesign
  `fast-full-rebuild-v1`.

## Constraints

- Use generic library wording. Do not record consumer names, private project
  paths, source names/content, machine identifiers, process IDs, or session
  identifiers.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it.
- Do not launch Unity, create a Unity project, start a background Unity
  validation process, or use, reconnect, or reconfigure Unity MCP. Notify the
  User if an unexpected Unity prerequisite appears.
- Use only small generated resources under one positively owned validation root.
  Do not enumerate or read Fixture, representative, external, or other real
  project resources.
- Do not deploy Runtime, issue an external index command, run Full Rebuild or
  Forensic Capture, activate a Window/CLI/MCP command, or run automatic
  maintenance.
- Preserve v3 compatibility, old-generation read-only compatibility, one
  Worker, one Writer, bounded queue/backpressure, atomic publication,
  rollback, and cleanup contracts.
- Do not add polling, unbounded waits, automatic retries, a whole-scope dirty
  fallback, synthetic production Facts, or hidden behavior degradation.
- Do not stage, commit, or push. Preserve all existing local-only, Fixture,
  package/settings/bootstrap, generated-evidence, historical task-card, and
  unrelated dirty state. Do not alter TASK-028 except for an explicitly
  requested append-only planner note.

## Non-goals

- Exposing or activating `fast_full_rebuild_v1` for users.
- Changing legacy/full or incremental execution, Parser/Worker concurrency,
  classification policy, or route performance.
- Finalizing user-facing Fast result fields, projection thresholds, migration,
  or production `epoch_convergence` availability.
- Runtime deployment, Unity/MCP validation, real-resource testing, a real
  Full Rebuild, performance acceptance, full regression, or release work.
- Fixing unrelated TASK-028 evidence or creating a second cleanup-only task.

## Acceptance Criteria

- [ ] The focused suite constructs the concrete production-shaped session and
  factory; no test-only session supplies the route results.
- [ ] A generated mixed workload exercises identity-only, ordinary YAML, and
  large YAML/v4 through the existing `IndexWorkerRuntime` reader/parser/route
  boundaries and the single-Writer Aggregator.
- [ ] Route output, identities, Facts, edges, Evidence, attempts, and catalog
  contributions are produced by the existing route owners and remain
  provisional until the existing Source Epoch proof/publication gate.
- [ ] A successful generated run produces one valid convergence proof, one
  matching bounded receipt, one valid candidate, and exactly one publication
  through the existing gate; no user-facing entry is activated.
- [ ] Injected route/Manifest/Inventory failure and cancellation preserve their
  distinct terminal reason, leave no proof, preserve the prior generation, and
  clean only positively owned state.
- [ ] Injected `DisposeAsync`, marker-ownership, and owned-delete failures do
  not overwrite an already determined `failed` or `cancelled` result.
- [ ] When termination or evidence cannot be proven, the result is explicitly
  `blocked`, carries no proof/publication authority, and preserves the prior
  active generation.
- [ ] Cleanup/disposal is bounded, idempotent for owned resources, and leaves
  no owned staging or live route/Writer state after each fixture.
- [ ] Existing v3 compatibility and the non-publication boundary remain
  source-bound and unchanged.
- [ ] The affected Release build and the single
  `focused-fast-route-integration` selector pass with no warning or error.

## Verification

- Use one fresh owned validation run and the pinned locked toolchain.
- Run one locked-mode restore only when required for that isolated run, then
  one `Release`/`win-x64` build with `--no-restore`, one MSBuild node, build
  parallelism disabled, and shared compilation disabled.
- Run exactly one `focused-fast-route-integration` selector against the
  source-bound build. Stop on the first restore, build, selector, ownership,
  or cleanup failure; do not retry automatically.
- The selector may contain only the generated production-route and adjacent
  cleanup-result fixtures required by this card. Do not dispatch the old
  synthetic `focused-source-epoch-worker-gate` suite as a substitute.
- Expected duration: `<= 10 minutes`; stop and notify the User at the bound.
- Do not run Unity/MCP, Runtime deployment, real resources, Full Rebuild,
  performance matrices, other suites, or full regression by default.

## Result

Coder and Verifier append concise changed-file, verification, original-error,
and remaining-risk results here. Results must bind to the stable source
snapshot and must not include private machine, project, process, or session
identifiers.

## Next

- Actor: Coder (`resdb.coder.deep`)
- Action: Read this card, implement only the frozen production-route and
  cleanup-result slice, run the single bounded verification chain, append an
  immutable Coder Result, and hand the stable snapshot directly to
  `resdb.verifier.deep` without staging, committing, or pushing.

### Coder Result - attempt 1 - 2026-09-11T10:56:33Z

- Status: `PARTIAL`.
- Source base and current HEAD:
  `b5931230c11314bf40dbee836357443042f08651` on
  `codex/resdb-development`.
- Attempt 1 task-card digest before this append:
  `sha256:8d3ab13a73e591cca77196cf9dc59a0cf7c65a601585c7ff2703ada0ee2f9d90`.
- Validation source snapshot:
  `sha256:8a49fd6f2810fc3f7db1f44713588c132c60c7fc99a69b55031815f537e72bf4`.
- Canonical nine-lock-set digest before and after validation:
  `sha256:794179da4b3f5c4d1b6996d1338072994a68d515b0dd5fbe3287d33ac4bb67f9`.
- Changed files for this slice:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerDocumentRangeV4.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerProductionRoutes.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionManifestScanner.Path.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerCandidateStorage.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGate.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGateContractTests.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastRouteIntegrationContractTests.cs`;
  - `docs/contracts/fast-full-rebuild-v1.md`.
- Implemented snapshot: one concrete internal production session/factory owns a
  job-local Watcher, zero-content Inventory, production Manifest scan, the
  existing identity-only, ordinary YAML, and large YAML/v4 route owners, and
  one bounded Aggregator Writer. The focused fixture supplies generated files
  and does not construct production Facts or route results.
- Lifecycle snapshot: candidate completion remains provisional until proof;
  session disposal and strict owned-staging verification precede receipt and
  publication. Failed/cancelled results retain their initiating reason across
  injected disposal, marker-ownership, and owned-delete errors. Unproven
  successful termination or ownership becomes `blocked`; cleanup evidence is
  bounded and candidate enumeration has a hard entry limit.
- Static focused checks: runner PowerShell AST `PASS`; scoped
  `git diff --check` `PASS`; generic disclosure scan `PASS`; focused-fixture
  synthetic-production-Fact scan `PASS`.
- Bounded command:
  `Run-Contract-Tests.ps1 -Selector focused-fast-route-integration -RunId task029-attempt1-20260911T105607Z -HardTimeoutSeconds 300`.
- Command exit code: `1`.
- Restore: `PASS`; exactly one pinned locked-mode restore ran, and the lock set
  remained unchanged.
- Release/win-x64 build: `PASS`; it ran once with `--no-restore`, emitted no
  warning or error, and completed in about 17 seconds.
- Focused selector: `FAIL`, `3/4`; it ran exactly once and was not retried.
- Original focused failure:
  `mixed_generated_workload_uses_production_routes_and_single_writer` returned
  `System.InvalidOperationException: The production session did not complete a candidate.`
- Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task029-attempt1-20260911T105607Z/result.json`
  reports `status=failure`, `elapsed_milliseconds=25562`, the same source
  snapshot, the original failure above, and `cleanup_outcome=removed`; the
  owned run directory no longer exists.
- Protected state: preserved. HEAD did not move and staging remained empty; no
  protected, Fixture, generated-evidence, historical-card, or unrelated state
  was staged, reverted, cleaned, or recursively inspected.
- `NOT RUN`: any retry, other selector or suite, full regression, Unity, Unity
  MCP, Runtime deployment, real or representative resources, external index,
  Full Rebuild, performance matrix, AIServer query, commit, and push.
- Remaining risk: the build is clean and the three adjacent terminal/cleanup
  fixtures pass, but the mixed production-route fixture terminates before a
  completed candidate is observable. Its current assertion ordering hides the
  underlying gate outcome/reason, so the production mixed-route acceptance is
  not established and this snapshot is not Verifier-ready.
- Next actor: User/Planner.
- Next action: review the single first-run focused failure and decide whether
  to authorize one bounded diagnostic/semantic repair attempt. No automatic
  retry or additional edit is permitted under Attempt 1.

### Planner Disposition - attempt 2 - 2026-09-14

- Decision: `AUTHORIZED` as one bounded two-phase diagnostic/semantic attempt.
  Attempt 1 remains an immutable valid `PARTIAL`: the locked restore and clean
  Release build passed, three adjacent cleanup/lifecycle fixtures passed, and
  only the mixed production-route success path failed.
- The observed `Candidate == null` is a downstream symptom, not an accepted
  root cause. The fixture currently dereferences `session.Candidate` before it
  validates or reports the returned gate outcome and reason, so a speculative
  production change is not authorized.
- Phase A is diagnostic only:
  - change only the mixed fixture's failure ordering and bounded diagnostics so
    it first preserves and reports the gate outcome/reason, publication state,
    epoch outcome/reason when present, completed production-route observations,
    candidate state, and cleanup failure codes;
  - keep diagnostics generic and bounded, with no source path/content, private
    identity, raw event list, or machine/process/session data;
  - do not remove, weaken, or bypass the existing Candidate, route-owner,
    single-Writer, proof, receipt, publication, and cleanup assertions;
  - build the affected source once and invoke only
    `focused-fast-route-integration` once to capture the first underlying
    terminal reason. This invocation is deliberate diagnostic evidence, not a
    passing acceptance run or an automatic retry.
- Phase B is permitted only if Phase A exposes one deterministic cause inside
  this card's frozen mixed production-route path. Repair only that proven cause
  in the concrete production session/route/gate or, if the generated fixture
  is demonstrably outside the frozen input contract, correct only that fixture
  input. A fixture correction must still execute all three existing production
  routes and may not synthesize Facts or route results.
- If Phase A exposes an out-of-scope defect, multiple independent causes,
  nondeterminism, an environment/runtime prerequisite, or no actionable
  terminal reason, stop and report `PARTIAL`; do not enter Phase B or broaden
  the task.
- After exactly one in-scope semantic repair, rebuild once with `--no-restore`
  and invoke `focused-fast-route-integration` once as the final Attempt 2
  evidence. All four fixtures must pass, including the three already passing
  lifecycle/cleanup cases. Stop on the first Phase B build or selector failure;
  no third invocation or further repair is authorized.
- Attempt 2 may use at most one fresh owned validation root and one pinned
  locked-mode restore when required. Its total hard bound remains 10 minutes.
  Preserve the lock set and clean the exact owned run under the existing
  ownership rules.
- All original exclusions remain: no other selector or suite, full regression,
  Unity/MCP, Runtime deployment, real or representative resources, external
  index, Full Rebuild, performance matrix, AIServer query, staging, commit, or
  push.
- Do not hand the snapshot to Verifier unless the Phase B build is clean and
  the final source-bound focused selector is `4/4`. Append one immutable Coder
  Result containing both phase outcomes and the original underlying error.
- Next actor: Coder (`resdb.coder.deep`).
- Next action: execute only this capped Attempt 2 and return the stable result
  to the User/Planner, or directly to `resdb.verifier.deep` only after the
  final `4/4` acceptance evidence exists.

### Coder Result - attempt 2 - 2026-09-14T02:29:53Z

- Status: `PARTIAL`.
- Source base and current HEAD:
  `b5931230c11314bf40dbee836357443042f08651` on
  `codex/resdb-development`; staging remained empty.
- Attempt 2 task-card digest before this append:
  `sha256:c98c1ea40581293f08a1c72bdd9bd0dbac52f30b046562a3540c38ae09cd9fca`.
- Phase A diagnostic source snapshot:
  `sha256:db6ae48e78016e08a8b793467a1f183baa9645f3b6af95d3d5e837bc1979e201`.
- Phase B final source snapshot:
  `sha256:c6687f66e56a6f4285be7e46558302b5049689779e7374a7f4acfa8d3dab9752`.
- Canonical nine-lock-set digest remained unchanged:
  `sha256:794179da4b3f5c4d1b6996d1338072994a68d515b0dd5fbe3287d33ac4bb67f9`.
- Changed file for Attempt 2:
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastRouteIntegrationContractTests.cs`.
- Phase A changed only the mixed fixture's failure ordering and bounded
  diagnostics. It now reports gate and epoch outcome/reason, publication and
  recovery state, fixed production-route owner counts, candidate
  state/presence, and cleanup failure codes before dereferencing the candidate.
  It retains the existing candidate, route, single-Writer, proof, receipt,
  publication, database, and cleanup assertions.
- One pinned locked-mode restore: `PASS` in about 4.9 seconds. Lock digests and
  the Phase A source snapshot remained stable.
- Phase A `Release`/`win-x64` `--no-restore` build: `PASS` in about 18.2
  seconds with zero warnings and zero errors.
- Phase A `focused-fast-route-integration`: exit code `1`, `3/4`, in about
  3.6 seconds. The bounded terminal diagnostic was
  `gate=failed/source_epoch_route_failure`, `published=false`,
  `recovered=false`, `epoch=failed/source_epoch_route_failure`, completed
  owners `identity=0, ordinary=0, large_v4=0, other=0`, candidate
  `aborted/absent`, and no cleanup failure code.
- Static correlation exposed one deterministic fixture-input cause inside the
  frozen mixed route: the first sorted route was ordinary YAML, while its
  generated source used the custom `!u!` handle without the required `%TAG
  !u!` declaration. Adjacent valid production-route fixtures use the complete
  directive envelope. Phase B made exactly one input repair by adding that
  declaration; no production implementation changed.
- Phase B `Release`/`win-x64` `--no-restore` rebuild: `PASS` in about 16.4
  seconds with zero warnings and zero errors. Lock digests and the Phase B
  source snapshot remained stable.
- Phase B `focused-fast-route-integration`: exit code `1`, `3/4`, in about
  10.0 seconds. The original final error was
  `ProjectServiceContractException: The pinned v4 attempt summary is
  inconsistent.` It occurred when the unchanged assertion read
  `SourceEpochProductionWorkerSession.V4Summary`; the three adjacent
  lifecycle/cleanup fixtures remained passing.
- The two-phase attempt used one owned validation run. Canonical evidence is
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task029-attempt2-20260914T022103Z/result.json`;
  it records `status=failure`, the Phase B source snapshot, the original final
  error, and `cleanup_outcome=removed`. The owned run directory no longer
  exists and evidence publication reported no error.
- Scoped `git diff --check`: `PASS`. Protected and unrelated dirty state was
  preserved; no file was staged, reverted, cleaned, committed, or pushed.
- `NOT RUN`: a third selector invocation, any second Phase B repair, other
  selector or suite, full regression, Unity, Unity MCP, Runtime deployment,
  real or representative resources, external index, Full Rebuild, performance
  matrix, AIServer query, commit, and push.
- Remaining risk: the ordinary production route now advances beyond the Phase
  A failure, but the mixed production-route acceptance remains unestablished
  because the pinned v4 summary rejects its resulting counters. The capped
  authorization permits no further diagnosis, edit, or invocation in this
  attempt.
- Next actor: User/Planner.
- Next action: review the single Phase B failure and decide whether to authorize
  a separate bounded finding repair. This snapshot is not Verifier-ready.

### Planner Authorization - attempt 3 - 2026-09-14

- User decision: `AUTHORIZED` for one narrow finding repair. Attempt 2 remains
  an immutable `PARTIAL`; its Phase A diagnostic and Phase B YAML fixture-input
  repair are accepted as valid evidence and must not be rewritten or rerun.
- Static root cause: the production Fast session places detailed v4 receipts in
  a directory named `v4-attempt-receipts`, while the existing shared v4 summary
  contract accepts only a canonical job-bound directory named
  `<job-id>.v4-attempts`. The three production routes, candidate completion,
  and publication have already succeeded before the summary self-validation
  rejects this integration-specific directory name.
- Repair only the receipt-root construction in the concrete production Fast
  session so the directory remains below the positively owned candidate root
  and uses the existing canonical `<job-id>.v4-attempts` naming contract. Reuse
  the already validated handoff/job identity and existing ownership checks.
- Do not relax, special-case, or change
  `IndexWorkerV4AttemptSummary.Validate`, `IsReceiptDirectoryName`, count/digest
  invariants, receipt schemas, or the legacy Worker receipt location. Do not
  redesign the Fast session, production routes, candidate/publication gate, or
  the YAML fixture envelope.
- Add only the immediately adjacent focused assertion needed to prove that the
  production Fast session reports the canonical receipt directory and the
  existing expected v4 summary counters. Preserve every current mixed-route,
  single-Writer, proof, receipt, publication, and cleanup assertion.
- Execute one fresh bounded validation chain: at most one pinned locked-mode
  restore if the isolated run requires it, one `Release`/`win-x64`
  `--no-restore` build, then exactly one `focused-fast-route-integration`
  invocation. The final result must be `4/4`; stop on the first failure and do
  not retry or apply another repair automatically.
- The total hard bound remains 10 minutes. All original exclusions remain: no
  other suite or full regression, Unity/MCP, Runtime deployment,
  real or representative resources, external index, Full Rebuild, performance
  work, AIServer query, staging, commit, or push.
- Append an immutable Attempt 3 Coder Result with the source snapshot, exact
  verification outcome, original error (or `none`), cleanup result, and
  remaining risk. Hand the stable snapshot to `resdb.verifier.deep` only if the
  build is clean and the focused selector is `4/4`.
- Next actor: Coder (`resdb.coder.deep`).
- Next action: implement and validate only this canonical v4 receipt-root
  repair; otherwise stop and return the first failure to User/Planner.

### Coder Result - attempt 3 - 2026-09-14T02:42:03Z

- Status: `COMPLETE`.
- Source base and current HEAD:
  `b5931230c11314bf40dbee836357443042f08651` on
  `codex/resdb-development`; staging remained empty.
- Attempt 3 task-card digest before this append:
  `sha256:029d9e1b7df974b59a201f53102524036bfa06bbf7d925aa6ab4dd3d43186d3a`.
- Validation source snapshot:
  `sha256:6b2a4e6c4958f96eafe19789fbe8ffed2103dcbef2d4d880cf1eb303f1f43b73`.
- Canonical nine-lock-set digest remained unchanged:
  `sha256:794179da4b3f5c4d1b6996d1338072994a68d515b0dd5fbe3287d33ac4bb67f9`.
- Changed files for Attempt 3:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastRouteIntegrationContractTests.cs`.
- The concrete production Fast session now places its detailed v4 receipts at
  `<candidate-root>/<job-id>.v4-attempts`. The job identity was already
  validated by the Fast handoff, the receipt store retains its existing owned
  path assertion, and deletion remains behind the candidate-root ownership
  verification.
- The adjacent mixed-route assertion now proves that the validated v4 summary
  reports exactly `<job-id>.v4-attempts` while retaining the existing route,
  count, digest, single-Writer, proof, publication, database, and cleanup
  assertions.
- Bounded command:
  `Run-Contract-Tests.ps1 -Selector focused-fast-route-integration -RunId task029-attempt3-20260914T024300Z -HardTimeoutSeconds 300`.
- Command exit code: `0`.
- Pinned locked-mode restore: `PASS`; exactly one restore ran and the lock set
  remained unchanged.
- `Release`/`win-x64` `--no-restore` build: `PASS`; exactly one build ran with
  zero warnings and zero errors.
- `focused-fast-route-integration`: `PASS`, `4/4`; exactly one selector
  invocation ran. Original error: `none`.
- Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task029-attempt3-20260914T024300Z/result.json`
  records `status=success`, the same source snapshot, `4/4`,
  `elapsed_milliseconds=30810`, and `cleanup_outcome=removed`. Evidence
  publication reported no error and the owned run directory no longer exists.
- Scoped `git diff --check`: `PASS`. Protected and unrelated dirty state was
  preserved; no file was staged, reverted, cleaned, committed, or pushed.
- `NOT RUN`: any retry, other selector or suite, full regression, Unity, Unity
  MCP, Runtime deployment, real or representative resources, external index,
  Full Rebuild, performance work, AIServer query, commit, and push.
- Remaining risk: acceptance is limited to the source-bound focused Fast route
  integration suite. Broader regression and runtime deployment remain outside
  this task and are not implied by this result.
- Next actor: Verifier (`resdb.verifier.deep`).
- Next action: perform a read-only frozen-scope review of TASK-029 and its
  source-bound Attempt 3 evidence, including the original cleanup-result and
  mixed production-route assertions.

### Verifier Result - Attempt 3 - 2026-09-14

- Verdict: `PASS`; no blocker and no new finding in the frozen scope.
- Evidence binding: branch `codex/resdb-development`, reviewed HEAD
  `b5931230c11314bf40dbee836357443042f08651`, source snapshot
  `sha256:6b2a4e6c4958f96eafe19789fbe8ffed2103dcbef2d4d880cf1eb303f1f43b73`.
- Canonical evidence is
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task029-attempt3-20260914T024300Z/result.json`;
  it reports `status=success`, focused `4/4`, `original_error=none`, and
  `cleanup_outcome=removed`. The nine lock digests remained unchanged and
  staging was empty.
- Review confirmed the concrete production-shaped session/factory, the
  identity-only, ordinary-YAML, and large-YAML/v4 route owners, one Writer,
  the mixed generated workload, the canonical v4 receipt-root repair,
  proof/receipt/publication ordering, and fail-closed cleanup behavior. No
  adjacent regression was found.
- NOT RUN by scope: other suites/full regression, Unity/MCP, Runtime
  deployment, real or representative resources, external index, Full Rebuild,
  performance validation, commit, and push.
- Verifier did not modify source, task history, evidence, or Git state.

### Planner Closure - 2026-09-14

- Closure decision: `PASS`; TASK-029 is `DONE` for the bounded
  production-shaped Fast route integration slice.
- Attempt 1 and Attempt 2 remain immutable historical `PARTIAL` evidence;
  Attempt 3 closes the canonical v4 receipt-root finding and satisfies the
  frozen acceptance criteria with the source-bound `4/4` result.
- No commit, staging, or push is performed by this closure. Persistence of the
  implementation and task card remains a separate User-authorized Git action.
- Remaining work is outside TASK-029: user-facing Fast activation, Runtime or
  Unity validation, real-resource behavior, performance acceptance, broader
  regression, and release acceptance.
- Next actor: User/Planner.
- Next action: decide whether to persist this completed slice, then align the
  next bounded roadmap task without rerunning the focused suite by default.
