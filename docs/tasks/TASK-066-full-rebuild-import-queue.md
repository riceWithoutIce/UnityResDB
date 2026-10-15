# TASK-066: Full Rebuild import callback queue

## Status

DONE

- Parent task: `TASK-058-full-rebuild-v1-closure`
- Design authority: `docs/contracts/fast-full-rebuild-v2.md`, Sections 1 and 4-6.
- Related task: `TASK-065-meta-coverage-closure` consumes the accepted v2
  callback/inventory boundary; its existing attempts remain historical.
- Active actor: `none`
- Active writer: `none`
- Dispatch status: `closed_source_only`; the Editor-producer P1 is closed by
  the finding-only PASS recorded below. Live Unity and TASK-065 production
  freshness remain deferred gates.

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: this is one cross-component product boundary covering the Unity callback
  producer, durable queue, Full Rebuild admission, post-publication drain, and focused route
  evidence. Deep review is required to keep ownership and publication semantics aligned.

## Objective

Implement the Full Rebuild v2 source-change boundary agreed by Planner/User:
Unity owns import timing, `.meta`/GUID import semantics, and
`AssetPostprocessor.OnPostprocessAllAssets`; ResDB consumes only the changes Unity
reports. Full Rebuild still performs its required one-time enumeration of the
declared scope to establish a frozen inventory baseline, owns the index
execution slot, and publishes atomically. Callback observations received while
it runs are durably queued and are processed serially only after a successful
baseline publication.

The v2 route uses no operating-system FileSystemWatcher, repeated source-tree
polling, offline change reconstruction, or multi-round global Source Epoch
convergence. The published v1 path and its historical receipts retain their
existing behavior. TASK-065 owns the v2 `.meta` coverage and query policy.

## Scope

- Unity Editor callback producer and durable observation queue under
  `Packages/com.rice.unity-resdb/Editor/Watch/`.
- Full Rebuild admission, frozen-inventory handling, callback queue ownership,
  publication boundary, and post-publication drain in
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/`.
- A project-local durable handoff between the Editor callback producer and
  Service/Worker consumers. These are separate processes; a Worker-local
  in-memory queue alone cannot receive Editor callbacks.
- V2 Service/Worker admission and session routing only where needed to
  establish one callback fence and reuse one initial Inventory for its
  Manifest/candidate. Keep v1 dispatch and readers compatible.
- Versioned v2 handoff/receipt binding for the initial Inventory and durable
  callback fence; coordinate shared wire edits with TASK-065's pending source.
- A dedicated v2 queue protocol and its reader/writer rules. The legacy
  `change-queue-contract.md` describes protocol-v1 batches and the current
  sticky-fence producer; retain that history and document the new wire
  separately.
- Focused generated fixtures, selector dispatch, and directly affected
  contract documentation.
- The task may add or adjust one focused selector named
  `focused-full-rebuild-import-queue` and its adjacent route fixtures.

## Constraints

- Unity, Unity MCP, Runtime deployment, Project Control, Index, Full Rebuild,
  representative resources, private Dataset, and real consumer projects are
  not authorized.
- Do not read or enumerate `Assets`, `Packages`, source, or `.meta` content from
  a real project. Synthetic fixtures must remain owned, bounded, and removable.
- Coder is the sole source writer. Verifier is read-only and starts only from a
  stable Coder snapshot and focused evidence.
- Preserve all unrelated dirty/protected/generated state. Do not modify user
  MCP configuration, start a daemon, listen on a port, or touch FixtureProject
  or ZT Client state.
- Do not change v1 route classification, Evidence meanings, query semantics,
  generation schema, or publication atomicity.
- Do not implement missing-meta/conflicted-meta v2 coverage or query policy;
  those remain in TASK-065. Preserve its current uncommitted source.
- A generated incremental sink may prove durable acceptance and acknowledgement
  ordering here. Production v2 Fact replacement, coverage diagnostics, and
  query freshness remain TASK-065 integration gates; do not claim them from a
  transport-only fixture.
- No FileSystemWatcher, repeated source-tree polling, offline diff reconstruction, or
  callback-absence inference may be introduced as a fallback.
- No `git add`, commit, push, runtime publication, or other repository mutation
  beyond the task card and source changes authorized by a later explicit decision.
- Do not query AIServer Memory or Wiki.

## Non-goals

- Full v2 meta-coverage semantics and query reader activation.
- Large-YAML parser changes, parser parallelism, performance optimization, or
  the real 10-minute Full Rebuild acceptance.
- AssetDatabase replacement, custom GUID assignment, dependency extraction in
  the callback producer, or immediate callback latency guarantees.
- Reconstructing changes that Unity has not imported while the Editor is
  unfocused or closed.
- Unity/MCP integration acceptance, Runtime activation, representative capture,
  full regression, or release validation.

## Acceptance Criteria

- [ ] `AssetPostprocessor.OnPostprocessAllAssets` normalizes and durably queues
  in-scope imported, deleted, and paired moved asset paths without reading
  final AssetDatabase facts in the callback producer. Do not assume Unity emits
  a standalone `.meta` path.
- [ ] The v2 queue wire, ownership fence, ordering, acknowledgement and
  recovery rules are versioned independently of legacy protocol-v1 batches
  and the sticky bulk-dirty fence.
- [ ] Full Rebuild performs the necessary one-time scope enumeration and captures
  one frozen inventory baseline reused by Manifest/candidate construction. Its
  v2 handoff/receipt binds that inventory and callback fence, without a v1
  final-Inventory or convergence-proof claim.
- [ ] Full Rebuild has exclusive index ownership; callback observations received
  during it cross the Editor-to-Service/Worker boundary durably. They are
  delivered to v2 incremental admission only after successful baseline
  publication. The queue may acknowledge or delete an observation only after
  the incremental route has durably accepted its processing outcome; publication
  alone is not acknowledgement. A failed or cancelled rebuild preserves the old
  generation and the queued observations. A queue loss/corruption or ownership
  uncertainty blocks a successful baseline claim.
- [ ] The v2 path has no operating-system FileSystemWatcher, second scope
  enumeration, quiet window, convergence loop, or offline polling fallback.
  No callback produces no inferred change. The existing v1 route remains
  readable and operational until a separately accepted v2 activation.
- [ ] Deterministic fixtures cover create/modify/delete/move, GUID replacement,
  `.meta`-affected asset callbacks, callback arrival during rebuild,
  post-publication drain, restart recovery, cancellation/failure retention,
  malformed queue evidence, and old-generation continuity. Pending or
  unavailable queue state cannot be reported as caught up. TASK-065 must
  verify the production query and `require_fresh` consumer.
- [ ] The focused selector passes with exact changed-file disclosure, bounded
  ownership/cleanup evidence, and no weakened assertions.

## Gate Classification

- Functional hard gates: callback queue identity/atomicity, Full Rebuild priority,
  old-generation continuity, post-publication drain ordering, fail-closed
  cancellation/failure, and all task-scoped focused assertions.
- External prerequisites and scope: none for source-only validation; any Unity,
  Runtime, real-resource, or MCP step is a separate blocked external gate.
- Evidence or operational warnings: omitted full regression, Unity callback
  latency, real project behavior, and performance are warnings/deferred items.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`

