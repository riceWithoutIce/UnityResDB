# TASK-027: Implement the Source Epoch kernel

## Status

DONE

- Parent task: `none`
- Depends on: `TASK-021`, `TASK-022`, `TASK-023`, `TASK-024`, `TASK-025`
- Roadmap capability: `Source Epoch Convergence`, kernel slice only

## Execution Profiles

- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this slice combines zero-content strong identity capture,
  Watcher concurrency, deterministic bounded convergence, route ownership, and
  fail-closed proof issuance. It must remain correct under event races without
  expanding into production publication.

## Objective

Implement the reusable Source Epoch kernel frozen by
`docs/contracts/fast-full-rebuild-v1.md`. The kernel must establish a canonical
scope/configuration binding, compare zero-content initial and final
inventories, coalesce Watcher observations by logical path, return dirty paths
to their owning route, and issue a convergence proof only after a bounded
three-round state machine reaches a quiet and identity-stable result.

This task is deliberately limited to the deterministic kernel and generated
focused fixtures. It does not attach the kernel to the production Full Rebuild
path, change Service/Worker ownership, or publish a generation.

## Frozen Design

### Ownership boundary

- The kernel owns epoch state, inventory comparison, event coalescing, bounded
  quiet-window decisions, convergence-round accounting, and proof issuance.
- The caller owns Watcher lifetime, source-route execution, candidate storage,
  candidate validation, publication, and cleanup.
- Dirty-path content work remains with the existing route owner. The kernel may
  request route work through a narrow injected boundary, but it must not parse
  `.meta`, probe a source prefix, compute content Evidence, or invoke a Parser
  directly.
- A successful kernel result is only a source-convergence proof. It is not a
  publication token by itself and cannot mark or activate a generation.
- Production Worker integration and the final publication gate are a separate
  follow-up task.

### Canonical binding

- One immutable epoch binds the canonical project-relative roots, excludes,
  path-comparison rules, extension/classification policy identity, execution
  profile identity, and configuration hash supplied by the caller.
- Roots, excludes, classification policy, profile, or configuration changes
  during the epoch are `scope_or_configuration_drift` and fail closed.
- Paths are normalized, project-relative, contained by the frozen roots, and
  evaluated with the same path-comparison rules for Inventory and Watcher
  observations. Invalid, escaping, or ambiguous paths fail closed.
- Reparse boundaries remain rejected according to the existing project path
  safety contract. This task must not weaken containment checks.

### Zero-content Inventory

- Start the supplied Watcher observation boundary before beginning the initial
  Inventory. Tests must make this ordering observable.
- Initial and final Inventory entries contain the canonical logical path,
  classification key, source presence/identity, and `.meta`
  presence/identity required by the frozen scope.
- Strong identities reuse the exact existing `strong_identity_v1` inputs:
  volume serial, 128-bit file ID, creation/last-write/change UTC ticks, logical
  length, and delete-pending state. Do not introduce a weaker timestamp-only
  identity or a second identity format.
- Each Inventory reads exactly zero source content bytes and exactly zero
  `.meta` content bytes. It must not open or reuse a content stream, parse
  `.meta`, probe a prefix, compute a content hash, or call a class-owned Parser.
- Classification used by Inventory must come from the frozen path/extension
  policy or caller-owned route metadata. If classification requires content or
  `.meta`, the path is dirty work for its route; Inventory must not perform the
  classification itself.
- Inventory comparison is deterministic and independent of filesystem
  enumeration order. Added, removed, renamed, reclassified, or identity-changed
  paths are dirty.
- Missing or unavailable complete strong identity fails closed. There is no
  weak-identity, prefix-probe, content-read, or partial-scope fallback.

### Watcher observations and dirty routing

- Coalesce create, change, delete, and both sides of rename observations by
  canonical logical path. Duplicate events do not create duplicate route work.
- Compare the coalesced event set with Inventory differences. The union is the
  dirty set for the next bounded round.
- Each dirty path is dispatched once per round to the route selected by the
  frozen classification policy. A rename may dirty both old and new logical
  paths.
- Events observed while route work is running remain part of the epoch and are
  considered by the next comparison; they must not be cleared prematurely.
- Watcher overflow or Watcher error fails closed immediately. It must not become
  a full-scope retry, silent fallback, reduced scope, or successful proof.

### Bounded convergence state machine

