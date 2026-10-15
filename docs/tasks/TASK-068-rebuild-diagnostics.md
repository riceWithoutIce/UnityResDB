# TASK-068: Full Rebuild v2 diagnostic evidence closure

## Status

DONE

- Parent task: `TASK-067-fixture-v2-activation`
- Related contracts: `docs/contracts/fast-full-rebuild-v2.md`,
  `docs/contracts/index-job-phase-timing-v1.md`, and
  `docs/contracts/project-query-manager-v1.md`.
- Active actor: `User/Planner`
- Active writer: `none`
- Dispatch status: `source_generated_closed`
- User approved source/generated execution after task creation. One Coder is
  authorized as sole writer, with the declared bounded attempts and subsequent
  stable-snapshot independent Verifier. Live probes, Runtime deployment and
  another real rebuild remain excluded.

## Execution Profiles

- Execution mode: `subagent`
- Coder: `resdb.coder.standard`
- Verifier: `resdb.verifier.standard`
- Selection reason: two existing diagnostic projections and a bounded evidence
  handoff, without redesigning indexing, publication, ownership or queries.
  Use the exact registry settings from `session-profile-routing-v1.md`.
- The current execution authorization covers one sole-writer Coder and
  the subsequent independent read-only Verifier after stable review admission.
  Planner waits for completion and persists the returned report, without a
  second review. Operational gates remain separate.

## Objective

Make the current Full Rebuild v2 production path diagnosable before the next
representative run. Close Worker phase-receipt availability and explain the
project/query counters, then leave a small, attributable operational evidence
plan. Keep attribution, any necessary in-scope repair, focused verification
and independent review in one coherent task.

This is source/generated diagnostic acceptance, not another real Full Rebuild,
Runtime activation, Unity callback acceptance or ZT performance proof.

## Frozen Context

- TASK-067's sole manual Fixture baseline returned functional `PASS` for its
  command/publication/storage/bounded query path, evidence `PARTIAL`.
  Canonical command `full_rebuild_v2`, one successful Worker/max concurrency
  `1/1`, v3 publication chain, v2 coverage, SQLite version `7` with integrity
  and quick check `ok`, query schema `3` and `caught_up` were observed.
- Service job timing was `1.2979414s`; Worker result elapsed `868ms`, reported
  Worker peak `59,486,208 bytes`. These are not additive, not Service uptime,
  and not a UI click-to-ready or large-project measurement.
- Named gaps: `worker_timing_status=invalid` /
  `worker_timing_missing`; project status `edge_count=21` versus query status
  `edge_count=11`, `evidence_count=21`; post-run Console was not attributable
  because the new client had no explicit target selection. Counter disagreement
  is an unresolved semantic observation, not evidence of index corruption.
- The previous review's report preparation exceeded its total budget. Preserve
  that `PARTIAL`; neither a source repair nor a later Console read rewrites it.