## Verification

- Exact command: one pinned locked restore, one serial Release/win-x64
  `--no-restore` build, then
  `Run-Contract-Tests.ps1 -Selector focused-full-rebuild-import-queue
  -HardTimeoutSeconds 600`.
- The `<= 10 minutes` expectation applies to the verification chain above,
  not to the time spent implementing or reviewing the source change. If a
  verification command unexpectedly exceeds 10 minutes, notify User and stop
  further checks under the workflow; do not infer a product failure or erase
  in-progress Coder work from elapsed coding time alone.
- Adjacent regression suite: one existing focused lifecycle or incremental
  reconcile selector, selected by the frozen Coder handoff and named in its
  Result.
- The prior bounded implementation attempt ended `PARTIAL` and consumed its
  run budget. A revised implementation/focused-run budget requires a new
  User/Planner authorization. Stop on the first build, selector, ownership,
  evidence, cleanup, or source-drift failure; a stable passing snapshot admits
  one read-only Verifier review.
- Do not request full regression or Unity validation by default.

## Result

Coder appends one immutable Result with changed files, source snapshot, exact
restore/build/selector commands and exit codes, focused counts, original errors,
queue/publication evidence, cleanup outcome, and remaining risks. A read-only
Verifier returns one consolidated Verdict for Planner to append. Preserve all
earlier task history; do not rewrite TASK-065 or prior contract evidence.

## Next

- Actor: `User/Planner`
- Action: return to TASK-065 production Fact replacement/query-freshness
  integration using the accepted TASK-066 callback/Inventory boundary; align
  that separate gate before dispatch or v2 activation.
- Gate: no Unity/MCP, Runtime, Index, Full Rebuild, real-resource access, or
  repository publication is authorized by task creation alone.

## Coder Result - 20260930T224934+0800

Status: `PARTIAL`; no stable implementation snapshot or Verifier admission.

- Branch: `codex/resdb-development`; reviewed HEAD: `c3ecdfb013e11522e3bfa3fbd0492af4f646364a`;
  staging: empty. Project Service validation source snapshot after cleanup:
  `7ca0fe5590d0d4dee16c6d8d600ebdab73e4543bb4369375249b1527137cde0c`.
- Exact TASK-066 changed files retained: this task card only. A provisional
  Worker-local callback queue, focused fixture, selector, and related source edits
  were removed before handoff because they did not cross the Editor/Service
  process boundary and would have acknowledged observations on publication alone.
  Pre-existing dirty source, TASK-065, protected configuration, and generated
  state were preserved.
- Original blocking finding: the current schema-v2
  `UnityResDBAssetChangeIngress.RecordBulkInvalidation` persists only a sticky
  bulk-dirty fence, not callback path batches; `ProductionProjectServiceHost`
  creates `ProjectRootWatcherSet` and uses its OS events for automatic work;
  `SourceEpochKernel.RunAsync` always performs an initial and a later Inventory
  with a quiet-window/multi-round convergence loop, while the production route
  separately enumerates the scope for its Manifest. These are separate active
  product boundaries and do not yet implement the frozen callback-only,
  single-inventory, post-publication incremental handoff.
- Validation: pinned locked restore `NOT RUN`; required serial Release/win-x64
  `--no-restore` build `NOT RUN` in the bounded validation chain; focused selector
  `NOT RUN` (0 fixtures); adjacent selector `NOT RUN`. Before the mismatch was
  identified, one ad hoc `dotnet build ... --configuration Release --runtime
  win-x64 --no-restore --no-incremental --disable-build-servers -maxcpucount:1
  -p:BuildInParallel=false -p:UseSharedCompilation=false
  -p:ResDBValidationHarness=true` returned exit 0, 0 warnings and 0 errors.
  It is not acceptance evidence because it lacked the pinned restore, final
  source snapshot, owned validation workspace, and focused selector.