- The initial candidate-build interval is followed by convergence comparison
  round 1. If it is dirty, round 2 reroutes that dirty set and compares again;
  if still dirty, round 3 reroutes and compares once more.
- Three comparison rounds are the absolute maximum. A dirty result after round
  3 is `source_epoch_non_convergent` and fails closed.
- Every round uses a validated finite quiet window and finite round deadline
  supplied by the caller. Waiting stops as soon as the quiet window is
  satisfied; it must not always consume the full deadline.
- Tests use an injected monotonic clock/manual scheduler and deterministic
  Watcher/route doubles. Do not add long sleeps, polling loops, or timing-flaky
  fixtures.
- Cancellation is observed during Inventory, route dispatch, and quiet waiting.
  It produces a distinct cancelled outcome and no convergence proof.
- Inventory failure, route failure, identity drift, binding drift, Watcher
  overflow/error, deadline expiry, and non-convergence produce distinct
  fail-closed reason codes and no convergence proof.
- Blocked is reserved for a case where owned termination or evidence cannot be
  proven. Do not translate an ordinary deterministic failure into blocked.

### Result and measurement boundary

- The kernel returns a strict result containing the terminal outcome/reason,
  frozen binding identity, round count, inventory entry counts, coalesced event
  count, dirty-path count per round, route-dispatch count, quiet-wait duration,
  and explicit source/meta Inventory content bytes.
- Successful convergence requires both Inventory content-byte counters to be
  exactly zero and produces one immutable proof bound to the final Inventory
  and frozen scope/configuration identity.
- Failed, cancelled, or blocked results contain no proof.
- The result must expose enough deterministic data for the later production
  integration to populate the existing `epoch_convergence` measurement slot.
  This task does not mark that production slot valid or change its durable
  schema.

## Scope

