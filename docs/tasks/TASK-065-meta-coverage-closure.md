# TASK-065: Full Rebuild v2 meta-coverage closure

## Status

DONE

- Parent task: `TASK-058-full-rebuild-v1-closure`
- Predecessor: `TASK-064-representative-v1-rebuild-gate` (`DONE` as one
  bounded attempt; representative functional verdict `FAIL`)
- Design authority: `docs/contracts/fast-full-rebuild-v2.md`, Sections 1-6.
- Prerequisite: TASK-066 v2 callback/fence/single-inventory boundary is
  accepted as source-only `DONE` / `PASS`; live Unity and Runtime activation
  remain separate gates.
- Active actor: `Planner`
- Active writer: `planner`
- Dispatch status: `source_only_closed`; Attempt 8 independent frozen review
  returned `PASS` / evidence `COMPLETE`. Closure covers source and generated
  focused acceptance only; v2 Runtime activation and real-project gates remain
  NOT RUN and require separate authorization. Earlier Results are immutable.

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.deep`
- Verifier: `resdb.verifier.deep`
- Selection reason: coverage identity, v2 Inventory/update boundary, publication, query
  consumers and Project Control diagnostics must change as one coherent
  cross-component contract. One stable Coder result admits one read-only
  frozen Verifier review under the same task authorization.

## Objective

Complete [Full Rebuild v2 coverage](../contracts/fast-full-rebuild-v2.md)
end to end in production source and generated focused fixtures. A missing
`.meta` silently excludes its resource from the GUID-bound index. A proven
version-control-conflicted `.meta` excludes only its resource and produces a
bounded completion diagnostic. Neither case may create stale or fabricated
Facts. Publication and every query consumer must identify v2, report coverage
incompleteness truthfully, and distinguish published baseline coverage from
pending Unity import updates. All other invalid input and state uncertainty
remain fail-closed.

TASK-064's terminal `source_epoch_route_failure` did not identify a
source-bound per-file cause. Historical conflicted `.meta` evidence is a
plausible lead, not a substitute for deterministic v2 acceptance. The User
reported repairing affected resources after that attempt; this task does not
reinspect them or rely on their current state.

## Scope

- Production manifest/meta admission and route selection under
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/`.
- V2 meta admission in the single initial Inventory and class-owned routes;
  post-publication incremental replacement/removal of affected identities,
  Facts, edges, exclusion counts and bounded diagnostics. TASK-066 owns the
  callback queue and Inventory handoff; integrate against its accepted boundary.
- Versioned Full Rebuild handoff/result/receipt, candidate/generation
  metadata, atomic publication and queued incremental policy continuity
  in their existing owners. Aggregator coverage validation is scoped to
  `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/`.
- Read-only Query Manager/session and Sidecar consumers under
  `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/src/`, plus
  `Packages/com.rice.unity-resdb/Editor/Query/` and the Project Control
  terminal-status path, only where v2 identity, incompleteness or bounded
  conflict diagnostics must be handled.
- Directly adjacent generated fixtures, one focused selector in
  `Program.cs` and `Run-Contract-Tests.ps1`, and necessary v2 wire-schema
  documentation in `docs/contracts/`. This task card receives append-only
  Results and Planner metadata updates.

Do not broaden to unrelated legacy producer, AssetDatabase indexing,
diagnostic Dataset/Forensic capture, large-YAML parsing, extension policy,
settings shape, or general UI redesign. If an existing shared schema cannot
carry v2 evidence without changing unrelated consumers, identify the exact
contract boundary before adding that scope.

## Frozen Product Rules

1. Keep one user-facing Full Rebuild command. Bind
   `full_rebuild_coverage_v2` from canonical request through active pointer
   and query response. Do not mutate or relabel v1 generations or interpret
   v2 with a v1 reader. A v2 candidate is a fresh full candidate, never an
   incremental blend with old-policy Facts.
2. A source without `.meta` is excluded before opening its source body. It
   creates no published record, Fact, edge, deferred/failure count or warning.
   A directory without `.meta` does not exclude descendants with usable
   `.meta`. Transient existence state is allowed in the initial Inventory or
   durable callback queue, never as a published resource record.
3. Conflict exclusion requires a deterministic, recognizable VCS conflict
   marker sequence in `.meta`; never choose among competing GUIDs. An
   ambiguous GUID without proven markers, other malformed `.meta`, I/O,
   identity drift or ownership uncertainty retains fail-closed behavior.
4. The baseline is built from one frozen initial Inventory. A required source
   identity that changes during its route fails closed. Unity callbacks during
   the rebuild remain queued; after successful baseline publication, the v2
   incremental route handles `.meta` creation, deletion, conflict introduction
   and repair, removing stale identities, Facts, edges and diagnostics.
5. An otherwise valid candidate with conflict exclusions may publish, but
   generation-wide relations are incomplete. Persist exact exclusion count
   and bounded project-relative diagnostics; represent
   `conflicted_meta_skipped` separately from `large_yaml_policy_disabled`.
   References cannot claim completeness while excluded sources could contain
   outgoing edges. Negative lookup cannot prove absence of an excluded GUID.
6. The v2 query response uses `query_schema_version=3` and a strict reader
   path. Search/Get/Dependencies may claim only per-result completeness
   actually proven. Old query v1/v2 schemas and v1 policy retain exact prior
   meanings. Unknown or mixed policy/schema pairs are rejected. Query and
   Project Control status separately expose `caught_up`, `pending`, or
   `unavailable` Unity-update state; `require_fresh` fails closed unless
   all observed updates through the reported watermark are durably accepted.
7. Successful completion with conflicts shows a clear, bounded exclusion
   summary in the Project Control completion view or its local log; terminal
   failure exits the active-progress state. Missing-meta exclusions remain
   silent. Diagnostic output must not contain source/meta content, GUIDs or
   absolute machine paths.
8. Preserve cancellation, one-Worker/one-Writer admission, integrity checks,
   failure-atomic publication, cleanup, recovery and old active continuity.
   Queued incremental maintenance after a v2 publication preserves v2 policy;
   it cannot fall back to v1 or trigger an automatic Full Rebuild.

## Constraints And Non-Goals

- This task authorizes no representative or Fixture source scan, Dataset
  capture, Unity/MCP action, Runtime publication, Index command, Full Rebuild,
  process control, full regression, Git stage/commit/push, or consumer-file
  modification. Those are separate operational gates after source review.
- Preserve all current dirty, protected and generated local state. Generated
  validation uses the existing owned project-local wrapper and cleanup rules;
  do not use uncontrolled system-temp fixtures or delete historical evidence.
- Coder is the sole source writer. Verifier remains read-only and starts only
  after a stable Coder snapshot, scoped changed-file disclosure and focused
  evidence. Findings return together to User/Planner; no direct Verifier-to-
  Coder interruption or automatic scope expansion.
- Do not query AIServer Memory/Wiki. Do not publish private resource paths,
  GUIDs, hashes, machine identity or raw logs in tracked results.
- The first target remains the `<=600s` user Full Rebuild, but synthetic
  fixtures cannot establish representative performance. No real rerun follows
  automatically from a source-level PASS.
- A projection is planning evidence, not a numeric prerequisite for a real
  run; v2 representative admission requires a separately authorized risk
  judgment and stop boundary.

## Acceptance Criteria

The following criteria are accepted at the frozen source/generated-focused
layer. These checks do not assert live Editor, Unity, Runtime, representative
Full Rebuild or performance acceptance.

- [x] The implementation documents the exact v2 wire identity/schema pairs
  and validates them across request, Worker, generation, pointer, queued
  maintenance and all read-only consumers; v1 remains readable unchanged.
- [x] Missing `.meta` sources across ordinary YAML, identity-only, opaque and
  deferred-large-YAML classes have zero source-body reads and zero published
  resource/Facts/edges/diagnostics; valid descendants are still included.
- [x] Proven conflict markers exclude only the affected resource with exact
  count and bounded path diagnostics. Ordinary malformed/ambiguous/unreadable
  or unstable `.meta` fails closed without publication.
- [x] Generated baseline and post-publication create/delete/repair/new-conflict
  cases use the TASK-066 queue boundary. Incremental publication removes stale
  contributions and updates conflict diagnostics; a route failure preserves
  the prior active generation with a distinct terminal outcome.
- [x] Publication, query-schema dispatch, Search/Get/Dependencies/References,
  negative lookup, Sidecar and Editor readers expose the exact v2
  incompleteness without false complete results; both omission reasons and
  old-generation compatibility are exercised. Pending/unavailable callbacks
  prevent a latest-known-import or `require_fresh` success claim.