- Queue/publication evidence: none. No callback record was produced or
  acknowledged, no index generation was published, and no real project was
  accessed. Temporary source edits were removed; generated build artifacts
  already under existing ignored FixtureProject Library ownership were not
  cleaned because that state is protected. `git diff --check` exit 0 after
  removal. The nine observed locked dependency hashes were unchanged.
- NOT RUN: Unity, Unity MCP, Runtime, Project Control, Index, Full Rebuild,
  representative/private resources, full regression, performance, deployment,
  commit, and push.
- Remaining risk: the frozen behavior is not implemented. A correct next
  implementation must share a project-local durable callback protocol between
  Editor and Service/Worker, preserve pending observations across rebuild
  failure and publication, acknowledge only after durable incremental outcome,
  and replace the production multi-round kernel/duplicate enumeration without
  weakening candidate publication or old-generation continuity.

`next_handoff`: owner=`User/Planner`; action=review this incomplete attempt and
decide a revised implementation plan/authorization covering those production
boundaries; gate=`no Verifier or operational acceptance from this snapshot`;
dispatch_status=`not_dispatched`.

## Planner Scope Alignment - 2026-10-01

The active task definition above follows Full Rebuild v2. This addendum does
not reinterpret the immutable Coder Result or claim that its source-only
attempt passed. TASK-066 is the v2 callback/fence/Inventory prerequisite for
TASK-065's meta-coverage closure; the two scopes require a coordinated source
snapshot and adjacent focused checks before either can support v2 activation.
No Coder or Verifier was dispatched by this documentation alignment.

## Coder Result - 20261001T180812+0800

Status: `PARTIAL`; the authorized verification chain stopped at its first
failure. This is not a stable implementation snapshot and does not admit
Verifier or operational acceptance.

- Source: branch `codex/resdb-development`, HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging remained empty.
  The Project Service validation source digest after cleanup was
  `6568a1f314b779df39ba71f1e5a0159195744572c113d20dc2f053a6b522d5c3`.
- TASK-066 source touched in this attempt:
  `Editor/Watch/UnityResDBAssetChangeIngress.cs`, new
  `Editor/Watch/UnityResDBImportQueueV2.cs` and `.meta`, Project Service
  `scripts/Run-Contract-Tests.ps1`, and Project Service source
  `FastFullRebuildCoordinator.cs`, `FastFullRebuildProduction.cs`,
  `FastRouteIntegrationContractTests.cs`, new `FullRebuildImportQueueV2.cs`,
  new `FullRebuildImportQueueV2ContractTests.cs`,
  `FullRebuildMetaCoverageContractTests.cs`,
  `ProductionManifestScanner.Path.cs`, `ProductionProjectService.cs`,
  `Program.cs`, `SourceEpochKernel.cs`,
  `SourceEpochProductionWorkerSession.cs`, and `SourceEpochWorkerGate.cs`.
  New `docs/contracts/full-rebuild-import-queue-v2.md` describes the wire.
  These paths are relative to `Packages/com.rice.unity-resdb/` where applicable.
  The previously dirty TASK-065 and protected local files were not staged,
  reset, cleaned, or intentionally changed by this attempt.
- In-progress behavior: a project-local callback journal and Service reader
  share configuration identity; v3 handoff/receipt carry a queue fence and
  one-inventory proof; the v2 Worker has a single zero-content Inventory
  route; a generated incremental sink and focused selector were added. The
  production Fact-replacement sink remains a TASK-065 gate. None of these
  behaviors has passing compiled/fixture evidence in this attempt.
- Static checks: PowerShell AST parse of the modified runner `PASS`, exit `0`;
  `git diff --check` exit `0`.
- Exact bounded chain: `pwsh -NoProfile -File
  Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1
  -Selector focused-full-rebuild-import-queue -HardTimeoutSeconds 600
  -RunId task066-20261001-01` exited `1`. Its pinned locked restore completed
  successfully for all five project references; the one serial Release/win-x64
  `--no-restore` build failed with one compiler error and zero warnings.
  Original diagnostic: `SourceEpochWorkerGate.cs(126,29): error CS1501:
  “ComputeScopeSha256”方法没有采用 9 个参数的重载`. The focused selector and
  adjacent regression were `NOT RUN` (0 fixtures), per first-failure stop.
- Cleanup: the owned validation run directory for `task066-20261001-01` was
  absent after runner exit. No existing FixtureProject/Library/ResDB evidence
  was scanned or cleaned. `report_path: none` for a completed focused report.
- NOT RUN: Unity, Unity MCP, Runtime deployment, real source or representative
  resources, Index, Full Rebuild, full regression, performance, Git stage,
  commit, and push.
- Remaining risk: compilation is blocked at the handoff scope-digest call;
  subsequent compile or fixture failures are unknown. The production
  incremental Fact-replacement/query-freshness closure is not claimed.

`next_handoff`: owner=`User/Planner`; action=review the first build failure and
authorize a new bounded repair/verification attempt if desired; gate=`no
Verifier admission or source acceptance from this PARTIAL snapshot`;
dispatch_status=`not_dispatched`.

## Planner Repair Authorization - 2026-10-01