- Creation-time checkout observation: branch `codex/resdb-development`, HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`. Existing source/local dirty state
  includes earlier tasks and is the starting baseline, not disposable work.
  Refresh only the minimum state needed at authorized execution.

## Scope

### S1: Worker timing lifetime and identity

- Trace the current v2 Worker entry, timer partition, terminal result write,
  receipt construction/publication, owned staging cleanup, and Service read.
  Distinguish receipt not produced, rejected construction, wrong location,
  cleanup removal, and decode/identity failure; do not assume a root cause.
- If attribution confirms an omission under the existing contracts, reconcile
  producer, receipt validator, canonical request/handoff binding and observer
  together. Support the actual current v3 handoff/result pair without an
  isolated allowlist patch, a parallel timer or weaker digest checks.
- Keep the existing six Worker/five Service phase names, monotonic clocks,
  checked sums, immutable canonical receipts and diagnostic classifications.
  Receipt failures must not replace an already accepted production outcome.

### S2: Counter meaning and source

- Trace each reported counter to its production source/query expression and
  document its unit: distinct resource relation, evidence row, or another
  already-defined count. Compare the same generation and coverage.
- Use generated duplicate-evidence/distinct-edge data to prove the definitions.
  Do not require different units to be numerically equal or label disagreement
  as corruption. If a field contradicts its existing meaning, correct only its
  diagnostic projection and direct consumers. A new meaning/schema requires
  User/Planner review, not an automatic rename or compatibility break.

### S3: Attributable, bounded evidence handoff

- Document the minimum later operational readout and its probe/stop order.
  A future Unity authorization must explicitly include one exact Fixture
  selection for each participating client before attributable reads; parent
  routing is not another client's proof. No selection or live probe runs here.
- Separate source/generated PASS, live Runtime selection, actual job timing,
  operational warnings and unrun gates. Missing Console attribution remains a
  named gap, not a universal Unity MCP-version or version-control gate.
- Reuse the existing task, receipt, validation-root and reporting mechanisms.
  No new controller, session registry, batch framework or diagnostic daemon.

Allowed production edits under
`Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`:

- `IndexJobPhaseTiming.cs` and `FastFullRebuildProduction.cs`: timing only.
- `ExternalControlAdapter.cs` and `ExternalControlProtocol.cs`: timing/status
  projection only, not command, ack, recovery or publication decisions.
- `FastFullRebuildCoordinator.cs` and `SourceEpochWorkerGate.cs`: directly
  necessary counter/timing projection only; no route, queue or proof redesign.
- `ExternalGenerationQuerySession.cs` and `ExternalProjectQueryManager.cs`:
  counter/status projection only; no graph traversal, index or query-plan change.
- `IndexWorkerRuntime.cs`: only directly shared diagnostic glue needed to keep
  the legacy timing path compatible; no ordinary-reader or parser changes.

Allowed generated-test/plumbing edits:

- New `FullRebuildDiagnosticsContractTests.cs` in the same source directory.
- Existing `IndexJobPhaseTimingContractTests.cs`; retain its nine fixtures.
- `FullRebuildV2ActivationContractTests.cs` only for minimal reusable generated
  harness access; do not change its acceptance/assertions or run its full suite.
- `Program.cs`, `UnityResDB.ProjectService.Poc.csproj`,
  `scripts/Run-Contract-Tests.ps1` and `scripts/ProjectService.Common.ps1` only
  for minimal selector/compile-link/source-snapshot plumbing.
- This card; narrow existing-contract clarifications in
  `index-job-phase-timing-v1.md`, `project-query-manager-v1.md` and
  `production-project-runtime-v1.md`. Planner owns TASK-067/roadmap handoffs.

Direct dependencies may be read, not automatically edited. No Aggregator
storage/schema mutation or outside implementation path is authorized.

## Constraints

- Authorized source execution is Coder-only writing,
  followed by a stable-snapshot read-only Verifier; no concurrent writer or
  review of changing sources. Verifier returns findings once to User/Planner.
- Preserve all earlier accepted sources/results and unrelated dirty state.
  Attribute only TASK-068's changes; do not reset, clean, stage or batch-fix
  prior work. Protect local configuration, package/lock/settings/Unity files,
  installed releases and existing operational/validation evidence.
- Attribution may consult the already-bound manual baseline's small canonical
  request/handoff/result/timing/status/manifest evidence. Resolve its existing
  local binding; never substitute the latest internal successor. Ambiguity or
  an additional data requirement returns to Planner. Check file size first;
  no raw-log mining or resource-tree enumeration. Existing SQLite, if needed
  solely for bounded counters, is ReadOnly/Pooling=false; no integrity rerun.
- Generated fixtures use only the existing owned validation root and bounded
  synthetic data. No persistent Unity project, real Assets/source/.meta body,
  private Dataset or representative resource read. Reuse ownership/no-reparse
  and cleanup guards; no C-drive spill, ad hoc temporary tree or broad cleanup.
- Preserve command/policy/version meaning, identities/hashes, prior-generation
  continuity, single-Worker ownership and fail-closed correctness. Diagnostic
  absence/corruption never changes publish/failure/cancel/ack/recovery behavior.
- A design contradiction or necessary outside-scope edit returns to User before
  repair. Apply the workflow's repeated-repair design review rule, not more
  special cases. Findings from Verifier need a new User repair decision.
- No Unity/MCP connection/selection/reconnect/config operation, real-project
  Service/Worker/bridge process action, Runtime deployment, real index command,
  callback mutation, full regression, benchmark, commit/push/Git Project write,
  or AIServer Memory/Wiki query is included. The existing validation wrapper's
  build and owned generated Worker fixtures are the only permitted execution
  processes; this does not authorize any installed Runtime operation.

## Non-goals

- Re-running TASK-067's baseline or re-auditing its completed source/publication.
- Changing the Full Rebuild definition, reintroducing a parallel Fast route,
  parsing deferred large YAML, or expanding import/watcher responsibilities.
- Real callback create/import/move/delete/cleanup, ZT execution, release gates,
  retroactive zero-Console claims, or a complete graph-accuracy campaign.
- Updating global workflow/model routing or installing/configuring MCP/SQLite.

## Acceptance Criteria

- [x] A concise source/evidence-bound attribution identifies the first missing
      timing boundary; any repair is coherent with the existing v2 contract.
- [x] The generated current-production v2 route writes the real Worker phase
      receipt outside owned candidate staging; the existing Service observer
      accepts it against actual canonical handoff/result bytes after cleanup.
- [x] Phase order/frequency/checked tick partition is exact; schema/job/launch/
      request/result hash mismatches remain invalid without changing outcomes.
- [x] Timing write/decode faults do not mask published/failed/cancelled outcomes,
      fabricate a receipt, remove prior generation, or acknowledge incorrectly.
- [x] Counter units and production expressions are documented; generated
      duplicate-evidence/distinct-edge data proves their projections. Existing
      field meaning is preserved or a design decision is returned, not guessed.
- [x] The operational handoff names client-local routing authorization and a
      minimal bounded readout, without executing live operations in this task.
- [x] Sole focused chain and named adjacent fixtures pass, with stable source/
      lock evidence and owned cleanup; independent review accepts this scope.
- [x] Final report distinguishes source/generated acceptance from unrun live
      Runtime, callback, representative/performance and activation gates.

## Gate Classification

- Functional hard gates: accepted diagnostic identity weakened, inaccurate
  counter projection, changed terminal/publication semantics, scoped fixture
  failure, data drift or unauthorized mutation.
- External prerequisites: source execution authorization, role availability,
  stable sole-writer ownership and safe existing evidence binding. Live Unity
  is not a prerequisite for this source/generated task.
- Evidence/operational warnings: preserved TASK-067 `PARTIAL`, historical Console
  gap, missing live activation/performance/full regression, recommended tool
  versions, optional version-control availability and total review budget stop.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`.

