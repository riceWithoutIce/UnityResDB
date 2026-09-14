# TASK-030: Integrate Global Capacity Governor with Fast Worker

## Status

DONE

- Depends on: `TASK-029`
- Roadmap capability: `Global Capacity Governor`
- Verification required: `yes`
- Coder profile: `resdb.coder.deep`
- Verifier profile: `resdb.verifier.deep`
- Active actor: none
- Active writer: none

## Objective

Add one process-level Global Capacity Governor to the completed production-shaped
Fast Worker session. The Governor must admit, wait, cancel, reject, release, and
roll back the shared `metadata_io`, `content_stream`, `parser`, and `memory`
resources without weakening Source Epoch, single-Writer, publication, or
old-generation continuity guarantees.

This is one coherent vertical slice. It must exercise the existing production
route owners through a small generated mixed workload; it must not be split into
one task per resource dimension or one task per failure case.

## Frozen Design

### Governor ownership and lifecycle

- The Governor is owned by the single Worker process and is not a new process,
  service, or user-facing command.
- A reservation is an all-or-nothing logical lease across the requested resource
  dimensions. It carries a positively owned lifecycle token and is released at
  most once.
- Acquire order is deterministic and bounded so a partial reservation cannot
  deadlock or leak. Cancellation and deadline expiry while waiting return a
  distinct fail-closed outcome.
- Any failure after partial acquisition performs rollback before terminal result
  publication. Release and rollback are idempotent and expose bounded evidence
  when cleanup is incomplete.
- Admission telemetry records requested, granted, waited, rejected, cancelled,
  released, rolled-back, peak-reserved, and terminal reason fields. It is
  diagnostic evidence only and does not establish the Full Rebuild performance
  target.

### Route integration

- Integrate the Governor with TASK-029's concrete production-shaped session and
  factory, not a test-only route implementation.
- Identity-only, ordinary YAML, and large YAML/v4 work must continue through the
  existing reader/parser/route owners and the existing single-Writer Aggregator.
- The ordinary source-heavy lane and a large YAML/v4 session are mutually
  exclusive in this first integration. Identity-only work may proceed only when
  the declared capacity permits it.
- Keep one Worker, one SQLite Writer, bounded queues/backpressure, Source Epoch
  proof, receipt, candidate validation, atomic publication, and prior-generation
  read continuity unchanged.
- Worker and Parser counts remain internal. This task does not add user-facing
  capacity or concurrency settings.

### Deterministic generated coverage

Use one focused generated suite and one isolated owned validation root. The suite
must cover, within the same task boundary:

- successful admission and balanced release;
- bounded contention and wait telemetry;
- cancellation while waiting and after acquisition;
- explicit capacity rejection;
- failure after partial acquisition with rollback;
- reuse after release and preservation of the prior active generation.

Fixtures must assert no leaked reservation, Worker, Writer, staging, or
publication authority. They may not synthesize final production Facts or bypass
the route owners.

## Scope

- Existing Project Service/Worker modules containing the concrete Fast session,
  route adapters, capacity-related state, and lifecycle cleanup.
- Existing Aggregator boundaries only where required to preserve single-Writer
  transactions and publication ordering.
- One focused generated fixture suite and one dispatch selector named
  `focused-global-capacity-governor`.
- Generic contract documentation only when a new Governor outcome or receipt
  field is required by the implementation.

## Constraints and Non-goals

- Use generic library wording. Do not record consumer names, private paths,
  source names/content, machine identifiers, process IDs, or session IDs.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it.
- Do not launch or create Unity projects, start background Unity validation,
  or use/reconnect/reconfigure Unity MCP. Notify the User if an unexpected Unity
  prerequisite appears.
- Use only small generated resources. Do not enumerate or read Fixture,
  representative, external, or other real project resources.
- Do not deploy Runtime, issue an external index command, activate a Window/CLI/
  MCP command, run automatic maintenance, Full Rebuild, or Forensic Capture.
- Do not change legacy/full or incremental execution, Source Epoch semantics,
  Evidence schema, parser policy, or the large-YAML v4 algorithm.
- Do not add unbounded waits, automatic retries, silent clamping, fallback to a
  different route, or partial publication under pressure.
- Preserve existing local-only, Fixture, package/settings/bootstrap,
  generated-evidence, historical task-card, and unrelated dirty state.
- Do not stage, commit, or push. Coder must not request a commit as a condition
  of completing this task.

## Acceptance Criteria

- [ ] The focused suite invokes the concrete TASK-029 production session and
  factory; no test-only session supplies route results.
- [ ] All four Governor dimensions have explicit bounded admission and
  positively owned release/rollback behavior.