Authorize one new TASK-066 compile-prerequisite repair attempt after the
immutable `20261001T180812+0800` PARTIAL result. The Coder may correct the
`ComputeScopeSha256` v3 queue-fence signature/call-site mismatch in
`SourceEpochWorkerGate.cs` and its directly coupled validation so the same
frozen inputs are hashed and checked on creation and readback. Do not weaken
the fence, alter v1/v2 wire semantics, or broaden TASK-065 product behavior.
Then use one fresh owned run with at most one pinned locked restore, one serial
Release/win-x64 build, and—only if build succeeds—one focused TASK-066 selector
plus the task-card adjacent check. First new failure stops the attempt; append
an immutable Result and do not self-authorize another attempt. A fully passing,
stable snapshot admits one independent read-only Verifier review. Unity,
Unity MCP, Runtime, real resources, Index, Full Rebuild, commit, and push remain
unauthorized. Dispatch to `resdb.coder.deep` only; Verifier not yet dispatched.

## Coder Repair Result - 20261001T182925+0800

Status: `COMPLETE`; functional verdict `PASS` for the authorized
compile-prerequisite repair and its focused checks. This does not accept or
activate the complete v2 product boundary.

- Admission: branch `codex/resdb-development`; source base and final HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging empty. The preceding
  immutable PARTIAL and the Planner repair authorization were read before
  editing. TASK-065, protected local state, and prior evidence remain retained.
- Exact changed files in this repair: this appended Result and
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGate.cs`.
  The repair passes the fence into the handoff constructor, adds it to the
  `ComputeScopeSha256` signature, and supplies the same input on readback.
  The v3 scope hash includes the validated
  `import_queue_fence_sha256=<digest>` line. Legacy v1/v2 hash inputs and their
  ordering remain unchanged; a fence on a legacy scope is rejected.
- Stable uncommitted validation source snapshot, both before and after the
  entire chain:
  `4b94236fae835da5c30311f5829a2a7162e44ff698d4b967ffe92b9bb65b625f`.
  The repaired source file SHA-256 is
  `baeb80cc05de5c25319d41cd9d60e68b24ca128fbf0304c129d967471a256bb2`.
  All nine locked dependency digests remained unchanged.
- One fresh owned run: `task066-20261001-02`, created with
  `New-ProjectServiceValidationToolchain -RunId task066-20261001-02`.
  Verification used the runner's existing common helpers directly so both
  selectors could reuse one build before cleanup; no runner source changed.
  `Invoke-ProjectServiceLockedRestore -ToolchainState $state
  -ExpectedLockDigests $lockDigests` performed the sole SDK-10.0.300 pinned
  `dotnet restore --runtime win-x64 --locked-mode --disable-parallel` with
  the existing config, lock files, validation-harness property, isolation
  properties, and owned artifacts root: exit `0`.
- Sole build: `dotnet build <ProjectServiceProject> --configuration Release
  --runtime win-x64 --no-restore --no-incremental --disable-build-servers
  -maxcpucount:1 -p:BuildInParallel=false -p:UseSharedCompilation=false
  -p:ResDBValidationHarness=true -p:ProjectServiceArtifactsRoot=<owned-artifacts>`:
  exit `0`, zero warnings and zero errors.
- Selectors, each invoked once from the resulting assembly with
  `--project-root <owned-synthetic-root> --run-id task066-20261001-02`:
  `focused-full-rebuild-import-queue` passed `4/4`, exit `0`;
  adjacent `focused-lifecycle` passed `9/9`, exit `0`. The roots were separate
  generated directories inside the same owned run. No second restore/build
  or other selector ran. The chain took `20459 ms`; original error `none`.
- Static focused check: `git diff --check -- <repaired-source-file>` exit `0`.
  Scope deviation: validation orchestration reused existing common helpers
  instead of invoking the single-selector wrapper twice; source repair scope
  and validation count limits were unchanged.
- Bounded canonical report:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task066-20261001-02/result.json`.
  It binds the same source digest, records `success`, and records cleanup
  `removed`, with no evidence or cleanup error. The owned run directory is
  absent after completion; only canonical evidence and shared cache remain.
- NOT RUN: Unity, Unity MCP, Runtime activation/deployment, real resources,
  Index, Full Rebuild, full regression, performance, Git stage, commit, push,
  or independent Verifier. Existing Fixture generated evidence was not scanned
  or cleaned.
- Remaining risk: the passing four queue fixtures and nine lifecycle fixtures
  support this repair's handoff, not complete Unity callback or v2 production
  acceptance. TASK-065 production Fact replacement/query freshness and all
  separate operational gates remain outstanding.

`next_handoff`: owner=`Planner`; action=dispatch `resdb.verifier.deep` for one
independent read-only review of this stable snapshot, the original compile/fence
finding, and adjacent frozen regressions; gate=`matching source digest and
passing focused evidence; no operational activation`;
dispatch_status=`not_dispatched`.

## Planner Frozen Review Record - 2026-10-01

Independent `resdb.verifier.deep` read-only review completed against the stable
Coder Repair Result above. Frozen-scope verdict: `FAIL`; evidence status:
`PARTIAL`. This is an acceptance-evidence gap, not a demonstrated Editor queue
product failure. The original CS1501 and v3 fence creation/readback mismatch
are closed. Reviewed HEAD, Project Service source snapshot, repaired file digest,
staging state, lock files, and canonical evidence matched the Coder handoff.

- [P1] The four queue fixtures use a synthetic Project Service producer and do
  not execute the Editor queue writer. The Project Service build does not
  compile Editor source, and its validation source snapshot does not include
  Editor source. Consequently the focused PASS does not directly prove the
  frozen Editor-to-Service callback serialization/reader boundary. Direct
  assertions for GUID replacement, `.meta`-affected callbacks, pending
  observation restart recovery, and in-run cancellation retention are also
  absent.