## Verification

- Add the new `focused-rebuild-diagnostics` selector; it does not exist at
  creation. It executes exactly six primary fixtures/groups:
  `v2_production_worker_timing_roundtrip`,
  `timing_identity_uses_canonical_handoff_and_result`,
  `timing_faults_preserve_terminal_outcomes`,
  `timing_survives_owned_staging_cleanup`,
  `status_counters_use_documented_units`,
  `legacy_diagnostics_remain_compatible`.
- Primary producer/observer assertions reuse the actual production path,
  canonical codecs and generated owned data; a hand-authored timing object
  alone is not proof that the Worker emits a receipt.
- Sole adjacent suite: `IndexJobPhaseTimingContractTests.RunFocused`, its
  existing nine fixtures, included by the same selector with separate counts.
  Do not run TASK-067's six-plus-four/full activation or another wrapper.
- Exact command, working directory
  `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/`:

```powershell
./Run-Contract-Tests.ps1 -Selector focused-rebuild-diagnostics -RunId <owned-task068-attempt> -HardTimeoutSeconds 600
```

- Reuse the wrapper's pinned locked restore, serial Release/win-x64 Harness
  `--no-restore` build and source-bound focused dispatch. Expected `6 + 9`
  passing fixtures/groups; preserve source/lock digests and bounded evidence.
- Coder has at most two sequential validation attempts after execution approval.
  First failure stops that attempt and preserves its original result. A second
  is allowed only for a routine in-scope compile/fixture/confirmed same-contract
  diagnostic correction; no scope change, automatic Verifier-finding repair,
  third attempt, parallel build or hidden retry. Each attempt is `<=600s`.
- Source implementation is not a performance measurement. Verification budgets
  include validation preparation and evidence/report work; close new checks
  early enough to report within the line. Notify User on unexpected overrun,
  preserve `PARTIAL`, and do not launch another check.