- [x] Cancellation, cleanup failure, publication recovery and automatic
  incremental successor fixtures prove no partial generation, no mixed
  policy, and no loss of the initiating failure reason.
- [x] Terminal Project Control status distinguishes completed-with-conflicts,
  ordinary failure, and still-running progress; a bounded conflict summary
  is available in its completion view or local log without private identifiers.

## Gate Classification

- Functional hard gates: false identity/edge, stale candidate contribution,
  hidden query incompleteness, v1/v2 schema confusion, premature publication,
  lost cancellation/failure, or task-scoped focused failure.
- External prerequisites: none for generated source implementation; Unity,
  Runtime and representative-project gates are explicitly outside this task.
- Evidence warnings: Editor/Unity execution, Runtime, private Dataset, real
  Full Rebuild, complete regression and performance remain NOT RUN here.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.

## Verification

- Add and run once per attempt:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-meta-coverage -RunId <owned-run-id> -HardTimeoutSeconds 600`.
  The revised selector must include the v2 baseline and queued-update cases
  above, the accepted TASK-066 queue/Inventory boundary, and directly adjacent
  `focused-full-rebuild-v1` policy/query compatibility checks without
  launching a second full validation chain.
- The wrapper performs its pinned locked restore and serial Release/win-x64
  build. Report exact commands, exit codes, fixture counts, original error,
  source snapshot, owned cleanup and any unrun acceptance layer.
- The original implementation and repair budget is exhausted. A revised
  implementation/focused-run budget follows a separate User/Planner decision
  after TASK-066 acceptance. Preserve each earlier failed attempt as an
  immutable Result and stop a new attempt at its first failure. A contract
  contradiction, repeated identity/state failure, unexpected protected-state
  change, cleanup uncertainty, or a step exceeding 10 minutes returns to
  User/Planner.
- Verifier reviews the frozen scope and at most one adjacent regression
  boundary; it need not repeat an adequate source-bound Coder build. Unity
  EditMode/manual execution and representative performance are later gates.

## Result

Coder appends a concise Result with exact changed files, wire identity table,
source snapshot, focused counts, failures, cleanup, functional/evidence
verdicts and remaining risks. Planner appends the read-only Verifier verdict
without rewriting earlier attempts. A source-level PASS is not activation.

## Next

- Actor: `User/Planner`.
- Action: align a separate bounded v2 Runtime publication and FixtureProject
  operational acceptance gate before any activation, Unity callback or real
  Full Rebuild action. No new task or operational attempt is dispatched here.
- Gate: `source_only_done; runtime_unactivated; operational_authorization_required`.
- Dispatch status: `source_only_closed`.

## Coder Result 2026-09-30

### Stable handoff

- Coder source stage stopped after the three authorized focused attempts.
- Functional verdict: `FAIL`.
- Evidence status: `PARTIAL`.
- Stable attempted source snapshot:
  `a146789f1b8b645a4b35025ac9930f366b4bb4353f7b572fb891e213ebc46874`.
- The final build passed with `0 warnings / 0 errors`, but the focused selector
  remained `4/7`; the three v2 positive publication paths did not publish.
- The final fixture diagnostics prove that the observed active generation was
  the unchanged v1 generation produced by the adjacent compatibility fixture,
  not a partially published v2 generation. The wrapper cleanup outcome was
  `removed` with error `none`.
- No fourth attempt is authorized. The retained fixture errors do not include
  `FastFullRebuildRunResult.Reason`, so the common pre-publication failure code
  is not attributable from the preserved evidence. User/Planner must decide
  whether to authorize a new narrowly diagnostic attempt before Verifier
  admission. Verifier was not dispatched.

### Focused attempts

All attempts used:

`pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-meta-coverage -RunId <run-id> -HardTimeoutSeconds 600`

1. `task065-coder-attempt1`: exit `1`, source snapshot
   `9dca949ebcc2af27654d0edc8bcba8b78d348ba6fb242d6757ba45be0c55518b`.
   Compile failed at `ProductionManifestScanner.Path.cs(79,17)` with `CS0136`;
   fixtures were not run. Evidence cleanup: `removed`; cleanup error: `none`.
2. `task065-coder-attempt2`: exit `1`, source snapshot
   `a05a4e2679ef4fcfdbe7063aa16889202b1adc1f130e7270ddec365a917a3c7e`.
   Build passed with `0 warnings / 0 errors`; fixtures passed `4/7`.
   Failures were the missing-meta session observation, v2 bounded conflict
   publication, and the aggregate Epoch transition fixture. Evidence cleanup:
   `removed`; cleanup error: `none`.
3. `task065-coder-attempt3`: exit `1`, source snapshot
   `a146789f1b8b645a4b35025ac9930f366b4bb4353f7b572fb891e213ebc46874`.
   Build passed with `0 warnings / 0 errors`; fixtures passed `4/7`.
   `v2_missing_meta_is_silent_before_source_read` failed its aggregate
   postcondition. `v2_conflicts_publish_bounded_query_incompleteness` reported
   `published=False` and the prior v1 active control. The Epoch fixture
   identified its first failing subcase as `create`, also with
   `published=False`. Evidence cleanup: `removed`; cleanup error: `none`.

Evidence is retained under
`.codex-artifacts/unityresdb-validation/evidence/project-service/<run-id>/result.json`.

### Frozen wire mapping

| Boundary | v1 | v2 meta coverage |
| --- | --- | --- |
| command | `full_rebuild_v1` | `full_rebuild_v2` |
| coverage / handoff | `full_rebuild_coverage_v1` / `resdb-index-worker-fast-handoff-v2` | `full_rebuild_coverage_v2` / `resdb-index-worker-fast-handoff-v3` |
| coverage / Source Epoch receipt | `full_rebuild_coverage_v1` / `resdb-source-epoch-worker-receipt-v2` | `full_rebuild_coverage_v2` / `resdb-source-epoch-worker-receipt-v3` |
| result identity / schema | `full_rebuild_result_v1` / `full_rebuild_result_v2` | `full_rebuild_result_v2` / `full_rebuild_result_v3` |
| candidate database | `external-fact-staging-v6`, user version `6` | `external-fact-staging-v7`, user version `7` |
| generation manifest | `unity-resdb-external-generation-v2` | `unity-resdb-external-generation-v3` |
| active pointer | `unity-resdb-external-active-v2` | `unity-resdb-external-active-v3` |
| query response | `full_rebuild_coverage_v1`, schema `2` | `full_rebuild_coverage_v2`, schema `3` |

### Task-scoped changed files

- `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBExternalControlProtocol.cs`
- `Packages/com.rice.unity-resdb/Editor/Query/UnityResDBExternalQueryRun.cs`
- `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorContracts.cs`
- `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorDatabase.cs`
- `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/ImmutableGenerationPublisher.cs`
- `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/SingleWriterFactAggregator.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlProtocol.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalGenerationQuerySession.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalProjectQueryManager.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildProduction.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastRouteIntegrationContractTests.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildMetaCoverageContractTests.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexJobPhaseTiming.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexLifecycleReceipt.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionManifestScanner.Path.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGate.cs`
- `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/src/UnityResDB.Sidecar/ExternalMcpBridge.cs`
- `docs/contracts/fast-full-rebuild-v2.md`
- `docs/tasks/TASK-065-meta-coverage-closure.md`

### Acceptance layers not run

Unity/EditMode, Unity MCP, Runtime activation/publication, representative or
real project resource scan, Dataset/Forensic capture, Index command, real Full
Rebuild, complete regression, device, performance, release acceptance, Git
stage/commit/push and deployment were all `NOT RUN`. Existing Fixture/MCP
working-tree changes and generated evidence were preserved.

## Planner Read-Only Attribution 2026-09-30

No command, build, selector, Unity, Runtime or resource operation was run.
The Attempt 3 evidence remains `4/7`, with all three v2 positive cases
unpublished; it does not retain `FastFullRebuildRunResult.Reason`.

A source-level failure boundary is present in `SourceEpochWorkerGate.RunBoundAsync`:
the v2 `SourceEpochWorkerReceipt` adds an `IReadOnlyList<string>`
`ConflictedMetaPaths`. After writing and reading the canonical receipt, the
gate compares `receiptEvidence.Receipt != receipt` using record equality.
Readback reconstructs the list, so reference-based list equality rejects
content-identical v2 receipts, including an empty list. The gate then throws
`source_epoch_worker_receipt_replaced` before calling publication. Legacy v1
receipts have a null list and do not expose this comparison failure. This is
a deterministic source defect and a high-confidence shared explanation of
the three v2 publication failures, but the retained run evidence does not
prove that exact terminal reason was observed in Attempt 3. Other failures
after this boundary remain unassessed.

Recommended decision: authorize one new bounded repair attempt that replaces
the readback record comparison with strict canonical receipt byte/hash or
field-plus-sequence equality, preserves the existing identity checks, and
adds deterministic nonempty and empty conflict-path readback assertions.
The focused failure output must include the run outcome and reason. Stop on
the first failure, preserve prior evidence, and hand a passing stable
snapshot to read-only Verifier. No new attempt, Verifier review, operational
capture or publication is authorized by this attribution alone.

## Coder Result: Receipt Readback Repair Attempt 4 (2026-09-30)

- User authorized one bounded repair attempt for the v2 receipt comparison,
  empty/nonempty conflict-path assertions, and terminal outcome/reason output.
- Branch: `codex/resdb-development`; HEAD:
  `c3ecdfb013e11522e3bfa3fbd0492af4f646364a`; staging empty.
- Changed in this attempt: `SourceEpochWorkerGate.cs` and
  `FullRebuildMetaCoverageContractTests.cs` in the Project Service module.
  Earlier TASK-065 changes and protected local state were preserved.
- The receipt readback now compares all scalar fields plus the conflict-path
  sequence ordinally. The empty-path and two-path generated fixtures assert
  the persisted receipt; failing positive cases report outcome and reason.
- One run only: `task065-receipt-repair-attempt4`, selector
  `focused-full-rebuild-meta-coverage`, hard timeout `600s`. The bounded
  wrapper's pinned locked restore passed; serial Release/win-x64 build passed
  with `0 warnings / 0 errors`; focused selector failed `6/7`, exit `1`.
- Source snapshot SHA-256:
  `f0918aed796d678b2c024ea1d58a14a6363e328d25e16bd55795985fba7a995b`.
  Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task065-receipt-repair-attempt4/result.json`.
  Evidence status `failure`; cleanup `removed`, error `none`.