- Add the Source Epoch kernel and focused contract fixtures under
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`.
- Reuse or narrowly extend `BoundedWatcherAccumulator.cs` only when required by
  the frozen kernel boundary.
- Reuse existing Stable Reader strong-identity primitives without changing
  their public contract.
- Add one `focused-source-epoch-kernel` dispatch entry to the existing
  validation harness.
- Update only directly affected generic contract documentation if an
  implementation-level name must be recorded; do not redesign the frozen Fast
  Full Rebuild contract.

## Constraints

- Use generic library wording. Do not record consumer names, private project
  paths, source names, source content, machine identifiers, process IDs, or
  session IDs.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it.
- Do not launch Unity, create a Unity project, start a background Unity process,
  or use, reconnect, or reconfigure Unity MCP. Notify the User if an unexpected
  Unity prerequisite appears.
- Use only bounded generated fixtures. Do not enumerate or read Fixture,
  representative, external, or other real project resources.
- Do not deploy Runtime, issue an index command, run Full Rebuild or Forensic
  Capture, or publish/replace an active generation.
- Do not implement background polling, unbounded waits, automatic retries, or
  hidden fallback behavior.
- Do not stage, commit, or push. Preserve all existing local-only, Fixture,
  package/settings/bootstrap, generated-evidence, historical task-card, and
  unrelated dirty state.

## Non-goals

- Integrating Source Epoch into `ProductionIndexJob` or the production Worker.
- Moving manifest construction from Service to Worker.
- Changing Service-level automatic-maintenance Watcher behavior.
- Changing Worker candidate validation, publication, active-pointer, or cleanup
  ownership.
- Implementing the Global Capacity Governor or changing Worker/Parser counts.
- Changing identity-only, ordinary YAML, or large-YAML route semantics.
- Selecting production quiet-window/deadline defaults or exposing user
  settings.
- Runtime deployment, Unity/MCP validation, real-resource testing, projection,
  performance acceptance, full regression, or release work.

## Acceptance Criteria

- [ ] Watcher observation is provably active before the initial Inventory and
  remains active through the terminal comparison.
- [ ] Initial and final Inventories use canonical paths, classification keys,
  and complete existing strong identities while reading exactly zero source
  and `.meta` content bytes.
- [ ] Enumeration order does not affect Inventory identity or dirty-path
  selection.
- [ ] Create/change/delete/rename and Inventory differences coalesce into the
  correct per-round path set, and each dirty path returns to exactly one owning
  route per round.
- [ ] A quiet unchanged source converges in round 1 and stops waiting when the
  quiet window is satisfied.
- [ ] Changes during route execution are retained for the next comparison; a
  source that settles converges within the bounded rounds.
- [ ] Round 3 is the hard maximum. Continued changes fail with
  `source_epoch_non_convergent` and issue no proof.
- [ ] Watcher overflow/error, weak or missing identity, scope/configuration
  drift, path ambiguity/escape, route failure, Inventory failure, deadline, and
  cancellation each fail closed with the expected distinct outcome/reason and
  no proof.
- [ ] Result counters and durations are deterministic and internally
  consistent; successful Inventory source/meta content-byte counters are zero.
- [ ] The kernel cannot publish, activate, replace, or mark a generation, and
  existing production `epoch_convergence` measurement remains unavailable.
- [ ] The affected Release build and the single
  `focused-source-epoch-kernel` suite pass with no warning or error.

## Verification

- Build the affected validation harness in `Release` for `win-x64` with the
  locked toolchain, `--no-restore`, isolated artifacts, one MSBuild node, and
  shared compilation disabled.
- Run exactly one deterministic `focused-source-epoch-kernel` suite.
- The selector may include only the new kernel fixtures and the directly
  adjacent existing bounded Watcher accumulator cases needed to prove no
  regression.
- Use generated small files and injected identity/event/clock/route doubles;
  do not create a large payload or inspect a real resource tree.
- Expected duration: `<= 10 minutes`; stop and notify the User if the bound is
  reached. Do not retry automatically.
- Do not request or run a full regression by default.

## Result

Coder and Verifier append concise changed-file, verification, original-error,
and remaining-risk results here.

## Next

- Actor: Coder (`resdb.coder.deep`)
- Action: Implement only this frozen kernel slice, run the listed focused
  verification once, append the Coder result, and hand the stable snapshot
  directly to `resdb.verifier.deep` without staging, committing, or pushing.

### Coder Result - 2026-09-11 Attempt 1

- Status: `PARTIAL`. The frozen Source Epoch kernel and deterministic fixtures
  are present, but the single authorized `--no-restore` build failed before
  compilation because the new isolated intermediate root had no restored
  assets. The focused selector was therefore not run and this snapshot is not
  handed to Verifier as passing evidence.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `b385765723756691a8c9708f51742701be1ddce2`, staging empty. The complete
  Project Service validation-source snapshot before the build was
  `sha256:c4f6a8ab10193a3aff4b1a2adf00e5a7be9d75ad040cfc72dcdd6de23d74b66d`.
- Changed implementation files:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochKernel.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochKernelContractTests.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - this task card, only for this append-only Result
- Kernel boundary: one immutable canonical binding covers roots, excludes,
  comparison rules, classification-policy identity, execution-profile
  identity, and configuration hash. Inventory accepts only complete existing
  `strong_identity_v1` signatures and rejects any reported source or meta
  content read. Watcher sequence cursors and an atomic terminal seal preserve
  events observed during route work or proof issuance. Dirty paths are sorted,
  coalesced, and sent once per round to one policy-bound route owner. An
  injected monotonic scheduler owns finite quiet waits and the third comparison
  is the hard non-convergence boundary.
- Result boundary: converged results expose the frozen binding, initial/final
  inventory counts, round observations, raw and coalesced Watcher counts,
  per-round dirty counts, successful route-dispatch count, quiet duration, and
  explicit zero-content counters. Only convergence can create the immutable
  `source-epoch-convergence-proof-v1`; the proof has no generation or
  publication authority. Failure, cancellation, or blocked outcomes carry no
  proof, and the production `epoch_convergence` measurement remains
  `unavailable`.
- Focused fixtures added: `11` deterministic cases cover Watcher-before-
  Inventory ordering, enumeration-order independence, zero-content capture,
  create/change/delete/rename and source/meta coalescing, reclassification,
  route ownership, route-time and terminal-seal races, round-three
  non-convergence, Watcher error/overflow, weak/missing/delete-pending identity,
  binding drift, path escape/exclusion/case ambiguity, Inventory/content/route
  failure, deadline, cancellation, and proof/publication separation.
- Static checks: the three affected C# files passed Roslyn syntax parsing
  `3/3`; `git diff --check` exited `0` with only pre-existing line-ending
  notices; the generic disclosure scan found no local path, machine, or
  consumer identifier in the new sources. Dependency tasks `TASK-021` through
  `TASK-025` were confirmed `DONE`. A preliminary direct SDK Roslyn load emitted
  an assembly-manifest mismatch; it did not compile or execute product code,
  and the compatible in-process syntax pass above completed successfully.
- Lock evidence before build: all nine existing Project Service, Aggregator,
  Provider, and Stable Reader runtime/harness lock digests matched the frozen
  values. No restore or dependency update was run.
- Build: exactly one pinned .NET SDK `10.0.300` locked
  `Release`/`win-x64` `--no-restore` build was invoked with isolated artifacts,
  one MSBuild node, build parallelism disabled, and shared compilation disabled.
  Exit `1`; warnings `0`; errors `1`; elapsed build time `0.55s`.
- Original build error: `NETSDK1004`: `project.assets.json` was not found in
  the newly allocated isolated Project Service intermediate output; package
  restore is required to generate it. The shared validation cache contains
  packages and HTTP/offline cache state, but no reusable per-project restored
  intermediate assets. No forbidden restore or fallback to protected generated
  artifacts was attempted.
- Cleanup/evidence: the owned run
  `task027-source-epoch-kernel-attempt-1` was removed by the terminal `finally`
  boundary with `cleanup_outcome=removed` and no cleanup error. Its bounded
  receipt is retained at
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task027-source-epoch-kernel-attempt-1/result.json`.
- `NOT RUN`: `focused-source-epoch-kernel`; any build retry or restore; other
  focused suites; full contracts/regression; Unity or Unity MCP; Runtime
  deployment; index commands; Full Rebuild; publication; real, Fixture,
  representative, or external resources; and performance validation.