- Verifier gets one stable-snapshot review, target `<=300s`, hard total `600s`
  including preparation/report. Review only S1/S2/S3 and immediate regressions,
  no runtime probes or broad audit/test rerun. Reserve report time; return one
  consolidated finding set and stop. Planner waits without duplicate review.

## Result

Coder appends changed files, attribution/counter definitions, any repair,
source snapshot, exact commands/exits, separate primary/adjacent counts,
original errors, evidence/cleanup, elapsed budget and dual-axis disposition.
A stable complete pass admits the declared Verifier automatically after the
later execution authorization. A partial/failed result outside the bounded
allowance returns to User/Planner; it does not start another attempt.

Verifier is read-only and returns one consolidated report for Planner to append.
Preserve TASK-067 history; do not upgrade its old `PARTIAL`. Each handoff names
Completed, Next actor/action/gate and dispatch status. Durable reports use
logical bindings, not usernames, machine paths, PID/client/instance/session or
raw command/job/generation/run IDs. Local bounded evidence keeps runtime keys.

### Future operational handoff (not executed)

The next operational authorization must name every participating client and
require each one to independently select the exact `unity_fixture` binding for
`FixtureProject`; parent routing or another client's selection is not evidence
for that client. After those client-local selections, read in this stop order:

1. confirm each client's selected project identity and stop on any mismatch;
2. read one bounded Project Control status and the matching query status for
   the same active generation, comparing only like-for-like `edge_count` units;
3. read the already-bound canonical handoff/result, Worker timing, Service
   timing, and lifecycle hashes for that job without choosing a successor;
4. read Console evidence only from the explicitly selected Unity client, then
   stop without rebuild, callback, deployment, recovery, or cleanup mutation.

This source/generated task does not perform any selection or live read. Missing
client-local selection or generation/hash disagreement stops the later attempt
and preserves TASK-067's existing `PARTIAL` evidence.

## Next

- Actor: `User/Planner`
- Action: return to TASK-067 and align the remaining real Fixture import-update
  acceptance, including whether the new diagnostic source needs a separately
  authorized Runtime publication before its live evidence can be observed.
- Gate: this source/generated task is closed. No deployment, live probe, real
  rebuild, callback mutation, new validation attempt or commit follows
  automatically. Representative ZT Full Rebuild remains a later separate gate.
- Dispatch status: `source_generated_closed`.

## Planner Creation - 2026-10-03

- Created one coherent diagnostics card after User alignment; linked the open
  parent task and roadmap. Checked this task number against current paths and
  scoped available history; no earlier TASK-068 was found.
- Read only directly related repository sources/contracts to define scope and
  an exact focused selector. No root cause, code repair or live proof is claimed
  from this planning read; two implementation filename lookup misses remained
  planning diagnostics, not product errors.
- No Coder/Verifier dispatch, implementation, validation, live/runtime/index,
  real resource, cleanup, commit/push or external Git Project operation ran.
- Completed: task card created and roadmap/parent handoff synchronized.
- Next actor: `User/Planner`.
- Next action: decide source/generated execution authorization; no implicit run.

## Planner Source Execution Authorization - 2026-10-03

- User approved continuation after the card was created. Release its declared
  source/generated Coder-to-Verifier chain, keeping all operational exclusions.
  One runtime-tree resolution confirmed no executing child writer; no duplicate
  writer or background review is started.
- Route one `resdb.coder.standard` subagent using the exact registry. Preserve
  earlier dirty/local state and TASK-067 evidence. Its maximum two validation
  attempts and first-failure-stop rules are those frozen above, not a new
  allowance for Verifier findings or a design/schema change.
- Planner does not inspect changing source or append work while Coder executes.
  Wait for completion; stable source/evidence and a complete focused pass admit
  a separate read-only `resdb.verifier.standard` without another confirmation.
- No live Unity/MCP, installed Runtime process, deployment, real resource,
  callback, second rebuild, commit/push or external Git Project operation.
- Completed: one source/generated execution authorization recorded and Coder
  dispatched; writer `coder` until its stable Result releases ownership.
- Next actor: `resdb.coder.standard`.
- Next action: implement S1/S2/S3 and run only the bounded focused chain; return
  stable evidence or a scoped block, without dispatching another role.

