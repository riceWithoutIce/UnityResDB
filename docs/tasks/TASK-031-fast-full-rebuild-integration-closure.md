# TASK-031: Fast Full Rebuild Integration Closure

## Status

DONE

- Depends on: `TASK-029`, `TASK-030`
- Related contracts: `fast-full-rebuild-v1`, Source Epoch, Evidence schema
- Roadmap capability: `Fast Full Rebuild Integration Closure`
- Verification required: `yes`
- Coder profile: `resdb.coder.deep`
- Verifier profile: `resdb.verifier.deep`
- Active actor: none
- Active writer: none

## Objective

Prove one complete internal Fast Full Rebuild execution chain using the
production-shaped route session from TASK-029 and the process-level capacity
Governor from TASK-030. The chain must bind the Fast handoff, Source Epoch,
all source routes, candidate validation, Evidence transition, single-Writer
publication, and old-generation continuity in one executable orchestration.

This is one coherent vertical slice. Do not split it into one task per route,
schema, or failure case, and do not treat the focused synthetic run as a
user-facing Fast activation or a performance acceptance run.

## Frozen Design

### Internal Fast orchestration

- Add or complete the narrowest internal coordinator/session entry that binds
  `fast_full_rebuild_v1`, the canonical
  `resdb-index-worker-fast-handoff-v1`, the existing v3 request/Manifest
  semantics, scope/configuration, capacity profile, Source Epoch, and target
  generation before work begins.
- Start the job-local Watcher before the zero-content initial Inventory. Build
  the candidate only after the frozen binding and Governor admission are
  established.
- Route a small generated mixed workload through the existing production route
  owners for identity-only, ordinary YAML, and large YAML/v4 resources. The
  large YAML/v4 case remains a generated route invocation; this task does not
  redesign or benchmark the v4 algorithm.
- Keep one Worker, one SQLite Writer, bounded FactBatch/backpressure, and one
  publication owner. Facts remain provisional until source/meta validation,
  Source Epoch convergence, candidate validation, and publication checks pass.
- Close Watcher, route, Writer, and Governor leases before writing the
  `resdb-source-epoch-worker-receipt-v1` receipt. Publication must reread and
  revalidate the handoff, receipt, proof, cancellation state, candidate
  identity, and owned staging boundary before the atomic generation switch.

### Evidence and generation transition

- The generated candidate uses the current Fast Evidence kinds and must not
  mix old and new Evidence records in one generation.
- Start with a valid generated prior generation and prove it remains readable
  during replacement and unchanged after any failed or cancelled attempt.
- A successful run has exactly one matching proof, receipt, candidate,
  publication marker, active-generation pointer, and database identity.
- A missing, malformed, replaced, or mismatched handoff/receipt/proof/candidate
  is fail-closed and cannot grant publication authority.
- Fast and Forensic identities remain separate. The internal path must never
  silently fall back to `forensic_capture_v1`.

### Failure and recovery coverage

Within the same focused suite, use deterministic generated boundaries for:

- successful mixed-route publication;
- source/configuration drift, Watcher overflow, or bounded non-convergence;
- cancellation and capacity rejection during admission or route work;
- route/Manifest/Inventory failure;
- evidence, receipt, or candidate identity mismatch;
- Writer/publication failure and cleanup/disposal uncertainty;
- recovery or terminal handling with the prior generation preserved.

Each failure must retain its initiating reason, publish no partial Facts, leave
no unowned staging or live Worker/Writer state, and expose bounded cleanup or
Governor telemetry. Do not reproduce every existing unit-contract case; cover
only the combinations needed to prove this orchestration boundary.

### Timing evidence

- Emit one bounded Fast result with stage boundaries for admission/identity,
  zero-content Inventory, Manifest/source routes, parsing/provider work,
  integrity/reduction, Aggregator/SQLite publication, Source Epoch convergence,
  and cleanup/recovery.
- Inclusive and exclusive intervals must be distinguishable; nested values
  must not be summed as independent elapsed time.
- This timing is integration evidence only. It does not claim the `<=600s`
  product target and does not authorize a real run.

## Scope

- Existing Project Service/Worker orchestration and adapters needed to connect
  TASK-029 routes with TASK-030 admission and the existing publication gate.
- Existing Evidence, Source Epoch, Aggregator, SQLite, recovery, and query
  boundaries only where a missing integration seam prevents the complete Fast
  chain.
- One focused generated fixture suite and one dispatch selector named
  `focused-fast-full-rebuild-integration`.