- [ ] Ordinary source-heavy and large YAML/v4 sessions cannot hold conflicting
  capacity concurrently; no second Worker or SQLite Writer is created.
- [ ] Success produces the existing proof/receipt/candidate/publication chain;
  no user-facing Fast entry is activated.
- [ ] Contention, cancellation, rejection, and post-acquire failure return
  distinct fail-closed outcomes, preserve the prior generation, and publish no
  partial Facts.
- [ ] Every generated scenario ends with balanced reservations and no owned
  staging, live route, Writer, or publication state.
- [ ] Admission telemetry is internally consistent and separates wait time from
  route/Worker elapsed time without being used as a performance Gate.
- [ ] Existing v3 compatibility and adjacent TASK-029 route/proof boundaries
  remain source-bound and unchanged.
- [ ] The affected Release build and the single
  `focused-global-capacity-governor` selector pass with zero warnings/errors.

## Verification

- Use one fresh owned validation run and the pinned locked toolchain.
- Run one locked-mode restore only when required, then one `Release`/`win-x64`
  build with `--no-restore`, one MSBuild node, build parallelism disabled, and
  shared compilation disabled.
- Run exactly one `focused-global-capacity-governor` selector against the
  source-bound build. Stop on the first restore, build, selector, ownership, or
  cleanup failure; do not retry automatically.
- Expected duration is `<= 10 minutes`; stop and notify the User at the bound.
- Do not run Unity/MCP, Runtime deployment, real resources, Full Rebuild,
  projection/concurrency matrices, other suites, or full regression by default.

## Result

Coder and Verifier append concise changed-file, verification, original-error,
cleanup, and remaining-risk results here. Results must bind to a stable source
snapshot and contain no private machine, project, process, or session identifiers.

## Next

- Actor: Coder (`resdb.coder.deep`)
- Action: Implement only this frozen slice, append an immutable Coder Result,
  and hand a stable snapshot to `resdb.verifier.deep` without staging,
  committing, or pushing. Verifier remains read-only and reviews only this card
  and its directly adjacent regressions.

### Coder Result - attempt 1 - 2026-09-14T06:23:24Z

- Status: `COMPLETE`.
- Source base and current HEAD:
  `5821817dd55fa961e9ece13cfa1c2c169c600897` on
  `codex/resdb-development`; staging remained empty.
- Task-card digest before this append:
  `sha256:7d15e7355d369879deb8202a1987ce41ef86db70d45b2d00d9839d673440f2cb`.
- Validation source snapshot before and after the bounded chain:
  `sha256:3069547d7b41165f025cd3f2214d52b11723cabf44795112c05fc2a8707e1cd8`.
- The canonical nine-lock set remained unchanged; its bounded aggregate digest
  before and after validation was
  `sha256:5cbb91990d4a0e98568349855b238195c593283980846b3781cd238753c5ca5d`.
- Changed implementation and fixture files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/GlobalCapacityGovernor.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/GlobalCapacityGovernorContractTests.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastRouteIntegrationContractTests.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`.
- The process-local Governor owns bounded `metadata_io`, `content_stream`,
  `parser`, and `memory` reservations. It acquires dimensions in one fixed
  order, grants an all-or-nothing positive lease, uses a fixed wait deadline,
  and distinguishes rejection, waiting cancellation, timeout, and partial
  acquisition rollback.
- FIFO wait signaling is captured under the same lock as capacity transitions,
  preventing missed releases. Cancellation, timeout, and Governor disposal
  remove logical wait ownership, wake the next waiter, and preserve internally
  consistent requested/granted/terminal/current/peak telemetry. Lease release
  is idempotent and cancellation after acquisition remains separately visible.
- The TASK-029 production-shaped factory now creates one Governor from the
  frozen Worker limits and reuses it across sessions; profile drift fails
  closed. Identity-only, ordinary YAML, and large YAML/v4 production routes
  acquire their declared capacity before entering the existing route owner and
  release it in `finally` semantics. No route algorithm, v3 handoff, Source
  Epoch proof/receipt, Aggregator Writer, or publication schema changed.
- The ordinary source-heavy and large YAML/v4 lane markers are mutually
  exclusive even where numeric capacity would otherwise admit both. The mixed
  production fixture continues through the real reader/provider/v4/Aggregator
  owners and asserts one session, one SQLite Writer, balanced capacity, and no
  owned candidate staging after publication.
- Focused coverage is `11` deterministic fixtures: balanced admission/release,
  FIFO contention, waiting cancellation, fixed-deadline timeout, disposal of a
  queued waiter, cancellation after acquisition, explicit rejection, partial
  rollback, ordinary/large lane exclusion, production-session integration,
  and prior-generation preservation on capacity failure.
- Bounded command:
  `Run-Contract-Tests.ps1 -Selector focused-global-capacity-governor -RunId task030-attempt1-20260914T062101Z -HardTimeoutSeconds 300`.
- Command exit code: `0`.
- Pinned locked-mode restore: `PASS`; exactly one restore ran and all nine lock
  digests remained unchanged.
- `Release`/`win-x64` `--no-restore` build: `PASS`; exactly one build ran with
  zero warnings and zero errors.
- `focused-global-capacity-governor`: `PASS`, `11/11`; exactly one selector
  invocation ran. Original validation error: `none`.
- Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task030-attempt1-20260914T062101Z/result.json`
  records `status=success`, the same source snapshot, `11/11`,
  `elapsed_milliseconds=38986`, `original_error=none`, and
  `cleanup_outcome=removed`. Evidence publication reported no error and the
  owned run directory no longer exists.