## Coder Result - 2026-10-03

### Stable snapshot and attribution

- Stable repository binding: branch `codex/resdb-development`, HEAD
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11` plus the changed-file hashes
  below. Final validation source snapshot:
  `3b322c121e20871828098e8e8dd9e5bc23d3678976a1912c7c5f0072bd2dc1c0`.
- Full Rebuild v2 emits `resdb-source-epoch-worker-handoff-v3` and
  `resdb-fast-full-rebuild-worker-result-v3`, but timing receipt validation and
  the canonical Service observer recognized only the legacy v1/v2 pairs. A v3
  Worker timing receipt therefore could not validate, and Service observation
  would have decoded a v3 handoff through the ordinary-request branch.
- Fast Worker result publication and owned staging cleanup preceded timing
  publication, but timing publication was not inside the established
  best-effort diagnostic fault boundary. A timing write fault could therefore
  escape after the terminal result was already durable.
- Fast Worker `fact_count` is the accepted input Fact/evidence unit. Project
  Control had reused it as `edge_count`, while query `edge_count` is the count
  of distinct rows in `reference_edges`. This was a unit mismatch rather than
  a generation or database-integrity failure.

### Implemented source/generated correction

- Added v3 handoff/result recognition to Worker timing validation and canonical
  Service observation, while retaining v1/v2 compatibility.
- Moved Fast Worker timing creation/publication behind a reusable best-effort
  helper after durable result write and owned staging cleanup. Timing faults
  remain diagnostic and cannot rewrite terminal state or active generation.
- Project v2 status now caches a generation-bound projection from a validated
  published database: `asset_count = count(*) from assets` and
  `edge_count = count(*) from reference_edges`. Query `evidence_count =
  count(*) from reference_evidence` remains a distinct unit, and Fast Worker
  `fact_count` remains the emitted input Fact/evidence metric. Projection read
  or validation failure is diagnostic only.
- Added generated duplicate-evidence/distinct-edge input, six frozen primary
  diagnostics fixtures, the `focused-rebuild-diagnostics` selector followed
  only by the existing nine phase-timing fixtures, contract clarification, and
  the non-executed future operational handoff above.

Changed implementation/contract files and their final SHA-256 bindings:

- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/IndexJobPhaseTiming.cs`
  = `71e9ccf39e741f004b04de4fe7439044680425841e668a10228cc76d6321c9db`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FastFullRebuildProduction.cs`
  = `ba74a6ae9ad4c63a1b88e09f5d23eada2fb21393be49cccdf43eb5621f36b340`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/ExternalControlAdapter.cs`
  = `3ed43643c40e7b2fb362be5e4e2430ae42813bd255d843ab6696a8ca5bbbd949`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildV2ActivationContractTests.cs`
  = `9752c1e007b64c97be777fec38540f99e5b245e0d0649335ee20df9248a50f98`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildDiagnosticsContractTests.cs`
  = `5b30fb80f76d8eede0ece4129da9655fe4243de1148b974bb672ec05dcf24709`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Program.cs`
  = `5bbbb6454075e004b51cbf6dedf77697b4a1abc4d88a9beff6d1e57081ccf84d`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`
  = `f66ffd221334b387e08238436d59e5c3a4e5d8e89e143baa1e299382d3821816`
- `docs/contracts/index-job-phase-timing-v1.md`
  = `77c7d4025f7be451e3c64cc18a2a625df1443800855b4d1de147e6dc40efacca`
- `docs/contracts/project-query-manager-v1.md`
  = `828bcd3d211be8d67518ed602267e9b9b1f324936ae7dcf60bacc4bc3ba7d7fa`
- `docs/contracts/production-project-runtime-v1.md`
  = `729d6421d222d210950b5b34ce6d5e81c3cc8609cbc12372756eb0d260d019db`

This append-only task report is also changed but is intentionally excluded
from its own self-referential file-hash list.

### Locked validation bindings

The wrapper verified these nine SHA-256 lock bindings before/after restore,
build and focused dispatch:

- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/packages.lock.json`
  = `c9a02435bab612833d027195fa8ab62130d1af783055acef803fb15b0d97f72b`
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/packages.validation.lock.json`
  = `5b9ab057bee02e482d5e8113dc541faf145228c6f605b5a7f66b8ff53cb35c11`
