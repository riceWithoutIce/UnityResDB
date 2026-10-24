# TASK-101: Manifest resource observation ownership and reuse

## Status

DONE

- Parent evidence: TASK-099 and TASK-100, both closed within their declared scope.
- Active actor: none; Repair Attempt 1 independently rechecked PASS on
  2026-10-15. The earlier provisional PASS and frozen FAIL addendum remain
  immutable history.
- Contract: `docs/contracts/fast-full-rebuild-v2.md`, section 5.3.

## Execution Profiles

- Execution mode: subagent
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: consolidate cross-layer acquisition while preserving
  time-dependent identity/stability guarantees and production-path results.
- Once task execution is granted, one serial Coder-to-Verifier chain covers
  implementation, bounded self-checks and independent frozen read-only review.
  Parent waits for completion; only Coder writes during implementation.

## Objective and evidence

Give one resource observation responsibility for resolving its paths and
coordinating source/meta reads and required checks. Reuse deterministic inputs
and already acquired bounded projection data instead of reacquiring them in
each layer. Preserve indexing semantics and required observations at different
times; this is not permission to remove safety checks indiscriminately.

TASK-100 measured completed preparation at 217.775135s, including
209.900563s collection/classification/meta (96.384081%), 6.883020s
sorting/persistence and 0.991551s readback validation. Source inspection shows
repeated resolution and ancestor walks across pre-inventory validation,
ObservePath and post-inventory validation. These measurements do not separate
their individual costs or prove that redundancy dominates the 209.900563s.

## Scope

- The actual `ProductionManifestScanner.EnumerateFromInventory`/`ObservePath`
  path and directly invoked source/meta observation helpers.
- Resolve frozen root ownership, normalized logical path and physical source/
  meta paths once per observation, then pass those values to direct consumers.
- Identify which existing checks protect which boundary before consolidating
  them. Keep this explanation in the normal Coder Result; no new audit document
  or generalized observation framework is required.
- Consolidate genuinely repeated acquisition where the same guarantee remains
  covered. Preserve required before/after observations and any direct callers
  that still need an independently validated observation.
- Reuse the bounded meta projection without retaining raw content or reopening
  meta to reconstruct identical fields. Do not alter its schema or limits.
- Add meaningful generated tests through real production entry points, Harness
  dispatch and the existing owned validation runner/source identity mechanism.

## Constraints and non-goals

- Preserve one zero-content Inventory and its downstream reuse; frozen scope,
  exclusions and roots; source/meta identity and stability; reparse boundaries;
  global path/GUID uniqueness; sorting, persistence and readback validation.
- Preserve missing-meta silent exclusion, recognized conflict and projection
  overflow bounded exclusions, large-YAML deferral and existing fail-closed
  handling of other malformed, ambiguous, unreadable or unstable inputs.
- Path-string reuse does not authorize caching mutable file/directory state
  across the run or using an earlier check as proof of a later state.
- No callback/queue policy change, second enumeration, OS Watcher, convergence,
  parallel dispatch, capacity/memory adjustment, parser replacement, batching/
  transaction change, new timers or per-resource logs.
- Preserve existing timing meanings, initiating error/outcome, prior generation,
  cancellation, publication and owned cleanup behavior.
- Production code must not depend on test classes or test implementations.
  Generated checks must exercise production acquisition, not substitute routes.
- Preserve unrelated local edits, FixtureProject/ZT configuration, installed
  releases, databases, queues, immutable history and existing evidence.
- No private resource/Dataset scan, AIServer Memory/Wiki, Unity/MCP, Index/Full
  Rebuild, local release/install, process termination, persistent environment/
  PATH writes, Git stage/commit/push or UI implementation under this card.

## Acceptance Criteria

- [ ] The actual production Inventory-to-Manifest path resolves deterministic
  path data once per resource observation and reuses it in direct consumers.
  Result identifies removed acquisition and retained temporal boundaries without
  claiming measured real-project savings.
- [ ] Generated mixed valid inputs retain canonical Manifest records, bounded
  projections, classification and downstream route results. Use existing
  canonical codecs/expected results; do not keep a second production pipeline.
- [ ] Existing silent/bounded exclusions remain equivalent. No excluded source
  content is read where the contract requires omission before source reading.
- [ ] Relevant identity/content changes during observation, root/reparse
  rejection, cancellation and read failure still fail closed with the declared
  reason and terminal/cleanup behavior. Cover the boundaries actually changed;
  do not build an exhaustive filesystem race simulator.
- [ ] No extra scope enumeration, meta parse, raw-content retention or unbounded
  cache/logging is introduced; stream/memory and processing order remain bounded.
