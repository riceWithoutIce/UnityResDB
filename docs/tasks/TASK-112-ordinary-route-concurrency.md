# TASK-112: Bounded ordinary resource route concurrency

## Status

DONE — F1/F2 repaired and independently CLOSED; source/generated implementation and static recheck PASS / COMPLETE. Representative performance and operational gates remain unproven/deferred; historical FAIL / WARNING preserved below.

- Parent task: `none`; follows the TASK-111 limited acceptance and subsequent
  read-only architecture discussion.
- On 2026-10-17 User agreed to the bounded ordinary-resource direction ("ok 同意")
  and explicitly requested a static code review after implementation. Under the
  workflow this covers one sole-writer Coder, bounded self-checks, and a separate
  read-only Verifier on the stable result, including those subagent starts.
- No delivery/install, real-project rebuild, Unity/MCP, private-resource access,
  version-control publication, or change to historical acceptance is authorized.
- Active actor: none; Coder and Verifier stopped. Planner has archived the
  finding-only recheck; no original finding or task-owned work remains.

## Execution Profiles

- Execution mode: subagent
- Coder: resdb.coder.deep
- Verifier: resdb.verifier.deep
- Model: registered `gpt-6.1-sol`; use native main model/reasoning inheritance.
- Reasoning: inherit main session at each role's dispatch; no separate override.
- Selection reason: concurrency, multi-dimensional capacity, attempt isolation,
  failure joining and publication lifecycle. Report actual model/reasoning only
  if exposed; disclose unavailable runtime metadata rather than inferring it.

## Objective

Remove the evidenced cross-resource serialization of ordinary YAML in the actual
v2 initial-candidate path while preserving all per-resource verification and
publication semantics. Strategy: improve production route scheduling, not parser
internals. Source facts: `BuildInitialCandidateAsync` awaits every route, and
the current Governor fixes content-stream capacity at one for the whole route.
Changing only the loop or parser limit would not remove both restrictions.

Source/generated acceptance establishes bounded real-route overlap and semantic
equivalence. Throughput, end-to-end speedup, complete-index timing and <=600s
remain unproven until separately authorized representative measurement. Generated
elapsed observations are diagnostic, not a performance acceptance threshold.

## Frozen design and scope

- Limit the change to `full_rebuild_coverage_v2` initial candidate construction.
  Keep the complete initial Inventory -> validated persisted Manifest barrier.
  Read Manifest records as a bounded stream; no whole-project task/result list.
- Allow at most two ordinary YAML resources concurrently, derived from existing
  limits: use two only if ParserConcurrency >= 2 and MaximumOpenAttempts >= 4;
  otherwise retain one. No new user setting, wire field, handoff schema, adaptive
  tuner or unbounded Task.Run/queue. CPU-bound synchronous Provider work must
  execute on genuinely concurrent bounded workers, not merely async methods.
- Use the same derived policy for v2 dispatch and Governor creation/profile
  validation. Permit the matching one/two content-stream reservations for v2
  ordinary routes. Preserve default/non-v2 capacity behavior, all-or-nothing
  reservations, cancellation/rollback, and ordinary-versus-V4 lane exclusion.
  Do not bypass the Governor or globally raise unrelated limits.
- Treat every non-ordinary route (identity-only, deferred or V4) as a boundary:
  drain all ordinary work before it, execute it with its existing behavior, then
  resume the bounded ordinary group. This intentionally avoids broadening mixed
  lane concurrency or changing large-file internals in the first slice.
- Keep preparation/session/reader/Bridge state private to each ordinary route.
  Keep same-source message order, provisional identity, terminal stable identity,
  meta Fact sequencing, canonical byte/count validation, and per-attempt rollback.
  YAML plus meta can require two open Attempts per active resource; demonstrate
  the maximum across interleaving and queued terminals remains within the
  declared limit. Do not equate a resource slot with a single Attempt.
- The session orchestration owner alone updates currentRoutes and indexed count
  and emits aggregate progress. Bounded per-route observations/counters may use
  existing synchronized components. Do not concurrently mutate the route map or
  make the whole session a shared mutable concurrent object.
- On fatal route/Writer failure or cancellation: stop new admission, propagate
  cancellation to in-flight work, await every started worker, then return or
  dispose shared Writer/guard/session state. Preserve the initiating failure over
  sibling cancellation and cleanup errors. No background route may outlive the
  candidate. A cancelled or failed candidate cannot publish; prior generation
  and queued Unity import observations remain intact.
- All route work must finish before catalog completion/Writer completion and
  candidate validation/publication. Preserve one SQLite Writer, existing queue
  and transaction policies, producer batching disabled, memory pressure policy,
  coverage/degradation rules and post-publication serial incremental behavior.
- Production changes may touch `SourceEpochProductionWorkerSession.cs`,
  `GlobalCapacityGovernor.cs`, directly necessary `IndexWorkerRuntime.cs` route
  plumbing, and one narrowly scoped scheduling/policy helper if useful. No parser,
  storage schema, Reader semantics or Fact serialization optimization is included.