- `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/locks/UnityResDB.UnityYamlProvider.Poc.win-x64.packages.lock.json`
  = `4c435eb14478f5853c9a2bea0fabdfbdc13105a78ce2938ef911ab0c11442338`
- `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/packages.lock.json`
  = `b51840fae635d5c18d01ee3c50467e204ee8d12965452c564d1aa02c734bbaad`
- `Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc/src/UnityResDB.FactAggregator.Poc/packages.validation.lock.json`
  = `3a887488e22b4bb1ac839be79b07bb13aaf37e176c15d72c3c839e1ebaef5317`
- `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Harness/packages.lock.json`
  = `bb4d1e4519c35e3e97175daa957803808cec09f28f4eb88312d0d9cc62e71792`
- `Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/packages.lock.json`
  = `5dcf4766b9cd25cbf70e4f021b05c187439d37da9e21a0d3ea4e1a188e07c38b`
- `Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/src/UnityResDB.StableReader.Harness/packages.lock.json`
  = `9221d289956747ae867270636121fbfce10c422c6e0cec06200fe4d49a92e801`
- `Packages/com.rice.unity-resdb/Tools~/stable-reader-poc/src/UnityResDB.StableReader.Poc/packages.lock.json`
  = `80b6f89181a2498bb76c6b6bd27b32627befe71863ce1c79fed28efd02630f27`

### Bounded validation evidence

Attempt 1 ran exactly:

```powershell
./Run-Contract-Tests.ps1 -Selector focused-rebuild-diagnostics -RunId task068-attempt1 -HardTimeoutSeconds 600
```

- Exit `1`; build `0 warnings / 0 errors`; primary stopped at `3/4`; adjacent
  `0/9 NOT RUN`; elapsed `35,937 ms`; cleanup `removed`.
- Source snapshot:
  `69d93667caa1d91793c8afc2d44a5f9368e25831a2f329034dc48d7daa9c3f66`.
- Original error, preserved unchanged from bounded evidence:

```text
timing_survives_owned_staging_cleanup: System.InvalidOperationException: Owned candidate cleanup removed or owned the durable Worker timing receipt.    at Rice.UnityResDB.ProjectService.FullRebuildDiagnosticsContractTests.Require(Boolean condition, String message) in /_/Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildDiagnosticsContractTests.cs:line 394    at Rice.UnityResDB.ProjectService.FullRebuildDiagnosticsContractTests.DiagnosticsSuite.TimingSurvivesOwnedStagingCleanup() in /_/Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildDiagnosticsContractTests.cs:line 181    at Rice.UnityResDB.ProjectService.FullRebuildDiagnosticsContractTests.RunOne(String name, Action action) in /_/Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/FullRebuildDiagnosticsContractTests.cs:line 370
```

The failure was a fixture assertion error: it required the fast handoff under
`worker/fast-control` to share a directory with the durable timing receipt
under the established `worker/control`. The only repair retained candidate
cleanup and receipt-existence checks, bound the receipt to standard
`IndexWorkerPaths.ControlRoot`, and confirmed it is outside the candidate root.

Attempt 2 ran exactly:

```powershell
./Run-Contract-Tests.ps1 -Selector focused-rebuild-diagnostics -RunId task068-attempt2 -HardTimeoutSeconds 600
```

- Exit `0`; build `0 warnings / 0 errors`; primary `6/6`; adjacent phase
  timing `9/9`; elapsed `21,911 ms`; cleanup `removed`; original error `none`.
- The final evidence source snapshot is the stable snapshot recorded above.
  Both bounded result files passed the `64 KiB` read guard. Recorded wrapper
  time across both attempts is `57,848 ms`; each attempt stayed below `600s`.

### Disposition and handoff

- Functional verdict: `PASS`.
- Evidence status: `COMPLETE` for the frozen source/generated TASK-068 scope.
- Unity/MCP selection, installed Runtime, actual Full Rebuild, live job timing,
  Console, real resource/consumer, device, performance, full regression,
  deployment, callback/recovery, staging, commit, push and release acceptance:
  `NOT RUN`. TASK-067 remains `PARTIAL` and is not upgraded by this result.