- [ ] Existing preparation timing remains internally consistent and adjacent
  TASK-099 assertions pass without weakening them.
- [ ] Production and Harness graphs build with zero warnings/errors. One frozen
  focused chain passes; independent read-only review returns a consolidated
  verdict covering this scope and its immediate regression.

## Verification and stop conditions

- Add selector `focused-manifest-observation-reuse` to the existing owned runner.
  Primary tests cover the acceptance criteria above. Reuse
  `ManifestPreparationCostContractTests.RunFocused` as the one adjacent suite,
  retaining its assertions. Coder declares actual primary/adjacent case counts
  in the stable Result; selector must reject missing/skipped required cases.
- Development self-check allowance: 20 cumulative minutes of affected builds/
  focused checks. In-scope compile/wiring/fixture corrections need no separate
  approval. Preserve failed evidence; no reset of the allowance or extra suites.
- After source stabilizes, one frozen chain:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-manifest-observation-reuse -HardTimeoutSeconds 600`.
- Use guarded pinned locked restore, serial Release/win-x64 no-restore production
  and Harness builds, and source/lock/evidence ownership checks through that
  runner. No duplicate manual acceptance runs.
- The frozen chain stops on its first build/behavior/timeout, source/lock drift,
  ownership, evidence or cleanup failure. Record PARTIAL and return to Planner;
  no automatic new frozen attempt. Contract conflict, protected-state impact or
  budget exhaustion also returns to Planner rather than another narrow patch.
- Coder Result includes source identity, changed files, commands/exits, counts,
  guarantee ownership/consolidation, original errors, evidence/cleanup and NOT
  RUN. Stable passing result admits the declared read-only Verifier automatically
  under the eventual task grant. Findings return to User; no Verifier-to-Coder
  requests or parent review of an active writer.

## Gate Classification and follow-up

- Functional verdict: PASS / FAIL / BLOCKED / INCONCLUSIVE.
- Evidence status: COMPLETE / WARNING / PARTIAL / DEFERRED.
- Source/generated PASS establishes behavior and acquisition consolidation,
  not representative speedup, full-index completion or <=600s acceptance.
- A later separately authorized ZT release/install/run compares the existing
  preparation spans, workload/terminal progress and memory observations. Keep
  nested times and cache/load/workload differences explicit. No numeric speedup
  target is fabricated from the current grouped measurement.
- TASK-098 UI simplification and observer elapsed-display correction remain
  separate from this implementation scope.

## Result

Execution authorized on 2026-10-15 by User reply "派发执行". The grant covers
the declared development allowance, one frozen acceptance chain and subsequent
independent read-only Verifier. Release/install/operational runs and Git
publication remain excluded. Coder dispatch follows this status update.

### Coder Result — resdb.coder.deep — 2026-10-15

- Functional verdict: PASS
- Evidence status: COMPLETE for the declared source/generated focused chain;
  representative speedup, Unity/runtime/device, release/install and real
  Index/Full Rebuild acceptance remain NOT RUN.
- Changed files owned by this task:
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionManifestScanner.Path.cs`,
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ManifestObservationReuseContractTests.cs`,
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`,
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/UnityResDB.ProjectService.Poc.csproj`,
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`.
  Existing dirty/protected files were preserved.
- `ResourceObservation` resolves normalized logical path, frozen root and
  source/meta physical paths once per observation. Shared ancestor/reparse
  traversal is owned by the observation boundary; source/meta presence is
  reacquired at each boundary. Pre/post Inventory identity checks, strong meta
  identity lease, source/meta content stability, cancellation, exclusion and
  persistence checks remain temporal and fail-closed. No whole-run mutable
  cache, raw-content retention, second enumeration, concurrency/parser/schema/
  timing change was introduced.
- Generated primary selector `focused-manifest-observation-reuse`: 12/12.
  Adjacent `ManifestPreparationCostContractTests.RunFocused`: 9/9.
  Production and Harness Release/win-x64 no-restore builds: 0 warnings,
  0 errors each.
- Development checks: `task101-dev01` preserved failed fixture evidence
  (7/8; non-canonical ownership input); `task101-dev02` preserved failed
  reparse-fixture evidence (8/9; directory replacement while open);
  `task101-dev03` preserved failed combined-run expectation-count evidence;
  corrected in-scope fixtures/expectation and stable `task101-dev05` passed.