- Scope clarification during development: `FastFullRebuildCoordinator.cs` may
  pass the handoff v2 identity at its existing Governor creation call, so it uses
  the same frozen policy as dispatch/factory validation. No other Coordinator
  flow change is included. Development attempt `task112-dev1` exposed the missed
  creation plumbing (`global_capacity_profile_drift`); its original failure
  receipt and 48.578 seconds of development-budget consumption are retained.
- Add Harness-only `OrdinaryRouteConcurrencyContractTests.cs`, selector
  `focused-ordinary-route-concurrency`, and minimal guarded controls. Existing
  relevant fixtures may be reused/adapted for intentional v2 capacity changes.
  Program registration, csproj exclusions, validation wrapper and source/build
  evidence handling may change only as needed for this selector. Test controls
  must not leak into the production graph or substitute the production route.
- Add one dated clarification to `docs/contracts/fast-full-rebuild-v2.md` for
  this bounded policy, preserving historical slices and pending operational
  gates. Coder appends Result to this card; Planner alone updates ROADMAP and
  appends the independent review. Preserve all existing dirty state.

## Acceptance Criteria

- [x] Actual v2 session through the real ordinary reader/Provider/Writer overlaps
  two ordinary resources when allowed, and never exceeds the derived bound.
- [x] One-route controls and two-route candidates use identical deterministic
  generated inputs; compare independent expected identities, Facts/Evidence,
  coverage, counts and canonical logical digest. Include zero/one/multiple
  resources, uneven sizes, forced completion inversion and meta externalObjects.
- [x] Parser/OpenAttempt limit boundaries retain serial fallback and bounded
  resources; actual overlapping YAML/meta Attempts stay within limits. Test
  one/two parser cases and low open-attempt capacity, queue backpressure, and
  balanced Governor ownership after success/failure/cancellation.
- [x] Identity-only/deferred/V4 boundaries drain ordinary work and preserve lane
  exclusion; no new V4 activation or large-input scan. Existing generated lane
  tests can prove exclusion without generating a real large resource.
- [x] Fatal parse/stability failure, Writer fault, external cancellation and
  failure with blocked sibling work all stop admission and join workers before
  disposal, preserve original error and prior-active publication state. Use
  deterministic synchronization and bounded waits rather than timing guesses.
- [x] All workers have exited before catalog terminal, candidate finalization,
  publication or disposal; queued import/incremental boundaries remain intact.
- [x] Harness and Production graphs build separately; new test registration,
  controls and dependencies are consistently excluded from Production.
- [x] Stable Result includes source input hashes/digest, actual graph identities,
  exact executed cases/entries, retained original failures, protected-state and
  environment outcomes, and explicit unrun performance/operational boundaries.
- [ ] After stable review admission, an independent read-only Verifier performs
  one consolidated static review of changed production code and direct lifecycle
  dependencies, plus declared evidence. Findings go once to User/Planner.

## Constraints and non-goals

- Preserve `.codex/config.toml`, FixtureProject configuration/Assets, consumer
  bindings, all pre-existing source changes, frozen evidence and old Results.
- Generated validation only: <=256 pairs, <=16 MiB total, <=1 MiB per input.
  No private Assets/Dataset/SQL data, package downloads, Unity/BatchMode/MCP,
  release/install/activation, Full Rebuild in a real project, or external process
  termination. Repository-local task-owned child processes retain owned timeout
  handling via existing validation tooling.
- Every SDK entry forces DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false; reuse isolated
  existing tooling and verify persistent environment is unchanged. No machine
  paths in durable records: use repository-relative paths/symbolic roots.
- No global architecture rewrite, parser replacement, preparation overlap,
  queue/batch/memory-budget tuning, incremental parallelism or exact speedup claim.
- No new task or further delegation by Coder/Verifier. Return semantic conflicts,
  protected-state impact or scope/budget exhaustion to User/Planner.

## Gate Classification

- Functional hard gates: semantics, boundedness, attempt integrity, joined
  lifecycle, failure truthfulness, prior generation/queue safety, declared tests.
- External operations: not authorized and not required for this source task.
- Functional verdict: `PASS | FAIL | BLOCKED | INCONCLUSIVE`.
- Evidence status: `COMPLETE | WARNING | PARTIAL | DEFERRED`; generated overlap
  and source review never imply representative performance or release PASS.

## Verification

- Coder development budget: <=600 cumulative seconds of owned SDK/build/focused
  self-check execution, retaining every failure. Routine compile/wiring/fixture
  corrections are allowed within that budget without a new per-error approval.
- Freeze implementation after self-checks. One final acceptance chain, <=600s
  per wrapper command, first failure stops that chain; no frozen timing retry.