- Protected state: existing local configuration, Fixture package/settings and
  bootstrap changes, generated evidence, historical task cards, and unrelated
  dirty state were not read for validation, cleaned, staged, committed, or
  pushed. No Git add, commit, reset, clean, or push was run.
- Remaining risk: semantic compilation and the required `11/11` focused result
  remain unproven. A new explicit authorization must provide one locked restore
  into a fresh owned validation run before a new source-bound build/selector
  attempt; reusing the protected Fixture artifact tree would violate this task.
- Completed: frozen implementation, deterministic fixtures, selector dispatch,
  bounded static checks, the single authorized build attempt, terminal cleanup,
  and immutable `PARTIAL` handoff.
- Next actor: `User/Planner`.
- Next action: decide whether to authorize one pinned locked-mode restore plus
  a fresh single build and `focused-source-epoch-kernel` run. Do not send this
  uncompiled `PARTIAL` snapshot to `resdb.verifier.deep`.

### Planner Authorization - 2026-09-11 Attempt 2

- User decision: authorize one fresh, bounded validation attempt to close the
  compilation and focused-suite evidence missing from Attempt 1.
- Coder may allocate one new owned validation run and execute one pinned SDK
  restore in locked mode. Restore outputs must remain inside that run's
  isolated intermediate/artifact roots, must use the existing reviewed lock
  files, and must not update dependencies or lock files.
- If restore succeeds, execute exactly one `Release`/`win-x64` build with
  `--no-restore`, one MSBuild node, build parallelism disabled, and shared
  compilation disabled.
- If that build succeeds, execute exactly one
  `focused-source-epoch-kernel` selector against the same source-bound output.
- Stop on the first restore, build, selector, ownership, or cleanup failure. Do
  not retry automatically or fall back to protected Fixture/generated output.
- Retain only bounded evidence and apply the task's owned-run cleanup rules.
- All original exclusions remain: no Unity/MCP, Runtime deployment, real
  resources, index operation, Full Rebuild, unrelated suite, full regression,
  staging, commit, or push.
- Next actor: Coder (`resdb.coder.deep`).
- Next action: perform only this authorized Attempt 2, append an immutable Coder
  Result, and, if the build and focused selector pass, hand the stable snapshot
  directly to `resdb.verifier.deep` for frozen-scope review.

### Coder Validation Result - 2026-09-11 Attempt 2

- Status: `COMPLETE` for the authorized compilation and focused-validation
  continuation. The source-bound locked restore, Release build, and single
  focused selector all passed without a restore, build, or selector retry.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `b385765723756691a8c9708f51742701be1ddce2`, staging empty. The complete
  Project Service validation-source snapshot remained
  `sha256:c4f6a8ab10193a3aff4b1a2adf00e5a7be9d75ad040cfc72dcdd6de23d74b66d`,
  exactly matching Attempt 1. Attempt 2 made no implementation change; this
  task card received only this append-only Result.