- Generic contract documentation only when a new integration identity or
  result field is required.

## Constraints and Non-goals

- Use generic library wording. Do not record consumer names, private paths,
  source names/content, machine identifiers, process IDs, or session IDs.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it.
- Do not launch or create Unity projects, start background Unity validation, or
  use/reconnect/reconfigure Unity MCP. Notify the User if an unexpected Unity
  prerequisite appears.
- Use only small generated resources under one positively owned validation root.
  Do not enumerate or read Fixture, representative, external, or other real
  project resources.
- Do not expose or activate a Window, CLI, MCP, external-control, or automatic
  maintenance Fast command. User-facing activation is a later decision.
- Do not deploy Runtime, issue an external index command, run Full Rebuild or
  Forensic Capture, or inspect a representative project.
- Do not run the `1/2/4/8` or `1/2/4` projection matrices, the existing
  four-Parser large-YAML regression, other suites, or full regression.
- Do not redesign Source Epoch, the Governor, the v4 algorithm, parser policy,
  user settings, or the Fast contract. Do not add a second Worker/Writer,
  unbounded queue, silent fallback, or partial publication.
- Preserve existing local-only, Fixture, package/settings/bootstrap,
  generated-evidence, historical task-card, and unrelated dirty state.
- Do not stage, commit, or push. Coder must not request a commit as a condition
  of completing this task.

## Acceptance Criteria

- [ ] One internal Fast coordinator/session executes the complete frozen chain;
  no test-only orchestration supplies final route results.
- [ ] Generated identity-only, ordinary YAML, and large YAML/v4 inputs pass
  through their existing production route owners and the TASK-030 Governor.
- [ ] Watcher-first ordering, zero-content initial/final Inventory, bounded
  Source Epoch convergence, and cancellation/drift boundaries are preserved.
- [ ] The successful path creates one valid candidate, proof, receipt, and
  atomic publication with matching identity/digest evidence.
- [ ] A generated old generation remains readable during replacement and is
  preserved for every failed/cancelled/mismatched path.
- [ ] New Evidence schema records are complete and are not mixed with old
  Evidence records in one generation; v3 compatibility remains intact.
- [ ] Capacity admission/release, single Writer, backpressure, staging
  ownership, and cleanup evidence are balanced and internally consistent.
- [ ] Failure and recovery scenarios are fail-closed, retain their initiating
  reason, publish no partial Facts, and leave no owned runtime residue.
- [ ] Fast/Forensic command, profile, result, and telemetry identities remain
  distinct; no user-facing Fast entry is activated.
- [ ] The bounded timing result separates inclusive/exclusive stages and does
  not include user wait or diagnostic Forensic work.
- [ ] The affected Release build and the single
  `focused-fast-full-rebuild-integration` selector pass with zero warnings or
  errors.

## Verification

- Use one fresh owned validation run and the pinned locked toolchain.
- Run one locked-mode restore only when required, then one `Release`/`win-x64`
  build with `--no-restore`, one MSBuild node, build parallelism disabled, and
  shared compilation disabled.
- Run exactly one `focused-fast-full-rebuild-integration` selector against the
  source-bound build. Stop on the first restore, build, selector, ownership,
  or cleanup failure; do not retry automatically.
- Expected duration is `<= 10 minutes`; stop and notify the User at the bound.
- Do not run Unity/MCP, Runtime deployment, real resources, Full Rebuild,
  Forensic Capture, projection/performance matrices, other suites, or full
  regression by default.

## Result

Coder and Verifier append concise changed-file, source-snapshot, verification,
original-error, cleanup, timing, and remaining-risk results here. Results must
contain no private machine, project, process, or session identifiers and must
bind to a stable source snapshot.

## Next

- Actor: Coder (`resdb.coder.deep`)
- Action: Implement only this frozen integration slice, append an immutable
  Coder Result, and hand a stable snapshot to `resdb.verifier.deep` without
  staging, committing, or pushing. Verifier remains read-only and reviews only
  this card and its directly adjacent regressions.

### Coder Result - Attempt 1 - 2026-09-14

- Status: `PARTIAL`
- Source HEAD: `285ce68ddcc7acf95a50c4b170de77d556188a16`
- Source snapshot SHA-256:
  `896d8ce47136944a8e0220bbf3d046f55609e01c581f02b6a8ae5efe9ebc5dac`
- Lock evidence: all 9 pinned lock-file digests were captured before restore
  and remained equal after restore; no lock file was modified.