- No other frozen-scope blocker was found in the reviewed Service/Worker
  control flow: the v3 fence is bound consistently, v1/v2 hash inputs retain
  their meanings, the v2 Manifest uses one initial Inventory, and ack requires
  a matching durable incremental outcome. This does not activate v2 or claim
  production Fact replacement/query freshness.
- Verifier did not rerun restore/build/selectors, touch real resources or
  operational systems, or modify files/Git. Coder's focused and adjacent
  counts remain source-bound evidence only.

`next_handoff`: owner=`User/Planner`; action=decide whether to commission one
bounded Editor-producer interoperability/fixture evidence attempt, defer this
gate, or accept the risk; gate=`no TASK-066 PASS, v2 activation, Unity/Runtime,
real-resource or Full Rebuild attempt from this review`;
dispatch_status=`not_dispatched`.

## User/Planner Editor Producer Evidence Authorization - 2026-10-01

User authorized closure of the single P1 in the Planner Frozen Review Record.
This is one coherent TASK-066 repair/evidence attempt followed by one independent
read-only finding-only recheck. Use the declared `subagent` mode and registered
`resdb.coder.deep` / `resdb.verifier.deep` profiles. The earlier session attempts
and their Results remain immutable. Both earlier writers/reviewers are stopped.

### Frozen objective and scope

Execute the actual production Editor queue writer in generated fixtures and
read its durable output through the production Service queue reader. The
current synthetic producer alone cannot satisfy this boundary. The admission
base is HEAD `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`, Project Service snapshot
`4b94236fae835da5c30311f5829a2a7162e44ff698d4b967ffe92b9bb65b625f`;
recheck identity and preserve the existing TASK-065/protected dirty state.

Permitted edits are limited to:

- `Editor/Watch/UnityResDBImportQueueV2.cs` and, only if needed, the v2 call site
  in `Editor/Watch/UnityResDBAssetChangeIngress.cs`: remove Unity-host coupling
  needed to compile the same writer in the validation harness. A thin adapter
  may supply the same validated configuration/identity and owned storage root.
  Do not duplicate or stub the writer, serializer, atomic I/O or configuration
  validation. Preserve the legacy ingress branch and the published queue wire.
- Project Service
  `src/UnityResDB.ProjectService.Poc/UnityResDB.ProjectService.Poc.csproj`: conditionally link the
  exact production Editor writer and its existing pure managed dependencies
  under `ResDBValidationHarness=true`; keep production Runtime composition
  unchanged. No new package or lock-file changes.
- `src/UnityResDB.ProjectService.Poc/FullRebuildImportQueueV2ContractTests.cs`: directly execute that writer and
  retain the existing four assertions while adding the missing deterministic
  cases below. A generated incremental sink remains allowed for durable
  acceptance/ack ordering; it cannot claim TASK-065 Fact/query integration.
- `scripts/ProjectService.Common.ps1` and, only when needed for attributable
  reports, `scripts/Run-Contract-Tests.ps1`: bind the actual linked Editor
  source/dependencies and callback ingress/postprocessor call chain into an
  explicit source snapshot set, and retain bounded results for both selectors.
  Do not broaden into an Editor-tree scan or a generic tooling rewrite.
- This task card and `docs/contracts/full-rebuild-import-queue-v2.md` for the
  exact source-only validation boundary and immutable Result.

Paths above are relative to `Packages/com.rice.unity-resdb/Tools~/project-service-poc/`
for the Project Service project/scripts, and to `Packages/com.rice.unity-resdb/`
for Editor files. Existing pure Editor dependencies may be linked as-is; changes
to unrelated Editor, Service, Worker, protocol or TASK-065 behavior are excluded.

### Finding closure criteria

- The harness compiles and runs the actual Editor writer, including its actual
  normalization, canonical serialization and durable file publication, and
  the actual Service reader accepts exactly the same sequence, identities and
  imported/deleted/paired moved paths. No test-only producer may substitute
  for this interoperability assertion.
- A generated GUID replacement / `.meta`-affected change is signalled using
  the owning imported asset path, without assuming a standalone `.meta`
  callback. Assert the exact path observation through Service readback;
  Producer remains a path-hint producer and does not extract resource facts.
- Recreate writer and Service reader over a nonempty pending queue; assert
  pending sequence/path continuity, no premature acknowledgement, and correct
  later acknowledgement only after a matching durable incremental outcome.
- Inject cancellation after a callback has been appended during an admitted
  rebuild; assert the cancelled outcome, unchanged prior active generation,
  retained unacknowledged observation, and owned candidate cleanup.
- Preserve the prior single-Inventory/no-Watcher, callback-during-build,
  corruption and post-publication durable-outcome assertions and v1 lifecycle
  regression. Do not weaken assertion meanings or claim live Unity import
  callback timing from generated callback arrays.
- A stable source snapshot includes every linked Editor production input and
  the static `AssetPostprocessor -> ingress -> writer` binding, with exact file
  disclosure. Freeze this expanded digest before validation and check after.

### Bounded execution and handoff

Use one fresh owned validation run: at most one pinned locked restore and one
serial Release/win-x64 `--no-restore` validation-harness build, then once each
`focused-full-rebuild-import-queue` and adjacent `focused-lifecycle` from that
assembly. Use existing common helpers to share the build. Verification chain
hard budget is 600 seconds; the first build, fixture, source/lock drift,
ownership, report or cleanup failure stops the attempt with an immutable
PARTIAL Result. No automatic extra attempt. Retain both selector counts and
bounded result evidence tied to the expanded source snapshot, original error,
cleanup outcome and NOT RUN scope.

