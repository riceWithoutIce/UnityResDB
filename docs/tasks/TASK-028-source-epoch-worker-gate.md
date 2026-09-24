# TASK-028: Integrate the Source Epoch Worker gate

## Status

DOING

- Parent task: `none`
- Depends on: `TASK-021`, `TASK-022`, `TASK-023`, `TASK-024`, `TASK-025`,
  `TASK-027`
- Roadmap capability: `Source Epoch Convergence`, Worker-integration slice

## Execution Profiles

- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this task changes a cross-process request boundary,
  Watcher and Manifest ordering, provisional candidate lifetime, dirty-path
  replacement, atomic publication admission, failure recovery, and durable
  evidence. These ownership transitions require deep reasoning.

## Objective

Integrate the reusable Source Epoch kernel into an internal Fast Full Rebuild
Worker path. A Fast Worker must start job-local Watcher observation before its
initial zero-content Inventory and before Manifest scanning, keep all candidate
state provisional while dirty paths converge through their existing route
owners, and make a matching Source Epoch convergence proof a mandatory input to
candidate publication.

This task establishes the production-shaped Worker gate with bounded generated
integration fixtures. It does not expose or activate a user-facing Fast command,
deploy Runtime, or run a real Full Rebuild. The later Fast Full Rebuild
Integration Closure remains responsible for activating the complete command,
result, measurement, and migration surface.

## Frozen Design

### Single ownership chain

- The Worker is the sole owner of the job-local Watcher, Source Epoch kernel,
  Manifest, provisional candidate, candidate validation, publication gate, and
  generation publication.
- The Service owns admission, immutable request creation, Worker launch, and
  process lifecycle only. It must not issue a separate publication approval or
  act as the source-epoch authority.
- Existing host-level Watchers continue to own later automatic-maintenance
  scheduling. Their accumulated events are not evidence for a Fast job and may
  not satisfy, replace, or weaken its job-local Source Epoch.
- There is no Service/Worker two-phase publication handshake. Publication stays
  in one Worker ownership chain so proof, validation, atomic switch, result,
  cancellation, and cleanup cannot disagree across two live owners.

### Versioned Fast handoff

- Preserve `resdb-index-worker-request-v3` field meanings and behavior exactly
  for existing legacy/full and incremental requests. Do not reinterpret its
  required Service-built Manifest as a Worker-built Manifest.
- Introduce a distinct strict Fast handoff with schema
  `resdb-index-worker-fast-handoff-v1`.
- The handoff binds `fast_full_rebuild_v1`,
  `fast_full_rebuild_profile_v1`, and `fast_full_rebuild_result_v1` identities;
  job, generation, and Worker launch identities; canonical project/scope and
  configuration identities; roots and excludes; path comparison and
  classification-policy identities; attempt settings; and the execution
  profile.
- The Fast handoff contains no prebuilt Manifest descriptor or Manifest
  receipt. Its canonical request digest binds the exact handoff consumed by the
  Worker.
- Missing, unknown, duplicate, malformed, noncanonical, foreign, mismatched,
  or unsupported fields fail closed before Watcher or source-tree access.
- The internal Fast handoff may be constructed and invoked by focused generated
  fixtures. No Window, CLI, MCP, external request, or automatic maintenance
  path may emit it in this task.

### Watcher-first Worker Manifest

- The Worker resolves and validates the frozen roots/excludes without opening
  source or `.meta` content.
- It creates one job-local bounded Watcher set and supplies it to the Source
  Epoch kernel. Watcher observation must be active before the kernel begins the
  initial Inventory.
- The initial Inventory remains the TASK-027 zero-content Inventory. Only after
  it completes may the kernel's initial route-build callback run the existing
  production Manifest scanner.
- The Manifest is published only under the Worker's positively owned job
  staging. It is bound to the same scope/configuration/plan identity as the
  Fast handoff and Source Epoch.
- The Service must not enumerate the resource tree, read `.meta`, hash source,
  or publish a Manifest for the Fast handoff. Existing v3 paths retain their
  current behavior.