- Primary command (add selector using existing wrapper):
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -RunId task112-final -Selector focused-ordinary-route-concurrency -HardTimeoutSeconds 600`.
  This selector builds both real Harness/Production graphs and retains source
  and build bindings. Include new bounded-concurrency cases, existing Governor
  focused cases, actual v2 meta coverage cases and existing ordinary single-stream
  cases as declared named groups; preserve raw per-group results/counts.
- One adjacent suite:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -RunId task112-adjacent -Selector focused-yaml-fact-lifecycle -HardTimeoutSeconds 600`.
- Do not introduce a mandatory timing matrix. If recording elapsed, separate
  generation, preparation, route build, finalization, assertions and cleanup;
  use equal inputs and preserve all observations without performance extrapolation.
- Verifier is strictly read-only: no SDK/build/test, rerun or code edit. Review
  stable snapshot/evidence and direct adjacent risk in the above frozen scope;
  do not audit unrelated modules or historical tasks. Classify BLOCKER only per
  User's review rules; theoretical hardening and unfrozen features are FOLLOW-UP.
- No parallel Coder/review and no review feedback to an executing Coder. Stop
  current review after the consolidated report; repairs require User disposition.

## Result

### Coder stable Result — 2026-10-17

- Functional verdict: PASS for the frozen source/generated implementation gates.
- Evidence status: COMPLETE for Coder's declared chain; independent static review
  is pending and representative performance/operational gates remain DEFERRED.
- Execution: `resdb.coder.deep`, native main-session model/reasoning inheritance,
  no override. Actual model/reasoning runtime metadata was not exposed; no
  inferred `high`/`max` value is asserted. No further delegation was used.

Implementation:

- `OrdinaryRouteScheduling.Width` is the shared one/two-resource policy. The v2
  initial candidate streams Manifest records through bounded concurrent workers;
  every non-ordinary record drains the ordinary group. The orchestration owner
  alone accepts results into `currentRoutes`, indexed count and aggregate progress.
- Coordinator creation and factory validation use the same v2 Governor policy.
  Default/non-v2 stream capacity remains one; existing all-or-nothing reservations,
  V4 lane exclusion and synchronized ownership remain intact.
- Each v2 ordinary route owns Reader/Meta/Coordinator/identity-reader state;
  preparation and Bridge were already route-local. Shared guard, metrics and
  receipt-store state use their existing synchronized APIs.
- The scheduler records the first initiating exception, cancels sibling work,
  joins all started tasks, and only then returns/throws. Existing Writer/catalog,
  candidate validation, publication and disposal follow this joined boundary.
- YAML/meta terminal enqueue order and the single FIFO Writer bound open Attempts
  to two per scheduling slot. Actual generated overlap reached four, without
  raising Attempt, queue, transaction, memory or V4 settings. Harness-only controls
  exercise the real v2 reader/Provider/Writer and are excluded from Production.

Task-owned source/test/build changes (all other pre-existing dirty state retained):

- Under `Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/`:
  `OrdinaryRouteScheduling.cs`, `GlobalCapacityGovernor.cs`,
  `SourceEpochProductionWorkerSession.cs`, `FastFullRebuildCoordinator.cs`
  (only the existing Governor creation call), `IndexWorkerRuntime.cs`
  (guarded observations), `OrdinaryRouteConcurrencyContractTests.cs`,
  `FastRouteIntegrationContractTests.cs` (guarded fixture limit selection),
  `FullRebuildMetaCoverageContractTests.cs` (bounded relevant fixture selection),
  `Program.cs`, and `UnityResDB.ProjectService.Poc.csproj`.
- `Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1`:
  selector, separate graph build/provenance and bounded evidence retention.
- One dated clarification in `docs/contracts/fast-full-rebuild-v2.md`, plus this
  task Result/scope clarification. Coder did not edit ROADMAP or configuration.

Development receipts are immutable under
`.codex-artifacts/unityresdb-validation/evidence/project-service/`:

| Run | Status | Wrapper seconds | Retained explanation |
| --- | --- | ---: | --- |
| `task112-dev1` | failure | 48.578 | Missing Coordinator creation plumbing caused `global_capacity_profile_drift`; both graphs built successfully. |
| `task112-dev2` | failure | 59.179 | 8/9 new cases passed; Writer fixture did not cross the existing 32-op transaction before later admission. Fixed only generated trigger size, retaining production batch policy. |
| `task112-dev3` | success | 50.233 | New 9/9 plus Governor 12/12, meta 3/3 and ordinary 9/9. |
| `task112-dev4` | success | 47.375 | Added real v2 source-stability failure and exact Writer initiating-reason check: new 10/10, other groups unchanged. |

Development SDK/build/focused execution consumed 205.365 seconds of the
600-second allowance. No allowance reset or frozen retry occurred. All development
receipts retain `cleanup_outcome=removed` and `persistent_environment=unchanged`.
The first failure retains its original error/log; dev2 additionally retains the
full per-group JSON artifact. These historical failures are not rewritten as PASS.

Frozen acceptance chain, executed once in the declared order:

1. `task112-final`, `focused-ordinary-route-concurrency`, wrapper 50.017 seconds:
   new concurrency 10/10, Governor 12/12, actual v2 meta coverage 3/3,
   ordinary single-stream 9/9, all PASS. Total 34 named entries.
2. `task112-adjacent`, `focused-yaml-fact-lifecycle`, wrapper 38.338 seconds:
   YAML lifecycle 16/16 plus its declared ordinary single-stream 9/9, all PASS.
   The repeated ordinary group remains separately recorded; it is not counted as
   additional distinct coverage.
3. Both wrappers built actual Harness and Production graphs independently,
   Release/net10.0/win-x64, with locked restore, full project references,
   no incremental build, no shared compiler, and 0 warnings/0 errors.
   Harness: ProjectService, StableReader, FactAggregator, UnityYamlProvider and
   Provider Harness. Production: Sidecar, ProjectService, StableReader,
   FactAggregator and UnityYamlProvider; new test controls/registration excluded.

Primary cases (exact names are retained in the JSON/transcript): zero/one source;
serial/parallel equal-input equivalence with uneven sources and forced completion
inversion; parser/open-Attempt serial fallback; four interleaved YAML/meta Attempts;
actual identity-route drain; generated deferred/V4 drain plus Governor exclusion;
fatal parse with blocked sibling; source-stability failure; external cancellation;
and Writer transaction failure with blocked sibling.

Observed facts, without a speedup claim:

- Equal-input six-resource controls/candidates match independent source/meta
  SHA256, GUID, Facts/Evidence fields, coverage/counts and logical digest
  `e9365a1a679d99aae41f97a6c04f520e2f1179dcf517c41ee7c5ce34f3a1336a`.
  Completion of `Assets/01.asset` precedes `Assets/00.asset` in the parallel case.
- Real v2 maximum Parser/content-stream ownership is two. Serial controls and
  the three-open-Attempt fallback remain one. The meta-interleaving case reaches
  exactly four open Attempts, and all success/failure/cancellation Governor
  ownership is balanced with no waiters at terminal state.
- Channel capacity one deliberately exercises backpressure; the four-Attempt case
  records 23 waits while retaining one concurrent SQLite Writer operation.
- Parse/cancellation/Writer fault cases start only two Providers and exit 2/2
  before disposal; no later source is admitted. Prior generation is unchanged,
  candidates are removed and runtime resources are closed. Initiating reasons
  remain `unity_yaml_duplicate_key`, `manifest_source_drift`,
  `source_epoch_cancelled`, and `task112_writer_fault`, respectively.
- New ordinary input counter: 50 source/meta pairs, 471096 total bytes; it covers
  the new ordinary corpus only, not the one identity-only boundary input or
  existing reused regression fixtures. Uneven ordinary files are below 1 MiB;
  no real large source, private project/Assets/Dataset/database was read.
- Existing actual v2 meta/incremental fixtures retain prior-active, queued-import,
  post-publication serial replacement and cancellation/publication boundaries.
  Deferred/V4 lane exclusion uses generated scheduling/Governor fixtures and
  existing small synthetic V4 fixtures; no real large-file activation was run.

Stable source/build bindings:

- Both final wrappers bind 365 source inputs to
  `e5cfb81504e0754119ccff0080ae8ff20e793f7525aec130b14547b4d9822cda`.
- Primary Harness assembly SHA256:
  `b0b1021d6b396969209b4b7228126d2de6bf24dfabf74b8b0016f00477624923`.
  Adjacent Harness assembly SHA256:
  `5085284d43aa53d60dc1cddef186251d2271b2c5560ae37948ed57f3134a3c83`.
  These are separate builds, not a claimed identical Harness binary.
- Production Sidecar executable SHA256 in both wrappers:
  `98e19b23bfbb8fc9df60843eea3ec2d742fdbbab0eaa571d2524a36dc78d596f`.
- Primary Harness graph SHA256:
  `66bd536c3ff88ab63eb3134bda677fa3a3db03e9efe1d1ce507253af8265f797`;
  Production graph SHA256:
  `5d16f2ca05a424a65a8591146337f473b55438a4039ae53caae6f319e925f179`.
- Primary retained artifacts: `task112-final/source-inputs.json`,
  `build-outputs.json`, `ordinary-route-concurrency.json`, `result.json`,
  `build-and-suite-transcript.log` and owned per-build logs. Adjacent retains
  `task112-adjacent/yaml-fact-lifecycle.json`, `result.json`, transcript/build logs.
  The JSON files preserve named groups, raw results, identities, bounds,
  completion order and failure observations.
- Primary result SHA256:
  `94bcaa9ee5cbc7435cd6b94f63660bbbd8bb210f2bfa5411f10b1eb82a066fc6`;
  primary source-input manifest SHA256:
  `6d9e455abf532c2e616d54f1de18bdbcc23d67307fcd8721b0a52abe7fab523f`;
  primary build-output manifest SHA256:
  `424a119127346e872901d8318d927911823036e32daf52450e68d3ae80b26db7`;
  primary concurrency artifact SHA256:
  `5fc905f2961e29fa77990ef7bddf5097dbd755f8107c1e1175cad208661553ba`.