Stable complete passing evidence admits one read-only Verifier automatically
under this User authorization. Recheck only the P1 and its immediate regression,
then return a consolidated Verdict for Planner to persist. No Unity/MCP,
Runtime deployment/activation, real/private resources, Index, Full Rebuild,
full regression, performance, stage, commit, push, or protected-state cleanup
is authorized. Live Editor callback and TASK-065 production freshness gates
remain separately declared limits.

## Coder Editor Producer Evidence Result - 20261001T204349+0800

Status: `PARTIAL`; functional verdict `INCONCLUSIVE`; evidence status
`PARTIAL`. The authorized chain stopped at its first new validation-orchestration
failure. This is not a stable passing snapshot and does not admit Verifier or
operational acceptance.

- Admission remained branch `codex/resdb-development`, HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`. The initial minimum worktree
  check identified and preserved the declared TASK-065 source, FixtureProject,
  local configuration, prior TASK-066 evidence, and all unrelated dirty state.
  No stage, commit, push, reset, cleanup of protected evidence, or second
  implementation writer was used.
- This attempt changed only the authorized implementation/evidence paths:
  `Editor/Watch/UnityResDBImportQueueV2.cs`
  (`c1993823213938a9611693d29f8f8b4b6b98ee329ced5bce1a99ac0a0977f297`),
  `Editor/Watch/UnityResDBAssetChangeIngress.cs`
  (`f0eb07ba97ac047bd1263f5e63c593f51f0da7565b695afdc3b50d5b7338380f`),
  Project Service `UnityResDB.ProjectService.Poc.csproj`
  (`c0ca4d7056d727bab22b7165cf595f26ca92fda9c92ca094f47351d0193854ff`),
  `FullRebuildImportQueueV2ContractTests.cs`
  (`472aefe68381d5a1690656c29a12e003f0a7d414feecc0e918a4efb1cfc374e7`),
  `scripts/ProjectService.Common.ps1`
  (`ad1ac3fc661fca048359c65ed0534344c2883f277c8b36f7de50df7d8080173f`),
  and `docs/contracts/full-rebuild-import-queue-v2.md`
  (`6af38c1a1ec1fa7d7d4cce543369ee02fce5fba8c0b0aadda3f345a2f88f592c`),
  plus this appended immutable Result.
- Implemented source shape: the Editor ingress remains the Unity-host adapter
  that reads and validates the existing external configuration/identity, then
  supplies a pure production writer configuration. Under
  `ResDBValidationHarness=true` only, Project Service conditionally links the
  exact production `UnityResDBImportQueueV2`, `UnityResDBJson`, and
  `UnityResDBAtomicFile` sources. Non-validation Runtime composition does not
  link them. The focused fixtures no longer contain a synthetic queue producer;
  they call the actual writer and use the actual Service reader. Six planned
  queue fixtures retain the prior four boundaries and add exact Editor/Service
  wire plus nonempty restart coverage; the cancellation fixture appends through
  the writer during the admitted rebuild before cancellation and asserts prior
  generation, pending observation, and candidate cleanup retention.
- The expanded validation source snapshot contained 281 exact files and was
  `57363fcf9ff38c9a429b38c8103c172cc78a74f71209afd830be739bade22a1e`
  before restore and again after cleanup. Its explicit Editor set was
  `Editor/Core/UnityResDBJson.cs`, `Editor/Export/UnityResDBAtomicFile.cs`,
  `Editor/Watch/UnityResDBImportQueueV2.cs`,
  `Editor/Watch/UnityResDBAssetChangeIngress.cs`, and
  `Editor/Watch/UnityResDBAssetPostprocessor.cs`, thereby binding the three
  linked inputs and the static `AssetPostprocessor -> ingress -> writer` chain
  without an Editor-tree scan. All nine locked dependency digests matched
  before and after the chain. PowerShell AST parse, Project Service project XML
  parse, and scoped `git diff --check` passed before validation.
- One fresh owned run `task066-20261001-03` was allocated. The sole pinned
  locked restore was the existing helper's SDK-10.0.300 `dotnet restore
  <ProjectServiceProject> --runtime win-x64 --configfile <NuGet.config>
  --locked-mode --disable-parallel -p:RestoreFallbackFolders=
  -p:RestoreAdditionalProjectFallbackFolders=
  -p:ResDBValidationHarness=true -p:BuildInParallel=false
  -p:ProjectServiceArtifactsRoot=<owned-artifacts>`: exit `0` for all five
  project references. The sole build was `dotnet build
  <ProjectServiceProject> --configuration Release --runtime win-x64
  --no-restore --no-incremental --disable-build-servers -maxcpucount:1
  -p:BuildInParallel=false -p:UseSharedCompilation=false
  -p:ResDBValidationHarness=true
  -p:ProjectServiceArtifactsRoot=<owned-artifacts>`: exit `0`, zero warnings
  and zero errors. This proves that the conditionally linked production Editor
  writer and dependencies compile in the validation assembly; it does not prove
  fixture execution.
- At the first `focused-full-rebuild-import-queue` invocation boundary, the
  bounded orchestration failed with the original PowerShell diagnostic
  `You cannot call a method on a null-valued expression.` No selector output,
  exit code, or fixture count was retained before the failure. Therefore the
  first selector has `0` attributable passing fixtures out of the planned six
  and is `INDETERMINATE`, not a product-test failure or PASS. Per first-failure
  stop, adjacent `focused-lifecycle` was `NOT RUN` (`0/9`), and no retry,
  repair, second run, restore, or build occurred. Total recorded chain time was
  `24619 ms`.
- Canonical bounded evidence is
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task066-20261001-03/result.json`.
  It binds the expanded digest, restore/build success markers, status `failure`,
  and the original exception. Cleanup outcome is `removed`, cleanup error
  `none`, and the exact owned run directory is absent after completion.