- Ordering must be observable in tests as: validated handoff, job-local Watcher
  active, initial zero-content Inventory, Worker Manifest scan, provisional
  candidate build.

### Provisional candidate and dirty routes

- Open one existing single-Writer candidate for the Fast job and keep it
  provisional across the initial build and all Source Epoch convergence rounds.
- Initial Manifest records use the existing resource-class routes and Evidence
  semantics from TASK-024 and TASK-025. Large YAML retains its existing v4
  ownership and does not fall back to the ordinary route.
- Watcher and Inventory differences produce canonical dirty paths through the
  TASK-027 kernel. Each path returns exactly once per round to the route selected
  by the frozen classification policy.
- Added paths are scanned and inserted through their owned route. Deleted paths
  remove their provisional asset, Facts, edges, and Evidence. Rename dirties
  both old and new paths. Identity or classification changes replace the prior
  provisional contribution with the newly validated route contribution.
- A path replacement must be atomic at the single SQLite Writer boundary. No
  stale Fact, edge, identity, attempt, catalog count, or Evidence may survive a
  successful replacement or deletion.
- If a narrow path-scoped replacement primitive is absent, add it to the
  existing Aggregator command boundary with focused transactional fixtures. Do
  not add a second Writer, mutate the active generation, or bypass FactBatch and
  backpressure ownership.
- Do not silently rebuild the complete Manifest/candidate when the dirty set is
  path-addressable. Watcher overflow, ambiguous scope-wide invalidation, or an
  unrouteable path fails closed; it is not a full-rescan fallback.
- Candidate catalog completion and final Aggregator completion occur only after
  Source Epoch returns a valid convergence proof. Facts remain provisional
  before that boundary.

### Publication gate and evidence

- Candidate validation runs only after convergence and Aggregator completion.
  Both a valid complete candidate and a valid Source Epoch proof are required.
- Wrap the existing immutable generation publisher with a gate that requires
  the exact in-memory proof produced for this job. No overload or alternate Fast
  call path may publish without the proof.
- Before publication, revalidate cancellation, request digest, frozen binding,
  proof schema/identity, final Inventory identity, generation, and candidate
  status. A mismatch fails closed before the active pointer changes.
- Persist a strict canonical job-owned
  `resdb-source-epoch-worker-receipt-v1` before publication. It binds the Fast
  handoff digest, job/launch/generation, binding identity, proof schema/digest,
  final Inventory identity, outcome/reason, round and dirty/dispatch counters,
  quiet-wait duration, and the exact zero source/meta Inventory-content byte
  counters.
- The publication gate rereads and validates the receipt from a stable byte
  snapshot and binds its SHA-256 to the terminal Worker outcome. A missing,
  malformed, noncanonical, mismatched, or replaced receipt cannot authorize
  publication.
- This receipt is the source for the later production
  `epoch_convergence` measurement. TASK-028 must not relabel the existing
  unavailable production measurement or introduce the final user-facing Fast
  result prematurely.
- The receipt and aggregate telemetry contain no source paths, source content,
  consumer identity, machine identity, user identity, PID, or unbounded event
  list.

### Failure, cancellation, recovery, and cleanup

- Kernel `cancelled` maps to a distinct Worker cancellation outcome. Kernel
  failed or blocked results remain distinguishable and never carry a proof or
  authorize publication.
- Watcher error/overflow, scope/configuration drift, weak identity, route
  failure, Manifest failure, non-convergence, invalid receipt, invalid
  candidate, deadline, or cancellation preserves the previous active
  generation.
- Every terminal path stops and disposes the job-local Watcher, releases route
  streams, Parser sessions, queues, SQLite Writer/connection/transaction state,
  and cleans only positively owned staging.
- Cancellation remains observable during Manifest scan, initial route work,
  dirty replacement, quiet waiting, candidate completion/validation, receipt
  publication, and the final pre-publication gate.