- Frozen command (one run, first-failure rule):
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-manifest-observation-reuse -HardTimeoutSeconds 600 -RunId task101-frozen01`
  exited 0 in 38.764 seconds. Source snapshot:
  `96297a3525b6cbb7375d988406dbd9be1821356901f6643596d11ea22f62528d`.
  Evidence: `.codex-artifacts/unityresdb-validation/evidence/project-service/task101-frozen01/result.json`.
  Persistent environment unchanged; validation cleanup removed.

Completed: TASK-101 implementation, focused generated checks and one frozen chain.
Next actor: Verifier
Next action: independent read-only review of the stable snapshot and frozen evidence.

### Verifier Result — resdb.verifier.deep — 2026-10-15 — immutable

- Functional verdict: **PASS** within the declared source/generated frozen gate.
- Evidence status: **COMPLETE** for that gate; no P1/P2 findings.
- Binding: `run_id=task101-frozen01`; evidence
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task101-frozen01/result.json`;
  status `success`; elapsed `38,764 ms`; `original_error=none`;
  `cleanup_outcome=removed`; `persistent_environment=unchanged`.
- Independently recomputed repository identity:
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`.
  Independently recomputed source snapshot:
  `96297a3525b6cbb7375d988406dbd9be1821356901f6643596d11ea22f62528d`.
- Read-only review confirms `ResourceObservation` resolves normalized logical,
  root, and physical source/meta paths once; pre/post Inventory checks still
  reacquire presence, reparse state and identity. Source/meta stability,
  strong identity lease, cancellation, exclusions and fail-closed behavior remain
  at their required temporal boundaries. No second Inventory/enumeration, raw
  retention, unbounded cache, concurrency/parser/schema/memory/timing/
  transaction change was found.
- Production/Harness dependency direction is valid. Harness-only fixtures remain
  guarded and excluded from the production project. Production and Harness
  Release `win-x64 --no-restore` builds have 0 warnings/errors; primary is 12/12
  and adjacent TASK-099 preparation is 9/9.
- NOT RUN and follow-up: representative performance/speedup, real ZT
  release/install, Unity/MCP/device/consumer, real Index/Full Rebuild and
  <=600s acceptance. The synthetic 38.764s chain must not be interpreted as a
  real-project speedup or Full Rebuild result. Existing unrelated dirty and
  protected FixtureProject/configuration state was preserved.

Completed: TASK-101 implementation and independent frozen-scope review.
Next actor: User/Planner
Next action: decide narrow repair, deferral or risk acceptance for the P2 below;
no operational run is implied.

### Verifier Addendum — resdb.verifier.deep — 2026-10-15 — immutable

- Final frozen-scope verdict: **FAIL**.
- Evidence status: **COMPLETE** for the declared chain. The only finding is
  **P2**, and it is accepted as the current Planner finding.
- In `EnumerateFromInventory`, the mutable `(Source, Meta)` presence result from
  the pre-`ValidateInventoryIdentity` observation is passed into
  `ObserveResolvedPath` and used as the read-start state. The new observation
  owner reuses deterministic path strings correctly, but it does not reacquire
  presence and reparse state at the read boundary where the old `ObservePath`
  did so independently.
- This violates Full Rebuild v2 section 5.3 and TASK-101's constraint that a
  preceding identity/file-state observation must not substitute for a required
  later observation. The post-Inventory check cannot prove that the read did not
  cross a transient presence/reparse change in the intervening window.
- The focused evidence remains attributable: `task101-frozen01`, source snapshot
  `96297a3525b6cbb7375d988406dbd9be1821356901f6643596d11ea22f62528d`, primary
  12/12, adjacent 9/9, and zero-warning/error builds. Those tests do not inject
  a change in this specific read-start gap.
- No rerun, source mutation, task-card rewrite, or repair request was made by
  Verifier. Representative performance, ZT release/install, Unity/MCP, real
  Index/Full Rebuild and `<=600s` remain NOT RUN.

Completed: frozen-scope review correction recorded; TASK-101 remains blocked.
Next actor: User/Planner
Next action: choose a narrow read-boundary repair, defer/accept the P2, or revise
the contract before any operational measurement.

## Repair Attempt 1 — authorized 2026-10-15

User authorized one narrow repair and its subsequent read-only recheck. The
repair is limited to restoring an independent presence/reparse observation at
the actual source/meta read boundary in `ResourceObservation`/its direct
consumer, while retaining deterministic normalized/root/physical path reuse.
It must not remove or weaken Inventory pre/post identity checks, source/meta
stability checks, strong identity leases, exclusions, cancellation, fail-closed
semantics, or persistence behavior. No concurrency, parser, schema, memory,
timing, queue, UI, release, Unity, or operational changes are authorized.

The Coder may perform bounded in-scope compile/fixture corrections under the
existing task allowance. The frozen repair recheck covers the original P2 and
immediate production-path regression only; it preserves the original attempt
and evidence and does not authorize a new representative run. A semantic
conflict, protected-state impact, budget exhaustion, or failed recheck returns
to User/Planner without another automatic attempt.

Repair dispatch: Coder and subsequent Verifier completed. Repair result: PASS.

### Repair Attempt 1 Coder Result — resdb.coder.deep — 2026-10-15

- Functional verdict: PASS for the authorized P2 repair and immediate
  production-path regression.
- Evidence status: COMPLETE for the declared repair recheck. Representative
  speedup, Unity/runtime/device, release/install and real Index/Full Rebuild
  acceptance remain NOT RUN.
- Repair changed file:
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionManifestScanner.Path.cs`.
  Direct file SHA-256:
  `CA27284FF47F867835B0B90EF24BBEF69A75276B888E89AE9769D9024C9DF98A`.
  Frozen source snapshot SHA-256:
  `bbf5322bc73397d55e935fdc0efc65b7c7341d21b5d6c073a3542f3d0cc73e6b`.