Protected state/environment: no `.codex/config.toml`, FixtureProject,
consumer binding, ROADMAP, historical Result/evidence, SDK configuration or
persistent User/Machine environment was written by Coder. Every SDK entry used
`DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`; both final wrappers report persistent
environment unchanged and owned-run cleanup removed. No stage/commit/push/reset,
Unity/MCP/BatchMode, delivery/install, real-project rebuild or external-process
termination occurred.

Review admission: stable implementation, declared source/build bindings, raw
failure history and successful frozen primary/adjacent evidence are available.
Coder has stopped source/test execution and edits after writing this Result.
Parent may now dispatch the independent read-only Verifier; Verifier performs no
SDK/build/test/rerun and returns one consolidated review to User/Planner.

Unrun/unproven: representative throughput, real-project memory/CPU behavior,
complete-index tail, end-to-end speedup and the `<=600s` target; release/install,
Unity/Runtime and private consumer validation. Generated overlap and wrapper
execution times do not establish these gates.

Completed: TASK-112 bounded ordinary-route implementation and frozen generated chain PASS.
Next actor: Planner
Next action: Dispatch the declared independent read-only Verifier against this stable snapshot.

### Independent static review — 2026-10-17

Verifier returned the following consolidated findings after Coder had stopped.
This report is appended by Planner; Verifier edited no files and ran no
SDK/build/test, private-resource access, external operation or further agent.
Native main model/reasoning inheritance was used without override; actual runtime
model/reasoning metadata was not exposed and is not independently asserted.

**F1 — P2 / FOLLOW-UP: non-default large-file settings can bypass the deferred drain boundary.**

The new scheduling entry uses `PredictOwner` at
`SourceEpochProductionWorkerSession.cs:589` to decide whether a resource may
overlap. Prediction marks deferred only in `automatic` mode when the source
reaches the configured activation threshold. Actual execution at
`IndexWorkerProductionRoutes.cs:93`, when `DeferLargeYaml` is true, uses the fixed
256 MiB threshold regardless of mode or configured activation threshold.

Legal `automatic / 512 MiB` settings with a 300 MiB `.unity`, or `off/manual_only`
with a >=256 MiB `.unity`, can therefore schedule an ordinary resource which
actually executes deferred, overlapping another ordinary route. V2 handoff
validation permits these settings and the production entry uses `LoadOrDefault`,
not a forced default configuration. Existing prediction/execution divergence is
now amplified by concurrency and violates this task's frozen non-ordinary drain
rule. No data corruption or normal-path unavailability was established, so this
is not classified as BLOCKER. Current deferred/V4 cases check helper string
classification and Governor exclusion, not the real prediction policy combinations.

Recommended bounded repair: share the execution/scheduling deferred decision and
cover mode/threshold combinations using pure Manifest/policy inputs without
creating large resources.

**F2 — P2 / FOLLOW-UP: single-route timing loses overlapping route tails.**

`FastFullRebuildCoordinator.cs:769` still holds a single route scope. A second
`RouteStarting` disposes the first scope; either route's `RouteCompleted` completes
and clears the current scope. For A start -> B start -> B end -> A end, A's tail
after B is lost and its prematurely disposed interval makes the stage
`Completed=false` even on success. A-first completion also loses B's tail.
Locking protects state access but does not represent overlapping interval meaning.

This affects diagnostics and later optimization attribution, not Writer or
publication results. Recommended bounded repair: represent overlapping routes
with per-route scopes or an active-count union consistent with timing semantics,
and add a deterministic overlap timing case.

Verdict:

- Functional: **FAIL**, limited to F1's frozen non-ordinary drain requirement.
  Executed default-policy generated paths remain PASS; no publication-safety
  BLOCKER is asserted.
- Evidence: **WARNING**. Frozen evidence is complete, attributable and successful
  for executed cases, but does not cover F1's settings combinations or assert F2's
  overlap timing behavior. Real-project/performance evidence is not a source-task
  admission or release blocker here.
- Both findings return once to User/Planner for repair, deferral or risk acceptance.
  Verifier did not request Coder changes and stopped after this report.

Independently confirmed evidence and core behavior:

- All365 current source input file hashes match; aggregate source digest recomputes
  to `e5cfb81504e0754119ccff0080ae8ff20e793f7525aec130b14547b4d9822cda`.
  Primary10+12+3+9 and adjacent16+9 named results all PASS; repeated groups are not
  counted as new coverage.
- Primary source/result/build/concurrency/transcript hashes match the Coder record;
  Harness/Production graph aggregate hashes recompute correctly. Both wrappers
  retain independent real graph build logs with zero warnings/errors. Adjacent
  Harness hash is separately recorded, while the Production Sidecar hash matches;
  Harness binaries are not claimed identical.