- The missing-meta publication and bounded conflict/query fixture now pass.
  The only remaining failure is the first Epoch `create` subcase:
  `published=false`, `outcome=failed`, `reason=source_epoch_route_failure`;
  prior v1 active generation remains and no partial v2 publication is shown.
  The nested route exception was not retained in the evidence, so its precise
  source boundary is not proven.
- Functional verdict `FAIL`; evidence status `PARTIAL`. No automatic next
  attempt and no Verifier handoff. Unity/EditMode, MCP, Runtime, real resources,
  Dataset, Index, Full Rebuild, full regression, performance, Git stage/commit/
  push and deployment remain `NOT RUN`.

### Next decision

The receipt comparison defect is closed by the two passing v2 publication
fixtures, but the v2 Epoch transition remains unproven. Because this is the
fourth attempt, first review the intended ownership of absent-to-present
`.meta` transitions across Inventory, route selection and candidate update.
Decide whether the design needs adjustment or whether to authorize a narrow
diagnostic attempt that preserves the inner route failure without another
blind repair. Verifier stays read-only and undispatched until a passing,
stable Coder snapshot exists.

## Planner Bounded Attribution: Epoch Create (2026-09-30)

- User authorized one bounded attribution, not a production repair. One
  generated focused run was made: `task065-epoch-attribution-attempt5`, with
  the existing `600s` hard timeout. Locked restore and serial Release/win-x64
  build passed with `0 warnings / 0 errors`; focused result remained `6/7`,
  exit `1`. Evidence status was `failure`; owned cleanup was `removed`, error
  `none`. Staging remained empty and protected local state was not changed.