- PowerShell AST, scoped whitespace, stale-pattern, and generic-disclosure
  checks: `PASS`. Protected and unrelated dirty state was preserved; no file
  was staged, reverted, cleaned, committed, or pushed.
- `NOT RUN`: any retry, other selector or suite, full regression, Unity, Unity
  MCP, Runtime deployment, real or representative resources, external index,
  Full Rebuild, performance matrix, AIServer query, commit, and push.
- Remaining risk: acceptance is limited to the generated, source-bound focused
  suite. Runtime activation, real-resource behavior, throughput acceptance, and
  broader regression remain outside TASK-030 and are not implied by this
  result.
- Next actor: Verifier (`resdb.verifier.deep`).
- Next action: perform a read-only frozen-scope review of TASK-030 and its
  source-bound canonical evidence, including lease balance, distinct failure
  outcomes, production route ownership, prior-generation continuity, and
  cleanup. Do not expand into a broader audit or modify this stable snapshot.

### Planner Authorization - Attempt 2 - 2026-09-14

- Decision: `AUTHORIZED` for one narrow repair attempt. Attempt 1 remains
  immutable evidence and is not accepted as a complete PASS.
- Repair only the queued-waiter deadline ordering in
  `GlobalCapacityGovernor`: a waiter whose fixed maximum wait deadline has
  elapsed must return the frozen timeout outcome before FIFO-head/capacity
  grant logic can grant it, including when capacity is released at that
  boundary.
- Add one deterministic fixture that delays a queued waiter past its deadline,
  releases capacity, and asserts timeout rather than granted, with balanced
  reservation telemetry and cleanup.
- Preserve all four-dimensional all-or-nothing leasing, cancellation,
  rollback, FIFO/no-lost-wakeup behavior, TASK-029 production route ownership,
  single Writer, Source Epoch/publication boundaries, and the existing 11
  fixtures unchanged. Do not weaken the existing timeout assertion.
- Run one fresh bounded chain only: one locked restore if required, one
  `Release`/`win-x64` `--no-restore` build, and one
  `focused-global-capacity-governor` selector. Stop on the first failure; do
  not retry automatically. Keep the 10-minute hard bound.
- All original exclusions remain: no Unity/MCP, Runtime deployment, real or
  representative resources, Full Rebuild, projection matrix, other suites,
  full regression, staging, commit, or push.
- Next actor: Coder (`resdb.coder.deep`).
- Next action: apply only this deadline-before-grant repair, append an
  immutable Attempt 2 Coder Result, and hand the stable snapshot to
  `resdb.verifier.deep` for the original finding-only review.

### Coder Result - Attempt 2 - 2026-09-14T06:53:48Z

- Status: `COMPLETE`.
- Source base and current HEAD:
  `5821817dd55fa961e9ece13cfa1c2c169c600897` on
  `codex/resdb-development`; staging remained empty.
- Task-card digest before this append:
  `sha256:920bcf06909ac3e0441c8c8fca3269a65d80a18319289d325f01b14fdd8b72f0`.
- Validation source snapshot before and after the bounded chain:
  `sha256:4d3669062c071168806db7d7c5d30cf7a800be9e7c0eb191f8329bfcb42f4c9c`.
- Changed files for Attempt 2 only:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/GlobalCapacityGovernor.cs`;
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/GlobalCapacityGovernorContractTests.cs`.
- A queued waiter now checks its fixed monotonic deadline under the Governor
  lock before FIFO-head and available-capacity grant logic. Once elapsed, the
  frozen result is `TimedOut` / `capacity_wait_timeout`, including when a
  concurrent release has made capacity available at that boundary.