- Lock evidence: all nine existing Project Service, Aggregator, Provider, and
  Stable Reader runtime/harness lock digests matched admission values before
  validation and after terminal recovery. No lock file, dependency version,
  feed policy, or cache policy changed.
- Restore: exactly one pinned .NET SDK `10.0.300` restore in locked mode used
  the reviewed lock files and shared package/HTTP/offline caches while writing
  all project intermediate outputs below the fresh owned run. Exit `0`; five
  source-bound projects restored; no lock drift.
- Build: exactly one source-bound `Release`/`win-x64` `--no-restore` build used
  the same owned run, one MSBuild node, disabled build parallelism, and disabled
  shared compilation. Exit `0`; warnings `0`; errors `0`; elapsed build time
  `18.54s`.
- Focused selector: exactly one invocation of
  `focused-source-epoch-kernel` used the assembly from that build and a generated
  non-Unity root containing only empty `Assets`, `Packages`, and
  `ProjectSettings` directories. Exit `0`; fixtures `11/11`; retained output:
  `Focused Source Epoch kernel fixtures: 11/11`.
- Focused evidence covers Watcher-before-Inventory ordering, zero-content
  strong-identity inventories, order-independent comparison, event and rename
  coalescing, route ownership, route-time and terminal-seal event retention,
  bounded convergence, distinct fail-closed reasons, deterministic quiet
  timing, and proof/publication separation.
- Terminal evidence note: after the successful selector, the validation
  wrapper attempted to read `Count` from the scalar single-line selector
  output and raised `ParentContainsErrorRecordException`. This occurred before
  canonical completion or any cleanup call. No restore, build, selector, or
  product check was rerun. A separate terminal-only recovery revalidated the
  frozen source, lock cache, canonical root/run ownership, owner PID/start
  identity, path containment, and reparse boundary; after the original owner
  process had exited, the first actual cleanup call used the authorized
  abandoned-owner boundary and removed the exact owned run.