- NOT RUN or not accepted: attributable execution of the actual Editor writer,
  either selector's required passing count, Unity, Unity MCP, live Editor
  callbacks, Runtime deployment/activation, real/private resources, Index,
  Full Rebuild, full regression, performance, TASK-065 production
  Fact/query-freshness, stage, commit, push, or independent Verifier.
- Remaining risk: the source now compiles with the intended real-writer fixture
  boundary, but the single P1 remains open because no attributable fixture
  execution was retained. A new validation-only attempt requires a fresh
  User/Planner authorization; this attempt cannot self-authorize an
  orchestration repair or rerun.

`next_handoff`: owner=`User/Planner`; action=review the preserved source and
first-failure evidence, then decide whether to authorize one new bounded
validation-only attempt; gate=`no Verifier admission, TASK-066 PASS, v2
activation, or operational step from this PARTIAL result`;
dispatch_status=`not_dispatched`.

## Planner Validation Attribution and Authorization - 2026-10-01

Bounded read-only attribution after run `task066-20261001-03` identified a
validation orchestration error in log collection. The selector process was
created and reached wait/refresh before `(Get-Content -Raw ...).Trim()` on an
existing empty stdout or stderr file threw the null-method exception. The
outer error points to `Invoke-Task066Selector`; the retained exception does
not identify which of the two streams was empty. Exit/output/count recording
followed these reads and was not reached. Correct the phase description here
without rewriting the earlier immutable Result: the first selector did run,
but its historical exit code and fixture outcome remain unknown. Lifecycle
was not started. No historical PASS or FAIL may be inferred.

Within the User-authorized closure of the Editor-producer P1, Planner authorizes
one new validation-only attempt, run `task066-20261001-04`. No further product
source, fixture, schema, route, queue or TASK-065 edits are authorized. Retain
the compiled source snapshot
`57363fcf9ff38c9a429b38c8103c172cc78a74f71209afd830be739bade22a1e`
and its nine lock digests. Correct only the task-local orchestration: cast or
normalize null/empty redirected stream contents before trimming, record each
selector process exit code before reading/parsing logs, retain bounded results
for both selectors, and capture precise invocation/stack context on failure.
Parse any materialized PowerShell helper before executing it.

Use one fresh owned run, at most one pinned locked restore and one serial
Release/win-x64 validation-harness build; then once each queue selector (six
fixtures) and adjacent lifecycle (nine fixtures) from that assembly. The same
600-second chain budget and first-failure stop apply. No automatic rerun or
additional attempt. Keep the prior failing receipt intact and append a new
immutable validation-only Result with identity, source/locks, selector outcomes,
original error and cleanup. Passing stable attributable evidence admits the
already authorized independent read-only finding-only Verifier recheck.
Operational, protected-state, full-regression and repository-publication
restrictions from the preceding authorization remain in force.

## Coder Validation-only Result - 20261001T210030+0800

Status: `COMPLETE`; functional verdict `PASS`; evidence status `COMPLETE` for
the authorized source-only Editor-producer/Service-reader interoperability
boundary and its adjacent lifecycle regression. This does not activate v2 or
accept any operational gate.