- `EnumerateFromInventory` still resolves deterministic normalized logical,
  frozen root and physical source/meta paths once and retains independent
  pre-Inventory and post-read `ValidateInventoryIdentity` observations. The
  read consumer no longer accepts the pre-Inventory mutable presence tuple;
  `ObserveResolvedPath` reacquires presence and reparse state at its read-start
  boundary before branching to source/meta reads. Source/meta stability,
  strong identity lease, cancellation, exclusions, fail-closed handling,
  persistence and dispatch order are unchanged.
- Original frozen counts were primary 12/12 and adjacent 9/9. Repair counts
  are primary 12/12 and adjacent 9/9. No fixture or assertion was weakened or
  changed for this repair.
- Frozen repair command (single bounded chain; exit 0):
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-manifest-observation-reuse -HardTimeoutSeconds 600 -RunId task101-repair1-frozen01`.
  Production and Harness Release/win-x64 no-restore builds reported 0 warnings,
  0 errors. Evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task101-repair1-frozen01/result.json`;
  `status=success`, `elapsed_milliseconds=41653`, `original_error=none`,
  `cleanup_outcome=removed`, `persistent_environment=unchanged`, repository
  identity `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19`.
- Earlier failed development evidence and immutable original frozen
  PASS/Verifier FAIL history remain preserved. No Git stage/commit/push,
  Unity/MCP, release/install, operational run or unrelated dirty/protected
  state mutation was performed.

Completed: authorized Repair Attempt 1 Coder implementation and frozen
read-only recheck preparation.
Next actor: Verifier
Next action: independent read-only recheck of the original P2 and immediate
production-path regression, bound to `task101-repair1-frozen01` and source
snapshot `bbf5322bc73397d55e935fdc0efc65b7c7341d21b5d6c073a3542f3d0cc73e6b`.

### Repair Attempt 1 Verifier Result — resdb.verifier.deep — 2026-10-15 — immutable

- Final repair verdict: **PASS** for the authorized P2 and immediate production
  regression. Evidence status: **COMPLETE**. The original P2 is closed.
- Binding: `run_id=task101-repair1-frozen01`; evidence
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task101-repair1-frozen01/result.json`;
  `status=success`; elapsed `41653 ms`; `original_error=none`;
  `cleanup_outcome=removed`; `persistent_environment=unchanged`.
- Repository identity recomputed as
  `e8ea82a6fb89e027c2c87dddf97f7b164ca3b3ee481db4aa46786a8d8ecdbe19` and
  source snapshot as
  `bbf5322bc73397d55e935fdc0efc65b7c7341d21b5d6c073a3542f3d0cc73e6b`.
- `ObserveResolvedPath` now independently reacquires presence and reparse state
  at the actual source/meta read-start boundary. Deterministic paths remain
  reused, while pre/post Inventory identity checks, stability fingerprints,
  strong meta identity, exclusions, cancellation, fail-closed behavior,
  persistence and dispatch order remain intact.
- Primary remains 12/12, adjacent TASK-099 preparation remains 9/9, and
  Production/Harness Release builds remain 0 warnings/errors. No fixture or
  assertion was weakened. No further finding was identified.
- NOT RUN: real ZT/Unity/runtime/device/consumer, release/install, real Index /
  Full Rebuild, representative speedup/performance and `<=600s` acceptance.

Completed: TASK-101 Repair Attempt 1 and independent read-only recheck.
Next actor: User/Planner
Next action: decide a separately scoped representative ZT measurement; no such
run is authorized by this source repair closure.