- Diagnostic source snapshot SHA-256:
  `bbd74a00b8c07087b2c437a2d17dee70c8467284c4cbdffe358c01dc99d6d35f`.
  Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task065-epoch-attribution-attempt5/result.json`.
  This snapshot included a temporary, sanitized Kernel exception-code print.
  That diagnostic code was removed after the run and is not part of the
  retained working source.
- The final code emitted for the failing `create` subcase was
  `stage=dirty_dispatch`, inner type `IndexWorkerContractException`, code
  `unity_yaml_yaml_syntax_error`. Other diagnostic lines arose from separate
  expected-failure fixtures and do not identify this subcase.
- The generated `Assets/Late.asset` begins as a missing-meta source containing
  only `%YAML 1.1` plus a newline. After the fixture creates its `.meta`, v2
  admits it to the ordinary YAML route, where that header-only source is
  rejected. This proves an invalid generated positive fixture at the first
  failing boundary; it does not prove a production Epoch defect. The later
  `repair` subcase also uses header-only YAML, but was not reached, so its
  outcome remains unverified. Delete and new-conflict were likewise not
  reached within this aggregate fixture.
- No production route, schema, contract or fixture input was repaired; no
  second diagnostic run was made. Verifier remains undispatched and TASK-065
  remains `FAIL`/`PARTIAL` until the full frozen focused scope passes.

Next decision: authorize a fixture-only correction that supplies valid
generated ordinary YAML for the `create` and `repair` positive cases, without
weakening transition assertions or changing production routing. Run one
bounded focused recheck, stop at the first failed attempt, and then decide
whether the remaining transitions need a production fix. Unity, Runtime,
real resources, Full Rebuild, complete regression, Git stage/commit/push and
deployment remain `NOT RUN`.

## Planner Scope Alignment - 2026-10-01

The active task definition above now follows the combined v2 Unity-import and
meta-coverage contract. Attempt 1-5 Results and their original Epoch fixtures
remain immutable history; their `6/7` source-only evidence does not establish
the revised callback, single-inventory, incremental or reader requirements.
Existing uncommitted TASK-065 source is retained for the later coordinated
integration and must be inspected, not overwritten or treated as accepted.
TASK-066 is the prerequisite boundary. No Coder or Verifier was dispatched by
this documentation alignment.

## Planner Prerequisite Acceptance And Next Alignment - 2026-10-01

TASK-066 is closed as source-only `DONE` / functional `PASS` / evidence
`COMPLETE`. Its accepted run `task066-20261001-04` covers the actual Editor
writer to Service reader boundary, queue `6/6` and adjacent lifecycle `9/9`;
the independent finding-only review closed the original P1. See the
[TASK-066 closeout](TASK-066-full-rebuild-import-queue.md#planner-closeout-decision---2026-10-01).
This satisfies the source prerequisite, not live Unity, v2 activation, or
TASK-065 production Fact/query-freshness acceptance.

Bounded source inspection confirms that the production Service entry supplies
no `IImportQueueIncrementalSinkV2`. The current queue sink is generated-test
only, and the v2 freshness branch retains `lagging` / `pending_changes` rather
than reporting the durable queue watermark. These are the already-declared
TASK-065 integration boundary, not reasons to reopen the accepted TASK-066
transport review.

The proposed next implementation is one coherent production slice: initial
meta coverage -> atomic v2 baseline -> actual path-scoped incremental
replacement/removal -> durable queue acknowledgement -> query and Project
Control freshness. Incremental acceptance must bind the observation and its
real publication outcome; legitimate successor pointer advancement must remain
distinct from unrelated active-generation drift. Reuse the existing production
routes and publication owners, without an automatic Full Rebuild fallback.

Revise the historical in-rebuild Epoch mutation fixtures to exercise the
current baseline-then-callback-update sequence through the actual production
integration. Positive ordinary-YAML inputs must be valid. Generated-only
acceptance must check stale contribution removal, exclusion diagnostics,
pending/unavailable freshness, cancellation and prior-generation continuity;
it must not substitute a synthetic sink for production Fact replacement.

Attempt 1-5 Results remain immutable and are not current v2 acceptance. This
closeout/alignment changes documentation only: no Coder/Verifier dispatch,
new implementation or validation budget, source edit, test, Unity/MCP action,
Runtime activation, representative run, Git stage/commit/push, or cleanup is
authorized or performed here.

`next_handoff`: owner=`User/Planner`; action=confirm the coherent TASK-065 v2
integration scope and its new bounded Coder-to-Verifier authorization;
gate=`TASK-066 source prerequisite accepted; TASK-065 implementation not yet authorized`;
dispatch_status=`awaiting_v2_integration_authorization`.

## User/Planner Authorization: Attempt 6 V2 Production Integration - 2026-10-01

The User confirmed the coherent scope and instructed continuation after the
TASK-066 closeout. This authorizes one new source-only implementation attempt
and its subsequent independent frozen Verifier stage in `subagent` mode,
under the declared deep profiles. This is not another fixture-only repair of
the historical in-rebuild Epoch test. Attempt 1-5 and TASK-066 Results remain
immutable. No separate role-start confirmation is required within this chain.

### One coherent implementation boundary

1. Finish the frozen v2 meta admission and baseline publication across the
   existing production owners. Missing-meta files stay silent and unread;
   recognizable conflicts remain bounded, diagnosed exclusions; other invalid
   inputs and required per-source identity drift remain fail-closed.
2. Wire a real production `IImportQueueIncrementalSinkV2` into the actual
   Service entry, not merely through a test parameter. After successful v2
   baseline publication, reuse the existing production readers/routes and
   Aggregator/publication owners to replace or remove only affected path-owned
   contributions. Re-evaluate meta create/delete/conflict repair/introduction,
   GUID replacement and moved owning paths. Preserve unchanged contributions,
   v2 policy, exact conflict count and bounded diagnostics in each successor.
3. Bind durable incremental acceptance to the observation identity and the
   actual parent/successor publication outcome before queue acknowledgement.
   Serial successor advancement is legitimate; an unrelated active-generation
   change is not. Preserve acknowledgement ordering and restart/recovery so
   published-but-not-yet-acknowledged work cannot be lost or falsely caught up.
   Any necessary integration outcome fields belong to their existing owner;
   preserve accepted observation/head/fence meanings and document strict wire
   dispatch rather than silently redefining an old schema.
4. Connect queue watermark/update state to production Query Manager, Sidecar,
   Editor readers and Project Control. Distinguish generation relation coverage
   from `caught_up | pending | unavailable`. Pending/unavailable cannot satisfy
   `require_fresh`; a published baseline may remain readable while catching up.
   `caught_up` means applied durable Unity observations through the reported
   watermark, not proof of every external filesystem change. Preserve all v1
   wire meanings and reject unknown/mixed policy/schema pairs.
5. Revise the generated acceptance cases from in-rebuild convergence to one
   frozen Inventory -> actual Editor writer/Service reader -> baseline
   publication -> real queued incremental successor -> query/status readback.
   Valid ordinary-YAML positive inputs are required. Do not weaken stale-Fact,
   edge, diagnostics, cancellation, cleanup or old-generation assertions.

The existing Scope and Acceptance Criteria remain the governing boundary.
Directly related queue outcome integration, snapshot/selector wiring and
necessary contract documentation are included; broad cleanup, a second Full
Rebuild route, an OS Watcher or source polling, new settings/extension policy,
large-YAML parsing and unrelated redesign are excluded. TASK-066's accepted
transport assertions remain regressions, not a new comprehensive audit.

### Implementation and validation budget

- One implementation attempt: `Attempt 6`. Routine in-scope source and fixture
  corrections may be completed before its frozen validation chain. There is
  no preauthorized second restore/build/selector chain or new repair attempt.
- Use the exact Verification command above with a unique owned RunId beginning
  `task065-v2-attempt6-` and `-HardTimeoutSeconds 600`. The one wrapper chain
  owns at most one pinned locked restore and one serial Release/win-x64
  `--no-restore` build. Run the focused selector only if build succeeds.
- The revised `focused-full-rebuild-meta-coverage` selector must include the
  production v2 cases, the six accepted TASK-066 queue boundary fixtures and
  directly adjacent `FullRebuildV1ContractTests` policy/query compatibility in
  the same built assembly and validation invocation. Do not launch another
  wrapper, restore/build or unrelated suite; disclose exact component counts.
- Freeze the complete task-scoped source snapshot, including exact production
  Editor writer/callback inputs and any changed Editor query/control reader
  inputs relevant to this handoff. Extend the existing exact-path snapshot
  list if needed; do not scan the entire Editor tree. Bind the same digest to
  evidence and Result; disclose source-only/Unity-only acceptance limitations.
- Preserve all nine lock digests, prior evidence and current unrelated dirty
  state. Validate only within owned project-local generated roots, and retain
  bounded canonical evidence while removing only this run's owned disposable
  state. No broad or system-temp cleanup is authorized.
- The first restore/build/focused, ownership, evidence, cleanup or source-drift
  failure ends this attempt. Preserve the initiating error, record FAIL/PARTIAL
  as appropriate, and return to User/Planner without retry or Verifier dispatch.
  No further check starts after a step exceeds ten minutes; report the elapsed
  boundary. The selector has its explicit owned-run hard timeout above.
- A contradictory contract, repeated identity/state failure or requirement
  outside this frozen scope also returns to User/Planner; do not add fallback
  rescans, allowlists or test-only success paths to make the suite pass.

### Frozen review admission and handoff

Coder must stop all writing and append one attributable Attempt 6 Result with
exact changed files, production entry/sink and reader wiring, wire identity
table, source snapshot, command/exit/component counts, original error,
cleanup/evidence result, nine-lock/protected-state comparison, NOT RUN and
remaining risks. Review admission requires successful build/focused evidence,
stable matching source, known owned cleanup and no unexplained protected drift.
Otherwise the parent returns the consolidated result to User/Planner.

After admission, the parent starts one independent `resdb.verifier.deep` with
the frozen task/Result/evidence. It reviews only the frozen acceptance and
immediate regression, does not repeat adequate build evidence, and does not
edit implementation, task card, evidence or Git. It returns findings once to
User/Planner; no automatic repair is authorized. The parent persists that
report and task metadata after the writer has stopped.

Unity/EditMode, Unity MCP, Runtime/Service execution against a real project,
deployment, private or representative resources, Dataset/Index/Full Rebuild,
performance, full regression, external process control, Git stage/commit/push
and protected consumer-file changes remain NOT AUTHORIZED / NOT RUN.

`next_handoff`: owner=`Coder`; action=execute Attempt 6 and return one stable
source-only Result; gate=`one bounded chain; automatic read-only Verifier only
after admission`; dispatch_status=`authorized_coder_ready`.

## Coder Result: Attempt 6 V2 Production Integration (2026-10-02)

### Verdict and immutable evidence

- Functional verdict: `FAIL`; evidence status: `PARTIAL`. The source compiled,
  but the focused production slice did not pass, so frozen Verifier admission
  is denied and no Verifier was dispatched.
- One authorized wrapper invocation only:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-meta-coverage -RunId task065-v2-attempt6-20261001T160326694Z -HardTimeoutSeconds 600`.
  Exit code: `1`. The pinned locked restore succeeded; the serial
  Release/win-x64 `--no-restore` build succeeded with `0 warnings / 0 errors`.
- Exact component counts from the single selector invocation were TASK-065
  production meta coverage `3/7`, TASK-066 import queue `6/6`, and adjacent
  Full Rebuild v1 `2/2` (`11/15` aggregate).
- Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task065-v2-attempt6-20261001T160326694Z/result.json`.
  Evidence status is `failure`; elapsed time is `28715 ms`; owned cleanup is
  `removed`; cleanup error is `none`. The owned run workspace is absent after
  cleanup. Prior evidence was preserved byte-for-byte.
- The frozen validation source set contains `286` exact paths and has SHA-256
  `b50959ccaa30a3c1f01b1088028fed926e19b2d8fcec593ec7318c489d210bc9`.
  The same digest is recorded in evidence and remained unchanged after the
  failed selector. HEAD remained
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging remained empty;
  `git diff --check` remained clean.
- All nine validation lock digests matched their pre-run values. All eight
  pre-existing protected `.codex/config.toml` / `FixtureProject/**` dirty-state
  entries matched their pre-run status and content identities. The 88
  pre-existing canonical evidence files also matched their pre-run snapshot;
  this attempt added only its result evidence.

### Initiating failure and bounded attribution

The first failed fixture was
`v2_production_incremental_replaces_affected_contributions`. Its initiating
error was `IndexWorkerContractException` / `source_root_kind_mismatch`:
`Physical source binding does not match its declared Unity root kind.` The
same admission error affected
`v2_successor_recovery_and_unrelated_drift_fail_closed`,
`v2_pending_unavailable_and_caught_up_are_strict`, and
`v2_incremental_cancellation_cleanup_and_publication_are_atomic`.

The frozen source attributes the shared failure before baseline publication or
incremental sink execution: `GeneratedV2Project` supplies its generated Unity
project `Assets` directory as `productionSourceRoot`, while
`FastRouteIntegrationContractTests.ProductionFixture` still constructs the
corresponding `IndexWorkerSourceRoot` with `SyntheticFixture: true`.
`ValidatePhysicalRootForIntegration` consequently requires that physical root
under the validation run root rather than under the generated Unity project's
`Assets` root and rejects it. This is a generated fixture admission defect;
the failed evidence does not establish a production sink defect, and the four
downstream production assertions were not reached. No correction or second
restore/build/selector chain is authorized or performed.

The passing TASK-065 components were the missing-meta zero-read case, bounded
conflict publication/query incompleteness, and unproven-meta failure atomicity.
The accepted TASK-066 `6/6` transport boundary and adjacent v1 `2/2`
compatibility checks also remained passing in the combined assembly.

### Frozen production wiring and wire identities

The stable source snapshot wires `ProductionProjectServiceHost.RunAsync` to a
real `ProductionImportQueueIncrementalSinkV2` by default. After a durable v2
baseline, the queue drain binds each observation to a durable intent, copies
the active v2 Aggregator generation, replaces or removes affected path-owned
contributions through production routes, publishes only a serial successor,
persists the publication-bound outcome, and acknowledges afterward. Recovery
accepts the intended published successor but rejects unrelated active drift.
Queue update state feeds Query Manager schema 3 and Project Control status v2;
the Sidecar and Editor query/status readers dispatch the strict v1/v2 pairs.
This wiring is source-reviewed and compiled, but its four production fixtures
did not execute past source-root admission in this attempt.

| Boundary | v1 | v2 meta coverage |
| --- | --- | --- |
| command | `full_rebuild_v1` | `full_rebuild_v2` |
| handoff | `resdb-index-worker-fast-handoff-v2` / `full_rebuild_coverage_v1` | `resdb-index-worker-fast-handoff-v3` / `full_rebuild_coverage_v2` |
| Source Epoch receipt | `resdb-source-epoch-worker-receipt-v2` | `resdb-source-epoch-worker-receipt-v3` |
| result identity / schema | `full_rebuild_result_v1` / `full_rebuild_result_v2` | `full_rebuild_result_v2` / `full_rebuild_result_v3` |
| candidate database | `external-fact-staging-v6`, user version `6` | `external-fact-staging-v7`, user version `7` |
| generation manifest / active pointer | `unity-resdb-external-generation-v2` / `unity-resdb-external-active-v2` | `unity-resdb-external-generation-v3` / `unity-resdb-external-active-v3` |
| query response | query schema `2` | query schema `3` with `caught_up \| pending \| unavailable` watermarks |
| queue outcome | `resdb-import-incremental-outcome-v2` | `resdb-import-incremental-outcome-v3` parent/successor outcome |
| Project Control status | `resdb-project-service-status-v1` | `resdb-project-service-status-v2` |

### Frozen changed-file disclosure

This handoff includes the carried-forward accepted TASK-066 prerequisite and
the prior immutable TASK-065 source. Protected consumer state and generated
evidence are excluded from this task-scoped list and were not modified:

- `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBExternalControlProtocol.cs`
- `Packages/com.rice.unity-resdb/Editor/Control/UnityResDBProjectWindow.cs`
- `Packages/com.rice.unity-resdb/Editor/Query/UnityResDBExternalQueryRun.cs`
- `Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBAssetChangeIngress.cs`
- `Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBImportQueueV2.cs`
- `Packages/com.rice.unity-resdb/Editor/Watch/UnityResDBImportQueueV2.cs.meta`
- `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorContracts.cs`
- `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/AggregatorDatabase.cs`
- `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/ImmutableGenerationPublisher.cs`
- `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/SingleWriterFactAggregator.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/ProjectService.Common.ps1`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/BoundedWatcherAccumulator.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlProtocol.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalGenerationQuerySession.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalProjectQueryManager.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildCoordinator.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildProduction.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastRouteIntegrationContractTests.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildImportQueueV2.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildImportQueueV2ContractTests.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildIncrementalProduction.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildMetaCoverageContractTests.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexJobPhaseTiming.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexLifecycleReceipt.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionManifestScanner.Path.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ProductionProjectService.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochKernel.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochProductionWorkerSession.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/SourceEpochWorkerGate.cs`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/UnityResDB.ProjectService.Poc.csproj`
- `Packages/com.rice.unity-resdb/Tools~/resdb-mcp/src/UnityResDB.Sidecar/ExternalMcpBridge.cs`
- `docs/ROADMAP.md`
- `docs/contracts/full-rebuild-import-queue-v2.md`
- `docs/tasks/TASK-065-meta-coverage-closure.md`
- `docs/tasks/TASK-066-full-rebuild-import-queue.md`

### NOT RUN and next decision

Unity/EditMode, Unity MCP, live Runtime/Service execution, deployment, private
or representative resources, Dataset/Index/real Full Rebuild, performance,
full regression, device/release acceptance, external process control and Git
stage/commit/push remain `NOT RUN`. The four production incremental assertions
also remain unproven because their fixtures stopped at source-root admission.

`next_handoff`: owner=`User/Planner`; action=decide whether to authorize a new
fixture-only source-root binding correction and one separately bounded focused
chain; gate=`Attempt 6 failed before production incremental execution; no
Verifier admission`; dispatch_status=`returned_to_user_planner`.

## Planner Attempt 6 Disposition - 2026-10-02

Coder has stopped all writing. Receive Attempt 6 as functional `FAIL` /
evidence `PARTIAL`, not a product BLOCKER and not v2 acceptance. The one
authorized validation chain is consumed: locked restore and Release/win-x64
build passed with `0 warnings / 0 errors`; TASK-065 `3/7`, TASK-066 `6/6` and
adjacent v1 `2/2` give `11/15`. The canonical receipt matches the Coder source
digest and records `28715 ms`, `failure`, cleanup `removed`, error `none`.
No restore/build/focused rerun or Verifier dispatch was performed by Planner.

A bounded read of the exact failing declaration and validator confirms the
reported attribution. `ProductionFixture` accepts a generated project Assets
directory through `productionSourceRoot`, but unconditionally declares
`SyntheticFixture: true`. The unchanged production validator then requires a
root under the validation RunRoot and correctly rejects that Assets binding.
All four new production groups stopped at this admission boundary; their
sink/recovery/freshness/cancellation assertions remain unproven. This is a
fixture integration omission, not evidence that the product source-root
validation is over-conservative or that the production sink is defective.

Recommend one new, strictly fixture-only repair within TASK-065, not a new task
number or a requirement redesign: distinguish the helper's existing synthetic
root from an explicitly supplied generated-project Assets root. Preserve old
helper ownership/cleanup and the production root-kind/reparse validation.
The direct repair location is `FastRouteIntegrationContractTests.cs`,
`ProductionFixture` source-binding construction; change a caller only if
necessary to express that distinction. Do not weaken assertions, relabel a
foreign path, move real resources, or change production routing/schema/guards.
The same four production groups and existing adjacent checks still need one
new source-bound restore/build/focused chain before frozen review.

This recommendation is not an Attempt 7 authorization. Preserve all earlier
Results, the current production implementation, protected local state and
evidence; no new source edits, validation, Verifier, Unity/MCP/Runtime,
representative run, Git stage/commit/push or cleanup is authorized by this
disposition. TASK-066 remains source-only `DONE` / `PASS`.

`next_handoff`: owner=`User`; action=authorize or defer the narrow fixture
binding repair and its new validation-to-Verifier chain;
gate=`Attempt 6 exhausted; production v2 acceptance remains unproven`;
dispatch_status=`awaiting_fixture_binding_repair_authorization`.

## User/Planner Authorization: Attempt 7 Fixture Binding Repair - 2026-10-02

The User confirmed the aligned fixture-only repair and instructed continuation.
This authorizes one Coder attempt and, only after a stable passing handoff,
one independent read-only Verifier stage under the declared deep subagent
profiles. Attempt 1-6 Results and TASK-066 acceptance remain immutable.

### Frozen repair boundary

- Modify only `FastRouteIntegrationContractTests.cs`, the shared
  `ProductionFixture` source-binding declaration: the existing dedicated
  generated-source directory retains `SyntheticFixture=true`; an explicitly
  supplied generated-project Assets root uses `SyntheticFixture=false` and
  remains subject to the unchanged production root-kind validation.
- Preserve source ownership, generated-project containment, reparse checks,
  cleanup responsibilities, all fixture inputs and every assertion. Do not
  change callers, the production validator, routes, schemas, publication,
  recovery, query, queue or cancellation semantics. If the one-file repair is
  insufficient, return the exact new boundary to User/Planner rather than
  expanding this authorization.
- Coder may append its attributable Attempt 7 Result to this card. No real
  FixtureProject or representative resources may be read, written or moved.
  Generated disposable data remains confined to the established owned run.

### One bounded validation and review chain

- Freeze the complete existing task source snapshot and invoke exactly once:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-meta-coverage -RunId <task065-v2-attempt7-owned-id> -HardTimeoutSeconds 600`.
- The one wrapper owns at most one pinned locked restore and one serial
  Release/win-x64 `--no-restore` build. Focused execution follows only a
  successful build. Required counts are TASK-065 `7/7`, accepted TASK-066
  queue `6/6` and adjacent v1 `2/2`, together `15/15` in that same invocation.
  All four previously blocked production groups must reach their unchanged
  behavior assertions; clearing admission alone is not acceptance.
- Stop at the first restore/build/focused, ownership, cleanup, evidence,
  source-drift or timeout failure. Preserve original errors; no retry, second
  chain, additional suite or automatic Attempt 8 is authorized.
- Preserve the nine locks, protected local state, existing dirty sources and
  earlier evidence. Disclose the exact attempt changes, branch/HEAD, source
  digest, command/exits/component counts, evidence path and owned cleanup.
- Only stable passing source-bound evidence, known cleanup and no unexplained
  protected drift admit Verifier. Verifier checks this binding repair and
  immediate regression against the unchanged frozen TASK-065 requirements;
  it does not repeat adequate build/test evidence or begin a broader audit.
  It returns one read-only report for Planner to persist, without source,
  card, evidence or Git writes and without dispatching another repair.

Unity/EditMode, Unity MCP, Runtime publication or live Service execution,
Dataset capture, real Index/Full Rebuild, private/representative resources,
performance, full regression, process control and Git stage/commit/push remain
NOT AUTHORIZED. Generated source evidence is not live project activation.

`next_handoff`: owner=`Coder`; action=execute Attempt 7 and return one stable
Result; gate=`one bounded chain; automatic frozen Verifier only after admission`;
dispatch_status=`attempt7_fixture_binding_coder_authorized`.

## Coder Result: Attempt 7 Fixture Binding Repair (2026-10-02)

### Verdict and exact attempt delta

- Functional verdict: `FAIL`; evidence status: `PARTIAL`. The authorized
  binding correction compiled and cleared the Attempt 6 source-root admission
  failure, but the single focused chain finished `14/15`. Frozen Verifier
  admission is denied and no Verifier was dispatched.
- The only implementation delta was in
  `FastRouteIntegrationContractTests.cs`, `ProductionFixture`: changed
  `SyntheticFixture: true` to
  `SyntheticFixture: productionSourceRoot == null`. Its dedicated
  `generated-source` directory therefore retains `true`, while an explicitly
  supplied generated-project `Assets` root uses `false` and remains subject to
  the unchanged production root-kind/containment validation. No caller,
  validator, production route, schema, queue, query, publication, recovery,
  cancellation, input or assertion changed. This Result is the only other
  Attempt 7 write.
- The implementation file SHA-256 changed from
  `a3aeee57576f417d383ddecc4fedf6f4773f086df98ec45587aa34c0065d2590`
  to `22b6ffb9f17df55be22462b78beb7102ad8e9eb7b0b17bdc96deefe21066d469`.

### One bounded validation and initiating failure

- The sole wrapper invocation was:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-meta-coverage -RunId task065-v2-attempt7-20261002T030505521Z -HardTimeoutSeconds 600`.
  The pinned locked restore exited `0`; the serial Release/win-x64
  `--no-restore` build exited `0` with `0 warnings / 0 errors`; the focused
  selector and wrapper exited `1`.
- Exact counts were TASK-065 production meta coverage `6/7`, accepted TASK-066
  import queue `6/6`, and adjacent Full Rebuild v1 `2/2`, for `14/15`
  aggregate. The three other formerly admission-blocked production groups
  passed; no `source_root_kind_mismatch` was reported.
- The sole failure was
  `v2_pending_unavailable_and_caught_up_are_strict`. Its original exception was
  `ExternalQueryException: No validated external query generation is available.`
  The fixture had passed source-root admission, baseline publication and active
  generation readback, then failed its first `require_fresh` status query at
  `FullRebuildMetaCoverageContractTests.cs:463`; session selection returned no
  validated generation at `ExternalProjectQueryManager.cs:303`. The evidence
  does not attribute whether this next boundary is a query-reader defect or a
  fixture-integration omission. No query or production correction is authorized
  by Attempt 7, so the attempt stopped without retry or a second suite.
- Canonical evidence is
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task065-v2-attempt7-20261002T030505521Z/result.json`,
  SHA-256
  `8f29ed33c2ed98815db249b4213c82c4586d681acc1d3d129f5755aaf263c61e`.
  It records status `failure`, elapsed `36373 ms`, source snapshot
  `4d64ba954d9d64ae3a7019da90f672d2b0af8c358e75086467ae413b70bd7507`,
  cleanup `removed`, and cleanup error `none`. The exact owned run workspace is
  absent after cleanup.

### Frozen state, review admission and remaining boundary

- Branch remained `codex/resdb-development`; HEAD remained
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging remained empty. The
  complete validation source set remained `286` exact paths with SHA-256
  `4d64ba954d9d64ae3a7019da90f672d2b0af8c358e75086467ae413b70bd7507`
  before and after the chain, matching canonical evidence.
- All nine validation lock hashes matched their pre-run values. All eight
  protected `.codex/config.toml` / `FixtureProject/**` entries retained their
  status and content identities; their canonical comparison SHA-256 remained
  `d295a4089406737b8b3cc7dcdd0290241fa20ec6365bb5489c993d2f2fb467de`.
  The 89 pre-existing evidence files remained byte-identical with canonical
  comparison SHA-256
  `22bde824a27f34db8883802d54cdb231085be29012e486c5118c7fa9c776a850`;
  this attempt added only its canonical result evidence.
- Stable source, owned cleanup and protected-state checks passed, but the
  task-scoped focused failure is a functional hard gate. Review admission is
  therefore `DENIED`; the remaining exact boundary is validated v2 generation
  selection for the first freshness/status query after a published baseline.
  A new attribution or repair requires a separate User/Planner decision.

Unity/EditMode, Unity MCP, Runtime publication or live Service execution,
deployment, Dataset capture, real Index/Full Rebuild, private or representative
resources, performance, full regression, device/release acceptance, external
process control and Git add/stage/commit/push remain `NOT RUN`.

`next_handoff`: owner=`User/Planner`; action=decide whether to authorize a new
bounded attribution or repair for v2 query generation selection after the
published freshness baseline; gate=`Attempt 7 exhausted at 14/15; no Verifier
admission`; dispatch_status=`returned_to_user_planner`.

## Planner Attempt 7 Disposition - 2026-10-02

Coder has completed and stopped writing. Receive the source-bound result as
functional `FAIL` / evidence `PARTIAL`. The single authorized implementation
delta preserves synthetic-root behavior and uses production Assets-root
validation for the supplied generated-project source; no production guard,
fixture input or assertion was changed. Attempt 6's root-kind admission
failure is absent, and three of its four formerly blocked production groups
now pass. This is progress, not full TASK-065 acceptance.

The one chain is consumed: locked restore and Release/win-x64 build passed
with `0 warnings / 0 errors`; TASK-065 `6/7`, TASK-066 `6/6` and adjacent v1
`2/2` give `14/15`. The stable snapshot and canonical evidence agree. Coder
reports elapsed `36373 ms`, owned cleanup `removed` / error `none`, unchanged
nine locks, eight protected entries and 89 earlier evidence files. Planner
did not repeat restore/build/focused verification or dispatch Verifier.

The remaining failure is the first freshness/status query after baseline
publication and active-generation readback: Query Manager has no validated
generation to select. Current evidence does not distinguish a generated
fixture initialization omission from a production reader/identity mismatch.
Do not skip the assertion, weaken `require_fresh`, relax generation validation
or automatically modify production to make the suite pass. Recommend bounded
source-only attribution of that exact publication-to-query selection boundary
before choosing a repair; preserve the earlier design and attempt history.

No Attempt 8, new test chain, comprehensive review, Unity/MCP/Runtime action,
real resource run, Git stage/commit/push or further cleanup is authorized by
this disposition. TASK-066 remains source-only `DONE` / `PASS`; live v2
activation and representative acceptance remain separate, unrun gates.

`next_handoff`: owner=`User`; action=decide whether to authorize bounded
publication-to-query generation-selection attribution within TASK-065;
gate=`Attempt 7 exhausted; cause not yet attributed; no Verifier admission`;
dispatch_status=`awaiting_query_generation_attribution_decision`.

## Planner Bounded Query Attribution - 2026-10-02

The User separately authorized read-only attribution after Attempt 7. The
published freshness baseline is read successfully, then its first request
uses the actual `PublishedExternalGenerationQueryBackend` through Query
Manager. The query backend reconstructs `GenerationControlDocument` without
the v2 conflict count/path/truncation fields, leaving them null; a valid v2
active control requires those members. Its record comparison therefore cannot
accept the valid v2 control. The session selector converts the expected read
exception to the reported unavailable-generation result.

The same boundary also uses record equality for revision reuse and post-open
observation. `ConflictedMetaPaths` is an `IReadOnlyList<string>` populated by
each JSON parse, so independently allocated equal path lists are compared by
reference. Merely filling the three fields would leave this related defect.
The publisher already uses scalar-plus-path-content comparison in its own
pointer/manifest checks, but Query Manager does not share that rule. Earlier
direct `ExternalGenerationQuerySession.Open` fixtures bypass this backend,
explaining their narrower PASS without proving manager-mediated v2 queries.

This is a production reader adaptation omission under the existing contract,
not a synthetic-root defect or a reason to weaken validation. Attribution
used only the failing fixture, manager/backend, session and publisher/control
definitions. No file edit, build, test, operational or resource read was used
to establish the source contradiction; it is not a newly run PASS.

## User/Planner Authorization: Attempt 8 Query Identity Closure - 2026-10-02

The User accepted the aligned coherent repair. One Coder attempt plus its
subsequent independent read-only Verifier, conditional on passing review
admission, is authorized under the existing deep subagent profiles. Preserve
Attempt 1-7 Results and TASK-066 acceptance unchanged.

### Frozen implementation boundary

- Allowed implementation files: `ExternalProjectQueryManager.cs`,
  `ImmutableGenerationPublisher.cs` (generation-control definition/comparison
  owner only), and `FullRebuildMetaCoverageContractTests.cs`.
- Reconstruct the query control with all version-appropriate coverage members
  from the validated publication. V2 count, bounded path list and truncation
  evidence cannot be dropped; legacy controls retain absent/null v2 members
  and their exact prior schema meanings.
- Share one content-comparison rule at backend open validation, cached revision
  reuse and post-open revision reobservation. Compare every scalar binding and
  ordered path contents, not list object references. Prefer reusing the
  existing publisher-owned rule rather than another inconsistent comparator.
  Changing the helper owner/accessibility for this reuse is allowed; changing
  publication protocol, validation, schema or on-disk data is not.
- Equal valid controls independently parsed into different list instances
  must match. A real binding/content difference must not validate as the same
  revision or reuse the stale session. A legitimate newly published successor
  remains readable through normal revalidation/reopening, not an unavailable
  error. Preserve cancellation and existing manager budgets.
- Add precise same-content/different-object and real-field-difference
  assertions in the existing generated TASK-065 groups. Exercise the actual
  manager/backend, not only direct Session opening. Keep all original seven
  groups, freshness/update-state assertions, v1 regressions and original
  failure assertions intact. No schema, route, queue or coverage relaxation.
- Coder appends one immutable Result to this card. Do not change other source,
  callers, wrapper/selector, protected state or prior Results. An unexpected
  required file or contradictory invariant returns to User/Planner.

### One bounded validation and review chain

- Freeze the complete task source snapshot and invoke exactly once:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-meta-coverage -RunId <task065-v2-attempt8-owned-id> -HardTimeoutSeconds 600`.
- One pinned locked restore and one serial Release/win-x64 `--no-restore`
  build are owned by that wrapper; selector follows only a successful build.
  Retain TASK-065 `7/7`, TASK-066 queue `6/6` and adjacent v1 `2/2` in the
  same invocation. Report new targeted subcase coverage explicitly. Do not
  launch a second chain, a different selector or full regression.
- The first restore/build/focused, timeout, source-drift, ownership, evidence
  or cleanup failure stops the attempt. Preserve initiating errors. No retry
  or automatic Attempt 9 is authorized. Preserve nine locks, protected local
  state, unrelated dirty sources and all previous evidence; dispose only the
  exact owned generated run under established ownership rules.
- Result identifies exact attempt changes, versioned control mapping,
  comparison sites, added assertions, source digest, command/exits/counts,
  evidence, owned cleanup, protected comparisons and NOT RUN. Coder stops
  writing before handoff. Successful source-bound evidence, stable source and
  known cleanup admit the independent Verifier automatically.
- Verifier checks this identity closure, the unchanged TASK-065 acceptance
  and immediate regression against the frozen handoff; do not repeat adequate
  build/test evidence, expand to a comprehensive audit, edit any file or
  dispatch another repair. Return one read-only report for Planner to persist.

Unity/EditMode, Unity MCP, Runtime/live Service/deployment, Dataset capture,
real Index/Full Rebuild, private/representative resources, performance,
external process control, full regression and Git stage/commit/push remain
NOT AUTHORIZED. A source-only PASS does not activate v2.

`next_handoff`: owner=`Coder`; action=execute Attempt 8 and return one stable
Result; gate=`one bounded chain; automatic frozen Verifier only after admission`;
dispatch_status=`attempt8_query_identity_coder_authorized`.

## Coder Result: Attempt 8 Query Identity Closure (2026-10-02)

### Verdict and exact attempt delta

- Functional verdict: `PASS`; evidence status: `COMPLETE` for the authorized
  source-only gate. Review admission is `ALLOWED`. The stable source, focused
  evidence, owned cleanup and protected-state checks all passed; Coder stopped
  implementation writing before this immutable Result handoff.
- Attempt 8 changed only the three authorized implementation files. In
  `ImmutableGenerationPublisher.cs`, generation-control content identity is now
  one owner-defined rule that explicitly compares every scalar member, nullable
  v2 evidence and ordered path contents; all existing publisher comparisons use
  that same rule. In `ExternalProjectQueryManager.cs`, backend reconstruction
  projects the published v2 conflict count, paths and truncation evidence while
  keeping those members null for both legacy control families. Backend-open
  binding, cached revision reuse and post-open reobservation all use the shared
  content rule rather than record/list-reference equality. No publication,
  schema, validation, route, queue, cancellation or budget behavior changed.
- `FullRebuildMetaCoverageContractTests.cs` retained all seven groups and every
  prior assertion. Its existing conflict group now proves two independently
  parsed valid controls have different list instances but equal content,
  rejects a valid scalar difference and a valid ordered-path-content difference,
  requires the real published backend to reject the latter, and opens the valid
  control through that backend. Its existing freshness group proves the real
  Manager/backend opens the baseline once, reuses it across reparsed equal
  controls, then opens exactly one new readable session for the legitimate
  published successor.
- The accepted Attempt 7 root-binding repair was not edited. Its file SHA-256
  remains `22b6ffb9f17df55be22462b78beb7102ad8e9eb7b0b17bdc96deefe21066d469`.

### Versioned generation-control mapping

| Coverage family | Active / manifest control | Conflict members during query reconstruction |
| --- | --- | --- |
| legacy | `unity-resdb-external-active-v1` / `unity-resdb-external-generation-v1` | absent / `null` |
| Full Rebuild coverage v1 | `unity-resdb-external-active-v2` / `unity-resdb-external-generation-v2` | absent / `null` |
| Full Rebuild meta coverage v2 | `unity-resdb-external-active-v3` / `unity-resdb-external-generation-v3` | required published count, ordered bounded paths and truncation flag |

The single comparison rule is used for publisher generation reuse and
pointer/manifest validation, query backend published-versus-observed binding,
Manager cached revision reuse, and Manager post-open reobservation. Equal
separately allocated path arrays therefore match; scalar, nullable-evidence or
ordered-path differences do not.

### One bounded validation and immutable evidence

- The sole wrapper invocation was:
  `pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-full-rebuild-meta-coverage -RunId task065-v2-attempt8-20261002T033000611Z -HardTimeoutSeconds 600`.
  Locked restore, serial Release/win-x64 `--no-restore` build, focused selector
  and wrapper all exited `0`. Build output was `0 warnings / 0 errors`.
- Exact counts were TASK-065 production meta coverage `7/7`, accepted TASK-066
  import queue `6/6`, and adjacent Full Rebuild v1 `2/2`, for `15/15` in the
  same invocation. The same-content/different-instance, scalar/path-difference,
  backend rejection, cached reuse and legitimate-successor reopen checks above
  are subcases within the original TASK-065 groups, not extra group counts.
- The complete validation source set contains `286` exact paths and has SHA-256
  `2309c04e941b476c1fdd547cabc34ebf62248940359c594cb589539173aa4a44`
  before the chain, in canonical evidence and after the chain.
- Canonical evidence:
  `.codex-artifacts/unityresdb-validation/evidence/project-service/task065-v2-attempt8-20261002T033000611Z/result.json`,
  SHA-256
  `5ae680ccd1bb3360812dff4ea76031d98935da61d2ab8812fca184381f25a3a9`.
  It records `success`, elapsed `39101 ms`, original error `none`, cleanup
  `removed`, cleanup error `none`; the exact owned run workspace is absent.

### Frozen locks, protected state and source identity

- Branch remained `codex/resdb-development`; HEAD remained
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`; staging remained empty and
  `git diff --check` reported no error.
- All nine lock files matched before and after. Their canonical aggregate
  SHA-256 is
  `0ea382e5e41358f8498ff1739d1c36fed70257a36a4c1369d3d63e5bcc2355c8`:
  - Project Service locks:
    `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`,
    `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11`.
  - Aggregator provider/ordinary/validation locks:
    `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`,
    `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`,
    `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317`.
  - YAML harness/POC locks:
    `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`,
    `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`.
  - Stable Reader harness/POC locks:
    `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`,
    `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`.
- All eight protected `.codex/config.toml` / `FixtureProject/**` status and
  content identities matched before and after; the Attempt 8 canonical content
  digest remained
  `5443306e027e83124c02e3807dea23944ee1e39d7d3d8f1d4d2abc32e5ab30c1`.
  All `90` earlier evidence files remained byte-identical with comparison
  SHA-256
  `8d4f5af972c7c1a05ec6b77b679a5a29c9dc092b9ed6da824e447a66e41991b5`;
  this attempt added only its canonical result, giving `91` evidence files.
- Final implementation SHA-256 values are
  `37fc74f655f75b18cbb47a667a4306348b558c88cbc52b60ba147d7823416a17`
  (`ImmutableGenerationPublisher.cs`),
  `3be6d2f5929a30f06d7a29f36f52e79c3e8c728434fa87e3c6406ca2ab4bf08f`
  (`ExternalProjectQueryManager.cs`) and
  `38f32a80f5f9d3679d8fecfa26a4eea24127c7db139db2000ab8cfd4c55ac6b1`
  (`FullRebuildMetaCoverageContractTests.cs`).

### NOT RUN, remaining risk and handoff

Unity/EditMode, Unity MCP, Runtime/live Service/deployment, Dataset capture,
real Index/Full Rebuild, private or representative resources, performance,
full regression, device/release acceptance, external process control and Git
add/stage/commit/push remain `NOT RUN`. This generated source-level PASS does
not activate v2 or establish representative performance. No task-scoped source
failure remains in the one authorized chain; independent frozen review is still
required before Planner acceptance.

`next_handoff`: owner=`Verifier`; action=perform the one authorized read-only
review of this frozen identity closure and its immediate TASK-065 regression;
gate=`review admission allowed by stable 15/15 source-bound evidence and known
cleanup`; dispatch_status=`attempt8_verifier_admitted`.

Completed: Attempt 8 query identity closure and its one bounded validation.
Next actor: Verifier.
Next action: Review the frozen Result/evidence without edits or test reruns.

## Planner Attempt 8 Frozen Handoff - 2026-10-02

Coder completed and stopped writing. Admit the declared independent read-only
Verifier under the existing User authorization: source-bound build and focused
counts `7/7 + 6/6 + 2/2`, frozen 286-path digest
`2309c04e941b476c1fdd547cabc34ebf62248940359c594cb589539173aa4a44`,
canonical evidence `success` / original error `none` / cleanup `removed`, and
no reported source/lock/protected drift. Planner checked the handoff receipt
identity and digest; it did not repeat build/test execution or code review.
This admission is not a Verifier PASS or Runtime activation. Verifier remains
strictly read-only and returns its report for Planner persistence.

`next_handoff`: owner=`Verifier`; action=perform the authorized frozen review;
gate=`stable passing source-only handoff; no operational or test rerun budget`;
dispatch_status=`attempt8_frozen_verifier_authorized`.

## Verifier Frozen Review: Attempt 8 Query Identity Closure - 2026-10-02

Role: `resdb.verifier.deep`; independent read-only review returned to Planner
after Coder stopped. Verifier modified no source, card, evidence or Git state.

Functional verdict: `PASS`.
Evidence status: `COMPLETE` for the frozen source-only gate.

- Original finding is closed. `GenerationControlDocument.HasSameContent`
  compares every scalar, nullable v2 evidence field and ordered path contents;
  strict parsing/schema/integrity validation remains intact.
- The shared rule is used by publisher validation, backend-open binding,
  Manager cached-session reuse and post-open reobservation. V2 fields are
  projected; both legacy control families retain null fields.
- Immediate regression passes: separately parsed equal controls reuse the
  session; scalar/path changes are rejected; a legitimate successor opens
  exactly one new readable session. Real Manager/backend and production
  publisher paths are exercised.
- Existing seven TASK-065 groups retain freshness, pending/unavailable,
  `require_fresh`, cancellation, cleanup and publication-failure assertions.
  Accepted source-bound evidence is `7/7 + 6/6 + 2/2 = 15/15`.
- V1 semantics remain unchanged: legacy conflict members stay null, while the
  new equality rule is equivalent to prior scalar record equality for those
  controls. No frozen-scope findings: no BLOCKER, failure or actionable follow-up.

### Read-only identity and evidence boundary

- Confirmed branch `codex/resdb-development`, HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`, staging empty.
- All three Attempt 8 implementation hashes and the unchanged Attempt 7
  fixture hash match the frozen handoff.
- Canonical evidence SHA-256 matches
  `5ae680ccd1bb3360812dff4ea76031d98935da61d2ab8812fca184381f25a3a9`.
  Receipt source digest is
  `2309c04e941b476c1fdd547cabc34ebf62248940359c594cb589539173aa4a44`;
  status `success`, elapsed `39101 ms`, `15/15`, original error `none`,
  cleanup `removed` / error `none`.
- The full 286-path digest and lock/protected/prior-evidence invariance were
  accepted from the admitted Coder/Planner handoff, not independently
  recomputed, under the no-repeat boundary. The compact receipt supplies
  summary counts, not per-subcase command transcripts; the immutable Coder
  Result records those subcase details. No historical unique invocation claim
  is independently established beyond that bounded evidence.

Unity/EditMode, Unity MCP, live Runtime/Service activation, deployment,
Dataset/Index/real Full Rebuild, private/representative resources, performance,
full regression, device and release acceptance remain NOT RUN. This PASS does
not activate v2.

`next_handoff`: owner=`Planner`; action=persist this PASS and close the source-only
gate; gate=`operational activation remains separately authorized`;
dispatch_status=`frozen_review_complete`.

## Planner Source-Only Closeout - 2026-10-02

Receive the independent frozen review as `PASS` / evidence `COMPLETE` and close
TASK-065 as `DONE` for its declared source/generated-focused layer. The query
identity finding is closed, all original seven groups and declared adjacent
checks pass, known cleanup converged, and no actionable frozen finding remains.
Stop this review; do not dispatch another Coder or extend the audit.

Prior failed Results and errors remain immutable. Runtime is not changed by
this closeout; current v1 generation semantics remain compatible and v2 live
activation, actual Unity callbacks, Editor operation, representative correctness
and the `<=600s` Full Rebuild target remain unaccepted. The next alignment is
a separately authorized FixtureProject v2 deployment/operational gate, not an
automatic ZT run. No commit/push or operational action was performed.

`next_handoff`: owner=`User/Planner`; action=align the next bounded FixtureProject
v2 Runtime/operational gate; gate=`new task and explicit operational authorization`;
dispatch_status=`source_only_closed`.

Completed: TASK-065 source-only closeout and immutable Verifier persistence.
Next actor: User/Planner.
Next action: Align the separate v2 Runtime and FixtureProject acceptance task.