- A crash or injected failure before atomic generation publication leaves the
  prior generation active and cannot be recovered as published. A post-commit
  recovery may accept publication only when generation, request, receipt,
  proof, candidate, and existing lifecycle identities all close exactly.
- Existing post-launch fail-closed recovery and single-Worker ownership must not
  be weakened. The Service must not fabricate a service-terminal success when a
  Fast Worker result or Source Epoch receipt is missing.

## Scope

- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochKernel.cs`
  only for a narrow integration boundary if required; do not weaken its frozen
  kernel contract.
- Fast request/receipt codecs and strict validation in the existing Project
  Service protocol module or narrowly named adjacent files.
- Worker-side job-local Watcher, Inventory, Manifest, route, candidate, receipt,
  publication-gate, recovery, and cleanup integration in the existing Project
  Service/Worker modules or narrowly named adjacent files.
- The existing Aggregator command boundary only if required for atomic
  path-scoped provisional replacement/removal.
- One generated focused suite and one dispatch selector named
  `focused-source-epoch-worker-gate`.
- Directly affected generic contract documentation only if an implementation
  schema or error code must be recorded. Do not redesign
  `fast-full-rebuild-v1`.

## Constraints

- Use generic library wording. Do not record a consumer name, private project
  path, source name/content, machine identifier, process identifier, or session
  identifier.
- Do not query AIServer Memory or Wiki unless the User explicitly requests it.
- Do not launch Unity, create a Unity project, start a background Unity process,
  or use, reconnect, or reconfigure Unity MCP. Notify the User if an unexpected
  Unity prerequisite appears.
- Use bounded generated fixtures under the owned validation root. Do not
  enumerate or read Fixture, representative, external, or other real project
  resources.
- Do not deploy Runtime, issue an external index command, run Full Rebuild or
  Forensic Capture, or activate a Window/CLI/MCP command.
- Preserve existing v3 request/result compatibility, old-generation read-only
  compatibility, single Worker, single Writer, bounded queue/backpressure,
  atomic publication, rollback, and cleanup contracts.
- Do not implement unbounded waits, polling, automatic retries, a whole-scope
  dirty fallback, a second publication owner, or hidden behavior degradation.
- Do not stage, commit, or push. Preserve all existing local-only, Fixture,
  package/settings/bootstrap, generated-evidence, historical task-card, and
  unrelated dirty state.

## Non-goals

- Exposing or activating `fast_full_rebuild_v1` in Unity UI, CLI, MCP, external
  control, or automatic maintenance.
- Replacing or changing existing v3 legacy/full or incremental execution.
- Implementing the Global Capacity Governor or changing Worker/Parser counts.
- Tuning identity-only, ordinary YAML, or large-YAML concurrency/performance.
- Finalizing `fast_full_rebuild_result_v1`, projection thresholds, migration
  activation, or a user-facing `epoch_convergence` measurement.
- Runtime deployment, Unity/MCP validation, real-resource testing, a real Full
  Rebuild, projection, full regression, or release acceptance.

## Acceptance Criteria

- [ ] Existing `resdb-index-worker-request-v3` serialization, strict validation,
  and legacy/incremental execution remain unchanged; Fast uses only the new
  strict handoff identity.
- [ ] Invalid Fast handoffs fail before Watcher/source access; a valid handoff
  binds all frozen identities and contains no Service-built Manifest.
- [ ] A deterministic ordering probe proves job-local Watcher activation occurs
  before initial zero-content Inventory, Worker Manifest scan, and provisional
  candidate work.
- [ ] The Service performs zero resource-tree enumeration and zero source/meta
  content reads when constructing a Fast handoff.
- [ ] A quiet generated mixed workload builds through the existing
  identity-only and ordinary YAML routes, converges, validates, writes a strict
  matching epoch receipt, and publishes exactly once.
- [ ] Generated create/change/delete/rename, identity-change, and
  reclassification cases reroute only the coalesced dirty paths and leave no
  stale provisional Facts, edges, Evidence, identities, attempts, or counts.
- [ ] Dirty replacement/removal remains atomic through one SQLite Writer and
  preserves bounded FactBatch/backpressure behavior.
- [ ] Publication is structurally unreachable without a valid matching
  convergence proof and reread receipt; missing, malformed, replaced, or
  identity-mismatched evidence fails before the active pointer changes.
- [ ] Watcher overflow/error, binding drift, route/Manifest/Inventory failure,
  non-convergence, deadline, invalid candidate, and cancellation each produce
  the expected fail-closed outcome, clean owned state, and preserve the prior
  active generation.
- [ ] Injected pre-publication and post-commit recovery cases preserve exact
  request/proof/receipt/generation/lifecycle closure and never fabricate a
  successful terminal result.
- [ ] The epoch receipt is bounded, canonical, path/content/identity sanitized,
  hash-bound, and reports zero source/meta Inventory-content bytes.
- [ ] Existing production `epoch_convergence` remains unavailable and no
  user-facing Fast command becomes active in this task.
- [ ] The affected Release build and the single
  `focused-source-epoch-worker-gate` suite pass with no warning or error.

## Verification

- Use one fresh owned validation run and the pinned locked toolchain.
- Run one locked-mode restore only when required for that isolated run, then one
  `Release`/`win-x64` build with `--no-restore`, one MSBuild node, build
  parallelism disabled, and shared compilation disabled.
- Run exactly one `focused-source-epoch-worker-gate` selector against that
  source-bound build.
- The selector may include the new integration fixtures, directly adjacent
  path-replacement transaction cases, and explicit v3 compatibility fixtures;
  it must not dispatch another broad suite.
- Fixtures use only small generated mixed resources, injected Watcher/event/
  failure boundaries, and an isolated generated prior generation. Do not create
  a large payload or inspect a real resource tree.
- Expected duration: `<= 10 minutes`; stop and notify the User at the bound. Do
  not retry automatically.
- Do not request or run a full regression by default.

## Result

Coder and Verifier append concise changed-file, verification, original-error,
and remaining-risk results here.

## Next

- Actor: Coder (`resdb.coder.deep`)
- Action: Implement only this frozen internal Fast Worker gate, run the listed
  focused verification once, append the Coder result, and hand the stable
  snapshot directly to `resdb.verifier.deep` without staging, committing, or
  pushing.

### Coder Result - attempt 1 - 2026-09-11T08:33:08Z

- Status: `PARTIAL`.
- Source base: `b5931230c11314bf40dbee836357443042f08651` on
  `codex/resdb-development`.
- Admission card digest:
  `sha256:3f3182100dad93563b52622fe374e284fa46de7d03d7ff9a4b115510bd1f7067`.
- Validation source snapshot:
  `sha256:47a4bc73d81badbdc0976f3c56420025d384c249c0ac4fc9098642131ff80f64`.
- Changed-path snapshot:
  `sha256:09ee852e610f736558a80964cafc25f3812a8366f315f68c32526fcf99b8c428`.
- Changed files:
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorContracts.cs`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorDatabase.cs`
  - `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/SingleWriterFactAggregator.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexWorkerRuntime.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochKernel.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGate.cs`
  - `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGateContractTests.cs`
  - `docs/contracts/fast-full-rebuild-v1.md`
- Implemented snapshot:
  - Preserves `resdb-index-worker-request-v3` and adds the independent strict
    `resdb-index-worker-fast-handoff-v1` boundary.
  - Adds the canonical `resdb-source-epoch-worker-receipt-v1`, proof-bound
    publication gate, exact receipt reread checks, pre-commit failure handling,
    and post-commit recovery behavior.
  - Adds single-Writer transactional path replacement/removal messages so a
    dirty path can remove stale identities, attempts, Facts, edges, and
    Evidence without a whole-scope rebuild.
  - Adds job-owned provisional staging and fail-closed cleanup, and keeps
    candidate database creation after Watcher activation, initial zero-content
    Inventory, and Worker Manifest scan.
  - Adds one focused selector with nine small generated fixtures covering the
    frozen handoff, ordering, routes, replacement, evidence, failure,
    cancellation, recovery, and sanitization boundaries.
- Focused command:
  `Run-Contract-Tests.ps1 -Selector focused-source-epoch-worker-gate -RunId task028-attempt1-20260911T083243Z -HardTimeoutSeconds 300`.
- Command exit code: `1`.
- Restore: `PASS`; the single locked restore completed and all nine lock-file
  SHA-256 values remained unchanged in the post-failure read-only check.
- Release/win-x64 build: `FAIL`; `0` warnings and `2` errors after about
  19 seconds.
- Focused selector: `NOT RUN` because the build failed. No fixture result may
  be claimed from this attempt.
- Original build errors:
  - `SourceEpochWorkerGateContractTests.cs(1354,36): error CS8629: 可为 null 的值类型可为 null。`
  - `SourceEpochWorkerGateContractTests.cs(1006,32): error CS8629: 可为 null 的值类型可为 null。`
- Validation evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task028-attempt1-20260911T083243Z/result.json` reports `status=failure`,
  `elapsed_milliseconds=24329`, and `cleanup_outcome=removed`; the owned run
  directory no longer exists.