- Changed implementation files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildCoordinator.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildIntegrationContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastRouteIntegrationContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGate.cs`
- Implemented snapshot:
  - Added a thin internal coordinator over the production Source Epoch,
    production route, Governor, Aggregator, and publication boundaries.
  - Bound and froze the canonical Fast handoff before Gate execution and
    established Governor admission before candidate staging/build.
  - Reused the existing identity-only, ordinary YAML, and large YAML/v4 route
    owners; no fixture supplies final Facts.
  - Added bounded inclusive/exclusive timing evidence and the
    `focused-fast-full-rebuild-integration` selector with four generated
    integration fixtures.
- Static focused checks:
  - PowerShell AST parse: `PASS`.
  - `git diff --check`: `PASS`; only line-ending advisory warnings were
    emitted.
  - Generic disclosure scan: `PASS`.
  - Staged paths: `0`.
- Bounded validation command:
  `Run-Contract-Tests.ps1 -Selector focused-fast-full-rebuild-integration -HardTimeoutSeconds 600`
- Locked restore: `PASS`.
- Release/win-x64 build: `PASS`, 0 warnings, 0 errors, 41.84 seconds.
- Focused selector: `FAIL`, 2/4 fixtures passed; command exit code `1`.
- Original errors:
  - `handoff_receipt_candidate_and_publication_evidence_fail_closed`:
    `replaced-handoff crossed publication authority or damaged the prior generation.`
  - `termination_and_cleanup_uncertainty_preserve_the_initiating_result`:
    `dispose leaked its production session, Watcher, Writer, or staging owner.`
- Canonical evidence status: `failure`; elapsed 58,994 milliseconds; owned run
  cleanup outcome `removed`; cleanup error `none`.
- Protected state: preserved, unstaged, and not cleaned. No Git stage, commit,
  or push was performed.
- NOT RUN: Unity/MCP, Runtime deployment, real resources, Full Rebuild,
  Forensic Capture, projection/performance matrices, other suites, and full
  regression.
- Remaining risk: the frozen publication-authority/prior-generation boundary
  and cleanup/disposal balance are not yet proven by the focused suite. No
  further edit or validation retry was attempted after the first failure.
- Next handoff:
  - Owner: User/Planner.
  - Action: decide whether to authorize one narrow follow-up attempt for the
    two recorded failures.
  - Gate: Verifier dispatch is not allowed until the focused selector passes
    from a new source-bound validation run.
- Dispatch status: `not_dispatched`.

### Planner Authorization - Attempt 3 - 2026-09-14

- Decision: `AUTHORIZED` for one narrow fixture/expectation repair. Attempt 2
  remains immutable `PARTIAL` evidence; its replaced-handoff and cleanup
  closures are accepted only as the progress recorded there.
- Preserve the production strict-reader error identity
  `index_worker_control_noncanonical`. Do not add a reason mapping to
  `source_epoch_publication_gate_invalid` and do not change the canonical
  reader or publication gate.
- Update only the focused integration fixture's replaced-receipt expectation
  to the precise noncanonical-reader reason. The scenario label may be made
  explicit (for example, `noncanonical-receipt`) if needed for clarity; this
  is test terminology only and must not alter the frozen contract.
- Re-run the same top-level focused selector once so the previously unreachable
  `candidate-mismatch` and injected-publication subscenarios execute and prove
  their existing fail-closed, prior-generation, and cleanup assertions. Do not
  weaken any assertion or skip those subscenarios.
- Preserve all Attempt 1/2 implementation, coordinator, route, Governor,
  Source Epoch, Evidence, single-Writer, publication, and cleanup behavior.
  No production source change is authorized unless it is strictly required to
  keep the already-defined error identity unchanged; if such a change appears
  necessary, stop and report it for a new decision.
- Run one fresh bounded chain only: one locked restore if required, one
  `Release`/`win-x64` `--no-restore` build, and exactly one
  `focused-fast-full-rebuild-integration` selector. Stop on the first failure;
  do not retry automatically. Keep the 10-minute hard bound.
- All original exclusions remain: no Unity/MCP, Runtime deployment, real or
  representative resources, Full Rebuild, Forensic Capture, projection or
  performance matrices, other suites, full regression, staging, commit, or
  push.
- Next actor: Coder (`resdb.coder.deep`).
- Next action: apply only this focused expectation/label repair, append an
  immutable Attempt 3 Coder Result, and hand the stable snapshot to
  `resdb.verifier.deep` only if the build and complete focused selector pass.

### Planner Authorization - Attempt 2 - 2026-09-14

- Decision: `AUTHORIZED` for one bounded repair attempt. Attempt 1 remains an
  immutable `PARTIAL` result and its two passing integration fixtures must be
  preserved.
- Treat the two failures as one terminal-closure repair, not as separate task
  cards:
  - For `handoff_receipt_candidate_and_publication_evidence_fail_closed`, first
    identify which exact publication-authority, active-pointer, prior-database,
    or owned-cleanup condition caused the combined replaced-handoff assertion
    to fail. Repair only the source-bound root cause. A replaced canonical
    handoff must be rejected before publication and must leave the prior
    generation and its database unchanged.
  - For `termination_and_cleanup_uncertainty_preserve_the_initiating_result`,
    ensure a disposal uncertainty returns the frozen
    `blocked` / `source_epoch_worker_termination_unproven` result while
    accurately retaining the completed/failed state of the production session,
    Watcher, Writer, Governor reservations, candidate ownership, and staging
    cleanup. No resource may remain live merely because terminal evidence
    publication raised an error.
- Assertions may be made more diagnostic or more exact, but must not be
  weakened to accept publication after evidence replacement, damage to the
  prior generation, an incorrect terminal reason, or leaked owned resources.
- Preserve the internal coordinator shape, TASK-029 production route owners,
  TASK-030 Governor, Source Epoch, Fast/v3 identities, new Evidence transition,
  single Writer, bounded queues, and the other two passing fixtures. Do not
  redesign these components or activate a user-facing Fast entry.
- Run one fresh bounded validation chain only: one locked restore if required,
  one `Release`/`win-x64` `--no-restore` build, and exactly one
  `focused-fast-full-rebuild-integration` selector. Stop on the first failure;
  do not retry automatically. Keep the 10-minute hard bound.
- All original exclusions remain: no Unity/MCP, Runtime deployment, real or
  representative resources, Full Rebuild, Forensic Capture, projection or
  performance matrices, other suites, full regression, staging, commit, or
  push.
- Next actor: Coder (`resdb.coder.deep`).
- Next action: implement only these two terminal-closure repairs, append an
  immutable Attempt 2 Coder Result, and hand the stable snapshot to
  `resdb.verifier.deep` only if the Release build is clean and the focused
  selector passes.

### Coder Result - Attempt 2 - 2026-09-14

- Status: `PARTIAL`
- Source HEAD: `285ce68ddcc7acf95a50c4b170de77d556188a16`
- Source snapshot SHA-256:
  `b99f330dfe860d390b0041a0eefd510e633d0e94cb1fe68811334caaa4090869`
- Lock evidence: all 9 pinned lock-file digests were captured before restore
  and remained equal after restore; no lock file was modified.
- Attempt 2 changed files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildCoordinator.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildIntegrationContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`
  - `docs/tasks/TASK-031-fast-full-rebuild-integration-closure.md`