- Admission retained branch `codex/resdb-development`, HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`. The preceding run03 Result and
  Planner attribution remain immutable. This validation-only attempt made zero
  product, fixture, schema, route, queue, TASK-065, lock-file, or runner-source
  changes. It did not stage, commit, push, reset, or clean protected state.
- The materialized task-local helper was
  `.codex-artifacts/unityresdb-validation/task066-20261001-04.ps1`, SHA-256
  `84adb3cdca25df44951c426be1b545cea9cfb7db2667cdde52688595a99d0890`.
  It was created with `apply_patch`, completely reviewed, and parsed before
  execution with PowerShell AST error count `0` and AST extent equal to the
  15893-byte file. Its two redirected streams use null-safe bounded reads; it
  records each process exit code before log reads, caps each selector log at
  1 MiB, and captures `InvocationInfo` plus `ScriptStackTrace` on failure.
- Expanded validation source identity was exactly
  `57363fcf9ff38c9a429b38c8103c172cc78a74f71209afd830be739bade22a1e`
  before allocation, after each validation phase, and after owned-run cleanup.
  It contained 281 files. The explicit Editor set remained
  `Editor/Core/UnityResDBJson.cs`, `Editor/Export/UnityResDBAtomicFile.cs`,
  `Editor/Watch/UnityResDBAssetChangeIngress.cs`,
  `Editor/Watch/UnityResDBAssetPostprocessor.cs`, and
  `Editor/Watch/UnityResDBImportQueueV2.cs`. All nine expected locked dependency
  digests matched before and after the chain.
- One fresh owned run `task066-20261001-04` used the existing common helpers.
  Its sole SDK-10.0.300 pinned locked restore was `dotnet restore
  <ProjectServiceProject> --runtime win-x64 --configfile <NuGet.config>
  --locked-mode --disable-parallel -p:RestoreFallbackFolders=
  -p:RestoreAdditionalProjectFallbackFolders=
  -p:ResDBValidationHarness=true -p:BuildInParallel=false
  -p:ProjectServiceArtifactsRoot=<owned-artifacts>`: exit `0` for all five
  project references. Its sole serial build was `dotnet build
  <ProjectServiceProject> --configuration Release --runtime win-x64
  --no-restore --no-incremental --disable-build-servers -maxcpucount:1
  -p:BuildInParallel=false -p:UseSharedCompilation=false
  -p:ResDBValidationHarness=true
  -p:ProjectServiceArtifactsRoot=<owned-artifacts>`: exit `0`, zero warnings,
  zero errors.
- From that same validation assembly, generated root, and source-bound
  environment, `focused-full-rebuild-import-queue --project-root
  <owned-synthetic-import-queue> --run-id task066-20261001-04` ran once: process
  created, exit `0`, empty stderr, exact summary
  `Focused Full Rebuild import queue fixtures: 6/6`. These six fixtures execute
  the conditionally linked production Editor writer and actual Service reader,
  covering the prior single-Inventory/no-Watcher, callback-during-build,
  corruption, durable-outcome/ack ordering boundaries plus exact normalized
  wire/GUID owning-path interoperability, nonempty writer/reader restart, and
  in-run cancellation retention assertions described by the frozen source.
- Adjacent `focused-lifecycle --project-root <owned-synthetic-lifecycle>
  --run-id task066-20261001-04` then ran once from the same assembly: process
  created, exit `0`, empty stderr, exact summary
  `Focused lifecycle fixtures: 9/9`. No other selector, restore, build, repair,
  or retry ran. Total recorded validation-chain time was `24893 ms`; original
  error `none`.
- Canonical evidence is
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task066-20261001-04/result.json`;
  per-selector source, invocation, process, exit, stdout/stderr and exact-summary
  evidence is
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task066-20261001-04/selectors.json`.
  Both report status `success` and the same source digest. Cleanup outcome is
  `removed`, cleanup error `none`, and the exact owned run directory is absent.
- NOT RUN: Unity, Unity MCP, live Editor callback timing, AssetDatabase behavior,
  Runtime deployment/activation, real/private resources, Index, Full Rebuild,
  full regression, performance, TASK-065 production Fact replacement/query
  freshness, stage, commit, push, or independent Verifier.
- Remaining risks are the separately declared live Unity callback and TASK-065
  production freshness/consumer gates. This source-only PASS does not prove or
  authorize those operational boundaries.

`next_handoff`: owner=`Planner`; action=automatically dispatch the already
authorized `resdb.verifier.deep` for one independent read-only finding-only
recheck of the original P1 and its immediate lifecycle regression against this
exact snapshot/evidence; gate=`matching expanded digest, 6/6 queue and 9/9
lifecycle evidence; no product edit or operational activation`;
dispatch_status=`not_dispatched`.

## Verifier Finding-only Recheck - 2026-10-01

Independent read-only `resdb.verifier.deep` recheck completed after Coder
stopped. Functional verdict: `PASS`. Evidence status: `COMPLETE` for the
authorized source-only Editor writer / Service reader boundary. Original P1:
`CLOSED`. New findings: none. Immediate regression: none found.

- HEAD remained `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`. The read-only
  source getter reproduced expanded snapshot
  `57363fcf9ff38c9a429b38c8103c172cc78a74f71209afd830be739bade22a1e`,
  281 files and the exact five Editor inputs; the nine lock files and task-local
  helper digest matched the stable handoff.
- The validation harness conditionally links and executes the actual production
  Editor writer, JSON and atomic I/O sources. Non-validation Runtime composition
  remains isolated. Actual Service readback directly covers GUID replacement
  owning-path hints, `.meta`-affected callbacks without an independent `.meta`
  event assumption, nonempty writer/reader restart, delayed durable-outcome
  acknowledgement and in-run cancellation retention of old generation/pending
  observations with candidate cleanup.
- The static Postprocessor -> ingress -> writer chain is intact. Ingress passes
  project/instance/config hash/roots/excludes from the validated configuration.
  The original single-Inventory/no-Watcher, during-build callback, corruption/
  old-generation and durable outcome/ack assertions were not weakened.
- `task066-20261001-04/result.json` and `selectors.json` bind the same digest:
  queue `6/6`, adjacent lifecycle `9/9`, same assembly, each selector once,
  exit `0`, empty stderr, elapsed `24893 ms`. Cleanup is `removed` and the owned
  run directory is absent. Evidence paths are the canonical project-service
  evidence directory recorded in the preceding Coder Result.
- The failed run03 receipt remains historical. Its first selector was started
  and ended, but the log-collection exception left historical exit/count/outcome
  unknown. That record was not interpreted as either a product PASS or FAIL.

Verifier did not rerun restore/build/selectors, edit files/evidence/Git, access
real/private resources, or operate Unity/MCP/Runtime/Index/Full Rebuild. Live
callback timing, AssetDatabase behavior, Runtime activation, full regression,
performance and TASK-065 production Fact/query freshness remain NOT RUN.

## Planner Closeout Decision - 2026-10-01

Accept the finding-only PASS and close TASK-066 as `DONE` for its declared
source-only prerequisite scope. The earlier FAIL/PARTIAL Results remain
immutable; run04 and this recheck close the original evidence gap. Stop this
review. A generated incremental sink proves transport/ack ordering here;
production Fact replacement and `require_fresh` consumption remain TASK-065
integration work. Live Unity callbacks, v2 activation and real-project Full
Rebuild acceptance require their separately declared gates. No publication
or next-task dispatch is implied by this closeout.

`next_handoff`: owner=`User/Planner`; action=align TASK-065 production
Fact/query-freshness closure against the accepted callback/Inventory boundary;
gate=`TASK-066 source-only DONE; operational activation remains deferred`;
dispatch_status=`review_complete`.