- The future operational handoff remains unexecuted. Every participating client
  must first independently select `unity_fixture` / `FixtureProject`; then the
  authorized reader must follow the recorded identity, same-generation status,
  canonical receipt/hash and selected-client Console stop order. No client may
  inherit another client's selection as evidence.
- Completed: S1/S2/S3 source/generated implementation and the sole bounded
  focused chain; stable Coder snapshot published; sole writer released.
- Next actor: `resdb.verifier.standard` through `User/Planner` orchestration.
- Next action: one independent read-only review of this stable snapshot and
  bounded evidence, limited to frozen requirements and immediate regressions;
  return one consolidated finding set without editing or rerunning broad gates.
- Gate: the stable `6/6 + 9/9` pass admits the already-authorized Verifier. It
  does not authorize a Verifier-driven repair, live/runtime operation, another
  validation attempt, deployment, commit or push.
- Dispatch status: `verifier_admitted_awaiting_planner_dispatch`; the Coder did
  not dispatch or message the Verifier directly; writer released.

## Planner Frozen Handoff - 2026-10-03

- Received the stopped Coder's stable Result and its explicit writer release.
  Final focused evidence reports success, primary `6/6`, adjacent `9/9`,
  original error `none`, owned cleanup `removed`, and source snapshot
  `3b322c121e20871828098e8e8dd9e5bc23d3678976a1912c7c5f0072bd2dc1c0`.
  Both validation attempts and the original fixture error remain immutable.
- This is review admission, not an independent verdict or upgrade of TASK-067.
  No source review, test rerun, live probe, deployment, index or commit follows
  from receipt of the Coder Result.
- Dispatch the already-authorized separate `resdb.verifier.standard` with the
  exact registry settings. Its sole review covers frozen S1/S2/S3 and immediate
  regression risk; keep the total preparation/review/report budget within the
  declared hard limit and reserve report time.
- Completed: stable Coder-to-Verifier handoff accepted; Coder writer released.
- Next actor: `resdb.verifier.standard`.
- Next action: return one bounded read-only frozen review for Planner to append.
- Gate: no automatic repair, new attempt, operational gate or publication.
- Dispatch status: `readonly_verifier_dispatched`; active writer `none`.

## Independent Verifier Report - 2026-10-03

Functional verdict: `PASS`.
Evidence status: `COMPLETE` for frozen TASK-068 source/generated scope only.

### Reviewed binding

- Profile: `resdb.verifier.standard`; stable read-only review.
- Branch/HEAD matched: `codex/resdb-development` /
  `f6a33cd21b07490c374be6b73ea42d1a56e2ca11`.
- Final source snapshot matched task and canonical evidence:
  `3b322c121e20871828098e8e8dd9e5bc23d3678976a1912c7c5f0072bd2dc1c0`.
- Independently recomputed all declared bindings: source/contract files
  `10/10` exact SHA-256 matches, validation locks `9/9` exact matches.
- The aggregate source-snapshot algorithm was not separately reconstructed;
  its value is consistently bound by the task Result and canonical evidence,
  with all declared component and lock hashes independently confirmed.
- No additional repository `AGENTS.md` was present; the supplied review
  instructions were applied. Existing dirty/untracked state was treated as
  protected baseline, not attributed to TASK-068.

### Scope acceptance

- S1 accepted. The production v2 fixture reaches the real path through
  `ActivationHarness.RunProductionV2` into
  `ProductionFastFullRebuildJob.RunAsync`. The Worker writes its durable
  terminal result before best-effort timing publication. The timing receipt
  is stored under standard Worker control state, outside candidate staging.
- v3 handoff/result schemas are recognized by receipt validation and canonical
  observation while v1/v2 remain accepted. Observation binds job, Worker launch,
  terminal outcome, published generation, result schema/digest, and canonical
  handoff schema/digest.
- Six Worker and five Service phase names remain unchanged. Source validation
  enforces ordered checked partitions and exact tick sums; the adjacent
  nine-fixture suite supplies the focused regression evidence.
- Timing publication catches construction, digest/read and write failures
  without rewriting the result or active generation. The helper writes only
  timing evidence and does not own acknowledgement, lifecycle, recovery or
  publication state.