- Repair snapshot:
  - The replaced-handoff fixture now atomically installs a strictly readable
    canonical replacement instead of failing at the immutable initial-write
    API. Publication rejects the changed source-bound SHA before generation
    publication.
  - Failure assertions now identify terminal outcome/reason, publication
    authority, active pointer, active identity, prior database bytes/logical
    content, and owned staging independently.
  - Production-session diagnostics now distinguish Writer/runtime-resource
    closure from failure to complete terminal session-disposal evidence. The
    injected terminal-observer failure retains `blocked` /
    `source_epoch_worker_termination_unproven` while Watcher, Writer, resource
    guard, v4 gate, Governor leases, and candidate staging are closed.
- Static focused checks:
  - PowerShell AST parse: `PASS`.
  - `git diff --check`: `PASS`; only line-ending advisory warnings were
    emitted.
  - Generic disclosure scan: `PASS`.
  - Staged paths: `0`.
- Bounded validation command:
  `Run-Contract-Tests.ps1 -Selector focused-fast-full-rebuild-integration -HardTimeoutSeconds 600`
- Locked restore: `PASS`.
- Release/win-x64 build: `PASS`, 0 warnings, 0 errors, 19.43 seconds.
- Focused selector: `FAIL`, 3/4 top-level fixtures passed; command exit code
  `1`.
- Progression evidence:
  - The original replaced-handoff subscenario passed its strengthened checks;
    execution advanced to the next replaced-receipt subscenario.
  - The original termination/cleanup-uncertainty top-level fixture passed.
