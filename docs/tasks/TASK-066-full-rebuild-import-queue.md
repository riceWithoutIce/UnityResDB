# TASK-066: Full Rebuild import callback queue

## Status

PARTIAL

- Parent task: `TASK-058-full-rebuild-v1-closure`
- Design authority: `docs/contracts/fast-full-rebuild-v2.md`, Sections 1 and 4-6.
- Related task: `TASK-065-meta-coverage-closure` consumes the accepted v2
  callback/inventory boundary; its existing attempts remain historical.
- Active actor: `User/Planner`
- Active writer: `planner`
- Dispatch status: `awaiting_v2_implementation_authorization`; the prior Coder
  attempt ended `PARTIAL` without a stable implementation or Verifier admission.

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
- Action: resolve the Editor-to-Service callback protocol, Service automatic
  admission, and Worker single-inventory boundary as one v2 implementation
  attempt. Review TASK-065's pending source before any shared-file edit. Do
  not dispatch Verifier from the `PARTIAL` Coder Result below.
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