- Static checks before the run: PowerShell AST `PASS`, changed-file whitespace
  check `PASS`, tracked diff check `PASS`, and bounded generic disclosure scan
  `PASS`.
- Incidental read-only diagnostic: the first lock-digest display attempted
  `GetEnumerator()` on a `PSCustomObject` and emitted an `InvalidOperation`;
  property enumeration then reported the digests without rerunning validation
  or changing state.
- Protected state: preserved. Staging remained empty; no protected or unrelated
  local state was staged, reverted, cleaned, or inspected recursively.
- `NOT RUN`: focused fixtures, Unity, Unity MCP, runtime deployment, real or
  representative resources, Full Rebuild, other suites, full regression,
  performance matrices, commit, and push.
- Remaining risk: the implementation snapshot does not compile until the two
  nullable-value accesses are resolved, so none of the nine focused behavioral
  fixtures has execution evidence.
- Next actor: User/Planner.
- Next action: decide whether to authorize one narrow compile repair and a new
  immutable validation attempt. Do not send this failed snapshot to Verifier as
  passing evidence.

### Planner Authorization - attempt 2 - 2026-09-11

- Decision: `AUTHORIZED`. Attempt 1 stopped correctly at the first build
  failure. Both `CS8629` errors are confined to the new focused fixture and do
  not justify rejecting or redesigning the implementation snapshot.