- Original error:
  `handoff_receipt_candidate_and_publication_evidence_fail_closed` failed in
  `replaced-receipt`: expected `source_epoch_publication_gate_invalid`, but the
  strict canonical receipt reader returned `index_worker_control_noncanonical`.
- Not reached within the failed top-level fixture: candidate-mismatch and
  injected-publication subscenarios. They are not claimed as Attempt 2 pass
  evidence.
- Canonical evidence status: `failure`; elapsed 37,032 milliseconds; owned run
  cleanup outcome `removed`; cleanup error `none`.
- Protected state: preserved, unstaged, and not cleaned. No Git stage, commit,
  or push was performed.
- NOT RUN: Unity/MCP, Runtime deployment, real resources, Full Rebuild,
  Forensic Capture, projection/performance matrices, other suites, and full
  regression.
- Remaining risk: strict replaced-receipt rejection is fail-closed, but its
  exact terminal reason does not match the focused fixture expectation, and
  the two subsequent evidence/publication subscenarios did not execute. No
  source edit or validation retry followed the first failure.
- Next handoff:
  - Owner: User/Planner.
  - Action: decide whether the strict reader's precise noncanonical reason is
    the intended contract or authorize a narrow reason-mapping repair.
  - Gate: Verifier dispatch remains disallowed until a new source-bound run
    completes the focused selector.
  - Dispatch status: `not_dispatched`.

### Coder Result - Attempt 3 - 2026-09-14

- Status: `COMPLETE`
- Source HEAD: `285ce68ddcc7acf95a50c4b170de77d556188a16`
- Source snapshot SHA-256:
  `12cf06b359ce81fe61af6769e165742a1e35db6bf8b7c70a3921690de80b25b4`
- Lock evidence: 9 pinned lock files; aggregate SHA-256
  `794179da4b3f5c4d1b6996d1338072994a68d515b0dd5fbe3287d33ac4bb67f9`.
  Digests were unchanged across the validation chain.