- New controls/registration share `RESDB_PROVIDER_VALIDATION_HARNESS` guards and
  Production csproj excludes the fixture. The actual Production graph does not
  depend on those controls.
- Scheduling active work never exceeds the derived bound; bounded Task.Run workers
  execute the synchronous CPU Provider. The orchestration owner alone updates
  currentRoutes/indexed count/aggregate progress. Reader/Meta/Bridge/Preparation
  are route-owned; inspected shared guard, metrics and receipt-store APIs are
  synchronized/atomic and the resolver is read-only.
- FIFO ordering supports the Attempt bound: each scheduling slot has at most
  YAML+meta two Attempts; all predecessor terminals are enqueued before return,
  and successor starts follow them. Writer collection/pending-message handling
  preserves that order. Width two permits at most four Attempts; actual generated
  evidence reaches four and exercises backpressure with one Writer operation.
- Scheduler captures initiating exceptions, cancels siblings and joins started
  work in finally. Removed tasks have already completed. Catalog terminal,
  candidate completion/publication and Session disposal follow return/throw.
  Parse/stability/cancel/Writer fault observations support joined cleanup,
  prior-generation continuity and 2/2 started Provider exits.
- Default/non-v2 Governor stream capacity remains one; all-or-nothing acquisition,
  rollback and ordinary/V4 lane exclusion remain. Apart from F1's classification
  divergence, non-ordinary branches drain before execution.
- Real Reader/Provider/Writer equal-input tests cover hashes, Facts/Evidence,
  coverage and canonical digest with forced completion inversion. Direct adjacent
  fixtures preserve prior generation, import queue and serial incremental behavior.
- Development failures dev1/dev2 remain immutable. No review rerun occurred.

Unverified: representative throughput, complete-index tail, <=600s, Unity,
delivery/install and private-consumer validation. No such PASS is claimed.

Completed: independent read-only static review; two P2 FOLLOW-UP findings returned.
Next actor: User/Planner
Next action: decide a bounded original-finding repair, deferral or risk acceptance.

### Repair authorization — 2026-10-17

User explicitly instructed "执行修复" after the consolidated F1/F2 report.
This authorizes one narrow Coder repair/self-check and a stable-result independent
read-only finding-only recheck, including role starts. Preserve all original
source bindings, dev/final evidence and verdicts; use new repair run identities.
Use the same profiles and native main model/reasoning inheritance, no override.

- F1: share the deferred eligibility decision between scheduling/owner prediction
  and actual route execution. Preserve current execution policy: DeferLargeYaml,
  fixed >=256 MiB threshold, .unity/.prefab extension, and identity-only precedence.
  Do not alter activation settings, V4 algorithms or large-file coverage behavior.
  Add bounded pure policy/Manifest cases for automatic/default/non-default,
  off/manual_only, threshold edges, extensions and deferral-disabled behavior;
  exercise the real shared decision/drain boundary without large physical files.
- F2: make existing ParsingProvider stage timing represent concurrent route
  intervals without truncating tails, double-counting overlap, or reporting a
  successful completed route as incomplete. Retain existing union/non-additive
  timing semantics, schema and genuine interrupted/failure evidence. Distinguish
  routes by their existing logical path/identity as needed. Cover both completion
  orders, disjoint intervals, non-parser completion and unfinished capture with a
  deterministic clock; no timing benchmark or new telemetry framework.
- Repair production scope: SourceEpochProductionWorkerSession.cs,
  IndexWorkerProductionRoutes.cs, FastFullRebuildCoordinator.cs timing observer,
  and one directly useful existing route-policy helper (or a small shared helper).
  No scheduling width, Governor policy, Attempt/Writer/Reader behavior change.
  Tests may extend OrdinaryRouteConcurrencyContractTests.cs and directly relevant
  existing timing fixtures. Minimal selector/compilation/evidence wiring and the
  dated contract clarification are allowed if necessary; no unrelated refactor.
- Development SDK/build/focused checks: <=600 cumulative seconds, routine local
  compile/wiring/fixture corrections allowed with original failures retained.
  Then freeze source and execute one final repair chain, first failure stops it:
  `pwsh -NoProfile -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -RunId task112-repair-final -Selector focused-ordinary-route-concurrency -HardTimeoutSeconds 600`.
  Include the F1/F2 deterministic cases in this retained selector. Its existing
  bounded direct regression groups remain. Build both actual Harness/Production
  graphs and retain new source/build bindings. No second lifecycle-wide rerun is
  required; no unrelated suite, real project or performance run is authorized.
- All existing protected state, SDK environment, generated-size and external
  operation restrictions remain. Every SDK entry forces
  DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false. Coder appends a new stable Repair Result;
  never overwrite old Result/evidence. No ROADMAP edit or further delegation.
- Independent recheck is read-only: only F1/F2, their direct regression and new
  source/evidence binding. No SDK/tests or full re-audit, no instructions to Coder.
  Return one consolidated disposition and stop. Parent appends it unchanged in
  substance; remaining findings return to User.