- Repair only the two nullable identity accesses reported at the existing
  `CreateIdentity` and generated-baseline fixture boundaries in
  `SourceEpochWorkerGateContractTests.cs`.
- Each boundary must explicitly require and unwrap both `SourceIdentity` and
  `MetaIdentity` before deriving GUIDs or strong-identity digests. Reuse those
  proven non-null values for all following operations in that boundary.
- Do not silence the compiler with a null-forgiving operator, substitute a
  default identity, skip the record, weaken an assertion, or change production
  behavior to accommodate malformed fixture input. A missing identity must
  remain an explicit fixture failure.
- Preserve the Attempt 1 implementation, all nine focused scenarios, strict
  schemas, Worker/Watcher/Manifest ordering, provisional replacement,
  publication gate, recovery, and existing v3 compatibility unchanged.
- Execute one fresh owned validation attempt: one pinned locked-mode restore if
  required by the isolated run, one `Release`/`win-x64` build with
  `--no-restore`, and, only after a successful build, exactly one
  `focused-source-epoch-worker-gate` selector. Stop on the first failure and do
  not retry automatically.
- All original exclusions remain: no other suite, full regression, Unity/MCP,
  Runtime deployment, real resources, index operation, Full Rebuild,
  performance work, staging, commit, or push.
- Next actor: Coder (`resdb.coder.deep`).
- Next action: apply only this nullable fixture repair, append an immutable
  Attempt 2 Coder Result, and hand a passing stable snapshot directly to
  `resdb.verifier.deep` for the original frozen-scope review.