- Changed files in Attempt 3:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildIntegrationContractTests.cs`
  - `docs/tasks/TASK-031-fast-full-rebuild-integration-closure.md`
- Implementation scope: updated only the focused `replaced-receipt`
  expectation to the production strict-reader identity
  `index_worker_control_noncanonical`. No production code, reader, publication
  gate, route, Governor, Source Epoch, or cleanup behavior changed in this
  attempt.
- Static checks:
  - PowerShell AST parse: `PASS`.
  - `git diff --check`: `PASS`; only existing line-ending advisory warnings.
  - Generic disclosure scan: `PASS`.
  - Staged paths: `0`.
- Bounded validation chain:
  - locked restore: `PASS`.
  - Release/win-x64 `--no-restore` build: `PASS`, 0 warnings, 0 errors,
    19.16 seconds.
  - `focused-fast-full-rebuild-integration`: `PASS`, `4/4`, exit code `0`.
    The candidate-mismatch and injected-publication subscenarios previously
    unreachable after the replaced-receipt mismatch were exercised by this
    run and passed their existing fail-closed, prior-generation, and cleanup
    assertions.
- Canonical validation evidence: status `success`; elapsed 35,072
  milliseconds; owned run cleanup outcome `removed`; cleanup error `none`.
- Protected state: preserved, unstaged, and not cleaned. No Git stage, commit,
  or push was performed.
- NOT RUN: Unity/MCP, Runtime deployment, real resources, Full Rebuild,
  Forensic Capture, projection/performance matrices, other suites, and full
  regression.
- Remaining risk: this is bounded generated integration evidence only; no
  user-facing Fast activation, real-resource run, or performance claim is
  established.
- Next handoff:
  - Owner: `resdb.verifier.deep`.
  - Action: perform finding-only read-only review of TASK-031 Attempt 3 and
    adjacent terminal-closure regressions.
  - Gate: source snapshot and complete focused selector are passing; Verifier
    must not broaden the review beyond the frozen card.
  - Dispatch status: `ready_for_verifier`.

### Planner Routing - Attempt 3 - 2026-09-14

- Coder Result admission: `ACCEPTED_FOR_VERIFIER`.
- Evidence bound to source snapshot
  `sha256:12cf06b359ce81fe61af6769e165742a1e35db6bf8b7c70a3921690de80b25b4`;
  canonical evidence reports `status=success`, focused `4/4`,
  `original_error=none`, and `cleanup_outcome=removed`.
- Route only to `resdb.verifier.deep` for a read-only finding-only review of
  Attempt 3, the original Attempt 1/2 terminal-closure findings, and directly
  adjacent regressions. No rerun, repair, Unity/MCP, Runtime, real-resource,
  performance, broad regression, staging, commit, or push is authorized by
  this routing entry.
- Next actor: Verifier (`resdb.verifier.deep`).
- Next action: verify the frozen publication-authority, prior-generation,
  cleanup/disposal, and newly reached evidence/publication subscenarios, then
  append an immutable Verifier Result. Do not expand the audit.

### Verifier Result - Attempt 3 - 2026-09-14T10:08:33Z

- Verdict: `PASS`.
- Findings: none. Attempt 1's publication-authority/prior-generation and
  cleanup/disposal findings are closed within the frozen finding-only scope.
- Review identity: branch `codex/resdb-development`, HEAD
  `285ce68ddcc7acf95a50c4b170de77d556188a16`; staging was empty. The task-card
  digest before this append was
  `sha256:c9f947a0532fed60c46a509f7221699290e049469b176cee2e400f8e18b8c774`.
- Source and lock binding: the independently recomputed source snapshot matched
  `sha256:12cf06b359ce81fe61af6769e165742a1e35db6bf8b7c70a3921690de80b25b4`.
  The 9 pinned lock files matched the recorded aggregate
  `sha256:794179da4b3f5c4d1b6996d1338072994a68d515b0dd5fbe3287d33ac4bb67f9`.
- Publication-authority and prior-generation closure: the replaced-handoff,
  replaced-receipt, candidate-mismatch, and injected-publication scenarios all
  retain the exact failed outcome/reason contract, do not publish or recover,
  preserve the active pointer and prior database identity, bytes, and logical
  content, and remove owned candidate staging. The replaced-handoff mutation is
  a valid canonical replacement whose changed digest is rejected before
  publication.
- Attempt 3 expectation: only the focused `replaced-receipt` expectation uses
  the production strict-reader identity `index_worker_control_noncanonical`.
  The fixture still mutates the canonical receipt and retains all fail-closed,
  prior-generation, session, Governor, and candidate-cleanup assertions; no
  production reason mapping or publication behavior was weakened.
- Cleanup/disposal closure: injected terminal-observer failure retains
  `blocked` / `source_epoch_worker_termination_unproven` with explicit failed
  dispose evidence after the Watcher, Writer, resource guard, v4 gate, Governor
  reservations, and candidate staging are closed. Candidate-delete uncertainty
  preserves the initiating route failure and positively owned residue evidence.
- Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task031-attempt3-20260914T095439010Z/result.json`
  matches the repository identity, selector, and source snapshot and records
  `status=success`, focused `4/4`, `original_error=none`,
  `cleanup_outcome=removed`, and `cleanup_error=none`. The owned run root is
  absent.
- `NOT RUN`: restore, build, or selector rerun; Unity/MCP; Runtime deployment;
  real or representative resources; Full Rebuild; Forensic Capture;
  projection, performance, or concurrency matrices; other suites; full
  regression; external indexing; commit; and push.
- Remaining risk: acceptance is limited to the generated, source-bound focused
  integration evidence. User-facing activation, real-resource behavior,
  throughput/performance acceptance, and broader regression remain outside this
  finding-only review and are not implied by this verdict.
- Completed: TASK-031 Attempt 3 frozen finding-only review passed.
- Next actor: Planner/User.
- Next action: accept the Verifier result and decide the task's next workflow
  state; no further repair is requested by this review.

### Planner Closure - 2026-09-14

- Closure decision: `PASS`; TASK-031 is `DONE` for the bounded internal Fast
  Full Rebuild Integration Closure slice.
- Attempt 3's finding-only review closed the two Attempt 1 terminal-closure
  findings. Replaced handoff, noncanonical receipt, candidate mismatch, and
  injected publication scenarios all remain fail-closed, preserve the prior
  generation, and clean or explicitly retain only positively owned residue.
- The production strict-reader identity
  `index_worker_control_noncanonical` remains authoritative; no reason mapping
  or publication-semantics change was introduced.
- This closure proves only the generated source-bound internal orchestration:
  it does not imply user-facing Fast activation, Runtime/Unity acceptance,
  real-resource behavior, throughput or `<=600s` performance acceptance,
  projection results, or full regression.
- No test was rerun during closure. No source, evidence, FixtureProject, or
  protected local state was changed by the Planner closure; no commit or push
  was made.
- Next actor: User/Planner.
- Next action: align the Rebuild Projection Gate as the next bounded roadmap
  slice; do not rerun TASK-031 by default.