- Cleanup/evidence: `cleanup_outcome=removed`, the run no longer exists, and
  the bounded receipt retains both the passing `11/11` output and the recovered
  wrapper error at
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task027-source-epoch-kernel-attempt-2/result.json`.
  Its end-to-end elapsed value including terminal recovery is `123095ms`.
- Original terminal wrapper error:
  `The property 'Count' cannot be found on this object.` This is validation
  orchestration evidence only; tracked scripts and product sources were not
  changed to repair it.
- `NOT RUN`: any retry; adjacent Watcher or other focused suites; full
  contracts/regression; Unity or Unity MCP; Runtime deployment; index commands;
  Full Rebuild; publication; real, Fixture, representative, or external
  resources; and performance validation.
- Protected state: existing local configuration, Fixture package/settings and
  bootstrap changes, generated evidence, historical task cards, and unrelated
  dirty state were not cleaned, staged, committed, or pushed. No Git add,
  commit, reset, clean, or push was run.
- Remaining risk: this task proves only the reusable deterministic kernel. It
  does not establish production Worker integration, generation publication,
  production `epoch_convergence` availability, real-resource behavior, or full
  regression acceptance. The scalar-output completion issue remains an
  untracked validation-caller follow-up and did not alter the one passing
  source-bound build or selector result.
- Completed: the authorized single restore/build/focused-selector chain,
  terminal owner-validated cleanup recovery, bounded evidence, and immutable
  handoff.
- Next actor: `resdb.verifier.deep`.
- Next action: perform a read-only frozen-scope TASK-027 review against source
  snapshot
  `sha256:c4f6a8ab10193a3aff4b1a2adf00e5a7be9d75ad040cfc72dcdd6de23d74b66d`,
  the `11/11` focused result, zero-warning build, lock stability, and recovered
  terminal cleanup evidence. Do not expand into production integration,
  unrelated suites, Unity, real resources, or full regression.

### Verifier Result - 2026-09-11 Attempt 2

- Verdict: `FAIL`. This is a frozen-scope `P1`, not a current product
  `BLOCKER`, because the kernel is not integrated into production Full Rebuild.
- Finding: after the terminal Watcher seal succeeds and the final dirty set is
  empty, the kernel creates a convergence proof without revalidating the frozen
  binding or observing cancellation at that terminal boundary.
- Deterministic exposure: the existing Watcher test double can mutate the
  binding or cancel from its first-seal callback without producing another
  Watcher event; the current implementation still returns `converged` with a
  proof.
- Consequence: scope/configuration drift can escape the required fail-closed
  result, cancellation can escape its distinct terminal outcome, and a proof
  can be issued for a failed or cancelled epoch.
- The remaining frozen checks passed or were internally consistent: exact
  source snapshot, lock digests, selector dispatch, `11/11` Attempt 2 receipt,
  cleanup ownership, and empty staging. Verifier did not rerun restore, build,
  selector, or any excluded operation.
- Residual evidence note: the bounded receipt is not a complete command
  transcript and therefore does not independently prove historical invocation
  count. This does not cause the frozen-scope failure.

### Planner Authorization - 2026-09-11 Attempt 3

- User decision: authorize one narrow repair attempt for the single terminal
  boundary P1 above.
- After a successful terminal seal has been observed and the recomputed dirty
  set is empty, the kernel must observe cancellation and revalidate the same
  frozen binding before it may create a convergence proof.
- Cancellation observed at that boundary must return the existing distinct
  cancelled outcome with no proof. Frozen-binding mismatch must return the
  existing scope/configuration-drift failure with no proof.
- Add exactly the directly adjacent deterministic coverage needed to inject
  binding mutation and cancellation from the terminal-seal callback. Each case
  must assert its terminal outcome/reason and absence of a proof.
- Preserve all existing Source Epoch semantics, result schema, three-round
  bound, zero-content Inventory rule, Watcher behavior, route ownership, and
  production `epoch_convergence=unavailable` boundary.
- Verification is limited to one fresh owned validation attempt: one pinned
  locked-mode restore if the isolated run requires it, one
  `Release`/`win-x64` build with `--no-restore`, and one
  `focused-source-epoch-kernel` selector. Stop on first failure and do not retry
  automatically.
- Do not run another audit, unrelated suite, full regression, Unity/MCP,
  Runtime deployment, real resources, index operation, Full Rebuild, production
  integration, staging, commit, or push.
- Next actor: Coder (`resdb.coder.deep`).
- Next action: implement only this authorized terminal-boundary repair, append
  an immutable Coder Repair Result, and hand the stable snapshot directly to
  `resdb.verifier.deep` for a finding-only recheck.

### Coder Repair Result - 2026-09-11 Attempt 3

- Status: `COMPLETE` for the authorized terminal proof-boundary repair. After a
  successful Watcher seal and an empty recomputed dirty set, the kernel now
  observes cancellation and revalidates the immutable frozen binding before it
  can create a convergence proof.
- Source identity: branch `codex/resdb-development`, base/HEAD
  `b385765723756691a8c9708f51742701be1ddce2`, staging empty. The complete
  Project Service validation-source snapshot is
  `sha256:30b7c377e2b8e9962a029faebf3b0752f7221dc5b1722c0d34301dc154808c54`.
- Changed files in this repair:
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochKernel.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochKernelContractTests.cs`
  - this task card, only for this append-only Result
- Repair semantics: cancellation injected from the terminal-seal callback now
  returns the existing `cancelled` outcome/reason with no proof. A binding
  mutation injected from the same boundary returns the existing
  `scope_or_configuration_drift` failure with no proof. Result schema, round
  accounting, Inventory, Watcher, route, and publication boundaries are
  unchanged.
- Focused coverage: exactly two adjacent deterministic fixtures were added.
  Both prove that the Watcher sealed successfully, then assert the required
  terminal outcome/reason and `Proof == null` for terminal binding drift and
  terminal cancellation respectively. The focused suite now contains `13`
  fixtures.
- Lock evidence: all nine existing Project Service, Aggregator, Provider, and
  Stable Reader runtime/harness lock digests remained unchanged through the
  validation chain. No lock file, dependency version, feed policy, or cache
  policy changed.
- Restore: exactly one pinned .NET SDK `10.0.300` restore ran in locked mode in
  the fresh owned Attempt 3 workspace. Exit `0`; five source-bound projects
  restored; no lock or source drift.
- Build: exactly one source-bound `Release`/`win-x64` `--no-restore` build used
  one MSBuild node with build parallelism and shared compilation disabled.
  Exit `0`; warnings `0`; errors `0`; elapsed build time `16.66s`.