### Coder Result - attempt 2 - 2026-09-11T09:04:26Z

- Status: `PARTIAL`.
- Source base and current HEAD:
  `b5931230c11314bf40dbee836357443042f08651` on
  `codex/resdb-development`.
- Attempt 2 authorization card digest:
  `sha256:57e94414fdda3fb495d8008d81e3b5b27944e292d4e7b0304cdca4e2357d9503`.
- Validation source snapshot:
  `sha256:dcda3a16f46ca17f2b1755da917f8300d87d7a81d9c3c3314282d284d5960081`.
- Repaired fixture file digest:
  `sha256:ec8956969e61b11341fdb0737a2f99b161b394e26518bc953d351b9c55a39db9`.
- Attempt 2 changed file:
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGateContractTests.cs`.
- Repair: both authorized fixture boundaries now explicitly reject missing
  source identity, meta identity, or strong source volume identity. GUID and
  strong-identity digest construction reuse the proven non-null local values;
  no default, skipped record, weakened assertion, or new null-forgiving
  operator was introduced.
- Focused command:
  `Run-Contract-Tests.ps1 -Selector focused-source-epoch-worker-gate -RunId task028-attempt2-20260911T090400Z -HardTimeoutSeconds 300`.
- Command exit code: `1`.
- Restore: `PASS`; exactly one pinned locked restore ran.
- Release/win-x64 build: `PASS`; `0` warnings, `0` errors, about 17 seconds.
- Focused selector: `FAIL`, `6/9`; it ran exactly once after the successful
  build and was not retried.
- Original focused failures:
  - `dirty_create_change_delete_rename_and_reclassification_are_path_scoped`:
    `Dirty work escaped its frozen path owner or rebuilt a stable path.`
  - `path_replacement_is_atomic_and_removes_stale_contributions`:
    `System.NullReferenceException: Object reference not set to an instance of an object.`
  - `watcher_binding_route_deadline_and_cancellation_fail_closed`:
    `route_failure did not preserve the prior active generation and abort owned state.`
- Validation evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task028-attempt2-20260911T090400Z/result.json` reports `status=failure`,
  `elapsed_milliseconds=24931`, and `cleanup_outcome=removed`; the owned run
  directory no longer exists.
- Post-run identity: source snapshot remained
  `dcda3a16f46ca17f2b1755da917f8300d87d7a81d9c3c3314282d284d5960081`;
  the canonical lock set digest was
  `8c5766ae8b49c5804532623df52092bee2cf39d9685aaa6a642561034a8d37a8`.
  The runner's pre-build and post-build per-lock assertions passed.
- Protected state: preserved. HEAD did not move and staging remained empty; no
  protected or unrelated local state was staged, reverted, cleaned, or
  inspected recursively.
- `NOT RUN`: any retry, other suite, full regression, Unity, Unity MCP, runtime
  deployment, real or representative resources, index operation, Full
  Rebuild, performance work, commit, and push.
- Remaining risk: although the authorized compile errors are closed and the
  affected build is clean, three original-scope behavioral fixtures fail. The
  snapshot is not ready for Verifier acceptance.
- Next actor: User/Planner.
- Next action: review the three first-run focused failures and decide whether to
  authorize a separate bounded semantic repair attempt. No automatic Attempt 3
  is permitted.

### Planner Admission Decision - Attempt 3 - 2026-09-11

- Decision: `AUTHORIZED`, with a strict semantic-repair boundary. Attempt 2 is
  accepted as a valid `PARTIAL` handoff, not as Verifier-ready evidence.
- The three first-run failures remain inside TASK-028's frozen behavior scope
  and are admitted as one bounded repair attempt because they all concern the
  Worker session's dirty-route lifecycle, single-Writer provisional state, and
  fail-closed terminal cleanup:
  - `dirty_create_change_delete_rename_and_reclassification_are_path_scoped`;
  - `path_replacement_is_atomic_and_removes_stale_contributions`; and
  - `watcher_binding_route_deadline_and_cancellation_fail_closed`.