- S2 accepted. Project status obtains `asset_count` and distinct
  `reference_edges` count from the validated published database. Query status
  independently uses `count(*)` over `assets`, `reference_evidence` and
  `reference_edges`. Generated duplicate evidence proves evidence rows can
  exceed distinct edges without treating that difference as corruption.
- S3 accepted. The future handoff requires an exact client-local
  `unity_fixture` selection for every participating client. Its minimum stop
  order is selection identity, same-generation like-for-like counters,
  canonical receipt/hash binding, then selected-client Console. It performs
  no live operation here.

### Findings

No BLOCKER, functional failure or release-blocking FOLLOW-UP was found within
frozen S1/S2/S3 and their immediate regression boundary.

The projection failure branch deliberately preserves terminal/publication
state and may retain earlier fallback diagnostic counters when published-
database validation cannot be read. This is failure-state observability
behavior, not a demonstrated normal-path counter error; no scope expansion
or release blocker is assigned.

### Evidence credibility and limits

- Canonical Attempt 2 result was size-guarded at `626 bytes` before reading.
  It records success, primary `6/6`, adjacent `9/9`, original error `none`,
  cleanup `removed`, elapsed `21,911 ms` and the final source snapshot.
- Attempt 1 was separately size-guarded at `2,453 bytes`. It preserves the
  original fixture-only directory-assumption failure at primary `3/4`,
  adjacent `NOT RUN`, cleanup `removed`, elapsed `35,937 ms`. The correction
  retained cleanup/receipt assertions while comparing the durable timing
  location against the standard control root.
- Primary fixtures do not substitute a hand-authored receipt for production
  emission. They invoke the generated production Worker route, read its
  emitted receipt, complete the Service observer, and compare project/query
  projections for the same generated publication.
- Canonical results are bounded receipts with retained tails, not complete
  process transcripts. They establish wrapper-recorded focused outcome and
  bindings but do not prove historical uniqueness of execution. Both
  authorized attempts are exhausted; no rerun was performed.

### NOT RUN and remaining follow-ups

TASK-067 remains evidence `PARTIAL`; this review does not upgrade it.

Unity/MCP selection, installed Runtime, actual Full Rebuild, live job timing,
attributable Console, real consumer/resources, callbacks, recovery, device/
performance, full regression, deployment, staging, commit/push and release
acceptance remain `NOT RUN`.

Any future operational read requires a new authorization and independent
exact Fixture selection by each client. TASK-067 real import-update acceptance
and representative ZT Full Rebuild remain separate gates.

### Budget and handoff

- Total preparation/review/report elapsed was approximately `7.5 minutes`,
  above the `300s` target but within the `600s` hard limit. Planner's receipt
  timestamp confirmed return within that line. No checks continued past cutoff.
- No file, evidence, Git state, Unity or Runtime state was changed by Verifier.
- Completed: stable TASK-068 S1/S2/S3 source/generated review accepted with no
  blocking finding; bindings and bounded evidence confirmed.
- Next actor: `User/Planner`.
- Next action: append this read-only report and decide source-task closure.
- Gate: any Unity/Runtime/import-update/representative rebuild or publication
  action requires separate authorization.
- Dispatch status: `verifier_complete_awaiting_planner_persist`.

## Planner Source Closure - 2026-10-03

- Accepted the independent `PASS / COMPLETE` for the frozen source/generated
  objective and persisted its report without a second code review or test run.
  All eight acceptance items are closed; TASK-068 is `DONE`.
- Both roles stopped and writer ownership is released. The original first
  attempt failure and TASK-067 baseline `PASS / PARTIAL` remain unchanged.
- Synchronized parent/roadmap handoff. Newly repaired diagnostics are source
  evidence only; the installed Runtime was not republished or live-validated.
  Decide any necessary Runtime update and the small real callback scope under
  a later explicit authorization, not by rerunning the baseline here.
- Completed: source diagnostics closure and durable evidence/handoff update.
- Next actor: `User/Planner`.
- Next action: align TASK-067 real import-update acceptance and its operational
  prerequisites; representative ZT validation remains later.
- Gate: no deployment, Unity/MCP operation, real-resource change, index command,
  new validation, stage/commit/push or Git Project write is included.
- Dispatch status: `source_generated_closed`; active writer `none`.