- Focused selector: exactly one `focused-source-epoch-kernel` invocation used
  the assembly from that build and a bounded generated non-Unity root. Exit
  `0`; fixtures `13/13`; retained output:
  `Focused Source Epoch kernel fixtures: 13/13`.
- Cleanup/evidence: the owned run was removed, no cleanup or evidence error was
  reported, and the bounded success receipt is retained at
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task027-source-epoch-kernel-attempt-3/result.json`.
  End-to-end validation elapsed time was `23901ms`.
- Original validation error: `none`. Before run allocation, one read-only
  admission formatting command exited `1` because it accessed `Count` directly
  on a scalar property collection. It did not allocate a workspace or invoke
  restore, build, selector, or product code; the corrected bounded metadata
  query then recorded the source snapshot and nine lock digests.
- `NOT RUN`: any retry; adjacent Watcher or unrelated focused suites; full
  contracts/regression; Unity or Unity MCP; Runtime deployment; index commands;
  Full Rebuild; production integration; publication; real, Fixture,
  representative, or external resources; and performance validation.
- Protected state: existing local configuration, Fixture package/settings and
  bootstrap changes, generated evidence, historical task cards, and unrelated
  dirty state were not cleaned, staged, committed, or pushed. No Git add,
  commit, reset, clean, or push was run.
- Remaining risk: this repair proves the terminal gate only in the reusable
  deterministic kernel. Production Worker integration, generation publication,
  production `epoch_convergence` availability, real-resource behavior, and full
  regression acceptance remain outside TASK-027.
- Completed: the narrow terminal-boundary repair, two deterministic fixtures,
  the single authorized restore/build/selector chain, owner-validated cleanup,
  and immutable evidence handoff.
- Next actor: `resdb.verifier.deep`.
- Next action: recheck only the Attempt 2 P1 at the terminal proof boundary and
  its two adjacent fixtures against the bound source snapshot and Attempt 3
  receipt. Do not expand into another audit, production integration, unrelated
  suites, Unity, real resources, or full regression.

### Verifier Repair Recheck - 2026-09-11 Attempt 3

- Verdict: `PASS`; new findings: `none`.
- Reviewed branch/HEAD: `codex/resdb-development` at
  `b385765723756691a8c9708f51742701be1ddce2`; staging was empty.
- Reviewed source snapshot:
  `sha256:30b7c377e2b8e9962a029faebf3b0752f7221dc5b1722c0d34301dc154808c54`.
- The Attempt 2 P1 is closed. After terminal Watcher seal and an empty
  recomputed dirty set, the kernel observes cancellation, revalidates the same
  frozen binding, and only then creates a convergence proof.
- Terminal cancellation returns the existing cancelled outcome/reason with no
  proof. Terminal binding mutation returns
  `scope_or_configuration_drift` with no proof.
- The two new deterministic fixtures inject from the terminal-seal callback,
  prove successful sealing, and assert the exact outcome/reason and absent
  proof. The original 11 fixtures remain; the focused suite is now 13 cases.
- No assertion weakening or adjacent regression was found in result/proof
  schema, the three-round hard limit, zero-content Inventory, Watcher handling,
  route ownership, selector isolation, or the non-publication boundary.
- The nine lock digests remained stable. The bounded Attempt 3 receipt reports
  success, `13/13`, no original error, and removed owned-run cleanup; the owned
  run no longer exists.
- Verifier remained read-only and did not rerun restore, build, or selector.
  Other suites, full regression, production integration, Unity/MCP, Runtime
  deployment, real resources, Full Rebuild, and performance validation remain
  `NOT RUN` by scope.
- Residual evidence note: the bounded receipt is not a complete command
  transcript and cannot independently prove historical invocation count. This
  does not affect the finding-only PASS.

### Planner Closure - 2026-09-11

- Closure decision: `PASS`; TASK-027 is `DONE` for the frozen reusable Source
  Epoch kernel slice.
- The implementation is eligible for a later User-authorized persistence
  commit. No commit, staging, or push is performed by this closure.
- Remaining work is explicitly outside TASK-027: production Worker integration,
  generation publication gating, production `epoch_convergence` evidence,
  real-resource behavior, full regression, and performance acceptance.
- Next actor: `User/Planner`.
- Next action: decide whether to persist the TASK-027 slice, then align the
  separate Source Epoch production-integration task before Global Capacity
  Governor work begins.