- Repair requirements:
  - preserve the exact path-scoped dirty set, including old/new rename paths,
    and dispatch each path only to its frozen owning route; a stable path must
    not be rebuilt;
  - make class-changing replacement and deletion atomic through the existing
    single SQLite Writer, removing stale identity, provisional/final Facts,
    edges, Evidence, attempts, and catalog contributions without a null or
    partial state;
  - ensure every injected route/Manifest/Inventory/Watcher/deadline/cancellation
    failure returns its expected reason, preserves the prior active generation,
    marks the candidate aborted, disposes the job Watcher, and removes only
    positively owned staging. Cleanup must not mask or replace the intended
    terminal result.
- Preserve all Fast handoff schemas, Source Epoch kernel semantics, v3
  compatibility, proof/receipt publication gate, ordering, bounded rounds,
  and non-publication boundaries. Do not weaken or rewrite the three failing
  assertions to accept incorrect behavior.
- If an additional defect is discovered outside these three behavior closures,
  stop and report it for a new decision rather than expanding Attempt 3.
- Verification is exactly one fresh owned chain: one locked-mode restore only
  if required, one `Release`/`win-x64` `--no-restore` build, and one
  `focused-source-epoch-worker-gate` selector. Stop on first failure; no
  automatic retry.
- Do not run other suites, full regression, Unity/MCP, Runtime deployment,
  real resources, index commands, Full Rebuild, performance work, staging,
  commit, or push.
- Next actor: Coder (`resdb.coder.deep`).
- Next action: implement only the three authorized semantic repairs, append an
  immutable Attempt 3 Coder Result, and hand a passing stable snapshot directly
  to `resdb.verifier.deep` for the original frozen-scope review.

### Coder Result - attempt 3 - 2026-09-11T09:32:06Z

- Status: `COMPLETE`.
- Source base and current HEAD:
  `b5931230c11314bf40dbee836357443042f08651` on
  `codex/resdb-development`.
- Attempt 3 authorization card digest:
  `sha256:695781d88e030e3c71a28908f971dde27561ed6f412b432cb6170ed3fb0a483e`.
- Validation source snapshot:
  `sha256:5843d91b52d9c3c5f6d08c6543a1640bbb681934fafc363102b5a4ab56efd5af`.
- Repaired fixture file digest:
  `sha256:fe944015781892553fe34cf617424b106fa72adb2fd9391ad97095432eecd275`.
- Attempt 3 changed file:
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGateContractTests.cs`.
- Repair: the three Attempt 2 failures shared one deterministic fixture-clock
  defect. `TestWatcher` had recorded event sequence numbers as observation
  ticks while the injected scheduler remained at tick zero, so the kernel
  correctly rejected every dirty event as a future observation before route
  dispatch. The fixture now constructs and injects its scheduler before the
  Watcher, and every emitted event records that scheduler's current tick.
  Production gate, kernel, schema, route, Aggregator, and assertion behavior
  are unchanged.
- Focused command:
  `Run-Contract-Tests.ps1 -Selector focused-source-epoch-worker-gate -RunId task028-attempt3-20260911T092854Z -HardTimeoutSeconds 300`.
- Command exit code: `0`.
- Restore: `PASS`; exactly one pinned locked-mode restore ran, and the runner's
  pre-build and post-run checks confirmed all nine lock-file SHA-256 values
  remained unchanged.
- Release/win-x64 build: `PASS`; `0` warnings, `0` errors, about 17 seconds.
- Focused selector: `PASS`, `9/9`; it ran exactly once after the successful
  build and closed all three authorized Attempt 2 failures while retaining the
  six previously passing fixtures.
- Post-run identity: source snapshot remained
  `5843d91b52d9c3c5f6d08c6543a1640bbb681934fafc363102b5a4ab56efd5af`.
- Validation evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task028-attempt3-20260911T092854Z/result.json` reports `status=success`,
  `elapsed_milliseconds=24324`, `original_error=none`, retained result
  `Focused Source Epoch Worker gate fixtures: 9/9`, and
  `cleanup_outcome=removed`; the owned run directory no longer exists.
