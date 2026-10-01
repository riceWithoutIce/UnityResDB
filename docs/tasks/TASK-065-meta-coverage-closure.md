# TASK-065: Full Rebuild v2 meta-coverage closure

## Status

PARTIAL

- Parent task: `TASK-058-full-rebuild-v1-closure`
- Predecessor: `TASK-064-representative-v1-rebuild-gate` (`DONE` as one
  bounded attempt; representative functional verdict `FAIL`)
- Design authority: `docs/contracts/fast-full-rebuild-v2.md`, Sections 1-6.
- Prerequisite: TASK-066 v2 callback/fence/single-inventory boundary must be
  accepted before final TASK-065 integration and frozen review.
- Active actor: `User/Planner`
- Active writer: `planner`
- Dispatch status: `awaiting_task066_boundary`; previous focused attempts
  remain `PARTIAL` and are not v2 acceptance evidence.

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

- [ ] The implementation documents the exact v2 wire identity/schema pairs
  and validates them across request, Worker, generation, pointer, queued
  maintenance and all read-only consumers; v1 remains readable unchanged.
- [ ] Missing `.meta` sources across ordinary YAML, identity-only, opaque and
  deferred-large-YAML classes have zero source-body reads and zero published
  resource/Facts/edges/diagnostics; valid descendants are still included.
- [ ] Proven conflict markers exclude only the affected resource with exact
  count and bounded path diagnostics. Ordinary malformed/ambiguous/unreadable
  or unstable `.meta` fails closed without publication.
- [ ] Generated baseline and post-publication create/delete/repair/new-conflict
  cases use the TASK-066 queue boundary. Incremental publication removes stale
  contributions and updates conflict diagnostics; a route failure preserves
  the prior active generation with a distinct terminal outcome.
- [ ] Publication, query-schema dispatch, Search/Get/Dependencies/References,
  negative lookup, Sidecar and Editor readers expose the exact v2
  incompleteness without false complete results; both omission reasons and
  old-generation compatibility are exercised. Pending/unavailable callbacks
  prevent a latest-known-import or `require_fresh` success claim.
- [ ] Cancellation, cleanup failure, publication recovery and automatic
  incremental successor fixtures prove no partial generation, no mixed
  policy, and no loss of the initiating failure reason.
- [ ] Terminal Project Control status distinguishes completed-with-conflicts,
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
- Action: first accept TASK-066's v2 callback/fence/Inventory boundary, then
  prepare a newly authorized v2 coverage integration attempt. Preserve the
  earlier invalid YAML fixture finding as historical evidence; fix it only in
  revised generated cases without weakening route assertions.
- Gate: `task066_boundary_and_new_attempt_authorization_required`.
- Dispatch status: `awaiting_task066_boundary`.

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