### Repair Result — 2026-10-17

Sole-writer Coder completed only the authorized F1/F2 repair. Original Result,
independent findings, Functional FAIL / Evidence WARNING and all earlier evidence
remain historical records; this Result does not replace the independent verdict.
Native main model/reasoning inheritance was used without override; actual runtime
model/reasoning metadata was unavailable and is not independently asserted.

F1: `IndexWorkerProductionRoutePolicy` now owns the shared deferred decision used
by prediction in `SourceEpochProductionWorkerSession.cs` and actual execution in
`IndexWorkerProductionRoutes.cs`. Identity-only classifications retain precedence.
Deferred eligibility retains DeferLargeYaml, a source fingerprint, fixed >=256 MiB,
and case-insensitive .unity/.prefab eligibility independently of configured mode
or activation threshold. With deferral disabled, existing automatic/configured
threshold V4 prediction remains unchanged. Scheduler width, Governor policy,
Attempt/Writer/Reader behavior and V4 algorithm were not changed by this repair.

F2: the timing observer in `FastFullRebuildCoordinator.cs` now retains independent
route scopes keyed by existing logical path. Parser completion closes only the
matching route; non-parser completion cannot close it. Existing timing Capture,
union/intersection and incomplete-scope semantics remain responsible for totals;
there is no timing schema or telemetry framework change.

Focused additions in `OrdinaryRouteConcurrencyContractTests.cs`:

- F1 pure Manifest/policy matrix: 1080 combinations across automatic/off/manual_only,
  256/512 MiB configured thresholds, six fixed/configured length edges, five
  extensions, deferral on/off and three resource classifications, plus null-source
  coverage. Settings come from the real Profile Composer, preserving provenance
  validation. No physical large resource was created.
- F1 shared-policy scheduling: four mode/threshold configurations execute the
  actual bounded scheduler with two ordinary workers, a logical deferred record
  and a following ordinary record. Both workers exit before the deferred boundary.
- F2 six deterministic clock cases: either overlapping completion order produces
  40 microseconds union, two intervals and Completed=true; disjoint routes produce
  30; non-parser completion leaves the parser's 40 intact; an unfinished route
  produces union50 and Completed=false. Cross-stage overlap retains parser
  inclusive40/exclusive10 and total exclusive10 without additive double counting.
- The selector's primary expected count changes from10 to18. Existing Governor12,
  meta coverage3 and ordinary single-stream9 direct regressions remain unchanged.
  The dated contract clarification records these shared-policy/timing meanings.

Development evidence retained under
`.codex-artifacts/unityresdb-validation/evidence/project-service/`:

- `task112-repair-dev1`: failure, 56.682 seconds. Both real build graphs and all
  six new timing cases/direct regressions passed; two new F1 cases failed fixture
  settings-provenance validation. The fixture was corrected through the real
  Profile Composer without weakening production validation. Original failure,
  structured output and full transcript remain immutable.
- `task112-repair-dev2`: success, 52.215 seconds; all42 named entries PASS.
  Development cumulative elapsed108.897 seconds, within the authorized600 budget.

Source was then frozen and the single authorized final wrapper ran once:
`task112-repair-final`, selector `focused-ordinary-route-concurrency`, timeout600.
It succeeded in51.726 seconds: primary18 + Governor12 + meta3 + ordinary9 =42
named entries PASS. Both actual Harness and Production graph builds report zero
warnings/errors. No separate lifecycle-wide rerun was performed. Scoped
`git diff --check` passed (existing line-ending notices only).

Frozen repair bindings and retained evidence:

- All365 source inputs aggregate to
  `5c822e469c18c272f1b3d9bfea057b3deb7d86b28ed9641daad435ab58c361da`.
- Harness graph aggregate SHA256:
  `f74979dc1f8120d77f263b8b7e7a2c956b1eac1d0249d86325d592f807dc8cd3`;
  Production graph aggregate SHA256:
  `1466fec1ab0ed231e181033a84dfc6b8452678fd49c25603fa9bb81a66973e39`.
- Artifact executable bindings: Harness ProjectService
  `f282899133ec3ea96636efbac7978aaed465b306d8b060b02f99bfc2765475dd`;
  Production Sidecar
  `98e19b23bfbb8fc9df60843eea3ec2d742fdbbab0eaa571d2524a36dc78d596f`.
- `task112-repair-final/result.json` SHA256:
  `3c746663682e4870a5cf58ae34557c867ca50cec28093461d03137a344563699`;
  `source-inputs.json`:
  `8ac3ae5be17d60e2ca8db4a94d2a7bb00cbb09c6618e97f42b9facfa12c07bc1`;
  `build-outputs.json`:
  `39ac4c64984fc4c6fc644d7bdf7aa440cbfde028db2e500632e1431c897adf63`;
  `ordinary-route-concurrency.json`:
  `406bf3d8a0a4638683b41e2f2245c0ac2321c3c6c89669e053e09c2d5f1ed10a`;
  full `build-and-suite-transcript.log`:
  `a07d9048308ced4a029fee50389f72318da7111a6d3523c9df1fc7ee76c76558`.