- Protected state: preserved. HEAD did not move and staging remained empty; no
  protected or unrelated local state was staged, reverted, cleaned, or
  inspected recursively.
- `NOT RUN`: any retry, other suite, full regression, Unity, Unity MCP,
  runtime deployment, real or representative resources, index operation,
  Full Rebuild, performance work, commit, and push.
- Original error: `none` for Attempt 3.
- Remaining risk: only the frozen nine-fixture Source Epoch Worker gate was
  executed; broader integration and runtime validation remain intentionally
  outside this task's authorized evidence.
- Next actor: Verifier (`resdb.verifier.deep`).
- Next action: perform the original TASK-028 frozen-scope review against this
  stable source snapshot, including the three Attempt 2 findings and their
  immediately adjacent regressions; do not broaden into another full audit.

### Verifier Result - Attempt 3 - 2026-09-11

- Verdict: `FAIL`; two frozen-scope `P1` findings remain. Neither is a current
  product `BLOCKER` because the user-facing Fast entry is not active.
- Evidence binding: branch `codex/resdb-development`, reviewed HEAD
  `b5931230c11314bf40dbee836357443042f08651`, source snapshot
  `sha256:5843d91b52d9c3c5f6d08c6543a1640bbb681934fafc363102b5a4ab56efd5af`,
  focused fixture digest
  `sha256:fe944015781892553fe34cf617424b106fa72adb2fd9391ad97095432eecd275`.
  The bounded receipt reports success, `9/9`, no original error, removed owned
  run cleanup, and empty staging.
- Attempt 2's three behavior findings are closed by the Attempt 3 evidence:
  path-scoped dirty routing, atomic stale-contribution removal, and route-failure
  preservation/abort/disposal/cleanup all pass. The scheduler/Watcher tick
  correction did not weaken assertions or introduce an adjacent regression.
- `P1-1 production route integration missing`: the only concrete
  `ISourceEpochWorkerSession`/factory implementation and gate caller are the
  focused test doubles. The tests call the production Manifest scanner, but
  identity-only, ordinary YAML, and large-YAML/v4 work is directly synthesized
  in test code rather than routed through the existing Worker readers, Parser,
  and route implementations. The generated `9/9` result therefore proves the
  test session contract, not the required production-shaped mixed route.
- `P1-2 cleanup can mask terminal results`: `RunAsync` performs session
  disposal and owned-staging cleanup directly in `finally`; an exception from
  either can replace an already determined failed/cancelled result instead of
  returning the frozen `blocked` outcome or preserving the initiating reason.
  No fixture injects disposal, marker ownership, or deletion failure.
- NOT RUN: any rerun, other suite/full regression, Unity/MCP, Runtime
  deployment, real/representative resources, Full Rebuild, or performance
  validation. Verifier did not modify source, card, evidence, or Git state.

### Planner Disposition - Attempt 3 - 2026-09-11

- TASK-028 remains `DOING` and is not `PASS`/`DONE`.
- Attempt 3 is accepted only as evidence that the three prior fixture findings
  are closed. It does not close the task's production-integration acceptance.
- No further Attempt 4 is authorized under the current card. P1-1 is not a
  narrow repair: it requires a concrete Worker session/factory that reuses the
  existing identity-only, ordinary YAML, and large-YAML/v4 production routes.
  P1-2 should be verified against that real session lifecycle rather than a
  second isolated test-double patch.
- The next development unit should be a separate, bounded production-route
  integration slice with an explicit cleanup-result contract. It must preserve
  the current Fast handoff, Source Epoch proof, receipt, v3 compatibility, and
  non-publication boundaries. No card is created or dispatched by this entry.
- Next actor: `User/Planner`.
- Next action: align and authorize the separate production-route integration
  task; do not rerun TASK-028's synthetic selector or activate a Fast entry.