- One internal monotonic timestamp seam supports deterministic boundary
  evidence without changing the production clock. The new fixture advances
  the queued waiter's clock beyond its two-second budget, then releases the
  held lease and proves timeout rather than grant, one original grant/release,
  no active lease or waiter, and internally consistent telemetry.
- Attempt 1's existing `11` fixtures and all production-route, lease,
  cancellation, rollback, FIFO/no-lost-wakeup, single-Writer, Source Epoch,
  proof/receipt, and publication behavior remain unchanged. Focused coverage
  is now `12` fixtures.
- Bounded command:
  `Run-Contract-Tests.ps1 -Selector focused-global-capacity-governor -RunId task030-attempt2-20260914T065103Z -HardTimeoutSeconds 300`.
- Command exit code: `0`.
- Pinned locked-mode restore: `PASS`; exactly one restore ran. The canonical
  nine-lock set remained unchanged with aggregate digest
  `sha256:5cbb91990d4a0e98568349855b238195c593283980846b3781cd238753c5ca5d`.
- `Release`/`win-x64` `--no-restore` build: `PASS`; exactly one build ran with
  zero warnings and zero errors.
- `focused-global-capacity-governor`: `PASS`, `12/12`; exactly one selector
  invocation ran. Original validation error: `none`.
- Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task030-attempt2-20260914T065103Z/result.json`
  records `status=success`, the same source snapshot, `12/12`,
  `elapsed_milliseconds=33738`, `original_error=none`, and
  `cleanup_outcome=removed`. Evidence publication reported no error and the
  owned run directory no longer exists.
- Scoped ordering and whitespace checks: `PASS`. Protected and unrelated
  dirty state was preserved; no file was staged, reverted, cleaned, committed,
  or pushed.
- `NOT RUN`: any retry, other selector or suite, full regression, Unity, Unity
  MCP, Runtime deployment, real or representative resources, external index,
  Full Rebuild, projection or performance matrix, AIServer query, commit, and
  push.
- Remaining risk: evidence is limited to the deterministic generated boundary
  fixture and the adjacent focused suite. Runtime activation, real-resource
  behavior, broader concurrency stress, and release acceptance remain outside
  this finding repair.
- Next actor: Verifier (`resdb.verifier.deep`).
- Next action: perform a finding-only, read-only recheck of deadline-before-
  grant ordering and its immediately adjacent reservation/telemetry cleanup.
  Do not modify the stable snapshot or expand into another audit.

### Verifier Result - Attempt 2 - 2026-09-14 (forwarded record)

- Verdict: `PASS`; no findings. The Attempt 1 deadline-before-grant P1 is
  closed.
- Evidence binding: branch `codex/resdb-development`, reviewed HEAD
  `5821817dd55fa961e9ece13cfa1c2c169c600897`, task-card digest
  `sha256:b3d5521dc9880ce19ada049f96cc895ecfc7407da6811277130965f4a2ed217a`,
  source snapshot
  `sha256:4d3669062c071168806db7d7c5d30cf7a800be9e7c0eb191f8329bfcb42f4c9c`,
  and empty staging.
- The queued waiter checks its fixed monotonic deadline under the same lock
  before FIFO-head/capacity grant. The boundary fixture advances beyond the
  budget, releases capacity, and proves `TimedOut` /
  `capacity_wait_timeout`, `Lease=null`, balanced telemetry, and cleanup.
- Canonical evidence reports `status=success`, focused `12/12`,
  `original_error=none`, `cleanup_outcome=removed`, and no remaining owned run
  root. The nine-lock aggregate remained unchanged.
- Verifier did not rerun tests or modify source, task history, evidence, or Git.
  Unity/MCP, Runtime deployment, real resources, Full Rebuild, projection,
  performance, and full regression remain `NOT RUN` by scope.

### Planner Closure - 2026-09-14

- Closure decision: `PASS`; TASK-030 is `DONE` for the bounded Global Capacity
  Governor integration slice.
- Attempt 1 remains immutable historical evidence. Attempt 2 closes its sole
  deadline-before-grant finding while preserving the four-dimensional lease,
  cancellation, rollback, production-route, single-Writer, Source Epoch, and
  publication boundaries.
- This closure does not imply Runtime activation, real-resource behavior,
  throughput acceptance, projection results, or release readiness.
- No source, FixtureProject, generated evidence, or protected local state was
  changed by this closure; no test was rerun and no commit or push was made.
- Next actor: User/Planner.
- Next action: align the next roadmap slice, `Fast Full Rebuild Integration
  Closure`, without rerunning TASK-030's focused suite by default.