- Raw JSON retains all42 names/results, F1 matrix/drain observations, six F2
  snapshots and existing boundedness/failure observations. The existing generated
  ordinary corpus remains50 pairs/471096 bytes; new repair inputs are logical
  Manifest/clock data, with zero physical large files.

Protected state/environment: no `.codex/config.toml`, FixtureProject, consumer
binding, ROADMAP, historical Result/evidence, SDK configuration or persistent
User/Machine environment was written by this repair. Every SDK entry forced
`DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`; final receipt reports persistent
environment unchanged, cleanup removed and no cleanup error. No stage/commit/push/
reset, Unity/MCP/BatchMode, private-resource access, delivery/install, real-project
rebuild or external-process termination occurred.

Unrun/unproven remain representative throughput, memory/CPU behavior,
complete-index tail, end-to-end speedup, <=600s performance target, Unity/Runtime,
release/install and private-consumer validation. Generated clock assertions and
wrapper elapsed times do not establish these gates.

Review admission: repair source is stable, final evidence is retained, and Coder
has stopped source/test execution and edits after this Result. Planner may admit
the original independent read-only Verifier only for F1/F2, their direct regression
and source/evidence bindings; no SDK/test rerun or full re-audit. Return one
consolidated disposition to User/Planner and stop.

Completed: authorized F1/F2 repair and frozen generated chain PASS.
Next actor: Planner
Next action: Original Verifier finding-only read-only recheck.

### Independent finding-only recheck — 2026-10-17

Original F1 and F2 are **CLOSED**. Functional **PASS** / Evidence **COMPLETE**
applies only to authorized source/generated work and static recheck. No original
finding, BLOCKER or required repair remains. Report appended by Planner after
Verifier stopped; all earlier verdicts and evidence remain historical records.

F1: shared `IndexWorkerProductionRoutePolicy` in
`IndexWorkerProductionRoutes.cs:18` retains identity-only precedence and uses
DeferLargeYaml, fixed >=256 MiB, source fingerprint and case-insensitive
.unity/.prefab eligibility. Both Session prediction and execution call it.
Disabled-deferral automatic/configured V4 prediction is unchanged. Independent
static inspection and raw evidence confirm1080 pure Manifest policy combinations
plus missing fingerprint, and4 shared-policy/actual-scheduler drain cases. Both
ordinary workers exit before deferred execution; no physical large inputs.

F2: `FastFullRebuildCoordinator.cs:714` holds separate logical-path route scopes;
completion closes only its corresponding parser route. Identity/deferred events
cannot truncate parser work. Existing Capture union, cross-stage intersection and
incomplete marking remain. Raw deterministic clock results agree with source:

| Scenario | Parser timing microseconds | Completed |
| --- | --- | --- |
| Both overlapping completion orders | union40 each | true |
| Disjoint routes | union30 | true |
| Non-parser completion | union40 | true |
| Unfinished route | union50 | false |
| Cross-stage overlap | inclusive40 / exclusive10 | true |

Overlap is not additively counted; normal tails and genuine interruption survive.

Independent source/evidence confirmation:

- All365 current source hashes match the frozen manifest; aggregate digest is
  `5c822e469c18c272f1b3d9bfea057b3deb7d86b28ed9641daad435ab58c361da`.
  Differences from original manifest are limited to authorized three production
  files, existing fixture and wrapper. Scheduling width, Governor, Writer, Attempt
  and Reader source inputs did not change in this repair.
- Frozen repair primary18 + Governor12 + meta3 + ordinary9 =42 named entries PASS.
  Harness/Production graph hashes recompute to the full digests in Repair Result;
  assemblies/executable and artifact bindings match. Both actual build logs have
  zero warnings/errors.
- New result/source/build/concurrency/transcript hashes match Repair Result.
  Those five original task112-final evidence hashes still match the first review
  record. Original evidence, repair-dev1 provenance failure and dev2 success were
  not rewritten. Final receipt records success, removed cleanup, no cleanup error
  and unchanged persistent environment.
- Recheck was limited to F1/F2, immediate regression and source/evidence binding;
  no renewed full audit, edits, SDK/build/test, product launch or private access.
- Native main model/reasoning inheritance, no override; actual runtime metadata
  unavailable, no specific level inferred.

Unverified/deferred: representative throughput, complete-index tail, <=600s,
Unity/Runtime and delivery/install. This source PASS does not establish them.

Completed: both original findings independently closed; review stopped.
Next actor: User/Planner
Next action: select any separate representative measurement/delivery scope;
no further repair, re-audit or operation starts automatically.

## Next

- Actor: User/Planner
- Action: Choose the next optimization/evidence stage separately. TASK-112 has no
  pending implementation or review; real-project performance remains unproven.
